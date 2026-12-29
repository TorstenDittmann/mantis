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
var<private> keptSpecular: f32;
var<private> keptSnow: f32;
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
var<private> instanceTint_1: vec3<f32>;
var<private> turn0_1: vec4<f32>;
var<private> turn1_1: vec4<f32>;
var<private> turn2_1: vec4<f32>;
var<private> swayed_1: vec3<f32>;
var<private> pixel: vec4<f32>;
var<private> cardPlace_1: vec4<f32>;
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
var<private> snowShare: f32;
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

    let _e371 = screenPosition[3u];
    reach = _e371;
    let _e372 = reach;
    if (_e372 <= 0f) {
        return 1f;
    }
    let _e374 = screenPosition;
    let _e377 = screenPosition[2u];
    ndc = (_e374.xy / vec2(_e377));
    let _e380 = ndc;
    uv = ((_e380 * 0.5f) + vec2(0.5f));
    let _e385 = uv[1u];
    uv[1u] = (1f - _e385);
    let _e388 = uv;
    let _e389 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e388, 0f);
    d = _e389.x;
    let _e391 = d;
    if (_e391 <= 0f) {
        return 1f;
    }
    let _e394 = unnamed_1.cameraInverse;
    let _e395 = ndc;
    let _e396 = d;
    hit = (_e394 * vec4<f32>(_e395.x, _e395.y, _e396, 1f));
    let _e402 = hit[3u];
    let _e403 = hit;
    let _e406 = (_e403.xyz / vec3(_e402));
    hit[0u] = _e406.x;
    hit[1u] = _e406.y;
    hit[2u] = _e406.z;
    let _e413 = hit;
    let _e415 = world;
    behind = (_e413.xyz - _e415);
    let _e417 = behind;
    let _e418 = world;
    let _e420 = unnamed.camera;
    if (dot(_e417, (_e418 - _e420.xyz)) > 0f) {
        let _e425 = behind;
        local = length(_e425);
    } else {
        local = 0f;
    }
    let _e427 = local;
    gap = _e427;
    let _e428 = reach;
    let _e429 = gap;
    return smoothstep(0f, _e428, _e429);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e363 = surfaceMode[3u];
    return i32(_e363);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e363 = (*c);
    (*c) = clamp(_e363, vec3(0f), vec3(1f));
    let _e367 = (*c);
    let _e372 = (*c);
    let _e374 = (*c);
    return select(((pow(_e367, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e372 * 12.92f), (_e374 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e363 = (*c_1);
    let _e369 = (*c_1);
    let _e372 = (*c_1);
    return select(pow(((_e363 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e369 / vec3(12.92f)), (_e372 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e365 = unnamed_1.hazeColors[1i];
    let _e367 = (*light);
    let _e370 = (*light);
    return (_e365.xyz * ((0.42f * pow(_e367, 38f)) + (0.29f * pow(_e370, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e366 = unnamed.sun;
    let _e369 = unnamed.sun;
    if (dot(_e366.xyz, _e369.xyz) > 0.00000000000000000001f) {
        let _e373 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e373, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e377 = local_1;
    away = _e377;
    let _e379 = unnamed.fog;
    let _e383 = unnamed_1.hazeColors[0i];
    let _e385 = away;
    return mix(_e379.xyz, _e383.xyz, vec3(_e385));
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

    let _e373 = unnamed.fog[3u];
    if (_e373 <= 0f) {
        let _e375 = (*c_2);
        return _e375;
    }
    let _e376 = world;
    let _e378 = unnamed.camera;
    path = (_e376 - _e378.xyz);
    let _e381 = path;
    dist = length(_e381);
    let _e383 = path;
    let _e384 = dist;
    let _e389 = unnamed.sun;
    light_2 = max(0f, dot((_e383 / vec3(max(_e384, 0.001f))), _e389.xyz));
    let _e395 = unnamed.fog[3u];
    let _e397 = dist;
    let _e402 = world[1u];
    air = (1f - exp(((-(_e395) * max(0f, (_e397 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e402 * 0.05f)), 0f, 1f))))));
    let _e411 = light_2;
    param = _e411;
    let _e412 = hazeColor_u0028_f1_u003b((&param));
    let _e413 = light_2;
    param_1 = _e413;
    let _e414 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e412 + _e414);
    let _e416 = (*c_2);
    let _e417 = airColor;
    param_2 = _e417;
    let _e418 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e419 = air;
    return mix(_e416, _e418, vec3(_e419));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e366 = unnamed_1.bakedLight[0i];
    let _e369 = (*x);
    let _e370 = (*y);
    let _e373 = textureLoad(environmentMapTexture, (vec2<i32>(_e366.xy) + vec2<i32>(_e369, _e370)), 0i);
    return _e373;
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
    var phi_5113_: bool;
    var phi_5120_: bool;

    let _e385 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e385.xyz);
    phi_5113_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e392 = unnamed_1.bakedLight[0i][2u];
        phi_5113_ = (_e392 < 0.5f);
    }
    let _e395 = phi_5113_;
    phi_5120_ = _e395;
    if !(_e395) {
        let _e398 = count[0u];
        phi_5120_ = (_e398 < 1i);
    }
    let _e401 = phi_5120_;
    if _e401 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e402 = world;
    let _e405 = unnamed_1.bakedLight[1i];
    let _e410 = unnamed_1.bakedLight[2i];
    cell = ((_e402 - _e405.xyz) / _e410.xyz);
    let _e413 = count;
    last = vec3<f32>((_e413 - vec3(1i)));
    let _e417 = cell;
    let _e419 = cell;
    let _e420 = last;
    beyond = max(-(_e417), (_e419 - _e420));
    let _e424 = beyond[0u];
    let _e426 = beyond[1u];
    let _e428 = beyond[2u];
    if (max(_e424, max(_e426, _e428)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e432 = cell;
    let _e436 = last;
    at = vec3<i32>(clamp(floor((_e432 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e436));
    let _e442 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e442) / 8i);
    let _e446 = at[2u];
    let _e448 = count[1u];
    let _e451 = at[1u];
    let _e454 = count[0u];
    let _e457 = at[0u];
    index = ((((_e446 * _e448) + _e451) * _e454) + _e457);
    let _e459 = index;
    let _e460 = columns;
    x_1 = ((_e459 - (i32(floor((f32(_e459) / f32(_e460)))) * _e460)) * 8i);
    let _e472 = unnamed_1.bakedLight[1i][3u];
    let _e474 = index;
    let _e475 = columns;
    y_1 = (i32(_e472) + ((_e474 / _e475) * 9i));
    let _e479 = x_1;
    param_3 = (_e479 + 3i);
    let _e481 = y_1;
    param_4 = _e481;
    let _e482 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e482.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e485 = (*n);
    across = vec4<f32>(1f, _e485.x, _e485.y, _e485.z);
    let _e490 = x_1;
    param_5 = _e490;
    let _e491 = y_1;
    param_6 = _e491;
    let _e492 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e493 = across;
    let _e495 = x_1;
    param_7 = (_e495 + 1i);
    let _e497 = y_1;
    param_8 = _e497;
    let _e498 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e499 = across;
    let _e501 = x_1;
    param_9 = (_e501 + 2i);
    let _e503 = y_1;
    param_10 = _e503;
    let _e504 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e505 = across;
    light_3 = vec3<f32>(dot(_e492, _e493), dot(_e498, _e499), dot(_e504, _e505));
    let _e508 = light_3;
    let _e512 = unnamed_1.skyLight[1i];
    let _e517 = unnamed.sun[3u];
    param_11 = ((max(_e508, vec3<f32>(0f, 0f, 0f)) * _e512.xyz) * _e517);
    let _e519 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e519;
}

fn debugDraw_u0028_() -> i32 {
    let _e363 = surfaceMode[2u];
    return i32(_e363);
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
    let _e377 = (*view);
    if (_e377 == 1i) {
        let _e379 = (*base);
        param_12 = _e379;
        let _e380 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e380;
    } else {
        let _e381 = (*view);
        if (_e381 == 2i) {
            let _e383 = (*n_1);
            c_3 = clamp(((_e383 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e390 = (*view);
            if (_e390 == 3i) {
                let _e392 = (*roughness);
                c_3 = vec3(_e392);
            } else {
                let _e394 = (*view);
                if (_e394 == 4i) {
                    let _e396 = world;
                    let _e398 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e396, _e398.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e407 = (*view);
                    if (_e407 == 5i) {
                        let _e409 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e409 + 1i)) * 10368889u) & 16777215u);
                        let _e414 = id;
                        let _e418 = id;
                        let _e423 = id;
                        c_3 = (vec3<f32>(f32((_e414 >> u32(16i))), f32(((_e418 >> u32(8i)) & 255u)), f32((_e423 & 255u))) / vec3(255f));
                    } else {
                        let _e429 = (*view);
                        if (_e429 == 6i) {
                            let _e431 = (*direct);
                            param_13 = _e431;
                            let _e432 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e432;
                        } else {
                            let _e433 = (*view);
                            if (_e433 == 7i) {
                                let _e435 = (*indirect);
                                param_14 = _e435;
                                let _e436 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e436;
                            } else {
                                let _e437 = (*view);
                                if (_e437 == 8i) {
                                    let _e439 = (*reflection);
                                    param_15 = _e439;
                                    let _e440 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e440;
                                } else {
                                    let _e441 = (*view);
                                    if (_e441 == 9i) {
                                        let _e443 = (*shadow);
                                        c_3 = vec3(_e443);
                                    } else {
                                        let _e445 = (*view);
                                        if (_e445 == 12i) {
                                            let _e447 = (*n_1);
                                            param_16 = _e447;
                                            let _e448 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e448;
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
    let _e449 = c_3;
    return vec4<f32>(_e449.x, _e449.y, _e449.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e368 = unnamed_1.rainMap[2i][1u];
    side = i32(_e368);
    let _e370 = side;
    let _e372 = (*at_1);
    (*at_1) = (_e372 & vec2((_e370 - 1i)));
    let _e375 = (*layer);
    let _e376 = side;
    let _e382 = (*at_1)[0u];
    let _e387 = (*at_1)[1u];
    let _e389 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e375 * (_e376 >> u32(2i)))) + (_e382 >> u32(2i))), _e387), 0i);
    let _e391 = (*at_1)[0u];
    let _e392 = (_e391 & 3i);
    return select(select(select(_e389[0i], _e389[1i], (1i == _e392)), _e389[2i], (2i == _e392)), _e389[3i], (3i == _e392));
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
    var phi_3313_: bool;

    let _e383 = (*layer_1);
    if (_e383 == 0i) {
        let _e388 = unnamed_1.rainMap[2i][2u];
        local_2 = _e388;
    } else {
        let _e392 = unnamed_1.rainMap[2i][3u];
        local_2 = _e392;
    }
    let _e393 = local_2;
    if (_e393 < 0.5f) {
        return 0f;
    }
    let _e395 = (*layer_1);
    let _e398 = unnamed_1.rainMap[_e395];
    window = _e398;
    let _e399 = (*p);
    let _e401 = window;
    let _e404 = (*p)[1u];
    let _e410 = unnamed_1.rainMap[2i][0u];
    let _e413 = (*n_2);
    at_2 = ((((_e399.xz + (_e401.zw * _e404)) / vec2(_e410)) + (_e413.xz * 1.5f)) - vec2(0.5f));
    let _e420 = (*p)[1u];
    let _e424 = unnamed_1.rainMap[2i][0u];
    let _e427 = (*n_2)[1u];
    height = (_e420 + ((1.5f * _e424) * _e427));
    let _e430 = at_2;
    first = floor(_e430);
    let _e432 = first;
    let _e433 = window;
    inside = (_e432 - _e433.xy);
    let _e436 = inside;
    let _e438 = any((_e436 < vec2<f32>(0f, 0f)));
    phi_3313_ = _e438;
    if !(_e438) {
        let _e440 = inside;
        let _e444 = unnamed_1.rainMap[2i][1u];
        phi_3313_ = any((_e440 >= vec2((_e444 - 1f))));
    }
    let _e450 = phi_3313_;
    if _e450 {
        return 0f;
    }
    let _e451 = first;
    texel = vec2<i32>(_e451);
    let _e453 = at_2;
    let _e454 = first;
    f = (_e453 - _e454);
    let _e456 = texel;
    param_17 = _e456;
    let _e457 = (*layer_1);
    param_18 = _e457;
    let _e458 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e459 = texel;
    param_19 = (_e459 + vec2<i32>(1i, 0i));
    let _e461 = (*layer_1);
    param_20 = _e461;
    let _e462 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e463 = texel;
    param_21 = (_e463 + vec2<i32>(0i, 1i));
    let _e465 = (*layer_1);
    param_22 = _e465;
    let _e466 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e467 = texel;
    param_23 = (_e467 + vec2<i32>(1i, 1i));
    let _e469 = (*layer_1);
    param_24 = _e469;
    let _e470 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e458, _e462, _e466, _e470);
    let _e472 = above;
    let _e473 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e472 > vec4(_e473)));
    let _e478 = covered[0u];
    let _e480 = covered[1u];
    let _e482 = f[0u];
    let _e485 = covered[2u];
    let _e487 = covered[3u];
    let _e489 = f[0u];
    let _e492 = f[1u];
    return mix(mix(_e478, _e480, _e482), mix(_e485, _e487, _e489), _e492);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e366 = (*v);
    let _e367 = (*v);
    length2_ = dot(_e366, _e367);
    let _e369 = length2_;
    if (_e369 > 0.00000000000000000001f) {
        let _e371 = (*v);
        let _e372 = length2_;
        local_3 = (_e371 * inverseSqrt(_e372));
    } else {
        let _e375 = (*fallback);
        local_3 = _e375;
    }
    let _e376 = local_3;
    return _e376;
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

    let _e376 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e376);
    let _e380 = unnamed_1.weatherData[2i];
    let _e385 = unnamed_1.weatherData[3i][3u];
    slant = (_e380.xy / vec2(max(_e385, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e389 = i;
        if (_e389 < 8i) {
            let _e391 = i;
            let _e392 = count_1;
            if (_e391 >= _e392) {
                break;
            }
            let _e394 = i;
            let _e399 = unnamed_1.weatherData[(4i + (2i * _e394))];
            lo = _e399.xyz;
            let _e401 = i;
            let _e406 = unnamed_1.weatherData[(5i + (2i * _e401))];
            hi = _e406.xyz;
            let _e409 = lo[1u];
            let _e411 = (*p_1)[1u];
            h = (_e409 - _e411);
            let _e413 = h;
            if (_e413 < 0f) {
                continue;
            }
            let _e415 = (*p_1);
            let _e417 = slant;
            let _e418 = h;
            q = (_e415.xz - (_e417 * _e418));
            let _e422 = q[0u];
            let _e424 = lo[0u];
            let _e427 = hi[0u];
            let _e429 = q[0u];
            let _e433 = q[1u];
            let _e435 = lo[2u];
            let _e438 = hi[2u];
            let _e440 = q[1u];
            inside_1 = min(min((_e422 - _e424), (_e427 - _e429)), min((_e433 - _e435), (_e438 - _e440)));
            let _e444 = h;
            edge = (0.08f + (0.03f * _e444));
            let _e447 = cover;
            let _e448 = edge;
            let _e450 = edge;
            let _e451 = inside_1;
            cover = max(_e447, smoothstep(-(_e448), _e450, _e451));
            continue;
        } else {
            break;
        }
        continuing {
            let _e454 = i;
            i = (_e454 + 1i);
        }
    }
    let _e456 = cover;
    return _e456;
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

    let _e378 = unnamed_1.weatherData[1i][2u];
    flash = _e378;
    let _e379 = flash;
    if (NO_WEATHER || (_e379 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e382 = world;
    param_25 = _e382;
    let _e383 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e384 = surfaceNormal;
    param_26 = _e384;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e385 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e386 = world;
    param_28 = _e386;
    param_29 = _e385;
    param_30 = 0i;
    let _e387 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e383, _e387);
    let _e389 = cover_1;
    open = (1f - (0.75f * _e389));
    let _e392 = flash;
    let _e393 = open;
    let _e397 = unnamed_1.weatherData[3i];
    let _e400 = (*base_1);
    let _e402 = (*metallic);
    let _e405 = (*ao);
    let _e408 = (*n_3)[1u];
    return (((((_e397.xyz * (_e392 * _e393)) * _e400) * (1f - _e402)) * _e405) * (0.35f + (0.65f * max(_e408, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e364 = (*uv_1);
    let _e365 = (*pitch);
    let _e370 = (*pitch);
    return ((vec2(1f) + (_e364 * (_e365 - 2f))) / vec2(_e370));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4171_: bool;

    let _e364 = (*ray);
    a = abs(_e364);
    let _e367 = a[0u];
    let _e369 = a[1u];
    let _e370 = (_e367 >= _e369);
    phi_4171_ = _e370;
    if _e370 {
        let _e372 = a[0u];
        let _e374 = a[2u];
        phi_4171_ = (_e372 >= _e374);
    }
    let _e377 = phi_4171_;
    if _e377 {
        let _e379 = (*ray)[0u];
        return select(1i, 0i, (_e379 >= 0f));
    }
    let _e383 = a[1u];
    let _e385 = a[2u];
    if (_e383 >= _e385) {
        let _e388 = (*ray)[1u];
        return select(3i, 2i, (_e388 >= 0f));
    }
    let _e392 = (*ray)[2u];
    return select(5i, 4i, (_e392 >= 0f));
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

    let _e372 = (*d_1);
    param_31 = _e372;
    let _e373 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e373;
    let _e374 = face;
    if (_e374 < 2i) {
        let _e376 = face;
        if (_e376 == 0i) {
            let _e379 = (*d_1)[2u];
            local_4 = -(_e379);
        } else {
            let _e382 = (*d_1)[2u];
            local_4 = _e382;
        }
        let _e383 = local_4;
        let _e385 = (*d_1)[1u];
        let _e389 = (*d_1)[0u];
        st = (vec2<f32>(_e383, -(_e385)) / vec2(abs(_e389)));
    } else {
        let _e393 = face;
        if (_e393 < 4i) {
            let _e396 = (*d_1)[0u];
            let _e397 = face;
            if (_e397 == 2i) {
                let _e400 = (*d_1)[2u];
                local_5 = _e400;
            } else {
                let _e402 = (*d_1)[2u];
                local_5 = -(_e402);
            }
            let _e404 = local_5;
            let _e407 = (*d_1)[1u];
            st = (vec2<f32>(_e396, _e404) / vec2(abs(_e407)));
        } else {
            let _e411 = face;
            if (_e411 == 4i) {
                let _e414 = (*d_1)[0u];
                local_6 = _e414;
            } else {
                let _e416 = (*d_1)[0u];
                local_6 = -(_e416);
            }
            let _e418 = local_6;
            let _e420 = (*d_1)[1u];
            let _e424 = (*d_1)[2u];
            st = (vec2<f32>(_e418, -(_e420)) / vec2(abs(_e424)));
        }
    }
    let _e428 = face;
    let _e431 = st;
    param_32 = ((_e431 * 0.5f) + vec2(0.5f));
    let _e435 = (*pitch_1);
    param_33 = _e435;
    let _e436 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e428), 0f) + _e436);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e372 = (*area)[2u];
    side_1 = _e372;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e373 = i_1;
        let _e374 = (*level);
        if (_e373 < _e374) {
            let _e376 = side_1;
            let _e378 = firstRow;
            firstRow = (_e378 + (_e376 + 2f));
            let _e380 = side_1;
            side_1 = max((0.5f * _e380), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e383 = i_1;
            i_1 = (_e383 + 1i);
        }
    }
    let _e385 = side_1;
    let _e387 = (*d_2);
    param_34 = _e387;
    param_35 = (_e385 + 2f);
    let _e388 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e389 = side_1;
    at_3 = (_e388 * (_e389 + 2f));
    let _e392 = (*area);
    let _e395 = at_3[0u];
    let _e397 = at_3[1u];
    let _e398 = firstRow;
    let _e402 = textureDimensions(environmentMapTexture, 0i);
    let _e406 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e392.xy + vec2<f32>(_e395, (_e397 + _e398))) / vec2<f32>(vec2<i32>(_e402))), 0f);
    return _e406;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e369 = (*area_1)[2u];
    let _e370 = (*level_1);
    side_2 = (_e369 * exp2(-(f32(_e370))));
    let _e376 = (*area_1)[2u];
    let _e377 = side_2;
    let _e379 = (*level_1);
    firstRow_1 = (2f * ((_e376 - _e377) + f32(_e379)));
    let _e383 = (*spot);
    let _e390 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e383) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e390) + vec2(1f));
    let _e394 = (*area_1);
    let _e397 = at_4[0u];
    let _e399 = at_4[1u];
    let _e400 = firstRow_1;
    let _e404 = textureDimensions(environmentMapTexture, 0i);
    let _e408 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e394.xy + vec2<f32>(_e397, (_e399 + _e400))) / vec2<f32>(vec2<i32>(_e404))), 0f);
    return _e408;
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
    var phi_7727_: bool;
    var phi_8276_: bool;
    var phi_8380_: bool;
    var phi_8411_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e461 = liveSum;
        return _e461;
    }
    let _e465 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e465);
    i_2 = 0i;
    loop {
        let _e467 = i_2;
        if (_e467 < 4i) {
            let _e469 = i_2;
            let _e470 = count_2;
            let _e471 = (_e469 >= _e470);
            phi_7727_ = _e471;
            if !(_e471) {
                let _e474 = liveSum[3u];
                phi_7727_ = (_e474 >= 1f);
            }
            let _e477 = phi_7727_;
            if _e477 {
                break;
            }
            let _e478 = i_2;
            let _e483 = unnamed_1.liveProbes[(1i + (3i * _e478))];
            shape = _e483;
            let _e484 = i_2;
            let _e489 = unnamed_1.liveProbes[(2i + (3i * _e484))];
            size = _e489;
            let _e490 = i_2;
            let _e495 = unnamed_1.liveProbes[(3i + (3i * _e490))];
            area_2 = _e495;
            let _e496 = size;
            let _e498 = world;
            let _e499 = shape;
            inside_2 = (_e496.xyz - abs((_e498 - _e499.xyz)));
            let _e505 = inside_2[0u];
            let _e507 = inside_2[2u];
            margin = min(_e505, _e507);
            let _e510 = area_2[3u];
            if (_e510 < 0.5f) {
                let _e512 = margin;
                let _e514 = inside_2[1u];
                margin = min(_e512, _e514);
            }
            let _e516 = margin;
            let _e518 = inside_2[1u];
            if (min(_e516, _e518) <= 0f) {
                continue;
            }
            let _e522 = shape[3u];
            if (_e522 > 0f) {
                let _e524 = margin;
                let _e526 = shape[3u];
                local_7 = min((_e524 / _e526), 1f);
            } else {
                local_7 = 1f;
            }
            let _e529 = local_7;
            let _e531 = liveSum[3u];
            w = min(_e529, (1f - _e531));
            let _e535 = area_2[3u];
            if (_e535 > 0.5f) {
                let _e538 = (*n_4)[1u];
                let _e540 = w;
                w = (_e540 * smoothstep(0.9f, 0.97f, _e538));
                let _e542 = w;
                if (_e542 <= 0f) {
                    continue;
                }
                let _e546 = unnamed_1.liveProbes[15i];
                let _e547 = world;
                eyeDepth = dot(_e546, vec4<f32>(_e547.x, _e547.y, _e547.z, 1f));
                let _e554 = unnamed.camera;
                let _e556 = world;
                eyeDistance = distance(_e554.xyz, _e556);
                rayRun = 0f;
                let _e560 = unnamed_1.liveProbes[13i];
                let _e561 = world;
                let _e569 = unnamed_1.liveProbes[14i];
                let _e570 = world;
                let _e577 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e560, vec4<f32>(_e561.x, _e561.y, _e561.z, 1f)), dot(_e569, vec4<f32>(_e570.x, _e570.y, _e570.z, 1f))) / vec2(_e577));
                k = 0i;
                loop {
                    let _e580 = k;
                    if (_e580 < 2i) {
                        let _e582 = eyeDistance;
                        let _e583 = area_2;
                        param_36 = _e583;
                        let _e584 = spot_1;
                        param_37 = _e584;
                        param_38 = 0i;
                        let _e585 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
                        let _e587 = eyeDepth;
                        rayRun = clamp((_e582 * ((1f / max((_e585.w * _e587), 0.0001f)) - 1f)), 0f, 500f);
                        let _e594 = world;
                        let _e595 = rayRun;
                        let _e596 = (*r);
                        let _e598 = (_e594 + (_e596 * _e595));
                        seenAt = vec4<f32>(_e598.x, _e598.y, _e598.z, 1f);
                        let _e604 = world[1u];
                        let _e607 = seenAt[1u];
                        seenAt[1u] = ((2f * _e604) - _e607);
                        let _e612 = unnamed_1.liveProbes[13i];
                        let _e613 = seenAt;
                        let _e617 = unnamed_1.liveProbes[14i];
                        let _e618 = seenAt;
                        let _e623 = unnamed_1.liveProbes[15i];
                        let _e624 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e612, _e613), dot(_e617, _e618)) / vec2(max(dot(_e623, _e624), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e629 = k;
                        k = (_e629 + 1i);
                    }
                }
                let _e632 = area_2[2u];
                let _e634 = (*roughness_1);
                let _e635 = (*roughness_1);
                let _e640 = rayRun;
                let _e642 = eyeDistance;
                let _e643 = rayRun;
                let _e648 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e632) * max(((_e634 * _e635) - 0.002025f), 0f)) * _e640) / (_e642 + _e643)) * length(_e648.xyz)) / 1.8f);
                let _e653 = spread;
                if (_e653 < 1f) {
                    let _e655 = spread;
                    let _e656 = spread;
                    local_8 = (_e655 * _e656);
                } else {
                    let _e658 = spread;
                    let _e662 = area_2[2u];
                    local_8 = min((1f + log2(_e658)), (log2(_e662) - 3f));
                }
                let _e666 = local_8;
                level_2 = _e666;
                let _e667 = level_2;
                if (_e667 > 1f) {
                    let _e669 = level_2;
                    let _e671 = level_2;
                    level_2 = (floor(_e669) + ((exp2((2f * fract(_e671))) - 1f) / 3f));
                }
                let _e678 = level_2;
                let _e681 = area_2;
                param_39 = _e681;
                let _e682 = spot_1;
                param_40 = _e682;
                param_41 = i32(floor(_e678));
                let _e683 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                let _e685 = level_2;
                let _e688 = area_2;
                param_42 = _e688;
                let _e689 = spot_1;
                param_43 = _e689;
                param_44 = i32(ceil(_e685));
                let _e690 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                let _e692 = level_2;
                light_4 = mix(_e683.xyz, _e690.xyz, vec3(fract(_e692)));
                let _e696 = light_4;
                let _e698 = size[3u];
                let _e699 = (_e696 * _e698);
                let _e704 = w;
                let _e706 = liveSum;
                liveSum = (_e706 + (vec4<f32>(_e699.x, _e699.y, _e699.z, 1f) * _e704));
                let _e708 = w;
                let _e709 = mirrorShare;
                mirrorShare = (_e709 + _e708);
                continue;
            }
            let _e711 = world;
            let _e712 = shape;
            from_ = (_e711 - _e712.xyz);
            let _e715 = from_;
            let _e716 = (*n_4);
            let _e717 = from_;
            start = (_e715 + (_e716 * (0.02f + (0.01f * length(_e717)))));
            let _e723 = start;
            away_1 = length(_e723);
            let _e725 = start;
            let _e726 = away_1;
            side_3 = (_e725 / vec3(_e726));
            let _e729 = (*r);
            let _e730 = (*r);
            let _e731 = side_3;
            let _e733 = side_3;
            across_1 = (_e729 - (_e733 * dot(_e730, _e731)));
            let _e736 = across_1;
            rayBend = length(_e736);
            let _e738 = rayBend;
            let _e739 = (*r);
            let _e740 = side_3;
            rayArc = atan2(_e738, dot(_e739, _e740));
            let _e743 = rayBend;
            let _e745 = across_1;
            across_1 = (_e745 / vec3(max(_e743, 0.0001f)));
            let _e748 = away_1;
            let _e749 = area_2;
            param_45 = _e749;
            let _e750 = side_3;
            param_46 = _e750;
            param_47 = 0i;
            let _e751 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
            open_1 = ((_e748 * _e751.w) < 1.04f);
            let _e755 = open_1;
            rayHidden = !(_e755);
            last_1 = 0f;
            hit_1 = -1f;
            let _e758 = area_2[2u];
            texel_1 = (3f / _e758);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e760 = (*r);
            at_5 = _e760;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e761 = k_1;
                if (_e761 < 56i) {
                    let _e763 = last_1;
                    let _e764 = rayArc;
                    if (_e763 >= _e764) {
                        break;
                    }
                    let _e766 = last_1;
                    let _e767 = stride;
                    let _e768 = rayArc;
                    let _e769 = last_1;
                    let _e771 = k_1;
                    let _e777 = rayArc;
                    angle = min((_e766 + max(_e767, ((_e768 - _e769) / f32((56i - _e771))))), _e777);
                    let _e779 = angle;
                    let _e781 = side_3;
                    let _e783 = angle;
                    let _e785 = across_1;
                    d_3 = ((_e781 * cos(_e779)) + (_e785 * sin(_e783)));
                    let _e788 = away_1;
                    let _e789 = rayBend;
                    let _e791 = rayArc;
                    let _e792 = angle;
                    rayFar = ((_e788 * _e789) / max(sin((_e791 - _e792)), 0.00001f));
                    let _e797 = rayFar;
                    let _e798 = area_2;
                    param_48 = _e798;
                    let _e799 = d_3;
                    param_49 = _e799;
                    param_50 = 0i;
                    let _e800 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                    reach_1 = (_e797 * _e800.w);
                    let _e803 = reach_1;
                    if (_e803 > 1.02f) {
                        local_9 = 0.036f;
                    } else {
                        let _e805 = reach_1;
                        local_9 = clamp((0.36f * (1f - _e805)), 0.0125f, 0.0714f);
                    }
                    let _e809 = local_9;
                    stride = _e809;
                    let _e810 = reach_1;
                    if (_e810 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e812 = d_3;
                        at_5 = _e812;
                    } else {
                        let _e813 = open_1;
                        if _e813 {
                            let _e814 = last_1;
                            lo_1 = _e814;
                            let _e815 = angle;
                            hi_1 = _e815;
                            b = 0i;
                            loop {
                                let _e816 = b;
                                if (_e816 < 5i) {
                                    let _e818 = lo_1;
                                    let _e819 = hi_1;
                                    mid = (0.5f * (_e818 + _e819));
                                    let _e822 = mid;
                                    let _e824 = side_3;
                                    let _e826 = mid;
                                    let _e828 = across_1;
                                    d_3 = ((_e824 * cos(_e822)) + (_e828 * sin(_e826)));
                                    let _e831 = away_1;
                                    let _e832 = rayBend;
                                    let _e834 = area_2;
                                    param_51 = _e834;
                                    let _e835 = d_3;
                                    param_52 = _e835;
                                    param_53 = 0i;
                                    let _e836 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                                    let _e839 = rayArc;
                                    let _e840 = mid;
                                    if (((_e831 * _e832) * _e836.w) > sin((_e839 - _e840))) {
                                        let _e844 = mid;
                                        hi_1 = _e844;
                                    } else {
                                        let _e845 = mid;
                                        lo_1 = _e845;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e846 = b;
                                    b = (_e846 + 1i);
                                }
                            }
                            let _e848 = hi_1;
                            let _e849 = texel_1;
                            let _e852 = side_3;
                            let _e854 = hi_1;
                            let _e855 = texel_1;
                            let _e858 = across_1;
                            let _e861 = area_2;
                            param_54 = _e861;
                            param_55 = ((_e852 * cos((_e848 + _e849))) + (_e858 * sin((_e854 + _e855))));
                            param_56 = 0i;
                            let _e862 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
                            beyond_1 = _e862.w;
                            let _e864 = away_1;
                            let _e865 = hi_1;
                            let _e868 = rayArc;
                            let _e869 = hi_1;
                            rayRun_1 = ((_e864 * sin(_e865)) / max(sin((_e868 - _e869)), 0.00001f));
                            let _e874 = hi_1;
                            let _e875 = texel_1;
                            let _e878 = side_3;
                            let _e880 = hi_1;
                            let _e881 = texel_1;
                            let _e884 = across_1;
                            at_5 = ((_e878 * cos((_e874 - _e875))) + (_e884 * sin((_e880 - _e881))));
                            let _e887 = area_2;
                            param_57 = _e887;
                            let _e888 = at_5;
                            param_58 = _e888;
                            param_59 = 0i;
                            let _e889 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
                            before = _e889.w;
                            let _e891 = before;
                            let _e892 = beyond_1;
                            jump = (_e891 <= (0.85f * _e892));
                            let _e895 = jump;
                            let _e896 = !(_e895);
                            phi_8276_ = _e896;
                            if _e896 {
                                let _e897 = before;
                                let _e898 = beyond_1;
                                phi_8276_ = (_e897 < (0.97f * _e898));
                            }
                            let _e902 = phi_8276_;
                            if _e902 {
                                let _e903 = hi_1;
                                let _e904 = texel_1;
                                let _e908 = side_3;
                                let _e910 = hi_1;
                                let _e911 = texel_1;
                                let _e915 = across_1;
                                let _e918 = area_2;
                                param_60 = _e918;
                                param_61 = ((_e908 * cos((_e903 + (2f * _e904)))) + (_e915 * sin((_e910 + (2f * _e911)))));
                                param_62 = 0i;
                                let _e919 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
                                further = _e919.w;
                                let _e921 = hi_1;
                                let _e922 = texel_1;
                                let _e926 = side_3;
                                let _e928 = hi_1;
                                let _e929 = texel_1;
                                let _e933 = across_1;
                                let _e936 = area_2;
                                param_63 = _e936;
                                param_64 = ((_e926 * cos((_e921 - (2f * _e922)))) + (_e933 * sin((_e928 - (2f * _e929)))));
                                param_65 = 0i;
                                let _e937 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_63), (&param_64), (&param_65));
                                earlier = _e937.w;
                                let _e939 = beyond_1;
                                let _e940 = before;
                                let _e942 = further;
                                let _e943 = beyond_1;
                                let _e946 = before;
                                let _e947 = earlier;
                                jump = ((_e939 - _e940) > (3f * max(abs((_e942 - _e943)), abs((_e946 - _e947)))));
                            }
                            let _e953 = jump;
                            if !(_e953) {
                                let _e955 = hi_1;
                                let _e957 = side_3;
                                let _e959 = hi_1;
                                let _e961 = across_1;
                                at_5 = ((_e957 * cos(_e955)) + (_e961 * sin(_e959)));
                                let _e964 = rayRun_1;
                                hit_1 = _e964;
                                break;
                            }
                            open_1 = false;
                            let _e965 = hi_1;
                            edge_1 = _e965;
                            let _e966 = beyond_1;
                            edgeFar = (1f / max(_e966, 0.0001f));
                            let _e969 = away_1;
                            let _e970 = rayBend;
                            let _e972 = rayArc;
                            let _e973 = hi_1;
                            let _e978 = edgeFar;
                            gap_1 = (((_e969 * _e970) / max(sin((_e972 - _e973)), 0.00001f)) - _e978);
                        }
                    }
                    let _e980 = open_1;
                    let _e981 = !(_e980);
                    phi_8380_ = _e981;
                    if _e981 {
                        let _e982 = gap_1;
                        let _e983 = angle;
                        let _e984 = edge_1;
                        let _e987 = edgeFar;
                        phi_8380_ = (_e982 < min(((0.7f * (_e983 - _e984)) * _e987), 1f));
                    }
                    let _e992 = phi_8380_;
                    if _e992 {
                        let _e993 = edge_1;
                        let _e994 = texel_1;
                        let _e997 = side_3;
                        let _e999 = edge_1;
                        let _e1000 = texel_1;
                        let _e1003 = across_1;
                        at_5 = ((_e997 * cos((_e993 + _e994))) + (_e1003 * sin((_e999 + _e1000))));
                        let _e1006 = rayRun_1;
                        hit_1 = _e1006;
                        break;
                    }
                    let _e1007 = angle;
                    last_1 = _e1007;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1008 = k_1;
                    k_1 = (_e1008 + 1i);
                }
            }
            let _e1010 = rayHidden;
            phi_8411_ = _e1010;
            if !(_e1010) {
                let _e1012 = open_1;
                let _e1014 = hit_1;
                phi_8411_ = (!(_e1012) && (_e1014 < 0f));
            }
            let _e1018 = phi_8411_;
            if _e1018 {
                let _e1019 = (*roughness_1);
                local_10 = max(_e1019, 0.5f);
            } else {
                let _e1021 = (*roughness_1);
                local_10 = _e1021;
            }
            let _e1022 = local_10;
            coneWidth = _e1022;
            let _e1023 = hit_1;
            if (_e1023 >= 0f) {
                let _e1025 = (*roughness_1);
                let _e1026 = hit_1;
                let _e1027 = area_2;
                param_66 = _e1027;
                let _e1028 = at_5;
                param_67 = _e1028;
                param_68 = 0i;
                let _e1029 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_66), (&param_67), (&param_68));
                coneWidth = min((_e1025 * sqrt(min((_e1026 * _e1029.w), 4f))), 1f);
            }
            let _e1036 = coneWidth;
            level_3 = (5f * _e1036);
            let _e1038 = level_3;
            let _e1041 = area_2;
            param_69 = _e1041;
            let _e1042 = at_5;
            param_70 = _e1042;
            param_71 = i32(floor(_e1038));
            let _e1043 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_69), (&param_70), (&param_71));
            let _e1045 = level_3;
            let _e1048 = area_2;
            param_72 = _e1048;
            let _e1049 = at_5;
            param_73 = _e1049;
            param_74 = i32(ceil(_e1045));
            let _e1050 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_72), (&param_73), (&param_74));
            let _e1052 = level_3;
            light_5 = mix(_e1043.xyz, _e1050.xyz, vec3(fract(_e1052)));
            let _e1056 = light_5;
            let _e1058 = size[3u];
            let _e1059 = (_e1056 * _e1058);
            let _e1064 = w;
            let _e1066 = liveSum;
            liveSum = (_e1066 + (vec4<f32>(_e1059.x, _e1059.y, _e1059.z, 1f) * _e1064));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1068 = i_2;
            i_2 = (_e1068 + 1i);
        }
    }
    let _e1070 = liveSum;
    return _e1070;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_75: vec3<f32>;
    var param_76: f32;

    let _e371 = unnamed_1.localLights[0i][2u];
    c_4 = _e371;
    let _e375 = unnamed_1.localLights[0i][3u];
    s = _e375;
    let _e376 = c_4;
    let _e378 = (*direction)[0u];
    let _e380 = s;
    let _e382 = (*direction)[2u];
    let _e386 = (*direction)[1u];
    let _e387 = s;
    let _e389 = (*direction)[0u];
    let _e391 = c_4;
    let _e393 = (*direction)[2u];
    param_75 = vec3<f32>(((_e376 * _e378) - (_e380 * _e382)), _e386, ((_e387 * _e389) + (_e391 * _e393)));
    let _e397 = (*pitch_2);
    param_76 = _e397;
    let _e398 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_75), (&param_76));
    return _e398;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e365 = (*face_1);
    let _e366 = (*layer_2);
    let _e371 = (*grid);
    let _e373 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e365 + vec2<f32>(0f, (6f + (8f * _e366)))) / _e371), 0f);
    return _e373.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e369 = (*roughness_2);
    row = (_e369 * 5f);
    let _e371 = (*face_2);
    let _e372 = row;
    let _e374 = (*layer_3);
    lo_2 = (_e371 + vec2<f32>(0f, (floor(_e372) + (8f * _e374))));
    let _e379 = (*face_2);
    let _e380 = row;
    let _e382 = (*layer_3);
    hi_2 = (_e379 + vec2<f32>(0f, (ceil(_e380) + (8f * _e382))));
    let _e387 = lo_2;
    let _e388 = (*grid_1);
    let _e390 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e387 / _e388), 0f);
    let _e392 = hi_2;
    let _e393 = (*grid_1);
    let _e395 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e392 / _e393), 0f);
    let _e397 = row;
    return mix(_e390.xyz, _e395.xyz, vec3(fract(_e397)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e372 = (*i_3);
    let _e377 = unnamed_1.reflectionData[(4i + (2i * _e372))];
    center = _e377.xyz;
    let _e379 = (*i_3);
    let _e384 = unnamed_1.reflectionData[(5i + (2i * _e379))];
    extents = _e384.xyz;
    let _e386 = center;
    let _e387 = extents;
    let _e389 = (*p_2);
    low = ((_e386 - _e387) - _e389);
    let _e391 = center;
    let _e392 = extents;
    let _e394 = (*p_2);
    high = ((_e391 + _e392) - _e394);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e396 = axis;
        if (_e396 < 3i) {
            let _e398 = axis;
            let _e400 = (*r_1)[_e398];
            if (abs(_e400) >= 0.000001f) {
                let _e403 = t;
                let _e404 = axis;
                let _e406 = low[_e404];
                let _e407 = axis;
                let _e409 = (*r_1)[_e407];
                let _e411 = axis;
                let _e413 = high[_e411];
                let _e414 = axis;
                let _e416 = (*r_1)[_e414];
                t = min(_e403, max((_e406 / _e409), (_e413 / _e416)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e420 = axis;
            axis = (_e420 + 1i);
        }
    }
    let _e422 = t;
    if (_e422 < 100000000000000000000000000000f) {
        let _e424 = (*p_2);
        let _e425 = (*r_1);
        let _e426 = t;
        let _e430 = center;
        local_11 = ((_e424 + (_e425 * max(_e426, 0f))) - _e430);
    } else {
        let _e432 = (*r_1);
        local_11 = _e432;
    }
    let _e433 = local_11;
    return _e433;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_12: f32;

    let _e369 = (*i_4);
    let _e374 = unnamed_1.reflectionData[(4i + (2i * _e369))];
    shape_1 = _e374;
    let _e375 = (*i_4);
    let _e380 = unnamed_1.reflectionData[(5i + (2i * _e375))];
    size_1 = _e380;
    let _e381 = size_1;
    let _e383 = (*p_3);
    let _e384 = shape_1;
    inside_3 = (_e381.xyz - abs((_e383 - _e384.xyz)));
    let _e390 = inside_3[0u];
    let _e392 = inside_3[1u];
    let _e394 = inside_3[2u];
    margin_1 = min(_e390, min(_e392, _e394));
    let _e397 = margin_1;
    if (_e397 <= 0f) {
        return 0f;
    }
    let _e400 = shape_1[3u];
    if (_e400 > 0f) {
        let _e402 = margin_1;
        let _e404 = shape_1[3u];
        local_12 = min((_e402 / _e404), 1f);
    } else {
        local_12 = 1f;
    }
    let _e407 = local_12;
    return _e407;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e365 = (*d_4);
    a_1 = abs(_e365);
    let _e367 = (*d_4);
    let _e370 = a_1[0u];
    let _e372 = a_1[1u];
    let _e375 = a_1[2u];
    p_4 = (_e367.xy / vec2(((_e370 + _e372) + _e375)));
    let _e380 = (*d_4)[2u];
    if (_e380 < 0f) {
        let _e382 = p_4;
        let _e388 = p_4[0u];
        let _e392 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e382.yx)) * vec2<f32>(select(-1f, 1f, (_e388 >= 0f)), select(-1f, 1f, (_e392 >= 0f))));
    }
    let _e397 = p_4;
    return ((_e397 * 0.5f) + vec2(0.5f));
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
    var rowShift: i32;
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

    let _e411 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e411.xyz);
    let _e415 = count_3[0u];
    if (_e415 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e419 = unnamed_1.bakedLight[2i];
    spacing = _e419.xyz;
    let _e421 = count_3;
    last_2 = vec3<f32>((_e421 - vec3(1i)));
    let _e425 = world;
    let _e428 = unnamed_1.bakedLight[1i];
    let _e431 = spacing;
    cell_1 = ((_e425 - _e428.xyz) / _e431);
    let _e433 = cell_1;
    let _e435 = cell_1;
    let _e436 = last_2;
    beyond_2 = max(max(-(_e433), (_e435 - _e436)), vec3<f32>(0f, 0f, 0f));
    let _e441 = beyond_2[0u];
    let _e443 = beyond_2[1u];
    let _e445 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e441, max(_e443, _e445)))), 1f);
    let _e451 = inside_4;
    if (_e451 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e454 = spacing[0u];
    let _e456 = spacing[1u];
    let _e458 = spacing[2u];
    nearest = min(_e454, min(_e456, _e458));
    let _e461 = world;
    let _e462 = (*n_5);
    let _e464 = (*v_1);
    let _e468 = nearest;
    from_1 = (_e461 + ((((_e462 * 0.6f) + (_e464 * 0.4f)) * 0.25f) * _e468));
    let _e471 = cell_1;
    let _e473 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e471), vec3<f32>(0f, 0f, 0f), _e473));
    let _e476 = cell_1;
    let _e477 = low_1;
    part = clamp((_e476 - vec3<f32>(_e477)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e484 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e484) / 8i);
    let _e487 = columns_1;
    rowShift = firstLeadingBit(_e487);
    let _e489 = (*n_5);
    across_2 = vec4<f32>(1f, _e489.x, _e489.y, _e489.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e494 = i_5;
        if (_e494 < 8i) {
            let _e496 = i_5;
            let _e498 = i_5;
            let _e502 = i_5;
            corner = vec3<i32>((_e496 & 1i), ((_e498 >> u32(1i)) & 1i), (_e502 >> u32(2i)));
            let _e506 = part;
            let _e509 = part;
            let _e510 = corner;
            share = mix((vec3(1f) - _e506), _e509, vec3<f32>(_e510));
            let _e514 = share[0u];
            let _e516 = share[1u];
            let _e519 = share[2u];
            weight = ((_e514 * _e516) * _e519);
            let _e521 = weight;
            if (_e521 < 0.0001f) {
                continue;
            }
            let _e523 = low_1;
            let _e524 = corner;
            let _e526 = count_3;
            at_6 = min((_e523 + _e524), (_e526 - vec3(1i)));
            let _e531 = at_6[2u];
            let _e533 = count_3[1u];
            let _e536 = at_6[1u];
            let _e539 = count_3[0u];
            let _e542 = at_6[0u];
            index_1 = ((((_e531 * _e533) + _e536) * _e539) + _e542);
            let _e544 = index_1;
            let _e545 = columns_1;
            x_2 = ((_e544 & (_e545 - 1i)) * 8i);
            let _e552 = unnamed_1.bakedLight[1i][3u];
            let _e554 = index_1;
            let _e555 = rowShift;
            y_2 = (i32(_e552) + ((_e554 >> u32(_e555)) * 9i));
            let _e562 = unnamed_1.bakedLight[1i];
            let _e564 = at_6;
            let _e566 = spacing;
            probe = (_e562.xyz + (vec3<f32>(_e564) * _e566));
            let _e569 = probe;
            let _e570 = world;
            param_77 = (_e569 - _e570);
            let _e572 = (*n_5);
            param_78 = _e572;
            let _e573 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
            let _e574 = (*n_5);
            facing = ((0.5f * dot(_e573, _e574)) + 0.5f);
            let _e578 = facing;
            let _e579 = facing;
            let _e582 = weight;
            weight = (_e582 * ((_e578 * _e579) + 0.05f));
            let _e584 = from_1;
            let _e585 = probe;
            away_2 = (_e584 - _e585);
            let _e587 = away_2;
            range = length(_e587);
            let _e589 = x_2;
            let _e591 = y_2;
            let _e597 = away_2;
            param_79 = _e597;
            let _e598 = (*n_5);
            param_80 = _e598;
            let _e599 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_79), (&param_80));
            param_81 = _e599;
            let _e600 = octahedral_u0028_vf3_u003b((&param_81));
            tile = ((vec2<f32>(f32(_e589), f32((_e591 + 1i))) + vec2(1f)) + (_e600 * 6f));
            let _e605 = unnamed_1.bakedLight[0i];
            let _e607 = tile;
            let _e609 = textureDimensions(environmentMapTexture, 0i);
            let _e613 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e605.xy + _e607) / vec2<f32>(vec2<i32>(_e609))), 0f);
            moments = _e613.xy;
            let _e615 = range;
            let _e617 = moments[0u];
            if (_e615 > _e617) {
                let _e620 = moments[1u];
                let _e622 = moments[0u];
                let _e624 = moments[0u];
                variance = abs((_e620 - (_e622 * _e624)));
                let _e628 = range;
                let _e630 = moments[0u];
                past = (_e628 - _e630);
                let _e632 = variance;
                let _e633 = variance;
                let _e634 = past;
                let _e635 = past;
                seen = (_e632 / max((_e633 + (_e634 * _e635)), 0.00000001f));
                let _e640 = seen;
                let _e641 = seen;
                let _e643 = seen;
                let _e646 = weight;
                weight = (_e646 * max(((_e640 * _e641) * _e643), 0.0001f));
            }
            let _e649 = moments[0u];
            if (_e649 == 0f) {
                let _e651 = x_2;
                param_82 = (_e651 + 3i);
                let _e653 = y_2;
                param_83 = _e653;
                let _e654 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
                if (_e654.x < 0.5f) {
                    let _e657 = weight;
                    weight = (_e657 * 0.001f);
                }
            }
            let _e659 = weight;
            let _e660 = x_2;
            param_84 = _e660;
            let _e661 = y_2;
            param_85 = _e661;
            let _e662 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e663 = across_2;
            let _e665 = x_2;
            param_86 = (_e665 + 1i);
            let _e667 = y_2;
            param_87 = _e667;
            let _e668 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
            let _e669 = across_2;
            let _e671 = x_2;
            param_88 = (_e671 + 2i);
            let _e673 = y_2;
            param_89 = _e673;
            let _e674 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_88), (&param_89));
            let _e675 = across_2;
            let _e680 = light_6;
            light_6 = (_e680 + (max(vec3<f32>(dot(_e662, _e663), dot(_e668, _e669), dot(_e674, _e675)), vec3<f32>(0f, 0f, 0f)) * _e659));
            let _e682 = weight;
            let _e683 = total;
            total = (_e683 + _e682);
            continue;
        } else {
            break;
        }
        continuing {
            let _e685 = i_5;
            i_5 = (_e685 + 1i);
        }
    }
    let _e687 = light_6;
    let _e688 = total;
    let _e691 = (_e687 / vec3(max(_e688, 0.000000000001f)));
    let _e692 = inside_4;
    return vec4<f32>(_e691.x, _e691.y, _e691.z, _e692);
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
    let _e378 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e378);
    let _e380 = chart;
    let _e381 = width;
    let _e392 = unnamed_1.bakedLight[2i][3u];
    let _e394 = chart;
    let _e395 = width;
    param_90 = (_e380 - (i32(floor((f32(_e380) / f32(_e381)))) * _e381));
    param_91 = (i32(_e392) + (_e394 / _e395));
    let _e398 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_90), (&param_91));
    place = _e398;
    let _e401 = unnamed_1.bakedLight[0i];
    let _e403 = place;
    let _e408 = place;
    at_7 = (((_e401.xy + _e403.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e408.zw - vec2(1f))));
    let _e414 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e414));
    let _e417 = at_7;
    let _e418 = size_2;
    let _e420 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e417 / _e418), 0f);
    light_7 = _e420.xyz;
    let _e422 = at_7;
    let _e426 = unnamed_1.bakedLight[0i][3u];
    let _e429 = size_2;
    let _e431 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e422 + vec2<f32>(0f, _e426)) / _e429), 0f);
    from_2 = _e431.xyz;
    let _e433 = from_2;
    let _e434 = surfaceNormal;
    param_92 = _e434;
    let _e435 = (*n_6);
    param_93 = _e435;
    let _e436 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_92), (&param_93));
    flatLight = (1f + max(dot(_e433, _e436), 0f));
    let _e440 = light_7;
    let _e441 = from_2;
    let _e442 = (*n_6);
    let _e445 = flatLight;
    return (_e440 * clamp(((1f + dot(_e441, _e442)) / _e445), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var phi_7561_: bool;

    phi_7561_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e372 = unnamed_1.bakedLight[0i][2u];
        phi_7561_ = (_e372 < 0.5f);
    }
    let _e375 = phi_7561_;
    if _e375 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e378 = unnamed_1.skyLight[1i];
    let _e379 = _e378.xyz;
    if false {
        let _e384 = (*n_7);
        param_94 = _e384;
        let _e385 = lightmapLight_u0028_vf3_u003b((&param_94));
        local_13 = vec4<f32>(_e385.x, _e385.y, _e385.z, 1f);
    } else {
        let _e390 = (*n_7);
        param_95 = _e390;
        let _e391 = (*v_2);
        param_96 = _e391;
        let _e392 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
        local_13 = _e392;
    }
    let _e393 = local_13;
    return (vec4<f32>(_e379.x, _e379.y, _e379.z, 1f) * _e393);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7045_: bool;

    phi_7045_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e366 = unnamed_1.reflectionData[3i][0u];
        phi_7045_ = (_e366 < 0.5f);
    }
    let _e369 = phi_7045_;
    if _e369 {
        return 1f;
    }
    let _e370 = gl_FragCoord_1;
    let _e373 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e370.xy), 0i);
    return _e373.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e364 = (*ndc_1);
    uv_2 = ((_e364.xy * 0.5f) + vec2(0.5f));
    let _e370 = uv_2[1u];
    uv_2[1u] = (1f - _e370);
    let _e373 = uv_2;
    return _e373;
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
    var phi_6423_: bool;
    var phi_6430_: bool;
    var phi_6438_: bool;
    var phi_6445_: bool;
    var phi_6602_: bool;
    var phi_6623_: bool;

    let _e421 = unnamed_1.reflectionData[0i];
    settings = _e421;
    let _e424 = unnamed_1.reflectionData[1i];
    history = _e424;
    phi_6423_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e429 = unnamed_1.reflectionData[3i][1u];
        phi_6423_ = (_e429 < 0.5f);
    }
    let _e432 = phi_6423_;
    phi_6430_ = _e432;
    if !(_e432) {
        let _e435 = history[2u];
        phi_6430_ = (_e435 < 0.5f);
    }
    let _e438 = phi_6430_;
    phi_6438_ = _e438;
    if !(_e438) {
        let _e440 = (*roughness_3);
        let _e442 = history[0u];
        phi_6438_ = (_e440 >= _e442);
    }
    let _e445 = phi_6438_;
    phi_6445_ = _e445;
    if !(_e445) {
        let _e448 = settings[0u];
        phi_6445_ = (_e448 <= 0f);
    }
    let _e451 = phi_6445_;
    if _e451 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e452 = (*v_3);
    let _e454 = (*n_8);
    r_2 = reflect(-(_e452), _e454);
    let _e457 = history[0u];
    let _e460 = history[0u];
    let _e461 = (*roughness_3);
    let _e464 = r_2;
    let _e465 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e457), _e460, _e461)) * (1f - smoothstep(0.55f, 0.9f, dot(_e464, _e465))));
    let _e470 = fade;
    if (_e470 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e473 = settings[1u];
    reach_2 = _e473;
    let _e475 = settings[3u];
    thickness = _e475;
    let _e477 = settings[2u];
    steps = i32(_e477);
    let _e480 = unnamed.camera;
    let _e482 = world;
    eyeDistance_1 = distance(_e480.xyz, _e482);
    let _e484 = world;
    let _e485 = (*n_8);
    let _e486 = eyeDistance_1;
    start_1 = (_e484 + (_e485 * max(0.01f, (0.002f * _e486))));
    let _e493 = unnamed_1.reflectionMatrices[0i];
    let _e494 = start_1;
    origin = (_e493 * vec4<f32>(_e494.x, _e494.y, _e494.z, 1f));
    let _e502 = unnamed_1.reflectionMatrices[0i];
    let _e503 = r_2;
    along = (_e502 * vec4<f32>(_e503.x, _e503.y, _e503.z, 0f));
    let _e510 = history[1u];
    if (_e510 < 0f) {
        local_14 = 0f;
    } else {
        let _e512 = gl_FragCoord_1;
        let _e515 = history[1u];
        local_14 = fract((52.982918f * fract(dot((_e512.xy + vec2((5.588238f * _e515))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e523 = local_14;
    early = _e523;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e524 = k_2;
        if (_e524 <= 64i) {
            let _e526 = k_2;
            let _e527 = steps;
            if (_e526 > _e527) {
                break;
            }
            let _e529 = k_2;
            let _e531 = early;
            let _e533 = steps;
            f_1 = ((f32(_e529) - _e531) / f32(_e533));
            let _e536 = reach_2;
            let _e537 = f_1;
            let _e539 = f_1;
            t_1 = ((_e536 * _e537) * _e539);
            let _e541 = origin;
            let _e542 = along;
            let _e543 = t_1;
            clip = (_e541 + (_e542 * _e543));
            let _e547 = clip[3u];
            if (_e547 <= 0f) {
                break;
            }
            let _e549 = clip;
            let _e552 = clip[3u];
            ndc_2 = (_e549.xyz / vec3(_e552));
            let _e555 = ndc_2;
            let _e559 = any((abs(_e555.xy) > vec2<f32>(1f, 1f)));
            phi_6602_ = _e559;
            if !(_e559) {
                let _e562 = ndc_2[2u];
                phi_6602_ = (_e562 < 0f);
            }
            let _e565 = phi_6602_;
            if _e565 {
                break;
            }
            let _e566 = ndc_2;
            param_97 = _e566;
            let _e567 = historyUV_u0028_vf3_u003b((&param_97));
            let _e568 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e567, 0f);
            d_5 = _e568.x;
            let _e570 = d_5;
            let _e571 = (_e570 > 0f);
            phi_6623_ = _e571;
            if _e571 {
                let _e572 = d_5;
                let _e574 = ndc_2[2u];
                phi_6623_ = (_e572 > _e574);
            }
            let _e577 = phi_6623_;
            if _e577 {
                let _e580 = unnamed_1.reflectionMatrices[1i];
                let _e581 = ndc_2;
                let _e582 = _e581.xy;
                let _e583 = d_5;
                h_1 = (_e580 * vec4<f32>(_e582.x, _e582.y, _e583, 1f));
                let _e589 = unnamed.camera;
                let _e591 = start_1;
                let _e592 = r_2;
                let _e593 = t_1;
                let _e598 = unnamed.camera;
                let _e600 = h_1;
                let _e603 = h_1[3u];
                gap_2 = (distance(_e589.xyz, (_e591 + (_e592 * _e593))) - distance(_e598.xyz, (_e600.xyz / vec3(_e603))));
                let _e608 = gap_2;
                let _e609 = thickness;
                let _e610 = t_1;
                let _e611 = last_3;
                if (_e608 < (_e609 + (_e610 - _e611))) {
                    let _e615 = t_1;
                    found = _e615;
                    break;
                }
            }
            let _e616 = t_1;
            last_3 = _e616;
            continue;
        } else {
            break;
        }
        continuing {
            let _e617 = k_2;
            k_2 = (_e617 + 1i);
        }
    }
    let _e619 = found;
    if (_e619 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e621 = last_3;
    lo_3 = _e621;
    let _e622 = found;
    hi_3 = _e622;
    k_3 = 0i;
    loop {
        let _e623 = k_3;
        if (_e623 < 6i) {
            let _e625 = lo_3;
            let _e626 = hi_3;
            mid_1 = (0.5f * (_e625 + _e626));
            let _e629 = origin;
            let _e630 = along;
            let _e631 = mid_1;
            clip_1 = (_e629 + (_e630 * _e631));
            let _e634 = clip_1;
            let _e637 = clip_1[3u];
            ndc_3 = (_e634.xyz / vec3(_e637));
            let _e640 = ndc_3;
            param_98 = _e640;
            let _e641 = historyUV_u0028_vf3_u003b((&param_98));
            let _e642 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e641, 0f);
            d_6 = _e642.x;
            let _e644 = d_6;
            let _e646 = ndc_3[2u];
            if (_e644 > _e646) {
                let _e648 = mid_1;
                hi_3 = _e648;
            } else {
                let _e649 = mid_1;
                lo_3 = _e649;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e650 = k_3;
            k_3 = (_e650 + 1i);
        }
    }
    let _e652 = origin;
    let _e653 = along;
    let _e654 = hi_3;
    clip_2 = (_e652 + (_e653 * _e654));
    let _e657 = clip_2;
    let _e660 = clip_2[3u];
    ndc_4 = (_e657.xyz / vec3(_e660));
    let _e663 = ndc_4;
    param_99 = _e663;
    let _e664 = historyUV_u0028_vf3_u003b((&param_99));
    uv_3 = _e664;
    let _e665 = uv_3;
    let _e666 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e665, 0f);
    d_7 = _e666.x;
    let _e668 = d_7;
    if (_e668 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e672 = unnamed_1.reflectionMatrices[1i];
    let _e673 = ndc_4;
    let _e674 = _e673.xy;
    let _e675 = d_7;
    h_2 = (_e672 * vec4<f32>(_e674.x, _e674.y, _e675, 1f));
    let _e680 = h_2;
    let _e683 = h_2[3u];
    hit_2 = (_e680.xyz / vec3(_e683));
    let _e688 = unnamed_1.reflectionMatrices[2i];
    let _e689 = hit_2;
    before_1 = (_e688 * vec4<f32>(_e689.x, _e689.y, _e689.z, 1f));
    let _e696 = before_1[3u];
    if (_e696 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e698 = before_1;
    let _e701 = before_1[3u];
    previous = (_e698.xyz / vec3(_e701));
    let _e704 = previous;
    if any((abs(_e704.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e709 = previous;
    param_100 = _e709;
    let _e710 = historyUV_u0028_vf3_u003b((&param_100));
    back = _e710;
    let _e711 = back;
    let _e712 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e711, 0f);
    pd = _e712.x;
    let _e714 = pd;
    if (_e714 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e718 = unnamed_1.reflectionMatrices[3i];
    let _e719 = previous;
    let _e720 = _e719.xy;
    let _e721 = pd;
    ph = (_e718 * vec4<f32>(_e720.x, _e720.y, _e721, 1f));
    let _e726 = thickness;
    let _e729 = unnamed.camera;
    let _e731 = hit_2;
    tolerance = max((0.5f * _e726), (0.02f * distance(_e729.xyz, _e731)));
    let _e735 = ph;
    let _e738 = ph[3u];
    let _e741 = hit_2;
    let _e743 = tolerance;
    if (distance((_e735.xyz / vec3(_e738)), _e741) > _e743) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e745 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e745));
    let _e748 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e748));
    let _e753 = back;
    let _e754 = size_3;
    let _e757 = limit;
    let _e759 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e753, (vec2(0.5f) / _e754), _e757), 0f);
    c_5 = _e759.xyz;
    let _e761 = (*roughness_3);
    let _e762 = (*roughness_3);
    let _e764 = hi_3;
    let _e767 = unnamed.camera;
    let _e769 = hit_2;
    spread_1 = min((((_e761 * _e762) * _e764) / max(distance(_e767.xyz, _e769), 0.1f)), 0.05f);
    let _e774 = spread_1;
    let _e776 = size_3[1u];
    if ((_e774 * _e776) >= 1f) {
        let _e779 = spread_1;
        let _e781 = size_3[1u];
        let _e784 = size_3[0u];
        let _e786 = spread_1;
        o = vec2<f32>(((_e779 * _e781) / _e784), _e786);
        let _e788 = back;
        let _e789 = o;
        let _e791 = size_3;
        let _e794 = limit;
        let _e796 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e788 + _e789), (vec2(0.5f) / _e791), _e794), 0f);
        let _e798 = c_5;
        c_5 = (_e798 + _e796.xyz);
        let _e800 = back;
        let _e801 = o;
        let _e803 = size_3;
        let _e806 = limit;
        let _e808 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e800 - _e801), (vec2(0.5f) / _e803), _e806), 0f);
        let _e810 = c_5;
        c_5 = (_e810 + _e808.xyz);
        let _e812 = back;
        let _e814 = o[0u];
        let _e816 = o[1u];
        let _e820 = size_3;
        let _e823 = limit;
        let _e825 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e812 + vec2<f32>(_e814, -(_e816))), (vec2(0.5f) / _e820), _e823), 0f);
        let _e827 = c_5;
        c_5 = (_e827 + _e825.xyz);
        let _e829 = back;
        let _e831 = o[0u];
        let _e834 = o[1u];
        let _e837 = size_3;
        let _e840 = limit;
        let _e842 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e829 + vec2<f32>(-(_e831), _e834)), (vec2(0.5f) / _e837), _e840), 0f);
        let _e844 = c_5;
        c_5 = (_e844 + _e842.xyz);
        let _e846 = c_5;
        c_5 = (_e846 * 0.2f);
    }
    let _e849 = surfaceMode[1u];
    if (_e849 < 0.5f) {
        let _e851 = c_5;
        param_101 = _e851;
        let _e852 = srgbToLinear_u0028_vf3_u003b((&param_101));
        c_5 = _e852;
    }
    let _e855 = unnamed.sun[3u];
    let _e857 = c_5;
    c_5 = (_e857 / vec3(max(_e855, 0.000001f)));
    let _e860 = uv_3;
    let _e861 = uv_3;
    let _e865 = back;
    let _e866 = back;
    edge_2 = min(min(_e860, (vec2(1f) - _e861)), min(_e865, (vec2(1f) - _e866)));
    let _e871 = fade;
    let _e873 = edge_2[0u];
    let _e875 = edge_2[1u];
    confidence = (_e871 * smoothstep(0f, 0.06f, min(_e873, _e875)));
    let _e879 = hi_3;
    let _e880 = reach_2;
    let _e884 = confidence;
    confidence = (_e884 * (1f - smoothstep(0.75f, 1f, (_e879 / _e880))));
    let _e886 = c_5;
    let _e887 = max(_e886, vec3<f32>(0f, 0f, 0f));
    let _e888 = confidence;
    let _e890 = settings[0u];
    return vec4<f32>(_e887.x, _e887.y, _e887.z, (_e888 * _e890));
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

    let _e436 = unnamed_1.localLights[0i][1u];
    intensity = _e436;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e437 = (*n_9);
    param_102 = _e437;
    let _e438 = (*v_4);
    param_103 = _e438;
    let _e439 = (*roughness_4);
    param_104 = _e439;
    let _e440 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_102), (&param_103), (&param_104));
    traced = _e440;
    let _e441 = screenOcclusion_u0028_();
    let _e442 = (*ao_1);
    (*ao_1) = (_e442 * _e441);
    let _e444 = (*n_9);
    param_105 = _e444;
    let _e445 = (*v_4);
    param_106 = _e445;
    let _e446 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
    baked = _e446;
    let _e447 = intensity;
    if (_e447 < 0f) {
        let _e449 = baked;
        let _e452 = baked[3u];
        let _e455 = (*base_2);
        let _e457 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e449.xyz, vec3(_e452)) * _e455) * (1f - _e457));
        let _e461 = traced[3u];
        if (_e461 > 0f) {
            let _e463 = (*n_9);
            let _e464 = (*v_4);
            nv = clamp(dot(_e463, _e464), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e467 = (*roughness_4);
            let _e468 = c0_;
            let _e470 = c1_;
            q_1 = ((_e468 * _e467) + _e470);
            let _e473 = q_1[0u];
            let _e475 = q_1[0u];
            let _e477 = nv;
            let _e482 = q_1[0u];
            let _e485 = q_1[1u];
            a004_ = ((min((_e473 * _e475), exp2((-9.28f * _e477))) * _e482) + _e485);
            let _e487 = a004_;
            let _e489 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e487) + _e489.zw);
            let _e492 = traced;
            let _e495 = traced[3u];
            let _e497 = keptSpecular;
            let _e500 = (*base_2);
            let _e501 = (*metallic_1);
            let _e505 = ab[0u];
            let _e508 = ab[1u];
            let _e509 = keptSpecular;
            let _e510 = (*metallic_1);
            let _e516 = (*ao_1);
            (*reflection_1) = (((_e492.xyz * _e495) * ((mix(vec3((0.04f * _e497)), _e500, vec3(_e501)) * _e505) + vec3((_e508 * mix(_e509, 1f, _e510))))) * _e516);
        }
        let _e518 = ambient;
        let _e519 = (*ao_1);
        let _e521 = (*reflection_1);
        return ((_e518 * _e519) + _e521);
    }
    let _e526 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e526, 1f);
    let _e528 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e528));
    let _e531 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e531).x) / 6f);
    let _e539 = unnamed_1.bakedLight[3i][3u];
    if (_e539 > 0f) {
        let _e544 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e544;
        let _e545 = textureDimensions(environmentMapTexture, 0i);
        let _e548 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e545)) / vec2(_e548));
    }
    let _e551 = (*v_4);
    let _e553 = (*n_9);
    r_3 = reflect(-(_e551), _e553);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e558 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e558);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e560 = i_6;
        if (_e560 < 4i) {
            let _e562 = i_6;
            let _e563 = probes;
            let _e565 = rest;
            if ((_e562 >= _e563) || (_e565 <= 0f)) {
                break;
            }
            let _e568 = i_6;
            param_107 = _e568;
            let _e569 = world;
            param_108 = _e569;
            let _e570 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_107), (&param_108));
            let _e571 = rest;
            w_1 = min(_e570, _e571);
            let _e573 = w_1;
            if (_e573 <= 0f) {
                continue;
            }
            let _e575 = w_1;
            let _e576 = i_6;
            let _e582 = unnamed_1.reflectionData[(5i + (2i * _e576))][3u];
            scale = (_e575 * _e582);
            let _e584 = scale;
            let _e585 = i_6;
            param_109 = _e585;
            let _e586 = world;
            param_110 = _e586;
            let _e587 = r_3;
            param_111 = _e587;
            let _e588 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_109), (&param_110), (&param_111));
            param_112 = _e588;
            let _e589 = pitch_3;
            param_113 = _e589;
            let _e590 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_112), (&param_113));
            let _e591 = i_6;
            param_114 = _e590;
            param_115 = f32((_e591 + 1i));
            let _e594 = (*roughness_4);
            param_116 = _e594;
            let _e595 = grid_2;
            param_117 = _e595;
            let _e596 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_114), (&param_115), (&param_116), (&param_117));
            let _e598 = prefiltered;
            prefiltered = (_e598 + (_e596 * _e584));
            let _e600 = scale;
            let _e601 = (*n_9);
            param_118 = _e601;
            let _e602 = pitch_3;
            param_119 = _e602;
            let _e603 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
            let _e604 = i_6;
            param_120 = _e603;
            param_121 = f32((_e604 + 1i));
            let _e607 = grid_2;
            param_122 = _e607;
            let _e608 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_120), (&param_121), (&param_122));
            let _e610 = irradianceOverPi;
            irradianceOverPi = (_e610 + (_e608 * _e600));
            let _e612 = w_1;
            let _e613 = rest;
            rest = (_e613 - _e612);
            continue;
        } else {
            break;
        }
        continuing {
            let _e615 = i_6;
            i_6 = (_e615 + 1i);
        }
    }
    let _e617 = rest;
    if (_e617 > 0f) {
        let _e619 = rest;
        let _e620 = intensity;
        let _e625 = unnamed_1.hazeColors[0i][3u];
        let _e628 = r_3;
        param_123 = _e628;
        let _e629 = pitch_3;
        param_124 = _e629;
        let _e630 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_123), (&param_124));
        param_125 = _e630;
        param_126 = 0f;
        let _e631 = (*roughness_4);
        param_127 = _e631;
        let _e632 = grid_2;
        param_128 = _e632;
        let _e633 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e635 = prefiltered;
        prefiltered = (_e635 + (_e633 * ((_e619 * _e620) * (1f - _e625))));
        let _e637 = rest;
        let _e638 = intensity;
        let _e640 = (*n_9);
        param_129 = _e640;
        let _e641 = pitch_3;
        param_130 = _e641;
        let _e642 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_129), (&param_130));
        param_131 = _e642;
        param_132 = 0f;
        let _e643 = grid_2;
        param_133 = _e643;
        let _e644 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_131), (&param_132), (&param_133));
        let _e646 = irradianceOverPi;
        irradianceOverPi = (_e646 + (_e644 * (_e637 * _e638)));
    }
    let _e649 = baked[3u];
    if (_e649 > 0f) {
        let _e651 = baked;
        let _e654 = irradianceOverPi;
        dark = min(1f, (dot(_e651.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e654, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e659 = dark;
        let _e661 = baked[3u];
        let _e663 = prefiltered;
        prefiltered = (_e663 * mix(1f, _e659, _e661));
        let _e665 = irradianceOverPi;
        let _e666 = baked;
        let _e669 = baked[3u];
        irradianceOverPi = mix(_e665, _e666.xyz, vec3(_e669));
    }
    let _e672 = (*n_9);
    param_134 = _e672;
    let _e673 = r_3;
    param_135 = _e673;
    let _e674 = (*roughness_4);
    param_136 = _e674;
    let _e675 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_134), (&param_135), (&param_136));
    liveLight = _e675;
    let _e676 = mirrorShare;
    let _e679 = traced[3u];
    traced[3u] = (_e679 * (1f - _e676));
    let _e682 = prefiltered;
    let _e684 = liveLight[3u];
    let _e687 = liveLight;
    let _e690 = traced;
    let _e693 = traced[3u];
    prefiltered = mix(((_e682 * (1f - _e684)) + _e687.xyz), _e690.xyz, vec3(_e693));
    let _e696 = (*n_9);
    let _e697 = (*v_4);
    let _e700 = (*roughness_4);
    param_137 = vec2<f32>(clamp(dot(_e696, _e697), 0f, 1f), _e700);
    let _e702 = pitch_3;
    param_138 = _e702;
    let _e703 = innerTile_u0028_vf2_u003b_f1_u003b((&param_137), (&param_138));
    lut = _e703;
    let _e704 = lut;
    let _e706 = grid_2;
    let _e708 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e704 + vec2<f32>(0f, 7f)) / _e706), 0f);
    ab_1 = _e708.xy;
    let _e710 = keptSpecular;
    let _e713 = (*base_2);
    let _e714 = (*metallic_1);
    f0_ = mix(vec3((0.04f * _e710)), _e713, vec3(_e714));
    let _e717 = f0_;
    let _e719 = ab_1[0u];
    let _e722 = ab_1[1u];
    let _e723 = keptSpecular;
    let _e724 = (*metallic_1);
    f_2 = ((_e717 * _e719) + vec3((_e722 * mix(_e723, 1f, _e724))));
    let _e729 = (*ao_1);
    let _e730 = prefiltered;
    let _e732 = f_2;
    (*reflection_1) = ((_e730 * _e729) * _e732);
    let _e734 = (*reflection_1);
    let _e735 = (*ao_1);
    let _e736 = irradianceOverPi;
    let _e738 = (*base_2);
    let _e740 = (*metallic_1);
    let _e743 = f_2;
    return (_e734 + ((((_e736 * _e735) * _e738) * (1f - _e740)) * (vec3(1f) - _e743)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e369 = (*areaShare);
    (*areaShare) = clamp(_e369, 0.000001f, 0.9999f);
    let _e371 = (*upright);
    let _e372 = (*upright);
    let _e374 = (*areaShare);
    if ((_e371 * _e372) > _e374) {
        let _e376 = (*upright);
        return max(_e376, 0f);
    }
    let _e378 = (*upright);
    let _e379 = (*upright);
    areaSlope = sqrt(max((1f - (_e378 * _e379)), 0.000001f));
    let _e384 = (*areaShare);
    areaCot = sqrt(((1f / _e384) - 1f));
    let _e388 = areaCot;
    let _e390 = (*upright);
    let _e392 = areaSlope;
    areaCut = clamp(((-(_e388) * _e390) / _e392), -1f, 1f);
    let _e395 = areaSlope;
    let _e396 = areaCut;
    let _e397 = areaCut;
    areaChord = (_e395 * sqrt((1f - (_e396 * _e397))));
    let _e402 = (*upright);
    let _e403 = areaCut;
    let _e406 = areaCot;
    let _e407 = areaChord;
    let _e410 = (*areaShare);
    let _e412 = areaChord;
    let _e413 = areaCot;
    areaSum = ((((_e402 * acos(_e403)) - (_e406 * _e407)) * _e410) + atan2(_e412, _e413));
    let _e416 = areaSum;
    let _e417 = (*areaShare);
    return max(0f, (_e416 / (3.1415927f * _e417)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_15: f32;

    let _e367 = (*a_2);
    let _e368 = (*b_1);
    areaPerp = cross(_e367, _e368);
    let _e370 = areaPerp;
    areaSine = length(_e370);
    let _e372 = areaPerp;
    let _e373 = areaSine;
    if (_e373 > 0.0001f) {
        let _e375 = areaSine;
        let _e376 = (*a_2);
        let _e377 = (*b_1);
        let _e380 = areaSine;
        local_15 = (atan2(_e375, dot(_e376, _e377)) / _e380);
    } else {
        local_15 = 1f;
    }
    let _e382 = local_15;
    return (_e372 * _e382);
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

    let _e379 = (*areaCenter);
    let _e380 = (*areaSide);
    let _e382 = (*areaRise);
    a_3 = normalize(((_e379 - _e380) - _e382));
    let _e385 = (*areaCenter);
    let _e386 = (*areaSide);
    let _e388 = (*areaRise);
    b_2 = normalize(((_e385 + _e386) - _e388));
    let _e391 = (*areaCenter);
    let _e392 = (*areaSide);
    let _e394 = (*areaRise);
    c_6 = normalize(((_e391 + _e392) + _e394));
    let _e397 = (*areaCenter);
    let _e398 = (*areaSide);
    let _e400 = (*areaRise);
    d_8 = normalize(((_e397 - _e398) + _e400));
    let _e403 = a_3;
    param_139 = _e403;
    let _e404 = b_2;
    param_140 = _e404;
    let _e405 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_139), (&param_140));
    let _e406 = b_2;
    param_141 = _e406;
    let _e407 = c_6;
    param_142 = _e407;
    let _e408 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
    let _e410 = c_6;
    param_143 = _e410;
    let _e411 = d_8;
    param_144 = _e411;
    let _e412 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    let _e414 = d_8;
    param_145 = _e414;
    let _e415 = a_3;
    param_146 = _e415;
    let _e416 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    total_1 = ((((_e405 + _e408) + _e412) + _e416) * 0.5f);
    let _e419 = total_1;
    let _e420 = (*areaCenter);
    if (dot(_e419, _e420) < 0f) {
        let _e423 = total_1;
        local_16 = -(_e423);
    } else {
        let _e425 = total_1;
        local_16 = _e425;
    }
    let _e426 = local_16;
    return _e426;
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

    let _e415 = (*v_5);
    let _e417 = (*n_10);
    areaMirror = reflect(-(_e415), _e417);
    let _e419 = areaMirror;
    let _e420 = (*areaFacing);
    slant_1 = dot(_e419, _e420);
    let _e422 = (*areaCenter_1);
    let _e423 = (*areaFacing);
    areaAhead = dot(_e422, _e423);
    let _e425 = slant_1;
    if (_e425 < -0.0001f) {
        let _e427 = areaAhead;
        let _e428 = slant_1;
        local_17 = (_e427 / _e428);
    } else {
        let _e430 = (*areaCenter_1);
        local_17 = (10000f * length(_e430));
    }
    let _e433 = local_17;
    reach_3 = _e433;
    let _e434 = areaMirror;
    let _e435 = reach_3;
    let _e437 = (*areaCenter_1);
    areaPoint = ((_e434 * _e435) - _e437);
    let _e439 = (*areaCenter_1);
    let _e440 = (*areaSide_1);
    let _e441 = areaPoint;
    let _e442 = (*areaSide_1);
    let _e444 = (*areaSide_1);
    let _e445 = (*areaSide_1);
    let _e451 = (*areaRise_1);
    let _e452 = areaPoint;
    let _e453 = (*areaRise_1);
    let _e455 = (*areaRise_1);
    let _e456 = (*areaRise_1);
    nearest_1 = ((_e439 + (_e440 * clamp((dot(_e441, _e442) / dot(_e444, _e445)), -1f, 1f))) + (_e451 * clamp((dot(_e452, _e453) / dot(_e455, _e456)), -1f, 1f)));
    let _e462 = nearest_1;
    l = normalize(_e462);
    let _e464 = (*v_5);
    let _e465 = l;
    param_147 = (_e464 + _e465);
    let _e467 = (*n_10);
    param_148 = _e467;
    let _e468 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    h_3 = _e468;
    let _e469 = (*n_10);
    let _e470 = l;
    nl = clamp(dot(_e469, _e470), 0f, 1f);
    let _e473 = (*n_10);
    let _e474 = (*v_5);
    nv_1 = clamp(dot(_e473, _e474), 0f, 1f);
    let _e477 = (*n_10);
    let _e478 = h_3;
    nh = clamp(dot(_e477, _e478), 0f, 1f);
    let _e481 = (*v_5);
    let _e482 = h_3;
    vh = clamp(dot(_e481, _e482), 0f, 1f);
    let _e485 = (*roughness_5);
    let _e486 = (*roughness_5);
    let _e488 = (*roughness_5);
    let _e490 = (*roughness_5);
    a2_ = (((_e485 * _e486) * _e488) * _e490);
    let _e492 = nh;
    let _e493 = nh;
    let _e496 = a2_;
    let _e497 = nh;
    let _e499 = nh;
    f_3 = ((1f - (_e492 * _e493)) + ((_e496 * _e497) * _e499));
    let _e502 = nl;
    let _e503 = nv_1;
    let _e504 = nv_1;
    let _e506 = a2_;
    let _e509 = a2_;
    let _e513 = nv_1;
    let _e514 = nl;
    let _e515 = nl;
    let _e517 = a2_;
    let _e520 = a2_;
    smith = ((_e502 * sqrt((((_e503 * _e504) * (1f - _e506)) + _e509))) + (_e513 * sqrt((((_e514 * _e515) * (1f - _e517)) + _e520))));
    let _e525 = smith;
    if (_e525 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e527 = a2_;
    let _e528 = f_3;
    let _e530 = f_3;
    let _e533 = smith;
    let _e536 = nl;
    areaLobe = (((_e527 / ((3.1415927f * _e528) * _e530)) * (0.5f / _e533)) * _e536);
    let _e538 = areaLobe;
    let _e539 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e538 * _e539), 50f))));
    let _e545 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e545);
    let _e547 = areaRough;
    if (_e547 < 1f) {
        let _e549 = (*v_5);
        let _e550 = (*n_10);
        let _e553 = (*n_10)[0u];
        if (abs(_e553) < 0.9f) {
            let _e556 = (*n_10);
            local_18 = normalize(cross(_e556, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e559 = (*n_10);
            local_18 = normalize(cross(_e559, vec3<f32>(0f, 1f, 0f)));
        }
        param_149 = cross(_e549, _e550);
        let _e562 = local_18;
        param_150 = _e562;
        let _e563 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
        areaAcross = _e563;
        let _e564 = (*roughness_5);
        let _e566 = (*roughness_5);
        areaWide = ((2f * _e564) * _e566);
        let _e568 = areaWide;
        let _e569 = nv_1;
        areaNarrow = (_e568 * max(_e569, 0.05f));
        let _e572 = areaAcross;
        let _e573 = areaWide;
        let _e575 = (_e572 / vec3(_e573));
        let _e576 = areaAcross;
        let _e577 = areaMirror;
        let _e579 = areaNarrow;
        let _e581 = (cross(_e576, _e577) / vec3(_e579));
        let _e582 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e575.x, _e575.y, _e575.z), vec3<f32>(_e581.x, _e581.y, _e581.z), vec3<f32>(_e582.x, _e582.y, _e582.z)));
        let _e597 = areaSqueeze;
        let _e598 = (*areaCenter_1);
        let _e600 = areaSqueeze;
        let _e601 = (*areaSide_1);
        let _e603 = areaSqueeze;
        let _e604 = (*areaRise_1);
        param_151 = (_e597 * _e598);
        param_152 = (_e600 * _e601);
        param_153 = (_e603 * _e604);
        let _e606 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_151), (&param_152), (&param_153));
        areaGathered = _e606;
        let _e607 = areaGathered;
        areaShare_1 = length(_e607);
        let _e609 = areaSqueeze;
        let _e610 = l;
        areaToward = (_e609 * _e610);
        let _e612 = areaToward;
        let _e613 = areaToward;
        areaSpread = dot(_e612, _e613);
        let _e616 = areaToward[2u];
        let _e618 = areaWide;
        let _e620 = areaNarrow;
        let _e622 = areaSpread;
        let _e624 = areaSpread;
        areaDensity = (max(_e616, 0f) / ((((3.1415927f * _e618) * _e620) * _e622) * _e624));
        let _e627 = areaShare_1;
        if (_e627 > 0.000000001f) {
            let _e629 = areaShare_1;
            let _e632 = areaGathered[2u];
            let _e633 = areaShare_1;
            let _e635 = areaShare_1;
            param_154 = (_e632 / _e633);
            param_155 = (_e635 / 3.1415927f);
            let _e637 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_154), (&param_155));
            let _e639 = areaLobe;
            let _e640 = areaDensity;
            local_19 = (((_e629 / 3.1415927f) * _e637) * min((_e639 / max(_e640, 0.000000001f)), 1.5f));
        } else {
            local_19 = 0f;
        }
        let _e645 = local_19;
        areaInLobe = _e645;
        let _e646 = areaInLobe;
        let _e647 = areaFilled;
        let _e648 = areaRough;
        areaFilled = mix(_e646, _e647, _e648);
    }
    let _e650 = vh;
    schlick = pow((1f - _e650), 5f);
    let _e653 = keptSpecular;
    let _e654 = schlick;
    let _e659 = (*base_3);
    let _e660 = schlick;
    let _e663 = (*metallic_2);
    areaFresnel = mix(vec3((_e653 * (0.04f + (0.96f * _e654)))), mix(_e659, vec3<f32>(1f, 1f, 1f), vec3(_e660)), vec3(_e663));
    let _e666 = areaFresnel;
    let _e667 = (*highlight);
    let _e668 = areaFilled;
    let _e671 = (*solidAngle);
    return (_e666 * (((_e667 * _e668) * 3.1415927f) / max(_e671, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_20: f32;
    var local_21: f32;
    var smokeAfter: f32;
    var local_22: f32;

    let _e371 = (*at_8);
    (*at_8) = clamp(_e371, 0f, 8f);
    let _e373 = (*at_8);
    k_4 = min(i32(_e373), 7i);
    let _e376 = k_4;
    if (_e376 == 0i) {
        local_20 = 0f;
    } else {
        let _e378 = k_4;
        if (_e378 <= 4i) {
            let _e380 = k_4;
            let _e383 = (*smokeNear)[(_e380 - 1i)];
            local_21 = _e383;
        } else {
            let _e384 = k_4;
            let _e387 = (*smokeFar)[(_e384 - 5i)];
            local_21 = _e387;
        }
        let _e388 = local_21;
        local_20 = _e388;
    }
    let _e389 = local_20;
    before_2 = _e389;
    let _e390 = k_4;
    if (_e390 < 4i) {
        let _e392 = k_4;
        let _e394 = (*smokeNear)[_e392];
        local_22 = _e394;
    } else {
        let _e395 = k_4;
        let _e398 = (*smokeFar)[(_e395 - 4i)];
        local_22 = _e398;
    }
    let _e399 = local_22;
    smokeAfter = _e399;
    let _e400 = before_2;
    let _e401 = smokeAfter;
    let _e402 = (*at_8);
    let _e403 = k_4;
    return exp(-(mix(_e400, _e401, (_e402 - f32(_e403)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e363 = (*index_2);
    let _e365 = (*index_2);
    let _e369 = textureLoad(localLightDataTexture, vec2<i32>((_e363 & 255i), (_e365 >> u32(8i))), 0i);
    return _e369;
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
    var phi_2809_: bool;
    var phi_2828_: bool;

    let _e390 = unnamed_1.localLights[1i][3u];
    let _e392 = (*i_7);
    let _e396 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e390) + (3i * (_e392 - i32(_e396))));
    let _e401 = (*ray_1);
    let _e403 = smokeMore;
    param_156 = (_e403 + 1i);
    let _e405 = lightTexel_u0028_i1_u003b((&param_156));
    let _e408 = smokeMore;
    param_157 = (_e408 + 2i);
    let _e410 = lightTexel_u0028_i1_u003b((&param_157));
    at_9 = ((length(_e401) - _e405.w) * _e410.w);
    let _e413 = at_9;
    if (_e413 <= 0f) {
        return 1f;
    }
    let _e415 = (*ray_1);
    let _e417 = (*ray_1)[0u];
    let _e420 = (*ray_1)[1u];
    let _e424 = (*ray_1)[2u];
    o_1 = (_e415 / vec3(max(((abs(_e417) + abs(_e420)) + abs(_e424)), 0.000000001f)));
    let _e431 = o_1[2u];
    if (_e431 >= 0f) {
        let _e433 = o_1;
        local_23 = _e433.xy;
    } else {
        let _e435 = o_1;
        let _e441 = o_1[0u];
        let _e445 = o_1[1u];
        local_23 = ((vec2(1f) - abs(_e435.yx)) * vec2<f32>(select(-1f, 1f, (_e441 >= 0f)), select(-1f, 1f, (_e445 >= 0f))));
    }
    let _e450 = local_23;
    q_2 = _e450;
    let _e451 = q_2;
    uv_4 = ((((_e451 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e458 = uv_4;
    first_1 = floor(_e458);
    let _e460 = uv_4;
    let _e461 = first_1;
    f_4 = (_e460 - _e461);
    let _e466 = unnamed_1.smokeMap[3i][0u];
    let _e468 = (*smokeSlot);
    let _e481 = unnamed_1.smokeMap[3i][1u];
    let _e483 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e466) + (128i * (_e468 - (i32(floor((f32(_e468) / f32(2i)))) * 2i)))), (i32(_e481) + (64i * (_e483 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e488 = n_11;
        if (_e488 < 4i) {
            let _e490 = n_11;
            let _e492 = n_11;
            smokeStep = vec2<i32>((_e490 & 1i), (_e492 >> u32(1i)));
            let _e496 = first_1;
            let _e498 = smokeStep;
            texel_2 = (vec2<i32>(_e496) + _e498);
            let _e501 = smokeStep[0u];
            if (_e501 == 1i) {
                let _e504 = f_4[0u];
                local_24 = _e504;
            } else {
                let _e506 = f_4[0u];
                local_24 = (1f - _e506);
            }
            let _e508 = local_24;
            let _e510 = smokeStep[1u];
            if (_e510 == 1i) {
                let _e513 = f_4[1u];
                local_25 = _e513;
            } else {
                let _e515 = f_4[1u];
                local_25 = (1f - _e515);
            }
            let _e517 = local_25;
            share_1 = (_e508 * _e517);
            let _e520 = texel_2[0u];
            let _e521 = (_e520 < 0i);
            phi_2809_ = _e521;
            if !(_e521) {
                let _e524 = texel_2[0u];
                phi_2809_ = (_e524 > 63i);
            }
            let _e527 = phi_2809_;
            if _e527 {
                let _e529 = texel_2[0u];
                let _e532 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e529, 0i, 63i), (63i - _e532));
            }
            let _e536 = texel_2[1u];
            let _e537 = (_e536 < 0i);
            phi_2828_ = _e537;
            if !(_e537) {
                let _e540 = texel_2[1u];
                phi_2828_ = (_e540 > 63i);
            }
            let _e543 = phi_2828_;
            if _e543 {
                let _e545 = texel_2[0u];
                let _e548 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e545), clamp(_e548, 0i, 63i));
            }
            let _e551 = origin_1;
            let _e552 = texel_2;
            texel_2 = (_e551 + (clamp(_e552, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e556 = share_1;
            let _e557 = texel_2;
            let _e558 = textureLoad(localLightDataTexture, _e557, 0i);
            let _e560 = smokeNear_1;
            smokeNear_1 = (_e560 + (_e558 * _e556));
            let _e562 = share_1;
            let _e563 = texel_2;
            let _e565 = textureLoad(localLightDataTexture, (_e563 + vec2<i32>(1i, 0i)), 0i);
            let _e567 = smokeFar_1;
            smokeFar_1 = (_e567 + (_e565 * _e562));
            continue;
        } else {
            break;
        }
        continuing {
            let _e569 = n_11;
            n_11 = (_e569 + 1i);
        }
    }
    let _e571 = smokeNear_1;
    param_158 = _e571;
    let _e572 = smokeFar_1;
    param_159 = _e572;
    let _e573 = at_9;
    param_160 = _e573;
    let _e574 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_158), (&param_159), (&param_160));
    return _e574;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_26: f32;

    let _e364 = (*gap_3);
    if (_e364 <= 0f) {
        local_26 = 1f;
    } else {
        let _e366 = (*gap_3);
        let _e368 = lightDepth;
        local_26 = exp((-(_e366) / max(_e368, 0.000001f)));
    }
    let _e372 = local_26;
    return _e372;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e362 = lightDepth;
    return (_e362 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;

    let _e371 = unnamed_1.localLights[0i][0u];
    let _e374 = (*tile_1);
    at_10 = ((4i * i32(_e371)) + (4i * _e374));
    let _e377 = at_10;
    param_161 = _e377;
    let _e378 = lightTexel_u0028_i1_u003b((&param_161));
    let _e379 = at_10;
    param_162 = (_e379 + 1i);
    let _e381 = lightTexel_u0028_i1_u003b((&param_162));
    let _e382 = at_10;
    param_163 = (_e382 + 2i);
    let _e384 = lightTexel_u0028_i1_u003b((&param_163));
    let _e385 = at_10;
    param_164 = (_e385 + 3i);
    let _e387 = lightTexel_u0028_i1_u003b((&param_164));
    return mat4x4<f32>(vec4<f32>(_e378.x, _e378.y, _e378.z, _e378.w), vec4<f32>(_e381.x, _e381.y, _e381.z, _e381.w), vec4<f32>(_e384.x, _e384.y, _e384.z, _e384.w), vec4<f32>(_e387.x, _e387.y, _e387.z, _e387.w));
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
    var phi_4377_: bool;
    var phi_4388_: bool;

    let _e411 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e411));
    let _e415 = size_4[0u];
    tile_2 = vec2((_e415 / 6f));
    let _e418 = (*setting);
    slot = (i32(_e418) - 1i);
    let _e422 = size_4[1u];
    let _e424 = tile_2[1u];
    rows = i32(((_e422 / _e424) + 0.5f));
    let _e428 = (*distanceToLight);
    let _e431 = tile_2[0u];
    footprint = ((2f * _e428) / _e431);
    let _e433 = (*shadowSpread);
    let _e434 = footprint;
    footprint = (_e434 * _e433);
    let _e436 = surfaceNormal;
    param_165 = _e436;
    param_166 = vec3<f32>(0f, 1f, 0f);
    let _e437 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    normal = _e437;
    let _e438 = normal;
    let _e439 = (*l_1);
    nl_1 = dot(_e438, _e439);
    let _e441 = nl_1;
    if (_e441 < 0f) {
        let _e443 = normal;
        normal = -(_e443);
    }
    let _e445 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e445 > 1f));
    let _e448 = world;
    let _e449 = shadowOffset;
    let _e451 = footprint;
    let _e452 = normal;
    let _e453 = nl_1;
    let _e454 = nl_1;
    let _e460 = towardLight;
    let _e461 = (*l_1);
    receiver = ((_e448 + _e449) + (((_e452 * sqrt(max(0f, (1f - (_e453 * _e454))))) + (_e461 * _e460)) * _e451));
    let _e466 = (*spot_2);
    if _e466 {
        local_27 = 0i;
    } else {
        let _e467 = receiver;
        let _e468 = (*position);
        param_167 = (_e467 - _e468);
        let _e470 = pointFace_u0028_vf3_u003b((&param_167));
        local_27 = _e470;
    }
    let _e471 = local_27;
    face_3 = _e471;
    let _e472 = slot;
    let _e473 = rows;
    let _e475 = face_3;
    let _e477 = slot;
    let _e478 = rows;
    cell_2 = vec2<i32>(((_e472 / _e473) + _e475), (_e477 - (i32(floor((f32(_e477) / f32(_e478)))) * _e478)));
    let _e488 = cell_2[1u];
    let _e491 = cell_2[0u];
    param_168 = ((6i * _e488) + _e491);
    let _e493 = localShadowMatrix_u0028_i1_u003b((&param_168));
    let _e494 = receiver;
    clip_3 = (_e493 * vec4<f32>(_e494.x, _e494.y, _e494.z, 1f));
    let _e501 = clip_3[3u];
    if (_e501 <= 0f) {
        return 1f;
    }
    let _e503 = clip_3;
    let _e506 = clip_3[3u];
    p_5 = (_e503.xyz / vec3(_e506));
    let _e510 = p_5[2u];
    let _e511 = (_e510 < 0f);
    phi_4377_ = _e511;
    if !(_e511) {
        let _e514 = p_5[2u];
        phi_4377_ = (_e514 > 1f);
    }
    let _e517 = phi_4377_;
    phi_4388_ = _e517;
    if !(_e517) {
        let _e519 = p_5;
        phi_4388_ = any((abs(_e519.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e525 = phi_4388_;
    if _e525 {
        return 1f;
    }
    let _e526 = p_5;
    uv_5 = ((_e526.xy * 0.5f) + vec2(0.5f));
    let _e532 = uv_5[1u];
    uv_5[1u] = (1f - _e532);
    let _e535 = uv_5;
    let _e536 = tile_2;
    texel_3 = ((_e535 * _e536) - vec2(0.5f));
    let _e540 = texel_3;
    first_2 = (floor(_e540) + vec2(0.5f));
    let _e544 = tile_2;
    let _e545 = cell_2;
    origin_2 = (_e544 * vec2<f32>(_e545));
    let _e548 = origin_2;
    let _e549 = first_2;
    let _e550 = tile_2;
    let _e555 = size_4;
    lo_4 = ((_e548 + clamp(_e549, vec2<f32>(0.5f, 0.5f), (_e550 - vec2(0.5f)))) / _e555);
    let _e557 = origin_2;
    let _e558 = first_2;
    let _e561 = tile_2;
    let _e566 = size_4;
    hi_4 = ((_e557 + clamp((_e558 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e561 - vec2(0.5f)))) / _e566);
    let _e568 = texel_3;
    f_5 = fract(_e568);
    let _e571 = p_5[2u];
    z = (_e571 - 0.0000005f);
    let _e573 = lo_4;
    let _e574 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e573, 0f);
    let _e577 = hi_4[0u];
    let _e579 = lo_4[1u];
    let _e581 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e577, _e579), 0f);
    let _e584 = lo_4[0u];
    let _e586 = hi_4[1u];
    let _e588 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e584, _e586), 0f);
    let _e590 = hi_4;
    let _e591 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e590, 0f);
    storedDepth = vec4<f32>(_e574.x, _e581.x, _e588.x, _e591.x);
    let _e594 = entersSurface_u0028_();
    lightEnters = _e594;
    let _e595 = lightEnters;
    if _e595 {
        let _e597 = cell_2[1u];
        let _e600 = cell_2[0u];
        param_169 = ((6i * _e597) + _e600);
        let _e602 = localShadowMatrix_u0028_i1_u003b((&param_169));
        m = _e602;
        let _e605 = m[0][2u];
        let _e608 = m[1][2u];
        let _e611 = m[2][2u];
        alongZ = vec3<f32>(_e605, _e608, _e611);
        let _e615 = m[0][3u];
        let _e618 = m[1][3u];
        let _e621 = m[2][3u];
        alongW = vec3<f32>(_e615, _e618, _e621);
        let _e623 = alongZ;
        let _e624 = alongW;
        let _e626 = alongW;
        let _e627 = alongW;
        slope = (dot(_e623, _e624) / dot(_e626, _e627));
        let _e632 = m[3][2u];
        let _e633 = slope;
        let _e636 = m[3][3u];
        start_2 = (_e632 - (_e633 * _e636));
        let _e640 = clip_3[3u];
        let _e641 = start_2;
        let _e642 = storedDepth;
        let _e643 = slope;
        gap_4 = (vec4(_e640) - (vec4(_e641) / min((_e642 - vec4(_e643)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e652 = gap_4[0u];
        param_170 = _e652;
        let _e653 = pastOccluder_u0028_f1_u003b((&param_170));
        a_4 = _e653;
        let _e655 = gap_4[1u];
        param_171 = _e655;
        let _e656 = pastOccluder_u0028_f1_u003b((&param_171));
        b_3 = _e656;
        let _e658 = gap_4[2u];
        param_172 = _e658;
        let _e659 = pastOccluder_u0028_f1_u003b((&param_172));
        c_7 = _e659;
        let _e661 = gap_4[3u];
        param_173 = _e661;
        let _e662 = pastOccluder_u0028_f1_u003b((&param_173));
        d_9 = _e662;
    } else {
        let _e663 = z;
        let _e665 = storedDepth[0u];
        a_4 = step(_e663, _e665);
        let _e667 = z;
        let _e669 = storedDepth[1u];
        b_3 = step(_e667, _e669);
        let _e671 = z;
        let _e673 = storedDepth[2u];
        c_7 = step(_e671, _e673);
        let _e675 = z;
        let _e677 = storedDepth[3u];
        d_9 = step(_e675, _e677);
    }
    let _e679 = a_4;
    let _e680 = b_3;
    let _e682 = f_5[0u];
    let _e684 = c_7;
    let _e685 = d_9;
    let _e687 = f_5[0u];
    let _e690 = f_5[1u];
    let _e692 = (*setting);
    return mix(mix(mix(_e679, _e680, _e682), mix(_e684, _e685, _e687), _e690), 1f, fract(_e692));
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

    let _e386 = (*v_6);
    let _e387 = (*l_2);
    param_174 = (_e386 + _e387);
    let _e389 = (*n_12);
    param_175 = _e389;
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    h_4 = _e390;
    let _e391 = (*n_12);
    let _e392 = (*l_2);
    nl_2 = clamp(dot(_e391, _e392), 0f, 1f);
    let _e395 = (*n_12);
    let _e396 = (*v_6);
    nv_2 = clamp(dot(_e395, _e396), 0f, 1f);
    let _e399 = (*n_12);
    let _e400 = h_4;
    nh_1 = clamp(dot(_e399, _e400), 0f, 1f);
    let _e403 = (*v_6);
    let _e404 = h_4;
    vh_1 = clamp(dot(_e403, _e404), 0f, 1f);
    let _e407 = (*roughness_6);
    let _e408 = (*roughness_6);
    alpha = (_e407 * _e408);
    let _e410 = alpha;
    let _e411 = alpha;
    a2_1 = (_e410 * _e411);
    let _e413 = nh_1;
    let _e414 = nh_1;
    let _e417 = a2_1;
    let _e418 = nh_1;
    let _e420 = nh_1;
    f_6 = ((1f - (_e413 * _e414)) + ((_e417 * _e418) * _e420));
    let _e423 = a2_1;
    let _e424 = f_6;
    let _e426 = f_6;
    distribution = (_e423 / ((3.1415927f * _e424) * _e426));
    let _e429 = nl_2;
    let _e430 = nv_2;
    let _e431 = nv_2;
    let _e433 = a2_1;
    let _e436 = a2_1;
    let _e440 = nv_2;
    let _e441 = nl_2;
    let _e442 = nl_2;
    let _e444 = a2_1;
    let _e447 = a2_1;
    smith_1 = ((_e429 * sqrt((((_e430 * _e431) * (1f - _e433)) + _e436))) + (_e440 * sqrt((((_e441 * _e442) * (1f - _e444)) + _e447))));
    let _e452 = smith_1;
    if (_e452 > 0f) {
        let _e454 = (*highlight_1);
        let _e455 = distribution;
        let _e457 = smith_1;
        local_28 = ((_e454 * _e455) * (0.5f / _e457));
    } else {
        local_28 = 0f;
    }
    let _e460 = local_28;
    specular = _e460;
    let _e461 = vh_1;
    schlick_1 = pow((1f - _e461), 5f);
    let _e464 = (*base_4);
    let _e467 = specular;
    let _e469 = keptSpecular;
    let _e470 = schlick_1;
    dielectric = mix((_e464 / vec3(3.1415927f)), vec3(_e467), vec3((_e469 * (0.04f + (0.96f * _e470)))));
    let _e476 = (*base_4);
    let _e477 = schlick_1;
    let _e480 = specular;
    metal = (mix(_e476, vec3<f32>(1f, 1f, 1f), vec3(_e477)) * _e480);
    let _e482 = nl_2;
    let _e484 = dielectric;
    let _e485 = metal;
    let _e486 = (*metallic_3);
    return (mix(_e484, _e485, vec3(_e486)) * (3.1415927f * _e482));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e366 = (*scatter)[0u];
    let _e368 = (*scatter)[1u];
    let _e370 = (*scatter)[2u];
    mostScatter = max(_e366, max(_e368, _e370));
    let _e373 = (*shadow_1);
    let _e376 = mostScatter;
    let _e377 = (*scatter);
    return pow(vec3(max(_e373, 0.00001f)), clamp((vec3(_e376) / max(_e377, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e384 = (*v_7);
    let _e385 = (*l_3);
    param_176 = (_e384 + _e385);
    let _e387 = (*n_13);
    param_177 = _e387;
    let _e388 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    h_5 = _e388;
    let _e389 = (*n_13);
    let _e390 = (*l_3);
    let _e393 = (*smoothNormal);
    let _e394 = (*l_3);
    let _e397 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e389, _e390)), vec3(dot(_e393, _e394)), min((_e397 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e401 = facing_1;
    let _e402 = (*scatter_1);
    let _e404 = (*scatter_1);
    wrapLight = clamp(((_e401 + _e402) / (vec3(1f) + _e404)), vec3(0f), vec3(1f));
    let _e411 = wrapLight;
    let _e413 = (*scatter_1);
    let _e417 = (*scatter_1);
    let _e421 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e411, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e413)) * (vec3(2f) + _e417)) / (vec3(2f) + (_e421 * 2f)));
    let _e426 = keptSpecular;
    let _e427 = (*v_7);
    let _e428 = h_5;
    fresnel = (_e426 * (0.04f + (0.96f * pow((1f - clamp(dot(_e427, _e428), 0f, 1f)), 5f))));
    let _e436 = (*base_5);
    let _e437 = fresnel;
    let _e440 = wrapDiffuse;
    param_178 = vec3<f32>(0f, 0f, 0f);
    param_179 = 0f;
    let _e442 = (*roughness_7);
    param_180 = _e442;
    let _e443 = (*highlight_2);
    param_181 = _e443;
    let _e444 = (*n_13);
    param_182 = _e444;
    let _e445 = (*v_7);
    param_183 = _e445;
    let _e446 = (*l_3);
    param_184 = _e446;
    let _e447 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
    return (((_e436 * (1f - _e437)) * _e440) + _e447);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e364 = (*width_1);
    let _e366 = (*offset);
    let _e368 = (*offset);
    let _e370 = (*width_1);
    let _e371 = (*width_1);
    return ((0.3989423f / _e364) * exp((((-0.5f * _e366) * _e368) / (_e370 * _e371))));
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

    let _e398 = keptSpecular;
    let _e399 = (*highlight_3);
    (*highlight_3) = (_e399 * _e398);
    let _e401 = (*t_2);
    let _e402 = (*l_4);
    sinL = clamp(dot(_e401, _e402), -1f, 1f);
    let _e405 = (*t_2);
    let _e406 = (*v_8);
    sinV = clamp(dot(_e405, _e406), -1f, 1f);
    let _e409 = sinV;
    let _e411 = sinL;
    cosD = cos((0.5f * abs((asin(_e409) - asin(_e411)))));
    let _e417 = (*l_4);
    let _e418 = sinL;
    let _e419 = (*t_2);
    lAcross = (_e417 - (_e419 * _e418));
    let _e422 = (*v_8);
    let _e423 = sinV;
    let _e424 = (*t_2);
    vAcross = (_e422 - (_e424 * _e423));
    let _e427 = lAcross;
    let _e428 = vAcross;
    let _e430 = lAcross;
    let _e431 = lAcross;
    let _e433 = vAcross;
    let _e434 = vAcross;
    cosPhi = (dot(_e427, _e428) * inverseSqrt(((dot(_e430, _e431) * dot(_e433, _e434)) + 0.000001f)));
    let _e440 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e440)), 0f, 1f));
    let _e445 = (*roughness_8);
    let _e446 = (*roughness_8);
    width_2 = max((_e445 * _e446), 0.03f);
    let _e451 = unnamed.drawFiber[1u];
    scaleLean = _e451;
    let _e452 = sinL;
    let _e453 = sinV;
    sinSum = (_e452 + _e453);
    let _e455 = (*v_8);
    let _e456 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e455, _e456))), 0f, 1f))), 5f);
    let _e464 = (*base_6);
    hairPigment = clamp(_e464, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e466 = (*highlight_3);
    let _e467 = sinSum;
    let _e468 = scaleLean;
    let _e471 = width_2;
    param_185 = _e471;
    param_186 = (_e467 + (2f * _e468));
    let _e472 = strandLobe_u0028_f1_u003b_f1_u003b((&param_185), (&param_186));
    let _e475 = cosHalf;
    let _e477 = grazeWeight;
    light_8 = vec3(((((_e466 * _e472) * 0.25f) * _e475) * (0.0465f + (0.9535f * _e477))));
    let _e482 = cosD;
    let _e484 = cosD;
    bentIndex = ((1.19f / _e482) + (0.36f * _e484));
    let _e487 = cosPhi;
    let _e490 = bentIndex;
    let _e493 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e487)) / _e490)) * _e493);
    let _e495 = cosD;
    let _e496 = h_6;
    let _e497 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e495 * sqrt(clamp((1f - (_e496 * _e497)), 0f, 1f)))), 5f))));
    let _e508 = hairPigment;
    let _e509 = h_6;
    let _e510 = h_6;
    let _e512 = bentIndex;
    let _e513 = bentIndex;
    let _e520 = cosD;
    passOnce = pow(_e508, vec3(((0.5f * sqrt(clamp((1f - ((_e509 * _e510) / (_e512 * _e513))), 0f, 1f))) / _e520)));
    let _e526 = unnamed.drawFiber[0u];
    let _e527 = width_2;
    let _e529 = sinSum;
    let _e530 = scaleLean;
    param_187 = (0.5f * _e527);
    param_188 = (_e529 - _e530);
    let _e532 = strandLobe_u0028_f1_u003b_f1_u003b((&param_187), (&param_188));
    let _e534 = cosPhi;
    let _e539 = passIn;
    let _e541 = passIn;
    let _e543 = passOnce;
    let _e545 = light_8;
    light_8 = (_e545 + (_e543 * ((((_e526 * _e532) * exp(((-3.65f * _e534) - 3.98f))) * _e539) * _e541)));
    let _e547 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e547)), 5f))));
    let _e554 = (*highlight_3);
    let _e555 = width_2;
    let _e557 = sinSum;
    let _e558 = scaleLean;
    param_189 = (2f * _e555);
    param_190 = (_e557 - (4f * _e558));
    let _e561 = strandLobe_u0028_f1_u003b_f1_u003b((&param_189), (&param_190));
    let _e563 = cosPhi;
    let _e568 = edge_3;
    let _e570 = edge_3;
    let _e572 = edge_3;
    let _e575 = hairPigment;
    let _e576 = cosD;
    let _e581 = light_8;
    light_8 = (_e581 + (pow(_e575, vec3((0.8f / _e576))) * (((((_e554 * _e561) * exp(((17f * _e563) - 16.78f))) * _e568) * _e570) * (1f - _e572))));
    let _e583 = vAcross;
    param_191 = _e583;
    let _e584 = (*v_8);
    param_192 = _e584;
    let _e585 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_191), (&param_192));
    facing_2 = _e585;
    let _e586 = facing_2;
    let _e587 = (*l_4);
    wrapLight_1 = clamp(((dot(_e586, _e587) + 1f) * 0.25f), 0f, 1f);
    let _e592 = hairPigment;
    pigmentLuma = max(dot(_e592, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e595 = hairPigment;
    let _e597 = wrapLight_1;
    let _e601 = hairPigment;
    let _e602 = pigmentLuma;
    let _e605 = (*shadow_2);
    let _e610 = light_8;
    light_8 = (_e610 + (((sqrt(_e595) * _e597) / vec3(3.1415927f)) * pow((_e601 / vec3(_e602)), vec3((1f - _e605)))));
    let _e612 = light_8;
    return (max(_e612, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e459 = (*i_8);
    let _e462 = unnamed_1.cascadeTexels[_e459];
    texel_4 = _e462;
    let _e465 = unnamed_1.cascadeView[3u];
    count_4 = _e465;
    let _e466 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e466).y);
    let _e472 = unnamed_1.cascadeSettings[1u];
    let _e473 = texel_4;
    let _e474 = size_5;
    let _e477 = size_5;
    radius = max((_e472 / (_e473 * _e474)), (1.5f / _e477));
    let _e480 = (*i_8);
    let _e483 = unnamed_1.cascadeMatrices[_e480];
    m_1 = _e483;
    let _e484 = m_1;
    let _e485 = (*p_6);
    let _e486 = (*n_14);
    let _e487 = texel_4;
    let _e490 = (_e485 + (_e486 * (1.4f * _e487)));
    c_8 = (_e484 * vec4<f32>(_e490.x, _e490.y, _e490.z, 1f));
    let _e496 = m_1;
    let _e497 = (*dpdx_);
    ex = (_e496 * vec4<f32>(_e497.x, _e497.y, _e497.z, 0f)).xyz;
    let _e504 = m_1;
    let _e505 = (*dpdy_);
    ey = (_e504 * vec4<f32>(_e505.x, _e505.y, _e505.z, 0f)).xyz;
    let _e512 = ex;
    ux = (_e512.xy * 0.5f);
    let _e515 = ey;
    uy = (_e515.xy * 0.5f);
    let _e518 = c_8;
    uv_6 = ((_e518.xy * 0.5f) + vec2(0.5f));
    let _e524 = uv_6[1u];
    uv_6[1u] = (1f - _e524);
    let _e528 = ux[1u];
    ux[1u] = -(_e528);
    let _e532 = uy[1u];
    uy[1u] = -(_e532);
    let _e536 = ux[0u];
    let _e538 = uy[1u];
    let _e541 = ux[1u];
    let _e543 = uy[0u];
    det = ((_e536 * _e538) - (_e541 * _e543));
    let _e546 = det;
    if (abs(_e546) > 0.00000000000001f) {
        let _e550 = ex[2u];
        let _e552 = uy[1u];
        let _e555 = ey[2u];
        let _e557 = ux[1u];
        let _e561 = ey[2u];
        let _e563 = ux[0u];
        let _e566 = ex[2u];
        let _e568 = uy[0u];
        let _e572 = det;
        local_29 = (vec2<f32>(((_e550 * _e552) - (_e555 * _e557)), ((_e561 * _e563) - (_e566 * _e568))) / vec2(_e572));
    } else {
        local_29 = vec2<f32>(0f, 0f);
    }
    let _e575 = local_29;
    slope_1 = _e575;
    let _e576 = radius;
    let _e578 = texel_4;
    let _e580 = size_5;
    let _e582 = (*i_8);
    let _e585 = unnamed_1.cascadeDepths[_e582];
    limit_1 = ((((4f * _e576) * _e578) * _e580) / _e585);
    let _e588 = c_8[2u];
    let _e589 = texel_4;
    let _e591 = (*i_8);
    let _e594 = unnamed_1.cascadeDepths[_e591];
    let _e597 = slope_1;
    let _e599 = size_5;
    let _e601 = limit_1;
    z_1 = ((_e588 - ((0.6f * _e589) / _e594)) - min((length(_e597) / _e599), _e601));
    let _e604 = size_5;
    lo_5 = vec2((0.5f / _e604));
    let _e607 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e607);
    v_9 = 0f;
    let _e609 = entersSurface_u0028_();
    lightEnters_1 = _e609;
    let _e610 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e610);
    let _e612 = uv_6;
    let _e613 = offset_1;
    let _e615 = lo_5;
    let _e616 = hi_5;
    q_3 = clamp((_e612 + _e613), _e615, _e616);
    let _e618 = z_1;
    let _e619 = slope_1;
    let _e620 = offset_1;
    let _e622 = limit_1;
    let _e624 = limit_1;
    plane = (_e618 + clamp(dot(_e619, _e620), -(_e622), _e624));
    let _e627 = (*i_8);
    let _e630 = q_3[0u];
    let _e632 = count_4;
    let _e635 = q_3[1u];
    let _e637 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e627) + _e630) / _e632), _e635), 0f);
    d_10 = _e637.x;
    let _e639 = lightEnters_1;
    if _e639 {
        let _e640 = plane;
        let _e641 = d_10;
        let _e643 = (*i_8);
        let _e646 = unnamed_1.cascadeDepths[_e643];
        param_193 = ((_e640 - _e641) * _e646);
        let _e648 = pastOccluder_u0028_f1_u003b((&param_193));
        local_30 = _e648;
    } else {
        let _e649 = plane;
        let _e650 = d_10;
        local_30 = step(_e649, _e650);
    }
    let _e652 = local_30;
    let _e653 = v_9;
    v_9 = (_e653 + _e652);
    let _e655 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e655);
    let _e657 = uv_6;
    let _e658 = offset_2;
    let _e660 = lo_5;
    let _e661 = hi_5;
    q_4 = clamp((_e657 + _e658), _e660, _e661);
    let _e663 = z_1;
    let _e664 = slope_1;
    let _e665 = offset_2;
    let _e667 = limit_1;
    let _e669 = limit_1;
    plane_1 = (_e663 + clamp(dot(_e664, _e665), -(_e667), _e669));
    let _e672 = (*i_8);
    let _e675 = q_4[0u];
    let _e677 = count_4;
    let _e680 = q_4[1u];
    let _e682 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e672) + _e675) / _e677), _e680), 0f);
    d_11 = _e682.x;
    let _e684 = lightEnters_1;
    if _e684 {
        let _e685 = plane_1;
        let _e686 = d_11;
        let _e688 = (*i_8);
        let _e691 = unnamed_1.cascadeDepths[_e688];
        param_194 = ((_e685 - _e686) * _e691);
        let _e693 = pastOccluder_u0028_f1_u003b((&param_194));
        local_31 = _e693;
    } else {
        let _e694 = plane_1;
        let _e695 = d_11;
        local_31 = step(_e694, _e695);
    }
    let _e697 = local_31;
    let _e698 = v_9;
    v_9 = (_e698 + _e697);
    let _e700 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e700);
    let _e702 = uv_6;
    let _e703 = offset_3;
    let _e705 = lo_5;
    let _e706 = hi_5;
    q_5 = clamp((_e702 + _e703), _e705, _e706);
    let _e708 = z_1;
    let _e709 = slope_1;
    let _e710 = offset_3;
    let _e712 = limit_1;
    let _e714 = limit_1;
    plane_2 = (_e708 + clamp(dot(_e709, _e710), -(_e712), _e714));
    let _e717 = (*i_8);
    let _e720 = q_5[0u];
    let _e722 = count_4;
    let _e725 = q_5[1u];
    let _e727 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e717) + _e720) / _e722), _e725), 0f);
    d_12 = _e727.x;
    let _e729 = lightEnters_1;
    if _e729 {
        let _e730 = plane_2;
        let _e731 = d_12;
        let _e733 = (*i_8);
        let _e736 = unnamed_1.cascadeDepths[_e733];
        param_195 = ((_e730 - _e731) * _e736);
        let _e738 = pastOccluder_u0028_f1_u003b((&param_195));
        local_32 = _e738;
    } else {
        let _e739 = plane_2;
        let _e740 = d_12;
        local_32 = step(_e739, _e740);
    }
    let _e742 = local_32;
    let _e743 = v_9;
    v_9 = (_e743 + _e742);
    let _e745 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e745);
    let _e747 = uv_6;
    let _e748 = offset_4;
    let _e750 = lo_5;
    let _e751 = hi_5;
    q_6 = clamp((_e747 + _e748), _e750, _e751);
    let _e753 = z_1;
    let _e754 = slope_1;
    let _e755 = offset_4;
    let _e757 = limit_1;
    let _e759 = limit_1;
    plane_3 = (_e753 + clamp(dot(_e754, _e755), -(_e757), _e759));
    let _e762 = (*i_8);
    let _e765 = q_6[0u];
    let _e767 = count_4;
    let _e770 = q_6[1u];
    let _e772 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e762) + _e765) / _e767), _e770), 0f);
    d_13 = _e772.x;
    let _e774 = lightEnters_1;
    if _e774 {
        let _e775 = plane_3;
        let _e776 = d_13;
        let _e778 = (*i_8);
        let _e781 = unnamed_1.cascadeDepths[_e778];
        param_196 = ((_e775 - _e776) * _e781);
        let _e783 = pastOccluder_u0028_f1_u003b((&param_196));
        local_33 = _e783;
    } else {
        let _e784 = plane_3;
        let _e785 = d_13;
        local_33 = step(_e784, _e785);
    }
    let _e787 = local_33;
    let _e788 = v_9;
    v_9 = (_e788 + _e787);
    let _e790 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e790);
    let _e792 = uv_6;
    let _e793 = offset_5;
    let _e795 = lo_5;
    let _e796 = hi_5;
    q_7 = clamp((_e792 + _e793), _e795, _e796);
    let _e798 = z_1;
    let _e799 = slope_1;
    let _e800 = offset_5;
    let _e802 = limit_1;
    let _e804 = limit_1;
    plane_4 = (_e798 + clamp(dot(_e799, _e800), -(_e802), _e804));
    let _e807 = (*i_8);
    let _e810 = q_7[0u];
    let _e812 = count_4;
    let _e815 = q_7[1u];
    let _e817 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e807) + _e810) / _e812), _e815), 0f);
    d_14 = _e817.x;
    let _e819 = lightEnters_1;
    if _e819 {
        let _e820 = plane_4;
        let _e821 = d_14;
        let _e823 = (*i_8);
        let _e826 = unnamed_1.cascadeDepths[_e823];
        param_197 = ((_e820 - _e821) * _e826);
        let _e828 = pastOccluder_u0028_f1_u003b((&param_197));
        local_34 = _e828;
    } else {
        let _e829 = plane_4;
        let _e830 = d_14;
        local_34 = step(_e829, _e830);
    }
    let _e832 = local_34;
    let _e833 = v_9;
    v_9 = (_e833 + _e832);
    let _e835 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e835);
    let _e837 = uv_6;
    let _e838 = offset_6;
    let _e840 = lo_5;
    let _e841 = hi_5;
    q_8 = clamp((_e837 + _e838), _e840, _e841);
    let _e843 = z_1;
    let _e844 = slope_1;
    let _e845 = offset_6;
    let _e847 = limit_1;
    let _e849 = limit_1;
    plane_5 = (_e843 + clamp(dot(_e844, _e845), -(_e847), _e849));
    let _e852 = (*i_8);
    let _e855 = q_8[0u];
    let _e857 = count_4;
    let _e860 = q_8[1u];
    let _e862 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e852) + _e855) / _e857), _e860), 0f);
    d_15 = _e862.x;
    let _e864 = lightEnters_1;
    if _e864 {
        let _e865 = plane_5;
        let _e866 = d_15;
        let _e868 = (*i_8);
        let _e871 = unnamed_1.cascadeDepths[_e868];
        param_198 = ((_e865 - _e866) * _e871);
        let _e873 = pastOccluder_u0028_f1_u003b((&param_198));
        local_35 = _e873;
    } else {
        let _e874 = plane_5;
        let _e875 = d_15;
        local_35 = step(_e874, _e875);
    }
    let _e877 = local_35;
    let _e878 = v_9;
    v_9 = (_e878 + _e877);
    let _e880 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e880);
    let _e882 = uv_6;
    let _e883 = offset_7;
    let _e885 = lo_5;
    let _e886 = hi_5;
    q_9 = clamp((_e882 + _e883), _e885, _e886);
    let _e888 = z_1;
    let _e889 = slope_1;
    let _e890 = offset_7;
    let _e892 = limit_1;
    let _e894 = limit_1;
    plane_6 = (_e888 + clamp(dot(_e889, _e890), -(_e892), _e894));
    let _e897 = (*i_8);
    let _e900 = q_9[0u];
    let _e902 = count_4;
    let _e905 = q_9[1u];
    let _e907 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e897) + _e900) / _e902), _e905), 0f);
    d_16 = _e907.x;
    let _e909 = lightEnters_1;
    if _e909 {
        let _e910 = plane_6;
        let _e911 = d_16;
        let _e913 = (*i_8);
        let _e916 = unnamed_1.cascadeDepths[_e913];
        param_199 = ((_e910 - _e911) * _e916);
        let _e918 = pastOccluder_u0028_f1_u003b((&param_199));
        local_36 = _e918;
    } else {
        let _e919 = plane_6;
        let _e920 = d_16;
        local_36 = step(_e919, _e920);
    }
    let _e922 = local_36;
    let _e923 = v_9;
    v_9 = (_e923 + _e922);
    let _e925 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e925);
    let _e927 = uv_6;
    let _e928 = offset_8;
    let _e930 = lo_5;
    let _e931 = hi_5;
    q_10 = clamp((_e927 + _e928), _e930, _e931);
    let _e933 = z_1;
    let _e934 = slope_1;
    let _e935 = offset_8;
    let _e937 = limit_1;
    let _e939 = limit_1;
    plane_7 = (_e933 + clamp(dot(_e934, _e935), -(_e937), _e939));
    let _e942 = (*i_8);
    let _e945 = q_10[0u];
    let _e947 = count_4;
    let _e950 = q_10[1u];
    let _e952 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e942) + _e945) / _e947), _e950), 0f);
    d_17 = _e952.x;
    let _e954 = lightEnters_1;
    if _e954 {
        let _e955 = plane_7;
        let _e956 = d_17;
        let _e958 = (*i_8);
        let _e961 = unnamed_1.cascadeDepths[_e958];
        param_200 = ((_e955 - _e956) * _e961);
        let _e963 = pastOccluder_u0028_f1_u003b((&param_200));
        local_37 = _e963;
    } else {
        let _e964 = plane_7;
        let _e965 = d_17;
        local_37 = step(_e964, _e965);
    }
    let _e967 = local_37;
    let _e968 = v_9;
    v_9 = (_e968 + _e967);
    let _e970 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e970);
    let _e972 = uv_6;
    let _e973 = offset_9;
    let _e975 = lo_5;
    let _e976 = hi_5;
    q_11 = clamp((_e972 + _e973), _e975, _e976);
    let _e978 = z_1;
    let _e979 = slope_1;
    let _e980 = offset_9;
    let _e982 = limit_1;
    let _e984 = limit_1;
    plane_8 = (_e978 + clamp(dot(_e979, _e980), -(_e982), _e984));
    let _e987 = (*i_8);
    let _e990 = q_11[0u];
    let _e992 = count_4;
    let _e995 = q_11[1u];
    let _e997 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e987) + _e990) / _e992), _e995), 0f);
    d_18 = _e997.x;
    let _e999 = lightEnters_1;
    if _e999 {
        let _e1000 = plane_8;
        let _e1001 = d_18;
        let _e1003 = (*i_8);
        let _e1006 = unnamed_1.cascadeDepths[_e1003];
        param_201 = ((_e1000 - _e1001) * _e1006);
        let _e1008 = pastOccluder_u0028_f1_u003b((&param_201));
        local_38 = _e1008;
    } else {
        let _e1009 = plane_8;
        let _e1010 = d_18;
        local_38 = step(_e1009, _e1010);
    }
    let _e1012 = local_38;
    let _e1013 = v_9;
    v_9 = (_e1013 + _e1012);
    let _e1015 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1015);
    let _e1017 = uv_6;
    let _e1018 = offset_10;
    let _e1020 = lo_5;
    let _e1021 = hi_5;
    q_12 = clamp((_e1017 + _e1018), _e1020, _e1021);
    let _e1023 = z_1;
    let _e1024 = slope_1;
    let _e1025 = offset_10;
    let _e1027 = limit_1;
    let _e1029 = limit_1;
    plane_9 = (_e1023 + clamp(dot(_e1024, _e1025), -(_e1027), _e1029));
    let _e1032 = (*i_8);
    let _e1035 = q_12[0u];
    let _e1037 = count_4;
    let _e1040 = q_12[1u];
    let _e1042 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1032) + _e1035) / _e1037), _e1040), 0f);
    d_19 = _e1042.x;
    let _e1044 = lightEnters_1;
    if _e1044 {
        let _e1045 = plane_9;
        let _e1046 = d_19;
        let _e1048 = (*i_8);
        let _e1051 = unnamed_1.cascadeDepths[_e1048];
        param_202 = ((_e1045 - _e1046) * _e1051);
        let _e1053 = pastOccluder_u0028_f1_u003b((&param_202));
        local_39 = _e1053;
    } else {
        let _e1054 = plane_9;
        let _e1055 = d_19;
        local_39 = step(_e1054, _e1055);
    }
    let _e1057 = local_39;
    let _e1058 = v_9;
    v_9 = (_e1058 + _e1057);
    let _e1060 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1060);
    let _e1062 = uv_6;
    let _e1063 = offset_11;
    let _e1065 = lo_5;
    let _e1066 = hi_5;
    q_13 = clamp((_e1062 + _e1063), _e1065, _e1066);
    let _e1068 = z_1;
    let _e1069 = slope_1;
    let _e1070 = offset_11;
    let _e1072 = limit_1;
    let _e1074 = limit_1;
    plane_10 = (_e1068 + clamp(dot(_e1069, _e1070), -(_e1072), _e1074));
    let _e1077 = (*i_8);
    let _e1080 = q_13[0u];
    let _e1082 = count_4;
    let _e1085 = q_13[1u];
    let _e1087 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1077) + _e1080) / _e1082), _e1085), 0f);
    d_20 = _e1087.x;
    let _e1089 = lightEnters_1;
    if _e1089 {
        let _e1090 = plane_10;
        let _e1091 = d_20;
        let _e1093 = (*i_8);
        let _e1096 = unnamed_1.cascadeDepths[_e1093];
        param_203 = ((_e1090 - _e1091) * _e1096);
        let _e1098 = pastOccluder_u0028_f1_u003b((&param_203));
        local_40 = _e1098;
    } else {
        let _e1099 = plane_10;
        let _e1100 = d_20;
        local_40 = step(_e1099, _e1100);
    }
    let _e1102 = local_40;
    let _e1103 = v_9;
    v_9 = (_e1103 + _e1102);
    let _e1105 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1105);
    let _e1107 = uv_6;
    let _e1108 = offset_12;
    let _e1110 = lo_5;
    let _e1111 = hi_5;
    q_14 = clamp((_e1107 + _e1108), _e1110, _e1111);
    let _e1113 = z_1;
    let _e1114 = slope_1;
    let _e1115 = offset_12;
    let _e1117 = limit_1;
    let _e1119 = limit_1;
    plane_11 = (_e1113 + clamp(dot(_e1114, _e1115), -(_e1117), _e1119));
    let _e1122 = (*i_8);
    let _e1125 = q_14[0u];
    let _e1127 = count_4;
    let _e1130 = q_14[1u];
    let _e1132 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1122) + _e1125) / _e1127), _e1130), 0f);
    d_21 = _e1132.x;
    let _e1134 = lightEnters_1;
    if _e1134 {
        let _e1135 = plane_11;
        let _e1136 = d_21;
        let _e1138 = (*i_8);
        let _e1141 = unnamed_1.cascadeDepths[_e1138];
        param_204 = ((_e1135 - _e1136) * _e1141);
        let _e1143 = pastOccluder_u0028_f1_u003b((&param_204));
        local_41 = _e1143;
    } else {
        let _e1144 = plane_11;
        let _e1145 = d_21;
        local_41 = step(_e1144, _e1145);
    }
    let _e1147 = local_41;
    let _e1148 = v_9;
    v_9 = (_e1148 + _e1147);
    let _e1150 = v_9;
    return (_e1150 / 12f);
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

    let _e386 = (*p_7);
    let _e388 = unnamed.camera;
    let _e392 = unnamed_1.cascadeView;
    depth = dot((_e386 - _e388.xyz), _e392.xyz);
    let _e397 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e397);
    let _e401 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e401;
    i_9 = 0i;
    loop {
        let _e402 = i_9;
        if (_e402 < 4i) {
            let _e404 = i_9;
            let _e405 = count_5;
            if (_e404 >= _e405) {
                break;
            }
            let _e407 = i_9;
            let _e410 = unnamed_1.cascadeSplits[_e407];
            split = _e410;
            let _e411 = depth;
            let _e412 = split;
            if (_e411 <= _e412) {
                let _e414 = i_9;
                param_205 = _e414;
                let _e415 = (*p_7);
                param_206 = _e415;
                let _e416 = (*n_15);
                param_207 = _e416;
                let _e417 = (*dpdx_1);
                param_208 = _e417;
                let _e418 = (*dpdy_1);
                param_209 = _e418;
                let _e419 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                v_10 = _e419;
                let _e420 = split;
                let _e421 = previous_1;
                let _e425 = unnamed_1.cascadeSettings[0u];
                band = ((_e420 - _e421) * _e425);
                let _e427 = band;
                if (_e427 > 0f) {
                    let _e429 = split;
                    let _e430 = band;
                    let _e432 = split;
                    let _e433 = depth;
                    local_42 = smoothstep((_e429 - _e430), _e432, _e433);
                } else {
                    local_42 = 0f;
                }
                let _e435 = local_42;
                f_7 = _e435;
                let _e436 = f_7;
                if (_e436 > 0f) {
                    let _e438 = v_10;
                    let _e439 = i_9;
                    let _e441 = count_5;
                    if ((_e439 + 1i) < _e441) {
                        let _e443 = i_9;
                        param_210 = (_e443 + 1i);
                        let _e445 = (*p_7);
                        param_211 = _e445;
                        let _e446 = (*n_15);
                        param_212 = _e446;
                        let _e447 = (*dpdx_1);
                        param_213 = _e447;
                        let _e448 = (*dpdy_1);
                        param_214 = _e448;
                        let _e449 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214));
                        local_43 = _e449;
                    } else {
                        local_43 = 1f;
                    }
                    let _e450 = local_43;
                    let _e451 = f_7;
                    v_10 = mix(_e438, _e450, _e451);
                }
                let _e453 = v_10;
                return _e453;
            }
            let _e454 = split;
            previous_1 = _e454;
            continue;
        } else {
            break;
        }
        continuing {
            let _e455 = i_9;
            i_9 = (_e455 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_44: f32;
    var param_215: f32;

    let _e368 = (*uv_7);
    let _e369 = textureSample(shadowMapTexture, shadowMapSampler, _e368);
    d_22 = _e369.x;
    let _e371 = entersSurface_u0028_();
    if _e371 {
        let _e372 = (*z_2);
        let _e373 = d_22;
        let _e375 = (*range_1);
        param_215 = ((_e372 - _e373) * _e375);
        let _e377 = pastOccluder_u0028_f1_u003b((&param_215));
        local_44 = _e377;
    } else {
        let _e378 = (*z_2);
        let _e379 = d_22;
        local_44 = step(_e378, _e379);
    }
    let _e381 = local_44;
    return _e381;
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
    var phi_587_: bool;
    var phi_594_: bool;

    let _e386 = (*p_8);
    let _e388 = (*p_8);
    edge_4 = min(_e386.xy, (vec2(1f) - _e388.xy));
    let _e394 = edge_4[0u];
    let _e396 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e394, _e396));
    let _e399 = fade_1;
    let _e400 = (_e399 == 0f);
    phi_587_ = _e400;
    if !(_e400) {
        let _e403 = (*p_8)[2u];
        phi_587_ = (_e403 < 0f);
    }
    let _e406 = phi_587_;
    phi_594_ = _e406;
    if !(_e406) {
        let _e409 = (*p_8)[2u];
        phi_594_ = (_e409 > 1f);
    }
    let _e412 = phi_594_;
    if _e412 {
        return 1f;
    }
    let _e413 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e413)));
    let _e419 = (*p_8)[2u];
    z_3 = (_e419 - 0.00024f);
    range_2 = 0f;
    let _e424 = unnamed.drawLightProjection[0][2u];
    let _e428 = unnamed.drawLightProjection[1][2u];
    let _e432 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e424, _e428, _e432)), 0.000001f));
    let _e437 = z_3;
    param_216 = _e437;
    let _e438 = (*p_8);
    param_217 = _e438.xy;
    let _e440 = range_2;
    param_218 = _e440;
    let _e441 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    v_11 = _e441;
    let _e442 = d_23;
    a_5 = (_e442 * vec2<f32>(0.53f, 1.23f));
    let _e444 = d_23;
    b_4 = (_e444 * vec2<f32>(1.23f, -0.53f));
    let _e446 = (*p_8);
    let _e448 = a_5;
    let _e450 = z_3;
    param_219 = _e450;
    param_220 = (_e446.xy + _e448);
    let _e451 = range_2;
    param_221 = _e451;
    let _e452 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    let _e453 = (*p_8);
    let _e455 = a_5;
    let _e457 = z_3;
    param_222 = _e457;
    param_223 = (_e453.xy - _e455);
    let _e458 = range_2;
    param_224 = _e458;
    let _e459 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
    let _e461 = v_11;
    v_11 = (_e461 + (_e452 + _e459));
    let _e463 = (*p_8);
    let _e465 = b_4;
    let _e467 = z_3;
    param_225 = _e467;
    param_226 = (_e463.xy + _e465);
    let _e468 = range_2;
    param_227 = _e468;
    let _e469 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_225), (&param_226), (&param_227));
    let _e470 = (*p_8);
    let _e472 = b_4;
    let _e474 = z_3;
    param_228 = _e474;
    param_229 = (_e470.xy - _e472);
    let _e475 = range_2;
    param_230 = _e475;
    let _e476 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_228), (&param_229), (&param_230));
    let _e478 = v_11;
    v_11 = (_e478 + (_e469 + _e476));
    let _e480 = v_11;
    let _e482 = fade_1;
    return mix(1f, (_e480 * 0.2f), _e482);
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
    var phi_2486_: bool;
    var phi_2525_: bool;
    var phi_2536_: bool;

    phi_2486_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e384 = unnamed_1.smokeMap[3i][2u];
        phi_2486_ = (_e384 < 0.5f);
    }
    let _e387 = phi_2486_;
    if _e387 {
        return 1f;
    }
    let _e390 = unnamed_1.smokeMap[2i];
    let _e391 = (*p_9);
    at_11 = dot(_e390, vec4<f32>(_e391.x, _e391.y, _e391.z, 1f));
    let _e399 = unnamed_1.smokeMap[0i];
    let _e400 = (*p_9);
    let _e408 = unnamed_1.smokeMap[1i];
    let _e409 = (*p_9);
    uv_8 = vec2<f32>(dot(_e399, vec4<f32>(_e400.x, _e400.y, _e400.z, 1f)), dot(_e408, vec4<f32>(_e409.x, _e409.y, _e409.z, 1f)));
    let _e416 = at_11;
    let _e417 = (_e416 <= 0f);
    phi_2525_ = _e417;
    if !(_e417) {
        let _e419 = uv_8;
        phi_2525_ = any((_e419 < vec2<f32>(0f, 0f)));
    }
    let _e423 = phi_2525_;
    phi_2536_ = _e423;
    if !(_e423) {
        let _e425 = uv_8;
        let _e429 = unnamed_1.smokeMap[3i][1u];
        phi_2536_ = any((_e425 >= vec2((_e429 - 1f))));
    }
    let _e435 = phi_2536_;
    if _e435 {
        return 1f;
    }
    let _e436 = uv_8;
    a_6 = vec2<i32>(_e436);
    side_4 = vec2<i32>(2i, 1i);
    let _e441 = unnamed_1.smokeMap[3i][0u];
    let _e444 = a_6;
    let _e445 = side_4;
    corner_1 = (vec2<i32>(i32(_e441), 0i) + (_e444 * _e445));
    let _e448 = uv_8;
    let _e449 = a_6;
    f_8 = (_e448 - vec2<f32>(_e449));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e452 = n_16;
        if (_e452 < 4i) {
            let _e454 = n_16;
            let _e456 = n_16;
            smokeStep_1 = vec2<i32>((_e454 & 1i), (_e456 >> u32(1i)));
            let _e460 = corner_1;
            let _e461 = smokeStep_1;
            let _e462 = side_4;
            texel_5 = (_e460 + (_e461 * _e462));
            let _e466 = smokeStep_1[0u];
            if (_e466 == 1i) {
                let _e469 = f_8[0u];
                local_45 = _e469;
            } else {
                let _e471 = f_8[0u];
                local_45 = (1f - _e471);
            }
            let _e473 = local_45;
            let _e475 = smokeStep_1[1u];
            if (_e475 == 1i) {
                let _e478 = f_8[1u];
                local_46 = _e478;
            } else {
                let _e480 = f_8[1u];
                local_46 = (1f - _e480);
            }
            let _e482 = local_46;
            share_2 = (_e473 * _e482);
            let _e484 = share_2;
            let _e485 = texel_5;
            let _e486 = textureLoad(localLightDataTexture, _e485, 0i);
            let _e488 = smokeNear_2;
            smokeNear_2 = (_e488 + (_e486 * _e484));
            let _e490 = share_2;
            let _e491 = texel_5;
            let _e493 = textureLoad(localLightDataTexture, (_e491 + vec2<i32>(1i, 0i)), 0i);
            let _e495 = smokeFar_2;
            smokeFar_2 = (_e495 + (_e493 * _e490));
            continue;
        } else {
            break;
        }
        continuing {
            let _e497 = n_16;
            n_16 = (_e497 + 1i);
        }
    }
    let _e499 = smokeNear_2;
    param_231 = _e499;
    let _e500 = smokeFar_2;
    param_232 = _e500;
    let _e501 = at_11;
    param_233 = _e501;
    let _e502 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_231), (&param_232), (&param_233));
    return _e502;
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
    var phi_2222_: bool;
    var phi_2229_: bool;
    var phi_2236_: bool;

    phi_2222_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e378 = (*layer_4)[1u];
        phi_2222_ = (_e378 <= 0f);
    }
    let _e381 = phi_2222_;
    phi_2229_ = _e381;
    if !(_e381) {
        let _e384 = (*map)[3u];
        phi_2229_ = (_e384 <= 0f);
    }
    let _e387 = phi_2229_;
    phi_2236_ = _e387;
    if !(_e387) {
        let _e390 = (*l_5)[1u];
        phi_2236_ = (_e390 <= 0.01f);
    }
    let _e393 = phi_2236_;
    if _e393 {
        return 1f;
    }
    let _e395 = (*p_10)[1u];
    let _e397 = (*layer_4)[0u];
    let _e400 = (*layer_4)[1u];
    h_7 = max(((_e395 - _e397) / _e400), 0f);
    let _e403 = h_7;
    if (_e403 >= 1f) {
        return 1f;
    }
    let _e405 = (*p_10);
    let _e407 = (*l_5);
    let _e410 = (*layer_4)[0u];
    let _e412 = (*p_10)[1u];
    let _e415 = (*l_5)[1u];
    let _e419 = (*layer_4);
    let _e423 = (*map)[0u];
    at_12 = ((((_e405.xz + (_e407.xz * ((_e410 - _e412) / _e415))) - _e419.zw) * _e423) - vec2(0.5f));
    let _e427 = at_12;
    side_5 = abs(((_e427 / vec2(127.5f)) - vec2(1f)));
    let _e434 = side_5[0u];
    let _e436 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e434, _e436)));
    let _e441 = (*map)[2u];
    light_9 = _e441;
    let _e442 = inside_5;
    if (_e442 > 0f) {
        let _e444 = at_12;
        let _e447 = (*map)[1u];
        texel_6 = (vec2<i32>(_e444) + vec2<i32>(i32(_e447), 0i));
        let _e451 = at_12;
        f_9 = fract(_e451);
        let _e453 = texel_6;
        let _e454 = textureLoad(localLightDataTexture, _e453, 0i);
        let _e455 = texel_6;
        let _e457 = textureLoad(localLightDataTexture, (_e455 + vec2<i32>(1i, 0i)), 0i);
        let _e459 = f_9[0u];
        let _e462 = texel_6;
        let _e464 = textureLoad(localLightDataTexture, (_e462 + vec2<i32>(0i, 1i)), 0i);
        let _e465 = texel_6;
        let _e467 = textureLoad(localLightDataTexture, (_e465 + vec2<i32>(1i, 1i)), 0i);
        let _e469 = f_9[0u];
        let _e473 = f_9[1u];
        depth_1 = mix(mix(_e454, _e457, vec4(_e459)), mix(_e464, _e467, vec4(_e469)), vec4(_e473));
        let _e476 = h_7;
        part_1 = i32((4f * _e476));
        let _e479 = light_9;
        let _e480 = part_1;
        let _e482 = depth_1[_e480];
        let _e483 = part_1;
        if (_e483 < 3i) {
            let _e485 = part_1;
            let _e488 = depth_1[(_e485 + 1i)];
            local_47 = _e488;
        } else {
            local_47 = 0f;
        }
        let _e489 = local_47;
        let _e490 = h_7;
        let _e496 = inside_5;
        light_9 = mix(_e479, exp(-(mix(_e482, _e489, fract((4f * _e490))))), _e496);
    }
    let _e498 = light_9;
    let _e500 = (*map)[3u];
    return mix(1f, _e498, _e500);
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
    var phi_2925_: bool;

    let _e408 = unnamed.sun;
    param_234 = _e408.xyz;
    param_235 = vec3<f32>(0f, 0f, 0f);
    let _e410 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_234), (&param_235));
    l_6 = _e410;
    let _e411 = world;
    param_236 = _e411;
    let _e412 = l_6;
    param_237 = _e412;
    let _e414 = unnamed_1.cloudLayer;
    param_238 = _e414;
    let _e416 = unnamed_1.cloudMap;
    param_239 = _e416;
    let _e417 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_236), (&param_237), (&param_238), (&param_239));
    clouds = _e417;
    let _e418 = world;
    let _e419 = smokeBall;
    let _e423 = smokeBall[3u];
    let _e424 = l_6;
    param_240 = ((_e418 + _e419.xyz) + (_e424 * _e423));
    let _e427 = smokeSun_u0028_vf3_u003b((&param_240));
    let _e428 = clouds;
    clouds = (_e428 * _e427);
    let _e432 = unnamed.drawLayers[2u];
    if (_e432 > 0.5f) {
        let _e434 = clouds;
        return _e434;
    }
    phi_2925_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e438 = unnamed_1.cascadeView[3u];
        phi_2925_ = (_e438 < 0.5f);
    }
    let _e441 = phi_2925_;
    if _e441 {
        let _e443 = unnamed.drawLightProjection;
        let _e444 = world;
        let _e445 = surfaceNormal;
        let _e447 = (_e444 + (_e445 * 0.022f));
        shadowCoord = (_e443 * vec4<f32>(_e447.x, _e447.y, _e447.z, 1f)).xyz;
        let _e454 = shadowCoord;
        let _e458 = ((_e454.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e458.x;
        shadowCoord[1u] = _e458.y;
        let _e463 = entersSurface_u0028_();
        if _e463 {
            let _e465 = unnamed.drawLightProjection;
            let _e466 = world;
            let _e467 = shadowOffset;
            let _e468 = (_e466 + _e467);
            param_241 = (((_e465 * vec4<f32>(_e468.x, _e468.y, _e468.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e477 = visibility_u0028_vf3_u003b((&param_241));
            let _e478 = clouds;
            return (_e477 * _e478);
        }
        let _e480 = (*through);
        if (_e480 > 0f) {
            let _e482 = shadowCoord;
            let _e484 = unnamed.drawLightProjection;
            let _e485 = l_6;
            let _e486 = (*through);
            let _e487 = (_e485 * _e486);
            param_242 = (_e482 + ((_e484 * vec4<f32>(_e487.x, _e487.y, _e487.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e496 = visibility_u0028_vf3_u003b((&param_242));
            let _e497 = clouds;
            return (_e496 * _e497);
        }
        let _e499 = shadowCoord;
        param_243 = _e499;
        let _e500 = visibility_u0028_vf3_u003b((&param_243));
        let _e501 = clouds;
        return (_e500 * _e501);
    }
    let _e503 = (*n_17);
    let _e504 = l_6;
    if (dot(_e503, _e504) < 0f) {
        let _e507 = (*n_17);
        local_48 = -(_e507);
    } else {
        let _e509 = (*n_17);
        local_48 = _e509;
    }
    let _e510 = local_48;
    b_5 = _e510;
    let _e511 = entersSurface_u0028_();
    lightEnters_2 = _e511;
    let _e512 = lightEnters_2;
    if _e512 {
        let _e513 = world;
        let _e514 = shadowOffset;
        param_244 = (_e513 + _e514);
        let _e516 = l_6;
        param_245 = _e516;
        let _e517 = (*dpdx_2);
        param_246 = _e517;
        let _e518 = (*dpdy_2);
        param_247 = _e518;
        let _e519 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_244), (&param_245), (&param_246), (&param_247));
        let _e520 = clouds;
        return (_e519 * _e520);
    }
    let _e522 = (*through);
    if (_e522 > 0f) {
        let _e524 = world;
        let _e525 = l_6;
        let _e526 = (*through);
        param_248 = (_e524 + (_e525 * _e526));
        let _e529 = b_5;
        param_249 = _e529;
        let _e530 = (*dpdx_2);
        param_250 = _e530;
        let _e531 = (*dpdy_2);
        param_251 = _e531;
        let _e532 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_248), (&param_249), (&param_250), (&param_251));
        let _e533 = clouds;
        return (_e532 * _e533);
    }
    let _e535 = world;
    param_252 = _e535;
    let _e536 = b_5;
    param_253 = _e536;
    let _e537 = (*dpdx_2);
    param_254 = _e537;
    let _e538 = (*dpdy_2);
    param_255 = _e538;
    let _e539 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_252), (&param_253), (&param_254), (&param_255));
    let _e540 = clouds;
    return (_e539 * _e540);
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

    let _e384 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e384;
    let _e385 = (*p_11);
    let _e390 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e385.xz / vec2(_e390));
    let _e393 = at_13;
    let _e396 = unnamed_1.snowTracks[0i];
    inside_6 = (_e393 - _e396.xy);
    let _e399 = inside_6;
    let _e400 = side_6;
    let _e401 = inside_6;
    border = min(_e399, (vec2(_e400) - _e401));
    let _e406 = border[0u];
    let _e408 = border[1u];
    if (min(_e406, _e408) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e411 = at_13;
    center_1 = floor(_e411);
    let _e413 = at_13;
    let _e414 = center_1;
    f_10 = (_e413 - _e414);
    let _e417 = f_10[0u];
    let _e421 = f_10[0u];
    let _e425 = f_10[0u];
    let _e428 = f_10[0u];
    let _e430 = f_10[0u];
    let _e434 = f_10[0u];
    let _e437 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e417)) * (1f - _e421)), ((0.5f + _e425) - (_e428 * _e430)), ((0.5f * _e434) * _e437));
    let _e441 = f_10[1u];
    let _e445 = f_10[1u];
    let _e449 = f_10[1u];
    let _e452 = f_10[1u];
    let _e454 = f_10[1u];
    let _e458 = f_10[1u];
    let _e461 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e441)) * (1f - _e445)), ((0.5f + _e449) - (_e452 * _e454)), ((0.5f * _e458) * _e461));
    let _e465 = f_10[0u];
    let _e468 = f_10[0u];
    let _e472 = f_10[0u];
    dx = vec3<f32>((_e465 - 1f), (1f - (2f * _e468)), _e472);
    let _e475 = f_10[1u];
    let _e478 = f_10[1u];
    let _e482 = f_10[1u];
    dz = vec3<f32>((_e475 - 1f), (1f - (2f * _e478)), _e482);
    let _e484 = center_1;
    first_3 = (vec2<i32>(_e484) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e488 = z_4;
        if (_e488 < 3i) {
            x_3 = 0i;
            loop {
                let _e490 = x_3;
                if (_e490 < 3i) {
                    let _e492 = first_3;
                    let _e493 = x_3;
                    let _e494 = z_4;
                    let _e497 = side_6;
                    texel_7 = ((_e492 + vec2<i32>(_e493, _e494)) & vec2((i32(_e497) - 1i)));
                    let _e505 = unnamed_1.snowTracks[1i][1u];
                    let _e508 = texel_7[0u];
                    let _e513 = texel_7[1u];
                    let _e515 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e505) + (_e508 >> u32(1i))), _e513), 0i);
                    pair = _e515;
                    let _e517 = texel_7[0u];
                    if ((_e517 & 1i) == 0i) {
                        let _e520 = pair;
                        local_50 = _e520.xy;
                    } else {
                        let _e522 = pair;
                        local_50 = _e522.zw;
                    }
                    let _e524 = local_50;
                    level_4 = _e524;
                    let _e526 = level_4[1u];
                    let _e528 = (*p_11)[1u];
                    if (abs((_e526 - _e528)) > 0.6f) {
                        continue;
                    }
                    let _e533 = level_4[0u];
                    let _e537 = unnamed_1.snowTracks[1i][0u];
                    let _e540 = x_3;
                    let _e542 = dx[_e540];
                    let _e543 = z_4;
                    let _e545 = wz[_e543];
                    let _e547 = x_3;
                    let _e549 = wx[_e547];
                    let _e550 = z_4;
                    let _e552 = dz[_e550];
                    let _e554 = x_3;
                    let _e556 = wx[_e554];
                    let _e557 = z_4;
                    let _e559 = wz[_e557];
                    let _e563 = track;
                    track = (_e563 + (vec3<f32>((_e542 * _e545), (_e549 * _e552), (_e556 * _e559)) * max((_e533 - _e537), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e565 = x_3;
                    x_3 = (_e565 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e567 = z_4;
            z_4 = (_e567 + 1i);
        }
    }
    let _e572 = unnamed_1.snowTracks[0i][2u];
    let _e573 = track;
    let _e576 = (_e573.xy / vec2(_e572));
    track[0u] = _e576.x;
    track[1u] = _e576.y;
    let _e581 = track;
    let _e582 = side_6;
    let _e585 = border[0u];
    let _e587 = border[1u];
    return (_e581 * smoothstep(2f, (0.1f * _e582), min(_e585, _e587)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e364 = (*p_12);
    a_7 = fract((_e364.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e368 = a_7;
    let _e369 = a_7;
    let _e374 = a_7;
    a_7 = (_e374 + vec3(dot(_e368, (_e369.yzx + vec3(33.33f)))));
    let _e378 = a_7[0u];
    let _e380 = a_7[1u];
    let _e383 = a_7[2u];
    return fract(((_e378 + _e380) * _e383));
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
        let _e378 = layer_5;
        if (_e378 < 2i) {
            let _e380 = (*xz);
            let _e382 = layer_5;
            let _e385 = layer_5;
            p_13 = ((_e380 * 3.1f) + vec2<f32>((f32(_e382) * 17.3f), (f32(_e385) * 7.9f)));
            let _e390 = p_13;
            cell_3 = floor(_e390);
            let _e392 = cell_3;
            let _e393 = layer_5;
            param_266 = (_e392 + vec2((f32(_e393) * 31f)));
            let _e398 = hash21_u0028_vf2_u003b((&param_266));
            seed = _e398;
            let _e399 = cell_3;
            let _e402 = seed;
            let _e403 = cell_3;
            param_267 = (_e403 + vec2(5.7f));
            let _e406 = hash21_u0028_vf2_u003b((&param_267));
            center_2 = ((_e399 + vec2(0.25f)) + (vec2<f32>(_e402, _e406) * 0.5f));
            let _e410 = (*time);
            let _e412 = seed;
            age = fract(((_e410 * 1.1f) + (_e412 * 7.3f)));
            let _e416 = p_13;
            let _e417 = center_2;
            d_24 = (_e416 - _e417);
            let _e419 = d_24;
            r_4 = length(_e419);
            let _e421 = r_4;
            let _e422 = age;
            ring = (_e421 - (_e422 * 0.45f));
            let _e425 = ring;
            let _e428 = ring;
            let _e430 = ring;
            let _e435 = age;
            wave = ((sin((_e425 * 42f)) * exp(((-(_e428) * _e430) * 160f))) * (1f - _e435));
            let _e438 = r_4;
            if (_e438 > 0.0001f) {
                let _e440 = d_24;
                let _e441 = r_4;
                let _e444 = wave;
                local_51 = ((_e440 / vec2(_e441)) * _e444);
            } else {
                local_51 = vec2<f32>(0f, 0f);
            }
            let _e446 = local_51;
            let _e447 = slope_2;
            slope_2 = (_e447 + _e446);
            continue;
        } else {
            break;
        }
        continuing {
            let _e449 = layer_5;
            layer_5 = (_e449 + 1i);
        }
    }
    let _e451 = slope_2;
    return (_e451 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_268: vec2<f32>;
    var param_269: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<f32>;

    let _e369 = (*p_14);
    q_15 = floor(_e369);
    let _e371 = (*p_14);
    f_11 = fract(_e371);
    let _e373 = f_11;
    let _e374 = f_11;
    let _e376 = f_11;
    f_11 = ((_e373 * _e374) * (vec2(3f) - (_e376 * 2f)));
    let _e381 = q_15;
    param_268 = _e381;
    let _e382 = hash21_u0028_vf2_u003b((&param_268));
    let _e383 = q_15;
    param_269 = (_e383 + vec2<f32>(1f, 0f));
    let _e385 = hash21_u0028_vf2_u003b((&param_269));
    let _e387 = f_11[0u];
    let _e389 = q_15;
    param_270 = (_e389 + vec2<f32>(0f, 1f));
    let _e391 = hash21_u0028_vf2_u003b((&param_270));
    let _e392 = q_15;
    param_271 = (_e392 + vec2<f32>(1f, 1f));
    let _e394 = hash21_u0028_vf2_u003b((&param_271));
    let _e396 = f_11[0u];
    let _e399 = f_11[1u];
    return mix(mix(_e382, _e385, _e387), mix(_e391, _e394, _e396), _e399);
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
    var phi_3787_: bool;

    let _e401 = world;
    param_272 = _e401;
    let _e402 = shelterCover_u0028_vf3_u003b((&param_272));
    boxes = _e402;
    let _e403 = boxes;
    cover_2 = _e403;
    let _e407 = unnamed_1.weatherData[0i][0u];
    let _e411 = unnamed_1.weatherData[1i][0u];
    let _e416 = unnamed_1.weatherData[0i][1u];
    let _e421 = unnamed_1.weatherData[20i][3u];
    if ((((_e407 + _e411) + _e416) + _e421) > 0f) {
        let _e424 = boxes;
        let _e425 = world;
        param_273 = _e425;
        let _e426 = (*geometric);
        param_274 = _e426;
        param_275 = 0i;
        let _e427 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_273), (&param_274), (&param_275));
        cover_2 = max(_e424, _e427);
    }
    let _e432 = unnamed_1.weatherData[0i][0u];
    let _e436 = unnamed_1.weatherData[1i][0u];
    let _e437 = cover_2;
    wet = (mix(_e432, _e436, _e437) * 1f);
    let _e441 = (*geometric)[1u];
    up = clamp(_e441, 0f, 1f);
    let _e443 = up;
    level_5 = smoothstep(0.1f, 0.7f, _e443);
    let _e445 = keptSnow;
    let _e446 = level_5;
    level_5 = (_e446 * _e445);
    snow = 0f;
    let _e448 = level_5;
    let _e449 = (_e448 > 0f);
    phi_3787_ = _e449;
    if _e449 {
        let _e453 = unnamed_1.weatherData[0i][2u];
        let _e457 = unnamed_1.weatherData[1i][1u];
        phi_3787_ = ((_e453 + _e457) > 0f);
    }
    let _e461 = phi_3787_;
    if _e461 {
        let _e465 = unnamed_1.weatherData[0i][2u];
        let _e469 = unnamed_1.weatherData[1i][1u];
        let _e470 = boxes;
        let _e471 = world;
        param_276 = _e471;
        let _e472 = (*geometric);
        param_277 = _e472;
        param_278 = 1i;
        let _e473 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_276), (&param_277), (&param_278));
        snow = mix(_e465, _e469, max(_e470, _e473));
    }
    if false {
        let _e479 = unnamed_1.weatherData[0i][1u];
        let _e480 = cover_2;
        local_52 = (_e479 * (1f - _e480));
    } else {
        local_52 = 0f;
    }
    let _e483 = local_52;
    puddles = _e483;
    let _e487 = unnamed_1.weatherData[20i][3u];
    let _e488 = cover_2;
    rings = (_e487 * (1f - _e488));
    let _e491 = wet;
    let _e492 = snow;
    let _e494 = puddles;
    if (max(max(_e491, _e492), _e494) <= 0f) {
        return;
    }
    let _e497 = world;
    let _e502 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e497.xz / vec2(max(_e502, 0.001f)));
    let _e506 = xz_1;
    param_279 = _e506;
    let _e507 = noise2_u0028_vf2_u003b((&param_279));
    let _e509 = xz_1;
    param_280 = ((_e509 * 2.7f) + vec2(3.1f));
    let _e513 = noise2_u0028_vf2_u003b((&param_280));
    let _e516 = xz_1;
    param_281 = ((_e516 * 7.3f) + vec2(1.7f));
    let _e520 = noise2_u0028_vf2_u003b((&param_281));
    pattern = (((0.62f * _e507) + (0.26f * _e513)) + (0.12f * _e520));
    let _e523 = wet;
    if (_e523 > 0f) {
        let _e525 = wet;
        let _e526 = up;
        let _e530 = pattern;
        w_2 = ((_e525 * (0.45f + (0.55f * _e526))) * (0.85f + (0.3f * _e530)));
        let _e534 = w_2;
        w_2 = clamp(_e534, 0f, 1f);
        let _e536 = w_2;
        let _e538 = (*metallic_4);
        let _e542 = (*base_7);
        (*base_7) = (_e542 * (1f - ((0.5f * _e536) * (1f - _e538))));
        let _e544 = (*roughness_9);
        let _e545 = (*roughness_9);
        let _e547 = w_2;
        (*roughness_9) = mix(_e544, min(_e545, 0.12f), _e547);
    }
    let _e549 = puddles;
    let _e551 = up;
    if ((_e549 > 0f) && (_e551 > 0.9f)) {
        let _e554 = puddles;
        let _e557 = puddles;
        let _e560 = pattern;
        let _e563 = up;
        water = ((smoothstep(((1f - _e554) - 0.04f), ((1f - _e557) + 0.04f), (1f - _e560)) * smoothstep(0.9f, 0.97f, _e563)) * 0f);
        let _e567 = water;
        let _e569 = (*metallic_4);
        let _e573 = (*base_7);
        (*base_7) = (_e573 * (1f - ((0.35f * _e567) * (1f - _e569))));
        let _e575 = (*metallic_4);
        let _e576 = water;
        (*metallic_4) = mix(_e575, 0f, _e576);
        let _e578 = (*roughness_9);
        let _e579 = water;
        (*roughness_9) = mix(_e578, 0.02f, _e579);
        let _e581 = (*ao_2);
        let _e582 = water;
        (*ao_2) = mix(_e581, 1f, _e582);
        let _e584 = rings;
        if (_e584 > 0f) {
            let _e586 = rings;
            let _e587 = world;
            param_282 = _e587.xz;
            let _e591 = unnamed.camera[3u];
            param_283 = _e591;
            let _e592 = ripples_u0028_vf2_u003b_f1_u003b((&param_282), (&param_283));
            local_53 = (_e592 * _e586);
        } else {
            local_53 = vec2<f32>(0f, 0f);
        }
        let _e594 = local_53;
        slope_3 = _e594;
        let _e595 = (*n_18);
        let _e597 = slope_3[0u];
        let _e600 = slope_3[1u];
        let _e604 = water;
        (*n_18) = normalize(mix(_e595, normalize(vec3<f32>(-(_e597), 1f, -(_e600))), vec3(_e604)));
    }
    let _e608 = snow;
    if (_e608 > 0f) {
        let _e613 = unnamed_1.snowTracks[1i][3u];
        if (_e613 > 0.5f) {
            let _e615 = world;
            param_284 = _e615;
            let _e616 = snowTrack_u0028_vf3_u003b((&param_284));
            local_54 = _e616;
        } else {
            local_54 = vec3<f32>(0f, 0f, 0f);
        }
        let _e617 = local_54;
        track_1 = _e617;
        let _e618 = snow;
        let _e622 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e618 * _e622);
        let _e625 = track_1[2u];
        let _e628 = snow;
        snow = (_e628 * (1f - smoothstep(0.75f, 1f, _e625)));
        let _e630 = level_5;
        let _e631 = snow;
        let _e634 = snow;
        let _e637 = pattern;
        let _e640 = world;
        param_285 = (_e640.xz * 9.1f);
        let _e643 = noise2_u0028_vf2_u003b((&param_285));
        let _e648 = keptSnow;
        lying = ((_e630 * smoothstep(((1f - _e631) - 0.1f), ((1f - _e634) + 0.1f), ((1f - (0.5f * _e637)) - (0.5f * _e643)))) * _e648);
        let _e650 = lying;
        snowCover = _e650;
        let _e651 = (*base_7);
        let _e653 = track_1[2u];
        let _e657 = lying;
        (*base_7) = mix(_e651, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e653))), vec3(_e657));
        let _e660 = (*metallic_4);
        let _e661 = lying;
        (*metallic_4) = mix(_e660, 0f, _e661);
        let _e663 = (*roughness_9);
        let _e664 = lying;
        (*roughness_9) = mix(_e663, 0.7f, _e664);
        let _e666 = (*ao_2);
        let _e667 = lying;
        let _e670 = track_1[2u];
        let _e672 = level_5;
        (*ao_2) = (mix(_e666, 1f, _e667) * (1f - ((0.45f * _e670) * _e672)));
        let _e676 = (*n_18);
        let _e677 = (*geometric);
        let _e678 = lying;
        let _e681 = level_5;
        let _e682 = thickness_1;
        let _e685 = track_1[0u];
        let _e687 = track_1[1u];
        (*n_18) = normalize((mix(_e676, _e677, vec3(_e678)) + (vec3<f32>(_e685, 0f, _e687) * (_e681 * _e682))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;

    let _e369 = coord;
    let _e370 = dpdx(_e369);
    uvX = _e370;
    let _e371 = coord;
    let _e372 = dpdy(_e371);
    uvY = _e372;
    let _e374 = uvX[0u];
    let _e376 = uvY[1u];
    let _e379 = uvX[1u];
    let _e381 = uvY[0u];
    det_1 = ((_e374 * _e376) - (_e379 * _e381));
    let _e384 = (*dpdy_3);
    let _e386 = uvX[0u];
    let _e388 = (*dpdx_3);
    let _e390 = uvY[0u];
    let _e393 = det_1;
    param_286 = (((_e384 * _e386) - (_e388 * _e390)) * select(1f, -1f, (_e393 < 0f)));
    param_287 = vec3<f32>(0f, 1f, 0f);
    let _e397 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_286), (&param_287));
    return _e397;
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

    let _e377 = world;
    let _e378 = dpdx(_e377);
    dx_1 = _e378;
    let _e379 = world;
    let _e380 = dpdy(_e379);
    dy = _e380;
    let _e381 = coord;
    let _e382 = dpdx(_e381);
    uvX_1 = _e382;
    let _e383 = coord;
    let _e384 = dpdy(_e383);
    uvY_1 = _e384;
    let _e386 = uvX_1[0u];
    let _e388 = uvY_1[1u];
    let _e391 = uvX_1[1u];
    let _e393 = uvY_1[0u];
    det_2 = ((_e386 * _e388) - (_e391 * _e393));
    let _e396 = det_2;
    let _e397 = det_2;
    let _e399 = uvX_1;
    let _e400 = uvX_1;
    let _e403 = uvY_1;
    let _e404 = uvY_1;
    if ((_e396 * _e397) <= ((0.0000000001f * dot(_e399, _e400)) * dot(_e403, _e404))) {
        let _e408 = (*n_19);
        return _e408;
    }
    let _e409 = dx_1;
    let _e411 = uvY_1[1u];
    let _e413 = dy;
    let _e415 = uvX_1[1u];
    let _e418 = det_2;
    du = (((_e409 * _e411) - (_e413 * _e415)) * sign(_e418));
    let _e421 = dy;
    let _e423 = uvX_1[0u];
    let _e425 = dx_1;
    let _e427 = uvY_1[0u];
    let _e430 = det_2;
    dv = (((_e421 * _e423) - (_e425 * _e427)) * sign(_e430));
    let _e433 = du;
    let _e434 = (*n_19);
    let _e435 = (*n_19);
    let _e436 = du;
    tangent = (_e433 - (_e434 * dot(_e435, _e436)));
    let _e440 = tangent;
    let _e441 = tangent;
    let _e443 = du;
    let _e444 = du;
    if (dot(_e440, _e441) <= (0.0000000001f * dot(_e443, _e444))) {
        let _e448 = (*n_19);
        return _e448;
    }
    let _e449 = tangent;
    tangent = normalize(_e449);
    let _e451 = (*n_19);
    let _e452 = tangent;
    bitangent = cross(_e451, _e452);
    let _e454 = bitangent;
    let _e455 = dv;
    handedness = dot(_e454, _e455);
    let _e457 = handedness;
    let _e458 = handedness;
    let _e460 = dv;
    let _e461 = dv;
    if ((_e457 * _e458) <= (0.0000000001f * dot(_e460, _e461))) {
        let _e465 = (*n_19);
        return _e465;
    }
    let _e466 = (*sampleRGB);
    local_55 = ((_e466 * 2f) - vec3(1f));
    let _e472 = unnamed.emissionNormal[3u];
    let _e473 = local_55;
    let _e475 = (_e473.xy * _e472);
    local_55[0u] = _e475.x;
    local_55[1u] = _e475.y;
    let _e480 = tangent;
    let _e482 = local_55[0u];
    let _e484 = bitangent;
    let _e485 = handedness;
    let _e489 = local_55[1u];
    let _e492 = (*n_19);
    let _e494 = local_55[2u];
    param_288 = (((_e480 * _e482) + ((_e484 * sign(_e485)) * _e489)) + (_e492 * _e494));
    let _e497 = (*n_19);
    param_289 = _e497;
    let _e498 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
    return _e498;
}

