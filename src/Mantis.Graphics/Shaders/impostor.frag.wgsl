struct ImpostorPoint {
    color: vec3<f32>,
    alpha: f32,
    normal: vec3<f32>,
    material: vec4<f32>,
    reach: f32,
}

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
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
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

struct FragmentOutput {
    @location(0) member: vec4<f32>,
    @builtin(frag_depth) member_1: f32,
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
var<private> world: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
var<private> surfaceNormal: vec3<f32>;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceMode: vec4<f32>;
var<private> coord: vec2<f32>;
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
var<private> albedo: vec4<f32>;
var<private> cardWorld_1: vec3<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> mapRegion: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> bakedMaterial: vec4<f32>;
var<private> instanceTint_1: vec3<f32>;
var<private> turn0_1: vec4<f32>;
var<private> turn1_1: vec4<f32>;
var<private> turn2_1: vec4<f32>;
var<private> swayed_1: vec3<f32>;
var<private> pixel: vec4<f32>;
var<private> cardPoint_1: vec3<f32>;
@group(2) @binding(20)
var impostorSurfaceTexture: texture_2d<f32>;
@group(2) @binding(21)
var impostorSurfaceSampler: sampler;
@group(2) @binding(18)
var impostorColorTexture: texture_2d<f32>;
@group(2) @binding(19)
var impostorColorSampler: sampler;
var<private> cardAutumn_1: vec4<f32>;
var<private> viewColumns_1: vec4<f32>;
@group(2) @binding(22)
var impostorMaterialTexture: texture_2d<f32>;
@group(2) @binding(23)
var impostorMaterialSampler: sampler;
var<private> viewRows_1: vec4<f32>;
var<private> cardEye_1: vec4<f32>;
var<private> view0_1: vec4<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;
var<private> cardLift: f32;
var<private> gl_FragDepth: f32 = 0f;

fn softEdge_u0028_() -> f32 {
    var reach: f32;
    var ndc: vec2<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var behind: vec3<f32>;
    var gap: f32;
    var local: f32;

    let _e360 = screenPosition[3u];
    reach = _e360;
    let _e361 = reach;
    if (_e361 <= 0f) {
        return 1f;
    }
    let _e363 = screenPosition;
    let _e366 = screenPosition[2u];
    ndc = (_e363.xy / vec2(_e366));
    let _e369 = ndc;
    uv = ((_e369 * 0.5f) + vec2(0.5f));
    let _e374 = uv[1u];
    uv[1u] = (1f - _e374);
    let _e377 = uv;
    let _e378 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e377, 0f);
    d = _e378.x;
    let _e380 = d;
    if (_e380 <= 0f) {
        return 1f;
    }
    let _e383 = unnamed_1.cameraInverse;
    let _e384 = ndc;
    let _e385 = d;
    hit = (_e383 * vec4<f32>(_e384.x, _e384.y, _e385, 1f));
    let _e391 = hit[3u];
    let _e392 = hit;
    let _e395 = (_e392.xyz / vec3(_e391));
    hit[0u] = _e395.x;
    hit[1u] = _e395.y;
    hit[2u] = _e395.z;
    let _e402 = hit;
    let _e404 = world;
    behind = (_e402.xyz - _e404);
    let _e406 = behind;
    let _e407 = world;
    let _e409 = unnamed.camera;
    if (dot(_e406, (_e407 - _e409.xyz)) > 0f) {
        let _e414 = behind;
        local = length(_e414);
    } else {
        local = 0f;
    }
    let _e416 = local;
    gap = _e416;
    let _e417 = reach;
    let _e418 = gap;
    return smoothstep(0f, _e417, _e418);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e352 = surfaceMode[3u];
    return i32(_e352);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e352 = (*c);
    (*c) = clamp(_e352, vec3(0f), vec3(1f));
    let _e356 = (*c);
    let _e361 = (*c);
    let _e363 = (*c);
    return select(((pow(_e356, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e361 * 12.92f), (_e363 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e352 = (*c_1);
    let _e358 = (*c_1);
    let _e361 = (*c_1);
    return select(pow(((_e352 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e358 / vec3(12.92f)), (_e361 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e354 = unnamed_1.hazeColors[1i];
    let _e356 = (*light);
    let _e359 = (*light);
    return (_e354.xyz * ((0.42f * pow(_e356, 38f)) + (0.29f * pow(_e359, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e355 = unnamed.sun;
    let _e358 = unnamed.sun;
    if (dot(_e355.xyz, _e358.xyz) > 0.00000000000000000001f) {
        let _e362 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e362, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e366 = local_1;
    away = _e366;
    let _e368 = unnamed.fog;
    let _e372 = unnamed_1.hazeColors[0i];
    let _e374 = away;
    return mix(_e368.xyz, _e372.xyz, vec3(_e374));
}

fn applyHaze_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param: f32;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e362 = unnamed.fog[3u];
    if (_e362 <= 0f) {
        let _e364 = (*c_2);
        return _e364;
    }
    let _e365 = world;
    let _e367 = unnamed.camera;
    path = (_e365 - _e367.xyz);
    let _e370 = path;
    dist = length(_e370);
    let _e372 = path;
    let _e373 = dist;
    let _e378 = unnamed.sun;
    light_2 = max(0f, dot((_e372 / vec3(max(_e373, 0.001f))), _e378.xyz));
    let _e384 = unnamed.fog[3u];
    let _e386 = dist;
    let _e391 = world[1u];
    air = (1f - exp(((-(_e384) * max(0f, (_e386 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e391 * 0.05f)), 0f, 1f))))));
    let _e400 = light_2;
    param = _e400;
    let _e401 = hazeColor_u0028_f1_u003b((&param));
    let _e402 = light_2;
    param_1 = _e402;
    let _e403 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e401 + _e403);
    let _e405 = (*c_2);
    let _e406 = airColor;
    param_2 = _e406;
    let _e407 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e408 = air;
    return mix(_e405, _e407, vec3(_e408));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e355 = unnamed_1.bakedLight[0i];
    let _e358 = (*x);
    let _e359 = (*y);
    let _e362 = textureLoad(environmentMapTexture, (vec2<i32>(_e355.xy) + vec2<i32>(_e358, _e359)), 0i);
    return _e362;
}

fn nearestProbe_u0028_vf3_u003b(n: ptr<function, vec3<f32>>) -> vec3<f32> {
    var count: vec3<i32>;
    var cell: vec3<f32>;
    var last: vec3<f32>;
    var beyond: vec3<f32>;
    var at: vec3<i32>;
    var columns: i32;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var param_3: i32;
    var param_4: i32;
    var across: vec4<f32>;
    var light_3: vec3<f32>;
    var param_5: i32;
    var param_6: i32;
    var param_7: i32;
    var param_8: i32;
    var param_9: i32;
    var param_10: i32;
    var param_11: vec3<f32>;
    var phi_5021_: bool;
    var phi_5028_: bool;

    let _e374 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e374.xyz);
    phi_5021_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e381 = unnamed_1.bakedLight[0i][2u];
        phi_5021_ = (_e381 < 0.5f);
    }
    let _e384 = phi_5021_;
    phi_5028_ = _e384;
    if !(_e384) {
        let _e387 = count[0u];
        phi_5028_ = (_e387 < 1i);
    }
    let _e390 = phi_5028_;
    if _e390 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e391 = world;
    let _e394 = unnamed_1.bakedLight[1i];
    let _e399 = unnamed_1.bakedLight[2i];
    cell = ((_e391 - _e394.xyz) / _e399.xyz);
    let _e402 = count;
    last = vec3<f32>((_e402 - vec3(1i)));
    let _e406 = cell;
    let _e408 = cell;
    let _e409 = last;
    beyond = max(-(_e406), (_e408 - _e409));
    let _e413 = beyond[0u];
    let _e415 = beyond[1u];
    let _e417 = beyond[2u];
    if (max(_e413, max(_e415, _e417)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e421 = cell;
    let _e425 = last;
    at = vec3<i32>(clamp(floor((_e421 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e425));
    let _e431 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e431) / 8i);
    let _e435 = at[2u];
    let _e437 = count[1u];
    let _e440 = at[1u];
    let _e443 = count[0u];
    let _e446 = at[0u];
    index = ((((_e435 * _e437) + _e440) * _e443) + _e446);
    let _e448 = index;
    let _e449 = columns;
    x_1 = ((_e448 - (i32(floor((f32(_e448) / f32(_e449)))) * _e449)) * 8i);
    let _e461 = unnamed_1.bakedLight[1i][3u];
    let _e463 = index;
    let _e464 = columns;
    y_1 = (i32(_e461) + ((_e463 / _e464) * 9i));
    let _e468 = x_1;
    param_3 = (_e468 + 3i);
    let _e470 = y_1;
    param_4 = _e470;
    let _e471 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e471.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e474 = (*n);
    across = vec4<f32>(1f, _e474.x, _e474.y, _e474.z);
    let _e479 = x_1;
    param_5 = _e479;
    let _e480 = y_1;
    param_6 = _e480;
    let _e481 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e482 = across;
    let _e484 = x_1;
    param_7 = (_e484 + 1i);
    let _e486 = y_1;
    param_8 = _e486;
    let _e487 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e488 = across;
    let _e490 = x_1;
    param_9 = (_e490 + 2i);
    let _e492 = y_1;
    param_10 = _e492;
    let _e493 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e494 = across;
    light_3 = vec3<f32>(dot(_e481, _e482), dot(_e487, _e488), dot(_e493, _e494));
    let _e497 = light_3;
    let _e501 = unnamed_1.skyLight[1i];
    let _e506 = unnamed.sun[3u];
    param_11 = ((max(_e497, vec3<f32>(0f, 0f, 0f)) * _e501.xyz) * _e506);
    let _e508 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e508;
}

fn debugDraw_u0028_() -> i32 {
    let _e352 = surfaceMode[2u];
    return i32(_e352);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_12: vec3<f32>;
    var id: u32;
    var param_13: vec3<f32>;
    var param_14: vec3<f32>;
    var param_15: vec3<f32>;
    var param_16: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e366 = (*view);
    if (_e366 == 1i) {
        let _e368 = (*base);
        param_12 = _e368;
        let _e369 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e369;
    } else {
        let _e370 = (*view);
        if (_e370 == 2i) {
            let _e372 = (*n_1);
            c_3 = clamp(((_e372 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e379 = (*view);
            if (_e379 == 3i) {
                let _e381 = (*roughness);
                c_3 = vec3(_e381);
            } else {
                let _e383 = (*view);
                if (_e383 == 4i) {
                    let _e385 = world;
                    let _e387 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e385, _e387.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e396 = (*view);
                    if (_e396 == 5i) {
                        let _e398 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e398 + 1i)) * 10368889u) & 16777215u);
                        let _e403 = id;
                        let _e407 = id;
                        let _e412 = id;
                        c_3 = (vec3<f32>(f32((_e403 >> u32(16i))), f32(((_e407 >> u32(8i)) & 255u)), f32((_e412 & 255u))) / vec3(255f));
                    } else {
                        let _e418 = (*view);
                        if (_e418 == 6i) {
                            let _e420 = (*direct);
                            param_13 = _e420;
                            let _e421 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e421;
                        } else {
                            let _e422 = (*view);
                            if (_e422 == 7i) {
                                let _e424 = (*indirect);
                                param_14 = _e424;
                                let _e425 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e425;
                            } else {
                                let _e426 = (*view);
                                if (_e426 == 8i) {
                                    let _e428 = (*reflection);
                                    param_15 = _e428;
                                    let _e429 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e429;
                                } else {
                                    let _e430 = (*view);
                                    if (_e430 == 9i) {
                                        let _e432 = (*shadow);
                                        c_3 = vec3(_e432);
                                    } else {
                                        let _e434 = (*view);
                                        if (_e434 == 12i) {
                                            let _e436 = (*n_1);
                                            param_16 = _e436;
                                            let _e437 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e437;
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
    let _e438 = c_3;
    return vec4<f32>(_e438.x, _e438.y, _e438.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e357 = unnamed_1.rainMap[2i][1u];
    side = i32(_e357);
    let _e359 = side;
    let _e361 = (*at_1);
    (*at_1) = (_e361 & vec2((_e359 - 1i)));
    let _e364 = (*layer);
    let _e365 = side;
    let _e371 = (*at_1)[0u];
    let _e376 = (*at_1)[1u];
    let _e378 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e364 * (_e365 >> u32(2i)))) + (_e371 >> u32(2i))), _e376), 0i);
    let _e380 = (*at_1)[0u];
    let _e381 = (_e380 & 3i);
    return select(select(select(_e378[0i], _e378[1i], (1i == _e381)), _e378[2i], (2i == _e381)), _e378[3i], (3i == _e381));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_1: ptr<function, i32>) -> f32 {
    var local_2: f32;
    var window: vec4<f32>;
    var at_2: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var above: vec4<f32>;
    var param_17: vec2<i32>;
    var param_18: i32;
    var param_19: vec2<i32>;
    var param_20: i32;
    var param_21: vec2<i32>;
    var param_22: i32;
    var param_23: vec2<i32>;
    var param_24: i32;
    var covered: vec4<f32>;
    var phi_3263_: bool;

    let _e372 = (*layer_1);
    if (_e372 == 0i) {
        let _e377 = unnamed_1.rainMap[2i][2u];
        local_2 = _e377;
    } else {
        let _e381 = unnamed_1.rainMap[2i][3u];
        local_2 = _e381;
    }
    let _e382 = local_2;
    if (_e382 < 0.5f) {
        return 0f;
    }
    let _e384 = (*layer_1);
    let _e387 = unnamed_1.rainMap[_e384];
    window = _e387;
    let _e388 = (*p);
    let _e390 = window;
    let _e393 = (*p)[1u];
    let _e399 = unnamed_1.rainMap[2i][0u];
    let _e402 = (*n_2);
    at_2 = ((((_e388.xz + (_e390.zw * _e393)) / vec2(_e399)) + (_e402.xz * 1.5f)) - vec2(0.5f));
    let _e409 = (*p)[1u];
    let _e413 = unnamed_1.rainMap[2i][0u];
    let _e416 = (*n_2)[1u];
    height = (_e409 + ((1.5f * _e413) * _e416));
    let _e419 = at_2;
    first = floor(_e419);
    let _e421 = first;
    let _e422 = window;
    inside = (_e421 - _e422.xy);
    let _e425 = inside;
    let _e427 = any((_e425 < vec2<f32>(0f, 0f)));
    phi_3263_ = _e427;
    if !(_e427) {
        let _e429 = inside;
        let _e433 = unnamed_1.rainMap[2i][1u];
        phi_3263_ = any((_e429 >= vec2((_e433 - 1f))));
    }
    let _e439 = phi_3263_;
    if _e439 {
        return 0f;
    }
    let _e440 = first;
    texel = vec2<i32>(_e440);
    let _e442 = at_2;
    let _e443 = first;
    f = (_e442 - _e443);
    let _e445 = texel;
    param_17 = _e445;
    let _e446 = (*layer_1);
    param_18 = _e446;
    let _e447 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e448 = texel;
    param_19 = (_e448 + vec2<i32>(1i, 0i));
    let _e450 = (*layer_1);
    param_20 = _e450;
    let _e451 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e452 = texel;
    param_21 = (_e452 + vec2<i32>(0i, 1i));
    let _e454 = (*layer_1);
    param_22 = _e454;
    let _e455 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e456 = texel;
    param_23 = (_e456 + vec2<i32>(1i, 1i));
    let _e458 = (*layer_1);
    param_24 = _e458;
    let _e459 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e447, _e451, _e455, _e459);
    let _e461 = above;
    let _e462 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e461 > vec4(_e462)));
    let _e467 = covered[0u];
    let _e469 = covered[1u];
    let _e471 = f[0u];
    let _e474 = covered[2u];
    let _e476 = covered[3u];
    let _e478 = f[0u];
    let _e481 = f[1u];
    return mix(mix(_e467, _e469, _e471), mix(_e474, _e476, _e478), _e481);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e355 = (*v);
    let _e356 = (*v);
    length2_ = dot(_e355, _e356);
    let _e358 = length2_;
    if (_e358 > 0.00000000000000000001f) {
        let _e360 = (*v);
        let _e361 = length2_;
        local_3 = (_e360 * inverseSqrt(_e361));
    } else {
        let _e364 = (*fallback);
        local_3 = _e364;
    }
    let _e365 = local_3;
    return _e365;
}

fn shelterCover_u0028_vf3_u003b(p_1: ptr<function, vec3<f32>>) -> f32 {
    var count_1: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e365 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e365);
    let _e369 = unnamed_1.weatherData[2i];
    let _e374 = unnamed_1.weatherData[3i][3u];
    slant = (_e369.xy / vec2(max(_e374, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e378 = i;
        if (_e378 < 8i) {
            let _e380 = i;
            let _e381 = count_1;
            if (_e380 >= _e381) {
                break;
            }
            let _e383 = i;
            let _e388 = unnamed_1.weatherData[(4i + (2i * _e383))];
            lo = _e388.xyz;
            let _e390 = i;
            let _e395 = unnamed_1.weatherData[(5i + (2i * _e390))];
            hi = _e395.xyz;
            let _e398 = lo[1u];
            let _e400 = (*p_1)[1u];
            h = (_e398 - _e400);
            let _e402 = h;
            if (_e402 < 0f) {
                continue;
            }
            let _e404 = (*p_1);
            let _e406 = slant;
            let _e407 = h;
            q = (_e404.xz - (_e406 * _e407));
            let _e411 = q[0u];
            let _e413 = lo[0u];
            let _e416 = hi[0u];
            let _e418 = q[0u];
            let _e422 = q[1u];
            let _e424 = lo[2u];
            let _e427 = hi[2u];
            let _e429 = q[1u];
            inside_1 = min(min((_e411 - _e413), (_e416 - _e418)), min((_e422 - _e424), (_e427 - _e429)));
            let _e433 = h;
            edge = (0.08f + (0.03f * _e433));
            let _e436 = cover;
            let _e437 = edge;
            let _e439 = edge;
            let _e440 = inside_1;
            cover = max(_e436, smoothstep(-(_e437), _e439, _e440));
            continue;
        } else {
            break;
        }
        continuing {
            let _e443 = i;
            i = (_e443 + 1i);
        }
    }
    let _e445 = cover;
    return _e445;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_1: f32;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: i32;
    var open: f32;

    let _e367 = unnamed_1.weatherData[1i][2u];
    flash = _e367;
    let _e368 = flash;
    if (NO_WEATHER || (_e368 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e371 = world;
    param_25 = _e371;
    let _e372 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e373 = surfaceNormal;
    param_26 = _e373;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e374 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e375 = world;
    param_28 = _e375;
    param_29 = _e374;
    param_30 = 0i;
    let _e376 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e372, _e376);
    let _e378 = cover_1;
    open = (1f - (0.75f * _e378));
    let _e381 = flash;
    let _e382 = open;
    let _e386 = unnamed_1.weatherData[3i];
    let _e389 = (*base_1);
    let _e391 = (*metallic);
    let _e394 = (*ao);
    let _e397 = (*n_3)[1u];
    return (((((_e386.xyz * (_e381 * _e382)) * _e389) * (1f - _e391)) * _e394) * (0.35f + (0.65f * max(_e397, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e353 = (*uv_1);
    let _e354 = (*pitch);
    let _e359 = (*pitch);
    return ((vec2(1f) + (_e353 * (_e354 - 2f))) / vec2(_e359));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4080_: bool;

    let _e353 = (*ray);
    a = abs(_e353);
    let _e356 = a[0u];
    let _e358 = a[1u];
    let _e359 = (_e356 >= _e358);
    phi_4080_ = _e359;
    if _e359 {
        let _e361 = a[0u];
        let _e363 = a[2u];
        phi_4080_ = (_e361 >= _e363);
    }
    let _e366 = phi_4080_;
    if _e366 {
        let _e368 = (*ray)[0u];
        return select(1i, 0i, (_e368 >= 0f));
    }
    let _e372 = a[1u];
    let _e374 = a[2u];
    if (_e372 >= _e374) {
        let _e377 = (*ray)[1u];
        return select(3i, 2i, (_e377 >= 0f));
    }
    let _e381 = (*ray)[2u];
    return select(5i, 4i, (_e381 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_31: vec3<f32>;
    var st: vec2<f32>;
    var local_4: f32;
    var local_5: f32;
    var local_6: f32;
    var param_32: vec2<f32>;
    var param_33: f32;

    let _e361 = (*d_1);
    param_31 = _e361;
    let _e362 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e362;
    let _e363 = face;
    if (_e363 < 2i) {
        let _e365 = face;
        if (_e365 == 0i) {
            let _e368 = (*d_1)[2u];
            local_4 = -(_e368);
        } else {
            let _e371 = (*d_1)[2u];
            local_4 = _e371;
        }
        let _e372 = local_4;
        let _e374 = (*d_1)[1u];
        let _e378 = (*d_1)[0u];
        st = (vec2<f32>(_e372, -(_e374)) / vec2(abs(_e378)));
    } else {
        let _e382 = face;
        if (_e382 < 4i) {
            let _e385 = (*d_1)[0u];
            let _e386 = face;
            if (_e386 == 2i) {
                let _e389 = (*d_1)[2u];
                local_5 = _e389;
            } else {
                let _e391 = (*d_1)[2u];
                local_5 = -(_e391);
            }
            let _e393 = local_5;
            let _e396 = (*d_1)[1u];
            st = (vec2<f32>(_e385, _e393) / vec2(abs(_e396)));
        } else {
            let _e400 = face;
            if (_e400 == 4i) {
                let _e403 = (*d_1)[0u];
                local_6 = _e403;
            } else {
                let _e405 = (*d_1)[0u];
                local_6 = -(_e405);
            }
            let _e407 = local_6;
            let _e409 = (*d_1)[1u];
            let _e413 = (*d_1)[2u];
            st = (vec2<f32>(_e407, -(_e409)) / vec2(abs(_e413)));
        }
    }
    let _e417 = face;
    let _e420 = st;
    param_32 = ((_e420 * 0.5f) + vec2(0.5f));
    let _e424 = (*pitch_1);
    param_33 = _e424;
    let _e425 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e417), 0f) + _e425);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e361 = (*area)[2u];
    side_1 = _e361;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e362 = i_1;
        let _e363 = (*level);
        if (_e362 < _e363) {
            let _e365 = side_1;
            let _e367 = firstRow;
            firstRow = (_e367 + (_e365 + 2f));
            let _e369 = side_1;
            side_1 = max((0.5f * _e369), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e372 = i_1;
            i_1 = (_e372 + 1i);
        }
    }
    let _e374 = side_1;
    let _e376 = (*d_2);
    param_34 = _e376;
    param_35 = (_e374 + 2f);
    let _e377 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e378 = side_1;
    at_3 = (_e377 * (_e378 + 2f));
    let _e381 = (*area);
    let _e384 = at_3[0u];
    let _e386 = at_3[1u];
    let _e387 = firstRow;
    let _e391 = textureDimensions(environmentMapTexture, 0i);
    let _e395 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e381.xy + vec2<f32>(_e384, (_e386 + _e387))) / vec2<f32>(vec2<i32>(_e391))), 0f);
    return _e395;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_2: i32;
    var i_2: i32;
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var area_1: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var w: f32;
    var local_7: f32;
    var from_: vec3<f32>;
    var start: vec3<f32>;
    var away_1: f32;
    var side_2: vec3<f32>;
    var across_1: vec3<f32>;
    var rayBend: f32;
    var rayArc: f32;
    var steps: i32;
    var open_1: bool;
    var param_36: vec4<f32>;
    var param_37: vec3<f32>;
    var param_38: i32;
    var rayHidden: bool;
    var last_1: f32;
    var hit_1: f32;
    var texel_1: f32;
    var edge_1: f32;
    var gap_1: f32;
    var edgeFar: f32;
    var rayRun: f32;
    var at_4: vec3<f32>;
    var k: i32;
    var angle: f32;
    var d_3: vec3<f32>;
    var rayFar: f32;
    var param_39: vec4<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;
    var lo_1: f32;
    var hi_1: f32;
    var b: i32;
    var mid: f32;
    var param_42: vec4<f32>;
    var param_43: vec3<f32>;
    var param_44: i32;
    var beyond_1: f32;
    var param_45: vec4<f32>;
    var param_46: vec3<f32>;
    var param_47: i32;
    var param_48: vec4<f32>;
    var param_49: vec3<f32>;
    var param_50: i32;
    var coneWidth: f32;
    var local_8: f32;
    var param_51: vec4<f32>;
    var param_52: vec3<f32>;
    var param_53: i32;
    var level_1: f32;
    var light_4: vec3<f32>;
    var param_54: vec4<f32>;
    var param_55: vec3<f32>;
    var param_56: i32;
    var param_57: vec4<f32>;
    var param_58: vec3<f32>;
    var param_59: i32;
    var phi_7572_: bool;
    var phi_7919_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e419 = liveSum;
        return _e419;
    }
    let _e423 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e423);
    i_2 = 0i;
    loop {
        let _e425 = i_2;
        if (_e425 < 4i) {
            let _e427 = i_2;
            let _e428 = count_2;
            let _e429 = (_e427 >= _e428);
            phi_7572_ = _e429;
            if !(_e429) {
                let _e432 = liveSum[3u];
                phi_7572_ = (_e432 >= 1f);
            }
            let _e435 = phi_7572_;
            if _e435 {
                break;
            }
            let _e436 = i_2;
            let _e441 = unnamed_1.liveProbes[(1i + (3i * _e436))];
            shape = _e441;
            let _e442 = i_2;
            let _e447 = unnamed_1.liveProbes[(2i + (3i * _e442))];
            size = _e447;
            let _e448 = i_2;
            let _e453 = unnamed_1.liveProbes[(3i + (3i * _e448))];
            area_1 = _e453;
            let _e454 = size;
            let _e456 = world;
            let _e457 = shape;
            inside_2 = (_e454.xyz - abs((_e456 - _e457.xyz)));
            let _e463 = inside_2[0u];
            let _e465 = inside_2[1u];
            let _e467 = inside_2[2u];
            margin = min(_e463, min(_e465, _e467));
            let _e470 = margin;
            if (_e470 <= 0f) {
                continue;
            }
            let _e473 = shape[3u];
            if (_e473 > 0f) {
                let _e475 = margin;
                let _e477 = shape[3u];
                local_7 = min((_e475 / _e477), 1f);
            } else {
                local_7 = 1f;
            }
            let _e480 = local_7;
            let _e482 = liveSum[3u];
            w = min(_e480, (1f - _e482));
            let _e485 = world;
            let _e486 = shape;
            from_ = (_e485 - _e486.xyz);
            let _e489 = from_;
            let _e490 = (*n_4);
            let _e491 = from_;
            start = (_e489 + (_e490 * (0.02f + (0.01f * length(_e491)))));
            let _e497 = start;
            away_1 = length(_e497);
            let _e499 = start;
            let _e500 = away_1;
            side_2 = (_e499 / vec3(_e500));
            let _e503 = (*r);
            let _e504 = (*r);
            let _e505 = side_2;
            let _e507 = side_2;
            across_1 = (_e503 - (_e507 * dot(_e504, _e505)));
            let _e510 = across_1;
            rayBend = length(_e510);
            let _e512 = rayBend;
            let _e513 = (*r);
            let _e514 = side_2;
            rayArc = atan2(_e512, dot(_e513, _e514));
            let _e517 = rayBend;
            let _e519 = across_1;
            across_1 = (_e519 / vec3(max(_e517, 0.0001f)));
            let _e522 = rayArc;
            steps = i32(clamp(ceil((_e522 * 14f)), 2f, 40f));
            let _e527 = away_1;
            let _e528 = area_1;
            param_36 = _e528;
            let _e529 = side_2;
            param_37 = _e529;
            param_38 = 0i;
            let _e530 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
            open_1 = ((_e527 * _e530.w) < 1.04f);
            let _e534 = open_1;
            rayHidden = !(_e534);
            last_1 = 0f;
            hit_1 = -1f;
            let _e537 = area_1[2u];
            texel_1 = (3f / _e537);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun = 0f;
            let _e539 = (*r);
            at_4 = _e539;
            k = 1i;
            loop {
                let _e540 = k;
                if (_e540 <= 40i) {
                    let _e542 = k;
                    let _e543 = steps;
                    if (_e542 > _e543) {
                        break;
                    }
                    let _e545 = rayArc;
                    let _e546 = k;
                    let _e549 = steps;
                    angle = ((_e545 * f32(_e546)) / f32(_e549));
                    let _e552 = angle;
                    let _e554 = side_2;
                    let _e556 = angle;
                    let _e558 = across_1;
                    d_3 = ((_e554 * cos(_e552)) + (_e558 * sin(_e556)));
                    let _e561 = away_1;
                    let _e562 = rayBend;
                    let _e564 = rayArc;
                    let _e565 = angle;
                    rayFar = ((_e561 * _e562) / max(sin((_e564 - _e565)), 0.00001f));
                    let _e570 = rayFar;
                    let _e571 = area_1;
                    param_39 = _e571;
                    let _e572 = d_3;
                    param_40 = _e572;
                    param_41 = 0i;
                    let _e573 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                    if ((_e570 * _e573.w) <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e577 = d_3;
                        at_4 = _e577;
                    } else {
                        let _e578 = open_1;
                        if _e578 {
                            let _e579 = last_1;
                            lo_1 = _e579;
                            let _e580 = angle;
                            hi_1 = _e580;
                            b = 0i;
                            loop {
                                let _e581 = b;
                                if (_e581 < 5i) {
                                    let _e583 = lo_1;
                                    let _e584 = hi_1;
                                    mid = (0.5f * (_e583 + _e584));
                                    let _e587 = mid;
                                    let _e589 = side_2;
                                    let _e591 = mid;
                                    let _e593 = across_1;
                                    d_3 = ((_e589 * cos(_e587)) + (_e593 * sin(_e591)));
                                    let _e596 = away_1;
                                    let _e597 = rayBend;
                                    let _e599 = area_1;
                                    param_42 = _e599;
                                    let _e600 = d_3;
                                    param_43 = _e600;
                                    param_44 = 0i;
                                    let _e601 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                                    let _e604 = rayArc;
                                    let _e605 = mid;
                                    if (((_e596 * _e597) * _e601.w) > sin((_e604 - _e605))) {
                                        let _e609 = mid;
                                        hi_1 = _e609;
                                    } else {
                                        let _e610 = mid;
                                        lo_1 = _e610;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e611 = b;
                                    b = (_e611 + 1i);
                                }
                            }
                            let _e613 = hi_1;
                            let _e614 = texel_1;
                            let _e617 = side_2;
                            let _e619 = hi_1;
                            let _e620 = texel_1;
                            let _e623 = across_1;
                            let _e626 = area_1;
                            param_45 = _e626;
                            param_46 = ((_e617 * cos((_e613 + _e614))) + (_e623 * sin((_e619 + _e620))));
                            param_47 = 0i;
                            let _e627 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
                            beyond_1 = _e627.w;
                            let _e629 = away_1;
                            let _e630 = hi_1;
                            let _e633 = rayArc;
                            let _e634 = hi_1;
                            rayRun = ((_e629 * sin(_e630)) / max(sin((_e633 - _e634)), 0.00001f));
                            let _e639 = hi_1;
                            let _e640 = texel_1;
                            let _e643 = side_2;
                            let _e645 = hi_1;
                            let _e646 = texel_1;
                            let _e649 = across_1;
                            at_4 = ((_e643 * cos((_e639 - _e640))) + (_e649 * sin((_e645 - _e646))));
                            let _e652 = area_1;
                            param_48 = _e652;
                            let _e653 = at_4;
                            param_49 = _e653;
                            param_50 = 0i;
                            let _e654 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                            let _e656 = beyond_1;
                            if (_e654.w > (0.85f * _e656)) {
                                let _e659 = hi_1;
                                let _e661 = side_2;
                                let _e663 = hi_1;
                                let _e665 = across_1;
                                at_4 = ((_e661 * cos(_e659)) + (_e665 * sin(_e663)));
                                let _e668 = rayRun;
                                hit_1 = _e668;
                                break;
                            }
                            open_1 = false;
                            let _e669 = hi_1;
                            edge_1 = _e669;
                            let _e670 = beyond_1;
                            edgeFar = (1f / max(_e670, 0.0001f));
                            let _e673 = away_1;
                            let _e674 = rayBend;
                            let _e676 = rayArc;
                            let _e677 = hi_1;
                            let _e682 = edgeFar;
                            gap_1 = (((_e673 * _e674) / max(sin((_e676 - _e677)), 0.00001f)) - _e682);
                        }
                    }
                    let _e684 = open_1;
                    let _e685 = !(_e684);
                    phi_7919_ = _e685;
                    if _e685 {
                        let _e686 = gap_1;
                        let _e687 = angle;
                        let _e688 = edge_1;
                        let _e691 = edgeFar;
                        phi_7919_ = (_e686 < min(((0.7f * (_e687 - _e688)) * _e691), 1f));
                    }
                    let _e696 = phi_7919_;
                    if _e696 {
                        let _e697 = edge_1;
                        let _e698 = texel_1;
                        let _e701 = side_2;
                        let _e703 = edge_1;
                        let _e704 = texel_1;
                        let _e707 = across_1;
                        at_4 = ((_e701 * cos((_e697 + _e698))) + (_e707 * sin((_e703 + _e704))));
                        let _e710 = rayRun;
                        hit_1 = _e710;
                        break;
                    }
                    let _e711 = angle;
                    last_1 = _e711;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e712 = k;
                    k = (_e712 + 1i);
                }
            }
            let _e714 = rayHidden;
            if _e714 {
                let _e715 = (*roughness_1);
                local_8 = max(_e715, 0.5f);
            } else {
                let _e717 = (*roughness_1);
                local_8 = _e717;
            }
            let _e718 = local_8;
            coneWidth = _e718;
            let _e719 = hit_1;
            if (_e719 >= 0f) {
                let _e721 = (*roughness_1);
                let _e722 = hit_1;
                let _e723 = area_1;
                param_51 = _e723;
                let _e724 = at_4;
                param_52 = _e724;
                param_53 = 0i;
                let _e725 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                coneWidth = min((_e721 * sqrt(min((_e722 * _e725.w), 4f))), 1f);
            }
            let _e732 = coneWidth;
            level_1 = (5f * _e732);
            let _e734 = level_1;
            let _e737 = area_1;
            param_54 = _e737;
            let _e738 = at_4;
            param_55 = _e738;
            param_56 = i32(floor(_e734));
            let _e739 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
            let _e741 = level_1;
            let _e744 = area_1;
            param_57 = _e744;
            let _e745 = at_4;
            param_58 = _e745;
            param_59 = i32(ceil(_e741));
            let _e746 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
            let _e748 = level_1;
            light_4 = mix(_e739.xyz, _e746.xyz, vec3(fract(_e748)));
            let _e752 = light_4;
            let _e754 = size[3u];
            let _e755 = (_e752 * _e754);
            let _e760 = w;
            let _e762 = liveSum;
            liveSum = (_e762 + (vec4<f32>(_e755.x, _e755.y, _e755.z, 1f) * _e760));
            continue;
        } else {
            break;
        }
        continuing {
            let _e764 = i_2;
            i_2 = (_e764 + 1i);
        }
    }
    let _e766 = liveSum;
    return _e766;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_60: vec3<f32>;
    var param_61: f32;

    let _e360 = unnamed_1.localLights[0i][2u];
    c_4 = _e360;
    let _e364 = unnamed_1.localLights[0i][3u];
    s = _e364;
    let _e365 = c_4;
    let _e367 = (*direction)[0u];
    let _e369 = s;
    let _e371 = (*direction)[2u];
    let _e375 = (*direction)[1u];
    let _e376 = s;
    let _e378 = (*direction)[0u];
    let _e380 = c_4;
    let _e382 = (*direction)[2u];
    param_60 = vec3<f32>(((_e365 * _e367) - (_e369 * _e371)), _e375, ((_e376 * _e378) + (_e380 * _e382)));
    let _e386 = (*pitch_2);
    param_61 = _e386;
    let _e387 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_60), (&param_61));
    return _e387;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e354 = (*face_1);
    let _e355 = (*layer_2);
    let _e360 = (*grid);
    let _e362 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e354 + vec2<f32>(0f, (6f + (8f * _e355)))) / _e360), 0f);
    return _e362.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e358 = (*roughness_2);
    row = (_e358 * 5f);
    let _e360 = (*face_2);
    let _e361 = row;
    let _e363 = (*layer_3);
    lo_2 = (_e360 + vec2<f32>(0f, (floor(_e361) + (8f * _e363))));
    let _e368 = (*face_2);
    let _e369 = row;
    let _e371 = (*layer_3);
    hi_2 = (_e368 + vec2<f32>(0f, (ceil(_e369) + (8f * _e371))));
    let _e376 = lo_2;
    let _e377 = (*grid_1);
    let _e379 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e376 / _e377), 0f);
    let _e381 = hi_2;
    let _e382 = (*grid_1);
    let _e384 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e381 / _e382), 0f);
    let _e386 = row;
    return mix(_e379.xyz, _e384.xyz, vec3(fract(_e386)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_9: vec3<f32>;

    let _e361 = (*i_3);
    let _e366 = unnamed_1.reflectionData[(4i + (2i * _e361))];
    center = _e366.xyz;
    let _e368 = (*i_3);
    let _e373 = unnamed_1.reflectionData[(5i + (2i * _e368))];
    extents = _e373.xyz;
    let _e375 = center;
    let _e376 = extents;
    let _e378 = (*p_2);
    low = ((_e375 - _e376) - _e378);
    let _e380 = center;
    let _e381 = extents;
    let _e383 = (*p_2);
    high = ((_e380 + _e381) - _e383);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e385 = axis;
        if (_e385 < 3i) {
            let _e387 = axis;
            let _e389 = (*r_1)[_e387];
            if (abs(_e389) >= 0.000001f) {
                let _e392 = t;
                let _e393 = axis;
                let _e395 = low[_e393];
                let _e396 = axis;
                let _e398 = (*r_1)[_e396];
                let _e400 = axis;
                let _e402 = high[_e400];
                let _e403 = axis;
                let _e405 = (*r_1)[_e403];
                t = min(_e392, max((_e395 / _e398), (_e402 / _e405)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e409 = axis;
            axis = (_e409 + 1i);
        }
    }
    let _e411 = t;
    if (_e411 < 100000000000000000000000000000f) {
        let _e413 = (*p_2);
        let _e414 = (*r_1);
        let _e415 = t;
        let _e419 = center;
        local_9 = ((_e413 + (_e414 * max(_e415, 0f))) - _e419);
    } else {
        let _e421 = (*r_1);
        local_9 = _e421;
    }
    let _e422 = local_9;
    return _e422;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_10: f32;

    let _e358 = (*i_4);
    let _e363 = unnamed_1.reflectionData[(4i + (2i * _e358))];
    shape_1 = _e363;
    let _e364 = (*i_4);
    let _e369 = unnamed_1.reflectionData[(5i + (2i * _e364))];
    size_1 = _e369;
    let _e370 = size_1;
    let _e372 = (*p_3);
    let _e373 = shape_1;
    inside_3 = (_e370.xyz - abs((_e372 - _e373.xyz)));
    let _e379 = inside_3[0u];
    let _e381 = inside_3[1u];
    let _e383 = inside_3[2u];
    margin_1 = min(_e379, min(_e381, _e383));
    let _e386 = margin_1;
    if (_e386 <= 0f) {
        return 0f;
    }
    let _e389 = shape_1[3u];
    if (_e389 > 0f) {
        let _e391 = margin_1;
        let _e393 = shape_1[3u];
        local_10 = min((_e391 / _e393), 1f);
    } else {
        local_10 = 1f;
    }
    let _e396 = local_10;
    return _e396;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e354 = (*d_4);
    a_1 = abs(_e354);
    let _e356 = (*d_4);
    let _e359 = a_1[0u];
    let _e361 = a_1[1u];
    let _e364 = a_1[2u];
    p_4 = (_e356.xy / vec2(((_e359 + _e361) + _e364)));
    let _e369 = (*d_4)[2u];
    if (_e369 < 0f) {
        let _e371 = p_4;
        let _e377 = p_4[0u];
        let _e381 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e371.yx)) * vec2<f32>(select(-1f, 1f, (_e377 >= 0f)), select(-1f, 1f, (_e381 >= 0f))));
    }
    let _e386 = p_4;
    return ((_e386 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_3: vec3<i32>;
    var spacing: vec3<f32>;
    var last_2: vec3<f32>;
    var cell_1: vec3<f32>;
    var beyond_2: vec3<f32>;
    var inside_4: f32;
    var nearest: f32;
    var from_1: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns_1: i32;
    var across_2: vec4<f32>;
    var light_5: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_5: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var away_2: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_67: i32;
    var param_68: i32;
    var param_69: i32;
    var param_70: i32;
    var param_71: i32;
    var param_72: i32;
    var param_73: i32;
    var param_74: i32;

    let _e399 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e399.xyz);
    let _e403 = count_3[0u];
    if (_e403 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e407 = unnamed_1.bakedLight[2i];
    spacing = _e407.xyz;
    let _e409 = count_3;
    last_2 = vec3<f32>((_e409 - vec3(1i)));
    let _e413 = world;
    let _e416 = unnamed_1.bakedLight[1i];
    let _e419 = spacing;
    cell_1 = ((_e413 - _e416.xyz) / _e419);
    let _e421 = cell_1;
    let _e423 = cell_1;
    let _e424 = last_2;
    beyond_2 = max(max(-(_e421), (_e423 - _e424)), vec3<f32>(0f, 0f, 0f));
    let _e429 = beyond_2[0u];
    let _e431 = beyond_2[1u];
    let _e433 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e429, max(_e431, _e433)))), 1f);
    let _e439 = inside_4;
    if (_e439 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e442 = spacing[0u];
    let _e444 = spacing[1u];
    let _e446 = spacing[2u];
    nearest = min(_e442, min(_e444, _e446));
    let _e449 = world;
    let _e450 = (*n_5);
    let _e452 = (*v_1);
    let _e456 = nearest;
    from_1 = (_e449 + ((((_e450 * 0.6f) + (_e452 * 0.4f)) * 0.25f) * _e456));
    let _e459 = cell_1;
    let _e461 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e459), vec3<f32>(0f, 0f, 0f), _e461));
    let _e464 = cell_1;
    let _e465 = low_1;
    part = clamp((_e464 - vec3<f32>(_e465)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e472 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e472) / 8i);
    let _e475 = (*n_5);
    across_2 = vec4<f32>(1f, _e475.x, _e475.y, _e475.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e480 = i_5;
        if (_e480 < 8i) {
            let _e482 = i_5;
            let _e484 = i_5;
            let _e488 = i_5;
            corner = vec3<i32>((_e482 & 1i), ((_e484 >> u32(1i)) & 1i), (_e488 >> u32(2i)));
            let _e492 = part;
            let _e495 = part;
            let _e496 = corner;
            share = mix((vec3(1f) - _e492), _e495, vec3<f32>(_e496));
            let _e500 = share[0u];
            let _e502 = share[1u];
            let _e505 = share[2u];
            weight = ((_e500 * _e502) * _e505);
            let _e507 = weight;
            if (_e507 < 0.0001f) {
                continue;
            }
            let _e509 = low_1;
            let _e510 = corner;
            let _e512 = count_3;
            at_5 = min((_e509 + _e510), (_e512 - vec3(1i)));
            let _e517 = at_5[2u];
            let _e519 = count_3[1u];
            let _e522 = at_5[1u];
            let _e525 = count_3[0u];
            let _e528 = at_5[0u];
            index_1 = ((((_e517 * _e519) + _e522) * _e525) + _e528);
            let _e530 = index_1;
            let _e531 = columns_1;
            x_2 = ((_e530 - (i32(floor((f32(_e530) / f32(_e531)))) * _e531)) * 8i);
            let _e543 = unnamed_1.bakedLight[1i][3u];
            let _e545 = index_1;
            let _e546 = columns_1;
            y_2 = (i32(_e543) + ((_e545 / _e546) * 9i));
            let _e552 = unnamed_1.bakedLight[1i];
            let _e554 = at_5;
            let _e556 = spacing;
            probe = (_e552.xyz + (vec3<f32>(_e554) * _e556));
            let _e559 = probe;
            let _e560 = world;
            param_62 = (_e559 - _e560);
            let _e562 = (*n_5);
            param_63 = _e562;
            let _e563 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_62), (&param_63));
            let _e564 = (*n_5);
            facing = ((0.5f * dot(_e563, _e564)) + 0.5f);
            let _e568 = facing;
            let _e569 = facing;
            let _e572 = weight;
            weight = (_e572 * ((_e568 * _e569) + 0.05f));
            let _e574 = from_1;
            let _e575 = probe;
            away_2 = (_e574 - _e575);
            let _e577 = away_2;
            range = length(_e577);
            let _e579 = x_2;
            let _e581 = y_2;
            let _e587 = away_2;
            param_64 = _e587;
            let _e588 = (*n_5);
            param_65 = _e588;
            let _e589 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
            param_66 = _e589;
            let _e590 = octahedral_u0028_vf3_u003b((&param_66));
            tile = ((vec2<f32>(f32(_e579), f32((_e581 + 1i))) + vec2(1f)) + (_e590 * 6f));
            let _e595 = unnamed_1.bakedLight[0i];
            let _e597 = tile;
            let _e599 = textureDimensions(environmentMapTexture, 0i);
            let _e603 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e595.xy + _e597) / vec2<f32>(vec2<i32>(_e599))), 0f);
            moments = _e603.xy;
            let _e605 = range;
            let _e607 = moments[0u];
            if (_e605 > _e607) {
                let _e610 = moments[1u];
                let _e612 = moments[0u];
                let _e614 = moments[0u];
                variance = abs((_e610 - (_e612 * _e614)));
                let _e618 = range;
                let _e620 = moments[0u];
                past = (_e618 - _e620);
                let _e622 = variance;
                let _e623 = variance;
                let _e624 = past;
                let _e625 = past;
                seen = (_e622 / max((_e623 + (_e624 * _e625)), 0.00000001f));
                let _e630 = seen;
                let _e631 = seen;
                let _e633 = seen;
                let _e636 = weight;
                weight = (_e636 * max(((_e630 * _e631) * _e633), 0.0001f));
            }
            let _e638 = x_2;
            param_67 = (_e638 + 3i);
            let _e640 = y_2;
            param_68 = _e640;
            let _e641 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_67), (&param_68));
            if (_e641.x < 0.5f) {
                let _e644 = weight;
                weight = (_e644 * 0.001f);
            }
            let _e646 = weight;
            let _e647 = x_2;
            param_69 = _e647;
            let _e648 = y_2;
            param_70 = _e648;
            let _e649 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_69), (&param_70));
            let _e650 = across_2;
            let _e652 = x_2;
            param_71 = (_e652 + 1i);
            let _e654 = y_2;
            param_72 = _e654;
            let _e655 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_71), (&param_72));
            let _e656 = across_2;
            let _e658 = x_2;
            param_73 = (_e658 + 2i);
            let _e660 = y_2;
            param_74 = _e660;
            let _e661 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
            let _e662 = across_2;
            let _e667 = light_5;
            light_5 = (_e667 + (max(vec3<f32>(dot(_e649, _e650), dot(_e655, _e656), dot(_e661, _e662)), vec3<f32>(0f, 0f, 0f)) * _e646));
            let _e669 = weight;
            let _e670 = total;
            total = (_e670 + _e669);
            continue;
        } else {
            break;
        }
        continuing {
            let _e672 = i_5;
            i_5 = (_e672 + 1i);
        }
    }
    let _e674 = light_5;
    let _e675 = total;
    let _e678 = (_e674 / vec3(max(_e675, 0.000000000001f)));
    let _e679 = inside_4;
    return vec4<f32>(_e678.x, _e678.y, _e678.z, _e679);
}

