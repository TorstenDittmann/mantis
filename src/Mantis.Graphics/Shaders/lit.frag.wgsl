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
@id(4) override NO_LOCAL_LIGHTS: bool = false;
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
    let _e434 = unnamed_1.hazeColors[1i];
    let _e436 = (*light);
    let _e439 = (*light);
    return (_e434.xyz * ((0.42f * pow(_e436, 38f)) + (0.29f * pow(_e439, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e435 = unnamed.sun;
    let _e438 = unnamed.sun;
    if (dot(_e435.xyz, _e438.xyz) > 0.00000000000000000001f) {
        let _e442 = (*light_1);
        local = (0.74f * (1f - pow(_e442, 4f)));
    } else {
        local = 0f;
    }
    let _e446 = local;
    away = _e446;
    let _e448 = unnamed.fog;
    let _e452 = unnamed_1.hazeColors[0i];
    let _e454 = away;
    return mix(_e448.xyz, _e452.xyz, vec3(_e454));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e433 = (*p);
    a = fract((_e433.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e437 = a;
    let _e438 = a;
    let _e443 = a;
    a = (_e443 + vec3(dot(_e437, (_e438.yzx + vec3(33.33f)))));
    let _e447 = a[0u];
    let _e449 = a[1u];
    let _e452 = a[2u];
    return fract(((_e447 + _e449) * _e452));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e438 = (*p_1);
    q = floor(_e438);
    let _e440 = (*p_1);
    f = fract(_e440);
    let _e442 = f;
    let _e443 = f;
    let _e445 = f;
    f = ((_e442 * _e443) * (vec2(3f) - (_e445 * 2f)));
    let _e450 = q;
    param = _e450;
    let _e451 = hash21_u0028_vf2_u003b((&param));
    let _e452 = q;
    param_1 = (_e452 + vec2<f32>(1f, 0f));
    let _e454 = hash21_u0028_vf2_u003b((&param_1));
    let _e456 = f[0u];
    let _e458 = q;
    param_2 = (_e458 + vec2<f32>(0f, 1f));
    let _e460 = hash21_u0028_vf2_u003b((&param_2));
    let _e461 = q;
    param_3 = (_e461 + vec2<f32>(1f, 1f));
    let _e463 = hash21_u0028_vf2_u003b((&param_3));
    let _e465 = f[0u];
    let _e468 = f[1u];
    return mix(mix(_e451, _e454, _e456), mix(_e460, _e463, _e465), _e468);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e432 = (*c);
    let _e438 = (*c);
    let _e441 = (*c);
    return select(pow(((_e432 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e438 / vec3(12.92f)), (_e441 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1731_: bool;
    var phi_1739_: bool;
    var phi_1785_: bool;
    var phi_1926_: bool;
    var phi_1933_: bool;
    var phi_1986_: bool;

    let _e464 = unnamed_1.cascadeSettings[2u];
    reach = _e464;
    let _e467 = unnamed.drawThin[3u];
    let _e468 = reach;
    if (_e467 >= _e468) {
        return 1f;
    }
    let _e470 = reach;
    let _e472 = (NO_CONTACT_SHADOWS || (_e470 <= 0f));
    phi_1731_ = _e472;
    if !(_e472) {
        let _e476 = unnamed.drawLayers[1u];
        phi_1731_ = (_e476 > 0.5f);
    }
    let _e479 = phi_1731_;
    phi_1739_ = _e479;
    if !(_e479) {
        let _e481 = (*n);
        let _e482 = (*l);
        phi_1739_ = (dot(_e481, _e482) <= 0f);
    }
    let _e486 = phi_1739_;
    if _e486 {
        return 1f;
    }
    let _e487 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e487));
    let _e491 = unnamed_1.cameraViewProjection;
    let _e492 = (*p_2);
    origin = (_e491 * vec4<f32>(_e492.x, _e492.y, _e492.z, 1f));
    let _e499 = unnamed_1.cameraViewProjection;
    let _e500 = (*l);
    let _e501 = reach;
    let _e502 = (_e500 * _e501);
    delta = (_e499 * vec4<f32>(_e502.x, _e502.y, _e502.z, 0f));
    let _e508 = origin;
    let _e509 = delta;
    end = (_e508 + _e509);
    let _e512 = origin[3u];
    let _e513 = (_e512 <= 0f);
    phi_1785_ = _e513;
    if !(_e513) {
        let _e516 = end[3u];
        phi_1785_ = (_e516 <= 0f);
    }
    let _e519 = phi_1785_;
    if _e519 {
        return 1f;
    }
    let _e520 = origin;
    let _e523 = origin[3u];
    screen = (_e520.xy / vec2(_e523));
    let _e526 = end;
    let _e529 = end[3u];
    let _e532 = screen;
    let _e534 = size;
    pixels = length((((_e526.xy / vec2(_e529)) - _e532) * (_e534 * 0.5f)));
    let _e538 = pixels;
    if (_e538 <= 1f) {
        return 1f;
    }
    let _e540 = pixels;
    weight = smoothstep(1f, 4f, _e540);
    let _e542 = (*dpdx_);
    let _e543 = (*dpdy_);
    plane = cross(_e542, _e543);
    let _e545 = plane;
    let _e546 = plane;
    area = dot(_e545, _e546);
    let _e548 = area;
    if (_e548 > 0.00000000000000000001f) {
        let _e550 = plane;
        let _e551 = area;
        local_1 = (_e550 * inverseSqrt(_e551));
    } else {
        let _e554 = (*n);
        local_1 = _e554;
    }
    let _e555 = local_1;
    plane = _e555;
    let _e556 = plane;
    let _e557 = (*l);
    if (dot(_e556, _e557) < 0f) {
        let _e560 = plane;
        plane = -(_e560);
    }
    let _e562 = reach;
    let _e564 = (*dpdx_);
    let _e566 = (*dpdy_);
    clearance = max((0.01f * _e562), (0.1f * min(length(_e564), length(_e566))));
    let _e571 = origin;
    let _e573 = unnamed_1.cameraViewProjection;
    let _e574 = plane;
    let _e575 = reach;
    let _e577 = (_e574 * (0.02f * _e575));
    start = (_e571 + (_e573 * vec4<f32>(_e577.x, _e577.y, _e577.z, 0f)));
    k = 1i;
    loop {
        let _e584 = k;
        if (_e584 <= 8i) {
            let _e586 = k;
            t = (f32(_e586) / 8f);
            let _e589 = t;
            let _e590 = reach;
            let _e594 = unnamed.drawThin[3u];
            if ((_e589 * _e590) <= _e594) {
                continue;
            }
            let _e596 = start;
            let _e597 = delta;
            let _e598 = t;
            clip = (_e596 + (_e597 * _e598));
            let _e602 = clip[3u];
            if (_e602 <= 0f) {
                break;
            }
            let _e604 = clip;
            let _e607 = clip[3u];
            ndc = (_e604.xyz / vec3(_e607));
            let _e610 = ndc;
            let _e614 = any((abs(_e610.xy) > vec2<f32>(1f, 1f)));
            phi_1926_ = _e614;
            if !(_e614) {
                let _e617 = ndc[2u];
                phi_1926_ = (_e617 < 0f);
            }
            let _e620 = phi_1926_;
            phi_1933_ = _e620;
            if !(_e620) {
                let _e623 = ndc[2u];
                phi_1933_ = (_e623 > 1f);
            }
            let _e626 = phi_1933_;
            if _e626 {
                break;
            }
            let _e627 = ndc;
            let _e632 = size;
            let _e634 = size;
            let _e641 = size;
            uv = ((floor(clamp((((_e627.xy * 0.5f) + vec2(0.5f)) * _e632), vec2<f32>(0f, 0f), (_e634 - vec2(1f)))) + vec2(0.5f)) / _e641);
            let _e643 = uv;
            center = ((_e643 * 2f) - vec2(1f));
            let _e648 = uv[1u];
            uv[1u] = (1f - _e648);
            let _e651 = uv;
            let _e652 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e651, 0f);
            d = _e652.x;
            let _e654 = d;
            let _e656 = ndc[2u];
            if (_e654 <= _e656) {
                continue;
            }
            let _e660 = unnamed.drawLayers[3u];
            let _e661 = (_e660 > 0.5f);
            phi_1986_ = _e661;
            if _e661 {
                let _e662 = d;
                phi_1986_ = ((bitcast<u32>(_e662) & 1u) != 0u);
            }
            let _e667 = phi_1986_;
            if _e667 {
                continue;
            }
            let _e668 = uv;
            let _e669 = size;
            let _e671 = gl_FragCoord_1;
            offset = ((_e668 * _e669) - _e671.xy);
            let _e675 = gl_FragCoord_1[2u];
            let _e676 = (*depthSlope);
            let _e677 = offset;
            expected = (_e675 + dot(_e676, _e677));
            let _e680 = d;
            let _e681 = expected;
            let _e685 = gl_FragCoord_1[2u];
            let _e689 = offset[0u];
            let _e693 = offset[1u];
            if (abs((_e680 - _e681)) <= ((0.0000001f + (0.000002f * _e685)) * ((1f + abs(_e689)) + abs(_e693)))) {
                continue;
            }
            let _e699 = unnamed_1.cameraInverse;
            let _e700 = center;
            let _e701 = d;
            hit = (_e699 * vec4<f32>(_e700.x, _e700.y, _e701, 1f));
            let _e707 = hit[3u];
            let _e708 = hit;
            let _e711 = (_e708.xyz / vec3(_e707));
            hit[0u] = _e711.x;
            hit[1u] = _e711.y;
            hit[2u] = _e711.z;
            let _e718 = hit;
            let _e720 = (*p_2);
            let _e722 = plane;
            let _e724 = clearance;
            if (dot((_e718.xyz - _e720), _e722) <= _e724) {
                continue;
            }
            let _e726 = (*p_2);
            let _e727 = plane;
            let _e729 = (*l);
            let _e730 = t;
            let _e733 = reach;
            q_1 = (_e726 + (((_e727 * 0.02f) + (_e729 * _e730)) * _e733));
            let _e737 = unnamed.camera;
            let _e739 = q_1;
            let _e742 = unnamed.camera;
            let _e744 = hit;
            gap = (distance(_e737.xyz, _e739) - distance(_e742.xyz, _e744.xyz));
            let _e748 = gap;
            let _e749 = reach;
            let _e752 = gap;
            let _e753 = reach;
            if ((_e748 > (0.01f * _e749)) && (_e752 < _e753)) {
                let _e756 = k;
                let _e760 = weight;
                return mix(1f, (f32((_e756 - 1i)) / 8f), _e760);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e762 = k;
            k = (_e762 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e433 = (*gap_1);
    if (_e433 <= 0f) {
        local_2 = 1f;
    } else {
        let _e435 = (*gap_1);
        let _e437 = lightDepth;
        local_2 = exp((-(_e435) / max(_e437, 0.000001f)));
    }
    let _e441 = local_2;
    return _e441;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e431 = lightDepth;
    return (_e431 > 0f);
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

    let _e528 = (*i);
    let _e531 = unnamed_1.cascadeTexels[_e528];
    texel = _e531;
    let _e534 = unnamed_1.cascadeView[3u];
    count = _e534;
    let _e535 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e535).y);
    let _e541 = unnamed_1.cascadeSettings[1u];
    let _e542 = texel;
    let _e543 = size_1;
    let _e546 = size_1;
    radius = max((_e541 / (_e542 * _e543)), (1.5f / _e546));
    let _e549 = (*i);
    let _e552 = unnamed_1.cascadeMatrices[_e549];
    m = _e552;
    let _e553 = m;
    let _e554 = (*p_3);
    let _e555 = (*n_1);
    let _e556 = texel;
    let _e559 = (_e554 + (_e555 * (1.4f * _e556)));
    c_1 = (_e553 * vec4<f32>(_e559.x, _e559.y, _e559.z, 1f));
    let _e565 = m;
    let _e566 = (*dpdx_1);
    ex = (_e565 * vec4<f32>(_e566.x, _e566.y, _e566.z, 0f)).xyz;
    let _e573 = m;
    let _e574 = (*dpdy_1);
    ey = (_e573 * vec4<f32>(_e574.x, _e574.y, _e574.z, 0f)).xyz;
    let _e581 = ex;
    ux = (_e581.xy * 0.5f);
    let _e584 = ey;
    uy = (_e584.xy * 0.5f);
    let _e587 = c_1;
    uv_1 = ((_e587.xy * 0.5f) + vec2(0.5f));
    let _e593 = uv_1[1u];
    uv_1[1u] = (1f - _e593);
    let _e597 = ux[1u];
    ux[1u] = -(_e597);
    let _e601 = uy[1u];
    uy[1u] = -(_e601);
    let _e605 = ux[0u];
    let _e607 = uy[1u];
    let _e610 = ux[1u];
    let _e612 = uy[0u];
    det = ((_e605 * _e607) - (_e610 * _e612));
    let _e615 = det;
    if (abs(_e615) > 0.00000000000001f) {
        let _e619 = ex[2u];
        let _e621 = uy[1u];
        let _e624 = ey[2u];
        let _e626 = ux[1u];
        let _e630 = ey[2u];
        let _e632 = ux[0u];
        let _e635 = ex[2u];
        let _e637 = uy[0u];
        let _e641 = det;
        local_3 = (vec2<f32>(((_e619 * _e621) - (_e624 * _e626)), ((_e630 * _e632) - (_e635 * _e637))) / vec2(_e641));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e644 = local_3;
    slope = _e644;
    let _e645 = radius;
    let _e647 = texel;
    let _e649 = size_1;
    let _e651 = (*i);
    let _e654 = unnamed_1.cascadeDepths[_e651];
    limit = ((((4f * _e645) * _e647) * _e649) / _e654);
    let _e657 = c_1[2u];
    let _e658 = texel;
    let _e660 = (*i);
    let _e663 = unnamed_1.cascadeDepths[_e660];
    let _e666 = slope;
    let _e668 = size_1;
    let _e670 = limit;
    z = ((_e657 - ((0.6f * _e658) / _e663)) - min((length(_e666) / _e668), _e670));
    let _e673 = size_1;
    lo = vec2((0.5f / _e673));
    let _e676 = lo;
    hi = (vec2<f32>(1f, 1f) - _e676);
    v = 0f;
    let _e678 = entersSurface_u0028_();
    lightEnters = _e678;
    let _e679 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e679);
    let _e681 = uv_1;
    let _e682 = offset_1;
    let _e684 = lo;
    let _e685 = hi;
    q_2 = clamp((_e681 + _e682), _e684, _e685);
    let _e687 = z;
    let _e688 = slope;
    let _e689 = offset_1;
    let _e691 = limit;
    let _e693 = limit;
    plane_1 = (_e687 + clamp(dot(_e688, _e689), -(_e691), _e693));
    let _e696 = (*i);
    let _e699 = q_2[0u];
    let _e701 = count;
    let _e704 = q_2[1u];
    let _e706 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e696) + _e699) / _e701), _e704), 0f);
    d_1 = _e706.x;
    let _e708 = lightEnters;
    if _e708 {
        let _e709 = plane_1;
        let _e710 = d_1;
        let _e712 = (*i);
        let _e715 = unnamed_1.cascadeDepths[_e712];
        param_4 = ((_e709 - _e710) * _e715);
        let _e717 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e717;
    } else {
        let _e718 = plane_1;
        let _e719 = d_1;
        local_4 = step(_e718, _e719);
    }
    let _e721 = local_4;
    let _e722 = v;
    v = (_e722 + _e721);
    let _e724 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e724);
    let _e726 = uv_1;
    let _e727 = offset_2;
    let _e729 = lo;
    let _e730 = hi;
    q_3 = clamp((_e726 + _e727), _e729, _e730);
    let _e732 = z;
    let _e733 = slope;
    let _e734 = offset_2;
    let _e736 = limit;
    let _e738 = limit;
    plane_2 = (_e732 + clamp(dot(_e733, _e734), -(_e736), _e738));
    let _e741 = (*i);
    let _e744 = q_3[0u];
    let _e746 = count;
    let _e749 = q_3[1u];
    let _e751 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e741) + _e744) / _e746), _e749), 0f);
    d_2 = _e751.x;
    let _e753 = lightEnters;
    if _e753 {
        let _e754 = plane_2;
        let _e755 = d_2;
        let _e757 = (*i);
        let _e760 = unnamed_1.cascadeDepths[_e757];
        param_5 = ((_e754 - _e755) * _e760);
        let _e762 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e762;
    } else {
        let _e763 = plane_2;
        let _e764 = d_2;
        local_5 = step(_e763, _e764);
    }
    let _e766 = local_5;
    let _e767 = v;
    v = (_e767 + _e766);
    let _e769 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e769);
    let _e771 = uv_1;
    let _e772 = offset_3;
    let _e774 = lo;
    let _e775 = hi;
    q_4 = clamp((_e771 + _e772), _e774, _e775);
    let _e777 = z;
    let _e778 = slope;
    let _e779 = offset_3;
    let _e781 = limit;
    let _e783 = limit;
    plane_3 = (_e777 + clamp(dot(_e778, _e779), -(_e781), _e783));
    let _e786 = (*i);
    let _e789 = q_4[0u];
    let _e791 = count;
    let _e794 = q_4[1u];
    let _e796 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e786) + _e789) / _e791), _e794), 0f);
    d_3 = _e796.x;
    let _e798 = lightEnters;
    if _e798 {
        let _e799 = plane_3;
        let _e800 = d_3;
        let _e802 = (*i);
        let _e805 = unnamed_1.cascadeDepths[_e802];
        param_6 = ((_e799 - _e800) * _e805);
        let _e807 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e807;
    } else {
        let _e808 = plane_3;
        let _e809 = d_3;
        local_6 = step(_e808, _e809);
    }
    let _e811 = local_6;
    let _e812 = v;
    v = (_e812 + _e811);
    let _e814 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e814);
    let _e816 = uv_1;
    let _e817 = offset_4;
    let _e819 = lo;
    let _e820 = hi;
    q_5 = clamp((_e816 + _e817), _e819, _e820);
    let _e822 = z;
    let _e823 = slope;
    let _e824 = offset_4;
    let _e826 = limit;
    let _e828 = limit;
    plane_4 = (_e822 + clamp(dot(_e823, _e824), -(_e826), _e828));
    let _e831 = (*i);
    let _e834 = q_5[0u];
    let _e836 = count;
    let _e839 = q_5[1u];
    let _e841 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e831) + _e834) / _e836), _e839), 0f);
    d_4 = _e841.x;
    let _e843 = lightEnters;
    if _e843 {
        let _e844 = plane_4;
        let _e845 = d_4;
        let _e847 = (*i);
        let _e850 = unnamed_1.cascadeDepths[_e847];
        param_7 = ((_e844 - _e845) * _e850);
        let _e852 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e852;
    } else {
        let _e853 = plane_4;
        let _e854 = d_4;
        local_7 = step(_e853, _e854);
    }
    let _e856 = local_7;
    let _e857 = v;
    v = (_e857 + _e856);
    let _e859 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e859);
    let _e861 = uv_1;
    let _e862 = offset_5;
    let _e864 = lo;
    let _e865 = hi;
    q_6 = clamp((_e861 + _e862), _e864, _e865);
    let _e867 = z;
    let _e868 = slope;
    let _e869 = offset_5;
    let _e871 = limit;
    let _e873 = limit;
    plane_5 = (_e867 + clamp(dot(_e868, _e869), -(_e871), _e873));
    let _e876 = (*i);
    let _e879 = q_6[0u];
    let _e881 = count;
    let _e884 = q_6[1u];
    let _e886 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e876) + _e879) / _e881), _e884), 0f);
    d_5 = _e886.x;
    let _e888 = lightEnters;
    if _e888 {
        let _e889 = plane_5;
        let _e890 = d_5;
        let _e892 = (*i);
        let _e895 = unnamed_1.cascadeDepths[_e892];
        param_8 = ((_e889 - _e890) * _e895);
        let _e897 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e897;
    } else {
        let _e898 = plane_5;
        let _e899 = d_5;
        local_8 = step(_e898, _e899);
    }
    let _e901 = local_8;
    let _e902 = v;
    v = (_e902 + _e901);
    let _e904 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e904);
    let _e906 = uv_1;
    let _e907 = offset_6;
    let _e909 = lo;
    let _e910 = hi;
    q_7 = clamp((_e906 + _e907), _e909, _e910);
    let _e912 = z;
    let _e913 = slope;
    let _e914 = offset_6;
    let _e916 = limit;
    let _e918 = limit;
    plane_6 = (_e912 + clamp(dot(_e913, _e914), -(_e916), _e918));
    let _e921 = (*i);
    let _e924 = q_7[0u];
    let _e926 = count;
    let _e929 = q_7[1u];
    let _e931 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e921) + _e924) / _e926), _e929), 0f);
    d_6 = _e931.x;
    let _e933 = lightEnters;
    if _e933 {
        let _e934 = plane_6;
        let _e935 = d_6;
        let _e937 = (*i);
        let _e940 = unnamed_1.cascadeDepths[_e937];
        param_9 = ((_e934 - _e935) * _e940);
        let _e942 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e942;
    } else {
        let _e943 = plane_6;
        let _e944 = d_6;
        local_9 = step(_e943, _e944);
    }
    let _e946 = local_9;
    let _e947 = v;
    v = (_e947 + _e946);
    let _e949 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e949);
    let _e951 = uv_1;
    let _e952 = offset_7;
    let _e954 = lo;
    let _e955 = hi;
    q_8 = clamp((_e951 + _e952), _e954, _e955);
    let _e957 = z;
    let _e958 = slope;
    let _e959 = offset_7;
    let _e961 = limit;
    let _e963 = limit;
    plane_7 = (_e957 + clamp(dot(_e958, _e959), -(_e961), _e963));
    let _e966 = (*i);
    let _e969 = q_8[0u];
    let _e971 = count;
    let _e974 = q_8[1u];
    let _e976 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e966) + _e969) / _e971), _e974), 0f);
    d_7 = _e976.x;
    let _e978 = lightEnters;
    if _e978 {
        let _e979 = plane_7;
        let _e980 = d_7;
        let _e982 = (*i);
        let _e985 = unnamed_1.cascadeDepths[_e982];
        param_10 = ((_e979 - _e980) * _e985);
        let _e987 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e987;
    } else {
        let _e988 = plane_7;
        let _e989 = d_7;
        local_10 = step(_e988, _e989);
    }
    let _e991 = local_10;
    let _e992 = v;
    v = (_e992 + _e991);
    let _e994 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e994);
    let _e996 = uv_1;
    let _e997 = offset_8;
    let _e999 = lo;
    let _e1000 = hi;
    q_9 = clamp((_e996 + _e997), _e999, _e1000);
    let _e1002 = z;
    let _e1003 = slope;
    let _e1004 = offset_8;
    let _e1006 = limit;
    let _e1008 = limit;
    plane_8 = (_e1002 + clamp(dot(_e1003, _e1004), -(_e1006), _e1008));
    let _e1011 = (*i);
    let _e1014 = q_9[0u];
    let _e1016 = count;
    let _e1019 = q_9[1u];
    let _e1021 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1011) + _e1014) / _e1016), _e1019), 0f);
    d_8 = _e1021.x;
    let _e1023 = lightEnters;
    if _e1023 {
        let _e1024 = plane_8;
        let _e1025 = d_8;
        let _e1027 = (*i);
        let _e1030 = unnamed_1.cascadeDepths[_e1027];
        param_11 = ((_e1024 - _e1025) * _e1030);
        let _e1032 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1032;
    } else {
        let _e1033 = plane_8;
        let _e1034 = d_8;
        local_11 = step(_e1033, _e1034);
    }
    let _e1036 = local_11;
    let _e1037 = v;
    v = (_e1037 + _e1036);
    let _e1039 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1039);
    let _e1041 = uv_1;
    let _e1042 = offset_9;
    let _e1044 = lo;
    let _e1045 = hi;
    q_10 = clamp((_e1041 + _e1042), _e1044, _e1045);
    let _e1047 = z;
    let _e1048 = slope;
    let _e1049 = offset_9;
    let _e1051 = limit;
    let _e1053 = limit;
    plane_9 = (_e1047 + clamp(dot(_e1048, _e1049), -(_e1051), _e1053));
    let _e1056 = (*i);
    let _e1059 = q_10[0u];
    let _e1061 = count;
    let _e1064 = q_10[1u];
    let _e1066 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1056) + _e1059) / _e1061), _e1064), 0f);
    d_9 = _e1066.x;
    let _e1068 = lightEnters;
    if _e1068 {
        let _e1069 = plane_9;
        let _e1070 = d_9;
        let _e1072 = (*i);
        let _e1075 = unnamed_1.cascadeDepths[_e1072];
        param_12 = ((_e1069 - _e1070) * _e1075);
        let _e1077 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1077;
    } else {
        let _e1078 = plane_9;
        let _e1079 = d_9;
        local_12 = step(_e1078, _e1079);
    }
    let _e1081 = local_12;
    let _e1082 = v;
    v = (_e1082 + _e1081);
    let _e1084 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1084);
    let _e1086 = uv_1;
    let _e1087 = offset_10;
    let _e1089 = lo;
    let _e1090 = hi;
    q_11 = clamp((_e1086 + _e1087), _e1089, _e1090);
    let _e1092 = z;
    let _e1093 = slope;
    let _e1094 = offset_10;
    let _e1096 = limit;
    let _e1098 = limit;
    plane_10 = (_e1092 + clamp(dot(_e1093, _e1094), -(_e1096), _e1098));
    let _e1101 = (*i);
    let _e1104 = q_11[0u];
    let _e1106 = count;
    let _e1109 = q_11[1u];
    let _e1111 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1101) + _e1104) / _e1106), _e1109), 0f);
    d_10 = _e1111.x;
    let _e1113 = lightEnters;
    if _e1113 {
        let _e1114 = plane_10;
        let _e1115 = d_10;
        let _e1117 = (*i);
        let _e1120 = unnamed_1.cascadeDepths[_e1117];
        param_13 = ((_e1114 - _e1115) * _e1120);
        let _e1122 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1122;
    } else {
        let _e1123 = plane_10;
        let _e1124 = d_10;
        local_13 = step(_e1123, _e1124);
    }
    let _e1126 = local_13;
    let _e1127 = v;
    v = (_e1127 + _e1126);
    let _e1129 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1129);
    let _e1131 = uv_1;
    let _e1132 = offset_11;
    let _e1134 = lo;
    let _e1135 = hi;
    q_12 = clamp((_e1131 + _e1132), _e1134, _e1135);
    let _e1137 = z;
    let _e1138 = slope;
    let _e1139 = offset_11;
    let _e1141 = limit;
    let _e1143 = limit;
    plane_11 = (_e1137 + clamp(dot(_e1138, _e1139), -(_e1141), _e1143));
    let _e1146 = (*i);
    let _e1149 = q_12[0u];
    let _e1151 = count;
    let _e1154 = q_12[1u];
    let _e1156 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1146) + _e1149) / _e1151), _e1154), 0f);
    d_11 = _e1156.x;
    let _e1158 = lightEnters;
    if _e1158 {
        let _e1159 = plane_11;
        let _e1160 = d_11;
        let _e1162 = (*i);
        let _e1165 = unnamed_1.cascadeDepths[_e1162];
        param_14 = ((_e1159 - _e1160) * _e1165);
        let _e1167 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1167;
    } else {
        let _e1168 = plane_11;
        let _e1169 = d_11;
        local_14 = step(_e1168, _e1169);
    }
    let _e1171 = local_14;
    let _e1172 = v;
    v = (_e1172 + _e1171);
    let _e1174 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1174);
    let _e1176 = uv_1;
    let _e1177 = offset_12;
    let _e1179 = lo;
    let _e1180 = hi;
    q_13 = clamp((_e1176 + _e1177), _e1179, _e1180);
    let _e1182 = z;
    let _e1183 = slope;
    let _e1184 = offset_12;
    let _e1186 = limit;
    let _e1188 = limit;
    plane_12 = (_e1182 + clamp(dot(_e1183, _e1184), -(_e1186), _e1188));
    let _e1191 = (*i);
    let _e1194 = q_13[0u];
    let _e1196 = count;
    let _e1199 = q_13[1u];
    let _e1201 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1191) + _e1194) / _e1196), _e1199), 0f);
    d_12 = _e1201.x;
    let _e1203 = lightEnters;
    if _e1203 {
        let _e1204 = plane_12;
        let _e1205 = d_12;
        let _e1207 = (*i);
        let _e1210 = unnamed_1.cascadeDepths[_e1207];
        param_15 = ((_e1204 - _e1205) * _e1210);
        let _e1212 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1212;
    } else {
        let _e1213 = plane_12;
        let _e1214 = d_12;
        local_15 = step(_e1213, _e1214);
    }
    let _e1216 = local_15;
    let _e1217 = v;
    v = (_e1217 + _e1216);
    let _e1219 = v;
    return (_e1219 / 12f);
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

    let _e455 = (*p_4);
    let _e457 = unnamed.camera;
    let _e461 = unnamed_1.cascadeView;
    depth = dot((_e455 - _e457.xyz), _e461.xyz);
    let _e466 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e466);
    let _e470 = unnamed_1.cascadeSettings[3u];
    previous = _e470;
    i_1 = 0i;
    loop {
        let _e471 = i_1;
        if (_e471 < 4i) {
            let _e473 = i_1;
            let _e474 = count_1;
            if (_e473 >= _e474) {
                break;
            }
            let _e476 = i_1;
            let _e479 = unnamed_1.cascadeSplits[_e476];
            split = _e479;
            let _e480 = depth;
            let _e481 = split;
            if (_e480 <= _e481) {
                let _e483 = i_1;
                param_16 = _e483;
                let _e484 = (*p_4);
                param_17 = _e484;
                let _e485 = (*n_2);
                param_18 = _e485;
                let _e486 = (*dpdx_2);
                param_19 = _e486;
                let _e487 = (*dpdy_2);
                param_20 = _e487;
                let _e488 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e488;
                let _e489 = split;
                let _e490 = previous;
                let _e494 = unnamed_1.cascadeSettings[0u];
                band = ((_e489 - _e490) * _e494);
                let _e496 = band;
                if (_e496 > 0f) {
                    let _e498 = split;
                    let _e499 = band;
                    let _e501 = split;
                    let _e502 = depth;
                    local_16 = smoothstep((_e498 - _e499), _e501, _e502);
                } else {
                    local_16 = 0f;
                }
                let _e504 = local_16;
                f_1 = _e504;
                let _e505 = f_1;
                if (_e505 > 0f) {
                    let _e507 = v_1;
                    let _e508 = i_1;
                    let _e510 = count_1;
                    if ((_e508 + 1i) < _e510) {
                        let _e512 = i_1;
                        param_21 = (_e512 + 1i);
                        let _e514 = (*p_4);
                        param_22 = _e514;
                        let _e515 = (*n_2);
                        param_23 = _e515;
                        let _e516 = (*dpdx_2);
                        param_24 = _e516;
                        let _e517 = (*dpdy_2);
                        param_25 = _e517;
                        let _e518 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e518;
                    } else {
                        local_17 = 1f;
                    }
                    let _e519 = local_17;
                    let _e520 = f_1;
                    v_1 = mix(_e507, _e519, _e520);
                }
                let _e522 = v_1;
                return _e522;
            }
            let _e523 = split;
            previous = _e523;
            continue;
        } else {
            break;
        }
        continuing {
            let _e524 = i_1;
            i_1 = (_e524 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e437 = (*uv_2);
    let _e438 = textureSample(shadowMapTexture, shadowMapSampler, _e437);
    d_13 = _e438.x;
    let _e440 = entersSurface_u0028_();
    if _e440 {
        let _e441 = (*z_1);
        let _e442 = d_13;
        let _e444 = (*range);
        param_26 = ((_e441 - _e442) * _e444);
        let _e446 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e446;
    } else {
        let _e447 = (*z_1);
        let _e448 = d_13;
        local_18 = step(_e447, _e448);
    }
    let _e450 = local_18;
    return _e450;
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
    var phi_562_: bool;
    var phi_569_: bool;

    let _e455 = (*p_5);
    let _e457 = (*p_5);
    edge = min(_e455.xy, (vec2(1f) - _e457.xy));
    let _e463 = edge[0u];
    let _e465 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e463, _e465));
    let _e468 = fade;
    let _e469 = (_e468 == 0f);
    phi_562_ = _e469;
    if !(_e469) {
        let _e472 = (*p_5)[2u];
        phi_562_ = (_e472 < 0f);
    }
    let _e475 = phi_562_;
    phi_569_ = _e475;
    if !(_e475) {
        let _e478 = (*p_5)[2u];
        phi_569_ = (_e478 > 1f);
    }
    let _e481 = phi_569_;
    if _e481 {
        return 1f;
    }
    let _e482 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e482)));
    let _e488 = (*p_5)[2u];
    z_2 = (_e488 - 0.00024f);
    range_1 = 0f;
    let _e493 = unnamed.drawLightProjection[0][2u];
    let _e497 = unnamed.drawLightProjection[1][2u];
    let _e501 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e493, _e497, _e501)), 0.000001f));
    let _e506 = z_2;
    param_27 = _e506;
    let _e507 = (*p_5);
    param_28 = _e507.xy;
    let _e509 = range_1;
    param_29 = _e509;
    let _e510 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e510;
    let _e511 = d_14;
    a_1 = (_e511 * vec2<f32>(0.53f, 1.23f));
    let _e513 = d_14;
    b = (_e513 * vec2<f32>(1.23f, -0.53f));
    let _e515 = (*p_5);
    let _e517 = a_1;
    let _e519 = z_2;
    param_30 = _e519;
    param_31 = (_e515.xy + _e517);
    let _e520 = range_1;
    param_32 = _e520;
    let _e521 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e522 = (*p_5);
    let _e524 = a_1;
    let _e526 = z_2;
    param_33 = _e526;
    param_34 = (_e522.xy - _e524);
    let _e527 = range_1;
    param_35 = _e527;
    let _e528 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e530 = v_2;
    v_2 = (_e530 + (_e521 + _e528));
    let _e532 = (*p_5);
    let _e534 = b;
    let _e536 = z_2;
    param_36 = _e536;
    param_37 = (_e532.xy + _e534);
    let _e537 = range_1;
    param_38 = _e537;
    let _e538 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e539 = (*p_5);
    let _e541 = b;
    let _e543 = z_2;
    param_39 = _e543;
    param_40 = (_e539.xy - _e541);
    let _e544 = range_1;
    param_41 = _e544;
    let _e545 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e547 = v_2;
    v_2 = (_e547 + (_e538 + _e545));
    let _e549 = v_2;
    let _e551 = fade;
    return mix(1f, (_e549 * 0.2f), _e551);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e440 = (*at);
    (*at) = clamp(_e440, 0f, 8f);
    let _e442 = (*at);
    k_1 = min(i32(_e442), 7i);
    let _e445 = k_1;
    if (_e445 == 0i) {
        local_19 = 0f;
    } else {
        let _e447 = k_1;
        if (_e447 <= 4i) {
            let _e449 = k_1;
            let _e452 = (*smokeNear)[(_e449 - 1i)];
            local_20 = _e452;
        } else {
            let _e453 = k_1;
            let _e456 = (*smokeFar)[(_e453 - 5i)];
            local_20 = _e456;
        }
        let _e457 = local_20;
        local_19 = _e457;
    }
    let _e458 = local_19;
    before = _e458;
    let _e459 = k_1;
    if (_e459 < 4i) {
        let _e461 = k_1;
        let _e463 = (*smokeNear)[_e461];
        local_21 = _e463;
    } else {
        let _e464 = k_1;
        let _e467 = (*smokeFar)[(_e464 - 4i)];
        local_21 = _e467;
    }
    let _e468 = local_21;
    smokeAfter = _e468;
    let _e469 = before;
    let _e470 = smokeAfter;
    let _e471 = (*at);
    let _e472 = k_1;
    return exp(-(mix(_e469, _e470, (_e471 - f32(_e472)))));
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
    var phi_2465_: bool;
    var phi_2504_: bool;
    var phi_2515_: bool;

    phi_2465_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e453 = unnamed_1.smokeMap[3i][2u];
        phi_2465_ = (_e453 < 0.5f);
    }
    let _e456 = phi_2465_;
    if _e456 {
        return 1f;
    }
    let _e459 = unnamed_1.smokeMap[2i];
    let _e460 = (*p_6);
    at_1 = dot(_e459, vec4<f32>(_e460.x, _e460.y, _e460.z, 1f));
    let _e468 = unnamed_1.smokeMap[0i];
    let _e469 = (*p_6);
    let _e477 = unnamed_1.smokeMap[1i];
    let _e478 = (*p_6);
    uv_3 = vec2<f32>(dot(_e468, vec4<f32>(_e469.x, _e469.y, _e469.z, 1f)), dot(_e477, vec4<f32>(_e478.x, _e478.y, _e478.z, 1f)));
    let _e485 = at_1;
    let _e486 = (_e485 <= 0f);
    phi_2504_ = _e486;
    if !(_e486) {
        let _e488 = uv_3;
        phi_2504_ = any((_e488 < vec2<f32>(0f, 0f)));
    }
    let _e492 = phi_2504_;
    phi_2515_ = _e492;
    if !(_e492) {
        let _e494 = uv_3;
        let _e498 = unnamed_1.smokeMap[3i][1u];
        phi_2515_ = any((_e494 >= vec2((_e498 - 1f))));
    }
    let _e504 = phi_2515_;
    if _e504 {
        return 1f;
    }
    let _e505 = uv_3;
    a_2 = vec2<i32>(_e505);
    side = vec2<i32>(2i, 1i);
    let _e510 = unnamed_1.smokeMap[3i][0u];
    let _e513 = a_2;
    let _e514 = side;
    corner = (vec2<i32>(i32(_e510), 0i) + (_e513 * _e514));
    let _e517 = uv_3;
    let _e518 = a_2;
    f_2 = (_e517 - vec2<f32>(_e518));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e521 = n_3;
        if (_e521 < 4i) {
            let _e523 = n_3;
            let _e525 = n_3;
            smokeStep = vec2<i32>((_e523 & 1i), (_e525 >> u32(1i)));
            let _e529 = corner;
            let _e530 = smokeStep;
            let _e531 = side;
            texel_1 = (_e529 + (_e530 * _e531));
            let _e535 = smokeStep[0u];
            if (_e535 == 1i) {
                let _e538 = f_2[0u];
                local_22 = _e538;
            } else {
                let _e540 = f_2[0u];
                local_22 = (1f - _e540);
            }
            let _e542 = local_22;
            let _e544 = smokeStep[1u];
            if (_e544 == 1i) {
                let _e547 = f_2[1u];
                local_23 = _e547;
            } else {
                let _e549 = f_2[1u];
                local_23 = (1f - _e549);
            }
            let _e551 = local_23;
            share = (_e542 * _e551);
            let _e553 = share;
            let _e554 = texel_1;
            let _e555 = textureLoad(localLightDataTexture, _e554, 0i);
            let _e557 = smokeNear_1;
            smokeNear_1 = (_e557 + (_e555 * _e553));
            let _e559 = share;
            let _e560 = texel_1;
            let _e562 = textureLoad(localLightDataTexture, (_e560 + vec2<i32>(1i, 0i)), 0i);
            let _e564 = smokeFar_1;
            smokeFar_1 = (_e564 + (_e562 * _e559));
            continue;
        } else {
            break;
        }
        continuing {
            let _e566 = n_3;
            n_3 = (_e566 + 1i);
        }
    }
    let _e568 = smokeNear_1;
    param_42 = _e568;
    let _e569 = smokeFar_1;
    param_43 = _e569;
    let _e570 = at_1;
    param_44 = _e570;
    let _e571 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e571;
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
    var phi_2201_: bool;
    var phi_2208_: bool;
    var phi_2215_: bool;

    phi_2201_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e447 = (*layer)[1u];
        phi_2201_ = (_e447 <= 0f);
    }
    let _e450 = phi_2201_;
    phi_2208_ = _e450;
    if !(_e450) {
        let _e453 = (*map)[3u];
        phi_2208_ = (_e453 <= 0f);
    }
    let _e456 = phi_2208_;
    phi_2215_ = _e456;
    if !(_e456) {
        let _e459 = (*l_1)[1u];
        phi_2215_ = (_e459 <= 0.01f);
    }
    let _e462 = phi_2215_;
    if _e462 {
        return 1f;
    }
    let _e464 = (*p_7)[1u];
    let _e466 = (*layer)[0u];
    let _e469 = (*layer)[1u];
    h = max(((_e464 - _e466) / _e469), 0f);
    let _e472 = h;
    if (_e472 >= 1f) {
        return 1f;
    }
    let _e474 = (*p_7);
    let _e476 = (*l_1);
    let _e479 = (*layer)[0u];
    let _e481 = (*p_7)[1u];
    let _e484 = (*l_1)[1u];
    let _e488 = (*layer);
    let _e492 = (*map)[0u];
    at_2 = ((((_e474.xz + (_e476.xz * ((_e479 - _e481) / _e484))) - _e488.zw) * _e492) - vec2(0.5f));
    let _e496 = at_2;
    side_1 = abs(((_e496 / vec2(127.5f)) - vec2(1f)));
    let _e503 = side_1[0u];
    let _e505 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e503, _e505)));
    let _e510 = (*map)[2u];
    light_2 = _e510;
    let _e511 = inside;
    if (_e511 > 0f) {
        let _e513 = at_2;
        let _e516 = (*map)[1u];
        texel_2 = (vec2<i32>(_e513) + vec2<i32>(i32(_e516), 0i));
        let _e520 = at_2;
        f_3 = fract(_e520);
        let _e522 = texel_2;
        let _e523 = textureLoad(localLightDataTexture, _e522, 0i);
        let _e524 = texel_2;
        let _e526 = textureLoad(localLightDataTexture, (_e524 + vec2<i32>(1i, 0i)), 0i);
        let _e528 = f_3[0u];
        let _e531 = texel_2;
        let _e533 = textureLoad(localLightDataTexture, (_e531 + vec2<i32>(0i, 1i)), 0i);
        let _e534 = texel_2;
        let _e536 = textureLoad(localLightDataTexture, (_e534 + vec2<i32>(1i, 1i)), 0i);
        let _e538 = f_3[0u];
        let _e542 = f_3[1u];
        depth_1 = mix(mix(_e523, _e526, vec4(_e528)), mix(_e533, _e536, vec4(_e538)), vec4(_e542));
        let _e545 = h;
        part = i32((4f * _e545));
        let _e548 = light_2;
        let _e549 = part;
        let _e551 = depth_1[_e549];
        let _e552 = part;
        if (_e552 < 3i) {
            let _e554 = part;
            let _e557 = depth_1[(_e554 + 1i)];
            local_24 = _e557;
        } else {
            local_24 = 0f;
        }
        let _e558 = local_24;
        let _e559 = h;
        let _e565 = inside;
        light_2 = mix(_e548, exp(-(mix(_e551, _e558, fract((4f * _e559))))), _e565);
    }
    let _e567 = light_2;
    let _e569 = (*map)[3u];
    return mix(1f, _e567, _e569);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e435 = (*v_3);
    let _e436 = (*v_3);
    length2_ = dot(_e435, _e436);
    let _e438 = length2_;
    if (_e438 > 0.00000000000000000001f) {
        let _e440 = (*v_3);
        let _e441 = length2_;
        local_25 = (_e440 * inverseSqrt(_e441));
    } else {
        let _e444 = (*fallback);
        local_25 = _e444;
    }
    let _e445 = local_25;
    return _e445;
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
    var phi_2904_: bool;

    let _e473 = unnamed.sun;
    param_45 = _e473.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e475 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e475;
    let _e476 = world_1;
    param_47 = _e476;
    let _e477 = l_2;
    param_48 = _e477;
    let _e479 = unnamed_1.cloudLayer;
    param_49 = _e479;
    let _e481 = unnamed_1.cloudMap;
    param_50 = _e481;
    let _e482 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e482;
    let _e483 = world_1;
    let _e484 = smokeBall;
    let _e488 = smokeBall[3u];
    let _e489 = l_2;
    param_51 = ((_e483 + _e484.xyz) + (_e489 * _e488));
    let _e492 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e493 = clouds;
    clouds = (_e493 * _e492);
    let _e497 = unnamed.drawLayers[2u];
    if (_e497 > 0.5f) {
        let _e499 = clouds;
        return _e499;
    }
    phi_2904_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e503 = unnamed_1.cascadeView[3u];
        phi_2904_ = (_e503 < 0.5f);
    }
    let _e506 = phi_2904_;
    if _e506 {
        let _e508 = unnamed.drawLightProjection;
        let _e509 = world_1;
        let _e510 = surfaceNormal_1;
        let _e512 = (_e509 + (_e510 * 0.022f));
        shadowCoord = (_e508 * vec4<f32>(_e512.x, _e512.y, _e512.z, 1f)).xyz;
        let _e519 = shadowCoord;
        let _e523 = ((_e519.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e523.x;
        shadowCoord[1u] = _e523.y;
        let _e528 = entersSurface_u0028_();
        if _e528 {
            let _e530 = unnamed.drawLightProjection;
            let _e531 = world_1;
            let _e532 = shadowOffset;
            let _e533 = (_e531 + _e532);
            param_52 = (((_e530 * vec4<f32>(_e533.x, _e533.y, _e533.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e542 = visibility_u0028_vf3_u003b((&param_52));
            let _e543 = clouds;
            return (_e542 * _e543);
        }
        let _e545 = (*through);
        if (_e545 > 0f) {
            let _e547 = shadowCoord;
            let _e549 = unnamed.drawLightProjection;
            let _e550 = l_2;
            let _e551 = (*through);
            let _e552 = (_e550 * _e551);
            param_53 = (_e547 + ((_e549 * vec4<f32>(_e552.x, _e552.y, _e552.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e561 = visibility_u0028_vf3_u003b((&param_53));
            let _e562 = clouds;
            return (_e561 * _e562);
        }
        let _e564 = shadowCoord;
        param_54 = _e564;
        let _e565 = visibility_u0028_vf3_u003b((&param_54));
        let _e566 = clouds;
        return (_e565 * _e566);
    }
    let _e568 = (*n_4);
    let _e569 = l_2;
    if (dot(_e568, _e569) < 0f) {
        let _e572 = (*n_4);
        local_26 = -(_e572);
    } else {
        let _e574 = (*n_4);
        local_26 = _e574;
    }
    let _e575 = local_26;
    b_1 = _e575;
    let _e576 = entersSurface_u0028_();
    lightEnters_1 = _e576;
    let _e577 = lightEnters_1;
    if _e577 {
        let _e578 = world_1;
        let _e579 = shadowOffset;
        param_55 = (_e578 + _e579);
        let _e581 = l_2;
        param_56 = _e581;
        let _e582 = (*dpdx_3);
        param_57 = _e582;
        let _e583 = (*dpdy_3);
        param_58 = _e583;
        let _e584 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e585 = clouds;
        return (_e584 * _e585);
    }
    let _e587 = (*through);
    if (_e587 > 0f) {
        let _e589 = world_1;
        let _e590 = l_2;
        let _e591 = (*through);
        param_59 = (_e589 + (_e590 * _e591));
        let _e594 = b_1;
        param_60 = _e594;
        let _e595 = (*dpdx_3);
        param_61 = _e595;
        let _e596 = (*dpdy_3);
        param_62 = _e596;
        let _e597 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e598 = clouds;
        return (_e597 * _e598);
    }
    let _e600 = world_1;
    param_63 = _e600;
    let _e601 = b_1;
    param_64 = _e601;
    let _e602 = (*dpdx_3);
    param_65 = _e602;
    let _e603 = (*dpdy_3);
    param_66 = _e603;
    let _e604 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e604;
    let _e605 = mapped;
    if (_e605 > 0f) {
        let _e607 = mapped;
        let _e608 = world_1;
        param_67 = _e608;
        let _e609 = b_1;
        param_68 = _e609;
        let _e610 = l_2;
        param_69 = _e610;
        let _e611 = (*dpdx_3);
        param_70 = _e611;
        let _e612 = (*dpdy_3);
        param_71 = _e612;
        let _e613 = (*depthSlope_1);
        param_72 = _e613;
        let _e614 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e616 = clouds;
        local_27 = ((_e607 * _e614) * _e616);
    } else {
        local_27 = 0f;
    }
    let _e618 = local_27;
    return _e618;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e432 = (*c_2);
    (*c_2) = clamp(_e432, vec3(0f), vec3(1f));
    let _e436 = (*c_2);
    let _e441 = (*c_2);
    let _e443 = (*c_2);
    return select(((pow(_e436, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e441 * 12.92f), (_e443 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e435 = unnamed_1.bakedLight[0i];
    let _e438 = (*x);
    let _e439 = (*y);
    let _e442 = textureLoad(environmentMapTexture, (vec2<i32>(_e435.xy) + vec2<i32>(_e438, _e439)), 0i);
    return _e442;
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
    var phi_5273_: bool;
    var phi_5280_: bool;

    let _e454 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e454.xyz);
    phi_5273_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e461 = unnamed_1.bakedLight[0i][2u];
        phi_5273_ = (_e461 < 0.5f);
    }
    let _e464 = phi_5273_;
    phi_5280_ = _e464;
    if !(_e464) {
        let _e467 = count_2[0u];
        phi_5280_ = (_e467 < 1i);
    }
    let _e470 = phi_5280_;
    if _e470 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e471 = world_1;
    let _e474 = unnamed_1.bakedLight[1i];
    let _e479 = unnamed_1.bakedLight[2i];
    cell = ((_e471 - _e474.xyz) / _e479.xyz);
    let _e482 = count_2;
    last = vec3<f32>((_e482 - vec3(1i)));
    let _e486 = cell;
    let _e488 = cell;
    let _e489 = last;
    beyond = max(-(_e486), (_e488 - _e489));
    let _e493 = beyond[0u];
    let _e495 = beyond[1u];
    let _e497 = beyond[2u];
    if (max(_e493, max(_e495, _e497)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e501 = cell;
    let _e505 = last;
    at_3 = vec3<i32>(clamp(floor((_e501 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e505));
    let _e511 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e511) / 8i);
    let _e515 = at_3[2u];
    let _e517 = count_2[1u];
    let _e520 = at_3[1u];
    let _e523 = count_2[0u];
    let _e526 = at_3[0u];
    index = ((((_e515 * _e517) + _e520) * _e523) + _e526);
    let _e528 = index;
    let _e529 = columns;
    x_1 = ((_e528 - (i32(floor((f32(_e528) / f32(_e529)))) * _e529)) * 8i);
    let _e541 = unnamed_1.bakedLight[1i][3u];
    let _e543 = index;
    let _e544 = columns;
    y_1 = (i32(_e541) + ((_e543 / _e544) * 9i));
    let _e548 = x_1;
    param_73 = (_e548 + 3i);
    let _e550 = y_1;
    param_74 = _e550;
    let _e551 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e551.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e554 = (*n_5);
    across = vec4<f32>(1f, _e554.x, _e554.y, _e554.z);
    let _e559 = x_1;
    param_75 = _e559;
    let _e560 = y_1;
    param_76 = _e560;
    let _e561 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e562 = across;
    let _e564 = x_1;
    param_77 = (_e564 + 1i);
    let _e566 = y_1;
    param_78 = _e566;
    let _e567 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e568 = across;
    let _e570 = x_1;
    param_79 = (_e570 + 2i);
    let _e572 = y_1;
    param_80 = _e572;
    let _e573 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e574 = across;
    light_3 = vec3<f32>(dot(_e561, _e562), dot(_e567, _e568), dot(_e573, _e574));
    let _e577 = light_3;
    let _e581 = unnamed_1.skyLight[1i];
    let _e586 = unnamed.sun[3u];
    param_81 = ((max(_e577, vec3<f32>(0f, 0f, 0f)) * _e581.xyz) * _e586);
    let _e588 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e588;
}

fn debugDraw_u0028_() -> i32 {
    let _e432 = surfaceMode[2u];
    return i32(_e432);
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
    let _e446 = (*view);
    if (_e446 == 1i) {
        let _e448 = (*base);
        param_82 = _e448;
        let _e449 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e449;
    } else {
        let _e450 = (*view);
        if (_e450 == 2i) {
            let _e452 = (*n_6);
            c_3 = clamp(((_e452 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e459 = (*view);
            if (_e459 == 3i) {
                let _e461 = (*roughness);
                c_3 = vec3(_e461);
            } else {
                let _e463 = (*view);
                if (_e463 == 4i) {
                    let _e465 = world_1;
                    let _e467 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e465, _e467.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e476 = (*view);
                    if (_e476 == 5i) {
                        let _e478 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e478 + 1i)) * 10368889u) & 16777215u);
                        let _e483 = id;
                        let _e487 = id;
                        let _e492 = id;
                        c_3 = (vec3<f32>(f32((_e483 >> u32(16i))), f32(((_e487 >> u32(8i)) & 255u)), f32((_e492 & 255u))) / vec3(255f));
                    } else {
                        let _e498 = (*view);
                        if (_e498 == 6i) {
                            let _e500 = (*direct);
                            param_83 = _e500;
                            let _e501 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e501;
                        } else {
                            let _e502 = (*view);
                            if (_e502 == 7i) {
                                let _e504 = (*indirect);
                                param_84 = _e504;
                                let _e505 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e505;
                            } else {
                                let _e506 = (*view);
                                if (_e506 == 8i) {
                                    let _e508 = (*reflection);
                                    param_85 = _e508;
                                    let _e509 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e509;
                                } else {
                                    let _e510 = (*view);
                                    if (_e510 == 9i) {
                                        let _e512 = (*shadow);
                                        c_3 = vec3(_e512);
                                    } else {
                                        let _e514 = (*view);
                                        if (_e514 == 12i) {
                                            let _e516 = (*n_6);
                                            param_86 = _e516;
                                            let _e517 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e517;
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
    let _e518 = c_3;
    return vec4<f32>(_e518.x, _e518.y, _e518.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e436 = unnamed.sun[3u];
    let _e437 = (*c_4);
    (*c_4) = (_e437 * _e436);
    let _e439 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e439 - vec3(0.68f)));
    let _e443 = (*c_4);
    let _e445 = toe;
    let _e447 = toe;
    (*c_4) = (min(_e443, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e445 * 0.34f) / (_e447 + vec3(0.34f))));
    let _e452 = (*c_4);
    (*c_4) = (((_e452 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e458 = (*c_4);
    let _e461 = (*c_4);
    (*c_4) = mix(vec3(dot(_e458, vec3<f32>(0.24f, 0.67f, 0.09f))), _e461, vec3(1.11f));
    let _e465 = (*c_4)[2u];
    let _e469 = (*c_4);
    (*c_4) = (_e469 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e465))));
    let _e471 = (*c_4);
    let _e472 = (*ndc_1);
    let _e473 = (*ndc_1);
    return (_e471 * (1f - (0.105f * dot(_e472, _e473))));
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

    let _e444 = (*dir)[1u];
    up = max(_e444, 0f);
    let _e447 = unnamed.fog;
    let _e449 = up;
    c_5 = mix(_e447.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e449)));
    let _e453 = c_5;
    let _e454 = up;
    c_5 = mix(_e453, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e454)));
    let _e458 = (*light_4);
    halo = pow(_e458, 9f);
    let _e460 = halo;
    let _e462 = c_5;
    c_5 = (_e462 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e460));
    let _e464 = (*dir);
    let _e466 = up;
    let _e472 = unnamed.camera[3u];
    st = ((_e464.xz * (1.65f / (_e466 + 0.085f))) + vec2<f32>((_e472 * 0.009f), 0f));
    let _e476 = st;
    param_87 = _e476;
    let _e477 = noise2_u0028_vf2_u003b((&param_87));
    let _e479 = st;
    param_88 = (_e479 * 2.15f);
    let _e481 = noise2_u0028_vf2_u003b((&param_88));
    let _e484 = st;
    param_89 = (_e484 * 5.2f);
    let _e486 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e477) + (0.29f * _e481)) + (0.16f * _e486));
    let _e489 = cloud;
    let _e491 = up;
    cover = (smoothstep(0.48f, 0.72f, _e489) * smoothstep(0.015f, 0.19f, _e491));
    let _e494 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e494)));
    let _e498 = c_5;
    let _e499 = cloudTint;
    let _e500 = halo;
    let _e503 = cover;
    c_5 = mix(_e498, (_e499 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e500)), vec3((_e503 * 0.85f)));
    let _e507 = (*light_4);
    let _e510 = (*light_4);
    let _e515 = c_5;
    c_5 = (_e515 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e507, 74f) * 0.55f) + (0.62f * pow(_e510, 580f)))));
    let _e517 = c_5;
    let _e518 = (*light_4);
    return (_e517 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e518)));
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

    let _e440 = screenPosition[3u];
    reach_1 = _e440;
    let _e441 = reach_1;
    if (_e441 <= 0f) {
        return 1f;
    }
    let _e443 = screenPosition;
    let _e446 = screenPosition[2u];
    ndc_2 = (_e443.xy / vec2(_e446));
    let _e449 = ndc_2;
    uv_4 = ((_e449 * 0.5f) + vec2(0.5f));
    let _e454 = uv_4[1u];
    uv_4[1u] = (1f - _e454);
    let _e457 = uv_4;
    let _e458 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e457, 0f);
    d_15 = _e458.x;
    let _e460 = d_15;
    if (_e460 <= 0f) {
        return 1f;
    }
    let _e463 = unnamed_1.cameraInverse;
    let _e464 = ndc_2;
    let _e465 = d_15;
    hit_1 = (_e463 * vec4<f32>(_e464.x, _e464.y, _e465, 1f));
    let _e471 = hit_1[3u];
    let _e472 = hit_1;
    let _e475 = (_e472.xyz / vec3(_e471));
    hit_1[0u] = _e475.x;
    hit_1[1u] = _e475.y;
    hit_1[2u] = _e475.z;
    let _e482 = hit_1;
    let _e484 = world_1;
    behind = (_e482.xyz - _e484);
    let _e486 = behind;
    let _e487 = world_1;
    let _e489 = unnamed.camera;
    if (dot(_e486, (_e487 - _e489.xyz)) > 0f) {
        let _e494 = behind;
        local_28 = length(_e494);
    } else {
        local_28 = 0f;
    }
    let _e496 = local_28;
    gap_2 = _e496;
    let _e497 = reach_1;
    let _e498 = gap_2;
    return smoothstep(0f, _e497, _e498);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e432 = surfaceMode[3u];
    return i32(_e432);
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

    let _e442 = unnamed.fog[3u];
    if (_e442 <= 0f) {
        let _e444 = (*c_6);
        return _e444;
    }
    let _e445 = world_1;
    let _e447 = unnamed.camera;
    path = (_e445 - _e447.xyz);
    let _e450 = path;
    dist = length(_e450);
    let _e452 = path;
    let _e453 = dist;
    let _e458 = unnamed.sun;
    light_5 = max(0f, dot((_e452 / vec3(max(_e453, 0.001f))), _e458.xyz));
    let _e464 = unnamed.fog[3u];
    let _e466 = dist;
    let _e471 = world_1[1u];
    air = (1f - exp(((-(_e464) * max(0f, (_e466 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e471 * 0.05f)), 0f, 1f))))));
    let _e480 = light_5;
    param_90 = _e480;
    let _e481 = hazeColor_u0028_f1_u003b((&param_90));
    let _e482 = light_5;
    param_91 = _e482;
    let _e483 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e481 + _e483);
    let _e485 = (*c_6);
    let _e486 = airColor;
    param_92 = _e486;
    let _e487 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e488 = air;
    return mix(_e485, _e487, vec3(_e488));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e437 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e437);
    let _e439 = side_2;
    let _e441 = (*at_4);
    (*at_4) = (_e441 & vec2((_e439 - 1i)));
    let _e444 = (*layer_1);
    let _e445 = side_2;
    let _e451 = (*at_4)[0u];
    let _e456 = (*at_4)[1u];
    let _e458 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e444 * (_e445 >> u32(2i)))) + (_e451 >> u32(2i))), _e456), 0i);
    let _e460 = (*at_4)[0u];
    let _e461 = (_e460 & 3i);
    return select(select(select(_e458[0i], _e458[1i], (1i == _e461)), _e458[2i], (2i == _e461)), _e458[3i], (3i == _e461));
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
    var phi_3280_: bool;

    let _e452 = (*layer_2);
    if (_e452 == 0i) {
        let _e457 = unnamed_1.rainMap[2i][2u];
        local_29 = _e457;
    } else {
        let _e461 = unnamed_1.rainMap[2i][3u];
        local_29 = _e461;
    }
    let _e462 = local_29;
    if (_e462 < 0.5f) {
        return 0f;
    }
    let _e464 = (*layer_2);
    let _e467 = unnamed_1.rainMap[_e464];
    window = _e467;
    let _e468 = (*p_8);
    let _e470 = window;
    let _e473 = (*p_8)[1u];
    let _e479 = unnamed_1.rainMap[2i][0u];
    let _e482 = (*n_7);
    at_5 = ((((_e468.xz + (_e470.zw * _e473)) / vec2(_e479)) + (_e482.xz * 1.5f)) - vec2(0.5f));
    let _e489 = (*p_8)[1u];
    let _e493 = unnamed_1.rainMap[2i][0u];
    let _e496 = (*n_7)[1u];
    height = (_e489 + ((1.5f * _e493) * _e496));
    let _e499 = at_5;
    first = floor(_e499);
    let _e501 = first;
    let _e502 = window;
    inside_1 = (_e501 - _e502.xy);
    let _e505 = inside_1;
    let _e507 = any((_e505 < vec2<f32>(0f, 0f)));
    phi_3280_ = _e507;
    if !(_e507) {
        let _e509 = inside_1;
        let _e513 = unnamed_1.rainMap[2i][1u];
        phi_3280_ = any((_e509 >= vec2((_e513 - 1f))));
    }
    let _e519 = phi_3280_;
    if _e519 {
        return 0f;
    }
    let _e520 = first;
    texel_3 = vec2<i32>(_e520);
    let _e522 = at_5;
    let _e523 = first;
    f_4 = (_e522 - _e523);
    let _e525 = texel_3;
    param_93 = _e525;
    let _e526 = (*layer_2);
    param_94 = _e526;
    let _e527 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e528 = texel_3;
    param_95 = (_e528 + vec2<i32>(1i, 0i));
    let _e530 = (*layer_2);
    param_96 = _e530;
    let _e531 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e532 = texel_3;
    param_97 = (_e532 + vec2<i32>(0i, 1i));
    let _e534 = (*layer_2);
    param_98 = _e534;
    let _e535 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e536 = texel_3;
    param_99 = (_e536 + vec2<i32>(1i, 1i));
    let _e538 = (*layer_2);
    param_100 = _e538;
    let _e539 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e527, _e531, _e535, _e539);
    let _e541 = above;
    let _e542 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e541 > vec4(_e542)));
    let _e547 = covered[0u];
    let _e549 = covered[1u];
    let _e551 = f_4[0u];
    let _e554 = covered[2u];
    let _e556 = covered[3u];
    let _e558 = f_4[0u];
    let _e561 = f_4[1u];
    return mix(mix(_e547, _e549, _e551), mix(_e554, _e556, _e558), _e561);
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

    let _e445 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e445);
    let _e449 = unnamed_1.weatherData[2i];
    let _e454 = unnamed_1.weatherData[3i][3u];
    slant = (_e449.xy / vec2(max(_e454, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e458 = i_2;
        if (_e458 < 8i) {
            let _e460 = i_2;
            let _e461 = count_3;
            if (_e460 >= _e461) {
                break;
            }
            let _e463 = i_2;
            let _e468 = unnamed_1.weatherData[(4i + (2i * _e463))];
            lo_1 = _e468.xyz;
            let _e470 = i_2;
            let _e475 = unnamed_1.weatherData[(5i + (2i * _e470))];
            hi_1 = _e475.xyz;
            let _e478 = lo_1[1u];
            let _e480 = (*p_9)[1u];
            h_1 = (_e478 - _e480);
            let _e482 = h_1;
            if (_e482 < 0f) {
                continue;
            }
            let _e484 = (*p_9);
            let _e486 = slant;
            let _e487 = h_1;
            q_14 = (_e484.xz - (_e486 * _e487));
            let _e491 = q_14[0u];
            let _e493 = lo_1[0u];
            let _e496 = hi_1[0u];
            let _e498 = q_14[0u];
            let _e502 = q_14[1u];
            let _e504 = lo_1[2u];
            let _e507 = hi_1[2u];
            let _e509 = q_14[1u];
            inside_2 = min(min((_e491 - _e493), (_e496 - _e498)), min((_e502 - _e504), (_e507 - _e509)));
            let _e513 = h_1;
            edge_1 = (0.08f + (0.03f * _e513));
            let _e516 = cover_1;
            let _e517 = edge_1;
            let _e519 = edge_1;
            let _e520 = inside_2;
            cover_1 = max(_e516, smoothstep(-(_e517), _e519, _e520));
            continue;
        } else {
            break;
        }
        continuing {
            let _e523 = i_2;
            i_2 = (_e523 + 1i);
        }
    }
    let _e525 = cover_1;
    return _e525;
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

    let _e447 = unnamed_1.weatherData[1i][2u];
    flash = _e447;
    let _e448 = flash;
    if (NO_WEATHER || (_e448 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e451 = world_1;
    param_101 = _e451;
    let _e452 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e453 = surfaceNormal_1;
    param_102 = _e453;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e454 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e455 = world_1;
    param_104 = _e455;
    param_105 = _e454;
    param_106 = 0i;
    let _e456 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e452, _e456);
    let _e458 = cover_2;
    open = (1f - (0.75f * _e458));
    let _e461 = flash;
    let _e462 = open;
    let _e466 = unnamed_1.weatherData[3i];
    let _e469 = (*base_1);
    let _e471 = (*metallic);
    let _e474 = (*ao);
    let _e477 = (*n_8)[1u];
    return (((((_e466.xyz * (_e461 * _e462)) * _e469) * (1f - _e471)) * _e474) * (0.35f + (0.65f * max(_e477, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e433 = (*uv_5);
    let _e434 = (*pitch);
    let _e439 = (*pitch);
    return ((vec2(1f) + (_e433 * (_e434 - 2f))) / vec2(_e439));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4332_: bool;

    let _e433 = (*ray);
    a_3 = abs(_e433);
    let _e436 = a_3[0u];
    let _e438 = a_3[1u];
    let _e439 = (_e436 >= _e438);
    phi_4332_ = _e439;
    if _e439 {
        let _e441 = a_3[0u];
        let _e443 = a_3[2u];
        phi_4332_ = (_e441 >= _e443);
    }
    let _e446 = phi_4332_;
    if _e446 {
        let _e448 = (*ray)[0u];
        return select(1i, 0i, (_e448 >= 0f));
    }
    let _e452 = a_3[1u];
    let _e454 = a_3[2u];
    if (_e452 >= _e454) {
        let _e457 = (*ray)[1u];
        return select(3i, 2i, (_e457 >= 0f));
    }
    let _e461 = (*ray)[2u];
    return select(5i, 4i, (_e461 >= 0f));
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

    let _e441 = (*d_16);
    param_107 = _e441;
    let _e442 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e442;
    let _e443 = face;
    if (_e443 < 2i) {
        let _e445 = face;
        if (_e445 == 0i) {
            let _e448 = (*d_16)[2u];
            local_30 = -(_e448);
        } else {
            let _e451 = (*d_16)[2u];
            local_30 = _e451;
        }
        let _e452 = local_30;
        let _e454 = (*d_16)[1u];
        let _e458 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e452, -(_e454)) / vec2(abs(_e458)));
    } else {
        let _e462 = face;
        if (_e462 < 4i) {
            let _e465 = (*d_16)[0u];
            let _e466 = face;
            if (_e466 == 2i) {
                let _e469 = (*d_16)[2u];
                local_31 = _e469;
            } else {
                let _e471 = (*d_16)[2u];
                local_31 = -(_e471);
            }
            let _e473 = local_31;
            let _e476 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e465, _e473) / vec2(abs(_e476)));
        } else {
            let _e480 = face;
            if (_e480 == 4i) {
                let _e483 = (*d_16)[0u];
                local_32 = _e483;
            } else {
                let _e485 = (*d_16)[0u];
                local_32 = -(_e485);
            }
            let _e487 = local_32;
            let _e489 = (*d_16)[1u];
            let _e493 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e487, -(_e489)) / vec2(abs(_e493)));
        }
    }
    let _e497 = face;
    let _e500 = st_1;
    param_108 = ((_e500 * 0.5f) + vec2(0.5f));
    let _e504 = (*pitch_1);
    param_109 = _e504;
    let _e505 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e497), 0f) + _e505);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, d_17: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_3: f32;
    var firstRow: f32;
    var i_3: i32;
    var at_6: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e441 = (*area_1)[2u];
    side_3 = _e441;
    firstRow = 0f;
    i_3 = 0i;
    loop {
        let _e442 = i_3;
        let _e443 = (*level);
        if (_e442 < _e443) {
            let _e445 = side_3;
            let _e447 = firstRow;
            firstRow = (_e447 + (_e445 + 2f));
            let _e449 = side_3;
            side_3 = max((0.5f * _e449), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e452 = i_3;
            i_3 = (_e452 + 1i);
        }
    }
    let _e454 = side_3;
    let _e456 = (*d_17);
    param_110 = _e456;
    param_111 = (_e454 + 2f);
    let _e457 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    let _e458 = side_3;
    at_6 = (_e457 * (_e458 + 2f));
    let _e461 = (*area_1);
    let _e464 = at_6[0u];
    let _e466 = at_6[1u];
    let _e467 = firstRow;
    let _e471 = textureDimensions(environmentMapTexture, 0i);
    let _e475 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e461.xy + vec2<f32>(_e464, (_e466 + _e467))) / vec2<f32>(vec2<i32>(_e471))), 0f);
    return _e475;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_2: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_4: f32;
    var firstRow_1: f32;
    var at_7: vec2<f32>;

    let _e438 = (*area_2)[2u];
    let _e439 = (*level_1);
    side_4 = (_e438 * exp2(-(f32(_e439))));
    let _e445 = (*area_2)[2u];
    let _e446 = side_4;
    let _e448 = (*level_1);
    firstRow_1 = (2f * ((_e445 - _e446) + f32(_e448)));
    let _e452 = (*spot);
    let _e459 = side_4;
    at_7 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e452) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e459) + vec2(1f));
    let _e463 = (*area_2);
    let _e466 = at_7[0u];
    let _e468 = at_7[1u];
    let _e469 = firstRow_1;
    let _e473 = textureDimensions(environmentMapTexture, 0i);
    let _e477 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e463.xy + vec2<f32>(_e466, (_e468 + _e469))) / vec2<f32>(vec2<i32>(_e473))), 0f);
    return _e477;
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
    var phi_7894_: bool;
    var phi_8442_: bool;
    var phi_8546_: bool;
    var phi_8577_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e530 = liveSum;
        return _e530;
    }
    let _e534 = unnamed_1.liveProbes[0i][0u];
    count_4 = i32(_e534);
    i_4 = 0i;
    loop {
        let _e536 = i_4;
        if (_e536 < 4i) {
            let _e538 = i_4;
            let _e539 = count_4;
            let _e540 = (_e538 >= _e539);
            phi_7894_ = _e540;
            if !(_e540) {
                let _e543 = liveSum[3u];
                phi_7894_ = (_e543 >= 1f);
            }
            let _e546 = phi_7894_;
            if _e546 {
                break;
            }
            let _e547 = i_4;
            let _e552 = unnamed_1.liveProbes[(1i + (3i * _e547))];
            shape = _e552;
            let _e553 = i_4;
            let _e558 = unnamed_1.liveProbes[(2i + (3i * _e553))];
            size_2 = _e558;
            let _e559 = i_4;
            let _e564 = unnamed_1.liveProbes[(3i + (3i * _e559))];
            area_3 = _e564;
            let _e565 = size_2;
            let _e567 = world_1;
            let _e568 = shape;
            inside_3 = (_e565.xyz - abs((_e567 - _e568.xyz)));
            let _e574 = inside_3[0u];
            let _e576 = inside_3[2u];
            margin = min(_e574, _e576);
            let _e579 = area_3[3u];
            if (_e579 < 0.5f) {
                let _e581 = margin;
                let _e583 = inside_3[1u];
                margin = min(_e581, _e583);
            }
            let _e585 = margin;
            let _e587 = inside_3[1u];
            if (min(_e585, _e587) <= 0f) {
                continue;
            }
            let _e591 = shape[3u];
            if (_e591 > 0f) {
                let _e593 = margin;
                let _e595 = shape[3u];
                local_33 = min((_e593 / _e595), 1f);
            } else {
                local_33 = 1f;
            }
            let _e598 = local_33;
            let _e600 = liveSum[3u];
            w = min(_e598, (1f - _e600));
            let _e604 = area_3[3u];
            if (_e604 > 0.5f) {
                let _e607 = (*n_9)[1u];
                let _e609 = w;
                w = (_e609 * smoothstep(0.9f, 0.97f, _e607));
                let _e611 = w;
                if (_e611 <= 0f) {
                    continue;
                }
                let _e615 = unnamed_1.liveProbes[15i];
                let _e616 = world_1;
                eyeDepth = dot(_e615, vec4<f32>(_e616.x, _e616.y, _e616.z, 1f));
                let _e623 = unnamed.camera;
                let _e625 = world_1;
                eyeDistance = distance(_e623.xyz, _e625);
                rayRun = 0f;
                let _e629 = unnamed_1.liveProbes[13i];
                let _e630 = world_1;
                let _e638 = unnamed_1.liveProbes[14i];
                let _e639 = world_1;
                let _e646 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e629, vec4<f32>(_e630.x, _e630.y, _e630.z, 1f)), dot(_e638, vec4<f32>(_e639.x, _e639.y, _e639.z, 1f))) / vec2(_e646));
                k_2 = 0i;
                loop {
                    let _e649 = k_2;
                    if (_e649 < 2i) {
                        let _e651 = eyeDistance;
                        let _e652 = area_3;
                        param_112 = _e652;
                        let _e653 = spot_1;
                        param_113 = _e653;
                        param_114 = 0i;
                        let _e654 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
                        let _e656 = eyeDepth;
                        rayRun = clamp((_e651 * ((1f / max((_e654.w * _e656), 0.0001f)) - 1f)), 0f, 500f);
                        let _e663 = world_1;
                        let _e664 = rayRun;
                        let _e665 = (*r);
                        let _e667 = (_e663 + (_e665 * _e664));
                        seenAt = vec4<f32>(_e667.x, _e667.y, _e667.z, 1f);
                        let _e673 = world_1[1u];
                        let _e676 = seenAt[1u];
                        seenAt[1u] = ((2f * _e673) - _e676);
                        let _e681 = unnamed_1.liveProbes[13i];
                        let _e682 = seenAt;
                        let _e686 = unnamed_1.liveProbes[14i];
                        let _e687 = seenAt;
                        let _e692 = unnamed_1.liveProbes[15i];
                        let _e693 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e681, _e682), dot(_e686, _e687)) / vec2(max(dot(_e692, _e693), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e698 = k_2;
                        k_2 = (_e698 + 1i);
                    }
                }
                let _e701 = area_3[2u];
                let _e703 = (*roughness_1);
                let _e704 = (*roughness_1);
                let _e709 = rayRun;
                let _e711 = eyeDistance;
                let _e712 = rayRun;
                let _e717 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e701) * max(((_e703 * _e704) - 0.002025f), 0f)) * _e709) / (_e711 + _e712)) * length(_e717.xyz)) / 1.8f);
                let _e722 = spread;
                if (_e722 < 1f) {
                    let _e724 = spread;
                    let _e725 = spread;
                    local_34 = (_e724 * _e725);
                } else {
                    let _e727 = spread;
                    let _e731 = area_3[2u];
                    local_34 = min((1f + log2(_e727)), (log2(_e731) - 3f));
                }
                let _e735 = local_34;
                level_2 = _e735;
                let _e736 = level_2;
                if (_e736 > 1f) {
                    let _e738 = level_2;
                    let _e740 = level_2;
                    level_2 = (floor(_e738) + ((exp2((2f * fract(_e740))) - 1f) / 3f));
                }
                let _e747 = level_2;
                let _e750 = area_3;
                param_115 = _e750;
                let _e751 = spot_1;
                param_116 = _e751;
                param_117 = i32(floor(_e747));
                let _e752 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_115), (&param_116), (&param_117));
                let _e754 = level_2;
                let _e757 = area_3;
                param_118 = _e757;
                let _e758 = spot_1;
                param_119 = _e758;
                param_120 = i32(ceil(_e754));
                let _e759 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_118), (&param_119), (&param_120));
                let _e761 = level_2;
                light_6 = mix(_e752.xyz, _e759.xyz, vec3(fract(_e761)));
                let _e765 = light_6;
                let _e767 = size_2[3u];
                let _e768 = (_e765 * _e767);
                let _e773 = w;
                let _e775 = liveSum;
                liveSum = (_e775 + (vec4<f32>(_e768.x, _e768.y, _e768.z, 1f) * _e773));
                let _e777 = w;
                let _e778 = mirrorShare;
                mirrorShare = (_e778 + _e777);
                continue;
            }
            let _e780 = world_1;
            let _e781 = shape;
            from_ = (_e780 - _e781.xyz);
            let _e784 = from_;
            let _e785 = (*n_9);
            let _e786 = from_;
            start_1 = (_e784 + (_e785 * (0.02f + (0.01f * length(_e786)))));
            let _e792 = start_1;
            away_1 = length(_e792);
            let _e794 = start_1;
            let _e795 = away_1;
            side_5 = (_e794 / vec3(_e795));
            let _e798 = (*r);
            let _e799 = (*r);
            let _e800 = side_5;
            let _e802 = side_5;
            across_1 = (_e798 - (_e802 * dot(_e799, _e800)));
            let _e805 = across_1;
            rayBend = length(_e805);
            let _e807 = rayBend;
            let _e808 = (*r);
            let _e809 = side_5;
            rayArc = atan2(_e807, dot(_e808, _e809));
            let _e812 = rayBend;
            let _e814 = across_1;
            across_1 = (_e814 / vec3(max(_e812, 0.0001f)));
            let _e817 = away_1;
            let _e818 = area_3;
            param_121 = _e818;
            let _e819 = side_5;
            param_122 = _e819;
            param_123 = 0i;
            let _e820 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_121), (&param_122), (&param_123));
            open_1 = ((_e817 * _e820.w) < 1.04f);
            let _e824 = open_1;
            rayHidden = !(_e824);
            last_1 = 0f;
            hit_2 = -1f;
            let _e827 = area_3[2u];
            texel_4 = (3f / _e827);
            edge_2 = 0f;
            gap_3 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e829 = (*r);
            at_8 = _e829;
            angle = 0f;
            stride = 0.0125f;
            k_3 = 0i;
            loop {
                let _e830 = k_3;
                if (_e830 < 56i) {
                    let _e832 = last_1;
                    let _e833 = rayArc;
                    if (_e832 >= _e833) {
                        break;
                    }
                    let _e835 = last_1;
                    let _e836 = stride;
                    let _e837 = rayArc;
                    let _e838 = last_1;
                    let _e840 = k_3;
                    let _e846 = rayArc;
                    angle = min((_e835 + max(_e836, ((_e837 - _e838) / f32((56i - _e840))))), _e846);
                    let _e848 = angle;
                    let _e850 = side_5;
                    let _e852 = angle;
                    let _e854 = across_1;
                    d_18 = ((_e850 * cos(_e848)) + (_e854 * sin(_e852)));
                    let _e857 = away_1;
                    let _e858 = rayBend;
                    let _e860 = rayArc;
                    let _e861 = angle;
                    rayFar = ((_e857 * _e858) / max(sin((_e860 - _e861)), 0.00001f));
                    let _e866 = rayFar;
                    let _e867 = area_3;
                    param_124 = _e867;
                    let _e868 = d_18;
                    param_125 = _e868;
                    param_126 = 0i;
                    let _e869 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_124), (&param_125), (&param_126));
                    reach_2 = (_e866 * _e869.w);
                    let _e872 = reach_2;
                    if (_e872 > 1.02f) {
                        local_35 = 0.036f;
                    } else {
                        let _e874 = reach_2;
                        local_35 = clamp((0.36f * (1f - _e874)), 0.0125f, 0.0714f);
                    }
                    let _e878 = local_35;
                    stride = _e878;
                    let _e879 = reach_2;
                    if (_e879 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e881 = d_18;
                        at_8 = _e881;
                    } else {
                        let _e882 = open_1;
                        if _e882 {
                            let _e883 = last_1;
                            lo_2 = _e883;
                            let _e884 = angle;
                            hi_2 = _e884;
                            b_2 = 0i;
                            loop {
                                let _e885 = b_2;
                                if (_e885 < 5i) {
                                    let _e887 = lo_2;
                                    let _e888 = hi_2;
                                    mid = (0.5f * (_e887 + _e888));
                                    let _e891 = mid;
                                    let _e893 = side_5;
                                    let _e895 = mid;
                                    let _e897 = across_1;
                                    d_18 = ((_e893 * cos(_e891)) + (_e897 * sin(_e895)));
                                    let _e900 = away_1;
                                    let _e901 = rayBend;
                                    let _e903 = area_3;
                                    param_127 = _e903;
                                    let _e904 = d_18;
                                    param_128 = _e904;
                                    param_129 = 0i;
                                    let _e905 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_127), (&param_128), (&param_129));
                                    let _e908 = rayArc;
                                    let _e909 = mid;
                                    if (((_e900 * _e901) * _e905.w) > sin((_e908 - _e909))) {
                                        let _e913 = mid;
                                        hi_2 = _e913;
                                    } else {
                                        let _e914 = mid;
                                        lo_2 = _e914;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e915 = b_2;
                                    b_2 = (_e915 + 1i);
                                }
                            }
                            let _e917 = hi_2;
                            let _e918 = texel_4;
                            let _e921 = side_5;
                            let _e923 = hi_2;
                            let _e924 = texel_4;
                            let _e927 = across_1;
                            let _e930 = area_3;
                            param_130 = _e930;
                            param_131 = ((_e921 * cos((_e917 + _e918))) + (_e927 * sin((_e923 + _e924))));
                            param_132 = 0i;
                            let _e931 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_130), (&param_131), (&param_132));
                            beyond_1 = _e931.w;
                            let _e933 = away_1;
                            let _e934 = hi_2;
                            let _e937 = rayArc;
                            let _e938 = hi_2;
                            rayRun_1 = ((_e933 * sin(_e934)) / max(sin((_e937 - _e938)), 0.00001f));
                            let _e943 = hi_2;
                            let _e944 = texel_4;
                            let _e947 = side_5;
                            let _e949 = hi_2;
                            let _e950 = texel_4;
                            let _e953 = across_1;
                            at_8 = ((_e947 * cos((_e943 - _e944))) + (_e953 * sin((_e949 - _e950))));
                            let _e956 = area_3;
                            param_133 = _e956;
                            let _e957 = at_8;
                            param_134 = _e957;
                            param_135 = 0i;
                            let _e958 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
                            before_1 = _e958.w;
                            let _e960 = before_1;
                            let _e961 = beyond_1;
                            jump = (_e960 <= (0.85f * _e961));
                            let _e964 = jump;
                            let _e965 = !(_e964);
                            phi_8442_ = _e965;
                            if _e965 {
                                let _e966 = before_1;
                                let _e967 = beyond_1;
                                phi_8442_ = (_e966 < (0.97f * _e967));
                            }
                            let _e971 = phi_8442_;
                            if _e971 {
                                let _e972 = hi_2;
                                let _e973 = texel_4;
                                let _e977 = side_5;
                                let _e979 = hi_2;
                                let _e980 = texel_4;
                                let _e984 = across_1;
                                let _e987 = area_3;
                                param_136 = _e987;
                                param_137 = ((_e977 * cos((_e972 + (2f * _e973)))) + (_e984 * sin((_e979 + (2f * _e980)))));
                                param_138 = 0i;
                                let _e988 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_136), (&param_137), (&param_138));
                                further = _e988.w;
                                let _e990 = hi_2;
                                let _e991 = texel_4;
                                let _e995 = side_5;
                                let _e997 = hi_2;
                                let _e998 = texel_4;
                                let _e1002 = across_1;
                                let _e1005 = area_3;
                                param_139 = _e1005;
                                param_140 = ((_e995 * cos((_e990 - (2f * _e991)))) + (_e1002 * sin((_e997 - (2f * _e998)))));
                                param_141 = 0i;
                                let _e1006 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_139), (&param_140), (&param_141));
                                earlier = _e1006.w;
                                let _e1008 = beyond_1;
                                let _e1009 = before_1;
                                let _e1011 = further;
                                let _e1012 = beyond_1;
                                let _e1015 = before_1;
                                let _e1016 = earlier;
                                jump = ((_e1008 - _e1009) > (3f * max(abs((_e1011 - _e1012)), abs((_e1015 - _e1016)))));
                            }
                            let _e1022 = jump;
                            if !(_e1022) {
                                let _e1024 = hi_2;
                                let _e1026 = side_5;
                                let _e1028 = hi_2;
                                let _e1030 = across_1;
                                at_8 = ((_e1026 * cos(_e1024)) + (_e1030 * sin(_e1028)));
                                let _e1033 = rayRun_1;
                                hit_2 = _e1033;
                                break;
                            }
                            open_1 = false;
                            let _e1034 = hi_2;
                            edge_2 = _e1034;
                            let _e1035 = beyond_1;
                            edgeFar = (1f / max(_e1035, 0.0001f));
                            let _e1038 = away_1;
                            let _e1039 = rayBend;
                            let _e1041 = rayArc;
                            let _e1042 = hi_2;
                            let _e1047 = edgeFar;
                            gap_3 = (((_e1038 * _e1039) / max(sin((_e1041 - _e1042)), 0.00001f)) - _e1047);
                        }
                    }
                    let _e1049 = open_1;
                    let _e1050 = !(_e1049);
                    phi_8546_ = _e1050;
                    if _e1050 {
                        let _e1051 = gap_3;
                        let _e1052 = angle;
                        let _e1053 = edge_2;
                        let _e1056 = edgeFar;
                        phi_8546_ = (_e1051 < min(((0.7f * (_e1052 - _e1053)) * _e1056), 1f));
                    }
                    let _e1061 = phi_8546_;
                    if _e1061 {
                        let _e1062 = edge_2;
                        let _e1063 = texel_4;
                        let _e1066 = side_5;
                        let _e1068 = edge_2;
                        let _e1069 = texel_4;
                        let _e1072 = across_1;
                        at_8 = ((_e1066 * cos((_e1062 + _e1063))) + (_e1072 * sin((_e1068 + _e1069))));
                        let _e1075 = rayRun_1;
                        hit_2 = _e1075;
                        break;
                    }
                    let _e1076 = angle;
                    last_1 = _e1076;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1077 = k_3;
                    k_3 = (_e1077 + 1i);
                }
            }
            let _e1079 = rayHidden;
            phi_8577_ = _e1079;
            if !(_e1079) {
                let _e1081 = open_1;
                let _e1083 = hit_2;
                phi_8577_ = (!(_e1081) && (_e1083 < 0f));
            }
            let _e1087 = phi_8577_;
            if _e1087 {
                let _e1088 = (*roughness_1);
                local_36 = max(_e1088, 0.5f);
            } else {
                let _e1090 = (*roughness_1);
                local_36 = _e1090;
            }
            let _e1091 = local_36;
            coneWidth = _e1091;
            let _e1092 = hit_2;
            if (_e1092 >= 0f) {
                let _e1094 = (*roughness_1);
                let _e1095 = hit_2;
                let _e1096 = area_3;
                param_142 = _e1096;
                let _e1097 = at_8;
                param_143 = _e1097;
                param_144 = 0i;
                let _e1098 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_142), (&param_143), (&param_144));
                coneWidth = min((_e1094 * sqrt(min((_e1095 * _e1098.w), 4f))), 1f);
            }
            let _e1105 = coneWidth;
            level_3 = (5f * _e1105);
            let _e1107 = level_3;
            let _e1110 = area_3;
            param_145 = _e1110;
            let _e1111 = at_8;
            param_146 = _e1111;
            param_147 = i32(floor(_e1107));
            let _e1112 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_145), (&param_146), (&param_147));
            let _e1114 = level_3;
            let _e1117 = area_3;
            param_148 = _e1117;
            let _e1118 = at_8;
            param_149 = _e1118;
            param_150 = i32(ceil(_e1114));
            let _e1119 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_148), (&param_149), (&param_150));
            let _e1121 = level_3;
            light_7 = mix(_e1112.xyz, _e1119.xyz, vec3(fract(_e1121)));
            let _e1125 = light_7;
            let _e1127 = size_2[3u];
            let _e1128 = (_e1125 * _e1127);
            let _e1133 = w;
            let _e1135 = liveSum;
            liveSum = (_e1135 + (vec4<f32>(_e1128.x, _e1128.y, _e1128.z, 1f) * _e1133));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1137 = i_4;
            i_4 = (_e1137 + 1i);
        }
    }
    let _e1139 = liveSum;
    return _e1139;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_151: vec3<f32>;
    var param_152: f32;

    let _e440 = unnamed_1.localLights[0i][2u];
    c_7 = _e440;
    let _e444 = unnamed_1.localLights[0i][3u];
    s = _e444;
    let _e445 = c_7;
    let _e447 = (*direction)[0u];
    let _e449 = s;
    let _e451 = (*direction)[2u];
    let _e455 = (*direction)[1u];
    let _e456 = s;
    let _e458 = (*direction)[0u];
    let _e460 = c_7;
    let _e462 = (*direction)[2u];
    param_151 = vec3<f32>(((_e445 * _e447) - (_e449 * _e451)), _e455, ((_e456 * _e458) + (_e460 * _e462)));
    let _e466 = (*pitch_2);
    param_152 = _e466;
    let _e467 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_151), (&param_152));
    return _e467;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e434 = (*face_1);
    let _e435 = (*layer_3);
    let _e440 = (*grid);
    let _e442 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e434 + vec2<f32>(0f, (6f + (8f * _e435)))) / _e440), 0f);
    return _e442.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;

    let _e438 = (*roughness_2);
    row = (_e438 * 5f);
    let _e440 = (*face_2);
    let _e441 = row;
    let _e443 = (*layer_4);
    lo_3 = (_e440 + vec2<f32>(0f, (floor(_e441) + (8f * _e443))));
    let _e448 = (*face_2);
    let _e449 = row;
    let _e451 = (*layer_4);
    hi_3 = (_e448 + vec2<f32>(0f, (ceil(_e449) + (8f * _e451))));
    let _e456 = lo_3;
    let _e457 = (*grid_1);
    let _e459 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e456 / _e457), 0f);
    let _e461 = hi_3;
    let _e462 = (*grid_1);
    let _e464 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e461 / _e462), 0f);
    let _e466 = row;
    return mix(_e459.xyz, _e464.xyz, vec3(fract(_e466)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_37: vec3<f32>;

    let _e441 = (*i_5);
    let _e446 = unnamed_1.reflectionData[(4i + (2i * _e441))];
    center_1 = _e446.xyz;
    let _e448 = (*i_5);
    let _e453 = unnamed_1.reflectionData[(5i + (2i * _e448))];
    extents = _e453.xyz;
    let _e455 = center_1;
    let _e456 = extents;
    let _e458 = (*p_10);
    low = ((_e455 - _e456) - _e458);
    let _e460 = center_1;
    let _e461 = extents;
    let _e463 = (*p_10);
    high = ((_e460 + _e461) - _e463);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e465 = axis;
        if (_e465 < 3i) {
            let _e467 = axis;
            let _e469 = (*r_1)[_e467];
            if (abs(_e469) >= 0.000001f) {
                let _e472 = t_1;
                let _e473 = axis;
                let _e475 = low[_e473];
                let _e476 = axis;
                let _e478 = (*r_1)[_e476];
                let _e480 = axis;
                let _e482 = high[_e480];
                let _e483 = axis;
                let _e485 = (*r_1)[_e483];
                t_1 = min(_e472, max((_e475 / _e478), (_e482 / _e485)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e489 = axis;
            axis = (_e489 + 1i);
        }
    }
    let _e491 = t_1;
    if (_e491 < 100000000000000000000000000000f) {
        let _e493 = (*p_10);
        let _e494 = (*r_1);
        let _e495 = t_1;
        let _e499 = center_1;
        local_37 = ((_e493 + (_e494 * max(_e495, 0f))) - _e499);
    } else {
        let _e501 = (*r_1);
        local_37 = _e501;
    }
    let _e502 = local_37;
    return _e502;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_6: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_3: vec4<f32>;
    var inside_4: vec3<f32>;
    var margin_1: f32;
    var local_38: f32;

    let _e438 = (*i_6);
    let _e443 = unnamed_1.reflectionData[(4i + (2i * _e438))];
    shape_1 = _e443;
    let _e444 = (*i_6);
    let _e449 = unnamed_1.reflectionData[(5i + (2i * _e444))];
    size_3 = _e449;
    let _e450 = size_3;
    let _e452 = (*p_11);
    let _e453 = shape_1;
    inside_4 = (_e450.xyz - abs((_e452 - _e453.xyz)));
    let _e459 = inside_4[0u];
    let _e461 = inside_4[1u];
    let _e463 = inside_4[2u];
    margin_1 = min(_e459, min(_e461, _e463));
    let _e466 = margin_1;
    if (_e466 <= 0f) {
        return 0f;
    }
    let _e469 = shape_1[3u];
    if (_e469 > 0f) {
        let _e471 = margin_1;
        let _e473 = shape_1[3u];
        local_38 = min((_e471 / _e473), 1f);
    } else {
        local_38 = 1f;
    }
    let _e476 = local_38;
    return _e476;
}

fn octahedral_u0028_vf3_u003b(d_19: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e434 = (*d_19);
    a_4 = abs(_e434);
    let _e436 = (*d_19);
    let _e439 = a_4[0u];
    let _e441 = a_4[1u];
    let _e444 = a_4[2u];
    p_12 = (_e436.xy / vec2(((_e439 + _e441) + _e444)));
    let _e449 = (*d_19)[2u];
    if (_e449 < 0f) {
        let _e451 = p_12;
        let _e457 = p_12[0u];
        let _e461 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e451.yx)) * vec2<f32>(select(-1f, 1f, (_e457 >= 0f)), select(-1f, 1f, (_e461 >= 0f))));
    }
    let _e466 = p_12;
    return ((_e466 * 0.5f) + vec2(0.5f));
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

    let _e480 = unnamed_1.bakedLight[3i];
    count_5 = vec3<i32>(_e480.xyz);
    let _e484 = count_5[0u];
    if (_e484 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e488 = unnamed_1.bakedLight[2i];
    spacing = _e488.xyz;
    let _e490 = count_5;
    last_2 = vec3<f32>((_e490 - vec3(1i)));
    let _e494 = world_1;
    let _e497 = unnamed_1.bakedLight[1i];
    let _e500 = spacing;
    cell_1 = ((_e494 - _e497.xyz) / _e500);
    let _e502 = cell_1;
    let _e504 = cell_1;
    let _e505 = last_2;
    beyond_2 = max(max(-(_e502), (_e504 - _e505)), vec3<f32>(0f, 0f, 0f));
    let _e510 = beyond_2[0u];
    let _e512 = beyond_2[1u];
    let _e514 = beyond_2[2u];
    inside_5 = min((2f - (2f * max(_e510, max(_e512, _e514)))), 1f);
    let _e520 = inside_5;
    if (_e520 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e523 = spacing[0u];
    let _e525 = spacing[1u];
    let _e527 = spacing[2u];
    nearest = min(_e523, min(_e525, _e527));
    let _e530 = world_1;
    let _e531 = (*n_10);
    let _e533 = (*v_4);
    let _e537 = nearest;
    from_1 = (_e530 + ((((_e531 * 0.6f) + (_e533 * 0.4f)) * 0.25f) * _e537));
    let _e540 = cell_1;
    let _e542 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e540), vec3<f32>(0f, 0f, 0f), _e542));
    let _e545 = cell_1;
    let _e546 = low_1;
    part_1 = clamp((_e545 - vec3<f32>(_e546)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e553 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e553) / 8i);
    let _e556 = columns_1;
    rowShift = firstLeadingBit(_e556);
    let _e558 = (*n_10);
    across_2 = vec4<f32>(1f, _e558.x, _e558.y, _e558.z);
    light_8 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_7 = 0i;
    loop {
        let _e563 = i_7;
        if (_e563 < 8i) {
            let _e565 = i_7;
            let _e567 = i_7;
            let _e571 = i_7;
            corner_1 = vec3<i32>((_e565 & 1i), ((_e567 >> u32(1i)) & 1i), (_e571 >> u32(2i)));
            let _e575 = part_1;
            let _e578 = part_1;
            let _e579 = corner_1;
            share_1 = mix((vec3(1f) - _e575), _e578, vec3<f32>(_e579));
            let _e583 = share_1[0u];
            let _e585 = share_1[1u];
            let _e588 = share_1[2u];
            weight_1 = ((_e583 * _e585) * _e588);
            let _e590 = weight_1;
            if (_e590 < 0.0001f) {
                continue;
            }
            let _e592 = low_1;
            let _e593 = corner_1;
            let _e595 = count_5;
            at_9 = min((_e592 + _e593), (_e595 - vec3(1i)));
            let _e600 = at_9[2u];
            let _e602 = count_5[1u];
            let _e605 = at_9[1u];
            let _e608 = count_5[0u];
            let _e611 = at_9[0u];
            index_1 = ((((_e600 * _e602) + _e605) * _e608) + _e611);
            let _e613 = index_1;
            let _e614 = columns_1;
            x_2 = ((_e613 & (_e614 - 1i)) * 8i);
            let _e621 = unnamed_1.bakedLight[1i][3u];
            let _e623 = index_1;
            let _e624 = rowShift;
            y_2 = (i32(_e621) + ((_e623 >> u32(_e624)) * 9i));
            let _e631 = unnamed_1.bakedLight[1i];
            let _e633 = at_9;
            let _e635 = spacing;
            probe = (_e631.xyz + (vec3<f32>(_e633) * _e635));
            let _e638 = probe;
            let _e639 = world_1;
            param_153 = (_e638 - _e639);
            let _e641 = (*n_10);
            param_154 = _e641;
            let _e642 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
            let _e643 = (*n_10);
            facing = ((0.5f * dot(_e642, _e643)) + 0.5f);
            let _e647 = facing;
            let _e648 = facing;
            let _e651 = weight_1;
            weight_1 = (_e651 * ((_e647 * _e648) + 0.05f));
            let _e653 = from_1;
            let _e654 = probe;
            away_2 = (_e653 - _e654);
            let _e656 = away_2;
            range_2 = length(_e656);
            let _e658 = x_2;
            let _e660 = y_2;
            let _e666 = away_2;
            param_155 = _e666;
            let _e667 = (*n_10);
            param_156 = _e667;
            let _e668 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
            param_157 = _e668;
            let _e669 = octahedral_u0028_vf3_u003b((&param_157));
            tile = ((vec2<f32>(f32(_e658), f32((_e660 + 1i))) + vec2(1f)) + (_e669 * 6f));
            let _e674 = unnamed_1.bakedLight[0i];
            let _e676 = tile;
            let _e678 = textureDimensions(environmentMapTexture, 0i);
            let _e682 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e674.xy + _e676) / vec2<f32>(vec2<i32>(_e678))), 0f);
            moments = _e682.xy;
            let _e684 = range_2;
            let _e686 = moments[0u];
            if (_e684 > _e686) {
                let _e689 = moments[1u];
                let _e691 = moments[0u];
                let _e693 = moments[0u];
                variance = abs((_e689 - (_e691 * _e693)));
                let _e697 = range_2;
                let _e699 = moments[0u];
                past = (_e697 - _e699);
                let _e701 = variance;
                let _e702 = variance;
                let _e703 = past;
                let _e704 = past;
                seen = (_e701 / max((_e702 + (_e703 * _e704)), 0.00000001f));
                let _e709 = seen;
                let _e710 = seen;
                let _e712 = seen;
                let _e715 = weight_1;
                weight_1 = (_e715 * max(((_e709 * _e710) * _e712), 0.0001f));
            }
            let _e718 = moments[0u];
            if (_e718 == 0f) {
                let _e720 = x_2;
                param_158 = (_e720 + 3i);
                let _e722 = y_2;
                param_159 = _e722;
                let _e723 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_158), (&param_159));
                if (_e723.x < 0.5f) {
                    let _e726 = weight_1;
                    weight_1 = (_e726 * 0.001f);
                }
            }
            let _e728 = weight_1;
            let _e729 = x_2;
            param_160 = _e729;
            let _e730 = y_2;
            param_161 = _e730;
            let _e731 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_160), (&param_161));
            let _e732 = across_2;
            let _e734 = x_2;
            param_162 = (_e734 + 1i);
            let _e736 = y_2;
            param_163 = _e736;
            let _e737 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_162), (&param_163));
            let _e738 = across_2;
            let _e740 = x_2;
            param_164 = (_e740 + 2i);
            let _e742 = y_2;
            param_165 = _e742;
            let _e743 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_164), (&param_165));
            let _e744 = across_2;
            let _e749 = light_8;
            light_8 = (_e749 + (max(vec3<f32>(dot(_e731, _e732), dot(_e737, _e738), dot(_e743, _e744)), vec3<f32>(0f, 0f, 0f)) * _e728));
            let _e751 = weight_1;
            let _e752 = total;
            total = (_e752 + _e751);
            continue;
        } else {
            break;
        }
        continuing {
            let _e754 = i_7;
            i_7 = (_e754 + 1i);
        }
    }
    let _e756 = light_8;
    let _e757 = total;
    let _e760 = (_e756 / vec3(max(_e757, 0.000000000001f)));
    let _e761 = inside_5;
    return vec4<f32>(_e760.x, _e760.y, _e760.z, _e761);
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

    let _e445 = lightmapCoord_1[2u];
    chart = i32((_e445 + 0.5f));
    let _e451 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e451);
    let _e453 = chart;
    let _e454 = width;
    let _e465 = unnamed_1.bakedLight[2i][3u];
    let _e467 = chart;
    let _e468 = width;
    param_166 = (_e453 - (i32(floor((f32(_e453) / f32(_e454)))) * _e454));
    param_167 = (i32(_e465) + (_e467 / _e468));
    let _e471 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_166), (&param_167));
    place = _e471;
    let _e474 = unnamed_1.bakedLight[0i];
    let _e476 = place;
    let _e481 = lightmapCoord_1;
    let _e484 = place;
    at_10 = (((_e474.xy + _e476.xy) + vec2(0.5f)) + (clamp(_e481.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e484.zw - vec2(1f))));
    let _e490 = textureDimensions(environmentMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e490));
    let _e493 = at_10;
    let _e494 = size_4;
    let _e496 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e493 / _e494), 0f);
    light_9 = _e496.xyz;
    let _e498 = at_10;
    let _e502 = unnamed_1.bakedLight[0i][3u];
    let _e505 = size_4;
    let _e507 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e498 + vec2<f32>(0f, _e502)) / _e505), 0f);
    from_2 = _e507.xyz;
    let _e509 = from_2;
    let _e510 = surfaceNormal_1;
    param_168 = _e510;
    let _e511 = (*n_11);
    param_169 = _e511;
    let _e512 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    flatLight = (1f + max(dot(_e509, _e512), 0f));
    let _e516 = light_9;
    let _e517 = from_2;
    let _e518 = (*n_11);
    let _e521 = flatLight;
    return (_e516 * clamp(((1f + dot(_e517, _e518)) / _e521), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_39: vec4<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var phi_7725_: bool;

    phi_7725_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e441 = unnamed_1.bakedLight[0i][2u];
        phi_7725_ = (_e441 < 0.5f);
    }
    let _e444 = phi_7725_;
    if _e444 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e447 = unnamed_1.skyLight[1i];
    let _e448 = _e447.xyz;
    let _e454 = lightmapCoord_1[2u];
    if (_e454 > -0.5f) {
        let _e456 = (*n_12);
        param_170 = _e456;
        let _e457 = lightmapLight_u0028_vf3_u003b((&param_170));
        local_39 = vec4<f32>(_e457.x, _e457.y, _e457.z, 1f);
    } else {
        let _e462 = (*n_12);
        param_171 = _e462;
        let _e463 = (*v_5);
        param_172 = _e463;
        let _e464 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_171), (&param_172));
        local_39 = _e464;
    }
    let _e465 = local_39;
    return (vec4<f32>(_e448.x, _e448.y, _e448.z, 1f) * _e465);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7201_: bool;

    phi_7201_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e435 = unnamed_1.reflectionData[3i][0u];
        phi_7201_ = (_e435 < 0.5f);
    }
    let _e438 = phi_7201_;
    if _e438 {
        return 1f;
    }
    let _e439 = gl_FragCoord_1;
    let _e442 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e439.xy), 0i);
    return _e442.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e433 = (*ndc_3);
    uv_6 = ((_e433.xy * 0.5f) + vec2(0.5f));
    let _e439 = uv_6[1u];
    uv_6[1u] = (1f - _e439);
    let _e442 = uv_6;
    return _e442;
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
    var phi_6579_: bool;
    var phi_6586_: bool;
    var phi_6594_: bool;
    var phi_6601_: bool;
    var phi_6758_: bool;
    var phi_6779_: bool;

    let _e490 = unnamed_1.reflectionData[0i];
    settings = _e490;
    let _e493 = unnamed_1.reflectionData[1i];
    history = _e493;
    phi_6579_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e498 = unnamed_1.reflectionData[3i][1u];
        phi_6579_ = (_e498 < 0.5f);
    }
    let _e501 = phi_6579_;
    phi_6586_ = _e501;
    if !(_e501) {
        let _e504 = history[2u];
        phi_6586_ = (_e504 < 0.5f);
    }
    let _e507 = phi_6586_;
    phi_6594_ = _e507;
    if !(_e507) {
        let _e509 = (*roughness_3);
        let _e511 = history[0u];
        phi_6594_ = (_e509 >= _e511);
    }
    let _e514 = phi_6594_;
    phi_6601_ = _e514;
    if !(_e514) {
        let _e517 = settings[0u];
        phi_6601_ = (_e517 <= 0f);
    }
    let _e520 = phi_6601_;
    if _e520 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e521 = (*v_6);
    let _e523 = (*n_13);
    r_2 = reflect(-(_e521), _e523);
    let _e526 = history[0u];
    let _e529 = history[0u];
    let _e530 = (*roughness_3);
    let _e533 = r_2;
    let _e534 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e526), _e529, _e530)) * (1f - smoothstep(0.55f, 0.9f, dot(_e533, _e534))));
    let _e539 = fade_1;
    if (_e539 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e542 = settings[1u];
    reach_3 = _e542;
    let _e544 = settings[3u];
    thickness = _e544;
    let _e546 = settings[2u];
    steps = i32(_e546);
    let _e549 = unnamed.camera;
    let _e551 = world_1;
    eyeDistance_1 = distance(_e549.xyz, _e551);
    let _e553 = world_1;
    let _e554 = (*n_13);
    let _e555 = eyeDistance_1;
    start_2 = (_e553 + (_e554 * max(0.01f, (0.002f * _e555))));
    let _e562 = unnamed_1.reflectionMatrices[0i];
    let _e563 = start_2;
    origin_1 = (_e562 * vec4<f32>(_e563.x, _e563.y, _e563.z, 1f));
    let _e571 = unnamed_1.reflectionMatrices[0i];
    let _e572 = r_2;
    along = (_e571 * vec4<f32>(_e572.x, _e572.y, _e572.z, 0f));
    let _e579 = history[1u];
    if (_e579 < 0f) {
        local_40 = 0f;
    } else {
        let _e581 = gl_FragCoord_1;
        let _e584 = history[1u];
        local_40 = fract((52.982918f * fract(dot((_e581.xy + vec2((5.588238f * _e584))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e592 = local_40;
    early = _e592;
    last_3 = 0f;
    found = -1f;
    k_4 = 1i;
    loop {
        let _e593 = k_4;
        if (_e593 <= 64i) {
            let _e595 = k_4;
            let _e596 = steps;
            if (_e595 > _e596) {
                break;
            }
            let _e598 = k_4;
            let _e600 = early;
            let _e602 = steps;
            f_5 = ((f32(_e598) - _e600) / f32(_e602));
            let _e605 = reach_3;
            let _e606 = f_5;
            let _e608 = f_5;
            t_2 = ((_e605 * _e606) * _e608);
            let _e610 = origin_1;
            let _e611 = along;
            let _e612 = t_2;
            clip_1 = (_e610 + (_e611 * _e612));
            let _e616 = clip_1[3u];
            if (_e616 <= 0f) {
                break;
            }
            let _e618 = clip_1;
            let _e621 = clip_1[3u];
            ndc_4 = (_e618.xyz / vec3(_e621));
            let _e624 = ndc_4;
            let _e628 = any((abs(_e624.xy) > vec2<f32>(1f, 1f)));
            phi_6758_ = _e628;
            if !(_e628) {
                let _e631 = ndc_4[2u];
                phi_6758_ = (_e631 < 0f);
            }
            let _e634 = phi_6758_;
            if _e634 {
                break;
            }
            let _e635 = ndc_4;
            param_173 = _e635;
            let _e636 = historyUV_u0028_vf3_u003b((&param_173));
            let _e637 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e636, 0f);
            d_20 = _e637.x;
            let _e639 = d_20;
            let _e640 = (_e639 > 0f);
            phi_6779_ = _e640;
            if _e640 {
                let _e641 = d_20;
                let _e643 = ndc_4[2u];
                phi_6779_ = (_e641 > _e643);
            }
            let _e646 = phi_6779_;
            if _e646 {
                let _e649 = unnamed_1.reflectionMatrices[1i];
                let _e650 = ndc_4;
                let _e651 = _e650.xy;
                let _e652 = d_20;
                h_2 = (_e649 * vec4<f32>(_e651.x, _e651.y, _e652, 1f));
                let _e658 = unnamed.camera;
                let _e660 = start_2;
                let _e661 = r_2;
                let _e662 = t_2;
                let _e667 = unnamed.camera;
                let _e669 = h_2;
                let _e672 = h_2[3u];
                gap_4 = (distance(_e658.xyz, (_e660 + (_e661 * _e662))) - distance(_e667.xyz, (_e669.xyz / vec3(_e672))));
                let _e677 = gap_4;
                let _e678 = thickness;
                let _e679 = t_2;
                let _e680 = last_3;
                if (_e677 < (_e678 + (_e679 - _e680))) {
                    let _e684 = t_2;
                    found = _e684;
                    break;
                }
            }
            let _e685 = t_2;
            last_3 = _e685;
            continue;
        } else {
            break;
        }
        continuing {
            let _e686 = k_4;
            k_4 = (_e686 + 1i);
        }
    }
    let _e688 = found;
    if (_e688 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e690 = last_3;
    lo_4 = _e690;
    let _e691 = found;
    hi_4 = _e691;
    k_5 = 0i;
    loop {
        let _e692 = k_5;
        if (_e692 < 6i) {
            let _e694 = lo_4;
            let _e695 = hi_4;
            mid_1 = (0.5f * (_e694 + _e695));
            let _e698 = origin_1;
            let _e699 = along;
            let _e700 = mid_1;
            clip_2 = (_e698 + (_e699 * _e700));
            let _e703 = clip_2;
            let _e706 = clip_2[3u];
            ndc_5 = (_e703.xyz / vec3(_e706));
            let _e709 = ndc_5;
            param_174 = _e709;
            let _e710 = historyUV_u0028_vf3_u003b((&param_174));
            let _e711 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e710, 0f);
            d_21 = _e711.x;
            let _e713 = d_21;
            let _e715 = ndc_5[2u];
            if (_e713 > _e715) {
                let _e717 = mid_1;
                hi_4 = _e717;
            } else {
                let _e718 = mid_1;
                lo_4 = _e718;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e719 = k_5;
            k_5 = (_e719 + 1i);
        }
    }
    let _e721 = origin_1;
    let _e722 = along;
    let _e723 = hi_4;
    clip_3 = (_e721 + (_e722 * _e723));
    let _e726 = clip_3;
    let _e729 = clip_3[3u];
    ndc_6 = (_e726.xyz / vec3(_e729));
    let _e732 = ndc_6;
    param_175 = _e732;
    let _e733 = historyUV_u0028_vf3_u003b((&param_175));
    uv_7 = _e733;
    let _e734 = uv_7;
    let _e735 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e734, 0f);
    d_22 = _e735.x;
    let _e737 = d_22;
    if (_e737 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e741 = unnamed_1.reflectionMatrices[1i];
    let _e742 = ndc_6;
    let _e743 = _e742.xy;
    let _e744 = d_22;
    h_3 = (_e741 * vec4<f32>(_e743.x, _e743.y, _e744, 1f));
    let _e749 = h_3;
    let _e752 = h_3[3u];
    hit_3 = (_e749.xyz / vec3(_e752));
    let _e757 = unnamed_1.reflectionMatrices[2i];
    let _e758 = hit_3;
    before_2 = (_e757 * vec4<f32>(_e758.x, _e758.y, _e758.z, 1f));
    let _e765 = before_2[3u];
    if (_e765 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e767 = before_2;
    let _e770 = before_2[3u];
    previous_1 = (_e767.xyz / vec3(_e770));
    let _e773 = previous_1;
    if any((abs(_e773.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e778 = previous_1;
    param_176 = _e778;
    let _e779 = historyUV_u0028_vf3_u003b((&param_176));
    back = _e779;
    let _e780 = back;
    let _e781 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e780, 0f);
    pd = _e781.x;
    let _e783 = pd;
    if (_e783 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e787 = unnamed_1.reflectionMatrices[3i];
    let _e788 = previous_1;
    let _e789 = _e788.xy;
    let _e790 = pd;
    ph = (_e787 * vec4<f32>(_e789.x, _e789.y, _e790, 1f));
    let _e795 = thickness;
    let _e798 = unnamed.camera;
    let _e800 = hit_3;
    tolerance = max((0.5f * _e795), (0.02f * distance(_e798.xyz, _e800)));
    let _e804 = ph;
    let _e807 = ph[3u];
    let _e810 = hit_3;
    let _e812 = tolerance;
    if (distance((_e804.xyz / vec3(_e807)), _e810) > _e812) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e814 = textureDimensions(reflectionHistoryTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e814));
    let _e817 = size_5;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e817));
    let _e822 = back;
    let _e823 = size_5;
    let _e826 = limit_1;
    let _e828 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e822, (vec2(0.5f) / _e823), _e826), 0f);
    c_8 = _e828.xyz;
    let _e830 = (*roughness_3);
    let _e831 = (*roughness_3);
    let _e833 = hi_4;
    let _e836 = unnamed.camera;
    let _e838 = hit_3;
    spread_1 = min((((_e830 * _e831) * _e833) / max(distance(_e836.xyz, _e838), 0.1f)), 0.05f);
    let _e843 = spread_1;
    let _e845 = size_5[1u];
    if ((_e843 * _e845) >= 1f) {
        let _e848 = spread_1;
        let _e850 = size_5[1u];
        let _e853 = size_5[0u];
        let _e855 = spread_1;
        o = vec2<f32>(((_e848 * _e850) / _e853), _e855);
        let _e857 = back;
        let _e858 = o;
        let _e860 = size_5;
        let _e863 = limit_1;
        let _e865 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e857 + _e858), (vec2(0.5f) / _e860), _e863), 0f);
        let _e867 = c_8;
        c_8 = (_e867 + _e865.xyz);
        let _e869 = back;
        let _e870 = o;
        let _e872 = size_5;
        let _e875 = limit_1;
        let _e877 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e869 - _e870), (vec2(0.5f) / _e872), _e875), 0f);
        let _e879 = c_8;
        c_8 = (_e879 + _e877.xyz);
        let _e881 = back;
        let _e883 = o[0u];
        let _e885 = o[1u];
        let _e889 = size_5;
        let _e892 = limit_1;
        let _e894 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e881 + vec2<f32>(_e883, -(_e885))), (vec2(0.5f) / _e889), _e892), 0f);
        let _e896 = c_8;
        c_8 = (_e896 + _e894.xyz);
        let _e898 = back;
        let _e900 = o[0u];
        let _e903 = o[1u];
        let _e906 = size_5;
        let _e909 = limit_1;
        let _e911 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e898 + vec2<f32>(-(_e900), _e903)), (vec2(0.5f) / _e906), _e909), 0f);
        let _e913 = c_8;
        c_8 = (_e913 + _e911.xyz);
        let _e915 = c_8;
        c_8 = (_e915 * 0.2f);
    }
    let _e918 = surfaceMode[1u];
    if (_e918 < 0.5f) {
        let _e920 = c_8;
        param_177 = _e920;
        let _e921 = srgbToLinear_u0028_vf3_u003b((&param_177));
        c_8 = _e921;
    }
    let _e924 = unnamed.sun[3u];
    let _e926 = c_8;
    c_8 = (_e926 / vec3(max(_e924, 0.000001f)));
    let _e929 = uv_7;
    let _e930 = uv_7;
    let _e934 = back;
    let _e935 = back;
    edge_3 = min(min(_e929, (vec2(1f) - _e930)), min(_e934, (vec2(1f) - _e935)));
    let _e940 = fade_1;
    let _e942 = edge_3[0u];
    let _e944 = edge_3[1u];
    confidence = (_e940 * smoothstep(0f, 0.06f, min(_e942, _e944)));
    let _e948 = hi_4;
    let _e949 = reach_3;
    let _e953 = confidence;
    confidence = (_e953 * (1f - smoothstep(0.75f, 1f, (_e948 / _e949))));
    let _e955 = c_8;
    let _e956 = max(_e955, vec3<f32>(0f, 0f, 0f));
    let _e957 = confidence;
    let _e959 = settings[0u];
    return vec4<f32>(_e956.x, _e956.y, _e956.z, (_e957 * _e959));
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

    let _e505 = unnamed_1.localLights[0i][1u];
    intensity = _e505;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e506 = (*n_14);
    param_178 = _e506;
    let _e507 = (*v_7);
    param_179 = _e507;
    let _e508 = (*roughness_4);
    param_180 = _e508;
    let _e509 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
    traced = _e509;
    let _e510 = screenOcclusion_u0028_();
    let _e511 = (*ao_1);
    (*ao_1) = (_e511 * _e510);
    let _e513 = (*n_14);
    param_181 = _e513;
    let _e514 = (*v_7);
    param_182 = _e514;
    let _e515 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
    baked = _e515;
    let _e516 = intensity;
    if (_e516 < 0f) {
        let _e518 = baked;
        let _e521 = baked[3u];
        let _e524 = (*base_2);
        let _e526 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e518.xyz, vec3(_e521)) * _e524) * (1f - _e526));
        let _e530 = traced[3u];
        if (_e530 > 0f) {
            let _e532 = (*n_14);
            let _e533 = (*v_7);
            nv = clamp(dot(_e532, _e533), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e536 = (*roughness_4);
            let _e537 = c0_;
            let _e539 = c1_;
            q_15 = ((_e537 * _e536) + _e539);
            let _e542 = q_15[0u];
            let _e544 = q_15[0u];
            let _e546 = nv;
            let _e551 = q_15[0u];
            let _e554 = q_15[1u];
            a004_ = ((min((_e542 * _e544), exp2((-9.28f * _e546))) * _e551) + _e554);
            let _e556 = a004_;
            let _e558 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e556) + _e558.zw);
            let _e561 = traced;
            let _e564 = traced[3u];
            let _e566 = (*base_2);
            let _e567 = (*metallic_1);
            let _e571 = ab[0u];
            let _e574 = ab[1u];
            let _e575 = (*metallic_1);
            let _e581 = (*ao_1);
            (*reflection_1) = (((_e561.xyz * _e564) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e566, vec3(_e567)) * _e571) + vec3((_e574 * mix(1f, 1f, _e575))))) * _e581);
        }
        let _e583 = ambient;
        let _e584 = (*ao_1);
        let _e586 = (*reflection_1);
        return ((_e583 * _e584) + _e586);
    }
    let _e591 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e591, 1f);
    let _e593 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e593));
    let _e596 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e596).x) / 6f);
    let _e604 = unnamed_1.bakedLight[3i][3u];
    if (_e604 > 0f) {
        let _e609 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e609;
        let _e610 = textureDimensions(environmentMapTexture, 0i);
        let _e613 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e610)) / vec2(_e613));
    }
    let _e616 = (*v_7);
    let _e618 = (*n_14);
    r_3 = reflect(-(_e616), _e618);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e623 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e623);
    if NO_PROBES {
        probes = 0i;
    }
    i_8 = 0i;
    loop {
        let _e625 = i_8;
        if (_e625 < 4i) {
            let _e627 = i_8;
            let _e628 = probes;
            let _e630 = rest;
            if ((_e627 >= _e628) || (_e630 <= 0f)) {
                break;
            }
            let _e633 = i_8;
            param_183 = _e633;
            let _e634 = world_1;
            param_184 = _e634;
            let _e635 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_183), (&param_184));
            let _e636 = rest;
            w_1 = min(_e635, _e636);
            let _e638 = w_1;
            if (_e638 <= 0f) {
                continue;
            }
            let _e640 = w_1;
            let _e641 = i_8;
            let _e647 = unnamed_1.reflectionData[(5i + (2i * _e641))][3u];
            scale = (_e640 * _e647);
            let _e649 = scale;
            let _e650 = i_8;
            param_185 = _e650;
            let _e651 = world_1;
            param_186 = _e651;
            let _e652 = r_3;
            param_187 = _e652;
            let _e653 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187));
            param_188 = _e653;
            let _e654 = pitch_3;
            param_189 = _e654;
            let _e655 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_188), (&param_189));
            let _e656 = i_8;
            param_190 = _e655;
            param_191 = f32((_e656 + 1i));
            let _e659 = (*roughness_4);
            param_192 = _e659;
            let _e660 = grid_2;
            param_193 = _e660;
            let _e661 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_190), (&param_191), (&param_192), (&param_193));
            let _e663 = prefiltered;
            prefiltered = (_e663 + (_e661 * _e649));
            let _e665 = scale;
            let _e666 = (*n_14);
            param_194 = _e666;
            let _e667 = pitch_3;
            param_195 = _e667;
            let _e668 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_194), (&param_195));
            let _e669 = i_8;
            param_196 = _e668;
            param_197 = f32((_e669 + 1i));
            let _e672 = grid_2;
            param_198 = _e672;
            let _e673 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_196), (&param_197), (&param_198));
            let _e675 = irradianceOverPi;
            irradianceOverPi = (_e675 + (_e673 * _e665));
            let _e677 = w_1;
            let _e678 = rest;
            rest = (_e678 - _e677);
            continue;
        } else {
            break;
        }
        continuing {
            let _e680 = i_8;
            i_8 = (_e680 + 1i);
        }
    }
    let _e682 = rest;
    if (_e682 > 0f) {
        let _e684 = rest;
        let _e685 = intensity;
        let _e690 = unnamed_1.hazeColors[0i][3u];
        let _e693 = r_3;
        param_199 = _e693;
        let _e694 = pitch_3;
        param_200 = _e694;
        let _e695 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_199), (&param_200));
        param_201 = _e695;
        param_202 = 0f;
        let _e696 = (*roughness_4);
        param_203 = _e696;
        let _e697 = grid_2;
        param_204 = _e697;
        let _e698 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_201), (&param_202), (&param_203), (&param_204));
        let _e700 = prefiltered;
        prefiltered = (_e700 + (_e698 * ((_e684 * _e685) * (1f - _e690))));
        let _e702 = rest;
        let _e703 = intensity;
        let _e705 = (*n_14);
        param_205 = _e705;
        let _e706 = pitch_3;
        param_206 = _e706;
        let _e707 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_205), (&param_206));
        param_207 = _e707;
        param_208 = 0f;
        let _e708 = grid_2;
        param_209 = _e708;
        let _e709 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_207), (&param_208), (&param_209));
        let _e711 = irradianceOverPi;
        irradianceOverPi = (_e711 + (_e709 * (_e702 * _e703)));
    }
    let _e714 = baked[3u];
    if (_e714 > 0f) {
        let _e716 = baked;
        let _e719 = irradianceOverPi;
        dark = min(1f, (dot(_e716.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e719, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e724 = dark;
        let _e726 = baked[3u];
        let _e728 = prefiltered;
        prefiltered = (_e728 * mix(1f, _e724, _e726));
        let _e730 = irradianceOverPi;
        let _e731 = baked;
        let _e734 = baked[3u];
        irradianceOverPi = mix(_e730, _e731.xyz, vec3(_e734));
    }
    let _e737 = (*n_14);
    param_210 = _e737;
    let _e738 = r_3;
    param_211 = _e738;
    let _e739 = (*roughness_4);
    param_212 = _e739;
    let _e740 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
    liveLight = _e740;
    let _e741 = mirrorShare;
    let _e744 = traced[3u];
    traced[3u] = (_e744 * (1f - _e741));
    let _e747 = prefiltered;
    let _e749 = liveLight[3u];
    let _e752 = liveLight;
    let _e755 = traced;
    let _e758 = traced[3u];
    prefiltered = mix(((_e747 * (1f - _e749)) + _e752.xyz), _e755.xyz, vec3(_e758));
    let _e761 = (*n_14);
    let _e762 = (*v_7);
    let _e765 = (*roughness_4);
    param_213 = vec2<f32>(clamp(dot(_e761, _e762), 0f, 1f), _e765);
    let _e767 = pitch_3;
    param_214 = _e767;
    let _e768 = innerTile_u0028_vf2_u003b_f1_u003b((&param_213), (&param_214));
    lut = _e768;
    let _e769 = lut;
    let _e771 = grid_2;
    let _e773 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e769 + vec2<f32>(0f, 7f)) / _e771), 0f);
    ab_1 = _e773.xy;
    let _e775 = (*base_2);
    let _e776 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e775, vec3(_e776));
    let _e779 = f0_;
    let _e781 = ab_1[0u];
    let _e784 = ab_1[1u];
    let _e785 = (*metallic_1);
    f_6 = ((_e779 * _e781) + vec3((_e784 * mix(1f, 1f, _e785))));
    let _e790 = (*ao_1);
    let _e791 = prefiltered;
    let _e793 = f_6;
    (*reflection_1) = ((_e791 * _e790) * _e793);
    let _e795 = (*reflection_1);
    let _e796 = (*ao_1);
    let _e797 = irradianceOverPi;
    let _e799 = (*base_2);
    let _e801 = (*metallic_1);
    let _e804 = f_6;
    return (_e795 + ((((_e797 * _e796) * _e799) * (1f - _e801)) * (vec3(1f) - _e804)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e438 = (*areaShare);
    (*areaShare) = clamp(_e438, 0.000001f, 0.9999f);
    let _e440 = (*upright);
    let _e441 = (*upright);
    let _e443 = (*areaShare);
    if ((_e440 * _e441) > _e443) {
        let _e445 = (*upright);
        return max(_e445, 0f);
    }
    let _e447 = (*upright);
    let _e448 = (*upright);
    areaSlope = sqrt(max((1f - (_e447 * _e448)), 0.000001f));
    let _e453 = (*areaShare);
    areaCot = sqrt(((1f / _e453) - 1f));
    let _e457 = areaCot;
    let _e459 = (*upright);
    let _e461 = areaSlope;
    areaCut = clamp(((-(_e457) * _e459) / _e461), -1f, 1f);
    let _e464 = areaSlope;
    let _e465 = areaCut;
    let _e466 = areaCut;
    areaChord = (_e464 * sqrt((1f - (_e465 * _e466))));
    let _e471 = (*upright);
    let _e472 = areaCut;
    let _e475 = areaCot;
    let _e476 = areaChord;
    let _e479 = (*areaShare);
    let _e481 = areaChord;
    let _e482 = areaCot;
    areaSum = ((((_e471 * acos(_e472)) - (_e475 * _e476)) * _e479) + atan2(_e481, _e482));
    let _e485 = areaSum;
    let _e486 = (*areaShare);
    return max(0f, (_e485 / (3.1415927f * _e486)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_41: f32;

    let _e436 = (*a_5);
    let _e437 = (*b_3);
    areaPerp = cross(_e436, _e437);
    let _e439 = areaPerp;
    areaSine = length(_e439);
    let _e441 = areaPerp;
    let _e442 = areaSine;
    if (_e442 > 0.0001f) {
        let _e444 = areaSine;
        let _e445 = (*a_5);
        let _e446 = (*b_3);
        let _e449 = areaSine;
        local_41 = (atan2(_e444, dot(_e445, _e446)) / _e449);
    } else {
        local_41 = 1f;
    }
    let _e451 = local_41;
    return (_e441 * _e451);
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

    let _e448 = (*areaCenter);
    let _e449 = (*areaSide);
    let _e451 = (*areaRise);
    a_6 = normalize(((_e448 - _e449) - _e451));
    let _e454 = (*areaCenter);
    let _e455 = (*areaSide);
    let _e457 = (*areaRise);
    b_4 = normalize(((_e454 + _e455) - _e457));
    let _e460 = (*areaCenter);
    let _e461 = (*areaSide);
    let _e463 = (*areaRise);
    c_9 = normalize(((_e460 + _e461) + _e463));
    let _e466 = (*areaCenter);
    let _e467 = (*areaSide);
    let _e469 = (*areaRise);
    d_23 = normalize(((_e466 - _e467) + _e469));
    let _e472 = a_6;
    param_215 = _e472;
    let _e473 = b_4;
    param_216 = _e473;
    let _e474 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_215), (&param_216));
    let _e475 = b_4;
    param_217 = _e475;
    let _e476 = c_9;
    param_218 = _e476;
    let _e477 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_217), (&param_218));
    let _e479 = c_9;
    param_219 = _e479;
    let _e480 = d_23;
    param_220 = _e480;
    let _e481 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_219), (&param_220));
    let _e483 = d_23;
    param_221 = _e483;
    let _e484 = a_6;
    param_222 = _e484;
    let _e485 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_221), (&param_222));
    total_1 = ((((_e474 + _e477) + _e481) + _e485) * 0.5f);
    let _e488 = total_1;
    let _e489 = (*areaCenter);
    if (dot(_e488, _e489) < 0f) {
        let _e492 = total_1;
        local_42 = -(_e492);
    } else {
        let _e494 = total_1;
        local_42 = _e494;
    }
    let _e495 = local_42;
    return _e495;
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

    let _e484 = (*v_8);
    let _e486 = (*n_15);
    areaMirror = reflect(-(_e484), _e486);
    let _e488 = areaMirror;
    let _e489 = (*areaFacing);
    slant_1 = dot(_e488, _e489);
    let _e491 = (*areaCenter_1);
    let _e492 = (*areaFacing);
    areaAhead = dot(_e491, _e492);
    let _e494 = slant_1;
    if (_e494 < -0.0001f) {
        let _e496 = areaAhead;
        let _e497 = slant_1;
        local_43 = (_e496 / _e497);
    } else {
        let _e499 = (*areaCenter_1);
        local_43 = (10000f * length(_e499));
    }
    let _e502 = local_43;
    reach_4 = _e502;
    let _e503 = areaMirror;
    let _e504 = reach_4;
    let _e506 = (*areaCenter_1);
    areaPoint = ((_e503 * _e504) - _e506);
    let _e508 = (*areaCenter_1);
    let _e509 = (*areaSide_1);
    let _e510 = areaPoint;
    let _e511 = (*areaSide_1);
    let _e513 = (*areaSide_1);
    let _e514 = (*areaSide_1);
    let _e520 = (*areaRise_1);
    let _e521 = areaPoint;
    let _e522 = (*areaRise_1);
    let _e524 = (*areaRise_1);
    let _e525 = (*areaRise_1);
    nearest_1 = ((_e508 + (_e509 * clamp((dot(_e510, _e511) / dot(_e513, _e514)), -1f, 1f))) + (_e520 * clamp((dot(_e521, _e522) / dot(_e524, _e525)), -1f, 1f)));
    let _e531 = nearest_1;
    l_3 = normalize(_e531);
    let _e533 = (*v_8);
    let _e534 = l_3;
    param_223 = (_e533 + _e534);
    let _e536 = (*n_15);
    param_224 = _e536;
    let _e537 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    h_4 = _e537;
    let _e538 = (*n_15);
    let _e539 = l_3;
    nl = clamp(dot(_e538, _e539), 0f, 1f);
    let _e542 = (*n_15);
    let _e543 = (*v_8);
    nv_1 = clamp(dot(_e542, _e543), 0f, 1f);
    let _e546 = (*n_15);
    let _e547 = h_4;
    nh = clamp(dot(_e546, _e547), 0f, 1f);
    let _e550 = (*v_8);
    let _e551 = h_4;
    vh = clamp(dot(_e550, _e551), 0f, 1f);
    let _e554 = (*roughness_5);
    let _e555 = (*roughness_5);
    let _e557 = (*roughness_5);
    let _e559 = (*roughness_5);
    a2_ = (((_e554 * _e555) * _e557) * _e559);
    let _e561 = nh;
    let _e562 = nh;
    let _e565 = a2_;
    let _e566 = nh;
    let _e568 = nh;
    f_7 = ((1f - (_e561 * _e562)) + ((_e565 * _e566) * _e568));
    let _e571 = nl;
    let _e572 = nv_1;
    let _e573 = nv_1;
    let _e575 = a2_;
    let _e578 = a2_;
    let _e582 = nv_1;
    let _e583 = nl;
    let _e584 = nl;
    let _e586 = a2_;
    let _e589 = a2_;
    smith = ((_e571 * sqrt((((_e572 * _e573) * (1f - _e575)) + _e578))) + (_e582 * sqrt((((_e583 * _e584) * (1f - _e586)) + _e589))));
    let _e594 = smith;
    if (_e594 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e596 = a2_;
    let _e597 = f_7;
    let _e599 = f_7;
    let _e602 = smith;
    let _e605 = nl;
    areaLobe = (((_e596 / ((3.1415927f * _e597) * _e599)) * (0.5f / _e602)) * _e605);
    let _e607 = areaLobe;
    let _e608 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e607 * _e608), 50f))));
    let _e614 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e614);
    let _e616 = areaRough;
    if (_e616 < 1f) {
        let _e618 = (*v_8);
        let _e619 = (*n_15);
        let _e622 = (*n_15)[0u];
        if (abs(_e622) < 0.9f) {
            let _e625 = (*n_15);
            local_44 = normalize(cross(_e625, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e628 = (*n_15);
            local_44 = normalize(cross(_e628, vec3<f32>(0f, 1f, 0f)));
        }
        param_225 = cross(_e618, _e619);
        let _e631 = local_44;
        param_226 = _e631;
        let _e632 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
        areaAcross = _e632;
        let _e633 = (*roughness_5);
        let _e635 = (*roughness_5);
        areaWide = ((2f * _e633) * _e635);
        let _e637 = areaWide;
        let _e638 = nv_1;
        areaNarrow = (_e637 * max(_e638, 0.05f));
        let _e641 = areaAcross;
        let _e642 = areaWide;
        let _e644 = (_e641 / vec3(_e642));
        let _e645 = areaAcross;
        let _e646 = areaMirror;
        let _e648 = areaNarrow;
        let _e650 = (cross(_e645, _e646) / vec3(_e648));
        let _e651 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e644.x, _e644.y, _e644.z), vec3<f32>(_e650.x, _e650.y, _e650.z), vec3<f32>(_e651.x, _e651.y, _e651.z)));
        let _e666 = areaSqueeze;
        let _e667 = (*areaCenter_1);
        let _e669 = areaSqueeze;
        let _e670 = (*areaSide_1);
        let _e672 = areaSqueeze;
        let _e673 = (*areaRise_1);
        param_227 = (_e666 * _e667);
        param_228 = (_e669 * _e670);
        param_229 = (_e672 * _e673);
        let _e675 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_227), (&param_228), (&param_229));
        areaGathered = _e675;
        let _e676 = areaGathered;
        areaShare_1 = length(_e676);
        let _e678 = areaSqueeze;
        let _e679 = l_3;
        areaToward = (_e678 * _e679);
        let _e681 = areaToward;
        let _e682 = areaToward;
        areaSpread = dot(_e681, _e682);
        let _e685 = areaToward[2u];
        let _e687 = areaWide;
        let _e689 = areaNarrow;
        let _e691 = areaSpread;
        let _e693 = areaSpread;
        areaDensity = (max(_e685, 0f) / ((((3.1415927f * _e687) * _e689) * _e691) * _e693));
        let _e696 = areaShare_1;
        if (_e696 > 0.000000001f) {
            let _e698 = areaShare_1;
            let _e701 = areaGathered[2u];
            let _e702 = areaShare_1;
            let _e704 = areaShare_1;
            param_230 = (_e701 / _e702);
            param_231 = (_e704 / 3.1415927f);
            let _e706 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_230), (&param_231));
            let _e708 = areaLobe;
            let _e709 = areaDensity;
            local_45 = (((_e698 / 3.1415927f) * _e706) * min((_e708 / max(_e709, 0.000000001f)), 1.5f));
        } else {
            local_45 = 0f;
        }
        let _e714 = local_45;
        areaInLobe = _e714;
        let _e715 = areaInLobe;
        let _e716 = areaFilled;
        let _e717 = areaRough;
        areaFilled = mix(_e715, _e716, _e717);
    }
    let _e719 = vh;
    schlick = pow((1f - _e719), 5f);
    let _e722 = schlick;
    let _e727 = (*base_3);
    let _e728 = schlick;
    let _e731 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e722)))), mix(_e727, vec3<f32>(1f, 1f, 1f), vec3(_e728)), vec3(_e731));
    let _e734 = areaFresnel;
    let _e735 = (*highlight);
    let _e736 = areaFilled;
    let _e739 = (*solidAngle);
    return (_e734 * (((_e735 * _e736) * 3.1415927f) / max(_e739, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e432 = (*index_2);
    let _e434 = (*index_2);
    let _e438 = textureLoad(localLightDataTexture, vec2<i32>((_e432 & 255i), (_e434 >> u32(8i))), 0i);
    return _e438;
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
    var phi_2788_: bool;
    var phi_2807_: bool;

    let _e459 = unnamed_1.localLights[1i][3u];
    let _e461 = (*i_9);
    let _e465 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e459) + (3i * (_e461 - i32(_e465))));
    let _e470 = (*ray_1);
    let _e472 = smokeMore;
    param_232 = (_e472 + 1i);
    let _e474 = lightTexel_u0028_i1_u003b((&param_232));
    let _e477 = smokeMore;
    param_233 = (_e477 + 2i);
    let _e479 = lightTexel_u0028_i1_u003b((&param_233));
    at_11 = ((length(_e470) - _e474.w) * _e479.w);
    let _e482 = at_11;
    if (_e482 <= 0f) {
        return 1f;
    }
    let _e484 = (*ray_1);
    let _e486 = (*ray_1)[0u];
    let _e489 = (*ray_1)[1u];
    let _e493 = (*ray_1)[2u];
    o_1 = (_e484 / vec3(max(((abs(_e486) + abs(_e489)) + abs(_e493)), 0.000000001f)));
    let _e500 = o_1[2u];
    if (_e500 >= 0f) {
        let _e502 = o_1;
        local_46 = _e502.xy;
    } else {
        let _e504 = o_1;
        let _e510 = o_1[0u];
        let _e514 = o_1[1u];
        local_46 = ((vec2(1f) - abs(_e504.yx)) * vec2<f32>(select(-1f, 1f, (_e510 >= 0f)), select(-1f, 1f, (_e514 >= 0f))));
    }
    let _e519 = local_46;
    q_16 = _e519;
    let _e520 = q_16;
    uv_8 = ((((_e520 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e527 = uv_8;
    first_1 = floor(_e527);
    let _e529 = uv_8;
    let _e530 = first_1;
    f_8 = (_e529 - _e530);
    let _e535 = unnamed_1.smokeMap[3i][0u];
    let _e537 = (*smokeSlot);
    let _e550 = unnamed_1.smokeMap[3i][1u];
    let _e552 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e535) + (128i * (_e537 - (i32(floor((f32(_e537) / f32(2i)))) * 2i)))), (i32(_e550) + (64i * (_e552 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e557 = n_16;
        if (_e557 < 4i) {
            let _e559 = n_16;
            let _e561 = n_16;
            smokeStep_1 = vec2<i32>((_e559 & 1i), (_e561 >> u32(1i)));
            let _e565 = first_1;
            let _e567 = smokeStep_1;
            texel_5 = (vec2<i32>(_e565) + _e567);
            let _e570 = smokeStep_1[0u];
            if (_e570 == 1i) {
                let _e573 = f_8[0u];
                local_47 = _e573;
            } else {
                let _e575 = f_8[0u];
                local_47 = (1f - _e575);
            }
            let _e577 = local_47;
            let _e579 = smokeStep_1[1u];
            if (_e579 == 1i) {
                let _e582 = f_8[1u];
                local_48 = _e582;
            } else {
                let _e584 = f_8[1u];
                local_48 = (1f - _e584);
            }
            let _e586 = local_48;
            share_2 = (_e577 * _e586);
            let _e589 = texel_5[0u];
            let _e590 = (_e589 < 0i);
            phi_2788_ = _e590;
            if !(_e590) {
                let _e593 = texel_5[0u];
                phi_2788_ = (_e593 > 63i);
            }
            let _e596 = phi_2788_;
            if _e596 {
                let _e598 = texel_5[0u];
                let _e601 = texel_5[1u];
                texel_5 = vec2<i32>(clamp(_e598, 0i, 63i), (63i - _e601));
            }
            let _e605 = texel_5[1u];
            let _e606 = (_e605 < 0i);
            phi_2807_ = _e606;
            if !(_e606) {
                let _e609 = texel_5[1u];
                phi_2807_ = (_e609 > 63i);
            }
            let _e612 = phi_2807_;
            if _e612 {
                let _e614 = texel_5[0u];
                let _e617 = texel_5[1u];
                texel_5 = vec2<i32>((63i - _e614), clamp(_e617, 0i, 63i));
            }
            let _e620 = origin_2;
            let _e621 = texel_5;
            texel_5 = (_e620 + (clamp(_e621, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e625 = share_2;
            let _e626 = texel_5;
            let _e627 = textureLoad(localLightDataTexture, _e626, 0i);
            let _e629 = smokeNear_2;
            smokeNear_2 = (_e629 + (_e627 * _e625));
            let _e631 = share_2;
            let _e632 = texel_5;
            let _e634 = textureLoad(localLightDataTexture, (_e632 + vec2<i32>(1i, 0i)), 0i);
            let _e636 = smokeFar_2;
            smokeFar_2 = (_e636 + (_e634 * _e631));
            continue;
        } else {
            break;
        }
        continuing {
            let _e638 = n_16;
            n_16 = (_e638 + 1i);
        }
    }
    let _e640 = smokeNear_2;
    param_234 = _e640;
    let _e641 = smokeFar_2;
    param_235 = _e641;
    let _e642 = at_11;
    param_236 = _e642;
    let _e643 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
    return _e643;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_12: i32;
    var param_237: i32;
    var param_238: i32;
    var param_239: i32;
    var param_240: i32;

    let _e440 = unnamed_1.localLights[0i][0u];
    let _e443 = (*tile_1);
    at_12 = ((4i * i32(_e440)) + (4i * _e443));
    let _e446 = at_12;
    param_237 = _e446;
    let _e447 = lightTexel_u0028_i1_u003b((&param_237));
    let _e448 = at_12;
    param_238 = (_e448 + 1i);
    let _e450 = lightTexel_u0028_i1_u003b((&param_238));
    let _e451 = at_12;
    param_239 = (_e451 + 2i);
    let _e453 = lightTexel_u0028_i1_u003b((&param_239));
    let _e454 = at_12;
    param_240 = (_e454 + 3i);
    let _e456 = lightTexel_u0028_i1_u003b((&param_240));
    return mat4x4<f32>(vec4<f32>(_e447.x, _e447.y, _e447.z, _e447.w), vec4<f32>(_e450.x, _e450.y, _e450.z, _e450.w), vec4<f32>(_e453.x, _e453.y, _e453.z, _e453.w), vec4<f32>(_e456.x, _e456.y, _e456.z, _e456.w));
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
    var phi_4538_: bool;
    var phi_4549_: bool;

    let _e480 = textureDimensions(localShadowMapTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e480));
    let _e484 = size_6[0u];
    tile_2 = vec2((_e484 / 6f));
    let _e487 = (*setting);
    slot = (i32(_e487) - 1i);
    let _e491 = size_6[1u];
    let _e493 = tile_2[1u];
    rows = i32(((_e491 / _e493) + 0.5f));
    let _e497 = (*distanceToLight);
    let _e500 = tile_2[0u];
    footprint = ((2f * _e497) / _e500);
    let _e502 = (*shadowSpread);
    let _e503 = footprint;
    footprint = (_e503 * _e502);
    let _e505 = surfaceNormal_1;
    param_241 = _e505;
    param_242 = vec3<f32>(0f, 1f, 0f);
    let _e506 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    normal = _e506;
    let _e507 = normal;
    let _e508 = (*l_4);
    nl_1 = dot(_e507, _e508);
    let _e510 = nl_1;
    if (_e510 < 0f) {
        let _e512 = normal;
        normal = -(_e512);
    }
    let _e514 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e514 > 1f));
    let _e517 = world_1;
    let _e518 = shadowOffset;
    let _e520 = footprint;
    let _e521 = normal;
    let _e522 = nl_1;
    let _e523 = nl_1;
    let _e529 = towardLight;
    let _e530 = (*l_4);
    receiver = ((_e517 + _e518) + (((_e521 * sqrt(max(0f, (1f - (_e522 * _e523))))) + (_e530 * _e529)) * _e520));
    let _e535 = (*spot_2);
    if _e535 {
        local_49 = 0i;
    } else {
        let _e536 = receiver;
        let _e537 = (*position);
        param_243 = (_e536 - _e537);
        let _e539 = pointFace_u0028_vf3_u003b((&param_243));
        local_49 = _e539;
    }
    let _e540 = local_49;
    face_3 = _e540;
    let _e541 = slot;
    let _e542 = rows;
    let _e544 = face_3;
    let _e546 = slot;
    let _e547 = rows;
    cell_2 = vec2<i32>(((_e541 / _e542) + _e544), (_e546 - (i32(floor((f32(_e546) / f32(_e547)))) * _e547)));
    let _e557 = cell_2[1u];
    let _e560 = cell_2[0u];
    param_244 = ((6i * _e557) + _e560);
    let _e562 = localShadowMatrix_u0028_i1_u003b((&param_244));
    let _e563 = receiver;
    clip_4 = (_e562 * vec4<f32>(_e563.x, _e563.y, _e563.z, 1f));
    let _e570 = clip_4[3u];
    if (_e570 <= 0f) {
        return 1f;
    }
    let _e572 = clip_4;
    let _e575 = clip_4[3u];
    p_13 = (_e572.xyz / vec3(_e575));
    let _e579 = p_13[2u];
    let _e580 = (_e579 < 0f);
    phi_4538_ = _e580;
    if !(_e580) {
        let _e583 = p_13[2u];
        phi_4538_ = (_e583 > 1f);
    }
    let _e586 = phi_4538_;
    phi_4549_ = _e586;
    if !(_e586) {
        let _e588 = p_13;
        phi_4549_ = any((abs(_e588.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e594 = phi_4549_;
    if _e594 {
        return 1f;
    }
    let _e595 = p_13;
    uv_9 = ((_e595.xy * 0.5f) + vec2(0.5f));
    let _e601 = uv_9[1u];
    uv_9[1u] = (1f - _e601);
    let _e604 = uv_9;
    let _e605 = tile_2;
    texel_6 = ((_e604 * _e605) - vec2(0.5f));
    let _e609 = texel_6;
    first_2 = (floor(_e609) + vec2(0.5f));
    let _e613 = tile_2;
    let _e614 = cell_2;
    origin_3 = (_e613 * vec2<f32>(_e614));
    let _e617 = origin_3;
    let _e618 = first_2;
    let _e619 = tile_2;
    let _e624 = size_6;
    lo_5 = ((_e617 + clamp(_e618, vec2<f32>(0.5f, 0.5f), (_e619 - vec2(0.5f)))) / _e624);
    let _e626 = origin_3;
    let _e627 = first_2;
    let _e630 = tile_2;
    let _e635 = size_6;
    hi_5 = ((_e626 + clamp((_e627 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e630 - vec2(0.5f)))) / _e635);
    let _e637 = texel_6;
    f_9 = fract(_e637);
    let _e640 = p_13[2u];
    z_3 = (_e640 - 0.0000005f);
    let _e642 = lo_5;
    let _e643 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e642, 0f);
    let _e646 = hi_5[0u];
    let _e648 = lo_5[1u];
    let _e650 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e646, _e648), 0f);
    let _e653 = lo_5[0u];
    let _e655 = hi_5[1u];
    let _e657 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e653, _e655), 0f);
    let _e659 = hi_5;
    let _e660 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e659, 0f);
    storedDepth = vec4<f32>(_e643.x, _e650.x, _e657.x, _e660.x);
    let _e663 = entersSurface_u0028_();
    lightEnters_2 = _e663;
    let _e664 = lightEnters_2;
    if _e664 {
        let _e666 = cell_2[1u];
        let _e669 = cell_2[0u];
        param_245 = ((6i * _e666) + _e669);
        let _e671 = localShadowMatrix_u0028_i1_u003b((&param_245));
        m_1 = _e671;
        let _e674 = m_1[0][2u];
        let _e677 = m_1[1][2u];
        let _e680 = m_1[2][2u];
        alongZ = vec3<f32>(_e674, _e677, _e680);
        let _e684 = m_1[0][3u];
        let _e687 = m_1[1][3u];
        let _e690 = m_1[2][3u];
        alongW = vec3<f32>(_e684, _e687, _e690);
        let _e692 = alongZ;
        let _e693 = alongW;
        let _e695 = alongW;
        let _e696 = alongW;
        slope_1 = (dot(_e692, _e693) / dot(_e695, _e696));
        let _e701 = m_1[3][2u];
        let _e702 = slope_1;
        let _e705 = m_1[3][3u];
        start_3 = (_e701 - (_e702 * _e705));
        let _e709 = clip_4[3u];
        let _e710 = start_3;
        let _e711 = storedDepth;
        let _e712 = slope_1;
        gap_5 = (vec4(_e709) - (vec4(_e710) / min((_e711 - vec4(_e712)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e721 = gap_5[0u];
        param_246 = _e721;
        let _e722 = pastOccluder_u0028_f1_u003b((&param_246));
        a_7 = _e722;
        let _e724 = gap_5[1u];
        param_247 = _e724;
        let _e725 = pastOccluder_u0028_f1_u003b((&param_247));
        b_5 = _e725;
        let _e727 = gap_5[2u];
        param_248 = _e727;
        let _e728 = pastOccluder_u0028_f1_u003b((&param_248));
        c_10 = _e728;
        let _e730 = gap_5[3u];
        param_249 = _e730;
        let _e731 = pastOccluder_u0028_f1_u003b((&param_249));
        d_24 = _e731;
    } else {
        let _e732 = z_3;
        let _e734 = storedDepth[0u];
        a_7 = step(_e732, _e734);
        let _e736 = z_3;
        let _e738 = storedDepth[1u];
        b_5 = step(_e736, _e738);
        let _e740 = z_3;
        let _e742 = storedDepth[2u];
        c_10 = step(_e740, _e742);
        let _e744 = z_3;
        let _e746 = storedDepth[3u];
        d_24 = step(_e744, _e746);
    }
    let _e748 = a_7;
    let _e749 = b_5;
    let _e751 = f_9[0u];
    let _e753 = c_10;
    let _e754 = d_24;
    let _e756 = f_9[0u];
    let _e759 = f_9[1u];
    let _e761 = (*setting);
    return mix(mix(mix(_e748, _e749, _e751), mix(_e753, _e754, _e756), _e759), 1f, fract(_e761));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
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
    var local_50: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e455 = (*v_9);
    let _e456 = (*l_5);
    param_250 = (_e455 + _e456);
    let _e458 = (*n_17);
    param_251 = _e458;
    let _e459 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
    h_5 = _e459;
    let _e460 = (*n_17);
    let _e461 = (*l_5);
    nl_2 = clamp(dot(_e460, _e461), 0f, 1f);
    let _e464 = (*n_17);
    let _e465 = (*v_9);
    nv_2 = clamp(dot(_e464, _e465), 0f, 1f);
    let _e468 = (*n_17);
    let _e469 = h_5;
    nh_1 = clamp(dot(_e468, _e469), 0f, 1f);
    let _e472 = (*v_9);
    let _e473 = h_5;
    vh_1 = clamp(dot(_e472, _e473), 0f, 1f);
    let _e476 = (*roughness_6);
    let _e477 = (*roughness_6);
    alpha = (_e476 * _e477);
    let _e479 = alpha;
    let _e480 = alpha;
    a2_1 = (_e479 * _e480);
    let _e482 = nh_1;
    let _e483 = nh_1;
    let _e486 = a2_1;
    let _e487 = nh_1;
    let _e489 = nh_1;
    f_10 = ((1f - (_e482 * _e483)) + ((_e486 * _e487) * _e489));
    let _e492 = a2_1;
    let _e493 = f_10;
    let _e495 = f_10;
    distribution = (_e492 / ((3.1415927f * _e493) * _e495));
    let _e498 = nl_2;
    let _e499 = nv_2;
    let _e500 = nv_2;
    let _e502 = a2_1;
    let _e505 = a2_1;
    let _e509 = nv_2;
    let _e510 = nl_2;
    let _e511 = nl_2;
    let _e513 = a2_1;
    let _e516 = a2_1;
    smith_1 = ((_e498 * sqrt((((_e499 * _e500) * (1f - _e502)) + _e505))) + (_e509 * sqrt((((_e510 * _e511) * (1f - _e513)) + _e516))));
    let _e521 = smith_1;
    if (_e521 > 0f) {
        let _e523 = (*highlight_1);
        let _e524 = distribution;
        let _e526 = smith_1;
        local_50 = ((_e523 * _e524) * (0.5f / _e526));
    } else {
        local_50 = 0f;
    }
    let _e529 = local_50;
    specular = _e529;
    let _e530 = vh_1;
    schlick_1 = pow((1f - _e530), 5f);
    let _e533 = (*base_4);
    let _e536 = specular;
    let _e538 = schlick_1;
    dielectric = mix((_e533 / vec3(3.1415927f)), vec3(_e536), vec3((1f * (0.04f + (0.96f * _e538)))));
    let _e544 = (*base_4);
    let _e545 = schlick_1;
    let _e548 = specular;
    metal = (mix(_e544, vec3<f32>(1f, 1f, 1f), vec3(_e545)) * _e548);
    let _e550 = nl_2;
    let _e552 = dielectric;
    let _e553 = metal;
    let _e554 = (*metallic_3);
    return (mix(_e552, _e553, vec3(_e554)) * (3.1415927f * _e550));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e435 = (*scatter)[0u];
    let _e437 = (*scatter)[1u];
    let _e439 = (*scatter)[2u];
    mostScatter = max(_e435, max(_e437, _e439));
    let _e442 = (*shadow_1);
    let _e445 = mostScatter;
    let _e446 = (*scatter);
    return pow(vec3(max(_e442, 0.00001f)), clamp((vec3(_e445) / max(_e446, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_6: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_254: vec3<f32>;
    var param_255: f32;
    var param_256: f32;
    var param_257: f32;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;

    let _e453 = (*v_10);
    let _e454 = (*l_6);
    param_252 = (_e453 + _e454);
    let _e456 = (*n_18);
    param_253 = _e456;
    let _e457 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
    h_6 = _e457;
    let _e458 = (*n_18);
    let _e459 = (*l_6);
    let _e462 = (*smoothNormal);
    let _e463 = (*l_6);
    let _e466 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e458, _e459)), vec3(dot(_e462, _e463)), min((_e466 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e470 = facing_1;
    let _e471 = (*scatter_1);
    let _e473 = (*scatter_1);
    wrapLight = clamp(((_e470 + _e471) / (vec3(1f) + _e473)), vec3(0f), vec3(1f));
    let _e480 = wrapLight;
    let _e482 = (*scatter_1);
    let _e486 = (*scatter_1);
    let _e490 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e480, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e482)) * (vec3(2f) + _e486)) / (vec3(2f) + (_e490 * 2f)));
    let _e495 = (*v_10);
    let _e496 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e495, _e496), 0f, 1f)), 5f))));
    let _e504 = (*base_5);
    let _e505 = fresnel;
    let _e508 = wrapDiffuse;
    param_254 = vec3<f32>(0f, 0f, 0f);
    param_255 = 0f;
    let _e510 = (*roughness_7);
    param_256 = _e510;
    let _e511 = (*highlight_2);
    param_257 = _e511;
    let _e512 = (*n_18);
    param_258 = _e512;
    let _e513 = (*v_10);
    param_259 = _e513;
    let _e514 = (*l_6);
    param_260 = _e514;
    let _e515 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_254), (&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
    return (((_e504 * (1f - _e505)) * _e508) + _e515);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e433 = (*width_1);
    let _e435 = (*offset_13);
    let _e437 = (*offset_13);
    let _e439 = (*width_1);
    let _e440 = (*width_1);
    return ((0.3989423f / _e433) * exp((((-0.5f * _e435) * _e437) / (_e439 * _e440))));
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
    var light_10: vec3<f32>;
    var param_261: f32;
    var param_262: f32;
    var bentIndex: f32;
    var h_7: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_263: f32;
    var param_264: f32;
    var edge_4: f32;
    var param_265: f32;
    var param_266: f32;
    var facing_2: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e467 = (*highlight_3);
    (*highlight_3) = (_e467 * 1f);
    let _e469 = (*t_3);
    let _e470 = (*l_7);
    sinL = clamp(dot(_e469, _e470), -1f, 1f);
    let _e473 = (*t_3);
    let _e474 = (*v_11);
    sinV = clamp(dot(_e473, _e474), -1f, 1f);
    let _e477 = sinV;
    let _e479 = sinL;
    cosD = cos((0.5f * abs((asin(_e477) - asin(_e479)))));
    let _e485 = (*l_7);
    let _e486 = sinL;
    let _e487 = (*t_3);
    lAcross = (_e485 - (_e487 * _e486));
    let _e490 = (*v_11);
    let _e491 = sinV;
    let _e492 = (*t_3);
    vAcross = (_e490 - (_e492 * _e491));
    let _e495 = lAcross;
    let _e496 = vAcross;
    let _e498 = lAcross;
    let _e499 = lAcross;
    let _e501 = vAcross;
    let _e502 = vAcross;
    cosPhi = (dot(_e495, _e496) * inverseSqrt(((dot(_e498, _e499) * dot(_e501, _e502)) + 0.000001f)));
    let _e508 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e508)), 0f, 1f));
    let _e513 = (*roughness_8);
    let _e514 = (*roughness_8);
    width_2 = max((_e513 * _e514), 0.03f);
    let _e519 = unnamed.drawFiber[1u];
    scaleLean = _e519;
    let _e520 = sinL;
    let _e521 = sinV;
    sinSum = (_e520 + _e521);
    let _e523 = (*v_11);
    let _e524 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e523, _e524))), 0f, 1f))), 5f);
    let _e532 = (*base_6);
    hairPigment = clamp(_e532, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e534 = (*highlight_3);
    let _e535 = sinSum;
    let _e536 = scaleLean;
    let _e539 = width_2;
    param_261 = _e539;
    param_262 = (_e535 + (2f * _e536));
    let _e540 = strandLobe_u0028_f1_u003b_f1_u003b((&param_261), (&param_262));
    let _e543 = cosHalf;
    let _e545 = grazeWeight;
    light_10 = vec3(((((_e534 * _e540) * 0.25f) * _e543) * (0.0465f + (0.9535f * _e545))));
    let _e550 = cosD;
    let _e552 = cosD;
    bentIndex = ((1.19f / _e550) + (0.36f * _e552));
    let _e555 = cosPhi;
    let _e558 = bentIndex;
    let _e561 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e555)) / _e558)) * _e561);
    let _e563 = cosD;
    let _e564 = h_7;
    let _e565 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e563 * sqrt(clamp((1f - (_e564 * _e565)), 0f, 1f)))), 5f))));
    let _e576 = hairPigment;
    let _e577 = h_7;
    let _e578 = h_7;
    let _e580 = bentIndex;
    let _e581 = bentIndex;
    let _e588 = cosD;
    passOnce = pow(_e576, vec3(((0.5f * sqrt(clamp((1f - ((_e577 * _e578) / (_e580 * _e581))), 0f, 1f))) / _e588)));
    let _e594 = unnamed.drawFiber[0u];
    let _e595 = width_2;
    let _e597 = sinSum;
    let _e598 = scaleLean;
    param_263 = (0.5f * _e595);
    param_264 = (_e597 - _e598);
    let _e600 = strandLobe_u0028_f1_u003b_f1_u003b((&param_263), (&param_264));
    let _e602 = cosPhi;
    let _e607 = passIn;
    let _e609 = passIn;
    let _e611 = passOnce;
    let _e613 = light_10;
    light_10 = (_e613 + (_e611 * ((((_e594 * _e600) * exp(((-3.65f * _e602) - 3.98f))) * _e607) * _e609)));
    let _e615 = cosD;
    edge_4 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e615)), 5f))));
    let _e622 = (*highlight_3);
    let _e623 = width_2;
    let _e625 = sinSum;
    let _e626 = scaleLean;
    param_265 = (2f * _e623);
    param_266 = (_e625 - (4f * _e626));
    let _e629 = strandLobe_u0028_f1_u003b_f1_u003b((&param_265), (&param_266));
    let _e631 = cosPhi;
    let _e636 = edge_4;
    let _e638 = edge_4;
    let _e640 = edge_4;
    let _e643 = hairPigment;
    let _e644 = cosD;
    let _e649 = light_10;
    light_10 = (_e649 + (pow(_e643, vec3((0.8f / _e644))) * (((((_e622 * _e629) * exp(((17f * _e631) - 16.78f))) * _e636) * _e638) * (1f - _e640))));
    let _e651 = vAcross;
    param_267 = _e651;
    let _e652 = (*v_11);
    param_268 = _e652;
    let _e653 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
    facing_2 = _e653;
    let _e654 = facing_2;
    let _e655 = (*l_7);
    wrapLight_1 = clamp(((dot(_e654, _e655) + 1f) * 0.25f), 0f, 1f);
    let _e660 = hairPigment;
    pigmentLuma = max(dot(_e660, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e663 = hairPigment;
    let _e665 = wrapLight_1;
    let _e669 = hairPigment;
    let _e670 = pigmentLuma;
    let _e673 = (*shadow_2);
    let _e678 = light_10;
    light_10 = (_e678 + (((sqrt(_e663) * _e665) / vec3(3.1415927f)) * pow((_e669 / vec3(_e670)), vec3((1f - _e673)))));
    let _e680 = light_10;
    return (max(_e680, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var dx: vec3<f32>;
    var dz: vec3<f32>;
    var first_3: vec2<i32>;
    var track: vec3<f32>;
    var z_4: i32;
    var x_3: i32;
    var texel_7: vec2<i32>;
    var pair: vec4<f32>;
    var level_4: vec2<f32>;
    var local_51: vec2<f32>;

    let _e453 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e453;
    let _e454 = (*p_14);
    let _e459 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e454.xz / vec2(_e459));
    let _e462 = at_13;
    let _e465 = unnamed_1.snowTracks[0i];
    inside_6 = (_e462 - _e465.xy);
    let _e468 = inside_6;
    let _e469 = side_6;
    let _e470 = inside_6;
    border = min(_e468, (vec2(_e469) - _e470));
    let _e475 = border[0u];
    let _e477 = border[1u];
    if (min(_e475, _e477) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e480 = at_13;
    center_2 = floor(_e480);
    let _e482 = at_13;
    let _e483 = center_2;
    f_11 = (_e482 - _e483);
    let _e486 = f_11[0u];
    let _e490 = f_11[0u];
    let _e494 = f_11[0u];
    let _e497 = f_11[0u];
    let _e499 = f_11[0u];
    let _e503 = f_11[0u];
    let _e506 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e486)) * (1f - _e490)), ((0.5f + _e494) - (_e497 * _e499)), ((0.5f * _e503) * _e506));
    let _e510 = f_11[1u];
    let _e514 = f_11[1u];
    let _e518 = f_11[1u];
    let _e521 = f_11[1u];
    let _e523 = f_11[1u];
    let _e527 = f_11[1u];
    let _e530 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e510)) * (1f - _e514)), ((0.5f + _e518) - (_e521 * _e523)), ((0.5f * _e527) * _e530));
    let _e534 = f_11[0u];
    let _e537 = f_11[0u];
    let _e541 = f_11[0u];
    dx = vec3<f32>((_e534 - 1f), (1f - (2f * _e537)), _e541);
    let _e544 = f_11[1u];
    let _e547 = f_11[1u];
    let _e551 = f_11[1u];
    dz = vec3<f32>((_e544 - 1f), (1f - (2f * _e547)), _e551);
    let _e553 = center_2;
    first_3 = (vec2<i32>(_e553) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e557 = z_4;
        if (_e557 < 3i) {
            x_3 = 0i;
            loop {
                let _e559 = x_3;
                if (_e559 < 3i) {
                    let _e561 = first_3;
                    let _e562 = x_3;
                    let _e563 = z_4;
                    let _e566 = side_6;
                    texel_7 = ((_e561 + vec2<i32>(_e562, _e563)) & vec2((i32(_e566) - 1i)));
                    let _e574 = unnamed_1.snowTracks[1i][1u];
                    let _e577 = texel_7[0u];
                    let _e582 = texel_7[1u];
                    let _e584 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e574) + (_e577 >> u32(1i))), _e582), 0i);
                    pair = _e584;
                    let _e586 = texel_7[0u];
                    if ((_e586 & 1i) == 0i) {
                        let _e589 = pair;
                        local_51 = _e589.xy;
                    } else {
                        let _e591 = pair;
                        local_51 = _e591.zw;
                    }
                    let _e593 = local_51;
                    level_4 = _e593;
                    let _e595 = level_4[1u];
                    let _e597 = (*p_14)[1u];
                    if (abs((_e595 - _e597)) > 0.6f) {
                        continue;
                    }
                    let _e602 = level_4[0u];
                    let _e606 = unnamed_1.snowTracks[1i][0u];
                    let _e609 = x_3;
                    let _e611 = dx[_e609];
                    let _e612 = z_4;
                    let _e614 = wz[_e612];
                    let _e616 = x_3;
                    let _e618 = wx[_e616];
                    let _e619 = z_4;
                    let _e621 = dz[_e619];
                    let _e623 = x_3;
                    let _e625 = wx[_e623];
                    let _e626 = z_4;
                    let _e628 = wz[_e626];
                    let _e632 = track;
                    track = (_e632 + (vec3<f32>((_e611 * _e614), (_e618 * _e621), (_e625 * _e628)) * max((_e602 - _e606), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e634 = x_3;
                    x_3 = (_e634 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e636 = z_4;
            z_4 = (_e636 + 1i);
        }
    }
    let _e641 = unnamed_1.snowTracks[0i][2u];
    let _e642 = track;
    let _e645 = (_e642.xy / vec2(_e641));
    track[0u] = _e645.x;
    track[1u] = _e645.y;
    let _e650 = track;
    let _e651 = side_6;
    let _e654 = border[0u];
    let _e656 = border[1u];
    return (_e650 * smoothstep(2f, (0.1f * _e651), min(_e654, _e656)));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_269: vec2<f32>;
    var center_3: vec2<f32>;
    var param_270: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_52: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e447 = layer_5;
        if (_e447 < 2i) {
            let _e449 = (*xz);
            let _e451 = layer_5;
            let _e454 = layer_5;
            p_15 = ((_e449 * 3.1f) + vec2<f32>((f32(_e451) * 17.3f), (f32(_e454) * 7.9f)));
            let _e459 = p_15;
            cell_3 = floor(_e459);
            let _e461 = cell_3;
            let _e462 = layer_5;
            param_269 = (_e461 + vec2((f32(_e462) * 31f)));
            let _e467 = hash21_u0028_vf2_u003b((&param_269));
            seed = _e467;
            let _e468 = cell_3;
            let _e471 = seed;
            let _e472 = cell_3;
            param_270 = (_e472 + vec2(5.7f));
            let _e475 = hash21_u0028_vf2_u003b((&param_270));
            center_3 = ((_e468 + vec2(0.25f)) + (vec2<f32>(_e471, _e475) * 0.5f));
            let _e479 = (*time);
            let _e481 = seed;
            age = fract(((_e479 * 1.1f) + (_e481 * 7.3f)));
            let _e485 = p_15;
            let _e486 = center_3;
            d_25 = (_e485 - _e486);
            let _e488 = d_25;
            r_4 = length(_e488);
            let _e490 = r_4;
            let _e491 = age;
            ring = (_e490 - (_e491 * 0.45f));
            let _e494 = ring;
            let _e497 = ring;
            let _e499 = ring;
            let _e504 = age;
            wave = ((sin((_e494 * 42f)) * exp(((-(_e497) * _e499) * 160f))) * (1f - _e504));
            let _e507 = r_4;
            if (_e507 > 0.0001f) {
                let _e509 = d_25;
                let _e510 = r_4;
                let _e513 = wave;
                local_52 = ((_e509 / vec2(_e510)) * _e513);
            } else {
                local_52 = vec2<f32>(0f, 0f);
            }
            let _e515 = local_52;
            let _e516 = slope_2;
            slope_2 = (_e516 + _e515);
            continue;
        } else {
            break;
        }
        continuing {
            let _e518 = layer_5;
            layer_5 = (_e518 + 1i);
        }
    }
    let _e520 = slope_2;
    return (_e520 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_271: vec3<f32>;
    var cover_3: f32;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: i32;
    var wet: f32;
    var up_1: f32;
    var level_5: f32;
    var snow: f32;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: i32;
    var puddles: f32;
    var local_53: f32;
    var rings: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_278: vec2<f32>;
    var param_279: vec2<f32>;
    var param_280: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_54: vec2<f32>;
    var param_281: vec2<f32>;
    var param_282: f32;
    var track_1: vec3<f32>;
    var local_55: vec3<f32>;
    var param_283: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_284: vec2<f32>;
    var phi_3754_: bool;

    let _e470 = world_1;
    param_271 = _e470;
    let _e471 = shelterCover_u0028_vf3_u003b((&param_271));
    boxes = _e471;
    let _e472 = boxes;
    cover_3 = _e472;
    let _e476 = unnamed_1.weatherData[0i][0u];
    let _e480 = unnamed_1.weatherData[1i][0u];
    let _e485 = unnamed_1.weatherData[0i][1u];
    let _e490 = unnamed_1.weatherData[20i][3u];
    if ((((_e476 + _e480) + _e485) + _e490) > 0f) {
        let _e493 = boxes;
        let _e494 = world_1;
        param_272 = _e494;
        let _e495 = (*geometric);
        param_273 = _e495;
        param_274 = 0i;
        let _e496 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_272), (&param_273), (&param_274));
        cover_3 = max(_e493, _e496);
    }
    let _e501 = unnamed_1.weatherData[0i][0u];
    let _e505 = unnamed_1.weatherData[1i][0u];
    let _e506 = cover_3;
    wet = (mix(_e501, _e505, _e506) * 1f);
    let _e510 = (*geometric)[1u];
    up_1 = clamp(_e510, 0f, 1f);
    let _e512 = up_1;
    level_5 = smoothstep(0.35f, 0.8f, _e512);
    let _e514 = level_5;
    level_5 = (_e514 * 1f);
    snow = 0f;
    let _e516 = level_5;
    let _e517 = (_e516 > 0f);
    phi_3754_ = _e517;
    if _e517 {
        let _e521 = unnamed_1.weatherData[0i][2u];
        let _e525 = unnamed_1.weatherData[1i][1u];
        phi_3754_ = ((_e521 + _e525) > 0f);
    }
    let _e529 = phi_3754_;
    if _e529 {
        let _e533 = unnamed_1.weatherData[0i][2u];
        let _e537 = unnamed_1.weatherData[1i][1u];
        let _e538 = boxes;
        let _e539 = world_1;
        param_275 = _e539;
        let _e540 = (*geometric);
        param_276 = _e540;
        param_277 = 1i;
        let _e541 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_275), (&param_276), (&param_277));
        snow = mix(_e533, _e537, max(_e538, _e541));
    }
    if true {
        let _e547 = unnamed_1.weatherData[0i][1u];
        let _e548 = cover_3;
        local_53 = (_e547 * (1f - _e548));
    } else {
        local_53 = 0f;
    }
    let _e551 = local_53;
    puddles = _e551;
    let _e555 = unnamed_1.weatherData[20i][3u];
    let _e556 = cover_3;
    rings = (_e555 * (1f - _e556));
    let _e559 = wet;
    let _e560 = snow;
    let _e562 = puddles;
    if (max(max(_e559, _e560), _e562) <= 0f) {
        return;
    }
    let _e565 = world_1;
    let _e570 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e565.xz / vec2(max(_e570, 0.001f)));
    let _e574 = xz_1;
    param_278 = _e574;
    let _e575 = noise2_u0028_vf2_u003b((&param_278));
    let _e577 = xz_1;
    param_279 = ((_e577 * 2.7f) + vec2(3.1f));
    let _e581 = noise2_u0028_vf2_u003b((&param_279));
    let _e584 = xz_1;
    param_280 = ((_e584 * 7.3f) + vec2(1.7f));
    let _e588 = noise2_u0028_vf2_u003b((&param_280));
    pattern = (((0.62f * _e575) + (0.26f * _e581)) + (0.12f * _e588));
    let _e591 = wet;
    if (_e591 > 0f) {
        let _e593 = wet;
        let _e594 = up_1;
        let _e598 = pattern;
        w_2 = ((_e593 * (0.45f + (0.55f * _e594))) * (0.85f + (0.3f * _e598)));
        let _e602 = w_2;
        w_2 = clamp(_e602, 0f, 1f);
        let _e604 = w_2;
        let _e606 = (*metallic_4);
        let _e610 = (*base_7);
        (*base_7) = (_e610 * (1f - ((0.5f * _e604) * (1f - _e606))));
        let _e612 = (*roughness_9);
        let _e613 = (*roughness_9);
        let _e615 = w_2;
        (*roughness_9) = mix(_e612, min(_e613, 0.12f), _e615);
    }
    let _e617 = puddles;
    let _e619 = up_1;
    if ((_e617 > 0f) && (_e619 > 0.9f)) {
        let _e622 = puddles;
        let _e625 = puddles;
        let _e628 = pattern;
        let _e631 = up_1;
        water = ((smoothstep(((1f - _e622) - 0.04f), ((1f - _e625) + 0.04f), (1f - _e628)) * smoothstep(0.9f, 0.97f, _e631)) * 1f);
        let _e635 = water;
        let _e637 = (*metallic_4);
        let _e641 = (*base_7);
        (*base_7) = (_e641 * (1f - ((0.35f * _e635) * (1f - _e637))));
        let _e643 = (*metallic_4);
        let _e644 = water;
        (*metallic_4) = mix(_e643, 0f, _e644);
        let _e646 = (*roughness_9);
        let _e647 = water;
        (*roughness_9) = mix(_e646, 0.02f, _e647);
        let _e649 = (*ao_2);
        let _e650 = water;
        (*ao_2) = mix(_e649, 1f, _e650);
        let _e652 = rings;
        if (_e652 > 0f) {
            let _e654 = rings;
            let _e655 = world_1;
            param_281 = _e655.xz;
            let _e659 = unnamed.camera[3u];
            param_282 = _e659;
            let _e660 = ripples_u0028_vf2_u003b_f1_u003b((&param_281), (&param_282));
            local_54 = (_e660 * _e654);
        } else {
            local_54 = vec2<f32>(0f, 0f);
        }
        let _e662 = local_54;
        slope_3 = _e662;
        let _e663 = (*n_19);
        let _e665 = slope_3[0u];
        let _e668 = slope_3[1u];
        let _e672 = water;
        (*n_19) = normalize(mix(_e663, normalize(vec3<f32>(-(_e665), 1f, -(_e668))), vec3(_e672)));
    }
    let _e676 = snow;
    if (_e676 > 0f) {
        let _e681 = unnamed_1.snowTracks[1i][3u];
        if (_e681 > 0.5f) {
            let _e683 = world_1;
            param_283 = _e683;
            let _e684 = snowTrack_u0028_vf3_u003b((&param_283));
            local_55 = _e684;
        } else {
            local_55 = vec3<f32>(0f, 0f, 0f);
        }
        let _e685 = local_55;
        track_1 = _e685;
        let _e686 = snow;
        let _e690 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e686 * _e690);
        let _e693 = track_1[2u];
        let _e696 = snow;
        snow = (_e696 * (1f - smoothstep(0.75f, 1f, _e693)));
        let _e698 = level_5;
        let _e699 = snow;
        let _e702 = snow;
        let _e705 = pattern;
        let _e708 = world_1;
        param_284 = (_e708.xz * 9.1f);
        let _e711 = noise2_u0028_vf2_u003b((&param_284));
        lying = ((_e698 * smoothstep(((1f - _e699) - 0.1f), ((1f - _e702) + 0.1f), ((1f - (0.5f * _e705)) - (0.5f * _e711)))) * 1f);
        let _e717 = lying;
        snowCover = _e717;
        let _e718 = (*base_7);
        let _e720 = track_1[2u];
        let _e724 = lying;
        (*base_7) = mix(_e718, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e720))), vec3(_e724));
        let _e727 = (*metallic_4);
        let _e728 = lying;
        (*metallic_4) = mix(_e727, 0f, _e728);
        let _e730 = (*roughness_9);
        let _e731 = lying;
        (*roughness_9) = mix(_e730, 0.7f, _e731);
        let _e733 = (*ao_2);
        let _e734 = lying;
        let _e737 = track_1[2u];
        let _e739 = level_5;
        (*ao_2) = (mix(_e733, 1f, _e734) * (1f - ((0.45f * _e737) * _e739)));
        let _e743 = (*n_19);
        let _e744 = (*geometric);
        let _e745 = lying;
        let _e748 = level_5;
        let _e749 = thickness_1;
        let _e752 = track_1[0u];
        let _e754 = track_1[1u];
        (*n_19) = normalize((mix(_e743, _e744, vec3(_e745)) + (vec3<f32>(_e752, 0f, _e754) * (_e748 * _e749))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;

    let _e438 = coord_1;
    let _e439 = dpdx(_e438);
    uvX = _e439;
    let _e440 = coord_1;
    let _e441 = dpdy(_e440);
    uvY = _e441;
    let _e443 = uvX[0u];
    let _e445 = uvY[1u];
    let _e448 = uvX[1u];
    let _e450 = uvY[0u];
    det_1 = ((_e443 * _e445) - (_e448 * _e450));
    let _e453 = (*dpdy_4);
    let _e455 = uvX[0u];
    let _e457 = (*dpdx_4);
    let _e459 = uvY[0u];
    let _e462 = det_1;
    param_285 = (((_e453 * _e455) - (_e457 * _e459)) * select(1f, -1f, (_e462 < 0f)));
    param_286 = vec3<f32>(0f, 1f, 0f);
    let _e466 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_285), (&param_286));
    return _e466;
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
    var local_56: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;

    let _e446 = world_1;
    let _e447 = dpdx(_e446);
    dx_1 = _e447;
    let _e448 = world_1;
    let _e449 = dpdy(_e448);
    dy = _e449;
    let _e450 = coord_1;
    let _e451 = dpdx(_e450);
    uvX_1 = _e451;
    let _e452 = coord_1;
    let _e453 = dpdy(_e452);
    uvY_1 = _e453;
    let _e455 = uvX_1[0u];
    let _e457 = uvY_1[1u];
    let _e460 = uvX_1[1u];
    let _e462 = uvY_1[0u];
    det_2 = ((_e455 * _e457) - (_e460 * _e462));
    let _e465 = det_2;
    let _e466 = det_2;
    let _e468 = uvX_1;
    let _e469 = uvX_1;
    let _e472 = uvY_1;
    let _e473 = uvY_1;
    if ((_e465 * _e466) <= ((0.0000000001f * dot(_e468, _e469)) * dot(_e472, _e473))) {
        let _e477 = (*n_20);
        return _e477;
    }
    let _e478 = dx_1;
    let _e480 = uvY_1[1u];
    let _e482 = dy;
    let _e484 = uvX_1[1u];
    let _e487 = det_2;
    du = (((_e478 * _e480) - (_e482 * _e484)) * sign(_e487));
    let _e490 = dy;
    let _e492 = uvX_1[0u];
    let _e494 = dx_1;
    let _e496 = uvY_1[0u];
    let _e499 = det_2;
    dv = (((_e490 * _e492) - (_e494 * _e496)) * sign(_e499));
    let _e502 = du;
    let _e503 = (*n_20);
    let _e504 = (*n_20);
    let _e505 = du;
    tangent = (_e502 - (_e503 * dot(_e504, _e505)));
    let _e509 = tangent;
    let _e510 = tangent;
    let _e512 = du;
    let _e513 = du;
    if (dot(_e509, _e510) <= (0.0000000001f * dot(_e512, _e513))) {
        let _e517 = (*n_20);
        return _e517;
    }
    let _e518 = tangent;
    tangent = normalize(_e518);
    let _e520 = (*n_20);
    let _e521 = tangent;
    bitangent = cross(_e520, _e521);
    let _e523 = bitangent;
    let _e524 = dv;
    handedness = dot(_e523, _e524);
    let _e526 = handedness;
    let _e527 = handedness;
    let _e529 = dv;
    let _e530 = dv;
    if ((_e526 * _e527) <= (0.0000000001f * dot(_e529, _e530))) {
        let _e534 = (*n_20);
        return _e534;
    }
    let _e535 = (*sampleRGB);
    local_56 = ((_e535 * 2f) - vec3(1f));
    let _e541 = unnamed.emissionNormal[3u];
    let _e542 = local_56;
    let _e544 = (_e542.xy * _e541);
    local_56[0u] = _e544.x;
    local_56[1u] = _e544.y;
    let _e549 = tangent;
    let _e551 = local_56[0u];
    let _e553 = bitangent;
    let _e554 = handedness;
    let _e558 = local_56[1u];
    let _e561 = (*n_20);
    let _e563 = local_56[2u];
    param_287 = (((_e549 * _e551) + ((_e553 * sign(_e554)) * _e558)) + (_e561 * _e563));
    let _e566 = (*n_20);
    param_288 = _e566;
    let _e567 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_287), (&param_288));
    return _e567;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_21: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_57: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: f32;
    var param_303: f32;
    var param_304: f32;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var toSun: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var slant_2: f32;
    var lean: f32;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var l_8: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var local_58: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var local_59: f32;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec2<f32>;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: f32;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: f32;
    var param_333: vec3<f32>;
    var param_334: f32;
    var param_335: f32;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: f32;
    var param_345: f32;
    var param_346: f32;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_60: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_350: i32;
    var entry: vec2<f32>;
    var local_61: vec2<f32>;
    var k_6: i32;
    var item: i32;
    var i_10: i32;
    var param_351: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_352: i32;
    var intensity_1: vec4<f32>;
    var param_353: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_3: bool;
    var isArea: bool;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var moreAt: i32;
    var param_354: i32;
    var param_355: i32;
    var param_356: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_357: i32;
    var settings_1: vec4<f32>;
    var param_358: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_359: f32;
    var param_360: bool;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: f32;
    var local_62: f32;
    var param_365: i32;
    var param_366: i32;
    var param_367: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_371: f32;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: f32;
    var param_375: f32;
    var param_376: f32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: f32;
    var param_386: f32;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: f32;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: f32;
    var param_394: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: vec3<f32>;
    var param_401: vec3<f32>;
    var param_402: f32;
    var param_403: f32;
    var param_404: f32;
    var param_405: vec3<f32>;
    var param_406: vec3<f32>;
    var param_407: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_63: f32;
    var reflection_2: vec3<f32>;
    var param_408: vec3<f32>;
    var param_409: f32;
    var param_410: f32;
    var param_411: f32;
    var param_412: vec3<f32>;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: f32;
    var param_417: f32;
    var param_418: f32;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_422: vec3<f32>;
    var param_423: f32;
    var param_424: f32;
    var param_425: vec3<f32>;
    var view_1: i32;
    var param_426: i32;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var param_429: f32;
    var param_430: vec3<f32>;
    var param_431: vec3<f32>;
    var param_432: vec3<f32>;
    var param_433: f32;
    var radiance: vec3<f32>;
    var param_434: vec3<f32>;
    var param_435: vec3<f32>;
    var phi_9359_: bool;
    var phi_9415_: bool;
    var phi_9570_: bool;
    var phi_9578_: bool;
    var phi_9590_: bool;
    var phi_9605_: bool;
    var phi_10092_: bool;

    let _e670 = unnamed.baseFactor;
    let _e671 = albedo_1;
    base_8 = (_e670 * _e671);
    let _e674 = unnamed.emissionNormal;
    emission = _e674.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e676 = surfaceNormal_1;
    param_289 = _e676;
    param_290 = vec3<f32>(0f, 1f, 0f);
    let _e677 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_289), (&param_290));
    n_21 = _e677;
    let _e678 = world_1;
    let _e679 = dpdx(_e678);
    dpdx_5 = _e679;
    let _e680 = world_1;
    let _e681 = dpdy(_e680);
    dpdy_5 = _e681;
    let _e683 = gl_FragCoord_1[2u];
    let _e684 = dpdx(_e683);
    let _e686 = gl_FragCoord_1[2u];
    let _e687 = dpdy(_e686);
    depthSlope_2 = vec2<f32>(_e684, _e687);
    let _e690 = metalRoughOcclusion[3u];
    if (_e690 > 0.5f) {
        let _e692 = mapRegion;
        tile_3 = (_e692.zw * 0.5f);
        let _e695 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e695)));
        let _e700 = mapRegion;
        let _e702 = coord_1;
        let _e703 = tile_3;
        let _e705 = edge_5;
        let _e706 = edge_5;
        let _e707 = tile_3;
        let _e708 = edge_5;
        uv_10 = (_e700.xy + clamp((_e702 * _e703), _e705, max(_e706, (_e707 - _e708))));
        let _e713 = uv_10;
        let _e714 = textureSample(atlasTexture, atlasSampler, _e713);
        colorMap = _e714;
        let _e715 = colorMap;
        param_291 = _e715.xyz;
        let _e717 = srgbToLinear_u0028_vf3_u003b((&param_291));
        let _e719 = colorMap[3u];
        let _e724 = base_8;
        base_8 = (_e724 * vec4<f32>(_e717.x, _e717.y, _e717.z, _e719));
        let _e726 = uv_10;
        let _e728 = tile_3[0u];
        let _e731 = textureSample(atlasTexture, atlasSampler, (_e726 + vec2<f32>(_e728, 0f)));
        let _e732 = n_21;
        param_292 = _e732;
        param_293 = _e731.xyz;
        let _e734 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_292), (&param_293));
        n_21 = _e734;
        let _e735 = uv_10;
        let _e737 = tile_3[1u];
        let _e740 = textureSample(atlasTexture, atlasSampler, (_e735 + vec2<f32>(0f, _e737)));
        orm = _e740.xyz;
        let _e742 = uv_10;
        let _e743 = tile_3;
        let _e745 = textureSample(atlasTexture, atlasSampler, (_e742 + _e743));
        param_294 = _e745.xyz;
        let _e747 = srgbToLinear_u0028_vf3_u003b((&param_294));
        let _e748 = emission;
        emission = (_e748 * _e747);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e752 = unnamed.drawFiber[3u];
    isStrand = (_e752 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e754 = isStrand;
    if _e754 {
        let _e757 = unnamed.drawFiber[3u];
        if (_e757 > 1.5f) {
            let _e759 = surfaceNormal_1;
            param_295 = _e759;
            param_296 = vec3<f32>(0f, 1f, 0f);
            let _e760 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_295), (&param_296));
            local_57 = _e760;
        } else {
            let _e761 = dpdx_5;
            param_297 = _e761;
            let _e762 = dpdy_5;
            param_298 = _e762;
            let _e763 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_297), (&param_298));
            local_57 = _e763;
        }
        let _e764 = local_57;
        strand = _e764;
    }
    let _e766 = unnamed.drawScatter;
    scatter_2 = _e766.xyz;
    let _e769 = metalRoughOcclusion[0u];
    let _e771 = orm[2u];
    metallic_5 = clamp((_e769 * _e771), 0f, 1f);
    let _e775 = metalRoughOcclusion[1u];
    let _e777 = orm[1u];
    roughness_10 = clamp((_e775 * _e777), 0.045f, 1f);
    let _e781 = orm[0u];
    let _e783 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e781, _e783);
    let _e786 = unnamed.drawThin;
    thin = _e786.xyz;
    let _e791 = unnamed_1.weatherData[1i][3u];
    let _e792 = (_e791 > 0f);
    phi_9359_ = _e792;
    if !(_e792) {
        let _e796 = unnamed_1.weatherData[0i];
        let _e799 = unnamed_1.weatherData[0i];
        let _e804 = unnamed_1.weatherData[1i][0u];
        let _e809 = unnamed_1.weatherData[1i][1u];
        phi_9359_ = (((dot(_e796, _e799) + _e804) + _e809) > 0f);
    }
    let _e813 = phi_9359_;
    weather = _e813;
    if NO_WEATHER {
        weather = false;
    }
    let _e814 = weather;
    if _e814 {
        let _e815 = base_8;
        b_6 = _e815.xyz;
        let _e817 = surfaceNormal_1;
        param_299 = _e817;
        param_300 = vec3<f32>(0f, 1f, 0f);
        let _e818 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
        let _e819 = b_6;
        param_301 = _e819;
        let _e820 = metallic_5;
        param_302 = _e820;
        let _e821 = roughness_10;
        param_303 = _e821;
        let _e822 = ao_3;
        param_304 = _e822;
        let _e823 = n_21;
        param_305 = _e823;
        param_306 = _e818;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_301), (&param_302), (&param_303), (&param_304), (&param_305), (&param_306));
        let _e824 = param_301;
        b_6 = _e824;
        let _e825 = param_302;
        metallic_5 = _e825;
        let _e826 = param_303;
        roughness_10 = _e826;
        let _e827 = param_304;
        ao_3 = _e827;
        let _e828 = param_305;
        n_21 = _e828;
        let _e829 = b_6;
        base_8[0u] = _e829.x;
        base_8[1u] = _e829.y;
        base_8[2u] = _e829.z;
    }
    let _e836 = base_8;
    shadedBase = _e836.xyz;
    let _e838 = metallic_5;
    let _e840 = snowCover;
    let _e843 = scatter_2;
    scatter_2 = (_e843 * ((1f - _e838) * (1f - _e840)));
    let _e847 = unnamed.drawScatter[3u];
    let _e848 = (_e847 > 0f);
    phi_9415_ = _e848;
    if _e848 {
        let _e849 = scatter_2;
        phi_9415_ = any((_e849 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e853 = phi_9415_;
    isSoft = _e853;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e854 = surfaceNormal_1;
    param_307 = _e854;
    let _e855 = n_21;
    param_308 = _e855;
    let _e856 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
    smoothNormal_1 = _e856;
    let _e857 = snowCover;
    if (_e857 > 0.5f) {
        isStrand = false;
    }
    let _e859 = isSoft;
    if _e859 {
        let _e862 = unnamed.drawScatter[3u];
        lightDepth = _e862;
        let _e863 = smoothNormal_1;
        let _e866 = unnamed.drawScatter[3u];
        shadowOffset = (_e863 * _e866);
        let _e869 = unnamed.sun;
        param_309 = _e869.xyz;
        param_310 = vec3<f32>(0f, 0f, 0f);
        let _e871 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_309), (&param_310));
        toSun = _e871;
        let _e872 = smoothNormal_1;
        let _e873 = toSun;
        slant_2 = dot(_e872, _e873);
        let _e875 = slant_2;
        let _e876 = slant_2;
        let _e877 = slant_2;
        lean = (_e875 / ((_e876 * _e877) + 0.03f));
        let _e881 = toSun;
        let _e882 = dpdx_5;
        let _e883 = toSun;
        let _e886 = dpdx_5;
        dpdx_5 = (_e886 - (_e881 * dot(_e882, _e883)));
        let _e888 = toSun;
        let _e889 = dpdy_5;
        let _e890 = toSun;
        let _e893 = dpdy_5;
        dpdy_5 = (_e893 - (_e888 * dot(_e889, _e890)));
        let _e895 = toSun;
        let _e896 = dpdx_5;
        let _e897 = smoothNormal_1;
        let _e900 = lean;
        let _e902 = dpdx_5;
        dpdx_5 = (_e902 - ((_e895 * dot(_e896, _e897)) * _e900));
        let _e904 = toSun;
        let _e905 = dpdy_5;
        let _e906 = smoothNormal_1;
        let _e909 = lean;
        let _e911 = dpdy_5;
        dpdy_5 = (_e911 - ((_e904 * dot(_e905, _e906)) * _e909));
    }
    let _e913 = isStrand;
    if _e913 {
        isSoft = false;
        let _e916 = unnamed.drawFiber[2u];
        lightDepth = _e916;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e917 = metallic_5;
    let _e919 = snowCover;
    let _e922 = thin;
    thin = (_e922 * ((1f - _e917) * (1f - _e919)));
    let _e924 = thin;
    translucent = any((_e924 > vec3<f32>(0f, 0f, 0f)));
    let _e927 = shadedBase;
    let _e928 = thin;
    let _e933 = shadedBase;
    shadedBase = (_e933 / max(vec3<f32>(1f, 1f, 1f), (_e927 * (vec3(1f) + _e928))));
    let _e935 = shadedBase;
    let _e936 = thin;
    farBase = (_e935 * _e936);
    let _e939 = unnamed.camera;
    let _e941 = world_1;
    param_311 = (_e939.xyz - _e941);
    let _e943 = n_21;
    param_312 = _e943;
    let _e944 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_311), (&param_312));
    v_12 = _e944;
    let _e946 = unnamed.sun;
    param_313 = _e946.xyz;
    param_314 = vec3<f32>(0f, 0f, 0f);
    let _e948 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_313), (&param_314));
    l_8 = _e948;
    let _e949 = isStrand;
    if _e949 {
        let _e952 = unnamed.drawFiber[3u];
        if (_e952 > 1.5f) {
            let _e954 = strand;
            let _e955 = v_12;
            param_315 = (_e954 + (_e955 * 0.5f));
            let _e958 = strand;
            param_316 = _e958;
            let _e959 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_315), (&param_316));
            local_58 = _e959;
        } else {
            let _e960 = v_12;
            let _e961 = strand;
            let _e962 = v_12;
            let _e963 = strand;
            param_317 = (_e960 - (_e961 * dot(_e962, _e963)));
            let _e967 = n_21;
            param_318 = _e967;
            let _e968 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_317), (&param_318));
            local_58 = _e968;
        }
        let _e969 = local_58;
        n_21 = _e969;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9570_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e973 = unnamed_1.cascadeView[3u];
        phi_9570_ = (_e973 < 0.5f);
    }
    let _e976 = phi_9570_;
    phi_9578_ = _e976;
    if !(_e976) {
        let _e978 = n_21;
        let _e979 = l_8;
        phi_9578_ = (dot(_e978, _e979) > 0f);
    }
    let _e983 = phi_9578_;
    let _e984 = translucent;
    let _e986 = isSoft;
    let _e988 = isStrand;
    let _e989 = (((_e983 || _e984) || _e986) || _e988);
    phi_9590_ = _e989;
    if !(_e989) {
        let _e991 = debugView_u0028_();
        phi_9590_ = (_e991 == 9i);
    }
    let _e994 = phi_9590_;
    if _e994 {
        let _e995 = surfaceNormal_1;
        param_319 = _e995;
        let _e996 = n_21;
        param_320 = _e996;
        let _e997 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_319), (&param_320));
        let _e998 = translucent;
        phi_9605_ = _e998;
        if _e998 {
            let _e999 = n_21;
            let _e1000 = l_8;
            phi_9605_ = (dot(_e999, _e1000) < 0f);
        }
        let _e1004 = phi_9605_;
        if _e1004 {
            let _e1007 = unnamed.drawThin[3u];
            local_59 = _e1007;
        } else {
            local_59 = 0f;
        }
        param_321 = _e997;
        let _e1008 = dpdx_5;
        param_322 = _e1008;
        let _e1009 = dpdy_5;
        param_323 = _e1009;
        let _e1010 = depthSlope_2;
        param_324 = _e1010;
        let _e1011 = local_59;
        param_325 = _e1011;
        let _e1012 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325));
        shadow_3 = _e1012;
        let _e1013 = shadow_3;
        if (_e1013 > 0f) {
            let _e1015 = isStrand;
            if _e1015 {
                let _e1016 = shadedBase;
                param_326 = _e1016;
                let _e1017 = roughness_10;
                param_327 = _e1017;
                param_328 = 1f;
                let _e1018 = strand;
                param_329 = _e1018;
                let _e1019 = v_12;
                param_330 = _e1019;
                let _e1020 = l_8;
                param_331 = _e1020;
                let _e1021 = shadow_3;
                param_332 = _e1021;
                let _e1022 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                direct_1 = _e1022;
            } else {
                let _e1023 = isSoft;
                if _e1023 {
                    let _e1024 = shadedBase;
                    param_333 = _e1024;
                    let _e1025 = roughness_10;
                    param_334 = _e1025;
                    param_335 = 1f;
                    let _e1026 = scatter_2;
                    param_336 = _e1026;
                    let _e1027 = n_21;
                    param_337 = _e1027;
                    let _e1028 = smoothNormal_1;
                    param_338 = _e1028;
                    let _e1029 = v_12;
                    param_339 = _e1029;
                    let _e1030 = l_8;
                    param_340 = _e1030;
                    let _e1031 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340));
                    let _e1032 = shadow_3;
                    param_341 = _e1032;
                    let _e1033 = scatter_2;
                    param_342 = _e1033;
                    let _e1034 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_341), (&param_342));
                    let _e1035 = shadow_3;
                    direct_1 = (_e1031 * (_e1034 / vec3(_e1035)));
                } else {
                    let _e1039 = shadedBase;
                    param_343 = _e1039;
                    let _e1040 = metallic_5;
                    param_344 = _e1040;
                    let _e1041 = roughness_10;
                    param_345 = _e1041;
                    param_346 = 1f;
                    let _e1042 = n_21;
                    param_347 = _e1042;
                    let _e1043 = v_12;
                    param_348 = _e1043;
                    let _e1044 = l_8;
                    param_349 = _e1044;
                    let _e1045 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349));
                    direct_1 = _e1045;
                }
            }
            let _e1046 = translucent;
            if _e1046 {
                let _e1047 = farBase;
                let _e1048 = n_21;
                let _e1049 = l_8;
                let _e1055 = direct_1;
                direct_1 = (_e1055 + (_e1047 * (0.96f * max(-(dot(_e1048, _e1049)), 0f))));
            }
            let _e1059 = unnamed_1.skyLight[0i];
            let _e1061 = shadow_3;
            let _e1063 = direct_1;
            direct_1 = (_e1063 * (_e1059.xyz * _e1061));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1068 = unnamed_1.localLights[0i][0u];
    clustered = (_e1068 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1070 = clustered;
    if _e1070 {
        let _e1073 = unnamed_1.localLights[1i];
        grid_3 = _e1073;
        let _e1076 = unnamed_1.localLights[2i];
        slices = _e1076;
        let _e1077 = screenPosition;
        let _e1080 = screenPosition[2u];
        ndc_7 = (_e1077.xy / vec2(_e1080));
        let _e1083 = ndc_7;
        let _e1087 = grid_3;
        let _e1091 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1083 * 0.5f) + vec2(0.5f)) * _e1087.xy)), vec2<f32>(0f, 0f), (_e1091.xy - vec2(1f))));
        let _e1097 = world_1;
        let _e1099 = unnamed.camera;
        range_3 = length((_e1097 - _e1099.xyz));
        let _e1103 = range_3;
        let _e1105 = slices[0u];
        if (_e1103 <= _e1105) {
            local_60 = 0i;
        } else {
            let _e1107 = range_3;
            let _e1109 = slices[0u];
            let _e1113 = slices[1u];
            local_60 = i32(floor((log((_e1107 / _e1109)) * _e1113)));
        }
        let _e1117 = local_60;
        slice = _e1117;
        let _e1118 = slice;
        let _e1120 = grid_3[2u];
        if (_e1118 < i32(_e1120)) {
            let _e1123 = slice;
            let _e1125 = grid_3[1u];
            let _e1129 = tile_4[1u];
            let _e1132 = grid_3[0u];
            let _e1136 = tile_4[0u];
            cluster = ((((_e1123 * i32(_e1125)) + _e1129) * i32(_e1132)) + _e1136);
            let _e1139 = grid_3[3u];
            let _e1141 = cluster;
            param_350 = (i32(_e1139) + (_e1141 / 2i));
            let _e1144 = lightTexel_u0028_i1_u003b((&param_350));
            ranges = _e1144;
            let _e1145 = cluster;
            if ((_e1145 & 1i) == 0i) {
                let _e1148 = ranges;
                local_61 = _e1148.xy;
            } else {
                let _e1150 = ranges;
                local_61 = _e1150.zw;
            }
            let _e1152 = local_61;
            entry = _e1152;
            let _e1154 = entry[0u];
            first_4 = i32(_e1154);
            let _e1157 = entry[1u];
            count_6 = i32(_e1157);
        }
    }
    k_6 = 0i;
    loop {
        let _e1159 = k_6;
        let _e1160 = count_6;
        if (_e1159 < _e1160) {
            let _e1162 = first_4;
            let _e1163 = k_6;
            item = (_e1162 + _e1163);
            let _e1168 = unnamed_1.localLights[2i][2u];
            let _e1170 = item;
            param_351 = (i32(_e1168) + (_e1170 / 4i));
            let _e1173 = lightTexel_u0028_i1_u003b((&param_351));
            let _e1174 = item;
            let _e1175 = (_e1174 & 3i);
            i_10 = i32(select(select(select(_e1173[0i], _e1173[1i], (1i == _e1175)), _e1173[2i], (2i == _e1175)), _e1173[3i], (3i == _e1175)));
            let _e1191 = i_10;
            offset_14 = (4i * _e1191);
            let _e1193 = offset_14;
            param_352 = _e1193;
            let _e1194 = lightTexel_u0028_i1_u003b((&param_352));
            source = _e1194;
            let _e1195 = offset_14;
            param_353 = (_e1195 + 1i);
            let _e1197 = lightTexel_u0028_i1_u003b((&param_353));
            intensity_1 = _e1197;
            let _e1198 = intensity_1;
            if !(any((_e1198.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1203 = source;
            let _e1205 = world_1;
            delta_1 = (_e1203.xyz - _e1205);
            let _e1207 = delta_1;
            let _e1208 = delta_1;
            d2_ = dot(_e1207, _e1208);
            let _e1211 = source[3u];
            let _e1213 = source[3u];
            r2_ = (_e1211 * _e1213);
            let _e1215 = d2_;
            let _e1217 = d2_;
            let _e1218 = r2_;
            if ((_e1215 <= 0.00000000000000000001f) || (_e1217 >= _e1218)) {
                continue;
            }
            let _e1221 = delta_1;
            let _e1222 = d2_;
            toward = (_e1221 * inverseSqrt(_e1222));
            let _e1226 = intensity_1[3u];
            spot_3 = (_e1226 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1229 = intensity_1[3u];
            if (abs((_e1229 - 0.5f)) > 1f) {
                let _e1236 = unnamed_1.localLights[1i][3u];
                let _e1238 = i_10;
                let _e1242 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1236) + (3i * (_e1238 - i32(_e1242))));
                let _e1247 = moreAt;
                param_354 = _e1247;
                let _e1248 = lightTexel_u0028_i1_u003b((&param_354));
                lampMore = _e1248;
                let _e1250 = lampMore[0u];
                let _e1254 = unnamed.drawLayers[0u];
                if ((i32(_e1250) & i32(_e1254)) == 0i) {
                    continue;
                }
                let _e1259 = lampMore[2u];
                isArea = (_e1259 > 0f);
                let _e1261 = isArea;
                if _e1261 {
                    spot_3 = false;
                    let _e1262 = moreAt;
                    param_355 = (_e1262 + 1i);
                    let _e1264 = lightTexel_u0028_i1_u003b((&param_355));
                    areaSide_2 = _e1264;
                    let _e1265 = moreAt;
                    param_356 = (_e1265 + 2i);
                    let _e1267 = lightTexel_u0028_i1_u003b((&param_356));
                    areaRise_2 = _e1267;
                }
            }
            let _e1268 = translucent;
            let _e1269 = isSoft;
            let _e1271 = isStrand;
            litThrough = ((_e1268 || _e1269) || _e1271);
            let _e1273 = n_21;
            let _e1274 = toward;
            let _e1277 = litThrough;
            let _e1280 = isArea;
            if (((dot(_e1273, _e1274) <= 0f) && !(_e1277)) && !(_e1280)) {
                continue;
            }
            let _e1283 = d2_;
            let _e1284 = r2_;
            ratio = (_e1283 / _e1284);
            let _e1286 = ratio;
            let _e1287 = ratio;
            cutoff = max(0f, (1f - (_e1286 * _e1287)));
            let _e1291 = cutoff;
            let _e1292 = cutoff;
            let _e1294 = d2_;
            attenuation = ((_e1291 * _e1292) / max(_e1294, 0.0001f));
            let _e1298 = lampMore[1u];
            if (_e1298 != 0f) {
                let _e1300 = d2_;
                let _e1303 = lampMore[1u];
                let _e1305 = attenuation;
                attenuation = (_e1305 * pow(max(_e1300, 0.0001f), _e1303));
            }
            let _e1307 = offset_14;
            param_357 = (_e1307 + 2i);
            let _e1309 = lightTexel_u0028_i1_u003b((&param_357));
            cone = _e1309;
            let _e1310 = offset_14;
            param_358 = (_e1310 + 3i);
            let _e1312 = lightTexel_u0028_i1_u003b((&param_358));
            settings_1 = _e1312;
            shadowSpread_1 = 1f;
            let _e1313 = spot_3;
            if _e1313 {
                let _e1314 = cone;
                let _e1316 = toward;
                angle_1 = dot(_e1314.xyz, -(_e1316));
                let _e1319 = angle_1;
                let _e1321 = cone[3u];
                if (_e1319 <= _e1321) {
                    continue;
                }
                let _e1324 = settings_1[0u];
                let _e1326 = cone[3u];
                if (_e1324 > _e1326) {
                    let _e1329 = cone[3u];
                    let _e1331 = settings_1[0u];
                    let _e1332 = angle_1;
                    let _e1334 = attenuation;
                    attenuation = (_e1334 * smoothstep(_e1329, _e1331, _e1332));
                }
                let _e1337 = cone[3u];
                let _e1339 = cone[3u];
                let _e1345 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1337 * _e1339)))) / max(0.001f, _e1345));
                let _e1348 = shadowSpread_1;
                if (_e1348 > 1f) {
                    let _e1350 = shadowSpread_1;
                    let _e1351 = angle_1;
                    shadowSpread_1 = max(1f, (_e1350 * _e1351));
                }
            }
            seen_1 = 1f;
            let _e1355 = settings_1[1u];
            if (_e1355 > 0.5f) {
                let _e1357 = d2_;
                let _e1360 = settings_1[1u];
                param_359 = _e1360;
                let _e1361 = spot_3;
                param_360 = _e1361;
                let _e1362 = source;
                param_361 = _e1362.xyz;
                let _e1364 = toward;
                param_362 = _e1364;
                param_363 = sqrt(_e1357);
                let _e1365 = shadowSpread_1;
                param_364 = _e1365;
                let _e1366 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
                seen_1 = _e1366;
            }
            phi_10092_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1369 = lampMore[3u];
                phi_10092_ = (_e1369 <= 0.5f);
            }
            let _e1372 = phi_10092_;
            if _e1372 {
                local_62 = 1f;
            } else {
                let _e1374 = lampMore[3u];
                let _e1377 = world_1;
                let _e1378 = smokeBall;
                let _e1382 = smokeBall[3u];
                let _e1383 = toward;
                let _e1386 = source;
                let _e1389 = i_10;
                param_365 = _e1389;
                param_366 = (i32(_e1374) - 1i);
                param_367 = (((_e1377 + _e1378.xyz) + (_e1383 * _e1382)) - _e1386.xyz);
                let _e1390 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_365), (&param_366), (&param_367));
                local_62 = _e1390;
            }
            let _e1391 = local_62;
            let _e1392 = seen_1;
            seen_1 = (_e1392 * _e1391);
            let _e1394 = seen_1;
            let _e1395 = attenuation;
            attenuation = (_e1395 * _e1394);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1397 = isArea;
            if _e1397 {
                let _e1398 = cone;
                let _e1400 = toward;
                if (dot(_e1398.xyz, _e1400) >= 0f) {
                    continue;
                }
                let _e1403 = delta_1;
                param_368 = _e1403;
                let _e1404 = areaSide_2;
                param_369 = _e1404.xyz;
                let _e1406 = areaRise_2;
                param_370 = _e1406.xyz;
                let _e1408 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_368), (&param_369), (&param_370));
                areaArriving = _e1408;
                let _e1409 = areaArriving;
                solidAngle_1 = length(_e1409);
                let _e1411 = solidAngle_1;
                if (_e1411 <= 0.000000001f) {
                    continue;
                }
                let _e1413 = areaArriving;
                let _e1414 = solidAngle_1;
                toward = (_e1413 / vec3(_e1414));
                let _e1417 = d2_;
                let _e1419 = solidAngle_1;
                let _e1422 = lampMore[2u];
                let _e1424 = attenuation;
                attenuation = (_e1424 * ((max(_e1417, 0.0001f) * _e1419) / _e1422));
                let _e1426 = n_21;
                let _e1427 = toward;
                areaUpright = dot(_e1426, _e1427);
                let _e1429 = litThrough;
                if !(_e1429) {
                    let _e1431 = solidAngle_1;
                    let _e1433 = areaUpright;
                    param_371 = _e1433;
                    param_372 = (_e1431 / 3.1415927f);
                    let _e1434 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_371), (&param_372));
                    areaRisen = _e1434;
                    let _e1435 = shadedBase;
                    param_373 = _e1435;
                    let _e1436 = metallic_5;
                    param_374 = _e1436;
                    let _e1437 = roughness_10;
                    param_375 = _e1437;
                    let _e1439 = settings_1[3u];
                    param_376 = _e1439;
                    let _e1440 = n_21;
                    param_377 = _e1440;
                    let _e1441 = v_12;
                    param_378 = _e1441;
                    let _e1442 = delta_1;
                    param_379 = _e1442;
                    let _e1443 = areaSide_2;
                    param_380 = _e1443.xyz;
                    let _e1445 = areaRise_2;
                    param_381 = _e1445.xyz;
                    let _e1447 = cone;
                    param_382 = _e1447.xyz;
                    let _e1449 = solidAngle_1;
                    param_383 = _e1449;
                    let _e1450 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_373), (&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383));
                    lampHighlight = _e1450;
                    let _e1451 = toward;
                    let _e1452 = n_21;
                    let _e1453 = areaUpright;
                    areaLeaning = (_e1451 - (_e1452 * _e1453));
                    let _e1456 = areaLeaning;
                    areaTilt = length(_e1456);
                    let _e1458 = areaTilt;
                    if (_e1458 > 0.00001f) {
                        let _e1460 = n_21;
                        let _e1461 = areaRisen;
                        let _e1463 = areaLeaning;
                        let _e1464 = areaRisen;
                        let _e1465 = areaRisen;
                        let _e1470 = areaTilt;
                        toward = ((_e1460 * _e1461) + (_e1463 * (sqrt(max(0f, (1f - (_e1464 * _e1465)))) / _e1470)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1475 = isStrand;
            if _e1475 {
                let _e1476 = shadedBase;
                param_384 = _e1476;
                let _e1477 = roughness_10;
                param_385 = _e1477;
                let _e1479 = settings_1[3u];
                param_386 = _e1479;
                let _e1480 = strand;
                param_387 = _e1480;
                let _e1481 = v_12;
                param_388 = _e1481;
                let _e1482 = toward;
                param_389 = _e1482;
                let _e1483 = seen_1;
                param_390 = _e1483;
                let _e1484 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
                reflected = _e1484;
            } else {
                let _e1485 = isSoft;
                if _e1485 {
                    let _e1486 = shadedBase;
                    param_391 = _e1486;
                    let _e1487 = roughness_10;
                    param_392 = _e1487;
                    let _e1489 = settings_1[3u];
                    param_393 = _e1489;
                    let _e1490 = scatter_2;
                    param_394 = _e1490;
                    let _e1491 = n_21;
                    param_395 = _e1491;
                    let _e1492 = smoothNormal_1;
                    param_396 = _e1492;
                    let _e1493 = v_12;
                    param_397 = _e1493;
                    let _e1494 = toward;
                    param_398 = _e1494;
                    let _e1495 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398));
                    let _e1496 = seen_1;
                    param_399 = _e1496;
                    let _e1497 = scatter_2;
                    param_400 = _e1497;
                    let _e1498 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_399), (&param_400));
                    let _e1499 = seen_1;
                    reflected = (_e1495 * (_e1498 / vec3(max(_e1499, 0.00001f))));
                } else {
                    let _e1504 = shadedBase;
                    param_401 = _e1504;
                    let _e1505 = metallic_5;
                    param_402 = _e1505;
                    let _e1506 = roughness_10;
                    param_403 = _e1506;
                    let _e1508 = settings_1[3u];
                    param_404 = _e1508;
                    let _e1509 = n_21;
                    param_405 = _e1509;
                    let _e1510 = v_12;
                    param_406 = _e1510;
                    let _e1511 = toward;
                    param_407 = _e1511;
                    let _e1512 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407));
                    reflected = _e1512;
                }
            }
            let _e1513 = lampHighlight;
            let _e1514 = reflected;
            reflected = (_e1514 + _e1513);
            let _e1516 = translucent;
            if _e1516 {
                let _e1517 = farBase;
                let _e1518 = n_21;
                let _e1519 = toward;
                let _e1525 = reflected;
                reflected = (_e1525 + (_e1517 * (0.96f * max(-(dot(_e1518, _e1519)), 0f))));
            }
            let _e1527 = reflected;
            let _e1528 = intensity_1;
            let _e1531 = attenuation;
            let _e1534 = direct_1;
            direct_1 = (_e1534 + ((_e1527 * _e1528.xyz) * (_e1531 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1536 = k_6;
            k_6 = (_e1536 + 1i);
        }
    }
    let _e1538 = isStrand;
    if _e1538 {
        let _e1539 = roughness_10;
        local_63 = max(_e1539, 0.8f);
    } else {
        let _e1541 = roughness_10;
        local_63 = _e1541;
    }
    let _e1542 = shadedBase;
    param_408 = _e1542;
    let _e1543 = metallic_5;
    param_409 = _e1543;
    let _e1544 = local_63;
    param_410 = _e1544;
    let _e1545 = ao_3;
    param_411 = _e1545;
    let _e1546 = n_21;
    param_412 = _e1546;
    let _e1547 = v_12;
    param_413 = _e1547;
    let _e1548 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_408), (&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414));
    let _e1549 = param_414;
    reflection_2 = _e1549;
    ambient_1 = _e1548;
    let _e1550 = translucent;
    if _e1550 {
        let _e1551 = n_21;
        let _e1553 = farBase;
        param_415 = _e1553;
        param_416 = 0f;
        param_417 = 1f;
        let _e1554 = ao_3;
        param_418 = _e1554;
        param_419 = -(_e1551);
        let _e1555 = v_12;
        param_420 = _e1555;
        let _e1556 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421));
        let _e1557 = param_421;
        mirrored = _e1557;
        behind_1 = _e1556;
        let _e1558 = behind_1;
        let _e1559 = mirrored;
        let _e1561 = ambient_1;
        ambient_1 = (_e1561 + (_e1558 - _e1559));
    }
    let _e1563 = shadedBase;
    param_422 = _e1563;
    let _e1564 = metallic_5;
    param_423 = _e1564;
    let _e1565 = ao_3;
    param_424 = _e1565;
    let _e1566 = n_21;
    param_425 = _e1566;
    let _e1567 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_422), (&param_423), (&param_424), (&param_425));
    flash_1 = _e1567;
    let _e1568 = debugView_u0028_();
    view_1 = _e1568;
    let _e1569 = view_1;
    if (_e1569 != 0i) {
        let _e1571 = direct_1;
        let _e1572 = flash_1;
        let _e1576 = unnamed.sun[3u];
        let _e1578 = ambient_1;
        let _e1579 = reflection_2;
        let _e1583 = unnamed.sun[3u];
        let _e1585 = reflection_2;
        let _e1588 = unnamed.sun[3u];
        let _e1590 = view_1;
        param_426 = _e1590;
        let _e1591 = base_8;
        param_427 = _e1591.xyz;
        let _e1593 = n_21;
        param_428 = _e1593;
        let _e1594 = roughness_10;
        param_429 = _e1594;
        param_430 = ((_e1571 + _e1572) * _e1576);
        param_431 = ((_e1578 - _e1579) * _e1583);
        param_432 = (_e1585 * _e1588);
        let _e1595 = shadow_3;
        param_433 = _e1595;
        let _e1596 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_426), (&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433));
        return _e1596;
    }
    let _e1597 = flash_1;
    let _e1598 = ambient_1;
    ambient_1 = (_e1598 + _e1597);
    let _e1600 = direct_1;
    let _e1601 = ambient_1;
    let _e1603 = emission;
    param_434 = ((_e1600 + _e1601) + _e1603);
    let _e1605 = applyHaze_u0028_vf3_u003b((&param_434));
    let _e1608 = unnamed.sun[3u];
    radiance = (_e1605 * _e1608);
    let _e1611 = surfaceMode[1u];
    if (_e1611 > 0.5f) {
        let _e1613 = radiance;
        let _e1616 = clamp(_e1613, vec3(0f), vec3(65504f));
        let _e1618 = base_8[3u];
        return vec4<f32>(_e1616.x, _e1616.y, _e1616.z, _e1618);
    }
    let _e1623 = radiance;
    param_435 = _e1623;
    let _e1624 = linearToSrgb_u0028_vf3_u003b((&param_435));
    let _e1626 = base_8[3u];
    return vec4<f32>(_e1624.x, _e1624.y, _e1624.z, _e1626);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_11: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_64: vec4<f32>;
    var param_436: vec3<f32>;
    var param_437: f32;
    var param_438: vec3<f32>;
    var param_439: vec2<f32>;
    var local_65: vec4<f32>;
    var param_440: i32;
    var param_441: vec3<f32>;
    var param_442: vec3<f32>;
    var param_443: f32;
    var param_444: vec3<f32>;
    var param_445: vec3<f32>;
    var param_446: vec3<f32>;
    var param_447: f32;
    var base_9: vec4<f32>;
    var n_22: vec3<f32>;
    var h_8: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_448: vec3<f32>;
    var param_449: vec3<f32>;
    var param_450: vec3<f32>;
    var param_451: vec2<f32>;
    var param_452: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_453: vec3<f32>;
    var param_454: vec3<f32>;
    var param_455: vec3<f32>;
    var param_456: i32;
    var param_457: vec3<f32>;
    var param_458: vec3<f32>;
    var param_459: f32;
    var param_460: vec3<f32>;
    var param_461: vec3<f32>;
    var param_462: vec3<f32>;
    var param_463: f32;
    var time_1: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_464: vec2<f32>;
    var mottling: f32;
    var param_465: vec2<f32>;
    var local_66: f32;
    var flashDist: f32;
    var heat: f32;
    var p_16: vec2<f32>;
    var wave_1: f32;
    var param_466: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_5: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_467: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_468: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_469: f32;
    var param_470: f32;
    var param_471: vec3<f32>;
    var param_472: vec2<f32>;
    var phi_10578_: bool;
    var phi_10975_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e505 = gl_FragCoord_1;
    let _e508 = unnamed.pixelToNdc;
    let _e512 = unnamed.pixelToNdc;
    let _e514 = ((_e505.xy * _e508.xy) + _e512.zw);
    let _e517 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e514.x, _e514.y, 1f, _e517);
    let _e522 = unnamed.drawMaterial;
    surfaceMode = _e522;
    let _e524 = unnamed.drawFactors;
    metalRoughOcclusion = _e524;
    let _e526 = unnamed.drawRegion;
    mapRegion = _e526;
    let _e528 = surfaceMode[0u];
    kind = _e528;
    let _e529 = kind;
    if (_e529 == 8f) {
        let _e531 = physicalColor_u0028_();
        pixel = _e531;
        let _e532 = debugView_u0028_();
        if (_e532 == 0i) {
            let _e534 = softEdge_u0028_();
            let _e536 = pixel[3u];
            pixel[3u] = (_e536 * _e534);
        }
        return;
    }
    let _e539 = world_1;
    let _e541 = unnamed.camera;
    path_1 = (_e539 - _e541.xyz);
    let _e544 = path_1;
    dist_1 = max(0.001f, length(_e544));
    let _e547 = path_1;
    let _e548 = dist_1;
    ray_2 = (_e547 / vec3(_e548));
    let _e551 = ray_2;
    let _e553 = unnamed.sun;
    light_11 = max(0f, dot(_e551, _e553.xyz));
    let _e557 = screenPosition;
    let _e560 = screenPosition[2u];
    ndc_8 = (_e557.xy / vec2(_e560));
    let _e563 = debugView_u0028_();
    view_2 = _e563;
    let _e564 = kind;
    if (_e564 == 7f) {
        let _e566 = view_2;
        if (_e566 == 0i) {
            let _e568 = ray_2;
            param_436 = _e568;
            let _e569 = light_11;
            param_437 = _e569;
            let _e570 = sky_u0028_vf3_u003b_f1_u003b((&param_436), (&param_437));
            param_438 = _e570;
            let _e571 = ndc_8;
            param_439 = _e571;
            let _e572 = grade_u0028_vf3_u003b_vf2_u003b((&param_438), (&param_439));
            local_64 = vec4<f32>(_e572.x, _e572.y, _e572.z, 1f);
        } else {
            let _e577 = view_2;
            let _e578 = (_e577 == 5i);
            phi_10578_ = _e578;
            if !(_e578) {
                let _e580 = view_2;
                let _e582 = view_2;
                phi_10578_ = ((_e580 > 9i) && (_e582 != 12i));
            }
            let _e586 = phi_10578_;
            if _e586 {
                let _e587 = view_2;
                param_440 = _e587;
                param_441 = vec3<f32>(0f, 0f, 0f);
                param_442 = vec3<f32>(0f, 0f, 0f);
                param_443 = 1f;
                param_444 = vec3<f32>(0f, 0f, 0f);
                param_445 = vec3<f32>(0f, 0f, 0f);
                param_446 = vec3<f32>(0f, 0f, 0f);
                param_447 = 1f;
                let _e588 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_440), (&param_441), (&param_442), (&param_443), (&param_444), (&param_445), (&param_446), (&param_447));
                local_65 = _e588;
            } else {
                local_65 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e589 = local_65;
            local_64 = _e589;
        }
        let _e590 = local_64;
        pixel = _e590;
        return;
    }
    let _e591 = albedo_1;
    let _e592 = coord_1;
    let _e593 = textureSample(atlasTexture, atlasSampler, _e592);
    base_9 = (_e591 * _e593);
    let _e595 = surfaceNormal_1;
    n_22 = normalize(_e595);
    let _e598 = unnamed.sun;
    let _e600 = ray_2;
    h_8 = normalize((_e598.xyz - _e600));
    let _e603 = base_9;
    rgb = _e603.xyz;
    let _e605 = world_1;
    let _e606 = dpdx(_e605);
    let _e607 = world_1;
    let _e608 = dpdy(_e607);
    let _e610 = gl_FragCoord_1[2u];
    let _e611 = dpdx(_e610);
    let _e613 = gl_FragCoord_1[2u];
    let _e614 = dpdy(_e613);
    let _e616 = n_22;
    param_448 = _e616;
    param_449 = _e606;
    param_450 = _e608;
    param_451 = vec2<f32>(_e611, _e614);
    param_452 = 0f;
    let _e617 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_448), (&param_449), (&param_450), (&param_451), (&param_452));
    shadow_4 = _e617;
    let _e618 = n_22;
    let _e620 = unnamed.sun;
    daylight = max(0f, dot(_e618, _e620.xyz));
    let _e624 = view_2;
    if (_e624 != 0i) {
        let _e627 = n_22[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e627))));
        let _e632 = rgb;
        param_453 = _e632;
        let _e633 = srgbToLinear_u0028_vf3_u003b((&param_453));
        let _e634 = rgb;
        let _e636 = daylight;
        let _e638 = shadow_4;
        param_454 = clamp((((_e634 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e636) * _e638), vec3(0f), vec3(1f));
        let _e643 = srgbToLinear_u0028_vf3_u003b((&param_454));
        let _e644 = rgb;
        let _e645 = skyTerm;
        param_455 = clamp((_e644 * _e645), vec3(0f), vec3(1f));
        let _e650 = srgbToLinear_u0028_vf3_u003b((&param_455));
        let _e651 = view_2;
        param_456 = _e651;
        param_457 = _e633;
        let _e652 = n_22;
        param_458 = _e652;
        param_459 = 1f;
        param_460 = _e643;
        param_461 = _e650;
        param_462 = vec3<f32>(0f, 0f, 0f);
        let _e653 = shadow_4;
        param_463 = _e653;
        let _e654 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_456), (&param_457), (&param_458), (&param_459), (&param_460), (&param_461), (&param_462), (&param_463));
        pixel = _e654;
        return;
    }
    let _e657 = unnamed.camera[3u];
    time_1 = _e657;
    let _e658 = world_1;
    let _e661 = world_1[1u];
    plane_13 = (_e658.xz + (vec2<f32>(0.371f, 1.033f) * _e661));
    let _e664 = plane_13;
    param_464 = floor((_e664 * 24f));
    let _e667 = hash21_u0028_vf2_u003b((&param_464));
    detail = (_e667 - 0.5f);
    let _e669 = plane_13;
    param_465 = (_e669 * 2.4f);
    let _e671 = noise2_u0028_vf2_u003b((&param_465));
    mottling = (_e671 - 0.5f);
    let _e673 = detail;
    let _e676 = mottling;
    local_66 = ((1f + (0.094f * _e673)) + (0.115f * _e676));
    let _e679 = world_1;
    let _e681 = unnamed.drawFlash;
    flashDist = length((_e679 - _e681.xyz));
    let _e687 = unnamed.drawFlash[3u];
    let _e688 = flashDist;
    let _e689 = flashDist;
    heat = (_e687 / (1f + ((_e688 * _e689) * 0.11f)));
    let _e694 = kind;
    if (_e694 == 2f) {
        let _e696 = world_1;
        p_16 = _e696.xz;
        let _e698 = p_16;
        let _e700 = time_1;
        let _e702 = time_1;
        param_466 = ((_e698 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e700 * 0.55f), (_e702 * 0.87f)));
        let _e706 = noise2_u0028_vf2_u003b((&param_466));
        wave_1 = _e706;
        let _e708 = p_16[1u];
        let _e711 = p_16[0u];
        let _e714 = time_1;
        swell = sin((((_e708 * 5f) + (_e711 * 2.1f)) + (_e714 * 2.4f)));
        let _e718 = swell;
        let _e720 = wave_1;
        let _e724 = wave_1;
        let _e727 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e718) + (0.14f * (_e720 - 0.5f))), 1f, ((0.21f * (_e724 - 0.5f)) + (0.038f * _e727))));
        let _e732 = ray_2;
        let _e733 = wn;
        r_5 = reflect(_e732, _e733);
        let _e735 = wn;
        let _e736 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e735, -(_e736)), 0f, 1f)), 3f)));
        let _e744 = r_5;
        let _e746 = unnamed.sun;
        glint = pow(max(dot(_e744, _e746.xyz), 0f), 138f);
        let _e751 = rgb;
        let _e752 = wave_1;
        let _e757 = unnamed.fog;
        let _e760 = r_5[1u];
        let _e765 = fresnel_1;
        c_11 = mix((_e751 * (0.63f + (_e752 * 0.17f))), mix(_e757.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e760 * 1.9f), 0f, 1f))), vec3(_e765));
        let _e768 = c_11;
        let _e769 = shadow_4;
        let _e773 = glint;
        let _e775 = light_11;
        let _e780 = shadow_4;
        c_11 = ((_e768 * (0.55f + (0.45f * _e769))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e773 * 2.1f) + (0.22f * pow(_e775, 9f)))) * _e780));
    } else {
        let _e783 = kind;
        if (_e783 == 3f) {
            let _e785 = rgb;
            c_11 = ((_e785 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e788 = kind;
            if (_e788 == 5f) {
                let _e790 = rgb;
                let _e791 = shadow_4;
                let _e795 = heat;
                c_11 = ((_e790 * (0.76f + (0.24f * _e791))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e795) * 0.93f));
            } else {
                let _e799 = kind;
                if (_e799 == 6f) {
                    let _e801 = plane_13;
                    param_467 = (_e801 * vec2<f32>(3f, 29f));
                    let _e803 = noise2_u0028_vf2_u003b((&param_467));
                    let _e806 = local_66;
                    local_66 = (_e806 + (0.13f * (_e803 - 0.5f)));
                }
                let _e809 = n_22[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e809))));
                let _e815 = world_1[1u];
                let _e819 = ambient_2;
                ambient_2 = (_e819 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e815))));
                let _e821 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e821);
                let _e823 = kind;
                if (_e823 == 1f) {
                    let _e825 = light_11;
                    let _e828 = direct_2;
                    direct_2 = (_e828 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e825, 3.5f)));
                    let _e830 = ambient_2;
                    ambient_2 = (_e830 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e832 = ray_2;
                let _e834 = n_22;
                let _e838 = dist_1;
                let _e842 = ambient_2;
                ambient_2 = (_e842 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e832), _e834), 0f)) * (1f - smoothstep(1f, 8f, _e838))));
                let _e844 = rgb;
                let _e845 = ambient_2;
                let _e846 = shadow_4;
                let _e847 = direct_2;
                let _e851 = local_66;
                c_11 = ((_e844 * (_e845 + (_e847 * _e846))) * _e851);
                let _e853 = kind;
                let _e854 = (_e853 == 4f);
                phi_10975_ = _e854;
                if _e854 {
                    let _e856 = n_22[1u];
                    phi_10975_ = (_e856 > 0.8f);
                }
                let _e859 = phi_10975_;
                if _e859 {
                    let _e860 = world_1;
                    param_468 = (_e860.xz * 0.54f);
                    let _e863 = noise2_u0028_vf2_u003b((&param_468));
                    let _e864 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e863 + (_e864 * 0.16f)));
                    let _e868 = n_22;
                    let _e869 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e868, _e869)))), 3f);
                    let _e875 = wet_1;
                    let _e878 = c_11;
                    c_11 = (_e878 * (1f - (0.23f * _e875)));
                    let _e880 = wet_1;
                    let _e882 = sheen;
                    let _e884 = detail;
                    let _e888 = c_11;
                    c_11 = (_e888 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e880) * _e882) * (0.75f + (_e884 * 0.32f))));
                    let _e890 = shadow_4;
                    let _e892 = n_22;
                    let _e893 = h_8;
                    let _e895 = mottling;
                    let _e901 = wet_1;
                    let _e905 = c_11;
                    c_11 = (_e905 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e890) * pow(max((dot(_e892, _e893) + (0.022f * _e895)), 0f), 74f)) * (0.1f + (0.64f * _e901))));
                }
                let _e907 = heat;
                let _e908 = rgb;
                let _e912 = c_11;
                c_11 = (_e912 + (((_e908 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e907) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e914 = shadow_4;
                let _e916 = ray_2;
                let _e917 = n_22;
                let _e924 = light_11;
                let _e926 = c_11;
                c_11 = (_e926 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e914) * pow(max((1f - abs(dot(_e916, _e917))), 0f), 3f)) * _e924));
            }
        }
    }
    let _e930 = unnamed.fog[3u];
    let _e932 = dist_1;
    let _e937 = world_1[1u];
    air_1 = (1f - exp(((-(_e930) * max(0f, (_e932 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e937 * 0.05f)), 0f, 1f))))));
    let _e946 = light_11;
    param_469 = _e946;
    let _e947 = hazeColor_u0028_f1_u003b((&param_469));
    airColor_1 = _e947;
    let _e948 = c_11;
    let _e949 = airColor_1;
    let _e950 = air_1;
    c_11 = mix(_e948, _e949, vec3(_e950));
    let _e953 = light_11;
    param_470 = _e953;
    let _e954 = hazeGlow_u0028_f1_u003b((&param_470));
    let _e955 = air_1;
    let _e958 = c_11;
    c_11 = (_e958 + (_e954 * (_e955 + 0.055f)));
    let _e960 = c_11;
    param_471 = _e960;
    let _e961 = ndc_8;
    param_472 = _e961;
    let _e962 = grade_u0028_vf3_u003b_vf2_u003b((&param_471), (&param_472));
    let _e964 = base_9[3u];
    let _e965 = softEdge_u0028_();
    pixel = vec4<f32>(_e962.x, _e962.y, _e962.z, (_e964 * _e965));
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
