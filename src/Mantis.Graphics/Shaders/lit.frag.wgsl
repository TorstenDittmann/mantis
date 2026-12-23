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
    let _e408 = unnamed_1.hazeColors[1i];
    let _e410 = (*light);
    let _e413 = (*light);
    return (_e408.xyz * ((0.42f * pow(_e410, 38f)) + (0.29f * pow(_e413, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e409 = unnamed.sun;
    let _e412 = unnamed.sun;
    if (dot(_e409.xyz, _e412.xyz) > 0.00000000000000000001f) {
        let _e416 = (*light_1);
        local = (0.74f * (1f - pow(_e416, 4f)));
    } else {
        local = 0f;
    }
    let _e420 = local;
    away = _e420;
    let _e422 = unnamed.fog;
    let _e426 = unnamed_1.hazeColors[0i];
    let _e428 = away;
    return mix(_e422.xyz, _e426.xyz, vec3(_e428));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e407 = (*p);
    a = fract((_e407.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e411 = a;
    let _e412 = a;
    let _e417 = a;
    a = (_e417 + vec3(dot(_e411, (_e412.yzx + vec3(33.33f)))));
    let _e421 = a[0u];
    let _e423 = a[1u];
    let _e426 = a[2u];
    return fract(((_e421 + _e423) * _e426));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e412 = (*p_1);
    q = floor(_e412);
    let _e414 = (*p_1);
    f = fract(_e414);
    let _e416 = f;
    let _e417 = f;
    let _e419 = f;
    f = ((_e416 * _e417) * (vec2(3f) - (_e419 * 2f)));
    let _e424 = q;
    param = _e424;
    let _e425 = hash21_u0028_vf2_u003b((&param));
    let _e426 = q;
    param_1 = (_e426 + vec2<f32>(1f, 0f));
    let _e428 = hash21_u0028_vf2_u003b((&param_1));
    let _e430 = f[0u];
    let _e432 = q;
    param_2 = (_e432 + vec2<f32>(0f, 1f));
    let _e434 = hash21_u0028_vf2_u003b((&param_2));
    let _e435 = q;
    param_3 = (_e435 + vec2<f32>(1f, 1f));
    let _e437 = hash21_u0028_vf2_u003b((&param_3));
    let _e439 = f[0u];
    let _e442 = f[1u];
    return mix(mix(_e425, _e428, _e430), mix(_e434, _e437, _e439), _e442);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e406 = (*c);
    let _e412 = (*c);
    let _e415 = (*c);
    return select(pow(((_e406 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e412 / vec3(12.92f)), (_e415 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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

    let _e438 = unnamed_1.cascadeSettings[2u];
    reach = _e438;
    let _e439 = reach;
    let _e441 = (NO_CONTACT_SHADOWS || (_e439 <= 0f));
    phi_1660_ = _e441;
    if !(_e441) {
        let _e443 = (*n);
        let _e444 = (*l);
        phi_1660_ = (dot(_e443, _e444) <= 0f);
    }
    let _e448 = phi_1660_;
    if _e448 {
        return 1f;
    }
    let _e449 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e449));
    let _e453 = unnamed_1.cameraViewProjection;
    let _e454 = (*p_2);
    origin = (_e453 * vec4<f32>(_e454.x, _e454.y, _e454.z, 1f));
    let _e461 = unnamed_1.cameraViewProjection;
    let _e462 = (*l);
    let _e463 = reach;
    let _e464 = (_e462 * _e463);
    delta = (_e461 * vec4<f32>(_e464.x, _e464.y, _e464.z, 0f));
    let _e470 = origin;
    let _e471 = delta;
    end = (_e470 + _e471);
    let _e474 = origin[3u];
    let _e475 = (_e474 <= 0f);
    phi_1706_ = _e475;
    if !(_e475) {
        let _e478 = end[3u];
        phi_1706_ = (_e478 <= 0f);
    }
    let _e481 = phi_1706_;
    if _e481 {
        return 1f;
    }
    let _e482 = origin;
    let _e485 = origin[3u];
    screen = (_e482.xy / vec2(_e485));
    let _e488 = end;
    let _e491 = end[3u];
    let _e494 = screen;
    let _e496 = size;
    pixels = length((((_e488.xy / vec2(_e491)) - _e494) * (_e496 * 0.5f)));
    let _e500 = pixels;
    if (_e500 <= 1f) {
        return 1f;
    }
    let _e502 = pixels;
    weight = smoothstep(1f, 4f, _e502);
    let _e504 = (*dpdx_);
    let _e505 = (*dpdy_);
    plane = cross(_e504, _e505);
    let _e507 = plane;
    let _e508 = plane;
    area = dot(_e507, _e508);
    let _e510 = area;
    if (_e510 > 0.00000000000000000001f) {
        let _e512 = plane;
        let _e513 = area;
        local_1 = (_e512 * inverseSqrt(_e513));
    } else {
        let _e516 = (*n);
        local_1 = _e516;
    }
    let _e517 = local_1;
    plane = _e517;
    let _e518 = plane;
    let _e519 = (*l);
    if (dot(_e518, _e519) < 0f) {
        let _e522 = plane;
        plane = -(_e522);
    }
    let _e524 = reach;
    let _e526 = (*dpdx_);
    let _e528 = (*dpdy_);
    clearance = max((0.01f * _e524), (0.1f * min(length(_e526), length(_e528))));
    let _e533 = origin;
    let _e535 = unnamed_1.cameraViewProjection;
    let _e536 = plane;
    let _e537 = reach;
    let _e539 = (_e536 * (0.02f * _e537));
    start = (_e533 + (_e535 * vec4<f32>(_e539.x, _e539.y, _e539.z, 0f)));
    k = 1i;
    loop {
        let _e546 = k;
        if (_e546 <= 8i) {
            let _e548 = k;
            t = (f32(_e548) / 8f);
            let _e551 = start;
            let _e552 = delta;
            let _e553 = t;
            clip = (_e551 + (_e552 * _e553));
            let _e557 = clip[3u];
            if (_e557 <= 0f) {
                break;
            }
            let _e559 = clip;
            let _e562 = clip[3u];
            ndc = (_e559.xyz / vec3(_e562));
            let _e565 = ndc;
            let _e569 = any((abs(_e565.xy) > vec2<f32>(1f, 1f)));
            phi_1838_ = _e569;
            if !(_e569) {
                let _e572 = ndc[2u];
                phi_1838_ = (_e572 < 0f);
            }
            let _e575 = phi_1838_;
            phi_1845_ = _e575;
            if !(_e575) {
                let _e578 = ndc[2u];
                phi_1845_ = (_e578 > 1f);
            }
            let _e581 = phi_1845_;
            if _e581 {
                break;
            }
            let _e582 = ndc;
            let _e587 = size;
            let _e589 = size;
            let _e596 = size;
            uv = ((floor(clamp((((_e582.xy * 0.5f) + vec2(0.5f)) * _e587), vec2<f32>(0f, 0f), (_e589 - vec2(1f)))) + vec2(0.5f)) / _e596);
            let _e598 = uv;
            center = ((_e598 * 2f) - vec2(1f));
            let _e603 = uv[1u];
            uv[1u] = (1f - _e603);
            let _e606 = uv;
            let _e607 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e606, 0f);
            d = _e607.x;
            let _e609 = d;
            let _e611 = ndc[2u];
            if (_e609 >= _e611) {
                continue;
            }
            let _e613 = uv;
            let _e614 = size;
            let _e616 = gl_FragCoord_1;
            offset = ((_e613 * _e614) - _e616.xy);
            let _e620 = gl_FragCoord_1[2u];
            let _e621 = (*depthSlope);
            let _e622 = offset;
            expected = (_e620 + dot(_e621, _e622));
            let _e625 = d;
            let _e626 = expected;
            let _e630 = offset[0u];
            let _e634 = offset[1u];
            if (abs((_e625 - _e626)) <= (0.0000004f * ((1f + abs(_e630)) + abs(_e634)))) {
                continue;
            }
            let _e640 = unnamed_1.cameraInverse;
            let _e641 = center;
            let _e642 = d;
            hit = (_e640 * vec4<f32>(_e641.x, _e641.y, _e642, 1f));
            let _e648 = hit[3u];
            let _e649 = hit;
            let _e652 = (_e649.xyz / vec3(_e648));
            hit[0u] = _e652.x;
            hit[1u] = _e652.y;
            hit[2u] = _e652.z;
            let _e659 = hit;
            let _e661 = (*p_2);
            let _e663 = plane;
            let _e665 = clearance;
            if (dot((_e659.xyz - _e661), _e663) <= _e665) {
                continue;
            }
            let _e667 = (*p_2);
            let _e668 = plane;
            let _e670 = (*l);
            let _e671 = t;
            let _e674 = reach;
            q_1 = (_e667 + (((_e668 * 0.02f) + (_e670 * _e671)) * _e674));
            let _e678 = unnamed.camera;
            let _e680 = q_1;
            let _e683 = unnamed.camera;
            let _e685 = hit;
            gap = (distance(_e678.xyz, _e680) - distance(_e683.xyz, _e685.xyz));
            let _e689 = gap;
            let _e690 = reach;
            let _e693 = gap;
            let _e694 = reach;
            if ((_e689 > (0.01f * _e690)) && (_e693 < _e694)) {
                let _e697 = k;
                let _e701 = weight;
                return mix(1f, (f32((_e697 - 1i)) / 8f), _e701);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e703 = k;
            k = (_e703 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e407 = (*gap_1);
    if (_e407 <= 0f) {
        local_2 = 1f;
    } else {
        let _e409 = (*gap_1);
        let _e411 = lightDepth;
        local_2 = exp((-(_e409) / max(_e411, 0.000001f)));
    }
    let _e415 = local_2;
    return _e415;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e405 = lightDepth;
    return (_e405 > 0f);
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

    let _e502 = (*i);
    let _e505 = unnamed_1.cascadeTexels[_e502];
    texel = _e505;
    let _e508 = unnamed_1.cascadeView[3u];
    count = _e508;
    let _e509 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e509).y);
    let _e515 = unnamed_1.cascadeSettings[1u];
    let _e516 = texel;
    let _e517 = size_1;
    let _e520 = size_1;
    radius = max((_e515 / (_e516 * _e517)), (1.5f / _e520));
    let _e523 = (*i);
    let _e526 = unnamed_1.cascadeMatrices[_e523];
    m = _e526;
    let _e527 = m;
    let _e528 = (*p_3);
    let _e529 = (*n_1);
    let _e530 = texel;
    let _e533 = (_e528 + (_e529 * (1.4f * _e530)));
    c_1 = (_e527 * vec4<f32>(_e533.x, _e533.y, _e533.z, 1f));
    let _e539 = m;
    let _e540 = (*dpdx_1);
    ex = (_e539 * vec4<f32>(_e540.x, _e540.y, _e540.z, 0f)).xyz;
    let _e547 = m;
    let _e548 = (*dpdy_1);
    ey = (_e547 * vec4<f32>(_e548.x, _e548.y, _e548.z, 0f)).xyz;
    let _e555 = ex;
    ux = (_e555.xy * 0.5f);
    let _e558 = ey;
    uy = (_e558.xy * 0.5f);
    let _e561 = c_1;
    uv_1 = ((_e561.xy * 0.5f) + vec2(0.5f));
    let _e567 = uv_1[1u];
    uv_1[1u] = (1f - _e567);
    let _e571 = ux[1u];
    ux[1u] = -(_e571);
    let _e575 = uy[1u];
    uy[1u] = -(_e575);
    let _e579 = ux[0u];
    let _e581 = uy[1u];
    let _e584 = ux[1u];
    let _e586 = uy[0u];
    det = ((_e579 * _e581) - (_e584 * _e586));
    let _e589 = det;
    if (abs(_e589) > 0.00000000000001f) {
        let _e593 = ex[2u];
        let _e595 = uy[1u];
        let _e598 = ey[2u];
        let _e600 = ux[1u];
        let _e604 = ey[2u];
        let _e606 = ux[0u];
        let _e609 = ex[2u];
        let _e611 = uy[0u];
        let _e615 = det;
        local_3 = (vec2<f32>(((_e593 * _e595) - (_e598 * _e600)), ((_e604 * _e606) - (_e609 * _e611))) / vec2(_e615));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e618 = local_3;
    slope = _e618;
    let _e619 = radius;
    let _e621 = texel;
    let _e623 = size_1;
    let _e625 = (*i);
    let _e628 = unnamed_1.cascadeDepths[_e625];
    limit = ((((4f * _e619) * _e621) * _e623) / _e628);
    let _e631 = c_1[2u];
    let _e632 = texel;
    let _e634 = (*i);
    let _e637 = unnamed_1.cascadeDepths[_e634];
    let _e640 = slope;
    let _e642 = size_1;
    let _e644 = limit;
    z = ((_e631 - ((0.6f * _e632) / _e637)) - min((length(_e640) / _e642), _e644));
    let _e647 = size_1;
    lo = vec2((0.5f / _e647));
    let _e650 = lo;
    hi = (vec2<f32>(1f, 1f) - _e650);
    v = 0f;
    let _e652 = entersSurface_u0028_();
    lightEnters = _e652;
    let _e653 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e653);
    let _e655 = uv_1;
    let _e656 = offset_1;
    let _e658 = lo;
    let _e659 = hi;
    q_2 = clamp((_e655 + _e656), _e658, _e659);
    let _e661 = z;
    let _e662 = slope;
    let _e663 = offset_1;
    let _e665 = limit;
    let _e667 = limit;
    plane_1 = (_e661 + clamp(dot(_e662, _e663), -(_e665), _e667));
    let _e670 = (*i);
    let _e673 = q_2[0u];
    let _e675 = count;
    let _e678 = q_2[1u];
    let _e680 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e670) + _e673) / _e675), _e678), 0f);
    d_1 = _e680.x;
    let _e682 = lightEnters;
    if _e682 {
        let _e683 = plane_1;
        let _e684 = d_1;
        let _e686 = (*i);
        let _e689 = unnamed_1.cascadeDepths[_e686];
        param_4 = ((_e683 - _e684) * _e689);
        let _e691 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e691;
    } else {
        let _e692 = plane_1;
        let _e693 = d_1;
        local_4 = step(_e692, _e693);
    }
    let _e695 = local_4;
    let _e696 = v;
    v = (_e696 + _e695);
    let _e698 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e698);
    let _e700 = uv_1;
    let _e701 = offset_2;
    let _e703 = lo;
    let _e704 = hi;
    q_3 = clamp((_e700 + _e701), _e703, _e704);
    let _e706 = z;
    let _e707 = slope;
    let _e708 = offset_2;
    let _e710 = limit;
    let _e712 = limit;
    plane_2 = (_e706 + clamp(dot(_e707, _e708), -(_e710), _e712));
    let _e715 = (*i);
    let _e718 = q_3[0u];
    let _e720 = count;
    let _e723 = q_3[1u];
    let _e725 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e715) + _e718) / _e720), _e723), 0f);
    d_2 = _e725.x;
    let _e727 = lightEnters;
    if _e727 {
        let _e728 = plane_2;
        let _e729 = d_2;
        let _e731 = (*i);
        let _e734 = unnamed_1.cascadeDepths[_e731];
        param_5 = ((_e728 - _e729) * _e734);
        let _e736 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e736;
    } else {
        let _e737 = plane_2;
        let _e738 = d_2;
        local_5 = step(_e737, _e738);
    }
    let _e740 = local_5;
    let _e741 = v;
    v = (_e741 + _e740);
    let _e743 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e743);
    let _e745 = uv_1;
    let _e746 = offset_3;
    let _e748 = lo;
    let _e749 = hi;
    q_4 = clamp((_e745 + _e746), _e748, _e749);
    let _e751 = z;
    let _e752 = slope;
    let _e753 = offset_3;
    let _e755 = limit;
    let _e757 = limit;
    plane_3 = (_e751 + clamp(dot(_e752, _e753), -(_e755), _e757));
    let _e760 = (*i);
    let _e763 = q_4[0u];
    let _e765 = count;
    let _e768 = q_4[1u];
    let _e770 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e760) + _e763) / _e765), _e768), 0f);
    d_3 = _e770.x;
    let _e772 = lightEnters;
    if _e772 {
        let _e773 = plane_3;
        let _e774 = d_3;
        let _e776 = (*i);
        let _e779 = unnamed_1.cascadeDepths[_e776];
        param_6 = ((_e773 - _e774) * _e779);
        let _e781 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e781;
    } else {
        let _e782 = plane_3;
        let _e783 = d_3;
        local_6 = step(_e782, _e783);
    }
    let _e785 = local_6;
    let _e786 = v;
    v = (_e786 + _e785);
    let _e788 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e788);
    let _e790 = uv_1;
    let _e791 = offset_4;
    let _e793 = lo;
    let _e794 = hi;
    q_5 = clamp((_e790 + _e791), _e793, _e794);
    let _e796 = z;
    let _e797 = slope;
    let _e798 = offset_4;
    let _e800 = limit;
    let _e802 = limit;
    plane_4 = (_e796 + clamp(dot(_e797, _e798), -(_e800), _e802));
    let _e805 = (*i);
    let _e808 = q_5[0u];
    let _e810 = count;
    let _e813 = q_5[1u];
    let _e815 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e805) + _e808) / _e810), _e813), 0f);
    d_4 = _e815.x;
    let _e817 = lightEnters;
    if _e817 {
        let _e818 = plane_4;
        let _e819 = d_4;
        let _e821 = (*i);
        let _e824 = unnamed_1.cascadeDepths[_e821];
        param_7 = ((_e818 - _e819) * _e824);
        let _e826 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e826;
    } else {
        let _e827 = plane_4;
        let _e828 = d_4;
        local_7 = step(_e827, _e828);
    }
    let _e830 = local_7;
    let _e831 = v;
    v = (_e831 + _e830);
    let _e833 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e833);
    let _e835 = uv_1;
    let _e836 = offset_5;
    let _e838 = lo;
    let _e839 = hi;
    q_6 = clamp((_e835 + _e836), _e838, _e839);
    let _e841 = z;
    let _e842 = slope;
    let _e843 = offset_5;
    let _e845 = limit;
    let _e847 = limit;
    plane_5 = (_e841 + clamp(dot(_e842, _e843), -(_e845), _e847));
    let _e850 = (*i);
    let _e853 = q_6[0u];
    let _e855 = count;
    let _e858 = q_6[1u];
    let _e860 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e850) + _e853) / _e855), _e858), 0f);
    d_5 = _e860.x;
    let _e862 = lightEnters;
    if _e862 {
        let _e863 = plane_5;
        let _e864 = d_5;
        let _e866 = (*i);
        let _e869 = unnamed_1.cascadeDepths[_e866];
        param_8 = ((_e863 - _e864) * _e869);
        let _e871 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e871;
    } else {
        let _e872 = plane_5;
        let _e873 = d_5;
        local_8 = step(_e872, _e873);
    }
    let _e875 = local_8;
    let _e876 = v;
    v = (_e876 + _e875);
    let _e878 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e878);
    let _e880 = uv_1;
    let _e881 = offset_6;
    let _e883 = lo;
    let _e884 = hi;
    q_7 = clamp((_e880 + _e881), _e883, _e884);
    let _e886 = z;
    let _e887 = slope;
    let _e888 = offset_6;
    let _e890 = limit;
    let _e892 = limit;
    plane_6 = (_e886 + clamp(dot(_e887, _e888), -(_e890), _e892));
    let _e895 = (*i);
    let _e898 = q_7[0u];
    let _e900 = count;
    let _e903 = q_7[1u];
    let _e905 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e895) + _e898) / _e900), _e903), 0f);
    d_6 = _e905.x;
    let _e907 = lightEnters;
    if _e907 {
        let _e908 = plane_6;
        let _e909 = d_6;
        let _e911 = (*i);
        let _e914 = unnamed_1.cascadeDepths[_e911];
        param_9 = ((_e908 - _e909) * _e914);
        let _e916 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e916;
    } else {
        let _e917 = plane_6;
        let _e918 = d_6;
        local_9 = step(_e917, _e918);
    }
    let _e920 = local_9;
    let _e921 = v;
    v = (_e921 + _e920);
    let _e923 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e923);
    let _e925 = uv_1;
    let _e926 = offset_7;
    let _e928 = lo;
    let _e929 = hi;
    q_8 = clamp((_e925 + _e926), _e928, _e929);
    let _e931 = z;
    let _e932 = slope;
    let _e933 = offset_7;
    let _e935 = limit;
    let _e937 = limit;
    plane_7 = (_e931 + clamp(dot(_e932, _e933), -(_e935), _e937));
    let _e940 = (*i);
    let _e943 = q_8[0u];
    let _e945 = count;
    let _e948 = q_8[1u];
    let _e950 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e940) + _e943) / _e945), _e948), 0f);
    d_7 = _e950.x;
    let _e952 = lightEnters;
    if _e952 {
        let _e953 = plane_7;
        let _e954 = d_7;
        let _e956 = (*i);
        let _e959 = unnamed_1.cascadeDepths[_e956];
        param_10 = ((_e953 - _e954) * _e959);
        let _e961 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e961;
    } else {
        let _e962 = plane_7;
        let _e963 = d_7;
        local_10 = step(_e962, _e963);
    }
    let _e965 = local_10;
    let _e966 = v;
    v = (_e966 + _e965);
    let _e968 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e968);
    let _e970 = uv_1;
    let _e971 = offset_8;
    let _e973 = lo;
    let _e974 = hi;
    q_9 = clamp((_e970 + _e971), _e973, _e974);
    let _e976 = z;
    let _e977 = slope;
    let _e978 = offset_8;
    let _e980 = limit;
    let _e982 = limit;
    plane_8 = (_e976 + clamp(dot(_e977, _e978), -(_e980), _e982));
    let _e985 = (*i);
    let _e988 = q_9[0u];
    let _e990 = count;
    let _e993 = q_9[1u];
    let _e995 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e985) + _e988) / _e990), _e993), 0f);
    d_8 = _e995.x;
    let _e997 = lightEnters;
    if _e997 {
        let _e998 = plane_8;
        let _e999 = d_8;
        let _e1001 = (*i);
        let _e1004 = unnamed_1.cascadeDepths[_e1001];
        param_11 = ((_e998 - _e999) * _e1004);
        let _e1006 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1006;
    } else {
        let _e1007 = plane_8;
        let _e1008 = d_8;
        local_11 = step(_e1007, _e1008);
    }
    let _e1010 = local_11;
    let _e1011 = v;
    v = (_e1011 + _e1010);
    let _e1013 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1013);
    let _e1015 = uv_1;
    let _e1016 = offset_9;
    let _e1018 = lo;
    let _e1019 = hi;
    q_10 = clamp((_e1015 + _e1016), _e1018, _e1019);
    let _e1021 = z;
    let _e1022 = slope;
    let _e1023 = offset_9;
    let _e1025 = limit;
    let _e1027 = limit;
    plane_9 = (_e1021 + clamp(dot(_e1022, _e1023), -(_e1025), _e1027));
    let _e1030 = (*i);
    let _e1033 = q_10[0u];
    let _e1035 = count;
    let _e1038 = q_10[1u];
    let _e1040 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1030) + _e1033) / _e1035), _e1038), 0f);
    d_9 = _e1040.x;
    let _e1042 = lightEnters;
    if _e1042 {
        let _e1043 = plane_9;
        let _e1044 = d_9;
        let _e1046 = (*i);
        let _e1049 = unnamed_1.cascadeDepths[_e1046];
        param_12 = ((_e1043 - _e1044) * _e1049);
        let _e1051 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1051;
    } else {
        let _e1052 = plane_9;
        let _e1053 = d_9;
        local_12 = step(_e1052, _e1053);
    }
    let _e1055 = local_12;
    let _e1056 = v;
    v = (_e1056 + _e1055);
    let _e1058 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1058);
    let _e1060 = uv_1;
    let _e1061 = offset_10;
    let _e1063 = lo;
    let _e1064 = hi;
    q_11 = clamp((_e1060 + _e1061), _e1063, _e1064);
    let _e1066 = z;
    let _e1067 = slope;
    let _e1068 = offset_10;
    let _e1070 = limit;
    let _e1072 = limit;
    plane_10 = (_e1066 + clamp(dot(_e1067, _e1068), -(_e1070), _e1072));
    let _e1075 = (*i);
    let _e1078 = q_11[0u];
    let _e1080 = count;
    let _e1083 = q_11[1u];
    let _e1085 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1075) + _e1078) / _e1080), _e1083), 0f);
    d_10 = _e1085.x;
    let _e1087 = lightEnters;
    if _e1087 {
        let _e1088 = plane_10;
        let _e1089 = d_10;
        let _e1091 = (*i);
        let _e1094 = unnamed_1.cascadeDepths[_e1091];
        param_13 = ((_e1088 - _e1089) * _e1094);
        let _e1096 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1096;
    } else {
        let _e1097 = plane_10;
        let _e1098 = d_10;
        local_13 = step(_e1097, _e1098);
    }
    let _e1100 = local_13;
    let _e1101 = v;
    v = (_e1101 + _e1100);
    let _e1103 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1103);
    let _e1105 = uv_1;
    let _e1106 = offset_11;
    let _e1108 = lo;
    let _e1109 = hi;
    q_12 = clamp((_e1105 + _e1106), _e1108, _e1109);
    let _e1111 = z;
    let _e1112 = slope;
    let _e1113 = offset_11;
    let _e1115 = limit;
    let _e1117 = limit;
    plane_11 = (_e1111 + clamp(dot(_e1112, _e1113), -(_e1115), _e1117));
    let _e1120 = (*i);
    let _e1123 = q_12[0u];
    let _e1125 = count;
    let _e1128 = q_12[1u];
    let _e1130 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1120) + _e1123) / _e1125), _e1128), 0f);
    d_11 = _e1130.x;
    let _e1132 = lightEnters;
    if _e1132 {
        let _e1133 = plane_11;
        let _e1134 = d_11;
        let _e1136 = (*i);
        let _e1139 = unnamed_1.cascadeDepths[_e1136];
        param_14 = ((_e1133 - _e1134) * _e1139);
        let _e1141 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1141;
    } else {
        let _e1142 = plane_11;
        let _e1143 = d_11;
        local_14 = step(_e1142, _e1143);
    }
    let _e1145 = local_14;
    let _e1146 = v;
    v = (_e1146 + _e1145);
    let _e1148 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1148);
    let _e1150 = uv_1;
    let _e1151 = offset_12;
    let _e1153 = lo;
    let _e1154 = hi;
    q_13 = clamp((_e1150 + _e1151), _e1153, _e1154);
    let _e1156 = z;
    let _e1157 = slope;
    let _e1158 = offset_12;
    let _e1160 = limit;
    let _e1162 = limit;
    plane_12 = (_e1156 + clamp(dot(_e1157, _e1158), -(_e1160), _e1162));
    let _e1165 = (*i);
    let _e1168 = q_13[0u];
    let _e1170 = count;
    let _e1173 = q_13[1u];
    let _e1175 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1165) + _e1168) / _e1170), _e1173), 0f);
    d_12 = _e1175.x;
    let _e1177 = lightEnters;
    if _e1177 {
        let _e1178 = plane_12;
        let _e1179 = d_12;
        let _e1181 = (*i);
        let _e1184 = unnamed_1.cascadeDepths[_e1181];
        param_15 = ((_e1178 - _e1179) * _e1184);
        let _e1186 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1186;
    } else {
        let _e1187 = plane_12;
        let _e1188 = d_12;
        local_15 = step(_e1187, _e1188);
    }
    let _e1190 = local_15;
    let _e1191 = v;
    v = (_e1191 + _e1190);
    let _e1193 = v;
    return (_e1193 / 12f);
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

    let _e429 = (*p_4);
    let _e431 = unnamed.camera;
    let _e435 = unnamed_1.cascadeView;
    depth = dot((_e429 - _e431.xyz), _e435.xyz);
    let _e440 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e440);
    let _e444 = unnamed_1.cascadeSettings[3u];
    previous = _e444;
    i_1 = 0i;
    loop {
        let _e445 = i_1;
        if (_e445 < 4i) {
            let _e447 = i_1;
            let _e448 = count_1;
            if (_e447 >= _e448) {
                break;
            }
            let _e450 = i_1;
            let _e453 = unnamed_1.cascadeSplits[_e450];
            split = _e453;
            let _e454 = depth;
            let _e455 = split;
            if (_e454 <= _e455) {
                let _e457 = i_1;
                param_16 = _e457;
                let _e458 = (*p_4);
                param_17 = _e458;
                let _e459 = (*n_2);
                param_18 = _e459;
                let _e460 = (*dpdx_2);
                param_19 = _e460;
                let _e461 = (*dpdy_2);
                param_20 = _e461;
                let _e462 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e462;
                let _e463 = split;
                let _e464 = previous;
                let _e468 = unnamed_1.cascadeSettings[0u];
                band = ((_e463 - _e464) * _e468);
                let _e470 = band;
                if (_e470 > 0f) {
                    let _e472 = split;
                    let _e473 = band;
                    let _e475 = split;
                    let _e476 = depth;
                    local_16 = smoothstep((_e472 - _e473), _e475, _e476);
                } else {
                    local_16 = 0f;
                }
                let _e478 = local_16;
                f_1 = _e478;
                let _e479 = f_1;
                if (_e479 > 0f) {
                    let _e481 = v_1;
                    let _e482 = i_1;
                    let _e484 = count_1;
                    if ((_e482 + 1i) < _e484) {
                        let _e486 = i_1;
                        param_21 = (_e486 + 1i);
                        let _e488 = (*p_4);
                        param_22 = _e488;
                        let _e489 = (*n_2);
                        param_23 = _e489;
                        let _e490 = (*dpdx_2);
                        param_24 = _e490;
                        let _e491 = (*dpdy_2);
                        param_25 = _e491;
                        let _e492 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e492;
                    } else {
                        local_17 = 1f;
                    }
                    let _e493 = local_17;
                    let _e494 = f_1;
                    v_1 = mix(_e481, _e493, _e494);
                }
                let _e496 = v_1;
                return _e496;
            }
            let _e497 = split;
            previous = _e497;
            continue;
        } else {
            break;
        }
        continuing {
            let _e498 = i_1;
            i_1 = (_e498 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e411 = (*uv_2);
    let _e412 = textureSample(shadowMapTexture, shadowMapSampler, _e411);
    d_13 = _e412.x;
    let _e414 = entersSurface_u0028_();
    if _e414 {
        let _e415 = (*z_1);
        let _e416 = d_13;
        let _e418 = (*range);
        param_26 = ((_e415 - _e416) * _e418);
        let _e420 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e420;
    } else {
        let _e421 = (*z_1);
        let _e422 = d_13;
        local_18 = step(_e421, _e422);
    }
    let _e424 = local_18;
    return _e424;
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

    let _e429 = (*p_5);
    let _e431 = (*p_5);
    edge = min(_e429.xy, (vec2(1f) - _e431.xy));
    let _e437 = edge[0u];
    let _e439 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e437, _e439));
    let _e442 = fade;
    let _e443 = (_e442 == 0f);
    phi_503_ = _e443;
    if !(_e443) {
        let _e446 = (*p_5)[2u];
        phi_503_ = (_e446 < 0f);
    }
    let _e449 = phi_503_;
    phi_510_ = _e449;
    if !(_e449) {
        let _e452 = (*p_5)[2u];
        phi_510_ = (_e452 > 1f);
    }
    let _e455 = phi_510_;
    if _e455 {
        return 1f;
    }
    let _e456 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e456)));
    let _e462 = (*p_5)[2u];
    z_2 = (_e462 - 0.00024f);
    range_1 = 0f;
    let _e467 = unnamed.drawLightProjection[0][2u];
    let _e471 = unnamed.drawLightProjection[1][2u];
    let _e475 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e467, _e471, _e475)), 0.000001f));
    let _e480 = z_2;
    param_27 = _e480;
    let _e481 = (*p_5);
    param_28 = _e481.xy;
    let _e483 = range_1;
    param_29 = _e483;
    let _e484 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e484;
    let _e485 = d_14;
    a_1 = (_e485 * vec2<f32>(0.53f, 1.23f));
    let _e487 = d_14;
    b = (_e487 * vec2<f32>(1.23f, -0.53f));
    let _e489 = (*p_5);
    let _e491 = a_1;
    let _e493 = z_2;
    param_30 = _e493;
    param_31 = (_e489.xy + _e491);
    let _e494 = range_1;
    param_32 = _e494;
    let _e495 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e496 = (*p_5);
    let _e498 = a_1;
    let _e500 = z_2;
    param_33 = _e500;
    param_34 = (_e496.xy - _e498);
    let _e501 = range_1;
    param_35 = _e501;
    let _e502 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e504 = v_2;
    v_2 = (_e504 + (_e495 + _e502));
    let _e506 = (*p_5);
    let _e508 = b;
    let _e510 = z_2;
    param_36 = _e510;
    param_37 = (_e506.xy + _e508);
    let _e511 = range_1;
    param_38 = _e511;
    let _e512 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e513 = (*p_5);
    let _e515 = b;
    let _e517 = z_2;
    param_39 = _e517;
    param_40 = (_e513.xy - _e515);
    let _e518 = range_1;
    param_41 = _e518;
    let _e519 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e521 = v_2;
    v_2 = (_e521 + (_e512 + _e519));
    let _e523 = v_2;
    let _e525 = fade;
    return mix(1f, (_e523 * 0.2f), _e525);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_42: vec2<f32>;
    var param_43: vec2<f32>;
    var param_44: vec2<f32>;

    let _e414 = (*xz);
    let _e415 = (*motion);
    let _e417 = (*time);
    let _e421 = (*motion)[2u];
    p_6 = ((_e414 - (_e415.xy * _e417)) / vec2(_e421));
    let _e424 = p_6;
    param_42 = _e424;
    let _e425 = noise2_u0028_vf2_u003b((&param_42));
    let _e427 = p_6;
    param_43 = ((_e427 * 2.03f) + vec2(7.1f));
    let _e431 = noise2_u0028_vf2_u003b((&param_43));
    let _e434 = p_6;
    param_44 = ((_e434 * 4.11f) + vec2(2.3f));
    let _e438 = noise2_u0028_vf2_u003b((&param_44));
    n_3 = (((0.5f * _e425) + (0.3f * _e431)) + (0.2f * _e438));
    let _e442 = (*layer)[2u];
    let _e446 = (*layer)[2u];
    let _e449 = n_3;
    return smoothstep(((1f - _e442) - 0.12f), ((1f - _e446) + 0.12f), _e449);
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
        let _e418 = (*layer_1)[1u];
        phi_2147_ = (_e418 <= 0f);
    }
    let _e421 = phi_2147_;
    phi_2154_ = _e421;
    if !(_e421) {
        let _e424 = (*motion_1)[3u];
        phi_2154_ = (_e424 <= 0f);
    }
    let _e427 = phi_2154_;
    phi_2161_ = _e427;
    if !(_e427) {
        let _e430 = (*l_1)[1u];
        phi_2161_ = (_e430 <= 0.01f);
    }
    let _e433 = phi_2161_;
    if _e433 {
        return 1f;
    }
    let _e435 = (*layer_1)[0u];
    let _e437 = (*layer_1)[1u];
    let _e441 = (*p_7)[1u];
    let _e444 = (*l_1)[1u];
    t_1 = (((_e435 + (0.5f * _e437)) - _e441) / _e444);
    let _e446 = t_1;
    if (_e446 <= 0f) {
        return 1f;
    }
    let _e448 = (*p_7);
    let _e450 = (*l_1);
    let _e452 = t_1;
    param_45 = (_e448.xz + (_e450.xz * _e452));
    let _e455 = (*time_1);
    param_46 = _e455;
    let _e456 = (*layer_1);
    param_47 = _e456;
    let _e457 = (*motion_1);
    param_48 = _e457;
    let _e458 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_45), (&param_46), (&param_47), (&param_48));
    let _e460 = (*layer_1)[3u];
    let _e463 = (*layer_1)[1u];
    let _e467 = (*l_1)[1u];
    depth_1 = ((((_e458 * _e460) * _e463) * 0.6f) / _e467);
    let _e469 = depth_1;
    let _e473 = (*motion_1)[3u];
    return mix(1f, exp(-(_e469)), _e473);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_19: vec3<f32>;

    let _e409 = (*v_3);
    let _e410 = (*v_3);
    length2_ = dot(_e409, _e410);
    let _e412 = length2_;
    if (_e412 > 0.00000000000000000001f) {
        let _e414 = (*v_3);
        let _e415 = length2_;
        local_19 = (_e414 * inverseSqrt(_e415));
    } else {
        let _e418 = (*fallback);
        local_19 = _e418;
    }
    let _e419 = local_19;
    return _e419;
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

    let _e447 = unnamed.sun;
    param_49 = _e447.xyz;
    param_50 = vec3<f32>(0f, 0f, 0f);
    let _e449 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_49), (&param_50));
    l_2 = _e449;
    let _e450 = world_1;
    param_51 = _e450;
    let _e451 = l_2;
    param_52 = _e451;
    let _e454 = unnamed.camera[3u];
    param_53 = _e454;
    let _e456 = unnamed_1.cloudLayer;
    param_54 = _e456;
    let _e458 = unnamed_1.cloudMotion;
    param_55 = _e458;
    let _e459 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_51), (&param_52), (&param_53), (&param_54), (&param_55));
    clouds = _e459;
    phi_2266_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e463 = unnamed_1.cascadeView[3u];
        phi_2266_ = (_e463 < 0.5f);
    }
    let _e466 = phi_2266_;
    if _e466 {
        let _e468 = unnamed.drawLightProjection;
        let _e469 = world_1;
        let _e470 = surfaceNormal_1;
        let _e472 = (_e469 + (_e470 * 0.022f));
        shadowCoord = (_e468 * vec4<f32>(_e472.x, _e472.y, _e472.z, 1f)).xyz;
        let _e479 = shadowCoord;
        let _e483 = ((_e479.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e483.x;
        shadowCoord[1u] = _e483.y;
        let _e488 = entersSurface_u0028_();
        if _e488 {
            let _e490 = unnamed.drawLightProjection;
            let _e491 = world_1;
            let _e492 = shadowOffset;
            let _e493 = (_e491 + _e492);
            param_56 = (((_e490 * vec4<f32>(_e493.x, _e493.y, _e493.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e502 = visibility_u0028_vf3_u003b((&param_56));
            let _e503 = clouds;
            return (_e502 * _e503);
        }
        let _e505 = (*through);
        if (_e505 > 0f) {
            let _e507 = shadowCoord;
            let _e509 = unnamed.drawLightProjection;
            let _e510 = l_2;
            let _e511 = (*through);
            let _e512 = (_e510 * _e511);
            param_57 = (_e507 + ((_e509 * vec4<f32>(_e512.x, _e512.y, _e512.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e521 = visibility_u0028_vf3_u003b((&param_57));
            let _e522 = clouds;
            return (_e521 * _e522);
        }
        let _e524 = shadowCoord;
        param_58 = _e524;
        let _e525 = visibility_u0028_vf3_u003b((&param_58));
        let _e526 = clouds;
        return (_e525 * _e526);
    }
    let _e528 = (*n_4);
    let _e529 = l_2;
    if (dot(_e528, _e529) < 0f) {
        let _e532 = (*n_4);
        local_20 = -(_e532);
    } else {
        let _e534 = (*n_4);
        local_20 = _e534;
    }
    let _e535 = local_20;
    b_1 = _e535;
    let _e536 = entersSurface_u0028_();
    lightEnters_1 = _e536;
    let _e537 = lightEnters_1;
    if _e537 {
        let _e538 = world_1;
        let _e539 = shadowOffset;
        param_59 = (_e538 + _e539);
        let _e541 = l_2;
        param_60 = _e541;
        let _e542 = (*dpdx_3);
        param_61 = _e542;
        let _e543 = (*dpdy_3);
        param_62 = _e543;
        let _e544 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e545 = clouds;
        return (_e544 * _e545);
    }
    let _e547 = (*through);
    if (_e547 > 0f) {
        let _e549 = world_1;
        let _e550 = l_2;
        let _e551 = (*through);
        param_63 = (_e549 + (_e550 * _e551));
        let _e554 = b_1;
        param_64 = _e554;
        let _e555 = (*dpdx_3);
        param_65 = _e555;
        let _e556 = (*dpdy_3);
        param_66 = _e556;
        let _e557 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
        let _e558 = clouds;
        return (_e557 * _e558);
    }
    let _e560 = world_1;
    param_67 = _e560;
    let _e561 = b_1;
    param_68 = _e561;
    let _e562 = (*dpdx_3);
    param_69 = _e562;
    let _e563 = (*dpdy_3);
    param_70 = _e563;
    let _e564 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_67), (&param_68), (&param_69), (&param_70));
    mapped = _e564;
    let _e565 = mapped;
    if (_e565 > 0f) {
        let _e567 = mapped;
        let _e568 = world_1;
        param_71 = _e568;
        let _e569 = b_1;
        param_72 = _e569;
        let _e570 = l_2;
        param_73 = _e570;
        let _e571 = (*dpdx_3);
        param_74 = _e571;
        let _e572 = (*dpdy_3);
        param_75 = _e572;
        let _e573 = (*depthSlope_1);
        param_76 = _e573;
        let _e574 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_71), (&param_72), (&param_73), (&param_74), (&param_75), (&param_76));
        let _e576 = clouds;
        local_21 = ((_e567 * _e574) * _e576);
    } else {
        local_21 = 0f;
    }
    let _e578 = local_21;
    return _e578;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e406 = (*c_2);
    (*c_2) = clamp(_e406, vec3(0f), vec3(1f));
    let _e410 = (*c_2);
    let _e415 = (*c_2);
    let _e417 = (*c_2);
    return select(((pow(_e410, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e415 * 12.92f), (_e417 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e409 = unnamed_1.bakedLight[0i];
    let _e412 = (*x);
    let _e413 = (*y);
    let _e416 = textureLoad(environmentMapTexture, (vec2<i32>(_e409.xy) + vec2<i32>(_e412, _e413)), 0i);
    return _e416;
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
    var phi_3844_: bool;
    var phi_3851_: bool;

    let _e428 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e428.xyz);
    phi_3844_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e435 = unnamed_1.bakedLight[0i][2u];
        phi_3844_ = (_e435 < 0.5f);
    }
    let _e438 = phi_3844_;
    phi_3851_ = _e438;
    if !(_e438) {
        let _e441 = count_2[0u];
        phi_3851_ = (_e441 < 1i);
    }
    let _e444 = phi_3851_;
    if _e444 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e445 = world_1;
    let _e448 = unnamed_1.bakedLight[1i];
    let _e453 = unnamed_1.bakedLight[2i];
    cell = ((_e445 - _e448.xyz) / _e453.xyz);
    let _e456 = count_2;
    last = vec3<f32>((_e456 - vec3(1i)));
    let _e460 = cell;
    let _e462 = cell;
    let _e463 = last;
    beyond = max(-(_e460), (_e462 - _e463));
    let _e467 = beyond[0u];
    let _e469 = beyond[1u];
    let _e471 = beyond[2u];
    if (max(_e467, max(_e469, _e471)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e475 = cell;
    let _e479 = last;
    at = vec3<i32>(clamp(floor((_e475 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e479));
    let _e485 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e485) / 8i);
    let _e489 = at[2u];
    let _e491 = count_2[1u];
    let _e494 = at[1u];
    let _e497 = count_2[0u];
    let _e500 = at[0u];
    index = ((((_e489 * _e491) + _e494) * _e497) + _e500);
    let _e502 = index;
    let _e503 = columns;
    x_1 = ((_e502 - (i32(floor((f32(_e502) / f32(_e503)))) * _e503)) * 8i);
    let _e515 = unnamed_1.bakedLight[1i][3u];
    let _e517 = index;
    let _e518 = columns;
    y_1 = (i32(_e515) + ((_e517 / _e518) * 9i));
    let _e522 = x_1;
    param_77 = (_e522 + 3i);
    let _e524 = y_1;
    param_78 = _e524;
    let _e525 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    if (_e525.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e528 = (*n_5);
    across = vec4<f32>(1f, _e528.x, _e528.y, _e528.z);
    let _e533 = x_1;
    param_79 = _e533;
    let _e534 = y_1;
    param_80 = _e534;
    let _e535 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e536 = across;
    let _e538 = x_1;
    param_81 = (_e538 + 1i);
    let _e540 = y_1;
    param_82 = _e540;
    let _e541 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    let _e542 = across;
    let _e544 = x_1;
    param_83 = (_e544 + 2i);
    let _e546 = y_1;
    param_84 = _e546;
    let _e547 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
    let _e548 = across;
    light_2 = vec3<f32>(dot(_e535, _e536), dot(_e541, _e542), dot(_e547, _e548));
    let _e551 = light_2;
    let _e555 = unnamed_1.skyLight[1i];
    let _e560 = unnamed.sun[3u];
    param_85 = ((max(_e551, vec3<f32>(0f, 0f, 0f)) * _e555.xyz) * _e560);
    let _e562 = linearToSrgb_u0028_vf3_u003b((&param_85));
    return _e562;
}

fn debugDraw_u0028_() -> i32 {
    let _e406 = surfaceMode[2u];
    return i32(_e406);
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
    let _e420 = (*view);
    if (_e420 == 1i) {
        let _e422 = (*base);
        param_86 = _e422;
        let _e423 = linearToSrgb_u0028_vf3_u003b((&param_86));
        c_3 = _e423;
    } else {
        let _e424 = (*view);
        if (_e424 == 2i) {
            let _e426 = (*n_6);
            c_3 = clamp(((_e426 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e433 = (*view);
            if (_e433 == 3i) {
                let _e435 = (*roughness);
                c_3 = vec3(_e435);
            } else {
                let _e437 = (*view);
                if (_e437 == 4i) {
                    let _e439 = world_1;
                    let _e441 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e439, _e441.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e450 = (*view);
                    if (_e450 == 5i) {
                        let _e452 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e452 + 1i)) * 10368889u) & 16777215u);
                        let _e457 = id;
                        let _e461 = id;
                        let _e466 = id;
                        c_3 = (vec3<f32>(f32((_e457 >> u32(16i))), f32(((_e461 >> u32(8i)) & 255u)), f32((_e466 & 255u))) / vec3(255f));
                    } else {
                        let _e472 = (*view);
                        if (_e472 == 6i) {
                            let _e474 = (*direct);
                            param_87 = _e474;
                            let _e475 = linearToSrgb_u0028_vf3_u003b((&param_87));
                            c_3 = _e475;
                        } else {
                            let _e476 = (*view);
                            if (_e476 == 7i) {
                                let _e478 = (*indirect);
                                param_88 = _e478;
                                let _e479 = linearToSrgb_u0028_vf3_u003b((&param_88));
                                c_3 = _e479;
                            } else {
                                let _e480 = (*view);
                                if (_e480 == 8i) {
                                    let _e482 = (*reflection);
                                    param_89 = _e482;
                                    let _e483 = linearToSrgb_u0028_vf3_u003b((&param_89));
                                    c_3 = _e483;
                                } else {
                                    let _e484 = (*view);
                                    if (_e484 == 9i) {
                                        let _e486 = (*shadow);
                                        c_3 = vec3(_e486);
                                    } else {
                                        let _e488 = (*view);
                                        if (_e488 == 12i) {
                                            let _e490 = (*n_6);
                                            param_90 = _e490;
                                            let _e491 = nearestProbe_u0028_vf3_u003b((&param_90));
                                            c_3 = _e491;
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
    let _e492 = c_3;
    return vec4<f32>(_e492.x, _e492.y, _e492.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e410 = unnamed.sun[3u];
    let _e411 = (*c_4);
    (*c_4) = (_e411 * _e410);
    let _e413 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e413 - vec3(0.68f)));
    let _e417 = (*c_4);
    let _e419 = toe;
    let _e421 = toe;
    (*c_4) = (min(_e417, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e419 * 0.34f) / (_e421 + vec3(0.34f))));
    let _e426 = (*c_4);
    (*c_4) = (((_e426 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e432 = (*c_4);
    let _e435 = (*c_4);
    (*c_4) = mix(vec3(dot(_e432, vec3<f32>(0.24f, 0.67f, 0.09f))), _e435, vec3(1.11f));
    let _e439 = (*c_4)[2u];
    let _e443 = (*c_4);
    (*c_4) = (_e443 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e439))));
    let _e445 = (*c_4);
    let _e446 = (*ndc_1);
    let _e447 = (*ndc_1);
    return (_e445 * (1f - (0.105f * dot(_e446, _e447))));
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

    let _e418 = (*dir)[1u];
    up = max(_e418, 0f);
    let _e421 = unnamed.fog;
    let _e423 = up;
    c_5 = mix(_e421.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e423)));
    let _e427 = c_5;
    let _e428 = up;
    c_5 = mix(_e427, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e428)));
    let _e432 = (*light_3);
    halo = pow(_e432, 9f);
    let _e434 = halo;
    let _e436 = c_5;
    c_5 = (_e436 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e434));
    let _e438 = (*dir);
    let _e440 = up;
    let _e446 = unnamed.camera[3u];
    st = ((_e438.xz * (1.65f / (_e440 + 0.085f))) + vec2<f32>((_e446 * 0.009f), 0f));
    let _e450 = st;
    param_91 = _e450;
    let _e451 = noise2_u0028_vf2_u003b((&param_91));
    let _e453 = st;
    param_92 = (_e453 * 2.15f);
    let _e455 = noise2_u0028_vf2_u003b((&param_92));
    let _e458 = st;
    param_93 = (_e458 * 5.2f);
    let _e460 = noise2_u0028_vf2_u003b((&param_93));
    cloud = (((0.55f * _e451) + (0.29f * _e455)) + (0.16f * _e460));
    let _e463 = cloud;
    let _e465 = up;
    cover = (smoothstep(0.48f, 0.72f, _e463) * smoothstep(0.015f, 0.19f, _e465));
    let _e468 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e468)));
    let _e472 = c_5;
    let _e473 = cloudTint;
    let _e474 = halo;
    let _e477 = cover;
    c_5 = mix(_e472, (_e473 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e474)), vec3((_e477 * 0.85f)));
    let _e481 = (*light_3);
    let _e484 = (*light_3);
    let _e489 = c_5;
    c_5 = (_e489 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e481, 74f) * 0.55f) + (0.62f * pow(_e484, 580f)))));
    let _e491 = c_5;
    let _e492 = (*light_3);
    return (_e491 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e492)));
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

    let _e414 = screenPosition[3u];
    reach_1 = _e414;
    let _e415 = reach_1;
    if (_e415 <= 0f) {
        return 1f;
    }
    let _e417 = screenPosition;
    let _e420 = screenPosition[2u];
    ndc_2 = (_e417.xy / vec2(_e420));
    let _e423 = ndc_2;
    uv_3 = ((_e423 * 0.5f) + vec2(0.5f));
    let _e428 = uv_3[1u];
    uv_3[1u] = (1f - _e428);
    let _e431 = uv_3;
    let _e432 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e431, 0f);
    d_15 = _e432.x;
    let _e434 = d_15;
    if (_e434 >= 0.9999998f) {
        return 1f;
    }
    let _e437 = unnamed_1.cameraInverse;
    let _e438 = ndc_2;
    let _e439 = d_15;
    hit_1 = (_e437 * vec4<f32>(_e438.x, _e438.y, _e439, 1f));
    let _e445 = hit_1[3u];
    let _e446 = hit_1;
    let _e449 = (_e446.xyz / vec3(_e445));
    hit_1[0u] = _e449.x;
    hit_1[1u] = _e449.y;
    hit_1[2u] = _e449.z;
    let _e456 = hit_1;
    let _e458 = world_1;
    behind = (_e456.xyz - _e458);
    let _e460 = behind;
    let _e461 = world_1;
    let _e463 = unnamed.camera;
    if (dot(_e460, (_e461 - _e463.xyz)) > 0f) {
        let _e468 = behind;
        local_22 = length(_e468);
    } else {
        local_22 = 0f;
    }
    let _e470 = local_22;
    gap_2 = _e470;
    let _e471 = reach_1;
    let _e472 = gap_2;
    return smoothstep(0f, _e471, _e472);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e406 = surfaceMode[3u];
    return i32(_e406);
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

    let _e416 = unnamed.fog[3u];
    if (_e416 <= 0f) {
        let _e418 = (*c_6);
        return _e418;
    }
    let _e419 = world_1;
    let _e421 = unnamed.camera;
    path = (_e419 - _e421.xyz);
    let _e424 = path;
    dist = length(_e424);
    let _e426 = path;
    let _e427 = dist;
    let _e432 = unnamed.sun;
    light_4 = max(0f, dot((_e426 / vec3(max(_e427, 0.001f))), _e432.xyz));
    let _e438 = unnamed.fog[3u];
    let _e440 = dist;
    let _e445 = world_1[1u];
    air = (1f - exp(((-(_e438) * max(0f, (_e440 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e445 * 0.05f)), 0f, 1f))))));
    let _e454 = light_4;
    param_94 = _e454;
    let _e455 = hazeColor_u0028_f1_u003b((&param_94));
    let _e456 = light_4;
    param_95 = _e456;
    let _e457 = hazeGlow_u0028_f1_u003b((&param_95));
    airColor = (_e455 + _e457);
    let _e459 = (*c_6);
    let _e460 = airColor;
    param_96 = _e460;
    let _e461 = srgbToLinear_u0028_vf3_u003b((&param_96));
    let _e462 = air;
    return mix(_e459, _e461, vec3(_e462));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e411 = unnamed_1.rainMap[2i][1u];
    side = i32(_e411);
    let _e413 = side;
    let _e415 = (*at_1);
    (*at_1) = (_e415 & vec2((_e413 - 1i)));
    let _e418 = (*layer_2);
    let _e419 = side;
    let _e425 = (*at_1)[0u];
    let _e430 = (*at_1)[1u];
    let _e432 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e418 * (_e419 >> u32(2i)))) + (_e425 >> u32(2i))), _e430), 0i);
    let _e434 = (*at_1)[0u];
    let _e435 = (_e434 & 3i);
    return select(select(select(_e432[0i], _e432[1i], (1i == _e435)), _e432[2i], (2i == _e435)), _e432[3i], (3i == _e435));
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
    var phi_2644_: bool;

    let _e426 = (*layer_3);
    if (_e426 == 0i) {
        let _e431 = unnamed_1.rainMap[2i][2u];
        local_23 = _e431;
    } else {
        let _e435 = unnamed_1.rainMap[2i][3u];
        local_23 = _e435;
    }
    let _e436 = local_23;
    if (_e436 < 0.5f) {
        return 0f;
    }
    let _e438 = (*layer_3);
    let _e441 = unnamed_1.rainMap[_e438];
    window = _e441;
    let _e442 = (*p_8);
    let _e444 = window;
    let _e447 = (*p_8)[1u];
    let _e453 = unnamed_1.rainMap[2i][0u];
    let _e456 = (*n_7);
    at_2 = ((((_e442.xz + (_e444.zw * _e447)) / vec2(_e453)) + (_e456.xz * 1.5f)) - vec2(0.5f));
    let _e463 = (*p_8)[1u];
    let _e467 = unnamed_1.rainMap[2i][0u];
    let _e470 = (*n_7)[1u];
    height = (_e463 + ((1.5f * _e467) * _e470));
    let _e473 = at_2;
    first = floor(_e473);
    let _e475 = first;
    let _e476 = window;
    inside = (_e475 - _e476.xy);
    let _e479 = inside;
    let _e481 = any((_e479 < vec2<f32>(0f, 0f)));
    phi_2644_ = _e481;
    if !(_e481) {
        let _e483 = inside;
        let _e487 = unnamed_1.rainMap[2i][1u];
        phi_2644_ = any((_e483 >= vec2((_e487 - 1f))));
    }
    let _e493 = phi_2644_;
    if _e493 {
        return 0f;
    }
    let _e494 = first;
    texel_1 = vec2<i32>(_e494);
    let _e496 = at_2;
    let _e497 = first;
    f_2 = (_e496 - _e497);
    let _e499 = texel_1;
    param_97 = _e499;
    let _e500 = (*layer_3);
    param_98 = _e500;
    let _e501 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e502 = texel_1;
    param_99 = (_e502 + vec2<i32>(1i, 0i));
    let _e504 = (*layer_3);
    param_100 = _e504;
    let _e505 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    let _e506 = texel_1;
    param_101 = (_e506 + vec2<i32>(0i, 1i));
    let _e508 = (*layer_3);
    param_102 = _e508;
    let _e509 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_101), (&param_102));
    let _e510 = texel_1;
    param_103 = (_e510 + vec2<i32>(1i, 1i));
    let _e512 = (*layer_3);
    param_104 = _e512;
    let _e513 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_103), (&param_104));
    above = vec4<f32>(_e501, _e505, _e509, _e513);
    let _e515 = above;
    let _e516 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e515 > vec4(_e516)));
    let _e521 = covered[0u];
    let _e523 = covered[1u];
    let _e525 = f_2[0u];
    let _e528 = covered[2u];
    let _e530 = covered[3u];
    let _e532 = f_2[0u];
    let _e535 = f_2[1u];
    return mix(mix(_e521, _e523, _e525), mix(_e528, _e530, _e532), _e535);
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

    let _e419 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e419);
    let _e423 = unnamed_1.weatherData[2i];
    let _e428 = unnamed_1.weatherData[3i][3u];
    slant = (_e423.xy / vec2(max(_e428, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e432 = i_2;
        if (_e432 < 8i) {
            let _e434 = i_2;
            let _e435 = count_3;
            if (_e434 >= _e435) {
                break;
            }
            let _e437 = i_2;
            let _e442 = unnamed_1.weatherData[(4i + (2i * _e437))];
            lo_1 = _e442.xyz;
            let _e444 = i_2;
            let _e449 = unnamed_1.weatherData[(5i + (2i * _e444))];
            hi_1 = _e449.xyz;
            let _e452 = lo_1[1u];
            let _e454 = (*p_9)[1u];
            h = (_e452 - _e454);
            let _e456 = h;
            if (_e456 < 0f) {
                continue;
            }
            let _e458 = (*p_9);
            let _e460 = slant;
            let _e461 = h;
            q_14 = (_e458.xz - (_e460 * _e461));
            let _e465 = q_14[0u];
            let _e467 = lo_1[0u];
            let _e470 = hi_1[0u];
            let _e472 = q_14[0u];
            let _e476 = q_14[1u];
            let _e478 = lo_1[2u];
            let _e481 = hi_1[2u];
            let _e483 = q_14[1u];
            inside_1 = min(min((_e465 - _e467), (_e470 - _e472)), min((_e476 - _e478), (_e481 - _e483)));
            let _e487 = h;
            edge_1 = (0.08f + (0.03f * _e487));
            let _e490 = cover_1;
            let _e491 = edge_1;
            let _e493 = edge_1;
            let _e494 = inside_1;
            cover_1 = max(_e490, smoothstep(-(_e491), _e493, _e494));
            continue;
        } else {
            break;
        }
        continuing {
            let _e497 = i_2;
            i_2 = (_e497 + 1i);
        }
    }
    let _e499 = cover_1;
    return _e499;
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

    let _e421 = unnamed_1.weatherData[1i][2u];
    flash = _e421;
    let _e422 = flash;
    if (NO_WEATHER || (_e422 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e425 = world_1;
    param_105 = _e425;
    let _e426 = shelterCover_u0028_vf3_u003b((&param_105));
    let _e427 = surfaceNormal_1;
    param_106 = _e427;
    param_107 = vec3<f32>(0f, 1f, 0f);
    let _e428 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    let _e429 = world_1;
    param_108 = _e429;
    param_109 = _e428;
    param_110 = 0i;
    let _e430 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_108), (&param_109), (&param_110));
    cover_2 = max(_e426, _e430);
    let _e432 = cover_2;
    open = (1f - (0.75f * _e432));
    let _e435 = flash;
    let _e436 = open;
    let _e440 = unnamed_1.weatherData[3i];
    let _e443 = (*base_1);
    let _e445 = (*metallic);
    let _e448 = (*ao);
    let _e451 = (*n_8)[1u];
    return (((((_e440.xyz * (_e435 * _e436)) * _e443) * (1f - _e445)) * _e448) * (0.35f + (0.65f * max(_e451, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_4: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e407 = (*uv_4);
    let _e408 = (*pitch);
    let _e413 = (*pitch);
    return ((vec2(1f) + (_e407 * (_e408 - 2f))) / vec2(_e413));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_3373_: bool;

    let _e407 = (*ray);
    a_2 = abs(_e407);
    let _e410 = a_2[0u];
    let _e412 = a_2[1u];
    let _e413 = (_e410 >= _e412);
    phi_3373_ = _e413;
    if _e413 {
        let _e415 = a_2[0u];
        let _e417 = a_2[2u];
        phi_3373_ = (_e415 >= _e417);
    }
    let _e420 = phi_3373_;
    if _e420 {
        let _e422 = (*ray)[0u];
        return select(1i, 0i, (_e422 >= 0f));
    }
    let _e426 = a_2[1u];
    let _e428 = a_2[2u];
    if (_e426 >= _e428) {
        let _e431 = (*ray)[1u];
        return select(3i, 2i, (_e431 >= 0f));
    }
    let _e435 = (*ray)[2u];
    return select(5i, 4i, (_e435 >= 0f));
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

    let _e415 = (*d_16);
    param_111 = _e415;
    let _e416 = pointFace_u0028_vf3_u003b((&param_111));
    face = _e416;
    let _e417 = face;
    if (_e417 < 2i) {
        let _e419 = face;
        if (_e419 == 0i) {
            let _e422 = (*d_16)[2u];
            local_24 = -(_e422);
        } else {
            let _e425 = (*d_16)[2u];
            local_24 = _e425;
        }
        let _e426 = local_24;
        let _e428 = (*d_16)[1u];
        let _e432 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e426, -(_e428)) / vec2(abs(_e432)));
    } else {
        let _e436 = face;
        if (_e436 < 4i) {
            let _e439 = (*d_16)[0u];
            let _e440 = face;
            if (_e440 == 2i) {
                let _e443 = (*d_16)[2u];
                local_25 = _e443;
            } else {
                let _e445 = (*d_16)[2u];
                local_25 = -(_e445);
            }
            let _e447 = local_25;
            let _e450 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e439, _e447) / vec2(abs(_e450)));
        } else {
            let _e454 = face;
            if (_e454 == 4i) {
                let _e457 = (*d_16)[0u];
                local_26 = _e457;
            } else {
                let _e459 = (*d_16)[0u];
                local_26 = -(_e459);
            }
            let _e461 = local_26;
            let _e463 = (*d_16)[1u];
            let _e467 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e461, -(_e463)) / vec2(abs(_e467)));
        }
    }
    let _e471 = face;
    let _e474 = st_1;
    param_112 = ((_e474 * 0.5f) + vec2(0.5f));
    let _e478 = (*pitch_1);
    param_113 = _e478;
    let _e479 = innerTile_u0028_vf2_u003b_f1_u003b((&param_112), (&param_113));
    return (vec2<f32>(f32(_e471), 0f) + _e479);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_114: vec3<f32>;
    var param_115: f32;

    let _e414 = unnamed_1.localLights[0i][2u];
    c_7 = _e414;
    let _e418 = unnamed_1.localLights[0i][3u];
    s = _e418;
    let _e419 = c_7;
    let _e421 = (*direction)[0u];
    let _e423 = s;
    let _e425 = (*direction)[2u];
    let _e429 = (*direction)[1u];
    let _e430 = s;
    let _e432 = (*direction)[0u];
    let _e434 = c_7;
    let _e436 = (*direction)[2u];
    param_114 = vec3<f32>(((_e419 * _e421) - (_e423 * _e425)), _e429, ((_e430 * _e432) + (_e434 * _e436)));
    let _e440 = (*pitch_2);
    param_115 = _e440;
    let _e441 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
    return _e441;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e408 = (*face_1);
    let _e409 = (*layer_4);
    let _e414 = (*grid);
    let _e416 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e408 + vec2<f32>(0f, (6f + (8f * _e409)))) / _e414), 0f);
    return _e416.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e412 = (*roughness_1);
    row = (_e412 * 5f);
    let _e414 = (*face_2);
    let _e415 = row;
    let _e417 = (*layer_5);
    lo_2 = (_e414 + vec2<f32>(0f, (floor(_e415) + (8f * _e417))));
    let _e422 = (*face_2);
    let _e423 = row;
    let _e425 = (*layer_5);
    hi_2 = (_e422 + vec2<f32>(0f, (ceil(_e423) + (8f * _e425))));
    let _e430 = lo_2;
    let _e431 = (*grid_1);
    let _e433 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e430 / _e431), 0f);
    let _e435 = hi_2;
    let _e436 = (*grid_1);
    let _e438 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e435 / _e436), 0f);
    let _e440 = row;
    return mix(_e433.xyz, _e438.xyz, vec3(fract(_e440)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_27: vec3<f32>;

    let _e415 = (*i_3);
    let _e420 = unnamed_1.reflectionData[(4i + (2i * _e415))];
    center_1 = _e420.xyz;
    let _e422 = (*i_3);
    let _e427 = unnamed_1.reflectionData[(5i + (2i * _e422))];
    extents = _e427.xyz;
    let _e429 = center_1;
    let _e430 = extents;
    let _e432 = (*p_10);
    low = ((_e429 - _e430) - _e432);
    let _e434 = center_1;
    let _e435 = extents;
    let _e437 = (*p_10);
    high = ((_e434 + _e435) - _e437);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e439 = axis;
        if (_e439 < 3i) {
            let _e441 = axis;
            let _e443 = (*r)[_e441];
            if (abs(_e443) >= 0.000001f) {
                let _e446 = t_2;
                let _e447 = axis;
                let _e449 = low[_e447];
                let _e450 = axis;
                let _e452 = (*r)[_e450];
                let _e454 = axis;
                let _e456 = high[_e454];
                let _e457 = axis;
                let _e459 = (*r)[_e457];
                t_2 = min(_e446, max((_e449 / _e452), (_e456 / _e459)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e463 = axis;
            axis = (_e463 + 1i);
        }
    }
    let _e465 = t_2;
    if (_e465 < 100000000000000000000000000000f) {
        let _e467 = (*p_10);
        let _e468 = (*r);
        let _e469 = t_2;
        let _e473 = center_1;
        local_27 = ((_e467 + (_e468 * max(_e469, 0f))) - _e473);
    } else {
        let _e475 = (*r);
        local_27 = _e475;
    }
    let _e476 = local_27;
    return _e476;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_28: f32;

    let _e412 = (*i_4);
    let _e417 = unnamed_1.reflectionData[(4i + (2i * _e412))];
    shape = _e417;
    let _e418 = (*i_4);
    let _e423 = unnamed_1.reflectionData[(5i + (2i * _e418))];
    size_2 = _e423;
    let _e424 = size_2;
    let _e426 = (*p_11);
    let _e427 = shape;
    inside_2 = (_e424.xyz - abs((_e426 - _e427.xyz)));
    let _e433 = inside_2[0u];
    let _e435 = inside_2[1u];
    let _e437 = inside_2[2u];
    margin = min(_e433, min(_e435, _e437));
    let _e440 = margin;
    if (_e440 <= 0f) {
        return 0f;
    }
    let _e443 = shape[3u];
    if (_e443 > 0f) {
        let _e445 = margin;
        let _e447 = shape[3u];
        local_28 = min((_e445 / _e447), 1f);
    } else {
        local_28 = 1f;
    }
    let _e450 = local_28;
    return _e450;
}

fn octahedral_u0028_vf3_u003b(d_17: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e408 = (*d_17);
    a_3 = abs(_e408);
    let _e410 = (*d_17);
    let _e413 = a_3[0u];
    let _e415 = a_3[1u];
    let _e418 = a_3[2u];
    p_12 = (_e410.xy / vec2(((_e413 + _e415) + _e418)));
    let _e423 = (*d_17)[2u];
    if (_e423 < 0f) {
        let _e425 = p_12;
        let _e431 = p_12[0u];
        let _e435 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e425.yx)) * vec2<f32>(select(-1f, 1f, (_e431 >= 0f)), select(-1f, 1f, (_e435 >= 0f))));
    }
    let _e440 = p_12;
    return ((_e440 * 0.5f) + vec2(0.5f));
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

    let _e453 = unnamed_1.bakedLight[3i];
    count_4 = vec3<i32>(_e453.xyz);
    let _e457 = count_4[0u];
    if (_e457 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e461 = unnamed_1.bakedLight[2i];
    spacing = _e461.xyz;
    let _e463 = count_4;
    last_1 = vec3<f32>((_e463 - vec3(1i)));
    let _e467 = world_1;
    let _e470 = unnamed_1.bakedLight[1i];
    let _e473 = spacing;
    cell_1 = ((_e467 - _e470.xyz) / _e473);
    let _e475 = cell_1;
    let _e477 = cell_1;
    let _e478 = last_1;
    beyond_1 = max(max(-(_e475), (_e477 - _e478)), vec3<f32>(0f, 0f, 0f));
    let _e483 = beyond_1[0u];
    let _e485 = beyond_1[1u];
    let _e487 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e483, max(_e485, _e487)))), 1f);
    let _e493 = inside_3;
    if (_e493 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e496 = spacing[0u];
    let _e498 = spacing[1u];
    let _e500 = spacing[2u];
    nearest = min(_e496, min(_e498, _e500));
    let _e503 = world_1;
    let _e504 = (*n_9);
    let _e506 = (*v_4);
    let _e510 = nearest;
    from_ = (_e503 + ((((_e504 * 0.6f) + (_e506 * 0.4f)) * 0.25f) * _e510));
    let _e513 = cell_1;
    let _e515 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e513), vec3<f32>(0f, 0f, 0f), _e515));
    let _e518 = cell_1;
    let _e519 = low_1;
    part = clamp((_e518 - vec3<f32>(_e519)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e526 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e526) / 8i);
    let _e529 = (*n_9);
    across_1 = vec4<f32>(1f, _e529.x, _e529.y, _e529.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e534 = i_5;
        if (_e534 < 8i) {
            let _e536 = i_5;
            let _e538 = i_5;
            let _e542 = i_5;
            corner = vec3<i32>((_e536 & 1i), ((_e538 >> u32(1i)) & 1i), (_e542 >> u32(2i)));
            let _e546 = part;
            let _e549 = part;
            let _e550 = corner;
            share = mix((vec3(1f) - _e546), _e549, vec3<f32>(_e550));
            let _e554 = share[0u];
            let _e556 = share[1u];
            let _e559 = share[2u];
            weight_1 = ((_e554 * _e556) * _e559);
            let _e561 = weight_1;
            if (_e561 < 0.0001f) {
                continue;
            }
            let _e563 = low_1;
            let _e564 = corner;
            let _e566 = count_4;
            at_3 = min((_e563 + _e564), (_e566 - vec3(1i)));
            let _e571 = at_3[2u];
            let _e573 = count_4[1u];
            let _e576 = at_3[1u];
            let _e579 = count_4[0u];
            let _e582 = at_3[0u];
            index_1 = ((((_e571 * _e573) + _e576) * _e579) + _e582);
            let _e584 = index_1;
            let _e585 = columns_1;
            x_2 = ((_e584 - (i32(floor((f32(_e584) / f32(_e585)))) * _e585)) * 8i);
            let _e597 = unnamed_1.bakedLight[1i][3u];
            let _e599 = index_1;
            let _e600 = columns_1;
            y_2 = (i32(_e597) + ((_e599 / _e600) * 9i));
            let _e606 = unnamed_1.bakedLight[1i];
            let _e608 = at_3;
            let _e610 = spacing;
            probe = (_e606.xyz + (vec3<f32>(_e608) * _e610));
            let _e613 = probe;
            let _e614 = world_1;
            param_116 = (_e613 - _e614);
            let _e616 = (*n_9);
            param_117 = _e616;
            let _e617 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
            let _e618 = (*n_9);
            facing = ((0.5f * dot(_e617, _e618)) + 0.5f);
            let _e622 = facing;
            let _e623 = facing;
            let _e626 = weight_1;
            weight_1 = (_e626 * ((_e622 * _e623) + 0.05f));
            let _e628 = from_;
            let _e629 = probe;
            away_1 = (_e628 - _e629);
            let _e631 = away_1;
            range_2 = length(_e631);
            let _e633 = x_2;
            let _e635 = y_2;
            let _e641 = away_1;
            param_118 = _e641;
            let _e642 = (*n_9);
            param_119 = _e642;
            let _e643 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
            param_120 = _e643;
            let _e644 = octahedral_u0028_vf3_u003b((&param_120));
            tile = ((vec2<f32>(f32(_e633), f32((_e635 + 1i))) + vec2(1f)) + (_e644 * 6f));
            let _e649 = unnamed_1.bakedLight[0i];
            let _e651 = tile;
            let _e653 = textureDimensions(environmentMapTexture, 0i);
            let _e657 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e649.xy + _e651) / vec2<f32>(vec2<i32>(_e653))), 0f);
            moments = _e657.xy;
            let _e659 = range_2;
            let _e661 = moments[0u];
            if (_e659 > _e661) {
                let _e664 = moments[1u];
                let _e666 = moments[0u];
                let _e668 = moments[0u];
                variance = abs((_e664 - (_e666 * _e668)));
                let _e672 = range_2;
                let _e674 = moments[0u];
                past = (_e672 - _e674);
                let _e676 = variance;
                let _e677 = variance;
                let _e678 = past;
                let _e679 = past;
                seen = (_e676 / max((_e677 + (_e678 * _e679)), 0.00000001f));
                let _e684 = seen;
                let _e685 = seen;
                let _e687 = seen;
                let _e690 = weight_1;
                weight_1 = (_e690 * max(((_e684 * _e685) * _e687), 0.0001f));
            }
            let _e692 = x_2;
            param_121 = (_e692 + 3i);
            let _e694 = y_2;
            param_122 = _e694;
            let _e695 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_121), (&param_122));
            if (_e695.x < 0.5f) {
                let _e698 = weight_1;
                weight_1 = (_e698 * 0.001f);
            }
            let _e700 = weight_1;
            let _e701 = x_2;
            param_123 = _e701;
            let _e702 = y_2;
            param_124 = _e702;
            let _e703 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_123), (&param_124));
            let _e704 = across_1;
            let _e706 = x_2;
            param_125 = (_e706 + 1i);
            let _e708 = y_2;
            param_126 = _e708;
            let _e709 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_125), (&param_126));
            let _e710 = across_1;
            let _e712 = x_2;
            param_127 = (_e712 + 2i);
            let _e714 = y_2;
            param_128 = _e714;
            let _e715 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_127), (&param_128));
            let _e716 = across_1;
            let _e721 = light_5;
            light_5 = (_e721 + (max(vec3<f32>(dot(_e703, _e704), dot(_e709, _e710), dot(_e715, _e716)), vec3<f32>(0f, 0f, 0f)) * _e700));
            let _e723 = weight_1;
            let _e724 = total;
            total = (_e724 + _e723);
            continue;
        } else {
            break;
        }
        continuing {
            let _e726 = i_5;
            i_5 = (_e726 + 1i);
        }
    }
    let _e728 = light_5;
    let _e729 = total;
    let _e732 = (_e728 / vec3(max(_e729, 0.000000000001f)));
    let _e733 = inside_3;
    return vec4<f32>(_e732.x, _e732.y, _e732.z, _e733);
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

    let _e419 = lightmapCoord_1[2u];
    chart = i32((_e419 + 0.5f));
    let _e425 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e425);
    let _e427 = chart;
    let _e428 = width;
    let _e439 = unnamed_1.bakedLight[2i][3u];
    let _e441 = chart;
    let _e442 = width;
    param_129 = (_e427 - (i32(floor((f32(_e427) / f32(_e428)))) * _e428));
    param_130 = (i32(_e439) + (_e441 / _e442));
    let _e445 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_129), (&param_130));
    place = _e445;
    let _e448 = unnamed_1.bakedLight[0i];
    let _e450 = place;
    let _e455 = lightmapCoord_1;
    let _e458 = place;
    at_4 = (((_e448.xy + _e450.xy) + vec2(0.5f)) + (clamp(_e455.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e458.zw - vec2(1f))));
    let _e464 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e464));
    let _e467 = at_4;
    let _e468 = size_3;
    let _e470 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e467 / _e468), 0f);
    light_6 = _e470.xyz;
    let _e472 = at_4;
    let _e476 = unnamed_1.bakedLight[0i][3u];
    let _e479 = size_3;
    let _e481 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e472 + vec2<f32>(0f, _e476)) / _e479), 0f);
    from_1 = _e481.xyz;
    let _e483 = from_1;
    let _e484 = surfaceNormal_1;
    param_131 = _e484;
    let _e485 = (*n_10);
    param_132 = _e485;
    let _e486 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    flatLight = (1f + max(dot(_e483, _e486), 0f));
    let _e490 = light_6;
    let _e491 = from_1;
    let _e492 = (*n_10);
    let _e495 = flatLight;
    return (_e490 * clamp(((1f + dot(_e491, _e492)) / _e495), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_29: vec4<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var phi_6292_: bool;

    phi_6292_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e415 = unnamed_1.bakedLight[0i][2u];
        phi_6292_ = (_e415 < 0.5f);
    }
    let _e418 = phi_6292_;
    if _e418 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e421 = unnamed_1.skyLight[1i];
    let _e422 = _e421.xyz;
    let _e428 = lightmapCoord_1[2u];
    if (_e428 > -0.5f) {
        let _e430 = (*n_11);
        param_133 = _e430;
        let _e431 = lightmapLight_u0028_vf3_u003b((&param_133));
        local_29 = vec4<f32>(_e431.x, _e431.y, _e431.z, 1f);
    } else {
        let _e436 = (*n_11);
        param_134 = _e436;
        let _e437 = (*v_5);
        param_135 = _e437;
        let _e438 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        local_29 = _e438;
    }
    let _e439 = local_29;
    return (vec4<f32>(_e422.x, _e422.y, _e422.z, 1f) * _e439);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5777_: bool;

    phi_5777_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e409 = unnamed_1.reflectionData[3i][0u];
        phi_5777_ = (_e409 < 0.5f);
    }
    let _e412 = phi_5777_;
    if _e412 {
        return 1f;
    }
    let _e413 = gl_FragCoord_1;
    let _e416 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e413.xy), 0i);
    return _e416.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_5: vec2<f32>;

    let _e407 = (*ndc_3);
    uv_5 = ((_e407.xy * 0.5f) + vec2(0.5f));
    let _e413 = uv_5[1u];
    uv_5[1u] = (1f - _e413);
    let _e416 = uv_5;
    return _e416;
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
    var phi_5152_: bool;
    var phi_5159_: bool;
    var phi_5167_: bool;
    var phi_5174_: bool;
    var phi_5333_: bool;
    var phi_5354_: bool;

    let _e464 = unnamed_1.reflectionData[0i];
    settings = _e464;
    let _e467 = unnamed_1.reflectionData[1i];
    history = _e467;
    phi_5152_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e472 = unnamed_1.reflectionData[3i][1u];
        phi_5152_ = (_e472 < 0.5f);
    }
    let _e475 = phi_5152_;
    phi_5159_ = _e475;
    if !(_e475) {
        let _e478 = history[2u];
        phi_5159_ = (_e478 < 0.5f);
    }
    let _e481 = phi_5159_;
    phi_5167_ = _e481;
    if !(_e481) {
        let _e483 = (*roughness_2);
        let _e485 = history[0u];
        phi_5167_ = (_e483 >= _e485);
    }
    let _e488 = phi_5167_;
    phi_5174_ = _e488;
    if !(_e488) {
        let _e491 = settings[0u];
        phi_5174_ = (_e491 <= 0f);
    }
    let _e494 = phi_5174_;
    if _e494 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e495 = (*v_6);
    let _e497 = (*n_12);
    r_1 = reflect(-(_e495), _e497);
    let _e500 = history[0u];
    let _e503 = history[0u];
    let _e504 = (*roughness_2);
    let _e507 = r_1;
    let _e508 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e500), _e503, _e504)) * (1f - smoothstep(0.55f, 0.9f, dot(_e507, _e508))));
    let _e513 = fade_1;
    if (_e513 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e516 = settings[1u];
    reach_2 = _e516;
    let _e518 = settings[3u];
    thickness = _e518;
    let _e520 = settings[2u];
    steps = i32(_e520);
    let _e523 = unnamed.camera;
    let _e525 = world_1;
    eyeDistance = distance(_e523.xyz, _e525);
    let _e527 = world_1;
    let _e528 = (*n_12);
    let _e529 = eyeDistance;
    start_1 = (_e527 + (_e528 * max(0.01f, (0.002f * _e529))));
    let _e536 = unnamed_1.reflectionMatrices[0i];
    let _e537 = start_1;
    origin_1 = (_e536 * vec4<f32>(_e537.x, _e537.y, _e537.z, 1f));
    let _e545 = unnamed_1.reflectionMatrices[0i];
    let _e546 = r_1;
    along = (_e545 * vec4<f32>(_e546.x, _e546.y, _e546.z, 0f));
    let _e553 = history[1u];
    if (_e553 < 0f) {
        local_30 = 0f;
    } else {
        let _e555 = gl_FragCoord_1;
        let _e558 = history[1u];
        local_30 = fract((52.982918f * fract(dot((_e555.xy + vec2((5.588238f * _e558))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e566 = local_30;
    early = _e566;
    last_2 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e567 = k_1;
        if (_e567 <= 64i) {
            let _e569 = k_1;
            let _e570 = steps;
            if (_e569 > _e570) {
                break;
            }
            let _e572 = k_1;
            let _e574 = early;
            let _e576 = steps;
            f_3 = ((f32(_e572) - _e574) / f32(_e576));
            let _e579 = reach_2;
            let _e580 = f_3;
            let _e582 = f_3;
            t_3 = ((_e579 * _e580) * _e582);
            let _e584 = origin_1;
            let _e585 = along;
            let _e586 = t_3;
            clip_1 = (_e584 + (_e585 * _e586));
            let _e590 = clip_1[3u];
            if (_e590 <= 0f) {
                break;
            }
            let _e592 = clip_1;
            let _e595 = clip_1[3u];
            ndc_4 = (_e592.xyz / vec3(_e595));
            let _e598 = ndc_4;
            let _e602 = any((abs(_e598.xy) > vec2<f32>(1f, 1f)));
            phi_5333_ = _e602;
            if !(_e602) {
                let _e605 = ndc_4[2u];
                phi_5333_ = (_e605 > 1f);
            }
            let _e608 = phi_5333_;
            if _e608 {
                break;
            }
            let _e609 = ndc_4;
            param_136 = _e609;
            let _e610 = historyUV_u0028_vf3_u003b((&param_136));
            let _e611 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e610, 0f);
            d_18 = _e611.x;
            let _e613 = d_18;
            let _e614 = (_e613 < 0.9999998f);
            phi_5354_ = _e614;
            if _e614 {
                let _e615 = d_18;
                let _e617 = ndc_4[2u];
                phi_5354_ = (_e615 < _e617);
            }
            let _e620 = phi_5354_;
            if _e620 {
                let _e623 = unnamed_1.reflectionMatrices[1i];
                let _e624 = ndc_4;
                let _e625 = _e624.xy;
                let _e626 = d_18;
                h_1 = (_e623 * vec4<f32>(_e625.x, _e625.y, _e626, 1f));
                let _e632 = unnamed.camera;
                let _e634 = start_1;
                let _e635 = r_1;
                let _e636 = t_3;
                let _e641 = unnamed.camera;
                let _e643 = h_1;
                let _e646 = h_1[3u];
                gap_3 = (distance(_e632.xyz, (_e634 + (_e635 * _e636))) - distance(_e641.xyz, (_e643.xyz / vec3(_e646))));
                let _e651 = gap_3;
                let _e652 = thickness;
                let _e653 = t_3;
                let _e654 = last_2;
                if (_e651 < (_e652 + (_e653 - _e654))) {
                    let _e658 = t_3;
                    found = _e658;
                    break;
                }
            }
            let _e659 = t_3;
            last_2 = _e659;
            continue;
        } else {
            break;
        }
        continuing {
            let _e660 = k_1;
            k_1 = (_e660 + 1i);
        }
    }
    let _e662 = found;
    if (_e662 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e664 = last_2;
    lo_3 = _e664;
    let _e665 = found;
    hi_3 = _e665;
    k_2 = 0i;
    loop {
        let _e666 = k_2;
        if (_e666 < 6i) {
            let _e668 = lo_3;
            let _e669 = hi_3;
            mid = (0.5f * (_e668 + _e669));
            let _e672 = origin_1;
            let _e673 = along;
            let _e674 = mid;
            clip_2 = (_e672 + (_e673 * _e674));
            let _e677 = clip_2;
            let _e680 = clip_2[3u];
            ndc_5 = (_e677.xyz / vec3(_e680));
            let _e683 = ndc_5;
            param_137 = _e683;
            let _e684 = historyUV_u0028_vf3_u003b((&param_137));
            let _e685 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e684, 0f);
            d_19 = _e685.x;
            let _e687 = d_19;
            let _e689 = ndc_5[2u];
            if (_e687 < _e689) {
                let _e691 = mid;
                hi_3 = _e691;
            } else {
                let _e692 = mid;
                lo_3 = _e692;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e693 = k_2;
            k_2 = (_e693 + 1i);
        }
    }
    let _e695 = origin_1;
    let _e696 = along;
    let _e697 = hi_3;
    clip_3 = (_e695 + (_e696 * _e697));
    let _e700 = clip_3;
    let _e703 = clip_3[3u];
    ndc_6 = (_e700.xyz / vec3(_e703));
    let _e706 = ndc_6;
    param_138 = _e706;
    let _e707 = historyUV_u0028_vf3_u003b((&param_138));
    uv_6 = _e707;
    let _e708 = uv_6;
    let _e709 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e708, 0f);
    d_20 = _e709.x;
    let _e711 = d_20;
    if (_e711 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e715 = unnamed_1.reflectionMatrices[1i];
    let _e716 = ndc_6;
    let _e717 = _e716.xy;
    let _e718 = d_20;
    h_2 = (_e715 * vec4<f32>(_e717.x, _e717.y, _e718, 1f));
    let _e723 = h_2;
    let _e726 = h_2[3u];
    hit_2 = (_e723.xyz / vec3(_e726));
    let _e731 = unnamed_1.reflectionMatrices[2i];
    let _e732 = hit_2;
    before = (_e731 * vec4<f32>(_e732.x, _e732.y, _e732.z, 1f));
    let _e739 = before[3u];
    if (_e739 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e741 = before;
    let _e744 = before[3u];
    previous_1 = (_e741.xyz / vec3(_e744));
    let _e747 = previous_1;
    if any((abs(_e747.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e752 = previous_1;
    param_139 = _e752;
    let _e753 = historyUV_u0028_vf3_u003b((&param_139));
    back = _e753;
    let _e754 = back;
    let _e755 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e754, 0f);
    pd = _e755.x;
    let _e757 = pd;
    if (_e757 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e761 = unnamed_1.reflectionMatrices[3i];
    let _e762 = previous_1;
    let _e763 = _e762.xy;
    let _e764 = pd;
    ph = (_e761 * vec4<f32>(_e763.x, _e763.y, _e764, 1f));
    let _e769 = thickness;
    let _e772 = unnamed.camera;
    let _e774 = hit_2;
    tolerance = max((0.5f * _e769), (0.02f * distance(_e772.xyz, _e774)));
    let _e778 = ph;
    let _e781 = ph[3u];
    let _e784 = hit_2;
    let _e786 = tolerance;
    if (distance((_e778.xyz / vec3(_e781)), _e784) > _e786) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e788 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e788));
    let _e791 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e791));
    let _e796 = back;
    let _e797 = size_4;
    let _e800 = limit_1;
    let _e802 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e796, (vec2(0.5f) / _e797), _e800), 0f);
    c_8 = _e802.xyz;
    let _e804 = (*roughness_2);
    let _e805 = (*roughness_2);
    let _e807 = hi_3;
    let _e810 = unnamed.camera;
    let _e812 = hit_2;
    spread = min((((_e804 * _e805) * _e807) / max(distance(_e810.xyz, _e812), 0.1f)), 0.05f);
    let _e817 = spread;
    let _e819 = size_4[1u];
    if ((_e817 * _e819) >= 1f) {
        let _e822 = spread;
        let _e824 = size_4[1u];
        let _e827 = size_4[0u];
        let _e829 = spread;
        o = vec2<f32>(((_e822 * _e824) / _e827), _e829);
        let _e831 = back;
        let _e832 = o;
        let _e834 = size_4;
        let _e837 = limit_1;
        let _e839 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e831 + _e832), (vec2(0.5f) / _e834), _e837), 0f);
        let _e841 = c_8;
        c_8 = (_e841 + _e839.xyz);
        let _e843 = back;
        let _e844 = o;
        let _e846 = size_4;
        let _e849 = limit_1;
        let _e851 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e843 - _e844), (vec2(0.5f) / _e846), _e849), 0f);
        let _e853 = c_8;
        c_8 = (_e853 + _e851.xyz);
        let _e855 = back;
        let _e857 = o[0u];
        let _e859 = o[1u];
        let _e863 = size_4;
        let _e866 = limit_1;
        let _e868 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e855 + vec2<f32>(_e857, -(_e859))), (vec2(0.5f) / _e863), _e866), 0f);
        let _e870 = c_8;
        c_8 = (_e870 + _e868.xyz);
        let _e872 = back;
        let _e874 = o[0u];
        let _e877 = o[1u];
        let _e880 = size_4;
        let _e883 = limit_1;
        let _e885 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e872 + vec2<f32>(-(_e874), _e877)), (vec2(0.5f) / _e880), _e883), 0f);
        let _e887 = c_8;
        c_8 = (_e887 + _e885.xyz);
        let _e889 = c_8;
        c_8 = (_e889 * 0.2f);
    }
    let _e892 = surfaceMode[1u];
    if (_e892 < 0.5f) {
        let _e894 = c_8;
        param_140 = _e894;
        let _e895 = srgbToLinear_u0028_vf3_u003b((&param_140));
        c_8 = _e895;
    }
    let _e898 = unnamed.sun[3u];
    let _e900 = c_8;
    c_8 = (_e900 / vec3(max(_e898, 0.000001f)));
    let _e903 = uv_6;
    let _e904 = uv_6;
    let _e908 = back;
    let _e909 = back;
    edge_2 = min(min(_e903, (vec2(1f) - _e904)), min(_e908, (vec2(1f) - _e909)));
    let _e914 = fade_1;
    let _e916 = edge_2[0u];
    let _e918 = edge_2[1u];
    confidence = (_e914 * smoothstep(0f, 0.06f, min(_e916, _e918)));
    let _e922 = hi_3;
    let _e923 = reach_2;
    let _e927 = confidence;
    confidence = (_e927 * (1f - smoothstep(0.75f, 1f, (_e922 / _e923))));
    let _e929 = c_8;
    let _e930 = max(_e929, vec3<f32>(0f, 0f, 0f));
    let _e931 = confidence;
    let _e933 = settings[0u];
    return vec4<f32>(_e930.x, _e930.y, _e930.z, (_e931 * _e933));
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

    let _e475 = unnamed_1.localLights[0i][1u];
    intensity = _e475;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e476 = (*n_13);
    param_141 = _e476;
    let _e477 = (*v_7);
    param_142 = _e477;
    let _e478 = (*roughness_3);
    param_143 = _e478;
    let _e479 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_141), (&param_142), (&param_143));
    traced = _e479;
    let _e480 = screenOcclusion_u0028_();
    let _e481 = (*ao_1);
    (*ao_1) = (_e481 * _e480);
    let _e483 = (*n_13);
    param_144 = _e483;
    let _e484 = (*v_7);
    param_145 = _e484;
    let _e485 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    baked = _e485;
    let _e486 = intensity;
    if (_e486 < 0f) {
        let _e488 = baked;
        let _e491 = baked[3u];
        let _e494 = (*base_2);
        let _e496 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e488.xyz, vec3(_e491)) * _e494) * (1f - _e496));
        let _e500 = traced[3u];
        if (_e500 > 0f) {
            let _e502 = (*n_13);
            let _e503 = (*v_7);
            nv = clamp(dot(_e502, _e503), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e506 = (*roughness_3);
            let _e507 = c0_;
            let _e509 = c1_;
            q_15 = ((_e507 * _e506) + _e509);
            let _e512 = q_15[0u];
            let _e514 = q_15[0u];
            let _e516 = nv;
            let _e521 = q_15[0u];
            let _e524 = q_15[1u];
            a004_ = ((min((_e512 * _e514), exp2((-9.28f * _e516))) * _e521) + _e524);
            let _e526 = a004_;
            let _e528 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e526) + _e528.zw);
            let _e531 = traced;
            let _e534 = traced[3u];
            let _e536 = (*base_2);
            let _e537 = (*metallic_1);
            let _e541 = ab[0u];
            let _e544 = ab[1u];
            let _e548 = (*ao_1);
            (*reflection_1) = (((_e531.xyz * _e534) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e536, vec3(_e537)) * _e541) + vec3(_e544))) * _e548);
        }
        let _e550 = ambient;
        let _e551 = (*ao_1);
        let _e553 = (*reflection_1);
        return ((_e550 * _e551) + _e553);
    }
    let _e558 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e558, 1f);
    let _e560 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e560));
    let _e563 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e563).x) / 6f);
    let _e571 = unnamed_1.bakedLight[3i][3u];
    if (_e571 > 0f) {
        let _e576 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e576;
        let _e577 = textureDimensions(environmentMapTexture, 0i);
        let _e580 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e577)) / vec2(_e580));
    }
    let _e583 = (*v_7);
    let _e585 = (*n_13);
    r_2 = reflect(-(_e583), _e585);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e590 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e590);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e592 = i_6;
        if (_e592 < 4i) {
            let _e594 = i_6;
            let _e595 = probes;
            let _e597 = rest;
            if ((_e594 >= _e595) || (_e597 <= 0f)) {
                break;
            }
            let _e600 = i_6;
            param_146 = _e600;
            let _e601 = world_1;
            param_147 = _e601;
            let _e602 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_146), (&param_147));
            let _e603 = rest;
            w = min(_e602, _e603);
            let _e605 = w;
            if (_e605 <= 0f) {
                continue;
            }
            let _e607 = w;
            let _e608 = i_6;
            let _e614 = unnamed_1.reflectionData[(5i + (2i * _e608))][3u];
            scale = (_e607 * _e614);
            let _e616 = scale;
            let _e617 = i_6;
            param_148 = _e617;
            let _e618 = world_1;
            param_149 = _e618;
            let _e619 = r_2;
            param_150 = _e619;
            let _e620 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_148), (&param_149), (&param_150));
            param_151 = _e620;
            let _e621 = pitch_3;
            param_152 = _e621;
            let _e622 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_151), (&param_152));
            let _e623 = i_6;
            param_153 = _e622;
            param_154 = f32((_e623 + 1i));
            let _e626 = (*roughness_3);
            param_155 = _e626;
            let _e627 = grid_2;
            param_156 = _e627;
            let _e628 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_153), (&param_154), (&param_155), (&param_156));
            let _e630 = prefiltered;
            prefiltered = (_e630 + (_e628 * _e616));
            let _e632 = scale;
            let _e633 = (*n_13);
            param_157 = _e633;
            let _e634 = pitch_3;
            param_158 = _e634;
            let _e635 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_157), (&param_158));
            let _e636 = i_6;
            param_159 = _e635;
            param_160 = f32((_e636 + 1i));
            let _e639 = grid_2;
            param_161 = _e639;
            let _e640 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_159), (&param_160), (&param_161));
            let _e642 = irradianceOverPi;
            irradianceOverPi = (_e642 + (_e640 * _e632));
            let _e644 = w;
            let _e645 = rest;
            rest = (_e645 - _e644);
            continue;
        } else {
            break;
        }
        continuing {
            let _e647 = i_6;
            i_6 = (_e647 + 1i);
        }
    }
    let _e649 = rest;
    if (_e649 > 0f) {
        let _e651 = rest;
        let _e652 = intensity;
        let _e654 = r_2;
        param_162 = _e654;
        let _e655 = pitch_3;
        param_163 = _e655;
        let _e656 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_162), (&param_163));
        param_164 = _e656;
        param_165 = 0f;
        let _e657 = (*roughness_3);
        param_166 = _e657;
        let _e658 = grid_2;
        param_167 = _e658;
        let _e659 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_164), (&param_165), (&param_166), (&param_167));
        let _e661 = prefiltered;
        prefiltered = (_e661 + (_e659 * (_e651 * _e652)));
        let _e663 = rest;
        let _e664 = intensity;
        let _e666 = (*n_13);
        param_168 = _e666;
        let _e667 = pitch_3;
        param_169 = _e667;
        let _e668 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_168), (&param_169));
        param_170 = _e668;
        param_171 = 0f;
        let _e669 = grid_2;
        param_172 = _e669;
        let _e670 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_170), (&param_171), (&param_172));
        let _e672 = irradianceOverPi;
        irradianceOverPi = (_e672 + (_e670 * (_e663 * _e664)));
    }
    let _e675 = baked[3u];
    if (_e675 > 0f) {
        let _e677 = baked;
        let _e680 = irradianceOverPi;
        dark = min(1f, (dot(_e677.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e680, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e685 = dark;
        let _e687 = baked[3u];
        let _e689 = prefiltered;
        prefiltered = (_e689 * mix(1f, _e685, _e687));
        let _e691 = irradianceOverPi;
        let _e692 = baked;
        let _e695 = baked[3u];
        irradianceOverPi = mix(_e691, _e692.xyz, vec3(_e695));
    }
    let _e698 = prefiltered;
    let _e699 = traced;
    let _e702 = traced[3u];
    prefiltered = mix(_e698, _e699.xyz, vec3(_e702));
    let _e705 = (*n_13);
    let _e706 = (*v_7);
    let _e709 = (*roughness_3);
    param_173 = vec2<f32>(clamp(dot(_e705, _e706), 0f, 1f), _e709);
    let _e711 = pitch_3;
    param_174 = _e711;
    let _e712 = innerTile_u0028_vf2_u003b_f1_u003b((&param_173), (&param_174));
    lut = _e712;
    let _e713 = lut;
    let _e715 = grid_2;
    let _e717 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e713 + vec2<f32>(0f, 7f)) / _e715), 0f);
    ab_1 = _e717.xy;
    let _e719 = (*base_2);
    let _e720 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e719, vec3(_e720));
    let _e723 = f0_;
    let _e725 = ab_1[0u];
    let _e728 = ab_1[1u];
    f_4 = ((_e723 * _e725) + vec3(_e728));
    let _e731 = (*ao_1);
    let _e732 = prefiltered;
    let _e734 = f_4;
    (*reflection_1) = ((_e732 * _e731) * _e734);
    let _e736 = (*reflection_1);
    let _e737 = (*ao_1);
    let _e738 = irradianceOverPi;
    let _e740 = (*base_2);
    let _e742 = (*metallic_1);
    let _e745 = f_4;
    return (_e736 + ((((_e738 * _e737) * _e740) * (1f - _e742)) * (vec3(1f) - _e745)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e406 = (*index_2);
    let _e408 = (*index_2);
    let _e412 = textureLoad(localLightDataTexture, vec2<i32>((_e406 & 255i), (_e408 >> u32(8i))), 0i);
    return _e412;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_175: i32;
    var param_176: i32;
    var param_177: i32;
    var param_178: i32;

    let _e414 = unnamed_1.localLights[0i][0u];
    let _e417 = (*tile_1);
    at_5 = ((4i * i32(_e414)) + (4i * _e417));
    let _e420 = at_5;
    param_175 = _e420;
    let _e421 = lightTexel_u0028_i1_u003b((&param_175));
    let _e422 = at_5;
    param_176 = (_e422 + 1i);
    let _e424 = lightTexel_u0028_i1_u003b((&param_176));
    let _e425 = at_5;
    param_177 = (_e425 + 2i);
    let _e427 = lightTexel_u0028_i1_u003b((&param_177));
    let _e428 = at_5;
    param_178 = (_e428 + 3i);
    let _e430 = lightTexel_u0028_i1_u003b((&param_178));
    return mat4x4<f32>(vec4<f32>(_e421.x, _e421.y, _e421.z, _e421.w), vec4<f32>(_e424.x, _e424.y, _e424.z, _e424.w), vec4<f32>(_e427.x, _e427.y, _e427.z, _e427.w), vec4<f32>(_e430.x, _e430.y, _e430.z, _e430.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var nl: f32;
    var towardLight: f32;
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
    var phi_3592_: bool;
    var phi_3603_: bool;

    let _e454 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e454));
    let _e458 = size_5[0u];
    tile_2 = vec2((_e458 / 6f));
    let _e461 = (*setting);
    slot = (i32(_e461) - 1i);
    let _e465 = size_5[1u];
    let _e467 = tile_2[1u];
    rows = i32(((_e465 / _e467) + 0.5f));
    let _e471 = (*distanceToLight);
    let _e474 = tile_2[0u];
    footprint = ((2f * _e471) / _e474);
    let _e476 = (*shadowSpread);
    let _e477 = footprint;
    footprint = (_e477 * _e476);
    let _e479 = surfaceNormal_1;
    param_179 = _e479;
    param_180 = vec3<f32>(0f, 1f, 0f);
    let _e480 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
    normal = _e480;
    let _e481 = normal;
    let _e482 = (*l_3);
    nl = dot(_e481, _e482);
    let _e484 = nl;
    if (_e484 < 0f) {
        let _e486 = normal;
        normal = -(_e486);
    }
    let _e488 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e488 > 1f));
    let _e491 = world_1;
    let _e492 = shadowOffset;
    let _e494 = footprint;
    let _e495 = normal;
    let _e496 = nl;
    let _e497 = nl;
    let _e503 = towardLight;
    let _e504 = (*l_3);
    receiver = ((_e491 + _e492) + (((_e495 * sqrt(max(0f, (1f - (_e496 * _e497))))) + (_e504 * _e503)) * _e494));
    let _e509 = (*spot);
    if _e509 {
        local_31 = 0i;
    } else {
        let _e510 = receiver;
        let _e511 = (*position);
        param_181 = (_e510 - _e511);
        let _e513 = pointFace_u0028_vf3_u003b((&param_181));
        local_31 = _e513;
    }
    let _e514 = local_31;
    face_3 = _e514;
    let _e515 = slot;
    let _e516 = rows;
    let _e518 = face_3;
    let _e520 = slot;
    let _e521 = rows;
    cell_2 = vec2<i32>(((_e515 / _e516) + _e518), (_e520 - (i32(floor((f32(_e520) / f32(_e521)))) * _e521)));
    let _e531 = cell_2[1u];
    let _e534 = cell_2[0u];
    param_182 = ((6i * _e531) + _e534);
    let _e536 = localShadowMatrix_u0028_i1_u003b((&param_182));
    let _e537 = receiver;
    clip_4 = (_e536 * vec4<f32>(_e537.x, _e537.y, _e537.z, 1f));
    let _e544 = clip_4[3u];
    if (_e544 <= 0f) {
        return 1f;
    }
    let _e546 = clip_4;
    let _e549 = clip_4[3u];
    p_13 = (_e546.xyz / vec3(_e549));
    let _e553 = p_13[2u];
    let _e554 = (_e553 < 0f);
    phi_3592_ = _e554;
    if !(_e554) {
        let _e557 = p_13[2u];
        phi_3592_ = (_e557 > 1f);
    }
    let _e560 = phi_3592_;
    phi_3603_ = _e560;
    if !(_e560) {
        let _e562 = p_13;
        phi_3603_ = any((abs(_e562.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e568 = phi_3603_;
    if _e568 {
        return 1f;
    }
    let _e569 = p_13;
    uv_7 = ((_e569.xy * 0.5f) + vec2(0.5f));
    let _e575 = uv_7[1u];
    uv_7[1u] = (1f - _e575);
    let _e578 = uv_7;
    let _e579 = tile_2;
    texel_2 = ((_e578 * _e579) - vec2(0.5f));
    let _e583 = texel_2;
    first_1 = (floor(_e583) + vec2(0.5f));
    let _e587 = tile_2;
    let _e588 = cell_2;
    origin_2 = (_e587 * vec2<f32>(_e588));
    let _e591 = origin_2;
    let _e592 = first_1;
    let _e593 = tile_2;
    let _e598 = size_5;
    lo_4 = ((_e591 + clamp(_e592, vec2<f32>(0.5f, 0.5f), (_e593 - vec2(0.5f)))) / _e598);
    let _e600 = origin_2;
    let _e601 = first_1;
    let _e604 = tile_2;
    let _e609 = size_5;
    hi_4 = ((_e600 + clamp((_e601 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e604 - vec2(0.5f)))) / _e609);
    let _e611 = texel_2;
    f_5 = fract(_e611);
    let _e614 = p_13[2u];
    z_3 = (_e614 - 0.0000005f);
    let _e616 = lo_4;
    let _e617 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e616, 0f);
    let _e620 = hi_4[0u];
    let _e622 = lo_4[1u];
    let _e624 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e620, _e622), 0f);
    let _e627 = lo_4[0u];
    let _e629 = hi_4[1u];
    let _e631 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e627, _e629), 0f);
    let _e633 = hi_4;
    let _e634 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e633, 0f);
    storedDepth = vec4<f32>(_e617.x, _e624.x, _e631.x, _e634.x);
    let _e637 = entersSurface_u0028_();
    lightEnters_2 = _e637;
    let _e638 = lightEnters_2;
    if _e638 {
        let _e640 = cell_2[1u];
        let _e643 = cell_2[0u];
        param_183 = ((6i * _e640) + _e643);
        let _e645 = localShadowMatrix_u0028_i1_u003b((&param_183));
        m_1 = _e645;
        let _e648 = m_1[0][2u];
        let _e651 = m_1[1][2u];
        let _e654 = m_1[2][2u];
        alongZ = vec3<f32>(_e648, _e651, _e654);
        let _e658 = m_1[0][3u];
        let _e661 = m_1[1][3u];
        let _e664 = m_1[2][3u];
        alongW = vec3<f32>(_e658, _e661, _e664);
        let _e666 = alongZ;
        let _e667 = alongW;
        let _e669 = alongW;
        let _e670 = alongW;
        slope_1 = (dot(_e666, _e667) / dot(_e669, _e670));
        let _e675 = m_1[3][2u];
        let _e676 = slope_1;
        let _e679 = m_1[3][3u];
        start_2 = (_e675 - (_e676 * _e679));
        let _e683 = clip_4[3u];
        let _e684 = start_2;
        let _e685 = storedDepth;
        let _e686 = slope_1;
        gap_4 = (vec4(_e683) - (vec4(_e684) / min((_e685 - vec4(_e686)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e695 = gap_4[0u];
        param_184 = _e695;
        let _e696 = pastOccluder_u0028_f1_u003b((&param_184));
        a_4 = _e696;
        let _e698 = gap_4[1u];
        param_185 = _e698;
        let _e699 = pastOccluder_u0028_f1_u003b((&param_185));
        b_2 = _e699;
        let _e701 = gap_4[2u];
        param_186 = _e701;
        let _e702 = pastOccluder_u0028_f1_u003b((&param_186));
        c_9 = _e702;
        let _e704 = gap_4[3u];
        param_187 = _e704;
        let _e705 = pastOccluder_u0028_f1_u003b((&param_187));
        d_21 = _e705;
    } else {
        let _e706 = z_3;
        let _e708 = storedDepth[0u];
        a_4 = step(_e706, _e708);
        let _e710 = z_3;
        let _e712 = storedDepth[1u];
        b_2 = step(_e710, _e712);
        let _e714 = z_3;
        let _e716 = storedDepth[2u];
        c_9 = step(_e714, _e716);
        let _e718 = z_3;
        let _e720 = storedDepth[3u];
        d_21 = step(_e718, _e720);
    }
    let _e722 = a_4;
    let _e723 = b_2;
    let _e725 = f_5[0u];
    let _e727 = c_9;
    let _e728 = d_21;
    let _e730 = f_5[0u];
    let _e733 = f_5[1u];
    let _e735 = (*setting);
    return mix(mix(mix(_e722, _e723, _e725), mix(_e727, _e728, _e730), _e733), 1f, fract(_e735));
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

    let _e429 = (*v_8);
    let _e430 = (*l_4);
    param_188 = (_e429 + _e430);
    let _e432 = (*n_14);
    param_189 = _e432;
    let _e433 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_188), (&param_189));
    h_3 = _e433;
    let _e434 = (*n_14);
    let _e435 = (*l_4);
    nl_1 = clamp(dot(_e434, _e435), 0f, 1f);
    let _e438 = (*n_14);
    let _e439 = (*v_8);
    nv_1 = clamp(dot(_e438, _e439), 0f, 1f);
    let _e442 = (*n_14);
    let _e443 = h_3;
    nh = clamp(dot(_e442, _e443), 0f, 1f);
    let _e446 = (*v_8);
    let _e447 = h_3;
    vh = clamp(dot(_e446, _e447), 0f, 1f);
    let _e450 = (*roughness_4);
    let _e451 = (*roughness_4);
    alpha = (_e450 * _e451);
    let _e453 = alpha;
    let _e454 = alpha;
    a2_ = (_e453 * _e454);
    let _e456 = nh;
    let _e457 = nh;
    let _e460 = a2_;
    let _e461 = nh;
    let _e463 = nh;
    f_6 = ((1f - (_e456 * _e457)) + ((_e460 * _e461) * _e463));
    let _e466 = a2_;
    let _e467 = f_6;
    let _e469 = f_6;
    distribution = (_e466 / ((3.1415927f * _e467) * _e469));
    let _e472 = nl_1;
    let _e473 = nv_1;
    let _e474 = nv_1;
    let _e476 = a2_;
    let _e479 = a2_;
    let _e483 = nv_1;
    let _e484 = nl_1;
    let _e485 = nl_1;
    let _e487 = a2_;
    let _e490 = a2_;
    smith = ((_e472 * sqrt((((_e473 * _e474) * (1f - _e476)) + _e479))) + (_e483 * sqrt((((_e484 * _e485) * (1f - _e487)) + _e490))));
    let _e495 = smith;
    if (_e495 > 0f) {
        let _e497 = (*highlight);
        let _e498 = distribution;
        let _e500 = smith;
        local_32 = ((_e497 * _e498) * (0.5f / _e500));
    } else {
        local_32 = 0f;
    }
    let _e503 = local_32;
    specular = _e503;
    let _e504 = vh;
    schlick = pow((1f - _e504), 5f);
    let _e507 = (*base_3);
    let _e510 = specular;
    let _e512 = schlick;
    dielectric = mix((_e507 / vec3(3.1415927f)), vec3(_e510), vec3((0.04f + (0.96f * _e512))));
    let _e517 = (*base_3);
    let _e518 = schlick;
    let _e521 = specular;
    metal = (mix(_e517, vec3<f32>(1f, 1f, 1f), vec3(_e518)) * _e521);
    let _e523 = nl_1;
    let _e525 = dielectric;
    let _e526 = metal;
    let _e527 = (*metallic_2);
    return (mix(_e525, _e526, vec3(_e527)) * (3.1415927f * _e523));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e409 = (*scatter)[0u];
    let _e411 = (*scatter)[1u];
    let _e413 = (*scatter)[2u];
    mostScatter = max(_e409, max(_e411, _e413));
    let _e416 = (*shadow_1);
    let _e419 = mostScatter;
    let _e420 = (*scatter);
    return pow(vec3(max(_e416, 0.00001f)), clamp((vec3(_e419) / max(_e420, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e427 = (*v_9);
    let _e428 = (*l_5);
    param_190 = (_e427 + _e428);
    let _e430 = (*n_15);
    param_191 = _e430;
    let _e431 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    h_4 = _e431;
    let _e432 = (*n_15);
    let _e433 = (*l_5);
    let _e436 = (*smoothNormal);
    let _e437 = (*l_5);
    let _e440 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e432, _e433)), vec3(dot(_e436, _e437)), min((_e440 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e444 = facing_1;
    let _e445 = (*scatter_1);
    let _e447 = (*scatter_1);
    wrapLight = clamp(((_e444 + _e445) / (vec3(1f) + _e447)), vec3(0f), vec3(1f));
    let _e454 = wrapLight;
    let _e456 = (*scatter_1);
    let _e460 = (*scatter_1);
    let _e464 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e454, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e456)) * (vec3(2f) + _e460)) / (vec3(2f) + (_e464 * 2f)));
    let _e469 = (*v_9);
    let _e470 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e469, _e470), 0f, 1f)), 5f)));
    let _e477 = (*base_4);
    let _e478 = fresnel;
    let _e481 = wrapDiffuse;
    param_192 = vec3<f32>(0f, 0f, 0f);
    param_193 = 0f;
    let _e483 = (*roughness_5);
    param_194 = _e483;
    let _e484 = (*highlight_1);
    param_195 = _e484;
    let _e485 = (*n_15);
    param_196 = _e485;
    let _e486 = (*v_9);
    param_197 = _e486;
    let _e487 = (*l_5);
    param_198 = _e487;
    let _e488 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
    return (((_e477 * (1f - _e478)) * _e481) + _e488);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e407 = (*width_1);
    let _e409 = (*offset_13);
    let _e411 = (*offset_13);
    let _e413 = (*width_1);
    let _e414 = (*width_1);
    return ((0.3989423f / _e407) * exp((((-0.5f * _e409) * _e411) / (_e413 * _e414))));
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

    let _e441 = (*t_4);
    let _e442 = (*l_6);
    sinL = clamp(dot(_e441, _e442), -1f, 1f);
    let _e445 = (*t_4);
    let _e446 = (*v_10);
    sinV = clamp(dot(_e445, _e446), -1f, 1f);
    let _e449 = sinV;
    let _e451 = sinL;
    cosD = cos((0.5f * abs((asin(_e449) - asin(_e451)))));
    let _e457 = (*l_6);
    let _e458 = sinL;
    let _e459 = (*t_4);
    lAcross = (_e457 - (_e459 * _e458));
    let _e462 = (*v_10);
    let _e463 = sinV;
    let _e464 = (*t_4);
    vAcross = (_e462 - (_e464 * _e463));
    let _e467 = lAcross;
    let _e468 = vAcross;
    let _e470 = lAcross;
    let _e471 = lAcross;
    let _e473 = vAcross;
    let _e474 = vAcross;
    cosPhi = (dot(_e467, _e468) * inverseSqrt(((dot(_e470, _e471) * dot(_e473, _e474)) + 0.000001f)));
    let _e480 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e480)), 0f, 1f));
    let _e485 = (*roughness_6);
    let _e486 = (*roughness_6);
    width_2 = max((_e485 * _e486), 0.03f);
    let _e491 = unnamed.drawFiber[1u];
    scaleLean = _e491;
    let _e492 = sinL;
    let _e493 = sinV;
    sinSum = (_e492 + _e493);
    let _e495 = (*v_10);
    let _e496 = (*l_6);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e495, _e496))), 0f, 1f))), 5f);
    let _e504 = (*base_5);
    hairPigment = clamp(_e504, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e506 = (*highlight_2);
    let _e507 = sinSum;
    let _e508 = scaleLean;
    let _e511 = width_2;
    param_199 = _e511;
    param_200 = (_e507 + (2f * _e508));
    let _e512 = strandLobe_u0028_f1_u003b_f1_u003b((&param_199), (&param_200));
    let _e515 = cosHalf;
    let _e517 = grazeWeight;
    light_7 = vec3(((((_e506 * _e512) * 0.25f) * _e515) * (0.0465f + (0.9535f * _e517))));
    let _e522 = cosD;
    let _e524 = cosD;
    bentIndex = ((1.19f / _e522) + (0.36f * _e524));
    let _e527 = cosPhi;
    let _e530 = bentIndex;
    let _e533 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e527)) / _e530)) * _e533);
    let _e535 = cosD;
    let _e536 = h_5;
    let _e537 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e535 * sqrt(clamp((1f - (_e536 * _e537)), 0f, 1f)))), 5f))));
    let _e548 = hairPigment;
    let _e549 = h_5;
    let _e550 = h_5;
    let _e552 = bentIndex;
    let _e553 = bentIndex;
    let _e560 = cosD;
    passOnce = pow(_e548, vec3(((0.5f * sqrt(clamp((1f - ((_e549 * _e550) / (_e552 * _e553))), 0f, 1f))) / _e560)));
    let _e566 = unnamed.drawFiber[0u];
    let _e567 = width_2;
    let _e569 = sinSum;
    let _e570 = scaleLean;
    param_201 = (0.5f * _e567);
    param_202 = (_e569 - _e570);
    let _e572 = strandLobe_u0028_f1_u003b_f1_u003b((&param_201), (&param_202));
    let _e574 = cosPhi;
    let _e579 = passIn;
    let _e581 = passIn;
    let _e583 = passOnce;
    let _e585 = light_7;
    light_7 = (_e585 + (_e583 * ((((_e566 * _e572) * exp(((-3.65f * _e574) - 3.98f))) * _e579) * _e581)));
    let _e587 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e587)), 5f))));
    let _e594 = (*highlight_2);
    let _e595 = width_2;
    let _e597 = sinSum;
    let _e598 = scaleLean;
    param_203 = (2f * _e595);
    param_204 = (_e597 - (4f * _e598));
    let _e601 = strandLobe_u0028_f1_u003b_f1_u003b((&param_203), (&param_204));
    let _e603 = cosPhi;
    let _e608 = edge_3;
    let _e610 = edge_3;
    let _e612 = edge_3;
    let _e615 = hairPigment;
    let _e616 = cosD;
    let _e621 = light_7;
    light_7 = (_e621 + (pow(_e615, vec3((0.8f / _e616))) * (((((_e594 * _e601) * exp(((17f * _e603) - 16.78f))) * _e608) * _e610) * (1f - _e612))));
    let _e623 = vAcross;
    param_205 = _e623;
    let _e624 = (*v_10);
    param_206 = _e624;
    let _e625 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_205), (&param_206));
    facing_2 = _e625;
    let _e626 = facing_2;
    let _e627 = (*l_6);
    wrapLight_1 = clamp(((dot(_e626, _e627) + 1f) * 0.25f), 0f, 1f);
    let _e632 = hairPigment;
    pigmentLuma = max(dot(_e632, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e635 = hairPigment;
    let _e637 = wrapLight_1;
    let _e641 = hairPigment;
    let _e642 = pigmentLuma;
    let _e645 = (*shadow_2);
    let _e650 = light_7;
    light_7 = (_e650 + (((sqrt(_e635) * _e637) / vec3(3.1415927f)) * pow((_e641 / vec3(_e642)), vec3((1f - _e645)))));
    let _e652 = light_7;
    return (max(_e652, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
        let _e421 = layer_6;
        if (_e421 < 2i) {
            let _e423 = (*xz_1);
            let _e425 = layer_6;
            let _e428 = layer_6;
            p_14 = ((_e423 * 3.1f) + vec2<f32>((f32(_e425) * 17.3f), (f32(_e428) * 7.9f)));
            let _e433 = p_14;
            cell_3 = floor(_e433);
            let _e435 = cell_3;
            let _e436 = layer_6;
            param_207 = (_e435 + vec2((f32(_e436) * 31f)));
            let _e441 = hash21_u0028_vf2_u003b((&param_207));
            seed = _e441;
            let _e442 = cell_3;
            let _e445 = seed;
            let _e446 = cell_3;
            param_208 = (_e446 + vec2(5.7f));
            let _e449 = hash21_u0028_vf2_u003b((&param_208));
            center_2 = ((_e442 + vec2(0.25f)) + (vec2<f32>(_e445, _e449) * 0.5f));
            let _e453 = (*time_2);
            let _e455 = seed;
            age = fract(((_e453 * 1.1f) + (_e455 * 7.3f)));
            let _e459 = p_14;
            let _e460 = center_2;
            d_22 = (_e459 - _e460);
            let _e462 = d_22;
            r_3 = length(_e462);
            let _e464 = r_3;
            let _e465 = age;
            ring = (_e464 - (_e465 * 0.45f));
            let _e468 = ring;
            let _e471 = ring;
            let _e473 = ring;
            let _e478 = age;
            wave = ((sin((_e468 * 42f)) * exp(((-(_e471) * _e473) * 160f))) * (1f - _e478));
            let _e481 = r_3;
            if (_e481 > 0.0001f) {
                let _e483 = d_22;
                let _e484 = r_3;
                let _e487 = wave;
                local_33 = ((_e483 / vec2(_e484)) * _e487);
            } else {
                local_33 = vec2<f32>(0f, 0f);
            }
            let _e489 = local_33;
            let _e490 = slope_2;
            slope_2 = (_e490 + _e489);
            continue;
        } else {
            break;
        }
        continuing {
            let _e492 = layer_6;
            layer_6 = (_e492 + 1i);
        }
    }
    let _e494 = slope_2;
    return (_e494 * 0.5f);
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

    let _e439 = world_1;
    param_209 = _e439;
    let _e440 = shelterCover_u0028_vf3_u003b((&param_209));
    boxes = _e440;
    let _e441 = boxes;
    let _e442 = world_1;
    param_210 = _e442;
    let _e443 = (*geometric);
    param_211 = _e443;
    param_212 = 0i;
    let _e444 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_210), (&param_211), (&param_212));
    cover_3 = max(_e441, _e444);
    let _e449 = unnamed_1.weatherData[0i][0u];
    let _e453 = unnamed_1.weatherData[1i][0u];
    let _e454 = cover_3;
    wet = mix(_e449, _e453, _e454);
    snow = 0f;
    let _e459 = unnamed_1.weatherData[0i][2u];
    let _e463 = unnamed_1.weatherData[1i][1u];
    if ((_e459 + _e463) > 0f) {
        let _e469 = unnamed_1.weatherData[0i][2u];
        let _e473 = unnamed_1.weatherData[1i][1u];
        let _e474 = boxes;
        let _e475 = world_1;
        param_213 = _e475;
        let _e476 = (*geometric);
        param_214 = _e476;
        param_215 = 1i;
        let _e477 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_213), (&param_214), (&param_215));
        snow = mix(_e469, _e473, max(_e474, _e477));
    }
    let _e483 = unnamed_1.weatherData[0i][1u];
    let _e484 = cover_3;
    puddles = (_e483 * (1f - _e484));
    let _e490 = unnamed_1.weatherData[20i][3u];
    let _e491 = cover_3;
    rings = (_e490 * (1f - _e491));
    let _e495 = (*geometric)[1u];
    up_1 = clamp(_e495, 0f, 1f);
    let _e497 = world_1;
    let _e502 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e497.xz / vec2(max(_e502, 0.001f)));
    let _e506 = xz_2;
    param_216 = _e506;
    let _e507 = noise2_u0028_vf2_u003b((&param_216));
    let _e509 = xz_2;
    param_217 = ((_e509 * 2.7f) + vec2(3.1f));
    let _e513 = noise2_u0028_vf2_u003b((&param_217));
    let _e516 = xz_2;
    param_218 = ((_e516 * 7.3f) + vec2(1.7f));
    let _e520 = noise2_u0028_vf2_u003b((&param_218));
    pattern = (((0.62f * _e507) + (0.26f * _e513)) + (0.12f * _e520));
    let _e523 = wet;
    if (_e523 > 0f) {
        let _e525 = wet;
        let _e526 = up_1;
        let _e530 = pattern;
        w_1 = ((_e525 * (0.45f + (0.55f * _e526))) * (0.85f + (0.3f * _e530)));
        let _e534 = w_1;
        w_1 = clamp(_e534, 0f, 1f);
        let _e536 = w_1;
        let _e538 = (*metallic_3);
        let _e542 = (*base_6);
        (*base_6) = (_e542 * (1f - ((0.5f * _e536) * (1f - _e538))));
        let _e544 = (*roughness_7);
        let _e545 = (*roughness_7);
        let _e547 = w_1;
        (*roughness_7) = mix(_e544, min(_e545, 0.12f), _e547);
    }
    let _e549 = puddles;
    let _e551 = up_1;
    if ((_e549 > 0f) && (_e551 > 0.9f)) {
        let _e554 = puddles;
        let _e557 = puddles;
        let _e560 = pattern;
        let _e563 = up_1;
        water = (smoothstep(((1f - _e554) - 0.04f), ((1f - _e557) + 0.04f), (1f - _e560)) * smoothstep(0.9f, 0.97f, _e563));
        let _e566 = water;
        let _e568 = (*metallic_3);
        let _e572 = (*base_6);
        (*base_6) = (_e572 * (1f - ((0.35f * _e566) * (1f - _e568))));
        let _e574 = (*metallic_3);
        let _e575 = water;
        (*metallic_3) = mix(_e574, 0f, _e575);
        let _e577 = (*roughness_7);
        let _e578 = water;
        (*roughness_7) = mix(_e577, 0.02f, _e578);
        let _e580 = (*ao_2);
        let _e581 = water;
        (*ao_2) = mix(_e580, 1f, _e581);
        let _e583 = rings;
        if (_e583 > 0f) {
            let _e585 = rings;
            let _e586 = world_1;
            param_219 = _e586.xz;
            let _e590 = unnamed.camera[3u];
            param_220 = _e590;
            let _e591 = ripples_u0028_vf2_u003b_f1_u003b((&param_219), (&param_220));
            local_34 = (_e591 * _e585);
        } else {
            local_34 = vec2<f32>(0f, 0f);
        }
        let _e593 = local_34;
        slope_3 = _e593;
        let _e594 = (*n_16);
        let _e596 = slope_3[0u];
        let _e599 = slope_3[1u];
        let _e603 = water;
        (*n_16) = normalize(mix(_e594, normalize(vec3<f32>(-(_e596), 1f, -(_e599))), vec3(_e603)));
    }
    let _e607 = snow;
    if (_e607 > 0f) {
        let _e609 = up_1;
        level = smoothstep(0.35f, 0.8f, _e609);
        let _e611 = level;
        let _e612 = snow;
        let _e615 = snow;
        let _e618 = pattern;
        let _e621 = world_1;
        param_221 = (_e621.xz * 9.1f);
        let _e624 = noise2_u0028_vf2_u003b((&param_221));
        lying = (_e611 * smoothstep(((1f - _e612) - 0.1f), ((1f - _e615) + 0.1f), ((1f - (0.5f * _e618)) - (0.5f * _e624))));
        let _e629 = lying;
        snowCover = _e629;
        let _e630 = (*base_6);
        let _e631 = lying;
        (*base_6) = mix(_e630, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e631));
        let _e634 = (*metallic_3);
        let _e635 = lying;
        (*metallic_3) = mix(_e634, 0f, _e635);
        let _e637 = (*roughness_7);
        let _e638 = lying;
        (*roughness_7) = mix(_e637, 0.7f, _e638);
        let _e640 = (*ao_2);
        let _e641 = lying;
        (*ao_2) = mix(_e640, 1f, _e641);
        let _e643 = (*n_16);
        let _e644 = (*geometric);
        let _e645 = lying;
        (*n_16) = normalize(mix(_e643, _e644, vec3(_e645)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;

    let _e412 = coord_1;
    let _e413 = dpdx(_e412);
    uvX = _e413;
    let _e414 = coord_1;
    let _e415 = dpdy(_e414);
    uvY = _e415;
    let _e417 = uvX[0u];
    let _e419 = uvY[1u];
    let _e422 = uvX[1u];
    let _e424 = uvY[0u];
    det_1 = ((_e417 * _e419) - (_e422 * _e424));
    let _e427 = (*dpdy_4);
    let _e429 = uvX[0u];
    let _e431 = (*dpdx_4);
    let _e433 = uvY[0u];
    let _e436 = det_1;
    param_222 = (((_e427 * _e429) - (_e431 * _e433)) * select(1f, -1f, (_e436 < 0f)));
    param_223 = vec3<f32>(0f, 1f, 0f);
    let _e440 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_222), (&param_223));
    return _e440;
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

    let _e420 = world_1;
    let _e421 = dpdx(_e420);
    dx = _e421;
    let _e422 = world_1;
    let _e423 = dpdy(_e422);
    dy = _e423;
    let _e424 = coord_1;
    let _e425 = dpdx(_e424);
    uvX_1 = _e425;
    let _e426 = coord_1;
    let _e427 = dpdy(_e426);
    uvY_1 = _e427;
    let _e429 = uvX_1[0u];
    let _e431 = uvY_1[1u];
    let _e434 = uvX_1[1u];
    let _e436 = uvY_1[0u];
    det_2 = ((_e429 * _e431) - (_e434 * _e436));
    let _e439 = det_2;
    let _e440 = det_2;
    let _e442 = uvX_1;
    let _e443 = uvX_1;
    let _e446 = uvY_1;
    let _e447 = uvY_1;
    if ((_e439 * _e440) <= ((0.0000000001f * dot(_e442, _e443)) * dot(_e446, _e447))) {
        let _e451 = (*n_17);
        return _e451;
    }
    let _e452 = dx;
    let _e454 = uvY_1[1u];
    let _e456 = dy;
    let _e458 = uvX_1[1u];
    let _e461 = det_2;
    du = (((_e452 * _e454) - (_e456 * _e458)) * sign(_e461));
    let _e464 = dy;
    let _e466 = uvX_1[0u];
    let _e468 = dx;
    let _e470 = uvY_1[0u];
    let _e473 = det_2;
    dv = (((_e464 * _e466) - (_e468 * _e470)) * sign(_e473));
    let _e476 = du;
    let _e477 = (*n_17);
    let _e478 = (*n_17);
    let _e479 = du;
    tangent = (_e476 - (_e477 * dot(_e478, _e479)));
    let _e483 = tangent;
    let _e484 = tangent;
    let _e486 = du;
    let _e487 = du;
    if (dot(_e483, _e484) <= (0.0000000001f * dot(_e486, _e487))) {
        let _e491 = (*n_17);
        return _e491;
    }
    let _e492 = tangent;
    tangent = normalize(_e492);
    let _e494 = (*n_17);
    let _e495 = tangent;
    bitangent = cross(_e494, _e495);
    let _e497 = bitangent;
    let _e498 = dv;
    handedness = dot(_e497, _e498);
    let _e500 = handedness;
    let _e501 = handedness;
    let _e503 = dv;
    let _e504 = dv;
    if ((_e500 * _e501) <= (0.0000000001f * dot(_e503, _e504))) {
        let _e508 = (*n_17);
        return _e508;
    }
    let _e509 = (*sampleRGB);
    local_35 = ((_e509 * 2f) - vec3(1f));
    let _e515 = unnamed.emissionNormal[3u];
    let _e516 = local_35;
    let _e518 = (_e516.xy * _e515);
    local_35[0u] = _e518.x;
    local_35[1u] = _e518.y;
    let _e523 = tangent;
    let _e525 = local_35[0u];
    let _e527 = bitangent;
    let _e528 = handedness;
    let _e532 = local_35[1u];
    let _e535 = (*n_17);
    let _e537 = local_35[2u];
    param_224 = (((_e523 * _e525) + ((_e527 * sign(_e528)) * _e532)) + (_e535 * _e537));
    let _e540 = (*n_17);
    param_225 = _e540;
    let _e541 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_224), (&param_225));
    return _e541;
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
    var shadowSpread_1: f32;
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
    var phi_7006_: bool;
    var phi_7062_: bool;
    var phi_7167_: bool;
    var phi_7175_: bool;
    var phi_7187_: bool;
    var phi_7202_: bool;

    let _e603 = unnamed.baseFactor;
    let _e604 = albedo_1;
    base_7 = (_e603 * _e604);
    let _e607 = unnamed.emissionNormal;
    emission = _e607.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e609 = surfaceNormal_1;
    param_226 = _e609;
    param_227 = vec3<f32>(0f, 1f, 0f);
    let _e610 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_226), (&param_227));
    n_18 = _e610;
    let _e611 = world_1;
    let _e612 = dpdx(_e611);
    dpdx_5 = _e612;
    let _e613 = world_1;
    let _e614 = dpdy(_e613);
    dpdy_5 = _e614;
    let _e616 = gl_FragCoord_1[2u];
    let _e617 = dpdx(_e616);
    let _e619 = gl_FragCoord_1[2u];
    let _e620 = dpdy(_e619);
    depthSlope_2 = vec2<f32>(_e617, _e620);
    let _e623 = metalRoughOcclusion[3u];
    if (_e623 > 0.5f) {
        let _e625 = mapRegion;
        tile_3 = (_e625.zw * 0.5f);
        let _e628 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e628)));
        let _e633 = mapRegion;
        let _e635 = coord_1;
        let _e636 = tile_3;
        let _e638 = edge_4;
        let _e639 = edge_4;
        let _e640 = tile_3;
        let _e641 = edge_4;
        uv_8 = (_e633.xy + clamp((_e635 * _e636), _e638, max(_e639, (_e640 - _e641))));
        let _e646 = uv_8;
        let _e647 = textureSample(atlasTexture, atlasSampler, _e646);
        colorMap = _e647;
        let _e648 = colorMap;
        param_228 = _e648.xyz;
        let _e650 = srgbToLinear_u0028_vf3_u003b((&param_228));
        let _e652 = colorMap[3u];
        let _e657 = base_7;
        base_7 = (_e657 * vec4<f32>(_e650.x, _e650.y, _e650.z, _e652));
        let _e659 = uv_8;
        let _e661 = tile_3[0u];
        let _e664 = textureSample(atlasTexture, atlasSampler, (_e659 + vec2<f32>(_e661, 0f)));
        let _e665 = n_18;
        param_229 = _e665;
        param_230 = _e664.xyz;
        let _e667 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_229), (&param_230));
        n_18 = _e667;
        let _e668 = uv_8;
        let _e670 = tile_3[1u];
        let _e673 = textureSample(atlasTexture, atlasSampler, (_e668 + vec2<f32>(0f, _e670)));
        orm = _e673.xyz;
        let _e675 = uv_8;
        let _e676 = tile_3;
        let _e678 = textureSample(atlasTexture, atlasSampler, (_e675 + _e676));
        param_231 = _e678.xyz;
        let _e680 = srgbToLinear_u0028_vf3_u003b((&param_231));
        let _e681 = emission;
        emission = (_e681 * _e680);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e685 = unnamed.drawFiber[3u];
    isStrand = (_e685 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e687 = isStrand;
    if _e687 {
        let _e690 = unnamed.drawFiber[3u];
        if (_e690 > 1.5f) {
            let _e692 = surfaceNormal_1;
            param_232 = _e692;
            param_233 = vec3<f32>(0f, 1f, 0f);
            let _e693 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_232), (&param_233));
            local_36 = _e693;
        } else {
            let _e694 = dpdx_5;
            param_234 = _e694;
            let _e695 = dpdy_5;
            param_235 = _e695;
            let _e696 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_234), (&param_235));
            local_36 = _e696;
        }
        let _e697 = local_36;
        strand = _e697;
    }
    let _e699 = unnamed.drawScatter;
    scatter_2 = _e699.xyz;
    let _e702 = metalRoughOcclusion[0u];
    let _e704 = orm[2u];
    metallic_4 = clamp((_e702 * _e704), 0f, 1f);
    let _e708 = metalRoughOcclusion[1u];
    let _e710 = orm[1u];
    roughness_8 = clamp((_e708 * _e710), 0.045f, 1f);
    let _e714 = orm[0u];
    let _e716 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e714, _e716);
    let _e719 = unnamed.drawThin;
    thin = _e719.xyz;
    let _e724 = unnamed_1.weatherData[1i][3u];
    let _e725 = (_e724 > 0f);
    phi_7006_ = _e725;
    if !(_e725) {
        let _e729 = unnamed_1.weatherData[0i];
        let _e732 = unnamed_1.weatherData[0i];
        let _e737 = unnamed_1.weatherData[1i][0u];
        let _e742 = unnamed_1.weatherData[1i][1u];
        phi_7006_ = (((dot(_e729, _e732) + _e737) + _e742) > 0f);
    }
    let _e746 = phi_7006_;
    weather = _e746;
    if NO_WEATHER {
        weather = false;
    }
    let _e747 = weather;
    if _e747 {
        let _e748 = base_7;
        b_3 = _e748.xyz;
        let _e750 = surfaceNormal_1;
        param_236 = _e750;
        param_237 = vec3<f32>(0f, 1f, 0f);
        let _e751 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_236), (&param_237));
        let _e752 = b_3;
        param_238 = _e752;
        let _e753 = metallic_4;
        param_239 = _e753;
        let _e754 = roughness_8;
        param_240 = _e754;
        let _e755 = ao_3;
        param_241 = _e755;
        let _e756 = n_18;
        param_242 = _e756;
        param_243 = _e751;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243));
        let _e757 = param_238;
        b_3 = _e757;
        let _e758 = param_239;
        metallic_4 = _e758;
        let _e759 = param_240;
        roughness_8 = _e759;
        let _e760 = param_241;
        ao_3 = _e760;
        let _e761 = param_242;
        n_18 = _e761;
        let _e762 = b_3;
        base_7[0u] = _e762.x;
        base_7[1u] = _e762.y;
        base_7[2u] = _e762.z;
    }
    let _e769 = base_7;
    shadedBase = _e769.xyz;
    let _e771 = metallic_4;
    let _e773 = snowCover;
    let _e776 = scatter_2;
    scatter_2 = (_e776 * ((1f - _e771) * (1f - _e773)));
    let _e780 = unnamed.drawScatter[3u];
    let _e781 = (_e780 > 0f);
    phi_7062_ = _e781;
    if _e781 {
        let _e782 = scatter_2;
        phi_7062_ = any((_e782 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e786 = phi_7062_;
    isSoft = _e786;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e787 = surfaceNormal_1;
    param_244 = _e787;
    let _e788 = n_18;
    param_245 = _e788;
    let _e789 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    smoothNormal_1 = _e789;
    let _e790 = snowCover;
    if (_e790 > 0.5f) {
        isStrand = false;
    }
    let _e792 = isSoft;
    if _e792 {
        let _e795 = unnamed.drawScatter[3u];
        lightDepth = _e795;
        let _e796 = smoothNormal_1;
        let _e799 = unnamed.drawScatter[3u];
        shadowOffset = (_e796 * _e799);
    }
    let _e801 = isStrand;
    if _e801 {
        isSoft = false;
        let _e804 = unnamed.drawFiber[2u];
        lightDepth = _e804;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e805 = metallic_4;
    let _e807 = snowCover;
    let _e810 = thin;
    thin = (_e810 * ((1f - _e805) * (1f - _e807)));
    let _e812 = thin;
    translucent = any((_e812 > vec3<f32>(0f, 0f, 0f)));
    let _e815 = shadedBase;
    let _e816 = thin;
    let _e821 = shadedBase;
    shadedBase = (_e821 / max(vec3<f32>(1f, 1f, 1f), (_e815 * (vec3(1f) + _e816))));
    let _e823 = shadedBase;
    let _e824 = thin;
    farBase = (_e823 * _e824);
    let _e827 = unnamed.camera;
    let _e829 = world_1;
    param_246 = (_e827.xyz - _e829);
    let _e831 = n_18;
    param_247 = _e831;
    let _e832 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    v_11 = _e832;
    let _e834 = unnamed.sun;
    param_248 = _e834.xyz;
    param_249 = vec3<f32>(0f, 0f, 0f);
    let _e836 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
    l_7 = _e836;
    let _e837 = isStrand;
    if _e837 {
        let _e840 = unnamed.drawFiber[3u];
        if (_e840 > 1.5f) {
            let _e842 = strand;
            let _e843 = v_11;
            param_250 = (_e842 + (_e843 * 0.5f));
            let _e846 = strand;
            param_251 = _e846;
            let _e847 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
            local_37 = _e847;
        } else {
            let _e848 = v_11;
            let _e849 = strand;
            let _e850 = v_11;
            let _e851 = strand;
            param_252 = (_e848 - (_e849 * dot(_e850, _e851)));
            let _e855 = n_18;
            param_253 = _e855;
            let _e856 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
            local_37 = _e856;
        }
        let _e857 = local_37;
        n_18 = _e857;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7167_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e861 = unnamed_1.cascadeView[3u];
        phi_7167_ = (_e861 < 0.5f);
    }
    let _e864 = phi_7167_;
    phi_7175_ = _e864;
    if !(_e864) {
        let _e866 = n_18;
        let _e867 = l_7;
        phi_7175_ = (dot(_e866, _e867) > 0f);
    }
    let _e871 = phi_7175_;
    let _e872 = translucent;
    let _e874 = isSoft;
    let _e876 = isStrand;
    let _e877 = (((_e871 || _e872) || _e874) || _e876);
    phi_7187_ = _e877;
    if !(_e877) {
        let _e879 = debugView_u0028_();
        phi_7187_ = (_e879 == 9i);
    }
    let _e882 = phi_7187_;
    if _e882 {
        let _e883 = surfaceNormal_1;
        param_254 = _e883;
        let _e884 = n_18;
        param_255 = _e884;
        let _e885 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_254), (&param_255));
        let _e886 = translucent;
        phi_7202_ = _e886;
        if _e886 {
            let _e887 = n_18;
            let _e888 = l_7;
            phi_7202_ = (dot(_e887, _e888) < 0f);
        }
        let _e892 = phi_7202_;
        if _e892 {
            let _e895 = unnamed.drawThin[3u];
            local_38 = _e895;
        } else {
            local_38 = 0f;
        }
        param_256 = _e885;
        let _e896 = dpdx_5;
        param_257 = _e896;
        let _e897 = dpdy_5;
        param_258 = _e897;
        let _e898 = depthSlope_2;
        param_259 = _e898;
        let _e899 = local_38;
        param_260 = _e899;
        let _e900 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
        shadow_3 = _e900;
        let _e901 = shadow_3;
        if (_e901 > 0f) {
            let _e903 = isStrand;
            if _e903 {
                let _e904 = shadedBase;
                param_261 = _e904;
                let _e905 = roughness_8;
                param_262 = _e905;
                param_263 = 1f;
                let _e906 = strand;
                param_264 = _e906;
                let _e907 = v_11;
                param_265 = _e907;
                let _e908 = l_7;
                param_266 = _e908;
                let _e909 = shadow_3;
                param_267 = _e909;
                let _e910 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_261), (&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267));
                direct_1 = _e910;
            } else {
                let _e911 = isSoft;
                if _e911 {
                    let _e912 = shadedBase;
                    param_268 = _e912;
                    let _e913 = roughness_8;
                    param_269 = _e913;
                    param_270 = 1f;
                    let _e914 = scatter_2;
                    param_271 = _e914;
                    let _e915 = n_18;
                    param_272 = _e915;
                    let _e916 = smoothNormal_1;
                    param_273 = _e916;
                    let _e917 = v_11;
                    param_274 = _e917;
                    let _e918 = l_7;
                    param_275 = _e918;
                    let _e919 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_268), (&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275));
                    let _e920 = shadow_3;
                    param_276 = _e920;
                    let _e921 = scatter_2;
                    param_277 = _e921;
                    let _e922 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_276), (&param_277));
                    let _e923 = shadow_3;
                    direct_1 = (_e919 * (_e922 / vec3(_e923)));
                } else {
                    let _e927 = shadedBase;
                    param_278 = _e927;
                    let _e928 = metallic_4;
                    param_279 = _e928;
                    let _e929 = roughness_8;
                    param_280 = _e929;
                    param_281 = 1f;
                    let _e930 = n_18;
                    param_282 = _e930;
                    let _e931 = v_11;
                    param_283 = _e931;
                    let _e932 = l_7;
                    param_284 = _e932;
                    let _e933 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_278), (&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284));
                    direct_1 = _e933;
                }
            }
            let _e934 = translucent;
            if _e934 {
                let _e935 = farBase;
                let _e936 = n_18;
                let _e937 = l_7;
                let _e943 = direct_1;
                direct_1 = (_e943 + (_e935 * (0.96f * max(-(dot(_e936, _e937)), 0f))));
            }
            let _e947 = unnamed_1.skyLight[0i];
            let _e949 = shadow_3;
            let _e951 = direct_1;
            direct_1 = (_e951 * (_e947.xyz * _e949));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e956 = unnamed_1.localLights[0i][0u];
    clustered = (_e956 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e958 = clustered;
    if _e958 {
        let _e961 = unnamed_1.localLights[1i];
        grid_3 = _e961;
        let _e964 = unnamed_1.localLights[2i];
        slices = _e964;
        let _e965 = screenPosition;
        let _e968 = screenPosition[2u];
        ndc_7 = (_e965.xy / vec2(_e968));
        let _e971 = ndc_7;
        let _e975 = grid_3;
        let _e979 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e971 * 0.5f) + vec2(0.5f)) * _e975.xy)), vec2<f32>(0f, 0f), (_e979.xy - vec2(1f))));
        let _e985 = world_1;
        let _e987 = unnamed.camera;
        range_3 = length((_e985 - _e987.xyz));
        let _e991 = range_3;
        let _e993 = slices[0u];
        if (_e991 <= _e993) {
            local_39 = 0i;
        } else {
            let _e995 = range_3;
            let _e997 = slices[0u];
            let _e1001 = slices[1u];
            local_39 = i32(floor((log((_e995 / _e997)) * _e1001)));
        }
        let _e1005 = local_39;
        slice = _e1005;
        let _e1006 = slice;
        let _e1008 = grid_3[2u];
        if (_e1006 < i32(_e1008)) {
            let _e1011 = slice;
            let _e1013 = grid_3[1u];
            let _e1017 = tile_4[1u];
            let _e1020 = grid_3[0u];
            let _e1024 = tile_4[0u];
            cluster = ((((_e1011 * i32(_e1013)) + _e1017) * i32(_e1020)) + _e1024);
            let _e1027 = grid_3[3u];
            let _e1029 = cluster;
            param_285 = (i32(_e1027) + (_e1029 / 2i));
            let _e1032 = lightTexel_u0028_i1_u003b((&param_285));
            ranges = _e1032;
            let _e1033 = cluster;
            if ((_e1033 & 1i) == 0i) {
                let _e1036 = ranges;
                local_40 = _e1036.xy;
            } else {
                let _e1038 = ranges;
                local_40 = _e1038.zw;
            }
            let _e1040 = local_40;
            entry = _e1040;
            let _e1042 = entry[0u];
            first_2 = i32(_e1042);
            let _e1045 = entry[1u];
            count_5 = i32(_e1045);
        }
    }
    k_3 = 0i;
    loop {
        let _e1047 = k_3;
        let _e1048 = count_5;
        if (_e1047 < _e1048) {
            let _e1050 = first_2;
            let _e1051 = k_3;
            item = (_e1050 + _e1051);
            let _e1056 = unnamed_1.localLights[2i][2u];
            let _e1058 = item;
            param_286 = (i32(_e1056) + (_e1058 / 4i));
            let _e1061 = lightTexel_u0028_i1_u003b((&param_286));
            let _e1062 = item;
            let _e1063 = (_e1062 & 3i);
            i_7 = i32(select(select(select(_e1061[0i], _e1061[1i], (1i == _e1063)), _e1061[2i], (2i == _e1063)), _e1061[3i], (3i == _e1063)));
            let _e1079 = i_7;
            offset_14 = (4i * _e1079);
            let _e1081 = offset_14;
            param_287 = _e1081;
            let _e1082 = lightTexel_u0028_i1_u003b((&param_287));
            source = _e1082;
            let _e1083 = offset_14;
            param_288 = (_e1083 + 1i);
            let _e1085 = lightTexel_u0028_i1_u003b((&param_288));
            intensity_1 = _e1085;
            let _e1086 = intensity_1;
            if !(any((_e1086.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1091 = source;
            let _e1093 = world_1;
            delta_1 = (_e1091.xyz - _e1093);
            let _e1095 = delta_1;
            let _e1096 = delta_1;
            d2_ = dot(_e1095, _e1096);
            let _e1099 = source[3u];
            let _e1101 = source[3u];
            r2_ = (_e1099 * _e1101);
            let _e1103 = d2_;
            let _e1105 = d2_;
            let _e1106 = r2_;
            if ((_e1103 <= 0.00000000000000000001f) || (_e1105 >= _e1106)) {
                continue;
            }
            let _e1109 = delta_1;
            let _e1110 = d2_;
            toward = (_e1109 * inverseSqrt(_e1110));
            let _e1113 = n_18;
            let _e1114 = toward;
            let _e1117 = translucent;
            let _e1120 = isSoft;
            let _e1123 = isStrand;
            if ((((dot(_e1113, _e1114) <= 0f) && !(_e1117)) && !(_e1120)) && !(_e1123)) {
                continue;
            }
            let _e1126 = d2_;
            let _e1127 = r2_;
            ratio = (_e1126 / _e1127);
            let _e1129 = ratio;
            let _e1130 = ratio;
            cutoff = max(0f, (1f - (_e1129 * _e1130)));
            let _e1134 = cutoff;
            let _e1135 = cutoff;
            let _e1137 = d2_;
            attenuation = ((_e1134 * _e1135) / max(_e1137, 0.0001f));
            let _e1141 = intensity_1[3u];
            spot_1 = (_e1141 > 0.5f);
            let _e1143 = offset_14;
            param_289 = (_e1143 + 2i);
            let _e1145 = lightTexel_u0028_i1_u003b((&param_289));
            cone = _e1145;
            let _e1146 = offset_14;
            param_290 = (_e1146 + 3i);
            let _e1148 = lightTexel_u0028_i1_u003b((&param_290));
            settings_1 = _e1148;
            shadowSpread_1 = 1f;
            let _e1149 = spot_1;
            if _e1149 {
                let _e1150 = cone;
                let _e1152 = toward;
                angle = dot(_e1150.xyz, -(_e1152));
                let _e1155 = angle;
                let _e1157 = cone[3u];
                if (_e1155 <= _e1157) {
                    continue;
                }
                let _e1160 = settings_1[0u];
                let _e1162 = cone[3u];
                if (_e1160 > _e1162) {
                    let _e1165 = cone[3u];
                    let _e1167 = settings_1[0u];
                    let _e1168 = angle;
                    let _e1170 = attenuation;
                    attenuation = (_e1170 * smoothstep(_e1165, _e1167, _e1168));
                }
                let _e1173 = cone[3u];
                let _e1175 = cone[3u];
                let _e1181 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1173 * _e1175)))) / max(0.001f, _e1181));
                let _e1184 = shadowSpread_1;
                if (_e1184 > 1f) {
                    let _e1186 = shadowSpread_1;
                    let _e1187 = angle;
                    shadowSpread_1 = max(1f, (_e1186 * _e1187));
                }
            }
            seen_1 = 1f;
            let _e1191 = settings_1[1u];
            if (_e1191 > 0.5f) {
                let _e1193 = d2_;
                let _e1196 = settings_1[1u];
                param_291 = _e1196;
                let _e1197 = spot_1;
                param_292 = _e1197;
                let _e1198 = source;
                param_293 = _e1198.xyz;
                let _e1200 = toward;
                param_294 = _e1200;
                param_295 = sqrt(_e1193);
                let _e1201 = shadowSpread_1;
                param_296 = _e1201;
                let _e1202 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_291), (&param_292), (&param_293), (&param_294), (&param_295), (&param_296));
                seen_1 = _e1202;
            }
            let _e1203 = seen_1;
            let _e1204 = attenuation;
            attenuation = (_e1204 * _e1203);
            let _e1206 = isStrand;
            if _e1206 {
                let _e1207 = shadedBase;
                param_297 = _e1207;
                let _e1208 = roughness_8;
                param_298 = _e1208;
                let _e1210 = settings_1[3u];
                param_299 = _e1210;
                let _e1211 = strand;
                param_300 = _e1211;
                let _e1212 = v_11;
                param_301 = _e1212;
                let _e1213 = toward;
                param_302 = _e1213;
                let _e1214 = seen_1;
                param_303 = _e1214;
                let _e1215 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                reflected = _e1215;
            } else {
                let _e1216 = isSoft;
                if _e1216 {
                    let _e1217 = shadedBase;
                    param_304 = _e1217;
                    let _e1218 = roughness_8;
                    param_305 = _e1218;
                    let _e1220 = settings_1[3u];
                    param_306 = _e1220;
                    let _e1221 = scatter_2;
                    param_307 = _e1221;
                    let _e1222 = n_18;
                    param_308 = _e1222;
                    let _e1223 = smoothNormal_1;
                    param_309 = _e1223;
                    let _e1224 = v_11;
                    param_310 = _e1224;
                    let _e1225 = toward;
                    param_311 = _e1225;
                    let _e1226 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310), (&param_311));
                    let _e1227 = seen_1;
                    param_312 = _e1227;
                    let _e1228 = scatter_2;
                    param_313 = _e1228;
                    let _e1229 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_312), (&param_313));
                    let _e1230 = seen_1;
                    reflected = (_e1226 * (_e1229 / vec3(max(_e1230, 0.00001f))));
                } else {
                    let _e1235 = shadedBase;
                    param_314 = _e1235;
                    let _e1236 = metallic_4;
                    param_315 = _e1236;
                    let _e1237 = roughness_8;
                    param_316 = _e1237;
                    let _e1239 = settings_1[3u];
                    param_317 = _e1239;
                    let _e1240 = n_18;
                    param_318 = _e1240;
                    let _e1241 = v_11;
                    param_319 = _e1241;
                    let _e1242 = toward;
                    param_320 = _e1242;
                    let _e1243 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_314), (&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320));
                    reflected = _e1243;
                }
            }
            let _e1244 = translucent;
            if _e1244 {
                let _e1245 = farBase;
                let _e1246 = n_18;
                let _e1247 = toward;
                let _e1253 = reflected;
                reflected = (_e1253 + (_e1245 * (0.96f * max(-(dot(_e1246, _e1247)), 0f))));
            }
            let _e1255 = reflected;
            let _e1256 = intensity_1;
            let _e1259 = attenuation;
            let _e1262 = direct_1;
            direct_1 = (_e1262 + ((_e1255 * _e1256.xyz) * (_e1259 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1264 = k_3;
            k_3 = (_e1264 + 1i);
        }
    }
    let _e1266 = isStrand;
    if _e1266 {
        let _e1267 = roughness_8;
        local_41 = max(_e1267, 0.8f);
    } else {
        let _e1269 = roughness_8;
        local_41 = _e1269;
    }
    let _e1270 = shadedBase;
    param_321 = _e1270;
    let _e1271 = metallic_4;
    param_322 = _e1271;
    let _e1272 = local_41;
    param_323 = _e1272;
    let _e1273 = ao_3;
    param_324 = _e1273;
    let _e1274 = n_18;
    param_325 = _e1274;
    let _e1275 = v_11;
    param_326 = _e1275;
    let _e1276 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327));
    let _e1277 = param_327;
    reflection_2 = _e1277;
    ambient_1 = _e1276;
    let _e1278 = translucent;
    if _e1278 {
        let _e1279 = n_18;
        let _e1281 = farBase;
        param_328 = _e1281;
        param_329 = 0f;
        param_330 = 1f;
        let _e1282 = ao_3;
        param_331 = _e1282;
        param_332 = -(_e1279);
        let _e1283 = v_11;
        param_333 = _e1283;
        let _e1284 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334));
        let _e1285 = param_334;
        mirrored = _e1285;
        behind_1 = _e1284;
        let _e1286 = behind_1;
        let _e1287 = mirrored;
        let _e1289 = ambient_1;
        ambient_1 = (_e1289 + (_e1286 - _e1287));
    }
    let _e1291 = shadedBase;
    param_335 = _e1291;
    let _e1292 = metallic_4;
    param_336 = _e1292;
    let _e1293 = ao_3;
    param_337 = _e1293;
    let _e1294 = n_18;
    param_338 = _e1294;
    let _e1295 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_335), (&param_336), (&param_337), (&param_338));
    flash_1 = _e1295;
    let _e1296 = debugView_u0028_();
    view_1 = _e1296;
    let _e1297 = view_1;
    if (_e1297 != 0i) {
        let _e1299 = direct_1;
        let _e1300 = flash_1;
        let _e1304 = unnamed.sun[3u];
        let _e1306 = ambient_1;
        let _e1307 = reflection_2;
        let _e1311 = unnamed.sun[3u];
        let _e1313 = reflection_2;
        let _e1316 = unnamed.sun[3u];
        let _e1318 = view_1;
        param_339 = _e1318;
        let _e1319 = base_7;
        param_340 = _e1319.xyz;
        let _e1321 = n_18;
        param_341 = _e1321;
        let _e1322 = roughness_8;
        param_342 = _e1322;
        param_343 = ((_e1299 + _e1300) * _e1304);
        param_344 = ((_e1306 - _e1307) * _e1311);
        param_345 = (_e1313 * _e1316);
        let _e1323 = shadow_3;
        param_346 = _e1323;
        let _e1324 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
        return _e1324;
    }
    let _e1325 = flash_1;
    let _e1326 = ambient_1;
    ambient_1 = (_e1326 + _e1325);
    let _e1328 = direct_1;
    let _e1329 = ambient_1;
    let _e1331 = emission;
    param_347 = ((_e1328 + _e1329) + _e1331);
    let _e1333 = applyHaze_u0028_vf3_u003b((&param_347));
    let _e1336 = unnamed.sun[3u];
    radiance = (_e1333 * _e1336);
    let _e1339 = surfaceMode[1u];
    if (_e1339 > 0.5f) {
        let _e1341 = radiance;
        let _e1344 = clamp(_e1341, vec3(0f), vec3(65504f));
        let _e1346 = base_7[3u];
        return vec4<f32>(_e1344.x, _e1344.y, _e1344.z, _e1346);
    }
    let _e1351 = radiance;
    param_348 = _e1351;
    let _e1352 = linearToSrgb_u0028_vf3_u003b((&param_348));
    let _e1354 = base_7[3u];
    return vec4<f32>(_e1352.x, _e1352.y, _e1352.z, _e1354);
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
    var phi_7959_: bool;
    var phi_8356_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e479 = gl_FragCoord_1;
    let _e482 = unnamed.pixelToNdc;
    let _e486 = unnamed.pixelToNdc;
    let _e488 = ((_e479.xy * _e482.xy) + _e486.zw);
    let _e491 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e488.x, _e488.y, 1f, _e491);
    let _e496 = unnamed.drawMaterial;
    surfaceMode = _e496;
    let _e498 = unnamed.drawFactors;
    metalRoughOcclusion = _e498;
    let _e500 = unnamed.drawRegion;
    mapRegion = _e500;
    let _e502 = surfaceMode[0u];
    kind = _e502;
    let _e503 = kind;
    if (_e503 == 8f) {
        let _e505 = physicalColor_u0028_();
        pixel = _e505;
        let _e506 = debugView_u0028_();
        if (_e506 == 0i) {
            let _e508 = softEdge_u0028_();
            let _e510 = pixel[3u];
            pixel[3u] = (_e510 * _e508);
        }
        return;
    }
    let _e513 = world_1;
    let _e515 = unnamed.camera;
    path_1 = (_e513 - _e515.xyz);
    let _e518 = path_1;
    dist_1 = max(0.001f, length(_e518));
    let _e521 = path_1;
    let _e522 = dist_1;
    ray_1 = (_e521 / vec3(_e522));
    let _e525 = ray_1;
    let _e527 = unnamed.sun;
    light_8 = max(0f, dot(_e525, _e527.xyz));
    let _e531 = screenPosition;
    let _e534 = screenPosition[2u];
    ndc_8 = (_e531.xy / vec2(_e534));
    let _e537 = debugView_u0028_();
    view_2 = _e537;
    let _e538 = kind;
    if (_e538 == 7f) {
        let _e540 = view_2;
        if (_e540 == 0i) {
            let _e542 = ray_1;
            param_349 = _e542;
            let _e543 = light_8;
            param_350 = _e543;
            let _e544 = sky_u0028_vf3_u003b_f1_u003b((&param_349), (&param_350));
            param_351 = _e544;
            let _e545 = ndc_8;
            param_352 = _e545;
            let _e546 = grade_u0028_vf3_u003b_vf2_u003b((&param_351), (&param_352));
            local_42 = vec4<f32>(_e546.x, _e546.y, _e546.z, 1f);
        } else {
            let _e551 = view_2;
            let _e552 = (_e551 == 5i);
            phi_7959_ = _e552;
            if !(_e552) {
                let _e554 = view_2;
                let _e556 = view_2;
                phi_7959_ = ((_e554 > 9i) && (_e556 != 12i));
            }
            let _e560 = phi_7959_;
            if _e560 {
                let _e561 = view_2;
                param_353 = _e561;
                param_354 = vec3<f32>(0f, 0f, 0f);
                param_355 = vec3<f32>(0f, 0f, 0f);
                param_356 = 1f;
                param_357 = vec3<f32>(0f, 0f, 0f);
                param_358 = vec3<f32>(0f, 0f, 0f);
                param_359 = vec3<f32>(0f, 0f, 0f);
                param_360 = 1f;
                let _e562 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360));
                local_43 = _e562;
            } else {
                local_43 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e563 = local_43;
            local_42 = _e563;
        }
        let _e564 = local_42;
        pixel = _e564;
        return;
    }
    let _e565 = albedo_1;
    let _e566 = coord_1;
    let _e567 = textureSample(atlasTexture, atlasSampler, _e566);
    base_8 = (_e565 * _e567);
    let _e569 = surfaceNormal_1;
    n_19 = normalize(_e569);
    let _e572 = unnamed.sun;
    let _e574 = ray_1;
    h_6 = normalize((_e572.xyz - _e574));
    let _e577 = base_8;
    rgb = _e577.xyz;
    let _e579 = world_1;
    let _e580 = dpdx(_e579);
    let _e581 = world_1;
    let _e582 = dpdy(_e581);
    let _e584 = gl_FragCoord_1[2u];
    let _e585 = dpdx(_e584);
    let _e587 = gl_FragCoord_1[2u];
    let _e588 = dpdy(_e587);
    let _e590 = n_19;
    param_361 = _e590;
    param_362 = _e580;
    param_363 = _e582;
    param_364 = vec2<f32>(_e585, _e588);
    param_365 = 0f;
    let _e591 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
    shadow_4 = _e591;
    let _e592 = n_19;
    let _e594 = unnamed.sun;
    daylight = max(0f, dot(_e592, _e594.xyz));
    let _e598 = view_2;
    if (_e598 != 0i) {
        let _e601 = n_19[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e601))));
        let _e606 = rgb;
        param_366 = _e606;
        let _e607 = srgbToLinear_u0028_vf3_u003b((&param_366));
        let _e608 = rgb;
        let _e610 = daylight;
        let _e612 = shadow_4;
        param_367 = clamp((((_e608 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e610) * _e612), vec3(0f), vec3(1f));
        let _e617 = srgbToLinear_u0028_vf3_u003b((&param_367));
        let _e618 = rgb;
        let _e619 = skyTerm;
        param_368 = clamp((_e618 * _e619), vec3(0f), vec3(1f));
        let _e624 = srgbToLinear_u0028_vf3_u003b((&param_368));
        let _e625 = view_2;
        param_369 = _e625;
        param_370 = _e607;
        let _e626 = n_19;
        param_371 = _e626;
        param_372 = 1f;
        param_373 = _e617;
        param_374 = _e624;
        param_375 = vec3<f32>(0f, 0f, 0f);
        let _e627 = shadow_4;
        param_376 = _e627;
        let _e628 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375), (&param_376));
        pixel = _e628;
        return;
    }
    let _e631 = unnamed.camera[3u];
    time_3 = _e631;
    let _e632 = world_1;
    let _e635 = world_1[1u];
    plane_13 = (_e632.xz + (vec2<f32>(0.371f, 1.033f) * _e635));
    let _e638 = plane_13;
    param_377 = floor((_e638 * 24f));
    let _e641 = hash21_u0028_vf2_u003b((&param_377));
    detail = (_e641 - 0.5f);
    let _e643 = plane_13;
    param_378 = (_e643 * 2.4f);
    let _e645 = noise2_u0028_vf2_u003b((&param_378));
    mottling = (_e645 - 0.5f);
    let _e647 = detail;
    let _e650 = mottling;
    local_44 = ((1f + (0.094f * _e647)) + (0.115f * _e650));
    let _e653 = world_1;
    let _e655 = unnamed.drawFlash;
    flashDist = length((_e653 - _e655.xyz));
    let _e661 = unnamed.drawFlash[3u];
    let _e662 = flashDist;
    let _e663 = flashDist;
    heat = (_e661 / (1f + ((_e662 * _e663) * 0.11f)));
    let _e668 = kind;
    if (_e668 == 2f) {
        let _e670 = world_1;
        p_15 = _e670.xz;
        let _e672 = p_15;
        let _e674 = time_3;
        let _e676 = time_3;
        param_379 = ((_e672 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e674 * 0.55f), (_e676 * 0.87f)));
        let _e680 = noise2_u0028_vf2_u003b((&param_379));
        wave_1 = _e680;
        let _e682 = p_15[1u];
        let _e685 = p_15[0u];
        let _e688 = time_3;
        swell = sin((((_e682 * 5f) + (_e685 * 2.1f)) + (_e688 * 2.4f)));
        let _e692 = swell;
        let _e694 = wave_1;
        let _e698 = wave_1;
        let _e701 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e692) + (0.14f * (_e694 - 0.5f))), 1f, ((0.21f * (_e698 - 0.5f)) + (0.038f * _e701))));
        let _e706 = ray_1;
        let _e707 = wn;
        r_4 = reflect(_e706, _e707);
        let _e709 = wn;
        let _e710 = ray_1;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e709, -(_e710)), 0f, 1f)), 3f)));
        let _e718 = r_4;
        let _e720 = unnamed.sun;
        glint = pow(max(dot(_e718, _e720.xyz), 0f), 138f);
        let _e725 = rgb;
        let _e726 = wave_1;
        let _e731 = unnamed.fog;
        let _e734 = r_4[1u];
        let _e739 = fresnel_1;
        c_10 = mix((_e725 * (0.63f + (_e726 * 0.17f))), mix(_e731.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e734 * 1.9f), 0f, 1f))), vec3(_e739));
        let _e742 = c_10;
        let _e743 = shadow_4;
        let _e747 = glint;
        let _e749 = light_8;
        let _e754 = shadow_4;
        c_10 = ((_e742 * (0.55f + (0.45f * _e743))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e747 * 2.1f) + (0.22f * pow(_e749, 9f)))) * _e754));
    } else {
        let _e757 = kind;
        if (_e757 == 3f) {
            let _e759 = rgb;
            c_10 = ((_e759 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e762 = kind;
            if (_e762 == 5f) {
                let _e764 = rgb;
                let _e765 = shadow_4;
                let _e769 = heat;
                c_10 = ((_e764 * (0.76f + (0.24f * _e765))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e769) * 0.93f));
            } else {
                let _e773 = kind;
                if (_e773 == 6f) {
                    let _e775 = plane_13;
                    param_380 = (_e775 * vec2<f32>(3f, 29f));
                    let _e777 = noise2_u0028_vf2_u003b((&param_380));
                    let _e780 = local_44;
                    local_44 = (_e780 + (0.13f * (_e777 - 0.5f)));
                }
                let _e783 = n_19[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e783))));
                let _e789 = world_1[1u];
                let _e793 = ambient_2;
                ambient_2 = (_e793 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e789))));
                let _e795 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e795);
                let _e797 = kind;
                if (_e797 == 1f) {
                    let _e799 = light_8;
                    let _e802 = direct_2;
                    direct_2 = (_e802 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e799, 3.5f)));
                    let _e804 = ambient_2;
                    ambient_2 = (_e804 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e806 = ray_1;
                let _e808 = n_19;
                let _e812 = dist_1;
                let _e816 = ambient_2;
                ambient_2 = (_e816 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e806), _e808), 0f)) * (1f - smoothstep(1f, 8f, _e812))));
                let _e818 = rgb;
                let _e819 = ambient_2;
                let _e820 = shadow_4;
                let _e821 = direct_2;
                let _e825 = local_44;
                c_10 = ((_e818 * (_e819 + (_e821 * _e820))) * _e825);
                let _e827 = kind;
                let _e828 = (_e827 == 4f);
                phi_8356_ = _e828;
                if _e828 {
                    let _e830 = n_19[1u];
                    phi_8356_ = (_e830 > 0.8f);
                }
                let _e833 = phi_8356_;
                if _e833 {
                    let _e834 = world_1;
                    param_381 = (_e834.xz * 0.54f);
                    let _e837 = noise2_u0028_vf2_u003b((&param_381));
                    let _e838 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e837 + (_e838 * 0.16f)));
                    let _e842 = n_19;
                    let _e843 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e842, _e843)))), 3f);
                    let _e849 = wet_1;
                    let _e852 = c_10;
                    c_10 = (_e852 * (1f - (0.23f * _e849)));
                    let _e854 = wet_1;
                    let _e856 = sheen;
                    let _e858 = detail;
                    let _e862 = c_10;
                    c_10 = (_e862 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e854) * _e856) * (0.75f + (_e858 * 0.32f))));
                    let _e864 = shadow_4;
                    let _e866 = n_19;
                    let _e867 = h_6;
                    let _e869 = mottling;
                    let _e875 = wet_1;
                    let _e879 = c_10;
                    c_10 = (_e879 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e864) * pow(max((dot(_e866, _e867) + (0.022f * _e869)), 0f), 74f)) * (0.1f + (0.64f * _e875))));
                }
                let _e881 = heat;
                let _e882 = rgb;
                let _e886 = c_10;
                c_10 = (_e886 + (((_e882 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e881) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e888 = shadow_4;
                let _e890 = ray_1;
                let _e891 = n_19;
                let _e898 = light_8;
                let _e900 = c_10;
                c_10 = (_e900 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e888) * pow(max((1f - abs(dot(_e890, _e891))), 0f), 3f)) * _e898));
            }
        }
    }
    let _e904 = unnamed.fog[3u];
    let _e906 = dist_1;
    let _e911 = world_1[1u];
    air_1 = (1f - exp(((-(_e904) * max(0f, (_e906 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e911 * 0.05f)), 0f, 1f))))));
    let _e920 = light_8;
    param_382 = _e920;
    let _e921 = hazeColor_u0028_f1_u003b((&param_382));
    airColor_1 = _e921;
    let _e922 = c_10;
    let _e923 = airColor_1;
    let _e924 = air_1;
    c_10 = mix(_e922, _e923, vec3(_e924));
    let _e927 = light_8;
    param_383 = _e927;
    let _e928 = hazeGlow_u0028_f1_u003b((&param_383));
    let _e929 = air_1;
    let _e932 = c_10;
    c_10 = (_e932 + (_e928 * (_e929 + 0.055f)));
    let _e934 = c_10;
    param_384 = _e934;
    let _e935 = ndc_8;
    param_385 = _e935;
    let _e936 = grade_u0028_vf3_u003b_vf2_u003b((&param_384), (&param_385));
    let _e938 = base_8[3u];
    let _e939 = softEdge_u0028_();
    pixel = vec4<f32>(_e936.x, _e936.y, _e936.z, (_e938 * _e939));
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
