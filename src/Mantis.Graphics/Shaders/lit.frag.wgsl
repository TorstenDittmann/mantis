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
    let _e420 = unnamed_1.hazeColors[1i];
    let _e422 = (*light);
    let _e425 = (*light);
    return (_e420.xyz * ((0.42f * pow(_e422, 38f)) + (0.29f * pow(_e425, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e421 = unnamed.sun;
    let _e424 = unnamed.sun;
    if (dot(_e421.xyz, _e424.xyz) > 0.00000000000000000001f) {
        let _e428 = (*light_1);
        local = (0.74f * (1f - pow(_e428, 4f)));
    } else {
        local = 0f;
    }
    let _e432 = local;
    away = _e432;
    let _e434 = unnamed.fog;
    let _e438 = unnamed_1.hazeColors[0i];
    let _e440 = away;
    return mix(_e434.xyz, _e438.xyz, vec3(_e440));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e419 = (*p);
    a = fract((_e419.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e423 = a;
    let _e424 = a;
    let _e429 = a;
    a = (_e429 + vec3(dot(_e423, (_e424.yzx + vec3(33.33f)))));
    let _e433 = a[0u];
    let _e435 = a[1u];
    let _e438 = a[2u];
    return fract(((_e433 + _e435) * _e438));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e424 = (*p_1);
    q = floor(_e424);
    let _e426 = (*p_1);
    f = fract(_e426);
    let _e428 = f;
    let _e429 = f;
    let _e431 = f;
    f = ((_e428 * _e429) * (vec2(3f) - (_e431 * 2f)));
    let _e436 = q;
    param = _e436;
    let _e437 = hash21_u0028_vf2_u003b((&param));
    let _e438 = q;
    param_1 = (_e438 + vec2<f32>(1f, 0f));
    let _e440 = hash21_u0028_vf2_u003b((&param_1));
    let _e442 = f[0u];
    let _e444 = q;
    param_2 = (_e444 + vec2<f32>(0f, 1f));
    let _e446 = hash21_u0028_vf2_u003b((&param_2));
    let _e447 = q;
    param_3 = (_e447 + vec2<f32>(1f, 1f));
    let _e449 = hash21_u0028_vf2_u003b((&param_3));
    let _e451 = f[0u];
    let _e454 = f[1u];
    return mix(mix(_e437, _e440, _e442), mix(_e446, _e449, _e451), _e454);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e418 = (*c);
    let _e424 = (*c);
    let _e427 = (*c);
    return select(pow(((_e418 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e424 / vec3(12.92f)), (_e427 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1749_: bool;
    var phi_1881_: bool;
    var phi_1888_: bool;

    let _e450 = unnamed_1.cascadeSettings[2u];
    reach = _e450;
    let _e451 = reach;
    let _e453 = (NO_CONTACT_SHADOWS || (_e451 <= 0f));
    phi_1703_ = _e453;
    if !(_e453) {
        let _e455 = (*n);
        let _e456 = (*l);
        phi_1703_ = (dot(_e455, _e456) <= 0f);
    }
    let _e460 = phi_1703_;
    if _e460 {
        return 1f;
    }
    let _e461 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e461));
    let _e465 = unnamed_1.cameraViewProjection;
    let _e466 = (*p_2);
    origin = (_e465 * vec4<f32>(_e466.x, _e466.y, _e466.z, 1f));
    let _e473 = unnamed_1.cameraViewProjection;
    let _e474 = (*l);
    let _e475 = reach;
    let _e476 = (_e474 * _e475);
    delta = (_e473 * vec4<f32>(_e476.x, _e476.y, _e476.z, 0f));
    let _e482 = origin;
    let _e483 = delta;
    end = (_e482 + _e483);
    let _e486 = origin[3u];
    let _e487 = (_e486 <= 0f);
    phi_1749_ = _e487;
    if !(_e487) {
        let _e490 = end[3u];
        phi_1749_ = (_e490 <= 0f);
    }
    let _e493 = phi_1749_;
    if _e493 {
        return 1f;
    }
    let _e494 = origin;
    let _e497 = origin[3u];
    screen = (_e494.xy / vec2(_e497));
    let _e500 = end;
    let _e503 = end[3u];
    let _e506 = screen;
    let _e508 = size;
    pixels = length((((_e500.xy / vec2(_e503)) - _e506) * (_e508 * 0.5f)));
    let _e512 = pixels;
    if (_e512 <= 1f) {
        return 1f;
    }
    let _e514 = pixels;
    weight = smoothstep(1f, 4f, _e514);
    let _e516 = (*dpdx_);
    let _e517 = (*dpdy_);
    plane = cross(_e516, _e517);
    let _e519 = plane;
    let _e520 = plane;
    area = dot(_e519, _e520);
    let _e522 = area;
    if (_e522 > 0.00000000000000000001f) {
        let _e524 = plane;
        let _e525 = area;
        local_1 = (_e524 * inverseSqrt(_e525));
    } else {
        let _e528 = (*n);
        local_1 = _e528;
    }
    let _e529 = local_1;
    plane = _e529;
    let _e530 = plane;
    let _e531 = (*l);
    if (dot(_e530, _e531) < 0f) {
        let _e534 = plane;
        plane = -(_e534);
    }
    let _e536 = reach;
    let _e538 = (*dpdx_);
    let _e540 = (*dpdy_);
    clearance = max((0.01f * _e536), (0.1f * min(length(_e538), length(_e540))));
    let _e545 = origin;
    let _e547 = unnamed_1.cameraViewProjection;
    let _e548 = plane;
    let _e549 = reach;
    let _e551 = (_e548 * (0.02f * _e549));
    start = (_e545 + (_e547 * vec4<f32>(_e551.x, _e551.y, _e551.z, 0f)));
    k = 1i;
    loop {
        let _e558 = k;
        if (_e558 <= 8i) {
            let _e560 = k;
            t = (f32(_e560) / 8f);
            let _e563 = start;
            let _e564 = delta;
            let _e565 = t;
            clip = (_e563 + (_e564 * _e565));
            let _e569 = clip[3u];
            if (_e569 <= 0f) {
                break;
            }
            let _e571 = clip;
            let _e574 = clip[3u];
            ndc = (_e571.xyz / vec3(_e574));
            let _e577 = ndc;
            let _e581 = any((abs(_e577.xy) > vec2<f32>(1f, 1f)));
            phi_1881_ = _e581;
            if !(_e581) {
                let _e584 = ndc[2u];
                phi_1881_ = (_e584 < 0f);
            }
            let _e587 = phi_1881_;
            phi_1888_ = _e587;
            if !(_e587) {
                let _e590 = ndc[2u];
                phi_1888_ = (_e590 > 1f);
            }
            let _e593 = phi_1888_;
            if _e593 {
                break;
            }
            let _e594 = ndc;
            let _e599 = size;
            let _e601 = size;
            let _e608 = size;
            uv = ((floor(clamp((((_e594.xy * 0.5f) + vec2(0.5f)) * _e599), vec2<f32>(0f, 0f), (_e601 - vec2(1f)))) + vec2(0.5f)) / _e608);
            let _e610 = uv;
            center = ((_e610 * 2f) - vec2(1f));
            let _e615 = uv[1u];
            uv[1u] = (1f - _e615);
            let _e618 = uv;
            let _e619 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e618, 0f);
            d = _e619.x;
            let _e621 = d;
            let _e623 = ndc[2u];
            if (_e621 >= _e623) {
                continue;
            }
            let _e625 = uv;
            let _e626 = size;
            let _e628 = gl_FragCoord_1;
            offset = ((_e625 * _e626) - _e628.xy);
            let _e632 = gl_FragCoord_1[2u];
            let _e633 = (*depthSlope);
            let _e634 = offset;
            expected = (_e632 + dot(_e633, _e634));
            let _e637 = d;
            let _e638 = expected;
            let _e642 = offset[0u];
            let _e646 = offset[1u];
            if (abs((_e637 - _e638)) <= (0.0000004f * ((1f + abs(_e642)) + abs(_e646)))) {
                continue;
            }
            let _e652 = unnamed_1.cameraInverse;
            let _e653 = center;
            let _e654 = d;
            hit = (_e652 * vec4<f32>(_e653.x, _e653.y, _e654, 1f));
            let _e660 = hit[3u];
            let _e661 = hit;
            let _e664 = (_e661.xyz / vec3(_e660));
            hit[0u] = _e664.x;
            hit[1u] = _e664.y;
            hit[2u] = _e664.z;
            let _e671 = hit;
            let _e673 = (*p_2);
            let _e675 = plane;
            let _e677 = clearance;
            if (dot((_e671.xyz - _e673), _e675) <= _e677) {
                continue;
            }
            let _e679 = (*p_2);
            let _e680 = plane;
            let _e682 = (*l);
            let _e683 = t;
            let _e686 = reach;
            q_1 = (_e679 + (((_e680 * 0.02f) + (_e682 * _e683)) * _e686));
            let _e690 = unnamed.camera;
            let _e692 = q_1;
            let _e695 = unnamed.camera;
            let _e697 = hit;
            gap = (distance(_e690.xyz, _e692) - distance(_e695.xyz, _e697.xyz));
            let _e701 = gap;
            let _e702 = reach;
            let _e705 = gap;
            let _e706 = reach;
            if ((_e701 > (0.01f * _e702)) && (_e705 < _e706)) {
                let _e709 = k;
                let _e713 = weight;
                return mix(1f, (f32((_e709 - 1i)) / 8f), _e713);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e715 = k;
            k = (_e715 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e419 = (*gap_1);
    if (_e419 <= 0f) {
        local_2 = 1f;
    } else {
        let _e421 = (*gap_1);
        let _e423 = lightDepth;
        local_2 = exp((-(_e421) / max(_e423, 0.000001f)));
    }
    let _e427 = local_2;
    return _e427;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e417 = lightDepth;
    return (_e417 > 0f);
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

    let _e514 = (*i);
    let _e517 = unnamed_1.cascadeTexels[_e514];
    texel = _e517;
    let _e520 = unnamed_1.cascadeView[3u];
    count = _e520;
    let _e521 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e521).y);
    let _e527 = unnamed_1.cascadeSettings[1u];
    let _e528 = texel;
    let _e529 = size_1;
    let _e532 = size_1;
    radius = max((_e527 / (_e528 * _e529)), (1.5f / _e532));
    let _e535 = (*i);
    let _e538 = unnamed_1.cascadeMatrices[_e535];
    m = _e538;
    let _e539 = m;
    let _e540 = (*p_3);
    let _e541 = (*n_1);
    let _e542 = texel;
    let _e545 = (_e540 + (_e541 * (1.4f * _e542)));
    c_1 = (_e539 * vec4<f32>(_e545.x, _e545.y, _e545.z, 1f));
    let _e551 = m;
    let _e552 = (*dpdx_1);
    ex = (_e551 * vec4<f32>(_e552.x, _e552.y, _e552.z, 0f)).xyz;
    let _e559 = m;
    let _e560 = (*dpdy_1);
    ey = (_e559 * vec4<f32>(_e560.x, _e560.y, _e560.z, 0f)).xyz;
    let _e567 = ex;
    ux = (_e567.xy * 0.5f);
    let _e570 = ey;
    uy = (_e570.xy * 0.5f);
    let _e573 = c_1;
    uv_1 = ((_e573.xy * 0.5f) + vec2(0.5f));
    let _e579 = uv_1[1u];
    uv_1[1u] = (1f - _e579);
    let _e583 = ux[1u];
    ux[1u] = -(_e583);
    let _e587 = uy[1u];
    uy[1u] = -(_e587);
    let _e591 = ux[0u];
    let _e593 = uy[1u];
    let _e596 = ux[1u];
    let _e598 = uy[0u];
    det = ((_e591 * _e593) - (_e596 * _e598));
    let _e601 = det;
    if (abs(_e601) > 0.00000000000001f) {
        let _e605 = ex[2u];
        let _e607 = uy[1u];
        let _e610 = ey[2u];
        let _e612 = ux[1u];
        let _e616 = ey[2u];
        let _e618 = ux[0u];
        let _e621 = ex[2u];
        let _e623 = uy[0u];
        let _e627 = det;
        local_3 = (vec2<f32>(((_e605 * _e607) - (_e610 * _e612)), ((_e616 * _e618) - (_e621 * _e623))) / vec2(_e627));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e630 = local_3;
    slope = _e630;
    let _e631 = radius;
    let _e633 = texel;
    let _e635 = size_1;
    let _e637 = (*i);
    let _e640 = unnamed_1.cascadeDepths[_e637];
    limit = ((((4f * _e631) * _e633) * _e635) / _e640);
    let _e643 = c_1[2u];
    let _e644 = texel;
    let _e646 = (*i);
    let _e649 = unnamed_1.cascadeDepths[_e646];
    let _e652 = slope;
    let _e654 = size_1;
    let _e656 = limit;
    z = ((_e643 - ((0.6f * _e644) / _e649)) - min((length(_e652) / _e654), _e656));
    let _e659 = size_1;
    lo = vec2((0.5f / _e659));
    let _e662 = lo;
    hi = (vec2<f32>(1f, 1f) - _e662);
    v = 0f;
    let _e664 = entersSurface_u0028_();
    lightEnters = _e664;
    let _e665 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e665);
    let _e667 = uv_1;
    let _e668 = offset_1;
    let _e670 = lo;
    let _e671 = hi;
    q_2 = clamp((_e667 + _e668), _e670, _e671);
    let _e673 = z;
    let _e674 = slope;
    let _e675 = offset_1;
    let _e677 = limit;
    let _e679 = limit;
    plane_1 = (_e673 + clamp(dot(_e674, _e675), -(_e677), _e679));
    let _e682 = (*i);
    let _e685 = q_2[0u];
    let _e687 = count;
    let _e690 = q_2[1u];
    let _e692 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e682) + _e685) / _e687), _e690), 0f);
    d_1 = _e692.x;
    let _e694 = lightEnters;
    if _e694 {
        let _e695 = plane_1;
        let _e696 = d_1;
        let _e698 = (*i);
        let _e701 = unnamed_1.cascadeDepths[_e698];
        param_4 = ((_e695 - _e696) * _e701);
        let _e703 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e703;
    } else {
        let _e704 = plane_1;
        let _e705 = d_1;
        local_4 = step(_e704, _e705);
    }
    let _e707 = local_4;
    let _e708 = v;
    v = (_e708 + _e707);
    let _e710 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e710);
    let _e712 = uv_1;
    let _e713 = offset_2;
    let _e715 = lo;
    let _e716 = hi;
    q_3 = clamp((_e712 + _e713), _e715, _e716);
    let _e718 = z;
    let _e719 = slope;
    let _e720 = offset_2;
    let _e722 = limit;
    let _e724 = limit;
    plane_2 = (_e718 + clamp(dot(_e719, _e720), -(_e722), _e724));
    let _e727 = (*i);
    let _e730 = q_3[0u];
    let _e732 = count;
    let _e735 = q_3[1u];
    let _e737 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e727) + _e730) / _e732), _e735), 0f);
    d_2 = _e737.x;
    let _e739 = lightEnters;
    if _e739 {
        let _e740 = plane_2;
        let _e741 = d_2;
        let _e743 = (*i);
        let _e746 = unnamed_1.cascadeDepths[_e743];
        param_5 = ((_e740 - _e741) * _e746);
        let _e748 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e748;
    } else {
        let _e749 = plane_2;
        let _e750 = d_2;
        local_5 = step(_e749, _e750);
    }
    let _e752 = local_5;
    let _e753 = v;
    v = (_e753 + _e752);
    let _e755 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e755);
    let _e757 = uv_1;
    let _e758 = offset_3;
    let _e760 = lo;
    let _e761 = hi;
    q_4 = clamp((_e757 + _e758), _e760, _e761);
    let _e763 = z;
    let _e764 = slope;
    let _e765 = offset_3;
    let _e767 = limit;
    let _e769 = limit;
    plane_3 = (_e763 + clamp(dot(_e764, _e765), -(_e767), _e769));
    let _e772 = (*i);
    let _e775 = q_4[0u];
    let _e777 = count;
    let _e780 = q_4[1u];
    let _e782 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e772) + _e775) / _e777), _e780), 0f);
    d_3 = _e782.x;
    let _e784 = lightEnters;
    if _e784 {
        let _e785 = plane_3;
        let _e786 = d_3;
        let _e788 = (*i);
        let _e791 = unnamed_1.cascadeDepths[_e788];
        param_6 = ((_e785 - _e786) * _e791);
        let _e793 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e793;
    } else {
        let _e794 = plane_3;
        let _e795 = d_3;
        local_6 = step(_e794, _e795);
    }
    let _e797 = local_6;
    let _e798 = v;
    v = (_e798 + _e797);
    let _e800 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e800);
    let _e802 = uv_1;
    let _e803 = offset_4;
    let _e805 = lo;
    let _e806 = hi;
    q_5 = clamp((_e802 + _e803), _e805, _e806);
    let _e808 = z;
    let _e809 = slope;
    let _e810 = offset_4;
    let _e812 = limit;
    let _e814 = limit;
    plane_4 = (_e808 + clamp(dot(_e809, _e810), -(_e812), _e814));
    let _e817 = (*i);
    let _e820 = q_5[0u];
    let _e822 = count;
    let _e825 = q_5[1u];
    let _e827 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e817) + _e820) / _e822), _e825), 0f);
    d_4 = _e827.x;
    let _e829 = lightEnters;
    if _e829 {
        let _e830 = plane_4;
        let _e831 = d_4;
        let _e833 = (*i);
        let _e836 = unnamed_1.cascadeDepths[_e833];
        param_7 = ((_e830 - _e831) * _e836);
        let _e838 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e838;
    } else {
        let _e839 = plane_4;
        let _e840 = d_4;
        local_7 = step(_e839, _e840);
    }
    let _e842 = local_7;
    let _e843 = v;
    v = (_e843 + _e842);
    let _e845 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e845);
    let _e847 = uv_1;
    let _e848 = offset_5;
    let _e850 = lo;
    let _e851 = hi;
    q_6 = clamp((_e847 + _e848), _e850, _e851);
    let _e853 = z;
    let _e854 = slope;
    let _e855 = offset_5;
    let _e857 = limit;
    let _e859 = limit;
    plane_5 = (_e853 + clamp(dot(_e854, _e855), -(_e857), _e859));
    let _e862 = (*i);
    let _e865 = q_6[0u];
    let _e867 = count;
    let _e870 = q_6[1u];
    let _e872 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e862) + _e865) / _e867), _e870), 0f);
    d_5 = _e872.x;
    let _e874 = lightEnters;
    if _e874 {
        let _e875 = plane_5;
        let _e876 = d_5;
        let _e878 = (*i);
        let _e881 = unnamed_1.cascadeDepths[_e878];
        param_8 = ((_e875 - _e876) * _e881);
        let _e883 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e883;
    } else {
        let _e884 = plane_5;
        let _e885 = d_5;
        local_8 = step(_e884, _e885);
    }
    let _e887 = local_8;
    let _e888 = v;
    v = (_e888 + _e887);
    let _e890 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e890);
    let _e892 = uv_1;
    let _e893 = offset_6;
    let _e895 = lo;
    let _e896 = hi;
    q_7 = clamp((_e892 + _e893), _e895, _e896);
    let _e898 = z;
    let _e899 = slope;
    let _e900 = offset_6;
    let _e902 = limit;
    let _e904 = limit;
    plane_6 = (_e898 + clamp(dot(_e899, _e900), -(_e902), _e904));
    let _e907 = (*i);
    let _e910 = q_7[0u];
    let _e912 = count;
    let _e915 = q_7[1u];
    let _e917 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e907) + _e910) / _e912), _e915), 0f);
    d_6 = _e917.x;
    let _e919 = lightEnters;
    if _e919 {
        let _e920 = plane_6;
        let _e921 = d_6;
        let _e923 = (*i);
        let _e926 = unnamed_1.cascadeDepths[_e923];
        param_9 = ((_e920 - _e921) * _e926);
        let _e928 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e928;
    } else {
        let _e929 = plane_6;
        let _e930 = d_6;
        local_9 = step(_e929, _e930);
    }
    let _e932 = local_9;
    let _e933 = v;
    v = (_e933 + _e932);
    let _e935 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e935);
    let _e937 = uv_1;
    let _e938 = offset_7;
    let _e940 = lo;
    let _e941 = hi;
    q_8 = clamp((_e937 + _e938), _e940, _e941);
    let _e943 = z;
    let _e944 = slope;
    let _e945 = offset_7;
    let _e947 = limit;
    let _e949 = limit;
    plane_7 = (_e943 + clamp(dot(_e944, _e945), -(_e947), _e949));
    let _e952 = (*i);
    let _e955 = q_8[0u];
    let _e957 = count;
    let _e960 = q_8[1u];
    let _e962 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e952) + _e955) / _e957), _e960), 0f);
    d_7 = _e962.x;
    let _e964 = lightEnters;
    if _e964 {
        let _e965 = plane_7;
        let _e966 = d_7;
        let _e968 = (*i);
        let _e971 = unnamed_1.cascadeDepths[_e968];
        param_10 = ((_e965 - _e966) * _e971);
        let _e973 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e973;
    } else {
        let _e974 = plane_7;
        let _e975 = d_7;
        local_10 = step(_e974, _e975);
    }
    let _e977 = local_10;
    let _e978 = v;
    v = (_e978 + _e977);
    let _e980 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e980);
    let _e982 = uv_1;
    let _e983 = offset_8;
    let _e985 = lo;
    let _e986 = hi;
    q_9 = clamp((_e982 + _e983), _e985, _e986);
    let _e988 = z;
    let _e989 = slope;
    let _e990 = offset_8;
    let _e992 = limit;
    let _e994 = limit;
    plane_8 = (_e988 + clamp(dot(_e989, _e990), -(_e992), _e994));
    let _e997 = (*i);
    let _e1000 = q_9[0u];
    let _e1002 = count;
    let _e1005 = q_9[1u];
    let _e1007 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e997) + _e1000) / _e1002), _e1005), 0f);
    d_8 = _e1007.x;
    let _e1009 = lightEnters;
    if _e1009 {
        let _e1010 = plane_8;
        let _e1011 = d_8;
        let _e1013 = (*i);
        let _e1016 = unnamed_1.cascadeDepths[_e1013];
        param_11 = ((_e1010 - _e1011) * _e1016);
        let _e1018 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1018;
    } else {
        let _e1019 = plane_8;
        let _e1020 = d_8;
        local_11 = step(_e1019, _e1020);
    }
    let _e1022 = local_11;
    let _e1023 = v;
    v = (_e1023 + _e1022);
    let _e1025 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1025);
    let _e1027 = uv_1;
    let _e1028 = offset_9;
    let _e1030 = lo;
    let _e1031 = hi;
    q_10 = clamp((_e1027 + _e1028), _e1030, _e1031);
    let _e1033 = z;
    let _e1034 = slope;
    let _e1035 = offset_9;
    let _e1037 = limit;
    let _e1039 = limit;
    plane_9 = (_e1033 + clamp(dot(_e1034, _e1035), -(_e1037), _e1039));
    let _e1042 = (*i);
    let _e1045 = q_10[0u];
    let _e1047 = count;
    let _e1050 = q_10[1u];
    let _e1052 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1042) + _e1045) / _e1047), _e1050), 0f);
    d_9 = _e1052.x;
    let _e1054 = lightEnters;
    if _e1054 {
        let _e1055 = plane_9;
        let _e1056 = d_9;
        let _e1058 = (*i);
        let _e1061 = unnamed_1.cascadeDepths[_e1058];
        param_12 = ((_e1055 - _e1056) * _e1061);
        let _e1063 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1063;
    } else {
        let _e1064 = plane_9;
        let _e1065 = d_9;
        local_12 = step(_e1064, _e1065);
    }
    let _e1067 = local_12;
    let _e1068 = v;
    v = (_e1068 + _e1067);
    let _e1070 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1070);
    let _e1072 = uv_1;
    let _e1073 = offset_10;
    let _e1075 = lo;
    let _e1076 = hi;
    q_11 = clamp((_e1072 + _e1073), _e1075, _e1076);
    let _e1078 = z;
    let _e1079 = slope;
    let _e1080 = offset_10;
    let _e1082 = limit;
    let _e1084 = limit;
    plane_10 = (_e1078 + clamp(dot(_e1079, _e1080), -(_e1082), _e1084));
    let _e1087 = (*i);
    let _e1090 = q_11[0u];
    let _e1092 = count;
    let _e1095 = q_11[1u];
    let _e1097 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1087) + _e1090) / _e1092), _e1095), 0f);
    d_10 = _e1097.x;
    let _e1099 = lightEnters;
    if _e1099 {
        let _e1100 = plane_10;
        let _e1101 = d_10;
        let _e1103 = (*i);
        let _e1106 = unnamed_1.cascadeDepths[_e1103];
        param_13 = ((_e1100 - _e1101) * _e1106);
        let _e1108 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1108;
    } else {
        let _e1109 = plane_10;
        let _e1110 = d_10;
        local_13 = step(_e1109, _e1110);
    }
    let _e1112 = local_13;
    let _e1113 = v;
    v = (_e1113 + _e1112);
    let _e1115 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1115);
    let _e1117 = uv_1;
    let _e1118 = offset_11;
    let _e1120 = lo;
    let _e1121 = hi;
    q_12 = clamp((_e1117 + _e1118), _e1120, _e1121);
    let _e1123 = z;
    let _e1124 = slope;
    let _e1125 = offset_11;
    let _e1127 = limit;
    let _e1129 = limit;
    plane_11 = (_e1123 + clamp(dot(_e1124, _e1125), -(_e1127), _e1129));
    let _e1132 = (*i);
    let _e1135 = q_12[0u];
    let _e1137 = count;
    let _e1140 = q_12[1u];
    let _e1142 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1132) + _e1135) / _e1137), _e1140), 0f);
    d_11 = _e1142.x;
    let _e1144 = lightEnters;
    if _e1144 {
        let _e1145 = plane_11;
        let _e1146 = d_11;
        let _e1148 = (*i);
        let _e1151 = unnamed_1.cascadeDepths[_e1148];
        param_14 = ((_e1145 - _e1146) * _e1151);
        let _e1153 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1153;
    } else {
        let _e1154 = plane_11;
        let _e1155 = d_11;
        local_14 = step(_e1154, _e1155);
    }
    let _e1157 = local_14;
    let _e1158 = v;
    v = (_e1158 + _e1157);
    let _e1160 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1160);
    let _e1162 = uv_1;
    let _e1163 = offset_12;
    let _e1165 = lo;
    let _e1166 = hi;
    q_13 = clamp((_e1162 + _e1163), _e1165, _e1166);
    let _e1168 = z;
    let _e1169 = slope;
    let _e1170 = offset_12;
    let _e1172 = limit;
    let _e1174 = limit;
    plane_12 = (_e1168 + clamp(dot(_e1169, _e1170), -(_e1172), _e1174));
    let _e1177 = (*i);
    let _e1180 = q_13[0u];
    let _e1182 = count;
    let _e1185 = q_13[1u];
    let _e1187 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1177) + _e1180) / _e1182), _e1185), 0f);
    d_12 = _e1187.x;
    let _e1189 = lightEnters;
    if _e1189 {
        let _e1190 = plane_12;
        let _e1191 = d_12;
        let _e1193 = (*i);
        let _e1196 = unnamed_1.cascadeDepths[_e1193];
        param_15 = ((_e1190 - _e1191) * _e1196);
        let _e1198 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1198;
    } else {
        let _e1199 = plane_12;
        let _e1200 = d_12;
        local_15 = step(_e1199, _e1200);
    }
    let _e1202 = local_15;
    let _e1203 = v;
    v = (_e1203 + _e1202);
    let _e1205 = v;
    return (_e1205 / 12f);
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

    let _e441 = (*p_4);
    let _e443 = unnamed.camera;
    let _e447 = unnamed_1.cascadeView;
    depth = dot((_e441 - _e443.xyz), _e447.xyz);
    let _e452 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e452);
    let _e456 = unnamed_1.cascadeSettings[3u];
    previous = _e456;
    i_1 = 0i;
    loop {
        let _e457 = i_1;
        if (_e457 < 4i) {
            let _e459 = i_1;
            let _e460 = count_1;
            if (_e459 >= _e460) {
                break;
            }
            let _e462 = i_1;
            let _e465 = unnamed_1.cascadeSplits[_e462];
            split = _e465;
            let _e466 = depth;
            let _e467 = split;
            if (_e466 <= _e467) {
                let _e469 = i_1;
                param_16 = _e469;
                let _e470 = (*p_4);
                param_17 = _e470;
                let _e471 = (*n_2);
                param_18 = _e471;
                let _e472 = (*dpdx_2);
                param_19 = _e472;
                let _e473 = (*dpdy_2);
                param_20 = _e473;
                let _e474 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e474;
                let _e475 = split;
                let _e476 = previous;
                let _e480 = unnamed_1.cascadeSettings[0u];
                band = ((_e475 - _e476) * _e480);
                let _e482 = band;
                if (_e482 > 0f) {
                    let _e484 = split;
                    let _e485 = band;
                    let _e487 = split;
                    let _e488 = depth;
                    local_16 = smoothstep((_e484 - _e485), _e487, _e488);
                } else {
                    local_16 = 0f;
                }
                let _e490 = local_16;
                f_1 = _e490;
                let _e491 = f_1;
                if (_e491 > 0f) {
                    let _e493 = v_1;
                    let _e494 = i_1;
                    let _e496 = count_1;
                    if ((_e494 + 1i) < _e496) {
                        let _e498 = i_1;
                        param_21 = (_e498 + 1i);
                        let _e500 = (*p_4);
                        param_22 = _e500;
                        let _e501 = (*n_2);
                        param_23 = _e501;
                        let _e502 = (*dpdx_2);
                        param_24 = _e502;
                        let _e503 = (*dpdy_2);
                        param_25 = _e503;
                        let _e504 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e504;
                    } else {
                        local_17 = 1f;
                    }
                    let _e505 = local_17;
                    let _e506 = f_1;
                    v_1 = mix(_e493, _e505, _e506);
                }
                let _e508 = v_1;
                return _e508;
            }
            let _e509 = split;
            previous = _e509;
            continue;
        } else {
            break;
        }
        continuing {
            let _e510 = i_1;
            i_1 = (_e510 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e423 = (*uv_2);
    let _e424 = textureSample(shadowMapTexture, shadowMapSampler, _e423);
    d_13 = _e424.x;
    let _e426 = entersSurface_u0028_();
    if _e426 {
        let _e427 = (*z_1);
        let _e428 = d_13;
        let _e430 = (*range);
        param_26 = ((_e427 - _e428) * _e430);
        let _e432 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e432;
    } else {
        let _e433 = (*z_1);
        let _e434 = d_13;
        local_18 = step(_e433, _e434);
    }
    let _e436 = local_18;
    return _e436;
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

    let _e441 = (*p_5);
    let _e443 = (*p_5);
    edge = min(_e441.xy, (vec2(1f) - _e443.xy));
    let _e449 = edge[0u];
    let _e451 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e449, _e451));
    let _e454 = fade;
    let _e455 = (_e454 == 0f);
    phi_544_ = _e455;
    if !(_e455) {
        let _e458 = (*p_5)[2u];
        phi_544_ = (_e458 < 0f);
    }
    let _e461 = phi_544_;
    phi_551_ = _e461;
    if !(_e461) {
        let _e464 = (*p_5)[2u];
        phi_551_ = (_e464 > 1f);
    }
    let _e467 = phi_551_;
    if _e467 {
        return 1f;
    }
    let _e468 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e468)));
    let _e474 = (*p_5)[2u];
    z_2 = (_e474 - 0.00024f);
    range_1 = 0f;
    let _e479 = unnamed.drawLightProjection[0][2u];
    let _e483 = unnamed.drawLightProjection[1][2u];
    let _e487 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e479, _e483, _e487)), 0.000001f));
    let _e492 = z_2;
    param_27 = _e492;
    let _e493 = (*p_5);
    param_28 = _e493.xy;
    let _e495 = range_1;
    param_29 = _e495;
    let _e496 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e496;
    let _e497 = d_14;
    a_1 = (_e497 * vec2<f32>(0.53f, 1.23f));
    let _e499 = d_14;
    b = (_e499 * vec2<f32>(1.23f, -0.53f));
    let _e501 = (*p_5);
    let _e503 = a_1;
    let _e505 = z_2;
    param_30 = _e505;
    param_31 = (_e501.xy + _e503);
    let _e506 = range_1;
    param_32 = _e506;
    let _e507 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e508 = (*p_5);
    let _e510 = a_1;
    let _e512 = z_2;
    param_33 = _e512;
    param_34 = (_e508.xy - _e510);
    let _e513 = range_1;
    param_35 = _e513;
    let _e514 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e516 = v_2;
    v_2 = (_e516 + (_e507 + _e514));
    let _e518 = (*p_5);
    let _e520 = b;
    let _e522 = z_2;
    param_36 = _e522;
    param_37 = (_e518.xy + _e520);
    let _e523 = range_1;
    param_38 = _e523;
    let _e524 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e525 = (*p_5);
    let _e527 = b;
    let _e529 = z_2;
    param_39 = _e529;
    param_40 = (_e525.xy - _e527);
    let _e530 = range_1;
    param_41 = _e530;
    let _e531 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e533 = v_2;
    v_2 = (_e533 + (_e524 + _e531));
    let _e535 = v_2;
    let _e537 = fade;
    return mix(1f, (_e535 * 0.2f), _e537);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e426 = (*at);
    (*at) = clamp(_e426, 0f, 8f);
    let _e428 = (*at);
    k_1 = min(i32(_e428), 7i);
    let _e431 = k_1;
    if (_e431 == 0i) {
        local_19 = 0f;
    } else {
        let _e433 = k_1;
        if (_e433 <= 4i) {
            let _e435 = k_1;
            let _e438 = (*smokeNear)[(_e435 - 1i)];
            local_20 = _e438;
        } else {
            let _e439 = k_1;
            let _e442 = (*smokeFar)[(_e439 - 5i)];
            local_20 = _e442;
        }
        let _e443 = local_20;
        local_19 = _e443;
    }
    let _e444 = local_19;
    before = _e444;
    let _e445 = k_1;
    if (_e445 < 4i) {
        let _e447 = k_1;
        let _e449 = (*smokeNear)[_e447];
        local_21 = _e449;
    } else {
        let _e450 = k_1;
        let _e453 = (*smokeFar)[(_e450 - 4i)];
        local_21 = _e453;
    }
    let _e454 = local_21;
    smokeAfter = _e454;
    let _e455 = before;
    let _e456 = smokeAfter;
    let _e457 = (*at);
    let _e458 = k_1;
    return exp(-(mix(_e455, _e456, (_e457 - f32(_e458)))));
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
    var phi_2437_: bool;
    var phi_2448_: bool;

    let _e438 = unnamed_1.smokeMap[3i][2u];
    if (_e438 < 0.5f) {
        return 1f;
    }
    let _e442 = unnamed_1.smokeMap[2i];
    let _e443 = (*p_6);
    at_1 = dot(_e442, vec4<f32>(_e443.x, _e443.y, _e443.z, 1f));
    let _e451 = unnamed_1.smokeMap[0i];
    let _e452 = (*p_6);
    let _e460 = unnamed_1.smokeMap[1i];
    let _e461 = (*p_6);
    uv_3 = vec2<f32>(dot(_e451, vec4<f32>(_e452.x, _e452.y, _e452.z, 1f)), dot(_e460, vec4<f32>(_e461.x, _e461.y, _e461.z, 1f)));
    let _e468 = at_1;
    let _e469 = (_e468 <= 0f);
    phi_2437_ = _e469;
    if !(_e469) {
        let _e471 = uv_3;
        phi_2437_ = any((_e471 < vec2<f32>(0f, 0f)));
    }
    let _e475 = phi_2437_;
    phi_2448_ = _e475;
    if !(_e475) {
        let _e477 = uv_3;
        let _e481 = unnamed_1.smokeMap[3i][1u];
        phi_2448_ = any((_e477 >= vec2((_e481 - 1f))));
    }
    let _e487 = phi_2448_;
    if _e487 {
        return 1f;
    }
    let _e488 = uv_3;
    a_2 = vec2<i32>(_e488);
    side = vec2<i32>(2i, 1i);
    let _e493 = unnamed_1.smokeMap[3i][0u];
    let _e496 = a_2;
    let _e497 = side;
    corner = (vec2<i32>(i32(_e493), 0i) + (_e496 * _e497));
    let _e500 = uv_3;
    let _e501 = a_2;
    f_2 = (_e500 - vec2<f32>(_e501));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e504 = n_3;
        if (_e504 < 4i) {
            let _e506 = n_3;
            let _e508 = n_3;
            smokeStep = vec2<i32>((_e506 & 1i), (_e508 >> u32(1i)));
            let _e512 = corner;
            let _e513 = smokeStep;
            let _e514 = side;
            texel_1 = (_e512 + (_e513 * _e514));
            let _e518 = smokeStep[0u];
            if (_e518 == 1i) {
                let _e521 = f_2[0u];
                local_22 = _e521;
            } else {
                let _e523 = f_2[0u];
                local_22 = (1f - _e523);
            }
            let _e525 = local_22;
            let _e527 = smokeStep[1u];
            if (_e527 == 1i) {
                let _e530 = f_2[1u];
                local_23 = _e530;
            } else {
                let _e532 = f_2[1u];
                local_23 = (1f - _e532);
            }
            let _e534 = local_23;
            share = (_e525 * _e534);
            let _e536 = share;
            let _e537 = texel_1;
            let _e538 = textureLoad(localLightDataTexture, _e537, 0i);
            let _e540 = smokeNear_1;
            smokeNear_1 = (_e540 + (_e538 * _e536));
            let _e542 = share;
            let _e543 = texel_1;
            let _e545 = textureLoad(localLightDataTexture, (_e543 + vec2<i32>(1i, 0i)), 0i);
            let _e547 = smokeFar_1;
            smokeFar_1 = (_e547 + (_e545 * _e542));
            continue;
        } else {
            break;
        }
        continuing {
            let _e549 = n_3;
            n_3 = (_e549 + 1i);
        }
    }
    let _e551 = smokeNear_1;
    param_42 = _e551;
    let _e552 = smokeFar_1;
    param_43 = _e552;
    let _e553 = at_1;
    param_44 = _e553;
    let _e554 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e554;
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
    var phi_2139_: bool;
    var phi_2146_: bool;
    var phi_2153_: bool;

    phi_2139_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e433 = (*layer)[1u];
        phi_2139_ = (_e433 <= 0f);
    }
    let _e436 = phi_2139_;
    phi_2146_ = _e436;
    if !(_e436) {
        let _e439 = (*map)[3u];
        phi_2146_ = (_e439 <= 0f);
    }
    let _e442 = phi_2146_;
    phi_2153_ = _e442;
    if !(_e442) {
        let _e445 = (*l_1)[1u];
        phi_2153_ = (_e445 <= 0.01f);
    }
    let _e448 = phi_2153_;
    if _e448 {
        return 1f;
    }
    let _e450 = (*p_7)[1u];
    let _e452 = (*layer)[0u];
    let _e455 = (*layer)[1u];
    h = max(((_e450 - _e452) / _e455), 0f);
    let _e458 = h;
    if (_e458 >= 1f) {
        return 1f;
    }
    let _e460 = (*p_7);
    let _e462 = (*l_1);
    let _e465 = (*layer)[0u];
    let _e467 = (*p_7)[1u];
    let _e470 = (*l_1)[1u];
    let _e474 = (*layer);
    let _e478 = (*map)[0u];
    at_2 = ((((_e460.xz + (_e462.xz * ((_e465 - _e467) / _e470))) - _e474.zw) * _e478) - vec2(0.5f));
    let _e482 = at_2;
    side_1 = abs(((_e482 / vec2(127.5f)) - vec2(1f)));
    let _e489 = side_1[0u];
    let _e491 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e489, _e491)));
    let _e496 = (*map)[2u];
    light_2 = _e496;
    let _e497 = inside;
    if (_e497 > 0f) {
        let _e499 = at_2;
        let _e502 = (*map)[1u];
        texel_2 = (vec2<i32>(_e499) + vec2<i32>(i32(_e502), 0i));
        let _e506 = at_2;
        f_3 = fract(_e506);
        let _e508 = texel_2;
        let _e509 = textureLoad(localLightDataTexture, _e508, 0i);
        let _e510 = texel_2;
        let _e512 = textureLoad(localLightDataTexture, (_e510 + vec2<i32>(1i, 0i)), 0i);
        let _e514 = f_3[0u];
        let _e517 = texel_2;
        let _e519 = textureLoad(localLightDataTexture, (_e517 + vec2<i32>(0i, 1i)), 0i);
        let _e520 = texel_2;
        let _e522 = textureLoad(localLightDataTexture, (_e520 + vec2<i32>(1i, 1i)), 0i);
        let _e524 = f_3[0u];
        let _e528 = f_3[1u];
        depth_1 = mix(mix(_e509, _e512, vec4(_e514)), mix(_e519, _e522, vec4(_e524)), vec4(_e528));
        let _e531 = h;
        part = i32((4f * _e531));
        let _e534 = light_2;
        let _e535 = part;
        let _e537 = depth_1[_e535];
        let _e538 = part;
        if (_e538 < 3i) {
            let _e540 = part;
            let _e543 = depth_1[(_e540 + 1i)];
            local_24 = _e543;
        } else {
            local_24 = 0f;
        }
        let _e544 = local_24;
        let _e545 = h;
        let _e551 = inside;
        light_2 = mix(_e534, exp(-(mix(_e537, _e544, fract((4f * _e545))))), _e551);
    }
    let _e553 = light_2;
    let _e555 = (*map)[3u];
    return mix(1f, _e553, _e555);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e421 = (*v_3);
    let _e422 = (*v_3);
    length2_ = dot(_e421, _e422);
    let _e424 = length2_;
    if (_e424 > 0.00000000000000000001f) {
        let _e426 = (*v_3);
        let _e427 = length2_;
        local_25 = (_e426 * inverseSqrt(_e427));
    } else {
        let _e430 = (*fallback);
        local_25 = _e430;
    }
    let _e431 = local_25;
    return _e431;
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
    var phi_2830_: bool;

    let _e459 = unnamed.sun;
    param_45 = _e459.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e461 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e461;
    let _e462 = world_1;
    param_47 = _e462;
    let _e463 = l_2;
    param_48 = _e463;
    let _e465 = unnamed_1.cloudLayer;
    param_49 = _e465;
    let _e467 = unnamed_1.cloudMap;
    param_50 = _e467;
    let _e468 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e468;
    let _e469 = world_1;
    let _e470 = smokeBall;
    let _e474 = smokeBall[3u];
    let _e475 = l_2;
    param_51 = ((_e469 + _e470.xyz) + (_e475 * _e474));
    let _e478 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e479 = clouds;
    clouds = (_e479 * _e478);
    phi_2830_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e484 = unnamed_1.cascadeView[3u];
        phi_2830_ = (_e484 < 0.5f);
    }
    let _e487 = phi_2830_;
    if _e487 {
        let _e489 = unnamed.drawLightProjection;
        let _e490 = world_1;
        let _e491 = surfaceNormal_1;
        let _e493 = (_e490 + (_e491 * 0.022f));
        shadowCoord = (_e489 * vec4<f32>(_e493.x, _e493.y, _e493.z, 1f)).xyz;
        let _e500 = shadowCoord;
        let _e504 = ((_e500.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e504.x;
        shadowCoord[1u] = _e504.y;
        let _e509 = entersSurface_u0028_();
        if _e509 {
            let _e511 = unnamed.drawLightProjection;
            let _e512 = world_1;
            let _e513 = shadowOffset;
            let _e514 = (_e512 + _e513);
            param_52 = (((_e511 * vec4<f32>(_e514.x, _e514.y, _e514.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e523 = visibility_u0028_vf3_u003b((&param_52));
            let _e524 = clouds;
            return (_e523 * _e524);
        }
        let _e526 = (*through);
        if (_e526 > 0f) {
            let _e528 = shadowCoord;
            let _e530 = unnamed.drawLightProjection;
            let _e531 = l_2;
            let _e532 = (*through);
            let _e533 = (_e531 * _e532);
            param_53 = (_e528 + ((_e530 * vec4<f32>(_e533.x, _e533.y, _e533.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e542 = visibility_u0028_vf3_u003b((&param_53));
            let _e543 = clouds;
            return (_e542 * _e543);
        }
        let _e545 = shadowCoord;
        param_54 = _e545;
        let _e546 = visibility_u0028_vf3_u003b((&param_54));
        let _e547 = clouds;
        return (_e546 * _e547);
    }
    let _e549 = (*n_4);
    let _e550 = l_2;
    if (dot(_e549, _e550) < 0f) {
        let _e553 = (*n_4);
        local_26 = -(_e553);
    } else {
        let _e555 = (*n_4);
        local_26 = _e555;
    }
    let _e556 = local_26;
    b_1 = _e556;
    let _e557 = entersSurface_u0028_();
    lightEnters_1 = _e557;
    let _e558 = lightEnters_1;
    if _e558 {
        let _e559 = world_1;
        let _e560 = shadowOffset;
        param_55 = (_e559 + _e560);
        let _e562 = l_2;
        param_56 = _e562;
        let _e563 = (*dpdx_3);
        param_57 = _e563;
        let _e564 = (*dpdy_3);
        param_58 = _e564;
        let _e565 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e566 = clouds;
        return (_e565 * _e566);
    }
    let _e568 = (*through);
    if (_e568 > 0f) {
        let _e570 = world_1;
        let _e571 = l_2;
        let _e572 = (*through);
        param_59 = (_e570 + (_e571 * _e572));
        let _e575 = b_1;
        param_60 = _e575;
        let _e576 = (*dpdx_3);
        param_61 = _e576;
        let _e577 = (*dpdy_3);
        param_62 = _e577;
        let _e578 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e579 = clouds;
        return (_e578 * _e579);
    }
    let _e581 = world_1;
    param_63 = _e581;
    let _e582 = b_1;
    param_64 = _e582;
    let _e583 = (*dpdx_3);
    param_65 = _e583;
    let _e584 = (*dpdy_3);
    param_66 = _e584;
    let _e585 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e585;
    let _e586 = mapped;
    if (_e586 > 0f) {
        let _e588 = mapped;
        let _e589 = world_1;
        param_67 = _e589;
        let _e590 = b_1;
        param_68 = _e590;
        let _e591 = l_2;
        param_69 = _e591;
        let _e592 = (*dpdx_3);
        param_70 = _e592;
        let _e593 = (*dpdy_3);
        param_71 = _e593;
        let _e594 = (*depthSlope_1);
        param_72 = _e594;
        let _e595 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e597 = clouds;
        local_27 = ((_e588 * _e595) * _e597);
    } else {
        local_27 = 0f;
    }
    let _e599 = local_27;
    return _e599;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e418 = (*c_2);
    (*c_2) = clamp(_e418, vec3(0f), vec3(1f));
    let _e422 = (*c_2);
    let _e427 = (*c_2);
    let _e429 = (*c_2);
    return select(((pow(_e422, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e427 * 12.92f), (_e429 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e421 = unnamed_1.bakedLight[0i];
    let _e424 = (*x);
    let _e425 = (*y);
    let _e428 = textureLoad(environmentMapTexture, (vec2<i32>(_e421.xy) + vec2<i32>(_e424, _e425)), 0i);
    return _e428;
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
    var phi_5158_: bool;
    var phi_5165_: bool;

    let _e440 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e440.xyz);
    phi_5158_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e447 = unnamed_1.bakedLight[0i][2u];
        phi_5158_ = (_e447 < 0.5f);
    }
    let _e450 = phi_5158_;
    phi_5165_ = _e450;
    if !(_e450) {
        let _e453 = count_2[0u];
        phi_5165_ = (_e453 < 1i);
    }
    let _e456 = phi_5165_;
    if _e456 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e457 = world_1;
    let _e460 = unnamed_1.bakedLight[1i];
    let _e465 = unnamed_1.bakedLight[2i];
    cell = ((_e457 - _e460.xyz) / _e465.xyz);
    let _e468 = count_2;
    last = vec3<f32>((_e468 - vec3(1i)));
    let _e472 = cell;
    let _e474 = cell;
    let _e475 = last;
    beyond = max(-(_e472), (_e474 - _e475));
    let _e479 = beyond[0u];
    let _e481 = beyond[1u];
    let _e483 = beyond[2u];
    if (max(_e479, max(_e481, _e483)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e487 = cell;
    let _e491 = last;
    at_3 = vec3<i32>(clamp(floor((_e487 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e491));
    let _e497 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e497) / 8i);
    let _e501 = at_3[2u];
    let _e503 = count_2[1u];
    let _e506 = at_3[1u];
    let _e509 = count_2[0u];
    let _e512 = at_3[0u];
    index = ((((_e501 * _e503) + _e506) * _e509) + _e512);
    let _e514 = index;
    let _e515 = columns;
    x_1 = ((_e514 - (i32(floor((f32(_e514) / f32(_e515)))) * _e515)) * 8i);
    let _e527 = unnamed_1.bakedLight[1i][3u];
    let _e529 = index;
    let _e530 = columns;
    y_1 = (i32(_e527) + ((_e529 / _e530) * 9i));
    let _e534 = x_1;
    param_73 = (_e534 + 3i);
    let _e536 = y_1;
    param_74 = _e536;
    let _e537 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e537.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e540 = (*n_5);
    across = vec4<f32>(1f, _e540.x, _e540.y, _e540.z);
    let _e545 = x_1;
    param_75 = _e545;
    let _e546 = y_1;
    param_76 = _e546;
    let _e547 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e548 = across;
    let _e550 = x_1;
    param_77 = (_e550 + 1i);
    let _e552 = y_1;
    param_78 = _e552;
    let _e553 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e554 = across;
    let _e556 = x_1;
    param_79 = (_e556 + 2i);
    let _e558 = y_1;
    param_80 = _e558;
    let _e559 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e560 = across;
    light_3 = vec3<f32>(dot(_e547, _e548), dot(_e553, _e554), dot(_e559, _e560));
    let _e563 = light_3;
    let _e567 = unnamed_1.skyLight[1i];
    let _e572 = unnamed.sun[3u];
    param_81 = ((max(_e563, vec3<f32>(0f, 0f, 0f)) * _e567.xyz) * _e572);
    let _e574 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e574;
}

fn debugDraw_u0028_() -> i32 {
    let _e418 = surfaceMode[2u];
    return i32(_e418);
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
    let _e432 = (*view);
    if (_e432 == 1i) {
        let _e434 = (*base);
        param_82 = _e434;
        let _e435 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e435;
    } else {
        let _e436 = (*view);
        if (_e436 == 2i) {
            let _e438 = (*n_6);
            c_3 = clamp(((_e438 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e445 = (*view);
            if (_e445 == 3i) {
                let _e447 = (*roughness);
                c_3 = vec3(_e447);
            } else {
                let _e449 = (*view);
                if (_e449 == 4i) {
                    let _e451 = world_1;
                    let _e453 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e451, _e453.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e462 = (*view);
                    if (_e462 == 5i) {
                        let _e464 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e464 + 1i)) * 10368889u) & 16777215u);
                        let _e469 = id;
                        let _e473 = id;
                        let _e478 = id;
                        c_3 = (vec3<f32>(f32((_e469 >> u32(16i))), f32(((_e473 >> u32(8i)) & 255u)), f32((_e478 & 255u))) / vec3(255f));
                    } else {
                        let _e484 = (*view);
                        if (_e484 == 6i) {
                            let _e486 = (*direct);
                            param_83 = _e486;
                            let _e487 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e487;
                        } else {
                            let _e488 = (*view);
                            if (_e488 == 7i) {
                                let _e490 = (*indirect);
                                param_84 = _e490;
                                let _e491 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e491;
                            } else {
                                let _e492 = (*view);
                                if (_e492 == 8i) {
                                    let _e494 = (*reflection);
                                    param_85 = _e494;
                                    let _e495 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e495;
                                } else {
                                    let _e496 = (*view);
                                    if (_e496 == 9i) {
                                        let _e498 = (*shadow);
                                        c_3 = vec3(_e498);
                                    } else {
                                        let _e500 = (*view);
                                        if (_e500 == 12i) {
                                            let _e502 = (*n_6);
                                            param_86 = _e502;
                                            let _e503 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e503;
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
    let _e504 = c_3;
    return vec4<f32>(_e504.x, _e504.y, _e504.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e422 = unnamed.sun[3u];
    let _e423 = (*c_4);
    (*c_4) = (_e423 * _e422);
    let _e425 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e425 - vec3(0.68f)));
    let _e429 = (*c_4);
    let _e431 = toe;
    let _e433 = toe;
    (*c_4) = (min(_e429, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e431 * 0.34f) / (_e433 + vec3(0.34f))));
    let _e438 = (*c_4);
    (*c_4) = (((_e438 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e444 = (*c_4);
    let _e447 = (*c_4);
    (*c_4) = mix(vec3(dot(_e444, vec3<f32>(0.24f, 0.67f, 0.09f))), _e447, vec3(1.11f));
    let _e451 = (*c_4)[2u];
    let _e455 = (*c_4);
    (*c_4) = (_e455 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e451))));
    let _e457 = (*c_4);
    let _e458 = (*ndc_1);
    let _e459 = (*ndc_1);
    return (_e457 * (1f - (0.105f * dot(_e458, _e459))));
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

    let _e430 = (*dir)[1u];
    up = max(_e430, 0f);
    let _e433 = unnamed.fog;
    let _e435 = up;
    c_5 = mix(_e433.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e435)));
    let _e439 = c_5;
    let _e440 = up;
    c_5 = mix(_e439, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e440)));
    let _e444 = (*light_4);
    halo = pow(_e444, 9f);
    let _e446 = halo;
    let _e448 = c_5;
    c_5 = (_e448 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e446));
    let _e450 = (*dir);
    let _e452 = up;
    let _e458 = unnamed.camera[3u];
    st = ((_e450.xz * (1.65f / (_e452 + 0.085f))) + vec2<f32>((_e458 * 0.009f), 0f));
    let _e462 = st;
    param_87 = _e462;
    let _e463 = noise2_u0028_vf2_u003b((&param_87));
    let _e465 = st;
    param_88 = (_e465 * 2.15f);
    let _e467 = noise2_u0028_vf2_u003b((&param_88));
    let _e470 = st;
    param_89 = (_e470 * 5.2f);
    let _e472 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e463) + (0.29f * _e467)) + (0.16f * _e472));
    let _e475 = cloud;
    let _e477 = up;
    cover = (smoothstep(0.48f, 0.72f, _e475) * smoothstep(0.015f, 0.19f, _e477));
    let _e480 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e480)));
    let _e484 = c_5;
    let _e485 = cloudTint;
    let _e486 = halo;
    let _e489 = cover;
    c_5 = mix(_e484, (_e485 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e486)), vec3((_e489 * 0.85f)));
    let _e493 = (*light_4);
    let _e496 = (*light_4);
    let _e501 = c_5;
    c_5 = (_e501 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e493, 74f) * 0.55f) + (0.62f * pow(_e496, 580f)))));
    let _e503 = c_5;
    let _e504 = (*light_4);
    return (_e503 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e504)));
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

    let _e426 = screenPosition[3u];
    reach_1 = _e426;
    let _e427 = reach_1;
    if (_e427 <= 0f) {
        return 1f;
    }
    let _e429 = screenPosition;
    let _e432 = screenPosition[2u];
    ndc_2 = (_e429.xy / vec2(_e432));
    let _e435 = ndc_2;
    uv_4 = ((_e435 * 0.5f) + vec2(0.5f));
    let _e440 = uv_4[1u];
    uv_4[1u] = (1f - _e440);
    let _e443 = uv_4;
    let _e444 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e443, 0f);
    d_15 = _e444.x;
    let _e446 = d_15;
    if (_e446 >= 0.9999998f) {
        return 1f;
    }
    let _e449 = unnamed_1.cameraInverse;
    let _e450 = ndc_2;
    let _e451 = d_15;
    hit_1 = (_e449 * vec4<f32>(_e450.x, _e450.y, _e451, 1f));
    let _e457 = hit_1[3u];
    let _e458 = hit_1;
    let _e461 = (_e458.xyz / vec3(_e457));
    hit_1[0u] = _e461.x;
    hit_1[1u] = _e461.y;
    hit_1[2u] = _e461.z;
    let _e468 = hit_1;
    let _e470 = world_1;
    behind = (_e468.xyz - _e470);
    let _e472 = behind;
    let _e473 = world_1;
    let _e475 = unnamed.camera;
    if (dot(_e472, (_e473 - _e475.xyz)) > 0f) {
        let _e480 = behind;
        local_28 = length(_e480);
    } else {
        local_28 = 0f;
    }
    let _e482 = local_28;
    gap_2 = _e482;
    let _e483 = reach_1;
    let _e484 = gap_2;
    return smoothstep(0f, _e483, _e484);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e418 = surfaceMode[3u];
    return i32(_e418);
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

    let _e428 = unnamed.fog[3u];
    if (_e428 <= 0f) {
        let _e430 = (*c_6);
        return _e430;
    }
    let _e431 = world_1;
    let _e433 = unnamed.camera;
    path = (_e431 - _e433.xyz);
    let _e436 = path;
    dist = length(_e436);
    let _e438 = path;
    let _e439 = dist;
    let _e444 = unnamed.sun;
    light_5 = max(0f, dot((_e438 / vec3(max(_e439, 0.001f))), _e444.xyz));
    let _e450 = unnamed.fog[3u];
    let _e452 = dist;
    let _e457 = world_1[1u];
    air = (1f - exp(((-(_e450) * max(0f, (_e452 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e457 * 0.05f)), 0f, 1f))))));
    let _e466 = light_5;
    param_90 = _e466;
    let _e467 = hazeColor_u0028_f1_u003b((&param_90));
    let _e468 = light_5;
    param_91 = _e468;
    let _e469 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e467 + _e469);
    let _e471 = (*c_6);
    let _e472 = airColor;
    param_92 = _e472;
    let _e473 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e474 = air;
    return mix(_e471, _e473, vec3(_e474));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e423 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e423);
    let _e425 = side_2;
    let _e427 = (*at_4);
    (*at_4) = (_e427 & vec2((_e425 - 1i)));
    let _e430 = (*layer_1);
    let _e431 = side_2;
    let _e437 = (*at_4)[0u];
    let _e442 = (*at_4)[1u];
    let _e444 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e430 * (_e431 >> u32(2i)))) + (_e437 >> u32(2i))), _e442), 0i);
    let _e446 = (*at_4)[0u];
    let _e447 = (_e446 & 3i);
    return select(select(select(_e444[0i], _e444[1i], (1i == _e447)), _e444[2i], (2i == _e447)), _e444[3i], (3i == _e447));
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
    var phi_3206_: bool;

    let _e438 = (*layer_2);
    if (_e438 == 0i) {
        let _e443 = unnamed_1.rainMap[2i][2u];
        local_29 = _e443;
    } else {
        let _e447 = unnamed_1.rainMap[2i][3u];
        local_29 = _e447;
    }
    let _e448 = local_29;
    if (_e448 < 0.5f) {
        return 0f;
    }
    let _e450 = (*layer_2);
    let _e453 = unnamed_1.rainMap[_e450];
    window = _e453;
    let _e454 = (*p_8);
    let _e456 = window;
    let _e459 = (*p_8)[1u];
    let _e465 = unnamed_1.rainMap[2i][0u];
    let _e468 = (*n_7);
    at_5 = ((((_e454.xz + (_e456.zw * _e459)) / vec2(_e465)) + (_e468.xz * 1.5f)) - vec2(0.5f));
    let _e475 = (*p_8)[1u];
    let _e479 = unnamed_1.rainMap[2i][0u];
    let _e482 = (*n_7)[1u];
    height = (_e475 + ((1.5f * _e479) * _e482));
    let _e485 = at_5;
    first = floor(_e485);
    let _e487 = first;
    let _e488 = window;
    inside_1 = (_e487 - _e488.xy);
    let _e491 = inside_1;
    let _e493 = any((_e491 < vec2<f32>(0f, 0f)));
    phi_3206_ = _e493;
    if !(_e493) {
        let _e495 = inside_1;
        let _e499 = unnamed_1.rainMap[2i][1u];
        phi_3206_ = any((_e495 >= vec2((_e499 - 1f))));
    }
    let _e505 = phi_3206_;
    if _e505 {
        return 0f;
    }
    let _e506 = first;
    texel_3 = vec2<i32>(_e506);
    let _e508 = at_5;
    let _e509 = first;
    f_4 = (_e508 - _e509);
    let _e511 = texel_3;
    param_93 = _e511;
    let _e512 = (*layer_2);
    param_94 = _e512;
    let _e513 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e514 = texel_3;
    param_95 = (_e514 + vec2<i32>(1i, 0i));
    let _e516 = (*layer_2);
    param_96 = _e516;
    let _e517 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e518 = texel_3;
    param_97 = (_e518 + vec2<i32>(0i, 1i));
    let _e520 = (*layer_2);
    param_98 = _e520;
    let _e521 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e522 = texel_3;
    param_99 = (_e522 + vec2<i32>(1i, 1i));
    let _e524 = (*layer_2);
    param_100 = _e524;
    let _e525 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e513, _e517, _e521, _e525);
    let _e527 = above;
    let _e528 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e527 > vec4(_e528)));
    let _e533 = covered[0u];
    let _e535 = covered[1u];
    let _e537 = f_4[0u];
    let _e540 = covered[2u];
    let _e542 = covered[3u];
    let _e544 = f_4[0u];
    let _e547 = f_4[1u];
    return mix(mix(_e533, _e535, _e537), mix(_e540, _e542, _e544), _e547);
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

    let _e431 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e431);
    let _e435 = unnamed_1.weatherData[2i];
    let _e440 = unnamed_1.weatherData[3i][3u];
    slant = (_e435.xy / vec2(max(_e440, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e444 = i_2;
        if (_e444 < 8i) {
            let _e446 = i_2;
            let _e447 = count_3;
            if (_e446 >= _e447) {
                break;
            }
            let _e449 = i_2;
            let _e454 = unnamed_1.weatherData[(4i + (2i * _e449))];
            lo_1 = _e454.xyz;
            let _e456 = i_2;
            let _e461 = unnamed_1.weatherData[(5i + (2i * _e456))];
            hi_1 = _e461.xyz;
            let _e464 = lo_1[1u];
            let _e466 = (*p_9)[1u];
            h_1 = (_e464 - _e466);
            let _e468 = h_1;
            if (_e468 < 0f) {
                continue;
            }
            let _e470 = (*p_9);
            let _e472 = slant;
            let _e473 = h_1;
            q_14 = (_e470.xz - (_e472 * _e473));
            let _e477 = q_14[0u];
            let _e479 = lo_1[0u];
            let _e482 = hi_1[0u];
            let _e484 = q_14[0u];
            let _e488 = q_14[1u];
            let _e490 = lo_1[2u];
            let _e493 = hi_1[2u];
            let _e495 = q_14[1u];
            inside_2 = min(min((_e477 - _e479), (_e482 - _e484)), min((_e488 - _e490), (_e493 - _e495)));
            let _e499 = h_1;
            edge_1 = (0.08f + (0.03f * _e499));
            let _e502 = cover_1;
            let _e503 = edge_1;
            let _e505 = edge_1;
            let _e506 = inside_2;
            cover_1 = max(_e502, smoothstep(-(_e503), _e505, _e506));
            continue;
        } else {
            break;
        }
        continuing {
            let _e509 = i_2;
            i_2 = (_e509 + 1i);
        }
    }
    let _e511 = cover_1;
    return _e511;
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

    let _e433 = unnamed_1.weatherData[1i][2u];
    flash = _e433;
    let _e434 = flash;
    if (NO_WEATHER || (_e434 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e437 = world_1;
    param_101 = _e437;
    let _e438 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e439 = surfaceNormal_1;
    param_102 = _e439;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e440 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e441 = world_1;
    param_104 = _e441;
    param_105 = _e440;
    param_106 = 0i;
    let _e442 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e438, _e442);
    let _e444 = cover_2;
    open = (1f - (0.75f * _e444));
    let _e447 = flash;
    let _e448 = open;
    let _e452 = unnamed_1.weatherData[3i];
    let _e455 = (*base_1);
    let _e457 = (*metallic);
    let _e460 = (*ao);
    let _e463 = (*n_8)[1u];
    return (((((_e452.xyz * (_e447 * _e448)) * _e455) * (1f - _e457)) * _e460) * (0.35f + (0.65f * max(_e463, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e419 = (*uv_5);
    let _e420 = (*pitch);
    let _e425 = (*pitch);
    return ((vec2(1f) + (_e419 * (_e420 - 2f))) / vec2(_e425));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4218_: bool;

    let _e419 = (*ray);
    a_3 = abs(_e419);
    let _e422 = a_3[0u];
    let _e424 = a_3[1u];
    let _e425 = (_e422 >= _e424);
    phi_4218_ = _e425;
    if _e425 {
        let _e427 = a_3[0u];
        let _e429 = a_3[2u];
        phi_4218_ = (_e427 >= _e429);
    }
    let _e432 = phi_4218_;
    if _e432 {
        let _e434 = (*ray)[0u];
        return select(1i, 0i, (_e434 >= 0f));
    }
    let _e438 = a_3[1u];
    let _e440 = a_3[2u];
    if (_e438 >= _e440) {
        let _e443 = (*ray)[1u];
        return select(3i, 2i, (_e443 >= 0f));
    }
    let _e447 = (*ray)[2u];
    return select(5i, 4i, (_e447 >= 0f));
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

    let _e427 = (*d_16);
    param_107 = _e427;
    let _e428 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e428;
    let _e429 = face;
    if (_e429 < 2i) {
        let _e431 = face;
        if (_e431 == 0i) {
            let _e434 = (*d_16)[2u];
            local_30 = -(_e434);
        } else {
            let _e437 = (*d_16)[2u];
            local_30 = _e437;
        }
        let _e438 = local_30;
        let _e440 = (*d_16)[1u];
        let _e444 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e438, -(_e440)) / vec2(abs(_e444)));
    } else {
        let _e448 = face;
        if (_e448 < 4i) {
            let _e451 = (*d_16)[0u];
            let _e452 = face;
            if (_e452 == 2i) {
                let _e455 = (*d_16)[2u];
                local_31 = _e455;
            } else {
                let _e457 = (*d_16)[2u];
                local_31 = -(_e457);
            }
            let _e459 = local_31;
            let _e462 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e451, _e459) / vec2(abs(_e462)));
        } else {
            let _e466 = face;
            if (_e466 == 4i) {
                let _e469 = (*d_16)[0u];
                local_32 = _e469;
            } else {
                let _e471 = (*d_16)[0u];
                local_32 = -(_e471);
            }
            let _e473 = local_32;
            let _e475 = (*d_16)[1u];
            let _e479 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e473, -(_e475)) / vec2(abs(_e479)));
        }
    }
    let _e483 = face;
    let _e486 = st_1;
    param_108 = ((_e486 * 0.5f) + vec2(0.5f));
    let _e490 = (*pitch_1);
    param_109 = _e490;
    let _e491 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e483), 0f) + _e491);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e426 = unnamed_1.localLights[0i][2u];
    c_7 = _e426;
    let _e430 = unnamed_1.localLights[0i][3u];
    s = _e430;
    let _e431 = c_7;
    let _e433 = (*direction)[0u];
    let _e435 = s;
    let _e437 = (*direction)[2u];
    let _e441 = (*direction)[1u];
    let _e442 = s;
    let _e444 = (*direction)[0u];
    let _e446 = c_7;
    let _e448 = (*direction)[2u];
    param_110 = vec3<f32>(((_e431 * _e433) - (_e435 * _e437)), _e441, ((_e442 * _e444) + (_e446 * _e448)));
    let _e452 = (*pitch_2);
    param_111 = _e452;
    let _e453 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    return _e453;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e420 = (*face_1);
    let _e421 = (*layer_3);
    let _e426 = (*grid);
    let _e428 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e420 + vec2<f32>(0f, (6f + (8f * _e421)))) / _e426), 0f);
    return _e428.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e424 = (*roughness_1);
    row = (_e424 * 5f);
    let _e426 = (*face_2);
    let _e427 = row;
    let _e429 = (*layer_4);
    lo_2 = (_e426 + vec2<f32>(0f, (floor(_e427) + (8f * _e429))));
    let _e434 = (*face_2);
    let _e435 = row;
    let _e437 = (*layer_4);
    hi_2 = (_e434 + vec2<f32>(0f, (ceil(_e435) + (8f * _e437))));
    let _e442 = lo_2;
    let _e443 = (*grid_1);
    let _e445 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e442 / _e443), 0f);
    let _e447 = hi_2;
    let _e448 = (*grid_1);
    let _e450 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e447 / _e448), 0f);
    let _e452 = row;
    return mix(_e445.xyz, _e450.xyz, vec3(fract(_e452)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_33: vec3<f32>;

    let _e427 = (*i_3);
    let _e432 = unnamed_1.reflectionData[(4i + (2i * _e427))];
    center_1 = _e432.xyz;
    let _e434 = (*i_3);
    let _e439 = unnamed_1.reflectionData[(5i + (2i * _e434))];
    extents = _e439.xyz;
    let _e441 = center_1;
    let _e442 = extents;
    let _e444 = (*p_10);
    low = ((_e441 - _e442) - _e444);
    let _e446 = center_1;
    let _e447 = extents;
    let _e449 = (*p_10);
    high = ((_e446 + _e447) - _e449);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e451 = axis;
        if (_e451 < 3i) {
            let _e453 = axis;
            let _e455 = (*r)[_e453];
            if (abs(_e455) >= 0.000001f) {
                let _e458 = t_1;
                let _e459 = axis;
                let _e461 = low[_e459];
                let _e462 = axis;
                let _e464 = (*r)[_e462];
                let _e466 = axis;
                let _e468 = high[_e466];
                let _e469 = axis;
                let _e471 = (*r)[_e469];
                t_1 = min(_e458, max((_e461 / _e464), (_e468 / _e471)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e475 = axis;
            axis = (_e475 + 1i);
        }
    }
    let _e477 = t_1;
    if (_e477 < 100000000000000000000000000000f) {
        let _e479 = (*p_10);
        let _e480 = (*r);
        let _e481 = t_1;
        let _e485 = center_1;
        local_33 = ((_e479 + (_e480 * max(_e481, 0f))) - _e485);
    } else {
        let _e487 = (*r);
        local_33 = _e487;
    }
    let _e488 = local_33;
    return _e488;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin: f32;
    var local_34: f32;

    let _e424 = (*i_4);
    let _e429 = unnamed_1.reflectionData[(4i + (2i * _e424))];
    shape = _e429;
    let _e430 = (*i_4);
    let _e435 = unnamed_1.reflectionData[(5i + (2i * _e430))];
    size_2 = _e435;
    let _e436 = size_2;
    let _e438 = (*p_11);
    let _e439 = shape;
    inside_3 = (_e436.xyz - abs((_e438 - _e439.xyz)));
    let _e445 = inside_3[0u];
    let _e447 = inside_3[1u];
    let _e449 = inside_3[2u];
    margin = min(_e445, min(_e447, _e449));
    let _e452 = margin;
    if (_e452 <= 0f) {
        return 0f;
    }
    let _e455 = shape[3u];
    if (_e455 > 0f) {
        let _e457 = margin;
        let _e459 = shape[3u];
        local_34 = min((_e457 / _e459), 1f);
    } else {
        local_34 = 1f;
    }
    let _e462 = local_34;
    return _e462;
}

fn octahedral_u0028_vf3_u003b(d_17: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e420 = (*d_17);
    a_4 = abs(_e420);
    let _e422 = (*d_17);
    let _e425 = a_4[0u];
    let _e427 = a_4[1u];
    let _e430 = a_4[2u];
    p_12 = (_e422.xy / vec2(((_e425 + _e427) + _e430)));
    let _e435 = (*d_17)[2u];
    if (_e435 < 0f) {
        let _e437 = p_12;
        let _e443 = p_12[0u];
        let _e447 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e437.yx)) * vec2<f32>(select(-1f, 1f, (_e443 >= 0f)), select(-1f, 1f, (_e447 >= 0f))));
    }
    let _e452 = p_12;
    return ((_e452 * 0.5f) + vec2(0.5f));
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

    let _e465 = unnamed_1.bakedLight[3i];
    count_4 = vec3<i32>(_e465.xyz);
    let _e469 = count_4[0u];
    if (_e469 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e473 = unnamed_1.bakedLight[2i];
    spacing = _e473.xyz;
    let _e475 = count_4;
    last_1 = vec3<f32>((_e475 - vec3(1i)));
    let _e479 = world_1;
    let _e482 = unnamed_1.bakedLight[1i];
    let _e485 = spacing;
    cell_1 = ((_e479 - _e482.xyz) / _e485);
    let _e487 = cell_1;
    let _e489 = cell_1;
    let _e490 = last_1;
    beyond_1 = max(max(-(_e487), (_e489 - _e490)), vec3<f32>(0f, 0f, 0f));
    let _e495 = beyond_1[0u];
    let _e497 = beyond_1[1u];
    let _e499 = beyond_1[2u];
    inside_4 = min((2f - (2f * max(_e495, max(_e497, _e499)))), 1f);
    let _e505 = inside_4;
    if (_e505 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e508 = spacing[0u];
    let _e510 = spacing[1u];
    let _e512 = spacing[2u];
    nearest = min(_e508, min(_e510, _e512));
    let _e515 = world_1;
    let _e516 = (*n_9);
    let _e518 = (*v_4);
    let _e522 = nearest;
    from_ = (_e515 + ((((_e516 * 0.6f) + (_e518 * 0.4f)) * 0.25f) * _e522));
    let _e525 = cell_1;
    let _e527 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e525), vec3<f32>(0f, 0f, 0f), _e527));
    let _e530 = cell_1;
    let _e531 = low_1;
    part_1 = clamp((_e530 - vec3<f32>(_e531)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e538 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e538) / 8i);
    let _e541 = (*n_9);
    across_1 = vec4<f32>(1f, _e541.x, _e541.y, _e541.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e546 = i_5;
        if (_e546 < 8i) {
            let _e548 = i_5;
            let _e550 = i_5;
            let _e554 = i_5;
            corner_1 = vec3<i32>((_e548 & 1i), ((_e550 >> u32(1i)) & 1i), (_e554 >> u32(2i)));
            let _e558 = part_1;
            let _e561 = part_1;
            let _e562 = corner_1;
            share_1 = mix((vec3(1f) - _e558), _e561, vec3<f32>(_e562));
            let _e566 = share_1[0u];
            let _e568 = share_1[1u];
            let _e571 = share_1[2u];
            weight_1 = ((_e566 * _e568) * _e571);
            let _e573 = weight_1;
            if (_e573 < 0.0001f) {
                continue;
            }
            let _e575 = low_1;
            let _e576 = corner_1;
            let _e578 = count_4;
            at_6 = min((_e575 + _e576), (_e578 - vec3(1i)));
            let _e583 = at_6[2u];
            let _e585 = count_4[1u];
            let _e588 = at_6[1u];
            let _e591 = count_4[0u];
            let _e594 = at_6[0u];
            index_1 = ((((_e583 * _e585) + _e588) * _e591) + _e594);
            let _e596 = index_1;
            let _e597 = columns_1;
            x_2 = ((_e596 - (i32(floor((f32(_e596) / f32(_e597)))) * _e597)) * 8i);
            let _e609 = unnamed_1.bakedLight[1i][3u];
            let _e611 = index_1;
            let _e612 = columns_1;
            y_2 = (i32(_e609) + ((_e611 / _e612) * 9i));
            let _e618 = unnamed_1.bakedLight[1i];
            let _e620 = at_6;
            let _e622 = spacing;
            probe = (_e618.xyz + (vec3<f32>(_e620) * _e622));
            let _e625 = probe;
            let _e626 = world_1;
            param_112 = (_e625 - _e626);
            let _e628 = (*n_9);
            param_113 = _e628;
            let _e629 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_112), (&param_113));
            let _e630 = (*n_9);
            facing = ((0.5f * dot(_e629, _e630)) + 0.5f);
            let _e634 = facing;
            let _e635 = facing;
            let _e638 = weight_1;
            weight_1 = (_e638 * ((_e634 * _e635) + 0.05f));
            let _e640 = from_;
            let _e641 = probe;
            away_1 = (_e640 - _e641);
            let _e643 = away_1;
            range_2 = length(_e643);
            let _e645 = x_2;
            let _e647 = y_2;
            let _e653 = away_1;
            param_114 = _e653;
            let _e654 = (*n_9);
            param_115 = _e654;
            let _e655 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_114), (&param_115));
            param_116 = _e655;
            let _e656 = octahedral_u0028_vf3_u003b((&param_116));
            tile = ((vec2<f32>(f32(_e645), f32((_e647 + 1i))) + vec2(1f)) + (_e656 * 6f));
            let _e661 = unnamed_1.bakedLight[0i];
            let _e663 = tile;
            let _e665 = textureDimensions(environmentMapTexture, 0i);
            let _e669 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e661.xy + _e663) / vec2<f32>(vec2<i32>(_e665))), 0f);
            moments = _e669.xy;
            let _e671 = range_2;
            let _e673 = moments[0u];
            if (_e671 > _e673) {
                let _e676 = moments[1u];
                let _e678 = moments[0u];
                let _e680 = moments[0u];
                variance = abs((_e676 - (_e678 * _e680)));
                let _e684 = range_2;
                let _e686 = moments[0u];
                past = (_e684 - _e686);
                let _e688 = variance;
                let _e689 = variance;
                let _e690 = past;
                let _e691 = past;
                seen = (_e688 / max((_e689 + (_e690 * _e691)), 0.00000001f));
                let _e696 = seen;
                let _e697 = seen;
                let _e699 = seen;
                let _e702 = weight_1;
                weight_1 = (_e702 * max(((_e696 * _e697) * _e699), 0.0001f));
            }
            let _e704 = x_2;
            param_117 = (_e704 + 3i);
            let _e706 = y_2;
            param_118 = _e706;
            let _e707 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_117), (&param_118));
            if (_e707.x < 0.5f) {
                let _e710 = weight_1;
                weight_1 = (_e710 * 0.001f);
            }
            let _e712 = weight_1;
            let _e713 = x_2;
            param_119 = _e713;
            let _e714 = y_2;
            param_120 = _e714;
            let _e715 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_119), (&param_120));
            let _e716 = across_1;
            let _e718 = x_2;
            param_121 = (_e718 + 1i);
            let _e720 = y_2;
            param_122 = _e720;
            let _e721 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_121), (&param_122));
            let _e722 = across_1;
            let _e724 = x_2;
            param_123 = (_e724 + 2i);
            let _e726 = y_2;
            param_124 = _e726;
            let _e727 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_123), (&param_124));
            let _e728 = across_1;
            let _e733 = light_6;
            light_6 = (_e733 + (max(vec3<f32>(dot(_e715, _e716), dot(_e721, _e722), dot(_e727, _e728)), vec3<f32>(0f, 0f, 0f)) * _e712));
            let _e735 = weight_1;
            let _e736 = total;
            total = (_e736 + _e735);
            continue;
        } else {
            break;
        }
        continuing {
            let _e738 = i_5;
            i_5 = (_e738 + 1i);
        }
    }
    let _e740 = light_6;
    let _e741 = total;
    let _e744 = (_e740 / vec3(max(_e741, 0.000000000001f)));
    let _e745 = inside_4;
    return vec4<f32>(_e744.x, _e744.y, _e744.z, _e745);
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

    let _e431 = lightmapCoord_1[2u];
    chart = i32((_e431 + 0.5f));
    let _e437 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e437);
    let _e439 = chart;
    let _e440 = width;
    let _e451 = unnamed_1.bakedLight[2i][3u];
    let _e453 = chart;
    let _e454 = width;
    param_125 = (_e439 - (i32(floor((f32(_e439) / f32(_e440)))) * _e440));
    param_126 = (i32(_e451) + (_e453 / _e454));
    let _e457 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_125), (&param_126));
    place = _e457;
    let _e460 = unnamed_1.bakedLight[0i];
    let _e462 = place;
    let _e467 = lightmapCoord_1;
    let _e470 = place;
    at_7 = (((_e460.xy + _e462.xy) + vec2(0.5f)) + (clamp(_e467.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e470.zw - vec2(1f))));
    let _e476 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e476));
    let _e479 = at_7;
    let _e480 = size_3;
    let _e482 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e479 / _e480), 0f);
    light_7 = _e482.xyz;
    let _e484 = at_7;
    let _e488 = unnamed_1.bakedLight[0i][3u];
    let _e491 = size_3;
    let _e493 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e484 + vec2<f32>(0f, _e488)) / _e491), 0f);
    from_1 = _e493.xyz;
    let _e495 = from_1;
    let _e496 = surfaceNormal_1;
    param_127 = _e496;
    let _e497 = (*n_10);
    param_128 = _e497;
    let _e498 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    flatLight = (1f + max(dot(_e495, _e498), 0f));
    let _e502 = light_7;
    let _e503 = from_1;
    let _e504 = (*n_10);
    let _e507 = flatLight;
    return (_e502 * clamp(((1f + dot(_e503, _e504)) / _e507), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_35: vec4<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var phi_7599_: bool;

    phi_7599_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e427 = unnamed_1.bakedLight[0i][2u];
        phi_7599_ = (_e427 < 0.5f);
    }
    let _e430 = phi_7599_;
    if _e430 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e433 = unnamed_1.skyLight[1i];
    let _e434 = _e433.xyz;
    let _e440 = lightmapCoord_1[2u];
    if (_e440 > -0.5f) {
        let _e442 = (*n_11);
        param_129 = _e442;
        let _e443 = lightmapLight_u0028_vf3_u003b((&param_129));
        local_35 = vec4<f32>(_e443.x, _e443.y, _e443.z, 1f);
    } else {
        let _e448 = (*n_11);
        param_130 = _e448;
        let _e449 = (*v_5);
        param_131 = _e449;
        let _e450 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
        local_35 = _e450;
    }
    let _e451 = local_35;
    return (vec4<f32>(_e434.x, _e434.y, _e434.z, 1f) * _e451);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7084_: bool;

    phi_7084_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e421 = unnamed_1.reflectionData[3i][0u];
        phi_7084_ = (_e421 < 0.5f);
    }
    let _e424 = phi_7084_;
    if _e424 {
        return 1f;
    }
    let _e425 = gl_FragCoord_1;
    let _e428 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e425.xy), 0i);
    return _e428.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e419 = (*ndc_3);
    uv_6 = ((_e419.xy * 0.5f) + vec2(0.5f));
    let _e425 = uv_6[1u];
    uv_6[1u] = (1f - _e425);
    let _e428 = uv_6;
    return _e428;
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
    var phi_6461_: bool;
    var phi_6468_: bool;
    var phi_6476_: bool;
    var phi_6483_: bool;
    var phi_6641_: bool;
    var phi_6662_: bool;

    let _e476 = unnamed_1.reflectionData[0i];
    settings = _e476;
    let _e479 = unnamed_1.reflectionData[1i];
    history = _e479;
    phi_6461_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e484 = unnamed_1.reflectionData[3i][1u];
        phi_6461_ = (_e484 < 0.5f);
    }
    let _e487 = phi_6461_;
    phi_6468_ = _e487;
    if !(_e487) {
        let _e490 = history[2u];
        phi_6468_ = (_e490 < 0.5f);
    }
    let _e493 = phi_6468_;
    phi_6476_ = _e493;
    if !(_e493) {
        let _e495 = (*roughness_2);
        let _e497 = history[0u];
        phi_6476_ = (_e495 >= _e497);
    }
    let _e500 = phi_6476_;
    phi_6483_ = _e500;
    if !(_e500) {
        let _e503 = settings[0u];
        phi_6483_ = (_e503 <= 0f);
    }
    let _e506 = phi_6483_;
    if _e506 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e507 = (*v_6);
    let _e509 = (*n_12);
    r_1 = reflect(-(_e507), _e509);
    let _e512 = history[0u];
    let _e515 = history[0u];
    let _e516 = (*roughness_2);
    let _e519 = r_1;
    let _e520 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e512), _e515, _e516)) * (1f - smoothstep(0.55f, 0.9f, dot(_e519, _e520))));
    let _e525 = fade_1;
    if (_e525 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e528 = settings[1u];
    reach_2 = _e528;
    let _e530 = settings[3u];
    thickness = _e530;
    let _e532 = settings[2u];
    steps = i32(_e532);
    let _e535 = unnamed.camera;
    let _e537 = world_1;
    eyeDistance = distance(_e535.xyz, _e537);
    let _e539 = world_1;
    let _e540 = (*n_12);
    let _e541 = eyeDistance;
    start_1 = (_e539 + (_e540 * max(0.01f, (0.002f * _e541))));
    let _e548 = unnamed_1.reflectionMatrices[0i];
    let _e549 = start_1;
    origin_1 = (_e548 * vec4<f32>(_e549.x, _e549.y, _e549.z, 1f));
    let _e557 = unnamed_1.reflectionMatrices[0i];
    let _e558 = r_1;
    along = (_e557 * vec4<f32>(_e558.x, _e558.y, _e558.z, 0f));
    let _e565 = history[1u];
    if (_e565 < 0f) {
        local_36 = 0f;
    } else {
        let _e567 = gl_FragCoord_1;
        let _e570 = history[1u];
        local_36 = fract((52.982918f * fract(dot((_e567.xy + vec2((5.588238f * _e570))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e578 = local_36;
    early = _e578;
    last_2 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e579 = k_2;
        if (_e579 <= 64i) {
            let _e581 = k_2;
            let _e582 = steps;
            if (_e581 > _e582) {
                break;
            }
            let _e584 = k_2;
            let _e586 = early;
            let _e588 = steps;
            f_5 = ((f32(_e584) - _e586) / f32(_e588));
            let _e591 = reach_2;
            let _e592 = f_5;
            let _e594 = f_5;
            t_2 = ((_e591 * _e592) * _e594);
            let _e596 = origin_1;
            let _e597 = along;
            let _e598 = t_2;
            clip_1 = (_e596 + (_e597 * _e598));
            let _e602 = clip_1[3u];
            if (_e602 <= 0f) {
                break;
            }
            let _e604 = clip_1;
            let _e607 = clip_1[3u];
            ndc_4 = (_e604.xyz / vec3(_e607));
            let _e610 = ndc_4;
            let _e614 = any((abs(_e610.xy) > vec2<f32>(1f, 1f)));
            phi_6641_ = _e614;
            if !(_e614) {
                let _e617 = ndc_4[2u];
                phi_6641_ = (_e617 > 1f);
            }
            let _e620 = phi_6641_;
            if _e620 {
                break;
            }
            let _e621 = ndc_4;
            param_132 = _e621;
            let _e622 = historyUV_u0028_vf3_u003b((&param_132));
            let _e623 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e622, 0f);
            d_18 = _e623.x;
            let _e625 = d_18;
            let _e626 = (_e625 < 0.9999998f);
            phi_6662_ = _e626;
            if _e626 {
                let _e627 = d_18;
                let _e629 = ndc_4[2u];
                phi_6662_ = (_e627 < _e629);
            }
            let _e632 = phi_6662_;
            if _e632 {
                let _e635 = unnamed_1.reflectionMatrices[1i];
                let _e636 = ndc_4;
                let _e637 = _e636.xy;
                let _e638 = d_18;
                h_2 = (_e635 * vec4<f32>(_e637.x, _e637.y, _e638, 1f));
                let _e644 = unnamed.camera;
                let _e646 = start_1;
                let _e647 = r_1;
                let _e648 = t_2;
                let _e653 = unnamed.camera;
                let _e655 = h_2;
                let _e658 = h_2[3u];
                gap_3 = (distance(_e644.xyz, (_e646 + (_e647 * _e648))) - distance(_e653.xyz, (_e655.xyz / vec3(_e658))));
                let _e663 = gap_3;
                let _e664 = thickness;
                let _e665 = t_2;
                let _e666 = last_2;
                if (_e663 < (_e664 + (_e665 - _e666))) {
                    let _e670 = t_2;
                    found = _e670;
                    break;
                }
            }
            let _e671 = t_2;
            last_2 = _e671;
            continue;
        } else {
            break;
        }
        continuing {
            let _e672 = k_2;
            k_2 = (_e672 + 1i);
        }
    }
    let _e674 = found;
    if (_e674 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e676 = last_2;
    lo_3 = _e676;
    let _e677 = found;
    hi_3 = _e677;
    k_3 = 0i;
    loop {
        let _e678 = k_3;
        if (_e678 < 6i) {
            let _e680 = lo_3;
            let _e681 = hi_3;
            mid = (0.5f * (_e680 + _e681));
            let _e684 = origin_1;
            let _e685 = along;
            let _e686 = mid;
            clip_2 = (_e684 + (_e685 * _e686));
            let _e689 = clip_2;
            let _e692 = clip_2[3u];
            ndc_5 = (_e689.xyz / vec3(_e692));
            let _e695 = ndc_5;
            param_133 = _e695;
            let _e696 = historyUV_u0028_vf3_u003b((&param_133));
            let _e697 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e696, 0f);
            d_19 = _e697.x;
            let _e699 = d_19;
            let _e701 = ndc_5[2u];
            if (_e699 < _e701) {
                let _e703 = mid;
                hi_3 = _e703;
            } else {
                let _e704 = mid;
                lo_3 = _e704;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e705 = k_3;
            k_3 = (_e705 + 1i);
        }
    }
    let _e707 = origin_1;
    let _e708 = along;
    let _e709 = hi_3;
    clip_3 = (_e707 + (_e708 * _e709));
    let _e712 = clip_3;
    let _e715 = clip_3[3u];
    ndc_6 = (_e712.xyz / vec3(_e715));
    let _e718 = ndc_6;
    param_134 = _e718;
    let _e719 = historyUV_u0028_vf3_u003b((&param_134));
    uv_7 = _e719;
    let _e720 = uv_7;
    let _e721 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e720, 0f);
    d_20 = _e721.x;
    let _e723 = d_20;
    if (_e723 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e727 = unnamed_1.reflectionMatrices[1i];
    let _e728 = ndc_6;
    let _e729 = _e728.xy;
    let _e730 = d_20;
    h_3 = (_e727 * vec4<f32>(_e729.x, _e729.y, _e730, 1f));
    let _e735 = h_3;
    let _e738 = h_3[3u];
    hit_2 = (_e735.xyz / vec3(_e738));
    let _e743 = unnamed_1.reflectionMatrices[2i];
    let _e744 = hit_2;
    before_1 = (_e743 * vec4<f32>(_e744.x, _e744.y, _e744.z, 1f));
    let _e751 = before_1[3u];
    if (_e751 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e753 = before_1;
    let _e756 = before_1[3u];
    previous_1 = (_e753.xyz / vec3(_e756));
    let _e759 = previous_1;
    if any((abs(_e759.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e764 = previous_1;
    param_135 = _e764;
    let _e765 = historyUV_u0028_vf3_u003b((&param_135));
    back = _e765;
    let _e766 = back;
    let _e767 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e766, 0f);
    pd = _e767.x;
    let _e769 = pd;
    if (_e769 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e773 = unnamed_1.reflectionMatrices[3i];
    let _e774 = previous_1;
    let _e775 = _e774.xy;
    let _e776 = pd;
    ph = (_e773 * vec4<f32>(_e775.x, _e775.y, _e776, 1f));
    let _e781 = thickness;
    let _e784 = unnamed.camera;
    let _e786 = hit_2;
    tolerance = max((0.5f * _e781), (0.02f * distance(_e784.xyz, _e786)));
    let _e790 = ph;
    let _e793 = ph[3u];
    let _e796 = hit_2;
    let _e798 = tolerance;
    if (distance((_e790.xyz / vec3(_e793)), _e796) > _e798) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e800 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e800));
    let _e803 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e803));
    let _e808 = back;
    let _e809 = size_4;
    let _e812 = limit_1;
    let _e814 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e808, (vec2(0.5f) / _e809), _e812), 0f);
    c_8 = _e814.xyz;
    let _e816 = (*roughness_2);
    let _e817 = (*roughness_2);
    let _e819 = hi_3;
    let _e822 = unnamed.camera;
    let _e824 = hit_2;
    spread = min((((_e816 * _e817) * _e819) / max(distance(_e822.xyz, _e824), 0.1f)), 0.05f);
    let _e829 = spread;
    let _e831 = size_4[1u];
    if ((_e829 * _e831) >= 1f) {
        let _e834 = spread;
        let _e836 = size_4[1u];
        let _e839 = size_4[0u];
        let _e841 = spread;
        o = vec2<f32>(((_e834 * _e836) / _e839), _e841);
        let _e843 = back;
        let _e844 = o;
        let _e846 = size_4;
        let _e849 = limit_1;
        let _e851 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e843 + _e844), (vec2(0.5f) / _e846), _e849), 0f);
        let _e853 = c_8;
        c_8 = (_e853 + _e851.xyz);
        let _e855 = back;
        let _e856 = o;
        let _e858 = size_4;
        let _e861 = limit_1;
        let _e863 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e855 - _e856), (vec2(0.5f) / _e858), _e861), 0f);
        let _e865 = c_8;
        c_8 = (_e865 + _e863.xyz);
        let _e867 = back;
        let _e869 = o[0u];
        let _e871 = o[1u];
        let _e875 = size_4;
        let _e878 = limit_1;
        let _e880 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e867 + vec2<f32>(_e869, -(_e871))), (vec2(0.5f) / _e875), _e878), 0f);
        let _e882 = c_8;
        c_8 = (_e882 + _e880.xyz);
        let _e884 = back;
        let _e886 = o[0u];
        let _e889 = o[1u];
        let _e892 = size_4;
        let _e895 = limit_1;
        let _e897 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e884 + vec2<f32>(-(_e886), _e889)), (vec2(0.5f) / _e892), _e895), 0f);
        let _e899 = c_8;
        c_8 = (_e899 + _e897.xyz);
        let _e901 = c_8;
        c_8 = (_e901 * 0.2f);
    }
    let _e904 = surfaceMode[1u];
    if (_e904 < 0.5f) {
        let _e906 = c_8;
        param_136 = _e906;
        let _e907 = srgbToLinear_u0028_vf3_u003b((&param_136));
        c_8 = _e907;
    }
    let _e910 = unnamed.sun[3u];
    let _e912 = c_8;
    c_8 = (_e912 / vec3(max(_e910, 0.000001f)));
    let _e915 = uv_7;
    let _e916 = uv_7;
    let _e920 = back;
    let _e921 = back;
    edge_2 = min(min(_e915, (vec2(1f) - _e916)), min(_e920, (vec2(1f) - _e921)));
    let _e926 = fade_1;
    let _e928 = edge_2[0u];
    let _e930 = edge_2[1u];
    confidence = (_e926 * smoothstep(0f, 0.06f, min(_e928, _e930)));
    let _e934 = hi_3;
    let _e935 = reach_2;
    let _e939 = confidence;
    confidence = (_e939 * (1f - smoothstep(0.75f, 1f, (_e934 / _e935))));
    let _e941 = c_8;
    let _e942 = max(_e941, vec3<f32>(0f, 0f, 0f));
    let _e943 = confidence;
    let _e945 = settings[0u];
    return vec4<f32>(_e942.x, _e942.y, _e942.z, (_e943 * _e945));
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

    let _e487 = unnamed_1.localLights[0i][1u];
    intensity = _e487;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e488 = (*n_13);
    param_137 = _e488;
    let _e489 = (*v_7);
    param_138 = _e489;
    let _e490 = (*roughness_3);
    param_139 = _e490;
    let _e491 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_137), (&param_138), (&param_139));
    traced = _e491;
    let _e492 = screenOcclusion_u0028_();
    let _e493 = (*ao_1);
    (*ao_1) = (_e493 * _e492);
    let _e495 = (*n_13);
    param_140 = _e495;
    let _e496 = (*v_7);
    param_141 = _e496;
    let _e497 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    baked = _e497;
    let _e498 = intensity;
    if (_e498 < 0f) {
        let _e500 = baked;
        let _e503 = baked[3u];
        let _e506 = (*base_2);
        let _e508 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e500.xyz, vec3(_e503)) * _e506) * (1f - _e508));
        let _e512 = traced[3u];
        if (_e512 > 0f) {
            let _e514 = (*n_13);
            let _e515 = (*v_7);
            nv = clamp(dot(_e514, _e515), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e518 = (*roughness_3);
            let _e519 = c0_;
            let _e521 = c1_;
            q_15 = ((_e519 * _e518) + _e521);
            let _e524 = q_15[0u];
            let _e526 = q_15[0u];
            let _e528 = nv;
            let _e533 = q_15[0u];
            let _e536 = q_15[1u];
            a004_ = ((min((_e524 * _e526), exp2((-9.28f * _e528))) * _e533) + _e536);
            let _e538 = a004_;
            let _e540 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e538) + _e540.zw);
            let _e543 = traced;
            let _e546 = traced[3u];
            let _e548 = (*base_2);
            let _e549 = (*metallic_1);
            let _e553 = ab[0u];
            let _e556 = ab[1u];
            let _e560 = (*ao_1);
            (*reflection_1) = (((_e543.xyz * _e546) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e548, vec3(_e549)) * _e553) + vec3(_e556))) * _e560);
        }
        let _e562 = ambient;
        let _e563 = (*ao_1);
        let _e565 = (*reflection_1);
        return ((_e562 * _e563) + _e565);
    }
    let _e570 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e570, 1f);
    let _e572 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e572));
    let _e575 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e575).x) / 6f);
    let _e583 = unnamed_1.bakedLight[3i][3u];
    if (_e583 > 0f) {
        let _e588 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e588;
        let _e589 = textureDimensions(environmentMapTexture, 0i);
        let _e592 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e589)) / vec2(_e592));
    }
    let _e595 = (*v_7);
    let _e597 = (*n_13);
    r_2 = reflect(-(_e595), _e597);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e602 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e602);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e604 = i_6;
        if (_e604 < 4i) {
            let _e606 = i_6;
            let _e607 = probes;
            let _e609 = rest;
            if ((_e606 >= _e607) || (_e609 <= 0f)) {
                break;
            }
            let _e612 = i_6;
            param_142 = _e612;
            let _e613 = world_1;
            param_143 = _e613;
            let _e614 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_142), (&param_143));
            let _e615 = rest;
            w = min(_e614, _e615);
            let _e617 = w;
            if (_e617 <= 0f) {
                continue;
            }
            let _e619 = w;
            let _e620 = i_6;
            let _e626 = unnamed_1.reflectionData[(5i + (2i * _e620))][3u];
            scale = (_e619 * _e626);
            let _e628 = scale;
            let _e629 = i_6;
            param_144 = _e629;
            let _e630 = world_1;
            param_145 = _e630;
            let _e631 = r_2;
            param_146 = _e631;
            let _e632 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146));
            param_147 = _e632;
            let _e633 = pitch_3;
            param_148 = _e633;
            let _e634 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_147), (&param_148));
            let _e635 = i_6;
            param_149 = _e634;
            param_150 = f32((_e635 + 1i));
            let _e638 = (*roughness_3);
            param_151 = _e638;
            let _e639 = grid_2;
            param_152 = _e639;
            let _e640 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_149), (&param_150), (&param_151), (&param_152));
            let _e642 = prefiltered;
            prefiltered = (_e642 + (_e640 * _e628));
            let _e644 = scale;
            let _e645 = (*n_13);
            param_153 = _e645;
            let _e646 = pitch_3;
            param_154 = _e646;
            let _e647 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_153), (&param_154));
            let _e648 = i_6;
            param_155 = _e647;
            param_156 = f32((_e648 + 1i));
            let _e651 = grid_2;
            param_157 = _e651;
            let _e652 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_155), (&param_156), (&param_157));
            let _e654 = irradianceOverPi;
            irradianceOverPi = (_e654 + (_e652 * _e644));
            let _e656 = w;
            let _e657 = rest;
            rest = (_e657 - _e656);
            continue;
        } else {
            break;
        }
        continuing {
            let _e659 = i_6;
            i_6 = (_e659 + 1i);
        }
    }
    let _e661 = rest;
    if (_e661 > 0f) {
        let _e663 = rest;
        let _e664 = intensity;
        let _e666 = r_2;
        param_158 = _e666;
        let _e667 = pitch_3;
        param_159 = _e667;
        let _e668 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_158), (&param_159));
        param_160 = _e668;
        param_161 = 0f;
        let _e669 = (*roughness_3);
        param_162 = _e669;
        let _e670 = grid_2;
        param_163 = _e670;
        let _e671 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_160), (&param_161), (&param_162), (&param_163));
        let _e673 = prefiltered;
        prefiltered = (_e673 + (_e671 * (_e663 * _e664)));
        let _e675 = rest;
        let _e676 = intensity;
        let _e678 = (*n_13);
        param_164 = _e678;
        let _e679 = pitch_3;
        param_165 = _e679;
        let _e680 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_164), (&param_165));
        param_166 = _e680;
        param_167 = 0f;
        let _e681 = grid_2;
        param_168 = _e681;
        let _e682 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_166), (&param_167), (&param_168));
        let _e684 = irradianceOverPi;
        irradianceOverPi = (_e684 + (_e682 * (_e675 * _e676)));
    }
    let _e687 = baked[3u];
    if (_e687 > 0f) {
        let _e689 = baked;
        let _e692 = irradianceOverPi;
        dark = min(1f, (dot(_e689.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e692, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e697 = dark;
        let _e699 = baked[3u];
        let _e701 = prefiltered;
        prefiltered = (_e701 * mix(1f, _e697, _e699));
        let _e703 = irradianceOverPi;
        let _e704 = baked;
        let _e707 = baked[3u];
        irradianceOverPi = mix(_e703, _e704.xyz, vec3(_e707));
    }
    let _e710 = prefiltered;
    let _e711 = traced;
    let _e714 = traced[3u];
    prefiltered = mix(_e710, _e711.xyz, vec3(_e714));
    let _e717 = (*n_13);
    let _e718 = (*v_7);
    let _e721 = (*roughness_3);
    param_169 = vec2<f32>(clamp(dot(_e717, _e718), 0f, 1f), _e721);
    let _e723 = pitch_3;
    param_170 = _e723;
    let _e724 = innerTile_u0028_vf2_u003b_f1_u003b((&param_169), (&param_170));
    lut = _e724;
    let _e725 = lut;
    let _e727 = grid_2;
    let _e729 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e725 + vec2<f32>(0f, 7f)) / _e727), 0f);
    ab_1 = _e729.xy;
    let _e731 = (*base_2);
    let _e732 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e731, vec3(_e732));
    let _e735 = f0_;
    let _e737 = ab_1[0u];
    let _e740 = ab_1[1u];
    f_6 = ((_e735 * _e737) + vec3(_e740));
    let _e743 = (*ao_1);
    let _e744 = prefiltered;
    let _e746 = f_6;
    (*reflection_1) = ((_e744 * _e743) * _e746);
    let _e748 = (*reflection_1);
    let _e749 = (*ao_1);
    let _e750 = irradianceOverPi;
    let _e752 = (*base_2);
    let _e754 = (*metallic_1);
    let _e757 = f_6;
    return (_e748 + ((((_e750 * _e749) * _e752) * (1f - _e754)) * (vec3(1f) - _e757)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e424 = (*areaShare);
    (*areaShare) = clamp(_e424, 0.000001f, 0.9999f);
    let _e426 = (*upright);
    let _e427 = (*upright);
    let _e429 = (*areaShare);
    if ((_e426 * _e427) > _e429) {
        let _e431 = (*upright);
        return max(_e431, 0f);
    }
    let _e433 = (*upright);
    let _e434 = (*upright);
    areaSlope = sqrt(max((1f - (_e433 * _e434)), 0.000001f));
    let _e439 = (*areaShare);
    areaCot = sqrt(((1f / _e439) - 1f));
    let _e443 = areaCot;
    let _e445 = (*upright);
    let _e447 = areaSlope;
    areaCut = clamp(((-(_e443) * _e445) / _e447), -1f, 1f);
    let _e450 = areaSlope;
    let _e451 = areaCut;
    let _e452 = areaCut;
    areaChord = (_e450 * sqrt((1f - (_e451 * _e452))));
    let _e457 = (*upright);
    let _e458 = areaCut;
    let _e461 = areaCot;
    let _e462 = areaChord;
    let _e465 = (*areaShare);
    let _e467 = areaChord;
    let _e468 = areaCot;
    areaSum = ((((_e457 * acos(_e458)) - (_e461 * _e462)) * _e465) + atan2(_e467, _e468));
    let _e471 = areaSum;
    let _e472 = (*areaShare);
    return max(0f, (_e471 / (3.1415927f * _e472)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_37: f32;

    let _e422 = (*a_5);
    let _e423 = (*b_2);
    areaPerp = cross(_e422, _e423);
    let _e425 = areaPerp;
    areaSine = length(_e425);
    let _e427 = areaPerp;
    let _e428 = areaSine;
    if (_e428 > 0.0001f) {
        let _e430 = areaSine;
        let _e431 = (*a_5);
        let _e432 = (*b_2);
        let _e435 = areaSine;
        local_37 = (atan2(_e430, dot(_e431, _e432)) / _e435);
    } else {
        local_37 = 1f;
    }
    let _e437 = local_37;
    return (_e427 * _e437);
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

    let _e434 = (*areaCenter);
    let _e435 = (*areaSide);
    let _e437 = (*areaRise);
    a_6 = normalize(((_e434 - _e435) - _e437));
    let _e440 = (*areaCenter);
    let _e441 = (*areaSide);
    let _e443 = (*areaRise);
    b_3 = normalize(((_e440 + _e441) - _e443));
    let _e446 = (*areaCenter);
    let _e447 = (*areaSide);
    let _e449 = (*areaRise);
    c_9 = normalize(((_e446 + _e447) + _e449));
    let _e452 = (*areaCenter);
    let _e453 = (*areaSide);
    let _e455 = (*areaRise);
    d_21 = normalize(((_e452 - _e453) + _e455));
    let _e458 = a_6;
    param_171 = _e458;
    let _e459 = b_3;
    param_172 = _e459;
    let _e460 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_171), (&param_172));
    let _e461 = b_3;
    param_173 = _e461;
    let _e462 = c_9;
    param_174 = _e462;
    let _e463 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_173), (&param_174));
    let _e465 = c_9;
    param_175 = _e465;
    let _e466 = d_21;
    param_176 = _e466;
    let _e467 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    let _e469 = d_21;
    param_177 = _e469;
    let _e470 = a_6;
    param_178 = _e470;
    let _e471 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    total_1 = ((((_e460 + _e463) + _e467) + _e471) * 0.5f);
    let _e474 = total_1;
    let _e475 = (*areaCenter);
    if (dot(_e474, _e475) < 0f) {
        let _e478 = total_1;
        local_38 = -(_e478);
    } else {
        let _e480 = total_1;
        local_38 = _e480;
    }
    let _e481 = local_38;
    return _e481;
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

    let _e470 = (*v_8);
    let _e472 = (*n_14);
    areaMirror = reflect(-(_e470), _e472);
    let _e474 = areaMirror;
    let _e475 = (*areaFacing);
    slant_1 = dot(_e474, _e475);
    let _e477 = (*areaCenter_1);
    let _e478 = (*areaFacing);
    areaAhead = dot(_e477, _e478);
    let _e480 = slant_1;
    if (_e480 < -0.0001f) {
        let _e482 = areaAhead;
        let _e483 = slant_1;
        local_39 = (_e482 / _e483);
    } else {
        let _e485 = (*areaCenter_1);
        local_39 = (10000f * length(_e485));
    }
    let _e488 = local_39;
    reach_3 = _e488;
    let _e489 = areaMirror;
    let _e490 = reach_3;
    let _e492 = (*areaCenter_1);
    areaPoint = ((_e489 * _e490) - _e492);
    let _e494 = (*areaCenter_1);
    let _e495 = (*areaSide_1);
    let _e496 = areaPoint;
    let _e497 = (*areaSide_1);
    let _e499 = (*areaSide_1);
    let _e500 = (*areaSide_1);
    let _e506 = (*areaRise_1);
    let _e507 = areaPoint;
    let _e508 = (*areaRise_1);
    let _e510 = (*areaRise_1);
    let _e511 = (*areaRise_1);
    nearest_1 = ((_e494 + (_e495 * clamp((dot(_e496, _e497) / dot(_e499, _e500)), -1f, 1f))) + (_e506 * clamp((dot(_e507, _e508) / dot(_e510, _e511)), -1f, 1f)));
    let _e517 = nearest_1;
    l_3 = normalize(_e517);
    let _e519 = (*v_8);
    let _e520 = l_3;
    param_179 = (_e519 + _e520);
    let _e522 = (*n_14);
    param_180 = _e522;
    let _e523 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
    h_4 = _e523;
    let _e524 = (*n_14);
    let _e525 = l_3;
    nl = clamp(dot(_e524, _e525), 0f, 1f);
    let _e528 = (*n_14);
    let _e529 = (*v_8);
    nv_1 = clamp(dot(_e528, _e529), 0f, 1f);
    let _e532 = (*n_14);
    let _e533 = h_4;
    nh = clamp(dot(_e532, _e533), 0f, 1f);
    let _e536 = (*v_8);
    let _e537 = h_4;
    vh = clamp(dot(_e536, _e537), 0f, 1f);
    let _e540 = (*roughness_4);
    let _e541 = (*roughness_4);
    let _e543 = (*roughness_4);
    let _e545 = (*roughness_4);
    a2_ = (((_e540 * _e541) * _e543) * _e545);
    let _e547 = nh;
    let _e548 = nh;
    let _e551 = a2_;
    let _e552 = nh;
    let _e554 = nh;
    f_7 = ((1f - (_e547 * _e548)) + ((_e551 * _e552) * _e554));
    let _e557 = nl;
    let _e558 = nv_1;
    let _e559 = nv_1;
    let _e561 = a2_;
    let _e564 = a2_;
    let _e568 = nv_1;
    let _e569 = nl;
    let _e570 = nl;
    let _e572 = a2_;
    let _e575 = a2_;
    smith = ((_e557 * sqrt((((_e558 * _e559) * (1f - _e561)) + _e564))) + (_e568 * sqrt((((_e569 * _e570) * (1f - _e572)) + _e575))));
    let _e580 = smith;
    if (_e580 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e582 = a2_;
    let _e583 = f_7;
    let _e585 = f_7;
    let _e588 = smith;
    let _e591 = nl;
    areaLobe = (((_e582 / ((3.1415927f * _e583) * _e585)) * (0.5f / _e588)) * _e591);
    let _e593 = areaLobe;
    let _e594 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e593 * _e594), 50f))));
    let _e600 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e600);
    let _e602 = areaRough;
    if (_e602 < 1f) {
        let _e604 = (*v_8);
        let _e605 = (*n_14);
        let _e608 = (*n_14)[0u];
        if (abs(_e608) < 0.9f) {
            let _e611 = (*n_14);
            local_40 = normalize(cross(_e611, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e614 = (*n_14);
            local_40 = normalize(cross(_e614, vec3<f32>(0f, 1f, 0f)));
        }
        param_181 = cross(_e604, _e605);
        let _e617 = local_40;
        param_182 = _e617;
        let _e618 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
        areaAcross = _e618;
        let _e619 = (*roughness_4);
        let _e621 = (*roughness_4);
        areaWide = ((2f * _e619) * _e621);
        let _e623 = areaWide;
        let _e624 = nv_1;
        areaNarrow = (_e623 * max(_e624, 0.05f));
        let _e627 = areaAcross;
        let _e628 = areaWide;
        let _e630 = (_e627 / vec3(_e628));
        let _e631 = areaAcross;
        let _e632 = areaMirror;
        let _e634 = areaNarrow;
        let _e636 = (cross(_e631, _e632) / vec3(_e634));
        let _e637 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e630.x, _e630.y, _e630.z), vec3<f32>(_e636.x, _e636.y, _e636.z), vec3<f32>(_e637.x, _e637.y, _e637.z)));
        let _e652 = areaSqueeze;
        let _e653 = (*areaCenter_1);
        let _e655 = areaSqueeze;
        let _e656 = (*areaSide_1);
        let _e658 = areaSqueeze;
        let _e659 = (*areaRise_1);
        param_183 = (_e652 * _e653);
        param_184 = (_e655 * _e656);
        param_185 = (_e658 * _e659);
        let _e661 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_183), (&param_184), (&param_185));
        areaGathered = _e661;
        let _e662 = areaGathered;
        areaShare_1 = length(_e662);
        let _e664 = areaSqueeze;
        let _e665 = l_3;
        areaToward = (_e664 * _e665);
        let _e667 = areaToward;
        let _e668 = areaToward;
        areaSpread = dot(_e667, _e668);
        let _e671 = areaToward[2u];
        let _e673 = areaWide;
        let _e675 = areaNarrow;
        let _e677 = areaSpread;
        let _e679 = areaSpread;
        areaDensity = (max(_e671, 0f) / ((((3.1415927f * _e673) * _e675) * _e677) * _e679));
        let _e682 = areaShare_1;
        if (_e682 > 0.000000001f) {
            let _e684 = areaShare_1;
            let _e687 = areaGathered[2u];
            let _e688 = areaShare_1;
            let _e690 = areaShare_1;
            param_186 = (_e687 / _e688);
            param_187 = (_e690 / 3.1415927f);
            let _e692 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_186), (&param_187));
            let _e694 = areaLobe;
            let _e695 = areaDensity;
            local_41 = (((_e684 / 3.1415927f) * _e692) * min((_e694 / max(_e695, 0.000000001f)), 1.5f));
        } else {
            local_41 = 0f;
        }
        let _e700 = local_41;
        areaInLobe = _e700;
        let _e701 = areaInLobe;
        let _e702 = areaFilled;
        let _e703 = areaRough;
        areaFilled = mix(_e701, _e702, _e703);
    }
    let _e705 = vh;
    schlick = pow((1f - _e705), 5f);
    let _e708 = schlick;
    let _e712 = (*base_3);
    let _e713 = schlick;
    let _e716 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e708))), mix(_e712, vec3<f32>(1f, 1f, 1f), vec3(_e713)), vec3(_e716));
    let _e719 = areaFresnel;
    let _e720 = (*highlight);
    let _e721 = areaFilled;
    let _e724 = (*solidAngle);
    return (_e719 * (((_e720 * _e721) * 3.1415927f) / max(_e724, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e418 = (*index_2);
    let _e420 = (*index_2);
    let _e424 = textureLoad(localLightDataTexture, vec2<i32>((_e418 & 255i), (_e420 >> u32(8i))), 0i);
    return _e424;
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
    var phi_2721_: bool;
    var phi_2740_: bool;

    let _e445 = unnamed_1.localLights[1i][3u];
    let _e447 = (*i_7);
    let _e451 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e445) + (3i * (_e447 - i32(_e451))));
    let _e456 = (*ray_1);
    let _e458 = smokeMore;
    param_188 = (_e458 + 1i);
    let _e460 = lightTexel_u0028_i1_u003b((&param_188));
    let _e463 = smokeMore;
    param_189 = (_e463 + 2i);
    let _e465 = lightTexel_u0028_i1_u003b((&param_189));
    at_8 = ((length(_e456) - _e460.w) * _e465.w);
    let _e468 = at_8;
    if (_e468 <= 0f) {
        return 1f;
    }
    let _e470 = (*ray_1);
    let _e472 = (*ray_1)[0u];
    let _e475 = (*ray_1)[1u];
    let _e479 = (*ray_1)[2u];
    o_1 = (_e470 / vec3(max(((abs(_e472) + abs(_e475)) + abs(_e479)), 0.000000001f)));
    let _e486 = o_1[2u];
    if (_e486 >= 0f) {
        let _e488 = o_1;
        local_42 = _e488.xy;
    } else {
        let _e490 = o_1;
        let _e496 = o_1[0u];
        let _e500 = o_1[1u];
        local_42 = ((vec2(1f) - abs(_e490.yx)) * vec2<f32>(select(-1f, 1f, (_e496 >= 0f)), select(-1f, 1f, (_e500 >= 0f))));
    }
    let _e505 = local_42;
    q_16 = _e505;
    let _e506 = q_16;
    uv_8 = ((((_e506 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e513 = uv_8;
    first_1 = floor(_e513);
    let _e515 = uv_8;
    let _e516 = first_1;
    f_8 = (_e515 - _e516);
    let _e521 = unnamed_1.smokeMap[3i][0u];
    let _e523 = (*smokeSlot);
    let _e536 = unnamed_1.smokeMap[3i][1u];
    let _e538 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e521) + (128i * (_e523 - (i32(floor((f32(_e523) / f32(2i)))) * 2i)))), (i32(_e536) + (64i * (_e538 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_15 = 0i;
    loop {
        let _e543 = n_15;
        if (_e543 < 4i) {
            let _e545 = n_15;
            let _e547 = n_15;
            smokeStep_1 = vec2<i32>((_e545 & 1i), (_e547 >> u32(1i)));
            let _e551 = first_1;
            let _e553 = smokeStep_1;
            texel_4 = (vec2<i32>(_e551) + _e553);
            let _e556 = smokeStep_1[0u];
            if (_e556 == 1i) {
                let _e559 = f_8[0u];
                local_43 = _e559;
            } else {
                let _e561 = f_8[0u];
                local_43 = (1f - _e561);
            }
            let _e563 = local_43;
            let _e565 = smokeStep_1[1u];
            if (_e565 == 1i) {
                let _e568 = f_8[1u];
                local_44 = _e568;
            } else {
                let _e570 = f_8[1u];
                local_44 = (1f - _e570);
            }
            let _e572 = local_44;
            share_2 = (_e563 * _e572);
            let _e575 = texel_4[0u];
            let _e576 = (_e575 < 0i);
            phi_2721_ = _e576;
            if !(_e576) {
                let _e579 = texel_4[0u];
                phi_2721_ = (_e579 > 63i);
            }
            let _e582 = phi_2721_;
            if _e582 {
                let _e584 = texel_4[0u];
                let _e587 = texel_4[1u];
                texel_4 = vec2<i32>(clamp(_e584, 0i, 63i), (63i - _e587));
            }
            let _e591 = texel_4[1u];
            let _e592 = (_e591 < 0i);
            phi_2740_ = _e592;
            if !(_e592) {
                let _e595 = texel_4[1u];
                phi_2740_ = (_e595 > 63i);
            }
            let _e598 = phi_2740_;
            if _e598 {
                let _e600 = texel_4[0u];
                let _e603 = texel_4[1u];
                texel_4 = vec2<i32>((63i - _e600), clamp(_e603, 0i, 63i));
            }
            let _e606 = origin_2;
            let _e607 = texel_4;
            texel_4 = (_e606 + (clamp(_e607, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e611 = share_2;
            let _e612 = texel_4;
            let _e613 = textureLoad(localLightDataTexture, _e612, 0i);
            let _e615 = smokeNear_2;
            smokeNear_2 = (_e615 + (_e613 * _e611));
            let _e617 = share_2;
            let _e618 = texel_4;
            let _e620 = textureLoad(localLightDataTexture, (_e618 + vec2<i32>(1i, 0i)), 0i);
            let _e622 = smokeFar_2;
            smokeFar_2 = (_e622 + (_e620 * _e617));
            continue;
        } else {
            break;
        }
        continuing {
            let _e624 = n_15;
            n_15 = (_e624 + 1i);
        }
    }
    let _e626 = smokeNear_2;
    param_190 = _e626;
    let _e627 = smokeFar_2;
    param_191 = _e627;
    let _e628 = at_8;
    param_192 = _e628;
    let _e629 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_190), (&param_191), (&param_192));
    return _e629;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_193: i32;
    var param_194: i32;
    var param_195: i32;
    var param_196: i32;

    let _e426 = unnamed_1.localLights[0i][0u];
    let _e429 = (*tile_1);
    at_9 = ((4i * i32(_e426)) + (4i * _e429));
    let _e432 = at_9;
    param_193 = _e432;
    let _e433 = lightTexel_u0028_i1_u003b((&param_193));
    let _e434 = at_9;
    param_194 = (_e434 + 1i);
    let _e436 = lightTexel_u0028_i1_u003b((&param_194));
    let _e437 = at_9;
    param_195 = (_e437 + 2i);
    let _e439 = lightTexel_u0028_i1_u003b((&param_195));
    let _e440 = at_9;
    param_196 = (_e440 + 3i);
    let _e442 = lightTexel_u0028_i1_u003b((&param_196));
    return mat4x4<f32>(vec4<f32>(_e433.x, _e433.y, _e433.z, _e433.w), vec4<f32>(_e436.x, _e436.y, _e436.z, _e436.w), vec4<f32>(_e439.x, _e439.y, _e439.z, _e439.w), vec4<f32>(_e442.x, _e442.y, _e442.z, _e442.w));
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
    var phi_4424_: bool;
    var phi_4435_: bool;

    let _e466 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e466));
    let _e470 = size_5[0u];
    tile_2 = vec2((_e470 / 6f));
    let _e473 = (*setting);
    slot = (i32(_e473) - 1i);
    let _e477 = size_5[1u];
    let _e479 = tile_2[1u];
    rows = i32(((_e477 / _e479) + 0.5f));
    let _e483 = (*distanceToLight);
    let _e486 = tile_2[0u];
    footprint = ((2f * _e483) / _e486);
    let _e488 = (*shadowSpread);
    let _e489 = footprint;
    footprint = (_e489 * _e488);
    let _e491 = surfaceNormal_1;
    param_197 = _e491;
    param_198 = vec3<f32>(0f, 1f, 0f);
    let _e492 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_197), (&param_198));
    normal = _e492;
    let _e493 = normal;
    let _e494 = (*l_4);
    nl_1 = dot(_e493, _e494);
    let _e496 = nl_1;
    if (_e496 < 0f) {
        let _e498 = normal;
        normal = -(_e498);
    }
    let _e500 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e500 > 1f));
    let _e503 = world_1;
    let _e504 = shadowOffset;
    let _e506 = footprint;
    let _e507 = normal;
    let _e508 = nl_1;
    let _e509 = nl_1;
    let _e515 = towardLight;
    let _e516 = (*l_4);
    receiver = ((_e503 + _e504) + (((_e507 * sqrt(max(0f, (1f - (_e508 * _e509))))) + (_e516 * _e515)) * _e506));
    let _e521 = (*spot);
    if _e521 {
        local_45 = 0i;
    } else {
        let _e522 = receiver;
        let _e523 = (*position);
        param_199 = (_e522 - _e523);
        let _e525 = pointFace_u0028_vf3_u003b((&param_199));
        local_45 = _e525;
    }
    let _e526 = local_45;
    face_3 = _e526;
    let _e527 = slot;
    let _e528 = rows;
    let _e530 = face_3;
    let _e532 = slot;
    let _e533 = rows;
    cell_2 = vec2<i32>(((_e527 / _e528) + _e530), (_e532 - (i32(floor((f32(_e532) / f32(_e533)))) * _e533)));
    let _e543 = cell_2[1u];
    let _e546 = cell_2[0u];
    param_200 = ((6i * _e543) + _e546);
    let _e548 = localShadowMatrix_u0028_i1_u003b((&param_200));
    let _e549 = receiver;
    clip_4 = (_e548 * vec4<f32>(_e549.x, _e549.y, _e549.z, 1f));
    let _e556 = clip_4[3u];
    if (_e556 <= 0f) {
        return 1f;
    }
    let _e558 = clip_4;
    let _e561 = clip_4[3u];
    p_13 = (_e558.xyz / vec3(_e561));
    let _e565 = p_13[2u];
    let _e566 = (_e565 < 0f);
    phi_4424_ = _e566;
    if !(_e566) {
        let _e569 = p_13[2u];
        phi_4424_ = (_e569 > 1f);
    }
    let _e572 = phi_4424_;
    phi_4435_ = _e572;
    if !(_e572) {
        let _e574 = p_13;
        phi_4435_ = any((abs(_e574.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e580 = phi_4435_;
    if _e580 {
        return 1f;
    }
    let _e581 = p_13;
    uv_9 = ((_e581.xy * 0.5f) + vec2(0.5f));
    let _e587 = uv_9[1u];
    uv_9[1u] = (1f - _e587);
    let _e590 = uv_9;
    let _e591 = tile_2;
    texel_5 = ((_e590 * _e591) - vec2(0.5f));
    let _e595 = texel_5;
    first_2 = (floor(_e595) + vec2(0.5f));
    let _e599 = tile_2;
    let _e600 = cell_2;
    origin_3 = (_e599 * vec2<f32>(_e600));
    let _e603 = origin_3;
    let _e604 = first_2;
    let _e605 = tile_2;
    let _e610 = size_5;
    lo_4 = ((_e603 + clamp(_e604, vec2<f32>(0.5f, 0.5f), (_e605 - vec2(0.5f)))) / _e610);
    let _e612 = origin_3;
    let _e613 = first_2;
    let _e616 = tile_2;
    let _e621 = size_5;
    hi_4 = ((_e612 + clamp((_e613 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e616 - vec2(0.5f)))) / _e621);
    let _e623 = texel_5;
    f_9 = fract(_e623);
    let _e626 = p_13[2u];
    z_3 = (_e626 - 0.0000005f);
    let _e628 = lo_4;
    let _e629 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e628, 0f);
    let _e632 = hi_4[0u];
    let _e634 = lo_4[1u];
    let _e636 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e632, _e634), 0f);
    let _e639 = lo_4[0u];
    let _e641 = hi_4[1u];
    let _e643 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e639, _e641), 0f);
    let _e645 = hi_4;
    let _e646 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e645, 0f);
    storedDepth = vec4<f32>(_e629.x, _e636.x, _e643.x, _e646.x);
    let _e649 = entersSurface_u0028_();
    lightEnters_2 = _e649;
    let _e650 = lightEnters_2;
    if _e650 {
        let _e652 = cell_2[1u];
        let _e655 = cell_2[0u];
        param_201 = ((6i * _e652) + _e655);
        let _e657 = localShadowMatrix_u0028_i1_u003b((&param_201));
        m_1 = _e657;
        let _e660 = m_1[0][2u];
        let _e663 = m_1[1][2u];
        let _e666 = m_1[2][2u];
        alongZ = vec3<f32>(_e660, _e663, _e666);
        let _e670 = m_1[0][3u];
        let _e673 = m_1[1][3u];
        let _e676 = m_1[2][3u];
        alongW = vec3<f32>(_e670, _e673, _e676);
        let _e678 = alongZ;
        let _e679 = alongW;
        let _e681 = alongW;
        let _e682 = alongW;
        slope_1 = (dot(_e678, _e679) / dot(_e681, _e682));
        let _e687 = m_1[3][2u];
        let _e688 = slope_1;
        let _e691 = m_1[3][3u];
        start_2 = (_e687 - (_e688 * _e691));
        let _e695 = clip_4[3u];
        let _e696 = start_2;
        let _e697 = storedDepth;
        let _e698 = slope_1;
        gap_4 = (vec4(_e695) - (vec4(_e696) / min((_e697 - vec4(_e698)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e707 = gap_4[0u];
        param_202 = _e707;
        let _e708 = pastOccluder_u0028_f1_u003b((&param_202));
        a_7 = _e708;
        let _e710 = gap_4[1u];
        param_203 = _e710;
        let _e711 = pastOccluder_u0028_f1_u003b((&param_203));
        b_4 = _e711;
        let _e713 = gap_4[2u];
        param_204 = _e713;
        let _e714 = pastOccluder_u0028_f1_u003b((&param_204));
        c_10 = _e714;
        let _e716 = gap_4[3u];
        param_205 = _e716;
        let _e717 = pastOccluder_u0028_f1_u003b((&param_205));
        d_22 = _e717;
    } else {
        let _e718 = z_3;
        let _e720 = storedDepth[0u];
        a_7 = step(_e718, _e720);
        let _e722 = z_3;
        let _e724 = storedDepth[1u];
        b_4 = step(_e722, _e724);
        let _e726 = z_3;
        let _e728 = storedDepth[2u];
        c_10 = step(_e726, _e728);
        let _e730 = z_3;
        let _e732 = storedDepth[3u];
        d_22 = step(_e730, _e732);
    }
    let _e734 = a_7;
    let _e735 = b_4;
    let _e737 = f_9[0u];
    let _e739 = c_10;
    let _e740 = d_22;
    let _e742 = f_9[0u];
    let _e745 = f_9[1u];
    let _e747 = (*setting);
    return mix(mix(mix(_e734, _e735, _e737), mix(_e739, _e740, _e742), _e745), 1f, fract(_e747));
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

    let _e441 = (*v_9);
    let _e442 = (*l_5);
    param_206 = (_e441 + _e442);
    let _e444 = (*n_16);
    param_207 = _e444;
    let _e445 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_206), (&param_207));
    h_5 = _e445;
    let _e446 = (*n_16);
    let _e447 = (*l_5);
    nl_2 = clamp(dot(_e446, _e447), 0f, 1f);
    let _e450 = (*n_16);
    let _e451 = (*v_9);
    nv_2 = clamp(dot(_e450, _e451), 0f, 1f);
    let _e454 = (*n_16);
    let _e455 = h_5;
    nh_1 = clamp(dot(_e454, _e455), 0f, 1f);
    let _e458 = (*v_9);
    let _e459 = h_5;
    vh_1 = clamp(dot(_e458, _e459), 0f, 1f);
    let _e462 = (*roughness_5);
    let _e463 = (*roughness_5);
    alpha = (_e462 * _e463);
    let _e465 = alpha;
    let _e466 = alpha;
    a2_1 = (_e465 * _e466);
    let _e468 = nh_1;
    let _e469 = nh_1;
    let _e472 = a2_1;
    let _e473 = nh_1;
    let _e475 = nh_1;
    f_10 = ((1f - (_e468 * _e469)) + ((_e472 * _e473) * _e475));
    let _e478 = a2_1;
    let _e479 = f_10;
    let _e481 = f_10;
    distribution = (_e478 / ((3.1415927f * _e479) * _e481));
    let _e484 = nl_2;
    let _e485 = nv_2;
    let _e486 = nv_2;
    let _e488 = a2_1;
    let _e491 = a2_1;
    let _e495 = nv_2;
    let _e496 = nl_2;
    let _e497 = nl_2;
    let _e499 = a2_1;
    let _e502 = a2_1;
    smith_1 = ((_e484 * sqrt((((_e485 * _e486) * (1f - _e488)) + _e491))) + (_e495 * sqrt((((_e496 * _e497) * (1f - _e499)) + _e502))));
    let _e507 = smith_1;
    if (_e507 > 0f) {
        let _e509 = (*highlight_1);
        let _e510 = distribution;
        let _e512 = smith_1;
        local_46 = ((_e509 * _e510) * (0.5f / _e512));
    } else {
        local_46 = 0f;
    }
    let _e515 = local_46;
    specular = _e515;
    let _e516 = vh_1;
    schlick_1 = pow((1f - _e516), 5f);
    let _e519 = (*base_4);
    let _e522 = specular;
    let _e524 = schlick_1;
    dielectric = mix((_e519 / vec3(3.1415927f)), vec3(_e522), vec3((0.04f + (0.96f * _e524))));
    let _e529 = (*base_4);
    let _e530 = schlick_1;
    let _e533 = specular;
    metal = (mix(_e529, vec3<f32>(1f, 1f, 1f), vec3(_e530)) * _e533);
    let _e535 = nl_2;
    let _e537 = dielectric;
    let _e538 = metal;
    let _e539 = (*metallic_3);
    return (mix(_e537, _e538, vec3(_e539)) * (3.1415927f * _e535));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e421 = (*scatter)[0u];
    let _e423 = (*scatter)[1u];
    let _e425 = (*scatter)[2u];
    mostScatter = max(_e421, max(_e423, _e425));
    let _e428 = (*shadow_1);
    let _e431 = mostScatter;
    let _e432 = (*scatter);
    return pow(vec3(max(_e428, 0.00001f)), clamp((vec3(_e431) / max(_e432, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e439 = (*v_10);
    let _e440 = (*l_6);
    param_208 = (_e439 + _e440);
    let _e442 = (*n_17);
    param_209 = _e442;
    let _e443 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_208), (&param_209));
    h_6 = _e443;
    let _e444 = (*n_17);
    let _e445 = (*l_6);
    let _e448 = (*smoothNormal);
    let _e449 = (*l_6);
    let _e452 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e444, _e445)), vec3(dot(_e448, _e449)), min((_e452 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e456 = facing_1;
    let _e457 = (*scatter_1);
    let _e459 = (*scatter_1);
    wrapLight = clamp(((_e456 + _e457) / (vec3(1f) + _e459)), vec3(0f), vec3(1f));
    let _e466 = wrapLight;
    let _e468 = (*scatter_1);
    let _e472 = (*scatter_1);
    let _e476 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e466, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e468)) * (vec3(2f) + _e472)) / (vec3(2f) + (_e476 * 2f)));
    let _e481 = (*v_10);
    let _e482 = h_6;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e481, _e482), 0f, 1f)), 5f)));
    let _e489 = (*base_5);
    let _e490 = fresnel;
    let _e493 = wrapDiffuse;
    param_210 = vec3<f32>(0f, 0f, 0f);
    param_211 = 0f;
    let _e495 = (*roughness_6);
    param_212 = _e495;
    let _e496 = (*highlight_2);
    param_213 = _e496;
    let _e497 = (*n_17);
    param_214 = _e497;
    let _e498 = (*v_10);
    param_215 = _e498;
    let _e499 = (*l_6);
    param_216 = _e499;
    let _e500 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
    return (((_e489 * (1f - _e490)) * _e493) + _e500);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e419 = (*width_1);
    let _e421 = (*offset_13);
    let _e423 = (*offset_13);
    let _e425 = (*width_1);
    let _e426 = (*width_1);
    return ((0.3989423f / _e419) * exp((((-0.5f * _e421) * _e423) / (_e425 * _e426))));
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

    let _e453 = (*t_3);
    let _e454 = (*l_7);
    sinL = clamp(dot(_e453, _e454), -1f, 1f);
    let _e457 = (*t_3);
    let _e458 = (*v_11);
    sinV = clamp(dot(_e457, _e458), -1f, 1f);
    let _e461 = sinV;
    let _e463 = sinL;
    cosD = cos((0.5f * abs((asin(_e461) - asin(_e463)))));
    let _e469 = (*l_7);
    let _e470 = sinL;
    let _e471 = (*t_3);
    lAcross = (_e469 - (_e471 * _e470));
    let _e474 = (*v_11);
    let _e475 = sinV;
    let _e476 = (*t_3);
    vAcross = (_e474 - (_e476 * _e475));
    let _e479 = lAcross;
    let _e480 = vAcross;
    let _e482 = lAcross;
    let _e483 = lAcross;
    let _e485 = vAcross;
    let _e486 = vAcross;
    cosPhi = (dot(_e479, _e480) * inverseSqrt(((dot(_e482, _e483) * dot(_e485, _e486)) + 0.000001f)));
    let _e492 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e492)), 0f, 1f));
    let _e497 = (*roughness_7);
    let _e498 = (*roughness_7);
    width_2 = max((_e497 * _e498), 0.03f);
    let _e503 = unnamed.drawFiber[1u];
    scaleLean = _e503;
    let _e504 = sinL;
    let _e505 = sinV;
    sinSum = (_e504 + _e505);
    let _e507 = (*v_11);
    let _e508 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e507, _e508))), 0f, 1f))), 5f);
    let _e516 = (*base_6);
    hairPigment = clamp(_e516, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e518 = (*highlight_3);
    let _e519 = sinSum;
    let _e520 = scaleLean;
    let _e523 = width_2;
    param_217 = _e523;
    param_218 = (_e519 + (2f * _e520));
    let _e524 = strandLobe_u0028_f1_u003b_f1_u003b((&param_217), (&param_218));
    let _e527 = cosHalf;
    let _e529 = grazeWeight;
    light_8 = vec3(((((_e518 * _e524) * 0.25f) * _e527) * (0.0465f + (0.9535f * _e529))));
    let _e534 = cosD;
    let _e536 = cosD;
    bentIndex = ((1.19f / _e534) + (0.36f * _e536));
    let _e539 = cosPhi;
    let _e542 = bentIndex;
    let _e545 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e539)) / _e542)) * _e545);
    let _e547 = cosD;
    let _e548 = h_7;
    let _e549 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e547 * sqrt(clamp((1f - (_e548 * _e549)), 0f, 1f)))), 5f))));
    let _e560 = hairPigment;
    let _e561 = h_7;
    let _e562 = h_7;
    let _e564 = bentIndex;
    let _e565 = bentIndex;
    let _e572 = cosD;
    passOnce = pow(_e560, vec3(((0.5f * sqrt(clamp((1f - ((_e561 * _e562) / (_e564 * _e565))), 0f, 1f))) / _e572)));
    let _e578 = unnamed.drawFiber[0u];
    let _e579 = width_2;
    let _e581 = sinSum;
    let _e582 = scaleLean;
    param_219 = (0.5f * _e579);
    param_220 = (_e581 - _e582);
    let _e584 = strandLobe_u0028_f1_u003b_f1_u003b((&param_219), (&param_220));
    let _e586 = cosPhi;
    let _e591 = passIn;
    let _e593 = passIn;
    let _e595 = passOnce;
    let _e597 = light_8;
    light_8 = (_e597 + (_e595 * ((((_e578 * _e584) * exp(((-3.65f * _e586) - 3.98f))) * _e591) * _e593)));
    let _e599 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e599)), 5f))));
    let _e606 = (*highlight_3);
    let _e607 = width_2;
    let _e609 = sinSum;
    let _e610 = scaleLean;
    param_221 = (2f * _e607);
    param_222 = (_e609 - (4f * _e610));
    let _e613 = strandLobe_u0028_f1_u003b_f1_u003b((&param_221), (&param_222));
    let _e615 = cosPhi;
    let _e620 = edge_3;
    let _e622 = edge_3;
    let _e624 = edge_3;
    let _e627 = hairPigment;
    let _e628 = cosD;
    let _e633 = light_8;
    light_8 = (_e633 + (pow(_e627, vec3((0.8f / _e628))) * (((((_e606 * _e613) * exp(((17f * _e615) - 16.78f))) * _e620) * _e622) * (1f - _e624))));
    let _e635 = vAcross;
    param_223 = _e635;
    let _e636 = (*v_11);
    param_224 = _e636;
    let _e637 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    facing_2 = _e637;
    let _e638 = facing_2;
    let _e639 = (*l_7);
    wrapLight_1 = clamp(((dot(_e638, _e639) + 1f) * 0.25f), 0f, 1f);
    let _e644 = hairPigment;
    pigmentLuma = max(dot(_e644, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e647 = hairPigment;
    let _e649 = wrapLight_1;
    let _e653 = hairPigment;
    let _e654 = pigmentLuma;
    let _e657 = (*shadow_2);
    let _e662 = light_8;
    light_8 = (_e662 + (((sqrt(_e647) * _e649) / vec3(3.1415927f)) * pow((_e653 / vec3(_e654)), vec3((1f - _e657)))));
    let _e664 = light_8;
    return (max(_e664, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e439 = unnamed_1.snowTracks[0i][3u];
    side_3 = _e439;
    let _e440 = (*p_14);
    let _e445 = unnamed_1.snowTracks[0i][2u];
    at_10 = (_e440.xz / vec2(_e445));
    let _e448 = at_10;
    let _e451 = unnamed_1.snowTracks[0i];
    inside_5 = (_e448 - _e451.xy);
    let _e454 = inside_5;
    let _e455 = side_3;
    let _e456 = inside_5;
    border = min(_e454, (vec2(_e455) - _e456));
    let _e461 = border[0u];
    let _e463 = border[1u];
    if (min(_e461, _e463) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e466 = at_10;
    center_2 = floor(_e466);
    let _e468 = at_10;
    let _e469 = center_2;
    f_11 = (_e468 - _e469);
    let _e472 = f_11[0u];
    let _e476 = f_11[0u];
    let _e480 = f_11[0u];
    let _e483 = f_11[0u];
    let _e485 = f_11[0u];
    let _e489 = f_11[0u];
    let _e492 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e472)) * (1f - _e476)), ((0.5f + _e480) - (_e483 * _e485)), ((0.5f * _e489) * _e492));
    let _e496 = f_11[1u];
    let _e500 = f_11[1u];
    let _e504 = f_11[1u];
    let _e507 = f_11[1u];
    let _e509 = f_11[1u];
    let _e513 = f_11[1u];
    let _e516 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e496)) * (1f - _e500)), ((0.5f + _e504) - (_e507 * _e509)), ((0.5f * _e513) * _e516));
    let _e520 = f_11[0u];
    let _e523 = f_11[0u];
    let _e527 = f_11[0u];
    dx = vec3<f32>((_e520 - 1f), (1f - (2f * _e523)), _e527);
    let _e530 = f_11[1u];
    let _e533 = f_11[1u];
    let _e537 = f_11[1u];
    dz = vec3<f32>((_e530 - 1f), (1f - (2f * _e533)), _e537);
    let _e539 = center_2;
    first_3 = (vec2<i32>(_e539) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e543 = z_4;
        if (_e543 < 3i) {
            x_3 = 0i;
            loop {
                let _e545 = x_3;
                if (_e545 < 3i) {
                    let _e547 = first_3;
                    let _e548 = x_3;
                    let _e549 = z_4;
                    let _e552 = side_3;
                    texel_6 = ((_e547 + vec2<i32>(_e548, _e549)) & vec2((i32(_e552) - 1i)));
                    let _e560 = unnamed_1.snowTracks[1i][1u];
                    let _e563 = texel_6[0u];
                    let _e568 = texel_6[1u];
                    let _e570 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e560) + (_e563 >> u32(1i))), _e568), 0i);
                    pair = _e570;
                    let _e572 = texel_6[0u];
                    if ((_e572 & 1i) == 0i) {
                        let _e575 = pair;
                        local_47 = _e575.xy;
                    } else {
                        let _e577 = pair;
                        local_47 = _e577.zw;
                    }
                    let _e579 = local_47;
                    level = _e579;
                    let _e581 = level[1u];
                    let _e583 = (*p_14)[1u];
                    if (abs((_e581 - _e583)) > 0.6f) {
                        continue;
                    }
                    let _e588 = level[0u];
                    let _e592 = unnamed_1.snowTracks[1i][0u];
                    let _e595 = x_3;
                    let _e597 = dx[_e595];
                    let _e598 = z_4;
                    let _e600 = wz[_e598];
                    let _e602 = x_3;
                    let _e604 = wx[_e602];
                    let _e605 = z_4;
                    let _e607 = dz[_e605];
                    let _e609 = x_3;
                    let _e611 = wx[_e609];
                    let _e612 = z_4;
                    let _e614 = wz[_e612];
                    let _e618 = track;
                    track = (_e618 + (vec3<f32>((_e597 * _e600), (_e604 * _e607), (_e611 * _e614)) * max((_e588 - _e592), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e620 = x_3;
                    x_3 = (_e620 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e622 = z_4;
            z_4 = (_e622 + 1i);
        }
    }
    let _e627 = unnamed_1.snowTracks[0i][2u];
    let _e628 = track;
    let _e631 = (_e628.xy / vec2(_e627));
    track[0u] = _e631.x;
    track[1u] = _e631.y;
    let _e636 = track;
    let _e637 = side_3;
    let _e640 = border[0u];
    let _e642 = border[1u];
    return (_e636 * smoothstep(2f, (0.1f * _e637), min(_e640, _e642)));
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
        let _e433 = layer_5;
        if (_e433 < 2i) {
            let _e435 = (*xz);
            let _e437 = layer_5;
            let _e440 = layer_5;
            p_15 = ((_e435 * 3.1f) + vec2<f32>((f32(_e437) * 17.3f), (f32(_e440) * 7.9f)));
            let _e445 = p_15;
            cell_3 = floor(_e445);
            let _e447 = cell_3;
            let _e448 = layer_5;
            param_225 = (_e447 + vec2((f32(_e448) * 31f)));
            let _e453 = hash21_u0028_vf2_u003b((&param_225));
            seed = _e453;
            let _e454 = cell_3;
            let _e457 = seed;
            let _e458 = cell_3;
            param_226 = (_e458 + vec2(5.7f));
            let _e461 = hash21_u0028_vf2_u003b((&param_226));
            center_3 = ((_e454 + vec2(0.25f)) + (vec2<f32>(_e457, _e461) * 0.5f));
            let _e465 = (*time);
            let _e467 = seed;
            age = fract(((_e465 * 1.1f) + (_e467 * 7.3f)));
            let _e471 = p_15;
            let _e472 = center_3;
            d_23 = (_e471 - _e472);
            let _e474 = d_23;
            r_3 = length(_e474);
            let _e476 = r_3;
            let _e477 = age;
            ring = (_e476 - (_e477 * 0.45f));
            let _e480 = ring;
            let _e483 = ring;
            let _e485 = ring;
            let _e490 = age;
            wave = ((sin((_e480 * 42f)) * exp(((-(_e483) * _e485) * 160f))) * (1f - _e490));
            let _e493 = r_3;
            if (_e493 > 0.0001f) {
                let _e495 = d_23;
                let _e496 = r_3;
                let _e499 = wave;
                local_48 = ((_e495 / vec2(_e496)) * _e499);
            } else {
                local_48 = vec2<f32>(0f, 0f);
            }
            let _e501 = local_48;
            let _e502 = slope_2;
            slope_2 = (_e502 + _e501);
            continue;
        } else {
            break;
        }
        continuing {
            let _e504 = layer_5;
            layer_5 = (_e504 + 1i);
        }
    }
    let _e506 = slope_2;
    return (_e506 * 0.5f);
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

    let _e455 = world_1;
    param_227 = _e455;
    let _e456 = shelterCover_u0028_vf3_u003b((&param_227));
    boxes = _e456;
    let _e457 = boxes;
    let _e458 = world_1;
    param_228 = _e458;
    let _e459 = (*geometric);
    param_229 = _e459;
    param_230 = 0i;
    let _e460 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_228), (&param_229), (&param_230));
    cover_3 = max(_e457, _e460);
    let _e465 = unnamed_1.weatherData[0i][0u];
    let _e469 = unnamed_1.weatherData[1i][0u];
    let _e470 = cover_3;
    wet = mix(_e465, _e469, _e470);
    snow = 0f;
    let _e475 = unnamed_1.weatherData[0i][2u];
    let _e479 = unnamed_1.weatherData[1i][1u];
    if ((_e475 + _e479) > 0f) {
        let _e485 = unnamed_1.weatherData[0i][2u];
        let _e489 = unnamed_1.weatherData[1i][1u];
        let _e490 = boxes;
        let _e491 = world_1;
        param_231 = _e491;
        let _e492 = (*geometric);
        param_232 = _e492;
        param_233 = 1i;
        let _e493 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_231), (&param_232), (&param_233));
        snow = mix(_e485, _e489, max(_e490, _e493));
    }
    let _e499 = unnamed_1.weatherData[0i][1u];
    let _e500 = cover_3;
    puddles = (_e499 * (1f - _e500));
    let _e506 = unnamed_1.weatherData[20i][3u];
    let _e507 = cover_3;
    rings = (_e506 * (1f - _e507));
    let _e511 = (*geometric)[1u];
    up_1 = clamp(_e511, 0f, 1f);
    let _e513 = world_1;
    let _e518 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e513.xz / vec2(max(_e518, 0.001f)));
    let _e522 = xz_1;
    param_234 = _e522;
    let _e523 = noise2_u0028_vf2_u003b((&param_234));
    let _e525 = xz_1;
    param_235 = ((_e525 * 2.7f) + vec2(3.1f));
    let _e529 = noise2_u0028_vf2_u003b((&param_235));
    let _e532 = xz_1;
    param_236 = ((_e532 * 7.3f) + vec2(1.7f));
    let _e536 = noise2_u0028_vf2_u003b((&param_236));
    pattern = (((0.62f * _e523) + (0.26f * _e529)) + (0.12f * _e536));
    let _e539 = wet;
    if (_e539 > 0f) {
        let _e541 = wet;
        let _e542 = up_1;
        let _e546 = pattern;
        w_1 = ((_e541 * (0.45f + (0.55f * _e542))) * (0.85f + (0.3f * _e546)));
        let _e550 = w_1;
        w_1 = clamp(_e550, 0f, 1f);
        let _e552 = w_1;
        let _e554 = (*metallic_4);
        let _e558 = (*base_7);
        (*base_7) = (_e558 * (1f - ((0.5f * _e552) * (1f - _e554))));
        let _e560 = (*roughness_8);
        let _e561 = (*roughness_8);
        let _e563 = w_1;
        (*roughness_8) = mix(_e560, min(_e561, 0.12f), _e563);
    }
    let _e565 = puddles;
    let _e567 = up_1;
    if ((_e565 > 0f) && (_e567 > 0.9f)) {
        let _e570 = puddles;
        let _e573 = puddles;
        let _e576 = pattern;
        let _e579 = up_1;
        water = (smoothstep(((1f - _e570) - 0.04f), ((1f - _e573) + 0.04f), (1f - _e576)) * smoothstep(0.9f, 0.97f, _e579));
        let _e582 = water;
        let _e584 = (*metallic_4);
        let _e588 = (*base_7);
        (*base_7) = (_e588 * (1f - ((0.35f * _e582) * (1f - _e584))));
        let _e590 = (*metallic_4);
        let _e591 = water;
        (*metallic_4) = mix(_e590, 0f, _e591);
        let _e593 = (*roughness_8);
        let _e594 = water;
        (*roughness_8) = mix(_e593, 0.02f, _e594);
        let _e596 = (*ao_2);
        let _e597 = water;
        (*ao_2) = mix(_e596, 1f, _e597);
        let _e599 = rings;
        if (_e599 > 0f) {
            let _e601 = rings;
            let _e602 = world_1;
            param_237 = _e602.xz;
            let _e606 = unnamed.camera[3u];
            param_238 = _e606;
            let _e607 = ripples_u0028_vf2_u003b_f1_u003b((&param_237), (&param_238));
            local_49 = (_e607 * _e601);
        } else {
            local_49 = vec2<f32>(0f, 0f);
        }
        let _e609 = local_49;
        slope_3 = _e609;
        let _e610 = (*n_18);
        let _e612 = slope_3[0u];
        let _e615 = slope_3[1u];
        let _e619 = water;
        (*n_18) = normalize(mix(_e610, normalize(vec3<f32>(-(_e612), 1f, -(_e615))), vec3(_e619)));
    }
    let _e623 = snow;
    if (_e623 > 0f) {
        let _e625 = up_1;
        level_1 = smoothstep(0.35f, 0.8f, _e625);
        let _e630 = unnamed_1.snowTracks[1i][3u];
        if (_e630 > 0.5f) {
            let _e632 = world_1;
            param_239 = _e632;
            let _e633 = snowTrack_u0028_vf3_u003b((&param_239));
            local_50 = _e633;
        } else {
            local_50 = vec3<f32>(0f, 0f, 0f);
        }
        let _e634 = local_50;
        track_1 = _e634;
        let _e635 = snow;
        let _e639 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e635 * _e639);
        let _e642 = track_1[2u];
        let _e645 = snow;
        snow = (_e645 * (1f - smoothstep(0.75f, 1f, _e642)));
        let _e647 = level_1;
        let _e648 = snow;
        let _e651 = snow;
        let _e654 = pattern;
        let _e657 = world_1;
        param_240 = (_e657.xz * 9.1f);
        let _e660 = noise2_u0028_vf2_u003b((&param_240));
        lying = (_e647 * smoothstep(((1f - _e648) - 0.1f), ((1f - _e651) + 0.1f), ((1f - (0.5f * _e654)) - (0.5f * _e660))));
        let _e665 = lying;
        snowCover = _e665;
        let _e666 = (*base_7);
        let _e668 = track_1[2u];
        let _e672 = lying;
        (*base_7) = mix(_e666, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e668))), vec3(_e672));
        let _e675 = (*metallic_4);
        let _e676 = lying;
        (*metallic_4) = mix(_e675, 0f, _e676);
        let _e678 = (*roughness_8);
        let _e679 = lying;
        (*roughness_8) = mix(_e678, 0.7f, _e679);
        let _e681 = (*ao_2);
        let _e682 = lying;
        let _e685 = track_1[2u];
        let _e687 = level_1;
        (*ao_2) = (mix(_e681, 1f, _e682) * (1f - ((0.45f * _e685) * _e687)));
        let _e691 = (*n_18);
        let _e692 = (*geometric);
        let _e693 = lying;
        let _e696 = level_1;
        let _e697 = thickness_1;
        let _e700 = track_1[0u];
        let _e702 = track_1[1u];
        (*n_18) = normalize((mix(_e691, _e692, vec3(_e693)) + (vec3<f32>(_e700, 0f, _e702) * (_e696 * _e697))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;

    let _e424 = coord_1;
    let _e425 = dpdx(_e424);
    uvX = _e425;
    let _e426 = coord_1;
    let _e427 = dpdy(_e426);
    uvY = _e427;
    let _e429 = uvX[0u];
    let _e431 = uvY[1u];
    let _e434 = uvX[1u];
    let _e436 = uvY[0u];
    det_1 = ((_e429 * _e431) - (_e434 * _e436));
    let _e439 = (*dpdy_4);
    let _e441 = uvX[0u];
    let _e443 = (*dpdx_4);
    let _e445 = uvY[0u];
    let _e448 = det_1;
    param_241 = (((_e439 * _e441) - (_e443 * _e445)) * select(1f, -1f, (_e448 < 0f)));
    param_242 = vec3<f32>(0f, 1f, 0f);
    let _e452 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    return _e452;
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

    let _e432 = world_1;
    let _e433 = dpdx(_e432);
    dx_1 = _e433;
    let _e434 = world_1;
    let _e435 = dpdy(_e434);
    dy = _e435;
    let _e436 = coord_1;
    let _e437 = dpdx(_e436);
    uvX_1 = _e437;
    let _e438 = coord_1;
    let _e439 = dpdy(_e438);
    uvY_1 = _e439;
    let _e441 = uvX_1[0u];
    let _e443 = uvY_1[1u];
    let _e446 = uvX_1[1u];
    let _e448 = uvY_1[0u];
    det_2 = ((_e441 * _e443) - (_e446 * _e448));
    let _e451 = det_2;
    let _e452 = det_2;
    let _e454 = uvX_1;
    let _e455 = uvX_1;
    let _e458 = uvY_1;
    let _e459 = uvY_1;
    if ((_e451 * _e452) <= ((0.0000000001f * dot(_e454, _e455)) * dot(_e458, _e459))) {
        let _e463 = (*n_19);
        return _e463;
    }
    let _e464 = dx_1;
    let _e466 = uvY_1[1u];
    let _e468 = dy;
    let _e470 = uvX_1[1u];
    let _e473 = det_2;
    du = (((_e464 * _e466) - (_e468 * _e470)) * sign(_e473));
    let _e476 = dy;
    let _e478 = uvX_1[0u];
    let _e480 = dx_1;
    let _e482 = uvY_1[0u];
    let _e485 = det_2;
    dv = (((_e476 * _e478) - (_e480 * _e482)) * sign(_e485));
    let _e488 = du;
    let _e489 = (*n_19);
    let _e490 = (*n_19);
    let _e491 = du;
    tangent = (_e488 - (_e489 * dot(_e490, _e491)));
    let _e495 = tangent;
    let _e496 = tangent;
    let _e498 = du;
    let _e499 = du;
    if (dot(_e495, _e496) <= (0.0000000001f * dot(_e498, _e499))) {
        let _e503 = (*n_19);
        return _e503;
    }
    let _e504 = tangent;
    tangent = normalize(_e504);
    let _e506 = (*n_19);
    let _e507 = tangent;
    bitangent = cross(_e506, _e507);
    let _e509 = bitangent;
    let _e510 = dv;
    handedness = dot(_e509, _e510);
    let _e512 = handedness;
    let _e513 = handedness;
    let _e515 = dv;
    let _e516 = dv;
    if ((_e512 * _e513) <= (0.0000000001f * dot(_e515, _e516))) {
        let _e520 = (*n_19);
        return _e520;
    }
    let _e521 = (*sampleRGB);
    local_51 = ((_e521 * 2f) - vec3(1f));
    let _e527 = unnamed.emissionNormal[3u];
    let _e528 = local_51;
    let _e530 = (_e528.xy * _e527);
    local_51[0u] = _e530.x;
    local_51[1u] = _e530.y;
    let _e535 = tangent;
    let _e537 = local_51[0u];
    let _e539 = bitangent;
    let _e540 = handedness;
    let _e544 = local_51[1u];
    let _e547 = (*n_19);
    let _e549 = local_51[2u];
    param_243 = (((_e535 * _e537) + ((_e539 * sign(_e540)) * _e544)) + (_e547 * _e549));
    let _e552 = (*n_19);
    param_244 = _e552;
    let _e553 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
    return _e553;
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
    var local_57: f32;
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
    var phi_8313_: bool;
    var phi_8369_: bool;
    var phi_8474_: bool;
    var phi_8482_: bool;
    var phi_8494_: bool;
    var phi_8509_: bool;

    let _e650 = unnamed.baseFactor;
    let _e651 = albedo_1;
    base_8 = (_e650 * _e651);
    let _e654 = unnamed.emissionNormal;
    emission = _e654.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e656 = surfaceNormal_1;
    param_245 = _e656;
    param_246 = vec3<f32>(0f, 1f, 0f);
    let _e657 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_245), (&param_246));
    n_20 = _e657;
    let _e658 = world_1;
    let _e659 = dpdx(_e658);
    dpdx_5 = _e659;
    let _e660 = world_1;
    let _e661 = dpdy(_e660);
    dpdy_5 = _e661;
    let _e663 = gl_FragCoord_1[2u];
    let _e664 = dpdx(_e663);
    let _e666 = gl_FragCoord_1[2u];
    let _e667 = dpdy(_e666);
    depthSlope_2 = vec2<f32>(_e664, _e667);
    let _e670 = metalRoughOcclusion[3u];
    if (_e670 > 0.5f) {
        let _e672 = mapRegion;
        tile_3 = (_e672.zw * 0.5f);
        let _e675 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e675)));
        let _e680 = mapRegion;
        let _e682 = coord_1;
        let _e683 = tile_3;
        let _e685 = edge_4;
        let _e686 = edge_4;
        let _e687 = tile_3;
        let _e688 = edge_4;
        uv_10 = (_e680.xy + clamp((_e682 * _e683), _e685, max(_e686, (_e687 - _e688))));
        let _e693 = uv_10;
        let _e694 = textureSample(atlasTexture, atlasSampler, _e693);
        colorMap = _e694;
        let _e695 = colorMap;
        param_247 = _e695.xyz;
        let _e697 = srgbToLinear_u0028_vf3_u003b((&param_247));
        let _e699 = colorMap[3u];
        let _e704 = base_8;
        base_8 = (_e704 * vec4<f32>(_e697.x, _e697.y, _e697.z, _e699));
        let _e706 = uv_10;
        let _e708 = tile_3[0u];
        let _e711 = textureSample(atlasTexture, atlasSampler, (_e706 + vec2<f32>(_e708, 0f)));
        let _e712 = n_20;
        param_248 = _e712;
        param_249 = _e711.xyz;
        let _e714 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
        n_20 = _e714;
        let _e715 = uv_10;
        let _e717 = tile_3[1u];
        let _e720 = textureSample(atlasTexture, atlasSampler, (_e715 + vec2<f32>(0f, _e717)));
        orm = _e720.xyz;
        let _e722 = uv_10;
        let _e723 = tile_3;
        let _e725 = textureSample(atlasTexture, atlasSampler, (_e722 + _e723));
        param_250 = _e725.xyz;
        let _e727 = srgbToLinear_u0028_vf3_u003b((&param_250));
        let _e728 = emission;
        emission = (_e728 * _e727);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e732 = unnamed.drawFiber[3u];
    isStrand = (_e732 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e734 = isStrand;
    if _e734 {
        let _e737 = unnamed.drawFiber[3u];
        if (_e737 > 1.5f) {
            let _e739 = surfaceNormal_1;
            param_251 = _e739;
            param_252 = vec3<f32>(0f, 1f, 0f);
            let _e740 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_52 = _e740;
        } else {
            let _e741 = dpdx_5;
            param_253 = _e741;
            let _e742 = dpdy_5;
            param_254 = _e742;
            let _e743 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
            local_52 = _e743;
        }
        let _e744 = local_52;
        strand = _e744;
    }
    let _e746 = unnamed.drawScatter;
    scatter_2 = _e746.xyz;
    let _e749 = metalRoughOcclusion[0u];
    let _e751 = orm[2u];
    metallic_5 = clamp((_e749 * _e751), 0f, 1f);
    let _e755 = metalRoughOcclusion[1u];
    let _e757 = orm[1u];
    roughness_9 = clamp((_e755 * _e757), 0.045f, 1f);
    let _e761 = orm[0u];
    let _e763 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e761, _e763);
    let _e766 = unnamed.drawThin;
    thin = _e766.xyz;
    let _e771 = unnamed_1.weatherData[1i][3u];
    let _e772 = (_e771 > 0f);
    phi_8313_ = _e772;
    if !(_e772) {
        let _e776 = unnamed_1.weatherData[0i];
        let _e779 = unnamed_1.weatherData[0i];
        let _e784 = unnamed_1.weatherData[1i][0u];
        let _e789 = unnamed_1.weatherData[1i][1u];
        phi_8313_ = (((dot(_e776, _e779) + _e784) + _e789) > 0f);
    }
    let _e793 = phi_8313_;
    weather = _e793;
    if NO_WEATHER {
        weather = false;
    }
    let _e794 = weather;
    if _e794 {
        let _e795 = base_8;
        b_5 = _e795.xyz;
        let _e797 = surfaceNormal_1;
        param_255 = _e797;
        param_256 = vec3<f32>(0f, 1f, 0f);
        let _e798 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        let _e799 = b_5;
        param_257 = _e799;
        let _e800 = metallic_5;
        param_258 = _e800;
        let _e801 = roughness_9;
        param_259 = _e801;
        let _e802 = ao_3;
        param_260 = _e802;
        let _e803 = n_20;
        param_261 = _e803;
        param_262 = _e798;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262));
        let _e804 = param_257;
        b_5 = _e804;
        let _e805 = param_258;
        metallic_5 = _e805;
        let _e806 = param_259;
        roughness_9 = _e806;
        let _e807 = param_260;
        ao_3 = _e807;
        let _e808 = param_261;
        n_20 = _e808;
        let _e809 = b_5;
        base_8[0u] = _e809.x;
        base_8[1u] = _e809.y;
        base_8[2u] = _e809.z;
    }
    let _e816 = base_8;
    shadedBase = _e816.xyz;
    let _e818 = metallic_5;
    let _e820 = snowCover;
    let _e823 = scatter_2;
    scatter_2 = (_e823 * ((1f - _e818) * (1f - _e820)));
    let _e827 = unnamed.drawScatter[3u];
    let _e828 = (_e827 > 0f);
    phi_8369_ = _e828;
    if _e828 {
        let _e829 = scatter_2;
        phi_8369_ = any((_e829 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e833 = phi_8369_;
    isSoft = _e833;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e834 = surfaceNormal_1;
    param_263 = _e834;
    let _e835 = n_20;
    param_264 = _e835;
    let _e836 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_263), (&param_264));
    smoothNormal_1 = _e836;
    let _e837 = snowCover;
    if (_e837 > 0.5f) {
        isStrand = false;
    }
    let _e839 = isSoft;
    if _e839 {
        let _e842 = unnamed.drawScatter[3u];
        lightDepth = _e842;
        let _e843 = smoothNormal_1;
        let _e846 = unnamed.drawScatter[3u];
        shadowOffset = (_e843 * _e846);
    }
    let _e848 = isStrand;
    if _e848 {
        isSoft = false;
        let _e851 = unnamed.drawFiber[2u];
        lightDepth = _e851;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e852 = metallic_5;
    let _e854 = snowCover;
    let _e857 = thin;
    thin = (_e857 * ((1f - _e852) * (1f - _e854)));
    let _e859 = thin;
    translucent = any((_e859 > vec3<f32>(0f, 0f, 0f)));
    let _e862 = shadedBase;
    let _e863 = thin;
    let _e868 = shadedBase;
    shadedBase = (_e868 / max(vec3<f32>(1f, 1f, 1f), (_e862 * (vec3(1f) + _e863))));
    let _e870 = shadedBase;
    let _e871 = thin;
    farBase = (_e870 * _e871);
    let _e874 = unnamed.camera;
    let _e876 = world_1;
    param_265 = (_e874.xyz - _e876);
    let _e878 = n_20;
    param_266 = _e878;
    let _e879 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_265), (&param_266));
    v_12 = _e879;
    let _e881 = unnamed.sun;
    param_267 = _e881.xyz;
    param_268 = vec3<f32>(0f, 0f, 0f);
    let _e883 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
    l_8 = _e883;
    let _e884 = isStrand;
    if _e884 {
        let _e887 = unnamed.drawFiber[3u];
        if (_e887 > 1.5f) {
            let _e889 = strand;
            let _e890 = v_12;
            param_269 = (_e889 + (_e890 * 0.5f));
            let _e893 = strand;
            param_270 = _e893;
            let _e894 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_269), (&param_270));
            local_53 = _e894;
        } else {
            let _e895 = v_12;
            let _e896 = strand;
            let _e897 = v_12;
            let _e898 = strand;
            param_271 = (_e895 - (_e896 * dot(_e897, _e898)));
            let _e902 = n_20;
            param_272 = _e902;
            let _e903 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
            local_53 = _e903;
        }
        let _e904 = local_53;
        n_20 = _e904;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8474_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e908 = unnamed_1.cascadeView[3u];
        phi_8474_ = (_e908 < 0.5f);
    }
    let _e911 = phi_8474_;
    phi_8482_ = _e911;
    if !(_e911) {
        let _e913 = n_20;
        let _e914 = l_8;
        phi_8482_ = (dot(_e913, _e914) > 0f);
    }
    let _e918 = phi_8482_;
    let _e919 = translucent;
    let _e921 = isSoft;
    let _e923 = isStrand;
    let _e924 = (((_e918 || _e919) || _e921) || _e923);
    phi_8494_ = _e924;
    if !(_e924) {
        let _e926 = debugView_u0028_();
        phi_8494_ = (_e926 == 9i);
    }
    let _e929 = phi_8494_;
    if _e929 {
        let _e930 = surfaceNormal_1;
        param_273 = _e930;
        let _e931 = n_20;
        param_274 = _e931;
        let _e932 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
        let _e933 = translucent;
        phi_8509_ = _e933;
        if _e933 {
            let _e934 = n_20;
            let _e935 = l_8;
            phi_8509_ = (dot(_e934, _e935) < 0f);
        }
        let _e939 = phi_8509_;
        if _e939 {
            let _e942 = unnamed.drawThin[3u];
            local_54 = _e942;
        } else {
            local_54 = 0f;
        }
        param_275 = _e932;
        let _e943 = dpdx_5;
        param_276 = _e943;
        let _e944 = dpdy_5;
        param_277 = _e944;
        let _e945 = depthSlope_2;
        param_278 = _e945;
        let _e946 = local_54;
        param_279 = _e946;
        let _e947 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_275), (&param_276), (&param_277), (&param_278), (&param_279));
        shadow_3 = _e947;
        let _e948 = shadow_3;
        if (_e948 > 0f) {
            let _e950 = isStrand;
            if _e950 {
                let _e951 = shadedBase;
                param_280 = _e951;
                let _e952 = roughness_9;
                param_281 = _e952;
                param_282 = 1f;
                let _e953 = strand;
                param_283 = _e953;
                let _e954 = v_12;
                param_284 = _e954;
                let _e955 = l_8;
                param_285 = _e955;
                let _e956 = shadow_3;
                param_286 = _e956;
                let _e957 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
                direct_1 = _e957;
            } else {
                let _e958 = isSoft;
                if _e958 {
                    let _e959 = shadedBase;
                    param_287 = _e959;
                    let _e960 = roughness_9;
                    param_288 = _e960;
                    param_289 = 1f;
                    let _e961 = scatter_2;
                    param_290 = _e961;
                    let _e962 = n_20;
                    param_291 = _e962;
                    let _e963 = smoothNormal_1;
                    param_292 = _e963;
                    let _e964 = v_12;
                    param_293 = _e964;
                    let _e965 = l_8;
                    param_294 = _e965;
                    let _e966 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293), (&param_294));
                    let _e967 = shadow_3;
                    param_295 = _e967;
                    let _e968 = scatter_2;
                    param_296 = _e968;
                    let _e969 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_295), (&param_296));
                    let _e970 = shadow_3;
                    direct_1 = (_e966 * (_e969 / vec3(_e970)));
                } else {
                    let _e974 = shadedBase;
                    param_297 = _e974;
                    let _e975 = metallic_5;
                    param_298 = _e975;
                    let _e976 = roughness_9;
                    param_299 = _e976;
                    param_300 = 1f;
                    let _e977 = n_20;
                    param_301 = _e977;
                    let _e978 = v_12;
                    param_302 = _e978;
                    let _e979 = l_8;
                    param_303 = _e979;
                    let _e980 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                    direct_1 = _e980;
                }
            }
            let _e981 = translucent;
            if _e981 {
                let _e982 = farBase;
                let _e983 = n_20;
                let _e984 = l_8;
                let _e990 = direct_1;
                direct_1 = (_e990 + (_e982 * (0.96f * max(-(dot(_e983, _e984)), 0f))));
            }
            let _e994 = unnamed_1.skyLight[0i];
            let _e996 = shadow_3;
            let _e998 = direct_1;
            direct_1 = (_e998 * (_e994.xyz * _e996));
        }
    }
    first_4 = 0i;
    count_5 = 0i;
    let _e1003 = unnamed_1.localLights[0i][0u];
    clustered = (_e1003 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1005 = clustered;
    if _e1005 {
        let _e1008 = unnamed_1.localLights[1i];
        grid_3 = _e1008;
        let _e1011 = unnamed_1.localLights[2i];
        slices = _e1011;
        let _e1012 = screenPosition;
        let _e1015 = screenPosition[2u];
        ndc_7 = (_e1012.xy / vec2(_e1015));
        let _e1018 = ndc_7;
        let _e1022 = grid_3;
        let _e1026 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1018 * 0.5f) + vec2(0.5f)) * _e1022.xy)), vec2<f32>(0f, 0f), (_e1026.xy - vec2(1f))));
        let _e1032 = world_1;
        let _e1034 = unnamed.camera;
        range_3 = length((_e1032 - _e1034.xyz));
        let _e1038 = range_3;
        let _e1040 = slices[0u];
        if (_e1038 <= _e1040) {
            local_55 = 0i;
        } else {
            let _e1042 = range_3;
            let _e1044 = slices[0u];
            let _e1048 = slices[1u];
            local_55 = i32(floor((log((_e1042 / _e1044)) * _e1048)));
        }
        let _e1052 = local_55;
        slice = _e1052;
        let _e1053 = slice;
        let _e1055 = grid_3[2u];
        if (_e1053 < i32(_e1055)) {
            let _e1058 = slice;
            let _e1060 = grid_3[1u];
            let _e1064 = tile_4[1u];
            let _e1067 = grid_3[0u];
            let _e1071 = tile_4[0u];
            cluster = ((((_e1058 * i32(_e1060)) + _e1064) * i32(_e1067)) + _e1071);
            let _e1074 = grid_3[3u];
            let _e1076 = cluster;
            param_304 = (i32(_e1074) + (_e1076 / 2i));
            let _e1079 = lightTexel_u0028_i1_u003b((&param_304));
            ranges = _e1079;
            let _e1080 = cluster;
            if ((_e1080 & 1i) == 0i) {
                let _e1083 = ranges;
                local_56 = _e1083.xy;
            } else {
                let _e1085 = ranges;
                local_56 = _e1085.zw;
            }
            let _e1087 = local_56;
            entry = _e1087;
            let _e1089 = entry[0u];
            first_4 = i32(_e1089);
            let _e1092 = entry[1u];
            count_5 = i32(_e1092);
        }
    }
    k_4 = 0i;
    loop {
        let _e1094 = k_4;
        let _e1095 = count_5;
        if (_e1094 < _e1095) {
            let _e1097 = first_4;
            let _e1098 = k_4;
            item = (_e1097 + _e1098);
            let _e1103 = unnamed_1.localLights[2i][2u];
            let _e1105 = item;
            param_305 = (i32(_e1103) + (_e1105 / 4i));
            let _e1108 = lightTexel_u0028_i1_u003b((&param_305));
            let _e1109 = item;
            let _e1110 = (_e1109 & 3i);
            i_8 = i32(select(select(select(_e1108[0i], _e1108[1i], (1i == _e1110)), _e1108[2i], (2i == _e1110)), _e1108[3i], (3i == _e1110)));
            let _e1126 = i_8;
            offset_14 = (4i * _e1126);
            let _e1128 = offset_14;
            param_306 = _e1128;
            let _e1129 = lightTexel_u0028_i1_u003b((&param_306));
            source = _e1129;
            let _e1130 = offset_14;
            param_307 = (_e1130 + 1i);
            let _e1132 = lightTexel_u0028_i1_u003b((&param_307));
            intensity_1 = _e1132;
            let _e1133 = intensity_1;
            if !(any((_e1133.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1138 = source;
            let _e1140 = world_1;
            delta_1 = (_e1138.xyz - _e1140);
            let _e1142 = delta_1;
            let _e1143 = delta_1;
            d2_ = dot(_e1142, _e1143);
            let _e1146 = source[3u];
            let _e1148 = source[3u];
            r2_ = (_e1146 * _e1148);
            let _e1150 = d2_;
            let _e1152 = d2_;
            let _e1153 = r2_;
            if ((_e1150 <= 0.00000000000000000001f) || (_e1152 >= _e1153)) {
                continue;
            }
            let _e1156 = delta_1;
            let _e1157 = d2_;
            toward = (_e1156 * inverseSqrt(_e1157));
            let _e1161 = intensity_1[3u];
            spot_1 = (_e1161 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1164 = intensity_1[3u];
            if (abs((_e1164 - 0.5f)) > 1f) {
                let _e1171 = unnamed_1.localLights[1i][3u];
                let _e1173 = i_8;
                let _e1177 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1171) + (3i * (_e1173 - i32(_e1177))));
                let _e1182 = moreAt;
                param_308 = _e1182;
                let _e1183 = lightTexel_u0028_i1_u003b((&param_308));
                lampMore = _e1183;
                let _e1185 = lampMore[0u];
                let _e1189 = unnamed.drawLayers[0u];
                if ((i32(_e1185) & i32(_e1189)) == 0i) {
                    continue;
                }
                let _e1194 = lampMore[2u];
                isArea = (_e1194 > 0f);
                let _e1196 = isArea;
                if _e1196 {
                    spot_1 = false;
                    let _e1197 = moreAt;
                    param_309 = (_e1197 + 1i);
                    let _e1199 = lightTexel_u0028_i1_u003b((&param_309));
                    areaSide_2 = _e1199;
                    let _e1200 = moreAt;
                    param_310 = (_e1200 + 2i);
                    let _e1202 = lightTexel_u0028_i1_u003b((&param_310));
                    areaRise_2 = _e1202;
                }
            }
            let _e1203 = translucent;
            let _e1204 = isSoft;
            let _e1206 = isStrand;
            litThrough = ((_e1203 || _e1204) || _e1206);
            let _e1208 = n_20;
            let _e1209 = toward;
            let _e1212 = litThrough;
            let _e1215 = isArea;
            if (((dot(_e1208, _e1209) <= 0f) && !(_e1212)) && !(_e1215)) {
                continue;
            }
            let _e1218 = d2_;
            let _e1219 = r2_;
            ratio = (_e1218 / _e1219);
            let _e1221 = ratio;
            let _e1222 = ratio;
            cutoff = max(0f, (1f - (_e1221 * _e1222)));
            let _e1226 = cutoff;
            let _e1227 = cutoff;
            let _e1229 = d2_;
            attenuation = ((_e1226 * _e1227) / max(_e1229, 0.0001f));
            let _e1233 = lampMore[1u];
            if (_e1233 != 0f) {
                let _e1235 = d2_;
                let _e1238 = lampMore[1u];
                let _e1240 = attenuation;
                attenuation = (_e1240 * pow(max(_e1235, 0.0001f), _e1238));
            }
            let _e1242 = offset_14;
            param_311 = (_e1242 + 2i);
            let _e1244 = lightTexel_u0028_i1_u003b((&param_311));
            cone = _e1244;
            let _e1245 = offset_14;
            param_312 = (_e1245 + 3i);
            let _e1247 = lightTexel_u0028_i1_u003b((&param_312));
            settings_1 = _e1247;
            shadowSpread_1 = 1f;
            let _e1248 = spot_1;
            if _e1248 {
                let _e1249 = cone;
                let _e1251 = toward;
                angle = dot(_e1249.xyz, -(_e1251));
                let _e1254 = angle;
                let _e1256 = cone[3u];
                if (_e1254 <= _e1256) {
                    continue;
                }
                let _e1259 = settings_1[0u];
                let _e1261 = cone[3u];
                if (_e1259 > _e1261) {
                    let _e1264 = cone[3u];
                    let _e1266 = settings_1[0u];
                    let _e1267 = angle;
                    let _e1269 = attenuation;
                    attenuation = (_e1269 * smoothstep(_e1264, _e1266, _e1267));
                }
                let _e1272 = cone[3u];
                let _e1274 = cone[3u];
                let _e1280 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1272 * _e1274)))) / max(0.001f, _e1280));
                let _e1283 = shadowSpread_1;
                if (_e1283 > 1f) {
                    let _e1285 = shadowSpread_1;
                    let _e1286 = angle;
                    shadowSpread_1 = max(1f, (_e1285 * _e1286));
                }
            }
            seen_1 = 1f;
            let _e1290 = settings_1[1u];
            if (_e1290 > 0.5f) {
                let _e1292 = d2_;
                let _e1295 = settings_1[1u];
                param_313 = _e1295;
                let _e1296 = spot_1;
                param_314 = _e1296;
                let _e1297 = source;
                param_315 = _e1297.xyz;
                let _e1299 = toward;
                param_316 = _e1299;
                param_317 = sqrt(_e1292);
                let _e1300 = shadowSpread_1;
                param_318 = _e1300;
                let _e1301 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_313), (&param_314), (&param_315), (&param_316), (&param_317), (&param_318));
                seen_1 = _e1301;
            }
            let _e1303 = lampMore[3u];
            if (_e1303 > 0.5f) {
                let _e1306 = lampMore[3u];
                let _e1309 = world_1;
                let _e1310 = smokeBall;
                let _e1314 = smokeBall[3u];
                let _e1315 = toward;
                let _e1318 = source;
                let _e1321 = i_8;
                param_319 = _e1321;
                param_320 = (i32(_e1306) - 1i);
                param_321 = (((_e1309 + _e1310.xyz) + (_e1315 * _e1314)) - _e1318.xyz);
                let _e1322 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_319), (&param_320), (&param_321));
                let _e1323 = seen_1;
                seen_1 = (_e1323 * _e1322);
            }
            let _e1325 = seen_1;
            let _e1326 = attenuation;
            attenuation = (_e1326 * _e1325);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1328 = isArea;
            if _e1328 {
                let _e1329 = cone;
                let _e1331 = toward;
                if (dot(_e1329.xyz, _e1331) >= 0f) {
                    continue;
                }
                let _e1334 = delta_1;
                param_322 = _e1334;
                let _e1335 = areaSide_2;
                param_323 = _e1335.xyz;
                let _e1337 = areaRise_2;
                param_324 = _e1337.xyz;
                let _e1339 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324));
                areaArriving = _e1339;
                let _e1340 = areaArriving;
                solidAngle_1 = length(_e1340);
                let _e1342 = solidAngle_1;
                if (_e1342 <= 0.000000001f) {
                    continue;
                }
                let _e1344 = areaArriving;
                let _e1345 = solidAngle_1;
                toward = (_e1344 / vec3(_e1345));
                let _e1348 = d2_;
                let _e1350 = solidAngle_1;
                let _e1353 = lampMore[2u];
                let _e1355 = attenuation;
                attenuation = (_e1355 * ((max(_e1348, 0.0001f) * _e1350) / _e1353));
                let _e1357 = n_20;
                let _e1358 = toward;
                areaUpright = dot(_e1357, _e1358);
                let _e1360 = litThrough;
                if !(_e1360) {
                    let _e1362 = solidAngle_1;
                    let _e1364 = areaUpright;
                    param_325 = _e1364;
                    param_326 = (_e1362 / 3.1415927f);
                    let _e1365 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_325), (&param_326));
                    areaRisen = _e1365;
                    let _e1366 = shadedBase;
                    param_327 = _e1366;
                    let _e1367 = metallic_5;
                    param_328 = _e1367;
                    let _e1368 = roughness_9;
                    param_329 = _e1368;
                    let _e1370 = settings_1[3u];
                    param_330 = _e1370;
                    let _e1371 = n_20;
                    param_331 = _e1371;
                    let _e1372 = v_12;
                    param_332 = _e1372;
                    let _e1373 = delta_1;
                    param_333 = _e1373;
                    let _e1374 = areaSide_2;
                    param_334 = _e1374.xyz;
                    let _e1376 = areaRise_2;
                    param_335 = _e1376.xyz;
                    let _e1378 = cone;
                    param_336 = _e1378.xyz;
                    let _e1380 = solidAngle_1;
                    param_337 = _e1380;
                    let _e1381 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337));
                    lampHighlight = _e1381;
                    let _e1382 = toward;
                    let _e1383 = n_20;
                    let _e1384 = areaUpright;
                    areaLeaning = (_e1382 - (_e1383 * _e1384));
                    let _e1387 = areaLeaning;
                    areaTilt = length(_e1387);
                    let _e1389 = areaTilt;
                    if (_e1389 > 0.00001f) {
                        let _e1391 = n_20;
                        let _e1392 = areaRisen;
                        let _e1394 = areaLeaning;
                        let _e1395 = areaRisen;
                        let _e1396 = areaRisen;
                        let _e1401 = areaTilt;
                        toward = ((_e1391 * _e1392) + (_e1394 * (sqrt(max(0f, (1f - (_e1395 * _e1396)))) / _e1401)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1406 = isStrand;
            if _e1406 {
                let _e1407 = shadedBase;
                param_338 = _e1407;
                let _e1408 = roughness_9;
                param_339 = _e1408;
                let _e1410 = settings_1[3u];
                param_340 = _e1410;
                let _e1411 = strand;
                param_341 = _e1411;
                let _e1412 = v_12;
                param_342 = _e1412;
                let _e1413 = toward;
                param_343 = _e1413;
                let _e1414 = seen_1;
                param_344 = _e1414;
                let _e1415 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344));
                reflected = _e1415;
            } else {
                let _e1416 = isSoft;
                if _e1416 {
                    let _e1417 = shadedBase;
                    param_345 = _e1417;
                    let _e1418 = roughness_9;
                    param_346 = _e1418;
                    let _e1420 = settings_1[3u];
                    param_347 = _e1420;
                    let _e1421 = scatter_2;
                    param_348 = _e1421;
                    let _e1422 = n_20;
                    param_349 = _e1422;
                    let _e1423 = smoothNormal_1;
                    param_350 = _e1423;
                    let _e1424 = v_12;
                    param_351 = _e1424;
                    let _e1425 = toward;
                    param_352 = _e1425;
                    let _e1426 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352));
                    let _e1427 = seen_1;
                    param_353 = _e1427;
                    let _e1428 = scatter_2;
                    param_354 = _e1428;
                    let _e1429 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_353), (&param_354));
                    let _e1430 = seen_1;
                    reflected = (_e1426 * (_e1429 / vec3(max(_e1430, 0.00001f))));
                } else {
                    let _e1435 = shadedBase;
                    param_355 = _e1435;
                    let _e1436 = metallic_5;
                    param_356 = _e1436;
                    let _e1437 = roughness_9;
                    param_357 = _e1437;
                    let _e1439 = settings_1[3u];
                    param_358 = _e1439;
                    let _e1440 = n_20;
                    param_359 = _e1440;
                    let _e1441 = v_12;
                    param_360 = _e1441;
                    let _e1442 = toward;
                    param_361 = _e1442;
                    let _e1443 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361));
                    reflected = _e1443;
                }
            }
            let _e1444 = lampHighlight;
            let _e1445 = reflected;
            reflected = (_e1445 + _e1444);
            let _e1447 = translucent;
            if _e1447 {
                let _e1448 = farBase;
                let _e1449 = n_20;
                let _e1450 = toward;
                let _e1456 = reflected;
                reflected = (_e1456 + (_e1448 * (0.96f * max(-(dot(_e1449, _e1450)), 0f))));
            }
            let _e1458 = reflected;
            let _e1459 = intensity_1;
            let _e1462 = attenuation;
            let _e1465 = direct_1;
            direct_1 = (_e1465 + ((_e1458 * _e1459.xyz) * (_e1462 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1467 = k_4;
            k_4 = (_e1467 + 1i);
        }
    }
    let _e1469 = isStrand;
    if _e1469 {
        let _e1470 = roughness_9;
        local_57 = max(_e1470, 0.8f);
    } else {
        let _e1472 = roughness_9;
        local_57 = _e1472;
    }
    let _e1473 = shadedBase;
    param_362 = _e1473;
    let _e1474 = metallic_5;
    param_363 = _e1474;
    let _e1475 = local_57;
    param_364 = _e1475;
    let _e1476 = ao_3;
    param_365 = _e1476;
    let _e1477 = n_20;
    param_366 = _e1477;
    let _e1478 = v_12;
    param_367 = _e1478;
    let _e1479 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368));
    let _e1480 = param_368;
    reflection_2 = _e1480;
    ambient_1 = _e1479;
    let _e1481 = translucent;
    if _e1481 {
        let _e1482 = n_20;
        let _e1484 = farBase;
        param_369 = _e1484;
        param_370 = 0f;
        param_371 = 1f;
        let _e1485 = ao_3;
        param_372 = _e1485;
        param_373 = -(_e1482);
        let _e1486 = v_12;
        param_374 = _e1486;
        let _e1487 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
        let _e1488 = param_375;
        mirrored = _e1488;
        behind_1 = _e1487;
        let _e1489 = behind_1;
        let _e1490 = mirrored;
        let _e1492 = ambient_1;
        ambient_1 = (_e1492 + (_e1489 - _e1490));
    }
    let _e1494 = shadedBase;
    param_376 = _e1494;
    let _e1495 = metallic_5;
    param_377 = _e1495;
    let _e1496 = ao_3;
    param_378 = _e1496;
    let _e1497 = n_20;
    param_379 = _e1497;
    let _e1498 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379));
    flash_1 = _e1498;
    let _e1499 = debugView_u0028_();
    view_1 = _e1499;
    let _e1500 = view_1;
    if (_e1500 != 0i) {
        let _e1502 = direct_1;
        let _e1503 = flash_1;
        let _e1507 = unnamed.sun[3u];
        let _e1509 = ambient_1;
        let _e1510 = reflection_2;
        let _e1514 = unnamed.sun[3u];
        let _e1516 = reflection_2;
        let _e1519 = unnamed.sun[3u];
        let _e1521 = view_1;
        param_380 = _e1521;
        let _e1522 = base_8;
        param_381 = _e1522.xyz;
        let _e1524 = n_20;
        param_382 = _e1524;
        let _e1525 = roughness_9;
        param_383 = _e1525;
        param_384 = ((_e1502 + _e1503) * _e1507);
        param_385 = ((_e1509 - _e1510) * _e1514);
        param_386 = (_e1516 * _e1519);
        let _e1526 = shadow_3;
        param_387 = _e1526;
        let _e1527 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387));
        return _e1527;
    }
    let _e1528 = flash_1;
    let _e1529 = ambient_1;
    ambient_1 = (_e1529 + _e1528);
    let _e1531 = direct_1;
    let _e1532 = ambient_1;
    let _e1534 = emission;
    param_388 = ((_e1531 + _e1532) + _e1534);
    let _e1536 = applyHaze_u0028_vf3_u003b((&param_388));
    let _e1539 = unnamed.sun[3u];
    radiance = (_e1536 * _e1539);
    let _e1542 = surfaceMode[1u];
    if (_e1542 > 0.5f) {
        let _e1544 = radiance;
        let _e1547 = clamp(_e1544, vec3(0f), vec3(65504f));
        let _e1549 = base_8[3u];
        return vec4<f32>(_e1547.x, _e1547.y, _e1547.z, _e1549);
    }
    let _e1554 = radiance;
    param_389 = _e1554;
    let _e1555 = linearToSrgb_u0028_vf3_u003b((&param_389));
    let _e1557 = base_8[3u];
    return vec4<f32>(_e1555.x, _e1555.y, _e1555.z, _e1557);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_9: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_58: vec4<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: vec3<f32>;
    var param_393: vec2<f32>;
    var local_59: vec4<f32>;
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
    var local_60: f32;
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
    var phi_9475_: bool;
    var phi_9872_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e491 = gl_FragCoord_1;
    let _e494 = unnamed.pixelToNdc;
    let _e498 = unnamed.pixelToNdc;
    let _e500 = ((_e491.xy * _e494.xy) + _e498.zw);
    let _e503 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e500.x, _e500.y, 1f, _e503);
    let _e508 = unnamed.drawMaterial;
    surfaceMode = _e508;
    let _e510 = unnamed.drawFactors;
    metalRoughOcclusion = _e510;
    let _e512 = unnamed.drawRegion;
    mapRegion = _e512;
    let _e514 = surfaceMode[0u];
    kind = _e514;
    let _e515 = kind;
    if (_e515 == 8f) {
        let _e517 = physicalColor_u0028_();
        pixel = _e517;
        let _e518 = debugView_u0028_();
        if (_e518 == 0i) {
            let _e520 = softEdge_u0028_();
            let _e522 = pixel[3u];
            pixel[3u] = (_e522 * _e520);
        }
        return;
    }
    let _e525 = world_1;
    let _e527 = unnamed.camera;
    path_1 = (_e525 - _e527.xyz);
    let _e530 = path_1;
    dist_1 = max(0.001f, length(_e530));
    let _e533 = path_1;
    let _e534 = dist_1;
    ray_2 = (_e533 / vec3(_e534));
    let _e537 = ray_2;
    let _e539 = unnamed.sun;
    light_9 = max(0f, dot(_e537, _e539.xyz));
    let _e543 = screenPosition;
    let _e546 = screenPosition[2u];
    ndc_8 = (_e543.xy / vec2(_e546));
    let _e549 = debugView_u0028_();
    view_2 = _e549;
    let _e550 = kind;
    if (_e550 == 7f) {
        let _e552 = view_2;
        if (_e552 == 0i) {
            let _e554 = ray_2;
            param_390 = _e554;
            let _e555 = light_9;
            param_391 = _e555;
            let _e556 = sky_u0028_vf3_u003b_f1_u003b((&param_390), (&param_391));
            param_392 = _e556;
            let _e557 = ndc_8;
            param_393 = _e557;
            let _e558 = grade_u0028_vf3_u003b_vf2_u003b((&param_392), (&param_393));
            local_58 = vec4<f32>(_e558.x, _e558.y, _e558.z, 1f);
        } else {
            let _e563 = view_2;
            let _e564 = (_e563 == 5i);
            phi_9475_ = _e564;
            if !(_e564) {
                let _e566 = view_2;
                let _e568 = view_2;
                phi_9475_ = ((_e566 > 9i) && (_e568 != 12i));
            }
            let _e572 = phi_9475_;
            if _e572 {
                let _e573 = view_2;
                param_394 = _e573;
                param_395 = vec3<f32>(0f, 0f, 0f);
                param_396 = vec3<f32>(0f, 0f, 0f);
                param_397 = 1f;
                param_398 = vec3<f32>(0f, 0f, 0f);
                param_399 = vec3<f32>(0f, 0f, 0f);
                param_400 = vec3<f32>(0f, 0f, 0f);
                param_401 = 1f;
                let _e574 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399), (&param_400), (&param_401));
                local_59 = _e574;
            } else {
                local_59 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e575 = local_59;
            local_58 = _e575;
        }
        let _e576 = local_58;
        pixel = _e576;
        return;
    }
    let _e577 = albedo_1;
    let _e578 = coord_1;
    let _e579 = textureSample(atlasTexture, atlasSampler, _e578);
    base_9 = (_e577 * _e579);
    let _e581 = surfaceNormal_1;
    n_21 = normalize(_e581);
    let _e584 = unnamed.sun;
    let _e586 = ray_2;
    h_8 = normalize((_e584.xyz - _e586));
    let _e589 = base_9;
    rgb = _e589.xyz;
    let _e591 = world_1;
    let _e592 = dpdx(_e591);
    let _e593 = world_1;
    let _e594 = dpdy(_e593);
    let _e596 = gl_FragCoord_1[2u];
    let _e597 = dpdx(_e596);
    let _e599 = gl_FragCoord_1[2u];
    let _e600 = dpdy(_e599);
    let _e602 = n_21;
    param_402 = _e602;
    param_403 = _e592;
    param_404 = _e594;
    param_405 = vec2<f32>(_e597, _e600);
    param_406 = 0f;
    let _e603 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_402), (&param_403), (&param_404), (&param_405), (&param_406));
    shadow_4 = _e603;
    let _e604 = n_21;
    let _e606 = unnamed.sun;
    daylight = max(0f, dot(_e604, _e606.xyz));
    let _e610 = view_2;
    if (_e610 != 0i) {
        let _e613 = n_21[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e613))));
        let _e618 = rgb;
        param_407 = _e618;
        let _e619 = srgbToLinear_u0028_vf3_u003b((&param_407));
        let _e620 = rgb;
        let _e622 = daylight;
        let _e624 = shadow_4;
        param_408 = clamp((((_e620 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e622) * _e624), vec3(0f), vec3(1f));
        let _e629 = srgbToLinear_u0028_vf3_u003b((&param_408));
        let _e630 = rgb;
        let _e631 = skyTerm;
        param_409 = clamp((_e630 * _e631), vec3(0f), vec3(1f));
        let _e636 = srgbToLinear_u0028_vf3_u003b((&param_409));
        let _e637 = view_2;
        param_410 = _e637;
        param_411 = _e619;
        let _e638 = n_21;
        param_412 = _e638;
        param_413 = 1f;
        param_414 = _e629;
        param_415 = _e636;
        param_416 = vec3<f32>(0f, 0f, 0f);
        let _e639 = shadow_4;
        param_417 = _e639;
        let _e640 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416), (&param_417));
        pixel = _e640;
        return;
    }
    let _e643 = unnamed.camera[3u];
    time_1 = _e643;
    let _e644 = world_1;
    let _e647 = world_1[1u];
    plane_13 = (_e644.xz + (vec2<f32>(0.371f, 1.033f) * _e647));
    let _e650 = plane_13;
    param_418 = floor((_e650 * 24f));
    let _e653 = hash21_u0028_vf2_u003b((&param_418));
    detail = (_e653 - 0.5f);
    let _e655 = plane_13;
    param_419 = (_e655 * 2.4f);
    let _e657 = noise2_u0028_vf2_u003b((&param_419));
    mottling = (_e657 - 0.5f);
    let _e659 = detail;
    let _e662 = mottling;
    local_60 = ((1f + (0.094f * _e659)) + (0.115f * _e662));
    let _e665 = world_1;
    let _e667 = unnamed.drawFlash;
    flashDist = length((_e665 - _e667.xyz));
    let _e673 = unnamed.drawFlash[3u];
    let _e674 = flashDist;
    let _e675 = flashDist;
    heat = (_e673 / (1f + ((_e674 * _e675) * 0.11f)));
    let _e680 = kind;
    if (_e680 == 2f) {
        let _e682 = world_1;
        p_16 = _e682.xz;
        let _e684 = p_16;
        let _e686 = time_1;
        let _e688 = time_1;
        param_420 = ((_e684 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e686 * 0.55f), (_e688 * 0.87f)));
        let _e692 = noise2_u0028_vf2_u003b((&param_420));
        wave_1 = _e692;
        let _e694 = p_16[1u];
        let _e697 = p_16[0u];
        let _e700 = time_1;
        swell = sin((((_e694 * 5f) + (_e697 * 2.1f)) + (_e700 * 2.4f)));
        let _e704 = swell;
        let _e706 = wave_1;
        let _e710 = wave_1;
        let _e713 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e704) + (0.14f * (_e706 - 0.5f))), 1f, ((0.21f * (_e710 - 0.5f)) + (0.038f * _e713))));
        let _e718 = ray_2;
        let _e719 = wn;
        r_4 = reflect(_e718, _e719);
        let _e721 = wn;
        let _e722 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e721, -(_e722)), 0f, 1f)), 3f)));
        let _e730 = r_4;
        let _e732 = unnamed.sun;
        glint = pow(max(dot(_e730, _e732.xyz), 0f), 138f);
        let _e737 = rgb;
        let _e738 = wave_1;
        let _e743 = unnamed.fog;
        let _e746 = r_4[1u];
        let _e751 = fresnel_1;
        c_11 = mix((_e737 * (0.63f + (_e738 * 0.17f))), mix(_e743.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e746 * 1.9f), 0f, 1f))), vec3(_e751));
        let _e754 = c_11;
        let _e755 = shadow_4;
        let _e759 = glint;
        let _e761 = light_9;
        let _e766 = shadow_4;
        c_11 = ((_e754 * (0.55f + (0.45f * _e755))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e759 * 2.1f) + (0.22f * pow(_e761, 9f)))) * _e766));
    } else {
        let _e769 = kind;
        if (_e769 == 3f) {
            let _e771 = rgb;
            c_11 = ((_e771 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e774 = kind;
            if (_e774 == 5f) {
                let _e776 = rgb;
                let _e777 = shadow_4;
                let _e781 = heat;
                c_11 = ((_e776 * (0.76f + (0.24f * _e777))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e781) * 0.93f));
            } else {
                let _e785 = kind;
                if (_e785 == 6f) {
                    let _e787 = plane_13;
                    param_421 = (_e787 * vec2<f32>(3f, 29f));
                    let _e789 = noise2_u0028_vf2_u003b((&param_421));
                    let _e792 = local_60;
                    local_60 = (_e792 + (0.13f * (_e789 - 0.5f)));
                }
                let _e795 = n_21[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e795))));
                let _e801 = world_1[1u];
                let _e805 = ambient_2;
                ambient_2 = (_e805 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e801))));
                let _e807 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e807);
                let _e809 = kind;
                if (_e809 == 1f) {
                    let _e811 = light_9;
                    let _e814 = direct_2;
                    direct_2 = (_e814 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e811, 3.5f)));
                    let _e816 = ambient_2;
                    ambient_2 = (_e816 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e818 = ray_2;
                let _e820 = n_21;
                let _e824 = dist_1;
                let _e828 = ambient_2;
                ambient_2 = (_e828 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e818), _e820), 0f)) * (1f - smoothstep(1f, 8f, _e824))));
                let _e830 = rgb;
                let _e831 = ambient_2;
                let _e832 = shadow_4;
                let _e833 = direct_2;
                let _e837 = local_60;
                c_11 = ((_e830 * (_e831 + (_e833 * _e832))) * _e837);
                let _e839 = kind;
                let _e840 = (_e839 == 4f);
                phi_9872_ = _e840;
                if _e840 {
                    let _e842 = n_21[1u];
                    phi_9872_ = (_e842 > 0.8f);
                }
                let _e845 = phi_9872_;
                if _e845 {
                    let _e846 = world_1;
                    param_422 = (_e846.xz * 0.54f);
                    let _e849 = noise2_u0028_vf2_u003b((&param_422));
                    let _e850 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e849 + (_e850 * 0.16f)));
                    let _e854 = n_21;
                    let _e855 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e854, _e855)))), 3f);
                    let _e861 = wet_1;
                    let _e864 = c_11;
                    c_11 = (_e864 * (1f - (0.23f * _e861)));
                    let _e866 = wet_1;
                    let _e868 = sheen;
                    let _e870 = detail;
                    let _e874 = c_11;
                    c_11 = (_e874 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e866) * _e868) * (0.75f + (_e870 * 0.32f))));
                    let _e876 = shadow_4;
                    let _e878 = n_21;
                    let _e879 = h_8;
                    let _e881 = mottling;
                    let _e887 = wet_1;
                    let _e891 = c_11;
                    c_11 = (_e891 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e876) * pow(max((dot(_e878, _e879) + (0.022f * _e881)), 0f), 74f)) * (0.1f + (0.64f * _e887))));
                }
                let _e893 = heat;
                let _e894 = rgb;
                let _e898 = c_11;
                c_11 = (_e898 + (((_e894 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e893) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e900 = shadow_4;
                let _e902 = ray_2;
                let _e903 = n_21;
                let _e910 = light_9;
                let _e912 = c_11;
                c_11 = (_e912 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e900) * pow(max((1f - abs(dot(_e902, _e903))), 0f), 3f)) * _e910));
            }
        }
    }
    let _e916 = unnamed.fog[3u];
    let _e918 = dist_1;
    let _e923 = world_1[1u];
    air_1 = (1f - exp(((-(_e916) * max(0f, (_e918 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e923 * 0.05f)), 0f, 1f))))));
    let _e932 = light_9;
    param_423 = _e932;
    let _e933 = hazeColor_u0028_f1_u003b((&param_423));
    airColor_1 = _e933;
    let _e934 = c_11;
    let _e935 = airColor_1;
    let _e936 = air_1;
    c_11 = mix(_e934, _e935, vec3(_e936));
    let _e939 = light_9;
    param_424 = _e939;
    let _e940 = hazeGlow_u0028_f1_u003b((&param_424));
    let _e941 = air_1;
    let _e944 = c_11;
    c_11 = (_e944 + (_e940 * (_e941 + 0.055f)));
    let _e946 = c_11;
    param_425 = _e946;
    let _e947 = ndc_8;
    param_426 = _e947;
    let _e948 = grade_u0028_vf3_u003b_vf2_u003b((&param_425), (&param_426));
    let _e950 = base_9[3u];
    let _e951 = softEdge_u0028_();
    pixel = vec4<f32>(_e948.x, _e948.y, _e948.z, (_e950 * _e951));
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
