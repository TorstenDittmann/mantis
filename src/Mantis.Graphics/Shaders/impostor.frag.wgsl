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
    liveProbes: array<vec4<f32>, 16>,
}

struct FragmentOutput {
    @builtin(frag_depth) member: f32,
    @location(0) member_1: vec4<f32>,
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
var<private> gl_FragDepth: f32 = 0f;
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

fn softEdge_u0028_() -> f32 {
    var reach: f32;
    var ndc: vec2<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var behind: vec3<f32>;
    var gap: f32;
    var local: f32;

    let _e367 = screenPosition[3u];
    reach = _e367;
    let _e368 = reach;
    if (_e368 <= 0f) {
        return 1f;
    }
    let _e370 = screenPosition;
    let _e373 = screenPosition[2u];
    ndc = (_e370.xy / vec2(_e373));
    let _e376 = ndc;
    uv = ((_e376 * 0.5f) + vec2(0.5f));
    let _e381 = uv[1u];
    uv[1u] = (1f - _e381);
    let _e384 = uv;
    let _e385 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e384, 0f);
    d = _e385.x;
    let _e387 = d;
    if (_e387 <= 0f) {
        return 1f;
    }
    let _e390 = unnamed_1.cameraInverse;
    let _e391 = ndc;
    let _e392 = d;
    hit = (_e390 * vec4<f32>(_e391.x, _e391.y, _e392, 1f));
    let _e398 = hit[3u];
    let _e399 = hit;
    let _e402 = (_e399.xyz / vec3(_e398));
    hit[0u] = _e402.x;
    hit[1u] = _e402.y;
    hit[2u] = _e402.z;
    let _e409 = hit;
    let _e411 = world;
    behind = (_e409.xyz - _e411);
    let _e413 = behind;
    let _e414 = world;
    let _e416 = unnamed.camera;
    if (dot(_e413, (_e414 - _e416.xyz)) > 0f) {
        let _e421 = behind;
        local = length(_e421);
    } else {
        local = 0f;
    }
    let _e423 = local;
    gap = _e423;
    let _e424 = reach;
    let _e425 = gap;
    return smoothstep(0f, _e424, _e425);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e359 = surfaceMode[3u];
    return i32(_e359);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e359 = (*c);
    (*c) = clamp(_e359, vec3(0f), vec3(1f));
    let _e363 = (*c);
    let _e368 = (*c);
    let _e370 = (*c);
    return select(((pow(_e363, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e368 * 12.92f), (_e370 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e359 = (*c_1);
    let _e365 = (*c_1);
    let _e368 = (*c_1);
    return select(pow(((_e359 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e365 / vec3(12.92f)), (_e368 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e361 = unnamed_1.hazeColors[1i];
    let _e363 = (*light);
    let _e366 = (*light);
    return (_e361.xyz * ((0.42f * pow(_e363, 38f)) + (0.29f * pow(_e366, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e362 = unnamed.sun;
    let _e365 = unnamed.sun;
    if (dot(_e362.xyz, _e365.xyz) > 0.00000000000000000001f) {
        let _e369 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e369, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e373 = local_1;
    away = _e373;
    let _e375 = unnamed.fog;
    let _e379 = unnamed_1.hazeColors[0i];
    let _e381 = away;
    return mix(_e375.xyz, _e379.xyz, vec3(_e381));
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

    let _e369 = unnamed.fog[3u];
    if (_e369 <= 0f) {
        let _e371 = (*c_2);
        return _e371;
    }
    let _e372 = world;
    let _e374 = unnamed.camera;
    path = (_e372 - _e374.xyz);
    let _e377 = path;
    dist = length(_e377);
    let _e379 = path;
    let _e380 = dist;
    let _e385 = unnamed.sun;
    light_2 = max(0f, dot((_e379 / vec3(max(_e380, 0.001f))), _e385.xyz));
    let _e391 = unnamed.fog[3u];
    let _e393 = dist;
    let _e398 = world[1u];
    air = (1f - exp(((-(_e391) * max(0f, (_e393 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e398 * 0.05f)), 0f, 1f))))));
    let _e407 = light_2;
    param = _e407;
    let _e408 = hazeColor_u0028_f1_u003b((&param));
    let _e409 = light_2;
    param_1 = _e409;
    let _e410 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e408 + _e410);
    let _e412 = (*c_2);
    let _e413 = airColor;
    param_2 = _e413;
    let _e414 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e415 = air;
    return mix(_e412, _e414, vec3(_e415));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e362 = unnamed_1.bakedLight[0i];
    let _e365 = (*x);
    let _e366 = (*y);
    let _e369 = textureLoad(environmentMapTexture, (vec2<i32>(_e362.xy) + vec2<i32>(_e365, _e366)), 0i);
    return _e369;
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
    var phi_5107_: bool;
    var phi_5114_: bool;

    let _e381 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e381.xyz);
    phi_5107_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e388 = unnamed_1.bakedLight[0i][2u];
        phi_5107_ = (_e388 < 0.5f);
    }
    let _e391 = phi_5107_;
    phi_5114_ = _e391;
    if !(_e391) {
        let _e394 = count[0u];
        phi_5114_ = (_e394 < 1i);
    }
    let _e397 = phi_5114_;
    if _e397 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e398 = world;
    let _e401 = unnamed_1.bakedLight[1i];
    let _e406 = unnamed_1.bakedLight[2i];
    cell = ((_e398 - _e401.xyz) / _e406.xyz);
    let _e409 = count;
    last = vec3<f32>((_e409 - vec3(1i)));
    let _e413 = cell;
    let _e415 = cell;
    let _e416 = last;
    beyond = max(-(_e413), (_e415 - _e416));
    let _e420 = beyond[0u];
    let _e422 = beyond[1u];
    let _e424 = beyond[2u];
    if (max(_e420, max(_e422, _e424)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e428 = cell;
    let _e432 = last;
    at = vec3<i32>(clamp(floor((_e428 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e432));
    let _e438 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e438) / 8i);
    let _e442 = at[2u];
    let _e444 = count[1u];
    let _e447 = at[1u];
    let _e450 = count[0u];
    let _e453 = at[0u];
    index = ((((_e442 * _e444) + _e447) * _e450) + _e453);
    let _e455 = index;
    let _e456 = columns;
    x_1 = ((_e455 - (i32(floor((f32(_e455) / f32(_e456)))) * _e456)) * 8i);
    let _e468 = unnamed_1.bakedLight[1i][3u];
    let _e470 = index;
    let _e471 = columns;
    y_1 = (i32(_e468) + ((_e470 / _e471) * 9i));
    let _e475 = x_1;
    param_3 = (_e475 + 3i);
    let _e477 = y_1;
    param_4 = _e477;
    let _e478 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e478.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e481 = (*n);
    across = vec4<f32>(1f, _e481.x, _e481.y, _e481.z);
    let _e486 = x_1;
    param_5 = _e486;
    let _e487 = y_1;
    param_6 = _e487;
    let _e488 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e489 = across;
    let _e491 = x_1;
    param_7 = (_e491 + 1i);
    let _e493 = y_1;
    param_8 = _e493;
    let _e494 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e495 = across;
    let _e497 = x_1;
    param_9 = (_e497 + 2i);
    let _e499 = y_1;
    param_10 = _e499;
    let _e500 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e501 = across;
    light_3 = vec3<f32>(dot(_e488, _e489), dot(_e494, _e495), dot(_e500, _e501));
    let _e504 = light_3;
    let _e508 = unnamed_1.skyLight[1i];
    let _e513 = unnamed.sun[3u];
    param_11 = ((max(_e504, vec3<f32>(0f, 0f, 0f)) * _e508.xyz) * _e513);
    let _e515 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e515;
}

fn debugDraw_u0028_() -> i32 {
    let _e359 = surfaceMode[2u];
    return i32(_e359);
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
    let _e373 = (*view);
    if (_e373 == 1i) {
        let _e375 = (*base);
        param_12 = _e375;
        let _e376 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e376;
    } else {
        let _e377 = (*view);
        if (_e377 == 2i) {
            let _e379 = (*n_1);
            c_3 = clamp(((_e379 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e386 = (*view);
            if (_e386 == 3i) {
                let _e388 = (*roughness);
                c_3 = vec3(_e388);
            } else {
                let _e390 = (*view);
                if (_e390 == 4i) {
                    let _e392 = world;
                    let _e394 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e392, _e394.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e403 = (*view);
                    if (_e403 == 5i) {
                        let _e405 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e405 + 1i)) * 10368889u) & 16777215u);
                        let _e410 = id;
                        let _e414 = id;
                        let _e419 = id;
                        c_3 = (vec3<f32>(f32((_e410 >> u32(16i))), f32(((_e414 >> u32(8i)) & 255u)), f32((_e419 & 255u))) / vec3(255f));
                    } else {
                        let _e425 = (*view);
                        if (_e425 == 6i) {
                            let _e427 = (*direct);
                            param_13 = _e427;
                            let _e428 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e428;
                        } else {
                            let _e429 = (*view);
                            if (_e429 == 7i) {
                                let _e431 = (*indirect);
                                param_14 = _e431;
                                let _e432 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e432;
                            } else {
                                let _e433 = (*view);
                                if (_e433 == 8i) {
                                    let _e435 = (*reflection);
                                    param_15 = _e435;
                                    let _e436 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e436;
                                } else {
                                    let _e437 = (*view);
                                    if (_e437 == 9i) {
                                        let _e439 = (*shadow);
                                        c_3 = vec3(_e439);
                                    } else {
                                        let _e441 = (*view);
                                        if (_e441 == 12i) {
                                            let _e443 = (*n_1);
                                            param_16 = _e443;
                                            let _e444 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e444;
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
    let _e445 = c_3;
    return vec4<f32>(_e445.x, _e445.y, _e445.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e364 = unnamed_1.rainMap[2i][1u];
    side = i32(_e364);
    let _e366 = side;
    let _e368 = (*at_1);
    (*at_1) = (_e368 & vec2((_e366 - 1i)));
    let _e371 = (*layer);
    let _e372 = side;
    let _e378 = (*at_1)[0u];
    let _e383 = (*at_1)[1u];
    let _e385 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e371 * (_e372 >> u32(2i)))) + (_e378 >> u32(2i))), _e383), 0i);
    let _e387 = (*at_1)[0u];
    let _e388 = (_e387 & 3i);
    return select(select(select(_e385[0i], _e385[1i], (1i == _e388)), _e385[2i], (2i == _e388)), _e385[3i], (3i == _e388));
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
    var phi_3312_: bool;

    let _e379 = (*layer_1);
    if (_e379 == 0i) {
        let _e384 = unnamed_1.rainMap[2i][2u];
        local_2 = _e384;
    } else {
        let _e388 = unnamed_1.rainMap[2i][3u];
        local_2 = _e388;
    }
    let _e389 = local_2;
    if (_e389 < 0.5f) {
        return 0f;
    }
    let _e391 = (*layer_1);
    let _e394 = unnamed_1.rainMap[_e391];
    window = _e394;
    let _e395 = (*p);
    let _e397 = window;
    let _e400 = (*p)[1u];
    let _e406 = unnamed_1.rainMap[2i][0u];
    let _e409 = (*n_2);
    at_2 = ((((_e395.xz + (_e397.zw * _e400)) / vec2(_e406)) + (_e409.xz * 1.5f)) - vec2(0.5f));
    let _e416 = (*p)[1u];
    let _e420 = unnamed_1.rainMap[2i][0u];
    let _e423 = (*n_2)[1u];
    height = (_e416 + ((1.5f * _e420) * _e423));
    let _e426 = at_2;
    first = floor(_e426);
    let _e428 = first;
    let _e429 = window;
    inside = (_e428 - _e429.xy);
    let _e432 = inside;
    let _e434 = any((_e432 < vec2<f32>(0f, 0f)));
    phi_3312_ = _e434;
    if !(_e434) {
        let _e436 = inside;
        let _e440 = unnamed_1.rainMap[2i][1u];
        phi_3312_ = any((_e436 >= vec2((_e440 - 1f))));
    }
    let _e446 = phi_3312_;
    if _e446 {
        return 0f;
    }
    let _e447 = first;
    texel = vec2<i32>(_e447);
    let _e449 = at_2;
    let _e450 = first;
    f = (_e449 - _e450);
    let _e452 = texel;
    param_17 = _e452;
    let _e453 = (*layer_1);
    param_18 = _e453;
    let _e454 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e455 = texel;
    param_19 = (_e455 + vec2<i32>(1i, 0i));
    let _e457 = (*layer_1);
    param_20 = _e457;
    let _e458 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e459 = texel;
    param_21 = (_e459 + vec2<i32>(0i, 1i));
    let _e461 = (*layer_1);
    param_22 = _e461;
    let _e462 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e463 = texel;
    param_23 = (_e463 + vec2<i32>(1i, 1i));
    let _e465 = (*layer_1);
    param_24 = _e465;
    let _e466 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e454, _e458, _e462, _e466);
    let _e468 = above;
    let _e469 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e468 > vec4(_e469)));
    let _e474 = covered[0u];
    let _e476 = covered[1u];
    let _e478 = f[0u];
    let _e481 = covered[2u];
    let _e483 = covered[3u];
    let _e485 = f[0u];
    let _e488 = f[1u];
    return mix(mix(_e474, _e476, _e478), mix(_e481, _e483, _e485), _e488);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e362 = (*v);
    let _e363 = (*v);
    length2_ = dot(_e362, _e363);
    let _e365 = length2_;
    if (_e365 > 0.00000000000000000001f) {
        let _e367 = (*v);
        let _e368 = length2_;
        local_3 = (_e367 * inverseSqrt(_e368));
    } else {
        let _e371 = (*fallback);
        local_3 = _e371;
    }
    let _e372 = local_3;
    return _e372;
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

    let _e372 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e372);
    let _e376 = unnamed_1.weatherData[2i];
    let _e381 = unnamed_1.weatherData[3i][3u];
    slant = (_e376.xy / vec2(max(_e381, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e385 = i;
        if (_e385 < 8i) {
            let _e387 = i;
            let _e388 = count_1;
            if (_e387 >= _e388) {
                break;
            }
            let _e390 = i;
            let _e395 = unnamed_1.weatherData[(4i + (2i * _e390))];
            lo = _e395.xyz;
            let _e397 = i;
            let _e402 = unnamed_1.weatherData[(5i + (2i * _e397))];
            hi = _e402.xyz;
            let _e405 = lo[1u];
            let _e407 = (*p_1)[1u];
            h = (_e405 - _e407);
            let _e409 = h;
            if (_e409 < 0f) {
                continue;
            }
            let _e411 = (*p_1);
            let _e413 = slant;
            let _e414 = h;
            q = (_e411.xz - (_e413 * _e414));
            let _e418 = q[0u];
            let _e420 = lo[0u];
            let _e423 = hi[0u];
            let _e425 = q[0u];
            let _e429 = q[1u];
            let _e431 = lo[2u];
            let _e434 = hi[2u];
            let _e436 = q[1u];
            inside_1 = min(min((_e418 - _e420), (_e423 - _e425)), min((_e429 - _e431), (_e434 - _e436)));
            let _e440 = h;
            edge = (0.08f + (0.03f * _e440));
            let _e443 = cover;
            let _e444 = edge;
            let _e446 = edge;
            let _e447 = inside_1;
            cover = max(_e443, smoothstep(-(_e444), _e446, _e447));
            continue;
        } else {
            break;
        }
        continuing {
            let _e450 = i;
            i = (_e450 + 1i);
        }
    }
    let _e452 = cover;
    return _e452;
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

    let _e374 = unnamed_1.weatherData[1i][2u];
    flash = _e374;
    let _e375 = flash;
    if (NO_WEATHER || (_e375 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e378 = world;
    param_25 = _e378;
    let _e379 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e380 = surfaceNormal;
    param_26 = _e380;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e381 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e382 = world;
    param_28 = _e382;
    param_29 = _e381;
    param_30 = 0i;
    let _e383 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e379, _e383);
    let _e385 = cover_1;
    open = (1f - (0.75f * _e385));
    let _e388 = flash;
    let _e389 = open;
    let _e393 = unnamed_1.weatherData[3i];
    let _e396 = (*base_1);
    let _e398 = (*metallic);
    let _e401 = (*ao);
    let _e404 = (*n_3)[1u];
    return (((((_e393.xyz * (_e388 * _e389)) * _e396) * (1f - _e398)) * _e401) * (0.35f + (0.65f * max(_e404, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e360 = (*uv_1);
    let _e361 = (*pitch);
    let _e366 = (*pitch);
    return ((vec2(1f) + (_e360 * (_e361 - 2f))) / vec2(_e366));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4166_: bool;

    let _e360 = (*ray);
    a = abs(_e360);
    let _e363 = a[0u];
    let _e365 = a[1u];
    let _e366 = (_e363 >= _e365);
    phi_4166_ = _e366;
    if _e366 {
        let _e368 = a[0u];
        let _e370 = a[2u];
        phi_4166_ = (_e368 >= _e370);
    }
    let _e373 = phi_4166_;
    if _e373 {
        let _e375 = (*ray)[0u];
        return select(1i, 0i, (_e375 >= 0f));
    }
    let _e379 = a[1u];
    let _e381 = a[2u];
    if (_e379 >= _e381) {
        let _e384 = (*ray)[1u];
        return select(3i, 2i, (_e384 >= 0f));
    }
    let _e388 = (*ray)[2u];
    return select(5i, 4i, (_e388 >= 0f));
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

    let _e368 = (*d_1);
    param_31 = _e368;
    let _e369 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e369;
    let _e370 = face;
    if (_e370 < 2i) {
        let _e372 = face;
        if (_e372 == 0i) {
            let _e375 = (*d_1)[2u];
            local_4 = -(_e375);
        } else {
            let _e378 = (*d_1)[2u];
            local_4 = _e378;
        }
        let _e379 = local_4;
        let _e381 = (*d_1)[1u];
        let _e385 = (*d_1)[0u];
        st = (vec2<f32>(_e379, -(_e381)) / vec2(abs(_e385)));
    } else {
        let _e389 = face;
        if (_e389 < 4i) {
            let _e392 = (*d_1)[0u];
            let _e393 = face;
            if (_e393 == 2i) {
                let _e396 = (*d_1)[2u];
                local_5 = _e396;
            } else {
                let _e398 = (*d_1)[2u];
                local_5 = -(_e398);
            }
            let _e400 = local_5;
            let _e403 = (*d_1)[1u];
            st = (vec2<f32>(_e392, _e400) / vec2(abs(_e403)));
        } else {
            let _e407 = face;
            if (_e407 == 4i) {
                let _e410 = (*d_1)[0u];
                local_6 = _e410;
            } else {
                let _e412 = (*d_1)[0u];
                local_6 = -(_e412);
            }
            let _e414 = local_6;
            let _e416 = (*d_1)[1u];
            let _e420 = (*d_1)[2u];
            st = (vec2<f32>(_e414, -(_e416)) / vec2(abs(_e420)));
        }
    }
    let _e424 = face;
    let _e427 = st;
    param_32 = ((_e427 * 0.5f) + vec2(0.5f));
    let _e431 = (*pitch_1);
    param_33 = _e431;
    let _e432 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e424), 0f) + _e432);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e368 = (*area)[2u];
    side_1 = _e368;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e369 = i_1;
        let _e370 = (*level);
        if (_e369 < _e370) {
            let _e372 = side_1;
            let _e374 = firstRow;
            firstRow = (_e374 + (_e372 + 2f));
            let _e376 = side_1;
            side_1 = max((0.5f * _e376), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e379 = i_1;
            i_1 = (_e379 + 1i);
        }
    }
    let _e381 = side_1;
    let _e383 = (*d_2);
    param_34 = _e383;
    param_35 = (_e381 + 2f);
    let _e384 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e385 = side_1;
    at_3 = (_e384 * (_e385 + 2f));
    let _e388 = (*area);
    let _e391 = at_3[0u];
    let _e393 = at_3[1u];
    let _e394 = firstRow;
    let _e398 = textureDimensions(environmentMapTexture, 0i);
    let _e402 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e388.xy + vec2<f32>(_e391, (_e393 + _e394))) / vec2<f32>(vec2<i32>(_e398))), 0f);
    return _e402;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e365 = (*area_1)[2u];
    let _e366 = (*level_1);
    side_2 = (_e365 * exp2(-(f32(_e366))));
    let _e372 = (*area_1)[2u];
    let _e373 = side_2;
    let _e375 = (*level_1);
    firstRow_1 = (2f * ((_e372 - _e373) + f32(_e375)));
    let _e379 = (*spot);
    let _e386 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e379) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e386) + vec2(1f));
    let _e390 = (*area_1);
    let _e393 = at_4[0u];
    let _e395 = at_4[1u];
    let _e396 = firstRow_1;
    let _e400 = textureDimensions(environmentMapTexture, 0i);
    let _e404 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e390.xy + vec2<f32>(_e393, (_e395 + _e396))) / vec2<f32>(vec2<i32>(_e400))), 0f);
    return _e404;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_2: i32;
    var i_2: i32;
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var area_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var w: f32;
    var local_7: f32;
    var eyeDepth: f32;
    var eyeDistance: f32;
    var rayRun: f32;
    var spot_1: vec2<f32>;
    var k: i32;
    var param_36: vec4<f32>;
    var param_37: vec2<f32>;
    var param_38: i32;
    var seenAt: vec4<f32>;
    var spread: f32;
    var level_2: f32;
    var local_8: f32;
    var light_4: vec3<f32>;
    var param_39: vec4<f32>;
    var param_40: vec2<f32>;
    var param_41: i32;
    var param_42: vec4<f32>;
    var param_43: vec2<f32>;
    var param_44: i32;
    var from_: vec3<f32>;
    var start: vec3<f32>;
    var away_1: f32;
    var side_3: vec3<f32>;
    var across_1: vec3<f32>;
    var rayBend: f32;
    var rayArc: f32;
    var open_1: bool;
    var param_45: vec4<f32>;
    var param_46: vec3<f32>;
    var param_47: i32;
    var rayHidden: bool;
    var last_1: f32;
    var hit_1: f32;
    var texel_1: f32;
    var edge_1: f32;
    var gap_1: f32;
    var edgeFar: f32;
    var rayRun_1: f32;
    var at_5: vec3<f32>;
    var angle: f32;
    var stride: f32;
    var k_1: i32;
    var d_3: vec3<f32>;
    var rayFar: f32;
    var reach_1: f32;
    var param_48: vec4<f32>;
    var param_49: vec3<f32>;
    var param_50: i32;
    var local_9: f32;
    var lo_1: f32;
    var hi_1: f32;
    var b: i32;
    var mid: f32;
    var param_51: vec4<f32>;
    var param_52: vec3<f32>;
    var param_53: i32;
    var beyond_1: f32;
    var param_54: vec4<f32>;
    var param_55: vec3<f32>;
    var param_56: i32;
    var before: f32;
    var param_57: vec4<f32>;
    var param_58: vec3<f32>;
    var param_59: i32;
    var jump: bool;
    var further: f32;
    var param_60: vec4<f32>;
    var param_61: vec3<f32>;
    var param_62: i32;
    var earlier: f32;
    var param_63: vec4<f32>;
    var param_64: vec3<f32>;
    var param_65: i32;
    var coneWidth: f32;
    var local_10: f32;
    var param_66: vec4<f32>;
    var param_67: vec3<f32>;
    var param_68: i32;
    var level_3: f32;
    var light_5: vec3<f32>;
    var param_69: vec4<f32>;
    var param_70: vec3<f32>;
    var param_71: i32;
    var param_72: vec4<f32>;
    var param_73: vec3<f32>;
    var param_74: i32;
    var phi_7709_: bool;
    var phi_8258_: bool;
    var phi_8362_: bool;
    var phi_8393_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e457 = liveSum;
        return _e457;
    }
    let _e461 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e461);
    i_2 = 0i;
    loop {
        let _e463 = i_2;
        if (_e463 < 4i) {
            let _e465 = i_2;
            let _e466 = count_2;
            let _e467 = (_e465 >= _e466);
            phi_7709_ = _e467;
            if !(_e467) {
                let _e470 = liveSum[3u];
                phi_7709_ = (_e470 >= 1f);
            }
            let _e473 = phi_7709_;
            if _e473 {
                break;
            }
            let _e474 = i_2;
            let _e479 = unnamed_1.liveProbes[(1i + (3i * _e474))];
            shape = _e479;
            let _e480 = i_2;
            let _e485 = unnamed_1.liveProbes[(2i + (3i * _e480))];
            size = _e485;
            let _e486 = i_2;
            let _e491 = unnamed_1.liveProbes[(3i + (3i * _e486))];
            area_2 = _e491;
            let _e492 = size;
            let _e494 = world;
            let _e495 = shape;
            inside_2 = (_e492.xyz - abs((_e494 - _e495.xyz)));
            let _e501 = inside_2[0u];
            let _e503 = inside_2[2u];
            margin = min(_e501, _e503);
            let _e506 = area_2[3u];
            if (_e506 < 0.5f) {
                let _e508 = margin;
                let _e510 = inside_2[1u];
                margin = min(_e508, _e510);
            }
            let _e512 = margin;
            let _e514 = inside_2[1u];
            if (min(_e512, _e514) <= 0f) {
                continue;
            }
            let _e518 = shape[3u];
            if (_e518 > 0f) {
                let _e520 = margin;
                let _e522 = shape[3u];
                local_7 = min((_e520 / _e522), 1f);
            } else {
                local_7 = 1f;
            }
            let _e525 = local_7;
            let _e527 = liveSum[3u];
            w = min(_e525, (1f - _e527));
            let _e531 = area_2[3u];
            if (_e531 > 0.5f) {
                let _e534 = (*n_4)[1u];
                let _e536 = w;
                w = (_e536 * smoothstep(0.9f, 0.97f, _e534));
                let _e538 = w;
                if (_e538 <= 0f) {
                    continue;
                }
                let _e542 = unnamed_1.liveProbes[15i];
                let _e543 = world;
                eyeDepth = dot(_e542, vec4<f32>(_e543.x, _e543.y, _e543.z, 1f));
                let _e550 = unnamed.camera;
                let _e552 = world;
                eyeDistance = distance(_e550.xyz, _e552);
                rayRun = 0f;
                let _e556 = unnamed_1.liveProbes[13i];
                let _e557 = world;
                let _e565 = unnamed_1.liveProbes[14i];
                let _e566 = world;
                let _e573 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e556, vec4<f32>(_e557.x, _e557.y, _e557.z, 1f)), dot(_e565, vec4<f32>(_e566.x, _e566.y, _e566.z, 1f))) / vec2(_e573));
                k = 0i;
                loop {
                    let _e576 = k;
                    if (_e576 < 2i) {
                        let _e578 = eyeDistance;
                        let _e579 = area_2;
                        param_36 = _e579;
                        let _e580 = spot_1;
                        param_37 = _e580;
                        param_38 = 0i;
                        let _e581 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
                        let _e583 = eyeDepth;
                        rayRun = clamp((_e578 * ((1f / max((_e581.w * _e583), 0.0001f)) - 1f)), 0f, 500f);
                        let _e590 = world;
                        let _e591 = rayRun;
                        let _e592 = (*r);
                        let _e594 = (_e590 + (_e592 * _e591));
                        seenAt = vec4<f32>(_e594.x, _e594.y, _e594.z, 1f);
                        let _e600 = world[1u];
                        let _e603 = seenAt[1u];
                        seenAt[1u] = ((2f * _e600) - _e603);
                        let _e608 = unnamed_1.liveProbes[13i];
                        let _e609 = seenAt;
                        let _e613 = unnamed_1.liveProbes[14i];
                        let _e614 = seenAt;
                        let _e619 = unnamed_1.liveProbes[15i];
                        let _e620 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e608, _e609), dot(_e613, _e614)) / vec2(max(dot(_e619, _e620), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e625 = k;
                        k = (_e625 + 1i);
                    }
                }
                let _e628 = area_2[2u];
                let _e630 = (*roughness_1);
                let _e631 = (*roughness_1);
                let _e636 = rayRun;
                let _e638 = eyeDistance;
                let _e639 = rayRun;
                let _e644 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e628) * max(((_e630 * _e631) - 0.002025f), 0f)) * _e636) / (_e638 + _e639)) * length(_e644.xyz)) / 1.8f);
                let _e649 = spread;
                if (_e649 < 1f) {
                    let _e651 = spread;
                    let _e652 = spread;
                    local_8 = (_e651 * _e652);
                } else {
                    let _e654 = spread;
                    let _e658 = area_2[2u];
                    local_8 = min((1f + log2(_e654)), (log2(_e658) - 3f));
                }
                let _e662 = local_8;
                level_2 = _e662;
                let _e663 = level_2;
                if (_e663 > 1f) {
                    let _e665 = level_2;
                    let _e667 = level_2;
                    level_2 = (floor(_e665) + ((exp2((2f * fract(_e667))) - 1f) / 3f));
                }
                let _e674 = level_2;
                let _e677 = area_2;
                param_39 = _e677;
                let _e678 = spot_1;
                param_40 = _e678;
                param_41 = i32(floor(_e674));
                let _e679 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                let _e681 = level_2;
                let _e684 = area_2;
                param_42 = _e684;
                let _e685 = spot_1;
                param_43 = _e685;
                param_44 = i32(ceil(_e681));
                let _e686 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                let _e688 = level_2;
                light_4 = mix(_e679.xyz, _e686.xyz, vec3(fract(_e688)));
                let _e692 = light_4;
                let _e694 = size[3u];
                let _e695 = (_e692 * _e694);
                let _e700 = w;
                let _e702 = liveSum;
                liveSum = (_e702 + (vec4<f32>(_e695.x, _e695.y, _e695.z, 1f) * _e700));
                let _e704 = w;
                let _e705 = mirrorShare;
                mirrorShare = (_e705 + _e704);
                continue;
            }
            let _e707 = world;
            let _e708 = shape;
            from_ = (_e707 - _e708.xyz);
            let _e711 = from_;
            let _e712 = (*n_4);
            let _e713 = from_;
            start = (_e711 + (_e712 * (0.02f + (0.01f * length(_e713)))));
            let _e719 = start;
            away_1 = length(_e719);
            let _e721 = start;
            let _e722 = away_1;
            side_3 = (_e721 / vec3(_e722));
            let _e725 = (*r);
            let _e726 = (*r);
            let _e727 = side_3;
            let _e729 = side_3;
            across_1 = (_e725 - (_e729 * dot(_e726, _e727)));
            let _e732 = across_1;
            rayBend = length(_e732);
            let _e734 = rayBend;
            let _e735 = (*r);
            let _e736 = side_3;
            rayArc = atan2(_e734, dot(_e735, _e736));
            let _e739 = rayBend;
            let _e741 = across_1;
            across_1 = (_e741 / vec3(max(_e739, 0.0001f)));
            let _e744 = away_1;
            let _e745 = area_2;
            param_45 = _e745;
            let _e746 = side_3;
            param_46 = _e746;
            param_47 = 0i;
            let _e747 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
            open_1 = ((_e744 * _e747.w) < 1.04f);
            let _e751 = open_1;
            rayHidden = !(_e751);
            last_1 = 0f;
            hit_1 = -1f;
            let _e754 = area_2[2u];
            texel_1 = (3f / _e754);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e756 = (*r);
            at_5 = _e756;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e757 = k_1;
                if (_e757 < 56i) {
                    let _e759 = last_1;
                    let _e760 = rayArc;
                    if (_e759 >= _e760) {
                        break;
                    }
                    let _e762 = last_1;
                    let _e763 = stride;
                    let _e764 = rayArc;
                    let _e765 = last_1;
                    let _e767 = k_1;
                    let _e773 = rayArc;
                    angle = min((_e762 + max(_e763, ((_e764 - _e765) / f32((56i - _e767))))), _e773);
                    let _e775 = angle;
                    let _e777 = side_3;
                    let _e779 = angle;
                    let _e781 = across_1;
                    d_3 = ((_e777 * cos(_e775)) + (_e781 * sin(_e779)));
                    let _e784 = away_1;
                    let _e785 = rayBend;
                    let _e787 = rayArc;
                    let _e788 = angle;
                    rayFar = ((_e784 * _e785) / max(sin((_e787 - _e788)), 0.00001f));
                    let _e793 = rayFar;
                    let _e794 = area_2;
                    param_48 = _e794;
                    let _e795 = d_3;
                    param_49 = _e795;
                    param_50 = 0i;
                    let _e796 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                    reach_1 = (_e793 * _e796.w);
                    let _e799 = reach_1;
                    if (_e799 > 1.02f) {
                        local_9 = 0.036f;
                    } else {
                        let _e801 = reach_1;
                        local_9 = clamp((0.36f * (1f - _e801)), 0.0125f, 0.0714f);
                    }
                    let _e805 = local_9;
                    stride = _e805;
                    let _e806 = reach_1;
                    if (_e806 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e808 = d_3;
                        at_5 = _e808;
                    } else {
                        let _e809 = open_1;
                        if _e809 {
                            let _e810 = last_1;
                            lo_1 = _e810;
                            let _e811 = angle;
                            hi_1 = _e811;
                            b = 0i;
                            loop {
                                let _e812 = b;
                                if (_e812 < 5i) {
                                    let _e814 = lo_1;
                                    let _e815 = hi_1;
                                    mid = (0.5f * (_e814 + _e815));
                                    let _e818 = mid;
                                    let _e820 = side_3;
                                    let _e822 = mid;
                                    let _e824 = across_1;
                                    d_3 = ((_e820 * cos(_e818)) + (_e824 * sin(_e822)));
                                    let _e827 = away_1;
                                    let _e828 = rayBend;
                                    let _e830 = area_2;
                                    param_51 = _e830;
                                    let _e831 = d_3;
                                    param_52 = _e831;
                                    param_53 = 0i;
                                    let _e832 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                                    let _e835 = rayArc;
                                    let _e836 = mid;
                                    if (((_e827 * _e828) * _e832.w) > sin((_e835 - _e836))) {
                                        let _e840 = mid;
                                        hi_1 = _e840;
                                    } else {
                                        let _e841 = mid;
                                        lo_1 = _e841;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e842 = b;
                                    b = (_e842 + 1i);
                                }
                            }
                            let _e844 = hi_1;
                            let _e845 = texel_1;
                            let _e848 = side_3;
                            let _e850 = hi_1;
                            let _e851 = texel_1;
                            let _e854 = across_1;
                            let _e857 = area_2;
                            param_54 = _e857;
                            param_55 = ((_e848 * cos((_e844 + _e845))) + (_e854 * sin((_e850 + _e851))));
                            param_56 = 0i;
                            let _e858 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
                            beyond_1 = _e858.w;
                            let _e860 = away_1;
                            let _e861 = hi_1;
                            let _e864 = rayArc;
                            let _e865 = hi_1;
                            rayRun_1 = ((_e860 * sin(_e861)) / max(sin((_e864 - _e865)), 0.00001f));
                            let _e870 = hi_1;
                            let _e871 = texel_1;
                            let _e874 = side_3;
                            let _e876 = hi_1;
                            let _e877 = texel_1;
                            let _e880 = across_1;
                            at_5 = ((_e874 * cos((_e870 - _e871))) + (_e880 * sin((_e876 - _e877))));
                            let _e883 = area_2;
                            param_57 = _e883;
                            let _e884 = at_5;
                            param_58 = _e884;
                            param_59 = 0i;
                            let _e885 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
                            before = _e885.w;
                            let _e887 = before;
                            let _e888 = beyond_1;
                            jump = (_e887 <= (0.85f * _e888));
                            let _e891 = jump;
                            let _e892 = !(_e891);
                            phi_8258_ = _e892;
                            if _e892 {
                                let _e893 = before;
                                let _e894 = beyond_1;
                                phi_8258_ = (_e893 < (0.97f * _e894));
                            }
                            let _e898 = phi_8258_;
                            if _e898 {
                                let _e899 = hi_1;
                                let _e900 = texel_1;
                                let _e904 = side_3;
                                let _e906 = hi_1;
                                let _e907 = texel_1;
                                let _e911 = across_1;
                                let _e914 = area_2;
                                param_60 = _e914;
                                param_61 = ((_e904 * cos((_e899 + (2f * _e900)))) + (_e911 * sin((_e906 + (2f * _e907)))));
                                param_62 = 0i;
                                let _e915 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
                                further = _e915.w;
                                let _e917 = hi_1;
                                let _e918 = texel_1;
                                let _e922 = side_3;
                                let _e924 = hi_1;
                                let _e925 = texel_1;
                                let _e929 = across_1;
                                let _e932 = area_2;
                                param_63 = _e932;
                                param_64 = ((_e922 * cos((_e917 - (2f * _e918)))) + (_e929 * sin((_e924 - (2f * _e925)))));
                                param_65 = 0i;
                                let _e933 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_63), (&param_64), (&param_65));
                                earlier = _e933.w;
                                let _e935 = beyond_1;
                                let _e936 = before;
                                let _e938 = further;
                                let _e939 = beyond_1;
                                let _e942 = before;
                                let _e943 = earlier;
                                jump = ((_e935 - _e936) > (3f * max(abs((_e938 - _e939)), abs((_e942 - _e943)))));
                            }
                            let _e949 = jump;
                            if !(_e949) {
                                let _e951 = hi_1;
                                let _e953 = side_3;
                                let _e955 = hi_1;
                                let _e957 = across_1;
                                at_5 = ((_e953 * cos(_e951)) + (_e957 * sin(_e955)));
                                let _e960 = rayRun_1;
                                hit_1 = _e960;
                                break;
                            }
                            open_1 = false;
                            let _e961 = hi_1;
                            edge_1 = _e961;
                            let _e962 = beyond_1;
                            edgeFar = (1f / max(_e962, 0.0001f));
                            let _e965 = away_1;
                            let _e966 = rayBend;
                            let _e968 = rayArc;
                            let _e969 = hi_1;
                            let _e974 = edgeFar;
                            gap_1 = (((_e965 * _e966) / max(sin((_e968 - _e969)), 0.00001f)) - _e974);
                        }
                    }
                    let _e976 = open_1;
                    let _e977 = !(_e976);
                    phi_8362_ = _e977;
                    if _e977 {
                        let _e978 = gap_1;
                        let _e979 = angle;
                        let _e980 = edge_1;
                        let _e983 = edgeFar;
                        phi_8362_ = (_e978 < min(((0.7f * (_e979 - _e980)) * _e983), 1f));
                    }
                    let _e988 = phi_8362_;
                    if _e988 {
                        let _e989 = edge_1;
                        let _e990 = texel_1;
                        let _e993 = side_3;
                        let _e995 = edge_1;
                        let _e996 = texel_1;
                        let _e999 = across_1;
                        at_5 = ((_e993 * cos((_e989 + _e990))) + (_e999 * sin((_e995 + _e996))));
                        let _e1002 = rayRun_1;
                        hit_1 = _e1002;
                        break;
                    }
                    let _e1003 = angle;
                    last_1 = _e1003;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1004 = k_1;
                    k_1 = (_e1004 + 1i);
                }
            }
            let _e1006 = rayHidden;
            phi_8393_ = _e1006;
            if !(_e1006) {
                let _e1008 = open_1;
                let _e1010 = hit_1;
                phi_8393_ = (!(_e1008) && (_e1010 < 0f));
            }
            let _e1014 = phi_8393_;
            if _e1014 {
                let _e1015 = (*roughness_1);
                local_10 = max(_e1015, 0.5f);
            } else {
                let _e1017 = (*roughness_1);
                local_10 = _e1017;
            }
            let _e1018 = local_10;
            coneWidth = _e1018;
            let _e1019 = hit_1;
            if (_e1019 >= 0f) {
                let _e1021 = (*roughness_1);
                let _e1022 = hit_1;
                let _e1023 = area_2;
                param_66 = _e1023;
                let _e1024 = at_5;
                param_67 = _e1024;
                param_68 = 0i;
                let _e1025 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_66), (&param_67), (&param_68));
                coneWidth = min((_e1021 * sqrt(min((_e1022 * _e1025.w), 4f))), 1f);
            }
            let _e1032 = coneWidth;
            level_3 = (5f * _e1032);
            let _e1034 = level_3;
            let _e1037 = area_2;
            param_69 = _e1037;
            let _e1038 = at_5;
            param_70 = _e1038;
            param_71 = i32(floor(_e1034));
            let _e1039 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_69), (&param_70), (&param_71));
            let _e1041 = level_3;
            let _e1044 = area_2;
            param_72 = _e1044;
            let _e1045 = at_5;
            param_73 = _e1045;
            param_74 = i32(ceil(_e1041));
            let _e1046 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_72), (&param_73), (&param_74));
            let _e1048 = level_3;
            light_5 = mix(_e1039.xyz, _e1046.xyz, vec3(fract(_e1048)));
            let _e1052 = light_5;
            let _e1054 = size[3u];
            let _e1055 = (_e1052 * _e1054);
            let _e1060 = w;
            let _e1062 = liveSum;
            liveSum = (_e1062 + (vec4<f32>(_e1055.x, _e1055.y, _e1055.z, 1f) * _e1060));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1064 = i_2;
            i_2 = (_e1064 + 1i);
        }
    }
    let _e1066 = liveSum;
    return _e1066;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_75: vec3<f32>;
    var param_76: f32;

    let _e367 = unnamed_1.localLights[0i][2u];
    c_4 = _e367;
    let _e371 = unnamed_1.localLights[0i][3u];
    s = _e371;
    let _e372 = c_4;
    let _e374 = (*direction)[0u];
    let _e376 = s;
    let _e378 = (*direction)[2u];
    let _e382 = (*direction)[1u];
    let _e383 = s;
    let _e385 = (*direction)[0u];
    let _e387 = c_4;
    let _e389 = (*direction)[2u];
    param_75 = vec3<f32>(((_e372 * _e374) - (_e376 * _e378)), _e382, ((_e383 * _e385) + (_e387 * _e389)));
    let _e393 = (*pitch_2);
    param_76 = _e393;
    let _e394 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_75), (&param_76));
    return _e394;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e361 = (*face_1);
    let _e362 = (*layer_2);
    let _e367 = (*grid);
    let _e369 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e361 + vec2<f32>(0f, (6f + (8f * _e362)))) / _e367), 0f);
    return _e369.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e365 = (*roughness_2);
    row = (_e365 * 5f);
    let _e367 = (*face_2);
    let _e368 = row;
    let _e370 = (*layer_3);
    lo_2 = (_e367 + vec2<f32>(0f, (floor(_e368) + (8f * _e370))));
    let _e375 = (*face_2);
    let _e376 = row;
    let _e378 = (*layer_3);
    hi_2 = (_e375 + vec2<f32>(0f, (ceil(_e376) + (8f * _e378))));
    let _e383 = lo_2;
    let _e384 = (*grid_1);
    let _e386 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e383 / _e384), 0f);
    let _e388 = hi_2;
    let _e389 = (*grid_1);
    let _e391 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e388 / _e389), 0f);
    let _e393 = row;
    return mix(_e386.xyz, _e391.xyz, vec3(fract(_e393)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e368 = (*i_3);
    let _e373 = unnamed_1.reflectionData[(4i + (2i * _e368))];
    center = _e373.xyz;
    let _e375 = (*i_3);
    let _e380 = unnamed_1.reflectionData[(5i + (2i * _e375))];
    extents = _e380.xyz;
    let _e382 = center;
    let _e383 = extents;
    let _e385 = (*p_2);
    low = ((_e382 - _e383) - _e385);
    let _e387 = center;
    let _e388 = extents;
    let _e390 = (*p_2);
    high = ((_e387 + _e388) - _e390);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e392 = axis;
        if (_e392 < 3i) {
            let _e394 = axis;
            let _e396 = (*r_1)[_e394];
            if (abs(_e396) >= 0.000001f) {
                let _e399 = t;
                let _e400 = axis;
                let _e402 = low[_e400];
                let _e403 = axis;
                let _e405 = (*r_1)[_e403];
                let _e407 = axis;
                let _e409 = high[_e407];
                let _e410 = axis;
                let _e412 = (*r_1)[_e410];
                t = min(_e399, max((_e402 / _e405), (_e409 / _e412)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e416 = axis;
            axis = (_e416 + 1i);
        }
    }
    let _e418 = t;
    if (_e418 < 100000000000000000000000000000f) {
        let _e420 = (*p_2);
        let _e421 = (*r_1);
        let _e422 = t;
        let _e426 = center;
        local_11 = ((_e420 + (_e421 * max(_e422, 0f))) - _e426);
    } else {
        let _e428 = (*r_1);
        local_11 = _e428;
    }
    let _e429 = local_11;
    return _e429;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_12: f32;

    let _e365 = (*i_4);
    let _e370 = unnamed_1.reflectionData[(4i + (2i * _e365))];
    shape_1 = _e370;
    let _e371 = (*i_4);
    let _e376 = unnamed_1.reflectionData[(5i + (2i * _e371))];
    size_1 = _e376;
    let _e377 = size_1;
    let _e379 = (*p_3);
    let _e380 = shape_1;
    inside_3 = (_e377.xyz - abs((_e379 - _e380.xyz)));
    let _e386 = inside_3[0u];
    let _e388 = inside_3[1u];
    let _e390 = inside_3[2u];
    margin_1 = min(_e386, min(_e388, _e390));
    let _e393 = margin_1;
    if (_e393 <= 0f) {
        return 0f;
    }
    let _e396 = shape_1[3u];
    if (_e396 > 0f) {
        let _e398 = margin_1;
        let _e400 = shape_1[3u];
        local_12 = min((_e398 / _e400), 1f);
    } else {
        local_12 = 1f;
    }
    let _e403 = local_12;
    return _e403;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e361 = (*d_4);
    a_1 = abs(_e361);
    let _e363 = (*d_4);
    let _e366 = a_1[0u];
    let _e368 = a_1[1u];
    let _e371 = a_1[2u];
    p_4 = (_e363.xy / vec2(((_e366 + _e368) + _e371)));
    let _e376 = (*d_4)[2u];
    if (_e376 < 0f) {
        let _e378 = p_4;
        let _e384 = p_4[0u];
        let _e388 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e378.yx)) * vec2<f32>(select(-1f, 1f, (_e384 >= 0f)), select(-1f, 1f, (_e388 >= 0f))));
    }
    let _e393 = p_4;
    return ((_e393 * 0.5f) + vec2(0.5f));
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
    var light_6: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_6: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var away_2: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_82: i32;
    var param_83: i32;
    var param_84: i32;
    var param_85: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;
    var param_89: i32;

    let _e406 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e406.xyz);
    let _e410 = count_3[0u];
    if (_e410 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e414 = unnamed_1.bakedLight[2i];
    spacing = _e414.xyz;
    let _e416 = count_3;
    last_2 = vec3<f32>((_e416 - vec3(1i)));
    let _e420 = world;
    let _e423 = unnamed_1.bakedLight[1i];
    let _e426 = spacing;
    cell_1 = ((_e420 - _e423.xyz) / _e426);
    let _e428 = cell_1;
    let _e430 = cell_1;
    let _e431 = last_2;
    beyond_2 = max(max(-(_e428), (_e430 - _e431)), vec3<f32>(0f, 0f, 0f));
    let _e436 = beyond_2[0u];
    let _e438 = beyond_2[1u];
    let _e440 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e436, max(_e438, _e440)))), 1f);
    let _e446 = inside_4;
    if (_e446 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e449 = spacing[0u];
    let _e451 = spacing[1u];
    let _e453 = spacing[2u];
    nearest = min(_e449, min(_e451, _e453));
    let _e456 = world;
    let _e457 = (*n_5);
    let _e459 = (*v_1);
    let _e463 = nearest;
    from_1 = (_e456 + ((((_e457 * 0.6f) + (_e459 * 0.4f)) * 0.25f) * _e463));
    let _e466 = cell_1;
    let _e468 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e466), vec3<f32>(0f, 0f, 0f), _e468));
    let _e471 = cell_1;
    let _e472 = low_1;
    part = clamp((_e471 - vec3<f32>(_e472)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e479 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e479) / 8i);
    let _e482 = (*n_5);
    across_2 = vec4<f32>(1f, _e482.x, _e482.y, _e482.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e487 = i_5;
        if (_e487 < 8i) {
            let _e489 = i_5;
            let _e491 = i_5;
            let _e495 = i_5;
            corner = vec3<i32>((_e489 & 1i), ((_e491 >> u32(1i)) & 1i), (_e495 >> u32(2i)));
            let _e499 = part;
            let _e502 = part;
            let _e503 = corner;
            share = mix((vec3(1f) - _e499), _e502, vec3<f32>(_e503));
            let _e507 = share[0u];
            let _e509 = share[1u];
            let _e512 = share[2u];
            weight = ((_e507 * _e509) * _e512);
            let _e514 = weight;
            if (_e514 < 0.0001f) {
                continue;
            }
            let _e516 = low_1;
            let _e517 = corner;
            let _e519 = count_3;
            at_6 = min((_e516 + _e517), (_e519 - vec3(1i)));
            let _e524 = at_6[2u];
            let _e526 = count_3[1u];
            let _e529 = at_6[1u];
            let _e532 = count_3[0u];
            let _e535 = at_6[0u];
            index_1 = ((((_e524 * _e526) + _e529) * _e532) + _e535);
            let _e537 = index_1;
            let _e538 = columns_1;
            x_2 = ((_e537 - (i32(floor((f32(_e537) / f32(_e538)))) * _e538)) * 8i);
            let _e550 = unnamed_1.bakedLight[1i][3u];
            let _e552 = index_1;
            let _e553 = columns_1;
            y_2 = (i32(_e550) + ((_e552 / _e553) * 9i));
            let _e559 = unnamed_1.bakedLight[1i];
            let _e561 = at_6;
            let _e563 = spacing;
            probe = (_e559.xyz + (vec3<f32>(_e561) * _e563));
            let _e566 = probe;
            let _e567 = world;
            param_77 = (_e566 - _e567);
            let _e569 = (*n_5);
            param_78 = _e569;
            let _e570 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
            let _e571 = (*n_5);
            facing = ((0.5f * dot(_e570, _e571)) + 0.5f);
            let _e575 = facing;
            let _e576 = facing;
            let _e579 = weight;
            weight = (_e579 * ((_e575 * _e576) + 0.05f));
            let _e581 = from_1;
            let _e582 = probe;
            away_2 = (_e581 - _e582);
            let _e584 = away_2;
            range = length(_e584);
            let _e586 = x_2;
            let _e588 = y_2;
            let _e594 = away_2;
            param_79 = _e594;
            let _e595 = (*n_5);
            param_80 = _e595;
            let _e596 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_79), (&param_80));
            param_81 = _e596;
            let _e597 = octahedral_u0028_vf3_u003b((&param_81));
            tile = ((vec2<f32>(f32(_e586), f32((_e588 + 1i))) + vec2(1f)) + (_e597 * 6f));
            let _e602 = unnamed_1.bakedLight[0i];
            let _e604 = tile;
            let _e606 = textureDimensions(environmentMapTexture, 0i);
            let _e610 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e602.xy + _e604) / vec2<f32>(vec2<i32>(_e606))), 0f);
            moments = _e610.xy;
            let _e612 = range;
            let _e614 = moments[0u];
            if (_e612 > _e614) {
                let _e617 = moments[1u];
                let _e619 = moments[0u];
                let _e621 = moments[0u];
                variance = abs((_e617 - (_e619 * _e621)));
                let _e625 = range;
                let _e627 = moments[0u];
                past = (_e625 - _e627);
                let _e629 = variance;
                let _e630 = variance;
                let _e631 = past;
                let _e632 = past;
                seen = (_e629 / max((_e630 + (_e631 * _e632)), 0.00000001f));
                let _e637 = seen;
                let _e638 = seen;
                let _e640 = seen;
                let _e643 = weight;
                weight = (_e643 * max(((_e637 * _e638) * _e640), 0.0001f));
            }
            let _e645 = x_2;
            param_82 = (_e645 + 3i);
            let _e647 = y_2;
            param_83 = _e647;
            let _e648 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
            if (_e648.x < 0.5f) {
                let _e651 = weight;
                weight = (_e651 * 0.001f);
            }
            let _e653 = weight;
            let _e654 = x_2;
            param_84 = _e654;
            let _e655 = y_2;
            param_85 = _e655;
            let _e656 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e657 = across_2;
            let _e659 = x_2;
            param_86 = (_e659 + 1i);
            let _e661 = y_2;
            param_87 = _e661;
            let _e662 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
            let _e663 = across_2;
            let _e665 = x_2;
            param_88 = (_e665 + 2i);
            let _e667 = y_2;
            param_89 = _e667;
            let _e668 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_88), (&param_89));
            let _e669 = across_2;
            let _e674 = light_6;
            light_6 = (_e674 + (max(vec3<f32>(dot(_e656, _e657), dot(_e662, _e663), dot(_e668, _e669)), vec3<f32>(0f, 0f, 0f)) * _e653));
            let _e676 = weight;
            let _e677 = total;
            total = (_e677 + _e676);
            continue;
        } else {
            break;
        }
        continuing {
            let _e679 = i_5;
            i_5 = (_e679 + 1i);
        }
    }
    let _e681 = light_6;
    let _e682 = total;
    let _e685 = (_e681 / vec3(max(_e682, 0.000000000001f)));
    let _e686 = inside_4;
    return vec4<f32>(_e685.x, _e685.y, _e685.z, _e686);
}

