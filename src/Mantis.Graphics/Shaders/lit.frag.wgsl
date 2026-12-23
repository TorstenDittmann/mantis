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
    let _e407 = unnamed_1.hazeColors[1i];
    let _e409 = (*light);
    let _e412 = (*light);
    return (_e407.xyz * ((0.42f * pow(_e409, 38f)) + (0.29f * pow(_e412, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e408 = unnamed.sun;
    let _e411 = unnamed.sun;
    if (dot(_e408.xyz, _e411.xyz) > 0.00000000000000000001f) {
        let _e415 = (*light_1);
        local = (0.74f * (1f - pow(_e415, 4f)));
    } else {
        local = 0f;
    }
    let _e419 = local;
    away = _e419;
    let _e421 = unnamed.fog;
    let _e425 = unnamed_1.hazeColors[0i];
    let _e427 = away;
    return mix(_e421.xyz, _e425.xyz, vec3(_e427));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e406 = (*p);
    a = fract((_e406.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e410 = a;
    let _e411 = a;
    let _e416 = a;
    a = (_e416 + vec3(dot(_e410, (_e411.yzx + vec3(33.33f)))));
    let _e420 = a[0u];
    let _e422 = a[1u];
    let _e425 = a[2u];
    return fract(((_e420 + _e422) * _e425));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e411 = (*p_1);
    q = floor(_e411);
    let _e413 = (*p_1);
    f = fract(_e413);
    let _e415 = f;
    let _e416 = f;
    let _e418 = f;
    f = ((_e415 * _e416) * (vec2(3f) - (_e418 * 2f)));
    let _e423 = q;
    param = _e423;
    let _e424 = hash21_u0028_vf2_u003b((&param));
    let _e425 = q;
    param_1 = (_e425 + vec2<f32>(1f, 0f));
    let _e427 = hash21_u0028_vf2_u003b((&param_1));
    let _e429 = f[0u];
    let _e431 = q;
    param_2 = (_e431 + vec2<f32>(0f, 1f));
    let _e433 = hash21_u0028_vf2_u003b((&param_2));
    let _e434 = q;
    param_3 = (_e434 + vec2<f32>(1f, 1f));
    let _e436 = hash21_u0028_vf2_u003b((&param_3));
    let _e438 = f[0u];
    let _e441 = f[1u];
    return mix(mix(_e424, _e427, _e429), mix(_e433, _e436, _e438), _e441);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e405 = (*c);
    let _e411 = (*c);
    let _e414 = (*c);
    return select(pow(((_e405 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e411 / vec3(12.92f)), (_e414 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1660_: bool;
    var phi_1706_: bool;
    var phi_1838_: bool;
    var phi_1845_: bool;

    let _e437 = unnamed_1.cascadeSettings[2u];
    reach = _e437;
    let _e438 = reach;
    let _e440 = (NO_CONTACT_SHADOWS || (_e438 <= 0f));
    phi_1660_ = _e440;
    if !(_e440) {
        let _e442 = (*n);
        let _e443 = (*l);
        phi_1660_ = (dot(_e442, _e443) <= 0f);
    }
    let _e447 = phi_1660_;
    if _e447 {
        return 1f;
    }
    let _e448 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e448));
    let _e452 = unnamed_1.cameraViewProjection;
    let _e453 = (*p_2);
    origin = (_e452 * vec4<f32>(_e453.x, _e453.y, _e453.z, 1f));
    let _e460 = unnamed_1.cameraViewProjection;
    let _e461 = (*l);
    let _e462 = reach;
    let _e463 = (_e461 * _e462);
    delta = (_e460 * vec4<f32>(_e463.x, _e463.y, _e463.z, 0f));
    let _e469 = origin;
    let _e470 = delta;
    end = (_e469 + _e470);
    let _e473 = origin[3u];
    let _e474 = (_e473 <= 0f);
    phi_1706_ = _e474;
    if !(_e474) {
        let _e477 = end[3u];
        phi_1706_ = (_e477 <= 0f);
    }
    let _e480 = phi_1706_;
    if _e480 {
        return 1f;
    }
    let _e481 = origin;
    let _e484 = origin[3u];
    screen = (_e481.xy / vec2(_e484));
    let _e487 = end;
    let _e490 = end[3u];
    let _e493 = screen;
    let _e495 = size;
    pixels = length((((_e487.xy / vec2(_e490)) - _e493) * (_e495 * 0.5f)));
    let _e499 = pixels;
    if (_e499 <= 1f) {
        return 1f;
    }
    let _e501 = pixels;
    weight = smoothstep(1f, 4f, _e501);
    let _e503 = (*dpdx_);
    let _e504 = (*dpdy_);
    plane = cross(_e503, _e504);
    let _e506 = plane;
    let _e507 = plane;
    area = dot(_e506, _e507);
    let _e509 = area;
    if (_e509 > 0.00000000000000000001f) {
        let _e511 = plane;
        let _e512 = area;
        local_1 = (_e511 * inverseSqrt(_e512));
    } else {
        let _e515 = (*n);
        local_1 = _e515;
    }
    let _e516 = local_1;
    plane = _e516;
    let _e517 = plane;
    let _e518 = (*l);
    if (dot(_e517, _e518) < 0f) {
        let _e521 = plane;
        plane = -(_e521);
    }
    let _e523 = reach;
    let _e525 = (*dpdx_);
    let _e527 = (*dpdy_);
    clearance = max((0.01f * _e523), (0.1f * min(length(_e525), length(_e527))));
    let _e532 = origin;
    let _e534 = unnamed_1.cameraViewProjection;
    let _e535 = plane;
    let _e536 = reach;
    let _e538 = (_e535 * (0.02f * _e536));
    start = (_e532 + (_e534 * vec4<f32>(_e538.x, _e538.y, _e538.z, 0f)));
    k = 1i;
    loop {
        let _e545 = k;
        if (_e545 <= 8i) {
            let _e547 = k;
            t = (f32(_e547) / 8f);
            let _e550 = start;
            let _e551 = delta;
            let _e552 = t;
            clip = (_e550 + (_e551 * _e552));
            let _e556 = clip[3u];
            if (_e556 <= 0f) {
                break;
            }
            let _e558 = clip;
            let _e561 = clip[3u];
            ndc = (_e558.xyz / vec3(_e561));
            let _e564 = ndc;
            let _e568 = any((abs(_e564.xy) > vec2<f32>(1f, 1f)));
            phi_1838_ = _e568;
            if !(_e568) {
                let _e571 = ndc[2u];
                phi_1838_ = (_e571 < 0f);
            }
            let _e574 = phi_1838_;
            phi_1845_ = _e574;
            if !(_e574) {
                let _e577 = ndc[2u];
                phi_1845_ = (_e577 > 1f);
            }
            let _e580 = phi_1845_;
            if _e580 {
                break;
            }
            let _e581 = ndc;
            let _e586 = size;
            let _e588 = size;
            let _e595 = size;
            uv = ((floor(clamp((((_e581.xy * 0.5f) + vec2(0.5f)) * _e586), vec2<f32>(0f, 0f), (_e588 - vec2(1f)))) + vec2(0.5f)) / _e595);
            let _e597 = uv;
            center = ((_e597 * 2f) - vec2(1f));
            let _e602 = uv[1u];
            uv[1u] = (1f - _e602);
            let _e605 = uv;
            let _e606 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e605, 0f);
            d = _e606.x;
            let _e608 = d;
            let _e610 = ndc[2u];
            if (_e608 >= _e610) {
                continue;
            }
            let _e612 = uv;
            let _e613 = size;
            let _e615 = gl_FragCoord_1;
            offset = ((_e612 * _e613) - _e615.xy);
            let _e619 = gl_FragCoord_1[2u];
            let _e620 = (*depthSlope);
            let _e621 = offset;
            expected = (_e619 + dot(_e620, _e621));
            let _e624 = d;
            let _e625 = expected;
            let _e629 = offset[0u];
            let _e633 = offset[1u];
            if (abs((_e624 - _e625)) <= (0.0000004f * ((1f + abs(_e629)) + abs(_e633)))) {
                continue;
            }
            let _e639 = unnamed_1.cameraInverse;
            let _e640 = center;
            let _e641 = d;
            hit = (_e639 * vec4<f32>(_e640.x, _e640.y, _e641, 1f));
            let _e647 = hit[3u];
            let _e648 = hit;
            let _e651 = (_e648.xyz / vec3(_e647));
            hit[0u] = _e651.x;
            hit[1u] = _e651.y;
            hit[2u] = _e651.z;
            let _e658 = hit;
            let _e660 = (*p_2);
            let _e662 = plane;
            let _e664 = clearance;
            if (dot((_e658.xyz - _e660), _e662) <= _e664) {
                continue;
            }
            let _e666 = (*p_2);
            let _e667 = plane;
            let _e669 = (*l);
            let _e670 = t;
            let _e673 = reach;
            q_1 = (_e666 + (((_e667 * 0.02f) + (_e669 * _e670)) * _e673));
            let _e677 = unnamed.camera;
            let _e679 = q_1;
            let _e682 = unnamed.camera;
            let _e684 = hit;
            gap = (distance(_e677.xyz, _e679) - distance(_e682.xyz, _e684.xyz));
            let _e688 = gap;
            let _e689 = reach;
            let _e692 = gap;
            let _e693 = reach;
            if ((_e688 > (0.01f * _e689)) && (_e692 < _e693)) {
                let _e696 = k;
                let _e700 = weight;
                return mix(1f, (f32((_e696 - 1i)) / 8f), _e700);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e702 = k;
            k = (_e702 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e406 = (*gap_1);
    if (_e406 <= 0f) {
        local_2 = 1f;
    } else {
        let _e408 = (*gap_1);
        let _e410 = lightDepth;
        local_2 = exp((-(_e408) / max(_e410, 0.000001f)));
    }
    let _e414 = local_2;
    return _e414;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e404 = lightDepth;
    return (_e404 > 0f);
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

    let _e501 = (*i);
    let _e504 = unnamed_1.cascadeTexels[_e501];
    texel = _e504;
    let _e507 = unnamed_1.cascadeView[3u];
    count = _e507;
    let _e508 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e508).y);
    let _e514 = unnamed_1.cascadeSettings[1u];
    let _e515 = texel;
    let _e516 = size_1;
    let _e519 = size_1;
    radius = max((_e514 / (_e515 * _e516)), (1.5f / _e519));
    let _e522 = (*i);
    let _e525 = unnamed_1.cascadeMatrices[_e522];
    m = _e525;
    let _e526 = m;
    let _e527 = (*p_3);
    let _e528 = (*n_1);
    let _e529 = texel;
    let _e532 = (_e527 + (_e528 * (1.4f * _e529)));
    c_1 = (_e526 * vec4<f32>(_e532.x, _e532.y, _e532.z, 1f));
    let _e538 = m;
    let _e539 = (*dpdx_1);
    ex = (_e538 * vec4<f32>(_e539.x, _e539.y, _e539.z, 0f)).xyz;
    let _e546 = m;
    let _e547 = (*dpdy_1);
    ey = (_e546 * vec4<f32>(_e547.x, _e547.y, _e547.z, 0f)).xyz;
    let _e554 = ex;
    ux = (_e554.xy * 0.5f);
    let _e557 = ey;
    uy = (_e557.xy * 0.5f);
    let _e560 = c_1;
    uv_1 = ((_e560.xy * 0.5f) + vec2(0.5f));
    let _e566 = uv_1[1u];
    uv_1[1u] = (1f - _e566);
    let _e570 = ux[1u];
    ux[1u] = -(_e570);
    let _e574 = uy[1u];
    uy[1u] = -(_e574);
    let _e578 = ux[0u];
    let _e580 = uy[1u];
    let _e583 = ux[1u];
    let _e585 = uy[0u];
    det = ((_e578 * _e580) - (_e583 * _e585));
    let _e588 = det;
    if (abs(_e588) > 0.00000000000001f) {
        let _e592 = ex[2u];
        let _e594 = uy[1u];
        let _e597 = ey[2u];
        let _e599 = ux[1u];
        let _e603 = ey[2u];
        let _e605 = ux[0u];
        let _e608 = ex[2u];
        let _e610 = uy[0u];
        let _e614 = det;
        local_3 = (vec2<f32>(((_e592 * _e594) - (_e597 * _e599)), ((_e603 * _e605) - (_e608 * _e610))) / vec2(_e614));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e617 = local_3;
    slope = _e617;
    let _e618 = radius;
    let _e620 = texel;
    let _e622 = size_1;
    let _e624 = (*i);
    let _e627 = unnamed_1.cascadeDepths[_e624];
    limit = ((((4f * _e618) * _e620) * _e622) / _e627);
    let _e630 = c_1[2u];
    let _e631 = texel;
    let _e633 = (*i);
    let _e636 = unnamed_1.cascadeDepths[_e633];
    let _e639 = slope;
    let _e641 = size_1;
    let _e643 = limit;
    z = ((_e630 - ((0.6f * _e631) / _e636)) - min((length(_e639) / _e641), _e643));
    let _e646 = size_1;
    lo = vec2((0.5f / _e646));
    let _e649 = lo;
    hi = (vec2<f32>(1f, 1f) - _e649);
    v = 0f;
    let _e651 = entersSurface_u0028_();
    lightEnters = _e651;
    let _e652 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e652);
    let _e654 = uv_1;
    let _e655 = offset_1;
    let _e657 = lo;
    let _e658 = hi;
    q_2 = clamp((_e654 + _e655), _e657, _e658);
    let _e660 = z;
    let _e661 = slope;
    let _e662 = offset_1;
    let _e664 = limit;
    let _e666 = limit;
    plane_1 = (_e660 + clamp(dot(_e661, _e662), -(_e664), _e666));
    let _e669 = (*i);
    let _e672 = q_2[0u];
    let _e674 = count;
    let _e677 = q_2[1u];
    let _e679 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e669) + _e672) / _e674), _e677), 0f);
    d_1 = _e679.x;
    let _e681 = lightEnters;
    if _e681 {
        let _e682 = plane_1;
        let _e683 = d_1;
        let _e685 = (*i);
        let _e688 = unnamed_1.cascadeDepths[_e685];
        param_4 = ((_e682 - _e683) * _e688);
        let _e690 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e690;
    } else {
        let _e691 = plane_1;
        let _e692 = d_1;
        local_4 = step(_e691, _e692);
    }
    let _e694 = local_4;
    let _e695 = v;
    v = (_e695 + _e694);
    let _e697 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e697);
    let _e699 = uv_1;
    let _e700 = offset_2;
    let _e702 = lo;
    let _e703 = hi;
    q_3 = clamp((_e699 + _e700), _e702, _e703);
    let _e705 = z;
    let _e706 = slope;
    let _e707 = offset_2;
    let _e709 = limit;
    let _e711 = limit;
    plane_2 = (_e705 + clamp(dot(_e706, _e707), -(_e709), _e711));
    let _e714 = (*i);
    let _e717 = q_3[0u];
    let _e719 = count;
    let _e722 = q_3[1u];
    let _e724 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e714) + _e717) / _e719), _e722), 0f);
    d_2 = _e724.x;
    let _e726 = lightEnters;
    if _e726 {
        let _e727 = plane_2;
        let _e728 = d_2;
        let _e730 = (*i);
        let _e733 = unnamed_1.cascadeDepths[_e730];
        param_5 = ((_e727 - _e728) * _e733);
        let _e735 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e735;
    } else {
        let _e736 = plane_2;
        let _e737 = d_2;
        local_5 = step(_e736, _e737);
    }
    let _e739 = local_5;
    let _e740 = v;
    v = (_e740 + _e739);
    let _e742 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e742);
    let _e744 = uv_1;
    let _e745 = offset_3;
    let _e747 = lo;
    let _e748 = hi;
    q_4 = clamp((_e744 + _e745), _e747, _e748);
    let _e750 = z;
    let _e751 = slope;
    let _e752 = offset_3;
    let _e754 = limit;
    let _e756 = limit;
    plane_3 = (_e750 + clamp(dot(_e751, _e752), -(_e754), _e756));
    let _e759 = (*i);
    let _e762 = q_4[0u];
    let _e764 = count;
    let _e767 = q_4[1u];
    let _e769 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e759) + _e762) / _e764), _e767), 0f);
    d_3 = _e769.x;
    let _e771 = lightEnters;
    if _e771 {
        let _e772 = plane_3;
        let _e773 = d_3;
        let _e775 = (*i);
        let _e778 = unnamed_1.cascadeDepths[_e775];
        param_6 = ((_e772 - _e773) * _e778);
        let _e780 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e780;
    } else {
        let _e781 = plane_3;
        let _e782 = d_3;
        local_6 = step(_e781, _e782);
    }
    let _e784 = local_6;
    let _e785 = v;
    v = (_e785 + _e784);
    let _e787 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e787);
    let _e789 = uv_1;
    let _e790 = offset_4;
    let _e792 = lo;
    let _e793 = hi;
    q_5 = clamp((_e789 + _e790), _e792, _e793);
    let _e795 = z;
    let _e796 = slope;
    let _e797 = offset_4;
    let _e799 = limit;
    let _e801 = limit;
    plane_4 = (_e795 + clamp(dot(_e796, _e797), -(_e799), _e801));
    let _e804 = (*i);
    let _e807 = q_5[0u];
    let _e809 = count;
    let _e812 = q_5[1u];
    let _e814 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e804) + _e807) / _e809), _e812), 0f);
    d_4 = _e814.x;
    let _e816 = lightEnters;
    if _e816 {
        let _e817 = plane_4;
        let _e818 = d_4;
        let _e820 = (*i);
        let _e823 = unnamed_1.cascadeDepths[_e820];
        param_7 = ((_e817 - _e818) * _e823);
        let _e825 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e825;
    } else {
        let _e826 = plane_4;
        let _e827 = d_4;
        local_7 = step(_e826, _e827);
    }
    let _e829 = local_7;
    let _e830 = v;
    v = (_e830 + _e829);
    let _e832 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e832);
    let _e834 = uv_1;
    let _e835 = offset_5;
    let _e837 = lo;
    let _e838 = hi;
    q_6 = clamp((_e834 + _e835), _e837, _e838);
    let _e840 = z;
    let _e841 = slope;
    let _e842 = offset_5;
    let _e844 = limit;
    let _e846 = limit;
    plane_5 = (_e840 + clamp(dot(_e841, _e842), -(_e844), _e846));
    let _e849 = (*i);
    let _e852 = q_6[0u];
    let _e854 = count;
    let _e857 = q_6[1u];
    let _e859 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e849) + _e852) / _e854), _e857), 0f);
    d_5 = _e859.x;
    let _e861 = lightEnters;
    if _e861 {
        let _e862 = plane_5;
        let _e863 = d_5;
        let _e865 = (*i);
        let _e868 = unnamed_1.cascadeDepths[_e865];
        param_8 = ((_e862 - _e863) * _e868);
        let _e870 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e870;
    } else {
        let _e871 = plane_5;
        let _e872 = d_5;
        local_8 = step(_e871, _e872);
    }
    let _e874 = local_8;
    let _e875 = v;
    v = (_e875 + _e874);
    let _e877 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e877);
    let _e879 = uv_1;
    let _e880 = offset_6;
    let _e882 = lo;
    let _e883 = hi;
    q_7 = clamp((_e879 + _e880), _e882, _e883);
    let _e885 = z;
    let _e886 = slope;
    let _e887 = offset_6;
    let _e889 = limit;
    let _e891 = limit;
    plane_6 = (_e885 + clamp(dot(_e886, _e887), -(_e889), _e891));
    let _e894 = (*i);
    let _e897 = q_7[0u];
    let _e899 = count;
    let _e902 = q_7[1u];
    let _e904 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e894) + _e897) / _e899), _e902), 0f);
    d_6 = _e904.x;
    let _e906 = lightEnters;
    if _e906 {
        let _e907 = plane_6;
        let _e908 = d_6;
        let _e910 = (*i);
        let _e913 = unnamed_1.cascadeDepths[_e910];
        param_9 = ((_e907 - _e908) * _e913);
        let _e915 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e915;
    } else {
        let _e916 = plane_6;
        let _e917 = d_6;
        local_9 = step(_e916, _e917);
    }
    let _e919 = local_9;
    let _e920 = v;
    v = (_e920 + _e919);
    let _e922 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e922);
    let _e924 = uv_1;
    let _e925 = offset_7;
    let _e927 = lo;
    let _e928 = hi;
    q_8 = clamp((_e924 + _e925), _e927, _e928);
    let _e930 = z;
    let _e931 = slope;
    let _e932 = offset_7;
    let _e934 = limit;
    let _e936 = limit;
    plane_7 = (_e930 + clamp(dot(_e931, _e932), -(_e934), _e936));
    let _e939 = (*i);
    let _e942 = q_8[0u];
    let _e944 = count;
    let _e947 = q_8[1u];
    let _e949 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e939) + _e942) / _e944), _e947), 0f);
    d_7 = _e949.x;
    let _e951 = lightEnters;
    if _e951 {
        let _e952 = plane_7;
        let _e953 = d_7;
        let _e955 = (*i);
        let _e958 = unnamed_1.cascadeDepths[_e955];
        param_10 = ((_e952 - _e953) * _e958);
        let _e960 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e960;
    } else {
        let _e961 = plane_7;
        let _e962 = d_7;
        local_10 = step(_e961, _e962);
    }
    let _e964 = local_10;
    let _e965 = v;
    v = (_e965 + _e964);
    let _e967 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e967);
    let _e969 = uv_1;
    let _e970 = offset_8;
    let _e972 = lo;
    let _e973 = hi;
    q_9 = clamp((_e969 + _e970), _e972, _e973);
    let _e975 = z;
    let _e976 = slope;
    let _e977 = offset_8;
    let _e979 = limit;
    let _e981 = limit;
    plane_8 = (_e975 + clamp(dot(_e976, _e977), -(_e979), _e981));
    let _e984 = (*i);
    let _e987 = q_9[0u];
    let _e989 = count;
    let _e992 = q_9[1u];
    let _e994 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e984) + _e987) / _e989), _e992), 0f);
    d_8 = _e994.x;
    let _e996 = lightEnters;
    if _e996 {
        let _e997 = plane_8;
        let _e998 = d_8;
        let _e1000 = (*i);
        let _e1003 = unnamed_1.cascadeDepths[_e1000];
        param_11 = ((_e997 - _e998) * _e1003);
        let _e1005 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1005;
    } else {
        let _e1006 = plane_8;
        let _e1007 = d_8;
        local_11 = step(_e1006, _e1007);
    }
    let _e1009 = local_11;
    let _e1010 = v;
    v = (_e1010 + _e1009);
    let _e1012 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1012);
    let _e1014 = uv_1;
    let _e1015 = offset_9;
    let _e1017 = lo;
    let _e1018 = hi;
    q_10 = clamp((_e1014 + _e1015), _e1017, _e1018);
    let _e1020 = z;
    let _e1021 = slope;
    let _e1022 = offset_9;
    let _e1024 = limit;
    let _e1026 = limit;
    plane_9 = (_e1020 + clamp(dot(_e1021, _e1022), -(_e1024), _e1026));
    let _e1029 = (*i);
    let _e1032 = q_10[0u];
    let _e1034 = count;
    let _e1037 = q_10[1u];
    let _e1039 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1029) + _e1032) / _e1034), _e1037), 0f);
    d_9 = _e1039.x;
    let _e1041 = lightEnters;
    if _e1041 {
        let _e1042 = plane_9;
        let _e1043 = d_9;
        let _e1045 = (*i);
        let _e1048 = unnamed_1.cascadeDepths[_e1045];
        param_12 = ((_e1042 - _e1043) * _e1048);
        let _e1050 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1050;
    } else {
        let _e1051 = plane_9;
        let _e1052 = d_9;
        local_12 = step(_e1051, _e1052);
    }
    let _e1054 = local_12;
    let _e1055 = v;
    v = (_e1055 + _e1054);
    let _e1057 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1057);
    let _e1059 = uv_1;
    let _e1060 = offset_10;
    let _e1062 = lo;
    let _e1063 = hi;
    q_11 = clamp((_e1059 + _e1060), _e1062, _e1063);
    let _e1065 = z;
    let _e1066 = slope;
    let _e1067 = offset_10;
    let _e1069 = limit;
    let _e1071 = limit;
    plane_10 = (_e1065 + clamp(dot(_e1066, _e1067), -(_e1069), _e1071));
    let _e1074 = (*i);
    let _e1077 = q_11[0u];
    let _e1079 = count;
    let _e1082 = q_11[1u];
    let _e1084 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1074) + _e1077) / _e1079), _e1082), 0f);
    d_10 = _e1084.x;
    let _e1086 = lightEnters;
    if _e1086 {
        let _e1087 = plane_10;
        let _e1088 = d_10;
        let _e1090 = (*i);
        let _e1093 = unnamed_1.cascadeDepths[_e1090];
        param_13 = ((_e1087 - _e1088) * _e1093);
        let _e1095 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1095;
    } else {
        let _e1096 = plane_10;
        let _e1097 = d_10;
        local_13 = step(_e1096, _e1097);
    }
    let _e1099 = local_13;
    let _e1100 = v;
    v = (_e1100 + _e1099);
    let _e1102 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1102);
    let _e1104 = uv_1;
    let _e1105 = offset_11;
    let _e1107 = lo;
    let _e1108 = hi;
    q_12 = clamp((_e1104 + _e1105), _e1107, _e1108);
    let _e1110 = z;
    let _e1111 = slope;
    let _e1112 = offset_11;
    let _e1114 = limit;
    let _e1116 = limit;
    plane_11 = (_e1110 + clamp(dot(_e1111, _e1112), -(_e1114), _e1116));
    let _e1119 = (*i);
    let _e1122 = q_12[0u];
    let _e1124 = count;
    let _e1127 = q_12[1u];
    let _e1129 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1119) + _e1122) / _e1124), _e1127), 0f);
    d_11 = _e1129.x;
    let _e1131 = lightEnters;
    if _e1131 {
        let _e1132 = plane_11;
        let _e1133 = d_11;
        let _e1135 = (*i);
        let _e1138 = unnamed_1.cascadeDepths[_e1135];
        param_14 = ((_e1132 - _e1133) * _e1138);
        let _e1140 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1140;
    } else {
        let _e1141 = plane_11;
        let _e1142 = d_11;
        local_14 = step(_e1141, _e1142);
    }
    let _e1144 = local_14;
    let _e1145 = v;
    v = (_e1145 + _e1144);
    let _e1147 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1147);
    let _e1149 = uv_1;
    let _e1150 = offset_12;
    let _e1152 = lo;
    let _e1153 = hi;
    q_13 = clamp((_e1149 + _e1150), _e1152, _e1153);
    let _e1155 = z;
    let _e1156 = slope;
    let _e1157 = offset_12;
    let _e1159 = limit;
    let _e1161 = limit;
    plane_12 = (_e1155 + clamp(dot(_e1156, _e1157), -(_e1159), _e1161));
    let _e1164 = (*i);
    let _e1167 = q_13[0u];
    let _e1169 = count;
    let _e1172 = q_13[1u];
    let _e1174 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1164) + _e1167) / _e1169), _e1172), 0f);
    d_12 = _e1174.x;
    let _e1176 = lightEnters;
    if _e1176 {
        let _e1177 = plane_12;
        let _e1178 = d_12;
        let _e1180 = (*i);
        let _e1183 = unnamed_1.cascadeDepths[_e1180];
        param_15 = ((_e1177 - _e1178) * _e1183);
        let _e1185 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1185;
    } else {
        let _e1186 = plane_12;
        let _e1187 = d_12;
        local_15 = step(_e1186, _e1187);
    }
    let _e1189 = local_15;
    let _e1190 = v;
    v = (_e1190 + _e1189);
    let _e1192 = v;
    return (_e1192 / 12f);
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

    let _e428 = (*p_4);
    let _e430 = unnamed.camera;
    let _e434 = unnamed_1.cascadeView;
    depth = dot((_e428 - _e430.xyz), _e434.xyz);
    let _e439 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e439);
    let _e443 = unnamed_1.cascadeSettings[3u];
    previous = _e443;
    i_1 = 0i;
    loop {
        let _e444 = i_1;
        if (_e444 < 4i) {
            let _e446 = i_1;
            let _e447 = count_1;
            if (_e446 >= _e447) {
                break;
            }
            let _e449 = i_1;
            let _e452 = unnamed_1.cascadeSplits[_e449];
            split = _e452;
            let _e453 = depth;
            let _e454 = split;
            if (_e453 <= _e454) {
                let _e456 = i_1;
                param_16 = _e456;
                let _e457 = (*p_4);
                param_17 = _e457;
                let _e458 = (*n_2);
                param_18 = _e458;
                let _e459 = (*dpdx_2);
                param_19 = _e459;
                let _e460 = (*dpdy_2);
                param_20 = _e460;
                let _e461 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e461;
                let _e462 = split;
                let _e463 = previous;
                let _e467 = unnamed_1.cascadeSettings[0u];
                band = ((_e462 - _e463) * _e467);
                let _e469 = band;
                if (_e469 > 0f) {
                    let _e471 = split;
                    let _e472 = band;
                    let _e474 = split;
                    let _e475 = depth;
                    local_16 = smoothstep((_e471 - _e472), _e474, _e475);
                } else {
                    local_16 = 0f;
                }
                let _e477 = local_16;
                f_1 = _e477;
                let _e478 = f_1;
                if (_e478 > 0f) {
                    let _e480 = v_1;
                    let _e481 = i_1;
                    let _e483 = count_1;
                    if ((_e481 + 1i) < _e483) {
                        let _e485 = i_1;
                        param_21 = (_e485 + 1i);
                        let _e487 = (*p_4);
                        param_22 = _e487;
                        let _e488 = (*n_2);
                        param_23 = _e488;
                        let _e489 = (*dpdx_2);
                        param_24 = _e489;
                        let _e490 = (*dpdy_2);
                        param_25 = _e490;
                        let _e491 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e491;
                    } else {
                        local_17 = 1f;
                    }
                    let _e492 = local_17;
                    let _e493 = f_1;
                    v_1 = mix(_e480, _e492, _e493);
                }
                let _e495 = v_1;
                return _e495;
            }
            let _e496 = split;
            previous = _e496;
            continue;
        } else {
            break;
        }
        continuing {
            let _e497 = i_1;
            i_1 = (_e497 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e410 = (*uv_2);
    let _e411 = textureSample(shadowMapTexture, shadowMapSampler, _e410);
    d_13 = _e411.x;
    let _e413 = entersSurface_u0028_();
    if _e413 {
        let _e414 = (*z_1);
        let _e415 = d_13;
        let _e417 = (*range);
        param_26 = ((_e414 - _e415) * _e417);
        let _e419 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e419;
    } else {
        let _e420 = (*z_1);
        let _e421 = d_13;
        local_18 = step(_e420, _e421);
    }
    let _e423 = local_18;
    return _e423;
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
    var phi_503_: bool;
    var phi_510_: bool;

    let _e428 = (*p_5);
    let _e430 = (*p_5);
    edge = min(_e428.xy, (vec2(1f) - _e430.xy));
    let _e436 = edge[0u];
    let _e438 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e436, _e438));
    let _e441 = fade;
    let _e442 = (_e441 == 0f);
    phi_503_ = _e442;
    if !(_e442) {
        let _e445 = (*p_5)[2u];
        phi_503_ = (_e445 < 0f);
    }
    let _e448 = phi_503_;
    phi_510_ = _e448;
    if !(_e448) {
        let _e451 = (*p_5)[2u];
        phi_510_ = (_e451 > 1f);
    }
    let _e454 = phi_510_;
    if _e454 {
        return 1f;
    }
    let _e455 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e455)));
    let _e461 = (*p_5)[2u];
    z_2 = (_e461 - 0.00024f);
    range_1 = 0f;
    let _e466 = unnamed.drawLightProjection[0][2u];
    let _e470 = unnamed.drawLightProjection[1][2u];
    let _e474 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e466, _e470, _e474)), 0.000001f));
    let _e479 = z_2;
    param_27 = _e479;
    let _e480 = (*p_5);
    param_28 = _e480.xy;
    let _e482 = range_1;
    param_29 = _e482;
    let _e483 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e483;
    let _e484 = d_14;
    a_1 = (_e484 * vec2<f32>(0.53f, 1.23f));
    let _e486 = d_14;
    b = (_e486 * vec2<f32>(1.23f, -0.53f));
    let _e488 = (*p_5);
    let _e490 = a_1;
    let _e492 = z_2;
    param_30 = _e492;
    param_31 = (_e488.xy + _e490);
    let _e493 = range_1;
    param_32 = _e493;
    let _e494 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e495 = (*p_5);
    let _e497 = a_1;
    let _e499 = z_2;
    param_33 = _e499;
    param_34 = (_e495.xy - _e497);
    let _e500 = range_1;
    param_35 = _e500;
    let _e501 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e503 = v_2;
    v_2 = (_e503 + (_e494 + _e501));
    let _e505 = (*p_5);
    let _e507 = b;
    let _e509 = z_2;
    param_36 = _e509;
    param_37 = (_e505.xy + _e507);
    let _e510 = range_1;
    param_38 = _e510;
    let _e511 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e512 = (*p_5);
    let _e514 = b;
    let _e516 = z_2;
    param_39 = _e516;
    param_40 = (_e512.xy - _e514);
    let _e517 = range_1;
    param_41 = _e517;
    let _e518 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e520 = v_2;
    v_2 = (_e520 + (_e511 + _e518));
    let _e522 = v_2;
    let _e524 = fade;
    return mix(1f, (_e522 * 0.2f), _e524);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_42: vec2<f32>;
    var param_43: vec2<f32>;
    var param_44: vec2<f32>;

    let _e413 = (*xz);
    let _e414 = (*motion);
    let _e416 = (*time);
    let _e420 = (*motion)[2u];
    p_6 = ((_e413 - (_e414.xy * _e416)) / vec2(_e420));
    let _e423 = p_6;
    param_42 = _e423;
    let _e424 = noise2_u0028_vf2_u003b((&param_42));
    let _e426 = p_6;
    param_43 = ((_e426 * 2.03f) + vec2(7.1f));
    let _e430 = noise2_u0028_vf2_u003b((&param_43));
    let _e433 = p_6;
    param_44 = ((_e433 * 4.11f) + vec2(2.3f));
    let _e437 = noise2_u0028_vf2_u003b((&param_44));
    n_3 = (((0.5f * _e424) + (0.3f * _e430)) + (0.2f * _e437));
    let _e441 = (*layer)[2u];
    let _e445 = (*layer)[2u];
    let _e448 = n_3;
    return smoothstep(((1f - _e441) - 0.12f), ((1f - _e445) + 0.12f), _e448);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_45: vec2<f32>;
    var param_46: f32;
    var param_47: vec4<f32>;
    var param_48: vec4<f32>;
    var phi_2147_: bool;
    var phi_2154_: bool;
    var phi_2161_: bool;

    phi_2147_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e417 = (*layer_1)[1u];
        phi_2147_ = (_e417 <= 0f);
    }
    let _e420 = phi_2147_;
    phi_2154_ = _e420;
    if !(_e420) {
        let _e423 = (*motion_1)[3u];
        phi_2154_ = (_e423 <= 0f);
    }
    let _e426 = phi_2154_;
    phi_2161_ = _e426;
    if !(_e426) {
        let _e429 = (*l_1)[1u];
        phi_2161_ = (_e429 <= 0.01f);
    }
    let _e432 = phi_2161_;
    if _e432 {
        return 1f;
    }
    let _e434 = (*layer_1)[0u];
    let _e436 = (*layer_1)[1u];
    let _e440 = (*p_7)[1u];
    let _e443 = (*l_1)[1u];
    t_1 = (((_e434 + (0.5f * _e436)) - _e440) / _e443);
    let _e445 = t_1;
    if (_e445 <= 0f) {
        return 1f;
    }
    let _e447 = (*p_7);
    let _e449 = (*l_1);
    let _e451 = t_1;
    param_45 = (_e447.xz + (_e449.xz * _e451));
    let _e454 = (*time_1);
    param_46 = _e454;
    let _e455 = (*layer_1);
    param_47 = _e455;
    let _e456 = (*motion_1);
    param_48 = _e456;
    let _e457 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_45), (&param_46), (&param_47), (&param_48));
    let _e459 = (*layer_1)[3u];
    let _e462 = (*layer_1)[1u];
    let _e466 = (*l_1)[1u];
    depth_1 = ((((_e457 * _e459) * _e462) * 0.6f) / _e466);
    let _e468 = depth_1;
    let _e472 = (*motion_1)[3u];
    return mix(1f, exp(-(_e468)), _e472);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_19: vec3<f32>;

    let _e408 = (*v_3);
    let _e409 = (*v_3);
    length2_ = dot(_e408, _e409);
    let _e411 = length2_;
    if (_e411 > 0.00000000000000000001f) {
        let _e413 = (*v_3);
        let _e414 = length2_;
        local_19 = (_e413 * inverseSqrt(_e414));
    } else {
        let _e417 = (*fallback);
        local_19 = _e417;
    }
    let _e418 = local_19;
    return _e418;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_2: vec3<f32>;
    var param_49: vec3<f32>;
    var param_50: vec3<f32>;
    var clouds: f32;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var param_54: vec4<f32>;
    var param_55: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var b_1: vec3<f32>;
    var local_20: vec3<f32>;
    var lightEnters_1: bool;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var mapped: f32;
    var param_67: vec3<f32>;
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;
    var local_21: f32;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var param_75: vec3<f32>;
    var param_76: vec2<f32>;
    var phi_2266_: bool;

    let _e446 = unnamed.sun;
    param_49 = _e446.xyz;
    param_50 = vec3<f32>(0f, 0f, 0f);
    let _e448 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_49), (&param_50));
    l_2 = _e448;
    let _e449 = world_1;
    param_51 = _e449;
    let _e450 = l_2;
    param_52 = _e450;
    let _e453 = unnamed.camera[3u];
    param_53 = _e453;
    let _e455 = unnamed_1.cloudLayer;
    param_54 = _e455;
    let _e457 = unnamed_1.cloudMotion;
    param_55 = _e457;
    let _e458 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_51), (&param_52), (&param_53), (&param_54), (&param_55));
    clouds = _e458;
    phi_2266_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e462 = unnamed_1.cascadeView[3u];
        phi_2266_ = (_e462 < 0.5f);
    }
    let _e465 = phi_2266_;
    if _e465 {
        let _e467 = unnamed.drawLightProjection;
        let _e468 = world_1;
        let _e469 = surfaceNormal_1;
        let _e471 = (_e468 + (_e469 * 0.022f));
        shadowCoord = (_e467 * vec4<f32>(_e471.x, _e471.y, _e471.z, 1f)).xyz;
        let _e478 = shadowCoord;
        let _e482 = ((_e478.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e482.x;
        shadowCoord[1u] = _e482.y;
        let _e487 = entersSurface_u0028_();
        if _e487 {
            let _e488 = shadowCoord;
            let _e490 = unnamed.drawLightProjection;
            let _e491 = shadowOffset;
            param_56 = (_e488 + ((_e490 * vec4<f32>(_e491.x, _e491.y, _e491.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e500 = visibility_u0028_vf3_u003b((&param_56));
            let _e501 = clouds;
            return (_e500 * _e501);
        }
        let _e503 = (*through);
        if (_e503 > 0f) {
            let _e505 = shadowCoord;
            let _e507 = unnamed.drawLightProjection;
            let _e508 = l_2;
            let _e509 = (*through);
            let _e510 = (_e508 * _e509);
            param_57 = (_e505 + ((_e507 * vec4<f32>(_e510.x, _e510.y, _e510.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e519 = visibility_u0028_vf3_u003b((&param_57));
            let _e520 = clouds;
            return (_e519 * _e520);
        }
        let _e522 = shadowCoord;
        param_58 = _e522;
        let _e523 = visibility_u0028_vf3_u003b((&param_58));
        let _e524 = clouds;
        return (_e523 * _e524);
    }
    let _e526 = (*n_4);
    let _e527 = l_2;
    if (dot(_e526, _e527) < 0f) {
        let _e530 = (*n_4);
        local_20 = -(_e530);
    } else {
        let _e532 = (*n_4);
        local_20 = _e532;
    }
    let _e533 = local_20;
    b_1 = _e533;
    let _e534 = entersSurface_u0028_();
    lightEnters_1 = _e534;
    let _e535 = lightEnters_1;
    if _e535 {
        let _e536 = world_1;
        let _e537 = shadowOffset;
        param_59 = (_e536 + _e537);
        let _e539 = l_2;
        param_60 = _e539;
        let _e540 = (*dpdx_3);
        param_61 = _e540;
        let _e541 = (*dpdy_3);
        param_62 = _e541;
        let _e542 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e543 = clouds;
        return (_e542 * _e543);
    }
    let _e545 = (*through);
    if (_e545 > 0f) {
        let _e547 = world_1;
        let _e548 = l_2;
        let _e549 = (*through);
        param_63 = (_e547 + (_e548 * _e549));
        let _e552 = b_1;
        param_64 = _e552;
        let _e553 = (*dpdx_3);
        param_65 = _e553;
        let _e554 = (*dpdy_3);
        param_66 = _e554;
        let _e555 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
        let _e556 = clouds;
        return (_e555 * _e556);
    }
    let _e558 = world_1;
    param_67 = _e558;
    let _e559 = b_1;
    param_68 = _e559;
    let _e560 = (*dpdx_3);
    param_69 = _e560;
    let _e561 = (*dpdy_3);
    param_70 = _e561;
    let _e562 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_67), (&param_68), (&param_69), (&param_70));
    mapped = _e562;
    let _e563 = mapped;
    if (_e563 > 0f) {
        let _e565 = mapped;
        let _e566 = world_1;
        param_71 = _e566;
        let _e567 = b_1;
        param_72 = _e567;
        let _e568 = l_2;
        param_73 = _e568;
        let _e569 = (*dpdx_3);
        param_74 = _e569;
        let _e570 = (*dpdy_3);
        param_75 = _e570;
        let _e571 = (*depthSlope_1);
        param_76 = _e571;
        let _e572 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_71), (&param_72), (&param_73), (&param_74), (&param_75), (&param_76));
        let _e574 = clouds;
        local_21 = ((_e565 * _e572) * _e574);
    } else {
        local_21 = 0f;
    }
    let _e576 = local_21;
    return _e576;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e405 = (*c_2);
    (*c_2) = clamp(_e405, vec3(0f), vec3(1f));
    let _e409 = (*c_2);
    let _e414 = (*c_2);
    let _e416 = (*c_2);
    return select(((pow(_e409, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e414 * 12.92f), (_e416 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e408 = unnamed_1.bakedLight[0i];
    let _e411 = (*x);
    let _e412 = (*y);
    let _e415 = textureLoad(environmentMapTexture, (vec2<i32>(_e408.xy) + vec2<i32>(_e411, _e412)), 0i);
    return _e415;
}

fn nearestProbe_u0028_vf3_u003b(n_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var count_2: vec3<i32>;
    var cell: vec3<f32>;
    var last: vec3<f32>;
    var beyond: vec3<f32>;
    var at: vec3<i32>;
    var columns: i32;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var param_77: i32;
    var param_78: i32;
    var across: vec4<f32>;
    var light_2: vec3<f32>;
    var param_79: i32;
    var param_80: i32;
    var param_81: i32;
    var param_82: i32;
    var param_83: i32;
    var param_84: i32;
    var param_85: vec3<f32>;
    var phi_3849_: bool;
    var phi_3856_: bool;

    let _e427 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e427.xyz);
    phi_3849_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e434 = unnamed_1.bakedLight[0i][2u];
        phi_3849_ = (_e434 < 0.5f);
    }
    let _e437 = phi_3849_;
    phi_3856_ = _e437;
    if !(_e437) {
        let _e440 = count_2[0u];
        phi_3856_ = (_e440 < 1i);
    }
    let _e443 = phi_3856_;
    if _e443 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e444 = world_1;
    let _e447 = unnamed_1.bakedLight[1i];
    let _e452 = unnamed_1.bakedLight[2i];
    cell = ((_e444 - _e447.xyz) / _e452.xyz);
    let _e455 = count_2;
    last = vec3<f32>((_e455 - vec3(1i)));
    let _e459 = cell;
    let _e461 = cell;
    let _e462 = last;
    beyond = max(-(_e459), (_e461 - _e462));
    let _e466 = beyond[0u];
    let _e468 = beyond[1u];
    let _e470 = beyond[2u];
    if (max(_e466, max(_e468, _e470)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e474 = cell;
    let _e478 = last;
    at = vec3<i32>(clamp(floor((_e474 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e478));
    let _e484 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e484) / 8i);
    let _e488 = at[2u];
    let _e490 = count_2[1u];
    let _e493 = at[1u];
    let _e496 = count_2[0u];
    let _e499 = at[0u];
    index = ((((_e488 * _e490) + _e493) * _e496) + _e499);
    let _e501 = index;
    let _e502 = columns;
    x_1 = ((_e501 - (i32(floor((f32(_e501) / f32(_e502)))) * _e502)) * 8i);
    let _e514 = unnamed_1.bakedLight[1i][3u];
    let _e516 = index;
    let _e517 = columns;
    y_1 = (i32(_e514) + ((_e516 / _e517) * 9i));
    let _e521 = x_1;
    param_77 = (_e521 + 3i);
    let _e523 = y_1;
    param_78 = _e523;
    let _e524 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    if (_e524.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e527 = (*n_5);
    across = vec4<f32>(1f, _e527.x, _e527.y, _e527.z);
    let _e532 = x_1;
    param_79 = _e532;
    let _e533 = y_1;
    param_80 = _e533;
    let _e534 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e535 = across;
    let _e537 = x_1;
    param_81 = (_e537 + 1i);
    let _e539 = y_1;
    param_82 = _e539;
    let _e540 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    let _e541 = across;
    let _e543 = x_1;
    param_83 = (_e543 + 2i);
    let _e545 = y_1;
    param_84 = _e545;
    let _e546 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
    let _e547 = across;
    light_2 = vec3<f32>(dot(_e534, _e535), dot(_e540, _e541), dot(_e546, _e547));
    let _e550 = light_2;
    let _e554 = unnamed_1.skyLight[1i];
    let _e559 = unnamed.sun[3u];
    param_85 = ((max(_e550, vec3<f32>(0f, 0f, 0f)) * _e554.xyz) * _e559);
    let _e561 = linearToSrgb_u0028_vf3_u003b((&param_85));
    return _e561;
}

fn debugDraw_u0028_() -> i32 {
    let _e405 = surfaceMode[2u];
    return i32(_e405);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_86: vec3<f32>;
    var id: u32;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e419 = (*view);
    if (_e419 == 1i) {
        let _e421 = (*base);
        param_86 = _e421;
        let _e422 = linearToSrgb_u0028_vf3_u003b((&param_86));
        c_3 = _e422;
    } else {
        let _e423 = (*view);
        if (_e423 == 2i) {
            let _e425 = (*n_6);
            c_3 = clamp(((_e425 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e432 = (*view);
            if (_e432 == 3i) {
                let _e434 = (*roughness);
                c_3 = vec3(_e434);
            } else {
                let _e436 = (*view);
                if (_e436 == 4i) {
                    let _e438 = world_1;
                    let _e440 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e438, _e440.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e449 = (*view);
                    if (_e449 == 5i) {
                        let _e451 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e451 + 1i)) * 10368889u) & 16777215u);
                        let _e456 = id;
                        let _e460 = id;
                        let _e465 = id;
                        c_3 = (vec3<f32>(f32((_e456 >> u32(16i))), f32(((_e460 >> u32(8i)) & 255u)), f32((_e465 & 255u))) / vec3(255f));
                    } else {
                        let _e471 = (*view);
                        if (_e471 == 6i) {
                            let _e473 = (*direct);
                            param_87 = _e473;
                            let _e474 = linearToSrgb_u0028_vf3_u003b((&param_87));
                            c_3 = _e474;
                        } else {
                            let _e475 = (*view);
                            if (_e475 == 7i) {
                                let _e477 = (*indirect);
                                param_88 = _e477;
                                let _e478 = linearToSrgb_u0028_vf3_u003b((&param_88));
                                c_3 = _e478;
                            } else {
                                let _e479 = (*view);
                                if (_e479 == 8i) {
                                    let _e481 = (*reflection);
                                    param_89 = _e481;
                                    let _e482 = linearToSrgb_u0028_vf3_u003b((&param_89));
                                    c_3 = _e482;
                                } else {
                                    let _e483 = (*view);
                                    if (_e483 == 9i) {
                                        let _e485 = (*shadow);
                                        c_3 = vec3(_e485);
                                    } else {
                                        let _e487 = (*view);
                                        if (_e487 == 12i) {
                                            let _e489 = (*n_6);
                                            param_90 = _e489;
                                            let _e490 = nearestProbe_u0028_vf3_u003b((&param_90));
                                            c_3 = _e490;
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
    let _e491 = c_3;
    return vec4<f32>(_e491.x, _e491.y, _e491.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e409 = unnamed.sun[3u];
    let _e410 = (*c_4);
    (*c_4) = (_e410 * _e409);
    let _e412 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e412 - vec3(0.68f)));
    let _e416 = (*c_4);
    let _e418 = toe;
    let _e420 = toe;
    (*c_4) = (min(_e416, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e418 * 0.34f) / (_e420 + vec3(0.34f))));
    let _e425 = (*c_4);
    (*c_4) = (((_e425 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e431 = (*c_4);
    let _e434 = (*c_4);
    (*c_4) = mix(vec3(dot(_e431, vec3<f32>(0.24f, 0.67f, 0.09f))), _e434, vec3(1.11f));
    let _e438 = (*c_4)[2u];
    let _e442 = (*c_4);
    (*c_4) = (_e442 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e438))));
    let _e444 = (*c_4);
    let _e445 = (*ndc_1);
    let _e446 = (*ndc_1);
    return (_e444 * (1f - (0.105f * dot(_e445, _e446))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_3: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_91: vec2<f32>;
    var param_92: vec2<f32>;
    var param_93: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e417 = (*dir)[1u];
    up = max(_e417, 0f);
    let _e420 = unnamed.fog;
    let _e422 = up;
    c_5 = mix(_e420.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e422)));
    let _e426 = c_5;
    let _e427 = up;
    c_5 = mix(_e426, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e427)));
    let _e431 = (*light_3);
    halo = pow(_e431, 9f);
    let _e433 = halo;
    let _e435 = c_5;
    c_5 = (_e435 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e433));
    let _e437 = (*dir);
    let _e439 = up;
    let _e445 = unnamed.camera[3u];
    st = ((_e437.xz * (1.65f / (_e439 + 0.085f))) + vec2<f32>((_e445 * 0.009f), 0f));
    let _e449 = st;
    param_91 = _e449;
    let _e450 = noise2_u0028_vf2_u003b((&param_91));
    let _e452 = st;
    param_92 = (_e452 * 2.15f);
    let _e454 = noise2_u0028_vf2_u003b((&param_92));
    let _e457 = st;
    param_93 = (_e457 * 5.2f);
    let _e459 = noise2_u0028_vf2_u003b((&param_93));
    cloud = (((0.55f * _e450) + (0.29f * _e454)) + (0.16f * _e459));
    let _e462 = cloud;
    let _e464 = up;
    cover = (smoothstep(0.48f, 0.72f, _e462) * smoothstep(0.015f, 0.19f, _e464));
    let _e467 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e467)));
    let _e471 = c_5;
    let _e472 = cloudTint;
    let _e473 = halo;
    let _e476 = cover;
    c_5 = mix(_e471, (_e472 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e473)), vec3((_e476 * 0.85f)));
    let _e480 = (*light_3);
    let _e483 = (*light_3);
    let _e488 = c_5;
    c_5 = (_e488 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e480, 74f) * 0.55f) + (0.62f * pow(_e483, 580f)))));
    let _e490 = c_5;
    let _e491 = (*light_3);
    return (_e490 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e491)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_3: vec2<f32>;
    var d_15: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_2: f32;
    var local_22: f32;

    let _e413 = screenPosition[3u];
    reach_1 = _e413;
    let _e414 = reach_1;
    if (_e414 <= 0f) {
        return 1f;
    }
    let _e416 = screenPosition;
    let _e419 = screenPosition[2u];
    ndc_2 = (_e416.xy / vec2(_e419));
    let _e422 = ndc_2;
    uv_3 = ((_e422 * 0.5f) + vec2(0.5f));
    let _e427 = uv_3[1u];
    uv_3[1u] = (1f - _e427);
    let _e430 = uv_3;
    let _e431 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e430, 0f);
    d_15 = _e431.x;
    let _e433 = d_15;
    if (_e433 >= 0.9999998f) {
        return 1f;
    }
    let _e436 = unnamed_1.cameraInverse;
    let _e437 = ndc_2;
    let _e438 = d_15;
    hit_1 = (_e436 * vec4<f32>(_e437.x, _e437.y, _e438, 1f));
    let _e444 = hit_1[3u];
    let _e445 = hit_1;
    let _e448 = (_e445.xyz / vec3(_e444));
    hit_1[0u] = _e448.x;
    hit_1[1u] = _e448.y;
    hit_1[2u] = _e448.z;
    let _e455 = hit_1;
    let _e457 = world_1;
    behind = (_e455.xyz - _e457);
    let _e459 = behind;
    let _e460 = world_1;
    let _e462 = unnamed.camera;
    if (dot(_e459, (_e460 - _e462.xyz)) > 0f) {
        let _e467 = behind;
        local_22 = length(_e467);
    } else {
        local_22 = 0f;
    }
    let _e469 = local_22;
    gap_2 = _e469;
    let _e470 = reach_1;
    let _e471 = gap_2;
    return smoothstep(0f, _e470, _e471);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e405 = surfaceMode[3u];
    return i32(_e405);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_4: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_94: f32;
    var param_95: f32;
    var param_96: vec3<f32>;

    let _e415 = unnamed.fog[3u];
    if (_e415 <= 0f) {
        let _e417 = (*c_6);
        return _e417;
    }
    let _e418 = world_1;
    let _e420 = unnamed.camera;
    path = (_e418 - _e420.xyz);
    let _e423 = path;
    dist = length(_e423);
    let _e425 = path;
    let _e426 = dist;
    let _e431 = unnamed.sun;
    light_4 = max(0f, dot((_e425 / vec3(max(_e426, 0.001f))), _e431.xyz));
    let _e437 = unnamed.fog[3u];
    let _e439 = dist;
    let _e444 = world_1[1u];
    air = (1f - exp(((-(_e437) * max(0f, (_e439 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e444 * 0.05f)), 0f, 1f))))));
    let _e453 = light_4;
    param_94 = _e453;
    let _e454 = hazeColor_u0028_f1_u003b((&param_94));
    let _e455 = light_4;
    param_95 = _e455;
    let _e456 = hazeGlow_u0028_f1_u003b((&param_95));
    airColor = (_e454 + _e456);
    let _e458 = (*c_6);
    let _e459 = airColor;
    param_96 = _e459;
    let _e460 = srgbToLinear_u0028_vf3_u003b((&param_96));
    let _e461 = air;
    return mix(_e458, _e460, vec3(_e461));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e410 = unnamed_1.rainMap[2i][1u];
    side = i32(_e410);
    let _e412 = side;
    let _e414 = (*at_1);
    (*at_1) = (_e414 & vec2((_e412 - 1i)));
    let _e417 = (*layer_2);
    let _e418 = side;
    let _e424 = (*at_1)[0u];
    let _e429 = (*at_1)[1u];
    let _e431 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e417 * (_e418 >> u32(2i)))) + (_e424 >> u32(2i))), _e429), 0i);
    let _e433 = (*at_1)[0u];
    let _e434 = (_e433 & 3i);
    return select(select(select(_e431[0i], _e431[1i], (1i == _e434)), _e431[2i], (2i == _e434)), _e431[3i], (3i == _e434));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_23: f32;
    var window: vec4<f32>;
    var at_2: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel_1: vec2<i32>;
    var f_2: vec2<f32>;
    var above: vec4<f32>;
    var param_97: vec2<i32>;
    var param_98: i32;
    var param_99: vec2<i32>;
    var param_100: i32;
    var param_101: vec2<i32>;
    var param_102: i32;
    var param_103: vec2<i32>;
    var param_104: i32;
    var covered: vec4<f32>;
    var phi_2642_: bool;

    let _e425 = (*layer_3);
    if (_e425 == 0i) {
        let _e430 = unnamed_1.rainMap[2i][2u];
        local_23 = _e430;
    } else {
        let _e434 = unnamed_1.rainMap[2i][3u];
        local_23 = _e434;
    }
    let _e435 = local_23;
    if (_e435 < 0.5f) {
        return 0f;
    }
    let _e437 = (*layer_3);
    let _e440 = unnamed_1.rainMap[_e437];
    window = _e440;
    let _e441 = (*p_8);
    let _e443 = window;
    let _e446 = (*p_8)[1u];
    let _e452 = unnamed_1.rainMap[2i][0u];
    let _e455 = (*n_7);
    at_2 = ((((_e441.xz + (_e443.zw * _e446)) / vec2(_e452)) + (_e455.xz * 1.5f)) - vec2(0.5f));
    let _e462 = (*p_8)[1u];
    let _e466 = unnamed_1.rainMap[2i][0u];
    let _e469 = (*n_7)[1u];
    height = (_e462 + ((1.5f * _e466) * _e469));
    let _e472 = at_2;
    first = floor(_e472);
    let _e474 = first;
    let _e475 = window;
    inside = (_e474 - _e475.xy);
    let _e478 = inside;
    let _e480 = any((_e478 < vec2<f32>(0f, 0f)));
    phi_2642_ = _e480;
    if !(_e480) {
        let _e482 = inside;
        let _e486 = unnamed_1.rainMap[2i][1u];
        phi_2642_ = any((_e482 >= vec2((_e486 - 1f))));
    }
    let _e492 = phi_2642_;
    if _e492 {
        return 0f;
    }
    let _e493 = first;
    texel_1 = vec2<i32>(_e493);
    let _e495 = at_2;
    let _e496 = first;
    f_2 = (_e495 - _e496);
    let _e498 = texel_1;
    param_97 = _e498;
    let _e499 = (*layer_3);
    param_98 = _e499;
    let _e500 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e501 = texel_1;
    param_99 = (_e501 + vec2<i32>(1i, 0i));
    let _e503 = (*layer_3);
    param_100 = _e503;
    let _e504 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    let _e505 = texel_1;
    param_101 = (_e505 + vec2<i32>(0i, 1i));
    let _e507 = (*layer_3);
    param_102 = _e507;
    let _e508 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_101), (&param_102));
    let _e509 = texel_1;
    param_103 = (_e509 + vec2<i32>(1i, 1i));
    let _e511 = (*layer_3);
    param_104 = _e511;
    let _e512 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_103), (&param_104));
    above = vec4<f32>(_e500, _e504, _e508, _e512);
    let _e514 = above;
    let _e515 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e514 > vec4(_e515)));
    let _e520 = covered[0u];
    let _e522 = covered[1u];
    let _e524 = f_2[0u];
    let _e527 = covered[2u];
    let _e529 = covered[3u];
    let _e531 = f_2[0u];
    let _e534 = f_2[1u];
    return mix(mix(_e520, _e522, _e524), mix(_e527, _e529, _e531), _e534);
}

