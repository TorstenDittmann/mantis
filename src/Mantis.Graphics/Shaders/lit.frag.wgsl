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
    let _e433 = unnamed_1.hazeColors[1i];
    let _e435 = (*light);
    let _e438 = (*light);
    return (_e433.xyz * ((0.42f * pow(_e435, 38f)) + (0.29f * pow(_e438, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e434 = unnamed.sun;
    let _e437 = unnamed.sun;
    if (dot(_e434.xyz, _e437.xyz) > 0.00000000000000000001f) {
        let _e441 = (*light_1);
        local = (0.74f * (1f - pow(_e441, 4f)));
    } else {
        local = 0f;
    }
    let _e445 = local;
    away = _e445;
    let _e447 = unnamed.fog;
    let _e451 = unnamed_1.hazeColors[0i];
    let _e453 = away;
    return mix(_e447.xyz, _e451.xyz, vec3(_e453));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e432 = (*p);
    a = fract((_e432.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e436 = a;
    let _e437 = a;
    let _e442 = a;
    a = (_e442 + vec3(dot(_e436, (_e437.yzx + vec3(33.33f)))));
    let _e446 = a[0u];
    let _e448 = a[1u];
    let _e451 = a[2u];
    return fract(((_e446 + _e448) * _e451));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e437 = (*p_1);
    q = floor(_e437);
    let _e439 = (*p_1);
    f = fract(_e439);
    let _e441 = f;
    let _e442 = f;
    let _e444 = f;
    f = ((_e441 * _e442) * (vec2(3f) - (_e444 * 2f)));
    let _e449 = q;
    param = _e449;
    let _e450 = hash21_u0028_vf2_u003b((&param));
    let _e451 = q;
    param_1 = (_e451 + vec2<f32>(1f, 0f));
    let _e453 = hash21_u0028_vf2_u003b((&param_1));
    let _e455 = f[0u];
    let _e457 = q;
    param_2 = (_e457 + vec2<f32>(0f, 1f));
    let _e459 = hash21_u0028_vf2_u003b((&param_2));
    let _e460 = q;
    param_3 = (_e460 + vec2<f32>(1f, 1f));
    let _e462 = hash21_u0028_vf2_u003b((&param_3));
    let _e464 = f[0u];
    let _e467 = f[1u];
    return mix(mix(_e450, _e453, _e455), mix(_e459, _e462, _e464), _e467);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e431 = (*c);
    let _e437 = (*c);
    let _e440 = (*c);
    return select(pow(((_e431 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e437 / vec3(12.92f)), (_e440 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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

    let _e463 = unnamed_1.cascadeSettings[2u];
    reach = _e463;
    let _e464 = reach;
    let _e466 = (NO_CONTACT_SHADOWS || (_e464 <= 0f));
    phi_1716_ = _e466;
    if !(_e466) {
        let _e470 = unnamed.drawLayers[1u];
        phi_1716_ = (_e470 > 0.5f);
    }
    let _e473 = phi_1716_;
    phi_1724_ = _e473;
    if !(_e473) {
        let _e475 = (*n);
        let _e476 = (*l);
        phi_1724_ = (dot(_e475, _e476) <= 0f);
    }
    let _e480 = phi_1724_;
    if _e480 {
        return 1f;
    }
    let _e481 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e481));
    let _e485 = unnamed_1.cameraViewProjection;
    let _e486 = (*p_2);
    origin = (_e485 * vec4<f32>(_e486.x, _e486.y, _e486.z, 1f));
    let _e493 = unnamed_1.cameraViewProjection;
    let _e494 = (*l);
    let _e495 = reach;
    let _e496 = (_e494 * _e495);
    delta = (_e493 * vec4<f32>(_e496.x, _e496.y, _e496.z, 0f));
    let _e502 = origin;
    let _e503 = delta;
    end = (_e502 + _e503);
    let _e506 = origin[3u];
    let _e507 = (_e506 <= 0f);
    phi_1770_ = _e507;
    if !(_e507) {
        let _e510 = end[3u];
        phi_1770_ = (_e510 <= 0f);
    }
    let _e513 = phi_1770_;
    if _e513 {
        return 1f;
    }
    let _e514 = origin;
    let _e517 = origin[3u];
    screen = (_e514.xy / vec2(_e517));
    let _e520 = end;
    let _e523 = end[3u];
    let _e526 = screen;
    let _e528 = size;
    pixels = length((((_e520.xy / vec2(_e523)) - _e526) * (_e528 * 0.5f)));
    let _e532 = pixels;
    if (_e532 <= 1f) {
        return 1f;
    }
    let _e534 = pixels;
    weight = smoothstep(1f, 4f, _e534);
    let _e536 = (*dpdx_);
    let _e537 = (*dpdy_);
    plane = cross(_e536, _e537);
    let _e539 = plane;
    let _e540 = plane;
    area = dot(_e539, _e540);
    let _e542 = area;
    if (_e542 > 0.00000000000000000001f) {
        let _e544 = plane;
        let _e545 = area;
        local_1 = (_e544 * inverseSqrt(_e545));
    } else {
        let _e548 = (*n);
        local_1 = _e548;
    }
    let _e549 = local_1;
    plane = _e549;
    let _e550 = plane;
    let _e551 = (*l);
    if (dot(_e550, _e551) < 0f) {
        let _e554 = plane;
        plane = -(_e554);
    }
    let _e556 = reach;
    let _e558 = (*dpdx_);
    let _e560 = (*dpdy_);
    clearance = max((0.01f * _e556), (0.1f * min(length(_e558), length(_e560))));
    let _e565 = origin;
    let _e567 = unnamed_1.cameraViewProjection;
    let _e568 = plane;
    let _e569 = reach;
    let _e571 = (_e568 * (0.02f * _e569));
    start = (_e565 + (_e567 * vec4<f32>(_e571.x, _e571.y, _e571.z, 0f)));
    k = 1i;
    loop {
        let _e578 = k;
        if (_e578 <= 8i) {
            let _e580 = k;
            t = (f32(_e580) / 8f);
            let _e583 = start;
            let _e584 = delta;
            let _e585 = t;
            clip = (_e583 + (_e584 * _e585));
            let _e589 = clip[3u];
            if (_e589 <= 0f) {
                break;
            }
            let _e591 = clip;
            let _e594 = clip[3u];
            ndc = (_e591.xyz / vec3(_e594));
            let _e597 = ndc;
            let _e601 = any((abs(_e597.xy) > vec2<f32>(1f, 1f)));
            phi_1902_ = _e601;
            if !(_e601) {
                let _e604 = ndc[2u];
                phi_1902_ = (_e604 < 0f);
            }
            let _e607 = phi_1902_;
            phi_1909_ = _e607;
            if !(_e607) {
                let _e610 = ndc[2u];
                phi_1909_ = (_e610 > 1f);
            }
            let _e613 = phi_1909_;
            if _e613 {
                break;
            }
            let _e614 = ndc;
            let _e619 = size;
            let _e621 = size;
            let _e628 = size;
            uv = ((floor(clamp((((_e614.xy * 0.5f) + vec2(0.5f)) * _e619), vec2<f32>(0f, 0f), (_e621 - vec2(1f)))) + vec2(0.5f)) / _e628);
            let _e630 = uv;
            center = ((_e630 * 2f) - vec2(1f));
            let _e635 = uv[1u];
            uv[1u] = (1f - _e635);
            let _e638 = uv;
            let _e639 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e638, 0f);
            d = _e639.x;
            let _e641 = d;
            let _e643 = ndc[2u];
            if (_e641 <= _e643) {
                continue;
            }
            let _e645 = uv;
            let _e646 = size;
            let _e648 = gl_FragCoord_1;
            offset = ((_e645 * _e646) - _e648.xy);
            let _e652 = gl_FragCoord_1[2u];
            let _e653 = (*depthSlope);
            let _e654 = offset;
            expected = (_e652 + dot(_e653, _e654));
            let _e657 = d;
            let _e658 = expected;
            let _e662 = gl_FragCoord_1[2u];
            let _e666 = offset[0u];
            let _e670 = offset[1u];
            if (abs((_e657 - _e658)) <= ((0.0000001f + (0.000002f * _e662)) * ((1f + abs(_e666)) + abs(_e670)))) {
                continue;
            }
            let _e676 = unnamed_1.cameraInverse;
            let _e677 = center;
            let _e678 = d;
            hit = (_e676 * vec4<f32>(_e677.x, _e677.y, _e678, 1f));
            let _e684 = hit[3u];
            let _e685 = hit;
            let _e688 = (_e685.xyz / vec3(_e684));
            hit[0u] = _e688.x;
            hit[1u] = _e688.y;
            hit[2u] = _e688.z;
            let _e695 = hit;
            let _e697 = (*p_2);
            let _e699 = plane;
            let _e701 = clearance;
            if (dot((_e695.xyz - _e697), _e699) <= _e701) {
                continue;
            }
            let _e703 = (*p_2);
            let _e704 = plane;
            let _e706 = (*l);
            let _e707 = t;
            let _e710 = reach;
            q_1 = (_e703 + (((_e704 * 0.02f) + (_e706 * _e707)) * _e710));
            let _e714 = unnamed.camera;
            let _e716 = q_1;
            let _e719 = unnamed.camera;
            let _e721 = hit;
            gap = (distance(_e714.xyz, _e716) - distance(_e719.xyz, _e721.xyz));
            let _e725 = gap;
            let _e726 = reach;
            let _e729 = gap;
            let _e730 = reach;
            if ((_e725 > (0.01f * _e726)) && (_e729 < _e730)) {
                let _e733 = k;
                let _e737 = weight;
                return mix(1f, (f32((_e733 - 1i)) / 8f), _e737);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e739 = k;
            k = (_e739 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e432 = (*gap_1);
    if (_e432 <= 0f) {
        local_2 = 1f;
    } else {
        let _e434 = (*gap_1);
        let _e436 = lightDepth;
        local_2 = exp((-(_e434) / max(_e436, 0.000001f)));
    }
    let _e440 = local_2;
    return _e440;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e430 = lightDepth;
    return (_e430 > 0f);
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

    let _e527 = (*i);
    let _e530 = unnamed_1.cascadeTexels[_e527];
    texel = _e530;
    let _e533 = unnamed_1.cascadeView[3u];
    count = _e533;
    let _e534 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e534).y);
    let _e540 = unnamed_1.cascadeSettings[1u];
    let _e541 = texel;
    let _e542 = size_1;
    let _e545 = size_1;
    radius = max((_e540 / (_e541 * _e542)), (1.5f / _e545));
    let _e548 = (*i);
    let _e551 = unnamed_1.cascadeMatrices[_e548];
    m = _e551;
    let _e552 = m;
    let _e553 = (*p_3);
    let _e554 = (*n_1);
    let _e555 = texel;
    let _e558 = (_e553 + (_e554 * (1.4f * _e555)));
    c_1 = (_e552 * vec4<f32>(_e558.x, _e558.y, _e558.z, 1f));
    let _e564 = m;
    let _e565 = (*dpdx_1);
    ex = (_e564 * vec4<f32>(_e565.x, _e565.y, _e565.z, 0f)).xyz;
    let _e572 = m;
    let _e573 = (*dpdy_1);
    ey = (_e572 * vec4<f32>(_e573.x, _e573.y, _e573.z, 0f)).xyz;
    let _e580 = ex;
    ux = (_e580.xy * 0.5f);
    let _e583 = ey;
    uy = (_e583.xy * 0.5f);
    let _e586 = c_1;
    uv_1 = ((_e586.xy * 0.5f) + vec2(0.5f));
    let _e592 = uv_1[1u];
    uv_1[1u] = (1f - _e592);
    let _e596 = ux[1u];
    ux[1u] = -(_e596);
    let _e600 = uy[1u];
    uy[1u] = -(_e600);
    let _e604 = ux[0u];
    let _e606 = uy[1u];
    let _e609 = ux[1u];
    let _e611 = uy[0u];
    det = ((_e604 * _e606) - (_e609 * _e611));
    let _e614 = det;
    if (abs(_e614) > 0.00000000000001f) {
        let _e618 = ex[2u];
        let _e620 = uy[1u];
        let _e623 = ey[2u];
        let _e625 = ux[1u];
        let _e629 = ey[2u];
        let _e631 = ux[0u];
        let _e634 = ex[2u];
        let _e636 = uy[0u];
        let _e640 = det;
        local_3 = (vec2<f32>(((_e618 * _e620) - (_e623 * _e625)), ((_e629 * _e631) - (_e634 * _e636))) / vec2(_e640));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e643 = local_3;
    slope = _e643;
    let _e644 = radius;
    let _e646 = texel;
    let _e648 = size_1;
    let _e650 = (*i);
    let _e653 = unnamed_1.cascadeDepths[_e650];
    limit = ((((4f * _e644) * _e646) * _e648) / _e653);
    let _e656 = c_1[2u];
    let _e657 = texel;
    let _e659 = (*i);
    let _e662 = unnamed_1.cascadeDepths[_e659];
    let _e665 = slope;
    let _e667 = size_1;
    let _e669 = limit;
    z = ((_e656 - ((0.6f * _e657) / _e662)) - min((length(_e665) / _e667), _e669));
    let _e672 = size_1;
    lo = vec2((0.5f / _e672));
    let _e675 = lo;
    hi = (vec2<f32>(1f, 1f) - _e675);
    v = 0f;
    let _e677 = entersSurface_u0028_();
    lightEnters = _e677;
    let _e678 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e678);
    let _e680 = uv_1;
    let _e681 = offset_1;
    let _e683 = lo;
    let _e684 = hi;
    q_2 = clamp((_e680 + _e681), _e683, _e684);
    let _e686 = z;
    let _e687 = slope;
    let _e688 = offset_1;
    let _e690 = limit;
    let _e692 = limit;
    plane_1 = (_e686 + clamp(dot(_e687, _e688), -(_e690), _e692));
    let _e695 = (*i);
    let _e698 = q_2[0u];
    let _e700 = count;
    let _e703 = q_2[1u];
    let _e705 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e695) + _e698) / _e700), _e703), 0f);
    d_1 = _e705.x;
    let _e707 = lightEnters;
    if _e707 {
        let _e708 = plane_1;
        let _e709 = d_1;
        let _e711 = (*i);
        let _e714 = unnamed_1.cascadeDepths[_e711];
        param_4 = ((_e708 - _e709) * _e714);
        let _e716 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e716;
    } else {
        let _e717 = plane_1;
        let _e718 = d_1;
        local_4 = step(_e717, _e718);
    }
    let _e720 = local_4;
    let _e721 = v;
    v = (_e721 + _e720);
    let _e723 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e723);
    let _e725 = uv_1;
    let _e726 = offset_2;
    let _e728 = lo;
    let _e729 = hi;
    q_3 = clamp((_e725 + _e726), _e728, _e729);
    let _e731 = z;
    let _e732 = slope;
    let _e733 = offset_2;
    let _e735 = limit;
    let _e737 = limit;
    plane_2 = (_e731 + clamp(dot(_e732, _e733), -(_e735), _e737));
    let _e740 = (*i);
    let _e743 = q_3[0u];
    let _e745 = count;
    let _e748 = q_3[1u];
    let _e750 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e740) + _e743) / _e745), _e748), 0f);
    d_2 = _e750.x;
    let _e752 = lightEnters;
    if _e752 {
        let _e753 = plane_2;
        let _e754 = d_2;
        let _e756 = (*i);
        let _e759 = unnamed_1.cascadeDepths[_e756];
        param_5 = ((_e753 - _e754) * _e759);
        let _e761 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e761;
    } else {
        let _e762 = plane_2;
        let _e763 = d_2;
        local_5 = step(_e762, _e763);
    }
    let _e765 = local_5;
    let _e766 = v;
    v = (_e766 + _e765);
    let _e768 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e768);
    let _e770 = uv_1;
    let _e771 = offset_3;
    let _e773 = lo;
    let _e774 = hi;
    q_4 = clamp((_e770 + _e771), _e773, _e774);
    let _e776 = z;
    let _e777 = slope;
    let _e778 = offset_3;
    let _e780 = limit;
    let _e782 = limit;
    plane_3 = (_e776 + clamp(dot(_e777, _e778), -(_e780), _e782));
    let _e785 = (*i);
    let _e788 = q_4[0u];
    let _e790 = count;
    let _e793 = q_4[1u];
    let _e795 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e785) + _e788) / _e790), _e793), 0f);
    d_3 = _e795.x;
    let _e797 = lightEnters;
    if _e797 {
        let _e798 = plane_3;
        let _e799 = d_3;
        let _e801 = (*i);
        let _e804 = unnamed_1.cascadeDepths[_e801];
        param_6 = ((_e798 - _e799) * _e804);
        let _e806 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e806;
    } else {
        let _e807 = plane_3;
        let _e808 = d_3;
        local_6 = step(_e807, _e808);
    }
    let _e810 = local_6;
    let _e811 = v;
    v = (_e811 + _e810);
    let _e813 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e813);
    let _e815 = uv_1;
    let _e816 = offset_4;
    let _e818 = lo;
    let _e819 = hi;
    q_5 = clamp((_e815 + _e816), _e818, _e819);
    let _e821 = z;
    let _e822 = slope;
    let _e823 = offset_4;
    let _e825 = limit;
    let _e827 = limit;
    plane_4 = (_e821 + clamp(dot(_e822, _e823), -(_e825), _e827));
    let _e830 = (*i);
    let _e833 = q_5[0u];
    let _e835 = count;
    let _e838 = q_5[1u];
    let _e840 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e830) + _e833) / _e835), _e838), 0f);
    d_4 = _e840.x;
    let _e842 = lightEnters;
    if _e842 {
        let _e843 = plane_4;
        let _e844 = d_4;
        let _e846 = (*i);
        let _e849 = unnamed_1.cascadeDepths[_e846];
        param_7 = ((_e843 - _e844) * _e849);
        let _e851 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e851;
    } else {
        let _e852 = plane_4;
        let _e853 = d_4;
        local_7 = step(_e852, _e853);
    }
    let _e855 = local_7;
    let _e856 = v;
    v = (_e856 + _e855);
    let _e858 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e858);
    let _e860 = uv_1;
    let _e861 = offset_5;
    let _e863 = lo;
    let _e864 = hi;
    q_6 = clamp((_e860 + _e861), _e863, _e864);
    let _e866 = z;
    let _e867 = slope;
    let _e868 = offset_5;
    let _e870 = limit;
    let _e872 = limit;
    plane_5 = (_e866 + clamp(dot(_e867, _e868), -(_e870), _e872));
    let _e875 = (*i);
    let _e878 = q_6[0u];
    let _e880 = count;
    let _e883 = q_6[1u];
    let _e885 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e875) + _e878) / _e880), _e883), 0f);
    d_5 = _e885.x;
    let _e887 = lightEnters;
    if _e887 {
        let _e888 = plane_5;
        let _e889 = d_5;
        let _e891 = (*i);
        let _e894 = unnamed_1.cascadeDepths[_e891];
        param_8 = ((_e888 - _e889) * _e894);
        let _e896 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e896;
    } else {
        let _e897 = plane_5;
        let _e898 = d_5;
        local_8 = step(_e897, _e898);
    }
    let _e900 = local_8;
    let _e901 = v;
    v = (_e901 + _e900);
    let _e903 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e903);
    let _e905 = uv_1;
    let _e906 = offset_6;
    let _e908 = lo;
    let _e909 = hi;
    q_7 = clamp((_e905 + _e906), _e908, _e909);
    let _e911 = z;
    let _e912 = slope;
    let _e913 = offset_6;
    let _e915 = limit;
    let _e917 = limit;
    plane_6 = (_e911 + clamp(dot(_e912, _e913), -(_e915), _e917));
    let _e920 = (*i);
    let _e923 = q_7[0u];
    let _e925 = count;
    let _e928 = q_7[1u];
    let _e930 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e920) + _e923) / _e925), _e928), 0f);
    d_6 = _e930.x;
    let _e932 = lightEnters;
    if _e932 {
        let _e933 = plane_6;
        let _e934 = d_6;
        let _e936 = (*i);
        let _e939 = unnamed_1.cascadeDepths[_e936];
        param_9 = ((_e933 - _e934) * _e939);
        let _e941 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e941;
    } else {
        let _e942 = plane_6;
        let _e943 = d_6;
        local_9 = step(_e942, _e943);
    }
    let _e945 = local_9;
    let _e946 = v;
    v = (_e946 + _e945);
    let _e948 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e948);
    let _e950 = uv_1;
    let _e951 = offset_7;
    let _e953 = lo;
    let _e954 = hi;
    q_8 = clamp((_e950 + _e951), _e953, _e954);
    let _e956 = z;
    let _e957 = slope;
    let _e958 = offset_7;
    let _e960 = limit;
    let _e962 = limit;
    plane_7 = (_e956 + clamp(dot(_e957, _e958), -(_e960), _e962));
    let _e965 = (*i);
    let _e968 = q_8[0u];
    let _e970 = count;
    let _e973 = q_8[1u];
    let _e975 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e965) + _e968) / _e970), _e973), 0f);
    d_7 = _e975.x;
    let _e977 = lightEnters;
    if _e977 {
        let _e978 = plane_7;
        let _e979 = d_7;
        let _e981 = (*i);
        let _e984 = unnamed_1.cascadeDepths[_e981];
        param_10 = ((_e978 - _e979) * _e984);
        let _e986 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e986;
    } else {
        let _e987 = plane_7;
        let _e988 = d_7;
        local_10 = step(_e987, _e988);
    }
    let _e990 = local_10;
    let _e991 = v;
    v = (_e991 + _e990);
    let _e993 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e993);
    let _e995 = uv_1;
    let _e996 = offset_8;
    let _e998 = lo;
    let _e999 = hi;
    q_9 = clamp((_e995 + _e996), _e998, _e999);
    let _e1001 = z;
    let _e1002 = slope;
    let _e1003 = offset_8;
    let _e1005 = limit;
    let _e1007 = limit;
    plane_8 = (_e1001 + clamp(dot(_e1002, _e1003), -(_e1005), _e1007));
    let _e1010 = (*i);
    let _e1013 = q_9[0u];
    let _e1015 = count;
    let _e1018 = q_9[1u];
    let _e1020 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1010) + _e1013) / _e1015), _e1018), 0f);
    d_8 = _e1020.x;
    let _e1022 = lightEnters;
    if _e1022 {
        let _e1023 = plane_8;
        let _e1024 = d_8;
        let _e1026 = (*i);
        let _e1029 = unnamed_1.cascadeDepths[_e1026];
        param_11 = ((_e1023 - _e1024) * _e1029);
        let _e1031 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1031;
    } else {
        let _e1032 = plane_8;
        let _e1033 = d_8;
        local_11 = step(_e1032, _e1033);
    }
    let _e1035 = local_11;
    let _e1036 = v;
    v = (_e1036 + _e1035);
    let _e1038 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1038);
    let _e1040 = uv_1;
    let _e1041 = offset_9;
    let _e1043 = lo;
    let _e1044 = hi;
    q_10 = clamp((_e1040 + _e1041), _e1043, _e1044);
    let _e1046 = z;
    let _e1047 = slope;
    let _e1048 = offset_9;
    let _e1050 = limit;
    let _e1052 = limit;
    plane_9 = (_e1046 + clamp(dot(_e1047, _e1048), -(_e1050), _e1052));
    let _e1055 = (*i);
    let _e1058 = q_10[0u];
    let _e1060 = count;
    let _e1063 = q_10[1u];
    let _e1065 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1055) + _e1058) / _e1060), _e1063), 0f);
    d_9 = _e1065.x;
    let _e1067 = lightEnters;
    if _e1067 {
        let _e1068 = plane_9;
        let _e1069 = d_9;
        let _e1071 = (*i);
        let _e1074 = unnamed_1.cascadeDepths[_e1071];
        param_12 = ((_e1068 - _e1069) * _e1074);
        let _e1076 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1076;
    } else {
        let _e1077 = plane_9;
        let _e1078 = d_9;
        local_12 = step(_e1077, _e1078);
    }
    let _e1080 = local_12;
    let _e1081 = v;
    v = (_e1081 + _e1080);
    let _e1083 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1083);
    let _e1085 = uv_1;
    let _e1086 = offset_10;
    let _e1088 = lo;
    let _e1089 = hi;
    q_11 = clamp((_e1085 + _e1086), _e1088, _e1089);
    let _e1091 = z;
    let _e1092 = slope;
    let _e1093 = offset_10;
    let _e1095 = limit;
    let _e1097 = limit;
    plane_10 = (_e1091 + clamp(dot(_e1092, _e1093), -(_e1095), _e1097));
    let _e1100 = (*i);
    let _e1103 = q_11[0u];
    let _e1105 = count;
    let _e1108 = q_11[1u];
    let _e1110 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1100) + _e1103) / _e1105), _e1108), 0f);
    d_10 = _e1110.x;
    let _e1112 = lightEnters;
    if _e1112 {
        let _e1113 = plane_10;
        let _e1114 = d_10;
        let _e1116 = (*i);
        let _e1119 = unnamed_1.cascadeDepths[_e1116];
        param_13 = ((_e1113 - _e1114) * _e1119);
        let _e1121 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1121;
    } else {
        let _e1122 = plane_10;
        let _e1123 = d_10;
        local_13 = step(_e1122, _e1123);
    }
    let _e1125 = local_13;
    let _e1126 = v;
    v = (_e1126 + _e1125);
    let _e1128 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1128);
    let _e1130 = uv_1;
    let _e1131 = offset_11;
    let _e1133 = lo;
    let _e1134 = hi;
    q_12 = clamp((_e1130 + _e1131), _e1133, _e1134);
    let _e1136 = z;
    let _e1137 = slope;
    let _e1138 = offset_11;
    let _e1140 = limit;
    let _e1142 = limit;
    plane_11 = (_e1136 + clamp(dot(_e1137, _e1138), -(_e1140), _e1142));
    let _e1145 = (*i);
    let _e1148 = q_12[0u];
    let _e1150 = count;
    let _e1153 = q_12[1u];
    let _e1155 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1145) + _e1148) / _e1150), _e1153), 0f);
    d_11 = _e1155.x;
    let _e1157 = lightEnters;
    if _e1157 {
        let _e1158 = plane_11;
        let _e1159 = d_11;
        let _e1161 = (*i);
        let _e1164 = unnamed_1.cascadeDepths[_e1161];
        param_14 = ((_e1158 - _e1159) * _e1164);
        let _e1166 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1166;
    } else {
        let _e1167 = plane_11;
        let _e1168 = d_11;
        local_14 = step(_e1167, _e1168);
    }
    let _e1170 = local_14;
    let _e1171 = v;
    v = (_e1171 + _e1170);
    let _e1173 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1173);
    let _e1175 = uv_1;
    let _e1176 = offset_12;
    let _e1178 = lo;
    let _e1179 = hi;
    q_13 = clamp((_e1175 + _e1176), _e1178, _e1179);
    let _e1181 = z;
    let _e1182 = slope;
    let _e1183 = offset_12;
    let _e1185 = limit;
    let _e1187 = limit;
    plane_12 = (_e1181 + clamp(dot(_e1182, _e1183), -(_e1185), _e1187));
    let _e1190 = (*i);
    let _e1193 = q_13[0u];
    let _e1195 = count;
    let _e1198 = q_13[1u];
    let _e1200 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1190) + _e1193) / _e1195), _e1198), 0f);
    d_12 = _e1200.x;
    let _e1202 = lightEnters;
    if _e1202 {
        let _e1203 = plane_12;
        let _e1204 = d_12;
        let _e1206 = (*i);
        let _e1209 = unnamed_1.cascadeDepths[_e1206];
        param_15 = ((_e1203 - _e1204) * _e1209);
        let _e1211 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1211;
    } else {
        let _e1212 = plane_12;
        let _e1213 = d_12;
        local_15 = step(_e1212, _e1213);
    }
    let _e1215 = local_15;
    let _e1216 = v;
    v = (_e1216 + _e1215);
    let _e1218 = v;
    return (_e1218 / 12f);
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

    let _e454 = (*p_4);
    let _e456 = unnamed.camera;
    let _e460 = unnamed_1.cascadeView;
    depth = dot((_e454 - _e456.xyz), _e460.xyz);
    let _e465 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e465);
    let _e469 = unnamed_1.cascadeSettings[3u];
    previous = _e469;
    i_1 = 0i;
    loop {
        let _e470 = i_1;
        if (_e470 < 4i) {
            let _e472 = i_1;
            let _e473 = count_1;
            if (_e472 >= _e473) {
                break;
            }
            let _e475 = i_1;
            let _e478 = unnamed_1.cascadeSplits[_e475];
            split = _e478;
            let _e479 = depth;
            let _e480 = split;
            if (_e479 <= _e480) {
                let _e482 = i_1;
                param_16 = _e482;
                let _e483 = (*p_4);
                param_17 = _e483;
                let _e484 = (*n_2);
                param_18 = _e484;
                let _e485 = (*dpdx_2);
                param_19 = _e485;
                let _e486 = (*dpdy_2);
                param_20 = _e486;
                let _e487 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e487;
                let _e488 = split;
                let _e489 = previous;
                let _e493 = unnamed_1.cascadeSettings[0u];
                band = ((_e488 - _e489) * _e493);
                let _e495 = band;
                if (_e495 > 0f) {
                    let _e497 = split;
                    let _e498 = band;
                    let _e500 = split;
                    let _e501 = depth;
                    local_16 = smoothstep((_e497 - _e498), _e500, _e501);
                } else {
                    local_16 = 0f;
                }
                let _e503 = local_16;
                f_1 = _e503;
                let _e504 = f_1;
                if (_e504 > 0f) {
                    let _e506 = v_1;
                    let _e507 = i_1;
                    let _e509 = count_1;
                    if ((_e507 + 1i) < _e509) {
                        let _e511 = i_1;
                        param_21 = (_e511 + 1i);
                        let _e513 = (*p_4);
                        param_22 = _e513;
                        let _e514 = (*n_2);
                        param_23 = _e514;
                        let _e515 = (*dpdx_2);
                        param_24 = _e515;
                        let _e516 = (*dpdy_2);
                        param_25 = _e516;
                        let _e517 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e517;
                    } else {
                        local_17 = 1f;
                    }
                    let _e518 = local_17;
                    let _e519 = f_1;
                    v_1 = mix(_e506, _e518, _e519);
                }
                let _e521 = v_1;
                return _e521;
            }
            let _e522 = split;
            previous = _e522;
            continue;
        } else {
            break;
        }
        continuing {
            let _e523 = i_1;
            i_1 = (_e523 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e436 = (*uv_2);
    let _e437 = textureSample(shadowMapTexture, shadowMapSampler, _e436);
    d_13 = _e437.x;
    let _e439 = entersSurface_u0028_();
    if _e439 {
        let _e440 = (*z_1);
        let _e441 = d_13;
        let _e443 = (*range);
        param_26 = ((_e440 - _e441) * _e443);
        let _e445 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e445;
    } else {
        let _e446 = (*z_1);
        let _e447 = d_13;
        local_18 = step(_e446, _e447);
    }
    let _e449 = local_18;
    return _e449;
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

    let _e454 = (*p_5);
    let _e456 = (*p_5);
    edge = min(_e454.xy, (vec2(1f) - _e456.xy));
    let _e462 = edge[0u];
    let _e464 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e462, _e464));
    let _e467 = fade;
    let _e468 = (_e467 == 0f);
    phi_555_ = _e468;
    if !(_e468) {
        let _e471 = (*p_5)[2u];
        phi_555_ = (_e471 < 0f);
    }
    let _e474 = phi_555_;
    phi_562_ = _e474;
    if !(_e474) {
        let _e477 = (*p_5)[2u];
        phi_562_ = (_e477 > 1f);
    }
    let _e480 = phi_562_;
    if _e480 {
        return 1f;
    }
    let _e481 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e481)));
    let _e487 = (*p_5)[2u];
    z_2 = (_e487 - 0.00024f);
    range_1 = 0f;
    let _e492 = unnamed.drawLightProjection[0][2u];
    let _e496 = unnamed.drawLightProjection[1][2u];
    let _e500 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e492, _e496, _e500)), 0.000001f));
    let _e505 = z_2;
    param_27 = _e505;
    let _e506 = (*p_5);
    param_28 = _e506.xy;
    let _e508 = range_1;
    param_29 = _e508;
    let _e509 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e509;
    let _e510 = d_14;
    a_1 = (_e510 * vec2<f32>(0.53f, 1.23f));
    let _e512 = d_14;
    b = (_e512 * vec2<f32>(1.23f, -0.53f));
    let _e514 = (*p_5);
    let _e516 = a_1;
    let _e518 = z_2;
    param_30 = _e518;
    param_31 = (_e514.xy + _e516);
    let _e519 = range_1;
    param_32 = _e519;
    let _e520 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e521 = (*p_5);
    let _e523 = a_1;
    let _e525 = z_2;
    param_33 = _e525;
    param_34 = (_e521.xy - _e523);
    let _e526 = range_1;
    param_35 = _e526;
    let _e527 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e529 = v_2;
    v_2 = (_e529 + (_e520 + _e527));
    let _e531 = (*p_5);
    let _e533 = b;
    let _e535 = z_2;
    param_36 = _e535;
    param_37 = (_e531.xy + _e533);
    let _e536 = range_1;
    param_38 = _e536;
    let _e537 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e538 = (*p_5);
    let _e540 = b;
    let _e542 = z_2;
    param_39 = _e542;
    param_40 = (_e538.xy - _e540);
    let _e543 = range_1;
    param_41 = _e543;
    let _e544 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e546 = v_2;
    v_2 = (_e546 + (_e537 + _e544));
    let _e548 = v_2;
    let _e550 = fade;
    return mix(1f, (_e548 * 0.2f), _e550);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e439 = (*at);
    (*at) = clamp(_e439, 0f, 8f);
    let _e441 = (*at);
    k_1 = min(i32(_e441), 7i);
    let _e444 = k_1;
    if (_e444 == 0i) {
        local_19 = 0f;
    } else {
        let _e446 = k_1;
        if (_e446 <= 4i) {
            let _e448 = k_1;
            let _e451 = (*smokeNear)[(_e448 - 1i)];
            local_20 = _e451;
        } else {
            let _e452 = k_1;
            let _e455 = (*smokeFar)[(_e452 - 5i)];
            local_20 = _e455;
        }
        let _e456 = local_20;
        local_19 = _e456;
    }
    let _e457 = local_19;
    before = _e457;
    let _e458 = k_1;
    if (_e458 < 4i) {
        let _e460 = k_1;
        let _e462 = (*smokeNear)[_e460];
        local_21 = _e462;
    } else {
        let _e463 = k_1;
        let _e466 = (*smokeFar)[(_e463 - 4i)];
        local_21 = _e466;
    }
    let _e467 = local_21;
    smokeAfter = _e467;
    let _e468 = before;
    let _e469 = smokeAfter;
    let _e470 = (*at);
    let _e471 = k_1;
    return exp(-(mix(_e468, _e469, (_e470 - f32(_e471)))));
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
        let _e452 = unnamed_1.smokeMap[3i][2u];
        phi_2428_ = (_e452 < 0.5f);
    }
    let _e455 = phi_2428_;
    if _e455 {
        return 1f;
    }
    let _e458 = unnamed_1.smokeMap[2i];
    let _e459 = (*p_6);
    at_1 = dot(_e458, vec4<f32>(_e459.x, _e459.y, _e459.z, 1f));
    let _e467 = unnamed_1.smokeMap[0i];
    let _e468 = (*p_6);
    let _e476 = unnamed_1.smokeMap[1i];
    let _e477 = (*p_6);
    uv_3 = vec2<f32>(dot(_e467, vec4<f32>(_e468.x, _e468.y, _e468.z, 1f)), dot(_e476, vec4<f32>(_e477.x, _e477.y, _e477.z, 1f)));
    let _e484 = at_1;
    let _e485 = (_e484 <= 0f);
    phi_2467_ = _e485;
    if !(_e485) {
        let _e487 = uv_3;
        phi_2467_ = any((_e487 < vec2<f32>(0f, 0f)));
    }
    let _e491 = phi_2467_;
    phi_2478_ = _e491;
    if !(_e491) {
        let _e493 = uv_3;
        let _e497 = unnamed_1.smokeMap[3i][1u];
        phi_2478_ = any((_e493 >= vec2((_e497 - 1f))));
    }
    let _e503 = phi_2478_;
    if _e503 {
        return 1f;
    }
    let _e504 = uv_3;
    a_2 = vec2<i32>(_e504);
    side = vec2<i32>(2i, 1i);
    let _e509 = unnamed_1.smokeMap[3i][0u];
    let _e512 = a_2;
    let _e513 = side;
    corner = (vec2<i32>(i32(_e509), 0i) + (_e512 * _e513));
    let _e516 = uv_3;
    let _e517 = a_2;
    f_2 = (_e516 - vec2<f32>(_e517));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e520 = n_3;
        if (_e520 < 4i) {
            let _e522 = n_3;
            let _e524 = n_3;
            smokeStep = vec2<i32>((_e522 & 1i), (_e524 >> u32(1i)));
            let _e528 = corner;
            let _e529 = smokeStep;
            let _e530 = side;
            texel_1 = (_e528 + (_e529 * _e530));
            let _e534 = smokeStep[0u];
            if (_e534 == 1i) {
                let _e537 = f_2[0u];
                local_22 = _e537;
            } else {
                let _e539 = f_2[0u];
                local_22 = (1f - _e539);
            }
            let _e541 = local_22;
            let _e543 = smokeStep[1u];
            if (_e543 == 1i) {
                let _e546 = f_2[1u];
                local_23 = _e546;
            } else {
                let _e548 = f_2[1u];
                local_23 = (1f - _e548);
            }
            let _e550 = local_23;
            share = (_e541 * _e550);
            let _e552 = share;
            let _e553 = texel_1;
            let _e554 = textureLoad(localLightDataTexture, _e553, 0i);
            let _e556 = smokeNear_1;
            smokeNear_1 = (_e556 + (_e554 * _e552));
            let _e558 = share;
            let _e559 = texel_1;
            let _e561 = textureLoad(localLightDataTexture, (_e559 + vec2<i32>(1i, 0i)), 0i);
            let _e563 = smokeFar_1;
            smokeFar_1 = (_e563 + (_e561 * _e558));
            continue;
        } else {
            break;
        }
        continuing {
            let _e565 = n_3;
            n_3 = (_e565 + 1i);
        }
    }
    let _e567 = smokeNear_1;
    param_42 = _e567;
    let _e568 = smokeFar_1;
    param_43 = _e568;
    let _e569 = at_1;
    param_44 = _e569;
    let _e570 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e570;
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
        let _e446 = (*layer)[1u];
        phi_2164_ = (_e446 <= 0f);
    }
    let _e449 = phi_2164_;
    phi_2171_ = _e449;
    if !(_e449) {
        let _e452 = (*map)[3u];
        phi_2171_ = (_e452 <= 0f);
    }
    let _e455 = phi_2171_;
    phi_2178_ = _e455;
    if !(_e455) {
        let _e458 = (*l_1)[1u];
        phi_2178_ = (_e458 <= 0.01f);
    }
    let _e461 = phi_2178_;
    if _e461 {
        return 1f;
    }
    let _e463 = (*p_7)[1u];
    let _e465 = (*layer)[0u];
    let _e468 = (*layer)[1u];
    h = max(((_e463 - _e465) / _e468), 0f);
    let _e471 = h;
    if (_e471 >= 1f) {
        return 1f;
    }
    let _e473 = (*p_7);
    let _e475 = (*l_1);
    let _e478 = (*layer)[0u];
    let _e480 = (*p_7)[1u];
    let _e483 = (*l_1)[1u];
    let _e487 = (*layer);
    let _e491 = (*map)[0u];
    at_2 = ((((_e473.xz + (_e475.xz * ((_e478 - _e480) / _e483))) - _e487.zw) * _e491) - vec2(0.5f));
    let _e495 = at_2;
    side_1 = abs(((_e495 / vec2(127.5f)) - vec2(1f)));
    let _e502 = side_1[0u];
    let _e504 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e502, _e504)));
    let _e509 = (*map)[2u];
    light_2 = _e509;
    let _e510 = inside;
    if (_e510 > 0f) {
        let _e512 = at_2;
        let _e515 = (*map)[1u];
        texel_2 = (vec2<i32>(_e512) + vec2<i32>(i32(_e515), 0i));
        let _e519 = at_2;
        f_3 = fract(_e519);
        let _e521 = texel_2;
        let _e522 = textureLoad(localLightDataTexture, _e521, 0i);
        let _e523 = texel_2;
        let _e525 = textureLoad(localLightDataTexture, (_e523 + vec2<i32>(1i, 0i)), 0i);
        let _e527 = f_3[0u];
        let _e530 = texel_2;
        let _e532 = textureLoad(localLightDataTexture, (_e530 + vec2<i32>(0i, 1i)), 0i);
        let _e533 = texel_2;
        let _e535 = textureLoad(localLightDataTexture, (_e533 + vec2<i32>(1i, 1i)), 0i);
        let _e537 = f_3[0u];
        let _e541 = f_3[1u];
        depth_1 = mix(mix(_e522, _e525, vec4(_e527)), mix(_e532, _e535, vec4(_e537)), vec4(_e541));
        let _e544 = h;
        part = i32((4f * _e544));
        let _e547 = light_2;
        let _e548 = part;
        let _e550 = depth_1[_e548];
        let _e551 = part;
        if (_e551 < 3i) {
            let _e553 = part;
            let _e556 = depth_1[(_e553 + 1i)];
            local_24 = _e556;
        } else {
            local_24 = 0f;
        }
        let _e557 = local_24;
        let _e558 = h;
        let _e564 = inside;
        light_2 = mix(_e547, exp(-(mix(_e550, _e557, fract((4f * _e558))))), _e564);
    }
    let _e566 = light_2;
    let _e568 = (*map)[3u];
    return mix(1f, _e566, _e568);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e434 = (*v_3);
    let _e435 = (*v_3);
    length2_ = dot(_e434, _e435);
    let _e437 = length2_;
    if (_e437 > 0.00000000000000000001f) {
        let _e439 = (*v_3);
        let _e440 = length2_;
        local_25 = (_e439 * inverseSqrt(_e440));
    } else {
        let _e443 = (*fallback);
        local_25 = _e443;
    }
    let _e444 = local_25;
    return _e444;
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

    let _e472 = unnamed.sun;
    param_45 = _e472.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e474 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e474;
    let _e475 = world_1;
    param_47 = _e475;
    let _e476 = l_2;
    param_48 = _e476;
    let _e478 = unnamed_1.cloudLayer;
    param_49 = _e478;
    let _e480 = unnamed_1.cloudMap;
    param_50 = _e480;
    let _e481 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e481;
    let _e482 = world_1;
    let _e483 = smokeBall;
    let _e487 = smokeBall[3u];
    let _e488 = l_2;
    param_51 = ((_e482 + _e483.xyz) + (_e488 * _e487));
    let _e491 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e492 = clouds;
    clouds = (_e492 * _e491);
    phi_2860_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e497 = unnamed_1.cascadeView[3u];
        phi_2860_ = (_e497 < 0.5f);
    }
    let _e500 = phi_2860_;
    if _e500 {
        let _e502 = unnamed.drawLightProjection;
        let _e503 = world_1;
        let _e504 = surfaceNormal_1;
        let _e506 = (_e503 + (_e504 * 0.022f));
        shadowCoord = (_e502 * vec4<f32>(_e506.x, _e506.y, _e506.z, 1f)).xyz;
        let _e513 = shadowCoord;
        let _e517 = ((_e513.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e517.x;
        shadowCoord[1u] = _e517.y;
        let _e522 = entersSurface_u0028_();
        if _e522 {
            let _e524 = unnamed.drawLightProjection;
            let _e525 = world_1;
            let _e526 = shadowOffset;
            let _e527 = (_e525 + _e526);
            param_52 = (((_e524 * vec4<f32>(_e527.x, _e527.y, _e527.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e536 = visibility_u0028_vf3_u003b((&param_52));
            let _e537 = clouds;
            return (_e536 * _e537);
        }
        let _e539 = (*through);
        if (_e539 > 0f) {
            let _e541 = shadowCoord;
            let _e543 = unnamed.drawLightProjection;
            let _e544 = l_2;
            let _e545 = (*through);
            let _e546 = (_e544 * _e545);
            param_53 = (_e541 + ((_e543 * vec4<f32>(_e546.x, _e546.y, _e546.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e555 = visibility_u0028_vf3_u003b((&param_53));
            let _e556 = clouds;
            return (_e555 * _e556);
        }
        let _e558 = shadowCoord;
        param_54 = _e558;
        let _e559 = visibility_u0028_vf3_u003b((&param_54));
        let _e560 = clouds;
        return (_e559 * _e560);
    }
    let _e562 = (*n_4);
    let _e563 = l_2;
    if (dot(_e562, _e563) < 0f) {
        let _e566 = (*n_4);
        local_26 = -(_e566);
    } else {
        let _e568 = (*n_4);
        local_26 = _e568;
    }
    let _e569 = local_26;
    b_1 = _e569;
    let _e570 = entersSurface_u0028_();
    lightEnters_1 = _e570;
    let _e571 = lightEnters_1;
    if _e571 {
        let _e572 = world_1;
        let _e573 = shadowOffset;
        param_55 = (_e572 + _e573);
        let _e575 = l_2;
        param_56 = _e575;
        let _e576 = (*dpdx_3);
        param_57 = _e576;
        let _e577 = (*dpdy_3);
        param_58 = _e577;
        let _e578 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e579 = clouds;
        return (_e578 * _e579);
    }
    let _e581 = (*through);
    if (_e581 > 0f) {
        let _e583 = world_1;
        let _e584 = l_2;
        let _e585 = (*through);
        param_59 = (_e583 + (_e584 * _e585));
        let _e588 = b_1;
        param_60 = _e588;
        let _e589 = (*dpdx_3);
        param_61 = _e589;
        let _e590 = (*dpdy_3);
        param_62 = _e590;
        let _e591 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e592 = clouds;
        return (_e591 * _e592);
    }
    let _e594 = world_1;
    param_63 = _e594;
    let _e595 = b_1;
    param_64 = _e595;
    let _e596 = (*dpdx_3);
    param_65 = _e596;
    let _e597 = (*dpdy_3);
    param_66 = _e597;
    let _e598 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e598;
    let _e599 = mapped;
    if (_e599 > 0f) {
        let _e601 = mapped;
        let _e602 = world_1;
        param_67 = _e602;
        let _e603 = b_1;
        param_68 = _e603;
        let _e604 = l_2;
        param_69 = _e604;
        let _e605 = (*dpdx_3);
        param_70 = _e605;
        let _e606 = (*dpdy_3);
        param_71 = _e606;
        let _e607 = (*depthSlope_1);
        param_72 = _e607;
        let _e608 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e610 = clouds;
        local_27 = ((_e601 * _e608) * _e610);
    } else {
        local_27 = 0f;
    }
    let _e612 = local_27;
    return _e612;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e431 = (*c_2);
    (*c_2) = clamp(_e431, vec3(0f), vec3(1f));
    let _e435 = (*c_2);
    let _e440 = (*c_2);
    let _e442 = (*c_2);
    return select(((pow(_e435, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e440 * 12.92f), (_e442 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e434 = unnamed_1.bakedLight[0i];
    let _e437 = (*x);
    let _e438 = (*y);
    let _e441 = textureLoad(environmentMapTexture, (vec2<i32>(_e434.xy) + vec2<i32>(_e437, _e438)), 0i);
    return _e441;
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

    let _e453 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e453.xyz);
    phi_5189_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e460 = unnamed_1.bakedLight[0i][2u];
        phi_5189_ = (_e460 < 0.5f);
    }
    let _e463 = phi_5189_;
    phi_5196_ = _e463;
    if !(_e463) {
        let _e466 = count_2[0u];
        phi_5196_ = (_e466 < 1i);
    }
    let _e469 = phi_5196_;
    if _e469 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e470 = world_1;
    let _e473 = unnamed_1.bakedLight[1i];
    let _e478 = unnamed_1.bakedLight[2i];
    cell = ((_e470 - _e473.xyz) / _e478.xyz);
    let _e481 = count_2;
    last = vec3<f32>((_e481 - vec3(1i)));
    let _e485 = cell;
    let _e487 = cell;
    let _e488 = last;
    beyond = max(-(_e485), (_e487 - _e488));
    let _e492 = beyond[0u];
    let _e494 = beyond[1u];
    let _e496 = beyond[2u];
    if (max(_e492, max(_e494, _e496)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e500 = cell;
    let _e504 = last;
    at_3 = vec3<i32>(clamp(floor((_e500 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e504));
    let _e510 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e510) / 8i);
    let _e514 = at_3[2u];
    let _e516 = count_2[1u];
    let _e519 = at_3[1u];
    let _e522 = count_2[0u];
    let _e525 = at_3[0u];
    index = ((((_e514 * _e516) + _e519) * _e522) + _e525);
    let _e527 = index;
    let _e528 = columns;
    x_1 = ((_e527 - (i32(floor((f32(_e527) / f32(_e528)))) * _e528)) * 8i);
    let _e540 = unnamed_1.bakedLight[1i][3u];
    let _e542 = index;
    let _e543 = columns;
    y_1 = (i32(_e540) + ((_e542 / _e543) * 9i));
    let _e547 = x_1;
    param_73 = (_e547 + 3i);
    let _e549 = y_1;
    param_74 = _e549;
    let _e550 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e550.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e553 = (*n_5);
    across = vec4<f32>(1f, _e553.x, _e553.y, _e553.z);
    let _e558 = x_1;
    param_75 = _e558;
    let _e559 = y_1;
    param_76 = _e559;
    let _e560 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e561 = across;
    let _e563 = x_1;
    param_77 = (_e563 + 1i);
    let _e565 = y_1;
    param_78 = _e565;
    let _e566 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e567 = across;
    let _e569 = x_1;
    param_79 = (_e569 + 2i);
    let _e571 = y_1;
    param_80 = _e571;
    let _e572 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e573 = across;
    light_3 = vec3<f32>(dot(_e560, _e561), dot(_e566, _e567), dot(_e572, _e573));
    let _e576 = light_3;
    let _e580 = unnamed_1.skyLight[1i];
    let _e585 = unnamed.sun[3u];
    param_81 = ((max(_e576, vec3<f32>(0f, 0f, 0f)) * _e580.xyz) * _e585);
    let _e587 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e587;
}

fn debugDraw_u0028_() -> i32 {
    let _e431 = surfaceMode[2u];
    return i32(_e431);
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
    let _e445 = (*view);
    if (_e445 == 1i) {
        let _e447 = (*base);
        param_82 = _e447;
        let _e448 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e448;
    } else {
        let _e449 = (*view);
        if (_e449 == 2i) {
            let _e451 = (*n_6);
            c_3 = clamp(((_e451 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e458 = (*view);
            if (_e458 == 3i) {
                let _e460 = (*roughness);
                c_3 = vec3(_e460);
            } else {
                let _e462 = (*view);
                if (_e462 == 4i) {
                    let _e464 = world_1;
                    let _e466 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e464, _e466.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e475 = (*view);
                    if (_e475 == 5i) {
                        let _e477 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e477 + 1i)) * 10368889u) & 16777215u);
                        let _e482 = id;
                        let _e486 = id;
                        let _e491 = id;
                        c_3 = (vec3<f32>(f32((_e482 >> u32(16i))), f32(((_e486 >> u32(8i)) & 255u)), f32((_e491 & 255u))) / vec3(255f));
                    } else {
                        let _e497 = (*view);
                        if (_e497 == 6i) {
                            let _e499 = (*direct);
                            param_83 = _e499;
                            let _e500 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e500;
                        } else {
                            let _e501 = (*view);
                            if (_e501 == 7i) {
                                let _e503 = (*indirect);
                                param_84 = _e503;
                                let _e504 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e504;
                            } else {
                                let _e505 = (*view);
                                if (_e505 == 8i) {
                                    let _e507 = (*reflection);
                                    param_85 = _e507;
                                    let _e508 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e508;
                                } else {
                                    let _e509 = (*view);
                                    if (_e509 == 9i) {
                                        let _e511 = (*shadow);
                                        c_3 = vec3(_e511);
                                    } else {
                                        let _e513 = (*view);
                                        if (_e513 == 12i) {
                                            let _e515 = (*n_6);
                                            param_86 = _e515;
                                            let _e516 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e516;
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
    let _e517 = c_3;
    return vec4<f32>(_e517.x, _e517.y, _e517.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e435 = unnamed.sun[3u];
    let _e436 = (*c_4);
    (*c_4) = (_e436 * _e435);
    let _e438 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e438 - vec3(0.68f)));
    let _e442 = (*c_4);
    let _e444 = toe;
    let _e446 = toe;
    (*c_4) = (min(_e442, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e444 * 0.34f) / (_e446 + vec3(0.34f))));
    let _e451 = (*c_4);
    (*c_4) = (((_e451 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e457 = (*c_4);
    let _e460 = (*c_4);
    (*c_4) = mix(vec3(dot(_e457, vec3<f32>(0.24f, 0.67f, 0.09f))), _e460, vec3(1.11f));
    let _e464 = (*c_4)[2u];
    let _e468 = (*c_4);
    (*c_4) = (_e468 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e464))));
    let _e470 = (*c_4);
    let _e471 = (*ndc_1);
    let _e472 = (*ndc_1);
    return (_e470 * (1f - (0.105f * dot(_e471, _e472))));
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

    let _e443 = (*dir)[1u];
    up = max(_e443, 0f);
    let _e446 = unnamed.fog;
    let _e448 = up;
    c_5 = mix(_e446.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e448)));
    let _e452 = c_5;
    let _e453 = up;
    c_5 = mix(_e452, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e453)));
    let _e457 = (*light_4);
    halo = pow(_e457, 9f);
    let _e459 = halo;
    let _e461 = c_5;
    c_5 = (_e461 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e459));
    let _e463 = (*dir);
    let _e465 = up;
    let _e471 = unnamed.camera[3u];
    st = ((_e463.xz * (1.65f / (_e465 + 0.085f))) + vec2<f32>((_e471 * 0.009f), 0f));
    let _e475 = st;
    param_87 = _e475;
    let _e476 = noise2_u0028_vf2_u003b((&param_87));
    let _e478 = st;
    param_88 = (_e478 * 2.15f);
    let _e480 = noise2_u0028_vf2_u003b((&param_88));
    let _e483 = st;
    param_89 = (_e483 * 5.2f);
    let _e485 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e476) + (0.29f * _e480)) + (0.16f * _e485));
    let _e488 = cloud;
    let _e490 = up;
    cover = (smoothstep(0.48f, 0.72f, _e488) * smoothstep(0.015f, 0.19f, _e490));
    let _e493 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e493)));
    let _e497 = c_5;
    let _e498 = cloudTint;
    let _e499 = halo;
    let _e502 = cover;
    c_5 = mix(_e497, (_e498 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e499)), vec3((_e502 * 0.85f)));
    let _e506 = (*light_4);
    let _e509 = (*light_4);
    let _e514 = c_5;
    c_5 = (_e514 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e506, 74f) * 0.55f) + (0.62f * pow(_e509, 580f)))));
    let _e516 = c_5;
    let _e517 = (*light_4);
    return (_e516 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e517)));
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

    let _e439 = screenPosition[3u];
    reach_1 = _e439;
    let _e440 = reach_1;
    if (_e440 <= 0f) {
        return 1f;
    }
    let _e442 = screenPosition;
    let _e445 = screenPosition[2u];
    ndc_2 = (_e442.xy / vec2(_e445));
    let _e448 = ndc_2;
    uv_4 = ((_e448 * 0.5f) + vec2(0.5f));
    let _e453 = uv_4[1u];
    uv_4[1u] = (1f - _e453);
    let _e456 = uv_4;
    let _e457 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e456, 0f);
    d_15 = _e457.x;
    let _e459 = d_15;
    if (_e459 <= 0f) {
        return 1f;
    }
    let _e462 = unnamed_1.cameraInverse;
    let _e463 = ndc_2;
    let _e464 = d_15;
    hit_1 = (_e462 * vec4<f32>(_e463.x, _e463.y, _e464, 1f));
    let _e470 = hit_1[3u];
    let _e471 = hit_1;
    let _e474 = (_e471.xyz / vec3(_e470));
    hit_1[0u] = _e474.x;
    hit_1[1u] = _e474.y;
    hit_1[2u] = _e474.z;
    let _e481 = hit_1;
    let _e483 = world_1;
    behind = (_e481.xyz - _e483);
    let _e485 = behind;
    let _e486 = world_1;
    let _e488 = unnamed.camera;
    if (dot(_e485, (_e486 - _e488.xyz)) > 0f) {
        let _e493 = behind;
        local_28 = length(_e493);
    } else {
        local_28 = 0f;
    }
    let _e495 = local_28;
    gap_2 = _e495;
    let _e496 = reach_1;
    let _e497 = gap_2;
    return smoothstep(0f, _e496, _e497);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e431 = surfaceMode[3u];
    return i32(_e431);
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

    let _e441 = unnamed.fog[3u];
    if (_e441 <= 0f) {
        let _e443 = (*c_6);
        return _e443;
    }
    let _e444 = world_1;
    let _e446 = unnamed.camera;
    path = (_e444 - _e446.xyz);
    let _e449 = path;
    dist = length(_e449);
    let _e451 = path;
    let _e452 = dist;
    let _e457 = unnamed.sun;
    light_5 = max(0f, dot((_e451 / vec3(max(_e452, 0.001f))), _e457.xyz));
    let _e463 = unnamed.fog[3u];
    let _e465 = dist;
    let _e470 = world_1[1u];
    air = (1f - exp(((-(_e463) * max(0f, (_e465 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e470 * 0.05f)), 0f, 1f))))));
    let _e479 = light_5;
    param_90 = _e479;
    let _e480 = hazeColor_u0028_f1_u003b((&param_90));
    let _e481 = light_5;
    param_91 = _e481;
    let _e482 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e480 + _e482);
    let _e484 = (*c_6);
    let _e485 = airColor;
    param_92 = _e485;
    let _e486 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e487 = air;
    return mix(_e484, _e486, vec3(_e487));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e436 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e436);
    let _e438 = side_2;
    let _e440 = (*at_4);
    (*at_4) = (_e440 & vec2((_e438 - 1i)));
    let _e443 = (*layer_1);
    let _e444 = side_2;
    let _e450 = (*at_4)[0u];
    let _e455 = (*at_4)[1u];
    let _e457 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e443 * (_e444 >> u32(2i)))) + (_e450 >> u32(2i))), _e455), 0i);
    let _e459 = (*at_4)[0u];
    let _e460 = (_e459 & 3i);
    return select(select(select(_e457[0i], _e457[1i], (1i == _e460)), _e457[2i], (2i == _e460)), _e457[3i], (3i == _e460));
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

    let _e451 = (*layer_2);
    if (_e451 == 0i) {
        let _e456 = unnamed_1.rainMap[2i][2u];
        local_29 = _e456;
    } else {
        let _e460 = unnamed_1.rainMap[2i][3u];
        local_29 = _e460;
    }
    let _e461 = local_29;
    if (_e461 < 0.5f) {
        return 0f;
    }
    let _e463 = (*layer_2);
    let _e466 = unnamed_1.rainMap[_e463];
    window = _e466;
    let _e467 = (*p_8);
    let _e469 = window;
    let _e472 = (*p_8)[1u];
    let _e478 = unnamed_1.rainMap[2i][0u];
    let _e481 = (*n_7);
    at_5 = ((((_e467.xz + (_e469.zw * _e472)) / vec2(_e478)) + (_e481.xz * 1.5f)) - vec2(0.5f));
    let _e488 = (*p_8)[1u];
    let _e492 = unnamed_1.rainMap[2i][0u];
    let _e495 = (*n_7)[1u];
    height = (_e488 + ((1.5f * _e492) * _e495));
    let _e498 = at_5;
    first = floor(_e498);
    let _e500 = first;
    let _e501 = window;
    inside_1 = (_e500 - _e501.xy);
    let _e504 = inside_1;
    let _e506 = any((_e504 < vec2<f32>(0f, 0f)));
    phi_3236_ = _e506;
    if !(_e506) {
        let _e508 = inside_1;
        let _e512 = unnamed_1.rainMap[2i][1u];
        phi_3236_ = any((_e508 >= vec2((_e512 - 1f))));
    }
    let _e518 = phi_3236_;
    if _e518 {
        return 0f;
    }
    let _e519 = first;
    texel_3 = vec2<i32>(_e519);
    let _e521 = at_5;
    let _e522 = first;
    f_4 = (_e521 - _e522);
    let _e524 = texel_3;
    param_93 = _e524;
    let _e525 = (*layer_2);
    param_94 = _e525;
    let _e526 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e527 = texel_3;
    param_95 = (_e527 + vec2<i32>(1i, 0i));
    let _e529 = (*layer_2);
    param_96 = _e529;
    let _e530 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e531 = texel_3;
    param_97 = (_e531 + vec2<i32>(0i, 1i));
    let _e533 = (*layer_2);
    param_98 = _e533;
    let _e534 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e535 = texel_3;
    param_99 = (_e535 + vec2<i32>(1i, 1i));
    let _e537 = (*layer_2);
    param_100 = _e537;
    let _e538 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e526, _e530, _e534, _e538);
    let _e540 = above;
    let _e541 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e540 > vec4(_e541)));
    let _e546 = covered[0u];
    let _e548 = covered[1u];
    let _e550 = f_4[0u];
    let _e553 = covered[2u];
    let _e555 = covered[3u];
    let _e557 = f_4[0u];
    let _e560 = f_4[1u];
    return mix(mix(_e546, _e548, _e550), mix(_e553, _e555, _e557), _e560);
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

    let _e444 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e444);
    let _e448 = unnamed_1.weatherData[2i];
    let _e453 = unnamed_1.weatherData[3i][3u];
    slant = (_e448.xy / vec2(max(_e453, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e457 = i_2;
        if (_e457 < 8i) {
            let _e459 = i_2;
            let _e460 = count_3;
            if (_e459 >= _e460) {
                break;
            }
            let _e462 = i_2;
            let _e467 = unnamed_1.weatherData[(4i + (2i * _e462))];
            lo_1 = _e467.xyz;
            let _e469 = i_2;
            let _e474 = unnamed_1.weatherData[(5i + (2i * _e469))];
            hi_1 = _e474.xyz;
            let _e477 = lo_1[1u];
            let _e479 = (*p_9)[1u];
            h_1 = (_e477 - _e479);
            let _e481 = h_1;
            if (_e481 < 0f) {
                continue;
            }
            let _e483 = (*p_9);
            let _e485 = slant;
            let _e486 = h_1;
            q_14 = (_e483.xz - (_e485 * _e486));
            let _e490 = q_14[0u];
            let _e492 = lo_1[0u];
            let _e495 = hi_1[0u];
            let _e497 = q_14[0u];
            let _e501 = q_14[1u];
            let _e503 = lo_1[2u];
            let _e506 = hi_1[2u];
            let _e508 = q_14[1u];
            inside_2 = min(min((_e490 - _e492), (_e495 - _e497)), min((_e501 - _e503), (_e506 - _e508)));
            let _e512 = h_1;
            edge_1 = (0.08f + (0.03f * _e512));
            let _e515 = cover_1;
            let _e516 = edge_1;
            let _e518 = edge_1;
            let _e519 = inside_2;
            cover_1 = max(_e515, smoothstep(-(_e516), _e518, _e519));
            continue;
        } else {
            break;
        }
        continuing {
            let _e522 = i_2;
            i_2 = (_e522 + 1i);
        }
    }
    let _e524 = cover_1;
    return _e524;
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

    let _e446 = unnamed_1.weatherData[1i][2u];
    flash = _e446;
    let _e447 = flash;
    if (NO_WEATHER || (_e447 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e450 = world_1;
    param_101 = _e450;
    let _e451 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e452 = surfaceNormal_1;
    param_102 = _e452;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e453 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e454 = world_1;
    param_104 = _e454;
    param_105 = _e453;
    param_106 = 0i;
    let _e455 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e451, _e455);
    let _e457 = cover_2;
    open = (1f - (0.75f * _e457));
    let _e460 = flash;
    let _e461 = open;
    let _e465 = unnamed_1.weatherData[3i];
    let _e468 = (*base_1);
    let _e470 = (*metallic);
    let _e473 = (*ao);
    let _e476 = (*n_8)[1u];
    return (((((_e465.xyz * (_e460 * _e461)) * _e468) * (1f - _e470)) * _e473) * (0.35f + (0.65f * max(_e476, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e432 = (*uv_5);
    let _e433 = (*pitch);
    let _e438 = (*pitch);
    return ((vec2(1f) + (_e432 * (_e433 - 2f))) / vec2(_e438));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4248_: bool;

    let _e432 = (*ray);
    a_3 = abs(_e432);
    let _e435 = a_3[0u];
    let _e437 = a_3[1u];
    let _e438 = (_e435 >= _e437);
    phi_4248_ = _e438;
    if _e438 {
        let _e440 = a_3[0u];
        let _e442 = a_3[2u];
        phi_4248_ = (_e440 >= _e442);
    }
    let _e445 = phi_4248_;
    if _e445 {
        let _e447 = (*ray)[0u];
        return select(1i, 0i, (_e447 >= 0f));
    }
    let _e451 = a_3[1u];
    let _e453 = a_3[2u];
    if (_e451 >= _e453) {
        let _e456 = (*ray)[1u];
        return select(3i, 2i, (_e456 >= 0f));
    }
    let _e460 = (*ray)[2u];
    return select(5i, 4i, (_e460 >= 0f));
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

    let _e440 = (*d_16);
    param_107 = _e440;
    let _e441 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e441;
    let _e442 = face;
    if (_e442 < 2i) {
        let _e444 = face;
        if (_e444 == 0i) {
            let _e447 = (*d_16)[2u];
            local_30 = -(_e447);
        } else {
            let _e450 = (*d_16)[2u];
            local_30 = _e450;
        }
        let _e451 = local_30;
        let _e453 = (*d_16)[1u];
        let _e457 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e451, -(_e453)) / vec2(abs(_e457)));
    } else {
        let _e461 = face;
        if (_e461 < 4i) {
            let _e464 = (*d_16)[0u];
            let _e465 = face;
            if (_e465 == 2i) {
                let _e468 = (*d_16)[2u];
                local_31 = _e468;
            } else {
                let _e470 = (*d_16)[2u];
                local_31 = -(_e470);
            }
            let _e472 = local_31;
            let _e475 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e464, _e472) / vec2(abs(_e475)));
        } else {
            let _e479 = face;
            if (_e479 == 4i) {
                let _e482 = (*d_16)[0u];
                local_32 = _e482;
            } else {
                let _e484 = (*d_16)[0u];
                local_32 = -(_e484);
            }
            let _e486 = local_32;
            let _e488 = (*d_16)[1u];
            let _e492 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e486, -(_e488)) / vec2(abs(_e492)));
        }
    }
    let _e496 = face;
    let _e499 = st_1;
    param_108 = ((_e499 * 0.5f) + vec2(0.5f));
    let _e503 = (*pitch_1);
    param_109 = _e503;
    let _e504 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e496), 0f) + _e504);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, d_17: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_3: f32;
    var firstRow: f32;
    var i_3: i32;
    var at_6: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e440 = (*area_1)[2u];
    side_3 = _e440;
    firstRow = 0f;
    i_3 = 0i;
    loop {
        let _e441 = i_3;
        let _e442 = (*level);
        if (_e441 < _e442) {
            let _e444 = side_3;
            let _e446 = firstRow;
            firstRow = (_e446 + (_e444 + 2f));
            let _e448 = side_3;
            side_3 = max((0.5f * _e448), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e451 = i_3;
            i_3 = (_e451 + 1i);
        }
    }
    let _e453 = side_3;
    let _e455 = (*d_17);
    param_110 = _e455;
    param_111 = (_e453 + 2f);
    let _e456 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    let _e457 = side_3;
    at_6 = (_e456 * (_e457 + 2f));
    let _e460 = (*area_1);
    let _e463 = at_6[0u];
    let _e465 = at_6[1u];
    let _e466 = firstRow;
    let _e470 = textureDimensions(environmentMapTexture, 0i);
    let _e474 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e460.xy + vec2<f32>(_e463, (_e465 + _e466))) / vec2<f32>(vec2<i32>(_e470))), 0f);
    return _e474;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_4: i32;
    var shake: vec3<f32>;
    var early: f32;
    var mirrored: vec3<f32>;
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
    var angle: f32;
    var stride: f32;
    var k_2: i32;
    var d_18: vec3<f32>;
    var rayFar: f32;
    var reach_2: f32;
    var param_115: vec4<f32>;
    var param_116: vec3<f32>;
    var param_117: i32;
    var local_34: f32;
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
    var before_1: f32;
    var param_124: vec4<f32>;
    var param_125: vec3<f32>;
    var param_126: i32;
    var jump: bool;
    var further: f32;
    var param_127: vec4<f32>;
    var param_128: vec3<f32>;
    var param_129: i32;
    var earlier: f32;
    var param_130: vec4<f32>;
    var param_131: vec3<f32>;
    var param_132: i32;
    var coneWidth: f32;
    var local_35: f32;
    var param_133: vec4<f32>;
    var param_134: vec3<f32>;
    var param_135: i32;
    var level_1: f32;
    var light_6: vec3<f32>;
    var param_136: vec4<f32>;
    var param_137: vec3<f32>;
    var param_138: i32;
    var param_139: vec4<f32>;
    var param_140: vec3<f32>;
    var param_141: i32;
    var phi_7783_: bool;
    var phi_8137_: bool;
    var phi_8241_: bool;
    var phi_8272_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e513 = liveSum;
        return _e513;
    }
    let _e517 = unnamed_1.liveProbes[0i][0u];
    count_4 = i32(_e517);
    shake = vec3<f32>(0f, 0f, 0f);
    let _e522 = unnamed_1.liveProbes[0i][1u];
    if (_e522 > 0.5f) {
        let _e524 = gl_FragCoord_1;
        let _e529 = unnamed_1.liveProbes[0i][1u];
        early = fract((52.982918f * fract(dot((_e524.xy + vec2((5.588238f * _e529))), vec2<f32>(0.06711056f, 0.00583715f)))));
        let _e537 = early;
        let _e541 = unnamed_1.liveProbes[0i][1u];
        shake = ((fract((vec3(_e537) + (vec3<f32>(0f, 0.7548777f, 0.5698403f) * _e541))) * 2f) - vec3(1f));
    }
    let _e549 = (*r);
    mirrored = _e549;
    i_4 = 0i;
    loop {
        let _e550 = i_4;
        if (_e550 < 4i) {
            let _e552 = i_4;
            let _e553 = count_4;
            let _e554 = (_e552 >= _e553);
            phi_7783_ = _e554;
            if !(_e554) {
                let _e557 = liveSum[3u];
                phi_7783_ = (_e557 >= 1f);
            }
            let _e560 = phi_7783_;
            if _e560 {
                break;
            }
            let _e561 = i_4;
            let _e566 = unnamed_1.liveProbes[(1i + (3i * _e561))];
            shape = _e566;
            let _e567 = i_4;
            let _e572 = unnamed_1.liveProbes[(2i + (3i * _e567))];
            size_2 = _e572;
            let _e573 = i_4;
            let _e578 = unnamed_1.liveProbes[(3i + (3i * _e573))];
            area_2 = _e578;
            let _e579 = size_2;
            let _e581 = world_1;
            let _e582 = shape;
            inside_3 = (_e579.xyz - abs((_e581 - _e582.xyz)));
            let _e588 = inside_3[0u];
            let _e590 = inside_3[1u];
            let _e592 = inside_3[2u];
            margin = min(_e588, min(_e590, _e592));
            let _e595 = margin;
            if (_e595 <= 0f) {
                continue;
            }
            let _e598 = shape[3u];
            if (_e598 > 0f) {
                let _e600 = margin;
                let _e602 = shape[3u];
                local_33 = min((_e600 / _e602), 1f);
            } else {
                local_33 = 1f;
            }
            let _e605 = local_33;
            let _e607 = liveSum[3u];
            w = min(_e605, (1f - _e607));
            let _e610 = world_1;
            let _e611 = shape;
            from_ = (_e610 - _e611.xyz);
            let _e614 = from_;
            let _e615 = (*n_9);
            let _e616 = from_;
            start_1 = (_e614 + (_e615 * (0.02f + (0.01f * length(_e616)))));
            let _e622 = mirrored;
            let _e623 = shake;
            let _e626 = area_2[2u];
            (*r) = (_e622 + ((_e623 * 1.5f) / vec3(_e626)));
            let _e630 = (*r);
            let _e631 = (*n_9);
            let _e632 = mirrored;
            let _e633 = (*n_9);
            let _e636 = (*r);
            let _e637 = (*n_9);
            (*r) = normalize((_e630 + (_e631 * max((min(dot(_e632, _e633), 0.002f) - dot(_e636, _e637)), 0f))));
            let _e644 = start_1;
            away_1 = length(_e644);
            let _e646 = start_1;
            let _e647 = away_1;
            side_4 = (_e646 / vec3(_e647));
            let _e650 = (*r);
            let _e651 = (*r);
            let _e652 = side_4;
            let _e654 = side_4;
            across_1 = (_e650 - (_e654 * dot(_e651, _e652)));
            let _e657 = across_1;
            rayBend = length(_e657);
            let _e659 = rayBend;
            let _e660 = (*r);
            let _e661 = side_4;
            rayArc = atan2(_e659, dot(_e660, _e661));
            let _e664 = rayBend;
            let _e666 = across_1;
            across_1 = (_e666 / vec3(max(_e664, 0.0001f)));
            let _e669 = away_1;
            let _e670 = area_2;
            param_112 = _e670;
            let _e671 = side_4;
            param_113 = _e671;
            param_114 = 0i;
            let _e672 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
            open_1 = ((_e669 * _e672.w) < 1.04f);
            let _e676 = open_1;
            rayHidden = !(_e676);
            last_1 = 0f;
            hit_2 = -1f;
            let _e679 = area_2[2u];
            texel_4 = (3f / _e679);
            edge_2 = 0f;
            gap_3 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun = 0f;
            let _e681 = (*r);
            at_7 = _e681;
            angle = 0f;
            stride = 0.0125f;
            k_2 = 0i;
            loop {
                let _e682 = k_2;
                if (_e682 < 56i) {
                    let _e684 = last_1;
                    let _e685 = rayArc;
                    if (_e684 >= _e685) {
                        break;
                    }
                    let _e687 = last_1;
                    let _e688 = stride;
                    let _e689 = rayArc;
                    let _e690 = last_1;
                    let _e692 = k_2;
                    let _e698 = rayArc;
                    angle = min((_e687 + max(_e688, ((_e689 - _e690) / f32((56i - _e692))))), _e698);
                    let _e700 = angle;
                    let _e702 = side_4;
                    let _e704 = angle;
                    let _e706 = across_1;
                    d_18 = ((_e702 * cos(_e700)) + (_e706 * sin(_e704)));
                    let _e709 = away_1;
                    let _e710 = rayBend;
                    let _e712 = rayArc;
                    let _e713 = angle;
                    rayFar = ((_e709 * _e710) / max(sin((_e712 - _e713)), 0.00001f));
                    let _e718 = rayFar;
                    let _e719 = area_2;
                    param_115 = _e719;
                    let _e720 = d_18;
                    param_116 = _e720;
                    param_117 = 0i;
                    let _e721 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_115), (&param_116), (&param_117));
                    reach_2 = (_e718 * _e721.w);
                    let _e724 = reach_2;
                    if (_e724 > 1.02f) {
                        local_34 = 0.036f;
                    } else {
                        let _e726 = reach_2;
                        local_34 = clamp((0.36f * (1f - _e726)), 0.0125f, 0.0714f);
                    }
                    let _e730 = local_34;
                    stride = _e730;
                    let _e731 = reach_2;
                    if (_e731 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e733 = d_18;
                        at_7 = _e733;
                    } else {
                        let _e734 = open_1;
                        if _e734 {
                            let _e735 = last_1;
                            lo_2 = _e735;
                            let _e736 = angle;
                            hi_2 = _e736;
                            b_2 = 0i;
                            loop {
                                let _e737 = b_2;
                                if (_e737 < 5i) {
                                    let _e739 = lo_2;
                                    let _e740 = hi_2;
                                    mid = (0.5f * (_e739 + _e740));
                                    let _e743 = mid;
                                    let _e745 = side_4;
                                    let _e747 = mid;
                                    let _e749 = across_1;
                                    d_18 = ((_e745 * cos(_e743)) + (_e749 * sin(_e747)));
                                    let _e752 = away_1;
                                    let _e753 = rayBend;
                                    let _e755 = area_2;
                                    param_118 = _e755;
                                    let _e756 = d_18;
                                    param_119 = _e756;
                                    param_120 = 0i;
                                    let _e757 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_118), (&param_119), (&param_120));
                                    let _e760 = rayArc;
                                    let _e761 = mid;
                                    if (((_e752 * _e753) * _e757.w) > sin((_e760 - _e761))) {
                                        let _e765 = mid;
                                        hi_2 = _e765;
                                    } else {
                                        let _e766 = mid;
                                        lo_2 = _e766;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e767 = b_2;
                                    b_2 = (_e767 + 1i);
                                }
                            }
                            let _e769 = hi_2;
                            let _e770 = texel_4;
                            let _e773 = side_4;
                            let _e775 = hi_2;
                            let _e776 = texel_4;
                            let _e779 = across_1;
                            let _e782 = area_2;
                            param_121 = _e782;
                            param_122 = ((_e773 * cos((_e769 + _e770))) + (_e779 * sin((_e775 + _e776))));
                            param_123 = 0i;
                            let _e783 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_121), (&param_122), (&param_123));
                            beyond_1 = _e783.w;
                            let _e785 = away_1;
                            let _e786 = hi_2;
                            let _e789 = rayArc;
                            let _e790 = hi_2;
                            rayRun = ((_e785 * sin(_e786)) / max(sin((_e789 - _e790)), 0.00001f));
                            let _e795 = hi_2;
                            let _e796 = texel_4;
                            let _e799 = side_4;
                            let _e801 = hi_2;
                            let _e802 = texel_4;
                            let _e805 = across_1;
                            at_7 = ((_e799 * cos((_e795 - _e796))) + (_e805 * sin((_e801 - _e802))));
                            let _e808 = area_2;
                            param_124 = _e808;
                            let _e809 = at_7;
                            param_125 = _e809;
                            param_126 = 0i;
                            let _e810 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_124), (&param_125), (&param_126));
                            before_1 = _e810.w;
                            let _e812 = before_1;
                            let _e813 = beyond_1;
                            jump = (_e812 <= (0.85f * _e813));
                            let _e816 = jump;
                            let _e817 = !(_e816);
                            phi_8137_ = _e817;
                            if _e817 {
                                let _e818 = before_1;
                                let _e819 = beyond_1;
                                phi_8137_ = (_e818 < (0.97f * _e819));
                            }
                            let _e823 = phi_8137_;
                            if _e823 {
                                let _e824 = hi_2;
                                let _e825 = texel_4;
                                let _e829 = side_4;
                                let _e831 = hi_2;
                                let _e832 = texel_4;
                                let _e836 = across_1;
                                let _e839 = area_2;
                                param_127 = _e839;
                                param_128 = ((_e829 * cos((_e824 + (2f * _e825)))) + (_e836 * sin((_e831 + (2f * _e832)))));
                                param_129 = 0i;
                                let _e840 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_127), (&param_128), (&param_129));
                                further = _e840.w;
                                let _e842 = hi_2;
                                let _e843 = texel_4;
                                let _e847 = side_4;
                                let _e849 = hi_2;
                                let _e850 = texel_4;
                                let _e854 = across_1;
                                let _e857 = area_2;
                                param_130 = _e857;
                                param_131 = ((_e847 * cos((_e842 - (2f * _e843)))) + (_e854 * sin((_e849 - (2f * _e850)))));
                                param_132 = 0i;
                                let _e858 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_130), (&param_131), (&param_132));
                                earlier = _e858.w;
                                let _e860 = beyond_1;
                                let _e861 = before_1;
                                let _e863 = further;
                                let _e864 = beyond_1;
                                let _e867 = before_1;
                                let _e868 = earlier;
                                jump = ((_e860 - _e861) > (3f * max(abs((_e863 - _e864)), abs((_e867 - _e868)))));
                            }
                            let _e874 = jump;
                            if !(_e874) {
                                let _e876 = hi_2;
                                let _e878 = side_4;
                                let _e880 = hi_2;
                                let _e882 = across_1;
                                at_7 = ((_e878 * cos(_e876)) + (_e882 * sin(_e880)));
                                let _e885 = rayRun;
                                hit_2 = _e885;
                                break;
                            }
                            open_1 = false;
                            let _e886 = hi_2;
                            edge_2 = _e886;
                            let _e887 = beyond_1;
                            edgeFar = (1f / max(_e887, 0.0001f));
                            let _e890 = away_1;
                            let _e891 = rayBend;
                            let _e893 = rayArc;
                            let _e894 = hi_2;
                            let _e899 = edgeFar;
                            gap_3 = (((_e890 * _e891) / max(sin((_e893 - _e894)), 0.00001f)) - _e899);
                        }
                    }
                    let _e901 = open_1;
                    let _e902 = !(_e901);
                    phi_8241_ = _e902;
                    if _e902 {
                        let _e903 = gap_3;
                        let _e904 = angle;
                        let _e905 = edge_2;
                        let _e908 = edgeFar;
                        phi_8241_ = (_e903 < min(((0.7f * (_e904 - _e905)) * _e908), 1f));
                    }
                    let _e913 = phi_8241_;
                    if _e913 {
                        let _e914 = edge_2;
                        let _e915 = texel_4;
                        let _e918 = side_4;
                        let _e920 = edge_2;
                        let _e921 = texel_4;
                        let _e924 = across_1;
                        at_7 = ((_e918 * cos((_e914 + _e915))) + (_e924 * sin((_e920 + _e921))));
                        let _e927 = rayRun;
                        hit_2 = _e927;
                        break;
                    }
                    let _e928 = angle;
                    last_1 = _e928;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e929 = k_2;
                    k_2 = (_e929 + 1i);
                }
            }
            let _e931 = rayHidden;
            phi_8272_ = _e931;
            if !(_e931) {
                let _e933 = open_1;
                let _e935 = hit_2;
                phi_8272_ = (!(_e933) && (_e935 < 0f));
            }
            let _e939 = phi_8272_;
            if _e939 {
                let _e940 = (*roughness_1);
                local_35 = max(_e940, 0.5f);
            } else {
                let _e942 = (*roughness_1);
                local_35 = _e942;
            }
            let _e943 = local_35;
            coneWidth = _e943;
            let _e944 = hit_2;
            if (_e944 >= 0f) {
                let _e946 = (*roughness_1);
                let _e947 = hit_2;
                let _e948 = area_2;
                param_133 = _e948;
                let _e949 = at_7;
                param_134 = _e949;
                param_135 = 0i;
                let _e950 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
                coneWidth = min((_e946 * sqrt(min((_e947 * _e950.w), 4f))), 1f);
            }
            let _e957 = coneWidth;
            level_1 = (5f * _e957);
            let _e959 = level_1;
            let _e962 = area_2;
            param_136 = _e962;
            let _e963 = at_7;
            param_137 = _e963;
            param_138 = i32(floor(_e959));
            let _e964 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_136), (&param_137), (&param_138));
            let _e966 = level_1;
            let _e969 = area_2;
            param_139 = _e969;
            let _e970 = at_7;
            param_140 = _e970;
            param_141 = i32(ceil(_e966));
            let _e971 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_139), (&param_140), (&param_141));
            let _e973 = level_1;
            light_6 = mix(_e964.xyz, _e971.xyz, vec3(fract(_e973)));
            let _e977 = light_6;
            let _e979 = size_2[3u];
            let _e980 = (_e977 * _e979);
            let _e985 = w;
            let _e987 = liveSum;
            liveSum = (_e987 + (vec4<f32>(_e980.x, _e980.y, _e980.z, 1f) * _e985));
            continue;
        } else {
            break;
        }
        continuing {
            let _e989 = i_4;
            i_4 = (_e989 + 1i);
        }
    }
    let _e991 = liveSum;
    return _e991;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_142: vec3<f32>;
    var param_143: f32;

    let _e439 = unnamed_1.localLights[0i][2u];
    c_7 = _e439;
    let _e443 = unnamed_1.localLights[0i][3u];
    s = _e443;
    let _e444 = c_7;
    let _e446 = (*direction)[0u];
    let _e448 = s;
    let _e450 = (*direction)[2u];
    let _e454 = (*direction)[1u];
    let _e455 = s;
    let _e457 = (*direction)[0u];
    let _e459 = c_7;
    let _e461 = (*direction)[2u];
    param_142 = vec3<f32>(((_e444 * _e446) - (_e448 * _e450)), _e454, ((_e455 * _e457) + (_e459 * _e461)));
    let _e465 = (*pitch_2);
    param_143 = _e465;
    let _e466 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_142), (&param_143));
    return _e466;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e433 = (*face_1);
    let _e434 = (*layer_3);
    let _e439 = (*grid);
    let _e441 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e433 + vec2<f32>(0f, (6f + (8f * _e434)))) / _e439), 0f);
    return _e441.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;

    let _e437 = (*roughness_2);
    row = (_e437 * 5f);
    let _e439 = (*face_2);
    let _e440 = row;
    let _e442 = (*layer_4);
    lo_3 = (_e439 + vec2<f32>(0f, (floor(_e440) + (8f * _e442))));
    let _e447 = (*face_2);
    let _e448 = row;
    let _e450 = (*layer_4);
    hi_3 = (_e447 + vec2<f32>(0f, (ceil(_e448) + (8f * _e450))));
    let _e455 = lo_3;
    let _e456 = (*grid_1);
    let _e458 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e455 / _e456), 0f);
    let _e460 = hi_3;
    let _e461 = (*grid_1);
    let _e463 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e460 / _e461), 0f);
    let _e465 = row;
    return mix(_e458.xyz, _e463.xyz, vec3(fract(_e465)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_36: vec3<f32>;

    let _e440 = (*i_5);
    let _e445 = unnamed_1.reflectionData[(4i + (2i * _e440))];
    center_1 = _e445.xyz;
    let _e447 = (*i_5);
    let _e452 = unnamed_1.reflectionData[(5i + (2i * _e447))];
    extents = _e452.xyz;
    let _e454 = center_1;
    let _e455 = extents;
    let _e457 = (*p_10);
    low = ((_e454 - _e455) - _e457);
    let _e459 = center_1;
    let _e460 = extents;
    let _e462 = (*p_10);
    high = ((_e459 + _e460) - _e462);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e464 = axis;
        if (_e464 < 3i) {
            let _e466 = axis;
            let _e468 = (*r_1)[_e466];
            if (abs(_e468) >= 0.000001f) {
                let _e471 = t_1;
                let _e472 = axis;
                let _e474 = low[_e472];
                let _e475 = axis;
                let _e477 = (*r_1)[_e475];
                let _e479 = axis;
                let _e481 = high[_e479];
                let _e482 = axis;
                let _e484 = (*r_1)[_e482];
                t_1 = min(_e471, max((_e474 / _e477), (_e481 / _e484)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e488 = axis;
            axis = (_e488 + 1i);
        }
    }
    let _e490 = t_1;
    if (_e490 < 100000000000000000000000000000f) {
        let _e492 = (*p_10);
        let _e493 = (*r_1);
        let _e494 = t_1;
        let _e498 = center_1;
        local_36 = ((_e492 + (_e493 * max(_e494, 0f))) - _e498);
    } else {
        let _e500 = (*r_1);
        local_36 = _e500;
    }
    let _e501 = local_36;
    return _e501;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_6: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_3: vec4<f32>;
    var inside_4: vec3<f32>;
    var margin_1: f32;
    var local_37: f32;

    let _e437 = (*i_6);
    let _e442 = unnamed_1.reflectionData[(4i + (2i * _e437))];
    shape_1 = _e442;
    let _e443 = (*i_6);
    let _e448 = unnamed_1.reflectionData[(5i + (2i * _e443))];
    size_3 = _e448;
    let _e449 = size_3;
    let _e451 = (*p_11);
    let _e452 = shape_1;
    inside_4 = (_e449.xyz - abs((_e451 - _e452.xyz)));
    let _e458 = inside_4[0u];
    let _e460 = inside_4[1u];
    let _e462 = inside_4[2u];
    margin_1 = min(_e458, min(_e460, _e462));
    let _e465 = margin_1;
    if (_e465 <= 0f) {
        return 0f;
    }
    let _e468 = shape_1[3u];
    if (_e468 > 0f) {
        let _e470 = margin_1;
        let _e472 = shape_1[3u];
        local_37 = min((_e470 / _e472), 1f);
    } else {
        local_37 = 1f;
    }
    let _e475 = local_37;
    return _e475;
}

fn octahedral_u0028_vf3_u003b(d_19: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e433 = (*d_19);
    a_4 = abs(_e433);
    let _e435 = (*d_19);
    let _e438 = a_4[0u];
    let _e440 = a_4[1u];
    let _e443 = a_4[2u];
    p_12 = (_e435.xy / vec2(((_e438 + _e440) + _e443)));
    let _e448 = (*d_19)[2u];
    if (_e448 < 0f) {
        let _e450 = p_12;
        let _e456 = p_12[0u];
        let _e460 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e450.yx)) * vec2<f32>(select(-1f, 1f, (_e456 >= 0f)), select(-1f, 1f, (_e460 >= 0f))));
    }
    let _e465 = p_12;
    return ((_e465 * 0.5f) + vec2(0.5f));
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
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var away_2: vec3<f32>;
    var range_2: f32;
    var tile: vec2<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_149: i32;
    var param_150: i32;
    var param_151: i32;
    var param_152: i32;
    var param_153: i32;
    var param_154: i32;
    var param_155: i32;
    var param_156: i32;

    let _e478 = unnamed_1.bakedLight[3i];
    count_5 = vec3<i32>(_e478.xyz);
    let _e482 = count_5[0u];
    if (_e482 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e486 = unnamed_1.bakedLight[2i];
    spacing = _e486.xyz;
    let _e488 = count_5;
    last_2 = vec3<f32>((_e488 - vec3(1i)));
    let _e492 = world_1;
    let _e495 = unnamed_1.bakedLight[1i];
    let _e498 = spacing;
    cell_1 = ((_e492 - _e495.xyz) / _e498);
    let _e500 = cell_1;
    let _e502 = cell_1;
    let _e503 = last_2;
    beyond_2 = max(max(-(_e500), (_e502 - _e503)), vec3<f32>(0f, 0f, 0f));
    let _e508 = beyond_2[0u];
    let _e510 = beyond_2[1u];
    let _e512 = beyond_2[2u];
    inside_5 = min((2f - (2f * max(_e508, max(_e510, _e512)))), 1f);
    let _e518 = inside_5;
    if (_e518 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e521 = spacing[0u];
    let _e523 = spacing[1u];
    let _e525 = spacing[2u];
    nearest = min(_e521, min(_e523, _e525));
    let _e528 = world_1;
    let _e529 = (*n_10);
    let _e531 = (*v_4);
    let _e535 = nearest;
    from_1 = (_e528 + ((((_e529 * 0.6f) + (_e531 * 0.4f)) * 0.25f) * _e535));
    let _e538 = cell_1;
    let _e540 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e538), vec3<f32>(0f, 0f, 0f), _e540));
    let _e543 = cell_1;
    let _e544 = low_1;
    part_1 = clamp((_e543 - vec3<f32>(_e544)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e551 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e551) / 8i);
    let _e554 = (*n_10);
    across_2 = vec4<f32>(1f, _e554.x, _e554.y, _e554.z);
    light_7 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_7 = 0i;
    loop {
        let _e559 = i_7;
        if (_e559 < 8i) {
            let _e561 = i_7;
            let _e563 = i_7;
            let _e567 = i_7;
            corner_1 = vec3<i32>((_e561 & 1i), ((_e563 >> u32(1i)) & 1i), (_e567 >> u32(2i)));
            let _e571 = part_1;
            let _e574 = part_1;
            let _e575 = corner_1;
            share_1 = mix((vec3(1f) - _e571), _e574, vec3<f32>(_e575));
            let _e579 = share_1[0u];
            let _e581 = share_1[1u];
            let _e584 = share_1[2u];
            weight_1 = ((_e579 * _e581) * _e584);
            let _e586 = weight_1;
            if (_e586 < 0.0001f) {
                continue;
            }
            let _e588 = low_1;
            let _e589 = corner_1;
            let _e591 = count_5;
            at_8 = min((_e588 + _e589), (_e591 - vec3(1i)));
            let _e596 = at_8[2u];
            let _e598 = count_5[1u];
            let _e601 = at_8[1u];
            let _e604 = count_5[0u];
            let _e607 = at_8[0u];
            index_1 = ((((_e596 * _e598) + _e601) * _e604) + _e607);
            let _e609 = index_1;
            let _e610 = columns_1;
            x_2 = ((_e609 - (i32(floor((f32(_e609) / f32(_e610)))) * _e610)) * 8i);
            let _e622 = unnamed_1.bakedLight[1i][3u];
            let _e624 = index_1;
            let _e625 = columns_1;
            y_2 = (i32(_e622) + ((_e624 / _e625) * 9i));
            let _e631 = unnamed_1.bakedLight[1i];
            let _e633 = at_8;
            let _e635 = spacing;
            probe = (_e631.xyz + (vec3<f32>(_e633) * _e635));
            let _e638 = probe;
            let _e639 = world_1;
            param_144 = (_e638 - _e639);
            let _e641 = (*n_10);
            param_145 = _e641;
            let _e642 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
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
            param_146 = _e666;
            let _e667 = (*n_10);
            param_147 = _e667;
            let _e668 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
            param_148 = _e668;
            let _e669 = octahedral_u0028_vf3_u003b((&param_148));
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
            let _e717 = x_2;
            param_149 = (_e717 + 3i);
            let _e719 = y_2;
            param_150 = _e719;
            let _e720 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_149), (&param_150));
            if (_e720.x < 0.5f) {
                let _e723 = weight_1;
                weight_1 = (_e723 * 0.001f);
            }
            let _e725 = weight_1;
            let _e726 = x_2;
            param_151 = _e726;
            let _e727 = y_2;
            param_152 = _e727;
            let _e728 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_151), (&param_152));
            let _e729 = across_2;
            let _e731 = x_2;
            param_153 = (_e731 + 1i);
            let _e733 = y_2;
            param_154 = _e733;
            let _e734 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_153), (&param_154));
            let _e735 = across_2;
            let _e737 = x_2;
            param_155 = (_e737 + 2i);
            let _e739 = y_2;
            param_156 = _e739;
            let _e740 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_155), (&param_156));
            let _e741 = across_2;
            let _e746 = light_7;
            light_7 = (_e746 + (max(vec3<f32>(dot(_e728, _e729), dot(_e734, _e735), dot(_e740, _e741)), vec3<f32>(0f, 0f, 0f)) * _e725));
            let _e748 = weight_1;
            let _e749 = total;
            total = (_e749 + _e748);
            continue;
        } else {
            break;
        }
        continuing {
            let _e751 = i_7;
            i_7 = (_e751 + 1i);
        }
    }
    let _e753 = light_7;
    let _e754 = total;
    let _e757 = (_e753 / vec3(max(_e754, 0.000000000001f)));
    let _e758 = inside_5;
    return vec4<f32>(_e757.x, _e757.y, _e757.z, _e758);
}

