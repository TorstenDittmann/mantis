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
    let _e428 = unnamed_1.hazeColors[1i];
    let _e430 = (*light);
    let _e433 = (*light);
    return (_e428.xyz * ((0.42f * pow(_e430, 38f)) + (0.29f * pow(_e433, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e429 = unnamed.sun;
    let _e432 = unnamed.sun;
    if (dot(_e429.xyz, _e432.xyz) > 0.00000000000000000001f) {
        let _e436 = (*light_1);
        local = (0.74f * (1f - pow(_e436, 4f)));
    } else {
        local = 0f;
    }
    let _e440 = local;
    away = _e440;
    let _e442 = unnamed.fog;
    let _e446 = unnamed_1.hazeColors[0i];
    let _e448 = away;
    return mix(_e442.xyz, _e446.xyz, vec3(_e448));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e427 = (*p);
    a = fract((_e427.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e431 = a;
    let _e432 = a;
    let _e437 = a;
    a = (_e437 + vec3(dot(_e431, (_e432.yzx + vec3(33.33f)))));
    let _e441 = a[0u];
    let _e443 = a[1u];
    let _e446 = a[2u];
    return fract(((_e441 + _e443) * _e446));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e432 = (*p_1);
    q = floor(_e432);
    let _e434 = (*p_1);
    f = fract(_e434);
    let _e436 = f;
    let _e437 = f;
    let _e439 = f;
    f = ((_e436 * _e437) * (vec2(3f) - (_e439 * 2f)));
    let _e444 = q;
    param = _e444;
    let _e445 = hash21_u0028_vf2_u003b((&param));
    let _e446 = q;
    param_1 = (_e446 + vec2<f32>(1f, 0f));
    let _e448 = hash21_u0028_vf2_u003b((&param_1));
    let _e450 = f[0u];
    let _e452 = q;
    param_2 = (_e452 + vec2<f32>(0f, 1f));
    let _e454 = hash21_u0028_vf2_u003b((&param_2));
    let _e455 = q;
    param_3 = (_e455 + vec2<f32>(1f, 1f));
    let _e457 = hash21_u0028_vf2_u003b((&param_3));
    let _e459 = f[0u];
    let _e462 = f[1u];
    return mix(mix(_e445, _e448, _e450), mix(_e454, _e457, _e459), _e462);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e426 = (*c);
    let _e432 = (*c);
    let _e435 = (*c);
    return select(pow(((_e426 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e432 / vec3(12.92f)), (_e435 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1712_: bool;
    var phi_1720_: bool;
    var phi_1766_: bool;
    var phi_1898_: bool;
    var phi_1905_: bool;

    let _e458 = unnamed_1.cascadeSettings[2u];
    reach = _e458;
    let _e459 = reach;
    let _e461 = (NO_CONTACT_SHADOWS || (_e459 <= 0f));
    phi_1712_ = _e461;
    if !(_e461) {
        let _e465 = unnamed.drawLayers[1u];
        phi_1712_ = (_e465 > 0.5f);
    }
    let _e468 = phi_1712_;
    phi_1720_ = _e468;
    if !(_e468) {
        let _e470 = (*n);
        let _e471 = (*l);
        phi_1720_ = (dot(_e470, _e471) <= 0f);
    }
    let _e475 = phi_1720_;
    if _e475 {
        return 1f;
    }
    let _e476 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e476));
    let _e480 = unnamed_1.cameraViewProjection;
    let _e481 = (*p_2);
    origin = (_e480 * vec4<f32>(_e481.x, _e481.y, _e481.z, 1f));
    let _e488 = unnamed_1.cameraViewProjection;
    let _e489 = (*l);
    let _e490 = reach;
    let _e491 = (_e489 * _e490);
    delta = (_e488 * vec4<f32>(_e491.x, _e491.y, _e491.z, 0f));
    let _e497 = origin;
    let _e498 = delta;
    end = (_e497 + _e498);
    let _e501 = origin[3u];
    let _e502 = (_e501 <= 0f);
    phi_1766_ = _e502;
    if !(_e502) {
        let _e505 = end[3u];
        phi_1766_ = (_e505 <= 0f);
    }
    let _e508 = phi_1766_;
    if _e508 {
        return 1f;
    }
    let _e509 = origin;
    let _e512 = origin[3u];
    screen = (_e509.xy / vec2(_e512));
    let _e515 = end;
    let _e518 = end[3u];
    let _e521 = screen;
    let _e523 = size;
    pixels = length((((_e515.xy / vec2(_e518)) - _e521) * (_e523 * 0.5f)));
    let _e527 = pixels;
    if (_e527 <= 1f) {
        return 1f;
    }
    let _e529 = pixels;
    weight = smoothstep(1f, 4f, _e529);
    let _e531 = (*dpdx_);
    let _e532 = (*dpdy_);
    plane = cross(_e531, _e532);
    let _e534 = plane;
    let _e535 = plane;
    area = dot(_e534, _e535);
    let _e537 = area;
    if (_e537 > 0.00000000000000000001f) {
        let _e539 = plane;
        let _e540 = area;
        local_1 = (_e539 * inverseSqrt(_e540));
    } else {
        let _e543 = (*n);
        local_1 = _e543;
    }
    let _e544 = local_1;
    plane = _e544;
    let _e545 = plane;
    let _e546 = (*l);
    if (dot(_e545, _e546) < 0f) {
        let _e549 = plane;
        plane = -(_e549);
    }
    let _e551 = reach;
    let _e553 = (*dpdx_);
    let _e555 = (*dpdy_);
    clearance = max((0.01f * _e551), (0.1f * min(length(_e553), length(_e555))));
    let _e560 = origin;
    let _e562 = unnamed_1.cameraViewProjection;
    let _e563 = plane;
    let _e564 = reach;
    let _e566 = (_e563 * (0.02f * _e564));
    start = (_e560 + (_e562 * vec4<f32>(_e566.x, _e566.y, _e566.z, 0f)));
    k = 1i;
    loop {
        let _e573 = k;
        if (_e573 <= 8i) {
            let _e575 = k;
            t = (f32(_e575) / 8f);
            let _e578 = start;
            let _e579 = delta;
            let _e580 = t;
            clip = (_e578 + (_e579 * _e580));
            let _e584 = clip[3u];
            if (_e584 <= 0f) {
                break;
            }
            let _e586 = clip;
            let _e589 = clip[3u];
            ndc = (_e586.xyz / vec3(_e589));
            let _e592 = ndc;
            let _e596 = any((abs(_e592.xy) > vec2<f32>(1f, 1f)));
            phi_1898_ = _e596;
            if !(_e596) {
                let _e599 = ndc[2u];
                phi_1898_ = (_e599 < 0f);
            }
            let _e602 = phi_1898_;
            phi_1905_ = _e602;
            if !(_e602) {
                let _e605 = ndc[2u];
                phi_1905_ = (_e605 > 1f);
            }
            let _e608 = phi_1905_;
            if _e608 {
                break;
            }
            let _e609 = ndc;
            let _e614 = size;
            let _e616 = size;
            let _e623 = size;
            uv = ((floor(clamp((((_e609.xy * 0.5f) + vec2(0.5f)) * _e614), vec2<f32>(0f, 0f), (_e616 - vec2(1f)))) + vec2(0.5f)) / _e623);
            let _e625 = uv;
            center = ((_e625 * 2f) - vec2(1f));
            let _e630 = uv[1u];
            uv[1u] = (1f - _e630);
            let _e633 = uv;
            let _e634 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e633, 0f);
            d = _e634.x;
            let _e636 = d;
            let _e638 = ndc[2u];
            if (_e636 <= _e638) {
                continue;
            }
            let _e640 = uv;
            let _e641 = size;
            let _e643 = gl_FragCoord_1;
            offset = ((_e640 * _e641) - _e643.xy);
            let _e647 = gl_FragCoord_1[2u];
            let _e648 = (*depthSlope);
            let _e649 = offset;
            expected = (_e647 + dot(_e648, _e649));
            let _e652 = d;
            let _e653 = expected;
            let _e657 = gl_FragCoord_1[2u];
            let _e661 = offset[0u];
            let _e665 = offset[1u];
            if (abs((_e652 - _e653)) <= ((0.0000001f + (0.000002f * _e657)) * ((1f + abs(_e661)) + abs(_e665)))) {
                continue;
            }
            let _e671 = unnamed_1.cameraInverse;
            let _e672 = center;
            let _e673 = d;
            hit = (_e671 * vec4<f32>(_e672.x, _e672.y, _e673, 1f));
            let _e679 = hit[3u];
            let _e680 = hit;
            let _e683 = (_e680.xyz / vec3(_e679));
            hit[0u] = _e683.x;
            hit[1u] = _e683.y;
            hit[2u] = _e683.z;
            let _e690 = hit;
            let _e692 = (*p_2);
            let _e694 = plane;
            let _e696 = clearance;
            if (dot((_e690.xyz - _e692), _e694) <= _e696) {
                continue;
            }
            let _e698 = (*p_2);
            let _e699 = plane;
            let _e701 = (*l);
            let _e702 = t;
            let _e705 = reach;
            q_1 = (_e698 + (((_e699 * 0.02f) + (_e701 * _e702)) * _e705));
            let _e709 = unnamed.camera;
            let _e711 = q_1;
            let _e714 = unnamed.camera;
            let _e716 = hit;
            gap = (distance(_e709.xyz, _e711) - distance(_e714.xyz, _e716.xyz));
            let _e720 = gap;
            let _e721 = reach;
            let _e724 = gap;
            let _e725 = reach;
            if ((_e720 > (0.01f * _e721)) && (_e724 < _e725)) {
                let _e728 = k;
                let _e732 = weight;
                return mix(1f, (f32((_e728 - 1i)) / 8f), _e732);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e734 = k;
            k = (_e734 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e427 = (*gap_1);
    if (_e427 <= 0f) {
        local_2 = 1f;
    } else {
        let _e429 = (*gap_1);
        let _e431 = lightDepth;
        local_2 = exp((-(_e429) / max(_e431, 0.000001f)));
    }
    let _e435 = local_2;
    return _e435;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e425 = lightDepth;
    return (_e425 > 0f);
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

    let _e522 = (*i);
    let _e525 = unnamed_1.cascadeTexels[_e522];
    texel = _e525;
    let _e528 = unnamed_1.cascadeView[3u];
    count = _e528;
    let _e529 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e529).y);
    let _e535 = unnamed_1.cascadeSettings[1u];
    let _e536 = texel;
    let _e537 = size_1;
    let _e540 = size_1;
    radius = max((_e535 / (_e536 * _e537)), (1.5f / _e540));
    let _e543 = (*i);
    let _e546 = unnamed_1.cascadeMatrices[_e543];
    m = _e546;
    let _e547 = m;
    let _e548 = (*p_3);
    let _e549 = (*n_1);
    let _e550 = texel;
    let _e553 = (_e548 + (_e549 * (1.4f * _e550)));
    c_1 = (_e547 * vec4<f32>(_e553.x, _e553.y, _e553.z, 1f));
    let _e559 = m;
    let _e560 = (*dpdx_1);
    ex = (_e559 * vec4<f32>(_e560.x, _e560.y, _e560.z, 0f)).xyz;
    let _e567 = m;
    let _e568 = (*dpdy_1);
    ey = (_e567 * vec4<f32>(_e568.x, _e568.y, _e568.z, 0f)).xyz;
    let _e575 = ex;
    ux = (_e575.xy * 0.5f);
    let _e578 = ey;
    uy = (_e578.xy * 0.5f);
    let _e581 = c_1;
    uv_1 = ((_e581.xy * 0.5f) + vec2(0.5f));
    let _e587 = uv_1[1u];
    uv_1[1u] = (1f - _e587);
    let _e591 = ux[1u];
    ux[1u] = -(_e591);
    let _e595 = uy[1u];
    uy[1u] = -(_e595);
    let _e599 = ux[0u];
    let _e601 = uy[1u];
    let _e604 = ux[1u];
    let _e606 = uy[0u];
    det = ((_e599 * _e601) - (_e604 * _e606));
    let _e609 = det;
    if (abs(_e609) > 0.00000000000001f) {
        let _e613 = ex[2u];
        let _e615 = uy[1u];
        let _e618 = ey[2u];
        let _e620 = ux[1u];
        let _e624 = ey[2u];
        let _e626 = ux[0u];
        let _e629 = ex[2u];
        let _e631 = uy[0u];
        let _e635 = det;
        local_3 = (vec2<f32>(((_e613 * _e615) - (_e618 * _e620)), ((_e624 * _e626) - (_e629 * _e631))) / vec2(_e635));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e638 = local_3;
    slope = _e638;
    let _e639 = radius;
    let _e641 = texel;
    let _e643 = size_1;
    let _e645 = (*i);
    let _e648 = unnamed_1.cascadeDepths[_e645];
    limit = ((((4f * _e639) * _e641) * _e643) / _e648);
    let _e651 = c_1[2u];
    let _e652 = texel;
    let _e654 = (*i);
    let _e657 = unnamed_1.cascadeDepths[_e654];
    let _e660 = slope;
    let _e662 = size_1;
    let _e664 = limit;
    z = ((_e651 - ((0.6f * _e652) / _e657)) - min((length(_e660) / _e662), _e664));
    let _e667 = size_1;
    lo = vec2((0.5f / _e667));
    let _e670 = lo;
    hi = (vec2<f32>(1f, 1f) - _e670);
    v = 0f;
    let _e672 = entersSurface_u0028_();
    lightEnters = _e672;
    let _e673 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e673);
    let _e675 = uv_1;
    let _e676 = offset_1;
    let _e678 = lo;
    let _e679 = hi;
    q_2 = clamp((_e675 + _e676), _e678, _e679);
    let _e681 = z;
    let _e682 = slope;
    let _e683 = offset_1;
    let _e685 = limit;
    let _e687 = limit;
    plane_1 = (_e681 + clamp(dot(_e682, _e683), -(_e685), _e687));
    let _e690 = (*i);
    let _e693 = q_2[0u];
    let _e695 = count;
    let _e698 = q_2[1u];
    let _e700 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e690) + _e693) / _e695), _e698), 0f);
    d_1 = _e700.x;
    let _e702 = lightEnters;
    if _e702 {
        let _e703 = plane_1;
        let _e704 = d_1;
        let _e706 = (*i);
        let _e709 = unnamed_1.cascadeDepths[_e706];
        param_4 = ((_e703 - _e704) * _e709);
        let _e711 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e711;
    } else {
        let _e712 = plane_1;
        let _e713 = d_1;
        local_4 = step(_e712, _e713);
    }
    let _e715 = local_4;
    let _e716 = v;
    v = (_e716 + _e715);
    let _e718 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e718);
    let _e720 = uv_1;
    let _e721 = offset_2;
    let _e723 = lo;
    let _e724 = hi;
    q_3 = clamp((_e720 + _e721), _e723, _e724);
    let _e726 = z;
    let _e727 = slope;
    let _e728 = offset_2;
    let _e730 = limit;
    let _e732 = limit;
    plane_2 = (_e726 + clamp(dot(_e727, _e728), -(_e730), _e732));
    let _e735 = (*i);
    let _e738 = q_3[0u];
    let _e740 = count;
    let _e743 = q_3[1u];
    let _e745 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e735) + _e738) / _e740), _e743), 0f);
    d_2 = _e745.x;
    let _e747 = lightEnters;
    if _e747 {
        let _e748 = plane_2;
        let _e749 = d_2;
        let _e751 = (*i);
        let _e754 = unnamed_1.cascadeDepths[_e751];
        param_5 = ((_e748 - _e749) * _e754);
        let _e756 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e756;
    } else {
        let _e757 = plane_2;
        let _e758 = d_2;
        local_5 = step(_e757, _e758);
    }
    let _e760 = local_5;
    let _e761 = v;
    v = (_e761 + _e760);
    let _e763 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e763);
    let _e765 = uv_1;
    let _e766 = offset_3;
    let _e768 = lo;
    let _e769 = hi;
    q_4 = clamp((_e765 + _e766), _e768, _e769);
    let _e771 = z;
    let _e772 = slope;
    let _e773 = offset_3;
    let _e775 = limit;
    let _e777 = limit;
    plane_3 = (_e771 + clamp(dot(_e772, _e773), -(_e775), _e777));
    let _e780 = (*i);
    let _e783 = q_4[0u];
    let _e785 = count;
    let _e788 = q_4[1u];
    let _e790 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e780) + _e783) / _e785), _e788), 0f);
    d_3 = _e790.x;
    let _e792 = lightEnters;
    if _e792 {
        let _e793 = plane_3;
        let _e794 = d_3;
        let _e796 = (*i);
        let _e799 = unnamed_1.cascadeDepths[_e796];
        param_6 = ((_e793 - _e794) * _e799);
        let _e801 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e801;
    } else {
        let _e802 = plane_3;
        let _e803 = d_3;
        local_6 = step(_e802, _e803);
    }
    let _e805 = local_6;
    let _e806 = v;
    v = (_e806 + _e805);
    let _e808 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e808);
    let _e810 = uv_1;
    let _e811 = offset_4;
    let _e813 = lo;
    let _e814 = hi;
    q_5 = clamp((_e810 + _e811), _e813, _e814);
    let _e816 = z;
    let _e817 = slope;
    let _e818 = offset_4;
    let _e820 = limit;
    let _e822 = limit;
    plane_4 = (_e816 + clamp(dot(_e817, _e818), -(_e820), _e822));
    let _e825 = (*i);
    let _e828 = q_5[0u];
    let _e830 = count;
    let _e833 = q_5[1u];
    let _e835 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e825) + _e828) / _e830), _e833), 0f);
    d_4 = _e835.x;
    let _e837 = lightEnters;
    if _e837 {
        let _e838 = plane_4;
        let _e839 = d_4;
        let _e841 = (*i);
        let _e844 = unnamed_1.cascadeDepths[_e841];
        param_7 = ((_e838 - _e839) * _e844);
        let _e846 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e846;
    } else {
        let _e847 = plane_4;
        let _e848 = d_4;
        local_7 = step(_e847, _e848);
    }
    let _e850 = local_7;
    let _e851 = v;
    v = (_e851 + _e850);
    let _e853 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e853);
    let _e855 = uv_1;
    let _e856 = offset_5;
    let _e858 = lo;
    let _e859 = hi;
    q_6 = clamp((_e855 + _e856), _e858, _e859);
    let _e861 = z;
    let _e862 = slope;
    let _e863 = offset_5;
    let _e865 = limit;
    let _e867 = limit;
    plane_5 = (_e861 + clamp(dot(_e862, _e863), -(_e865), _e867));
    let _e870 = (*i);
    let _e873 = q_6[0u];
    let _e875 = count;
    let _e878 = q_6[1u];
    let _e880 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e870) + _e873) / _e875), _e878), 0f);
    d_5 = _e880.x;
    let _e882 = lightEnters;
    if _e882 {
        let _e883 = plane_5;
        let _e884 = d_5;
        let _e886 = (*i);
        let _e889 = unnamed_1.cascadeDepths[_e886];
        param_8 = ((_e883 - _e884) * _e889);
        let _e891 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e891;
    } else {
        let _e892 = plane_5;
        let _e893 = d_5;
        local_8 = step(_e892, _e893);
    }
    let _e895 = local_8;
    let _e896 = v;
    v = (_e896 + _e895);
    let _e898 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e898);
    let _e900 = uv_1;
    let _e901 = offset_6;
    let _e903 = lo;
    let _e904 = hi;
    q_7 = clamp((_e900 + _e901), _e903, _e904);
    let _e906 = z;
    let _e907 = slope;
    let _e908 = offset_6;
    let _e910 = limit;
    let _e912 = limit;
    plane_6 = (_e906 + clamp(dot(_e907, _e908), -(_e910), _e912));
    let _e915 = (*i);
    let _e918 = q_7[0u];
    let _e920 = count;
    let _e923 = q_7[1u];
    let _e925 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e915) + _e918) / _e920), _e923), 0f);
    d_6 = _e925.x;
    let _e927 = lightEnters;
    if _e927 {
        let _e928 = plane_6;
        let _e929 = d_6;
        let _e931 = (*i);
        let _e934 = unnamed_1.cascadeDepths[_e931];
        param_9 = ((_e928 - _e929) * _e934);
        let _e936 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e936;
    } else {
        let _e937 = plane_6;
        let _e938 = d_6;
        local_9 = step(_e937, _e938);
    }
    let _e940 = local_9;
    let _e941 = v;
    v = (_e941 + _e940);
    let _e943 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e943);
    let _e945 = uv_1;
    let _e946 = offset_7;
    let _e948 = lo;
    let _e949 = hi;
    q_8 = clamp((_e945 + _e946), _e948, _e949);
    let _e951 = z;
    let _e952 = slope;
    let _e953 = offset_7;
    let _e955 = limit;
    let _e957 = limit;
    plane_7 = (_e951 + clamp(dot(_e952, _e953), -(_e955), _e957));
    let _e960 = (*i);
    let _e963 = q_8[0u];
    let _e965 = count;
    let _e968 = q_8[1u];
    let _e970 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e960) + _e963) / _e965), _e968), 0f);
    d_7 = _e970.x;
    let _e972 = lightEnters;
    if _e972 {
        let _e973 = plane_7;
        let _e974 = d_7;
        let _e976 = (*i);
        let _e979 = unnamed_1.cascadeDepths[_e976];
        param_10 = ((_e973 - _e974) * _e979);
        let _e981 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e981;
    } else {
        let _e982 = plane_7;
        let _e983 = d_7;
        local_10 = step(_e982, _e983);
    }
    let _e985 = local_10;
    let _e986 = v;
    v = (_e986 + _e985);
    let _e988 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e988);
    let _e990 = uv_1;
    let _e991 = offset_8;
    let _e993 = lo;
    let _e994 = hi;
    q_9 = clamp((_e990 + _e991), _e993, _e994);
    let _e996 = z;
    let _e997 = slope;
    let _e998 = offset_8;
    let _e1000 = limit;
    let _e1002 = limit;
    plane_8 = (_e996 + clamp(dot(_e997, _e998), -(_e1000), _e1002));
    let _e1005 = (*i);
    let _e1008 = q_9[0u];
    let _e1010 = count;
    let _e1013 = q_9[1u];
    let _e1015 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1005) + _e1008) / _e1010), _e1013), 0f);
    d_8 = _e1015.x;
    let _e1017 = lightEnters;
    if _e1017 {
        let _e1018 = plane_8;
        let _e1019 = d_8;
        let _e1021 = (*i);
        let _e1024 = unnamed_1.cascadeDepths[_e1021];
        param_11 = ((_e1018 - _e1019) * _e1024);
        let _e1026 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1026;
    } else {
        let _e1027 = plane_8;
        let _e1028 = d_8;
        local_11 = step(_e1027, _e1028);
    }
    let _e1030 = local_11;
    let _e1031 = v;
    v = (_e1031 + _e1030);
    let _e1033 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1033);
    let _e1035 = uv_1;
    let _e1036 = offset_9;
    let _e1038 = lo;
    let _e1039 = hi;
    q_10 = clamp((_e1035 + _e1036), _e1038, _e1039);
    let _e1041 = z;
    let _e1042 = slope;
    let _e1043 = offset_9;
    let _e1045 = limit;
    let _e1047 = limit;
    plane_9 = (_e1041 + clamp(dot(_e1042, _e1043), -(_e1045), _e1047));
    let _e1050 = (*i);
    let _e1053 = q_10[0u];
    let _e1055 = count;
    let _e1058 = q_10[1u];
    let _e1060 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1050) + _e1053) / _e1055), _e1058), 0f);
    d_9 = _e1060.x;
    let _e1062 = lightEnters;
    if _e1062 {
        let _e1063 = plane_9;
        let _e1064 = d_9;
        let _e1066 = (*i);
        let _e1069 = unnamed_1.cascadeDepths[_e1066];
        param_12 = ((_e1063 - _e1064) * _e1069);
        let _e1071 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1071;
    } else {
        let _e1072 = plane_9;
        let _e1073 = d_9;
        local_12 = step(_e1072, _e1073);
    }
    let _e1075 = local_12;
    let _e1076 = v;
    v = (_e1076 + _e1075);
    let _e1078 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1078);
    let _e1080 = uv_1;
    let _e1081 = offset_10;
    let _e1083 = lo;
    let _e1084 = hi;
    q_11 = clamp((_e1080 + _e1081), _e1083, _e1084);
    let _e1086 = z;
    let _e1087 = slope;
    let _e1088 = offset_10;
    let _e1090 = limit;
    let _e1092 = limit;
    plane_10 = (_e1086 + clamp(dot(_e1087, _e1088), -(_e1090), _e1092));
    let _e1095 = (*i);
    let _e1098 = q_11[0u];
    let _e1100 = count;
    let _e1103 = q_11[1u];
    let _e1105 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1095) + _e1098) / _e1100), _e1103), 0f);
    d_10 = _e1105.x;
    let _e1107 = lightEnters;
    if _e1107 {
        let _e1108 = plane_10;
        let _e1109 = d_10;
        let _e1111 = (*i);
        let _e1114 = unnamed_1.cascadeDepths[_e1111];
        param_13 = ((_e1108 - _e1109) * _e1114);
        let _e1116 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1116;
    } else {
        let _e1117 = plane_10;
        let _e1118 = d_10;
        local_13 = step(_e1117, _e1118);
    }
    let _e1120 = local_13;
    let _e1121 = v;
    v = (_e1121 + _e1120);
    let _e1123 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1123);
    let _e1125 = uv_1;
    let _e1126 = offset_11;
    let _e1128 = lo;
    let _e1129 = hi;
    q_12 = clamp((_e1125 + _e1126), _e1128, _e1129);
    let _e1131 = z;
    let _e1132 = slope;
    let _e1133 = offset_11;
    let _e1135 = limit;
    let _e1137 = limit;
    plane_11 = (_e1131 + clamp(dot(_e1132, _e1133), -(_e1135), _e1137));
    let _e1140 = (*i);
    let _e1143 = q_12[0u];
    let _e1145 = count;
    let _e1148 = q_12[1u];
    let _e1150 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1140) + _e1143) / _e1145), _e1148), 0f);
    d_11 = _e1150.x;
    let _e1152 = lightEnters;
    if _e1152 {
        let _e1153 = plane_11;
        let _e1154 = d_11;
        let _e1156 = (*i);
        let _e1159 = unnamed_1.cascadeDepths[_e1156];
        param_14 = ((_e1153 - _e1154) * _e1159);
        let _e1161 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1161;
    } else {
        let _e1162 = plane_11;
        let _e1163 = d_11;
        local_14 = step(_e1162, _e1163);
    }
    let _e1165 = local_14;
    let _e1166 = v;
    v = (_e1166 + _e1165);
    let _e1168 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1168);
    let _e1170 = uv_1;
    let _e1171 = offset_12;
    let _e1173 = lo;
    let _e1174 = hi;
    q_13 = clamp((_e1170 + _e1171), _e1173, _e1174);
    let _e1176 = z;
    let _e1177 = slope;
    let _e1178 = offset_12;
    let _e1180 = limit;
    let _e1182 = limit;
    plane_12 = (_e1176 + clamp(dot(_e1177, _e1178), -(_e1180), _e1182));
    let _e1185 = (*i);
    let _e1188 = q_13[0u];
    let _e1190 = count;
    let _e1193 = q_13[1u];
    let _e1195 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1185) + _e1188) / _e1190), _e1193), 0f);
    d_12 = _e1195.x;
    let _e1197 = lightEnters;
    if _e1197 {
        let _e1198 = plane_12;
        let _e1199 = d_12;
        let _e1201 = (*i);
        let _e1204 = unnamed_1.cascadeDepths[_e1201];
        param_15 = ((_e1198 - _e1199) * _e1204);
        let _e1206 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1206;
    } else {
        let _e1207 = plane_12;
        let _e1208 = d_12;
        local_15 = step(_e1207, _e1208);
    }
    let _e1210 = local_15;
    let _e1211 = v;
    v = (_e1211 + _e1210);
    let _e1213 = v;
    return (_e1213 / 12f);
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

    let _e449 = (*p_4);
    let _e451 = unnamed.camera;
    let _e455 = unnamed_1.cascadeView;
    depth = dot((_e449 - _e451.xyz), _e455.xyz);
    let _e460 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e460);
    let _e464 = unnamed_1.cascadeSettings[3u];
    previous = _e464;
    i_1 = 0i;
    loop {
        let _e465 = i_1;
        if (_e465 < 4i) {
            let _e467 = i_1;
            let _e468 = count_1;
            if (_e467 >= _e468) {
                break;
            }
            let _e470 = i_1;
            let _e473 = unnamed_1.cascadeSplits[_e470];
            split = _e473;
            let _e474 = depth;
            let _e475 = split;
            if (_e474 <= _e475) {
                let _e477 = i_1;
                param_16 = _e477;
                let _e478 = (*p_4);
                param_17 = _e478;
                let _e479 = (*n_2);
                param_18 = _e479;
                let _e480 = (*dpdx_2);
                param_19 = _e480;
                let _e481 = (*dpdy_2);
                param_20 = _e481;
                let _e482 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e482;
                let _e483 = split;
                let _e484 = previous;
                let _e488 = unnamed_1.cascadeSettings[0u];
                band = ((_e483 - _e484) * _e488);
                let _e490 = band;
                if (_e490 > 0f) {
                    let _e492 = split;
                    let _e493 = band;
                    let _e495 = split;
                    let _e496 = depth;
                    local_16 = smoothstep((_e492 - _e493), _e495, _e496);
                } else {
                    local_16 = 0f;
                }
                let _e498 = local_16;
                f_1 = _e498;
                let _e499 = f_1;
                if (_e499 > 0f) {
                    let _e501 = v_1;
                    let _e502 = i_1;
                    let _e504 = count_1;
                    if ((_e502 + 1i) < _e504) {
                        let _e506 = i_1;
                        param_21 = (_e506 + 1i);
                        let _e508 = (*p_4);
                        param_22 = _e508;
                        let _e509 = (*n_2);
                        param_23 = _e509;
                        let _e510 = (*dpdx_2);
                        param_24 = _e510;
                        let _e511 = (*dpdy_2);
                        param_25 = _e511;
                        let _e512 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e512;
                    } else {
                        local_17 = 1f;
                    }
                    let _e513 = local_17;
                    let _e514 = f_1;
                    v_1 = mix(_e501, _e513, _e514);
                }
                let _e516 = v_1;
                return _e516;
            }
            let _e517 = split;
            previous = _e517;
            continue;
        } else {
            break;
        }
        continuing {
            let _e518 = i_1;
            i_1 = (_e518 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e431 = (*uv_2);
    let _e432 = textureSample(shadowMapTexture, shadowMapSampler, _e431);
    d_13 = _e432.x;
    let _e434 = entersSurface_u0028_();
    if _e434 {
        let _e435 = (*z_1);
        let _e436 = d_13;
        let _e438 = (*range);
        param_26 = ((_e435 - _e436) * _e438);
        let _e440 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e440;
    } else {
        let _e441 = (*z_1);
        let _e442 = d_13;
        local_18 = step(_e441, _e442);
    }
    let _e444 = local_18;
    return _e444;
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
    var phi_552_: bool;
    var phi_559_: bool;

    let _e449 = (*p_5);
    let _e451 = (*p_5);
    edge = min(_e449.xy, (vec2(1f) - _e451.xy));
    let _e457 = edge[0u];
    let _e459 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e457, _e459));
    let _e462 = fade;
    let _e463 = (_e462 == 0f);
    phi_552_ = _e463;
    if !(_e463) {
        let _e466 = (*p_5)[2u];
        phi_552_ = (_e466 < 0f);
    }
    let _e469 = phi_552_;
    phi_559_ = _e469;
    if !(_e469) {
        let _e472 = (*p_5)[2u];
        phi_559_ = (_e472 > 1f);
    }
    let _e475 = phi_559_;
    if _e475 {
        return 1f;
    }
    let _e476 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e476)));
    let _e482 = (*p_5)[2u];
    z_2 = (_e482 - 0.00024f);
    range_1 = 0f;
    let _e487 = unnamed.drawLightProjection[0][2u];
    let _e491 = unnamed.drawLightProjection[1][2u];
    let _e495 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e487, _e491, _e495)), 0.000001f));
    let _e500 = z_2;
    param_27 = _e500;
    let _e501 = (*p_5);
    param_28 = _e501.xy;
    let _e503 = range_1;
    param_29 = _e503;
    let _e504 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e504;
    let _e505 = d_14;
    a_1 = (_e505 * vec2<f32>(0.53f, 1.23f));
    let _e507 = d_14;
    b = (_e507 * vec2<f32>(1.23f, -0.53f));
    let _e509 = (*p_5);
    let _e511 = a_1;
    let _e513 = z_2;
    param_30 = _e513;
    param_31 = (_e509.xy + _e511);
    let _e514 = range_1;
    param_32 = _e514;
    let _e515 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e516 = (*p_5);
    let _e518 = a_1;
    let _e520 = z_2;
    param_33 = _e520;
    param_34 = (_e516.xy - _e518);
    let _e521 = range_1;
    param_35 = _e521;
    let _e522 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e524 = v_2;
    v_2 = (_e524 + (_e515 + _e522));
    let _e526 = (*p_5);
    let _e528 = b;
    let _e530 = z_2;
    param_36 = _e530;
    param_37 = (_e526.xy + _e528);
    let _e531 = range_1;
    param_38 = _e531;
    let _e532 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e533 = (*p_5);
    let _e535 = b;
    let _e537 = z_2;
    param_39 = _e537;
    param_40 = (_e533.xy - _e535);
    let _e538 = range_1;
    param_41 = _e538;
    let _e539 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e541 = v_2;
    v_2 = (_e541 + (_e532 + _e539));
    let _e543 = v_2;
    let _e545 = fade;
    return mix(1f, (_e543 * 0.2f), _e545);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e434 = (*at);
    (*at) = clamp(_e434, 0f, 8f);
    let _e436 = (*at);
    k_1 = min(i32(_e436), 7i);
    let _e439 = k_1;
    if (_e439 == 0i) {
        local_19 = 0f;
    } else {
        let _e441 = k_1;
        if (_e441 <= 4i) {
            let _e443 = k_1;
            let _e446 = (*smokeNear)[(_e443 - 1i)];
            local_20 = _e446;
        } else {
            let _e447 = k_1;
            let _e450 = (*smokeFar)[(_e447 - 5i)];
            local_20 = _e450;
        }
        let _e451 = local_20;
        local_19 = _e451;
    }
    let _e452 = local_19;
    before = _e452;
    let _e453 = k_1;
    if (_e453 < 4i) {
        let _e455 = k_1;
        let _e457 = (*smokeNear)[_e455];
        local_21 = _e457;
    } else {
        let _e458 = k_1;
        let _e461 = (*smokeFar)[(_e458 - 4i)];
        local_21 = _e461;
    }
    let _e462 = local_21;
    smokeAfter = _e462;
    let _e463 = before;
    let _e464 = smokeAfter;
    let _e465 = (*at);
    let _e466 = k_1;
    return exp(-(mix(_e463, _e464, (_e465 - f32(_e466)))));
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
    var phi_2424_: bool;
    var phi_2463_: bool;
    var phi_2474_: bool;

    phi_2424_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e447 = unnamed_1.smokeMap[3i][2u];
        phi_2424_ = (_e447 < 0.5f);
    }
    let _e450 = phi_2424_;
    if _e450 {
        return 1f;
    }
    let _e453 = unnamed_1.smokeMap[2i];
    let _e454 = (*p_6);
    at_1 = dot(_e453, vec4<f32>(_e454.x, _e454.y, _e454.z, 1f));
    let _e462 = unnamed_1.smokeMap[0i];
    let _e463 = (*p_6);
    let _e471 = unnamed_1.smokeMap[1i];
    let _e472 = (*p_6);
    uv_3 = vec2<f32>(dot(_e462, vec4<f32>(_e463.x, _e463.y, _e463.z, 1f)), dot(_e471, vec4<f32>(_e472.x, _e472.y, _e472.z, 1f)));
    let _e479 = at_1;
    let _e480 = (_e479 <= 0f);
    phi_2463_ = _e480;
    if !(_e480) {
        let _e482 = uv_3;
        phi_2463_ = any((_e482 < vec2<f32>(0f, 0f)));
    }
    let _e486 = phi_2463_;
    phi_2474_ = _e486;
    if !(_e486) {
        let _e488 = uv_3;
        let _e492 = unnamed_1.smokeMap[3i][1u];
        phi_2474_ = any((_e488 >= vec2((_e492 - 1f))));
    }
    let _e498 = phi_2474_;
    if _e498 {
        return 1f;
    }
    let _e499 = uv_3;
    a_2 = vec2<i32>(_e499);
    side = vec2<i32>(2i, 1i);
    let _e504 = unnamed_1.smokeMap[3i][0u];
    let _e507 = a_2;
    let _e508 = side;
    corner = (vec2<i32>(i32(_e504), 0i) + (_e507 * _e508));
    let _e511 = uv_3;
    let _e512 = a_2;
    f_2 = (_e511 - vec2<f32>(_e512));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e515 = n_3;
        if (_e515 < 4i) {
            let _e517 = n_3;
            let _e519 = n_3;
            smokeStep = vec2<i32>((_e517 & 1i), (_e519 >> u32(1i)));
            let _e523 = corner;
            let _e524 = smokeStep;
            let _e525 = side;
            texel_1 = (_e523 + (_e524 * _e525));
            let _e529 = smokeStep[0u];
            if (_e529 == 1i) {
                let _e532 = f_2[0u];
                local_22 = _e532;
            } else {
                let _e534 = f_2[0u];
                local_22 = (1f - _e534);
            }
            let _e536 = local_22;
            let _e538 = smokeStep[1u];
            if (_e538 == 1i) {
                let _e541 = f_2[1u];
                local_23 = _e541;
            } else {
                let _e543 = f_2[1u];
                local_23 = (1f - _e543);
            }
            let _e545 = local_23;
            share = (_e536 * _e545);
            let _e547 = share;
            let _e548 = texel_1;
            let _e549 = textureLoad(localLightDataTexture, _e548, 0i);
            let _e551 = smokeNear_1;
            smokeNear_1 = (_e551 + (_e549 * _e547));
            let _e553 = share;
            let _e554 = texel_1;
            let _e556 = textureLoad(localLightDataTexture, (_e554 + vec2<i32>(1i, 0i)), 0i);
            let _e558 = smokeFar_1;
            smokeFar_1 = (_e558 + (_e556 * _e553));
            continue;
        } else {
            break;
        }
        continuing {
            let _e560 = n_3;
            n_3 = (_e560 + 1i);
        }
    }
    let _e562 = smokeNear_1;
    param_42 = _e562;
    let _e563 = smokeFar_1;
    param_43 = _e563;
    let _e564 = at_1;
    param_44 = _e564;
    let _e565 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e565;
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
    var phi_2160_: bool;
    var phi_2167_: bool;
    var phi_2174_: bool;

    phi_2160_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e441 = (*layer)[1u];
        phi_2160_ = (_e441 <= 0f);
    }
    let _e444 = phi_2160_;
    phi_2167_ = _e444;
    if !(_e444) {
        let _e447 = (*map)[3u];
        phi_2167_ = (_e447 <= 0f);
    }
    let _e450 = phi_2167_;
    phi_2174_ = _e450;
    if !(_e450) {
        let _e453 = (*l_1)[1u];
        phi_2174_ = (_e453 <= 0.01f);
    }
    let _e456 = phi_2174_;
    if _e456 {
        return 1f;
    }
    let _e458 = (*p_7)[1u];
    let _e460 = (*layer)[0u];
    let _e463 = (*layer)[1u];
    h = max(((_e458 - _e460) / _e463), 0f);
    let _e466 = h;
    if (_e466 >= 1f) {
        return 1f;
    }
    let _e468 = (*p_7);
    let _e470 = (*l_1);
    let _e473 = (*layer)[0u];
    let _e475 = (*p_7)[1u];
    let _e478 = (*l_1)[1u];
    let _e482 = (*layer);
    let _e486 = (*map)[0u];
    at_2 = ((((_e468.xz + (_e470.xz * ((_e473 - _e475) / _e478))) - _e482.zw) * _e486) - vec2(0.5f));
    let _e490 = at_2;
    side_1 = abs(((_e490 / vec2(127.5f)) - vec2(1f)));
    let _e497 = side_1[0u];
    let _e499 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e497, _e499)));
    let _e504 = (*map)[2u];
    light_2 = _e504;
    let _e505 = inside;
    if (_e505 > 0f) {
        let _e507 = at_2;
        let _e510 = (*map)[1u];
        texel_2 = (vec2<i32>(_e507) + vec2<i32>(i32(_e510), 0i));
        let _e514 = at_2;
        f_3 = fract(_e514);
        let _e516 = texel_2;
        let _e517 = textureLoad(localLightDataTexture, _e516, 0i);
        let _e518 = texel_2;
        let _e520 = textureLoad(localLightDataTexture, (_e518 + vec2<i32>(1i, 0i)), 0i);
        let _e522 = f_3[0u];
        let _e525 = texel_2;
        let _e527 = textureLoad(localLightDataTexture, (_e525 + vec2<i32>(0i, 1i)), 0i);
        let _e528 = texel_2;
        let _e530 = textureLoad(localLightDataTexture, (_e528 + vec2<i32>(1i, 1i)), 0i);
        let _e532 = f_3[0u];
        let _e536 = f_3[1u];
        depth_1 = mix(mix(_e517, _e520, vec4(_e522)), mix(_e527, _e530, vec4(_e532)), vec4(_e536));
        let _e539 = h;
        part = i32((4f * _e539));
        let _e542 = light_2;
        let _e543 = part;
        let _e545 = depth_1[_e543];
        let _e546 = part;
        if (_e546 < 3i) {
            let _e548 = part;
            let _e551 = depth_1[(_e548 + 1i)];
            local_24 = _e551;
        } else {
            local_24 = 0f;
        }
        let _e552 = local_24;
        let _e553 = h;
        let _e559 = inside;
        light_2 = mix(_e542, exp(-(mix(_e545, _e552, fract((4f * _e553))))), _e559);
    }
    let _e561 = light_2;
    let _e563 = (*map)[3u];
    return mix(1f, _e561, _e563);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e429 = (*v_3);
    let _e430 = (*v_3);
    length2_ = dot(_e429, _e430);
    let _e432 = length2_;
    if (_e432 > 0.00000000000000000001f) {
        let _e434 = (*v_3);
        let _e435 = length2_;
        local_25 = (_e434 * inverseSqrt(_e435));
    } else {
        let _e438 = (*fallback);
        local_25 = _e438;
    }
    let _e439 = local_25;
    return _e439;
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
    var phi_2856_: bool;

    let _e467 = unnamed.sun;
    param_45 = _e467.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e469 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e469;
    let _e470 = world_1;
    param_47 = _e470;
    let _e471 = l_2;
    param_48 = _e471;
    let _e473 = unnamed_1.cloudLayer;
    param_49 = _e473;
    let _e475 = unnamed_1.cloudMap;
    param_50 = _e475;
    let _e476 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e476;
    let _e477 = world_1;
    let _e478 = smokeBall;
    let _e482 = smokeBall[3u];
    let _e483 = l_2;
    param_51 = ((_e477 + _e478.xyz) + (_e483 * _e482));
    let _e486 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e487 = clouds;
    clouds = (_e487 * _e486);
    phi_2856_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e492 = unnamed_1.cascadeView[3u];
        phi_2856_ = (_e492 < 0.5f);
    }
    let _e495 = phi_2856_;
    if _e495 {
        let _e497 = unnamed.drawLightProjection;
        let _e498 = world_1;
        let _e499 = surfaceNormal_1;
        let _e501 = (_e498 + (_e499 * 0.022f));
        shadowCoord = (_e497 * vec4<f32>(_e501.x, _e501.y, _e501.z, 1f)).xyz;
        let _e508 = shadowCoord;
        let _e512 = ((_e508.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e512.x;
        shadowCoord[1u] = _e512.y;
        let _e517 = entersSurface_u0028_();
        if _e517 {
            let _e519 = unnamed.drawLightProjection;
            let _e520 = world_1;
            let _e521 = shadowOffset;
            let _e522 = (_e520 + _e521);
            param_52 = (((_e519 * vec4<f32>(_e522.x, _e522.y, _e522.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e531 = visibility_u0028_vf3_u003b((&param_52));
            let _e532 = clouds;
            return (_e531 * _e532);
        }
        let _e534 = (*through);
        if (_e534 > 0f) {
            let _e536 = shadowCoord;
            let _e538 = unnamed.drawLightProjection;
            let _e539 = l_2;
            let _e540 = (*through);
            let _e541 = (_e539 * _e540);
            param_53 = (_e536 + ((_e538 * vec4<f32>(_e541.x, _e541.y, _e541.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e550 = visibility_u0028_vf3_u003b((&param_53));
            let _e551 = clouds;
            return (_e550 * _e551);
        }
        let _e553 = shadowCoord;
        param_54 = _e553;
        let _e554 = visibility_u0028_vf3_u003b((&param_54));
        let _e555 = clouds;
        return (_e554 * _e555);
    }
    let _e557 = (*n_4);
    let _e558 = l_2;
    if (dot(_e557, _e558) < 0f) {
        let _e561 = (*n_4);
        local_26 = -(_e561);
    } else {
        let _e563 = (*n_4);
        local_26 = _e563;
    }
    let _e564 = local_26;
    b_1 = _e564;
    let _e565 = entersSurface_u0028_();
    lightEnters_1 = _e565;
    let _e566 = lightEnters_1;
    if _e566 {
        let _e567 = world_1;
        let _e568 = shadowOffset;
        param_55 = (_e567 + _e568);
        let _e570 = l_2;
        param_56 = _e570;
        let _e571 = (*dpdx_3);
        param_57 = _e571;
        let _e572 = (*dpdy_3);
        param_58 = _e572;
        let _e573 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e574 = clouds;
        return (_e573 * _e574);
    }
    let _e576 = (*through);
    if (_e576 > 0f) {
        let _e578 = world_1;
        let _e579 = l_2;
        let _e580 = (*through);
        param_59 = (_e578 + (_e579 * _e580));
        let _e583 = b_1;
        param_60 = _e583;
        let _e584 = (*dpdx_3);
        param_61 = _e584;
        let _e585 = (*dpdy_3);
        param_62 = _e585;
        let _e586 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e587 = clouds;
        return (_e586 * _e587);
    }
    let _e589 = world_1;
    param_63 = _e589;
    let _e590 = b_1;
    param_64 = _e590;
    let _e591 = (*dpdx_3);
    param_65 = _e591;
    let _e592 = (*dpdy_3);
    param_66 = _e592;
    let _e593 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e593;
    let _e594 = mapped;
    if (_e594 > 0f) {
        let _e596 = mapped;
        let _e597 = world_1;
        param_67 = _e597;
        let _e598 = b_1;
        param_68 = _e598;
        let _e599 = l_2;
        param_69 = _e599;
        let _e600 = (*dpdx_3);
        param_70 = _e600;
        let _e601 = (*dpdy_3);
        param_71 = _e601;
        let _e602 = (*depthSlope_1);
        param_72 = _e602;
        let _e603 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e605 = clouds;
        local_27 = ((_e596 * _e603) * _e605);
    } else {
        local_27 = 0f;
    }
    let _e607 = local_27;
    return _e607;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e426 = (*c_2);
    (*c_2) = clamp(_e426, vec3(0f), vec3(1f));
    let _e430 = (*c_2);
    let _e435 = (*c_2);
    let _e437 = (*c_2);
    return select(((pow(_e430, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e435 * 12.92f), (_e437 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e429 = unnamed_1.bakedLight[0i];
    let _e432 = (*x);
    let _e433 = (*y);
    let _e436 = textureLoad(environmentMapTexture, (vec2<i32>(_e429.xy) + vec2<i32>(_e432, _e433)), 0i);
    return _e436;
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
    var phi_4899_: bool;
    var phi_4906_: bool;

    let _e448 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e448.xyz);
    phi_4899_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e455 = unnamed_1.bakedLight[0i][2u];
        phi_4899_ = (_e455 < 0.5f);
    }
    let _e458 = phi_4899_;
    phi_4906_ = _e458;
    if !(_e458) {
        let _e461 = count_2[0u];
        phi_4906_ = (_e461 < 1i);
    }
    let _e464 = phi_4906_;
    if _e464 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e465 = world_1;
    let _e468 = unnamed_1.bakedLight[1i];
    let _e473 = unnamed_1.bakedLight[2i];
    cell = ((_e465 - _e468.xyz) / _e473.xyz);
    let _e476 = count_2;
    last = vec3<f32>((_e476 - vec3(1i)));
    let _e480 = cell;
    let _e482 = cell;
    let _e483 = last;
    beyond = max(-(_e480), (_e482 - _e483));
    let _e487 = beyond[0u];
    let _e489 = beyond[1u];
    let _e491 = beyond[2u];
    if (max(_e487, max(_e489, _e491)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e495 = cell;
    let _e499 = last;
    at_3 = vec3<i32>(clamp(floor((_e495 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e499));
    let _e505 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e505) / 8i);
    let _e509 = at_3[2u];
    let _e511 = count_2[1u];
    let _e514 = at_3[1u];
    let _e517 = count_2[0u];
    let _e520 = at_3[0u];
    index = ((((_e509 * _e511) + _e514) * _e517) + _e520);
    let _e522 = index;
    let _e523 = columns;
    x_1 = ((_e522 - (i32(floor((f32(_e522) / f32(_e523)))) * _e523)) * 8i);
    let _e535 = unnamed_1.bakedLight[1i][3u];
    let _e537 = index;
    let _e538 = columns;
    y_1 = (i32(_e535) + ((_e537 / _e538) * 9i));
    let _e542 = x_1;
    param_73 = (_e542 + 3i);
    let _e544 = y_1;
    param_74 = _e544;
    let _e545 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e545.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e548 = (*n_5);
    across = vec4<f32>(1f, _e548.x, _e548.y, _e548.z);
    let _e553 = x_1;
    param_75 = _e553;
    let _e554 = y_1;
    param_76 = _e554;
    let _e555 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e556 = across;
    let _e558 = x_1;
    param_77 = (_e558 + 1i);
    let _e560 = y_1;
    param_78 = _e560;
    let _e561 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e562 = across;
    let _e564 = x_1;
    param_79 = (_e564 + 2i);
    let _e566 = y_1;
    param_80 = _e566;
    let _e567 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e568 = across;
    light_3 = vec3<f32>(dot(_e555, _e556), dot(_e561, _e562), dot(_e567, _e568));
    let _e571 = light_3;
    let _e575 = unnamed_1.skyLight[1i];
    let _e580 = unnamed.sun[3u];
    param_81 = ((max(_e571, vec3<f32>(0f, 0f, 0f)) * _e575.xyz) * _e580);
    let _e582 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e582;
}

fn debugDraw_u0028_() -> i32 {
    let _e426 = surfaceMode[2u];
    return i32(_e426);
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
    let _e440 = (*view);
    if (_e440 == 1i) {
        let _e442 = (*base);
        param_82 = _e442;
        let _e443 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e443;
    } else {
        let _e444 = (*view);
        if (_e444 == 2i) {
            let _e446 = (*n_6);
            c_3 = clamp(((_e446 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e453 = (*view);
            if (_e453 == 3i) {
                let _e455 = (*roughness);
                c_3 = vec3(_e455);
            } else {
                let _e457 = (*view);
                if (_e457 == 4i) {
                    let _e459 = world_1;
                    let _e461 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e459, _e461.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e470 = (*view);
                    if (_e470 == 5i) {
                        let _e472 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e472 + 1i)) * 10368889u) & 16777215u);
                        let _e477 = id;
                        let _e481 = id;
                        let _e486 = id;
                        c_3 = (vec3<f32>(f32((_e477 >> u32(16i))), f32(((_e481 >> u32(8i)) & 255u)), f32((_e486 & 255u))) / vec3(255f));
                    } else {
                        let _e492 = (*view);
                        if (_e492 == 6i) {
                            let _e494 = (*direct);
                            param_83 = _e494;
                            let _e495 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e495;
                        } else {
                            let _e496 = (*view);
                            if (_e496 == 7i) {
                                let _e498 = (*indirect);
                                param_84 = _e498;
                                let _e499 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e499;
                            } else {
                                let _e500 = (*view);
                                if (_e500 == 8i) {
                                    let _e502 = (*reflection);
                                    param_85 = _e502;
                                    let _e503 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e503;
                                } else {
                                    let _e504 = (*view);
                                    if (_e504 == 9i) {
                                        let _e506 = (*shadow);
                                        c_3 = vec3(_e506);
                                    } else {
                                        let _e508 = (*view);
                                        if (_e508 == 12i) {
                                            let _e510 = (*n_6);
                                            param_86 = _e510;
                                            let _e511 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e511;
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
    let _e512 = c_3;
    return vec4<f32>(_e512.x, _e512.y, _e512.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e430 = unnamed.sun[3u];
    let _e431 = (*c_4);
    (*c_4) = (_e431 * _e430);
    let _e433 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e433 - vec3(0.68f)));
    let _e437 = (*c_4);
    let _e439 = toe;
    let _e441 = toe;
    (*c_4) = (min(_e437, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e439 * 0.34f) / (_e441 + vec3(0.34f))));
    let _e446 = (*c_4);
    (*c_4) = (((_e446 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e452 = (*c_4);
    let _e455 = (*c_4);
    (*c_4) = mix(vec3(dot(_e452, vec3<f32>(0.24f, 0.67f, 0.09f))), _e455, vec3(1.11f));
    let _e459 = (*c_4)[2u];
    let _e463 = (*c_4);
    (*c_4) = (_e463 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e459))));
    let _e465 = (*c_4);
    let _e466 = (*ndc_1);
    let _e467 = (*ndc_1);
    return (_e465 * (1f - (0.105f * dot(_e466, _e467))));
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

    let _e438 = (*dir)[1u];
    up = max(_e438, 0f);
    let _e441 = unnamed.fog;
    let _e443 = up;
    c_5 = mix(_e441.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e443)));
    let _e447 = c_5;
    let _e448 = up;
    c_5 = mix(_e447, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e448)));
    let _e452 = (*light_4);
    halo = pow(_e452, 9f);
    let _e454 = halo;
    let _e456 = c_5;
    c_5 = (_e456 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e454));
    let _e458 = (*dir);
    let _e460 = up;
    let _e466 = unnamed.camera[3u];
    st = ((_e458.xz * (1.65f / (_e460 + 0.085f))) + vec2<f32>((_e466 * 0.009f), 0f));
    let _e470 = st;
    param_87 = _e470;
    let _e471 = noise2_u0028_vf2_u003b((&param_87));
    let _e473 = st;
    param_88 = (_e473 * 2.15f);
    let _e475 = noise2_u0028_vf2_u003b((&param_88));
    let _e478 = st;
    param_89 = (_e478 * 5.2f);
    let _e480 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e471) + (0.29f * _e475)) + (0.16f * _e480));
    let _e483 = cloud;
    let _e485 = up;
    cover = (smoothstep(0.48f, 0.72f, _e483) * smoothstep(0.015f, 0.19f, _e485));
    let _e488 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e488)));
    let _e492 = c_5;
    let _e493 = cloudTint;
    let _e494 = halo;
    let _e497 = cover;
    c_5 = mix(_e492, (_e493 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e494)), vec3((_e497 * 0.85f)));
    let _e501 = (*light_4);
    let _e504 = (*light_4);
    let _e509 = c_5;
    c_5 = (_e509 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e501, 74f) * 0.55f) + (0.62f * pow(_e504, 580f)))));
    let _e511 = c_5;
    let _e512 = (*light_4);
    return (_e511 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e512)));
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

    let _e434 = screenPosition[3u];
    reach_1 = _e434;
    let _e435 = reach_1;
    if (_e435 <= 0f) {
        return 1f;
    }
    let _e437 = screenPosition;
    let _e440 = screenPosition[2u];
    ndc_2 = (_e437.xy / vec2(_e440));
    let _e443 = ndc_2;
    uv_4 = ((_e443 * 0.5f) + vec2(0.5f));
    let _e448 = uv_4[1u];
    uv_4[1u] = (1f - _e448);
    let _e451 = uv_4;
    let _e452 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e451, 0f);
    d_15 = _e452.x;
    let _e454 = d_15;
    if (_e454 <= 0f) {
        return 1f;
    }
    let _e457 = unnamed_1.cameraInverse;
    let _e458 = ndc_2;
    let _e459 = d_15;
    hit_1 = (_e457 * vec4<f32>(_e458.x, _e458.y, _e459, 1f));
    let _e465 = hit_1[3u];
    let _e466 = hit_1;
    let _e469 = (_e466.xyz / vec3(_e465));
    hit_1[0u] = _e469.x;
    hit_1[1u] = _e469.y;
    hit_1[2u] = _e469.z;
    let _e476 = hit_1;
    let _e478 = world_1;
    behind = (_e476.xyz - _e478);
    let _e480 = behind;
    let _e481 = world_1;
    let _e483 = unnamed.camera;
    if (dot(_e480, (_e481 - _e483.xyz)) > 0f) {
        let _e488 = behind;
        local_28 = length(_e488);
    } else {
        local_28 = 0f;
    }
    let _e490 = local_28;
    gap_2 = _e490;
    let _e491 = reach_1;
    let _e492 = gap_2;
    return smoothstep(0f, _e491, _e492);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e426 = surfaceMode[3u];
    return i32(_e426);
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

    let _e436 = unnamed.fog[3u];
    if (_e436 <= 0f) {
        let _e438 = (*c_6);
        return _e438;
    }
    let _e439 = world_1;
    let _e441 = unnamed.camera;
    path = (_e439 - _e441.xyz);
    let _e444 = path;
    dist = length(_e444);
    let _e446 = path;
    let _e447 = dist;
    let _e452 = unnamed.sun;
    light_5 = max(0f, dot((_e446 / vec3(max(_e447, 0.001f))), _e452.xyz));
    let _e458 = unnamed.fog[3u];
    let _e460 = dist;
    let _e465 = world_1[1u];
    air = (1f - exp(((-(_e458) * max(0f, (_e460 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e465 * 0.05f)), 0f, 1f))))));
    let _e474 = light_5;
    param_90 = _e474;
    let _e475 = hazeColor_u0028_f1_u003b((&param_90));
    let _e476 = light_5;
    param_91 = _e476;
    let _e477 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e475 + _e477);
    let _e479 = (*c_6);
    let _e480 = airColor;
    param_92 = _e480;
    let _e481 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e482 = air;
    return mix(_e479, _e481, vec3(_e482));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e431 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e431);
    let _e433 = side_2;
    let _e435 = (*at_4);
    (*at_4) = (_e435 & vec2((_e433 - 1i)));
    let _e438 = (*layer_1);
    let _e439 = side_2;
    let _e445 = (*at_4)[0u];
    let _e450 = (*at_4)[1u];
    let _e452 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e438 * (_e439 >> u32(2i)))) + (_e445 >> u32(2i))), _e450), 0i);
    let _e454 = (*at_4)[0u];
    let _e455 = (_e454 & 3i);
    return select(select(select(_e452[0i], _e452[1i], (1i == _e455)), _e452[2i], (2i == _e455)), _e452[3i], (3i == _e455));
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
    var phi_3232_: bool;

    let _e446 = (*layer_2);
    if (_e446 == 0i) {
        let _e451 = unnamed_1.rainMap[2i][2u];
        local_29 = _e451;
    } else {
        let _e455 = unnamed_1.rainMap[2i][3u];
        local_29 = _e455;
    }
    let _e456 = local_29;
    if (_e456 < 0.5f) {
        return 0f;
    }
    let _e458 = (*layer_2);
    let _e461 = unnamed_1.rainMap[_e458];
    window = _e461;
    let _e462 = (*p_8);
    let _e464 = window;
    let _e467 = (*p_8)[1u];
    let _e473 = unnamed_1.rainMap[2i][0u];
    let _e476 = (*n_7);
    at_5 = ((((_e462.xz + (_e464.zw * _e467)) / vec2(_e473)) + (_e476.xz * 1.5f)) - vec2(0.5f));
    let _e483 = (*p_8)[1u];
    let _e487 = unnamed_1.rainMap[2i][0u];
    let _e490 = (*n_7)[1u];
    height = (_e483 + ((1.5f * _e487) * _e490));
    let _e493 = at_5;
    first = floor(_e493);
    let _e495 = first;
    let _e496 = window;
    inside_1 = (_e495 - _e496.xy);
    let _e499 = inside_1;
    let _e501 = any((_e499 < vec2<f32>(0f, 0f)));
    phi_3232_ = _e501;
    if !(_e501) {
        let _e503 = inside_1;
        let _e507 = unnamed_1.rainMap[2i][1u];
        phi_3232_ = any((_e503 >= vec2((_e507 - 1f))));
    }
    let _e513 = phi_3232_;
    if _e513 {
        return 0f;
    }
    let _e514 = first;
    texel_3 = vec2<i32>(_e514);
    let _e516 = at_5;
    let _e517 = first;
    f_4 = (_e516 - _e517);
    let _e519 = texel_3;
    param_93 = _e519;
    let _e520 = (*layer_2);
    param_94 = _e520;
    let _e521 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e522 = texel_3;
    param_95 = (_e522 + vec2<i32>(1i, 0i));
    let _e524 = (*layer_2);
    param_96 = _e524;
    let _e525 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e526 = texel_3;
    param_97 = (_e526 + vec2<i32>(0i, 1i));
    let _e528 = (*layer_2);
    param_98 = _e528;
    let _e529 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e530 = texel_3;
    param_99 = (_e530 + vec2<i32>(1i, 1i));
    let _e532 = (*layer_2);
    param_100 = _e532;
    let _e533 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e521, _e525, _e529, _e533);
    let _e535 = above;
    let _e536 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e535 > vec4(_e536)));
    let _e541 = covered[0u];
    let _e543 = covered[1u];
    let _e545 = f_4[0u];
    let _e548 = covered[2u];
    let _e550 = covered[3u];
    let _e552 = f_4[0u];
    let _e555 = f_4[1u];
    return mix(mix(_e541, _e543, _e545), mix(_e548, _e550, _e552), _e555);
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

    let _e439 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e439);
    let _e443 = unnamed_1.weatherData[2i];
    let _e448 = unnamed_1.weatherData[3i][3u];
    slant = (_e443.xy / vec2(max(_e448, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e452 = i_2;
        if (_e452 < 8i) {
            let _e454 = i_2;
            let _e455 = count_3;
            if (_e454 >= _e455) {
                break;
            }
            let _e457 = i_2;
            let _e462 = unnamed_1.weatherData[(4i + (2i * _e457))];
            lo_1 = _e462.xyz;
            let _e464 = i_2;
            let _e469 = unnamed_1.weatherData[(5i + (2i * _e464))];
            hi_1 = _e469.xyz;
            let _e472 = lo_1[1u];
            let _e474 = (*p_9)[1u];
            h_1 = (_e472 - _e474);
            let _e476 = h_1;
            if (_e476 < 0f) {
                continue;
            }
            let _e478 = (*p_9);
            let _e480 = slant;
            let _e481 = h_1;
            q_14 = (_e478.xz - (_e480 * _e481));
            let _e485 = q_14[0u];
            let _e487 = lo_1[0u];
            let _e490 = hi_1[0u];
            let _e492 = q_14[0u];
            let _e496 = q_14[1u];
            let _e498 = lo_1[2u];
            let _e501 = hi_1[2u];
            let _e503 = q_14[1u];
            inside_2 = min(min((_e485 - _e487), (_e490 - _e492)), min((_e496 - _e498), (_e501 - _e503)));
            let _e507 = h_1;
            edge_1 = (0.08f + (0.03f * _e507));
            let _e510 = cover_1;
            let _e511 = edge_1;
            let _e513 = edge_1;
            let _e514 = inside_2;
            cover_1 = max(_e510, smoothstep(-(_e511), _e513, _e514));
            continue;
        } else {
            break;
        }
        continuing {
            let _e517 = i_2;
            i_2 = (_e517 + 1i);
        }
    }
    let _e519 = cover_1;
    return _e519;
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

    let _e441 = unnamed_1.weatherData[1i][2u];
    flash = _e441;
    let _e442 = flash;
    if (NO_WEATHER || (_e442 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e445 = world_1;
    param_101 = _e445;
    let _e446 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e447 = surfaceNormal_1;
    param_102 = _e447;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e448 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e449 = world_1;
    param_104 = _e449;
    param_105 = _e448;
    param_106 = 0i;
    let _e450 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e446, _e450);
    let _e452 = cover_2;
    open = (1f - (0.75f * _e452));
    let _e455 = flash;
    let _e456 = open;
    let _e460 = unnamed_1.weatherData[3i];
    let _e463 = (*base_1);
    let _e465 = (*metallic);
    let _e468 = (*ao);
    let _e471 = (*n_8)[1u];
    return (((((_e460.xyz * (_e455 * _e456)) * _e463) * (1f - _e465)) * _e468) * (0.35f + (0.65f * max(_e471, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e427 = (*uv_5);
    let _e428 = (*pitch);
    let _e433 = (*pitch);
    return ((vec2(1f) + (_e427 * (_e428 - 2f))) / vec2(_e433));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_3958_: bool;

    let _e427 = (*ray);
    a_3 = abs(_e427);
    let _e430 = a_3[0u];
    let _e432 = a_3[1u];
    let _e433 = (_e430 >= _e432);
    phi_3958_ = _e433;
    if _e433 {
        let _e435 = a_3[0u];
        let _e437 = a_3[2u];
        phi_3958_ = (_e435 >= _e437);
    }
    let _e440 = phi_3958_;
    if _e440 {
        let _e442 = (*ray)[0u];
        return select(1i, 0i, (_e442 >= 0f));
    }
    let _e446 = a_3[1u];
    let _e448 = a_3[2u];
    if (_e446 >= _e448) {
        let _e451 = (*ray)[1u];
        return select(3i, 2i, (_e451 >= 0f));
    }
    let _e455 = (*ray)[2u];
    return select(5i, 4i, (_e455 >= 0f));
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

    let _e435 = (*d_16);
    param_107 = _e435;
    let _e436 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e436;
    let _e437 = face;
    if (_e437 < 2i) {
        let _e439 = face;
        if (_e439 == 0i) {
            let _e442 = (*d_16)[2u];
            local_30 = -(_e442);
        } else {
            let _e445 = (*d_16)[2u];
            local_30 = _e445;
        }
        let _e446 = local_30;
        let _e448 = (*d_16)[1u];
        let _e452 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e446, -(_e448)) / vec2(abs(_e452)));
    } else {
        let _e456 = face;
        if (_e456 < 4i) {
            let _e459 = (*d_16)[0u];
            let _e460 = face;
            if (_e460 == 2i) {
                let _e463 = (*d_16)[2u];
                local_31 = _e463;
            } else {
                let _e465 = (*d_16)[2u];
                local_31 = -(_e465);
            }
            let _e467 = local_31;
            let _e470 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e459, _e467) / vec2(abs(_e470)));
        } else {
            let _e474 = face;
            if (_e474 == 4i) {
                let _e477 = (*d_16)[0u];
                local_32 = _e477;
            } else {
                let _e479 = (*d_16)[0u];
                local_32 = -(_e479);
            }
            let _e481 = local_32;
            let _e483 = (*d_16)[1u];
            let _e487 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e481, -(_e483)) / vec2(abs(_e487)));
        }
    }
    let _e491 = face;
    let _e494 = st_1;
    param_108 = ((_e494 * 0.5f) + vec2(0.5f));
    let _e498 = (*pitch_1);
    param_109 = _e498;
    let _e499 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e491), 0f) + _e499);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, d_17: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_3: f32;
    var top: f32;
    var i_3: i32;
    var at_6: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e435 = (*area_1)[2u];
    side_3 = _e435;
    top = 0f;
    i_3 = 0i;
    loop {
        let _e436 = i_3;
        let _e437 = (*level);
        if (_e436 < _e437) {
            let _e439 = side_3;
            let _e441 = top;
            top = (_e441 + (_e439 + 2f));
            let _e443 = side_3;
            side_3 = max((0.5f * _e443), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e446 = i_3;
            i_3 = (_e446 + 1i);
        }
    }
    let _e448 = side_3;
    let _e450 = (*d_17);
    param_110 = _e450;
    param_111 = (_e448 + 2f);
    let _e451 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    let _e452 = side_3;
    at_6 = (_e451 * (_e452 + 2f));
    let _e455 = (*area_1);
    let _e458 = at_6[0u];
    let _e460 = at_6[1u];
    let _e461 = top;
    let _e465 = textureDimensions(environmentMapTexture, 0i);
    let _e469 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e455.xy + vec2<f32>(_e458, (_e460 + _e461))) / vec2<f32>(vec2<i32>(_e465))), 0f);
    return _e469;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var sum: vec4<f32>;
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
    var bend: f32;
    var arc: f32;
    var steps: i32;
    var open_1: bool;
    var param_112: vec4<f32>;
    var param_113: vec3<f32>;
    var param_114: i32;
    var hidden: bool;
    var last_1: f32;
    var hit_2: f32;
    var texel_4: f32;
    var edge_2: f32;
    var gap_3: f32;
    var there: f32;
    var run: f32;
    var at_7: vec3<f32>;
    var k_2: i32;
    var angle: f32;
    var d_18: vec3<f32>;
    var far: f32;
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
    var blur: f32;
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
    var phi_7459_: bool;
    var phi_7806_: bool;

    sum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e493 = sum;
        return _e493;
    }
    let _e497 = unnamed_1.liveProbes[0i][0u];
    count_4 = i32(_e497);
    i_4 = 0i;
    loop {
        let _e499 = i_4;
        if (_e499 < 4i) {
            let _e501 = i_4;
            let _e502 = count_4;
            let _e503 = (_e501 >= _e502);
            phi_7459_ = _e503;
            if !(_e503) {
                let _e506 = sum[3u];
                phi_7459_ = (_e506 >= 1f);
            }
            let _e509 = phi_7459_;
            if _e509 {
                break;
            }
            let _e510 = i_4;
            let _e515 = unnamed_1.liveProbes[(1i + (3i * _e510))];
            shape = _e515;
            let _e516 = i_4;
            let _e521 = unnamed_1.liveProbes[(2i + (3i * _e516))];
            size_2 = _e521;
            let _e522 = i_4;
            let _e527 = unnamed_1.liveProbes[(3i + (3i * _e522))];
            area_2 = _e527;
            let _e528 = size_2;
            let _e530 = world_1;
            let _e531 = shape;
            inside_3 = (_e528.xyz - abs((_e530 - _e531.xyz)));
            let _e537 = inside_3[0u];
            let _e539 = inside_3[1u];
            let _e541 = inside_3[2u];
            margin = min(_e537, min(_e539, _e541));
            let _e544 = margin;
            if (_e544 <= 0f) {
                continue;
            }
            let _e547 = shape[3u];
            if (_e547 > 0f) {
                let _e549 = margin;
                let _e551 = shape[3u];
                local_33 = min((_e549 / _e551), 1f);
            } else {
                local_33 = 1f;
            }
            let _e554 = local_33;
            let _e556 = sum[3u];
            w = min(_e554, (1f - _e556));
            let _e559 = world_1;
            let _e560 = shape;
            from_ = (_e559 - _e560.xyz);
            let _e563 = from_;
            let _e564 = (*n_9);
            let _e565 = from_;
            start_1 = (_e563 + (_e564 * (0.02f + (0.01f * length(_e565)))));
            let _e571 = start_1;
            away_1 = length(_e571);
            let _e573 = start_1;
            let _e574 = away_1;
            side_4 = (_e573 / vec3(_e574));
            let _e577 = (*r);
            let _e578 = (*r);
            let _e579 = side_4;
            let _e581 = side_4;
            across_1 = (_e577 - (_e581 * dot(_e578, _e579)));
            let _e584 = across_1;
            bend = length(_e584);
            let _e586 = bend;
            let _e587 = (*r);
            let _e588 = side_4;
            arc = atan2(_e586, dot(_e587, _e588));
            let _e591 = bend;
            let _e593 = across_1;
            across_1 = (_e593 / vec3(max(_e591, 0.0001f)));
            let _e596 = arc;
            steps = i32(clamp(ceil((_e596 * 14f)), 2f, 40f));
            let _e601 = away_1;
            let _e602 = area_2;
            param_112 = _e602;
            let _e603 = side_4;
            param_113 = _e603;
            param_114 = 0i;
            let _e604 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
            open_1 = ((_e601 * _e604.w) < 1.04f);
            let _e608 = open_1;
            hidden = !(_e608);
            last_1 = 0f;
            hit_2 = -1f;
            let _e611 = area_2[2u];
            texel_4 = (3f / _e611);
            edge_2 = 0f;
            gap_3 = 1000000000000000000000000000000f;
            there = 0f;
            run = 0f;
            let _e613 = (*r);
            at_7 = _e613;
            k_2 = 1i;
            loop {
                let _e614 = k_2;
                if (_e614 <= 40i) {
                    let _e616 = k_2;
                    let _e617 = steps;
                    if (_e616 > _e617) {
                        break;
                    }
                    let _e619 = arc;
                    let _e620 = k_2;
                    let _e623 = steps;
                    angle = ((_e619 * f32(_e620)) / f32(_e623));
                    let _e626 = angle;
                    let _e628 = side_4;
                    let _e630 = angle;
                    let _e632 = across_1;
                    d_18 = ((_e628 * cos(_e626)) + (_e632 * sin(_e630)));
                    let _e635 = away_1;
                    let _e636 = bend;
                    let _e638 = arc;
                    let _e639 = angle;
                    far = ((_e635 * _e636) / max(sin((_e638 - _e639)), 0.00001f));
                    let _e644 = far;
                    let _e645 = area_2;
                    param_115 = _e645;
                    let _e646 = d_18;
                    param_116 = _e646;
                    param_117 = 0i;
                    let _e647 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_115), (&param_116), (&param_117));
                    if ((_e644 * _e647.w) <= 1.02f) {
                        open_1 = true;
                        hidden = false;
                        let _e651 = d_18;
                        at_7 = _e651;
                    } else {
                        let _e652 = open_1;
                        if _e652 {
                            let _e653 = last_1;
                            lo_2 = _e653;
                            let _e654 = angle;
                            hi_2 = _e654;
                            b_2 = 0i;
                            loop {
                                let _e655 = b_2;
                                if (_e655 < 5i) {
                                    let _e657 = lo_2;
                                    let _e658 = hi_2;
                                    mid = (0.5f * (_e657 + _e658));
                                    let _e661 = mid;
                                    let _e663 = side_4;
                                    let _e665 = mid;
                                    let _e667 = across_1;
                                    d_18 = ((_e663 * cos(_e661)) + (_e667 * sin(_e665)));
                                    let _e670 = away_1;
                                    let _e671 = bend;
                                    let _e673 = area_2;
                                    param_118 = _e673;
                                    let _e674 = d_18;
                                    param_119 = _e674;
                                    param_120 = 0i;
                                    let _e675 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_118), (&param_119), (&param_120));
                                    let _e678 = arc;
                                    let _e679 = mid;
                                    if (((_e670 * _e671) * _e675.w) > sin((_e678 - _e679))) {
                                        let _e683 = mid;
                                        hi_2 = _e683;
                                    } else {
                                        let _e684 = mid;
                                        lo_2 = _e684;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e685 = b_2;
                                    b_2 = (_e685 + 1i);
                                }
                            }
                            let _e687 = hi_2;
                            let _e688 = texel_4;
                            let _e691 = side_4;
                            let _e693 = hi_2;
                            let _e694 = texel_4;
                            let _e697 = across_1;
                            let _e700 = area_2;
                            param_121 = _e700;
                            param_122 = ((_e691 * cos((_e687 + _e688))) + (_e697 * sin((_e693 + _e694))));
                            param_123 = 0i;
                            let _e701 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_121), (&param_122), (&param_123));
                            beyond_1 = _e701.w;
                            let _e703 = away_1;
                            let _e704 = hi_2;
                            let _e707 = arc;
                            let _e708 = hi_2;
                            run = ((_e703 * sin(_e704)) / max(sin((_e707 - _e708)), 0.00001f));
                            let _e713 = hi_2;
                            let _e714 = texel_4;
                            let _e717 = side_4;
                            let _e719 = hi_2;
                            let _e720 = texel_4;
                            let _e723 = across_1;
                            at_7 = ((_e717 * cos((_e713 - _e714))) + (_e723 * sin((_e719 - _e720))));
                            let _e726 = area_2;
                            param_124 = _e726;
                            let _e727 = at_7;
                            param_125 = _e727;
                            param_126 = 0i;
                            let _e728 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_124), (&param_125), (&param_126));
                            let _e730 = beyond_1;
                            if (_e728.w > (0.85f * _e730)) {
                                let _e733 = hi_2;
                                let _e735 = side_4;
                                let _e737 = hi_2;
                                let _e739 = across_1;
                                at_7 = ((_e735 * cos(_e733)) + (_e739 * sin(_e737)));
                                let _e742 = run;
                                hit_2 = _e742;
                                break;
                            }
                            open_1 = false;
                            let _e743 = hi_2;
                            edge_2 = _e743;
                            let _e744 = beyond_1;
                            there = (1f / max(_e744, 0.0001f));
                            let _e747 = away_1;
                            let _e748 = bend;
                            let _e750 = arc;
                            let _e751 = hi_2;
                            let _e756 = there;
                            gap_3 = (((_e747 * _e748) / max(sin((_e750 - _e751)), 0.00001f)) - _e756);
                        }
                    }
                    let _e758 = open_1;
                    let _e759 = !(_e758);
                    phi_7806_ = _e759;
                    if _e759 {
                        let _e760 = gap_3;
                        let _e761 = angle;
                        let _e762 = edge_2;
                        let _e765 = there;
                        phi_7806_ = (_e760 < min(((0.7f * (_e761 - _e762)) * _e765), 1f));
                    }
                    let _e770 = phi_7806_;
                    if _e770 {
                        let _e771 = edge_2;
                        let _e772 = texel_4;
                        let _e775 = side_4;
                        let _e777 = edge_2;
                        let _e778 = texel_4;
                        let _e781 = across_1;
                        at_7 = ((_e775 * cos((_e771 + _e772))) + (_e781 * sin((_e777 + _e778))));
                        let _e784 = run;
                        hit_2 = _e784;
                        break;
                    }
                    let _e785 = angle;
                    last_1 = _e785;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e786 = k_2;
                    k_2 = (_e786 + 1i);
                }
            }
            let _e788 = hidden;
            if _e788 {
                let _e789 = (*roughness_1);
                local_34 = max(_e789, 0.5f);
            } else {
                let _e791 = (*roughness_1);
                local_34 = _e791;
            }
            let _e792 = local_34;
            blur = _e792;
            let _e793 = hit_2;
            if (_e793 >= 0f) {
                let _e795 = (*roughness_1);
                let _e796 = hit_2;
                let _e797 = area_2;
                param_127 = _e797;
                let _e798 = at_7;
                param_128 = _e798;
                param_129 = 0i;
                let _e799 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_127), (&param_128), (&param_129));
                blur = min((_e795 * sqrt(min((_e796 * _e799.w), 4f))), 1f);
            }
            let _e806 = blur;
            level_1 = (5f * _e806);
            let _e808 = level_1;
            let _e811 = area_2;
            param_130 = _e811;
            let _e812 = at_7;
            param_131 = _e812;
            param_132 = i32(floor(_e808));
            let _e813 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_130), (&param_131), (&param_132));
            let _e815 = level_1;
            let _e818 = area_2;
            param_133 = _e818;
            let _e819 = at_7;
            param_134 = _e819;
            param_135 = i32(ceil(_e815));
            let _e820 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
            let _e822 = level_1;
            light_6 = mix(_e813.xyz, _e820.xyz, vec3(fract(_e822)));
            let _e826 = light_6;
            let _e828 = size_2[3u];
            let _e829 = (_e826 * _e828);
            let _e834 = w;
            let _e836 = sum;
            sum = (_e836 + (vec4<f32>(_e829.x, _e829.y, _e829.z, 1f) * _e834));
            continue;
        } else {
            break;
        }
        continuing {
            let _e838 = i_4;
            i_4 = (_e838 + 1i);
        }
    }
    let _e840 = sum;
    return _e840;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_136: vec3<f32>;
    var param_137: f32;

    let _e434 = unnamed_1.localLights[0i][2u];
    c_7 = _e434;
    let _e438 = unnamed_1.localLights[0i][3u];
    s = _e438;
    let _e439 = c_7;
    let _e441 = (*direction)[0u];
    let _e443 = s;
    let _e445 = (*direction)[2u];
    let _e449 = (*direction)[1u];
    let _e450 = s;
    let _e452 = (*direction)[0u];
    let _e454 = c_7;
    let _e456 = (*direction)[2u];
    param_136 = vec3<f32>(((_e439 * _e441) - (_e443 * _e445)), _e449, ((_e450 * _e452) + (_e454 * _e456)));
    let _e460 = (*pitch_2);
    param_137 = _e460;
    let _e461 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_136), (&param_137));
    return _e461;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e428 = (*face_1);
    let _e429 = (*layer_3);
    let _e434 = (*grid);
    let _e436 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e428 + vec2<f32>(0f, (6f + (8f * _e429)))) / _e434), 0f);
    return _e436.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;

    let _e432 = (*roughness_2);
    row = (_e432 * 5f);
    let _e434 = (*face_2);
    let _e435 = row;
    let _e437 = (*layer_4);
    lo_3 = (_e434 + vec2<f32>(0f, (floor(_e435) + (8f * _e437))));
    let _e442 = (*face_2);
    let _e443 = row;
    let _e445 = (*layer_4);
    hi_3 = (_e442 + vec2<f32>(0f, (ceil(_e443) + (8f * _e445))));
    let _e450 = lo_3;
    let _e451 = (*grid_1);
    let _e453 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e450 / _e451), 0f);
    let _e455 = hi_3;
    let _e456 = (*grid_1);
    let _e458 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e455 / _e456), 0f);
    let _e460 = row;
    return mix(_e453.xyz, _e458.xyz, vec3(fract(_e460)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_35: vec3<f32>;

    let _e435 = (*i_5);
    let _e440 = unnamed_1.reflectionData[(4i + (2i * _e435))];
    center_1 = _e440.xyz;
    let _e442 = (*i_5);
    let _e447 = unnamed_1.reflectionData[(5i + (2i * _e442))];
    extents = _e447.xyz;
    let _e449 = center_1;
    let _e450 = extents;
    let _e452 = (*p_10);
    low = ((_e449 - _e450) - _e452);
    let _e454 = center_1;
    let _e455 = extents;
    let _e457 = (*p_10);
    high = ((_e454 + _e455) - _e457);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e459 = axis;
        if (_e459 < 3i) {
            let _e461 = axis;
            let _e463 = (*r_1)[_e461];
            if (abs(_e463) >= 0.000001f) {
                let _e466 = t_1;
                let _e467 = axis;
                let _e469 = low[_e467];
                let _e470 = axis;
                let _e472 = (*r_1)[_e470];
                let _e474 = axis;
                let _e476 = high[_e474];
                let _e477 = axis;
                let _e479 = (*r_1)[_e477];
                t_1 = min(_e466, max((_e469 / _e472), (_e476 / _e479)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e483 = axis;
            axis = (_e483 + 1i);
        }
    }
    let _e485 = t_1;
    if (_e485 < 100000000000000000000000000000f) {
        let _e487 = (*p_10);
        let _e488 = (*r_1);
        let _e489 = t_1;
        let _e493 = center_1;
        local_35 = ((_e487 + (_e488 * max(_e489, 0f))) - _e493);
    } else {
        let _e495 = (*r_1);
        local_35 = _e495;
    }
    let _e496 = local_35;
    return _e496;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_6: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_3: vec4<f32>;
    var inside_4: vec3<f32>;
    var margin_1: f32;
    var local_36: f32;

    let _e432 = (*i_6);
    let _e437 = unnamed_1.reflectionData[(4i + (2i * _e432))];
    shape_1 = _e437;
    let _e438 = (*i_6);
    let _e443 = unnamed_1.reflectionData[(5i + (2i * _e438))];
    size_3 = _e443;
    let _e444 = size_3;
    let _e446 = (*p_11);
    let _e447 = shape_1;
    inside_4 = (_e444.xyz - abs((_e446 - _e447.xyz)));
    let _e453 = inside_4[0u];
    let _e455 = inside_4[1u];
    let _e457 = inside_4[2u];
    margin_1 = min(_e453, min(_e455, _e457));
    let _e460 = margin_1;
    if (_e460 <= 0f) {
        return 0f;
    }
    let _e463 = shape_1[3u];
    if (_e463 > 0f) {
        let _e465 = margin_1;
        let _e467 = shape_1[3u];
        local_36 = min((_e465 / _e467), 1f);
    } else {
        local_36 = 1f;
    }
    let _e470 = local_36;
    return _e470;
}

fn octahedral_u0028_vf3_u003b(d_19: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e428 = (*d_19);
    a_4 = abs(_e428);
    let _e430 = (*d_19);
    let _e433 = a_4[0u];
    let _e435 = a_4[1u];
    let _e438 = a_4[2u];
    p_12 = (_e430.xy / vec2(((_e433 + _e435) + _e438)));
    let _e443 = (*d_19)[2u];
    if (_e443 < 0f) {
        let _e445 = p_12;
        let _e451 = p_12[0u];
        let _e455 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e445.yx)) * vec2<f32>(select(-1f, 1f, (_e451 >= 0f)), select(-1f, 1f, (_e455 >= 0f))));
    }
    let _e460 = p_12;
    return ((_e460 * 0.5f) + vec2(0.5f));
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

    let _e473 = unnamed_1.bakedLight[3i];
    count_5 = vec3<i32>(_e473.xyz);
    let _e477 = count_5[0u];
    if (_e477 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e481 = unnamed_1.bakedLight[2i];
    spacing = _e481.xyz;
    let _e483 = count_5;
    last_2 = vec3<f32>((_e483 - vec3(1i)));
    let _e487 = world_1;
    let _e490 = unnamed_1.bakedLight[1i];
    let _e493 = spacing;
    cell_1 = ((_e487 - _e490.xyz) / _e493);
    let _e495 = cell_1;
    let _e497 = cell_1;
    let _e498 = last_2;
    beyond_2 = max(max(-(_e495), (_e497 - _e498)), vec3<f32>(0f, 0f, 0f));
    let _e503 = beyond_2[0u];
    let _e505 = beyond_2[1u];
    let _e507 = beyond_2[2u];
    inside_5 = min((2f - (2f * max(_e503, max(_e505, _e507)))), 1f);
    let _e513 = inside_5;
    if (_e513 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e516 = spacing[0u];
    let _e518 = spacing[1u];
    let _e520 = spacing[2u];
    nearest = min(_e516, min(_e518, _e520));
    let _e523 = world_1;
    let _e524 = (*n_10);
    let _e526 = (*v_4);
    let _e530 = nearest;
    from_1 = (_e523 + ((((_e524 * 0.6f) + (_e526 * 0.4f)) * 0.25f) * _e530));
    let _e533 = cell_1;
    let _e535 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e533), vec3<f32>(0f, 0f, 0f), _e535));
    let _e538 = cell_1;
    let _e539 = low_1;
    part_1 = clamp((_e538 - vec3<f32>(_e539)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e546 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e546) / 8i);
    let _e549 = (*n_10);
    across_2 = vec4<f32>(1f, _e549.x, _e549.y, _e549.z);
    light_7 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_7 = 0i;
    loop {
        let _e554 = i_7;
        if (_e554 < 8i) {
            let _e556 = i_7;
            let _e558 = i_7;
            let _e562 = i_7;
            corner_1 = vec3<i32>((_e556 & 1i), ((_e558 >> u32(1i)) & 1i), (_e562 >> u32(2i)));
            let _e566 = part_1;
            let _e569 = part_1;
            let _e570 = corner_1;
            share_1 = mix((vec3(1f) - _e566), _e569, vec3<f32>(_e570));
            let _e574 = share_1[0u];
            let _e576 = share_1[1u];
            let _e579 = share_1[2u];
            weight_1 = ((_e574 * _e576) * _e579);
            let _e581 = weight_1;
            if (_e581 < 0.0001f) {
                continue;
            }
            let _e583 = low_1;
            let _e584 = corner_1;
            let _e586 = count_5;
            at_8 = min((_e583 + _e584), (_e586 - vec3(1i)));
            let _e591 = at_8[2u];
            let _e593 = count_5[1u];
            let _e596 = at_8[1u];
            let _e599 = count_5[0u];
            let _e602 = at_8[0u];
            index_1 = ((((_e591 * _e593) + _e596) * _e599) + _e602);
            let _e604 = index_1;
            let _e605 = columns_1;
            x_2 = ((_e604 - (i32(floor((f32(_e604) / f32(_e605)))) * _e605)) * 8i);
            let _e617 = unnamed_1.bakedLight[1i][3u];
            let _e619 = index_1;
            let _e620 = columns_1;
            y_2 = (i32(_e617) + ((_e619 / _e620) * 9i));
            let _e626 = unnamed_1.bakedLight[1i];
            let _e628 = at_8;
            let _e630 = spacing;
            probe = (_e626.xyz + (vec3<f32>(_e628) * _e630));
            let _e633 = probe;
            let _e634 = world_1;
            param_138 = (_e633 - _e634);
            let _e636 = (*n_10);
            param_139 = _e636;
            let _e637 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_138), (&param_139));
            let _e638 = (*n_10);
            facing = ((0.5f * dot(_e637, _e638)) + 0.5f);
            let _e642 = facing;
            let _e643 = facing;
            let _e646 = weight_1;
            weight_1 = (_e646 * ((_e642 * _e643) + 0.05f));
            let _e648 = from_1;
            let _e649 = probe;
            away_2 = (_e648 - _e649);
            let _e651 = away_2;
            range_2 = length(_e651);
            let _e653 = x_2;
            let _e655 = y_2;
            let _e661 = away_2;
            param_140 = _e661;
            let _e662 = (*n_10);
            param_141 = _e662;
            let _e663 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
            param_142 = _e663;
            let _e664 = octahedral_u0028_vf3_u003b((&param_142));
            tile = ((vec2<f32>(f32(_e653), f32((_e655 + 1i))) + vec2(1f)) + (_e664 * 6f));
            let _e669 = unnamed_1.bakedLight[0i];
            let _e671 = tile;
            let _e673 = textureDimensions(environmentMapTexture, 0i);
            let _e677 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e669.xy + _e671) / vec2<f32>(vec2<i32>(_e673))), 0f);
            moments = _e677.xy;
            let _e679 = range_2;
            let _e681 = moments[0u];
            if (_e679 > _e681) {
                let _e684 = moments[1u];
                let _e686 = moments[0u];
                let _e688 = moments[0u];
                variance = abs((_e684 - (_e686 * _e688)));
                let _e692 = range_2;
                let _e694 = moments[0u];
                past = (_e692 - _e694);
                let _e696 = variance;
                let _e697 = variance;
                let _e698 = past;
                let _e699 = past;
                seen = (_e696 / max((_e697 + (_e698 * _e699)), 0.00000001f));
                let _e704 = seen;
                let _e705 = seen;
                let _e707 = seen;
                let _e710 = weight_1;
                weight_1 = (_e710 * max(((_e704 * _e705) * _e707), 0.0001f));
            }
            let _e712 = x_2;
            param_143 = (_e712 + 3i);
            let _e714 = y_2;
            param_144 = _e714;
            let _e715 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_143), (&param_144));
            if (_e715.x < 0.5f) {
                let _e718 = weight_1;
                weight_1 = (_e718 * 0.001f);
            }
            let _e720 = weight_1;
            let _e721 = x_2;
            param_145 = _e721;
            let _e722 = y_2;
            param_146 = _e722;
            let _e723 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_145), (&param_146));
            let _e724 = across_2;
            let _e726 = x_2;
            param_147 = (_e726 + 1i);
            let _e728 = y_2;
            param_148 = _e728;
            let _e729 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_147), (&param_148));
            let _e730 = across_2;
            let _e732 = x_2;
            param_149 = (_e732 + 2i);
            let _e734 = y_2;
            param_150 = _e734;
            let _e735 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_149), (&param_150));
            let _e736 = across_2;
            let _e741 = light_7;
            light_7 = (_e741 + (max(vec3<f32>(dot(_e723, _e724), dot(_e729, _e730), dot(_e735, _e736)), vec3<f32>(0f, 0f, 0f)) * _e720));
            let _e743 = weight_1;
            let _e744 = total;
            total = (_e744 + _e743);
            continue;
        } else {
            break;
        }
        continuing {
            let _e746 = i_7;
            i_7 = (_e746 + 1i);
        }
    }
    let _e748 = light_7;
    let _e749 = total;
    let _e752 = (_e748 / vec3(max(_e749, 0.000000000001f)));
    let _e753 = inside_5;
    return vec4<f32>(_e752.x, _e752.y, _e752.z, _e753);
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

    let _e439 = lightmapCoord_1[2u];
    chart = i32((_e439 + 0.5f));
    let _e445 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e445);
    let _e447 = chart;
    let _e448 = width;
    let _e459 = unnamed_1.bakedLight[2i][3u];
    let _e461 = chart;
    let _e462 = width;
    param_151 = (_e447 - (i32(floor((f32(_e447) / f32(_e448)))) * _e448));
    param_152 = (i32(_e459) + (_e461 / _e462));
    let _e465 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_151), (&param_152));
    place = _e465;
    let _e468 = unnamed_1.bakedLight[0i];
    let _e470 = place;
    let _e475 = lightmapCoord_1;
    let _e478 = place;
    at_9 = (((_e468.xy + _e470.xy) + vec2(0.5f)) + (clamp(_e475.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e478.zw - vec2(1f))));
    let _e484 = textureDimensions(environmentMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e484));
    let _e487 = at_9;
    let _e488 = size_4;
    let _e490 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e487 / _e488), 0f);
    light_8 = _e490.xyz;
    let _e492 = at_9;
    let _e496 = unnamed_1.bakedLight[0i][3u];
    let _e499 = size_4;
    let _e501 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e492 + vec2<f32>(0f, _e496)) / _e499), 0f);
    from_2 = _e501.xyz;
    let _e503 = from_2;
    let _e504 = surfaceNormal_1;
    param_153 = _e504;
    let _e505 = (*n_11);
    param_154 = _e505;
    let _e506 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
    flatLight = (1f + max(dot(_e503, _e506), 0f));
    let _e510 = light_8;
    let _e511 = from_2;
    let _e512 = (*n_11);
    let _e515 = flatLight;
    return (_e510 * clamp(((1f + dot(_e511, _e512)) / _e515), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_37: vec4<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var phi_7343_: bool;

    phi_7343_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e435 = unnamed_1.bakedLight[0i][2u];
        phi_7343_ = (_e435 < 0.5f);
    }
    let _e438 = phi_7343_;
    if _e438 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e441 = unnamed_1.skyLight[1i];
    let _e442 = _e441.xyz;
    let _e448 = lightmapCoord_1[2u];
    if (_e448 > -0.5f) {
        let _e450 = (*n_12);
        param_155 = _e450;
        let _e451 = lightmapLight_u0028_vf3_u003b((&param_155));
        local_37 = vec4<f32>(_e451.x, _e451.y, _e451.z, 1f);
    } else {
        let _e456 = (*n_12);
        param_156 = _e456;
        let _e457 = (*v_5);
        param_157 = _e457;
        let _e458 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_156), (&param_157));
        local_37 = _e458;
    }
    let _e459 = local_37;
    return (vec4<f32>(_e442.x, _e442.y, _e442.z, 1f) * _e459);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6828_: bool;

    phi_6828_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e429 = unnamed_1.reflectionData[3i][0u];
        phi_6828_ = (_e429 < 0.5f);
    }
    let _e432 = phi_6828_;
    if _e432 {
        return 1f;
    }
    let _e433 = gl_FragCoord_1;
    let _e436 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e433.xy), 0i);
    return _e436.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e427 = (*ndc_3);
    uv_6 = ((_e427.xy * 0.5f) + vec2(0.5f));
    let _e433 = uv_6[1u];
    uv_6[1u] = (1f - _e433);
    let _e436 = uv_6;
    return _e436;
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
    var phi_6205_: bool;
    var phi_6212_: bool;
    var phi_6220_: bool;
    var phi_6227_: bool;
    var phi_6385_: bool;
    var phi_6406_: bool;

    let _e484 = unnamed_1.reflectionData[0i];
    settings = _e484;
    let _e487 = unnamed_1.reflectionData[1i];
    history = _e487;
    phi_6205_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e492 = unnamed_1.reflectionData[3i][1u];
        phi_6205_ = (_e492 < 0.5f);
    }
    let _e495 = phi_6205_;
    phi_6212_ = _e495;
    if !(_e495) {
        let _e498 = history[2u];
        phi_6212_ = (_e498 < 0.5f);
    }
    let _e501 = phi_6212_;
    phi_6220_ = _e501;
    if !(_e501) {
        let _e503 = (*roughness_3);
        let _e505 = history[0u];
        phi_6220_ = (_e503 >= _e505);
    }
    let _e508 = phi_6220_;
    phi_6227_ = _e508;
    if !(_e508) {
        let _e511 = settings[0u];
        phi_6227_ = (_e511 <= 0f);
    }
    let _e514 = phi_6227_;
    if _e514 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e515 = (*v_6);
    let _e517 = (*n_13);
    r_2 = reflect(-(_e515), _e517);
    let _e520 = history[0u];
    let _e523 = history[0u];
    let _e524 = (*roughness_3);
    let _e527 = r_2;
    let _e528 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e520), _e523, _e524)) * (1f - smoothstep(0.55f, 0.9f, dot(_e527, _e528))));
    let _e533 = fade_1;
    if (_e533 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e536 = settings[1u];
    reach_2 = _e536;
    let _e538 = settings[3u];
    thickness = _e538;
    let _e540 = settings[2u];
    steps_1 = i32(_e540);
    let _e543 = unnamed.camera;
    let _e545 = world_1;
    eyeDistance = distance(_e543.xyz, _e545);
    let _e547 = world_1;
    let _e548 = (*n_13);
    let _e549 = eyeDistance;
    start_2 = (_e547 + (_e548 * max(0.01f, (0.002f * _e549))));
    let _e556 = unnamed_1.reflectionMatrices[0i];
    let _e557 = start_2;
    origin_1 = (_e556 * vec4<f32>(_e557.x, _e557.y, _e557.z, 1f));
    let _e565 = unnamed_1.reflectionMatrices[0i];
    let _e566 = r_2;
    along = (_e565 * vec4<f32>(_e566.x, _e566.y, _e566.z, 0f));
    let _e573 = history[1u];
    if (_e573 < 0f) {
        local_38 = 0f;
    } else {
        let _e575 = gl_FragCoord_1;
        let _e578 = history[1u];
        local_38 = fract((52.982918f * fract(dot((_e575.xy + vec2((5.588238f * _e578))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e586 = local_38;
    early = _e586;
    last_3 = 0f;
    found = -1f;
    k_3 = 1i;
    loop {
        let _e587 = k_3;
        if (_e587 <= 64i) {
            let _e589 = k_3;
            let _e590 = steps_1;
            if (_e589 > _e590) {
                break;
            }
            let _e592 = k_3;
            let _e594 = early;
            let _e596 = steps_1;
            f_5 = ((f32(_e592) - _e594) / f32(_e596));
            let _e599 = reach_2;
            let _e600 = f_5;
            let _e602 = f_5;
            t_2 = ((_e599 * _e600) * _e602);
            let _e604 = origin_1;
            let _e605 = along;
            let _e606 = t_2;
            clip_1 = (_e604 + (_e605 * _e606));
            let _e610 = clip_1[3u];
            if (_e610 <= 0f) {
                break;
            }
            let _e612 = clip_1;
            let _e615 = clip_1[3u];
            ndc_4 = (_e612.xyz / vec3(_e615));
            let _e618 = ndc_4;
            let _e622 = any((abs(_e618.xy) > vec2<f32>(1f, 1f)));
            phi_6385_ = _e622;
            if !(_e622) {
                let _e625 = ndc_4[2u];
                phi_6385_ = (_e625 < 0f);
            }
            let _e628 = phi_6385_;
            if _e628 {
                break;
            }
            let _e629 = ndc_4;
            param_158 = _e629;
            let _e630 = historyUV_u0028_vf3_u003b((&param_158));
            let _e631 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e630, 0f);
            d_20 = _e631.x;
            let _e633 = d_20;
            let _e634 = (_e633 > 0f);
            phi_6406_ = _e634;
            if _e634 {
                let _e635 = d_20;
                let _e637 = ndc_4[2u];
                phi_6406_ = (_e635 > _e637);
            }
            let _e640 = phi_6406_;
            if _e640 {
                let _e643 = unnamed_1.reflectionMatrices[1i];
                let _e644 = ndc_4;
                let _e645 = _e644.xy;
                let _e646 = d_20;
                h_2 = (_e643 * vec4<f32>(_e645.x, _e645.y, _e646, 1f));
                let _e652 = unnamed.camera;
                let _e654 = start_2;
                let _e655 = r_2;
                let _e656 = t_2;
                let _e661 = unnamed.camera;
                let _e663 = h_2;
                let _e666 = h_2[3u];
                gap_4 = (distance(_e652.xyz, (_e654 + (_e655 * _e656))) - distance(_e661.xyz, (_e663.xyz / vec3(_e666))));
                let _e671 = gap_4;
                let _e672 = thickness;
                let _e673 = t_2;
                let _e674 = last_3;
                if (_e671 < (_e672 + (_e673 - _e674))) {
                    let _e678 = t_2;
                    found = _e678;
                    break;
                }
            }
            let _e679 = t_2;
            last_3 = _e679;
            continue;
        } else {
            break;
        }
        continuing {
            let _e680 = k_3;
            k_3 = (_e680 + 1i);
        }
    }
    let _e682 = found;
    if (_e682 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e684 = last_3;
    lo_4 = _e684;
    let _e685 = found;
    hi_4 = _e685;
    k_4 = 0i;
    loop {
        let _e686 = k_4;
        if (_e686 < 6i) {
            let _e688 = lo_4;
            let _e689 = hi_4;
            mid_1 = (0.5f * (_e688 + _e689));
            let _e692 = origin_1;
            let _e693 = along;
            let _e694 = mid_1;
            clip_2 = (_e692 + (_e693 * _e694));
            let _e697 = clip_2;
            let _e700 = clip_2[3u];
            ndc_5 = (_e697.xyz / vec3(_e700));
            let _e703 = ndc_5;
            param_159 = _e703;
            let _e704 = historyUV_u0028_vf3_u003b((&param_159));
            let _e705 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e704, 0f);
            d_21 = _e705.x;
            let _e707 = d_21;
            let _e709 = ndc_5[2u];
            if (_e707 > _e709) {
                let _e711 = mid_1;
                hi_4 = _e711;
            } else {
                let _e712 = mid_1;
                lo_4 = _e712;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e713 = k_4;
            k_4 = (_e713 + 1i);
        }
    }
    let _e715 = origin_1;
    let _e716 = along;
    let _e717 = hi_4;
    clip_3 = (_e715 + (_e716 * _e717));
    let _e720 = clip_3;
    let _e723 = clip_3[3u];
    ndc_6 = (_e720.xyz / vec3(_e723));
    let _e726 = ndc_6;
    param_160 = _e726;
    let _e727 = historyUV_u0028_vf3_u003b((&param_160));
    uv_7 = _e727;
    let _e728 = uv_7;
    let _e729 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e728, 0f);
    d_22 = _e729.x;
    let _e731 = d_22;
    if (_e731 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e735 = unnamed_1.reflectionMatrices[1i];
    let _e736 = ndc_6;
    let _e737 = _e736.xy;
    let _e738 = d_22;
    h_3 = (_e735 * vec4<f32>(_e737.x, _e737.y, _e738, 1f));
    let _e743 = h_3;
    let _e746 = h_3[3u];
    hit_3 = (_e743.xyz / vec3(_e746));
    let _e751 = unnamed_1.reflectionMatrices[2i];
    let _e752 = hit_3;
    before_1 = (_e751 * vec4<f32>(_e752.x, _e752.y, _e752.z, 1f));
    let _e759 = before_1[3u];
    if (_e759 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e761 = before_1;
    let _e764 = before_1[3u];
    previous_1 = (_e761.xyz / vec3(_e764));
    let _e767 = previous_1;
    if any((abs(_e767.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e772 = previous_1;
    param_161 = _e772;
    let _e773 = historyUV_u0028_vf3_u003b((&param_161));
    back = _e773;
    let _e774 = back;
    let _e775 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e774, 0f);
    pd = _e775.x;
    let _e777 = pd;
    if (_e777 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e781 = unnamed_1.reflectionMatrices[3i];
    let _e782 = previous_1;
    let _e783 = _e782.xy;
    let _e784 = pd;
    ph = (_e781 * vec4<f32>(_e783.x, _e783.y, _e784, 1f));
    let _e789 = thickness;
    let _e792 = unnamed.camera;
    let _e794 = hit_3;
    tolerance = max((0.5f * _e789), (0.02f * distance(_e792.xyz, _e794)));
    let _e798 = ph;
    let _e801 = ph[3u];
    let _e804 = hit_3;
    let _e806 = tolerance;
    if (distance((_e798.xyz / vec3(_e801)), _e804) > _e806) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e808 = textureDimensions(reflectionHistoryTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e808));
    let _e811 = size_5;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e811));
    let _e816 = back;
    let _e817 = size_5;
    let _e820 = limit_1;
    let _e822 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e816, (vec2(0.5f) / _e817), _e820), 0f);
    c_8 = _e822.xyz;
    let _e824 = (*roughness_3);
    let _e825 = (*roughness_3);
    let _e827 = hi_4;
    let _e830 = unnamed.camera;
    let _e832 = hit_3;
    spread = min((((_e824 * _e825) * _e827) / max(distance(_e830.xyz, _e832), 0.1f)), 0.05f);
    let _e837 = spread;
    let _e839 = size_5[1u];
    if ((_e837 * _e839) >= 1f) {
        let _e842 = spread;
        let _e844 = size_5[1u];
        let _e847 = size_5[0u];
        let _e849 = spread;
        o = vec2<f32>(((_e842 * _e844) / _e847), _e849);
        let _e851 = back;
        let _e852 = o;
        let _e854 = size_5;
        let _e857 = limit_1;
        let _e859 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e851 + _e852), (vec2(0.5f) / _e854), _e857), 0f);
        let _e861 = c_8;
        c_8 = (_e861 + _e859.xyz);
        let _e863 = back;
        let _e864 = o;
        let _e866 = size_5;
        let _e869 = limit_1;
        let _e871 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e863 - _e864), (vec2(0.5f) / _e866), _e869), 0f);
        let _e873 = c_8;
        c_8 = (_e873 + _e871.xyz);
        let _e875 = back;
        let _e877 = o[0u];
        let _e879 = o[1u];
        let _e883 = size_5;
        let _e886 = limit_1;
        let _e888 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e875 + vec2<f32>(_e877, -(_e879))), (vec2(0.5f) / _e883), _e886), 0f);
        let _e890 = c_8;
        c_8 = (_e890 + _e888.xyz);
        let _e892 = back;
        let _e894 = o[0u];
        let _e897 = o[1u];
        let _e900 = size_5;
        let _e903 = limit_1;
        let _e905 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e892 + vec2<f32>(-(_e894), _e897)), (vec2(0.5f) / _e900), _e903), 0f);
        let _e907 = c_8;
        c_8 = (_e907 + _e905.xyz);
        let _e909 = c_8;
        c_8 = (_e909 * 0.2f);
    }
    let _e912 = surfaceMode[1u];
    if (_e912 < 0.5f) {
        let _e914 = c_8;
        param_162 = _e914;
        let _e915 = srgbToLinear_u0028_vf3_u003b((&param_162));
        c_8 = _e915;
    }
    let _e918 = unnamed.sun[3u];
    let _e920 = c_8;
    c_8 = (_e920 / vec3(max(_e918, 0.000001f)));
    let _e923 = uv_7;
    let _e924 = uv_7;
    let _e928 = back;
    let _e929 = back;
    edge_3 = min(min(_e923, (vec2(1f) - _e924)), min(_e928, (vec2(1f) - _e929)));
    let _e934 = fade_1;
    let _e936 = edge_3[0u];
    let _e938 = edge_3[1u];
    confidence = (_e934 * smoothstep(0f, 0.06f, min(_e936, _e938)));
    let _e942 = hi_4;
    let _e943 = reach_2;
    let _e947 = confidence;
    confidence = (_e947 * (1f - smoothstep(0.75f, 1f, (_e942 / _e943))));
    let _e949 = c_8;
    let _e950 = max(_e949, vec3<f32>(0f, 0f, 0f));
    let _e951 = confidence;
    let _e953 = settings[0u];
    return vec4<f32>(_e950.x, _e950.y, _e950.z, (_e951 * _e953));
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
    var live: vec4<f32>;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var lut: vec2<f32>;
    var param_198: vec2<f32>;
    var param_199: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_6: vec3<f32>;

    let _e499 = unnamed_1.localLights[0i][1u];
    intensity = _e499;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e500 = (*n_14);
    param_163 = _e500;
    let _e501 = (*v_7);
    param_164 = _e501;
    let _e502 = (*roughness_4);
    param_165 = _e502;
    let _e503 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_163), (&param_164), (&param_165));
    traced = _e503;
    let _e504 = screenOcclusion_u0028_();
    let _e505 = (*ao_1);
    (*ao_1) = (_e505 * _e504);
    let _e507 = (*n_14);
    param_166 = _e507;
    let _e508 = (*v_7);
    param_167 = _e508;
    let _e509 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
    baked = _e509;
    let _e510 = intensity;
    if (_e510 < 0f) {
        let _e512 = baked;
        let _e515 = baked[3u];
        let _e518 = (*base_2);
        let _e520 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e512.xyz, vec3(_e515)) * _e518) * (1f - _e520));
        let _e524 = traced[3u];
        if (_e524 > 0f) {
            let _e526 = (*n_14);
            let _e527 = (*v_7);
            nv = clamp(dot(_e526, _e527), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e530 = (*roughness_4);
            let _e531 = c0_;
            let _e533 = c1_;
            q_15 = ((_e531 * _e530) + _e533);
            let _e536 = q_15[0u];
            let _e538 = q_15[0u];
            let _e540 = nv;
            let _e545 = q_15[0u];
            let _e548 = q_15[1u];
            a004_ = ((min((_e536 * _e538), exp2((-9.28f * _e540))) * _e545) + _e548);
            let _e550 = a004_;
            let _e552 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e550) + _e552.zw);
            let _e555 = traced;
            let _e558 = traced[3u];
            let _e560 = (*base_2);
            let _e561 = (*metallic_1);
            let _e565 = ab[0u];
            let _e568 = ab[1u];
            let _e569 = (*metallic_1);
            let _e575 = (*ao_1);
            (*reflection_1) = (((_e555.xyz * _e558) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e560, vec3(_e561)) * _e565) + vec3((_e568 * mix(1f, 1f, _e569))))) * _e575);
        }
        let _e577 = ambient;
        let _e578 = (*ao_1);
        let _e580 = (*reflection_1);
        return ((_e577 * _e578) + _e580);
    }
    let _e585 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e585, 1f);
    let _e587 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e587));
    let _e590 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e590).x) / 6f);
    let _e598 = unnamed_1.bakedLight[3i][3u];
    if (_e598 > 0f) {
        let _e603 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e603;
        let _e604 = textureDimensions(environmentMapTexture, 0i);
        let _e607 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e604)) / vec2(_e607));
    }
    let _e610 = (*v_7);
    let _e612 = (*n_14);
    r_3 = reflect(-(_e610), _e612);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e617 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e617);
    if NO_PROBES {
        probes = 0i;
    }
    i_8 = 0i;
    loop {
        let _e619 = i_8;
        if (_e619 < 4i) {
            let _e621 = i_8;
            let _e622 = probes;
            let _e624 = rest;
            if ((_e621 >= _e622) || (_e624 <= 0f)) {
                break;
            }
            let _e627 = i_8;
            param_168 = _e627;
            let _e628 = world_1;
            param_169 = _e628;
            let _e629 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_168), (&param_169));
            let _e630 = rest;
            w_1 = min(_e629, _e630);
            let _e632 = w_1;
            if (_e632 <= 0f) {
                continue;
            }
            let _e634 = w_1;
            let _e635 = i_8;
            let _e641 = unnamed_1.reflectionData[(5i + (2i * _e635))][3u];
            scale = (_e634 * _e641);
            let _e643 = scale;
            let _e644 = i_8;
            param_170 = _e644;
            let _e645 = world_1;
            param_171 = _e645;
            let _e646 = r_3;
            param_172 = _e646;
            let _e647 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_170), (&param_171), (&param_172));
            param_173 = _e647;
            let _e648 = pitch_3;
            param_174 = _e648;
            let _e649 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_173), (&param_174));
            let _e650 = i_8;
            param_175 = _e649;
            param_176 = f32((_e650 + 1i));
            let _e653 = (*roughness_4);
            param_177 = _e653;
            let _e654 = grid_2;
            param_178 = _e654;
            let _e655 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_175), (&param_176), (&param_177), (&param_178));
            let _e657 = prefiltered;
            prefiltered = (_e657 + (_e655 * _e643));
            let _e659 = scale;
            let _e660 = (*n_14);
            param_179 = _e660;
            let _e661 = pitch_3;
            param_180 = _e661;
            let _e662 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_179), (&param_180));
            let _e663 = i_8;
            param_181 = _e662;
            param_182 = f32((_e663 + 1i));
            let _e666 = grid_2;
            param_183 = _e666;
            let _e667 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_181), (&param_182), (&param_183));
            let _e669 = irradianceOverPi;
            irradianceOverPi = (_e669 + (_e667 * _e659));
            let _e671 = w_1;
            let _e672 = rest;
            rest = (_e672 - _e671);
            continue;
        } else {
            break;
        }
        continuing {
            let _e674 = i_8;
            i_8 = (_e674 + 1i);
        }
    }
    let _e676 = rest;
    if (_e676 > 0f) {
        let _e678 = rest;
        let _e679 = intensity;
        let _e681 = r_3;
        param_184 = _e681;
        let _e682 = pitch_3;
        param_185 = _e682;
        let _e683 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_184), (&param_185));
        param_186 = _e683;
        param_187 = 0f;
        let _e684 = (*roughness_4);
        param_188 = _e684;
        let _e685 = grid_2;
        param_189 = _e685;
        let _e686 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_186), (&param_187), (&param_188), (&param_189));
        let _e688 = prefiltered;
        prefiltered = (_e688 + (_e686 * (_e678 * _e679)));
        let _e690 = rest;
        let _e691 = intensity;
        let _e693 = (*n_14);
        param_190 = _e693;
        let _e694 = pitch_3;
        param_191 = _e694;
        let _e695 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_190), (&param_191));
        param_192 = _e695;
        param_193 = 0f;
        let _e696 = grid_2;
        param_194 = _e696;
        let _e697 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_192), (&param_193), (&param_194));
        let _e699 = irradianceOverPi;
        irradianceOverPi = (_e699 + (_e697 * (_e690 * _e691)));
    }
    let _e702 = baked[3u];
    if (_e702 > 0f) {
        let _e704 = baked;
        let _e707 = irradianceOverPi;
        dark = min(1f, (dot(_e704.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e707, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e712 = dark;
        let _e714 = baked[3u];
        let _e716 = prefiltered;
        prefiltered = (_e716 * mix(1f, _e712, _e714));
        let _e718 = irradianceOverPi;
        let _e719 = baked;
        let _e722 = baked[3u];
        irradianceOverPi = mix(_e718, _e719.xyz, vec3(_e722));
    }
    let _e725 = (*n_14);
    param_195 = _e725;
    let _e726 = r_3;
    param_196 = _e726;
    let _e727 = (*roughness_4);
    param_197 = _e727;
    let _e728 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_195), (&param_196), (&param_197));
    live = _e728;
    let _e729 = prefiltered;
    let _e731 = live[3u];
    let _e734 = live;
    let _e737 = traced;
    let _e740 = traced[3u];
    prefiltered = mix(((_e729 * (1f - _e731)) + _e734.xyz), _e737.xyz, vec3(_e740));
    let _e743 = (*n_14);
    let _e744 = (*v_7);
    let _e747 = (*roughness_4);
    param_198 = vec2<f32>(clamp(dot(_e743, _e744), 0f, 1f), _e747);
    let _e749 = pitch_3;
    param_199 = _e749;
    let _e750 = innerTile_u0028_vf2_u003b_f1_u003b((&param_198), (&param_199));
    lut = _e750;
    let _e751 = lut;
    let _e753 = grid_2;
    let _e755 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e751 + vec2<f32>(0f, 7f)) / _e753), 0f);
    ab_1 = _e755.xy;
    let _e757 = (*base_2);
    let _e758 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e757, vec3(_e758));
    let _e761 = f0_;
    let _e763 = ab_1[0u];
    let _e766 = ab_1[1u];
    let _e767 = (*metallic_1);
    f_6 = ((_e761 * _e763) + vec3((_e766 * mix(1f, 1f, _e767))));
    let _e772 = (*ao_1);
    let _e773 = prefiltered;
    let _e775 = f_6;
    (*reflection_1) = ((_e773 * _e772) * _e775);
    let _e777 = (*reflection_1);
    let _e778 = (*ao_1);
    let _e779 = irradianceOverPi;
    let _e781 = (*base_2);
    let _e783 = (*metallic_1);
    let _e786 = f_6;
    return (_e777 + ((((_e779 * _e778) * _e781) * (1f - _e783)) * (vec3(1f) - _e786)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e432 = (*areaShare);
    (*areaShare) = clamp(_e432, 0.000001f, 0.9999f);
    let _e434 = (*upright);
    let _e435 = (*upright);
    let _e437 = (*areaShare);
    if ((_e434 * _e435) > _e437) {
        let _e439 = (*upright);
        return max(_e439, 0f);
    }
    let _e441 = (*upright);
    let _e442 = (*upright);
    areaSlope = sqrt(max((1f - (_e441 * _e442)), 0.000001f));
    let _e447 = (*areaShare);
    areaCot = sqrt(((1f / _e447) - 1f));
    let _e451 = areaCot;
    let _e453 = (*upright);
    let _e455 = areaSlope;
    areaCut = clamp(((-(_e451) * _e453) / _e455), -1f, 1f);
    let _e458 = areaSlope;
    let _e459 = areaCut;
    let _e460 = areaCut;
    areaChord = (_e458 * sqrt((1f - (_e459 * _e460))));
    let _e465 = (*upright);
    let _e466 = areaCut;
    let _e469 = areaCot;
    let _e470 = areaChord;
    let _e473 = (*areaShare);
    let _e475 = areaChord;
    let _e476 = areaCot;
    areaSum = ((((_e465 * acos(_e466)) - (_e469 * _e470)) * _e473) + atan2(_e475, _e476));
    let _e479 = areaSum;
    let _e480 = (*areaShare);
    return max(0f, (_e479 / (3.1415927f * _e480)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_39: f32;

    let _e430 = (*a_5);
    let _e431 = (*b_3);
    areaPerp = cross(_e430, _e431);
    let _e433 = areaPerp;
    areaSine = length(_e433);
    let _e435 = areaPerp;
    let _e436 = areaSine;
    if (_e436 > 0.0001f) {
        let _e438 = areaSine;
        let _e439 = (*a_5);
        let _e440 = (*b_3);
        let _e443 = areaSine;
        local_39 = (atan2(_e438, dot(_e439, _e440)) / _e443);
    } else {
        local_39 = 1f;
    }
    let _e445 = local_39;
    return (_e435 * _e445);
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

    let _e442 = (*areaCenter);
    let _e443 = (*areaSide);
    let _e445 = (*areaRise);
    a_6 = normalize(((_e442 - _e443) - _e445));
    let _e448 = (*areaCenter);
    let _e449 = (*areaSide);
    let _e451 = (*areaRise);
    b_4 = normalize(((_e448 + _e449) - _e451));
    let _e454 = (*areaCenter);
    let _e455 = (*areaSide);
    let _e457 = (*areaRise);
    c_9 = normalize(((_e454 + _e455) + _e457));
    let _e460 = (*areaCenter);
    let _e461 = (*areaSide);
    let _e463 = (*areaRise);
    d_23 = normalize(((_e460 - _e461) + _e463));
    let _e466 = a_6;
    param_200 = _e466;
    let _e467 = b_4;
    param_201 = _e467;
    let _e468 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_200), (&param_201));
    let _e469 = b_4;
    param_202 = _e469;
    let _e470 = c_9;
    param_203 = _e470;
    let _e471 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_202), (&param_203));
    let _e473 = c_9;
    param_204 = _e473;
    let _e474 = d_23;
    param_205 = _e474;
    let _e475 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_204), (&param_205));
    let _e477 = d_23;
    param_206 = _e477;
    let _e478 = a_6;
    param_207 = _e478;
    let _e479 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_206), (&param_207));
    total_1 = ((((_e468 + _e471) + _e475) + _e479) * 0.5f);
    let _e482 = total_1;
    let _e483 = (*areaCenter);
    if (dot(_e482, _e483) < 0f) {
        let _e486 = total_1;
        local_40 = -(_e486);
    } else {
        let _e488 = total_1;
        local_40 = _e488;
    }
    let _e489 = local_40;
    return _e489;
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

    let _e478 = (*v_8);
    let _e480 = (*n_15);
    areaMirror = reflect(-(_e478), _e480);
    let _e482 = areaMirror;
    let _e483 = (*areaFacing);
    slant_1 = dot(_e482, _e483);
    let _e485 = (*areaCenter_1);
    let _e486 = (*areaFacing);
    areaAhead = dot(_e485, _e486);
    let _e488 = slant_1;
    if (_e488 < -0.0001f) {
        let _e490 = areaAhead;
        let _e491 = slant_1;
        local_41 = (_e490 / _e491);
    } else {
        let _e493 = (*areaCenter_1);
        local_41 = (10000f * length(_e493));
    }
    let _e496 = local_41;
    reach_3 = _e496;
    let _e497 = areaMirror;
    let _e498 = reach_3;
    let _e500 = (*areaCenter_1);
    areaPoint = ((_e497 * _e498) - _e500);
    let _e502 = (*areaCenter_1);
    let _e503 = (*areaSide_1);
    let _e504 = areaPoint;
    let _e505 = (*areaSide_1);
    let _e507 = (*areaSide_1);
    let _e508 = (*areaSide_1);
    let _e514 = (*areaRise_1);
    let _e515 = areaPoint;
    let _e516 = (*areaRise_1);
    let _e518 = (*areaRise_1);
    let _e519 = (*areaRise_1);
    nearest_1 = ((_e502 + (_e503 * clamp((dot(_e504, _e505) / dot(_e507, _e508)), -1f, 1f))) + (_e514 * clamp((dot(_e515, _e516) / dot(_e518, _e519)), -1f, 1f)));
    let _e525 = nearest_1;
    l_3 = normalize(_e525);
    let _e527 = (*v_8);
    let _e528 = l_3;
    param_208 = (_e527 + _e528);
    let _e530 = (*n_15);
    param_209 = _e530;
    let _e531 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_208), (&param_209));
    h_4 = _e531;
    let _e532 = (*n_15);
    let _e533 = l_3;
    nl = clamp(dot(_e532, _e533), 0f, 1f);
    let _e536 = (*n_15);
    let _e537 = (*v_8);
    nv_1 = clamp(dot(_e536, _e537), 0f, 1f);
    let _e540 = (*n_15);
    let _e541 = h_4;
    nh = clamp(dot(_e540, _e541), 0f, 1f);
    let _e544 = (*v_8);
    let _e545 = h_4;
    vh = clamp(dot(_e544, _e545), 0f, 1f);
    let _e548 = (*roughness_5);
    let _e549 = (*roughness_5);
    let _e551 = (*roughness_5);
    let _e553 = (*roughness_5);
    a2_ = (((_e548 * _e549) * _e551) * _e553);
    let _e555 = nh;
    let _e556 = nh;
    let _e559 = a2_;
    let _e560 = nh;
    let _e562 = nh;
    f_7 = ((1f - (_e555 * _e556)) + ((_e559 * _e560) * _e562));
    let _e565 = nl;
    let _e566 = nv_1;
    let _e567 = nv_1;
    let _e569 = a2_;
    let _e572 = a2_;
    let _e576 = nv_1;
    let _e577 = nl;
    let _e578 = nl;
    let _e580 = a2_;
    let _e583 = a2_;
    smith = ((_e565 * sqrt((((_e566 * _e567) * (1f - _e569)) + _e572))) + (_e576 * sqrt((((_e577 * _e578) * (1f - _e580)) + _e583))));
    let _e588 = smith;
    if (_e588 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e590 = a2_;
    let _e591 = f_7;
    let _e593 = f_7;
    let _e596 = smith;
    let _e599 = nl;
    areaLobe = (((_e590 / ((3.1415927f * _e591) * _e593)) * (0.5f / _e596)) * _e599);
    let _e601 = areaLobe;
    let _e602 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e601 * _e602), 50f))));
    let _e608 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e608);
    let _e610 = areaRough;
    if (_e610 < 1f) {
        let _e612 = (*v_8);
        let _e613 = (*n_15);
        let _e616 = (*n_15)[0u];
        if (abs(_e616) < 0.9f) {
            let _e619 = (*n_15);
            local_42 = normalize(cross(_e619, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e622 = (*n_15);
            local_42 = normalize(cross(_e622, vec3<f32>(0f, 1f, 0f)));
        }
        param_210 = cross(_e612, _e613);
        let _e625 = local_42;
        param_211 = _e625;
        let _e626 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_210), (&param_211));
        areaAcross = _e626;
        let _e627 = (*roughness_5);
        let _e629 = (*roughness_5);
        areaWide = ((2f * _e627) * _e629);
        let _e631 = areaWide;
        let _e632 = nv_1;
        areaNarrow = (_e631 * max(_e632, 0.05f));
        let _e635 = areaAcross;
        let _e636 = areaWide;
        let _e638 = (_e635 / vec3(_e636));
        let _e639 = areaAcross;
        let _e640 = areaMirror;
        let _e642 = areaNarrow;
        let _e644 = (cross(_e639, _e640) / vec3(_e642));
        let _e645 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e638.x, _e638.y, _e638.z), vec3<f32>(_e644.x, _e644.y, _e644.z), vec3<f32>(_e645.x, _e645.y, _e645.z)));
        let _e660 = areaSqueeze;
        let _e661 = (*areaCenter_1);
        let _e663 = areaSqueeze;
        let _e664 = (*areaSide_1);
        let _e666 = areaSqueeze;
        let _e667 = (*areaRise_1);
        param_212 = (_e660 * _e661);
        param_213 = (_e663 * _e664);
        param_214 = (_e666 * _e667);
        let _e669 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_212), (&param_213), (&param_214));
        areaGathered = _e669;
        let _e670 = areaGathered;
        areaShare_1 = length(_e670);
        let _e672 = areaSqueeze;
        let _e673 = l_3;
        areaToward = (_e672 * _e673);
        let _e675 = areaToward;
        let _e676 = areaToward;
        areaSpread = dot(_e675, _e676);
        let _e679 = areaToward[2u];
        let _e681 = areaWide;
        let _e683 = areaNarrow;
        let _e685 = areaSpread;
        let _e687 = areaSpread;
        areaDensity = (max(_e679, 0f) / ((((3.1415927f * _e681) * _e683) * _e685) * _e687));
        let _e690 = areaShare_1;
        if (_e690 > 0.000000001f) {
            let _e692 = areaShare_1;
            let _e695 = areaGathered[2u];
            let _e696 = areaShare_1;
            let _e698 = areaShare_1;
            param_215 = (_e695 / _e696);
            param_216 = (_e698 / 3.1415927f);
            let _e700 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_215), (&param_216));
            let _e702 = areaLobe;
            let _e703 = areaDensity;
            local_43 = (((_e692 / 3.1415927f) * _e700) * min((_e702 / max(_e703, 0.000000001f)), 1.5f));
        } else {
            local_43 = 0f;
        }
        let _e708 = local_43;
        areaInLobe = _e708;
        let _e709 = areaInLobe;
        let _e710 = areaFilled;
        let _e711 = areaRough;
        areaFilled = mix(_e709, _e710, _e711);
    }
    let _e713 = vh;
    schlick = pow((1f - _e713), 5f);
    let _e716 = schlick;
    let _e721 = (*base_3);
    let _e722 = schlick;
    let _e725 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e716)))), mix(_e721, vec3<f32>(1f, 1f, 1f), vec3(_e722)), vec3(_e725));
    let _e728 = areaFresnel;
    let _e729 = (*highlight);
    let _e730 = areaFilled;
    let _e733 = (*solidAngle);
    return (_e728 * (((_e729 * _e730) * 3.1415927f) / max(_e733, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e426 = (*index_2);
    let _e428 = (*index_2);
    let _e432 = textureLoad(localLightDataTexture, vec2<i32>((_e426 & 255i), (_e428 >> u32(8i))), 0i);
    return _e432;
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
    var phi_2747_: bool;
    var phi_2766_: bool;

    let _e453 = unnamed_1.localLights[1i][3u];
    let _e455 = (*i_9);
    let _e459 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e453) + (3i * (_e455 - i32(_e459))));
    let _e464 = (*ray_1);
    let _e466 = smokeMore;
    param_217 = (_e466 + 1i);
    let _e468 = lightTexel_u0028_i1_u003b((&param_217));
    let _e471 = smokeMore;
    param_218 = (_e471 + 2i);
    let _e473 = lightTexel_u0028_i1_u003b((&param_218));
    at_10 = ((length(_e464) - _e468.w) * _e473.w);
    let _e476 = at_10;
    if (_e476 <= 0f) {
        return 1f;
    }
    let _e478 = (*ray_1);
    let _e480 = (*ray_1)[0u];
    let _e483 = (*ray_1)[1u];
    let _e487 = (*ray_1)[2u];
    o_1 = (_e478 / vec3(max(((abs(_e480) + abs(_e483)) + abs(_e487)), 0.000000001f)));
    let _e494 = o_1[2u];
    if (_e494 >= 0f) {
        let _e496 = o_1;
        local_44 = _e496.xy;
    } else {
        let _e498 = o_1;
        let _e504 = o_1[0u];
        let _e508 = o_1[1u];
        local_44 = ((vec2(1f) - abs(_e498.yx)) * vec2<f32>(select(-1f, 1f, (_e504 >= 0f)), select(-1f, 1f, (_e508 >= 0f))));
    }
    let _e513 = local_44;
    q_16 = _e513;
    let _e514 = q_16;
    uv_8 = ((((_e514 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e521 = uv_8;
    first_1 = floor(_e521);
    let _e523 = uv_8;
    let _e524 = first_1;
    f_8 = (_e523 - _e524);
    let _e529 = unnamed_1.smokeMap[3i][0u];
    let _e531 = (*smokeSlot);
    let _e544 = unnamed_1.smokeMap[3i][1u];
    let _e546 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e529) + (128i * (_e531 - (i32(floor((f32(_e531) / f32(2i)))) * 2i)))), (i32(_e544) + (64i * (_e546 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e551 = n_16;
        if (_e551 < 4i) {
            let _e553 = n_16;
            let _e555 = n_16;
            smokeStep_1 = vec2<i32>((_e553 & 1i), (_e555 >> u32(1i)));
            let _e559 = first_1;
            let _e561 = smokeStep_1;
            texel_5 = (vec2<i32>(_e559) + _e561);
            let _e564 = smokeStep_1[0u];
            if (_e564 == 1i) {
                let _e567 = f_8[0u];
                local_45 = _e567;
            } else {
                let _e569 = f_8[0u];
                local_45 = (1f - _e569);
            }
            let _e571 = local_45;
            let _e573 = smokeStep_1[1u];
            if (_e573 == 1i) {
                let _e576 = f_8[1u];
                local_46 = _e576;
            } else {
                let _e578 = f_8[1u];
                local_46 = (1f - _e578);
            }
            let _e580 = local_46;
            share_2 = (_e571 * _e580);
            let _e583 = texel_5[0u];
            let _e584 = (_e583 < 0i);
            phi_2747_ = _e584;
            if !(_e584) {
                let _e587 = texel_5[0u];
                phi_2747_ = (_e587 > 63i);
            }
            let _e590 = phi_2747_;
            if _e590 {
                let _e592 = texel_5[0u];
                let _e595 = texel_5[1u];
                texel_5 = vec2<i32>(clamp(_e592, 0i, 63i), (63i - _e595));
            }
            let _e599 = texel_5[1u];
            let _e600 = (_e599 < 0i);
            phi_2766_ = _e600;
            if !(_e600) {
                let _e603 = texel_5[1u];
                phi_2766_ = (_e603 > 63i);
            }
            let _e606 = phi_2766_;
            if _e606 {
                let _e608 = texel_5[0u];
                let _e611 = texel_5[1u];
                texel_5 = vec2<i32>((63i - _e608), clamp(_e611, 0i, 63i));
            }
            let _e614 = origin_2;
            let _e615 = texel_5;
            texel_5 = (_e614 + (clamp(_e615, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e619 = share_2;
            let _e620 = texel_5;
            let _e621 = textureLoad(localLightDataTexture, _e620, 0i);
            let _e623 = smokeNear_2;
            smokeNear_2 = (_e623 + (_e621 * _e619));
            let _e625 = share_2;
            let _e626 = texel_5;
            let _e628 = textureLoad(localLightDataTexture, (_e626 + vec2<i32>(1i, 0i)), 0i);
            let _e630 = smokeFar_2;
            smokeFar_2 = (_e630 + (_e628 * _e625));
            continue;
        } else {
            break;
        }
        continuing {
            let _e632 = n_16;
            n_16 = (_e632 + 1i);
        }
    }
    let _e634 = smokeNear_2;
    param_219 = _e634;
    let _e635 = smokeFar_2;
    param_220 = _e635;
    let _e636 = at_10;
    param_221 = _e636;
    let _e637 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    return _e637;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_11: i32;
    var param_222: i32;
    var param_223: i32;
    var param_224: i32;
    var param_225: i32;

    let _e434 = unnamed_1.localLights[0i][0u];
    let _e437 = (*tile_1);
    at_11 = ((4i * i32(_e434)) + (4i * _e437));
    let _e440 = at_11;
    param_222 = _e440;
    let _e441 = lightTexel_u0028_i1_u003b((&param_222));
    let _e442 = at_11;
    param_223 = (_e442 + 1i);
    let _e444 = lightTexel_u0028_i1_u003b((&param_223));
    let _e445 = at_11;
    param_224 = (_e445 + 2i);
    let _e447 = lightTexel_u0028_i1_u003b((&param_224));
    let _e448 = at_11;
    param_225 = (_e448 + 3i);
    let _e450 = lightTexel_u0028_i1_u003b((&param_225));
    return mat4x4<f32>(vec4<f32>(_e441.x, _e441.y, _e441.z, _e441.w), vec4<f32>(_e444.x, _e444.y, _e444.z, _e444.w), vec4<f32>(_e447.x, _e447.y, _e447.z, _e447.w), vec4<f32>(_e450.x, _e450.y, _e450.z, _e450.w));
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
    var phi_4164_: bool;
    var phi_4175_: bool;

    let _e474 = textureDimensions(localShadowMapTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e474));
    let _e478 = size_6[0u];
    tile_2 = vec2((_e478 / 6f));
    let _e481 = (*setting);
    slot = (i32(_e481) - 1i);
    let _e485 = size_6[1u];
    let _e487 = tile_2[1u];
    rows = i32(((_e485 / _e487) + 0.5f));
    let _e491 = (*distanceToLight);
    let _e494 = tile_2[0u];
    footprint = ((2f * _e491) / _e494);
    let _e496 = (*shadowSpread);
    let _e497 = footprint;
    footprint = (_e497 * _e496);
    let _e499 = surfaceNormal_1;
    param_226 = _e499;
    param_227 = vec3<f32>(0f, 1f, 0f);
    let _e500 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_226), (&param_227));
    normal = _e500;
    let _e501 = normal;
    let _e502 = (*l_4);
    nl_1 = dot(_e501, _e502);
    let _e504 = nl_1;
    if (_e504 < 0f) {
        let _e506 = normal;
        normal = -(_e506);
    }
    let _e508 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e508 > 1f));
    let _e511 = world_1;
    let _e512 = shadowOffset;
    let _e514 = footprint;
    let _e515 = normal;
    let _e516 = nl_1;
    let _e517 = nl_1;
    let _e523 = towardLight;
    let _e524 = (*l_4);
    receiver = ((_e511 + _e512) + (((_e515 * sqrt(max(0f, (1f - (_e516 * _e517))))) + (_e524 * _e523)) * _e514));
    let _e529 = (*spot);
    if _e529 {
        local_47 = 0i;
    } else {
        let _e530 = receiver;
        let _e531 = (*position);
        param_228 = (_e530 - _e531);
        let _e533 = pointFace_u0028_vf3_u003b((&param_228));
        local_47 = _e533;
    }
    let _e534 = local_47;
    face_3 = _e534;
    let _e535 = slot;
    let _e536 = rows;
    let _e538 = face_3;
    let _e540 = slot;
    let _e541 = rows;
    cell_2 = vec2<i32>(((_e535 / _e536) + _e538), (_e540 - (i32(floor((f32(_e540) / f32(_e541)))) * _e541)));
    let _e551 = cell_2[1u];
    let _e554 = cell_2[0u];
    param_229 = ((6i * _e551) + _e554);
    let _e556 = localShadowMatrix_u0028_i1_u003b((&param_229));
    let _e557 = receiver;
    clip_4 = (_e556 * vec4<f32>(_e557.x, _e557.y, _e557.z, 1f));
    let _e564 = clip_4[3u];
    if (_e564 <= 0f) {
        return 1f;
    }
    let _e566 = clip_4;
    let _e569 = clip_4[3u];
    p_13 = (_e566.xyz / vec3(_e569));
    let _e573 = p_13[2u];
    let _e574 = (_e573 < 0f);
    phi_4164_ = _e574;
    if !(_e574) {
        let _e577 = p_13[2u];
        phi_4164_ = (_e577 > 1f);
    }
    let _e580 = phi_4164_;
    phi_4175_ = _e580;
    if !(_e580) {
        let _e582 = p_13;
        phi_4175_ = any((abs(_e582.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e588 = phi_4175_;
    if _e588 {
        return 1f;
    }
    let _e589 = p_13;
    uv_9 = ((_e589.xy * 0.5f) + vec2(0.5f));
    let _e595 = uv_9[1u];
    uv_9[1u] = (1f - _e595);
    let _e598 = uv_9;
    let _e599 = tile_2;
    texel_6 = ((_e598 * _e599) - vec2(0.5f));
    let _e603 = texel_6;
    first_2 = (floor(_e603) + vec2(0.5f));
    let _e607 = tile_2;
    let _e608 = cell_2;
    origin_3 = (_e607 * vec2<f32>(_e608));
    let _e611 = origin_3;
    let _e612 = first_2;
    let _e613 = tile_2;
    let _e618 = size_6;
    lo_5 = ((_e611 + clamp(_e612, vec2<f32>(0.5f, 0.5f), (_e613 - vec2(0.5f)))) / _e618);
    let _e620 = origin_3;
    let _e621 = first_2;
    let _e624 = tile_2;
    let _e629 = size_6;
    hi_5 = ((_e620 + clamp((_e621 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e624 - vec2(0.5f)))) / _e629);
    let _e631 = texel_6;
    f_9 = fract(_e631);
    let _e634 = p_13[2u];
    z_3 = (_e634 - 0.0000005f);
    let _e636 = lo_5;
    let _e637 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e636, 0f);
    let _e640 = hi_5[0u];
    let _e642 = lo_5[1u];
    let _e644 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e640, _e642), 0f);
    let _e647 = lo_5[0u];
    let _e649 = hi_5[1u];
    let _e651 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e647, _e649), 0f);
    let _e653 = hi_5;
    let _e654 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e653, 0f);
    storedDepth = vec4<f32>(_e637.x, _e644.x, _e651.x, _e654.x);
    let _e657 = entersSurface_u0028_();
    lightEnters_2 = _e657;
    let _e658 = lightEnters_2;
    if _e658 {
        let _e660 = cell_2[1u];
        let _e663 = cell_2[0u];
        param_230 = ((6i * _e660) + _e663);
        let _e665 = localShadowMatrix_u0028_i1_u003b((&param_230));
        m_1 = _e665;
        let _e668 = m_1[0][2u];
        let _e671 = m_1[1][2u];
        let _e674 = m_1[2][2u];
        alongZ = vec3<f32>(_e668, _e671, _e674);
        let _e678 = m_1[0][3u];
        let _e681 = m_1[1][3u];
        let _e684 = m_1[2][3u];
        alongW = vec3<f32>(_e678, _e681, _e684);
        let _e686 = alongZ;
        let _e687 = alongW;
        let _e689 = alongW;
        let _e690 = alongW;
        slope_1 = (dot(_e686, _e687) / dot(_e689, _e690));
        let _e695 = m_1[3][2u];
        let _e696 = slope_1;
        let _e699 = m_1[3][3u];
        start_3 = (_e695 - (_e696 * _e699));
        let _e703 = clip_4[3u];
        let _e704 = start_3;
        let _e705 = storedDepth;
        let _e706 = slope_1;
        gap_5 = (vec4(_e703) - (vec4(_e704) / min((_e705 - vec4(_e706)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e715 = gap_5[0u];
        param_231 = _e715;
        let _e716 = pastOccluder_u0028_f1_u003b((&param_231));
        a_7 = _e716;
        let _e718 = gap_5[1u];
        param_232 = _e718;
        let _e719 = pastOccluder_u0028_f1_u003b((&param_232));
        b_5 = _e719;
        let _e721 = gap_5[2u];
        param_233 = _e721;
        let _e722 = pastOccluder_u0028_f1_u003b((&param_233));
        c_10 = _e722;
        let _e724 = gap_5[3u];
        param_234 = _e724;
        let _e725 = pastOccluder_u0028_f1_u003b((&param_234));
        d_24 = _e725;
    } else {
        let _e726 = z_3;
        let _e728 = storedDepth[0u];
        a_7 = step(_e726, _e728);
        let _e730 = z_3;
        let _e732 = storedDepth[1u];
        b_5 = step(_e730, _e732);
        let _e734 = z_3;
        let _e736 = storedDepth[2u];
        c_10 = step(_e734, _e736);
        let _e738 = z_3;
        let _e740 = storedDepth[3u];
        d_24 = step(_e738, _e740);
    }
    let _e742 = a_7;
    let _e743 = b_5;
    let _e745 = f_9[0u];
    let _e747 = c_10;
    let _e748 = d_24;
    let _e750 = f_9[0u];
    let _e753 = f_9[1u];
    let _e755 = (*setting);
    return mix(mix(mix(_e742, _e743, _e745), mix(_e747, _e748, _e750), _e753), 1f, fract(_e755));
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

    let _e449 = (*v_9);
    let _e450 = (*l_5);
    param_235 = (_e449 + _e450);
    let _e452 = (*n_17);
    param_236 = _e452;
    let _e453 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
    h_5 = _e453;
    let _e454 = (*n_17);
    let _e455 = (*l_5);
    nl_2 = clamp(dot(_e454, _e455), 0f, 1f);
    let _e458 = (*n_17);
    let _e459 = (*v_9);
    nv_2 = clamp(dot(_e458, _e459), 0f, 1f);
    let _e462 = (*n_17);
    let _e463 = h_5;
    nh_1 = clamp(dot(_e462, _e463), 0f, 1f);
    let _e466 = (*v_9);
    let _e467 = h_5;
    vh_1 = clamp(dot(_e466, _e467), 0f, 1f);
    let _e470 = (*roughness_6);
    let _e471 = (*roughness_6);
    alpha = (_e470 * _e471);
    let _e473 = alpha;
    let _e474 = alpha;
    a2_1 = (_e473 * _e474);
    let _e476 = nh_1;
    let _e477 = nh_1;
    let _e480 = a2_1;
    let _e481 = nh_1;
    let _e483 = nh_1;
    f_10 = ((1f - (_e476 * _e477)) + ((_e480 * _e481) * _e483));
    let _e486 = a2_1;
    let _e487 = f_10;
    let _e489 = f_10;
    distribution = (_e486 / ((3.1415927f * _e487) * _e489));
    let _e492 = nl_2;
    let _e493 = nv_2;
    let _e494 = nv_2;
    let _e496 = a2_1;
    let _e499 = a2_1;
    let _e503 = nv_2;
    let _e504 = nl_2;
    let _e505 = nl_2;
    let _e507 = a2_1;
    let _e510 = a2_1;
    smith_1 = ((_e492 * sqrt((((_e493 * _e494) * (1f - _e496)) + _e499))) + (_e503 * sqrt((((_e504 * _e505) * (1f - _e507)) + _e510))));
    let _e515 = smith_1;
    if (_e515 > 0f) {
        let _e517 = (*highlight_1);
        let _e518 = distribution;
        let _e520 = smith_1;
        local_48 = ((_e517 * _e518) * (0.5f / _e520));
    } else {
        local_48 = 0f;
    }
    let _e523 = local_48;
    specular = _e523;
    let _e524 = vh_1;
    schlick_1 = pow((1f - _e524), 5f);
    let _e527 = (*base_4);
    let _e530 = specular;
    let _e532 = schlick_1;
    dielectric = mix((_e527 / vec3(3.1415927f)), vec3(_e530), vec3((1f * (0.04f + (0.96f * _e532)))));
    let _e538 = (*base_4);
    let _e539 = schlick_1;
    let _e542 = specular;
    metal = (mix(_e538, vec3<f32>(1f, 1f, 1f), vec3(_e539)) * _e542);
    let _e544 = nl_2;
    let _e546 = dielectric;
    let _e547 = metal;
    let _e548 = (*metallic_3);
    return (mix(_e546, _e547, vec3(_e548)) * (3.1415927f * _e544));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e429 = (*scatter)[0u];
    let _e431 = (*scatter)[1u];
    let _e433 = (*scatter)[2u];
    mostScatter = max(_e429, max(_e431, _e433));
    let _e436 = (*shadow_1);
    let _e439 = mostScatter;
    let _e440 = (*scatter);
    return pow(vec3(max(_e436, 0.00001f)), clamp((vec3(_e439) / max(_e440, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e447 = (*v_10);
    let _e448 = (*l_6);
    param_237 = (_e447 + _e448);
    let _e450 = (*n_18);
    param_238 = _e450;
    let _e451 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
    h_6 = _e451;
    let _e452 = (*n_18);
    let _e453 = (*l_6);
    let _e456 = (*smoothNormal);
    let _e457 = (*l_6);
    let _e460 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e452, _e453)), vec3(dot(_e456, _e457)), min((_e460 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e464 = facing_1;
    let _e465 = (*scatter_1);
    let _e467 = (*scatter_1);
    wrapLight = clamp(((_e464 + _e465) / (vec3(1f) + _e467)), vec3(0f), vec3(1f));
    let _e474 = wrapLight;
    let _e476 = (*scatter_1);
    let _e480 = (*scatter_1);
    let _e484 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e474, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e476)) * (vec3(2f) + _e480)) / (vec3(2f) + (_e484 * 2f)));
    let _e489 = (*v_10);
    let _e490 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e489, _e490), 0f, 1f)), 5f))));
    let _e498 = (*base_5);
    let _e499 = fresnel;
    let _e502 = wrapDiffuse;
    param_239 = vec3<f32>(0f, 0f, 0f);
    param_240 = 0f;
    let _e504 = (*roughness_7);
    param_241 = _e504;
    let _e505 = (*highlight_2);
    param_242 = _e505;
    let _e506 = (*n_18);
    param_243 = _e506;
    let _e507 = (*v_10);
    param_244 = _e507;
    let _e508 = (*l_6);
    param_245 = _e508;
    let _e509 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
    return (((_e498 * (1f - _e499)) * _e502) + _e509);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e427 = (*width_1);
    let _e429 = (*offset_13);
    let _e431 = (*offset_13);
    let _e433 = (*width_1);
    let _e434 = (*width_1);
    return ((0.3989423f / _e427) * exp((((-0.5f * _e429) * _e431) / (_e433 * _e434))));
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

    let _e461 = (*highlight_3);
    (*highlight_3) = (_e461 * 1f);
    let _e463 = (*t_3);
    let _e464 = (*l_7);
    sinL = clamp(dot(_e463, _e464), -1f, 1f);
    let _e467 = (*t_3);
    let _e468 = (*v_11);
    sinV = clamp(dot(_e467, _e468), -1f, 1f);
    let _e471 = sinV;
    let _e473 = sinL;
    cosD = cos((0.5f * abs((asin(_e471) - asin(_e473)))));
    let _e479 = (*l_7);
    let _e480 = sinL;
    let _e481 = (*t_3);
    lAcross = (_e479 - (_e481 * _e480));
    let _e484 = (*v_11);
    let _e485 = sinV;
    let _e486 = (*t_3);
    vAcross = (_e484 - (_e486 * _e485));
    let _e489 = lAcross;
    let _e490 = vAcross;
    let _e492 = lAcross;
    let _e493 = lAcross;
    let _e495 = vAcross;
    let _e496 = vAcross;
    cosPhi = (dot(_e489, _e490) * inverseSqrt(((dot(_e492, _e493) * dot(_e495, _e496)) + 0.000001f)));
    let _e502 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e502)), 0f, 1f));
    let _e507 = (*roughness_8);
    let _e508 = (*roughness_8);
    width_2 = max((_e507 * _e508), 0.03f);
    let _e513 = unnamed.drawFiber[1u];
    scaleLean = _e513;
    let _e514 = sinL;
    let _e515 = sinV;
    sinSum = (_e514 + _e515);
    let _e517 = (*v_11);
    let _e518 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e517, _e518))), 0f, 1f))), 5f);
    let _e526 = (*base_6);
    hairPigment = clamp(_e526, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e528 = (*highlight_3);
    let _e529 = sinSum;
    let _e530 = scaleLean;
    let _e533 = width_2;
    param_246 = _e533;
    param_247 = (_e529 + (2f * _e530));
    let _e534 = strandLobe_u0028_f1_u003b_f1_u003b((&param_246), (&param_247));
    let _e537 = cosHalf;
    let _e539 = grazeWeight;
    light_9 = vec3(((((_e528 * _e534) * 0.25f) * _e537) * (0.0465f + (0.9535f * _e539))));
    let _e544 = cosD;
    let _e546 = cosD;
    bentIndex = ((1.19f / _e544) + (0.36f * _e546));
    let _e549 = cosPhi;
    let _e552 = bentIndex;
    let _e555 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e549)) / _e552)) * _e555);
    let _e557 = cosD;
    let _e558 = h_7;
    let _e559 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e557 * sqrt(clamp((1f - (_e558 * _e559)), 0f, 1f)))), 5f))));
    let _e570 = hairPigment;
    let _e571 = h_7;
    let _e572 = h_7;
    let _e574 = bentIndex;
    let _e575 = bentIndex;
    let _e582 = cosD;
    passOnce = pow(_e570, vec3(((0.5f * sqrt(clamp((1f - ((_e571 * _e572) / (_e574 * _e575))), 0f, 1f))) / _e582)));
    let _e588 = unnamed.drawFiber[0u];
    let _e589 = width_2;
    let _e591 = sinSum;
    let _e592 = scaleLean;
    param_248 = (0.5f * _e589);
    param_249 = (_e591 - _e592);
    let _e594 = strandLobe_u0028_f1_u003b_f1_u003b((&param_248), (&param_249));
    let _e596 = cosPhi;
    let _e601 = passIn;
    let _e603 = passIn;
    let _e605 = passOnce;
    let _e607 = light_9;
    light_9 = (_e607 + (_e605 * ((((_e588 * _e594) * exp(((-3.65f * _e596) - 3.98f))) * _e601) * _e603)));
    let _e609 = cosD;
    edge_4 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e609)), 5f))));
    let _e616 = (*highlight_3);
    let _e617 = width_2;
    let _e619 = sinSum;
    let _e620 = scaleLean;
    param_250 = (2f * _e617);
    param_251 = (_e619 - (4f * _e620));
    let _e623 = strandLobe_u0028_f1_u003b_f1_u003b((&param_250), (&param_251));
    let _e625 = cosPhi;
    let _e630 = edge_4;
    let _e632 = edge_4;
    let _e634 = edge_4;
    let _e637 = hairPigment;
    let _e638 = cosD;
    let _e643 = light_9;
    light_9 = (_e643 + (pow(_e637, vec3((0.8f / _e638))) * (((((_e616 * _e623) * exp(((17f * _e625) - 16.78f))) * _e630) * _e632) * (1f - _e634))));
    let _e645 = vAcross;
    param_252 = _e645;
    let _e646 = (*v_11);
    param_253 = _e646;
    let _e647 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
    facing_2 = _e647;
    let _e648 = facing_2;
    let _e649 = (*l_7);
    wrapLight_1 = clamp(((dot(_e648, _e649) + 1f) * 0.25f), 0f, 1f);
    let _e654 = hairPigment;
    pigmentLuma = max(dot(_e654, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e657 = hairPigment;
    let _e659 = wrapLight_1;
    let _e663 = hairPigment;
    let _e664 = pigmentLuma;
    let _e667 = (*shadow_2);
    let _e672 = light_9;
    light_9 = (_e672 + (((sqrt(_e657) * _e659) / vec3(3.1415927f)) * pow((_e663 / vec3(_e664)), vec3((1f - _e667)))));
    let _e674 = light_9;
    return (max(_e674, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_254: vec2<f32>;
    var center_2: vec2<f32>;
    var param_255: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_49: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e441 = layer_5;
        if (_e441 < 2i) {
            let _e443 = (*xz);
            let _e445 = layer_5;
            let _e448 = layer_5;
            p_14 = ((_e443 * 3.1f) + vec2<f32>((f32(_e445) * 17.3f), (f32(_e448) * 7.9f)));
            let _e453 = p_14;
            cell_3 = floor(_e453);
            let _e455 = cell_3;
            let _e456 = layer_5;
            param_254 = (_e455 + vec2((f32(_e456) * 31f)));
            let _e461 = hash21_u0028_vf2_u003b((&param_254));
            seed = _e461;
            let _e462 = cell_3;
            let _e465 = seed;
            let _e466 = cell_3;
            param_255 = (_e466 + vec2(5.7f));
            let _e469 = hash21_u0028_vf2_u003b((&param_255));
            center_2 = ((_e462 + vec2(0.25f)) + (vec2<f32>(_e465, _e469) * 0.5f));
            let _e473 = (*time);
            let _e475 = seed;
            age = fract(((_e473 * 1.1f) + (_e475 * 7.3f)));
            let _e479 = p_14;
            let _e480 = center_2;
            d_25 = (_e479 - _e480);
            let _e482 = d_25;
            r_4 = length(_e482);
            let _e484 = r_4;
            let _e485 = age;
            ring = (_e484 - (_e485 * 0.45f));
            let _e488 = ring;
            let _e491 = ring;
            let _e493 = ring;
            let _e498 = age;
            wave = ((sin((_e488 * 42f)) * exp(((-(_e491) * _e493) * 160f))) * (1f - _e498));
            let _e501 = r_4;
            if (_e501 > 0.0001f) {
                let _e503 = d_25;
                let _e504 = r_4;
                let _e507 = wave;
                local_49 = ((_e503 / vec2(_e504)) * _e507);
            } else {
                local_49 = vec2<f32>(0f, 0f);
            }
            let _e509 = local_49;
            let _e510 = slope_2;
            slope_2 = (_e510 + _e509);
            continue;
        } else {
            break;
        }
        continuing {
            let _e512 = layer_5;
            layer_5 = (_e512 + 1i);
        }
    }
    let _e514 = slope_2;
    return (_e514 * 0.5f);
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
    var local_50: vec2<f32>;
    var param_266: vec2<f32>;
    var param_267: f32;
    var level_2: f32;
    var lying: f32;
    var param_268: vec2<f32>;

    let _e459 = world_1;
    param_256 = _e459;
    let _e460 = shelterCover_u0028_vf3_u003b((&param_256));
    boxes = _e460;
    let _e461 = boxes;
    let _e462 = world_1;
    param_257 = _e462;
    let _e463 = (*geometric);
    param_258 = _e463;
    param_259 = 0i;
    let _e464 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_257), (&param_258), (&param_259));
    cover_3 = max(_e461, _e464);
    let _e469 = unnamed_1.weatherData[0i][0u];
    let _e473 = unnamed_1.weatherData[1i][0u];
    let _e474 = cover_3;
    wet = mix(_e469, _e473, _e474);
    snow = 0f;
    let _e479 = unnamed_1.weatherData[0i][2u];
    let _e483 = unnamed_1.weatherData[1i][1u];
    if ((_e479 + _e483) > 0f) {
        let _e489 = unnamed_1.weatherData[0i][2u];
        let _e493 = unnamed_1.weatherData[1i][1u];
        let _e494 = boxes;
        let _e495 = world_1;
        param_260 = _e495;
        let _e496 = (*geometric);
        param_261 = _e496;
        param_262 = 1i;
        let _e497 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_260), (&param_261), (&param_262));
        snow = mix(_e489, _e493, max(_e494, _e497));
    }
    let _e503 = unnamed_1.weatherData[0i][1u];
    let _e504 = cover_3;
    puddles = (_e503 * (1f - _e504));
    let _e510 = unnamed_1.weatherData[20i][3u];
    let _e511 = cover_3;
    rings = (_e510 * (1f - _e511));
    let _e515 = (*geometric)[1u];
    up_1 = clamp(_e515, 0f, 1f);
    let _e517 = world_1;
    let _e522 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e517.xz / vec2(max(_e522, 0.001f)));
    let _e526 = xz_1;
    param_263 = _e526;
    let _e527 = noise2_u0028_vf2_u003b((&param_263));
    let _e529 = xz_1;
    param_264 = ((_e529 * 2.7f) + vec2(3.1f));
    let _e533 = noise2_u0028_vf2_u003b((&param_264));
    let _e536 = xz_1;
    param_265 = ((_e536 * 7.3f) + vec2(1.7f));
    let _e540 = noise2_u0028_vf2_u003b((&param_265));
    pattern = (((0.62f * _e527) + (0.26f * _e533)) + (0.12f * _e540));
    let _e543 = wet;
    if (_e543 > 0f) {
        let _e545 = wet;
        let _e546 = up_1;
        let _e550 = pattern;
        w_2 = ((_e545 * (0.45f + (0.55f * _e546))) * (0.85f + (0.3f * _e550)));
        let _e554 = w_2;
        w_2 = clamp(_e554, 0f, 1f);
        let _e556 = w_2;
        let _e558 = (*metallic_4);
        let _e562 = (*base_7);
        (*base_7) = (_e562 * (1f - ((0.5f * _e556) * (1f - _e558))));
        let _e564 = (*roughness_9);
        let _e565 = (*roughness_9);
        let _e567 = w_2;
        (*roughness_9) = mix(_e564, min(_e565, 0.12f), _e567);
    }
    let _e569 = puddles;
    let _e571 = up_1;
    if ((_e569 > 0f) && (_e571 > 0.9f)) {
        let _e574 = puddles;
        let _e577 = puddles;
        let _e580 = pattern;
        let _e583 = up_1;
        water = (smoothstep(((1f - _e574) - 0.04f), ((1f - _e577) + 0.04f), (1f - _e580)) * smoothstep(0.9f, 0.97f, _e583));
        let _e586 = water;
        let _e588 = (*metallic_4);
        let _e592 = (*base_7);
        (*base_7) = (_e592 * (1f - ((0.35f * _e586) * (1f - _e588))));
        let _e594 = (*metallic_4);
        let _e595 = water;
        (*metallic_4) = mix(_e594, 0f, _e595);
        let _e597 = (*roughness_9);
        let _e598 = water;
        (*roughness_9) = mix(_e597, 0.02f, _e598);
        let _e600 = (*ao_2);
        let _e601 = water;
        (*ao_2) = mix(_e600, 1f, _e601);
        let _e603 = rings;
        if (_e603 > 0f) {
            let _e605 = rings;
            let _e606 = world_1;
            param_266 = _e606.xz;
            let _e610 = unnamed.camera[3u];
            param_267 = _e610;
            let _e611 = ripples_u0028_vf2_u003b_f1_u003b((&param_266), (&param_267));
            local_50 = (_e611 * _e605);
        } else {
            local_50 = vec2<f32>(0f, 0f);
        }
        let _e613 = local_50;
        slope_3 = _e613;
        let _e614 = (*n_19);
        let _e616 = slope_3[0u];
        let _e619 = slope_3[1u];
        let _e623 = water;
        (*n_19) = normalize(mix(_e614, normalize(vec3<f32>(-(_e616), 1f, -(_e619))), vec3(_e623)));
    }
    let _e627 = snow;
    if (_e627 > 0f) {
        let _e629 = up_1;
        level_2 = smoothstep(0.35f, 0.8f, _e629);
        let _e631 = level_2;
        let _e632 = snow;
        let _e635 = snow;
        let _e638 = pattern;
        let _e641 = world_1;
        param_268 = (_e641.xz * 9.1f);
        let _e644 = noise2_u0028_vf2_u003b((&param_268));
        lying = (_e631 * smoothstep(((1f - _e632) - 0.1f), ((1f - _e635) + 0.1f), ((1f - (0.5f * _e638)) - (0.5f * _e644))));
        let _e649 = lying;
        snowCover = _e649;
        let _e650 = (*base_7);
        let _e651 = lying;
        (*base_7) = mix(_e650, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e651));
        let _e654 = (*metallic_4);
        let _e655 = lying;
        (*metallic_4) = mix(_e654, 0f, _e655);
        let _e657 = (*roughness_9);
        let _e658 = lying;
        (*roughness_9) = mix(_e657, 0.7f, _e658);
        let _e660 = (*ao_2);
        let _e661 = lying;
        (*ao_2) = mix(_e660, 1f, _e661);
        let _e663 = (*n_19);
        let _e664 = (*geometric);
        let _e665 = lying;
        (*n_19) = normalize(mix(_e663, _e664, vec3(_e665)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;

    let _e432 = coord_1;
    let _e433 = dpdx(_e432);
    uvX = _e433;
    let _e434 = coord_1;
    let _e435 = dpdy(_e434);
    uvY = _e435;
    let _e437 = uvX[0u];
    let _e439 = uvY[1u];
    let _e442 = uvX[1u];
    let _e444 = uvY[0u];
    det_1 = ((_e437 * _e439) - (_e442 * _e444));
    let _e447 = (*dpdy_4);
    let _e449 = uvX[0u];
    let _e451 = (*dpdx_4);
    let _e453 = uvY[0u];
    let _e456 = det_1;
    param_269 = (((_e447 * _e449) - (_e451 * _e453)) * select(1f, -1f, (_e456 < 0f)));
    param_270 = vec3<f32>(0f, 1f, 0f);
    let _e460 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_269), (&param_270));
    return _e460;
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
    var local_51: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;

    let _e440 = world_1;
    let _e441 = dpdx(_e440);
    dx = _e441;
    let _e442 = world_1;
    let _e443 = dpdy(_e442);
    dy = _e443;
    let _e444 = coord_1;
    let _e445 = dpdx(_e444);
    uvX_1 = _e445;
    let _e446 = coord_1;
    let _e447 = dpdy(_e446);
    uvY_1 = _e447;
    let _e449 = uvX_1[0u];
    let _e451 = uvY_1[1u];
    let _e454 = uvX_1[1u];
    let _e456 = uvY_1[0u];
    det_2 = ((_e449 * _e451) - (_e454 * _e456));
    let _e459 = det_2;
    let _e460 = det_2;
    let _e462 = uvX_1;
    let _e463 = uvX_1;
    let _e466 = uvY_1;
    let _e467 = uvY_1;
    if ((_e459 * _e460) <= ((0.0000000001f * dot(_e462, _e463)) * dot(_e466, _e467))) {
        let _e471 = (*n_20);
        return _e471;
    }
    let _e472 = dx;
    let _e474 = uvY_1[1u];
    let _e476 = dy;
    let _e478 = uvX_1[1u];
    let _e481 = det_2;
    du = (((_e472 * _e474) - (_e476 * _e478)) * sign(_e481));
    let _e484 = dy;
    let _e486 = uvX_1[0u];
    let _e488 = dx;
    let _e490 = uvY_1[0u];
    let _e493 = det_2;
    dv = (((_e484 * _e486) - (_e488 * _e490)) * sign(_e493));
    let _e496 = du;
    let _e497 = (*n_20);
    let _e498 = (*n_20);
    let _e499 = du;
    tangent = (_e496 - (_e497 * dot(_e498, _e499)));
    let _e503 = tangent;
    let _e504 = tangent;
    let _e506 = du;
    let _e507 = du;
    if (dot(_e503, _e504) <= (0.0000000001f * dot(_e506, _e507))) {
        let _e511 = (*n_20);
        return _e511;
    }
    let _e512 = tangent;
    tangent = normalize(_e512);
    let _e514 = (*n_20);
    let _e515 = tangent;
    bitangent = cross(_e514, _e515);
    let _e517 = bitangent;
    let _e518 = dv;
    handedness = dot(_e517, _e518);
    let _e520 = handedness;
    let _e521 = handedness;
    let _e523 = dv;
    let _e524 = dv;
    if ((_e520 * _e521) <= (0.0000000001f * dot(_e523, _e524))) {
        let _e528 = (*n_20);
        return _e528;
    }
    let _e529 = (*sampleRGB);
    local_51 = ((_e529 * 2f) - vec3(1f));
    let _e535 = unnamed.emissionNormal[3u];
    let _e536 = local_51;
    let _e538 = (_e536.xy * _e535);
    local_51[0u] = _e538.x;
    local_51[1u] = _e538.y;
    let _e543 = tangent;
    let _e545 = local_51[0u];
    let _e547 = bitangent;
    let _e548 = handedness;
    let _e552 = local_51[1u];
    let _e555 = (*n_20);
    let _e557 = local_51[2u];
    param_271 = (((_e543 * _e545) + ((_e547 * sign(_e548)) * _e552)) + (_e555 * _e557));
    let _e560 = (*n_20);
    param_272 = _e560;
    let _e561 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
    return _e561;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_21: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_52: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: f32;
    var param_287: f32;
    var param_288: f32;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var l_8: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var local_53: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var local_54: f32;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec2<f32>;
    var param_307: f32;
    var param_308: vec3<f32>;
    var param_309: f32;
    var param_310: f32;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: f32;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: f32;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: f32;
    var param_327: f32;
    var param_328: f32;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var first_3: i32;
    var count_6: i32;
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
    var param_332: i32;
    var entry: vec2<f32>;
    var local_56: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_333: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_334: i32;
    var intensity_1: vec4<f32>;
    var param_335: i32;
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
    var param_336: i32;
    var param_337: i32;
    var param_338: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_339: i32;
    var settings_1: vec4<f32>;
    var param_340: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_341: f32;
    var param_342: bool;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: f32;
    var param_346: f32;
    var local_57: f32;
    var param_347: i32;
    var param_348: i32;
    var param_349: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_353: f32;
    var param_354: f32;
    var param_355: vec3<f32>;
    var param_356: f32;
    var param_357: f32;
    var param_358: f32;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: f32;
    var param_368: f32;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: f32;
    var param_375: f32;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: f32;
    var param_382: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var param_385: f32;
    var param_386: f32;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_58: f32;
    var reflection_2: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: f32;
    var param_393: f32;
    var param_394: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: f32;
    var param_400: f32;
    var param_401: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: f32;
    var param_406: f32;
    var param_407: vec3<f32>;
    var view_1: i32;
    var param_408: i32;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var param_411: f32;
    var param_412: vec3<f32>;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var param_415: f32;
    var radiance: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var phi_8600_: bool;
    var phi_8656_: bool;
    var phi_8761_: bool;
    var phi_8769_: bool;
    var phi_8781_: bool;
    var phi_8796_: bool;
    var phi_9283_: bool;

    let _e659 = unnamed.baseFactor;
    let _e660 = albedo_1;
    base_8 = (_e659 * _e660);
    let _e663 = unnamed.emissionNormal;
    emission = _e663.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e665 = surfaceNormal_1;
    param_273 = _e665;
    param_274 = vec3<f32>(0f, 1f, 0f);
    let _e666 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
    n_21 = _e666;
    let _e667 = world_1;
    let _e668 = dpdx(_e667);
    dpdx_5 = _e668;
    let _e669 = world_1;
    let _e670 = dpdy(_e669);
    dpdy_5 = _e670;
    let _e672 = gl_FragCoord_1[2u];
    let _e673 = dpdx(_e672);
    let _e675 = gl_FragCoord_1[2u];
    let _e676 = dpdy(_e675);
    depthSlope_2 = vec2<f32>(_e673, _e676);
    let _e679 = metalRoughOcclusion[3u];
    if (_e679 > 0.5f) {
        let _e681 = mapRegion;
        tile_3 = (_e681.zw * 0.5f);
        let _e684 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e684)));
        let _e689 = mapRegion;
        let _e691 = coord_1;
        let _e692 = tile_3;
        let _e694 = edge_5;
        let _e695 = edge_5;
        let _e696 = tile_3;
        let _e697 = edge_5;
        uv_10 = (_e689.xy + clamp((_e691 * _e692), _e694, max(_e695, (_e696 - _e697))));
        let _e702 = uv_10;
        let _e703 = textureSample(atlasTexture, atlasSampler, _e702);
        colorMap = _e703;
        let _e704 = colorMap;
        param_275 = _e704.xyz;
        let _e706 = srgbToLinear_u0028_vf3_u003b((&param_275));
        let _e708 = colorMap[3u];
        let _e713 = base_8;
        base_8 = (_e713 * vec4<f32>(_e706.x, _e706.y, _e706.z, _e708));
        let _e715 = uv_10;
        let _e717 = tile_3[0u];
        let _e720 = textureSample(atlasTexture, atlasSampler, (_e715 + vec2<f32>(_e717, 0f)));
        let _e721 = n_21;
        param_276 = _e721;
        param_277 = _e720.xyz;
        let _e723 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_276), (&param_277));
        n_21 = _e723;
        let _e724 = uv_10;
        let _e726 = tile_3[1u];
        let _e729 = textureSample(atlasTexture, atlasSampler, (_e724 + vec2<f32>(0f, _e726)));
        orm = _e729.xyz;
        let _e731 = uv_10;
        let _e732 = tile_3;
        let _e734 = textureSample(atlasTexture, atlasSampler, (_e731 + _e732));
        param_278 = _e734.xyz;
        let _e736 = srgbToLinear_u0028_vf3_u003b((&param_278));
        let _e737 = emission;
        emission = (_e737 * _e736);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e741 = unnamed.drawFiber[3u];
    isStrand = (_e741 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e743 = isStrand;
    if _e743 {
        let _e746 = unnamed.drawFiber[3u];
        if (_e746 > 1.5f) {
            let _e748 = surfaceNormal_1;
            param_279 = _e748;
            param_280 = vec3<f32>(0f, 1f, 0f);
            let _e749 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
            local_52 = _e749;
        } else {
            let _e750 = dpdx_5;
            param_281 = _e750;
            let _e751 = dpdy_5;
            param_282 = _e751;
            let _e752 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_281), (&param_282));
            local_52 = _e752;
        }
        let _e753 = local_52;
        strand = _e753;
    }
    let _e755 = unnamed.drawScatter;
    scatter_2 = _e755.xyz;
    let _e758 = metalRoughOcclusion[0u];
    let _e760 = orm[2u];
    metallic_5 = clamp((_e758 * _e760), 0f, 1f);
    let _e764 = metalRoughOcclusion[1u];
    let _e766 = orm[1u];
    roughness_10 = clamp((_e764 * _e766), 0.045f, 1f);
    let _e770 = orm[0u];
    let _e772 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e770, _e772);
    let _e775 = unnamed.drawThin;
    thin = _e775.xyz;
    let _e780 = unnamed_1.weatherData[1i][3u];
    let _e781 = (_e780 > 0f);
    phi_8600_ = _e781;
    if !(_e781) {
        let _e785 = unnamed_1.weatherData[0i];
        let _e788 = unnamed_1.weatherData[0i];
        let _e793 = unnamed_1.weatherData[1i][0u];
        let _e798 = unnamed_1.weatherData[1i][1u];
        phi_8600_ = (((dot(_e785, _e788) + _e793) + _e798) > 0f);
    }
    let _e802 = phi_8600_;
    weather = _e802;
    if NO_WEATHER {
        weather = false;
    }
    let _e803 = weather;
    if _e803 {
        let _e804 = base_8;
        b_6 = _e804.xyz;
        let _e806 = surfaceNormal_1;
        param_283 = _e806;
        param_284 = vec3<f32>(0f, 1f, 0f);
        let _e807 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_283), (&param_284));
        let _e808 = b_6;
        param_285 = _e808;
        let _e809 = metallic_5;
        param_286 = _e809;
        let _e810 = roughness_10;
        param_287 = _e810;
        let _e811 = ao_3;
        param_288 = _e811;
        let _e812 = n_21;
        param_289 = _e812;
        param_290 = _e807;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290));
        let _e813 = param_285;
        b_6 = _e813;
        let _e814 = param_286;
        metallic_5 = _e814;
        let _e815 = param_287;
        roughness_10 = _e815;
        let _e816 = param_288;
        ao_3 = _e816;
        let _e817 = param_289;
        n_21 = _e817;
        let _e818 = b_6;
        base_8[0u] = _e818.x;
        base_8[1u] = _e818.y;
        base_8[2u] = _e818.z;
    }
    let _e825 = base_8;
    shadedBase = _e825.xyz;
    let _e827 = metallic_5;
    let _e829 = snowCover;
    let _e832 = scatter_2;
    scatter_2 = (_e832 * ((1f - _e827) * (1f - _e829)));
    let _e836 = unnamed.drawScatter[3u];
    let _e837 = (_e836 > 0f);
    phi_8656_ = _e837;
    if _e837 {
        let _e838 = scatter_2;
        phi_8656_ = any((_e838 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e842 = phi_8656_;
    isSoft = _e842;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e843 = surfaceNormal_1;
    param_291 = _e843;
    let _e844 = n_21;
    param_292 = _e844;
    let _e845 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_291), (&param_292));
    smoothNormal_1 = _e845;
    let _e846 = snowCover;
    if (_e846 > 0.5f) {
        isStrand = false;
    }
    let _e848 = isSoft;
    if _e848 {
        let _e851 = unnamed.drawScatter[3u];
        lightDepth = _e851;
        let _e852 = smoothNormal_1;
        let _e855 = unnamed.drawScatter[3u];
        shadowOffset = (_e852 * _e855);
    }
    let _e857 = isStrand;
    if _e857 {
        isSoft = false;
        let _e860 = unnamed.drawFiber[2u];
        lightDepth = _e860;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e861 = metallic_5;
    let _e863 = snowCover;
    let _e866 = thin;
    thin = (_e866 * ((1f - _e861) * (1f - _e863)));
    let _e868 = thin;
    translucent = any((_e868 > vec3<f32>(0f, 0f, 0f)));
    let _e871 = shadedBase;
    let _e872 = thin;
    let _e877 = shadedBase;
    shadedBase = (_e877 / max(vec3<f32>(1f, 1f, 1f), (_e871 * (vec3(1f) + _e872))));
    let _e879 = shadedBase;
    let _e880 = thin;
    farBase = (_e879 * _e880);
    let _e883 = unnamed.camera;
    let _e885 = world_1;
    param_293 = (_e883.xyz - _e885);
    let _e887 = n_21;
    param_294 = _e887;
    let _e888 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
    v_12 = _e888;
    let _e890 = unnamed.sun;
    param_295 = _e890.xyz;
    param_296 = vec3<f32>(0f, 0f, 0f);
    let _e892 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_295), (&param_296));
    l_8 = _e892;
    let _e893 = isStrand;
    if _e893 {
        let _e896 = unnamed.drawFiber[3u];
        if (_e896 > 1.5f) {
            let _e898 = strand;
            let _e899 = v_12;
            param_297 = (_e898 + (_e899 * 0.5f));
            let _e902 = strand;
            param_298 = _e902;
            let _e903 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_297), (&param_298));
            local_53 = _e903;
        } else {
            let _e904 = v_12;
            let _e905 = strand;
            let _e906 = v_12;
            let _e907 = strand;
            param_299 = (_e904 - (_e905 * dot(_e906, _e907)));
            let _e911 = n_21;
            param_300 = _e911;
            let _e912 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
            local_53 = _e912;
        }
        let _e913 = local_53;
        n_21 = _e913;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8761_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e917 = unnamed_1.cascadeView[3u];
        phi_8761_ = (_e917 < 0.5f);
    }
    let _e920 = phi_8761_;
    phi_8769_ = _e920;
    if !(_e920) {
        let _e922 = n_21;
        let _e923 = l_8;
        phi_8769_ = (dot(_e922, _e923) > 0f);
    }
    let _e927 = phi_8769_;
    let _e928 = translucent;
    let _e930 = isSoft;
    let _e932 = isStrand;
    let _e933 = (((_e927 || _e928) || _e930) || _e932);
    phi_8781_ = _e933;
    if !(_e933) {
        let _e935 = debugView_u0028_();
        phi_8781_ = (_e935 == 9i);
    }
    let _e938 = phi_8781_;
    if _e938 {
        let _e939 = surfaceNormal_1;
        param_301 = _e939;
        let _e940 = n_21;
        param_302 = _e940;
        let _e941 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_301), (&param_302));
        let _e942 = translucent;
        phi_8796_ = _e942;
        if _e942 {
            let _e943 = n_21;
            let _e944 = l_8;
            phi_8796_ = (dot(_e943, _e944) < 0f);
        }
        let _e948 = phi_8796_;
        if _e948 {
            let _e951 = unnamed.drawThin[3u];
            local_54 = _e951;
        } else {
            local_54 = 0f;
        }
        param_303 = _e941;
        let _e952 = dpdx_5;
        param_304 = _e952;
        let _e953 = dpdy_5;
        param_305 = _e953;
        let _e954 = depthSlope_2;
        param_306 = _e954;
        let _e955 = local_54;
        param_307 = _e955;
        let _e956 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_303), (&param_304), (&param_305), (&param_306), (&param_307));
        shadow_3 = _e956;
        let _e957 = shadow_3;
        if (_e957 > 0f) {
            let _e959 = isStrand;
            if _e959 {
                let _e960 = shadedBase;
                param_308 = _e960;
                let _e961 = roughness_10;
                param_309 = _e961;
                param_310 = 1f;
                let _e962 = strand;
                param_311 = _e962;
                let _e963 = v_12;
                param_312 = _e963;
                let _e964 = l_8;
                param_313 = _e964;
                let _e965 = shadow_3;
                param_314 = _e965;
                let _e966 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_308), (&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314));
                direct_1 = _e966;
            } else {
                let _e967 = isSoft;
                if _e967 {
                    let _e968 = shadedBase;
                    param_315 = _e968;
                    let _e969 = roughness_10;
                    param_316 = _e969;
                    param_317 = 1f;
                    let _e970 = scatter_2;
                    param_318 = _e970;
                    let _e971 = n_21;
                    param_319 = _e971;
                    let _e972 = smoothNormal_1;
                    param_320 = _e972;
                    let _e973 = v_12;
                    param_321 = _e973;
                    let _e974 = l_8;
                    param_322 = _e974;
                    let _e975 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322));
                    let _e976 = shadow_3;
                    param_323 = _e976;
                    let _e977 = scatter_2;
                    param_324 = _e977;
                    let _e978 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_323), (&param_324));
                    let _e979 = shadow_3;
                    direct_1 = (_e975 * (_e978 / vec3(_e979)));
                } else {
                    let _e983 = shadedBase;
                    param_325 = _e983;
                    let _e984 = metallic_5;
                    param_326 = _e984;
                    let _e985 = roughness_10;
                    param_327 = _e985;
                    param_328 = 1f;
                    let _e986 = n_21;
                    param_329 = _e986;
                    let _e987 = v_12;
                    param_330 = _e987;
                    let _e988 = l_8;
                    param_331 = _e988;
                    let _e989 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331));
                    direct_1 = _e989;
                }
            }
            let _e990 = translucent;
            if _e990 {
                let _e991 = farBase;
                let _e992 = n_21;
                let _e993 = l_8;
                let _e999 = direct_1;
                direct_1 = (_e999 + (_e991 * (0.96f * max(-(dot(_e992, _e993)), 0f))));
            }
            let _e1003 = unnamed_1.skyLight[0i];
            let _e1005 = shadow_3;
            let _e1007 = direct_1;
            direct_1 = (_e1007 * (_e1003.xyz * _e1005));
        }
    }
    first_3 = 0i;
    count_6 = 0i;
    let _e1012 = unnamed_1.localLights[0i][0u];
    clustered = (_e1012 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1014 = clustered;
    if _e1014 {
        let _e1017 = unnamed_1.localLights[1i];
        grid_3 = _e1017;
        let _e1020 = unnamed_1.localLights[2i];
        slices = _e1020;
        let _e1021 = screenPosition;
        let _e1024 = screenPosition[2u];
        ndc_7 = (_e1021.xy / vec2(_e1024));
        let _e1027 = ndc_7;
        let _e1031 = grid_3;
        let _e1035 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1027 * 0.5f) + vec2(0.5f)) * _e1031.xy)), vec2<f32>(0f, 0f), (_e1035.xy - vec2(1f))));
        let _e1041 = world_1;
        let _e1043 = unnamed.camera;
        range_3 = length((_e1041 - _e1043.xyz));
        let _e1047 = range_3;
        let _e1049 = slices[0u];
        if (_e1047 <= _e1049) {
            local_55 = 0i;
        } else {
            let _e1051 = range_3;
            let _e1053 = slices[0u];
            let _e1057 = slices[1u];
            local_55 = i32(floor((log((_e1051 / _e1053)) * _e1057)));
        }
        let _e1061 = local_55;
        slice = _e1061;
        let _e1062 = slice;
        let _e1064 = grid_3[2u];
        if (_e1062 < i32(_e1064)) {
            let _e1067 = slice;
            let _e1069 = grid_3[1u];
            let _e1073 = tile_4[1u];
            let _e1076 = grid_3[0u];
            let _e1080 = tile_4[0u];
            cluster = ((((_e1067 * i32(_e1069)) + _e1073) * i32(_e1076)) + _e1080);
            let _e1083 = grid_3[3u];
            let _e1085 = cluster;
            param_332 = (i32(_e1083) + (_e1085 / 2i));
            let _e1088 = lightTexel_u0028_i1_u003b((&param_332));
            ranges = _e1088;
            let _e1089 = cluster;
            if ((_e1089 & 1i) == 0i) {
                let _e1092 = ranges;
                local_56 = _e1092.xy;
            } else {
                let _e1094 = ranges;
                local_56 = _e1094.zw;
            }
            let _e1096 = local_56;
            entry = _e1096;
            let _e1098 = entry[0u];
            first_3 = i32(_e1098);
            let _e1101 = entry[1u];
            count_6 = i32(_e1101);
        }
    }
    k_5 = 0i;
    loop {
        let _e1103 = k_5;
        let _e1104 = count_6;
        if (_e1103 < _e1104) {
            let _e1106 = first_3;
            let _e1107 = k_5;
            item = (_e1106 + _e1107);
            let _e1112 = unnamed_1.localLights[2i][2u];
            let _e1114 = item;
            param_333 = (i32(_e1112) + (_e1114 / 4i));
            let _e1117 = lightTexel_u0028_i1_u003b((&param_333));
            let _e1118 = item;
            let _e1119 = (_e1118 & 3i);
            i_10 = i32(select(select(select(_e1117[0i], _e1117[1i], (1i == _e1119)), _e1117[2i], (2i == _e1119)), _e1117[3i], (3i == _e1119)));
            let _e1135 = i_10;
            offset_14 = (4i * _e1135);
            let _e1137 = offset_14;
            param_334 = _e1137;
            let _e1138 = lightTexel_u0028_i1_u003b((&param_334));
            source = _e1138;
            let _e1139 = offset_14;
            param_335 = (_e1139 + 1i);
            let _e1141 = lightTexel_u0028_i1_u003b((&param_335));
            intensity_1 = _e1141;
            let _e1142 = intensity_1;
            if !(any((_e1142.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1147 = source;
            let _e1149 = world_1;
            delta_1 = (_e1147.xyz - _e1149);
            let _e1151 = delta_1;
            let _e1152 = delta_1;
            d2_ = dot(_e1151, _e1152);
            let _e1155 = source[3u];
            let _e1157 = source[3u];
            r2_ = (_e1155 * _e1157);
            let _e1159 = d2_;
            let _e1161 = d2_;
            let _e1162 = r2_;
            if ((_e1159 <= 0.00000000000000000001f) || (_e1161 >= _e1162)) {
                continue;
            }
            let _e1165 = delta_1;
            let _e1166 = d2_;
            toward = (_e1165 * inverseSqrt(_e1166));
            let _e1170 = intensity_1[3u];
            spot_1 = (_e1170 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1173 = intensity_1[3u];
            if (abs((_e1173 - 0.5f)) > 1f) {
                let _e1180 = unnamed_1.localLights[1i][3u];
                let _e1182 = i_10;
                let _e1186 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1180) + (3i * (_e1182 - i32(_e1186))));
                let _e1191 = moreAt;
                param_336 = _e1191;
                let _e1192 = lightTexel_u0028_i1_u003b((&param_336));
                lampMore = _e1192;
                let _e1194 = lampMore[0u];
                let _e1198 = unnamed.drawLayers[0u];
                if ((i32(_e1194) & i32(_e1198)) == 0i) {
                    continue;
                }
                let _e1203 = lampMore[2u];
                isArea = (_e1203 > 0f);
                let _e1205 = isArea;
                if _e1205 {
                    spot_1 = false;
                    let _e1206 = moreAt;
                    param_337 = (_e1206 + 1i);
                    let _e1208 = lightTexel_u0028_i1_u003b((&param_337));
                    areaSide_2 = _e1208;
                    let _e1209 = moreAt;
                    param_338 = (_e1209 + 2i);
                    let _e1211 = lightTexel_u0028_i1_u003b((&param_338));
                    areaRise_2 = _e1211;
                }
            }
            let _e1212 = translucent;
            let _e1213 = isSoft;
            let _e1215 = isStrand;
            litThrough = ((_e1212 || _e1213) || _e1215);
            let _e1217 = n_21;
            let _e1218 = toward;
            let _e1221 = litThrough;
            let _e1224 = isArea;
            if (((dot(_e1217, _e1218) <= 0f) && !(_e1221)) && !(_e1224)) {
                continue;
            }
            let _e1227 = d2_;
            let _e1228 = r2_;
            ratio = (_e1227 / _e1228);
            let _e1230 = ratio;
            let _e1231 = ratio;
            cutoff = max(0f, (1f - (_e1230 * _e1231)));
            let _e1235 = cutoff;
            let _e1236 = cutoff;
            let _e1238 = d2_;
            attenuation = ((_e1235 * _e1236) / max(_e1238, 0.0001f));
            let _e1242 = lampMore[1u];
            if (_e1242 != 0f) {
                let _e1244 = d2_;
                let _e1247 = lampMore[1u];
                let _e1249 = attenuation;
                attenuation = (_e1249 * pow(max(_e1244, 0.0001f), _e1247));
            }
            let _e1251 = offset_14;
            param_339 = (_e1251 + 2i);
            let _e1253 = lightTexel_u0028_i1_u003b((&param_339));
            cone = _e1253;
            let _e1254 = offset_14;
            param_340 = (_e1254 + 3i);
            let _e1256 = lightTexel_u0028_i1_u003b((&param_340));
            settings_1 = _e1256;
            shadowSpread_1 = 1f;
            let _e1257 = spot_1;
            if _e1257 {
                let _e1258 = cone;
                let _e1260 = toward;
                angle_1 = dot(_e1258.xyz, -(_e1260));
                let _e1263 = angle_1;
                let _e1265 = cone[3u];
                if (_e1263 <= _e1265) {
                    continue;
                }
                let _e1268 = settings_1[0u];
                let _e1270 = cone[3u];
                if (_e1268 > _e1270) {
                    let _e1273 = cone[3u];
                    let _e1275 = settings_1[0u];
                    let _e1276 = angle_1;
                    let _e1278 = attenuation;
                    attenuation = (_e1278 * smoothstep(_e1273, _e1275, _e1276));
                }
                let _e1281 = cone[3u];
                let _e1283 = cone[3u];
                let _e1289 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1281 * _e1283)))) / max(0.001f, _e1289));
                let _e1292 = shadowSpread_1;
                if (_e1292 > 1f) {
                    let _e1294 = shadowSpread_1;
                    let _e1295 = angle_1;
                    shadowSpread_1 = max(1f, (_e1294 * _e1295));
                }
            }
            seen_1 = 1f;
            let _e1299 = settings_1[1u];
            if (_e1299 > 0.5f) {
                let _e1301 = d2_;
                let _e1304 = settings_1[1u];
                param_341 = _e1304;
                let _e1305 = spot_1;
                param_342 = _e1305;
                let _e1306 = source;
                param_343 = _e1306.xyz;
                let _e1308 = toward;
                param_344 = _e1308;
                param_345 = sqrt(_e1301);
                let _e1309 = shadowSpread_1;
                param_346 = _e1309;
                let _e1310 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
                seen_1 = _e1310;
            }
            phi_9283_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1313 = lampMore[3u];
                phi_9283_ = (_e1313 <= 0.5f);
            }
            let _e1316 = phi_9283_;
            if _e1316 {
                local_57 = 1f;
            } else {
                let _e1318 = lampMore[3u];
                let _e1321 = world_1;
                let _e1322 = smokeBall;
                let _e1326 = smokeBall[3u];
                let _e1327 = toward;
                let _e1330 = source;
                let _e1333 = i_10;
                param_347 = _e1333;
                param_348 = (i32(_e1318) - 1i);
                param_349 = (((_e1321 + _e1322.xyz) + (_e1327 * _e1326)) - _e1330.xyz);
                let _e1334 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_347), (&param_348), (&param_349));
                local_57 = _e1334;
            }
            let _e1335 = local_57;
            let _e1336 = seen_1;
            seen_1 = (_e1336 * _e1335);
            let _e1338 = seen_1;
            let _e1339 = attenuation;
            attenuation = (_e1339 * _e1338);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1341 = isArea;
            if _e1341 {
                let _e1342 = cone;
                let _e1344 = toward;
                if (dot(_e1342.xyz, _e1344) >= 0f) {
                    continue;
                }
                let _e1347 = delta_1;
                param_350 = _e1347;
                let _e1348 = areaSide_2;
                param_351 = _e1348.xyz;
                let _e1350 = areaRise_2;
                param_352 = _e1350.xyz;
                let _e1352 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_350), (&param_351), (&param_352));
                areaArriving = _e1352;
                let _e1353 = areaArriving;
                solidAngle_1 = length(_e1353);
                let _e1355 = solidAngle_1;
                if (_e1355 <= 0.000000001f) {
                    continue;
                }
                let _e1357 = areaArriving;
                let _e1358 = solidAngle_1;
                toward = (_e1357 / vec3(_e1358));
                let _e1361 = d2_;
                let _e1363 = solidAngle_1;
                let _e1366 = lampMore[2u];
                let _e1368 = attenuation;
                attenuation = (_e1368 * ((max(_e1361, 0.0001f) * _e1363) / _e1366));
                let _e1370 = n_21;
                let _e1371 = toward;
                areaUpright = dot(_e1370, _e1371);
                let _e1373 = litThrough;
                if !(_e1373) {
                    let _e1375 = solidAngle_1;
                    let _e1377 = areaUpright;
                    param_353 = _e1377;
                    param_354 = (_e1375 / 3.1415927f);
                    let _e1378 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_353), (&param_354));
                    areaRisen = _e1378;
                    let _e1379 = shadedBase;
                    param_355 = _e1379;
                    let _e1380 = metallic_5;
                    param_356 = _e1380;
                    let _e1381 = roughness_10;
                    param_357 = _e1381;
                    let _e1383 = settings_1[3u];
                    param_358 = _e1383;
                    let _e1384 = n_21;
                    param_359 = _e1384;
                    let _e1385 = v_12;
                    param_360 = _e1385;
                    let _e1386 = delta_1;
                    param_361 = _e1386;
                    let _e1387 = areaSide_2;
                    param_362 = _e1387.xyz;
                    let _e1389 = areaRise_2;
                    param_363 = _e1389.xyz;
                    let _e1391 = cone;
                    param_364 = _e1391.xyz;
                    let _e1393 = solidAngle_1;
                    param_365 = _e1393;
                    let _e1394 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
                    lampHighlight = _e1394;
                    let _e1395 = toward;
                    let _e1396 = n_21;
                    let _e1397 = areaUpright;
                    areaLeaning = (_e1395 - (_e1396 * _e1397));
                    let _e1400 = areaLeaning;
                    areaTilt = length(_e1400);
                    let _e1402 = areaTilt;
                    if (_e1402 > 0.00001f) {
                        let _e1404 = n_21;
                        let _e1405 = areaRisen;
                        let _e1407 = areaLeaning;
                        let _e1408 = areaRisen;
                        let _e1409 = areaRisen;
                        let _e1414 = areaTilt;
                        toward = ((_e1404 * _e1405) + (_e1407 * (sqrt(max(0f, (1f - (_e1408 * _e1409)))) / _e1414)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1419 = isStrand;
            if _e1419 {
                let _e1420 = shadedBase;
                param_366 = _e1420;
                let _e1421 = roughness_10;
                param_367 = _e1421;
                let _e1423 = settings_1[3u];
                param_368 = _e1423;
                let _e1424 = strand;
                param_369 = _e1424;
                let _e1425 = v_12;
                param_370 = _e1425;
                let _e1426 = toward;
                param_371 = _e1426;
                let _e1427 = seen_1;
                param_372 = _e1427;
                let _e1428 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372));
                reflected = _e1428;
            } else {
                let _e1429 = isSoft;
                if _e1429 {
                    let _e1430 = shadedBase;
                    param_373 = _e1430;
                    let _e1431 = roughness_10;
                    param_374 = _e1431;
                    let _e1433 = settings_1[3u];
                    param_375 = _e1433;
                    let _e1434 = scatter_2;
                    param_376 = _e1434;
                    let _e1435 = n_21;
                    param_377 = _e1435;
                    let _e1436 = smoothNormal_1;
                    param_378 = _e1436;
                    let _e1437 = v_12;
                    param_379 = _e1437;
                    let _e1438 = toward;
                    param_380 = _e1438;
                    let _e1439 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_373), (&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380));
                    let _e1440 = seen_1;
                    param_381 = _e1440;
                    let _e1441 = scatter_2;
                    param_382 = _e1441;
                    let _e1442 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_381), (&param_382));
                    let _e1443 = seen_1;
                    reflected = (_e1439 * (_e1442 / vec3(max(_e1443, 0.00001f))));
                } else {
                    let _e1448 = shadedBase;
                    param_383 = _e1448;
                    let _e1449 = metallic_5;
                    param_384 = _e1449;
                    let _e1450 = roughness_10;
                    param_385 = _e1450;
                    let _e1452 = settings_1[3u];
                    param_386 = _e1452;
                    let _e1453 = n_21;
                    param_387 = _e1453;
                    let _e1454 = v_12;
                    param_388 = _e1454;
                    let _e1455 = toward;
                    param_389 = _e1455;
                    let _e1456 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389));
                    reflected = _e1456;
                }
            }
            let _e1457 = lampHighlight;
            let _e1458 = reflected;
            reflected = (_e1458 + _e1457);
            let _e1460 = translucent;
            if _e1460 {
                let _e1461 = farBase;
                let _e1462 = n_21;
                let _e1463 = toward;
                let _e1469 = reflected;
                reflected = (_e1469 + (_e1461 * (0.96f * max(-(dot(_e1462, _e1463)), 0f))));
            }
            let _e1471 = reflected;
            let _e1472 = intensity_1;
            let _e1475 = attenuation;
            let _e1478 = direct_1;
            direct_1 = (_e1478 + ((_e1471 * _e1472.xyz) * (_e1475 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1480 = k_5;
            k_5 = (_e1480 + 1i);
        }
    }
    let _e1482 = isStrand;
    if _e1482 {
        let _e1483 = roughness_10;
        local_58 = max(_e1483, 0.8f);
    } else {
        let _e1485 = roughness_10;
        local_58 = _e1485;
    }
    let _e1486 = shadedBase;
    param_390 = _e1486;
    let _e1487 = metallic_5;
    param_391 = _e1487;
    let _e1488 = local_58;
    param_392 = _e1488;
    let _e1489 = ao_3;
    param_393 = _e1489;
    let _e1490 = n_21;
    param_394 = _e1490;
    let _e1491 = v_12;
    param_395 = _e1491;
    let _e1492 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396));
    let _e1493 = param_396;
    reflection_2 = _e1493;
    ambient_1 = _e1492;
    let _e1494 = translucent;
    if _e1494 {
        let _e1495 = n_21;
        let _e1497 = farBase;
        param_397 = _e1497;
        param_398 = 0f;
        param_399 = 1f;
        let _e1498 = ao_3;
        param_400 = _e1498;
        param_401 = -(_e1495);
        let _e1499 = v_12;
        param_402 = _e1499;
        let _e1500 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_397), (&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403));
        let _e1501 = param_403;
        mirrored = _e1501;
        behind_1 = _e1500;
        let _e1502 = behind_1;
        let _e1503 = mirrored;
        let _e1505 = ambient_1;
        ambient_1 = (_e1505 + (_e1502 - _e1503));
    }
    let _e1507 = shadedBase;
    param_404 = _e1507;
    let _e1508 = metallic_5;
    param_405 = _e1508;
    let _e1509 = ao_3;
    param_406 = _e1509;
    let _e1510 = n_21;
    param_407 = _e1510;
    let _e1511 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_404), (&param_405), (&param_406), (&param_407));
    flash_1 = _e1511;
    let _e1512 = debugView_u0028_();
    view_1 = _e1512;
    let _e1513 = view_1;
    if (_e1513 != 0i) {
        let _e1515 = direct_1;
        let _e1516 = flash_1;
        let _e1520 = unnamed.sun[3u];
        let _e1522 = ambient_1;
        let _e1523 = reflection_2;
        let _e1527 = unnamed.sun[3u];
        let _e1529 = reflection_2;
        let _e1532 = unnamed.sun[3u];
        let _e1534 = view_1;
        param_408 = _e1534;
        let _e1535 = base_8;
        param_409 = _e1535.xyz;
        let _e1537 = n_21;
        param_410 = _e1537;
        let _e1538 = roughness_10;
        param_411 = _e1538;
        param_412 = ((_e1515 + _e1516) * _e1520);
        param_413 = ((_e1522 - _e1523) * _e1527);
        param_414 = (_e1529 * _e1532);
        let _e1539 = shadow_3;
        param_415 = _e1539;
        let _e1540 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_408), (&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415));
        return _e1540;
    }
    let _e1541 = flash_1;
    let _e1542 = ambient_1;
    ambient_1 = (_e1542 + _e1541);
    let _e1544 = direct_1;
    let _e1545 = ambient_1;
    let _e1547 = emission;
    param_416 = ((_e1544 + _e1545) + _e1547);
    let _e1549 = applyHaze_u0028_vf3_u003b((&param_416));
    let _e1552 = unnamed.sun[3u];
    radiance = (_e1549 * _e1552);
    let _e1555 = surfaceMode[1u];
    if (_e1555 > 0.5f) {
        let _e1557 = radiance;
        let _e1560 = clamp(_e1557, vec3(0f), vec3(65504f));
        let _e1562 = base_8[3u];
        return vec4<f32>(_e1560.x, _e1560.y, _e1560.z, _e1562);
    }
    let _e1567 = radiance;
    param_417 = _e1567;
    let _e1568 = linearToSrgb_u0028_vf3_u003b((&param_417));
    let _e1570 = base_8[3u];
    return vec4<f32>(_e1568.x, _e1568.y, _e1568.z, _e1570);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_10: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_59: vec4<f32>;
    var param_418: vec3<f32>;
    var param_419: f32;
    var param_420: vec3<f32>;
    var param_421: vec2<f32>;
    var local_60: vec4<f32>;
    var param_422: i32;
    var param_423: vec3<f32>;
    var param_424: vec3<f32>;
    var param_425: f32;
    var param_426: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var param_429: f32;
    var base_9: vec4<f32>;
    var n_22: vec3<f32>;
    var h_8: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_430: vec3<f32>;
    var param_431: vec3<f32>;
    var param_432: vec3<f32>;
    var param_433: vec2<f32>;
    var param_434: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: vec3<f32>;
    var param_437: vec3<f32>;
    var param_438: i32;
    var param_439: vec3<f32>;
    var param_440: vec3<f32>;
    var param_441: f32;
    var param_442: vec3<f32>;
    var param_443: vec3<f32>;
    var param_444: vec3<f32>;
    var param_445: f32;
    var time_1: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_446: vec2<f32>;
    var mottling: f32;
    var param_447: vec2<f32>;
    var local_61: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_448: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_5: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_449: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_450: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_451: f32;
    var param_452: f32;
    var param_453: vec3<f32>;
    var param_454: vec2<f32>;
    var phi_9769_: bool;
    var phi_10166_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e499 = gl_FragCoord_1;
    let _e502 = unnamed.pixelToNdc;
    let _e506 = unnamed.pixelToNdc;
    let _e508 = ((_e499.xy * _e502.xy) + _e506.zw);
    let _e511 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e508.x, _e508.y, 1f, _e511);
    let _e516 = unnamed.drawMaterial;
    surfaceMode = _e516;
    let _e518 = unnamed.drawFactors;
    metalRoughOcclusion = _e518;
    let _e520 = unnamed.drawRegion;
    mapRegion = _e520;
    let _e522 = surfaceMode[0u];
    kind = _e522;
    let _e523 = kind;
    if (_e523 == 8f) {
        let _e525 = physicalColor_u0028_();
        pixel = _e525;
        let _e526 = debugView_u0028_();
        if (_e526 == 0i) {
            let _e528 = softEdge_u0028_();
            let _e530 = pixel[3u];
            pixel[3u] = (_e530 * _e528);
        }
        return;
    }
    let _e533 = world_1;
    let _e535 = unnamed.camera;
    path_1 = (_e533 - _e535.xyz);
    let _e538 = path_1;
    dist_1 = max(0.001f, length(_e538));
    let _e541 = path_1;
    let _e542 = dist_1;
    ray_2 = (_e541 / vec3(_e542));
    let _e545 = ray_2;
    let _e547 = unnamed.sun;
    light_10 = max(0f, dot(_e545, _e547.xyz));
    let _e551 = screenPosition;
    let _e554 = screenPosition[2u];
    ndc_8 = (_e551.xy / vec2(_e554));
    let _e557 = debugView_u0028_();
    view_2 = _e557;
    let _e558 = kind;
    if (_e558 == 7f) {
        let _e560 = view_2;
        if (_e560 == 0i) {
            let _e562 = ray_2;
            param_418 = _e562;
            let _e563 = light_10;
            param_419 = _e563;
            let _e564 = sky_u0028_vf3_u003b_f1_u003b((&param_418), (&param_419));
            param_420 = _e564;
            let _e565 = ndc_8;
            param_421 = _e565;
            let _e566 = grade_u0028_vf3_u003b_vf2_u003b((&param_420), (&param_421));
            local_59 = vec4<f32>(_e566.x, _e566.y, _e566.z, 1f);
        } else {
            let _e571 = view_2;
            let _e572 = (_e571 == 5i);
            phi_9769_ = _e572;
            if !(_e572) {
                let _e574 = view_2;
                let _e576 = view_2;
                phi_9769_ = ((_e574 > 9i) && (_e576 != 12i));
            }
            let _e580 = phi_9769_;
            if _e580 {
                let _e581 = view_2;
                param_422 = _e581;
                param_423 = vec3<f32>(0f, 0f, 0f);
                param_424 = vec3<f32>(0f, 0f, 0f);
                param_425 = 1f;
                param_426 = vec3<f32>(0f, 0f, 0f);
                param_427 = vec3<f32>(0f, 0f, 0f);
                param_428 = vec3<f32>(0f, 0f, 0f);
                param_429 = 1f;
                let _e582 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_422), (&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428), (&param_429));
                local_60 = _e582;
            } else {
                local_60 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e583 = local_60;
            local_59 = _e583;
        }
        let _e584 = local_59;
        pixel = _e584;
        return;
    }
    let _e585 = albedo_1;
    let _e586 = coord_1;
    let _e587 = textureSample(atlasTexture, atlasSampler, _e586);
    base_9 = (_e585 * _e587);
    let _e589 = surfaceNormal_1;
    n_22 = normalize(_e589);
    let _e592 = unnamed.sun;
    let _e594 = ray_2;
    h_8 = normalize((_e592.xyz - _e594));
    let _e597 = base_9;
    rgb = _e597.xyz;
    let _e599 = world_1;
    let _e600 = dpdx(_e599);
    let _e601 = world_1;
    let _e602 = dpdy(_e601);
    let _e604 = gl_FragCoord_1[2u];
    let _e605 = dpdx(_e604);
    let _e607 = gl_FragCoord_1[2u];
    let _e608 = dpdy(_e607);
    let _e610 = n_22;
    param_430 = _e610;
    param_431 = _e600;
    param_432 = _e602;
    param_433 = vec2<f32>(_e605, _e608);
    param_434 = 0f;
    let _e611 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_430), (&param_431), (&param_432), (&param_433), (&param_434));
    shadow_4 = _e611;
    let _e612 = n_22;
    let _e614 = unnamed.sun;
    daylight = max(0f, dot(_e612, _e614.xyz));
    let _e618 = view_2;
    if (_e618 != 0i) {
        let _e621 = n_22[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e621))));
        let _e626 = rgb;
        param_435 = _e626;
        let _e627 = srgbToLinear_u0028_vf3_u003b((&param_435));
        let _e628 = rgb;
        let _e630 = daylight;
        let _e632 = shadow_4;
        param_436 = clamp((((_e628 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e630) * _e632), vec3(0f), vec3(1f));
        let _e637 = srgbToLinear_u0028_vf3_u003b((&param_436));
        let _e638 = rgb;
        let _e639 = skyTerm;
        param_437 = clamp((_e638 * _e639), vec3(0f), vec3(1f));
        let _e644 = srgbToLinear_u0028_vf3_u003b((&param_437));
        let _e645 = view_2;
        param_438 = _e645;
        param_439 = _e627;
        let _e646 = n_22;
        param_440 = _e646;
        param_441 = 1f;
        param_442 = _e637;
        param_443 = _e644;
        param_444 = vec3<f32>(0f, 0f, 0f);
        let _e647 = shadow_4;
        param_445 = _e647;
        let _e648 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_438), (&param_439), (&param_440), (&param_441), (&param_442), (&param_443), (&param_444), (&param_445));
        pixel = _e648;
        return;
    }
    let _e651 = unnamed.camera[3u];
    time_1 = _e651;
    let _e652 = world_1;
    let _e655 = world_1[1u];
    plane_13 = (_e652.xz + (vec2<f32>(0.371f, 1.033f) * _e655));
    let _e658 = plane_13;
    param_446 = floor((_e658 * 24f));
    let _e661 = hash21_u0028_vf2_u003b((&param_446));
    detail = (_e661 - 0.5f);
    let _e663 = plane_13;
    param_447 = (_e663 * 2.4f);
    let _e665 = noise2_u0028_vf2_u003b((&param_447));
    mottling = (_e665 - 0.5f);
    let _e667 = detail;
    let _e670 = mottling;
    local_61 = ((1f + (0.094f * _e667)) + (0.115f * _e670));
    let _e673 = world_1;
    let _e675 = unnamed.drawFlash;
    flashDist = length((_e673 - _e675.xyz));
    let _e681 = unnamed.drawFlash[3u];
    let _e682 = flashDist;
    let _e683 = flashDist;
    heat = (_e681 / (1f + ((_e682 * _e683) * 0.11f)));
    let _e688 = kind;
    if (_e688 == 2f) {
        let _e690 = world_1;
        p_15 = _e690.xz;
        let _e692 = p_15;
        let _e694 = time_1;
        let _e696 = time_1;
        param_448 = ((_e692 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e694 * 0.55f), (_e696 * 0.87f)));
        let _e700 = noise2_u0028_vf2_u003b((&param_448));
        wave_1 = _e700;
        let _e702 = p_15[1u];
        let _e705 = p_15[0u];
        let _e708 = time_1;
        swell = sin((((_e702 * 5f) + (_e705 * 2.1f)) + (_e708 * 2.4f)));
        let _e712 = swell;
        let _e714 = wave_1;
        let _e718 = wave_1;
        let _e721 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e712) + (0.14f * (_e714 - 0.5f))), 1f, ((0.21f * (_e718 - 0.5f)) + (0.038f * _e721))));
        let _e726 = ray_2;
        let _e727 = wn;
        r_5 = reflect(_e726, _e727);
        let _e729 = wn;
        let _e730 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e729, -(_e730)), 0f, 1f)), 3f)));
        let _e738 = r_5;
        let _e740 = unnamed.sun;
        glint = pow(max(dot(_e738, _e740.xyz), 0f), 138f);
        let _e745 = rgb;
        let _e746 = wave_1;
        let _e751 = unnamed.fog;
        let _e754 = r_5[1u];
        let _e759 = fresnel_1;
        c_11 = mix((_e745 * (0.63f + (_e746 * 0.17f))), mix(_e751.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e754 * 1.9f), 0f, 1f))), vec3(_e759));
        let _e762 = c_11;
        let _e763 = shadow_4;
        let _e767 = glint;
        let _e769 = light_10;
        let _e774 = shadow_4;
        c_11 = ((_e762 * (0.55f + (0.45f * _e763))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e767 * 2.1f) + (0.22f * pow(_e769, 9f)))) * _e774));
    } else {
        let _e777 = kind;
        if (_e777 == 3f) {
            let _e779 = rgb;
            c_11 = ((_e779 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e782 = kind;
            if (_e782 == 5f) {
                let _e784 = rgb;
                let _e785 = shadow_4;
                let _e789 = heat;
                c_11 = ((_e784 * (0.76f + (0.24f * _e785))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e789) * 0.93f));
            } else {
                let _e793 = kind;
                if (_e793 == 6f) {
                    let _e795 = plane_13;
                    param_449 = (_e795 * vec2<f32>(3f, 29f));
                    let _e797 = noise2_u0028_vf2_u003b((&param_449));
                    let _e800 = local_61;
                    local_61 = (_e800 + (0.13f * (_e797 - 0.5f)));
                }
                let _e803 = n_22[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e803))));
                let _e809 = world_1[1u];
                let _e813 = ambient_2;
                ambient_2 = (_e813 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e809))));
                let _e815 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e815);
                let _e817 = kind;
                if (_e817 == 1f) {
                    let _e819 = light_10;
                    let _e822 = direct_2;
                    direct_2 = (_e822 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e819, 3.5f)));
                    let _e824 = ambient_2;
                    ambient_2 = (_e824 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e826 = ray_2;
                let _e828 = n_22;
                let _e832 = dist_1;
                let _e836 = ambient_2;
                ambient_2 = (_e836 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e826), _e828), 0f)) * (1f - smoothstep(1f, 8f, _e832))));
                let _e838 = rgb;
                let _e839 = ambient_2;
                let _e840 = shadow_4;
                let _e841 = direct_2;
                let _e845 = local_61;
                c_11 = ((_e838 * (_e839 + (_e841 * _e840))) * _e845);
                let _e847 = kind;
                let _e848 = (_e847 == 4f);
                phi_10166_ = _e848;
                if _e848 {
                    let _e850 = n_22[1u];
                    phi_10166_ = (_e850 > 0.8f);
                }
                let _e853 = phi_10166_;
                if _e853 {
                    let _e854 = world_1;
                    param_450 = (_e854.xz * 0.54f);
                    let _e857 = noise2_u0028_vf2_u003b((&param_450));
                    let _e858 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e857 + (_e858 * 0.16f)));
                    let _e862 = n_22;
                    let _e863 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e862, _e863)))), 3f);
                    let _e869 = wet_1;
                    let _e872 = c_11;
                    c_11 = (_e872 * (1f - (0.23f * _e869)));
                    let _e874 = wet_1;
                    let _e876 = sheen;
                    let _e878 = detail;
                    let _e882 = c_11;
                    c_11 = (_e882 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e874) * _e876) * (0.75f + (_e878 * 0.32f))));
                    let _e884 = shadow_4;
                    let _e886 = n_22;
                    let _e887 = h_8;
                    let _e889 = mottling;
                    let _e895 = wet_1;
                    let _e899 = c_11;
                    c_11 = (_e899 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e884) * pow(max((dot(_e886, _e887) + (0.022f * _e889)), 0f), 74f)) * (0.1f + (0.64f * _e895))));
                }
                let _e901 = heat;
                let _e902 = rgb;
                let _e906 = c_11;
                c_11 = (_e906 + (((_e902 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e901) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e908 = shadow_4;
                let _e910 = ray_2;
                let _e911 = n_22;
                let _e918 = light_10;
                let _e920 = c_11;
                c_11 = (_e920 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e908) * pow(max((1f - abs(dot(_e910, _e911))), 0f), 3f)) * _e918));
            }
        }
    }
    let _e924 = unnamed.fog[3u];
    let _e926 = dist_1;
    let _e931 = world_1[1u];
    air_1 = (1f - exp(((-(_e924) * max(0f, (_e926 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e931 * 0.05f)), 0f, 1f))))));
    let _e940 = light_10;
    param_451 = _e940;
    let _e941 = hazeColor_u0028_f1_u003b((&param_451));
    airColor_1 = _e941;
    let _e942 = c_11;
    let _e943 = airColor_1;
    let _e944 = air_1;
    c_11 = mix(_e942, _e943, vec3(_e944));
    let _e947 = light_10;
    param_452 = _e947;
    let _e948 = hazeGlow_u0028_f1_u003b((&param_452));
    let _e949 = air_1;
    let _e952 = c_11;
    c_11 = (_e952 + (_e948 * (_e949 + 0.055f)));
    let _e954 = c_11;
    param_453 = _e954;
    let _e955 = ndc_8;
    param_454 = _e955;
    let _e956 = grade_u0028_vf3_u003b_vf2_u003b((&param_453), (&param_454));
    let _e958 = base_9[3u];
    let _e959 = softEdge_u0028_();
    pixel = vec4<f32>(_e956.x, _e956.y, _e956.z, (_e958 * _e959));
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