fn lightmapLight_u0028_vf3_u003b(n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_90: i32;
    var param_91: i32;
    var at_7: vec2<f32>;
    var size_2: vec2<f32>;
    var light_7: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_92: vec3<f32>;
    var param_93: vec3<f32>;

    chart = 0i;
    let _e374 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e374);
    let _e376 = chart;
    let _e377 = width;
    let _e388 = unnamed_1.bakedLight[2i][3u];
    let _e390 = chart;
    let _e391 = width;
    param_90 = (_e376 - (i32(floor((f32(_e376) / f32(_e377)))) * _e377));
    param_91 = (i32(_e388) + (_e390 / _e391));
    let _e394 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_90), (&param_91));
    place = _e394;
    let _e397 = unnamed_1.bakedLight[0i];
    let _e399 = place;
    let _e404 = place;
    at_7 = (((_e397.xy + _e399.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e404.zw - vec2(1f))));
    let _e410 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e410));
    let _e413 = at_7;
    let _e414 = size_2;
    let _e416 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e413 / _e414), 0f);
    light_7 = _e416.xyz;
    let _e418 = at_7;
    let _e422 = unnamed_1.bakedLight[0i][3u];
    let _e425 = size_2;
    let _e427 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e418 + vec2<f32>(0f, _e422)) / _e425), 0f);
    from_2 = _e427.xyz;
    let _e429 = from_2;
    let _e430 = surfaceNormal;
    param_92 = _e430;
    let _e431 = (*n_6);
    param_93 = _e431;
    let _e432 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_92), (&param_93));
    flatLight = (1f + max(dot(_e429, _e432), 0f));
    let _e436 = light_7;
    let _e437 = from_2;
    let _e438 = (*n_6);
    let _e441 = flatLight;
    return (_e436 * clamp(((1f + dot(_e437, _e438)) / _e441), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var phi_7543_: bool;

    phi_7543_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e368 = unnamed_1.bakedLight[0i][2u];
        phi_7543_ = (_e368 < 0.5f);
    }
    let _e371 = phi_7543_;
    if _e371 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e374 = unnamed_1.skyLight[1i];
    let _e375 = _e374.xyz;
    if false {
        let _e380 = (*n_7);
        param_94 = _e380;
        let _e381 = lightmapLight_u0028_vf3_u003b((&param_94));
        local_13 = vec4<f32>(_e381.x, _e381.y, _e381.z, 1f);
    } else {
        let _e386 = (*n_7);
        param_95 = _e386;
        let _e387 = (*v_2);
        param_96 = _e387;
        let _e388 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
        local_13 = _e388;
    }
    let _e389 = local_13;
    return (vec4<f32>(_e375.x, _e375.y, _e375.z, 1f) * _e389);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7036_: bool;

    phi_7036_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e362 = unnamed_1.reflectionData[3i][0u];
        phi_7036_ = (_e362 < 0.5f);
    }
    let _e365 = phi_7036_;
    if _e365 {
        return 1f;
    }
    let _e366 = gl_FragCoord_1;
    let _e369 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e366.xy), 0i);
    return _e369.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e360 = (*ndc_1);
    uv_2 = ((_e360.xy * 0.5f) + vec2(0.5f));
    let _e366 = uv_2[1u];
    uv_2[1u] = (1f - _e366);
    let _e369 = uv_2;
    return _e369;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance_1: f32;
    var start_1: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_14: f32;
    var last_3: f32;
    var found: f32;
    var k_2: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_5: f32;
    var param_97: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid_1: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_6: f32;
    var param_98: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_3: vec2<f32>;
    var param_99: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before_1: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_100: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit: vec2<f32>;
    var c_5: vec3<f32>;
    var spread_1: f32;
    var o: vec2<f32>;
    var param_101: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6414_: bool;
    var phi_6421_: bool;
    var phi_6429_: bool;
    var phi_6436_: bool;
    var phi_6593_: bool;
    var phi_6614_: bool;

    let _e417 = unnamed_1.reflectionData[0i];
    settings = _e417;
    let _e420 = unnamed_1.reflectionData[1i];
    history = _e420;
    phi_6414_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e425 = unnamed_1.reflectionData[3i][1u];
        phi_6414_ = (_e425 < 0.5f);
    }
    let _e428 = phi_6414_;
    phi_6421_ = _e428;
    if !(_e428) {
        let _e431 = history[2u];
        phi_6421_ = (_e431 < 0.5f);
    }
    let _e434 = phi_6421_;
    phi_6429_ = _e434;
    if !(_e434) {
        let _e436 = (*roughness_3);
        let _e438 = history[0u];
        phi_6429_ = (_e436 >= _e438);
    }
    let _e441 = phi_6429_;
    phi_6436_ = _e441;
    if !(_e441) {
        let _e444 = settings[0u];
        phi_6436_ = (_e444 <= 0f);
    }
    let _e447 = phi_6436_;
    if _e447 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e448 = (*v_3);
    let _e450 = (*n_8);
    r_2 = reflect(-(_e448), _e450);
    let _e453 = history[0u];
    let _e456 = history[0u];
    let _e457 = (*roughness_3);
    let _e460 = r_2;
    let _e461 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e453), _e456, _e457)) * (1f - smoothstep(0.55f, 0.9f, dot(_e460, _e461))));
    let _e466 = fade;
    if (_e466 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e469 = settings[1u];
    reach_2 = _e469;
    let _e471 = settings[3u];
    thickness = _e471;
    let _e473 = settings[2u];
    steps = i32(_e473);
    let _e476 = unnamed.camera;
    let _e478 = world;
    eyeDistance_1 = distance(_e476.xyz, _e478);
    let _e480 = world;
    let _e481 = (*n_8);
    let _e482 = eyeDistance_1;
    start_1 = (_e480 + (_e481 * max(0.01f, (0.002f * _e482))));
    let _e489 = unnamed_1.reflectionMatrices[0i];
    let _e490 = start_1;
    origin = (_e489 * vec4<f32>(_e490.x, _e490.y, _e490.z, 1f));
    let _e498 = unnamed_1.reflectionMatrices[0i];
    let _e499 = r_2;
    along = (_e498 * vec4<f32>(_e499.x, _e499.y, _e499.z, 0f));
    let _e506 = history[1u];
    if (_e506 < 0f) {
        local_14 = 0f;
    } else {
        let _e508 = gl_FragCoord_1;
        let _e511 = history[1u];
        local_14 = fract((52.982918f * fract(dot((_e508.xy + vec2((5.588238f * _e511))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e519 = local_14;
    early = _e519;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e520 = k_2;
        if (_e520 <= 64i) {
            let _e522 = k_2;
            let _e523 = steps;
            if (_e522 > _e523) {
                break;
            }
            let _e525 = k_2;
            let _e527 = early;
            let _e529 = steps;
            f_1 = ((f32(_e525) - _e527) / f32(_e529));
            let _e532 = reach_2;
            let _e533 = f_1;
            let _e535 = f_1;
            t_1 = ((_e532 * _e533) * _e535);
            let _e537 = origin;
            let _e538 = along;
            let _e539 = t_1;
            clip = (_e537 + (_e538 * _e539));
            let _e543 = clip[3u];
            if (_e543 <= 0f) {
                break;
            }
            let _e545 = clip;
            let _e548 = clip[3u];
            ndc_2 = (_e545.xyz / vec3(_e548));
            let _e551 = ndc_2;
            let _e555 = any((abs(_e551.xy) > vec2<f32>(1f, 1f)));
            phi_6593_ = _e555;
            if !(_e555) {
                let _e558 = ndc_2[2u];
                phi_6593_ = (_e558 < 0f);
            }
            let _e561 = phi_6593_;
            if _e561 {
                break;
            }
            let _e562 = ndc_2;
            param_97 = _e562;
            let _e563 = historyUV_u0028_vf3_u003b((&param_97));
            let _e564 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e563, 0f);
            d_5 = _e564.x;
            let _e566 = d_5;
            let _e567 = (_e566 > 0f);
            phi_6614_ = _e567;
            if _e567 {
                let _e568 = d_5;
                let _e570 = ndc_2[2u];
                phi_6614_ = (_e568 > _e570);
            }
            let _e573 = phi_6614_;
            if _e573 {
                let _e576 = unnamed_1.reflectionMatrices[1i];
                let _e577 = ndc_2;
                let _e578 = _e577.xy;
                let _e579 = d_5;
                h_1 = (_e576 * vec4<f32>(_e578.x, _e578.y, _e579, 1f));
                let _e585 = unnamed.camera;
                let _e587 = start_1;
                let _e588 = r_2;
                let _e589 = t_1;
                let _e594 = unnamed.camera;
                let _e596 = h_1;
                let _e599 = h_1[3u];
                gap_2 = (distance(_e585.xyz, (_e587 + (_e588 * _e589))) - distance(_e594.xyz, (_e596.xyz / vec3(_e599))));
                let _e604 = gap_2;
                let _e605 = thickness;
                let _e606 = t_1;
                let _e607 = last_3;
                if (_e604 < (_e605 + (_e606 - _e607))) {
                    let _e611 = t_1;
                    found = _e611;
                    break;
                }
            }
            let _e612 = t_1;
            last_3 = _e612;
            continue;
        } else {
            break;
        }
        continuing {
            let _e613 = k_2;
            k_2 = (_e613 + 1i);
        }
    }
    let _e615 = found;
    if (_e615 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e617 = last_3;
    lo_3 = _e617;
    let _e618 = found;
    hi_3 = _e618;
    k_3 = 0i;
    loop {
        let _e619 = k_3;
        if (_e619 < 6i) {
            let _e621 = lo_3;
            let _e622 = hi_3;
            mid_1 = (0.5f * (_e621 + _e622));
            let _e625 = origin;
            let _e626 = along;
            let _e627 = mid_1;
            clip_1 = (_e625 + (_e626 * _e627));
            let _e630 = clip_1;
            let _e633 = clip_1[3u];
            ndc_3 = (_e630.xyz / vec3(_e633));
            let _e636 = ndc_3;
            param_98 = _e636;
            let _e637 = historyUV_u0028_vf3_u003b((&param_98));
            let _e638 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e637, 0f);
            d_6 = _e638.x;
            let _e640 = d_6;
            let _e642 = ndc_3[2u];
            if (_e640 > _e642) {
                let _e644 = mid_1;
                hi_3 = _e644;
            } else {
                let _e645 = mid_1;
                lo_3 = _e645;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e646 = k_3;
            k_3 = (_e646 + 1i);
        }
    }
    let _e648 = origin;
    let _e649 = along;
    let _e650 = hi_3;
    clip_2 = (_e648 + (_e649 * _e650));
    let _e653 = clip_2;
    let _e656 = clip_2[3u];
    ndc_4 = (_e653.xyz / vec3(_e656));
    let _e659 = ndc_4;
    param_99 = _e659;
    let _e660 = historyUV_u0028_vf3_u003b((&param_99));
    uv_3 = _e660;
    let _e661 = uv_3;
    let _e662 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e661, 0f);
    d_7 = _e662.x;
    let _e664 = d_7;
    if (_e664 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e668 = unnamed_1.reflectionMatrices[1i];
    let _e669 = ndc_4;
    let _e670 = _e669.xy;
    let _e671 = d_7;
    h_2 = (_e668 * vec4<f32>(_e670.x, _e670.y, _e671, 1f));
    let _e676 = h_2;
    let _e679 = h_2[3u];
    hit_2 = (_e676.xyz / vec3(_e679));
    let _e684 = unnamed_1.reflectionMatrices[2i];
    let _e685 = hit_2;
    before_1 = (_e684 * vec4<f32>(_e685.x, _e685.y, _e685.z, 1f));
    let _e692 = before_1[3u];
    if (_e692 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e694 = before_1;
    let _e697 = before_1[3u];
    previous = (_e694.xyz / vec3(_e697));
    let _e700 = previous;
    if any((abs(_e700.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e705 = previous;
    param_100 = _e705;
    let _e706 = historyUV_u0028_vf3_u003b((&param_100));
    back = _e706;
    let _e707 = back;
    let _e708 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e707, 0f);
    pd = _e708.x;
    let _e710 = pd;
    if (_e710 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e714 = unnamed_1.reflectionMatrices[3i];
    let _e715 = previous;
    let _e716 = _e715.xy;
    let _e717 = pd;
    ph = (_e714 * vec4<f32>(_e716.x, _e716.y, _e717, 1f));
    let _e722 = thickness;
    let _e725 = unnamed.camera;
    let _e727 = hit_2;
    tolerance = max((0.5f * _e722), (0.02f * distance(_e725.xyz, _e727)));
    let _e731 = ph;
    let _e734 = ph[3u];
    let _e737 = hit_2;
    let _e739 = tolerance;
    if (distance((_e731.xyz / vec3(_e734)), _e737) > _e739) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e741 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e741));
    let _e744 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e744));
    let _e749 = back;
    let _e750 = size_3;
    let _e753 = limit;
    let _e755 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e749, (vec2(0.5f) / _e750), _e753), 0f);
    c_5 = _e755.xyz;
    let _e757 = (*roughness_3);
    let _e758 = (*roughness_3);
    let _e760 = hi_3;
    let _e763 = unnamed.camera;
    let _e765 = hit_2;
    spread_1 = min((((_e757 * _e758) * _e760) / max(distance(_e763.xyz, _e765), 0.1f)), 0.05f);
    let _e770 = spread_1;
    let _e772 = size_3[1u];
    if ((_e770 * _e772) >= 1f) {
        let _e775 = spread_1;
        let _e777 = size_3[1u];
        let _e780 = size_3[0u];
        let _e782 = spread_1;
        o = vec2<f32>(((_e775 * _e777) / _e780), _e782);
        let _e784 = back;
        let _e785 = o;
        let _e787 = size_3;
        let _e790 = limit;
        let _e792 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e784 + _e785), (vec2(0.5f) / _e787), _e790), 0f);
        let _e794 = c_5;
        c_5 = (_e794 + _e792.xyz);
        let _e796 = back;
        let _e797 = o;
        let _e799 = size_3;
        let _e802 = limit;
        let _e804 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e796 - _e797), (vec2(0.5f) / _e799), _e802), 0f);
        let _e806 = c_5;
        c_5 = (_e806 + _e804.xyz);
        let _e808 = back;
        let _e810 = o[0u];
        let _e812 = o[1u];
        let _e816 = size_3;
        let _e819 = limit;
        let _e821 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e808 + vec2<f32>(_e810, -(_e812))), (vec2(0.5f) / _e816), _e819), 0f);
        let _e823 = c_5;
        c_5 = (_e823 + _e821.xyz);
        let _e825 = back;
        let _e827 = o[0u];
        let _e830 = o[1u];
        let _e833 = size_3;
        let _e836 = limit;
        let _e838 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e825 + vec2<f32>(-(_e827), _e830)), (vec2(0.5f) / _e833), _e836), 0f);
        let _e840 = c_5;
        c_5 = (_e840 + _e838.xyz);
        let _e842 = c_5;
        c_5 = (_e842 * 0.2f);
    }
    let _e845 = surfaceMode[1u];
    if (_e845 < 0.5f) {
        let _e847 = c_5;
        param_101 = _e847;
        let _e848 = srgbToLinear_u0028_vf3_u003b((&param_101));
        c_5 = _e848;
    }
    let _e851 = unnamed.sun[3u];
    let _e853 = c_5;
    c_5 = (_e853 / vec3(max(_e851, 0.000001f)));
    let _e856 = uv_3;
    let _e857 = uv_3;
    let _e861 = back;
    let _e862 = back;
    edge_2 = min(min(_e856, (vec2(1f) - _e857)), min(_e861, (vec2(1f) - _e862)));
    let _e867 = fade;
    let _e869 = edge_2[0u];
    let _e871 = edge_2[1u];
    confidence = (_e867 * smoothstep(0f, 0.06f, min(_e869, _e871)));
    let _e875 = hi_3;
    let _e876 = reach_2;
    let _e880 = confidence;
    confidence = (_e880 * (1f - smoothstep(0.75f, 1f, (_e875 / _e876))));
    let _e882 = c_5;
    let _e883 = max(_e882, vec3<f32>(0f, 0f, 0f));
    let _e884 = confidence;
    let _e886 = settings[0u];
    return vec4<f32>(_e883.x, _e883.y, _e883.z, (_e884 * _e886));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: f32;
    var baked: vec4<f32>;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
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
    var param_107: i32;
    var param_108: vec3<f32>;
    var scale: f32;
    var param_109: i32;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: f32;
    var param_114: vec2<f32>;
    var param_115: f32;
    var param_116: f32;
    var param_117: vec2<f32>;
    var param_118: vec3<f32>;
    var param_119: f32;
    var param_120: vec2<f32>;
    var param_121: f32;
    var param_122: vec2<f32>;
    var param_123: vec3<f32>;
    var param_124: f32;
    var param_125: vec2<f32>;
    var param_126: f32;
    var param_127: f32;
    var param_128: vec2<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: vec2<f32>;
    var param_132: f32;
    var param_133: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: f32;
    var lut: vec2<f32>;
    var param_137: vec2<f32>;
    var param_138: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e432 = unnamed_1.localLights[0i][1u];
    intensity = _e432;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e433 = (*n_9);
    param_102 = _e433;
    let _e434 = (*v_4);
    param_103 = _e434;
    let _e435 = (*roughness_4);
    param_104 = _e435;
    let _e436 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_102), (&param_103), (&param_104));
    traced = _e436;
    let _e437 = screenOcclusion_u0028_();
    let _e438 = (*ao_1);
    (*ao_1) = (_e438 * _e437);
    let _e440 = (*n_9);
    param_105 = _e440;
    let _e441 = (*v_4);
    param_106 = _e441;
    let _e442 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
    baked = _e442;
    let _e443 = intensity;
    if (_e443 < 0f) {
        let _e445 = baked;
        let _e448 = baked[3u];
        let _e451 = (*base_2);
        let _e453 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e445.xyz, vec3(_e448)) * _e451) * (1f - _e453));
        let _e457 = traced[3u];
        if (_e457 > 0f) {
            let _e459 = (*n_9);
            let _e460 = (*v_4);
            nv = clamp(dot(_e459, _e460), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e463 = (*roughness_4);
            let _e464 = c0_;
            let _e466 = c1_;
            q_1 = ((_e464 * _e463) + _e466);
            let _e469 = q_1[0u];
            let _e471 = q_1[0u];
            let _e473 = nv;
            let _e478 = q_1[0u];
            let _e481 = q_1[1u];
            a004_ = ((min((_e469 * _e471), exp2((-9.28f * _e473))) * _e478) + _e481);
            let _e483 = a004_;
            let _e485 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e483) + _e485.zw);
            let _e488 = traced;
            let _e491 = traced[3u];
            let _e493 = (*base_2);
            let _e494 = (*metallic_1);
            let _e498 = ab[0u];
            let _e501 = ab[1u];
            let _e502 = (*metallic_1);
            let _e508 = (*ao_1);
            (*reflection_1) = (((_e488.xyz * _e491) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e493, vec3(_e494)) * _e498) + vec3((_e501 * mix(1f, 1f, _e502))))) * _e508);
        }
        let _e510 = ambient;
        let _e511 = (*ao_1);
        let _e513 = (*reflection_1);
        return ((_e510 * _e511) + _e513);
    }
    let _e518 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e518, 1f);
    let _e520 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e520));
    let _e523 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e523).x) / 6f);
    let _e531 = unnamed_1.bakedLight[3i][3u];
    if (_e531 > 0f) {
        let _e536 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e536;
        let _e537 = textureDimensions(environmentMapTexture, 0i);
        let _e540 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e537)) / vec2(_e540));
    }
    let _e543 = (*v_4);
    let _e545 = (*n_9);
    r_3 = reflect(-(_e543), _e545);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e550 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e550);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e552 = i_6;
        if (_e552 < 4i) {
            let _e554 = i_6;
            let _e555 = probes;
            let _e557 = rest;
            if ((_e554 >= _e555) || (_e557 <= 0f)) {
                break;
            }
            let _e560 = i_6;
            param_107 = _e560;
            let _e561 = world;
            param_108 = _e561;
            let _e562 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_107), (&param_108));
            let _e563 = rest;
            w_1 = min(_e562, _e563);
            let _e565 = w_1;
            if (_e565 <= 0f) {
                continue;
            }
            let _e567 = w_1;
            let _e568 = i_6;
            let _e574 = unnamed_1.reflectionData[(5i + (2i * _e568))][3u];
            scale = (_e567 * _e574);
            let _e576 = scale;
            let _e577 = i_6;
            param_109 = _e577;
            let _e578 = world;
            param_110 = _e578;
            let _e579 = r_3;
            param_111 = _e579;
            let _e580 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_109), (&param_110), (&param_111));
            param_112 = _e580;
            let _e581 = pitch_3;
            param_113 = _e581;
            let _e582 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_112), (&param_113));
            let _e583 = i_6;
            param_114 = _e582;
            param_115 = f32((_e583 + 1i));
            let _e586 = (*roughness_4);
            param_116 = _e586;
            let _e587 = grid_2;
            param_117 = _e587;
            let _e588 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_114), (&param_115), (&param_116), (&param_117));
            let _e590 = prefiltered;
            prefiltered = (_e590 + (_e588 * _e576));
            let _e592 = scale;
            let _e593 = (*n_9);
            param_118 = _e593;
            let _e594 = pitch_3;
            param_119 = _e594;
            let _e595 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
            let _e596 = i_6;
            param_120 = _e595;
            param_121 = f32((_e596 + 1i));
            let _e599 = grid_2;
            param_122 = _e599;
            let _e600 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_120), (&param_121), (&param_122));
            let _e602 = irradianceOverPi;
            irradianceOverPi = (_e602 + (_e600 * _e592));
            let _e604 = w_1;
            let _e605 = rest;
            rest = (_e605 - _e604);
            continue;
        } else {
            break;
        }
        continuing {
            let _e607 = i_6;
            i_6 = (_e607 + 1i);
        }
    }
    let _e609 = rest;
    if (_e609 > 0f) {
        let _e611 = rest;
        let _e612 = intensity;
        let _e617 = unnamed_1.hazeColors[0i][3u];
        let _e620 = r_3;
        param_123 = _e620;
        let _e621 = pitch_3;
        param_124 = _e621;
        let _e622 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_123), (&param_124));
        param_125 = _e622;
        param_126 = 0f;
        let _e623 = (*roughness_4);
        param_127 = _e623;
        let _e624 = grid_2;
        param_128 = _e624;
        let _e625 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e627 = prefiltered;
        prefiltered = (_e627 + (_e625 * ((_e611 * _e612) * (1f - _e617))));
        let _e629 = rest;
        let _e630 = intensity;
        let _e632 = (*n_9);
        param_129 = _e632;
        let _e633 = pitch_3;
        param_130 = _e633;
        let _e634 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_129), (&param_130));
        param_131 = _e634;
        param_132 = 0f;
        let _e635 = grid_2;
        param_133 = _e635;
        let _e636 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_131), (&param_132), (&param_133));
        let _e638 = irradianceOverPi;
        irradianceOverPi = (_e638 + (_e636 * (_e629 * _e630)));
    }
    let _e641 = baked[3u];
    if (_e641 > 0f) {
        let _e643 = baked;
        let _e646 = irradianceOverPi;
        dark = min(1f, (dot(_e643.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e646, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e651 = dark;
        let _e653 = baked[3u];
        let _e655 = prefiltered;
        prefiltered = (_e655 * mix(1f, _e651, _e653));
        let _e657 = irradianceOverPi;
        let _e658 = baked;
        let _e661 = baked[3u];
        irradianceOverPi = mix(_e657, _e658.xyz, vec3(_e661));
    }
    let _e664 = (*n_9);
    param_134 = _e664;
    let _e665 = r_3;
    param_135 = _e665;
    let _e666 = (*roughness_4);
    param_136 = _e666;
    let _e667 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_134), (&param_135), (&param_136));
    liveLight = _e667;
    let _e668 = mirrorShare;
    let _e671 = traced[3u];
    traced[3u] = (_e671 * (1f - _e668));
    let _e674 = prefiltered;
    let _e676 = liveLight[3u];
    let _e679 = liveLight;
    let _e682 = traced;
    let _e685 = traced[3u];
    prefiltered = mix(((_e674 * (1f - _e676)) + _e679.xyz), _e682.xyz, vec3(_e685));
    let _e688 = (*n_9);
    let _e689 = (*v_4);
    let _e692 = (*roughness_4);
    param_137 = vec2<f32>(clamp(dot(_e688, _e689), 0f, 1f), _e692);
    let _e694 = pitch_3;
    param_138 = _e694;
    let _e695 = innerTile_u0028_vf2_u003b_f1_u003b((&param_137), (&param_138));
    lut = _e695;
    let _e696 = lut;
    let _e698 = grid_2;
    let _e700 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e696 + vec2<f32>(0f, 7f)) / _e698), 0f);
    ab_1 = _e700.xy;
    let _e702 = (*base_2);
    let _e703 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e702, vec3(_e703));
    let _e706 = f0_;
    let _e708 = ab_1[0u];
    let _e711 = ab_1[1u];
    let _e712 = (*metallic_1);
    f_2 = ((_e706 * _e708) + vec3((_e711 * mix(1f, 1f, _e712))));
    let _e717 = (*ao_1);
    let _e718 = prefiltered;
    let _e720 = f_2;
    (*reflection_1) = ((_e718 * _e717) * _e720);
    let _e722 = (*reflection_1);
    let _e723 = (*ao_1);
    let _e724 = irradianceOverPi;
    let _e726 = (*base_2);
    let _e728 = (*metallic_1);
    let _e731 = f_2;
    return (_e722 + ((((_e724 * _e723) * _e726) * (1f - _e728)) * (vec3(1f) - _e731)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e365 = (*areaShare);
    (*areaShare) = clamp(_e365, 0.000001f, 0.9999f);
    let _e367 = (*upright);
    let _e368 = (*upright);
    let _e370 = (*areaShare);
    if ((_e367 * _e368) > _e370) {
        let _e372 = (*upright);
        return max(_e372, 0f);
    }
    let _e374 = (*upright);
    let _e375 = (*upright);
    areaSlope = sqrt(max((1f - (_e374 * _e375)), 0.000001f));
    let _e380 = (*areaShare);
    areaCot = sqrt(((1f / _e380) - 1f));
    let _e384 = areaCot;
    let _e386 = (*upright);
    let _e388 = areaSlope;
    areaCut = clamp(((-(_e384) * _e386) / _e388), -1f, 1f);
    let _e391 = areaSlope;
    let _e392 = areaCut;
    let _e393 = areaCut;
    areaChord = (_e391 * sqrt((1f - (_e392 * _e393))));
    let _e398 = (*upright);
    let _e399 = areaCut;
    let _e402 = areaCot;
    let _e403 = areaChord;
    let _e406 = (*areaShare);
    let _e408 = areaChord;
    let _e409 = areaCot;
    areaSum = ((((_e398 * acos(_e399)) - (_e402 * _e403)) * _e406) + atan2(_e408, _e409));
    let _e412 = areaSum;
    let _e413 = (*areaShare);
    return max(0f, (_e412 / (3.1415927f * _e413)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_15: f32;

    let _e363 = (*a_2);
    let _e364 = (*b_1);
    areaPerp = cross(_e363, _e364);
    let _e366 = areaPerp;
    areaSine = length(_e366);
    let _e368 = areaPerp;
    let _e369 = areaSine;
    if (_e369 > 0.0001f) {
        let _e371 = areaSine;
        let _e372 = (*a_2);
        let _e373 = (*b_1);
        let _e376 = areaSine;
        local_15 = (atan2(_e371, dot(_e372, _e373)) / _e376);
    } else {
        local_15 = 1f;
    }
    let _e378 = local_15;
    return (_e368 * _e378);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_2: vec3<f32>;
    var c_6: vec3<f32>;
    var d_8: vec3<f32>;
    var total_1: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var local_16: vec3<f32>;

    let _e375 = (*areaCenter);
    let _e376 = (*areaSide);
    let _e378 = (*areaRise);
    a_3 = normalize(((_e375 - _e376) - _e378));
    let _e381 = (*areaCenter);
    let _e382 = (*areaSide);
    let _e384 = (*areaRise);
    b_2 = normalize(((_e381 + _e382) - _e384));
    let _e387 = (*areaCenter);
    let _e388 = (*areaSide);
    let _e390 = (*areaRise);
    c_6 = normalize(((_e387 + _e388) + _e390));
    let _e393 = (*areaCenter);
    let _e394 = (*areaSide);
    let _e396 = (*areaRise);
    d_8 = normalize(((_e393 - _e394) + _e396));
    let _e399 = a_3;
    param_139 = _e399;
    let _e400 = b_2;
    param_140 = _e400;
    let _e401 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_139), (&param_140));
    let _e402 = b_2;
    param_141 = _e402;
    let _e403 = c_6;
    param_142 = _e403;
    let _e404 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
    let _e406 = c_6;
    param_143 = _e406;
    let _e407 = d_8;
    param_144 = _e407;
    let _e408 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    let _e410 = d_8;
    param_145 = _e410;
    let _e411 = a_3;
    param_146 = _e411;
    let _e412 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    total_1 = ((((_e401 + _e404) + _e408) + _e412) * 0.5f);
    let _e415 = total_1;
    let _e416 = (*areaCenter);
    if (dot(_e415, _e416) < 0f) {
        let _e419 = total_1;
        local_16 = -(_e419);
    } else {
        let _e421 = total_1;
        local_16 = _e421;
    }
    let _e422 = local_16;
    return _e422;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_17: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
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
    var local_18: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_19: f32;
    var param_154: f32;
    var param_155: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e411 = (*v_5);
    let _e413 = (*n_10);
    areaMirror = reflect(-(_e411), _e413);
    let _e415 = areaMirror;
    let _e416 = (*areaFacing);
    slant_1 = dot(_e415, _e416);
    let _e418 = (*areaCenter_1);
    let _e419 = (*areaFacing);
    areaAhead = dot(_e418, _e419);
    let _e421 = slant_1;
    if (_e421 < -0.0001f) {
        let _e423 = areaAhead;
        let _e424 = slant_1;
        local_17 = (_e423 / _e424);
    } else {
        let _e426 = (*areaCenter_1);
        local_17 = (10000f * length(_e426));
    }
    let _e429 = local_17;
    reach_3 = _e429;
    let _e430 = areaMirror;
    let _e431 = reach_3;
    let _e433 = (*areaCenter_1);
    areaPoint = ((_e430 * _e431) - _e433);
    let _e435 = (*areaCenter_1);
    let _e436 = (*areaSide_1);
    let _e437 = areaPoint;
    let _e438 = (*areaSide_1);
    let _e440 = (*areaSide_1);
    let _e441 = (*areaSide_1);
    let _e447 = (*areaRise_1);
    let _e448 = areaPoint;
    let _e449 = (*areaRise_1);
    let _e451 = (*areaRise_1);
    let _e452 = (*areaRise_1);
    nearest_1 = ((_e435 + (_e436 * clamp((dot(_e437, _e438) / dot(_e440, _e441)), -1f, 1f))) + (_e447 * clamp((dot(_e448, _e449) / dot(_e451, _e452)), -1f, 1f)));
    let _e458 = nearest_1;
    l = normalize(_e458);
    let _e460 = (*v_5);
    let _e461 = l;
    param_147 = (_e460 + _e461);
    let _e463 = (*n_10);
    param_148 = _e463;
    let _e464 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    h_3 = _e464;
    let _e465 = (*n_10);
    let _e466 = l;
    nl = clamp(dot(_e465, _e466), 0f, 1f);
    let _e469 = (*n_10);
    let _e470 = (*v_5);
    nv_1 = clamp(dot(_e469, _e470), 0f, 1f);
    let _e473 = (*n_10);
    let _e474 = h_3;
    nh = clamp(dot(_e473, _e474), 0f, 1f);
    let _e477 = (*v_5);
    let _e478 = h_3;
    vh = clamp(dot(_e477, _e478), 0f, 1f);
    let _e481 = (*roughness_5);
    let _e482 = (*roughness_5);
    let _e484 = (*roughness_5);
    let _e486 = (*roughness_5);
    a2_ = (((_e481 * _e482) * _e484) * _e486);
    let _e488 = nh;
    let _e489 = nh;
    let _e492 = a2_;
    let _e493 = nh;
    let _e495 = nh;
    f_3 = ((1f - (_e488 * _e489)) + ((_e492 * _e493) * _e495));
    let _e498 = nl;
    let _e499 = nv_1;
    let _e500 = nv_1;
    let _e502 = a2_;
    let _e505 = a2_;
    let _e509 = nv_1;
    let _e510 = nl;
    let _e511 = nl;
    let _e513 = a2_;
    let _e516 = a2_;
    smith = ((_e498 * sqrt((((_e499 * _e500) * (1f - _e502)) + _e505))) + (_e509 * sqrt((((_e510 * _e511) * (1f - _e513)) + _e516))));
    let _e521 = smith;
    if (_e521 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e523 = a2_;
    let _e524 = f_3;
    let _e526 = f_3;
    let _e529 = smith;
    let _e532 = nl;
    areaLobe = (((_e523 / ((3.1415927f * _e524) * _e526)) * (0.5f / _e529)) * _e532);
    let _e534 = areaLobe;
    let _e535 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e534 * _e535), 50f))));
    let _e541 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e541);
    let _e543 = areaRough;
    if (_e543 < 1f) {
        let _e545 = (*v_5);
        let _e546 = (*n_10);
        let _e549 = (*n_10)[0u];
        if (abs(_e549) < 0.9f) {
            let _e552 = (*n_10);
            local_18 = normalize(cross(_e552, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e555 = (*n_10);
            local_18 = normalize(cross(_e555, vec3<f32>(0f, 1f, 0f)));
        }
        param_149 = cross(_e545, _e546);
        let _e558 = local_18;
        param_150 = _e558;
        let _e559 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
        areaAcross = _e559;
        let _e560 = (*roughness_5);
        let _e562 = (*roughness_5);
        areaWide = ((2f * _e560) * _e562);
        let _e564 = areaWide;
        let _e565 = nv_1;
        areaNarrow = (_e564 * max(_e565, 0.05f));
        let _e568 = areaAcross;
        let _e569 = areaWide;
        let _e571 = (_e568 / vec3(_e569));
        let _e572 = areaAcross;
        let _e573 = areaMirror;
        let _e575 = areaNarrow;
        let _e577 = (cross(_e572, _e573) / vec3(_e575));
        let _e578 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e571.x, _e571.y, _e571.z), vec3<f32>(_e577.x, _e577.y, _e577.z), vec3<f32>(_e578.x, _e578.y, _e578.z)));
        let _e593 = areaSqueeze;
        let _e594 = (*areaCenter_1);
        let _e596 = areaSqueeze;
        let _e597 = (*areaSide_1);
        let _e599 = areaSqueeze;
        let _e600 = (*areaRise_1);
        param_151 = (_e593 * _e594);
        param_152 = (_e596 * _e597);
        param_153 = (_e599 * _e600);
        let _e602 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_151), (&param_152), (&param_153));
        areaGathered = _e602;
        let _e603 = areaGathered;
        areaShare_1 = length(_e603);
        let _e605 = areaSqueeze;
        let _e606 = l;
        areaToward = (_e605 * _e606);
        let _e608 = areaToward;
        let _e609 = areaToward;
        areaSpread = dot(_e608, _e609);
        let _e612 = areaToward[2u];
        let _e614 = areaWide;
        let _e616 = areaNarrow;
        let _e618 = areaSpread;
        let _e620 = areaSpread;
        areaDensity = (max(_e612, 0f) / ((((3.1415927f * _e614) * _e616) * _e618) * _e620));
        let _e623 = areaShare_1;
        if (_e623 > 0.000000001f) {
            let _e625 = areaShare_1;
            let _e628 = areaGathered[2u];
            let _e629 = areaShare_1;
            let _e631 = areaShare_1;
            param_154 = (_e628 / _e629);
            param_155 = (_e631 / 3.1415927f);
            let _e633 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_154), (&param_155));
            let _e635 = areaLobe;
            let _e636 = areaDensity;
            local_19 = (((_e625 / 3.1415927f) * _e633) * min((_e635 / max(_e636, 0.000000001f)), 1.5f));
        } else {
            local_19 = 0f;
        }
        let _e641 = local_19;
        areaInLobe = _e641;
        let _e642 = areaInLobe;
        let _e643 = areaFilled;
        let _e644 = areaRough;
        areaFilled = mix(_e642, _e643, _e644);
    }
    let _e646 = vh;
    schlick = pow((1f - _e646), 5f);
    let _e649 = schlick;
    let _e654 = (*base_3);
    let _e655 = schlick;
    let _e658 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e649)))), mix(_e654, vec3<f32>(1f, 1f, 1f), vec3(_e655)), vec3(_e658));
    let _e661 = areaFresnel;
    let _e662 = (*highlight);
    let _e663 = areaFilled;
    let _e666 = (*solidAngle);
    return (_e661 * (((_e662 * _e663) * 3.1415927f) / max(_e666, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_20: f32;
    var local_21: f32;
    var smokeAfter: f32;
    var local_22: f32;

    let _e367 = (*at_8);
    (*at_8) = clamp(_e367, 0f, 8f);
    let _e369 = (*at_8);
    k_4 = min(i32(_e369), 7i);
    let _e372 = k_4;
    if (_e372 == 0i) {
        local_20 = 0f;
    } else {
        let _e374 = k_4;
        if (_e374 <= 4i) {
            let _e376 = k_4;
            let _e379 = (*smokeNear)[(_e376 - 1i)];
            local_21 = _e379;
        } else {
            let _e380 = k_4;
            let _e383 = (*smokeFar)[(_e380 - 5i)];
            local_21 = _e383;
        }
        let _e384 = local_21;
        local_20 = _e384;
    }
    let _e385 = local_20;
    before_2 = _e385;
    let _e386 = k_4;
    if (_e386 < 4i) {
        let _e388 = k_4;
        let _e390 = (*smokeNear)[_e388];
        local_22 = _e390;
    } else {
        let _e391 = k_4;
        let _e394 = (*smokeFar)[(_e391 - 4i)];
        local_22 = _e394;
    }
    let _e395 = local_22;
    smokeAfter = _e395;
    let _e396 = before_2;
    let _e397 = smokeAfter;
    let _e398 = (*at_8);
    let _e399 = k_4;
    return exp(-(mix(_e396, _e397, (_e398 - f32(_e399)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e359 = (*index_2);
    let _e361 = (*index_2);
    let _e365 = textureLoad(localLightDataTexture, vec2<i32>((_e359 & 255i), (_e361 >> u32(8i))), 0i);
    return _e365;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_9: f32;
    var param_156: i32;
    var param_157: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_23: vec2<f32>;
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
    var local_24: f32;
    var local_25: f32;
    var param_158: vec4<f32>;
    var param_159: vec4<f32>;
    var param_160: f32;
    var phi_2808_: bool;
    var phi_2827_: bool;

    let _e386 = unnamed_1.localLights[1i][3u];
    let _e388 = (*i_7);
    let _e392 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e386) + (3i * (_e388 - i32(_e392))));
    let _e397 = (*ray_1);
    let _e399 = smokeMore;
    param_156 = (_e399 + 1i);
    let _e401 = lightTexel_u0028_i1_u003b((&param_156));
    let _e404 = smokeMore;
    param_157 = (_e404 + 2i);
    let _e406 = lightTexel_u0028_i1_u003b((&param_157));
    at_9 = ((length(_e397) - _e401.w) * _e406.w);
    let _e409 = at_9;
    if (_e409 <= 0f) {
        return 1f;
    }
    let _e411 = (*ray_1);
    let _e413 = (*ray_1)[0u];
    let _e416 = (*ray_1)[1u];
    let _e420 = (*ray_1)[2u];
    o_1 = (_e411 / vec3(max(((abs(_e413) + abs(_e416)) + abs(_e420)), 0.000000001f)));
    let _e427 = o_1[2u];
    if (_e427 >= 0f) {
        let _e429 = o_1;
        local_23 = _e429.xy;
    } else {
        let _e431 = o_1;
        let _e437 = o_1[0u];
        let _e441 = o_1[1u];
        local_23 = ((vec2(1f) - abs(_e431.yx)) * vec2<f32>(select(-1f, 1f, (_e437 >= 0f)), select(-1f, 1f, (_e441 >= 0f))));
    }
    let _e446 = local_23;
    q_2 = _e446;
    let _e447 = q_2;
    uv_4 = ((((_e447 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e454 = uv_4;
    first_1 = floor(_e454);
    let _e456 = uv_4;
    let _e457 = first_1;
    f_4 = (_e456 - _e457);
    let _e462 = unnamed_1.smokeMap[3i][0u];
    let _e464 = (*smokeSlot);
    let _e477 = unnamed_1.smokeMap[3i][1u];
    let _e479 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e462) + (128i * (_e464 - (i32(floor((f32(_e464) / f32(2i)))) * 2i)))), (i32(_e477) + (64i * (_e479 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e484 = n_11;
        if (_e484 < 4i) {
            let _e486 = n_11;
            let _e488 = n_11;
            smokeStep = vec2<i32>((_e486 & 1i), (_e488 >> u32(1i)));
            let _e492 = first_1;
            let _e494 = smokeStep;
            texel_2 = (vec2<i32>(_e492) + _e494);
            let _e497 = smokeStep[0u];
            if (_e497 == 1i) {
                let _e500 = f_4[0u];
                local_24 = _e500;
            } else {
                let _e502 = f_4[0u];
                local_24 = (1f - _e502);
            }
            let _e504 = local_24;
            let _e506 = smokeStep[1u];
            if (_e506 == 1i) {
                let _e509 = f_4[1u];
                local_25 = _e509;
            } else {
                let _e511 = f_4[1u];
                local_25 = (1f - _e511);
            }
            let _e513 = local_25;
            share_1 = (_e504 * _e513);
            let _e516 = texel_2[0u];
            let _e517 = (_e516 < 0i);
            phi_2808_ = _e517;
            if !(_e517) {
                let _e520 = texel_2[0u];
                phi_2808_ = (_e520 > 63i);
            }
            let _e523 = phi_2808_;
            if _e523 {
                let _e525 = texel_2[0u];
                let _e528 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e525, 0i, 63i), (63i - _e528));
            }
            let _e532 = texel_2[1u];
            let _e533 = (_e532 < 0i);
            phi_2827_ = _e533;
            if !(_e533) {
                let _e536 = texel_2[1u];
                phi_2827_ = (_e536 > 63i);
            }
            let _e539 = phi_2827_;
            if _e539 {
                let _e541 = texel_2[0u];
                let _e544 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e541), clamp(_e544, 0i, 63i));
            }
            let _e547 = origin_1;
            let _e548 = texel_2;
            texel_2 = (_e547 + (clamp(_e548, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e552 = share_1;
            let _e553 = texel_2;
            let _e554 = textureLoad(localLightDataTexture, _e553, 0i);
            let _e556 = smokeNear_1;
            smokeNear_1 = (_e556 + (_e554 * _e552));
            let _e558 = share_1;
            let _e559 = texel_2;
            let _e561 = textureLoad(localLightDataTexture, (_e559 + vec2<i32>(1i, 0i)), 0i);
            let _e563 = smokeFar_1;
            smokeFar_1 = (_e563 + (_e561 * _e558));
            continue;
        } else {
            break;
        }
        continuing {
            let _e565 = n_11;
            n_11 = (_e565 + 1i);
        }
    }
    let _e567 = smokeNear_1;
    param_158 = _e567;
    let _e568 = smokeFar_1;
    param_159 = _e568;
    let _e569 = at_9;
    param_160 = _e569;
    let _e570 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_158), (&param_159), (&param_160));
    return _e570;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_26: f32;

    let _e360 = (*gap_3);
    if (_e360 <= 0f) {
        local_26 = 1f;
    } else {
        let _e362 = (*gap_3);
        let _e364 = lightDepth;
        local_26 = exp((-(_e362) / max(_e364, 0.000001f)));
    }
    let _e368 = local_26;
    return _e368;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e358 = lightDepth;
    return (_e358 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;

    let _e367 = unnamed_1.localLights[0i][0u];
    let _e370 = (*tile_1);
    at_10 = ((4i * i32(_e367)) + (4i * _e370));
    let _e373 = at_10;
    param_161 = _e373;
    let _e374 = lightTexel_u0028_i1_u003b((&param_161));
    let _e375 = at_10;
    param_162 = (_e375 + 1i);
    let _e377 = lightTexel_u0028_i1_u003b((&param_162));
    let _e378 = at_10;
    param_163 = (_e378 + 2i);
    let _e380 = lightTexel_u0028_i1_u003b((&param_163));
    let _e381 = at_10;
    param_164 = (_e381 + 3i);
    let _e383 = lightTexel_u0028_i1_u003b((&param_164));
    return mat4x4<f32>(vec4<f32>(_e374.x, _e374.y, _e374.z, _e374.w), vec4<f32>(_e377.x, _e377.y, _e377.z, _e377.w), vec4<f32>(_e380.x, _e380.y, _e380.z, _e380.w), vec4<f32>(_e383.x, _e383.y, _e383.z, _e383.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot_2: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_27: i32;
    var param_167: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_168: i32;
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
    var param_169: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_170: f32;
    var b_3: f32;
    var param_171: f32;
    var c_7: f32;
    var param_172: f32;
    var d_9: f32;
    var param_173: f32;
    var phi_4372_: bool;
    var phi_4383_: bool;

    let _e407 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e407));
    let _e411 = size_4[0u];
    tile_2 = vec2((_e411 / 6f));
    let _e414 = (*setting);
    slot = (i32(_e414) - 1i);
    let _e418 = size_4[1u];
    let _e420 = tile_2[1u];
    rows = i32(((_e418 / _e420) + 0.5f));
    let _e424 = (*distanceToLight);
    let _e427 = tile_2[0u];
    footprint = ((2f * _e424) / _e427);
    let _e429 = (*shadowSpread);
    let _e430 = footprint;
    footprint = (_e430 * _e429);
    let _e432 = surfaceNormal;
    param_165 = _e432;
    param_166 = vec3<f32>(0f, 1f, 0f);
    let _e433 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    normal = _e433;
    let _e434 = normal;
    let _e435 = (*l_1);
    nl_1 = dot(_e434, _e435);
    let _e437 = nl_1;
    if (_e437 < 0f) {
        let _e439 = normal;
        normal = -(_e439);
    }
    let _e441 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e441 > 1f));
    let _e444 = world;
    let _e445 = shadowOffset;
    let _e447 = footprint;
    let _e448 = normal;
    let _e449 = nl_1;
    let _e450 = nl_1;
    let _e456 = towardLight;
    let _e457 = (*l_1);
    receiver = ((_e444 + _e445) + (((_e448 * sqrt(max(0f, (1f - (_e449 * _e450))))) + (_e457 * _e456)) * _e447));
    let _e462 = (*spot_2);
    if _e462 {
        local_27 = 0i;
    } else {
        let _e463 = receiver;
        let _e464 = (*position);
        param_167 = (_e463 - _e464);
        let _e466 = pointFace_u0028_vf3_u003b((&param_167));
        local_27 = _e466;
    }
    let _e467 = local_27;
    face_3 = _e467;
    let _e468 = slot;
    let _e469 = rows;
    let _e471 = face_3;
    let _e473 = slot;
    let _e474 = rows;
    cell_2 = vec2<i32>(((_e468 / _e469) + _e471), (_e473 - (i32(floor((f32(_e473) / f32(_e474)))) * _e474)));
    let _e484 = cell_2[1u];
    let _e487 = cell_2[0u];
    param_168 = ((6i * _e484) + _e487);
    let _e489 = localShadowMatrix_u0028_i1_u003b((&param_168));
    let _e490 = receiver;
    clip_3 = (_e489 * vec4<f32>(_e490.x, _e490.y, _e490.z, 1f));
    let _e497 = clip_3[3u];
    if (_e497 <= 0f) {
        return 1f;
    }
    let _e499 = clip_3;
    let _e502 = clip_3[3u];
    p_5 = (_e499.xyz / vec3(_e502));
    let _e506 = p_5[2u];
    let _e507 = (_e506 < 0f);
    phi_4372_ = _e507;
    if !(_e507) {
        let _e510 = p_5[2u];
        phi_4372_ = (_e510 > 1f);
    }
    let _e513 = phi_4372_;
    phi_4383_ = _e513;
    if !(_e513) {
        let _e515 = p_5;
        phi_4383_ = any((abs(_e515.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e521 = phi_4383_;
    if _e521 {
        return 1f;
    }
    let _e522 = p_5;
    uv_5 = ((_e522.xy * 0.5f) + vec2(0.5f));
    let _e528 = uv_5[1u];
    uv_5[1u] = (1f - _e528);
    let _e531 = uv_5;
    let _e532 = tile_2;
    texel_3 = ((_e531 * _e532) - vec2(0.5f));
    let _e536 = texel_3;
    first_2 = (floor(_e536) + vec2(0.5f));
    let _e540 = tile_2;
    let _e541 = cell_2;
    origin_2 = (_e540 * vec2<f32>(_e541));
    let _e544 = origin_2;
    let _e545 = first_2;
    let _e546 = tile_2;
    let _e551 = size_4;
    lo_4 = ((_e544 + clamp(_e545, vec2<f32>(0.5f, 0.5f), (_e546 - vec2(0.5f)))) / _e551);
    let _e553 = origin_2;
    let _e554 = first_2;
    let _e557 = tile_2;
    let _e562 = size_4;
    hi_4 = ((_e553 + clamp((_e554 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e557 - vec2(0.5f)))) / _e562);
    let _e564 = texel_3;
    f_5 = fract(_e564);
    let _e567 = p_5[2u];
    z = (_e567 - 0.0000005f);
    let _e569 = lo_4;
    let _e570 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e569, 0f);
    let _e573 = hi_4[0u];
    let _e575 = lo_4[1u];
    let _e577 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e573, _e575), 0f);
    let _e580 = lo_4[0u];
    let _e582 = hi_4[1u];
    let _e584 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e580, _e582), 0f);
    let _e586 = hi_4;
    let _e587 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e586, 0f);
    storedDepth = vec4<f32>(_e570.x, _e577.x, _e584.x, _e587.x);
    let _e590 = entersSurface_u0028_();
    lightEnters = _e590;
    let _e591 = lightEnters;
    if _e591 {
        let _e593 = cell_2[1u];
        let _e596 = cell_2[0u];
        param_169 = ((6i * _e593) + _e596);
        let _e598 = localShadowMatrix_u0028_i1_u003b((&param_169));
        m = _e598;
        let _e601 = m[0][2u];
        let _e604 = m[1][2u];
        let _e607 = m[2][2u];
        alongZ = vec3<f32>(_e601, _e604, _e607);
        let _e611 = m[0][3u];
        let _e614 = m[1][3u];
        let _e617 = m[2][3u];
        alongW = vec3<f32>(_e611, _e614, _e617);
        let _e619 = alongZ;
        let _e620 = alongW;
        let _e622 = alongW;
        let _e623 = alongW;
        slope = (dot(_e619, _e620) / dot(_e622, _e623));
        let _e628 = m[3][2u];
        let _e629 = slope;
        let _e632 = m[3][3u];
        start_2 = (_e628 - (_e629 * _e632));
        let _e636 = clip_3[3u];
        let _e637 = start_2;
        let _e638 = storedDepth;
        let _e639 = slope;
        gap_4 = (vec4(_e636) - (vec4(_e637) / min((_e638 - vec4(_e639)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e648 = gap_4[0u];
        param_170 = _e648;
        let _e649 = pastOccluder_u0028_f1_u003b((&param_170));
        a_4 = _e649;
        let _e651 = gap_4[1u];
        param_171 = _e651;
        let _e652 = pastOccluder_u0028_f1_u003b((&param_171));
        b_3 = _e652;
        let _e654 = gap_4[2u];
        param_172 = _e654;
        let _e655 = pastOccluder_u0028_f1_u003b((&param_172));
        c_7 = _e655;
        let _e657 = gap_4[3u];
        param_173 = _e657;
        let _e658 = pastOccluder_u0028_f1_u003b((&param_173));
        d_9 = _e658;
    } else {
        let _e659 = z;
        let _e661 = storedDepth[0u];
        a_4 = step(_e659, _e661);
        let _e663 = z;
        let _e665 = storedDepth[1u];
        b_3 = step(_e663, _e665);
        let _e667 = z;
        let _e669 = storedDepth[2u];
        c_7 = step(_e667, _e669);
        let _e671 = z;
        let _e673 = storedDepth[3u];
        d_9 = step(_e671, _e673);
    }
    let _e675 = a_4;
    let _e676 = b_3;
    let _e678 = f_5[0u];
    let _e680 = c_7;
    let _e681 = d_9;
    let _e683 = f_5[0u];
    let _e686 = f_5[1u];
    let _e688 = (*setting);
    return mix(mix(mix(_e675, _e676, _e678), mix(_e680, _e681, _e683), _e686), 1f, fract(_e688));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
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
    var local_28: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e382 = (*v_6);
    let _e383 = (*l_2);
    param_174 = (_e382 + _e383);
    let _e385 = (*n_12);
    param_175 = _e385;
    let _e386 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    h_4 = _e386;
    let _e387 = (*n_12);
    let _e388 = (*l_2);
    nl_2 = clamp(dot(_e387, _e388), 0f, 1f);
    let _e391 = (*n_12);
    let _e392 = (*v_6);
    nv_2 = clamp(dot(_e391, _e392), 0f, 1f);
    let _e395 = (*n_12);
    let _e396 = h_4;
    nh_1 = clamp(dot(_e395, _e396), 0f, 1f);
    let _e399 = (*v_6);
    let _e400 = h_4;
    vh_1 = clamp(dot(_e399, _e400), 0f, 1f);
    let _e403 = (*roughness_6);
    let _e404 = (*roughness_6);
    alpha = (_e403 * _e404);
    let _e406 = alpha;
    let _e407 = alpha;
    a2_1 = (_e406 * _e407);
    let _e409 = nh_1;
    let _e410 = nh_1;
    let _e413 = a2_1;
    let _e414 = nh_1;
    let _e416 = nh_1;
    f_6 = ((1f - (_e409 * _e410)) + ((_e413 * _e414) * _e416));
    let _e419 = a2_1;
    let _e420 = f_6;
    let _e422 = f_6;
    distribution = (_e419 / ((3.1415927f * _e420) * _e422));
    let _e425 = nl_2;
    let _e426 = nv_2;
    let _e427 = nv_2;
    let _e429 = a2_1;
    let _e432 = a2_1;
    let _e436 = nv_2;
    let _e437 = nl_2;
    let _e438 = nl_2;
    let _e440 = a2_1;
    let _e443 = a2_1;
    smith_1 = ((_e425 * sqrt((((_e426 * _e427) * (1f - _e429)) + _e432))) + (_e436 * sqrt((((_e437 * _e438) * (1f - _e440)) + _e443))));
    let _e448 = smith_1;
    if (_e448 > 0f) {
        let _e450 = (*highlight_1);
        let _e451 = distribution;
        let _e453 = smith_1;
        local_28 = ((_e450 * _e451) * (0.5f / _e453));
    } else {
        local_28 = 0f;
    }
    let _e456 = local_28;
    specular = _e456;
    let _e457 = vh_1;
    schlick_1 = pow((1f - _e457), 5f);
    let _e460 = (*base_4);
    let _e463 = specular;
    let _e465 = schlick_1;
    dielectric = mix((_e460 / vec3(3.1415927f)), vec3(_e463), vec3((1f * (0.04f + (0.96f * _e465)))));
    let _e471 = (*base_4);
    let _e472 = schlick_1;
    let _e475 = specular;
    metal = (mix(_e471, vec3<f32>(1f, 1f, 1f), vec3(_e472)) * _e475);
    let _e477 = nl_2;
    let _e479 = dielectric;
    let _e480 = metal;
    let _e481 = (*metallic_3);
    return (mix(_e479, _e480, vec3(_e481)) * (3.1415927f * _e477));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e362 = (*scatter)[0u];
    let _e364 = (*scatter)[1u];
    let _e366 = (*scatter)[2u];
    mostScatter = max(_e362, max(_e364, _e366));
    let _e369 = (*shadow_1);
    let _e372 = mostScatter;
    let _e373 = (*scatter);
    return pow(vec3(max(_e369, 0.00001f)), clamp((vec3(_e372) / max(_e373, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;

    let _e380 = (*v_7);
    let _e381 = (*l_3);
    param_176 = (_e380 + _e381);
    let _e383 = (*n_13);
    param_177 = _e383;
    let _e384 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    h_5 = _e384;
    let _e385 = (*n_13);
    let _e386 = (*l_3);
    let _e389 = (*smoothNormal);
    let _e390 = (*l_3);
    let _e393 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e385, _e386)), vec3(dot(_e389, _e390)), min((_e393 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e397 = facing_1;
    let _e398 = (*scatter_1);
    let _e400 = (*scatter_1);
    wrapLight = clamp(((_e397 + _e398) / (vec3(1f) + _e400)), vec3(0f), vec3(1f));
    let _e407 = wrapLight;
    let _e409 = (*scatter_1);
    let _e413 = (*scatter_1);
    let _e417 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e407, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e409)) * (vec3(2f) + _e413)) / (vec3(2f) + (_e417 * 2f)));
    let _e422 = (*v_7);
    let _e423 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e422, _e423), 0f, 1f)), 5f))));
    let _e431 = (*base_5);
    let _e432 = fresnel;
    let _e435 = wrapDiffuse;
    param_178 = vec3<f32>(0f, 0f, 0f);
    param_179 = 0f;
    let _e437 = (*roughness_7);
    param_180 = _e437;
    let _e438 = (*highlight_2);
    param_181 = _e438;
    let _e439 = (*n_13);
    param_182 = _e439;
    let _e440 = (*v_7);
    param_183 = _e440;
    let _e441 = (*l_3);
    param_184 = _e441;
    let _e442 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
    return (((_e431 * (1f - _e432)) * _e435) + _e442);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e360 = (*width_1);
    let _e362 = (*offset);
    let _e364 = (*offset);
    let _e366 = (*width_1);
    let _e367 = (*width_1);
    return ((0.3989423f / _e360) * exp((((-0.5f * _e362) * _e364) / (_e366 * _e367))));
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
    var light_8: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_187: f32;
    var param_188: f32;
    var edge_3: f32;
    var param_189: f32;
    var param_190: f32;
    var facing_2: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e394 = (*highlight_3);
    (*highlight_3) = (_e394 * 1f);
    let _e396 = (*t_2);
    let _e397 = (*l_4);
    sinL = clamp(dot(_e396, _e397), -1f, 1f);
    let _e400 = (*t_2);
    let _e401 = (*v_8);
    sinV = clamp(dot(_e400, _e401), -1f, 1f);
    let _e404 = sinV;
    let _e406 = sinL;
    cosD = cos((0.5f * abs((asin(_e404) - asin(_e406)))));
    let _e412 = (*l_4);
    let _e413 = sinL;
    let _e414 = (*t_2);
    lAcross = (_e412 - (_e414 * _e413));
    let _e417 = (*v_8);
    let _e418 = sinV;
    let _e419 = (*t_2);
    vAcross = (_e417 - (_e419 * _e418));
    let _e422 = lAcross;
    let _e423 = vAcross;
    let _e425 = lAcross;
    let _e426 = lAcross;
    let _e428 = vAcross;
    let _e429 = vAcross;
    cosPhi = (dot(_e422, _e423) * inverseSqrt(((dot(_e425, _e426) * dot(_e428, _e429)) + 0.000001f)));
    let _e435 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e435)), 0f, 1f));
    let _e440 = (*roughness_8);
    let _e441 = (*roughness_8);
    width_2 = max((_e440 * _e441), 0.03f);
    let _e446 = unnamed.drawFiber[1u];
    scaleLean = _e446;
    let _e447 = sinL;
    let _e448 = sinV;
    sinSum = (_e447 + _e448);
    let _e450 = (*v_8);
    let _e451 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e450, _e451))), 0f, 1f))), 5f);
    let _e459 = (*base_6);
    hairPigment = clamp(_e459, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e461 = (*highlight_3);
    let _e462 = sinSum;
    let _e463 = scaleLean;
    let _e466 = width_2;
    param_185 = _e466;
    param_186 = (_e462 + (2f * _e463));
    let _e467 = strandLobe_u0028_f1_u003b_f1_u003b((&param_185), (&param_186));
    let _e470 = cosHalf;
    let _e472 = grazeWeight;
    light_8 = vec3(((((_e461 * _e467) * 0.25f) * _e470) * (0.0465f + (0.9535f * _e472))));
    let _e477 = cosD;
    let _e479 = cosD;
    bentIndex = ((1.19f / _e477) + (0.36f * _e479));
    let _e482 = cosPhi;
    let _e485 = bentIndex;
    let _e488 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e482)) / _e485)) * _e488);
    let _e490 = cosD;
    let _e491 = h_6;
    let _e492 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e490 * sqrt(clamp((1f - (_e491 * _e492)), 0f, 1f)))), 5f))));
    let _e503 = hairPigment;
    let _e504 = h_6;
    let _e505 = h_6;
    let _e507 = bentIndex;
    let _e508 = bentIndex;
    let _e515 = cosD;
    passOnce = pow(_e503, vec3(((0.5f * sqrt(clamp((1f - ((_e504 * _e505) / (_e507 * _e508))), 0f, 1f))) / _e515)));
    let _e521 = unnamed.drawFiber[0u];
    let _e522 = width_2;
    let _e524 = sinSum;
    let _e525 = scaleLean;
    param_187 = (0.5f * _e522);
    param_188 = (_e524 - _e525);
    let _e527 = strandLobe_u0028_f1_u003b_f1_u003b((&param_187), (&param_188));
    let _e529 = cosPhi;
    let _e534 = passIn;
    let _e536 = passIn;
    let _e538 = passOnce;
    let _e540 = light_8;
    light_8 = (_e540 + (_e538 * ((((_e521 * _e527) * exp(((-3.65f * _e529) - 3.98f))) * _e534) * _e536)));
    let _e542 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e542)), 5f))));
    let _e549 = (*highlight_3);
    let _e550 = width_2;
    let _e552 = sinSum;
    let _e553 = scaleLean;
    param_189 = (2f * _e550);
    param_190 = (_e552 - (4f * _e553));
    let _e556 = strandLobe_u0028_f1_u003b_f1_u003b((&param_189), (&param_190));
    let _e558 = cosPhi;
    let _e563 = edge_3;
    let _e565 = edge_3;
    let _e567 = edge_3;
    let _e570 = hairPigment;
    let _e571 = cosD;
    let _e576 = light_8;
    light_8 = (_e576 + (pow(_e570, vec3((0.8f / _e571))) * (((((_e549 * _e556) * exp(((17f * _e558) - 16.78f))) * _e563) * _e565) * (1f - _e567))));
    let _e578 = vAcross;
    param_191 = _e578;
    let _e579 = (*v_8);
    param_192 = _e579;
    let _e580 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_191), (&param_192));
    facing_2 = _e580;
    let _e581 = facing_2;
    let _e582 = (*l_4);
    wrapLight_1 = clamp(((dot(_e581, _e582) + 1f) * 0.25f), 0f, 1f);
    let _e587 = hairPigment;
    pigmentLuma = max(dot(_e587, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e590 = hairPigment;
    let _e592 = wrapLight_1;
    let _e596 = hairPigment;
    let _e597 = pigmentLuma;
    let _e600 = (*shadow_2);
    let _e605 = light_8;
    light_8 = (_e605 + (((sqrt(_e590) * _e592) / vec3(3.1415927f)) * pow((_e596 / vec3(_e597)), vec3((1f - _e600)))));
    let _e607 = light_8;
    return (max(_e607, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var local_29: vec2<f32>;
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
    var local_30: f32;
    var param_193: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_11: f32;
    var local_31: f32;
    var param_194: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_32: f32;
    var param_195: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_33: f32;
    var param_196: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_34: f32;
    var param_197: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_35: f32;
    var param_198: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_36: f32;
    var param_199: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_37: f32;
    var param_200: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_38: f32;
    var param_201: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_39: f32;
    var param_202: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_40: f32;
    var param_203: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_41: f32;
    var param_204: f32;

    let _e455 = (*i_8);
    let _e458 = unnamed_1.cascadeTexels[_e455];
    texel_4 = _e458;
    let _e461 = unnamed_1.cascadeView[3u];
    count_4 = _e461;
    let _e462 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e462).y);
    let _e468 = unnamed_1.cascadeSettings[1u];
    let _e469 = texel_4;
    let _e470 = size_5;
    let _e473 = size_5;
    radius = max((_e468 / (_e469 * _e470)), (1.5f / _e473));
    let _e476 = (*i_8);
    let _e479 = unnamed_1.cascadeMatrices[_e476];
    m_1 = _e479;
    let _e480 = m_1;
    let _e481 = (*p_6);
    let _e482 = (*n_14);
    let _e483 = texel_4;
    let _e486 = (_e481 + (_e482 * (1.4f * _e483)));
    c_8 = (_e480 * vec4<f32>(_e486.x, _e486.y, _e486.z, 1f));
    let _e492 = m_1;
    let _e493 = (*dpdx_);
    ex = (_e492 * vec4<f32>(_e493.x, _e493.y, _e493.z, 0f)).xyz;
    let _e500 = m_1;
    let _e501 = (*dpdy_);
    ey = (_e500 * vec4<f32>(_e501.x, _e501.y, _e501.z, 0f)).xyz;
    let _e508 = ex;
    ux = (_e508.xy * 0.5f);
    let _e511 = ey;
    uy = (_e511.xy * 0.5f);
    let _e514 = c_8;
    uv_6 = ((_e514.xy * 0.5f) + vec2(0.5f));
    let _e520 = uv_6[1u];
    uv_6[1u] = (1f - _e520);
    let _e524 = ux[1u];
    ux[1u] = -(_e524);
    let _e528 = uy[1u];
    uy[1u] = -(_e528);
    let _e532 = ux[0u];
    let _e534 = uy[1u];
    let _e537 = ux[1u];
    let _e539 = uy[0u];
    det = ((_e532 * _e534) - (_e537 * _e539));
    let _e542 = det;
    if (abs(_e542) > 0.00000000000001f) {
        let _e546 = ex[2u];
        let _e548 = uy[1u];
        let _e551 = ey[2u];
        let _e553 = ux[1u];
        let _e557 = ey[2u];
        let _e559 = ux[0u];
        let _e562 = ex[2u];
        let _e564 = uy[0u];
        let _e568 = det;
        local_29 = (vec2<f32>(((_e546 * _e548) - (_e551 * _e553)), ((_e557 * _e559) - (_e562 * _e564))) / vec2(_e568));
    } else {
        local_29 = vec2<f32>(0f, 0f);
    }
    let _e571 = local_29;
    slope_1 = _e571;
    let _e572 = radius;
    let _e574 = texel_4;
    let _e576 = size_5;
    let _e578 = (*i_8);
    let _e581 = unnamed_1.cascadeDepths[_e578];
    limit_1 = ((((4f * _e572) * _e574) * _e576) / _e581);
    let _e584 = c_8[2u];
    let _e585 = texel_4;
    let _e587 = (*i_8);
    let _e590 = unnamed_1.cascadeDepths[_e587];
    let _e593 = slope_1;
    let _e595 = size_5;
    let _e597 = limit_1;
    z_1 = ((_e584 - ((0.6f * _e585) / _e590)) - min((length(_e593) / _e595), _e597));
    let _e600 = size_5;
    lo_5 = vec2((0.5f / _e600));
    let _e603 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e603);
    v_9 = 0f;
    let _e605 = entersSurface_u0028_();
    lightEnters_1 = _e605;
    let _e606 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e606);
    let _e608 = uv_6;
    let _e609 = offset_1;
    let _e611 = lo_5;
    let _e612 = hi_5;
    q_3 = clamp((_e608 + _e609), _e611, _e612);
    let _e614 = z_1;
    let _e615 = slope_1;
    let _e616 = offset_1;
    let _e618 = limit_1;
    let _e620 = limit_1;
    plane = (_e614 + clamp(dot(_e615, _e616), -(_e618), _e620));
    let _e623 = (*i_8);
    let _e626 = q_3[0u];
    let _e628 = count_4;
    let _e631 = q_3[1u];
    let _e633 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e623) + _e626) / _e628), _e631), 0f);
    d_10 = _e633.x;
    let _e635 = lightEnters_1;
    if _e635 {
        let _e636 = plane;
        let _e637 = d_10;
        let _e639 = (*i_8);
        let _e642 = unnamed_1.cascadeDepths[_e639];
        param_193 = ((_e636 - _e637) * _e642);
        let _e644 = pastOccluder_u0028_f1_u003b((&param_193));
        local_30 = _e644;
    } else {
        let _e645 = plane;
        let _e646 = d_10;
        local_30 = step(_e645, _e646);
    }
    let _e648 = local_30;
    let _e649 = v_9;
    v_9 = (_e649 + _e648);
    let _e651 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e651);
    let _e653 = uv_6;
    let _e654 = offset_2;
    let _e656 = lo_5;
    let _e657 = hi_5;
    q_4 = clamp((_e653 + _e654), _e656, _e657);
    let _e659 = z_1;
    let _e660 = slope_1;
    let _e661 = offset_2;
    let _e663 = limit_1;
    let _e665 = limit_1;
    plane_1 = (_e659 + clamp(dot(_e660, _e661), -(_e663), _e665));
    let _e668 = (*i_8);
    let _e671 = q_4[0u];
    let _e673 = count_4;
    let _e676 = q_4[1u];
    let _e678 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e668) + _e671) / _e673), _e676), 0f);
    d_11 = _e678.x;
    let _e680 = lightEnters_1;
    if _e680 {
        let _e681 = plane_1;
        let _e682 = d_11;
        let _e684 = (*i_8);
        let _e687 = unnamed_1.cascadeDepths[_e684];
        param_194 = ((_e681 - _e682) * _e687);
        let _e689 = pastOccluder_u0028_f1_u003b((&param_194));
        local_31 = _e689;
    } else {
        let _e690 = plane_1;
        let _e691 = d_11;
        local_31 = step(_e690, _e691);
    }
    let _e693 = local_31;
    let _e694 = v_9;
    v_9 = (_e694 + _e693);
    let _e696 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e696);
    let _e698 = uv_6;
    let _e699 = offset_3;
    let _e701 = lo_5;
    let _e702 = hi_5;
    q_5 = clamp((_e698 + _e699), _e701, _e702);
    let _e704 = z_1;
    let _e705 = slope_1;
    let _e706 = offset_3;
    let _e708 = limit_1;
    let _e710 = limit_1;
    plane_2 = (_e704 + clamp(dot(_e705, _e706), -(_e708), _e710));
    let _e713 = (*i_8);
    let _e716 = q_5[0u];
    let _e718 = count_4;
    let _e721 = q_5[1u];
    let _e723 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e713) + _e716) / _e718), _e721), 0f);
    d_12 = _e723.x;
    let _e725 = lightEnters_1;
    if _e725 {
        let _e726 = plane_2;
        let _e727 = d_12;
        let _e729 = (*i_8);
        let _e732 = unnamed_1.cascadeDepths[_e729];
        param_195 = ((_e726 - _e727) * _e732);
        let _e734 = pastOccluder_u0028_f1_u003b((&param_195));
        local_32 = _e734;
    } else {
        let _e735 = plane_2;
        let _e736 = d_12;
        local_32 = step(_e735, _e736);
    }
    let _e738 = local_32;
    let _e739 = v_9;
    v_9 = (_e739 + _e738);
    let _e741 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e741);
    let _e743 = uv_6;
    let _e744 = offset_4;
    let _e746 = lo_5;
    let _e747 = hi_5;
    q_6 = clamp((_e743 + _e744), _e746, _e747);
    let _e749 = z_1;
    let _e750 = slope_1;
    let _e751 = offset_4;
    let _e753 = limit_1;
    let _e755 = limit_1;
    plane_3 = (_e749 + clamp(dot(_e750, _e751), -(_e753), _e755));
    let _e758 = (*i_8);
    let _e761 = q_6[0u];
    let _e763 = count_4;
    let _e766 = q_6[1u];
    let _e768 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e758) + _e761) / _e763), _e766), 0f);
    d_13 = _e768.x;
    let _e770 = lightEnters_1;
    if _e770 {
        let _e771 = plane_3;
        let _e772 = d_13;
        let _e774 = (*i_8);
        let _e777 = unnamed_1.cascadeDepths[_e774];
        param_196 = ((_e771 - _e772) * _e777);
        let _e779 = pastOccluder_u0028_f1_u003b((&param_196));
        local_33 = _e779;
    } else {
        let _e780 = plane_3;
        let _e781 = d_13;
        local_33 = step(_e780, _e781);
    }
    let _e783 = local_33;
    let _e784 = v_9;
    v_9 = (_e784 + _e783);
    let _e786 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e786);
    let _e788 = uv_6;
    let _e789 = offset_5;
    let _e791 = lo_5;
    let _e792 = hi_5;
    q_7 = clamp((_e788 + _e789), _e791, _e792);
    let _e794 = z_1;
    let _e795 = slope_1;
    let _e796 = offset_5;
    let _e798 = limit_1;
    let _e800 = limit_1;
    plane_4 = (_e794 + clamp(dot(_e795, _e796), -(_e798), _e800));
    let _e803 = (*i_8);
    let _e806 = q_7[0u];
    let _e808 = count_4;
    let _e811 = q_7[1u];
    let _e813 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e803) + _e806) / _e808), _e811), 0f);
    d_14 = _e813.x;
    let _e815 = lightEnters_1;
    if _e815 {
        let _e816 = plane_4;
        let _e817 = d_14;
        let _e819 = (*i_8);
        let _e822 = unnamed_1.cascadeDepths[_e819];
        param_197 = ((_e816 - _e817) * _e822);
        let _e824 = pastOccluder_u0028_f1_u003b((&param_197));
        local_34 = _e824;
    } else {
        let _e825 = plane_4;
        let _e826 = d_14;
        local_34 = step(_e825, _e826);
    }
    let _e828 = local_34;
    let _e829 = v_9;
    v_9 = (_e829 + _e828);
    let _e831 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e831);
    let _e833 = uv_6;
    let _e834 = offset_6;
    let _e836 = lo_5;
    let _e837 = hi_5;
    q_8 = clamp((_e833 + _e834), _e836, _e837);
    let _e839 = z_1;
    let _e840 = slope_1;
    let _e841 = offset_6;
    let _e843 = limit_1;
    let _e845 = limit_1;
    plane_5 = (_e839 + clamp(dot(_e840, _e841), -(_e843), _e845));
    let _e848 = (*i_8);
    let _e851 = q_8[0u];
    let _e853 = count_4;
    let _e856 = q_8[1u];
    let _e858 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e848) + _e851) / _e853), _e856), 0f);
    d_15 = _e858.x;
    let _e860 = lightEnters_1;
    if _e860 {
        let _e861 = plane_5;
        let _e862 = d_15;
        let _e864 = (*i_8);
        let _e867 = unnamed_1.cascadeDepths[_e864];
        param_198 = ((_e861 - _e862) * _e867);
        let _e869 = pastOccluder_u0028_f1_u003b((&param_198));
        local_35 = _e869;
    } else {
        let _e870 = plane_5;
        let _e871 = d_15;
        local_35 = step(_e870, _e871);
    }
    let _e873 = local_35;
    let _e874 = v_9;
    v_9 = (_e874 + _e873);
    let _e876 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e876);
    let _e878 = uv_6;
    let _e879 = offset_7;
    let _e881 = lo_5;
    let _e882 = hi_5;
    q_9 = clamp((_e878 + _e879), _e881, _e882);
    let _e884 = z_1;
    let _e885 = slope_1;
    let _e886 = offset_7;
    let _e888 = limit_1;
    let _e890 = limit_1;
    plane_6 = (_e884 + clamp(dot(_e885, _e886), -(_e888), _e890));
    let _e893 = (*i_8);
    let _e896 = q_9[0u];
    let _e898 = count_4;
    let _e901 = q_9[1u];
    let _e903 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e893) + _e896) / _e898), _e901), 0f);
    d_16 = _e903.x;
    let _e905 = lightEnters_1;
    if _e905 {
        let _e906 = plane_6;
        let _e907 = d_16;
        let _e909 = (*i_8);
        let _e912 = unnamed_1.cascadeDepths[_e909];
        param_199 = ((_e906 - _e907) * _e912);
        let _e914 = pastOccluder_u0028_f1_u003b((&param_199));
        local_36 = _e914;
    } else {
        let _e915 = plane_6;
        let _e916 = d_16;
        local_36 = step(_e915, _e916);
    }
    let _e918 = local_36;
    let _e919 = v_9;
    v_9 = (_e919 + _e918);
    let _e921 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e921);
    let _e923 = uv_6;
    let _e924 = offset_8;
    let _e926 = lo_5;
    let _e927 = hi_5;
    q_10 = clamp((_e923 + _e924), _e926, _e927);
    let _e929 = z_1;
    let _e930 = slope_1;
    let _e931 = offset_8;
    let _e933 = limit_1;
    let _e935 = limit_1;
    plane_7 = (_e929 + clamp(dot(_e930, _e931), -(_e933), _e935));
    let _e938 = (*i_8);
    let _e941 = q_10[0u];
    let _e943 = count_4;
    let _e946 = q_10[1u];
    let _e948 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e938) + _e941) / _e943), _e946), 0f);
    d_17 = _e948.x;
    let _e950 = lightEnters_1;
    if _e950 {
        let _e951 = plane_7;
        let _e952 = d_17;
        let _e954 = (*i_8);
        let _e957 = unnamed_1.cascadeDepths[_e954];
        param_200 = ((_e951 - _e952) * _e957);
        let _e959 = pastOccluder_u0028_f1_u003b((&param_200));
        local_37 = _e959;
    } else {
        let _e960 = plane_7;
        let _e961 = d_17;
        local_37 = step(_e960, _e961);
    }
    let _e963 = local_37;
    let _e964 = v_9;
    v_9 = (_e964 + _e963);
    let _e966 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e966);
    let _e968 = uv_6;
    let _e969 = offset_9;
    let _e971 = lo_5;
    let _e972 = hi_5;
    q_11 = clamp((_e968 + _e969), _e971, _e972);
    let _e974 = z_1;
    let _e975 = slope_1;
    let _e976 = offset_9;
    let _e978 = limit_1;
    let _e980 = limit_1;
    plane_8 = (_e974 + clamp(dot(_e975, _e976), -(_e978), _e980));
    let _e983 = (*i_8);
    let _e986 = q_11[0u];
    let _e988 = count_4;
    let _e991 = q_11[1u];
    let _e993 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e983) + _e986) / _e988), _e991), 0f);
    d_18 = _e993.x;
    let _e995 = lightEnters_1;
    if _e995 {
        let _e996 = plane_8;
        let _e997 = d_18;
        let _e999 = (*i_8);
        let _e1002 = unnamed_1.cascadeDepths[_e999];
        param_201 = ((_e996 - _e997) * _e1002);
        let _e1004 = pastOccluder_u0028_f1_u003b((&param_201));
        local_38 = _e1004;
    } else {
        let _e1005 = plane_8;
        let _e1006 = d_18;
        local_38 = step(_e1005, _e1006);
    }
    let _e1008 = local_38;
    let _e1009 = v_9;
    v_9 = (_e1009 + _e1008);
    let _e1011 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1011);
    let _e1013 = uv_6;
    let _e1014 = offset_10;
    let _e1016 = lo_5;
    let _e1017 = hi_5;
    q_12 = clamp((_e1013 + _e1014), _e1016, _e1017);
    let _e1019 = z_1;
    let _e1020 = slope_1;
    let _e1021 = offset_10;
    let _e1023 = limit_1;
    let _e1025 = limit_1;
    plane_9 = (_e1019 + clamp(dot(_e1020, _e1021), -(_e1023), _e1025));
    let _e1028 = (*i_8);
    let _e1031 = q_12[0u];
    let _e1033 = count_4;
    let _e1036 = q_12[1u];
    let _e1038 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1028) + _e1031) / _e1033), _e1036), 0f);
    d_19 = _e1038.x;
    let _e1040 = lightEnters_1;
    if _e1040 {
        let _e1041 = plane_9;
        let _e1042 = d_19;
        let _e1044 = (*i_8);
        let _e1047 = unnamed_1.cascadeDepths[_e1044];
        param_202 = ((_e1041 - _e1042) * _e1047);
        let _e1049 = pastOccluder_u0028_f1_u003b((&param_202));
        local_39 = _e1049;
    } else {
        let _e1050 = plane_9;
        let _e1051 = d_19;
        local_39 = step(_e1050, _e1051);
    }
    let _e1053 = local_39;
    let _e1054 = v_9;
    v_9 = (_e1054 + _e1053);
    let _e1056 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1056);
    let _e1058 = uv_6;
    let _e1059 = offset_11;
    let _e1061 = lo_5;
    let _e1062 = hi_5;
    q_13 = clamp((_e1058 + _e1059), _e1061, _e1062);
    let _e1064 = z_1;
    let _e1065 = slope_1;
    let _e1066 = offset_11;
    let _e1068 = limit_1;
    let _e1070 = limit_1;
    plane_10 = (_e1064 + clamp(dot(_e1065, _e1066), -(_e1068), _e1070));
    let _e1073 = (*i_8);
    let _e1076 = q_13[0u];
    let _e1078 = count_4;
    let _e1081 = q_13[1u];
    let _e1083 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1073) + _e1076) / _e1078), _e1081), 0f);
    d_20 = _e1083.x;
    let _e1085 = lightEnters_1;
    if _e1085 {
        let _e1086 = plane_10;
        let _e1087 = d_20;
        let _e1089 = (*i_8);
        let _e1092 = unnamed_1.cascadeDepths[_e1089];
        param_203 = ((_e1086 - _e1087) * _e1092);
        let _e1094 = pastOccluder_u0028_f1_u003b((&param_203));
        local_40 = _e1094;
    } else {
        let _e1095 = plane_10;
        let _e1096 = d_20;
        local_40 = step(_e1095, _e1096);
    }
    let _e1098 = local_40;
    let _e1099 = v_9;
    v_9 = (_e1099 + _e1098);
    let _e1101 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1101);
    let _e1103 = uv_6;
    let _e1104 = offset_12;
    let _e1106 = lo_5;
    let _e1107 = hi_5;
    q_14 = clamp((_e1103 + _e1104), _e1106, _e1107);
    let _e1109 = z_1;
    let _e1110 = slope_1;
    let _e1111 = offset_12;
    let _e1113 = limit_1;
    let _e1115 = limit_1;
    plane_11 = (_e1109 + clamp(dot(_e1110, _e1111), -(_e1113), _e1115));
    let _e1118 = (*i_8);
    let _e1121 = q_14[0u];
    let _e1123 = count_4;
    let _e1126 = q_14[1u];
    let _e1128 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1118) + _e1121) / _e1123), _e1126), 0f);
    d_21 = _e1128.x;
    let _e1130 = lightEnters_1;
    if _e1130 {
        let _e1131 = plane_11;
        let _e1132 = d_21;
        let _e1134 = (*i_8);
        let _e1137 = unnamed_1.cascadeDepths[_e1134];
        param_204 = ((_e1131 - _e1132) * _e1137);
        let _e1139 = pastOccluder_u0028_f1_u003b((&param_204));
        local_41 = _e1139;
    } else {
        let _e1140 = plane_11;
        let _e1141 = d_21;
        local_41 = step(_e1140, _e1141);
    }
    let _e1143 = local_41;
    let _e1144 = v_9;
    v_9 = (_e1144 + _e1143);
    let _e1146 = v_9;
    return (_e1146 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_10: f32;
    var param_205: i32;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_42: f32;
    var local_43: f32;
    var param_210: i32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;

    let _e382 = (*p_7);
    let _e384 = unnamed.camera;
    let _e388 = unnamed_1.cascadeView;
    depth = dot((_e382 - _e384.xyz), _e388.xyz);
    let _e393 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e393);
    let _e397 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e397;
    i_9 = 0i;
    loop {
        let _e398 = i_9;
        if (_e398 < 4i) {
            let _e400 = i_9;
            let _e401 = count_5;
            if (_e400 >= _e401) {
                break;
            }
            let _e403 = i_9;
            let _e406 = unnamed_1.cascadeSplits[_e403];
            split = _e406;
            let _e407 = depth;
            let _e408 = split;
            if (_e407 <= _e408) {
                let _e410 = i_9;
                param_205 = _e410;
                let _e411 = (*p_7);
                param_206 = _e411;
                let _e412 = (*n_15);
                param_207 = _e412;
                let _e413 = (*dpdx_1);
                param_208 = _e413;
                let _e414 = (*dpdy_1);
                param_209 = _e414;
                let _e415 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                v_10 = _e415;
                let _e416 = split;
                let _e417 = previous_1;
                let _e421 = unnamed_1.cascadeSettings[0u];
                band = ((_e416 - _e417) * _e421);
                let _e423 = band;
                if (_e423 > 0f) {
                    let _e425 = split;
                    let _e426 = band;
                    let _e428 = split;
                    let _e429 = depth;
                    local_42 = smoothstep((_e425 - _e426), _e428, _e429);
                } else {
                    local_42 = 0f;
                }
                let _e431 = local_42;
                f_7 = _e431;
                let _e432 = f_7;
                if (_e432 > 0f) {
                    let _e434 = v_10;
                    let _e435 = i_9;
                    let _e437 = count_5;
                    if ((_e435 + 1i) < _e437) {
                        let _e439 = i_9;
                        param_210 = (_e439 + 1i);
                        let _e441 = (*p_7);
                        param_211 = _e441;
                        let _e442 = (*n_15);
                        param_212 = _e442;
                        let _e443 = (*dpdx_1);
                        param_213 = _e443;
                        let _e444 = (*dpdy_1);
                        param_214 = _e444;
                        let _e445 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214));
                        local_43 = _e445;
                    } else {
                        local_43 = 1f;
                    }
                    let _e446 = local_43;
                    let _e447 = f_7;
                    v_10 = mix(_e434, _e446, _e447);
                }
                let _e449 = v_10;
                return _e449;
            }
            let _e450 = split;
            previous_1 = _e450;
            continue;
        } else {
            break;
        }
        continuing {
            let _e451 = i_9;
            i_9 = (_e451 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_44: f32;
    var param_215: f32;

    let _e364 = (*uv_7);
    let _e365 = textureSample(shadowMapTexture, shadowMapSampler, _e364);
    d_22 = _e365.x;
    let _e367 = entersSurface_u0028_();
    if _e367 {
        let _e368 = (*z_2);
        let _e369 = d_22;
        let _e371 = (*range_1);
        param_215 = ((_e368 - _e369) * _e371);
        let _e373 = pastOccluder_u0028_f1_u003b((&param_215));
        local_44 = _e373;
    } else {
        let _e374 = (*z_2);
        let _e375 = d_22;
        local_44 = step(_e374, _e375);
    }
    let _e377 = local_44;
    return _e377;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_23: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_11: f32;
    var param_216: f32;
    var param_217: vec2<f32>;
    var param_218: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_219: f32;
    var param_220: vec2<f32>;
    var param_221: f32;
    var param_222: f32;
    var param_223: vec2<f32>;
    var param_224: f32;
    var param_225: f32;
    var param_226: vec2<f32>;
    var param_227: f32;
    var param_228: f32;
    var param_229: vec2<f32>;
    var param_230: f32;
    var phi_583_: bool;
    var phi_590_: bool;

    let _e382 = (*p_8);
    let _e384 = (*p_8);
    edge_4 = min(_e382.xy, (vec2(1f) - _e384.xy));
    let _e390 = edge_4[0u];
    let _e392 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e390, _e392));
    let _e395 = fade_1;
    let _e396 = (_e395 == 0f);
    phi_583_ = _e396;
    if !(_e396) {
        let _e399 = (*p_8)[2u];
        phi_583_ = (_e399 < 0f);
    }
    let _e402 = phi_583_;
    phi_590_ = _e402;
    if !(_e402) {
        let _e405 = (*p_8)[2u];
        phi_590_ = (_e405 > 1f);
    }
    let _e408 = phi_590_;
    if _e408 {
        return 1f;
    }
    let _e409 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e409)));
    let _e415 = (*p_8)[2u];
    z_3 = (_e415 - 0.00024f);
    range_2 = 0f;
    let _e420 = unnamed.drawLightProjection[0][2u];
    let _e424 = unnamed.drawLightProjection[1][2u];
    let _e428 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e420, _e424, _e428)), 0.000001f));
    let _e433 = z_3;
    param_216 = _e433;
    let _e434 = (*p_8);
    param_217 = _e434.xy;
    let _e436 = range_2;
    param_218 = _e436;
    let _e437 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    v_11 = _e437;
    let _e438 = d_23;
    a_5 = (_e438 * vec2<f32>(0.53f, 1.23f));
    let _e440 = d_23;
    b_4 = (_e440 * vec2<f32>(1.23f, -0.53f));
    let _e442 = (*p_8);
    let _e444 = a_5;
    let _e446 = z_3;
    param_219 = _e446;
    param_220 = (_e442.xy + _e444);
    let _e447 = range_2;
    param_221 = _e447;
    let _e448 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    let _e449 = (*p_8);
    let _e451 = a_5;
    let _e453 = z_3;
    param_222 = _e453;
    param_223 = (_e449.xy - _e451);
    let _e454 = range_2;
    param_224 = _e454;
    let _e455 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
    let _e457 = v_11;
    v_11 = (_e457 + (_e448 + _e455));
    let _e459 = (*p_8);
    let _e461 = b_4;
    let _e463 = z_3;
    param_225 = _e463;
    param_226 = (_e459.xy + _e461);
    let _e464 = range_2;
    param_227 = _e464;
    let _e465 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_225), (&param_226), (&param_227));
    let _e466 = (*p_8);
    let _e468 = b_4;
    let _e470 = z_3;
    param_228 = _e470;
    param_229 = (_e466.xy - _e468);
    let _e471 = range_2;
    param_230 = _e471;
    let _e472 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_228), (&param_229), (&param_230));
    let _e474 = v_11;
    v_11 = (_e474 + (_e465 + _e472));
    let _e476 = v_11;
    let _e478 = fade_1;
    return mix(1f, (_e476 * 0.2f), _e478);
}

