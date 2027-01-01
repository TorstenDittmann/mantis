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
    liveProbes: array<vec4<f32>, 16>,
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
@id(15) override NO_SPECULAR_ANTIALIASING: bool = false;
@id(16) override NO_CLEAR_COAT: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(17) override NO_LAMP_PATTERNS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

var<private> lightDepth: f32;
var<private> shadowOffset: vec3<f32>;
var<private> smokeBall: vec4<f32>;
var<private> snowCover: f32;
var<private> mirrorShare: f32;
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
    let _e443 = unnamed_1.hazeColors[1i];
    let _e445 = (*light);
    let _e448 = (*light);
    return (_e443.xyz * ((0.42f * pow(_e445, 38f)) + (0.29f * pow(_e448, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e444 = unnamed.sun;
    let _e447 = unnamed.sun;
    if (dot(_e444.xyz, _e447.xyz) > 0.00000000000000000001f) {
        let _e451 = (*light_1);
        local = (0.74f * (1f - pow(_e451, 4f)));
    } else {
        local = 0f;
    }
    let _e455 = local;
    away = _e455;
    let _e457 = unnamed.fog;
    let _e461 = unnamed_1.hazeColors[0i];
    let _e463 = away;
    return mix(_e457.xyz, _e461.xyz, vec3(_e463));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e442 = (*p);
    a = fract((_e442.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e446 = a;
    let _e447 = a;
    let _e452 = a;
    a = (_e452 + vec3(dot(_e446, (_e447.yzx + vec3(33.33f)))));
    let _e456 = a[0u];
    let _e458 = a[1u];
    let _e461 = a[2u];
    return fract(((_e456 + _e458) * _e461));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e447 = (*p_1);
    q = floor(_e447);
    let _e449 = (*p_1);
    f = fract(_e449);
    let _e451 = f;
    let _e452 = f;
    let _e454 = f;
    f = ((_e451 * _e452) * (vec2(3f) - (_e454 * 2f)));
    let _e459 = q;
    param = _e459;
    let _e460 = hash21_u0028_vf2_u003b((&param));
    let _e461 = q;
    param_1 = (_e461 + vec2<f32>(1f, 0f));
    let _e463 = hash21_u0028_vf2_u003b((&param_1));
    let _e465 = f[0u];
    let _e467 = q;
    param_2 = (_e467 + vec2<f32>(0f, 1f));
    let _e469 = hash21_u0028_vf2_u003b((&param_2));
    let _e470 = q;
    param_3 = (_e470 + vec2<f32>(1f, 1f));
    let _e472 = hash21_u0028_vf2_u003b((&param_3));
    let _e474 = f[0u];
    let _e477 = f[1u];
    return mix(mix(_e460, _e463, _e465), mix(_e469, _e472, _e474), _e477);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e441 = (*c);
    let _e447 = (*c);
    let _e450 = (*c);
    return select(pow(((_e441 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e447 / vec3(12.92f)), (_e450 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1761_: bool;
    var phi_1769_: bool;
    var phi_1815_: bool;
    var phi_1956_: bool;
    var phi_1963_: bool;
    var phi_2016_: bool;

    let _e473 = unnamed_1.cascadeSettings[2u];
    reach = _e473;
    let _e476 = unnamed.drawThin[3u];
    let _e477 = reach;
    if (_e476 >= _e477) {
        return 1f;
    }
    let _e479 = reach;
    let _e481 = (NO_CONTACT_SHADOWS || (_e479 <= 0f));
    phi_1761_ = _e481;
    if !(_e481) {
        let _e485 = unnamed.drawLayers[1u];
        phi_1761_ = (_e485 > 0.5f);
    }
    let _e488 = phi_1761_;
    phi_1769_ = _e488;
    if !(_e488) {
        let _e490 = (*n);
        let _e491 = (*l);
        phi_1769_ = (dot(_e490, _e491) <= 0f);
    }
    let _e495 = phi_1769_;
    if _e495 {
        return 1f;
    }
    let _e496 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e496));
    let _e500 = unnamed_1.cameraViewProjection;
    let _e501 = (*p_2);
    origin = (_e500 * vec4<f32>(_e501.x, _e501.y, _e501.z, 1f));
    let _e508 = unnamed_1.cameraViewProjection;
    let _e509 = (*l);
    let _e510 = reach;
    let _e511 = (_e509 * _e510);
    delta = (_e508 * vec4<f32>(_e511.x, _e511.y, _e511.z, 0f));
    let _e517 = origin;
    let _e518 = delta;
    end = (_e517 + _e518);
    let _e521 = origin[3u];
    let _e522 = (_e521 <= 0f);
    phi_1815_ = _e522;
    if !(_e522) {
        let _e525 = end[3u];
        phi_1815_ = (_e525 <= 0f);
    }
    let _e528 = phi_1815_;
    if _e528 {
        return 1f;
    }
    let _e529 = origin;
    let _e532 = origin[3u];
    screen = (_e529.xy / vec2(_e532));
    let _e535 = end;
    let _e538 = end[3u];
    let _e541 = screen;
    let _e543 = size;
    pixels = length((((_e535.xy / vec2(_e538)) - _e541) * (_e543 * 0.5f)));
    let _e547 = pixels;
    if (_e547 <= 1f) {
        return 1f;
    }
    let _e549 = pixels;
    weight = smoothstep(1f, 4f, _e549);
    let _e551 = (*dpdx_);
    let _e552 = (*dpdy_);
    plane = cross(_e551, _e552);
    let _e554 = plane;
    let _e555 = plane;
    area = dot(_e554, _e555);
    let _e557 = area;
    if (_e557 > 0.00000000000000000001f) {
        let _e559 = plane;
        let _e560 = area;
        local_1 = (_e559 * inverseSqrt(_e560));
    } else {
        let _e563 = (*n);
        local_1 = _e563;
    }
    let _e564 = local_1;
    plane = _e564;
    let _e565 = plane;
    let _e566 = (*l);
    if (dot(_e565, _e566) < 0f) {
        let _e569 = plane;
        plane = -(_e569);
    }
    let _e571 = reach;
    let _e573 = (*dpdx_);
    let _e575 = (*dpdy_);
    clearance = max((0.01f * _e571), (0.1f * min(length(_e573), length(_e575))));
    let _e580 = origin;
    let _e582 = unnamed_1.cameraViewProjection;
    let _e583 = plane;
    let _e584 = reach;
    let _e586 = (_e583 * (0.02f * _e584));
    start = (_e580 + (_e582 * vec4<f32>(_e586.x, _e586.y, _e586.z, 0f)));
    k = 1i;
    loop {
        let _e593 = k;
        if (_e593 <= 8i) {
            let _e595 = k;
            t = (f32(_e595) / 8f);
            let _e598 = t;
            let _e599 = reach;
            let _e603 = unnamed.drawThin[3u];
            if ((_e598 * _e599) <= _e603) {
                continue;
            }
            let _e605 = start;
            let _e606 = delta;
            let _e607 = t;
            clip = (_e605 + (_e606 * _e607));
            let _e611 = clip[3u];
            if (_e611 <= 0f) {
                break;
            }
            let _e613 = clip;
            let _e616 = clip[3u];
            ndc = (_e613.xyz / vec3(_e616));
            let _e619 = ndc;
            let _e623 = any((abs(_e619.xy) > vec2<f32>(1f, 1f)));
            phi_1956_ = _e623;
            if !(_e623) {
                let _e626 = ndc[2u];
                phi_1956_ = (_e626 < 0f);
            }
            let _e629 = phi_1956_;
            phi_1963_ = _e629;
            if !(_e629) {
                let _e632 = ndc[2u];
                phi_1963_ = (_e632 > 1f);
            }
            let _e635 = phi_1963_;
            if _e635 {
                break;
            }
            let _e636 = ndc;
            let _e641 = size;
            let _e643 = size;
            let _e650 = size;
            uv = ((floor(clamp((((_e636.xy * 0.5f) + vec2(0.5f)) * _e641), vec2<f32>(0f, 0f), (_e643 - vec2(1f)))) + vec2(0.5f)) / _e650);
            let _e652 = uv;
            center = ((_e652 * 2f) - vec2(1f));
            let _e657 = uv[1u];
            uv[1u] = (1f - _e657);
            let _e660 = uv;
            let _e661 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e660, 0f);
            d = _e661.x;
            let _e663 = d;
            let _e665 = ndc[2u];
            if (_e663 <= _e665) {
                continue;
            }
            let _e669 = unnamed.drawLayers[3u];
            let _e670 = (_e669 > 0.5f);
            phi_2016_ = _e670;
            if _e670 {
                let _e671 = d;
                phi_2016_ = ((bitcast<u32>(_e671) & 1u) != 0u);
            }
            let _e676 = phi_2016_;
            if _e676 {
                continue;
            }
            let _e677 = uv;
            let _e678 = size;
            let _e680 = gl_FragCoord_1;
            offset = ((_e677 * _e678) - _e680.xy);
            let _e684 = gl_FragCoord_1[2u];
            let _e685 = (*depthSlope);
            let _e686 = offset;
            expected = (_e684 + dot(_e685, _e686));
            let _e689 = d;
            let _e690 = expected;
            let _e694 = gl_FragCoord_1[2u];
            let _e698 = offset[0u];
            let _e702 = offset[1u];
            if (abs((_e689 - _e690)) <= ((0.0000001f + (0.000002f * _e694)) * ((1f + abs(_e698)) + abs(_e702)))) {
                continue;
            }
            let _e708 = unnamed_1.cameraInverse;
            let _e709 = center;
            let _e710 = d;
            hit = (_e708 * vec4<f32>(_e709.x, _e709.y, _e710, 1f));
            let _e716 = hit[3u];
            let _e717 = hit;
            let _e720 = (_e717.xyz / vec3(_e716));
            hit[0u] = _e720.x;
            hit[1u] = _e720.y;
            hit[2u] = _e720.z;
            let _e727 = hit;
            let _e729 = (*p_2);
            let _e731 = plane;
            let _e733 = clearance;
            if (dot((_e727.xyz - _e729), _e731) <= _e733) {
                continue;
            }
            let _e735 = (*p_2);
            let _e736 = plane;
            let _e738 = (*l);
            let _e739 = t;
            let _e742 = reach;
            q_1 = (_e735 + (((_e736 * 0.02f) + (_e738 * _e739)) * _e742));
            let _e746 = unnamed.camera;
            let _e748 = q_1;
            let _e751 = unnamed.camera;
            let _e753 = hit;
            gap = (distance(_e746.xyz, _e748) - distance(_e751.xyz, _e753.xyz));
            let _e757 = gap;
            let _e758 = reach;
            let _e761 = gap;
            let _e762 = reach;
            if ((_e757 > (0.01f * _e758)) && (_e761 < _e762)) {
                let _e765 = k;
                let _e769 = weight;
                return mix(1f, (f32((_e765 - 1i)) / 8f), _e769);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e771 = k;
            k = (_e771 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e442 = (*gap_1);
    if (_e442 <= 0f) {
        local_2 = 1f;
    } else {
        let _e444 = (*gap_1);
        let _e446 = lightDepth;
        local_2 = exp((-(_e444) / max(_e446, 0.000001f)));
    }
    let _e450 = local_2;
    return _e450;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e440 = lightDepth;
    return (_e440 > 0f);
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

    let _e537 = (*i);
    let _e540 = unnamed_1.cascadeTexels[_e537];
    texel = _e540;
    let _e543 = unnamed_1.cascadeView[3u];
    count = _e543;
    let _e544 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e544).y);
    let _e550 = unnamed_1.cascadeSettings[1u];
    let _e551 = texel;
    let _e552 = size_1;
    let _e555 = size_1;
    radius = max((_e550 / (_e551 * _e552)), (1.5f / _e555));
    let _e558 = (*i);
    let _e561 = unnamed_1.cascadeMatrices[_e558];
    m = _e561;
    let _e562 = m;
    let _e563 = (*p_3);
    let _e564 = (*n_1);
    let _e565 = texel;
    let _e568 = (_e563 + (_e564 * (1.4f * _e565)));
    c_1 = (_e562 * vec4<f32>(_e568.x, _e568.y, _e568.z, 1f));
    let _e574 = m;
    let _e575 = (*dpdx_1);
    ex = (_e574 * vec4<f32>(_e575.x, _e575.y, _e575.z, 0f)).xyz;
    let _e582 = m;
    let _e583 = (*dpdy_1);
    ey = (_e582 * vec4<f32>(_e583.x, _e583.y, _e583.z, 0f)).xyz;
    let _e590 = ex;
    ux = (_e590.xy * 0.5f);
    let _e593 = ey;
    uy = (_e593.xy * 0.5f);
    let _e596 = c_1;
    uv_1 = ((_e596.xy * 0.5f) + vec2(0.5f));
    let _e602 = uv_1[1u];
    uv_1[1u] = (1f - _e602);
    let _e606 = ux[1u];
    ux[1u] = -(_e606);
    let _e610 = uy[1u];
    uy[1u] = -(_e610);
    let _e614 = ux[0u];
    let _e616 = uy[1u];
    let _e619 = ux[1u];
    let _e621 = uy[0u];
    det = ((_e614 * _e616) - (_e619 * _e621));
    let _e624 = det;
    if (abs(_e624) > 0.00000000000001f) {
        let _e628 = ex[2u];
        let _e630 = uy[1u];
        let _e633 = ey[2u];
        let _e635 = ux[1u];
        let _e639 = ey[2u];
        let _e641 = ux[0u];
        let _e644 = ex[2u];
        let _e646 = uy[0u];
        let _e650 = det;
        local_3 = (vec2<f32>(((_e628 * _e630) - (_e633 * _e635)), ((_e639 * _e641) - (_e644 * _e646))) / vec2(_e650));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e653 = local_3;
    slope = _e653;
    let _e654 = radius;
    let _e656 = texel;
    let _e658 = size_1;
    let _e660 = (*i);
    let _e663 = unnamed_1.cascadeDepths[_e660];
    limit = ((((4f * _e654) * _e656) * _e658) / _e663);
    let _e666 = c_1[2u];
    let _e667 = texel;
    let _e669 = (*i);
    let _e672 = unnamed_1.cascadeDepths[_e669];
    let _e675 = slope;
    let _e677 = size_1;
    let _e679 = limit;
    z = ((_e666 - ((0.6f * _e667) / _e672)) - min((length(_e675) / _e677), _e679));
    let _e682 = size_1;
    lo = vec2((0.5f / _e682));
    let _e685 = lo;
    hi = (vec2<f32>(1f, 1f) - _e685);
    v = 0f;
    let _e687 = entersSurface_u0028_();
    lightEnters = _e687;
    let _e688 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e688);
    let _e690 = uv_1;
    let _e691 = offset_1;
    let _e693 = lo;
    let _e694 = hi;
    q_2 = clamp((_e690 + _e691), _e693, _e694);
    let _e696 = z;
    let _e697 = slope;
    let _e698 = offset_1;
    let _e700 = limit;
    let _e702 = limit;
    plane_1 = (_e696 + clamp(dot(_e697, _e698), -(_e700), _e702));
    let _e705 = (*i);
    let _e708 = q_2[0u];
    let _e710 = count;
    let _e713 = q_2[1u];
    let _e715 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e705) + _e708) / _e710), _e713), 0f);
    d_1 = _e715.x;
    let _e717 = lightEnters;
    if _e717 {
        let _e718 = plane_1;
        let _e719 = d_1;
        let _e721 = (*i);
        let _e724 = unnamed_1.cascadeDepths[_e721];
        param_4 = ((_e718 - _e719) * _e724);
        let _e726 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e726;
    } else {
        let _e727 = plane_1;
        let _e728 = d_1;
        local_4 = step(_e727, _e728);
    }
    let _e730 = local_4;
    let _e731 = v;
    v = (_e731 + _e730);
    let _e733 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e733);
    let _e735 = uv_1;
    let _e736 = offset_2;
    let _e738 = lo;
    let _e739 = hi;
    q_3 = clamp((_e735 + _e736), _e738, _e739);
    let _e741 = z;
    let _e742 = slope;
    let _e743 = offset_2;
    let _e745 = limit;
    let _e747 = limit;
    plane_2 = (_e741 + clamp(dot(_e742, _e743), -(_e745), _e747));
    let _e750 = (*i);
    let _e753 = q_3[0u];
    let _e755 = count;
    let _e758 = q_3[1u];
    let _e760 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e750) + _e753) / _e755), _e758), 0f);
    d_2 = _e760.x;
    let _e762 = lightEnters;
    if _e762 {
        let _e763 = plane_2;
        let _e764 = d_2;
        let _e766 = (*i);
        let _e769 = unnamed_1.cascadeDepths[_e766];
        param_5 = ((_e763 - _e764) * _e769);
        let _e771 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e771;
    } else {
        let _e772 = plane_2;
        let _e773 = d_2;
        local_5 = step(_e772, _e773);
    }
    let _e775 = local_5;
    let _e776 = v;
    v = (_e776 + _e775);
    let _e778 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e778);
    let _e780 = uv_1;
    let _e781 = offset_3;
    let _e783 = lo;
    let _e784 = hi;
    q_4 = clamp((_e780 + _e781), _e783, _e784);
    let _e786 = z;
    let _e787 = slope;
    let _e788 = offset_3;
    let _e790 = limit;
    let _e792 = limit;
    plane_3 = (_e786 + clamp(dot(_e787, _e788), -(_e790), _e792));
    let _e795 = (*i);
    let _e798 = q_4[0u];
    let _e800 = count;
    let _e803 = q_4[1u];
    let _e805 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e795) + _e798) / _e800), _e803), 0f);
    d_3 = _e805.x;
    let _e807 = lightEnters;
    if _e807 {
        let _e808 = plane_3;
        let _e809 = d_3;
        let _e811 = (*i);
        let _e814 = unnamed_1.cascadeDepths[_e811];
        param_6 = ((_e808 - _e809) * _e814);
        let _e816 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e816;
    } else {
        let _e817 = plane_3;
        let _e818 = d_3;
        local_6 = step(_e817, _e818);
    }
    let _e820 = local_6;
    let _e821 = v;
    v = (_e821 + _e820);
    let _e823 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e823);
    let _e825 = uv_1;
    let _e826 = offset_4;
    let _e828 = lo;
    let _e829 = hi;
    q_5 = clamp((_e825 + _e826), _e828, _e829);
    let _e831 = z;
    let _e832 = slope;
    let _e833 = offset_4;
    let _e835 = limit;
    let _e837 = limit;
    plane_4 = (_e831 + clamp(dot(_e832, _e833), -(_e835), _e837));
    let _e840 = (*i);
    let _e843 = q_5[0u];
    let _e845 = count;
    let _e848 = q_5[1u];
    let _e850 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e840) + _e843) / _e845), _e848), 0f);
    d_4 = _e850.x;
    let _e852 = lightEnters;
    if _e852 {
        let _e853 = plane_4;
        let _e854 = d_4;
        let _e856 = (*i);
        let _e859 = unnamed_1.cascadeDepths[_e856];
        param_7 = ((_e853 - _e854) * _e859);
        let _e861 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e861;
    } else {
        let _e862 = plane_4;
        let _e863 = d_4;
        local_7 = step(_e862, _e863);
    }
    let _e865 = local_7;
    let _e866 = v;
    v = (_e866 + _e865);
    let _e868 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e868);
    let _e870 = uv_1;
    let _e871 = offset_5;
    let _e873 = lo;
    let _e874 = hi;
    q_6 = clamp((_e870 + _e871), _e873, _e874);
    let _e876 = z;
    let _e877 = slope;
    let _e878 = offset_5;
    let _e880 = limit;
    let _e882 = limit;
    plane_5 = (_e876 + clamp(dot(_e877, _e878), -(_e880), _e882));
    let _e885 = (*i);
    let _e888 = q_6[0u];
    let _e890 = count;
    let _e893 = q_6[1u];
    let _e895 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e885) + _e888) / _e890), _e893), 0f);
    d_5 = _e895.x;
    let _e897 = lightEnters;
    if _e897 {
        let _e898 = plane_5;
        let _e899 = d_5;
        let _e901 = (*i);
        let _e904 = unnamed_1.cascadeDepths[_e901];
        param_8 = ((_e898 - _e899) * _e904);
        let _e906 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e906;
    } else {
        let _e907 = plane_5;
        let _e908 = d_5;
        local_8 = step(_e907, _e908);
    }
    let _e910 = local_8;
    let _e911 = v;
    v = (_e911 + _e910);
    let _e913 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e913);
    let _e915 = uv_1;
    let _e916 = offset_6;
    let _e918 = lo;
    let _e919 = hi;
    q_7 = clamp((_e915 + _e916), _e918, _e919);
    let _e921 = z;
    let _e922 = slope;
    let _e923 = offset_6;
    let _e925 = limit;
    let _e927 = limit;
    plane_6 = (_e921 + clamp(dot(_e922, _e923), -(_e925), _e927));
    let _e930 = (*i);
    let _e933 = q_7[0u];
    let _e935 = count;
    let _e938 = q_7[1u];
    let _e940 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e930) + _e933) / _e935), _e938), 0f);
    d_6 = _e940.x;
    let _e942 = lightEnters;
    if _e942 {
        let _e943 = plane_6;
        let _e944 = d_6;
        let _e946 = (*i);
        let _e949 = unnamed_1.cascadeDepths[_e946];
        param_9 = ((_e943 - _e944) * _e949);
        let _e951 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e951;
    } else {
        let _e952 = plane_6;
        let _e953 = d_6;
        local_9 = step(_e952, _e953);
    }
    let _e955 = local_9;
    let _e956 = v;
    v = (_e956 + _e955);
    let _e958 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e958);
    let _e960 = uv_1;
    let _e961 = offset_7;
    let _e963 = lo;
    let _e964 = hi;
    q_8 = clamp((_e960 + _e961), _e963, _e964);
    let _e966 = z;
    let _e967 = slope;
    let _e968 = offset_7;
    let _e970 = limit;
    let _e972 = limit;
    plane_7 = (_e966 + clamp(dot(_e967, _e968), -(_e970), _e972));
    let _e975 = (*i);
    let _e978 = q_8[0u];
    let _e980 = count;
    let _e983 = q_8[1u];
    let _e985 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e975) + _e978) / _e980), _e983), 0f);
    d_7 = _e985.x;
    let _e987 = lightEnters;
    if _e987 {
        let _e988 = plane_7;
        let _e989 = d_7;
        let _e991 = (*i);
        let _e994 = unnamed_1.cascadeDepths[_e991];
        param_10 = ((_e988 - _e989) * _e994);
        let _e996 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e996;
    } else {
        let _e997 = plane_7;
        let _e998 = d_7;
        local_10 = step(_e997, _e998);
    }
    let _e1000 = local_10;
    let _e1001 = v;
    v = (_e1001 + _e1000);
    let _e1003 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e1003);
    let _e1005 = uv_1;
    let _e1006 = offset_8;
    let _e1008 = lo;
    let _e1009 = hi;
    q_9 = clamp((_e1005 + _e1006), _e1008, _e1009);
    let _e1011 = z;
    let _e1012 = slope;
    let _e1013 = offset_8;
    let _e1015 = limit;
    let _e1017 = limit;
    plane_8 = (_e1011 + clamp(dot(_e1012, _e1013), -(_e1015), _e1017));
    let _e1020 = (*i);
    let _e1023 = q_9[0u];
    let _e1025 = count;
    let _e1028 = q_9[1u];
    let _e1030 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1020) + _e1023) / _e1025), _e1028), 0f);
    d_8 = _e1030.x;
    let _e1032 = lightEnters;
    if _e1032 {
        let _e1033 = plane_8;
        let _e1034 = d_8;
        let _e1036 = (*i);
        let _e1039 = unnamed_1.cascadeDepths[_e1036];
        param_11 = ((_e1033 - _e1034) * _e1039);
        let _e1041 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1041;
    } else {
        let _e1042 = plane_8;
        let _e1043 = d_8;
        local_11 = step(_e1042, _e1043);
    }
    let _e1045 = local_11;
    let _e1046 = v;
    v = (_e1046 + _e1045);
    let _e1048 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1048);
    let _e1050 = uv_1;
    let _e1051 = offset_9;
    let _e1053 = lo;
    let _e1054 = hi;
    q_10 = clamp((_e1050 + _e1051), _e1053, _e1054);
    let _e1056 = z;
    let _e1057 = slope;
    let _e1058 = offset_9;
    let _e1060 = limit;
    let _e1062 = limit;
    plane_9 = (_e1056 + clamp(dot(_e1057, _e1058), -(_e1060), _e1062));
    let _e1065 = (*i);
    let _e1068 = q_10[0u];
    let _e1070 = count;
    let _e1073 = q_10[1u];
    let _e1075 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1065) + _e1068) / _e1070), _e1073), 0f);
    d_9 = _e1075.x;
    let _e1077 = lightEnters;
    if _e1077 {
        let _e1078 = plane_9;
        let _e1079 = d_9;
        let _e1081 = (*i);
        let _e1084 = unnamed_1.cascadeDepths[_e1081];
        param_12 = ((_e1078 - _e1079) * _e1084);
        let _e1086 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1086;
    } else {
        let _e1087 = plane_9;
        let _e1088 = d_9;
        local_12 = step(_e1087, _e1088);
    }
    let _e1090 = local_12;
    let _e1091 = v;
    v = (_e1091 + _e1090);
    let _e1093 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1093);
    let _e1095 = uv_1;
    let _e1096 = offset_10;
    let _e1098 = lo;
    let _e1099 = hi;
    q_11 = clamp((_e1095 + _e1096), _e1098, _e1099);
    let _e1101 = z;
    let _e1102 = slope;
    let _e1103 = offset_10;
    let _e1105 = limit;
    let _e1107 = limit;
    plane_10 = (_e1101 + clamp(dot(_e1102, _e1103), -(_e1105), _e1107));
    let _e1110 = (*i);
    let _e1113 = q_11[0u];
    let _e1115 = count;
    let _e1118 = q_11[1u];
    let _e1120 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1110) + _e1113) / _e1115), _e1118), 0f);
    d_10 = _e1120.x;
    let _e1122 = lightEnters;
    if _e1122 {
        let _e1123 = plane_10;
        let _e1124 = d_10;
        let _e1126 = (*i);
        let _e1129 = unnamed_1.cascadeDepths[_e1126];
        param_13 = ((_e1123 - _e1124) * _e1129);
        let _e1131 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1131;
    } else {
        let _e1132 = plane_10;
        let _e1133 = d_10;
        local_13 = step(_e1132, _e1133);
    }
    let _e1135 = local_13;
    let _e1136 = v;
    v = (_e1136 + _e1135);
    let _e1138 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1138);
    let _e1140 = uv_1;
    let _e1141 = offset_11;
    let _e1143 = lo;
    let _e1144 = hi;
    q_12 = clamp((_e1140 + _e1141), _e1143, _e1144);
    let _e1146 = z;
    let _e1147 = slope;
    let _e1148 = offset_11;
    let _e1150 = limit;
    let _e1152 = limit;
    plane_11 = (_e1146 + clamp(dot(_e1147, _e1148), -(_e1150), _e1152));
    let _e1155 = (*i);
    let _e1158 = q_12[0u];
    let _e1160 = count;
    let _e1163 = q_12[1u];
    let _e1165 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1155) + _e1158) / _e1160), _e1163), 0f);
    d_11 = _e1165.x;
    let _e1167 = lightEnters;
    if _e1167 {
        let _e1168 = plane_11;
        let _e1169 = d_11;
        let _e1171 = (*i);
        let _e1174 = unnamed_1.cascadeDepths[_e1171];
        param_14 = ((_e1168 - _e1169) * _e1174);
        let _e1176 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1176;
    } else {
        let _e1177 = plane_11;
        let _e1178 = d_11;
        local_14 = step(_e1177, _e1178);
    }
    let _e1180 = local_14;
    let _e1181 = v;
    v = (_e1181 + _e1180);
    let _e1183 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1183);
    let _e1185 = uv_1;
    let _e1186 = offset_12;
    let _e1188 = lo;
    let _e1189 = hi;
    q_13 = clamp((_e1185 + _e1186), _e1188, _e1189);
    let _e1191 = z;
    let _e1192 = slope;
    let _e1193 = offset_12;
    let _e1195 = limit;
    let _e1197 = limit;
    plane_12 = (_e1191 + clamp(dot(_e1192, _e1193), -(_e1195), _e1197));
    let _e1200 = (*i);
    let _e1203 = q_13[0u];
    let _e1205 = count;
    let _e1208 = q_13[1u];
    let _e1210 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1200) + _e1203) / _e1205), _e1208), 0f);
    d_12 = _e1210.x;
    let _e1212 = lightEnters;
    if _e1212 {
        let _e1213 = plane_12;
        let _e1214 = d_12;
        let _e1216 = (*i);
        let _e1219 = unnamed_1.cascadeDepths[_e1216];
        param_15 = ((_e1213 - _e1214) * _e1219);
        let _e1221 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1221;
    } else {
        let _e1222 = plane_12;
        let _e1223 = d_12;
        local_15 = step(_e1222, _e1223);
    }
    let _e1225 = local_15;
    let _e1226 = v;
    v = (_e1226 + _e1225);
    let _e1228 = v;
    return (_e1228 / 12f);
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

    let _e464 = (*p_4);
    let _e466 = unnamed.camera;
    let _e470 = unnamed_1.cascadeView;
    depth = dot((_e464 - _e466.xyz), _e470.xyz);
    let _e475 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e475);
    let _e479 = unnamed_1.cascadeSettings[3u];
    previous = _e479;
    i_1 = 0i;
    loop {
        let _e480 = i_1;
        if (_e480 < 4i) {
            let _e482 = i_1;
            let _e483 = count_1;
            if (_e482 >= _e483) {
                break;
            }
            let _e485 = i_1;
            let _e488 = unnamed_1.cascadeSplits[_e485];
            split = _e488;
            let _e489 = depth;
            let _e490 = split;
            if (_e489 <= _e490) {
                let _e492 = i_1;
                param_16 = _e492;
                let _e493 = (*p_4);
                param_17 = _e493;
                let _e494 = (*n_2);
                param_18 = _e494;
                let _e495 = (*dpdx_2);
                param_19 = _e495;
                let _e496 = (*dpdy_2);
                param_20 = _e496;
                let _e497 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e497;
                let _e498 = split;
                let _e499 = previous;
                let _e503 = unnamed_1.cascadeSettings[0u];
                band = ((_e498 - _e499) * _e503);
                let _e505 = band;
                if (_e505 > 0f) {
                    let _e507 = split;
                    let _e508 = band;
                    let _e510 = split;
                    let _e511 = depth;
                    local_16 = smoothstep((_e507 - _e508), _e510, _e511);
                } else {
                    local_16 = 0f;
                }
                let _e513 = local_16;
                f_1 = _e513;
                let _e514 = f_1;
                if (_e514 > 0f) {
                    let _e516 = v_1;
                    let _e517 = i_1;
                    let _e519 = count_1;
                    if ((_e517 + 1i) < _e519) {
                        let _e521 = i_1;
                        param_21 = (_e521 + 1i);
                        let _e523 = (*p_4);
                        param_22 = _e523;
                        let _e524 = (*n_2);
                        param_23 = _e524;
                        let _e525 = (*dpdx_2);
                        param_24 = _e525;
                        let _e526 = (*dpdy_2);
                        param_25 = _e526;
                        let _e527 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e527;
                    } else {
                        local_17 = 1f;
                    }
                    let _e528 = local_17;
                    let _e529 = f_1;
                    v_1 = mix(_e516, _e528, _e529);
                }
                let _e531 = v_1;
                return _e531;
            }
            let _e532 = split;
            previous = _e532;
            continue;
        } else {
            break;
        }
        continuing {
            let _e533 = i_1;
            i_1 = (_e533 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e446 = (*uv_2);
    let _e447 = textureSample(shadowMapTexture, shadowMapSampler, _e446);
    d_13 = _e447.x;
    let _e449 = entersSurface_u0028_();
    if _e449 {
        let _e450 = (*z_1);
        let _e451 = d_13;
        let _e453 = (*range);
        param_26 = ((_e450 - _e451) * _e453);
        let _e455 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e455;
    } else {
        let _e456 = (*z_1);
        let _e457 = d_13;
        local_18 = step(_e456, _e457);
    }
    let _e459 = local_18;
    return _e459;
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
    var phi_592_: bool;
    var phi_599_: bool;

    let _e464 = (*p_5);
    let _e466 = (*p_5);
    edge = min(_e464.xy, (vec2(1f) - _e466.xy));
    let _e472 = edge[0u];
    let _e474 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e472, _e474));
    let _e477 = fade;
    let _e478 = (_e477 == 0f);
    phi_592_ = _e478;
    if !(_e478) {
        let _e481 = (*p_5)[2u];
        phi_592_ = (_e481 < 0f);
    }
    let _e484 = phi_592_;
    phi_599_ = _e484;
    if !(_e484) {
        let _e487 = (*p_5)[2u];
        phi_599_ = (_e487 > 1f);
    }
    let _e490 = phi_599_;
    if _e490 {
        return 1f;
    }
    let _e491 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e491)));
    let _e497 = (*p_5)[2u];
    z_2 = (_e497 - 0.00024f);
    range_1 = 0f;
    let _e502 = unnamed.drawLightProjection[0][2u];
    let _e506 = unnamed.drawLightProjection[1][2u];
    let _e510 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e502, _e506, _e510)), 0.000001f));
    let _e515 = z_2;
    param_27 = _e515;
    let _e516 = (*p_5);
    param_28 = _e516.xy;
    let _e518 = range_1;
    param_29 = _e518;
    let _e519 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e519;
    let _e520 = d_14;
    a_1 = (_e520 * vec2<f32>(0.53f, 1.23f));
    let _e522 = d_14;
    b = (_e522 * vec2<f32>(1.23f, -0.53f));
    let _e524 = (*p_5);
    let _e526 = a_1;
    let _e528 = z_2;
    param_30 = _e528;
    param_31 = (_e524.xy + _e526);
    let _e529 = range_1;
    param_32 = _e529;
    let _e530 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e531 = (*p_5);
    let _e533 = a_1;
    let _e535 = z_2;
    param_33 = _e535;
    param_34 = (_e531.xy - _e533);
    let _e536 = range_1;
    param_35 = _e536;
    let _e537 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e539 = v_2;
    v_2 = (_e539 + (_e530 + _e537));
    let _e541 = (*p_5);
    let _e543 = b;
    let _e545 = z_2;
    param_36 = _e545;
    param_37 = (_e541.xy + _e543);
    let _e546 = range_1;
    param_38 = _e546;
    let _e547 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e548 = (*p_5);
    let _e550 = b;
    let _e552 = z_2;
    param_39 = _e552;
    param_40 = (_e548.xy - _e550);
    let _e553 = range_1;
    param_41 = _e553;
    let _e554 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e556 = v_2;
    v_2 = (_e556 + (_e547 + _e554));
    let _e558 = v_2;
    let _e560 = fade;
    return mix(1f, (_e558 * 0.2f), _e560);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e449 = (*at);
    (*at) = clamp(_e449, 0f, 8f);
    let _e451 = (*at);
    k_1 = min(i32(_e451), 7i);
    let _e454 = k_1;
    if (_e454 == 0i) {
        local_19 = 0f;
    } else {
        let _e456 = k_1;
        if (_e456 <= 4i) {
            let _e458 = k_1;
            let _e461 = (*smokeNear)[(_e458 - 1i)];
            local_20 = _e461;
        } else {
            let _e462 = k_1;
            let _e465 = (*smokeFar)[(_e462 - 5i)];
            local_20 = _e465;
        }
        let _e466 = local_20;
        local_19 = _e466;
    }
    let _e467 = local_19;
    before = _e467;
    let _e468 = k_1;
    if (_e468 < 4i) {
        let _e470 = k_1;
        let _e472 = (*smokeNear)[_e470];
        local_21 = _e472;
    } else {
        let _e473 = k_1;
        let _e476 = (*smokeFar)[(_e473 - 4i)];
        local_21 = _e476;
    }
    let _e477 = local_21;
    smokeAfter = _e477;
    let _e478 = before;
    let _e479 = smokeAfter;
    let _e480 = (*at);
    let _e481 = k_1;
    return exp(-(mix(_e478, _e479, (_e480 - f32(_e481)))));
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
    var phi_2495_: bool;
    var phi_2534_: bool;
    var phi_2545_: bool;

    phi_2495_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e462 = unnamed_1.smokeMap[3i][2u];
        phi_2495_ = (_e462 < 0.5f);
    }
    let _e465 = phi_2495_;
    if _e465 {
        return 1f;
    }
    let _e468 = unnamed_1.smokeMap[2i];
    let _e469 = (*p_6);
    at_1 = dot(_e468, vec4<f32>(_e469.x, _e469.y, _e469.z, 1f));
    let _e477 = unnamed_1.smokeMap[0i];
    let _e478 = (*p_6);
    let _e486 = unnamed_1.smokeMap[1i];
    let _e487 = (*p_6);
    uv_3 = vec2<f32>(dot(_e477, vec4<f32>(_e478.x, _e478.y, _e478.z, 1f)), dot(_e486, vec4<f32>(_e487.x, _e487.y, _e487.z, 1f)));
    let _e494 = at_1;
    let _e495 = (_e494 <= 0f);
    phi_2534_ = _e495;
    if !(_e495) {
        let _e497 = uv_3;
        phi_2534_ = any((_e497 < vec2<f32>(0f, 0f)));
    }
    let _e501 = phi_2534_;
    phi_2545_ = _e501;
    if !(_e501) {
        let _e503 = uv_3;
        let _e507 = unnamed_1.smokeMap[3i][1u];
        phi_2545_ = any((_e503 >= vec2((_e507 - 1f))));
    }
    let _e513 = phi_2545_;
    if _e513 {
        return 1f;
    }
    let _e514 = uv_3;
    a_2 = vec2<i32>(_e514);
    side = vec2<i32>(2i, 1i);
    let _e519 = unnamed_1.smokeMap[3i][0u];
    let _e522 = a_2;
    let _e523 = side;
    corner = (vec2<i32>(i32(_e519), 0i) + (_e522 * _e523));
    let _e526 = uv_3;
    let _e527 = a_2;
    f_2 = (_e526 - vec2<f32>(_e527));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e530 = n_3;
        if (_e530 < 4i) {
            let _e532 = n_3;
            let _e534 = n_3;
            smokeStep = vec2<i32>((_e532 & 1i), (_e534 >> u32(1i)));
            let _e538 = corner;
            let _e539 = smokeStep;
            let _e540 = side;
            texel_1 = (_e538 + (_e539 * _e540));
            let _e544 = smokeStep[0u];
            if (_e544 == 1i) {
                let _e547 = f_2[0u];
                local_22 = _e547;
            } else {
                let _e549 = f_2[0u];
                local_22 = (1f - _e549);
            }
            let _e551 = local_22;
            let _e553 = smokeStep[1u];
            if (_e553 == 1i) {
                let _e556 = f_2[1u];
                local_23 = _e556;
            } else {
                let _e558 = f_2[1u];
                local_23 = (1f - _e558);
            }
            let _e560 = local_23;
            share = (_e551 * _e560);
            let _e562 = share;
            let _e563 = texel_1;
            let _e564 = textureLoad(localLightDataTexture, _e563, 0i);
            let _e566 = smokeNear_1;
            smokeNear_1 = (_e566 + (_e564 * _e562));
            let _e568 = share;
            let _e569 = texel_1;
            let _e571 = textureLoad(localLightDataTexture, (_e569 + vec2<i32>(1i, 0i)), 0i);
            let _e573 = smokeFar_1;
            smokeFar_1 = (_e573 + (_e571 * _e568));
            continue;
        } else {
            break;
        }
        continuing {
            let _e575 = n_3;
            n_3 = (_e575 + 1i);
        }
    }
    let _e577 = smokeNear_1;
    param_42 = _e577;
    let _e578 = smokeFar_1;
    param_43 = _e578;
    let _e579 = at_1;
    param_44 = _e579;
    let _e580 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e580;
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
    var phi_2231_: bool;
    var phi_2238_: bool;
    var phi_2245_: bool;

    phi_2231_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e456 = (*layer)[1u];
        phi_2231_ = (_e456 <= 0f);
    }
    let _e459 = phi_2231_;
    phi_2238_ = _e459;
    if !(_e459) {
        let _e462 = (*map)[3u];
        phi_2238_ = (_e462 <= 0f);
    }
    let _e465 = phi_2238_;
    phi_2245_ = _e465;
    if !(_e465) {
        let _e468 = (*l_1)[1u];
        phi_2245_ = (_e468 <= 0.01f);
    }
    let _e471 = phi_2245_;
    if _e471 {
        return 1f;
    }
    let _e473 = (*p_7)[1u];
    let _e475 = (*layer)[0u];
    let _e478 = (*layer)[1u];
    h = max(((_e473 - _e475) / _e478), 0f);
    let _e481 = h;
    if (_e481 >= 1f) {
        return 1f;
    }
    let _e483 = (*p_7);
    let _e485 = (*l_1);
    let _e488 = (*layer)[0u];
    let _e490 = (*p_7)[1u];
    let _e493 = (*l_1)[1u];
    let _e497 = (*layer);
    let _e501 = (*map)[0u];
    at_2 = ((((_e483.xz + (_e485.xz * ((_e488 - _e490) / _e493))) - _e497.zw) * _e501) - vec2(0.5f));
    let _e505 = at_2;
    side_1 = abs(((_e505 / vec2(127.5f)) - vec2(1f)));
    let _e512 = side_1[0u];
    let _e514 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e512, _e514)));
    let _e519 = (*map)[2u];
    light_2 = _e519;
    let _e520 = inside;
    if (_e520 > 0f) {
        let _e522 = at_2;
        let _e525 = (*map)[1u];
        texel_2 = (vec2<i32>(_e522) + vec2<i32>(i32(_e525), 0i));
        let _e529 = at_2;
        f_3 = fract(_e529);
        let _e531 = texel_2;
        let _e532 = textureLoad(localLightDataTexture, _e531, 0i);
        let _e533 = texel_2;
        let _e535 = textureLoad(localLightDataTexture, (_e533 + vec2<i32>(1i, 0i)), 0i);
        let _e537 = f_3[0u];
        let _e540 = texel_2;
        let _e542 = textureLoad(localLightDataTexture, (_e540 + vec2<i32>(0i, 1i)), 0i);
        let _e543 = texel_2;
        let _e545 = textureLoad(localLightDataTexture, (_e543 + vec2<i32>(1i, 1i)), 0i);
        let _e547 = f_3[0u];
        let _e551 = f_3[1u];
        depth_1 = mix(mix(_e532, _e535, vec4(_e537)), mix(_e542, _e545, vec4(_e547)), vec4(_e551));
        let _e554 = h;
        part = i32((4f * _e554));
        let _e557 = light_2;
        let _e558 = part;
        let _e560 = depth_1[_e558];
        let _e561 = part;
        if (_e561 < 3i) {
            let _e563 = part;
            let _e566 = depth_1[(_e563 + 1i)];
            local_24 = _e566;
        } else {
            local_24 = 0f;
        }
        let _e567 = local_24;
        let _e568 = h;
        let _e574 = inside;
        light_2 = mix(_e557, exp(-(mix(_e560, _e567, fract((4f * _e568))))), _e574);
    }
    let _e576 = light_2;
    let _e578 = (*map)[3u];
    return mix(1f, _e576, _e578);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e444 = (*v_3);
    let _e445 = (*v_3);
    length2_ = dot(_e444, _e445);
    let _e447 = length2_;
    if (_e447 > 0.00000000000000000001f) {
        let _e449 = (*v_3);
        let _e450 = length2_;
        local_25 = (_e449 * inverseSqrt(_e450));
    } else {
        let _e453 = (*fallback);
        local_25 = _e453;
    }
    let _e454 = local_25;
    return _e454;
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
    var phi_2934_: bool;

    let _e482 = unnamed.sun;
    param_45 = _e482.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e484 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e484;
    let _e485 = world_1;
    param_47 = _e485;
    let _e486 = l_2;
    param_48 = _e486;
    let _e488 = unnamed_1.cloudLayer;
    param_49 = _e488;
    let _e490 = unnamed_1.cloudMap;
    param_50 = _e490;
    let _e491 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e491;
    let _e492 = world_1;
    let _e493 = smokeBall;
    let _e497 = smokeBall[3u];
    let _e498 = l_2;
    param_51 = ((_e492 + _e493.xyz) + (_e498 * _e497));
    let _e501 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e502 = clouds;
    clouds = (_e502 * _e501);
    let _e506 = unnamed.drawLayers[2u];
    if (_e506 > 0.5f) {
        let _e508 = clouds;
        return _e508;
    }
    phi_2934_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e512 = unnamed_1.cascadeView[3u];
        phi_2934_ = (_e512 < 0.5f);
    }
    let _e515 = phi_2934_;
    if _e515 {
        let _e517 = unnamed.drawLightProjection;
        let _e518 = world_1;
        let _e519 = surfaceNormal_1;
        let _e521 = (_e518 + (_e519 * 0.022f));
        shadowCoord = (_e517 * vec4<f32>(_e521.x, _e521.y, _e521.z, 1f)).xyz;
        let _e528 = shadowCoord;
        let _e532 = ((_e528.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e532.x;
        shadowCoord[1u] = _e532.y;
        let _e537 = entersSurface_u0028_();
        if _e537 {
            let _e539 = unnamed.drawLightProjection;
            let _e540 = world_1;
            let _e541 = shadowOffset;
            let _e542 = (_e540 + _e541);
            param_52 = (((_e539 * vec4<f32>(_e542.x, _e542.y, _e542.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e551 = visibility_u0028_vf3_u003b((&param_52));
            let _e552 = clouds;
            return (_e551 * _e552);
        }
        let _e554 = (*through);
        if (_e554 > 0f) {
            let _e556 = shadowCoord;
            let _e558 = unnamed.drawLightProjection;
            let _e559 = l_2;
            let _e560 = (*through);
            let _e561 = (_e559 * _e560);
            param_53 = (_e556 + ((_e558 * vec4<f32>(_e561.x, _e561.y, _e561.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e570 = visibility_u0028_vf3_u003b((&param_53));
            let _e571 = clouds;
            return (_e570 * _e571);
        }
        let _e573 = shadowCoord;
        param_54 = _e573;
        let _e574 = visibility_u0028_vf3_u003b((&param_54));
        let _e575 = clouds;
        return (_e574 * _e575);
    }
    let _e577 = (*n_4);
    let _e578 = l_2;
    if (dot(_e577, _e578) < 0f) {
        let _e581 = (*n_4);
        local_26 = -(_e581);
    } else {
        let _e583 = (*n_4);
        local_26 = _e583;
    }
    let _e584 = local_26;
    b_1 = _e584;
    let _e585 = entersSurface_u0028_();
    lightEnters_1 = _e585;
    let _e586 = lightEnters_1;
    if _e586 {
        let _e587 = world_1;
        let _e588 = shadowOffset;
        param_55 = (_e587 + _e588);
        let _e590 = l_2;
        param_56 = _e590;
        let _e591 = (*dpdx_3);
        param_57 = _e591;
        let _e592 = (*dpdy_3);
        param_58 = _e592;
        let _e593 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e594 = clouds;
        return (_e593 * _e594);
    }
    let _e596 = (*through);
    if (_e596 > 0f) {
        let _e598 = world_1;
        let _e599 = l_2;
        let _e600 = (*through);
        param_59 = (_e598 + (_e599 * _e600));
        let _e603 = b_1;
        param_60 = _e603;
        let _e604 = (*dpdx_3);
        param_61 = _e604;
        let _e605 = (*dpdy_3);
        param_62 = _e605;
        let _e606 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e607 = clouds;
        return (_e606 * _e607);
    }
    let _e609 = world_1;
    param_63 = _e609;
    let _e610 = b_1;
    param_64 = _e610;
    let _e611 = (*dpdx_3);
    param_65 = _e611;
    let _e612 = (*dpdy_3);
    param_66 = _e612;
    let _e613 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e613;
    let _e614 = mapped;
    if (_e614 > 0f) {
        let _e616 = mapped;
        let _e617 = world_1;
        param_67 = _e617;
        let _e618 = b_1;
        param_68 = _e618;
        let _e619 = l_2;
        param_69 = _e619;
        let _e620 = (*dpdx_3);
        param_70 = _e620;
        let _e621 = (*dpdy_3);
        param_71 = _e621;
        let _e622 = (*depthSlope_1);
        param_72 = _e622;
        let _e623 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e625 = clouds;
        local_27 = ((_e616 * _e623) * _e625);
    } else {
        local_27 = 0f;
    }
    let _e627 = local_27;
    return _e627;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e441 = (*c_2);
    (*c_2) = clamp(_e441, vec3(0f), vec3(1f));
    let _e445 = (*c_2);
    let _e450 = (*c_2);
    let _e452 = (*c_2);
    return select(((pow(_e445, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e450 * 12.92f), (_e452 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e444 = unnamed_1.bakedLight[0i];
    let _e447 = (*x);
    let _e448 = (*y);
    let _e451 = textureLoad(environmentMapTexture, (vec2<i32>(_e444.xy) + vec2<i32>(_e447, _e448)), 0i);
    return _e451;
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
    var phi_5303_: bool;
    var phi_5310_: bool;

    let _e463 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e463.xyz);
    phi_5303_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e470 = unnamed_1.bakedLight[0i][2u];
        phi_5303_ = (_e470 < 0.5f);
    }
    let _e473 = phi_5303_;
    phi_5310_ = _e473;
    if !(_e473) {
        let _e476 = count_2[0u];
        phi_5310_ = (_e476 < 1i);
    }
    let _e479 = phi_5310_;
    if _e479 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e480 = world_1;
    let _e483 = unnamed_1.bakedLight[1i];
    let _e488 = unnamed_1.bakedLight[2i];
    cell = ((_e480 - _e483.xyz) / _e488.xyz);
    let _e491 = count_2;
    last = vec3<f32>((_e491 - vec3(1i)));
    let _e495 = cell;
    let _e497 = cell;
    let _e498 = last;
    beyond = max(-(_e495), (_e497 - _e498));
    let _e502 = beyond[0u];
    let _e504 = beyond[1u];
    let _e506 = beyond[2u];
    if (max(_e502, max(_e504, _e506)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e510 = cell;
    let _e514 = last;
    at_3 = vec3<i32>(clamp(floor((_e510 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e514));
    let _e520 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e520) / 8i);
    let _e524 = at_3[2u];
    let _e526 = count_2[1u];
    let _e529 = at_3[1u];
    let _e532 = count_2[0u];
    let _e535 = at_3[0u];
    index = ((((_e524 * _e526) + _e529) * _e532) + _e535);
    let _e537 = index;
    let _e538 = columns;
    x_1 = ((_e537 - (i32(floor((f32(_e537) / f32(_e538)))) * _e538)) * 8i);
    let _e550 = unnamed_1.bakedLight[1i][3u];
    let _e552 = index;
    let _e553 = columns;
    y_1 = (i32(_e550) + ((_e552 / _e553) * 9i));
    let _e557 = x_1;
    param_73 = (_e557 + 3i);
    let _e559 = y_1;
    param_74 = _e559;
    let _e560 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e560.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e563 = (*n_5);
    across = vec4<f32>(1f, _e563.x, _e563.y, _e563.z);
    let _e568 = x_1;
    param_75 = _e568;
    let _e569 = y_1;
    param_76 = _e569;
    let _e570 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e571 = across;
    let _e573 = x_1;
    param_77 = (_e573 + 1i);
    let _e575 = y_1;
    param_78 = _e575;
    let _e576 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e577 = across;
    let _e579 = x_1;
    param_79 = (_e579 + 2i);
    let _e581 = y_1;
    param_80 = _e581;
    let _e582 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e583 = across;
    light_3 = vec3<f32>(dot(_e570, _e571), dot(_e576, _e577), dot(_e582, _e583));
    let _e586 = light_3;
    let _e590 = unnamed_1.skyLight[1i];
    let _e595 = unnamed.sun[3u];
    param_81 = ((max(_e586, vec3<f32>(0f, 0f, 0f)) * _e590.xyz) * _e595);
    let _e597 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e597;
}

fn debugDraw_u0028_() -> i32 {
    let _e441 = surfaceMode[2u];
    return i32(_e441);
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
    let _e455 = (*view);
    if (_e455 == 1i) {
        let _e457 = (*base);
        param_82 = _e457;
        let _e458 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e458;
    } else {
        let _e459 = (*view);
        if (_e459 == 2i) {
            let _e461 = (*n_6);
            c_3 = clamp(((_e461 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e468 = (*view);
            if (_e468 == 3i) {
                let _e470 = (*roughness);
                c_3 = vec3(_e470);
            } else {
                let _e472 = (*view);
                if (_e472 == 4i) {
                    let _e474 = world_1;
                    let _e476 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e474, _e476.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e485 = (*view);
                    if (_e485 == 5i) {
                        let _e487 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e487 + 1i)) * 10368889u) & 16777215u);
                        let _e492 = id;
                        let _e496 = id;
                        let _e501 = id;
                        c_3 = (vec3<f32>(f32((_e492 >> u32(16i))), f32(((_e496 >> u32(8i)) & 255u)), f32((_e501 & 255u))) / vec3(255f));
                    } else {
                        let _e507 = (*view);
                        if (_e507 == 6i) {
                            let _e509 = (*direct);
                            param_83 = _e509;
                            let _e510 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e510;
                        } else {
                            let _e511 = (*view);
                            if (_e511 == 7i) {
                                let _e513 = (*indirect);
                                param_84 = _e513;
                                let _e514 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e514;
                            } else {
                                let _e515 = (*view);
                                if (_e515 == 8i) {
                                    let _e517 = (*reflection);
                                    param_85 = _e517;
                                    let _e518 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e518;
                                } else {
                                    let _e519 = (*view);
                                    if (_e519 == 9i) {
                                        let _e521 = (*shadow);
                                        c_3 = vec3(_e521);
                                    } else {
                                        let _e523 = (*view);
                                        if (_e523 == 12i) {
                                            let _e525 = (*n_6);
                                            param_86 = _e525;
                                            let _e526 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e526;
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
    let _e527 = c_3;
    return vec4<f32>(_e527.x, _e527.y, _e527.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e445 = unnamed.sun[3u];
    let _e446 = (*c_4);
    (*c_4) = (_e446 * _e445);
    let _e448 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e448 - vec3(0.68f)));
    let _e452 = (*c_4);
    let _e454 = toe;
    let _e456 = toe;
    (*c_4) = (min(_e452, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e454 * 0.34f) / (_e456 + vec3(0.34f))));
    let _e461 = (*c_4);
    (*c_4) = (((_e461 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e467 = (*c_4);
    let _e470 = (*c_4);
    (*c_4) = mix(vec3(dot(_e467, vec3<f32>(0.24f, 0.67f, 0.09f))), _e470, vec3(1.11f));
    let _e474 = (*c_4)[2u];
    let _e478 = (*c_4);
    (*c_4) = (_e478 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e474))));
    let _e480 = (*c_4);
    let _e481 = (*ndc_1);
    let _e482 = (*ndc_1);
    return (_e480 * (1f - (0.105f * dot(_e481, _e482))));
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

    let _e453 = (*dir)[1u];
    up = max(_e453, 0f);
    let _e456 = unnamed.fog;
    let _e458 = up;
    c_5 = mix(_e456.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e458)));
    let _e462 = c_5;
    let _e463 = up;
    c_5 = mix(_e462, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e463)));
    let _e467 = (*light_4);
    halo = pow(_e467, 9f);
    let _e469 = halo;
    let _e471 = c_5;
    c_5 = (_e471 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e469));
    let _e473 = (*dir);
    let _e475 = up;
    let _e481 = unnamed.camera[3u];
    st = ((_e473.xz * (1.65f / (_e475 + 0.085f))) + vec2<f32>((_e481 * 0.009f), 0f));
    let _e485 = st;
    param_87 = _e485;
    let _e486 = noise2_u0028_vf2_u003b((&param_87));
    let _e488 = st;
    param_88 = (_e488 * 2.15f);
    let _e490 = noise2_u0028_vf2_u003b((&param_88));
    let _e493 = st;
    param_89 = (_e493 * 5.2f);
    let _e495 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e486) + (0.29f * _e490)) + (0.16f * _e495));
    let _e498 = cloud;
    let _e500 = up;
    cover = (smoothstep(0.48f, 0.72f, _e498) * smoothstep(0.015f, 0.19f, _e500));
    let _e503 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e503)));
    let _e507 = c_5;
    let _e508 = cloudTint;
    let _e509 = halo;
    let _e512 = cover;
    c_5 = mix(_e507, (_e508 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e509)), vec3((_e512 * 0.85f)));
    let _e516 = (*light_4);
    let _e519 = (*light_4);
    let _e524 = c_5;
    c_5 = (_e524 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e516, 74f) * 0.55f) + (0.62f * pow(_e519, 580f)))));
    let _e526 = c_5;
    let _e527 = (*light_4);
    return (_e526 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e527)));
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

    let _e449 = screenPosition[3u];
    reach_1 = _e449;
    let _e450 = reach_1;
    if (_e450 <= 0f) {
        return 1f;
    }
    let _e452 = screenPosition;
    let _e455 = screenPosition[2u];
    ndc_2 = (_e452.xy / vec2(_e455));
    let _e458 = ndc_2;
    uv_4 = ((_e458 * 0.5f) + vec2(0.5f));
    let _e463 = uv_4[1u];
    uv_4[1u] = (1f - _e463);
    let _e466 = uv_4;
    let _e467 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e466, 0f);
    d_15 = _e467.x;
    let _e469 = d_15;
    if (_e469 <= 0f) {
        return 1f;
    }
    let _e472 = unnamed_1.cameraInverse;
    let _e473 = ndc_2;
    let _e474 = d_15;
    hit_1 = (_e472 * vec4<f32>(_e473.x, _e473.y, _e474, 1f));
    let _e480 = hit_1[3u];
    let _e481 = hit_1;
    let _e484 = (_e481.xyz / vec3(_e480));
    hit_1[0u] = _e484.x;
    hit_1[1u] = _e484.y;
    hit_1[2u] = _e484.z;
    let _e491 = hit_1;
    let _e493 = world_1;
    behind = (_e491.xyz - _e493);
    let _e495 = behind;
    let _e496 = world_1;
    let _e498 = unnamed.camera;
    if (dot(_e495, (_e496 - _e498.xyz)) > 0f) {
        let _e503 = behind;
        local_28 = length(_e503);
    } else {
        local_28 = 0f;
    }
    let _e505 = local_28;
    gap_2 = _e505;
    let _e506 = reach_1;
    let _e507 = gap_2;
    return smoothstep(0f, _e506, _e507);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e441 = surfaceMode[3u];
    return i32(_e441);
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

    let _e451 = unnamed.fog[3u];
    if (_e451 <= 0f) {
        let _e453 = (*c_6);
        return _e453;
    }
    let _e454 = world_1;
    let _e456 = unnamed.camera;
    path = (_e454 - _e456.xyz);
    let _e459 = path;
    dist = length(_e459);
    let _e461 = path;
    let _e462 = dist;
    let _e467 = unnamed.sun;
    light_5 = max(0f, dot((_e461 / vec3(max(_e462, 0.001f))), _e467.xyz));
    let _e473 = unnamed.fog[3u];
    let _e475 = dist;
    let _e480 = world_1[1u];
    air = (1f - exp(((-(_e473) * max(0f, (_e475 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e480 * 0.05f)), 0f, 1f))))));
    let _e489 = light_5;
    param_90 = _e489;
    let _e490 = hazeColor_u0028_f1_u003b((&param_90));
    let _e491 = light_5;
    param_91 = _e491;
    let _e492 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e490 + _e492);
    let _e494 = (*c_6);
    let _e495 = airColor;
    param_92 = _e495;
    let _e496 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e497 = air;
    return mix(_e494, _e496, vec3(_e497));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e446 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e446);
    let _e448 = side_2;
    let _e450 = (*at_4);
    (*at_4) = (_e450 & vec2((_e448 - 1i)));
    let _e453 = (*layer_1);
    let _e454 = side_2;
    let _e460 = (*at_4)[0u];
    let _e465 = (*at_4)[1u];
    let _e467 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e453 * (_e454 >> u32(2i)))) + (_e460 >> u32(2i))), _e465), 0i);
    let _e469 = (*at_4)[0u];
    let _e470 = (_e469 & 3i);
    return select(select(select(_e467[0i], _e467[1i], (1i == _e470)), _e467[2i], (2i == _e470)), _e467[3i], (3i == _e470));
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
    var phi_3310_: bool;

    let _e461 = (*layer_2);
    if (_e461 == 0i) {
        let _e466 = unnamed_1.rainMap[2i][2u];
        local_29 = _e466;
    } else {
        let _e470 = unnamed_1.rainMap[2i][3u];
        local_29 = _e470;
    }
    let _e471 = local_29;
    if (_e471 < 0.5f) {
        return 0f;
    }
    let _e473 = (*layer_2);
    let _e476 = unnamed_1.rainMap[_e473];
    window = _e476;
    let _e477 = (*p_8);
    let _e479 = window;
    let _e482 = (*p_8)[1u];
    let _e488 = unnamed_1.rainMap[2i][0u];
    let _e491 = (*n_7);
    at_5 = ((((_e477.xz + (_e479.zw * _e482)) / vec2(_e488)) + (_e491.xz * 1.5f)) - vec2(0.5f));
    let _e498 = (*p_8)[1u];
    let _e502 = unnamed_1.rainMap[2i][0u];
    let _e505 = (*n_7)[1u];
    height = (_e498 + ((1.5f * _e502) * _e505));
    let _e508 = at_5;
    first = floor(_e508);
    let _e510 = first;
    let _e511 = window;
    inside_1 = (_e510 - _e511.xy);
    let _e514 = inside_1;
    let _e516 = any((_e514 < vec2<f32>(0f, 0f)));
    phi_3310_ = _e516;
    if !(_e516) {
        let _e518 = inside_1;
        let _e522 = unnamed_1.rainMap[2i][1u];
        phi_3310_ = any((_e518 >= vec2((_e522 - 1f))));
    }
    let _e528 = phi_3310_;
    if _e528 {
        return 0f;
    }
    let _e529 = first;
    texel_3 = vec2<i32>(_e529);
    let _e531 = at_5;
    let _e532 = first;
    f_4 = (_e531 - _e532);
    let _e534 = texel_3;
    param_93 = _e534;
    let _e535 = (*layer_2);
    param_94 = _e535;
    let _e536 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e537 = texel_3;
    param_95 = (_e537 + vec2<i32>(1i, 0i));
    let _e539 = (*layer_2);
    param_96 = _e539;
    let _e540 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e541 = texel_3;
    param_97 = (_e541 + vec2<i32>(0i, 1i));
    let _e543 = (*layer_2);
    param_98 = _e543;
    let _e544 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e545 = texel_3;
    param_99 = (_e545 + vec2<i32>(1i, 1i));
    let _e547 = (*layer_2);
    param_100 = _e547;
    let _e548 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e536, _e540, _e544, _e548);
    let _e550 = above;
    let _e551 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e550 > vec4(_e551)));
    let _e556 = covered[0u];
    let _e558 = covered[1u];
    let _e560 = f_4[0u];
    let _e563 = covered[2u];
    let _e565 = covered[3u];
    let _e567 = f_4[0u];
    let _e570 = f_4[1u];
    return mix(mix(_e556, _e558, _e560), mix(_e563, _e565, _e567), _e570);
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

    let _e454 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e454);
    let _e458 = unnamed_1.weatherData[2i];
    let _e463 = unnamed_1.weatherData[3i][3u];
    slant = (_e458.xy / vec2(max(_e463, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e467 = i_2;
        if (_e467 < 8i) {
            let _e469 = i_2;
            let _e470 = count_3;
            if (_e469 >= _e470) {
                break;
            }
            let _e472 = i_2;
            let _e477 = unnamed_1.weatherData[(4i + (2i * _e472))];
            lo_1 = _e477.xyz;
            let _e479 = i_2;
            let _e484 = unnamed_1.weatherData[(5i + (2i * _e479))];
            hi_1 = _e484.xyz;
            let _e487 = lo_1[1u];
            let _e489 = (*p_9)[1u];
            h_1 = (_e487 - _e489);
            let _e491 = h_1;
            if (_e491 < 0f) {
                continue;
            }
            let _e493 = (*p_9);
            let _e495 = slant;
            let _e496 = h_1;
            q_14 = (_e493.xz - (_e495 * _e496));
            let _e500 = q_14[0u];
            let _e502 = lo_1[0u];
            let _e505 = hi_1[0u];
            let _e507 = q_14[0u];
            let _e511 = q_14[1u];
            let _e513 = lo_1[2u];
            let _e516 = hi_1[2u];
            let _e518 = q_14[1u];
            inside_2 = min(min((_e500 - _e502), (_e505 - _e507)), min((_e511 - _e513), (_e516 - _e518)));
            let _e522 = h_1;
            edge_1 = (0.08f + (0.03f * _e522));
            let _e525 = cover_1;
            let _e526 = edge_1;
            let _e528 = edge_1;
            let _e529 = inside_2;
            cover_1 = max(_e525, smoothstep(-(_e526), _e528, _e529));
            continue;
        } else {
            break;
        }
        continuing {
            let _e532 = i_2;
            i_2 = (_e532 + 1i);
        }
    }
    let _e534 = cover_1;
    return _e534;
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

    let _e456 = unnamed_1.weatherData[1i][2u];
    flash = _e456;
    let _e457 = flash;
    if (NO_WEATHER || (_e457 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e460 = world_1;
    param_101 = _e460;
    let _e461 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e462 = surfaceNormal_1;
    param_102 = _e462;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e463 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e464 = world_1;
    param_104 = _e464;
    param_105 = _e463;
    param_106 = 0i;
    let _e465 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e461, _e465);
    let _e467 = cover_2;
    open = (1f - (0.75f * _e467));
    let _e470 = flash;
    let _e471 = open;
    let _e475 = unnamed_1.weatherData[3i];
    let _e478 = (*base_1);
    let _e480 = (*metallic);
    let _e483 = (*ao);
    let _e486 = (*n_8)[1u];
    return (((((_e475.xyz * (_e470 * _e471)) * _e478) * (1f - _e480)) * _e483) * (0.35f + (0.65f * max(_e486, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e442 = (*uv_5);
    let _e443 = (*pitch);
    let _e448 = (*pitch);
    return ((vec2(1f) + (_e442 * (_e443 - 2f))) / vec2(_e448));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4362_: bool;

    let _e442 = (*ray);
    a_3 = abs(_e442);
    let _e445 = a_3[0u];
    let _e447 = a_3[1u];
    let _e448 = (_e445 >= _e447);
    phi_4362_ = _e448;
    if _e448 {
        let _e450 = a_3[0u];
        let _e452 = a_3[2u];
        phi_4362_ = (_e450 >= _e452);
    }
    let _e455 = phi_4362_;
    if _e455 {
        let _e457 = (*ray)[0u];
        return select(1i, 0i, (_e457 >= 0f));
    }
    let _e461 = a_3[1u];
    let _e463 = a_3[2u];
    if (_e461 >= _e463) {
        let _e466 = (*ray)[1u];
        return select(3i, 2i, (_e466 >= 0f));
    }
    let _e470 = (*ray)[2u];
    return select(5i, 4i, (_e470 >= 0f));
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

    let _e450 = (*d_16);
    param_107 = _e450;
    let _e451 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e451;
    let _e452 = face;
    if (_e452 < 2i) {
        let _e454 = face;
        if (_e454 == 0i) {
            let _e457 = (*d_16)[2u];
            local_30 = -(_e457);
        } else {
            let _e460 = (*d_16)[2u];
            local_30 = _e460;
        }
        let _e461 = local_30;
        let _e463 = (*d_16)[1u];
        let _e467 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e461, -(_e463)) / vec2(abs(_e467)));
    } else {
        let _e471 = face;
        if (_e471 < 4i) {
            let _e474 = (*d_16)[0u];
            let _e475 = face;
            if (_e475 == 2i) {
                let _e478 = (*d_16)[2u];
                local_31 = _e478;
            } else {
                let _e480 = (*d_16)[2u];
                local_31 = -(_e480);
            }
            let _e482 = local_31;
            let _e485 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e474, _e482) / vec2(abs(_e485)));
        } else {
            let _e489 = face;
            if (_e489 == 4i) {
                let _e492 = (*d_16)[0u];
                local_32 = _e492;
            } else {
                let _e494 = (*d_16)[0u];
                local_32 = -(_e494);
            }
            let _e496 = local_32;
            let _e498 = (*d_16)[1u];
            let _e502 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e496, -(_e498)) / vec2(abs(_e502)));
        }
    }
    let _e506 = face;
    let _e509 = st_1;
    param_108 = ((_e509 * 0.5f) + vec2(0.5f));
    let _e513 = (*pitch_1);
    param_109 = _e513;
    let _e514 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e506), 0f) + _e514);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, d_17: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_3: f32;
    var firstRow: f32;
    var i_3: i32;
    var at_6: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e450 = (*area_1)[2u];
    side_3 = _e450;
    firstRow = 0f;
    i_3 = 0i;
    loop {
        let _e451 = i_3;
        let _e452 = (*level);
        if (_e451 < _e452) {
            let _e454 = side_3;
            let _e456 = firstRow;
            firstRow = (_e456 + (_e454 + 2f));
            let _e458 = side_3;
            side_3 = max((0.5f * _e458), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e461 = i_3;
            i_3 = (_e461 + 1i);
        }
    }
    let _e463 = side_3;
    let _e465 = (*d_17);
    param_110 = _e465;
    param_111 = (_e463 + 2f);
    let _e466 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    let _e467 = side_3;
    at_6 = (_e466 * (_e467 + 2f));
    let _e470 = (*area_1);
    let _e473 = at_6[0u];
    let _e475 = at_6[1u];
    let _e476 = firstRow;
    let _e480 = textureDimensions(environmentMapTexture, 0i);
    let _e484 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e470.xy + vec2<f32>(_e473, (_e475 + _e476))) / vec2<f32>(vec2<i32>(_e480))), 0f);
    return _e484;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_2: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_4: f32;
    var firstRow_1: f32;
    var at_7: vec2<f32>;

    let _e447 = (*area_2)[2u];
    let _e448 = (*level_1);
    side_4 = (_e447 * exp2(-(f32(_e448))));
    let _e454 = (*area_2)[2u];
    let _e455 = side_4;
    let _e457 = (*level_1);
    firstRow_1 = (2f * ((_e454 - _e455) + f32(_e457)));
    let _e461 = (*spot);
    let _e468 = side_4;
    at_7 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e461) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e468) + vec2(1f));
    let _e472 = (*area_2);
    let _e475 = at_7[0u];
    let _e477 = at_7[1u];
    let _e478 = firstRow_1;
    let _e482 = textureDimensions(environmentMapTexture, 0i);
    let _e486 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e472.xy + vec2<f32>(_e475, (_e477 + _e478))) / vec2<f32>(vec2<i32>(_e482))), 0f);
    return _e486;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_4: i32;
    var i_4: i32;
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var area_3: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin: f32;
    var w: f32;
    var local_33: f32;
    var eyeDepth: f32;
    var eyeDistance: f32;
    var rayRun: f32;
    var spot_1: vec2<f32>;
    var k_2: i32;
    var param_112: vec4<f32>;
    var param_113: vec2<f32>;
    var param_114: i32;
    var seenAt: vec4<f32>;
    var spread: f32;
    var level_2: f32;
    var local_34: f32;
    var light_6: vec3<f32>;
    var param_115: vec4<f32>;
    var param_116: vec2<f32>;
    var param_117: i32;
    var param_118: vec4<f32>;
    var param_119: vec2<f32>;
    var param_120: i32;
    var from_: vec3<f32>;
    var start_1: vec3<f32>;
    var away_1: f32;
    var side_5: vec3<f32>;
    var across_1: vec3<f32>;
    var rayBend: f32;
    var rayArc: f32;
    var open_1: bool;
    var param_121: vec4<f32>;
    var param_122: vec3<f32>;
    var param_123: i32;
    var rayHidden: bool;
    var last_1: f32;
    var hit_2: f32;
    var texel_4: f32;
    var edge_2: f32;
    var gap_3: f32;
    var edgeFar: f32;
    var rayRun_1: f32;
    var at_8: vec3<f32>;
    var angle: f32;
    var stride: f32;
    var k_3: i32;
    var d_18: vec3<f32>;
    var rayFar: f32;
    var reach_2: f32;
    var param_124: vec4<f32>;
    var param_125: vec3<f32>;
    var param_126: i32;
    var local_35: f32;
    var lo_2: f32;
    var hi_2: f32;
    var b_2: i32;
    var mid: f32;
    var param_127: vec4<f32>;
    var param_128: vec3<f32>;
    var param_129: i32;
    var beyond_1: f32;
    var param_130: vec4<f32>;
    var param_131: vec3<f32>;
    var param_132: i32;
    var before_1: f32;
    var param_133: vec4<f32>;
    var param_134: vec3<f32>;
    var param_135: i32;
    var jump: bool;
    var further: f32;
    var param_136: vec4<f32>;
    var param_137: vec3<f32>;
    var param_138: i32;
    var earlier: f32;
    var param_139: vec4<f32>;
    var param_140: vec3<f32>;
    var param_141: i32;
    var coneWidth: f32;
    var local_36: f32;
    var param_142: vec4<f32>;
    var param_143: vec3<f32>;
    var param_144: i32;
    var level_3: f32;
    var light_7: vec3<f32>;
    var param_145: vec4<f32>;
    var param_146: vec3<f32>;
    var param_147: i32;
    var param_148: vec4<f32>;
    var param_149: vec3<f32>;
    var param_150: i32;
    var phi_8380_: bool;
    var phi_8928_: bool;
    var phi_9032_: bool;
    var phi_9063_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e539 = liveSum;
        return _e539;
    }
    let _e543 = unnamed_1.liveProbes[0i][0u];
    count_4 = i32(_e543);
    i_4 = 0i;
    loop {
        let _e545 = i_4;
        if (_e545 < 4i) {
            let _e547 = i_4;
            let _e548 = count_4;
            let _e549 = (_e547 >= _e548);
            phi_8380_ = _e549;
            if !(_e549) {
                let _e552 = liveSum[3u];
                phi_8380_ = (_e552 >= 1f);
            }
            let _e555 = phi_8380_;
            if _e555 {
                break;
            }
            let _e556 = i_4;
            let _e561 = unnamed_1.liveProbes[(1i + (3i * _e556))];
            shape = _e561;
            let _e562 = i_4;
            let _e567 = unnamed_1.liveProbes[(2i + (3i * _e562))];
            size_2 = _e567;
            let _e568 = i_4;
            let _e573 = unnamed_1.liveProbes[(3i + (3i * _e568))];
            area_3 = _e573;
            let _e574 = size_2;
            let _e576 = world_1;
            let _e577 = shape;
            inside_3 = (_e574.xyz - abs((_e576 - _e577.xyz)));
            let _e583 = inside_3[0u];
            let _e585 = inside_3[2u];
            margin = min(_e583, _e585);
            let _e588 = area_3[3u];
            if (_e588 < 0.5f) {
                let _e590 = margin;
                let _e592 = inside_3[1u];
                margin = min(_e590, _e592);
            }
            let _e594 = margin;
            let _e596 = inside_3[1u];
            if (min(_e594, _e596) <= 0f) {
                continue;
            }
            let _e600 = shape[3u];
            if (_e600 > 0f) {
                let _e602 = margin;
                let _e604 = shape[3u];
                local_33 = min((_e602 / _e604), 1f);
            } else {
                local_33 = 1f;
            }
            let _e607 = local_33;
            let _e609 = liveSum[3u];
            w = min(_e607, (1f - _e609));
            let _e613 = area_3[3u];
            if (_e613 > 0.5f) {
                let _e616 = (*n_9)[1u];
                let _e618 = w;
                w = (_e618 * smoothstep(0.9f, 0.97f, _e616));
                let _e620 = w;
                if (_e620 <= 0f) {
                    continue;
                }
                let _e624 = unnamed_1.liveProbes[15i];
                let _e625 = world_1;
                eyeDepth = dot(_e624, vec4<f32>(_e625.x, _e625.y, _e625.z, 1f));
                let _e632 = unnamed.camera;
                let _e634 = world_1;
                eyeDistance = distance(_e632.xyz, _e634);
                rayRun = 0f;
                let _e638 = unnamed_1.liveProbes[13i];
                let _e639 = world_1;
                let _e647 = unnamed_1.liveProbes[14i];
                let _e648 = world_1;
                let _e655 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e638, vec4<f32>(_e639.x, _e639.y, _e639.z, 1f)), dot(_e647, vec4<f32>(_e648.x, _e648.y, _e648.z, 1f))) / vec2(_e655));
                k_2 = 0i;
                loop {
                    let _e658 = k_2;
                    if (_e658 < 2i) {
                        let _e660 = eyeDistance;
                        let _e661 = area_3;
                        param_112 = _e661;
                        let _e662 = spot_1;
                        param_113 = _e662;
                        param_114 = 0i;
                        let _e663 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
                        let _e665 = eyeDepth;
                        rayRun = clamp((_e660 * ((1f / max((_e663.w * _e665), 0.0001f)) - 1f)), 0f, 500f);
                        let _e672 = world_1;
                        let _e673 = rayRun;
                        let _e674 = (*r);
                        let _e676 = (_e672 + (_e674 * _e673));
                        seenAt = vec4<f32>(_e676.x, _e676.y, _e676.z, 1f);
                        let _e682 = world_1[1u];
                        let _e685 = seenAt[1u];
                        seenAt[1u] = ((2f * _e682) - _e685);
                        let _e690 = unnamed_1.liveProbes[13i];
                        let _e691 = seenAt;
                        let _e695 = unnamed_1.liveProbes[14i];
                        let _e696 = seenAt;
                        let _e701 = unnamed_1.liveProbes[15i];
                        let _e702 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e690, _e691), dot(_e695, _e696)) / vec2(max(dot(_e701, _e702), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e707 = k_2;
                        k_2 = (_e707 + 1i);
                    }
                }
                let _e710 = area_3[2u];
                let _e712 = (*roughness_1);
                let _e713 = (*roughness_1);
                let _e718 = rayRun;
                let _e720 = eyeDistance;
                let _e721 = rayRun;
                let _e726 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e710) * max(((_e712 * _e713) - 0.002025f), 0f)) * _e718) / (_e720 + _e721)) * length(_e726.xyz)) / 1.8f);
                let _e731 = spread;
                if (_e731 < 1f) {
                    let _e733 = spread;
                    let _e734 = spread;
                    local_34 = (_e733 * _e734);
                } else {
                    let _e736 = spread;
                    let _e740 = area_3[2u];
                    local_34 = min((1f + log2(_e736)), (log2(_e740) - 3f));
                }
                let _e744 = local_34;
                level_2 = _e744;
                let _e745 = level_2;
                if (_e745 > 1f) {
                    let _e747 = level_2;
                    let _e749 = level_2;
                    level_2 = (floor(_e747) + ((exp2((2f * fract(_e749))) - 1f) / 3f));
                }
                let _e756 = level_2;
                let _e759 = area_3;
                param_115 = _e759;
                let _e760 = spot_1;
                param_116 = _e760;
                param_117 = i32(floor(_e756));
                let _e761 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_115), (&param_116), (&param_117));
                let _e763 = level_2;
                let _e766 = area_3;
                param_118 = _e766;
                let _e767 = spot_1;
                param_119 = _e767;
                param_120 = i32(ceil(_e763));
                let _e768 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_118), (&param_119), (&param_120));
                let _e770 = level_2;
                light_6 = mix(_e761.xyz, _e768.xyz, vec3(fract(_e770)));
                let _e774 = light_6;
                let _e776 = size_2[3u];
                let _e777 = (_e774 * _e776);
                let _e782 = w;
                let _e784 = liveSum;
                liveSum = (_e784 + (vec4<f32>(_e777.x, _e777.y, _e777.z, 1f) * _e782));
                let _e786 = w;
                let _e787 = mirrorShare;
                mirrorShare = (_e787 + _e786);
                continue;
            }
            let _e789 = world_1;
            let _e790 = shape;
            from_ = (_e789 - _e790.xyz);
            let _e793 = from_;
            let _e794 = (*n_9);
            let _e795 = from_;
            start_1 = (_e793 + (_e794 * (0.02f + (0.01f * length(_e795)))));
            let _e801 = start_1;
            away_1 = length(_e801);
            let _e803 = start_1;
            let _e804 = away_1;
            side_5 = (_e803 / vec3(_e804));
            let _e807 = (*r);
            let _e808 = (*r);
            let _e809 = side_5;
            let _e811 = side_5;
            across_1 = (_e807 - (_e811 * dot(_e808, _e809)));
            let _e814 = across_1;
            rayBend = length(_e814);
            let _e816 = rayBend;
            let _e817 = (*r);
            let _e818 = side_5;
            rayArc = atan2(_e816, dot(_e817, _e818));
            let _e821 = rayBend;
            let _e823 = across_1;
            across_1 = (_e823 / vec3(max(_e821, 0.0001f)));
            let _e826 = away_1;
            let _e827 = area_3;
            param_121 = _e827;
            let _e828 = side_5;
            param_122 = _e828;
            param_123 = 0i;
            let _e829 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_121), (&param_122), (&param_123));
            open_1 = ((_e826 * _e829.w) < 1.04f);
            let _e833 = open_1;
            rayHidden = !(_e833);
            last_1 = 0f;
            hit_2 = -1f;
            let _e836 = area_3[2u];
            texel_4 = (3f / _e836);
            edge_2 = 0f;
            gap_3 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e838 = (*r);
            at_8 = _e838;
            angle = 0f;
            stride = 0.0125f;
            k_3 = 0i;
            loop {
                let _e839 = k_3;
                if (_e839 < 56i) {
                    let _e841 = last_1;
                    let _e842 = rayArc;
                    if (_e841 >= _e842) {
                        break;
                    }
                    let _e844 = last_1;
                    let _e845 = stride;
                    let _e846 = rayArc;
                    let _e847 = last_1;
                    let _e849 = k_3;
                    let _e855 = rayArc;
                    angle = min((_e844 + max(_e845, ((_e846 - _e847) / f32((56i - _e849))))), _e855);
                    let _e857 = angle;
                    let _e859 = side_5;
                    let _e861 = angle;
                    let _e863 = across_1;
                    d_18 = ((_e859 * cos(_e857)) + (_e863 * sin(_e861)));
                    let _e866 = away_1;
                    let _e867 = rayBend;
                    let _e869 = rayArc;
                    let _e870 = angle;
                    rayFar = ((_e866 * _e867) / max(sin((_e869 - _e870)), 0.00001f));
                    let _e875 = rayFar;
                    let _e876 = area_3;
                    param_124 = _e876;
                    let _e877 = d_18;
                    param_125 = _e877;
                    param_126 = 0i;
                    let _e878 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_124), (&param_125), (&param_126));
                    reach_2 = (_e875 * _e878.w);
                    let _e881 = reach_2;
                    if (_e881 > 1.02f) {
                        local_35 = 0.036f;
                    } else {
                        let _e883 = reach_2;
                        local_35 = clamp((0.36f * (1f - _e883)), 0.0125f, 0.0714f);
                    }
                    let _e887 = local_35;
                    stride = _e887;
                    let _e888 = reach_2;
                    if (_e888 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e890 = d_18;
                        at_8 = _e890;
                    } else {
                        let _e891 = open_1;
                        if _e891 {
                            let _e892 = last_1;
                            lo_2 = _e892;
                            let _e893 = angle;
                            hi_2 = _e893;
                            b_2 = 0i;
                            loop {
                                let _e894 = b_2;
                                if (_e894 < 5i) {
                                    let _e896 = lo_2;
                                    let _e897 = hi_2;
                                    mid = (0.5f * (_e896 + _e897));
                                    let _e900 = mid;
                                    let _e902 = side_5;
                                    let _e904 = mid;
                                    let _e906 = across_1;
                                    d_18 = ((_e902 * cos(_e900)) + (_e906 * sin(_e904)));
                                    let _e909 = away_1;
                                    let _e910 = rayBend;
                                    let _e912 = area_3;
                                    param_127 = _e912;
                                    let _e913 = d_18;
                                    param_128 = _e913;
                                    param_129 = 0i;
                                    let _e914 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_127), (&param_128), (&param_129));
                                    let _e917 = rayArc;
                                    let _e918 = mid;
                                    if (((_e909 * _e910) * _e914.w) > sin((_e917 - _e918))) {
                                        let _e922 = mid;
                                        hi_2 = _e922;
                                    } else {
                                        let _e923 = mid;
                                        lo_2 = _e923;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e924 = b_2;
                                    b_2 = (_e924 + 1i);
                                }
                            }
                            let _e926 = hi_2;
                            let _e927 = texel_4;
                            let _e930 = side_5;
                            let _e932 = hi_2;
                            let _e933 = texel_4;
                            let _e936 = across_1;
                            let _e939 = area_3;
                            param_130 = _e939;
                            param_131 = ((_e930 * cos((_e926 + _e927))) + (_e936 * sin((_e932 + _e933))));
                            param_132 = 0i;
                            let _e940 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_130), (&param_131), (&param_132));
                            beyond_1 = _e940.w;
                            let _e942 = away_1;
                            let _e943 = hi_2;
                            let _e946 = rayArc;
                            let _e947 = hi_2;
                            rayRun_1 = ((_e942 * sin(_e943)) / max(sin((_e946 - _e947)), 0.00001f));
                            let _e952 = hi_2;
                            let _e953 = texel_4;
                            let _e956 = side_5;
                            let _e958 = hi_2;
                            let _e959 = texel_4;
                            let _e962 = across_1;
                            at_8 = ((_e956 * cos((_e952 - _e953))) + (_e962 * sin((_e958 - _e959))));
                            let _e965 = area_3;
                            param_133 = _e965;
                            let _e966 = at_8;
                            param_134 = _e966;
                            param_135 = 0i;
                            let _e967 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
                            before_1 = _e967.w;
                            let _e969 = before_1;
                            let _e970 = beyond_1;
                            jump = (_e969 <= (0.85f * _e970));
                            let _e973 = jump;
                            let _e974 = !(_e973);
                            phi_8928_ = _e974;
                            if _e974 {
                                let _e975 = before_1;
                                let _e976 = beyond_1;
                                phi_8928_ = (_e975 < (0.97f * _e976));
                            }
                            let _e980 = phi_8928_;
                            if _e980 {
                                let _e981 = hi_2;
                                let _e982 = texel_4;
                                let _e986 = side_5;
                                let _e988 = hi_2;
                                let _e989 = texel_4;
                                let _e993 = across_1;
                                let _e996 = area_3;
                                param_136 = _e996;
                                param_137 = ((_e986 * cos((_e981 + (2f * _e982)))) + (_e993 * sin((_e988 + (2f * _e989)))));
                                param_138 = 0i;
                                let _e997 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_136), (&param_137), (&param_138));
                                further = _e997.w;
                                let _e999 = hi_2;
                                let _e1000 = texel_4;
                                let _e1004 = side_5;
                                let _e1006 = hi_2;
                                let _e1007 = texel_4;
                                let _e1011 = across_1;
                                let _e1014 = area_3;
                                param_139 = _e1014;
                                param_140 = ((_e1004 * cos((_e999 - (2f * _e1000)))) + (_e1011 * sin((_e1006 - (2f * _e1007)))));
                                param_141 = 0i;
                                let _e1015 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_139), (&param_140), (&param_141));
                                earlier = _e1015.w;
                                let _e1017 = beyond_1;
                                let _e1018 = before_1;
                                let _e1020 = further;
                                let _e1021 = beyond_1;
                                let _e1024 = before_1;
                                let _e1025 = earlier;
                                jump = ((_e1017 - _e1018) > (3f * max(abs((_e1020 - _e1021)), abs((_e1024 - _e1025)))));
                            }
                            let _e1031 = jump;
                            if !(_e1031) {
                                let _e1033 = hi_2;
                                let _e1035 = side_5;
                                let _e1037 = hi_2;
                                let _e1039 = across_1;
                                at_8 = ((_e1035 * cos(_e1033)) + (_e1039 * sin(_e1037)));
                                let _e1042 = rayRun_1;
                                hit_2 = _e1042;
                                break;
                            }
                            open_1 = false;
                            let _e1043 = hi_2;
                            edge_2 = _e1043;
                            let _e1044 = beyond_1;
                            edgeFar = (1f / max(_e1044, 0.0001f));
                            let _e1047 = away_1;
                            let _e1048 = rayBend;
                            let _e1050 = rayArc;
                            let _e1051 = hi_2;
                            let _e1056 = edgeFar;
                            gap_3 = (((_e1047 * _e1048) / max(sin((_e1050 - _e1051)), 0.00001f)) - _e1056);
                        }
                    }
                    let _e1058 = open_1;
                    let _e1059 = !(_e1058);
                    phi_9032_ = _e1059;
                    if _e1059 {
                        let _e1060 = gap_3;
                        let _e1061 = angle;
                        let _e1062 = edge_2;
                        let _e1065 = edgeFar;
                        phi_9032_ = (_e1060 < min(((0.7f * (_e1061 - _e1062)) * _e1065), 1f));
                    }
                    let _e1070 = phi_9032_;
                    if _e1070 {
                        let _e1071 = edge_2;
                        let _e1072 = texel_4;
                        let _e1075 = side_5;
                        let _e1077 = edge_2;
                        let _e1078 = texel_4;
                        let _e1081 = across_1;
                        at_8 = ((_e1075 * cos((_e1071 + _e1072))) + (_e1081 * sin((_e1077 + _e1078))));
                        let _e1084 = rayRun_1;
                        hit_2 = _e1084;
                        break;
                    }
                    let _e1085 = angle;
                    last_1 = _e1085;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1086 = k_3;
                    k_3 = (_e1086 + 1i);
                }
            }
            let _e1088 = rayHidden;
            phi_9063_ = _e1088;
            if !(_e1088) {
                let _e1090 = open_1;
                let _e1092 = hit_2;
                phi_9063_ = (!(_e1090) && (_e1092 < 0f));
            }
            let _e1096 = phi_9063_;
            if _e1096 {
                let _e1097 = (*roughness_1);
                local_36 = max(_e1097, 0.5f);
            } else {
                let _e1099 = (*roughness_1);
                local_36 = _e1099;
            }
            let _e1100 = local_36;
            coneWidth = _e1100;
            let _e1101 = hit_2;
            if (_e1101 >= 0f) {
                let _e1103 = (*roughness_1);
                let _e1104 = hit_2;
                let _e1105 = area_3;
                param_142 = _e1105;
                let _e1106 = at_8;
                param_143 = _e1106;
                param_144 = 0i;
                let _e1107 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_142), (&param_143), (&param_144));
                coneWidth = min((_e1103 * sqrt(min((_e1104 * _e1107.w), 4f))), 1f);
            }
            let _e1114 = coneWidth;
            level_3 = (5f * _e1114);
            let _e1116 = level_3;
            let _e1119 = area_3;
            param_145 = _e1119;
            let _e1120 = at_8;
            param_146 = _e1120;
            param_147 = i32(floor(_e1116));
            let _e1121 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_145), (&param_146), (&param_147));
            let _e1123 = level_3;
            let _e1126 = area_3;
            param_148 = _e1126;
            let _e1127 = at_8;
            param_149 = _e1127;
            param_150 = i32(ceil(_e1123));
            let _e1128 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_148), (&param_149), (&param_150));
            let _e1130 = level_3;
            light_7 = mix(_e1121.xyz, _e1128.xyz, vec3(fract(_e1130)));
            let _e1134 = light_7;
            let _e1136 = size_2[3u];
            let _e1137 = (_e1134 * _e1136);
            let _e1142 = w;
            let _e1144 = liveSum;
            liveSum = (_e1144 + (vec4<f32>(_e1137.x, _e1137.y, _e1137.z, 1f) * _e1142));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1146 = i_4;
            i_4 = (_e1146 + 1i);
        }
    }
    let _e1148 = liveSum;
    return _e1148;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_151: vec3<f32>;
    var param_152: f32;

    let _e449 = unnamed_1.localLights[0i][2u];
    c_7 = _e449;
    let _e453 = unnamed_1.localLights[0i][3u];
    s = _e453;
    let _e454 = c_7;
    let _e456 = (*direction)[0u];
    let _e458 = s;
    let _e460 = (*direction)[2u];
    let _e464 = (*direction)[1u];
    let _e465 = s;
    let _e467 = (*direction)[0u];
    let _e469 = c_7;
    let _e471 = (*direction)[2u];
    param_151 = vec3<f32>(((_e454 * _e456) - (_e458 * _e460)), _e464, ((_e465 * _e467) + (_e469 * _e471)));
    let _e475 = (*pitch_2);
    param_152 = _e475;
    let _e476 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_151), (&param_152));
    return _e476;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e443 = (*face_1);
    let _e444 = (*layer_3);
    let _e449 = (*grid);
    let _e451 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e443 + vec2<f32>(0f, (6f + (8f * _e444)))) / _e449), 0f);
    return _e451.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;

    let _e447 = (*roughness_2);
    row = (_e447 * 5f);
    let _e449 = (*face_2);
    let _e450 = row;
    let _e452 = (*layer_4);
    lo_3 = (_e449 + vec2<f32>(0f, (floor(_e450) + (8f * _e452))));
    let _e457 = (*face_2);
    let _e458 = row;
    let _e460 = (*layer_4);
    hi_3 = (_e457 + vec2<f32>(0f, (ceil(_e458) + (8f * _e460))));
    let _e465 = lo_3;
    let _e466 = (*grid_1);
    let _e468 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e465 / _e466), 0f);
    let _e470 = hi_3;
    let _e471 = (*grid_1);
    let _e473 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e470 / _e471), 0f);
    let _e475 = row;
    return mix(_e468.xyz, _e473.xyz, vec3(fract(_e475)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_37: vec3<f32>;

    let _e450 = (*i_5);
    let _e455 = unnamed_1.reflectionData[(4i + (2i * _e450))];
    center_1 = _e455.xyz;
    let _e457 = (*i_5);
    let _e462 = unnamed_1.reflectionData[(5i + (2i * _e457))];
    extents = _e462.xyz;
    let _e464 = center_1;
    let _e465 = extents;
    let _e467 = (*p_10);
    low = ((_e464 - _e465) - _e467);
    let _e469 = center_1;
    let _e470 = extents;
    let _e472 = (*p_10);
    high = ((_e469 + _e470) - _e472);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e474 = axis;
        if (_e474 < 3i) {
            let _e476 = axis;
            let _e478 = (*r_1)[_e476];
            if (abs(_e478) >= 0.000001f) {
                let _e481 = t_1;
                let _e482 = axis;
                let _e484 = low[_e482];
                let _e485 = axis;
                let _e487 = (*r_1)[_e485];
                let _e489 = axis;
                let _e491 = high[_e489];
                let _e492 = axis;
                let _e494 = (*r_1)[_e492];
                t_1 = min(_e481, max((_e484 / _e487), (_e491 / _e494)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e498 = axis;
            axis = (_e498 + 1i);
        }
    }
    let _e500 = t_1;
    if (_e500 < 100000000000000000000000000000f) {
        let _e502 = (*p_10);
        let _e503 = (*r_1);
        let _e504 = t_1;
        let _e508 = center_1;
        local_37 = ((_e502 + (_e503 * max(_e504, 0f))) - _e508);
    } else {
        let _e510 = (*r_1);
        local_37 = _e510;
    }
    let _e511 = local_37;
    return _e511;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_6: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_3: vec4<f32>;
    var inside_4: vec3<f32>;
    var margin_1: f32;
    var local_38: f32;

    let _e447 = (*i_6);
    let _e452 = unnamed_1.reflectionData[(4i + (2i * _e447))];
    shape_1 = _e452;
    let _e453 = (*i_6);
    let _e458 = unnamed_1.reflectionData[(5i + (2i * _e453))];
    size_3 = _e458;
    let _e459 = size_3;
    let _e461 = (*p_11);
    let _e462 = shape_1;
    inside_4 = (_e459.xyz - abs((_e461 - _e462.xyz)));
    let _e468 = inside_4[0u];
    let _e470 = inside_4[1u];
    let _e472 = inside_4[2u];
    margin_1 = min(_e468, min(_e470, _e472));
    let _e475 = margin_1;
    if (_e475 <= 0f) {
        return 0f;
    }
    let _e478 = shape_1[3u];
    if (_e478 > 0f) {
        let _e480 = margin_1;
        let _e482 = shape_1[3u];
        local_38 = min((_e480 / _e482), 1f);
    } else {
        local_38 = 1f;
    }
    let _e485 = local_38;
    return _e485;
}

fn octahedral_u0028_vf3_u003b(d_19: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e443 = (*d_19);
    a_4 = abs(_e443);
    let _e445 = (*d_19);
    let _e448 = a_4[0u];
    let _e450 = a_4[1u];
    let _e453 = a_4[2u];
    p_12 = (_e445.xy / vec2(((_e448 + _e450) + _e453)));
    let _e458 = (*d_19)[2u];
    if (_e458 < 0f) {
        let _e460 = p_12;
        let _e466 = p_12[0u];
        let _e470 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e460.yx)) * vec2<f32>(select(-1f, 1f, (_e466 >= 0f)), select(-1f, 1f, (_e470 >= 0f))));
    }
    let _e475 = p_12;
    return ((_e475 * 0.5f) + vec2(0.5f));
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
    var rowShift: i32;
    var across_2: vec4<f32>;
    var light_8: vec3<f32>;
    var total: f32;
    var i_7: i32;
    var corner_1: vec3<i32>;
    var share_1: vec3<f32>;
    var weight_1: f32;
    var at_9: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var away_2: vec3<f32>;
    var range_2: f32;
    var tile: vec2<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_158: i32;
    var param_159: i32;
    var param_160: i32;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;
    var param_165: i32;

    let _e489 = unnamed_1.bakedLight[3i];
    count_5 = vec3<i32>(_e489.xyz);
    let _e493 = count_5[0u];
    if (_e493 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e497 = unnamed_1.bakedLight[2i];
    spacing = _e497.xyz;
    let _e499 = count_5;
    last_2 = vec3<f32>((_e499 - vec3(1i)));
    let _e503 = world_1;
    let _e506 = unnamed_1.bakedLight[1i];
    let _e509 = spacing;
    cell_1 = ((_e503 - _e506.xyz) / _e509);
    let _e511 = cell_1;
    let _e513 = cell_1;
    let _e514 = last_2;
    beyond_2 = max(max(-(_e511), (_e513 - _e514)), vec3<f32>(0f, 0f, 0f));
    let _e519 = beyond_2[0u];
    let _e521 = beyond_2[1u];
    let _e523 = beyond_2[2u];
    inside_5 = min((2f - (2f * max(_e519, max(_e521, _e523)))), 1f);
    let _e529 = inside_5;
    if (_e529 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e532 = spacing[0u];
    let _e534 = spacing[1u];
    let _e536 = spacing[2u];
    nearest = min(_e532, min(_e534, _e536));
    let _e539 = world_1;
    let _e540 = (*n_10);
    let _e542 = (*v_4);
    let _e546 = nearest;
    from_1 = (_e539 + ((((_e540 * 0.6f) + (_e542 * 0.4f)) * 0.25f) * _e546));
    let _e549 = cell_1;
    let _e551 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e549), vec3<f32>(0f, 0f, 0f), _e551));
    let _e554 = cell_1;
    let _e555 = low_1;
    part_1 = clamp((_e554 - vec3<f32>(_e555)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e562 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e562) / 8i);
    let _e565 = columns_1;
    rowShift = firstLeadingBit(_e565);
    let _e567 = (*n_10);
    across_2 = vec4<f32>(1f, _e567.x, _e567.y, _e567.z);
    light_8 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_7 = 0i;
    loop {
        let _e572 = i_7;
        if (_e572 < 8i) {
            let _e574 = i_7;
            let _e576 = i_7;
            let _e580 = i_7;
            corner_1 = vec3<i32>((_e574 & 1i), ((_e576 >> u32(1i)) & 1i), (_e580 >> u32(2i)));
            let _e584 = part_1;
            let _e587 = part_1;
            let _e588 = corner_1;
            share_1 = mix((vec3(1f) - _e584), _e587, vec3<f32>(_e588));
            let _e592 = share_1[0u];
            let _e594 = share_1[1u];
            let _e597 = share_1[2u];
            weight_1 = ((_e592 * _e594) * _e597);
            let _e599 = weight_1;
            if (_e599 < 0.0001f) {
                continue;
            }
            let _e601 = low_1;
            let _e602 = corner_1;
            let _e604 = count_5;
            at_9 = min((_e601 + _e602), (_e604 - vec3(1i)));
            let _e609 = at_9[2u];
            let _e611 = count_5[1u];
            let _e614 = at_9[1u];
            let _e617 = count_5[0u];
            let _e620 = at_9[0u];
            index_1 = ((((_e609 * _e611) + _e614) * _e617) + _e620);
            let _e622 = index_1;
            let _e623 = columns_1;
            x_2 = ((_e622 & (_e623 - 1i)) * 8i);
            let _e630 = unnamed_1.bakedLight[1i][3u];
            let _e632 = index_1;
            let _e633 = rowShift;
            y_2 = (i32(_e630) + ((_e632 >> u32(_e633)) * 9i));
            let _e640 = unnamed_1.bakedLight[1i];
            let _e642 = at_9;
            let _e644 = spacing;
            probe = (_e640.xyz + (vec3<f32>(_e642) * _e644));
            let _e647 = probe;
            let _e648 = world_1;
            param_153 = (_e647 - _e648);
            let _e650 = (*n_10);
            param_154 = _e650;
            let _e651 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
            let _e652 = (*n_10);
            facing = ((0.5f * dot(_e651, _e652)) + 0.5f);
            let _e656 = facing;
            let _e657 = facing;
            let _e660 = weight_1;
            weight_1 = (_e660 * ((_e656 * _e657) + 0.05f));
            let _e662 = from_1;
            let _e663 = probe;
            away_2 = (_e662 - _e663);
            let _e665 = away_2;
            range_2 = length(_e665);
            let _e667 = x_2;
            let _e669 = y_2;
            let _e675 = away_2;
            param_155 = _e675;
            let _e676 = (*n_10);
            param_156 = _e676;
            let _e677 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
            param_157 = _e677;
            let _e678 = octahedral_u0028_vf3_u003b((&param_157));
            tile = ((vec2<f32>(f32(_e667), f32((_e669 + 1i))) + vec2(1f)) + (_e678 * 6f));
            let _e683 = unnamed_1.bakedLight[0i];
            let _e685 = tile;
            let _e687 = textureDimensions(environmentMapTexture, 0i);
            let _e691 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e683.xy + _e685) / vec2<f32>(vec2<i32>(_e687))), 0f);
            moments = _e691.xy;
            let _e693 = range_2;
            let _e695 = moments[0u];
            if (_e693 > _e695) {
                let _e698 = moments[1u];
                let _e700 = moments[0u];
                let _e702 = moments[0u];
                variance = abs((_e698 - (_e700 * _e702)));
                let _e706 = range_2;
                let _e708 = moments[0u];
                past = (_e706 - _e708);
                let _e710 = variance;
                let _e711 = variance;
                let _e712 = past;
                let _e713 = past;
                seen = (_e710 / max((_e711 + (_e712 * _e713)), 0.00000001f));
                let _e718 = seen;
                let _e719 = seen;
                let _e721 = seen;
                let _e724 = weight_1;
                weight_1 = (_e724 * max(((_e718 * _e719) * _e721), 0.0001f));
            }
            let _e727 = moments[0u];
            if (_e727 == 0f) {
                let _e729 = x_2;
                param_158 = (_e729 + 3i);
                let _e731 = y_2;
                param_159 = _e731;
                let _e732 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_158), (&param_159));
                if (_e732.x < 0.5f) {
                    let _e735 = weight_1;
                    weight_1 = (_e735 * 0.001f);
                }
            }
            let _e737 = weight_1;
            let _e738 = x_2;
            param_160 = _e738;
            let _e739 = y_2;
            param_161 = _e739;
            let _e740 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_160), (&param_161));
            let _e741 = across_2;
            let _e743 = x_2;
            param_162 = (_e743 + 1i);
            let _e745 = y_2;
            param_163 = _e745;
            let _e746 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_162), (&param_163));
            let _e747 = across_2;
            let _e749 = x_2;
            param_164 = (_e749 + 2i);
            let _e751 = y_2;
            param_165 = _e751;
            let _e752 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_164), (&param_165));
            let _e753 = across_2;
            let _e758 = light_8;
            light_8 = (_e758 + (max(vec3<f32>(dot(_e740, _e741), dot(_e746, _e747), dot(_e752, _e753)), vec3<f32>(0f, 0f, 0f)) * _e737));
            let _e760 = weight_1;
            let _e761 = total;
            total = (_e761 + _e760);
            continue;
        } else {
            break;
        }
        continuing {
            let _e763 = i_7;
            i_7 = (_e763 + 1i);
        }
    }
    let _e765 = light_8;
    let _e766 = total;
    let _e769 = (_e765 / vec3(max(_e766, 0.000000000001f)));
    let _e770 = inside_5;
    return vec4<f32>(_e769.x, _e769.y, _e769.z, _e770);
}

