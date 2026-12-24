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
}

struct FragmentOutput {
    @location(0) member: vec4<f32>,
    @builtin(frag_depth) member_1: f32,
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

    let _e351 = screenPosition[3u];
    reach = _e351;
    let _e352 = reach;
    if (_e352 <= 0f) {
        return 1f;
    }
    let _e354 = screenPosition;
    let _e357 = screenPosition[2u];
    ndc = (_e354.xy / vec2(_e357));
    let _e360 = ndc;
    uv = ((_e360 * 0.5f) + vec2(0.5f));
    let _e365 = uv[1u];
    uv[1u] = (1f - _e365);
    let _e368 = uv;
    let _e369 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e368, 0f);
    d = _e369.x;
    let _e371 = d;
    if (_e371 <= 0f) {
        return 1f;
    }
    let _e374 = unnamed_1.cameraInverse;
    let _e375 = ndc;
    let _e376 = d;
    hit = (_e374 * vec4<f32>(_e375.x, _e375.y, _e376, 1f));
    let _e382 = hit[3u];
    let _e383 = hit;
    let _e386 = (_e383.xyz / vec3(_e382));
    hit[0u] = _e386.x;
    hit[1u] = _e386.y;
    hit[2u] = _e386.z;
    let _e393 = hit;
    let _e395 = world;
    behind = (_e393.xyz - _e395);
    let _e397 = behind;
    let _e398 = world;
    let _e400 = unnamed.camera;
    if (dot(_e397, (_e398 - _e400.xyz)) > 0f) {
        let _e405 = behind;
        local = length(_e405);
    } else {
        local = 0f;
    }
    let _e407 = local;
    gap = _e407;
    let _e408 = reach;
    let _e409 = gap;
    return smoothstep(0f, _e408, _e409);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e343 = surfaceMode[3u];
    return i32(_e343);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e343 = (*c);
    (*c) = clamp(_e343, vec3(0f), vec3(1f));
    let _e347 = (*c);
    let _e352 = (*c);
    let _e354 = (*c);
    return select(((pow(_e347, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e352 * 12.92f), (_e354 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e343 = (*c_1);
    let _e349 = (*c_1);
    let _e352 = (*c_1);
    return select(pow(((_e343 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e349 / vec3(12.92f)), (_e352 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e345 = unnamed_1.hazeColors[1i];
    let _e347 = (*light);
    let _e350 = (*light);
    return (_e345.xyz * ((0.42f * pow(_e347, 38f)) + (0.29f * pow(_e350, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e346 = unnamed.sun;
    let _e349 = unnamed.sun;
    if (dot(_e346.xyz, _e349.xyz) > 0.00000000000000000001f) {
        let _e353 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e353, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e357 = local_1;
    away = _e357;
    let _e359 = unnamed.fog;
    let _e363 = unnamed_1.hazeColors[0i];
    let _e365 = away;
    return mix(_e359.xyz, _e363.xyz, vec3(_e365));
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

    let _e353 = unnamed.fog[3u];
    if (_e353 <= 0f) {
        let _e355 = (*c_2);
        return _e355;
    }
    let _e356 = world;
    let _e358 = unnamed.camera;
    path = (_e356 - _e358.xyz);
    let _e361 = path;
    dist = length(_e361);
    let _e363 = path;
    let _e364 = dist;
    let _e369 = unnamed.sun;
    light_2 = max(0f, dot((_e363 / vec3(max(_e364, 0.001f))), _e369.xyz));
    let _e375 = unnamed.fog[3u];
    let _e377 = dist;
    let _e382 = world[1u];
    air = (1f - exp(((-(_e375) * max(0f, (_e377 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e382 * 0.05f)), 0f, 1f))))));
    let _e391 = light_2;
    param = _e391;
    let _e392 = hazeColor_u0028_f1_u003b((&param));
    let _e393 = light_2;
    param_1 = _e393;
    let _e394 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e392 + _e394);
    let _e396 = (*c_2);
    let _e397 = airColor;
    param_2 = _e397;
    let _e398 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e399 = air;
    return mix(_e396, _e398, vec3(_e399));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e346 = unnamed_1.bakedLight[0i];
    let _e349 = (*x);
    let _e350 = (*y);
    let _e353 = textureLoad(environmentMapTexture, (vec2<i32>(_e346.xy) + vec2<i32>(_e349, _e350)), 0i);
    return _e353;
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
    var phi_4713_: bool;
    var phi_4720_: bool;

    let _e365 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e365.xyz);
    phi_4713_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e372 = unnamed_1.bakedLight[0i][2u];
        phi_4713_ = (_e372 < 0.5f);
    }
    let _e375 = phi_4713_;
    phi_4720_ = _e375;
    if !(_e375) {
        let _e378 = count[0u];
        phi_4720_ = (_e378 < 1i);
    }
    let _e381 = phi_4720_;
    if _e381 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e382 = world;
    let _e385 = unnamed_1.bakedLight[1i];
    let _e390 = unnamed_1.bakedLight[2i];
    cell = ((_e382 - _e385.xyz) / _e390.xyz);
    let _e393 = count;
    last = vec3<f32>((_e393 - vec3(1i)));
    let _e397 = cell;
    let _e399 = cell;
    let _e400 = last;
    beyond = max(-(_e397), (_e399 - _e400));
    let _e404 = beyond[0u];
    let _e406 = beyond[1u];
    let _e408 = beyond[2u];
    if (max(_e404, max(_e406, _e408)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e412 = cell;
    let _e416 = last;
    at = vec3<i32>(clamp(floor((_e412 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e416));
    let _e422 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e422) / 8i);
    let _e426 = at[2u];
    let _e428 = count[1u];
    let _e431 = at[1u];
    let _e434 = count[0u];
    let _e437 = at[0u];
    index = ((((_e426 * _e428) + _e431) * _e434) + _e437);
    let _e439 = index;
    let _e440 = columns;
    x_1 = ((_e439 - (i32(floor((f32(_e439) / f32(_e440)))) * _e440)) * 8i);
    let _e452 = unnamed_1.bakedLight[1i][3u];
    let _e454 = index;
    let _e455 = columns;
    y_1 = (i32(_e452) + ((_e454 / _e455) * 9i));
    let _e459 = x_1;
    param_3 = (_e459 + 3i);
    let _e461 = y_1;
    param_4 = _e461;
    let _e462 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e462.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e465 = (*n);
    across = vec4<f32>(1f, _e465.x, _e465.y, _e465.z);
    let _e470 = x_1;
    param_5 = _e470;
    let _e471 = y_1;
    param_6 = _e471;
    let _e472 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e473 = across;
    let _e475 = x_1;
    param_7 = (_e475 + 1i);
    let _e477 = y_1;
    param_8 = _e477;
    let _e478 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e479 = across;
    let _e481 = x_1;
    param_9 = (_e481 + 2i);
    let _e483 = y_1;
    param_10 = _e483;
    let _e484 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e485 = across;
    light_3 = vec3<f32>(dot(_e472, _e473), dot(_e478, _e479), dot(_e484, _e485));
    let _e488 = light_3;
    let _e492 = unnamed_1.skyLight[1i];
    let _e497 = unnamed.sun[3u];
    param_11 = ((max(_e488, vec3<f32>(0f, 0f, 0f)) * _e492.xyz) * _e497);
    let _e499 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e499;
}

fn debugDraw_u0028_() -> i32 {
    let _e343 = surfaceMode[2u];
    return i32(_e343);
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
    let _e357 = (*view);
    if (_e357 == 1i) {
        let _e359 = (*base);
        param_12 = _e359;
        let _e360 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e360;
    } else {
        let _e361 = (*view);
        if (_e361 == 2i) {
            let _e363 = (*n_1);
            c_3 = clamp(((_e363 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e370 = (*view);
            if (_e370 == 3i) {
                let _e372 = (*roughness);
                c_3 = vec3(_e372);
            } else {
                let _e374 = (*view);
                if (_e374 == 4i) {
                    let _e376 = world;
                    let _e378 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e376, _e378.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e387 = (*view);
                    if (_e387 == 5i) {
                        let _e389 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e389 + 1i)) * 10368889u) & 16777215u);
                        let _e394 = id;
                        let _e398 = id;
                        let _e403 = id;
                        c_3 = (vec3<f32>(f32((_e394 >> u32(16i))), f32(((_e398 >> u32(8i)) & 255u)), f32((_e403 & 255u))) / vec3(255f));
                    } else {
                        let _e409 = (*view);
                        if (_e409 == 6i) {
                            let _e411 = (*direct);
                            param_13 = _e411;
                            let _e412 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e412;
                        } else {
                            let _e413 = (*view);
                            if (_e413 == 7i) {
                                let _e415 = (*indirect);
                                param_14 = _e415;
                                let _e416 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e416;
                            } else {
                                let _e417 = (*view);
                                if (_e417 == 8i) {
                                    let _e419 = (*reflection);
                                    param_15 = _e419;
                                    let _e420 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e420;
                                } else {
                                    let _e421 = (*view);
                                    if (_e421 == 9i) {
                                        let _e423 = (*shadow);
                                        c_3 = vec3(_e423);
                                    } else {
                                        let _e425 = (*view);
                                        if (_e425 == 12i) {
                                            let _e427 = (*n_1);
                                            param_16 = _e427;
                                            let _e428 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e428;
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
    let _e429 = c_3;
    return vec4<f32>(_e429.x, _e429.y, _e429.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e348 = unnamed_1.rainMap[2i][1u];
    side = i32(_e348);
    let _e350 = side;
    let _e352 = (*at_1);
    (*at_1) = (_e352 & vec2((_e350 - 1i)));
    let _e355 = (*layer);
    let _e356 = side;
    let _e362 = (*at_1)[0u];
    let _e367 = (*at_1)[1u];
    let _e369 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e355 * (_e356 >> u32(2i)))) + (_e362 >> u32(2i))), _e367), 0i);
    let _e371 = (*at_1)[0u];
    let _e372 = (_e371 & 3i);
    return select(select(select(_e369[0i], _e369[1i], (1i == _e372)), _e369[2i], (2i == _e372)), _e369[3i], (3i == _e372));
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
    var phi_3241_: bool;

    let _e363 = (*layer_1);
    if (_e363 == 0i) {
        let _e368 = unnamed_1.rainMap[2i][2u];
        local_2 = _e368;
    } else {
        let _e372 = unnamed_1.rainMap[2i][3u];
        local_2 = _e372;
    }
    let _e373 = local_2;
    if (_e373 < 0.5f) {
        return 0f;
    }
    let _e375 = (*layer_1);
    let _e378 = unnamed_1.rainMap[_e375];
    window = _e378;
    let _e379 = (*p);
    let _e381 = window;
    let _e384 = (*p)[1u];
    let _e390 = unnamed_1.rainMap[2i][0u];
    let _e393 = (*n_2);
    at_2 = ((((_e379.xz + (_e381.zw * _e384)) / vec2(_e390)) + (_e393.xz * 1.5f)) - vec2(0.5f));
    let _e400 = (*p)[1u];
    let _e404 = unnamed_1.rainMap[2i][0u];
    let _e407 = (*n_2)[1u];
    height = (_e400 + ((1.5f * _e404) * _e407));
    let _e410 = at_2;
    first = floor(_e410);
    let _e412 = first;
    let _e413 = window;
    inside = (_e412 - _e413.xy);
    let _e416 = inside;
    let _e418 = any((_e416 < vec2<f32>(0f, 0f)));
    phi_3241_ = _e418;
    if !(_e418) {
        let _e420 = inside;
        let _e424 = unnamed_1.rainMap[2i][1u];
        phi_3241_ = any((_e420 >= vec2((_e424 - 1f))));
    }
    let _e430 = phi_3241_;
    if _e430 {
        return 0f;
    }
    let _e431 = first;
    texel = vec2<i32>(_e431);
    let _e433 = at_2;
    let _e434 = first;
    f = (_e433 - _e434);
    let _e436 = texel;
    param_17 = _e436;
    let _e437 = (*layer_1);
    param_18 = _e437;
    let _e438 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e439 = texel;
    param_19 = (_e439 + vec2<i32>(1i, 0i));
    let _e441 = (*layer_1);
    param_20 = _e441;
    let _e442 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e443 = texel;
    param_21 = (_e443 + vec2<i32>(0i, 1i));
    let _e445 = (*layer_1);
    param_22 = _e445;
    let _e446 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e447 = texel;
    param_23 = (_e447 + vec2<i32>(1i, 1i));
    let _e449 = (*layer_1);
    param_24 = _e449;
    let _e450 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e438, _e442, _e446, _e450);
    let _e452 = above;
    let _e453 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e452 > vec4(_e453)));
    let _e458 = covered[0u];
    let _e460 = covered[1u];
    let _e462 = f[0u];
    let _e465 = covered[2u];
    let _e467 = covered[3u];
    let _e469 = f[0u];
    let _e472 = f[1u];
    return mix(mix(_e458, _e460, _e462), mix(_e465, _e467, _e469), _e472);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e346 = (*v);
    let _e347 = (*v);
    length2_ = dot(_e346, _e347);
    let _e349 = length2_;
    if (_e349 > 0.00000000000000000001f) {
        let _e351 = (*v);
        let _e352 = length2_;
        local_3 = (_e351 * inverseSqrt(_e352));
    } else {
        let _e355 = (*fallback);
        local_3 = _e355;
    }
    let _e356 = local_3;
    return _e356;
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

    let _e356 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e356);
    let _e360 = unnamed_1.weatherData[2i];
    let _e365 = unnamed_1.weatherData[3i][3u];
    slant = (_e360.xy / vec2(max(_e365, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e369 = i;
        if (_e369 < 8i) {
            let _e371 = i;
            let _e372 = count_1;
            if (_e371 >= _e372) {
                break;
            }
            let _e374 = i;
            let _e379 = unnamed_1.weatherData[(4i + (2i * _e374))];
            lo = _e379.xyz;
            let _e381 = i;
            let _e386 = unnamed_1.weatherData[(5i + (2i * _e381))];
            hi = _e386.xyz;
            let _e389 = lo[1u];
            let _e391 = (*p_1)[1u];
            h = (_e389 - _e391);
            let _e393 = h;
            if (_e393 < 0f) {
                continue;
            }
            let _e395 = (*p_1);
            let _e397 = slant;
            let _e398 = h;
            q = (_e395.xz - (_e397 * _e398));
            let _e402 = q[0u];
            let _e404 = lo[0u];
            let _e407 = hi[0u];
            let _e409 = q[0u];
            let _e413 = q[1u];
            let _e415 = lo[2u];
            let _e418 = hi[2u];
            let _e420 = q[1u];
            inside_1 = min(min((_e402 - _e404), (_e407 - _e409)), min((_e413 - _e415), (_e418 - _e420)));
            let _e424 = h;
            edge = (0.08f + (0.03f * _e424));
            let _e427 = cover;
            let _e428 = edge;
            let _e430 = edge;
            let _e431 = inside_1;
            cover = max(_e427, smoothstep(-(_e428), _e430, _e431));
            continue;
        } else {
            break;
        }
        continuing {
            let _e434 = i;
            i = (_e434 + 1i);
        }
    }
    let _e436 = cover;
    return _e436;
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

    let _e358 = unnamed_1.weatherData[1i][2u];
    flash = _e358;
    let _e359 = flash;
    if (NO_WEATHER || (_e359 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e362 = world;
    param_25 = _e362;
    let _e363 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e364 = surfaceNormal;
    param_26 = _e364;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e365 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e366 = world;
    param_28 = _e366;
    param_29 = _e365;
    param_30 = 0i;
    let _e367 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e363, _e367);
    let _e369 = cover_1;
    open = (1f - (0.75f * _e369));
    let _e372 = flash;
    let _e373 = open;
    let _e377 = unnamed_1.weatherData[3i];
    let _e380 = (*base_1);
    let _e382 = (*metallic);
    let _e385 = (*ao);
    let _e388 = (*n_3)[1u];
    return (((((_e377.xyz * (_e372 * _e373)) * _e380) * (1f - _e382)) * _e385) * (0.35f + (0.65f * max(_e388, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e344 = (*uv_1);
    let _e345 = (*pitch);
    let _e350 = (*pitch);
    return ((vec2(1f) + (_e344 * (_e345 - 2f))) / vec2(_e350));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3772_: bool;

    let _e344 = (*ray);
    a = abs(_e344);
    let _e347 = a[0u];
    let _e349 = a[1u];
    let _e350 = (_e347 >= _e349);
    phi_3772_ = _e350;
    if _e350 {
        let _e352 = a[0u];
        let _e354 = a[2u];
        phi_3772_ = (_e352 >= _e354);
    }
    let _e357 = phi_3772_;
    if _e357 {
        let _e359 = (*ray)[0u];
        return select(1i, 0i, (_e359 >= 0f));
    }
    let _e363 = a[1u];
    let _e365 = a[2u];
    if (_e363 >= _e365) {
        let _e368 = (*ray)[1u];
        return select(3i, 2i, (_e368 >= 0f));
    }
    let _e372 = (*ray)[2u];
    return select(5i, 4i, (_e372 >= 0f));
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

    let _e352 = (*d_1);
    param_31 = _e352;
    let _e353 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e353;
    let _e354 = face;
    if (_e354 < 2i) {
        let _e356 = face;
        if (_e356 == 0i) {
            let _e359 = (*d_1)[2u];
            local_4 = -(_e359);
        } else {
            let _e362 = (*d_1)[2u];
            local_4 = _e362;
        }
        let _e363 = local_4;
        let _e365 = (*d_1)[1u];
        let _e369 = (*d_1)[0u];
        st = (vec2<f32>(_e363, -(_e365)) / vec2(abs(_e369)));
    } else {
        let _e373 = face;
        if (_e373 < 4i) {
            let _e376 = (*d_1)[0u];
            let _e377 = face;
            if (_e377 == 2i) {
                let _e380 = (*d_1)[2u];
                local_5 = _e380;
            } else {
                let _e382 = (*d_1)[2u];
                local_5 = -(_e382);
            }
            let _e384 = local_5;
            let _e387 = (*d_1)[1u];
            st = (vec2<f32>(_e376, _e384) / vec2(abs(_e387)));
        } else {
            let _e391 = face;
            if (_e391 == 4i) {
                let _e394 = (*d_1)[0u];
                local_6 = _e394;
            } else {
                let _e396 = (*d_1)[0u];
                local_6 = -(_e396);
            }
            let _e398 = local_6;
            let _e400 = (*d_1)[1u];
            let _e404 = (*d_1)[2u];
            st = (vec2<f32>(_e398, -(_e400)) / vec2(abs(_e404)));
        }
    }
    let _e408 = face;
    let _e411 = st;
    param_32 = ((_e411 * 0.5f) + vec2(0.5f));
    let _e415 = (*pitch_1);
    param_33 = _e415;
    let _e416 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e408), 0f) + _e416);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e351 = unnamed_1.localLights[0i][2u];
    c_4 = _e351;
    let _e355 = unnamed_1.localLights[0i][3u];
    s = _e355;
    let _e356 = c_4;
    let _e358 = (*direction)[0u];
    let _e360 = s;
    let _e362 = (*direction)[2u];
    let _e366 = (*direction)[1u];
    let _e367 = s;
    let _e369 = (*direction)[0u];
    let _e371 = c_4;
    let _e373 = (*direction)[2u];
    param_34 = vec3<f32>(((_e356 * _e358) - (_e360 * _e362)), _e366, ((_e367 * _e369) + (_e371 * _e373)));
    let _e377 = (*pitch_2);
    param_35 = _e377;
    let _e378 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e378;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e345 = (*face_1);
    let _e346 = (*layer_2);
    let _e351 = (*grid);
    let _e353 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e345 + vec2<f32>(0f, (6f + (8f * _e346)))) / _e351), 0f);
    return _e353.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e349 = (*roughness_1);
    row = (_e349 * 5f);
    let _e351 = (*face_2);
    let _e352 = row;
    let _e354 = (*layer_3);
    lo_1 = (_e351 + vec2<f32>(0f, (floor(_e352) + (8f * _e354))));
    let _e359 = (*face_2);
    let _e360 = row;
    let _e362 = (*layer_3);
    hi_1 = (_e359 + vec2<f32>(0f, (ceil(_e360) + (8f * _e362))));
    let _e367 = lo_1;
    let _e368 = (*grid_1);
    let _e370 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e367 / _e368), 0f);
    let _e372 = hi_1;
    let _e373 = (*grid_1);
    let _e375 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e372 / _e373), 0f);
    let _e377 = row;
    return mix(_e370.xyz, _e375.xyz, vec3(fract(_e377)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e352 = (*i_1);
    let _e357 = unnamed_1.reflectionData[(4i + (2i * _e352))];
    center = _e357.xyz;
    let _e359 = (*i_1);
    let _e364 = unnamed_1.reflectionData[(5i + (2i * _e359))];
    extents = _e364.xyz;
    let _e366 = center;
    let _e367 = extents;
    let _e369 = (*p_2);
    low = ((_e366 - _e367) - _e369);
    let _e371 = center;
    let _e372 = extents;
    let _e374 = (*p_2);
    high = ((_e371 + _e372) - _e374);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e376 = axis;
        if (_e376 < 3i) {
            let _e378 = axis;
            let _e380 = (*r)[_e378];
            if (abs(_e380) >= 0.000001f) {
                let _e383 = t;
                let _e384 = axis;
                let _e386 = low[_e384];
                let _e387 = axis;
                let _e389 = (*r)[_e387];
                let _e391 = axis;
                let _e393 = high[_e391];
                let _e394 = axis;
                let _e396 = (*r)[_e394];
                t = min(_e383, max((_e386 / _e389), (_e393 / _e396)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e400 = axis;
            axis = (_e400 + 1i);
        }
    }
    let _e402 = t;
    if (_e402 < 100000000000000000000000000000f) {
        let _e404 = (*p_2);
        let _e405 = (*r);
        let _e406 = t;
        let _e410 = center;
        local_7 = ((_e404 + (_e405 * max(_e406, 0f))) - _e410);
    } else {
        let _e412 = (*r);
        local_7 = _e412;
    }
    let _e413 = local_7;
    return _e413;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e349 = (*i_2);
    let _e354 = unnamed_1.reflectionData[(4i + (2i * _e349))];
    shape = _e354;
    let _e355 = (*i_2);
    let _e360 = unnamed_1.reflectionData[(5i + (2i * _e355))];
    size = _e360;
    let _e361 = size;
    let _e363 = (*p_3);
    let _e364 = shape;
    inside_2 = (_e361.xyz - abs((_e363 - _e364.xyz)));
    let _e370 = inside_2[0u];
    let _e372 = inside_2[1u];
    let _e374 = inside_2[2u];
    margin = min(_e370, min(_e372, _e374));
    let _e377 = margin;
    if (_e377 <= 0f) {
        return 0f;
    }
    let _e380 = shape[3u];
    if (_e380 > 0f) {
        let _e382 = margin;
        let _e384 = shape[3u];
        local_8 = min((_e382 / _e384), 1f);
    } else {
        local_8 = 1f;
    }
    let _e387 = local_8;
    return _e387;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e345 = (*d_2);
    a_1 = abs(_e345);
    let _e347 = (*d_2);
    let _e350 = a_1[0u];
    let _e352 = a_1[1u];
    let _e355 = a_1[2u];
    p_4 = (_e347.xy / vec2(((_e350 + _e352) + _e355)));
    let _e360 = (*d_2)[2u];
    if (_e360 < 0f) {
        let _e362 = p_4;
        let _e368 = p_4[0u];
        let _e372 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e362.yx)) * vec2<f32>(select(-1f, 1f, (_e368 >= 0f)), select(-1f, 1f, (_e372 >= 0f))));
    }
    let _e377 = p_4;
    return ((_e377 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_4: ptr<function, vec3<f32>>, v_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_2: vec3<i32>;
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
    var light_4: vec3<f32>;
    var total: f32;
    var i_3: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_3: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_41: i32;
    var param_42: i32;
    var param_43: i32;
    var param_44: i32;
    var param_45: i32;
    var param_46: i32;
    var param_47: i32;
    var param_48: i32;

    let _e390 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e390.xyz);
    let _e394 = count_2[0u];
    if (_e394 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e398 = unnamed_1.bakedLight[2i];
    spacing = _e398.xyz;
    let _e400 = count_2;
    last_1 = vec3<f32>((_e400 - vec3(1i)));
    let _e404 = world;
    let _e407 = unnamed_1.bakedLight[1i];
    let _e410 = spacing;
    cell_1 = ((_e404 - _e407.xyz) / _e410);
    let _e412 = cell_1;
    let _e414 = cell_1;
    let _e415 = last_1;
    beyond_1 = max(max(-(_e412), (_e414 - _e415)), vec3<f32>(0f, 0f, 0f));
    let _e420 = beyond_1[0u];
    let _e422 = beyond_1[1u];
    let _e424 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e420, max(_e422, _e424)))), 1f);
    let _e430 = inside_3;
    if (_e430 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e433 = spacing[0u];
    let _e435 = spacing[1u];
    let _e437 = spacing[2u];
    nearest = min(_e433, min(_e435, _e437));
    let _e440 = world;
    let _e441 = (*n_4);
    let _e443 = (*v_1);
    let _e447 = nearest;
    from_ = (_e440 + ((((_e441 * 0.6f) + (_e443 * 0.4f)) * 0.25f) * _e447));
    let _e450 = cell_1;
    let _e452 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e450), vec3<f32>(0f, 0f, 0f), _e452));
    let _e455 = cell_1;
    let _e456 = low_1;
    part = clamp((_e455 - vec3<f32>(_e456)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e463 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e463) / 8i);
    let _e466 = (*n_4);
    across_1 = vec4<f32>(1f, _e466.x, _e466.y, _e466.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e471 = i_3;
        if (_e471 < 8i) {
            let _e473 = i_3;
            let _e475 = i_3;
            let _e479 = i_3;
            corner = vec3<i32>((_e473 & 1i), ((_e475 >> u32(1i)) & 1i), (_e479 >> u32(2i)));
            let _e483 = part;
            let _e486 = part;
            let _e487 = corner;
            share = mix((vec3(1f) - _e483), _e486, vec3<f32>(_e487));
            let _e491 = share[0u];
            let _e493 = share[1u];
            let _e496 = share[2u];
            weight = ((_e491 * _e493) * _e496);
            let _e498 = weight;
            if (_e498 < 0.0001f) {
                continue;
            }
            let _e500 = low_1;
            let _e501 = corner;
            let _e503 = count_2;
            at_3 = min((_e500 + _e501), (_e503 - vec3(1i)));
            let _e508 = at_3[2u];
            let _e510 = count_2[1u];
            let _e513 = at_3[1u];
            let _e516 = count_2[0u];
            let _e519 = at_3[0u];
            index_1 = ((((_e508 * _e510) + _e513) * _e516) + _e519);
            let _e521 = index_1;
            let _e522 = columns_1;
            x_2 = ((_e521 - (i32(floor((f32(_e521) / f32(_e522)))) * _e522)) * 8i);
            let _e534 = unnamed_1.bakedLight[1i][3u];
            let _e536 = index_1;
            let _e537 = columns_1;
            y_2 = (i32(_e534) + ((_e536 / _e537) * 9i));
            let _e543 = unnamed_1.bakedLight[1i];
            let _e545 = at_3;
            let _e547 = spacing;
            probe = (_e543.xyz + (vec3<f32>(_e545) * _e547));
            let _e550 = probe;
            let _e551 = world;
            param_36 = (_e550 - _e551);
            let _e553 = (*n_4);
            param_37 = _e553;
            let _e554 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e555 = (*n_4);
            facing = ((0.5f * dot(_e554, _e555)) + 0.5f);
            let _e559 = facing;
            let _e560 = facing;
            let _e563 = weight;
            weight = (_e563 * ((_e559 * _e560) + 0.05f));
            let _e565 = from_;
            let _e566 = probe;
            away_1 = (_e565 - _e566);
            let _e568 = away_1;
            range = length(_e568);
            let _e570 = x_2;
            let _e572 = y_2;
            let _e578 = away_1;
            param_38 = _e578;
            let _e579 = (*n_4);
            param_39 = _e579;
            let _e580 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e580;
            let _e581 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e570), f32((_e572 + 1i))) + vec2(1f)) + (_e581 * 6f));
            let _e586 = unnamed_1.bakedLight[0i];
            let _e588 = tile;
            let _e590 = textureDimensions(environmentMapTexture, 0i);
            let _e594 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e586.xy + _e588) / vec2<f32>(vec2<i32>(_e590))), 0f);
            moments = _e594.xy;
            let _e596 = range;
            let _e598 = moments[0u];
            if (_e596 > _e598) {
                let _e601 = moments[1u];
                let _e603 = moments[0u];
                let _e605 = moments[0u];
                variance = abs((_e601 - (_e603 * _e605)));
                let _e609 = range;
                let _e611 = moments[0u];
                past = (_e609 - _e611);
                let _e613 = variance;
                let _e614 = variance;
                let _e615 = past;
                let _e616 = past;
                seen = (_e613 / max((_e614 + (_e615 * _e616)), 0.00000001f));
                let _e621 = seen;
                let _e622 = seen;
                let _e624 = seen;
                let _e627 = weight;
                weight = (_e627 * max(((_e621 * _e622) * _e624), 0.0001f));
            }
            let _e629 = x_2;
            param_41 = (_e629 + 3i);
            let _e631 = y_2;
            param_42 = _e631;
            let _e632 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e632.x < 0.5f) {
                let _e635 = weight;
                weight = (_e635 * 0.001f);
            }
            let _e637 = weight;
            let _e638 = x_2;
            param_43 = _e638;
            let _e639 = y_2;
            param_44 = _e639;
            let _e640 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e641 = across_1;
            let _e643 = x_2;
            param_45 = (_e643 + 1i);
            let _e645 = y_2;
            param_46 = _e645;
            let _e646 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e647 = across_1;
            let _e649 = x_2;
            param_47 = (_e649 + 2i);
            let _e651 = y_2;
            param_48 = _e651;
            let _e652 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e653 = across_1;
            let _e658 = light_4;
            light_4 = (_e658 + (max(vec3<f32>(dot(_e640, _e641), dot(_e646, _e647), dot(_e652, _e653)), vec3<f32>(0f, 0f, 0f)) * _e637));
            let _e660 = weight;
            let _e661 = total;
            total = (_e661 + _e660);
            continue;
        } else {
            break;
        }
        continuing {
            let _e663 = i_3;
            i_3 = (_e663 + 1i);
        }
    }
    let _e665 = light_4;
    let _e666 = total;
    let _e669 = (_e665 / vec3(max(_e666, 0.000000000001f)));
    let _e670 = inside_3;
    return vec4<f32>(_e669.x, _e669.y, _e669.z, _e670);
}

