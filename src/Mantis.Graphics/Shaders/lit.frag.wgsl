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
    let _e414 = unnamed_1.hazeColors[1i];
    let _e416 = (*light);
    let _e419 = (*light);
    return (_e414.xyz * ((0.42f * pow(_e416, 38f)) + (0.29f * pow(_e419, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e415 = unnamed.sun;
    let _e418 = unnamed.sun;
    if (dot(_e415.xyz, _e418.xyz) > 0.00000000000000000001f) {
        let _e422 = (*light_1);
        local = (0.74f * (1f - pow(_e422, 4f)));
    } else {
        local = 0f;
    }
    let _e426 = local;
    away = _e426;
    let _e428 = unnamed.fog;
    let _e432 = unnamed_1.hazeColors[0i];
    let _e434 = away;
    return mix(_e428.xyz, _e432.xyz, vec3(_e434));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e413 = (*p);
    a = fract((_e413.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e417 = a;
    let _e418 = a;
    let _e423 = a;
    a = (_e423 + vec3(dot(_e417, (_e418.yzx + vec3(33.33f)))));
    let _e427 = a[0u];
    let _e429 = a[1u];
    let _e432 = a[2u];
    return fract(((_e427 + _e429) * _e432));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e418 = (*p_1);
    q = floor(_e418);
    let _e420 = (*p_1);
    f = fract(_e420);
    let _e422 = f;
    let _e423 = f;
    let _e425 = f;
    f = ((_e422 * _e423) * (vec2(3f) - (_e425 * 2f)));
    let _e430 = q;
    param = _e430;
    let _e431 = hash21_u0028_vf2_u003b((&param));
    let _e432 = q;
    param_1 = (_e432 + vec2<f32>(1f, 0f));
    let _e434 = hash21_u0028_vf2_u003b((&param_1));
    let _e436 = f[0u];
    let _e438 = q;
    param_2 = (_e438 + vec2<f32>(0f, 1f));
    let _e440 = hash21_u0028_vf2_u003b((&param_2));
    let _e441 = q;
    param_3 = (_e441 + vec2<f32>(1f, 1f));
    let _e443 = hash21_u0028_vf2_u003b((&param_3));
    let _e445 = f[0u];
    let _e448 = f[1u];
    return mix(mix(_e431, _e434, _e436), mix(_e440, _e443, _e445), _e448);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e412 = (*c);
    let _e418 = (*c);
    let _e421 = (*c);
    return select(pow(((_e412 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e418 / vec3(12.92f)), (_e421 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1688_: bool;
    var phi_1734_: bool;
    var phi_1866_: bool;
    var phi_1873_: bool;

    let _e444 = unnamed_1.cascadeSettings[2u];
    reach = _e444;
    let _e445 = reach;
    let _e447 = (NO_CONTACT_SHADOWS || (_e445 <= 0f));
    phi_1688_ = _e447;
    if !(_e447) {
        let _e449 = (*n);
        let _e450 = (*l);
        phi_1688_ = (dot(_e449, _e450) <= 0f);
    }
    let _e454 = phi_1688_;
    if _e454 {
        return 1f;
    }
    let _e455 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e455));
    let _e459 = unnamed_1.cameraViewProjection;
    let _e460 = (*p_2);
    origin = (_e459 * vec4<f32>(_e460.x, _e460.y, _e460.z, 1f));
    let _e467 = unnamed_1.cameraViewProjection;
    let _e468 = (*l);
    let _e469 = reach;
    let _e470 = (_e468 * _e469);
    delta = (_e467 * vec4<f32>(_e470.x, _e470.y, _e470.z, 0f));
    let _e476 = origin;
    let _e477 = delta;
    end = (_e476 + _e477);
    let _e480 = origin[3u];
    let _e481 = (_e480 <= 0f);
    phi_1734_ = _e481;
    if !(_e481) {
        let _e484 = end[3u];
        phi_1734_ = (_e484 <= 0f);
    }
    let _e487 = phi_1734_;
    if _e487 {
        return 1f;
    }
    let _e488 = origin;
    let _e491 = origin[3u];
    screen = (_e488.xy / vec2(_e491));
    let _e494 = end;
    let _e497 = end[3u];
    let _e500 = screen;
    let _e502 = size;
    pixels = length((((_e494.xy / vec2(_e497)) - _e500) * (_e502 * 0.5f)));
    let _e506 = pixels;
    if (_e506 <= 1f) {
        return 1f;
    }
    let _e508 = pixels;
    weight = smoothstep(1f, 4f, _e508);
    let _e510 = (*dpdx_);
    let _e511 = (*dpdy_);
    plane = cross(_e510, _e511);
    let _e513 = plane;
    let _e514 = plane;
    area = dot(_e513, _e514);
    let _e516 = area;
    if (_e516 > 0.00000000000000000001f) {
        let _e518 = plane;
        let _e519 = area;
        local_1 = (_e518 * inverseSqrt(_e519));
    } else {
        let _e522 = (*n);
        local_1 = _e522;
    }
    let _e523 = local_1;
    plane = _e523;
    let _e524 = plane;
    let _e525 = (*l);
    if (dot(_e524, _e525) < 0f) {
        let _e528 = plane;
        plane = -(_e528);
    }
    let _e530 = reach;
    let _e532 = (*dpdx_);
    let _e534 = (*dpdy_);
    clearance = max((0.01f * _e530), (0.1f * min(length(_e532), length(_e534))));
    let _e539 = origin;
    let _e541 = unnamed_1.cameraViewProjection;
    let _e542 = plane;
    let _e543 = reach;
    let _e545 = (_e542 * (0.02f * _e543));
    start = (_e539 + (_e541 * vec4<f32>(_e545.x, _e545.y, _e545.z, 0f)));
    k = 1i;
    loop {
        let _e552 = k;
        if (_e552 <= 8i) {
            let _e554 = k;
            t = (f32(_e554) / 8f);
            let _e557 = start;
            let _e558 = delta;
            let _e559 = t;
            clip = (_e557 + (_e558 * _e559));
            let _e563 = clip[3u];
            if (_e563 <= 0f) {
                break;
            }
            let _e565 = clip;
            let _e568 = clip[3u];
            ndc = (_e565.xyz / vec3(_e568));
            let _e571 = ndc;
            let _e575 = any((abs(_e571.xy) > vec2<f32>(1f, 1f)));
            phi_1866_ = _e575;
            if !(_e575) {
                let _e578 = ndc[2u];
                phi_1866_ = (_e578 < 0f);
            }
            let _e581 = phi_1866_;
            phi_1873_ = _e581;
            if !(_e581) {
                let _e584 = ndc[2u];
                phi_1873_ = (_e584 > 1f);
            }
            let _e587 = phi_1873_;
            if _e587 {
                break;
            }
            let _e588 = ndc;
            let _e593 = size;
            let _e595 = size;
            let _e602 = size;
            uv = ((floor(clamp((((_e588.xy * 0.5f) + vec2(0.5f)) * _e593), vec2<f32>(0f, 0f), (_e595 - vec2(1f)))) + vec2(0.5f)) / _e602);
            let _e604 = uv;
            center = ((_e604 * 2f) - vec2(1f));
            let _e609 = uv[1u];
            uv[1u] = (1f - _e609);
            let _e612 = uv;
            let _e613 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e612, 0f);
            d = _e613.x;
            let _e615 = d;
            let _e617 = ndc[2u];
            if (_e615 >= _e617) {
                continue;
            }
            let _e619 = uv;
            let _e620 = size;
            let _e622 = gl_FragCoord_1;
            offset = ((_e619 * _e620) - _e622.xy);
            let _e626 = gl_FragCoord_1[2u];
            let _e627 = (*depthSlope);
            let _e628 = offset;
            expected = (_e626 + dot(_e627, _e628));
            let _e631 = d;
            let _e632 = expected;
            let _e636 = offset[0u];
            let _e640 = offset[1u];
            if (abs((_e631 - _e632)) <= (0.0000004f * ((1f + abs(_e636)) + abs(_e640)))) {
                continue;
            }
            let _e646 = unnamed_1.cameraInverse;
            let _e647 = center;
            let _e648 = d;
            hit = (_e646 * vec4<f32>(_e647.x, _e647.y, _e648, 1f));
            let _e654 = hit[3u];
            let _e655 = hit;
            let _e658 = (_e655.xyz / vec3(_e654));
            hit[0u] = _e658.x;
            hit[1u] = _e658.y;
            hit[2u] = _e658.z;
            let _e665 = hit;
            let _e667 = (*p_2);
            let _e669 = plane;
            let _e671 = clearance;
            if (dot((_e665.xyz - _e667), _e669) <= _e671) {
                continue;
            }
            let _e673 = (*p_2);
            let _e674 = plane;
            let _e676 = (*l);
            let _e677 = t;
            let _e680 = reach;
            q_1 = (_e673 + (((_e674 * 0.02f) + (_e676 * _e677)) * _e680));
            let _e684 = unnamed.camera;
            let _e686 = q_1;
            let _e689 = unnamed.camera;
            let _e691 = hit;
            gap = (distance(_e684.xyz, _e686) - distance(_e689.xyz, _e691.xyz));
            let _e695 = gap;
            let _e696 = reach;
            let _e699 = gap;
            let _e700 = reach;
            if ((_e695 > (0.01f * _e696)) && (_e699 < _e700)) {
                let _e703 = k;
                let _e707 = weight;
                return mix(1f, (f32((_e703 - 1i)) / 8f), _e707);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e709 = k;
            k = (_e709 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e413 = (*gap_1);
    if (_e413 <= 0f) {
        local_2 = 1f;
    } else {
        let _e415 = (*gap_1);
        let _e417 = lightDepth;
        local_2 = exp((-(_e415) / max(_e417, 0.000001f)));
    }
    let _e421 = local_2;
    return _e421;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e411 = lightDepth;
    return (_e411 > 0f);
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

    let _e508 = (*i);
    let _e511 = unnamed_1.cascadeTexels[_e508];
    texel = _e511;
    let _e514 = unnamed_1.cascadeView[3u];
    count = _e514;
    let _e515 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e515).y);
    let _e521 = unnamed_1.cascadeSettings[1u];
    let _e522 = texel;
    let _e523 = size_1;
    let _e526 = size_1;
    radius = max((_e521 / (_e522 * _e523)), (1.5f / _e526));
    let _e529 = (*i);
    let _e532 = unnamed_1.cascadeMatrices[_e529];
    m = _e532;
    let _e533 = m;
    let _e534 = (*p_3);
    let _e535 = (*n_1);
    let _e536 = texel;
    let _e539 = (_e534 + (_e535 * (1.4f * _e536)));
    c_1 = (_e533 * vec4<f32>(_e539.x, _e539.y, _e539.z, 1f));
    let _e545 = m;
    let _e546 = (*dpdx_1);
    ex = (_e545 * vec4<f32>(_e546.x, _e546.y, _e546.z, 0f)).xyz;
    let _e553 = m;
    let _e554 = (*dpdy_1);
    ey = (_e553 * vec4<f32>(_e554.x, _e554.y, _e554.z, 0f)).xyz;
    let _e561 = ex;
    ux = (_e561.xy * 0.5f);
    let _e564 = ey;
    uy = (_e564.xy * 0.5f);
    let _e567 = c_1;
    uv_1 = ((_e567.xy * 0.5f) + vec2(0.5f));
    let _e573 = uv_1[1u];
    uv_1[1u] = (1f - _e573);
    let _e577 = ux[1u];
    ux[1u] = -(_e577);
    let _e581 = uy[1u];
    uy[1u] = -(_e581);
    let _e585 = ux[0u];
    let _e587 = uy[1u];
    let _e590 = ux[1u];
    let _e592 = uy[0u];
    det = ((_e585 * _e587) - (_e590 * _e592));
    let _e595 = det;
    if (abs(_e595) > 0.00000000000001f) {
        let _e599 = ex[2u];
        let _e601 = uy[1u];
        let _e604 = ey[2u];
        let _e606 = ux[1u];
        let _e610 = ey[2u];
        let _e612 = ux[0u];
        let _e615 = ex[2u];
        let _e617 = uy[0u];
        let _e621 = det;
        local_3 = (vec2<f32>(((_e599 * _e601) - (_e604 * _e606)), ((_e610 * _e612) - (_e615 * _e617))) / vec2(_e621));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e624 = local_3;
    slope = _e624;
    let _e625 = radius;
    let _e627 = texel;
    let _e629 = size_1;
    let _e631 = (*i);
    let _e634 = unnamed_1.cascadeDepths[_e631];
    limit = ((((4f * _e625) * _e627) * _e629) / _e634);
    let _e637 = c_1[2u];
    let _e638 = texel;
    let _e640 = (*i);
    let _e643 = unnamed_1.cascadeDepths[_e640];
    let _e646 = slope;
    let _e648 = size_1;
    let _e650 = limit;
    z = ((_e637 - ((0.6f * _e638) / _e643)) - min((length(_e646) / _e648), _e650));
    let _e653 = size_1;
    lo = vec2((0.5f / _e653));
    let _e656 = lo;
    hi = (vec2<f32>(1f, 1f) - _e656);
    v = 0f;
    let _e658 = entersSurface_u0028_();
    lightEnters = _e658;
    let _e659 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e659);
    let _e661 = uv_1;
    let _e662 = offset_1;
    let _e664 = lo;
    let _e665 = hi;
    q_2 = clamp((_e661 + _e662), _e664, _e665);
    let _e667 = z;
    let _e668 = slope;
    let _e669 = offset_1;
    let _e671 = limit;
    let _e673 = limit;
    plane_1 = (_e667 + clamp(dot(_e668, _e669), -(_e671), _e673));
    let _e676 = (*i);
    let _e679 = q_2[0u];
    let _e681 = count;
    let _e684 = q_2[1u];
    let _e686 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e676) + _e679) / _e681), _e684), 0f);
    d_1 = _e686.x;
    let _e688 = lightEnters;
    if _e688 {
        let _e689 = plane_1;
        let _e690 = d_1;
        let _e692 = (*i);
        let _e695 = unnamed_1.cascadeDepths[_e692];
        param_4 = ((_e689 - _e690) * _e695);
        let _e697 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e697;
    } else {
        let _e698 = plane_1;
        let _e699 = d_1;
        local_4 = step(_e698, _e699);
    }
    let _e701 = local_4;
    let _e702 = v;
    v = (_e702 + _e701);
    let _e704 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e704);
    let _e706 = uv_1;
    let _e707 = offset_2;
    let _e709 = lo;
    let _e710 = hi;
    q_3 = clamp((_e706 + _e707), _e709, _e710);
    let _e712 = z;
    let _e713 = slope;
    let _e714 = offset_2;
    let _e716 = limit;
    let _e718 = limit;
    plane_2 = (_e712 + clamp(dot(_e713, _e714), -(_e716), _e718));
    let _e721 = (*i);
    let _e724 = q_3[0u];
    let _e726 = count;
    let _e729 = q_3[1u];
    let _e731 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e721) + _e724) / _e726), _e729), 0f);
    d_2 = _e731.x;
    let _e733 = lightEnters;
    if _e733 {
        let _e734 = plane_2;
        let _e735 = d_2;
        let _e737 = (*i);
        let _e740 = unnamed_1.cascadeDepths[_e737];
        param_5 = ((_e734 - _e735) * _e740);
        let _e742 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e742;
    } else {
        let _e743 = plane_2;
        let _e744 = d_2;
        local_5 = step(_e743, _e744);
    }
    let _e746 = local_5;
    let _e747 = v;
    v = (_e747 + _e746);
    let _e749 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e749);
    let _e751 = uv_1;
    let _e752 = offset_3;
    let _e754 = lo;
    let _e755 = hi;
    q_4 = clamp((_e751 + _e752), _e754, _e755);
    let _e757 = z;
    let _e758 = slope;
    let _e759 = offset_3;
    let _e761 = limit;
    let _e763 = limit;
    plane_3 = (_e757 + clamp(dot(_e758, _e759), -(_e761), _e763));
    let _e766 = (*i);
    let _e769 = q_4[0u];
    let _e771 = count;
    let _e774 = q_4[1u];
    let _e776 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e766) + _e769) / _e771), _e774), 0f);
    d_3 = _e776.x;
    let _e778 = lightEnters;
    if _e778 {
        let _e779 = plane_3;
        let _e780 = d_3;
        let _e782 = (*i);
        let _e785 = unnamed_1.cascadeDepths[_e782];
        param_6 = ((_e779 - _e780) * _e785);
        let _e787 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e787;
    } else {
        let _e788 = plane_3;
        let _e789 = d_3;
        local_6 = step(_e788, _e789);
    }
    let _e791 = local_6;
    let _e792 = v;
    v = (_e792 + _e791);
    let _e794 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e794);
    let _e796 = uv_1;
    let _e797 = offset_4;
    let _e799 = lo;
    let _e800 = hi;
    q_5 = clamp((_e796 + _e797), _e799, _e800);
    let _e802 = z;
    let _e803 = slope;
    let _e804 = offset_4;
    let _e806 = limit;
    let _e808 = limit;
    plane_4 = (_e802 + clamp(dot(_e803, _e804), -(_e806), _e808));
    let _e811 = (*i);
    let _e814 = q_5[0u];
    let _e816 = count;
    let _e819 = q_5[1u];
    let _e821 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e811) + _e814) / _e816), _e819), 0f);
    d_4 = _e821.x;
    let _e823 = lightEnters;
    if _e823 {
        let _e824 = plane_4;
        let _e825 = d_4;
        let _e827 = (*i);
        let _e830 = unnamed_1.cascadeDepths[_e827];
        param_7 = ((_e824 - _e825) * _e830);
        let _e832 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e832;
    } else {
        let _e833 = plane_4;
        let _e834 = d_4;
        local_7 = step(_e833, _e834);
    }
    let _e836 = local_7;
    let _e837 = v;
    v = (_e837 + _e836);
    let _e839 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e839);
    let _e841 = uv_1;
    let _e842 = offset_5;
    let _e844 = lo;
    let _e845 = hi;
    q_6 = clamp((_e841 + _e842), _e844, _e845);
    let _e847 = z;
    let _e848 = slope;
    let _e849 = offset_5;
    let _e851 = limit;
    let _e853 = limit;
    plane_5 = (_e847 + clamp(dot(_e848, _e849), -(_e851), _e853));
    let _e856 = (*i);
    let _e859 = q_6[0u];
    let _e861 = count;
    let _e864 = q_6[1u];
    let _e866 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e856) + _e859) / _e861), _e864), 0f);
    d_5 = _e866.x;
    let _e868 = lightEnters;
    if _e868 {
        let _e869 = plane_5;
        let _e870 = d_5;
        let _e872 = (*i);
        let _e875 = unnamed_1.cascadeDepths[_e872];
        param_8 = ((_e869 - _e870) * _e875);
        let _e877 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e877;
    } else {
        let _e878 = plane_5;
        let _e879 = d_5;
        local_8 = step(_e878, _e879);
    }
    let _e881 = local_8;
    let _e882 = v;
    v = (_e882 + _e881);
    let _e884 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e884);
    let _e886 = uv_1;
    let _e887 = offset_6;
    let _e889 = lo;
    let _e890 = hi;
    q_7 = clamp((_e886 + _e887), _e889, _e890);
    let _e892 = z;
    let _e893 = slope;
    let _e894 = offset_6;
    let _e896 = limit;
    let _e898 = limit;
    plane_6 = (_e892 + clamp(dot(_e893, _e894), -(_e896), _e898));
    let _e901 = (*i);
    let _e904 = q_7[0u];
    let _e906 = count;
    let _e909 = q_7[1u];
    let _e911 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e901) + _e904) / _e906), _e909), 0f);
    d_6 = _e911.x;
    let _e913 = lightEnters;
    if _e913 {
        let _e914 = plane_6;
        let _e915 = d_6;
        let _e917 = (*i);
        let _e920 = unnamed_1.cascadeDepths[_e917];
        param_9 = ((_e914 - _e915) * _e920);
        let _e922 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e922;
    } else {
        let _e923 = plane_6;
        let _e924 = d_6;
        local_9 = step(_e923, _e924);
    }
    let _e926 = local_9;
    let _e927 = v;
    v = (_e927 + _e926);
    let _e929 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e929);
    let _e931 = uv_1;
    let _e932 = offset_7;
    let _e934 = lo;
    let _e935 = hi;
    q_8 = clamp((_e931 + _e932), _e934, _e935);
    let _e937 = z;
    let _e938 = slope;
    let _e939 = offset_7;
    let _e941 = limit;
    let _e943 = limit;
    plane_7 = (_e937 + clamp(dot(_e938, _e939), -(_e941), _e943));
    let _e946 = (*i);
    let _e949 = q_8[0u];
    let _e951 = count;
    let _e954 = q_8[1u];
    let _e956 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e946) + _e949) / _e951), _e954), 0f);
    d_7 = _e956.x;
    let _e958 = lightEnters;
    if _e958 {
        let _e959 = plane_7;
        let _e960 = d_7;
        let _e962 = (*i);
        let _e965 = unnamed_1.cascadeDepths[_e962];
        param_10 = ((_e959 - _e960) * _e965);
        let _e967 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e967;
    } else {
        let _e968 = plane_7;
        let _e969 = d_7;
        local_10 = step(_e968, _e969);
    }
    let _e971 = local_10;
    let _e972 = v;
    v = (_e972 + _e971);
    let _e974 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e974);
    let _e976 = uv_1;
    let _e977 = offset_8;
    let _e979 = lo;
    let _e980 = hi;
    q_9 = clamp((_e976 + _e977), _e979, _e980);
    let _e982 = z;
    let _e983 = slope;
    let _e984 = offset_8;
    let _e986 = limit;
    let _e988 = limit;
    plane_8 = (_e982 + clamp(dot(_e983, _e984), -(_e986), _e988));
    let _e991 = (*i);
    let _e994 = q_9[0u];
    let _e996 = count;
    let _e999 = q_9[1u];
    let _e1001 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e991) + _e994) / _e996), _e999), 0f);
    d_8 = _e1001.x;
    let _e1003 = lightEnters;
    if _e1003 {
        let _e1004 = plane_8;
        let _e1005 = d_8;
        let _e1007 = (*i);
        let _e1010 = unnamed_1.cascadeDepths[_e1007];
        param_11 = ((_e1004 - _e1005) * _e1010);
        let _e1012 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1012;
    } else {
        let _e1013 = plane_8;
        let _e1014 = d_8;
        local_11 = step(_e1013, _e1014);
    }
    let _e1016 = local_11;
    let _e1017 = v;
    v = (_e1017 + _e1016);
    let _e1019 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1019);
    let _e1021 = uv_1;
    let _e1022 = offset_9;
    let _e1024 = lo;
    let _e1025 = hi;
    q_10 = clamp((_e1021 + _e1022), _e1024, _e1025);
    let _e1027 = z;
    let _e1028 = slope;
    let _e1029 = offset_9;
    let _e1031 = limit;
    let _e1033 = limit;
    plane_9 = (_e1027 + clamp(dot(_e1028, _e1029), -(_e1031), _e1033));
    let _e1036 = (*i);
    let _e1039 = q_10[0u];
    let _e1041 = count;
    let _e1044 = q_10[1u];
    let _e1046 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1036) + _e1039) / _e1041), _e1044), 0f);
    d_9 = _e1046.x;
    let _e1048 = lightEnters;
    if _e1048 {
        let _e1049 = plane_9;
        let _e1050 = d_9;
        let _e1052 = (*i);
        let _e1055 = unnamed_1.cascadeDepths[_e1052];
        param_12 = ((_e1049 - _e1050) * _e1055);
        let _e1057 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1057;
    } else {
        let _e1058 = plane_9;
        let _e1059 = d_9;
        local_12 = step(_e1058, _e1059);
    }
    let _e1061 = local_12;
    let _e1062 = v;
    v = (_e1062 + _e1061);
    let _e1064 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1064);
    let _e1066 = uv_1;
    let _e1067 = offset_10;
    let _e1069 = lo;
    let _e1070 = hi;
    q_11 = clamp((_e1066 + _e1067), _e1069, _e1070);
    let _e1072 = z;
    let _e1073 = slope;
    let _e1074 = offset_10;
    let _e1076 = limit;
    let _e1078 = limit;
    plane_10 = (_e1072 + clamp(dot(_e1073, _e1074), -(_e1076), _e1078));
    let _e1081 = (*i);
    let _e1084 = q_11[0u];
    let _e1086 = count;
    let _e1089 = q_11[1u];
    let _e1091 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1081) + _e1084) / _e1086), _e1089), 0f);
    d_10 = _e1091.x;
    let _e1093 = lightEnters;
    if _e1093 {
        let _e1094 = plane_10;
        let _e1095 = d_10;
        let _e1097 = (*i);
        let _e1100 = unnamed_1.cascadeDepths[_e1097];
        param_13 = ((_e1094 - _e1095) * _e1100);
        let _e1102 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1102;
    } else {
        let _e1103 = plane_10;
        let _e1104 = d_10;
        local_13 = step(_e1103, _e1104);
    }
    let _e1106 = local_13;
    let _e1107 = v;
    v = (_e1107 + _e1106);
    let _e1109 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1109);
    let _e1111 = uv_1;
    let _e1112 = offset_11;
    let _e1114 = lo;
    let _e1115 = hi;
    q_12 = clamp((_e1111 + _e1112), _e1114, _e1115);
    let _e1117 = z;
    let _e1118 = slope;
    let _e1119 = offset_11;
    let _e1121 = limit;
    let _e1123 = limit;
    plane_11 = (_e1117 + clamp(dot(_e1118, _e1119), -(_e1121), _e1123));
    let _e1126 = (*i);
    let _e1129 = q_12[0u];
    let _e1131 = count;
    let _e1134 = q_12[1u];
    let _e1136 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1126) + _e1129) / _e1131), _e1134), 0f);
    d_11 = _e1136.x;
    let _e1138 = lightEnters;
    if _e1138 {
        let _e1139 = plane_11;
        let _e1140 = d_11;
        let _e1142 = (*i);
        let _e1145 = unnamed_1.cascadeDepths[_e1142];
        param_14 = ((_e1139 - _e1140) * _e1145);
        let _e1147 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1147;
    } else {
        let _e1148 = plane_11;
        let _e1149 = d_11;
        local_14 = step(_e1148, _e1149);
    }
    let _e1151 = local_14;
    let _e1152 = v;
    v = (_e1152 + _e1151);
    let _e1154 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1154);
    let _e1156 = uv_1;
    let _e1157 = offset_12;
    let _e1159 = lo;
    let _e1160 = hi;
    q_13 = clamp((_e1156 + _e1157), _e1159, _e1160);
    let _e1162 = z;
    let _e1163 = slope;
    let _e1164 = offset_12;
    let _e1166 = limit;
    let _e1168 = limit;
    plane_12 = (_e1162 + clamp(dot(_e1163, _e1164), -(_e1166), _e1168));
    let _e1171 = (*i);
    let _e1174 = q_13[0u];
    let _e1176 = count;
    let _e1179 = q_13[1u];
    let _e1181 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1171) + _e1174) / _e1176), _e1179), 0f);
    d_12 = _e1181.x;
    let _e1183 = lightEnters;
    if _e1183 {
        let _e1184 = plane_12;
        let _e1185 = d_12;
        let _e1187 = (*i);
        let _e1190 = unnamed_1.cascadeDepths[_e1187];
        param_15 = ((_e1184 - _e1185) * _e1190);
        let _e1192 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1192;
    } else {
        let _e1193 = plane_12;
        let _e1194 = d_12;
        local_15 = step(_e1193, _e1194);
    }
    let _e1196 = local_15;
    let _e1197 = v;
    v = (_e1197 + _e1196);
    let _e1199 = v;
    return (_e1199 / 12f);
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

    let _e435 = (*p_4);
    let _e437 = unnamed.camera;
    let _e441 = unnamed_1.cascadeView;
    depth = dot((_e435 - _e437.xyz), _e441.xyz);
    let _e446 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e446);
    let _e450 = unnamed_1.cascadeSettings[3u];
    previous = _e450;
    i_1 = 0i;
    loop {
        let _e451 = i_1;
        if (_e451 < 4i) {
            let _e453 = i_1;
            let _e454 = count_1;
            if (_e453 >= _e454) {
                break;
            }
            let _e456 = i_1;
            let _e459 = unnamed_1.cascadeSplits[_e456];
            split = _e459;
            let _e460 = depth;
            let _e461 = split;
            if (_e460 <= _e461) {
                let _e463 = i_1;
                param_16 = _e463;
                let _e464 = (*p_4);
                param_17 = _e464;
                let _e465 = (*n_2);
                param_18 = _e465;
                let _e466 = (*dpdx_2);
                param_19 = _e466;
                let _e467 = (*dpdy_2);
                param_20 = _e467;
                let _e468 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e468;
                let _e469 = split;
                let _e470 = previous;
                let _e474 = unnamed_1.cascadeSettings[0u];
                band = ((_e469 - _e470) * _e474);
                let _e476 = band;
                if (_e476 > 0f) {
                    let _e478 = split;
                    let _e479 = band;
                    let _e481 = split;
                    let _e482 = depth;
                    local_16 = smoothstep((_e478 - _e479), _e481, _e482);
                } else {
                    local_16 = 0f;
                }
                let _e484 = local_16;
                f_1 = _e484;
                let _e485 = f_1;
                if (_e485 > 0f) {
                    let _e487 = v_1;
                    let _e488 = i_1;
                    let _e490 = count_1;
                    if ((_e488 + 1i) < _e490) {
                        let _e492 = i_1;
                        param_21 = (_e492 + 1i);
                        let _e494 = (*p_4);
                        param_22 = _e494;
                        let _e495 = (*n_2);
                        param_23 = _e495;
                        let _e496 = (*dpdx_2);
                        param_24 = _e496;
                        let _e497 = (*dpdy_2);
                        param_25 = _e497;
                        let _e498 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e498;
                    } else {
                        local_17 = 1f;
                    }
                    let _e499 = local_17;
                    let _e500 = f_1;
                    v_1 = mix(_e487, _e499, _e500);
                }
                let _e502 = v_1;
                return _e502;
            }
            let _e503 = split;
            previous = _e503;
            continue;
        } else {
            break;
        }
        continuing {
            let _e504 = i_1;
            i_1 = (_e504 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e417 = (*uv_2);
    let _e418 = textureSample(shadowMapTexture, shadowMapSampler, _e417);
    d_13 = _e418.x;
    let _e420 = entersSurface_u0028_();
    if _e420 {
        let _e421 = (*z_1);
        let _e422 = d_13;
        let _e424 = (*range);
        param_26 = ((_e421 - _e422) * _e424);
        let _e426 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e426;
    } else {
        let _e427 = (*z_1);
        let _e428 = d_13;
        local_18 = step(_e427, _e428);
    }
    let _e430 = local_18;
    return _e430;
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
    var phi_531_: bool;
    var phi_538_: bool;

    let _e435 = (*p_5);
    let _e437 = (*p_5);
    edge = min(_e435.xy, (vec2(1f) - _e437.xy));
    let _e443 = edge[0u];
    let _e445 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e443, _e445));
    let _e448 = fade;
    let _e449 = (_e448 == 0f);
    phi_531_ = _e449;
    if !(_e449) {
        let _e452 = (*p_5)[2u];
        phi_531_ = (_e452 < 0f);
    }
    let _e455 = phi_531_;
    phi_538_ = _e455;
    if !(_e455) {
        let _e458 = (*p_5)[2u];
        phi_538_ = (_e458 > 1f);
    }
    let _e461 = phi_538_;
    if _e461 {
        return 1f;
    }
    let _e462 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e462)));
    let _e468 = (*p_5)[2u];
    z_2 = (_e468 - 0.00024f);
    range_1 = 0f;
    let _e473 = unnamed.drawLightProjection[0][2u];
    let _e477 = unnamed.drawLightProjection[1][2u];
    let _e481 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e473, _e477, _e481)), 0.000001f));
    let _e486 = z_2;
    param_27 = _e486;
    let _e487 = (*p_5);
    param_28 = _e487.xy;
    let _e489 = range_1;
    param_29 = _e489;
    let _e490 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e490;
    let _e491 = d_14;
    a_1 = (_e491 * vec2<f32>(0.53f, 1.23f));
    let _e493 = d_14;
    b = (_e493 * vec2<f32>(1.23f, -0.53f));
    let _e495 = (*p_5);
    let _e497 = a_1;
    let _e499 = z_2;
    param_30 = _e499;
    param_31 = (_e495.xy + _e497);
    let _e500 = range_1;
    param_32 = _e500;
    let _e501 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e502 = (*p_5);
    let _e504 = a_1;
    let _e506 = z_2;
    param_33 = _e506;
    param_34 = (_e502.xy - _e504);
    let _e507 = range_1;
    param_35 = _e507;
    let _e508 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e510 = v_2;
    v_2 = (_e510 + (_e501 + _e508));
    let _e512 = (*p_5);
    let _e514 = b;
    let _e516 = z_2;
    param_36 = _e516;
    param_37 = (_e512.xy + _e514);
    let _e517 = range_1;
    param_38 = _e517;
    let _e518 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e519 = (*p_5);
    let _e521 = b;
    let _e523 = z_2;
    param_39 = _e523;
    param_40 = (_e519.xy - _e521);
    let _e524 = range_1;
    param_41 = _e524;
    let _e525 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e527 = v_2;
    v_2 = (_e527 + (_e518 + _e525));
    let _e529 = v_2;
    let _e531 = fade;
    return mix(1f, (_e529 * 0.2f), _e531);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_42: vec2<f32>;
    var param_43: vec2<f32>;
    var param_44: vec2<f32>;

    let _e420 = (*xz);
    let _e421 = (*motion);
    let _e423 = (*time);
    let _e427 = (*motion)[2u];
    p_6 = ((_e420 - (_e421.xy * _e423)) / vec2(_e427));
    let _e430 = p_6;
    param_42 = _e430;
    let _e431 = noise2_u0028_vf2_u003b((&param_42));
    let _e433 = p_6;
    param_43 = ((_e433 * 2.03f) + vec2(7.1f));
    let _e437 = noise2_u0028_vf2_u003b((&param_43));
    let _e440 = p_6;
    param_44 = ((_e440 * 4.11f) + vec2(2.3f));
    let _e444 = noise2_u0028_vf2_u003b((&param_44));
    n_3 = (((0.5f * _e431) + (0.3f * _e437)) + (0.2f * _e444));
    let _e448 = (*layer)[2u];
    let _e452 = (*layer)[2u];
    let _e455 = n_3;
    return smoothstep(((1f - _e448) - 0.12f), ((1f - _e452) + 0.12f), _e455);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_45: vec2<f32>;
    var param_46: f32;
    var param_47: vec4<f32>;
    var param_48: vec4<f32>;
    var phi_2175_: bool;
    var phi_2182_: bool;
    var phi_2189_: bool;

    phi_2175_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e424 = (*layer_1)[1u];
        phi_2175_ = (_e424 <= 0f);
    }
    let _e427 = phi_2175_;
    phi_2182_ = _e427;
    if !(_e427) {
        let _e430 = (*motion_1)[3u];
        phi_2182_ = (_e430 <= 0f);
    }
    let _e433 = phi_2182_;
    phi_2189_ = _e433;
    if !(_e433) {
        let _e436 = (*l_1)[1u];
        phi_2189_ = (_e436 <= 0.01f);
    }
    let _e439 = phi_2189_;
    if _e439 {
        return 1f;
    }
    let _e441 = (*layer_1)[0u];
    let _e443 = (*layer_1)[1u];
    let _e447 = (*p_7)[1u];
    let _e450 = (*l_1)[1u];
    t_1 = (((_e441 + (0.5f * _e443)) - _e447) / _e450);
    let _e452 = t_1;
    if (_e452 <= 0f) {
        return 1f;
    }
    let _e454 = (*p_7);
    let _e456 = (*l_1);
    let _e458 = t_1;
    param_45 = (_e454.xz + (_e456.xz * _e458));
    let _e461 = (*time_1);
    param_46 = _e461;
    let _e462 = (*layer_1);
    param_47 = _e462;
    let _e463 = (*motion_1);
    param_48 = _e463;
    let _e464 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_45), (&param_46), (&param_47), (&param_48));
    let _e466 = (*layer_1)[3u];
    let _e469 = (*layer_1)[1u];
    let _e473 = (*l_1)[1u];
    depth_1 = ((((_e464 * _e466) * _e469) * 0.6f) / _e473);
    let _e475 = depth_1;
    let _e479 = (*motion_1)[3u];
    return mix(1f, exp(-(_e475)), _e479);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_19: vec3<f32>;

    let _e415 = (*v_3);
    let _e416 = (*v_3);
    length2_ = dot(_e415, _e416);
    let _e418 = length2_;
    if (_e418 > 0.00000000000000000001f) {
        let _e420 = (*v_3);
        let _e421 = length2_;
        local_19 = (_e420 * inverseSqrt(_e421));
    } else {
        let _e424 = (*fallback);
        local_19 = _e424;
    }
    let _e425 = local_19;
    return _e425;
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
    var phi_2294_: bool;

    let _e453 = unnamed.sun;
    param_49 = _e453.xyz;
    param_50 = vec3<f32>(0f, 0f, 0f);
    let _e455 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_49), (&param_50));
    l_2 = _e455;
    let _e456 = world_1;
    param_51 = _e456;
    let _e457 = l_2;
    param_52 = _e457;
    let _e460 = unnamed.camera[3u];
    param_53 = _e460;
    let _e462 = unnamed_1.cloudLayer;
    param_54 = _e462;
    let _e464 = unnamed_1.cloudMotion;
    param_55 = _e464;
    let _e465 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_51), (&param_52), (&param_53), (&param_54), (&param_55));
    clouds = _e465;
    phi_2294_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e469 = unnamed_1.cascadeView[3u];
        phi_2294_ = (_e469 < 0.5f);
    }
    let _e472 = phi_2294_;
    if _e472 {
        let _e474 = unnamed.drawLightProjection;
        let _e475 = world_1;
        let _e476 = surfaceNormal_1;
        let _e478 = (_e475 + (_e476 * 0.022f));
        shadowCoord = (_e474 * vec4<f32>(_e478.x, _e478.y, _e478.z, 1f)).xyz;
        let _e485 = shadowCoord;
        let _e489 = ((_e485.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e489.x;
        shadowCoord[1u] = _e489.y;
        let _e494 = entersSurface_u0028_();
        if _e494 {
            let _e496 = unnamed.drawLightProjection;
            let _e497 = world_1;
            let _e498 = shadowOffset;
            let _e499 = (_e497 + _e498);
            param_56 = (((_e496 * vec4<f32>(_e499.x, _e499.y, _e499.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e508 = visibility_u0028_vf3_u003b((&param_56));
            let _e509 = clouds;
            return (_e508 * _e509);
        }
        let _e511 = (*through);
        if (_e511 > 0f) {
            let _e513 = shadowCoord;
            let _e515 = unnamed.drawLightProjection;
            let _e516 = l_2;
            let _e517 = (*through);
            let _e518 = (_e516 * _e517);
            param_57 = (_e513 + ((_e515 * vec4<f32>(_e518.x, _e518.y, _e518.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e527 = visibility_u0028_vf3_u003b((&param_57));
            let _e528 = clouds;
            return (_e527 * _e528);
        }
        let _e530 = shadowCoord;
        param_58 = _e530;
        let _e531 = visibility_u0028_vf3_u003b((&param_58));
        let _e532 = clouds;
        return (_e531 * _e532);
    }
    let _e534 = (*n_4);
    let _e535 = l_2;
    if (dot(_e534, _e535) < 0f) {
        let _e538 = (*n_4);
        local_20 = -(_e538);
    } else {
        let _e540 = (*n_4);
        local_20 = _e540;
    }
    let _e541 = local_20;
    b_1 = _e541;
    let _e542 = entersSurface_u0028_();
    lightEnters_1 = _e542;
    let _e543 = lightEnters_1;
    if _e543 {
        let _e544 = world_1;
        let _e545 = shadowOffset;
        param_59 = (_e544 + _e545);
        let _e547 = l_2;
        param_60 = _e547;
        let _e548 = (*dpdx_3);
        param_61 = _e548;
        let _e549 = (*dpdy_3);
        param_62 = _e549;
        let _e550 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e551 = clouds;
        return (_e550 * _e551);
    }
    let _e553 = (*through);
    if (_e553 > 0f) {
        let _e555 = world_1;
        let _e556 = l_2;
        let _e557 = (*through);
        param_63 = (_e555 + (_e556 * _e557));
        let _e560 = b_1;
        param_64 = _e560;
        let _e561 = (*dpdx_3);
        param_65 = _e561;
        let _e562 = (*dpdy_3);
        param_66 = _e562;
        let _e563 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
        let _e564 = clouds;
        return (_e563 * _e564);
    }
    let _e566 = world_1;
    param_67 = _e566;
    let _e567 = b_1;
    param_68 = _e567;
    let _e568 = (*dpdx_3);
    param_69 = _e568;
    let _e569 = (*dpdy_3);
    param_70 = _e569;
    let _e570 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_67), (&param_68), (&param_69), (&param_70));
    mapped = _e570;
    let _e571 = mapped;
    if (_e571 > 0f) {
        let _e573 = mapped;
        let _e574 = world_1;
        param_71 = _e574;
        let _e575 = b_1;
        param_72 = _e575;
        let _e576 = l_2;
        param_73 = _e576;
        let _e577 = (*dpdx_3);
        param_74 = _e577;
        let _e578 = (*dpdy_3);
        param_75 = _e578;
        let _e579 = (*depthSlope_1);
        param_76 = _e579;
        let _e580 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_71), (&param_72), (&param_73), (&param_74), (&param_75), (&param_76));
        let _e582 = clouds;
        local_21 = ((_e573 * _e580) * _e582);
    } else {
        local_21 = 0f;
    }
    let _e584 = local_21;
    return _e584;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e412 = (*c_2);
    (*c_2) = clamp(_e412, vec3(0f), vec3(1f));
    let _e416 = (*c_2);
    let _e421 = (*c_2);
    let _e423 = (*c_2);
    return select(((pow(_e416, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e421 * 12.92f), (_e423 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e415 = unnamed_1.bakedLight[0i];
    let _e418 = (*x);
    let _e419 = (*y);
    let _e422 = textureLoad(environmentMapTexture, (vec2<i32>(_e415.xy) + vec2<i32>(_e418, _e419)), 0i);
    return _e422;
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
    var phi_4356_: bool;
    var phi_4363_: bool;

    let _e434 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e434.xyz);
    phi_4356_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e441 = unnamed_1.bakedLight[0i][2u];
        phi_4356_ = (_e441 < 0.5f);
    }
    let _e444 = phi_4356_;
    phi_4363_ = _e444;
    if !(_e444) {
        let _e447 = count_2[0u];
        phi_4363_ = (_e447 < 1i);
    }
    let _e450 = phi_4363_;
    if _e450 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e451 = world_1;
    let _e454 = unnamed_1.bakedLight[1i];
    let _e459 = unnamed_1.bakedLight[2i];
    cell = ((_e451 - _e454.xyz) / _e459.xyz);
    let _e462 = count_2;
    last = vec3<f32>((_e462 - vec3(1i)));
    let _e466 = cell;
    let _e468 = cell;
    let _e469 = last;
    beyond = max(-(_e466), (_e468 - _e469));
    let _e473 = beyond[0u];
    let _e475 = beyond[1u];
    let _e477 = beyond[2u];
    if (max(_e473, max(_e475, _e477)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e481 = cell;
    let _e485 = last;
    at = vec3<i32>(clamp(floor((_e481 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e485));
    let _e491 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e491) / 8i);
    let _e495 = at[2u];
    let _e497 = count_2[1u];
    let _e500 = at[1u];
    let _e503 = count_2[0u];
    let _e506 = at[0u];
    index = ((((_e495 * _e497) + _e500) * _e503) + _e506);
    let _e508 = index;
    let _e509 = columns;
    x_1 = ((_e508 - (i32(floor((f32(_e508) / f32(_e509)))) * _e509)) * 8i);
    let _e521 = unnamed_1.bakedLight[1i][3u];
    let _e523 = index;
    let _e524 = columns;
    y_1 = (i32(_e521) + ((_e523 / _e524) * 9i));
    let _e528 = x_1;
    param_77 = (_e528 + 3i);
    let _e530 = y_1;
    param_78 = _e530;
    let _e531 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    if (_e531.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e534 = (*n_5);
    across = vec4<f32>(1f, _e534.x, _e534.y, _e534.z);
    let _e539 = x_1;
    param_79 = _e539;
    let _e540 = y_1;
    param_80 = _e540;
    let _e541 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e542 = across;
    let _e544 = x_1;
    param_81 = (_e544 + 1i);
    let _e546 = y_1;
    param_82 = _e546;
    let _e547 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    let _e548 = across;
    let _e550 = x_1;
    param_83 = (_e550 + 2i);
    let _e552 = y_1;
    param_84 = _e552;
    let _e553 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
    let _e554 = across;
    light_2 = vec3<f32>(dot(_e541, _e542), dot(_e547, _e548), dot(_e553, _e554));
    let _e557 = light_2;
    let _e561 = unnamed_1.skyLight[1i];
    let _e566 = unnamed.sun[3u];
    param_85 = ((max(_e557, vec3<f32>(0f, 0f, 0f)) * _e561.xyz) * _e566);
    let _e568 = linearToSrgb_u0028_vf3_u003b((&param_85));
    return _e568;
}

fn debugDraw_u0028_() -> i32 {
    let _e412 = surfaceMode[2u];
    return i32(_e412);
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
    let _e426 = (*view);
    if (_e426 == 1i) {
        let _e428 = (*base);
        param_86 = _e428;
        let _e429 = linearToSrgb_u0028_vf3_u003b((&param_86));
        c_3 = _e429;
    } else {
        let _e430 = (*view);
        if (_e430 == 2i) {
            let _e432 = (*n_6);
            c_3 = clamp(((_e432 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e439 = (*view);
            if (_e439 == 3i) {
                let _e441 = (*roughness);
                c_3 = vec3(_e441);
            } else {
                let _e443 = (*view);
                if (_e443 == 4i) {
                    let _e445 = world_1;
                    let _e447 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e445, _e447.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e456 = (*view);
                    if (_e456 == 5i) {
                        let _e458 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e458 + 1i)) * 10368889u) & 16777215u);
                        let _e463 = id;
                        let _e467 = id;
                        let _e472 = id;
                        c_3 = (vec3<f32>(f32((_e463 >> u32(16i))), f32(((_e467 >> u32(8i)) & 255u)), f32((_e472 & 255u))) / vec3(255f));
                    } else {
                        let _e478 = (*view);
                        if (_e478 == 6i) {
                            let _e480 = (*direct);
                            param_87 = _e480;
                            let _e481 = linearToSrgb_u0028_vf3_u003b((&param_87));
                            c_3 = _e481;
                        } else {
                            let _e482 = (*view);
                            if (_e482 == 7i) {
                                let _e484 = (*indirect);
                                param_88 = _e484;
                                let _e485 = linearToSrgb_u0028_vf3_u003b((&param_88));
                                c_3 = _e485;
                            } else {
                                let _e486 = (*view);
                                if (_e486 == 8i) {
                                    let _e488 = (*reflection);
                                    param_89 = _e488;
                                    let _e489 = linearToSrgb_u0028_vf3_u003b((&param_89));
                                    c_3 = _e489;
                                } else {
                                    let _e490 = (*view);
                                    if (_e490 == 9i) {
                                        let _e492 = (*shadow);
                                        c_3 = vec3(_e492);
                                    } else {
                                        let _e494 = (*view);
                                        if (_e494 == 12i) {
                                            let _e496 = (*n_6);
                                            param_90 = _e496;
                                            let _e497 = nearestProbe_u0028_vf3_u003b((&param_90));
                                            c_3 = _e497;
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
    let _e498 = c_3;
    return vec4<f32>(_e498.x, _e498.y, _e498.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e416 = unnamed.sun[3u];
    let _e417 = (*c_4);
    (*c_4) = (_e417 * _e416);
    let _e419 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e419 - vec3(0.68f)));
    let _e423 = (*c_4);
    let _e425 = toe;
    let _e427 = toe;
    (*c_4) = (min(_e423, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e425 * 0.34f) / (_e427 + vec3(0.34f))));
    let _e432 = (*c_4);
    (*c_4) = (((_e432 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e438 = (*c_4);
    let _e441 = (*c_4);
    (*c_4) = mix(vec3(dot(_e438, vec3<f32>(0.24f, 0.67f, 0.09f))), _e441, vec3(1.11f));
    let _e445 = (*c_4)[2u];
    let _e449 = (*c_4);
    (*c_4) = (_e449 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e445))));
    let _e451 = (*c_4);
    let _e452 = (*ndc_1);
    let _e453 = (*ndc_1);
    return (_e451 * (1f - (0.105f * dot(_e452, _e453))));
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

    let _e424 = (*dir)[1u];
    up = max(_e424, 0f);
    let _e427 = unnamed.fog;
    let _e429 = up;
    c_5 = mix(_e427.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e429)));
    let _e433 = c_5;
    let _e434 = up;
    c_5 = mix(_e433, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e434)));
    let _e438 = (*light_3);
    halo = pow(_e438, 9f);
    let _e440 = halo;
    let _e442 = c_5;
    c_5 = (_e442 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e440));
    let _e444 = (*dir);
    let _e446 = up;
    let _e452 = unnamed.camera[3u];
    st = ((_e444.xz * (1.65f / (_e446 + 0.085f))) + vec2<f32>((_e452 * 0.009f), 0f));
    let _e456 = st;
    param_91 = _e456;
    let _e457 = noise2_u0028_vf2_u003b((&param_91));
    let _e459 = st;
    param_92 = (_e459 * 2.15f);
    let _e461 = noise2_u0028_vf2_u003b((&param_92));
    let _e464 = st;
    param_93 = (_e464 * 5.2f);
    let _e466 = noise2_u0028_vf2_u003b((&param_93));
    cloud = (((0.55f * _e457) + (0.29f * _e461)) + (0.16f * _e466));
    let _e469 = cloud;
    let _e471 = up;
    cover = (smoothstep(0.48f, 0.72f, _e469) * smoothstep(0.015f, 0.19f, _e471));
    let _e474 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e474)));
    let _e478 = c_5;
    let _e479 = cloudTint;
    let _e480 = halo;
    let _e483 = cover;
    c_5 = mix(_e478, (_e479 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e480)), vec3((_e483 * 0.85f)));
    let _e487 = (*light_3);
    let _e490 = (*light_3);
    let _e495 = c_5;
    c_5 = (_e495 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e487, 74f) * 0.55f) + (0.62f * pow(_e490, 580f)))));
    let _e497 = c_5;
    let _e498 = (*light_3);
    return (_e497 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e498)));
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

    let _e420 = screenPosition[3u];
    reach_1 = _e420;
    let _e421 = reach_1;
    if (_e421 <= 0f) {
        return 1f;
    }
    let _e423 = screenPosition;
    let _e426 = screenPosition[2u];
    ndc_2 = (_e423.xy / vec2(_e426));
    let _e429 = ndc_2;
    uv_3 = ((_e429 * 0.5f) + vec2(0.5f));
    let _e434 = uv_3[1u];
    uv_3[1u] = (1f - _e434);
    let _e437 = uv_3;
    let _e438 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e437, 0f);
    d_15 = _e438.x;
    let _e440 = d_15;
    if (_e440 >= 0.9999998f) {
        return 1f;
    }
    let _e443 = unnamed_1.cameraInverse;
    let _e444 = ndc_2;
    let _e445 = d_15;
    hit_1 = (_e443 * vec4<f32>(_e444.x, _e444.y, _e445, 1f));
    let _e451 = hit_1[3u];
    let _e452 = hit_1;
    let _e455 = (_e452.xyz / vec3(_e451));
    hit_1[0u] = _e455.x;
    hit_1[1u] = _e455.y;
    hit_1[2u] = _e455.z;
    let _e462 = hit_1;
    let _e464 = world_1;
    behind = (_e462.xyz - _e464);
    let _e466 = behind;
    let _e467 = world_1;
    let _e469 = unnamed.camera;
    if (dot(_e466, (_e467 - _e469.xyz)) > 0f) {
        let _e474 = behind;
        local_22 = length(_e474);
    } else {
        local_22 = 0f;
    }
    let _e476 = local_22;
    gap_2 = _e476;
    let _e477 = reach_1;
    let _e478 = gap_2;
    return smoothstep(0f, _e477, _e478);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e412 = surfaceMode[3u];
    return i32(_e412);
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

    let _e422 = unnamed.fog[3u];
    if (_e422 <= 0f) {
        let _e424 = (*c_6);
        return _e424;
    }
    let _e425 = world_1;
    let _e427 = unnamed.camera;
    path = (_e425 - _e427.xyz);
    let _e430 = path;
    dist = length(_e430);
    let _e432 = path;
    let _e433 = dist;
    let _e438 = unnamed.sun;
    light_4 = max(0f, dot((_e432 / vec3(max(_e433, 0.001f))), _e438.xyz));
    let _e444 = unnamed.fog[3u];
    let _e446 = dist;
    let _e451 = world_1[1u];
    air = (1f - exp(((-(_e444) * max(0f, (_e446 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e451 * 0.05f)), 0f, 1f))))));
    let _e460 = light_4;
    param_94 = _e460;
    let _e461 = hazeColor_u0028_f1_u003b((&param_94));
    let _e462 = light_4;
    param_95 = _e462;
    let _e463 = hazeGlow_u0028_f1_u003b((&param_95));
    airColor = (_e461 + _e463);
    let _e465 = (*c_6);
    let _e466 = airColor;
    param_96 = _e466;
    let _e467 = srgbToLinear_u0028_vf3_u003b((&param_96));
    let _e468 = air;
    return mix(_e465, _e467, vec3(_e468));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e417 = unnamed_1.rainMap[2i][1u];
    side = i32(_e417);
    let _e419 = side;
    let _e421 = (*at_1);
    (*at_1) = (_e421 & vec2((_e419 - 1i)));
    let _e424 = (*layer_2);
    let _e425 = side;
    let _e431 = (*at_1)[0u];
    let _e436 = (*at_1)[1u];
    let _e438 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e424 * (_e425 >> u32(2i)))) + (_e431 >> u32(2i))), _e436), 0i);
    let _e440 = (*at_1)[0u];
    let _e441 = (_e440 & 3i);
    return select(select(select(_e438[0i], _e438[1i], (1i == _e441)), _e438[2i], (2i == _e441)), _e438[3i], (3i == _e441));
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
    var phi_2672_: bool;

    let _e432 = (*layer_3);
    if (_e432 == 0i) {
        let _e437 = unnamed_1.rainMap[2i][2u];
        local_23 = _e437;
    } else {
        let _e441 = unnamed_1.rainMap[2i][3u];
        local_23 = _e441;
    }
    let _e442 = local_23;
    if (_e442 < 0.5f) {
        return 0f;
    }
    let _e444 = (*layer_3);
    let _e447 = unnamed_1.rainMap[_e444];
    window = _e447;
    let _e448 = (*p_8);
    let _e450 = window;
    let _e453 = (*p_8)[1u];
    let _e459 = unnamed_1.rainMap[2i][0u];
    let _e462 = (*n_7);
    at_2 = ((((_e448.xz + (_e450.zw * _e453)) / vec2(_e459)) + (_e462.xz * 1.5f)) - vec2(0.5f));
    let _e469 = (*p_8)[1u];
    let _e473 = unnamed_1.rainMap[2i][0u];
    let _e476 = (*n_7)[1u];
    height = (_e469 + ((1.5f * _e473) * _e476));
    let _e479 = at_2;
    first = floor(_e479);
    let _e481 = first;
    let _e482 = window;
    inside = (_e481 - _e482.xy);
    let _e485 = inside;
    let _e487 = any((_e485 < vec2<f32>(0f, 0f)));
    phi_2672_ = _e487;
    if !(_e487) {
        let _e489 = inside;
        let _e493 = unnamed_1.rainMap[2i][1u];
        phi_2672_ = any((_e489 >= vec2((_e493 - 1f))));
    }
    let _e499 = phi_2672_;
    if _e499 {
        return 0f;
    }
    let _e500 = first;
    texel_1 = vec2<i32>(_e500);
    let _e502 = at_2;
    let _e503 = first;
    f_2 = (_e502 - _e503);
    let _e505 = texel_1;
    param_97 = _e505;
    let _e506 = (*layer_3);
    param_98 = _e506;
    let _e507 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e508 = texel_1;
    param_99 = (_e508 + vec2<i32>(1i, 0i));
    let _e510 = (*layer_3);
    param_100 = _e510;
    let _e511 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    let _e512 = texel_1;
    param_101 = (_e512 + vec2<i32>(0i, 1i));
    let _e514 = (*layer_3);
    param_102 = _e514;
    let _e515 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_101), (&param_102));
    let _e516 = texel_1;
    param_103 = (_e516 + vec2<i32>(1i, 1i));
    let _e518 = (*layer_3);
    param_104 = _e518;
    let _e519 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_103), (&param_104));
    above = vec4<f32>(_e507, _e511, _e515, _e519);
    let _e521 = above;
    let _e522 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e521 > vec4(_e522)));
    let _e527 = covered[0u];
    let _e529 = covered[1u];
    let _e531 = f_2[0u];
    let _e534 = covered[2u];
    let _e536 = covered[3u];
    let _e538 = f_2[0u];
    let _e541 = f_2[1u];
    return mix(mix(_e527, _e529, _e531), mix(_e534, _e536, _e538), _e541);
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

    let _e425 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e425);
    let _e429 = unnamed_1.weatherData[2i];
    let _e434 = unnamed_1.weatherData[3i][3u];
    slant = (_e429.xy / vec2(max(_e434, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e438 = i_2;
        if (_e438 < 8i) {
            let _e440 = i_2;
            let _e441 = count_3;
            if (_e440 >= _e441) {
                break;
            }
            let _e443 = i_2;
            let _e448 = unnamed_1.weatherData[(4i + (2i * _e443))];
            lo_1 = _e448.xyz;
            let _e450 = i_2;
            let _e455 = unnamed_1.weatherData[(5i + (2i * _e450))];
            hi_1 = _e455.xyz;
            let _e458 = lo_1[1u];
            let _e460 = (*p_9)[1u];
            h = (_e458 - _e460);
            let _e462 = h;
            if (_e462 < 0f) {
                continue;
            }
            let _e464 = (*p_9);
            let _e466 = slant;
            let _e467 = h;
            q_14 = (_e464.xz - (_e466 * _e467));
            let _e471 = q_14[0u];
            let _e473 = lo_1[0u];
            let _e476 = hi_1[0u];
            let _e478 = q_14[0u];
            let _e482 = q_14[1u];
            let _e484 = lo_1[2u];
            let _e487 = hi_1[2u];
            let _e489 = q_14[1u];
            inside_1 = min(min((_e471 - _e473), (_e476 - _e478)), min((_e482 - _e484), (_e487 - _e489)));
            let _e493 = h;
            edge_1 = (0.08f + (0.03f * _e493));
            let _e496 = cover_1;
            let _e497 = edge_1;
            let _e499 = edge_1;
            let _e500 = inside_1;
            cover_1 = max(_e496, smoothstep(-(_e497), _e499, _e500));
            continue;
        } else {
            break;
        }
        continuing {
            let _e503 = i_2;
            i_2 = (_e503 + 1i);
        }
    }
    let _e505 = cover_1;
    return _e505;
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

    let _e427 = unnamed_1.weatherData[1i][2u];
    flash = _e427;
    let _e428 = flash;
    if (NO_WEATHER || (_e428 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e431 = world_1;
    param_105 = _e431;
    let _e432 = shelterCover_u0028_vf3_u003b((&param_105));
    let _e433 = surfaceNormal_1;
    param_106 = _e433;
    param_107 = vec3<f32>(0f, 1f, 0f);
    let _e434 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    let _e435 = world_1;
    param_108 = _e435;
    param_109 = _e434;
    param_110 = 0i;
    let _e436 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_108), (&param_109), (&param_110));
    cover_2 = max(_e432, _e436);
    let _e438 = cover_2;
    open = (1f - (0.75f * _e438));
    let _e441 = flash;
    let _e442 = open;
    let _e446 = unnamed_1.weatherData[3i];
    let _e449 = (*base_1);
    let _e451 = (*metallic);
    let _e454 = (*ao);
    let _e457 = (*n_8)[1u];
    return (((((_e446.xyz * (_e441 * _e442)) * _e449) * (1f - _e451)) * _e454) * (0.35f + (0.65f * max(_e457, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_4: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e413 = (*uv_4);
    let _e414 = (*pitch);
    let _e419 = (*pitch);
    return ((vec2(1f) + (_e413 * (_e414 - 2f))) / vec2(_e419));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_3401_: bool;

    let _e413 = (*ray);
    a_2 = abs(_e413);
    let _e416 = a_2[0u];
    let _e418 = a_2[1u];
    let _e419 = (_e416 >= _e418);
    phi_3401_ = _e419;
    if _e419 {
        let _e421 = a_2[0u];
        let _e423 = a_2[2u];
        phi_3401_ = (_e421 >= _e423);
    }
    let _e426 = phi_3401_;
    if _e426 {
        let _e428 = (*ray)[0u];
        return select(1i, 0i, (_e428 >= 0f));
    }
    let _e432 = a_2[1u];
    let _e434 = a_2[2u];
    if (_e432 >= _e434) {
        let _e437 = (*ray)[1u];
        return select(3i, 2i, (_e437 >= 0f));
    }
    let _e441 = (*ray)[2u];
    return select(5i, 4i, (_e441 >= 0f));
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

    let _e421 = (*d_16);
    param_111 = _e421;
    let _e422 = pointFace_u0028_vf3_u003b((&param_111));
    face = _e422;
    let _e423 = face;
    if (_e423 < 2i) {
        let _e425 = face;
        if (_e425 == 0i) {
            let _e428 = (*d_16)[2u];
            local_24 = -(_e428);
        } else {
            let _e431 = (*d_16)[2u];
            local_24 = _e431;
        }
        let _e432 = local_24;
        let _e434 = (*d_16)[1u];
        let _e438 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e432, -(_e434)) / vec2(abs(_e438)));
    } else {
        let _e442 = face;
        if (_e442 < 4i) {
            let _e445 = (*d_16)[0u];
            let _e446 = face;
            if (_e446 == 2i) {
                let _e449 = (*d_16)[2u];
                local_25 = _e449;
            } else {
                let _e451 = (*d_16)[2u];
                local_25 = -(_e451);
            }
            let _e453 = local_25;
            let _e456 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e445, _e453) / vec2(abs(_e456)));
        } else {
            let _e460 = face;
            if (_e460 == 4i) {
                let _e463 = (*d_16)[0u];
                local_26 = _e463;
            } else {
                let _e465 = (*d_16)[0u];
                local_26 = -(_e465);
            }
            let _e467 = local_26;
            let _e469 = (*d_16)[1u];
            let _e473 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e467, -(_e469)) / vec2(abs(_e473)));
        }
    }
    let _e477 = face;
    let _e480 = st_1;
    param_112 = ((_e480 * 0.5f) + vec2(0.5f));
    let _e484 = (*pitch_1);
    param_113 = _e484;
    let _e485 = innerTile_u0028_vf2_u003b_f1_u003b((&param_112), (&param_113));
    return (vec2<f32>(f32(_e477), 0f) + _e485);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_114: vec3<f32>;
    var param_115: f32;

    let _e420 = unnamed_1.localLights[0i][2u];
    c_7 = _e420;
    let _e424 = unnamed_1.localLights[0i][3u];
    s = _e424;
    let _e425 = c_7;
    let _e427 = (*direction)[0u];
    let _e429 = s;
    let _e431 = (*direction)[2u];
    let _e435 = (*direction)[1u];
    let _e436 = s;
    let _e438 = (*direction)[0u];
    let _e440 = c_7;
    let _e442 = (*direction)[2u];
    param_114 = vec3<f32>(((_e425 * _e427) - (_e429 * _e431)), _e435, ((_e436 * _e438) + (_e440 * _e442)));
    let _e446 = (*pitch_2);
    param_115 = _e446;
    let _e447 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
    return _e447;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e414 = (*face_1);
    let _e415 = (*layer_4);
    let _e420 = (*grid);
    let _e422 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e414 + vec2<f32>(0f, (6f + (8f * _e415)))) / _e420), 0f);
    return _e422.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e418 = (*roughness_1);
    row = (_e418 * 5f);
    let _e420 = (*face_2);
    let _e421 = row;
    let _e423 = (*layer_5);
    lo_2 = (_e420 + vec2<f32>(0f, (floor(_e421) + (8f * _e423))));
    let _e428 = (*face_2);
    let _e429 = row;
    let _e431 = (*layer_5);
    hi_2 = (_e428 + vec2<f32>(0f, (ceil(_e429) + (8f * _e431))));
    let _e436 = lo_2;
    let _e437 = (*grid_1);
    let _e439 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e436 / _e437), 0f);
    let _e441 = hi_2;
    let _e442 = (*grid_1);
    let _e444 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e441 / _e442), 0f);
    let _e446 = row;
    return mix(_e439.xyz, _e444.xyz, vec3(fract(_e446)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_27: vec3<f32>;

    let _e421 = (*i_3);
    let _e426 = unnamed_1.reflectionData[(4i + (2i * _e421))];
    center_1 = _e426.xyz;
    let _e428 = (*i_3);
    let _e433 = unnamed_1.reflectionData[(5i + (2i * _e428))];
    extents = _e433.xyz;
    let _e435 = center_1;
    let _e436 = extents;
    let _e438 = (*p_10);
    low = ((_e435 - _e436) - _e438);
    let _e440 = center_1;
    let _e441 = extents;
    let _e443 = (*p_10);
    high = ((_e440 + _e441) - _e443);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e445 = axis;
        if (_e445 < 3i) {
            let _e447 = axis;
            let _e449 = (*r)[_e447];
            if (abs(_e449) >= 0.000001f) {
                let _e452 = t_2;
                let _e453 = axis;
                let _e455 = low[_e453];
                let _e456 = axis;
                let _e458 = (*r)[_e456];
                let _e460 = axis;
                let _e462 = high[_e460];
                let _e463 = axis;
                let _e465 = (*r)[_e463];
                t_2 = min(_e452, max((_e455 / _e458), (_e462 / _e465)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e469 = axis;
            axis = (_e469 + 1i);
        }
    }
    let _e471 = t_2;
    if (_e471 < 100000000000000000000000000000f) {
        let _e473 = (*p_10);
        let _e474 = (*r);
        let _e475 = t_2;
        let _e479 = center_1;
        local_27 = ((_e473 + (_e474 * max(_e475, 0f))) - _e479);
    } else {
        let _e481 = (*r);
        local_27 = _e481;
    }
    let _e482 = local_27;
    return _e482;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_28: f32;

    let _e418 = (*i_4);
    let _e423 = unnamed_1.reflectionData[(4i + (2i * _e418))];
    shape = _e423;
    let _e424 = (*i_4);
    let _e429 = unnamed_1.reflectionData[(5i + (2i * _e424))];
    size_2 = _e429;
    let _e430 = size_2;
    let _e432 = (*p_11);
    let _e433 = shape;
    inside_2 = (_e430.xyz - abs((_e432 - _e433.xyz)));
    let _e439 = inside_2[0u];
    let _e441 = inside_2[1u];
    let _e443 = inside_2[2u];
    margin = min(_e439, min(_e441, _e443));
    let _e446 = margin;
    if (_e446 <= 0f) {
        return 0f;
    }
    let _e449 = shape[3u];
    if (_e449 > 0f) {
        let _e451 = margin;
        let _e453 = shape[3u];
        local_28 = min((_e451 / _e453), 1f);
    } else {
        local_28 = 1f;
    }
    let _e456 = local_28;
    return _e456;
}

fn octahedral_u0028_vf3_u003b(d_17: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e414 = (*d_17);
    a_3 = abs(_e414);
    let _e416 = (*d_17);
    let _e419 = a_3[0u];
    let _e421 = a_3[1u];
    let _e424 = a_3[2u];
    p_12 = (_e416.xy / vec2(((_e419 + _e421) + _e424)));
    let _e429 = (*d_17)[2u];
    if (_e429 < 0f) {
        let _e431 = p_12;
        let _e437 = p_12[0u];
        let _e441 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e431.yx)) * vec2<f32>(select(-1f, 1f, (_e437 >= 0f)), select(-1f, 1f, (_e441 >= 0f))));
    }
    let _e446 = p_12;
    return ((_e446 * 0.5f) + vec2(0.5f));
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

    let _e459 = unnamed_1.bakedLight[3i];
    count_4 = vec3<i32>(_e459.xyz);
    let _e463 = count_4[0u];
    if (_e463 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e467 = unnamed_1.bakedLight[2i];
    spacing = _e467.xyz;
    let _e469 = count_4;
    last_1 = vec3<f32>((_e469 - vec3(1i)));
    let _e473 = world_1;
    let _e476 = unnamed_1.bakedLight[1i];
    let _e479 = spacing;
    cell_1 = ((_e473 - _e476.xyz) / _e479);
    let _e481 = cell_1;
    let _e483 = cell_1;
    let _e484 = last_1;
    beyond_1 = max(max(-(_e481), (_e483 - _e484)), vec3<f32>(0f, 0f, 0f));
    let _e489 = beyond_1[0u];
    let _e491 = beyond_1[1u];
    let _e493 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e489, max(_e491, _e493)))), 1f);
    let _e499 = inside_3;
    if (_e499 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e502 = spacing[0u];
    let _e504 = spacing[1u];
    let _e506 = spacing[2u];
    nearest = min(_e502, min(_e504, _e506));
    let _e509 = world_1;
    let _e510 = (*n_9);
    let _e512 = (*v_4);
    let _e516 = nearest;
    from_ = (_e509 + ((((_e510 * 0.6f) + (_e512 * 0.4f)) * 0.25f) * _e516));
    let _e519 = cell_1;
    let _e521 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e519), vec3<f32>(0f, 0f, 0f), _e521));
    let _e524 = cell_1;
    let _e525 = low_1;
    part = clamp((_e524 - vec3<f32>(_e525)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e532 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e532) / 8i);
    let _e535 = (*n_9);
    across_1 = vec4<f32>(1f, _e535.x, _e535.y, _e535.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e540 = i_5;
        if (_e540 < 8i) {
            let _e542 = i_5;
            let _e544 = i_5;
            let _e548 = i_5;
            corner = vec3<i32>((_e542 & 1i), ((_e544 >> u32(1i)) & 1i), (_e548 >> u32(2i)));
            let _e552 = part;
            let _e555 = part;
            let _e556 = corner;
            share = mix((vec3(1f) - _e552), _e555, vec3<f32>(_e556));
            let _e560 = share[0u];
            let _e562 = share[1u];
            let _e565 = share[2u];
            weight_1 = ((_e560 * _e562) * _e565);
            let _e567 = weight_1;
            if (_e567 < 0.0001f) {
                continue;
            }
            let _e569 = low_1;
            let _e570 = corner;
            let _e572 = count_4;
            at_3 = min((_e569 + _e570), (_e572 - vec3(1i)));
            let _e577 = at_3[2u];
            let _e579 = count_4[1u];
            let _e582 = at_3[1u];
            let _e585 = count_4[0u];
            let _e588 = at_3[0u];
            index_1 = ((((_e577 * _e579) + _e582) * _e585) + _e588);
            let _e590 = index_1;
            let _e591 = columns_1;
            x_2 = ((_e590 - (i32(floor((f32(_e590) / f32(_e591)))) * _e591)) * 8i);
            let _e603 = unnamed_1.bakedLight[1i][3u];
            let _e605 = index_1;
            let _e606 = columns_1;
            y_2 = (i32(_e603) + ((_e605 / _e606) * 9i));
            let _e612 = unnamed_1.bakedLight[1i];
            let _e614 = at_3;
            let _e616 = spacing;
            probe = (_e612.xyz + (vec3<f32>(_e614) * _e616));
            let _e619 = probe;
            let _e620 = world_1;
            param_116 = (_e619 - _e620);
            let _e622 = (*n_9);
            param_117 = _e622;
            let _e623 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
            let _e624 = (*n_9);
            facing = ((0.5f * dot(_e623, _e624)) + 0.5f);
            let _e628 = facing;
            let _e629 = facing;
            let _e632 = weight_1;
            weight_1 = (_e632 * ((_e628 * _e629) + 0.05f));
            let _e634 = from_;
            let _e635 = probe;
            away_1 = (_e634 - _e635);
            let _e637 = away_1;
            range_2 = length(_e637);
            let _e639 = x_2;
            let _e641 = y_2;
            let _e647 = away_1;
            param_118 = _e647;
            let _e648 = (*n_9);
            param_119 = _e648;
            let _e649 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
            param_120 = _e649;
            let _e650 = octahedral_u0028_vf3_u003b((&param_120));
            tile = ((vec2<f32>(f32(_e639), f32((_e641 + 1i))) + vec2(1f)) + (_e650 * 6f));
            let _e655 = unnamed_1.bakedLight[0i];
            let _e657 = tile;
            let _e659 = textureDimensions(environmentMapTexture, 0i);
            let _e663 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e655.xy + _e657) / vec2<f32>(vec2<i32>(_e659))), 0f);
            moments = _e663.xy;
            let _e665 = range_2;
            let _e667 = moments[0u];
            if (_e665 > _e667) {
                let _e670 = moments[1u];
                let _e672 = moments[0u];
                let _e674 = moments[0u];
                variance = abs((_e670 - (_e672 * _e674)));
                let _e678 = range_2;
                let _e680 = moments[0u];
                past = (_e678 - _e680);
                let _e682 = variance;
                let _e683 = variance;
                let _e684 = past;
                let _e685 = past;
                seen = (_e682 / max((_e683 + (_e684 * _e685)), 0.00000001f));
                let _e690 = seen;
                let _e691 = seen;
                let _e693 = seen;
                let _e696 = weight_1;
                weight_1 = (_e696 * max(((_e690 * _e691) * _e693), 0.0001f));
            }
            let _e698 = x_2;
            param_121 = (_e698 + 3i);
            let _e700 = y_2;
            param_122 = _e700;
            let _e701 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_121), (&param_122));
            if (_e701.x < 0.5f) {
                let _e704 = weight_1;
                weight_1 = (_e704 * 0.001f);
            }
            let _e706 = weight_1;
            let _e707 = x_2;
            param_123 = _e707;
            let _e708 = y_2;
            param_124 = _e708;
            let _e709 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_123), (&param_124));
            let _e710 = across_1;
            let _e712 = x_2;
            param_125 = (_e712 + 1i);
            let _e714 = y_2;
            param_126 = _e714;
            let _e715 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_125), (&param_126));
            let _e716 = across_1;
            let _e718 = x_2;
            param_127 = (_e718 + 2i);
            let _e720 = y_2;
            param_128 = _e720;
            let _e721 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_127), (&param_128));
            let _e722 = across_1;
            let _e727 = light_5;
            light_5 = (_e727 + (max(vec3<f32>(dot(_e709, _e710), dot(_e715, _e716), dot(_e721, _e722)), vec3<f32>(0f, 0f, 0f)) * _e706));
            let _e729 = weight_1;
            let _e730 = total;
            total = (_e730 + _e729);
            continue;
        } else {
            break;
        }
        continuing {
            let _e732 = i_5;
            i_5 = (_e732 + 1i);
        }
    }
    let _e734 = light_5;
    let _e735 = total;
    let _e738 = (_e734 / vec3(max(_e735, 0.000000000001f)));
    let _e739 = inside_3;
    return vec4<f32>(_e738.x, _e738.y, _e738.z, _e739);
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

    let _e425 = lightmapCoord_1[2u];
    chart = i32((_e425 + 0.5f));
    let _e431 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e431);
    let _e433 = chart;
    let _e434 = width;
    let _e445 = unnamed_1.bakedLight[2i][3u];
    let _e447 = chart;
    let _e448 = width;
    param_129 = (_e433 - (i32(floor((f32(_e433) / f32(_e434)))) * _e434));
    param_130 = (i32(_e445) + (_e447 / _e448));
    let _e451 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_129), (&param_130));
    place = _e451;
    let _e454 = unnamed_1.bakedLight[0i];
    let _e456 = place;
    let _e461 = lightmapCoord_1;
    let _e464 = place;
    at_4 = (((_e454.xy + _e456.xy) + vec2(0.5f)) + (clamp(_e461.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e464.zw - vec2(1f))));
    let _e470 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e470));
    let _e473 = at_4;
    let _e474 = size_3;
    let _e476 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e473 / _e474), 0f);
    light_6 = _e476.xyz;
    let _e478 = at_4;
    let _e482 = unnamed_1.bakedLight[0i][3u];
    let _e485 = size_3;
    let _e487 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e478 + vec2<f32>(0f, _e482)) / _e485), 0f);
    from_1 = _e487.xyz;
    let _e489 = from_1;
    let _e490 = surfaceNormal_1;
    param_131 = _e490;
    let _e491 = (*n_10);
    param_132 = _e491;
    let _e492 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    flatLight = (1f + max(dot(_e489, _e492), 0f));
    let _e496 = light_6;
    let _e497 = from_1;
    let _e498 = (*n_10);
    let _e501 = flatLight;
    return (_e496 * clamp(((1f + dot(_e497, _e498)) / _e501), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_29: vec4<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var phi_6798_: bool;

    phi_6798_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e421 = unnamed_1.bakedLight[0i][2u];
        phi_6798_ = (_e421 < 0.5f);
    }
    let _e424 = phi_6798_;
    if _e424 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e427 = unnamed_1.skyLight[1i];
    let _e428 = _e427.xyz;
    let _e434 = lightmapCoord_1[2u];
    if (_e434 > -0.5f) {
        let _e436 = (*n_11);
        param_133 = _e436;
        let _e437 = lightmapLight_u0028_vf3_u003b((&param_133));
        local_29 = vec4<f32>(_e437.x, _e437.y, _e437.z, 1f);
    } else {
        let _e442 = (*n_11);
        param_134 = _e442;
        let _e443 = (*v_5);
        param_135 = _e443;
        let _e444 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        local_29 = _e444;
    }
    let _e445 = local_29;
    return (vec4<f32>(_e428.x, _e428.y, _e428.z, 1f) * _e445);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6283_: bool;

    phi_6283_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e415 = unnamed_1.reflectionData[3i][0u];
        phi_6283_ = (_e415 < 0.5f);
    }
    let _e418 = phi_6283_;
    if _e418 {
        return 1f;
    }
    let _e419 = gl_FragCoord_1;
    let _e422 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e419.xy), 0i);
    return _e422.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_5: vec2<f32>;

    let _e413 = (*ndc_3);
    uv_5 = ((_e413.xy * 0.5f) + vec2(0.5f));
    let _e419 = uv_5[1u];
    uv_5[1u] = (1f - _e419);
    let _e422 = uv_5;
    return _e422;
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
    var phi_5659_: bool;
    var phi_5666_: bool;
    var phi_5674_: bool;
    var phi_5681_: bool;
    var phi_5840_: bool;
    var phi_5861_: bool;

    let _e470 = unnamed_1.reflectionData[0i];
    settings = _e470;
    let _e473 = unnamed_1.reflectionData[1i];
    history = _e473;
    phi_5659_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e478 = unnamed_1.reflectionData[3i][1u];
        phi_5659_ = (_e478 < 0.5f);
    }
    let _e481 = phi_5659_;
    phi_5666_ = _e481;
    if !(_e481) {
        let _e484 = history[2u];
        phi_5666_ = (_e484 < 0.5f);
    }
    let _e487 = phi_5666_;
    phi_5674_ = _e487;
    if !(_e487) {
        let _e489 = (*roughness_2);
        let _e491 = history[0u];
        phi_5674_ = (_e489 >= _e491);
    }
    let _e494 = phi_5674_;
    phi_5681_ = _e494;
    if !(_e494) {
        let _e497 = settings[0u];
        phi_5681_ = (_e497 <= 0f);
    }
    let _e500 = phi_5681_;
    if _e500 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e501 = (*v_6);
    let _e503 = (*n_12);
    r_1 = reflect(-(_e501), _e503);
    let _e506 = history[0u];
    let _e509 = history[0u];
    let _e510 = (*roughness_2);
    let _e513 = r_1;
    let _e514 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e506), _e509, _e510)) * (1f - smoothstep(0.55f, 0.9f, dot(_e513, _e514))));
    let _e519 = fade_1;
    if (_e519 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e522 = settings[1u];
    reach_2 = _e522;
    let _e524 = settings[3u];
    thickness = _e524;
    let _e526 = settings[2u];
    steps = i32(_e526);
    let _e529 = unnamed.camera;
    let _e531 = world_1;
    eyeDistance = distance(_e529.xyz, _e531);
    let _e533 = world_1;
    let _e534 = (*n_12);
    let _e535 = eyeDistance;
    start_1 = (_e533 + (_e534 * max(0.01f, (0.002f * _e535))));
    let _e542 = unnamed_1.reflectionMatrices[0i];
    let _e543 = start_1;
    origin_1 = (_e542 * vec4<f32>(_e543.x, _e543.y, _e543.z, 1f));
    let _e551 = unnamed_1.reflectionMatrices[0i];
    let _e552 = r_1;
    along = (_e551 * vec4<f32>(_e552.x, _e552.y, _e552.z, 0f));
    let _e559 = history[1u];
    if (_e559 < 0f) {
        local_30 = 0f;
    } else {
        let _e561 = gl_FragCoord_1;
        let _e564 = history[1u];
        local_30 = fract((52.982918f * fract(dot((_e561.xy + vec2((5.588238f * _e564))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e572 = local_30;
    early = _e572;
    last_2 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e573 = k_1;
        if (_e573 <= 64i) {
            let _e575 = k_1;
            let _e576 = steps;
            if (_e575 > _e576) {
                break;
            }
            let _e578 = k_1;
            let _e580 = early;
            let _e582 = steps;
            f_3 = ((f32(_e578) - _e580) / f32(_e582));
            let _e585 = reach_2;
            let _e586 = f_3;
            let _e588 = f_3;
            t_3 = ((_e585 * _e586) * _e588);
            let _e590 = origin_1;
            let _e591 = along;
            let _e592 = t_3;
            clip_1 = (_e590 + (_e591 * _e592));
            let _e596 = clip_1[3u];
            if (_e596 <= 0f) {
                break;
            }
            let _e598 = clip_1;
            let _e601 = clip_1[3u];
            ndc_4 = (_e598.xyz / vec3(_e601));
            let _e604 = ndc_4;
            let _e608 = any((abs(_e604.xy) > vec2<f32>(1f, 1f)));
            phi_5840_ = _e608;
            if !(_e608) {
                let _e611 = ndc_4[2u];
                phi_5840_ = (_e611 > 1f);
            }
            let _e614 = phi_5840_;
            if _e614 {
                break;
            }
            let _e615 = ndc_4;
            param_136 = _e615;
            let _e616 = historyUV_u0028_vf3_u003b((&param_136));
            let _e617 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e616, 0f);
            d_18 = _e617.x;
            let _e619 = d_18;
            let _e620 = (_e619 < 0.9999998f);
            phi_5861_ = _e620;
            if _e620 {
                let _e621 = d_18;
                let _e623 = ndc_4[2u];
                phi_5861_ = (_e621 < _e623);
            }
            let _e626 = phi_5861_;
            if _e626 {
                let _e629 = unnamed_1.reflectionMatrices[1i];
                let _e630 = ndc_4;
                let _e631 = _e630.xy;
                let _e632 = d_18;
                h_1 = (_e629 * vec4<f32>(_e631.x, _e631.y, _e632, 1f));
                let _e638 = unnamed.camera;
                let _e640 = start_1;
                let _e641 = r_1;
                let _e642 = t_3;
                let _e647 = unnamed.camera;
                let _e649 = h_1;
                let _e652 = h_1[3u];
                gap_3 = (distance(_e638.xyz, (_e640 + (_e641 * _e642))) - distance(_e647.xyz, (_e649.xyz / vec3(_e652))));
                let _e657 = gap_3;
                let _e658 = thickness;
                let _e659 = t_3;
                let _e660 = last_2;
                if (_e657 < (_e658 + (_e659 - _e660))) {
                    let _e664 = t_3;
                    found = _e664;
                    break;
                }
            }
            let _e665 = t_3;
            last_2 = _e665;
            continue;
        } else {
            break;
        }
        continuing {
            let _e666 = k_1;
            k_1 = (_e666 + 1i);
        }
    }
    let _e668 = found;
    if (_e668 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e670 = last_2;
    lo_3 = _e670;
    let _e671 = found;
    hi_3 = _e671;
    k_2 = 0i;
    loop {
        let _e672 = k_2;
        if (_e672 < 6i) {
            let _e674 = lo_3;
            let _e675 = hi_3;
            mid = (0.5f * (_e674 + _e675));
            let _e678 = origin_1;
            let _e679 = along;
            let _e680 = mid;
            clip_2 = (_e678 + (_e679 * _e680));
            let _e683 = clip_2;
            let _e686 = clip_2[3u];
            ndc_5 = (_e683.xyz / vec3(_e686));
            let _e689 = ndc_5;
            param_137 = _e689;
            let _e690 = historyUV_u0028_vf3_u003b((&param_137));
            let _e691 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e690, 0f);
            d_19 = _e691.x;
            let _e693 = d_19;
            let _e695 = ndc_5[2u];
            if (_e693 < _e695) {
                let _e697 = mid;
                hi_3 = _e697;
            } else {
                let _e698 = mid;
                lo_3 = _e698;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e699 = k_2;
            k_2 = (_e699 + 1i);
        }
    }
    let _e701 = origin_1;
    let _e702 = along;
    let _e703 = hi_3;
    clip_3 = (_e701 + (_e702 * _e703));
    let _e706 = clip_3;
    let _e709 = clip_3[3u];
    ndc_6 = (_e706.xyz / vec3(_e709));
    let _e712 = ndc_6;
    param_138 = _e712;
    let _e713 = historyUV_u0028_vf3_u003b((&param_138));
    uv_6 = _e713;
    let _e714 = uv_6;
    let _e715 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e714, 0f);
    d_20 = _e715.x;
    let _e717 = d_20;
    if (_e717 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e721 = unnamed_1.reflectionMatrices[1i];
    let _e722 = ndc_6;
    let _e723 = _e722.xy;
    let _e724 = d_20;
    h_2 = (_e721 * vec4<f32>(_e723.x, _e723.y, _e724, 1f));
    let _e729 = h_2;
    let _e732 = h_2[3u];
    hit_2 = (_e729.xyz / vec3(_e732));
    let _e737 = unnamed_1.reflectionMatrices[2i];
    let _e738 = hit_2;
    before = (_e737 * vec4<f32>(_e738.x, _e738.y, _e738.z, 1f));
    let _e745 = before[3u];
    if (_e745 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e747 = before;
    let _e750 = before[3u];
    previous_1 = (_e747.xyz / vec3(_e750));
    let _e753 = previous_1;
    if any((abs(_e753.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e758 = previous_1;
    param_139 = _e758;
    let _e759 = historyUV_u0028_vf3_u003b((&param_139));
    back = _e759;
    let _e760 = back;
    let _e761 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e760, 0f);
    pd = _e761.x;
    let _e763 = pd;
    if (_e763 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e767 = unnamed_1.reflectionMatrices[3i];
    let _e768 = previous_1;
    let _e769 = _e768.xy;
    let _e770 = pd;
    ph = (_e767 * vec4<f32>(_e769.x, _e769.y, _e770, 1f));
    let _e775 = thickness;
    let _e778 = unnamed.camera;
    let _e780 = hit_2;
    tolerance = max((0.5f * _e775), (0.02f * distance(_e778.xyz, _e780)));
    let _e784 = ph;
    let _e787 = ph[3u];
    let _e790 = hit_2;
    let _e792 = tolerance;
    if (distance((_e784.xyz / vec3(_e787)), _e790) > _e792) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e794 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e794));
    let _e797 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e797));
    let _e802 = back;
    let _e803 = size_4;
    let _e806 = limit_1;
    let _e808 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e802, (vec2(0.5f) / _e803), _e806), 0f);
    c_8 = _e808.xyz;
    let _e810 = (*roughness_2);
    let _e811 = (*roughness_2);
    let _e813 = hi_3;
    let _e816 = unnamed.camera;
    let _e818 = hit_2;
    spread = min((((_e810 * _e811) * _e813) / max(distance(_e816.xyz, _e818), 0.1f)), 0.05f);
    let _e823 = spread;
    let _e825 = size_4[1u];
    if ((_e823 * _e825) >= 1f) {
        let _e828 = spread;
        let _e830 = size_4[1u];
        let _e833 = size_4[0u];
        let _e835 = spread;
        o = vec2<f32>(((_e828 * _e830) / _e833), _e835);
        let _e837 = back;
        let _e838 = o;
        let _e840 = size_4;
        let _e843 = limit_1;
        let _e845 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e837 + _e838), (vec2(0.5f) / _e840), _e843), 0f);
        let _e847 = c_8;
        c_8 = (_e847 + _e845.xyz);
        let _e849 = back;
        let _e850 = o;
        let _e852 = size_4;
        let _e855 = limit_1;
        let _e857 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e849 - _e850), (vec2(0.5f) / _e852), _e855), 0f);
        let _e859 = c_8;
        c_8 = (_e859 + _e857.xyz);
        let _e861 = back;
        let _e863 = o[0u];
        let _e865 = o[1u];
        let _e869 = size_4;
        let _e872 = limit_1;
        let _e874 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e861 + vec2<f32>(_e863, -(_e865))), (vec2(0.5f) / _e869), _e872), 0f);
        let _e876 = c_8;
        c_8 = (_e876 + _e874.xyz);
        let _e878 = back;
        let _e880 = o[0u];
        let _e883 = o[1u];
        let _e886 = size_4;
        let _e889 = limit_1;
        let _e891 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e878 + vec2<f32>(-(_e880), _e883)), (vec2(0.5f) / _e886), _e889), 0f);
        let _e893 = c_8;
        c_8 = (_e893 + _e891.xyz);
        let _e895 = c_8;
        c_8 = (_e895 * 0.2f);
    }
    let _e898 = surfaceMode[1u];
    if (_e898 < 0.5f) {
        let _e900 = c_8;
        param_140 = _e900;
        let _e901 = srgbToLinear_u0028_vf3_u003b((&param_140));
        c_8 = _e901;
    }
    let _e904 = unnamed.sun[3u];
    let _e906 = c_8;
    c_8 = (_e906 / vec3(max(_e904, 0.000001f)));
    let _e909 = uv_6;
    let _e910 = uv_6;
    let _e914 = back;
    let _e915 = back;
    edge_2 = min(min(_e909, (vec2(1f) - _e910)), min(_e914, (vec2(1f) - _e915)));
    let _e920 = fade_1;
    let _e922 = edge_2[0u];
    let _e924 = edge_2[1u];
    confidence = (_e920 * smoothstep(0f, 0.06f, min(_e922, _e924)));
    let _e928 = hi_3;
    let _e929 = reach_2;
    let _e933 = confidence;
    confidence = (_e933 * (1f - smoothstep(0.75f, 1f, (_e928 / _e929))));
    let _e935 = c_8;
    let _e936 = max(_e935, vec3<f32>(0f, 0f, 0f));
    let _e937 = confidence;
    let _e939 = settings[0u];
    return vec4<f32>(_e936.x, _e936.y, _e936.z, (_e937 * _e939));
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

    let _e481 = unnamed_1.localLights[0i][1u];
    intensity = _e481;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e482 = (*n_13);
    param_141 = _e482;
    let _e483 = (*v_7);
    param_142 = _e483;
    let _e484 = (*roughness_3);
    param_143 = _e484;
    let _e485 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_141), (&param_142), (&param_143));
    traced = _e485;
    let _e486 = screenOcclusion_u0028_();
    let _e487 = (*ao_1);
    (*ao_1) = (_e487 * _e486);
    let _e489 = (*n_13);
    param_144 = _e489;
    let _e490 = (*v_7);
    param_145 = _e490;
    let _e491 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    baked = _e491;
    let _e492 = intensity;
    if (_e492 < 0f) {
        let _e494 = baked;
        let _e497 = baked[3u];
        let _e500 = (*base_2);
        let _e502 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e494.xyz, vec3(_e497)) * _e500) * (1f - _e502));
        let _e506 = traced[3u];
        if (_e506 > 0f) {
            let _e508 = (*n_13);
            let _e509 = (*v_7);
            nv = clamp(dot(_e508, _e509), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e512 = (*roughness_3);
            let _e513 = c0_;
            let _e515 = c1_;
            q_15 = ((_e513 * _e512) + _e515);
            let _e518 = q_15[0u];
            let _e520 = q_15[0u];
            let _e522 = nv;
            let _e527 = q_15[0u];
            let _e530 = q_15[1u];
            a004_ = ((min((_e518 * _e520), exp2((-9.28f * _e522))) * _e527) + _e530);
            let _e532 = a004_;
            let _e534 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e532) + _e534.zw);
            let _e537 = traced;
            let _e540 = traced[3u];
            let _e542 = (*base_2);
            let _e543 = (*metallic_1);
            let _e547 = ab[0u];
            let _e550 = ab[1u];
            let _e554 = (*ao_1);
            (*reflection_1) = (((_e537.xyz * _e540) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e542, vec3(_e543)) * _e547) + vec3(_e550))) * _e554);
        }
        let _e556 = ambient;
        let _e557 = (*ao_1);
        let _e559 = (*reflection_1);
        return ((_e556 * _e557) + _e559);
    }
    let _e564 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e564, 1f);
    let _e566 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e566));
    let _e569 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e569).x) / 6f);
    let _e577 = unnamed_1.bakedLight[3i][3u];
    if (_e577 > 0f) {
        let _e582 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e582;
        let _e583 = textureDimensions(environmentMapTexture, 0i);
        let _e586 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e583)) / vec2(_e586));
    }
    let _e589 = (*v_7);
    let _e591 = (*n_13);
    r_2 = reflect(-(_e589), _e591);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e596 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e596);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e598 = i_6;
        if (_e598 < 4i) {
            let _e600 = i_6;
            let _e601 = probes;
            let _e603 = rest;
            if ((_e600 >= _e601) || (_e603 <= 0f)) {
                break;
            }
            let _e606 = i_6;
            param_146 = _e606;
            let _e607 = world_1;
            param_147 = _e607;
            let _e608 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_146), (&param_147));
            let _e609 = rest;
            w = min(_e608, _e609);
            let _e611 = w;
            if (_e611 <= 0f) {
                continue;
            }
            let _e613 = w;
            let _e614 = i_6;
            let _e620 = unnamed_1.reflectionData[(5i + (2i * _e614))][3u];
            scale = (_e613 * _e620);
            let _e622 = scale;
            let _e623 = i_6;
            param_148 = _e623;
            let _e624 = world_1;
            param_149 = _e624;
            let _e625 = r_2;
            param_150 = _e625;
            let _e626 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_148), (&param_149), (&param_150));
            param_151 = _e626;
            let _e627 = pitch_3;
            param_152 = _e627;
            let _e628 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_151), (&param_152));
            let _e629 = i_6;
            param_153 = _e628;
            param_154 = f32((_e629 + 1i));
            let _e632 = (*roughness_3);
            param_155 = _e632;
            let _e633 = grid_2;
            param_156 = _e633;
            let _e634 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_153), (&param_154), (&param_155), (&param_156));
            let _e636 = prefiltered;
            prefiltered = (_e636 + (_e634 * _e622));
            let _e638 = scale;
            let _e639 = (*n_13);
            param_157 = _e639;
            let _e640 = pitch_3;
            param_158 = _e640;
            let _e641 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_157), (&param_158));
            let _e642 = i_6;
            param_159 = _e641;
            param_160 = f32((_e642 + 1i));
            let _e645 = grid_2;
            param_161 = _e645;
            let _e646 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_159), (&param_160), (&param_161));
            let _e648 = irradianceOverPi;
            irradianceOverPi = (_e648 + (_e646 * _e638));
            let _e650 = w;
            let _e651 = rest;
            rest = (_e651 - _e650);
            continue;
        } else {
            break;
        }
        continuing {
            let _e653 = i_6;
            i_6 = (_e653 + 1i);
        }
    }
    let _e655 = rest;
    if (_e655 > 0f) {
        let _e657 = rest;
        let _e658 = intensity;
        let _e660 = r_2;
        param_162 = _e660;
        let _e661 = pitch_3;
        param_163 = _e661;
        let _e662 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_162), (&param_163));
        param_164 = _e662;
        param_165 = 0f;
        let _e663 = (*roughness_3);
        param_166 = _e663;
        let _e664 = grid_2;
        param_167 = _e664;
        let _e665 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_164), (&param_165), (&param_166), (&param_167));
        let _e667 = prefiltered;
        prefiltered = (_e667 + (_e665 * (_e657 * _e658)));
        let _e669 = rest;
        let _e670 = intensity;
        let _e672 = (*n_13);
        param_168 = _e672;
        let _e673 = pitch_3;
        param_169 = _e673;
        let _e674 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_168), (&param_169));
        param_170 = _e674;
        param_171 = 0f;
        let _e675 = grid_2;
        param_172 = _e675;
        let _e676 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_170), (&param_171), (&param_172));
        let _e678 = irradianceOverPi;
        irradianceOverPi = (_e678 + (_e676 * (_e669 * _e670)));
    }
    let _e681 = baked[3u];
    if (_e681 > 0f) {
        let _e683 = baked;
        let _e686 = irradianceOverPi;
        dark = min(1f, (dot(_e683.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e686, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e691 = dark;
        let _e693 = baked[3u];
        let _e695 = prefiltered;
        prefiltered = (_e695 * mix(1f, _e691, _e693));
        let _e697 = irradianceOverPi;
        let _e698 = baked;
        let _e701 = baked[3u];
        irradianceOverPi = mix(_e697, _e698.xyz, vec3(_e701));
    }
    let _e704 = prefiltered;
    let _e705 = traced;
    let _e708 = traced[3u];
    prefiltered = mix(_e704, _e705.xyz, vec3(_e708));
    let _e711 = (*n_13);
    let _e712 = (*v_7);
    let _e715 = (*roughness_3);
    param_173 = vec2<f32>(clamp(dot(_e711, _e712), 0f, 1f), _e715);
    let _e717 = pitch_3;
    param_174 = _e717;
    let _e718 = innerTile_u0028_vf2_u003b_f1_u003b((&param_173), (&param_174));
    lut = _e718;
    let _e719 = lut;
    let _e721 = grid_2;
    let _e723 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e719 + vec2<f32>(0f, 7f)) / _e721), 0f);
    ab_1 = _e723.xy;
    let _e725 = (*base_2);
    let _e726 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e725, vec3(_e726));
    let _e729 = f0_;
    let _e731 = ab_1[0u];
    let _e734 = ab_1[1u];
    f_4 = ((_e729 * _e731) + vec3(_e734));
    let _e737 = (*ao_1);
    let _e738 = prefiltered;
    let _e740 = f_4;
    (*reflection_1) = ((_e738 * _e737) * _e740);
    let _e742 = (*reflection_1);
    let _e743 = (*ao_1);
    let _e744 = irradianceOverPi;
    let _e746 = (*base_2);
    let _e748 = (*metallic_1);
    let _e751 = f_4;
    return (_e742 + ((((_e744 * _e743) * _e746) * (1f - _e748)) * (vec3(1f) - _e751)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e418 = (*areaShare);
    (*areaShare) = clamp(_e418, 0.000001f, 0.9999f);
    let _e420 = (*upright);
    let _e421 = (*upright);
    let _e423 = (*areaShare);
    if ((_e420 * _e421) > _e423) {
        let _e425 = (*upright);
        return max(_e425, 0f);
    }
    let _e427 = (*upright);
    let _e428 = (*upright);
    areaSlope = sqrt(max((1f - (_e427 * _e428)), 0.000001f));
    let _e433 = (*areaShare);
    areaCot = sqrt(((1f / _e433) - 1f));
    let _e437 = areaCot;
    let _e439 = (*upright);
    let _e441 = areaSlope;
    areaCut = clamp(((-(_e437) * _e439) / _e441), -1f, 1f);
    let _e444 = areaSlope;
    let _e445 = areaCut;
    let _e446 = areaCut;
    areaChord = (_e444 * sqrt((1f - (_e445 * _e446))));
    let _e451 = (*upright);
    let _e452 = areaCut;
    let _e455 = areaCot;
    let _e456 = areaChord;
    let _e459 = (*areaShare);
    let _e461 = areaChord;
    let _e462 = areaCot;
    areaSum = ((((_e451 * acos(_e452)) - (_e455 * _e456)) * _e459) + atan2(_e461, _e462));
    let _e465 = areaSum;
    let _e466 = (*areaShare);
    return max(0f, (_e465 / (3.1415927f * _e466)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_4: ptr<function, vec3<f32>>, b_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_31: f32;

    let _e416 = (*a_4);
    let _e417 = (*b_2);
    areaPerp = cross(_e416, _e417);
    let _e419 = areaPerp;
    areaSine = length(_e419);
    let _e421 = areaPerp;
    let _e422 = areaSine;
    if (_e422 > 0.0001f) {
        let _e424 = areaSine;
        let _e425 = (*a_4);
        let _e426 = (*b_2);
        let _e429 = areaSine;
        local_31 = (atan2(_e424, dot(_e425, _e426)) / _e429);
    } else {
        local_31 = 1f;
    }
    let _e431 = local_31;
    return (_e421 * _e431);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_5: vec3<f32>;
    var b_3: vec3<f32>;
    var c_9: vec3<f32>;
    var d_21: vec3<f32>;
    var total_1: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var local_32: vec3<f32>;

    let _e428 = (*areaCenter);
    let _e429 = (*areaSide);
    let _e431 = (*areaRise);
    a_5 = normalize(((_e428 - _e429) - _e431));
    let _e434 = (*areaCenter);
    let _e435 = (*areaSide);
    let _e437 = (*areaRise);
    b_3 = normalize(((_e434 + _e435) - _e437));
    let _e440 = (*areaCenter);
    let _e441 = (*areaSide);
    let _e443 = (*areaRise);
    c_9 = normalize(((_e440 + _e441) + _e443));
    let _e446 = (*areaCenter);
    let _e447 = (*areaSide);
    let _e449 = (*areaRise);
    d_21 = normalize(((_e446 - _e447) + _e449));
    let _e452 = a_5;
    param_175 = _e452;
    let _e453 = b_3;
    param_176 = _e453;
    let _e454 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    let _e455 = b_3;
    param_177 = _e455;
    let _e456 = c_9;
    param_178 = _e456;
    let _e457 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    let _e459 = c_9;
    param_179 = _e459;
    let _e460 = d_21;
    param_180 = _e460;
    let _e461 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
    let _e463 = d_21;
    param_181 = _e463;
    let _e464 = a_5;
    param_182 = _e464;
    let _e465 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
    total_1 = ((((_e454 + _e457) + _e461) + _e465) * 0.5f);
    let _e468 = total_1;
    let _e469 = (*areaCenter);
    if (dot(_e468, _e469) < 0f) {
        let _e472 = total_1;
        local_32 = -(_e472);
    } else {
        let _e474 = total_1;
        local_32 = _e474;
    }
    let _e475 = local_32;
    return _e475;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_33: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l_3: vec3<f32>;
    var h_3: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var nl: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var a2_: f32;
    var f_5: f32;
    var smith: f32;
    var areaLobe: f32;
    var areaFilled: f32;
    var areaRough: f32;
    var areaAcross: vec3<f32>;
    var local_34: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_35: f32;
    var param_190: f32;
    var param_191: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e464 = (*v_8);
    let _e466 = (*n_14);
    areaMirror = reflect(-(_e464), _e466);
    let _e468 = areaMirror;
    let _e469 = (*areaFacing);
    slant_1 = dot(_e468, _e469);
    let _e471 = (*areaCenter_1);
    let _e472 = (*areaFacing);
    areaAhead = dot(_e471, _e472);
    let _e474 = slant_1;
    if (_e474 < -0.0001f) {
        let _e476 = areaAhead;
        let _e477 = slant_1;
        local_33 = (_e476 / _e477);
    } else {
        let _e479 = (*areaCenter_1);
        local_33 = (10000f * length(_e479));
    }
    let _e482 = local_33;
    reach_3 = _e482;
    let _e483 = areaMirror;
    let _e484 = reach_3;
    let _e486 = (*areaCenter_1);
    areaPoint = ((_e483 * _e484) - _e486);
    let _e488 = (*areaCenter_1);
    let _e489 = (*areaSide_1);
    let _e490 = areaPoint;
    let _e491 = (*areaSide_1);
    let _e493 = (*areaSide_1);
    let _e494 = (*areaSide_1);
    let _e500 = (*areaRise_1);
    let _e501 = areaPoint;
    let _e502 = (*areaRise_1);
    let _e504 = (*areaRise_1);
    let _e505 = (*areaRise_1);
    nearest_1 = ((_e488 + (_e489 * clamp((dot(_e490, _e491) / dot(_e493, _e494)), -1f, 1f))) + (_e500 * clamp((dot(_e501, _e502) / dot(_e504, _e505)), -1f, 1f)));
    let _e511 = nearest_1;
    l_3 = normalize(_e511);
    let _e513 = (*v_8);
    let _e514 = l_3;
    param_183 = (_e513 + _e514);
    let _e516 = (*n_14);
    param_184 = _e516;
    let _e517 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_183), (&param_184));
    h_3 = _e517;
    let _e518 = (*n_14);
    let _e519 = l_3;
    nl = clamp(dot(_e518, _e519), 0f, 1f);
    let _e522 = (*n_14);
    let _e523 = (*v_8);
    nv_1 = clamp(dot(_e522, _e523), 0f, 1f);
    let _e526 = (*n_14);
    let _e527 = h_3;
    nh = clamp(dot(_e526, _e527), 0f, 1f);
    let _e530 = (*v_8);
    let _e531 = h_3;
    vh = clamp(dot(_e530, _e531), 0f, 1f);
    let _e534 = (*roughness_4);
    let _e535 = (*roughness_4);
    let _e537 = (*roughness_4);
    let _e539 = (*roughness_4);
    a2_ = (((_e534 * _e535) * _e537) * _e539);
    let _e541 = nh;
    let _e542 = nh;
    let _e545 = a2_;
    let _e546 = nh;
    let _e548 = nh;
    f_5 = ((1f - (_e541 * _e542)) + ((_e545 * _e546) * _e548));
    let _e551 = nl;
    let _e552 = nv_1;
    let _e553 = nv_1;
    let _e555 = a2_;
    let _e558 = a2_;
    let _e562 = nv_1;
    let _e563 = nl;
    let _e564 = nl;
    let _e566 = a2_;
    let _e569 = a2_;
    smith = ((_e551 * sqrt((((_e552 * _e553) * (1f - _e555)) + _e558))) + (_e562 * sqrt((((_e563 * _e564) * (1f - _e566)) + _e569))));
    let _e574 = smith;
    if (_e574 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e576 = a2_;
    let _e577 = f_5;
    let _e579 = f_5;
    let _e582 = smith;
    let _e585 = nl;
    areaLobe = (((_e576 / ((3.1415927f * _e577) * _e579)) * (0.5f / _e582)) * _e585);
    let _e587 = areaLobe;
    let _e588 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e587 * _e588), 50f))));
    let _e594 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e594);
    let _e596 = areaRough;
    if (_e596 < 1f) {
        let _e598 = (*v_8);
        let _e599 = (*n_14);
        let _e602 = (*n_14)[0u];
        if (abs(_e602) < 0.9f) {
            let _e605 = (*n_14);
            local_34 = normalize(cross(_e605, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e608 = (*n_14);
            local_34 = normalize(cross(_e608, vec3<f32>(0f, 1f, 0f)));
        }
        param_185 = cross(_e598, _e599);
        let _e611 = local_34;
        param_186 = _e611;
        let _e612 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_185), (&param_186));
        areaAcross = _e612;
        let _e613 = (*roughness_4);
        let _e615 = (*roughness_4);
        areaWide = ((2f * _e613) * _e615);
        let _e617 = areaWide;
        let _e618 = nv_1;
        areaNarrow = (_e617 * max(_e618, 0.05f));
        let _e621 = areaAcross;
        let _e622 = areaWide;
        let _e624 = (_e621 / vec3(_e622));
        let _e625 = areaAcross;
        let _e626 = areaMirror;
        let _e628 = areaNarrow;
        let _e630 = (cross(_e625, _e626) / vec3(_e628));
        let _e631 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e624.x, _e624.y, _e624.z), vec3<f32>(_e630.x, _e630.y, _e630.z), vec3<f32>(_e631.x, _e631.y, _e631.z)));
        let _e646 = areaSqueeze;
        let _e647 = (*areaCenter_1);
        let _e649 = areaSqueeze;
        let _e650 = (*areaSide_1);
        let _e652 = areaSqueeze;
        let _e653 = (*areaRise_1);
        param_187 = (_e646 * _e647);
        param_188 = (_e649 * _e650);
        param_189 = (_e652 * _e653);
        let _e655 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_187), (&param_188), (&param_189));
        areaGathered = _e655;
        let _e656 = areaGathered;
        areaShare_1 = length(_e656);
        let _e658 = areaSqueeze;
        let _e659 = l_3;
        areaToward = (_e658 * _e659);
        let _e661 = areaToward;
        let _e662 = areaToward;
        areaSpread = dot(_e661, _e662);
        let _e665 = areaToward[2u];
        let _e667 = areaWide;
        let _e669 = areaNarrow;
        let _e671 = areaSpread;
        let _e673 = areaSpread;
        areaDensity = (max(_e665, 0f) / ((((3.1415927f * _e667) * _e669) * _e671) * _e673));
        let _e676 = areaShare_1;
        if (_e676 > 0.000000001f) {
            let _e678 = areaShare_1;
            let _e681 = areaGathered[2u];
            let _e682 = areaShare_1;
            let _e684 = areaShare_1;
            param_190 = (_e681 / _e682);
            param_191 = (_e684 / 3.1415927f);
            let _e686 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_190), (&param_191));
            let _e688 = areaLobe;
            let _e689 = areaDensity;
            local_35 = (((_e678 / 3.1415927f) * _e686) * min((_e688 / max(_e689, 0.000000001f)), 1.5f));
        } else {
            local_35 = 0f;
        }
        let _e694 = local_35;
        areaInLobe = _e694;
        let _e695 = areaInLobe;
        let _e696 = areaFilled;
        let _e697 = areaRough;
        areaFilled = mix(_e695, _e696, _e697);
    }
    let _e699 = vh;
    schlick = pow((1f - _e699), 5f);
    let _e702 = schlick;
    let _e706 = (*base_3);
    let _e707 = schlick;
    let _e710 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e702))), mix(_e706, vec3<f32>(1f, 1f, 1f), vec3(_e707)), vec3(_e710));
    let _e713 = areaFresnel;
    let _e714 = (*highlight);
    let _e715 = areaFilled;
    let _e718 = (*solidAngle);
    return (_e713 * (((_e714 * _e715) * 3.1415927f) / max(_e718, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e412 = (*index_2);
    let _e414 = (*index_2);
    let _e418 = textureLoad(localLightDataTexture, vec2<i32>((_e412 & 255i), (_e414 >> u32(8i))), 0i);
    return _e418;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_192: i32;
    var param_193: i32;
    var param_194: i32;
    var param_195: i32;

    let _e420 = unnamed_1.localLights[0i][0u];
    let _e423 = (*tile_1);
    at_5 = ((4i * i32(_e420)) + (4i * _e423));
    let _e426 = at_5;
    param_192 = _e426;
    let _e427 = lightTexel_u0028_i1_u003b((&param_192));
    let _e428 = at_5;
    param_193 = (_e428 + 1i);
    let _e430 = lightTexel_u0028_i1_u003b((&param_193));
    let _e431 = at_5;
    param_194 = (_e431 + 2i);
    let _e433 = lightTexel_u0028_i1_u003b((&param_194));
    let _e434 = at_5;
    param_195 = (_e434 + 3i);
    let _e436 = lightTexel_u0028_i1_u003b((&param_195));
    return mat4x4<f32>(vec4<f32>(_e427.x, _e427.y, _e427.z, _e427.w), vec4<f32>(_e430.x, _e430.y, _e430.z, _e430.w), vec4<f32>(_e433.x, _e433.y, _e433.z, _e433.w), vec4<f32>(_e436.x, _e436.y, _e436.z, _e436.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_36: i32;
    var param_198: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_199: i32;
    var p_13: vec3<f32>;
    var uv_7: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_6: vec2<f32>;
    var z_3: f32;
    var storedDepth: vec4<f32>;
    var lightEnters_2: bool;
    var m_1: mat4x4<f32>;
    var param_200: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_6: f32;
    var param_201: f32;
    var b_4: f32;
    var param_202: f32;
    var c_10: f32;
    var param_203: f32;
    var d_22: f32;
    var param_204: f32;
    var phi_3620_: bool;
    var phi_3631_: bool;

    let _e460 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e460));
    let _e464 = size_5[0u];
    tile_2 = vec2((_e464 / 6f));
    let _e467 = (*setting);
    slot = (i32(_e467) - 1i);
    let _e471 = size_5[1u];
    let _e473 = tile_2[1u];
    rows = i32(((_e471 / _e473) + 0.5f));
    let _e477 = (*distanceToLight);
    let _e480 = tile_2[0u];
    footprint = ((2f * _e477) / _e480);
    let _e482 = (*shadowSpread);
    let _e483 = footprint;
    footprint = (_e483 * _e482);
    let _e485 = surfaceNormal_1;
    param_196 = _e485;
    param_197 = vec3<f32>(0f, 1f, 0f);
    let _e486 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_196), (&param_197));
    normal = _e486;
    let _e487 = normal;
    let _e488 = (*l_4);
    nl_1 = dot(_e487, _e488);
    let _e490 = nl_1;
    if (_e490 < 0f) {
        let _e492 = normal;
        normal = -(_e492);
    }
    let _e494 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e494 > 1f));
    let _e497 = world_1;
    let _e498 = shadowOffset;
    let _e500 = footprint;
    let _e501 = normal;
    let _e502 = nl_1;
    let _e503 = nl_1;
    let _e509 = towardLight;
    let _e510 = (*l_4);
    receiver = ((_e497 + _e498) + (((_e501 * sqrt(max(0f, (1f - (_e502 * _e503))))) + (_e510 * _e509)) * _e500));
    let _e515 = (*spot);
    if _e515 {
        local_36 = 0i;
    } else {
        let _e516 = receiver;
        let _e517 = (*position);
        param_198 = (_e516 - _e517);
        let _e519 = pointFace_u0028_vf3_u003b((&param_198));
        local_36 = _e519;
    }
    let _e520 = local_36;
    face_3 = _e520;
    let _e521 = slot;
    let _e522 = rows;
    let _e524 = face_3;
    let _e526 = slot;
    let _e527 = rows;
    cell_2 = vec2<i32>(((_e521 / _e522) + _e524), (_e526 - (i32(floor((f32(_e526) / f32(_e527)))) * _e527)));
    let _e537 = cell_2[1u];
    let _e540 = cell_2[0u];
    param_199 = ((6i * _e537) + _e540);
    let _e542 = localShadowMatrix_u0028_i1_u003b((&param_199));
    let _e543 = receiver;
    clip_4 = (_e542 * vec4<f32>(_e543.x, _e543.y, _e543.z, 1f));
    let _e550 = clip_4[3u];
    if (_e550 <= 0f) {
        return 1f;
    }
    let _e552 = clip_4;
    let _e555 = clip_4[3u];
    p_13 = (_e552.xyz / vec3(_e555));
    let _e559 = p_13[2u];
    let _e560 = (_e559 < 0f);
    phi_3620_ = _e560;
    if !(_e560) {
        let _e563 = p_13[2u];
        phi_3620_ = (_e563 > 1f);
    }
    let _e566 = phi_3620_;
    phi_3631_ = _e566;
    if !(_e566) {
        let _e568 = p_13;
        phi_3631_ = any((abs(_e568.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e574 = phi_3631_;
    if _e574 {
        return 1f;
    }
    let _e575 = p_13;
    uv_7 = ((_e575.xy * 0.5f) + vec2(0.5f));
    let _e581 = uv_7[1u];
    uv_7[1u] = (1f - _e581);
    let _e584 = uv_7;
    let _e585 = tile_2;
    texel_2 = ((_e584 * _e585) - vec2(0.5f));
    let _e589 = texel_2;
    first_1 = (floor(_e589) + vec2(0.5f));
    let _e593 = tile_2;
    let _e594 = cell_2;
    origin_2 = (_e593 * vec2<f32>(_e594));
    let _e597 = origin_2;
    let _e598 = first_1;
    let _e599 = tile_2;
    let _e604 = size_5;
    lo_4 = ((_e597 + clamp(_e598, vec2<f32>(0.5f, 0.5f), (_e599 - vec2(0.5f)))) / _e604);
    let _e606 = origin_2;
    let _e607 = first_1;
    let _e610 = tile_2;
    let _e615 = size_5;
    hi_4 = ((_e606 + clamp((_e607 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e610 - vec2(0.5f)))) / _e615);
    let _e617 = texel_2;
    f_6 = fract(_e617);
    let _e620 = p_13[2u];
    z_3 = (_e620 - 0.0000005f);
    let _e622 = lo_4;
    let _e623 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e622, 0f);
    let _e626 = hi_4[0u];
    let _e628 = lo_4[1u];
    let _e630 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e626, _e628), 0f);
    let _e633 = lo_4[0u];
    let _e635 = hi_4[1u];
    let _e637 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e633, _e635), 0f);
    let _e639 = hi_4;
    let _e640 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e639, 0f);
    storedDepth = vec4<f32>(_e623.x, _e630.x, _e637.x, _e640.x);
    let _e643 = entersSurface_u0028_();
    lightEnters_2 = _e643;
    let _e644 = lightEnters_2;
    if _e644 {
        let _e646 = cell_2[1u];
        let _e649 = cell_2[0u];
        param_200 = ((6i * _e646) + _e649);
        let _e651 = localShadowMatrix_u0028_i1_u003b((&param_200));
        m_1 = _e651;
        let _e654 = m_1[0][2u];
        let _e657 = m_1[1][2u];
        let _e660 = m_1[2][2u];
        alongZ = vec3<f32>(_e654, _e657, _e660);
        let _e664 = m_1[0][3u];
        let _e667 = m_1[1][3u];
        let _e670 = m_1[2][3u];
        alongW = vec3<f32>(_e664, _e667, _e670);
        let _e672 = alongZ;
        let _e673 = alongW;
        let _e675 = alongW;
        let _e676 = alongW;
        slope_1 = (dot(_e672, _e673) / dot(_e675, _e676));
        let _e681 = m_1[3][2u];
        let _e682 = slope_1;
        let _e685 = m_1[3][3u];
        start_2 = (_e681 - (_e682 * _e685));
        let _e689 = clip_4[3u];
        let _e690 = start_2;
        let _e691 = storedDepth;
        let _e692 = slope_1;
        gap_4 = (vec4(_e689) - (vec4(_e690) / min((_e691 - vec4(_e692)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e701 = gap_4[0u];
        param_201 = _e701;
        let _e702 = pastOccluder_u0028_f1_u003b((&param_201));
        a_6 = _e702;
        let _e704 = gap_4[1u];
        param_202 = _e704;
        let _e705 = pastOccluder_u0028_f1_u003b((&param_202));
        b_4 = _e705;
        let _e707 = gap_4[2u];
        param_203 = _e707;
        let _e708 = pastOccluder_u0028_f1_u003b((&param_203));
        c_10 = _e708;
        let _e710 = gap_4[3u];
        param_204 = _e710;
        let _e711 = pastOccluder_u0028_f1_u003b((&param_204));
        d_22 = _e711;
    } else {
        let _e712 = z_3;
        let _e714 = storedDepth[0u];
        a_6 = step(_e712, _e714);
        let _e716 = z_3;
        let _e718 = storedDepth[1u];
        b_4 = step(_e716, _e718);
        let _e720 = z_3;
        let _e722 = storedDepth[2u];
        c_10 = step(_e720, _e722);
        let _e724 = z_3;
        let _e726 = storedDepth[3u];
        d_22 = step(_e724, _e726);
    }
    let _e728 = a_6;
    let _e729 = b_4;
    let _e731 = f_6[0u];
    let _e733 = c_10;
    let _e734 = d_22;
    let _e736 = f_6[0u];
    let _e739 = f_6[1u];
    let _e741 = (*setting);
    return mix(mix(mix(_e728, _e729, _e731), mix(_e733, _e734, _e736), _e739), 1f, fract(_e741));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_7: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_37: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e435 = (*v_9);
    let _e436 = (*l_5);
    param_205 = (_e435 + _e436);
    let _e438 = (*n_15);
    param_206 = _e438;
    let _e439 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_205), (&param_206));
    h_4 = _e439;
    let _e440 = (*n_15);
    let _e441 = (*l_5);
    nl_2 = clamp(dot(_e440, _e441), 0f, 1f);
    let _e444 = (*n_15);
    let _e445 = (*v_9);
    nv_2 = clamp(dot(_e444, _e445), 0f, 1f);
    let _e448 = (*n_15);
    let _e449 = h_4;
    nh_1 = clamp(dot(_e448, _e449), 0f, 1f);
    let _e452 = (*v_9);
    let _e453 = h_4;
    vh_1 = clamp(dot(_e452, _e453), 0f, 1f);
    let _e456 = (*roughness_5);
    let _e457 = (*roughness_5);
    alpha = (_e456 * _e457);
    let _e459 = alpha;
    let _e460 = alpha;
    a2_1 = (_e459 * _e460);
    let _e462 = nh_1;
    let _e463 = nh_1;
    let _e466 = a2_1;
    let _e467 = nh_1;
    let _e469 = nh_1;
    f_7 = ((1f - (_e462 * _e463)) + ((_e466 * _e467) * _e469));
    let _e472 = a2_1;
    let _e473 = f_7;
    let _e475 = f_7;
    distribution = (_e472 / ((3.1415927f * _e473) * _e475));
    let _e478 = nl_2;
    let _e479 = nv_2;
    let _e480 = nv_2;
    let _e482 = a2_1;
    let _e485 = a2_1;
    let _e489 = nv_2;
    let _e490 = nl_2;
    let _e491 = nl_2;
    let _e493 = a2_1;
    let _e496 = a2_1;
    smith_1 = ((_e478 * sqrt((((_e479 * _e480) * (1f - _e482)) + _e485))) + (_e489 * sqrt((((_e490 * _e491) * (1f - _e493)) + _e496))));
    let _e501 = smith_1;
    if (_e501 > 0f) {
        let _e503 = (*highlight_1);
        let _e504 = distribution;
        let _e506 = smith_1;
        local_37 = ((_e503 * _e504) * (0.5f / _e506));
    } else {
        local_37 = 0f;
    }
    let _e509 = local_37;
    specular = _e509;
    let _e510 = vh_1;
    schlick_1 = pow((1f - _e510), 5f);
    let _e513 = (*base_4);
    let _e516 = specular;
    let _e518 = schlick_1;
    dielectric = mix((_e513 / vec3(3.1415927f)), vec3(_e516), vec3((0.04f + (0.96f * _e518))));
    let _e523 = (*base_4);
    let _e524 = schlick_1;
    let _e527 = specular;
    metal = (mix(_e523, vec3<f32>(1f, 1f, 1f), vec3(_e524)) * _e527);
    let _e529 = nl_2;
    let _e531 = dielectric;
    let _e532 = metal;
    let _e533 = (*metallic_3);
    return (mix(_e531, _e532, vec3(_e533)) * (3.1415927f * _e529));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e415 = (*scatter)[0u];
    let _e417 = (*scatter)[1u];
    let _e419 = (*scatter)[2u];
    mostScatter = max(_e415, max(_e417, _e419));
    let _e422 = (*shadow_1);
    let _e425 = mostScatter;
    let _e426 = (*scatter);
    return pow(vec3(max(_e422, 0.00001f)), clamp((vec3(_e425) / max(_e426, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_209: vec3<f32>;
    var param_210: f32;
    var param_211: f32;
    var param_212: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;

    let _e433 = (*v_10);
    let _e434 = (*l_6);
    param_207 = (_e433 + _e434);
    let _e436 = (*n_16);
    param_208 = _e436;
    let _e437 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_207), (&param_208));
    h_5 = _e437;
    let _e438 = (*n_16);
    let _e439 = (*l_6);
    let _e442 = (*smoothNormal);
    let _e443 = (*l_6);
    let _e446 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e438, _e439)), vec3(dot(_e442, _e443)), min((_e446 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e450 = facing_1;
    let _e451 = (*scatter_1);
    let _e453 = (*scatter_1);
    wrapLight = clamp(((_e450 + _e451) / (vec3(1f) + _e453)), vec3(0f), vec3(1f));
    let _e460 = wrapLight;
    let _e462 = (*scatter_1);
    let _e466 = (*scatter_1);
    let _e470 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e460, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e462)) * (vec3(2f) + _e466)) / (vec3(2f) + (_e470 * 2f)));
    let _e475 = (*v_10);
    let _e476 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e475, _e476), 0f, 1f)), 5f)));
    let _e483 = (*base_5);
    let _e484 = fresnel;
    let _e487 = wrapDiffuse;
    param_209 = vec3<f32>(0f, 0f, 0f);
    param_210 = 0f;
    let _e489 = (*roughness_6);
    param_211 = _e489;
    let _e490 = (*highlight_2);
    param_212 = _e490;
    let _e491 = (*n_16);
    param_213 = _e491;
    let _e492 = (*v_10);
    param_214 = _e492;
    let _e493 = (*l_6);
    param_215 = _e493;
    let _e494 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_209), (&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215));
    return (((_e483 * (1f - _e484)) * _e487) + _e494);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e413 = (*width_1);
    let _e415 = (*offset_13);
    let _e417 = (*offset_13);
    let _e419 = (*width_1);
    let _e420 = (*width_1);
    return ((0.3989423f / _e413) * exp((((-0.5f * _e415) * _e417) / (_e419 * _e420))));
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
    var param_216: f32;
    var param_217: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_218: f32;
    var param_219: f32;
    var edge_3: f32;
    var param_220: f32;
    var param_221: f32;
    var facing_2: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e447 = (*t_4);
    let _e448 = (*l_7);
    sinL = clamp(dot(_e447, _e448), -1f, 1f);
    let _e451 = (*t_4);
    let _e452 = (*v_11);
    sinV = clamp(dot(_e451, _e452), -1f, 1f);
    let _e455 = sinV;
    let _e457 = sinL;
    cosD = cos((0.5f * abs((asin(_e455) - asin(_e457)))));
    let _e463 = (*l_7);
    let _e464 = sinL;
    let _e465 = (*t_4);
    lAcross = (_e463 - (_e465 * _e464));
    let _e468 = (*v_11);
    let _e469 = sinV;
    let _e470 = (*t_4);
    vAcross = (_e468 - (_e470 * _e469));
    let _e473 = lAcross;
    let _e474 = vAcross;
    let _e476 = lAcross;
    let _e477 = lAcross;
    let _e479 = vAcross;
    let _e480 = vAcross;
    cosPhi = (dot(_e473, _e474) * inverseSqrt(((dot(_e476, _e477) * dot(_e479, _e480)) + 0.000001f)));
    let _e486 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e486)), 0f, 1f));
    let _e491 = (*roughness_7);
    let _e492 = (*roughness_7);
    width_2 = max((_e491 * _e492), 0.03f);
    let _e497 = unnamed.drawFiber[1u];
    scaleLean = _e497;
    let _e498 = sinL;
    let _e499 = sinV;
    sinSum = (_e498 + _e499);
    let _e501 = (*v_11);
    let _e502 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e501, _e502))), 0f, 1f))), 5f);
    let _e510 = (*base_6);
    hairPigment = clamp(_e510, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e512 = (*highlight_3);
    let _e513 = sinSum;
    let _e514 = scaleLean;
    let _e517 = width_2;
    param_216 = _e517;
    param_217 = (_e513 + (2f * _e514));
    let _e518 = strandLobe_u0028_f1_u003b_f1_u003b((&param_216), (&param_217));
    let _e521 = cosHalf;
    let _e523 = grazeWeight;
    light_7 = vec3(((((_e512 * _e518) * 0.25f) * _e521) * (0.0465f + (0.9535f * _e523))));
    let _e528 = cosD;
    let _e530 = cosD;
    bentIndex = ((1.19f / _e528) + (0.36f * _e530));
    let _e533 = cosPhi;
    let _e536 = bentIndex;
    let _e539 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e533)) / _e536)) * _e539);
    let _e541 = cosD;
    let _e542 = h_6;
    let _e543 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e541 * sqrt(clamp((1f - (_e542 * _e543)), 0f, 1f)))), 5f))));
    let _e554 = hairPigment;
    let _e555 = h_6;
    let _e556 = h_6;
    let _e558 = bentIndex;
    let _e559 = bentIndex;
    let _e566 = cosD;
    passOnce = pow(_e554, vec3(((0.5f * sqrt(clamp((1f - ((_e555 * _e556) / (_e558 * _e559))), 0f, 1f))) / _e566)));
    let _e572 = unnamed.drawFiber[0u];
    let _e573 = width_2;
    let _e575 = sinSum;
    let _e576 = scaleLean;
    param_218 = (0.5f * _e573);
    param_219 = (_e575 - _e576);
    let _e578 = strandLobe_u0028_f1_u003b_f1_u003b((&param_218), (&param_219));
    let _e580 = cosPhi;
    let _e585 = passIn;
    let _e587 = passIn;
    let _e589 = passOnce;
    let _e591 = light_7;
    light_7 = (_e591 + (_e589 * ((((_e572 * _e578) * exp(((-3.65f * _e580) - 3.98f))) * _e585) * _e587)));
    let _e593 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e593)), 5f))));
    let _e600 = (*highlight_3);
    let _e601 = width_2;
    let _e603 = sinSum;
    let _e604 = scaleLean;
    param_220 = (2f * _e601);
    param_221 = (_e603 - (4f * _e604));
    let _e607 = strandLobe_u0028_f1_u003b_f1_u003b((&param_220), (&param_221));
    let _e609 = cosPhi;
    let _e614 = edge_3;
    let _e616 = edge_3;
    let _e618 = edge_3;
    let _e621 = hairPigment;
    let _e622 = cosD;
    let _e627 = light_7;
    light_7 = (_e627 + (pow(_e621, vec3((0.8f / _e622))) * (((((_e600 * _e607) * exp(((17f * _e609) - 16.78f))) * _e614) * _e616) * (1f - _e618))));
    let _e629 = vAcross;
    param_222 = _e629;
    let _e630 = (*v_11);
    param_223 = _e630;
    let _e631 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_222), (&param_223));
    facing_2 = _e631;
    let _e632 = facing_2;
    let _e633 = (*l_7);
    wrapLight_1 = clamp(((dot(_e632, _e633) + 1f) * 0.25f), 0f, 1f);
    let _e638 = hairPigment;
    pigmentLuma = max(dot(_e638, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e641 = hairPigment;
    let _e643 = wrapLight_1;
    let _e647 = hairPigment;
    let _e648 = pigmentLuma;
    let _e651 = (*shadow_2);
    let _e656 = light_7;
    light_7 = (_e656 + (((sqrt(_e641) * _e643) / vec3(3.1415927f)) * pow((_e647 / vec3(_e648)), vec3((1f - _e651)))));
    let _e658 = light_7;
    return (max(_e658, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_224: vec2<f32>;
    var center_2: vec2<f32>;
    var param_225: vec2<f32>;
    var age: f32;
    var d_23: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_38: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e427 = layer_6;
        if (_e427 < 2i) {
            let _e429 = (*xz_1);
            let _e431 = layer_6;
            let _e434 = layer_6;
            p_14 = ((_e429 * 3.1f) + vec2<f32>((f32(_e431) * 17.3f), (f32(_e434) * 7.9f)));
            let _e439 = p_14;
            cell_3 = floor(_e439);
            let _e441 = cell_3;
            let _e442 = layer_6;
            param_224 = (_e441 + vec2((f32(_e442) * 31f)));
            let _e447 = hash21_u0028_vf2_u003b((&param_224));
            seed = _e447;
            let _e448 = cell_3;
            let _e451 = seed;
            let _e452 = cell_3;
            param_225 = (_e452 + vec2(5.7f));
            let _e455 = hash21_u0028_vf2_u003b((&param_225));
            center_2 = ((_e448 + vec2(0.25f)) + (vec2<f32>(_e451, _e455) * 0.5f));
            let _e459 = (*time_2);
            let _e461 = seed;
            age = fract(((_e459 * 1.1f) + (_e461 * 7.3f)));
            let _e465 = p_14;
            let _e466 = center_2;
            d_23 = (_e465 - _e466);
            let _e468 = d_23;
            r_3 = length(_e468);
            let _e470 = r_3;
            let _e471 = age;
            ring = (_e470 - (_e471 * 0.45f));
            let _e474 = ring;
            let _e477 = ring;
            let _e479 = ring;
            let _e484 = age;
            wave = ((sin((_e474 * 42f)) * exp(((-(_e477) * _e479) * 160f))) * (1f - _e484));
            let _e487 = r_3;
            if (_e487 > 0.0001f) {
                let _e489 = d_23;
                let _e490 = r_3;
                let _e493 = wave;
                local_38 = ((_e489 / vec2(_e490)) * _e493);
            } else {
                local_38 = vec2<f32>(0f, 0f);
            }
            let _e495 = local_38;
            let _e496 = slope_2;
            slope_2 = (_e496 + _e495);
            continue;
        } else {
            break;
        }
        continuing {
            let _e498 = layer_6;
            layer_6 = (_e498 + 1i);
        }
    }
    let _e500 = slope_2;
    return (_e500 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_226: vec3<f32>;
    var cover_3: f32;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: i32;
    var wet: f32;
    var snow: f32;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_233: vec2<f32>;
    var param_234: vec2<f32>;
    var param_235: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_39: vec2<f32>;
    var param_236: vec2<f32>;
    var param_237: f32;
    var level: f32;
    var lying: f32;
    var param_238: vec2<f32>;

    let _e445 = world_1;
    param_226 = _e445;
    let _e446 = shelterCover_u0028_vf3_u003b((&param_226));
    boxes = _e446;
    let _e447 = boxes;
    let _e448 = world_1;
    param_227 = _e448;
    let _e449 = (*geometric);
    param_228 = _e449;
    param_229 = 0i;
    let _e450 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_227), (&param_228), (&param_229));
    cover_3 = max(_e447, _e450);
    let _e455 = unnamed_1.weatherData[0i][0u];
    let _e459 = unnamed_1.weatherData[1i][0u];
    let _e460 = cover_3;
    wet = mix(_e455, _e459, _e460);
    snow = 0f;
    let _e465 = unnamed_1.weatherData[0i][2u];
    let _e469 = unnamed_1.weatherData[1i][1u];
    if ((_e465 + _e469) > 0f) {
        let _e475 = unnamed_1.weatherData[0i][2u];
        let _e479 = unnamed_1.weatherData[1i][1u];
        let _e480 = boxes;
        let _e481 = world_1;
        param_230 = _e481;
        let _e482 = (*geometric);
        param_231 = _e482;
        param_232 = 1i;
        let _e483 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_230), (&param_231), (&param_232));
        snow = mix(_e475, _e479, max(_e480, _e483));
    }
    let _e489 = unnamed_1.weatherData[0i][1u];
    let _e490 = cover_3;
    puddles = (_e489 * (1f - _e490));
    let _e496 = unnamed_1.weatherData[20i][3u];
    let _e497 = cover_3;
    rings = (_e496 * (1f - _e497));
    let _e501 = (*geometric)[1u];
    up_1 = clamp(_e501, 0f, 1f);
    let _e503 = world_1;
    let _e508 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e503.xz / vec2(max(_e508, 0.001f)));
    let _e512 = xz_2;
    param_233 = _e512;
    let _e513 = noise2_u0028_vf2_u003b((&param_233));
    let _e515 = xz_2;
    param_234 = ((_e515 * 2.7f) + vec2(3.1f));
    let _e519 = noise2_u0028_vf2_u003b((&param_234));
    let _e522 = xz_2;
    param_235 = ((_e522 * 7.3f) + vec2(1.7f));
    let _e526 = noise2_u0028_vf2_u003b((&param_235));
    pattern = (((0.62f * _e513) + (0.26f * _e519)) + (0.12f * _e526));
    let _e529 = wet;
    if (_e529 > 0f) {
        let _e531 = wet;
        let _e532 = up_1;
        let _e536 = pattern;
        w_1 = ((_e531 * (0.45f + (0.55f * _e532))) * (0.85f + (0.3f * _e536)));
        let _e540 = w_1;
        w_1 = clamp(_e540, 0f, 1f);
        let _e542 = w_1;
        let _e544 = (*metallic_4);
        let _e548 = (*base_7);
        (*base_7) = (_e548 * (1f - ((0.5f * _e542) * (1f - _e544))));
        let _e550 = (*roughness_8);
        let _e551 = (*roughness_8);
        let _e553 = w_1;
        (*roughness_8) = mix(_e550, min(_e551, 0.12f), _e553);
    }
    let _e555 = puddles;
    let _e557 = up_1;
    if ((_e555 > 0f) && (_e557 > 0.9f)) {
        let _e560 = puddles;
        let _e563 = puddles;
        let _e566 = pattern;
        let _e569 = up_1;
        water = (smoothstep(((1f - _e560) - 0.04f), ((1f - _e563) + 0.04f), (1f - _e566)) * smoothstep(0.9f, 0.97f, _e569));
        let _e572 = water;
        let _e574 = (*metallic_4);
        let _e578 = (*base_7);
        (*base_7) = (_e578 * (1f - ((0.35f * _e572) * (1f - _e574))));
        let _e580 = (*metallic_4);
        let _e581 = water;
        (*metallic_4) = mix(_e580, 0f, _e581);
        let _e583 = (*roughness_8);
        let _e584 = water;
        (*roughness_8) = mix(_e583, 0.02f, _e584);
        let _e586 = (*ao_2);
        let _e587 = water;
        (*ao_2) = mix(_e586, 1f, _e587);
        let _e589 = rings;
        if (_e589 > 0f) {
            let _e591 = rings;
            let _e592 = world_1;
            param_236 = _e592.xz;
            let _e596 = unnamed.camera[3u];
            param_237 = _e596;
            let _e597 = ripples_u0028_vf2_u003b_f1_u003b((&param_236), (&param_237));
            local_39 = (_e597 * _e591);
        } else {
            local_39 = vec2<f32>(0f, 0f);
        }
        let _e599 = local_39;
        slope_3 = _e599;
        let _e600 = (*n_17);
        let _e602 = slope_3[0u];
        let _e605 = slope_3[1u];
        let _e609 = water;
        (*n_17) = normalize(mix(_e600, normalize(vec3<f32>(-(_e602), 1f, -(_e605))), vec3(_e609)));
    }
    let _e613 = snow;
    if (_e613 > 0f) {
        let _e615 = up_1;
        level = smoothstep(0.35f, 0.8f, _e615);
        let _e617 = level;
        let _e618 = snow;
        let _e621 = snow;
        let _e624 = pattern;
        let _e627 = world_1;
        param_238 = (_e627.xz * 9.1f);
        let _e630 = noise2_u0028_vf2_u003b((&param_238));
        lying = (_e617 * smoothstep(((1f - _e618) - 0.1f), ((1f - _e621) + 0.1f), ((1f - (0.5f * _e624)) - (0.5f * _e630))));
        let _e635 = lying;
        snowCover = _e635;
        let _e636 = (*base_7);
        let _e637 = lying;
        (*base_7) = mix(_e636, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e637));
        let _e640 = (*metallic_4);
        let _e641 = lying;
        (*metallic_4) = mix(_e640, 0f, _e641);
        let _e643 = (*roughness_8);
        let _e644 = lying;
        (*roughness_8) = mix(_e643, 0.7f, _e644);
        let _e646 = (*ao_2);
        let _e647 = lying;
        (*ao_2) = mix(_e646, 1f, _e647);
        let _e649 = (*n_17);
        let _e650 = (*geometric);
        let _e651 = lying;
        (*n_17) = normalize(mix(_e649, _e650, vec3(_e651)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;

    let _e418 = coord_1;
    let _e419 = dpdx(_e418);
    uvX = _e419;
    let _e420 = coord_1;
    let _e421 = dpdy(_e420);
    uvY = _e421;
    let _e423 = uvX[0u];
    let _e425 = uvY[1u];
    let _e428 = uvX[1u];
    let _e430 = uvY[0u];
    det_1 = ((_e423 * _e425) - (_e428 * _e430));
    let _e433 = (*dpdy_4);
    let _e435 = uvX[0u];
    let _e437 = (*dpdx_4);
    let _e439 = uvY[0u];
    let _e442 = det_1;
    param_239 = (((_e433 * _e435) - (_e437 * _e439)) * select(1f, -1f, (_e442 < 0f)));
    param_240 = vec3<f32>(0f, 1f, 0f);
    let _e446 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_239), (&param_240));
    return _e446;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_18: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_40: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;

    let _e426 = world_1;
    let _e427 = dpdx(_e426);
    dx = _e427;
    let _e428 = world_1;
    let _e429 = dpdy(_e428);
    dy = _e429;
    let _e430 = coord_1;
    let _e431 = dpdx(_e430);
    uvX_1 = _e431;
    let _e432 = coord_1;
    let _e433 = dpdy(_e432);
    uvY_1 = _e433;
    let _e435 = uvX_1[0u];
    let _e437 = uvY_1[1u];
    let _e440 = uvX_1[1u];
    let _e442 = uvY_1[0u];
    det_2 = ((_e435 * _e437) - (_e440 * _e442));
    let _e445 = det_2;
    let _e446 = det_2;
    let _e448 = uvX_1;
    let _e449 = uvX_1;
    let _e452 = uvY_1;
    let _e453 = uvY_1;
    if ((_e445 * _e446) <= ((0.0000000001f * dot(_e448, _e449)) * dot(_e452, _e453))) {
        let _e457 = (*n_18);
        return _e457;
    }
    let _e458 = dx;
    let _e460 = uvY_1[1u];
    let _e462 = dy;
    let _e464 = uvX_1[1u];
    let _e467 = det_2;
    du = (((_e458 * _e460) - (_e462 * _e464)) * sign(_e467));
    let _e470 = dy;
    let _e472 = uvX_1[0u];
    let _e474 = dx;
    let _e476 = uvY_1[0u];
    let _e479 = det_2;
    dv = (((_e470 * _e472) - (_e474 * _e476)) * sign(_e479));
    let _e482 = du;
    let _e483 = (*n_18);
    let _e484 = (*n_18);
    let _e485 = du;
    tangent = (_e482 - (_e483 * dot(_e484, _e485)));
    let _e489 = tangent;
    let _e490 = tangent;
    let _e492 = du;
    let _e493 = du;
    if (dot(_e489, _e490) <= (0.0000000001f * dot(_e492, _e493))) {
        let _e497 = (*n_18);
        return _e497;
    }
    let _e498 = tangent;
    tangent = normalize(_e498);
    let _e500 = (*n_18);
    let _e501 = tangent;
    bitangent = cross(_e500, _e501);
    let _e503 = bitangent;
    let _e504 = dv;
    handedness = dot(_e503, _e504);
    let _e506 = handedness;
    let _e507 = handedness;
    let _e509 = dv;
    let _e510 = dv;
    if ((_e506 * _e507) <= (0.0000000001f * dot(_e509, _e510))) {
        let _e514 = (*n_18);
        return _e514;
    }
    let _e515 = (*sampleRGB);
    local_40 = ((_e515 * 2f) - vec3(1f));
    let _e521 = unnamed.emissionNormal[3u];
    let _e522 = local_40;
    let _e524 = (_e522.xy * _e521);
    local_40[0u] = _e524.x;
    local_40[1u] = _e524.y;
    let _e529 = tangent;
    let _e531 = local_40[0u];
    let _e533 = bitangent;
    let _e534 = handedness;
    let _e538 = local_40[1u];
    let _e541 = (*n_18);
    let _e543 = local_40[2u];
    param_241 = (((_e529 * _e531) + ((_e533 * sign(_e534)) * _e538)) + (_e541 * _e543));
    let _e546 = (*n_18);
    param_242 = _e546;
    let _e547 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    return _e547;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_19: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_8: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_41: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: f32;
    var param_257: f32;
    var param_258: f32;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var l_8: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var local_42: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var local_43: f32;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec2<f32>;
    var param_277: f32;
    var param_278: vec3<f32>;
    var param_279: f32;
    var param_280: f32;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: f32;
    var param_285: vec3<f32>;
    var param_286: f32;
    var param_287: f32;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: f32;
    var param_297: f32;
    var param_298: f32;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_44: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_302: i32;
    var entry: vec2<f32>;
    var local_45: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_303: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_304: i32;
    var intensity_1: vec4<f32>;
    var param_305: i32;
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
    var param_306: i32;
    var param_307: i32;
    var param_308: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_309: i32;
    var settings_1: vec4<f32>;
    var param_310: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_311: f32;
    var param_312: bool;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: f32;
    var param_316: f32;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_320: f32;
    var param_321: f32;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: f32;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: f32;
    var param_335: f32;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: f32;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: vec3<f32>;
    var param_348: f32;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: f32;
    var param_352: f32;
    var param_353: f32;
    var param_354: vec3<f32>;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_46: f32;
    var reflection_2: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: f32;
    var param_359: f32;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: f32;
    var param_366: f32;
    var param_367: f32;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: f32;
    var param_373: f32;
    var param_374: vec3<f32>;
    var view_1: i32;
    var param_375: i32;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: f32;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: f32;
    var radiance: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var phi_7512_: bool;
    var phi_7568_: bool;
    var phi_7673_: bool;
    var phi_7681_: bool;
    var phi_7693_: bool;
    var phi_7708_: bool;

    let _e641 = unnamed.baseFactor;
    let _e642 = albedo_1;
    base_8 = (_e641 * _e642);
    let _e645 = unnamed.emissionNormal;
    emission = _e645.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e647 = surfaceNormal_1;
    param_243 = _e647;
    param_244 = vec3<f32>(0f, 1f, 0f);
    let _e648 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
    n_19 = _e648;
    let _e649 = world_1;
    let _e650 = dpdx(_e649);
    dpdx_5 = _e650;
    let _e651 = world_1;
    let _e652 = dpdy(_e651);
    dpdy_5 = _e652;
    let _e654 = gl_FragCoord_1[2u];
    let _e655 = dpdx(_e654);
    let _e657 = gl_FragCoord_1[2u];
    let _e658 = dpdy(_e657);
    depthSlope_2 = vec2<f32>(_e655, _e658);
    let _e661 = metalRoughOcclusion[3u];
    if (_e661 > 0.5f) {
        let _e663 = mapRegion;
        tile_3 = (_e663.zw * 0.5f);
        let _e666 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e666)));
        let _e671 = mapRegion;
        let _e673 = coord_1;
        let _e674 = tile_3;
        let _e676 = edge_4;
        let _e677 = edge_4;
        let _e678 = tile_3;
        let _e679 = edge_4;
        uv_8 = (_e671.xy + clamp((_e673 * _e674), _e676, max(_e677, (_e678 - _e679))));
        let _e684 = uv_8;
        let _e685 = textureSample(atlasTexture, atlasSampler, _e684);
        colorMap = _e685;
        let _e686 = colorMap;
        param_245 = _e686.xyz;
        let _e688 = srgbToLinear_u0028_vf3_u003b((&param_245));
        let _e690 = colorMap[3u];
        let _e695 = base_8;
        base_8 = (_e695 * vec4<f32>(_e688.x, _e688.y, _e688.z, _e690));
        let _e697 = uv_8;
        let _e699 = tile_3[0u];
        let _e702 = textureSample(atlasTexture, atlasSampler, (_e697 + vec2<f32>(_e699, 0f)));
        let _e703 = n_19;
        param_246 = _e703;
        param_247 = _e702.xyz;
        let _e705 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
        n_19 = _e705;
        let _e706 = uv_8;
        let _e708 = tile_3[1u];
        let _e711 = textureSample(atlasTexture, atlasSampler, (_e706 + vec2<f32>(0f, _e708)));
        orm = _e711.xyz;
        let _e713 = uv_8;
        let _e714 = tile_3;
        let _e716 = textureSample(atlasTexture, atlasSampler, (_e713 + _e714));
        param_248 = _e716.xyz;
        let _e718 = srgbToLinear_u0028_vf3_u003b((&param_248));
        let _e719 = emission;
        emission = (_e719 * _e718);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e723 = unnamed.drawFiber[3u];
    isStrand = (_e723 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e725 = isStrand;
    if _e725 {
        let _e728 = unnamed.drawFiber[3u];
        if (_e728 > 1.5f) {
            let _e730 = surfaceNormal_1;
            param_249 = _e730;
            param_250 = vec3<f32>(0f, 1f, 0f);
            let _e731 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_249), (&param_250));
            local_41 = _e731;
        } else {
            let _e732 = dpdx_5;
            param_251 = _e732;
            let _e733 = dpdy_5;
            param_252 = _e733;
            let _e734 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_41 = _e734;
        }
        let _e735 = local_41;
        strand = _e735;
    }
    let _e737 = unnamed.drawScatter;
    scatter_2 = _e737.xyz;
    let _e740 = metalRoughOcclusion[0u];
    let _e742 = orm[2u];
    metallic_5 = clamp((_e740 * _e742), 0f, 1f);
    let _e746 = metalRoughOcclusion[1u];
    let _e748 = orm[1u];
    roughness_9 = clamp((_e746 * _e748), 0.045f, 1f);
    let _e752 = orm[0u];
    let _e754 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e752, _e754);
    let _e757 = unnamed.drawThin;
    thin = _e757.xyz;
    let _e762 = unnamed_1.weatherData[1i][3u];
    let _e763 = (_e762 > 0f);
    phi_7512_ = _e763;
    if !(_e763) {
        let _e767 = unnamed_1.weatherData[0i];
        let _e770 = unnamed_1.weatherData[0i];
        let _e775 = unnamed_1.weatherData[1i][0u];
        let _e780 = unnamed_1.weatherData[1i][1u];
        phi_7512_ = (((dot(_e767, _e770) + _e775) + _e780) > 0f);
    }
    let _e784 = phi_7512_;
    weather = _e784;
    if NO_WEATHER {
        weather = false;
    }
    let _e785 = weather;
    if _e785 {
        let _e786 = base_8;
        b_5 = _e786.xyz;
        let _e788 = surfaceNormal_1;
        param_253 = _e788;
        param_254 = vec3<f32>(0f, 1f, 0f);
        let _e789 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
        let _e790 = b_5;
        param_255 = _e790;
        let _e791 = metallic_5;
        param_256 = _e791;
        let _e792 = roughness_9;
        param_257 = _e792;
        let _e793 = ao_3;
        param_258 = _e793;
        let _e794 = n_19;
        param_259 = _e794;
        param_260 = _e789;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
        let _e795 = param_255;
        b_5 = _e795;
        let _e796 = param_256;
        metallic_5 = _e796;
        let _e797 = param_257;
        roughness_9 = _e797;
        let _e798 = param_258;
        ao_3 = _e798;
        let _e799 = param_259;
        n_19 = _e799;
        let _e800 = b_5;
        base_8[0u] = _e800.x;
        base_8[1u] = _e800.y;
        base_8[2u] = _e800.z;
    }
    let _e807 = base_8;
    shadedBase = _e807.xyz;
    let _e809 = metallic_5;
    let _e811 = snowCover;
    let _e814 = scatter_2;
    scatter_2 = (_e814 * ((1f - _e809) * (1f - _e811)));
    let _e818 = unnamed.drawScatter[3u];
    let _e819 = (_e818 > 0f);
    phi_7568_ = _e819;
    if _e819 {
        let _e820 = scatter_2;
        phi_7568_ = any((_e820 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e824 = phi_7568_;
    isSoft = _e824;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e825 = surfaceNormal_1;
    param_261 = _e825;
    let _e826 = n_19;
    param_262 = _e826;
    let _e827 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_261), (&param_262));
    smoothNormal_1 = _e827;
    let _e828 = snowCover;
    if (_e828 > 0.5f) {
        isStrand = false;
    }
    let _e830 = isSoft;
    if _e830 {
        let _e833 = unnamed.drawScatter[3u];
        lightDepth = _e833;
        let _e834 = smoothNormal_1;
        let _e837 = unnamed.drawScatter[3u];
        shadowOffset = (_e834 * _e837);
    }
    let _e839 = isStrand;
    if _e839 {
        isSoft = false;
        let _e842 = unnamed.drawFiber[2u];
        lightDepth = _e842;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e843 = metallic_5;
    let _e845 = snowCover;
    let _e848 = thin;
    thin = (_e848 * ((1f - _e843) * (1f - _e845)));
    let _e850 = thin;
    translucent = any((_e850 > vec3<f32>(0f, 0f, 0f)));
    let _e853 = shadedBase;
    let _e854 = thin;
    let _e859 = shadedBase;
    shadedBase = (_e859 / max(vec3<f32>(1f, 1f, 1f), (_e853 * (vec3(1f) + _e854))));
    let _e861 = shadedBase;
    let _e862 = thin;
    farBase = (_e861 * _e862);
    let _e865 = unnamed.camera;
    let _e867 = world_1;
    param_263 = (_e865.xyz - _e867);
    let _e869 = n_19;
    param_264 = _e869;
    let _e870 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_263), (&param_264));
    v_12 = _e870;
    let _e872 = unnamed.sun;
    param_265 = _e872.xyz;
    param_266 = vec3<f32>(0f, 0f, 0f);
    let _e874 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_265), (&param_266));
    l_8 = _e874;
    let _e875 = isStrand;
    if _e875 {
        let _e878 = unnamed.drawFiber[3u];
        if (_e878 > 1.5f) {
            let _e880 = strand;
            let _e881 = v_12;
            param_267 = (_e880 + (_e881 * 0.5f));
            let _e884 = strand;
            param_268 = _e884;
            let _e885 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
            local_42 = _e885;
        } else {
            let _e886 = v_12;
            let _e887 = strand;
            let _e888 = v_12;
            let _e889 = strand;
            param_269 = (_e886 - (_e887 * dot(_e888, _e889)));
            let _e893 = n_19;
            param_270 = _e893;
            let _e894 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_269), (&param_270));
            local_42 = _e894;
        }
        let _e895 = local_42;
        n_19 = _e895;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7673_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e899 = unnamed_1.cascadeView[3u];
        phi_7673_ = (_e899 < 0.5f);
    }
    let _e902 = phi_7673_;
    phi_7681_ = _e902;
    if !(_e902) {
        let _e904 = n_19;
        let _e905 = l_8;
        phi_7681_ = (dot(_e904, _e905) > 0f);
    }
    let _e909 = phi_7681_;
    let _e910 = translucent;
    let _e912 = isSoft;
    let _e914 = isStrand;
    let _e915 = (((_e909 || _e910) || _e912) || _e914);
    phi_7693_ = _e915;
    if !(_e915) {
        let _e917 = debugView_u0028_();
        phi_7693_ = (_e917 == 9i);
    }
    let _e920 = phi_7693_;
    if _e920 {
        let _e921 = surfaceNormal_1;
        param_271 = _e921;
        let _e922 = n_19;
        param_272 = _e922;
        let _e923 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
        let _e924 = translucent;
        phi_7708_ = _e924;
        if _e924 {
            let _e925 = n_19;
            let _e926 = l_8;
            phi_7708_ = (dot(_e925, _e926) < 0f);
        }
        let _e930 = phi_7708_;
        if _e930 {
            let _e933 = unnamed.drawThin[3u];
            local_43 = _e933;
        } else {
            local_43 = 0f;
        }
        param_273 = _e923;
        let _e934 = dpdx_5;
        param_274 = _e934;
        let _e935 = dpdy_5;
        param_275 = _e935;
        let _e936 = depthSlope_2;
        param_276 = _e936;
        let _e937 = local_43;
        param_277 = _e937;
        let _e938 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_273), (&param_274), (&param_275), (&param_276), (&param_277));
        shadow_3 = _e938;
        let _e939 = shadow_3;
        if (_e939 > 0f) {
            let _e941 = isStrand;
            if _e941 {
                let _e942 = shadedBase;
                param_278 = _e942;
                let _e943 = roughness_9;
                param_279 = _e943;
                param_280 = 1f;
                let _e944 = strand;
                param_281 = _e944;
                let _e945 = v_12;
                param_282 = _e945;
                let _e946 = l_8;
                param_283 = _e946;
                let _e947 = shadow_3;
                param_284 = _e947;
                let _e948 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_278), (&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284));
                direct_1 = _e948;
            } else {
                let _e949 = isSoft;
                if _e949 {
                    let _e950 = shadedBase;
                    param_285 = _e950;
                    let _e951 = roughness_9;
                    param_286 = _e951;
                    param_287 = 1f;
                    let _e952 = scatter_2;
                    param_288 = _e952;
                    let _e953 = n_19;
                    param_289 = _e953;
                    let _e954 = smoothNormal_1;
                    param_290 = _e954;
                    let _e955 = v_12;
                    param_291 = _e955;
                    let _e956 = l_8;
                    param_292 = _e956;
                    let _e957 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292));
                    let _e958 = shadow_3;
                    param_293 = _e958;
                    let _e959 = scatter_2;
                    param_294 = _e959;
                    let _e960 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_293), (&param_294));
                    let _e961 = shadow_3;
                    direct_1 = (_e957 * (_e960 / vec3(_e961)));
                } else {
                    let _e965 = shadedBase;
                    param_295 = _e965;
                    let _e966 = metallic_5;
                    param_296 = _e966;
                    let _e967 = roughness_9;
                    param_297 = _e967;
                    param_298 = 1f;
                    let _e968 = n_19;
                    param_299 = _e968;
                    let _e969 = v_12;
                    param_300 = _e969;
                    let _e970 = l_8;
                    param_301 = _e970;
                    let _e971 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_295), (&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301));
                    direct_1 = _e971;
                }
            }
            let _e972 = translucent;
            if _e972 {
                let _e973 = farBase;
                let _e974 = n_19;
                let _e975 = l_8;
                let _e981 = direct_1;
                direct_1 = (_e981 + (_e973 * (0.96f * max(-(dot(_e974, _e975)), 0f))));
            }
            let _e985 = unnamed_1.skyLight[0i];
            let _e987 = shadow_3;
            let _e989 = direct_1;
            direct_1 = (_e989 * (_e985.xyz * _e987));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e994 = unnamed_1.localLights[0i][0u];
    clustered = (_e994 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e996 = clustered;
    if _e996 {
        let _e999 = unnamed_1.localLights[1i];
        grid_3 = _e999;
        let _e1002 = unnamed_1.localLights[2i];
        slices = _e1002;
        let _e1003 = screenPosition;
        let _e1006 = screenPosition[2u];
        ndc_7 = (_e1003.xy / vec2(_e1006));
        let _e1009 = ndc_7;
        let _e1013 = grid_3;
        let _e1017 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1009 * 0.5f) + vec2(0.5f)) * _e1013.xy)), vec2<f32>(0f, 0f), (_e1017.xy - vec2(1f))));
        let _e1023 = world_1;
        let _e1025 = unnamed.camera;
        range_3 = length((_e1023 - _e1025.xyz));
        let _e1029 = range_3;
        let _e1031 = slices[0u];
        if (_e1029 <= _e1031) {
            local_44 = 0i;
        } else {
            let _e1033 = range_3;
            let _e1035 = slices[0u];
            let _e1039 = slices[1u];
            local_44 = i32(floor((log((_e1033 / _e1035)) * _e1039)));
        }
        let _e1043 = local_44;
        slice = _e1043;
        let _e1044 = slice;
        let _e1046 = grid_3[2u];
        if (_e1044 < i32(_e1046)) {
            let _e1049 = slice;
            let _e1051 = grid_3[1u];
            let _e1055 = tile_4[1u];
            let _e1058 = grid_3[0u];
            let _e1062 = tile_4[0u];
            cluster = ((((_e1049 * i32(_e1051)) + _e1055) * i32(_e1058)) + _e1062);
            let _e1065 = grid_3[3u];
            let _e1067 = cluster;
            param_302 = (i32(_e1065) + (_e1067 / 2i));
            let _e1070 = lightTexel_u0028_i1_u003b((&param_302));
            ranges = _e1070;
            let _e1071 = cluster;
            if ((_e1071 & 1i) == 0i) {
                let _e1074 = ranges;
                local_45 = _e1074.xy;
            } else {
                let _e1076 = ranges;
                local_45 = _e1076.zw;
            }
            let _e1078 = local_45;
            entry = _e1078;
            let _e1080 = entry[0u];
            first_2 = i32(_e1080);
            let _e1083 = entry[1u];
            count_5 = i32(_e1083);
        }
    }
    k_3 = 0i;
    loop {
        let _e1085 = k_3;
        let _e1086 = count_5;
        if (_e1085 < _e1086) {
            let _e1088 = first_2;
            let _e1089 = k_3;
            item = (_e1088 + _e1089);
            let _e1094 = unnamed_1.localLights[2i][2u];
            let _e1096 = item;
            param_303 = (i32(_e1094) + (_e1096 / 4i));
            let _e1099 = lightTexel_u0028_i1_u003b((&param_303));
            let _e1100 = item;
            let _e1101 = (_e1100 & 3i);
            i_7 = i32(select(select(select(_e1099[0i], _e1099[1i], (1i == _e1101)), _e1099[2i], (2i == _e1101)), _e1099[3i], (3i == _e1101)));
            let _e1117 = i_7;
            offset_14 = (4i * _e1117);
            let _e1119 = offset_14;
            param_304 = _e1119;
            let _e1120 = lightTexel_u0028_i1_u003b((&param_304));
            source = _e1120;
            let _e1121 = offset_14;
            param_305 = (_e1121 + 1i);
            let _e1123 = lightTexel_u0028_i1_u003b((&param_305));
            intensity_1 = _e1123;
            let _e1124 = intensity_1;
            if !(any((_e1124.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1129 = source;
            let _e1131 = world_1;
            delta_1 = (_e1129.xyz - _e1131);
            let _e1133 = delta_1;
            let _e1134 = delta_1;
            d2_ = dot(_e1133, _e1134);
            let _e1137 = source[3u];
            let _e1139 = source[3u];
            r2_ = (_e1137 * _e1139);
            let _e1141 = d2_;
            let _e1143 = d2_;
            let _e1144 = r2_;
            if ((_e1141 <= 0.00000000000000000001f) || (_e1143 >= _e1144)) {
                continue;
            }
            let _e1147 = delta_1;
            let _e1148 = d2_;
            toward = (_e1147 * inverseSqrt(_e1148));
            let _e1152 = intensity_1[3u];
            spot_1 = (_e1152 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1155 = intensity_1[3u];
            if (abs((_e1155 - 0.5f)) > 1f) {
                let _e1162 = unnamed_1.localLights[1i][3u];
                let _e1164 = i_7;
                let _e1168 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1162) + (3i * (_e1164 - i32(_e1168))));
                let _e1173 = moreAt;
                param_306 = _e1173;
                let _e1174 = lightTexel_u0028_i1_u003b((&param_306));
                lampMore = _e1174;
                let _e1176 = lampMore[0u];
                let _e1180 = unnamed.drawLayers[0u];
                if ((i32(_e1176) & i32(_e1180)) == 0i) {
                    continue;
                }
                let _e1185 = lampMore[2u];
                isArea = (_e1185 > 0f);
                let _e1187 = isArea;
                if _e1187 {
                    spot_1 = false;
                    let _e1188 = moreAt;
                    param_307 = (_e1188 + 1i);
                    let _e1190 = lightTexel_u0028_i1_u003b((&param_307));
                    areaSide_2 = _e1190;
                    let _e1191 = moreAt;
                    param_308 = (_e1191 + 2i);
                    let _e1193 = lightTexel_u0028_i1_u003b((&param_308));
                    areaRise_2 = _e1193;
                }
            }
            let _e1194 = translucent;
            let _e1195 = isSoft;
            let _e1197 = isStrand;
            litThrough = ((_e1194 || _e1195) || _e1197);
            let _e1199 = n_19;
            let _e1200 = toward;
            let _e1203 = litThrough;
            let _e1206 = isArea;
            if (((dot(_e1199, _e1200) <= 0f) && !(_e1203)) && !(_e1206)) {
                continue;
            }
            let _e1209 = d2_;
            let _e1210 = r2_;
            ratio = (_e1209 / _e1210);
            let _e1212 = ratio;
            let _e1213 = ratio;
            cutoff = max(0f, (1f - (_e1212 * _e1213)));
            let _e1217 = cutoff;
            let _e1218 = cutoff;
            let _e1220 = d2_;
            attenuation = ((_e1217 * _e1218) / max(_e1220, 0.0001f));
            let _e1224 = lampMore[1u];
            if (_e1224 != 0f) {
                let _e1226 = d2_;
                let _e1229 = lampMore[1u];
                let _e1231 = attenuation;
                attenuation = (_e1231 * pow(max(_e1226, 0.0001f), _e1229));
            }
            let _e1233 = offset_14;
            param_309 = (_e1233 + 2i);
            let _e1235 = lightTexel_u0028_i1_u003b((&param_309));
            cone = _e1235;
            let _e1236 = offset_14;
            param_310 = (_e1236 + 3i);
            let _e1238 = lightTexel_u0028_i1_u003b((&param_310));
            settings_1 = _e1238;
            shadowSpread_1 = 1f;
            let _e1239 = spot_1;
            if _e1239 {
                let _e1240 = cone;
                let _e1242 = toward;
                angle = dot(_e1240.xyz, -(_e1242));
                let _e1245 = angle;
                let _e1247 = cone[3u];
                if (_e1245 <= _e1247) {
                    continue;
                }
                let _e1250 = settings_1[0u];
                let _e1252 = cone[3u];
                if (_e1250 > _e1252) {
                    let _e1255 = cone[3u];
                    let _e1257 = settings_1[0u];
                    let _e1258 = angle;
                    let _e1260 = attenuation;
                    attenuation = (_e1260 * smoothstep(_e1255, _e1257, _e1258));
                }
                let _e1263 = cone[3u];
                let _e1265 = cone[3u];
                let _e1271 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1263 * _e1265)))) / max(0.001f, _e1271));
                let _e1274 = shadowSpread_1;
                if (_e1274 > 1f) {
                    let _e1276 = shadowSpread_1;
                    let _e1277 = angle;
                    shadowSpread_1 = max(1f, (_e1276 * _e1277));
                }
            }
            seen_1 = 1f;
            let _e1281 = settings_1[1u];
            if (_e1281 > 0.5f) {
                let _e1283 = d2_;
                let _e1286 = settings_1[1u];
                param_311 = _e1286;
                let _e1287 = spot_1;
                param_312 = _e1287;
                let _e1288 = source;
                param_313 = _e1288.xyz;
                let _e1290 = toward;
                param_314 = _e1290;
                param_315 = sqrt(_e1283);
                let _e1291 = shadowSpread_1;
                param_316 = _e1291;
                let _e1292 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316));
                seen_1 = _e1292;
            }
            let _e1293 = seen_1;
            let _e1294 = attenuation;
            attenuation = (_e1294 * _e1293);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1296 = isArea;
            if _e1296 {
                let _e1297 = cone;
                let _e1299 = toward;
                if (dot(_e1297.xyz, _e1299) >= 0f) {
                    continue;
                }
                let _e1302 = delta_1;
                param_317 = _e1302;
                let _e1303 = areaSide_2;
                param_318 = _e1303.xyz;
                let _e1305 = areaRise_2;
                param_319 = _e1305.xyz;
                let _e1307 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_317), (&param_318), (&param_319));
                areaArriving = _e1307;
                let _e1308 = areaArriving;
                solidAngle_1 = length(_e1308);
                let _e1310 = solidAngle_1;
                if (_e1310 <= 0.000000001f) {
                    continue;
                }
                let _e1312 = areaArriving;
                let _e1313 = solidAngle_1;
                toward = (_e1312 / vec3(_e1313));
                let _e1316 = d2_;
                let _e1318 = solidAngle_1;
                let _e1321 = lampMore[2u];
                let _e1323 = attenuation;
                attenuation = (_e1323 * ((max(_e1316, 0.0001f) * _e1318) / _e1321));
                let _e1325 = n_19;
                let _e1326 = toward;
                areaUpright = dot(_e1325, _e1326);
                let _e1328 = litThrough;
                if !(_e1328) {
                    let _e1330 = solidAngle_1;
                    let _e1332 = areaUpright;
                    param_320 = _e1332;
                    param_321 = (_e1330 / 3.1415927f);
                    let _e1333 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_320), (&param_321));
                    areaRisen = _e1333;
                    let _e1334 = shadedBase;
                    param_322 = _e1334;
                    let _e1335 = metallic_5;
                    param_323 = _e1335;
                    let _e1336 = roughness_9;
                    param_324 = _e1336;
                    let _e1338 = settings_1[3u];
                    param_325 = _e1338;
                    let _e1339 = n_19;
                    param_326 = _e1339;
                    let _e1340 = v_12;
                    param_327 = _e1340;
                    let _e1341 = delta_1;
                    param_328 = _e1341;
                    let _e1342 = areaSide_2;
                    param_329 = _e1342.xyz;
                    let _e1344 = areaRise_2;
                    param_330 = _e1344.xyz;
                    let _e1346 = cone;
                    param_331 = _e1346.xyz;
                    let _e1348 = solidAngle_1;
                    param_332 = _e1348;
                    let _e1349 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                    lampHighlight = _e1349;
                    let _e1350 = toward;
                    let _e1351 = n_19;
                    let _e1352 = areaUpright;
                    areaLeaning = (_e1350 - (_e1351 * _e1352));
                    let _e1355 = areaLeaning;
                    areaTilt = length(_e1355);
                    let _e1357 = areaTilt;
                    if (_e1357 > 0.00001f) {
                        let _e1359 = n_19;
                        let _e1360 = areaRisen;
                        let _e1362 = areaLeaning;
                        let _e1363 = areaRisen;
                        let _e1364 = areaRisen;
                        let _e1369 = areaTilt;
                        toward = ((_e1359 * _e1360) + (_e1362 * (sqrt(max(0f, (1f - (_e1363 * _e1364)))) / _e1369)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1374 = isStrand;
            if _e1374 {
                let _e1375 = shadedBase;
                param_333 = _e1375;
                let _e1376 = roughness_9;
                param_334 = _e1376;
                let _e1378 = settings_1[3u];
                param_335 = _e1378;
                let _e1379 = strand;
                param_336 = _e1379;
                let _e1380 = v_12;
                param_337 = _e1380;
                let _e1381 = toward;
                param_338 = _e1381;
                let _e1382 = seen_1;
                param_339 = _e1382;
                let _e1383 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
                reflected = _e1383;
            } else {
                let _e1384 = isSoft;
                if _e1384 {
                    let _e1385 = shadedBase;
                    param_340 = _e1385;
                    let _e1386 = roughness_9;
                    param_341 = _e1386;
                    let _e1388 = settings_1[3u];
                    param_342 = _e1388;
                    let _e1389 = scatter_2;
                    param_343 = _e1389;
                    let _e1390 = n_19;
                    param_344 = _e1390;
                    let _e1391 = smoothNormal_1;
                    param_345 = _e1391;
                    let _e1392 = v_12;
                    param_346 = _e1392;
                    let _e1393 = toward;
                    param_347 = _e1393;
                    let _e1394 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
                    let _e1395 = seen_1;
                    param_348 = _e1395;
                    let _e1396 = scatter_2;
                    param_349 = _e1396;
                    let _e1397 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_348), (&param_349));
                    let _e1398 = seen_1;
                    reflected = (_e1394 * (_e1397 / vec3(max(_e1398, 0.00001f))));
                } else {
                    let _e1403 = shadedBase;
                    param_350 = _e1403;
                    let _e1404 = metallic_5;
                    param_351 = _e1404;
                    let _e1405 = roughness_9;
                    param_352 = _e1405;
                    let _e1407 = settings_1[3u];
                    param_353 = _e1407;
                    let _e1408 = n_19;
                    param_354 = _e1408;
                    let _e1409 = v_12;
                    param_355 = _e1409;
                    let _e1410 = toward;
                    param_356 = _e1410;
                    let _e1411 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_350), (&param_351), (&param_352), (&param_353), (&param_354), (&param_355), (&param_356));
                    reflected = _e1411;
                }
            }
            let _e1412 = lampHighlight;
            let _e1413 = reflected;
            reflected = (_e1413 + _e1412);
            let _e1415 = translucent;
            if _e1415 {
                let _e1416 = farBase;
                let _e1417 = n_19;
                let _e1418 = toward;
                let _e1424 = reflected;
                reflected = (_e1424 + (_e1416 * (0.96f * max(-(dot(_e1417, _e1418)), 0f))));
            }
            let _e1426 = reflected;
            let _e1427 = intensity_1;
            let _e1430 = attenuation;
            let _e1433 = direct_1;
            direct_1 = (_e1433 + ((_e1426 * _e1427.xyz) * (_e1430 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1435 = k_3;
            k_3 = (_e1435 + 1i);
        }
    }
    let _e1437 = isStrand;
    if _e1437 {
        let _e1438 = roughness_9;
        local_46 = max(_e1438, 0.8f);
    } else {
        let _e1440 = roughness_9;
        local_46 = _e1440;
    }
    let _e1441 = shadedBase;
    param_357 = _e1441;
    let _e1442 = metallic_5;
    param_358 = _e1442;
    let _e1443 = local_46;
    param_359 = _e1443;
    let _e1444 = ao_3;
    param_360 = _e1444;
    let _e1445 = n_19;
    param_361 = _e1445;
    let _e1446 = v_12;
    param_362 = _e1446;
    let _e1447 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363));
    let _e1448 = param_363;
    reflection_2 = _e1448;
    ambient_1 = _e1447;
    let _e1449 = translucent;
    if _e1449 {
        let _e1450 = n_19;
        let _e1452 = farBase;
        param_364 = _e1452;
        param_365 = 0f;
        param_366 = 1f;
        let _e1453 = ao_3;
        param_367 = _e1453;
        param_368 = -(_e1450);
        let _e1454 = v_12;
        param_369 = _e1454;
        let _e1455 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370));
        let _e1456 = param_370;
        mirrored = _e1456;
        behind_1 = _e1455;
        let _e1457 = behind_1;
        let _e1458 = mirrored;
        let _e1460 = ambient_1;
        ambient_1 = (_e1460 + (_e1457 - _e1458));
    }
    let _e1462 = shadedBase;
    param_371 = _e1462;
    let _e1463 = metallic_5;
    param_372 = _e1463;
    let _e1464 = ao_3;
    param_373 = _e1464;
    let _e1465 = n_19;
    param_374 = _e1465;
    let _e1466 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_371), (&param_372), (&param_373), (&param_374));
    flash_1 = _e1466;
    let _e1467 = debugView_u0028_();
    view_1 = _e1467;
    let _e1468 = view_1;
    if (_e1468 != 0i) {
        let _e1470 = direct_1;
        let _e1471 = flash_1;
        let _e1475 = unnamed.sun[3u];
        let _e1477 = ambient_1;
        let _e1478 = reflection_2;
        let _e1482 = unnamed.sun[3u];
        let _e1484 = reflection_2;
        let _e1487 = unnamed.sun[3u];
        let _e1489 = view_1;
        param_375 = _e1489;
        let _e1490 = base_8;
        param_376 = _e1490.xyz;
        let _e1492 = n_19;
        param_377 = _e1492;
        let _e1493 = roughness_9;
        param_378 = _e1493;
        param_379 = ((_e1470 + _e1471) * _e1475);
        param_380 = ((_e1477 - _e1478) * _e1482);
        param_381 = (_e1484 * _e1487);
        let _e1494 = shadow_3;
        param_382 = _e1494;
        let _e1495 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382));
        return _e1495;
    }
    let _e1496 = flash_1;
    let _e1497 = ambient_1;
    ambient_1 = (_e1497 + _e1496);
    let _e1499 = direct_1;
    let _e1500 = ambient_1;
    let _e1502 = emission;
    param_383 = ((_e1499 + _e1500) + _e1502);
    let _e1504 = applyHaze_u0028_vf3_u003b((&param_383));
    let _e1507 = unnamed.sun[3u];
    radiance = (_e1504 * _e1507);
    let _e1510 = surfaceMode[1u];
    if (_e1510 > 0.5f) {
        let _e1512 = radiance;
        let _e1515 = clamp(_e1512, vec3(0f), vec3(65504f));
        let _e1517 = base_8[3u];
        return vec4<f32>(_e1515.x, _e1515.y, _e1515.z, _e1517);
    }
    let _e1522 = radiance;
    param_384 = _e1522;
    let _e1523 = linearToSrgb_u0028_vf3_u003b((&param_384));
    let _e1525 = base_8[3u];
    return vec4<f32>(_e1523.x, _e1523.y, _e1523.z, _e1525);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_8: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_47: vec4<f32>;
    var param_385: vec3<f32>;
    var param_386: f32;
    var param_387: vec3<f32>;
    var param_388: vec2<f32>;
    var local_48: vec4<f32>;
    var param_389: i32;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: vec3<f32>;
    var param_394: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: f32;
    var base_9: vec4<f32>;
    var n_20: vec3<f32>;
    var h_7: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_397: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: vec3<f32>;
    var param_400: vec2<f32>;
    var param_401: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: i32;
    var param_406: vec3<f32>;
    var param_407: vec3<f32>;
    var param_408: f32;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_413: vec2<f32>;
    var mottling: f32;
    var param_414: vec2<f32>;
    var local_49: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_415: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_416: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_417: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_418: f32;
    var param_419: f32;
    var param_420: vec3<f32>;
    var param_421: vec2<f32>;
    var phi_8646_: bool;
    var phi_9043_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e485 = gl_FragCoord_1;
    let _e488 = unnamed.pixelToNdc;
    let _e492 = unnamed.pixelToNdc;
    let _e494 = ((_e485.xy * _e488.xy) + _e492.zw);
    let _e497 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e494.x, _e494.y, 1f, _e497);
    let _e502 = unnamed.drawMaterial;
    surfaceMode = _e502;
    let _e504 = unnamed.drawFactors;
    metalRoughOcclusion = _e504;
    let _e506 = unnamed.drawRegion;
    mapRegion = _e506;
    let _e508 = surfaceMode[0u];
    kind = _e508;
    let _e509 = kind;
    if (_e509 == 8f) {
        let _e511 = physicalColor_u0028_();
        pixel = _e511;
        let _e512 = debugView_u0028_();
        if (_e512 == 0i) {
            let _e514 = softEdge_u0028_();
            let _e516 = pixel[3u];
            pixel[3u] = (_e516 * _e514);
        }
        return;
    }
    let _e519 = world_1;
    let _e521 = unnamed.camera;
    path_1 = (_e519 - _e521.xyz);
    let _e524 = path_1;
    dist_1 = max(0.001f, length(_e524));
    let _e527 = path_1;
    let _e528 = dist_1;
    ray_1 = (_e527 / vec3(_e528));
    let _e531 = ray_1;
    let _e533 = unnamed.sun;
    light_8 = max(0f, dot(_e531, _e533.xyz));
    let _e537 = screenPosition;
    let _e540 = screenPosition[2u];
    ndc_8 = (_e537.xy / vec2(_e540));
    let _e543 = debugView_u0028_();
    view_2 = _e543;
    let _e544 = kind;
    if (_e544 == 7f) {
        let _e546 = view_2;
        if (_e546 == 0i) {
            let _e548 = ray_1;
            param_385 = _e548;
            let _e549 = light_8;
            param_386 = _e549;
            let _e550 = sky_u0028_vf3_u003b_f1_u003b((&param_385), (&param_386));
            param_387 = _e550;
            let _e551 = ndc_8;
            param_388 = _e551;
            let _e552 = grade_u0028_vf3_u003b_vf2_u003b((&param_387), (&param_388));
            local_47 = vec4<f32>(_e552.x, _e552.y, _e552.z, 1f);
        } else {
            let _e557 = view_2;
            let _e558 = (_e557 == 5i);
            phi_8646_ = _e558;
            if !(_e558) {
                let _e560 = view_2;
                let _e562 = view_2;
                phi_8646_ = ((_e560 > 9i) && (_e562 != 12i));
            }
            let _e566 = phi_8646_;
            if _e566 {
                let _e567 = view_2;
                param_389 = _e567;
                param_390 = vec3<f32>(0f, 0f, 0f);
                param_391 = vec3<f32>(0f, 0f, 0f);
                param_392 = 1f;
                param_393 = vec3<f32>(0f, 0f, 0f);
                param_394 = vec3<f32>(0f, 0f, 0f);
                param_395 = vec3<f32>(0f, 0f, 0f);
                param_396 = 1f;
                let _e568 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396));
                local_48 = _e568;
            } else {
                local_48 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e569 = local_48;
            local_47 = _e569;
        }
        let _e570 = local_47;
        pixel = _e570;
        return;
    }
    let _e571 = albedo_1;
    let _e572 = coord_1;
    let _e573 = textureSample(atlasTexture, atlasSampler, _e572);
    base_9 = (_e571 * _e573);
    let _e575 = surfaceNormal_1;
    n_20 = normalize(_e575);
    let _e578 = unnamed.sun;
    let _e580 = ray_1;
    h_7 = normalize((_e578.xyz - _e580));
    let _e583 = base_9;
    rgb = _e583.xyz;
    let _e585 = world_1;
    let _e586 = dpdx(_e585);
    let _e587 = world_1;
    let _e588 = dpdy(_e587);
    let _e590 = gl_FragCoord_1[2u];
    let _e591 = dpdx(_e590);
    let _e593 = gl_FragCoord_1[2u];
    let _e594 = dpdy(_e593);
    let _e596 = n_20;
    param_397 = _e596;
    param_398 = _e586;
    param_399 = _e588;
    param_400 = vec2<f32>(_e591, _e594);
    param_401 = 0f;
    let _e597 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_397), (&param_398), (&param_399), (&param_400), (&param_401));
    shadow_4 = _e597;
    let _e598 = n_20;
    let _e600 = unnamed.sun;
    daylight = max(0f, dot(_e598, _e600.xyz));
    let _e604 = view_2;
    if (_e604 != 0i) {
        let _e607 = n_20[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e607))));
        let _e612 = rgb;
        param_402 = _e612;
        let _e613 = srgbToLinear_u0028_vf3_u003b((&param_402));
        let _e614 = rgb;
        let _e616 = daylight;
        let _e618 = shadow_4;
        param_403 = clamp((((_e614 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e616) * _e618), vec3(0f), vec3(1f));
        let _e623 = srgbToLinear_u0028_vf3_u003b((&param_403));
        let _e624 = rgb;
        let _e625 = skyTerm;
        param_404 = clamp((_e624 * _e625), vec3(0f), vec3(1f));
        let _e630 = srgbToLinear_u0028_vf3_u003b((&param_404));
        let _e631 = view_2;
        param_405 = _e631;
        param_406 = _e613;
        let _e632 = n_20;
        param_407 = _e632;
        param_408 = 1f;
        param_409 = _e623;
        param_410 = _e630;
        param_411 = vec3<f32>(0f, 0f, 0f);
        let _e633 = shadow_4;
        param_412 = _e633;
        let _e634 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410), (&param_411), (&param_412));
        pixel = _e634;
        return;
    }
    let _e637 = unnamed.camera[3u];
    time_3 = _e637;
    let _e638 = world_1;
    let _e641 = world_1[1u];
    plane_13 = (_e638.xz + (vec2<f32>(0.371f, 1.033f) * _e641));
    let _e644 = plane_13;
    param_413 = floor((_e644 * 24f));
    let _e647 = hash21_u0028_vf2_u003b((&param_413));
    detail = (_e647 - 0.5f);
    let _e649 = plane_13;
    param_414 = (_e649 * 2.4f);
    let _e651 = noise2_u0028_vf2_u003b((&param_414));
    mottling = (_e651 - 0.5f);
    let _e653 = detail;
    let _e656 = mottling;
    local_49 = ((1f + (0.094f * _e653)) + (0.115f * _e656));
    let _e659 = world_1;
    let _e661 = unnamed.drawFlash;
    flashDist = length((_e659 - _e661.xyz));
    let _e667 = unnamed.drawFlash[3u];
    let _e668 = flashDist;
    let _e669 = flashDist;
    heat = (_e667 / (1f + ((_e668 * _e669) * 0.11f)));
    let _e674 = kind;
    if (_e674 == 2f) {
        let _e676 = world_1;
        p_15 = _e676.xz;
        let _e678 = p_15;
        let _e680 = time_3;
        let _e682 = time_3;
        param_415 = ((_e678 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e680 * 0.55f), (_e682 * 0.87f)));
        let _e686 = noise2_u0028_vf2_u003b((&param_415));
        wave_1 = _e686;
        let _e688 = p_15[1u];
        let _e691 = p_15[0u];
        let _e694 = time_3;
        swell = sin((((_e688 * 5f) + (_e691 * 2.1f)) + (_e694 * 2.4f)));
        let _e698 = swell;
        let _e700 = wave_1;
        let _e704 = wave_1;
        let _e707 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e698) + (0.14f * (_e700 - 0.5f))), 1f, ((0.21f * (_e704 - 0.5f)) + (0.038f * _e707))));
        let _e712 = ray_1;
        let _e713 = wn;
        r_4 = reflect(_e712, _e713);
        let _e715 = wn;
        let _e716 = ray_1;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e715, -(_e716)), 0f, 1f)), 3f)));
        let _e724 = r_4;
        let _e726 = unnamed.sun;
        glint = pow(max(dot(_e724, _e726.xyz), 0f), 138f);
        let _e731 = rgb;
        let _e732 = wave_1;
        let _e737 = unnamed.fog;
        let _e740 = r_4[1u];
        let _e745 = fresnel_1;
        c_11 = mix((_e731 * (0.63f + (_e732 * 0.17f))), mix(_e737.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e740 * 1.9f), 0f, 1f))), vec3(_e745));
        let _e748 = c_11;
        let _e749 = shadow_4;
        let _e753 = glint;
        let _e755 = light_8;
        let _e760 = shadow_4;
        c_11 = ((_e748 * (0.55f + (0.45f * _e749))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e753 * 2.1f) + (0.22f * pow(_e755, 9f)))) * _e760));
    } else {
        let _e763 = kind;
        if (_e763 == 3f) {
            let _e765 = rgb;
            c_11 = ((_e765 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e768 = kind;
            if (_e768 == 5f) {
                let _e770 = rgb;
                let _e771 = shadow_4;
                let _e775 = heat;
                c_11 = ((_e770 * (0.76f + (0.24f * _e771))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e775) * 0.93f));
            } else {
                let _e779 = kind;
                if (_e779 == 6f) {
                    let _e781 = plane_13;
                    param_416 = (_e781 * vec2<f32>(3f, 29f));
                    let _e783 = noise2_u0028_vf2_u003b((&param_416));
                    let _e786 = local_49;
                    local_49 = (_e786 + (0.13f * (_e783 - 0.5f)));
                }
                let _e789 = n_20[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e789))));
                let _e795 = world_1[1u];
                let _e799 = ambient_2;
                ambient_2 = (_e799 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e795))));
                let _e801 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e801);
                let _e803 = kind;
                if (_e803 == 1f) {
                    let _e805 = light_8;
                    let _e808 = direct_2;
                    direct_2 = (_e808 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e805, 3.5f)));
                    let _e810 = ambient_2;
                    ambient_2 = (_e810 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e812 = ray_1;
                let _e814 = n_20;
                let _e818 = dist_1;
                let _e822 = ambient_2;
                ambient_2 = (_e822 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e812), _e814), 0f)) * (1f - smoothstep(1f, 8f, _e818))));
                let _e824 = rgb;
                let _e825 = ambient_2;
                let _e826 = shadow_4;
                let _e827 = direct_2;
                let _e831 = local_49;
                c_11 = ((_e824 * (_e825 + (_e827 * _e826))) * _e831);
                let _e833 = kind;
                let _e834 = (_e833 == 4f);
                phi_9043_ = _e834;
                if _e834 {
                    let _e836 = n_20[1u];
                    phi_9043_ = (_e836 > 0.8f);
                }
                let _e839 = phi_9043_;
                if _e839 {
                    let _e840 = world_1;
                    param_417 = (_e840.xz * 0.54f);
                    let _e843 = noise2_u0028_vf2_u003b((&param_417));
                    let _e844 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e843 + (_e844 * 0.16f)));
                    let _e848 = n_20;
                    let _e849 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e848, _e849)))), 3f);
                    let _e855 = wet_1;
                    let _e858 = c_11;
                    c_11 = (_e858 * (1f - (0.23f * _e855)));
                    let _e860 = wet_1;
                    let _e862 = sheen;
                    let _e864 = detail;
                    let _e868 = c_11;
                    c_11 = (_e868 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e860) * _e862) * (0.75f + (_e864 * 0.32f))));
                    let _e870 = shadow_4;
                    let _e872 = n_20;
                    let _e873 = h_7;
                    let _e875 = mottling;
                    let _e881 = wet_1;
                    let _e885 = c_11;
                    c_11 = (_e885 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e870) * pow(max((dot(_e872, _e873) + (0.022f * _e875)), 0f), 74f)) * (0.1f + (0.64f * _e881))));
                }
                let _e887 = heat;
                let _e888 = rgb;
                let _e892 = c_11;
                c_11 = (_e892 + (((_e888 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e887) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e894 = shadow_4;
                let _e896 = ray_1;
                let _e897 = n_20;
                let _e904 = light_8;
                let _e906 = c_11;
                c_11 = (_e906 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e894) * pow(max((1f - abs(dot(_e896, _e897))), 0f), 3f)) * _e904));
            }
        }
    }
    let _e910 = unnamed.fog[3u];
    let _e912 = dist_1;
    let _e917 = world_1[1u];
    air_1 = (1f - exp(((-(_e910) * max(0f, (_e912 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e917 * 0.05f)), 0f, 1f))))));
    let _e926 = light_8;
    param_418 = _e926;
    let _e927 = hazeColor_u0028_f1_u003b((&param_418));
    airColor_1 = _e927;
    let _e928 = c_11;
    let _e929 = airColor_1;
    let _e930 = air_1;
    c_11 = mix(_e928, _e929, vec3(_e930));
    let _e933 = light_8;
    param_419 = _e933;
    let _e934 = hazeGlow_u0028_f1_u003b((&param_419));
    let _e935 = air_1;
    let _e938 = c_11;
    c_11 = (_e938 + (_e934 * (_e935 + 0.055f)));
    let _e940 = c_11;
    param_420 = _e940;
    let _e941 = ndc_8;
    param_421 = _e941;
    let _e942 = grade_u0028_vf3_u003b_vf2_u003b((&param_420), (&param_421));
    let _e944 = base_9[3u];
    let _e945 = softEdge_u0028_();
    pixel = vec4<f32>(_e942.x, _e942.y, _e942.z, (_e944 * _e945));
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