fn smokeSun_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var at_11: f32;
    var uv_8: vec2<f32>;
    var a_6: vec2<i32>;
    var side_4: vec2<i32>;
    var corner_1: vec2<i32>;
    var f_8: vec2<f32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_16: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_45: f32;
    var local_46: f32;
    var param_231: vec4<f32>;
    var param_232: vec4<f32>;
    var param_233: f32;
    var phi_2485_: bool;
    var phi_2524_: bool;
    var phi_2535_: bool;

    phi_2485_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e380 = unnamed_1.smokeMap[3i][2u];
        phi_2485_ = (_e380 < 0.5f);
    }
    let _e383 = phi_2485_;
    if _e383 {
        return 1f;
    }
    let _e386 = unnamed_1.smokeMap[2i];
    let _e387 = (*p_9);
    at_11 = dot(_e386, vec4<f32>(_e387.x, _e387.y, _e387.z, 1f));
    let _e395 = unnamed_1.smokeMap[0i];
    let _e396 = (*p_9);
    let _e404 = unnamed_1.smokeMap[1i];
    let _e405 = (*p_9);
    uv_8 = vec2<f32>(dot(_e395, vec4<f32>(_e396.x, _e396.y, _e396.z, 1f)), dot(_e404, vec4<f32>(_e405.x, _e405.y, _e405.z, 1f)));
    let _e412 = at_11;
    let _e413 = (_e412 <= 0f);
    phi_2524_ = _e413;
    if !(_e413) {
        let _e415 = uv_8;
        phi_2524_ = any((_e415 < vec2<f32>(0f, 0f)));
    }
    let _e419 = phi_2524_;
    phi_2535_ = _e419;
    if !(_e419) {
        let _e421 = uv_8;
        let _e425 = unnamed_1.smokeMap[3i][1u];
        phi_2535_ = any((_e421 >= vec2((_e425 - 1f))));
    }
    let _e431 = phi_2535_;
    if _e431 {
        return 1f;
    }
    let _e432 = uv_8;
    a_6 = vec2<i32>(_e432);
    side_4 = vec2<i32>(2i, 1i);
    let _e437 = unnamed_1.smokeMap[3i][0u];
    let _e440 = a_6;
    let _e441 = side_4;
    corner_1 = (vec2<i32>(i32(_e437), 0i) + (_e440 * _e441));
    let _e444 = uv_8;
    let _e445 = a_6;
    f_8 = (_e444 - vec2<f32>(_e445));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e448 = n_16;
        if (_e448 < 4i) {
            let _e450 = n_16;
            let _e452 = n_16;
            smokeStep_1 = vec2<i32>((_e450 & 1i), (_e452 >> u32(1i)));
            let _e456 = corner_1;
            let _e457 = smokeStep_1;
            let _e458 = side_4;
            texel_5 = (_e456 + (_e457 * _e458));
            let _e462 = smokeStep_1[0u];
            if (_e462 == 1i) {
                let _e465 = f_8[0u];
                local_45 = _e465;
            } else {
                let _e467 = f_8[0u];
                local_45 = (1f - _e467);
            }
            let _e469 = local_45;
            let _e471 = smokeStep_1[1u];
            if (_e471 == 1i) {
                let _e474 = f_8[1u];
                local_46 = _e474;
            } else {
                let _e476 = f_8[1u];
                local_46 = (1f - _e476);
            }
            let _e478 = local_46;
            share_2 = (_e469 * _e478);
            let _e480 = share_2;
            let _e481 = texel_5;
            let _e482 = textureLoad(localLightDataTexture, _e481, 0i);
            let _e484 = smokeNear_2;
            smokeNear_2 = (_e484 + (_e482 * _e480));
            let _e486 = share_2;
            let _e487 = texel_5;
            let _e489 = textureLoad(localLightDataTexture, (_e487 + vec2<i32>(1i, 0i)), 0i);
            let _e491 = smokeFar_2;
            smokeFar_2 = (_e491 + (_e489 * _e486));
            continue;
        } else {
            break;
        }
        continuing {
            let _e493 = n_16;
            n_16 = (_e493 + 1i);
        }
    }
    let _e495 = smokeNear_2;
    param_231 = _e495;
    let _e496 = smokeFar_2;
    param_232 = _e496;
    let _e497 = at_11;
    param_233 = _e497;
    let _e498 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_231), (&param_232), (&param_233));
    return _e498;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_10: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_12: vec2<f32>;
    var side_5: vec2<f32>;
    var inside_5: f32;
    var light_9: f32;
    var texel_6: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_47: f32;
    var phi_2221_: bool;
    var phi_2228_: bool;
    var phi_2235_: bool;

    phi_2221_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e374 = (*layer_4)[1u];
        phi_2221_ = (_e374 <= 0f);
    }
    let _e377 = phi_2221_;
    phi_2228_ = _e377;
    if !(_e377) {
        let _e380 = (*map)[3u];
        phi_2228_ = (_e380 <= 0f);
    }
    let _e383 = phi_2228_;
    phi_2235_ = _e383;
    if !(_e383) {
        let _e386 = (*l_5)[1u];
        phi_2235_ = (_e386 <= 0.01f);
    }
    let _e389 = phi_2235_;
    if _e389 {
        return 1f;
    }
    let _e391 = (*p_10)[1u];
    let _e393 = (*layer_4)[0u];
    let _e396 = (*layer_4)[1u];
    h_7 = max(((_e391 - _e393) / _e396), 0f);
    let _e399 = h_7;
    if (_e399 >= 1f) {
        return 1f;
    }
    let _e401 = (*p_10);
    let _e403 = (*l_5);
    let _e406 = (*layer_4)[0u];
    let _e408 = (*p_10)[1u];
    let _e411 = (*l_5)[1u];
    let _e415 = (*layer_4);
    let _e419 = (*map)[0u];
    at_12 = ((((_e401.xz + (_e403.xz * ((_e406 - _e408) / _e411))) - _e415.zw) * _e419) - vec2(0.5f));
    let _e423 = at_12;
    side_5 = abs(((_e423 / vec2(127.5f)) - vec2(1f)));
    let _e430 = side_5[0u];
    let _e432 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e430, _e432)));
    let _e437 = (*map)[2u];
    light_9 = _e437;
    let _e438 = inside_5;
    if (_e438 > 0f) {
        let _e440 = at_12;
        let _e443 = (*map)[1u];
        texel_6 = (vec2<i32>(_e440) + vec2<i32>(i32(_e443), 0i));
        let _e447 = at_12;
        f_9 = fract(_e447);
        let _e449 = texel_6;
        let _e450 = textureLoad(localLightDataTexture, _e449, 0i);
        let _e451 = texel_6;
        let _e453 = textureLoad(localLightDataTexture, (_e451 + vec2<i32>(1i, 0i)), 0i);
        let _e455 = f_9[0u];
        let _e458 = texel_6;
        let _e460 = textureLoad(localLightDataTexture, (_e458 + vec2<i32>(0i, 1i)), 0i);
        let _e461 = texel_6;
        let _e463 = textureLoad(localLightDataTexture, (_e461 + vec2<i32>(1i, 1i)), 0i);
        let _e465 = f_9[0u];
        let _e469 = f_9[1u];
        depth_1 = mix(mix(_e450, _e453, vec4(_e455)), mix(_e460, _e463, vec4(_e465)), vec4(_e469));
        let _e472 = h_7;
        part_1 = i32((4f * _e472));
        let _e475 = light_9;
        let _e476 = part_1;
        let _e478 = depth_1[_e476];
        let _e479 = part_1;
        if (_e479 < 3i) {
            let _e481 = part_1;
            let _e484 = depth_1[(_e481 + 1i)];
            local_47 = _e484;
        } else {
            local_47 = 0f;
        }
        let _e485 = local_47;
        let _e486 = h_7;
        let _e492 = inside_5;
        light_9 = mix(_e475, exp(-(mix(_e478, _e485, fract((4f * _e486))))), _e492);
    }
    let _e494 = light_9;
    let _e496 = (*map)[3u];
    return mix(1f, _e494, _e496);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var clouds: f32;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec4<f32>;
    var param_239: vec4<f32>;
    var param_240: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var b_5: vec3<f32>;
    var local_48: vec3<f32>;
    var lightEnters_2: bool;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var mapped: f32;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var local_49: f32;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec2<f32>;
    var phi_2924_: bool;

    let _e404 = unnamed.sun;
    param_234 = _e404.xyz;
    param_235 = vec3<f32>(0f, 0f, 0f);
    let _e406 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_234), (&param_235));
    l_6 = _e406;
    let _e407 = world;
    param_236 = _e407;
    let _e408 = l_6;
    param_237 = _e408;
    let _e410 = unnamed_1.cloudLayer;
    param_238 = _e410;
    let _e412 = unnamed_1.cloudMap;
    param_239 = _e412;
    let _e413 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_236), (&param_237), (&param_238), (&param_239));
    clouds = _e413;
    let _e414 = world;
    let _e415 = smokeBall;
    let _e419 = smokeBall[3u];
    let _e420 = l_6;
    param_240 = ((_e414 + _e415.xyz) + (_e420 * _e419));
    let _e423 = smokeSun_u0028_vf3_u003b((&param_240));
    let _e424 = clouds;
    clouds = (_e424 * _e423);
    let _e428 = unnamed.drawLayers[2u];
    if (_e428 > 0.5f) {
        let _e430 = clouds;
        return _e430;
    }
    phi_2924_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e434 = unnamed_1.cascadeView[3u];
        phi_2924_ = (_e434 < 0.5f);
    }
    let _e437 = phi_2924_;
    if _e437 {
        let _e439 = unnamed.drawLightProjection;
        let _e440 = world;
        let _e441 = surfaceNormal;
        let _e443 = (_e440 + (_e441 * 0.022f));
        shadowCoord = (_e439 * vec4<f32>(_e443.x, _e443.y, _e443.z, 1f)).xyz;
        let _e450 = shadowCoord;
        let _e454 = ((_e450.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e454.x;
        shadowCoord[1u] = _e454.y;
        let _e459 = entersSurface_u0028_();
        if _e459 {
            let _e461 = unnamed.drawLightProjection;
            let _e462 = world;
            let _e463 = shadowOffset;
            let _e464 = (_e462 + _e463);
            param_241 = (((_e461 * vec4<f32>(_e464.x, _e464.y, _e464.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e473 = visibility_u0028_vf3_u003b((&param_241));
            let _e474 = clouds;
            return (_e473 * _e474);
        }
        let _e476 = (*through);
        if (_e476 > 0f) {
            let _e478 = shadowCoord;
            let _e480 = unnamed.drawLightProjection;
            let _e481 = l_6;
            let _e482 = (*through);
            let _e483 = (_e481 * _e482);
            param_242 = (_e478 + ((_e480 * vec4<f32>(_e483.x, _e483.y, _e483.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e492 = visibility_u0028_vf3_u003b((&param_242));
            let _e493 = clouds;
            return (_e492 * _e493);
        }
        let _e495 = shadowCoord;
        param_243 = _e495;
        let _e496 = visibility_u0028_vf3_u003b((&param_243));
        let _e497 = clouds;
        return (_e496 * _e497);
    }
    let _e499 = (*n_17);
    let _e500 = l_6;
    if (dot(_e499, _e500) < 0f) {
        let _e503 = (*n_17);
        local_48 = -(_e503);
    } else {
        let _e505 = (*n_17);
        local_48 = _e505;
    }
    let _e506 = local_48;
    b_5 = _e506;
    let _e507 = entersSurface_u0028_();
    lightEnters_2 = _e507;
    let _e508 = lightEnters_2;
    if _e508 {
        let _e509 = world;
        let _e510 = shadowOffset;
        param_244 = (_e509 + _e510);
        let _e512 = l_6;
        param_245 = _e512;
        let _e513 = (*dpdx_2);
        param_246 = _e513;
        let _e514 = (*dpdy_2);
        param_247 = _e514;
        let _e515 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_244), (&param_245), (&param_246), (&param_247));
        let _e516 = clouds;
        return (_e515 * _e516);
    }
    let _e518 = (*through);
    if (_e518 > 0f) {
        let _e520 = world;
        let _e521 = l_6;
        let _e522 = (*through);
        param_248 = (_e520 + (_e521 * _e522));
        let _e525 = b_5;
        param_249 = _e525;
        let _e526 = (*dpdx_2);
        param_250 = _e526;
        let _e527 = (*dpdy_2);
        param_251 = _e527;
        let _e528 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_248), (&param_249), (&param_250), (&param_251));
        let _e529 = clouds;
        return (_e528 * _e529);
    }
    let _e531 = world;
    param_252 = _e531;
    let _e532 = b_5;
    param_253 = _e532;
    let _e533 = (*dpdx_2);
    param_254 = _e533;
    let _e534 = (*dpdy_2);
    param_255 = _e534;
    let _e535 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_252), (&param_253), (&param_254), (&param_255));
    let _e536 = clouds;
    return (_e535 * _e536);
}

fn snowTrack_u0028_vf3_u003b(p_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_6: f32;
    var at_13: vec2<f32>;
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
    var level_4: vec2<f32>;
    var local_50: vec2<f32>;

    let _e380 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e380;
    let _e381 = (*p_11);
    let _e386 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e381.xz / vec2(_e386));
    let _e389 = at_13;
    let _e392 = unnamed_1.snowTracks[0i];
    inside_6 = (_e389 - _e392.xy);
    let _e395 = inside_6;
    let _e396 = side_6;
    let _e397 = inside_6;
    border = min(_e395, (vec2(_e396) - _e397));
    let _e402 = border[0u];
    let _e404 = border[1u];
    if (min(_e402, _e404) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e407 = at_13;
    center_1 = floor(_e407);
    let _e409 = at_13;
    let _e410 = center_1;
    f_10 = (_e409 - _e410);
    let _e413 = f_10[0u];
    let _e417 = f_10[0u];
    let _e421 = f_10[0u];
    let _e424 = f_10[0u];
    let _e426 = f_10[0u];
    let _e430 = f_10[0u];
    let _e433 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e413)) * (1f - _e417)), ((0.5f + _e421) - (_e424 * _e426)), ((0.5f * _e430) * _e433));
    let _e437 = f_10[1u];
    let _e441 = f_10[1u];
    let _e445 = f_10[1u];
    let _e448 = f_10[1u];
    let _e450 = f_10[1u];
    let _e454 = f_10[1u];
    let _e457 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e437)) * (1f - _e441)), ((0.5f + _e445) - (_e448 * _e450)), ((0.5f * _e454) * _e457));
    let _e461 = f_10[0u];
    let _e464 = f_10[0u];
    let _e468 = f_10[0u];
    dx = vec3<f32>((_e461 - 1f), (1f - (2f * _e464)), _e468);
    let _e471 = f_10[1u];
    let _e474 = f_10[1u];
    let _e478 = f_10[1u];
    dz = vec3<f32>((_e471 - 1f), (1f - (2f * _e474)), _e478);
    let _e480 = center_1;
    first_3 = (vec2<i32>(_e480) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e484 = z_4;
        if (_e484 < 3i) {
            x_3 = 0i;
            loop {
                let _e486 = x_3;
                if (_e486 < 3i) {
                    let _e488 = first_3;
                    let _e489 = x_3;
                    let _e490 = z_4;
                    let _e493 = side_6;
                    texel_7 = ((_e488 + vec2<i32>(_e489, _e490)) & vec2((i32(_e493) - 1i)));
                    let _e501 = unnamed_1.snowTracks[1i][1u];
                    let _e504 = texel_7[0u];
                    let _e509 = texel_7[1u];
                    let _e511 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e501) + (_e504 >> u32(1i))), _e509), 0i);
                    pair = _e511;
                    let _e513 = texel_7[0u];
                    if ((_e513 & 1i) == 0i) {
                        let _e516 = pair;
                        local_50 = _e516.xy;
                    } else {
                        let _e518 = pair;
                        local_50 = _e518.zw;
                    }
                    let _e520 = local_50;
                    level_4 = _e520;
                    let _e522 = level_4[1u];
                    let _e524 = (*p_11)[1u];
                    if (abs((_e522 - _e524)) > 0.6f) {
                        continue;
                    }
                    let _e529 = level_4[0u];
                    let _e533 = unnamed_1.snowTracks[1i][0u];
                    let _e536 = x_3;
                    let _e538 = dx[_e536];
                    let _e539 = z_4;
                    let _e541 = wz[_e539];
                    let _e543 = x_3;
                    let _e545 = wx[_e543];
                    let _e546 = z_4;
                    let _e548 = dz[_e546];
                    let _e550 = x_3;
                    let _e552 = wx[_e550];
                    let _e553 = z_4;
                    let _e555 = wz[_e553];
                    let _e559 = track;
                    track = (_e559 + (vec3<f32>((_e538 * _e541), (_e545 * _e548), (_e552 * _e555)) * max((_e529 - _e533), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e561 = x_3;
                    x_3 = (_e561 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e563 = z_4;
            z_4 = (_e563 + 1i);
        }
    }
    let _e568 = unnamed_1.snowTracks[0i][2u];
    let _e569 = track;
    let _e572 = (_e569.xy / vec2(_e568));
    track[0u] = _e572.x;
    track[1u] = _e572.y;
    let _e577 = track;
    let _e578 = side_6;
    let _e581 = border[0u];
    let _e583 = border[1u];
    return (_e577 * smoothstep(2f, (0.1f * _e578), min(_e581, _e583)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e360 = (*p_12);
    a_7 = fract((_e360.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e364 = a_7;
    let _e365 = a_7;
    let _e370 = a_7;
    a_7 = (_e370 + vec3(dot(_e364, (_e365.yzx + vec3(33.33f)))));
    let _e374 = a_7[0u];
    let _e376 = a_7[1u];
    let _e379 = a_7[2u];
    return fract(((_e374 + _e376) * _e379));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_266: vec2<f32>;
    var center_2: vec2<f32>;
    var param_267: vec2<f32>;
    var age: f32;
    var d_24: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_51: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e374 = layer_5;
        if (_e374 < 2i) {
            let _e376 = (*xz);
            let _e378 = layer_5;
            let _e381 = layer_5;
            p_13 = ((_e376 * 3.1f) + vec2<f32>((f32(_e378) * 17.3f), (f32(_e381) * 7.9f)));
            let _e386 = p_13;
            cell_3 = floor(_e386);
            let _e388 = cell_3;
            let _e389 = layer_5;
            param_266 = (_e388 + vec2((f32(_e389) * 31f)));
            let _e394 = hash21_u0028_vf2_u003b((&param_266));
            seed = _e394;
            let _e395 = cell_3;
            let _e398 = seed;
            let _e399 = cell_3;
            param_267 = (_e399 + vec2(5.7f));
            let _e402 = hash21_u0028_vf2_u003b((&param_267));
            center_2 = ((_e395 + vec2(0.25f)) + (vec2<f32>(_e398, _e402) * 0.5f));
            let _e406 = (*time);
            let _e408 = seed;
            age = fract(((_e406 * 1.1f) + (_e408 * 7.3f)));
            let _e412 = p_13;
            let _e413 = center_2;
            d_24 = (_e412 - _e413);
            let _e415 = d_24;
            r_4 = length(_e415);
            let _e417 = r_4;
            let _e418 = age;
            ring = (_e417 - (_e418 * 0.45f));
            let _e421 = ring;
            let _e424 = ring;
            let _e426 = ring;
            let _e431 = age;
            wave = ((sin((_e421 * 42f)) * exp(((-(_e424) * _e426) * 160f))) * (1f - _e431));
            let _e434 = r_4;
            if (_e434 > 0.0001f) {
                let _e436 = d_24;
                let _e437 = r_4;
                let _e440 = wave;
                local_51 = ((_e436 / vec2(_e437)) * _e440);
            } else {
                local_51 = vec2<f32>(0f, 0f);
            }
            let _e442 = local_51;
            let _e443 = slope_2;
            slope_2 = (_e443 + _e442);
            continue;
        } else {
            break;
        }
        continuing {
            let _e445 = layer_5;
            layer_5 = (_e445 + 1i);
        }
    }
    let _e447 = slope_2;
    return (_e447 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_268: vec2<f32>;
    var param_269: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<f32>;

    let _e365 = (*p_14);
    q_15 = floor(_e365);
    let _e367 = (*p_14);
    f_11 = fract(_e367);
    let _e369 = f_11;
    let _e370 = f_11;
    let _e372 = f_11;
    f_11 = ((_e369 * _e370) * (vec2(3f) - (_e372 * 2f)));
    let _e377 = q_15;
    param_268 = _e377;
    let _e378 = hash21_u0028_vf2_u003b((&param_268));
    let _e379 = q_15;
    param_269 = (_e379 + vec2<f32>(1f, 0f));
    let _e381 = hash21_u0028_vf2_u003b((&param_269));
    let _e383 = f_11[0u];
    let _e385 = q_15;
    param_270 = (_e385 + vec2<f32>(0f, 1f));
    let _e387 = hash21_u0028_vf2_u003b((&param_270));
    let _e388 = q_15;
    param_271 = (_e388 + vec2<f32>(1f, 1f));
    let _e390 = hash21_u0028_vf2_u003b((&param_271));
    let _e392 = f_11[0u];
    let _e395 = f_11[1u];
    return mix(mix(_e378, _e381, _e383), mix(_e387, _e390, _e392), _e395);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_272: vec3<f32>;
    var cover_2: f32;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: i32;
    var wet: f32;
    var up: f32;
    var level_5: f32;
    var snow: f32;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: i32;
    var puddles: f32;
    var local_52: f32;
    var rings: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_279: vec2<f32>;
    var param_280: vec2<f32>;
    var param_281: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_53: vec2<f32>;
    var param_282: vec2<f32>;
    var param_283: f32;
    var track_1: vec3<f32>;
    var local_54: vec3<f32>;
    var param_284: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_285: vec2<f32>;
    var phi_3784_: bool;

    let _e397 = world;
    param_272 = _e397;
    let _e398 = shelterCover_u0028_vf3_u003b((&param_272));
    boxes = _e398;
    let _e399 = boxes;
    cover_2 = _e399;
    let _e403 = unnamed_1.weatherData[0i][0u];
    let _e407 = unnamed_1.weatherData[1i][0u];
    let _e412 = unnamed_1.weatherData[0i][1u];
    let _e417 = unnamed_1.weatherData[20i][3u];
    if ((((_e403 + _e407) + _e412) + _e417) > 0f) {
        let _e420 = boxes;
        let _e421 = world;
        param_273 = _e421;
        let _e422 = (*geometric);
        param_274 = _e422;
        param_275 = 0i;
        let _e423 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_273), (&param_274), (&param_275));
        cover_2 = max(_e420, _e423);
    }
    let _e428 = unnamed_1.weatherData[0i][0u];
    let _e432 = unnamed_1.weatherData[1i][0u];
    let _e433 = cover_2;
    wet = mix(_e428, _e432, _e433);
    let _e436 = (*geometric)[1u];
    up = clamp(_e436, 0f, 1f);
    let _e438 = up;
    level_5 = smoothstep(0.1f, 0.7f, _e438);
    let _e440 = level_5;
    level_5 = (_e440 * 1f);
    snow = 0f;
    let _e442 = level_5;
    let _e443 = (_e442 > 0f);
    phi_3784_ = _e443;
    if _e443 {
        let _e447 = unnamed_1.weatherData[0i][2u];
        let _e451 = unnamed_1.weatherData[1i][1u];
        phi_3784_ = ((_e447 + _e451) > 0f);
    }
    let _e455 = phi_3784_;
    if _e455 {
        let _e459 = unnamed_1.weatherData[0i][2u];
        let _e463 = unnamed_1.weatherData[1i][1u];
        let _e464 = boxes;
        let _e465 = world;
        param_276 = _e465;
        let _e466 = (*geometric);
        param_277 = _e466;
        param_278 = 1i;
        let _e467 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_276), (&param_277), (&param_278));
        snow = mix(_e459, _e463, max(_e464, _e467));
    }
    if false {
        let _e473 = unnamed_1.weatherData[0i][1u];
        let _e474 = cover_2;
        local_52 = (_e473 * (1f - _e474));
    } else {
        local_52 = 0f;
    }
    let _e477 = local_52;
    puddles = _e477;
    let _e481 = unnamed_1.weatherData[20i][3u];
    let _e482 = cover_2;
    rings = (_e481 * (1f - _e482));
    let _e485 = wet;
    let _e486 = snow;
    let _e488 = puddles;
    if (max(max(_e485, _e486), _e488) <= 0f) {
        return;
    }
    let _e491 = world;
    let _e496 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e491.xz / vec2(max(_e496, 0.001f)));
    let _e500 = xz_1;
    param_279 = _e500;
    let _e501 = noise2_u0028_vf2_u003b((&param_279));
    let _e503 = xz_1;
    param_280 = ((_e503 * 2.7f) + vec2(3.1f));
    let _e507 = noise2_u0028_vf2_u003b((&param_280));
    let _e510 = xz_1;
    param_281 = ((_e510 * 7.3f) + vec2(1.7f));
    let _e514 = noise2_u0028_vf2_u003b((&param_281));
    pattern = (((0.62f * _e501) + (0.26f * _e507)) + (0.12f * _e514));
    let _e517 = wet;
    if (_e517 > 0f) {
        let _e519 = wet;
        let _e520 = up;
        let _e524 = pattern;
        w_2 = ((_e519 * (0.45f + (0.55f * _e520))) * (0.85f + (0.3f * _e524)));
        let _e528 = w_2;
        w_2 = clamp(_e528, 0f, 1f);
        let _e530 = w_2;
        let _e532 = (*metallic_4);
        let _e536 = (*base_7);
        (*base_7) = (_e536 * (1f - ((0.5f * _e530) * (1f - _e532))));
        let _e538 = (*roughness_9);
        let _e539 = (*roughness_9);
        let _e541 = w_2;
        (*roughness_9) = mix(_e538, min(_e539, 0.12f), _e541);
    }
    let _e543 = puddles;
    let _e545 = up;
    if ((_e543 > 0f) && (_e545 > 0.9f)) {
        let _e548 = puddles;
        let _e551 = puddles;
        let _e554 = pattern;
        let _e557 = up;
        water = ((smoothstep(((1f - _e548) - 0.04f), ((1f - _e551) + 0.04f), (1f - _e554)) * smoothstep(0.9f, 0.97f, _e557)) * 0f);
        let _e561 = water;
        let _e563 = (*metallic_4);
        let _e567 = (*base_7);
        (*base_7) = (_e567 * (1f - ((0.35f * _e561) * (1f - _e563))));
        let _e569 = (*metallic_4);
        let _e570 = water;
        (*metallic_4) = mix(_e569, 0f, _e570);
        let _e572 = (*roughness_9);
        let _e573 = water;
        (*roughness_9) = mix(_e572, 0.02f, _e573);
        let _e575 = (*ao_2);
        let _e576 = water;
        (*ao_2) = mix(_e575, 1f, _e576);
        let _e578 = rings;
        if (_e578 > 0f) {
            let _e580 = rings;
            let _e581 = world;
            param_282 = _e581.xz;
            let _e585 = unnamed.camera[3u];
            param_283 = _e585;
            let _e586 = ripples_u0028_vf2_u003b_f1_u003b((&param_282), (&param_283));
            local_53 = (_e586 * _e580);
        } else {
            local_53 = vec2<f32>(0f, 0f);
        }
        let _e588 = local_53;
        slope_3 = _e588;
        let _e589 = (*n_18);
        let _e591 = slope_3[0u];
        let _e594 = slope_3[1u];
        let _e598 = water;
        (*n_18) = normalize(mix(_e589, normalize(vec3<f32>(-(_e591), 1f, -(_e594))), vec3(_e598)));
    }
    let _e602 = snow;
    if (_e602 > 0f) {
        let _e607 = unnamed_1.snowTracks[1i][3u];
        if (_e607 > 0.5f) {
            let _e609 = world;
            param_284 = _e609;
            let _e610 = snowTrack_u0028_vf3_u003b((&param_284));
            local_54 = _e610;
        } else {
            local_54 = vec3<f32>(0f, 0f, 0f);
        }
        let _e611 = local_54;
        track_1 = _e611;
        let _e612 = snow;
        let _e616 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e612 * _e616);
        let _e619 = track_1[2u];
        let _e622 = snow;
        snow = (_e622 * (1f - smoothstep(0.75f, 1f, _e619)));
        let _e624 = level_5;
        let _e625 = snow;
        let _e628 = snow;
        let _e631 = pattern;
        let _e634 = world;
        param_285 = (_e634.xz * 9.1f);
        let _e637 = noise2_u0028_vf2_u003b((&param_285));
        lying = (_e624 * smoothstep(((1f - _e625) - 0.1f), ((1f - _e628) + 0.1f), ((1f - (0.5f * _e631)) - (0.5f * _e637))));
        let _e642 = lying;
        snowCover = _e642;
        let _e643 = (*base_7);
        let _e645 = track_1[2u];
        let _e649 = lying;
        (*base_7) = mix(_e643, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e645))), vec3(_e649));
        let _e652 = (*metallic_4);
        let _e653 = lying;
        (*metallic_4) = mix(_e652, 0f, _e653);
        let _e655 = (*roughness_9);
        let _e656 = lying;
        (*roughness_9) = mix(_e655, 0.7f, _e656);
        let _e658 = (*ao_2);
        let _e659 = lying;
        let _e662 = track_1[2u];
        let _e664 = level_5;
        (*ao_2) = (mix(_e658, 1f, _e659) * (1f - ((0.45f * _e662) * _e664)));
        let _e668 = (*n_18);
        let _e669 = (*geometric);
        let _e670 = lying;
        let _e673 = level_5;
        let _e674 = thickness_1;
        let _e677 = track_1[0u];
        let _e679 = track_1[1u];
        (*n_18) = normalize((mix(_e668, _e669, vec3(_e670)) + (vec3<f32>(_e677, 0f, _e679) * (_e673 * _e674))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;

    let _e365 = coord;
    let _e366 = dpdx(_e365);
    uvX = _e366;
    let _e367 = coord;
    let _e368 = dpdy(_e367);
    uvY = _e368;
    let _e370 = uvX[0u];
    let _e372 = uvY[1u];
    let _e375 = uvX[1u];
    let _e377 = uvY[0u];
    det_1 = ((_e370 * _e372) - (_e375 * _e377));
    let _e380 = (*dpdy_3);
    let _e382 = uvX[0u];
    let _e384 = (*dpdx_3);
    let _e386 = uvY[0u];
    let _e389 = det_1;
    param_286 = (((_e380 * _e382) - (_e384 * _e386)) * select(1f, -1f, (_e389 < 0f)));
    param_287 = vec3<f32>(0f, 1f, 0f);
    let _e393 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_286), (&param_287));
    return _e393;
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
    var local_55: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;

    let _e373 = world;
    let _e374 = dpdx(_e373);
    dx_1 = _e374;
    let _e375 = world;
    let _e376 = dpdy(_e375);
    dy = _e376;
    let _e377 = coord;
    let _e378 = dpdx(_e377);
    uvX_1 = _e378;
    let _e379 = coord;
    let _e380 = dpdy(_e379);
    uvY_1 = _e380;
    let _e382 = uvX_1[0u];
    let _e384 = uvY_1[1u];
    let _e387 = uvX_1[1u];
    let _e389 = uvY_1[0u];
    det_2 = ((_e382 * _e384) - (_e387 * _e389));
    let _e392 = det_2;
    let _e393 = det_2;
    let _e395 = uvX_1;
    let _e396 = uvX_1;
    let _e399 = uvY_1;
    let _e400 = uvY_1;
    if ((_e392 * _e393) <= ((0.0000000001f * dot(_e395, _e396)) * dot(_e399, _e400))) {
        let _e404 = (*n_19);
        return _e404;
    }
    let _e405 = dx_1;
    let _e407 = uvY_1[1u];
    let _e409 = dy;
    let _e411 = uvX_1[1u];
    let _e414 = det_2;
    du = (((_e405 * _e407) - (_e409 * _e411)) * sign(_e414));
    let _e417 = dy;
    let _e419 = uvX_1[0u];
    let _e421 = dx_1;
    let _e423 = uvY_1[0u];
    let _e426 = det_2;
    dv = (((_e417 * _e419) - (_e421 * _e423)) * sign(_e426));
    let _e429 = du;
    let _e430 = (*n_19);
    let _e431 = (*n_19);
    let _e432 = du;
    tangent = (_e429 - (_e430 * dot(_e431, _e432)));
    let _e436 = tangent;
    let _e437 = tangent;
    let _e439 = du;
    let _e440 = du;
    if (dot(_e436, _e437) <= (0.0000000001f * dot(_e439, _e440))) {
        let _e444 = (*n_19);
        return _e444;
    }
    let _e445 = tangent;
    tangent = normalize(_e445);
    let _e447 = (*n_19);
    let _e448 = tangent;
    bitangent = cross(_e447, _e448);
    let _e450 = bitangent;
    let _e451 = dv;
    handedness = dot(_e450, _e451);
    let _e453 = handedness;
    let _e454 = handedness;
    let _e456 = dv;
    let _e457 = dv;
    if ((_e453 * _e454) <= (0.0000000001f * dot(_e456, _e457))) {
        let _e461 = (*n_19);
        return _e461;
    }
    let _e462 = (*sampleRGB);
    local_55 = ((_e462 * 2f) - vec3(1f));
    let _e468 = unnamed.emissionNormal[3u];
    let _e469 = local_55;
    let _e471 = (_e469.xy * _e468);
    local_55[0u] = _e471.x;
    local_55[1u] = _e471.y;
    let _e476 = tangent;
    let _e478 = local_55[0u];
    let _e480 = bitangent;
    let _e481 = handedness;
    let _e485 = local_55[1u];
    let _e488 = (*n_19);
    let _e490 = local_55[2u];
    param_288 = (((_e476 * _e478) + ((_e480 * sign(_e481)) * _e485)) + (_e488 * _e490));
    let _e493 = (*n_19);
    param_289 = _e493;
    let _e494 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
    return _e494;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_56: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: f32;
    var param_305: f32;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var toSun: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var slant_2: f32;
    var lean: f32;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var l_7: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var local_57: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var local_58: f32;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: vec2<f32>;
    var param_326: f32;
    var param_327: vec3<f32>;
    var param_328: f32;
    var param_329: f32;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: f32;
    var param_334: vec3<f32>;
    var param_335: f32;
    var param_336: f32;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: f32;
    var param_346: f32;
    var param_347: f32;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_59: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_351: i32;
    var entry: vec2<f32>;
    var local_60: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_352: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_353: i32;
    var intensity_1: vec4<f32>;
    var param_354: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_3: bool;
    var isArea: bool;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var moreAt: i32;
    var param_355: i32;
    var param_356: i32;
    var param_357: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_358: i32;
    var settings_1: vec4<f32>;
    var param_359: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_360: f32;
    var param_361: bool;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: f32;
    var local_61: f32;
    var param_366: i32;
    var param_367: i32;
    var param_368: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_372: f32;
    var param_373: f32;
    var param_374: vec3<f32>;
    var param_375: f32;
    var param_376: f32;
    var param_377: f32;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: f32;
    var param_387: f32;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: vec3<f32>;
    var param_393: f32;
    var param_394: f32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: vec3<f32>;
    var param_400: f32;
    var param_401: vec3<f32>;
    var param_402: vec3<f32>;
    var param_403: f32;
    var param_404: f32;
    var param_405: f32;
    var param_406: vec3<f32>;
    var param_407: vec3<f32>;
    var param_408: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_62: f32;
    var reflection_2: vec3<f32>;
    var param_409: vec3<f32>;
    var param_410: f32;
    var param_411: f32;
    var param_412: f32;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: f32;
    var param_418: f32;
    var param_419: f32;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var param_422: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_423: vec3<f32>;
    var param_424: f32;
    var param_425: f32;
    var param_426: vec3<f32>;
    var view_1: i32;
    var param_427: i32;
    var param_428: vec3<f32>;
    var param_429: vec3<f32>;
    var param_430: f32;
    var param_431: vec3<f32>;
    var param_432: vec3<f32>;
    var param_433: vec3<f32>;
    var param_434: f32;
    var radiance: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: vec3<f32>;
    var phi_9186_: bool;
    var phi_9242_: bool;
    var phi_9397_: bool;
    var phi_9405_: bool;
    var phi_9417_: bool;
    var phi_9432_: bool;
    var phi_9919_: bool;

    let _e597 = unnamed.baseFactor;
    let _e598 = albedo;
    base_8 = (_e597 * _e598);
    let _e601 = unnamed.emissionNormal;
    emission = _e601.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e603 = surfaceNormal;
    param_290 = _e603;
    param_291 = vec3<f32>(0f, 1f, 0f);
    let _e604 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
    n_20 = _e604;
    let _e605 = cardWorld_1;
    let _e606 = dpdx(_e605);
    dpdx_4 = _e606;
    let _e607 = cardWorld_1;
    let _e608 = dpdy(_e607);
    dpdy_4 = _e608;
    let _e610 = gl_FragCoord_1[2u];
    let _e611 = dpdx(_e610);
    let _e613 = gl_FragCoord_1[2u];
    let _e614 = dpdy(_e613);
    depthSlope_1 = vec2<f32>(_e611, _e614);
    let _e617 = metalRoughOcclusion[3u];
    if (_e617 > 0.5f) {
        let _e619 = mapRegion;
        tile_3 = (_e619.zw * 0.5f);
        let _e622 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e622)));
        let _e627 = mapRegion;
        let _e629 = coord;
        let _e630 = tile_3;
        let _e632 = edge_5;
        let _e633 = edge_5;
        let _e634 = tile_3;
        let _e635 = edge_5;
        uv_9 = (_e627.xy + clamp((_e629 * _e630), _e632, max(_e633, (_e634 - _e635))));
        let _e640 = uv_9;
        let _e641 = textureSample(atlasTexture, atlasSampler, _e640);
        colorMap = _e641;
        let _e642 = colorMap;
        param_292 = _e642.xyz;
        let _e644 = srgbToLinear_u0028_vf3_u003b((&param_292));
        let _e646 = colorMap[3u];
        let _e651 = base_8;
        base_8 = (_e651 * vec4<f32>(_e644.x, _e644.y, _e644.z, _e646));
        let _e653 = uv_9;
        let _e655 = tile_3[0u];
        let _e658 = textureSample(atlasTexture, atlasSampler, (_e653 + vec2<f32>(_e655, 0f)));
        let _e659 = n_20;
        param_293 = _e659;
        param_294 = _e658.xyz;
        let _e661 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
        n_20 = _e661;
        let _e662 = uv_9;
        let _e664 = tile_3[1u];
        let _e667 = textureSample(atlasTexture, atlasSampler, (_e662 + vec2<f32>(0f, _e664)));
        orm = _e667.xyz;
        let _e669 = uv_9;
        let _e670 = tile_3;
        let _e672 = textureSample(atlasTexture, atlasSampler, (_e669 + _e670));
        param_295 = _e672.xyz;
        let _e674 = srgbToLinear_u0028_vf3_u003b((&param_295));
        let _e675 = emission;
        emission = (_e675 * _e674);
    }
    let _e677 = bakedMaterial;
    orm = _e677.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e681 = unnamed.drawFiber[3u];
    isStrand = (_e681 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e683 = isStrand;
    if _e683 {
        let _e686 = unnamed.drawFiber[3u];
        if (_e686 > 1.5f) {
            let _e688 = surfaceNormal;
            param_296 = _e688;
            param_297 = vec3<f32>(0f, 1f, 0f);
            let _e689 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_296), (&param_297));
            local_56 = _e689;
        } else {
            let _e690 = dpdx_4;
            param_298 = _e690;
            let _e691 = dpdy_4;
            param_299 = _e691;
            let _e692 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
            local_56 = _e692;
        }
        let _e693 = local_56;
        strand = _e693;
    }
    let _e695 = unnamed.drawScatter;
    scatter_2 = _e695.xyz;
    let _e698 = metalRoughOcclusion[0u];
    let _e700 = orm[2u];
    metallic_5 = clamp((_e698 * _e700), 0f, 1f);
    let _e704 = metalRoughOcclusion[1u];
    let _e706 = orm[1u];
    roughness_10 = clamp((_e704 * _e706), 0.045f, 1f);
    let _e710 = orm[0u];
    let _e712 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e710, _e712);
    let _e715 = unnamed.drawThin;
    thin = _e715.xyz;
    let _e718 = bakedMaterial[3u];
    let _e719 = thin;
    thin = (_e719 * _e718);
    let _e724 = unnamed_1.weatherData[1i][3u];
    let _e725 = (_e724 > 0f);
    phi_9186_ = _e725;
    if !(_e725) {
        let _e729 = unnamed_1.weatherData[0i];
        let _e732 = unnamed_1.weatherData[0i];
        let _e737 = unnamed_1.weatherData[1i][0u];
        let _e742 = unnamed_1.weatherData[1i][1u];
        phi_9186_ = (((dot(_e729, _e732) + _e737) + _e742) > 0f);
    }
    let _e746 = phi_9186_;
    weather = _e746;
    if NO_WEATHER {
        weather = false;
    }
    let _e747 = weather;
    if _e747 {
        let _e748 = base_8;
        b_6 = _e748.xyz;
        let _e750 = surfaceNormal;
        param_300 = _e750;
        param_301 = vec3<f32>(0f, 1f, 0f);
        let _e751 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
        let _e752 = b_6;
        param_302 = _e752;
        let _e753 = metallic_5;
        param_303 = _e753;
        let _e754 = roughness_10;
        param_304 = _e754;
        let _e755 = ao_3;
        param_305 = _e755;
        let _e756 = n_20;
        param_306 = _e756;
        param_307 = _e751;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307));
        let _e757 = param_302;
        b_6 = _e757;
        let _e758 = param_303;
        metallic_5 = _e758;
        let _e759 = param_304;
        roughness_10 = _e759;
        let _e760 = param_305;
        ao_3 = _e760;
        let _e761 = param_306;
        n_20 = _e761;
        let _e762 = b_6;
        base_8[0u] = _e762.x;
        base_8[1u] = _e762.y;
        base_8[2u] = _e762.z;
    }
    let _e769 = base_8;
    shadedBase = _e769.xyz;
    let _e771 = metallic_5;
    let _e773 = snowCover;
    let _e776 = scatter_2;
    scatter_2 = (_e776 * ((1f - _e771) * (1f - _e773)));
    let _e780 = unnamed.drawScatter[3u];
    let _e781 = (_e780 > 0f);
    phi_9242_ = _e781;
    if _e781 {
        let _e782 = scatter_2;
        phi_9242_ = any((_e782 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e786 = phi_9242_;
    isSoft = _e786;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e787 = surfaceNormal;
    param_308 = _e787;
    let _e788 = n_20;
    param_309 = _e788;
    let _e789 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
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
        let _e802 = unnamed.sun;
        param_310 = _e802.xyz;
        param_311 = vec3<f32>(0f, 0f, 0f);
        let _e804 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_310), (&param_311));
        toSun = _e804;
        let _e805 = smoothNormal_1;
        let _e806 = toSun;
        slant_2 = dot(_e805, _e806);
        let _e808 = slant_2;
        let _e809 = slant_2;
        let _e810 = slant_2;
        lean = (_e808 / ((_e809 * _e810) + 0.03f));
        let _e814 = toSun;
        let _e815 = dpdx_4;
        let _e816 = toSun;
        let _e819 = dpdx_4;
        dpdx_4 = (_e819 - (_e814 * dot(_e815, _e816)));
        let _e821 = toSun;
        let _e822 = dpdy_4;
        let _e823 = toSun;
        let _e826 = dpdy_4;
        dpdy_4 = (_e826 - (_e821 * dot(_e822, _e823)));
        let _e828 = toSun;
        let _e829 = dpdx_4;
        let _e830 = smoothNormal_1;
        let _e833 = lean;
        let _e835 = dpdx_4;
        dpdx_4 = (_e835 - ((_e828 * dot(_e829, _e830)) * _e833));
        let _e837 = toSun;
        let _e838 = dpdy_4;
        let _e839 = smoothNormal_1;
        let _e842 = lean;
        let _e844 = dpdy_4;
        dpdy_4 = (_e844 - ((_e837 * dot(_e838, _e839)) * _e842));
    }
    let _e846 = isStrand;
    if _e846 {
        isSoft = false;
        let _e849 = unnamed.drawFiber[2u];
        lightDepth = _e849;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e850 = metallic_5;
    let _e852 = snowCover;
    let _e855 = thin;
    thin = (_e855 * ((1f - _e850) * (1f - _e852)));
    let _e857 = thin;
    translucent = any((_e857 > vec3<f32>(0f, 0f, 0f)));
    let _e860 = shadedBase;
    let _e861 = thin;
    let _e866 = shadedBase;
    shadedBase = (_e866 / max(vec3<f32>(1f, 1f, 1f), (_e860 * (vec3(1f) + _e861))));
    let _e868 = shadedBase;
    let _e869 = thin;
    farBase = (_e868 * _e869);
    let _e872 = unnamed.camera;
    let _e874 = world;
    param_312 = (_e872.xyz - _e874);
    let _e876 = n_20;
    param_313 = _e876;
    let _e877 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_312), (&param_313));
    v_12 = _e877;
    let _e879 = unnamed.sun;
    param_314 = _e879.xyz;
    param_315 = vec3<f32>(0f, 0f, 0f);
    let _e881 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
    l_7 = _e881;
    let _e882 = isStrand;
    if _e882 {
        let _e885 = unnamed.drawFiber[3u];
        if (_e885 > 1.5f) {
            let _e887 = strand;
            let _e888 = v_12;
            param_316 = (_e887 + (_e888 * 0.5f));
            let _e891 = strand;
            param_317 = _e891;
            let _e892 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
            local_57 = _e892;
        } else {
            let _e893 = v_12;
            let _e894 = strand;
            let _e895 = v_12;
            let _e896 = strand;
            param_318 = (_e893 - (_e894 * dot(_e895, _e896)));
            let _e900 = n_20;
            param_319 = _e900;
            let _e901 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
            local_57 = _e901;
        }
        let _e902 = local_57;
        n_20 = _e902;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9397_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e906 = unnamed_1.cascadeView[3u];
        phi_9397_ = (_e906 < 0.5f);
    }
    let _e909 = phi_9397_;
    phi_9405_ = _e909;
    if !(_e909) {
        let _e911 = n_20;
        let _e912 = l_7;
        phi_9405_ = (dot(_e911, _e912) > 0f);
    }
    let _e916 = phi_9405_;
    let _e917 = translucent;
    let _e919 = isSoft;
    let _e921 = isStrand;
    let _e922 = (((_e916 || _e917) || _e919) || _e921);
    phi_9417_ = _e922;
    if !(_e922) {
        let _e924 = debugView_u0028_();
        phi_9417_ = (_e924 == 9i);
    }
    let _e927 = phi_9417_;
    if _e927 {
        let _e928 = surfaceNormal;
        param_320 = _e928;
        let _e929 = n_20;
        param_321 = _e929;
        let _e930 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
        let _e931 = translucent;
        phi_9432_ = _e931;
        if _e931 {
            let _e932 = n_20;
            let _e933 = l_7;
            phi_9432_ = (dot(_e932, _e933) < 0f);
        }
        let _e937 = phi_9432_;
        if _e937 {
            let _e940 = unnamed.drawThin[3u];
            local_58 = _e940;
        } else {
            local_58 = 0f;
        }
        param_322 = _e930;
        let _e941 = dpdx_4;
        param_323 = _e941;
        let _e942 = dpdy_4;
        param_324 = _e942;
        let _e943 = depthSlope_1;
        param_325 = _e943;
        let _e944 = local_58;
        param_326 = _e944;
        let _e945 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326));
        shadow_3 = _e945;
        let _e946 = shadow_3;
        if (_e946 > 0f) {
            let _e948 = isStrand;
            if _e948 {
                let _e949 = shadedBase;
                param_327 = _e949;
                let _e950 = roughness_10;
                param_328 = _e950;
                param_329 = 1f;
                let _e951 = strand;
                param_330 = _e951;
                let _e952 = v_12;
                param_331 = _e952;
                let _e953 = l_7;
                param_332 = _e953;
                let _e954 = shadow_3;
                param_333 = _e954;
                let _e955 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                direct_1 = _e955;
            } else {
                let _e956 = isSoft;
                if _e956 {
                    let _e957 = shadedBase;
                    param_334 = _e957;
                    let _e958 = roughness_10;
                    param_335 = _e958;
                    param_336 = 1f;
                    let _e959 = scatter_2;
                    param_337 = _e959;
                    let _e960 = n_20;
                    param_338 = _e960;
                    let _e961 = smoothNormal_1;
                    param_339 = _e961;
                    let _e962 = v_12;
                    param_340 = _e962;
                    let _e963 = l_7;
                    param_341 = _e963;
                    let _e964 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
                    let _e965 = shadow_3;
                    param_342 = _e965;
                    let _e966 = scatter_2;
                    param_343 = _e966;
                    let _e967 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_342), (&param_343));
                    let _e968 = shadow_3;
                    direct_1 = (_e964 * (_e967 / vec3(_e968)));
                } else {
                    let _e972 = shadedBase;
                    param_344 = _e972;
                    let _e973 = metallic_5;
                    param_345 = _e973;
                    let _e974 = roughness_10;
                    param_346 = _e974;
                    param_347 = 1f;
                    let _e975 = n_20;
                    param_348 = _e975;
                    let _e976 = v_12;
                    param_349 = _e976;
                    let _e977 = l_7;
                    param_350 = _e977;
                    let _e978 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
                    direct_1 = _e978;
                }
            }
            let _e979 = translucent;
            if _e979 {
                let _e980 = farBase;
                let _e981 = n_20;
                let _e982 = l_7;
                let _e988 = direct_1;
                direct_1 = (_e988 + (_e980 * (0.96f * max(-(dot(_e981, _e982)), 0f))));
            }
            let _e992 = unnamed_1.skyLight[0i];
            let _e994 = shadow_3;
            let _e996 = direct_1;
            direct_1 = (_e996 * (_e992.xyz * _e994));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1001 = unnamed_1.localLights[0i][0u];
    clustered = (_e1001 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1003 = clustered;
    if _e1003 {
        let _e1006 = unnamed_1.localLights[1i];
        grid_3 = _e1006;
        let _e1009 = unnamed_1.localLights[2i];
        slices = _e1009;
        let _e1010 = screenPosition;
        let _e1013 = screenPosition[2u];
        ndc_5 = (_e1010.xy / vec2(_e1013));
        let _e1016 = ndc_5;
        let _e1020 = grid_3;
        let _e1024 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1016 * 0.5f) + vec2(0.5f)) * _e1020.xy)), vec2<f32>(0f, 0f), (_e1024.xy - vec2(1f))));
        let _e1030 = world;
        let _e1032 = unnamed.camera;
        range_3 = length((_e1030 - _e1032.xyz));
        let _e1036 = range_3;
        let _e1038 = slices[0u];
        if (_e1036 <= _e1038) {
            local_59 = 0i;
        } else {
            let _e1040 = range_3;
            let _e1042 = slices[0u];
            let _e1046 = slices[1u];
            local_59 = i32(floor((log((_e1040 / _e1042)) * _e1046)));
        }
        let _e1050 = local_59;
        slice = _e1050;
        let _e1051 = slice;
        let _e1053 = grid_3[2u];
        if (_e1051 < i32(_e1053)) {
            let _e1056 = slice;
            let _e1058 = grid_3[1u];
            let _e1062 = tile_4[1u];
            let _e1065 = grid_3[0u];
            let _e1069 = tile_4[0u];
            cluster = ((((_e1056 * i32(_e1058)) + _e1062) * i32(_e1065)) + _e1069);
            let _e1072 = grid_3[3u];
            let _e1074 = cluster;
            param_351 = (i32(_e1072) + (_e1074 / 2i));
            let _e1077 = lightTexel_u0028_i1_u003b((&param_351));
            ranges = _e1077;
            let _e1078 = cluster;
            if ((_e1078 & 1i) == 0i) {
                let _e1081 = ranges;
                local_60 = _e1081.xy;
            } else {
                let _e1083 = ranges;
                local_60 = _e1083.zw;
            }
            let _e1085 = local_60;
            entry = _e1085;
            let _e1087 = entry[0u];
            first_4 = i32(_e1087);
            let _e1090 = entry[1u];
            count_6 = i32(_e1090);
        }
    }
    k_5 = 0i;
    loop {
        let _e1092 = k_5;
        let _e1093 = count_6;
        if (_e1092 < _e1093) {
            let _e1095 = first_4;
            let _e1096 = k_5;
            item = (_e1095 + _e1096);
            let _e1101 = unnamed_1.localLights[2i][2u];
            let _e1103 = item;
            param_352 = (i32(_e1101) + (_e1103 / 4i));
            let _e1106 = lightTexel_u0028_i1_u003b((&param_352));
            let _e1107 = item;
            let _e1108 = (_e1107 & 3i);
            i_10 = i32(select(select(select(_e1106[0i], _e1106[1i], (1i == _e1108)), _e1106[2i], (2i == _e1108)), _e1106[3i], (3i == _e1108)));
            let _e1124 = i_10;
            offset_13 = (4i * _e1124);
            let _e1126 = offset_13;
            param_353 = _e1126;
            let _e1127 = lightTexel_u0028_i1_u003b((&param_353));
            source = _e1127;
            let _e1128 = offset_13;
            param_354 = (_e1128 + 1i);
            let _e1130 = lightTexel_u0028_i1_u003b((&param_354));
            intensity_1 = _e1130;
            let _e1131 = intensity_1;
            if !(any((_e1131.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1136 = source;
            let _e1138 = world;
            delta = (_e1136.xyz - _e1138);
            let _e1140 = delta;
            let _e1141 = delta;
            d2_ = dot(_e1140, _e1141);
            let _e1144 = source[3u];
            let _e1146 = source[3u];
            r2_ = (_e1144 * _e1146);
            let _e1148 = d2_;
            let _e1150 = d2_;
            let _e1151 = r2_;
            if ((_e1148 <= 0.00000000000000000001f) || (_e1150 >= _e1151)) {
                continue;
            }
            let _e1154 = delta;
            let _e1155 = d2_;
            toward = (_e1154 * inverseSqrt(_e1155));
            let _e1159 = intensity_1[3u];
            spot_3 = (_e1159 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1162 = intensity_1[3u];
            if (abs((_e1162 - 0.5f)) > 1f) {
                let _e1169 = unnamed_1.localLights[1i][3u];
                let _e1171 = i_10;
                let _e1175 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1169) + (3i * (_e1171 - i32(_e1175))));
                let _e1180 = moreAt;
                param_355 = _e1180;
                let _e1181 = lightTexel_u0028_i1_u003b((&param_355));
                lampMore = _e1181;
                let _e1183 = lampMore[0u];
                let _e1187 = unnamed.drawLayers[0u];
                if ((i32(_e1183) & i32(_e1187)) == 0i) {
                    continue;
                }
                let _e1192 = lampMore[2u];
                isArea = (_e1192 > 0f);
                let _e1194 = isArea;
                if _e1194 {
                    spot_3 = false;
                    let _e1195 = moreAt;
                    param_356 = (_e1195 + 1i);
                    let _e1197 = lightTexel_u0028_i1_u003b((&param_356));
                    areaSide_2 = _e1197;
                    let _e1198 = moreAt;
                    param_357 = (_e1198 + 2i);
                    let _e1200 = lightTexel_u0028_i1_u003b((&param_357));
                    areaRise_2 = _e1200;
                }
            }
            let _e1201 = translucent;
            let _e1202 = isSoft;
            let _e1204 = isStrand;
            litThrough = ((_e1201 || _e1202) || _e1204);
            let _e1206 = n_20;
            let _e1207 = toward;
            let _e1210 = litThrough;
            let _e1213 = isArea;
            if (((dot(_e1206, _e1207) <= 0f) && !(_e1210)) && !(_e1213)) {
                continue;
            }
            let _e1216 = d2_;
            let _e1217 = r2_;
            ratio = (_e1216 / _e1217);
            let _e1219 = ratio;
            let _e1220 = ratio;
            cutoff = max(0f, (1f - (_e1219 * _e1220)));
            let _e1224 = cutoff;
            let _e1225 = cutoff;
            let _e1227 = d2_;
            attenuation = ((_e1224 * _e1225) / max(_e1227, 0.0001f));
            let _e1231 = lampMore[1u];
            if (_e1231 != 0f) {
                let _e1233 = d2_;
                let _e1236 = lampMore[1u];
                let _e1238 = attenuation;
                attenuation = (_e1238 * pow(max(_e1233, 0.0001f), _e1236));
            }
            let _e1240 = offset_13;
            param_358 = (_e1240 + 2i);
            let _e1242 = lightTexel_u0028_i1_u003b((&param_358));
            cone = _e1242;
            let _e1243 = offset_13;
            param_359 = (_e1243 + 3i);
            let _e1245 = lightTexel_u0028_i1_u003b((&param_359));
            settings_1 = _e1245;
            shadowSpread_1 = 1f;
            let _e1246 = spot_3;
            if _e1246 {
                let _e1247 = cone;
                let _e1249 = toward;
                angle_1 = dot(_e1247.xyz, -(_e1249));
                let _e1252 = angle_1;
                let _e1254 = cone[3u];
                if (_e1252 <= _e1254) {
                    continue;
                }
                let _e1257 = settings_1[0u];
                let _e1259 = cone[3u];
                if (_e1257 > _e1259) {
                    let _e1262 = cone[3u];
                    let _e1264 = settings_1[0u];
                    let _e1265 = angle_1;
                    let _e1267 = attenuation;
                    attenuation = (_e1267 * smoothstep(_e1262, _e1264, _e1265));
                }
                let _e1270 = cone[3u];
                let _e1272 = cone[3u];
                let _e1278 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1270 * _e1272)))) / max(0.001f, _e1278));
                let _e1281 = shadowSpread_1;
                if (_e1281 > 1f) {
                    let _e1283 = shadowSpread_1;
                    let _e1284 = angle_1;
                    shadowSpread_1 = max(1f, (_e1283 * _e1284));
                }
            }
            seen_1 = 1f;
            let _e1288 = settings_1[1u];
            if (_e1288 > 0.5f) {
                let _e1290 = d2_;
                let _e1293 = settings_1[1u];
                param_360 = _e1293;
                let _e1294 = spot_3;
                param_361 = _e1294;
                let _e1295 = source;
                param_362 = _e1295.xyz;
                let _e1297 = toward;
                param_363 = _e1297;
                param_364 = sqrt(_e1290);
                let _e1298 = shadowSpread_1;
                param_365 = _e1298;
                let _e1299 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
                seen_1 = _e1299;
            }
            phi_9919_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1302 = lampMore[3u];
                phi_9919_ = (_e1302 <= 0.5f);
            }
            let _e1305 = phi_9919_;
            if _e1305 {
                local_61 = 1f;
            } else {
                let _e1307 = lampMore[3u];
                let _e1310 = world;
                let _e1311 = smokeBall;
                let _e1315 = smokeBall[3u];
                let _e1316 = toward;
                let _e1319 = source;
                let _e1322 = i_10;
                param_366 = _e1322;
                param_367 = (i32(_e1307) - 1i);
                param_368 = (((_e1310 + _e1311.xyz) + (_e1316 * _e1315)) - _e1319.xyz);
                let _e1323 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_366), (&param_367), (&param_368));
                local_61 = _e1323;
            }
            let _e1324 = local_61;
            let _e1325 = seen_1;
            seen_1 = (_e1325 * _e1324);
            let _e1327 = seen_1;
            let _e1328 = attenuation;
            attenuation = (_e1328 * _e1327);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1330 = isArea;
            if _e1330 {
                let _e1331 = cone;
                let _e1333 = toward;
                if (dot(_e1331.xyz, _e1333) >= 0f) {
                    continue;
                }
                let _e1336 = delta;
                param_369 = _e1336;
                let _e1337 = areaSide_2;
                param_370 = _e1337.xyz;
                let _e1339 = areaRise_2;
                param_371 = _e1339.xyz;
                let _e1341 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371));
                areaArriving = _e1341;
                let _e1342 = areaArriving;
                solidAngle_1 = length(_e1342);
                let _e1344 = solidAngle_1;
                if (_e1344 <= 0.000000001f) {
                    continue;
                }
                let _e1346 = areaArriving;
                let _e1347 = solidAngle_1;
                toward = (_e1346 / vec3(_e1347));
                let _e1350 = d2_;
                let _e1352 = solidAngle_1;
                let _e1355 = lampMore[2u];
                let _e1357 = attenuation;
                attenuation = (_e1357 * ((max(_e1350, 0.0001f) * _e1352) / _e1355));
                let _e1359 = n_20;
                let _e1360 = toward;
                areaUpright = dot(_e1359, _e1360);
                let _e1362 = litThrough;
                if !(_e1362) {
                    let _e1364 = solidAngle_1;
                    let _e1366 = areaUpright;
                    param_372 = _e1366;
                    param_373 = (_e1364 / 3.1415927f);
                    let _e1367 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_372), (&param_373));
                    areaRisen = _e1367;
                    let _e1368 = shadedBase;
                    param_374 = _e1368;
                    let _e1369 = metallic_5;
                    param_375 = _e1369;
                    let _e1370 = roughness_10;
                    param_376 = _e1370;
                    let _e1372 = settings_1[3u];
                    param_377 = _e1372;
                    let _e1373 = n_20;
                    param_378 = _e1373;
                    let _e1374 = v_12;
                    param_379 = _e1374;
                    let _e1375 = delta;
                    param_380 = _e1375;
                    let _e1376 = areaSide_2;
                    param_381 = _e1376.xyz;
                    let _e1378 = areaRise_2;
                    param_382 = _e1378.xyz;
                    let _e1380 = cone;
                    param_383 = _e1380.xyz;
                    let _e1382 = solidAngle_1;
                    param_384 = _e1382;
                    let _e1383 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383), (&param_384));
                    lampHighlight = _e1383;
                    let _e1384 = toward;
                    let _e1385 = n_20;
                    let _e1386 = areaUpright;
                    areaLeaning = (_e1384 - (_e1385 * _e1386));
                    let _e1389 = areaLeaning;
                    areaTilt = length(_e1389);
                    let _e1391 = areaTilt;
                    if (_e1391 > 0.00001f) {
                        let _e1393 = n_20;
                        let _e1394 = areaRisen;
                        let _e1396 = areaLeaning;
                        let _e1397 = areaRisen;
                        let _e1398 = areaRisen;
                        let _e1403 = areaTilt;
                        toward = ((_e1393 * _e1394) + (_e1396 * (sqrt(max(0f, (1f - (_e1397 * _e1398)))) / _e1403)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1408 = isStrand;
            if _e1408 {
                let _e1409 = shadedBase;
                param_385 = _e1409;
                let _e1410 = roughness_10;
                param_386 = _e1410;
                let _e1412 = settings_1[3u];
                param_387 = _e1412;
                let _e1413 = strand;
                param_388 = _e1413;
                let _e1414 = v_12;
                param_389 = _e1414;
                let _e1415 = toward;
                param_390 = _e1415;
                let _e1416 = seen_1;
                param_391 = _e1416;
                let _e1417 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390), (&param_391));
                reflected = _e1417;
            } else {
                let _e1418 = isSoft;
                if _e1418 {
                    let _e1419 = shadedBase;
                    param_392 = _e1419;
                    let _e1420 = roughness_10;
                    param_393 = _e1420;
                    let _e1422 = settings_1[3u];
                    param_394 = _e1422;
                    let _e1423 = scatter_2;
                    param_395 = _e1423;
                    let _e1424 = n_20;
                    param_396 = _e1424;
                    let _e1425 = smoothNormal_1;
                    param_397 = _e1425;
                    let _e1426 = v_12;
                    param_398 = _e1426;
                    let _e1427 = toward;
                    param_399 = _e1427;
                    let _e1428 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399));
                    let _e1429 = seen_1;
                    param_400 = _e1429;
                    let _e1430 = scatter_2;
                    param_401 = _e1430;
                    let _e1431 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_400), (&param_401));
                    let _e1432 = seen_1;
                    reflected = (_e1428 * (_e1431 / vec3(max(_e1432, 0.00001f))));
                } else {
                    let _e1437 = shadedBase;
                    param_402 = _e1437;
                    let _e1438 = metallic_5;
                    param_403 = _e1438;
                    let _e1439 = roughness_10;
                    param_404 = _e1439;
                    let _e1441 = settings_1[3u];
                    param_405 = _e1441;
                    let _e1442 = n_20;
                    param_406 = _e1442;
                    let _e1443 = v_12;
                    param_407 = _e1443;
                    let _e1444 = toward;
                    param_408 = _e1444;
                    let _e1445 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408));
                    reflected = _e1445;
                }
            }
            let _e1446 = lampHighlight;
            let _e1447 = reflected;
            reflected = (_e1447 + _e1446);
            let _e1449 = translucent;
            if _e1449 {
                let _e1450 = farBase;
                let _e1451 = n_20;
                let _e1452 = toward;
                let _e1458 = reflected;
                reflected = (_e1458 + (_e1450 * (0.96f * max(-(dot(_e1451, _e1452)), 0f))));
            }
            let _e1460 = reflected;
            let _e1461 = intensity_1;
            let _e1464 = attenuation;
            let _e1467 = direct_1;
            direct_1 = (_e1467 + ((_e1460 * _e1461.xyz) * (_e1464 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1469 = k_5;
            k_5 = (_e1469 + 1i);
        }
    }
    let _e1471 = isStrand;
    if _e1471 {
        let _e1472 = roughness_10;
        local_62 = max(_e1472, 0.8f);
    } else {
        let _e1474 = roughness_10;
        local_62 = _e1474;
    }
    let _e1475 = shadedBase;
    param_409 = _e1475;
    let _e1476 = metallic_5;
    param_410 = _e1476;
    let _e1477 = local_62;
    param_411 = _e1477;
    let _e1478 = ao_3;
    param_412 = _e1478;
    let _e1479 = n_20;
    param_413 = _e1479;
    let _e1480 = v_12;
    param_414 = _e1480;
    let _e1481 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415));
    let _e1482 = param_415;
    reflection_2 = _e1482;
    ambient_1 = _e1481;
    let _e1483 = translucent;
    if _e1483 {
        let _e1484 = n_20;
        let _e1486 = farBase;
        param_416 = _e1486;
        param_417 = 0f;
        param_418 = 1f;
        let _e1487 = ao_3;
        param_419 = _e1487;
        param_420 = -(_e1484);
        let _e1488 = v_12;
        param_421 = _e1488;
        let _e1489 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        let _e1490 = param_422;
        mirrored = _e1490;
        behind_1 = _e1489;
        let _e1491 = behind_1;
        let _e1492 = mirrored;
        let _e1494 = ambient_1;
        ambient_1 = (_e1494 + (_e1491 - _e1492));
    }
    let _e1496 = shadedBase;
    param_423 = _e1496;
    let _e1497 = metallic_5;
    param_424 = _e1497;
    let _e1498 = ao_3;
    param_425 = _e1498;
    let _e1499 = n_20;
    param_426 = _e1499;
    let _e1500 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_423), (&param_424), (&param_425), (&param_426));
    flash_1 = _e1500;
    let _e1501 = debugView_u0028_();
    view_1 = _e1501;
    let _e1502 = view_1;
    if (_e1502 != 0i) {
        let _e1504 = direct_1;
        let _e1505 = flash_1;
        let _e1509 = unnamed.sun[3u];
        let _e1511 = ambient_1;
        let _e1512 = reflection_2;
        let _e1516 = unnamed.sun[3u];
        let _e1518 = reflection_2;
        let _e1521 = unnamed.sun[3u];
        let _e1523 = view_1;
        param_427 = _e1523;
        let _e1524 = base_8;
        param_428 = _e1524.xyz;
        let _e1526 = n_20;
        param_429 = _e1526;
        let _e1527 = roughness_10;
        param_430 = _e1527;
        param_431 = ((_e1504 + _e1505) * _e1509);
        param_432 = ((_e1511 - _e1512) * _e1516);
        param_433 = (_e1518 * _e1521);
        let _e1528 = shadow_3;
        param_434 = _e1528;
        let _e1529 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433), (&param_434));
        return _e1529;
    }
    let _e1530 = flash_1;
    let _e1531 = ambient_1;
    ambient_1 = (_e1531 + _e1530);
    let _e1533 = direct_1;
    let _e1534 = ambient_1;
    let _e1536 = emission;
    param_435 = ((_e1533 + _e1534) + _e1536);
    let _e1538 = applyHaze_u0028_vf3_u003b((&param_435));
    let _e1541 = unnamed.sun[3u];
    radiance = (_e1538 * _e1541);
    let _e1544 = surfaceMode[1u];
    if (_e1544 > 0.5f) {
        let _e1546 = radiance;
        let _e1549 = clamp(_e1546, vec3(0f), vec3(65504f));
        let _e1551 = base_8[3u];
        return vec4<f32>(_e1549.x, _e1549.y, _e1549.z, _e1551);
    }
    let _e1556 = radiance;
    param_436 = _e1556;
    let _e1557 = linearToSrgb_u0028_vf3_u003b((&param_436));
    let _e1559 = base_8[3u];
    return vec4<f32>(_e1557.x, _e1557.y, _e1557.z, _e1559);
}