fn lightmapLight_u0028_vf3_u003b(n_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_49: i32;
    var param_50: i32;
    var at_4: vec2<f32>;
    var size_1: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;

    chart = 0i;
    let _e358 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e358);
    let _e360 = chart;
    let _e361 = width;
    let _e372 = unnamed_1.bakedLight[2i][3u];
    let _e374 = chart;
    let _e375 = width;
    param_49 = (_e360 - (i32(floor((f32(_e360) / f32(_e361)))) * _e361));
    param_50 = (i32(_e372) + (_e374 / _e375));
    let _e378 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e378;
    let _e381 = unnamed_1.bakedLight[0i];
    let _e383 = place;
    let _e388 = place;
    at_4 = (((_e381.xy + _e383.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e388.zw - vec2(1f))));
    let _e394 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e394));
    let _e397 = at_4;
    let _e398 = size_1;
    let _e400 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e397 / _e398), 0f);
    light_5 = _e400.xyz;
    let _e402 = at_4;
    let _e406 = unnamed_1.bakedLight[0i][3u];
    let _e409 = size_1;
    let _e411 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e402 + vec2<f32>(0f, _e406)) / _e409), 0f);
    from_1 = _e411.xyz;
    let _e413 = from_1;
    let _e414 = surfaceNormal;
    param_51 = _e414;
    let _e415 = (*n_5);
    param_52 = _e415;
    let _e416 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e413, _e416), 0f));
    let _e420 = light_5;
    let _e421 = from_1;
    let _e422 = (*n_5);
    let _e425 = flatLight;
    return (_e420 * clamp(((1f + dot(_e421, _e422)) / _e425), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_7150_: bool;

    phi_7150_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e352 = unnamed_1.bakedLight[0i][2u];
        phi_7150_ = (_e352 < 0.5f);
    }
    let _e355 = phi_7150_;
    if _e355 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e358 = unnamed_1.skyLight[1i];
    let _e359 = _e358.xyz;
    if false {
        let _e364 = (*n_6);
        param_53 = _e364;
        let _e365 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e365.x, _e365.y, _e365.z, 1f);
    } else {
        let _e370 = (*n_6);
        param_54 = _e370;
        let _e371 = (*v_2);
        param_55 = _e371;
        let _e372 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e372;
    }
    let _e373 = local_9;
    return (vec4<f32>(_e359.x, _e359.y, _e359.z, 1f) * _e373);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6643_: bool;

    phi_6643_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e346 = unnamed_1.reflectionData[3i][0u];
        phi_6643_ = (_e346 < 0.5f);
    }
    let _e349 = phi_6643_;
    if _e349 {
        return 1f;
    }
    let _e350 = gl_FragCoord_1;
    let _e353 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e350.xy), 0i);
    return _e353.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e344 = (*ndc_1);
    uv_2 = ((_e344.xy * 0.5f) + vec2(0.5f));
    let _e350 = uv_2[1u];
    uv_2[1u] = (1f - _e350);
    let _e353 = uv_2;
    return _e353;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var fade: f32;
    var reach_1: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_10: f32;
    var last_2: f32;
    var found: f32;
    var k: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_3: f32;
    var param_56: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_57: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_3: vec2<f32>;
    var param_58: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_59: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit: vec2<f32>;
    var c_5: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_60: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_6020_: bool;
    var phi_6027_: bool;
    var phi_6035_: bool;
    var phi_6042_: bool;
    var phi_6200_: bool;
    var phi_6221_: bool;

    let _e401 = unnamed_1.reflectionData[0i];
    settings = _e401;
    let _e404 = unnamed_1.reflectionData[1i];
    history = _e404;
    phi_6020_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e409 = unnamed_1.reflectionData[3i][1u];
        phi_6020_ = (_e409 < 0.5f);
    }
    let _e412 = phi_6020_;
    phi_6027_ = _e412;
    if !(_e412) {
        let _e415 = history[2u];
        phi_6027_ = (_e415 < 0.5f);
    }
    let _e418 = phi_6027_;
    phi_6035_ = _e418;
    if !(_e418) {
        let _e420 = (*roughness_2);
        let _e422 = history[0u];
        phi_6035_ = (_e420 >= _e422);
    }
    let _e425 = phi_6035_;
    phi_6042_ = _e425;
    if !(_e425) {
        let _e428 = settings[0u];
        phi_6042_ = (_e428 <= 0f);
    }
    let _e431 = phi_6042_;
    if _e431 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e432 = (*v_3);
    let _e434 = (*n_7);
    r_1 = reflect(-(_e432), _e434);
    let _e437 = history[0u];
    let _e440 = history[0u];
    let _e441 = (*roughness_2);
    let _e444 = r_1;
    let _e445 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e437), _e440, _e441)) * (1f - smoothstep(0.55f, 0.9f, dot(_e444, _e445))));
    let _e450 = fade;
    if (_e450 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e453 = settings[1u];
    reach_1 = _e453;
    let _e455 = settings[3u];
    thickness = _e455;
    let _e457 = settings[2u];
    steps = i32(_e457);
    let _e460 = unnamed.camera;
    let _e462 = world;
    eyeDistance = distance(_e460.xyz, _e462);
    let _e464 = world;
    let _e465 = (*n_7);
    let _e466 = eyeDistance;
    start = (_e464 + (_e465 * max(0.01f, (0.002f * _e466))));
    let _e473 = unnamed_1.reflectionMatrices[0i];
    let _e474 = start;
    origin = (_e473 * vec4<f32>(_e474.x, _e474.y, _e474.z, 1f));
    let _e482 = unnamed_1.reflectionMatrices[0i];
    let _e483 = r_1;
    along = (_e482 * vec4<f32>(_e483.x, _e483.y, _e483.z, 0f));
    let _e490 = history[1u];
    if (_e490 < 0f) {
        local_10 = 0f;
    } else {
        let _e492 = gl_FragCoord_1;
        let _e495 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e492.xy + vec2((5.588238f * _e495))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e503 = local_10;
    early = _e503;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e504 = k;
        if (_e504 <= 64i) {
            let _e506 = k;
            let _e507 = steps;
            if (_e506 > _e507) {
                break;
            }
            let _e509 = k;
            let _e511 = early;
            let _e513 = steps;
            f_1 = ((f32(_e509) - _e511) / f32(_e513));
            let _e516 = reach_1;
            let _e517 = f_1;
            let _e519 = f_1;
            t_1 = ((_e516 * _e517) * _e519);
            let _e521 = origin;
            let _e522 = along;
            let _e523 = t_1;
            clip = (_e521 + (_e522 * _e523));
            let _e527 = clip[3u];
            if (_e527 <= 0f) {
                break;
            }
            let _e529 = clip;
            let _e532 = clip[3u];
            ndc_2 = (_e529.xyz / vec3(_e532));
            let _e535 = ndc_2;
            let _e539 = any((abs(_e535.xy) > vec2<f32>(1f, 1f)));
            phi_6200_ = _e539;
            if !(_e539) {
                let _e542 = ndc_2[2u];
                phi_6200_ = (_e542 < 0f);
            }
            let _e545 = phi_6200_;
            if _e545 {
                break;
            }
            let _e546 = ndc_2;
            param_56 = _e546;
            let _e547 = historyUV_u0028_vf3_u003b((&param_56));
            let _e548 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e547, 0f);
            d_3 = _e548.x;
            let _e550 = d_3;
            let _e551 = (_e550 > 0f);
            phi_6221_ = _e551;
            if _e551 {
                let _e552 = d_3;
                let _e554 = ndc_2[2u];
                phi_6221_ = (_e552 > _e554);
            }
            let _e557 = phi_6221_;
            if _e557 {
                let _e560 = unnamed_1.reflectionMatrices[1i];
                let _e561 = ndc_2;
                let _e562 = _e561.xy;
                let _e563 = d_3;
                h_1 = (_e560 * vec4<f32>(_e562.x, _e562.y, _e563, 1f));
                let _e569 = unnamed.camera;
                let _e571 = start;
                let _e572 = r_1;
                let _e573 = t_1;
                let _e578 = unnamed.camera;
                let _e580 = h_1;
                let _e583 = h_1[3u];
                gap_1 = (distance(_e569.xyz, (_e571 + (_e572 * _e573))) - distance(_e578.xyz, (_e580.xyz / vec3(_e583))));
                let _e588 = gap_1;
                let _e589 = thickness;
                let _e590 = t_1;
                let _e591 = last_2;
                if (_e588 < (_e589 + (_e590 - _e591))) {
                    let _e595 = t_1;
                    found = _e595;
                    break;
                }
            }
            let _e596 = t_1;
            last_2 = _e596;
            continue;
        } else {
            break;
        }
        continuing {
            let _e597 = k;
            k = (_e597 + 1i);
        }
    }
    let _e599 = found;
    if (_e599 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e601 = last_2;
    lo_2 = _e601;
    let _e602 = found;
    hi_2 = _e602;
    k_1 = 0i;
    loop {
        let _e603 = k_1;
        if (_e603 < 6i) {
            let _e605 = lo_2;
            let _e606 = hi_2;
            mid = (0.5f * (_e605 + _e606));
            let _e609 = origin;
            let _e610 = along;
            let _e611 = mid;
            clip_1 = (_e609 + (_e610 * _e611));
            let _e614 = clip_1;
            let _e617 = clip_1[3u];
            ndc_3 = (_e614.xyz / vec3(_e617));
            let _e620 = ndc_3;
            param_57 = _e620;
            let _e621 = historyUV_u0028_vf3_u003b((&param_57));
            let _e622 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e621, 0f);
            d_4 = _e622.x;
            let _e624 = d_4;
            let _e626 = ndc_3[2u];
            if (_e624 > _e626) {
                let _e628 = mid;
                hi_2 = _e628;
            } else {
                let _e629 = mid;
                lo_2 = _e629;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e630 = k_1;
            k_1 = (_e630 + 1i);
        }
    }
    let _e632 = origin;
    let _e633 = along;
    let _e634 = hi_2;
    clip_2 = (_e632 + (_e633 * _e634));
    let _e637 = clip_2;
    let _e640 = clip_2[3u];
    ndc_4 = (_e637.xyz / vec3(_e640));
    let _e643 = ndc_4;
    param_58 = _e643;
    let _e644 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e644;
    let _e645 = uv_3;
    let _e646 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e645, 0f);
    d_5 = _e646.x;
    let _e648 = d_5;
    if (_e648 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e652 = unnamed_1.reflectionMatrices[1i];
    let _e653 = ndc_4;
    let _e654 = _e653.xy;
    let _e655 = d_5;
    h_2 = (_e652 * vec4<f32>(_e654.x, _e654.y, _e655, 1f));
    let _e660 = h_2;
    let _e663 = h_2[3u];
    hit_1 = (_e660.xyz / vec3(_e663));
    let _e668 = unnamed_1.reflectionMatrices[2i];
    let _e669 = hit_1;
    before = (_e668 * vec4<f32>(_e669.x, _e669.y, _e669.z, 1f));
    let _e676 = before[3u];
    if (_e676 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e678 = before;
    let _e681 = before[3u];
    previous = (_e678.xyz / vec3(_e681));
    let _e684 = previous;
    if any((abs(_e684.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e689 = previous;
    param_59 = _e689;
    let _e690 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e690;
    let _e691 = back;
    let _e692 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e691, 0f);
    pd = _e692.x;
    let _e694 = pd;
    if (_e694 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e698 = unnamed_1.reflectionMatrices[3i];
    let _e699 = previous;
    let _e700 = _e699.xy;
    let _e701 = pd;
    ph = (_e698 * vec4<f32>(_e700.x, _e700.y, _e701, 1f));
    let _e706 = thickness;
    let _e709 = unnamed.camera;
    let _e711 = hit_1;
    tolerance = max((0.5f * _e706), (0.02f * distance(_e709.xyz, _e711)));
    let _e715 = ph;
    let _e718 = ph[3u];
    let _e721 = hit_1;
    let _e723 = tolerance;
    if (distance((_e715.xyz / vec3(_e718)), _e721) > _e723) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e725 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e725));
    let _e728 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e728));
    let _e733 = back;
    let _e734 = size_2;
    let _e737 = limit;
    let _e739 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e733, (vec2(0.5f) / _e734), _e737), 0f);
    c_5 = _e739.xyz;
    let _e741 = (*roughness_2);
    let _e742 = (*roughness_2);
    let _e744 = hi_2;
    let _e747 = unnamed.camera;
    let _e749 = hit_1;
    spread = min((((_e741 * _e742) * _e744) / max(distance(_e747.xyz, _e749), 0.1f)), 0.05f);
    let _e754 = spread;
    let _e756 = size_2[1u];
    if ((_e754 * _e756) >= 1f) {
        let _e759 = spread;
        let _e761 = size_2[1u];
        let _e764 = size_2[0u];
        let _e766 = spread;
        o = vec2<f32>(((_e759 * _e761) / _e764), _e766);
        let _e768 = back;
        let _e769 = o;
        let _e771 = size_2;
        let _e774 = limit;
        let _e776 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e768 + _e769), (vec2(0.5f) / _e771), _e774), 0f);
        let _e778 = c_5;
        c_5 = (_e778 + _e776.xyz);
        let _e780 = back;
        let _e781 = o;
        let _e783 = size_2;
        let _e786 = limit;
        let _e788 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e780 - _e781), (vec2(0.5f) / _e783), _e786), 0f);
        let _e790 = c_5;
        c_5 = (_e790 + _e788.xyz);
        let _e792 = back;
        let _e794 = o[0u];
        let _e796 = o[1u];
        let _e800 = size_2;
        let _e803 = limit;
        let _e805 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e792 + vec2<f32>(_e794, -(_e796))), (vec2(0.5f) / _e800), _e803), 0f);
        let _e807 = c_5;
        c_5 = (_e807 + _e805.xyz);
        let _e809 = back;
        let _e811 = o[0u];
        let _e814 = o[1u];
        let _e817 = size_2;
        let _e820 = limit;
        let _e822 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e809 + vec2<f32>(-(_e811), _e814)), (vec2(0.5f) / _e817), _e820), 0f);
        let _e824 = c_5;
        c_5 = (_e824 + _e822.xyz);
        let _e826 = c_5;
        c_5 = (_e826 * 0.2f);
    }
    let _e829 = surfaceMode[1u];
    if (_e829 < 0.5f) {
        let _e831 = c_5;
        param_60 = _e831;
        let _e832 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e832;
    }
    let _e835 = unnamed.sun[3u];
    let _e837 = c_5;
    c_5 = (_e837 / vec3(max(_e835, 0.000001f)));
    let _e840 = uv_3;
    let _e841 = uv_3;
    let _e845 = back;
    let _e846 = back;
    edge_1 = min(min(_e840, (vec2(1f) - _e841)), min(_e845, (vec2(1f) - _e846)));
    let _e851 = fade;
    let _e853 = edge_1[0u];
    let _e855 = edge_1[1u];
    confidence = (_e851 * smoothstep(0f, 0.06f, min(_e853, _e855)));
    let _e859 = hi_2;
    let _e860 = reach_1;
    let _e864 = confidence;
    confidence = (_e864 * (1f - smoothstep(0.75f, 1f, (_e859 / _e860))));
    let _e866 = c_5;
    let _e867 = max(_e866, vec3<f32>(0f, 0f, 0f));
    let _e868 = confidence;
    let _e870 = settings[0u];
    return vec4<f32>(_e867.x, _e867.y, _e867.z, (_e868 * _e870));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: f32;
    var baked: vec4<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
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
    var r_2: vec3<f32>;
    var prefiltered: vec3<f32>;
    var irradianceOverPi: vec3<f32>;
    var rest: f32;
    var probes: i32;
    var i_4: i32;
    var w: f32;
    var param_66: i32;
    var param_67: vec3<f32>;
    var scale: f32;
    var param_68: i32;
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: f32;
    var param_73: vec2<f32>;
    var param_74: f32;
    var param_75: f32;
    var param_76: vec2<f32>;
    var param_77: vec3<f32>;
    var param_78: f32;
    var param_79: vec2<f32>;
    var param_80: f32;
    var param_81: vec2<f32>;
    var param_82: vec3<f32>;
    var param_83: f32;
    var param_84: vec2<f32>;
    var param_85: f32;
    var param_86: f32;
    var param_87: vec2<f32>;
    var param_88: vec3<f32>;
    var param_89: f32;
    var param_90: vec2<f32>;
    var param_91: f32;
    var param_92: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_93: vec2<f32>;
    var param_94: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e412 = unnamed_1.localLights[0i][1u];
    intensity = _e412;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e413 = (*n_8);
    param_61 = _e413;
    let _e414 = (*v_4);
    param_62 = _e414;
    let _e415 = (*roughness_3);
    param_63 = _e415;
    let _e416 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e416;
    let _e417 = screenOcclusion_u0028_();
    let _e418 = (*ao_1);
    (*ao_1) = (_e418 * _e417);
    let _e420 = (*n_8);
    param_64 = _e420;
    let _e421 = (*v_4);
    param_65 = _e421;
    let _e422 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e422;
    let _e423 = intensity;
    if (_e423 < 0f) {
        let _e425 = baked;
        let _e428 = baked[3u];
        let _e431 = (*base_2);
        let _e433 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e425.xyz, vec3(_e428)) * _e431) * (1f - _e433));
        let _e437 = traced[3u];
        if (_e437 > 0f) {
            let _e439 = (*n_8);
            let _e440 = (*v_4);
            nv = clamp(dot(_e439, _e440), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e443 = (*roughness_3);
            let _e444 = c0_;
            let _e446 = c1_;
            q_1 = ((_e444 * _e443) + _e446);
            let _e449 = q_1[0u];
            let _e451 = q_1[0u];
            let _e453 = nv;
            let _e458 = q_1[0u];
            let _e461 = q_1[1u];
            a004_ = ((min((_e449 * _e451), exp2((-9.28f * _e453))) * _e458) + _e461);
            let _e463 = a004_;
            let _e465 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e463) + _e465.zw);
            let _e468 = traced;
            let _e471 = traced[3u];
            let _e473 = (*base_2);
            let _e474 = (*metallic_1);
            let _e478 = ab[0u];
            let _e481 = ab[1u];
            let _e482 = (*metallic_1);
            let _e488 = (*ao_1);
            (*reflection_1) = (((_e468.xyz * _e471) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e473, vec3(_e474)) * _e478) + vec3((_e481 * mix(1f, 1f, _e482))))) * _e488);
        }
        let _e490 = ambient;
        let _e491 = (*ao_1);
        let _e493 = (*reflection_1);
        return ((_e490 * _e491) + _e493);
    }
    let _e498 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e498, 1f);
    let _e500 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e500));
    let _e503 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e503).x) / 6f);
    let _e511 = unnamed_1.bakedLight[3i][3u];
    if (_e511 > 0f) {
        let _e516 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e516;
        let _e517 = textureDimensions(environmentMapTexture, 0i);
        let _e520 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e517)) / vec2(_e520));
    }
    let _e523 = (*v_4);
    let _e525 = (*n_8);
    r_2 = reflect(-(_e523), _e525);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e530 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e530);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e532 = i_4;
        if (_e532 < 4i) {
            let _e534 = i_4;
            let _e535 = probes;
            let _e537 = rest;
            if ((_e534 >= _e535) || (_e537 <= 0f)) {
                break;
            }
            let _e540 = i_4;
            param_66 = _e540;
            let _e541 = world;
            param_67 = _e541;
            let _e542 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e543 = rest;
            w = min(_e542, _e543);
            let _e545 = w;
            if (_e545 <= 0f) {
                continue;
            }
            let _e547 = w;
            let _e548 = i_4;
            let _e554 = unnamed_1.reflectionData[(5i + (2i * _e548))][3u];
            scale = (_e547 * _e554);
            let _e556 = scale;
            let _e557 = i_4;
            param_68 = _e557;
            let _e558 = world;
            param_69 = _e558;
            let _e559 = r_2;
            param_70 = _e559;
            let _e560 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e560;
            let _e561 = pitch_3;
            param_72 = _e561;
            let _e562 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e563 = i_4;
            param_73 = _e562;
            param_74 = f32((_e563 + 1i));
            let _e566 = (*roughness_3);
            param_75 = _e566;
            let _e567 = grid_2;
            param_76 = _e567;
            let _e568 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e570 = prefiltered;
            prefiltered = (_e570 + (_e568 * _e556));
            let _e572 = scale;
            let _e573 = (*n_8);
            param_77 = _e573;
            let _e574 = pitch_3;
            param_78 = _e574;
            let _e575 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e576 = i_4;
            param_79 = _e575;
            param_80 = f32((_e576 + 1i));
            let _e579 = grid_2;
            param_81 = _e579;
            let _e580 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e582 = irradianceOverPi;
            irradianceOverPi = (_e582 + (_e580 * _e572));
            let _e584 = w;
            let _e585 = rest;
            rest = (_e585 - _e584);
            continue;
        } else {
            break;
        }
        continuing {
            let _e587 = i_4;
            i_4 = (_e587 + 1i);
        }
    }
    let _e589 = rest;
    if (_e589 > 0f) {
        let _e591 = rest;
        let _e592 = intensity;
        let _e594 = r_2;
        param_82 = _e594;
        let _e595 = pitch_3;
        param_83 = _e595;
        let _e596 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e596;
        param_85 = 0f;
        let _e597 = (*roughness_3);
        param_86 = _e597;
        let _e598 = grid_2;
        param_87 = _e598;
        let _e599 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e601 = prefiltered;
        prefiltered = (_e601 + (_e599 * (_e591 * _e592)));
        let _e603 = rest;
        let _e604 = intensity;
        let _e606 = (*n_8);
        param_88 = _e606;
        let _e607 = pitch_3;
        param_89 = _e607;
        let _e608 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e608;
        param_91 = 0f;
        let _e609 = grid_2;
        param_92 = _e609;
        let _e610 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e612 = irradianceOverPi;
        irradianceOverPi = (_e612 + (_e610 * (_e603 * _e604)));
    }
    let _e615 = baked[3u];
    if (_e615 > 0f) {
        let _e617 = baked;
        let _e620 = irradianceOverPi;
        dark = min(1f, (dot(_e617.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e620, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e625 = dark;
        let _e627 = baked[3u];
        let _e629 = prefiltered;
        prefiltered = (_e629 * mix(1f, _e625, _e627));
        let _e631 = irradianceOverPi;
        let _e632 = baked;
        let _e635 = baked[3u];
        irradianceOverPi = mix(_e631, _e632.xyz, vec3(_e635));
    }
    let _e638 = prefiltered;
    let _e639 = traced;
    let _e642 = traced[3u];
    prefiltered = mix(_e638, _e639.xyz, vec3(_e642));
    let _e645 = (*n_8);
    let _e646 = (*v_4);
    let _e649 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e645, _e646), 0f, 1f), _e649);
    let _e651 = pitch_3;
    param_94 = _e651;
    let _e652 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e652;
    let _e653 = lut;
    let _e655 = grid_2;
    let _e657 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e653 + vec2<f32>(0f, 7f)) / _e655), 0f);
    ab_1 = _e657.xy;
    let _e659 = (*base_2);
    let _e660 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e659, vec3(_e660));
    let _e663 = f0_;
    let _e665 = ab_1[0u];
    let _e668 = ab_1[1u];
    let _e669 = (*metallic_1);
    f_2 = ((_e663 * _e665) + vec3((_e668 * mix(1f, 1f, _e669))));
    let _e674 = (*ao_1);
    let _e675 = prefiltered;
    let _e677 = f_2;
    (*reflection_1) = ((_e675 * _e674) * _e677);
    let _e679 = (*reflection_1);
    let _e680 = (*ao_1);
    let _e681 = irradianceOverPi;
    let _e683 = (*base_2);
    let _e685 = (*metallic_1);
    let _e688 = f_2;
    return (_e679 + ((((_e681 * _e680) * _e683) * (1f - _e685)) * (vec3(1f) - _e688)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e349 = (*areaShare);
    (*areaShare) = clamp(_e349, 0.000001f, 0.9999f);
    let _e351 = (*upright);
    let _e352 = (*upright);
    let _e354 = (*areaShare);
    if ((_e351 * _e352) > _e354) {
        let _e356 = (*upright);
        return max(_e356, 0f);
    }
    let _e358 = (*upright);
    let _e359 = (*upright);
    areaSlope = sqrt(max((1f - (_e358 * _e359)), 0.000001f));
    let _e364 = (*areaShare);
    areaCot = sqrt(((1f / _e364) - 1f));
    let _e368 = areaCot;
    let _e370 = (*upright);
    let _e372 = areaSlope;
    areaCut = clamp(((-(_e368) * _e370) / _e372), -1f, 1f);
    let _e375 = areaSlope;
    let _e376 = areaCut;
    let _e377 = areaCut;
    areaChord = (_e375 * sqrt((1f - (_e376 * _e377))));
    let _e382 = (*upright);
    let _e383 = areaCut;
    let _e386 = areaCot;
    let _e387 = areaChord;
    let _e390 = (*areaShare);
    let _e392 = areaChord;
    let _e393 = areaCot;
    areaSum = ((((_e382 * acos(_e383)) - (_e386 * _e387)) * _e390) + atan2(_e392, _e393));
    let _e396 = areaSum;
    let _e397 = (*areaShare);
    return max(0f, (_e396 / (3.1415927f * _e397)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_11: f32;

    let _e347 = (*a_2);
    let _e348 = (*b);
    areaPerp = cross(_e347, _e348);
    let _e350 = areaPerp;
    areaSine = length(_e350);
    let _e352 = areaPerp;
    let _e353 = areaSine;
    if (_e353 > 0.0001f) {
        let _e355 = areaSine;
        let _e356 = (*a_2);
        let _e357 = (*b);
        let _e360 = areaSine;
        local_11 = (atan2(_e355, dot(_e356, _e357)) / _e360);
    } else {
        local_11 = 1f;
    }
    let _e362 = local_11;
    return (_e352 * _e362);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_1: vec3<f32>;
    var c_6: vec3<f32>;
    var d_6: vec3<f32>;
    var total_1: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var local_12: vec3<f32>;

    let _e359 = (*areaCenter);
    let _e360 = (*areaSide);
    let _e362 = (*areaRise);
    a_3 = normalize(((_e359 - _e360) - _e362));
    let _e365 = (*areaCenter);
    let _e366 = (*areaSide);
    let _e368 = (*areaRise);
    b_1 = normalize(((_e365 + _e366) - _e368));
    let _e371 = (*areaCenter);
    let _e372 = (*areaSide);
    let _e374 = (*areaRise);
    c_6 = normalize(((_e371 + _e372) + _e374));
    let _e377 = (*areaCenter);
    let _e378 = (*areaSide);
    let _e380 = (*areaRise);
    d_6 = normalize(((_e377 - _e378) + _e380));
    let _e383 = a_3;
    param_95 = _e383;
    let _e384 = b_1;
    param_96 = _e384;
    let _e385 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
    let _e386 = b_1;
    param_97 = _e386;
    let _e387 = c_6;
    param_98 = _e387;
    let _e388 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_97), (&param_98));
    let _e390 = c_6;
    param_99 = _e390;
    let _e391 = d_6;
    param_100 = _e391;
    let _e392 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    let _e394 = d_6;
    param_101 = _e394;
    let _e395 = a_3;
    param_102 = _e395;
    let _e396 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    total_1 = ((((_e385 + _e388) + _e392) + _e396) * 0.5f);
    let _e399 = total_1;
    let _e400 = (*areaCenter);
    if (dot(_e399, _e400) < 0f) {
        let _e403 = total_1;
        local_12 = -(_e403);
    } else {
        let _e405 = total_1;
        local_12 = _e405;
    }
    let _e406 = local_12;
    return _e406;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_2: f32;
    var local_13: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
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
    var local_14: vec3<f32>;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_15: f32;
    var param_110: f32;
    var param_111: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e395 = (*v_5);
    let _e397 = (*n_9);
    areaMirror = reflect(-(_e395), _e397);
    let _e399 = areaMirror;
    let _e400 = (*areaFacing);
    slant_1 = dot(_e399, _e400);
    let _e402 = (*areaCenter_1);
    let _e403 = (*areaFacing);
    areaAhead = dot(_e402, _e403);
    let _e405 = slant_1;
    if (_e405 < -0.0001f) {
        let _e407 = areaAhead;
        let _e408 = slant_1;
        local_13 = (_e407 / _e408);
    } else {
        let _e410 = (*areaCenter_1);
        local_13 = (10000f * length(_e410));
    }
    let _e413 = local_13;
    reach_2 = _e413;
    let _e414 = areaMirror;
    let _e415 = reach_2;
    let _e417 = (*areaCenter_1);
    areaPoint = ((_e414 * _e415) - _e417);
    let _e419 = (*areaCenter_1);
    let _e420 = (*areaSide_1);
    let _e421 = areaPoint;
    let _e422 = (*areaSide_1);
    let _e424 = (*areaSide_1);
    let _e425 = (*areaSide_1);
    let _e431 = (*areaRise_1);
    let _e432 = areaPoint;
    let _e433 = (*areaRise_1);
    let _e435 = (*areaRise_1);
    let _e436 = (*areaRise_1);
    nearest_1 = ((_e419 + (_e420 * clamp((dot(_e421, _e422) / dot(_e424, _e425)), -1f, 1f))) + (_e431 * clamp((dot(_e432, _e433) / dot(_e435, _e436)), -1f, 1f)));
    let _e442 = nearest_1;
    l = normalize(_e442);
    let _e444 = (*v_5);
    let _e445 = l;
    param_103 = (_e444 + _e445);
    let _e447 = (*n_9);
    param_104 = _e447;
    let _e448 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    h_3 = _e448;
    let _e449 = (*n_9);
    let _e450 = l;
    nl = clamp(dot(_e449, _e450), 0f, 1f);
    let _e453 = (*n_9);
    let _e454 = (*v_5);
    nv_1 = clamp(dot(_e453, _e454), 0f, 1f);
    let _e457 = (*n_9);
    let _e458 = h_3;
    nh = clamp(dot(_e457, _e458), 0f, 1f);
    let _e461 = (*v_5);
    let _e462 = h_3;
    vh = clamp(dot(_e461, _e462), 0f, 1f);
    let _e465 = (*roughness_4);
    let _e466 = (*roughness_4);
    let _e468 = (*roughness_4);
    let _e470 = (*roughness_4);
    a2_ = (((_e465 * _e466) * _e468) * _e470);
    let _e472 = nh;
    let _e473 = nh;
    let _e476 = a2_;
    let _e477 = nh;
    let _e479 = nh;
    f_3 = ((1f - (_e472 * _e473)) + ((_e476 * _e477) * _e479));
    let _e482 = nl;
    let _e483 = nv_1;
    let _e484 = nv_1;
    let _e486 = a2_;
    let _e489 = a2_;
    let _e493 = nv_1;
    let _e494 = nl;
    let _e495 = nl;
    let _e497 = a2_;
    let _e500 = a2_;
    smith = ((_e482 * sqrt((((_e483 * _e484) * (1f - _e486)) + _e489))) + (_e493 * sqrt((((_e494 * _e495) * (1f - _e497)) + _e500))));
    let _e505 = smith;
    if (_e505 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e507 = a2_;
    let _e508 = f_3;
    let _e510 = f_3;
    let _e513 = smith;
    let _e516 = nl;
    areaLobe = (((_e507 / ((3.1415927f * _e508) * _e510)) * (0.5f / _e513)) * _e516);
    let _e518 = areaLobe;
    let _e519 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e518 * _e519), 50f))));
    let _e525 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e525);
    let _e527 = areaRough;
    if (_e527 < 1f) {
        let _e529 = (*v_5);
        let _e530 = (*n_9);
        let _e533 = (*n_9)[0u];
        if (abs(_e533) < 0.9f) {
            let _e536 = (*n_9);
            local_14 = normalize(cross(_e536, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e539 = (*n_9);
            local_14 = normalize(cross(_e539, vec3<f32>(0f, 1f, 0f)));
        }
        param_105 = cross(_e529, _e530);
        let _e542 = local_14;
        param_106 = _e542;
        let _e543 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        areaAcross = _e543;
        let _e544 = (*roughness_4);
        let _e546 = (*roughness_4);
        areaWide = ((2f * _e544) * _e546);
        let _e548 = areaWide;
        let _e549 = nv_1;
        areaNarrow = (_e548 * max(_e549, 0.05f));
        let _e552 = areaAcross;
        let _e553 = areaWide;
        let _e555 = (_e552 / vec3(_e553));
        let _e556 = areaAcross;
        let _e557 = areaMirror;
        let _e559 = areaNarrow;
        let _e561 = (cross(_e556, _e557) / vec3(_e559));
        let _e562 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e555.x, _e555.y, _e555.z), vec3<f32>(_e561.x, _e561.y, _e561.z), vec3<f32>(_e562.x, _e562.y, _e562.z)));
        let _e577 = areaSqueeze;
        let _e578 = (*areaCenter_1);
        let _e580 = areaSqueeze;
        let _e581 = (*areaSide_1);
        let _e583 = areaSqueeze;
        let _e584 = (*areaRise_1);
        param_107 = (_e577 * _e578);
        param_108 = (_e580 * _e581);
        param_109 = (_e583 * _e584);
        let _e586 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_107), (&param_108), (&param_109));
        areaGathered = _e586;
        let _e587 = areaGathered;
        areaShare_1 = length(_e587);
        let _e589 = areaSqueeze;
        let _e590 = l;
        areaToward = (_e589 * _e590);
        let _e592 = areaToward;
        let _e593 = areaToward;
        areaSpread = dot(_e592, _e593);
        let _e596 = areaToward[2u];
        let _e598 = areaWide;
        let _e600 = areaNarrow;
        let _e602 = areaSpread;
        let _e604 = areaSpread;
        areaDensity = (max(_e596, 0f) / ((((3.1415927f * _e598) * _e600) * _e602) * _e604));
        let _e607 = areaShare_1;
        if (_e607 > 0.000000001f) {
            let _e609 = areaShare_1;
            let _e612 = areaGathered[2u];
            let _e613 = areaShare_1;
            let _e615 = areaShare_1;
            param_110 = (_e612 / _e613);
            param_111 = (_e615 / 3.1415927f);
            let _e617 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
            let _e619 = areaLobe;
            let _e620 = areaDensity;
            local_15 = (((_e609 / 3.1415927f) * _e617) * min((_e619 / max(_e620, 0.000000001f)), 1.5f));
        } else {
            local_15 = 0f;
        }
        let _e625 = local_15;
        areaInLobe = _e625;
        let _e626 = areaInLobe;
        let _e627 = areaFilled;
        let _e628 = areaRough;
        areaFilled = mix(_e626, _e627, _e628);
    }
    let _e630 = vh;
    schlick = pow((1f - _e630), 5f);
    let _e633 = schlick;
    let _e638 = (*base_3);
    let _e639 = schlick;
    let _e642 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e633)))), mix(_e638, vec3<f32>(1f, 1f, 1f), vec3(_e639)), vec3(_e642));
    let _e645 = areaFresnel;
    let _e646 = (*highlight);
    let _e647 = areaFilled;
    let _e650 = (*solidAngle);
    return (_e645 * (((_e646 * _e647) * 3.1415927f) / max(_e650, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_5: ptr<function, f32>) -> f32 {
    var k_2: i32;
    var before_1: f32;
    var local_16: f32;
    var local_17: f32;
    var smokeAfter: f32;
    var local_18: f32;

    let _e351 = (*at_5);
    (*at_5) = clamp(_e351, 0f, 8f);
    let _e353 = (*at_5);
    k_2 = min(i32(_e353), 7i);
    let _e356 = k_2;
    if (_e356 == 0i) {
        local_16 = 0f;
    } else {
        let _e358 = k_2;
        if (_e358 <= 4i) {
            let _e360 = k_2;
            let _e363 = (*smokeNear)[(_e360 - 1i)];
            local_17 = _e363;
        } else {
            let _e364 = k_2;
            let _e367 = (*smokeFar)[(_e364 - 5i)];
            local_17 = _e367;
        }
        let _e368 = local_17;
        local_16 = _e368;
    }
    let _e369 = local_16;
    before_1 = _e369;
    let _e370 = k_2;
    if (_e370 < 4i) {
        let _e372 = k_2;
        let _e374 = (*smokeNear)[_e372];
        local_18 = _e374;
    } else {
        let _e375 = k_2;
        let _e378 = (*smokeFar)[(_e375 - 4i)];
        local_18 = _e378;
    }
    let _e379 = local_18;
    smokeAfter = _e379;
    let _e380 = before_1;
    let _e381 = smokeAfter;
    let _e382 = (*at_5);
    let _e383 = k_2;
    return exp(-(mix(_e380, _e381, (_e382 - f32(_e383)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e343 = (*index_2);
    let _e345 = (*index_2);
    let _e349 = textureLoad(localLightDataTexture, vec2<i32>((_e343 & 255i), (_e345 >> u32(8i))), 0i);
    return _e349;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_5: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_6: f32;
    var param_112: i32;
    var param_113: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_19: vec2<f32>;
    var uv_4: vec2<f32>;
    var first_1: vec2<f32>;
    var f_4: vec2<f32>;
    var origin_1: vec2<i32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n_10: i32;
    var smokeStep: vec2<i32>;
    var texel_1: vec2<i32>;
    var share_1: f32;
    var local_20: f32;
    var local_21: f32;
    var param_114: vec4<f32>;
    var param_115: vec4<f32>;
    var param_116: f32;
    var phi_2744_: bool;
    var phi_2763_: bool;

    let _e370 = unnamed_1.localLights[1i][3u];
    let _e372 = (*i_5);
    let _e376 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e370) + (3i * (_e372 - i32(_e376))));
    let _e381 = (*ray_1);
    let _e383 = smokeMore;
    param_112 = (_e383 + 1i);
    let _e385 = lightTexel_u0028_i1_u003b((&param_112));
    let _e388 = smokeMore;
    param_113 = (_e388 + 2i);
    let _e390 = lightTexel_u0028_i1_u003b((&param_113));
    at_6 = ((length(_e381) - _e385.w) * _e390.w);
    let _e393 = at_6;
    if (_e393 <= 0f) {
        return 1f;
    }
    let _e395 = (*ray_1);
    let _e397 = (*ray_1)[0u];
    let _e400 = (*ray_1)[1u];
    let _e404 = (*ray_1)[2u];
    o_1 = (_e395 / vec3(max(((abs(_e397) + abs(_e400)) + abs(_e404)), 0.000000001f)));
    let _e411 = o_1[2u];
    if (_e411 >= 0f) {
        let _e413 = o_1;
        local_19 = _e413.xy;
    } else {
        let _e415 = o_1;
        let _e421 = o_1[0u];
        let _e425 = o_1[1u];
        local_19 = ((vec2(1f) - abs(_e415.yx)) * vec2<f32>(select(-1f, 1f, (_e421 >= 0f)), select(-1f, 1f, (_e425 >= 0f))));
    }
    let _e430 = local_19;
    q_2 = _e430;
    let _e431 = q_2;
    uv_4 = ((((_e431 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e438 = uv_4;
    first_1 = floor(_e438);
    let _e440 = uv_4;
    let _e441 = first_1;
    f_4 = (_e440 - _e441);
    let _e446 = unnamed_1.smokeMap[3i][0u];
    let _e448 = (*smokeSlot);
    let _e461 = unnamed_1.smokeMap[3i][1u];
    let _e463 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e446) + (128i * (_e448 - (i32(floor((f32(_e448) / f32(2i)))) * 2i)))), (i32(_e461) + (64i * (_e463 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_10 = 0i;
    loop {
        let _e468 = n_10;
        if (_e468 < 4i) {
            let _e470 = n_10;
            let _e472 = n_10;
            smokeStep = vec2<i32>((_e470 & 1i), (_e472 >> u32(1i)));
            let _e476 = first_1;
            let _e478 = smokeStep;
            texel_1 = (vec2<i32>(_e476) + _e478);
            let _e481 = smokeStep[0u];
            if (_e481 == 1i) {
                let _e484 = f_4[0u];
                local_20 = _e484;
            } else {
                let _e486 = f_4[0u];
                local_20 = (1f - _e486);
            }
            let _e488 = local_20;
            let _e490 = smokeStep[1u];
            if (_e490 == 1i) {
                let _e493 = f_4[1u];
                local_21 = _e493;
            } else {
                let _e495 = f_4[1u];
                local_21 = (1f - _e495);
            }
            let _e497 = local_21;
            share_1 = (_e488 * _e497);
            let _e500 = texel_1[0u];
            let _e501 = (_e500 < 0i);
            phi_2744_ = _e501;
            if !(_e501) {
                let _e504 = texel_1[0u];
                phi_2744_ = (_e504 > 63i);
            }
            let _e507 = phi_2744_;
            if _e507 {
                let _e509 = texel_1[0u];
                let _e512 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e509, 0i, 63i), (63i - _e512));
            }
            let _e516 = texel_1[1u];
            let _e517 = (_e516 < 0i);
            phi_2763_ = _e517;
            if !(_e517) {
                let _e520 = texel_1[1u];
                phi_2763_ = (_e520 > 63i);
            }
            let _e523 = phi_2763_;
            if _e523 {
                let _e525 = texel_1[0u];
                let _e528 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e525), clamp(_e528, 0i, 63i));
            }
            let _e531 = origin_1;
            let _e532 = texel_1;
            texel_1 = (_e531 + (clamp(_e532, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e536 = share_1;
            let _e537 = texel_1;
            let _e538 = textureLoad(localLightDataTexture, _e537, 0i);
            let _e540 = smokeNear_1;
            smokeNear_1 = (_e540 + (_e538 * _e536));
            let _e542 = share_1;
            let _e543 = texel_1;
            let _e545 = textureLoad(localLightDataTexture, (_e543 + vec2<i32>(1i, 0i)), 0i);
            let _e547 = smokeFar_1;
            smokeFar_1 = (_e547 + (_e545 * _e542));
            continue;
        } else {
            break;
        }
        continuing {
            let _e549 = n_10;
            n_10 = (_e549 + 1i);
        }
    }
    let _e551 = smokeNear_1;
    param_114 = _e551;
    let _e552 = smokeFar_1;
    param_115 = _e552;
    let _e553 = at_6;
    param_116 = _e553;
    let _e554 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_114), (&param_115), (&param_116));
    return _e554;
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_22: f32;

    let _e344 = (*gap_2);
    if (_e344 <= 0f) {
        local_22 = 1f;
    } else {
        let _e346 = (*gap_2);
        let _e348 = lightDepth;
        local_22 = exp((-(_e346) / max(_e348, 0.000001f)));
    }
    let _e352 = local_22;
    return _e352;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e342 = lightDepth;
    return (_e342 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_7: i32;
    var param_117: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;

    let _e351 = unnamed_1.localLights[0i][0u];
    let _e354 = (*tile_1);
    at_7 = ((4i * i32(_e351)) + (4i * _e354));
    let _e357 = at_7;
    param_117 = _e357;
    let _e358 = lightTexel_u0028_i1_u003b((&param_117));
    let _e359 = at_7;
    param_118 = (_e359 + 1i);
    let _e361 = lightTexel_u0028_i1_u003b((&param_118));
    let _e362 = at_7;
    param_119 = (_e362 + 2i);
    let _e364 = lightTexel_u0028_i1_u003b((&param_119));
    let _e365 = at_7;
    param_120 = (_e365 + 3i);
    let _e367 = lightTexel_u0028_i1_u003b((&param_120));
    return mat4x4<f32>(vec4<f32>(_e358.x, _e358.y, _e358.z, _e358.w), vec4<f32>(_e361.x, _e361.y, _e361.z, _e361.w), vec4<f32>(_e364.x, _e364.y, _e364.z, _e364.w), vec4<f32>(_e367.x, _e367.y, _e367.z, _e367.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_23: i32;
    var param_123: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_124: i32;
    var p_5: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_5: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_125: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_1: f32;
    var gap_3: vec4<f32>;
    var a_4: f32;
    var param_126: f32;
    var b_2: f32;
    var param_127: f32;
    var c_7: f32;
    var param_128: f32;
    var d_7: f32;
    var param_129: f32;
    var phi_3978_: bool;
    var phi_3989_: bool;

    let _e391 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e391));
    let _e395 = size_3[0u];
    tile_2 = vec2((_e395 / 6f));
    let _e398 = (*setting);
    slot = (i32(_e398) - 1i);
    let _e402 = size_3[1u];
    let _e404 = tile_2[1u];
    rows = i32(((_e402 / _e404) + 0.5f));
    let _e408 = (*distanceToLight);
    let _e411 = tile_2[0u];
    footprint = ((2f * _e408) / _e411);
    let _e413 = (*shadowSpread);
    let _e414 = footprint;
    footprint = (_e414 * _e413);
    let _e416 = surfaceNormal;
    param_121 = _e416;
    param_122 = vec3<f32>(0f, 1f, 0f);
    let _e417 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_121), (&param_122));
    normal = _e417;
    let _e418 = normal;
    let _e419 = (*l_1);
    nl_1 = dot(_e418, _e419);
    let _e421 = nl_1;
    if (_e421 < 0f) {
        let _e423 = normal;
        normal = -(_e423);
    }
    let _e425 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e425 > 1f));
    let _e428 = world;
    let _e429 = shadowOffset;
    let _e431 = footprint;
    let _e432 = normal;
    let _e433 = nl_1;
    let _e434 = nl_1;
    let _e440 = towardLight;
    let _e441 = (*l_1);
    receiver = ((_e428 + _e429) + (((_e432 * sqrt(max(0f, (1f - (_e433 * _e434))))) + (_e441 * _e440)) * _e431));
    let _e446 = (*spot);
    if _e446 {
        local_23 = 0i;
    } else {
        let _e447 = receiver;
        let _e448 = (*position);
        param_123 = (_e447 - _e448);
        let _e450 = pointFace_u0028_vf3_u003b((&param_123));
        local_23 = _e450;
    }
    let _e451 = local_23;
    face_3 = _e451;
    let _e452 = slot;
    let _e453 = rows;
    let _e455 = face_3;
    let _e457 = slot;
    let _e458 = rows;
    cell_2 = vec2<i32>(((_e452 / _e453) + _e455), (_e457 - (i32(floor((f32(_e457) / f32(_e458)))) * _e458)));
    let _e468 = cell_2[1u];
    let _e471 = cell_2[0u];
    param_124 = ((6i * _e468) + _e471);
    let _e473 = localShadowMatrix_u0028_i1_u003b((&param_124));
    let _e474 = receiver;
    clip_3 = (_e473 * vec4<f32>(_e474.x, _e474.y, _e474.z, 1f));
    let _e481 = clip_3[3u];
    if (_e481 <= 0f) {
        return 1f;
    }
    let _e483 = clip_3;
    let _e486 = clip_3[3u];
    p_5 = (_e483.xyz / vec3(_e486));
    let _e490 = p_5[2u];
    let _e491 = (_e490 < 0f);
    phi_3978_ = _e491;
    if !(_e491) {
        let _e494 = p_5[2u];
        phi_3978_ = (_e494 > 1f);
    }
    let _e497 = phi_3978_;
    phi_3989_ = _e497;
    if !(_e497) {
        let _e499 = p_5;
        phi_3989_ = any((abs(_e499.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e505 = phi_3989_;
    if _e505 {
        return 1f;
    }
    let _e506 = p_5;
    uv_5 = ((_e506.xy * 0.5f) + vec2(0.5f));
    let _e512 = uv_5[1u];
    uv_5[1u] = (1f - _e512);
    let _e515 = uv_5;
    let _e516 = tile_2;
    texel_2 = ((_e515 * _e516) - vec2(0.5f));
    let _e520 = texel_2;
    first_2 = (floor(_e520) + vec2(0.5f));
    let _e524 = tile_2;
    let _e525 = cell_2;
    origin_2 = (_e524 * vec2<f32>(_e525));
    let _e528 = origin_2;
    let _e529 = first_2;
    let _e530 = tile_2;
    let _e535 = size_3;
    lo_3 = ((_e528 + clamp(_e529, vec2<f32>(0.5f, 0.5f), (_e530 - vec2(0.5f)))) / _e535);
    let _e537 = origin_2;
    let _e538 = first_2;
    let _e541 = tile_2;
    let _e546 = size_3;
    hi_3 = ((_e537 + clamp((_e538 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e541 - vec2(0.5f)))) / _e546);
    let _e548 = texel_2;
    f_5 = fract(_e548);
    let _e551 = p_5[2u];
    z = (_e551 - 0.0000005f);
    let _e553 = lo_3;
    let _e554 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e553, 0f);
    let _e557 = hi_3[0u];
    let _e559 = lo_3[1u];
    let _e561 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e557, _e559), 0f);
    let _e564 = lo_3[0u];
    let _e566 = hi_3[1u];
    let _e568 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e564, _e566), 0f);
    let _e570 = hi_3;
    let _e571 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e570, 0f);
    storedDepth = vec4<f32>(_e554.x, _e561.x, _e568.x, _e571.x);
    let _e574 = entersSurface_u0028_();
    lightEnters = _e574;
    let _e575 = lightEnters;
    if _e575 {
        let _e577 = cell_2[1u];
        let _e580 = cell_2[0u];
        param_125 = ((6i * _e577) + _e580);
        let _e582 = localShadowMatrix_u0028_i1_u003b((&param_125));
        m = _e582;
        let _e585 = m[0][2u];
        let _e588 = m[1][2u];
        let _e591 = m[2][2u];
        alongZ = vec3<f32>(_e585, _e588, _e591);
        let _e595 = m[0][3u];
        let _e598 = m[1][3u];
        let _e601 = m[2][3u];
        alongW = vec3<f32>(_e595, _e598, _e601);
        let _e603 = alongZ;
        let _e604 = alongW;
        let _e606 = alongW;
        let _e607 = alongW;
        slope = (dot(_e603, _e604) / dot(_e606, _e607));
        let _e612 = m[3][2u];
        let _e613 = slope;
        let _e616 = m[3][3u];
        start_1 = (_e612 - (_e613 * _e616));
        let _e620 = clip_3[3u];
        let _e621 = start_1;
        let _e622 = storedDepth;
        let _e623 = slope;
        gap_3 = (vec4(_e620) - (vec4(_e621) / min((_e622 - vec4(_e623)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e632 = gap_3[0u];
        param_126 = _e632;
        let _e633 = pastOccluder_u0028_f1_u003b((&param_126));
        a_4 = _e633;
        let _e635 = gap_3[1u];
        param_127 = _e635;
        let _e636 = pastOccluder_u0028_f1_u003b((&param_127));
        b_2 = _e636;
        let _e638 = gap_3[2u];
        param_128 = _e638;
        let _e639 = pastOccluder_u0028_f1_u003b((&param_128));
        c_7 = _e639;
        let _e641 = gap_3[3u];
        param_129 = _e641;
        let _e642 = pastOccluder_u0028_f1_u003b((&param_129));
        d_7 = _e642;
    } else {
        let _e643 = z;
        let _e645 = storedDepth[0u];
        a_4 = step(_e643, _e645);
        let _e647 = z;
        let _e649 = storedDepth[1u];
        b_2 = step(_e647, _e649);
        let _e651 = z;
        let _e653 = storedDepth[2u];
        c_7 = step(_e651, _e653);
        let _e655 = z;
        let _e657 = storedDepth[3u];
        d_7 = step(_e655, _e657);
    }
    let _e659 = a_4;
    let _e660 = b_2;
    let _e662 = f_5[0u];
    let _e664 = c_7;
    let _e665 = d_7;
    let _e667 = f_5[0u];
    let _e670 = f_5[1u];
    let _e672 = (*setting);
    return mix(mix(mix(_e659, _e660, _e662), mix(_e664, _e665, _e667), _e670), 1f, fract(_e672));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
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
    var local_24: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e366 = (*v_6);
    let _e367 = (*l_2);
    param_130 = (_e366 + _e367);
    let _e369 = (*n_11);
    param_131 = _e369;
    let _e370 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    h_4 = _e370;
    let _e371 = (*n_11);
    let _e372 = (*l_2);
    nl_2 = clamp(dot(_e371, _e372), 0f, 1f);
    let _e375 = (*n_11);
    let _e376 = (*v_6);
    nv_2 = clamp(dot(_e375, _e376), 0f, 1f);
    let _e379 = (*n_11);
    let _e380 = h_4;
    nh_1 = clamp(dot(_e379, _e380), 0f, 1f);
    let _e383 = (*v_6);
    let _e384 = h_4;
    vh_1 = clamp(dot(_e383, _e384), 0f, 1f);
    let _e387 = (*roughness_5);
    let _e388 = (*roughness_5);
    alpha = (_e387 * _e388);
    let _e390 = alpha;
    let _e391 = alpha;
    a2_1 = (_e390 * _e391);
    let _e393 = nh_1;
    let _e394 = nh_1;
    let _e397 = a2_1;
    let _e398 = nh_1;
    let _e400 = nh_1;
    f_6 = ((1f - (_e393 * _e394)) + ((_e397 * _e398) * _e400));
    let _e403 = a2_1;
    let _e404 = f_6;
    let _e406 = f_6;
    distribution = (_e403 / ((3.1415927f * _e404) * _e406));
    let _e409 = nl_2;
    let _e410 = nv_2;
    let _e411 = nv_2;
    let _e413 = a2_1;
    let _e416 = a2_1;
    let _e420 = nv_2;
    let _e421 = nl_2;
    let _e422 = nl_2;
    let _e424 = a2_1;
    let _e427 = a2_1;
    smith_1 = ((_e409 * sqrt((((_e410 * _e411) * (1f - _e413)) + _e416))) + (_e420 * sqrt((((_e421 * _e422) * (1f - _e424)) + _e427))));
    let _e432 = smith_1;
    if (_e432 > 0f) {
        let _e434 = (*highlight_1);
        let _e435 = distribution;
        let _e437 = smith_1;
        local_24 = ((_e434 * _e435) * (0.5f / _e437));
    } else {
        local_24 = 0f;
    }
    let _e440 = local_24;
    specular = _e440;
    let _e441 = vh_1;
    schlick_1 = pow((1f - _e441), 5f);
    let _e444 = (*base_4);
    let _e447 = specular;
    let _e449 = schlick_1;
    dielectric = mix((_e444 / vec3(3.1415927f)), vec3(_e447), vec3((1f * (0.04f + (0.96f * _e449)))));
    let _e455 = (*base_4);
    let _e456 = schlick_1;
    let _e459 = specular;
    metal = (mix(_e455, vec3<f32>(1f, 1f, 1f), vec3(_e456)) * _e459);
    let _e461 = nl_2;
    let _e463 = dielectric;
    let _e464 = metal;
    let _e465 = (*metallic_3);
    return (mix(_e463, _e464, vec3(_e465)) * (3.1415927f * _e461));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e346 = (*scatter)[0u];
    let _e348 = (*scatter)[1u];
    let _e350 = (*scatter)[2u];
    mostScatter = max(_e346, max(_e348, _e350));
    let _e353 = (*shadow_1);
    let _e356 = mostScatter;
    let _e357 = (*scatter);
    return pow(vec3(max(_e353, 0.00001f)), clamp((vec3(_e356) / max(_e357, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_134: vec3<f32>;
    var param_135: f32;
    var param_136: f32;
    var param_137: f32;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;

    let _e364 = (*v_7);
    let _e365 = (*l_3);
    param_132 = (_e364 + _e365);
    let _e367 = (*n_12);
    param_133 = _e367;
    let _e368 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    h_5 = _e368;
    let _e369 = (*n_12);
    let _e370 = (*l_3);
    let _e373 = (*smoothNormal);
    let _e374 = (*l_3);
    let _e377 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e369, _e370)), vec3(dot(_e373, _e374)), min((_e377 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e381 = facing_1;
    let _e382 = (*scatter_1);
    let _e384 = (*scatter_1);
    wrapLight = clamp(((_e381 + _e382) / (vec3(1f) + _e384)), vec3(0f), vec3(1f));
    let _e391 = wrapLight;
    let _e393 = (*scatter_1);
    let _e397 = (*scatter_1);
    let _e401 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e391, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e393)) * (vec3(2f) + _e397)) / (vec3(2f) + (_e401 * 2f)));
    let _e406 = (*v_7);
    let _e407 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e406, _e407), 0f, 1f)), 5f))));
    let _e415 = (*base_5);
    let _e416 = fresnel;
    let _e419 = wrapDiffuse;
    param_134 = vec3<f32>(0f, 0f, 0f);
    param_135 = 0f;
    let _e421 = (*roughness_6);
    param_136 = _e421;
    let _e422 = (*highlight_2);
    param_137 = _e422;
    let _e423 = (*n_12);
    param_138 = _e423;
    let _e424 = (*v_7);
    param_139 = _e424;
    let _e425 = (*l_3);
    param_140 = _e425;
    let _e426 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_134), (&param_135), (&param_136), (&param_137), (&param_138), (&param_139), (&param_140));
    return (((_e415 * (1f - _e416)) * _e419) + _e426);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e344 = (*width_1);
    let _e346 = (*offset);
    let _e348 = (*offset);
    let _e350 = (*width_1);
    let _e351 = (*width_1);
    return ((0.3989423f / _e344) * exp((((-0.5f * _e346) * _e348) / (_e350 * _e351))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_3: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var light_6: vec3<f32>;
    var param_141: f32;
    var param_142: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_143: f32;
    var param_144: f32;
    var edge_2: f32;
    var param_145: f32;
    var param_146: f32;
    var facing_2: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e378 = (*highlight_3);
    (*highlight_3) = (_e378 * 1f);
    let _e380 = (*t_2);
    let _e381 = (*l_4);
    sinL = clamp(dot(_e380, _e381), -1f, 1f);
    let _e384 = (*t_2);
    let _e385 = (*v_8);
    sinV = clamp(dot(_e384, _e385), -1f, 1f);
    let _e388 = sinV;
    let _e390 = sinL;
    cosD = cos((0.5f * abs((asin(_e388) - asin(_e390)))));
    let _e396 = (*l_4);
    let _e397 = sinL;
    let _e398 = (*t_2);
    lAcross = (_e396 - (_e398 * _e397));
    let _e401 = (*v_8);
    let _e402 = sinV;
    let _e403 = (*t_2);
    vAcross = (_e401 - (_e403 * _e402));
    let _e406 = lAcross;
    let _e407 = vAcross;
    let _e409 = lAcross;
    let _e410 = lAcross;
    let _e412 = vAcross;
    let _e413 = vAcross;
    cosPhi = (dot(_e406, _e407) * inverseSqrt(((dot(_e409, _e410) * dot(_e412, _e413)) + 0.000001f)));
    let _e419 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e419)), 0f, 1f));
    let _e424 = (*roughness_7);
    let _e425 = (*roughness_7);
    width_2 = max((_e424 * _e425), 0.03f);
    let _e430 = unnamed.drawFiber[1u];
    scaleLean = _e430;
    let _e431 = sinL;
    let _e432 = sinV;
    sinSum = (_e431 + _e432);
    let _e434 = (*v_8);
    let _e435 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e434, _e435))), 0f, 1f))), 5f);
    let _e443 = (*base_6);
    hairPigment = clamp(_e443, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e445 = (*highlight_3);
    let _e446 = sinSum;
    let _e447 = scaleLean;
    let _e450 = width_2;
    param_141 = _e450;
    param_142 = (_e446 + (2f * _e447));
    let _e451 = strandLobe_u0028_f1_u003b_f1_u003b((&param_141), (&param_142));
    let _e454 = cosHalf;
    let _e456 = grazeWeight;
    light_6 = vec3(((((_e445 * _e451) * 0.25f) * _e454) * (0.0465f + (0.9535f * _e456))));
    let _e461 = cosD;
    let _e463 = cosD;
    bentIndex = ((1.19f / _e461) + (0.36f * _e463));
    let _e466 = cosPhi;
    let _e469 = bentIndex;
    let _e472 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e466)) / _e469)) * _e472);
    let _e474 = cosD;
    let _e475 = h_6;
    let _e476 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e474 * sqrt(clamp((1f - (_e475 * _e476)), 0f, 1f)))), 5f))));
    let _e487 = hairPigment;
    let _e488 = h_6;
    let _e489 = h_6;
    let _e491 = bentIndex;
    let _e492 = bentIndex;
    let _e499 = cosD;
    passOnce = pow(_e487, vec3(((0.5f * sqrt(clamp((1f - ((_e488 * _e489) / (_e491 * _e492))), 0f, 1f))) / _e499)));
    let _e505 = unnamed.drawFiber[0u];
    let _e506 = width_2;
    let _e508 = sinSum;
    let _e509 = scaleLean;
    param_143 = (0.5f * _e506);
    param_144 = (_e508 - _e509);
    let _e511 = strandLobe_u0028_f1_u003b_f1_u003b((&param_143), (&param_144));
    let _e513 = cosPhi;
    let _e518 = passIn;
    let _e520 = passIn;
    let _e522 = passOnce;
    let _e524 = light_6;
    light_6 = (_e524 + (_e522 * ((((_e505 * _e511) * exp(((-3.65f * _e513) - 3.98f))) * _e518) * _e520)));
    let _e526 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e526)), 5f))));
    let _e533 = (*highlight_3);
    let _e534 = width_2;
    let _e536 = sinSum;
    let _e537 = scaleLean;
    param_145 = (2f * _e534);
    param_146 = (_e536 - (4f * _e537));
    let _e540 = strandLobe_u0028_f1_u003b_f1_u003b((&param_145), (&param_146));
    let _e542 = cosPhi;
    let _e547 = edge_2;
    let _e549 = edge_2;
    let _e551 = edge_2;
    let _e554 = hairPigment;
    let _e555 = cosD;
    let _e560 = light_6;
    light_6 = (_e560 + (pow(_e554, vec3((0.8f / _e555))) * (((((_e533 * _e540) * exp(((17f * _e542) - 16.78f))) * _e547) * _e549) * (1f - _e551))));
    let _e562 = vAcross;
    param_147 = _e562;
    let _e563 = (*v_8);
    param_148 = _e563;
    let _e564 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    facing_2 = _e564;
    let _e565 = facing_2;
    let _e566 = (*l_4);
    wrapLight_1 = clamp(((dot(_e565, _e566) + 1f) * 0.25f), 0f, 1f);
    let _e571 = hairPigment;
    pigmentLuma = max(dot(_e571, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e574 = hairPigment;
    let _e576 = wrapLight_1;
    let _e580 = hairPigment;
    let _e581 = pigmentLuma;
    let _e584 = (*shadow_2);
    let _e589 = light_6;
    light_6 = (_e589 + (((sqrt(_e574) * _e576) / vec3(3.1415927f)) * pow((_e580 / vec3(_e581)), vec3((1f - _e584)))));
    let _e591 = light_6;
    return (max(_e591, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_6: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_3: f32;
    var count_3: f32;
    var size_4: f32;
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
    var local_25: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_9: f32;
    var lightEnters_1: bool;
    var offset_1: vec2<f32>;
    var q_3: vec2<f32>;
    var plane: f32;
    var d_8: f32;
    var local_26: f32;
    var param_149: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_9: f32;
    var local_27: f32;
    var param_150: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_10: f32;
    var local_28: f32;
    var param_151: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_11: f32;
    var local_29: f32;
    var param_152: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_12: f32;
    var local_30: f32;
    var param_153: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_13: f32;
    var local_31: f32;
    var param_154: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_14: f32;
    var local_32: f32;
    var param_155: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_15: f32;
    var local_33: f32;
    var param_156: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_16: f32;
    var local_34: f32;
    var param_157: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_17: f32;
    var local_35: f32;
    var param_158: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_18: f32;
    var local_36: f32;
    var param_159: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_19: f32;
    var local_37: f32;
    var param_160: f32;

    let _e439 = (*i_6);
    let _e442 = unnamed_1.cascadeTexels[_e439];
    texel_3 = _e442;
    let _e445 = unnamed_1.cascadeView[3u];
    count_3 = _e445;
    let _e446 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e446).y);
    let _e452 = unnamed_1.cascadeSettings[1u];
    let _e453 = texel_3;
    let _e454 = size_4;
    let _e457 = size_4;
    radius = max((_e452 / (_e453 * _e454)), (1.5f / _e457));
    let _e460 = (*i_6);
    let _e463 = unnamed_1.cascadeMatrices[_e460];
    m_1 = _e463;
    let _e464 = m_1;
    let _e465 = (*p_6);
    let _e466 = (*n_13);
    let _e467 = texel_3;
    let _e470 = (_e465 + (_e466 * (1.4f * _e467)));
    c_8 = (_e464 * vec4<f32>(_e470.x, _e470.y, _e470.z, 1f));
    let _e476 = m_1;
    let _e477 = (*dpdx_);
    ex = (_e476 * vec4<f32>(_e477.x, _e477.y, _e477.z, 0f)).xyz;
    let _e484 = m_1;
    let _e485 = (*dpdy_);
    ey = (_e484 * vec4<f32>(_e485.x, _e485.y, _e485.z, 0f)).xyz;
    let _e492 = ex;
    ux = (_e492.xy * 0.5f);
    let _e495 = ey;
    uy = (_e495.xy * 0.5f);
    let _e498 = c_8;
    uv_6 = ((_e498.xy * 0.5f) + vec2(0.5f));
    let _e504 = uv_6[1u];
    uv_6[1u] = (1f - _e504);
    let _e508 = ux[1u];
    ux[1u] = -(_e508);
    let _e512 = uy[1u];
    uy[1u] = -(_e512);
    let _e516 = ux[0u];
    let _e518 = uy[1u];
    let _e521 = ux[1u];
    let _e523 = uy[0u];
    det = ((_e516 * _e518) - (_e521 * _e523));
    let _e526 = det;
    if (abs(_e526) > 0.00000000000001f) {
        let _e530 = ex[2u];
        let _e532 = uy[1u];
        let _e535 = ey[2u];
        let _e537 = ux[1u];
        let _e541 = ey[2u];
        let _e543 = ux[0u];
        let _e546 = ex[2u];
        let _e548 = uy[0u];
        let _e552 = det;
        local_25 = (vec2<f32>(((_e530 * _e532) - (_e535 * _e537)), ((_e541 * _e543) - (_e546 * _e548))) / vec2(_e552));
    } else {
        local_25 = vec2<f32>(0f, 0f);
    }
    let _e555 = local_25;
    slope_1 = _e555;
    let _e556 = radius;
    let _e558 = texel_3;
    let _e560 = size_4;
    let _e562 = (*i_6);
    let _e565 = unnamed_1.cascadeDepths[_e562];
    limit_1 = ((((4f * _e556) * _e558) * _e560) / _e565);
    let _e568 = c_8[2u];
    let _e569 = texel_3;
    let _e571 = (*i_6);
    let _e574 = unnamed_1.cascadeDepths[_e571];
    let _e577 = slope_1;
    let _e579 = size_4;
    let _e581 = limit_1;
    z_1 = ((_e568 - ((0.6f * _e569) / _e574)) - min((length(_e577) / _e579), _e581));
    let _e584 = size_4;
    lo_4 = vec2((0.5f / _e584));
    let _e587 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e587);
    v_9 = 0f;
    let _e589 = entersSurface_u0028_();
    lightEnters_1 = _e589;
    let _e590 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e590);
    let _e592 = uv_6;
    let _e593 = offset_1;
    let _e595 = lo_4;
    let _e596 = hi_4;
    q_3 = clamp((_e592 + _e593), _e595, _e596);
    let _e598 = z_1;
    let _e599 = slope_1;
    let _e600 = offset_1;
    let _e602 = limit_1;
    let _e604 = limit_1;
    plane = (_e598 + clamp(dot(_e599, _e600), -(_e602), _e604));
    let _e607 = (*i_6);
    let _e610 = q_3[0u];
    let _e612 = count_3;
    let _e615 = q_3[1u];
    let _e617 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e607) + _e610) / _e612), _e615), 0f);
    d_8 = _e617.x;
    let _e619 = lightEnters_1;
    if _e619 {
        let _e620 = plane;
        let _e621 = d_8;
        let _e623 = (*i_6);
        let _e626 = unnamed_1.cascadeDepths[_e623];
        param_149 = ((_e620 - _e621) * _e626);
        let _e628 = pastOccluder_u0028_f1_u003b((&param_149));
        local_26 = _e628;
    } else {
        let _e629 = plane;
        let _e630 = d_8;
        local_26 = step(_e629, _e630);
    }
    let _e632 = local_26;
    let _e633 = v_9;
    v_9 = (_e633 + _e632);
    let _e635 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e635);
    let _e637 = uv_6;
    let _e638 = offset_2;
    let _e640 = lo_4;
    let _e641 = hi_4;
    q_4 = clamp((_e637 + _e638), _e640, _e641);
    let _e643 = z_1;
    let _e644 = slope_1;
    let _e645 = offset_2;
    let _e647 = limit_1;
    let _e649 = limit_1;
    plane_1 = (_e643 + clamp(dot(_e644, _e645), -(_e647), _e649));
    let _e652 = (*i_6);
    let _e655 = q_4[0u];
    let _e657 = count_3;
    let _e660 = q_4[1u];
    let _e662 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e652) + _e655) / _e657), _e660), 0f);
    d_9 = _e662.x;
    let _e664 = lightEnters_1;
    if _e664 {
        let _e665 = plane_1;
        let _e666 = d_9;
        let _e668 = (*i_6);
        let _e671 = unnamed_1.cascadeDepths[_e668];
        param_150 = ((_e665 - _e666) * _e671);
        let _e673 = pastOccluder_u0028_f1_u003b((&param_150));
        local_27 = _e673;
    } else {
        let _e674 = plane_1;
        let _e675 = d_9;
        local_27 = step(_e674, _e675);
    }
    let _e677 = local_27;
    let _e678 = v_9;
    v_9 = (_e678 + _e677);
    let _e680 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e680);
    let _e682 = uv_6;
    let _e683 = offset_3;
    let _e685 = lo_4;
    let _e686 = hi_4;
    q_5 = clamp((_e682 + _e683), _e685, _e686);
    let _e688 = z_1;
    let _e689 = slope_1;
    let _e690 = offset_3;
    let _e692 = limit_1;
    let _e694 = limit_1;
    plane_2 = (_e688 + clamp(dot(_e689, _e690), -(_e692), _e694));
    let _e697 = (*i_6);
    let _e700 = q_5[0u];
    let _e702 = count_3;
    let _e705 = q_5[1u];
    let _e707 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e697) + _e700) / _e702), _e705), 0f);
    d_10 = _e707.x;
    let _e709 = lightEnters_1;
    if _e709 {
        let _e710 = plane_2;
        let _e711 = d_10;
        let _e713 = (*i_6);
        let _e716 = unnamed_1.cascadeDepths[_e713];
        param_151 = ((_e710 - _e711) * _e716);
        let _e718 = pastOccluder_u0028_f1_u003b((&param_151));
        local_28 = _e718;
    } else {
        let _e719 = plane_2;
        let _e720 = d_10;
        local_28 = step(_e719, _e720);
    }
    let _e722 = local_28;
    let _e723 = v_9;
    v_9 = (_e723 + _e722);
    let _e725 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e725);
    let _e727 = uv_6;
    let _e728 = offset_4;
    let _e730 = lo_4;
    let _e731 = hi_4;
    q_6 = clamp((_e727 + _e728), _e730, _e731);
    let _e733 = z_1;
    let _e734 = slope_1;
    let _e735 = offset_4;
    let _e737 = limit_1;
    let _e739 = limit_1;
    plane_3 = (_e733 + clamp(dot(_e734, _e735), -(_e737), _e739));
    let _e742 = (*i_6);
    let _e745 = q_6[0u];
    let _e747 = count_3;
    let _e750 = q_6[1u];
    let _e752 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e742) + _e745) / _e747), _e750), 0f);
    d_11 = _e752.x;
    let _e754 = lightEnters_1;
    if _e754 {
        let _e755 = plane_3;
        let _e756 = d_11;
        let _e758 = (*i_6);
        let _e761 = unnamed_1.cascadeDepths[_e758];
        param_152 = ((_e755 - _e756) * _e761);
        let _e763 = pastOccluder_u0028_f1_u003b((&param_152));
        local_29 = _e763;
    } else {
        let _e764 = plane_3;
        let _e765 = d_11;
        local_29 = step(_e764, _e765);
    }
    let _e767 = local_29;
    let _e768 = v_9;
    v_9 = (_e768 + _e767);
    let _e770 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e770);
    let _e772 = uv_6;
    let _e773 = offset_5;
    let _e775 = lo_4;
    let _e776 = hi_4;
    q_7 = clamp((_e772 + _e773), _e775, _e776);
    let _e778 = z_1;
    let _e779 = slope_1;
    let _e780 = offset_5;
    let _e782 = limit_1;
    let _e784 = limit_1;
    plane_4 = (_e778 + clamp(dot(_e779, _e780), -(_e782), _e784));
    let _e787 = (*i_6);
    let _e790 = q_7[0u];
    let _e792 = count_3;
    let _e795 = q_7[1u];
    let _e797 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e787) + _e790) / _e792), _e795), 0f);
    d_12 = _e797.x;
    let _e799 = lightEnters_1;
    if _e799 {
        let _e800 = plane_4;
        let _e801 = d_12;
        let _e803 = (*i_6);
        let _e806 = unnamed_1.cascadeDepths[_e803];
        param_153 = ((_e800 - _e801) * _e806);
        let _e808 = pastOccluder_u0028_f1_u003b((&param_153));
        local_30 = _e808;
    } else {
        let _e809 = plane_4;
        let _e810 = d_12;
        local_30 = step(_e809, _e810);
    }
    let _e812 = local_30;
    let _e813 = v_9;
    v_9 = (_e813 + _e812);
    let _e815 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e815);
    let _e817 = uv_6;
    let _e818 = offset_6;
    let _e820 = lo_4;
    let _e821 = hi_4;
    q_8 = clamp((_e817 + _e818), _e820, _e821);
    let _e823 = z_1;
    let _e824 = slope_1;
    let _e825 = offset_6;
    let _e827 = limit_1;
    let _e829 = limit_1;
    plane_5 = (_e823 + clamp(dot(_e824, _e825), -(_e827), _e829));
    let _e832 = (*i_6);
    let _e835 = q_8[0u];
    let _e837 = count_3;
    let _e840 = q_8[1u];
    let _e842 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e832) + _e835) / _e837), _e840), 0f);
    d_13 = _e842.x;
    let _e844 = lightEnters_1;
    if _e844 {
        let _e845 = plane_5;
        let _e846 = d_13;
        let _e848 = (*i_6);
        let _e851 = unnamed_1.cascadeDepths[_e848];
        param_154 = ((_e845 - _e846) * _e851);
        let _e853 = pastOccluder_u0028_f1_u003b((&param_154));
        local_31 = _e853;
    } else {
        let _e854 = plane_5;
        let _e855 = d_13;
        local_31 = step(_e854, _e855);
    }
    let _e857 = local_31;
    let _e858 = v_9;
    v_9 = (_e858 + _e857);
    let _e860 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e860);
    let _e862 = uv_6;
    let _e863 = offset_7;
    let _e865 = lo_4;
    let _e866 = hi_4;
    q_9 = clamp((_e862 + _e863), _e865, _e866);
    let _e868 = z_1;
    let _e869 = slope_1;
    let _e870 = offset_7;
    let _e872 = limit_1;
    let _e874 = limit_1;
    plane_6 = (_e868 + clamp(dot(_e869, _e870), -(_e872), _e874));
    let _e877 = (*i_6);
    let _e880 = q_9[0u];
    let _e882 = count_3;
    let _e885 = q_9[1u];
    let _e887 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e877) + _e880) / _e882), _e885), 0f);
    d_14 = _e887.x;
    let _e889 = lightEnters_1;
    if _e889 {
        let _e890 = plane_6;
        let _e891 = d_14;
        let _e893 = (*i_6);
        let _e896 = unnamed_1.cascadeDepths[_e893];
        param_155 = ((_e890 - _e891) * _e896);
        let _e898 = pastOccluder_u0028_f1_u003b((&param_155));
        local_32 = _e898;
    } else {
        let _e899 = plane_6;
        let _e900 = d_14;
        local_32 = step(_e899, _e900);
    }
    let _e902 = local_32;
    let _e903 = v_9;
    v_9 = (_e903 + _e902);
    let _e905 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e905);
    let _e907 = uv_6;
    let _e908 = offset_8;
    let _e910 = lo_4;
    let _e911 = hi_4;
    q_10 = clamp((_e907 + _e908), _e910, _e911);
    let _e913 = z_1;
    let _e914 = slope_1;
    let _e915 = offset_8;
    let _e917 = limit_1;
    let _e919 = limit_1;
    plane_7 = (_e913 + clamp(dot(_e914, _e915), -(_e917), _e919));
    let _e922 = (*i_6);
    let _e925 = q_10[0u];
    let _e927 = count_3;
    let _e930 = q_10[1u];
    let _e932 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e922) + _e925) / _e927), _e930), 0f);
    d_15 = _e932.x;
    let _e934 = lightEnters_1;
    if _e934 {
        let _e935 = plane_7;
        let _e936 = d_15;
        let _e938 = (*i_6);
        let _e941 = unnamed_1.cascadeDepths[_e938];
        param_156 = ((_e935 - _e936) * _e941);
        let _e943 = pastOccluder_u0028_f1_u003b((&param_156));
        local_33 = _e943;
    } else {
        let _e944 = plane_7;
        let _e945 = d_15;
        local_33 = step(_e944, _e945);
    }
    let _e947 = local_33;
    let _e948 = v_9;
    v_9 = (_e948 + _e947);
    let _e950 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e950);
    let _e952 = uv_6;
    let _e953 = offset_9;
    let _e955 = lo_4;
    let _e956 = hi_4;
    q_11 = clamp((_e952 + _e953), _e955, _e956);
    let _e958 = z_1;
    let _e959 = slope_1;
    let _e960 = offset_9;
    let _e962 = limit_1;
    let _e964 = limit_1;
    plane_8 = (_e958 + clamp(dot(_e959, _e960), -(_e962), _e964));
    let _e967 = (*i_6);
    let _e970 = q_11[0u];
    let _e972 = count_3;
    let _e975 = q_11[1u];
    let _e977 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e967) + _e970) / _e972), _e975), 0f);
    d_16 = _e977.x;
    let _e979 = lightEnters_1;
    if _e979 {
        let _e980 = plane_8;
        let _e981 = d_16;
        let _e983 = (*i_6);
        let _e986 = unnamed_1.cascadeDepths[_e983];
        param_157 = ((_e980 - _e981) * _e986);
        let _e988 = pastOccluder_u0028_f1_u003b((&param_157));
        local_34 = _e988;
    } else {
        let _e989 = plane_8;
        let _e990 = d_16;
        local_34 = step(_e989, _e990);
    }
    let _e992 = local_34;
    let _e993 = v_9;
    v_9 = (_e993 + _e992);
    let _e995 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e995);
    let _e997 = uv_6;
    let _e998 = offset_10;
    let _e1000 = lo_4;
    let _e1001 = hi_4;
    q_12 = clamp((_e997 + _e998), _e1000, _e1001);
    let _e1003 = z_1;
    let _e1004 = slope_1;
    let _e1005 = offset_10;
    let _e1007 = limit_1;
    let _e1009 = limit_1;
    plane_9 = (_e1003 + clamp(dot(_e1004, _e1005), -(_e1007), _e1009));
    let _e1012 = (*i_6);
    let _e1015 = q_12[0u];
    let _e1017 = count_3;
    let _e1020 = q_12[1u];
    let _e1022 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1012) + _e1015) / _e1017), _e1020), 0f);
    d_17 = _e1022.x;
    let _e1024 = lightEnters_1;
    if _e1024 {
        let _e1025 = plane_9;
        let _e1026 = d_17;
        let _e1028 = (*i_6);
        let _e1031 = unnamed_1.cascadeDepths[_e1028];
        param_158 = ((_e1025 - _e1026) * _e1031);
        let _e1033 = pastOccluder_u0028_f1_u003b((&param_158));
        local_35 = _e1033;
    } else {
        let _e1034 = plane_9;
        let _e1035 = d_17;
        local_35 = step(_e1034, _e1035);
    }
    let _e1037 = local_35;
    let _e1038 = v_9;
    v_9 = (_e1038 + _e1037);
    let _e1040 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1040);
    let _e1042 = uv_6;
    let _e1043 = offset_11;
    let _e1045 = lo_4;
    let _e1046 = hi_4;
    q_13 = clamp((_e1042 + _e1043), _e1045, _e1046);
    let _e1048 = z_1;
    let _e1049 = slope_1;
    let _e1050 = offset_11;
    let _e1052 = limit_1;
    let _e1054 = limit_1;
    plane_10 = (_e1048 + clamp(dot(_e1049, _e1050), -(_e1052), _e1054));
    let _e1057 = (*i_6);
    let _e1060 = q_13[0u];
    let _e1062 = count_3;
    let _e1065 = q_13[1u];
    let _e1067 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1057) + _e1060) / _e1062), _e1065), 0f);
    d_18 = _e1067.x;
    let _e1069 = lightEnters_1;
    if _e1069 {
        let _e1070 = plane_10;
        let _e1071 = d_18;
        let _e1073 = (*i_6);
        let _e1076 = unnamed_1.cascadeDepths[_e1073];
        param_159 = ((_e1070 - _e1071) * _e1076);
        let _e1078 = pastOccluder_u0028_f1_u003b((&param_159));
        local_36 = _e1078;
    } else {
        let _e1079 = plane_10;
        let _e1080 = d_18;
        local_36 = step(_e1079, _e1080);
    }
    let _e1082 = local_36;
    let _e1083 = v_9;
    v_9 = (_e1083 + _e1082);
    let _e1085 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1085);
    let _e1087 = uv_6;
    let _e1088 = offset_12;
    let _e1090 = lo_4;
    let _e1091 = hi_4;
    q_14 = clamp((_e1087 + _e1088), _e1090, _e1091);
    let _e1093 = z_1;
    let _e1094 = slope_1;
    let _e1095 = offset_12;
    let _e1097 = limit_1;
    let _e1099 = limit_1;
    plane_11 = (_e1093 + clamp(dot(_e1094, _e1095), -(_e1097), _e1099));
    let _e1102 = (*i_6);
    let _e1105 = q_14[0u];
    let _e1107 = count_3;
    let _e1110 = q_14[1u];
    let _e1112 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1102) + _e1105) / _e1107), _e1110), 0f);
    d_19 = _e1112.x;
    let _e1114 = lightEnters_1;
    if _e1114 {
        let _e1115 = plane_11;
        let _e1116 = d_19;
        let _e1118 = (*i_6);
        let _e1121 = unnamed_1.cascadeDepths[_e1118];
        param_160 = ((_e1115 - _e1116) * _e1121);
        let _e1123 = pastOccluder_u0028_f1_u003b((&param_160));
        local_37 = _e1123;
    } else {
        let _e1124 = plane_11;
        let _e1125 = d_19;
        local_37 = step(_e1124, _e1125);
    }
    let _e1127 = local_37;
    let _e1128 = v_9;
    v_9 = (_e1128 + _e1127);
    let _e1130 = v_9;
    return (_e1130 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_14: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_7: i32;
    var split: f32;
    var v_10: f32;
    var param_161: i32;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_38: f32;
    var local_39: f32;
    var param_166: i32;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;

    let _e366 = (*p_7);
    let _e368 = unnamed.camera;
    let _e372 = unnamed_1.cascadeView;
    depth = dot((_e366 - _e368.xyz), _e372.xyz);
    let _e377 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e377);
    let _e381 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e381;
    i_7 = 0i;
    loop {
        let _e382 = i_7;
        if (_e382 < 4i) {
            let _e384 = i_7;
            let _e385 = count_4;
            if (_e384 >= _e385) {
                break;
            }
            let _e387 = i_7;
            let _e390 = unnamed_1.cascadeSplits[_e387];
            split = _e390;
            let _e391 = depth;
            let _e392 = split;
            if (_e391 <= _e392) {
                let _e394 = i_7;
                param_161 = _e394;
                let _e395 = (*p_7);
                param_162 = _e395;
                let _e396 = (*n_14);
                param_163 = _e396;
                let _e397 = (*dpdx_1);
                param_164 = _e397;
                let _e398 = (*dpdy_1);
                param_165 = _e398;
                let _e399 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
                v_10 = _e399;
                let _e400 = split;
                let _e401 = previous_1;
                let _e405 = unnamed_1.cascadeSettings[0u];
                band = ((_e400 - _e401) * _e405);
                let _e407 = band;
                if (_e407 > 0f) {
                    let _e409 = split;
                    let _e410 = band;
                    let _e412 = split;
                    let _e413 = depth;
                    local_38 = smoothstep((_e409 - _e410), _e412, _e413);
                } else {
                    local_38 = 0f;
                }
                let _e415 = local_38;
                f_7 = _e415;
                let _e416 = f_7;
                if (_e416 > 0f) {
                    let _e418 = v_10;
                    let _e419 = i_7;
                    let _e421 = count_4;
                    if ((_e419 + 1i) < _e421) {
                        let _e423 = i_7;
                        param_166 = (_e423 + 1i);
                        let _e425 = (*p_7);
                        param_167 = _e425;
                        let _e426 = (*n_14);
                        param_168 = _e426;
                        let _e427 = (*dpdx_1);
                        param_169 = _e427;
                        let _e428 = (*dpdy_1);
                        param_170 = _e428;
                        let _e429 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
                        local_39 = _e429;
                    } else {
                        local_39 = 1f;
                    }
                    let _e430 = local_39;
                    let _e431 = f_7;
                    v_10 = mix(_e418, _e430, _e431);
                }
                let _e433 = v_10;
                return _e433;
            }
            let _e434 = split;
            previous_1 = _e434;
            continue;
        } else {
            break;
        }
        continuing {
            let _e435 = i_7;
            i_7 = (_e435 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_20: f32;
    var local_40: f32;
    var param_171: f32;

    let _e348 = (*uv_7);
    let _e349 = textureSample(shadowMapTexture, shadowMapSampler, _e348);
    d_20 = _e349.x;
    let _e351 = entersSurface_u0028_();
    if _e351 {
        let _e352 = (*z_2);
        let _e353 = d_20;
        let _e355 = (*range_1);
        param_171 = ((_e352 - _e353) * _e355);
        let _e357 = pastOccluder_u0028_f1_u003b((&param_171));
        local_40 = _e357;
    } else {
        let _e358 = (*z_2);
        let _e359 = d_20;
        local_40 = step(_e358, _e359);
    }
    let _e361 = local_40;
    return _e361;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_3: vec2<f32>;
    var fade_1: f32;
    var d_21: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_11: f32;
    var param_172: f32;
    var param_173: vec2<f32>;
    var param_174: f32;
    var a_5: vec2<f32>;
    var b_3: vec2<f32>;
    var param_175: f32;
    var param_176: vec2<f32>;
    var param_177: f32;
    var param_178: f32;
    var param_179: vec2<f32>;
    var param_180: f32;
    var param_181: f32;
    var param_182: vec2<f32>;
    var param_183: f32;
    var param_184: f32;
    var param_185: vec2<f32>;
    var param_186: f32;
    var phi_557_: bool;
    var phi_564_: bool;

    let _e366 = (*p_8);
    let _e368 = (*p_8);
    edge_3 = min(_e366.xy, (vec2(1f) - _e368.xy));
    let _e374 = edge_3[0u];
    let _e376 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e374, _e376));
    let _e379 = fade_1;
    let _e380 = (_e379 == 0f);
    phi_557_ = _e380;
    if !(_e380) {
        let _e383 = (*p_8)[2u];
        phi_557_ = (_e383 < 0f);
    }
    let _e386 = phi_557_;
    phi_564_ = _e386;
    if !(_e386) {
        let _e389 = (*p_8)[2u];
        phi_564_ = (_e389 > 1f);
    }
    let _e392 = phi_564_;
    if _e392 {
        return 1f;
    }
    let _e393 = textureDimensions(shadowMapTexture, 0i);
    d_21 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e393)));
    let _e399 = (*p_8)[2u];
    z_3 = (_e399 - 0.00024f);
    range_2 = 0f;
    let _e404 = unnamed.drawLightProjection[0][2u];
    let _e408 = unnamed.drawLightProjection[1][2u];
    let _e412 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e404, _e408, _e412)), 0.000001f));
    let _e417 = z_3;
    param_172 = _e417;
    let _e418 = (*p_8);
    param_173 = _e418.xy;
    let _e420 = range_2;
    param_174 = _e420;
    let _e421 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_172), (&param_173), (&param_174));
    v_11 = _e421;
    let _e422 = d_21;
    a_5 = (_e422 * vec2<f32>(0.53f, 1.23f));
    let _e424 = d_21;
    b_3 = (_e424 * vec2<f32>(1.23f, -0.53f));
    let _e426 = (*p_8);
    let _e428 = a_5;
    let _e430 = z_3;
    param_175 = _e430;
    param_176 = (_e426.xy + _e428);
    let _e431 = range_2;
    param_177 = _e431;
    let _e432 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_175), (&param_176), (&param_177));
    let _e433 = (*p_8);
    let _e435 = a_5;
    let _e437 = z_3;
    param_178 = _e437;
    param_179 = (_e433.xy - _e435);
    let _e438 = range_2;
    param_180 = _e438;
    let _e439 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
    let _e441 = v_11;
    v_11 = (_e441 + (_e432 + _e439));
    let _e443 = (*p_8);
    let _e445 = b_3;
    let _e447 = z_3;
    param_181 = _e447;
    param_182 = (_e443.xy + _e445);
    let _e448 = range_2;
    param_183 = _e448;
    let _e449 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_181), (&param_182), (&param_183));
    let _e450 = (*p_8);
    let _e452 = b_3;
    let _e454 = z_3;
    param_184 = _e454;
    param_185 = (_e450.xy - _e452);
    let _e455 = range_2;
    param_186 = _e455;
    let _e456 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_184), (&param_185), (&param_186));
    let _e458 = v_11;
    v_11 = (_e458 + (_e449 + _e456));
    let _e460 = v_11;
    let _e462 = fade_1;
    return mix(1f, (_e460 * 0.2f), _e462);
}

