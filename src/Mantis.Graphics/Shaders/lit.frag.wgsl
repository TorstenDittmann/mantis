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
    let _e435 = unnamed_1.hazeColors[1i];
    let _e437 = (*light);
    let _e440 = (*light);
    return (_e435.xyz * ((0.42f * pow(_e437, 38f)) + (0.29f * pow(_e440, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e436 = unnamed.sun;
    let _e439 = unnamed.sun;
    if (dot(_e436.xyz, _e439.xyz) > 0.00000000000000000001f) {
        let _e443 = (*light_1);
        local = (0.74f * (1f - pow(_e443, 4f)));
    } else {
        local = 0f;
    }
    let _e447 = local;
    away = _e447;
    let _e449 = unnamed.fog;
    let _e453 = unnamed_1.hazeColors[0i];
    let _e455 = away;
    return mix(_e449.xyz, _e453.xyz, vec3(_e455));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e434 = (*p);
    a = fract((_e434.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e438 = a;
    let _e439 = a;
    let _e444 = a;
    a = (_e444 + vec3(dot(_e438, (_e439.yzx + vec3(33.33f)))));
    let _e448 = a[0u];
    let _e450 = a[1u];
    let _e453 = a[2u];
    return fract(((_e448 + _e450) * _e453));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e439 = (*p_1);
    q = floor(_e439);
    let _e441 = (*p_1);
    f = fract(_e441);
    let _e443 = f;
    let _e444 = f;
    let _e446 = f;
    f = ((_e443 * _e444) * (vec2(3f) - (_e446 * 2f)));
    let _e451 = q;
    param = _e451;
    let _e452 = hash21_u0028_vf2_u003b((&param));
    let _e453 = q;
    param_1 = (_e453 + vec2<f32>(1f, 0f));
    let _e455 = hash21_u0028_vf2_u003b((&param_1));
    let _e457 = f[0u];
    let _e459 = q;
    param_2 = (_e459 + vec2<f32>(0f, 1f));
    let _e461 = hash21_u0028_vf2_u003b((&param_2));
    let _e462 = q;
    param_3 = (_e462 + vec2<f32>(1f, 1f));
    let _e464 = hash21_u0028_vf2_u003b((&param_3));
    let _e466 = f[0u];
    let _e469 = f[1u];
    return mix(mix(_e452, _e455, _e457), mix(_e461, _e464, _e466), _e469);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e433 = (*c);
    let _e439 = (*c);
    let _e442 = (*c);
    return select(pow(((_e433 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e439 / vec3(12.92f)), (_e442 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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

    let _e465 = unnamed_1.cascadeSettings[2u];
    reach = _e465;
    let _e468 = unnamed.drawThin[3u];
    let _e469 = reach;
    if (_e468 >= _e469) {
        return 1f;
    }
    let _e471 = reach;
    let _e473 = (NO_CONTACT_SHADOWS || (_e471 <= 0f));
    phi_1731_ = _e473;
    if !(_e473) {
        let _e477 = unnamed.drawLayers[1u];
        phi_1731_ = (_e477 > 0.5f);
    }
    let _e480 = phi_1731_;
    phi_1739_ = _e480;
    if !(_e480) {
        let _e482 = (*n);
        let _e483 = (*l);
        phi_1739_ = (dot(_e482, _e483) <= 0f);
    }
    let _e487 = phi_1739_;
    if _e487 {
        return 1f;
    }
    let _e488 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e488));
    let _e492 = unnamed_1.cameraViewProjection;
    let _e493 = (*p_2);
    origin = (_e492 * vec4<f32>(_e493.x, _e493.y, _e493.z, 1f));
    let _e500 = unnamed_1.cameraViewProjection;
    let _e501 = (*l);
    let _e502 = reach;
    let _e503 = (_e501 * _e502);
    delta = (_e500 * vec4<f32>(_e503.x, _e503.y, _e503.z, 0f));
    let _e509 = origin;
    let _e510 = delta;
    end = (_e509 + _e510);
    let _e513 = origin[3u];
    let _e514 = (_e513 <= 0f);
    phi_1785_ = _e514;
    if !(_e514) {
        let _e517 = end[3u];
        phi_1785_ = (_e517 <= 0f);
    }
    let _e520 = phi_1785_;
    if _e520 {
        return 1f;
    }
    let _e521 = origin;
    let _e524 = origin[3u];
    screen = (_e521.xy / vec2(_e524));
    let _e527 = end;
    let _e530 = end[3u];
    let _e533 = screen;
    let _e535 = size;
    pixels = length((((_e527.xy / vec2(_e530)) - _e533) * (_e535 * 0.5f)));
    let _e539 = pixels;
    if (_e539 <= 1f) {
        return 1f;
    }
    let _e541 = pixels;
    weight = smoothstep(1f, 4f, _e541);
    let _e543 = (*dpdx_);
    let _e544 = (*dpdy_);
    plane = cross(_e543, _e544);
    let _e546 = plane;
    let _e547 = plane;
    area = dot(_e546, _e547);
    let _e549 = area;
    if (_e549 > 0.00000000000000000001f) {
        let _e551 = plane;
        let _e552 = area;
        local_1 = (_e551 * inverseSqrt(_e552));
    } else {
        let _e555 = (*n);
        local_1 = _e555;
    }
    let _e556 = local_1;
    plane = _e556;
    let _e557 = plane;
    let _e558 = (*l);
    if (dot(_e557, _e558) < 0f) {
        let _e561 = plane;
        plane = -(_e561);
    }
    let _e563 = reach;
    let _e565 = (*dpdx_);
    let _e567 = (*dpdy_);
    clearance = max((0.01f * _e563), (0.1f * min(length(_e565), length(_e567))));
    let _e572 = origin;
    let _e574 = unnamed_1.cameraViewProjection;
    let _e575 = plane;
    let _e576 = reach;
    let _e578 = (_e575 * (0.02f * _e576));
    start = (_e572 + (_e574 * vec4<f32>(_e578.x, _e578.y, _e578.z, 0f)));
    k = 1i;
    loop {
        let _e585 = k;
        if (_e585 <= 8i) {
            let _e587 = k;
            t = (f32(_e587) / 8f);
            let _e590 = t;
            let _e591 = reach;
            let _e595 = unnamed.drawThin[3u];
            if ((_e590 * _e591) <= _e595) {
                continue;
            }
            let _e597 = start;
            let _e598 = delta;
            let _e599 = t;
            clip = (_e597 + (_e598 * _e599));
            let _e603 = clip[3u];
            if (_e603 <= 0f) {
                break;
            }
            let _e605 = clip;
            let _e608 = clip[3u];
            ndc = (_e605.xyz / vec3(_e608));
            let _e611 = ndc;
            let _e615 = any((abs(_e611.xy) > vec2<f32>(1f, 1f)));
            phi_1926_ = _e615;
            if !(_e615) {
                let _e618 = ndc[2u];
                phi_1926_ = (_e618 < 0f);
            }
            let _e621 = phi_1926_;
            phi_1933_ = _e621;
            if !(_e621) {
                let _e624 = ndc[2u];
                phi_1933_ = (_e624 > 1f);
            }
            let _e627 = phi_1933_;
            if _e627 {
                break;
            }
            let _e628 = ndc;
            let _e633 = size;
            let _e635 = size;
            let _e642 = size;
            uv = ((floor(clamp((((_e628.xy * 0.5f) + vec2(0.5f)) * _e633), vec2<f32>(0f, 0f), (_e635 - vec2(1f)))) + vec2(0.5f)) / _e642);
            let _e644 = uv;
            center = ((_e644 * 2f) - vec2(1f));
            let _e649 = uv[1u];
            uv[1u] = (1f - _e649);
            let _e652 = uv;
            let _e653 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e652, 0f);
            d = _e653.x;
            let _e655 = d;
            let _e657 = ndc[2u];
            if (_e655 <= _e657) {
                continue;
            }
            let _e661 = unnamed.drawLayers[3u];
            let _e662 = (_e661 > 0.5f);
            phi_1986_ = _e662;
            if _e662 {
                let _e663 = d;
                phi_1986_ = ((bitcast<u32>(_e663) & 1u) != 0u);
            }
            let _e668 = phi_1986_;
            if _e668 {
                continue;
            }
            let _e669 = uv;
            let _e670 = size;
            let _e672 = gl_FragCoord_1;
            offset = ((_e669 * _e670) - _e672.xy);
            let _e676 = gl_FragCoord_1[2u];
            let _e677 = (*depthSlope);
            let _e678 = offset;
            expected = (_e676 + dot(_e677, _e678));
            let _e681 = d;
            let _e682 = expected;
            let _e686 = gl_FragCoord_1[2u];
            let _e690 = offset[0u];
            let _e694 = offset[1u];
            if (abs((_e681 - _e682)) <= ((0.0000001f + (0.000002f * _e686)) * ((1f + abs(_e690)) + abs(_e694)))) {
                continue;
            }
            let _e700 = unnamed_1.cameraInverse;
            let _e701 = center;
            let _e702 = d;
            hit = (_e700 * vec4<f32>(_e701.x, _e701.y, _e702, 1f));
            let _e708 = hit[3u];
            let _e709 = hit;
            let _e712 = (_e709.xyz / vec3(_e708));
            hit[0u] = _e712.x;
            hit[1u] = _e712.y;
            hit[2u] = _e712.z;
            let _e719 = hit;
            let _e721 = (*p_2);
            let _e723 = plane;
            let _e725 = clearance;
            if (dot((_e719.xyz - _e721), _e723) <= _e725) {
                continue;
            }
            let _e727 = (*p_2);
            let _e728 = plane;
            let _e730 = (*l);
            let _e731 = t;
            let _e734 = reach;
            q_1 = (_e727 + (((_e728 * 0.02f) + (_e730 * _e731)) * _e734));
            let _e738 = unnamed.camera;
            let _e740 = q_1;
            let _e743 = unnamed.camera;
            let _e745 = hit;
            gap = (distance(_e738.xyz, _e740) - distance(_e743.xyz, _e745.xyz));
            let _e749 = gap;
            let _e750 = reach;
            let _e753 = gap;
            let _e754 = reach;
            if ((_e749 > (0.01f * _e750)) && (_e753 < _e754)) {
                let _e757 = k;
                let _e761 = weight;
                return mix(1f, (f32((_e757 - 1i)) / 8f), _e761);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e763 = k;
            k = (_e763 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e434 = (*gap_1);
    if (_e434 <= 0f) {
        local_2 = 1f;
    } else {
        let _e436 = (*gap_1);
        let _e438 = lightDepth;
        local_2 = exp((-(_e436) / max(_e438, 0.000001f)));
    }
    let _e442 = local_2;
    return _e442;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e432 = lightDepth;
    return (_e432 > 0f);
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

    let _e529 = (*i);
    let _e532 = unnamed_1.cascadeTexels[_e529];
    texel = _e532;
    let _e535 = unnamed_1.cascadeView[3u];
    count = _e535;
    let _e536 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e536).y);
    let _e542 = unnamed_1.cascadeSettings[1u];
    let _e543 = texel;
    let _e544 = size_1;
    let _e547 = size_1;
    radius = max((_e542 / (_e543 * _e544)), (1.5f / _e547));
    let _e550 = (*i);
    let _e553 = unnamed_1.cascadeMatrices[_e550];
    m = _e553;
    let _e554 = m;
    let _e555 = (*p_3);
    let _e556 = (*n_1);
    let _e557 = texel;
    let _e560 = (_e555 + (_e556 * (1.4f * _e557)));
    c_1 = (_e554 * vec4<f32>(_e560.x, _e560.y, _e560.z, 1f));
    let _e566 = m;
    let _e567 = (*dpdx_1);
    ex = (_e566 * vec4<f32>(_e567.x, _e567.y, _e567.z, 0f)).xyz;
    let _e574 = m;
    let _e575 = (*dpdy_1);
    ey = (_e574 * vec4<f32>(_e575.x, _e575.y, _e575.z, 0f)).xyz;
    let _e582 = ex;
    ux = (_e582.xy * 0.5f);
    let _e585 = ey;
    uy = (_e585.xy * 0.5f);
    let _e588 = c_1;
    uv_1 = ((_e588.xy * 0.5f) + vec2(0.5f));
    let _e594 = uv_1[1u];
    uv_1[1u] = (1f - _e594);
    let _e598 = ux[1u];
    ux[1u] = -(_e598);
    let _e602 = uy[1u];
    uy[1u] = -(_e602);
    let _e606 = ux[0u];
    let _e608 = uy[1u];
    let _e611 = ux[1u];
    let _e613 = uy[0u];
    det = ((_e606 * _e608) - (_e611 * _e613));
    let _e616 = det;
    if (abs(_e616) > 0.00000000000001f) {
        let _e620 = ex[2u];
        let _e622 = uy[1u];
        let _e625 = ey[2u];
        let _e627 = ux[1u];
        let _e631 = ey[2u];
        let _e633 = ux[0u];
        let _e636 = ex[2u];
        let _e638 = uy[0u];
        let _e642 = det;
        local_3 = (vec2<f32>(((_e620 * _e622) - (_e625 * _e627)), ((_e631 * _e633) - (_e636 * _e638))) / vec2(_e642));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e645 = local_3;
    slope = _e645;
    let _e646 = radius;
    let _e648 = texel;
    let _e650 = size_1;
    let _e652 = (*i);
    let _e655 = unnamed_1.cascadeDepths[_e652];
    limit = ((((4f * _e646) * _e648) * _e650) / _e655);
    let _e658 = c_1[2u];
    let _e659 = texel;
    let _e661 = (*i);
    let _e664 = unnamed_1.cascadeDepths[_e661];
    let _e667 = slope;
    let _e669 = size_1;
    let _e671 = limit;
    z = ((_e658 - ((0.6f * _e659) / _e664)) - min((length(_e667) / _e669), _e671));
    let _e674 = size_1;
    lo = vec2((0.5f / _e674));
    let _e677 = lo;
    hi = (vec2<f32>(1f, 1f) - _e677);
    v = 0f;
    let _e679 = entersSurface_u0028_();
    lightEnters = _e679;
    let _e680 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e680);
    let _e682 = uv_1;
    let _e683 = offset_1;
    let _e685 = lo;
    let _e686 = hi;
    q_2 = clamp((_e682 + _e683), _e685, _e686);
    let _e688 = z;
    let _e689 = slope;
    let _e690 = offset_1;
    let _e692 = limit;
    let _e694 = limit;
    plane_1 = (_e688 + clamp(dot(_e689, _e690), -(_e692), _e694));
    let _e697 = (*i);
    let _e700 = q_2[0u];
    let _e702 = count;
    let _e705 = q_2[1u];
    let _e707 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e697) + _e700) / _e702), _e705), 0f);
    d_1 = _e707.x;
    let _e709 = lightEnters;
    if _e709 {
        let _e710 = plane_1;
        let _e711 = d_1;
        let _e713 = (*i);
        let _e716 = unnamed_1.cascadeDepths[_e713];
        param_4 = ((_e710 - _e711) * _e716);
        let _e718 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e718;
    } else {
        let _e719 = plane_1;
        let _e720 = d_1;
        local_4 = step(_e719, _e720);
    }
    let _e722 = local_4;
    let _e723 = v;
    v = (_e723 + _e722);
    let _e725 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e725);
    let _e727 = uv_1;
    let _e728 = offset_2;
    let _e730 = lo;
    let _e731 = hi;
    q_3 = clamp((_e727 + _e728), _e730, _e731);
    let _e733 = z;
    let _e734 = slope;
    let _e735 = offset_2;
    let _e737 = limit;
    let _e739 = limit;
    plane_2 = (_e733 + clamp(dot(_e734, _e735), -(_e737), _e739));
    let _e742 = (*i);
    let _e745 = q_3[0u];
    let _e747 = count;
    let _e750 = q_3[1u];
    let _e752 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e742) + _e745) / _e747), _e750), 0f);
    d_2 = _e752.x;
    let _e754 = lightEnters;
    if _e754 {
        let _e755 = plane_2;
        let _e756 = d_2;
        let _e758 = (*i);
        let _e761 = unnamed_1.cascadeDepths[_e758];
        param_5 = ((_e755 - _e756) * _e761);
        let _e763 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e763;
    } else {
        let _e764 = plane_2;
        let _e765 = d_2;
        local_5 = step(_e764, _e765);
    }
    let _e767 = local_5;
    let _e768 = v;
    v = (_e768 + _e767);
    let _e770 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e770);
    let _e772 = uv_1;
    let _e773 = offset_3;
    let _e775 = lo;
    let _e776 = hi;
    q_4 = clamp((_e772 + _e773), _e775, _e776);
    let _e778 = z;
    let _e779 = slope;
    let _e780 = offset_3;
    let _e782 = limit;
    let _e784 = limit;
    plane_3 = (_e778 + clamp(dot(_e779, _e780), -(_e782), _e784));
    let _e787 = (*i);
    let _e790 = q_4[0u];
    let _e792 = count;
    let _e795 = q_4[1u];
    let _e797 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e787) + _e790) / _e792), _e795), 0f);
    d_3 = _e797.x;
    let _e799 = lightEnters;
    if _e799 {
        let _e800 = plane_3;
        let _e801 = d_3;
        let _e803 = (*i);
        let _e806 = unnamed_1.cascadeDepths[_e803];
        param_6 = ((_e800 - _e801) * _e806);
        let _e808 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e808;
    } else {
        let _e809 = plane_3;
        let _e810 = d_3;
        local_6 = step(_e809, _e810);
    }
    let _e812 = local_6;
    let _e813 = v;
    v = (_e813 + _e812);
    let _e815 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e815);
    let _e817 = uv_1;
    let _e818 = offset_4;
    let _e820 = lo;
    let _e821 = hi;
    q_5 = clamp((_e817 + _e818), _e820, _e821);
    let _e823 = z;
    let _e824 = slope;
    let _e825 = offset_4;
    let _e827 = limit;
    let _e829 = limit;
    plane_4 = (_e823 + clamp(dot(_e824, _e825), -(_e827), _e829));
    let _e832 = (*i);
    let _e835 = q_5[0u];
    let _e837 = count;
    let _e840 = q_5[1u];
    let _e842 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e832) + _e835) / _e837), _e840), 0f);
    d_4 = _e842.x;
    let _e844 = lightEnters;
    if _e844 {
        let _e845 = plane_4;
        let _e846 = d_4;
        let _e848 = (*i);
        let _e851 = unnamed_1.cascadeDepths[_e848];
        param_7 = ((_e845 - _e846) * _e851);
        let _e853 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e853;
    } else {
        let _e854 = plane_4;
        let _e855 = d_4;
        local_7 = step(_e854, _e855);
    }
    let _e857 = local_7;
    let _e858 = v;
    v = (_e858 + _e857);
    let _e860 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e860);
    let _e862 = uv_1;
    let _e863 = offset_5;
    let _e865 = lo;
    let _e866 = hi;
    q_6 = clamp((_e862 + _e863), _e865, _e866);
    let _e868 = z;
    let _e869 = slope;
    let _e870 = offset_5;
    let _e872 = limit;
    let _e874 = limit;
    plane_5 = (_e868 + clamp(dot(_e869, _e870), -(_e872), _e874));
    let _e877 = (*i);
    let _e880 = q_6[0u];
    let _e882 = count;
    let _e885 = q_6[1u];
    let _e887 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e877) + _e880) / _e882), _e885), 0f);
    d_5 = _e887.x;
    let _e889 = lightEnters;
    if _e889 {
        let _e890 = plane_5;
        let _e891 = d_5;
        let _e893 = (*i);
        let _e896 = unnamed_1.cascadeDepths[_e893];
        param_8 = ((_e890 - _e891) * _e896);
        let _e898 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e898;
    } else {
        let _e899 = plane_5;
        let _e900 = d_5;
        local_8 = step(_e899, _e900);
    }
    let _e902 = local_8;
    let _e903 = v;
    v = (_e903 + _e902);
    let _e905 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e905);
    let _e907 = uv_1;
    let _e908 = offset_6;
    let _e910 = lo;
    let _e911 = hi;
    q_7 = clamp((_e907 + _e908), _e910, _e911);
    let _e913 = z;
    let _e914 = slope;
    let _e915 = offset_6;
    let _e917 = limit;
    let _e919 = limit;
    plane_6 = (_e913 + clamp(dot(_e914, _e915), -(_e917), _e919));
    let _e922 = (*i);
    let _e925 = q_7[0u];
    let _e927 = count;
    let _e930 = q_7[1u];
    let _e932 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e922) + _e925) / _e927), _e930), 0f);
    d_6 = _e932.x;
    let _e934 = lightEnters;
    if _e934 {
        let _e935 = plane_6;
        let _e936 = d_6;
        let _e938 = (*i);
        let _e941 = unnamed_1.cascadeDepths[_e938];
        param_9 = ((_e935 - _e936) * _e941);
        let _e943 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e943;
    } else {
        let _e944 = plane_6;
        let _e945 = d_6;
        local_9 = step(_e944, _e945);
    }
    let _e947 = local_9;
    let _e948 = v;
    v = (_e948 + _e947);
    let _e950 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e950);
    let _e952 = uv_1;
    let _e953 = offset_7;
    let _e955 = lo;
    let _e956 = hi;
    q_8 = clamp((_e952 + _e953), _e955, _e956);
    let _e958 = z;
    let _e959 = slope;
    let _e960 = offset_7;
    let _e962 = limit;
    let _e964 = limit;
    plane_7 = (_e958 + clamp(dot(_e959, _e960), -(_e962), _e964));
    let _e967 = (*i);
    let _e970 = q_8[0u];
    let _e972 = count;
    let _e975 = q_8[1u];
    let _e977 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e967) + _e970) / _e972), _e975), 0f);
    d_7 = _e977.x;
    let _e979 = lightEnters;
    if _e979 {
        let _e980 = plane_7;
        let _e981 = d_7;
        let _e983 = (*i);
        let _e986 = unnamed_1.cascadeDepths[_e983];
        param_10 = ((_e980 - _e981) * _e986);
        let _e988 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e988;
    } else {
        let _e989 = plane_7;
        let _e990 = d_7;
        local_10 = step(_e989, _e990);
    }
    let _e992 = local_10;
    let _e993 = v;
    v = (_e993 + _e992);
    let _e995 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e995);
    let _e997 = uv_1;
    let _e998 = offset_8;
    let _e1000 = lo;
    let _e1001 = hi;
    q_9 = clamp((_e997 + _e998), _e1000, _e1001);
    let _e1003 = z;
    let _e1004 = slope;
    let _e1005 = offset_8;
    let _e1007 = limit;
    let _e1009 = limit;
    plane_8 = (_e1003 + clamp(dot(_e1004, _e1005), -(_e1007), _e1009));
    let _e1012 = (*i);
    let _e1015 = q_9[0u];
    let _e1017 = count;
    let _e1020 = q_9[1u];
    let _e1022 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1012) + _e1015) / _e1017), _e1020), 0f);
    d_8 = _e1022.x;
    let _e1024 = lightEnters;
    if _e1024 {
        let _e1025 = plane_8;
        let _e1026 = d_8;
        let _e1028 = (*i);
        let _e1031 = unnamed_1.cascadeDepths[_e1028];
        param_11 = ((_e1025 - _e1026) * _e1031);
        let _e1033 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1033;
    } else {
        let _e1034 = plane_8;
        let _e1035 = d_8;
        local_11 = step(_e1034, _e1035);
    }
    let _e1037 = local_11;
    let _e1038 = v;
    v = (_e1038 + _e1037);
    let _e1040 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1040);
    let _e1042 = uv_1;
    let _e1043 = offset_9;
    let _e1045 = lo;
    let _e1046 = hi;
    q_10 = clamp((_e1042 + _e1043), _e1045, _e1046);
    let _e1048 = z;
    let _e1049 = slope;
    let _e1050 = offset_9;
    let _e1052 = limit;
    let _e1054 = limit;
    plane_9 = (_e1048 + clamp(dot(_e1049, _e1050), -(_e1052), _e1054));
    let _e1057 = (*i);
    let _e1060 = q_10[0u];
    let _e1062 = count;
    let _e1065 = q_10[1u];
    let _e1067 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1057) + _e1060) / _e1062), _e1065), 0f);
    d_9 = _e1067.x;
    let _e1069 = lightEnters;
    if _e1069 {
        let _e1070 = plane_9;
        let _e1071 = d_9;
        let _e1073 = (*i);
        let _e1076 = unnamed_1.cascadeDepths[_e1073];
        param_12 = ((_e1070 - _e1071) * _e1076);
        let _e1078 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1078;
    } else {
        let _e1079 = plane_9;
        let _e1080 = d_9;
        local_12 = step(_e1079, _e1080);
    }
    let _e1082 = local_12;
    let _e1083 = v;
    v = (_e1083 + _e1082);
    let _e1085 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1085);
    let _e1087 = uv_1;
    let _e1088 = offset_10;
    let _e1090 = lo;
    let _e1091 = hi;
    q_11 = clamp((_e1087 + _e1088), _e1090, _e1091);
    let _e1093 = z;
    let _e1094 = slope;
    let _e1095 = offset_10;
    let _e1097 = limit;
    let _e1099 = limit;
    plane_10 = (_e1093 + clamp(dot(_e1094, _e1095), -(_e1097), _e1099));
    let _e1102 = (*i);
    let _e1105 = q_11[0u];
    let _e1107 = count;
    let _e1110 = q_11[1u];
    let _e1112 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1102) + _e1105) / _e1107), _e1110), 0f);
    d_10 = _e1112.x;
    let _e1114 = lightEnters;
    if _e1114 {
        let _e1115 = plane_10;
        let _e1116 = d_10;
        let _e1118 = (*i);
        let _e1121 = unnamed_1.cascadeDepths[_e1118];
        param_13 = ((_e1115 - _e1116) * _e1121);
        let _e1123 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1123;
    } else {
        let _e1124 = plane_10;
        let _e1125 = d_10;
        local_13 = step(_e1124, _e1125);
    }
    let _e1127 = local_13;
    let _e1128 = v;
    v = (_e1128 + _e1127);
    let _e1130 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1130);
    let _e1132 = uv_1;
    let _e1133 = offset_11;
    let _e1135 = lo;
    let _e1136 = hi;
    q_12 = clamp((_e1132 + _e1133), _e1135, _e1136);
    let _e1138 = z;
    let _e1139 = slope;
    let _e1140 = offset_11;
    let _e1142 = limit;
    let _e1144 = limit;
    plane_11 = (_e1138 + clamp(dot(_e1139, _e1140), -(_e1142), _e1144));
    let _e1147 = (*i);
    let _e1150 = q_12[0u];
    let _e1152 = count;
    let _e1155 = q_12[1u];
    let _e1157 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1147) + _e1150) / _e1152), _e1155), 0f);
    d_11 = _e1157.x;
    let _e1159 = lightEnters;
    if _e1159 {
        let _e1160 = plane_11;
        let _e1161 = d_11;
        let _e1163 = (*i);
        let _e1166 = unnamed_1.cascadeDepths[_e1163];
        param_14 = ((_e1160 - _e1161) * _e1166);
        let _e1168 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1168;
    } else {
        let _e1169 = plane_11;
        let _e1170 = d_11;
        local_14 = step(_e1169, _e1170);
    }
    let _e1172 = local_14;
    let _e1173 = v;
    v = (_e1173 + _e1172);
    let _e1175 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1175);
    let _e1177 = uv_1;
    let _e1178 = offset_12;
    let _e1180 = lo;
    let _e1181 = hi;
    q_13 = clamp((_e1177 + _e1178), _e1180, _e1181);
    let _e1183 = z;
    let _e1184 = slope;
    let _e1185 = offset_12;
    let _e1187 = limit;
    let _e1189 = limit;
    plane_12 = (_e1183 + clamp(dot(_e1184, _e1185), -(_e1187), _e1189));
    let _e1192 = (*i);
    let _e1195 = q_13[0u];
    let _e1197 = count;
    let _e1200 = q_13[1u];
    let _e1202 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1192) + _e1195) / _e1197), _e1200), 0f);
    d_12 = _e1202.x;
    let _e1204 = lightEnters;
    if _e1204 {
        let _e1205 = plane_12;
        let _e1206 = d_12;
        let _e1208 = (*i);
        let _e1211 = unnamed_1.cascadeDepths[_e1208];
        param_15 = ((_e1205 - _e1206) * _e1211);
        let _e1213 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1213;
    } else {
        let _e1214 = plane_12;
        let _e1215 = d_12;
        local_15 = step(_e1214, _e1215);
    }
    let _e1217 = local_15;
    let _e1218 = v;
    v = (_e1218 + _e1217);
    let _e1220 = v;
    return (_e1220 / 12f);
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

    let _e456 = (*p_4);
    let _e458 = unnamed.camera;
    let _e462 = unnamed_1.cascadeView;
    depth = dot((_e456 - _e458.xyz), _e462.xyz);
    let _e467 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e467);
    let _e471 = unnamed_1.cascadeSettings[3u];
    previous = _e471;
    i_1 = 0i;
    loop {
        let _e472 = i_1;
        if (_e472 < 4i) {
            let _e474 = i_1;
            let _e475 = count_1;
            if (_e474 >= _e475) {
                break;
            }
            let _e477 = i_1;
            let _e480 = unnamed_1.cascadeSplits[_e477];
            split = _e480;
            let _e481 = depth;
            let _e482 = split;
            if (_e481 <= _e482) {
                let _e484 = i_1;
                param_16 = _e484;
                let _e485 = (*p_4);
                param_17 = _e485;
                let _e486 = (*n_2);
                param_18 = _e486;
                let _e487 = (*dpdx_2);
                param_19 = _e487;
                let _e488 = (*dpdy_2);
                param_20 = _e488;
                let _e489 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e489;
                let _e490 = split;
                let _e491 = previous;
                let _e495 = unnamed_1.cascadeSettings[0u];
                band = ((_e490 - _e491) * _e495);
                let _e497 = band;
                if (_e497 > 0f) {
                    let _e499 = split;
                    let _e500 = band;
                    let _e502 = split;
                    let _e503 = depth;
                    local_16 = smoothstep((_e499 - _e500), _e502, _e503);
                } else {
                    local_16 = 0f;
                }
                let _e505 = local_16;
                f_1 = _e505;
                let _e506 = f_1;
                if (_e506 > 0f) {
                    let _e508 = v_1;
                    let _e509 = i_1;
                    let _e511 = count_1;
                    if ((_e509 + 1i) < _e511) {
                        let _e513 = i_1;
                        param_21 = (_e513 + 1i);
                        let _e515 = (*p_4);
                        param_22 = _e515;
                        let _e516 = (*n_2);
                        param_23 = _e516;
                        let _e517 = (*dpdx_2);
                        param_24 = _e517;
                        let _e518 = (*dpdy_2);
                        param_25 = _e518;
                        let _e519 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e519;
                    } else {
                        local_17 = 1f;
                    }
                    let _e520 = local_17;
                    let _e521 = f_1;
                    v_1 = mix(_e508, _e520, _e521);
                }
                let _e523 = v_1;
                return _e523;
            }
            let _e524 = split;
            previous = _e524;
            continue;
        } else {
            break;
        }
        continuing {
            let _e525 = i_1;
            i_1 = (_e525 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e438 = (*uv_2);
    let _e439 = textureSample(shadowMapTexture, shadowMapSampler, _e438);
    d_13 = _e439.x;
    let _e441 = entersSurface_u0028_();
    if _e441 {
        let _e442 = (*z_1);
        let _e443 = d_13;
        let _e445 = (*range);
        param_26 = ((_e442 - _e443) * _e445);
        let _e447 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e447;
    } else {
        let _e448 = (*z_1);
        let _e449 = d_13;
        local_18 = step(_e448, _e449);
    }
    let _e451 = local_18;
    return _e451;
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

    let _e456 = (*p_5);
    let _e458 = (*p_5);
    edge = min(_e456.xy, (vec2(1f) - _e458.xy));
    let _e464 = edge[0u];
    let _e466 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e464, _e466));
    let _e469 = fade;
    let _e470 = (_e469 == 0f);
    phi_562_ = _e470;
    if !(_e470) {
        let _e473 = (*p_5)[2u];
        phi_562_ = (_e473 < 0f);
    }
    let _e476 = phi_562_;
    phi_569_ = _e476;
    if !(_e476) {
        let _e479 = (*p_5)[2u];
        phi_569_ = (_e479 > 1f);
    }
    let _e482 = phi_569_;
    if _e482 {
        return 1f;
    }
    let _e483 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e483)));
    let _e489 = (*p_5)[2u];
    z_2 = (_e489 - 0.00024f);
    range_1 = 0f;
    let _e494 = unnamed.drawLightProjection[0][2u];
    let _e498 = unnamed.drawLightProjection[1][2u];
    let _e502 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e494, _e498, _e502)), 0.000001f));
    let _e507 = z_2;
    param_27 = _e507;
    let _e508 = (*p_5);
    param_28 = _e508.xy;
    let _e510 = range_1;
    param_29 = _e510;
    let _e511 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e511;
    let _e512 = d_14;
    a_1 = (_e512 * vec2<f32>(0.53f, 1.23f));
    let _e514 = d_14;
    b = (_e514 * vec2<f32>(1.23f, -0.53f));
    let _e516 = (*p_5);
    let _e518 = a_1;
    let _e520 = z_2;
    param_30 = _e520;
    param_31 = (_e516.xy + _e518);
    let _e521 = range_1;
    param_32 = _e521;
    let _e522 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e523 = (*p_5);
    let _e525 = a_1;
    let _e527 = z_2;
    param_33 = _e527;
    param_34 = (_e523.xy - _e525);
    let _e528 = range_1;
    param_35 = _e528;
    let _e529 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e531 = v_2;
    v_2 = (_e531 + (_e522 + _e529));
    let _e533 = (*p_5);
    let _e535 = b;
    let _e537 = z_2;
    param_36 = _e537;
    param_37 = (_e533.xy + _e535);
    let _e538 = range_1;
    param_38 = _e538;
    let _e539 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e540 = (*p_5);
    let _e542 = b;
    let _e544 = z_2;
    param_39 = _e544;
    param_40 = (_e540.xy - _e542);
    let _e545 = range_1;
    param_41 = _e545;
    let _e546 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e548 = v_2;
    v_2 = (_e548 + (_e539 + _e546));
    let _e550 = v_2;
    let _e552 = fade;
    return mix(1f, (_e550 * 0.2f), _e552);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e441 = (*at);
    (*at) = clamp(_e441, 0f, 8f);
    let _e443 = (*at);
    k_1 = min(i32(_e443), 7i);
    let _e446 = k_1;
    if (_e446 == 0i) {
        local_19 = 0f;
    } else {
        let _e448 = k_1;
        if (_e448 <= 4i) {
            let _e450 = k_1;
            let _e453 = (*smokeNear)[(_e450 - 1i)];
            local_20 = _e453;
        } else {
            let _e454 = k_1;
            let _e457 = (*smokeFar)[(_e454 - 5i)];
            local_20 = _e457;
        }
        let _e458 = local_20;
        local_19 = _e458;
    }
    let _e459 = local_19;
    before = _e459;
    let _e460 = k_1;
    if (_e460 < 4i) {
        let _e462 = k_1;
        let _e464 = (*smokeNear)[_e462];
        local_21 = _e464;
    } else {
        let _e465 = k_1;
        let _e468 = (*smokeFar)[(_e465 - 4i)];
        local_21 = _e468;
    }
    let _e469 = local_21;
    smokeAfter = _e469;
    let _e470 = before;
    let _e471 = smokeAfter;
    let _e472 = (*at);
    let _e473 = k_1;
    return exp(-(mix(_e470, _e471, (_e472 - f32(_e473)))));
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
        let _e454 = unnamed_1.smokeMap[3i][2u];
        phi_2465_ = (_e454 < 0.5f);
    }
    let _e457 = phi_2465_;
    if _e457 {
        return 1f;
    }
    let _e460 = unnamed_1.smokeMap[2i];
    let _e461 = (*p_6);
    at_1 = dot(_e460, vec4<f32>(_e461.x, _e461.y, _e461.z, 1f));
    let _e469 = unnamed_1.smokeMap[0i];
    let _e470 = (*p_6);
    let _e478 = unnamed_1.smokeMap[1i];
    let _e479 = (*p_6);
    uv_3 = vec2<f32>(dot(_e469, vec4<f32>(_e470.x, _e470.y, _e470.z, 1f)), dot(_e478, vec4<f32>(_e479.x, _e479.y, _e479.z, 1f)));
    let _e486 = at_1;
    let _e487 = (_e486 <= 0f);
    phi_2504_ = _e487;
    if !(_e487) {
        let _e489 = uv_3;
        phi_2504_ = any((_e489 < vec2<f32>(0f, 0f)));
    }
    let _e493 = phi_2504_;
    phi_2515_ = _e493;
    if !(_e493) {
        let _e495 = uv_3;
        let _e499 = unnamed_1.smokeMap[3i][1u];
        phi_2515_ = any((_e495 >= vec2((_e499 - 1f))));
    }
    let _e505 = phi_2515_;
    if _e505 {
        return 1f;
    }
    let _e506 = uv_3;
    a_2 = vec2<i32>(_e506);
    side = vec2<i32>(2i, 1i);
    let _e511 = unnamed_1.smokeMap[3i][0u];
    let _e514 = a_2;
    let _e515 = side;
    corner = (vec2<i32>(i32(_e511), 0i) + (_e514 * _e515));
    let _e518 = uv_3;
    let _e519 = a_2;
    f_2 = (_e518 - vec2<f32>(_e519));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e522 = n_3;
        if (_e522 < 4i) {
            let _e524 = n_3;
            let _e526 = n_3;
            smokeStep = vec2<i32>((_e524 & 1i), (_e526 >> u32(1i)));
            let _e530 = corner;
            let _e531 = smokeStep;
            let _e532 = side;
            texel_1 = (_e530 + (_e531 * _e532));
            let _e536 = smokeStep[0u];
            if (_e536 == 1i) {
                let _e539 = f_2[0u];
                local_22 = _e539;
            } else {
                let _e541 = f_2[0u];
                local_22 = (1f - _e541);
            }
            let _e543 = local_22;
            let _e545 = smokeStep[1u];
            if (_e545 == 1i) {
                let _e548 = f_2[1u];
                local_23 = _e548;
            } else {
                let _e550 = f_2[1u];
                local_23 = (1f - _e550);
            }
            let _e552 = local_23;
            share = (_e543 * _e552);
            let _e554 = share;
            let _e555 = texel_1;
            let _e556 = textureLoad(localLightDataTexture, _e555, 0i);
            let _e558 = smokeNear_1;
            smokeNear_1 = (_e558 + (_e556 * _e554));
            let _e560 = share;
            let _e561 = texel_1;
            let _e563 = textureLoad(localLightDataTexture, (_e561 + vec2<i32>(1i, 0i)), 0i);
            let _e565 = smokeFar_1;
            smokeFar_1 = (_e565 + (_e563 * _e560));
            continue;
        } else {
            break;
        }
        continuing {
            let _e567 = n_3;
            n_3 = (_e567 + 1i);
        }
    }
    let _e569 = smokeNear_1;
    param_42 = _e569;
    let _e570 = smokeFar_1;
    param_43 = _e570;
    let _e571 = at_1;
    param_44 = _e571;
    let _e572 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e572;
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
        let _e448 = (*layer)[1u];
        phi_2201_ = (_e448 <= 0f);
    }
    let _e451 = phi_2201_;
    phi_2208_ = _e451;
    if !(_e451) {
        let _e454 = (*map)[3u];
        phi_2208_ = (_e454 <= 0f);
    }
    let _e457 = phi_2208_;
    phi_2215_ = _e457;
    if !(_e457) {
        let _e460 = (*l_1)[1u];
        phi_2215_ = (_e460 <= 0.01f);
    }
    let _e463 = phi_2215_;
    if _e463 {
        return 1f;
    }
    let _e465 = (*p_7)[1u];
    let _e467 = (*layer)[0u];
    let _e470 = (*layer)[1u];
    h = max(((_e465 - _e467) / _e470), 0f);
    let _e473 = h;
    if (_e473 >= 1f) {
        return 1f;
    }
    let _e475 = (*p_7);
    let _e477 = (*l_1);
    let _e480 = (*layer)[0u];
    let _e482 = (*p_7)[1u];
    let _e485 = (*l_1)[1u];
    let _e489 = (*layer);
    let _e493 = (*map)[0u];
    at_2 = ((((_e475.xz + (_e477.xz * ((_e480 - _e482) / _e485))) - _e489.zw) * _e493) - vec2(0.5f));
    let _e497 = at_2;
    side_1 = abs(((_e497 / vec2(127.5f)) - vec2(1f)));
    let _e504 = side_1[0u];
    let _e506 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e504, _e506)));
    let _e511 = (*map)[2u];
    light_2 = _e511;
    let _e512 = inside;
    if (_e512 > 0f) {
        let _e514 = at_2;
        let _e517 = (*map)[1u];
        texel_2 = (vec2<i32>(_e514) + vec2<i32>(i32(_e517), 0i));
        let _e521 = at_2;
        f_3 = fract(_e521);
        let _e523 = texel_2;
        let _e524 = textureLoad(localLightDataTexture, _e523, 0i);
        let _e525 = texel_2;
        let _e527 = textureLoad(localLightDataTexture, (_e525 + vec2<i32>(1i, 0i)), 0i);
        let _e529 = f_3[0u];
        let _e532 = texel_2;
        let _e534 = textureLoad(localLightDataTexture, (_e532 + vec2<i32>(0i, 1i)), 0i);
        let _e535 = texel_2;
        let _e537 = textureLoad(localLightDataTexture, (_e535 + vec2<i32>(1i, 1i)), 0i);
        let _e539 = f_3[0u];
        let _e543 = f_3[1u];
        depth_1 = mix(mix(_e524, _e527, vec4(_e529)), mix(_e534, _e537, vec4(_e539)), vec4(_e543));
        let _e546 = h;
        part = i32((4f * _e546));
        let _e549 = light_2;
        let _e550 = part;
        let _e552 = depth_1[_e550];
        let _e553 = part;
        if (_e553 < 3i) {
            let _e555 = part;
            let _e558 = depth_1[(_e555 + 1i)];
            local_24 = _e558;
        } else {
            local_24 = 0f;
        }
        let _e559 = local_24;
        let _e560 = h;
        let _e566 = inside;
        light_2 = mix(_e549, exp(-(mix(_e552, _e559, fract((4f * _e560))))), _e566);
    }
    let _e568 = light_2;
    let _e570 = (*map)[3u];
    return mix(1f, _e568, _e570);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e436 = (*v_3);
    let _e437 = (*v_3);
    length2_ = dot(_e436, _e437);
    let _e439 = length2_;
    if (_e439 > 0.00000000000000000001f) {
        let _e441 = (*v_3);
        let _e442 = length2_;
        local_25 = (_e441 * inverseSqrt(_e442));
    } else {
        let _e445 = (*fallback);
        local_25 = _e445;
    }
    let _e446 = local_25;
    return _e446;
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

    let _e474 = unnamed.sun;
    param_45 = _e474.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e476 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e476;
    let _e477 = world_1;
    param_47 = _e477;
    let _e478 = l_2;
    param_48 = _e478;
    let _e480 = unnamed_1.cloudLayer;
    param_49 = _e480;
    let _e482 = unnamed_1.cloudMap;
    param_50 = _e482;
    let _e483 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e483;
    let _e484 = world_1;
    let _e485 = smokeBall;
    let _e489 = smokeBall[3u];
    let _e490 = l_2;
    param_51 = ((_e484 + _e485.xyz) + (_e490 * _e489));
    let _e493 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e494 = clouds;
    clouds = (_e494 * _e493);
    let _e498 = unnamed.drawLayers[2u];
    if (_e498 > 0.5f) {
        let _e500 = clouds;
        return _e500;
    }
    phi_2904_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e504 = unnamed_1.cascadeView[3u];
        phi_2904_ = (_e504 < 0.5f);
    }
    let _e507 = phi_2904_;
    if _e507 {
        let _e509 = unnamed.drawLightProjection;
        let _e510 = world_1;
        let _e511 = surfaceNormal_1;
        let _e513 = (_e510 + (_e511 * 0.022f));
        shadowCoord = (_e509 * vec4<f32>(_e513.x, _e513.y, _e513.z, 1f)).xyz;
        let _e520 = shadowCoord;
        let _e524 = ((_e520.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e524.x;
        shadowCoord[1u] = _e524.y;
        let _e529 = entersSurface_u0028_();
        if _e529 {
            let _e531 = unnamed.drawLightProjection;
            let _e532 = world_1;
            let _e533 = shadowOffset;
            let _e534 = (_e532 + _e533);
            param_52 = (((_e531 * vec4<f32>(_e534.x, _e534.y, _e534.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e543 = visibility_u0028_vf3_u003b((&param_52));
            let _e544 = clouds;
            return (_e543 * _e544);
        }
        let _e546 = (*through);
        if (_e546 > 0f) {
            let _e548 = shadowCoord;
            let _e550 = unnamed.drawLightProjection;
            let _e551 = l_2;
            let _e552 = (*through);
            let _e553 = (_e551 * _e552);
            param_53 = (_e548 + ((_e550 * vec4<f32>(_e553.x, _e553.y, _e553.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e562 = visibility_u0028_vf3_u003b((&param_53));
            let _e563 = clouds;
            return (_e562 * _e563);
        }
        let _e565 = shadowCoord;
        param_54 = _e565;
        let _e566 = visibility_u0028_vf3_u003b((&param_54));
        let _e567 = clouds;
        return (_e566 * _e567);
    }
    let _e569 = (*n_4);
    let _e570 = l_2;
    if (dot(_e569, _e570) < 0f) {
        let _e573 = (*n_4);
        local_26 = -(_e573);
    } else {
        let _e575 = (*n_4);
        local_26 = _e575;
    }
    let _e576 = local_26;
    b_1 = _e576;
    let _e577 = entersSurface_u0028_();
    lightEnters_1 = _e577;
    let _e578 = lightEnters_1;
    if _e578 {
        let _e579 = world_1;
        let _e580 = shadowOffset;
        param_55 = (_e579 + _e580);
        let _e582 = l_2;
        param_56 = _e582;
        let _e583 = (*dpdx_3);
        param_57 = _e583;
        let _e584 = (*dpdy_3);
        param_58 = _e584;
        let _e585 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e586 = clouds;
        return (_e585 * _e586);
    }
    let _e588 = (*through);
    if (_e588 > 0f) {
        let _e590 = world_1;
        let _e591 = l_2;
        let _e592 = (*through);
        param_59 = (_e590 + (_e591 * _e592));
        let _e595 = b_1;
        param_60 = _e595;
        let _e596 = (*dpdx_3);
        param_61 = _e596;
        let _e597 = (*dpdy_3);
        param_62 = _e597;
        let _e598 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e599 = clouds;
        return (_e598 * _e599);
    }
    let _e601 = world_1;
    param_63 = _e601;
    let _e602 = b_1;
    param_64 = _e602;
    let _e603 = (*dpdx_3);
    param_65 = _e603;
    let _e604 = (*dpdy_3);
    param_66 = _e604;
    let _e605 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e605;
    let _e606 = mapped;
    if (_e606 > 0f) {
        let _e608 = mapped;
        let _e609 = world_1;
        param_67 = _e609;
        let _e610 = b_1;
        param_68 = _e610;
        let _e611 = l_2;
        param_69 = _e611;
        let _e612 = (*dpdx_3);
        param_70 = _e612;
        let _e613 = (*dpdy_3);
        param_71 = _e613;
        let _e614 = (*depthSlope_1);
        param_72 = _e614;
        let _e615 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e617 = clouds;
        local_27 = ((_e608 * _e615) * _e617);
    } else {
        local_27 = 0f;
    }
    let _e619 = local_27;
    return _e619;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e433 = (*c_2);
    (*c_2) = clamp(_e433, vec3(0f), vec3(1f));
    let _e437 = (*c_2);
    let _e442 = (*c_2);
    let _e444 = (*c_2);
    return select(((pow(_e437, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e442 * 12.92f), (_e444 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e436 = unnamed_1.bakedLight[0i];
    let _e439 = (*x);
    let _e440 = (*y);
    let _e443 = textureLoad(environmentMapTexture, (vec2<i32>(_e436.xy) + vec2<i32>(_e439, _e440)), 0i);
    return _e443;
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

    let _e455 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e455.xyz);
    phi_5273_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e462 = unnamed_1.bakedLight[0i][2u];
        phi_5273_ = (_e462 < 0.5f);
    }
    let _e465 = phi_5273_;
    phi_5280_ = _e465;
    if !(_e465) {
        let _e468 = count_2[0u];
        phi_5280_ = (_e468 < 1i);
    }
    let _e471 = phi_5280_;
    if _e471 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e472 = world_1;
    let _e475 = unnamed_1.bakedLight[1i];
    let _e480 = unnamed_1.bakedLight[2i];
    cell = ((_e472 - _e475.xyz) / _e480.xyz);
    let _e483 = count_2;
    last = vec3<f32>((_e483 - vec3(1i)));
    let _e487 = cell;
    let _e489 = cell;
    let _e490 = last;
    beyond = max(-(_e487), (_e489 - _e490));
    let _e494 = beyond[0u];
    let _e496 = beyond[1u];
    let _e498 = beyond[2u];
    if (max(_e494, max(_e496, _e498)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e502 = cell;
    let _e506 = last;
    at_3 = vec3<i32>(clamp(floor((_e502 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e506));
    let _e512 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e512) / 8i);
    let _e516 = at_3[2u];
    let _e518 = count_2[1u];
    let _e521 = at_3[1u];
    let _e524 = count_2[0u];
    let _e527 = at_3[0u];
    index = ((((_e516 * _e518) + _e521) * _e524) + _e527);
    let _e529 = index;
    let _e530 = columns;
    x_1 = ((_e529 - (i32(floor((f32(_e529) / f32(_e530)))) * _e530)) * 8i);
    let _e542 = unnamed_1.bakedLight[1i][3u];
    let _e544 = index;
    let _e545 = columns;
    y_1 = (i32(_e542) + ((_e544 / _e545) * 9i));
    let _e549 = x_1;
    param_73 = (_e549 + 3i);
    let _e551 = y_1;
    param_74 = _e551;
    let _e552 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e552.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e555 = (*n_5);
    across = vec4<f32>(1f, _e555.x, _e555.y, _e555.z);
    let _e560 = x_1;
    param_75 = _e560;
    let _e561 = y_1;
    param_76 = _e561;
    let _e562 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e563 = across;
    let _e565 = x_1;
    param_77 = (_e565 + 1i);
    let _e567 = y_1;
    param_78 = _e567;
    let _e568 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e569 = across;
    let _e571 = x_1;
    param_79 = (_e571 + 2i);
    let _e573 = y_1;
    param_80 = _e573;
    let _e574 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e575 = across;
    light_3 = vec3<f32>(dot(_e562, _e563), dot(_e568, _e569), dot(_e574, _e575));
    let _e578 = light_3;
    let _e582 = unnamed_1.skyLight[1i];
    let _e587 = unnamed.sun[3u];
    param_81 = ((max(_e578, vec3<f32>(0f, 0f, 0f)) * _e582.xyz) * _e587);
    let _e589 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e589;
}

fn debugDraw_u0028_() -> i32 {
    let _e433 = surfaceMode[2u];
    return i32(_e433);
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
    let _e447 = (*view);
    if (_e447 == 1i) {
        let _e449 = (*base);
        param_82 = _e449;
        let _e450 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e450;
    } else {
        let _e451 = (*view);
        if (_e451 == 2i) {
            let _e453 = (*n_6);
            c_3 = clamp(((_e453 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e460 = (*view);
            if (_e460 == 3i) {
                let _e462 = (*roughness);
                c_3 = vec3(_e462);
            } else {
                let _e464 = (*view);
                if (_e464 == 4i) {
                    let _e466 = world_1;
                    let _e468 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e466, _e468.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e477 = (*view);
                    if (_e477 == 5i) {
                        let _e479 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e479 + 1i)) * 10368889u) & 16777215u);
                        let _e484 = id;
                        let _e488 = id;
                        let _e493 = id;
                        c_3 = (vec3<f32>(f32((_e484 >> u32(16i))), f32(((_e488 >> u32(8i)) & 255u)), f32((_e493 & 255u))) / vec3(255f));
                    } else {
                        let _e499 = (*view);
                        if (_e499 == 6i) {
                            let _e501 = (*direct);
                            param_83 = _e501;
                            let _e502 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e502;
                        } else {
                            let _e503 = (*view);
                            if (_e503 == 7i) {
                                let _e505 = (*indirect);
                                param_84 = _e505;
                                let _e506 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e506;
                            } else {
                                let _e507 = (*view);
                                if (_e507 == 8i) {
                                    let _e509 = (*reflection);
                                    param_85 = _e509;
                                    let _e510 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e510;
                                } else {
                                    let _e511 = (*view);
                                    if (_e511 == 9i) {
                                        let _e513 = (*shadow);
                                        c_3 = vec3(_e513);
                                    } else {
                                        let _e515 = (*view);
                                        if (_e515 == 12i) {
                                            let _e517 = (*n_6);
                                            param_86 = _e517;
                                            let _e518 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e518;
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
    let _e519 = c_3;
    return vec4<f32>(_e519.x, _e519.y, _e519.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e437 = unnamed.sun[3u];
    let _e438 = (*c_4);
    (*c_4) = (_e438 * _e437);
    let _e440 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e440 - vec3(0.68f)));
    let _e444 = (*c_4);
    let _e446 = toe;
    let _e448 = toe;
    (*c_4) = (min(_e444, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e446 * 0.34f) / (_e448 + vec3(0.34f))));
    let _e453 = (*c_4);
    (*c_4) = (((_e453 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e459 = (*c_4);
    let _e462 = (*c_4);
    (*c_4) = mix(vec3(dot(_e459, vec3<f32>(0.24f, 0.67f, 0.09f))), _e462, vec3(1.11f));
    let _e466 = (*c_4)[2u];
    let _e470 = (*c_4);
    (*c_4) = (_e470 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e466))));
    let _e472 = (*c_4);
    let _e473 = (*ndc_1);
    let _e474 = (*ndc_1);
    return (_e472 * (1f - (0.105f * dot(_e473, _e474))));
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

    let _e445 = (*dir)[1u];
    up = max(_e445, 0f);
    let _e448 = unnamed.fog;
    let _e450 = up;
    c_5 = mix(_e448.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e450)));
    let _e454 = c_5;
    let _e455 = up;
    c_5 = mix(_e454, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e455)));
    let _e459 = (*light_4);
    halo = pow(_e459, 9f);
    let _e461 = halo;
    let _e463 = c_5;
    c_5 = (_e463 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e461));
    let _e465 = (*dir);
    let _e467 = up;
    let _e473 = unnamed.camera[3u];
    st = ((_e465.xz * (1.65f / (_e467 + 0.085f))) + vec2<f32>((_e473 * 0.009f), 0f));
    let _e477 = st;
    param_87 = _e477;
    let _e478 = noise2_u0028_vf2_u003b((&param_87));
    let _e480 = st;
    param_88 = (_e480 * 2.15f);
    let _e482 = noise2_u0028_vf2_u003b((&param_88));
    let _e485 = st;
    param_89 = (_e485 * 5.2f);
    let _e487 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e478) + (0.29f * _e482)) + (0.16f * _e487));
    let _e490 = cloud;
    let _e492 = up;
    cover = (smoothstep(0.48f, 0.72f, _e490) * smoothstep(0.015f, 0.19f, _e492));
    let _e495 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e495)));
    let _e499 = c_5;
    let _e500 = cloudTint;
    let _e501 = halo;
    let _e504 = cover;
    c_5 = mix(_e499, (_e500 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e501)), vec3((_e504 * 0.85f)));
    let _e508 = (*light_4);
    let _e511 = (*light_4);
    let _e516 = c_5;
    c_5 = (_e516 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e508, 74f) * 0.55f) + (0.62f * pow(_e511, 580f)))));
    let _e518 = c_5;
    let _e519 = (*light_4);
    return (_e518 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e519)));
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

    let _e441 = screenPosition[3u];
    reach_1 = _e441;
    let _e442 = reach_1;
    if (_e442 <= 0f) {
        return 1f;
    }
    let _e444 = screenPosition;
    let _e447 = screenPosition[2u];
    ndc_2 = (_e444.xy / vec2(_e447));
    let _e450 = ndc_2;
    uv_4 = ((_e450 * 0.5f) + vec2(0.5f));
    let _e455 = uv_4[1u];
    uv_4[1u] = (1f - _e455);
    let _e458 = uv_4;
    let _e459 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e458, 0f);
    d_15 = _e459.x;
    let _e461 = d_15;
    if (_e461 <= 0f) {
        return 1f;
    }
    let _e464 = unnamed_1.cameraInverse;
    let _e465 = ndc_2;
    let _e466 = d_15;
    hit_1 = (_e464 * vec4<f32>(_e465.x, _e465.y, _e466, 1f));
    let _e472 = hit_1[3u];
    let _e473 = hit_1;
    let _e476 = (_e473.xyz / vec3(_e472));
    hit_1[0u] = _e476.x;
    hit_1[1u] = _e476.y;
    hit_1[2u] = _e476.z;
    let _e483 = hit_1;
    let _e485 = world_1;
    behind = (_e483.xyz - _e485);
    let _e487 = behind;
    let _e488 = world_1;
    let _e490 = unnamed.camera;
    if (dot(_e487, (_e488 - _e490.xyz)) > 0f) {
        let _e495 = behind;
        local_28 = length(_e495);
    } else {
        local_28 = 0f;
    }
    let _e497 = local_28;
    gap_2 = _e497;
    let _e498 = reach_1;
    let _e499 = gap_2;
    return smoothstep(0f, _e498, _e499);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e433 = surfaceMode[3u];
    return i32(_e433);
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

    let _e443 = unnamed.fog[3u];
    if (_e443 <= 0f) {
        let _e445 = (*c_6);
        return _e445;
    }
    let _e446 = world_1;
    let _e448 = unnamed.camera;
    path = (_e446 - _e448.xyz);
    let _e451 = path;
    dist = length(_e451);
    let _e453 = path;
    let _e454 = dist;
    let _e459 = unnamed.sun;
    light_5 = max(0f, dot((_e453 / vec3(max(_e454, 0.001f))), _e459.xyz));
    let _e465 = unnamed.fog[3u];
    let _e467 = dist;
    let _e472 = world_1[1u];
    air = (1f - exp(((-(_e465) * max(0f, (_e467 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e472 * 0.05f)), 0f, 1f))))));
    let _e481 = light_5;
    param_90 = _e481;
    let _e482 = hazeColor_u0028_f1_u003b((&param_90));
    let _e483 = light_5;
    param_91 = _e483;
    let _e484 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e482 + _e484);
    let _e486 = (*c_6);
    let _e487 = airColor;
    param_92 = _e487;
    let _e488 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e489 = air;
    return mix(_e486, _e488, vec3(_e489));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e438 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e438);
    let _e440 = side_2;
    let _e442 = (*at_4);
    (*at_4) = (_e442 & vec2((_e440 - 1i)));
    let _e445 = (*layer_1);
    let _e446 = side_2;
    let _e452 = (*at_4)[0u];
    let _e457 = (*at_4)[1u];
    let _e459 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e445 * (_e446 >> u32(2i)))) + (_e452 >> u32(2i))), _e457), 0i);
    let _e461 = (*at_4)[0u];
    let _e462 = (_e461 & 3i);
    return select(select(select(_e459[0i], _e459[1i], (1i == _e462)), _e459[2i], (2i == _e462)), _e459[3i], (3i == _e462));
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

    let _e453 = (*layer_2);
    if (_e453 == 0i) {
        let _e458 = unnamed_1.rainMap[2i][2u];
        local_29 = _e458;
    } else {
        let _e462 = unnamed_1.rainMap[2i][3u];
        local_29 = _e462;
    }
    let _e463 = local_29;
    if (_e463 < 0.5f) {
        return 0f;
    }
    let _e465 = (*layer_2);
    let _e468 = unnamed_1.rainMap[_e465];
    window = _e468;
    let _e469 = (*p_8);
    let _e471 = window;
    let _e474 = (*p_8)[1u];
    let _e480 = unnamed_1.rainMap[2i][0u];
    let _e483 = (*n_7);
    at_5 = ((((_e469.xz + (_e471.zw * _e474)) / vec2(_e480)) + (_e483.xz * 1.5f)) - vec2(0.5f));
    let _e490 = (*p_8)[1u];
    let _e494 = unnamed_1.rainMap[2i][0u];
    let _e497 = (*n_7)[1u];
    height = (_e490 + ((1.5f * _e494) * _e497));
    let _e500 = at_5;
    first = floor(_e500);
    let _e502 = first;
    let _e503 = window;
    inside_1 = (_e502 - _e503.xy);
    let _e506 = inside_1;
    let _e508 = any((_e506 < vec2<f32>(0f, 0f)));
    phi_3280_ = _e508;
    if !(_e508) {
        let _e510 = inside_1;
        let _e514 = unnamed_1.rainMap[2i][1u];
        phi_3280_ = any((_e510 >= vec2((_e514 - 1f))));
    }
    let _e520 = phi_3280_;
    if _e520 {
        return 0f;
    }
    let _e521 = first;
    texel_3 = vec2<i32>(_e521);
    let _e523 = at_5;
    let _e524 = first;
    f_4 = (_e523 - _e524);
    let _e526 = texel_3;
    param_93 = _e526;
    let _e527 = (*layer_2);
    param_94 = _e527;
    let _e528 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e529 = texel_3;
    param_95 = (_e529 + vec2<i32>(1i, 0i));
    let _e531 = (*layer_2);
    param_96 = _e531;
    let _e532 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e533 = texel_3;
    param_97 = (_e533 + vec2<i32>(0i, 1i));
    let _e535 = (*layer_2);
    param_98 = _e535;
    let _e536 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e537 = texel_3;
    param_99 = (_e537 + vec2<i32>(1i, 1i));
    let _e539 = (*layer_2);
    param_100 = _e539;
    let _e540 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e528, _e532, _e536, _e540);
    let _e542 = above;
    let _e543 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e542 > vec4(_e543)));
    let _e548 = covered[0u];
    let _e550 = covered[1u];
    let _e552 = f_4[0u];
    let _e555 = covered[2u];
    let _e557 = covered[3u];
    let _e559 = f_4[0u];
    let _e562 = f_4[1u];
    return mix(mix(_e548, _e550, _e552), mix(_e555, _e557, _e559), _e562);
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

    let _e446 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e446);
    let _e450 = unnamed_1.weatherData[2i];
    let _e455 = unnamed_1.weatherData[3i][3u];
    slant = (_e450.xy / vec2(max(_e455, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e459 = i_2;
        if (_e459 < 8i) {
            let _e461 = i_2;
            let _e462 = count_3;
            if (_e461 >= _e462) {
                break;
            }
            let _e464 = i_2;
            let _e469 = unnamed_1.weatherData[(4i + (2i * _e464))];
            lo_1 = _e469.xyz;
            let _e471 = i_2;
            let _e476 = unnamed_1.weatherData[(5i + (2i * _e471))];
            hi_1 = _e476.xyz;
            let _e479 = lo_1[1u];
            let _e481 = (*p_9)[1u];
            h_1 = (_e479 - _e481);
            let _e483 = h_1;
            if (_e483 < 0f) {
                continue;
            }
            let _e485 = (*p_9);
            let _e487 = slant;
            let _e488 = h_1;
            q_14 = (_e485.xz - (_e487 * _e488));
            let _e492 = q_14[0u];
            let _e494 = lo_1[0u];
            let _e497 = hi_1[0u];
            let _e499 = q_14[0u];
            let _e503 = q_14[1u];
            let _e505 = lo_1[2u];
            let _e508 = hi_1[2u];
            let _e510 = q_14[1u];
            inside_2 = min(min((_e492 - _e494), (_e497 - _e499)), min((_e503 - _e505), (_e508 - _e510)));
            let _e514 = h_1;
            edge_1 = (0.08f + (0.03f * _e514));
            let _e517 = cover_1;
            let _e518 = edge_1;
            let _e520 = edge_1;
            let _e521 = inside_2;
            cover_1 = max(_e517, smoothstep(-(_e518), _e520, _e521));
            continue;
        } else {
            break;
        }
        continuing {
            let _e524 = i_2;
            i_2 = (_e524 + 1i);
        }
    }
    let _e526 = cover_1;
    return _e526;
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

    let _e448 = unnamed_1.weatherData[1i][2u];
    flash = _e448;
    let _e449 = flash;
    if (NO_WEATHER || (_e449 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e452 = world_1;
    param_101 = _e452;
    let _e453 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e454 = surfaceNormal_1;
    param_102 = _e454;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e455 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e456 = world_1;
    param_104 = _e456;
    param_105 = _e455;
    param_106 = 0i;
    let _e457 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e453, _e457);
    let _e459 = cover_2;
    open = (1f - (0.75f * _e459));
    let _e462 = flash;
    let _e463 = open;
    let _e467 = unnamed_1.weatherData[3i];
    let _e470 = (*base_1);
    let _e472 = (*metallic);
    let _e475 = (*ao);
    let _e478 = (*n_8)[1u];
    return (((((_e467.xyz * (_e462 * _e463)) * _e470) * (1f - _e472)) * _e475) * (0.35f + (0.65f * max(_e478, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e434 = (*uv_5);
    let _e435 = (*pitch);
    let _e440 = (*pitch);
    return ((vec2(1f) + (_e434 * (_e435 - 2f))) / vec2(_e440));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4332_: bool;

    let _e434 = (*ray);
    a_3 = abs(_e434);
    let _e437 = a_3[0u];
    let _e439 = a_3[1u];
    let _e440 = (_e437 >= _e439);
    phi_4332_ = _e440;
    if _e440 {
        let _e442 = a_3[0u];
        let _e444 = a_3[2u];
        phi_4332_ = (_e442 >= _e444);
    }
    let _e447 = phi_4332_;
    if _e447 {
        let _e449 = (*ray)[0u];
        return select(1i, 0i, (_e449 >= 0f));
    }
    let _e453 = a_3[1u];
    let _e455 = a_3[2u];
    if (_e453 >= _e455) {
        let _e458 = (*ray)[1u];
        return select(3i, 2i, (_e458 >= 0f));
    }
    let _e462 = (*ray)[2u];
    return select(5i, 4i, (_e462 >= 0f));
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

    let _e442 = (*d_16);
    param_107 = _e442;
    let _e443 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e443;
    let _e444 = face;
    if (_e444 < 2i) {
        let _e446 = face;
        if (_e446 == 0i) {
            let _e449 = (*d_16)[2u];
            local_30 = -(_e449);
        } else {
            let _e452 = (*d_16)[2u];
            local_30 = _e452;
        }
        let _e453 = local_30;
        let _e455 = (*d_16)[1u];
        let _e459 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e453, -(_e455)) / vec2(abs(_e459)));
    } else {
        let _e463 = face;
        if (_e463 < 4i) {
            let _e466 = (*d_16)[0u];
            let _e467 = face;
            if (_e467 == 2i) {
                let _e470 = (*d_16)[2u];
                local_31 = _e470;
            } else {
                let _e472 = (*d_16)[2u];
                local_31 = -(_e472);
            }
            let _e474 = local_31;
            let _e477 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e466, _e474) / vec2(abs(_e477)));
        } else {
            let _e481 = face;
            if (_e481 == 4i) {
                let _e484 = (*d_16)[0u];
                local_32 = _e484;
            } else {
                let _e486 = (*d_16)[0u];
                local_32 = -(_e486);
            }
            let _e488 = local_32;
            let _e490 = (*d_16)[1u];
            let _e494 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e488, -(_e490)) / vec2(abs(_e494)));
        }
    }
    let _e498 = face;
    let _e501 = st_1;
    param_108 = ((_e501 * 0.5f) + vec2(0.5f));
    let _e505 = (*pitch_1);
    param_109 = _e505;
    let _e506 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e498), 0f) + _e506);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, d_17: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_3: f32;
    var firstRow: f32;
    var i_3: i32;
    var at_6: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e442 = (*area_1)[2u];
    side_3 = _e442;
    firstRow = 0f;
    i_3 = 0i;
    loop {
        let _e443 = i_3;
        let _e444 = (*level);
        if (_e443 < _e444) {
            let _e446 = side_3;
            let _e448 = firstRow;
            firstRow = (_e448 + (_e446 + 2f));
            let _e450 = side_3;
            side_3 = max((0.5f * _e450), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e453 = i_3;
            i_3 = (_e453 + 1i);
        }
    }
    let _e455 = side_3;
    let _e457 = (*d_17);
    param_110 = _e457;
    param_111 = (_e455 + 2f);
    let _e458 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    let _e459 = side_3;
    at_6 = (_e458 * (_e459 + 2f));
    let _e462 = (*area_1);
    let _e465 = at_6[0u];
    let _e467 = at_6[1u];
    let _e468 = firstRow;
    let _e472 = textureDimensions(environmentMapTexture, 0i);
    let _e476 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e462.xy + vec2<f32>(_e465, (_e467 + _e468))) / vec2<f32>(vec2<i32>(_e472))), 0f);
    return _e476;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_2: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_4: f32;
    var firstRow_1: f32;
    var at_7: vec2<f32>;

    let _e439 = (*area_2)[2u];
    let _e440 = (*level_1);
    side_4 = (_e439 * exp2(-(f32(_e440))));
    let _e446 = (*area_2)[2u];
    let _e447 = side_4;
    let _e449 = (*level_1);
    firstRow_1 = (2f * ((_e446 - _e447) + f32(_e449)));
    let _e453 = (*spot);
    let _e460 = side_4;
    at_7 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e453) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e460) + vec2(1f));
    let _e464 = (*area_2);
    let _e467 = at_7[0u];
    let _e469 = at_7[1u];
    let _e470 = firstRow_1;
    let _e474 = textureDimensions(environmentMapTexture, 0i);
    let _e478 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e464.xy + vec2<f32>(_e467, (_e469 + _e470))) / vec2<f32>(vec2<i32>(_e474))), 0f);
    return _e478;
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
    var phi_7886_: bool;
    var phi_8434_: bool;
    var phi_8538_: bool;
    var phi_8569_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e531 = liveSum;
        return _e531;
    }
    let _e535 = unnamed_1.liveProbes[0i][0u];
    count_4 = i32(_e535);
    i_4 = 0i;
    loop {
        let _e537 = i_4;
        if (_e537 < 4i) {
            let _e539 = i_4;
            let _e540 = count_4;
            let _e541 = (_e539 >= _e540);
            phi_7886_ = _e541;
            if !(_e541) {
                let _e544 = liveSum[3u];
                phi_7886_ = (_e544 >= 1f);
            }
            let _e547 = phi_7886_;
            if _e547 {
                break;
            }
            let _e548 = i_4;
            let _e553 = unnamed_1.liveProbes[(1i + (3i * _e548))];
            shape = _e553;
            let _e554 = i_4;
            let _e559 = unnamed_1.liveProbes[(2i + (3i * _e554))];
            size_2 = _e559;
            let _e560 = i_4;
            let _e565 = unnamed_1.liveProbes[(3i + (3i * _e560))];
            area_3 = _e565;
            let _e566 = size_2;
            let _e568 = world_1;
            let _e569 = shape;
            inside_3 = (_e566.xyz - abs((_e568 - _e569.xyz)));
            let _e575 = inside_3[0u];
            let _e577 = inside_3[2u];
            margin = min(_e575, _e577);
            let _e580 = area_3[3u];
            if (_e580 < 0.5f) {
                let _e582 = margin;
                let _e584 = inside_3[1u];
                margin = min(_e582, _e584);
            }
            let _e586 = margin;
            let _e588 = inside_3[1u];
            if (min(_e586, _e588) <= 0f) {
                continue;
            }
            let _e592 = shape[3u];
            if (_e592 > 0f) {
                let _e594 = margin;
                let _e596 = shape[3u];
                local_33 = min((_e594 / _e596), 1f);
            } else {
                local_33 = 1f;
            }
            let _e599 = local_33;
            let _e601 = liveSum[3u];
            w = min(_e599, (1f - _e601));
            let _e605 = area_3[3u];
            if (_e605 > 0.5f) {
                let _e608 = (*n_9)[1u];
                let _e610 = w;
                w = (_e610 * smoothstep(0.9f, 0.97f, _e608));
                let _e612 = w;
                if (_e612 <= 0f) {
                    continue;
                }
                let _e616 = unnamed_1.liveProbes[15i];
                let _e617 = world_1;
                eyeDepth = dot(_e616, vec4<f32>(_e617.x, _e617.y, _e617.z, 1f));
                let _e624 = unnamed.camera;
                let _e626 = world_1;
                eyeDistance = distance(_e624.xyz, _e626);
                rayRun = 0f;
                let _e630 = unnamed_1.liveProbes[13i];
                let _e631 = world_1;
                let _e639 = unnamed_1.liveProbes[14i];
                let _e640 = world_1;
                let _e647 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e630, vec4<f32>(_e631.x, _e631.y, _e631.z, 1f)), dot(_e639, vec4<f32>(_e640.x, _e640.y, _e640.z, 1f))) / vec2(_e647));
                k_2 = 0i;
                loop {
                    let _e650 = k_2;
                    if (_e650 < 2i) {
                        let _e652 = eyeDistance;
                        let _e653 = area_3;
                        param_112 = _e653;
                        let _e654 = spot_1;
                        param_113 = _e654;
                        param_114 = 0i;
                        let _e655 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
                        let _e657 = eyeDepth;
                        rayRun = clamp((_e652 * ((1f / max((_e655.w * _e657), 0.0001f)) - 1f)), 0f, 500f);
                        let _e664 = world_1;
                        let _e665 = rayRun;
                        let _e666 = (*r);
                        let _e668 = (_e664 + (_e666 * _e665));
                        seenAt = vec4<f32>(_e668.x, _e668.y, _e668.z, 1f);
                        let _e674 = world_1[1u];
                        let _e677 = seenAt[1u];
                        seenAt[1u] = ((2f * _e674) - _e677);
                        let _e682 = unnamed_1.liveProbes[13i];
                        let _e683 = seenAt;
                        let _e687 = unnamed_1.liveProbes[14i];
                        let _e688 = seenAt;
                        let _e693 = unnamed_1.liveProbes[15i];
                        let _e694 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e682, _e683), dot(_e687, _e688)) / vec2(max(dot(_e693, _e694), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e699 = k_2;
                        k_2 = (_e699 + 1i);
                    }
                }
                let _e702 = area_3[2u];
                let _e704 = (*roughness_1);
                let _e705 = (*roughness_1);
                let _e710 = rayRun;
                let _e712 = eyeDistance;
                let _e713 = rayRun;
                let _e718 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e702) * max(((_e704 * _e705) - 0.002025f), 0f)) * _e710) / (_e712 + _e713)) * length(_e718.xyz)) / 1.8f);
                let _e723 = spread;
                if (_e723 < 1f) {
                    let _e725 = spread;
                    let _e726 = spread;
                    local_34 = (_e725 * _e726);
                } else {
                    let _e728 = spread;
                    let _e732 = area_3[2u];
                    local_34 = min((1f + log2(_e728)), (log2(_e732) - 3f));
                }
                let _e736 = local_34;
                level_2 = _e736;
                let _e737 = level_2;
                if (_e737 > 1f) {
                    let _e739 = level_2;
                    let _e741 = level_2;
                    level_2 = (floor(_e739) + ((exp2((2f * fract(_e741))) - 1f) / 3f));
                }
                let _e748 = level_2;
                let _e751 = area_3;
                param_115 = _e751;
                let _e752 = spot_1;
                param_116 = _e752;
                param_117 = i32(floor(_e748));
                let _e753 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_115), (&param_116), (&param_117));
                let _e755 = level_2;
                let _e758 = area_3;
                param_118 = _e758;
                let _e759 = spot_1;
                param_119 = _e759;
                param_120 = i32(ceil(_e755));
                let _e760 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_118), (&param_119), (&param_120));
                let _e762 = level_2;
                light_6 = mix(_e753.xyz, _e760.xyz, vec3(fract(_e762)));
                let _e766 = light_6;
                let _e768 = size_2[3u];
                let _e769 = (_e766 * _e768);
                let _e774 = w;
                let _e776 = liveSum;
                liveSum = (_e776 + (vec4<f32>(_e769.x, _e769.y, _e769.z, 1f) * _e774));
                let _e778 = w;
                let _e779 = mirrorShare;
                mirrorShare = (_e779 + _e778);
                continue;
            }
            let _e781 = world_1;
            let _e782 = shape;
            from_ = (_e781 - _e782.xyz);
            let _e785 = from_;
            let _e786 = (*n_9);
            let _e787 = from_;
            start_1 = (_e785 + (_e786 * (0.02f + (0.01f * length(_e787)))));
            let _e793 = start_1;
            away_1 = length(_e793);
            let _e795 = start_1;
            let _e796 = away_1;
            side_5 = (_e795 / vec3(_e796));
            let _e799 = (*r);
            let _e800 = (*r);
            let _e801 = side_5;
            let _e803 = side_5;
            across_1 = (_e799 - (_e803 * dot(_e800, _e801)));
            let _e806 = across_1;
            rayBend = length(_e806);
            let _e808 = rayBend;
            let _e809 = (*r);
            let _e810 = side_5;
            rayArc = atan2(_e808, dot(_e809, _e810));
            let _e813 = rayBend;
            let _e815 = across_1;
            across_1 = (_e815 / vec3(max(_e813, 0.0001f)));
            let _e818 = away_1;
            let _e819 = area_3;
            param_121 = _e819;
            let _e820 = side_5;
            param_122 = _e820;
            param_123 = 0i;
            let _e821 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_121), (&param_122), (&param_123));
            open_1 = ((_e818 * _e821.w) < 1.04f);
            let _e825 = open_1;
            rayHidden = !(_e825);
            last_1 = 0f;
            hit_2 = -1f;
            let _e828 = area_3[2u];
            texel_4 = (3f / _e828);
            edge_2 = 0f;
            gap_3 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e830 = (*r);
            at_8 = _e830;
            angle = 0f;
            stride = 0.0125f;
            k_3 = 0i;
            loop {
                let _e831 = k_3;
                if (_e831 < 56i) {
                    let _e833 = last_1;
                    let _e834 = rayArc;
                    if (_e833 >= _e834) {
                        break;
                    }
                    let _e836 = last_1;
                    let _e837 = stride;
                    let _e838 = rayArc;
                    let _e839 = last_1;
                    let _e841 = k_3;
                    let _e847 = rayArc;
                    angle = min((_e836 + max(_e837, ((_e838 - _e839) / f32((56i - _e841))))), _e847);
                    let _e849 = angle;
                    let _e851 = side_5;
                    let _e853 = angle;
                    let _e855 = across_1;
                    d_18 = ((_e851 * cos(_e849)) + (_e855 * sin(_e853)));
                    let _e858 = away_1;
                    let _e859 = rayBend;
                    let _e861 = rayArc;
                    let _e862 = angle;
                    rayFar = ((_e858 * _e859) / max(sin((_e861 - _e862)), 0.00001f));
                    let _e867 = rayFar;
                    let _e868 = area_3;
                    param_124 = _e868;
                    let _e869 = d_18;
                    param_125 = _e869;
                    param_126 = 0i;
                    let _e870 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_124), (&param_125), (&param_126));
                    reach_2 = (_e867 * _e870.w);
                    let _e873 = reach_2;
                    if (_e873 > 1.02f) {
                        local_35 = 0.036f;
                    } else {
                        let _e875 = reach_2;
                        local_35 = clamp((0.36f * (1f - _e875)), 0.0125f, 0.0714f);
                    }
                    let _e879 = local_35;
                    stride = _e879;
                    let _e880 = reach_2;
                    if (_e880 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e882 = d_18;
                        at_8 = _e882;
                    } else {
                        let _e883 = open_1;
                        if _e883 {
                            let _e884 = last_1;
                            lo_2 = _e884;
                            let _e885 = angle;
                            hi_2 = _e885;
                            b_2 = 0i;
                            loop {
                                let _e886 = b_2;
                                if (_e886 < 5i) {
                                    let _e888 = lo_2;
                                    let _e889 = hi_2;
                                    mid = (0.5f * (_e888 + _e889));
                                    let _e892 = mid;
                                    let _e894 = side_5;
                                    let _e896 = mid;
                                    let _e898 = across_1;
                                    d_18 = ((_e894 * cos(_e892)) + (_e898 * sin(_e896)));
                                    let _e901 = away_1;
                                    let _e902 = rayBend;
                                    let _e904 = area_3;
                                    param_127 = _e904;
                                    let _e905 = d_18;
                                    param_128 = _e905;
                                    param_129 = 0i;
                                    let _e906 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_127), (&param_128), (&param_129));
                                    let _e909 = rayArc;
                                    let _e910 = mid;
                                    if (((_e901 * _e902) * _e906.w) > sin((_e909 - _e910))) {
                                        let _e914 = mid;
                                        hi_2 = _e914;
                                    } else {
                                        let _e915 = mid;
                                        lo_2 = _e915;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e916 = b_2;
                                    b_2 = (_e916 + 1i);
                                }
                            }
                            let _e918 = hi_2;
                            let _e919 = texel_4;
                            let _e922 = side_5;
                            let _e924 = hi_2;
                            let _e925 = texel_4;
                            let _e928 = across_1;
                            let _e931 = area_3;
                            param_130 = _e931;
                            param_131 = ((_e922 * cos((_e918 + _e919))) + (_e928 * sin((_e924 + _e925))));
                            param_132 = 0i;
                            let _e932 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_130), (&param_131), (&param_132));
                            beyond_1 = _e932.w;
                            let _e934 = away_1;
                            let _e935 = hi_2;
                            let _e938 = rayArc;
                            let _e939 = hi_2;
                            rayRun_1 = ((_e934 * sin(_e935)) / max(sin((_e938 - _e939)), 0.00001f));
                            let _e944 = hi_2;
                            let _e945 = texel_4;
                            let _e948 = side_5;
                            let _e950 = hi_2;
                            let _e951 = texel_4;
                            let _e954 = across_1;
                            at_8 = ((_e948 * cos((_e944 - _e945))) + (_e954 * sin((_e950 - _e951))));
                            let _e957 = area_3;
                            param_133 = _e957;
                            let _e958 = at_8;
                            param_134 = _e958;
                            param_135 = 0i;
                            let _e959 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
                            before_1 = _e959.w;
                            let _e961 = before_1;
                            let _e962 = beyond_1;
                            jump = (_e961 <= (0.85f * _e962));
                            let _e965 = jump;
                            let _e966 = !(_e965);
                            phi_8434_ = _e966;
                            if _e966 {
                                let _e967 = before_1;
                                let _e968 = beyond_1;
                                phi_8434_ = (_e967 < (0.97f * _e968));
                            }
                            let _e972 = phi_8434_;
                            if _e972 {
                                let _e973 = hi_2;
                                let _e974 = texel_4;
                                let _e978 = side_5;
                                let _e980 = hi_2;
                                let _e981 = texel_4;
                                let _e985 = across_1;
                                let _e988 = area_3;
                                param_136 = _e988;
                                param_137 = ((_e978 * cos((_e973 + (2f * _e974)))) + (_e985 * sin((_e980 + (2f * _e981)))));
                                param_138 = 0i;
                                let _e989 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_136), (&param_137), (&param_138));
                                further = _e989.w;
                                let _e991 = hi_2;
                                let _e992 = texel_4;
                                let _e996 = side_5;
                                let _e998 = hi_2;
                                let _e999 = texel_4;
                                let _e1003 = across_1;
                                let _e1006 = area_3;
                                param_139 = _e1006;
                                param_140 = ((_e996 * cos((_e991 - (2f * _e992)))) + (_e1003 * sin((_e998 - (2f * _e999)))));
                                param_141 = 0i;
                                let _e1007 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_139), (&param_140), (&param_141));
                                earlier = _e1007.w;
                                let _e1009 = beyond_1;
                                let _e1010 = before_1;
                                let _e1012 = further;
                                let _e1013 = beyond_1;
                                let _e1016 = before_1;
                                let _e1017 = earlier;
                                jump = ((_e1009 - _e1010) > (3f * max(abs((_e1012 - _e1013)), abs((_e1016 - _e1017)))));
                            }
                            let _e1023 = jump;
                            if !(_e1023) {
                                let _e1025 = hi_2;
                                let _e1027 = side_5;
                                let _e1029 = hi_2;
                                let _e1031 = across_1;
                                at_8 = ((_e1027 * cos(_e1025)) + (_e1031 * sin(_e1029)));
                                let _e1034 = rayRun_1;
                                hit_2 = _e1034;
                                break;
                            }
                            open_1 = false;
                            let _e1035 = hi_2;
                            edge_2 = _e1035;
                            let _e1036 = beyond_1;
                            edgeFar = (1f / max(_e1036, 0.0001f));
                            let _e1039 = away_1;
                            let _e1040 = rayBend;
                            let _e1042 = rayArc;
                            let _e1043 = hi_2;
                            let _e1048 = edgeFar;
                            gap_3 = (((_e1039 * _e1040) / max(sin((_e1042 - _e1043)), 0.00001f)) - _e1048);
                        }
                    }
                    let _e1050 = open_1;
                    let _e1051 = !(_e1050);
                    phi_8538_ = _e1051;
                    if _e1051 {
                        let _e1052 = gap_3;
                        let _e1053 = angle;
                        let _e1054 = edge_2;
                        let _e1057 = edgeFar;
                        phi_8538_ = (_e1052 < min(((0.7f * (_e1053 - _e1054)) * _e1057), 1f));
                    }
                    let _e1062 = phi_8538_;
                    if _e1062 {
                        let _e1063 = edge_2;
                        let _e1064 = texel_4;
                        let _e1067 = side_5;
                        let _e1069 = edge_2;
                        let _e1070 = texel_4;
                        let _e1073 = across_1;
                        at_8 = ((_e1067 * cos((_e1063 + _e1064))) + (_e1073 * sin((_e1069 + _e1070))));
                        let _e1076 = rayRun_1;
                        hit_2 = _e1076;
                        break;
                    }
                    let _e1077 = angle;
                    last_1 = _e1077;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1078 = k_3;
                    k_3 = (_e1078 + 1i);
                }
            }
            let _e1080 = rayHidden;
            phi_8569_ = _e1080;
            if !(_e1080) {
                let _e1082 = open_1;
                let _e1084 = hit_2;
                phi_8569_ = (!(_e1082) && (_e1084 < 0f));
            }
            let _e1088 = phi_8569_;
            if _e1088 {
                let _e1089 = (*roughness_1);
                local_36 = max(_e1089, 0.5f);
            } else {
                let _e1091 = (*roughness_1);
                local_36 = _e1091;
            }
            let _e1092 = local_36;
            coneWidth = _e1092;
            let _e1093 = hit_2;
            if (_e1093 >= 0f) {
                let _e1095 = (*roughness_1);
                let _e1096 = hit_2;
                let _e1097 = area_3;
                param_142 = _e1097;
                let _e1098 = at_8;
                param_143 = _e1098;
                param_144 = 0i;
                let _e1099 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_142), (&param_143), (&param_144));
                coneWidth = min((_e1095 * sqrt(min((_e1096 * _e1099.w), 4f))), 1f);
            }
            let _e1106 = coneWidth;
            level_3 = (5f * _e1106);
            let _e1108 = level_3;
            let _e1111 = area_3;
            param_145 = _e1111;
            let _e1112 = at_8;
            param_146 = _e1112;
            param_147 = i32(floor(_e1108));
            let _e1113 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_145), (&param_146), (&param_147));
            let _e1115 = level_3;
            let _e1118 = area_3;
            param_148 = _e1118;
            let _e1119 = at_8;
            param_149 = _e1119;
            param_150 = i32(ceil(_e1115));
            let _e1120 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_148), (&param_149), (&param_150));
            let _e1122 = level_3;
            light_7 = mix(_e1113.xyz, _e1120.xyz, vec3(fract(_e1122)));
            let _e1126 = light_7;
            let _e1128 = size_2[3u];
            let _e1129 = (_e1126 * _e1128);
            let _e1134 = w;
            let _e1136 = liveSum;
            liveSum = (_e1136 + (vec4<f32>(_e1129.x, _e1129.y, _e1129.z, 1f) * _e1134));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1138 = i_4;
            i_4 = (_e1138 + 1i);
        }
    }
    let _e1140 = liveSum;
    return _e1140;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_151: vec3<f32>;
    var param_152: f32;

    let _e441 = unnamed_1.localLights[0i][2u];
    c_7 = _e441;
    let _e445 = unnamed_1.localLights[0i][3u];
    s = _e445;
    let _e446 = c_7;
    let _e448 = (*direction)[0u];
    let _e450 = s;
    let _e452 = (*direction)[2u];
    let _e456 = (*direction)[1u];
    let _e457 = s;
    let _e459 = (*direction)[0u];
    let _e461 = c_7;
    let _e463 = (*direction)[2u];
    param_151 = vec3<f32>(((_e446 * _e448) - (_e450 * _e452)), _e456, ((_e457 * _e459) + (_e461 * _e463)));
    let _e467 = (*pitch_2);
    param_152 = _e467;
    let _e468 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_151), (&param_152));
    return _e468;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e435 = (*face_1);
    let _e436 = (*layer_3);
    let _e441 = (*grid);
    let _e443 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e435 + vec2<f32>(0f, (6f + (8f * _e436)))) / _e441), 0f);
    return _e443.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;

    let _e439 = (*roughness_2);
    row = (_e439 * 5f);
    let _e441 = (*face_2);
    let _e442 = row;
    let _e444 = (*layer_4);
    lo_3 = (_e441 + vec2<f32>(0f, (floor(_e442) + (8f * _e444))));
    let _e449 = (*face_2);
    let _e450 = row;
    let _e452 = (*layer_4);
    hi_3 = (_e449 + vec2<f32>(0f, (ceil(_e450) + (8f * _e452))));
    let _e457 = lo_3;
    let _e458 = (*grid_1);
    let _e460 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e457 / _e458), 0f);
    let _e462 = hi_3;
    let _e463 = (*grid_1);
    let _e465 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e462 / _e463), 0f);
    let _e467 = row;
    return mix(_e460.xyz, _e465.xyz, vec3(fract(_e467)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_37: vec3<f32>;

    let _e442 = (*i_5);
    let _e447 = unnamed_1.reflectionData[(4i + (2i * _e442))];
    center_1 = _e447.xyz;
    let _e449 = (*i_5);
    let _e454 = unnamed_1.reflectionData[(5i + (2i * _e449))];
    extents = _e454.xyz;
    let _e456 = center_1;
    let _e457 = extents;
    let _e459 = (*p_10);
    low = ((_e456 - _e457) - _e459);
    let _e461 = center_1;
    let _e462 = extents;
    let _e464 = (*p_10);
    high = ((_e461 + _e462) - _e464);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e466 = axis;
        if (_e466 < 3i) {
            let _e468 = axis;
            let _e470 = (*r_1)[_e468];
            if (abs(_e470) >= 0.000001f) {
                let _e473 = t_1;
                let _e474 = axis;
                let _e476 = low[_e474];
                let _e477 = axis;
                let _e479 = (*r_1)[_e477];
                let _e481 = axis;
                let _e483 = high[_e481];
                let _e484 = axis;
                let _e486 = (*r_1)[_e484];
                t_1 = min(_e473, max((_e476 / _e479), (_e483 / _e486)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e490 = axis;
            axis = (_e490 + 1i);
        }
    }
    let _e492 = t_1;
    if (_e492 < 100000000000000000000000000000f) {
        let _e494 = (*p_10);
        let _e495 = (*r_1);
        let _e496 = t_1;
        let _e500 = center_1;
        local_37 = ((_e494 + (_e495 * max(_e496, 0f))) - _e500);
    } else {
        let _e502 = (*r_1);
        local_37 = _e502;
    }
    let _e503 = local_37;
    return _e503;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_6: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_3: vec4<f32>;
    var inside_4: vec3<f32>;
    var margin_1: f32;
    var local_38: f32;

    let _e439 = (*i_6);
    let _e444 = unnamed_1.reflectionData[(4i + (2i * _e439))];
    shape_1 = _e444;
    let _e445 = (*i_6);
    let _e450 = unnamed_1.reflectionData[(5i + (2i * _e445))];
    size_3 = _e450;
    let _e451 = size_3;
    let _e453 = (*p_11);
    let _e454 = shape_1;
    inside_4 = (_e451.xyz - abs((_e453 - _e454.xyz)));
    let _e460 = inside_4[0u];
    let _e462 = inside_4[1u];
    let _e464 = inside_4[2u];
    margin_1 = min(_e460, min(_e462, _e464));
    let _e467 = margin_1;
    if (_e467 <= 0f) {
        return 0f;
    }
    let _e470 = shape_1[3u];
    if (_e470 > 0f) {
        let _e472 = margin_1;
        let _e474 = shape_1[3u];
        local_38 = min((_e472 / _e474), 1f);
    } else {
        local_38 = 1f;
    }
    let _e477 = local_38;
    return _e477;
}

fn octahedral_u0028_vf3_u003b(d_19: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e435 = (*d_19);
    a_4 = abs(_e435);
    let _e437 = (*d_19);
    let _e440 = a_4[0u];
    let _e442 = a_4[1u];
    let _e445 = a_4[2u];
    p_12 = (_e437.xy / vec2(((_e440 + _e442) + _e445)));
    let _e450 = (*d_19)[2u];
    if (_e450 < 0f) {
        let _e452 = p_12;
        let _e458 = p_12[0u];
        let _e462 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e452.yx)) * vec2<f32>(select(-1f, 1f, (_e458 >= 0f)), select(-1f, 1f, (_e462 >= 0f))));
    }
    let _e467 = p_12;
    return ((_e467 * 0.5f) + vec2(0.5f));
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

    let _e481 = unnamed_1.bakedLight[3i];
    count_5 = vec3<i32>(_e481.xyz);
    let _e485 = count_5[0u];
    if (_e485 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e489 = unnamed_1.bakedLight[2i];
    spacing = _e489.xyz;
    let _e491 = count_5;
    last_2 = vec3<f32>((_e491 - vec3(1i)));
    let _e495 = world_1;
    let _e498 = unnamed_1.bakedLight[1i];
    let _e501 = spacing;
    cell_1 = ((_e495 - _e498.xyz) / _e501);
    let _e503 = cell_1;
    let _e505 = cell_1;
    let _e506 = last_2;
    beyond_2 = max(max(-(_e503), (_e505 - _e506)), vec3<f32>(0f, 0f, 0f));
    let _e511 = beyond_2[0u];
    let _e513 = beyond_2[1u];
    let _e515 = beyond_2[2u];
    inside_5 = min((2f - (2f * max(_e511, max(_e513, _e515)))), 1f);
    let _e521 = inside_5;
    if (_e521 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e524 = spacing[0u];
    let _e526 = spacing[1u];
    let _e528 = spacing[2u];
    nearest = min(_e524, min(_e526, _e528));
    let _e531 = world_1;
    let _e532 = (*n_10);
    let _e534 = (*v_4);
    let _e538 = nearest;
    from_1 = (_e531 + ((((_e532 * 0.6f) + (_e534 * 0.4f)) * 0.25f) * _e538));
    let _e541 = cell_1;
    let _e543 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e541), vec3<f32>(0f, 0f, 0f), _e543));
    let _e546 = cell_1;
    let _e547 = low_1;
    part_1 = clamp((_e546 - vec3<f32>(_e547)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e554 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e554) / 8i);
    let _e557 = columns_1;
    rowShift = firstLeadingBit(_e557);
    let _e559 = (*n_10);
    across_2 = vec4<f32>(1f, _e559.x, _e559.y, _e559.z);
    light_8 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_7 = 0i;
    loop {
        let _e564 = i_7;
        if (_e564 < 8i) {
            let _e566 = i_7;
            let _e568 = i_7;
            let _e572 = i_7;
            corner_1 = vec3<i32>((_e566 & 1i), ((_e568 >> u32(1i)) & 1i), (_e572 >> u32(2i)));
            let _e576 = part_1;
            let _e579 = part_1;
            let _e580 = corner_1;
            share_1 = mix((vec3(1f) - _e576), _e579, vec3<f32>(_e580));
            let _e584 = share_1[0u];
            let _e586 = share_1[1u];
            let _e589 = share_1[2u];
            weight_1 = ((_e584 * _e586) * _e589);
            let _e591 = weight_1;
            if (_e591 < 0.0001f) {
                continue;
            }
            let _e593 = low_1;
            let _e594 = corner_1;
            let _e596 = count_5;
            at_9 = min((_e593 + _e594), (_e596 - vec3(1i)));
            let _e601 = at_9[2u];
            let _e603 = count_5[1u];
            let _e606 = at_9[1u];
            let _e609 = count_5[0u];
            let _e612 = at_9[0u];
            index_1 = ((((_e601 * _e603) + _e606) * _e609) + _e612);
            let _e614 = index_1;
            let _e615 = columns_1;
            x_2 = ((_e614 & (_e615 - 1i)) * 8i);
            let _e622 = unnamed_1.bakedLight[1i][3u];
            let _e624 = index_1;
            let _e625 = rowShift;
            y_2 = (i32(_e622) + ((_e624 >> u32(_e625)) * 9i));
            let _e632 = unnamed_1.bakedLight[1i];
            let _e634 = at_9;
            let _e636 = spacing;
            probe = (_e632.xyz + (vec3<f32>(_e634) * _e636));
            let _e639 = probe;
            let _e640 = world_1;
            param_153 = (_e639 - _e640);
            let _e642 = (*n_10);
            param_154 = _e642;
            let _e643 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
            let _e644 = (*n_10);
            facing = ((0.5f * dot(_e643, _e644)) + 0.5f);
            let _e648 = facing;
            let _e649 = facing;
            let _e652 = weight_1;
            weight_1 = (_e652 * ((_e648 * _e649) + 0.05f));
            let _e654 = from_1;
            let _e655 = probe;
            away_2 = (_e654 - _e655);
            let _e657 = away_2;
            range_2 = length(_e657);
            let _e659 = x_2;
            let _e661 = y_2;
            let _e667 = away_2;
            param_155 = _e667;
            let _e668 = (*n_10);
            param_156 = _e668;
            let _e669 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
            param_157 = _e669;
            let _e670 = octahedral_u0028_vf3_u003b((&param_157));
            tile = ((vec2<f32>(f32(_e659), f32((_e661 + 1i))) + vec2(1f)) + (_e670 * 6f));
            let _e675 = unnamed_1.bakedLight[0i];
            let _e677 = tile;
            let _e679 = textureDimensions(environmentMapTexture, 0i);
            let _e683 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e675.xy + _e677) / vec2<f32>(vec2<i32>(_e679))), 0f);
            moments = _e683.xy;
            let _e685 = range_2;
            let _e687 = moments[0u];
            if (_e685 > _e687) {
                let _e690 = moments[1u];
                let _e692 = moments[0u];
                let _e694 = moments[0u];
                variance = abs((_e690 - (_e692 * _e694)));
                let _e698 = range_2;
                let _e700 = moments[0u];
                past = (_e698 - _e700);
                let _e702 = variance;
                let _e703 = variance;
                let _e704 = past;
                let _e705 = past;
                seen = (_e702 / max((_e703 + (_e704 * _e705)), 0.00000001f));
                let _e710 = seen;
                let _e711 = seen;
                let _e713 = seen;
                let _e716 = weight_1;
                weight_1 = (_e716 * max(((_e710 * _e711) * _e713), 0.0001f));
            }
            let _e719 = moments[0u];
            if (_e719 == 0f) {
                let _e721 = x_2;
                param_158 = (_e721 + 3i);
                let _e723 = y_2;
                param_159 = _e723;
                let _e724 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_158), (&param_159));
                if (_e724.x < 0.5f) {
                    let _e727 = weight_1;
                    weight_1 = (_e727 * 0.001f);
                }
            }
            let _e729 = weight_1;
            let _e730 = x_2;
            param_160 = _e730;
            let _e731 = y_2;
            param_161 = _e731;
            let _e732 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_160), (&param_161));
            let _e733 = across_2;
            let _e735 = x_2;
            param_162 = (_e735 + 1i);
            let _e737 = y_2;
            param_163 = _e737;
            let _e738 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_162), (&param_163));
            let _e739 = across_2;
            let _e741 = x_2;
            param_164 = (_e741 + 2i);
            let _e743 = y_2;
            param_165 = _e743;
            let _e744 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_164), (&param_165));
            let _e745 = across_2;
            let _e750 = light_8;
            light_8 = (_e750 + (max(vec3<f32>(dot(_e732, _e733), dot(_e738, _e739), dot(_e744, _e745)), vec3<f32>(0f, 0f, 0f)) * _e729));
            let _e752 = weight_1;
            let _e753 = total;
            total = (_e753 + _e752);
            continue;
        } else {
            break;
        }
        continuing {
            let _e755 = i_7;
            i_7 = (_e755 + 1i);
        }
    }
    let _e757 = light_8;
    let _e758 = total;
    let _e761 = (_e757 / vec3(max(_e758, 0.000000000001f)));
    let _e762 = inside_5;
    return vec4<f32>(_e761.x, _e761.y, _e761.z, _e762);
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

    let _e446 = lightmapCoord_1[2u];
    chart = i32((_e446 + 0.5f));
    let _e452 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e452);
    let _e454 = chart;
    let _e455 = width;
    let _e466 = unnamed_1.bakedLight[2i][3u];
    let _e468 = chart;
    let _e469 = width;
    param_166 = (_e454 - (i32(floor((f32(_e454) / f32(_e455)))) * _e455));
    param_167 = (i32(_e466) + (_e468 / _e469));
    let _e472 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_166), (&param_167));
    place = _e472;
    let _e475 = unnamed_1.bakedLight[0i];
    let _e477 = place;
    let _e482 = lightmapCoord_1;
    let _e485 = place;
    at_10 = (((_e475.xy + _e477.xy) + vec2(0.5f)) + (clamp(_e482.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e485.zw - vec2(1f))));
    let _e491 = textureDimensions(environmentMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e491));
    let _e494 = at_10;
    let _e495 = size_4;
    let _e497 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e494 / _e495), 0f);
    light_9 = _e497.xyz;
    let _e499 = at_10;
    let _e503 = unnamed_1.bakedLight[0i][3u];
    let _e506 = size_4;
    let _e508 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e499 + vec2<f32>(0f, _e503)) / _e506), 0f);
    from_2 = _e508.xyz;
    let _e510 = from_2;
    let _e511 = surfaceNormal_1;
    param_168 = _e511;
    let _e512 = (*n_11);
    param_169 = _e512;
    let _e513 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    flatLight = (1f + max(dot(_e510, _e513), 0f));
    let _e517 = light_9;
    let _e518 = from_2;
    let _e519 = (*n_11);
    let _e522 = flatLight;
    return (_e517 * clamp(((1f + dot(_e518, _e519)) / _e522), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_39: vec4<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var phi_7717_: bool;

    phi_7717_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e442 = unnamed_1.bakedLight[0i][2u];
        phi_7717_ = (_e442 < 0.5f);
    }
    let _e445 = phi_7717_;
    if _e445 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e448 = unnamed_1.skyLight[1i];
    let _e449 = _e448.xyz;
    let _e455 = lightmapCoord_1[2u];
    if (_e455 > -0.5f) {
        let _e457 = (*n_12);
        param_170 = _e457;
        let _e458 = lightmapLight_u0028_vf3_u003b((&param_170));
        local_39 = vec4<f32>(_e458.x, _e458.y, _e458.z, 1f);
    } else {
        let _e463 = (*n_12);
        param_171 = _e463;
        let _e464 = (*v_5);
        param_172 = _e464;
        let _e465 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_171), (&param_172));
        local_39 = _e465;
    }
    let _e466 = local_39;
    return (vec4<f32>(_e449.x, _e449.y, _e449.z, 1f) * _e466);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7193_: bool;

    phi_7193_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e436 = unnamed_1.reflectionData[3i][0u];
        phi_7193_ = (_e436 < 0.5f);
    }
    let _e439 = phi_7193_;
    if _e439 {
        return 1f;
    }
    let _e440 = gl_FragCoord_1;
    let _e443 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e440.xy), 0i);
    return _e443.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e434 = (*ndc_3);
    uv_6 = ((_e434.xy * 0.5f) + vec2(0.5f));
    let _e440 = uv_6[1u];
    uv_6[1u] = (1f - _e440);
    let _e443 = uv_6;
    return _e443;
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
    var phi_6571_: bool;
    var phi_6578_: bool;
    var phi_6586_: bool;
    var phi_6593_: bool;
    var phi_6750_: bool;
    var phi_6771_: bool;

    let _e491 = unnamed_1.reflectionData[0i];
    settings = _e491;
    let _e494 = unnamed_1.reflectionData[1i];
    history = _e494;
    phi_6571_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e499 = unnamed_1.reflectionData[3i][1u];
        phi_6571_ = (_e499 < 0.5f);
    }
    let _e502 = phi_6571_;
    phi_6578_ = _e502;
    if !(_e502) {
        let _e505 = history[2u];
        phi_6578_ = (_e505 < 0.5f);
    }
    let _e508 = phi_6578_;
    phi_6586_ = _e508;
    if !(_e508) {
        let _e510 = (*roughness_3);
        let _e512 = history[0u];
        phi_6586_ = (_e510 >= _e512);
    }
    let _e515 = phi_6586_;
    phi_6593_ = _e515;
    if !(_e515) {
        let _e518 = settings[0u];
        phi_6593_ = (_e518 <= 0f);
    }
    let _e521 = phi_6593_;
    if _e521 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e522 = (*v_6);
    let _e524 = (*n_13);
    r_2 = reflect(-(_e522), _e524);
    let _e527 = history[0u];
    let _e530 = history[0u];
    let _e531 = (*roughness_3);
    let _e534 = r_2;
    let _e535 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e527), _e530, _e531)) * (1f - smoothstep(0.55f, 0.9f, dot(_e534, _e535))));
    let _e540 = fade_1;
    if (_e540 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e543 = settings[1u];
    reach_3 = _e543;
    let _e545 = settings[3u];
    thickness = _e545;
    let _e547 = settings[2u];
    steps = i32(_e547);
    let _e550 = unnamed.camera;
    let _e552 = world_1;
    eyeDistance_1 = distance(_e550.xyz, _e552);
    let _e554 = world_1;
    let _e555 = (*n_13);
    let _e556 = eyeDistance_1;
    start_2 = (_e554 + (_e555 * max(0.01f, (0.002f * _e556))));
    let _e563 = unnamed_1.reflectionMatrices[0i];
    let _e564 = start_2;
    origin_1 = (_e563 * vec4<f32>(_e564.x, _e564.y, _e564.z, 1f));
    let _e572 = unnamed_1.reflectionMatrices[0i];
    let _e573 = r_2;
    along = (_e572 * vec4<f32>(_e573.x, _e573.y, _e573.z, 0f));
    let _e580 = history[1u];
    if (_e580 < 0f) {
        local_40 = 0f;
    } else {
        let _e582 = gl_FragCoord_1;
        let _e585 = history[1u];
        local_40 = fract((52.982918f * fract(dot((_e582.xy + vec2((5.588238f * _e585))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e593 = local_40;
    early = _e593;
    last_3 = 0f;
    found = -1f;
    k_4 = 1i;
    loop {
        let _e594 = k_4;
        if (_e594 <= 64i) {
            let _e596 = k_4;
            let _e597 = steps;
            if (_e596 > _e597) {
                break;
            }
            let _e599 = k_4;
            let _e601 = early;
            let _e603 = steps;
            f_5 = ((f32(_e599) - _e601) / f32(_e603));
            let _e606 = reach_3;
            let _e607 = f_5;
            let _e609 = f_5;
            t_2 = ((_e606 * _e607) * _e609);
            let _e611 = origin_1;
            let _e612 = along;
            let _e613 = t_2;
            clip_1 = (_e611 + (_e612 * _e613));
            let _e617 = clip_1[3u];
            if (_e617 <= 0f) {
                break;
            }
            let _e619 = clip_1;
            let _e622 = clip_1[3u];
            ndc_4 = (_e619.xyz / vec3(_e622));
            let _e625 = ndc_4;
            let _e629 = any((abs(_e625.xy) > vec2<f32>(1f, 1f)));
            phi_6750_ = _e629;
            if !(_e629) {
                let _e632 = ndc_4[2u];
                phi_6750_ = (_e632 < 0f);
            }
            let _e635 = phi_6750_;
            if _e635 {
                break;
            }
            let _e636 = ndc_4;
            param_173 = _e636;
            let _e637 = historyUV_u0028_vf3_u003b((&param_173));
            let _e638 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e637, 0f);
            d_20 = _e638.x;
            let _e640 = d_20;
            let _e641 = (_e640 > 0f);
            phi_6771_ = _e641;
            if _e641 {
                let _e642 = d_20;
                let _e644 = ndc_4[2u];
                phi_6771_ = (_e642 > _e644);
            }
            let _e647 = phi_6771_;
            if _e647 {
                let _e650 = unnamed_1.reflectionMatrices[1i];
                let _e651 = ndc_4;
                let _e652 = _e651.xy;
                let _e653 = d_20;
                h_2 = (_e650 * vec4<f32>(_e652.x, _e652.y, _e653, 1f));
                let _e659 = unnamed.camera;
                let _e661 = start_2;
                let _e662 = r_2;
                let _e663 = t_2;
                let _e668 = unnamed.camera;
                let _e670 = h_2;
                let _e673 = h_2[3u];
                gap_4 = (distance(_e659.xyz, (_e661 + (_e662 * _e663))) - distance(_e668.xyz, (_e670.xyz / vec3(_e673))));
                let _e678 = gap_4;
                let _e679 = thickness;
                let _e680 = t_2;
                let _e681 = last_3;
                if (_e678 < (_e679 + (_e680 - _e681))) {
                    let _e685 = t_2;
                    found = _e685;
                    break;
                }
            }
            let _e686 = t_2;
            last_3 = _e686;
            continue;
        } else {
            break;
        }
        continuing {
            let _e687 = k_4;
            k_4 = (_e687 + 1i);
        }
    }
    let _e689 = found;
    if (_e689 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e691 = last_3;
    lo_4 = _e691;
    let _e692 = found;
    hi_4 = _e692;
    k_5 = 0i;
    loop {
        let _e693 = k_5;
        if (_e693 < 6i) {
            let _e695 = lo_4;
            let _e696 = hi_4;
            mid_1 = (0.5f * (_e695 + _e696));
            let _e699 = origin_1;
            let _e700 = along;
            let _e701 = mid_1;
            clip_2 = (_e699 + (_e700 * _e701));
            let _e704 = clip_2;
            let _e707 = clip_2[3u];
            ndc_5 = (_e704.xyz / vec3(_e707));
            let _e710 = ndc_5;
            param_174 = _e710;
            let _e711 = historyUV_u0028_vf3_u003b((&param_174));
            let _e712 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e711, 0f);
            d_21 = _e712.x;
            let _e714 = d_21;
            let _e716 = ndc_5[2u];
            if (_e714 > _e716) {
                let _e718 = mid_1;
                hi_4 = _e718;
            } else {
                let _e719 = mid_1;
                lo_4 = _e719;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e720 = k_5;
            k_5 = (_e720 + 1i);
        }
    }
    let _e722 = origin_1;
    let _e723 = along;
    let _e724 = hi_4;
    clip_3 = (_e722 + (_e723 * _e724));
    let _e727 = clip_3;
    let _e730 = clip_3[3u];
    ndc_6 = (_e727.xyz / vec3(_e730));
    let _e733 = ndc_6;
    param_175 = _e733;
    let _e734 = historyUV_u0028_vf3_u003b((&param_175));
    uv_7 = _e734;
    let _e735 = uv_7;
    let _e736 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e735, 0f);
    d_22 = _e736.x;
    let _e738 = d_22;
    if (_e738 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e742 = unnamed_1.reflectionMatrices[1i];
    let _e743 = ndc_6;
    let _e744 = _e743.xy;
    let _e745 = d_22;
    h_3 = (_e742 * vec4<f32>(_e744.x, _e744.y, _e745, 1f));
    let _e750 = h_3;
    let _e753 = h_3[3u];
    hit_3 = (_e750.xyz / vec3(_e753));
    let _e758 = unnamed_1.reflectionMatrices[2i];
    let _e759 = hit_3;
    before_2 = (_e758 * vec4<f32>(_e759.x, _e759.y, _e759.z, 1f));
    let _e766 = before_2[3u];
    if (_e766 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e768 = before_2;
    let _e771 = before_2[3u];
    previous_1 = (_e768.xyz / vec3(_e771));
    let _e774 = previous_1;
    if any((abs(_e774.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e779 = previous_1;
    param_176 = _e779;
    let _e780 = historyUV_u0028_vf3_u003b((&param_176));
    back = _e780;
    let _e781 = back;
    let _e782 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e781, 0f);
    pd = _e782.x;
    let _e784 = pd;
    if (_e784 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e788 = unnamed_1.reflectionMatrices[3i];
    let _e789 = previous_1;
    let _e790 = _e789.xy;
    let _e791 = pd;
    ph = (_e788 * vec4<f32>(_e790.x, _e790.y, _e791, 1f));
    let _e796 = thickness;
    let _e799 = unnamed.camera;
    let _e801 = hit_3;
    tolerance = max((0.5f * _e796), (0.02f * distance(_e799.xyz, _e801)));
    let _e805 = ph;
    let _e808 = ph[3u];
    let _e811 = hit_3;
    let _e813 = tolerance;
    if (distance((_e805.xyz / vec3(_e808)), _e811) > _e813) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e815 = textureDimensions(reflectionHistoryTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e815));
    let _e818 = size_5;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e818));
    let _e823 = back;
    let _e824 = size_5;
    let _e827 = limit_1;
    let _e829 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e823, (vec2(0.5f) / _e824), _e827), 0f);
    c_8 = _e829.xyz;
    let _e831 = (*roughness_3);
    let _e832 = (*roughness_3);
    let _e834 = hi_4;
    let _e837 = unnamed.camera;
    let _e839 = hit_3;
    spread_1 = min((((_e831 * _e832) * _e834) / max(distance(_e837.xyz, _e839), 0.1f)), 0.05f);
    let _e844 = spread_1;
    let _e846 = size_5[1u];
    if ((_e844 * _e846) >= 1f) {
        let _e849 = spread_1;
        let _e851 = size_5[1u];
        let _e854 = size_5[0u];
        let _e856 = spread_1;
        o = vec2<f32>(((_e849 * _e851) / _e854), _e856);
        let _e858 = back;
        let _e859 = o;
        let _e861 = size_5;
        let _e864 = limit_1;
        let _e866 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e858 + _e859), (vec2(0.5f) / _e861), _e864), 0f);
        let _e868 = c_8;
        c_8 = (_e868 + _e866.xyz);
        let _e870 = back;
        let _e871 = o;
        let _e873 = size_5;
        let _e876 = limit_1;
        let _e878 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e870 - _e871), (vec2(0.5f) / _e873), _e876), 0f);
        let _e880 = c_8;
        c_8 = (_e880 + _e878.xyz);
        let _e882 = back;
        let _e884 = o[0u];
        let _e886 = o[1u];
        let _e890 = size_5;
        let _e893 = limit_1;
        let _e895 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e882 + vec2<f32>(_e884, -(_e886))), (vec2(0.5f) / _e890), _e893), 0f);
        let _e897 = c_8;
        c_8 = (_e897 + _e895.xyz);
        let _e899 = back;
        let _e901 = o[0u];
        let _e904 = o[1u];
        let _e907 = size_5;
        let _e910 = limit_1;
        let _e912 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e899 + vec2<f32>(-(_e901), _e904)), (vec2(0.5f) / _e907), _e910), 0f);
        let _e914 = c_8;
        c_8 = (_e914 + _e912.xyz);
        let _e916 = c_8;
        c_8 = (_e916 * 0.2f);
    }
    let _e919 = surfaceMode[1u];
    if (_e919 < 0.5f) {
        let _e921 = c_8;
        param_177 = _e921;
        let _e922 = srgbToLinear_u0028_vf3_u003b((&param_177));
        c_8 = _e922;
    }
    let _e925 = unnamed.sun[3u];
    let _e927 = c_8;
    c_8 = (_e927 / vec3(max(_e925, 0.000001f)));
    let _e930 = uv_7;
    let _e931 = uv_7;
    let _e935 = back;
    let _e936 = back;
    edge_3 = min(min(_e930, (vec2(1f) - _e931)), min(_e935, (vec2(1f) - _e936)));
    let _e941 = fade_1;
    let _e943 = edge_3[0u];
    let _e945 = edge_3[1u];
    confidence = (_e941 * smoothstep(0f, 0.06f, min(_e943, _e945)));
    let _e949 = hi_4;
    let _e950 = reach_3;
    let _e954 = confidence;
    confidence = (_e954 * (1f - smoothstep(0.75f, 1f, (_e949 / _e950))));
    let _e956 = c_8;
    let _e957 = max(_e956, vec3<f32>(0f, 0f, 0f));
    let _e958 = confidence;
    let _e960 = settings[0u];
    return vec4<f32>(_e957.x, _e957.y, _e957.z, (_e958 * _e960));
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

    let _e506 = unnamed_1.localLights[0i][1u];
    intensity = _e506;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e507 = (*n_14);
    param_178 = _e507;
    let _e508 = (*v_7);
    param_179 = _e508;
    let _e509 = (*roughness_4);
    param_180 = _e509;
    let _e510 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
    traced = _e510;
    let _e511 = screenOcclusion_u0028_();
    let _e512 = (*ao_1);
    (*ao_1) = (_e512 * _e511);
    let _e514 = (*n_14);
    param_181 = _e514;
    let _e515 = (*v_7);
    param_182 = _e515;
    let _e516 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
    baked = _e516;
    let _e517 = intensity;
    if (_e517 < 0f) {
        let _e519 = baked;
        let _e522 = baked[3u];
        let _e525 = (*base_2);
        let _e527 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e519.xyz, vec3(_e522)) * _e525) * (1f - _e527));
        let _e531 = traced[3u];
        if (_e531 > 0f) {
            let _e533 = (*n_14);
            let _e534 = (*v_7);
            nv = clamp(dot(_e533, _e534), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e537 = (*roughness_4);
            let _e538 = c0_;
            let _e540 = c1_;
            q_15 = ((_e538 * _e537) + _e540);
            let _e543 = q_15[0u];
            let _e545 = q_15[0u];
            let _e547 = nv;
            let _e552 = q_15[0u];
            let _e555 = q_15[1u];
            a004_ = ((min((_e543 * _e545), exp2((-9.28f * _e547))) * _e552) + _e555);
            let _e557 = a004_;
            let _e559 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e557) + _e559.zw);
            let _e562 = traced;
            let _e565 = traced[3u];
            let _e567 = (*base_2);
            let _e568 = (*metallic_1);
            let _e572 = ab[0u];
            let _e575 = ab[1u];
            let _e576 = (*metallic_1);
            let _e582 = (*ao_1);
            (*reflection_1) = (((_e562.xyz * _e565) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e567, vec3(_e568)) * _e572) + vec3((_e575 * mix(1f, 1f, _e576))))) * _e582);
        }
        let _e584 = ambient;
        let _e585 = (*ao_1);
        let _e587 = (*reflection_1);
        return ((_e584 * _e585) + _e587);
    }
    let _e592 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e592, 1f);
    let _e594 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e594));
    let _e597 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e597).x) / 6f);
    let _e605 = unnamed_1.bakedLight[3i][3u];
    if (_e605 > 0f) {
        let _e610 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e610;
        let _e611 = textureDimensions(environmentMapTexture, 0i);
        let _e614 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e611)) / vec2(_e614));
    }
    let _e617 = (*v_7);
    let _e619 = (*n_14);
    r_3 = reflect(-(_e617), _e619);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e624 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e624);
    if NO_PROBES {
        probes = 0i;
    }
    i_8 = 0i;
    loop {
        let _e626 = i_8;
        if (_e626 < 4i) {
            let _e628 = i_8;
            let _e629 = probes;
            let _e631 = rest;
            if ((_e628 >= _e629) || (_e631 <= 0f)) {
                break;
            }
            let _e634 = i_8;
            param_183 = _e634;
            let _e635 = world_1;
            param_184 = _e635;
            let _e636 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_183), (&param_184));
            let _e637 = rest;
            w_1 = min(_e636, _e637);
            let _e639 = w_1;
            if (_e639 <= 0f) {
                continue;
            }
            let _e641 = w_1;
            let _e642 = i_8;
            let _e648 = unnamed_1.reflectionData[(5i + (2i * _e642))][3u];
            scale = (_e641 * _e648);
            let _e650 = scale;
            let _e651 = i_8;
            param_185 = _e651;
            let _e652 = world_1;
            param_186 = _e652;
            let _e653 = r_3;
            param_187 = _e653;
            let _e654 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187));
            param_188 = _e654;
            let _e655 = pitch_3;
            param_189 = _e655;
            let _e656 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_188), (&param_189));
            let _e657 = i_8;
            param_190 = _e656;
            param_191 = f32((_e657 + 1i));
            let _e660 = (*roughness_4);
            param_192 = _e660;
            let _e661 = grid_2;
            param_193 = _e661;
            let _e662 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_190), (&param_191), (&param_192), (&param_193));
            let _e664 = prefiltered;
            prefiltered = (_e664 + (_e662 * _e650));
            let _e666 = scale;
            let _e667 = (*n_14);
            param_194 = _e667;
            let _e668 = pitch_3;
            param_195 = _e668;
            let _e669 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_194), (&param_195));
            let _e670 = i_8;
            param_196 = _e669;
            param_197 = f32((_e670 + 1i));
            let _e673 = grid_2;
            param_198 = _e673;
            let _e674 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_196), (&param_197), (&param_198));
            let _e676 = irradianceOverPi;
            irradianceOverPi = (_e676 + (_e674 * _e666));
            let _e678 = w_1;
            let _e679 = rest;
            rest = (_e679 - _e678);
            continue;
        } else {
            break;
        }
        continuing {
            let _e681 = i_8;
            i_8 = (_e681 + 1i);
        }
    }
    let _e683 = rest;
    if (_e683 > 0f) {
        let _e685 = rest;
        let _e686 = intensity;
        let _e691 = unnamed_1.hazeColors[0i][3u];
        let _e694 = r_3;
        param_199 = _e694;
        let _e695 = pitch_3;
        param_200 = _e695;
        let _e696 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_199), (&param_200));
        param_201 = _e696;
        param_202 = 0f;
        let _e697 = (*roughness_4);
        param_203 = _e697;
        let _e698 = grid_2;
        param_204 = _e698;
        let _e699 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_201), (&param_202), (&param_203), (&param_204));
        let _e701 = prefiltered;
        prefiltered = (_e701 + (_e699 * ((_e685 * _e686) * (1f - _e691))));
        let _e703 = rest;
        let _e704 = intensity;
        let _e706 = (*n_14);
        param_205 = _e706;
        let _e707 = pitch_3;
        param_206 = _e707;
        let _e708 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_205), (&param_206));
        param_207 = _e708;
        param_208 = 0f;
        let _e709 = grid_2;
        param_209 = _e709;
        let _e710 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_207), (&param_208), (&param_209));
        let _e712 = irradianceOverPi;
        irradianceOverPi = (_e712 + (_e710 * (_e703 * _e704)));
    }
    let _e715 = baked[3u];
    if (_e715 > 0f) {
        let _e717 = baked;
        let _e720 = irradianceOverPi;
        dark = min(1f, (dot(_e717.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e720, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e725 = dark;
        let _e727 = baked[3u];
        let _e729 = prefiltered;
        prefiltered = (_e729 * mix(1f, _e725, _e727));
        let _e731 = irradianceOverPi;
        let _e732 = baked;
        let _e735 = baked[3u];
        irradianceOverPi = mix(_e731, _e732.xyz, vec3(_e735));
    }
    let _e738 = (*n_14);
    param_210 = _e738;
    let _e739 = r_3;
    param_211 = _e739;
    let _e740 = (*roughness_4);
    param_212 = _e740;
    let _e741 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
    liveLight = _e741;
    let _e742 = mirrorShare;
    let _e745 = traced[3u];
    traced[3u] = (_e745 * (1f - _e742));
    let _e748 = prefiltered;
    let _e750 = liveLight[3u];
    let _e753 = liveLight;
    let _e756 = traced;
    let _e759 = traced[3u];
    prefiltered = mix(((_e748 * (1f - _e750)) + _e753.xyz), _e756.xyz, vec3(_e759));
    let _e762 = (*n_14);
    let _e763 = (*v_7);
    let _e766 = (*roughness_4);
    param_213 = vec2<f32>(clamp(dot(_e762, _e763), 0f, 1f), _e766);
    let _e768 = pitch_3;
    param_214 = _e768;
    let _e769 = innerTile_u0028_vf2_u003b_f1_u003b((&param_213), (&param_214));
    lut = _e769;
    let _e770 = lut;
    let _e772 = grid_2;
    let _e774 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e770 + vec2<f32>(0f, 7f)) / _e772), 0f);
    ab_1 = _e774.xy;
    let _e776 = (*base_2);
    let _e777 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e776, vec3(_e777));
    let _e780 = f0_;
    let _e782 = ab_1[0u];
    let _e785 = ab_1[1u];
    let _e786 = (*metallic_1);
    f_6 = ((_e780 * _e782) + vec3((_e785 * mix(1f, 1f, _e786))));
    let _e791 = (*ao_1);
    let _e792 = prefiltered;
    let _e794 = f_6;
    (*reflection_1) = ((_e792 * _e791) * _e794);
    let _e796 = (*reflection_1);
    let _e797 = (*ao_1);
    let _e798 = irradianceOverPi;
    let _e800 = (*base_2);
    let _e802 = (*metallic_1);
    let _e805 = f_6;
    return (_e796 + ((((_e798 * _e797) * _e800) * (1f - _e802)) * (vec3(1f) - _e805)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e439 = (*areaShare);
    (*areaShare) = clamp(_e439, 0.000001f, 0.9999f);
    let _e441 = (*upright);
    let _e442 = (*upright);
    let _e444 = (*areaShare);
    if ((_e441 * _e442) > _e444) {
        let _e446 = (*upright);
        return max(_e446, 0f);
    }
    let _e448 = (*upright);
    let _e449 = (*upright);
    areaSlope = sqrt(max((1f - (_e448 * _e449)), 0.000001f));
    let _e454 = (*areaShare);
    areaCot = sqrt(((1f / _e454) - 1f));
    let _e458 = areaCot;
    let _e460 = (*upright);
    let _e462 = areaSlope;
    areaCut = clamp(((-(_e458) * _e460) / _e462), -1f, 1f);
    let _e465 = areaSlope;
    let _e466 = areaCut;
    let _e467 = areaCut;
    areaChord = (_e465 * sqrt((1f - (_e466 * _e467))));
    let _e472 = (*upright);
    let _e473 = areaCut;
    let _e476 = areaCot;
    let _e477 = areaChord;
    let _e480 = (*areaShare);
    let _e482 = areaChord;
    let _e483 = areaCot;
    areaSum = ((((_e472 * acos(_e473)) - (_e476 * _e477)) * _e480) + atan2(_e482, _e483));
    let _e486 = areaSum;
    let _e487 = (*areaShare);
    return max(0f, (_e486 / (3.1415927f * _e487)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_41: f32;

    let _e437 = (*a_5);
    let _e438 = (*b_3);
    areaPerp = cross(_e437, _e438);
    let _e440 = areaPerp;
    areaSine = length(_e440);
    let _e442 = areaPerp;
    let _e443 = areaSine;
    if (_e443 > 0.0001f) {
        let _e445 = areaSine;
        let _e446 = (*a_5);
        let _e447 = (*b_3);
        let _e450 = areaSine;
        local_41 = (atan2(_e445, dot(_e446, _e447)) / _e450);
    } else {
        local_41 = 1f;
    }
    let _e452 = local_41;
    return (_e442 * _e452);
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

    let _e449 = (*areaCenter);
    let _e450 = (*areaSide);
    let _e452 = (*areaRise);
    a_6 = normalize(((_e449 - _e450) - _e452));
    let _e455 = (*areaCenter);
    let _e456 = (*areaSide);
    let _e458 = (*areaRise);
    b_4 = normalize(((_e455 + _e456) - _e458));
    let _e461 = (*areaCenter);
    let _e462 = (*areaSide);
    let _e464 = (*areaRise);
    c_9 = normalize(((_e461 + _e462) + _e464));
    let _e467 = (*areaCenter);
    let _e468 = (*areaSide);
    let _e470 = (*areaRise);
    d_23 = normalize(((_e467 - _e468) + _e470));
    let _e473 = a_6;
    param_215 = _e473;
    let _e474 = b_4;
    param_216 = _e474;
    let _e475 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_215), (&param_216));
    let _e476 = b_4;
    param_217 = _e476;
    let _e477 = c_9;
    param_218 = _e477;
    let _e478 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_217), (&param_218));
    let _e480 = c_9;
    param_219 = _e480;
    let _e481 = d_23;
    param_220 = _e481;
    let _e482 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_219), (&param_220));
    let _e484 = d_23;
    param_221 = _e484;
    let _e485 = a_6;
    param_222 = _e485;
    let _e486 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_221), (&param_222));
    total_1 = ((((_e475 + _e478) + _e482) + _e486) * 0.5f);
    let _e489 = total_1;
    let _e490 = (*areaCenter);
    if (dot(_e489, _e490) < 0f) {
        let _e493 = total_1;
        local_42 = -(_e493);
    } else {
        let _e495 = total_1;
        local_42 = _e495;
    }
    let _e496 = local_42;
    return _e496;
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

    let _e485 = (*v_8);
    let _e487 = (*n_15);
    areaMirror = reflect(-(_e485), _e487);
    let _e489 = areaMirror;
    let _e490 = (*areaFacing);
    slant_1 = dot(_e489, _e490);
    let _e492 = (*areaCenter_1);
    let _e493 = (*areaFacing);
    areaAhead = dot(_e492, _e493);
    let _e495 = slant_1;
    if (_e495 < -0.0001f) {
        let _e497 = areaAhead;
        let _e498 = slant_1;
        local_43 = (_e497 / _e498);
    } else {
        let _e500 = (*areaCenter_1);
        local_43 = (10000f * length(_e500));
    }
    let _e503 = local_43;
    reach_4 = _e503;
    let _e504 = areaMirror;
    let _e505 = reach_4;
    let _e507 = (*areaCenter_1);
    areaPoint = ((_e504 * _e505) - _e507);
    let _e509 = (*areaCenter_1);
    let _e510 = (*areaSide_1);
    let _e511 = areaPoint;
    let _e512 = (*areaSide_1);
    let _e514 = (*areaSide_1);
    let _e515 = (*areaSide_1);
    let _e521 = (*areaRise_1);
    let _e522 = areaPoint;
    let _e523 = (*areaRise_1);
    let _e525 = (*areaRise_1);
    let _e526 = (*areaRise_1);
    nearest_1 = ((_e509 + (_e510 * clamp((dot(_e511, _e512) / dot(_e514, _e515)), -1f, 1f))) + (_e521 * clamp((dot(_e522, _e523) / dot(_e525, _e526)), -1f, 1f)));
    let _e532 = nearest_1;
    l_3 = normalize(_e532);
    let _e534 = (*v_8);
    let _e535 = l_3;
    param_223 = (_e534 + _e535);
    let _e537 = (*n_15);
    param_224 = _e537;
    let _e538 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    h_4 = _e538;
    let _e539 = (*n_15);
    let _e540 = l_3;
    nl = clamp(dot(_e539, _e540), 0f, 1f);
    let _e543 = (*n_15);
    let _e544 = (*v_8);
    nv_1 = clamp(dot(_e543, _e544), 0f, 1f);
    let _e547 = (*n_15);
    let _e548 = h_4;
    nh = clamp(dot(_e547, _e548), 0f, 1f);
    let _e551 = (*v_8);
    let _e552 = h_4;
    vh = clamp(dot(_e551, _e552), 0f, 1f);
    let _e555 = (*roughness_5);
    let _e556 = (*roughness_5);
    let _e558 = (*roughness_5);
    let _e560 = (*roughness_5);
    a2_ = (((_e555 * _e556) * _e558) * _e560);
    let _e562 = nh;
    let _e563 = nh;
    let _e566 = a2_;
    let _e567 = nh;
    let _e569 = nh;
    f_7 = ((1f - (_e562 * _e563)) + ((_e566 * _e567) * _e569));
    let _e572 = nl;
    let _e573 = nv_1;
    let _e574 = nv_1;
    let _e576 = a2_;
    let _e579 = a2_;
    let _e583 = nv_1;
    let _e584 = nl;
    let _e585 = nl;
    let _e587 = a2_;
    let _e590 = a2_;
    smith = ((_e572 * sqrt((((_e573 * _e574) * (1f - _e576)) + _e579))) + (_e583 * sqrt((((_e584 * _e585) * (1f - _e587)) + _e590))));
    let _e595 = smith;
    if (_e595 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e597 = a2_;
    let _e598 = f_7;
    let _e600 = f_7;
    let _e603 = smith;
    let _e606 = nl;
    areaLobe = (((_e597 / ((3.1415927f * _e598) * _e600)) * (0.5f / _e603)) * _e606);
    let _e608 = areaLobe;
    let _e609 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e608 * _e609), 50f))));
    let _e615 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e615);
    let _e617 = areaRough;
    if (_e617 < 1f) {
        let _e619 = (*v_8);
        let _e620 = (*n_15);
        let _e623 = (*n_15)[0u];
        if (abs(_e623) < 0.9f) {
            let _e626 = (*n_15);
            local_44 = normalize(cross(_e626, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e629 = (*n_15);
            local_44 = normalize(cross(_e629, vec3<f32>(0f, 1f, 0f)));
        }
        param_225 = cross(_e619, _e620);
        let _e632 = local_44;
        param_226 = _e632;
        let _e633 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
        areaAcross = _e633;
        let _e634 = (*roughness_5);
        let _e636 = (*roughness_5);
        areaWide = ((2f * _e634) * _e636);
        let _e638 = areaWide;
        let _e639 = nv_1;
        areaNarrow = (_e638 * max(_e639, 0.05f));
        let _e642 = areaAcross;
        let _e643 = areaWide;
        let _e645 = (_e642 / vec3(_e643));
        let _e646 = areaAcross;
        let _e647 = areaMirror;
        let _e649 = areaNarrow;
        let _e651 = (cross(_e646, _e647) / vec3(_e649));
        let _e652 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e645.x, _e645.y, _e645.z), vec3<f32>(_e651.x, _e651.y, _e651.z), vec3<f32>(_e652.x, _e652.y, _e652.z)));
        let _e667 = areaSqueeze;
        let _e668 = (*areaCenter_1);
        let _e670 = areaSqueeze;
        let _e671 = (*areaSide_1);
        let _e673 = areaSqueeze;
        let _e674 = (*areaRise_1);
        param_227 = (_e667 * _e668);
        param_228 = (_e670 * _e671);
        param_229 = (_e673 * _e674);
        let _e676 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_227), (&param_228), (&param_229));
        areaGathered = _e676;
        let _e677 = areaGathered;
        areaShare_1 = length(_e677);
        let _e679 = areaSqueeze;
        let _e680 = l_3;
        areaToward = (_e679 * _e680);
        let _e682 = areaToward;
        let _e683 = areaToward;
        areaSpread = dot(_e682, _e683);
        let _e686 = areaToward[2u];
        let _e688 = areaWide;
        let _e690 = areaNarrow;
        let _e692 = areaSpread;
        let _e694 = areaSpread;
        areaDensity = (max(_e686, 0f) / ((((3.1415927f * _e688) * _e690) * _e692) * _e694));
        let _e697 = areaShare_1;
        if (_e697 > 0.000000001f) {
            let _e699 = areaShare_1;
            let _e702 = areaGathered[2u];
            let _e703 = areaShare_1;
            let _e705 = areaShare_1;
            param_230 = (_e702 / _e703);
            param_231 = (_e705 / 3.1415927f);
            let _e707 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_230), (&param_231));
            let _e709 = areaLobe;
            let _e710 = areaDensity;
            local_45 = (((_e699 / 3.1415927f) * _e707) * min((_e709 / max(_e710, 0.000000001f)), 1.5f));
        } else {
            local_45 = 0f;
        }
        let _e715 = local_45;
        areaInLobe = _e715;
        let _e716 = areaInLobe;
        let _e717 = areaFilled;
        let _e718 = areaRough;
        areaFilled = mix(_e716, _e717, _e718);
    }
    let _e720 = vh;
    schlick = pow((1f - _e720), 5f);
    let _e723 = schlick;
    let _e728 = (*base_3);
    let _e729 = schlick;
    let _e732 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e723)))), mix(_e728, vec3<f32>(1f, 1f, 1f), vec3(_e729)), vec3(_e732));
    let _e735 = areaFresnel;
    let _e736 = (*highlight);
    let _e737 = areaFilled;
    let _e740 = (*solidAngle);
    return (_e735 * (((_e736 * _e737) * 3.1415927f) / max(_e740, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e433 = (*index_2);
    let _e435 = (*index_2);
    let _e439 = textureLoad(localLightDataTexture, vec2<i32>((_e433 & 255i), (_e435 >> u32(8i))), 0i);
    return _e439;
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

    let _e460 = unnamed_1.localLights[1i][3u];
    let _e462 = (*i_9);
    let _e466 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e460) + (3i * (_e462 - i32(_e466))));
    let _e471 = (*ray_1);
    let _e473 = smokeMore;
    param_232 = (_e473 + 1i);
    let _e475 = lightTexel_u0028_i1_u003b((&param_232));
    let _e478 = smokeMore;
    param_233 = (_e478 + 2i);
    let _e480 = lightTexel_u0028_i1_u003b((&param_233));
    at_11 = ((length(_e471) - _e475.w) * _e480.w);
    let _e483 = at_11;
    if (_e483 <= 0f) {
        return 1f;
    }
    let _e485 = (*ray_1);
    let _e487 = (*ray_1)[0u];
    let _e490 = (*ray_1)[1u];
    let _e494 = (*ray_1)[2u];
    o_1 = (_e485 / vec3(max(((abs(_e487) + abs(_e490)) + abs(_e494)), 0.000000001f)));
    let _e501 = o_1[2u];
    if (_e501 >= 0f) {
        let _e503 = o_1;
        local_46 = _e503.xy;
    } else {
        let _e505 = o_1;
        let _e511 = o_1[0u];
        let _e515 = o_1[1u];
        local_46 = ((vec2(1f) - abs(_e505.yx)) * vec2<f32>(select(-1f, 1f, (_e511 >= 0f)), select(-1f, 1f, (_e515 >= 0f))));
    }
    let _e520 = local_46;
    q_16 = _e520;
    let _e521 = q_16;
    uv_8 = ((((_e521 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e528 = uv_8;
    first_1 = floor(_e528);
    let _e530 = uv_8;
    let _e531 = first_1;
    f_8 = (_e530 - _e531);
    let _e536 = unnamed_1.smokeMap[3i][0u];
    let _e538 = (*smokeSlot);
    let _e551 = unnamed_1.smokeMap[3i][1u];
    let _e553 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e536) + (128i * (_e538 - (i32(floor((f32(_e538) / f32(2i)))) * 2i)))), (i32(_e551) + (64i * (_e553 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e558 = n_16;
        if (_e558 < 4i) {
            let _e560 = n_16;
            let _e562 = n_16;
            smokeStep_1 = vec2<i32>((_e560 & 1i), (_e562 >> u32(1i)));
            let _e566 = first_1;
            let _e568 = smokeStep_1;
            texel_5 = (vec2<i32>(_e566) + _e568);
            let _e571 = smokeStep_1[0u];
            if (_e571 == 1i) {
                let _e574 = f_8[0u];
                local_47 = _e574;
            } else {
                let _e576 = f_8[0u];
                local_47 = (1f - _e576);
            }
            let _e578 = local_47;
            let _e580 = smokeStep_1[1u];
            if (_e580 == 1i) {
                let _e583 = f_8[1u];
                local_48 = _e583;
            } else {
                let _e585 = f_8[1u];
                local_48 = (1f - _e585);
            }
            let _e587 = local_48;
            share_2 = (_e578 * _e587);
            let _e590 = texel_5[0u];
            let _e591 = (_e590 < 0i);
            phi_2788_ = _e591;
            if !(_e591) {
                let _e594 = texel_5[0u];
                phi_2788_ = (_e594 > 63i);
            }
            let _e597 = phi_2788_;
            if _e597 {
                let _e599 = texel_5[0u];
                let _e602 = texel_5[1u];
                texel_5 = vec2<i32>(clamp(_e599, 0i, 63i), (63i - _e602));
            }
            let _e606 = texel_5[1u];
            let _e607 = (_e606 < 0i);
            phi_2807_ = _e607;
            if !(_e607) {
                let _e610 = texel_5[1u];
                phi_2807_ = (_e610 > 63i);
            }
            let _e613 = phi_2807_;
            if _e613 {
                let _e615 = texel_5[0u];
                let _e618 = texel_5[1u];
                texel_5 = vec2<i32>((63i - _e615), clamp(_e618, 0i, 63i));
            }
            let _e621 = origin_2;
            let _e622 = texel_5;
            texel_5 = (_e621 + (clamp(_e622, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e626 = share_2;
            let _e627 = texel_5;
            let _e628 = textureLoad(localLightDataTexture, _e627, 0i);
            let _e630 = smokeNear_2;
            smokeNear_2 = (_e630 + (_e628 * _e626));
            let _e632 = share_2;
            let _e633 = texel_5;
            let _e635 = textureLoad(localLightDataTexture, (_e633 + vec2<i32>(1i, 0i)), 0i);
            let _e637 = smokeFar_2;
            smokeFar_2 = (_e637 + (_e635 * _e632));
            continue;
        } else {
            break;
        }
        continuing {
            let _e639 = n_16;
            n_16 = (_e639 + 1i);
        }
    }
    let _e641 = smokeNear_2;
    param_234 = _e641;
    let _e642 = smokeFar_2;
    param_235 = _e642;
    let _e643 = at_11;
    param_236 = _e643;
    let _e644 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
    return _e644;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_12: i32;
    var param_237: i32;
    var param_238: i32;
    var param_239: i32;
    var param_240: i32;

    let _e441 = unnamed_1.localLights[0i][0u];
    let _e444 = (*tile_1);
    at_12 = ((4i * i32(_e441)) + (4i * _e444));
    let _e447 = at_12;
    param_237 = _e447;
    let _e448 = lightTexel_u0028_i1_u003b((&param_237));
    let _e449 = at_12;
    param_238 = (_e449 + 1i);
    let _e451 = lightTexel_u0028_i1_u003b((&param_238));
    let _e452 = at_12;
    param_239 = (_e452 + 2i);
    let _e454 = lightTexel_u0028_i1_u003b((&param_239));
    let _e455 = at_12;
    param_240 = (_e455 + 3i);
    let _e457 = lightTexel_u0028_i1_u003b((&param_240));
    return mat4x4<f32>(vec4<f32>(_e448.x, _e448.y, _e448.z, _e448.w), vec4<f32>(_e451.x, _e451.y, _e451.z, _e451.w), vec4<f32>(_e454.x, _e454.y, _e454.z, _e454.w), vec4<f32>(_e457.x, _e457.y, _e457.z, _e457.w));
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

    let _e481 = textureDimensions(localShadowMapTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e481));
    let _e485 = size_6[0u];
    tile_2 = vec2((_e485 / 6f));
    let _e488 = (*setting);
    slot = (i32(_e488) - 1i);
    let _e492 = size_6[1u];
    let _e494 = tile_2[1u];
    rows = i32(((_e492 / _e494) + 0.5f));
    let _e498 = (*distanceToLight);
    let _e501 = tile_2[0u];
    footprint = ((2f * _e498) / _e501);
    let _e503 = (*shadowSpread);
    let _e504 = footprint;
    footprint = (_e504 * _e503);
    let _e506 = surfaceNormal_1;
    param_241 = _e506;
    param_242 = vec3<f32>(0f, 1f, 0f);
    let _e507 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    normal = _e507;
    let _e508 = normal;
    let _e509 = (*l_4);
    nl_1 = dot(_e508, _e509);
    let _e511 = nl_1;
    if (_e511 < 0f) {
        let _e513 = normal;
        normal = -(_e513);
    }
    let _e515 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e515 > 1f));
    let _e518 = world_1;
    let _e519 = shadowOffset;
    let _e521 = footprint;
    let _e522 = normal;
    let _e523 = nl_1;
    let _e524 = nl_1;
    let _e530 = towardLight;
    let _e531 = (*l_4);
    receiver = ((_e518 + _e519) + (((_e522 * sqrt(max(0f, (1f - (_e523 * _e524))))) + (_e531 * _e530)) * _e521));
    let _e536 = (*spot_2);
    if _e536 {
        local_49 = 0i;
    } else {
        let _e537 = receiver;
        let _e538 = (*position);
        param_243 = (_e537 - _e538);
        let _e540 = pointFace_u0028_vf3_u003b((&param_243));
        local_49 = _e540;
    }
    let _e541 = local_49;
    face_3 = _e541;
    let _e542 = slot;
    let _e543 = rows;
    let _e545 = face_3;
    let _e547 = slot;
    let _e548 = rows;
    cell_2 = vec2<i32>(((_e542 / _e543) + _e545), (_e547 - (i32(floor((f32(_e547) / f32(_e548)))) * _e548)));
    let _e558 = cell_2[1u];
    let _e561 = cell_2[0u];
    param_244 = ((6i * _e558) + _e561);
    let _e563 = localShadowMatrix_u0028_i1_u003b((&param_244));
    let _e564 = receiver;
    clip_4 = (_e563 * vec4<f32>(_e564.x, _e564.y, _e564.z, 1f));
    let _e571 = clip_4[3u];
    if (_e571 <= 0f) {
        return 1f;
    }
    let _e573 = clip_4;
    let _e576 = clip_4[3u];
    p_13 = (_e573.xyz / vec3(_e576));
    let _e580 = p_13[2u];
    let _e581 = (_e580 < 0f);
    phi_4538_ = _e581;
    if !(_e581) {
        let _e584 = p_13[2u];
        phi_4538_ = (_e584 > 1f);
    }
    let _e587 = phi_4538_;
    phi_4549_ = _e587;
    if !(_e587) {
        let _e589 = p_13;
        phi_4549_ = any((abs(_e589.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e595 = phi_4549_;
    if _e595 {
        return 1f;
    }
    let _e596 = p_13;
    uv_9 = ((_e596.xy * 0.5f) + vec2(0.5f));
    let _e602 = uv_9[1u];
    uv_9[1u] = (1f - _e602);
    let _e605 = uv_9;
    let _e606 = tile_2;
    texel_6 = ((_e605 * _e606) - vec2(0.5f));
    let _e610 = texel_6;
    first_2 = (floor(_e610) + vec2(0.5f));
    let _e614 = tile_2;
    let _e615 = cell_2;
    origin_3 = (_e614 * vec2<f32>(_e615));
    let _e618 = origin_3;
    let _e619 = first_2;
    let _e620 = tile_2;
    let _e625 = size_6;
    lo_5 = ((_e618 + clamp(_e619, vec2<f32>(0.5f, 0.5f), (_e620 - vec2(0.5f)))) / _e625);
    let _e627 = origin_3;
    let _e628 = first_2;
    let _e631 = tile_2;
    let _e636 = size_6;
    hi_5 = ((_e627 + clamp((_e628 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e631 - vec2(0.5f)))) / _e636);
    let _e638 = texel_6;
    f_9 = fract(_e638);
    let _e641 = p_13[2u];
    z_3 = (_e641 - 0.0000005f);
    let _e643 = lo_5;
    let _e644 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e643, 0f);
    let _e647 = hi_5[0u];
    let _e649 = lo_5[1u];
    let _e651 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e647, _e649), 0f);
    let _e654 = lo_5[0u];
    let _e656 = hi_5[1u];
    let _e658 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e654, _e656), 0f);
    let _e660 = hi_5;
    let _e661 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e660, 0f);
    storedDepth = vec4<f32>(_e644.x, _e651.x, _e658.x, _e661.x);
    let _e664 = entersSurface_u0028_();
    lightEnters_2 = _e664;
    let _e665 = lightEnters_2;
    if _e665 {
        let _e667 = cell_2[1u];
        let _e670 = cell_2[0u];
        param_245 = ((6i * _e667) + _e670);
        let _e672 = localShadowMatrix_u0028_i1_u003b((&param_245));
        m_1 = _e672;
        let _e675 = m_1[0][2u];
        let _e678 = m_1[1][2u];
        let _e681 = m_1[2][2u];
        alongZ = vec3<f32>(_e675, _e678, _e681);
        let _e685 = m_1[0][3u];
        let _e688 = m_1[1][3u];
        let _e691 = m_1[2][3u];
        alongW = vec3<f32>(_e685, _e688, _e691);
        let _e693 = alongZ;
        let _e694 = alongW;
        let _e696 = alongW;
        let _e697 = alongW;
        slope_1 = (dot(_e693, _e694) / dot(_e696, _e697));
        let _e702 = m_1[3][2u];
        let _e703 = slope_1;
        let _e706 = m_1[3][3u];
        start_3 = (_e702 - (_e703 * _e706));
        let _e710 = clip_4[3u];
        let _e711 = start_3;
        let _e712 = storedDepth;
        let _e713 = slope_1;
        gap_5 = (vec4(_e710) - (vec4(_e711) / min((_e712 - vec4(_e713)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e722 = gap_5[0u];
        param_246 = _e722;
        let _e723 = pastOccluder_u0028_f1_u003b((&param_246));
        a_7 = _e723;
        let _e725 = gap_5[1u];
        param_247 = _e725;
        let _e726 = pastOccluder_u0028_f1_u003b((&param_247));
        b_5 = _e726;
        let _e728 = gap_5[2u];
        param_248 = _e728;
        let _e729 = pastOccluder_u0028_f1_u003b((&param_248));
        c_10 = _e729;
        let _e731 = gap_5[3u];
        param_249 = _e731;
        let _e732 = pastOccluder_u0028_f1_u003b((&param_249));
        d_24 = _e732;
    } else {
        let _e733 = z_3;
        let _e735 = storedDepth[0u];
        a_7 = step(_e733, _e735);
        let _e737 = z_3;
        let _e739 = storedDepth[1u];
        b_5 = step(_e737, _e739);
        let _e741 = z_3;
        let _e743 = storedDepth[2u];
        c_10 = step(_e741, _e743);
        let _e745 = z_3;
        let _e747 = storedDepth[3u];
        d_24 = step(_e745, _e747);
    }
    let _e749 = a_7;
    let _e750 = b_5;
    let _e752 = f_9[0u];
    let _e754 = c_10;
    let _e755 = d_24;
    let _e757 = f_9[0u];
    let _e760 = f_9[1u];
    let _e762 = (*setting);
    return mix(mix(mix(_e749, _e750, _e752), mix(_e754, _e755, _e757), _e760), 1f, fract(_e762));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, a2_1: ptr<function, f32>, highlight_1: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var f_10: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_50: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e454 = (*v_9);
    let _e455 = (*l_5);
    param_250 = (_e454 + _e455);
    let _e457 = (*n_17);
    param_251 = _e457;
    let _e458 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
    h_5 = _e458;
    let _e459 = (*n_17);
    let _e460 = (*l_5);
    nl_2 = clamp(dot(_e459, _e460), 0f, 1f);
    let _e463 = (*n_17);
    let _e464 = (*v_9);
    nv_2 = clamp(dot(_e463, _e464), 0f, 1f);
    let _e467 = (*n_17);
    let _e468 = h_5;
    nh_1 = clamp(dot(_e467, _e468), 0f, 1f);
    let _e471 = (*v_9);
    let _e472 = h_5;
    vh_1 = clamp(dot(_e471, _e472), 0f, 1f);
    let _e475 = nh_1;
    let _e476 = nh_1;
    let _e479 = (*a2_1);
    let _e480 = nh_1;
    let _e482 = nh_1;
    f_10 = ((1f - (_e475 * _e476)) + ((_e479 * _e480) * _e482));
    let _e485 = (*a2_1);
    let _e486 = f_10;
    let _e488 = f_10;
    distribution = (_e485 / ((3.1415927f * _e486) * _e488));
    let _e491 = nl_2;
    let _e492 = nv_2;
    let _e493 = nv_2;
    let _e495 = (*a2_1);
    let _e498 = (*a2_1);
    let _e502 = nv_2;
    let _e503 = nl_2;
    let _e504 = nl_2;
    let _e506 = (*a2_1);
    let _e509 = (*a2_1);
    smith_1 = ((_e491 * sqrt((((_e492 * _e493) * (1f - _e495)) + _e498))) + (_e502 * sqrt((((_e503 * _e504) * (1f - _e506)) + _e509))));
    let _e514 = smith_1;
    if (_e514 > 0f) {
        let _e516 = (*highlight_1);
        let _e517 = distribution;
        let _e519 = smith_1;
        local_50 = ((_e516 * _e517) * (0.5f / _e519));
    } else {
        local_50 = 0f;
    }
    let _e522 = local_50;
    specular = _e522;
    let _e523 = vh_1;
    schlick_1 = pow((1f - _e523), 5f);
    let _e526 = (*base_4);
    let _e529 = specular;
    let _e531 = schlick_1;
    dielectric = mix((_e526 / vec3(3.1415927f)), vec3(_e529), vec3((1f * (0.04f + (0.96f * _e531)))));
    let _e537 = (*base_4);
    let _e538 = schlick_1;
    let _e541 = specular;
    metal = (mix(_e537, vec3<f32>(1f, 1f, 1f), vec3(_e538)) * _e541);
    let _e543 = nl_2;
    let _e545 = dielectric;
    let _e546 = metal;
    let _e547 = (*metallic_3);
    return (mix(_e545, _e546, vec3(_e547)) * (3.1415927f * _e543));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e436 = (*scatter)[0u];
    let _e438 = (*scatter)[1u];
    let _e440 = (*scatter)[2u];
    mostScatter = max(_e436, max(_e438, _e440));
    let _e443 = (*shadow_1);
    let _e446 = mostScatter;
    let _e447 = (*scatter);
    return pow(vec3(max(_e443, 0.00001f)), clamp((vec3(_e446) / max(_e447, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, a2_2: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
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

    let _e454 = (*v_10);
    let _e455 = (*l_6);
    param_252 = (_e454 + _e455);
    let _e457 = (*n_18);
    param_253 = _e457;
    let _e458 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
    h_6 = _e458;
    let _e459 = (*n_18);
    let _e460 = (*l_6);
    let _e463 = (*smoothNormal);
    let _e464 = (*l_6);
    let _e467 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e459, _e460)), vec3(dot(_e463, _e464)), min((_e467 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e471 = facing_1;
    let _e472 = (*scatter_1);
    let _e474 = (*scatter_1);
    wrapLight = clamp(((_e471 + _e472) / (vec3(1f) + _e474)), vec3(0f), vec3(1f));
    let _e481 = wrapLight;
    let _e483 = (*scatter_1);
    let _e487 = (*scatter_1);
    let _e491 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e481, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e483)) * (vec3(2f) + _e487)) / (vec3(2f) + (_e491 * 2f)));
    let _e496 = (*v_10);
    let _e497 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e496, _e497), 0f, 1f)), 5f))));
    let _e505 = (*base_5);
    let _e506 = fresnel;
    let _e509 = wrapDiffuse;
    param_254 = vec3<f32>(0f, 0f, 0f);
    param_255 = 0f;
    let _e511 = (*a2_2);
    param_256 = _e511;
    let _e512 = (*highlight_2);
    param_257 = _e512;
    let _e513 = (*n_18);
    param_258 = _e513;
    let _e514 = (*v_10);
    param_259 = _e514;
    let _e515 = (*l_6);
    param_260 = _e515;
    let _e516 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_254), (&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
    return (((_e505 * (1f - _e506)) * _e509) + _e516);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e434 = (*width_1);
    let _e436 = (*offset_13);
    let _e438 = (*offset_13);
    let _e440 = (*width_1);
    let _e441 = (*width_1);
    return ((0.3989423f / _e434) * exp((((-0.5f * _e436) * _e438) / (_e440 * _e441))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_3: ptr<function, f32>, t_3: ptr<function, vec3<f32>>, v_11: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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

    let _e468 = (*highlight_3);
    (*highlight_3) = (_e468 * 1f);
    let _e470 = (*t_3);
    let _e471 = (*l_7);
    sinL = clamp(dot(_e470, _e471), -1f, 1f);
    let _e474 = (*t_3);
    let _e475 = (*v_11);
    sinV = clamp(dot(_e474, _e475), -1f, 1f);
    let _e478 = sinV;
    let _e480 = sinL;
    cosD = cos((0.5f * abs((asin(_e478) - asin(_e480)))));
    let _e486 = (*l_7);
    let _e487 = sinL;
    let _e488 = (*t_3);
    lAcross = (_e486 - (_e488 * _e487));
    let _e491 = (*v_11);
    let _e492 = sinV;
    let _e493 = (*t_3);
    vAcross = (_e491 - (_e493 * _e492));
    let _e496 = lAcross;
    let _e497 = vAcross;
    let _e499 = lAcross;
    let _e500 = lAcross;
    let _e502 = vAcross;
    let _e503 = vAcross;
    cosPhi = (dot(_e496, _e497) * inverseSqrt(((dot(_e499, _e500) * dot(_e502, _e503)) + 0.000001f)));
    let _e509 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e509)), 0f, 1f));
    let _e514 = (*roughness_6);
    let _e515 = (*roughness_6);
    width_2 = max((_e514 * _e515), 0.03f);
    let _e520 = unnamed.drawFiber[1u];
    scaleLean = _e520;
    let _e521 = sinL;
    let _e522 = sinV;
    sinSum = (_e521 + _e522);
    let _e524 = (*v_11);
    let _e525 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e524, _e525))), 0f, 1f))), 5f);
    let _e533 = (*base_6);
    hairPigment = clamp(_e533, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e535 = (*highlight_3);
    let _e536 = sinSum;
    let _e537 = scaleLean;
    let _e540 = width_2;
    param_261 = _e540;
    param_262 = (_e536 + (2f * _e537));
    let _e541 = strandLobe_u0028_f1_u003b_f1_u003b((&param_261), (&param_262));
    let _e544 = cosHalf;
    let _e546 = grazeWeight;
    light_10 = vec3(((((_e535 * _e541) * 0.25f) * _e544) * (0.0465f + (0.9535f * _e546))));
    let _e551 = cosD;
    let _e553 = cosD;
    bentIndex = ((1.19f / _e551) + (0.36f * _e553));
    let _e556 = cosPhi;
    let _e559 = bentIndex;
    let _e562 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e556)) / _e559)) * _e562);
    let _e564 = cosD;
    let _e565 = h_7;
    let _e566 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e564 * sqrt(clamp((1f - (_e565 * _e566)), 0f, 1f)))), 5f))));
    let _e577 = hairPigment;
    let _e578 = h_7;
    let _e579 = h_7;
    let _e581 = bentIndex;
    let _e582 = bentIndex;
    let _e589 = cosD;
    passOnce = pow(_e577, vec3(((0.5f * sqrt(clamp((1f - ((_e578 * _e579) / (_e581 * _e582))), 0f, 1f))) / _e589)));
    let _e595 = unnamed.drawFiber[0u];
    let _e596 = width_2;
    let _e598 = sinSum;
    let _e599 = scaleLean;
    param_263 = (0.5f * _e596);
    param_264 = (_e598 - _e599);
    let _e601 = strandLobe_u0028_f1_u003b_f1_u003b((&param_263), (&param_264));
    let _e603 = cosPhi;
    let _e608 = passIn;
    let _e610 = passIn;
    let _e612 = passOnce;
    let _e614 = light_10;
    light_10 = (_e614 + (_e612 * ((((_e595 * _e601) * exp(((-3.65f * _e603) - 3.98f))) * _e608) * _e610)));
    let _e616 = cosD;
    edge_4 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e616)), 5f))));
    let _e623 = (*highlight_3);
    let _e624 = width_2;
    let _e626 = sinSum;
    let _e627 = scaleLean;
    param_265 = (2f * _e624);
    param_266 = (_e626 - (4f * _e627));
    let _e630 = strandLobe_u0028_f1_u003b_f1_u003b((&param_265), (&param_266));
    let _e632 = cosPhi;
    let _e637 = edge_4;
    let _e639 = edge_4;
    let _e641 = edge_4;
    let _e644 = hairPigment;
    let _e645 = cosD;
    let _e650 = light_10;
    light_10 = (_e650 + (pow(_e644, vec3((0.8f / _e645))) * (((((_e623 * _e630) * exp(((17f * _e632) - 16.78f))) * _e637) * _e639) * (1f - _e641))));
    let _e652 = vAcross;
    param_267 = _e652;
    let _e653 = (*v_11);
    param_268 = _e653;
    let _e654 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
    facing_2 = _e654;
    let _e655 = facing_2;
    let _e656 = (*l_7);
    wrapLight_1 = clamp(((dot(_e655, _e656) + 1f) * 0.25f), 0f, 1f);
    let _e661 = hairPigment;
    pigmentLuma = max(dot(_e661, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e664 = hairPigment;
    let _e666 = wrapLight_1;
    let _e670 = hairPigment;
    let _e671 = pigmentLuma;
    let _e674 = (*shadow_2);
    let _e679 = light_10;
    light_10 = (_e679 + (((sqrt(_e664) * _e666) / vec3(3.1415927f)) * pow((_e670 / vec3(_e671)), vec3((1f - _e674)))));
    let _e681 = light_10;
    return (max(_e681, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e454 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e454;
    let _e455 = (*p_14);
    let _e460 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e455.xz / vec2(_e460));
    let _e463 = at_13;
    let _e466 = unnamed_1.snowTracks[0i];
    inside_6 = (_e463 - _e466.xy);
    let _e469 = inside_6;
    let _e470 = side_6;
    let _e471 = inside_6;
    border = min(_e469, (vec2(_e470) - _e471));
    let _e476 = border[0u];
    let _e478 = border[1u];
    if (min(_e476, _e478) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e481 = at_13;
    center_2 = floor(_e481);
    let _e483 = at_13;
    let _e484 = center_2;
    f_11 = (_e483 - _e484);
    let _e487 = f_11[0u];
    let _e491 = f_11[0u];
    let _e495 = f_11[0u];
    let _e498 = f_11[0u];
    let _e500 = f_11[0u];
    let _e504 = f_11[0u];
    let _e507 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e487)) * (1f - _e491)), ((0.5f + _e495) - (_e498 * _e500)), ((0.5f * _e504) * _e507));
    let _e511 = f_11[1u];
    let _e515 = f_11[1u];
    let _e519 = f_11[1u];
    let _e522 = f_11[1u];
    let _e524 = f_11[1u];
    let _e528 = f_11[1u];
    let _e531 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e511)) * (1f - _e515)), ((0.5f + _e519) - (_e522 * _e524)), ((0.5f * _e528) * _e531));
    let _e535 = f_11[0u];
    let _e538 = f_11[0u];
    let _e542 = f_11[0u];
    dx = vec3<f32>((_e535 - 1f), (1f - (2f * _e538)), _e542);
    let _e545 = f_11[1u];
    let _e548 = f_11[1u];
    let _e552 = f_11[1u];
    dz = vec3<f32>((_e545 - 1f), (1f - (2f * _e548)), _e552);
    let _e554 = center_2;
    first_3 = (vec2<i32>(_e554) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e558 = z_4;
        if (_e558 < 3i) {
            x_3 = 0i;
            loop {
                let _e560 = x_3;
                if (_e560 < 3i) {
                    let _e562 = first_3;
                    let _e563 = x_3;
                    let _e564 = z_4;
                    let _e567 = side_6;
                    texel_7 = ((_e562 + vec2<i32>(_e563, _e564)) & vec2((i32(_e567) - 1i)));
                    let _e575 = unnamed_1.snowTracks[1i][1u];
                    let _e578 = texel_7[0u];
                    let _e583 = texel_7[1u];
                    let _e585 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e575) + (_e578 >> u32(1i))), _e583), 0i);
                    pair = _e585;
                    let _e587 = texel_7[0u];
                    if ((_e587 & 1i) == 0i) {
                        let _e590 = pair;
                        local_51 = _e590.xy;
                    } else {
                        let _e592 = pair;
                        local_51 = _e592.zw;
                    }
                    let _e594 = local_51;
                    level_4 = _e594;
                    let _e596 = level_4[1u];
                    let _e598 = (*p_14)[1u];
                    if (abs((_e596 - _e598)) > 0.6f) {
                        continue;
                    }
                    let _e603 = level_4[0u];
                    let _e607 = unnamed_1.snowTracks[1i][0u];
                    let _e610 = x_3;
                    let _e612 = dx[_e610];
                    let _e613 = z_4;
                    let _e615 = wz[_e613];
                    let _e617 = x_3;
                    let _e619 = wx[_e617];
                    let _e620 = z_4;
                    let _e622 = dz[_e620];
                    let _e624 = x_3;
                    let _e626 = wx[_e624];
                    let _e627 = z_4;
                    let _e629 = wz[_e627];
                    let _e633 = track;
                    track = (_e633 + (vec3<f32>((_e612 * _e615), (_e619 * _e622), (_e626 * _e629)) * max((_e603 - _e607), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e635 = x_3;
                    x_3 = (_e635 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e637 = z_4;
            z_4 = (_e637 + 1i);
        }
    }
    let _e642 = unnamed_1.snowTracks[0i][2u];
    let _e643 = track;
    let _e646 = (_e643.xy / vec2(_e642));
    track[0u] = _e646.x;
    track[1u] = _e646.y;
    let _e651 = track;
    let _e652 = side_6;
    let _e655 = border[0u];
    let _e657 = border[1u];
    return (_e651 * smoothstep(2f, (0.1f * _e652), min(_e655, _e657)));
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
        let _e448 = layer_5;
        if (_e448 < 2i) {
            let _e450 = (*xz);
            let _e452 = layer_5;
            let _e455 = layer_5;
            p_15 = ((_e450 * 3.1f) + vec2<f32>((f32(_e452) * 17.3f), (f32(_e455) * 7.9f)));
            let _e460 = p_15;
            cell_3 = floor(_e460);
            let _e462 = cell_3;
            let _e463 = layer_5;
            param_269 = (_e462 + vec2((f32(_e463) * 31f)));
            let _e468 = hash21_u0028_vf2_u003b((&param_269));
            seed = _e468;
            let _e469 = cell_3;
            let _e472 = seed;
            let _e473 = cell_3;
            param_270 = (_e473 + vec2(5.7f));
            let _e476 = hash21_u0028_vf2_u003b((&param_270));
            center_3 = ((_e469 + vec2(0.25f)) + (vec2<f32>(_e472, _e476) * 0.5f));
            let _e480 = (*time);
            let _e482 = seed;
            age = fract(((_e480 * 1.1f) + (_e482 * 7.3f)));
            let _e486 = p_15;
            let _e487 = center_3;
            d_25 = (_e486 - _e487);
            let _e489 = d_25;
            r_4 = length(_e489);
            let _e491 = r_4;
            let _e492 = age;
            ring = (_e491 - (_e492 * 0.45f));
            let _e495 = ring;
            let _e498 = ring;
            let _e500 = ring;
            let _e505 = age;
            wave = ((sin((_e495 * 42f)) * exp(((-(_e498) * _e500) * 160f))) * (1f - _e505));
            let _e508 = r_4;
            if (_e508 > 0.0001f) {
                let _e510 = d_25;
                let _e511 = r_4;
                let _e514 = wave;
                local_52 = ((_e510 / vec2(_e511)) * _e514);
            } else {
                local_52 = vec2<f32>(0f, 0f);
            }
            let _e516 = local_52;
            let _e517 = slope_2;
            slope_2 = (_e517 + _e516);
            continue;
        } else {
            break;
        }
        continuing {
            let _e519 = layer_5;
            layer_5 = (_e519 + 1i);
        }
    }
    let _e521 = slope_2;
    return (_e521 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_7: ptr<function, f32>, ao_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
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

    let _e471 = world_1;
    param_271 = _e471;
    let _e472 = shelterCover_u0028_vf3_u003b((&param_271));
    boxes = _e472;
    let _e473 = boxes;
    cover_3 = _e473;
    let _e477 = unnamed_1.weatherData[0i][0u];
    let _e481 = unnamed_1.weatherData[1i][0u];
    let _e486 = unnamed_1.weatherData[0i][1u];
    let _e491 = unnamed_1.weatherData[20i][3u];
    if ((((_e477 + _e481) + _e486) + _e491) > 0f) {
        let _e494 = boxes;
        let _e495 = world_1;
        param_272 = _e495;
        let _e496 = (*geometric);
        param_273 = _e496;
        param_274 = 0i;
        let _e497 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_272), (&param_273), (&param_274));
        cover_3 = max(_e494, _e497);
    }
    let _e502 = unnamed_1.weatherData[0i][0u];
    let _e506 = unnamed_1.weatherData[1i][0u];
    let _e507 = cover_3;
    wet = (mix(_e502, _e506, _e507) * 1f);
    let _e511 = (*geometric)[1u];
    up_1 = clamp(_e511, 0f, 1f);
    let _e513 = up_1;
    level_5 = smoothstep(0.35f, 0.8f, _e513);
    let _e515 = level_5;
    level_5 = (_e515 * 1f);
    snow = 0f;
    let _e517 = level_5;
    let _e518 = (_e517 > 0f);
    phi_3754_ = _e518;
    if _e518 {
        let _e522 = unnamed_1.weatherData[0i][2u];
        let _e526 = unnamed_1.weatherData[1i][1u];
        phi_3754_ = ((_e522 + _e526) > 0f);
    }
    let _e530 = phi_3754_;
    if _e530 {
        let _e534 = unnamed_1.weatherData[0i][2u];
        let _e538 = unnamed_1.weatherData[1i][1u];
        let _e539 = boxes;
        let _e540 = world_1;
        param_275 = _e540;
        let _e541 = (*geometric);
        param_276 = _e541;
        param_277 = 1i;
        let _e542 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_275), (&param_276), (&param_277));
        snow = mix(_e534, _e538, max(_e539, _e542));
    }
    if true {
        let _e548 = unnamed_1.weatherData[0i][1u];
        let _e549 = cover_3;
        local_53 = (_e548 * (1f - _e549));
    } else {
        local_53 = 0f;
    }
    let _e552 = local_53;
    puddles = _e552;
    let _e556 = unnamed_1.weatherData[20i][3u];
    let _e557 = cover_3;
    rings = (_e556 * (1f - _e557));
    let _e560 = wet;
    let _e561 = snow;
    let _e563 = puddles;
    if (max(max(_e560, _e561), _e563) <= 0f) {
        return;
    }
    let _e566 = world_1;
    let _e571 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e566.xz / vec2(max(_e571, 0.001f)));
    let _e575 = xz_1;
    param_278 = _e575;
    let _e576 = noise2_u0028_vf2_u003b((&param_278));
    let _e578 = xz_1;
    param_279 = ((_e578 * 2.7f) + vec2(3.1f));
    let _e582 = noise2_u0028_vf2_u003b((&param_279));
    let _e585 = xz_1;
    param_280 = ((_e585 * 7.3f) + vec2(1.7f));
    let _e589 = noise2_u0028_vf2_u003b((&param_280));
    pattern = (((0.62f * _e576) + (0.26f * _e582)) + (0.12f * _e589));
    let _e592 = wet;
    if (_e592 > 0f) {
        let _e594 = wet;
        let _e595 = up_1;
        let _e599 = pattern;
        w_2 = ((_e594 * (0.45f + (0.55f * _e595))) * (0.85f + (0.3f * _e599)));
        let _e603 = w_2;
        w_2 = clamp(_e603, 0f, 1f);
        let _e605 = w_2;
        let _e607 = (*metallic_4);
        let _e611 = (*base_7);
        (*base_7) = (_e611 * (1f - ((0.5f * _e605) * (1f - _e607))));
        let _e613 = (*roughness_7);
        let _e614 = (*roughness_7);
        let _e616 = w_2;
        (*roughness_7) = mix(_e613, min(_e614, 0.12f), _e616);
    }
    let _e618 = puddles;
    let _e620 = up_1;
    if ((_e618 > 0f) && (_e620 > 0.9f)) {
        let _e623 = puddles;
        let _e626 = puddles;
        let _e629 = pattern;
        let _e632 = up_1;
        water = ((smoothstep(((1f - _e623) - 0.04f), ((1f - _e626) + 0.04f), (1f - _e629)) * smoothstep(0.9f, 0.97f, _e632)) * 1f);
        let _e636 = water;
        let _e638 = (*metallic_4);
        let _e642 = (*base_7);
        (*base_7) = (_e642 * (1f - ((0.35f * _e636) * (1f - _e638))));
        let _e644 = (*metallic_4);
        let _e645 = water;
        (*metallic_4) = mix(_e644, 0f, _e645);
        let _e647 = (*roughness_7);
        let _e648 = water;
        (*roughness_7) = mix(_e647, 0.02f, _e648);
        let _e650 = (*ao_2);
        let _e651 = water;
        (*ao_2) = mix(_e650, 1f, _e651);
        let _e653 = rings;
        if (_e653 > 0f) {
            let _e655 = rings;
            let _e656 = world_1;
            param_281 = _e656.xz;
            let _e660 = unnamed.camera[3u];
            param_282 = _e660;
            let _e661 = ripples_u0028_vf2_u003b_f1_u003b((&param_281), (&param_282));
            local_54 = (_e661 * _e655);
        } else {
            local_54 = vec2<f32>(0f, 0f);
        }
        let _e663 = local_54;
        slope_3 = _e663;
        let _e664 = (*n_19);
        let _e666 = slope_3[0u];
        let _e669 = slope_3[1u];
        let _e673 = water;
        (*n_19) = normalize(mix(_e664, normalize(vec3<f32>(-(_e666), 1f, -(_e669))), vec3(_e673)));
    }
    let _e677 = snow;
    if (_e677 > 0f) {
        let _e682 = unnamed_1.snowTracks[1i][3u];
        if (_e682 > 0.5f) {
            let _e684 = world_1;
            param_283 = _e684;
            let _e685 = snowTrack_u0028_vf3_u003b((&param_283));
            local_55 = _e685;
        } else {
            local_55 = vec3<f32>(0f, 0f, 0f);
        }
        let _e686 = local_55;
        track_1 = _e686;
        let _e687 = snow;
        let _e691 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e687 * _e691);
        let _e694 = track_1[2u];
        let _e697 = snow;
        snow = (_e697 * (1f - smoothstep(0.75f, 1f, _e694)));
        let _e699 = level_5;
        let _e700 = snow;
        let _e703 = snow;
        let _e706 = pattern;
        let _e709 = world_1;
        param_284 = (_e709.xz * 9.1f);
        let _e712 = noise2_u0028_vf2_u003b((&param_284));
        lying = ((_e699 * smoothstep(((1f - _e700) - 0.1f), ((1f - _e703) + 0.1f), ((1f - (0.5f * _e706)) - (0.5f * _e712)))) * 1f);
        let _e718 = lying;
        snowCover = _e718;
        let _e719 = (*base_7);
        let _e721 = track_1[2u];
        let _e725 = lying;
        (*base_7) = mix(_e719, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e721))), vec3(_e725));
        let _e728 = (*metallic_4);
        let _e729 = lying;
        (*metallic_4) = mix(_e728, 0f, _e729);
        let _e731 = (*roughness_7);
        let _e732 = lying;
        (*roughness_7) = mix(_e731, 0.7f, _e732);
        let _e734 = (*ao_2);
        let _e735 = lying;
        let _e738 = track_1[2u];
        let _e740 = level_5;
        (*ao_2) = (mix(_e734, 1f, _e735) * (1f - ((0.45f * _e738) * _e740)));
        let _e744 = (*n_19);
        let _e745 = (*geometric);
        let _e746 = lying;
        let _e749 = level_5;
        let _e750 = thickness_1;
        let _e753 = track_1[0u];
        let _e755 = track_1[1u];
        (*n_19) = normalize((mix(_e744, _e745, vec3(_e746)) + (vec3<f32>(_e753, 0f, _e755) * (_e749 * _e750))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;

    let _e439 = coord_1;
    let _e440 = dpdx(_e439);
    uvX = _e440;
    let _e441 = coord_1;
    let _e442 = dpdy(_e441);
    uvY = _e442;
    let _e444 = uvX[0u];
    let _e446 = uvY[1u];
    let _e449 = uvX[1u];
    let _e451 = uvY[0u];
    det_1 = ((_e444 * _e446) - (_e449 * _e451));
    let _e454 = (*dpdy_4);
    let _e456 = uvX[0u];
    let _e458 = (*dpdx_4);
    let _e460 = uvY[0u];
    let _e463 = det_1;
    param_285 = (((_e454 * _e456) - (_e458 * _e460)) * select(1f, -1f, (_e463 < 0f)));
    param_286 = vec3<f32>(0f, 1f, 0f);
    let _e467 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_285), (&param_286));
    return _e467;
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

    let _e447 = world_1;
    let _e448 = dpdx(_e447);
    dx_1 = _e448;
    let _e449 = world_1;
    let _e450 = dpdy(_e449);
    dy = _e450;
    let _e451 = coord_1;
    let _e452 = dpdx(_e451);
    uvX_1 = _e452;
    let _e453 = coord_1;
    let _e454 = dpdy(_e453);
    uvY_1 = _e454;
    let _e456 = uvX_1[0u];
    let _e458 = uvY_1[1u];
    let _e461 = uvX_1[1u];
    let _e463 = uvY_1[0u];
    det_2 = ((_e456 * _e458) - (_e461 * _e463));
    let _e466 = det_2;
    let _e467 = det_2;
    let _e469 = uvX_1;
    let _e470 = uvX_1;
    let _e473 = uvY_1;
    let _e474 = uvY_1;
    if ((_e466 * _e467) <= ((0.0000000001f * dot(_e469, _e470)) * dot(_e473, _e474))) {
        let _e478 = (*n_20);
        return _e478;
    }
    let _e479 = dx_1;
    let _e481 = uvY_1[1u];
    let _e483 = dy;
    let _e485 = uvX_1[1u];
    let _e488 = det_2;
    du = (((_e479 * _e481) - (_e483 * _e485)) * sign(_e488));
    let _e491 = dy;
    let _e493 = uvX_1[0u];
    let _e495 = dx_1;
    let _e497 = uvY_1[0u];
    let _e500 = det_2;
    dv = (((_e491 * _e493) - (_e495 * _e497)) * sign(_e500));
    let _e503 = du;
    let _e504 = (*n_20);
    let _e505 = (*n_20);
    let _e506 = du;
    tangent = (_e503 - (_e504 * dot(_e505, _e506)));
    let _e510 = tangent;
    let _e511 = tangent;
    let _e513 = du;
    let _e514 = du;
    if (dot(_e510, _e511) <= (0.0000000001f * dot(_e513, _e514))) {
        let _e518 = (*n_20);
        return _e518;
    }
    let _e519 = tangent;
    tangent = normalize(_e519);
    let _e521 = (*n_20);
    let _e522 = tangent;
    bitangent = cross(_e521, _e522);
    let _e524 = bitangent;
    let _e525 = dv;
    handedness = dot(_e524, _e525);
    let _e527 = handedness;
    let _e528 = handedness;
    let _e530 = dv;
    let _e531 = dv;
    if ((_e527 * _e528) <= (0.0000000001f * dot(_e530, _e531))) {
        let _e535 = (*n_20);
        return _e535;
    }
    let _e536 = (*sampleRGB);
    local_56 = ((_e536 * 2f) - vec3(1f));
    let _e542 = unnamed.emissionNormal[3u];
    let _e543 = local_56;
    let _e545 = (_e543.xy * _e542);
    local_56[0u] = _e545.x;
    local_56[1u] = _e545.y;
    let _e550 = tangent;
    let _e552 = local_56[0u];
    let _e554 = bitangent;
    let _e555 = handedness;
    let _e559 = local_56[1u];
    let _e562 = (*n_20);
    let _e564 = local_56[2u];
    param_287 = (((_e550 * _e552) + ((_e554 * sign(_e555)) * _e559)) + (_e562 * _e564));
    let _e567 = (*n_20);
    param_288 = _e567;
    let _e568 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_287), (&param_288));
    return _e568;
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
    var filterGloss: bool;
    var minAlphaSquared: f32;
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_57: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_8: f32;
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
    var alpha: f32;
    var a2_3: f32;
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
    var phi_9377_: bool;
    var phi_9447_: bool;
    var phi_9602_: bool;
    var phi_9610_: bool;
    var phi_9622_: bool;
    var phi_9637_: bool;
    var phi_10124_: bool;

    let _e677 = unnamed.baseFactor;
    let _e678 = albedo_1;
    base_8 = (_e677 * _e678);
    let _e681 = unnamed.emissionNormal;
    emission = _e681.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e683 = surfaceNormal_1;
    param_289 = _e683;
    param_290 = vec3<f32>(0f, 1f, 0f);
    let _e684 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_289), (&param_290));
    n_21 = _e684;
    let _e685 = world_1;
    let _e686 = dpdx(_e685);
    dpdx_5 = _e686;
    let _e687 = world_1;
    let _e688 = dpdy(_e687);
    dpdy_5 = _e688;
    let _e690 = gl_FragCoord_1[2u];
    let _e691 = dpdx(_e690);
    let _e693 = gl_FragCoord_1[2u];
    let _e694 = dpdy(_e693);
    depthSlope_2 = vec2<f32>(_e691, _e694);
    let _e697 = metalRoughOcclusion[3u];
    if (_e697 > 0.5f) {
        let _e699 = mapRegion;
        tile_3 = (_e699.zw * 0.5f);
        let _e702 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e702)));
        let _e707 = mapRegion;
        let _e709 = coord_1;
        let _e710 = tile_3;
        let _e712 = edge_5;
        let _e713 = edge_5;
        let _e714 = tile_3;
        let _e715 = edge_5;
        uv_10 = (_e707.xy + clamp((_e709 * _e710), _e712, max(_e713, (_e714 - _e715))));
        let _e720 = uv_10;
        let _e721 = textureSample(atlasTexture, atlasSampler, _e720);
        colorMap = _e721;
        let _e722 = colorMap;
        param_291 = _e722.xyz;
        let _e724 = srgbToLinear_u0028_vf3_u003b((&param_291));
        let _e726 = colorMap[3u];
        let _e731 = base_8;
        base_8 = (_e731 * vec4<f32>(_e724.x, _e724.y, _e724.z, _e726));
        let _e733 = uv_10;
        let _e735 = tile_3[0u];
        let _e738 = textureSample(atlasTexture, atlasSampler, (_e733 + vec2<f32>(_e735, 0f)));
        let _e739 = n_21;
        param_292 = _e739;
        param_293 = _e738.xyz;
        let _e741 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_292), (&param_293));
        n_21 = _e741;
        let _e742 = uv_10;
        let _e744 = tile_3[1u];
        let _e747 = textureSample(atlasTexture, atlasSampler, (_e742 + vec2<f32>(0f, _e744)));
        orm = _e747.xyz;
        let _e749 = uv_10;
        let _e750 = tile_3;
        let _e752 = textureSample(atlasTexture, atlasSampler, (_e749 + _e750));
        param_294 = _e752.xyz;
        let _e754 = srgbToLinear_u0028_vf3_u003b((&param_294));
        let _e755 = emission;
        emission = (_e755 * _e754);
    }
    let _e760 = unnamed_1.skyLight[0i][3u];
    filterGloss = (_e760 > 0.5f);
    if NO_SPECULAR_ANTIALIASING {
        filterGloss = false;
    }
    minAlphaSquared = 0f;
    let _e762 = filterGloss;
    if _e762 {
        let _e763 = n_21;
        let _e764 = dpdx(_e763);
        dx_2 = _e764;
        let _e765 = n_21;
        let _e766 = dpdy(_e765);
        dy_1 = _e766;
        let _e767 = dx_2;
        let _e768 = dx_2;
        let _e770 = dy_1;
        let _e771 = dy_1;
        minAlphaSquared = min(0.04f, (0.125f * (dot(_e767, _e768) + dot(_e770, _e771))));
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e778 = unnamed.drawFiber[3u];
    isStrand = (_e778 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e780 = isStrand;
    if _e780 {
        let _e783 = unnamed.drawFiber[3u];
        if (_e783 > 1.5f) {
            let _e785 = surfaceNormal_1;
            param_295 = _e785;
            param_296 = vec3<f32>(0f, 1f, 0f);
            let _e786 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_295), (&param_296));
            local_57 = _e786;
        } else {
            let _e787 = dpdx_5;
            param_297 = _e787;
            let _e788 = dpdy_5;
            param_298 = _e788;
            let _e789 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_297), (&param_298));
            local_57 = _e789;
        }
        let _e790 = local_57;
        strand = _e790;
    }
    let _e792 = unnamed.drawScatter;
    scatter_2 = _e792.xyz;
    let _e795 = metalRoughOcclusion[0u];
    let _e797 = orm[2u];
    metallic_5 = clamp((_e795 * _e797), 0f, 1f);
    let _e801 = metalRoughOcclusion[1u];
    let _e803 = orm[1u];
    roughness_8 = clamp((_e801 * _e803), 0.045f, 1f);
    let _e807 = orm[0u];
    let _e809 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e807, _e809);
    let _e812 = unnamed.drawThin;
    thin = _e812.xyz;
    let _e817 = unnamed_1.weatherData[1i][3u];
    let _e818 = (_e817 > 0f);
    phi_9377_ = _e818;
    if !(_e818) {
        let _e822 = unnamed_1.weatherData[0i];
        let _e825 = unnamed_1.weatherData[0i];
        let _e830 = unnamed_1.weatherData[1i][0u];
        let _e835 = unnamed_1.weatherData[1i][1u];
        phi_9377_ = (((dot(_e822, _e825) + _e830) + _e835) > 0f);
    }
    let _e839 = phi_9377_;
    weather = _e839;
    if NO_WEATHER {
        weather = false;
    }
    let _e840 = weather;
    if _e840 {
        let _e841 = base_8;
        b_6 = _e841.xyz;
        let _e843 = surfaceNormal_1;
        param_299 = _e843;
        param_300 = vec3<f32>(0f, 1f, 0f);
        let _e844 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
        let _e845 = b_6;
        param_301 = _e845;
        let _e846 = metallic_5;
        param_302 = _e846;
        let _e847 = roughness_8;
        param_303 = _e847;
        let _e848 = ao_3;
        param_304 = _e848;
        let _e849 = n_21;
        param_305 = _e849;
        param_306 = _e844;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_301), (&param_302), (&param_303), (&param_304), (&param_305), (&param_306));
        let _e850 = param_301;
        b_6 = _e850;
        let _e851 = param_302;
        metallic_5 = _e851;
        let _e852 = param_303;
        roughness_8 = _e852;
        let _e853 = param_304;
        ao_3 = _e853;
        let _e854 = param_305;
        n_21 = _e854;
        let _e855 = b_6;
        base_8[0u] = _e855.x;
        base_8[1u] = _e855.y;
        base_8[2u] = _e855.z;
    }
    let _e862 = roughness_8;
    let _e863 = roughness_8;
    alpha = (_e862 * _e863);
    let _e865 = alpha;
    let _e866 = alpha;
    a2_3 = (_e865 * _e866);
    let _e868 = filterGloss;
    if _e868 {
        let _e869 = a2_3;
        let _e870 = minAlphaSquared;
        a2_3 = max(_e869, _e870);
    }
    let _e872 = base_8;
    shadedBase = _e872.xyz;
    let _e874 = metallic_5;
    let _e876 = snowCover;
    let _e879 = scatter_2;
    scatter_2 = (_e879 * ((1f - _e874) * (1f - _e876)));
    let _e883 = unnamed.drawScatter[3u];
    let _e884 = (_e883 > 0f);
    phi_9447_ = _e884;
    if _e884 {
        let _e885 = scatter_2;
        phi_9447_ = any((_e885 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e889 = phi_9447_;
    isSoft = _e889;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e890 = surfaceNormal_1;
    param_307 = _e890;
    let _e891 = n_21;
    param_308 = _e891;
    let _e892 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
    smoothNormal_1 = _e892;
    let _e893 = snowCover;
    if (_e893 > 0.5f) {
        isStrand = false;
    }
    let _e895 = isSoft;
    if _e895 {
        let _e898 = unnamed.drawScatter[3u];
        lightDepth = _e898;
        let _e899 = smoothNormal_1;
        let _e902 = unnamed.drawScatter[3u];
        shadowOffset = (_e899 * _e902);
        let _e905 = unnamed.sun;
        param_309 = _e905.xyz;
        param_310 = vec3<f32>(0f, 0f, 0f);
        let _e907 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_309), (&param_310));
        toSun = _e907;
        let _e908 = smoothNormal_1;
        let _e909 = toSun;
        slant_2 = dot(_e908, _e909);
        let _e911 = slant_2;
        let _e912 = slant_2;
        let _e913 = slant_2;
        lean = (_e911 / ((_e912 * _e913) + 0.03f));
        let _e917 = toSun;
        let _e918 = dpdx_5;
        let _e919 = toSun;
        let _e922 = dpdx_5;
        dpdx_5 = (_e922 - (_e917 * dot(_e918, _e919)));
        let _e924 = toSun;
        let _e925 = dpdy_5;
        let _e926 = toSun;
        let _e929 = dpdy_5;
        dpdy_5 = (_e929 - (_e924 * dot(_e925, _e926)));
        let _e931 = toSun;
        let _e932 = dpdx_5;
        let _e933 = smoothNormal_1;
        let _e936 = lean;
        let _e938 = dpdx_5;
        dpdx_5 = (_e938 - ((_e931 * dot(_e932, _e933)) * _e936));
        let _e940 = toSun;
        let _e941 = dpdy_5;
        let _e942 = smoothNormal_1;
        let _e945 = lean;
        let _e947 = dpdy_5;
        dpdy_5 = (_e947 - ((_e940 * dot(_e941, _e942)) * _e945));
    }
    let _e949 = isStrand;
    if _e949 {
        isSoft = false;
        let _e952 = unnamed.drawFiber[2u];
        lightDepth = _e952;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e953 = metallic_5;
    let _e955 = snowCover;
    let _e958 = thin;
    thin = (_e958 * ((1f - _e953) * (1f - _e955)));
    let _e960 = thin;
    translucent = any((_e960 > vec3<f32>(0f, 0f, 0f)));
    let _e963 = shadedBase;
    let _e964 = thin;
    let _e969 = shadedBase;
    shadedBase = (_e969 / max(vec3<f32>(1f, 1f, 1f), (_e963 * (vec3(1f) + _e964))));
    let _e971 = shadedBase;
    let _e972 = thin;
    farBase = (_e971 * _e972);
    let _e975 = unnamed.camera;
    let _e977 = world_1;
    param_311 = (_e975.xyz - _e977);
    let _e979 = n_21;
    param_312 = _e979;
    let _e980 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_311), (&param_312));
    v_12 = _e980;
    let _e982 = unnamed.sun;
    param_313 = _e982.xyz;
    param_314 = vec3<f32>(0f, 0f, 0f);
    let _e984 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_313), (&param_314));
    l_8 = _e984;
    let _e985 = isStrand;
    if _e985 {
        let _e988 = unnamed.drawFiber[3u];
        if (_e988 > 1.5f) {
            let _e990 = strand;
            let _e991 = v_12;
            param_315 = (_e990 + (_e991 * 0.5f));
            let _e994 = strand;
            param_316 = _e994;
            let _e995 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_315), (&param_316));
            local_58 = _e995;
        } else {
            let _e996 = v_12;
            let _e997 = strand;
            let _e998 = v_12;
            let _e999 = strand;
            param_317 = (_e996 - (_e997 * dot(_e998, _e999)));
            let _e1003 = n_21;
            param_318 = _e1003;
            let _e1004 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_317), (&param_318));
            local_58 = _e1004;
        }
        let _e1005 = local_58;
        n_21 = _e1005;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9602_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e1009 = unnamed_1.cascadeView[3u];
        phi_9602_ = (_e1009 < 0.5f);
    }
    let _e1012 = phi_9602_;
    phi_9610_ = _e1012;
    if !(_e1012) {
        let _e1014 = n_21;
        let _e1015 = l_8;
        phi_9610_ = (dot(_e1014, _e1015) > 0f);
    }
    let _e1019 = phi_9610_;
    let _e1020 = translucent;
    let _e1022 = isSoft;
    let _e1024 = isStrand;
    let _e1025 = (((_e1019 || _e1020) || _e1022) || _e1024);
    phi_9622_ = _e1025;
    if !(_e1025) {
        let _e1027 = debugView_u0028_();
        phi_9622_ = (_e1027 == 9i);
    }
    let _e1030 = phi_9622_;
    if _e1030 {
        let _e1031 = surfaceNormal_1;
        param_319 = _e1031;
        let _e1032 = n_21;
        param_320 = _e1032;
        let _e1033 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_319), (&param_320));
        let _e1034 = translucent;
        phi_9637_ = _e1034;
        if _e1034 {
            let _e1035 = n_21;
            let _e1036 = l_8;
            phi_9637_ = (dot(_e1035, _e1036) < 0f);
        }
        let _e1040 = phi_9637_;
        if _e1040 {
            let _e1043 = unnamed.drawThin[3u];
            local_59 = _e1043;
        } else {
            local_59 = 0f;
        }
        param_321 = _e1033;
        let _e1044 = dpdx_5;
        param_322 = _e1044;
        let _e1045 = dpdy_5;
        param_323 = _e1045;
        let _e1046 = depthSlope_2;
        param_324 = _e1046;
        let _e1047 = local_59;
        param_325 = _e1047;
        let _e1048 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325));
        shadow_3 = _e1048;
        let _e1049 = shadow_3;
        if (_e1049 > 0f) {
            let _e1051 = isStrand;
            if _e1051 {
                let _e1052 = shadedBase;
                param_326 = _e1052;
                let _e1053 = roughness_8;
                param_327 = _e1053;
                param_328 = 1f;
                let _e1054 = strand;
                param_329 = _e1054;
                let _e1055 = v_12;
                param_330 = _e1055;
                let _e1056 = l_8;
                param_331 = _e1056;
                let _e1057 = shadow_3;
                param_332 = _e1057;
                let _e1058 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                direct_1 = _e1058;
            } else {
                let _e1059 = isSoft;
                if _e1059 {
                    let _e1060 = shadedBase;
                    param_333 = _e1060;
                    let _e1061 = a2_3;
                    param_334 = _e1061;
                    param_335 = 1f;
                    let _e1062 = scatter_2;
                    param_336 = _e1062;
                    let _e1063 = n_21;
                    param_337 = _e1063;
                    let _e1064 = smoothNormal_1;
                    param_338 = _e1064;
                    let _e1065 = v_12;
                    param_339 = _e1065;
                    let _e1066 = l_8;
                    param_340 = _e1066;
                    let _e1067 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340));
                    let _e1068 = shadow_3;
                    param_341 = _e1068;
                    let _e1069 = scatter_2;
                    param_342 = _e1069;
                    let _e1070 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_341), (&param_342));
                    let _e1071 = shadow_3;
                    direct_1 = (_e1067 * (_e1070 / vec3(_e1071)));
                } else {
                    let _e1075 = shadedBase;
                    param_343 = _e1075;
                    let _e1076 = metallic_5;
                    param_344 = _e1076;
                    let _e1077 = a2_3;
                    param_345 = _e1077;
                    param_346 = 1f;
                    let _e1078 = n_21;
                    param_347 = _e1078;
                    let _e1079 = v_12;
                    param_348 = _e1079;
                    let _e1080 = l_8;
                    param_349 = _e1080;
                    let _e1081 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349));
                    direct_1 = _e1081;
                }
            }
            let _e1082 = translucent;
            if _e1082 {
                let _e1083 = farBase;
                let _e1084 = n_21;
                let _e1085 = l_8;
                let _e1091 = direct_1;
                direct_1 = (_e1091 + (_e1083 * (0.96f * max(-(dot(_e1084, _e1085)), 0f))));
            }
            let _e1095 = unnamed_1.skyLight[0i];
            let _e1097 = shadow_3;
            let _e1099 = direct_1;
            direct_1 = (_e1099 * (_e1095.xyz * _e1097));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1104 = unnamed_1.localLights[0i][0u];
    clustered = (_e1104 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1106 = clustered;
    if _e1106 {
        let _e1109 = unnamed_1.localLights[1i];
        grid_3 = _e1109;
        let _e1112 = unnamed_1.localLights[2i];
        slices = _e1112;
        let _e1113 = screenPosition;
        let _e1116 = screenPosition[2u];
        ndc_7 = (_e1113.xy / vec2(_e1116));
        let _e1119 = ndc_7;
        let _e1123 = grid_3;
        let _e1127 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1119 * 0.5f) + vec2(0.5f)) * _e1123.xy)), vec2<f32>(0f, 0f), (_e1127.xy - vec2(1f))));
        let _e1133 = world_1;
        let _e1135 = unnamed.camera;
        range_3 = length((_e1133 - _e1135.xyz));
        let _e1139 = range_3;
        let _e1141 = slices[0u];
        if (_e1139 <= _e1141) {
            local_60 = 0i;
        } else {
            let _e1143 = range_3;
            let _e1145 = slices[0u];
            let _e1149 = slices[1u];
            local_60 = i32(floor((log((_e1143 / _e1145)) * _e1149)));
        }
        let _e1153 = local_60;
        slice = _e1153;
        let _e1154 = slice;
        let _e1156 = grid_3[2u];
        if (_e1154 < i32(_e1156)) {
            let _e1159 = slice;
            let _e1161 = grid_3[1u];
            let _e1165 = tile_4[1u];
            let _e1168 = grid_3[0u];
            let _e1172 = tile_4[0u];
            cluster = ((((_e1159 * i32(_e1161)) + _e1165) * i32(_e1168)) + _e1172);
            let _e1175 = grid_3[3u];
            let _e1177 = cluster;
            param_350 = (i32(_e1175) + (_e1177 / 2i));
            let _e1180 = lightTexel_u0028_i1_u003b((&param_350));
            ranges = _e1180;
            let _e1181 = cluster;
            if ((_e1181 & 1i) == 0i) {
                let _e1184 = ranges;
                local_61 = _e1184.xy;
            } else {
                let _e1186 = ranges;
                local_61 = _e1186.zw;
            }
            let _e1188 = local_61;
            entry = _e1188;
            let _e1190 = entry[0u];
            first_4 = i32(_e1190);
            let _e1193 = entry[1u];
            count_6 = i32(_e1193);
        }
    }
    k_6 = 0i;
    loop {
        let _e1195 = k_6;
        let _e1196 = count_6;
        if (_e1195 < _e1196) {
            let _e1198 = first_4;
            let _e1199 = k_6;
            item = (_e1198 + _e1199);
            let _e1204 = unnamed_1.localLights[2i][2u];
            let _e1206 = item;
            param_351 = (i32(_e1204) + (_e1206 / 4i));
            let _e1209 = lightTexel_u0028_i1_u003b((&param_351));
            let _e1210 = item;
            let _e1211 = (_e1210 & 3i);
            i_10 = i32(select(select(select(_e1209[0i], _e1209[1i], (1i == _e1211)), _e1209[2i], (2i == _e1211)), _e1209[3i], (3i == _e1211)));
            let _e1227 = i_10;
            offset_14 = (4i * _e1227);
            let _e1229 = offset_14;
            param_352 = _e1229;
            let _e1230 = lightTexel_u0028_i1_u003b((&param_352));
            source = _e1230;
            let _e1231 = offset_14;
            param_353 = (_e1231 + 1i);
            let _e1233 = lightTexel_u0028_i1_u003b((&param_353));
            intensity_1 = _e1233;
            let _e1234 = intensity_1;
            if !(any((_e1234.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1239 = source;
            let _e1241 = world_1;
            delta_1 = (_e1239.xyz - _e1241);
            let _e1243 = delta_1;
            let _e1244 = delta_1;
            d2_ = dot(_e1243, _e1244);
            let _e1247 = source[3u];
            let _e1249 = source[3u];
            r2_ = (_e1247 * _e1249);
            let _e1251 = d2_;
            let _e1253 = d2_;
            let _e1254 = r2_;
            if ((_e1251 <= 0.00000000000000000001f) || (_e1253 >= _e1254)) {
                continue;
            }
            let _e1257 = delta_1;
            let _e1258 = d2_;
            toward = (_e1257 * inverseSqrt(_e1258));
            let _e1262 = intensity_1[3u];
            spot_3 = (_e1262 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1265 = intensity_1[3u];
            if (abs((_e1265 - 0.5f)) > 1f) {
                let _e1272 = unnamed_1.localLights[1i][3u];
                let _e1274 = i_10;
                let _e1278 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1272) + (3i * (_e1274 - i32(_e1278))));
                let _e1283 = moreAt;
                param_354 = _e1283;
                let _e1284 = lightTexel_u0028_i1_u003b((&param_354));
                lampMore = _e1284;
                let _e1286 = lampMore[0u];
                let _e1290 = unnamed.drawLayers[0u];
                if ((i32(_e1286) & i32(_e1290)) == 0i) {
                    continue;
                }
                let _e1295 = lampMore[2u];
                isArea = (_e1295 > 0f);
                let _e1297 = isArea;
                if _e1297 {
                    spot_3 = false;
                    let _e1298 = moreAt;
                    param_355 = (_e1298 + 1i);
                    let _e1300 = lightTexel_u0028_i1_u003b((&param_355));
                    areaSide_2 = _e1300;
                    let _e1301 = moreAt;
                    param_356 = (_e1301 + 2i);
                    let _e1303 = lightTexel_u0028_i1_u003b((&param_356));
                    areaRise_2 = _e1303;
                }
            }
            let _e1304 = translucent;
            let _e1305 = isSoft;
            let _e1307 = isStrand;
            litThrough = ((_e1304 || _e1305) || _e1307);
            let _e1309 = n_21;
            let _e1310 = toward;
            let _e1313 = litThrough;
            let _e1316 = isArea;
            if (((dot(_e1309, _e1310) <= 0f) && !(_e1313)) && !(_e1316)) {
                continue;
            }
            let _e1319 = d2_;
            let _e1320 = r2_;
            ratio = (_e1319 / _e1320);
            let _e1322 = ratio;
            let _e1323 = ratio;
            cutoff = max(0f, (1f - (_e1322 * _e1323)));
            let _e1327 = cutoff;
            let _e1328 = cutoff;
            let _e1330 = d2_;
            attenuation = ((_e1327 * _e1328) / max(_e1330, 0.0001f));
            let _e1334 = lampMore[1u];
            if (_e1334 != 0f) {
                let _e1336 = d2_;
                let _e1339 = lampMore[1u];
                let _e1341 = attenuation;
                attenuation = (_e1341 * pow(max(_e1336, 0.0001f), _e1339));
            }
            let _e1343 = offset_14;
            param_357 = (_e1343 + 2i);
            let _e1345 = lightTexel_u0028_i1_u003b((&param_357));
            cone = _e1345;
            let _e1346 = offset_14;
            param_358 = (_e1346 + 3i);
            let _e1348 = lightTexel_u0028_i1_u003b((&param_358));
            settings_1 = _e1348;
            shadowSpread_1 = 1f;
            let _e1349 = spot_3;
            if _e1349 {
                let _e1350 = cone;
                let _e1352 = toward;
                angle_1 = dot(_e1350.xyz, -(_e1352));
                let _e1355 = angle_1;
                let _e1357 = cone[3u];
                if (_e1355 <= _e1357) {
                    continue;
                }
                let _e1360 = settings_1[0u];
                let _e1362 = cone[3u];
                if (_e1360 > _e1362) {
                    let _e1365 = cone[3u];
                    let _e1367 = settings_1[0u];
                    let _e1368 = angle_1;
                    let _e1370 = attenuation;
                    attenuation = (_e1370 * smoothstep(_e1365, _e1367, _e1368));
                }
                let _e1373 = cone[3u];
                let _e1375 = cone[3u];
                let _e1381 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1373 * _e1375)))) / max(0.001f, _e1381));
                let _e1384 = shadowSpread_1;
                if (_e1384 > 1f) {
                    let _e1386 = shadowSpread_1;
                    let _e1387 = angle_1;
                    shadowSpread_1 = max(1f, (_e1386 * _e1387));
                }
            }
            seen_1 = 1f;
            let _e1391 = settings_1[1u];
            if (_e1391 > 0.5f) {
                let _e1393 = d2_;
                let _e1396 = settings_1[1u];
                param_359 = _e1396;
                let _e1397 = spot_3;
                param_360 = _e1397;
                let _e1398 = source;
                param_361 = _e1398.xyz;
                let _e1400 = toward;
                param_362 = _e1400;
                param_363 = sqrt(_e1393);
                let _e1401 = shadowSpread_1;
                param_364 = _e1401;
                let _e1402 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
                seen_1 = _e1402;
            }
            phi_10124_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1405 = lampMore[3u];
                phi_10124_ = (_e1405 <= 0.5f);
            }
            let _e1408 = phi_10124_;
            if _e1408 {
                local_62 = 1f;
            } else {
                let _e1410 = lampMore[3u];
                let _e1413 = world_1;
                let _e1414 = smokeBall;
                let _e1418 = smokeBall[3u];
                let _e1419 = toward;
                let _e1422 = source;
                let _e1425 = i_10;
                param_365 = _e1425;
                param_366 = (i32(_e1410) - 1i);
                param_367 = (((_e1413 + _e1414.xyz) + (_e1419 * _e1418)) - _e1422.xyz);
                let _e1426 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_365), (&param_366), (&param_367));
                local_62 = _e1426;
            }
            let _e1427 = local_62;
            let _e1428 = seen_1;
            seen_1 = (_e1428 * _e1427);
            let _e1430 = seen_1;
            let _e1431 = attenuation;
            attenuation = (_e1431 * _e1430);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1433 = isArea;
            if _e1433 {
                let _e1434 = cone;
                let _e1436 = toward;
                if (dot(_e1434.xyz, _e1436) >= 0f) {
                    continue;
                }
                let _e1439 = delta_1;
                param_368 = _e1439;
                let _e1440 = areaSide_2;
                param_369 = _e1440.xyz;
                let _e1442 = areaRise_2;
                param_370 = _e1442.xyz;
                let _e1444 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_368), (&param_369), (&param_370));
                areaArriving = _e1444;
                let _e1445 = areaArriving;
                solidAngle_1 = length(_e1445);
                let _e1447 = solidAngle_1;
                if (_e1447 <= 0.000000001f) {
                    continue;
                }
                let _e1449 = areaArriving;
                let _e1450 = solidAngle_1;
                toward = (_e1449 / vec3(_e1450));
                let _e1453 = d2_;
                let _e1455 = solidAngle_1;
                let _e1458 = lampMore[2u];
                let _e1460 = attenuation;
                attenuation = (_e1460 * ((max(_e1453, 0.0001f) * _e1455) / _e1458));
                let _e1462 = n_21;
                let _e1463 = toward;
                areaUpright = dot(_e1462, _e1463);
                let _e1465 = litThrough;
                if !(_e1465) {
                    let _e1467 = solidAngle_1;
                    let _e1469 = areaUpright;
                    param_371 = _e1469;
                    param_372 = (_e1467 / 3.1415927f);
                    let _e1470 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_371), (&param_372));
                    areaRisen = _e1470;
                    let _e1471 = shadedBase;
                    param_373 = _e1471;
                    let _e1472 = metallic_5;
                    param_374 = _e1472;
                    let _e1473 = roughness_8;
                    param_375 = _e1473;
                    let _e1475 = settings_1[3u];
                    param_376 = _e1475;
                    let _e1476 = n_21;
                    param_377 = _e1476;
                    let _e1477 = v_12;
                    param_378 = _e1477;
                    let _e1478 = delta_1;
                    param_379 = _e1478;
                    let _e1479 = areaSide_2;
                    param_380 = _e1479.xyz;
                    let _e1481 = areaRise_2;
                    param_381 = _e1481.xyz;
                    let _e1483 = cone;
                    param_382 = _e1483.xyz;
                    let _e1485 = solidAngle_1;
                    param_383 = _e1485;
                    let _e1486 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_373), (&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383));
                    lampHighlight = _e1486;
                    let _e1487 = toward;
                    let _e1488 = n_21;
                    let _e1489 = areaUpright;
                    areaLeaning = (_e1487 - (_e1488 * _e1489));
                    let _e1492 = areaLeaning;
                    areaTilt = length(_e1492);
                    let _e1494 = areaTilt;
                    if (_e1494 > 0.00001f) {
                        let _e1496 = n_21;
                        let _e1497 = areaRisen;
                        let _e1499 = areaLeaning;
                        let _e1500 = areaRisen;
                        let _e1501 = areaRisen;
                        let _e1506 = areaTilt;
                        toward = ((_e1496 * _e1497) + (_e1499 * (sqrt(max(0f, (1f - (_e1500 * _e1501)))) / _e1506)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1511 = isStrand;
            if _e1511 {
                let _e1512 = shadedBase;
                param_384 = _e1512;
                let _e1513 = roughness_8;
                param_385 = _e1513;
                let _e1515 = settings_1[3u];
                param_386 = _e1515;
                let _e1516 = strand;
                param_387 = _e1516;
                let _e1517 = v_12;
                param_388 = _e1517;
                let _e1518 = toward;
                param_389 = _e1518;
                let _e1519 = seen_1;
                param_390 = _e1519;
                let _e1520 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
                reflected = _e1520;
            } else {
                let _e1521 = isSoft;
                if _e1521 {
                    let _e1522 = shadedBase;
                    param_391 = _e1522;
                    let _e1523 = a2_3;
                    param_392 = _e1523;
                    let _e1525 = settings_1[3u];
                    param_393 = _e1525;
                    let _e1526 = scatter_2;
                    param_394 = _e1526;
                    let _e1527 = n_21;
                    param_395 = _e1527;
                    let _e1528 = smoothNormal_1;
                    param_396 = _e1528;
                    let _e1529 = v_12;
                    param_397 = _e1529;
                    let _e1530 = toward;
                    param_398 = _e1530;
                    let _e1531 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398));
                    let _e1532 = seen_1;
                    param_399 = _e1532;
                    let _e1533 = scatter_2;
                    param_400 = _e1533;
                    let _e1534 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_399), (&param_400));
                    let _e1535 = seen_1;
                    reflected = (_e1531 * (_e1534 / vec3(max(_e1535, 0.00001f))));
                } else {
                    let _e1540 = shadedBase;
                    param_401 = _e1540;
                    let _e1541 = metallic_5;
                    param_402 = _e1541;
                    let _e1542 = a2_3;
                    param_403 = _e1542;
                    let _e1544 = settings_1[3u];
                    param_404 = _e1544;
                    let _e1545 = n_21;
                    param_405 = _e1545;
                    let _e1546 = v_12;
                    param_406 = _e1546;
                    let _e1547 = toward;
                    param_407 = _e1547;
                    let _e1548 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407));
                    reflected = _e1548;
                }
            }
            let _e1549 = lampHighlight;
            let _e1550 = reflected;
            reflected = (_e1550 + _e1549);
            let _e1552 = translucent;
            if _e1552 {
                let _e1553 = farBase;
                let _e1554 = n_21;
                let _e1555 = toward;
                let _e1561 = reflected;
                reflected = (_e1561 + (_e1553 * (0.96f * max(-(dot(_e1554, _e1555)), 0f))));
            }
            let _e1563 = reflected;
            let _e1564 = intensity_1;
            let _e1567 = attenuation;
            let _e1570 = direct_1;
            direct_1 = (_e1570 + ((_e1563 * _e1564.xyz) * (_e1567 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1572 = k_6;
            k_6 = (_e1572 + 1i);
        }
    }
    let _e1574 = isStrand;
    if _e1574 {
        let _e1575 = roughness_8;
        local_63 = max(_e1575, 0.8f);
    } else {
        let _e1577 = roughness_8;
        local_63 = _e1577;
    }
    let _e1578 = shadedBase;
    param_408 = _e1578;
    let _e1579 = metallic_5;
    param_409 = _e1579;
    let _e1580 = local_63;
    param_410 = _e1580;
    let _e1581 = ao_3;
    param_411 = _e1581;
    let _e1582 = n_21;
    param_412 = _e1582;
    let _e1583 = v_12;
    param_413 = _e1583;
    let _e1584 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_408), (&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414));
    let _e1585 = param_414;
    reflection_2 = _e1585;
    ambient_1 = _e1584;
    let _e1586 = translucent;
    if _e1586 {
        let _e1587 = n_21;
        let _e1589 = farBase;
        param_415 = _e1589;
        param_416 = 0f;
        param_417 = 1f;
        let _e1590 = ao_3;
        param_418 = _e1590;
        param_419 = -(_e1587);
        let _e1591 = v_12;
        param_420 = _e1591;
        let _e1592 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421));
        let _e1593 = param_421;
        mirrored = _e1593;
        behind_1 = _e1592;
        let _e1594 = behind_1;
        let _e1595 = mirrored;
        let _e1597 = ambient_1;
        ambient_1 = (_e1597 + (_e1594 - _e1595));
    }
    let _e1599 = shadedBase;
    param_422 = _e1599;
    let _e1600 = metallic_5;
    param_423 = _e1600;
    let _e1601 = ao_3;
    param_424 = _e1601;
    let _e1602 = n_21;
    param_425 = _e1602;
    let _e1603 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_422), (&param_423), (&param_424), (&param_425));
    flash_1 = _e1603;
    let _e1604 = debugView_u0028_();
    view_1 = _e1604;
    let _e1605 = view_1;
    if (_e1605 != 0i) {
        let _e1607 = direct_1;
        let _e1608 = flash_1;
        let _e1612 = unnamed.sun[3u];
        let _e1614 = ambient_1;
        let _e1615 = reflection_2;
        let _e1619 = unnamed.sun[3u];
        let _e1621 = reflection_2;
        let _e1624 = unnamed.sun[3u];
        let _e1626 = view_1;
        param_426 = _e1626;
        let _e1627 = base_8;
        param_427 = _e1627.xyz;
        let _e1629 = n_21;
        param_428 = _e1629;
        let _e1630 = roughness_8;
        param_429 = _e1630;
        param_430 = ((_e1607 + _e1608) * _e1612);
        param_431 = ((_e1614 - _e1615) * _e1619);
        param_432 = (_e1621 * _e1624);
        let _e1631 = shadow_3;
        param_433 = _e1631;
        let _e1632 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_426), (&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433));
        return _e1632;
    }
    let _e1633 = flash_1;
    let _e1634 = ambient_1;
    ambient_1 = (_e1634 + _e1633);
    let _e1636 = direct_1;
    let _e1637 = ambient_1;
    let _e1639 = emission;
    param_434 = ((_e1636 + _e1637) + _e1639);
    let _e1641 = applyHaze_u0028_vf3_u003b((&param_434));
    let _e1644 = unnamed.sun[3u];
    radiance = (_e1641 * _e1644);
    let _e1647 = surfaceMode[1u];
    if (_e1647 > 0.5f) {
        let _e1649 = radiance;
        let _e1652 = clamp(_e1649, vec3(0f), vec3(65504f));
        let _e1654 = base_8[3u];
        return vec4<f32>(_e1652.x, _e1652.y, _e1652.z, _e1654);
    }
    let _e1659 = radiance;
    param_435 = _e1659;
    let _e1660 = linearToSrgb_u0028_vf3_u003b((&param_435));
    let _e1662 = base_8[3u];
    return vec4<f32>(_e1660.x, _e1660.y, _e1660.z, _e1662);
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
    var phi_10610_: bool;
    var phi_11007_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e506 = gl_FragCoord_1;
    let _e509 = unnamed.pixelToNdc;
    let _e513 = unnamed.pixelToNdc;
    let _e515 = ((_e506.xy * _e509.xy) + _e513.zw);
    let _e518 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e515.x, _e515.y, 1f, _e518);
    let _e523 = unnamed.drawMaterial;
    surfaceMode = _e523;
    let _e525 = unnamed.drawFactors;
    metalRoughOcclusion = _e525;
    let _e527 = unnamed.drawRegion;
    mapRegion = _e527;
    let _e529 = surfaceMode[0u];
    kind = _e529;
    let _e530 = kind;
    if (_e530 == 8f) {
        let _e532 = physicalColor_u0028_();
        pixel = _e532;
        let _e533 = debugView_u0028_();
        if (_e533 == 0i) {
            let _e535 = softEdge_u0028_();
            let _e537 = pixel[3u];
            pixel[3u] = (_e537 * _e535);
        }
        return;
    }
    let _e540 = world_1;
    let _e542 = unnamed.camera;
    path_1 = (_e540 - _e542.xyz);
    let _e545 = path_1;
    dist_1 = max(0.001f, length(_e545));
    let _e548 = path_1;
    let _e549 = dist_1;
    ray_2 = (_e548 / vec3(_e549));
    let _e552 = ray_2;
    let _e554 = unnamed.sun;
    light_11 = max(0f, dot(_e552, _e554.xyz));
    let _e558 = screenPosition;
    let _e561 = screenPosition[2u];
    ndc_8 = (_e558.xy / vec2(_e561));
    let _e564 = debugView_u0028_();
    view_2 = _e564;
    let _e565 = kind;
    if (_e565 == 7f) {
        let _e567 = view_2;
        if (_e567 == 0i) {
            let _e569 = ray_2;
            param_436 = _e569;
            let _e570 = light_11;
            param_437 = _e570;
            let _e571 = sky_u0028_vf3_u003b_f1_u003b((&param_436), (&param_437));
            param_438 = _e571;
            let _e572 = ndc_8;
            param_439 = _e572;
            let _e573 = grade_u0028_vf3_u003b_vf2_u003b((&param_438), (&param_439));
            local_64 = vec4<f32>(_e573.x, _e573.y, _e573.z, 1f);
        } else {
            let _e578 = view_2;
            let _e579 = (_e578 == 5i);
            phi_10610_ = _e579;
            if !(_e579) {
                let _e581 = view_2;
                let _e583 = view_2;
                phi_10610_ = ((_e581 > 9i) && (_e583 != 12i));
            }
            let _e587 = phi_10610_;
            if _e587 {
                let _e588 = view_2;
                param_440 = _e588;
                param_441 = vec3<f32>(0f, 0f, 0f);
                param_442 = vec3<f32>(0f, 0f, 0f);
                param_443 = 1f;
                param_444 = vec3<f32>(0f, 0f, 0f);
                param_445 = vec3<f32>(0f, 0f, 0f);
                param_446 = vec3<f32>(0f, 0f, 0f);
                param_447 = 1f;
                let _e589 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_440), (&param_441), (&param_442), (&param_443), (&param_444), (&param_445), (&param_446), (&param_447));
                local_65 = _e589;
            } else {
                local_65 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e590 = local_65;
            local_64 = _e590;
        }
        let _e591 = local_64;
        pixel = _e591;
        return;
    }
    let _e592 = albedo_1;
    let _e593 = coord_1;
    let _e594 = textureSample(atlasTexture, atlasSampler, _e593);
    base_9 = (_e592 * _e594);
    let _e596 = surfaceNormal_1;
    n_22 = normalize(_e596);
    let _e599 = unnamed.sun;
    let _e601 = ray_2;
    h_8 = normalize((_e599.xyz - _e601));
    let _e604 = base_9;
    rgb = _e604.xyz;
    let _e606 = world_1;
    let _e607 = dpdx(_e606);
    let _e608 = world_1;
    let _e609 = dpdy(_e608);
    let _e611 = gl_FragCoord_1[2u];
    let _e612 = dpdx(_e611);
    let _e614 = gl_FragCoord_1[2u];
    let _e615 = dpdy(_e614);
    let _e617 = n_22;
    param_448 = _e617;
    param_449 = _e607;
    param_450 = _e609;
    param_451 = vec2<f32>(_e612, _e615);
    param_452 = 0f;
    let _e618 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_448), (&param_449), (&param_450), (&param_451), (&param_452));
    shadow_4 = _e618;
    let _e619 = n_22;
    let _e621 = unnamed.sun;
    daylight = max(0f, dot(_e619, _e621.xyz));
    let _e625 = view_2;
    if (_e625 != 0i) {
        let _e628 = n_22[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e628))));
        let _e633 = rgb;
        param_453 = _e633;
        let _e634 = srgbToLinear_u0028_vf3_u003b((&param_453));
        let _e635 = rgb;
        let _e637 = daylight;
        let _e639 = shadow_4;
        param_454 = clamp((((_e635 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e637) * _e639), vec3(0f), vec3(1f));
        let _e644 = srgbToLinear_u0028_vf3_u003b((&param_454));
        let _e645 = rgb;
        let _e646 = skyTerm;
        param_455 = clamp((_e645 * _e646), vec3(0f), vec3(1f));
        let _e651 = srgbToLinear_u0028_vf3_u003b((&param_455));
        let _e652 = view_2;
        param_456 = _e652;
        param_457 = _e634;
        let _e653 = n_22;
        param_458 = _e653;
        param_459 = 1f;
        param_460 = _e644;
        param_461 = _e651;
        param_462 = vec3<f32>(0f, 0f, 0f);
        let _e654 = shadow_4;
        param_463 = _e654;
        let _e655 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_456), (&param_457), (&param_458), (&param_459), (&param_460), (&param_461), (&param_462), (&param_463));
        pixel = _e655;
        return;
    }
    let _e658 = unnamed.camera[3u];
    time_1 = _e658;
    let _e659 = world_1;
    let _e662 = world_1[1u];
    plane_13 = (_e659.xz + (vec2<f32>(0.371f, 1.033f) * _e662));
    let _e665 = plane_13;
    param_464 = floor((_e665 * 24f));
    let _e668 = hash21_u0028_vf2_u003b((&param_464));
    detail = (_e668 - 0.5f);
    let _e670 = plane_13;
    param_465 = (_e670 * 2.4f);
    let _e672 = noise2_u0028_vf2_u003b((&param_465));
    mottling = (_e672 - 0.5f);
    let _e674 = detail;
    let _e677 = mottling;
    local_66 = ((1f + (0.094f * _e674)) + (0.115f * _e677));
    let _e680 = world_1;
    let _e682 = unnamed.drawFlash;
    flashDist = length((_e680 - _e682.xyz));
    let _e688 = unnamed.drawFlash[3u];
    let _e689 = flashDist;
    let _e690 = flashDist;
    heat = (_e688 / (1f + ((_e689 * _e690) * 0.11f)));
    let _e695 = kind;
    if (_e695 == 2f) {
        let _e697 = world_1;
        p_16 = _e697.xz;
        let _e699 = p_16;
        let _e701 = time_1;
        let _e703 = time_1;
        param_466 = ((_e699 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e701 * 0.55f), (_e703 * 0.87f)));
        let _e707 = noise2_u0028_vf2_u003b((&param_466));
        wave_1 = _e707;
        let _e709 = p_16[1u];
        let _e712 = p_16[0u];
        let _e715 = time_1;
        swell = sin((((_e709 * 5f) + (_e712 * 2.1f)) + (_e715 * 2.4f)));
        let _e719 = swell;
        let _e721 = wave_1;
        let _e725 = wave_1;
        let _e728 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e719) + (0.14f * (_e721 - 0.5f))), 1f, ((0.21f * (_e725 - 0.5f)) + (0.038f * _e728))));
        let _e733 = ray_2;
        let _e734 = wn;
        r_5 = reflect(_e733, _e734);
        let _e736 = wn;
        let _e737 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e736, -(_e737)), 0f, 1f)), 3f)));
        let _e745 = r_5;
        let _e747 = unnamed.sun;
        glint = pow(max(dot(_e745, _e747.xyz), 0f), 138f);
        let _e752 = rgb;
        let _e753 = wave_1;
        let _e758 = unnamed.fog;
        let _e761 = r_5[1u];
        let _e766 = fresnel_1;
        c_11 = mix((_e752 * (0.63f + (_e753 * 0.17f))), mix(_e758.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e761 * 1.9f), 0f, 1f))), vec3(_e766));
        let _e769 = c_11;
        let _e770 = shadow_4;
        let _e774 = glint;
        let _e776 = light_11;
        let _e781 = shadow_4;
        c_11 = ((_e769 * (0.55f + (0.45f * _e770))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e774 * 2.1f) + (0.22f * pow(_e776, 9f)))) * _e781));
    } else {
        let _e784 = kind;
        if (_e784 == 3f) {
            let _e786 = rgb;
            c_11 = ((_e786 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e789 = kind;
            if (_e789 == 5f) {
                let _e791 = rgb;
                let _e792 = shadow_4;
                let _e796 = heat;
                c_11 = ((_e791 * (0.76f + (0.24f * _e792))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e796) * 0.93f));
            } else {
                let _e800 = kind;
                if (_e800 == 6f) {
                    let _e802 = plane_13;
                    param_467 = (_e802 * vec2<f32>(3f, 29f));
                    let _e804 = noise2_u0028_vf2_u003b((&param_467));
                    let _e807 = local_66;
                    local_66 = (_e807 + (0.13f * (_e804 - 0.5f)));
                }
                let _e810 = n_22[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e810))));
                let _e816 = world_1[1u];
                let _e820 = ambient_2;
                ambient_2 = (_e820 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e816))));
                let _e822 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e822);
                let _e824 = kind;
                if (_e824 == 1f) {
                    let _e826 = light_11;
                    let _e829 = direct_2;
                    direct_2 = (_e829 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e826, 3.5f)));
                    let _e831 = ambient_2;
                    ambient_2 = (_e831 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e833 = ray_2;
                let _e835 = n_22;
                let _e839 = dist_1;
                let _e843 = ambient_2;
                ambient_2 = (_e843 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e833), _e835), 0f)) * (1f - smoothstep(1f, 8f, _e839))));
                let _e845 = rgb;
                let _e846 = ambient_2;
                let _e847 = shadow_4;
                let _e848 = direct_2;
                let _e852 = local_66;
                c_11 = ((_e845 * (_e846 + (_e848 * _e847))) * _e852);
                let _e854 = kind;
                let _e855 = (_e854 == 4f);
                phi_11007_ = _e855;
                if _e855 {
                    let _e857 = n_22[1u];
                    phi_11007_ = (_e857 > 0.8f);
                }
                let _e860 = phi_11007_;
                if _e860 {
                    let _e861 = world_1;
                    param_468 = (_e861.xz * 0.54f);
                    let _e864 = noise2_u0028_vf2_u003b((&param_468));
                    let _e865 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e864 + (_e865 * 0.16f)));
                    let _e869 = n_22;
                    let _e870 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e869, _e870)))), 3f);
                    let _e876 = wet_1;
                    let _e879 = c_11;
                    c_11 = (_e879 * (1f - (0.23f * _e876)));
                    let _e881 = wet_1;
                    let _e883 = sheen;
                    let _e885 = detail;
                    let _e889 = c_11;
                    c_11 = (_e889 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e881) * _e883) * (0.75f + (_e885 * 0.32f))));
                    let _e891 = shadow_4;
                    let _e893 = n_22;
                    let _e894 = h_8;
                    let _e896 = mottling;
                    let _e902 = wet_1;
                    let _e906 = c_11;
                    c_11 = (_e906 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e891) * pow(max((dot(_e893, _e894) + (0.022f * _e896)), 0f), 74f)) * (0.1f + (0.64f * _e902))));
                }
                let _e908 = heat;
                let _e909 = rgb;
                let _e913 = c_11;
                c_11 = (_e913 + (((_e909 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e908) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e915 = shadow_4;
                let _e917 = ray_2;
                let _e918 = n_22;
                let _e925 = light_11;
                let _e927 = c_11;
                c_11 = (_e927 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e915) * pow(max((1f - abs(dot(_e917, _e918))), 0f), 3f)) * _e925));
            }
        }
    }
    let _e931 = unnamed.fog[3u];
    let _e933 = dist_1;
    let _e938 = world_1[1u];
    air_1 = (1f - exp(((-(_e931) * max(0f, (_e933 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e938 * 0.05f)), 0f, 1f))))));
    let _e947 = light_11;
    param_469 = _e947;
    let _e948 = hazeColor_u0028_f1_u003b((&param_469));
    airColor_1 = _e948;
    let _e949 = c_11;
    let _e950 = airColor_1;
    let _e951 = air_1;
    c_11 = mix(_e949, _e950, vec3(_e951));
    let _e954 = light_11;
    param_470 = _e954;
    let _e955 = hazeGlow_u0028_f1_u003b((&param_470));
    let _e956 = air_1;
    let _e959 = c_11;
    c_11 = (_e959 + (_e955 * (_e956 + 0.055f)));
    let _e961 = c_11;
    param_471 = _e961;
    let _e962 = ndc_8;
    param_472 = _e962;
    let _e963 = grade_u0028_vf3_u003b_vf2_u003b((&param_471), (&param_472));
    let _e965 = base_9[3u];
    let _e966 = softEdge_u0028_();
    pixel = vec4<f32>(_e963.x, _e963.y, _e963.z, (_e965 * _e966));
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