fn impostorDepth_u0028_f1_u003b(lift: ptr<function, f32>) -> f32 {
    var local_63: f32;

    let _e361 = cardEye_1[3u];
    if (_e361 > 8f) {
        let _e364 = gl_FragCoord_1[2u];
        local_63 = _e364;
    } else {
        let _e366 = cardEye_1[3u];
        let _e368 = gl_FragCoord_1[2u];
        let _e370 = cardEye_1[3u];
        let _e372 = (*lift);
        local_63 = clamp((_e366 + ((_e368 - _e370) / (1f - _e372))), 0f, 1f);
    }
    let _e377 = local_63;
    return _e377;
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e361 = (*p_15);
    let _e364 = unnamed.impostorTile[0u];
    let _e368 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e361 * _e364) / vec3((6f * _e368))))) + vec3(512i));
    let _e377 = cell_4[0u];
    let _e381 = cell_4[1u];
    let _e386 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e377) * 2654435761u) ^ (bitcast<u32>(_e381) * 2246822519u)) ^ (bitcast<u32>(_e386) * 3266489917u));
    let _e390 = h_8;
    let _e391 = h_8;
    h_8 = ((_e390 ^ (_e391 >> u32(15i))) * 2146121005u);
    let _e396 = h_8;
    let _e397 = h_8;
    h_8 = ((_e396 ^ (_e397 >> u32(14i))) * 2221713035u);
    let _e402 = h_8;
    let _e403 = h_8;
    return (f32(((_e402 ^ (_e403 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_14: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e362 = (*lod);
    let _e367 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e362)))) / _e367.xy);
    let _e371 = (*cell_5);
    let _e372 = (*at_14);
    let _e373 = inset;
    let _e374 = inset;
    let _e381 = unnamed.impostorShape[1u];
    let _e384 = unnamed.impostorShape[2u];
    let _e387 = unnamed.impostorTile[3u];
    return ((_e371 + clamp(_e372, _e373, (vec2(1f) - _e374))) / vec2<f32>(_e381, (_e384 * (1f + _e387))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_25: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_6: f32;
    var wide: f32;
    var tall: f32;
    var size_6: vec2<f32>;
    var deep: f32;
    var lean_1: f32;
    var at_15: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_10: vec2<f32>;
    var depth_2: f32;
    var param_437: vec2<f32>;
    var param_438: vec2<f32>;
    var param_439: f32;
    var reach_4: f32;
    var place_1: vec2<f32>;
    var param_440: vec2<f32>;
    var param_441: vec2<f32>;
    var param_442: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_443: vec3<f32>;
    var param_444: vec2<f32>;
    var param_445: vec2<f32>;
    var param_446: f32;
    var weight_1: f32;
    var shape_2: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_10674_: bool;
    var phi_10708_: bool;
    var phi_10714_: bool;
    var phi_10732_: bool;
    var phi_10742_: bool;

    let _e397 = (*view_2)[3u];
    if (_e397 <= 0f) {
        return;
    }
    let _e399 = (*view_2);
    d_25 = _e399.xyz;
    let _e402 = d_25[2u];
    let _e404 = d_25[0u];
    right = normalize(vec3<f32>(_e402, 0f, -(_e404)));
    let _e408 = d_25;
    let _e409 = right;
    up_1 = cross(_e408, _e409);
    let _e411 = d_25;
    level_6 = length(_e411.xz);
    let _e416 = unnamed.impostorCenter[3u];
    wide = _e416;
    let _e419 = unnamed.impostorShape[0u];
    tall = _e419;
    let _e420 = wide;
    let _e421 = tall;
    let _e422 = level_6;
    let _e424 = wide;
    let _e426 = d_25[1u];
    size_6 = vec2<f32>(_e420, ((_e421 * _e422) + (_e424 * _e426)));
    let _e430 = wide;
    let _e431 = level_6;
    let _e433 = tall;
    let _e435 = d_25[1u];
    deep = ((_e430 * _e431) + (_e433 * _e435));
    let _e438 = (*toward_1);
    let _e439 = d_25;
    lean_1 = max(dot(_e438, _e439), 0.3f);
    let _e442 = cardPoint_1;
    let _e443 = right;
    let _e445 = cardPoint_1;
    let _e446 = up_1;
    at_15 = vec2<f32>(dot(_e442, _e443), dot(_e445, _e446));
    let _e449 = (*toward_1);
    let _e450 = right;
    let _e452 = (*toward_1);
    let _e453 = up_1;
    along_1 = vec2<f32>(dot(_e449, _e450), dot(_e452, _e453));
    let _e456 = at_15;
    let _e458 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e456) / _e458));
    let _e461 = uv_10;
    param_437 = _e461;
    let _e462 = (*cell_6);
    param_438 = _e462;
    let _e463 = (*lod_1);
    param_439 = _e463;
    let _e464 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_437), (&param_438), (&param_439));
    let _e465 = (*lod_1);
    let _e466 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e464, _e465);
    depth_2 = ((_e466.z * 2f) - 1f);
    let _e470 = depth_2;
    let _e471 = deep;
    let _e473 = cardPoint_1;
    let _e474 = d_25;
    let _e477 = lean_1;
    reach_4 = (((_e470 * _e471) - dot(_e473, _e474)) / _e477);
    let _e479 = at_15;
    let _e480 = along_1;
    let _e481 = reach_4;
    let _e485 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e479 + (_e480 * _e481))) / _e485));
    let _e488 = uv_10;
    let _e490 = any((_e488 < vec2<f32>(0f, 0f)));
    phi_10674_ = _e490;
    if !(_e490) {
        let _e492 = uv_10;
        phi_10674_ = any((_e492 > vec2<f32>(1f, 1f)));
    }
    let _e496 = phi_10674_;
    if _e496 {
        return;
    }
    let _e497 = uv_10;
    place_1 = _e497;
    let _e498 = uv_10;
    param_440 = _e498;
    let _e499 = (*cell_6);
    param_441 = _e499;
    let _e500 = (*lod_1);
    param_442 = _e500;
    let _e501 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_440), (&param_441), (&param_442));
    uv_10 = _e501;
    let _e502 = uv_10;
    let _e503 = (*lod_1);
    let _e504 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e502, _e503);
    base_9 = _e504;
    order = 0f;
    let _e506 = cardAutumn_1[3u];
    let _e507 = (_e506 < 1f);
    phi_10708_ = _e507;
    if !(_e507) {
        let _e510 = viewColumns_1[3u];
        phi_10708_ = (_e510 > 0f);
    }
    let _e513 = phi_10708_;
    phi_10714_ = _e513;
    if _e513 {
        let _e515 = base_9[3u];
        phi_10714_ = (_e515 > 0f);
    }
    let _e518 = phi_10714_;
    if _e518 {
        let _e519 = cardPoint_1;
        let _e520 = (*toward_1);
        let _e521 = reach_4;
        param_443 = (_e519 + (_e520 * _e521));
        let _e524 = impostorOrder_u0028_vf3_u003b((&param_443));
        order = _e524;
    }
    let _e526 = cardAutumn_1[3u];
    let _e527 = (_e526 < 1f);
    phi_10732_ = _e527;
    if _e527 {
        let _e529 = base_9[3u];
        phi_10732_ = (_e529 > 0f);
    }
    let _e532 = phi_10732_;
    phi_10742_ = _e532;
    if _e532 {
        let _e533 = order;
        let _e537 = cardAutumn_1[3u];
        phi_10742_ = (((_e533 * 0.998f) + 0.001f) >= _e537);
    }
    let _e540 = phi_10742_;
    if _e540 {
        let _e541 = (*cell_6);
        let _e544 = unnamed.impostorShape[2u];
        let _e547 = place_1;
        param_444 = _e547;
        param_445 = (_e541 + vec2<f32>(0f, _e544));
        let _e548 = (*lod_1);
        param_446 = _e548;
        let _e549 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_444), (&param_445), (&param_446));
        uv_10 = _e549;
        let _e550 = uv_10;
        let _e551 = (*lod_1);
        let _e552 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e550, _e551);
        base_9 = _e552;
    }
    let _e554 = (*view_2)[3u];
    let _e556 = base_9[3u];
    weight_1 = (_e554 * _e556);
    let _e558 = weight_1;
    if (_e558 <= 0f) {
        return;
    }
    let _e560 = weight_1;
    let _e562 = (*sum).alpha;
    (*sum).alpha = (_e562 + _e560);
    let _e565 = weight_1;
    let _e566 = reach_4;
    let _e569 = (*sum).reach;
    (*sum).reach = (_e569 + (_e565 * _e566));
    let _e572 = uv_10;
    let _e573 = (*lod_1);
    let _e574 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e572, _e573);
    shape_2 = _e574;
    let _e575 = shape_2;
    tilt = ((_e575.xy * 2f) - vec2(1f));
    let _e580 = uv_10;
    let _e581 = (*lod_1);
    let _e584 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e580, max((_e581 - 1f), 0f));
    rough = _e584;
    let _e586 = viewColumns_1[3u];
    let _e588 = viewRows_1[3u];
    if ((_e586 + _e588) > 0f) {
        let _e592 = viewColumns_1[3u];
        let _e594 = order;
        turned = clamp(((_e592 * 1.6f) - (0.6f * (1f - _e594))), 0f, 1f);
        let _e600 = viewRows_1[3u];
        let _e603 = cardAutumn_1;
        let _e605 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e600)), _e603.xyz, vec3(_e605));
        let _e608 = leaf;
        let _e610 = rough[3u];
        let _e613 = base_9;
        let _e615 = (_e613.xyz * mix(vec3<f32>(1f, 1f, 1f), _e608, vec3(_e610)));
        base_9[0u] = _e615.x;
        base_9[1u] = _e615.y;
        base_9[2u] = _e615.z;
    }
    let _e622 = weight_1;
    let _e623 = base_9;
    let _e627 = (*sum).color;
    (*sum).color = (_e627 + (_e623.xyz * _e622));
    let _e630 = weight_1;
    let _e631 = right;
    let _e633 = tilt[0u];
    let _e635 = up_1;
    let _e637 = tilt[1u];
    let _e640 = d_25;
    let _e641 = tilt;
    let _e642 = tilt;
    let _e651 = (*sum).normal;
    (*sum).normal = (_e651 + ((((_e631 * _e633) + (_e635 * _e637)) + (_e640 * sqrt(max(0f, (1f - dot(_e641, _e642)))))) * _e630));
    let _e654 = weight_1;
    let _e655 = rough;
    let _e656 = _e655.xyz;
    let _e658 = shape_2[3u];
    let _e665 = (*sum).material;
    (*sum).material = (_e665 + (vec4<f32>(_e656.x, _e656.y, _e656.z, _e658) * _e654));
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
    var param_447: vec4<f32>;
    var param_448: vec2<f32>;
    var param_449: vec3<f32>;
    var param_450: f32;
    var param_451: ImpostorPoint;
    var param_452: vec4<f32>;
    var param_453: vec2<f32>;
    var param_454: vec3<f32>;
    var param_455: f32;
    var param_456: ImpostorPoint;
    var param_457: vec4<f32>;
    var param_458: vec2<f32>;
    var param_459: vec3<f32>;
    var param_460: f32;
    var param_461: ImpostorPoint;
    var share_3: f32;
    var param_462: f32;

    let _e388 = unnamed.impostorTile;
    let _e393 = unnamed.impostorCenter[3u];
    let _e396 = unnamed.impostorShape[0u];
    texels = ((_e388.xy * 0.5f) / vec2<f32>(_e393, _e396));
    let _e399 = cardPoint_1;
    let _e400 = dpdx(_e399);
    dx_2 = _e400;
    let _e401 = cardPoint_1;
    let _e402 = dpdy(_e401);
    dy_1 = _e402;
    let _e403 = dx_2;
    let _e404 = dx_2;
    let _e406 = dy_1;
    let _e407 = dy_1;
    let _e414 = texels[0u];
    let _e416 = texels[1u];
    let _e423 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e403, _e404), dot(_e406, _e407)), 0.000000000001f))) + log2(max(_e414, _e416))) - 0.5f), 0f, _e423);
    let _e425 = cardEye_1;
    let _e427 = cardPoint_1;
    ray_2 = (_e425.xyz - _e427);
    let _e429 = ray_2;
    range_4 = length(_e429);
    let _e431 = ray_2;
    let _e432 = range_4;
    toward_2 = (_e431 / vec3(_e432));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e436 = viewColumns_1[0u];
    let _e438 = viewRows_1[0u];
    let _e440 = view0_1;
    param_447 = _e440;
    param_448 = vec2<f32>(_e436, _e438);
    let _e441 = toward_2;
    param_449 = _e441;
    let _e442 = lod_2;
    param_450 = _e442;
    let _e443 = sum_1;
    param_451 = _e443;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_447), (&param_448), (&param_449), (&param_450), (&param_451));
    let _e444 = param_451;
    sum_1 = _e444;
    let _e446 = sum_1.alpha;
    let _e448 = view1_1[3u];
    let _e451 = view2_1[3u];
    if (((_e446 + _e448) + _e451) >= 0.49f) {
        let _e455 = viewColumns_1[1u];
        let _e457 = viewRows_1[1u];
        let _e459 = view1_1;
        param_452 = _e459;
        param_453 = vec2<f32>(_e455, _e457);
        let _e460 = toward_2;
        param_454 = _e460;
        let _e461 = lod_2;
        param_455 = _e461;
        let _e462 = sum_1;
        param_456 = _e462;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_452), (&param_453), (&param_454), (&param_455), (&param_456));
        let _e463 = param_456;
        sum_1 = _e463;
    }
    let _e465 = sum_1.alpha;
    let _e467 = view2_1[3u];
    if ((_e465 + _e467) >= 0.49f) {
        let _e471 = viewColumns_1[2u];
        let _e473 = viewRows_1[2u];
        let _e475 = view2_1;
        param_457 = _e475;
        param_458 = vec2<f32>(_e471, _e473);
        let _e476 = toward_2;
        param_459 = _e476;
        let _e477 = lod_2;
        param_460 = _e477;
        let _e478 = sum_1;
        param_461 = _e478;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_457), (&param_458), (&param_459), (&param_460), (&param_461));
        let _e479 = param_461;
        sum_1 = _e479;
    }
    let _e481 = sum_1.alpha;
    share_3 = (1f / max(_e481, 0.001f));
    let _e485 = sum_1.color;
    let _e486 = share_3;
    (*color) = (_e485 * _e486);
    let _e489 = sum_1.normal;
    (*normal_1) = _e489;
    let _e491 = sum_1.material;
    let _e492 = share_3;
    (*material) = (_e491 * _e492);
    let _e494 = cardPoint_1;
    let _e495 = toward_2;
    let _e497 = sum_1.reach;
    let _e498 = share_3;
    (*point) = (_e494 + (_e495 * (_e497 * _e498)));
    let _e503 = sum_1.reach;
    let _e504 = share_3;
    let _e506 = range_4;
    cardLift = min(((_e503 * _e504) / _e506), 0.95f);
    let _e509 = cardLift;
    param_462 = _e509;
    let _e510 = impostorDepth_u0028_f1_u003b((&param_462));
    gl_FragDepth = _e510;
    let _e511 = gl_FragDepth;
    gl_FragDepth = min((_e511 * 1.000001f), 1f);
    let _e515 = sum_1.alpha;
    return _e515;
}