fn shelterCover_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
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

    let _e418 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e418);
    let _e422 = unnamed_1.weatherData[2i];
    let _e427 = unnamed_1.weatherData[3i][3u];
    slant = (_e422.xy / vec2(max(_e427, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e431 = i_2;
        if (_e431 < 8i) {
            let _e433 = i_2;
            let _e434 = count_3;
            if (_e433 >= _e434) {
                break;
            }
            let _e436 = i_2;
            let _e441 = unnamed_1.weatherData[(4i + (2i * _e436))];
            lo_1 = _e441.xyz;
            let _e443 = i_2;
            let _e448 = unnamed_1.weatherData[(5i + (2i * _e443))];
            hi_1 = _e448.xyz;
            let _e451 = lo_1[1u];
            let _e453 = (*p_9)[1u];
            h = (_e451 - _e453);
            let _e455 = h;
            if (_e455 < 0f) {
                continue;
            }
            let _e457 = (*p_9);
            let _e459 = slant;
            let _e460 = h;
            q_14 = (_e457.xz - (_e459 * _e460));
            let _e464 = q_14[0u];
            let _e466 = lo_1[0u];
            let _e469 = hi_1[0u];
            let _e471 = q_14[0u];
            let _e475 = q_14[1u];
            let _e477 = lo_1[2u];
            let _e480 = hi_1[2u];
            let _e482 = q_14[1u];
            inside_1 = min(min((_e464 - _e466), (_e469 - _e471)), min((_e475 - _e477), (_e480 - _e482)));
            let _e486 = h;
            edge_1 = (0.08f + (0.03f * _e486));
            let _e489 = cover_1;
            let _e490 = edge_1;
            let _e492 = edge_1;
            let _e493 = inside_1;
            cover_1 = max(_e489, smoothstep(-(_e490), _e492, _e493));
            continue;
        } else {
            break;
        }
        continuing {
            let _e496 = i_2;
            i_2 = (_e496 + 1i);
        }
    }
    let _e498 = cover_1;
    return _e498;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: i32;
    var open: f32;

    let _e420 = unnamed_1.weatherData[1i][2u];
    flash = _e420;
    let _e421 = flash;
    if (NO_WEATHER || (_e421 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e424 = world_1;
    param_105 = _e424;
    let _e425 = shelterCover_u0028_vf3_u003b((&param_105));
    let _e426 = surfaceNormal_1;
    param_106 = _e426;
    param_107 = vec3<f32>(0f, 1f, 0f);
    let _e427 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    let _e428 = world_1;
    param_108 = _e428;
    param_109 = _e427;
    param_110 = 0i;
    let _e429 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_108), (&param_109), (&param_110));
    cover_2 = max(_e425, _e429);
    let _e431 = cover_2;
    open = (1f - (0.75f * _e431));
    let _e434 = flash;
    let _e435 = open;
    let _e439 = unnamed_1.weatherData[3i];
    let _e442 = (*base_1);
    let _e444 = (*metallic);
    let _e447 = (*ao);
    let _e450 = (*n_8)[1u];
    return (((((_e439.xyz * (_e434 * _e435)) * _e442) * (1f - _e444)) * _e447) * (0.35f + (0.65f * max(_e450, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_4: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e406 = (*uv_4);
    let _e407 = (*pitch);
    let _e412 = (*pitch);
    return ((vec2(1f) + (_e406 * (_e407 - 2f))) / vec2(_e412));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_3371_: bool;

    let _e406 = (*ray);
    a_2 = abs(_e406);
    let _e409 = a_2[0u];
    let _e411 = a_2[1u];
    let _e412 = (_e409 >= _e411);
    phi_3371_ = _e412;
    if _e412 {
        let _e414 = a_2[0u];
        let _e416 = a_2[2u];
        phi_3371_ = (_e414 >= _e416);
    }
    let _e419 = phi_3371_;
    if _e419 {
        let _e421 = (*ray)[0u];
        return select(1i, 0i, (_e421 >= 0f));
    }
    let _e425 = a_2[1u];
    let _e427 = a_2[2u];
    if (_e425 >= _e427) {
        let _e430 = (*ray)[1u];
        return select(3i, 2i, (_e430 >= 0f));
    }
    let _e434 = (*ray)[2u];
    return select(5i, 4i, (_e434 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_16: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_111: vec3<f32>;
    var st_1: vec2<f32>;
    var local_24: f32;
    var local_25: f32;
    var local_26: f32;
    var param_112: vec2<f32>;
    var param_113: f32;

    let _e414 = (*d_16);
    param_111 = _e414;
    let _e415 = pointFace_u0028_vf3_u003b((&param_111));
    face = _e415;
    let _e416 = face;
    if (_e416 < 2i) {
        let _e418 = face;
        if (_e418 == 0i) {
            let _e421 = (*d_16)[2u];
            local_24 = -(_e421);
        } else {
            let _e424 = (*d_16)[2u];
            local_24 = _e424;
        }
        let _e425 = local_24;
        let _e427 = (*d_16)[1u];
        let _e431 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e425, -(_e427)) / vec2(abs(_e431)));
    } else {
        let _e435 = face;
        if (_e435 < 4i) {
            let _e438 = (*d_16)[0u];
            let _e439 = face;
            if (_e439 == 2i) {
                let _e442 = (*d_16)[2u];
                local_25 = _e442;
            } else {
                let _e444 = (*d_16)[2u];
                local_25 = -(_e444);
            }
            let _e446 = local_25;
            let _e449 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e438, _e446) / vec2(abs(_e449)));
        } else {
            let _e453 = face;
            if (_e453 == 4i) {
                let _e456 = (*d_16)[0u];
                local_26 = _e456;
            } else {
                let _e458 = (*d_16)[0u];
                local_26 = -(_e458);
            }
            let _e460 = local_26;
            let _e462 = (*d_16)[1u];
            let _e466 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e460, -(_e462)) / vec2(abs(_e466)));
        }
    }
    let _e470 = face;
    let _e473 = st_1;
    param_112 = ((_e473 * 0.5f) + vec2(0.5f));
    let _e477 = (*pitch_1);
    param_113 = _e477;
    let _e478 = innerTile_u0028_vf2_u003b_f1_u003b((&param_112), (&param_113));
    return (vec2<f32>(f32(_e470), 0f) + _e478);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_114: vec3<f32>;
    var param_115: f32;

    let _e413 = unnamed_1.localLights[0i][2u];
    c_7 = _e413;
    let _e417 = unnamed_1.localLights[0i][3u];
    s = _e417;
    let _e418 = c_7;
    let _e420 = (*direction)[0u];
    let _e422 = s;
    let _e424 = (*direction)[2u];
    let _e428 = (*direction)[1u];
    let _e429 = s;
    let _e431 = (*direction)[0u];
    let _e433 = c_7;
    let _e435 = (*direction)[2u];
    param_114 = vec3<f32>(((_e418 * _e420) - (_e422 * _e424)), _e428, ((_e429 * _e431) + (_e433 * _e435)));
    let _e439 = (*pitch_2);
    param_115 = _e439;
    let _e440 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
    return _e440;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e407 = (*face_1);
    let _e408 = (*layer_4);
    let _e413 = (*grid);
    let _e415 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e407 + vec2<f32>(0f, (6f + (8f * _e408)))) / _e413), 0f);
    return _e415.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e411 = (*roughness_1);
    row = (_e411 * 5f);
    let _e413 = (*face_2);
    let _e414 = row;
    let _e416 = (*layer_5);
    lo_2 = (_e413 + vec2<f32>(0f, (floor(_e414) + (8f * _e416))));
    let _e421 = (*face_2);
    let _e422 = row;
    let _e424 = (*layer_5);
    hi_2 = (_e421 + vec2<f32>(0f, (ceil(_e422) + (8f * _e424))));
    let _e429 = lo_2;
    let _e430 = (*grid_1);
    let _e432 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e429 / _e430), 0f);
    let _e434 = hi_2;
    let _e435 = (*grid_1);
    let _e437 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e434 / _e435), 0f);
    let _e439 = row;
    return mix(_e432.xyz, _e437.xyz, vec3(fract(_e439)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_27: vec3<f32>;

    let _e414 = (*i_3);
    let _e419 = unnamed_1.reflectionData[(4i + (2i * _e414))];
    center_1 = _e419.xyz;
    let _e421 = (*i_3);
    let _e426 = unnamed_1.reflectionData[(5i + (2i * _e421))];
    extents = _e426.xyz;
    let _e428 = center_1;
    let _e429 = extents;
    let _e431 = (*p_10);
    low = ((_e428 - _e429) - _e431);
    let _e433 = center_1;
    let _e434 = extents;
    let _e436 = (*p_10);
    high = ((_e433 + _e434) - _e436);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e438 = axis;
        if (_e438 < 3i) {
            let _e440 = axis;
            let _e442 = (*r)[_e440];
            if (abs(_e442) >= 0.000001f) {
                let _e445 = t_2;
                let _e446 = axis;
                let _e448 = low[_e446];
                let _e449 = axis;
                let _e451 = (*r)[_e449];
                let _e453 = axis;
                let _e455 = high[_e453];
                let _e456 = axis;
                let _e458 = (*r)[_e456];
                t_2 = min(_e445, max((_e448 / _e451), (_e455 / _e458)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e462 = axis;
            axis = (_e462 + 1i);
        }
    }
    let _e464 = t_2;
    if (_e464 < 100000000000000000000000000000f) {
        let _e466 = (*p_10);
        let _e467 = (*r);
        let _e468 = t_2;
        let _e472 = center_1;
        local_27 = ((_e466 + (_e467 * max(_e468, 0f))) - _e472);
    } else {
        let _e474 = (*r);
        local_27 = _e474;
    }
    let _e475 = local_27;
    return _e475;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_28: f32;

    let _e411 = (*i_4);
    let _e416 = unnamed_1.reflectionData[(4i + (2i * _e411))];
    shape = _e416;
    let _e417 = (*i_4);
    let _e422 = unnamed_1.reflectionData[(5i + (2i * _e417))];
    size_2 = _e422;
    let _e423 = size_2;
    let _e425 = (*p_11);
    let _e426 = shape;
    inside_2 = (_e423.xyz - abs((_e425 - _e426.xyz)));
    let _e432 = inside_2[0u];
    let _e434 = inside_2[1u];
    let _e436 = inside_2[2u];
    margin = min(_e432, min(_e434, _e436));
    let _e439 = margin;
    if (_e439 <= 0f) {
        return 0f;
    }
    let _e442 = shape[3u];
    if (_e442 > 0f) {
        let _e444 = margin;
        let _e446 = shape[3u];
        local_28 = min((_e444 / _e446), 1f);
    } else {
        local_28 = 1f;
    }
    let _e449 = local_28;
    return _e449;
}

fn octahedral_u0028_vf3_u003b(d_17: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e407 = (*d_17);
    a_3 = abs(_e407);
    let _e409 = (*d_17);
    let _e412 = a_3[0u];
    let _e414 = a_3[1u];
    let _e417 = a_3[2u];
    p_12 = (_e409.xy / vec2(((_e412 + _e414) + _e417)));
    let _e422 = (*d_17)[2u];
    if (_e422 < 0f) {
        let _e424 = p_12;
        let _e430 = p_12[0u];
        let _e434 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e424.yx)) * vec2<f32>(select(-1f, 1f, (_e430 >= 0f)), select(-1f, 1f, (_e434 >= 0f))));
    }
    let _e439 = p_12;
    return ((_e439 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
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
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight_1: f32;
    var at_3: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var away_1: vec3<f32>;
    var range_2: f32;
    var tile: vec2<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_121: i32;
    var param_122: i32;
    var param_123: i32;
    var param_124: i32;
    var param_125: i32;
    var param_126: i32;
    var param_127: i32;
    var param_128: i32;

    let _e452 = unnamed_1.bakedLight[3i];
    count_4 = vec3<i32>(_e452.xyz);
    let _e456 = count_4[0u];
    if (_e456 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e460 = unnamed_1.bakedLight[2i];
    spacing = _e460.xyz;
    let _e462 = count_4;
    last_1 = vec3<f32>((_e462 - vec3(1i)));
    let _e466 = world_1;
    let _e469 = unnamed_1.bakedLight[1i];
    let _e472 = spacing;
    cell_1 = ((_e466 - _e469.xyz) / _e472);
    let _e474 = cell_1;
    let _e476 = cell_1;
    let _e477 = last_1;
    beyond_1 = max(max(-(_e474), (_e476 - _e477)), vec3<f32>(0f, 0f, 0f));
    let _e482 = beyond_1[0u];
    let _e484 = beyond_1[1u];
    let _e486 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e482, max(_e484, _e486)))), 1f);
    let _e492 = inside_3;
    if (_e492 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e495 = spacing[0u];
    let _e497 = spacing[1u];
    let _e499 = spacing[2u];
    nearest = min(_e495, min(_e497, _e499));
    let _e502 = world_1;
    let _e503 = (*n_9);
    let _e505 = (*v_4);
    let _e509 = nearest;
    from_ = (_e502 + ((((_e503 * 0.6f) + (_e505 * 0.4f)) * 0.25f) * _e509));
    let _e512 = cell_1;
    let _e514 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e512), vec3<f32>(0f, 0f, 0f), _e514));
    let _e517 = cell_1;
    let _e518 = low_1;
    part = clamp((_e517 - vec3<f32>(_e518)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e525 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e525) / 8i);
    let _e528 = (*n_9);
    across_1 = vec4<f32>(1f, _e528.x, _e528.y, _e528.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e533 = i_5;
        if (_e533 < 8i) {
            let _e535 = i_5;
            let _e537 = i_5;
            let _e541 = i_5;
            corner = vec3<i32>((_e535 & 1i), ((_e537 >> u32(1i)) & 1i), (_e541 >> u32(2i)));
            let _e545 = part;
            let _e548 = part;
            let _e549 = corner;
            share = mix((vec3(1f) - _e545), _e548, vec3<f32>(_e549));
            let _e553 = share[0u];
            let _e555 = share[1u];
            let _e558 = share[2u];
            weight_1 = ((_e553 * _e555) * _e558);
            let _e560 = weight_1;
            if (_e560 < 0.0001f) {
                continue;
            }
            let _e562 = low_1;
            let _e563 = corner;
            let _e565 = count_4;
            at_3 = min((_e562 + _e563), (_e565 - vec3(1i)));
            let _e570 = at_3[2u];
            let _e572 = count_4[1u];
            let _e575 = at_3[1u];
            let _e578 = count_4[0u];
            let _e581 = at_3[0u];
            index_1 = ((((_e570 * _e572) + _e575) * _e578) + _e581);
            let _e583 = index_1;
            let _e584 = columns_1;
            x_2 = ((_e583 - (i32(floor((f32(_e583) / f32(_e584)))) * _e584)) * 8i);
            let _e596 = unnamed_1.bakedLight[1i][3u];
            let _e598 = index_1;
            let _e599 = columns_1;
            y_2 = (i32(_e596) + ((_e598 / _e599) * 9i));
            let _e605 = unnamed_1.bakedLight[1i];
            let _e607 = at_3;
            let _e609 = spacing;
            probe = (_e605.xyz + (vec3<f32>(_e607) * _e609));
            let _e612 = probe;
            let _e613 = world_1;
            param_116 = (_e612 - _e613);
            let _e615 = (*n_9);
            param_117 = _e615;
            let _e616 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
            let _e617 = (*n_9);
            facing = ((0.5f * dot(_e616, _e617)) + 0.5f);
            let _e621 = facing;
            let _e622 = facing;
            let _e625 = weight_1;
            weight_1 = (_e625 * ((_e621 * _e622) + 0.05f));
            let _e627 = from_;
            let _e628 = probe;
            away_1 = (_e627 - _e628);
            let _e630 = away_1;
            range_2 = length(_e630);
            let _e632 = x_2;
            let _e634 = y_2;
            let _e640 = away_1;
            param_118 = _e640;
            let _e641 = (*n_9);
            param_119 = _e641;
            let _e642 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
            param_120 = _e642;
            let _e643 = octahedral_u0028_vf3_u003b((&param_120));
            tile = ((vec2<f32>(f32(_e632), f32((_e634 + 1i))) + vec2(1f)) + (_e643 * 6f));
            let _e648 = unnamed_1.bakedLight[0i];
            let _e650 = tile;
            let _e652 = textureDimensions(environmentMapTexture, 0i);
            let _e656 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e648.xy + _e650) / vec2<f32>(vec2<i32>(_e652))), 0f);
            moments = _e656.xy;
            let _e658 = range_2;
            let _e660 = moments[0u];
            if (_e658 > _e660) {
                let _e663 = moments[1u];
                let _e665 = moments[0u];
                let _e667 = moments[0u];
                variance = abs((_e663 - (_e665 * _e667)));
                let _e671 = range_2;
                let _e673 = moments[0u];
                past = (_e671 - _e673);
                let _e675 = variance;
                let _e676 = variance;
                let _e677 = past;
                let _e678 = past;
                seen = (_e675 / max((_e676 + (_e677 * _e678)), 0.00000001f));
                let _e683 = seen;
                let _e684 = seen;
                let _e686 = seen;
                let _e689 = weight_1;
                weight_1 = (_e689 * max(((_e683 * _e684) * _e686), 0.0001f));
            }
            let _e691 = x_2;
            param_121 = (_e691 + 3i);
            let _e693 = y_2;
            param_122 = _e693;
            let _e694 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_121), (&param_122));
            if (_e694.x < 0.5f) {
                let _e697 = weight_1;
                weight_1 = (_e697 * 0.001f);
            }
            let _e699 = weight_1;
            let _e700 = x_2;
            param_123 = _e700;
            let _e701 = y_2;
            param_124 = _e701;
            let _e702 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_123), (&param_124));
            let _e703 = across_1;
            let _e705 = x_2;
            param_125 = (_e705 + 1i);
            let _e707 = y_2;
            param_126 = _e707;
            let _e708 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_125), (&param_126));
            let _e709 = across_1;
            let _e711 = x_2;
            param_127 = (_e711 + 2i);
            let _e713 = y_2;
            param_128 = _e713;
            let _e714 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_127), (&param_128));
            let _e715 = across_1;
            let _e720 = light_5;
            light_5 = (_e720 + (max(vec3<f32>(dot(_e702, _e703), dot(_e708, _e709), dot(_e714, _e715)), vec3<f32>(0f, 0f, 0f)) * _e699));
            let _e722 = weight_1;
            let _e723 = total;
            total = (_e723 + _e722);
            continue;
        } else {
            break;
        }
        continuing {
            let _e725 = i_5;
            i_5 = (_e725 + 1i);
        }
    }
    let _e727 = light_5;
    let _e728 = total;
    let _e731 = (_e727 / vec3(max(_e728, 0.000000000001f)));
    let _e732 = inside_3;
    return vec4<f32>(_e731.x, _e731.y, _e731.z, _e732);
}