fn smokeSun_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var at_8: f32;
    var uv_8: vec2<f32>;
    var a_6: vec2<i32>;
    var side_1: vec2<i32>;
    var corner_1: vec2<i32>;
    var f_8: vec2<f32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_15: i32;
    var smokeStep_1: vec2<i32>;
    var texel_4: vec2<i32>;
    var share_2: f32;
    var local_41: f32;
    var local_42: f32;
    var param_187: vec4<f32>;
    var param_188: vec4<f32>;
    var param_189: f32;
    var phi_2460_: bool;
    var phi_2471_: bool;

    let _e363 = unnamed_1.smokeMap[3i][2u];
    if (_e363 < 0.5f) {
        return 1f;
    }
    let _e367 = unnamed_1.smokeMap[2i];
    let _e368 = (*p_9);
    at_8 = dot(_e367, vec4<f32>(_e368.x, _e368.y, _e368.z, 1f));
    let _e376 = unnamed_1.smokeMap[0i];
    let _e377 = (*p_9);
    let _e385 = unnamed_1.smokeMap[1i];
    let _e386 = (*p_9);
    uv_8 = vec2<f32>(dot(_e376, vec4<f32>(_e377.x, _e377.y, _e377.z, 1f)), dot(_e385, vec4<f32>(_e386.x, _e386.y, _e386.z, 1f)));
    let _e393 = at_8;
    let _e394 = (_e393 <= 0f);
    phi_2460_ = _e394;
    if !(_e394) {
        let _e396 = uv_8;
        phi_2460_ = any((_e396 < vec2<f32>(0f, 0f)));
    }
    let _e400 = phi_2460_;
    phi_2471_ = _e400;
    if !(_e400) {
        let _e402 = uv_8;
        let _e406 = unnamed_1.smokeMap[3i][1u];
        phi_2471_ = any((_e402 >= vec2((_e406 - 1f))));
    }
    let _e412 = phi_2471_;
    if _e412 {
        return 1f;
    }
    let _e413 = uv_8;
    a_6 = vec2<i32>(_e413);
    side_1 = vec2<i32>(2i, 1i);
    let _e418 = unnamed_1.smokeMap[3i][0u];
    let _e421 = a_6;
    let _e422 = side_1;
    corner_1 = (vec2<i32>(i32(_e418), 0i) + (_e421 * _e422));
    let _e425 = uv_8;
    let _e426 = a_6;
    f_8 = (_e425 - vec2<f32>(_e426));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_15 = 0i;
    loop {
        let _e429 = n_15;
        if (_e429 < 4i) {
            let _e431 = n_15;
            let _e433 = n_15;
            smokeStep_1 = vec2<i32>((_e431 & 1i), (_e433 >> u32(1i)));
            let _e437 = corner_1;
            let _e438 = smokeStep_1;
            let _e439 = side_1;
            texel_4 = (_e437 + (_e438 * _e439));
            let _e443 = smokeStep_1[0u];
            if (_e443 == 1i) {
                let _e446 = f_8[0u];
                local_41 = _e446;
            } else {
                let _e448 = f_8[0u];
                local_41 = (1f - _e448);
            }
            let _e450 = local_41;
            let _e452 = smokeStep_1[1u];
            if (_e452 == 1i) {
                let _e455 = f_8[1u];
                local_42 = _e455;
            } else {
                let _e457 = f_8[1u];
                local_42 = (1f - _e457);
            }
            let _e459 = local_42;
            share_2 = (_e450 * _e459);
            let _e461 = share_2;
            let _e462 = texel_4;
            let _e463 = textureLoad(localLightDataTexture, _e462, 0i);
            let _e465 = smokeNear_2;
            smokeNear_2 = (_e465 + (_e463 * _e461));
            let _e467 = share_2;
            let _e468 = texel_4;
            let _e470 = textureLoad(localLightDataTexture, (_e468 + vec2<i32>(1i, 0i)), 0i);
            let _e472 = smokeFar_2;
            smokeFar_2 = (_e472 + (_e470 * _e467));
            continue;
        } else {
            break;
        }
        continuing {
            let _e474 = n_15;
            n_15 = (_e474 + 1i);
        }
    }
    let _e476 = smokeNear_2;
    param_187 = _e476;
    let _e477 = smokeFar_2;
    param_188 = _e477;
    let _e478 = at_8;
    param_189 = _e478;
    let _e479 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_187), (&param_188), (&param_189));
    return _e479;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_10: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_9: vec2<f32>;
    var side_2: vec2<f32>;
    var inside_4: f32;
    var light_7: f32;
    var texel_5: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_43: f32;
    var phi_2162_: bool;
    var phi_2169_: bool;
    var phi_2176_: bool;

    phi_2162_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e358 = (*layer_4)[1u];
        phi_2162_ = (_e358 <= 0f);
    }
    let _e361 = phi_2162_;
    phi_2169_ = _e361;
    if !(_e361) {
        let _e364 = (*map)[3u];
        phi_2169_ = (_e364 <= 0f);
    }
    let _e367 = phi_2169_;
    phi_2176_ = _e367;
    if !(_e367) {
        let _e370 = (*l_5)[1u];
        phi_2176_ = (_e370 <= 0.01f);
    }
    let _e373 = phi_2176_;
    if _e373 {
        return 1f;
    }
    let _e375 = (*p_10)[1u];
    let _e377 = (*layer_4)[0u];
    let _e380 = (*layer_4)[1u];
    h_7 = max(((_e375 - _e377) / _e380), 0f);
    let _e383 = h_7;
    if (_e383 >= 1f) {
        return 1f;
    }
    let _e385 = (*p_10);
    let _e387 = (*l_5);
    let _e390 = (*layer_4)[0u];
    let _e392 = (*p_10)[1u];
    let _e395 = (*l_5)[1u];
    let _e399 = (*layer_4);
    let _e403 = (*map)[0u];
    at_9 = ((((_e385.xz + (_e387.xz * ((_e390 - _e392) / _e395))) - _e399.zw) * _e403) - vec2(0.5f));
    let _e407 = at_9;
    side_2 = abs(((_e407 / vec2(127.5f)) - vec2(1f)));
    let _e414 = side_2[0u];
    let _e416 = side_2[1u];
    inside_4 = (1f - smoothstep(0.85f, 0.99f, max(_e414, _e416)));
    let _e421 = (*map)[2u];
    light_7 = _e421;
    let _e422 = inside_4;
    if (_e422 > 0f) {
        let _e424 = at_9;
        let _e427 = (*map)[1u];
        texel_5 = (vec2<i32>(_e424) + vec2<i32>(i32(_e427), 0i));
        let _e431 = at_9;
        f_9 = fract(_e431);
        let _e433 = texel_5;
        let _e434 = textureLoad(localLightDataTexture, _e433, 0i);
        let _e435 = texel_5;
        let _e437 = textureLoad(localLightDataTexture, (_e435 + vec2<i32>(1i, 0i)), 0i);
        let _e439 = f_9[0u];
        let _e442 = texel_5;
        let _e444 = textureLoad(localLightDataTexture, (_e442 + vec2<i32>(0i, 1i)), 0i);
        let _e445 = texel_5;
        let _e447 = textureLoad(localLightDataTexture, (_e445 + vec2<i32>(1i, 1i)), 0i);
        let _e449 = f_9[0u];
        let _e453 = f_9[1u];
        depth_1 = mix(mix(_e434, _e437, vec4(_e439)), mix(_e444, _e447, vec4(_e449)), vec4(_e453));
        let _e456 = h_7;
        part_1 = i32((4f * _e456));
        let _e459 = light_7;
        let _e460 = part_1;
        let _e462 = depth_1[_e460];
        let _e463 = part_1;
        if (_e463 < 3i) {
            let _e465 = part_1;
            let _e468 = depth_1[(_e465 + 1i)];
            local_43 = _e468;
        } else {
            local_43 = 0f;
        }
        let _e469 = local_43;
        let _e470 = h_7;
        let _e476 = inside_4;
        light_7 = mix(_e459, exp(-(mix(_e462, _e469, fract((4f * _e470))))), _e476);
    }
    let _e478 = light_7;
    let _e480 = (*map)[3u];
    return mix(1f, _e478, _e480);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_16: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var clouds: f32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec4<f32>;
    var param_195: vec4<f32>;
    var param_196: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var b_4: vec3<f32>;
    var local_44: vec3<f32>;
    var lightEnters_2: bool;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var mapped: f32;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var local_45: f32;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec2<f32>;
    var phi_2853_: bool;

    let _e388 = unnamed.sun;
    param_190 = _e388.xyz;
    param_191 = vec3<f32>(0f, 0f, 0f);
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    l_6 = _e390;
    let _e391 = world;
    param_192 = _e391;
    let _e392 = l_6;
    param_193 = _e392;
    let _e394 = unnamed_1.cloudLayer;
    param_194 = _e394;
    let _e396 = unnamed_1.cloudMap;
    param_195 = _e396;
    let _e397 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_192), (&param_193), (&param_194), (&param_195));
    clouds = _e397;
    let _e398 = world;
    let _e399 = smokeBall;
    let _e403 = smokeBall[3u];
    let _e404 = l_6;
    param_196 = ((_e398 + _e399.xyz) + (_e404 * _e403));
    let _e407 = smokeSun_u0028_vf3_u003b((&param_196));
    let _e408 = clouds;
    clouds = (_e408 * _e407);
    phi_2853_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e413 = unnamed_1.cascadeView[3u];
        phi_2853_ = (_e413 < 0.5f);
    }
    let _e416 = phi_2853_;
    if _e416 {
        let _e418 = unnamed.drawLightProjection;
        let _e419 = world;
        let _e420 = surfaceNormal;
        let _e422 = (_e419 + (_e420 * 0.022f));
        shadowCoord = (_e418 * vec4<f32>(_e422.x, _e422.y, _e422.z, 1f)).xyz;
        let _e429 = shadowCoord;
        let _e433 = ((_e429.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e433.x;
        shadowCoord[1u] = _e433.y;
        let _e438 = entersSurface_u0028_();
        if _e438 {
            let _e440 = unnamed.drawLightProjection;
            let _e441 = world;
            let _e442 = shadowOffset;
            let _e443 = (_e441 + _e442);
            param_197 = (((_e440 * vec4<f32>(_e443.x, _e443.y, _e443.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e452 = visibility_u0028_vf3_u003b((&param_197));
            let _e453 = clouds;
            return (_e452 * _e453);
        }
        let _e455 = (*through);
        if (_e455 > 0f) {
            let _e457 = shadowCoord;
            let _e459 = unnamed.drawLightProjection;
            let _e460 = l_6;
            let _e461 = (*through);
            let _e462 = (_e460 * _e461);
            param_198 = (_e457 + ((_e459 * vec4<f32>(_e462.x, _e462.y, _e462.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e471 = visibility_u0028_vf3_u003b((&param_198));
            let _e472 = clouds;
            return (_e471 * _e472);
        }
        let _e474 = shadowCoord;
        param_199 = _e474;
        let _e475 = visibility_u0028_vf3_u003b((&param_199));
        let _e476 = clouds;
        return (_e475 * _e476);
    }
    let _e478 = (*n_16);
    let _e479 = l_6;
    if (dot(_e478, _e479) < 0f) {
        let _e482 = (*n_16);
        local_44 = -(_e482);
    } else {
        let _e484 = (*n_16);
        local_44 = _e484;
    }
    let _e485 = local_44;
    b_4 = _e485;
    let _e486 = entersSurface_u0028_();
    lightEnters_2 = _e486;
    let _e487 = lightEnters_2;
    if _e487 {
        let _e488 = world;
        let _e489 = shadowOffset;
        param_200 = (_e488 + _e489);
        let _e491 = l_6;
        param_201 = _e491;
        let _e492 = (*dpdx_2);
        param_202 = _e492;
        let _e493 = (*dpdy_2);
        param_203 = _e493;
        let _e494 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_200), (&param_201), (&param_202), (&param_203));
        let _e495 = clouds;
        return (_e494 * _e495);
    }
    let _e497 = (*through);
    if (_e497 > 0f) {
        let _e499 = world;
        let _e500 = l_6;
        let _e501 = (*through);
        param_204 = (_e499 + (_e500 * _e501));
        let _e504 = b_4;
        param_205 = _e504;
        let _e505 = (*dpdx_2);
        param_206 = _e505;
        let _e506 = (*dpdy_2);
        param_207 = _e506;
        let _e507 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207));
        let _e508 = clouds;
        return (_e507 * _e508);
    }
    let _e510 = world;
    param_208 = _e510;
    let _e511 = b_4;
    param_209 = _e511;
    let _e512 = (*dpdx_2);
    param_210 = _e512;
    let _e513 = (*dpdy_2);
    param_211 = _e513;
    let _e514 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_208), (&param_209), (&param_210), (&param_211));
    let _e515 = clouds;
    return (_e514 * _e515);
}

fn hash21_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e344 = (*p_11);
    a_7 = fract((_e344.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e348 = a_7;
    let _e349 = a_7;
    let _e354 = a_7;
    a_7 = (_e354 + vec3(dot(_e348, (_e349.yzx + vec3(33.33f)))));
    let _e358 = a_7[0u];
    let _e360 = a_7[1u];
    let _e363 = a_7[2u];
    return fract(((_e358 + _e360) * _e363));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_12: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_222: vec2<f32>;
    var center_1: vec2<f32>;
    var param_223: vec2<f32>;
    var age: f32;
    var d_22: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_46: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e358 = layer_5;
        if (_e358 < 2i) {
            let _e360 = (*xz);
            let _e362 = layer_5;
            let _e365 = layer_5;
            p_12 = ((_e360 * 3.1f) + vec2<f32>((f32(_e362) * 17.3f), (f32(_e365) * 7.9f)));
            let _e370 = p_12;
            cell_3 = floor(_e370);
            let _e372 = cell_3;
            let _e373 = layer_5;
            param_222 = (_e372 + vec2((f32(_e373) * 31f)));
            let _e378 = hash21_u0028_vf2_u003b((&param_222));
            seed = _e378;
            let _e379 = cell_3;
            let _e382 = seed;
            let _e383 = cell_3;
            param_223 = (_e383 + vec2(5.7f));
            let _e386 = hash21_u0028_vf2_u003b((&param_223));
            center_1 = ((_e379 + vec2(0.25f)) + (vec2<f32>(_e382, _e386) * 0.5f));
            let _e390 = (*time);
            let _e392 = seed;
            age = fract(((_e390 * 1.1f) + (_e392 * 7.3f)));
            let _e396 = p_12;
            let _e397 = center_1;
            d_22 = (_e396 - _e397);
            let _e399 = d_22;
            r_3 = length(_e399);
            let _e401 = r_3;
            let _e402 = age;
            ring = (_e401 - (_e402 * 0.45f));
            let _e405 = ring;
            let _e408 = ring;
            let _e410 = ring;
            let _e415 = age;
            wave = ((sin((_e405 * 42f)) * exp(((-(_e408) * _e410) * 160f))) * (1f - _e415));
            let _e418 = r_3;
            if (_e418 > 0.0001f) {
                let _e420 = d_22;
                let _e421 = r_3;
                let _e424 = wave;
                local_46 = ((_e420 / vec2(_e421)) * _e424);
            } else {
                local_46 = vec2<f32>(0f, 0f);
            }
            let _e426 = local_46;
            let _e427 = slope_2;
            slope_2 = (_e427 + _e426);
            continue;
        } else {
            break;
        }
        continuing {
            let _e429 = layer_5;
            layer_5 = (_e429 + 1i);
        }
    }
    let _e431 = slope_2;
    return (_e431 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_10: vec2<f32>;
    var param_224: vec2<f32>;
    var param_225: vec2<f32>;
    var param_226: vec2<f32>;
    var param_227: vec2<f32>;

    let _e349 = (*p_13);
    q_15 = floor(_e349);
    let _e351 = (*p_13);
    f_10 = fract(_e351);
    let _e353 = f_10;
    let _e354 = f_10;
    let _e356 = f_10;
    f_10 = ((_e353 * _e354) * (vec2(3f) - (_e356 * 2f)));
    let _e361 = q_15;
    param_224 = _e361;
    let _e362 = hash21_u0028_vf2_u003b((&param_224));
    let _e363 = q_15;
    param_225 = (_e363 + vec2<f32>(1f, 0f));
    let _e365 = hash21_u0028_vf2_u003b((&param_225));
    let _e367 = f_10[0u];
    let _e369 = q_15;
    param_226 = (_e369 + vec2<f32>(0f, 1f));
    let _e371 = hash21_u0028_vf2_u003b((&param_226));
    let _e372 = q_15;
    param_227 = (_e372 + vec2<f32>(1f, 1f));
    let _e374 = hash21_u0028_vf2_u003b((&param_227));
    let _e376 = f_10[0u];
    let _e379 = f_10[1u];
    return mix(mix(_e362, _e365, _e367), mix(_e371, _e374, _e376), _e379);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_228: vec3<f32>;
    var cover_2: f32;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: i32;
    var wet: f32;
    var snow: f32;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_235: vec2<f32>;
    var param_236: vec2<f32>;
    var param_237: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_47: vec2<f32>;
    var param_238: vec2<f32>;
    var param_239: f32;
    var level: f32;
    var lying: f32;
    var param_240: vec2<f32>;

    let _e376 = world;
    param_228 = _e376;
    let _e377 = shelterCover_u0028_vf3_u003b((&param_228));
    boxes = _e377;
    let _e378 = boxes;
    let _e379 = world;
    param_229 = _e379;
    let _e380 = (*geometric);
    param_230 = _e380;
    param_231 = 0i;
    let _e381 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_229), (&param_230), (&param_231));
    cover_2 = max(_e378, _e381);
    let _e386 = unnamed_1.weatherData[0i][0u];
    let _e390 = unnamed_1.weatherData[1i][0u];
    let _e391 = cover_2;
    wet = mix(_e386, _e390, _e391);
    snow = 0f;
    let _e396 = unnamed_1.weatherData[0i][2u];
    let _e400 = unnamed_1.weatherData[1i][1u];
    if ((_e396 + _e400) > 0f) {
        let _e406 = unnamed_1.weatherData[0i][2u];
        let _e410 = unnamed_1.weatherData[1i][1u];
        let _e411 = boxes;
        let _e412 = world;
        param_232 = _e412;
        let _e413 = (*geometric);
        param_233 = _e413;
        param_234 = 1i;
        let _e414 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_232), (&param_233), (&param_234));
        snow = mix(_e406, _e410, max(_e411, _e414));
    }
    let _e420 = unnamed_1.weatherData[0i][1u];
    let _e421 = cover_2;
    puddles = (_e420 * (1f - _e421));
    let _e427 = unnamed_1.weatherData[20i][3u];
    let _e428 = cover_2;
    rings = (_e427 * (1f - _e428));
    let _e432 = (*geometric)[1u];
    up = clamp(_e432, 0f, 1f);
    let _e434 = world;
    let _e439 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e434.xz / vec2(max(_e439, 0.001f)));
    let _e443 = xz_1;
    param_235 = _e443;
    let _e444 = noise2_u0028_vf2_u003b((&param_235));
    let _e446 = xz_1;
    param_236 = ((_e446 * 2.7f) + vec2(3.1f));
    let _e450 = noise2_u0028_vf2_u003b((&param_236));
    let _e453 = xz_1;
    param_237 = ((_e453 * 7.3f) + vec2(1.7f));
    let _e457 = noise2_u0028_vf2_u003b((&param_237));
    pattern = (((0.62f * _e444) + (0.26f * _e450)) + (0.12f * _e457));
    let _e460 = wet;
    if (_e460 > 0f) {
        let _e462 = wet;
        let _e463 = up;
        let _e467 = pattern;
        w_1 = ((_e462 * (0.45f + (0.55f * _e463))) * (0.85f + (0.3f * _e467)));
        let _e471 = w_1;
        w_1 = clamp(_e471, 0f, 1f);
        let _e473 = w_1;
        let _e475 = (*metallic_4);
        let _e479 = (*base_7);
        (*base_7) = (_e479 * (1f - ((0.5f * _e473) * (1f - _e475))));
        let _e481 = (*roughness_8);
        let _e482 = (*roughness_8);
        let _e484 = w_1;
        (*roughness_8) = mix(_e481, min(_e482, 0.12f), _e484);
    }
    let _e486 = puddles;
    let _e488 = up;
    if ((_e486 > 0f) && (_e488 > 0.9f)) {
        let _e491 = puddles;
        let _e494 = puddles;
        let _e497 = pattern;
        let _e500 = up;
        water = (smoothstep(((1f - _e491) - 0.04f), ((1f - _e494) + 0.04f), (1f - _e497)) * smoothstep(0.9f, 0.97f, _e500));
        let _e503 = water;
        let _e505 = (*metallic_4);
        let _e509 = (*base_7);
        (*base_7) = (_e509 * (1f - ((0.35f * _e503) * (1f - _e505))));
        let _e511 = (*metallic_4);
        let _e512 = water;
        (*metallic_4) = mix(_e511, 0f, _e512);
        let _e514 = (*roughness_8);
        let _e515 = water;
        (*roughness_8) = mix(_e514, 0.02f, _e515);
        let _e517 = (*ao_2);
        let _e518 = water;
        (*ao_2) = mix(_e517, 1f, _e518);
        let _e520 = rings;
        if (_e520 > 0f) {
            let _e522 = rings;
            let _e523 = world;
            param_238 = _e523.xz;
            let _e527 = unnamed.camera[3u];
            param_239 = _e527;
            let _e528 = ripples_u0028_vf2_u003b_f1_u003b((&param_238), (&param_239));
            local_47 = (_e528 * _e522);
        } else {
            local_47 = vec2<f32>(0f, 0f);
        }
        let _e530 = local_47;
        slope_3 = _e530;
        let _e531 = (*n_17);
        let _e533 = slope_3[0u];
        let _e536 = slope_3[1u];
        let _e540 = water;
        (*n_17) = normalize(mix(_e531, normalize(vec3<f32>(-(_e533), 1f, -(_e536))), vec3(_e540)));
    }
    let _e544 = snow;
    if (_e544 > 0f) {
        let _e546 = up;
        level = smoothstep(0.1f, 0.7f, _e546);
        let _e548 = level;
        let _e549 = snow;
        let _e552 = snow;
        let _e555 = pattern;
        let _e558 = world;
        param_240 = (_e558.xz * 9.1f);
        let _e561 = noise2_u0028_vf2_u003b((&param_240));
        lying = (_e548 * smoothstep(((1f - _e549) - 0.1f), ((1f - _e552) + 0.1f), ((1f - (0.5f * _e555)) - (0.5f * _e561))));
        let _e566 = lying;
        snowCover = _e566;
        let _e567 = (*base_7);
        let _e568 = lying;
        (*base_7) = mix(_e567, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e568));
        let _e571 = (*metallic_4);
        let _e572 = lying;
        (*metallic_4) = mix(_e571, 0f, _e572);
        let _e574 = (*roughness_8);
        let _e575 = lying;
        (*roughness_8) = mix(_e574, 0.7f, _e575);
        let _e577 = (*ao_2);
        let _e578 = lying;
        (*ao_2) = mix(_e577, 1f, _e578);
        let _e580 = (*n_17);
        let _e581 = (*geometric);
        let _e582 = lying;
        (*n_17) = normalize(mix(_e580, _e581, vec3(_e582)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;

    let _e349 = coord;
    let _e350 = dpdx(_e349);
    uvX = _e350;
    let _e351 = coord;
    let _e352 = dpdy(_e351);
    uvY = _e352;
    let _e354 = uvX[0u];
    let _e356 = uvY[1u];
    let _e359 = uvX[1u];
    let _e361 = uvY[0u];
    det_1 = ((_e354 * _e356) - (_e359 * _e361));
    let _e364 = (*dpdy_3);
    let _e366 = uvX[0u];
    let _e368 = (*dpdx_3);
    let _e370 = uvY[0u];
    let _e373 = det_1;
    param_241 = (((_e364 * _e366) - (_e368 * _e370)) * select(1f, -1f, (_e373 < 0f)));
    param_242 = vec3<f32>(0f, 1f, 0f);
    let _e377 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    return _e377;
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
    var local_48: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;

    let _e357 = world;
    let _e358 = dpdx(_e357);
    dx = _e358;
    let _e359 = world;
    let _e360 = dpdy(_e359);
    dy = _e360;
    let _e361 = coord;
    let _e362 = dpdx(_e361);
    uvX_1 = _e362;
    let _e363 = coord;
    let _e364 = dpdy(_e363);
    uvY_1 = _e364;
    let _e366 = uvX_1[0u];
    let _e368 = uvY_1[1u];
    let _e371 = uvX_1[1u];
    let _e373 = uvY_1[0u];
    det_2 = ((_e366 * _e368) - (_e371 * _e373));
    let _e376 = det_2;
    let _e377 = det_2;
    let _e379 = uvX_1;
    let _e380 = uvX_1;
    let _e383 = uvY_1;
    let _e384 = uvY_1;
    if ((_e376 * _e377) <= ((0.0000000001f * dot(_e379, _e380)) * dot(_e383, _e384))) {
        let _e388 = (*n_18);
        return _e388;
    }
    let _e389 = dx;
    let _e391 = uvY_1[1u];
    let _e393 = dy;
    let _e395 = uvX_1[1u];
    let _e398 = det_2;
    du = (((_e389 * _e391) - (_e393 * _e395)) * sign(_e398));
    let _e401 = dy;
    let _e403 = uvX_1[0u];
    let _e405 = dx;
    let _e407 = uvY_1[0u];
    let _e410 = det_2;
    dv = (((_e401 * _e403) - (_e405 * _e407)) * sign(_e410));
    let _e413 = du;
    let _e414 = (*n_18);
    let _e415 = (*n_18);
    let _e416 = du;
    tangent = (_e413 - (_e414 * dot(_e415, _e416)));
    let _e420 = tangent;
    let _e421 = tangent;
    let _e423 = du;
    let _e424 = du;
    if (dot(_e420, _e421) <= (0.0000000001f * dot(_e423, _e424))) {
        let _e428 = (*n_18);
        return _e428;
    }
    let _e429 = tangent;
    tangent = normalize(_e429);
    let _e431 = (*n_18);
    let _e432 = tangent;
    bitangent = cross(_e431, _e432);
    let _e434 = bitangent;
    let _e435 = dv;
    handedness = dot(_e434, _e435);
    let _e437 = handedness;
    let _e438 = handedness;
    let _e440 = dv;
    let _e441 = dv;
    if ((_e437 * _e438) <= (0.0000000001f * dot(_e440, _e441))) {
        let _e445 = (*n_18);
        return _e445;
    }
    let _e446 = (*sampleRGB);
    local_48 = ((_e446 * 2f) - vec3(1f));
    let _e452 = unnamed.emissionNormal[3u];
    let _e453 = local_48;
    let _e455 = (_e453.xy * _e452);
    local_48[0u] = _e455.x;
    local_48[1u] = _e455.y;
    let _e460 = tangent;
    let _e462 = local_48[0u];
    let _e464 = bitangent;
    let _e465 = handedness;
    let _e469 = local_48[1u];
    let _e472 = (*n_18);
    let _e474 = local_48[2u];
    param_243 = (((_e460 * _e462) + ((_e464 * sign(_e465)) * _e469)) + (_e472 * _e474));
    let _e477 = (*n_18);
    param_244 = _e477;
    let _e478 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
    return _e478;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_19: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_49: vec3<f32>;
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
    var l_7: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var local_50: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var local_51: f32;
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
    var first_3: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_52: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_304: i32;
    var entry: vec2<f32>;
    var local_53: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_8: i32;
    var param_305: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_306: i32;
    var intensity_1: vec4<f32>;
    var param_307: i32;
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
    var local_54: f32;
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
    var phi_7878_: bool;
    var phi_7934_: bool;
    var phi_8039_: bool;
    var phi_8047_: bool;
    var phi_8059_: bool;
    var phi_8074_: bool;

    let _e575 = unnamed.baseFactor;
    let _e576 = albedo;
    base_8 = (_e575 * _e576);
    let _e579 = unnamed.emissionNormal;
    emission = _e579.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e581 = surfaceNormal;
    param_245 = _e581;
    param_246 = vec3<f32>(0f, 1f, 0f);
    let _e582 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_245), (&param_246));
    n_19 = _e582;
    let _e583 = cardWorld_1;
    let _e584 = dpdx(_e583);
    dpdx_4 = _e584;
    let _e585 = cardWorld_1;
    let _e586 = dpdy(_e585);
    dpdy_4 = _e586;
    let _e588 = gl_FragCoord_1[2u];
    let _e589 = dpdx(_e588);
    let _e591 = gl_FragCoord_1[2u];
    let _e592 = dpdy(_e591);
    depthSlope_1 = vec2<f32>(_e589, _e592);
    let _e595 = metalRoughOcclusion[3u];
    if (_e595 > 0.5f) {
        let _e597 = mapRegion;
        tile_3 = (_e597.zw * 0.5f);
        let _e600 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e600)));
        let _e605 = mapRegion;
        let _e607 = coord;
        let _e608 = tile_3;
        let _e610 = edge_4;
        let _e611 = edge_4;
        let _e612 = tile_3;
        let _e613 = edge_4;
        uv_9 = (_e605.xy + clamp((_e607 * _e608), _e610, max(_e611, (_e612 - _e613))));
        let _e618 = uv_9;
        let _e619 = textureSample(atlasTexture, atlasSampler, _e618);
        colorMap = _e619;
        let _e620 = colorMap;
        param_247 = _e620.xyz;
        let _e622 = srgbToLinear_u0028_vf3_u003b((&param_247));
        let _e624 = colorMap[3u];
        let _e629 = base_8;
        base_8 = (_e629 * vec4<f32>(_e622.x, _e622.y, _e622.z, _e624));
        let _e631 = uv_9;
        let _e633 = tile_3[0u];
        let _e636 = textureSample(atlasTexture, atlasSampler, (_e631 + vec2<f32>(_e633, 0f)));
        let _e637 = n_19;
        param_248 = _e637;
        param_249 = _e636.xyz;
        let _e639 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
        n_19 = _e639;
        let _e640 = uv_9;
        let _e642 = tile_3[1u];
        let _e645 = textureSample(atlasTexture, atlasSampler, (_e640 + vec2<f32>(0f, _e642)));
        orm = _e645.xyz;
        let _e647 = uv_9;
        let _e648 = tile_3;
        let _e650 = textureSample(atlasTexture, atlasSampler, (_e647 + _e648));
        param_250 = _e650.xyz;
        let _e652 = srgbToLinear_u0028_vf3_u003b((&param_250));
        let _e653 = emission;
        emission = (_e653 * _e652);
    }
    let _e655 = bakedMaterial;
    orm = _e655.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e659 = unnamed.drawFiber[3u];
    isStrand = (_e659 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e661 = isStrand;
    if _e661 {
        let _e664 = unnamed.drawFiber[3u];
        if (_e664 > 1.5f) {
            let _e666 = surfaceNormal;
            param_251 = _e666;
            param_252 = vec3<f32>(0f, 1f, 0f);
            let _e667 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_49 = _e667;
        } else {
            let _e668 = dpdx_4;
            param_253 = _e668;
            let _e669 = dpdy_4;
            param_254 = _e669;
            let _e670 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
            local_49 = _e670;
        }
        let _e671 = local_49;
        strand = _e671;
    }
    let _e673 = unnamed.drawScatter;
    scatter_2 = _e673.xyz;
    let _e676 = metalRoughOcclusion[0u];
    let _e678 = orm[2u];
    metallic_5 = clamp((_e676 * _e678), 0f, 1f);
    let _e682 = metalRoughOcclusion[1u];
    let _e684 = orm[1u];
    roughness_9 = clamp((_e682 * _e684), 0.045f, 1f);
    let _e688 = orm[0u];
    let _e690 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e688, _e690);
    let _e693 = unnamed.drawThin;
    thin = _e693.xyz;
    let _e696 = bakedMaterial[3u];
    let _e697 = thin;
    thin = (_e697 * _e696);
    let _e702 = unnamed_1.weatherData[1i][3u];
    let _e703 = (_e702 > 0f);
    phi_7878_ = _e703;
    if !(_e703) {
        let _e707 = unnamed_1.weatherData[0i];
        let _e710 = unnamed_1.weatherData[0i];
        let _e715 = unnamed_1.weatherData[1i][0u];
        let _e720 = unnamed_1.weatherData[1i][1u];
        phi_7878_ = (((dot(_e707, _e710) + _e715) + _e720) > 0f);
    }
    let _e724 = phi_7878_;
    weather = _e724;
    if NO_WEATHER {
        weather = false;
    }
    let _e725 = weather;
    if _e725 {
        let _e726 = base_8;
        b_5 = _e726.xyz;
        let _e728 = surfaceNormal;
        param_255 = _e728;
        param_256 = vec3<f32>(0f, 1f, 0f);
        let _e729 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        let _e730 = b_5;
        param_257 = _e730;
        let _e731 = metallic_5;
        param_258 = _e731;
        let _e732 = roughness_9;
        param_259 = _e732;
        let _e733 = ao_3;
        param_260 = _e733;
        let _e734 = n_19;
        param_261 = _e734;
        param_262 = _e729;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262));
        let _e735 = param_257;
        b_5 = _e735;
        let _e736 = param_258;
        metallic_5 = _e736;
        let _e737 = param_259;
        roughness_9 = _e737;
        let _e738 = param_260;
        ao_3 = _e738;
        let _e739 = param_261;
        n_19 = _e739;
        let _e740 = b_5;
        base_8[0u] = _e740.x;
        base_8[1u] = _e740.y;
        base_8[2u] = _e740.z;
    }
    let _e747 = base_8;
    shadedBase = _e747.xyz;
    let _e749 = metallic_5;
    let _e751 = snowCover;
    let _e754 = scatter_2;
    scatter_2 = (_e754 * ((1f - _e749) * (1f - _e751)));
    let _e758 = unnamed.drawScatter[3u];
    let _e759 = (_e758 > 0f);
    phi_7934_ = _e759;
    if _e759 {
        let _e760 = scatter_2;
        phi_7934_ = any((_e760 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e764 = phi_7934_;
    isSoft = _e764;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e765 = surfaceNormal;
    param_263 = _e765;
    let _e766 = n_19;
    param_264 = _e766;
    let _e767 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_263), (&param_264));
    smoothNormal_1 = _e767;
    let _e768 = snowCover;
    if (_e768 > 0.5f) {
        isStrand = false;
    }
    let _e770 = isSoft;
    if _e770 {
        let _e773 = unnamed.drawScatter[3u];
        lightDepth = _e773;
        let _e774 = smoothNormal_1;
        let _e777 = unnamed.drawScatter[3u];
        shadowOffset = (_e774 * _e777);
    }
    let _e779 = isStrand;
    if _e779 {
        isSoft = false;
        let _e782 = unnamed.drawFiber[2u];
        lightDepth = _e782;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e783 = metallic_5;
    let _e785 = snowCover;
    let _e788 = thin;
    thin = (_e788 * ((1f - _e783) * (1f - _e785)));
    let _e790 = thin;
    translucent = any((_e790 > vec3<f32>(0f, 0f, 0f)));
    let _e793 = shadedBase;
    let _e794 = thin;
    let _e799 = shadedBase;
    shadedBase = (_e799 / max(vec3<f32>(1f, 1f, 1f), (_e793 * (vec3(1f) + _e794))));
    let _e801 = shadedBase;
    let _e802 = thin;
    farBase = (_e801 * _e802);
    let _e805 = unnamed.camera;
    let _e807 = world;
    param_265 = (_e805.xyz - _e807);
    let _e809 = n_19;
    param_266 = _e809;
    let _e810 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_265), (&param_266));
    v_12 = _e810;
    let _e812 = unnamed.sun;
    param_267 = _e812.xyz;
    param_268 = vec3<f32>(0f, 0f, 0f);
    let _e814 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
    l_7 = _e814;
    let _e815 = isStrand;
    if _e815 {
        let _e818 = unnamed.drawFiber[3u];
        if (_e818 > 1.5f) {
            let _e820 = strand;
            let _e821 = v_12;
            param_269 = (_e820 + (_e821 * 0.5f));
            let _e824 = strand;
            param_270 = _e824;
            let _e825 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_269), (&param_270));
            local_50 = _e825;
        } else {
            let _e826 = v_12;
            let _e827 = strand;
            let _e828 = v_12;
            let _e829 = strand;
            param_271 = (_e826 - (_e827 * dot(_e828, _e829)));
            let _e833 = n_19;
            param_272 = _e833;
            let _e834 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
            local_50 = _e834;
        }
        let _e835 = local_50;
        n_19 = _e835;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8039_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e839 = unnamed_1.cascadeView[3u];
        phi_8039_ = (_e839 < 0.5f);
    }
    let _e842 = phi_8039_;
    phi_8047_ = _e842;
    if !(_e842) {
        let _e844 = n_19;
        let _e845 = l_7;
        phi_8047_ = (dot(_e844, _e845) > 0f);
    }
    let _e849 = phi_8047_;
    let _e850 = translucent;
    let _e852 = isSoft;
    let _e854 = isStrand;
    let _e855 = (((_e849 || _e850) || _e852) || _e854);
    phi_8059_ = _e855;
    if !(_e855) {
        let _e857 = debugView_u0028_();
        phi_8059_ = (_e857 == 9i);
    }
    let _e860 = phi_8059_;
    if _e860 {
        let _e861 = surfaceNormal;
        param_273 = _e861;
        let _e862 = n_19;
        param_274 = _e862;
        let _e863 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
        let _e864 = translucent;
        phi_8074_ = _e864;
        if _e864 {
            let _e865 = n_19;
            let _e866 = l_7;
            phi_8074_ = (dot(_e865, _e866) < 0f);
        }
        let _e870 = phi_8074_;
        if _e870 {
            let _e873 = unnamed.drawThin[3u];
            local_51 = _e873;
        } else {
            local_51 = 0f;
        }
        param_275 = _e863;
        let _e874 = dpdx_4;
        param_276 = _e874;
        let _e875 = dpdy_4;
        param_277 = _e875;
        let _e876 = depthSlope_1;
        param_278 = _e876;
        let _e877 = local_51;
        param_279 = _e877;
        let _e878 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_275), (&param_276), (&param_277), (&param_278), (&param_279));
        shadow_3 = _e878;
        let _e879 = shadow_3;
        if (_e879 > 0f) {
            let _e881 = isStrand;
            if _e881 {
                let _e882 = shadedBase;
                param_280 = _e882;
                let _e883 = roughness_9;
                param_281 = _e883;
                param_282 = 1f;
                let _e884 = strand;
                param_283 = _e884;
                let _e885 = v_12;
                param_284 = _e885;
                let _e886 = l_7;
                param_285 = _e886;
                let _e887 = shadow_3;
                param_286 = _e887;
                let _e888 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
                direct_1 = _e888;
            } else {
                let _e889 = isSoft;
                if _e889 {
                    let _e890 = shadedBase;
                    param_287 = _e890;
                    let _e891 = roughness_9;
                    param_288 = _e891;
                    param_289 = 1f;
                    let _e892 = scatter_2;
                    param_290 = _e892;
                    let _e893 = n_19;
                    param_291 = _e893;
                    let _e894 = smoothNormal_1;
                    param_292 = _e894;
                    let _e895 = v_12;
                    param_293 = _e895;
                    let _e896 = l_7;
                    param_294 = _e896;
                    let _e897 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293), (&param_294));
                    let _e898 = shadow_3;
                    param_295 = _e898;
                    let _e899 = scatter_2;
                    param_296 = _e899;
                    let _e900 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_295), (&param_296));
                    let _e901 = shadow_3;
                    direct_1 = (_e897 * (_e900 / vec3(_e901)));
                } else {
                    let _e905 = shadedBase;
                    param_297 = _e905;
                    let _e906 = metallic_5;
                    param_298 = _e906;
                    let _e907 = roughness_9;
                    param_299 = _e907;
                    param_300 = 1f;
                    let _e908 = n_19;
                    param_301 = _e908;
                    let _e909 = v_12;
                    param_302 = _e909;
                    let _e910 = l_7;
                    param_303 = _e910;
                    let _e911 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                    direct_1 = _e911;
                }
            }
            let _e912 = translucent;
            if _e912 {
                let _e913 = farBase;
                let _e914 = n_19;
                let _e915 = l_7;
                let _e921 = direct_1;
                direct_1 = (_e921 + (_e913 * (0.96f * max(-(dot(_e914, _e915)), 0f))));
            }
            let _e925 = unnamed_1.skyLight[0i];
            let _e927 = shadow_3;
            let _e929 = direct_1;
            direct_1 = (_e929 * (_e925.xyz * _e927));
        }
    }
    first_3 = 0i;
    count_5 = 0i;
    let _e934 = unnamed_1.localLights[0i][0u];
    clustered = (_e934 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e936 = clustered;
    if _e936 {
        let _e939 = unnamed_1.localLights[1i];
        grid_3 = _e939;
        let _e942 = unnamed_1.localLights[2i];
        slices = _e942;
        let _e943 = screenPosition;
        let _e946 = screenPosition[2u];
        ndc_5 = (_e943.xy / vec2(_e946));
        let _e949 = ndc_5;
        let _e953 = grid_3;
        let _e957 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e949 * 0.5f) + vec2(0.5f)) * _e953.xy)), vec2<f32>(0f, 0f), (_e957.xy - vec2(1f))));
        let _e963 = world;
        let _e965 = unnamed.camera;
        range_3 = length((_e963 - _e965.xyz));
        let _e969 = range_3;
        let _e971 = slices[0u];
        if (_e969 <= _e971) {
            local_52 = 0i;
        } else {
            let _e973 = range_3;
            let _e975 = slices[0u];
            let _e979 = slices[1u];
            local_52 = i32(floor((log((_e973 / _e975)) * _e979)));
        }
        let _e983 = local_52;
        slice = _e983;
        let _e984 = slice;
        let _e986 = grid_3[2u];
        if (_e984 < i32(_e986)) {
            let _e989 = slice;
            let _e991 = grid_3[1u];
            let _e995 = tile_4[1u];
            let _e998 = grid_3[0u];
            let _e1002 = tile_4[0u];
            cluster = ((((_e989 * i32(_e991)) + _e995) * i32(_e998)) + _e1002);
            let _e1005 = grid_3[3u];
            let _e1007 = cluster;
            param_304 = (i32(_e1005) + (_e1007 / 2i));
            let _e1010 = lightTexel_u0028_i1_u003b((&param_304));
            ranges = _e1010;
            let _e1011 = cluster;
            if ((_e1011 & 1i) == 0i) {
                let _e1014 = ranges;
                local_53 = _e1014.xy;
            } else {
                let _e1016 = ranges;
                local_53 = _e1016.zw;
            }
            let _e1018 = local_53;
            entry = _e1018;
            let _e1020 = entry[0u];
            first_3 = i32(_e1020);
            let _e1023 = entry[1u];
            count_5 = i32(_e1023);
        }
    }
    k_3 = 0i;
    loop {
        let _e1025 = k_3;
        let _e1026 = count_5;
        if (_e1025 < _e1026) {
            let _e1028 = first_3;
            let _e1029 = k_3;
            item = (_e1028 + _e1029);
            let _e1034 = unnamed_1.localLights[2i][2u];
            let _e1036 = item;
            param_305 = (i32(_e1034) + (_e1036 / 4i));
            let _e1039 = lightTexel_u0028_i1_u003b((&param_305));
            let _e1040 = item;
            let _e1041 = (_e1040 & 3i);
            i_8 = i32(select(select(select(_e1039[0i], _e1039[1i], (1i == _e1041)), _e1039[2i], (2i == _e1041)), _e1039[3i], (3i == _e1041)));
            let _e1057 = i_8;
            offset_13 = (4i * _e1057);
            let _e1059 = offset_13;
            param_306 = _e1059;
            let _e1060 = lightTexel_u0028_i1_u003b((&param_306));
            source = _e1060;
            let _e1061 = offset_13;
            param_307 = (_e1061 + 1i);
            let _e1063 = lightTexel_u0028_i1_u003b((&param_307));
            intensity_1 = _e1063;
            let _e1064 = intensity_1;
            if !(any((_e1064.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1069 = source;
            let _e1071 = world;
            delta = (_e1069.xyz - _e1071);
            let _e1073 = delta;
            let _e1074 = delta;
            d2_ = dot(_e1073, _e1074);
            let _e1077 = source[3u];
            let _e1079 = source[3u];
            r2_ = (_e1077 * _e1079);
            let _e1081 = d2_;
            let _e1083 = d2_;
            let _e1084 = r2_;
            if ((_e1081 <= 0.00000000000000000001f) || (_e1083 >= _e1084)) {
                continue;
            }
            let _e1087 = delta;
            let _e1088 = d2_;
            toward = (_e1087 * inverseSqrt(_e1088));
            let _e1092 = intensity_1[3u];
            spot_1 = (_e1092 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1095 = intensity_1[3u];
            if (abs((_e1095 - 0.5f)) > 1f) {
                let _e1102 = unnamed_1.localLights[1i][3u];
                let _e1104 = i_8;
                let _e1108 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1102) + (3i * (_e1104 - i32(_e1108))));
                let _e1113 = moreAt;
                param_308 = _e1113;
                let _e1114 = lightTexel_u0028_i1_u003b((&param_308));
                lampMore = _e1114;
                let _e1116 = lampMore[0u];
                let _e1120 = unnamed.drawLayers[0u];
                if ((i32(_e1116) & i32(_e1120)) == 0i) {
                    continue;
                }
                let _e1125 = lampMore[2u];
                isArea = (_e1125 > 0f);
                let _e1127 = isArea;
                if _e1127 {
                    spot_1 = false;
                    let _e1128 = moreAt;
                    param_309 = (_e1128 + 1i);
                    let _e1130 = lightTexel_u0028_i1_u003b((&param_309));
                    areaSide_2 = _e1130;
                    let _e1131 = moreAt;
                    param_310 = (_e1131 + 2i);
                    let _e1133 = lightTexel_u0028_i1_u003b((&param_310));
                    areaRise_2 = _e1133;
                }
            }
            let _e1134 = translucent;
            let _e1135 = isSoft;
            let _e1137 = isStrand;
            litThrough = ((_e1134 || _e1135) || _e1137);
            let _e1139 = n_19;
            let _e1140 = toward;
            let _e1143 = litThrough;
            let _e1146 = isArea;
            if (((dot(_e1139, _e1140) <= 0f) && !(_e1143)) && !(_e1146)) {
                continue;
            }
            let _e1149 = d2_;
            let _e1150 = r2_;
            ratio = (_e1149 / _e1150);
            let _e1152 = ratio;
            let _e1153 = ratio;
            cutoff = max(0f, (1f - (_e1152 * _e1153)));
            let _e1157 = cutoff;
            let _e1158 = cutoff;
            let _e1160 = d2_;
            attenuation = ((_e1157 * _e1158) / max(_e1160, 0.0001f));
            let _e1164 = lampMore[1u];
            if (_e1164 != 0f) {
                let _e1166 = d2_;
                let _e1169 = lampMore[1u];
                let _e1171 = attenuation;
                attenuation = (_e1171 * pow(max(_e1166, 0.0001f), _e1169));
            }
            let _e1173 = offset_13;
            param_311 = (_e1173 + 2i);
            let _e1175 = lightTexel_u0028_i1_u003b((&param_311));
            cone = _e1175;
            let _e1176 = offset_13;
            param_312 = (_e1176 + 3i);
            let _e1178 = lightTexel_u0028_i1_u003b((&param_312));
            settings_1 = _e1178;
            shadowSpread_1 = 1f;
            let _e1179 = spot_1;
            if _e1179 {
                let _e1180 = cone;
                let _e1182 = toward;
                angle = dot(_e1180.xyz, -(_e1182));
                let _e1185 = angle;
                let _e1187 = cone[3u];
                if (_e1185 <= _e1187) {
                    continue;
                }
                let _e1190 = settings_1[0u];
                let _e1192 = cone[3u];
                if (_e1190 > _e1192) {
                    let _e1195 = cone[3u];
                    let _e1197 = settings_1[0u];
                    let _e1198 = angle;
                    let _e1200 = attenuation;
                    attenuation = (_e1200 * smoothstep(_e1195, _e1197, _e1198));
                }
                let _e1203 = cone[3u];
                let _e1205 = cone[3u];
                let _e1211 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1203 * _e1205)))) / max(0.001f, _e1211));
                let _e1214 = shadowSpread_1;
                if (_e1214 > 1f) {
                    let _e1216 = shadowSpread_1;
                    let _e1217 = angle;
                    shadowSpread_1 = max(1f, (_e1216 * _e1217));
                }
            }
            seen_1 = 1f;
            let _e1221 = settings_1[1u];
            if (_e1221 > 0.5f) {
                let _e1223 = d2_;
                let _e1226 = settings_1[1u];
                param_313 = _e1226;
                let _e1227 = spot_1;
                param_314 = _e1227;
                let _e1228 = source;
                param_315 = _e1228.xyz;
                let _e1230 = toward;
                param_316 = _e1230;
                param_317 = sqrt(_e1223);
                let _e1231 = shadowSpread_1;
                param_318 = _e1231;
                let _e1232 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_313), (&param_314), (&param_315), (&param_316), (&param_317), (&param_318));
                seen_1 = _e1232;
            }
            let _e1234 = lampMore[3u];
            if (_e1234 > 0.5f) {
                let _e1237 = lampMore[3u];
                let _e1240 = world;
                let _e1241 = smokeBall;
                let _e1245 = smokeBall[3u];
                let _e1246 = toward;
                let _e1249 = source;
                let _e1252 = i_8;
                param_319 = _e1252;
                param_320 = (i32(_e1237) - 1i);
                param_321 = (((_e1240 + _e1241.xyz) + (_e1246 * _e1245)) - _e1249.xyz);
                let _e1253 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_319), (&param_320), (&param_321));
                let _e1254 = seen_1;
                seen_1 = (_e1254 * _e1253);
            }
            let _e1256 = seen_1;
            let _e1257 = attenuation;
            attenuation = (_e1257 * _e1256);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1259 = isArea;
            if _e1259 {
                let _e1260 = cone;
                let _e1262 = toward;
                if (dot(_e1260.xyz, _e1262) >= 0f) {
                    continue;
                }
                let _e1265 = delta;
                param_322 = _e1265;
                let _e1266 = areaSide_2;
                param_323 = _e1266.xyz;
                let _e1268 = areaRise_2;
                param_324 = _e1268.xyz;
                let _e1270 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324));
                areaArriving = _e1270;
                let _e1271 = areaArriving;
                solidAngle_1 = length(_e1271);
                let _e1273 = solidAngle_1;
                if (_e1273 <= 0.000000001f) {
                    continue;
                }
                let _e1275 = areaArriving;
                let _e1276 = solidAngle_1;
                toward = (_e1275 / vec3(_e1276));
                let _e1279 = d2_;
                let _e1281 = solidAngle_1;
                let _e1284 = lampMore[2u];
                let _e1286 = attenuation;
                attenuation = (_e1286 * ((max(_e1279, 0.0001f) * _e1281) / _e1284));
                let _e1288 = n_19;
                let _e1289 = toward;
                areaUpright = dot(_e1288, _e1289);
                let _e1291 = litThrough;
                if !(_e1291) {
                    let _e1293 = solidAngle_1;
                    let _e1295 = areaUpright;
                    param_325 = _e1295;
                    param_326 = (_e1293 / 3.1415927f);
                    let _e1296 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_325), (&param_326));
                    areaRisen = _e1296;
                    let _e1297 = shadedBase;
                    param_327 = _e1297;
                    let _e1298 = metallic_5;
                    param_328 = _e1298;
                    let _e1299 = roughness_9;
                    param_329 = _e1299;
                    let _e1301 = settings_1[3u];
                    param_330 = _e1301;
                    let _e1302 = n_19;
                    param_331 = _e1302;
                    let _e1303 = v_12;
                    param_332 = _e1303;
                    let _e1304 = delta;
                    param_333 = _e1304;
                    let _e1305 = areaSide_2;
                    param_334 = _e1305.xyz;
                    let _e1307 = areaRise_2;
                    param_335 = _e1307.xyz;
                    let _e1309 = cone;
                    param_336 = _e1309.xyz;
                    let _e1311 = solidAngle_1;
                    param_337 = _e1311;
                    let _e1312 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337));
                    lampHighlight = _e1312;
                    let _e1313 = toward;
                    let _e1314 = n_19;
                    let _e1315 = areaUpright;
                    areaLeaning = (_e1313 - (_e1314 * _e1315));
                    let _e1318 = areaLeaning;
                    areaTilt = length(_e1318);
                    let _e1320 = areaTilt;
                    if (_e1320 > 0.00001f) {
                        let _e1322 = n_19;
                        let _e1323 = areaRisen;
                        let _e1325 = areaLeaning;
                        let _e1326 = areaRisen;
                        let _e1327 = areaRisen;
                        let _e1332 = areaTilt;
                        toward = ((_e1322 * _e1323) + (_e1325 * (sqrt(max(0f, (1f - (_e1326 * _e1327)))) / _e1332)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1337 = isStrand;
            if _e1337 {
                let _e1338 = shadedBase;
                param_338 = _e1338;
                let _e1339 = roughness_9;
                param_339 = _e1339;
                let _e1341 = settings_1[3u];
                param_340 = _e1341;
                let _e1342 = strand;
                param_341 = _e1342;
                let _e1343 = v_12;
                param_342 = _e1343;
                let _e1344 = toward;
                param_343 = _e1344;
                let _e1345 = seen_1;
                param_344 = _e1345;
                let _e1346 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344));
                reflected = _e1346;
            } else {
                let _e1347 = isSoft;
                if _e1347 {
                    let _e1348 = shadedBase;
                    param_345 = _e1348;
                    let _e1349 = roughness_9;
                    param_346 = _e1349;
                    let _e1351 = settings_1[3u];
                    param_347 = _e1351;
                    let _e1352 = scatter_2;
                    param_348 = _e1352;
                    let _e1353 = n_19;
                    param_349 = _e1353;
                    let _e1354 = smoothNormal_1;
                    param_350 = _e1354;
                    let _e1355 = v_12;
                    param_351 = _e1355;
                    let _e1356 = toward;
                    param_352 = _e1356;
                    let _e1357 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352));
                    let _e1358 = seen_1;
                    param_353 = _e1358;
                    let _e1359 = scatter_2;
                    param_354 = _e1359;
                    let _e1360 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_353), (&param_354));
                    let _e1361 = seen_1;
                    reflected = (_e1357 * (_e1360 / vec3(max(_e1361, 0.00001f))));
                } else {
                    let _e1366 = shadedBase;
                    param_355 = _e1366;
                    let _e1367 = metallic_5;
                    param_356 = _e1367;
                    let _e1368 = roughness_9;
                    param_357 = _e1368;
                    let _e1370 = settings_1[3u];
                    param_358 = _e1370;
                    let _e1371 = n_19;
                    param_359 = _e1371;
                    let _e1372 = v_12;
                    param_360 = _e1372;
                    let _e1373 = toward;
                    param_361 = _e1373;
                    let _e1374 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361));
                    reflected = _e1374;
                }
            }
            let _e1375 = lampHighlight;
            let _e1376 = reflected;
            reflected = (_e1376 + _e1375);
            let _e1378 = translucent;
            if _e1378 {
                let _e1379 = farBase;
                let _e1380 = n_19;
                let _e1381 = toward;
                let _e1387 = reflected;
                reflected = (_e1387 + (_e1379 * (0.96f * max(-(dot(_e1380, _e1381)), 0f))));
            }
            let _e1389 = reflected;
            let _e1390 = intensity_1;
            let _e1393 = attenuation;
            let _e1396 = direct_1;
            direct_1 = (_e1396 + ((_e1389 * _e1390.xyz) * (_e1393 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1398 = k_3;
            k_3 = (_e1398 + 1i);
        }
    }
    let _e1400 = isStrand;
    if _e1400 {
        let _e1401 = roughness_9;
        local_54 = max(_e1401, 0.8f);
    } else {
        let _e1403 = roughness_9;
        local_54 = _e1403;
    }
    let _e1404 = shadedBase;
    param_362 = _e1404;
    let _e1405 = metallic_5;
    param_363 = _e1405;
    let _e1406 = local_54;
    param_364 = _e1406;
    let _e1407 = ao_3;
    param_365 = _e1407;
    let _e1408 = n_19;
    param_366 = _e1408;
    let _e1409 = v_12;
    param_367 = _e1409;
    let _e1410 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368));
    let _e1411 = param_368;
    reflection_2 = _e1411;
    ambient_1 = _e1410;
    let _e1412 = translucent;
    if _e1412 {
        let _e1413 = n_19;
        let _e1415 = farBase;
        param_369 = _e1415;
        param_370 = 0f;
        param_371 = 1f;
        let _e1416 = ao_3;
        param_372 = _e1416;
        param_373 = -(_e1413);
        let _e1417 = v_12;
        param_374 = _e1417;
        let _e1418 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
        let _e1419 = param_375;
        mirrored = _e1419;
        behind_1 = _e1418;
        let _e1420 = behind_1;
        let _e1421 = mirrored;
        let _e1423 = ambient_1;
        ambient_1 = (_e1423 + (_e1420 - _e1421));
    }
    let _e1425 = shadedBase;
    param_376 = _e1425;
    let _e1426 = metallic_5;
    param_377 = _e1426;
    let _e1427 = ao_3;
    param_378 = _e1427;
    let _e1428 = n_19;
    param_379 = _e1428;
    let _e1429 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379));
    flash_1 = _e1429;
    let _e1430 = debugView_u0028_();
    view_1 = _e1430;
    let _e1431 = view_1;
    if (_e1431 != 0i) {
        let _e1433 = direct_1;
        let _e1434 = flash_1;
        let _e1438 = unnamed.sun[3u];
        let _e1440 = ambient_1;
        let _e1441 = reflection_2;
        let _e1445 = unnamed.sun[3u];
        let _e1447 = reflection_2;
        let _e1450 = unnamed.sun[3u];
        let _e1452 = view_1;
        param_380 = _e1452;
        let _e1453 = base_8;
        param_381 = _e1453.xyz;
        let _e1455 = n_19;
        param_382 = _e1455;
        let _e1456 = roughness_9;
        param_383 = _e1456;
        param_384 = ((_e1433 + _e1434) * _e1438);
        param_385 = ((_e1440 - _e1441) * _e1445);
        param_386 = (_e1447 * _e1450);
        let _e1457 = shadow_3;
        param_387 = _e1457;
        let _e1458 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387));
        return _e1458;
    }
    let _e1459 = flash_1;
    let _e1460 = ambient_1;
    ambient_1 = (_e1460 + _e1459);
    let _e1462 = direct_1;
    let _e1463 = ambient_1;
    let _e1465 = emission;
    param_388 = ((_e1462 + _e1463) + _e1465);
    let _e1467 = applyHaze_u0028_vf3_u003b((&param_388));
    let _e1470 = unnamed.sun[3u];
    radiance = (_e1467 * _e1470);
    let _e1473 = surfaceMode[1u];
    if (_e1473 > 0.5f) {
        let _e1475 = radiance;
        let _e1478 = clamp(_e1475, vec3(0f), vec3(65504f));
        let _e1480 = base_8[3u];
        return vec4<f32>(_e1478.x, _e1478.y, _e1478.z, _e1480);
    }
    let _e1485 = radiance;
    param_389 = _e1485;
    let _e1486 = linearToSrgb_u0028_vf3_u003b((&param_389));
    let _e1488 = base_8[3u];
    return vec4<f32>(_e1486.x, _e1486.y, _e1486.z, _e1488);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e345 = (*p_14);
    let _e348 = unnamed.impostorTile[0u];
    let _e352 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e345 * _e348) / vec3((6f * _e352))))) + vec3(512i));
    let _e361 = cell_4[0u];
    let _e365 = cell_4[1u];
    let _e370 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e361) * 2654435761u) ^ (bitcast<u32>(_e365) * 2246822519u)) ^ (bitcast<u32>(_e370) * 3266489917u));
    let _e374 = h_8;
    let _e375 = h_8;
    h_8 = ((_e374 ^ (_e375 >> u32(15i))) * 2146121005u);
    let _e380 = h_8;
    let _e381 = h_8;
    h_8 = ((_e380 ^ (_e381 >> u32(14i))) * 2221713035u);
    let _e386 = h_8;
    let _e387 = h_8;
    return (f32(((_e386 ^ (_e387 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_10: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e346 = (*lod);
    let _e351 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e346)))) / _e351.xy);
    let _e355 = (*cell_5);
    let _e356 = (*at_10);
    let _e357 = inset;
    let _e358 = inset;
    let _e365 = unnamed.impostorShape[1u];
    let _e368 = unnamed.impostorShape[2u];
    let _e371 = unnamed.impostorTile[3u];
    return ((_e355 + clamp(_e356, _e357, (vec2(1f) - _e358))) / vec2<f32>(_e365, (_e368 * (1f + _e371))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_23: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_1: f32;
    var wide: f32;
    var tall: f32;
    var size_5: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_11: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_10: vec2<f32>;
    var depth_2: f32;
    var param_390: vec2<f32>;
    var param_391: vec2<f32>;
    var param_392: f32;
    var reach_3: f32;
    var place_1: vec2<f32>;
    var param_393: vec2<f32>;
    var param_394: vec2<f32>;
    var param_395: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_396: vec3<f32>;
    var param_397: vec2<f32>;
    var param_398: vec2<f32>;
    var param_399: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_9277_: bool;
    var phi_9311_: bool;
    var phi_9317_: bool;
    var phi_9335_: bool;
    var phi_9345_: bool;

    let _e381 = (*view_2)[3u];
    if (_e381 <= 0f) {
        return;
    }
    let _e383 = (*view_2);
    d_23 = _e383.xyz;
    let _e386 = d_23[2u];
    let _e388 = d_23[0u];
    right = normalize(vec3<f32>(_e386, 0f, -(_e388)));
    let _e392 = d_23;
    let _e393 = right;
    up_1 = cross(_e392, _e393);
    let _e395 = d_23;
    level_1 = length(_e395.xz);
    let _e400 = unnamed.impostorCenter[3u];
    wide = _e400;
    let _e403 = unnamed.impostorShape[0u];
    tall = _e403;
    let _e404 = wide;
    let _e405 = tall;
    let _e406 = level_1;
    let _e408 = wide;
    let _e410 = d_23[1u];
    size_5 = vec2<f32>(_e404, ((_e405 * _e406) + (_e408 * _e410)));
    let _e414 = wide;
    let _e415 = level_1;
    let _e417 = tall;
    let _e419 = d_23[1u];
    deep = ((_e414 * _e415) + (_e417 * _e419));
    let _e422 = (*toward_1);
    let _e423 = d_23;
    lean = max(dot(_e422, _e423), 0.3f);
    let _e426 = cardPoint_1;
    let _e427 = right;
    let _e429 = cardPoint_1;
    let _e430 = up_1;
    at_11 = vec2<f32>(dot(_e426, _e427), dot(_e429, _e430));
    let _e433 = (*toward_1);
    let _e434 = right;
    let _e436 = (*toward_1);
    let _e437 = up_1;
    along_1 = vec2<f32>(dot(_e433, _e434), dot(_e436, _e437));
    let _e440 = at_11;
    let _e442 = size_5;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e440) / _e442));
    let _e445 = uv_10;
    param_390 = _e445;
    let _e446 = (*cell_6);
    param_391 = _e446;
    let _e447 = (*lod_1);
    param_392 = _e447;
    let _e448 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_390), (&param_391), (&param_392));
    let _e449 = (*lod_1);
    let _e450 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e448, _e449);
    depth_2 = ((_e450.z * 2f) - 1f);
    let _e454 = depth_2;
    let _e455 = deep;
    let _e457 = cardPoint_1;
    let _e458 = d_23;
    let _e461 = lean;
    reach_3 = (((_e454 * _e455) - dot(_e457, _e458)) / _e461);
    let _e463 = at_11;
    let _e464 = along_1;
    let _e465 = reach_3;
    let _e469 = size_5;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e463 + (_e464 * _e465))) / _e469));
    let _e472 = uv_10;
    let _e474 = any((_e472 < vec2<f32>(0f, 0f)));
    phi_9277_ = _e474;
    if !(_e474) {
        let _e476 = uv_10;
        phi_9277_ = any((_e476 > vec2<f32>(1f, 1f)));
    }
    let _e480 = phi_9277_;
    if _e480 {
        return;
    }
    let _e481 = uv_10;
    place_1 = _e481;
    let _e482 = uv_10;
    param_393 = _e482;
    let _e483 = (*cell_6);
    param_394 = _e483;
    let _e484 = (*lod_1);
    param_395 = _e484;
    let _e485 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_393), (&param_394), (&param_395));
    uv_10 = _e485;
    let _e486 = uv_10;
    let _e487 = (*lod_1);
    let _e488 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e486, _e487);
    base_9 = _e488;
    order = 0f;
    let _e490 = cardAutumn_1[3u];
    let _e491 = (_e490 < 1f);
    phi_9311_ = _e491;
    if !(_e491) {
        let _e494 = viewColumns_1[3u];
        phi_9311_ = (_e494 > 0f);
    }
    let _e497 = phi_9311_;
    phi_9317_ = _e497;
    if _e497 {
        let _e499 = base_9[3u];
        phi_9317_ = (_e499 > 0f);
    }
    let _e502 = phi_9317_;
    if _e502 {
        let _e503 = cardPoint_1;
        let _e504 = (*toward_1);
        let _e505 = reach_3;
        param_396 = (_e503 + (_e504 * _e505));
        let _e508 = impostorOrder_u0028_vf3_u003b((&param_396));
        order = _e508;
    }
    let _e510 = cardAutumn_1[3u];
    let _e511 = (_e510 < 1f);
    phi_9335_ = _e511;
    if _e511 {
        let _e513 = base_9[3u];
        phi_9335_ = (_e513 > 0f);
    }
    let _e516 = phi_9335_;
    phi_9345_ = _e516;
    if _e516 {
        let _e517 = order;
        let _e521 = cardAutumn_1[3u];
        phi_9345_ = (((_e517 * 0.998f) + 0.001f) >= _e521);
    }
    let _e524 = phi_9345_;
    if _e524 {
        let _e525 = (*cell_6);
        let _e528 = unnamed.impostorShape[2u];
        let _e531 = place_1;
        param_397 = _e531;
        param_398 = (_e525 + vec2<f32>(0f, _e528));
        let _e532 = (*lod_1);
        param_399 = _e532;
        let _e533 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_397), (&param_398), (&param_399));
        uv_10 = _e533;
        let _e534 = uv_10;
        let _e535 = (*lod_1);
        let _e536 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e534, _e535);
        base_9 = _e536;
    }
    let _e538 = (*view_2)[3u];
    let _e540 = base_9[3u];
    weight_1 = (_e538 * _e540);
    let _e542 = weight_1;
    if (_e542 <= 0f) {
        return;
    }
    let _e544 = weight_1;
    let _e546 = (*sum).alpha;
    (*sum).alpha = (_e546 + _e544);
    let _e549 = weight_1;
    let _e550 = reach_3;
    let _e553 = (*sum).reach;
    (*sum).reach = (_e553 + (_e549 * _e550));
    let _e556 = uv_10;
    let _e557 = (*lod_1);
    let _e558 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e556, _e557);
    shape_1 = _e558;
    let _e559 = shape_1;
    tilt = ((_e559.xy * 2f) - vec2(1f));
    let _e564 = uv_10;
    let _e565 = (*lod_1);
    let _e568 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e564, max((_e565 - 1f), 0f));
    rough = _e568;
    let _e570 = viewColumns_1[3u];
    let _e572 = viewRows_1[3u];
    if ((_e570 + _e572) > 0f) {
        let _e576 = viewColumns_1[3u];
        let _e578 = order;
        turned = clamp(((_e576 * 1.6f) - (0.6f * (1f - _e578))), 0f, 1f);
        let _e584 = viewRows_1[3u];
        let _e587 = cardAutumn_1;
        let _e589 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e584)), _e587.xyz, vec3(_e589));
        let _e592 = leaf;
        let _e594 = rough[3u];
        let _e597 = base_9;
        let _e599 = (_e597.xyz * mix(vec3<f32>(1f, 1f, 1f), _e592, vec3(_e594)));
        base_9[0u] = _e599.x;
        base_9[1u] = _e599.y;
        base_9[2u] = _e599.z;
    }
    let _e606 = weight_1;
    let _e607 = base_9;
    let _e611 = (*sum).color;
    (*sum).color = (_e611 + (_e607.xyz * _e606));
    let _e614 = weight_1;
    let _e615 = right;
    let _e617 = tilt[0u];
    let _e619 = up_1;
    let _e621 = tilt[1u];
    let _e624 = d_23;
    let _e625 = tilt;
    let _e626 = tilt;
    let _e635 = (*sum).normal;
    (*sum).normal = (_e635 + ((((_e615 * _e617) + (_e619 * _e621)) + (_e624 * sqrt(max(0f, (1f - dot(_e625, _e626)))))) * _e614));
    let _e638 = weight_1;
    let _e639 = rough;
    let _e640 = _e639.xyz;
    let _e642 = shape_1[3u];
    let _e649 = (*sum).material;
    (*sum).material = (_e649 + (vec4<f32>(_e640.x, _e640.y, _e640.z, _e642) * _e638));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var ray_2: vec3<f32>;
    var range_4: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_400: vec4<f32>;
    var param_401: vec2<f32>;
    var param_402: vec3<f32>;
    var param_403: f32;
    var param_404: ImpostorPoint;
    var param_405: vec4<f32>;
    var param_406: vec2<f32>;
    var param_407: vec3<f32>;
    var param_408: f32;
    var param_409: ImpostorPoint;
    var param_410: vec4<f32>;
    var param_411: vec2<f32>;
    var param_412: vec3<f32>;
    var param_413: f32;
    var param_414: ImpostorPoint;
    var share_3: f32;
    var local_55: f32;

    let _e372 = unnamed.impostorTile;
    let _e377 = unnamed.impostorCenter[3u];
    let _e380 = unnamed.impostorShape[0u];
    texels = ((_e372.xy * 0.5f) / vec2<f32>(_e377, _e380));
    let _e383 = cardPoint_1;
    let _e384 = dpdx(_e383);
    dx_1 = _e384;
    let _e385 = cardPoint_1;
    let _e386 = dpdy(_e385);
    dy_1 = _e386;
    let _e387 = dx_1;
    let _e388 = dx_1;
    let _e390 = dy_1;
    let _e391 = dy_1;
    let _e398 = texels[0u];
    let _e400 = texels[1u];
    let _e407 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e387, _e388), dot(_e390, _e391)), 0.000000000001f))) + log2(max(_e398, _e400))) - 0.5f), 0f, _e407);
    let _e409 = cardEye_1;
    let _e411 = cardPoint_1;
    ray_2 = (_e409.xyz - _e411);
    let _e413 = ray_2;
    range_4 = length(_e413);
    let _e415 = ray_2;
    let _e416 = range_4;
    toward_2 = (_e415 / vec3(_e416));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e420 = viewColumns_1[0u];
    let _e422 = viewRows_1[0u];
    let _e424 = view0_1;
    param_400 = _e424;
    param_401 = vec2<f32>(_e420, _e422);
    let _e425 = toward_2;
    param_402 = _e425;
    let _e426 = lod_2;
    param_403 = _e426;
    let _e427 = sum_1;
    param_404 = _e427;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_400), (&param_401), (&param_402), (&param_403), (&param_404));
    let _e428 = param_404;
    sum_1 = _e428;
    let _e430 = sum_1.alpha;
    let _e432 = view1_1[3u];
    let _e435 = view2_1[3u];
    if (((_e430 + _e432) + _e435) >= 0.49f) {
        let _e439 = viewColumns_1[1u];
        let _e441 = viewRows_1[1u];
        let _e443 = view1_1;
        param_405 = _e443;
        param_406 = vec2<f32>(_e439, _e441);
        let _e444 = toward_2;
        param_407 = _e444;
        let _e445 = lod_2;
        param_408 = _e445;
        let _e446 = sum_1;
        param_409 = _e446;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_405), (&param_406), (&param_407), (&param_408), (&param_409));
        let _e447 = param_409;
        sum_1 = _e447;
    }
    let _e449 = sum_1.alpha;
    let _e451 = view2_1[3u];
    if ((_e449 + _e451) >= 0.49f) {
        let _e455 = viewColumns_1[2u];
        let _e457 = viewRows_1[2u];
        let _e459 = view2_1;
        param_410 = _e459;
        param_411 = vec2<f32>(_e455, _e457);
        let _e460 = toward_2;
        param_412 = _e460;
        let _e461 = lod_2;
        param_413 = _e461;
        let _e462 = sum_1;
        param_414 = _e462;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_410), (&param_411), (&param_412), (&param_413), (&param_414));
        let _e463 = param_414;
        sum_1 = _e463;
    }
    let _e465 = sum_1.alpha;
    share_3 = (1f / max(_e465, 0.001f));
    let _e469 = sum_1.color;
    let _e470 = share_3;
    (*color) = (_e469 * _e470);
    let _e473 = sum_1.normal;
    (*normal_1) = _e473;
    let _e475 = sum_1.material;
    let _e476 = share_3;
    (*material) = (_e475 * _e476);
    let _e478 = cardPoint_1;
    let _e479 = toward_2;
    let _e481 = sum_1.reach;
    let _e482 = share_3;
    (*point) = (_e478 + (_e479 * (_e481 * _e482)));
    let _e487 = sum_1.reach;
    let _e488 = share_3;
    let _e490 = range_4;
    cardLift = min(((_e487 * _e488) / _e490), 0.95f);
    let _e494 = cardEye_1[3u];
    if (_e494 > 8f) {
        let _e497 = gl_FragCoord_1[2u];
        local_55 = _e497;
    } else {
        let _e499 = cardEye_1[3u];
        let _e501 = gl_FragCoord_1[2u];
        let _e503 = cardEye_1[3u];
        let _e505 = cardLift;
        local_55 = clamp((_e499 + ((_e501 - _e503) / (1f - _e505))), 0f, 1f);
    }
    let _e510 = local_55;
    gl_FragDepth = _e510;
    let _e511 = gl_FragDepth;
    gl_FragDepth = min((_e511 * 1.000001f), 1f);
    let _e515 = sum_1.alpha;
    return _e515;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_56: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: vec4<f32>;
    var param_418: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e352 = gl_FragCoord_1;
    let _e355 = unnamed.pixelToNdc;
    let _e359 = unnamed.pixelToNdc;
    let _e361 = ((_e352.xy * _e355.xy) + _e359.zw);
    let _e364 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e361.x, _e361.y, 1f, _e364);
    let _e369 = unnamed.drawMaterial;
    surfaceMode = _e369;
    let _e371 = unnamed.drawFactors;
    metalRoughOcclusion = _e371;
    let _e373 = unnamed.drawRegion;
    mapRegion = _e373;
    let _e374 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_415), (&param_416), (&param_417), (&param_418));
    let _e375 = param_415;
    albedo[0u] = _e375.x;
    albedo[1u] = _e375.y;
    albedo[2u] = _e375.z;
    let _e382 = param_416;
    facing_3 = _e382;
    let _e383 = param_417;
    bakedMaterial = _e383;
    let _e384 = param_418;
    local_56 = _e384;
    if (_e374 < 0.49f) {
        discard;
    }
    let _e386 = albedo;
    let _e388 = instanceTint_1;
    let _e389 = (_e386.xyz * _e388);
    albedo = vec4<f32>(_e389.x, _e389.y, _e389.z, 1f);
    let _e394 = turn0_1;
    let _e395 = _e394.xyz;
    let _e396 = turn1_1;
    let _e397 = _e396.xyz;
    let _e398 = turn2_1;
    let _e399 = _e398.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e395.x, _e395.y, _e395.z), vec3<f32>(_e397.x, _e397.y, _e397.z), vec3<f32>(_e399.x, _e399.y, _e399.z));
    let _e414 = turn0_1[3u];
    let _e416 = turn1_1[3u];
    let _e418 = turn2_1[3u];
    let _e420 = turn;
    let _e422 = unnamed.impostorCenter;
    let _e424 = local_56;
    let _e428 = swayed_1;
    world = ((vec3<f32>(_e414, _e416, _e418) + (_e420 * (_e422.xyz + _e424))) + _e428);
    let _e431 = turn[0];
    let _e433 = turn[0];
    let _e436 = turn[1];
    let _e438 = turn[1];
    let _e441 = turn[2];
    let _e443 = turn[2];
    lengths = vec3<f32>(dot(_e431, _e433), dot(_e436, _e438), dot(_e441, _e443));
    let _e446 = turn;
    let _e447 = facing_3;
    let _e448 = lengths;
    param_419 = (_e446 * (_e447 / max(_e448, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_420 = vec3<f32>(0f, 1f, 0f);
    let _e452 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_419), (&param_420));
    surfaceNormal = _e452;
    let _e453 = physicalColor_u0028_();
    pixel = _e453;
    let _e454 = debugView_u0028_();
    if (_e454 == 0i) {
        let _e456 = softEdge_u0028_();
        let _e458 = pixel[3u];
        pixel[3u] = (_e458 * _e456);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_15: ptr<function, vec3<f32>>, n_20: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_4: f32;
    var size_6: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area: f32;
    var local_57: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_4: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_11: vec2<f32>;
    var center_2: vec2<f32>;
    var d_24: f32;
    var offset_14: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_16: vec3<f32>;
    var gap_4: f32;
    var phi_1715_: bool;
    var phi_1723_: bool;
    var phi_1769_: bool;
    var phi_1901_: bool;
    var phi_1908_: bool;

    let _e375 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e375;
    let _e376 = reach_4;
    let _e378 = (NO_CONTACT_SHADOWS || (_e376 <= 0f));
    phi_1715_ = _e378;
    if !(_e378) {
        let _e382 = unnamed.drawLayers[1u];
        phi_1715_ = (_e382 > 0.5f);
    }
    let _e385 = phi_1715_;
    phi_1723_ = _e385;
    if !(_e385) {
        let _e387 = (*n_20);
        let _e388 = (*l_8);
        phi_1723_ = (dot(_e387, _e388) <= 0f);
    }
    let _e392 = phi_1723_;
    if _e392 {
        return 1f;
    }
    let _e393 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e393));
    let _e397 = unnamed_1.cameraViewProjection;
    let _e398 = (*p_15);
    origin_3 = (_e397 * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f));
    let _e405 = unnamed_1.cameraViewProjection;
    let _e406 = (*l_8);
    let _e407 = reach_4;
    let _e408 = (_e406 * _e407);
    delta_1 = (_e405 * vec4<f32>(_e408.x, _e408.y, _e408.z, 0f));
    let _e414 = origin_3;
    let _e415 = delta_1;
    end = (_e414 + _e415);
    let _e418 = origin_3[3u];
    let _e419 = (_e418 <= 0f);
    phi_1769_ = _e419;
    if !(_e419) {
        let _e422 = end[3u];
        phi_1769_ = (_e422 <= 0f);
    }
    let _e425 = phi_1769_;
    if _e425 {
        return 1f;
    }
    let _e426 = origin_3;
    let _e429 = origin_3[3u];
    screen = (_e426.xy / vec2(_e429));
    let _e432 = end;
    let _e435 = end[3u];
    let _e438 = screen;
    let _e440 = size_6;
    pixels = length((((_e432.xy / vec2(_e435)) - _e438) * (_e440 * 0.5f)));
    let _e444 = pixels;
    if (_e444 <= 1f) {
        return 1f;
    }
    let _e446 = pixels;
    weight_2 = smoothstep(1f, 4f, _e446);
    let _e448 = (*dpdx_5);
    let _e449 = (*dpdy_5);
    plane_12 = cross(_e448, _e449);
    let _e451 = plane_12;
    let _e452 = plane_12;
    area = dot(_e451, _e452);
    let _e454 = area;
    if (_e454 > 0.00000000000000000001f) {
        let _e456 = plane_12;
        let _e457 = area;
        local_57 = (_e456 * inverseSqrt(_e457));
    } else {
        let _e460 = (*n_20);
        local_57 = _e460;
    }
    let _e461 = local_57;
    plane_12 = _e461;
    let _e462 = plane_12;
    let _e463 = (*l_8);
    if (dot(_e462, _e463) < 0f) {
        let _e466 = plane_12;
        plane_12 = -(_e466);
    }
    let _e468 = reach_4;
    let _e470 = (*dpdx_5);
    let _e472 = (*dpdy_5);
    clearance = max((0.01f * _e468), (0.1f * min(length(_e470), length(_e472))));
    let _e477 = origin_3;
    let _e479 = unnamed_1.cameraViewProjection;
    let _e480 = plane_12;
    let _e481 = reach_4;
    let _e483 = (_e480 * (0.02f * _e481));
    start_2 = (_e477 + (_e479 * vec4<f32>(_e483.x, _e483.y, _e483.z, 0f)));
    k_4 = 1i;
    loop {
        let _e490 = k_4;
        if (_e490 <= 8i) {
            let _e492 = k_4;
            t_3 = (f32(_e492) / 8f);
            let _e495 = start_2;
            let _e496 = delta_1;
            let _e497 = t_3;
            clip_4 = (_e495 + (_e496 * _e497));
            let _e501 = clip_4[3u];
            if (_e501 <= 0f) {
                break;
            }
            let _e503 = clip_4;
            let _e506 = clip_4[3u];
            ndc_6 = (_e503.xyz / vec3(_e506));
            let _e509 = ndc_6;
            let _e513 = any((abs(_e509.xy) > vec2<f32>(1f, 1f)));
            phi_1901_ = _e513;
            if !(_e513) {
                let _e516 = ndc_6[2u];
                phi_1901_ = (_e516 < 0f);
            }
            let _e519 = phi_1901_;
            phi_1908_ = _e519;
            if !(_e519) {
                let _e522 = ndc_6[2u];
                phi_1908_ = (_e522 > 1f);
            }
            let _e525 = phi_1908_;
            if _e525 {
                break;
            }
            let _e526 = ndc_6;
            let _e531 = size_6;
            let _e533 = size_6;
            let _e540 = size_6;
            uv_11 = ((floor(clamp((((_e526.xy * 0.5f) + vec2(0.5f)) * _e531), vec2<f32>(0f, 0f), (_e533 - vec2(1f)))) + vec2(0.5f)) / _e540);
            let _e542 = uv_11;
            center_2 = ((_e542 * 2f) - vec2(1f));
            let _e547 = uv_11[1u];
            uv_11[1u] = (1f - _e547);
            let _e550 = uv_11;
            let _e551 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e550, 0f);
            d_24 = _e551.x;
            let _e553 = d_24;
            let _e555 = ndc_6[2u];
            if (_e553 <= _e555) {
                continue;
            }
            let _e557 = uv_11;
            let _e558 = size_6;
            let _e560 = gl_FragCoord_1;
            offset_14 = ((_e557 * _e558) - _e560.xy);
            let _e564 = gl_FragCoord_1[2u];
            let _e565 = (*depthSlope_2);
            let _e566 = offset_14;
            expected = (_e564 + dot(_e565, _e566));
            let _e569 = d_24;
            let _e570 = expected;
            let _e574 = gl_FragCoord_1[2u];
            let _e578 = offset_14[0u];
            let _e582 = offset_14[1u];
            if (abs((_e569 - _e570)) <= ((0.0000001f + (0.000002f * _e574)) * ((1f + abs(_e578)) + abs(_e582)))) {
                continue;
            }
            let _e588 = unnamed_1.cameraInverse;
            let _e589 = center_2;
            let _e590 = d_24;
            hit_2 = (_e588 * vec4<f32>(_e589.x, _e589.y, _e590, 1f));
            let _e596 = hit_2[3u];
            let _e597 = hit_2;
            let _e600 = (_e597.xyz / vec3(_e596));
            hit_2[0u] = _e600.x;
            hit_2[1u] = _e600.y;
            hit_2[2u] = _e600.z;
            let _e607 = hit_2;
            let _e609 = (*p_15);
            let _e611 = plane_12;
            let _e613 = clearance;
            if (dot((_e607.xyz - _e609), _e611) <= _e613) {
                continue;
            }
            let _e615 = (*p_15);
            let _e616 = plane_12;
            let _e618 = (*l_8);
            let _e619 = t_3;
            let _e622 = reach_4;
            q_16 = (_e615 + (((_e616 * 0.02f) + (_e618 * _e619)) * _e622));
            let _e626 = unnamed.camera;
            let _e628 = q_16;
            let _e631 = unnamed.camera;
            let _e633 = hit_2;
            gap_4 = (distance(_e626.xyz, _e628) - distance(_e631.xyz, _e633.xyz));
            let _e637 = gap_4;
            let _e638 = reach_4;
            let _e641 = gap_4;
            let _e642 = reach_4;
            if ((_e637 > (0.01f * _e638)) && (_e641 < _e642)) {
                let _e645 = k_4;
                let _e649 = weight_2;
                return mix(1f, (f32((_e645 - 1i)) / 8f), _e649);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e651 = k_4;
            k_4 = (_e651 + 1i);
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