fn cardDepth_u0028_() -> f32 {
    var local_56: f32;

    let _e364 = cardEye_1[3u];
    if (_e364 > 8f) {
        let _e367 = gl_FragCoord_1[2u];
        local_56 = _e367;
    } else {
        let _e369 = cardEye_1[3u];
        let _e371 = cardPlace_1[3u];
        let _e373 = gl_FragCoord_1[3u];
        local_56 = (_e369 + (_e371 * _e373));
    }
    let _e376 = local_56;
    return _e376;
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
    var local_57: vec3<f32>;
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
    var local_58: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var local_59: f32;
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
    var local_60: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_351: i32;
    var entry: vec2<f32>;
    var local_61: vec2<f32>;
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
    var local_62: f32;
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
    var local_63: f32;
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
    var phi_9209_: bool;
    var phi_9265_: bool;
    var phi_9420_: bool;
    var phi_9428_: bool;
    var phi_9440_: bool;
    var phi_9455_: bool;
    var phi_9942_: bool;

    let _e601 = unnamed.baseFactor;
    let _e602 = albedo;
    base_8 = (_e601 * _e602);
    let _e605 = unnamed.emissionNormal;
    emission = _e605.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e607 = surfaceNormal;
    param_290 = _e607;
    param_291 = vec3<f32>(0f, 1f, 0f);
    let _e608 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
    n_20 = _e608;
    let _e609 = cardWorld_1;
    let _e610 = dpdx(_e609);
    dpdx_4 = _e610;
    let _e611 = cardWorld_1;
    let _e612 = dpdy(_e611);
    dpdy_4 = _e612;
    let _e613 = cardDepth_u0028_();
    let _e614 = dpdx(_e613);
    let _e615 = cardDepth_u0028_();
    let _e616 = dpdy(_e615);
    depthSlope_1 = vec2<f32>(_e614, _e616);
    let _e619 = metalRoughOcclusion[3u];
    if (_e619 > 0.5f) {
        let _e621 = mapRegion;
        tile_3 = (_e621.zw * 0.5f);
        let _e624 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e624)));
        let _e629 = mapRegion;
        let _e631 = coord;
        let _e632 = tile_3;
        let _e634 = edge_5;
        let _e635 = edge_5;
        let _e636 = tile_3;
        let _e637 = edge_5;
        uv_9 = (_e629.xy + clamp((_e631 * _e632), _e634, max(_e635, (_e636 - _e637))));
        let _e642 = uv_9;
        let _e643 = textureSample(atlasTexture, atlasSampler, _e642);
        colorMap = _e643;
        let _e644 = colorMap;
        param_292 = _e644.xyz;
        let _e646 = srgbToLinear_u0028_vf3_u003b((&param_292));
        let _e648 = colorMap[3u];
        let _e653 = base_8;
        base_8 = (_e653 * vec4<f32>(_e646.x, _e646.y, _e646.z, _e648));
        let _e655 = uv_9;
        let _e657 = tile_3[0u];
        let _e660 = textureSample(atlasTexture, atlasSampler, (_e655 + vec2<f32>(_e657, 0f)));
        let _e661 = n_20;
        param_293 = _e661;
        param_294 = _e660.xyz;
        let _e663 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
        n_20 = _e663;
        let _e664 = uv_9;
        let _e666 = tile_3[1u];
        let _e669 = textureSample(atlasTexture, atlasSampler, (_e664 + vec2<f32>(0f, _e666)));
        orm = _e669.xyz;
        let _e671 = uv_9;
        let _e672 = tile_3;
        let _e674 = textureSample(atlasTexture, atlasSampler, (_e671 + _e672));
        param_295 = _e674.xyz;
        let _e676 = srgbToLinear_u0028_vf3_u003b((&param_295));
        let _e677 = emission;
        emission = (_e677 * _e676);
    }
    let _e679 = bakedMaterial;
    orm = _e679.xyz;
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
            let _e690 = surfaceNormal;
            param_296 = _e690;
            param_297 = vec3<f32>(0f, 1f, 0f);
            let _e691 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_296), (&param_297));
            local_57 = _e691;
        } else {
            let _e692 = dpdx_4;
            param_298 = _e692;
            let _e693 = dpdy_4;
            param_299 = _e693;
            let _e694 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
            local_57 = _e694;
        }
        let _e695 = local_57;
        strand = _e695;
    }
    let _e697 = unnamed.drawScatter;
    scatter_2 = _e697.xyz;
    let _e700 = metalRoughOcclusion[0u];
    let _e702 = orm[2u];
    metallic_5 = clamp((_e700 * _e702), 0f, 1f);
    let _e706 = metalRoughOcclusion[1u];
    let _e708 = orm[1u];
    roughness_10 = clamp((_e706 * _e708), 0.045f, 1f);
    let _e712 = orm[0u];
    let _e714 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e712, _e714);
    let _e717 = unnamed.drawThin;
    thin = _e717.xyz;
    let _e720 = bakedMaterial[3u];
    let _e721 = thin;
    thin = (_e721 * _e720);
    let _e726 = unnamed_1.weatherData[1i][3u];
    let _e727 = (_e726 > 0f);
    phi_9209_ = _e727;
    if !(_e727) {
        let _e731 = unnamed_1.weatherData[0i];
        let _e734 = unnamed_1.weatherData[0i];
        let _e739 = unnamed_1.weatherData[1i][0u];
        let _e744 = unnamed_1.weatherData[1i][1u];
        phi_9209_ = (((dot(_e731, _e734) + _e739) + _e744) > 0f);
    }
    let _e748 = phi_9209_;
    weather = _e748;
    if NO_WEATHER {
        weather = false;
    }
    let _e749 = weather;
    if _e749 {
        let _e750 = base_8;
        b_6 = _e750.xyz;
        let _e752 = surfaceNormal;
        param_300 = _e752;
        param_301 = vec3<f32>(0f, 1f, 0f);
        let _e753 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
        let _e754 = b_6;
        param_302 = _e754;
        let _e755 = metallic_5;
        param_303 = _e755;
        let _e756 = roughness_10;
        param_304 = _e756;
        let _e757 = ao_3;
        param_305 = _e757;
        let _e758 = n_20;
        param_306 = _e758;
        param_307 = _e753;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307));
        let _e759 = param_302;
        b_6 = _e759;
        let _e760 = param_303;
        metallic_5 = _e760;
        let _e761 = param_304;
        roughness_10 = _e761;
        let _e762 = param_305;
        ao_3 = _e762;
        let _e763 = param_306;
        n_20 = _e763;
        let _e764 = b_6;
        base_8[0u] = _e764.x;
        base_8[1u] = _e764.y;
        base_8[2u] = _e764.z;
    }
    let _e771 = base_8;
    shadedBase = _e771.xyz;
    let _e773 = metallic_5;
    let _e775 = snowCover;
    let _e778 = scatter_2;
    scatter_2 = (_e778 * ((1f - _e773) * (1f - _e775)));
    let _e782 = unnamed.drawScatter[3u];
    let _e783 = (_e782 > 0f);
    phi_9265_ = _e783;
    if _e783 {
        let _e784 = scatter_2;
        phi_9265_ = any((_e784 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e788 = phi_9265_;
    isSoft = _e788;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e789 = surfaceNormal;
    param_308 = _e789;
    let _e790 = n_20;
    param_309 = _e790;
    let _e791 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
    smoothNormal_1 = _e791;
    let _e792 = snowCover;
    if (_e792 > 0.5f) {
        isStrand = false;
    }
    let _e794 = isSoft;
    if _e794 {
        let _e797 = unnamed.drawScatter[3u];
        lightDepth = _e797;
        let _e798 = smoothNormal_1;
        let _e801 = unnamed.drawScatter[3u];
        shadowOffset = (_e798 * _e801);
        let _e804 = unnamed.sun;
        param_310 = _e804.xyz;
        param_311 = vec3<f32>(0f, 0f, 0f);
        let _e806 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_310), (&param_311));
        toSun = _e806;
        let _e807 = smoothNormal_1;
        let _e808 = toSun;
        slant_2 = dot(_e807, _e808);
        let _e810 = slant_2;
        let _e811 = slant_2;
        let _e812 = slant_2;
        lean = (_e810 / ((_e811 * _e812) + 0.03f));
        let _e816 = toSun;
        let _e817 = dpdx_4;
        let _e818 = toSun;
        let _e821 = dpdx_4;
        dpdx_4 = (_e821 - (_e816 * dot(_e817, _e818)));
        let _e823 = toSun;
        let _e824 = dpdy_4;
        let _e825 = toSun;
        let _e828 = dpdy_4;
        dpdy_4 = (_e828 - (_e823 * dot(_e824, _e825)));
        let _e830 = toSun;
        let _e831 = dpdx_4;
        let _e832 = smoothNormal_1;
        let _e835 = lean;
        let _e837 = dpdx_4;
        dpdx_4 = (_e837 - ((_e830 * dot(_e831, _e832)) * _e835));
        let _e839 = toSun;
        let _e840 = dpdy_4;
        let _e841 = smoothNormal_1;
        let _e844 = lean;
        let _e846 = dpdy_4;
        dpdy_4 = (_e846 - ((_e839 * dot(_e840, _e841)) * _e844));
    }
    let _e848 = isStrand;
    if _e848 {
        isSoft = false;
        let _e851 = unnamed.drawFiber[2u];
        lightDepth = _e851;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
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
    let _e876 = world;
    param_312 = (_e874.xyz - _e876);
    let _e878 = n_20;
    param_313 = _e878;
    let _e879 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_312), (&param_313));
    v_12 = _e879;
    let _e881 = unnamed.sun;
    param_314 = _e881.xyz;
    param_315 = vec3<f32>(0f, 0f, 0f);
    let _e883 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
    l_7 = _e883;
    let _e884 = isStrand;
    if _e884 {
        let _e887 = unnamed.drawFiber[3u];
        if (_e887 > 1.5f) {
            let _e889 = strand;
            let _e890 = v_12;
            param_316 = (_e889 + (_e890 * 0.5f));
            let _e893 = strand;
            param_317 = _e893;
            let _e894 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
            local_58 = _e894;
        } else {
            let _e895 = v_12;
            let _e896 = strand;
            let _e897 = v_12;
            let _e898 = strand;
            param_318 = (_e895 - (_e896 * dot(_e897, _e898)));
            let _e902 = n_20;
            param_319 = _e902;
            let _e903 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
            local_58 = _e903;
        }
        let _e904 = local_58;
        n_20 = _e904;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9420_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e908 = unnamed_1.cascadeView[3u];
        phi_9420_ = (_e908 < 0.5f);
    }
    let _e911 = phi_9420_;
    phi_9428_ = _e911;
    if !(_e911) {
        let _e913 = n_20;
        let _e914 = l_7;
        phi_9428_ = (dot(_e913, _e914) > 0f);
    }
    let _e918 = phi_9428_;
    let _e919 = translucent;
    let _e921 = isSoft;
    let _e923 = isStrand;
    let _e924 = (((_e918 || _e919) || _e921) || _e923);
    phi_9440_ = _e924;
    if !(_e924) {
        let _e926 = debugView_u0028_();
        phi_9440_ = (_e926 == 9i);
    }
    let _e929 = phi_9440_;
    if _e929 {
        let _e930 = surfaceNormal;
        param_320 = _e930;
        let _e931 = n_20;
        param_321 = _e931;
        let _e932 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
        let _e933 = translucent;
        phi_9455_ = _e933;
        if _e933 {
            let _e934 = n_20;
            let _e935 = l_7;
            phi_9455_ = (dot(_e934, _e935) < 0f);
        }
        let _e939 = phi_9455_;
        if _e939 {
            let _e942 = unnamed.drawThin[3u];
            local_59 = _e942;
        } else {
            local_59 = 0f;
        }
        param_322 = _e932;
        let _e943 = dpdx_4;
        param_323 = _e943;
        let _e944 = dpdy_4;
        param_324 = _e944;
        let _e945 = depthSlope_1;
        param_325 = _e945;
        let _e946 = local_59;
        param_326 = _e946;
        let _e947 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326));
        shadow_3 = _e947;
        let _e948 = shadow_3;
        if (_e948 > 0f) {
            let _e950 = isStrand;
            if _e950 {
                let _e951 = shadedBase;
                param_327 = _e951;
                let _e952 = roughness_10;
                param_328 = _e952;
                param_329 = 1f;
                let _e953 = strand;
                param_330 = _e953;
                let _e954 = v_12;
                param_331 = _e954;
                let _e955 = l_7;
                param_332 = _e955;
                let _e956 = shadow_3;
                param_333 = _e956;
                let _e957 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                direct_1 = _e957;
            } else {
                let _e958 = isSoft;
                if _e958 {
                    let _e959 = shadedBase;
                    param_334 = _e959;
                    let _e960 = roughness_10;
                    param_335 = _e960;
                    param_336 = 1f;
                    let _e961 = scatter_2;
                    param_337 = _e961;
                    let _e962 = n_20;
                    param_338 = _e962;
                    let _e963 = smoothNormal_1;
                    param_339 = _e963;
                    let _e964 = v_12;
                    param_340 = _e964;
                    let _e965 = l_7;
                    param_341 = _e965;
                    let _e966 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
                    let _e967 = shadow_3;
                    param_342 = _e967;
                    let _e968 = scatter_2;
                    param_343 = _e968;
                    let _e969 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_342), (&param_343));
                    let _e970 = shadow_3;
                    direct_1 = (_e966 * (_e969 / vec3(_e970)));
                } else {
                    let _e974 = shadedBase;
                    param_344 = _e974;
                    let _e975 = metallic_5;
                    param_345 = _e975;
                    let _e976 = roughness_10;
                    param_346 = _e976;
                    param_347 = 1f;
                    let _e977 = n_20;
                    param_348 = _e977;
                    let _e978 = v_12;
                    param_349 = _e978;
                    let _e979 = l_7;
                    param_350 = _e979;
                    let _e980 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
                    direct_1 = _e980;
                }
            }
            let _e981 = translucent;
            if _e981 {
                let _e982 = farBase;
                let _e983 = n_20;
                let _e984 = l_7;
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
    count_6 = 0i;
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
        ndc_5 = (_e1012.xy / vec2(_e1015));
        let _e1018 = ndc_5;
        let _e1022 = grid_3;
        let _e1026 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1018 * 0.5f) + vec2(0.5f)) * _e1022.xy)), vec2<f32>(0f, 0f), (_e1026.xy - vec2(1f))));
        let _e1032 = world;
        let _e1034 = unnamed.camera;
        range_3 = length((_e1032 - _e1034.xyz));
        let _e1038 = range_3;
        let _e1040 = slices[0u];
        if (_e1038 <= _e1040) {
            local_60 = 0i;
        } else {
            let _e1042 = range_3;
            let _e1044 = slices[0u];
            let _e1048 = slices[1u];
            local_60 = i32(floor((log((_e1042 / _e1044)) * _e1048)));
        }
        let _e1052 = local_60;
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
            param_351 = (i32(_e1074) + (_e1076 / 2i));
            let _e1079 = lightTexel_u0028_i1_u003b((&param_351));
            ranges = _e1079;
            let _e1080 = cluster;
            if ((_e1080 & 1i) == 0i) {
                let _e1083 = ranges;
                local_61 = _e1083.xy;
            } else {
                let _e1085 = ranges;
                local_61 = _e1085.zw;
            }
            let _e1087 = local_61;
            entry = _e1087;
            let _e1089 = entry[0u];
            first_4 = i32(_e1089);
            let _e1092 = entry[1u];
            count_6 = i32(_e1092);
        }
    }
    k_5 = 0i;
    loop {
        let _e1094 = k_5;
        let _e1095 = count_6;
        if (_e1094 < _e1095) {
            let _e1097 = first_4;
            let _e1098 = k_5;
            item = (_e1097 + _e1098);
            let _e1103 = unnamed_1.localLights[2i][2u];
            let _e1105 = item;
            param_352 = (i32(_e1103) + (_e1105 / 4i));
            let _e1108 = lightTexel_u0028_i1_u003b((&param_352));
            let _e1109 = item;
            let _e1110 = (_e1109 & 3i);
            i_10 = i32(select(select(select(_e1108[0i], _e1108[1i], (1i == _e1110)), _e1108[2i], (2i == _e1110)), _e1108[3i], (3i == _e1110)));
            let _e1126 = i_10;
            offset_13 = (4i * _e1126);
            let _e1128 = offset_13;
            param_353 = _e1128;
            let _e1129 = lightTexel_u0028_i1_u003b((&param_353));
            source = _e1129;
            let _e1130 = offset_13;
            param_354 = (_e1130 + 1i);
            let _e1132 = lightTexel_u0028_i1_u003b((&param_354));
            intensity_1 = _e1132;
            let _e1133 = intensity_1;
            if !(any((_e1133.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1138 = source;
            let _e1140 = world;
            delta = (_e1138.xyz - _e1140);
            let _e1142 = delta;
            let _e1143 = delta;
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
            let _e1156 = delta;
            let _e1157 = d2_;
            toward = (_e1156 * inverseSqrt(_e1157));
            let _e1161 = intensity_1[3u];
            spot_3 = (_e1161 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1164 = intensity_1[3u];
            if (abs((_e1164 - 0.5f)) > 1f) {
                let _e1171 = unnamed_1.localLights[1i][3u];
                let _e1173 = i_10;
                let _e1177 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1171) + (3i * (_e1173 - i32(_e1177))));
                let _e1182 = moreAt;
                param_355 = _e1182;
                let _e1183 = lightTexel_u0028_i1_u003b((&param_355));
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
                    spot_3 = false;
                    let _e1197 = moreAt;
                    param_356 = (_e1197 + 1i);
                    let _e1199 = lightTexel_u0028_i1_u003b((&param_356));
                    areaSide_2 = _e1199;
                    let _e1200 = moreAt;
                    param_357 = (_e1200 + 2i);
                    let _e1202 = lightTexel_u0028_i1_u003b((&param_357));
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
            let _e1242 = offset_13;
            param_358 = (_e1242 + 2i);
            let _e1244 = lightTexel_u0028_i1_u003b((&param_358));
            cone = _e1244;
            let _e1245 = offset_13;
            param_359 = (_e1245 + 3i);
            let _e1247 = lightTexel_u0028_i1_u003b((&param_359));
            settings_1 = _e1247;
            shadowSpread_1 = 1f;
            let _e1248 = spot_3;
            if _e1248 {
                let _e1249 = cone;
                let _e1251 = toward;
                angle_1 = dot(_e1249.xyz, -(_e1251));
                let _e1254 = angle_1;
                let _e1256 = cone[3u];
                if (_e1254 <= _e1256) {
                    continue;
                }
                let _e1259 = settings_1[0u];
                let _e1261 = cone[3u];
                if (_e1259 > _e1261) {
                    let _e1264 = cone[3u];
                    let _e1266 = settings_1[0u];
                    let _e1267 = angle_1;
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
                    let _e1286 = angle_1;
                    shadowSpread_1 = max(1f, (_e1285 * _e1286));
                }
            }
            seen_1 = 1f;
            let _e1290 = settings_1[1u];
            if (_e1290 > 0.5f) {
                let _e1292 = d2_;
                let _e1295 = settings_1[1u];
                param_360 = _e1295;
                let _e1296 = spot_3;
                param_361 = _e1296;
                let _e1297 = source;
                param_362 = _e1297.xyz;
                let _e1299 = toward;
                param_363 = _e1299;
                param_364 = sqrt(_e1292);
                let _e1300 = shadowSpread_1;
                param_365 = _e1300;
                let _e1301 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
                seen_1 = _e1301;
            }
            phi_9942_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1304 = lampMore[3u];
                phi_9942_ = (_e1304 <= 0.5f);
            }
            let _e1307 = phi_9942_;
            if _e1307 {
                local_62 = 1f;
            } else {
                let _e1309 = lampMore[3u];
                let _e1312 = world;
                let _e1313 = smokeBall;
                let _e1317 = smokeBall[3u];
                let _e1318 = toward;
                let _e1321 = source;
                let _e1324 = i_10;
                param_366 = _e1324;
                param_367 = (i32(_e1309) - 1i);
                param_368 = (((_e1312 + _e1313.xyz) + (_e1318 * _e1317)) - _e1321.xyz);
                let _e1325 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_366), (&param_367), (&param_368));
                local_62 = _e1325;
            }
            let _e1326 = local_62;
            let _e1327 = seen_1;
            seen_1 = (_e1327 * _e1326);
            let _e1329 = seen_1;
            let _e1330 = attenuation;
            attenuation = (_e1330 * _e1329);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1332 = isArea;
            if _e1332 {
                let _e1333 = cone;
                let _e1335 = toward;
                if (dot(_e1333.xyz, _e1335) >= 0f) {
                    continue;
                }
                let _e1338 = delta;
                param_369 = _e1338;
                let _e1339 = areaSide_2;
                param_370 = _e1339.xyz;
                let _e1341 = areaRise_2;
                param_371 = _e1341.xyz;
                let _e1343 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371));
                areaArriving = _e1343;
                let _e1344 = areaArriving;
                solidAngle_1 = length(_e1344);
                let _e1346 = solidAngle_1;
                if (_e1346 <= 0.000000001f) {
                    continue;
                }
                let _e1348 = areaArriving;
                let _e1349 = solidAngle_1;
                toward = (_e1348 / vec3(_e1349));
                let _e1352 = d2_;
                let _e1354 = solidAngle_1;
                let _e1357 = lampMore[2u];
                let _e1359 = attenuation;
                attenuation = (_e1359 * ((max(_e1352, 0.0001f) * _e1354) / _e1357));
                let _e1361 = n_20;
                let _e1362 = toward;
                areaUpright = dot(_e1361, _e1362);
                let _e1364 = litThrough;
                if !(_e1364) {
                    let _e1366 = solidAngle_1;
                    let _e1368 = areaUpright;
                    param_372 = _e1368;
                    param_373 = (_e1366 / 3.1415927f);
                    let _e1369 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_372), (&param_373));
                    areaRisen = _e1369;
                    let _e1370 = shadedBase;
                    param_374 = _e1370;
                    let _e1371 = metallic_5;
                    param_375 = _e1371;
                    let _e1372 = roughness_10;
                    param_376 = _e1372;
                    let _e1374 = settings_1[3u];
                    param_377 = _e1374;
                    let _e1375 = n_20;
                    param_378 = _e1375;
                    let _e1376 = v_12;
                    param_379 = _e1376;
                    let _e1377 = delta;
                    param_380 = _e1377;
                    let _e1378 = areaSide_2;
                    param_381 = _e1378.xyz;
                    let _e1380 = areaRise_2;
                    param_382 = _e1380.xyz;
                    let _e1382 = cone;
                    param_383 = _e1382.xyz;
                    let _e1384 = solidAngle_1;
                    param_384 = _e1384;
                    let _e1385 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383), (&param_384));
                    lampHighlight = _e1385;
                    let _e1386 = toward;
                    let _e1387 = n_20;
                    let _e1388 = areaUpright;
                    areaLeaning = (_e1386 - (_e1387 * _e1388));
                    let _e1391 = areaLeaning;
                    areaTilt = length(_e1391);
                    let _e1393 = areaTilt;
                    if (_e1393 > 0.00001f) {
                        let _e1395 = n_20;
                        let _e1396 = areaRisen;
                        let _e1398 = areaLeaning;
                        let _e1399 = areaRisen;
                        let _e1400 = areaRisen;
                        let _e1405 = areaTilt;
                        toward = ((_e1395 * _e1396) + (_e1398 * (sqrt(max(0f, (1f - (_e1399 * _e1400)))) / _e1405)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1410 = isStrand;
            if _e1410 {
                let _e1411 = shadedBase;
                param_385 = _e1411;
                let _e1412 = roughness_10;
                param_386 = _e1412;
                let _e1414 = settings_1[3u];
                param_387 = _e1414;
                let _e1415 = strand;
                param_388 = _e1415;
                let _e1416 = v_12;
                param_389 = _e1416;
                let _e1417 = toward;
                param_390 = _e1417;
                let _e1418 = seen_1;
                param_391 = _e1418;
                let _e1419 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390), (&param_391));
                reflected = _e1419;
            } else {
                let _e1420 = isSoft;
                if _e1420 {
                    let _e1421 = shadedBase;
                    param_392 = _e1421;
                    let _e1422 = roughness_10;
                    param_393 = _e1422;
                    let _e1424 = settings_1[3u];
                    param_394 = _e1424;
                    let _e1425 = scatter_2;
                    param_395 = _e1425;
                    let _e1426 = n_20;
                    param_396 = _e1426;
                    let _e1427 = smoothNormal_1;
                    param_397 = _e1427;
                    let _e1428 = v_12;
                    param_398 = _e1428;
                    let _e1429 = toward;
                    param_399 = _e1429;
                    let _e1430 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399));
                    let _e1431 = seen_1;
                    param_400 = _e1431;
                    let _e1432 = scatter_2;
                    param_401 = _e1432;
                    let _e1433 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_400), (&param_401));
                    let _e1434 = seen_1;
                    reflected = (_e1430 * (_e1433 / vec3(max(_e1434, 0.00001f))));
                } else {
                    let _e1439 = shadedBase;
                    param_402 = _e1439;
                    let _e1440 = metallic_5;
                    param_403 = _e1440;
                    let _e1441 = roughness_10;
                    param_404 = _e1441;
                    let _e1443 = settings_1[3u];
                    param_405 = _e1443;
                    let _e1444 = n_20;
                    param_406 = _e1444;
                    let _e1445 = v_12;
                    param_407 = _e1445;
                    let _e1446 = toward;
                    param_408 = _e1446;
                    let _e1447 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408));
                    reflected = _e1447;
                }
            }
            let _e1448 = lampHighlight;
            let _e1449 = reflected;
            reflected = (_e1449 + _e1448);
            let _e1451 = translucent;
            if _e1451 {
                let _e1452 = farBase;
                let _e1453 = n_20;
                let _e1454 = toward;
                let _e1460 = reflected;
                reflected = (_e1460 + (_e1452 * (0.96f * max(-(dot(_e1453, _e1454)), 0f))));
            }
            let _e1462 = reflected;
            let _e1463 = intensity_1;
            let _e1466 = attenuation;
            let _e1469 = direct_1;
            direct_1 = (_e1469 + ((_e1462 * _e1463.xyz) * (_e1466 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1471 = k_5;
            k_5 = (_e1471 + 1i);
        }
    }
    let _e1473 = isStrand;
    if _e1473 {
        let _e1474 = roughness_10;
        local_63 = max(_e1474, 0.8f);
    } else {
        let _e1476 = roughness_10;
        local_63 = _e1476;
    }
    let _e1477 = shadedBase;
    param_409 = _e1477;
    let _e1478 = metallic_5;
    param_410 = _e1478;
    let _e1479 = local_63;
    param_411 = _e1479;
    let _e1480 = ao_3;
    param_412 = _e1480;
    let _e1481 = n_20;
    param_413 = _e1481;
    let _e1482 = v_12;
    param_414 = _e1482;
    let _e1483 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415));
    let _e1484 = param_415;
    reflection_2 = _e1484;
    ambient_1 = _e1483;
    let _e1485 = translucent;
    if _e1485 {
        let _e1486 = n_20;
        let _e1488 = farBase;
        param_416 = _e1488;
        param_417 = 0f;
        param_418 = 1f;
        let _e1489 = ao_3;
        param_419 = _e1489;
        param_420 = -(_e1486);
        let _e1490 = v_12;
        param_421 = _e1490;
        let _e1491 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        let _e1492 = param_422;
        mirrored = _e1492;
        behind_1 = _e1491;
        let _e1493 = behind_1;
        let _e1494 = mirrored;
        let _e1496 = ambient_1;
        ambient_1 = (_e1496 + (_e1493 - _e1494));
    }
    let _e1498 = shadedBase;
    param_423 = _e1498;
    let _e1499 = metallic_5;
    param_424 = _e1499;
    let _e1500 = ao_3;
    param_425 = _e1500;
    let _e1501 = n_20;
    param_426 = _e1501;
    let _e1502 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_423), (&param_424), (&param_425), (&param_426));
    flash_1 = _e1502;
    let _e1503 = debugView_u0028_();
    view_1 = _e1503;
    let _e1504 = view_1;
    if (_e1504 != 0i) {
        let _e1506 = direct_1;
        let _e1507 = flash_1;
        let _e1511 = unnamed.sun[3u];
        let _e1513 = ambient_1;
        let _e1514 = reflection_2;
        let _e1518 = unnamed.sun[3u];
        let _e1520 = reflection_2;
        let _e1523 = unnamed.sun[3u];
        let _e1525 = view_1;
        param_427 = _e1525;
        let _e1526 = base_8;
        param_428 = _e1526.xyz;
        let _e1528 = n_20;
        param_429 = _e1528;
        let _e1529 = roughness_10;
        param_430 = _e1529;
        param_431 = ((_e1506 + _e1507) * _e1511);
        param_432 = ((_e1513 - _e1514) * _e1518);
        param_433 = (_e1520 * _e1523);
        let _e1530 = shadow_3;
        param_434 = _e1530;
        let _e1531 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433), (&param_434));
        return _e1531;
    }
    let _e1532 = flash_1;
    let _e1533 = ambient_1;
    ambient_1 = (_e1533 + _e1532);
    let _e1535 = direct_1;
    let _e1536 = ambient_1;
    let _e1538 = emission;
    param_435 = ((_e1535 + _e1536) + _e1538);
    let _e1540 = applyHaze_u0028_vf3_u003b((&param_435));
    let _e1543 = unnamed.sun[3u];
    radiance = (_e1540 * _e1543);
    let _e1546 = surfaceMode[1u];
    if (_e1546 > 0.5f) {
        let _e1548 = radiance;
        let _e1551 = clamp(_e1548, vec3(0f), vec3(65504f));
        let _e1553 = base_8[3u];
        return vec4<f32>(_e1551.x, _e1551.y, _e1551.z, _e1553);
    }
    let _e1558 = radiance;
    param_436 = _e1558;
    let _e1559 = linearToSrgb_u0028_vf3_u003b((&param_436));
    let _e1561 = base_8[3u];
    return vec4<f32>(_e1559.x, _e1559.y, _e1559.z, _e1561);
}