fn lightmapLight_u0028_vf3_u003b(n_10: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_129: i32;
    var param_130: i32;
    var at_4: vec2<f32>;
    var size_3: vec2<f32>;
    var light_6: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;

    let _e418 = lightmapCoord_1[2u];
    chart = i32((_e418 + 0.5f));
    let _e424 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e424);
    let _e426 = chart;
    let _e427 = width;
    let _e438 = unnamed_1.bakedLight[2i][3u];
    let _e440 = chart;
    let _e441 = width;
    param_129 = (_e426 - (i32(floor((f32(_e426) / f32(_e427)))) * _e427));
    param_130 = (i32(_e438) + (_e440 / _e441));
    let _e444 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_129), (&param_130));
    place = _e444;
    let _e447 = unnamed_1.bakedLight[0i];
    let _e449 = place;
    let _e454 = lightmapCoord_1;
    let _e457 = place;
    at_4 = (((_e447.xy + _e449.xy) + vec2(0.5f)) + (clamp(_e454.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e457.zw - vec2(1f))));
    let _e463 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e463));
    let _e466 = at_4;
    let _e467 = size_3;
    let _e469 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e466 / _e467), 0f);
    light_6 = _e469.xyz;
    let _e471 = at_4;
    let _e475 = unnamed_1.bakedLight[0i][3u];
    let _e478 = size_3;
    let _e480 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e471 + vec2<f32>(0f, _e475)) / _e478), 0f);
    from_1 = _e480.xyz;
    let _e482 = from_1;
    let _e483 = surfaceNormal_1;
    param_131 = _e483;
    let _e484 = (*n_10);
    param_132 = _e484;
    let _e485 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    flatLight = (1f + max(dot(_e482, _e485), 0f));
    let _e489 = light_6;
    let _e490 = from_1;
    let _e491 = (*n_10);
    let _e494 = flatLight;
    return (_e489 * clamp(((1f + dot(_e490, _e491)) / _e494), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_29: vec4<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var phi_6297_: bool;

    phi_6297_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e414 = unnamed_1.bakedLight[0i][2u];
        phi_6297_ = (_e414 < 0.5f);
    }
    let _e417 = phi_6297_;
    if _e417 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e420 = unnamed_1.skyLight[1i];
    let _e421 = _e420.xyz;
    let _e427 = lightmapCoord_1[2u];
    if (_e427 > -0.5f) {
        let _e429 = (*n_11);
        param_133 = _e429;
        let _e430 = lightmapLight_u0028_vf3_u003b((&param_133));
        local_29 = vec4<f32>(_e430.x, _e430.y, _e430.z, 1f);
    } else {
        let _e435 = (*n_11);
        param_134 = _e435;
        let _e436 = (*v_5);
        param_135 = _e436;
        let _e437 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        local_29 = _e437;
    }
    let _e438 = local_29;
    return (vec4<f32>(_e421.x, _e421.y, _e421.z, 1f) * _e438);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5782_: bool;

    phi_5782_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e408 = unnamed_1.reflectionData[3i][0u];
        phi_5782_ = (_e408 < 0.5f);
    }
    let _e411 = phi_5782_;
    if _e411 {
        return 1f;
    }
    let _e412 = gl_FragCoord_1;
    let _e415 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e412.xy), 0i);
    return _e415.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_5: vec2<f32>;

    let _e406 = (*ndc_3);
    uv_5 = ((_e406.xy * 0.5f) + vec2(0.5f));
    let _e412 = uv_5[1u];
    uv_5[1u] = (1f - _e412);
    let _e415 = uv_5;
    return _e415;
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
    var local_30: f32;
    var last_2: f32;
    var found: f32;
    var k_1: i32;
    var f_3: f32;
    var t_3: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_18: f32;
    var param_136: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_3: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_19: f32;
    var param_137: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_6: vec2<f32>;
    var param_138: vec3<f32>;
    var d_20: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_139: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_140: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_5157_: bool;
    var phi_5164_: bool;
    var phi_5172_: bool;
    var phi_5179_: bool;
    var phi_5338_: bool;
    var phi_5359_: bool;

    let _e463 = unnamed_1.reflectionData[0i];
    settings = _e463;
    let _e466 = unnamed_1.reflectionData[1i];
    history = _e466;
    phi_5157_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e471 = unnamed_1.reflectionData[3i][1u];
        phi_5157_ = (_e471 < 0.5f);
    }
    let _e474 = phi_5157_;
    phi_5164_ = _e474;
    if !(_e474) {
        let _e477 = history[2u];
        phi_5164_ = (_e477 < 0.5f);
    }
    let _e480 = phi_5164_;
    phi_5172_ = _e480;
    if !(_e480) {
        let _e482 = (*roughness_2);
        let _e484 = history[0u];
        phi_5172_ = (_e482 >= _e484);
    }
    let _e487 = phi_5172_;
    phi_5179_ = _e487;
    if !(_e487) {
        let _e490 = settings[0u];
        phi_5179_ = (_e490 <= 0f);
    }
    let _e493 = phi_5179_;
    if _e493 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e494 = (*v_6);
    let _e496 = (*n_12);
    r_1 = reflect(-(_e494), _e496);
    let _e499 = history[0u];
    let _e502 = history[0u];
    let _e503 = (*roughness_2);
    let _e506 = r_1;
    let _e507 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e499), _e502, _e503)) * (1f - smoothstep(0.55f, 0.9f, dot(_e506, _e507))));
    let _e512 = fade_1;
    if (_e512 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e515 = settings[1u];
    reach_2 = _e515;
    let _e517 = settings[3u];
    thickness = _e517;
    let _e519 = settings[2u];
    steps = i32(_e519);
    let _e522 = unnamed.camera;
    let _e524 = world_1;
    eyeDistance = distance(_e522.xyz, _e524);
    let _e526 = world_1;
    let _e527 = (*n_12);
    let _e528 = eyeDistance;
    start_1 = (_e526 + (_e527 * max(0.01f, (0.002f * _e528))));
    let _e535 = unnamed_1.reflectionMatrices[0i];
    let _e536 = start_1;
    origin_1 = (_e535 * vec4<f32>(_e536.x, _e536.y, _e536.z, 1f));
    let _e544 = unnamed_1.reflectionMatrices[0i];
    let _e545 = r_1;
    along = (_e544 * vec4<f32>(_e545.x, _e545.y, _e545.z, 0f));
    let _e552 = history[1u];
    if (_e552 < 0f) {
        local_30 = 0f;
    } else {
        let _e554 = gl_FragCoord_1;
        let _e557 = history[1u];
        local_30 = fract((52.982918f * fract(dot((_e554.xy + vec2((5.588238f * _e557))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e565 = local_30;
    early = _e565;
    last_2 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e566 = k_1;
        if (_e566 <= 64i) {
            let _e568 = k_1;
            let _e569 = steps;
            if (_e568 > _e569) {
                break;
            }
            let _e571 = k_1;
            let _e573 = early;
            let _e575 = steps;
            f_3 = ((f32(_e571) - _e573) / f32(_e575));
            let _e578 = reach_2;
            let _e579 = f_3;
            let _e581 = f_3;
            t_3 = ((_e578 * _e579) * _e581);
            let _e583 = origin_1;
            let _e584 = along;
            let _e585 = t_3;
            clip_1 = (_e583 + (_e584 * _e585));
            let _e589 = clip_1[3u];
            if (_e589 <= 0f) {
                break;
            }
            let _e591 = clip_1;
            let _e594 = clip_1[3u];
            ndc_4 = (_e591.xyz / vec3(_e594));
            let _e597 = ndc_4;
            let _e601 = any((abs(_e597.xy) > vec2<f32>(1f, 1f)));
            phi_5338_ = _e601;
            if !(_e601) {
                let _e604 = ndc_4[2u];
                phi_5338_ = (_e604 > 1f);
            }
            let _e607 = phi_5338_;
            if _e607 {
                break;
            }
            let _e608 = ndc_4;
            param_136 = _e608;
            let _e609 = historyUV_u0028_vf3_u003b((&param_136));
            let _e610 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e609, 0f);
            d_18 = _e610.x;
            let _e612 = d_18;
            let _e613 = (_e612 < 0.9999998f);
            phi_5359_ = _e613;
            if _e613 {
                let _e614 = d_18;
                let _e616 = ndc_4[2u];
                phi_5359_ = (_e614 < _e616);
            }
            let _e619 = phi_5359_;
            if _e619 {
                let _e622 = unnamed_1.reflectionMatrices[1i];
                let _e623 = ndc_4;
                let _e624 = _e623.xy;
                let _e625 = d_18;
                h_1 = (_e622 * vec4<f32>(_e624.x, _e624.y, _e625, 1f));
                let _e631 = unnamed.camera;
                let _e633 = start_1;
                let _e634 = r_1;
                let _e635 = t_3;
                let _e640 = unnamed.camera;
                let _e642 = h_1;
                let _e645 = h_1[3u];
                gap_3 = (distance(_e631.xyz, (_e633 + (_e634 * _e635))) - distance(_e640.xyz, (_e642.xyz / vec3(_e645))));
                let _e650 = gap_3;
                let _e651 = thickness;
                let _e652 = t_3;
                let _e653 = last_2;
                if (_e650 < (_e651 + (_e652 - _e653))) {
                    let _e657 = t_3;
                    found = _e657;
                    break;
                }
            }
            let _e658 = t_3;
            last_2 = _e658;
            continue;
        } else {
            break;
        }
        continuing {
            let _e659 = k_1;
            k_1 = (_e659 + 1i);
        }
    }
    let _e661 = found;
    if (_e661 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e663 = last_2;
    lo_3 = _e663;
    let _e664 = found;
    hi_3 = _e664;
    k_2 = 0i;
    loop {
        let _e665 = k_2;
        if (_e665 < 6i) {
            let _e667 = lo_3;
            let _e668 = hi_3;
            mid = (0.5f * (_e667 + _e668));
            let _e671 = origin_1;
            let _e672 = along;
            let _e673 = mid;
            clip_2 = (_e671 + (_e672 * _e673));
            let _e676 = clip_2;
            let _e679 = clip_2[3u];
            ndc_5 = (_e676.xyz / vec3(_e679));
            let _e682 = ndc_5;
            param_137 = _e682;
            let _e683 = historyUV_u0028_vf3_u003b((&param_137));
            let _e684 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e683, 0f);
            d_19 = _e684.x;
            let _e686 = d_19;
            let _e688 = ndc_5[2u];
            if (_e686 < _e688) {
                let _e690 = mid;
                hi_3 = _e690;
            } else {
                let _e691 = mid;
                lo_3 = _e691;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e692 = k_2;
            k_2 = (_e692 + 1i);
        }
    }
    let _e694 = origin_1;
    let _e695 = along;
    let _e696 = hi_3;
    clip_3 = (_e694 + (_e695 * _e696));
    let _e699 = clip_3;
    let _e702 = clip_3[3u];
    ndc_6 = (_e699.xyz / vec3(_e702));
    let _e705 = ndc_6;
    param_138 = _e705;
    let _e706 = historyUV_u0028_vf3_u003b((&param_138));
    uv_6 = _e706;
    let _e707 = uv_6;
    let _e708 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e707, 0f);
    d_20 = _e708.x;
    let _e710 = d_20;
    if (_e710 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e714 = unnamed_1.reflectionMatrices[1i];
    let _e715 = ndc_6;
    let _e716 = _e715.xy;
    let _e717 = d_20;
    h_2 = (_e714 * vec4<f32>(_e716.x, _e716.y, _e717, 1f));
    let _e722 = h_2;
    let _e725 = h_2[3u];
    hit_2 = (_e722.xyz / vec3(_e725));
    let _e730 = unnamed_1.reflectionMatrices[2i];
    let _e731 = hit_2;
    before = (_e730 * vec4<f32>(_e731.x, _e731.y, _e731.z, 1f));
    let _e738 = before[3u];
    if (_e738 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e740 = before;
    let _e743 = before[3u];
    previous_1 = (_e740.xyz / vec3(_e743));
    let _e746 = previous_1;
    if any((abs(_e746.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e751 = previous_1;
    param_139 = _e751;
    let _e752 = historyUV_u0028_vf3_u003b((&param_139));
    back = _e752;
    let _e753 = back;
    let _e754 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e753, 0f);
    pd = _e754.x;
    let _e756 = pd;
    if (_e756 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e760 = unnamed_1.reflectionMatrices[3i];
    let _e761 = previous_1;
    let _e762 = _e761.xy;
    let _e763 = pd;
    ph = (_e760 * vec4<f32>(_e762.x, _e762.y, _e763, 1f));
    let _e768 = thickness;
    let _e771 = unnamed.camera;
    let _e773 = hit_2;
    tolerance = max((0.5f * _e768), (0.02f * distance(_e771.xyz, _e773)));
    let _e777 = ph;
    let _e780 = ph[3u];
    let _e783 = hit_2;
    let _e785 = tolerance;
    if (distance((_e777.xyz / vec3(_e780)), _e783) > _e785) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e787 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e787));
    let _e790 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e790));
    let _e795 = back;
    let _e796 = size_4;
    let _e799 = limit_1;
    let _e801 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e795, (vec2(0.5f) / _e796), _e799), 0f);
    c_8 = _e801.xyz;
    let _e803 = (*roughness_2);
    let _e804 = (*roughness_2);
    let _e806 = hi_3;
    let _e809 = unnamed.camera;
    let _e811 = hit_2;
    spread = min((((_e803 * _e804) * _e806) / max(distance(_e809.xyz, _e811), 0.1f)), 0.05f);
    let _e816 = spread;
    let _e818 = size_4[1u];
    if ((_e816 * _e818) >= 1f) {
        let _e821 = spread;
        let _e823 = size_4[1u];
        let _e826 = size_4[0u];
        let _e828 = spread;
        o = vec2<f32>(((_e821 * _e823) / _e826), _e828);
        let _e830 = back;
        let _e831 = o;
        let _e833 = size_4;
        let _e836 = limit_1;
        let _e838 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e830 + _e831), (vec2(0.5f) / _e833), _e836), 0f);
        let _e840 = c_8;
        c_8 = (_e840 + _e838.xyz);
        let _e842 = back;
        let _e843 = o;
        let _e845 = size_4;
        let _e848 = limit_1;
        let _e850 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e842 - _e843), (vec2(0.5f) / _e845), _e848), 0f);
        let _e852 = c_8;
        c_8 = (_e852 + _e850.xyz);
        let _e854 = back;
        let _e856 = o[0u];
        let _e858 = o[1u];
        let _e862 = size_4;
        let _e865 = limit_1;
        let _e867 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e854 + vec2<f32>(_e856, -(_e858))), (vec2(0.5f) / _e862), _e865), 0f);
        let _e869 = c_8;
        c_8 = (_e869 + _e867.xyz);
        let _e871 = back;
        let _e873 = o[0u];
        let _e876 = o[1u];
        let _e879 = size_4;
        let _e882 = limit_1;
        let _e884 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e871 + vec2<f32>(-(_e873), _e876)), (vec2(0.5f) / _e879), _e882), 0f);
        let _e886 = c_8;
        c_8 = (_e886 + _e884.xyz);
        let _e888 = c_8;
        c_8 = (_e888 * 0.2f);
    }
    let _e891 = surfaceMode[1u];
    if (_e891 < 0.5f) {
        let _e893 = c_8;
        param_140 = _e893;
        let _e894 = srgbToLinear_u0028_vf3_u003b((&param_140));
        c_8 = _e894;
    }
    let _e897 = unnamed.sun[3u];
    let _e899 = c_8;
    c_8 = (_e899 / vec3(max(_e897, 0.000001f)));
    let _e902 = uv_6;
    let _e903 = uv_6;
    let _e907 = back;
    let _e908 = back;
    edge_2 = min(min(_e902, (vec2(1f) - _e903)), min(_e907, (vec2(1f) - _e908)));
    let _e913 = fade_1;
    let _e915 = edge_2[0u];
    let _e917 = edge_2[1u];
    confidence = (_e913 * smoothstep(0f, 0.06f, min(_e915, _e917)));
    let _e921 = hi_3;
    let _e922 = reach_2;
    let _e926 = confidence;
    confidence = (_e926 * (1f - smoothstep(0.75f, 1f, (_e921 / _e922))));
    let _e928 = c_8;
    let _e929 = max(_e928, vec3<f32>(0f, 0f, 0f));
    let _e930 = confidence;
    let _e932 = settings[0u];
    return vec4<f32>(_e929.x, _e929.y, _e929.z, (_e930 * _e932));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: f32;
    var baked: vec4<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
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
    var param_146: i32;
    var param_147: vec3<f32>;
    var scale: f32;
    var param_148: i32;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: f32;
    var param_153: vec2<f32>;
    var param_154: f32;
    var param_155: f32;
    var param_156: vec2<f32>;
    var param_157: vec3<f32>;
    var param_158: f32;
    var param_159: vec2<f32>;
    var param_160: f32;
    var param_161: vec2<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var param_164: vec2<f32>;
    var param_165: f32;
    var param_166: f32;
    var param_167: vec2<f32>;
    var param_168: vec3<f32>;
    var param_169: f32;
    var param_170: vec2<f32>;
    var param_171: f32;
    var param_172: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_173: vec2<f32>;
    var param_174: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_4: vec3<f32>;

    let _e474 = unnamed_1.localLights[0i][1u];
    intensity = _e474;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e475 = (*n_13);
    param_141 = _e475;
    let _e476 = (*v_7);
    param_142 = _e476;
    let _e477 = (*roughness_3);
    param_143 = _e477;
    let _e478 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_141), (&param_142), (&param_143));
    traced = _e478;
    let _e479 = screenOcclusion_u0028_();
    let _e480 = (*ao_1);
    (*ao_1) = (_e480 * _e479);
    let _e482 = (*n_13);
    param_144 = _e482;
    let _e483 = (*v_7);
    param_145 = _e483;
    let _e484 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    baked = _e484;
    let _e485 = intensity;
    if (_e485 < 0f) {
        let _e487 = baked;
        let _e490 = baked[3u];
        let _e493 = (*base_2);
        let _e495 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e487.xyz, vec3(_e490)) * _e493) * (1f - _e495));
        let _e499 = traced[3u];
        if (_e499 > 0f) {
            let _e501 = (*n_13);
            let _e502 = (*v_7);
            nv = clamp(dot(_e501, _e502), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e505 = (*roughness_3);
            let _e506 = c0_;
            let _e508 = c1_;
            q_15 = ((_e506 * _e505) + _e508);
            let _e511 = q_15[0u];
            let _e513 = q_15[0u];
            let _e515 = nv;
            let _e520 = q_15[0u];
            let _e523 = q_15[1u];
            a004_ = ((min((_e511 * _e513), exp2((-9.28f * _e515))) * _e520) + _e523);
            let _e525 = a004_;
            let _e527 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e525) + _e527.zw);
            let _e530 = traced;
            let _e533 = traced[3u];
            let _e535 = (*base_2);
            let _e536 = (*metallic_1);
            let _e540 = ab[0u];
            let _e543 = ab[1u];
            let _e547 = (*ao_1);
            (*reflection_1) = (((_e530.xyz * _e533) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e535, vec3(_e536)) * _e540) + vec3(_e543))) * _e547);
        }
        let _e549 = ambient;
        let _e550 = (*ao_1);
        let _e552 = (*reflection_1);
        return ((_e549 * _e550) + _e552);
    }
    let _e557 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e557, 1f);
    let _e559 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e559));
    let _e562 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e562).x) / 6f);
    let _e570 = unnamed_1.bakedLight[3i][3u];
    if (_e570 > 0f) {
        let _e575 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e575;
        let _e576 = textureDimensions(environmentMapTexture, 0i);
        let _e579 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e576)) / vec2(_e579));
    }
    let _e582 = (*v_7);
    let _e584 = (*n_13);
    r_2 = reflect(-(_e582), _e584);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e589 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e589);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e591 = i_6;
        if (_e591 < 4i) {
            let _e593 = i_6;
            let _e594 = probes;
            let _e596 = rest;
            if ((_e593 >= _e594) || (_e596 <= 0f)) {
                break;
            }
            let _e599 = i_6;
            param_146 = _e599;
            let _e600 = world_1;
            param_147 = _e600;
            let _e601 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_146), (&param_147));
            let _e602 = rest;
            w = min(_e601, _e602);
            let _e604 = w;
            if (_e604 <= 0f) {
                continue;
            }
            let _e606 = w;
            let _e607 = i_6;
            let _e613 = unnamed_1.reflectionData[(5i + (2i * _e607))][3u];
            scale = (_e606 * _e613);
            let _e615 = scale;
            let _e616 = i_6;
            param_148 = _e616;
            let _e617 = world_1;
            param_149 = _e617;
            let _e618 = r_2;
            param_150 = _e618;
            let _e619 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_148), (&param_149), (&param_150));
            param_151 = _e619;
            let _e620 = pitch_3;
            param_152 = _e620;
            let _e621 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_151), (&param_152));
            let _e622 = i_6;
            param_153 = _e621;
            param_154 = f32((_e622 + 1i));
            let _e625 = (*roughness_3);
            param_155 = _e625;
            let _e626 = grid_2;
            param_156 = _e626;
            let _e627 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_153), (&param_154), (&param_155), (&param_156));
            let _e629 = prefiltered;
            prefiltered = (_e629 + (_e627 * _e615));
            let _e631 = scale;
            let _e632 = (*n_13);
            param_157 = _e632;
            let _e633 = pitch_3;
            param_158 = _e633;
            let _e634 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_157), (&param_158));
            let _e635 = i_6;
            param_159 = _e634;
            param_160 = f32((_e635 + 1i));
            let _e638 = grid_2;
            param_161 = _e638;
            let _e639 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_159), (&param_160), (&param_161));
            let _e641 = irradianceOverPi;
            irradianceOverPi = (_e641 + (_e639 * _e631));
            let _e643 = w;
            let _e644 = rest;
            rest = (_e644 - _e643);
            continue;
        } else {
            break;
        }
        continuing {
            let _e646 = i_6;
            i_6 = (_e646 + 1i);
        }
    }
    let _e648 = rest;
    if (_e648 > 0f) {
        let _e650 = rest;
        let _e651 = intensity;
        let _e653 = r_2;
        param_162 = _e653;
        let _e654 = pitch_3;
        param_163 = _e654;
        let _e655 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_162), (&param_163));
        param_164 = _e655;
        param_165 = 0f;
        let _e656 = (*roughness_3);
        param_166 = _e656;
        let _e657 = grid_2;
        param_167 = _e657;
        let _e658 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_164), (&param_165), (&param_166), (&param_167));
        let _e660 = prefiltered;
        prefiltered = (_e660 + (_e658 * (_e650 * _e651)));
        let _e662 = rest;
        let _e663 = intensity;
        let _e665 = (*n_13);
        param_168 = _e665;
        let _e666 = pitch_3;
        param_169 = _e666;
        let _e667 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_168), (&param_169));
        param_170 = _e667;
        param_171 = 0f;
        let _e668 = grid_2;
        param_172 = _e668;
        let _e669 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_170), (&param_171), (&param_172));
        let _e671 = irradianceOverPi;
        irradianceOverPi = (_e671 + (_e669 * (_e662 * _e663)));
    }
    let _e674 = baked[3u];
    if (_e674 > 0f) {
        let _e676 = baked;
        let _e679 = irradianceOverPi;
        dark = min(1f, (dot(_e676.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e679, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e684 = dark;
        let _e686 = baked[3u];
        let _e688 = prefiltered;
        prefiltered = (_e688 * mix(1f, _e684, _e686));
        let _e690 = irradianceOverPi;
        let _e691 = baked;
        let _e694 = baked[3u];
        irradianceOverPi = mix(_e690, _e691.xyz, vec3(_e694));
    }
    let _e697 = prefiltered;
    let _e698 = traced;
    let _e701 = traced[3u];
    prefiltered = mix(_e697, _e698.xyz, vec3(_e701));
    let _e704 = (*n_13);
    let _e705 = (*v_7);
    let _e708 = (*roughness_3);
    param_173 = vec2<f32>(clamp(dot(_e704, _e705), 0f, 1f), _e708);
    let _e710 = pitch_3;
    param_174 = _e710;
    let _e711 = innerTile_u0028_vf2_u003b_f1_u003b((&param_173), (&param_174));
    lut = _e711;
    let _e712 = lut;
    let _e714 = grid_2;
    let _e716 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e712 + vec2<f32>(0f, 7f)) / _e714), 0f);
    ab_1 = _e716.xy;
    let _e718 = (*base_2);
    let _e719 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e718, vec3(_e719));
    let _e722 = f0_;
    let _e724 = ab_1[0u];
    let _e727 = ab_1[1u];
    f_4 = ((_e722 * _e724) + vec3(_e727));
    let _e730 = (*ao_1);
    let _e731 = prefiltered;
    let _e733 = f_4;
    (*reflection_1) = ((_e731 * _e730) * _e733);
    let _e735 = (*reflection_1);
    let _e736 = (*ao_1);
    let _e737 = irradianceOverPi;
    let _e739 = (*base_2);
    let _e741 = (*metallic_1);
    let _e744 = f_4;
    return (_e735 + ((((_e737 * _e736) * _e739) * (1f - _e741)) * (vec3(1f) - _e744)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e405 = (*index_2);
    let _e407 = (*index_2);
    let _e411 = textureLoad(localLightDataTexture, vec2<i32>((_e405 & 255i), (_e407 >> u32(8i))), 0i);
    return _e411;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_175: i32;
    var param_176: i32;
    var param_177: i32;
    var param_178: i32;

    let _e413 = unnamed_1.localLights[0i][0u];
    let _e416 = (*tile_1);
    at_5 = ((4i * i32(_e413)) + (4i * _e416));
    let _e419 = at_5;
    param_175 = _e419;
    let _e420 = lightTexel_u0028_i1_u003b((&param_175));
    let _e421 = at_5;
    param_176 = (_e421 + 1i);
    let _e423 = lightTexel_u0028_i1_u003b((&param_176));
    let _e424 = at_5;
    param_177 = (_e424 + 2i);
    let _e426 = lightTexel_u0028_i1_u003b((&param_177));
    let _e427 = at_5;
    param_178 = (_e427 + 3i);
    let _e429 = lightTexel_u0028_i1_u003b((&param_178));
    return mat4x4<f32>(vec4<f32>(_e420.x, _e420.y, _e420.z, _e420.w), vec4<f32>(_e423.x, _e423.y, _e423.z, _e423.w), vec4<f32>(_e426.x, _e426.y, _e426.z, _e426.w), vec4<f32>(_e429.x, _e429.y, _e429.z, _e429.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_31: i32;
    var param_181: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_182: i32;
    var p_13: vec3<f32>;
    var uv_7: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z_3: f32;
    var storedDepth: vec4<f32>;
    var lightEnters_2: bool;
    var m_1: mat4x4<f32>;
    var param_183: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_184: f32;
    var b_2: f32;
    var param_185: f32;
    var c_9: f32;
    var param_186: f32;
    var d_21: f32;
    var param_187: f32;
    var phi_3597_: bool;
    var phi_3608_: bool;

    let _e452 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e452));
    let _e456 = size_5[0u];
    tile_2 = vec2((_e456 / 6f));
    let _e459 = (*setting);
    slot = (i32(_e459) - 1i);
    let _e463 = size_5[1u];
    let _e465 = tile_2[1u];
    rows = i32(((_e463 / _e465) + 0.5f));
    let _e469 = (*distanceToLight);
    let _e472 = tile_2[0u];
    footprint = ((2f * _e469) / _e472);
    let _e474 = (*spot);
    if _e474 {
        let _e475 = (*outerCos);
        let _e476 = (*outerCos);
        let _e481 = (*outerCos);
        let _e485 = footprint;
        footprint = (_e485 * min(1f, (sqrt(max(0f, (1f - (_e475 * _e476)))) / max(0.001f, _e481))));
    }
    let _e487 = surfaceNormal_1;
    param_179 = _e487;
    param_180 = vec3<f32>(0f, 1f, 0f);
    let _e488 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
    normal = _e488;
    let _e489 = normal;
    let _e490 = (*l_3);
    nl = dot(_e489, _e490);
    let _e492 = nl;
    if (_e492 < 0f) {
        let _e494 = normal;
        normal = -(_e494);
    }
    let _e496 = world_1;
    let _e497 = shadowOffset;
    let _e499 = footprint;
    let _e500 = normal;
    let _e501 = nl;
    let _e502 = nl;
    let _e508 = (*l_3);
    receiver = ((_e496 + _e497) + (((_e500 * sqrt(max(0f, (1f - (_e501 * _e502))))) + (_e508 * 0.125f)) * _e499));
    let _e513 = (*spot);
    if _e513 {
        local_31 = 0i;
    } else {
        let _e514 = receiver;
        let _e515 = (*position);
        param_181 = (_e514 - _e515);
        let _e517 = pointFace_u0028_vf3_u003b((&param_181));
        local_31 = _e517;
    }
    let _e518 = local_31;
    face_3 = _e518;
    let _e519 = slot;
    let _e520 = rows;
    let _e522 = face_3;
    let _e524 = slot;
    let _e525 = rows;
    cell_2 = vec2<i32>(((_e519 / _e520) + _e522), (_e524 - (i32(floor((f32(_e524) / f32(_e525)))) * _e525)));
    let _e535 = cell_2[1u];
    let _e538 = cell_2[0u];
    param_182 = ((6i * _e535) + _e538);
    let _e540 = localShadowMatrix_u0028_i1_u003b((&param_182));
    let _e541 = receiver;
    clip_4 = (_e540 * vec4<f32>(_e541.x, _e541.y, _e541.z, 1f));
    let _e548 = clip_4[3u];
    if (_e548 <= 0f) {
        return 1f;
    }
    let _e550 = clip_4;
    let _e553 = clip_4[3u];
    p_13 = (_e550.xyz / vec3(_e553));
    let _e557 = p_13[2u];
    let _e558 = (_e557 < 0f);
    phi_3597_ = _e558;
    if !(_e558) {
        let _e561 = p_13[2u];
        phi_3597_ = (_e561 > 1f);
    }
    let _e564 = phi_3597_;
    phi_3608_ = _e564;
    if !(_e564) {
        let _e566 = p_13;
        phi_3608_ = any((abs(_e566.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e572 = phi_3608_;
    if _e572 {
        return 1f;
    }
    let _e573 = p_13;
    uv_7 = ((_e573.xy * 0.5f) + vec2(0.5f));
    let _e579 = uv_7[1u];
    uv_7[1u] = (1f - _e579);
    let _e582 = uv_7;
    let _e583 = tile_2;
    texel_2 = ((_e582 * _e583) - vec2(0.5f));
    let _e587 = texel_2;
    first_1 = (floor(_e587) + vec2(0.5f));
    let _e591 = tile_2;
    let _e592 = cell_2;
    origin_2 = (_e591 * vec2<f32>(_e592));
    let _e595 = origin_2;
    let _e596 = first_1;
    let _e597 = tile_2;
    let _e602 = size_5;
    lo_4 = ((_e595 + clamp(_e596, vec2<f32>(0.5f, 0.5f), (_e597 - vec2(0.5f)))) / _e602);
    let _e604 = origin_2;
    let _e605 = first_1;
    let _e608 = tile_2;
    let _e613 = size_5;
    hi_4 = ((_e604 + clamp((_e605 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e608 - vec2(0.5f)))) / _e613);
    let _e615 = texel_2;
    f_5 = fract(_e615);
    let _e618 = p_13[2u];
    z_3 = (_e618 - 0.0000005f);
    let _e620 = lo_4;
    let _e621 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e620, 0f);
    let _e624 = hi_4[0u];
    let _e626 = lo_4[1u];
    let _e628 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e624, _e626), 0f);
    let _e631 = lo_4[0u];
    let _e633 = hi_4[1u];
    let _e635 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e631, _e633), 0f);
    let _e637 = hi_4;
    let _e638 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e637, 0f);
    storedDepth = vec4<f32>(_e621.x, _e628.x, _e635.x, _e638.x);
    let _e641 = entersSurface_u0028_();
    lightEnters_2 = _e641;
    let _e642 = lightEnters_2;
    if _e642 {
        let _e644 = cell_2[1u];
        let _e647 = cell_2[0u];
        param_183 = ((6i * _e644) + _e647);
        let _e649 = localShadowMatrix_u0028_i1_u003b((&param_183));
        m_1 = _e649;
        let _e652 = m_1[0][2u];
        let _e655 = m_1[1][2u];
        let _e658 = m_1[2][2u];
        alongZ = vec3<f32>(_e652, _e655, _e658);
        let _e662 = m_1[0][3u];
        let _e665 = m_1[1][3u];
        let _e668 = m_1[2][3u];
        alongW = vec3<f32>(_e662, _e665, _e668);
        let _e670 = alongZ;
        let _e671 = alongW;
        let _e673 = alongW;
        let _e674 = alongW;
        slope_1 = (dot(_e670, _e671) / dot(_e673, _e674));
        let _e679 = m_1[3][2u];
        let _e680 = slope_1;
        let _e683 = m_1[3][3u];
        start_2 = (_e679 - (_e680 * _e683));
        let _e687 = clip_4[3u];
        let _e688 = start_2;
        let _e689 = storedDepth;
        let _e690 = slope_1;
        gap_4 = (vec4(_e687) - (vec4(_e688) / min((_e689 - vec4(_e690)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e699 = gap_4[0u];
        param_184 = _e699;
        let _e700 = pastOccluder_u0028_f1_u003b((&param_184));
        a_4 = _e700;
        let _e702 = gap_4[1u];
        param_185 = _e702;
        let _e703 = pastOccluder_u0028_f1_u003b((&param_185));
        b_2 = _e703;
        let _e705 = gap_4[2u];
        param_186 = _e705;
        let _e706 = pastOccluder_u0028_f1_u003b((&param_186));
        c_9 = _e706;
        let _e708 = gap_4[3u];
        param_187 = _e708;
        let _e709 = pastOccluder_u0028_f1_u003b((&param_187));
        d_21 = _e709;
    } else {
        let _e710 = z_3;
        let _e712 = storedDepth[0u];
        a_4 = step(_e710, _e712);
        let _e714 = z_3;
        let _e716 = storedDepth[1u];
        b_2 = step(_e714, _e716);
        let _e718 = z_3;
        let _e720 = storedDepth[2u];
        c_9 = step(_e718, _e720);
        let _e722 = z_3;
        let _e724 = storedDepth[3u];
        d_21 = step(_e722, _e724);
    }
    let _e726 = a_4;
    let _e727 = b_2;
    let _e729 = f_5[0u];
    let _e731 = c_9;
    let _e732 = d_21;
    let _e734 = f_5[0u];
    let _e737 = f_5[1u];
    let _e739 = (*setting);
    return mix(mix(mix(_e726, _e727, _e729), mix(_e731, _e732, _e734), _e737), 1f, fract(_e739));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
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
    var local_32: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e428 = (*v_8);
    let _e429 = (*l_4);
    param_188 = (_e428 + _e429);
    let _e431 = (*n_14);
    param_189 = _e431;
    let _e432 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_188), (&param_189));
    h_3 = _e432;
    let _e433 = (*n_14);
    let _e434 = (*l_4);
    nl_1 = clamp(dot(_e433, _e434), 0f, 1f);
    let _e437 = (*n_14);
    let _e438 = (*v_8);
    nv_1 = clamp(dot(_e437, _e438), 0f, 1f);
    let _e441 = (*n_14);
    let _e442 = h_3;
    nh = clamp(dot(_e441, _e442), 0f, 1f);
    let _e445 = (*v_8);
    let _e446 = h_3;
    vh = clamp(dot(_e445, _e446), 0f, 1f);
    let _e449 = (*roughness_4);
    let _e450 = (*roughness_4);
    alpha = (_e449 * _e450);
    let _e452 = alpha;
    let _e453 = alpha;
    a2_ = (_e452 * _e453);
    let _e455 = nh;
    let _e456 = nh;
    let _e459 = a2_;
    let _e460 = nh;
    let _e462 = nh;
    f_6 = ((1f - (_e455 * _e456)) + ((_e459 * _e460) * _e462));
    let _e465 = a2_;
    let _e466 = f_6;
    let _e468 = f_6;
    distribution = (_e465 / ((3.1415927f * _e466) * _e468));
    let _e471 = nl_1;
    let _e472 = nv_1;
    let _e473 = nv_1;
    let _e475 = a2_;
    let _e478 = a2_;
    let _e482 = nv_1;
    let _e483 = nl_1;
    let _e484 = nl_1;
    let _e486 = a2_;
    let _e489 = a2_;
    smith = ((_e471 * sqrt((((_e472 * _e473) * (1f - _e475)) + _e478))) + (_e482 * sqrt((((_e483 * _e484) * (1f - _e486)) + _e489))));
    let _e494 = smith;
    if (_e494 > 0f) {
        let _e496 = (*highlight);
        let _e497 = distribution;
        let _e499 = smith;
        local_32 = ((_e496 * _e497) * (0.5f / _e499));
    } else {
        local_32 = 0f;
    }
    let _e502 = local_32;
    specular = _e502;
    let _e503 = vh;
    schlick = pow((1f - _e503), 5f);
    let _e506 = (*base_3);
    let _e509 = specular;
    let _e511 = schlick;
    dielectric = mix((_e506 / vec3(3.1415927f)), vec3(_e509), vec3((0.04f + (0.96f * _e511))));
    let _e516 = (*base_3);
    let _e517 = schlick;
    let _e520 = specular;
    metal = (mix(_e516, vec3<f32>(1f, 1f, 1f), vec3(_e517)) * _e520);
    let _e522 = nl_1;
    let _e524 = dielectric;
    let _e525 = metal;
    let _e526 = (*metallic_2);
    return (mix(_e524, _e525, vec3(_e526)) * (3.1415927f * _e522));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e408 = (*scatter)[0u];
    let _e410 = (*scatter)[1u];
    let _e412 = (*scatter)[2u];
    mostScatter = max(_e408, max(_e410, _e412));
    let _e415 = (*shadow_1);
    let _e418 = mostScatter;
    let _e419 = (*scatter);
    return pow(vec3(max(_e415, 0.00001f)), clamp((vec3(_e418) / max(_e419, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_192: vec3<f32>;
    var param_193: f32;
    var param_194: f32;
    var param_195: f32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;

    let _e426 = (*v_9);
    let _e427 = (*l_5);
    param_190 = (_e426 + _e427);
    let _e429 = (*n_15);
    param_191 = _e429;
    let _e430 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    h_4 = _e430;
    let _e431 = (*n_15);
    let _e432 = (*l_5);
    let _e435 = (*smoothNormal);
    let _e436 = (*l_5);
    let _e439 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e431, _e432)), vec3(dot(_e435, _e436)), min((_e439 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e443 = facing_1;
    let _e444 = (*scatter_1);
    let _e446 = (*scatter_1);
    wrapLight = clamp(((_e443 + _e444) / (vec3(1f) + _e446)), vec3(0f), vec3(1f));
    let _e453 = wrapLight;
    let _e455 = (*scatter_1);
    let _e459 = (*scatter_1);
    let _e463 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e453, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e455)) * (vec3(2f) + _e459)) / (vec3(2f) + (_e463 * 2f)));
    let _e468 = (*v_9);
    let _e469 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e468, _e469), 0f, 1f)), 5f)));
    let _e476 = (*base_4);
    let _e477 = fresnel;
    let _e480 = wrapDiffuse;
    param_192 = vec3<f32>(0f, 0f, 0f);
    param_193 = 0f;
    let _e482 = (*roughness_5);
    param_194 = _e482;
    let _e483 = (*highlight_1);
    param_195 = _e483;
    let _e484 = (*n_15);
    param_196 = _e484;
    let _e485 = (*v_9);
    param_197 = _e485;
    let _e486 = (*l_5);
    param_198 = _e486;
    let _e487 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
    return (((_e476 * (1f - _e477)) * _e480) + _e487);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e406 = (*width_1);
    let _e408 = (*offset_13);
    let _e410 = (*offset_13);
    let _e412 = (*width_1);
    let _e413 = (*width_1);
    return ((0.3989423f / _e406) * exp((((-0.5f * _e408) * _e410) / (_e412 * _e413))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, t_4: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var param_199: f32;
    var param_200: f32;
    var bentIndex: f32;
    var h_5: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_201: f32;
    var param_202: f32;
    var edge_3: f32;
    var param_203: f32;
    var param_204: f32;
    var facing_2: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e440 = (*t_4);
    let _e441 = (*l_6);
    sinL = clamp(dot(_e440, _e441), -1f, 1f);
    let _e444 = (*t_4);
    let _e445 = (*v_10);
    sinV = clamp(dot(_e444, _e445), -1f, 1f);
    let _e448 = sinV;
    let _e450 = sinL;
    cosD = cos((0.5f * abs((asin(_e448) - asin(_e450)))));
    let _e456 = (*l_6);
    let _e457 = sinL;
    let _e458 = (*t_4);
    lAcross = (_e456 - (_e458 * _e457));
    let _e461 = (*v_10);
    let _e462 = sinV;
    let _e463 = (*t_4);
    vAcross = (_e461 - (_e463 * _e462));
    let _e466 = lAcross;
    let _e467 = vAcross;
    let _e469 = lAcross;
    let _e470 = lAcross;
    let _e472 = vAcross;
    let _e473 = vAcross;
    cosPhi = (dot(_e466, _e467) * inverseSqrt(((dot(_e469, _e470) * dot(_e472, _e473)) + 0.000001f)));
    let _e479 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e479)), 0f, 1f));
    let _e484 = (*roughness_6);
    let _e485 = (*roughness_6);
    width_2 = max((_e484 * _e485), 0.03f);
    let _e490 = unnamed.drawFiber[1u];
    scaleLean = _e490;
    let _e491 = sinL;
    let _e492 = sinV;
    sinSum = (_e491 + _e492);
    let _e494 = (*v_10);
    let _e495 = (*l_6);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e494, _e495))), 0f, 1f))), 5f);
    let _e503 = (*base_5);
    hairPigment = clamp(_e503, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e505 = (*highlight_2);
    let _e506 = sinSum;
    let _e507 = scaleLean;
    let _e510 = width_2;
    param_199 = _e510;
    param_200 = (_e506 + (2f * _e507));
    let _e511 = strandLobe_u0028_f1_u003b_f1_u003b((&param_199), (&param_200));
    let _e514 = cosHalf;
    let _e516 = grazeWeight;
    light_7 = vec3(((((_e505 * _e511) * 0.25f) * _e514) * (0.0465f + (0.9535f * _e516))));
    let _e521 = cosD;
    let _e523 = cosD;
    bentIndex = ((1.19f / _e521) + (0.36f * _e523));
    let _e526 = cosPhi;
    let _e529 = bentIndex;
    let _e532 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e526)) / _e529)) * _e532);
    let _e534 = cosD;
    let _e535 = h_5;
    let _e536 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e534 * sqrt(clamp((1f - (_e535 * _e536)), 0f, 1f)))), 5f))));
    let _e547 = hairPigment;
    let _e548 = h_5;
    let _e549 = h_5;
    let _e551 = bentIndex;
    let _e552 = bentIndex;
    let _e559 = cosD;
    passOnce = pow(_e547, vec3(((0.5f * sqrt(clamp((1f - ((_e548 * _e549) / (_e551 * _e552))), 0f, 1f))) / _e559)));
    let _e565 = unnamed.drawFiber[0u];
    let _e566 = width_2;
    let _e568 = sinSum;
    let _e569 = scaleLean;
    param_201 = (0.5f * _e566);
    param_202 = (_e568 - _e569);
    let _e571 = strandLobe_u0028_f1_u003b_f1_u003b((&param_201), (&param_202));
    let _e573 = cosPhi;
    let _e578 = passIn;
    let _e580 = passIn;
    let _e582 = passOnce;
    let _e584 = light_7;
    light_7 = (_e584 + (_e582 * ((((_e565 * _e571) * exp(((-3.65f * _e573) - 3.98f))) * _e578) * _e580)));
    let _e586 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e586)), 5f))));
    let _e593 = (*highlight_2);
    let _e594 = width_2;
    let _e596 = sinSum;
    let _e597 = scaleLean;
    param_203 = (2f * _e594);
    param_204 = (_e596 - (4f * _e597));
    let _e600 = strandLobe_u0028_f1_u003b_f1_u003b((&param_203), (&param_204));
    let _e602 = cosPhi;
    let _e607 = edge_3;
    let _e609 = edge_3;
    let _e611 = edge_3;
    let _e614 = hairPigment;
    let _e615 = cosD;
    let _e620 = light_7;
    light_7 = (_e620 + (pow(_e614, vec3((0.8f / _e615))) * (((((_e593 * _e600) * exp(((17f * _e602) - 16.78f))) * _e607) * _e609) * (1f - _e611))));
    let _e622 = vAcross;
    param_205 = _e622;
    let _e623 = (*v_10);
    param_206 = _e623;
    let _e624 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_205), (&param_206));
    facing_2 = _e624;
    let _e625 = facing_2;
    let _e626 = (*l_6);
    wrapLight_1 = clamp(((dot(_e625, _e626) + 1f) * 0.25f), 0f, 1f);
    let _e631 = hairPigment;
    pigmentLuma = max(dot(_e631, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e634 = hairPigment;
    let _e636 = wrapLight_1;
    let _e640 = hairPigment;
    let _e641 = pigmentLuma;
    let _e644 = (*shadow_2);
    let _e649 = light_7;
    light_7 = (_e649 + (((sqrt(_e634) * _e636) / vec3(3.1415927f)) * pow((_e640 / vec3(_e641)), vec3((1f - _e644)))));
    let _e651 = light_7;
    return (max(_e651, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_207: vec2<f32>;
    var center_2: vec2<f32>;
    var param_208: vec2<f32>;
    var age: f32;
    var d_22: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_33: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e420 = layer_6;
        if (_e420 < 2i) {
            let _e422 = (*xz_1);
            let _e424 = layer_6;
            let _e427 = layer_6;
            p_14 = ((_e422 * 3.1f) + vec2<f32>((f32(_e424) * 17.3f), (f32(_e427) * 7.9f)));
            let _e432 = p_14;
            cell_3 = floor(_e432);
            let _e434 = cell_3;
            let _e435 = layer_6;
            param_207 = (_e434 + vec2((f32(_e435) * 31f)));
            let _e440 = hash21_u0028_vf2_u003b((&param_207));
            seed = _e440;
            let _e441 = cell_3;
            let _e444 = seed;
            let _e445 = cell_3;
            param_208 = (_e445 + vec2(5.7f));
            let _e448 = hash21_u0028_vf2_u003b((&param_208));
            center_2 = ((_e441 + vec2(0.25f)) + (vec2<f32>(_e444, _e448) * 0.5f));
            let _e452 = (*time_2);
            let _e454 = seed;
            age = fract(((_e452 * 1.1f) + (_e454 * 7.3f)));
            let _e458 = p_14;
            let _e459 = center_2;
            d_22 = (_e458 - _e459);
            let _e461 = d_22;
            r_3 = length(_e461);
            let _e463 = r_3;
            let _e464 = age;
            ring = (_e463 - (_e464 * 0.45f));
            let _e467 = ring;
            let _e470 = ring;
            let _e472 = ring;
            let _e477 = age;
            wave = ((sin((_e467 * 42f)) * exp(((-(_e470) * _e472) * 160f))) * (1f - _e477));
            let _e480 = r_3;
            if (_e480 > 0.0001f) {
                let _e482 = d_22;
                let _e483 = r_3;
                let _e486 = wave;
                local_33 = ((_e482 / vec2(_e483)) * _e486);
            } else {
                local_33 = vec2<f32>(0f, 0f);
            }
            let _e488 = local_33;
            let _e489 = slope_2;
            slope_2 = (_e489 + _e488);
            continue;
        } else {
            break;
        }
        continuing {
            let _e491 = layer_6;
            layer_6 = (_e491 + 1i);
        }
    }
    let _e493 = slope_2;
    return (_e493 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_6: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_7: ptr<function, f32>, ao_2: ptr<function, f32>, n_16: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_209: vec3<f32>;
    var cover_3: f32;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: i32;
    var wet: f32;
    var snow: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_216: vec2<f32>;
    var param_217: vec2<f32>;
    var param_218: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_34: vec2<f32>;
    var param_219: vec2<f32>;
    var param_220: f32;
    var level: f32;
    var lying: f32;
    var param_221: vec2<f32>;

    let _e438 = world_1;
    param_209 = _e438;
    let _e439 = shelterCover_u0028_vf3_u003b((&param_209));
    boxes = _e439;
    let _e440 = boxes;
    let _e441 = world_1;
    param_210 = _e441;
    let _e442 = (*geometric);
    param_211 = _e442;
    param_212 = 0i;
    let _e443 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_210), (&param_211), (&param_212));
    cover_3 = max(_e440, _e443);
    let _e448 = unnamed_1.weatherData[0i][0u];
    let _e452 = unnamed_1.weatherData[1i][0u];
    let _e453 = cover_3;
    wet = mix(_e448, _e452, _e453);
    snow = 0f;
    let _e458 = unnamed_1.weatherData[0i][2u];
    let _e462 = unnamed_1.weatherData[1i][1u];
    if ((_e458 + _e462) > 0f) {
        let _e468 = unnamed_1.weatherData[0i][2u];
        let _e472 = unnamed_1.weatherData[1i][1u];
        let _e473 = boxes;
        let _e474 = world_1;
        param_213 = _e474;
        let _e475 = (*geometric);
        param_214 = _e475;
        param_215 = 1i;
        let _e476 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_213), (&param_214), (&param_215));
        snow = mix(_e468, _e472, max(_e473, _e476));
    }
    let _e482 = unnamed_1.weatherData[0i][1u];
    let _e483 = cover_3;
    puddles = (_e482 * (1f - _e483));
    let _e489 = unnamed_1.weatherData[20i][3u];
    let _e490 = cover_3;
    rings = (_e489 * (1f - _e490));
    let _e494 = (*geometric)[1u];
    up_1 = clamp(_e494, 0f, 1f);
    let _e496 = world_1;
    let _e501 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e496.xz / vec2(max(_e501, 0.001f)));
    let _e505 = xz_2;
    param_216 = _e505;
    let _e506 = noise2_u0028_vf2_u003b((&param_216));
    let _e508 = xz_2;
    param_217 = ((_e508 * 2.7f) + vec2(3.1f));
    let _e512 = noise2_u0028_vf2_u003b((&param_217));
    let _e515 = xz_2;
    param_218 = ((_e515 * 7.3f) + vec2(1.7f));
    let _e519 = noise2_u0028_vf2_u003b((&param_218));
    pattern = (((0.62f * _e506) + (0.26f * _e512)) + (0.12f * _e519));
    let _e522 = wet;
    if (_e522 > 0f) {
        let _e524 = wet;
        let _e525 = up_1;
        let _e529 = pattern;
        w_1 = ((_e524 * (0.45f + (0.55f * _e525))) * (0.85f + (0.3f * _e529)));
        let _e533 = w_1;
        w_1 = clamp(_e533, 0f, 1f);
        let _e535 = w_1;
        let _e537 = (*metallic_3);
        let _e541 = (*base_6);
        (*base_6) = (_e541 * (1f - ((0.5f * _e535) * (1f - _e537))));
        let _e543 = (*roughness_7);
        let _e544 = (*roughness_7);
        let _e546 = w_1;
        (*roughness_7) = mix(_e543, min(_e544, 0.12f), _e546);
    }
    let _e548 = puddles;
    let _e550 = up_1;
    if ((_e548 > 0f) && (_e550 > 0.9f)) {
        let _e553 = puddles;
        let _e556 = puddles;
        let _e559 = pattern;
        let _e562 = up_1;
        water = (smoothstep(((1f - _e553) - 0.04f), ((1f - _e556) + 0.04f), (1f - _e559)) * smoothstep(0.9f, 0.97f, _e562));
        let _e565 = water;
        let _e567 = (*metallic_3);
        let _e571 = (*base_6);
        (*base_6) = (_e571 * (1f - ((0.35f * _e565) * (1f - _e567))));
        let _e573 = (*metallic_3);
        let _e574 = water;
        (*metallic_3) = mix(_e573, 0f, _e574);
        let _e576 = (*roughness_7);
        let _e577 = water;
        (*roughness_7) = mix(_e576, 0.02f, _e577);
        let _e579 = (*ao_2);
        let _e580 = water;
        (*ao_2) = mix(_e579, 1f, _e580);
        let _e582 = rings;
        if (_e582 > 0f) {
            let _e584 = rings;
            let _e585 = world_1;
            param_219 = _e585.xz;
            let _e589 = unnamed.camera[3u];
            param_220 = _e589;
            let _e590 = ripples_u0028_vf2_u003b_f1_u003b((&param_219), (&param_220));
            local_34 = (_e590 * _e584);
        } else {
            local_34 = vec2<f32>(0f, 0f);
        }
        let _e592 = local_34;
        slope_3 = _e592;
        let _e593 = (*n_16);
        let _e595 = slope_3[0u];
        let _e598 = slope_3[1u];
        let _e602 = water;
        (*n_16) = normalize(mix(_e593, normalize(vec3<f32>(-(_e595), 1f, -(_e598))), vec3(_e602)));
    }
    let _e606 = snow;
    if (_e606 > 0f) {
        let _e608 = up_1;
        level = smoothstep(0.35f, 0.8f, _e608);
        let _e610 = level;
        let _e611 = snow;
        let _e614 = snow;
        let _e617 = pattern;
        let _e620 = world_1;
        param_221 = (_e620.xz * 9.1f);
        let _e623 = noise2_u0028_vf2_u003b((&param_221));
        lying = (_e610 * smoothstep(((1f - _e611) - 0.1f), ((1f - _e614) + 0.1f), ((1f - (0.5f * _e617)) - (0.5f * _e623))));
        let _e628 = lying;
        snowCover = _e628;
        let _e629 = (*base_6);
        let _e630 = lying;
        (*base_6) = mix(_e629, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e630));
        let _e633 = (*metallic_3);
        let _e634 = lying;
        (*metallic_3) = mix(_e633, 0f, _e634);
        let _e636 = (*roughness_7);
        let _e637 = lying;
        (*roughness_7) = mix(_e636, 0.7f, _e637);
        let _e639 = (*ao_2);
        let _e640 = lying;
        (*ao_2) = mix(_e639, 1f, _e640);
        let _e642 = (*n_16);
        let _e643 = (*geometric);
        let _e644 = lying;
        (*n_16) = normalize(mix(_e642, _e643, vec3(_e644)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;

    let _e411 = coord_1;
    let _e412 = dpdx(_e411);
    uvX = _e412;
    let _e413 = coord_1;
    let _e414 = dpdy(_e413);
    uvY = _e414;
    let _e416 = uvX[0u];
    let _e418 = uvY[1u];
    let _e421 = uvX[1u];
    let _e423 = uvY[0u];
    det_1 = ((_e416 * _e418) - (_e421 * _e423));
    let _e426 = (*dpdy_4);
    let _e428 = uvX[0u];
    let _e430 = (*dpdx_4);
    let _e432 = uvY[0u];
    let _e435 = det_1;
    param_222 = (((_e426 * _e428) - (_e430 * _e432)) * select(1f, -1f, (_e435 < 0f)));
    param_223 = vec3<f32>(0f, 1f, 0f);
    let _e439 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_222), (&param_223));
    return _e439;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_17: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_35: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;

    let _e419 = world_1;
    let _e420 = dpdx(_e419);
    dx = _e420;
    let _e421 = world_1;
    let _e422 = dpdy(_e421);
    dy = _e422;
    let _e423 = coord_1;
    let _e424 = dpdx(_e423);
    uvX_1 = _e424;
    let _e425 = coord_1;
    let _e426 = dpdy(_e425);
    uvY_1 = _e426;
    let _e428 = uvX_1[0u];
    let _e430 = uvY_1[1u];
    let _e433 = uvX_1[1u];
    let _e435 = uvY_1[0u];
    det_2 = ((_e428 * _e430) - (_e433 * _e435));
    let _e438 = det_2;
    let _e439 = det_2;
    let _e441 = uvX_1;
    let _e442 = uvX_1;
    let _e445 = uvY_1;
    let _e446 = uvY_1;
    if ((_e438 * _e439) <= ((0.0000000001f * dot(_e441, _e442)) * dot(_e445, _e446))) {
        let _e450 = (*n_17);
        return _e450;
    }
    let _e451 = dx;
    let _e453 = uvY_1[1u];
    let _e455 = dy;
    let _e457 = uvX_1[1u];
    let _e460 = det_2;
    du = (((_e451 * _e453) - (_e455 * _e457)) * sign(_e460));
    let _e463 = dy;
    let _e465 = uvX_1[0u];
    let _e467 = dx;
    let _e469 = uvY_1[0u];
    let _e472 = det_2;
    dv = (((_e463 * _e465) - (_e467 * _e469)) * sign(_e472));
    let _e475 = du;
    let _e476 = (*n_17);
    let _e477 = (*n_17);
    let _e478 = du;
    tangent = (_e475 - (_e476 * dot(_e477, _e478)));
    let _e482 = tangent;
    let _e483 = tangent;
    let _e485 = du;
    let _e486 = du;
    if (dot(_e482, _e483) <= (0.0000000001f * dot(_e485, _e486))) {
        let _e490 = (*n_17);
        return _e490;
    }
    let _e491 = tangent;
    tangent = normalize(_e491);
    let _e493 = (*n_17);
    let _e494 = tangent;
    bitangent = cross(_e493, _e494);
    let _e496 = bitangent;
    let _e497 = dv;
    handedness = dot(_e496, _e497);
    let _e499 = handedness;
    let _e500 = handedness;
    let _e502 = dv;
    let _e503 = dv;
    if ((_e499 * _e500) <= (0.0000000001f * dot(_e502, _e503))) {
        let _e507 = (*n_17);
        return _e507;
    }
    let _e508 = (*sampleRGB);
    local_35 = ((_e508 * 2f) - vec3(1f));
    let _e514 = unnamed.emissionNormal[3u];
    let _e515 = local_35;
    let _e517 = (_e515.xy * _e514);
    local_35[0u] = _e517.x;
    local_35[1u] = _e517.y;
    let _e522 = tangent;
    let _e524 = local_35[0u];
    let _e526 = bitangent;
    let _e527 = handedness;
    let _e531 = local_35[1u];
    let _e534 = (*n_17);
    let _e536 = local_35[2u];
    param_224 = (((_e522 * _e524) + ((_e526 * sign(_e527)) * _e531)) + (_e534 * _e536));
    let _e539 = (*n_17);
    param_225 = _e539;
    let _e540 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_224), (&param_225));
    return _e540;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_7: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_18: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_8: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_36: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_4: f32;
    var roughness_8: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: f32;
    var param_240: f32;
    var param_241: f32;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_11: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var l_7: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var local_37: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var local_38: f32;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec2<f32>;
    var param_260: f32;
    var param_261: vec3<f32>;
    var param_262: f32;
    var param_263: f32;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: f32;
    var param_268: vec3<f32>;
    var param_269: f32;
    var param_270: f32;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: f32;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: f32;
    var param_280: f32;
    var param_281: f32;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_39: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_285: i32;
    var entry: vec2<f32>;
    var local_40: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_286: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_287: i32;
    var intensity_1: vec4<f32>;
    var param_288: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_289: i32;
    var settings_1: vec4<f32>;
    var param_290: i32;
    var angle: f32;
    var seen_1: f32;
    var param_291: f32;
    var param_292: bool;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: f32;
    var reflected: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: f32;
    var param_299: f32;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: vec3<f32>;
    var param_305: f32;
    var param_306: f32;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: f32;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: f32;
    var param_316: f32;
    var param_317: f32;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_41: f32;
    var reflection_2: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var param_323: f32;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: f32;
    var param_330: f32;
    var param_331: f32;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: f32;
    var param_337: f32;
    var param_338: vec3<f32>;
    var view_1: i32;
    var param_339: i32;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var radiance: vec3<f32>;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var phi_7011_: bool;
    var phi_7067_: bool;
    var phi_7172_: bool;
    var phi_7180_: bool;
    var phi_7192_: bool;
    var phi_7207_: bool;

    let _e601 = unnamed.baseFactor;
    let _e602 = albedo_1;
    base_7 = (_e601 * _e602);
    let _e605 = unnamed.emissionNormal;
    emission = _e605.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e607 = surfaceNormal_1;
    param_226 = _e607;
    param_227 = vec3<f32>(0f, 1f, 0f);
    let _e608 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_226), (&param_227));
    n_18 = _e608;
    let _e609 = world_1;
    let _e610 = dpdx(_e609);
    dpdx_5 = _e610;
    let _e611 = world_1;
    let _e612 = dpdy(_e611);
    dpdy_5 = _e612;
    let _e614 = gl_FragCoord_1[2u];
    let _e615 = dpdx(_e614);
    let _e617 = gl_FragCoord_1[2u];
    let _e618 = dpdy(_e617);
    depthSlope_2 = vec2<f32>(_e615, _e618);
    let _e621 = metalRoughOcclusion[3u];
    if (_e621 > 0.5f) {
        let _e623 = mapRegion;
        tile_3 = (_e623.zw * 0.5f);
        let _e626 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e626)));
        let _e631 = mapRegion;
        let _e633 = coord_1;
        let _e634 = tile_3;
        let _e636 = edge_4;
        let _e637 = edge_4;
        let _e638 = tile_3;
        let _e639 = edge_4;
        uv_8 = (_e631.xy + clamp((_e633 * _e634), _e636, max(_e637, (_e638 - _e639))));
        let _e644 = uv_8;
        let _e645 = textureSample(atlasTexture, atlasSampler, _e644);
        colorMap = _e645;
        let _e646 = colorMap;
        param_228 = _e646.xyz;
        let _e648 = srgbToLinear_u0028_vf3_u003b((&param_228));
        let _e650 = colorMap[3u];
        let _e655 = base_7;
        base_7 = (_e655 * vec4<f32>(_e648.x, _e648.y, _e648.z, _e650));
        let _e657 = uv_8;
        let _e659 = tile_3[0u];
        let _e662 = textureSample(atlasTexture, atlasSampler, (_e657 + vec2<f32>(_e659, 0f)));
        let _e663 = n_18;
        param_229 = _e663;
        param_230 = _e662.xyz;
        let _e665 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_229), (&param_230));
        n_18 = _e665;
        let _e666 = uv_8;
        let _e668 = tile_3[1u];
        let _e671 = textureSample(atlasTexture, atlasSampler, (_e666 + vec2<f32>(0f, _e668)));
        orm = _e671.xyz;
        let _e673 = uv_8;
        let _e674 = tile_3;
        let _e676 = textureSample(atlasTexture, atlasSampler, (_e673 + _e674));
        param_231 = _e676.xyz;
        let _e678 = srgbToLinear_u0028_vf3_u003b((&param_231));
        let _e679 = emission;
        emission = (_e679 * _e678);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e683 = unnamed.drawFiber[3u];
    isStrand = (_e683 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e685 = isStrand;
    if _e685 {
        let _e688 = unnamed.drawFiber[3u];
        if (_e688 > 1.5f) {
            let _e690 = surfaceNormal_1;
            param_232 = _e690;
            param_233 = vec3<f32>(0f, 1f, 0f);
            let _e691 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_232), (&param_233));
            local_36 = _e691;
        } else {
            let _e692 = dpdx_5;
            param_234 = _e692;
            let _e693 = dpdy_5;
            param_235 = _e693;
            let _e694 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_234), (&param_235));
            local_36 = _e694;
        }
        let _e695 = local_36;
        strand = _e695;
    }
    let _e697 = unnamed.drawScatter;
    scatter_2 = _e697.xyz;
    let _e700 = metalRoughOcclusion[0u];
    let _e702 = orm[2u];
    metallic_4 = clamp((_e700 * _e702), 0f, 1f);
    let _e706 = metalRoughOcclusion[1u];
    let _e708 = orm[1u];
    roughness_8 = clamp((_e706 * _e708), 0.045f, 1f);
    let _e712 = orm[0u];
    let _e714 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e712, _e714);
    let _e717 = unnamed.drawThin;
    thin = _e717.xyz;
    let _e722 = unnamed_1.weatherData[1i][3u];
    let _e723 = (_e722 > 0f);
    phi_7011_ = _e723;
    if !(_e723) {
        let _e727 = unnamed_1.weatherData[0i];
        let _e730 = unnamed_1.weatherData[0i];
        let _e735 = unnamed_1.weatherData[1i][0u];
        let _e740 = unnamed_1.weatherData[1i][1u];
        phi_7011_ = (((dot(_e727, _e730) + _e735) + _e740) > 0f);
    }
    let _e744 = phi_7011_;
    weather = _e744;
    if NO_WEATHER {
        weather = false;
    }
    let _e745 = weather;
    if _e745 {
        let _e746 = base_7;
        b_3 = _e746.xyz;
        let _e748 = surfaceNormal_1;
        param_236 = _e748;
        param_237 = vec3<f32>(0f, 1f, 0f);
        let _e749 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_236), (&param_237));
        let _e750 = b_3;
        param_238 = _e750;
        let _e751 = metallic_4;
        param_239 = _e751;
        let _e752 = roughness_8;
        param_240 = _e752;
        let _e753 = ao_3;
        param_241 = _e753;
        let _e754 = n_18;
        param_242 = _e754;
        param_243 = _e749;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243));
        let _e755 = param_238;
        b_3 = _e755;
        let _e756 = param_239;
        metallic_4 = _e756;
        let _e757 = param_240;
        roughness_8 = _e757;
        let _e758 = param_241;
        ao_3 = _e758;
        let _e759 = param_242;
        n_18 = _e759;
        let _e760 = b_3;
        base_7[0u] = _e760.x;
        base_7[1u] = _e760.y;
        base_7[2u] = _e760.z;
    }
    let _e767 = base_7;
    shadedBase = _e767.xyz;
    let _e769 = metallic_4;
    let _e771 = snowCover;
    let _e774 = scatter_2;
    scatter_2 = (_e774 * ((1f - _e769) * (1f - _e771)));
    let _e778 = unnamed.drawScatter[3u];
    let _e779 = (_e778 > 0f);
    phi_7067_ = _e779;
    if _e779 {
        let _e780 = scatter_2;
        phi_7067_ = any((_e780 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e784 = phi_7067_;
    isSoft = _e784;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e785 = surfaceNormal_1;
    param_244 = _e785;
    let _e786 = n_18;
    param_245 = _e786;
    let _e787 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    smoothNormal_1 = _e787;
    let _e788 = snowCover;
    if (_e788 > 0.5f) {
        isStrand = false;
    }
    let _e790 = isSoft;
    if _e790 {
        let _e793 = unnamed.drawScatter[3u];
        lightDepth = _e793;
        let _e794 = smoothNormal_1;
        let _e797 = unnamed.drawScatter[3u];
        shadowOffset = (_e794 * _e797);
    }
    let _e799 = isStrand;
    if _e799 {
        isSoft = false;
        let _e802 = unnamed.drawFiber[2u];
        lightDepth = _e802;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e803 = metallic_4;
    let _e805 = snowCover;
    let _e808 = thin;
    thin = (_e808 * ((1f - _e803) * (1f - _e805)));
    let _e810 = thin;
    translucent = any((_e810 > vec3<f32>(0f, 0f, 0f)));
    let _e813 = shadedBase;
    let _e814 = thin;
    let _e819 = shadedBase;
    shadedBase = (_e819 / max(vec3<f32>(1f, 1f, 1f), (_e813 * (vec3(1f) + _e814))));
    let _e821 = shadedBase;
    let _e822 = thin;
    farBase = (_e821 * _e822);
    let _e825 = unnamed.camera;
    let _e827 = world_1;
    param_246 = (_e825.xyz - _e827);
    let _e829 = n_18;
    param_247 = _e829;
    let _e830 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    v_11 = _e830;
    let _e832 = unnamed.sun;
    param_248 = _e832.xyz;
    param_249 = vec3<f32>(0f, 0f, 0f);
    let _e834 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
    l_7 = _e834;
    let _e835 = isStrand;
    if _e835 {
        let _e838 = unnamed.drawFiber[3u];
        if (_e838 > 1.5f) {
            let _e840 = strand;
            let _e841 = v_11;
            param_250 = (_e840 + (_e841 * 0.5f));
            let _e844 = strand;
            param_251 = _e844;
            let _e845 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
            local_37 = _e845;
        } else {
            let _e846 = v_11;
            let _e847 = strand;
            let _e848 = v_11;
            let _e849 = strand;
            param_252 = (_e846 - (_e847 * dot(_e848, _e849)));
            let _e853 = n_18;
            param_253 = _e853;
            let _e854 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
            local_37 = _e854;
        }
        let _e855 = local_37;
        n_18 = _e855;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7172_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e859 = unnamed_1.cascadeView[3u];
        phi_7172_ = (_e859 < 0.5f);
    }
    let _e862 = phi_7172_;
    phi_7180_ = _e862;
    if !(_e862) {
        let _e864 = n_18;
        let _e865 = l_7;
        phi_7180_ = (dot(_e864, _e865) > 0f);
    }
    let _e869 = phi_7180_;
    let _e870 = translucent;
    let _e872 = isSoft;
    let _e874 = isStrand;
    let _e875 = (((_e869 || _e870) || _e872) || _e874);
    phi_7192_ = _e875;
    if !(_e875) {
        let _e877 = debugView_u0028_();
        phi_7192_ = (_e877 == 9i);
    }
    let _e880 = phi_7192_;
    if _e880 {
        let _e881 = surfaceNormal_1;
        param_254 = _e881;
        let _e882 = n_18;
        param_255 = _e882;
        let _e883 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_254), (&param_255));
        let _e884 = translucent;
        phi_7207_ = _e884;
        if _e884 {
            let _e885 = n_18;
            let _e886 = l_7;
            phi_7207_ = (dot(_e885, _e886) < 0f);
        }
        let _e890 = phi_7207_;
        if _e890 {
            let _e893 = unnamed.drawThin[3u];
            local_38 = _e893;
        } else {
            local_38 = 0f;
        }
        param_256 = _e883;
        let _e894 = dpdx_5;
        param_257 = _e894;
        let _e895 = dpdy_5;
        param_258 = _e895;
        let _e896 = depthSlope_2;
        param_259 = _e896;
        let _e897 = local_38;
        param_260 = _e897;
        let _e898 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
        shadow_3 = _e898;
        let _e899 = shadow_3;
        if (_e899 > 0f) {
            let _e901 = isStrand;
            if _e901 {
                let _e902 = shadedBase;
                param_261 = _e902;
                let _e903 = roughness_8;
                param_262 = _e903;
                param_263 = 1f;
                let _e904 = strand;
                param_264 = _e904;
                let _e905 = v_11;
                param_265 = _e905;
                let _e906 = l_7;
                param_266 = _e906;
                let _e907 = shadow_3;
                param_267 = _e907;
                let _e908 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_261), (&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267));
                direct_1 = _e908;
            } else {
                let _e909 = isSoft;
                if _e909 {
                    let _e910 = shadedBase;
                    param_268 = _e910;
                    let _e911 = roughness_8;
                    param_269 = _e911;
                    param_270 = 1f;
                    let _e912 = scatter_2;
                    param_271 = _e912;
                    let _e913 = n_18;
                    param_272 = _e913;
                    let _e914 = smoothNormal_1;
                    param_273 = _e914;
                    let _e915 = v_11;
                    param_274 = _e915;
                    let _e916 = l_7;
                    param_275 = _e916;
                    let _e917 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_268), (&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275));
                    let _e918 = shadow_3;
                    param_276 = _e918;
                    let _e919 = scatter_2;
                    param_277 = _e919;
                    let _e920 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_276), (&param_277));
                    let _e921 = shadow_3;
                    direct_1 = (_e917 * (_e920 / vec3(_e921)));
                } else {
                    let _e925 = shadedBase;
                    param_278 = _e925;
                    let _e926 = metallic_4;
                    param_279 = _e926;
                    let _e927 = roughness_8;
                    param_280 = _e927;
                    param_281 = 1f;
                    let _e928 = n_18;
                    param_282 = _e928;
                    let _e929 = v_11;
                    param_283 = _e929;
                    let _e930 = l_7;
                    param_284 = _e930;
                    let _e931 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_278), (&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284));
                    direct_1 = _e931;
                }
            }
            let _e932 = translucent;
            if _e932 {
                let _e933 = farBase;
                let _e934 = n_18;
                let _e935 = l_7;
                let _e941 = direct_1;
                direct_1 = (_e941 + (_e933 * (0.96f * max(-(dot(_e934, _e935)), 0f))));
            }
            let _e945 = unnamed_1.skyLight[0i];
            let _e947 = shadow_3;
            let _e949 = direct_1;
            direct_1 = (_e949 * (_e945.xyz * _e947));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e954 = unnamed_1.localLights[0i][0u];
    clustered = (_e954 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e956 = clustered;
    if _e956 {
        let _e959 = unnamed_1.localLights[1i];
        grid_3 = _e959;
        let _e962 = unnamed_1.localLights[2i];
        slices = _e962;
        let _e963 = screenPosition;
        let _e966 = screenPosition[2u];
        ndc_7 = (_e963.xy / vec2(_e966));
        let _e969 = ndc_7;
        let _e973 = grid_3;
        let _e977 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e969 * 0.5f) + vec2(0.5f)) * _e973.xy)), vec2<f32>(0f, 0f), (_e977.xy - vec2(1f))));
        let _e983 = world_1;
        let _e985 = unnamed.camera;
        range_3 = length((_e983 - _e985.xyz));
        let _e989 = range_3;
        let _e991 = slices[0u];
        if (_e989 <= _e991) {
            local_39 = 0i;
        } else {
            let _e993 = range_3;
            let _e995 = slices[0u];
            let _e999 = slices[1u];
            local_39 = i32(floor((log((_e993 / _e995)) * _e999)));
        }
        let _e1003 = local_39;
        slice = _e1003;
        let _e1004 = slice;
        let _e1006 = grid_3[2u];
        if (_e1004 < i32(_e1006)) {
            let _e1009 = slice;
            let _e1011 = grid_3[1u];
            let _e1015 = tile_4[1u];
            let _e1018 = grid_3[0u];
            let _e1022 = tile_4[0u];
            cluster = ((((_e1009 * i32(_e1011)) + _e1015) * i32(_e1018)) + _e1022);
            let _e1025 = grid_3[3u];
            let _e1027 = cluster;
            param_285 = (i32(_e1025) + (_e1027 / 2i));
            let _e1030 = lightTexel_u0028_i1_u003b((&param_285));
            ranges = _e1030;
            let _e1031 = cluster;
            if ((_e1031 & 1i) == 0i) {
                let _e1034 = ranges;
                local_40 = _e1034.xy;
            } else {
                let _e1036 = ranges;
                local_40 = _e1036.zw;
            }
            let _e1038 = local_40;
            entry = _e1038;
            let _e1040 = entry[0u];
            first_2 = i32(_e1040);
            let _e1043 = entry[1u];
            count_5 = i32(_e1043);
        }
    }
    k_3 = 0i;
    loop {
        let _e1045 = k_3;
        let _e1046 = count_5;
        if (_e1045 < _e1046) {
            let _e1048 = first_2;
            let _e1049 = k_3;
            item = (_e1048 + _e1049);
            let _e1054 = unnamed_1.localLights[2i][2u];
            let _e1056 = item;
            param_286 = (i32(_e1054) + (_e1056 / 4i));
            let _e1059 = lightTexel_u0028_i1_u003b((&param_286));
            let _e1060 = item;
            let _e1061 = (_e1060 & 3i);
            i_7 = i32(select(select(select(_e1059[0i], _e1059[1i], (1i == _e1061)), _e1059[2i], (2i == _e1061)), _e1059[3i], (3i == _e1061)));
            let _e1077 = i_7;
            offset_14 = (4i * _e1077);
            let _e1079 = offset_14;
            param_287 = _e1079;
            let _e1080 = lightTexel_u0028_i1_u003b((&param_287));
            source = _e1080;
            let _e1081 = offset_14;
            param_288 = (_e1081 + 1i);
            let _e1083 = lightTexel_u0028_i1_u003b((&param_288));
            intensity_1 = _e1083;
            let _e1084 = intensity_1;
            if !(any((_e1084.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1089 = source;
            let _e1091 = world_1;
            delta_1 = (_e1089.xyz - _e1091);
            let _e1093 = delta_1;
            let _e1094 = delta_1;
            d2_ = dot(_e1093, _e1094);
            let _e1097 = source[3u];
            let _e1099 = source[3u];
            r2_ = (_e1097 * _e1099);
            let _e1101 = d2_;
            let _e1103 = d2_;
            let _e1104 = r2_;
            if ((_e1101 <= 0.00000000000000000001f) || (_e1103 >= _e1104)) {
                continue;
            }
            let _e1107 = delta_1;
            let _e1108 = d2_;
            toward = (_e1107 * inverseSqrt(_e1108));
            let _e1111 = n_18;
            let _e1112 = toward;
            let _e1115 = translucent;
            let _e1118 = isSoft;
            let _e1121 = isStrand;
            if ((((dot(_e1111, _e1112) <= 0f) && !(_e1115)) && !(_e1118)) && !(_e1121)) {
                continue;
            }
            let _e1124 = d2_;
            let _e1125 = r2_;
            ratio = (_e1124 / _e1125);
            let _e1127 = ratio;
            let _e1128 = ratio;
            cutoff = max(0f, (1f - (_e1127 * _e1128)));
            let _e1132 = cutoff;
            let _e1133 = cutoff;
            let _e1135 = d2_;
            attenuation = ((_e1132 * _e1133) / max(_e1135, 0.0001f));
            let _e1139 = intensity_1[3u];
            spot_1 = (_e1139 > 0.5f);
            let _e1141 = offset_14;
            param_289 = (_e1141 + 2i);
            let _e1143 = lightTexel_u0028_i1_u003b((&param_289));
            cone = _e1143;
            let _e1144 = offset_14;
            param_290 = (_e1144 + 3i);
            let _e1146 = lightTexel_u0028_i1_u003b((&param_290));
            settings_1 = _e1146;
            let _e1147 = spot_1;
            if _e1147 {
                let _e1148 = cone;
                let _e1150 = toward;
                angle = dot(_e1148.xyz, -(_e1150));
                let _e1153 = angle;
                let _e1155 = cone[3u];
                if (_e1153 <= _e1155) {
                    continue;
                }
                let _e1158 = settings_1[0u];
                let _e1160 = cone[3u];
                if (_e1158 > _e1160) {
                    let _e1163 = cone[3u];
                    let _e1165 = settings_1[0u];
                    let _e1166 = angle;
                    let _e1168 = attenuation;
                    attenuation = (_e1168 * smoothstep(_e1163, _e1165, _e1166));
                }
            }
            seen_1 = 1f;
            let _e1171 = settings_1[1u];
            if (_e1171 > 0.5f) {
                let _e1173 = d2_;
                let _e1176 = settings_1[1u];
                param_291 = _e1176;
                let _e1177 = spot_1;
                param_292 = _e1177;
                let _e1178 = source;
                param_293 = _e1178.xyz;
                let _e1180 = toward;
                param_294 = _e1180;
                param_295 = sqrt(_e1173);
                let _e1182 = cone[3u];
                param_296 = _e1182;
                let _e1183 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_291), (&param_292), (&param_293), (&param_294), (&param_295), (&param_296));
                seen_1 = _e1183;
            }
            let _e1184 = seen_1;
            let _e1185 = attenuation;
            attenuation = (_e1185 * _e1184);
            let _e1187 = isStrand;
            if _e1187 {
                let _e1188 = shadedBase;
                param_297 = _e1188;
                let _e1189 = roughness_8;
                param_298 = _e1189;
                let _e1191 = settings_1[3u];
                param_299 = _e1191;
                let _e1192 = strand;
                param_300 = _e1192;
                let _e1193 = v_11;
                param_301 = _e1193;
                let _e1194 = toward;
                param_302 = _e1194;
                let _e1195 = seen_1;
                param_303 = _e1195;
                let _e1196 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                reflected = _e1196;
            } else {
                let _e1197 = isSoft;
                if _e1197 {
                    let _e1198 = shadedBase;
                    param_304 = _e1198;
                    let _e1199 = roughness_8;
                    param_305 = _e1199;
                    let _e1201 = settings_1[3u];
                    param_306 = _e1201;
                    let _e1202 = scatter_2;
                    param_307 = _e1202;
                    let _e1203 = n_18;
                    param_308 = _e1203;
                    let _e1204 = smoothNormal_1;
                    param_309 = _e1204;
                    let _e1205 = v_11;
                    param_310 = _e1205;
                    let _e1206 = toward;
                    param_311 = _e1206;
                    let _e1207 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310), (&param_311));
                    let _e1208 = seen_1;
                    param_312 = _e1208;
                    let _e1209 = scatter_2;
                    param_313 = _e1209;
                    let _e1210 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_312), (&param_313));
                    let _e1211 = seen_1;
                    reflected = (_e1207 * (_e1210 / vec3(max(_e1211, 0.00001f))));
                } else {
                    let _e1216 = shadedBase;
                    param_314 = _e1216;
                    let _e1217 = metallic_4;
                    param_315 = _e1217;
                    let _e1218 = roughness_8;
                    param_316 = _e1218;
                    let _e1220 = settings_1[3u];
                    param_317 = _e1220;
                    let _e1221 = n_18;
                    param_318 = _e1221;
                    let _e1222 = v_11;
                    param_319 = _e1222;
                    let _e1223 = toward;
                    param_320 = _e1223;
                    let _e1224 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_314), (&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320));
                    reflected = _e1224;
                }
            }
            let _e1225 = translucent;
            if _e1225 {
                let _e1226 = farBase;
                let _e1227 = n_18;
                let _e1228 = toward;
                let _e1234 = reflected;
                reflected = (_e1234 + (_e1226 * (0.96f * max(-(dot(_e1227, _e1228)), 0f))));
            }
            let _e1236 = reflected;
            let _e1237 = intensity_1;
            let _e1240 = attenuation;
            let _e1243 = direct_1;
            direct_1 = (_e1243 + ((_e1236 * _e1237.xyz) * (_e1240 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1245 = k_3;
            k_3 = (_e1245 + 1i);
        }
    }
    let _e1247 = isStrand;
    if _e1247 {
        let _e1248 = roughness_8;
        local_41 = max(_e1248, 0.8f);
    } else {
        let _e1250 = roughness_8;
        local_41 = _e1250;
    }
    let _e1251 = shadedBase;
    param_321 = _e1251;
    let _e1252 = metallic_4;
    param_322 = _e1252;
    let _e1253 = local_41;
    param_323 = _e1253;
    let _e1254 = ao_3;
    param_324 = _e1254;
    let _e1255 = n_18;
    param_325 = _e1255;
    let _e1256 = v_11;
    param_326 = _e1256;
    let _e1257 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327));
    let _e1258 = param_327;
    reflection_2 = _e1258;
    ambient_1 = _e1257;
    let _e1259 = translucent;
    if _e1259 {
        let _e1260 = n_18;
        let _e1262 = farBase;
        param_328 = _e1262;
        param_329 = 0f;
        param_330 = 1f;
        let _e1263 = ao_3;
        param_331 = _e1263;
        param_332 = -(_e1260);
        let _e1264 = v_11;
        param_333 = _e1264;
        let _e1265 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334));
        let _e1266 = param_334;
        mirrored = _e1266;
        behind_1 = _e1265;
        let _e1267 = behind_1;
        let _e1268 = mirrored;
        let _e1270 = ambient_1;
        ambient_1 = (_e1270 + (_e1267 - _e1268));
    }
    let _e1272 = shadedBase;
    param_335 = _e1272;
    let _e1273 = metallic_4;
    param_336 = _e1273;
    let _e1274 = ao_3;
    param_337 = _e1274;
    let _e1275 = n_18;
    param_338 = _e1275;
    let _e1276 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_335), (&param_336), (&param_337), (&param_338));
    flash_1 = _e1276;
    let _e1277 = debugView_u0028_();
    view_1 = _e1277;
    let _e1278 = view_1;
    if (_e1278 != 0i) {
        let _e1280 = direct_1;
        let _e1281 = flash_1;
        let _e1285 = unnamed.sun[3u];
        let _e1287 = ambient_1;
        let _e1288 = reflection_2;
        let _e1292 = unnamed.sun[3u];
        let _e1294 = reflection_2;
        let _e1297 = unnamed.sun[3u];
        let _e1299 = view_1;
        param_339 = _e1299;
        let _e1300 = base_7;
        param_340 = _e1300.xyz;
        let _e1302 = n_18;
        param_341 = _e1302;
        let _e1303 = roughness_8;
        param_342 = _e1303;
        param_343 = ((_e1280 + _e1281) * _e1285);
        param_344 = ((_e1287 - _e1288) * _e1292);
        param_345 = (_e1294 * _e1297);
        let _e1304 = shadow_3;
        param_346 = _e1304;
        let _e1305 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
        return _e1305;
    }
    let _e1306 = flash_1;
    let _e1307 = ambient_1;
    ambient_1 = (_e1307 + _e1306);
    let _e1309 = direct_1;
    let _e1310 = ambient_1;
    let _e1312 = emission;
    param_347 = ((_e1309 + _e1310) + _e1312);
    let _e1314 = applyHaze_u0028_vf3_u003b((&param_347));
    let _e1317 = unnamed.sun[3u];
    radiance = (_e1314 * _e1317);
    let _e1320 = surfaceMode[1u];
    if (_e1320 > 0.5f) {
        let _e1322 = radiance;
        let _e1325 = clamp(_e1322, vec3(0f), vec3(65504f));
        let _e1327 = base_7[3u];
        return vec4<f32>(_e1325.x, _e1325.y, _e1325.z, _e1327);
    }
    let _e1332 = radiance;
    param_348 = _e1332;
    let _e1333 = linearToSrgb_u0028_vf3_u003b((&param_348));
    let _e1335 = base_7[3u];
    return vec4<f32>(_e1333.x, _e1333.y, _e1333.z, _e1335);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_8: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_42: vec4<f32>;
    var param_349: vec3<f32>;
    var param_350: f32;
    var param_351: vec3<f32>;
    var param_352: vec2<f32>;
    var local_43: vec4<f32>;
    var param_353: i32;
    var param_354: vec3<f32>;
    var param_355: vec3<f32>;
    var param_356: f32;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: f32;
    var base_8: vec4<f32>;
    var n_19: vec3<f32>;
    var h_6: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec2<f32>;
    var param_365: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: i32;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var param_376: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_377: vec2<f32>;
    var mottling: f32;
    var param_378: vec2<f32>;
    var local_44: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_379: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_380: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_381: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_382: f32;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec2<f32>;
    var phi_7944_: bool;
    var phi_8341_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e478 = gl_FragCoord_1;
    let _e481 = unnamed.pixelToNdc;
    let _e485 = unnamed.pixelToNdc;
    let _e487 = ((_e478.xy * _e481.xy) + _e485.zw);
    let _e490 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e487.x, _e487.y, 1f, _e490);
    let _e495 = unnamed.drawMaterial;
    surfaceMode = _e495;
    let _e497 = unnamed.drawFactors;
    metalRoughOcclusion = _e497;
    let _e499 = unnamed.drawRegion;
    mapRegion = _e499;
    let _e501 = surfaceMode[0u];
    kind = _e501;
    let _e502 = kind;
    if (_e502 == 8f) {
        let _e504 = physicalColor_u0028_();
        pixel = _e504;
        let _e505 = debugView_u0028_();
        if (_e505 == 0i) {
            let _e507 = softEdge_u0028_();
            let _e509 = pixel[3u];
            pixel[3u] = (_e509 * _e507);
        }
        return;
    }
    let _e512 = world_1;
    let _e514 = unnamed.camera;
    path_1 = (_e512 - _e514.xyz);
    let _e517 = path_1;
    dist_1 = max(0.001f, length(_e517));
    let _e520 = path_1;
    let _e521 = dist_1;
    ray_1 = (_e520 / vec3(_e521));
    let _e524 = ray_1;
    let _e526 = unnamed.sun;
    light_8 = max(0f, dot(_e524, _e526.xyz));
    let _e530 = screenPosition;
    let _e533 = screenPosition[2u];
    ndc_8 = (_e530.xy / vec2(_e533));
    let _e536 = debugView_u0028_();
    view_2 = _e536;
    let _e537 = kind;
    if (_e537 == 7f) {
        let _e539 = view_2;
        if (_e539 == 0i) {
            let _e541 = ray_1;
            param_349 = _e541;
            let _e542 = light_8;
            param_350 = _e542;
            let _e543 = sky_u0028_vf3_u003b_f1_u003b((&param_349), (&param_350));
            param_351 = _e543;
            let _e544 = ndc_8;
            param_352 = _e544;
            let _e545 = grade_u0028_vf3_u003b_vf2_u003b((&param_351), (&param_352));
            local_42 = vec4<f32>(_e545.x, _e545.y, _e545.z, 1f);
        } else {
            let _e550 = view_2;
            let _e551 = (_e550 == 5i);
            phi_7944_ = _e551;
            if !(_e551) {
                let _e553 = view_2;
                let _e555 = view_2;
                phi_7944_ = ((_e553 > 9i) && (_e555 != 12i));
            }
            let _e559 = phi_7944_;
            if _e559 {
                let _e560 = view_2;
                param_353 = _e560;
                param_354 = vec3<f32>(0f, 0f, 0f);
                param_355 = vec3<f32>(0f, 0f, 0f);
                param_356 = 1f;
                param_357 = vec3<f32>(0f, 0f, 0f);
                param_358 = vec3<f32>(0f, 0f, 0f);
                param_359 = vec3<f32>(0f, 0f, 0f);
                param_360 = 1f;
                let _e561 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360));
                local_43 = _e561;
            } else {
                local_43 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e562 = local_43;
            local_42 = _e562;
        }
        let _e563 = local_42;
        pixel = _e563;
        return;
    }
    let _e564 = albedo_1;
    let _e565 = coord_1;
    let _e566 = textureSample(atlasTexture, atlasSampler, _e565);
    base_8 = (_e564 * _e566);
    let _e568 = surfaceNormal_1;
    n_19 = normalize(_e568);
    let _e571 = unnamed.sun;
    let _e573 = ray_1;
    h_6 = normalize((_e571.xyz - _e573));
    let _e576 = base_8;
    rgb = _e576.xyz;
    let _e578 = world_1;
    let _e579 = dpdx(_e578);
    let _e580 = world_1;
    let _e581 = dpdy(_e580);
    let _e583 = gl_FragCoord_1[2u];
    let _e584 = dpdx(_e583);
    let _e586 = gl_FragCoord_1[2u];
    let _e587 = dpdy(_e586);
    let _e589 = n_19;
    param_361 = _e589;
    param_362 = _e579;
    param_363 = _e581;
    param_364 = vec2<f32>(_e584, _e587);
    param_365 = 0f;
    let _e590 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
    shadow_4 = _e590;
    let _e591 = n_19;
    let _e593 = unnamed.sun;
    daylight = max(0f, dot(_e591, _e593.xyz));
    let _e597 = view_2;
    if (_e597 != 0i) {
        let _e600 = n_19[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e600))));
        let _e605 = rgb;
        param_366 = _e605;
        let _e606 = srgbToLinear_u0028_vf3_u003b((&param_366));
        let _e607 = rgb;
        let _e609 = daylight;
        let _e611 = shadow_4;
        param_367 = clamp((((_e607 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e609) * _e611), vec3(0f), vec3(1f));
        let _e616 = srgbToLinear_u0028_vf3_u003b((&param_367));
        let _e617 = rgb;
        let _e618 = skyTerm;
        param_368 = clamp((_e617 * _e618), vec3(0f), vec3(1f));
        let _e623 = srgbToLinear_u0028_vf3_u003b((&param_368));
        let _e624 = view_2;
        param_369 = _e624;
        param_370 = _e606;
        let _e625 = n_19;
        param_371 = _e625;
        param_372 = 1f;
        param_373 = _e616;
        param_374 = _e623;
        param_375 = vec3<f32>(0f, 0f, 0f);
        let _e626 = shadow_4;
        param_376 = _e626;
        let _e627 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375), (&param_376));
        pixel = _e627;
        return;
    }
    let _e630 = unnamed.camera[3u];
    time_3 = _e630;
    let _e631 = world_1;
    let _e634 = world_1[1u];
    plane_13 = (_e631.xz + (vec2<f32>(0.371f, 1.033f) * _e634));
    let _e637 = plane_13;
    param_377 = floor((_e637 * 24f));
    let _e640 = hash21_u0028_vf2_u003b((&param_377));
    detail = (_e640 - 0.5f);
    let _e642 = plane_13;
    param_378 = (_e642 * 2.4f);
    let _e644 = noise2_u0028_vf2_u003b((&param_378));
    mottling = (_e644 - 0.5f);
    let _e646 = detail;
    let _e649 = mottling;
    local_44 = ((1f + (0.094f * _e646)) + (0.115f * _e649));
    let _e652 = world_1;
    let _e654 = unnamed.drawFlash;
    flashDist = length((_e652 - _e654.xyz));
    let _e660 = unnamed.drawFlash[3u];
    let _e661 = flashDist;
    let _e662 = flashDist;
    heat = (_e660 / (1f + ((_e661 * _e662) * 0.11f)));
    let _e667 = kind;
    if (_e667 == 2f) {
        let _e669 = world_1;
        p_15 = _e669.xz;
        let _e671 = p_15;
        let _e673 = time_3;
        let _e675 = time_3;
        param_379 = ((_e671 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e673 * 0.55f), (_e675 * 0.87f)));
        let _e679 = noise2_u0028_vf2_u003b((&param_379));
        wave_1 = _e679;
        let _e681 = p_15[1u];
        let _e684 = p_15[0u];
        let _e687 = time_3;
        swell = sin((((_e681 * 5f) + (_e684 * 2.1f)) + (_e687 * 2.4f)));
        let _e691 = swell;
        let _e693 = wave_1;
        let _e697 = wave_1;
        let _e700 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e691) + (0.14f * (_e693 - 0.5f))), 1f, ((0.21f * (_e697 - 0.5f)) + (0.038f * _e700))));
        let _e705 = ray_1;
        let _e706 = wn;
        r_4 = reflect(_e705, _e706);
        let _e708 = wn;
        let _e709 = ray_1;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e708, -(_e709)), 0f, 1f)), 3f)));
        let _e717 = r_4;
        let _e719 = unnamed.sun;
        glint = pow(max(dot(_e717, _e719.xyz), 0f), 138f);
        let _e724 = rgb;
        let _e725 = wave_1;
        let _e730 = unnamed.fog;
        let _e733 = r_4[1u];
        let _e738 = fresnel_1;
        c_10 = mix((_e724 * (0.63f + (_e725 * 0.17f))), mix(_e730.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e733 * 1.9f), 0f, 1f))), vec3(_e738));
        let _e741 = c_10;
        let _e742 = shadow_4;
        let _e746 = glint;
        let _e748 = light_8;
        let _e753 = shadow_4;
        c_10 = ((_e741 * (0.55f + (0.45f * _e742))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e746 * 2.1f) + (0.22f * pow(_e748, 9f)))) * _e753));
    } else {
        let _e756 = kind;
        if (_e756 == 3f) {
            let _e758 = rgb;
            c_10 = ((_e758 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e761 = kind;
            if (_e761 == 5f) {
                let _e763 = rgb;
                let _e764 = shadow_4;
                let _e768 = heat;
                c_10 = ((_e763 * (0.76f + (0.24f * _e764))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e768) * 0.93f));
            } else {
                let _e772 = kind;
                if (_e772 == 6f) {
                    let _e774 = plane_13;
                    param_380 = (_e774 * vec2<f32>(3f, 29f));
                    let _e776 = noise2_u0028_vf2_u003b((&param_380));
                    let _e779 = local_44;
                    local_44 = (_e779 + (0.13f * (_e776 - 0.5f)));
                }
                let _e782 = n_19[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e782))));
                let _e788 = world_1[1u];
                let _e792 = ambient_2;
                ambient_2 = (_e792 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e788))));
                let _e794 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e794);
                let _e796 = kind;
                if (_e796 == 1f) {
                    let _e798 = light_8;
                    let _e801 = direct_2;
                    direct_2 = (_e801 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e798, 3.5f)));
                    let _e803 = ambient_2;
                    ambient_2 = (_e803 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e805 = ray_1;
                let _e807 = n_19;
                let _e811 = dist_1;
                let _e815 = ambient_2;
                ambient_2 = (_e815 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e805), _e807), 0f)) * (1f - smoothstep(1f, 8f, _e811))));
                let _e817 = rgb;
                let _e818 = ambient_2;
                let _e819 = shadow_4;
                let _e820 = direct_2;
                let _e824 = local_44;
                c_10 = ((_e817 * (_e818 + (_e820 * _e819))) * _e824);
                let _e826 = kind;
                let _e827 = (_e826 == 4f);
                phi_8341_ = _e827;
                if _e827 {
                    let _e829 = n_19[1u];
                    phi_8341_ = (_e829 > 0.8f);
                }
                let _e832 = phi_8341_;
                if _e832 {
                    let _e833 = world_1;
                    param_381 = (_e833.xz * 0.54f);
                    let _e836 = noise2_u0028_vf2_u003b((&param_381));
                    let _e837 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e836 + (_e837 * 0.16f)));
                    let _e841 = n_19;
                    let _e842 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e841, _e842)))), 3f);
                    let _e848 = wet_1;
                    let _e851 = c_10;
                    c_10 = (_e851 * (1f - (0.23f * _e848)));
                    let _e853 = wet_1;
                    let _e855 = sheen;
                    let _e857 = detail;
                    let _e861 = c_10;
                    c_10 = (_e861 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e853) * _e855) * (0.75f + (_e857 * 0.32f))));
                    let _e863 = shadow_4;
                    let _e865 = n_19;
                    let _e866 = h_6;
                    let _e868 = mottling;
                    let _e874 = wet_1;
                    let _e878 = c_10;
                    c_10 = (_e878 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e863) * pow(max((dot(_e865, _e866) + (0.022f * _e868)), 0f), 74f)) * (0.1f + (0.64f * _e874))));
                }
                let _e880 = heat;
                let _e881 = rgb;
                let _e885 = c_10;
                c_10 = (_e885 + (((_e881 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e880) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e887 = shadow_4;
                let _e889 = ray_1;
                let _e890 = n_19;
                let _e897 = light_8;
                let _e899 = c_10;
                c_10 = (_e899 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e887) * pow(max((1f - abs(dot(_e889, _e890))), 0f), 3f)) * _e897));
            }
        }
    }
    let _e903 = unnamed.fog[3u];
    let _e905 = dist_1;
    let _e910 = world_1[1u];
    air_1 = (1f - exp(((-(_e903) * max(0f, (_e905 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e910 * 0.05f)), 0f, 1f))))));
    let _e919 = light_8;
    param_382 = _e919;
    let _e920 = hazeColor_u0028_f1_u003b((&param_382));
    airColor_1 = _e920;
    let _e921 = c_10;
    let _e922 = airColor_1;
    let _e923 = air_1;
    c_10 = mix(_e921, _e922, vec3(_e923));
    let _e926 = light_8;
    param_383 = _e926;
    let _e927 = hazeGlow_u0028_f1_u003b((&param_383));
    let _e928 = air_1;
    let _e931 = c_10;
    c_10 = (_e931 + (_e927 * (_e928 + 0.055f)));
    let _e933 = c_10;
    param_384 = _e933;
    let _e934 = ndc_8;
    param_385 = _e934;
    let _e935 = grade_u0028_vf3_u003b_vf2_u003b((&param_384), (&param_385));
    let _e937 = base_8[3u];
    let _e938 = softEdge_u0028_();
    pixel = vec4<f32>(_e935.x, _e935.y, _e935.z, (_e937 * _e938));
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