fn impostorFront_u0028_() -> f32 {
    var ray_3: vec3<f32>;
    var range_5: f32;
    var reach_5: f32;
    var i_11: i32;
    var view_3: vec4<f32>;
    var local_64: vec4<f32>;
    var deep_1: f32;
    var param_463: f32;

    let _e366 = cardEye_1;
    let _e368 = cardPoint_1;
    ray_3 = (_e366.xyz - _e368);
    let _e370 = ray_3;
    range_5 = length(_e370);
    reach_5 = -1000000000f;
    i_11 = 0i;
    loop {
        let _e372 = i_11;
        if (_e372 < 3i) {
            let _e374 = i_11;
            if (_e374 == 0i) {
                let _e376 = view0_1;
                local_64 = _e376;
            } else {
                let _e377 = i_11;
                let _e379 = view1_1;
                let _e380 = view2_1;
                local_64 = select(_e380, _e379, vec4((_e377 == 1i)));
            }
            let _e383 = local_64;
            view_3 = _e383;
            let _e385 = view_3[3u];
            if (_e385 <= 0f) {
                continue;
            }
            let _e389 = unnamed.impostorCenter[3u];
            let _e390 = view_3;
            let _e396 = unnamed.impostorShape[0u];
            let _e398 = view_3[1u];
            deep_1 = ((_e389 * length(_e390.xz)) + (_e396 * _e398));
            let _e401 = reach_5;
            let _e402 = deep_1;
            let _e403 = cardPoint_1;
            let _e404 = view_3;
            let _e408 = ray_3;
            let _e409 = range_5;
            let _e412 = view_3;
            reach_5 = max(_e401, ((_e402 - dot(_e403, _e404.xyz)) / max(dot((_e408 / vec3(_e409)), _e412.xyz), 0.3f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e418 = i_11;
            i_11 = (_e418 + 1i);
        }
    }
    let _e420 = reach_5;
    let _e421 = range_5;
    param_463 = min((_e420 / _e421), 0.95f);
    let _e424 = impostorDepth_u0028_f1_u003b((&param_463));
    return min((_e424 * 1.0001f), 1f);
}

fn main_1() {
    var nearest_2: f32;
    var local_65: f32;
    var facing_3: vec3<f32>;
    var local_66: vec3<f32>;
    var param_464: vec3<f32>;
    var param_465: vec3<f32>;
    var param_466: vec4<f32>;
    var param_467: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_468: vec3<f32>;
    var param_469: vec3<f32>;
    var phi_10371_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e370 = gl_FragCoord_1;
    let _e373 = unnamed.pixelToNdc;
    let _e377 = unnamed.pixelToNdc;
    let _e379 = ((_e370.xy * _e373.xy) + _e377.zw);
    let _e382 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e379.x, _e379.y, 1f, _e382);
    let _e387 = unnamed.drawMaterial;
    surfaceMode = _e387;
    let _e389 = unnamed.drawFactors;
    metalRoughOcclusion = _e389;
    let _e391 = unnamed.drawRegion;
    mapRegion = _e391;
    let _e395 = unnamed_1.reflectionData[3i][2u];
    if (_e395 > 0.5f) {
        let _e397 = gl_FragCoord_1;
        let _e400 = textureLoad(sceneDepthTexture, vec2<i32>(_e397.xy), 0i);
        local_65 = _e400.x;
    } else {
        local_65 = 0f;
    }
    let _e402 = local_65;
    nearest_2 = _e402;
    let _e403 = impostorFront_u0028_();
    let _e404 = nearest_2;
    if (_e403 < _e404) {
        discard;
    }
    let _e406 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_464), (&param_465), (&param_466), (&param_467));
    let _e407 = param_464;
    albedo[0u] = _e407.x;
    albedo[1u] = _e407.y;
    albedo[2u] = _e407.z;
    let _e414 = param_465;
    facing_3 = _e414;
    let _e415 = param_466;
    bakedMaterial = _e415;
    let _e416 = param_467;
    local_66 = _e416;
    let _e417 = (_e406 < 0.49f);
    phi_10371_ = _e417;
    if !(_e417) {
        let _e419 = gl_FragDepth;
        let _e420 = nearest_2;
        phi_10371_ = (_e419 < _e420);
    }
    let _e423 = phi_10371_;
    if _e423 {
        discard;
    }
    let _e424 = albedo;
    let _e426 = instanceTint_1;
    let _e427 = (_e424.xyz * _e426);
    albedo = vec4<f32>(_e427.x, _e427.y, _e427.z, 1f);
    let _e432 = turn0_1;
    let _e433 = _e432.xyz;
    let _e434 = turn1_1;
    let _e435 = _e434.xyz;
    let _e436 = turn2_1;
    let _e437 = _e436.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e433.x, _e433.y, _e433.z), vec3<f32>(_e435.x, _e435.y, _e435.z), vec3<f32>(_e437.x, _e437.y, _e437.z));
    let _e452 = turn0_1[3u];
    let _e454 = turn1_1[3u];
    let _e456 = turn2_1[3u];
    let _e458 = turn;
    let _e460 = unnamed.impostorCenter;
    let _e462 = local_66;
    let _e466 = swayed_1;
    world = ((vec3<f32>(_e452, _e454, _e456) + (_e458 * (_e460.xyz + _e462))) + _e466);
    let _e469 = turn[0];
    let _e471 = turn[0];
    let _e474 = turn[1];
    let _e476 = turn[1];
    let _e479 = turn[2];
    let _e481 = turn[2];
    lengths = vec3<f32>(dot(_e469, _e471), dot(_e474, _e476), dot(_e479, _e481));
    let _e484 = turn;
    let _e485 = facing_3;
    let _e486 = lengths;
    param_468 = (_e484 * (_e485 / max(_e486, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_469 = vec3<f32>(0f, 1f, 0f);
    let _e490 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_468), (&param_469));
    surfaceNormal = _e490;
    let _e491 = physicalColor_u0028_();
    pixel = _e491;
    let _e492 = debugView_u0028_();
    if (_e492 == 0i) {
        let _e494 = softEdge_u0028_();
        let _e496 = pixel[3u];
        pixel[3u] = (_e496 * _e494);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_21: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_6: f32;
    var size_7: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area_3: f32;
    var local_67: vec3<f32>;
    var clearance: f32;
    var start_3: vec4<f32>;
    var k_6: i32;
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
    var phi_1752_: bool;
    var phi_1760_: bool;
    var phi_1806_: bool;
    var phi_1947_: bool;
    var phi_1954_: bool;
    var phi_2007_: bool;

    let _e391 = unnamed_1.cascadeSettings[2u];
    reach_6 = _e391;
    let _e394 = unnamed.drawThin[3u];
    let _e395 = reach_6;
    if (_e394 >= _e395) {
        return 1f;
    }
    let _e397 = reach_6;
    let _e399 = (NO_CONTACT_SHADOWS || (_e397 <= 0f));
    phi_1752_ = _e399;
    if !(_e399) {
        let _e403 = unnamed.drawLayers[1u];
        phi_1752_ = (_e403 > 0.5f);
    }
    let _e406 = phi_1752_;
    phi_1760_ = _e406;
    if !(_e406) {
        let _e408 = (*n_21);
        let _e409 = (*l_8);
        phi_1760_ = (dot(_e408, _e409) <= 0f);
    }
    let _e413 = phi_1760_;
    if _e413 {
        return 1f;
    }
    let _e414 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e414));
    let _e418 = unnamed_1.cameraViewProjection;
    let _e419 = (*p_16);
    origin_3 = (_e418 * vec4<f32>(_e419.x, _e419.y, _e419.z, 1f));
    let _e426 = unnamed_1.cameraViewProjection;
    let _e427 = (*l_8);
    let _e428 = reach_6;
    let _e429 = (_e427 * _e428);
    delta_1 = (_e426 * vec4<f32>(_e429.x, _e429.y, _e429.z, 0f));
    let _e435 = origin_3;
    let _e436 = delta_1;
    end = (_e435 + _e436);
    let _e439 = origin_3[3u];
    let _e440 = (_e439 <= 0f);
    phi_1806_ = _e440;
    if !(_e440) {
        let _e443 = end[3u];
        phi_1806_ = (_e443 <= 0f);
    }
    let _e446 = phi_1806_;
    if _e446 {
        return 1f;
    }
    let _e447 = origin_3;
    let _e450 = origin_3[3u];
    screen = (_e447.xy / vec2(_e450));
    let _e453 = end;
    let _e456 = end[3u];
    let _e459 = screen;
    let _e461 = size_7;
    pixels = length((((_e453.xy / vec2(_e456)) - _e459) * (_e461 * 0.5f)));
    let _e465 = pixels;
    if (_e465 <= 1f) {
        return 1f;
    }
    let _e467 = pixels;
    weight_2 = smoothstep(1f, 4f, _e467);
    let _e469 = (*dpdx_5);
    let _e470 = (*dpdy_5);
    plane_12 = cross(_e469, _e470);
    let _e472 = plane_12;
    let _e473 = plane_12;
    area_3 = dot(_e472, _e473);
    let _e475 = area_3;
    if (_e475 > 0.00000000000000000001f) {
        let _e477 = plane_12;
        let _e478 = area_3;
        local_67 = (_e477 * inverseSqrt(_e478));
    } else {
        let _e481 = (*n_21);
        local_67 = _e481;
    }
    let _e482 = local_67;
    plane_12 = _e482;
    let _e483 = plane_12;
    let _e484 = (*l_8);
    if (dot(_e483, _e484) < 0f) {
        let _e487 = plane_12;
        plane_12 = -(_e487);
    }
    let _e489 = reach_6;
    let _e491 = (*dpdx_5);
    let _e493 = (*dpdy_5);
    clearance = max((0.01f * _e489), (0.1f * min(length(_e491), length(_e493))));
    let _e498 = origin_3;
    let _e500 = unnamed_1.cameraViewProjection;
    let _e501 = plane_12;
    let _e502 = reach_6;
    let _e504 = (_e501 * (0.02f * _e502));
    start_3 = (_e498 + (_e500 * vec4<f32>(_e504.x, _e504.y, _e504.z, 0f)));
    k_6 = 1i;
    loop {
        let _e511 = k_6;
        if (_e511 <= 8i) {
            let _e513 = k_6;
            t_3 = (f32(_e513) / 8f);
            let _e516 = t_3;
            let _e517 = reach_6;
            let _e521 = unnamed.drawThin[3u];
            if ((_e516 * _e517) <= _e521) {
                continue;
            }
            let _e523 = start_3;
            let _e524 = delta_1;
            let _e525 = t_3;
            clip_4 = (_e523 + (_e524 * _e525));
            let _e529 = clip_4[3u];
            if (_e529 <= 0f) {
                break;
            }
            let _e531 = clip_4;
            let _e534 = clip_4[3u];
            ndc_6 = (_e531.xyz / vec3(_e534));
            let _e537 = ndc_6;
            let _e541 = any((abs(_e537.xy) > vec2<f32>(1f, 1f)));
            phi_1947_ = _e541;
            if !(_e541) {
                let _e544 = ndc_6[2u];
                phi_1947_ = (_e544 < 0f);
            }
            let _e547 = phi_1947_;
            phi_1954_ = _e547;
            if !(_e547) {
                let _e550 = ndc_6[2u];
                phi_1954_ = (_e550 > 1f);
            }
            let _e553 = phi_1954_;
            if _e553 {
                break;
            }
            let _e554 = ndc_6;
            let _e559 = size_7;
            let _e561 = size_7;
            let _e568 = size_7;
            uv_11 = ((floor(clamp((((_e554.xy * 0.5f) + vec2(0.5f)) * _e559), vec2<f32>(0f, 0f), (_e561 - vec2(1f)))) + vec2(0.5f)) / _e568);
            let _e570 = uv_11;
            center_3 = ((_e570 * 2f) - vec2(1f));
            let _e575 = uv_11[1u];
            uv_11[1u] = (1f - _e575);
            let _e578 = uv_11;
            let _e579 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e578, 0f);
            d_26 = _e579.x;
            let _e581 = d_26;
            let _e583 = ndc_6[2u];
            if (_e581 <= _e583) {
                continue;
            }
            let _e587 = unnamed.drawLayers[3u];
            let _e588 = (_e587 > 0.5f);
            phi_2007_ = _e588;
            if _e588 {
                let _e589 = d_26;
                phi_2007_ = ((bitcast<u32>(_e589) & 1u) != 0u);
            }
            let _e594 = phi_2007_;
            if _e594 {
                continue;
            }
            let _e595 = uv_11;
            let _e596 = size_7;
            let _e598 = gl_FragCoord_1;
            offset_14 = ((_e595 * _e596) - _e598.xy);
            let _e602 = gl_FragCoord_1[2u];
            let _e603 = (*depthSlope_2);
            let _e604 = offset_14;
            expected = (_e602 + dot(_e603, _e604));
            let _e607 = d_26;
            let _e608 = expected;
            let _e612 = gl_FragCoord_1[2u];
            let _e616 = offset_14[0u];
            let _e620 = offset_14[1u];
            if (abs((_e607 - _e608)) <= ((0.0000001f + (0.000002f * _e612)) * ((1f + abs(_e616)) + abs(_e620)))) {
                continue;
            }
            let _e626 = unnamed_1.cameraInverse;
            let _e627 = center_3;
            let _e628 = d_26;
            hit_3 = (_e626 * vec4<f32>(_e627.x, _e627.y, _e628, 1f));
            let _e634 = hit_3[3u];
            let _e635 = hit_3;
            let _e638 = (_e635.xyz / vec3(_e634));
            hit_3[0u] = _e638.x;
            hit_3[1u] = _e638.y;
            hit_3[2u] = _e638.z;
            let _e645 = hit_3;
            let _e647 = (*p_16);
            let _e649 = plane_12;
            let _e651 = clearance;
            if (dot((_e645.xyz - _e647), _e649) <= _e651) {
                continue;
            }
            let _e653 = (*p_16);
            let _e654 = plane_12;
            let _e656 = (*l_8);
            let _e657 = t_3;
            let _e660 = reach_6;
            q_16 = (_e653 + (((_e654 * 0.02f) + (_e656 * _e657)) * _e660));
            let _e664 = unnamed.camera;
            let _e666 = q_16;
            let _e669 = unnamed.camera;
            let _e671 = hit_3;
            gap_5 = (distance(_e664.xyz, _e666) - distance(_e669.xyz, _e671.xyz));
            let _e675 = gap_5;
            let _e676 = reach_6;
            let _e679 = gap_5;
            let _e680 = reach_6;
            if ((_e675 > (0.01f * _e676)) && (_e679 < _e680)) {
                let _e683 = k_6;
                let _e687 = weight_2;
                return mix(1f, (f32((_e683 - 1i)) / 8f), _e687);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e689 = k_6;
            k_6 = (_e689 + 1i);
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
    let _e32 = gl_FragDepth;
    let _e33 = pixel;
    return FragmentOutput(_e32, _e33);
}