fn impostorDepth_u0028_f1_u003b(lift: ptr<function, f32>) -> f32 {
    var local_64: f32;

    let _e365 = cardEye_1[3u];
    if (_e365 > 8f) {
        let _e368 = gl_FragCoord_1[2u];
        local_64 = _e368;
    } else {
        let _e370 = cardEye_1[3u];
        let _e372 = cardPlace_1[3u];
        let _e374 = gl_FragCoord_1[3u];
        let _e376 = (*lift);
        local_64 = clamp((_e370 + ((_e372 * _e374) / (1f - _e376))), 0f, 1f);
    }
    let _e381 = local_64;
    return _e381;
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e365 = (*p_15);
    let _e368 = unnamed.impostorTile[0u];
    let _e372 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e365 * _e368) / vec3((6f * _e372))))) + vec3(512i));
    let _e381 = cell_4[0u];
    let _e385 = cell_4[1u];
    let _e390 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e381) * 2654435761u) ^ (bitcast<u32>(_e385) * 2246822519u)) ^ (bitcast<u32>(_e390) * 3266489917u));
    let _e394 = h_8;
    let _e395 = h_8;
    h_8 = ((_e394 ^ (_e395 >> u32(15i))) * 2146121005u);
    let _e400 = h_8;
    let _e401 = h_8;
    h_8 = ((_e400 ^ (_e401 >> u32(14i))) * 2221713035u);
    let _e406 = h_8;
    let _e407 = h_8;
    return (f32(((_e406 ^ (_e407 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_14: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e366 = (*lod);
    let _e371 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e366)))) / _e371.xy);
    let _e375 = (*cell_5);
    let _e376 = (*at_14);
    let _e377 = inset;
    let _e378 = inset;
    let _e385 = unnamed.impostorShape[1u];
    let _e388 = unnamed.impostorShape[2u];
    let _e391 = unnamed.impostorTile[3u];
    return ((_e375 + clamp(_e376, _e377, (vec2(1f) - _e378))) / vec2<f32>(_e385, (_e388 * (1f + _e391))));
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
    var bits: f32;
    var part_2: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_10669_: bool;
    var phi_10703_: bool;
    var phi_10709_: bool;
    var phi_10728_: bool;
    var phi_10738_: bool;
    var phi_10827_: bool;

    let _e403 = (*view_2)[3u];
    if (_e403 <= 0f) {
        return;
    }
    let _e405 = (*view_2);
    d_25 = _e405.xyz;
    let _e408 = d_25[2u];
    let _e410 = d_25[0u];
    right = normalize(vec3<f32>(_e408, 0f, -(_e410)));
    let _e414 = d_25;
    let _e415 = right;
    up_1 = cross(_e414, _e415);
    let _e417 = d_25;
    level_6 = length(_e417.xz);
    let _e422 = unnamed.impostorCenter[3u];
    wide = _e422;
    let _e425 = unnamed.impostorShape[0u];
    tall = _e425;
    let _e426 = wide;
    let _e427 = tall;
    let _e428 = level_6;
    let _e430 = wide;
    let _e432 = d_25[1u];
    size_6 = vec2<f32>(_e426, ((_e427 * _e428) + (_e430 * _e432)));
    let _e436 = wide;
    let _e437 = level_6;
    let _e439 = tall;
    let _e441 = d_25[1u];
    deep = ((_e436 * _e437) + (_e439 * _e441));
    let _e444 = (*toward_1);
    let _e445 = d_25;
    lean_1 = max(dot(_e444, _e445), 0.3f);
    let _e448 = cardPlace_1;
    let _e450 = right;
    let _e452 = cardPlace_1;
    let _e454 = up_1;
    at_15 = vec2<f32>(dot(_e448.xyz, _e450), dot(_e452.xyz, _e454));
    let _e457 = (*toward_1);
    let _e458 = right;
    let _e460 = (*toward_1);
    let _e461 = up_1;
    along_1 = vec2<f32>(dot(_e457, _e458), dot(_e460, _e461));
    let _e464 = at_15;
    let _e466 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e464) / _e466));
    let _e469 = uv_10;
    param_437 = _e469;
    let _e470 = (*cell_6);
    param_438 = _e470;
    let _e471 = (*lod_1);
    param_439 = _e471;
    let _e472 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_437), (&param_438), (&param_439));
    let _e473 = (*lod_1);
    let _e474 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e472, _e473);
    depth_2 = ((_e474.z * 2f) - 1f);
    let _e478 = depth_2;
    let _e479 = deep;
    let _e481 = cardPlace_1;
    let _e483 = d_25;
    let _e486 = lean_1;
    reach_4 = (((_e478 * _e479) - dot(_e481.xyz, _e483)) / _e486);
    let _e488 = at_15;
    let _e489 = along_1;
    let _e490 = reach_4;
    let _e494 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e488 + (_e489 * _e490))) / _e494));
    let _e497 = uv_10;
    let _e499 = any((_e497 < vec2<f32>(0f, 0f)));
    phi_10669_ = _e499;
    if !(_e499) {
        let _e501 = uv_10;
        phi_10669_ = any((_e501 > vec2<f32>(1f, 1f)));
    }
    let _e505 = phi_10669_;
    if _e505 {
        return;
    }
    let _e506 = uv_10;
    place_1 = _e506;
    let _e507 = uv_10;
    param_440 = _e507;
    let _e508 = (*cell_6);
    param_441 = _e508;
    let _e509 = (*lod_1);
    param_442 = _e509;
    let _e510 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_440), (&param_441), (&param_442));
    uv_10 = _e510;
    let _e511 = uv_10;
    let _e512 = (*lod_1);
    let _e513 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e511, _e512);
    base_9 = _e513;
    order = 0f;
    let _e515 = cardAutumn_1[3u];
    let _e516 = (_e515 < 1f);
    phi_10703_ = _e516;
    if !(_e516) {
        let _e519 = viewColumns_1[3u];
        phi_10703_ = (_e519 > 0f);
    }
    let _e522 = phi_10703_;
    phi_10709_ = _e522;
    if _e522 {
        let _e524 = base_9[3u];
        phi_10709_ = (_e524 > 0f);
    }
    let _e527 = phi_10709_;
    if _e527 {
        let _e528 = cardPlace_1;
        let _e530 = (*toward_1);
        let _e531 = reach_4;
        param_443 = (_e528.xyz + (_e530 * _e531));
        let _e534 = impostorOrder_u0028_vf3_u003b((&param_443));
        order = _e534;
    }
    let _e536 = cardAutumn_1[3u];
    let _e537 = (_e536 < 1f);
    phi_10728_ = _e537;
    if _e537 {
        let _e539 = base_9[3u];
        phi_10728_ = (_e539 > 0f);
    }
    let _e542 = phi_10728_;
    phi_10738_ = _e542;
    if _e542 {
        let _e543 = order;
        let _e547 = cardAutumn_1[3u];
        phi_10738_ = (((_e543 * 0.998f) + 0.001f) >= _e547);
    }
    let _e550 = phi_10738_;
    if _e550 {
        let _e551 = (*cell_6);
        let _e554 = unnamed.impostorShape[2u];
        let _e557 = place_1;
        param_444 = _e557;
        param_445 = (_e551 + vec2<f32>(0f, _e554));
        let _e558 = (*lod_1);
        param_446 = _e558;
        let _e559 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_444), (&param_445), (&param_446));
        uv_10 = _e559;
        let _e560 = uv_10;
        let _e561 = (*lod_1);
        let _e562 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e560, _e561);
        base_9 = _e562;
    }
    let _e564 = (*view_2)[3u];
    let _e566 = base_9[3u];
    weight_1 = (_e564 * _e566);
    let _e568 = weight_1;
    if (_e568 <= 0f) {
        return;
    }
    let _e570 = weight_1;
    let _e572 = (*sum).alpha;
    (*sum).alpha = (_e572 + _e570);
    let _e575 = weight_1;
    let _e576 = reach_4;
    let _e579 = (*sum).reach;
    (*sum).reach = (_e579 + (_e575 * _e576));
    let _e582 = uv_10;
    let _e583 = (*lod_1);
    let _e584 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e582, _e583);
    shape_2 = _e584;
    let _e585 = shape_2;
    tilt = ((_e585.xy * 2f) - vec2(1f));
    let _e592 = unnamed.impostorSway[3u];
    bits = (_e592 - (floor((_e592 / 4f)) * 4f));
    let _e597 = bits;
    part_2 = select(vec2<f32>(1f, 1f), vec2<f32>(1f, 0.5f), vec2((_e597 >= 2f)));
    let _e601 = uv_10;
    let _e602 = part_2;
    let _e604 = (*lod_1);
    let _e607 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, (_e601 * _e602), max((_e604 - 1f), 0f));
    rough = _e607;
    let _e608 = bits;
    let _e609 = (_e608 >= 2f);
    phi_10827_ = _e609;
    if _e609 {
        let _e613 = unnamed_1.weatherData[0i][2u];
        let _e617 = unnamed_1.weatherData[1i][1u];
        phi_10827_ = ((_e613 + _e617) > 0f);
    }
    let _e621 = phi_10827_;
    if _e621 {
        let _e622 = weight_1;
        let _e623 = uv_10;
        let _e624 = part_2;
        let _e627 = (*lod_1);
        let _e630 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, ((_e623 * _e624) + vec2<f32>(0f, 0.5f)), max((_e627 - 1f), 0f));
        let _e634 = snowShare;
        snowShare = (_e634 + (_e622 * (_e630.x - 1f)));
    }
    let _e637 = viewColumns_1[3u];
    let _e639 = viewRows_1[3u];
    if ((_e637 + _e639) > 0f) {
        let _e643 = viewColumns_1[3u];
        let _e645 = order;
        turned = clamp(((_e643 * 1.6f) - (0.6f * (1f - _e645))), 0f, 1f);
        let _e651 = viewRows_1[3u];
        let _e654 = cardAutumn_1;
        let _e656 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e651)), _e654.xyz, vec3(_e656));
        let _e659 = leaf;
        let _e661 = rough[3u];
        let _e664 = base_9;
        let _e666 = (_e664.xyz * mix(vec3<f32>(1f, 1f, 1f), _e659, vec3(_e661)));
        base_9[0u] = _e666.x;
        base_9[1u] = _e666.y;
        base_9[2u] = _e666.z;
    }
    let _e673 = weight_1;
    let _e674 = base_9;
    let _e678 = (*sum).color;
    (*sum).color = (_e678 + (_e674.xyz * _e673));
    let _e681 = weight_1;
    let _e682 = right;
    let _e684 = tilt[0u];
    let _e686 = up_1;
    let _e688 = tilt[1u];
    let _e691 = d_25;
    let _e692 = tilt;
    let _e693 = tilt;
    let _e702 = (*sum).normal;
    (*sum).normal = (_e702 + ((((_e682 * _e684) + (_e686 * _e688)) + (_e691 * sqrt(max(0f, (1f - dot(_e692, _e693)))))) * _e681));
    let _e705 = weight_1;
    let _e706 = rough;
    let _e707 = _e706.xyz;
    let _e709 = shape_2[3u];
    let _e716 = (*sum).material;
    (*sum).material = (_e716 + (vec4<f32>(_e707.x, _e707.y, _e707.z, _e709) * _e705));
    return;
}