fn lightmapLight_u0028_vf3_u003b(n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_75: i32;
    var param_76: i32;
    var at_6: vec2<f32>;
    var size_2: vec2<f32>;
    var light_6: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;

    chart = 0i;
    let _e367 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e367);
    let _e369 = chart;
    let _e370 = width;
    let _e381 = unnamed_1.bakedLight[2i][3u];
    let _e383 = chart;
    let _e384 = width;
    param_75 = (_e369 - (i32(floor((f32(_e369) / f32(_e370)))) * _e370));
    param_76 = (i32(_e381) + (_e383 / _e384));
    let _e387 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    place = _e387;
    let _e390 = unnamed_1.bakedLight[0i];
    let _e392 = place;
    let _e397 = place;
    at_6 = (((_e390.xy + _e392.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e397.zw - vec2(1f))));
    let _e403 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e403));
    let _e406 = at_6;
    let _e407 = size_2;
    let _e409 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e406 / _e407), 0f);
    light_6 = _e409.xyz;
    let _e411 = at_6;
    let _e415 = unnamed_1.bakedLight[0i][3u];
    let _e418 = size_2;
    let _e420 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e411 + vec2<f32>(0f, _e415)) / _e418), 0f);
    from_2 = _e420.xyz;
    let _e422 = from_2;
    let _e423 = surfaceNormal;
    param_77 = _e423;
    let _e424 = (*n_6);
    param_78 = _e424;
    let _e425 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
    flatLight = (1f + max(dot(_e422, _e425), 0f));
    let _e429 = light_6;
    let _e430 = from_2;
    let _e431 = (*n_6);
    let _e434 = flatLight;
    return (_e429 * clamp(((1f + dot(_e430, _e431)) / _e434), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_11: vec4<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var phi_7458_: bool;

    phi_7458_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e361 = unnamed_1.bakedLight[0i][2u];
        phi_7458_ = (_e361 < 0.5f);
    }
    let _e364 = phi_7458_;
    if _e364 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e367 = unnamed_1.skyLight[1i];
    let _e368 = _e367.xyz;
    if false {
        let _e373 = (*n_7);
        param_79 = _e373;
        let _e374 = lightmapLight_u0028_vf3_u003b((&param_79));
        local_11 = vec4<f32>(_e374.x, _e374.y, _e374.z, 1f);
    } else {
        let _e379 = (*n_7);
        param_80 = _e379;
        let _e380 = (*v_2);
        param_81 = _e380;
        let _e381 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_80), (&param_81));
        local_11 = _e381;
    }
    let _e382 = local_11;
    return (vec4<f32>(_e368.x, _e368.y, _e368.z, 1f) * _e382);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6951_: bool;

    phi_6951_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e355 = unnamed_1.reflectionData[3i][0u];
        phi_6951_ = (_e355 < 0.5f);
    }
    let _e358 = phi_6951_;
    if _e358 {
        return 1f;
    }
    let _e359 = gl_FragCoord_1;
    let _e362 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e359.xy), 0i);
    return _e362.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e353 = (*ndc_1);
    uv_2 = ((_e353.xy * 0.5f) + vec2(0.5f));
    let _e359 = uv_2[1u];
    uv_2[1u] = (1f - _e359);
    let _e362 = uv_2;
    return _e362;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade: f32;
    var reach_1: f32;
    var thickness: f32;
    var steps_1: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_12: f32;
    var last_3: f32;
    var found: f32;
    var k_1: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_5: f32;
    var param_82: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid_1: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_6: f32;
    var param_83: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_3: vec2<f32>;
    var param_84: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_85: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit: vec2<f32>;
    var c_5: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_86: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6328_: bool;
    var phi_6335_: bool;
    var phi_6343_: bool;
    var phi_6350_: bool;
    var phi_6508_: bool;
    var phi_6529_: bool;

    let _e410 = unnamed_1.reflectionData[0i];
    settings = _e410;
    let _e413 = unnamed_1.reflectionData[1i];
    history = _e413;
    phi_6328_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e418 = unnamed_1.reflectionData[3i][1u];
        phi_6328_ = (_e418 < 0.5f);
    }
    let _e421 = phi_6328_;
    phi_6335_ = _e421;
    if !(_e421) {
        let _e424 = history[2u];
        phi_6335_ = (_e424 < 0.5f);
    }
    let _e427 = phi_6335_;
    phi_6343_ = _e427;
    if !(_e427) {
        let _e429 = (*roughness_3);
        let _e431 = history[0u];
        phi_6343_ = (_e429 >= _e431);
    }
    let _e434 = phi_6343_;
    phi_6350_ = _e434;
    if !(_e434) {
        let _e437 = settings[0u];
        phi_6350_ = (_e437 <= 0f);
    }
    let _e440 = phi_6350_;
    if _e440 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e441 = (*v_3);
    let _e443 = (*n_8);
    r_2 = reflect(-(_e441), _e443);
    let _e446 = history[0u];
    let _e449 = history[0u];
    let _e450 = (*roughness_3);
    let _e453 = r_2;
    let _e454 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e446), _e449, _e450)) * (1f - smoothstep(0.55f, 0.9f, dot(_e453, _e454))));
    let _e459 = fade;
    if (_e459 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e462 = settings[1u];
    reach_1 = _e462;
    let _e464 = settings[3u];
    thickness = _e464;
    let _e466 = settings[2u];
    steps_1 = i32(_e466);
    let _e469 = unnamed.camera;
    let _e471 = world;
    eyeDistance = distance(_e469.xyz, _e471);
    let _e473 = world;
    let _e474 = (*n_8);
    let _e475 = eyeDistance;
    start_1 = (_e473 + (_e474 * max(0.01f, (0.002f * _e475))));
    let _e482 = unnamed_1.reflectionMatrices[0i];
    let _e483 = start_1;
    origin = (_e482 * vec4<f32>(_e483.x, _e483.y, _e483.z, 1f));
    let _e491 = unnamed_1.reflectionMatrices[0i];
    let _e492 = r_2;
    along = (_e491 * vec4<f32>(_e492.x, _e492.y, _e492.z, 0f));
    let _e499 = history[1u];
    if (_e499 < 0f) {
        local_12 = 0f;
    } else {
        let _e501 = gl_FragCoord_1;
        let _e504 = history[1u];
        local_12 = fract((52.982918f * fract(dot((_e501.xy + vec2((5.588238f * _e504))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e512 = local_12;
    early = _e512;
    last_3 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e513 = k_1;
        if (_e513 <= 64i) {
            let _e515 = k_1;
            let _e516 = steps_1;
            if (_e515 > _e516) {
                break;
            }
            let _e518 = k_1;
            let _e520 = early;
            let _e522 = steps_1;
            f_1 = ((f32(_e518) - _e520) / f32(_e522));
            let _e525 = reach_1;
            let _e526 = f_1;
            let _e528 = f_1;
            t_1 = ((_e525 * _e526) * _e528);
            let _e530 = origin;
            let _e531 = along;
            let _e532 = t_1;
            clip = (_e530 + (_e531 * _e532));
            let _e536 = clip[3u];
            if (_e536 <= 0f) {
                break;
            }
            let _e538 = clip;
            let _e541 = clip[3u];
            ndc_2 = (_e538.xyz / vec3(_e541));
            let _e544 = ndc_2;
            let _e548 = any((abs(_e544.xy) > vec2<f32>(1f, 1f)));
            phi_6508_ = _e548;
            if !(_e548) {
                let _e551 = ndc_2[2u];
                phi_6508_ = (_e551 < 0f);
            }
            let _e554 = phi_6508_;
            if _e554 {
                break;
            }
            let _e555 = ndc_2;
            param_82 = _e555;
            let _e556 = historyUV_u0028_vf3_u003b((&param_82));
            let _e557 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e556, 0f);
            d_5 = _e557.x;
            let _e559 = d_5;
            let _e560 = (_e559 > 0f);
            phi_6529_ = _e560;
            if _e560 {
                let _e561 = d_5;
                let _e563 = ndc_2[2u];
                phi_6529_ = (_e561 > _e563);
            }
            let _e566 = phi_6529_;
            if _e566 {
                let _e569 = unnamed_1.reflectionMatrices[1i];
                let _e570 = ndc_2;
                let _e571 = _e570.xy;
                let _e572 = d_5;
                h_1 = (_e569 * vec4<f32>(_e571.x, _e571.y, _e572, 1f));
                let _e578 = unnamed.camera;
                let _e580 = start_1;
                let _e581 = r_2;
                let _e582 = t_1;
                let _e587 = unnamed.camera;
                let _e589 = h_1;
                let _e592 = h_1[3u];
                gap_2 = (distance(_e578.xyz, (_e580 + (_e581 * _e582))) - distance(_e587.xyz, (_e589.xyz / vec3(_e592))));
                let _e597 = gap_2;
                let _e598 = thickness;
                let _e599 = t_1;
                let _e600 = last_3;
                if (_e597 < (_e598 + (_e599 - _e600))) {
                    let _e604 = t_1;
                    found = _e604;
                    break;
                }
            }
            let _e605 = t_1;
            last_3 = _e605;
            continue;
        } else {
            break;
        }
        continuing {
            let _e606 = k_1;
            k_1 = (_e606 + 1i);
        }
    }
    let _e608 = found;
    if (_e608 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e610 = last_3;
    lo_3 = _e610;
    let _e611 = found;
    hi_3 = _e611;
    k_2 = 0i;
    loop {
        let _e612 = k_2;
        if (_e612 < 6i) {
            let _e614 = lo_3;
            let _e615 = hi_3;
            mid_1 = (0.5f * (_e614 + _e615));
            let _e618 = origin;
            let _e619 = along;
            let _e620 = mid_1;
            clip_1 = (_e618 + (_e619 * _e620));
            let _e623 = clip_1;
            let _e626 = clip_1[3u];
            ndc_3 = (_e623.xyz / vec3(_e626));
            let _e629 = ndc_3;
            param_83 = _e629;
            let _e630 = historyUV_u0028_vf3_u003b((&param_83));
            let _e631 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e630, 0f);
            d_6 = _e631.x;
            let _e633 = d_6;
            let _e635 = ndc_3[2u];
            if (_e633 > _e635) {
                let _e637 = mid_1;
                hi_3 = _e637;
            } else {
                let _e638 = mid_1;
                lo_3 = _e638;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e639 = k_2;
            k_2 = (_e639 + 1i);
        }
    }
    let _e641 = origin;
    let _e642 = along;
    let _e643 = hi_3;
    clip_2 = (_e641 + (_e642 * _e643));
    let _e646 = clip_2;
    let _e649 = clip_2[3u];
    ndc_4 = (_e646.xyz / vec3(_e649));
    let _e652 = ndc_4;
    param_84 = _e652;
    let _e653 = historyUV_u0028_vf3_u003b((&param_84));
    uv_3 = _e653;
    let _e654 = uv_3;
    let _e655 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e654, 0f);
    d_7 = _e655.x;
    let _e657 = d_7;
    if (_e657 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e661 = unnamed_1.reflectionMatrices[1i];
    let _e662 = ndc_4;
    let _e663 = _e662.xy;
    let _e664 = d_7;
    h_2 = (_e661 * vec4<f32>(_e663.x, _e663.y, _e664, 1f));
    let _e669 = h_2;
    let _e672 = h_2[3u];
    hit_2 = (_e669.xyz / vec3(_e672));
    let _e677 = unnamed_1.reflectionMatrices[2i];
    let _e678 = hit_2;
    before = (_e677 * vec4<f32>(_e678.x, _e678.y, _e678.z, 1f));
    let _e685 = before[3u];
    if (_e685 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e687 = before;
    let _e690 = before[3u];
    previous = (_e687.xyz / vec3(_e690));
    let _e693 = previous;
    if any((abs(_e693.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e698 = previous;
    param_85 = _e698;
    let _e699 = historyUV_u0028_vf3_u003b((&param_85));
    back = _e699;
    let _e700 = back;
    let _e701 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e700, 0f);
    pd = _e701.x;
    let _e703 = pd;
    if (_e703 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e707 = unnamed_1.reflectionMatrices[3i];
    let _e708 = previous;
    let _e709 = _e708.xy;
    let _e710 = pd;
    ph = (_e707 * vec4<f32>(_e709.x, _e709.y, _e710, 1f));
    let _e715 = thickness;
    let _e718 = unnamed.camera;
    let _e720 = hit_2;
    tolerance = max((0.5f * _e715), (0.02f * distance(_e718.xyz, _e720)));
    let _e724 = ph;
    let _e727 = ph[3u];
    let _e730 = hit_2;
    let _e732 = tolerance;
    if (distance((_e724.xyz / vec3(_e727)), _e730) > _e732) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e734 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e734));
    let _e737 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e737));
    let _e742 = back;
    let _e743 = size_3;
    let _e746 = limit;
    let _e748 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e742, (vec2(0.5f) / _e743), _e746), 0f);
    c_5 = _e748.xyz;
    let _e750 = (*roughness_3);
    let _e751 = (*roughness_3);
    let _e753 = hi_3;
    let _e756 = unnamed.camera;
    let _e758 = hit_2;
    spread = min((((_e750 * _e751) * _e753) / max(distance(_e756.xyz, _e758), 0.1f)), 0.05f);
    let _e763 = spread;
    let _e765 = size_3[1u];
    if ((_e763 * _e765) >= 1f) {
        let _e768 = spread;
        let _e770 = size_3[1u];
        let _e773 = size_3[0u];
        let _e775 = spread;
        o = vec2<f32>(((_e768 * _e770) / _e773), _e775);
        let _e777 = back;
        let _e778 = o;
        let _e780 = size_3;
        let _e783 = limit;
        let _e785 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e777 + _e778), (vec2(0.5f) / _e780), _e783), 0f);
        let _e787 = c_5;
        c_5 = (_e787 + _e785.xyz);
        let _e789 = back;
        let _e790 = o;
        let _e792 = size_3;
        let _e795 = limit;
        let _e797 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e789 - _e790), (vec2(0.5f) / _e792), _e795), 0f);
        let _e799 = c_5;
        c_5 = (_e799 + _e797.xyz);
        let _e801 = back;
        let _e803 = o[0u];
        let _e805 = o[1u];
        let _e809 = size_3;
        let _e812 = limit;
        let _e814 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e801 + vec2<f32>(_e803, -(_e805))), (vec2(0.5f) / _e809), _e812), 0f);
        let _e816 = c_5;
        c_5 = (_e816 + _e814.xyz);
        let _e818 = back;
        let _e820 = o[0u];
        let _e823 = o[1u];
        let _e826 = size_3;
        let _e829 = limit;
        let _e831 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e818 + vec2<f32>(-(_e820), _e823)), (vec2(0.5f) / _e826), _e829), 0f);
        let _e833 = c_5;
        c_5 = (_e833 + _e831.xyz);
        let _e835 = c_5;
        c_5 = (_e835 * 0.2f);
    }
    let _e838 = surfaceMode[1u];
    if (_e838 < 0.5f) {
        let _e840 = c_5;
        param_86 = _e840;
        let _e841 = srgbToLinear_u0028_vf3_u003b((&param_86));
        c_5 = _e841;
    }
    let _e844 = unnamed.sun[3u];
    let _e846 = c_5;
    c_5 = (_e846 / vec3(max(_e844, 0.000001f)));
    let _e849 = uv_3;
    let _e850 = uv_3;
    let _e854 = back;
    let _e855 = back;
    edge_2 = min(min(_e849, (vec2(1f) - _e850)), min(_e854, (vec2(1f) - _e855)));
    let _e860 = fade;
    let _e862 = edge_2[0u];
    let _e864 = edge_2[1u];
    confidence = (_e860 * smoothstep(0f, 0.06f, min(_e862, _e864)));
    let _e868 = hi_3;
    let _e869 = reach_1;
    let _e873 = confidence;
    confidence = (_e873 * (1f - smoothstep(0.75f, 1f, (_e868 / _e869))));
    let _e875 = c_5;
    let _e876 = max(_e875, vec3<f32>(0f, 0f, 0f));
    let _e877 = confidence;
    let _e879 = settings[0u];
    return vec4<f32>(_e876.x, _e876.y, _e876.z, (_e877 * _e879));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: f32;
    var baked: vec4<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_1: vec4<f32>;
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
    var i_6: i32;
    var w_1: f32;
    var param_92: i32;
    var param_93: vec3<f32>;
    var scale: f32;
    var param_94: i32;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: f32;
    var param_99: vec2<f32>;
    var param_100: f32;
    var param_101: f32;
    var param_102: vec2<f32>;
    var param_103: vec3<f32>;
    var param_104: f32;
    var param_105: vec2<f32>;
    var param_106: f32;
    var param_107: vec2<f32>;
    var param_108: vec3<f32>;
    var param_109: f32;
    var param_110: vec2<f32>;
    var param_111: f32;
    var param_112: f32;
    var param_113: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<f32>;
    var param_117: f32;
    var param_118: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var lut: vec2<f32>;
    var param_122: vec2<f32>;
    var param_123: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e425 = unnamed_1.localLights[0i][1u];
    intensity = _e425;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e426 = (*n_9);
    param_87 = _e426;
    let _e427 = (*v_4);
    param_88 = _e427;
    let _e428 = (*roughness_4);
    param_89 = _e428;
    let _e429 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_87), (&param_88), (&param_89));
    traced = _e429;
    let _e430 = screenOcclusion_u0028_();
    let _e431 = (*ao_1);
    (*ao_1) = (_e431 * _e430);
    let _e433 = (*n_9);
    param_90 = _e433;
    let _e434 = (*v_4);
    param_91 = _e434;
    let _e435 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_90), (&param_91));
    baked = _e435;
    let _e436 = intensity;
    if (_e436 < 0f) {
        let _e438 = baked;
        let _e441 = baked[3u];
        let _e444 = (*base_2);
        let _e446 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e438.xyz, vec3(_e441)) * _e444) * (1f - _e446));
        let _e450 = traced[3u];
        if (_e450 > 0f) {
            let _e452 = (*n_9);
            let _e453 = (*v_4);
            nv = clamp(dot(_e452, _e453), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e456 = (*roughness_4);
            let _e457 = c0_;
            let _e459 = c1_;
            q_1 = ((_e457 * _e456) + _e459);
            let _e462 = q_1[0u];
            let _e464 = q_1[0u];
            let _e466 = nv;
            let _e471 = q_1[0u];
            let _e474 = q_1[1u];
            a004_ = ((min((_e462 * _e464), exp2((-9.28f * _e466))) * _e471) + _e474);
            let _e476 = a004_;
            let _e478 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e476) + _e478.zw);
            let _e481 = traced;
            let _e484 = traced[3u];
            let _e486 = (*base_2);
            let _e487 = (*metallic_1);
            let _e491 = ab[0u];
            let _e494 = ab[1u];
            let _e495 = (*metallic_1);
            let _e501 = (*ao_1);
            (*reflection_1) = (((_e481.xyz * _e484) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e486, vec3(_e487)) * _e491) + vec3((_e494 * mix(1f, 1f, _e495))))) * _e501);
        }
        let _e503 = ambient;
        let _e504 = (*ao_1);
        let _e506 = (*reflection_1);
        return ((_e503 * _e504) + _e506);
    }
    let _e511 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e511, 1f);
    let _e513 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e513));
    let _e516 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e516).x) / 6f);
    let _e524 = unnamed_1.bakedLight[3i][3u];
    if (_e524 > 0f) {
        let _e529 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e529;
        let _e530 = textureDimensions(environmentMapTexture, 0i);
        let _e533 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e530)) / vec2(_e533));
    }
    let _e536 = (*v_4);
    let _e538 = (*n_9);
    r_3 = reflect(-(_e536), _e538);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e543 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e543);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e545 = i_6;
        if (_e545 < 4i) {
            let _e547 = i_6;
            let _e548 = probes;
            let _e550 = rest;
            if ((_e547 >= _e548) || (_e550 <= 0f)) {
                break;
            }
            let _e553 = i_6;
            param_92 = _e553;
            let _e554 = world;
            param_93 = _e554;
            let _e555 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_92), (&param_93));
            let _e556 = rest;
            w_1 = min(_e555, _e556);
            let _e558 = w_1;
            if (_e558 <= 0f) {
                continue;
            }
            let _e560 = w_1;
            let _e561 = i_6;
            let _e567 = unnamed_1.reflectionData[(5i + (2i * _e561))][3u];
            scale = (_e560 * _e567);
            let _e569 = scale;
            let _e570 = i_6;
            param_94 = _e570;
            let _e571 = world;
            param_95 = _e571;
            let _e572 = r_3;
            param_96 = _e572;
            let _e573 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_94), (&param_95), (&param_96));
            param_97 = _e573;
            let _e574 = pitch_3;
            param_98 = _e574;
            let _e575 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_97), (&param_98));
            let _e576 = i_6;
            param_99 = _e575;
            param_100 = f32((_e576 + 1i));
            let _e579 = (*roughness_4);
            param_101 = _e579;
            let _e580 = grid_2;
            param_102 = _e580;
            let _e581 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_99), (&param_100), (&param_101), (&param_102));
            let _e583 = prefiltered;
            prefiltered = (_e583 + (_e581 * _e569));
            let _e585 = scale;
            let _e586 = (*n_9);
            param_103 = _e586;
            let _e587 = pitch_3;
            param_104 = _e587;
            let _e588 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_103), (&param_104));
            let _e589 = i_6;
            param_105 = _e588;
            param_106 = f32((_e589 + 1i));
            let _e592 = grid_2;
            param_107 = _e592;
            let _e593 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_105), (&param_106), (&param_107));
            let _e595 = irradianceOverPi;
            irradianceOverPi = (_e595 + (_e593 * _e585));
            let _e597 = w_1;
            let _e598 = rest;
            rest = (_e598 - _e597);
            continue;
        } else {
            break;
        }
        continuing {
            let _e600 = i_6;
            i_6 = (_e600 + 1i);
        }
    }
    let _e602 = rest;
    if (_e602 > 0f) {
        let _e604 = rest;
        let _e605 = intensity;
        let _e607 = r_3;
        param_108 = _e607;
        let _e608 = pitch_3;
        param_109 = _e608;
        let _e609 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_108), (&param_109));
        param_110 = _e609;
        param_111 = 0f;
        let _e610 = (*roughness_4);
        param_112 = _e610;
        let _e611 = grid_2;
        param_113 = _e611;
        let _e612 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113));
        let _e614 = prefiltered;
        prefiltered = (_e614 + (_e612 * (_e604 * _e605)));
        let _e616 = rest;
        let _e617 = intensity;
        let _e619 = (*n_9);
        param_114 = _e619;
        let _e620 = pitch_3;
        param_115 = _e620;
        let _e621 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
        param_116 = _e621;
        param_117 = 0f;
        let _e622 = grid_2;
        param_118 = _e622;
        let _e623 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118));
        let _e625 = irradianceOverPi;
        irradianceOverPi = (_e625 + (_e623 * (_e616 * _e617)));
    }
    let _e628 = baked[3u];
    if (_e628 > 0f) {
        let _e630 = baked;
        let _e633 = irradianceOverPi;
        dark = min(1f, (dot(_e630.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e633, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e638 = dark;
        let _e640 = baked[3u];
        let _e642 = prefiltered;
        prefiltered = (_e642 * mix(1f, _e638, _e640));
        let _e644 = irradianceOverPi;
        let _e645 = baked;
        let _e648 = baked[3u];
        irradianceOverPi = mix(_e644, _e645.xyz, vec3(_e648));
    }
    let _e651 = (*n_9);
    param_119 = _e651;
    let _e652 = r_3;
    param_120 = _e652;
    let _e653 = (*roughness_4);
    param_121 = _e653;
    let _e654 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_119), (&param_120), (&param_121));
    liveLight = _e654;
    let _e655 = prefiltered;
    let _e657 = liveLight[3u];
    let _e660 = liveLight;
    let _e663 = traced;
    let _e666 = traced[3u];
    prefiltered = mix(((_e655 * (1f - _e657)) + _e660.xyz), _e663.xyz, vec3(_e666));
    let _e669 = (*n_9);
    let _e670 = (*v_4);
    let _e673 = (*roughness_4);
    param_122 = vec2<f32>(clamp(dot(_e669, _e670), 0f, 1f), _e673);
    let _e675 = pitch_3;
    param_123 = _e675;
    let _e676 = innerTile_u0028_vf2_u003b_f1_u003b((&param_122), (&param_123));
    lut = _e676;
    let _e677 = lut;
    let _e679 = grid_2;
    let _e681 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e677 + vec2<f32>(0f, 7f)) / _e679), 0f);
    ab_1 = _e681.xy;
    let _e683 = (*base_2);
    let _e684 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e683, vec3(_e684));
    let _e687 = f0_;
    let _e689 = ab_1[0u];
    let _e692 = ab_1[1u];
    let _e693 = (*metallic_1);
    f_2 = ((_e687 * _e689) + vec3((_e692 * mix(1f, 1f, _e693))));
    let _e698 = (*ao_1);
    let _e699 = prefiltered;
    let _e701 = f_2;
    (*reflection_1) = ((_e699 * _e698) * _e701);
    let _e703 = (*reflection_1);
    let _e704 = (*ao_1);
    let _e705 = irradianceOverPi;
    let _e707 = (*base_2);
    let _e709 = (*metallic_1);
    let _e712 = f_2;
    return (_e703 + ((((_e705 * _e704) * _e707) * (1f - _e709)) * (vec3(1f) - _e712)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e358 = (*areaShare);
    (*areaShare) = clamp(_e358, 0.000001f, 0.9999f);
    let _e360 = (*upright);
    let _e361 = (*upright);
    let _e363 = (*areaShare);
    if ((_e360 * _e361) > _e363) {
        let _e365 = (*upright);
        return max(_e365, 0f);
    }
    let _e367 = (*upright);
    let _e368 = (*upright);
    areaSlope = sqrt(max((1f - (_e367 * _e368)), 0.000001f));
    let _e373 = (*areaShare);
    areaCot = sqrt(((1f / _e373) - 1f));
    let _e377 = areaCot;
    let _e379 = (*upright);
    let _e381 = areaSlope;
    areaCut = clamp(((-(_e377) * _e379) / _e381), -1f, 1f);
    let _e384 = areaSlope;
    let _e385 = areaCut;
    let _e386 = areaCut;
    areaChord = (_e384 * sqrt((1f - (_e385 * _e386))));
    let _e391 = (*upright);
    let _e392 = areaCut;
    let _e395 = areaCot;
    let _e396 = areaChord;
    let _e399 = (*areaShare);
    let _e401 = areaChord;
    let _e402 = areaCot;
    areaSum = ((((_e391 * acos(_e392)) - (_e395 * _e396)) * _e399) + atan2(_e401, _e402));
    let _e405 = areaSum;
    let _e406 = (*areaShare);
    return max(0f, (_e405 / (3.1415927f * _e406)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_13: f32;

    let _e356 = (*a_2);
    let _e357 = (*b_1);
    areaPerp = cross(_e356, _e357);
    let _e359 = areaPerp;
    areaSine = length(_e359);
    let _e361 = areaPerp;
    let _e362 = areaSine;
    if (_e362 > 0.0001f) {
        let _e364 = areaSine;
        let _e365 = (*a_2);
        let _e366 = (*b_1);
        let _e369 = areaSine;
        local_13 = (atan2(_e364, dot(_e365, _e366)) / _e369);
    } else {
        local_13 = 1f;
    }
    let _e371 = local_13;
    return (_e361 * _e371);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_2: vec3<f32>;
    var c_6: vec3<f32>;
    var d_8: vec3<f32>;
    var total_1: vec3<f32>;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var local_14: vec3<f32>;

    let _e368 = (*areaCenter);
    let _e369 = (*areaSide);
    let _e371 = (*areaRise);
    a_3 = normalize(((_e368 - _e369) - _e371));
    let _e374 = (*areaCenter);
    let _e375 = (*areaSide);
    let _e377 = (*areaRise);
    b_2 = normalize(((_e374 + _e375) - _e377));
    let _e380 = (*areaCenter);
    let _e381 = (*areaSide);
    let _e383 = (*areaRise);
    c_6 = normalize(((_e380 + _e381) + _e383));
    let _e386 = (*areaCenter);
    let _e387 = (*areaSide);
    let _e389 = (*areaRise);
    d_8 = normalize(((_e386 - _e387) + _e389));
    let _e392 = a_3;
    param_124 = _e392;
    let _e393 = b_2;
    param_125 = _e393;
    let _e394 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_124), (&param_125));
    let _e395 = b_2;
    param_126 = _e395;
    let _e396 = c_6;
    param_127 = _e396;
    let _e397 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    let _e399 = c_6;
    param_128 = _e399;
    let _e400 = d_8;
    param_129 = _e400;
    let _e401 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    let _e403 = d_8;
    param_130 = _e403;
    let _e404 = a_3;
    param_131 = _e404;
    let _e405 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    total_1 = ((((_e394 + _e397) + _e401) + _e405) * 0.5f);
    let _e408 = total_1;
    let _e409 = (*areaCenter);
    if (dot(_e408, _e409) < 0f) {
        let _e412 = total_1;
        local_14 = -(_e412);
    } else {
        let _e414 = total_1;
        local_14 = _e414;
    }
    let _e415 = local_14;
    return _e415;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_2: f32;
    var local_15: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var nl: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var a2_: f32;
    var f_3: f32;
    var smith: f32;
    var areaLobe: f32;
    var areaFilled: f32;
    var areaRough: f32;
    var areaAcross: vec3<f32>;
    var local_16: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_17: f32;
    var param_139: f32;
    var param_140: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e404 = (*v_5);
    let _e406 = (*n_10);
    areaMirror = reflect(-(_e404), _e406);
    let _e408 = areaMirror;
    let _e409 = (*areaFacing);
    slant_1 = dot(_e408, _e409);
    let _e411 = (*areaCenter_1);
    let _e412 = (*areaFacing);
    areaAhead = dot(_e411, _e412);
    let _e414 = slant_1;
    if (_e414 < -0.0001f) {
        let _e416 = areaAhead;
        let _e417 = slant_1;
        local_15 = (_e416 / _e417);
    } else {
        let _e419 = (*areaCenter_1);
        local_15 = (10000f * length(_e419));
    }
    let _e422 = local_15;
    reach_2 = _e422;
    let _e423 = areaMirror;
    let _e424 = reach_2;
    let _e426 = (*areaCenter_1);
    areaPoint = ((_e423 * _e424) - _e426);
    let _e428 = (*areaCenter_1);
    let _e429 = (*areaSide_1);
    let _e430 = areaPoint;
    let _e431 = (*areaSide_1);
    let _e433 = (*areaSide_1);
    let _e434 = (*areaSide_1);
    let _e440 = (*areaRise_1);
    let _e441 = areaPoint;
    let _e442 = (*areaRise_1);
    let _e444 = (*areaRise_1);
    let _e445 = (*areaRise_1);
    nearest_1 = ((_e428 + (_e429 * clamp((dot(_e430, _e431) / dot(_e433, _e434)), -1f, 1f))) + (_e440 * clamp((dot(_e441, _e442) / dot(_e444, _e445)), -1f, 1f)));
    let _e451 = nearest_1;
    l = normalize(_e451);
    let _e453 = (*v_5);
    let _e454 = l;
    param_132 = (_e453 + _e454);
    let _e456 = (*n_10);
    param_133 = _e456;
    let _e457 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    h_3 = _e457;
    let _e458 = (*n_10);
    let _e459 = l;
    nl = clamp(dot(_e458, _e459), 0f, 1f);
    let _e462 = (*n_10);
    let _e463 = (*v_5);
    nv_1 = clamp(dot(_e462, _e463), 0f, 1f);
    let _e466 = (*n_10);
    let _e467 = h_3;
    nh = clamp(dot(_e466, _e467), 0f, 1f);
    let _e470 = (*v_5);
    let _e471 = h_3;
    vh = clamp(dot(_e470, _e471), 0f, 1f);
    let _e474 = (*roughness_5);
    let _e475 = (*roughness_5);
    let _e477 = (*roughness_5);
    let _e479 = (*roughness_5);
    a2_ = (((_e474 * _e475) * _e477) * _e479);
    let _e481 = nh;
    let _e482 = nh;
    let _e485 = a2_;
    let _e486 = nh;
    let _e488 = nh;
    f_3 = ((1f - (_e481 * _e482)) + ((_e485 * _e486) * _e488));
    let _e491 = nl;
    let _e492 = nv_1;
    let _e493 = nv_1;
    let _e495 = a2_;
    let _e498 = a2_;
    let _e502 = nv_1;
    let _e503 = nl;
    let _e504 = nl;
    let _e506 = a2_;
    let _e509 = a2_;
    smith = ((_e491 * sqrt((((_e492 * _e493) * (1f - _e495)) + _e498))) + (_e502 * sqrt((((_e503 * _e504) * (1f - _e506)) + _e509))));
    let _e514 = smith;
    if (_e514 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e516 = a2_;
    let _e517 = f_3;
    let _e519 = f_3;
    let _e522 = smith;
    let _e525 = nl;
    areaLobe = (((_e516 / ((3.1415927f * _e517) * _e519)) * (0.5f / _e522)) * _e525);
    let _e527 = areaLobe;
    let _e528 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e527 * _e528), 50f))));
    let _e534 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e534);
    let _e536 = areaRough;
    if (_e536 < 1f) {
        let _e538 = (*v_5);
        let _e539 = (*n_10);
        let _e542 = (*n_10)[0u];
        if (abs(_e542) < 0.9f) {
            let _e545 = (*n_10);
            local_16 = normalize(cross(_e545, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e548 = (*n_10);
            local_16 = normalize(cross(_e548, vec3<f32>(0f, 1f, 0f)));
        }
        param_134 = cross(_e538, _e539);
        let _e551 = local_16;
        param_135 = _e551;
        let _e552 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        areaAcross = _e552;
        let _e553 = (*roughness_5);
        let _e555 = (*roughness_5);
        areaWide = ((2f * _e553) * _e555);
        let _e557 = areaWide;
        let _e558 = nv_1;
        areaNarrow = (_e557 * max(_e558, 0.05f));
        let _e561 = areaAcross;
        let _e562 = areaWide;
        let _e564 = (_e561 / vec3(_e562));
        let _e565 = areaAcross;
        let _e566 = areaMirror;
        let _e568 = areaNarrow;
        let _e570 = (cross(_e565, _e566) / vec3(_e568));
        let _e571 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e564.x, _e564.y, _e564.z), vec3<f32>(_e570.x, _e570.y, _e570.z), vec3<f32>(_e571.x, _e571.y, _e571.z)));
        let _e586 = areaSqueeze;
        let _e587 = (*areaCenter_1);
        let _e589 = areaSqueeze;
        let _e590 = (*areaSide_1);
        let _e592 = areaSqueeze;
        let _e593 = (*areaRise_1);
        param_136 = (_e586 * _e587);
        param_137 = (_e589 * _e590);
        param_138 = (_e592 * _e593);
        let _e595 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_136), (&param_137), (&param_138));
        areaGathered = _e595;
        let _e596 = areaGathered;
        areaShare_1 = length(_e596);
        let _e598 = areaSqueeze;
        let _e599 = l;
        areaToward = (_e598 * _e599);
        let _e601 = areaToward;
        let _e602 = areaToward;
        areaSpread = dot(_e601, _e602);
        let _e605 = areaToward[2u];
        let _e607 = areaWide;
        let _e609 = areaNarrow;
        let _e611 = areaSpread;
        let _e613 = areaSpread;
        areaDensity = (max(_e605, 0f) / ((((3.1415927f * _e607) * _e609) * _e611) * _e613));
        let _e616 = areaShare_1;
        if (_e616 > 0.000000001f) {
            let _e618 = areaShare_1;
            let _e621 = areaGathered[2u];
            let _e622 = areaShare_1;
            let _e624 = areaShare_1;
            param_139 = (_e621 / _e622);
            param_140 = (_e624 / 3.1415927f);
            let _e626 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_139), (&param_140));
            let _e628 = areaLobe;
            let _e629 = areaDensity;
            local_17 = (((_e618 / 3.1415927f) * _e626) * min((_e628 / max(_e629, 0.000000001f)), 1.5f));
        } else {
            local_17 = 0f;
        }
        let _e634 = local_17;
        areaInLobe = _e634;
        let _e635 = areaInLobe;
        let _e636 = areaFilled;
        let _e637 = areaRough;
        areaFilled = mix(_e635, _e636, _e637);
    }
    let _e639 = vh;
    schlick = pow((1f - _e639), 5f);
    let _e642 = schlick;
    let _e647 = (*base_3);
    let _e648 = schlick;
    let _e651 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e642)))), mix(_e647, vec3<f32>(1f, 1f, 1f), vec3(_e648)), vec3(_e651));
    let _e654 = areaFresnel;
    let _e655 = (*highlight);
    let _e656 = areaFilled;
    let _e659 = (*solidAngle);
    return (_e654 * (((_e655 * _e656) * 3.1415927f) / max(_e659, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_7: ptr<function, f32>) -> f32 {
    var k_3: i32;
    var before_1: f32;
    var local_18: f32;
    var local_19: f32;
    var smokeAfter: f32;
    var local_20: f32;

    let _e360 = (*at_7);
    (*at_7) = clamp(_e360, 0f, 8f);
    let _e362 = (*at_7);
    k_3 = min(i32(_e362), 7i);
    let _e365 = k_3;
    if (_e365 == 0i) {
        local_18 = 0f;
    } else {
        let _e367 = k_3;
        if (_e367 <= 4i) {
            let _e369 = k_3;
            let _e372 = (*smokeNear)[(_e369 - 1i)];
            local_19 = _e372;
        } else {
            let _e373 = k_3;
            let _e376 = (*smokeFar)[(_e373 - 5i)];
            local_19 = _e376;
        }
        let _e377 = local_19;
        local_18 = _e377;
    }
    let _e378 = local_18;
    before_1 = _e378;
    let _e379 = k_3;
    if (_e379 < 4i) {
        let _e381 = k_3;
        let _e383 = (*smokeNear)[_e381];
        local_20 = _e383;
    } else {
        let _e384 = k_3;
        let _e387 = (*smokeFar)[(_e384 - 4i)];
        local_20 = _e387;
    }
    let _e388 = local_20;
    smokeAfter = _e388;
    let _e389 = before_1;
    let _e390 = smokeAfter;
    let _e391 = (*at_7);
    let _e392 = k_3;
    return exp(-(mix(_e389, _e390, (_e391 - f32(_e392)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e352 = (*index_2);
    let _e354 = (*index_2);
    let _e358 = textureLoad(localLightDataTexture, vec2<i32>((_e352 & 255i), (_e354 >> u32(8i))), 0i);
    return _e358;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_8: f32;
    var param_141: i32;
    var param_142: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_21: vec2<f32>;
    var uv_4: vec2<f32>;
    var first_1: vec2<f32>;
    var f_4: vec2<f32>;
    var origin_1: vec2<i32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n_11: i32;
    var smokeStep: vec2<i32>;
    var texel_2: vec2<i32>;
    var share_1: f32;
    var local_22: f32;
    var local_23: f32;
    var param_143: vec4<f32>;
    var param_144: vec4<f32>;
    var param_145: f32;
    var phi_2766_: bool;
    var phi_2785_: bool;

    let _e379 = unnamed_1.localLights[1i][3u];
    let _e381 = (*i_7);
    let _e385 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e379) + (3i * (_e381 - i32(_e385))));
    let _e390 = (*ray_1);
    let _e392 = smokeMore;
    param_141 = (_e392 + 1i);
    let _e394 = lightTexel_u0028_i1_u003b((&param_141));
    let _e397 = smokeMore;
    param_142 = (_e397 + 2i);
    let _e399 = lightTexel_u0028_i1_u003b((&param_142));
    at_8 = ((length(_e390) - _e394.w) * _e399.w);
    let _e402 = at_8;
    if (_e402 <= 0f) {
        return 1f;
    }
    let _e404 = (*ray_1);
    let _e406 = (*ray_1)[0u];
    let _e409 = (*ray_1)[1u];
    let _e413 = (*ray_1)[2u];
    o_1 = (_e404 / vec3(max(((abs(_e406) + abs(_e409)) + abs(_e413)), 0.000000001f)));
    let _e420 = o_1[2u];
    if (_e420 >= 0f) {
        let _e422 = o_1;
        local_21 = _e422.xy;
    } else {
        let _e424 = o_1;
        let _e430 = o_1[0u];
        let _e434 = o_1[1u];
        local_21 = ((vec2(1f) - abs(_e424.yx)) * vec2<f32>(select(-1f, 1f, (_e430 >= 0f)), select(-1f, 1f, (_e434 >= 0f))));
    }
    let _e439 = local_21;
    q_2 = _e439;
    let _e440 = q_2;
    uv_4 = ((((_e440 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e447 = uv_4;
    first_1 = floor(_e447);
    let _e449 = uv_4;
    let _e450 = first_1;
    f_4 = (_e449 - _e450);
    let _e455 = unnamed_1.smokeMap[3i][0u];
    let _e457 = (*smokeSlot);
    let _e470 = unnamed_1.smokeMap[3i][1u];
    let _e472 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e455) + (128i * (_e457 - (i32(floor((f32(_e457) / f32(2i)))) * 2i)))), (i32(_e470) + (64i * (_e472 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e477 = n_11;
        if (_e477 < 4i) {
            let _e479 = n_11;
            let _e481 = n_11;
            smokeStep = vec2<i32>((_e479 & 1i), (_e481 >> u32(1i)));
            let _e485 = first_1;
            let _e487 = smokeStep;
            texel_2 = (vec2<i32>(_e485) + _e487);
            let _e490 = smokeStep[0u];
            if (_e490 == 1i) {
                let _e493 = f_4[0u];
                local_22 = _e493;
            } else {
                let _e495 = f_4[0u];
                local_22 = (1f - _e495);
            }
            let _e497 = local_22;
            let _e499 = smokeStep[1u];
            if (_e499 == 1i) {
                let _e502 = f_4[1u];
                local_23 = _e502;
            } else {
                let _e504 = f_4[1u];
                local_23 = (1f - _e504);
            }
            let _e506 = local_23;
            share_1 = (_e497 * _e506);
            let _e509 = texel_2[0u];
            let _e510 = (_e509 < 0i);
            phi_2766_ = _e510;
            if !(_e510) {
                let _e513 = texel_2[0u];
                phi_2766_ = (_e513 > 63i);
            }
            let _e516 = phi_2766_;
            if _e516 {
                let _e518 = texel_2[0u];
                let _e521 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e518, 0i, 63i), (63i - _e521));
            }
            let _e525 = texel_2[1u];
            let _e526 = (_e525 < 0i);
            phi_2785_ = _e526;
            if !(_e526) {
                let _e529 = texel_2[1u];
                phi_2785_ = (_e529 > 63i);
            }
            let _e532 = phi_2785_;
            if _e532 {
                let _e534 = texel_2[0u];
                let _e537 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e534), clamp(_e537, 0i, 63i));
            }
            let _e540 = origin_1;
            let _e541 = texel_2;
            texel_2 = (_e540 + (clamp(_e541, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e545 = share_1;
            let _e546 = texel_2;
            let _e547 = textureLoad(localLightDataTexture, _e546, 0i);
            let _e549 = smokeNear_1;
            smokeNear_1 = (_e549 + (_e547 * _e545));
            let _e551 = share_1;
            let _e552 = texel_2;
            let _e554 = textureLoad(localLightDataTexture, (_e552 + vec2<i32>(1i, 0i)), 0i);
            let _e556 = smokeFar_1;
            smokeFar_1 = (_e556 + (_e554 * _e551));
            continue;
        } else {
            break;
        }
        continuing {
            let _e558 = n_11;
            n_11 = (_e558 + 1i);
        }
    }
    let _e560 = smokeNear_1;
    param_143 = _e560;
    let _e561 = smokeFar_1;
    param_144 = _e561;
    let _e562 = at_8;
    param_145 = _e562;
    let _e563 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_143), (&param_144), (&param_145));
    return _e563;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_24: f32;

    let _e353 = (*gap_3);
    if (_e353 <= 0f) {
        local_24 = 1f;
    } else {
        let _e355 = (*gap_3);
        let _e357 = lightDepth;
        local_24 = exp((-(_e355) / max(_e357, 0.000001f)));
    }
    let _e361 = local_24;
    return _e361;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e351 = lightDepth;
    return (_e351 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_146: i32;
    var param_147: i32;
    var param_148: i32;
    var param_149: i32;

    let _e360 = unnamed_1.localLights[0i][0u];
    let _e363 = (*tile_1);
    at_9 = ((4i * i32(_e360)) + (4i * _e363));
    let _e366 = at_9;
    param_146 = _e366;
    let _e367 = lightTexel_u0028_i1_u003b((&param_146));
    let _e368 = at_9;
    param_147 = (_e368 + 1i);
    let _e370 = lightTexel_u0028_i1_u003b((&param_147));
    let _e371 = at_9;
    param_148 = (_e371 + 2i);
    let _e373 = lightTexel_u0028_i1_u003b((&param_148));
    let _e374 = at_9;
    param_149 = (_e374 + 3i);
    let _e376 = lightTexel_u0028_i1_u003b((&param_149));
    return mat4x4<f32>(vec4<f32>(_e367.x, _e367.y, _e367.z, _e367.w), vec4<f32>(_e370.x, _e370.y, _e370.z, _e370.w), vec4<f32>(_e373.x, _e373.y, _e373.z, _e373.w), vec4<f32>(_e376.x, _e376.y, _e376.z, _e376.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_25: i32;
    var param_152: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_153: i32;
    var p_5: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel_3: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_154: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_155: f32;
    var b_3: f32;
    var param_156: f32;
    var c_7: f32;
    var param_157: f32;
    var d_9: f32;
    var param_158: f32;
    var phi_4286_: bool;
    var phi_4297_: bool;

    let _e400 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e400));
    let _e404 = size_4[0u];
    tile_2 = vec2((_e404 / 6f));
    let _e407 = (*setting);
    slot = (i32(_e407) - 1i);
    let _e411 = size_4[1u];
    let _e413 = tile_2[1u];
    rows = i32(((_e411 / _e413) + 0.5f));
    let _e417 = (*distanceToLight);
    let _e420 = tile_2[0u];
    footprint = ((2f * _e417) / _e420);
    let _e422 = (*shadowSpread);
    let _e423 = footprint;
    footprint = (_e423 * _e422);
    let _e425 = surfaceNormal;
    param_150 = _e425;
    param_151 = vec3<f32>(0f, 1f, 0f);
    let _e426 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
    normal = _e426;
    let _e427 = normal;
    let _e428 = (*l_1);
    nl_1 = dot(_e427, _e428);
    let _e430 = nl_1;
    if (_e430 < 0f) {
        let _e432 = normal;
        normal = -(_e432);
    }
    let _e434 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e434 > 1f));
    let _e437 = world;
    let _e438 = shadowOffset;
    let _e440 = footprint;
    let _e441 = normal;
    let _e442 = nl_1;
    let _e443 = nl_1;
    let _e449 = towardLight;
    let _e450 = (*l_1);
    receiver = ((_e437 + _e438) + (((_e441 * sqrt(max(0f, (1f - (_e442 * _e443))))) + (_e450 * _e449)) * _e440));
    let _e455 = (*spot);
    if _e455 {
        local_25 = 0i;
    } else {
        let _e456 = receiver;
        let _e457 = (*position);
        param_152 = (_e456 - _e457);
        let _e459 = pointFace_u0028_vf3_u003b((&param_152));
        local_25 = _e459;
    }
    let _e460 = local_25;
    face_3 = _e460;
    let _e461 = slot;
    let _e462 = rows;
    let _e464 = face_3;
    let _e466 = slot;
    let _e467 = rows;
    cell_2 = vec2<i32>(((_e461 / _e462) + _e464), (_e466 - (i32(floor((f32(_e466) / f32(_e467)))) * _e467)));
    let _e477 = cell_2[1u];
    let _e480 = cell_2[0u];
    param_153 = ((6i * _e477) + _e480);
    let _e482 = localShadowMatrix_u0028_i1_u003b((&param_153));
    let _e483 = receiver;
    clip_3 = (_e482 * vec4<f32>(_e483.x, _e483.y, _e483.z, 1f));
    let _e490 = clip_3[3u];
    if (_e490 <= 0f) {
        return 1f;
    }
    let _e492 = clip_3;
    let _e495 = clip_3[3u];
    p_5 = (_e492.xyz / vec3(_e495));
    let _e499 = p_5[2u];
    let _e500 = (_e499 < 0f);
    phi_4286_ = _e500;
    if !(_e500) {
        let _e503 = p_5[2u];
        phi_4286_ = (_e503 > 1f);
    }
    let _e506 = phi_4286_;
    phi_4297_ = _e506;
    if !(_e506) {
        let _e508 = p_5;
        phi_4297_ = any((abs(_e508.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e514 = phi_4297_;
    if _e514 {
        return 1f;
    }
    let _e515 = p_5;
    uv_5 = ((_e515.xy * 0.5f) + vec2(0.5f));
    let _e521 = uv_5[1u];
    uv_5[1u] = (1f - _e521);
    let _e524 = uv_5;
    let _e525 = tile_2;
    texel_3 = ((_e524 * _e525) - vec2(0.5f));
    let _e529 = texel_3;
    first_2 = (floor(_e529) + vec2(0.5f));
    let _e533 = tile_2;
    let _e534 = cell_2;
    origin_2 = (_e533 * vec2<f32>(_e534));
    let _e537 = origin_2;
    let _e538 = first_2;
    let _e539 = tile_2;
    let _e544 = size_4;
    lo_4 = ((_e537 + clamp(_e538, vec2<f32>(0.5f, 0.5f), (_e539 - vec2(0.5f)))) / _e544);
    let _e546 = origin_2;
    let _e547 = first_2;
    let _e550 = tile_2;
    let _e555 = size_4;
    hi_4 = ((_e546 + clamp((_e547 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e550 - vec2(0.5f)))) / _e555);
    let _e557 = texel_3;
    f_5 = fract(_e557);
    let _e560 = p_5[2u];
    z = (_e560 - 0.0000005f);
    let _e562 = lo_4;
    let _e563 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e562, 0f);
    let _e566 = hi_4[0u];
    let _e568 = lo_4[1u];
    let _e570 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e566, _e568), 0f);
    let _e573 = lo_4[0u];
    let _e575 = hi_4[1u];
    let _e577 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e573, _e575), 0f);
    let _e579 = hi_4;
    let _e580 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e579, 0f);
    storedDepth = vec4<f32>(_e563.x, _e570.x, _e577.x, _e580.x);
    let _e583 = entersSurface_u0028_();
    lightEnters = _e583;
    let _e584 = lightEnters;
    if _e584 {
        let _e586 = cell_2[1u];
        let _e589 = cell_2[0u];
        param_154 = ((6i * _e586) + _e589);
        let _e591 = localShadowMatrix_u0028_i1_u003b((&param_154));
        m = _e591;
        let _e594 = m[0][2u];
        let _e597 = m[1][2u];
        let _e600 = m[2][2u];
        alongZ = vec3<f32>(_e594, _e597, _e600);
        let _e604 = m[0][3u];
        let _e607 = m[1][3u];
        let _e610 = m[2][3u];
        alongW = vec3<f32>(_e604, _e607, _e610);
        let _e612 = alongZ;
        let _e613 = alongW;
        let _e615 = alongW;
        let _e616 = alongW;
        slope = (dot(_e612, _e613) / dot(_e615, _e616));
        let _e621 = m[3][2u];
        let _e622 = slope;
        let _e625 = m[3][3u];
        start_2 = (_e621 - (_e622 * _e625));
        let _e629 = clip_3[3u];
        let _e630 = start_2;
        let _e631 = storedDepth;
        let _e632 = slope;
        gap_4 = (vec4(_e629) - (vec4(_e630) / min((_e631 - vec4(_e632)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e641 = gap_4[0u];
        param_155 = _e641;
        let _e642 = pastOccluder_u0028_f1_u003b((&param_155));
        a_4 = _e642;
        let _e644 = gap_4[1u];
        param_156 = _e644;
        let _e645 = pastOccluder_u0028_f1_u003b((&param_156));
        b_3 = _e645;
        let _e647 = gap_4[2u];
        param_157 = _e647;
        let _e648 = pastOccluder_u0028_f1_u003b((&param_157));
        c_7 = _e648;
        let _e650 = gap_4[3u];
        param_158 = _e650;
        let _e651 = pastOccluder_u0028_f1_u003b((&param_158));
        d_9 = _e651;
    } else {
        let _e652 = z;
        let _e654 = storedDepth[0u];
        a_4 = step(_e652, _e654);
        let _e656 = z;
        let _e658 = storedDepth[1u];
        b_3 = step(_e656, _e658);
        let _e660 = z;
        let _e662 = storedDepth[2u];
        c_7 = step(_e660, _e662);
        let _e664 = z;
        let _e666 = storedDepth[3u];
        d_9 = step(_e664, _e666);
    }
    let _e668 = a_4;
    let _e669 = b_3;
    let _e671 = f_5[0u];
    let _e673 = c_7;
    let _e674 = d_9;
    let _e676 = f_5[0u];
    let _e679 = f_5[1u];
    let _e681 = (*setting);
    return mix(mix(mix(_e668, _e669, _e671), mix(_e673, _e674, _e676), _e679), 1f, fract(_e681));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_6: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_26: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e375 = (*v_6);
    let _e376 = (*l_2);
    param_159 = (_e375 + _e376);
    let _e378 = (*n_12);
    param_160 = _e378;
    let _e379 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
    h_4 = _e379;
    let _e380 = (*n_12);
    let _e381 = (*l_2);
    nl_2 = clamp(dot(_e380, _e381), 0f, 1f);
    let _e384 = (*n_12);
    let _e385 = (*v_6);
    nv_2 = clamp(dot(_e384, _e385), 0f, 1f);
    let _e388 = (*n_12);
    let _e389 = h_4;
    nh_1 = clamp(dot(_e388, _e389), 0f, 1f);
    let _e392 = (*v_6);
    let _e393 = h_4;
    vh_1 = clamp(dot(_e392, _e393), 0f, 1f);
    let _e396 = (*roughness_6);
    let _e397 = (*roughness_6);
    alpha = (_e396 * _e397);
    let _e399 = alpha;
    let _e400 = alpha;
    a2_1 = (_e399 * _e400);
    let _e402 = nh_1;
    let _e403 = nh_1;
    let _e406 = a2_1;
    let _e407 = nh_1;
    let _e409 = nh_1;
    f_6 = ((1f - (_e402 * _e403)) + ((_e406 * _e407) * _e409));
    let _e412 = a2_1;
    let _e413 = f_6;
    let _e415 = f_6;
    distribution = (_e412 / ((3.1415927f * _e413) * _e415));
    let _e418 = nl_2;
    let _e419 = nv_2;
    let _e420 = nv_2;
    let _e422 = a2_1;
    let _e425 = a2_1;
    let _e429 = nv_2;
    let _e430 = nl_2;
    let _e431 = nl_2;
    let _e433 = a2_1;
    let _e436 = a2_1;
    smith_1 = ((_e418 * sqrt((((_e419 * _e420) * (1f - _e422)) + _e425))) + (_e429 * sqrt((((_e430 * _e431) * (1f - _e433)) + _e436))));
    let _e441 = smith_1;
    if (_e441 > 0f) {
        let _e443 = (*highlight_1);
        let _e444 = distribution;
        let _e446 = smith_1;
        local_26 = ((_e443 * _e444) * (0.5f / _e446));
    } else {
        local_26 = 0f;
    }
    let _e449 = local_26;
    specular = _e449;
    let _e450 = vh_1;
    schlick_1 = pow((1f - _e450), 5f);
    let _e453 = (*base_4);
    let _e456 = specular;
    let _e458 = schlick_1;
    dielectric = mix((_e453 / vec3(3.1415927f)), vec3(_e456), vec3((1f * (0.04f + (0.96f * _e458)))));
    let _e464 = (*base_4);
    let _e465 = schlick_1;
    let _e468 = specular;
    metal = (mix(_e464, vec3<f32>(1f, 1f, 1f), vec3(_e465)) * _e468);
    let _e470 = nl_2;
    let _e472 = dielectric;
    let _e473 = metal;
    let _e474 = (*metallic_3);
    return (mix(_e472, _e473, vec3(_e474)) * (3.1415927f * _e470));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e355 = (*scatter)[0u];
    let _e357 = (*scatter)[1u];
    let _e359 = (*scatter)[2u];
    mostScatter = max(_e355, max(_e357, _e359));
    let _e362 = (*shadow_1);
    let _e365 = mostScatter;
    let _e366 = (*scatter);
    return pow(vec3(max(_e362, 0.00001f)), clamp((vec3(_e365) / max(_e366, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_163: vec3<f32>;
    var param_164: f32;
    var param_165: f32;
    var param_166: f32;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;

    let _e373 = (*v_7);
    let _e374 = (*l_3);
    param_161 = (_e373 + _e374);
    let _e376 = (*n_13);
    param_162 = _e376;
    let _e377 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_161), (&param_162));
    h_5 = _e377;
    let _e378 = (*n_13);
    let _e379 = (*l_3);
    let _e382 = (*smoothNormal);
    let _e383 = (*l_3);
    let _e386 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e378, _e379)), vec3(dot(_e382, _e383)), min((_e386 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e390 = facing_1;
    let _e391 = (*scatter_1);
    let _e393 = (*scatter_1);
    wrapLight = clamp(((_e390 + _e391) / (vec3(1f) + _e393)), vec3(0f), vec3(1f));
    let _e400 = wrapLight;
    let _e402 = (*scatter_1);
    let _e406 = (*scatter_1);
    let _e410 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e400, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e402)) * (vec3(2f) + _e406)) / (vec3(2f) + (_e410 * 2f)));
    let _e415 = (*v_7);
    let _e416 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e415, _e416), 0f, 1f)), 5f))));
    let _e424 = (*base_5);
    let _e425 = fresnel;
    let _e428 = wrapDiffuse;
    param_163 = vec3<f32>(0f, 0f, 0f);
    param_164 = 0f;
    let _e430 = (*roughness_7);
    param_165 = _e430;
    let _e431 = (*highlight_2);
    param_166 = _e431;
    let _e432 = (*n_13);
    param_167 = _e432;
    let _e433 = (*v_7);
    param_168 = _e433;
    let _e434 = (*l_3);
    param_169 = _e434;
    let _e435 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166), (&param_167), (&param_168), (&param_169));
    return (((_e424 * (1f - _e425)) * _e428) + _e435);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e353 = (*width_1);
    let _e355 = (*offset);
    let _e357 = (*offset);
    let _e359 = (*width_1);
    let _e360 = (*width_1);
    return ((0.3989423f / _e353) * exp((((-0.5f * _e355) * _e357) / (_e359 * _e360))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_8: ptr<function, f32>, highlight_3: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var param_170: f32;
    var param_171: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_172: f32;
    var param_173: f32;
    var edge_3: f32;
    var param_174: f32;
    var param_175: f32;
    var facing_2: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e387 = (*highlight_3);
    (*highlight_3) = (_e387 * 1f);
    let _e389 = (*t_2);
    let _e390 = (*l_4);
    sinL = clamp(dot(_e389, _e390), -1f, 1f);
    let _e393 = (*t_2);
    let _e394 = (*v_8);
    sinV = clamp(dot(_e393, _e394), -1f, 1f);
    let _e397 = sinV;
    let _e399 = sinL;
    cosD = cos((0.5f * abs((asin(_e397) - asin(_e399)))));
    let _e405 = (*l_4);
    let _e406 = sinL;
    let _e407 = (*t_2);
    lAcross = (_e405 - (_e407 * _e406));
    let _e410 = (*v_8);
    let _e411 = sinV;
    let _e412 = (*t_2);
    vAcross = (_e410 - (_e412 * _e411));
    let _e415 = lAcross;
    let _e416 = vAcross;
    let _e418 = lAcross;
    let _e419 = lAcross;
    let _e421 = vAcross;
    let _e422 = vAcross;
    cosPhi = (dot(_e415, _e416) * inverseSqrt(((dot(_e418, _e419) * dot(_e421, _e422)) + 0.000001f)));
    let _e428 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e428)), 0f, 1f));
    let _e433 = (*roughness_8);
    let _e434 = (*roughness_8);
    width_2 = max((_e433 * _e434), 0.03f);
    let _e439 = unnamed.drawFiber[1u];
    scaleLean = _e439;
    let _e440 = sinL;
    let _e441 = sinV;
    sinSum = (_e440 + _e441);
    let _e443 = (*v_8);
    let _e444 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e443, _e444))), 0f, 1f))), 5f);
    let _e452 = (*base_6);
    hairPigment = clamp(_e452, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e454 = (*highlight_3);
    let _e455 = sinSum;
    let _e456 = scaleLean;
    let _e459 = width_2;
    param_170 = _e459;
    param_171 = (_e455 + (2f * _e456));
    let _e460 = strandLobe_u0028_f1_u003b_f1_u003b((&param_170), (&param_171));
    let _e463 = cosHalf;
    let _e465 = grazeWeight;
    light_7 = vec3(((((_e454 * _e460) * 0.25f) * _e463) * (0.0465f + (0.9535f * _e465))));
    let _e470 = cosD;
    let _e472 = cosD;
    bentIndex = ((1.19f / _e470) + (0.36f * _e472));
    let _e475 = cosPhi;
    let _e478 = bentIndex;
    let _e481 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e475)) / _e478)) * _e481);
    let _e483 = cosD;
    let _e484 = h_6;
    let _e485 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e483 * sqrt(clamp((1f - (_e484 * _e485)), 0f, 1f)))), 5f))));
    let _e496 = hairPigment;
    let _e497 = h_6;
    let _e498 = h_6;
    let _e500 = bentIndex;
    let _e501 = bentIndex;
    let _e508 = cosD;
    passOnce = pow(_e496, vec3(((0.5f * sqrt(clamp((1f - ((_e497 * _e498) / (_e500 * _e501))), 0f, 1f))) / _e508)));
    let _e514 = unnamed.drawFiber[0u];
    let _e515 = width_2;
    let _e517 = sinSum;
    let _e518 = scaleLean;
    param_172 = (0.5f * _e515);
    param_173 = (_e517 - _e518);
    let _e520 = strandLobe_u0028_f1_u003b_f1_u003b((&param_172), (&param_173));
    let _e522 = cosPhi;
    let _e527 = passIn;
    let _e529 = passIn;
    let _e531 = passOnce;
    let _e533 = light_7;
    light_7 = (_e533 + (_e531 * ((((_e514 * _e520) * exp(((-3.65f * _e522) - 3.98f))) * _e527) * _e529)));
    let _e535 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e535)), 5f))));
    let _e542 = (*highlight_3);
    let _e543 = width_2;
    let _e545 = sinSum;
    let _e546 = scaleLean;
    param_174 = (2f * _e543);
    param_175 = (_e545 - (4f * _e546));
    let _e549 = strandLobe_u0028_f1_u003b_f1_u003b((&param_174), (&param_175));
    let _e551 = cosPhi;
    let _e556 = edge_3;
    let _e558 = edge_3;
    let _e560 = edge_3;
    let _e563 = hairPigment;
    let _e564 = cosD;
    let _e569 = light_7;
    light_7 = (_e569 + (pow(_e563, vec3((0.8f / _e564))) * (((((_e542 * _e549) * exp(((17f * _e551) - 16.78f))) * _e556) * _e558) * (1f - _e560))));
    let _e571 = vAcross;
    param_176 = _e571;
    let _e572 = (*v_8);
    param_177 = _e572;
    let _e573 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    facing_2 = _e573;
    let _e574 = facing_2;
    let _e575 = (*l_4);
    wrapLight_1 = clamp(((dot(_e574, _e575) + 1f) * 0.25f), 0f, 1f);
    let _e580 = hairPigment;
    pigmentLuma = max(dot(_e580, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e583 = hairPigment;
    let _e585 = wrapLight_1;
    let _e589 = hairPigment;
    let _e590 = pigmentLuma;
    let _e593 = (*shadow_2);
    let _e598 = light_7;
    light_7 = (_e598 + (((sqrt(_e583) * _e585) / vec3(3.1415927f)) * pow((_e589 / vec3(_e590)), vec3((1f - _e593)))));
    let _e600 = light_7;
    return (max(_e600, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_8: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_4: f32;
    var count_4: f32;
    var size_5: f32;
    var radius: f32;
    var m_1: mat4x4<f32>;
    var c_8: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_6: vec2<f32>;
    var det: f32;
    var slope_1: vec2<f32>;
    var local_27: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_5: vec2<f32>;
    var hi_5: vec2<f32>;
    var v_9: f32;
    var lightEnters_1: bool;
    var offset_1: vec2<f32>;
    var q_3: vec2<f32>;
    var plane: f32;
    var d_10: f32;
    var local_28: f32;
    var param_178: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_11: f32;
    var local_29: f32;
    var param_179: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_30: f32;
    var param_180: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_31: f32;
    var param_181: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_32: f32;
    var param_182: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_33: f32;
    var param_183: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_34: f32;
    var param_184: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_35: f32;
    var param_185: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_36: f32;
    var param_186: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_37: f32;
    var param_187: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_38: f32;
    var param_188: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_39: f32;
    var param_189: f32;

    let _e448 = (*i_8);
    let _e451 = unnamed_1.cascadeTexels[_e448];
    texel_4 = _e451;
    let _e454 = unnamed_1.cascadeView[3u];
    count_4 = _e454;
    let _e455 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e455).y);
    let _e461 = unnamed_1.cascadeSettings[1u];
    let _e462 = texel_4;
    let _e463 = size_5;
    let _e466 = size_5;
    radius = max((_e461 / (_e462 * _e463)), (1.5f / _e466));
    let _e469 = (*i_8);
    let _e472 = unnamed_1.cascadeMatrices[_e469];
    m_1 = _e472;
    let _e473 = m_1;
    let _e474 = (*p_6);
    let _e475 = (*n_14);
    let _e476 = texel_4;
    let _e479 = (_e474 + (_e475 * (1.4f * _e476)));
    c_8 = (_e473 * vec4<f32>(_e479.x, _e479.y, _e479.z, 1f));
    let _e485 = m_1;
    let _e486 = (*dpdx_);
    ex = (_e485 * vec4<f32>(_e486.x, _e486.y, _e486.z, 0f)).xyz;
    let _e493 = m_1;
    let _e494 = (*dpdy_);
    ey = (_e493 * vec4<f32>(_e494.x, _e494.y, _e494.z, 0f)).xyz;
    let _e501 = ex;
    ux = (_e501.xy * 0.5f);
    let _e504 = ey;
    uy = (_e504.xy * 0.5f);
    let _e507 = c_8;
    uv_6 = ((_e507.xy * 0.5f) + vec2(0.5f));
    let _e513 = uv_6[1u];
    uv_6[1u] = (1f - _e513);
    let _e517 = ux[1u];
    ux[1u] = -(_e517);
    let _e521 = uy[1u];
    uy[1u] = -(_e521);
    let _e525 = ux[0u];
    let _e527 = uy[1u];
    let _e530 = ux[1u];
    let _e532 = uy[0u];
    det = ((_e525 * _e527) - (_e530 * _e532));
    let _e535 = det;
    if (abs(_e535) > 0.00000000000001f) {
        let _e539 = ex[2u];
        let _e541 = uy[1u];
        let _e544 = ey[2u];
        let _e546 = ux[1u];
        let _e550 = ey[2u];
        let _e552 = ux[0u];
        let _e555 = ex[2u];
        let _e557 = uy[0u];
        let _e561 = det;
        local_27 = (vec2<f32>(((_e539 * _e541) - (_e544 * _e546)), ((_e550 * _e552) - (_e555 * _e557))) / vec2(_e561));
    } else {
        local_27 = vec2<f32>(0f, 0f);
    }
    let _e564 = local_27;
    slope_1 = _e564;
    let _e565 = radius;
    let _e567 = texel_4;
    let _e569 = size_5;
    let _e571 = (*i_8);
    let _e574 = unnamed_1.cascadeDepths[_e571];
    limit_1 = ((((4f * _e565) * _e567) * _e569) / _e574);
    let _e577 = c_8[2u];
    let _e578 = texel_4;
    let _e580 = (*i_8);
    let _e583 = unnamed_1.cascadeDepths[_e580];
    let _e586 = slope_1;
    let _e588 = size_5;
    let _e590 = limit_1;
    z_1 = ((_e577 - ((0.6f * _e578) / _e583)) - min((length(_e586) / _e588), _e590));
    let _e593 = size_5;
    lo_5 = vec2((0.5f / _e593));
    let _e596 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e596);
    v_9 = 0f;
    let _e598 = entersSurface_u0028_();
    lightEnters_1 = _e598;
    let _e599 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e599);
    let _e601 = uv_6;
    let _e602 = offset_1;
    let _e604 = lo_5;
    let _e605 = hi_5;
    q_3 = clamp((_e601 + _e602), _e604, _e605);
    let _e607 = z_1;
    let _e608 = slope_1;
    let _e609 = offset_1;
    let _e611 = limit_1;
    let _e613 = limit_1;
    plane = (_e607 + clamp(dot(_e608, _e609), -(_e611), _e613));
    let _e616 = (*i_8);
    let _e619 = q_3[0u];
    let _e621 = count_4;
    let _e624 = q_3[1u];
    let _e626 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e616) + _e619) / _e621), _e624), 0f);
    d_10 = _e626.x;
    let _e628 = lightEnters_1;
    if _e628 {
        let _e629 = plane;
        let _e630 = d_10;
        let _e632 = (*i_8);
        let _e635 = unnamed_1.cascadeDepths[_e632];
        param_178 = ((_e629 - _e630) * _e635);
        let _e637 = pastOccluder_u0028_f1_u003b((&param_178));
        local_28 = _e637;
    } else {
        let _e638 = plane;
        let _e639 = d_10;
        local_28 = step(_e638, _e639);
    }
    let _e641 = local_28;
    let _e642 = v_9;
    v_9 = (_e642 + _e641);
    let _e644 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e644);
    let _e646 = uv_6;
    let _e647 = offset_2;
    let _e649 = lo_5;
    let _e650 = hi_5;
    q_4 = clamp((_e646 + _e647), _e649, _e650);
    let _e652 = z_1;
    let _e653 = slope_1;
    let _e654 = offset_2;
    let _e656 = limit_1;
    let _e658 = limit_1;
    plane_1 = (_e652 + clamp(dot(_e653, _e654), -(_e656), _e658));
    let _e661 = (*i_8);
    let _e664 = q_4[0u];
    let _e666 = count_4;
    let _e669 = q_4[1u];
    let _e671 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e661) + _e664) / _e666), _e669), 0f);
    d_11 = _e671.x;
    let _e673 = lightEnters_1;
    if _e673 {
        let _e674 = plane_1;
        let _e675 = d_11;
        let _e677 = (*i_8);
        let _e680 = unnamed_1.cascadeDepths[_e677];
        param_179 = ((_e674 - _e675) * _e680);
        let _e682 = pastOccluder_u0028_f1_u003b((&param_179));
        local_29 = _e682;
    } else {
        let _e683 = plane_1;
        let _e684 = d_11;
        local_29 = step(_e683, _e684);
    }
    let _e686 = local_29;
    let _e687 = v_9;
    v_9 = (_e687 + _e686);
    let _e689 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e689);
    let _e691 = uv_6;
    let _e692 = offset_3;
    let _e694 = lo_5;
    let _e695 = hi_5;
    q_5 = clamp((_e691 + _e692), _e694, _e695);
    let _e697 = z_1;
    let _e698 = slope_1;
    let _e699 = offset_3;
    let _e701 = limit_1;
    let _e703 = limit_1;
    plane_2 = (_e697 + clamp(dot(_e698, _e699), -(_e701), _e703));
    let _e706 = (*i_8);
    let _e709 = q_5[0u];
    let _e711 = count_4;
    let _e714 = q_5[1u];
    let _e716 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e706) + _e709) / _e711), _e714), 0f);
    d_12 = _e716.x;
    let _e718 = lightEnters_1;
    if _e718 {
        let _e719 = plane_2;
        let _e720 = d_12;
        let _e722 = (*i_8);
        let _e725 = unnamed_1.cascadeDepths[_e722];
        param_180 = ((_e719 - _e720) * _e725);
        let _e727 = pastOccluder_u0028_f1_u003b((&param_180));
        local_30 = _e727;
    } else {
        let _e728 = plane_2;
        let _e729 = d_12;
        local_30 = step(_e728, _e729);
    }
    let _e731 = local_30;
    let _e732 = v_9;
    v_9 = (_e732 + _e731);
    let _e734 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e734);
    let _e736 = uv_6;
    let _e737 = offset_4;
    let _e739 = lo_5;
    let _e740 = hi_5;
    q_6 = clamp((_e736 + _e737), _e739, _e740);
    let _e742 = z_1;
    let _e743 = slope_1;
    let _e744 = offset_4;
    let _e746 = limit_1;
    let _e748 = limit_1;
    plane_3 = (_e742 + clamp(dot(_e743, _e744), -(_e746), _e748));
    let _e751 = (*i_8);
    let _e754 = q_6[0u];
    let _e756 = count_4;
    let _e759 = q_6[1u];
    let _e761 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e751) + _e754) / _e756), _e759), 0f);
    d_13 = _e761.x;
    let _e763 = lightEnters_1;
    if _e763 {
        let _e764 = plane_3;
        let _e765 = d_13;
        let _e767 = (*i_8);
        let _e770 = unnamed_1.cascadeDepths[_e767];
        param_181 = ((_e764 - _e765) * _e770);
        let _e772 = pastOccluder_u0028_f1_u003b((&param_181));
        local_31 = _e772;
    } else {
        let _e773 = plane_3;
        let _e774 = d_13;
        local_31 = step(_e773, _e774);
    }
    let _e776 = local_31;
    let _e777 = v_9;
    v_9 = (_e777 + _e776);
    let _e779 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e779);
    let _e781 = uv_6;
    let _e782 = offset_5;
    let _e784 = lo_5;
    let _e785 = hi_5;
    q_7 = clamp((_e781 + _e782), _e784, _e785);
    let _e787 = z_1;
    let _e788 = slope_1;
    let _e789 = offset_5;
    let _e791 = limit_1;
    let _e793 = limit_1;
    plane_4 = (_e787 + clamp(dot(_e788, _e789), -(_e791), _e793));
    let _e796 = (*i_8);
    let _e799 = q_7[0u];
    let _e801 = count_4;
    let _e804 = q_7[1u];
    let _e806 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e796) + _e799) / _e801), _e804), 0f);
    d_14 = _e806.x;
    let _e808 = lightEnters_1;
    if _e808 {
        let _e809 = plane_4;
        let _e810 = d_14;
        let _e812 = (*i_8);
        let _e815 = unnamed_1.cascadeDepths[_e812];
        param_182 = ((_e809 - _e810) * _e815);
        let _e817 = pastOccluder_u0028_f1_u003b((&param_182));
        local_32 = _e817;
    } else {
        let _e818 = plane_4;
        let _e819 = d_14;
        local_32 = step(_e818, _e819);
    }
    let _e821 = local_32;
    let _e822 = v_9;
    v_9 = (_e822 + _e821);
    let _e824 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e824);
    let _e826 = uv_6;
    let _e827 = offset_6;
    let _e829 = lo_5;
    let _e830 = hi_5;
    q_8 = clamp((_e826 + _e827), _e829, _e830);
    let _e832 = z_1;
    let _e833 = slope_1;
    let _e834 = offset_6;
    let _e836 = limit_1;
    let _e838 = limit_1;
    plane_5 = (_e832 + clamp(dot(_e833, _e834), -(_e836), _e838));
    let _e841 = (*i_8);
    let _e844 = q_8[0u];
    let _e846 = count_4;
    let _e849 = q_8[1u];
    let _e851 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e841) + _e844) / _e846), _e849), 0f);
    d_15 = _e851.x;
    let _e853 = lightEnters_1;
    if _e853 {
        let _e854 = plane_5;
        let _e855 = d_15;
        let _e857 = (*i_8);
        let _e860 = unnamed_1.cascadeDepths[_e857];
        param_183 = ((_e854 - _e855) * _e860);
        let _e862 = pastOccluder_u0028_f1_u003b((&param_183));
        local_33 = _e862;
    } else {
        let _e863 = plane_5;
        let _e864 = d_15;
        local_33 = step(_e863, _e864);
    }
    let _e866 = local_33;
    let _e867 = v_9;
    v_9 = (_e867 + _e866);
    let _e869 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e869);
    let _e871 = uv_6;
    let _e872 = offset_7;
    let _e874 = lo_5;
    let _e875 = hi_5;
    q_9 = clamp((_e871 + _e872), _e874, _e875);
    let _e877 = z_1;
    let _e878 = slope_1;
    let _e879 = offset_7;
    let _e881 = limit_1;
    let _e883 = limit_1;
    plane_6 = (_e877 + clamp(dot(_e878, _e879), -(_e881), _e883));
    let _e886 = (*i_8);
    let _e889 = q_9[0u];
    let _e891 = count_4;
    let _e894 = q_9[1u];
    let _e896 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e886) + _e889) / _e891), _e894), 0f);
    d_16 = _e896.x;
    let _e898 = lightEnters_1;
    if _e898 {
        let _e899 = plane_6;
        let _e900 = d_16;
        let _e902 = (*i_8);
        let _e905 = unnamed_1.cascadeDepths[_e902];
        param_184 = ((_e899 - _e900) * _e905);
        let _e907 = pastOccluder_u0028_f1_u003b((&param_184));
        local_34 = _e907;
    } else {
        let _e908 = plane_6;
        let _e909 = d_16;
        local_34 = step(_e908, _e909);
    }
    let _e911 = local_34;
    let _e912 = v_9;
    v_9 = (_e912 + _e911);
    let _e914 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e914);
    let _e916 = uv_6;
    let _e917 = offset_8;
    let _e919 = lo_5;
    let _e920 = hi_5;
    q_10 = clamp((_e916 + _e917), _e919, _e920);
    let _e922 = z_1;
    let _e923 = slope_1;
    let _e924 = offset_8;
    let _e926 = limit_1;
    let _e928 = limit_1;
    plane_7 = (_e922 + clamp(dot(_e923, _e924), -(_e926), _e928));
    let _e931 = (*i_8);
    let _e934 = q_10[0u];
    let _e936 = count_4;
    let _e939 = q_10[1u];
    let _e941 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e931) + _e934) / _e936), _e939), 0f);
    d_17 = _e941.x;
    let _e943 = lightEnters_1;
    if _e943 {
        let _e944 = plane_7;
        let _e945 = d_17;
        let _e947 = (*i_8);
        let _e950 = unnamed_1.cascadeDepths[_e947];
        param_185 = ((_e944 - _e945) * _e950);
        let _e952 = pastOccluder_u0028_f1_u003b((&param_185));
        local_35 = _e952;
    } else {
        let _e953 = plane_7;
        let _e954 = d_17;
        local_35 = step(_e953, _e954);
    }
    let _e956 = local_35;
    let _e957 = v_9;
    v_9 = (_e957 + _e956);
    let _e959 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e959);
    let _e961 = uv_6;
    let _e962 = offset_9;
    let _e964 = lo_5;
    let _e965 = hi_5;
    q_11 = clamp((_e961 + _e962), _e964, _e965);
    let _e967 = z_1;
    let _e968 = slope_1;
    let _e969 = offset_9;
    let _e971 = limit_1;
    let _e973 = limit_1;
    plane_8 = (_e967 + clamp(dot(_e968, _e969), -(_e971), _e973));
    let _e976 = (*i_8);
    let _e979 = q_11[0u];
    let _e981 = count_4;
    let _e984 = q_11[1u];
    let _e986 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e976) + _e979) / _e981), _e984), 0f);
    d_18 = _e986.x;
    let _e988 = lightEnters_1;
    if _e988 {
        let _e989 = plane_8;
        let _e990 = d_18;
        let _e992 = (*i_8);
        let _e995 = unnamed_1.cascadeDepths[_e992];
        param_186 = ((_e989 - _e990) * _e995);
        let _e997 = pastOccluder_u0028_f1_u003b((&param_186));
        local_36 = _e997;
    } else {
        let _e998 = plane_8;
        let _e999 = d_18;
        local_36 = step(_e998, _e999);
    }
    let _e1001 = local_36;
    let _e1002 = v_9;
    v_9 = (_e1002 + _e1001);
    let _e1004 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1004);
    let _e1006 = uv_6;
    let _e1007 = offset_10;
    let _e1009 = lo_5;
    let _e1010 = hi_5;
    q_12 = clamp((_e1006 + _e1007), _e1009, _e1010);
    let _e1012 = z_1;
    let _e1013 = slope_1;
    let _e1014 = offset_10;
    let _e1016 = limit_1;
    let _e1018 = limit_1;
    plane_9 = (_e1012 + clamp(dot(_e1013, _e1014), -(_e1016), _e1018));
    let _e1021 = (*i_8);
    let _e1024 = q_12[0u];
    let _e1026 = count_4;
    let _e1029 = q_12[1u];
    let _e1031 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1021) + _e1024) / _e1026), _e1029), 0f);
    d_19 = _e1031.x;
    let _e1033 = lightEnters_1;
    if _e1033 {
        let _e1034 = plane_9;
        let _e1035 = d_19;
        let _e1037 = (*i_8);
        let _e1040 = unnamed_1.cascadeDepths[_e1037];
        param_187 = ((_e1034 - _e1035) * _e1040);
        let _e1042 = pastOccluder_u0028_f1_u003b((&param_187));
        local_37 = _e1042;
    } else {
        let _e1043 = plane_9;
        let _e1044 = d_19;
        local_37 = step(_e1043, _e1044);
    }
    let _e1046 = local_37;
    let _e1047 = v_9;
    v_9 = (_e1047 + _e1046);
    let _e1049 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1049);
    let _e1051 = uv_6;
    let _e1052 = offset_11;
    let _e1054 = lo_5;
    let _e1055 = hi_5;
    q_13 = clamp((_e1051 + _e1052), _e1054, _e1055);
    let _e1057 = z_1;
    let _e1058 = slope_1;
    let _e1059 = offset_11;
    let _e1061 = limit_1;
    let _e1063 = limit_1;
    plane_10 = (_e1057 + clamp(dot(_e1058, _e1059), -(_e1061), _e1063));
    let _e1066 = (*i_8);
    let _e1069 = q_13[0u];
    let _e1071 = count_4;
    let _e1074 = q_13[1u];
    let _e1076 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1066) + _e1069) / _e1071), _e1074), 0f);
    d_20 = _e1076.x;
    let _e1078 = lightEnters_1;
    if _e1078 {
        let _e1079 = plane_10;
        let _e1080 = d_20;
        let _e1082 = (*i_8);
        let _e1085 = unnamed_1.cascadeDepths[_e1082];
        param_188 = ((_e1079 - _e1080) * _e1085);
        let _e1087 = pastOccluder_u0028_f1_u003b((&param_188));
        local_38 = _e1087;
    } else {
        let _e1088 = plane_10;
        let _e1089 = d_20;
        local_38 = step(_e1088, _e1089);
    }
    let _e1091 = local_38;
    let _e1092 = v_9;
    v_9 = (_e1092 + _e1091);
    let _e1094 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1094);
    let _e1096 = uv_6;
    let _e1097 = offset_12;
    let _e1099 = lo_5;
    let _e1100 = hi_5;
    q_14 = clamp((_e1096 + _e1097), _e1099, _e1100);
    let _e1102 = z_1;
    let _e1103 = slope_1;
    let _e1104 = offset_12;
    let _e1106 = limit_1;
    let _e1108 = limit_1;
    plane_11 = (_e1102 + clamp(dot(_e1103, _e1104), -(_e1106), _e1108));
    let _e1111 = (*i_8);
    let _e1114 = q_14[0u];
    let _e1116 = count_4;
    let _e1119 = q_14[1u];
    let _e1121 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1111) + _e1114) / _e1116), _e1119), 0f);
    d_21 = _e1121.x;
    let _e1123 = lightEnters_1;
    if _e1123 {
        let _e1124 = plane_11;
        let _e1125 = d_21;
        let _e1127 = (*i_8);
        let _e1130 = unnamed_1.cascadeDepths[_e1127];
        param_189 = ((_e1124 - _e1125) * _e1130);
        let _e1132 = pastOccluder_u0028_f1_u003b((&param_189));
        local_39 = _e1132;
    } else {
        let _e1133 = plane_11;
        let _e1134 = d_21;
        local_39 = step(_e1133, _e1134);
    }
    let _e1136 = local_39;
    let _e1137 = v_9;
    v_9 = (_e1137 + _e1136);
    let _e1139 = v_9;
    return (_e1139 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_10: f32;
    var param_190: i32;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_40: f32;
    var local_41: f32;
    var param_195: i32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;

    let _e375 = (*p_7);
    let _e377 = unnamed.camera;
    let _e381 = unnamed_1.cascadeView;
    depth = dot((_e375 - _e377.xyz), _e381.xyz);
    let _e386 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e386);
    let _e390 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e390;
    i_9 = 0i;
    loop {
        let _e391 = i_9;
        if (_e391 < 4i) {
            let _e393 = i_9;
            let _e394 = count_5;
            if (_e393 >= _e394) {
                break;
            }
            let _e396 = i_9;
            let _e399 = unnamed_1.cascadeSplits[_e396];
            split = _e399;
            let _e400 = depth;
            let _e401 = split;
            if (_e400 <= _e401) {
                let _e403 = i_9;
                param_190 = _e403;
                let _e404 = (*p_7);
                param_191 = _e404;
                let _e405 = (*n_15);
                param_192 = _e405;
                let _e406 = (*dpdx_1);
                param_193 = _e406;
                let _e407 = (*dpdy_1);
                param_194 = _e407;
                let _e408 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194));
                v_10 = _e408;
                let _e409 = split;
                let _e410 = previous_1;
                let _e414 = unnamed_1.cascadeSettings[0u];
                band = ((_e409 - _e410) * _e414);
                let _e416 = band;
                if (_e416 > 0f) {
                    let _e418 = split;
                    let _e419 = band;
                    let _e421 = split;
                    let _e422 = depth;
                    local_40 = smoothstep((_e418 - _e419), _e421, _e422);
                } else {
                    local_40 = 0f;
                }
                let _e424 = local_40;
                f_7 = _e424;
                let _e425 = f_7;
                if (_e425 > 0f) {
                    let _e427 = v_10;
                    let _e428 = i_9;
                    let _e430 = count_5;
                    if ((_e428 + 1i) < _e430) {
                        let _e432 = i_9;
                        param_195 = (_e432 + 1i);
                        let _e434 = (*p_7);
                        param_196 = _e434;
                        let _e435 = (*n_15);
                        param_197 = _e435;
                        let _e436 = (*dpdx_1);
                        param_198 = _e436;
                        let _e437 = (*dpdy_1);
                        param_199 = _e437;
                        let _e438 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_195), (&param_196), (&param_197), (&param_198), (&param_199));
                        local_41 = _e438;
                    } else {
                        local_41 = 1f;
                    }
                    let _e439 = local_41;
                    let _e440 = f_7;
                    v_10 = mix(_e427, _e439, _e440);
                }
                let _e442 = v_10;
                return _e442;
            }
            let _e443 = split;
            previous_1 = _e443;
            continue;
        } else {
            break;
        }
        continuing {
            let _e444 = i_9;
            i_9 = (_e444 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_42: f32;
    var param_200: f32;

    let _e357 = (*uv_7);
    let _e358 = textureSample(shadowMapTexture, shadowMapSampler, _e357);
    d_22 = _e358.x;
    let _e360 = entersSurface_u0028_();
    if _e360 {
        let _e361 = (*z_2);
        let _e362 = d_22;
        let _e364 = (*range_1);
        param_200 = ((_e361 - _e362) * _e364);
        let _e366 = pastOccluder_u0028_f1_u003b((&param_200));
        local_42 = _e366;
    } else {
        let _e367 = (*z_2);
        let _e368 = d_22;
        local_42 = step(_e367, _e368);
    }
    let _e370 = local_42;
    return _e370;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_23: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_11: f32;
    var param_201: f32;
    var param_202: vec2<f32>;
    var param_203: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_204: f32;
    var param_205: vec2<f32>;
    var param_206: f32;
    var param_207: f32;
    var param_208: vec2<f32>;
    var param_209: f32;
    var param_210: f32;
    var param_211: vec2<f32>;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec2<f32>;
    var param_215: f32;
    var phi_571_: bool;
    var phi_578_: bool;

    let _e375 = (*p_8);
    let _e377 = (*p_8);
    edge_4 = min(_e375.xy, (vec2(1f) - _e377.xy));
    let _e383 = edge_4[0u];
    let _e385 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e383, _e385));
    let _e388 = fade_1;
    let _e389 = (_e388 == 0f);
    phi_571_ = _e389;
    if !(_e389) {
        let _e392 = (*p_8)[2u];
        phi_571_ = (_e392 < 0f);
    }
    let _e395 = phi_571_;
    phi_578_ = _e395;
    if !(_e395) {
        let _e398 = (*p_8)[2u];
        phi_578_ = (_e398 > 1f);
    }
    let _e401 = phi_578_;
    if _e401 {
        return 1f;
    }
    let _e402 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e402)));
    let _e408 = (*p_8)[2u];
    z_3 = (_e408 - 0.00024f);
    range_2 = 0f;
    let _e413 = unnamed.drawLightProjection[0][2u];
    let _e417 = unnamed.drawLightProjection[1][2u];
    let _e421 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e413, _e417, _e421)), 0.000001f));
    let _e426 = z_3;
    param_201 = _e426;
    let _e427 = (*p_8);
    param_202 = _e427.xy;
    let _e429 = range_2;
    param_203 = _e429;
    let _e430 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_201), (&param_202), (&param_203));
    v_11 = _e430;
    let _e431 = d_23;
    a_5 = (_e431 * vec2<f32>(0.53f, 1.23f));
    let _e433 = d_23;
    b_4 = (_e433 * vec2<f32>(1.23f, -0.53f));
    let _e435 = (*p_8);
    let _e437 = a_5;
    let _e439 = z_3;
    param_204 = _e439;
    param_205 = (_e435.xy + _e437);
    let _e440 = range_2;
    param_206 = _e440;
    let _e441 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_204), (&param_205), (&param_206));
    let _e442 = (*p_8);
    let _e444 = a_5;
    let _e446 = z_3;
    param_207 = _e446;
    param_208 = (_e442.xy - _e444);
    let _e447 = range_2;
    param_209 = _e447;
    let _e448 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_207), (&param_208), (&param_209));
    let _e450 = v_11;
    v_11 = (_e450 + (_e441 + _e448));
    let _e452 = (*p_8);
    let _e454 = b_4;
    let _e456 = z_3;
    param_210 = _e456;
    param_211 = (_e452.xy + _e454);
    let _e457 = range_2;
    param_212 = _e457;
    let _e458 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
    let _e459 = (*p_8);
    let _e461 = b_4;
    let _e463 = z_3;
    param_213 = _e463;
    param_214 = (_e459.xy - _e461);
    let _e464 = range_2;
    param_215 = _e464;
    let _e465 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_213), (&param_214), (&param_215));
    let _e467 = v_11;
    v_11 = (_e467 + (_e458 + _e465));
    let _e469 = v_11;
    let _e471 = fade_1;
    return mix(1f, (_e469 * 0.2f), _e471);
}