fn lightmapLight_u0028_vf3_u003b(n_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_166: i32;
    var param_167: i32;
    var at_10: vec2<f32>;
    var size_4: vec2<f32>;
    var light_9: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;

    let _e454 = lightmapCoord_1[2u];
    chart = i32((_e454 + 0.5f));
    let _e460 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e460);
    let _e462 = chart;
    let _e463 = width;
    let _e474 = unnamed_1.bakedLight[2i][3u];
    let _e476 = chart;
    let _e477 = width;
    param_166 = (_e462 - (i32(floor((f32(_e462) / f32(_e463)))) * _e463));
    param_167 = (i32(_e474) + (_e476 / _e477));
    let _e480 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_166), (&param_167));
    place = _e480;
    let _e483 = unnamed_1.bakedLight[0i];
    let _e485 = place;
    let _e490 = lightmapCoord_1;
    let _e493 = place;
    at_10 = (((_e483.xy + _e485.xy) + vec2(0.5f)) + (clamp(_e490.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e493.zw - vec2(1f))));
    let _e499 = textureDimensions(environmentMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e499));
    let _e502 = at_10;
    let _e503 = size_4;
    let _e505 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e502 / _e503), 0f);
    light_9 = _e505.xyz;
    let _e507 = at_10;
    let _e511 = unnamed_1.bakedLight[0i][3u];
    let _e514 = size_4;
    let _e516 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e507 + vec2<f32>(0f, _e511)) / _e514), 0f);
    from_2 = _e516.xyz;
    let _e518 = from_2;
    let _e519 = surfaceNormal_1;
    param_168 = _e519;
    let _e520 = (*n_11);
    param_169 = _e520;
    let _e521 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    flatLight = (1f + max(dot(_e518, _e521), 0f));
    let _e525 = light_9;
    let _e526 = from_2;
    let _e527 = (*n_11);
    let _e530 = flatLight;
    return (_e525 * clamp(((1f + dot(_e526, _e527)) / _e530), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_39: vec4<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var phi_8211_: bool;

    phi_8211_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e450 = unnamed_1.bakedLight[0i][2u];
        phi_8211_ = (_e450 < 0.5f);
    }
    let _e453 = phi_8211_;
    if _e453 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e456 = unnamed_1.skyLight[1i];
    let _e457 = _e456.xyz;
    let _e463 = lightmapCoord_1[2u];
    if (_e463 > -0.5f) {
        let _e465 = (*n_12);
        param_170 = _e465;
        let _e466 = lightmapLight_u0028_vf3_u003b((&param_170));
        local_39 = vec4<f32>(_e466.x, _e466.y, _e466.z, 1f);
    } else {
        let _e471 = (*n_12);
        param_171 = _e471;
        let _e472 = (*v_5);
        param_172 = _e472;
        let _e473 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_171), (&param_172));
        local_39 = _e473;
    }
    let _e474 = local_39;
    return (vec4<f32>(_e457.x, _e457.y, _e457.z, 1f) * _e474);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7687_: bool;

    phi_7687_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e444 = unnamed_1.reflectionData[3i][0u];
        phi_7687_ = (_e444 < 0.5f);
    }
    let _e447 = phi_7687_;
    if _e447 {
        return 1f;
    }
    let _e448 = gl_FragCoord_1;
    let _e451 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e448.xy), 0i);
    return _e451.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e442 = (*ndc_3);
    uv_6 = ((_e442.xy * 0.5f) + vec2(0.5f));
    let _e448 = uv_6[1u];
    uv_6[1u] = (1f - _e448);
    let _e451 = uv_6;
    return _e451;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_13: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade_1: f32;
    var reach_3: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance_1: f32;
    var start_2: vec3<f32>;
    var origin_1: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_40: f32;
    var last_3: f32;
    var found: f32;
    var k_4: i32;
    var f_5: f32;
    var t_2: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_20: f32;
    var param_173: vec3<f32>;
    var h_2: vec4<f32>;
    var gap_4: f32;
    var lo_4: f32;
    var hi_4: f32;
    var k_5: i32;
    var mid_1: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_21: f32;
    var param_174: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_7: vec2<f32>;
    var param_175: vec3<f32>;
    var d_22: f32;
    var h_3: vec4<f32>;
    var hit_3: vec3<f32>;
    var before_2: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_176: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_5: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread_1: f32;
    var o: vec2<f32>;
    var param_177: vec3<f32>;
    var edge_3: vec2<f32>;
    var confidence: f32;
    var phi_7065_: bool;
    var phi_7072_: bool;
    var phi_7080_: bool;
    var phi_7087_: bool;
    var phi_7244_: bool;
    var phi_7265_: bool;

    let _e499 = unnamed_1.reflectionData[0i];
    settings = _e499;
    let _e502 = unnamed_1.reflectionData[1i];
    history = _e502;
    phi_7065_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e507 = unnamed_1.reflectionData[3i][1u];
        phi_7065_ = (_e507 < 0.5f);
    }
    let _e510 = phi_7065_;
    phi_7072_ = _e510;
    if !(_e510) {
        let _e513 = history[2u];
        phi_7072_ = (_e513 < 0.5f);
    }
    let _e516 = phi_7072_;
    phi_7080_ = _e516;
    if !(_e516) {
        let _e518 = (*roughness_3);
        let _e520 = history[0u];
        phi_7080_ = (_e518 >= _e520);
    }
    let _e523 = phi_7080_;
    phi_7087_ = _e523;
    if !(_e523) {
        let _e526 = settings[0u];
        phi_7087_ = (_e526 <= 0f);
    }
    let _e529 = phi_7087_;
    if _e529 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e530 = (*v_6);
    let _e532 = (*n_13);
    r_2 = reflect(-(_e530), _e532);
    let _e535 = history[0u];
    let _e538 = history[0u];
    let _e539 = (*roughness_3);
    let _e542 = r_2;
    let _e543 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e535), _e538, _e539)) * (1f - smoothstep(0.55f, 0.9f, dot(_e542, _e543))));
    let _e548 = fade_1;
    if (_e548 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e551 = settings[1u];
    reach_3 = _e551;
    let _e553 = settings[3u];
    thickness = _e553;
    let _e555 = settings[2u];
    steps = i32(_e555);
    let _e558 = unnamed.camera;
    let _e560 = world_1;
    eyeDistance_1 = distance(_e558.xyz, _e560);
    let _e562 = world_1;
    let _e563 = (*n_13);
    let _e564 = eyeDistance_1;
    start_2 = (_e562 + (_e563 * max(0.01f, (0.002f * _e564))));
    let _e571 = unnamed_1.reflectionMatrices[0i];
    let _e572 = start_2;
    origin_1 = (_e571 * vec4<f32>(_e572.x, _e572.y, _e572.z, 1f));
    let _e580 = unnamed_1.reflectionMatrices[0i];
    let _e581 = r_2;
    along = (_e580 * vec4<f32>(_e581.x, _e581.y, _e581.z, 0f));
    let _e588 = history[1u];
    if (_e588 < 0f) {
        local_40 = 0f;
    } else {
        let _e590 = gl_FragCoord_1;
        let _e593 = history[1u];
        local_40 = fract((52.982918f * fract(dot((_e590.xy + vec2((5.588238f * _e593))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e601 = local_40;
    early = _e601;
    last_3 = 0f;
    found = -1f;
    k_4 = 1i;
    loop {
        let _e602 = k_4;
        if (_e602 <= 64i) {
            let _e604 = k_4;
            let _e605 = steps;
            if (_e604 > _e605) {
                break;
            }
            let _e607 = k_4;
            let _e609 = early;
            let _e611 = steps;
            f_5 = ((f32(_e607) - _e609) / f32(_e611));
            let _e614 = reach_3;
            let _e615 = f_5;
            let _e617 = f_5;
            t_2 = ((_e614 * _e615) * _e617);
            let _e619 = origin_1;
            let _e620 = along;
            let _e621 = t_2;
            clip_1 = (_e619 + (_e620 * _e621));
            let _e625 = clip_1[3u];
            if (_e625 <= 0f) {
                break;
            }
            let _e627 = clip_1;
            let _e630 = clip_1[3u];
            ndc_4 = (_e627.xyz / vec3(_e630));
            let _e633 = ndc_4;
            let _e637 = any((abs(_e633.xy) > vec2<f32>(1f, 1f)));
            phi_7244_ = _e637;
            if !(_e637) {
                let _e640 = ndc_4[2u];
                phi_7244_ = (_e640 < 0f);
            }
            let _e643 = phi_7244_;
            if _e643 {
                break;
            }
            let _e644 = ndc_4;
            param_173 = _e644;
            let _e645 = historyUV_u0028_vf3_u003b((&param_173));
            let _e646 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e645, 0f);
            d_20 = _e646.x;
            let _e648 = d_20;
            let _e649 = (_e648 > 0f);
            phi_7265_ = _e649;
            if _e649 {
                let _e650 = d_20;
                let _e652 = ndc_4[2u];
                phi_7265_ = (_e650 > _e652);
            }
            let _e655 = phi_7265_;
            if _e655 {
                let _e658 = unnamed_1.reflectionMatrices[1i];
                let _e659 = ndc_4;
                let _e660 = _e659.xy;
                let _e661 = d_20;
                h_2 = (_e658 * vec4<f32>(_e660.x, _e660.y, _e661, 1f));
                let _e667 = unnamed.camera;
                let _e669 = start_2;
                let _e670 = r_2;
                let _e671 = t_2;
                let _e676 = unnamed.camera;
                let _e678 = h_2;
                let _e681 = h_2[3u];
                gap_4 = (distance(_e667.xyz, (_e669 + (_e670 * _e671))) - distance(_e676.xyz, (_e678.xyz / vec3(_e681))));
                let _e686 = gap_4;
                let _e687 = thickness;
                let _e688 = t_2;
                let _e689 = last_3;
                if (_e686 < (_e687 + (_e688 - _e689))) {
                    let _e693 = t_2;
                    found = _e693;
                    break;
                }
            }
            let _e694 = t_2;
            last_3 = _e694;
            continue;
        } else {
            break;
        }
        continuing {
            let _e695 = k_4;
            k_4 = (_e695 + 1i);
        }
    }
    let _e697 = found;
    if (_e697 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e699 = last_3;
    lo_4 = _e699;
    let _e700 = found;
    hi_4 = _e700;
    k_5 = 0i;
    loop {
        let _e701 = k_5;
        if (_e701 < 6i) {
            let _e703 = lo_4;
            let _e704 = hi_4;
            mid_1 = (0.5f * (_e703 + _e704));
            let _e707 = origin_1;
            let _e708 = along;
            let _e709 = mid_1;
            clip_2 = (_e707 + (_e708 * _e709));
            let _e712 = clip_2;
            let _e715 = clip_2[3u];
            ndc_5 = (_e712.xyz / vec3(_e715));
            let _e718 = ndc_5;
            param_174 = _e718;
            let _e719 = historyUV_u0028_vf3_u003b((&param_174));
            let _e720 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e719, 0f);
            d_21 = _e720.x;
            let _e722 = d_21;
            let _e724 = ndc_5[2u];
            if (_e722 > _e724) {
                let _e726 = mid_1;
                hi_4 = _e726;
            } else {
                let _e727 = mid_1;
                lo_4 = _e727;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e728 = k_5;
            k_5 = (_e728 + 1i);
        }
    }
    let _e730 = origin_1;
    let _e731 = along;
    let _e732 = hi_4;
    clip_3 = (_e730 + (_e731 * _e732));
    let _e735 = clip_3;
    let _e738 = clip_3[3u];
    ndc_6 = (_e735.xyz / vec3(_e738));
    let _e741 = ndc_6;
    param_175 = _e741;
    let _e742 = historyUV_u0028_vf3_u003b((&param_175));
    uv_7 = _e742;
    let _e743 = uv_7;
    let _e744 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e743, 0f);
    d_22 = _e744.x;
    let _e746 = d_22;
    if (_e746 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e750 = unnamed_1.reflectionMatrices[1i];
    let _e751 = ndc_6;
    let _e752 = _e751.xy;
    let _e753 = d_22;
    h_3 = (_e750 * vec4<f32>(_e752.x, _e752.y, _e753, 1f));
    let _e758 = h_3;
    let _e761 = h_3[3u];
    hit_3 = (_e758.xyz / vec3(_e761));
    let _e766 = unnamed_1.reflectionMatrices[2i];
    let _e767 = hit_3;
    before_2 = (_e766 * vec4<f32>(_e767.x, _e767.y, _e767.z, 1f));
    let _e774 = before_2[3u];
    if (_e774 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e776 = before_2;
    let _e779 = before_2[3u];
    previous_1 = (_e776.xyz / vec3(_e779));
    let _e782 = previous_1;
    if any((abs(_e782.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e787 = previous_1;
    param_176 = _e787;
    let _e788 = historyUV_u0028_vf3_u003b((&param_176));
    back = _e788;
    let _e789 = back;
    let _e790 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e789, 0f);
    pd = _e790.x;
    let _e792 = pd;
    if (_e792 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e796 = unnamed_1.reflectionMatrices[3i];
    let _e797 = previous_1;
    let _e798 = _e797.xy;
    let _e799 = pd;
    ph = (_e796 * vec4<f32>(_e798.x, _e798.y, _e799, 1f));
    let _e804 = thickness;
    let _e807 = unnamed.camera;
    let _e809 = hit_3;
    tolerance = max((0.5f * _e804), (0.02f * distance(_e807.xyz, _e809)));
    let _e813 = ph;
    let _e816 = ph[3u];
    let _e819 = hit_3;
    let _e821 = tolerance;
    if (distance((_e813.xyz / vec3(_e816)), _e819) > _e821) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e823 = textureDimensions(reflectionHistoryTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e823));
    let _e826 = size_5;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e826));
    let _e831 = back;
    let _e832 = size_5;
    let _e835 = limit_1;
    let _e837 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e831, (vec2(0.5f) / _e832), _e835), 0f);
    c_8 = _e837.xyz;
    let _e839 = (*roughness_3);
    let _e840 = (*roughness_3);
    let _e842 = hi_4;
    let _e845 = unnamed.camera;
    let _e847 = hit_3;
    spread_1 = min((((_e839 * _e840) * _e842) / max(distance(_e845.xyz, _e847), 0.1f)), 0.05f);
    let _e852 = spread_1;
    let _e854 = size_5[1u];
    if ((_e852 * _e854) >= 1f) {
        let _e857 = spread_1;
        let _e859 = size_5[1u];
        let _e862 = size_5[0u];
        let _e864 = spread_1;
        o = vec2<f32>(((_e857 * _e859) / _e862), _e864);
        let _e866 = back;
        let _e867 = o;
        let _e869 = size_5;
        let _e872 = limit_1;
        let _e874 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e866 + _e867), (vec2(0.5f) / _e869), _e872), 0f);
        let _e876 = c_8;
        c_8 = (_e876 + _e874.xyz);
        let _e878 = back;
        let _e879 = o;
        let _e881 = size_5;
        let _e884 = limit_1;
        let _e886 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e878 - _e879), (vec2(0.5f) / _e881), _e884), 0f);
        let _e888 = c_8;
        c_8 = (_e888 + _e886.xyz);
        let _e890 = back;
        let _e892 = o[0u];
        let _e894 = o[1u];
        let _e898 = size_5;
        let _e901 = limit_1;
        let _e903 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e890 + vec2<f32>(_e892, -(_e894))), (vec2(0.5f) / _e898), _e901), 0f);
        let _e905 = c_8;
        c_8 = (_e905 + _e903.xyz);
        let _e907 = back;
        let _e909 = o[0u];
        let _e912 = o[1u];
        let _e915 = size_5;
        let _e918 = limit_1;
        let _e920 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e907 + vec2<f32>(-(_e909), _e912)), (vec2(0.5f) / _e915), _e918), 0f);
        let _e922 = c_8;
        c_8 = (_e922 + _e920.xyz);
        let _e924 = c_8;
        c_8 = (_e924 * 0.2f);
    }
    let _e927 = surfaceMode[1u];
    if (_e927 < 0.5f) {
        let _e929 = c_8;
        param_177 = _e929;
        let _e930 = srgbToLinear_u0028_vf3_u003b((&param_177));
        c_8 = _e930;
    }
    let _e933 = unnamed.sun[3u];
    let _e935 = c_8;
    c_8 = (_e935 / vec3(max(_e933, 0.000001f)));
    let _e938 = uv_7;
    let _e939 = uv_7;
    let _e943 = back;
    let _e944 = back;
    edge_3 = min(min(_e938, (vec2(1f) - _e939)), min(_e943, (vec2(1f) - _e944)));
    let _e949 = fade_1;
    let _e951 = edge_3[0u];
    let _e953 = edge_3[1u];
    confidence = (_e949 * smoothstep(0f, 0.06f, min(_e951, _e953)));
    let _e957 = hi_4;
    let _e958 = reach_3;
    let _e962 = confidence;
    confidence = (_e962 * (1f - smoothstep(0.75f, 1f, (_e957 / _e958))));
    let _e964 = c_8;
    let _e965 = max(_e964, vec3<f32>(0f, 0f, 0f));
    let _e966 = confidence;
    let _e968 = settings[0u];
    return vec4<f32>(_e965.x, _e965.y, _e965.z, (_e966 * _e968));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var baked: vec4<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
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
    var param_183: i32;
    var param_184: vec3<f32>;
    var scale: f32;
    var param_185: i32;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: f32;
    var param_190: vec2<f32>;
    var param_191: f32;
    var param_192: f32;
    var param_193: vec2<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var param_196: vec2<f32>;
    var param_197: f32;
    var param_198: vec2<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var param_201: vec2<f32>;
    var param_202: f32;
    var param_203: f32;
    var param_204: vec2<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: vec2<f32>;
    var param_208: f32;
    var param_209: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var lut: vec2<f32>;
    var param_213: vec2<f32>;
    var param_214: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_6: vec3<f32>;

    let _e514 = unnamed_1.localLights[0i][1u];
    intensity = _e514;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e515 = (*n_14);
    param_178 = _e515;
    let _e516 = (*v_7);
    param_179 = _e516;
    let _e517 = (*roughness_4);
    param_180 = _e517;
    let _e518 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
    traced = _e518;
    let _e519 = screenOcclusion_u0028_();
    let _e520 = (*ao_1);
    (*ao_1) = (_e520 * _e519);
    let _e522 = (*n_14);
    param_181 = _e522;
    let _e523 = (*v_7);
    param_182 = _e523;
    let _e524 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
    baked = _e524;
    let _e525 = intensity;
    if (_e525 < 0f) {
        let _e527 = baked;
        let _e530 = baked[3u];
        let _e533 = (*base_2);
        let _e535 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e527.xyz, vec3(_e530)) * _e533) * (1f - _e535));
        let _e539 = traced[3u];
        if (_e539 > 0f) {
            let _e541 = (*n_14);
            let _e542 = (*v_7);
            nv = clamp(dot(_e541, _e542), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e545 = (*roughness_4);
            let _e546 = c0_;
            let _e548 = c1_;
            q_15 = ((_e546 * _e545) + _e548);
            let _e551 = q_15[0u];
            let _e553 = q_15[0u];
            let _e555 = nv;
            let _e560 = q_15[0u];
            let _e563 = q_15[1u];
            a004_ = ((min((_e551 * _e553), exp2((-9.28f * _e555))) * _e560) + _e563);
            let _e565 = a004_;
            let _e567 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e565) + _e567.zw);
            let _e570 = traced;
            let _e573 = traced[3u];
            let _e575 = (*base_2);
            let _e576 = (*metallic_1);
            let _e580 = ab[0u];
            let _e583 = ab[1u];
            let _e584 = (*metallic_1);
            let _e590 = (*ao_1);
            (*reflection_1) = (((_e570.xyz * _e573) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e575, vec3(_e576)) * _e580) + vec3((_e583 * mix(1f, 1f, _e584))))) * _e590);
        }
        let _e592 = ambient;
        let _e593 = (*ao_1);
        let _e595 = (*reflection_1);
        return ((_e592 * _e593) + _e595);
    }
    let _e600 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e600, 1f);
    let _e602 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e602));
    let _e605 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e605).x) / 6f);
    let _e613 = unnamed_1.bakedLight[3i][3u];
    if (_e613 > 0f) {
        let _e618 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e618;
        let _e619 = textureDimensions(environmentMapTexture, 0i);
        let _e622 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e619)) / vec2(_e622));
    }
    let _e625 = (*v_7);
    let _e627 = (*n_14);
    r_3 = reflect(-(_e625), _e627);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e632 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e632);
    if NO_PROBES {
        probes = 0i;
    }
    i_8 = 0i;
    loop {
        let _e634 = i_8;
        if (_e634 < 4i) {
            let _e636 = i_8;
            let _e637 = probes;
            let _e639 = rest;
            if ((_e636 >= _e637) || (_e639 <= 0f)) {
                break;
            }
            let _e642 = i_8;
            param_183 = _e642;
            let _e643 = world_1;
            param_184 = _e643;
            let _e644 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_183), (&param_184));
            let _e645 = rest;
            w_1 = min(_e644, _e645);
            let _e647 = w_1;
            if (_e647 <= 0f) {
                continue;
            }
            let _e649 = w_1;
            let _e650 = i_8;
            let _e656 = unnamed_1.reflectionData[(5i + (2i * _e650))][3u];
            scale = (_e649 * _e656);
            let _e658 = scale;
            let _e659 = i_8;
            param_185 = _e659;
            let _e660 = world_1;
            param_186 = _e660;
            let _e661 = r_3;
            param_187 = _e661;
            let _e662 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187));
            param_188 = _e662;
            let _e663 = pitch_3;
            param_189 = _e663;
            let _e664 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_188), (&param_189));
            let _e665 = i_8;
            param_190 = _e664;
            param_191 = f32((_e665 + 1i));
            let _e668 = (*roughness_4);
            param_192 = _e668;
            let _e669 = grid_2;
            param_193 = _e669;
            let _e670 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_190), (&param_191), (&param_192), (&param_193));
            let _e672 = prefiltered;
            prefiltered = (_e672 + (_e670 * _e658));
            let _e674 = scale;
            let _e675 = (*n_14);
            param_194 = _e675;
            let _e676 = pitch_3;
            param_195 = _e676;
            let _e677 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_194), (&param_195));
            let _e678 = i_8;
            param_196 = _e677;
            param_197 = f32((_e678 + 1i));
            let _e681 = grid_2;
            param_198 = _e681;
            let _e682 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_196), (&param_197), (&param_198));
            let _e684 = irradianceOverPi;
            irradianceOverPi = (_e684 + (_e682 * _e674));
            let _e686 = w_1;
            let _e687 = rest;
            rest = (_e687 - _e686);
            continue;
        } else {
            break;
        }
        continuing {
            let _e689 = i_8;
            i_8 = (_e689 + 1i);
        }
    }
    let _e691 = rest;
    if (_e691 > 0f) {
        let _e693 = rest;
        let _e694 = intensity;
        let _e699 = unnamed_1.hazeColors[0i][3u];
        let _e702 = r_3;
        param_199 = _e702;
        let _e703 = pitch_3;
        param_200 = _e703;
        let _e704 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_199), (&param_200));
        param_201 = _e704;
        param_202 = 0f;
        let _e705 = (*roughness_4);
        param_203 = _e705;
        let _e706 = grid_2;
        param_204 = _e706;
        let _e707 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_201), (&param_202), (&param_203), (&param_204));
        let _e709 = prefiltered;
        prefiltered = (_e709 + (_e707 * ((_e693 * _e694) * (1f - _e699))));
        let _e711 = rest;
        let _e712 = intensity;
        let _e714 = (*n_14);
        param_205 = _e714;
        let _e715 = pitch_3;
        param_206 = _e715;
        let _e716 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_205), (&param_206));
        param_207 = _e716;
        param_208 = 0f;
        let _e717 = grid_2;
        param_209 = _e717;
        let _e718 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_207), (&param_208), (&param_209));
        let _e720 = irradianceOverPi;
        irradianceOverPi = (_e720 + (_e718 * (_e711 * _e712)));
    }
    let _e723 = baked[3u];
    if (_e723 > 0f) {
        let _e725 = baked;
        let _e728 = irradianceOverPi;
        dark = min(1f, (dot(_e725.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e728, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e733 = dark;
        let _e735 = baked[3u];
        let _e737 = prefiltered;
        prefiltered = (_e737 * mix(1f, _e733, _e735));
        let _e739 = irradianceOverPi;
        let _e740 = baked;
        let _e743 = baked[3u];
        irradianceOverPi = mix(_e739, _e740.xyz, vec3(_e743));
    }
    let _e746 = (*n_14);
    param_210 = _e746;
    let _e747 = r_3;
    param_211 = _e747;
    let _e748 = (*roughness_4);
    param_212 = _e748;
    let _e749 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
    liveLight = _e749;
    let _e750 = mirrorShare;
    let _e753 = traced[3u];
    traced[3u] = (_e753 * (1f - _e750));
    let _e756 = prefiltered;
    let _e758 = liveLight[3u];
    let _e761 = liveLight;
    let _e764 = traced;
    let _e767 = traced[3u];
    prefiltered = mix(((_e756 * (1f - _e758)) + _e761.xyz), _e764.xyz, vec3(_e767));
    let _e770 = (*n_14);
    let _e771 = (*v_7);
    let _e774 = (*roughness_4);
    param_213 = vec2<f32>(clamp(dot(_e770, _e771), 0f, 1f), _e774);
    let _e776 = pitch_3;
    param_214 = _e776;
    let _e777 = innerTile_u0028_vf2_u003b_f1_u003b((&param_213), (&param_214));
    lut = _e777;
    let _e778 = lut;
    let _e780 = grid_2;
    let _e782 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e778 + vec2<f32>(0f, 7f)) / _e780), 0f);
    ab_1 = _e782.xy;
    let _e784 = (*base_2);
    let _e785 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e784, vec3(_e785));
    let _e788 = f0_;
    let _e790 = ab_1[0u];
    let _e793 = ab_1[1u];
    let _e794 = (*metallic_1);
    f_6 = ((_e788 * _e790) + vec3((_e793 * mix(1f, 1f, _e794))));
    let _e799 = (*ao_1);
    let _e800 = prefiltered;
    let _e802 = f_6;
    (*reflection_1) = ((_e800 * _e799) * _e802);
    let _e804 = (*reflection_1);
    let _e805 = (*ao_1);
    let _e806 = irradianceOverPi;
    let _e808 = (*base_2);
    let _e810 = (*metallic_1);
    let _e813 = f_6;
    return (_e804 + ((((_e806 * _e805) * _e808) * (1f - _e810)) * (vec3(1f) - _e813)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e447 = (*areaShare);
    (*areaShare) = clamp(_e447, 0.000001f, 0.9999f);
    let _e449 = (*upright);
    let _e450 = (*upright);
    let _e452 = (*areaShare);
    if ((_e449 * _e450) > _e452) {
        let _e454 = (*upright);
        return max(_e454, 0f);
    }
    let _e456 = (*upright);
    let _e457 = (*upright);
    areaSlope = sqrt(max((1f - (_e456 * _e457)), 0.000001f));
    let _e462 = (*areaShare);
    areaCot = sqrt(((1f / _e462) - 1f));
    let _e466 = areaCot;
    let _e468 = (*upright);
    let _e470 = areaSlope;
    areaCut = clamp(((-(_e466) * _e468) / _e470), -1f, 1f);
    let _e473 = areaSlope;
    let _e474 = areaCut;
    let _e475 = areaCut;
    areaChord = (_e473 * sqrt((1f - (_e474 * _e475))));
    let _e480 = (*upright);
    let _e481 = areaCut;
    let _e484 = areaCot;
    let _e485 = areaChord;
    let _e488 = (*areaShare);
    let _e490 = areaChord;
    let _e491 = areaCot;
    areaSum = ((((_e480 * acos(_e481)) - (_e484 * _e485)) * _e488) + atan2(_e490, _e491));
    let _e494 = areaSum;
    let _e495 = (*areaShare);
    return max(0f, (_e494 / (3.1415927f * _e495)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_41: f32;

    let _e445 = (*a_5);
    let _e446 = (*b_3);
    areaPerp = cross(_e445, _e446);
    let _e448 = areaPerp;
    areaSine = length(_e448);
    let _e450 = areaPerp;
    let _e451 = areaSine;
    if (_e451 > 0.0001f) {
        let _e453 = areaSine;
        let _e454 = (*a_5);
        let _e455 = (*b_3);
        let _e458 = areaSine;
        local_41 = (atan2(_e453, dot(_e454, _e455)) / _e458);
    } else {
        local_41 = 1f;
    }
    let _e460 = local_41;
    return (_e450 * _e460);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_6: vec3<f32>;
    var b_4: vec3<f32>;
    var c_9: vec3<f32>;
    var d_23: vec3<f32>;
    var total_1: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var local_42: vec3<f32>;

    let _e457 = (*areaCenter);
    let _e458 = (*areaSide);
    let _e460 = (*areaRise);
    a_6 = normalize(((_e457 - _e458) - _e460));
    let _e463 = (*areaCenter);
    let _e464 = (*areaSide);
    let _e466 = (*areaRise);
    b_4 = normalize(((_e463 + _e464) - _e466));
    let _e469 = (*areaCenter);
    let _e470 = (*areaSide);
    let _e472 = (*areaRise);
    c_9 = normalize(((_e469 + _e470) + _e472));
    let _e475 = (*areaCenter);
    let _e476 = (*areaSide);
    let _e478 = (*areaRise);
    d_23 = normalize(((_e475 - _e476) + _e478));
    let _e481 = a_6;
    param_215 = _e481;
    let _e482 = b_4;
    param_216 = _e482;
    let _e483 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_215), (&param_216));
    let _e484 = b_4;
    param_217 = _e484;
    let _e485 = c_9;
    param_218 = _e485;
    let _e486 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_217), (&param_218));
    let _e488 = c_9;
    param_219 = _e488;
    let _e489 = d_23;
    param_220 = _e489;
    let _e490 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_219), (&param_220));
    let _e492 = d_23;
    param_221 = _e492;
    let _e493 = a_6;
    param_222 = _e493;
    let _e494 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_221), (&param_222));
    total_1 = ((((_e483 + _e486) + _e490) + _e494) * 0.5f);
    let _e497 = total_1;
    let _e498 = (*areaCenter);
    if (dot(_e497, _e498) < 0f) {
        let _e501 = total_1;
        local_42 = -(_e501);
    } else {
        let _e503 = total_1;
        local_42 = _e503;
    }
    let _e504 = local_42;
    return _e504;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_4: f32;
    var local_43: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l_3: vec3<f32>;
    var h_4: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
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
    var local_44: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_45: f32;
    var param_230: f32;
    var param_231: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e493 = (*v_8);
    let _e495 = (*n_15);
    areaMirror = reflect(-(_e493), _e495);
    let _e497 = areaMirror;
    let _e498 = (*areaFacing);
    slant_1 = dot(_e497, _e498);
    let _e500 = (*areaCenter_1);
    let _e501 = (*areaFacing);
    areaAhead = dot(_e500, _e501);
    let _e503 = slant_1;
    if (_e503 < -0.0001f) {
        let _e505 = areaAhead;
        let _e506 = slant_1;
        local_43 = (_e505 / _e506);
    } else {
        let _e508 = (*areaCenter_1);
        local_43 = (10000f * length(_e508));
    }
    let _e511 = local_43;
    reach_4 = _e511;
    let _e512 = areaMirror;
    let _e513 = reach_4;
    let _e515 = (*areaCenter_1);
    areaPoint = ((_e512 * _e513) - _e515);
    let _e517 = (*areaCenter_1);
    let _e518 = (*areaSide_1);
    let _e519 = areaPoint;
    let _e520 = (*areaSide_1);
    let _e522 = (*areaSide_1);
    let _e523 = (*areaSide_1);
    let _e529 = (*areaRise_1);
    let _e530 = areaPoint;
    let _e531 = (*areaRise_1);
    let _e533 = (*areaRise_1);
    let _e534 = (*areaRise_1);
    nearest_1 = ((_e517 + (_e518 * clamp((dot(_e519, _e520) / dot(_e522, _e523)), -1f, 1f))) + (_e529 * clamp((dot(_e530, _e531) / dot(_e533, _e534)), -1f, 1f)));
    let _e540 = nearest_1;
    l_3 = normalize(_e540);
    let _e542 = (*v_8);
    let _e543 = l_3;
    param_223 = (_e542 + _e543);
    let _e545 = (*n_15);
    param_224 = _e545;
    let _e546 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    h_4 = _e546;
    let _e547 = (*n_15);
    let _e548 = l_3;
    nl = clamp(dot(_e547, _e548), 0f, 1f);
    let _e551 = (*n_15);
    let _e552 = (*v_8);
    nv_1 = clamp(dot(_e551, _e552), 0f, 1f);
    let _e555 = (*n_15);
    let _e556 = h_4;
    nh = clamp(dot(_e555, _e556), 0f, 1f);
    let _e559 = (*v_8);
    let _e560 = h_4;
    vh = clamp(dot(_e559, _e560), 0f, 1f);
    let _e563 = (*roughness_5);
    let _e564 = (*roughness_5);
    let _e566 = (*roughness_5);
    let _e568 = (*roughness_5);
    a2_ = (((_e563 * _e564) * _e566) * _e568);
    let _e570 = nh;
    let _e571 = nh;
    let _e574 = a2_;
    let _e575 = nh;
    let _e577 = nh;
    f_7 = ((1f - (_e570 * _e571)) + ((_e574 * _e575) * _e577));
    let _e580 = nl;
    let _e581 = nv_1;
    let _e582 = nv_1;
    let _e584 = a2_;
    let _e587 = a2_;
    let _e591 = nv_1;
    let _e592 = nl;
    let _e593 = nl;
    let _e595 = a2_;
    let _e598 = a2_;
    smith = ((_e580 * sqrt((((_e581 * _e582) * (1f - _e584)) + _e587))) + (_e591 * sqrt((((_e592 * _e593) * (1f - _e595)) + _e598))));
    let _e603 = smith;
    if (_e603 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e605 = a2_;
    let _e606 = f_7;
    let _e608 = f_7;
    let _e611 = smith;
    let _e614 = nl;
    areaLobe = (((_e605 / ((3.1415927f * _e606) * _e608)) * (0.5f / _e611)) * _e614);
    let _e616 = areaLobe;
    let _e617 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e616 * _e617), 50f))));
    let _e623 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e623);
    let _e625 = areaRough;
    if (_e625 < 1f) {
        let _e627 = (*v_8);
        let _e628 = (*n_15);
        let _e631 = (*n_15)[0u];
        if (abs(_e631) < 0.9f) {
            let _e634 = (*n_15);
            local_44 = normalize(cross(_e634, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e637 = (*n_15);
            local_44 = normalize(cross(_e637, vec3<f32>(0f, 1f, 0f)));
        }
        param_225 = cross(_e627, _e628);
        let _e640 = local_44;
        param_226 = _e640;
        let _e641 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
        areaAcross = _e641;
        let _e642 = (*roughness_5);
        let _e644 = (*roughness_5);
        areaWide = ((2f * _e642) * _e644);
        let _e646 = areaWide;
        let _e647 = nv_1;
        areaNarrow = (_e646 * max(_e647, 0.05f));
        let _e650 = areaAcross;
        let _e651 = areaWide;
        let _e653 = (_e650 / vec3(_e651));
        let _e654 = areaAcross;
        let _e655 = areaMirror;
        let _e657 = areaNarrow;
        let _e659 = (cross(_e654, _e655) / vec3(_e657));
        let _e660 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e653.x, _e653.y, _e653.z), vec3<f32>(_e659.x, _e659.y, _e659.z), vec3<f32>(_e660.x, _e660.y, _e660.z)));
        let _e675 = areaSqueeze;
        let _e676 = (*areaCenter_1);
        let _e678 = areaSqueeze;
        let _e679 = (*areaSide_1);
        let _e681 = areaSqueeze;
        let _e682 = (*areaRise_1);
        param_227 = (_e675 * _e676);
        param_228 = (_e678 * _e679);
        param_229 = (_e681 * _e682);
        let _e684 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_227), (&param_228), (&param_229));
        areaGathered = _e684;
        let _e685 = areaGathered;
        areaShare_1 = length(_e685);
        let _e687 = areaSqueeze;
        let _e688 = l_3;
        areaToward = (_e687 * _e688);
        let _e690 = areaToward;
        let _e691 = areaToward;
        areaSpread = dot(_e690, _e691);
        let _e694 = areaToward[2u];
        let _e696 = areaWide;
        let _e698 = areaNarrow;
        let _e700 = areaSpread;
        let _e702 = areaSpread;
        areaDensity = (max(_e694, 0f) / ((((3.1415927f * _e696) * _e698) * _e700) * _e702));
        let _e705 = areaShare_1;
        if (_e705 > 0.000000001f) {
            let _e707 = areaShare_1;
            let _e710 = areaGathered[2u];
            let _e711 = areaShare_1;
            let _e713 = areaShare_1;
            param_230 = (_e710 / _e711);
            param_231 = (_e713 / 3.1415927f);
            let _e715 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_230), (&param_231));
            let _e717 = areaLobe;
            let _e718 = areaDensity;
            local_45 = (((_e707 / 3.1415927f) * _e715) * min((_e717 / max(_e718, 0.000000001f)), 1.5f));
        } else {
            local_45 = 0f;
        }
        let _e723 = local_45;
        areaInLobe = _e723;
        let _e724 = areaInLobe;
        let _e725 = areaFilled;
        let _e726 = areaRough;
        areaFilled = mix(_e724, _e725, _e726);
    }
    let _e728 = vh;
    schlick = pow((1f - _e728), 5f);
    let _e731 = schlick;
    let _e736 = (*base_3);
    let _e737 = schlick;
    let _e740 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e731)))), mix(_e736, vec3<f32>(1f, 1f, 1f), vec3(_e737)), vec3(_e740));
    let _e743 = areaFresnel;
    let _e744 = (*highlight);
    let _e745 = areaFilled;
    let _e748 = (*solidAngle);
    return (_e743 * (((_e744 * _e745) * 3.1415927f) / max(_e748, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e441 = (*index_2);
    let _e443 = (*index_2);
    let _e447 = textureLoad(localLightDataTexture, vec2<i32>((_e441 & 255i), (_e443 >> u32(8i))), 0i);
    return _e447;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_9: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_11: f32;
    var param_232: i32;
    var param_233: i32;
    var o_1: vec3<f32>;
    var q_16: vec2<f32>;
    var local_46: vec2<f32>;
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
    var local_47: f32;
    var local_48: f32;
    var param_234: vec4<f32>;
    var param_235: vec4<f32>;
    var param_236: f32;
    var phi_2818_: bool;
    var phi_2837_: bool;

    let _e468 = unnamed_1.localLights[1i][3u];
    let _e470 = (*i_9);
    let _e474 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e468) + (3i * (_e470 - i32(_e474))));
    let _e479 = (*ray_1);
    let _e481 = smokeMore;
    param_232 = (_e481 + 1i);
    let _e483 = lightTexel_u0028_i1_u003b((&param_232));
    let _e486 = smokeMore;
    param_233 = (_e486 + 2i);
    let _e488 = lightTexel_u0028_i1_u003b((&param_233));
    at_11 = ((length(_e479) - _e483.w) * _e488.w);
    let _e491 = at_11;
    if (_e491 <= 0f) {
        return 1f;
    }
    let _e493 = (*ray_1);
    let _e495 = (*ray_1)[0u];
    let _e498 = (*ray_1)[1u];
    let _e502 = (*ray_1)[2u];
    o_1 = (_e493 / vec3(max(((abs(_e495) + abs(_e498)) + abs(_e502)), 0.000000001f)));
    let _e509 = o_1[2u];
    if (_e509 >= 0f) {
        let _e511 = o_1;
        local_46 = _e511.xy;
    } else {
        let _e513 = o_1;
        let _e519 = o_1[0u];
        let _e523 = o_1[1u];
        local_46 = ((vec2(1f) - abs(_e513.yx)) * vec2<f32>(select(-1f, 1f, (_e519 >= 0f)), select(-1f, 1f, (_e523 >= 0f))));
    }
    let _e528 = local_46;
    q_16 = _e528;
    let _e529 = q_16;
    uv_8 = ((((_e529 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e536 = uv_8;
    first_1 = floor(_e536);
    let _e538 = uv_8;
    let _e539 = first_1;
    f_8 = (_e538 - _e539);
    let _e544 = unnamed_1.smokeMap[3i][0u];
    let _e546 = (*smokeSlot);
    let _e559 = unnamed_1.smokeMap[3i][1u];
    let _e561 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e544) + (128i * (_e546 - (i32(floor((f32(_e546) / f32(2i)))) * 2i)))), (i32(_e559) + (64i * (_e561 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e566 = n_16;
        if (_e566 < 4i) {
            let _e568 = n_16;
            let _e570 = n_16;
            smokeStep_1 = vec2<i32>((_e568 & 1i), (_e570 >> u32(1i)));
            let _e574 = first_1;
            let _e576 = smokeStep_1;
            texel_5 = (vec2<i32>(_e574) + _e576);
            let _e579 = smokeStep_1[0u];
            if (_e579 == 1i) {
                let _e582 = f_8[0u];
                local_47 = _e582;
            } else {
                let _e584 = f_8[0u];
                local_47 = (1f - _e584);
            }
            let _e586 = local_47;
            let _e588 = smokeStep_1[1u];
            if (_e588 == 1i) {
                let _e591 = f_8[1u];
                local_48 = _e591;
            } else {
                let _e593 = f_8[1u];
                local_48 = (1f - _e593);
            }
            let _e595 = local_48;
            share_2 = (_e586 * _e595);
            let _e598 = texel_5[0u];
            let _e599 = (_e598 < 0i);
            phi_2818_ = _e599;
            if !(_e599) {
                let _e602 = texel_5[0u];
                phi_2818_ = (_e602 > 63i);
            }
            let _e605 = phi_2818_;
            if _e605 {
                let _e607 = texel_5[0u];
                let _e610 = texel_5[1u];
                texel_5 = vec2<i32>(clamp(_e607, 0i, 63i), (63i - _e610));
            }
            let _e614 = texel_5[1u];
            let _e615 = (_e614 < 0i);
            phi_2837_ = _e615;
            if !(_e615) {
                let _e618 = texel_5[1u];
                phi_2837_ = (_e618 > 63i);
            }
            let _e621 = phi_2837_;
            if _e621 {
                let _e623 = texel_5[0u];
                let _e626 = texel_5[1u];
                texel_5 = vec2<i32>((63i - _e623), clamp(_e626, 0i, 63i));
            }
            let _e629 = origin_2;
            let _e630 = texel_5;
            texel_5 = (_e629 + (clamp(_e630, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e634 = share_2;
            let _e635 = texel_5;
            let _e636 = textureLoad(localLightDataTexture, _e635, 0i);
            let _e638 = smokeNear_2;
            smokeNear_2 = (_e638 + (_e636 * _e634));
            let _e640 = share_2;
            let _e641 = texel_5;
            let _e643 = textureLoad(localLightDataTexture, (_e641 + vec2<i32>(1i, 0i)), 0i);
            let _e645 = smokeFar_2;
            smokeFar_2 = (_e645 + (_e643 * _e640));
            continue;
        } else {
            break;
        }
        continuing {
            let _e647 = n_16;
            n_16 = (_e647 + 1i);
        }
    }
    let _e649 = smokeNear_2;
    param_234 = _e649;
    let _e650 = smokeFar_2;
    param_235 = _e650;
    let _e651 = at_11;
    param_236 = _e651;
    let _e652 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
    return _e652;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_12: i32;
    var param_237: i32;
    var param_238: i32;
    var param_239: i32;
    var param_240: i32;

    let _e449 = unnamed_1.localLights[0i][0u];
    let _e452 = (*tile_1);
    at_12 = ((4i * i32(_e449)) + (4i * _e452));
    let _e455 = at_12;
    param_237 = _e455;
    let _e456 = lightTexel_u0028_i1_u003b((&param_237));
    let _e457 = at_12;
    param_238 = (_e457 + 1i);
    let _e459 = lightTexel_u0028_i1_u003b((&param_238));
    let _e460 = at_12;
    param_239 = (_e460 + 2i);
    let _e462 = lightTexel_u0028_i1_u003b((&param_239));
    let _e463 = at_12;
    param_240 = (_e463 + 3i);
    let _e465 = lightTexel_u0028_i1_u003b((&param_240));
    return mat4x4<f32>(vec4<f32>(_e456.x, _e456.y, _e456.z, _e456.w), vec4<f32>(_e459.x, _e459.y, _e459.z, _e459.w), vec4<f32>(_e462.x, _e462.y, _e462.z, _e462.w), vec4<f32>(_e465.x, _e465.y, _e465.z, _e465.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot_2: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_6: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_49: i32;
    var param_243: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_244: i32;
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
    var param_245: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_3: f32;
    var gap_5: vec4<f32>;
    var a_7: f32;
    var param_246: f32;
    var b_5: f32;
    var param_247: f32;
    var c_10: f32;
    var param_248: f32;
    var d_24: f32;
    var param_249: f32;
    var phi_4568_: bool;
    var phi_4579_: bool;

    let _e489 = textureDimensions(localShadowMapTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e489));
    let _e493 = size_6[0u];
    tile_2 = vec2((_e493 / 6f));
    let _e496 = (*setting);
    slot = (i32(_e496) - 1i);
    let _e500 = size_6[1u];
    let _e502 = tile_2[1u];
    rows = i32(((_e500 / _e502) + 0.5f));
    let _e506 = (*distanceToLight);
    let _e509 = tile_2[0u];
    footprint = ((2f * _e506) / _e509);
    let _e511 = (*shadowSpread);
    let _e512 = footprint;
    footprint = (_e512 * _e511);
    let _e514 = surfaceNormal_1;
    param_241 = _e514;
    param_242 = vec3<f32>(0f, 1f, 0f);
    let _e515 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    normal = _e515;
    let _e516 = normal;
    let _e517 = (*l_4);
    nl_1 = dot(_e516, _e517);
    let _e519 = nl_1;
    if (_e519 < 0f) {
        let _e521 = normal;
        normal = -(_e521);
    }
    let _e523 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e523 > 1f));
    let _e526 = world_1;
    let _e527 = shadowOffset;
    let _e529 = footprint;
    let _e530 = normal;
    let _e531 = nl_1;
    let _e532 = nl_1;
    let _e538 = towardLight;
    let _e539 = (*l_4);
    receiver = ((_e526 + _e527) + (((_e530 * sqrt(max(0f, (1f - (_e531 * _e532))))) + (_e539 * _e538)) * _e529));
    let _e544 = (*spot_2);
    if _e544 {
        local_49 = 0i;
    } else {
        let _e545 = receiver;
        let _e546 = (*position);
        param_243 = (_e545 - _e546);
        let _e548 = pointFace_u0028_vf3_u003b((&param_243));
        local_49 = _e548;
    }
    let _e549 = local_49;
    face_3 = _e549;
    let _e550 = slot;
    let _e551 = rows;
    let _e553 = face_3;
    let _e555 = slot;
    let _e556 = rows;
    cell_2 = vec2<i32>(((_e550 / _e551) + _e553), (_e555 - (i32(floor((f32(_e555) / f32(_e556)))) * _e556)));
    let _e566 = cell_2[1u];
    let _e569 = cell_2[0u];
    param_244 = ((6i * _e566) + _e569);
    let _e571 = localShadowMatrix_u0028_i1_u003b((&param_244));
    let _e572 = receiver;
    clip_4 = (_e571 * vec4<f32>(_e572.x, _e572.y, _e572.z, 1f));
    let _e579 = clip_4[3u];
    if (_e579 <= 0f) {
        return 1f;
    }
    let _e581 = clip_4;
    let _e584 = clip_4[3u];
    p_13 = (_e581.xyz / vec3(_e584));
    let _e588 = p_13[2u];
    let _e589 = (_e588 < 0f);
    phi_4568_ = _e589;
    if !(_e589) {
        let _e592 = p_13[2u];
        phi_4568_ = (_e592 > 1f);
    }
    let _e595 = phi_4568_;
    phi_4579_ = _e595;
    if !(_e595) {
        let _e597 = p_13;
        phi_4579_ = any((abs(_e597.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e603 = phi_4579_;
    if _e603 {
        return 1f;
    }
    let _e604 = p_13;
    uv_9 = ((_e604.xy * 0.5f) + vec2(0.5f));
    let _e610 = uv_9[1u];
    uv_9[1u] = (1f - _e610);
    let _e613 = uv_9;
    let _e614 = tile_2;
    texel_6 = ((_e613 * _e614) - vec2(0.5f));
    let _e618 = texel_6;
    first_2 = (floor(_e618) + vec2(0.5f));
    let _e622 = tile_2;
    let _e623 = cell_2;
    origin_3 = (_e622 * vec2<f32>(_e623));
    let _e626 = origin_3;
    let _e627 = first_2;
    let _e628 = tile_2;
    let _e633 = size_6;
    lo_5 = ((_e626 + clamp(_e627, vec2<f32>(0.5f, 0.5f), (_e628 - vec2(0.5f)))) / _e633);
    let _e635 = origin_3;
    let _e636 = first_2;
    let _e639 = tile_2;
    let _e644 = size_6;
    hi_5 = ((_e635 + clamp((_e636 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e639 - vec2(0.5f)))) / _e644);
    let _e646 = texel_6;
    f_9 = fract(_e646);
    let _e649 = p_13[2u];
    z_3 = (_e649 - 0.0000005f);
    let _e651 = lo_5;
    let _e652 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e651, 0f);
    let _e655 = hi_5[0u];
    let _e657 = lo_5[1u];
    let _e659 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e655, _e657), 0f);
    let _e662 = lo_5[0u];
    let _e664 = hi_5[1u];
    let _e666 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e662, _e664), 0f);
    let _e668 = hi_5;
    let _e669 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e668, 0f);
    storedDepth = vec4<f32>(_e652.x, _e659.x, _e666.x, _e669.x);
    let _e672 = entersSurface_u0028_();
    lightEnters_2 = _e672;
    let _e673 = lightEnters_2;
    if _e673 {
        let _e675 = cell_2[1u];
        let _e678 = cell_2[0u];
        param_245 = ((6i * _e675) + _e678);
        let _e680 = localShadowMatrix_u0028_i1_u003b((&param_245));
        m_1 = _e680;
        let _e683 = m_1[0][2u];
        let _e686 = m_1[1][2u];
        let _e689 = m_1[2][2u];
        alongZ = vec3<f32>(_e683, _e686, _e689);
        let _e693 = m_1[0][3u];
        let _e696 = m_1[1][3u];
        let _e699 = m_1[2][3u];
        alongW = vec3<f32>(_e693, _e696, _e699);
        let _e701 = alongZ;
        let _e702 = alongW;
        let _e704 = alongW;
        let _e705 = alongW;
        slope_1 = (dot(_e701, _e702) / dot(_e704, _e705));
        let _e710 = m_1[3][2u];
        let _e711 = slope_1;
        let _e714 = m_1[3][3u];
        start_3 = (_e710 - (_e711 * _e714));
        let _e718 = clip_4[3u];
        let _e719 = start_3;
        let _e720 = storedDepth;
        let _e721 = slope_1;
        gap_5 = (vec4(_e718) - (vec4(_e719) / min((_e720 - vec4(_e721)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e730 = gap_5[0u];
        param_246 = _e730;
        let _e731 = pastOccluder_u0028_f1_u003b((&param_246));
        a_7 = _e731;
        let _e733 = gap_5[1u];
        param_247 = _e733;
        let _e734 = pastOccluder_u0028_f1_u003b((&param_247));
        b_5 = _e734;
        let _e736 = gap_5[2u];
        param_248 = _e736;
        let _e737 = pastOccluder_u0028_f1_u003b((&param_248));
        c_10 = _e737;
        let _e739 = gap_5[3u];
        param_249 = _e739;
        let _e740 = pastOccluder_u0028_f1_u003b((&param_249));
        d_24 = _e740;
    } else {
        let _e741 = z_3;
        let _e743 = storedDepth[0u];
        a_7 = step(_e741, _e743);
        let _e745 = z_3;
        let _e747 = storedDepth[1u];
        b_5 = step(_e745, _e747);
        let _e749 = z_3;
        let _e751 = storedDepth[2u];
        c_10 = step(_e749, _e751);
        let _e753 = z_3;
        let _e755 = storedDepth[3u];
        d_24 = step(_e753, _e755);
    }
    let _e757 = a_7;
    let _e758 = b_5;
    let _e760 = f_9[0u];
    let _e762 = c_10;
    let _e763 = d_24;
    let _e765 = f_9[0u];
    let _e768 = f_9[1u];
    let _e770 = (*setting);
    return mix(mix(mix(_e757, _e758, _e760), mix(_e762, _e763, _e765), _e768), 1f, fract(_e770));
}

fn patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b(patternCorner: ptr<function, vec2<i32>>, patternSpot: ptr<function, vec2<f32>>, patternMip: ptr<function, i32>, patternPlain: ptr<function, bool>) -> vec3<f32> {
    var patternCount: i32;
    var patternAt: vec2<f32>;
    var patternEntry: vec2<i32>;
    var patternPart: vec2<f32>;
    var patternFour: vec4<f32>;
    var patternShare: vec4<f32>;
    var patternRed: vec4<f32>;
    var patternGreen: vec4<f32>;
    var patternBlue: vec4<f32>;

    let _e453 = (*patternMip);
    patternCount = (256i >> u32(_e453));
    let _e456 = (*patternSpot);
    let _e460 = patternCount;
    patternAt = ((clamp(_e456, vec2(0f), vec2(1f)) * f32((_e460 - 1i))) + vec2(0.5f));
    let _e466 = patternAt;
    let _e468 = patternCount;
    patternEntry = min(vec2<i32>(_e466), vec2((_e468 - 1i)));
    let _e472 = patternAt;
    let _e473 = patternEntry;
    patternPart = (_e472 - vec2<f32>(_e473));
    let _e476 = (*patternMip);
    if (_e476 > 0i) {
        let _e478 = (*patternMip);
        let _e483 = patternEntry;
        patternEntry = (_e483 + vec2<i32>(256i, (256i - (512i >> u32(_e478)))));
    }
    let _e485 = (*patternCorner);
    let _e486 = patternEntry;
    let _e488 = textureLoad(localLightDataTexture, (_e485 + _e486), 0i);
    patternFour = _e488;
    let _e490 = patternPart[0u];
    let _e493 = patternPart[1u];
    let _e497 = patternPart[0u];
    let _e499 = patternPart[1u];
    let _e503 = patternPart[0u];
    let _e506 = patternPart[1u];
    let _e509 = patternPart[0u];
    let _e511 = patternPart[1u];
    patternShare = vec4<f32>(((1f - _e490) * (1f - _e493)), (_e497 * (1f - _e499)), ((1f - _e503) * _e506), (_e509 * _e511));
    let _e514 = (*patternPlain);
    if _e514 {
        let _e515 = patternFour;
        let _e516 = patternShare;
        return vec3(dot(_e515, _e516));
    }
    let _e519 = patternFour;
    patternRed = floor((_e519 / vec4(65536f)));
    let _e523 = patternFour;
    let _e524 = patternRed;
    patternGreen = floor(((_e523 - (_e524 * 65536f)) / vec4(256f)));
    let _e530 = patternFour;
    let _e531 = patternRed;
    let _e534 = patternGreen;
    patternBlue = ((_e530 - (_e531 * 65536f)) - (_e534 * 256f));
    let _e537 = patternRed;
    let _e538 = patternRed;
    let _e540 = patternShare;
    let _e542 = patternGreen;
    let _e543 = patternGreen;
    let _e545 = patternShare;
    let _e547 = patternBlue;
    let _e548 = patternBlue;
    let _e550 = patternShare;
    return (vec3<f32>(dot((_e537 * _e538), _e540), dot((_e542 * _e543), _e545), dot((_e547 * _e548), _e550)) / vec3(65025f));
}

fn lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(patternRecord: ptr<function, i32>, patternAxis: ptr<function, vec3<f32>>, ray_2: ptr<function, vec3<f32>>, dx: ptr<function, vec3<f32>>, dy: ptr<function, vec3<f32>>) -> vec3<f32> {
    var patternRight: vec3<f32>;
    var param_250: i32;
    var patternPlace: vec3<f32>;
    var param_251: i32;
    var patternRise: vec3<f32>;
    var patternFlat: vec2<f32>;
    var patternX: vec2<f32>;
    var patternY: vec2<f32>;
    var patternAhead: f32;
    var patternKind: i32;
    var patternSpot_1: vec2<f32>;
    var patternBlur: f32;
    var patternFar: f32;
    var patternOut: f32;
    var local_50: f32;
    var patternLine: vec3<f32>;
    var patternTurn: f32;
    var patternMip_1: f32;
    var patternSharp: i32;
    var patternMix: f32;
    var patternCorner_1: vec2<i32>;
    var patternPlain_1: bool;
    var patternLight: vec3<f32>;
    var param_252: vec2<i32>;
    var param_253: vec2<f32>;
    var param_254: i32;
    var param_255: bool;
    var param_256: vec2<i32>;
    var param_257: vec2<f32>;
    var param_258: i32;
    var param_259: bool;

    let _e476 = (*patternRecord);
    param_250 = (_e476 + 1i);
    let _e478 = lightTexel_u0028_i1_u003b((&param_250));
    patternRight = _e478.xyz;
    let _e480 = (*patternRecord);
    param_251 = (_e480 + 2i);
    let _e482 = lightTexel_u0028_i1_u003b((&param_251));
    patternPlace = _e482.xyz;
    let _e484 = patternRight;
    let _e485 = (*patternAxis);
    patternRise = cross(_e484, _e485);
    let _e487 = (*ray_2);
    let _e488 = patternRight;
    let _e490 = (*ray_2);
    let _e491 = patternRise;
    patternFlat = vec2<f32>(dot(_e487, _e488), dot(_e490, _e491));
    let _e494 = (*dx);
    let _e495 = patternRight;
    let _e497 = (*dx);
    let _e498 = patternRise;
    patternX = vec2<f32>(dot(_e494, _e495), dot(_e497, _e498));
    let _e501 = (*dy);
    let _e502 = patternRight;
    let _e504 = (*dy);
    let _e505 = patternRise;
    patternY = vec2<f32>(dot(_e501, _e502), dot(_e504, _e505));
    let _e508 = (*ray_2);
    let _e509 = (*patternAxis);
    patternAhead = dot(_e508, _e509);
    let _e512 = patternPlace[2u];
    patternKind = i32(_e512);
    let _e514 = patternKind;
    if ((_e514 & 1i) == 0i) {
        let _e517 = patternAhead;
        if (_e517 <= 0.00001f) {
            return vec3<f32>(0f, 0f, 0f);
        }
        let _e519 = patternAhead;
        let _e520 = patternFlat;
        patternFlat = (_e520 / vec2(_e519));
        let _e524 = patternFlat[0u];
        let _e526 = patternFlat[1u];
        patternSpot_1 = (vec2(0.5f) + (vec2<f32>(_e524, -(_e526)) * 0.5f));
        let _e532 = patternX;
        let _e533 = patternFlat;
        let _e534 = (*dx);
        let _e535 = (*patternAxis);
        let _e540 = patternAhead;
        patternX = (((_e532 - (_e533 * dot(_e534, _e535))) * 0.5f) / vec2(_e540));
        let _e543 = patternY;
        let _e544 = patternFlat;
        let _e545 = (*dy);
        let _e546 = (*patternAxis);
        let _e551 = patternAhead;
        patternY = (((_e543 - (_e544 * dot(_e545, _e546))) * 0.5f) / vec2(_e551));
        let _e554 = patternX;
        let _e555 = patternX;
        let _e557 = patternY;
        let _e558 = patternY;
        patternBlur = max(dot(_e554, _e555), dot(_e557, _e558));
    } else {
        let _e561 = (*ray_2);
        patternFar = max(length(_e561), 0.00001f);
        let _e564 = patternFlat;
        patternOut = length(_e564);
        let _e566 = patternOut;
        let _e567 = patternFar;
        if (_e566 > (0.000001f * _e567)) {
            let _e571 = patternFlat[0u];
            let _e573 = patternFlat[1u];
            local_50 = fract((atan2(_e571, _e573) / 6.2831855f));
        } else {
            local_50 = 0f;
        }
        let _e577 = local_50;
        let _e578 = patternAhead;
        let _e580 = patternFar;
        patternSpot_1 = vec2<f32>(_e577, (acos(clamp((-(_e578) / _e580), -1f, 1f)) / 3.1415927f));
        let _e586 = (*ray_2);
        let _e587 = patternFar;
        patternLine = (_e586 / vec3(_e587));
        let _e590 = patternLine;
        let _e591 = (*dx);
        let _e592 = patternLine;
        let _e595 = (*dx);
        (*dx) = (_e595 - (_e590 * dot(_e591, _e592)));
        let _e597 = patternLine;
        let _e598 = (*dy);
        let _e599 = patternLine;
        let _e602 = (*dy);
        (*dy) = (_e602 - (_e597 * dot(_e598, _e599)));
        let _e604 = patternFar;
        let _e606 = patternOut;
        let _e608 = patternFar;
        patternTurn = ((3.1415927f * _e604) * clamp(((2f * _e606) / _e608), 0.5f, 1f));
        let _e612 = (*dx);
        let _e613 = (*dx);
        let _e615 = (*dy);
        let _e616 = (*dy);
        let _e619 = patternTurn;
        let _e620 = patternTurn;
        patternBlur = (max(dot(_e612, _e613), dot(_e615, _e616)) / (_e619 * _e620));
    }
    let _e623 = patternBlur;
    patternMip_1 = clamp((0.5f * log2(max((_e623 * 65025f), 1f))), 0f, 7f);
    let _e629 = patternMip_1;
    patternSharp = i32(_e629);
    let _e631 = patternMip_1;
    let _e632 = patternSharp;
    patternMix = (_e631 - f32(_e632));
    let _e635 = patternPlace;
    patternCorner_1 = vec2<i32>(_e635.xy);
    let _e638 = patternKind;
    patternPlain_1 = ((_e638 & 2i) != 0i);
    let _e641 = patternCorner_1;
    param_252 = _e641;
    let _e642 = patternSpot_1;
    param_253 = _e642;
    let _e643 = patternSharp;
    param_254 = _e643;
    let _e644 = patternPlain_1;
    param_255 = _e644;
    let _e645 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_252), (&param_253), (&param_254), (&param_255));
    patternLight = _e645;
    let _e646 = patternMix;
    let _e648 = patternSharp;
    if ((_e646 > 0f) && (_e648 < 7i)) {
        let _e651 = patternLight;
        let _e652 = patternSharp;
        let _e654 = patternCorner_1;
        param_256 = _e654;
        let _e655 = patternSpot_1;
        param_257 = _e655;
        param_258 = (_e652 + 1i);
        let _e656 = patternPlain_1;
        param_259 = _e656;
        let _e657 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_256), (&param_257), (&param_258), (&param_259));
        let _e658 = patternMix;
        patternLight = mix(_e651, _e657, vec3(_e658));
    }
    let _e661 = patternLight;
    return _e661;
}

fn coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(a2_1: ptr<function, f32>, highlight_1: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var coatHalf: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var coatFall: f32;
    var smith_1: f32;

    let _e453 = (*v_9);
    let _e454 = (*l_5);
    param_260 = (_e453 + _e454);
    let _e456 = (*n_17);
    param_261 = _e456;
    let _e457 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_260), (&param_261));
    coatHalf = _e457;
    let _e458 = (*n_17);
    let _e459 = (*l_5);
    nl_2 = clamp(dot(_e458, _e459), 0f, 1f);
    let _e462 = (*n_17);
    let _e463 = (*v_9);
    nv_2 = clamp(dot(_e462, _e463), 0f, 1f);
    let _e466 = (*n_17);
    let _e467 = coatHalf;
    nh_1 = clamp(dot(_e466, _e467), 0f, 1f);
    let _e470 = nh_1;
    let _e471 = nh_1;
    let _e474 = (*a2_1);
    let _e475 = nh_1;
    let _e477 = nh_1;
    coatFall = ((1f - (_e470 * _e471)) + ((_e474 * _e475) * _e477));
    let _e480 = nl_2;
    let _e481 = nv_2;
    let _e482 = nv_2;
    let _e484 = (*a2_1);
    let _e487 = (*a2_1);
    let _e491 = nv_2;
    let _e492 = nl_2;
    let _e493 = nl_2;
    let _e495 = (*a2_1);
    let _e498 = (*a2_1);
    smith_1 = ((_e480 * sqrt((((_e481 * _e482) * (1f - _e484)) + _e487))) + (_e491 * sqrt((((_e492 * _e493) * (1f - _e495)) + _e498))));
    let _e503 = smith_1;
    if (_e503 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e505 = nl_2;
    let _e506 = (*highlight_1);
    let _e508 = (*a2_1);
    let _e510 = coatFall;
    let _e511 = coatFall;
    let _e514 = smith_1;
    let _e517 = (*v_9);
    let _e518 = coatHalf;
    return vec3((((((_e505 * _e506) * _e508) / (_e510 * _e511)) * (0.5f / _e514)) * (0.04f + (0.96f * pow((1f - clamp(dot(_e517, _e518), 0f, 1f)), 5f)))));
}

fn throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(coatShare: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> f32 {
    let _e444 = (*n_18);
    let _e445 = (*v_10);
    let _e452 = (*n_18);
    let _e453 = (*l_6);
    let _e461 = (*coatShare);
    return mix(1f, ((0.96f - (0.96f * pow((1f - clamp(dot(_e444, _e445), 0f, 1f)), 5f))) * (0.96f - (0.96f * pow((1f - clamp(dot(_e452, _e453), 0f, 1f)), 5f)))), _e461);
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, a2_2: ptr<function, f32>, highlight_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, v_11: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var nl_3: f32;
    var nv_3: f32;
    var nh_2: f32;
    var vh_1: f32;
    var f_10: f32;
    var distribution: f32;
    var smith_2: f32;
    var specular: f32;
    var local_51: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e462 = (*v_11);
    let _e463 = (*l_7);
    param_262 = (_e462 + _e463);
    let _e465 = (*n_19);
    param_263 = _e465;
    let _e466 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_262), (&param_263));
    h_5 = _e466;
    let _e467 = (*n_19);
    let _e468 = (*l_7);
    nl_3 = clamp(dot(_e467, _e468), 0f, 1f);
    let _e471 = (*n_19);
    let _e472 = (*v_11);
    nv_3 = clamp(dot(_e471, _e472), 0f, 1f);
    let _e475 = (*n_19);
    let _e476 = h_5;
    nh_2 = clamp(dot(_e475, _e476), 0f, 1f);
    let _e479 = (*v_11);
    let _e480 = h_5;
    vh_1 = clamp(dot(_e479, _e480), 0f, 1f);
    let _e483 = nh_2;
    let _e484 = nh_2;
    let _e487 = (*a2_2);
    let _e488 = nh_2;
    let _e490 = nh_2;
    f_10 = ((1f - (_e483 * _e484)) + ((_e487 * _e488) * _e490));
    let _e493 = (*a2_2);
    let _e494 = f_10;
    let _e496 = f_10;
    distribution = (_e493 / ((3.1415927f * _e494) * _e496));
    let _e499 = nl_3;
    let _e500 = nv_3;
    let _e501 = nv_3;
    let _e503 = (*a2_2);
    let _e506 = (*a2_2);
    let _e510 = nv_3;
    let _e511 = nl_3;
    let _e512 = nl_3;
    let _e514 = (*a2_2);
    let _e517 = (*a2_2);
    smith_2 = ((_e499 * sqrt((((_e500 * _e501) * (1f - _e503)) + _e506))) + (_e510 * sqrt((((_e511 * _e512) * (1f - _e514)) + _e517))));
    let _e522 = smith_2;
    if (_e522 > 0f) {
        let _e524 = (*highlight_2);
        let _e525 = distribution;
        let _e527 = smith_2;
        local_51 = ((_e524 * _e525) * (0.5f / _e527));
    } else {
        local_51 = 0f;
    }
    let _e530 = local_51;
    specular = _e530;
    let _e531 = vh_1;
    schlick_1 = pow((1f - _e531), 5f);
    let _e534 = (*base_4);
    let _e537 = specular;
    let _e539 = schlick_1;
    dielectric = mix((_e534 / vec3(3.1415927f)), vec3(_e537), vec3((1f * (0.04f + (0.96f * _e539)))));
    let _e545 = (*base_4);
    let _e546 = schlick_1;
    let _e549 = specular;
    metal = (mix(_e545, vec3<f32>(1f, 1f, 1f), vec3(_e546)) * _e549);
    let _e551 = nl_3;
    let _e553 = dielectric;
    let _e554 = metal;
    let _e555 = (*metallic_3);
    return (mix(_e553, _e554, vec3(_e555)) * (3.1415927f * _e551));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e444 = (*scatter)[0u];
    let _e446 = (*scatter)[1u];
    let _e448 = (*scatter)[2u];
    mostScatter = max(_e444, max(_e446, _e448));
    let _e451 = (*shadow_1);
    let _e454 = mostScatter;
    let _e455 = (*scatter);
    return pow(vec3(max(_e451, 0.00001f)), clamp((vec3(_e454) / max(_e455, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, a2_3: ptr<function, f32>, highlight_3: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_20: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_12: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_6: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_266: vec3<f32>;
    var param_267: f32;
    var param_268: f32;
    var param_269: f32;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;

    let _e462 = (*v_12);
    let _e463 = (*l_8);
    param_264 = (_e462 + _e463);
    let _e465 = (*n_20);
    param_265 = _e465;
    let _e466 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_264), (&param_265));
    h_6 = _e466;
    let _e467 = (*n_20);
    let _e468 = (*l_8);
    let _e471 = (*smoothNormal);
    let _e472 = (*l_8);
    let _e475 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e467, _e468)), vec3(dot(_e471, _e472)), min((_e475 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e479 = facing_1;
    let _e480 = (*scatter_1);
    let _e482 = (*scatter_1);
    wrapLight = clamp(((_e479 + _e480) / (vec3(1f) + _e482)), vec3(0f), vec3(1f));
    let _e489 = wrapLight;
    let _e491 = (*scatter_1);
    let _e495 = (*scatter_1);
    let _e499 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e489, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e491)) * (vec3(2f) + _e495)) / (vec3(2f) + (_e499 * 2f)));
    let _e504 = (*v_12);
    let _e505 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e504, _e505), 0f, 1f)), 5f))));
    let _e513 = (*base_5);
    let _e514 = fresnel;
    let _e517 = wrapDiffuse;
    param_266 = vec3<f32>(0f, 0f, 0f);
    param_267 = 0f;
    let _e519 = (*a2_3);
    param_268 = _e519;
    let _e520 = (*highlight_3);
    param_269 = _e520;
    let _e521 = (*n_20);
    param_270 = _e521;
    let _e522 = (*v_12);
    param_271 = _e522;
    let _e523 = (*l_8);
    param_272 = _e523;
    let _e524 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_266), (&param_267), (&param_268), (&param_269), (&param_270), (&param_271), (&param_272));
    return (((_e513 * (1f - _e514)) * _e517) + _e524);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e442 = (*width_1);
    let _e444 = (*offset_13);
    let _e446 = (*offset_13);
    let _e448 = (*width_1);
    let _e449 = (*width_1);
    return ((0.3989423f / _e442) * exp((((-0.5f * _e444) * _e446) / (_e448 * _e449))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_4: ptr<function, f32>, t_3: ptr<function, vec3<f32>>, v_13: ptr<function, vec3<f32>>, l_9: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var light_10: vec3<f32>;
    var param_273: f32;
    var param_274: f32;
    var bentIndex: f32;
    var h_7: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_275: f32;
    var param_276: f32;
    var edge_4: f32;
    var param_277: f32;
    var param_278: f32;
    var facing_2: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e476 = (*highlight_4);
    (*highlight_4) = (_e476 * 1f);
    let _e478 = (*t_3);
    let _e479 = (*l_9);
    sinL = clamp(dot(_e478, _e479), -1f, 1f);
    let _e482 = (*t_3);
    let _e483 = (*v_13);
    sinV = clamp(dot(_e482, _e483), -1f, 1f);
    let _e486 = sinV;
    let _e488 = sinL;
    cosD = cos((0.5f * abs((asin(_e486) - asin(_e488)))));
    let _e494 = (*l_9);
    let _e495 = sinL;
    let _e496 = (*t_3);
    lAcross = (_e494 - (_e496 * _e495));
    let _e499 = (*v_13);
    let _e500 = sinV;
    let _e501 = (*t_3);
    vAcross = (_e499 - (_e501 * _e500));
    let _e504 = lAcross;
    let _e505 = vAcross;
    let _e507 = lAcross;
    let _e508 = lAcross;
    let _e510 = vAcross;
    let _e511 = vAcross;
    cosPhi = (dot(_e504, _e505) * inverseSqrt(((dot(_e507, _e508) * dot(_e510, _e511)) + 0.000001f)));
    let _e517 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e517)), 0f, 1f));
    let _e522 = (*roughness_6);
    let _e523 = (*roughness_6);
    width_2 = max((_e522 * _e523), 0.03f);
    let _e528 = unnamed.drawFiber[1u];
    scaleLean = _e528;
    let _e529 = sinL;
    let _e530 = sinV;
    sinSum = (_e529 + _e530);
    let _e532 = (*v_13);
    let _e533 = (*l_9);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e532, _e533))), 0f, 1f))), 5f);
    let _e541 = (*base_6);
    hairPigment = clamp(_e541, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e543 = (*highlight_4);
    let _e544 = sinSum;
    let _e545 = scaleLean;
    let _e548 = width_2;
    param_273 = _e548;
    param_274 = (_e544 + (2f * _e545));
    let _e549 = strandLobe_u0028_f1_u003b_f1_u003b((&param_273), (&param_274));
    let _e552 = cosHalf;
    let _e554 = grazeWeight;
    light_10 = vec3(((((_e543 * _e549) * 0.25f) * _e552) * (0.0465f + (0.9535f * _e554))));
    let _e559 = cosD;
    let _e561 = cosD;
    bentIndex = ((1.19f / _e559) + (0.36f * _e561));
    let _e564 = cosPhi;
    let _e567 = bentIndex;
    let _e570 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e564)) / _e567)) * _e570);
    let _e572 = cosD;
    let _e573 = h_7;
    let _e574 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e572 * sqrt(clamp((1f - (_e573 * _e574)), 0f, 1f)))), 5f))));
    let _e585 = hairPigment;
    let _e586 = h_7;
    let _e587 = h_7;
    let _e589 = bentIndex;
    let _e590 = bentIndex;
    let _e597 = cosD;
    passOnce = pow(_e585, vec3(((0.5f * sqrt(clamp((1f - ((_e586 * _e587) / (_e589 * _e590))), 0f, 1f))) / _e597)));
    let _e603 = unnamed.drawFiber[0u];
    let _e604 = width_2;
    let _e606 = sinSum;
    let _e607 = scaleLean;
    param_275 = (0.5f * _e604);
    param_276 = (_e606 - _e607);
    let _e609 = strandLobe_u0028_f1_u003b_f1_u003b((&param_275), (&param_276));
    let _e611 = cosPhi;
    let _e616 = passIn;
    let _e618 = passIn;
    let _e620 = passOnce;
    let _e622 = light_10;
    light_10 = (_e622 + (_e620 * ((((_e603 * _e609) * exp(((-3.65f * _e611) - 3.98f))) * _e616) * _e618)));
    let _e624 = cosD;
    edge_4 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e624)), 5f))));
    let _e631 = (*highlight_4);
    let _e632 = width_2;
    let _e634 = sinSum;
    let _e635 = scaleLean;
    param_277 = (2f * _e632);
    param_278 = (_e634 - (4f * _e635));
    let _e638 = strandLobe_u0028_f1_u003b_f1_u003b((&param_277), (&param_278));
    let _e640 = cosPhi;
    let _e645 = edge_4;
    let _e647 = edge_4;
    let _e649 = edge_4;
    let _e652 = hairPigment;
    let _e653 = cosD;
    let _e658 = light_10;
    light_10 = (_e658 + (pow(_e652, vec3((0.8f / _e653))) * (((((_e631 * _e638) * exp(((17f * _e640) - 16.78f))) * _e645) * _e647) * (1f - _e649))));
    let _e660 = vAcross;
    param_279 = _e660;
    let _e661 = (*v_13);
    param_280 = _e661;
    let _e662 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
    facing_2 = _e662;
    let _e663 = facing_2;
    let _e664 = (*l_9);
    wrapLight_1 = clamp(((dot(_e663, _e664) + 1f) * 0.25f), 0f, 1f);
    let _e669 = hairPigment;
    pigmentLuma = max(dot(_e669, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e672 = hairPigment;
    let _e674 = wrapLight_1;
    let _e678 = hairPigment;
    let _e679 = pigmentLuma;
    let _e682 = (*shadow_2);
    let _e687 = light_10;
    light_10 = (_e687 + (((sqrt(_e672) * _e674) / vec3(3.1415927f)) * pow((_e678 / vec3(_e679)), vec3((1f - _e682)))));
    let _e689 = light_10;
    return (max(_e689, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn snowTrack_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_6: f32;
    var at_13: vec2<f32>;
    var inside_6: vec2<f32>;
    var border: vec2<f32>;
    var center_2: vec2<f32>;
    var f_11: vec2<f32>;
    var wx: vec3<f32>;
    var wz: vec3<f32>;
    var dx_1: vec3<f32>;
    var dz: vec3<f32>;
    var first_3: vec2<i32>;
    var track: vec3<f32>;
    var z_4: i32;
    var x_3: i32;
    var texel_7: vec2<i32>;
    var pair: vec4<f32>;
    var level_4: vec2<f32>;
    var local_52: vec2<f32>;

    let _e462 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e462;
    let _e463 = (*p_14);
    let _e468 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e463.xz / vec2(_e468));
    let _e471 = at_13;
    let _e474 = unnamed_1.snowTracks[0i];
    inside_6 = (_e471 - _e474.xy);
    let _e477 = inside_6;
    let _e478 = side_6;
    let _e479 = inside_6;
    border = min(_e477, (vec2(_e478) - _e479));
    let _e484 = border[0u];
    let _e486 = border[1u];
    if (min(_e484, _e486) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e489 = at_13;
    center_2 = floor(_e489);
    let _e491 = at_13;
    let _e492 = center_2;
    f_11 = (_e491 - _e492);
    let _e495 = f_11[0u];
    let _e499 = f_11[0u];
    let _e503 = f_11[0u];
    let _e506 = f_11[0u];
    let _e508 = f_11[0u];
    let _e512 = f_11[0u];
    let _e515 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e495)) * (1f - _e499)), ((0.5f + _e503) - (_e506 * _e508)), ((0.5f * _e512) * _e515));
    let _e519 = f_11[1u];
    let _e523 = f_11[1u];
    let _e527 = f_11[1u];
    let _e530 = f_11[1u];
    let _e532 = f_11[1u];
    let _e536 = f_11[1u];
    let _e539 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e519)) * (1f - _e523)), ((0.5f + _e527) - (_e530 * _e532)), ((0.5f * _e536) * _e539));
    let _e543 = f_11[0u];
    let _e546 = f_11[0u];
    let _e550 = f_11[0u];
    dx_1 = vec3<f32>((_e543 - 1f), (1f - (2f * _e546)), _e550);
    let _e553 = f_11[1u];
    let _e556 = f_11[1u];
    let _e560 = f_11[1u];
    dz = vec3<f32>((_e553 - 1f), (1f - (2f * _e556)), _e560);
    let _e562 = center_2;
    first_3 = (vec2<i32>(_e562) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e566 = z_4;
        if (_e566 < 3i) {
            x_3 = 0i;
            loop {
                let _e568 = x_3;
                if (_e568 < 3i) {
                    let _e570 = first_3;
                    let _e571 = x_3;
                    let _e572 = z_4;
                    let _e575 = side_6;
                    texel_7 = ((_e570 + vec2<i32>(_e571, _e572)) & vec2((i32(_e575) - 1i)));
                    let _e583 = unnamed_1.snowTracks[1i][1u];
                    let _e586 = texel_7[0u];
                    let _e591 = texel_7[1u];
                    let _e593 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e583) + (_e586 >> u32(1i))), _e591), 0i);
                    pair = _e593;
                    let _e595 = texel_7[0u];
                    if ((_e595 & 1i) == 0i) {
                        let _e598 = pair;
                        local_52 = _e598.xy;
                    } else {
                        let _e600 = pair;
                        local_52 = _e600.zw;
                    }
                    let _e602 = local_52;
                    level_4 = _e602;
                    let _e604 = level_4[1u];
                    let _e606 = (*p_14)[1u];
                    if (abs((_e604 - _e606)) > 0.6f) {
                        continue;
                    }
                    let _e611 = level_4[0u];
                    let _e615 = unnamed_1.snowTracks[1i][0u];
                    let _e618 = x_3;
                    let _e620 = dx_1[_e618];
                    let _e621 = z_4;
                    let _e623 = wz[_e621];
                    let _e625 = x_3;
                    let _e627 = wx[_e625];
                    let _e628 = z_4;
                    let _e630 = dz[_e628];
                    let _e632 = x_3;
                    let _e634 = wx[_e632];
                    let _e635 = z_4;
                    let _e637 = wz[_e635];
                    let _e641 = track;
                    track = (_e641 + (vec3<f32>((_e620 * _e623), (_e627 * _e630), (_e634 * _e637)) * max((_e611 - _e615), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e643 = x_3;
                    x_3 = (_e643 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e645 = z_4;
            z_4 = (_e645 + 1i);
        }
    }
    let _e650 = unnamed_1.snowTracks[0i][2u];
    let _e651 = track;
    let _e654 = (_e651.xy / vec2(_e650));
    track[0u] = _e654.x;
    track[1u] = _e654.y;
    let _e659 = track;
    let _e660 = side_6;
    let _e663 = border[0u];
    let _e665 = border[1u];
    return (_e659 * smoothstep(2f, (0.1f * _e660), min(_e663, _e665)));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_281: vec2<f32>;
    var center_3: vec2<f32>;
    var param_282: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_53: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e456 = layer_5;
        if (_e456 < 2i) {
            let _e458 = (*xz);
            let _e460 = layer_5;
            let _e463 = layer_5;
            p_15 = ((_e458 * 3.1f) + vec2<f32>((f32(_e460) * 17.3f), (f32(_e463) * 7.9f)));
            let _e468 = p_15;
            cell_3 = floor(_e468);
            let _e470 = cell_3;
            let _e471 = layer_5;
            param_281 = (_e470 + vec2((f32(_e471) * 31f)));
            let _e476 = hash21_u0028_vf2_u003b((&param_281));
            seed = _e476;
            let _e477 = cell_3;
            let _e480 = seed;
            let _e481 = cell_3;
            param_282 = (_e481 + vec2(5.7f));
            let _e484 = hash21_u0028_vf2_u003b((&param_282));
            center_3 = ((_e477 + vec2(0.25f)) + (vec2<f32>(_e480, _e484) * 0.5f));
            let _e488 = (*time);
            let _e490 = seed;
            age = fract(((_e488 * 1.1f) + (_e490 * 7.3f)));
            let _e494 = p_15;
            let _e495 = center_3;
            d_25 = (_e494 - _e495);
            let _e497 = d_25;
            r_4 = length(_e497);
            let _e499 = r_4;
            let _e500 = age;
            ring = (_e499 - (_e500 * 0.45f));
            let _e503 = ring;
            let _e506 = ring;
            let _e508 = ring;
            let _e513 = age;
            wave = ((sin((_e503 * 42f)) * exp(((-(_e506) * _e508) * 160f))) * (1f - _e513));
            let _e516 = r_4;
            if (_e516 > 0.0001f) {
                let _e518 = d_25;
                let _e519 = r_4;
                let _e522 = wave;
                local_53 = ((_e518 / vec2(_e519)) * _e522);
            } else {
                local_53 = vec2<f32>(0f, 0f);
            }
            let _e524 = local_53;
            let _e525 = slope_2;
            slope_2 = (_e525 + _e524);
            continue;
        } else {
            break;
        }
        continuing {
            let _e527 = layer_5;
            layer_5 = (_e527 + 1i);
        }
    }
    let _e529 = slope_2;
    return (_e529 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_7: ptr<function, f32>, ao_2: ptr<function, f32>, n_21: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_283: vec3<f32>;
    var cover_3: f32;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: i32;
    var wet: f32;
    var up_1: f32;
    var level_5: f32;
    var snow: f32;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: i32;
    var puddles: f32;
    var local_54: f32;
    var rings: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_290: vec2<f32>;
    var param_291: vec2<f32>;
    var param_292: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_55: vec2<f32>;
    var param_293: vec2<f32>;
    var param_294: f32;
    var track_1: vec3<f32>;
    var local_56: vec3<f32>;
    var param_295: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_296: vec2<f32>;
    var phi_3784_: bool;

    let _e479 = world_1;
    param_283 = _e479;
    let _e480 = shelterCover_u0028_vf3_u003b((&param_283));
    boxes = _e480;
    let _e481 = boxes;
    cover_3 = _e481;
    let _e485 = unnamed_1.weatherData[0i][0u];
    let _e489 = unnamed_1.weatherData[1i][0u];
    let _e494 = unnamed_1.weatherData[0i][1u];
    let _e499 = unnamed_1.weatherData[20i][3u];
    if ((((_e485 + _e489) + _e494) + _e499) > 0f) {
        let _e502 = boxes;
        let _e503 = world_1;
        param_284 = _e503;
        let _e504 = (*geometric);
        param_285 = _e504;
        param_286 = 0i;
        let _e505 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_284), (&param_285), (&param_286));
        cover_3 = max(_e502, _e505);
    }
    let _e510 = unnamed_1.weatherData[0i][0u];
    let _e514 = unnamed_1.weatherData[1i][0u];
    let _e515 = cover_3;
    wet = (mix(_e510, _e514, _e515) * 1f);
    let _e519 = (*geometric)[1u];
    up_1 = clamp(_e519, 0f, 1f);
    let _e521 = up_1;
    level_5 = smoothstep(0.35f, 0.8f, _e521);
    let _e523 = level_5;
    level_5 = (_e523 * 1f);
    snow = 0f;
    let _e525 = level_5;
    let _e526 = (_e525 > 0f);
    phi_3784_ = _e526;
    if _e526 {
        let _e530 = unnamed_1.weatherData[0i][2u];
        let _e534 = unnamed_1.weatherData[1i][1u];
        phi_3784_ = ((_e530 + _e534) > 0f);
    }
    let _e538 = phi_3784_;
    if _e538 {
        let _e542 = unnamed_1.weatherData[0i][2u];
        let _e546 = unnamed_1.weatherData[1i][1u];
        let _e547 = boxes;
        let _e548 = world_1;
        param_287 = _e548;
        let _e549 = (*geometric);
        param_288 = _e549;
        param_289 = 1i;
        let _e550 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_287), (&param_288), (&param_289));
        snow = mix(_e542, _e546, max(_e547, _e550));
    }
    if true {
        let _e556 = unnamed_1.weatherData[0i][1u];
        let _e557 = cover_3;
        local_54 = (_e556 * (1f - _e557));
    } else {
        local_54 = 0f;
    }
    let _e560 = local_54;
    puddles = _e560;
    let _e564 = unnamed_1.weatherData[20i][3u];
    let _e565 = cover_3;
    rings = (_e564 * (1f - _e565));
    let _e568 = wet;
    let _e569 = snow;
    let _e571 = puddles;
    if (max(max(_e568, _e569), _e571) <= 0f) {
        return;
    }
    let _e574 = world_1;
    let _e579 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e574.xz / vec2(max(_e579, 0.001f)));
    let _e583 = xz_1;
    param_290 = _e583;
    let _e584 = noise2_u0028_vf2_u003b((&param_290));
    let _e586 = xz_1;
    param_291 = ((_e586 * 2.7f) + vec2(3.1f));
    let _e590 = noise2_u0028_vf2_u003b((&param_291));
    let _e593 = xz_1;
    param_292 = ((_e593 * 7.3f) + vec2(1.7f));
    let _e597 = noise2_u0028_vf2_u003b((&param_292));
    pattern = (((0.62f * _e584) + (0.26f * _e590)) + (0.12f * _e597));
    let _e600 = wet;
    if (_e600 > 0f) {
        let _e602 = wet;
        let _e603 = up_1;
        let _e607 = pattern;
        w_2 = ((_e602 * (0.45f + (0.55f * _e603))) * (0.85f + (0.3f * _e607)));
        let _e611 = w_2;
        w_2 = clamp(_e611, 0f, 1f);
        let _e613 = w_2;
        let _e615 = (*metallic_4);
        let _e619 = (*base_7);
        (*base_7) = (_e619 * (1f - ((0.5f * _e613) * (1f - _e615))));
        let _e621 = (*roughness_7);
        let _e622 = (*roughness_7);
        let _e624 = w_2;
        (*roughness_7) = mix(_e621, min(_e622, 0.12f), _e624);
    }
    let _e626 = puddles;
    let _e628 = up_1;
    if ((_e626 > 0f) && (_e628 > 0.9f)) {
        let _e631 = puddles;
        let _e634 = puddles;
        let _e637 = pattern;
        let _e640 = up_1;
        water = ((smoothstep(((1f - _e631) - 0.04f), ((1f - _e634) + 0.04f), (1f - _e637)) * smoothstep(0.9f, 0.97f, _e640)) * 1f);
        let _e644 = water;
        let _e646 = (*metallic_4);
        let _e650 = (*base_7);
        (*base_7) = (_e650 * (1f - ((0.35f * _e644) * (1f - _e646))));
        let _e652 = (*metallic_4);
        let _e653 = water;
        (*metallic_4) = mix(_e652, 0f, _e653);
        let _e655 = (*roughness_7);
        let _e656 = water;
        (*roughness_7) = mix(_e655, 0.02f, _e656);
        let _e658 = (*ao_2);
        let _e659 = water;
        (*ao_2) = mix(_e658, 1f, _e659);
        let _e661 = rings;
        if (_e661 > 0f) {
            let _e663 = rings;
            let _e664 = world_1;
            param_293 = _e664.xz;
            let _e668 = unnamed.camera[3u];
            param_294 = _e668;
            let _e669 = ripples_u0028_vf2_u003b_f1_u003b((&param_293), (&param_294));
            local_55 = (_e669 * _e663);
        } else {
            local_55 = vec2<f32>(0f, 0f);
        }
        let _e671 = local_55;
        slope_3 = _e671;
        let _e672 = (*n_21);
        let _e674 = slope_3[0u];
        let _e677 = slope_3[1u];
        let _e681 = water;
        (*n_21) = normalize(mix(_e672, normalize(vec3<f32>(-(_e674), 1f, -(_e677))), vec3(_e681)));
    }
    let _e685 = snow;
    if (_e685 > 0f) {
        let _e690 = unnamed_1.snowTracks[1i][3u];
        if (_e690 > 0.5f) {
            let _e692 = world_1;
            param_295 = _e692;
            let _e693 = snowTrack_u0028_vf3_u003b((&param_295));
            local_56 = _e693;
        } else {
            local_56 = vec3<f32>(0f, 0f, 0f);
        }
        let _e694 = local_56;
        track_1 = _e694;
        let _e695 = snow;
        let _e699 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e695 * _e699);
        let _e702 = track_1[2u];
        let _e705 = snow;
        snow = (_e705 * (1f - smoothstep(0.75f, 1f, _e702)));
        let _e707 = level_5;
        let _e708 = snow;
        let _e711 = snow;
        let _e714 = pattern;
        let _e717 = world_1;
        param_296 = (_e717.xz * 9.1f);
        let _e720 = noise2_u0028_vf2_u003b((&param_296));
        lying = ((_e707 * smoothstep(((1f - _e708) - 0.1f), ((1f - _e711) + 0.1f), ((1f - (0.5f * _e714)) - (0.5f * _e720)))) * 1f);
        let _e726 = lying;
        snowCover = _e726;
        let _e727 = (*base_7);
        let _e729 = track_1[2u];
        let _e733 = lying;
        (*base_7) = mix(_e727, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e729))), vec3(_e733));
        let _e736 = (*metallic_4);
        let _e737 = lying;
        (*metallic_4) = mix(_e736, 0f, _e737);
        let _e739 = (*roughness_7);
        let _e740 = lying;
        (*roughness_7) = mix(_e739, 0.7f, _e740);
        let _e742 = (*ao_2);
        let _e743 = lying;
        let _e746 = track_1[2u];
        let _e748 = level_5;
        (*ao_2) = (mix(_e742, 1f, _e743) * (1f - ((0.45f * _e746) * _e748)));
        let _e752 = (*n_21);
        let _e753 = (*geometric);
        let _e754 = lying;
        let _e757 = level_5;
        let _e758 = thickness_1;
        let _e761 = track_1[0u];
        let _e763 = track_1[1u];
        (*n_21) = normalize((mix(_e752, _e753, vec3(_e754)) + (vec3<f32>(_e761, 0f, _e763) * (_e757 * _e758))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;

    let _e447 = coord_1;
    let _e448 = dpdx(_e447);
    uvX = _e448;
    let _e449 = coord_1;
    let _e450 = dpdy(_e449);
    uvY = _e450;
    let _e452 = uvX[0u];
    let _e454 = uvY[1u];
    let _e457 = uvX[1u];
    let _e459 = uvY[0u];
    det_1 = ((_e452 * _e454) - (_e457 * _e459));
    let _e462 = (*dpdy_4);
    let _e464 = uvX[0u];
    let _e466 = (*dpdx_4);
    let _e468 = uvY[0u];
    let _e471 = det_1;
    param_297 = (((_e462 * _e464) - (_e466 * _e468)) * select(1f, -1f, (_e471 < 0f)));
    param_298 = vec3<f32>(0f, 1f, 0f);
    let _e475 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_297), (&param_298));
    return _e475;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_22: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_57: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;

    let _e455 = world_1;
    let _e456 = dpdx(_e455);
    dx_2 = _e456;
    let _e457 = world_1;
    let _e458 = dpdy(_e457);
    dy_1 = _e458;
    let _e459 = coord_1;
    let _e460 = dpdx(_e459);
    uvX_1 = _e460;
    let _e461 = coord_1;
    let _e462 = dpdy(_e461);
    uvY_1 = _e462;
    let _e464 = uvX_1[0u];
    let _e466 = uvY_1[1u];
    let _e469 = uvX_1[1u];
    let _e471 = uvY_1[0u];
    det_2 = ((_e464 * _e466) - (_e469 * _e471));
    let _e474 = det_2;
    let _e475 = det_2;
    let _e477 = uvX_1;
    let _e478 = uvX_1;
    let _e481 = uvY_1;
    let _e482 = uvY_1;
    if ((_e474 * _e475) <= ((0.0000000001f * dot(_e477, _e478)) * dot(_e481, _e482))) {
        let _e486 = (*n_22);
        return _e486;
    }
    let _e487 = dx_2;
    let _e489 = uvY_1[1u];
    let _e491 = dy_1;
    let _e493 = uvX_1[1u];
    let _e496 = det_2;
    du = (((_e487 * _e489) - (_e491 * _e493)) * sign(_e496));
    let _e499 = dy_1;
    let _e501 = uvX_1[0u];
    let _e503 = dx_2;
    let _e505 = uvY_1[0u];
    let _e508 = det_2;
    dv = (((_e499 * _e501) - (_e503 * _e505)) * sign(_e508));
    let _e511 = du;
    let _e512 = (*n_22);
    let _e513 = (*n_22);
    let _e514 = du;
    tangent = (_e511 - (_e512 * dot(_e513, _e514)));
    let _e518 = tangent;
    let _e519 = tangent;
    let _e521 = du;
    let _e522 = du;
    if (dot(_e518, _e519) <= (0.0000000001f * dot(_e521, _e522))) {
        let _e526 = (*n_22);
        return _e526;
    }
    let _e527 = tangent;
    tangent = normalize(_e527);
    let _e529 = (*n_22);
    let _e530 = tangent;
    bitangent = cross(_e529, _e530);
    let _e532 = bitangent;
    let _e533 = dv;
    handedness = dot(_e532, _e533);
    let _e535 = handedness;
    let _e536 = handedness;
    let _e538 = dv;
    let _e539 = dv;
    if ((_e535 * _e536) <= (0.0000000001f * dot(_e538, _e539))) {
        let _e543 = (*n_22);
        return _e543;
    }
    let _e544 = (*sampleRGB);
    local_57 = ((_e544 * 2f) - vec3(1f));
    let _e550 = unnamed.emissionNormal[3u];
    let _e551 = local_57;
    let _e553 = (_e551.xy * _e550);
    local_57[0u] = _e553.x;
    local_57[1u] = _e553.y;
    let _e558 = tangent;
    let _e560 = local_57[0u];
    let _e562 = bitangent;
    let _e563 = handedness;
    let _e567 = local_57[1u];
    let _e570 = (*n_22);
    let _e572 = local_57[2u];
    param_299 = (((_e558 * _e560) + ((_e562 * sign(_e563)) * _e567)) + (_e570 * _e572));
    let _e575 = (*n_22);
    param_300 = _e575;
    let _e576 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
    return _e576;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_23: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var pixelX: vec3<f32>;
    var pixelY: vec3<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var filterGloss: bool;
    var minAlphaSquared: f32;
    var dx_3: vec3<f32>;
    var dy_2: vec3<f32>;
    var minCoatSquared: f32;
    var filterCoat: bool;
    var coatShape: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var dx_4: vec3<f32>;
    var dy_3: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_58: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_8: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var coatShare_1: f32;
    var coatLobe: f32;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: f32;
    var param_318: f32;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var alpha: f32;
    var a2_4: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var isCoated: bool;
    var coatA2_: f32;
    var toSun: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var slant_2: f32;
    var lean: f32;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_14: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var l_10: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var local_59: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var local_60: f32;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec2<f32>;
    var param_339: f32;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: vec3<f32>;
    var param_348: f32;
    var param_349: f32;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: vec3<f32>;
    var param_355: f32;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: f32;
    var param_359: f32;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: f32;
    var param_369: f32;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_61: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_373: i32;
    var entry: vec2<f32>;
    var local_62: vec2<f32>;
    var k_6: i32;
    var item: i32;
    var i_10: i32;
    var param_374: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_375: i32;
    var intensity_1: vec4<f32>;
    var param_376: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_3: bool;
    var isArea: bool;
    var isPatterned: bool;
    var moreAt: i32;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var param_377: i32;
    var param_378: i32;
    var param_379: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_380: i32;
    var settings_1: vec4<f32>;
    var param_381: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var param_382: i32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var seen_1: f32;
    var param_387: f32;
    var param_388: bool;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: f32;
    var local_63: f32;
    var param_393: i32;
    var param_394: i32;
    var param_395: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var coatReflected: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: vec3<f32>;
    var solidAngle_1: f32;
    var param_399: vec3<f32>;
    var param_400: f32;
    var param_401: f32;
    var param_402: f32;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: vec3<f32>;
    var param_407: vec3<f32>;
    var param_408: vec3<f32>;
    var param_409: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_410: f32;
    var param_411: f32;
    var param_412: vec3<f32>;
    var param_413: f32;
    var param_414: f32;
    var param_415: f32;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: vec3<f32>;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var param_422: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_423: vec3<f32>;
    var param_424: f32;
    var param_425: f32;
    var param_426: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var param_429: f32;
    var param_430: vec3<f32>;
    var param_431: f32;
    var param_432: f32;
    var param_433: vec3<f32>;
    var param_434: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: vec3<f32>;
    var param_437: vec3<f32>;
    var param_438: f32;
    var param_439: vec3<f32>;
    var param_440: vec3<f32>;
    var param_441: f32;
    var param_442: f32;
    var param_443: f32;
    var param_444: vec3<f32>;
    var param_445: vec3<f32>;
    var param_446: vec3<f32>;
    var param_447: f32;
    var param_448: f32;
    var param_449: vec3<f32>;
    var param_450: vec3<f32>;
    var param_451: vec3<f32>;
    var param_452: f32;
    var param_453: vec3<f32>;
    var param_454: vec3<f32>;
    var param_455: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_64: f32;
    var reflection_2: vec3<f32>;
    var param_456: vec3<f32>;
    var param_457: f32;
    var param_458: f32;
    var param_459: f32;
    var param_460: vec3<f32>;
    var param_461: vec3<f32>;
    var param_462: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_463: vec3<f32>;
    var param_464: f32;
    var param_465: f32;
    var param_466: f32;
    var param_467: vec3<f32>;
    var param_468: vec3<f32>;
    var param_469: vec3<f32>;
    var coatFresnel: f32;
    var spread_2: vec3<f32>;
    var coatMirror: vec3<f32>;
    var param_470: vec3<f32>;
    var param_471: f32;
    var param_472: f32;
    var param_473: f32;
    var param_474: vec3<f32>;
    var param_475: vec3<f32>;
    var param_476: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_477: vec3<f32>;
    var param_478: f32;
    var param_479: f32;
    var param_480: vec3<f32>;
    var view_1: i32;
    var param_481: i32;
    var param_482: vec3<f32>;
    var param_483: vec3<f32>;
    var param_484: f32;
    var param_485: vec3<f32>;
    var param_486: vec3<f32>;
    var param_487: vec3<f32>;
    var param_488: f32;
    var radiance: vec3<f32>;
    var param_489: vec3<f32>;
    var param_490: vec3<f32>;
    var phi_9911_: bool;
    var phi_9981_: bool;
    var phi_10169_: bool;
    var phi_10177_: bool;
    var phi_10194_: bool;
    var phi_10195_: bool;
    var phi_10201_: bool;
    var phi_10216_: bool;
    var phi_10621_: bool;
    var phi_10623_: bool;
    var phi_10782_: bool;

    let _e744 = unnamed.baseFactor;
    let _e745 = albedo_1;
    base_8 = (_e744 * _e745);
    let _e748 = unnamed.emissionNormal;
    emission = _e748.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e750 = surfaceNormal_1;
    param_301 = _e750;
    param_302 = vec3<f32>(0f, 1f, 0f);
    let _e751 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_301), (&param_302));
    n_23 = _e751;
    let _e752 = world_1;
    let _e753 = dpdx(_e752);
    dpdx_5 = _e753;
    let _e754 = world_1;
    let _e755 = dpdy(_e754);
    dpdy_5 = _e755;
    let _e757 = gl_FragCoord_1[2u];
    let _e758 = dpdx(_e757);
    let _e760 = gl_FragCoord_1[2u];
    let _e761 = dpdy(_e760);
    depthSlope_2 = vec2<f32>(_e758, _e761);
    let _e763 = dpdx_5;
    pixelX = _e763;
    let _e764 = dpdy_5;
    pixelY = _e764;
    let _e766 = metalRoughOcclusion[3u];
    if (_e766 > 0.5f) {
        let _e768 = mapRegion;
        tile_3 = (_e768.zw * 0.5f);
        let _e771 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e771)));
        let _e776 = mapRegion;
        let _e778 = coord_1;
        let _e779 = tile_3;
        let _e781 = edge_5;
        let _e782 = edge_5;
        let _e783 = tile_3;
        let _e784 = edge_5;
        uv_10 = (_e776.xy + clamp((_e778 * _e779), _e781, max(_e782, (_e783 - _e784))));
        let _e789 = uv_10;
        let _e790 = textureSample(atlasTexture, atlasSampler, _e789);
        colorMap = _e790;
        let _e791 = colorMap;
        param_303 = _e791.xyz;
        let _e793 = srgbToLinear_u0028_vf3_u003b((&param_303));
        let _e795 = colorMap[3u];
        let _e800 = base_8;
        base_8 = (_e800 * vec4<f32>(_e793.x, _e793.y, _e793.z, _e795));
        let _e802 = uv_10;
        let _e804 = tile_3[0u];
        let _e807 = textureSample(atlasTexture, atlasSampler, (_e802 + vec2<f32>(_e804, 0f)));
        let _e808 = n_23;
        param_304 = _e808;
        param_305 = _e807.xyz;
        let _e810 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_304), (&param_305));
        n_23 = _e810;
        let _e811 = uv_10;
        let _e813 = tile_3[1u];
        let _e816 = textureSample(atlasTexture, atlasSampler, (_e811 + vec2<f32>(0f, _e813)));
        orm = _e816.xyz;
        let _e818 = uv_10;
        let _e819 = tile_3;
        let _e821 = textureSample(atlasTexture, atlasSampler, (_e818 + _e819));
        param_306 = _e821.xyz;
        let _e823 = srgbToLinear_u0028_vf3_u003b((&param_306));
        let _e824 = emission;
        emission = (_e824 * _e823);
    }
    let _e829 = unnamed_1.skyLight[0i][3u];
    filterGloss = (_e829 > 0.5f);
    if NO_SPECULAR_ANTIALIASING {
        filterGloss = false;
    }
    minAlphaSquared = 0f;
    let _e831 = filterGloss;
    if _e831 {
        let _e832 = n_23;
        let _e833 = dpdx(_e832);
        dx_3 = _e833;
        let _e834 = n_23;
        let _e835 = dpdy(_e834);
        dy_2 = _e835;
        let _e836 = dx_3;
        let _e837 = dx_3;
        let _e839 = dy_2;
        let _e840 = dy_2;
        minAlphaSquared = min(0.04f, (0.125f * (dot(_e836, _e837) + dot(_e839, _e840))));
    }
    minCoatSquared = 0f;
    let _e845 = filterGloss;
    filterCoat = _e845;
    if NO_CLEAR_COAT {
        filterCoat = false;
    }
    let _e846 = filterCoat;
    if _e846 {
        let _e847 = surfaceNormal_1;
        param_307 = _e847;
        let _e848 = n_23;
        param_308 = _e848;
        let _e849 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
        coatShape = _e849;
        let _e850 = coatShape;
        let _e851 = dpdx(_e850);
        dx_4 = _e851;
        let _e852 = coatShape;
        let _e853 = dpdy(_e852);
        dy_3 = _e853;
        let _e854 = dx_4;
        let _e855 = dx_4;
        let _e857 = dy_3;
        let _e858 = dy_3;
        minCoatSquared = min(0.04f, (0.125f * (dot(_e854, _e855) + dot(_e857, _e858))));
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e865 = unnamed.drawFiber[3u];
    isStrand = (_e865 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e867 = isStrand;
    if _e867 {
        let _e870 = unnamed.drawFiber[3u];
        if (_e870 > 1.5f) {
            let _e872 = surfaceNormal_1;
            param_309 = _e872;
            param_310 = vec3<f32>(0f, 1f, 0f);
            let _e873 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_309), (&param_310));
            local_58 = _e873;
        } else {
            let _e874 = dpdx_5;
            param_311 = _e874;
            let _e875 = dpdy_5;
            param_312 = _e875;
            let _e876 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_311), (&param_312));
            local_58 = _e876;
        }
        let _e877 = local_58;
        strand = _e877;
    }
    let _e879 = unnamed.drawScatter;
    scatter_2 = _e879.xyz;
    let _e882 = metalRoughOcclusion[0u];
    let _e884 = orm[2u];
    metallic_5 = clamp((_e882 * _e884), 0f, 1f);
    let _e888 = metalRoughOcclusion[1u];
    let _e890 = orm[1u];
    roughness_8 = clamp((_e888 * _e890), 0.045f, 1f);
    let _e894 = orm[0u];
    let _e896 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e894, _e896);
    let _e899 = unnamed.drawThin;
    thin = _e899.xyz;
    let _e903 = unnamed.drawFiber[0u];
    coatShare_1 = _e903;
    let _e906 = unnamed.drawFiber[1u];
    coatLobe = clamp(_e906, 0.045f, 1f);
    let _e911 = unnamed_1.weatherData[1i][3u];
    let _e912 = (_e911 > 0f);
    phi_9911_ = _e912;
    if !(_e912) {
        let _e916 = unnamed_1.weatherData[0i];
        let _e919 = unnamed_1.weatherData[0i];
        let _e924 = unnamed_1.weatherData[1i][0u];
        let _e929 = unnamed_1.weatherData[1i][1u];
        phi_9911_ = (((dot(_e916, _e919) + _e924) + _e929) > 0f);
    }
    let _e933 = phi_9911_;
    weather = _e933;
    if NO_WEATHER {
        weather = false;
    }
    let _e934 = weather;
    if _e934 {
        let _e935 = base_8;
        b_6 = _e935.xyz;
        let _e937 = surfaceNormal_1;
        param_313 = _e937;
        param_314 = vec3<f32>(0f, 1f, 0f);
        let _e938 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_313), (&param_314));
        let _e939 = b_6;
        param_315 = _e939;
        let _e940 = metallic_5;
        param_316 = _e940;
        let _e941 = roughness_8;
        param_317 = _e941;
        let _e942 = ao_3;
        param_318 = _e942;
        let _e943 = n_23;
        param_319 = _e943;
        param_320 = _e938;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320));
        let _e944 = param_315;
        b_6 = _e944;
        let _e945 = param_316;
        metallic_5 = _e945;
        let _e946 = param_317;
        roughness_8 = _e946;
        let _e947 = param_318;
        ao_3 = _e947;
        let _e948 = param_319;
        n_23 = _e948;
        let _e949 = b_6;
        base_8[0u] = _e949.x;
        base_8[1u] = _e949.y;
        base_8[2u] = _e949.z;
    }
    let _e956 = roughness_8;
    let _e957 = roughness_8;
    alpha = (_e956 * _e957);
    let _e959 = alpha;
    let _e960 = alpha;
    a2_4 = (_e959 * _e960);
    let _e962 = filterGloss;
    if _e962 {
        let _e963 = a2_4;
        let _e964 = minAlphaSquared;
        a2_4 = max(_e963, _e964);
    }
    let _e966 = base_8;
    shadedBase = _e966.xyz;
    let _e968 = metallic_5;
    let _e970 = snowCover;
    let _e973 = scatter_2;
    scatter_2 = (_e973 * ((1f - _e968) * (1f - _e970)));
    let _e977 = unnamed.drawScatter[3u];
    let _e978 = (_e977 > 0f);
    phi_9981_ = _e978;
    if _e978 {
        let _e979 = scatter_2;
        phi_9981_ = any((_e979 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e983 = phi_9981_;
    isSoft = _e983;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e984 = surfaceNormal_1;
    param_321 = _e984;
    let _e985 = n_23;
    param_322 = _e985;
    let _e986 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_321), (&param_322));
    smoothNormal_1 = _e986;
    let _e989 = unnamed.drawFiber[3u];
    let _e991 = coatShare_1;
    let _e994 = snowCover;
    isCoated = (((_e989 < -0.5f) && (_e991 > 0f)) && (_e994 < 1f));
    if NO_CLEAR_COAT {
        isCoated = false;
    }
    coatA2_ = 1f;
    let _e997 = isCoated;
    if _e997 {
        let _e998 = snowCover;
        let _e1000 = coatShare_1;
        coatShare_1 = (_e1000 * (1f - _e998));
        let _e1002 = coatLobe;
        let _e1003 = coatLobe;
        let _e1005 = coatLobe;
        let _e1007 = coatLobe;
        coatA2_ = (((_e1002 * _e1003) * _e1005) * _e1007);
        let _e1009 = filterGloss;
        if _e1009 {
            let _e1010 = coatA2_;
            let _e1011 = minCoatSquared;
            coatA2_ = max(_e1010, _e1011);
        }
    }
    let _e1013 = snowCover;
    if (_e1013 > 0.5f) {
        isStrand = false;
    }
    let _e1015 = isSoft;
    if _e1015 {
        let _e1018 = unnamed.drawScatter[3u];
        lightDepth = _e1018;
        let _e1019 = smoothNormal_1;
        let _e1022 = unnamed.drawScatter[3u];
        shadowOffset = (_e1019 * _e1022);
        let _e1025 = unnamed.sun;
        param_323 = _e1025.xyz;
        param_324 = vec3<f32>(0f, 0f, 0f);
        let _e1027 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_323), (&param_324));
        toSun = _e1027;
        let _e1028 = smoothNormal_1;
        let _e1029 = toSun;
        slant_2 = dot(_e1028, _e1029);
        let _e1031 = slant_2;
        let _e1032 = slant_2;
        let _e1033 = slant_2;
        lean = (_e1031 / ((_e1032 * _e1033) + 0.03f));
        let _e1037 = toSun;
        let _e1038 = dpdx_5;
        let _e1039 = toSun;
        let _e1042 = dpdx_5;
        dpdx_5 = (_e1042 - (_e1037 * dot(_e1038, _e1039)));
        let _e1044 = toSun;
        let _e1045 = dpdy_5;
        let _e1046 = toSun;
        let _e1049 = dpdy_5;
        dpdy_5 = (_e1049 - (_e1044 * dot(_e1045, _e1046)));
        let _e1051 = toSun;
        let _e1052 = dpdx_5;
        let _e1053 = smoothNormal_1;
        let _e1056 = lean;
        let _e1058 = dpdx_5;
        dpdx_5 = (_e1058 - ((_e1051 * dot(_e1052, _e1053)) * _e1056));
        let _e1060 = toSun;
        let _e1061 = dpdy_5;
        let _e1062 = smoothNormal_1;
        let _e1065 = lean;
        let _e1067 = dpdy_5;
        dpdy_5 = (_e1067 - ((_e1060 * dot(_e1061, _e1062)) * _e1065));
    }
    let _e1069 = isStrand;
    if _e1069 {
        isSoft = false;
        let _e1072 = unnamed.drawFiber[2u];
        lightDepth = _e1072;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e1073 = metallic_5;
    let _e1075 = snowCover;
    let _e1078 = thin;
    thin = (_e1078 * ((1f - _e1073) * (1f - _e1075)));
    let _e1080 = thin;
    translucent = any((_e1080 > vec3<f32>(0f, 0f, 0f)));
    let _e1083 = shadedBase;
    let _e1084 = thin;
    let _e1089 = shadedBase;
    shadedBase = (_e1089 / max(vec3<f32>(1f, 1f, 1f), (_e1083 * (vec3(1f) + _e1084))));
    let _e1091 = shadedBase;
    let _e1092 = thin;
    farBase = (_e1091 * _e1092);
    let _e1095 = unnamed.camera;
    let _e1097 = world_1;
    param_325 = (_e1095.xyz - _e1097);
    let _e1099 = n_23;
    param_326 = _e1099;
    let _e1100 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_325), (&param_326));
    v_14 = _e1100;
    let _e1102 = unnamed.sun;
    param_327 = _e1102.xyz;
    param_328 = vec3<f32>(0f, 0f, 0f);
    let _e1104 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_327), (&param_328));
    l_10 = _e1104;
    let _e1105 = isStrand;
    if _e1105 {
        let _e1108 = unnamed.drawFiber[3u];
        if (_e1108 > 1.5f) {
            let _e1110 = strand;
            let _e1111 = v_14;
            param_329 = (_e1110 + (_e1111 * 0.5f));
            let _e1114 = strand;
            param_330 = _e1114;
            let _e1115 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_329), (&param_330));
            local_59 = _e1115;
        } else {
            let _e1116 = v_14;
            let _e1117 = strand;
            let _e1118 = v_14;
            let _e1119 = strand;
            param_331 = (_e1116 - (_e1117 * dot(_e1118, _e1119)));
            let _e1123 = n_23;
            param_332 = _e1123;
            let _e1124 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_331), (&param_332));
            local_59 = _e1124;
        }
        let _e1125 = local_59;
        n_23 = _e1125;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_10169_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e1129 = unnamed_1.cascadeView[3u];
        phi_10169_ = (_e1129 < 0.5f);
    }
    let _e1132 = phi_10169_;
    phi_10177_ = _e1132;
    if !(_e1132) {
        let _e1134 = n_23;
        let _e1135 = l_10;
        phi_10177_ = (dot(_e1134, _e1135) > 0f);
    }
    let _e1139 = phi_10177_;
    let _e1140 = translucent;
    let _e1142 = isSoft;
    let _e1144 = isStrand;
    let _e1145 = (((_e1139 || _e1140) || _e1142) || _e1144);
    phi_10195_ = _e1145;
    if !(_e1145) {
        let _e1147 = isCoated;
        phi_10194_ = _e1147;
        if _e1147 {
            let _e1148 = smoothNormal_1;
            let _e1149 = l_10;
            phi_10194_ = (dot(_e1148, _e1149) > 0f);
        }
        let _e1153 = phi_10194_;
        phi_10195_ = _e1153;
    }
    let _e1155 = phi_10195_;
    phi_10201_ = _e1155;
    if !(_e1155) {
        let _e1157 = debugView_u0028_();
        phi_10201_ = (_e1157 == 9i);
    }
    let _e1160 = phi_10201_;
    if _e1160 {
        let _e1161 = surfaceNormal_1;
        param_333 = _e1161;
        let _e1162 = n_23;
        param_334 = _e1162;
        let _e1163 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_333), (&param_334));
        let _e1164 = translucent;
        phi_10216_ = _e1164;
        if _e1164 {
            let _e1165 = n_23;
            let _e1166 = l_10;
            phi_10216_ = (dot(_e1165, _e1166) < 0f);
        }
        let _e1170 = phi_10216_;
        if _e1170 {
            let _e1173 = unnamed.drawThin[3u];
            local_60 = _e1173;
        } else {
            local_60 = 0f;
        }
        param_335 = _e1163;
        let _e1174 = dpdx_5;
        param_336 = _e1174;
        let _e1175 = dpdy_5;
        param_337 = _e1175;
        let _e1176 = depthSlope_2;
        param_338 = _e1176;
        let _e1177 = local_60;
        param_339 = _e1177;
        let _e1178 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
        shadow_3 = _e1178;
        let _e1179 = shadow_3;
        if (_e1179 > 0f) {
            let _e1181 = isStrand;
            if _e1181 {
                let _e1182 = shadedBase;
                param_340 = _e1182;
                let _e1183 = roughness_8;
                param_341 = _e1183;
                param_342 = 1f;
                let _e1184 = strand;
                param_343 = _e1184;
                let _e1185 = v_14;
                param_344 = _e1185;
                let _e1186 = l_10;
                param_345 = _e1186;
                let _e1187 = shadow_3;
                param_346 = _e1187;
                let _e1188 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
                direct_1 = _e1188;
            } else {
                let _e1189 = isSoft;
                if _e1189 {
                    let _e1190 = shadedBase;
                    param_347 = _e1190;
                    let _e1191 = a2_4;
                    param_348 = _e1191;
                    param_349 = 1f;
                    let _e1192 = scatter_2;
                    param_350 = _e1192;
                    let _e1193 = n_23;
                    param_351 = _e1193;
                    let _e1194 = smoothNormal_1;
                    param_352 = _e1194;
                    let _e1195 = v_14;
                    param_353 = _e1195;
                    let _e1196 = l_10;
                    param_354 = _e1196;
                    let _e1197 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353), (&param_354));
                    let _e1198 = shadow_3;
                    param_355 = _e1198;
                    let _e1199 = scatter_2;
                    param_356 = _e1199;
                    let _e1200 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_355), (&param_356));
                    let _e1201 = shadow_3;
                    direct_1 = (_e1197 * (_e1200 / vec3(_e1201)));
                } else {
                    let _e1205 = shadedBase;
                    param_357 = _e1205;
                    let _e1206 = metallic_5;
                    param_358 = _e1206;
                    let _e1207 = a2_4;
                    param_359 = _e1207;
                    param_360 = 1f;
                    let _e1208 = n_23;
                    param_361 = _e1208;
                    let _e1209 = v_14;
                    param_362 = _e1209;
                    let _e1210 = l_10;
                    param_363 = _e1210;
                    let _e1211 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363));
                    direct_1 = _e1211;
                }
            }
            let _e1212 = translucent;
            if _e1212 {
                let _e1213 = farBase;
                let _e1214 = n_23;
                let _e1215 = l_10;
                let _e1221 = direct_1;
                direct_1 = (_e1221 + (_e1213 * (0.96f * max(-(dot(_e1214, _e1215)), 0f))));
            }
            let _e1223 = isCoated;
            if _e1223 {
                let _e1224 = direct_1;
                let _e1225 = coatShare_1;
                param_364 = _e1225;
                let _e1226 = smoothNormal_1;
                param_365 = _e1226;
                let _e1227 = v_14;
                param_366 = _e1227;
                let _e1228 = l_10;
                param_367 = _e1228;
                let _e1229 = throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_364), (&param_365), (&param_366), (&param_367));
                let _e1231 = coatShare_1;
                let _e1232 = coatA2_;
                param_368 = _e1232;
                param_369 = 1f;
                let _e1233 = smoothNormal_1;
                param_370 = _e1233;
                let _e1234 = v_14;
                param_371 = _e1234;
                let _e1235 = l_10;
                param_372 = _e1235;
                let _e1236 = coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_368), (&param_369), (&param_370), (&param_371), (&param_372));
                direct_1 = ((_e1224 * _e1229) + (_e1236 * _e1231));
            }
            let _e1241 = unnamed_1.skyLight[0i];
            let _e1243 = shadow_3;
            let _e1245 = direct_1;
            direct_1 = (_e1245 * (_e1241.xyz * _e1243));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1250 = unnamed_1.localLights[0i][0u];
    clustered = (_e1250 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1252 = clustered;
    if _e1252 {
        let _e1255 = unnamed_1.localLights[1i];
        grid_3 = _e1255;
        let _e1258 = unnamed_1.localLights[2i];
        slices = _e1258;
        let _e1259 = screenPosition;
        let _e1262 = screenPosition[2u];
        ndc_7 = (_e1259.xy / vec2(_e1262));
        let _e1265 = ndc_7;
        let _e1269 = grid_3;
        let _e1273 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1265 * 0.5f) + vec2(0.5f)) * _e1269.xy)), vec2<f32>(0f, 0f), (_e1273.xy - vec2(1f))));
        let _e1279 = world_1;
        let _e1281 = unnamed.camera;
        range_3 = length((_e1279 - _e1281.xyz));
        let _e1285 = range_3;
        let _e1287 = slices[0u];
        if (_e1285 <= _e1287) {
            local_61 = 0i;
        } else {
            let _e1289 = range_3;
            let _e1291 = slices[0u];
            let _e1295 = slices[1u];
            local_61 = i32(floor((log((_e1289 / _e1291)) * _e1295)));
        }
        let _e1299 = local_61;
        slice = _e1299;
        let _e1300 = slice;
        let _e1302 = grid_3[2u];
        if (_e1300 < i32(_e1302)) {
            let _e1305 = slice;
            let _e1307 = grid_3[1u];
            let _e1311 = tile_4[1u];
            let _e1314 = grid_3[0u];
            let _e1318 = tile_4[0u];
            cluster = ((((_e1305 * i32(_e1307)) + _e1311) * i32(_e1314)) + _e1318);
            let _e1321 = grid_3[3u];
            let _e1323 = cluster;
            param_373 = (i32(_e1321) + (_e1323 / 2i));
            let _e1326 = lightTexel_u0028_i1_u003b((&param_373));
            ranges = _e1326;
            let _e1327 = cluster;
            if ((_e1327 & 1i) == 0i) {
                let _e1330 = ranges;
                local_62 = _e1330.xy;
            } else {
                let _e1332 = ranges;
                local_62 = _e1332.zw;
            }
            let _e1334 = local_62;
            entry = _e1334;
            let _e1336 = entry[0u];
            first_4 = i32(_e1336);
            let _e1339 = entry[1u];
            count_6 = i32(_e1339);
        }
    }
    k_6 = 0i;
    loop {
        let _e1341 = k_6;
        let _e1342 = count_6;
        if (_e1341 < _e1342) {
            let _e1344 = first_4;
            let _e1345 = k_6;
            item = (_e1344 + _e1345);
            let _e1350 = unnamed_1.localLights[2i][2u];
            let _e1352 = item;
            param_374 = (i32(_e1350) + (_e1352 / 4i));
            let _e1355 = lightTexel_u0028_i1_u003b((&param_374));
            let _e1356 = item;
            let _e1357 = (_e1356 & 3i);
            i_10 = i32(select(select(select(_e1355[0i], _e1355[1i], (1i == _e1357)), _e1355[2i], (2i == _e1357)), _e1355[3i], (3i == _e1357)));
            let _e1373 = i_10;
            offset_14 = (4i * _e1373);
            let _e1375 = offset_14;
            param_375 = _e1375;
            let _e1376 = lightTexel_u0028_i1_u003b((&param_375));
            source = _e1376;
            let _e1377 = offset_14;
            param_376 = (_e1377 + 1i);
            let _e1379 = lightTexel_u0028_i1_u003b((&param_376));
            intensity_1 = _e1379;
            let _e1380 = intensity_1;
            if !(any((_e1380.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1385 = source;
            let _e1387 = world_1;
            delta_1 = (_e1385.xyz - _e1387);
            let _e1389 = delta_1;
            let _e1390 = delta_1;
            d2_ = dot(_e1389, _e1390);
            let _e1393 = source[3u];
            let _e1395 = source[3u];
            r2_ = (_e1393 * _e1395);
            let _e1397 = d2_;
            let _e1399 = d2_;
            let _e1400 = r2_;
            if ((_e1397 <= 0.00000000000000000001f) || (_e1399 >= _e1400)) {
                continue;
            }
            let _e1403 = delta_1;
            let _e1404 = d2_;
            toward = (_e1403 * inverseSqrt(_e1404));
            let _e1408 = intensity_1[3u];
            spot_3 = (_e1408 > 0.5f);
            isArea = false;
            isPatterned = false;
            moreAt = 0i;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1411 = intensity_1[3u];
            if (abs((_e1411 - 0.5f)) > 1f) {
                let _e1418 = unnamed_1.localLights[1i][3u];
                let _e1420 = i_10;
                let _e1424 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1418) + (3i * (_e1420 - i32(_e1424))));
                let _e1429 = moreAt;
                param_377 = _e1429;
                let _e1430 = lightTexel_u0028_i1_u003b((&param_377));
                lampMore = _e1430;
                let _e1432 = lampMore[0u];
                let _e1436 = unnamed.drawLayers[0u];
                if ((i32(_e1432) & i32(_e1436)) == 0i) {
                    continue;
                }
                let _e1441 = lampMore[2u];
                isArea = (_e1441 > 0f);
                let _e1444 = lampMore[2u];
                isPatterned = (_e1444 < 0f);
                let _e1446 = isArea;
                if _e1446 {
                    spot_3 = false;
                    let _e1447 = moreAt;
                    param_378 = (_e1447 + 1i);
                    let _e1449 = lightTexel_u0028_i1_u003b((&param_378));
                    areaSide_2 = _e1449;
                    let _e1450 = moreAt;
                    param_379 = (_e1450 + 2i);
                    let _e1452 = lightTexel_u0028_i1_u003b((&param_379));
                    areaRise_2 = _e1452;
                }
            }
            let _e1453 = translucent;
            let _e1454 = isSoft;
            let _e1456 = isStrand;
            litThrough = ((_e1453 || _e1454) || _e1456);
            let _e1458 = n_23;
            let _e1459 = toward;
            let _e1462 = litThrough;
            let _e1465 = isArea;
            let _e1467 = (((dot(_e1458, _e1459) <= 0f) && !(_e1462)) && !(_e1465));
            phi_10623_ = _e1467;
            if _e1467 {
                let _e1468 = isCoated;
                phi_10621_ = _e1468;
                if _e1468 {
                    let _e1469 = smoothNormal_1;
                    let _e1470 = toward;
                    phi_10621_ = (dot(_e1469, _e1470) > 0f);
                }
                let _e1474 = phi_10621_;
                phi_10623_ = !(_e1474);
            }
            let _e1477 = phi_10623_;
            if _e1477 {
                continue;
            }
            let _e1478 = d2_;
            let _e1479 = r2_;
            ratio = (_e1478 / _e1479);
            let _e1481 = ratio;
            let _e1482 = ratio;
            cutoff = max(0f, (1f - (_e1481 * _e1482)));
            let _e1486 = cutoff;
            let _e1487 = cutoff;
            let _e1489 = d2_;
            attenuation = ((_e1486 * _e1487) / max(_e1489, 0.0001f));
            let _e1493 = lampMore[1u];
            if (_e1493 != 0f) {
                let _e1495 = d2_;
                let _e1498 = lampMore[1u];
                let _e1500 = attenuation;
                attenuation = (_e1500 * pow(max(_e1495, 0.0001f), _e1498));
            }
            let _e1502 = offset_14;
            param_380 = (_e1502 + 2i);
            let _e1504 = lightTexel_u0028_i1_u003b((&param_380));
            cone = _e1504;
            let _e1505 = offset_14;
            param_381 = (_e1505 + 3i);
            let _e1507 = lightTexel_u0028_i1_u003b((&param_381));
            settings_1 = _e1507;
            shadowSpread_1 = 1f;
            let _e1508 = spot_3;
            if _e1508 {
                let _e1509 = cone;
                let _e1511 = toward;
                angle_1 = dot(_e1509.xyz, -(_e1511));
                let _e1514 = angle_1;
                let _e1516 = cone[3u];
                if (_e1514 <= _e1516) {
                    continue;
                }
                let _e1519 = settings_1[0u];
                let _e1521 = cone[3u];
                if (_e1519 > _e1521) {
                    let _e1524 = cone[3u];
                    let _e1526 = settings_1[0u];
                    let _e1527 = angle_1;
                    let _e1529 = attenuation;
                    attenuation = (_e1529 * smoothstep(_e1524, _e1526, _e1527));
                }
                let _e1532 = cone[3u];
                let _e1534 = cone[3u];
                let _e1540 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1532 * _e1534)))) / max(0.001f, _e1540));
                let _e1543 = shadowSpread_1;
                if (_e1543 > 1f) {
                    let _e1545 = shadowSpread_1;
                    let _e1546 = angle_1;
                    shadowSpread_1 = max(1f, (_e1545 * _e1546));
                }
            }
            if NO_LAMP_PATTERNS {
                isPatterned = false;
            }
            let _e1549 = isPatterned;
            if _e1549 {
                let _e1550 = delta_1;
                let _e1552 = moreAt;
                param_382 = _e1552;
                let _e1553 = cone;
                param_383 = _e1553.xyz;
                param_384 = -(_e1550);
                let _e1555 = pixelX;
                param_385 = _e1555;
                let _e1556 = pixelY;
                param_386 = _e1556;
                let _e1557 = lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_382), (&param_383), (&param_384), (&param_385), (&param_386));
                let _e1558 = intensity_1;
                let _e1560 = (_e1558.xyz * _e1557);
                intensity_1[0u] = _e1560.x;
                intensity_1[1u] = _e1560.y;
                intensity_1[2u] = _e1560.z;
                let _e1567 = intensity_1;
                if !(any((_e1567.xyz > vec3<f32>(0f, 0f, 0f)))) {
                    continue;
                }
            }
            seen_1 = 1f;
            let _e1573 = settings_1[1u];
            if (_e1573 > 0.5f) {
                let _e1575 = d2_;
                let _e1578 = settings_1[1u];
                param_387 = _e1578;
                let _e1579 = spot_3;
                param_388 = _e1579;
                let _e1580 = source;
                param_389 = _e1580.xyz;
                let _e1582 = toward;
                param_390 = _e1582;
                param_391 = sqrt(_e1575);
                let _e1583 = shadowSpread_1;
                param_392 = _e1583;
                let _e1584 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_387), (&param_388), (&param_389), (&param_390), (&param_391), (&param_392));
                seen_1 = _e1584;
            }
            phi_10782_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1587 = lampMore[3u];
                phi_10782_ = (_e1587 <= 0.5f);
            }
            let _e1590 = phi_10782_;
            if _e1590 {
                local_63 = 1f;
            } else {
                let _e1592 = lampMore[3u];
                let _e1595 = world_1;
                let _e1596 = smokeBall;
                let _e1600 = smokeBall[3u];
                let _e1601 = toward;
                let _e1604 = source;
                let _e1607 = i_10;
                param_393 = _e1607;
                param_394 = (i32(_e1592) - 1i);
                param_395 = (((_e1595 + _e1596.xyz) + (_e1601 * _e1600)) - _e1604.xyz);
                let _e1608 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_393), (&param_394), (&param_395));
                local_63 = _e1608;
            }
            let _e1609 = local_63;
            let _e1610 = seen_1;
            seen_1 = (_e1610 * _e1609);
            let _e1612 = seen_1;
            let _e1613 = attenuation;
            attenuation = (_e1613 * _e1612);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            coatReflected = vec3<f32>(0f, 0f, 0f);
            let _e1615 = isArea;
            if _e1615 {
                let _e1616 = cone;
                let _e1618 = toward;
                if (dot(_e1616.xyz, _e1618) >= 0f) {
                    continue;
                }
                let _e1621 = delta_1;
                param_396 = _e1621;
                let _e1622 = areaSide_2;
                param_397 = _e1622.xyz;
                let _e1624 = areaRise_2;
                param_398 = _e1624.xyz;
                let _e1626 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_396), (&param_397), (&param_398));
                areaArriving = _e1626;
                let _e1627 = areaArriving;
                solidAngle_1 = length(_e1627);
                let _e1629 = solidAngle_1;
                if (_e1629 <= 0.000000001f) {
                    continue;
                }
                let _e1631 = areaArriving;
                let _e1632 = solidAngle_1;
                toward = (_e1631 / vec3(_e1632));
                let _e1635 = d2_;
                let _e1637 = solidAngle_1;
                let _e1640 = lampMore[2u];
                let _e1642 = attenuation;
                attenuation = (_e1642 * ((max(_e1635, 0.0001f) * _e1637) / _e1640));
                let _e1644 = isCoated;
                if _e1644 {
                    param_399 = vec3<f32>(0f, 0f, 0f);
                    param_400 = 0f;
                    let _e1645 = coatLobe;
                    param_401 = _e1645;
                    let _e1647 = settings_1[3u];
                    param_402 = _e1647;
                    let _e1648 = smoothNormal_1;
                    param_403 = _e1648;
                    let _e1649 = v_14;
                    param_404 = _e1649;
                    let _e1650 = delta_1;
                    param_405 = _e1650;
                    let _e1651 = areaSide_2;
                    param_406 = _e1651.xyz;
                    let _e1653 = areaRise_2;
                    param_407 = _e1653.xyz;
                    let _e1655 = cone;
                    param_408 = _e1655.xyz;
                    let _e1657 = solidAngle_1;
                    param_409 = _e1657;
                    let _e1658 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408), (&param_409));
                    coatReflected = _e1658;
                }
                let _e1659 = n_23;
                let _e1660 = toward;
                areaUpright = dot(_e1659, _e1660);
                let _e1662 = litThrough;
                if !(_e1662) {
                    let _e1664 = solidAngle_1;
                    let _e1666 = areaUpright;
                    param_410 = _e1666;
                    param_411 = (_e1664 / 3.1415927f);
                    let _e1667 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_410), (&param_411));
                    areaRisen = _e1667;
                    let _e1668 = shadedBase;
                    param_412 = _e1668;
                    let _e1669 = metallic_5;
                    param_413 = _e1669;
                    let _e1670 = roughness_8;
                    param_414 = _e1670;
                    let _e1672 = settings_1[3u];
                    param_415 = _e1672;
                    let _e1673 = n_23;
                    param_416 = _e1673;
                    let _e1674 = v_14;
                    param_417 = _e1674;
                    let _e1675 = delta_1;
                    param_418 = _e1675;
                    let _e1676 = areaSide_2;
                    param_419 = _e1676.xyz;
                    let _e1678 = areaRise_2;
                    param_420 = _e1678.xyz;
                    let _e1680 = cone;
                    param_421 = _e1680.xyz;
                    let _e1682 = solidAngle_1;
                    param_422 = _e1682;
                    let _e1683 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_412), (&param_413), (&param_414), (&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
                    lampHighlight = _e1683;
                    let _e1684 = toward;
                    let _e1685 = n_23;
                    let _e1686 = areaUpright;
                    areaLeaning = (_e1684 - (_e1685 * _e1686));
                    let _e1689 = areaLeaning;
                    areaTilt = length(_e1689);
                    let _e1691 = areaTilt;
                    if (_e1691 > 0.00001f) {
                        let _e1693 = n_23;
                        let _e1694 = areaRisen;
                        let _e1696 = areaLeaning;
                        let _e1697 = areaRisen;
                        let _e1698 = areaRisen;
                        let _e1703 = areaTilt;
                        toward = ((_e1693 * _e1694) + (_e1696 * (sqrt(max(0f, (1f - (_e1697 * _e1698)))) / _e1703)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1708 = isStrand;
            if _e1708 {
                let _e1709 = shadedBase;
                param_423 = _e1709;
                let _e1710 = roughness_8;
                param_424 = _e1710;
                let _e1712 = settings_1[3u];
                param_425 = _e1712;
                let _e1713 = strand;
                param_426 = _e1713;
                let _e1714 = v_14;
                param_427 = _e1714;
                let _e1715 = toward;
                param_428 = _e1715;
                let _e1716 = seen_1;
                param_429 = _e1716;
                let _e1717 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428), (&param_429));
                reflected = _e1717;
            } else {
                let _e1718 = isSoft;
                if _e1718 {
                    let _e1719 = shadedBase;
                    param_430 = _e1719;
                    let _e1720 = a2_4;
                    param_431 = _e1720;
                    let _e1722 = settings_1[3u];
                    param_432 = _e1722;
                    let _e1723 = scatter_2;
                    param_433 = _e1723;
                    let _e1724 = n_23;
                    param_434 = _e1724;
                    let _e1725 = smoothNormal_1;
                    param_435 = _e1725;
                    let _e1726 = v_14;
                    param_436 = _e1726;
                    let _e1727 = toward;
                    param_437 = _e1727;
                    let _e1728 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_430), (&param_431), (&param_432), (&param_433), (&param_434), (&param_435), (&param_436), (&param_437));
                    let _e1729 = seen_1;
                    param_438 = _e1729;
                    let _e1730 = scatter_2;
                    param_439 = _e1730;
                    let _e1731 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_438), (&param_439));
                    let _e1732 = seen_1;
                    reflected = (_e1728 * (_e1731 / vec3(max(_e1732, 0.00001f))));
                } else {
                    let _e1737 = shadedBase;
                    param_440 = _e1737;
                    let _e1738 = metallic_5;
                    param_441 = _e1738;
                    let _e1739 = a2_4;
                    param_442 = _e1739;
                    let _e1741 = settings_1[3u];
                    param_443 = _e1741;
                    let _e1742 = n_23;
                    param_444 = _e1742;
                    let _e1743 = v_14;
                    param_445 = _e1743;
                    let _e1744 = toward;
                    param_446 = _e1744;
                    let _e1745 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_440), (&param_441), (&param_442), (&param_443), (&param_444), (&param_445), (&param_446));
                    reflected = _e1745;
                }
            }
            let _e1746 = lampHighlight;
            let _e1747 = reflected;
            reflected = (_e1747 + _e1746);
            let _e1749 = translucent;
            if _e1749 {
                let _e1750 = farBase;
                let _e1751 = n_23;
                let _e1752 = toward;
                let _e1758 = reflected;
                reflected = (_e1758 + (_e1750 * (0.96f * max(-(dot(_e1751, _e1752)), 0f))));
            }
            let _e1760 = isCoated;
            if _e1760 {
                let _e1761 = isArea;
                if !(_e1761) {
                    let _e1763 = coatA2_;
                    param_447 = _e1763;
                    let _e1765 = settings_1[3u];
                    param_448 = _e1765;
                    let _e1766 = smoothNormal_1;
                    param_449 = _e1766;
                    let _e1767 = v_14;
                    param_450 = _e1767;
                    let _e1768 = toward;
                    param_451 = _e1768;
                    let _e1769 = coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_447), (&param_448), (&param_449), (&param_450), (&param_451));
                    coatReflected = _e1769;
                }
                let _e1770 = reflected;
                let _e1771 = coatShare_1;
                param_452 = _e1771;
                let _e1772 = smoothNormal_1;
                param_453 = _e1772;
                let _e1773 = v_14;
                param_454 = _e1773;
                let _e1774 = toward;
                param_455 = _e1774;
                let _e1775 = throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_452), (&param_453), (&param_454), (&param_455));
                let _e1777 = coatShare_1;
                let _e1778 = coatReflected;
                reflected = ((_e1770 * _e1775) + (_e1778 * _e1777));
            }
            let _e1781 = reflected;
            let _e1782 = intensity_1;
            let _e1785 = attenuation;
            let _e1788 = direct_1;
            direct_1 = (_e1788 + ((_e1781 * _e1782.xyz) * (_e1785 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1790 = k_6;
            k_6 = (_e1790 + 1i);
        }
    }
    let _e1792 = isStrand;
    if _e1792 {
        let _e1793 = roughness_8;
        local_64 = max(_e1793, 0.8f);
    } else {
        let _e1795 = roughness_8;
        local_64 = _e1795;
    }
    let _e1796 = shadedBase;
    param_456 = _e1796;
    let _e1797 = metallic_5;
    param_457 = _e1797;
    let _e1798 = local_64;
    param_458 = _e1798;
    let _e1799 = ao_3;
    param_459 = _e1799;
    let _e1800 = n_23;
    param_460 = _e1800;
    let _e1801 = v_14;
    param_461 = _e1801;
    let _e1802 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_456), (&param_457), (&param_458), (&param_459), (&param_460), (&param_461), (&param_462));
    let _e1803 = param_462;
    reflection_2 = _e1803;
    ambient_1 = _e1802;
    let _e1804 = translucent;
    if _e1804 {
        let _e1805 = n_23;
        let _e1807 = farBase;
        param_463 = _e1807;
        param_464 = 0f;
        param_465 = 1f;
        let _e1808 = ao_3;
        param_466 = _e1808;
        param_467 = -(_e1805);
        let _e1809 = v_14;
        param_468 = _e1809;
        let _e1810 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_463), (&param_464), (&param_465), (&param_466), (&param_467), (&param_468), (&param_469));
        let _e1811 = param_469;
        mirrored = _e1811;
        behind_1 = _e1810;
        let _e1812 = behind_1;
        let _e1813 = mirrored;
        let _e1815 = ambient_1;
        ambient_1 = (_e1815 + (_e1812 - _e1813));
    }
    let _e1817 = isCoated;
    if _e1817 {
        let _e1818 = smoothNormal_1;
        let _e1819 = v_14;
        coatFresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e1818, _e1819), 0f, 1f)), 5f)));
        let _e1826 = ambient_1;
        let _e1827 = reflection_2;
        let _e1829 = coatFresnel;
        let _e1832 = coatShare_1;
        spread_2 = ((_e1826 - _e1827) * mix(1f, ((1f - _e1829) * 0.9143f), _e1832));
        let _e1835 = coatFresnel;
        let _e1837 = coatFresnel;
        let _e1840 = coatShare_1;
        let _e1842 = reflection_2;
        reflection_2 = (_e1842 * mix(1f, ((1f - _e1835) * (1f - _e1837)), _e1840));
        let _e1844 = coatShare_1;
        let _e1845 = coatFresnel;
        let _e1848 = emission;
        emission = (_e1848 * (1f - (_e1844 * _e1845)));
        param_470 = vec3<f32>(0f, 0f, 0f);
        param_471 = 0f;
        let _e1850 = coatLobe;
        param_472 = _e1850;
        let _e1851 = ao_3;
        param_473 = _e1851;
        let _e1852 = smoothNormal_1;
        param_474 = _e1852;
        let _e1853 = v_14;
        param_475 = _e1853;
        let _e1854 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_470), (&param_471), (&param_472), (&param_473), (&param_474), (&param_475), (&param_476));
        let _e1855 = param_476;
        coatMirror = _e1855;
        let _e1856 = coatShare_1;
        let _e1857 = coatMirror;
        let _e1859 = reflection_2;
        reflection_2 = (_e1859 + (_e1857 * _e1856));
        let _e1861 = spread_2;
        let _e1862 = reflection_2;
        ambient_1 = (_e1861 + _e1862);
    }
    let _e1864 = shadedBase;
    param_477 = _e1864;
    let _e1865 = metallic_5;
    param_478 = _e1865;
    let _e1866 = ao_3;
    param_479 = _e1866;
    let _e1867 = n_23;
    param_480 = _e1867;
    let _e1868 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_477), (&param_478), (&param_479), (&param_480));
    flash_1 = _e1868;
    let _e1869 = debugView_u0028_();
    view_1 = _e1869;
    let _e1870 = view_1;
    if (_e1870 != 0i) {
        let _e1872 = direct_1;
        let _e1873 = flash_1;
        let _e1877 = unnamed.sun[3u];
        let _e1879 = ambient_1;
        let _e1880 = reflection_2;
        let _e1884 = unnamed.sun[3u];
        let _e1886 = reflection_2;
        let _e1889 = unnamed.sun[3u];
        let _e1891 = view_1;
        param_481 = _e1891;
        let _e1892 = base_8;
        param_482 = _e1892.xyz;
        let _e1894 = n_23;
        param_483 = _e1894;
        let _e1895 = roughness_8;
        param_484 = _e1895;
        param_485 = ((_e1872 + _e1873) * _e1877);
        param_486 = ((_e1879 - _e1880) * _e1884);
        param_487 = (_e1886 * _e1889);
        let _e1896 = shadow_3;
        param_488 = _e1896;
        let _e1897 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_481), (&param_482), (&param_483), (&param_484), (&param_485), (&param_486), (&param_487), (&param_488));
        return _e1897;
    }
    let _e1898 = flash_1;
    let _e1899 = ambient_1;
    ambient_1 = (_e1899 + _e1898);
    let _e1901 = direct_1;
    let _e1902 = ambient_1;
    let _e1904 = emission;
    param_489 = ((_e1901 + _e1902) + _e1904);
    let _e1906 = applyHaze_u0028_vf3_u003b((&param_489));
    let _e1909 = unnamed.sun[3u];
    radiance = (_e1906 * _e1909);
    let _e1912 = surfaceMode[1u];
    if (_e1912 > 0.5f) {
        let _e1914 = radiance;
        let _e1917 = clamp(_e1914, vec3(0f), vec3(65504f));
        let _e1919 = base_8[3u];
        return vec4<f32>(_e1917.x, _e1917.y, _e1917.z, _e1919);
    }
    let _e1924 = radiance;
    param_490 = _e1924;
    let _e1925 = linearToSrgb_u0028_vf3_u003b((&param_490));
    let _e1927 = base_8[3u];
    return vec4<f32>(_e1925.x, _e1925.y, _e1925.z, _e1927);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_3: vec3<f32>;
    var light_11: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_65: vec4<f32>;
    var param_491: vec3<f32>;
    var param_492: f32;
    var param_493: vec3<f32>;
    var param_494: vec2<f32>;
    var local_66: vec4<f32>;
    var param_495: i32;
    var param_496: vec3<f32>;
    var param_497: vec3<f32>;
    var param_498: f32;
    var param_499: vec3<f32>;
    var param_500: vec3<f32>;
    var param_501: vec3<f32>;
    var param_502: f32;
    var base_9: vec4<f32>;
    var n_24: vec3<f32>;
    var h_8: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_503: vec3<f32>;
    var param_504: vec3<f32>;
    var param_505: vec3<f32>;
    var param_506: vec2<f32>;
    var param_507: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_508: vec3<f32>;
    var param_509: vec3<f32>;
    var param_510: vec3<f32>;
    var param_511: i32;
    var param_512: vec3<f32>;
    var param_513: vec3<f32>;
    var param_514: f32;
    var param_515: vec3<f32>;
    var param_516: vec3<f32>;
    var param_517: vec3<f32>;
    var param_518: f32;
    var time_1: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_519: vec2<f32>;
    var mottling: f32;
    var param_520: vec2<f32>;
    var local_67: f32;
    var flashDist: f32;
    var heat: f32;
    var p_16: vec2<f32>;
    var wave_1: f32;
    var param_521: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_5: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_522: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_523: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_524: f32;
    var param_525: f32;
    var param_526: vec3<f32>;
    var param_527: vec2<f32>;
    var phi_11391_: bool;
    var phi_11788_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e514 = gl_FragCoord_1;
    let _e517 = unnamed.pixelToNdc;
    let _e521 = unnamed.pixelToNdc;
    let _e523 = ((_e514.xy * _e517.xy) + _e521.zw);
    let _e526 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e523.x, _e523.y, 1f, _e526);
    let _e531 = unnamed.drawMaterial;
    surfaceMode = _e531;
    let _e533 = unnamed.drawFactors;
    metalRoughOcclusion = _e533;
    let _e535 = unnamed.drawRegion;
    mapRegion = _e535;
    let _e537 = surfaceMode[0u];
    kind = _e537;
    let _e538 = kind;
    if (_e538 == 8f) {
        let _e540 = physicalColor_u0028_();
        pixel = _e540;
        let _e541 = debugView_u0028_();
        if (_e541 == 0i) {
            let _e543 = softEdge_u0028_();
            let _e545 = pixel[3u];
            pixel[3u] = (_e545 * _e543);
        }
        return;
    }
    let _e548 = world_1;
    let _e550 = unnamed.camera;
    path_1 = (_e548 - _e550.xyz);
    let _e553 = path_1;
    dist_1 = max(0.001f, length(_e553));
    let _e556 = path_1;
    let _e557 = dist_1;
    ray_3 = (_e556 / vec3(_e557));
    let _e560 = ray_3;
    let _e562 = unnamed.sun;
    light_11 = max(0f, dot(_e560, _e562.xyz));
    let _e566 = screenPosition;
    let _e569 = screenPosition[2u];
    ndc_8 = (_e566.xy / vec2(_e569));
    let _e572 = debugView_u0028_();
    view_2 = _e572;
    let _e573 = kind;
    if (_e573 == 7f) {
        let _e575 = view_2;
        if (_e575 == 0i) {
            let _e577 = ray_3;
            param_491 = _e577;
            let _e578 = light_11;
            param_492 = _e578;
            let _e579 = sky_u0028_vf3_u003b_f1_u003b((&param_491), (&param_492));
            param_493 = _e579;
            let _e580 = ndc_8;
            param_494 = _e580;
            let _e581 = grade_u0028_vf3_u003b_vf2_u003b((&param_493), (&param_494));
            local_65 = vec4<f32>(_e581.x, _e581.y, _e581.z, 1f);
        } else {
            let _e586 = view_2;
            let _e587 = (_e586 == 5i);
            phi_11391_ = _e587;
            if !(_e587) {
                let _e589 = view_2;
                let _e591 = view_2;
                phi_11391_ = ((_e589 > 9i) && (_e591 != 12i));
            }
            let _e595 = phi_11391_;
            if _e595 {
                let _e596 = view_2;
                param_495 = _e596;
                param_496 = vec3<f32>(0f, 0f, 0f);
                param_497 = vec3<f32>(0f, 0f, 0f);
                param_498 = 1f;
                param_499 = vec3<f32>(0f, 0f, 0f);
                param_500 = vec3<f32>(0f, 0f, 0f);
                param_501 = vec3<f32>(0f, 0f, 0f);
                param_502 = 1f;
                let _e597 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_495), (&param_496), (&param_497), (&param_498), (&param_499), (&param_500), (&param_501), (&param_502));
                local_66 = _e597;
            } else {
                local_66 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e598 = local_66;
            local_65 = _e598;
        }
        let _e599 = local_65;
        pixel = _e599;
        return;
    }
    let _e600 = albedo_1;
    let _e601 = coord_1;
    let _e602 = textureSample(atlasTexture, atlasSampler, _e601);
    base_9 = (_e600 * _e602);
    let _e604 = surfaceNormal_1;
    n_24 = normalize(_e604);
    let _e607 = unnamed.sun;
    let _e609 = ray_3;
    h_8 = normalize((_e607.xyz - _e609));
    let _e612 = base_9;
    rgb = _e612.xyz;
    let _e614 = world_1;
    let _e615 = dpdx(_e614);
    let _e616 = world_1;
    let _e617 = dpdy(_e616);
    let _e619 = gl_FragCoord_1[2u];
    let _e620 = dpdx(_e619);
    let _e622 = gl_FragCoord_1[2u];
    let _e623 = dpdy(_e622);
    let _e625 = n_24;
    param_503 = _e625;
    param_504 = _e615;
    param_505 = _e617;
    param_506 = vec2<f32>(_e620, _e623);
    param_507 = 0f;
    let _e626 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_503), (&param_504), (&param_505), (&param_506), (&param_507));
    shadow_4 = _e626;
    let _e627 = n_24;
    let _e629 = unnamed.sun;
    daylight = max(0f, dot(_e627, _e629.xyz));
    let _e633 = view_2;
    if (_e633 != 0i) {
        let _e636 = n_24[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e636))));
        let _e641 = rgb;
        param_508 = _e641;
        let _e642 = srgbToLinear_u0028_vf3_u003b((&param_508));
        let _e643 = rgb;
        let _e645 = daylight;
        let _e647 = shadow_4;
        param_509 = clamp((((_e643 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e645) * _e647), vec3(0f), vec3(1f));
        let _e652 = srgbToLinear_u0028_vf3_u003b((&param_509));
        let _e653 = rgb;
        let _e654 = skyTerm;
        param_510 = clamp((_e653 * _e654), vec3(0f), vec3(1f));
        let _e659 = srgbToLinear_u0028_vf3_u003b((&param_510));
        let _e660 = view_2;
        param_511 = _e660;
        param_512 = _e642;
        let _e661 = n_24;
        param_513 = _e661;
        param_514 = 1f;
        param_515 = _e652;
        param_516 = _e659;
        param_517 = vec3<f32>(0f, 0f, 0f);
        let _e662 = shadow_4;
        param_518 = _e662;
        let _e663 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_511), (&param_512), (&param_513), (&param_514), (&param_515), (&param_516), (&param_517), (&param_518));
        pixel = _e663;
        return;
    }
    let _e666 = unnamed.camera[3u];
    time_1 = _e666;
    let _e667 = world_1;
    let _e670 = world_1[1u];
    plane_13 = (_e667.xz + (vec2<f32>(0.371f, 1.033f) * _e670));
    let _e673 = plane_13;
    param_519 = floor((_e673 * 24f));
    let _e676 = hash21_u0028_vf2_u003b((&param_519));
    detail = (_e676 - 0.5f);
    let _e678 = plane_13;
    param_520 = (_e678 * 2.4f);
    let _e680 = noise2_u0028_vf2_u003b((&param_520));
    mottling = (_e680 - 0.5f);
    let _e682 = detail;
    let _e685 = mottling;
    local_67 = ((1f + (0.094f * _e682)) + (0.115f * _e685));
    let _e688 = world_1;
    let _e690 = unnamed.drawFlash;
    flashDist = length((_e688 - _e690.xyz));
    let _e696 = unnamed.drawFlash[3u];
    let _e697 = flashDist;
    let _e698 = flashDist;
    heat = (_e696 / (1f + ((_e697 * _e698) * 0.11f)));
    let _e703 = kind;
    if (_e703 == 2f) {
        let _e705 = world_1;
        p_16 = _e705.xz;
        let _e707 = p_16;
        let _e709 = time_1;
        let _e711 = time_1;
        param_521 = ((_e707 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e709 * 0.55f), (_e711 * 0.87f)));
        let _e715 = noise2_u0028_vf2_u003b((&param_521));
        wave_1 = _e715;
        let _e717 = p_16[1u];
        let _e720 = p_16[0u];
        let _e723 = time_1;
        swell = sin((((_e717 * 5f) + (_e720 * 2.1f)) + (_e723 * 2.4f)));
        let _e727 = swell;
        let _e729 = wave_1;
        let _e733 = wave_1;
        let _e736 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e727) + (0.14f * (_e729 - 0.5f))), 1f, ((0.21f * (_e733 - 0.5f)) + (0.038f * _e736))));
        let _e741 = ray_3;
        let _e742 = wn;
        r_5 = reflect(_e741, _e742);
        let _e744 = wn;
        let _e745 = ray_3;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e744, -(_e745)), 0f, 1f)), 3f)));
        let _e753 = r_5;
        let _e755 = unnamed.sun;
        glint = pow(max(dot(_e753, _e755.xyz), 0f), 138f);
        let _e760 = rgb;
        let _e761 = wave_1;
        let _e766 = unnamed.fog;
        let _e769 = r_5[1u];
        let _e774 = fresnel_1;
        c_11 = mix((_e760 * (0.63f + (_e761 * 0.17f))), mix(_e766.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e769 * 1.9f), 0f, 1f))), vec3(_e774));
        let _e777 = c_11;
        let _e778 = shadow_4;
        let _e782 = glint;
        let _e784 = light_11;
        let _e789 = shadow_4;
        c_11 = ((_e777 * (0.55f + (0.45f * _e778))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e782 * 2.1f) + (0.22f * pow(_e784, 9f)))) * _e789));
    } else {
        let _e792 = kind;
        if (_e792 == 3f) {
            let _e794 = rgb;
            c_11 = ((_e794 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e797 = kind;
            if (_e797 == 5f) {
                let _e799 = rgb;
                let _e800 = shadow_4;
                let _e804 = heat;
                c_11 = ((_e799 * (0.76f + (0.24f * _e800))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e804) * 0.93f));
            } else {
                let _e808 = kind;
                if (_e808 == 6f) {
                    let _e810 = plane_13;
                    param_522 = (_e810 * vec2<f32>(3f, 29f));
                    let _e812 = noise2_u0028_vf2_u003b((&param_522));
                    let _e815 = local_67;
                    local_67 = (_e815 + (0.13f * (_e812 - 0.5f)));
                }
                let _e818 = n_24[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e818))));
                let _e824 = world_1[1u];
                let _e828 = ambient_2;
                ambient_2 = (_e828 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e824))));
                let _e830 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e830);
                let _e832 = kind;
                if (_e832 == 1f) {
                    let _e834 = light_11;
                    let _e837 = direct_2;
                    direct_2 = (_e837 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e834, 3.5f)));
                    let _e839 = ambient_2;
                    ambient_2 = (_e839 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e841 = ray_3;
                let _e843 = n_24;
                let _e847 = dist_1;
                let _e851 = ambient_2;
                ambient_2 = (_e851 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e841), _e843), 0f)) * (1f - smoothstep(1f, 8f, _e847))));
                let _e853 = rgb;
                let _e854 = ambient_2;
                let _e855 = shadow_4;
                let _e856 = direct_2;
                let _e860 = local_67;
                c_11 = ((_e853 * (_e854 + (_e856 * _e855))) * _e860);
                let _e862 = kind;
                let _e863 = (_e862 == 4f);
                phi_11788_ = _e863;
                if _e863 {
                    let _e865 = n_24[1u];
                    phi_11788_ = (_e865 > 0.8f);
                }
                let _e868 = phi_11788_;
                if _e868 {
                    let _e869 = world_1;
                    param_523 = (_e869.xz * 0.54f);
                    let _e872 = noise2_u0028_vf2_u003b((&param_523));
                    let _e873 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e872 + (_e873 * 0.16f)));
                    let _e877 = n_24;
                    let _e878 = ray_3;
                    sheen = pow((1f - min(1f, abs(dot(_e877, _e878)))), 3f);
                    let _e884 = wet_1;
                    let _e887 = c_11;
                    c_11 = (_e887 * (1f - (0.23f * _e884)));
                    let _e889 = wet_1;
                    let _e891 = sheen;
                    let _e893 = detail;
                    let _e897 = c_11;
                    c_11 = (_e897 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e889) * _e891) * (0.75f + (_e893 * 0.32f))));
                    let _e899 = shadow_4;
                    let _e901 = n_24;
                    let _e902 = h_8;
                    let _e904 = mottling;
                    let _e910 = wet_1;
                    let _e914 = c_11;
                    c_11 = (_e914 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e899) * pow(max((dot(_e901, _e902) + (0.022f * _e904)), 0f), 74f)) * (0.1f + (0.64f * _e910))));
                }
                let _e916 = heat;
                let _e917 = rgb;
                let _e921 = c_11;
                c_11 = (_e921 + (((_e917 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e916) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e923 = shadow_4;
                let _e925 = ray_3;
                let _e926 = n_24;
                let _e933 = light_11;
                let _e935 = c_11;
                c_11 = (_e935 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e923) * pow(max((1f - abs(dot(_e925, _e926))), 0f), 3f)) * _e933));
            }
        }
    }
    let _e939 = unnamed.fog[3u];
    let _e941 = dist_1;
    let _e946 = world_1[1u];
    air_1 = (1f - exp(((-(_e939) * max(0f, (_e941 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e946 * 0.05f)), 0f, 1f))))));
    let _e955 = light_11;
    param_524 = _e955;
    let _e956 = hazeColor_u0028_f1_u003b((&param_524));
    airColor_1 = _e956;
    let _e957 = c_11;
    let _e958 = airColor_1;
    let _e959 = air_1;
    c_11 = mix(_e957, _e958, vec3(_e959));
    let _e962 = light_11;
    param_525 = _e962;
    let _e963 = hazeGlow_u0028_f1_u003b((&param_525));
    let _e964 = air_1;
    let _e967 = c_11;
    c_11 = (_e967 + (_e963 * (_e964 + 0.055f)));
    let _e969 = c_11;
    param_526 = _e969;
    let _e970 = ndc_8;
    param_527 = _e970;
    let _e971 = grade_u0028_vf3_u003b_vf2_u003b((&param_526), (&param_527));
    let _e973 = base_9[3u];
    let _e974 = softEdge_u0028_();
    pixel = vec4<f32>(_e971.x, _e971.y, _e971.z, (_e973 * _e974));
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