fn lightmapLight_u0028_vf3_u003b(n_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_157: i32;
    var param_158: i32;
    var at_9: vec2<f32>;
    var size_4: vec2<f32>;
    var light_8: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;

    let _e444 = lightmapCoord_1[2u];
    chart = i32((_e444 + 0.5f));
    let _e450 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e450);
    let _e452 = chart;
    let _e453 = width;
    let _e464 = unnamed_1.bakedLight[2i][3u];
    let _e466 = chart;
    let _e467 = width;
    param_157 = (_e452 - (i32(floor((f32(_e452) / f32(_e453)))) * _e453));
    param_158 = (i32(_e464) + (_e466 / _e467));
    let _e470 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_157), (&param_158));
    place = _e470;
    let _e473 = unnamed_1.bakedLight[0i];
    let _e475 = place;
    let _e480 = lightmapCoord_1;
    let _e483 = place;
    at_9 = (((_e473.xy + _e475.xy) + vec2(0.5f)) + (clamp(_e480.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e483.zw - vec2(1f))));
    let _e489 = textureDimensions(environmentMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e489));
    let _e492 = at_9;
    let _e493 = size_4;
    let _e495 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e492 / _e493), 0f);
    light_8 = _e495.xyz;
    let _e497 = at_9;
    let _e501 = unnamed_1.bakedLight[0i][3u];
    let _e504 = size_4;
    let _e506 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e497 + vec2<f32>(0f, _e501)) / _e504), 0f);
    from_2 = _e506.xyz;
    let _e508 = from_2;
    let _e509 = surfaceNormal_1;
    param_159 = _e509;
    let _e510 = (*n_11);
    param_160 = _e510;
    let _e511 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
    flatLight = (1f + max(dot(_e508, _e511), 0f));
    let _e515 = light_8;
    let _e516 = from_2;
    let _e517 = (*n_11);
    let _e520 = flatLight;
    return (_e515 * clamp(((1f + dot(_e516, _e517)) / _e520), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_38: vec4<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var phi_7633_: bool;

    phi_7633_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e440 = unnamed_1.bakedLight[0i][2u];
        phi_7633_ = (_e440 < 0.5f);
    }
    let _e443 = phi_7633_;
    if _e443 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e446 = unnamed_1.skyLight[1i];
    let _e447 = _e446.xyz;
    let _e453 = lightmapCoord_1[2u];
    if (_e453 > -0.5f) {
        let _e455 = (*n_12);
        param_161 = _e455;
        let _e456 = lightmapLight_u0028_vf3_u003b((&param_161));
        local_38 = vec4<f32>(_e456.x, _e456.y, _e456.z, 1f);
    } else {
        let _e461 = (*n_12);
        param_162 = _e461;
        let _e462 = (*v_5);
        param_163 = _e462;
        let _e463 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_162), (&param_163));
        local_38 = _e463;
    }
    let _e464 = local_38;
    return (vec4<f32>(_e447.x, _e447.y, _e447.z, 1f) * _e464);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7118_: bool;

    phi_7118_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e434 = unnamed_1.reflectionData[3i][0u];
        phi_7118_ = (_e434 < 0.5f);
    }
    let _e437 = phi_7118_;
    if _e437 {
        return 1f;
    }
    let _e438 = gl_FragCoord_1;
    let _e441 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e438.xy), 0i);
    return _e441.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e432 = (*ndc_3);
    uv_6 = ((_e432.xy * 0.5f) + vec2(0.5f));
    let _e438 = uv_6[1u];
    uv_6[1u] = (1f - _e438);
    let _e441 = uv_6;
    return _e441;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_13: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade_1: f32;
    var reach_3: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_2: vec3<f32>;
    var origin_1: vec4<f32>;
    var along: vec4<f32>;
    var early_1: f32;
    var local_39: f32;
    var last_3: f32;
    var found: f32;
    var k_3: i32;
    var f_5: f32;
    var t_2: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_20: f32;
    var param_164: vec3<f32>;
    var h_2: vec4<f32>;
    var gap_4: f32;
    var lo_4: f32;
    var hi_4: f32;
    var k_4: i32;
    var mid_1: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_21: f32;
    var param_165: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_7: vec2<f32>;
    var param_166: vec3<f32>;
    var d_22: f32;
    var h_3: vec4<f32>;
    var hit_3: vec3<f32>;
    var before_2: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_167: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_5: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_168: vec3<f32>;
    var edge_3: vec2<f32>;
    var confidence: f32;
    var phi_6495_: bool;
    var phi_6502_: bool;
    var phi_6510_: bool;
    var phi_6517_: bool;
    var phi_6675_: bool;
    var phi_6696_: bool;

    let _e489 = unnamed_1.reflectionData[0i];
    settings = _e489;
    let _e492 = unnamed_1.reflectionData[1i];
    history = _e492;
    phi_6495_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e497 = unnamed_1.reflectionData[3i][1u];
        phi_6495_ = (_e497 < 0.5f);
    }
    let _e500 = phi_6495_;
    phi_6502_ = _e500;
    if !(_e500) {
        let _e503 = history[2u];
        phi_6502_ = (_e503 < 0.5f);
    }
    let _e506 = phi_6502_;
    phi_6510_ = _e506;
    if !(_e506) {
        let _e508 = (*roughness_3);
        let _e510 = history[0u];
        phi_6510_ = (_e508 >= _e510);
    }
    let _e513 = phi_6510_;
    phi_6517_ = _e513;
    if !(_e513) {
        let _e516 = settings[0u];
        phi_6517_ = (_e516 <= 0f);
    }
    let _e519 = phi_6517_;
    if _e519 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e520 = (*v_6);
    let _e522 = (*n_13);
    r_2 = reflect(-(_e520), _e522);
    let _e525 = history[0u];
    let _e528 = history[0u];
    let _e529 = (*roughness_3);
    let _e532 = r_2;
    let _e533 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e525), _e528, _e529)) * (1f - smoothstep(0.55f, 0.9f, dot(_e532, _e533))));
    let _e538 = fade_1;
    if (_e538 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e541 = settings[1u];
    reach_3 = _e541;
    let _e543 = settings[3u];
    thickness = _e543;
    let _e545 = settings[2u];
    steps = i32(_e545);
    let _e548 = unnamed.camera;
    let _e550 = world_1;
    eyeDistance = distance(_e548.xyz, _e550);
    let _e552 = world_1;
    let _e553 = (*n_13);
    let _e554 = eyeDistance;
    start_2 = (_e552 + (_e553 * max(0.01f, (0.002f * _e554))));
    let _e561 = unnamed_1.reflectionMatrices[0i];
    let _e562 = start_2;
    origin_1 = (_e561 * vec4<f32>(_e562.x, _e562.y, _e562.z, 1f));
    let _e570 = unnamed_1.reflectionMatrices[0i];
    let _e571 = r_2;
    along = (_e570 * vec4<f32>(_e571.x, _e571.y, _e571.z, 0f));
    let _e578 = history[1u];
    if (_e578 < 0f) {
        local_39 = 0f;
    } else {
        let _e580 = gl_FragCoord_1;
        let _e583 = history[1u];
        local_39 = fract((52.982918f * fract(dot((_e580.xy + vec2((5.588238f * _e583))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e591 = local_39;
    early_1 = _e591;
    last_3 = 0f;
    found = -1f;
    k_3 = 1i;
    loop {
        let _e592 = k_3;
        if (_e592 <= 64i) {
            let _e594 = k_3;
            let _e595 = steps;
            if (_e594 > _e595) {
                break;
            }
            let _e597 = k_3;
            let _e599 = early_1;
            let _e601 = steps;
            f_5 = ((f32(_e597) - _e599) / f32(_e601));
            let _e604 = reach_3;
            let _e605 = f_5;
            let _e607 = f_5;
            t_2 = ((_e604 * _e605) * _e607);
            let _e609 = origin_1;
            let _e610 = along;
            let _e611 = t_2;
            clip_1 = (_e609 + (_e610 * _e611));
            let _e615 = clip_1[3u];
            if (_e615 <= 0f) {
                break;
            }
            let _e617 = clip_1;
            let _e620 = clip_1[3u];
            ndc_4 = (_e617.xyz / vec3(_e620));
            let _e623 = ndc_4;
            let _e627 = any((abs(_e623.xy) > vec2<f32>(1f, 1f)));
            phi_6675_ = _e627;
            if !(_e627) {
                let _e630 = ndc_4[2u];
                phi_6675_ = (_e630 < 0f);
            }
            let _e633 = phi_6675_;
            if _e633 {
                break;
            }
            let _e634 = ndc_4;
            param_164 = _e634;
            let _e635 = historyUV_u0028_vf3_u003b((&param_164));
            let _e636 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e635, 0f);
            d_20 = _e636.x;
            let _e638 = d_20;
            let _e639 = (_e638 > 0f);
            phi_6696_ = _e639;
            if _e639 {
                let _e640 = d_20;
                let _e642 = ndc_4[2u];
                phi_6696_ = (_e640 > _e642);
            }
            let _e645 = phi_6696_;
            if _e645 {
                let _e648 = unnamed_1.reflectionMatrices[1i];
                let _e649 = ndc_4;
                let _e650 = _e649.xy;
                let _e651 = d_20;
                h_2 = (_e648 * vec4<f32>(_e650.x, _e650.y, _e651, 1f));
                let _e657 = unnamed.camera;
                let _e659 = start_2;
                let _e660 = r_2;
                let _e661 = t_2;
                let _e666 = unnamed.camera;
                let _e668 = h_2;
                let _e671 = h_2[3u];
                gap_4 = (distance(_e657.xyz, (_e659 + (_e660 * _e661))) - distance(_e666.xyz, (_e668.xyz / vec3(_e671))));
                let _e676 = gap_4;
                let _e677 = thickness;
                let _e678 = t_2;
                let _e679 = last_3;
                if (_e676 < (_e677 + (_e678 - _e679))) {
                    let _e683 = t_2;
                    found = _e683;
                    break;
                }
            }
            let _e684 = t_2;
            last_3 = _e684;
            continue;
        } else {
            break;
        }
        continuing {
            let _e685 = k_3;
            k_3 = (_e685 + 1i);
        }
    }
    let _e687 = found;
    if (_e687 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e689 = last_3;
    lo_4 = _e689;
    let _e690 = found;
    hi_4 = _e690;
    k_4 = 0i;
    loop {
        let _e691 = k_4;
        if (_e691 < 6i) {
            let _e693 = lo_4;
            let _e694 = hi_4;
            mid_1 = (0.5f * (_e693 + _e694));
            let _e697 = origin_1;
            let _e698 = along;
            let _e699 = mid_1;
            clip_2 = (_e697 + (_e698 * _e699));
            let _e702 = clip_2;
            let _e705 = clip_2[3u];
            ndc_5 = (_e702.xyz / vec3(_e705));
            let _e708 = ndc_5;
            param_165 = _e708;
            let _e709 = historyUV_u0028_vf3_u003b((&param_165));
            let _e710 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e709, 0f);
            d_21 = _e710.x;
            let _e712 = d_21;
            let _e714 = ndc_5[2u];
            if (_e712 > _e714) {
                let _e716 = mid_1;
                hi_4 = _e716;
            } else {
                let _e717 = mid_1;
                lo_4 = _e717;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e718 = k_4;
            k_4 = (_e718 + 1i);
        }
    }
    let _e720 = origin_1;
    let _e721 = along;
    let _e722 = hi_4;
    clip_3 = (_e720 + (_e721 * _e722));
    let _e725 = clip_3;
    let _e728 = clip_3[3u];
    ndc_6 = (_e725.xyz / vec3(_e728));
    let _e731 = ndc_6;
    param_166 = _e731;
    let _e732 = historyUV_u0028_vf3_u003b((&param_166));
    uv_7 = _e732;
    let _e733 = uv_7;
    let _e734 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e733, 0f);
    d_22 = _e734.x;
    let _e736 = d_22;
    if (_e736 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e740 = unnamed_1.reflectionMatrices[1i];
    let _e741 = ndc_6;
    let _e742 = _e741.xy;
    let _e743 = d_22;
    h_3 = (_e740 * vec4<f32>(_e742.x, _e742.y, _e743, 1f));
    let _e748 = h_3;
    let _e751 = h_3[3u];
    hit_3 = (_e748.xyz / vec3(_e751));
    let _e756 = unnamed_1.reflectionMatrices[2i];
    let _e757 = hit_3;
    before_2 = (_e756 * vec4<f32>(_e757.x, _e757.y, _e757.z, 1f));
    let _e764 = before_2[3u];
    if (_e764 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e766 = before_2;
    let _e769 = before_2[3u];
    previous_1 = (_e766.xyz / vec3(_e769));
    let _e772 = previous_1;
    if any((abs(_e772.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e777 = previous_1;
    param_167 = _e777;
    let _e778 = historyUV_u0028_vf3_u003b((&param_167));
    back = _e778;
    let _e779 = back;
    let _e780 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e779, 0f);
    pd = _e780.x;
    let _e782 = pd;
    if (_e782 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e786 = unnamed_1.reflectionMatrices[3i];
    let _e787 = previous_1;
    let _e788 = _e787.xy;
    let _e789 = pd;
    ph = (_e786 * vec4<f32>(_e788.x, _e788.y, _e789, 1f));
    let _e794 = thickness;
    let _e797 = unnamed.camera;
    let _e799 = hit_3;
    tolerance = max((0.5f * _e794), (0.02f * distance(_e797.xyz, _e799)));
    let _e803 = ph;
    let _e806 = ph[3u];
    let _e809 = hit_3;
    let _e811 = tolerance;
    if (distance((_e803.xyz / vec3(_e806)), _e809) > _e811) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e813 = textureDimensions(reflectionHistoryTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e813));
    let _e816 = size_5;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e816));
    let _e821 = back;
    let _e822 = size_5;
    let _e825 = limit_1;
    let _e827 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e821, (vec2(0.5f) / _e822), _e825), 0f);
    c_8 = _e827.xyz;
    let _e829 = (*roughness_3);
    let _e830 = (*roughness_3);
    let _e832 = hi_4;
    let _e835 = unnamed.camera;
    let _e837 = hit_3;
    spread = min((((_e829 * _e830) * _e832) / max(distance(_e835.xyz, _e837), 0.1f)), 0.05f);
    let _e842 = spread;
    let _e844 = size_5[1u];
    if ((_e842 * _e844) >= 1f) {
        let _e847 = spread;
        let _e849 = size_5[1u];
        let _e852 = size_5[0u];
        let _e854 = spread;
        o = vec2<f32>(((_e847 * _e849) / _e852), _e854);
        let _e856 = back;
        let _e857 = o;
        let _e859 = size_5;
        let _e862 = limit_1;
        let _e864 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e856 + _e857), (vec2(0.5f) / _e859), _e862), 0f);
        let _e866 = c_8;
        c_8 = (_e866 + _e864.xyz);
        let _e868 = back;
        let _e869 = o;
        let _e871 = size_5;
        let _e874 = limit_1;
        let _e876 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e868 - _e869), (vec2(0.5f) / _e871), _e874), 0f);
        let _e878 = c_8;
        c_8 = (_e878 + _e876.xyz);
        let _e880 = back;
        let _e882 = o[0u];
        let _e884 = o[1u];
        let _e888 = size_5;
        let _e891 = limit_1;
        let _e893 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e880 + vec2<f32>(_e882, -(_e884))), (vec2(0.5f) / _e888), _e891), 0f);
        let _e895 = c_8;
        c_8 = (_e895 + _e893.xyz);
        let _e897 = back;
        let _e899 = o[0u];
        let _e902 = o[1u];
        let _e905 = size_5;
        let _e908 = limit_1;
        let _e910 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e897 + vec2<f32>(-(_e899), _e902)), (vec2(0.5f) / _e905), _e908), 0f);
        let _e912 = c_8;
        c_8 = (_e912 + _e910.xyz);
        let _e914 = c_8;
        c_8 = (_e914 * 0.2f);
    }
    let _e917 = surfaceMode[1u];
    if (_e917 < 0.5f) {
        let _e919 = c_8;
        param_168 = _e919;
        let _e920 = srgbToLinear_u0028_vf3_u003b((&param_168));
        c_8 = _e920;
    }
    let _e923 = unnamed.sun[3u];
    let _e925 = c_8;
    c_8 = (_e925 / vec3(max(_e923, 0.000001f)));
    let _e928 = uv_7;
    let _e929 = uv_7;
    let _e933 = back;
    let _e934 = back;
    edge_3 = min(min(_e928, (vec2(1f) - _e929)), min(_e933, (vec2(1f) - _e934)));
    let _e939 = fade_1;
    let _e941 = edge_3[0u];
    let _e943 = edge_3[1u];
    confidence = (_e939 * smoothstep(0f, 0.06f, min(_e941, _e943)));
    let _e947 = hi_4;
    let _e948 = reach_3;
    let _e952 = confidence;
    confidence = (_e952 * (1f - smoothstep(0.75f, 1f, (_e947 / _e948))));
    let _e954 = c_8;
    let _e955 = max(_e954, vec3<f32>(0f, 0f, 0f));
    let _e956 = confidence;
    let _e958 = settings[0u];
    return vec4<f32>(_e955.x, _e955.y, _e955.z, (_e956 * _e958));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: f32;
    var baked: vec4<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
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
    var param_174: i32;
    var param_175: vec3<f32>;
    var scale: f32;
    var param_176: i32;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var param_181: vec2<f32>;
    var param_182: f32;
    var param_183: f32;
    var param_184: vec2<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: vec2<f32>;
    var param_188: f32;
    var param_189: vec2<f32>;
    var param_190: vec3<f32>;
    var param_191: f32;
    var param_192: vec2<f32>;
    var param_193: f32;
    var param_194: f32;
    var param_195: vec2<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var param_198: vec2<f32>;
    var param_199: f32;
    var param_200: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: f32;
    var lut: vec2<f32>;
    var param_204: vec2<f32>;
    var param_205: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_6: vec3<f32>;

    let _e504 = unnamed_1.localLights[0i][1u];
    intensity = _e504;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e505 = (*n_14);
    param_169 = _e505;
    let _e506 = (*v_7);
    param_170 = _e506;
    let _e507 = (*roughness_4);
    param_171 = _e507;
    let _e508 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_169), (&param_170), (&param_171));
    traced = _e508;
    let _e509 = screenOcclusion_u0028_();
    let _e510 = (*ao_1);
    (*ao_1) = (_e510 * _e509);
    let _e512 = (*n_14);
    param_172 = _e512;
    let _e513 = (*v_7);
    param_173 = _e513;
    let _e514 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
    baked = _e514;
    let _e515 = intensity;
    if (_e515 < 0f) {
        let _e517 = baked;
        let _e520 = baked[3u];
        let _e523 = (*base_2);
        let _e525 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e517.xyz, vec3(_e520)) * _e523) * (1f - _e525));
        let _e529 = traced[3u];
        if (_e529 > 0f) {
            let _e531 = (*n_14);
            let _e532 = (*v_7);
            nv = clamp(dot(_e531, _e532), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e535 = (*roughness_4);
            let _e536 = c0_;
            let _e538 = c1_;
            q_15 = ((_e536 * _e535) + _e538);
            let _e541 = q_15[0u];
            let _e543 = q_15[0u];
            let _e545 = nv;
            let _e550 = q_15[0u];
            let _e553 = q_15[1u];
            a004_ = ((min((_e541 * _e543), exp2((-9.28f * _e545))) * _e550) + _e553);
            let _e555 = a004_;
            let _e557 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e555) + _e557.zw);
            let _e560 = traced;
            let _e563 = traced[3u];
            let _e565 = (*base_2);
            let _e566 = (*metallic_1);
            let _e570 = ab[0u];
            let _e573 = ab[1u];
            let _e574 = (*metallic_1);
            let _e580 = (*ao_1);
            (*reflection_1) = (((_e560.xyz * _e563) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e565, vec3(_e566)) * _e570) + vec3((_e573 * mix(1f, 1f, _e574))))) * _e580);
        }
        let _e582 = ambient;
        let _e583 = (*ao_1);
        let _e585 = (*reflection_1);
        return ((_e582 * _e583) + _e585);
    }
    let _e590 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e590, 1f);
    let _e592 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e592));
    let _e595 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e595).x) / 6f);
    let _e603 = unnamed_1.bakedLight[3i][3u];
    if (_e603 > 0f) {
        let _e608 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e608;
        let _e609 = textureDimensions(environmentMapTexture, 0i);
        let _e612 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e609)) / vec2(_e612));
    }
    let _e615 = (*v_7);
    let _e617 = (*n_14);
    r_3 = reflect(-(_e615), _e617);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e622 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e622);
    if NO_PROBES {
        probes = 0i;
    }
    i_8 = 0i;
    loop {
        let _e624 = i_8;
        if (_e624 < 4i) {
            let _e626 = i_8;
            let _e627 = probes;
            let _e629 = rest;
            if ((_e626 >= _e627) || (_e629 <= 0f)) {
                break;
            }
            let _e632 = i_8;
            param_174 = _e632;
            let _e633 = world_1;
            param_175 = _e633;
            let _e634 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_174), (&param_175));
            let _e635 = rest;
            w_1 = min(_e634, _e635);
            let _e637 = w_1;
            if (_e637 <= 0f) {
                continue;
            }
            let _e639 = w_1;
            let _e640 = i_8;
            let _e646 = unnamed_1.reflectionData[(5i + (2i * _e640))][3u];
            scale = (_e639 * _e646);
            let _e648 = scale;
            let _e649 = i_8;
            param_176 = _e649;
            let _e650 = world_1;
            param_177 = _e650;
            let _e651 = r_3;
            param_178 = _e651;
            let _e652 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_176), (&param_177), (&param_178));
            param_179 = _e652;
            let _e653 = pitch_3;
            param_180 = _e653;
            let _e654 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_179), (&param_180));
            let _e655 = i_8;
            param_181 = _e654;
            param_182 = f32((_e655 + 1i));
            let _e658 = (*roughness_4);
            param_183 = _e658;
            let _e659 = grid_2;
            param_184 = _e659;
            let _e660 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_181), (&param_182), (&param_183), (&param_184));
            let _e662 = prefiltered;
            prefiltered = (_e662 + (_e660 * _e648));
            let _e664 = scale;
            let _e665 = (*n_14);
            param_185 = _e665;
            let _e666 = pitch_3;
            param_186 = _e666;
            let _e667 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_185), (&param_186));
            let _e668 = i_8;
            param_187 = _e667;
            param_188 = f32((_e668 + 1i));
            let _e671 = grid_2;
            param_189 = _e671;
            let _e672 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_187), (&param_188), (&param_189));
            let _e674 = irradianceOverPi;
            irradianceOverPi = (_e674 + (_e672 * _e664));
            let _e676 = w_1;
            let _e677 = rest;
            rest = (_e677 - _e676);
            continue;
        } else {
            break;
        }
        continuing {
            let _e679 = i_8;
            i_8 = (_e679 + 1i);
        }
    }
    let _e681 = rest;
    if (_e681 > 0f) {
        let _e683 = rest;
        let _e684 = intensity;
        let _e686 = r_3;
        param_190 = _e686;
        let _e687 = pitch_3;
        param_191 = _e687;
        let _e688 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_190), (&param_191));
        param_192 = _e688;
        param_193 = 0f;
        let _e689 = (*roughness_4);
        param_194 = _e689;
        let _e690 = grid_2;
        param_195 = _e690;
        let _e691 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_192), (&param_193), (&param_194), (&param_195));
        let _e693 = prefiltered;
        prefiltered = (_e693 + (_e691 * (_e683 * _e684)));
        let _e695 = rest;
        let _e696 = intensity;
        let _e698 = (*n_14);
        param_196 = _e698;
        let _e699 = pitch_3;
        param_197 = _e699;
        let _e700 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_196), (&param_197));
        param_198 = _e700;
        param_199 = 0f;
        let _e701 = grid_2;
        param_200 = _e701;
        let _e702 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_198), (&param_199), (&param_200));
        let _e704 = irradianceOverPi;
        irradianceOverPi = (_e704 + (_e702 * (_e695 * _e696)));
    }
    let _e707 = baked[3u];
    if (_e707 > 0f) {
        let _e709 = baked;
        let _e712 = irradianceOverPi;
        dark = min(1f, (dot(_e709.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e712, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e717 = dark;
        let _e719 = baked[3u];
        let _e721 = prefiltered;
        prefiltered = (_e721 * mix(1f, _e717, _e719));
        let _e723 = irradianceOverPi;
        let _e724 = baked;
        let _e727 = baked[3u];
        irradianceOverPi = mix(_e723, _e724.xyz, vec3(_e727));
    }
    let _e730 = (*n_14);
    param_201 = _e730;
    let _e731 = r_3;
    param_202 = _e731;
    let _e732 = (*roughness_4);
    param_203 = _e732;
    let _e733 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_201), (&param_202), (&param_203));
    liveLight = _e733;
    let _e734 = prefiltered;
    let _e736 = liveLight[3u];
    let _e739 = liveLight;
    let _e742 = traced;
    let _e745 = traced[3u];
    prefiltered = mix(((_e734 * (1f - _e736)) + _e739.xyz), _e742.xyz, vec3(_e745));
    let _e748 = (*n_14);
    let _e749 = (*v_7);
    let _e752 = (*roughness_4);
    param_204 = vec2<f32>(clamp(dot(_e748, _e749), 0f, 1f), _e752);
    let _e754 = pitch_3;
    param_205 = _e754;
    let _e755 = innerTile_u0028_vf2_u003b_f1_u003b((&param_204), (&param_205));
    lut = _e755;
    let _e756 = lut;
    let _e758 = grid_2;
    let _e760 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e756 + vec2<f32>(0f, 7f)) / _e758), 0f);
    ab_1 = _e760.xy;
    let _e762 = (*base_2);
    let _e763 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e762, vec3(_e763));
    let _e766 = f0_;
    let _e768 = ab_1[0u];
    let _e771 = ab_1[1u];
    let _e772 = (*metallic_1);
    f_6 = ((_e766 * _e768) + vec3((_e771 * mix(1f, 1f, _e772))));
    let _e777 = (*ao_1);
    let _e778 = prefiltered;
    let _e780 = f_6;
    (*reflection_1) = ((_e778 * _e777) * _e780);
    let _e782 = (*reflection_1);
    let _e783 = (*ao_1);
    let _e784 = irradianceOverPi;
    let _e786 = (*base_2);
    let _e788 = (*metallic_1);
    let _e791 = f_6;
    return (_e782 + ((((_e784 * _e783) * _e786) * (1f - _e788)) * (vec3(1f) - _e791)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e437 = (*areaShare);
    (*areaShare) = clamp(_e437, 0.000001f, 0.9999f);
    let _e439 = (*upright);
    let _e440 = (*upright);
    let _e442 = (*areaShare);
    if ((_e439 * _e440) > _e442) {
        let _e444 = (*upright);
        return max(_e444, 0f);
    }
    let _e446 = (*upright);
    let _e447 = (*upright);
    areaSlope = sqrt(max((1f - (_e446 * _e447)), 0.000001f));
    let _e452 = (*areaShare);
    areaCot = sqrt(((1f / _e452) - 1f));
    let _e456 = areaCot;
    let _e458 = (*upright);
    let _e460 = areaSlope;
    areaCut = clamp(((-(_e456) * _e458) / _e460), -1f, 1f);
    let _e463 = areaSlope;
    let _e464 = areaCut;
    let _e465 = areaCut;
    areaChord = (_e463 * sqrt((1f - (_e464 * _e465))));
    let _e470 = (*upright);
    let _e471 = areaCut;
    let _e474 = areaCot;
    let _e475 = areaChord;
    let _e478 = (*areaShare);
    let _e480 = areaChord;
    let _e481 = areaCot;
    areaSum = ((((_e470 * acos(_e471)) - (_e474 * _e475)) * _e478) + atan2(_e480, _e481));
    let _e484 = areaSum;
    let _e485 = (*areaShare);
    return max(0f, (_e484 / (3.1415927f * _e485)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_40: f32;

    let _e435 = (*a_5);
    let _e436 = (*b_3);
    areaPerp = cross(_e435, _e436);
    let _e438 = areaPerp;
    areaSine = length(_e438);
    let _e440 = areaPerp;
    let _e441 = areaSine;
    if (_e441 > 0.0001f) {
        let _e443 = areaSine;
        let _e444 = (*a_5);
        let _e445 = (*b_3);
        let _e448 = areaSine;
        local_40 = (atan2(_e443, dot(_e444, _e445)) / _e448);
    } else {
        local_40 = 1f;
    }
    let _e450 = local_40;
    return (_e440 * _e450);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_6: vec3<f32>;
    var b_4: vec3<f32>;
    var c_9: vec3<f32>;
    var d_23: vec3<f32>;
    var total_1: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var local_41: vec3<f32>;

    let _e447 = (*areaCenter);
    let _e448 = (*areaSide);
    let _e450 = (*areaRise);
    a_6 = normalize(((_e447 - _e448) - _e450));
    let _e453 = (*areaCenter);
    let _e454 = (*areaSide);
    let _e456 = (*areaRise);
    b_4 = normalize(((_e453 + _e454) - _e456));
    let _e459 = (*areaCenter);
    let _e460 = (*areaSide);
    let _e462 = (*areaRise);
    c_9 = normalize(((_e459 + _e460) + _e462));
    let _e465 = (*areaCenter);
    let _e466 = (*areaSide);
    let _e468 = (*areaRise);
    d_23 = normalize(((_e465 - _e466) + _e468));
    let _e471 = a_6;
    param_206 = _e471;
    let _e472 = b_4;
    param_207 = _e472;
    let _e473 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_206), (&param_207));
    let _e474 = b_4;
    param_208 = _e474;
    let _e475 = c_9;
    param_209 = _e475;
    let _e476 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_208), (&param_209));
    let _e478 = c_9;
    param_210 = _e478;
    let _e479 = d_23;
    param_211 = _e479;
    let _e480 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_210), (&param_211));
    let _e482 = d_23;
    param_212 = _e482;
    let _e483 = a_6;
    param_213 = _e483;
    let _e484 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_212), (&param_213));
    total_1 = ((((_e473 + _e476) + _e480) + _e484) * 0.5f);
    let _e487 = total_1;
    let _e488 = (*areaCenter);
    if (dot(_e487, _e488) < 0f) {
        let _e491 = total_1;
        local_41 = -(_e491);
    } else {
        let _e493 = total_1;
        local_41 = _e493;
    }
    let _e494 = local_41;
    return _e494;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_4: f32;
    var local_42: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l_3: vec3<f32>;
    var h_4: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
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
    var local_43: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_44: f32;
    var param_221: f32;
    var param_222: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e483 = (*v_8);
    let _e485 = (*n_15);
    areaMirror = reflect(-(_e483), _e485);
    let _e487 = areaMirror;
    let _e488 = (*areaFacing);
    slant_1 = dot(_e487, _e488);
    let _e490 = (*areaCenter_1);
    let _e491 = (*areaFacing);
    areaAhead = dot(_e490, _e491);
    let _e493 = slant_1;
    if (_e493 < -0.0001f) {
        let _e495 = areaAhead;
        let _e496 = slant_1;
        local_42 = (_e495 / _e496);
    } else {
        let _e498 = (*areaCenter_1);
        local_42 = (10000f * length(_e498));
    }
    let _e501 = local_42;
    reach_4 = _e501;
    let _e502 = areaMirror;
    let _e503 = reach_4;
    let _e505 = (*areaCenter_1);
    areaPoint = ((_e502 * _e503) - _e505);
    let _e507 = (*areaCenter_1);
    let _e508 = (*areaSide_1);
    let _e509 = areaPoint;
    let _e510 = (*areaSide_1);
    let _e512 = (*areaSide_1);
    let _e513 = (*areaSide_1);
    let _e519 = (*areaRise_1);
    let _e520 = areaPoint;
    let _e521 = (*areaRise_1);
    let _e523 = (*areaRise_1);
    let _e524 = (*areaRise_1);
    nearest_1 = ((_e507 + (_e508 * clamp((dot(_e509, _e510) / dot(_e512, _e513)), -1f, 1f))) + (_e519 * clamp((dot(_e520, _e521) / dot(_e523, _e524)), -1f, 1f)));
    let _e530 = nearest_1;
    l_3 = normalize(_e530);
    let _e532 = (*v_8);
    let _e533 = l_3;
    param_214 = (_e532 + _e533);
    let _e535 = (*n_15);
    param_215 = _e535;
    let _e536 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_214), (&param_215));
    h_4 = _e536;
    let _e537 = (*n_15);
    let _e538 = l_3;
    nl = clamp(dot(_e537, _e538), 0f, 1f);
    let _e541 = (*n_15);
    let _e542 = (*v_8);
    nv_1 = clamp(dot(_e541, _e542), 0f, 1f);
    let _e545 = (*n_15);
    let _e546 = h_4;
    nh = clamp(dot(_e545, _e546), 0f, 1f);
    let _e549 = (*v_8);
    let _e550 = h_4;
    vh = clamp(dot(_e549, _e550), 0f, 1f);
    let _e553 = (*roughness_5);
    let _e554 = (*roughness_5);
    let _e556 = (*roughness_5);
    let _e558 = (*roughness_5);
    a2_ = (((_e553 * _e554) * _e556) * _e558);
    let _e560 = nh;
    let _e561 = nh;
    let _e564 = a2_;
    let _e565 = nh;
    let _e567 = nh;
    f_7 = ((1f - (_e560 * _e561)) + ((_e564 * _e565) * _e567));
    let _e570 = nl;
    let _e571 = nv_1;
    let _e572 = nv_1;
    let _e574 = a2_;
    let _e577 = a2_;
    let _e581 = nv_1;
    let _e582 = nl;
    let _e583 = nl;
    let _e585 = a2_;
    let _e588 = a2_;
    smith = ((_e570 * sqrt((((_e571 * _e572) * (1f - _e574)) + _e577))) + (_e581 * sqrt((((_e582 * _e583) * (1f - _e585)) + _e588))));
    let _e593 = smith;
    if (_e593 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e595 = a2_;
    let _e596 = f_7;
    let _e598 = f_7;
    let _e601 = smith;
    let _e604 = nl;
    areaLobe = (((_e595 / ((3.1415927f * _e596) * _e598)) * (0.5f / _e601)) * _e604);
    let _e606 = areaLobe;
    let _e607 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e606 * _e607), 50f))));
    let _e613 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e613);
    let _e615 = areaRough;
    if (_e615 < 1f) {
        let _e617 = (*v_8);
        let _e618 = (*n_15);
        let _e621 = (*n_15)[0u];
        if (abs(_e621) < 0.9f) {
            let _e624 = (*n_15);
            local_43 = normalize(cross(_e624, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e627 = (*n_15);
            local_43 = normalize(cross(_e627, vec3<f32>(0f, 1f, 0f)));
        }
        param_216 = cross(_e617, _e618);
        let _e630 = local_43;
        param_217 = _e630;
        let _e631 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_216), (&param_217));
        areaAcross = _e631;
        let _e632 = (*roughness_5);
        let _e634 = (*roughness_5);
        areaWide = ((2f * _e632) * _e634);
        let _e636 = areaWide;
        let _e637 = nv_1;
        areaNarrow = (_e636 * max(_e637, 0.05f));
        let _e640 = areaAcross;
        let _e641 = areaWide;
        let _e643 = (_e640 / vec3(_e641));
        let _e644 = areaAcross;
        let _e645 = areaMirror;
        let _e647 = areaNarrow;
        let _e649 = (cross(_e644, _e645) / vec3(_e647));
        let _e650 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e643.x, _e643.y, _e643.z), vec3<f32>(_e649.x, _e649.y, _e649.z), vec3<f32>(_e650.x, _e650.y, _e650.z)));
        let _e665 = areaSqueeze;
        let _e666 = (*areaCenter_1);
        let _e668 = areaSqueeze;
        let _e669 = (*areaSide_1);
        let _e671 = areaSqueeze;
        let _e672 = (*areaRise_1);
        param_218 = (_e665 * _e666);
        param_219 = (_e668 * _e669);
        param_220 = (_e671 * _e672);
        let _e674 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_218), (&param_219), (&param_220));
        areaGathered = _e674;
        let _e675 = areaGathered;
        areaShare_1 = length(_e675);
        let _e677 = areaSqueeze;
        let _e678 = l_3;
        areaToward = (_e677 * _e678);
        let _e680 = areaToward;
        let _e681 = areaToward;
        areaSpread = dot(_e680, _e681);
        let _e684 = areaToward[2u];
        let _e686 = areaWide;
        let _e688 = areaNarrow;
        let _e690 = areaSpread;
        let _e692 = areaSpread;
        areaDensity = (max(_e684, 0f) / ((((3.1415927f * _e686) * _e688) * _e690) * _e692));
        let _e695 = areaShare_1;
        if (_e695 > 0.000000001f) {
            let _e697 = areaShare_1;
            let _e700 = areaGathered[2u];
            let _e701 = areaShare_1;
            let _e703 = areaShare_1;
            param_221 = (_e700 / _e701);
            param_222 = (_e703 / 3.1415927f);
            let _e705 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_221), (&param_222));
            let _e707 = areaLobe;
            let _e708 = areaDensity;
            local_44 = (((_e697 / 3.1415927f) * _e705) * min((_e707 / max(_e708, 0.000000001f)), 1.5f));
        } else {
            local_44 = 0f;
        }
        let _e713 = local_44;
        areaInLobe = _e713;
        let _e714 = areaInLobe;
        let _e715 = areaFilled;
        let _e716 = areaRough;
        areaFilled = mix(_e714, _e715, _e716);
    }
    let _e718 = vh;
    schlick = pow((1f - _e718), 5f);
    let _e721 = schlick;
    let _e726 = (*base_3);
    let _e727 = schlick;
    let _e730 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e721)))), mix(_e726, vec3<f32>(1f, 1f, 1f), vec3(_e727)), vec3(_e730));
    let _e733 = areaFresnel;
    let _e734 = (*highlight);
    let _e735 = areaFilled;
    let _e738 = (*solidAngle);
    return (_e733 * (((_e734 * _e735) * 3.1415927f) / max(_e738, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e431 = (*index_2);
    let _e433 = (*index_2);
    let _e437 = textureLoad(localLightDataTexture, vec2<i32>((_e431 & 255i), (_e433 >> u32(8i))), 0i);
    return _e437;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_9: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_10: f32;
    var param_223: i32;
    var param_224: i32;
    var o_1: vec3<f32>;
    var q_16: vec2<f32>;
    var local_45: vec2<f32>;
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
    var local_46: f32;
    var local_47: f32;
    var param_225: vec4<f32>;
    var param_226: vec4<f32>;
    var param_227: f32;
    var phi_2751_: bool;
    var phi_2770_: bool;

    let _e458 = unnamed_1.localLights[1i][3u];
    let _e460 = (*i_9);
    let _e464 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e458) + (3i * (_e460 - i32(_e464))));
    let _e469 = (*ray_1);
    let _e471 = smokeMore;
    param_223 = (_e471 + 1i);
    let _e473 = lightTexel_u0028_i1_u003b((&param_223));
    let _e476 = smokeMore;
    param_224 = (_e476 + 2i);
    let _e478 = lightTexel_u0028_i1_u003b((&param_224));
    at_10 = ((length(_e469) - _e473.w) * _e478.w);
    let _e481 = at_10;
    if (_e481 <= 0f) {
        return 1f;
    }
    let _e483 = (*ray_1);
    let _e485 = (*ray_1)[0u];
    let _e488 = (*ray_1)[1u];
    let _e492 = (*ray_1)[2u];
    o_1 = (_e483 / vec3(max(((abs(_e485) + abs(_e488)) + abs(_e492)), 0.000000001f)));
    let _e499 = o_1[2u];
    if (_e499 >= 0f) {
        let _e501 = o_1;
        local_45 = _e501.xy;
    } else {
        let _e503 = o_1;
        let _e509 = o_1[0u];
        let _e513 = o_1[1u];
        local_45 = ((vec2(1f) - abs(_e503.yx)) * vec2<f32>(select(-1f, 1f, (_e509 >= 0f)), select(-1f, 1f, (_e513 >= 0f))));
    }
    let _e518 = local_45;
    q_16 = _e518;
    let _e519 = q_16;
    uv_8 = ((((_e519 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e526 = uv_8;
    first_1 = floor(_e526);
    let _e528 = uv_8;
    let _e529 = first_1;
    f_8 = (_e528 - _e529);
    let _e534 = unnamed_1.smokeMap[3i][0u];
    let _e536 = (*smokeSlot);
    let _e549 = unnamed_1.smokeMap[3i][1u];
    let _e551 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e534) + (128i * (_e536 - (i32(floor((f32(_e536) / f32(2i)))) * 2i)))), (i32(_e549) + (64i * (_e551 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e556 = n_16;
        if (_e556 < 4i) {
            let _e558 = n_16;
            let _e560 = n_16;
            smokeStep_1 = vec2<i32>((_e558 & 1i), (_e560 >> u32(1i)));
            let _e564 = first_1;
            let _e566 = smokeStep_1;
            texel_5 = (vec2<i32>(_e564) + _e566);
            let _e569 = smokeStep_1[0u];
            if (_e569 == 1i) {
                let _e572 = f_8[0u];
                local_46 = _e572;
            } else {
                let _e574 = f_8[0u];
                local_46 = (1f - _e574);
            }
            let _e576 = local_46;
            let _e578 = smokeStep_1[1u];
            if (_e578 == 1i) {
                let _e581 = f_8[1u];
                local_47 = _e581;
            } else {
                let _e583 = f_8[1u];
                local_47 = (1f - _e583);
            }
            let _e585 = local_47;
            share_2 = (_e576 * _e585);
            let _e588 = texel_5[0u];
            let _e589 = (_e588 < 0i);
            phi_2751_ = _e589;
            if !(_e589) {
                let _e592 = texel_5[0u];
                phi_2751_ = (_e592 > 63i);
            }
            let _e595 = phi_2751_;
            if _e595 {
                let _e597 = texel_5[0u];
                let _e600 = texel_5[1u];
                texel_5 = vec2<i32>(clamp(_e597, 0i, 63i), (63i - _e600));
            }
            let _e604 = texel_5[1u];
            let _e605 = (_e604 < 0i);
            phi_2770_ = _e605;
            if !(_e605) {
                let _e608 = texel_5[1u];
                phi_2770_ = (_e608 > 63i);
            }
            let _e611 = phi_2770_;
            if _e611 {
                let _e613 = texel_5[0u];
                let _e616 = texel_5[1u];
                texel_5 = vec2<i32>((63i - _e613), clamp(_e616, 0i, 63i));
            }
            let _e619 = origin_2;
            let _e620 = texel_5;
            texel_5 = (_e619 + (clamp(_e620, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e624 = share_2;
            let _e625 = texel_5;
            let _e626 = textureLoad(localLightDataTexture, _e625, 0i);
            let _e628 = smokeNear_2;
            smokeNear_2 = (_e628 + (_e626 * _e624));
            let _e630 = share_2;
            let _e631 = texel_5;
            let _e633 = textureLoad(localLightDataTexture, (_e631 + vec2<i32>(1i, 0i)), 0i);
            let _e635 = smokeFar_2;
            smokeFar_2 = (_e635 + (_e633 * _e630));
            continue;
        } else {
            break;
        }
        continuing {
            let _e637 = n_16;
            n_16 = (_e637 + 1i);
        }
    }
    let _e639 = smokeNear_2;
    param_225 = _e639;
    let _e640 = smokeFar_2;
    param_226 = _e640;
    let _e641 = at_10;
    param_227 = _e641;
    let _e642 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_225), (&param_226), (&param_227));
    return _e642;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_11: i32;
    var param_228: i32;
    var param_229: i32;
    var param_230: i32;
    var param_231: i32;

    let _e439 = unnamed_1.localLights[0i][0u];
    let _e442 = (*tile_1);
    at_11 = ((4i * i32(_e439)) + (4i * _e442));
    let _e445 = at_11;
    param_228 = _e445;
    let _e446 = lightTexel_u0028_i1_u003b((&param_228));
    let _e447 = at_11;
    param_229 = (_e447 + 1i);
    let _e449 = lightTexel_u0028_i1_u003b((&param_229));
    let _e450 = at_11;
    param_230 = (_e450 + 2i);
    let _e452 = lightTexel_u0028_i1_u003b((&param_230));
    let _e453 = at_11;
    param_231 = (_e453 + 3i);
    let _e455 = lightTexel_u0028_i1_u003b((&param_231));
    return mat4x4<f32>(vec4<f32>(_e446.x, _e446.y, _e446.z, _e446.w), vec4<f32>(_e449.x, _e449.y, _e449.z, _e449.w), vec4<f32>(_e452.x, _e452.y, _e452.z, _e452.w), vec4<f32>(_e455.x, _e455.y, _e455.z, _e455.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_6: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_48: i32;
    var param_234: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_235: i32;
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
    var param_236: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_3: f32;
    var gap_5: vec4<f32>;
    var a_7: f32;
    var param_237: f32;
    var b_5: f32;
    var param_238: f32;
    var c_10: f32;
    var param_239: f32;
    var d_24: f32;
    var param_240: f32;
    var phi_4454_: bool;
    var phi_4465_: bool;

    let _e479 = textureDimensions(localShadowMapTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e479));
    let _e483 = size_6[0u];
    tile_2 = vec2((_e483 / 6f));
    let _e486 = (*setting);
    slot = (i32(_e486) - 1i);
    let _e490 = size_6[1u];
    let _e492 = tile_2[1u];
    rows = i32(((_e490 / _e492) + 0.5f));
    let _e496 = (*distanceToLight);
    let _e499 = tile_2[0u];
    footprint = ((2f * _e496) / _e499);
    let _e501 = (*shadowSpread);
    let _e502 = footprint;
    footprint = (_e502 * _e501);
    let _e504 = surfaceNormal_1;
    param_232 = _e504;
    param_233 = vec3<f32>(0f, 1f, 0f);
    let _e505 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_232), (&param_233));
    normal = _e505;
    let _e506 = normal;
    let _e507 = (*l_4);
    nl_1 = dot(_e506, _e507);
    let _e509 = nl_1;
    if (_e509 < 0f) {
        let _e511 = normal;
        normal = -(_e511);
    }
    let _e513 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e513 > 1f));
    let _e516 = world_1;
    let _e517 = shadowOffset;
    let _e519 = footprint;
    let _e520 = normal;
    let _e521 = nl_1;
    let _e522 = nl_1;
    let _e528 = towardLight;
    let _e529 = (*l_4);
    receiver = ((_e516 + _e517) + (((_e520 * sqrt(max(0f, (1f - (_e521 * _e522))))) + (_e529 * _e528)) * _e519));
    let _e534 = (*spot);
    if _e534 {
        local_48 = 0i;
    } else {
        let _e535 = receiver;
        let _e536 = (*position);
        param_234 = (_e535 - _e536);
        let _e538 = pointFace_u0028_vf3_u003b((&param_234));
        local_48 = _e538;
    }
    let _e539 = local_48;
    face_3 = _e539;
    let _e540 = slot;
    let _e541 = rows;
    let _e543 = face_3;
    let _e545 = slot;
    let _e546 = rows;
    cell_2 = vec2<i32>(((_e540 / _e541) + _e543), (_e545 - (i32(floor((f32(_e545) / f32(_e546)))) * _e546)));
    let _e556 = cell_2[1u];
    let _e559 = cell_2[0u];
    param_235 = ((6i * _e556) + _e559);
    let _e561 = localShadowMatrix_u0028_i1_u003b((&param_235));
    let _e562 = receiver;
    clip_4 = (_e561 * vec4<f32>(_e562.x, _e562.y, _e562.z, 1f));
    let _e569 = clip_4[3u];
    if (_e569 <= 0f) {
        return 1f;
    }
    let _e571 = clip_4;
    let _e574 = clip_4[3u];
    p_13 = (_e571.xyz / vec3(_e574));
    let _e578 = p_13[2u];
    let _e579 = (_e578 < 0f);
    phi_4454_ = _e579;
    if !(_e579) {
        let _e582 = p_13[2u];
        phi_4454_ = (_e582 > 1f);
    }
    let _e585 = phi_4454_;
    phi_4465_ = _e585;
    if !(_e585) {
        let _e587 = p_13;
        phi_4465_ = any((abs(_e587.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e593 = phi_4465_;
    if _e593 {
        return 1f;
    }
    let _e594 = p_13;
    uv_9 = ((_e594.xy * 0.5f) + vec2(0.5f));
    let _e600 = uv_9[1u];
    uv_9[1u] = (1f - _e600);
    let _e603 = uv_9;
    let _e604 = tile_2;
    texel_6 = ((_e603 * _e604) - vec2(0.5f));
    let _e608 = texel_6;
    first_2 = (floor(_e608) + vec2(0.5f));
    let _e612 = tile_2;
    let _e613 = cell_2;
    origin_3 = (_e612 * vec2<f32>(_e613));
    let _e616 = origin_3;
    let _e617 = first_2;
    let _e618 = tile_2;
    let _e623 = size_6;
    lo_5 = ((_e616 + clamp(_e617, vec2<f32>(0.5f, 0.5f), (_e618 - vec2(0.5f)))) / _e623);
    let _e625 = origin_3;
    let _e626 = first_2;
    let _e629 = tile_2;
    let _e634 = size_6;
    hi_5 = ((_e625 + clamp((_e626 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e629 - vec2(0.5f)))) / _e634);
    let _e636 = texel_6;
    f_9 = fract(_e636);
    let _e639 = p_13[2u];
    z_3 = (_e639 - 0.0000005f);
    let _e641 = lo_5;
    let _e642 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e641, 0f);
    let _e645 = hi_5[0u];
    let _e647 = lo_5[1u];
    let _e649 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e645, _e647), 0f);
    let _e652 = lo_5[0u];
    let _e654 = hi_5[1u];
    let _e656 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e652, _e654), 0f);
    let _e658 = hi_5;
    let _e659 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e658, 0f);
    storedDepth = vec4<f32>(_e642.x, _e649.x, _e656.x, _e659.x);
    let _e662 = entersSurface_u0028_();
    lightEnters_2 = _e662;
    let _e663 = lightEnters_2;
    if _e663 {
        let _e665 = cell_2[1u];
        let _e668 = cell_2[0u];
        param_236 = ((6i * _e665) + _e668);
        let _e670 = localShadowMatrix_u0028_i1_u003b((&param_236));
        m_1 = _e670;
        let _e673 = m_1[0][2u];
        let _e676 = m_1[1][2u];
        let _e679 = m_1[2][2u];
        alongZ = vec3<f32>(_e673, _e676, _e679);
        let _e683 = m_1[0][3u];
        let _e686 = m_1[1][3u];
        let _e689 = m_1[2][3u];
        alongW = vec3<f32>(_e683, _e686, _e689);
        let _e691 = alongZ;
        let _e692 = alongW;
        let _e694 = alongW;
        let _e695 = alongW;
        slope_1 = (dot(_e691, _e692) / dot(_e694, _e695));
        let _e700 = m_1[3][2u];
        let _e701 = slope_1;
        let _e704 = m_1[3][3u];
        start_3 = (_e700 - (_e701 * _e704));
        let _e708 = clip_4[3u];
        let _e709 = start_3;
        let _e710 = storedDepth;
        let _e711 = slope_1;
        gap_5 = (vec4(_e708) - (vec4(_e709) / min((_e710 - vec4(_e711)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e720 = gap_5[0u];
        param_237 = _e720;
        let _e721 = pastOccluder_u0028_f1_u003b((&param_237));
        a_7 = _e721;
        let _e723 = gap_5[1u];
        param_238 = _e723;
        let _e724 = pastOccluder_u0028_f1_u003b((&param_238));
        b_5 = _e724;
        let _e726 = gap_5[2u];
        param_239 = _e726;
        let _e727 = pastOccluder_u0028_f1_u003b((&param_239));
        c_10 = _e727;
        let _e729 = gap_5[3u];
        param_240 = _e729;
        let _e730 = pastOccluder_u0028_f1_u003b((&param_240));
        d_24 = _e730;
    } else {
        let _e731 = z_3;
        let _e733 = storedDepth[0u];
        a_7 = step(_e731, _e733);
        let _e735 = z_3;
        let _e737 = storedDepth[1u];
        b_5 = step(_e735, _e737);
        let _e739 = z_3;
        let _e741 = storedDepth[2u];
        c_10 = step(_e739, _e741);
        let _e743 = z_3;
        let _e745 = storedDepth[3u];
        d_24 = step(_e743, _e745);
    }
    let _e747 = a_7;
    let _e748 = b_5;
    let _e750 = f_9[0u];
    let _e752 = c_10;
    let _e753 = d_24;
    let _e755 = f_9[0u];
    let _e758 = f_9[1u];
    let _e760 = (*setting);
    return mix(mix(mix(_e747, _e748, _e750), mix(_e752, _e753, _e755), _e758), 1f, fract(_e760));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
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
    var local_49: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e454 = (*v_9);
    let _e455 = (*l_5);
    param_241 = (_e454 + _e455);
    let _e457 = (*n_17);
    param_242 = _e457;
    let _e458 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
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
    let _e475 = (*roughness_6);
    let _e476 = (*roughness_6);
    alpha = (_e475 * _e476);
    let _e478 = alpha;
    let _e479 = alpha;
    a2_1 = (_e478 * _e479);
    let _e481 = nh_1;
    let _e482 = nh_1;
    let _e485 = a2_1;
    let _e486 = nh_1;
    let _e488 = nh_1;
    f_10 = ((1f - (_e481 * _e482)) + ((_e485 * _e486) * _e488));
    let _e491 = a2_1;
    let _e492 = f_10;
    let _e494 = f_10;
    distribution = (_e491 / ((3.1415927f * _e492) * _e494));
    let _e497 = nl_2;
    let _e498 = nv_2;
    let _e499 = nv_2;
    let _e501 = a2_1;
    let _e504 = a2_1;
    let _e508 = nv_2;
    let _e509 = nl_2;
    let _e510 = nl_2;
    let _e512 = a2_1;
    let _e515 = a2_1;
    smith_1 = ((_e497 * sqrt((((_e498 * _e499) * (1f - _e501)) + _e504))) + (_e508 * sqrt((((_e509 * _e510) * (1f - _e512)) + _e515))));
    let _e520 = smith_1;
    if (_e520 > 0f) {
        let _e522 = (*highlight_1);
        let _e523 = distribution;
        let _e525 = smith_1;
        local_49 = ((_e522 * _e523) * (0.5f / _e525));
    } else {
        local_49 = 0f;
    }
    let _e528 = local_49;
    specular = _e528;
    let _e529 = vh_1;
    schlick_1 = pow((1f - _e529), 5f);
    let _e532 = (*base_4);
    let _e535 = specular;
    let _e537 = schlick_1;
    dielectric = mix((_e532 / vec3(3.1415927f)), vec3(_e535), vec3((1f * (0.04f + (0.96f * _e537)))));
    let _e543 = (*base_4);
    let _e544 = schlick_1;
    let _e547 = specular;
    metal = (mix(_e543, vec3<f32>(1f, 1f, 1f), vec3(_e544)) * _e547);
    let _e549 = nl_2;
    let _e551 = dielectric;
    let _e552 = metal;
    let _e553 = (*metallic_3);
    return (mix(_e551, _e552, vec3(_e553)) * (3.1415927f * _e549));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e434 = (*scatter)[0u];
    let _e436 = (*scatter)[1u];
    let _e438 = (*scatter)[2u];
    mostScatter = max(_e434, max(_e436, _e438));
    let _e441 = (*shadow_1);
    let _e444 = mostScatter;
    let _e445 = (*scatter);
    return pow(vec3(max(_e441, 0.00001f)), clamp((vec3(_e444) / max(_e445, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_6: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_245: vec3<f32>;
    var param_246: f32;
    var param_247: f32;
    var param_248: f32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;

    let _e452 = (*v_10);
    let _e453 = (*l_6);
    param_243 = (_e452 + _e453);
    let _e455 = (*n_18);
    param_244 = _e455;
    let _e456 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
    h_6 = _e456;
    let _e457 = (*n_18);
    let _e458 = (*l_6);
    let _e461 = (*smoothNormal);
    let _e462 = (*l_6);
    let _e465 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e457, _e458)), vec3(dot(_e461, _e462)), min((_e465 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e469 = facing_1;
    let _e470 = (*scatter_1);
    let _e472 = (*scatter_1);
    wrapLight = clamp(((_e469 + _e470) / (vec3(1f) + _e472)), vec3(0f), vec3(1f));
    let _e479 = wrapLight;
    let _e481 = (*scatter_1);
    let _e485 = (*scatter_1);
    let _e489 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e479, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e481)) * (vec3(2f) + _e485)) / (vec3(2f) + (_e489 * 2f)));
    let _e494 = (*v_10);
    let _e495 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e494, _e495), 0f, 1f)), 5f))));
    let _e503 = (*base_5);
    let _e504 = fresnel;
    let _e507 = wrapDiffuse;
    param_245 = vec3<f32>(0f, 0f, 0f);
    param_246 = 0f;
    let _e509 = (*roughness_7);
    param_247 = _e509;
    let _e510 = (*highlight_2);
    param_248 = _e510;
    let _e511 = (*n_18);
    param_249 = _e511;
    let _e512 = (*v_10);
    param_250 = _e512;
    let _e513 = (*l_6);
    param_251 = _e513;
    let _e514 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251));
    return (((_e503 * (1f - _e504)) * _e507) + _e514);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e432 = (*width_1);
    let _e434 = (*offset_13);
    let _e436 = (*offset_13);
    let _e438 = (*width_1);
    let _e439 = (*width_1);
    return ((0.3989423f / _e432) * exp((((-0.5f * _e434) * _e436) / (_e438 * _e439))));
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
    var param_252: f32;
    var param_253: f32;
    var bentIndex: f32;
    var h_7: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_254: f32;
    var param_255: f32;
    var edge_4: f32;
    var param_256: f32;
    var param_257: f32;
    var facing_2: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e466 = (*highlight_3);
    (*highlight_3) = (_e466 * 1f);
    let _e468 = (*t_3);
    let _e469 = (*l_7);
    sinL = clamp(dot(_e468, _e469), -1f, 1f);
    let _e472 = (*t_3);
    let _e473 = (*v_11);
    sinV = clamp(dot(_e472, _e473), -1f, 1f);
    let _e476 = sinV;
    let _e478 = sinL;
    cosD = cos((0.5f * abs((asin(_e476) - asin(_e478)))));
    let _e484 = (*l_7);
    let _e485 = sinL;
    let _e486 = (*t_3);
    lAcross = (_e484 - (_e486 * _e485));
    let _e489 = (*v_11);
    let _e490 = sinV;
    let _e491 = (*t_3);
    vAcross = (_e489 - (_e491 * _e490));
    let _e494 = lAcross;
    let _e495 = vAcross;
    let _e497 = lAcross;
    let _e498 = lAcross;
    let _e500 = vAcross;
    let _e501 = vAcross;
    cosPhi = (dot(_e494, _e495) * inverseSqrt(((dot(_e497, _e498) * dot(_e500, _e501)) + 0.000001f)));
    let _e507 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e507)), 0f, 1f));
    let _e512 = (*roughness_8);
    let _e513 = (*roughness_8);
    width_2 = max((_e512 * _e513), 0.03f);
    let _e518 = unnamed.drawFiber[1u];
    scaleLean = _e518;
    let _e519 = sinL;
    let _e520 = sinV;
    sinSum = (_e519 + _e520);
    let _e522 = (*v_11);
    let _e523 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e522, _e523))), 0f, 1f))), 5f);
    let _e531 = (*base_6);
    hairPigment = clamp(_e531, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e533 = (*highlight_3);
    let _e534 = sinSum;
    let _e535 = scaleLean;
    let _e538 = width_2;
    param_252 = _e538;
    param_253 = (_e534 + (2f * _e535));
    let _e539 = strandLobe_u0028_f1_u003b_f1_u003b((&param_252), (&param_253));
    let _e542 = cosHalf;
    let _e544 = grazeWeight;
    light_9 = vec3(((((_e533 * _e539) * 0.25f) * _e542) * (0.0465f + (0.9535f * _e544))));
    let _e549 = cosD;
    let _e551 = cosD;
    bentIndex = ((1.19f / _e549) + (0.36f * _e551));
    let _e554 = cosPhi;
    let _e557 = bentIndex;
    let _e560 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e554)) / _e557)) * _e560);
    let _e562 = cosD;
    let _e563 = h_7;
    let _e564 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e562 * sqrt(clamp((1f - (_e563 * _e564)), 0f, 1f)))), 5f))));
    let _e575 = hairPigment;
    let _e576 = h_7;
    let _e577 = h_7;
    let _e579 = bentIndex;
    let _e580 = bentIndex;
    let _e587 = cosD;
    passOnce = pow(_e575, vec3(((0.5f * sqrt(clamp((1f - ((_e576 * _e577) / (_e579 * _e580))), 0f, 1f))) / _e587)));
    let _e593 = unnamed.drawFiber[0u];
    let _e594 = width_2;
    let _e596 = sinSum;
    let _e597 = scaleLean;
    param_254 = (0.5f * _e594);
    param_255 = (_e596 - _e597);
    let _e599 = strandLobe_u0028_f1_u003b_f1_u003b((&param_254), (&param_255));
    let _e601 = cosPhi;
    let _e606 = passIn;
    let _e608 = passIn;
    let _e610 = passOnce;
    let _e612 = light_9;
    light_9 = (_e612 + (_e610 * ((((_e593 * _e599) * exp(((-3.65f * _e601) - 3.98f))) * _e606) * _e608)));
    let _e614 = cosD;
    edge_4 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e614)), 5f))));
    let _e621 = (*highlight_3);
    let _e622 = width_2;
    let _e624 = sinSum;
    let _e625 = scaleLean;
    param_256 = (2f * _e622);
    param_257 = (_e624 - (4f * _e625));
    let _e628 = strandLobe_u0028_f1_u003b_f1_u003b((&param_256), (&param_257));
    let _e630 = cosPhi;
    let _e635 = edge_4;
    let _e637 = edge_4;
    let _e639 = edge_4;
    let _e642 = hairPigment;
    let _e643 = cosD;
    let _e648 = light_9;
    light_9 = (_e648 + (pow(_e642, vec3((0.8f / _e643))) * (((((_e621 * _e628) * exp(((17f * _e630) - 16.78f))) * _e635) * _e637) * (1f - _e639))));
    let _e650 = vAcross;
    param_258 = _e650;
    let _e651 = (*v_11);
    param_259 = _e651;
    let _e652 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_258), (&param_259));
    facing_2 = _e652;
    let _e653 = facing_2;
    let _e654 = (*l_7);
    wrapLight_1 = clamp(((dot(_e653, _e654) + 1f) * 0.25f), 0f, 1f);
    let _e659 = hairPigment;
    pigmentLuma = max(dot(_e659, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e662 = hairPigment;
    let _e664 = wrapLight_1;
    let _e668 = hairPigment;
    let _e669 = pigmentLuma;
    let _e672 = (*shadow_2);
    let _e677 = light_9;
    light_9 = (_e677 + (((sqrt(_e662) * _e664) / vec3(3.1415927f)) * pow((_e668 / vec3(_e669)), vec3((1f - _e672)))));
    let _e679 = light_9;
    return (max(_e679, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var local_50: vec2<f32>;

    let _e452 = unnamed_1.snowTracks[0i][3u];
    side_5 = _e452;
    let _e453 = (*p_14);
    let _e458 = unnamed_1.snowTracks[0i][2u];
    at_12 = (_e453.xz / vec2(_e458));
    let _e461 = at_12;
    let _e464 = unnamed_1.snowTracks[0i];
    inside_6 = (_e461 - _e464.xy);
    let _e467 = inside_6;
    let _e468 = side_5;
    let _e469 = inside_6;
    border = min(_e467, (vec2(_e468) - _e469));
    let _e474 = border[0u];
    let _e476 = border[1u];
    if (min(_e474, _e476) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e479 = at_12;
    center_2 = floor(_e479);
    let _e481 = at_12;
    let _e482 = center_2;
    f_11 = (_e481 - _e482);
    let _e485 = f_11[0u];
    let _e489 = f_11[0u];
    let _e493 = f_11[0u];
    let _e496 = f_11[0u];
    let _e498 = f_11[0u];
    let _e502 = f_11[0u];
    let _e505 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e485)) * (1f - _e489)), ((0.5f + _e493) - (_e496 * _e498)), ((0.5f * _e502) * _e505));
    let _e509 = f_11[1u];
    let _e513 = f_11[1u];
    let _e517 = f_11[1u];
    let _e520 = f_11[1u];
    let _e522 = f_11[1u];
    let _e526 = f_11[1u];
    let _e529 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e509)) * (1f - _e513)), ((0.5f + _e517) - (_e520 * _e522)), ((0.5f * _e526) * _e529));
    let _e533 = f_11[0u];
    let _e536 = f_11[0u];
    let _e540 = f_11[0u];
    dx = vec3<f32>((_e533 - 1f), (1f - (2f * _e536)), _e540);
    let _e543 = f_11[1u];
    let _e546 = f_11[1u];
    let _e550 = f_11[1u];
    dz = vec3<f32>((_e543 - 1f), (1f - (2f * _e546)), _e550);
    let _e552 = center_2;
    first_3 = (vec2<i32>(_e552) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e556 = z_4;
        if (_e556 < 3i) {
            x_3 = 0i;
            loop {
                let _e558 = x_3;
                if (_e558 < 3i) {
                    let _e560 = first_3;
                    let _e561 = x_3;
                    let _e562 = z_4;
                    let _e565 = side_5;
                    texel_7 = ((_e560 + vec2<i32>(_e561, _e562)) & vec2((i32(_e565) - 1i)));
                    let _e573 = unnamed_1.snowTracks[1i][1u];
                    let _e576 = texel_7[0u];
                    let _e581 = texel_7[1u];
                    let _e583 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e573) + (_e576 >> u32(1i))), _e581), 0i);
                    pair = _e583;
                    let _e585 = texel_7[0u];
                    if ((_e585 & 1i) == 0i) {
                        let _e588 = pair;
                        local_50 = _e588.xy;
                    } else {
                        let _e590 = pair;
                        local_50 = _e590.zw;
                    }
                    let _e592 = local_50;
                    level_2 = _e592;
                    let _e594 = level_2[1u];
                    let _e596 = (*p_14)[1u];
                    if (abs((_e594 - _e596)) > 0.6f) {
                        continue;
                    }
                    let _e601 = level_2[0u];
                    let _e605 = unnamed_1.snowTracks[1i][0u];
                    let _e608 = x_3;
                    let _e610 = dx[_e608];
                    let _e611 = z_4;
                    let _e613 = wz[_e611];
                    let _e615 = x_3;
                    let _e617 = wx[_e615];
                    let _e618 = z_4;
                    let _e620 = dz[_e618];
                    let _e622 = x_3;
                    let _e624 = wx[_e622];
                    let _e625 = z_4;
                    let _e627 = wz[_e625];
                    let _e631 = track;
                    track = (_e631 + (vec3<f32>((_e610 * _e613), (_e617 * _e620), (_e624 * _e627)) * max((_e601 - _e605), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e633 = x_3;
                    x_3 = (_e633 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e635 = z_4;
            z_4 = (_e635 + 1i);
        }
    }
    let _e640 = unnamed_1.snowTracks[0i][2u];
    let _e641 = track;
    let _e644 = (_e641.xy / vec2(_e640));
    track[0u] = _e644.x;
    track[1u] = _e644.y;
    let _e649 = track;
    let _e650 = side_5;
    let _e653 = border[0u];
    let _e655 = border[1u];
    return (_e649 * smoothstep(2f, (0.1f * _e650), min(_e653, _e655)));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_260: vec2<f32>;
    var center_3: vec2<f32>;
    var param_261: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_51: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e446 = layer_5;
        if (_e446 < 2i) {
            let _e448 = (*xz);
            let _e450 = layer_5;
            let _e453 = layer_5;
            p_15 = ((_e448 * 3.1f) + vec2<f32>((f32(_e450) * 17.3f), (f32(_e453) * 7.9f)));
            let _e458 = p_15;
            cell_3 = floor(_e458);
            let _e460 = cell_3;
            let _e461 = layer_5;
            param_260 = (_e460 + vec2((f32(_e461) * 31f)));
            let _e466 = hash21_u0028_vf2_u003b((&param_260));
            seed = _e466;
            let _e467 = cell_3;
            let _e470 = seed;
            let _e471 = cell_3;
            param_261 = (_e471 + vec2(5.7f));
            let _e474 = hash21_u0028_vf2_u003b((&param_261));
            center_3 = ((_e467 + vec2(0.25f)) + (vec2<f32>(_e470, _e474) * 0.5f));
            let _e478 = (*time);
            let _e480 = seed;
            age = fract(((_e478 * 1.1f) + (_e480 * 7.3f)));
            let _e484 = p_15;
            let _e485 = center_3;
            d_25 = (_e484 - _e485);
            let _e487 = d_25;
            r_4 = length(_e487);
            let _e489 = r_4;
            let _e490 = age;
            ring = (_e489 - (_e490 * 0.45f));
            let _e493 = ring;
            let _e496 = ring;
            let _e498 = ring;
            let _e503 = age;
            wave = ((sin((_e493 * 42f)) * exp(((-(_e496) * _e498) * 160f))) * (1f - _e503));
            let _e506 = r_4;
            if (_e506 > 0.0001f) {
                let _e508 = d_25;
                let _e509 = r_4;
                let _e512 = wave;
                local_51 = ((_e508 / vec2(_e509)) * _e512);
            } else {
                local_51 = vec2<f32>(0f, 0f);
            }
            let _e514 = local_51;
            let _e515 = slope_2;
            slope_2 = (_e515 + _e514);
            continue;
        } else {
            break;
        }
        continuing {
            let _e517 = layer_5;
            layer_5 = (_e517 + 1i);
        }
    }
    let _e519 = slope_2;
    return (_e519 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_262: vec3<f32>;
    var cover_3: f32;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: i32;
    var wet: f32;
    var snow: f32;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_269: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_52: vec2<f32>;
    var param_272: vec2<f32>;
    var param_273: f32;
    var level_3: f32;
    var track_1: vec3<f32>;
    var local_53: vec3<f32>;
    var param_274: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_275: vec2<f32>;

    let _e468 = world_1;
    param_262 = _e468;
    let _e469 = shelterCover_u0028_vf3_u003b((&param_262));
    boxes = _e469;
    let _e470 = boxes;
    let _e471 = world_1;
    param_263 = _e471;
    let _e472 = (*geometric);
    param_264 = _e472;
    param_265 = 0i;
    let _e473 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_263), (&param_264), (&param_265));
    cover_3 = max(_e470, _e473);
    let _e478 = unnamed_1.weatherData[0i][0u];
    let _e482 = unnamed_1.weatherData[1i][0u];
    let _e483 = cover_3;
    wet = mix(_e478, _e482, _e483);
    snow = 0f;
    let _e488 = unnamed_1.weatherData[0i][2u];
    let _e492 = unnamed_1.weatherData[1i][1u];
    if ((_e488 + _e492) > 0f) {
        let _e498 = unnamed_1.weatherData[0i][2u];
        let _e502 = unnamed_1.weatherData[1i][1u];
        let _e503 = boxes;
        let _e504 = world_1;
        param_266 = _e504;
        let _e505 = (*geometric);
        param_267 = _e505;
        param_268 = 1i;
        let _e506 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_266), (&param_267), (&param_268));
        snow = mix(_e498, _e502, max(_e503, _e506));
    }
    let _e512 = unnamed_1.weatherData[0i][1u];
    let _e513 = cover_3;
    puddles = (_e512 * (1f - _e513));
    let _e519 = unnamed_1.weatherData[20i][3u];
    let _e520 = cover_3;
    rings = (_e519 * (1f - _e520));
    let _e524 = (*geometric)[1u];
    up_1 = clamp(_e524, 0f, 1f);
    let _e526 = world_1;
    let _e531 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e526.xz / vec2(max(_e531, 0.001f)));
    let _e535 = xz_1;
    param_269 = _e535;
    let _e536 = noise2_u0028_vf2_u003b((&param_269));
    let _e538 = xz_1;
    param_270 = ((_e538 * 2.7f) + vec2(3.1f));
    let _e542 = noise2_u0028_vf2_u003b((&param_270));
    let _e545 = xz_1;
    param_271 = ((_e545 * 7.3f) + vec2(1.7f));
    let _e549 = noise2_u0028_vf2_u003b((&param_271));
    pattern = (((0.62f * _e536) + (0.26f * _e542)) + (0.12f * _e549));
    let _e552 = wet;
    if (_e552 > 0f) {
        let _e554 = wet;
        let _e555 = up_1;
        let _e559 = pattern;
        w_2 = ((_e554 * (0.45f + (0.55f * _e555))) * (0.85f + (0.3f * _e559)));
        let _e563 = w_2;
        w_2 = clamp(_e563, 0f, 1f);
        let _e565 = w_2;
        let _e567 = (*metallic_4);
        let _e571 = (*base_7);
        (*base_7) = (_e571 * (1f - ((0.5f * _e565) * (1f - _e567))));
        let _e573 = (*roughness_9);
        let _e574 = (*roughness_9);
        let _e576 = w_2;
        (*roughness_9) = mix(_e573, min(_e574, 0.12f), _e576);
    }
    let _e578 = puddles;
    let _e580 = up_1;
    if ((_e578 > 0f) && (_e580 > 0.9f)) {
        let _e583 = puddles;
        let _e586 = puddles;
        let _e589 = pattern;
        let _e592 = up_1;
        water = (smoothstep(((1f - _e583) - 0.04f), ((1f - _e586) + 0.04f), (1f - _e589)) * smoothstep(0.9f, 0.97f, _e592));
        let _e595 = water;
        let _e597 = (*metallic_4);
        let _e601 = (*base_7);
        (*base_7) = (_e601 * (1f - ((0.35f * _e595) * (1f - _e597))));
        let _e603 = (*metallic_4);
        let _e604 = water;
        (*metallic_4) = mix(_e603, 0f, _e604);
        let _e606 = (*roughness_9);
        let _e607 = water;
        (*roughness_9) = mix(_e606, 0.02f, _e607);
        let _e609 = (*ao_2);
        let _e610 = water;
        (*ao_2) = mix(_e609, 1f, _e610);
        let _e612 = rings;
        if (_e612 > 0f) {
            let _e614 = rings;
            let _e615 = world_1;
            param_272 = _e615.xz;
            let _e619 = unnamed.camera[3u];
            param_273 = _e619;
            let _e620 = ripples_u0028_vf2_u003b_f1_u003b((&param_272), (&param_273));
            local_52 = (_e620 * _e614);
        } else {
            local_52 = vec2<f32>(0f, 0f);
        }
        let _e622 = local_52;
        slope_3 = _e622;
        let _e623 = (*n_19);
        let _e625 = slope_3[0u];
        let _e628 = slope_3[1u];
        let _e632 = water;
        (*n_19) = normalize(mix(_e623, normalize(vec3<f32>(-(_e625), 1f, -(_e628))), vec3(_e632)));
    }
    let _e636 = snow;
    if (_e636 > 0f) {
        let _e638 = up_1;
        level_3 = smoothstep(0.35f, 0.8f, _e638);
        let _e643 = unnamed_1.snowTracks[1i][3u];
        if (_e643 > 0.5f) {
            let _e645 = world_1;
            param_274 = _e645;
            let _e646 = snowTrack_u0028_vf3_u003b((&param_274));
            local_53 = _e646;
        } else {
            local_53 = vec3<f32>(0f, 0f, 0f);
        }
        let _e647 = local_53;
        track_1 = _e647;
        let _e648 = snow;
        let _e652 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e648 * _e652);
        let _e655 = track_1[2u];
        let _e658 = snow;
        snow = (_e658 * (1f - smoothstep(0.75f, 1f, _e655)));
        let _e660 = level_3;
        let _e661 = snow;
        let _e664 = snow;
        let _e667 = pattern;
        let _e670 = world_1;
        param_275 = (_e670.xz * 9.1f);
        let _e673 = noise2_u0028_vf2_u003b((&param_275));
        lying = (_e660 * smoothstep(((1f - _e661) - 0.1f), ((1f - _e664) + 0.1f), ((1f - (0.5f * _e667)) - (0.5f * _e673))));
        let _e678 = lying;
        snowCover = _e678;
        let _e679 = (*base_7);
        let _e681 = track_1[2u];
        let _e685 = lying;
        (*base_7) = mix(_e679, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e681))), vec3(_e685));
        let _e688 = (*metallic_4);
        let _e689 = lying;
        (*metallic_4) = mix(_e688, 0f, _e689);
        let _e691 = (*roughness_9);
        let _e692 = lying;
        (*roughness_9) = mix(_e691, 0.7f, _e692);
        let _e694 = (*ao_2);
        let _e695 = lying;
        let _e698 = track_1[2u];
        let _e700 = level_3;
        (*ao_2) = (mix(_e694, 1f, _e695) * (1f - ((0.45f * _e698) * _e700)));
        let _e704 = (*n_19);
        let _e705 = (*geometric);
        let _e706 = lying;
        let _e709 = level_3;
        let _e710 = thickness_1;
        let _e713 = track_1[0u];
        let _e715 = track_1[1u];
        (*n_19) = normalize((mix(_e704, _e705, vec3(_e706)) + (vec3<f32>(_e713, 0f, _e715) * (_e709 * _e710))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;

    let _e437 = coord_1;
    let _e438 = dpdx(_e437);
    uvX = _e438;
    let _e439 = coord_1;
    let _e440 = dpdy(_e439);
    uvY = _e440;
    let _e442 = uvX[0u];
    let _e444 = uvY[1u];
    let _e447 = uvX[1u];
    let _e449 = uvY[0u];
    det_1 = ((_e442 * _e444) - (_e447 * _e449));
    let _e452 = (*dpdy_4);
    let _e454 = uvX[0u];
    let _e456 = (*dpdx_4);
    let _e458 = uvY[0u];
    let _e461 = det_1;
    param_276 = (((_e452 * _e454) - (_e456 * _e458)) * select(1f, -1f, (_e461 < 0f)));
    param_277 = vec3<f32>(0f, 1f, 0f);
    let _e465 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_276), (&param_277));
    return _e465;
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
    var local_54: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;

    let _e445 = world_1;
    let _e446 = dpdx(_e445);
    dx_1 = _e446;
    let _e447 = world_1;
    let _e448 = dpdy(_e447);
    dy = _e448;
    let _e449 = coord_1;
    let _e450 = dpdx(_e449);
    uvX_1 = _e450;
    let _e451 = coord_1;
    let _e452 = dpdy(_e451);
    uvY_1 = _e452;
    let _e454 = uvX_1[0u];
    let _e456 = uvY_1[1u];
    let _e459 = uvX_1[1u];
    let _e461 = uvY_1[0u];
    det_2 = ((_e454 * _e456) - (_e459 * _e461));
    let _e464 = det_2;
    let _e465 = det_2;
    let _e467 = uvX_1;
    let _e468 = uvX_1;
    let _e471 = uvY_1;
    let _e472 = uvY_1;
    if ((_e464 * _e465) <= ((0.0000000001f * dot(_e467, _e468)) * dot(_e471, _e472))) {
        let _e476 = (*n_20);
        return _e476;
    }
    let _e477 = dx_1;
    let _e479 = uvY_1[1u];
    let _e481 = dy;
    let _e483 = uvX_1[1u];
    let _e486 = det_2;
    du = (((_e477 * _e479) - (_e481 * _e483)) * sign(_e486));
    let _e489 = dy;
    let _e491 = uvX_1[0u];
    let _e493 = dx_1;
    let _e495 = uvY_1[0u];
    let _e498 = det_2;
    dv = (((_e489 * _e491) - (_e493 * _e495)) * sign(_e498));
    let _e501 = du;
    let _e502 = (*n_20);
    let _e503 = (*n_20);
    let _e504 = du;
    tangent = (_e501 - (_e502 * dot(_e503, _e504)));
    let _e508 = tangent;
    let _e509 = tangent;
    let _e511 = du;
    let _e512 = du;
    if (dot(_e508, _e509) <= (0.0000000001f * dot(_e511, _e512))) {
        let _e516 = (*n_20);
        return _e516;
    }
    let _e517 = tangent;
    tangent = normalize(_e517);
    let _e519 = (*n_20);
    let _e520 = tangent;
    bitangent = cross(_e519, _e520);
    let _e522 = bitangent;
    let _e523 = dv;
    handedness = dot(_e522, _e523);
    let _e525 = handedness;
    let _e526 = handedness;
    let _e528 = dv;
    let _e529 = dv;
    if ((_e525 * _e526) <= (0.0000000001f * dot(_e528, _e529))) {
        let _e533 = (*n_20);
        return _e533;
    }
    let _e534 = (*sampleRGB);
    local_54 = ((_e534 * 2f) - vec3(1f));
    let _e540 = unnamed.emissionNormal[3u];
    let _e541 = local_54;
    let _e543 = (_e541.xy * _e540);
    local_54[0u] = _e543.x;
    local_54[1u] = _e543.y;
    let _e548 = tangent;
    let _e550 = local_54[0u];
    let _e552 = bitangent;
    let _e553 = handedness;
    let _e557 = local_54[1u];
    let _e560 = (*n_20);
    let _e562 = local_54[2u];
    param_278 = (((_e548 * _e550) + ((_e552 * sign(_e553)) * _e557)) + (_e560 * _e562));
    let _e565 = (*n_20);
    param_279 = _e565;
    let _e566 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
    return _e566;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_21: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_55: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: f32;
    var param_295: f32;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var l_8: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var local_56: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var local_57: f32;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec2<f32>;
    var param_314: f32;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: f32;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: f32;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: f32;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: f32;
    var param_334: f32;
    var param_335: f32;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_58: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_339: i32;
    var entry: vec2<f32>;
    var local_59: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_340: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_341: i32;
    var intensity_1: vec4<f32>;
    var param_342: i32;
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
    var param_343: i32;
    var param_344: i32;
    var param_345: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_346: i32;
    var settings_1: vec4<f32>;
    var param_347: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_348: f32;
    var param_349: bool;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: f32;
    var param_353: f32;
    var local_60: f32;
    var param_354: i32;
    var param_355: i32;
    var param_356: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_360: f32;
    var param_361: f32;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: f32;
    var param_365: f32;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_373: vec3<f32>;
    var param_374: f32;
    var param_375: f32;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: f32;
    var param_382: f32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: f32;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: f32;
    var param_393: f32;
    var param_394: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_61: f32;
    var reflection_2: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: f32;
    var param_400: f32;
    var param_401: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored_1: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: f32;
    var param_406: f32;
    var param_407: f32;
    var param_408: vec3<f32>;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: f32;
    var param_414: vec3<f32>;
    var view_1: i32;
    var param_415: i32;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: f32;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var param_422: f32;
    var radiance: vec3<f32>;
    var param_423: vec3<f32>;
    var param_424: vec3<f32>;
    var phi_9044_: bool;
    var phi_9100_: bool;
    var phi_9205_: bool;
    var phi_9213_: bool;
    var phi_9225_: bool;
    var phi_9240_: bool;
    var phi_9727_: bool;

    let _e664 = unnamed.baseFactor;
    let _e665 = albedo_1;
    base_8 = (_e664 * _e665);
    let _e668 = unnamed.emissionNormal;
    emission = _e668.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e670 = surfaceNormal_1;
    param_280 = _e670;
    param_281 = vec3<f32>(0f, 1f, 0f);
    let _e671 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_280), (&param_281));
    n_21 = _e671;
    let _e672 = world_1;
    let _e673 = dpdx(_e672);
    dpdx_5 = _e673;
    let _e674 = world_1;
    let _e675 = dpdy(_e674);
    dpdy_5 = _e675;
    let _e677 = gl_FragCoord_1[2u];
    let _e678 = dpdx(_e677);
    let _e680 = gl_FragCoord_1[2u];
    let _e681 = dpdy(_e680);
    depthSlope_2 = vec2<f32>(_e678, _e681);
    let _e684 = metalRoughOcclusion[3u];
    if (_e684 > 0.5f) {
        let _e686 = mapRegion;
        tile_3 = (_e686.zw * 0.5f);
        let _e689 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e689)));
        let _e694 = mapRegion;
        let _e696 = coord_1;
        let _e697 = tile_3;
        let _e699 = edge_5;
        let _e700 = edge_5;
        let _e701 = tile_3;
        let _e702 = edge_5;
        uv_10 = (_e694.xy + clamp((_e696 * _e697), _e699, max(_e700, (_e701 - _e702))));
        let _e707 = uv_10;
        let _e708 = textureSample(atlasTexture, atlasSampler, _e707);
        colorMap = _e708;
        let _e709 = colorMap;
        param_282 = _e709.xyz;
        let _e711 = srgbToLinear_u0028_vf3_u003b((&param_282));
        let _e713 = colorMap[3u];
        let _e718 = base_8;
        base_8 = (_e718 * vec4<f32>(_e711.x, _e711.y, _e711.z, _e713));
        let _e720 = uv_10;
        let _e722 = tile_3[0u];
        let _e725 = textureSample(atlasTexture, atlasSampler, (_e720 + vec2<f32>(_e722, 0f)));
        let _e726 = n_21;
        param_283 = _e726;
        param_284 = _e725.xyz;
        let _e728 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_283), (&param_284));
        n_21 = _e728;
        let _e729 = uv_10;
        let _e731 = tile_3[1u];
        let _e734 = textureSample(atlasTexture, atlasSampler, (_e729 + vec2<f32>(0f, _e731)));
        orm = _e734.xyz;
        let _e736 = uv_10;
        let _e737 = tile_3;
        let _e739 = textureSample(atlasTexture, atlasSampler, (_e736 + _e737));
        param_285 = _e739.xyz;
        let _e741 = srgbToLinear_u0028_vf3_u003b((&param_285));
        let _e742 = emission;
        emission = (_e742 * _e741);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e746 = unnamed.drawFiber[3u];
    isStrand = (_e746 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e748 = isStrand;
    if _e748 {
        let _e751 = unnamed.drawFiber[3u];
        if (_e751 > 1.5f) {
            let _e753 = surfaceNormal_1;
            param_286 = _e753;
            param_287 = vec3<f32>(0f, 1f, 0f);
            let _e754 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_286), (&param_287));
            local_55 = _e754;
        } else {
            let _e755 = dpdx_5;
            param_288 = _e755;
            let _e756 = dpdy_5;
            param_289 = _e756;
            let _e757 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
            local_55 = _e757;
        }
        let _e758 = local_55;
        strand = _e758;
    }
    let _e760 = unnamed.drawScatter;
    scatter_2 = _e760.xyz;
    let _e763 = metalRoughOcclusion[0u];
    let _e765 = orm[2u];
    metallic_5 = clamp((_e763 * _e765), 0f, 1f);
    let _e769 = metalRoughOcclusion[1u];
    let _e771 = orm[1u];
    roughness_10 = clamp((_e769 * _e771), 0.045f, 1f);
    let _e775 = orm[0u];
    let _e777 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e775, _e777);
    let _e780 = unnamed.drawThin;
    thin = _e780.xyz;
    let _e785 = unnamed_1.weatherData[1i][3u];
    let _e786 = (_e785 > 0f);
    phi_9044_ = _e786;
    if !(_e786) {
        let _e790 = unnamed_1.weatherData[0i];
        let _e793 = unnamed_1.weatherData[0i];
        let _e798 = unnamed_1.weatherData[1i][0u];
        let _e803 = unnamed_1.weatherData[1i][1u];
        phi_9044_ = (((dot(_e790, _e793) + _e798) + _e803) > 0f);
    }
    let _e807 = phi_9044_;
    weather = _e807;
    if NO_WEATHER {
        weather = false;
    }
    let _e808 = weather;
    if _e808 {
        let _e809 = base_8;
        b_6 = _e809.xyz;
        let _e811 = surfaceNormal_1;
        param_290 = _e811;
        param_291 = vec3<f32>(0f, 1f, 0f);
        let _e812 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
        let _e813 = b_6;
        param_292 = _e813;
        let _e814 = metallic_5;
        param_293 = _e814;
        let _e815 = roughness_10;
        param_294 = _e815;
        let _e816 = ao_3;
        param_295 = _e816;
        let _e817 = n_21;
        param_296 = _e817;
        param_297 = _e812;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297));
        let _e818 = param_292;
        b_6 = _e818;
        let _e819 = param_293;
        metallic_5 = _e819;
        let _e820 = param_294;
        roughness_10 = _e820;
        let _e821 = param_295;
        ao_3 = _e821;
        let _e822 = param_296;
        n_21 = _e822;
        let _e823 = b_6;
        base_8[0u] = _e823.x;
        base_8[1u] = _e823.y;
        base_8[2u] = _e823.z;
    }
    let _e830 = base_8;
    shadedBase = _e830.xyz;
    let _e832 = metallic_5;
    let _e834 = snowCover;
    let _e837 = scatter_2;
    scatter_2 = (_e837 * ((1f - _e832) * (1f - _e834)));
    let _e841 = unnamed.drawScatter[3u];
    let _e842 = (_e841 > 0f);
    phi_9100_ = _e842;
    if _e842 {
        let _e843 = scatter_2;
        phi_9100_ = any((_e843 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e847 = phi_9100_;
    isSoft = _e847;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e848 = surfaceNormal_1;
    param_298 = _e848;
    let _e849 = n_21;
    param_299 = _e849;
    let _e850 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
    smoothNormal_1 = _e850;
    let _e851 = snowCover;
    if (_e851 > 0.5f) {
        isStrand = false;
    }
    let _e853 = isSoft;
    if _e853 {
        let _e856 = unnamed.drawScatter[3u];
        lightDepth = _e856;
        let _e857 = smoothNormal_1;
        let _e860 = unnamed.drawScatter[3u];
        shadowOffset = (_e857 * _e860);
    }
    let _e862 = isStrand;
    if _e862 {
        isSoft = false;
        let _e865 = unnamed.drawFiber[2u];
        lightDepth = _e865;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e866 = metallic_5;
    let _e868 = snowCover;
    let _e871 = thin;
    thin = (_e871 * ((1f - _e866) * (1f - _e868)));
    let _e873 = thin;
    translucent = any((_e873 > vec3<f32>(0f, 0f, 0f)));
    let _e876 = shadedBase;
    let _e877 = thin;
    let _e882 = shadedBase;
    shadedBase = (_e882 / max(vec3<f32>(1f, 1f, 1f), (_e876 * (vec3(1f) + _e877))));
    let _e884 = shadedBase;
    let _e885 = thin;
    farBase = (_e884 * _e885);
    let _e888 = unnamed.camera;
    let _e890 = world_1;
    param_300 = (_e888.xyz - _e890);
    let _e892 = n_21;
    param_301 = _e892;
    let _e893 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
    v_12 = _e893;
    let _e895 = unnamed.sun;
    param_302 = _e895.xyz;
    param_303 = vec3<f32>(0f, 0f, 0f);
    let _e897 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
    l_8 = _e897;
    let _e898 = isStrand;
    if _e898 {
        let _e901 = unnamed.drawFiber[3u];
        if (_e901 > 1.5f) {
            let _e903 = strand;
            let _e904 = v_12;
            param_304 = (_e903 + (_e904 * 0.5f));
            let _e907 = strand;
            param_305 = _e907;
            let _e908 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_304), (&param_305));
            local_56 = _e908;
        } else {
            let _e909 = v_12;
            let _e910 = strand;
            let _e911 = v_12;
            let _e912 = strand;
            param_306 = (_e909 - (_e910 * dot(_e911, _e912)));
            let _e916 = n_21;
            param_307 = _e916;
            let _e917 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_306), (&param_307));
            local_56 = _e917;
        }
        let _e918 = local_56;
        n_21 = _e918;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9205_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e922 = unnamed_1.cascadeView[3u];
        phi_9205_ = (_e922 < 0.5f);
    }
    let _e925 = phi_9205_;
    phi_9213_ = _e925;
    if !(_e925) {
        let _e927 = n_21;
        let _e928 = l_8;
        phi_9213_ = (dot(_e927, _e928) > 0f);
    }
    let _e932 = phi_9213_;
    let _e933 = translucent;
    let _e935 = isSoft;
    let _e937 = isStrand;
    let _e938 = (((_e932 || _e933) || _e935) || _e937);
    phi_9225_ = _e938;
    if !(_e938) {
        let _e940 = debugView_u0028_();
        phi_9225_ = (_e940 == 9i);
    }
    let _e943 = phi_9225_;
    if _e943 {
        let _e944 = surfaceNormal_1;
        param_308 = _e944;
        let _e945 = n_21;
        param_309 = _e945;
        let _e946 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
        let _e947 = translucent;
        phi_9240_ = _e947;
        if _e947 {
            let _e948 = n_21;
            let _e949 = l_8;
            phi_9240_ = (dot(_e948, _e949) < 0f);
        }
        let _e953 = phi_9240_;
        if _e953 {
            let _e956 = unnamed.drawThin[3u];
            local_57 = _e956;
        } else {
            local_57 = 0f;
        }
        param_310 = _e946;
        let _e957 = dpdx_5;
        param_311 = _e957;
        let _e958 = dpdy_5;
        param_312 = _e958;
        let _e959 = depthSlope_2;
        param_313 = _e959;
        let _e960 = local_57;
        param_314 = _e960;
        let _e961 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_310), (&param_311), (&param_312), (&param_313), (&param_314));
        shadow_3 = _e961;
        let _e962 = shadow_3;
        if (_e962 > 0f) {
            let _e964 = isStrand;
            if _e964 {
                let _e965 = shadedBase;
                param_315 = _e965;
                let _e966 = roughness_10;
                param_316 = _e966;
                param_317 = 1f;
                let _e967 = strand;
                param_318 = _e967;
                let _e968 = v_12;
                param_319 = _e968;
                let _e969 = l_8;
                param_320 = _e969;
                let _e970 = shadow_3;
                param_321 = _e970;
                let _e971 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321));
                direct_1 = _e971;
            } else {
                let _e972 = isSoft;
                if _e972 {
                    let _e973 = shadedBase;
                    param_322 = _e973;
                    let _e974 = roughness_10;
                    param_323 = _e974;
                    param_324 = 1f;
                    let _e975 = scatter_2;
                    param_325 = _e975;
                    let _e976 = n_21;
                    param_326 = _e976;
                    let _e977 = smoothNormal_1;
                    param_327 = _e977;
                    let _e978 = v_12;
                    param_328 = _e978;
                    let _e979 = l_8;
                    param_329 = _e979;
                    let _e980 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329));
                    let _e981 = shadow_3;
                    param_330 = _e981;
                    let _e982 = scatter_2;
                    param_331 = _e982;
                    let _e983 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_330), (&param_331));
                    let _e984 = shadow_3;
                    direct_1 = (_e980 * (_e983 / vec3(_e984)));
                } else {
                    let _e988 = shadedBase;
                    param_332 = _e988;
                    let _e989 = metallic_5;
                    param_333 = _e989;
                    let _e990 = roughness_10;
                    param_334 = _e990;
                    param_335 = 1f;
                    let _e991 = n_21;
                    param_336 = _e991;
                    let _e992 = v_12;
                    param_337 = _e992;
                    let _e993 = l_8;
                    param_338 = _e993;
                    let _e994 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338));
                    direct_1 = _e994;
                }
            }
            let _e995 = translucent;
            if _e995 {
                let _e996 = farBase;
                let _e997 = n_21;
                let _e998 = l_8;
                let _e1004 = direct_1;
                direct_1 = (_e1004 + (_e996 * (0.96f * max(-(dot(_e997, _e998)), 0f))));
            }
            let _e1008 = unnamed_1.skyLight[0i];
            let _e1010 = shadow_3;
            let _e1012 = direct_1;
            direct_1 = (_e1012 * (_e1008.xyz * _e1010));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1017 = unnamed_1.localLights[0i][0u];
    clustered = (_e1017 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1019 = clustered;
    if _e1019 {
        let _e1022 = unnamed_1.localLights[1i];
        grid_3 = _e1022;
        let _e1025 = unnamed_1.localLights[2i];
        slices = _e1025;
        let _e1026 = screenPosition;
        let _e1029 = screenPosition[2u];
        ndc_7 = (_e1026.xy / vec2(_e1029));
        let _e1032 = ndc_7;
        let _e1036 = grid_3;
        let _e1040 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1032 * 0.5f) + vec2(0.5f)) * _e1036.xy)), vec2<f32>(0f, 0f), (_e1040.xy - vec2(1f))));
        let _e1046 = world_1;
        let _e1048 = unnamed.camera;
        range_3 = length((_e1046 - _e1048.xyz));
        let _e1052 = range_3;
        let _e1054 = slices[0u];
        if (_e1052 <= _e1054) {
            local_58 = 0i;
        } else {
            let _e1056 = range_3;
            let _e1058 = slices[0u];
            let _e1062 = slices[1u];
            local_58 = i32(floor((log((_e1056 / _e1058)) * _e1062)));
        }
        let _e1066 = local_58;
        slice = _e1066;
        let _e1067 = slice;
        let _e1069 = grid_3[2u];
        if (_e1067 < i32(_e1069)) {
            let _e1072 = slice;
            let _e1074 = grid_3[1u];
            let _e1078 = tile_4[1u];
            let _e1081 = grid_3[0u];
            let _e1085 = tile_4[0u];
            cluster = ((((_e1072 * i32(_e1074)) + _e1078) * i32(_e1081)) + _e1085);
            let _e1088 = grid_3[3u];
            let _e1090 = cluster;
            param_339 = (i32(_e1088) + (_e1090 / 2i));
            let _e1093 = lightTexel_u0028_i1_u003b((&param_339));
            ranges = _e1093;
            let _e1094 = cluster;
            if ((_e1094 & 1i) == 0i) {
                let _e1097 = ranges;
                local_59 = _e1097.xy;
            } else {
                let _e1099 = ranges;
                local_59 = _e1099.zw;
            }
            let _e1101 = local_59;
            entry = _e1101;
            let _e1103 = entry[0u];
            first_4 = i32(_e1103);
            let _e1106 = entry[1u];
            count_6 = i32(_e1106);
        }
    }
    k_5 = 0i;
    loop {
        let _e1108 = k_5;
        let _e1109 = count_6;
        if (_e1108 < _e1109) {
            let _e1111 = first_4;
            let _e1112 = k_5;
            item = (_e1111 + _e1112);
            let _e1117 = unnamed_1.localLights[2i][2u];
            let _e1119 = item;
            param_340 = (i32(_e1117) + (_e1119 / 4i));
            let _e1122 = lightTexel_u0028_i1_u003b((&param_340));
            let _e1123 = item;
            let _e1124 = (_e1123 & 3i);
            i_10 = i32(select(select(select(_e1122[0i], _e1122[1i], (1i == _e1124)), _e1122[2i], (2i == _e1124)), _e1122[3i], (3i == _e1124)));
            let _e1140 = i_10;
            offset_14 = (4i * _e1140);
            let _e1142 = offset_14;
            param_341 = _e1142;
            let _e1143 = lightTexel_u0028_i1_u003b((&param_341));
            source = _e1143;
            let _e1144 = offset_14;
            param_342 = (_e1144 + 1i);
            let _e1146 = lightTexel_u0028_i1_u003b((&param_342));
            intensity_1 = _e1146;
            let _e1147 = intensity_1;
            if !(any((_e1147.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1152 = source;
            let _e1154 = world_1;
            delta_1 = (_e1152.xyz - _e1154);
            let _e1156 = delta_1;
            let _e1157 = delta_1;
            d2_ = dot(_e1156, _e1157);
            let _e1160 = source[3u];
            let _e1162 = source[3u];
            r2_ = (_e1160 * _e1162);
            let _e1164 = d2_;
            let _e1166 = d2_;
            let _e1167 = r2_;
            if ((_e1164 <= 0.00000000000000000001f) || (_e1166 >= _e1167)) {
                continue;
            }
            let _e1170 = delta_1;
            let _e1171 = d2_;
            toward = (_e1170 * inverseSqrt(_e1171));
            let _e1175 = intensity_1[3u];
            spot_1 = (_e1175 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1178 = intensity_1[3u];
            if (abs((_e1178 - 0.5f)) > 1f) {
                let _e1185 = unnamed_1.localLights[1i][3u];
                let _e1187 = i_10;
                let _e1191 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1185) + (3i * (_e1187 - i32(_e1191))));
                let _e1196 = moreAt;
                param_343 = _e1196;
                let _e1197 = lightTexel_u0028_i1_u003b((&param_343));
                lampMore = _e1197;
                let _e1199 = lampMore[0u];
                let _e1203 = unnamed.drawLayers[0u];
                if ((i32(_e1199) & i32(_e1203)) == 0i) {
                    continue;
                }
                let _e1208 = lampMore[2u];
                isArea = (_e1208 > 0f);
                let _e1210 = isArea;
                if _e1210 {
                    spot_1 = false;
                    let _e1211 = moreAt;
                    param_344 = (_e1211 + 1i);
                    let _e1213 = lightTexel_u0028_i1_u003b((&param_344));
                    areaSide_2 = _e1213;
                    let _e1214 = moreAt;
                    param_345 = (_e1214 + 2i);
                    let _e1216 = lightTexel_u0028_i1_u003b((&param_345));
                    areaRise_2 = _e1216;
                }
            }
            let _e1217 = translucent;
            let _e1218 = isSoft;
            let _e1220 = isStrand;
            litThrough = ((_e1217 || _e1218) || _e1220);
            let _e1222 = n_21;
            let _e1223 = toward;
            let _e1226 = litThrough;
            let _e1229 = isArea;
            if (((dot(_e1222, _e1223) <= 0f) && !(_e1226)) && !(_e1229)) {
                continue;
            }
            let _e1232 = d2_;
            let _e1233 = r2_;
            ratio = (_e1232 / _e1233);
            let _e1235 = ratio;
            let _e1236 = ratio;
            cutoff = max(0f, (1f - (_e1235 * _e1236)));
            let _e1240 = cutoff;
            let _e1241 = cutoff;
            let _e1243 = d2_;
            attenuation = ((_e1240 * _e1241) / max(_e1243, 0.0001f));
            let _e1247 = lampMore[1u];
            if (_e1247 != 0f) {
                let _e1249 = d2_;
                let _e1252 = lampMore[1u];
                let _e1254 = attenuation;
                attenuation = (_e1254 * pow(max(_e1249, 0.0001f), _e1252));
            }
            let _e1256 = offset_14;
            param_346 = (_e1256 + 2i);
            let _e1258 = lightTexel_u0028_i1_u003b((&param_346));
            cone = _e1258;
            let _e1259 = offset_14;
            param_347 = (_e1259 + 3i);
            let _e1261 = lightTexel_u0028_i1_u003b((&param_347));
            settings_1 = _e1261;
            shadowSpread_1 = 1f;
            let _e1262 = spot_1;
            if _e1262 {
                let _e1263 = cone;
                let _e1265 = toward;
                angle_1 = dot(_e1263.xyz, -(_e1265));
                let _e1268 = angle_1;
                let _e1270 = cone[3u];
                if (_e1268 <= _e1270) {
                    continue;
                }
                let _e1273 = settings_1[0u];
                let _e1275 = cone[3u];
                if (_e1273 > _e1275) {
                    let _e1278 = cone[3u];
                    let _e1280 = settings_1[0u];
                    let _e1281 = angle_1;
                    let _e1283 = attenuation;
                    attenuation = (_e1283 * smoothstep(_e1278, _e1280, _e1281));
                }
                let _e1286 = cone[3u];
                let _e1288 = cone[3u];
                let _e1294 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1286 * _e1288)))) / max(0.001f, _e1294));
                let _e1297 = shadowSpread_1;
                if (_e1297 > 1f) {
                    let _e1299 = shadowSpread_1;
                    let _e1300 = angle_1;
                    shadowSpread_1 = max(1f, (_e1299 * _e1300));
                }
            }
            seen_1 = 1f;
            let _e1304 = settings_1[1u];
            if (_e1304 > 0.5f) {
                let _e1306 = d2_;
                let _e1309 = settings_1[1u];
                param_348 = _e1309;
                let _e1310 = spot_1;
                param_349 = _e1310;
                let _e1311 = source;
                param_350 = _e1311.xyz;
                let _e1313 = toward;
                param_351 = _e1313;
                param_352 = sqrt(_e1306);
                let _e1314 = shadowSpread_1;
                param_353 = _e1314;
                let _e1315 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
                seen_1 = _e1315;
            }
            phi_9727_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1318 = lampMore[3u];
                phi_9727_ = (_e1318 <= 0.5f);
            }
            let _e1321 = phi_9727_;
            if _e1321 {
                local_60 = 1f;
            } else {
                let _e1323 = lampMore[3u];
                let _e1326 = world_1;
                let _e1327 = smokeBall;
                let _e1331 = smokeBall[3u];
                let _e1332 = toward;
                let _e1335 = source;
                let _e1338 = i_10;
                param_354 = _e1338;
                param_355 = (i32(_e1323) - 1i);
                param_356 = (((_e1326 + _e1327.xyz) + (_e1332 * _e1331)) - _e1335.xyz);
                let _e1339 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_354), (&param_355), (&param_356));
                local_60 = _e1339;
            }
            let _e1340 = local_60;
            let _e1341 = seen_1;
            seen_1 = (_e1341 * _e1340);
            let _e1343 = seen_1;
            let _e1344 = attenuation;
            attenuation = (_e1344 * _e1343);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1346 = isArea;
            if _e1346 {
                let _e1347 = cone;
                let _e1349 = toward;
                if (dot(_e1347.xyz, _e1349) >= 0f) {
                    continue;
                }
                let _e1352 = delta_1;
                param_357 = _e1352;
                let _e1353 = areaSide_2;
                param_358 = _e1353.xyz;
                let _e1355 = areaRise_2;
                param_359 = _e1355.xyz;
                let _e1357 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_357), (&param_358), (&param_359));
                areaArriving = _e1357;
                let _e1358 = areaArriving;
                solidAngle_1 = length(_e1358);
                let _e1360 = solidAngle_1;
                if (_e1360 <= 0.000000001f) {
                    continue;
                }
                let _e1362 = areaArriving;
                let _e1363 = solidAngle_1;
                toward = (_e1362 / vec3(_e1363));
                let _e1366 = d2_;
                let _e1368 = solidAngle_1;
                let _e1371 = lampMore[2u];
                let _e1373 = attenuation;
                attenuation = (_e1373 * ((max(_e1366, 0.0001f) * _e1368) / _e1371));
                let _e1375 = n_21;
                let _e1376 = toward;
                areaUpright = dot(_e1375, _e1376);
                let _e1378 = litThrough;
                if !(_e1378) {
                    let _e1380 = solidAngle_1;
                    let _e1382 = areaUpright;
                    param_360 = _e1382;
                    param_361 = (_e1380 / 3.1415927f);
                    let _e1383 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_360), (&param_361));
                    areaRisen = _e1383;
                    let _e1384 = shadedBase;
                    param_362 = _e1384;
                    let _e1385 = metallic_5;
                    param_363 = _e1385;
                    let _e1386 = roughness_10;
                    param_364 = _e1386;
                    let _e1388 = settings_1[3u];
                    param_365 = _e1388;
                    let _e1389 = n_21;
                    param_366 = _e1389;
                    let _e1390 = v_12;
                    param_367 = _e1390;
                    let _e1391 = delta_1;
                    param_368 = _e1391;
                    let _e1392 = areaSide_2;
                    param_369 = _e1392.xyz;
                    let _e1394 = areaRise_2;
                    param_370 = _e1394.xyz;
                    let _e1396 = cone;
                    param_371 = _e1396.xyz;
                    let _e1398 = solidAngle_1;
                    param_372 = _e1398;
                    let _e1399 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372));
                    lampHighlight = _e1399;
                    let _e1400 = toward;
                    let _e1401 = n_21;
                    let _e1402 = areaUpright;
                    areaLeaning = (_e1400 - (_e1401 * _e1402));
                    let _e1405 = areaLeaning;
                    areaTilt = length(_e1405);
                    let _e1407 = areaTilt;
                    if (_e1407 > 0.00001f) {
                        let _e1409 = n_21;
                        let _e1410 = areaRisen;
                        let _e1412 = areaLeaning;
                        let _e1413 = areaRisen;
                        let _e1414 = areaRisen;
                        let _e1419 = areaTilt;
                        toward = ((_e1409 * _e1410) + (_e1412 * (sqrt(max(0f, (1f - (_e1413 * _e1414)))) / _e1419)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1424 = isStrand;
            if _e1424 {
                let _e1425 = shadedBase;
                param_373 = _e1425;
                let _e1426 = roughness_10;
                param_374 = _e1426;
                let _e1428 = settings_1[3u];
                param_375 = _e1428;
                let _e1429 = strand;
                param_376 = _e1429;
                let _e1430 = v_12;
                param_377 = _e1430;
                let _e1431 = toward;
                param_378 = _e1431;
                let _e1432 = seen_1;
                param_379 = _e1432;
                let _e1433 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_373), (&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379));
                reflected = _e1433;
            } else {
                let _e1434 = isSoft;
                if _e1434 {
                    let _e1435 = shadedBase;
                    param_380 = _e1435;
                    let _e1436 = roughness_10;
                    param_381 = _e1436;
                    let _e1438 = settings_1[3u];
                    param_382 = _e1438;
                    let _e1439 = scatter_2;
                    param_383 = _e1439;
                    let _e1440 = n_21;
                    param_384 = _e1440;
                    let _e1441 = smoothNormal_1;
                    param_385 = _e1441;
                    let _e1442 = v_12;
                    param_386 = _e1442;
                    let _e1443 = toward;
                    param_387 = _e1443;
                    let _e1444 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387));
                    let _e1445 = seen_1;
                    param_388 = _e1445;
                    let _e1446 = scatter_2;
                    param_389 = _e1446;
                    let _e1447 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_388), (&param_389));
                    let _e1448 = seen_1;
                    reflected = (_e1444 * (_e1447 / vec3(max(_e1448, 0.00001f))));
                } else {
                    let _e1453 = shadedBase;
                    param_390 = _e1453;
                    let _e1454 = metallic_5;
                    param_391 = _e1454;
                    let _e1455 = roughness_10;
                    param_392 = _e1455;
                    let _e1457 = settings_1[3u];
                    param_393 = _e1457;
                    let _e1458 = n_21;
                    param_394 = _e1458;
                    let _e1459 = v_12;
                    param_395 = _e1459;
                    let _e1460 = toward;
                    param_396 = _e1460;
                    let _e1461 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396));
                    reflected = _e1461;
                }
            }
            let _e1462 = lampHighlight;
            let _e1463 = reflected;
            reflected = (_e1463 + _e1462);
            let _e1465 = translucent;
            if _e1465 {
                let _e1466 = farBase;
                let _e1467 = n_21;
                let _e1468 = toward;
                let _e1474 = reflected;
                reflected = (_e1474 + (_e1466 * (0.96f * max(-(dot(_e1467, _e1468)), 0f))));
            }
            let _e1476 = reflected;
            let _e1477 = intensity_1;
            let _e1480 = attenuation;
            let _e1483 = direct_1;
            direct_1 = (_e1483 + ((_e1476 * _e1477.xyz) * (_e1480 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1485 = k_5;
            k_5 = (_e1485 + 1i);
        }
    }
    let _e1487 = isStrand;
    if _e1487 {
        let _e1488 = roughness_10;
        local_61 = max(_e1488, 0.8f);
    } else {
        let _e1490 = roughness_10;
        local_61 = _e1490;
    }
    let _e1491 = shadedBase;
    param_397 = _e1491;
    let _e1492 = metallic_5;
    param_398 = _e1492;
    let _e1493 = local_61;
    param_399 = _e1493;
    let _e1494 = ao_3;
    param_400 = _e1494;
    let _e1495 = n_21;
    param_401 = _e1495;
    let _e1496 = v_12;
    param_402 = _e1496;
    let _e1497 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_397), (&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403));
    let _e1498 = param_403;
    reflection_2 = _e1498;
    ambient_1 = _e1497;
    let _e1499 = translucent;
    if _e1499 {
        let _e1500 = n_21;
        let _e1502 = farBase;
        param_404 = _e1502;
        param_405 = 0f;
        param_406 = 1f;
        let _e1503 = ao_3;
        param_407 = _e1503;
        param_408 = -(_e1500);
        let _e1504 = v_12;
        param_409 = _e1504;
        let _e1505 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_404), (&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410));
        let _e1506 = param_410;
        mirrored_1 = _e1506;
        behind_1 = _e1505;
        let _e1507 = behind_1;
        let _e1508 = mirrored_1;
        let _e1510 = ambient_1;
        ambient_1 = (_e1510 + (_e1507 - _e1508));
    }
    let _e1512 = shadedBase;
    param_411 = _e1512;
    let _e1513 = metallic_5;
    param_412 = _e1513;
    let _e1514 = ao_3;
    param_413 = _e1514;
    let _e1515 = n_21;
    param_414 = _e1515;
    let _e1516 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_411), (&param_412), (&param_413), (&param_414));
    flash_1 = _e1516;
    let _e1517 = debugView_u0028_();
    view_1 = _e1517;
    let _e1518 = view_1;
    if (_e1518 != 0i) {
        let _e1520 = direct_1;
        let _e1521 = flash_1;
        let _e1525 = unnamed.sun[3u];
        let _e1527 = ambient_1;
        let _e1528 = reflection_2;
        let _e1532 = unnamed.sun[3u];
        let _e1534 = reflection_2;
        let _e1537 = unnamed.sun[3u];
        let _e1539 = view_1;
        param_415 = _e1539;
        let _e1540 = base_8;
        param_416 = _e1540.xyz;
        let _e1542 = n_21;
        param_417 = _e1542;
        let _e1543 = roughness_10;
        param_418 = _e1543;
        param_419 = ((_e1520 + _e1521) * _e1525);
        param_420 = ((_e1527 - _e1528) * _e1532);
        param_421 = (_e1534 * _e1537);
        let _e1544 = shadow_3;
        param_422 = _e1544;
        let _e1545 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        return _e1545;
    }
    let _e1546 = flash_1;
    let _e1547 = ambient_1;
    ambient_1 = (_e1547 + _e1546);
    let _e1549 = direct_1;
    let _e1550 = ambient_1;
    let _e1552 = emission;
    param_423 = ((_e1549 + _e1550) + _e1552);
    let _e1554 = applyHaze_u0028_vf3_u003b((&param_423));
    let _e1557 = unnamed.sun[3u];
    radiance = (_e1554 * _e1557);
    let _e1560 = surfaceMode[1u];
    if (_e1560 > 0.5f) {
        let _e1562 = radiance;
        let _e1565 = clamp(_e1562, vec3(0f), vec3(65504f));
        let _e1567 = base_8[3u];
        return vec4<f32>(_e1565.x, _e1565.y, _e1565.z, _e1567);
    }
    let _e1572 = radiance;
    param_424 = _e1572;
    let _e1573 = linearToSrgb_u0028_vf3_u003b((&param_424));
    let _e1575 = base_8[3u];
    return vec4<f32>(_e1573.x, _e1573.y, _e1573.z, _e1575);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_10: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_62: vec4<f32>;
    var param_425: vec3<f32>;
    var param_426: f32;
    var param_427: vec3<f32>;
    var param_428: vec2<f32>;
    var local_63: vec4<f32>;
    var param_429: i32;
    var param_430: vec3<f32>;
    var param_431: vec3<f32>;
    var param_432: f32;
    var param_433: vec3<f32>;
    var param_434: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: f32;
    var base_9: vec4<f32>;
    var n_22: vec3<f32>;
    var h_8: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_437: vec3<f32>;
    var param_438: vec3<f32>;
    var param_439: vec3<f32>;
    var param_440: vec2<f32>;
    var param_441: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_442: vec3<f32>;
    var param_443: vec3<f32>;
    var param_444: vec3<f32>;
    var param_445: i32;
    var param_446: vec3<f32>;
    var param_447: vec3<f32>;
    var param_448: f32;
    var param_449: vec3<f32>;
    var param_450: vec3<f32>;
    var param_451: vec3<f32>;
    var param_452: f32;
    var time_1: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_453: vec2<f32>;
    var mottling: f32;
    var param_454: vec2<f32>;
    var local_64: f32;
    var flashDist: f32;
    var heat: f32;
    var p_16: vec2<f32>;
    var wave_1: f32;
    var param_455: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_5: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_456: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_457: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_458: f32;
    var param_459: f32;
    var param_460: vec3<f32>;
    var param_461: vec2<f32>;
    var phi_10213_: bool;
    var phi_10610_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e504 = gl_FragCoord_1;
    let _e507 = unnamed.pixelToNdc;
    let _e511 = unnamed.pixelToNdc;
    let _e513 = ((_e504.xy * _e507.xy) + _e511.zw);
    let _e516 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e513.x, _e513.y, 1f, _e516);
    let _e521 = unnamed.drawMaterial;
    surfaceMode = _e521;
    let _e523 = unnamed.drawFactors;
    metalRoughOcclusion = _e523;
    let _e525 = unnamed.drawRegion;
    mapRegion = _e525;
    let _e527 = surfaceMode[0u];
    kind = _e527;
    let _e528 = kind;
    if (_e528 == 8f) {
        let _e530 = physicalColor_u0028_();
        pixel = _e530;
        let _e531 = debugView_u0028_();
        if (_e531 == 0i) {
            let _e533 = softEdge_u0028_();
            let _e535 = pixel[3u];
            pixel[3u] = (_e535 * _e533);
        }
        return;
    }
    let _e538 = world_1;
    let _e540 = unnamed.camera;
    path_1 = (_e538 - _e540.xyz);
    let _e543 = path_1;
    dist_1 = max(0.001f, length(_e543));
    let _e546 = path_1;
    let _e547 = dist_1;
    ray_2 = (_e546 / vec3(_e547));
    let _e550 = ray_2;
    let _e552 = unnamed.sun;
    light_10 = max(0f, dot(_e550, _e552.xyz));
    let _e556 = screenPosition;
    let _e559 = screenPosition[2u];
    ndc_8 = (_e556.xy / vec2(_e559));
    let _e562 = debugView_u0028_();
    view_2 = _e562;
    let _e563 = kind;
    if (_e563 == 7f) {
        let _e565 = view_2;
        if (_e565 == 0i) {
            let _e567 = ray_2;
            param_425 = _e567;
            let _e568 = light_10;
            param_426 = _e568;
            let _e569 = sky_u0028_vf3_u003b_f1_u003b((&param_425), (&param_426));
            param_427 = _e569;
            let _e570 = ndc_8;
            param_428 = _e570;
            let _e571 = grade_u0028_vf3_u003b_vf2_u003b((&param_427), (&param_428));
            local_62 = vec4<f32>(_e571.x, _e571.y, _e571.z, 1f);
        } else {
            let _e576 = view_2;
            let _e577 = (_e576 == 5i);
            phi_10213_ = _e577;
            if !(_e577) {
                let _e579 = view_2;
                let _e581 = view_2;
                phi_10213_ = ((_e579 > 9i) && (_e581 != 12i));
            }
            let _e585 = phi_10213_;
            if _e585 {
                let _e586 = view_2;
                param_429 = _e586;
                param_430 = vec3<f32>(0f, 0f, 0f);
                param_431 = vec3<f32>(0f, 0f, 0f);
                param_432 = 1f;
                param_433 = vec3<f32>(0f, 0f, 0f);
                param_434 = vec3<f32>(0f, 0f, 0f);
                param_435 = vec3<f32>(0f, 0f, 0f);
                param_436 = 1f;
                let _e587 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_429), (&param_430), (&param_431), (&param_432), (&param_433), (&param_434), (&param_435), (&param_436));
                local_63 = _e587;
            } else {
                local_63 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e588 = local_63;
            local_62 = _e588;
        }
        let _e589 = local_62;
        pixel = _e589;
        return;
    }
    let _e590 = albedo_1;
    let _e591 = coord_1;
    let _e592 = textureSample(atlasTexture, atlasSampler, _e591);
    base_9 = (_e590 * _e592);
    let _e594 = surfaceNormal_1;
    n_22 = normalize(_e594);
    let _e597 = unnamed.sun;
    let _e599 = ray_2;
    h_8 = normalize((_e597.xyz - _e599));
    let _e602 = base_9;
    rgb = _e602.xyz;
    let _e604 = world_1;
    let _e605 = dpdx(_e604);
    let _e606 = world_1;
    let _e607 = dpdy(_e606);
    let _e609 = gl_FragCoord_1[2u];
    let _e610 = dpdx(_e609);
    let _e612 = gl_FragCoord_1[2u];
    let _e613 = dpdy(_e612);
    let _e615 = n_22;
    param_437 = _e615;
    param_438 = _e605;
    param_439 = _e607;
    param_440 = vec2<f32>(_e610, _e613);
    param_441 = 0f;
    let _e616 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_437), (&param_438), (&param_439), (&param_440), (&param_441));
    shadow_4 = _e616;
    let _e617 = n_22;
    let _e619 = unnamed.sun;
    daylight = max(0f, dot(_e617, _e619.xyz));
    let _e623 = view_2;
    if (_e623 != 0i) {
        let _e626 = n_22[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e626))));
        let _e631 = rgb;
        param_442 = _e631;
        let _e632 = srgbToLinear_u0028_vf3_u003b((&param_442));
        let _e633 = rgb;
        let _e635 = daylight;
        let _e637 = shadow_4;
        param_443 = clamp((((_e633 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e635) * _e637), vec3(0f), vec3(1f));
        let _e642 = srgbToLinear_u0028_vf3_u003b((&param_443));
        let _e643 = rgb;
        let _e644 = skyTerm;
        param_444 = clamp((_e643 * _e644), vec3(0f), vec3(1f));
        let _e649 = srgbToLinear_u0028_vf3_u003b((&param_444));
        let _e650 = view_2;
        param_445 = _e650;
        param_446 = _e632;
        let _e651 = n_22;
        param_447 = _e651;
        param_448 = 1f;
        param_449 = _e642;
        param_450 = _e649;
        param_451 = vec3<f32>(0f, 0f, 0f);
        let _e652 = shadow_4;
        param_452 = _e652;
        let _e653 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_445), (&param_446), (&param_447), (&param_448), (&param_449), (&param_450), (&param_451), (&param_452));
        pixel = _e653;
        return;
    }
    let _e656 = unnamed.camera[3u];
    time_1 = _e656;
    let _e657 = world_1;
    let _e660 = world_1[1u];
    plane_13 = (_e657.xz + (vec2<f32>(0.371f, 1.033f) * _e660));
    let _e663 = plane_13;
    param_453 = floor((_e663 * 24f));
    let _e666 = hash21_u0028_vf2_u003b((&param_453));
    detail = (_e666 - 0.5f);
    let _e668 = plane_13;
    param_454 = (_e668 * 2.4f);
    let _e670 = noise2_u0028_vf2_u003b((&param_454));
    mottling = (_e670 - 0.5f);
    let _e672 = detail;
    let _e675 = mottling;
    local_64 = ((1f + (0.094f * _e672)) + (0.115f * _e675));
    let _e678 = world_1;
    let _e680 = unnamed.drawFlash;
    flashDist = length((_e678 - _e680.xyz));
    let _e686 = unnamed.drawFlash[3u];
    let _e687 = flashDist;
    let _e688 = flashDist;
    heat = (_e686 / (1f + ((_e687 * _e688) * 0.11f)));
    let _e693 = kind;
    if (_e693 == 2f) {
        let _e695 = world_1;
        p_16 = _e695.xz;
        let _e697 = p_16;
        let _e699 = time_1;
        let _e701 = time_1;
        param_455 = ((_e697 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e699 * 0.55f), (_e701 * 0.87f)));
        let _e705 = noise2_u0028_vf2_u003b((&param_455));
        wave_1 = _e705;
        let _e707 = p_16[1u];
        let _e710 = p_16[0u];
        let _e713 = time_1;
        swell = sin((((_e707 * 5f) + (_e710 * 2.1f)) + (_e713 * 2.4f)));
        let _e717 = swell;
        let _e719 = wave_1;
        let _e723 = wave_1;
        let _e726 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e717) + (0.14f * (_e719 - 0.5f))), 1f, ((0.21f * (_e723 - 0.5f)) + (0.038f * _e726))));
        let _e731 = ray_2;
        let _e732 = wn;
        r_5 = reflect(_e731, _e732);
        let _e734 = wn;
        let _e735 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e734, -(_e735)), 0f, 1f)), 3f)));
        let _e743 = r_5;
        let _e745 = unnamed.sun;
        glint = pow(max(dot(_e743, _e745.xyz), 0f), 138f);
        let _e750 = rgb;
        let _e751 = wave_1;
        let _e756 = unnamed.fog;
        let _e759 = r_5[1u];
        let _e764 = fresnel_1;
        c_11 = mix((_e750 * (0.63f + (_e751 * 0.17f))), mix(_e756.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e759 * 1.9f), 0f, 1f))), vec3(_e764));
        let _e767 = c_11;
        let _e768 = shadow_4;
        let _e772 = glint;
        let _e774 = light_10;
        let _e779 = shadow_4;
        c_11 = ((_e767 * (0.55f + (0.45f * _e768))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e772 * 2.1f) + (0.22f * pow(_e774, 9f)))) * _e779));
    } else {
        let _e782 = kind;
        if (_e782 == 3f) {
            let _e784 = rgb;
            c_11 = ((_e784 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e787 = kind;
            if (_e787 == 5f) {
                let _e789 = rgb;
                let _e790 = shadow_4;
                let _e794 = heat;
                c_11 = ((_e789 * (0.76f + (0.24f * _e790))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e794) * 0.93f));
            } else {
                let _e798 = kind;
                if (_e798 == 6f) {
                    let _e800 = plane_13;
                    param_456 = (_e800 * vec2<f32>(3f, 29f));
                    let _e802 = noise2_u0028_vf2_u003b((&param_456));
                    let _e805 = local_64;
                    local_64 = (_e805 + (0.13f * (_e802 - 0.5f)));
                }
                let _e808 = n_22[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e808))));
                let _e814 = world_1[1u];
                let _e818 = ambient_2;
                ambient_2 = (_e818 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e814))));
                let _e820 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e820);
                let _e822 = kind;
                if (_e822 == 1f) {
                    let _e824 = light_10;
                    let _e827 = direct_2;
                    direct_2 = (_e827 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e824, 3.5f)));
                    let _e829 = ambient_2;
                    ambient_2 = (_e829 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e831 = ray_2;
                let _e833 = n_22;
                let _e837 = dist_1;
                let _e841 = ambient_2;
                ambient_2 = (_e841 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e831), _e833), 0f)) * (1f - smoothstep(1f, 8f, _e837))));
                let _e843 = rgb;
                let _e844 = ambient_2;
                let _e845 = shadow_4;
                let _e846 = direct_2;
                let _e850 = local_64;
                c_11 = ((_e843 * (_e844 + (_e846 * _e845))) * _e850);
                let _e852 = kind;
                let _e853 = (_e852 == 4f);
                phi_10610_ = _e853;
                if _e853 {
                    let _e855 = n_22[1u];
                    phi_10610_ = (_e855 > 0.8f);
                }
                let _e858 = phi_10610_;
                if _e858 {
                    let _e859 = world_1;
                    param_457 = (_e859.xz * 0.54f);
                    let _e862 = noise2_u0028_vf2_u003b((&param_457));
                    let _e863 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e862 + (_e863 * 0.16f)));
                    let _e867 = n_22;
                    let _e868 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e867, _e868)))), 3f);
                    let _e874 = wet_1;
                    let _e877 = c_11;
                    c_11 = (_e877 * (1f - (0.23f * _e874)));
                    let _e879 = wet_1;
                    let _e881 = sheen;
                    let _e883 = detail;
                    let _e887 = c_11;
                    c_11 = (_e887 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e879) * _e881) * (0.75f + (_e883 * 0.32f))));
                    let _e889 = shadow_4;
                    let _e891 = n_22;
                    let _e892 = h_8;
                    let _e894 = mottling;
                    let _e900 = wet_1;
                    let _e904 = c_11;
                    c_11 = (_e904 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e889) * pow(max((dot(_e891, _e892) + (0.022f * _e894)), 0f), 74f)) * (0.1f + (0.64f * _e900))));
                }
                let _e906 = heat;
                let _e907 = rgb;
                let _e911 = c_11;
                c_11 = (_e911 + (((_e907 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e906) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e913 = shadow_4;
                let _e915 = ray_2;
                let _e916 = n_22;
                let _e923 = light_10;
                let _e925 = c_11;
                c_11 = (_e925 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e913) * pow(max((1f - abs(dot(_e915, _e916))), 0f), 3f)) * _e923));
            }
        }
    }
    let _e929 = unnamed.fog[3u];
    let _e931 = dist_1;
    let _e936 = world_1[1u];
    air_1 = (1f - exp(((-(_e929) * max(0f, (_e931 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e936 * 0.05f)), 0f, 1f))))));
    let _e945 = light_10;
    param_458 = _e945;
    let _e946 = hazeColor_u0028_f1_u003b((&param_458));
    airColor_1 = _e946;
    let _e947 = c_11;
    let _e948 = airColor_1;
    let _e949 = air_1;
    c_11 = mix(_e947, _e948, vec3(_e949));
    let _e952 = light_10;
    param_459 = _e952;
    let _e953 = hazeGlow_u0028_f1_u003b((&param_459));
    let _e954 = air_1;
    let _e957 = c_11;
    c_11 = (_e957 + (_e953 * (_e954 + 0.055f)));
    let _e959 = c_11;
    param_460 = _e959;
    let _e960 = ndc_8;
    param_461 = _e960;
    let _e961 = grade_u0028_vf3_u003b_vf2_u003b((&param_460), (&param_461));
    let _e963 = base_9[3u];
    let _e964 = softEdge_u0028_();
    pixel = vec4<f32>(_e961.x, _e961.y, _e961.z, (_e963 * _e964));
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