fn smokeSun_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var at_10: f32;
    var uv_8: vec2<f32>;
    var a_6: vec2<i32>;
    var side_3: vec2<i32>;
    var corner_1: vec2<i32>;
    var f_8: vec2<f32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_16: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_43: f32;
    var local_44: f32;
    var param_216: vec4<f32>;
    var param_217: vec4<f32>;
    var param_218: f32;
    var phi_2443_: bool;
    var phi_2482_: bool;
    var phi_2493_: bool;

    phi_2443_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e373 = unnamed_1.smokeMap[3i][2u];
        phi_2443_ = (_e373 < 0.5f);
    }
    let _e376 = phi_2443_;
    if _e376 {
        return 1f;
    }
    let _e379 = unnamed_1.smokeMap[2i];
    let _e380 = (*p_9);
    at_10 = dot(_e379, vec4<f32>(_e380.x, _e380.y, _e380.z, 1f));
    let _e388 = unnamed_1.smokeMap[0i];
    let _e389 = (*p_9);
    let _e397 = unnamed_1.smokeMap[1i];
    let _e398 = (*p_9);
    uv_8 = vec2<f32>(dot(_e388, vec4<f32>(_e389.x, _e389.y, _e389.z, 1f)), dot(_e397, vec4<f32>(_e398.x, _e398.y, _e398.z, 1f)));
    let _e405 = at_10;
    let _e406 = (_e405 <= 0f);
    phi_2482_ = _e406;
    if !(_e406) {
        let _e408 = uv_8;
        phi_2482_ = any((_e408 < vec2<f32>(0f, 0f)));
    }
    let _e412 = phi_2482_;
    phi_2493_ = _e412;
    if !(_e412) {
        let _e414 = uv_8;
        let _e418 = unnamed_1.smokeMap[3i][1u];
        phi_2493_ = any((_e414 >= vec2((_e418 - 1f))));
    }
    let _e424 = phi_2493_;
    if _e424 {
        return 1f;
    }
    let _e425 = uv_8;
    a_6 = vec2<i32>(_e425);
    side_3 = vec2<i32>(2i, 1i);
    let _e430 = unnamed_1.smokeMap[3i][0u];
    let _e433 = a_6;
    let _e434 = side_3;
    corner_1 = (vec2<i32>(i32(_e430), 0i) + (_e433 * _e434));
    let _e437 = uv_8;
    let _e438 = a_6;
    f_8 = (_e437 - vec2<f32>(_e438));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e441 = n_16;
        if (_e441 < 4i) {
            let _e443 = n_16;
            let _e445 = n_16;
            smokeStep_1 = vec2<i32>((_e443 & 1i), (_e445 >> u32(1i)));
            let _e449 = corner_1;
            let _e450 = smokeStep_1;
            let _e451 = side_3;
            texel_5 = (_e449 + (_e450 * _e451));
            let _e455 = smokeStep_1[0u];
            if (_e455 == 1i) {
                let _e458 = f_8[0u];
                local_43 = _e458;
            } else {
                let _e460 = f_8[0u];
                local_43 = (1f - _e460);
            }
            let _e462 = local_43;
            let _e464 = smokeStep_1[1u];
            if (_e464 == 1i) {
                let _e467 = f_8[1u];
                local_44 = _e467;
            } else {
                let _e469 = f_8[1u];
                local_44 = (1f - _e469);
            }
            let _e471 = local_44;
            share_2 = (_e462 * _e471);
            let _e473 = share_2;
            let _e474 = texel_5;
            let _e475 = textureLoad(localLightDataTexture, _e474, 0i);
            let _e477 = smokeNear_2;
            smokeNear_2 = (_e477 + (_e475 * _e473));
            let _e479 = share_2;
            let _e480 = texel_5;
            let _e482 = textureLoad(localLightDataTexture, (_e480 + vec2<i32>(1i, 0i)), 0i);
            let _e484 = smokeFar_2;
            smokeFar_2 = (_e484 + (_e482 * _e479));
            continue;
        } else {
            break;
        }
        continuing {
            let _e486 = n_16;
            n_16 = (_e486 + 1i);
        }
    }
    let _e488 = smokeNear_2;
    param_216 = _e488;
    let _e489 = smokeFar_2;
    param_217 = _e489;
    let _e490 = at_10;
    param_218 = _e490;
    let _e491 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    return _e491;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_10: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_11: vec2<f32>;
    var side_4: vec2<f32>;
    var inside_5: f32;
    var light_8: f32;
    var texel_6: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_45: f32;
    var phi_2179_: bool;
    var phi_2186_: bool;
    var phi_2193_: bool;

    phi_2179_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e367 = (*layer_4)[1u];
        phi_2179_ = (_e367 <= 0f);
    }
    let _e370 = phi_2179_;
    phi_2186_ = _e370;
    if !(_e370) {
        let _e373 = (*map)[3u];
        phi_2186_ = (_e373 <= 0f);
    }
    let _e376 = phi_2186_;
    phi_2193_ = _e376;
    if !(_e376) {
        let _e379 = (*l_5)[1u];
        phi_2193_ = (_e379 <= 0.01f);
    }
    let _e382 = phi_2193_;
    if _e382 {
        return 1f;
    }
    let _e384 = (*p_10)[1u];
    let _e386 = (*layer_4)[0u];
    let _e389 = (*layer_4)[1u];
    h_7 = max(((_e384 - _e386) / _e389), 0f);
    let _e392 = h_7;
    if (_e392 >= 1f) {
        return 1f;
    }
    let _e394 = (*p_10);
    let _e396 = (*l_5);
    let _e399 = (*layer_4)[0u];
    let _e401 = (*p_10)[1u];
    let _e404 = (*l_5)[1u];
    let _e408 = (*layer_4);
    let _e412 = (*map)[0u];
    at_11 = ((((_e394.xz + (_e396.xz * ((_e399 - _e401) / _e404))) - _e408.zw) * _e412) - vec2(0.5f));
    let _e416 = at_11;
    side_4 = abs(((_e416 / vec2(127.5f)) - vec2(1f)));
    let _e423 = side_4[0u];
    let _e425 = side_4[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e423, _e425)));
    let _e430 = (*map)[2u];
    light_8 = _e430;
    let _e431 = inside_5;
    if (_e431 > 0f) {
        let _e433 = at_11;
        let _e436 = (*map)[1u];
        texel_6 = (vec2<i32>(_e433) + vec2<i32>(i32(_e436), 0i));
        let _e440 = at_11;
        f_9 = fract(_e440);
        let _e442 = texel_6;
        let _e443 = textureLoad(localLightDataTexture, _e442, 0i);
        let _e444 = texel_6;
        let _e446 = textureLoad(localLightDataTexture, (_e444 + vec2<i32>(1i, 0i)), 0i);
        let _e448 = f_9[0u];
        let _e451 = texel_6;
        let _e453 = textureLoad(localLightDataTexture, (_e451 + vec2<i32>(0i, 1i)), 0i);
        let _e454 = texel_6;
        let _e456 = textureLoad(localLightDataTexture, (_e454 + vec2<i32>(1i, 1i)), 0i);
        let _e458 = f_9[0u];
        let _e462 = f_9[1u];
        depth_1 = mix(mix(_e443, _e446, vec4(_e448)), mix(_e453, _e456, vec4(_e458)), vec4(_e462));
        let _e465 = h_7;
        part_1 = i32((4f * _e465));
        let _e468 = light_8;
        let _e469 = part_1;
        let _e471 = depth_1[_e469];
        let _e472 = part_1;
        if (_e472 < 3i) {
            let _e474 = part_1;
            let _e477 = depth_1[(_e474 + 1i)];
            local_45 = _e477;
        } else {
            local_45 = 0f;
        }
        let _e478 = local_45;
        let _e479 = h_7;
        let _e485 = inside_5;
        light_8 = mix(_e468, exp(-(mix(_e471, _e478, fract((4f * _e479))))), _e485);
    }
    let _e487 = light_8;
    let _e489 = (*map)[3u];
    return mix(1f, _e487, _e489);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var clouds: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec4<f32>;
    var param_224: vec4<f32>;
    var param_225: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var b_5: vec3<f32>;
    var local_46: vec3<f32>;
    var lightEnters_2: bool;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var mapped: f32;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var local_47: f32;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec2<f32>;
    var phi_2875_: bool;

    let _e397 = unnamed.sun;
    param_219 = _e397.xyz;
    param_220 = vec3<f32>(0f, 0f, 0f);
    let _e399 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_219), (&param_220));
    l_6 = _e399;
    let _e400 = world;
    param_221 = _e400;
    let _e401 = l_6;
    param_222 = _e401;
    let _e403 = unnamed_1.cloudLayer;
    param_223 = _e403;
    let _e405 = unnamed_1.cloudMap;
    param_224 = _e405;
    let _e406 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_221), (&param_222), (&param_223), (&param_224));
    clouds = _e406;
    let _e407 = world;
    let _e408 = smokeBall;
    let _e412 = smokeBall[3u];
    let _e413 = l_6;
    param_225 = ((_e407 + _e408.xyz) + (_e413 * _e412));
    let _e416 = smokeSun_u0028_vf3_u003b((&param_225));
    let _e417 = clouds;
    clouds = (_e417 * _e416);
    phi_2875_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e422 = unnamed_1.cascadeView[3u];
        phi_2875_ = (_e422 < 0.5f);
    }
    let _e425 = phi_2875_;
    if _e425 {
        let _e427 = unnamed.drawLightProjection;
        let _e428 = world;
        let _e429 = surfaceNormal;
        let _e431 = (_e428 + (_e429 * 0.022f));
        shadowCoord = (_e427 * vec4<f32>(_e431.x, _e431.y, _e431.z, 1f)).xyz;
        let _e438 = shadowCoord;
        let _e442 = ((_e438.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e442.x;
        shadowCoord[1u] = _e442.y;
        let _e447 = entersSurface_u0028_();
        if _e447 {
            let _e449 = unnamed.drawLightProjection;
            let _e450 = world;
            let _e451 = shadowOffset;
            let _e452 = (_e450 + _e451);
            param_226 = (((_e449 * vec4<f32>(_e452.x, _e452.y, _e452.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e461 = visibility_u0028_vf3_u003b((&param_226));
            let _e462 = clouds;
            return (_e461 * _e462);
        }
        let _e464 = (*through);
        if (_e464 > 0f) {
            let _e466 = shadowCoord;
            let _e468 = unnamed.drawLightProjection;
            let _e469 = l_6;
            let _e470 = (*through);
            let _e471 = (_e469 * _e470);
            param_227 = (_e466 + ((_e468 * vec4<f32>(_e471.x, _e471.y, _e471.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e480 = visibility_u0028_vf3_u003b((&param_227));
            let _e481 = clouds;
            return (_e480 * _e481);
        }
        let _e483 = shadowCoord;
        param_228 = _e483;
        let _e484 = visibility_u0028_vf3_u003b((&param_228));
        let _e485 = clouds;
        return (_e484 * _e485);
    }
    let _e487 = (*n_17);
    let _e488 = l_6;
    if (dot(_e487, _e488) < 0f) {
        let _e491 = (*n_17);
        local_46 = -(_e491);
    } else {
        let _e493 = (*n_17);
        local_46 = _e493;
    }
    let _e494 = local_46;
    b_5 = _e494;
    let _e495 = entersSurface_u0028_();
    lightEnters_2 = _e495;
    let _e496 = lightEnters_2;
    if _e496 {
        let _e497 = world;
        let _e498 = shadowOffset;
        param_229 = (_e497 + _e498);
        let _e500 = l_6;
        param_230 = _e500;
        let _e501 = (*dpdx_2);
        param_231 = _e501;
        let _e502 = (*dpdy_2);
        param_232 = _e502;
        let _e503 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_229), (&param_230), (&param_231), (&param_232));
        let _e504 = clouds;
        return (_e503 * _e504);
    }
    let _e506 = (*through);
    if (_e506 > 0f) {
        let _e508 = world;
        let _e509 = l_6;
        let _e510 = (*through);
        param_233 = (_e508 + (_e509 * _e510));
        let _e513 = b_5;
        param_234 = _e513;
        let _e514 = (*dpdx_2);
        param_235 = _e514;
        let _e515 = (*dpdy_2);
        param_236 = _e515;
        let _e516 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_233), (&param_234), (&param_235), (&param_236));
        let _e517 = clouds;
        return (_e516 * _e517);
    }
    let _e519 = world;
    param_237 = _e519;
    let _e520 = b_5;
    param_238 = _e520;
    let _e521 = (*dpdx_2);
    param_239 = _e521;
    let _e522 = (*dpdy_2);
    param_240 = _e522;
    let _e523 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_237), (&param_238), (&param_239), (&param_240));
    let _e524 = clouds;
    return (_e523 * _e524);
}

fn snowTrack_u0028_vf3_u003b(p_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_5: f32;
    var at_12: vec2<f32>;
    var inside_6: vec2<f32>;
    var border: vec2<f32>;
    var center_1: vec2<f32>;
    var f_10: vec2<f32>;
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
    var local_48: vec2<f32>;

    let _e373 = unnamed_1.snowTracks[0i][3u];
    side_5 = _e373;
    let _e374 = (*p_11);
    let _e379 = unnamed_1.snowTracks[0i][2u];
    at_12 = (_e374.xz / vec2(_e379));
    let _e382 = at_12;
    let _e385 = unnamed_1.snowTracks[0i];
    inside_6 = (_e382 - _e385.xy);
    let _e388 = inside_6;
    let _e389 = side_5;
    let _e390 = inside_6;
    border = min(_e388, (vec2(_e389) - _e390));
    let _e395 = border[0u];
    let _e397 = border[1u];
    if (min(_e395, _e397) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e400 = at_12;
    center_1 = floor(_e400);
    let _e402 = at_12;
    let _e403 = center_1;
    f_10 = (_e402 - _e403);
    let _e406 = f_10[0u];
    let _e410 = f_10[0u];
    let _e414 = f_10[0u];
    let _e417 = f_10[0u];
    let _e419 = f_10[0u];
    let _e423 = f_10[0u];
    let _e426 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e406)) * (1f - _e410)), ((0.5f + _e414) - (_e417 * _e419)), ((0.5f * _e423) * _e426));
    let _e430 = f_10[1u];
    let _e434 = f_10[1u];
    let _e438 = f_10[1u];
    let _e441 = f_10[1u];
    let _e443 = f_10[1u];
    let _e447 = f_10[1u];
    let _e450 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e430)) * (1f - _e434)), ((0.5f + _e438) - (_e441 * _e443)), ((0.5f * _e447) * _e450));
    let _e454 = f_10[0u];
    let _e457 = f_10[0u];
    let _e461 = f_10[0u];
    dx = vec3<f32>((_e454 - 1f), (1f - (2f * _e457)), _e461);
    let _e464 = f_10[1u];
    let _e467 = f_10[1u];
    let _e471 = f_10[1u];
    dz = vec3<f32>((_e464 - 1f), (1f - (2f * _e467)), _e471);
    let _e473 = center_1;
    first_3 = (vec2<i32>(_e473) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e477 = z_4;
        if (_e477 < 3i) {
            x_3 = 0i;
            loop {
                let _e479 = x_3;
                if (_e479 < 3i) {
                    let _e481 = first_3;
                    let _e482 = x_3;
                    let _e483 = z_4;
                    let _e486 = side_5;
                    texel_7 = ((_e481 + vec2<i32>(_e482, _e483)) & vec2((i32(_e486) - 1i)));
                    let _e494 = unnamed_1.snowTracks[1i][1u];
                    let _e497 = texel_7[0u];
                    let _e502 = texel_7[1u];
                    let _e504 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e494) + (_e497 >> u32(1i))), _e502), 0i);
                    pair = _e504;
                    let _e506 = texel_7[0u];
                    if ((_e506 & 1i) == 0i) {
                        let _e509 = pair;
                        local_48 = _e509.xy;
                    } else {
                        let _e511 = pair;
                        local_48 = _e511.zw;
                    }
                    let _e513 = local_48;
                    level_2 = _e513;
                    let _e515 = level_2[1u];
                    let _e517 = (*p_11)[1u];
                    if (abs((_e515 - _e517)) > 0.6f) {
                        continue;
                    }
                    let _e522 = level_2[0u];
                    let _e526 = unnamed_1.snowTracks[1i][0u];
                    let _e529 = x_3;
                    let _e531 = dx[_e529];
                    let _e532 = z_4;
                    let _e534 = wz[_e532];
                    let _e536 = x_3;
                    let _e538 = wx[_e536];
                    let _e539 = z_4;
                    let _e541 = dz[_e539];
                    let _e543 = x_3;
                    let _e545 = wx[_e543];
                    let _e546 = z_4;
                    let _e548 = wz[_e546];
                    let _e552 = track;
                    track = (_e552 + (vec3<f32>((_e531 * _e534), (_e538 * _e541), (_e545 * _e548)) * max((_e522 - _e526), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e554 = x_3;
                    x_3 = (_e554 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e556 = z_4;
            z_4 = (_e556 + 1i);
        }
    }
    let _e561 = unnamed_1.snowTracks[0i][2u];
    let _e562 = track;
    let _e565 = (_e562.xy / vec2(_e561));
    track[0u] = _e565.x;
    track[1u] = _e565.y;
    let _e570 = track;
    let _e571 = side_5;
    let _e574 = border[0u];
    let _e576 = border[1u];
    return (_e570 * smoothstep(2f, (0.1f * _e571), min(_e574, _e576)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e353 = (*p_12);
    a_7 = fract((_e353.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e357 = a_7;
    let _e358 = a_7;
    let _e363 = a_7;
    a_7 = (_e363 + vec3(dot(_e357, (_e358.yzx + vec3(33.33f)))));
    let _e367 = a_7[0u];
    let _e369 = a_7[1u];
    let _e372 = a_7[2u];
    return fract(((_e367 + _e369) * _e372));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_251: vec2<f32>;
    var center_2: vec2<f32>;
    var param_252: vec2<f32>;
    var age: f32;
    var d_24: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_49: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e367 = layer_5;
        if (_e367 < 2i) {
            let _e369 = (*xz);
            let _e371 = layer_5;
            let _e374 = layer_5;
            p_13 = ((_e369 * 3.1f) + vec2<f32>((f32(_e371) * 17.3f), (f32(_e374) * 7.9f)));
            let _e379 = p_13;
            cell_3 = floor(_e379);
            let _e381 = cell_3;
            let _e382 = layer_5;
            param_251 = (_e381 + vec2((f32(_e382) * 31f)));
            let _e387 = hash21_u0028_vf2_u003b((&param_251));
            seed = _e387;
            let _e388 = cell_3;
            let _e391 = seed;
            let _e392 = cell_3;
            param_252 = (_e392 + vec2(5.7f));
            let _e395 = hash21_u0028_vf2_u003b((&param_252));
            center_2 = ((_e388 + vec2(0.25f)) + (vec2<f32>(_e391, _e395) * 0.5f));
            let _e399 = (*time);
            let _e401 = seed;
            age = fract(((_e399 * 1.1f) + (_e401 * 7.3f)));
            let _e405 = p_13;
            let _e406 = center_2;
            d_24 = (_e405 - _e406);
            let _e408 = d_24;
            r_4 = length(_e408);
            let _e410 = r_4;
            let _e411 = age;
            ring = (_e410 - (_e411 * 0.45f));
            let _e414 = ring;
            let _e417 = ring;
            let _e419 = ring;
            let _e424 = age;
            wave = ((sin((_e414 * 42f)) * exp(((-(_e417) * _e419) * 160f))) * (1f - _e424));
            let _e427 = r_4;
            if (_e427 > 0.0001f) {
                let _e429 = d_24;
                let _e430 = r_4;
                let _e433 = wave;
                local_49 = ((_e429 / vec2(_e430)) * _e433);
            } else {
                local_49 = vec2<f32>(0f, 0f);
            }
            let _e435 = local_49;
            let _e436 = slope_2;
            slope_2 = (_e436 + _e435);
            continue;
        } else {
            break;
        }
        continuing {
            let _e438 = layer_5;
            layer_5 = (_e438 + 1i);
        }
    }
    let _e440 = slope_2;
    return (_e440 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_253: vec2<f32>;
    var param_254: vec2<f32>;
    var param_255: vec2<f32>;
    var param_256: vec2<f32>;

    let _e358 = (*p_14);
    q_15 = floor(_e358);
    let _e360 = (*p_14);
    f_11 = fract(_e360);
    let _e362 = f_11;
    let _e363 = f_11;
    let _e365 = f_11;
    f_11 = ((_e362 * _e363) * (vec2(3f) - (_e365 * 2f)));
    let _e370 = q_15;
    param_253 = _e370;
    let _e371 = hash21_u0028_vf2_u003b((&param_253));
    let _e372 = q_15;
    param_254 = (_e372 + vec2<f32>(1f, 0f));
    let _e374 = hash21_u0028_vf2_u003b((&param_254));
    let _e376 = f_11[0u];
    let _e378 = q_15;
    param_255 = (_e378 + vec2<f32>(0f, 1f));
    let _e380 = hash21_u0028_vf2_u003b((&param_255));
    let _e381 = q_15;
    param_256 = (_e381 + vec2<f32>(1f, 1f));
    let _e383 = hash21_u0028_vf2_u003b((&param_256));
    let _e385 = f_11[0u];
    let _e388 = f_11[1u];
    return mix(mix(_e371, _e374, _e376), mix(_e380, _e383, _e385), _e388);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_257: vec3<f32>;
    var cover_2: f32;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: i32;
    var wet: f32;
    var snow: f32;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_264: vec2<f32>;
    var param_265: vec2<f32>;
    var param_266: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_50: vec2<f32>;
    var param_267: vec2<f32>;
    var param_268: f32;
    var level_3: f32;
    var track_1: vec3<f32>;
    var local_51: vec3<f32>;
    var param_269: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_270: vec2<f32>;

    let _e389 = world;
    param_257 = _e389;
    let _e390 = shelterCover_u0028_vf3_u003b((&param_257));
    boxes = _e390;
    let _e391 = boxes;
    let _e392 = world;
    param_258 = _e392;
    let _e393 = (*geometric);
    param_259 = _e393;
    param_260 = 0i;
    let _e394 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_258), (&param_259), (&param_260));
    cover_2 = max(_e391, _e394);
    let _e399 = unnamed_1.weatherData[0i][0u];
    let _e403 = unnamed_1.weatherData[1i][0u];
    let _e404 = cover_2;
    wet = mix(_e399, _e403, _e404);
    snow = 0f;
    let _e409 = unnamed_1.weatherData[0i][2u];
    let _e413 = unnamed_1.weatherData[1i][1u];
    if ((_e409 + _e413) > 0f) {
        let _e419 = unnamed_1.weatherData[0i][2u];
        let _e423 = unnamed_1.weatherData[1i][1u];
        let _e424 = boxes;
        let _e425 = world;
        param_261 = _e425;
        let _e426 = (*geometric);
        param_262 = _e426;
        param_263 = 1i;
        let _e427 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_261), (&param_262), (&param_263));
        snow = mix(_e419, _e423, max(_e424, _e427));
    }
    let _e433 = unnamed_1.weatherData[0i][1u];
    let _e434 = cover_2;
    puddles = (_e433 * (1f - _e434));
    let _e440 = unnamed_1.weatherData[20i][3u];
    let _e441 = cover_2;
    rings = (_e440 * (1f - _e441));
    let _e445 = (*geometric)[1u];
    up = clamp(_e445, 0f, 1f);
    let _e447 = world;
    let _e452 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e447.xz / vec2(max(_e452, 0.001f)));
    let _e456 = xz_1;
    param_264 = _e456;
    let _e457 = noise2_u0028_vf2_u003b((&param_264));
    let _e459 = xz_1;
    param_265 = ((_e459 * 2.7f) + vec2(3.1f));
    let _e463 = noise2_u0028_vf2_u003b((&param_265));
    let _e466 = xz_1;
    param_266 = ((_e466 * 7.3f) + vec2(1.7f));
    let _e470 = noise2_u0028_vf2_u003b((&param_266));
    pattern = (((0.62f * _e457) + (0.26f * _e463)) + (0.12f * _e470));
    let _e473 = wet;
    if (_e473 > 0f) {
        let _e475 = wet;
        let _e476 = up;
        let _e480 = pattern;
        w_2 = ((_e475 * (0.45f + (0.55f * _e476))) * (0.85f + (0.3f * _e480)));
        let _e484 = w_2;
        w_2 = clamp(_e484, 0f, 1f);
        let _e486 = w_2;
        let _e488 = (*metallic_4);
        let _e492 = (*base_7);
        (*base_7) = (_e492 * (1f - ((0.5f * _e486) * (1f - _e488))));
        let _e494 = (*roughness_9);
        let _e495 = (*roughness_9);
        let _e497 = w_2;
        (*roughness_9) = mix(_e494, min(_e495, 0.12f), _e497);
    }
    let _e499 = puddles;
    let _e501 = up;
    if ((_e499 > 0f) && (_e501 > 0.9f)) {
        let _e504 = puddles;
        let _e507 = puddles;
        let _e510 = pattern;
        let _e513 = up;
        water = (smoothstep(((1f - _e504) - 0.04f), ((1f - _e507) + 0.04f), (1f - _e510)) * smoothstep(0.9f, 0.97f, _e513));
        let _e516 = water;
        let _e518 = (*metallic_4);
        let _e522 = (*base_7);
        (*base_7) = (_e522 * (1f - ((0.35f * _e516) * (1f - _e518))));
        let _e524 = (*metallic_4);
        let _e525 = water;
        (*metallic_4) = mix(_e524, 0f, _e525);
        let _e527 = (*roughness_9);
        let _e528 = water;
        (*roughness_9) = mix(_e527, 0.02f, _e528);
        let _e530 = (*ao_2);
        let _e531 = water;
        (*ao_2) = mix(_e530, 1f, _e531);
        let _e533 = rings;
        if (_e533 > 0f) {
            let _e535 = rings;
            let _e536 = world;
            param_267 = _e536.xz;
            let _e540 = unnamed.camera[3u];
            param_268 = _e540;
            let _e541 = ripples_u0028_vf2_u003b_f1_u003b((&param_267), (&param_268));
            local_50 = (_e541 * _e535);
        } else {
            local_50 = vec2<f32>(0f, 0f);
        }
        let _e543 = local_50;
        slope_3 = _e543;
        let _e544 = (*n_18);
        let _e546 = slope_3[0u];
        let _e549 = slope_3[1u];
        let _e553 = water;
        (*n_18) = normalize(mix(_e544, normalize(vec3<f32>(-(_e546), 1f, -(_e549))), vec3(_e553)));
    }
    let _e557 = snow;
    if (_e557 > 0f) {
        let _e559 = up;
        level_3 = smoothstep(0.1f, 0.7f, _e559);
        let _e564 = unnamed_1.snowTracks[1i][3u];
        if (_e564 > 0.5f) {
            let _e566 = world;
            param_269 = _e566;
            let _e567 = snowTrack_u0028_vf3_u003b((&param_269));
            local_51 = _e567;
        } else {
            local_51 = vec3<f32>(0f, 0f, 0f);
        }
        let _e568 = local_51;
        track_1 = _e568;
        let _e569 = snow;
        let _e573 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e569 * _e573);
        let _e576 = track_1[2u];
        let _e579 = snow;
        snow = (_e579 * (1f - smoothstep(0.75f, 1f, _e576)));
        let _e581 = level_3;
        let _e582 = snow;
        let _e585 = snow;
        let _e588 = pattern;
        let _e591 = world;
        param_270 = (_e591.xz * 9.1f);
        let _e594 = noise2_u0028_vf2_u003b((&param_270));
        lying = (_e581 * smoothstep(((1f - _e582) - 0.1f), ((1f - _e585) + 0.1f), ((1f - (0.5f * _e588)) - (0.5f * _e594))));
        let _e599 = lying;
        snowCover = _e599;
        let _e600 = (*base_7);
        let _e602 = track_1[2u];
        let _e606 = lying;
        (*base_7) = mix(_e600, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e602))), vec3(_e606));
        let _e609 = (*metallic_4);
        let _e610 = lying;
        (*metallic_4) = mix(_e609, 0f, _e610);
        let _e612 = (*roughness_9);
        let _e613 = lying;
        (*roughness_9) = mix(_e612, 0.7f, _e613);
        let _e615 = (*ao_2);
        let _e616 = lying;
        let _e619 = track_1[2u];
        let _e621 = level_3;
        (*ao_2) = (mix(_e615, 1f, _e616) * (1f - ((0.45f * _e619) * _e621)));
        let _e625 = (*n_18);
        let _e626 = (*geometric);
        let _e627 = lying;
        let _e630 = level_3;
        let _e631 = thickness_1;
        let _e634 = track_1[0u];
        let _e636 = track_1[1u];
        (*n_18) = normalize((mix(_e625, _e626, vec3(_e627)) + (vec3<f32>(_e634, 0f, _e636) * (_e630 * _e631))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;

    let _e358 = coord;
    let _e359 = dpdx(_e358);
    uvX = _e359;
    let _e360 = coord;
    let _e361 = dpdy(_e360);
    uvY = _e361;
    let _e363 = uvX[0u];
    let _e365 = uvY[1u];
    let _e368 = uvX[1u];
    let _e370 = uvY[0u];
    det_1 = ((_e363 * _e365) - (_e368 * _e370));
    let _e373 = (*dpdy_3);
    let _e375 = uvX[0u];
    let _e377 = (*dpdx_3);
    let _e379 = uvY[0u];
    let _e382 = det_1;
    param_271 = (((_e373 * _e375) - (_e377 * _e379)) * select(1f, -1f, (_e382 < 0f)));
    param_272 = vec3<f32>(0f, 1f, 0f);
    let _e386 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
    return _e386;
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
    var local_52: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;

    let _e366 = world;
    let _e367 = dpdx(_e366);
    dx_1 = _e367;
    let _e368 = world;
    let _e369 = dpdy(_e368);
    dy = _e369;
    let _e370 = coord;
    let _e371 = dpdx(_e370);
    uvX_1 = _e371;
    let _e372 = coord;
    let _e373 = dpdy(_e372);
    uvY_1 = _e373;
    let _e375 = uvX_1[0u];
    let _e377 = uvY_1[1u];
    let _e380 = uvX_1[1u];
    let _e382 = uvY_1[0u];
    det_2 = ((_e375 * _e377) - (_e380 * _e382));
    let _e385 = det_2;
    let _e386 = det_2;
    let _e388 = uvX_1;
    let _e389 = uvX_1;
    let _e392 = uvY_1;
    let _e393 = uvY_1;
    if ((_e385 * _e386) <= ((0.0000000001f * dot(_e388, _e389)) * dot(_e392, _e393))) {
        let _e397 = (*n_19);
        return _e397;
    }
    let _e398 = dx_1;
    let _e400 = uvY_1[1u];
    let _e402 = dy;
    let _e404 = uvX_1[1u];
    let _e407 = det_2;
    du = (((_e398 * _e400) - (_e402 * _e404)) * sign(_e407));
    let _e410 = dy;
    let _e412 = uvX_1[0u];
    let _e414 = dx_1;
    let _e416 = uvY_1[0u];
    let _e419 = det_2;
    dv = (((_e410 * _e412) - (_e414 * _e416)) * sign(_e419));
    let _e422 = du;
    let _e423 = (*n_19);
    let _e424 = (*n_19);
    let _e425 = du;
    tangent = (_e422 - (_e423 * dot(_e424, _e425)));
    let _e429 = tangent;
    let _e430 = tangent;
    let _e432 = du;
    let _e433 = du;
    if (dot(_e429, _e430) <= (0.0000000001f * dot(_e432, _e433))) {
        let _e437 = (*n_19);
        return _e437;
    }
    let _e438 = tangent;
    tangent = normalize(_e438);
    let _e440 = (*n_19);
    let _e441 = tangent;
    bitangent = cross(_e440, _e441);
    let _e443 = bitangent;
    let _e444 = dv;
    handedness = dot(_e443, _e444);
    let _e446 = handedness;
    let _e447 = handedness;
    let _e449 = dv;
    let _e450 = dv;
    if ((_e446 * _e447) <= (0.0000000001f * dot(_e449, _e450))) {
        let _e454 = (*n_19);
        return _e454;
    }
    let _e455 = (*sampleRGB);
    local_52 = ((_e455 * 2f) - vec3(1f));
    let _e461 = unnamed.emissionNormal[3u];
    let _e462 = local_52;
    let _e464 = (_e462.xy * _e461);
    local_52[0u] = _e464.x;
    local_52[1u] = _e464.y;
    let _e469 = tangent;
    let _e471 = local_52[0u];
    let _e473 = bitangent;
    let _e474 = handedness;
    let _e478 = local_52[1u];
    let _e481 = (*n_19);
    let _e483 = local_52[2u];
    param_273 = (((_e469 * _e471) + ((_e473 * sign(_e474)) * _e478)) + (_e481 * _e483));
    let _e486 = (*n_19);
    param_274 = _e486;
    let _e487 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
    return _e487;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_53: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: f32;
    var param_289: f32;
    var param_290: f32;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var l_7: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var local_54: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var local_55: f32;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec2<f32>;
    var param_309: f32;
    var param_310: vec3<f32>;
    var param_311: f32;
    var param_312: f32;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: vec3<f32>;
    var param_318: f32;
    var param_319: f32;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: f32;
    var param_329: f32;
    var param_330: f32;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_56: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_334: i32;
    var entry: vec2<f32>;
    var local_57: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_10: i32;
    var param_335: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_336: i32;
    var intensity_1: vec4<f32>;
    var param_337: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_1: bool;
    var isArea: bool;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var moreAt: i32;
    var param_338: i32;
    var param_339: i32;
    var param_340: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_341: i32;
    var settings_1: vec4<f32>;
    var param_342: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_343: f32;
    var param_344: bool;
    var param_345: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: f32;
    var param_348: f32;
    var local_58: f32;
    var param_349: i32;
    var param_350: i32;
    var param_351: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_355: f32;
    var param_356: f32;
    var param_357: vec3<f32>;
    var param_358: f32;
    var param_359: f32;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: f32;
    var param_370: f32;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: vec3<f32>;
    var param_374: f32;
    var param_375: vec3<f32>;
    var param_376: f32;
    var param_377: f32;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: f32;
    var param_387: f32;
    var param_388: f32;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_59: f32;
    var reflection_2: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: f32;
    var param_394: f32;
    var param_395: f32;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_399: vec3<f32>;
    var param_400: f32;
    var param_401: f32;
    var param_402: f32;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_406: vec3<f32>;
    var param_407: f32;
    var param_408: f32;
    var param_409: vec3<f32>;
    var view_1: i32;
    var param_410: i32;
    var param_411: vec3<f32>;
    var param_412: vec3<f32>;
    var param_413: f32;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: f32;
    var radiance: vec3<f32>;
    var param_418: vec3<f32>;
    var param_419: vec3<f32>;
    var phi_8724_: bool;
    var phi_8780_: bool;
    var phi_8885_: bool;
    var phi_8893_: bool;
    var phi_8905_: bool;
    var phi_8920_: bool;
    var phi_9407_: bool;

    let _e585 = unnamed.baseFactor;
    let _e586 = albedo;
    base_8 = (_e585 * _e586);
    let _e589 = unnamed.emissionNormal;
    emission = _e589.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e591 = surfaceNormal;
    param_275 = _e591;
    param_276 = vec3<f32>(0f, 1f, 0f);
    let _e592 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_275), (&param_276));
    n_20 = _e592;
    let _e593 = cardWorld_1;
    let _e594 = dpdx(_e593);
    dpdx_4 = _e594;
    let _e595 = cardWorld_1;
    let _e596 = dpdy(_e595);
    dpdy_4 = _e596;
    let _e598 = gl_FragCoord_1[2u];
    let _e599 = dpdx(_e598);
    let _e601 = gl_FragCoord_1[2u];
    let _e602 = dpdy(_e601);
    depthSlope_1 = vec2<f32>(_e599, _e602);
    let _e605 = metalRoughOcclusion[3u];
    if (_e605 > 0.5f) {
        let _e607 = mapRegion;
        tile_3 = (_e607.zw * 0.5f);
        let _e610 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e610)));
        let _e615 = mapRegion;
        let _e617 = coord;
        let _e618 = tile_3;
        let _e620 = edge_5;
        let _e621 = edge_5;
        let _e622 = tile_3;
        let _e623 = edge_5;
        uv_9 = (_e615.xy + clamp((_e617 * _e618), _e620, max(_e621, (_e622 - _e623))));
        let _e628 = uv_9;
        let _e629 = textureSample(atlasTexture, atlasSampler, _e628);
        colorMap = _e629;
        let _e630 = colorMap;
        param_277 = _e630.xyz;
        let _e632 = srgbToLinear_u0028_vf3_u003b((&param_277));
        let _e634 = colorMap[3u];
        let _e639 = base_8;
        base_8 = (_e639 * vec4<f32>(_e632.x, _e632.y, _e632.z, _e634));
        let _e641 = uv_9;
        let _e643 = tile_3[0u];
        let _e646 = textureSample(atlasTexture, atlasSampler, (_e641 + vec2<f32>(_e643, 0f)));
        let _e647 = n_20;
        param_278 = _e647;
        param_279 = _e646.xyz;
        let _e649 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
        n_20 = _e649;
        let _e650 = uv_9;
        let _e652 = tile_3[1u];
        let _e655 = textureSample(atlasTexture, atlasSampler, (_e650 + vec2<f32>(0f, _e652)));
        orm = _e655.xyz;
        let _e657 = uv_9;
        let _e658 = tile_3;
        let _e660 = textureSample(atlasTexture, atlasSampler, (_e657 + _e658));
        param_280 = _e660.xyz;
        let _e662 = srgbToLinear_u0028_vf3_u003b((&param_280));
        let _e663 = emission;
        emission = (_e663 * _e662);
    }
    let _e665 = bakedMaterial;
    orm = _e665.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e669 = unnamed.drawFiber[3u];
    isStrand = (_e669 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e671 = isStrand;
    if _e671 {
        let _e674 = unnamed.drawFiber[3u];
        if (_e674 > 1.5f) {
            let _e676 = surfaceNormal;
            param_281 = _e676;
            param_282 = vec3<f32>(0f, 1f, 0f);
            let _e677 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_281), (&param_282));
            local_53 = _e677;
        } else {
            let _e678 = dpdx_4;
            param_283 = _e678;
            let _e679 = dpdy_4;
            param_284 = _e679;
            let _e680 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_283), (&param_284));
            local_53 = _e680;
        }
        let _e681 = local_53;
        strand = _e681;
    }
    let _e683 = unnamed.drawScatter;
    scatter_2 = _e683.xyz;
    let _e686 = metalRoughOcclusion[0u];
    let _e688 = orm[2u];
    metallic_5 = clamp((_e686 * _e688), 0f, 1f);
    let _e692 = metalRoughOcclusion[1u];
    let _e694 = orm[1u];
    roughness_10 = clamp((_e692 * _e694), 0.045f, 1f);
    let _e698 = orm[0u];
    let _e700 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e698, _e700);
    let _e703 = unnamed.drawThin;
    thin = _e703.xyz;
    let _e706 = bakedMaterial[3u];
    let _e707 = thin;
    thin = (_e707 * _e706);
    let _e712 = unnamed_1.weatherData[1i][3u];
    let _e713 = (_e712 > 0f);
    phi_8724_ = _e713;
    if !(_e713) {
        let _e717 = unnamed_1.weatherData[0i];
        let _e720 = unnamed_1.weatherData[0i];
        let _e725 = unnamed_1.weatherData[1i][0u];
        let _e730 = unnamed_1.weatherData[1i][1u];
        phi_8724_ = (((dot(_e717, _e720) + _e725) + _e730) > 0f);
    }
    let _e734 = phi_8724_;
    weather = _e734;
    if NO_WEATHER {
        weather = false;
    }
    let _e735 = weather;
    if _e735 {
        let _e736 = base_8;
        b_6 = _e736.xyz;
        let _e738 = surfaceNormal;
        param_285 = _e738;
        param_286 = vec3<f32>(0f, 1f, 0f);
        let _e739 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_285), (&param_286));
        let _e740 = b_6;
        param_287 = _e740;
        let _e741 = metallic_5;
        param_288 = _e741;
        let _e742 = roughness_10;
        param_289 = _e742;
        let _e743 = ao_3;
        param_290 = _e743;
        let _e744 = n_20;
        param_291 = _e744;
        param_292 = _e739;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292));
        let _e745 = param_287;
        b_6 = _e745;
        let _e746 = param_288;
        metallic_5 = _e746;
        let _e747 = param_289;
        roughness_10 = _e747;
        let _e748 = param_290;
        ao_3 = _e748;
        let _e749 = param_291;
        n_20 = _e749;
        let _e750 = b_6;
        base_8[0u] = _e750.x;
        base_8[1u] = _e750.y;
        base_8[2u] = _e750.z;
    }
    let _e757 = base_8;
    shadedBase = _e757.xyz;
    let _e759 = metallic_5;
    let _e761 = snowCover;
    let _e764 = scatter_2;
    scatter_2 = (_e764 * ((1f - _e759) * (1f - _e761)));
    let _e768 = unnamed.drawScatter[3u];
    let _e769 = (_e768 > 0f);
    phi_8780_ = _e769;
    if _e769 {
        let _e770 = scatter_2;
        phi_8780_ = any((_e770 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e774 = phi_8780_;
    isSoft = _e774;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e775 = surfaceNormal;
    param_293 = _e775;
    let _e776 = n_20;
    param_294 = _e776;
    let _e777 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
    smoothNormal_1 = _e777;
    let _e778 = snowCover;
    if (_e778 > 0.5f) {
        isStrand = false;
    }
    let _e780 = isSoft;
    if _e780 {
        let _e783 = unnamed.drawScatter[3u];
        lightDepth = _e783;
        let _e784 = smoothNormal_1;
        let _e787 = unnamed.drawScatter[3u];
        shadowOffset = (_e784 * _e787);
    }
    let _e789 = isStrand;
    if _e789 {
        isSoft = false;
        let _e792 = unnamed.drawFiber[2u];
        lightDepth = _e792;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e793 = metallic_5;
    let _e795 = snowCover;
    let _e798 = thin;
    thin = (_e798 * ((1f - _e793) * (1f - _e795)));
    let _e800 = thin;
    translucent = any((_e800 > vec3<f32>(0f, 0f, 0f)));
    let _e803 = shadedBase;
    let _e804 = thin;
    let _e809 = shadedBase;
    shadedBase = (_e809 / max(vec3<f32>(1f, 1f, 1f), (_e803 * (vec3(1f) + _e804))));
    let _e811 = shadedBase;
    let _e812 = thin;
    farBase = (_e811 * _e812);
    let _e815 = unnamed.camera;
    let _e817 = world;
    param_295 = (_e815.xyz - _e817);
    let _e819 = n_20;
    param_296 = _e819;
    let _e820 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_295), (&param_296));
    v_12 = _e820;
    let _e822 = unnamed.sun;
    param_297 = _e822.xyz;
    param_298 = vec3<f32>(0f, 0f, 0f);
    let _e824 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_297), (&param_298));
    l_7 = _e824;
    let _e825 = isStrand;
    if _e825 {
        let _e828 = unnamed.drawFiber[3u];
        if (_e828 > 1.5f) {
            let _e830 = strand;
            let _e831 = v_12;
            param_299 = (_e830 + (_e831 * 0.5f));
            let _e834 = strand;
            param_300 = _e834;
            let _e835 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
            local_54 = _e835;
        } else {
            let _e836 = v_12;
            let _e837 = strand;
            let _e838 = v_12;
            let _e839 = strand;
            param_301 = (_e836 - (_e837 * dot(_e838, _e839)));
            let _e843 = n_20;
            param_302 = _e843;
            let _e844 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_301), (&param_302));
            local_54 = _e844;
        }
        let _e845 = local_54;
        n_20 = _e845;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8885_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e849 = unnamed_1.cascadeView[3u];
        phi_8885_ = (_e849 < 0.5f);
    }
    let _e852 = phi_8885_;
    phi_8893_ = _e852;
    if !(_e852) {
        let _e854 = n_20;
        let _e855 = l_7;
        phi_8893_ = (dot(_e854, _e855) > 0f);
    }
    let _e859 = phi_8893_;
    let _e860 = translucent;
    let _e862 = isSoft;
    let _e864 = isStrand;
    let _e865 = (((_e859 || _e860) || _e862) || _e864);
    phi_8905_ = _e865;
    if !(_e865) {
        let _e867 = debugView_u0028_();
        phi_8905_ = (_e867 == 9i);
    }
    let _e870 = phi_8905_;
    if _e870 {
        let _e871 = surfaceNormal;
        param_303 = _e871;
        let _e872 = n_20;
        param_304 = _e872;
        let _e873 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_303), (&param_304));
        let _e874 = translucent;
        phi_8920_ = _e874;
        if _e874 {
            let _e875 = n_20;
            let _e876 = l_7;
            phi_8920_ = (dot(_e875, _e876) < 0f);
        }
        let _e880 = phi_8920_;
        if _e880 {
            let _e883 = unnamed.drawThin[3u];
            local_55 = _e883;
        } else {
            local_55 = 0f;
        }
        param_305 = _e873;
        let _e884 = dpdx_4;
        param_306 = _e884;
        let _e885 = dpdy_4;
        param_307 = _e885;
        let _e886 = depthSlope_1;
        param_308 = _e886;
        let _e887 = local_55;
        param_309 = _e887;
        let _e888 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_305), (&param_306), (&param_307), (&param_308), (&param_309));
        shadow_3 = _e888;
        let _e889 = shadow_3;
        if (_e889 > 0f) {
            let _e891 = isStrand;
            if _e891 {
                let _e892 = shadedBase;
                param_310 = _e892;
                let _e893 = roughness_10;
                param_311 = _e893;
                param_312 = 1f;
                let _e894 = strand;
                param_313 = _e894;
                let _e895 = v_12;
                param_314 = _e895;
                let _e896 = l_7;
                param_315 = _e896;
                let _e897 = shadow_3;
                param_316 = _e897;
                let _e898 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316));
                direct_1 = _e898;
            } else {
                let _e899 = isSoft;
                if _e899 {
                    let _e900 = shadedBase;
                    param_317 = _e900;
                    let _e901 = roughness_10;
                    param_318 = _e901;
                    param_319 = 1f;
                    let _e902 = scatter_2;
                    param_320 = _e902;
                    let _e903 = n_20;
                    param_321 = _e903;
                    let _e904 = smoothNormal_1;
                    param_322 = _e904;
                    let _e905 = v_12;
                    param_323 = _e905;
                    let _e906 = l_7;
                    param_324 = _e906;
                    let _e907 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323), (&param_324));
                    let _e908 = shadow_3;
                    param_325 = _e908;
                    let _e909 = scatter_2;
                    param_326 = _e909;
                    let _e910 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_325), (&param_326));
                    let _e911 = shadow_3;
                    direct_1 = (_e907 * (_e910 / vec3(_e911)));
                } else {
                    let _e915 = shadedBase;
                    param_327 = _e915;
                    let _e916 = metallic_5;
                    param_328 = _e916;
                    let _e917 = roughness_10;
                    param_329 = _e917;
                    param_330 = 1f;
                    let _e918 = n_20;
                    param_331 = _e918;
                    let _e919 = v_12;
                    param_332 = _e919;
                    let _e920 = l_7;
                    param_333 = _e920;
                    let _e921 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                    direct_1 = _e921;
                }
            }
            let _e922 = translucent;
            if _e922 {
                let _e923 = farBase;
                let _e924 = n_20;
                let _e925 = l_7;
                let _e931 = direct_1;
                direct_1 = (_e931 + (_e923 * (0.96f * max(-(dot(_e924, _e925)), 0f))));
            }
            let _e935 = unnamed_1.skyLight[0i];
            let _e937 = shadow_3;
            let _e939 = direct_1;
            direct_1 = (_e939 * (_e935.xyz * _e937));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e944 = unnamed_1.localLights[0i][0u];
    clustered = (_e944 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e946 = clustered;
    if _e946 {
        let _e949 = unnamed_1.localLights[1i];
        grid_3 = _e949;
        let _e952 = unnamed_1.localLights[2i];
        slices = _e952;
        let _e953 = screenPosition;
        let _e956 = screenPosition[2u];
        ndc_5 = (_e953.xy / vec2(_e956));
        let _e959 = ndc_5;
        let _e963 = grid_3;
        let _e967 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e959 * 0.5f) + vec2(0.5f)) * _e963.xy)), vec2<f32>(0f, 0f), (_e967.xy - vec2(1f))));
        let _e973 = world;
        let _e975 = unnamed.camera;
        range_3 = length((_e973 - _e975.xyz));
        let _e979 = range_3;
        let _e981 = slices[0u];
        if (_e979 <= _e981) {
            local_56 = 0i;
        } else {
            let _e983 = range_3;
            let _e985 = slices[0u];
            let _e989 = slices[1u];
            local_56 = i32(floor((log((_e983 / _e985)) * _e989)));
        }
        let _e993 = local_56;
        slice = _e993;
        let _e994 = slice;
        let _e996 = grid_3[2u];
        if (_e994 < i32(_e996)) {
            let _e999 = slice;
            let _e1001 = grid_3[1u];
            let _e1005 = tile_4[1u];
            let _e1008 = grid_3[0u];
            let _e1012 = tile_4[0u];
            cluster = ((((_e999 * i32(_e1001)) + _e1005) * i32(_e1008)) + _e1012);
            let _e1015 = grid_3[3u];
            let _e1017 = cluster;
            param_334 = (i32(_e1015) + (_e1017 / 2i));
            let _e1020 = lightTexel_u0028_i1_u003b((&param_334));
            ranges = _e1020;
            let _e1021 = cluster;
            if ((_e1021 & 1i) == 0i) {
                let _e1024 = ranges;
                local_57 = _e1024.xy;
            } else {
                let _e1026 = ranges;
                local_57 = _e1026.zw;
            }
            let _e1028 = local_57;
            entry = _e1028;
            let _e1030 = entry[0u];
            first_4 = i32(_e1030);
            let _e1033 = entry[1u];
            count_6 = i32(_e1033);
        }
    }
    k_4 = 0i;
    loop {
        let _e1035 = k_4;
        let _e1036 = count_6;
        if (_e1035 < _e1036) {
            let _e1038 = first_4;
            let _e1039 = k_4;
            item = (_e1038 + _e1039);
            let _e1044 = unnamed_1.localLights[2i][2u];
            let _e1046 = item;
            param_335 = (i32(_e1044) + (_e1046 / 4i));
            let _e1049 = lightTexel_u0028_i1_u003b((&param_335));
            let _e1050 = item;
            let _e1051 = (_e1050 & 3i);
            i_10 = i32(select(select(select(_e1049[0i], _e1049[1i], (1i == _e1051)), _e1049[2i], (2i == _e1051)), _e1049[3i], (3i == _e1051)));
            let _e1067 = i_10;
            offset_13 = (4i * _e1067);
            let _e1069 = offset_13;
            param_336 = _e1069;
            let _e1070 = lightTexel_u0028_i1_u003b((&param_336));
            source = _e1070;
            let _e1071 = offset_13;
            param_337 = (_e1071 + 1i);
            let _e1073 = lightTexel_u0028_i1_u003b((&param_337));
            intensity_1 = _e1073;
            let _e1074 = intensity_1;
            if !(any((_e1074.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1079 = source;
            let _e1081 = world;
            delta = (_e1079.xyz - _e1081);
            let _e1083 = delta;
            let _e1084 = delta;
            d2_ = dot(_e1083, _e1084);
            let _e1087 = source[3u];
            let _e1089 = source[3u];
            r2_ = (_e1087 * _e1089);
            let _e1091 = d2_;
            let _e1093 = d2_;
            let _e1094 = r2_;
            if ((_e1091 <= 0.00000000000000000001f) || (_e1093 >= _e1094)) {
                continue;
            }
            let _e1097 = delta;
            let _e1098 = d2_;
            toward = (_e1097 * inverseSqrt(_e1098));
            let _e1102 = intensity_1[3u];
            spot_1 = (_e1102 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1105 = intensity_1[3u];
            if (abs((_e1105 - 0.5f)) > 1f) {
                let _e1112 = unnamed_1.localLights[1i][3u];
                let _e1114 = i_10;
                let _e1118 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1112) + (3i * (_e1114 - i32(_e1118))));
                let _e1123 = moreAt;
                param_338 = _e1123;
                let _e1124 = lightTexel_u0028_i1_u003b((&param_338));
                lampMore = _e1124;
                let _e1126 = lampMore[0u];
                let _e1130 = unnamed.drawLayers[0u];
                if ((i32(_e1126) & i32(_e1130)) == 0i) {
                    continue;
                }
                let _e1135 = lampMore[2u];
                isArea = (_e1135 > 0f);
                let _e1137 = isArea;
                if _e1137 {
                    spot_1 = false;
                    let _e1138 = moreAt;
                    param_339 = (_e1138 + 1i);
                    let _e1140 = lightTexel_u0028_i1_u003b((&param_339));
                    areaSide_2 = _e1140;
                    let _e1141 = moreAt;
                    param_340 = (_e1141 + 2i);
                    let _e1143 = lightTexel_u0028_i1_u003b((&param_340));
                    areaRise_2 = _e1143;
                }
            }
            let _e1144 = translucent;
            let _e1145 = isSoft;
            let _e1147 = isStrand;
            litThrough = ((_e1144 || _e1145) || _e1147);
            let _e1149 = n_20;
            let _e1150 = toward;
            let _e1153 = litThrough;
            let _e1156 = isArea;
            if (((dot(_e1149, _e1150) <= 0f) && !(_e1153)) && !(_e1156)) {
                continue;
            }
            let _e1159 = d2_;
            let _e1160 = r2_;
            ratio = (_e1159 / _e1160);
            let _e1162 = ratio;
            let _e1163 = ratio;
            cutoff = max(0f, (1f - (_e1162 * _e1163)));
            let _e1167 = cutoff;
            let _e1168 = cutoff;
            let _e1170 = d2_;
            attenuation = ((_e1167 * _e1168) / max(_e1170, 0.0001f));
            let _e1174 = lampMore[1u];
            if (_e1174 != 0f) {
                let _e1176 = d2_;
                let _e1179 = lampMore[1u];
                let _e1181 = attenuation;
                attenuation = (_e1181 * pow(max(_e1176, 0.0001f), _e1179));
            }
            let _e1183 = offset_13;
            param_341 = (_e1183 + 2i);
            let _e1185 = lightTexel_u0028_i1_u003b((&param_341));
            cone = _e1185;
            let _e1186 = offset_13;
            param_342 = (_e1186 + 3i);
            let _e1188 = lightTexel_u0028_i1_u003b((&param_342));
            settings_1 = _e1188;
            shadowSpread_1 = 1f;
            let _e1189 = spot_1;
            if _e1189 {
                let _e1190 = cone;
                let _e1192 = toward;
                angle_1 = dot(_e1190.xyz, -(_e1192));
                let _e1195 = angle_1;
                let _e1197 = cone[3u];
                if (_e1195 <= _e1197) {
                    continue;
                }
                let _e1200 = settings_1[0u];
                let _e1202 = cone[3u];
                if (_e1200 > _e1202) {
                    let _e1205 = cone[3u];
                    let _e1207 = settings_1[0u];
                    let _e1208 = angle_1;
                    let _e1210 = attenuation;
                    attenuation = (_e1210 * smoothstep(_e1205, _e1207, _e1208));
                }
                let _e1213 = cone[3u];
                let _e1215 = cone[3u];
                let _e1221 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1213 * _e1215)))) / max(0.001f, _e1221));
                let _e1224 = shadowSpread_1;
                if (_e1224 > 1f) {
                    let _e1226 = shadowSpread_1;
                    let _e1227 = angle_1;
                    shadowSpread_1 = max(1f, (_e1226 * _e1227));
                }
            }
            seen_1 = 1f;
            let _e1231 = settings_1[1u];
            if (_e1231 > 0.5f) {
                let _e1233 = d2_;
                let _e1236 = settings_1[1u];
                param_343 = _e1236;
                let _e1237 = spot_1;
                param_344 = _e1237;
                let _e1238 = source;
                param_345 = _e1238.xyz;
                let _e1240 = toward;
                param_346 = _e1240;
                param_347 = sqrt(_e1233);
                let _e1241 = shadowSpread_1;
                param_348 = _e1241;
                let _e1242 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348));
                seen_1 = _e1242;
            }
            phi_9407_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1245 = lampMore[3u];
                phi_9407_ = (_e1245 <= 0.5f);
            }
            let _e1248 = phi_9407_;
            if _e1248 {
                local_58 = 1f;
            } else {
                let _e1250 = lampMore[3u];
                let _e1253 = world;
                let _e1254 = smokeBall;
                let _e1258 = smokeBall[3u];
                let _e1259 = toward;
                let _e1262 = source;
                let _e1265 = i_10;
                param_349 = _e1265;
                param_350 = (i32(_e1250) - 1i);
                param_351 = (((_e1253 + _e1254.xyz) + (_e1259 * _e1258)) - _e1262.xyz);
                let _e1266 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_349), (&param_350), (&param_351));
                local_58 = _e1266;
            }
            let _e1267 = local_58;
            let _e1268 = seen_1;
            seen_1 = (_e1268 * _e1267);
            let _e1270 = seen_1;
            let _e1271 = attenuation;
            attenuation = (_e1271 * _e1270);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1273 = isArea;
            if _e1273 {
                let _e1274 = cone;
                let _e1276 = toward;
                if (dot(_e1274.xyz, _e1276) >= 0f) {
                    continue;
                }
                let _e1279 = delta;
                param_352 = _e1279;
                let _e1280 = areaSide_2;
                param_353 = _e1280.xyz;
                let _e1282 = areaRise_2;
                param_354 = _e1282.xyz;
                let _e1284 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_352), (&param_353), (&param_354));
                areaArriving = _e1284;
                let _e1285 = areaArriving;
                solidAngle_1 = length(_e1285);
                let _e1287 = solidAngle_1;
                if (_e1287 <= 0.000000001f) {
                    continue;
                }
                let _e1289 = areaArriving;
                let _e1290 = solidAngle_1;
                toward = (_e1289 / vec3(_e1290));
                let _e1293 = d2_;
                let _e1295 = solidAngle_1;
                let _e1298 = lampMore[2u];
                let _e1300 = attenuation;
                attenuation = (_e1300 * ((max(_e1293, 0.0001f) * _e1295) / _e1298));
                let _e1302 = n_20;
                let _e1303 = toward;
                areaUpright = dot(_e1302, _e1303);
                let _e1305 = litThrough;
                if !(_e1305) {
                    let _e1307 = solidAngle_1;
                    let _e1309 = areaUpright;
                    param_355 = _e1309;
                    param_356 = (_e1307 / 3.1415927f);
                    let _e1310 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_355), (&param_356));
                    areaRisen = _e1310;
                    let _e1311 = shadedBase;
                    param_357 = _e1311;
                    let _e1312 = metallic_5;
                    param_358 = _e1312;
                    let _e1313 = roughness_10;
                    param_359 = _e1313;
                    let _e1315 = settings_1[3u];
                    param_360 = _e1315;
                    let _e1316 = n_20;
                    param_361 = _e1316;
                    let _e1317 = v_12;
                    param_362 = _e1317;
                    let _e1318 = delta;
                    param_363 = _e1318;
                    let _e1319 = areaSide_2;
                    param_364 = _e1319.xyz;
                    let _e1321 = areaRise_2;
                    param_365 = _e1321.xyz;
                    let _e1323 = cone;
                    param_366 = _e1323.xyz;
                    let _e1325 = solidAngle_1;
                    param_367 = _e1325;
                    let _e1326 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367));
                    lampHighlight = _e1326;
                    let _e1327 = toward;
                    let _e1328 = n_20;
                    let _e1329 = areaUpright;
                    areaLeaning = (_e1327 - (_e1328 * _e1329));
                    let _e1332 = areaLeaning;
                    areaTilt = length(_e1332);
                    let _e1334 = areaTilt;
                    if (_e1334 > 0.00001f) {
                        let _e1336 = n_20;
                        let _e1337 = areaRisen;
                        let _e1339 = areaLeaning;
                        let _e1340 = areaRisen;
                        let _e1341 = areaRisen;
                        let _e1346 = areaTilt;
                        toward = ((_e1336 * _e1337) + (_e1339 * (sqrt(max(0f, (1f - (_e1340 * _e1341)))) / _e1346)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1351 = isStrand;
            if _e1351 {
                let _e1352 = shadedBase;
                param_368 = _e1352;
                let _e1353 = roughness_10;
                param_369 = _e1353;
                let _e1355 = settings_1[3u];
                param_370 = _e1355;
                let _e1356 = strand;
                param_371 = _e1356;
                let _e1357 = v_12;
                param_372 = _e1357;
                let _e1358 = toward;
                param_373 = _e1358;
                let _e1359 = seen_1;
                param_374 = _e1359;
                let _e1360 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374));
                reflected = _e1360;
            } else {
                let _e1361 = isSoft;
                if _e1361 {
                    let _e1362 = shadedBase;
                    param_375 = _e1362;
                    let _e1363 = roughness_10;
                    param_376 = _e1363;
                    let _e1365 = settings_1[3u];
                    param_377 = _e1365;
                    let _e1366 = scatter_2;
                    param_378 = _e1366;
                    let _e1367 = n_20;
                    param_379 = _e1367;
                    let _e1368 = smoothNormal_1;
                    param_380 = _e1368;
                    let _e1369 = v_12;
                    param_381 = _e1369;
                    let _e1370 = toward;
                    param_382 = _e1370;
                    let _e1371 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382));
                    let _e1372 = seen_1;
                    param_383 = _e1372;
                    let _e1373 = scatter_2;
                    param_384 = _e1373;
                    let _e1374 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_383), (&param_384));
                    let _e1375 = seen_1;
                    reflected = (_e1371 * (_e1374 / vec3(max(_e1375, 0.00001f))));
                } else {
                    let _e1380 = shadedBase;
                    param_385 = _e1380;
                    let _e1381 = metallic_5;
                    param_386 = _e1381;
                    let _e1382 = roughness_10;
                    param_387 = _e1382;
                    let _e1384 = settings_1[3u];
                    param_388 = _e1384;
                    let _e1385 = n_20;
                    param_389 = _e1385;
                    let _e1386 = v_12;
                    param_390 = _e1386;
                    let _e1387 = toward;
                    param_391 = _e1387;
                    let _e1388 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390), (&param_391));
                    reflected = _e1388;
                }
            }
            let _e1389 = lampHighlight;
            let _e1390 = reflected;
            reflected = (_e1390 + _e1389);
            let _e1392 = translucent;
            if _e1392 {
                let _e1393 = farBase;
                let _e1394 = n_20;
                let _e1395 = toward;
                let _e1401 = reflected;
                reflected = (_e1401 + (_e1393 * (0.96f * max(-(dot(_e1394, _e1395)), 0f))));
            }
            let _e1403 = reflected;
            let _e1404 = intensity_1;
            let _e1407 = attenuation;
            let _e1410 = direct_1;
            direct_1 = (_e1410 + ((_e1403 * _e1404.xyz) * (_e1407 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1412 = k_4;
            k_4 = (_e1412 + 1i);
        }
    }
    let _e1414 = isStrand;
    if _e1414 {
        let _e1415 = roughness_10;
        local_59 = max(_e1415, 0.8f);
    } else {
        let _e1417 = roughness_10;
        local_59 = _e1417;
    }
    let _e1418 = shadedBase;
    param_392 = _e1418;
    let _e1419 = metallic_5;
    param_393 = _e1419;
    let _e1420 = local_59;
    param_394 = _e1420;
    let _e1421 = ao_3;
    param_395 = _e1421;
    let _e1422 = n_20;
    param_396 = _e1422;
    let _e1423 = v_12;
    param_397 = _e1423;
    let _e1424 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398));
    let _e1425 = param_398;
    reflection_2 = _e1425;
    ambient_1 = _e1424;
    let _e1426 = translucent;
    if _e1426 {
        let _e1427 = n_20;
        let _e1429 = farBase;
        param_399 = _e1429;
        param_400 = 0f;
        param_401 = 1f;
        let _e1430 = ao_3;
        param_402 = _e1430;
        param_403 = -(_e1427);
        let _e1431 = v_12;
        param_404 = _e1431;
        let _e1432 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405));
        let _e1433 = param_405;
        mirrored = _e1433;
        behind_1 = _e1432;
        let _e1434 = behind_1;
        let _e1435 = mirrored;
        let _e1437 = ambient_1;
        ambient_1 = (_e1437 + (_e1434 - _e1435));
    }
    let _e1439 = shadedBase;
    param_406 = _e1439;
    let _e1440 = metallic_5;
    param_407 = _e1440;
    let _e1441 = ao_3;
    param_408 = _e1441;
    let _e1442 = n_20;
    param_409 = _e1442;
    let _e1443 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_406), (&param_407), (&param_408), (&param_409));
    flash_1 = _e1443;
    let _e1444 = debugView_u0028_();
    view_1 = _e1444;
    let _e1445 = view_1;
    if (_e1445 != 0i) {
        let _e1447 = direct_1;
        let _e1448 = flash_1;
        let _e1452 = unnamed.sun[3u];
        let _e1454 = ambient_1;
        let _e1455 = reflection_2;
        let _e1459 = unnamed.sun[3u];
        let _e1461 = reflection_2;
        let _e1464 = unnamed.sun[3u];
        let _e1466 = view_1;
        param_410 = _e1466;
        let _e1467 = base_8;
        param_411 = _e1467.xyz;
        let _e1469 = n_20;
        param_412 = _e1469;
        let _e1470 = roughness_10;
        param_413 = _e1470;
        param_414 = ((_e1447 + _e1448) * _e1452);
        param_415 = ((_e1454 - _e1455) * _e1459);
        param_416 = (_e1461 * _e1464);
        let _e1471 = shadow_3;
        param_417 = _e1471;
        let _e1472 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416), (&param_417));
        return _e1472;
    }
    let _e1473 = flash_1;
    let _e1474 = ambient_1;
    ambient_1 = (_e1474 + _e1473);
    let _e1476 = direct_1;
    let _e1477 = ambient_1;
    let _e1479 = emission;
    param_418 = ((_e1476 + _e1477) + _e1479);
    let _e1481 = applyHaze_u0028_vf3_u003b((&param_418));
    let _e1484 = unnamed.sun[3u];
    radiance = (_e1481 * _e1484);
    let _e1487 = surfaceMode[1u];
    if (_e1487 > 0.5f) {
        let _e1489 = radiance;
        let _e1492 = clamp(_e1489, vec3(0f), vec3(65504f));
        let _e1494 = base_8[3u];
        return vec4<f32>(_e1492.x, _e1492.y, _e1492.z, _e1494);
    }
    let _e1499 = radiance;
    param_419 = _e1499;
    let _e1500 = linearToSrgb_u0028_vf3_u003b((&param_419));
    let _e1502 = base_8[3u];
    return vec4<f32>(_e1500.x, _e1500.y, _e1500.z, _e1502);
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e354 = (*p_15);
    let _e357 = unnamed.impostorTile[0u];
    let _e361 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e354 * _e357) / vec3((6f * _e361))))) + vec3(512i));
    let _e370 = cell_4[0u];
    let _e374 = cell_4[1u];
    let _e379 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e370) * 2654435761u) ^ (bitcast<u32>(_e374) * 2246822519u)) ^ (bitcast<u32>(_e379) * 3266489917u));
    let _e383 = h_8;
    let _e384 = h_8;
    h_8 = ((_e383 ^ (_e384 >> u32(15i))) * 2146121005u);
    let _e389 = h_8;
    let _e390 = h_8;
    h_8 = ((_e389 ^ (_e390 >> u32(14i))) * 2221713035u);
    let _e395 = h_8;
    let _e396 = h_8;
    return (f32(((_e395 ^ (_e396 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_13: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e355 = (*lod);
    let _e360 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e355)))) / _e360.xy);
    let _e364 = (*cell_5);
    let _e365 = (*at_13);
    let _e366 = inset;
    let _e367 = inset;
    let _e374 = unnamed.impostorShape[1u];
    let _e377 = unnamed.impostorShape[2u];
    let _e380 = unnamed.impostorTile[3u];
    return ((_e364 + clamp(_e365, _e366, (vec2(1f) - _e367))) / vec2<f32>(_e374, (_e377 * (1f + _e380))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_25: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_4: f32;
    var wide: f32;
    var tall: f32;
    var size_6: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_14: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_10: vec2<f32>;
    var depth_2: f32;
    var param_420: vec2<f32>;
    var param_421: vec2<f32>;
    var param_422: f32;
    var reach_3: f32;
    var place_1: vec2<f32>;
    var param_423: vec2<f32>;
    var param_424: vec2<f32>;
    var param_425: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_426: vec3<f32>;
    var param_427: vec2<f32>;
    var param_428: vec2<f32>;
    var param_429: f32;
    var weight_1: f32;
    var shape_2: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_10130_: bool;
    var phi_10164_: bool;
    var phi_10170_: bool;
    var phi_10188_: bool;
    var phi_10198_: bool;

    let _e390 = (*view_2)[3u];
    if (_e390 <= 0f) {
        return;
    }
    let _e392 = (*view_2);
    d_25 = _e392.xyz;
    let _e395 = d_25[2u];
    let _e397 = d_25[0u];
    right = normalize(vec3<f32>(_e395, 0f, -(_e397)));
    let _e401 = d_25;
    let _e402 = right;
    up_1 = cross(_e401, _e402);
    let _e404 = d_25;
    level_4 = length(_e404.xz);
    let _e409 = unnamed.impostorCenter[3u];
    wide = _e409;
    let _e412 = unnamed.impostorShape[0u];
    tall = _e412;
    let _e413 = wide;
    let _e414 = tall;
    let _e415 = level_4;
    let _e417 = wide;
    let _e419 = d_25[1u];
    size_6 = vec2<f32>(_e413, ((_e414 * _e415) + (_e417 * _e419)));
    let _e423 = wide;
    let _e424 = level_4;
    let _e426 = tall;
    let _e428 = d_25[1u];
    deep = ((_e423 * _e424) + (_e426 * _e428));
    let _e431 = (*toward_1);
    let _e432 = d_25;
    lean = max(dot(_e431, _e432), 0.3f);
    let _e435 = cardPoint_1;
    let _e436 = right;
    let _e438 = cardPoint_1;
    let _e439 = up_1;
    at_14 = vec2<f32>(dot(_e435, _e436), dot(_e438, _e439));
    let _e442 = (*toward_1);
    let _e443 = right;
    let _e445 = (*toward_1);
    let _e446 = up_1;
    along_1 = vec2<f32>(dot(_e442, _e443), dot(_e445, _e446));
    let _e449 = at_14;
    let _e451 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e449) / _e451));
    let _e454 = uv_10;
    param_420 = _e454;
    let _e455 = (*cell_6);
    param_421 = _e455;
    let _e456 = (*lod_1);
    param_422 = _e456;
    let _e457 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_420), (&param_421), (&param_422));
    let _e458 = (*lod_1);
    let _e459 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e457, _e458);
    depth_2 = ((_e459.z * 2f) - 1f);
    let _e463 = depth_2;
    let _e464 = deep;
    let _e466 = cardPoint_1;
    let _e467 = d_25;
    let _e470 = lean;
    reach_3 = (((_e463 * _e464) - dot(_e466, _e467)) / _e470);
    let _e472 = at_14;
    let _e473 = along_1;
    let _e474 = reach_3;
    let _e478 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e472 + (_e473 * _e474))) / _e478));
    let _e481 = uv_10;
    let _e483 = any((_e481 < vec2<f32>(0f, 0f)));
    phi_10130_ = _e483;
    if !(_e483) {
        let _e485 = uv_10;
        phi_10130_ = any((_e485 > vec2<f32>(1f, 1f)));
    }
    let _e489 = phi_10130_;
    if _e489 {
        return;
    }
    let _e490 = uv_10;
    place_1 = _e490;
    let _e491 = uv_10;
    param_423 = _e491;
    let _e492 = (*cell_6);
    param_424 = _e492;
    let _e493 = (*lod_1);
    param_425 = _e493;
    let _e494 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_423), (&param_424), (&param_425));
    uv_10 = _e494;
    let _e495 = uv_10;
    let _e496 = (*lod_1);
    let _e497 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e495, _e496);
    base_9 = _e497;
    order = 0f;
    let _e499 = cardAutumn_1[3u];
    let _e500 = (_e499 < 1f);
    phi_10164_ = _e500;
    if !(_e500) {
        let _e503 = viewColumns_1[3u];
        phi_10164_ = (_e503 > 0f);
    }
    let _e506 = phi_10164_;
    phi_10170_ = _e506;
    if _e506 {
        let _e508 = base_9[3u];
        phi_10170_ = (_e508 > 0f);
    }
    let _e511 = phi_10170_;
    if _e511 {
        let _e512 = cardPoint_1;
        let _e513 = (*toward_1);
        let _e514 = reach_3;
        param_426 = (_e512 + (_e513 * _e514));
        let _e517 = impostorOrder_u0028_vf3_u003b((&param_426));
        order = _e517;
    }
    let _e519 = cardAutumn_1[3u];
    let _e520 = (_e519 < 1f);
    phi_10188_ = _e520;
    if _e520 {
        let _e522 = base_9[3u];
        phi_10188_ = (_e522 > 0f);
    }
    let _e525 = phi_10188_;
    phi_10198_ = _e525;
    if _e525 {
        let _e526 = order;
        let _e530 = cardAutumn_1[3u];
        phi_10198_ = (((_e526 * 0.998f) + 0.001f) >= _e530);
    }
    let _e533 = phi_10198_;
    if _e533 {
        let _e534 = (*cell_6);
        let _e537 = unnamed.impostorShape[2u];
        let _e540 = place_1;
        param_427 = _e540;
        param_428 = (_e534 + vec2<f32>(0f, _e537));
        let _e541 = (*lod_1);
        param_429 = _e541;
        let _e542 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_427), (&param_428), (&param_429));
        uv_10 = _e542;
        let _e543 = uv_10;
        let _e544 = (*lod_1);
        let _e545 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e543, _e544);
        base_9 = _e545;
    }
    let _e547 = (*view_2)[3u];
    let _e549 = base_9[3u];
    weight_1 = (_e547 * _e549);
    let _e551 = weight_1;
    if (_e551 <= 0f) {
        return;
    }
    let _e553 = weight_1;
    let _e555 = (*sum).alpha;
    (*sum).alpha = (_e555 + _e553);
    let _e558 = weight_1;
    let _e559 = reach_3;
    let _e562 = (*sum).reach;
    (*sum).reach = (_e562 + (_e558 * _e559));
    let _e565 = uv_10;
    let _e566 = (*lod_1);
    let _e567 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e565, _e566);
    shape_2 = _e567;
    let _e568 = shape_2;
    tilt = ((_e568.xy * 2f) - vec2(1f));
    let _e573 = uv_10;
    let _e574 = (*lod_1);
    let _e577 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e573, max((_e574 - 1f), 0f));
    rough = _e577;
    let _e579 = viewColumns_1[3u];
    let _e581 = viewRows_1[3u];
    if ((_e579 + _e581) > 0f) {
        let _e585 = viewColumns_1[3u];
        let _e587 = order;
        turned = clamp(((_e585 * 1.6f) - (0.6f * (1f - _e587))), 0f, 1f);
        let _e593 = viewRows_1[3u];
        let _e596 = cardAutumn_1;
        let _e598 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e593)), _e596.xyz, vec3(_e598));
        let _e601 = leaf;
        let _e603 = rough[3u];
        let _e606 = base_9;
        let _e608 = (_e606.xyz * mix(vec3<f32>(1f, 1f, 1f), _e601, vec3(_e603)));
        base_9[0u] = _e608.x;
        base_9[1u] = _e608.y;
        base_9[2u] = _e608.z;
    }
    let _e615 = weight_1;
    let _e616 = base_9;
    let _e620 = (*sum).color;
    (*sum).color = (_e620 + (_e616.xyz * _e615));
    let _e623 = weight_1;
    let _e624 = right;
    let _e626 = tilt[0u];
    let _e628 = up_1;
    let _e630 = tilt[1u];
    let _e633 = d_25;
    let _e634 = tilt;
    let _e635 = tilt;
    let _e644 = (*sum).normal;
    (*sum).normal = (_e644 + ((((_e624 * _e626) + (_e628 * _e630)) + (_e633 * sqrt(max(0f, (1f - dot(_e634, _e635)))))) * _e623));
    let _e647 = weight_1;
    let _e648 = rough;
    let _e649 = _e648.xyz;
    let _e651 = shape_2[3u];
    let _e658 = (*sum).material;
    (*sum).material = (_e658 + (vec4<f32>(_e649.x, _e649.y, _e649.z, _e651) * _e647));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var ray_2: vec3<f32>;
    var range_4: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_430: vec4<f32>;
    var param_431: vec2<f32>;
    var param_432: vec3<f32>;
    var param_433: f32;
    var param_434: ImpostorPoint;
    var param_435: vec4<f32>;
    var param_436: vec2<f32>;
    var param_437: vec3<f32>;
    var param_438: f32;
    var param_439: ImpostorPoint;
    var param_440: vec4<f32>;
    var param_441: vec2<f32>;
    var param_442: vec3<f32>;
    var param_443: f32;
    var param_444: ImpostorPoint;
    var share_3: f32;
    var local_60: f32;

    let _e381 = unnamed.impostorTile;
    let _e386 = unnamed.impostorCenter[3u];
    let _e389 = unnamed.impostorShape[0u];
    texels = ((_e381.xy * 0.5f) / vec2<f32>(_e386, _e389));
    let _e392 = cardPoint_1;
    let _e393 = dpdx(_e392);
    dx_2 = _e393;
    let _e394 = cardPoint_1;
    let _e395 = dpdy(_e394);
    dy_1 = _e395;
    let _e396 = dx_2;
    let _e397 = dx_2;
    let _e399 = dy_1;
    let _e400 = dy_1;
    let _e407 = texels[0u];
    let _e409 = texels[1u];
    let _e416 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e396, _e397), dot(_e399, _e400)), 0.000000000001f))) + log2(max(_e407, _e409))) - 0.5f), 0f, _e416);
    let _e418 = cardEye_1;
    let _e420 = cardPoint_1;
    ray_2 = (_e418.xyz - _e420);
    let _e422 = ray_2;
    range_4 = length(_e422);
    let _e424 = ray_2;
    let _e425 = range_4;
    toward_2 = (_e424 / vec3(_e425));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e429 = viewColumns_1[0u];
    let _e431 = viewRows_1[0u];
    let _e433 = view0_1;
    param_430 = _e433;
    param_431 = vec2<f32>(_e429, _e431);
    let _e434 = toward_2;
    param_432 = _e434;
    let _e435 = lod_2;
    param_433 = _e435;
    let _e436 = sum_1;
    param_434 = _e436;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_430), (&param_431), (&param_432), (&param_433), (&param_434));
    let _e437 = param_434;
    sum_1 = _e437;
    let _e439 = sum_1.alpha;
    let _e441 = view1_1[3u];
    let _e444 = view2_1[3u];
    if (((_e439 + _e441) + _e444) >= 0.49f) {
        let _e448 = viewColumns_1[1u];
        let _e450 = viewRows_1[1u];
        let _e452 = view1_1;
        param_435 = _e452;
        param_436 = vec2<f32>(_e448, _e450);
        let _e453 = toward_2;
        param_437 = _e453;
        let _e454 = lod_2;
        param_438 = _e454;
        let _e455 = sum_1;
        param_439 = _e455;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_435), (&param_436), (&param_437), (&param_438), (&param_439));
        let _e456 = param_439;
        sum_1 = _e456;
    }
    let _e458 = sum_1.alpha;
    let _e460 = view2_1[3u];
    if ((_e458 + _e460) >= 0.49f) {
        let _e464 = viewColumns_1[2u];
        let _e466 = viewRows_1[2u];
        let _e468 = view2_1;
        param_440 = _e468;
        param_441 = vec2<f32>(_e464, _e466);
        let _e469 = toward_2;
        param_442 = _e469;
        let _e470 = lod_2;
        param_443 = _e470;
        let _e471 = sum_1;
        param_444 = _e471;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_440), (&param_441), (&param_442), (&param_443), (&param_444));
        let _e472 = param_444;
        sum_1 = _e472;
    }
    let _e474 = sum_1.alpha;
    share_3 = (1f / max(_e474, 0.001f));
    let _e478 = sum_1.color;
    let _e479 = share_3;
    (*color) = (_e478 * _e479);
    let _e482 = sum_1.normal;
    (*normal_1) = _e482;
    let _e484 = sum_1.material;
    let _e485 = share_3;
    (*material) = (_e484 * _e485);
    let _e487 = cardPoint_1;
    let _e488 = toward_2;
    let _e490 = sum_1.reach;
    let _e491 = share_3;
    (*point) = (_e487 + (_e488 * (_e490 * _e491)));
    let _e496 = sum_1.reach;
    let _e497 = share_3;
    let _e499 = range_4;
    cardLift = min(((_e496 * _e497) / _e499), 0.95f);
    let _e503 = cardEye_1[3u];
    if (_e503 > 8f) {
        let _e506 = gl_FragCoord_1[2u];
        local_60 = _e506;
    } else {
        let _e508 = cardEye_1[3u];
        let _e510 = gl_FragCoord_1[2u];
        let _e512 = cardEye_1[3u];
        let _e514 = cardLift;
        local_60 = clamp((_e508 + ((_e510 - _e512) / (1f - _e514))), 0f, 1f);
    }
    let _e519 = local_60;
    gl_FragDepth = _e519;
    let _e520 = gl_FragDepth;
    gl_FragDepth = min((_e520 * 1.000001f), 1f);
    let _e524 = sum_1.alpha;
    return _e524;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_61: vec3<f32>;
    var param_445: vec3<f32>;
    var param_446: vec3<f32>;
    var param_447: vec4<f32>;
    var param_448: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_449: vec3<f32>;
    var param_450: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e361 = gl_FragCoord_1;
    let _e364 = unnamed.pixelToNdc;
    let _e368 = unnamed.pixelToNdc;
    let _e370 = ((_e361.xy * _e364.xy) + _e368.zw);
    let _e373 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e370.x, _e370.y, 1f, _e373);
    let _e378 = unnamed.drawMaterial;
    surfaceMode = _e378;
    let _e380 = unnamed.drawFactors;
    metalRoughOcclusion = _e380;
    let _e382 = unnamed.drawRegion;
    mapRegion = _e382;
    let _e383 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_445), (&param_446), (&param_447), (&param_448));
    let _e384 = param_445;
    albedo[0u] = _e384.x;
    albedo[1u] = _e384.y;
    albedo[2u] = _e384.z;
    let _e391 = param_446;
    facing_3 = _e391;
    let _e392 = param_447;
    bakedMaterial = _e392;
    let _e393 = param_448;
    local_61 = _e393;
    if (_e383 < 0.49f) {
        discard;
    }
    let _e395 = albedo;
    let _e397 = instanceTint_1;
    let _e398 = (_e395.xyz * _e397);
    albedo = vec4<f32>(_e398.x, _e398.y, _e398.z, 1f);
    let _e403 = turn0_1;
    let _e404 = _e403.xyz;
    let _e405 = turn1_1;
    let _e406 = _e405.xyz;
    let _e407 = turn2_1;
    let _e408 = _e407.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e404.x, _e404.y, _e404.z), vec3<f32>(_e406.x, _e406.y, _e406.z), vec3<f32>(_e408.x, _e408.y, _e408.z));
    let _e423 = turn0_1[3u];
    let _e425 = turn1_1[3u];
    let _e427 = turn2_1[3u];
    let _e429 = turn;
    let _e431 = unnamed.impostorCenter;
    let _e433 = local_61;
    let _e437 = swayed_1;
    world = ((vec3<f32>(_e423, _e425, _e427) + (_e429 * (_e431.xyz + _e433))) + _e437);
    let _e440 = turn[0];
    let _e442 = turn[0];
    let _e445 = turn[1];
    let _e447 = turn[1];
    let _e450 = turn[2];
    let _e452 = turn[2];
    lengths = vec3<f32>(dot(_e440, _e442), dot(_e445, _e447), dot(_e450, _e452));
    let _e455 = turn;
    let _e456 = facing_3;
    let _e457 = lengths;
    param_449 = (_e455 * (_e456 / max(_e457, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_450 = vec3<f32>(0f, 1f, 0f);
    let _e461 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_449), (&param_450));
    surfaceNormal = _e461;
    let _e462 = physicalColor_u0028_();
    pixel = _e462;
    let _e463 = debugView_u0028_();
    if (_e463 == 0i) {
        let _e465 = softEdge_u0028_();
        let _e467 = pixel[3u];
        pixel[3u] = (_e467 * _e465);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_21: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_4: f32;
    var size_7: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area_2: f32;
    var local_62: vec3<f32>;
    var clearance: f32;
    var start_3: vec4<f32>;
    var k_5: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_11: vec2<f32>;
    var center_3: vec2<f32>;
    var d_26: f32;
    var offset_14: vec2<f32>;
    var expected: f32;
    var hit_3: vec4<f32>;
    var q_16: vec3<f32>;
    var gap_5: f32;
    var phi_1732_: bool;
    var phi_1740_: bool;
    var phi_1786_: bool;
    var phi_1918_: bool;
    var phi_1925_: bool;

    let _e384 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e384;
    let _e385 = reach_4;
    let _e387 = (NO_CONTACT_SHADOWS || (_e385 <= 0f));
    phi_1732_ = _e387;
    if !(_e387) {
        let _e391 = unnamed.drawLayers[1u];
        phi_1732_ = (_e391 > 0.5f);
    }
    let _e394 = phi_1732_;
    phi_1740_ = _e394;
    if !(_e394) {
        let _e396 = (*n_21);
        let _e397 = (*l_8);
        phi_1740_ = (dot(_e396, _e397) <= 0f);
    }
    let _e401 = phi_1740_;
    if _e401 {
        return 1f;
    }
    let _e402 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e402));
    let _e406 = unnamed_1.cameraViewProjection;
    let _e407 = (*p_16);
    origin_3 = (_e406 * vec4<f32>(_e407.x, _e407.y, _e407.z, 1f));
    let _e414 = unnamed_1.cameraViewProjection;
    let _e415 = (*l_8);
    let _e416 = reach_4;
    let _e417 = (_e415 * _e416);
    delta_1 = (_e414 * vec4<f32>(_e417.x, _e417.y, _e417.z, 0f));
    let _e423 = origin_3;
    let _e424 = delta_1;
    end = (_e423 + _e424);
    let _e427 = origin_3[3u];
    let _e428 = (_e427 <= 0f);
    phi_1786_ = _e428;
    if !(_e428) {
        let _e431 = end[3u];
        phi_1786_ = (_e431 <= 0f);
    }
    let _e434 = phi_1786_;
    if _e434 {
        return 1f;
    }
    let _e435 = origin_3;
    let _e438 = origin_3[3u];
    screen = (_e435.xy / vec2(_e438));
    let _e441 = end;
    let _e444 = end[3u];
    let _e447 = screen;
    let _e449 = size_7;
    pixels = length((((_e441.xy / vec2(_e444)) - _e447) * (_e449 * 0.5f)));
    let _e453 = pixels;
    if (_e453 <= 1f) {
        return 1f;
    }
    let _e455 = pixels;
    weight_2 = smoothstep(1f, 4f, _e455);
    let _e457 = (*dpdx_5);
    let _e458 = (*dpdy_5);
    plane_12 = cross(_e457, _e458);
    let _e460 = plane_12;
    let _e461 = plane_12;
    area_2 = dot(_e460, _e461);
    let _e463 = area_2;
    if (_e463 > 0.00000000000000000001f) {
        let _e465 = plane_12;
        let _e466 = area_2;
        local_62 = (_e465 * inverseSqrt(_e466));
    } else {
        let _e469 = (*n_21);
        local_62 = _e469;
    }
    let _e470 = local_62;
    plane_12 = _e470;
    let _e471 = plane_12;
    let _e472 = (*l_8);
    if (dot(_e471, _e472) < 0f) {
        let _e475 = plane_12;
        plane_12 = -(_e475);
    }
    let _e477 = reach_4;
    let _e479 = (*dpdx_5);
    let _e481 = (*dpdy_5);
    clearance = max((0.01f * _e477), (0.1f * min(length(_e479), length(_e481))));
    let _e486 = origin_3;
    let _e488 = unnamed_1.cameraViewProjection;
    let _e489 = plane_12;
    let _e490 = reach_4;
    let _e492 = (_e489 * (0.02f * _e490));
    start_3 = (_e486 + (_e488 * vec4<f32>(_e492.x, _e492.y, _e492.z, 0f)));
    k_5 = 1i;
    loop {
        let _e499 = k_5;
        if (_e499 <= 8i) {
            let _e501 = k_5;
            t_3 = (f32(_e501) / 8f);
            let _e504 = start_3;
            let _e505 = delta_1;
            let _e506 = t_3;
            clip_4 = (_e504 + (_e505 * _e506));
            let _e510 = clip_4[3u];
            if (_e510 <= 0f) {
                break;
            }
            let _e512 = clip_4;
            let _e515 = clip_4[3u];
            ndc_6 = (_e512.xyz / vec3(_e515));
            let _e518 = ndc_6;
            let _e522 = any((abs(_e518.xy) > vec2<f32>(1f, 1f)));
            phi_1918_ = _e522;
            if !(_e522) {
                let _e525 = ndc_6[2u];
                phi_1918_ = (_e525 < 0f);
            }
            let _e528 = phi_1918_;
            phi_1925_ = _e528;
            if !(_e528) {
                let _e531 = ndc_6[2u];
                phi_1925_ = (_e531 > 1f);
            }
            let _e534 = phi_1925_;
            if _e534 {
                break;
            }
            let _e535 = ndc_6;
            let _e540 = size_7;
            let _e542 = size_7;
            let _e549 = size_7;
            uv_11 = ((floor(clamp((((_e535.xy * 0.5f) + vec2(0.5f)) * _e540), vec2<f32>(0f, 0f), (_e542 - vec2(1f)))) + vec2(0.5f)) / _e549);
            let _e551 = uv_11;
            center_3 = ((_e551 * 2f) - vec2(1f));
            let _e556 = uv_11[1u];
            uv_11[1u] = (1f - _e556);
            let _e559 = uv_11;
            let _e560 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e559, 0f);
            d_26 = _e560.x;
            let _e562 = d_26;
            let _e564 = ndc_6[2u];
            if (_e562 <= _e564) {
                continue;
            }
            let _e566 = uv_11;
            let _e567 = size_7;
            let _e569 = gl_FragCoord_1;
            offset_14 = ((_e566 * _e567) - _e569.xy);
            let _e573 = gl_FragCoord_1[2u];
            let _e574 = (*depthSlope_2);
            let _e575 = offset_14;
            expected = (_e573 + dot(_e574, _e575));
            let _e578 = d_26;
            let _e579 = expected;
            let _e583 = gl_FragCoord_1[2u];
            let _e587 = offset_14[0u];
            let _e591 = offset_14[1u];
            if (abs((_e578 - _e579)) <= ((0.0000001f + (0.000002f * _e583)) * ((1f + abs(_e587)) + abs(_e591)))) {
                continue;
            }
            let _e597 = unnamed_1.cameraInverse;
            let _e598 = center_3;
            let _e599 = d_26;
            hit_3 = (_e597 * vec4<f32>(_e598.x, _e598.y, _e599, 1f));
            let _e605 = hit_3[3u];
            let _e606 = hit_3;
            let _e609 = (_e606.xyz / vec3(_e605));
            hit_3[0u] = _e609.x;
            hit_3[1u] = _e609.y;
            hit_3[2u] = _e609.z;
            let _e616 = hit_3;
            let _e618 = (*p_16);
            let _e620 = plane_12;
            let _e622 = clearance;
            if (dot((_e616.xyz - _e618), _e620) <= _e622) {
                continue;
            }
            let _e624 = (*p_16);
            let _e625 = plane_12;
            let _e627 = (*l_8);
            let _e628 = t_3;
            let _e631 = reach_4;
            q_16 = (_e624 + (((_e625 * 0.02f) + (_e627 * _e628)) * _e631));
            let _e635 = unnamed.camera;
            let _e637 = q_16;
            let _e640 = unnamed.camera;
            let _e642 = hit_3;
            gap_5 = (distance(_e635.xyz, _e637) - distance(_e640.xyz, _e642.xyz));
            let _e646 = gap_5;
            let _e647 = reach_4;
            let _e650 = gap_5;
            let _e651 = reach_4;
            if ((_e646 > (0.01f * _e647)) && (_e650 < _e651)) {
                let _e654 = k_5;
                let _e658 = weight_2;
                return mix(1f, (f32((_e654 - 1i)) / 8f), _e658);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e660 = k_5;
            k_5 = (_e660 + 1i);
        }
    }
    return 1f;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) cardWorld: vec3<f32>, @location(0) @interpolate(flat) instanceTint: vec3<f32>, @location(3) @interpolate(flat) turn0_: vec4<f32>, @location(4) @interpolate(flat) turn1_: vec4<f32>, @location(5) @interpolate(flat) turn2_: vec4<f32>, @location(2) swayed: vec3<f32>, @location(6) cardPoint: vec3<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> FragmentOutput {
    gl_FragCoord_1 = gl_FragCoord;
    cardWorld_1 = cardWorld;
    instanceTint_1 = instanceTint;
    turn0_1 = turn0_;
    turn1_1 = turn1_;
    turn2_1 = turn2_;
    swayed_1 = swayed;
    cardPoint_1 = cardPoint;
    cardAutumn_1 = cardAutumn;
    viewColumns_1 = viewColumns;
    viewRows_1 = viewRows;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
    let _e32 = pixel;
    let _e33 = gl_FragDepth;
    return FragmentOutput(_e32, _e33);
}