fn impostorFront_u0028_() -> f32 {
    var ray_2: vec3<f32>;
    var range_4: f32;
    var reach_5: f32;
    var i_11: i32;
    var view_3: vec4<f32>;
    var local_65: vec4<f32>;
    var deep_1: f32;
    var param_447: f32;

    let _e370 = cardEye_1;
    let _e372 = cardPlace_1;
    ray_2 = (_e370.xyz - _e372.xyz);
    let _e375 = ray_2;
    range_4 = length(_e375);
    reach_5 = -1000000000f;
    i_11 = 0i;
    loop {
        let _e377 = i_11;
        if (_e377 < 3i) {
            let _e379 = i_11;
            if (_e379 == 0i) {
                let _e381 = view0_1;
                local_65 = _e381;
            } else {
                let _e382 = i_11;
                let _e384 = view1_1;
                let _e385 = view2_1;
                local_65 = select(_e385, _e384, vec4((_e382 == 1i)));
            }
            let _e388 = local_65;
            view_3 = _e388;
            let _e390 = view_3[3u];
            if (_e390 <= 0f) {
                continue;
            }
            let _e394 = unnamed.impostorCenter[3u];
            let _e395 = view_3;
            let _e401 = unnamed.impostorShape[0u];
            let _e403 = view_3[1u];
            deep_1 = ((_e394 * length(_e395.xz)) + (_e401 * _e403));
            let _e406 = reach_5;
            let _e407 = deep_1;
            let _e408 = cardPlace_1;
            let _e410 = view_3;
            let _e414 = ray_2;
            let _e415 = range_4;
            let _e418 = view_3;
            reach_5 = max(_e406, ((_e407 - dot(_e408.xyz, _e410.xyz)) / max(dot((_e414 / vec3(_e415)), _e418.xyz), 0.3f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e424 = i_11;
            i_11 = (_e424 + 1i);
        }
    }
    let _e426 = reach_5;
    let _e427 = range_4;
    param_447 = min((_e426 / _e427), 0.95f);
    let _e430 = impostorDepth_u0028_f1_u003b((&param_447));
    return min((_e430 * 1.0001f), 1f);
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var nearest_2: f32;
    var local_66: f32;
    var texels: vec2<f32>;
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var ray_3: vec3<f32>;
    var range_5: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_448: vec4<f32>;
    var param_449: vec2<f32>;
    var param_450: vec3<f32>;
    var param_451: f32;
    var param_452: ImpostorPoint;
    var param_453: vec4<f32>;
    var param_454: vec2<f32>;
    var param_455: vec3<f32>;
    var param_456: f32;
    var param_457: ImpostorPoint;
    var param_458: vec4<f32>;
    var param_459: vec2<f32>;
    var param_460: vec3<f32>;
    var param_461: f32;
    var param_462: ImpostorPoint;
    var share_3: f32;
    var param_463: f32;

    let _e396 = unnamed_1.reflectionData[3i][2u];
    if (_e396 > 0.5f) {
        let _e398 = gl_FragCoord_1;
        let _e401 = textureLoad(sceneDepthTexture, vec2<i32>(_e398.xy), 0i);
        local_66 = _e401.x;
    } else {
        local_66 = 0f;
    }
    let _e403 = local_66;
    nearest_2 = _e403;
    let _e404 = impostorFront_u0028_();
    let _e405 = nearest_2;
    if (_e404 < _e405) {
        discard;
    }
    let _e408 = unnamed.impostorTile;
    let _e413 = unnamed.impostorCenter[3u];
    let _e416 = unnamed.impostorShape[0u];
    texels = ((_e408.xy * 0.5f) / vec2<f32>(_e413, _e416));
    let _e419 = cardPlace_1;
    let _e421 = dpdx(_e419.xyz);
    dx_2 = _e421;
    let _e422 = cardPlace_1;
    let _e424 = dpdy(_e422.xyz);
    dy_1 = _e424;
    let _e425 = dx_2;
    let _e426 = dx_2;
    let _e428 = dy_1;
    let _e429 = dy_1;
    let _e436 = texels[0u];
    let _e438 = texels[1u];
    let _e445 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e425, _e426), dot(_e428, _e429)), 0.000000000001f))) + log2(max(_e436, _e438))) - 0.5f), 0f, _e445);
    let _e447 = cardEye_1;
    let _e449 = cardPlace_1;
    ray_3 = (_e447.xyz - _e449.xyz);
    let _e452 = ray_3;
    range_5 = length(_e452);
    let _e454 = ray_3;
    let _e455 = range_5;
    toward_2 = (_e454 / vec3(_e455));
    snowShare = 0f;
    let _e460 = unnamed.impostorSway[3u];
    keptSpecular = (1f - (_e460 - (floor((_e460 / 2f)) * 2f)));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e467 = viewColumns_1[0u];
    let _e469 = viewRows_1[0u];
    let _e471 = view0_1;
    param_448 = _e471;
    param_449 = vec2<f32>(_e467, _e469);
    let _e472 = toward_2;
    param_450 = _e472;
    let _e473 = lod_2;
    param_451 = _e473;
    let _e474 = sum_1;
    param_452 = _e474;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_448), (&param_449), (&param_450), (&param_451), (&param_452));
    let _e475 = param_452;
    sum_1 = _e475;
    let _e477 = sum_1.alpha;
    let _e479 = view1_1[3u];
    let _e482 = view2_1[3u];
    if (((_e477 + _e479) + _e482) >= 0.49f) {
        let _e486 = viewColumns_1[1u];
        let _e488 = viewRows_1[1u];
        let _e490 = view1_1;
        param_453 = _e490;
        param_454 = vec2<f32>(_e486, _e488);
        let _e491 = toward_2;
        param_455 = _e491;
        let _e492 = lod_2;
        param_456 = _e492;
        let _e493 = sum_1;
        param_457 = _e493;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_453), (&param_454), (&param_455), (&param_456), (&param_457));
        let _e494 = param_457;
        sum_1 = _e494;
    }
    let _e496 = sum_1.alpha;
    let _e498 = view2_1[3u];
    if ((_e496 + _e498) >= 0.49f) {
        let _e502 = viewColumns_1[2u];
        let _e504 = viewRows_1[2u];
        let _e506 = view2_1;
        param_458 = _e506;
        param_459 = vec2<f32>(_e502, _e504);
        let _e507 = toward_2;
        param_460 = _e507;
        let _e508 = lod_2;
        param_461 = _e508;
        let _e509 = sum_1;
        param_462 = _e509;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_458), (&param_459), (&param_460), (&param_461), (&param_462));
        let _e510 = param_462;
        sum_1 = _e510;
    }
    let _e512 = sum_1.alpha;
    share_3 = (1f / max(_e512, 0.001f));
    let _e516 = sum_1.color;
    let _e517 = share_3;
    (*color) = (_e516 * _e517);
    let _e519 = snowShare;
    let _e520 = share_3;
    keptSnow = clamp((1f + (_e519 * _e520)), 0f, 1f);
    let _e525 = sum_1.normal;
    (*normal_1) = _e525;
    let _e527 = sum_1.material;
    let _e528 = share_3;
    (*material) = (_e527 * _e528);
    let _e530 = cardPlace_1;
    let _e532 = toward_2;
    let _e534 = sum_1.reach;
    let _e535 = share_3;
    (*point) = (_e530.xyz + (_e532 * (_e534 * _e535)));
    let _e540 = sum_1.reach;
    let _e541 = share_3;
    let _e543 = range_5;
    cardLift = min(((_e540 * _e541) / _e543), 0.95f);
    let _e546 = cardLift;
    param_463 = _e546;
    let _e547 = impostorDepth_u0028_f1_u003b((&param_463));
    gl_FragDepth = _e547;
    let _e548 = gl_FragDepth;
    gl_FragDepth = min((_e548 * 1.000001f), 1f);
    let _e551 = gl_FragDepth;
    let _e552 = nearest_2;
    if (_e551 < _e552) {
        discard;
    }
    let _e554 = gl_FragDepth;
    let _e556 = gl_FragCoord_1[2u];
    gl_FragDepth = min(_e554, _e556);
    let _e559 = sum_1.alpha;
    return _e559;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_67: vec3<f32>;
    var param_464: vec3<f32>;
    var param_465: vec3<f32>;
    var param_466: vec4<f32>;
    var param_467: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_468: vec3<f32>;
    var param_469: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    keptSpecular = 1f;
    keptSnow = 1f;
    snowCover = 0f;
    mirrorShare = 0f;
    let _e372 = gl_FragCoord_1;
    let _e375 = unnamed.pixelToNdc;
    let _e379 = unnamed.pixelToNdc;
    let _e381 = ((_e372.xy * _e375.xy) + _e379.zw);
    let _e384 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e381.x, _e381.y, 1f, _e384);
    let _e389 = unnamed.drawMaterial;
    surfaceMode = _e389;
    let _e391 = unnamed.drawFactors;
    metalRoughOcclusion = _e391;
    let _e393 = unnamed.drawRegion;
    mapRegion = _e393;
    let _e394 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_464), (&param_465), (&param_466), (&param_467));
    let _e395 = param_464;
    albedo[0u] = _e395.x;
    albedo[1u] = _e395.y;
    albedo[2u] = _e395.z;
    let _e402 = param_465;
    facing_3 = _e402;
    let _e403 = param_466;
    bakedMaterial = _e403;
    let _e404 = param_467;
    local_67 = _e404;
    if (_e394 < 0.49f) {
        discard;
    }
    let _e406 = albedo;
    let _e408 = instanceTint_1;
    let _e409 = (_e406.xyz * _e408);
    albedo = vec4<f32>(_e409.x, _e409.y, _e409.z, 1f);
    let _e414 = turn0_1;
    let _e415 = _e414.xyz;
    let _e416 = turn1_1;
    let _e417 = _e416.xyz;
    let _e418 = turn2_1;
    let _e419 = _e418.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e415.x, _e415.y, _e415.z), vec3<f32>(_e417.x, _e417.y, _e417.z), vec3<f32>(_e419.x, _e419.y, _e419.z));
    let _e434 = turn0_1[3u];
    let _e436 = turn1_1[3u];
    let _e438 = turn2_1[3u];
    let _e440 = turn;
    let _e442 = unnamed.impostorCenter;
    let _e444 = local_67;
    let _e448 = swayed_1;
    world = ((vec3<f32>(_e434, _e436, _e438) + (_e440 * (_e442.xyz + _e444))) + _e448);
    let _e451 = turn[0];
    let _e453 = turn[0];
    let _e456 = turn[1];
    let _e458 = turn[1];
    let _e461 = turn[2];
    let _e463 = turn[2];
    lengths = vec3<f32>(dot(_e451, _e453), dot(_e456, _e458), dot(_e461, _e463));
    let _e466 = turn;
    let _e467 = facing_3;
    let _e468 = lengths;
    param_468 = (_e466 * (_e467 / max(_e468, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_469 = vec3<f32>(0f, 1f, 0f);
    let _e472 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_468), (&param_469));
    surfaceNormal = _e472;
    let _e473 = physicalColor_u0028_();
    pixel = _e473;
    let _e474 = debugView_u0028_();
    if (_e474 == 0i) {
        let _e476 = softEdge_u0028_();
        let _e478 = pixel[3u];
        pixel[3u] = (_e478 * _e476);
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
    var local_68: vec3<f32>;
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
    var phi_1756_: bool;
    var phi_1764_: bool;
    var phi_1810_: bool;
    var phi_1951_: bool;
    var phi_1958_: bool;
    var phi_2011_: bool;

    let _e395 = unnamed_1.cascadeSettings[2u];
    reach_6 = _e395;
    let _e398 = unnamed.drawThin[3u];
    let _e399 = reach_6;
    if (_e398 >= _e399) {
        return 1f;
    }
    let _e401 = reach_6;
    let _e403 = (NO_CONTACT_SHADOWS || (_e401 <= 0f));
    phi_1756_ = _e403;
    if !(_e403) {
        let _e407 = unnamed.drawLayers[1u];
        phi_1756_ = (_e407 > 0.5f);
    }
    let _e410 = phi_1756_;
    phi_1764_ = _e410;
    if !(_e410) {
        let _e412 = (*n_21);
        let _e413 = (*l_8);
        phi_1764_ = (dot(_e412, _e413) <= 0f);
    }
    let _e417 = phi_1764_;
    if _e417 {
        return 1f;
    }
    let _e418 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e418));
    let _e422 = unnamed_1.cameraViewProjection;
    let _e423 = (*p_16);
    origin_3 = (_e422 * vec4<f32>(_e423.x, _e423.y, _e423.z, 1f));
    let _e430 = unnamed_1.cameraViewProjection;
    let _e431 = (*l_8);
    let _e432 = reach_6;
    let _e433 = (_e431 * _e432);
    delta_1 = (_e430 * vec4<f32>(_e433.x, _e433.y, _e433.z, 0f));
    let _e439 = origin_3;
    let _e440 = delta_1;
    end = (_e439 + _e440);
    let _e443 = origin_3[3u];
    let _e444 = (_e443 <= 0f);
    phi_1810_ = _e444;
    if !(_e444) {
        let _e447 = end[3u];
        phi_1810_ = (_e447 <= 0f);
    }
    let _e450 = phi_1810_;
    if _e450 {
        return 1f;
    }
    let _e451 = origin_3;
    let _e454 = origin_3[3u];
    screen = (_e451.xy / vec2(_e454));
    let _e457 = end;
    let _e460 = end[3u];
    let _e463 = screen;
    let _e465 = size_7;
    pixels = length((((_e457.xy / vec2(_e460)) - _e463) * (_e465 * 0.5f)));
    let _e469 = pixels;
    if (_e469 <= 1f) {
        return 1f;
    }
    let _e471 = pixels;
    weight_2 = smoothstep(1f, 4f, _e471);
    let _e473 = (*dpdx_5);
    let _e474 = (*dpdy_5);
    plane_12 = cross(_e473, _e474);
    let _e476 = plane_12;
    let _e477 = plane_12;
    area_3 = dot(_e476, _e477);
    let _e479 = area_3;
    if (_e479 > 0.00000000000000000001f) {
        let _e481 = plane_12;
        let _e482 = area_3;
        local_68 = (_e481 * inverseSqrt(_e482));
    } else {
        let _e485 = (*n_21);
        local_68 = _e485;
    }
    let _e486 = local_68;
    plane_12 = _e486;
    let _e487 = plane_12;
    let _e488 = (*l_8);
    if (dot(_e487, _e488) < 0f) {
        let _e491 = plane_12;
        plane_12 = -(_e491);
    }
    let _e493 = reach_6;
    let _e495 = (*dpdx_5);
    let _e497 = (*dpdy_5);
    clearance = max((0.01f * _e493), (0.1f * min(length(_e495), length(_e497))));
    let _e502 = origin_3;
    let _e504 = unnamed_1.cameraViewProjection;
    let _e505 = plane_12;
    let _e506 = reach_6;
    let _e508 = (_e505 * (0.02f * _e506));
    start_3 = (_e502 + (_e504 * vec4<f32>(_e508.x, _e508.y, _e508.z, 0f)));
    k_6 = 1i;
    loop {
        let _e515 = k_6;
        if (_e515 <= 8i) {
            let _e517 = k_6;
            t_3 = (f32(_e517) / 8f);
            let _e520 = t_3;
            let _e521 = reach_6;
            let _e525 = unnamed.drawThin[3u];
            if ((_e520 * _e521) <= _e525) {
                continue;
            }
            let _e527 = start_3;
            let _e528 = delta_1;
            let _e529 = t_3;
            clip_4 = (_e527 + (_e528 * _e529));
            let _e533 = clip_4[3u];
            if (_e533 <= 0f) {
                break;
            }
            let _e535 = clip_4;
            let _e538 = clip_4[3u];
            ndc_6 = (_e535.xyz / vec3(_e538));
            let _e541 = ndc_6;
            let _e545 = any((abs(_e541.xy) > vec2<f32>(1f, 1f)));
            phi_1951_ = _e545;
            if !(_e545) {
                let _e548 = ndc_6[2u];
                phi_1951_ = (_e548 < 0f);
            }
            let _e551 = phi_1951_;
            phi_1958_ = _e551;
            if !(_e551) {
                let _e554 = ndc_6[2u];
                phi_1958_ = (_e554 > 1f);
            }
            let _e557 = phi_1958_;
            if _e557 {
                break;
            }
            let _e558 = ndc_6;
            let _e563 = size_7;
            let _e565 = size_7;
            let _e572 = size_7;
            uv_11 = ((floor(clamp((((_e558.xy * 0.5f) + vec2(0.5f)) * _e563), vec2<f32>(0f, 0f), (_e565 - vec2(1f)))) + vec2(0.5f)) / _e572);
            let _e574 = uv_11;
            center_3 = ((_e574 * 2f) - vec2(1f));
            let _e579 = uv_11[1u];
            uv_11[1u] = (1f - _e579);
            let _e582 = uv_11;
            let _e583 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e582, 0f);
            d_26 = _e583.x;
            let _e585 = d_26;
            let _e587 = ndc_6[2u];
            if (_e585 <= _e587) {
                continue;
            }
            let _e591 = unnamed.drawLayers[3u];
            let _e592 = (_e591 > 0.5f);
            phi_2011_ = _e592;
            if _e592 {
                let _e593 = d_26;
                phi_2011_ = ((bitcast<u32>(_e593) & 1u) != 0u);
            }
            let _e598 = phi_2011_;
            if _e598 {
                continue;
            }
            let _e599 = uv_11;
            let _e600 = size_7;
            let _e602 = gl_FragCoord_1;
            offset_14 = ((_e599 * _e600) - _e602.xy);
            let _e605 = cardDepth_u0028_();
            let _e606 = (*depthSlope_2);
            let _e607 = offset_14;
            expected = (_e605 + dot(_e606, _e607));
            let _e610 = d_26;
            let _e611 = expected;
            let _e614 = cardDepth_u0028_();
            let _e618 = offset_14[0u];
            let _e622 = offset_14[1u];
            if (abs((_e610 - _e611)) <= ((0.0000001f + (0.000002f * _e614)) * ((1f + abs(_e618)) + abs(_e622)))) {
                continue;
            }
            let _e628 = unnamed_1.cameraInverse;
            let _e629 = center_3;
            let _e630 = d_26;
            hit_3 = (_e628 * vec4<f32>(_e629.x, _e629.y, _e630, 1f));
            let _e636 = hit_3[3u];
            let _e637 = hit_3;
            let _e640 = (_e637.xyz / vec3(_e636));
            hit_3[0u] = _e640.x;
            hit_3[1u] = _e640.y;
            hit_3[2u] = _e640.z;
            let _e647 = hit_3;
            let _e649 = (*p_16);
            let _e651 = plane_12;
            let _e653 = clearance;
            if (dot((_e647.xyz - _e649), _e651) <= _e653) {
                continue;
            }
            let _e655 = (*p_16);
            let _e656 = plane_12;
            let _e658 = (*l_8);
            let _e659 = t_3;
            let _e662 = reach_6;
            q_16 = (_e655 + (((_e656 * 0.02f) + (_e658 * _e659)) * _e662));
            let _e666 = unnamed.camera;
            let _e668 = q_16;
            let _e671 = unnamed.camera;
            let _e673 = hit_3;
            gap_5 = (distance(_e666.xyz, _e668) - distance(_e671.xyz, _e673.xyz));
            let _e677 = gap_5;
            let _e678 = reach_6;
            let _e681 = gap_5;
            let _e682 = reach_6;
            if ((_e677 > (0.01f * _e678)) && (_e681 < _e682)) {
                let _e685 = k_6;
                let _e689 = weight_2;
                return mix(1f, (f32((_e685 - 1i)) / 8f), _e689);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e691 = k_6;
            k_6 = (_e691 + 1i);
        }
    }
    return 1f;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) cardWorld: vec3<f32>, @location(0) @interpolate(flat) instanceTint: vec3<f32>, @location(3) @interpolate(flat) turn0_: vec4<f32>, @location(4) @interpolate(flat) turn1_: vec4<f32>, @location(5) @interpolate(flat) turn2_: vec4<f32>, @location(2) swayed: vec3<f32>, @location(6) cardPlace: vec4<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> FragmentOutput {
    gl_FragCoord_1 = gl_FragCoord;
    cardWorld_1 = cardWorld;
    instanceTint_1 = instanceTint;
    turn0_1 = turn0_;
    turn1_1 = turn1_;
    turn2_1 = turn2_;
    swayed_1 = swayed;
    cardPlace_1 = cardPlace;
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
