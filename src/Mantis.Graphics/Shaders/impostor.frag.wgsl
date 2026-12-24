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

    let _e364 = screenPosition[3u];
    reach = _e364;
    let _e365 = reach;
    if (_e365 <= 0f) {
        return 1f;
    }
    let _e367 = screenPosition;
    let _e370 = screenPosition[2u];
    ndc = (_e367.xy / vec2(_e370));
    let _e373 = ndc;
    uv = ((_e373 * 0.5f) + vec2(0.5f));
    let _e378 = uv[1u];
    uv[1u] = (1f - _e378);
    let _e381 = uv;
    let _e382 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e381, 0f);
    d = _e382.x;
    let _e384 = d;
    if (_e384 <= 0f) {
        return 1f;
    }
    let _e387 = unnamed_1.cameraInverse;
    let _e388 = ndc;
    let _e389 = d;
    hit = (_e387 * vec4<f32>(_e388.x, _e388.y, _e389, 1f));
    let _e395 = hit[3u];
    let _e396 = hit;
    let _e399 = (_e396.xyz / vec3(_e395));
    hit[0u] = _e399.x;
    hit[1u] = _e399.y;
    hit[2u] = _e399.z;
    let _e406 = hit;
    let _e408 = world;
    behind = (_e406.xyz - _e408);
    let _e410 = behind;
    let _e411 = world;
    let _e413 = unnamed.camera;
    if (dot(_e410, (_e411 - _e413.xyz)) > 0f) {
        let _e418 = behind;
        local = length(_e418);
    } else {
        local = 0f;
    }
    let _e420 = local;
    gap = _e420;
    let _e421 = reach;
    let _e422 = gap;
    return smoothstep(0f, _e421, _e422);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e356 = surfaceMode[3u];
    return i32(_e356);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e356 = (*c);
    (*c) = clamp(_e356, vec3(0f), vec3(1f));
    let _e360 = (*c);
    let _e365 = (*c);
    let _e367 = (*c);
    return select(((pow(_e360, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e365 * 12.92f), (_e367 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e356 = (*c_1);
    let _e362 = (*c_1);
    let _e365 = (*c_1);
    return select(pow(((_e356 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e362 / vec3(12.92f)), (_e365 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e358 = unnamed_1.hazeColors[1i];
    let _e360 = (*light);
    let _e363 = (*light);
    return (_e358.xyz * ((0.42f * pow(_e360, 38f)) + (0.29f * pow(_e363, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e359 = unnamed.sun;
    let _e362 = unnamed.sun;
    if (dot(_e359.xyz, _e362.xyz) > 0.00000000000000000001f) {
        let _e366 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e366, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e370 = local_1;
    away = _e370;
    let _e372 = unnamed.fog;
    let _e376 = unnamed_1.hazeColors[0i];
    let _e378 = away;
    return mix(_e372.xyz, _e376.xyz, vec3(_e378));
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

    let _e366 = unnamed.fog[3u];
    if (_e366 <= 0f) {
        let _e368 = (*c_2);
        return _e368;
    }
    let _e369 = world;
    let _e371 = unnamed.camera;
    path = (_e369 - _e371.xyz);
    let _e374 = path;
    dist = length(_e374);
    let _e376 = path;
    let _e377 = dist;
    let _e382 = unnamed.sun;
    light_2 = max(0f, dot((_e376 / vec3(max(_e377, 0.001f))), _e382.xyz));
    let _e388 = unnamed.fog[3u];
    let _e390 = dist;
    let _e395 = world[1u];
    air = (1f - exp(((-(_e388) * max(0f, (_e390 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e395 * 0.05f)), 0f, 1f))))));
    let _e404 = light_2;
    param = _e404;
    let _e405 = hazeColor_u0028_f1_u003b((&param));
    let _e406 = light_2;
    param_1 = _e406;
    let _e407 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e405 + _e407);
    let _e409 = (*c_2);
    let _e410 = airColor;
    param_2 = _e410;
    let _e411 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e412 = air;
    return mix(_e409, _e411, vec3(_e412));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e359 = unnamed_1.bakedLight[0i];
    let _e362 = (*x);
    let _e363 = (*y);
    let _e366 = textureLoad(environmentMapTexture, (vec2<i32>(_e359.xy) + vec2<i32>(_e362, _e363)), 0i);
    return _e366;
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

    let _e378 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e378.xyz);
    phi_5021_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e385 = unnamed_1.bakedLight[0i][2u];
        phi_5021_ = (_e385 < 0.5f);
    }
    let _e388 = phi_5021_;
    phi_5028_ = _e388;
    if !(_e388) {
        let _e391 = count[0u];
        phi_5028_ = (_e391 < 1i);
    }
    let _e394 = phi_5028_;
    if _e394 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e395 = world;
    let _e398 = unnamed_1.bakedLight[1i];
    let _e403 = unnamed_1.bakedLight[2i];
    cell = ((_e395 - _e398.xyz) / _e403.xyz);
    let _e406 = count;
    last = vec3<f32>((_e406 - vec3(1i)));
    let _e410 = cell;
    let _e412 = cell;
    let _e413 = last;
    beyond = max(-(_e410), (_e412 - _e413));
    let _e417 = beyond[0u];
    let _e419 = beyond[1u];
    let _e421 = beyond[2u];
    if (max(_e417, max(_e419, _e421)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e425 = cell;
    let _e429 = last;
    at = vec3<i32>(clamp(floor((_e425 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e429));
    let _e435 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e435) / 8i);
    let _e439 = at[2u];
    let _e441 = count[1u];
    let _e444 = at[1u];
    let _e447 = count[0u];
    let _e450 = at[0u];
    index = ((((_e439 * _e441) + _e444) * _e447) + _e450);
    let _e452 = index;
    let _e453 = columns;
    x_1 = ((_e452 - (i32(floor((f32(_e452) / f32(_e453)))) * _e453)) * 8i);
    let _e465 = unnamed_1.bakedLight[1i][3u];
    let _e467 = index;
    let _e468 = columns;
    y_1 = (i32(_e465) + ((_e467 / _e468) * 9i));
    let _e472 = x_1;
    param_3 = (_e472 + 3i);
    let _e474 = y_1;
    param_4 = _e474;
    let _e475 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e475.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e478 = (*n);
    across = vec4<f32>(1f, _e478.x, _e478.y, _e478.z);
    let _e483 = x_1;
    param_5 = _e483;
    let _e484 = y_1;
    param_6 = _e484;
    let _e485 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e486 = across;
    let _e488 = x_1;
    param_7 = (_e488 + 1i);
    let _e490 = y_1;
    param_8 = _e490;
    let _e491 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e492 = across;
    let _e494 = x_1;
    param_9 = (_e494 + 2i);
    let _e496 = y_1;
    param_10 = _e496;
    let _e497 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e498 = across;
    light_3 = vec3<f32>(dot(_e485, _e486), dot(_e491, _e492), dot(_e497, _e498));
    let _e501 = light_3;
    let _e505 = unnamed_1.skyLight[1i];
    let _e510 = unnamed.sun[3u];
    param_11 = ((max(_e501, vec3<f32>(0f, 0f, 0f)) * _e505.xyz) * _e510);
    let _e512 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e512;
}

fn debugDraw_u0028_() -> i32 {
    let _e356 = surfaceMode[2u];
    return i32(_e356);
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
    let _e370 = (*view);
    if (_e370 == 1i) {
        let _e372 = (*base);
        param_12 = _e372;
        let _e373 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e373;
    } else {
        let _e374 = (*view);
        if (_e374 == 2i) {
            let _e376 = (*n_1);
            c_3 = clamp(((_e376 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e383 = (*view);
            if (_e383 == 3i) {
                let _e385 = (*roughness);
                c_3 = vec3(_e385);
            } else {
                let _e387 = (*view);
                if (_e387 == 4i) {
                    let _e389 = world;
                    let _e391 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e389, _e391.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e400 = (*view);
                    if (_e400 == 5i) {
                        let _e402 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e402 + 1i)) * 10368889u) & 16777215u);
                        let _e407 = id;
                        let _e411 = id;
                        let _e416 = id;
                        c_3 = (vec3<f32>(f32((_e407 >> u32(16i))), f32(((_e411 >> u32(8i)) & 255u)), f32((_e416 & 255u))) / vec3(255f));
                    } else {
                        let _e422 = (*view);
                        if (_e422 == 6i) {
                            let _e424 = (*direct);
                            param_13 = _e424;
                            let _e425 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e425;
                        } else {
                            let _e426 = (*view);
                            if (_e426 == 7i) {
                                let _e428 = (*indirect);
                                param_14 = _e428;
                                let _e429 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e429;
                            } else {
                                let _e430 = (*view);
                                if (_e430 == 8i) {
                                    let _e432 = (*reflection);
                                    param_15 = _e432;
                                    let _e433 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e433;
                                } else {
                                    let _e434 = (*view);
                                    if (_e434 == 9i) {
                                        let _e436 = (*shadow);
                                        c_3 = vec3(_e436);
                                    } else {
                                        let _e438 = (*view);
                                        if (_e438 == 12i) {
                                            let _e440 = (*n_1);
                                            param_16 = _e440;
                                            let _e441 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e441;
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
    let _e442 = c_3;
    return vec4<f32>(_e442.x, _e442.y, _e442.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e361 = unnamed_1.rainMap[2i][1u];
    side = i32(_e361);
    let _e363 = side;
    let _e365 = (*at_1);
    (*at_1) = (_e365 & vec2((_e363 - 1i)));
    let _e368 = (*layer);
    let _e369 = side;
    let _e375 = (*at_1)[0u];
    let _e380 = (*at_1)[1u];
    let _e382 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e368 * (_e369 >> u32(2i)))) + (_e375 >> u32(2i))), _e380), 0i);
    let _e384 = (*at_1)[0u];
    let _e385 = (_e384 & 3i);
    return select(select(select(_e382[0i], _e382[1i], (1i == _e385)), _e382[2i], (2i == _e385)), _e382[3i], (3i == _e385));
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

    let _e376 = (*layer_1);
    if (_e376 == 0i) {
        let _e381 = unnamed_1.rainMap[2i][2u];
        local_2 = _e381;
    } else {
        let _e385 = unnamed_1.rainMap[2i][3u];
        local_2 = _e385;
    }
    let _e386 = local_2;
    if (_e386 < 0.5f) {
        return 0f;
    }
    let _e388 = (*layer_1);
    let _e391 = unnamed_1.rainMap[_e388];
    window = _e391;
    let _e392 = (*p);
    let _e394 = window;
    let _e397 = (*p)[1u];
    let _e403 = unnamed_1.rainMap[2i][0u];
    let _e406 = (*n_2);
    at_2 = ((((_e392.xz + (_e394.zw * _e397)) / vec2(_e403)) + (_e406.xz * 1.5f)) - vec2(0.5f));
    let _e413 = (*p)[1u];
    let _e417 = unnamed_1.rainMap[2i][0u];
    let _e420 = (*n_2)[1u];
    height = (_e413 + ((1.5f * _e417) * _e420));
    let _e423 = at_2;
    first = floor(_e423);
    let _e425 = first;
    let _e426 = window;
    inside = (_e425 - _e426.xy);
    let _e429 = inside;
    let _e431 = any((_e429 < vec2<f32>(0f, 0f)));
    phi_3263_ = _e431;
    if !(_e431) {
        let _e433 = inside;
        let _e437 = unnamed_1.rainMap[2i][1u];
        phi_3263_ = any((_e433 >= vec2((_e437 - 1f))));
    }
    let _e443 = phi_3263_;
    if _e443 {
        return 0f;
    }
    let _e444 = first;
    texel = vec2<i32>(_e444);
    let _e446 = at_2;
    let _e447 = first;
    f = (_e446 - _e447);
    let _e449 = texel;
    param_17 = _e449;
    let _e450 = (*layer_1);
    param_18 = _e450;
    let _e451 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e452 = texel;
    param_19 = (_e452 + vec2<i32>(1i, 0i));
    let _e454 = (*layer_1);
    param_20 = _e454;
    let _e455 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e456 = texel;
    param_21 = (_e456 + vec2<i32>(0i, 1i));
    let _e458 = (*layer_1);
    param_22 = _e458;
    let _e459 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e460 = texel;
    param_23 = (_e460 + vec2<i32>(1i, 1i));
    let _e462 = (*layer_1);
    param_24 = _e462;
    let _e463 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e451, _e455, _e459, _e463);
    let _e465 = above;
    let _e466 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e465 > vec4(_e466)));
    let _e471 = covered[0u];
    let _e473 = covered[1u];
    let _e475 = f[0u];
    let _e478 = covered[2u];
    let _e480 = covered[3u];
    let _e482 = f[0u];
    let _e485 = f[1u];
    return mix(mix(_e471, _e473, _e475), mix(_e478, _e480, _e482), _e485);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e359 = (*v);
    let _e360 = (*v);
    length2_ = dot(_e359, _e360);
    let _e362 = length2_;
    if (_e362 > 0.00000000000000000001f) {
        let _e364 = (*v);
        let _e365 = length2_;
        local_3 = (_e364 * inverseSqrt(_e365));
    } else {
        let _e368 = (*fallback);
        local_3 = _e368;
    }
    let _e369 = local_3;
    return _e369;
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

    let _e369 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e369);
    let _e373 = unnamed_1.weatherData[2i];
    let _e378 = unnamed_1.weatherData[3i][3u];
    slant = (_e373.xy / vec2(max(_e378, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e382 = i;
        if (_e382 < 8i) {
            let _e384 = i;
            let _e385 = count_1;
            if (_e384 >= _e385) {
                break;
            }
            let _e387 = i;
            let _e392 = unnamed_1.weatherData[(4i + (2i * _e387))];
            lo = _e392.xyz;
            let _e394 = i;
            let _e399 = unnamed_1.weatherData[(5i + (2i * _e394))];
            hi = _e399.xyz;
            let _e402 = lo[1u];
            let _e404 = (*p_1)[1u];
            h = (_e402 - _e404);
            let _e406 = h;
            if (_e406 < 0f) {
                continue;
            }
            let _e408 = (*p_1);
            let _e410 = slant;
            let _e411 = h;
            q = (_e408.xz - (_e410 * _e411));
            let _e415 = q[0u];
            let _e417 = lo[0u];
            let _e420 = hi[0u];
            let _e422 = q[0u];
            let _e426 = q[1u];
            let _e428 = lo[2u];
            let _e431 = hi[2u];
            let _e433 = q[1u];
            inside_1 = min(min((_e415 - _e417), (_e420 - _e422)), min((_e426 - _e428), (_e431 - _e433)));
            let _e437 = h;
            edge = (0.08f + (0.03f * _e437));
            let _e440 = cover;
            let _e441 = edge;
            let _e443 = edge;
            let _e444 = inside_1;
            cover = max(_e440, smoothstep(-(_e441), _e443, _e444));
            continue;
        } else {
            break;
        }
        continuing {
            let _e447 = i;
            i = (_e447 + 1i);
        }
    }
    let _e449 = cover;
    return _e449;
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

    let _e371 = unnamed_1.weatherData[1i][2u];
    flash = _e371;
    let _e372 = flash;
    if (NO_WEATHER || (_e372 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e375 = world;
    param_25 = _e375;
    let _e376 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e377 = surfaceNormal;
    param_26 = _e377;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e378 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e379 = world;
    param_28 = _e379;
    param_29 = _e378;
    param_30 = 0i;
    let _e380 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e376, _e380);
    let _e382 = cover_1;
    open = (1f - (0.75f * _e382));
    let _e385 = flash;
    let _e386 = open;
    let _e390 = unnamed_1.weatherData[3i];
    let _e393 = (*base_1);
    let _e395 = (*metallic);
    let _e398 = (*ao);
    let _e401 = (*n_3)[1u];
    return (((((_e390.xyz * (_e385 * _e386)) * _e393) * (1f - _e395)) * _e398) * (0.35f + (0.65f * max(_e401, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e357 = (*uv_1);
    let _e358 = (*pitch);
    let _e363 = (*pitch);
    return ((vec2(1f) + (_e357 * (_e358 - 2f))) / vec2(_e363));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4080_: bool;

    let _e357 = (*ray);
    a = abs(_e357);
    let _e360 = a[0u];
    let _e362 = a[1u];
    let _e363 = (_e360 >= _e362);
    phi_4080_ = _e363;
    if _e363 {
        let _e365 = a[0u];
        let _e367 = a[2u];
        phi_4080_ = (_e365 >= _e367);
    }
    let _e370 = phi_4080_;
    if _e370 {
        let _e372 = (*ray)[0u];
        return select(1i, 0i, (_e372 >= 0f));
    }
    let _e376 = a[1u];
    let _e378 = a[2u];
    if (_e376 >= _e378) {
        let _e381 = (*ray)[1u];
        return select(3i, 2i, (_e381 >= 0f));
    }
    let _e385 = (*ray)[2u];
    return select(5i, 4i, (_e385 >= 0f));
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

    let _e365 = (*d_1);
    param_31 = _e365;
    let _e366 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e366;
    let _e367 = face;
    if (_e367 < 2i) {
        let _e369 = face;
        if (_e369 == 0i) {
            let _e372 = (*d_1)[2u];
            local_4 = -(_e372);
        } else {
            let _e375 = (*d_1)[2u];
            local_4 = _e375;
        }
        let _e376 = local_4;
        let _e378 = (*d_1)[1u];
        let _e382 = (*d_1)[0u];
        st = (vec2<f32>(_e376, -(_e378)) / vec2(abs(_e382)));
    } else {
        let _e386 = face;
        if (_e386 < 4i) {
            let _e389 = (*d_1)[0u];
            let _e390 = face;
            if (_e390 == 2i) {
                let _e393 = (*d_1)[2u];
                local_5 = _e393;
            } else {
                let _e395 = (*d_1)[2u];
                local_5 = -(_e395);
            }
            let _e397 = local_5;
            let _e400 = (*d_1)[1u];
            st = (vec2<f32>(_e389, _e397) / vec2(abs(_e400)));
        } else {
            let _e404 = face;
            if (_e404 == 4i) {
                let _e407 = (*d_1)[0u];
                local_6 = _e407;
            } else {
                let _e409 = (*d_1)[0u];
                local_6 = -(_e409);
            }
            let _e411 = local_6;
            let _e413 = (*d_1)[1u];
            let _e417 = (*d_1)[2u];
            st = (vec2<f32>(_e411, -(_e413)) / vec2(abs(_e417)));
        }
    }
    let _e421 = face;
    let _e424 = st;
    param_32 = ((_e424 * 0.5f) + vec2(0.5f));
    let _e428 = (*pitch_1);
    param_33 = _e428;
    let _e429 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e421), 0f) + _e429);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e365 = (*area)[2u];
    side_1 = _e365;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e366 = i_1;
        let _e367 = (*level);
        if (_e366 < _e367) {
            let _e369 = side_1;
            let _e371 = firstRow;
            firstRow = (_e371 + (_e369 + 2f));
            let _e373 = side_1;
            side_1 = max((0.5f * _e373), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e376 = i_1;
            i_1 = (_e376 + 1i);
        }
    }
    let _e378 = side_1;
    let _e380 = (*d_2);
    param_34 = _e380;
    param_35 = (_e378 + 2f);
    let _e381 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e382 = side_1;
    at_3 = (_e381 * (_e382 + 2f));
    let _e385 = (*area);
    let _e388 = at_3[0u];
    let _e390 = at_3[1u];
    let _e391 = firstRow;
    let _e395 = textureDimensions(environmentMapTexture, 0i);
    let _e399 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e385.xy + vec2<f32>(_e388, (_e390 + _e391))) / vec2<f32>(vec2<i32>(_e395))), 0f);
    return _e399;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_2: i32;
    var shake: vec3<f32>;
    var early: f32;
    var mirrored: vec3<f32>;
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
    var angle: f32;
    var stride: f32;
    var k: i32;
    var d_3: vec3<f32>;
    var rayFar: f32;
    var reach_1: f32;
    var param_39: vec4<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;
    var local_8: f32;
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
    var before: f32;
    var param_48: vec4<f32>;
    var param_49: vec3<f32>;
    var param_50: i32;
    var jump: bool;
    var further: f32;
    var param_51: vec4<f32>;
    var param_52: vec3<f32>;
    var param_53: i32;
    var earlier: f32;
    var param_54: vec4<f32>;
    var param_55: vec3<f32>;
    var param_56: i32;
    var coneWidth: f32;
    var local_9: f32;
    var param_57: vec4<f32>;
    var param_58: vec3<f32>;
    var param_59: i32;
    var level_1: f32;
    var light_4: vec3<f32>;
    var param_60: vec4<f32>;
    var param_61: vec3<f32>;
    var param_62: i32;
    var param_63: vec4<f32>;
    var param_64: vec3<f32>;
    var param_65: i32;
    var phi_7605_: bool;
    var phi_7959_: bool;
    var phi_8063_: bool;
    var phi_8094_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e438 = liveSum;
        return _e438;
    }
    let _e442 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e442);
    shake = vec3<f32>(0f, 0f, 0f);
    let _e447 = unnamed_1.liveProbes[0i][1u];
    if (_e447 > 0.5f) {
        let _e449 = gl_FragCoord_1;
        let _e454 = unnamed_1.liveProbes[0i][1u];
        early = fract((52.982918f * fract(dot((_e449.xy + vec2((5.588238f * _e454))), vec2<f32>(0.06711056f, 0.00583715f)))));
        let _e462 = early;
        let _e466 = unnamed_1.liveProbes[0i][1u];
        shake = ((fract((vec3(_e462) + (vec3<f32>(0f, 0.7548777f, 0.5698403f) * _e466))) * 2f) - vec3(1f));
    }
    let _e474 = (*r);
    mirrored = _e474;
    i_2 = 0i;
    loop {
        let _e475 = i_2;
        if (_e475 < 4i) {
            let _e477 = i_2;
            let _e478 = count_2;
            let _e479 = (_e477 >= _e478);
            phi_7605_ = _e479;
            if !(_e479) {
                let _e482 = liveSum[3u];
                phi_7605_ = (_e482 >= 1f);
            }
            let _e485 = phi_7605_;
            if _e485 {
                break;
            }
            let _e486 = i_2;
            let _e491 = unnamed_1.liveProbes[(1i + (3i * _e486))];
            shape = _e491;
            let _e492 = i_2;
            let _e497 = unnamed_1.liveProbes[(2i + (3i * _e492))];
            size = _e497;
            let _e498 = i_2;
            let _e503 = unnamed_1.liveProbes[(3i + (3i * _e498))];
            area_1 = _e503;
            let _e504 = size;
            let _e506 = world;
            let _e507 = shape;
            inside_2 = (_e504.xyz - abs((_e506 - _e507.xyz)));
            let _e513 = inside_2[0u];
            let _e515 = inside_2[1u];
            let _e517 = inside_2[2u];
            margin = min(_e513, min(_e515, _e517));
            let _e520 = margin;
            if (_e520 <= 0f) {
                continue;
            }
            let _e523 = shape[3u];
            if (_e523 > 0f) {
                let _e525 = margin;
                let _e527 = shape[3u];
                local_7 = min((_e525 / _e527), 1f);
            } else {
                local_7 = 1f;
            }
            let _e530 = local_7;
            let _e532 = liveSum[3u];
            w = min(_e530, (1f - _e532));
            let _e535 = world;
            let _e536 = shape;
            from_ = (_e535 - _e536.xyz);
            let _e539 = from_;
            let _e540 = (*n_4);
            let _e541 = from_;
            start = (_e539 + (_e540 * (0.02f + (0.01f * length(_e541)))));
            let _e547 = mirrored;
            let _e548 = shake;
            let _e551 = area_1[2u];
            (*r) = (_e547 + ((_e548 * 1.5f) / vec3(_e551)));
            let _e555 = (*r);
            let _e556 = (*n_4);
            let _e557 = mirrored;
            let _e558 = (*n_4);
            let _e561 = (*r);
            let _e562 = (*n_4);
            (*r) = normalize((_e555 + (_e556 * max((min(dot(_e557, _e558), 0.002f) - dot(_e561, _e562)), 0f))));
            let _e569 = start;
            away_1 = length(_e569);
            let _e571 = start;
            let _e572 = away_1;
            side_2 = (_e571 / vec3(_e572));
            let _e575 = (*r);
            let _e576 = (*r);
            let _e577 = side_2;
            let _e579 = side_2;
            across_1 = (_e575 - (_e579 * dot(_e576, _e577)));
            let _e582 = across_1;
            rayBend = length(_e582);
            let _e584 = rayBend;
            let _e585 = (*r);
            let _e586 = side_2;
            rayArc = atan2(_e584, dot(_e585, _e586));
            let _e589 = rayBend;
            let _e591 = across_1;
            across_1 = (_e591 / vec3(max(_e589, 0.0001f)));
            let _e594 = away_1;
            let _e595 = area_1;
            param_36 = _e595;
            let _e596 = side_2;
            param_37 = _e596;
            param_38 = 0i;
            let _e597 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
            open_1 = ((_e594 * _e597.w) < 1.04f);
            let _e601 = open_1;
            rayHidden = !(_e601);
            last_1 = 0f;
            hit_1 = -1f;
            let _e604 = area_1[2u];
            texel_1 = (3f / _e604);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun = 0f;
            let _e606 = (*r);
            at_4 = _e606;
            angle = 0f;
            stride = 0.0125f;
            k = 0i;
            loop {
                let _e607 = k;
                if (_e607 < 56i) {
                    let _e609 = last_1;
                    let _e610 = rayArc;
                    if (_e609 >= _e610) {
                        break;
                    }
                    let _e612 = last_1;
                    let _e613 = stride;
                    let _e614 = rayArc;
                    let _e615 = last_1;
                    let _e617 = k;
                    let _e623 = rayArc;
                    angle = min((_e612 + max(_e613, ((_e614 - _e615) / f32((56i - _e617))))), _e623);
                    let _e625 = angle;
                    let _e627 = side_2;
                    let _e629 = angle;
                    let _e631 = across_1;
                    d_3 = ((_e627 * cos(_e625)) + (_e631 * sin(_e629)));
                    let _e634 = away_1;
                    let _e635 = rayBend;
                    let _e637 = rayArc;
                    let _e638 = angle;
                    rayFar = ((_e634 * _e635) / max(sin((_e637 - _e638)), 0.00001f));
                    let _e643 = rayFar;
                    let _e644 = area_1;
                    param_39 = _e644;
                    let _e645 = d_3;
                    param_40 = _e645;
                    param_41 = 0i;
                    let _e646 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                    reach_1 = (_e643 * _e646.w);
                    let _e649 = reach_1;
                    if (_e649 > 1.02f) {
                        local_8 = 0.036f;
                    } else {
                        let _e651 = reach_1;
                        local_8 = clamp((0.36f * (1f - _e651)), 0.0125f, 0.0714f);
                    }
                    let _e655 = local_8;
                    stride = _e655;
                    let _e656 = reach_1;
                    if (_e656 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e658 = d_3;
                        at_4 = _e658;
                    } else {
                        let _e659 = open_1;
                        if _e659 {
                            let _e660 = last_1;
                            lo_1 = _e660;
                            let _e661 = angle;
                            hi_1 = _e661;
                            b = 0i;
                            loop {
                                let _e662 = b;
                                if (_e662 < 5i) {
                                    let _e664 = lo_1;
                                    let _e665 = hi_1;
                                    mid = (0.5f * (_e664 + _e665));
                                    let _e668 = mid;
                                    let _e670 = side_2;
                                    let _e672 = mid;
                                    let _e674 = across_1;
                                    d_3 = ((_e670 * cos(_e668)) + (_e674 * sin(_e672)));
                                    let _e677 = away_1;
                                    let _e678 = rayBend;
                                    let _e680 = area_1;
                                    param_42 = _e680;
                                    let _e681 = d_3;
                                    param_43 = _e681;
                                    param_44 = 0i;
                                    let _e682 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                                    let _e685 = rayArc;
                                    let _e686 = mid;
                                    if (((_e677 * _e678) * _e682.w) > sin((_e685 - _e686))) {
                                        let _e690 = mid;
                                        hi_1 = _e690;
                                    } else {
                                        let _e691 = mid;
                                        lo_1 = _e691;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e692 = b;
                                    b = (_e692 + 1i);
                                }
                            }
                            let _e694 = hi_1;
                            let _e695 = texel_1;
                            let _e698 = side_2;
                            let _e700 = hi_1;
                            let _e701 = texel_1;
                            let _e704 = across_1;
                            let _e707 = area_1;
                            param_45 = _e707;
                            param_46 = ((_e698 * cos((_e694 + _e695))) + (_e704 * sin((_e700 + _e701))));
                            param_47 = 0i;
                            let _e708 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
                            beyond_1 = _e708.w;
                            let _e710 = away_1;
                            let _e711 = hi_1;
                            let _e714 = rayArc;
                            let _e715 = hi_1;
                            rayRun = ((_e710 * sin(_e711)) / max(sin((_e714 - _e715)), 0.00001f));
                            let _e720 = hi_1;
                            let _e721 = texel_1;
                            let _e724 = side_2;
                            let _e726 = hi_1;
                            let _e727 = texel_1;
                            let _e730 = across_1;
                            at_4 = ((_e724 * cos((_e720 - _e721))) + (_e730 * sin((_e726 - _e727))));
                            let _e733 = area_1;
                            param_48 = _e733;
                            let _e734 = at_4;
                            param_49 = _e734;
                            param_50 = 0i;
                            let _e735 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                            before = _e735.w;
                            let _e737 = before;
                            let _e738 = beyond_1;
                            jump = (_e737 <= (0.85f * _e738));
                            let _e741 = jump;
                            let _e742 = !(_e741);
                            phi_7959_ = _e742;
                            if _e742 {
                                let _e743 = before;
                                let _e744 = beyond_1;
                                phi_7959_ = (_e743 < (0.97f * _e744));
                            }
                            let _e748 = phi_7959_;
                            if _e748 {
                                let _e749 = hi_1;
                                let _e750 = texel_1;
                                let _e754 = side_2;
                                let _e756 = hi_1;
                                let _e757 = texel_1;
                                let _e761 = across_1;
                                let _e764 = area_1;
                                param_51 = _e764;
                                param_52 = ((_e754 * cos((_e749 + (2f * _e750)))) + (_e761 * sin((_e756 + (2f * _e757)))));
                                param_53 = 0i;
                                let _e765 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                                further = _e765.w;
                                let _e767 = hi_1;
                                let _e768 = texel_1;
                                let _e772 = side_2;
                                let _e774 = hi_1;
                                let _e775 = texel_1;
                                let _e779 = across_1;
                                let _e782 = area_1;
                                param_54 = _e782;
                                param_55 = ((_e772 * cos((_e767 - (2f * _e768)))) + (_e779 * sin((_e774 - (2f * _e775)))));
                                param_56 = 0i;
                                let _e783 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
                                earlier = _e783.w;
                                let _e785 = beyond_1;
                                let _e786 = before;
                                let _e788 = further;
                                let _e789 = beyond_1;
                                let _e792 = before;
                                let _e793 = earlier;
                                jump = ((_e785 - _e786) > (3f * max(abs((_e788 - _e789)), abs((_e792 - _e793)))));
                            }
                            let _e799 = jump;
                            if !(_e799) {
                                let _e801 = hi_1;
                                let _e803 = side_2;
                                let _e805 = hi_1;
                                let _e807 = across_1;
                                at_4 = ((_e803 * cos(_e801)) + (_e807 * sin(_e805)));
                                let _e810 = rayRun;
                                hit_1 = _e810;
                                break;
                            }
                            open_1 = false;
                            let _e811 = hi_1;
                            edge_1 = _e811;
                            let _e812 = beyond_1;
                            edgeFar = (1f / max(_e812, 0.0001f));
                            let _e815 = away_1;
                            let _e816 = rayBend;
                            let _e818 = rayArc;
                            let _e819 = hi_1;
                            let _e824 = edgeFar;
                            gap_1 = (((_e815 * _e816) / max(sin((_e818 - _e819)), 0.00001f)) - _e824);
                        }
                    }
                    let _e826 = open_1;
                    let _e827 = !(_e826);
                    phi_8063_ = _e827;
                    if _e827 {
                        let _e828 = gap_1;
                        let _e829 = angle;
                        let _e830 = edge_1;
                        let _e833 = edgeFar;
                        phi_8063_ = (_e828 < min(((0.7f * (_e829 - _e830)) * _e833), 1f));
                    }
                    let _e838 = phi_8063_;
                    if _e838 {
                        let _e839 = edge_1;
                        let _e840 = texel_1;
                        let _e843 = side_2;
                        let _e845 = edge_1;
                        let _e846 = texel_1;
                        let _e849 = across_1;
                        at_4 = ((_e843 * cos((_e839 + _e840))) + (_e849 * sin((_e845 + _e846))));
                        let _e852 = rayRun;
                        hit_1 = _e852;
                        break;
                    }
                    let _e853 = angle;
                    last_1 = _e853;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e854 = k;
                    k = (_e854 + 1i);
                }
            }
            let _e856 = rayHidden;
            phi_8094_ = _e856;
            if !(_e856) {
                let _e858 = open_1;
                let _e860 = hit_1;
                phi_8094_ = (!(_e858) && (_e860 < 0f));
            }
            let _e864 = phi_8094_;
            if _e864 {
                let _e865 = (*roughness_1);
                local_9 = max(_e865, 0.5f);
            } else {
                let _e867 = (*roughness_1);
                local_9 = _e867;
            }
            let _e868 = local_9;
            coneWidth = _e868;
            let _e869 = hit_1;
            if (_e869 >= 0f) {
                let _e871 = (*roughness_1);
                let _e872 = hit_1;
                let _e873 = area_1;
                param_57 = _e873;
                let _e874 = at_4;
                param_58 = _e874;
                param_59 = 0i;
                let _e875 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
                coneWidth = min((_e871 * sqrt(min((_e872 * _e875.w), 4f))), 1f);
            }
            let _e882 = coneWidth;
            level_1 = (5f * _e882);
            let _e884 = level_1;
            let _e887 = area_1;
            param_60 = _e887;
            let _e888 = at_4;
            param_61 = _e888;
            param_62 = i32(floor(_e884));
            let _e889 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
            let _e891 = level_1;
            let _e894 = area_1;
            param_63 = _e894;
            let _e895 = at_4;
            param_64 = _e895;
            param_65 = i32(ceil(_e891));
            let _e896 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_63), (&param_64), (&param_65));
            let _e898 = level_1;
            light_4 = mix(_e889.xyz, _e896.xyz, vec3(fract(_e898)));
            let _e902 = light_4;
            let _e904 = size[3u];
            let _e905 = (_e902 * _e904);
            let _e910 = w;
            let _e912 = liveSum;
            liveSum = (_e912 + (vec4<f32>(_e905.x, _e905.y, _e905.z, 1f) * _e910));
            continue;
        } else {
            break;
        }
        continuing {
            let _e914 = i_2;
            i_2 = (_e914 + 1i);
        }
    }
    let _e916 = liveSum;
    return _e916;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_66: vec3<f32>;
    var param_67: f32;

    let _e364 = unnamed_1.localLights[0i][2u];
    c_4 = _e364;
    let _e368 = unnamed_1.localLights[0i][3u];
    s = _e368;
    let _e369 = c_4;
    let _e371 = (*direction)[0u];
    let _e373 = s;
    let _e375 = (*direction)[2u];
    let _e379 = (*direction)[1u];
    let _e380 = s;
    let _e382 = (*direction)[0u];
    let _e384 = c_4;
    let _e386 = (*direction)[2u];
    param_66 = vec3<f32>(((_e369 * _e371) - (_e373 * _e375)), _e379, ((_e380 * _e382) + (_e384 * _e386)));
    let _e390 = (*pitch_2);
    param_67 = _e390;
    let _e391 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_66), (&param_67));
    return _e391;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e358 = (*face_1);
    let _e359 = (*layer_2);
    let _e364 = (*grid);
    let _e366 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e358 + vec2<f32>(0f, (6f + (8f * _e359)))) / _e364), 0f);
    return _e366.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e362 = (*roughness_2);
    row = (_e362 * 5f);
    let _e364 = (*face_2);
    let _e365 = row;
    let _e367 = (*layer_3);
    lo_2 = (_e364 + vec2<f32>(0f, (floor(_e365) + (8f * _e367))));
    let _e372 = (*face_2);
    let _e373 = row;
    let _e375 = (*layer_3);
    hi_2 = (_e372 + vec2<f32>(0f, (ceil(_e373) + (8f * _e375))));
    let _e380 = lo_2;
    let _e381 = (*grid_1);
    let _e383 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e380 / _e381), 0f);
    let _e385 = hi_2;
    let _e386 = (*grid_1);
    let _e388 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e385 / _e386), 0f);
    let _e390 = row;
    return mix(_e383.xyz, _e388.xyz, vec3(fract(_e390)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_10: vec3<f32>;

    let _e365 = (*i_3);
    let _e370 = unnamed_1.reflectionData[(4i + (2i * _e365))];
    center = _e370.xyz;
    let _e372 = (*i_3);
    let _e377 = unnamed_1.reflectionData[(5i + (2i * _e372))];
    extents = _e377.xyz;
    let _e379 = center;
    let _e380 = extents;
    let _e382 = (*p_2);
    low = ((_e379 - _e380) - _e382);
    let _e384 = center;
    let _e385 = extents;
    let _e387 = (*p_2);
    high = ((_e384 + _e385) - _e387);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e389 = axis;
        if (_e389 < 3i) {
            let _e391 = axis;
            let _e393 = (*r_1)[_e391];
            if (abs(_e393) >= 0.000001f) {
                let _e396 = t;
                let _e397 = axis;
                let _e399 = low[_e397];
                let _e400 = axis;
                let _e402 = (*r_1)[_e400];
                let _e404 = axis;
                let _e406 = high[_e404];
                let _e407 = axis;
                let _e409 = (*r_1)[_e407];
                t = min(_e396, max((_e399 / _e402), (_e406 / _e409)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e413 = axis;
            axis = (_e413 + 1i);
        }
    }
    let _e415 = t;
    if (_e415 < 100000000000000000000000000000f) {
        let _e417 = (*p_2);
        let _e418 = (*r_1);
        let _e419 = t;
        let _e423 = center;
        local_10 = ((_e417 + (_e418 * max(_e419, 0f))) - _e423);
    } else {
        let _e425 = (*r_1);
        local_10 = _e425;
    }
    let _e426 = local_10;
    return _e426;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_11: f32;

    let _e362 = (*i_4);
    let _e367 = unnamed_1.reflectionData[(4i + (2i * _e362))];
    shape_1 = _e367;
    let _e368 = (*i_4);
    let _e373 = unnamed_1.reflectionData[(5i + (2i * _e368))];
    size_1 = _e373;
    let _e374 = size_1;
    let _e376 = (*p_3);
    let _e377 = shape_1;
    inside_3 = (_e374.xyz - abs((_e376 - _e377.xyz)));
    let _e383 = inside_3[0u];
    let _e385 = inside_3[1u];
    let _e387 = inside_3[2u];
    margin_1 = min(_e383, min(_e385, _e387));
    let _e390 = margin_1;
    if (_e390 <= 0f) {
        return 0f;
    }
    let _e393 = shape_1[3u];
    if (_e393 > 0f) {
        let _e395 = margin_1;
        let _e397 = shape_1[3u];
        local_11 = min((_e395 / _e397), 1f);
    } else {
        local_11 = 1f;
    }
    let _e400 = local_11;
    return _e400;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e358 = (*d_4);
    a_1 = abs(_e358);
    let _e360 = (*d_4);
    let _e363 = a_1[0u];
    let _e365 = a_1[1u];
    let _e368 = a_1[2u];
    p_4 = (_e360.xy / vec2(((_e363 + _e365) + _e368)));
    let _e373 = (*d_4)[2u];
    if (_e373 < 0f) {
        let _e375 = p_4;
        let _e381 = p_4[0u];
        let _e385 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e375.yx)) * vec2<f32>(select(-1f, 1f, (_e381 >= 0f)), select(-1f, 1f, (_e385 >= 0f))));
    }
    let _e390 = p_4;
    return ((_e390 * 0.5f) + vec2(0.5f));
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
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var away_2: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_73: i32;
    var param_74: i32;
    var param_75: i32;
    var param_76: i32;
    var param_77: i32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;

    let _e403 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e403.xyz);
    let _e407 = count_3[0u];
    if (_e407 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e411 = unnamed_1.bakedLight[2i];
    spacing = _e411.xyz;
    let _e413 = count_3;
    last_2 = vec3<f32>((_e413 - vec3(1i)));
    let _e417 = world;
    let _e420 = unnamed_1.bakedLight[1i];
    let _e423 = spacing;
    cell_1 = ((_e417 - _e420.xyz) / _e423);
    let _e425 = cell_1;
    let _e427 = cell_1;
    let _e428 = last_2;
    beyond_2 = max(max(-(_e425), (_e427 - _e428)), vec3<f32>(0f, 0f, 0f));
    let _e433 = beyond_2[0u];
    let _e435 = beyond_2[1u];
    let _e437 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e433, max(_e435, _e437)))), 1f);
    let _e443 = inside_4;
    if (_e443 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e446 = spacing[0u];
    let _e448 = spacing[1u];
    let _e450 = spacing[2u];
    nearest = min(_e446, min(_e448, _e450));
    let _e453 = world;
    let _e454 = (*n_5);
    let _e456 = (*v_1);
    let _e460 = nearest;
    from_1 = (_e453 + ((((_e454 * 0.6f) + (_e456 * 0.4f)) * 0.25f) * _e460));
    let _e463 = cell_1;
    let _e465 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e463), vec3<f32>(0f, 0f, 0f), _e465));
    let _e468 = cell_1;
    let _e469 = low_1;
    part = clamp((_e468 - vec3<f32>(_e469)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e476 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e476) / 8i);
    let _e479 = (*n_5);
    across_2 = vec4<f32>(1f, _e479.x, _e479.y, _e479.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e484 = i_5;
        if (_e484 < 8i) {
            let _e486 = i_5;
            let _e488 = i_5;
            let _e492 = i_5;
            corner = vec3<i32>((_e486 & 1i), ((_e488 >> u32(1i)) & 1i), (_e492 >> u32(2i)));
            let _e496 = part;
            let _e499 = part;
            let _e500 = corner;
            share = mix((vec3(1f) - _e496), _e499, vec3<f32>(_e500));
            let _e504 = share[0u];
            let _e506 = share[1u];
            let _e509 = share[2u];
            weight = ((_e504 * _e506) * _e509);
            let _e511 = weight;
            if (_e511 < 0.0001f) {
                continue;
            }
            let _e513 = low_1;
            let _e514 = corner;
            let _e516 = count_3;
            at_5 = min((_e513 + _e514), (_e516 - vec3(1i)));
            let _e521 = at_5[2u];
            let _e523 = count_3[1u];
            let _e526 = at_5[1u];
            let _e529 = count_3[0u];
            let _e532 = at_5[0u];
            index_1 = ((((_e521 * _e523) + _e526) * _e529) + _e532);
            let _e534 = index_1;
            let _e535 = columns_1;
            x_2 = ((_e534 - (i32(floor((f32(_e534) / f32(_e535)))) * _e535)) * 8i);
            let _e547 = unnamed_1.bakedLight[1i][3u];
            let _e549 = index_1;
            let _e550 = columns_1;
            y_2 = (i32(_e547) + ((_e549 / _e550) * 9i));
            let _e556 = unnamed_1.bakedLight[1i];
            let _e558 = at_5;
            let _e560 = spacing;
            probe = (_e556.xyz + (vec3<f32>(_e558) * _e560));
            let _e563 = probe;
            let _e564 = world;
            param_68 = (_e563 - _e564);
            let _e566 = (*n_5);
            param_69 = _e566;
            let _e567 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_68), (&param_69));
            let _e568 = (*n_5);
            facing = ((0.5f * dot(_e567, _e568)) + 0.5f);
            let _e572 = facing;
            let _e573 = facing;
            let _e576 = weight;
            weight = (_e576 * ((_e572 * _e573) + 0.05f));
            let _e578 = from_1;
            let _e579 = probe;
            away_2 = (_e578 - _e579);
            let _e581 = away_2;
            range = length(_e581);
            let _e583 = x_2;
            let _e585 = y_2;
            let _e591 = away_2;
            param_70 = _e591;
            let _e592 = (*n_5);
            param_71 = _e592;
            let _e593 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_70), (&param_71));
            param_72 = _e593;
            let _e594 = octahedral_u0028_vf3_u003b((&param_72));
            tile = ((vec2<f32>(f32(_e583), f32((_e585 + 1i))) + vec2(1f)) + (_e594 * 6f));
            let _e599 = unnamed_1.bakedLight[0i];
            let _e601 = tile;
            let _e603 = textureDimensions(environmentMapTexture, 0i);
            let _e607 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e599.xy + _e601) / vec2<f32>(vec2<i32>(_e603))), 0f);
            moments = _e607.xy;
            let _e609 = range;
            let _e611 = moments[0u];
            if (_e609 > _e611) {
                let _e614 = moments[1u];
                let _e616 = moments[0u];
                let _e618 = moments[0u];
                variance = abs((_e614 - (_e616 * _e618)));
                let _e622 = range;
                let _e624 = moments[0u];
                past = (_e622 - _e624);
                let _e626 = variance;
                let _e627 = variance;
                let _e628 = past;
                let _e629 = past;
                seen = (_e626 / max((_e627 + (_e628 * _e629)), 0.00000001f));
                let _e634 = seen;
                let _e635 = seen;
                let _e637 = seen;
                let _e640 = weight;
                weight = (_e640 * max(((_e634 * _e635) * _e637), 0.0001f));
            }
            let _e642 = x_2;
            param_73 = (_e642 + 3i);
            let _e644 = y_2;
            param_74 = _e644;
            let _e645 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
            if (_e645.x < 0.5f) {
                let _e648 = weight;
                weight = (_e648 * 0.001f);
            }
            let _e650 = weight;
            let _e651 = x_2;
            param_75 = _e651;
            let _e652 = y_2;
            param_76 = _e652;
            let _e653 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
            let _e654 = across_2;
            let _e656 = x_2;
            param_77 = (_e656 + 1i);
            let _e658 = y_2;
            param_78 = _e658;
            let _e659 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
            let _e660 = across_2;
            let _e662 = x_2;
            param_79 = (_e662 + 2i);
            let _e664 = y_2;
            param_80 = _e664;
            let _e665 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
            let _e666 = across_2;
            let _e671 = light_5;
            light_5 = (_e671 + (max(vec3<f32>(dot(_e653, _e654), dot(_e659, _e660), dot(_e665, _e666)), vec3<f32>(0f, 0f, 0f)) * _e650));
            let _e673 = weight;
            let _e674 = total;
            total = (_e674 + _e673);
            continue;
        } else {
            break;
        }
        continuing {
            let _e676 = i_5;
            i_5 = (_e676 + 1i);
        }
    }
    let _e678 = light_5;
    let _e679 = total;
    let _e682 = (_e678 / vec3(max(_e679, 0.000000000001f)));
    let _e683 = inside_4;
    return vec4<f32>(_e682.x, _e682.y, _e682.z, _e683);
}

fn lightmapLight_u0028_vf3_u003b(n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_81: i32;
    var param_82: i32;
    var at_6: vec2<f32>;
    var size_2: vec2<f32>;
    var light_6: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;

    chart = 0i;
    let _e371 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e371);
    let _e373 = chart;
    let _e374 = width;
    let _e385 = unnamed_1.bakedLight[2i][3u];
    let _e387 = chart;
    let _e388 = width;
    param_81 = (_e373 - (i32(floor((f32(_e373) / f32(_e374)))) * _e374));
    param_82 = (i32(_e385) + (_e387 / _e388));
    let _e391 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    place = _e391;
    let _e394 = unnamed_1.bakedLight[0i];
    let _e396 = place;
    let _e401 = place;
    at_6 = (((_e394.xy + _e396.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e401.zw - vec2(1f))));
    let _e407 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e407));
    let _e410 = at_6;
    let _e411 = size_2;
    let _e413 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e410 / _e411), 0f);
    light_6 = _e413.xyz;
    let _e415 = at_6;
    let _e419 = unnamed_1.bakedLight[0i][3u];
    let _e422 = size_2;
    let _e424 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e415 + vec2<f32>(0f, _e419)) / _e422), 0f);
    from_2 = _e424.xyz;
    let _e426 = from_2;
    let _e427 = surfaceNormal;
    param_83 = _e427;
    let _e428 = (*n_6);
    param_84 = _e428;
    let _e429 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_83), (&param_84));
    flatLight = (1f + max(dot(_e426, _e429), 0f));
    let _e433 = light_6;
    let _e434 = from_2;
    let _e435 = (*n_6);
    let _e438 = flatLight;
    return (_e433 * clamp(((1f + dot(_e434, _e435)) / _e438), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_12: vec4<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var phi_7458_: bool;

    phi_7458_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e365 = unnamed_1.bakedLight[0i][2u];
        phi_7458_ = (_e365 < 0.5f);
    }
    let _e368 = phi_7458_;
    if _e368 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e371 = unnamed_1.skyLight[1i];
    let _e372 = _e371.xyz;
    if false {
        let _e377 = (*n_7);
        param_85 = _e377;
        let _e378 = lightmapLight_u0028_vf3_u003b((&param_85));
        local_12 = vec4<f32>(_e378.x, _e378.y, _e378.z, 1f);
    } else {
        let _e383 = (*n_7);
        param_86 = _e383;
        let _e384 = (*v_2);
        param_87 = _e384;
        let _e385 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
        local_12 = _e385;
    }
    let _e386 = local_12;
    return (vec4<f32>(_e372.x, _e372.y, _e372.z, 1f) * _e386);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6951_: bool;

    phi_6951_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e359 = unnamed_1.reflectionData[3i][0u];
        phi_6951_ = (_e359 < 0.5f);
    }
    let _e362 = phi_6951_;
    if _e362 {
        return 1f;
    }
    let _e363 = gl_FragCoord_1;
    let _e366 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e363.xy), 0i);
    return _e366.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e357 = (*ndc_1);
    uv_2 = ((_e357.xy * 0.5f) + vec2(0.5f));
    let _e363 = uv_2[1u];
    uv_2[1u] = (1f - _e363);
    let _e366 = uv_2;
    return _e366;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_8: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var origin: vec4<f32>;
    var along: vec4<f32>;
    var early_1: f32;
    var local_13: f32;
    var last_3: f32;
    var found: f32;
    var k_1: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_5: f32;
    var param_88: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid_1: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_6: f32;
    var param_89: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_3: vec2<f32>;
    var param_90: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before_1: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_91: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit: vec2<f32>;
    var c_5: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_92: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6328_: bool;
    var phi_6335_: bool;
    var phi_6343_: bool;
    var phi_6350_: bool;
    var phi_6508_: bool;
    var phi_6529_: bool;

    let _e414 = unnamed_1.reflectionData[0i];
    settings = _e414;
    let _e417 = unnamed_1.reflectionData[1i];
    history = _e417;
    phi_6328_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e422 = unnamed_1.reflectionData[3i][1u];
        phi_6328_ = (_e422 < 0.5f);
    }
    let _e425 = phi_6328_;
    phi_6335_ = _e425;
    if !(_e425) {
        let _e428 = history[2u];
        phi_6335_ = (_e428 < 0.5f);
    }
    let _e431 = phi_6335_;
    phi_6343_ = _e431;
    if !(_e431) {
        let _e433 = (*roughness_3);
        let _e435 = history[0u];
        phi_6343_ = (_e433 >= _e435);
    }
    let _e438 = phi_6343_;
    phi_6350_ = _e438;
    if !(_e438) {
        let _e441 = settings[0u];
        phi_6350_ = (_e441 <= 0f);
    }
    let _e444 = phi_6350_;
    if _e444 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e445 = (*v_3);
    let _e447 = (*n_8);
    r_2 = reflect(-(_e445), _e447);
    let _e450 = history[0u];
    let _e453 = history[0u];
    let _e454 = (*roughness_3);
    let _e457 = r_2;
    let _e458 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e450), _e453, _e454)) * (1f - smoothstep(0.55f, 0.9f, dot(_e457, _e458))));
    let _e463 = fade;
    if (_e463 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e466 = settings[1u];
    reach_2 = _e466;
    let _e468 = settings[3u];
    thickness = _e468;
    let _e470 = settings[2u];
    steps = i32(_e470);
    let _e473 = unnamed.camera;
    let _e475 = world;
    eyeDistance = distance(_e473.xyz, _e475);
    let _e477 = world;
    let _e478 = (*n_8);
    let _e479 = eyeDistance;
    start_1 = (_e477 + (_e478 * max(0.01f, (0.002f * _e479))));
    let _e486 = unnamed_1.reflectionMatrices[0i];
    let _e487 = start_1;
    origin = (_e486 * vec4<f32>(_e487.x, _e487.y, _e487.z, 1f));
    let _e495 = unnamed_1.reflectionMatrices[0i];
    let _e496 = r_2;
    along = (_e495 * vec4<f32>(_e496.x, _e496.y, _e496.z, 0f));
    let _e503 = history[1u];
    if (_e503 < 0f) {
        local_13 = 0f;
    } else {
        let _e505 = gl_FragCoord_1;
        let _e508 = history[1u];
        local_13 = fract((52.982918f * fract(dot((_e505.xy + vec2((5.588238f * _e508))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e516 = local_13;
    early_1 = _e516;
    last_3 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e517 = k_1;
        if (_e517 <= 64i) {
            let _e519 = k_1;
            let _e520 = steps;
            if (_e519 > _e520) {
                break;
            }
            let _e522 = k_1;
            let _e524 = early_1;
            let _e526 = steps;
            f_1 = ((f32(_e522) - _e524) / f32(_e526));
            let _e529 = reach_2;
            let _e530 = f_1;
            let _e532 = f_1;
            t_1 = ((_e529 * _e530) * _e532);
            let _e534 = origin;
            let _e535 = along;
            let _e536 = t_1;
            clip = (_e534 + (_e535 * _e536));
            let _e540 = clip[3u];
            if (_e540 <= 0f) {
                break;
            }
            let _e542 = clip;
            let _e545 = clip[3u];
            ndc_2 = (_e542.xyz / vec3(_e545));
            let _e548 = ndc_2;
            let _e552 = any((abs(_e548.xy) > vec2<f32>(1f, 1f)));
            phi_6508_ = _e552;
            if !(_e552) {
                let _e555 = ndc_2[2u];
                phi_6508_ = (_e555 < 0f);
            }
            let _e558 = phi_6508_;
            if _e558 {
                break;
            }
            let _e559 = ndc_2;
            param_88 = _e559;
            let _e560 = historyUV_u0028_vf3_u003b((&param_88));
            let _e561 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e560, 0f);
            d_5 = _e561.x;
            let _e563 = d_5;
            let _e564 = (_e563 > 0f);
            phi_6529_ = _e564;
            if _e564 {
                let _e565 = d_5;
                let _e567 = ndc_2[2u];
                phi_6529_ = (_e565 > _e567);
            }
            let _e570 = phi_6529_;
            if _e570 {
                let _e573 = unnamed_1.reflectionMatrices[1i];
                let _e574 = ndc_2;
                let _e575 = _e574.xy;
                let _e576 = d_5;
                h_1 = (_e573 * vec4<f32>(_e575.x, _e575.y, _e576, 1f));
                let _e582 = unnamed.camera;
                let _e584 = start_1;
                let _e585 = r_2;
                let _e586 = t_1;
                let _e591 = unnamed.camera;
                let _e593 = h_1;
                let _e596 = h_1[3u];
                gap_2 = (distance(_e582.xyz, (_e584 + (_e585 * _e586))) - distance(_e591.xyz, (_e593.xyz / vec3(_e596))));
                let _e601 = gap_2;
                let _e602 = thickness;
                let _e603 = t_1;
                let _e604 = last_3;
                if (_e601 < (_e602 + (_e603 - _e604))) {
                    let _e608 = t_1;
                    found = _e608;
                    break;
                }
            }
            let _e609 = t_1;
            last_3 = _e609;
            continue;
        } else {
            break;
        }
        continuing {
            let _e610 = k_1;
            k_1 = (_e610 + 1i);
        }
    }
    let _e612 = found;
    if (_e612 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e614 = last_3;
    lo_3 = _e614;
    let _e615 = found;
    hi_3 = _e615;
    k_2 = 0i;
    loop {
        let _e616 = k_2;
        if (_e616 < 6i) {
            let _e618 = lo_3;
            let _e619 = hi_3;
            mid_1 = (0.5f * (_e618 + _e619));
            let _e622 = origin;
            let _e623 = along;
            let _e624 = mid_1;
            clip_1 = (_e622 + (_e623 * _e624));
            let _e627 = clip_1;
            let _e630 = clip_1[3u];
            ndc_3 = (_e627.xyz / vec3(_e630));
            let _e633 = ndc_3;
            param_89 = _e633;
            let _e634 = historyUV_u0028_vf3_u003b((&param_89));
            let _e635 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e634, 0f);
            d_6 = _e635.x;
            let _e637 = d_6;
            let _e639 = ndc_3[2u];
            if (_e637 > _e639) {
                let _e641 = mid_1;
                hi_3 = _e641;
            } else {
                let _e642 = mid_1;
                lo_3 = _e642;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e643 = k_2;
            k_2 = (_e643 + 1i);
        }
    }
    let _e645 = origin;
    let _e646 = along;
    let _e647 = hi_3;
    clip_2 = (_e645 + (_e646 * _e647));
    let _e650 = clip_2;
    let _e653 = clip_2[3u];
    ndc_4 = (_e650.xyz / vec3(_e653));
    let _e656 = ndc_4;
    param_90 = _e656;
    let _e657 = historyUV_u0028_vf3_u003b((&param_90));
    uv_3 = _e657;
    let _e658 = uv_3;
    let _e659 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e658, 0f);
    d_7 = _e659.x;
    let _e661 = d_7;
    if (_e661 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e665 = unnamed_1.reflectionMatrices[1i];
    let _e666 = ndc_4;
    let _e667 = _e666.xy;
    let _e668 = d_7;
    h_2 = (_e665 * vec4<f32>(_e667.x, _e667.y, _e668, 1f));
    let _e673 = h_2;
    let _e676 = h_2[3u];
    hit_2 = (_e673.xyz / vec3(_e676));
    let _e681 = unnamed_1.reflectionMatrices[2i];
    let _e682 = hit_2;
    before_1 = (_e681 * vec4<f32>(_e682.x, _e682.y, _e682.z, 1f));
    let _e689 = before_1[3u];
    if (_e689 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e691 = before_1;
    let _e694 = before_1[3u];
    previous = (_e691.xyz / vec3(_e694));
    let _e697 = previous;
    if any((abs(_e697.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e702 = previous;
    param_91 = _e702;
    let _e703 = historyUV_u0028_vf3_u003b((&param_91));
    back = _e703;
    let _e704 = back;
    let _e705 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e704, 0f);
    pd = _e705.x;
    let _e707 = pd;
    if (_e707 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e711 = unnamed_1.reflectionMatrices[3i];
    let _e712 = previous;
    let _e713 = _e712.xy;
    let _e714 = pd;
    ph = (_e711 * vec4<f32>(_e713.x, _e713.y, _e714, 1f));
    let _e719 = thickness;
    let _e722 = unnamed.camera;
    let _e724 = hit_2;
    tolerance = max((0.5f * _e719), (0.02f * distance(_e722.xyz, _e724)));
    let _e728 = ph;
    let _e731 = ph[3u];
    let _e734 = hit_2;
    let _e736 = tolerance;
    if (distance((_e728.xyz / vec3(_e731)), _e734) > _e736) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e738 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e738));
    let _e741 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e741));
    let _e746 = back;
    let _e747 = size_3;
    let _e750 = limit;
    let _e752 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e746, (vec2(0.5f) / _e747), _e750), 0f);
    c_5 = _e752.xyz;
    let _e754 = (*roughness_3);
    let _e755 = (*roughness_3);
    let _e757 = hi_3;
    let _e760 = unnamed.camera;
    let _e762 = hit_2;
    spread = min((((_e754 * _e755) * _e757) / max(distance(_e760.xyz, _e762), 0.1f)), 0.05f);
    let _e767 = spread;
    let _e769 = size_3[1u];
    if ((_e767 * _e769) >= 1f) {
        let _e772 = spread;
        let _e774 = size_3[1u];
        let _e777 = size_3[0u];
        let _e779 = spread;
        o = vec2<f32>(((_e772 * _e774) / _e777), _e779);
        let _e781 = back;
        let _e782 = o;
        let _e784 = size_3;
        let _e787 = limit;
        let _e789 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e781 + _e782), (vec2(0.5f) / _e784), _e787), 0f);
        let _e791 = c_5;
        c_5 = (_e791 + _e789.xyz);
        let _e793 = back;
        let _e794 = o;
        let _e796 = size_3;
        let _e799 = limit;
        let _e801 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e793 - _e794), (vec2(0.5f) / _e796), _e799), 0f);
        let _e803 = c_5;
        c_5 = (_e803 + _e801.xyz);
        let _e805 = back;
        let _e807 = o[0u];
        let _e809 = o[1u];
        let _e813 = size_3;
        let _e816 = limit;
        let _e818 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e805 + vec2<f32>(_e807, -(_e809))), (vec2(0.5f) / _e813), _e816), 0f);
        let _e820 = c_5;
        c_5 = (_e820 + _e818.xyz);
        let _e822 = back;
        let _e824 = o[0u];
        let _e827 = o[1u];
        let _e830 = size_3;
        let _e833 = limit;
        let _e835 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e822 + vec2<f32>(-(_e824), _e827)), (vec2(0.5f) / _e830), _e833), 0f);
        let _e837 = c_5;
        c_5 = (_e837 + _e835.xyz);
        let _e839 = c_5;
        c_5 = (_e839 * 0.2f);
    }
    let _e842 = surfaceMode[1u];
    if (_e842 < 0.5f) {
        let _e844 = c_5;
        param_92 = _e844;
        let _e845 = srgbToLinear_u0028_vf3_u003b((&param_92));
        c_5 = _e845;
    }
    let _e848 = unnamed.sun[3u];
    let _e850 = c_5;
    c_5 = (_e850 / vec3(max(_e848, 0.000001f)));
    let _e853 = uv_3;
    let _e854 = uv_3;
    let _e858 = back;
    let _e859 = back;
    edge_2 = min(min(_e853, (vec2(1f) - _e854)), min(_e858, (vec2(1f) - _e859)));
    let _e864 = fade;
    let _e866 = edge_2[0u];
    let _e868 = edge_2[1u];
    confidence = (_e864 * smoothstep(0f, 0.06f, min(_e866, _e868)));
    let _e872 = hi_3;
    let _e873 = reach_2;
    let _e877 = confidence;
    confidence = (_e877 * (1f - smoothstep(0.75f, 1f, (_e872 / _e873))));
    let _e879 = c_5;
    let _e880 = max(_e879, vec3<f32>(0f, 0f, 0f));
    let _e881 = confidence;
    let _e883 = settings[0u];
    return vec4<f32>(_e880.x, _e880.y, _e880.z, (_e881 * _e883));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: f32;
    var baked: vec4<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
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
    var param_98: i32;
    var param_99: vec3<f32>;
    var scale: f32;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: f32;
    var param_105: vec2<f32>;
    var param_106: f32;
    var param_107: f32;
    var param_108: vec2<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var param_111: vec2<f32>;
    var param_112: f32;
    var param_113: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<f32>;
    var param_117: f32;
    var param_118: f32;
    var param_119: vec2<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var param_122: vec2<f32>;
    var param_123: f32;
    var param_124: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: f32;
    var lut: vec2<f32>;
    var param_128: vec2<f32>;
    var param_129: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e429 = unnamed_1.localLights[0i][1u];
    intensity = _e429;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e430 = (*n_9);
    param_93 = _e430;
    let _e431 = (*v_4);
    param_94 = _e431;
    let _e432 = (*roughness_4);
    param_95 = _e432;
    let _e433 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_93), (&param_94), (&param_95));
    traced = _e433;
    let _e434 = screenOcclusion_u0028_();
    let _e435 = (*ao_1);
    (*ao_1) = (_e435 * _e434);
    let _e437 = (*n_9);
    param_96 = _e437;
    let _e438 = (*v_4);
    param_97 = _e438;
    let _e439 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    baked = _e439;
    let _e440 = intensity;
    if (_e440 < 0f) {
        let _e442 = baked;
        let _e445 = baked[3u];
        let _e448 = (*base_2);
        let _e450 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e442.xyz, vec3(_e445)) * _e448) * (1f - _e450));
        let _e454 = traced[3u];
        if (_e454 > 0f) {
            let _e456 = (*n_9);
            let _e457 = (*v_4);
            nv = clamp(dot(_e456, _e457), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e460 = (*roughness_4);
            let _e461 = c0_;
            let _e463 = c1_;
            q_1 = ((_e461 * _e460) + _e463);
            let _e466 = q_1[0u];
            let _e468 = q_1[0u];
            let _e470 = nv;
            let _e475 = q_1[0u];
            let _e478 = q_1[1u];
            a004_ = ((min((_e466 * _e468), exp2((-9.28f * _e470))) * _e475) + _e478);
            let _e480 = a004_;
            let _e482 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e480) + _e482.zw);
            let _e485 = traced;
            let _e488 = traced[3u];
            let _e490 = (*base_2);
            let _e491 = (*metallic_1);
            let _e495 = ab[0u];
            let _e498 = ab[1u];
            let _e499 = (*metallic_1);
            let _e505 = (*ao_1);
            (*reflection_1) = (((_e485.xyz * _e488) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e490, vec3(_e491)) * _e495) + vec3((_e498 * mix(1f, 1f, _e499))))) * _e505);
        }
        let _e507 = ambient;
        let _e508 = (*ao_1);
        let _e510 = (*reflection_1);
        return ((_e507 * _e508) + _e510);
    }
    let _e515 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e515, 1f);
    let _e517 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e517));
    let _e520 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e520).x) / 6f);
    let _e528 = unnamed_1.bakedLight[3i][3u];
    if (_e528 > 0f) {
        let _e533 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e533;
        let _e534 = textureDimensions(environmentMapTexture, 0i);
        let _e537 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e534)) / vec2(_e537));
    }
    let _e540 = (*v_4);
    let _e542 = (*n_9);
    r_3 = reflect(-(_e540), _e542);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e547 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e547);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e549 = i_6;
        if (_e549 < 4i) {
            let _e551 = i_6;
            let _e552 = probes;
            let _e554 = rest;
            if ((_e551 >= _e552) || (_e554 <= 0f)) {
                break;
            }
            let _e557 = i_6;
            param_98 = _e557;
            let _e558 = world;
            param_99 = _e558;
            let _e559 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_98), (&param_99));
            let _e560 = rest;
            w_1 = min(_e559, _e560);
            let _e562 = w_1;
            if (_e562 <= 0f) {
                continue;
            }
            let _e564 = w_1;
            let _e565 = i_6;
            let _e571 = unnamed_1.reflectionData[(5i + (2i * _e565))][3u];
            scale = (_e564 * _e571);
            let _e573 = scale;
            let _e574 = i_6;
            param_100 = _e574;
            let _e575 = world;
            param_101 = _e575;
            let _e576 = r_3;
            param_102 = _e576;
            let _e577 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_100), (&param_101), (&param_102));
            param_103 = _e577;
            let _e578 = pitch_3;
            param_104 = _e578;
            let _e579 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_103), (&param_104));
            let _e580 = i_6;
            param_105 = _e579;
            param_106 = f32((_e580 + 1i));
            let _e583 = (*roughness_4);
            param_107 = _e583;
            let _e584 = grid_2;
            param_108 = _e584;
            let _e585 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_105), (&param_106), (&param_107), (&param_108));
            let _e587 = prefiltered;
            prefiltered = (_e587 + (_e585 * _e573));
            let _e589 = scale;
            let _e590 = (*n_9);
            param_109 = _e590;
            let _e591 = pitch_3;
            param_110 = _e591;
            let _e592 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_109), (&param_110));
            let _e593 = i_6;
            param_111 = _e592;
            param_112 = f32((_e593 + 1i));
            let _e596 = grid_2;
            param_113 = _e596;
            let _e597 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_111), (&param_112), (&param_113));
            let _e599 = irradianceOverPi;
            irradianceOverPi = (_e599 + (_e597 * _e589));
            let _e601 = w_1;
            let _e602 = rest;
            rest = (_e602 - _e601);
            continue;
        } else {
            break;
        }
        continuing {
            let _e604 = i_6;
            i_6 = (_e604 + 1i);
        }
    }
    let _e606 = rest;
    if (_e606 > 0f) {
        let _e608 = rest;
        let _e609 = intensity;
        let _e611 = r_3;
        param_114 = _e611;
        let _e612 = pitch_3;
        param_115 = _e612;
        let _e613 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
        param_116 = _e613;
        param_117 = 0f;
        let _e614 = (*roughness_4);
        param_118 = _e614;
        let _e615 = grid_2;
        param_119 = _e615;
        let _e616 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118), (&param_119));
        let _e618 = prefiltered;
        prefiltered = (_e618 + (_e616 * (_e608 * _e609)));
        let _e620 = rest;
        let _e621 = intensity;
        let _e623 = (*n_9);
        param_120 = _e623;
        let _e624 = pitch_3;
        param_121 = _e624;
        let _e625 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_120), (&param_121));
        param_122 = _e625;
        param_123 = 0f;
        let _e626 = grid_2;
        param_124 = _e626;
        let _e627 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_122), (&param_123), (&param_124));
        let _e629 = irradianceOverPi;
        irradianceOverPi = (_e629 + (_e627 * (_e620 * _e621)));
    }
    let _e632 = baked[3u];
    if (_e632 > 0f) {
        let _e634 = baked;
        let _e637 = irradianceOverPi;
        dark = min(1f, (dot(_e634.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e637, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e642 = dark;
        let _e644 = baked[3u];
        let _e646 = prefiltered;
        prefiltered = (_e646 * mix(1f, _e642, _e644));
        let _e648 = irradianceOverPi;
        let _e649 = baked;
        let _e652 = baked[3u];
        irradianceOverPi = mix(_e648, _e649.xyz, vec3(_e652));
    }
    let _e655 = (*n_9);
    param_125 = _e655;
    let _e656 = r_3;
    param_126 = _e656;
    let _e657 = (*roughness_4);
    param_127 = _e657;
    let _e658 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_125), (&param_126), (&param_127));
    liveLight = _e658;
    let _e659 = prefiltered;
    let _e661 = liveLight[3u];
    let _e664 = liveLight;
    let _e667 = traced;
    let _e670 = traced[3u];
    prefiltered = mix(((_e659 * (1f - _e661)) + _e664.xyz), _e667.xyz, vec3(_e670));
    let _e673 = (*n_9);
    let _e674 = (*v_4);
    let _e677 = (*roughness_4);
    param_128 = vec2<f32>(clamp(dot(_e673, _e674), 0f, 1f), _e677);
    let _e679 = pitch_3;
    param_129 = _e679;
    let _e680 = innerTile_u0028_vf2_u003b_f1_u003b((&param_128), (&param_129));
    lut = _e680;
    let _e681 = lut;
    let _e683 = grid_2;
    let _e685 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e681 + vec2<f32>(0f, 7f)) / _e683), 0f);
    ab_1 = _e685.xy;
    let _e687 = (*base_2);
    let _e688 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e687, vec3(_e688));
    let _e691 = f0_;
    let _e693 = ab_1[0u];
    let _e696 = ab_1[1u];
    let _e697 = (*metallic_1);
    f_2 = ((_e691 * _e693) + vec3((_e696 * mix(1f, 1f, _e697))));
    let _e702 = (*ao_1);
    let _e703 = prefiltered;
    let _e705 = f_2;
    (*reflection_1) = ((_e703 * _e702) * _e705);
    let _e707 = (*reflection_1);
    let _e708 = (*ao_1);
    let _e709 = irradianceOverPi;
    let _e711 = (*base_2);
    let _e713 = (*metallic_1);
    let _e716 = f_2;
    return (_e707 + ((((_e709 * _e708) * _e711) * (1f - _e713)) * (vec3(1f) - _e716)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e362 = (*areaShare);
    (*areaShare) = clamp(_e362, 0.000001f, 0.9999f);
    let _e364 = (*upright);
    let _e365 = (*upright);
    let _e367 = (*areaShare);
    if ((_e364 * _e365) > _e367) {
        let _e369 = (*upright);
        return max(_e369, 0f);
    }
    let _e371 = (*upright);
    let _e372 = (*upright);
    areaSlope = sqrt(max((1f - (_e371 * _e372)), 0.000001f));
    let _e377 = (*areaShare);
    areaCot = sqrt(((1f / _e377) - 1f));
    let _e381 = areaCot;
    let _e383 = (*upright);
    let _e385 = areaSlope;
    areaCut = clamp(((-(_e381) * _e383) / _e385), -1f, 1f);
    let _e388 = areaSlope;
    let _e389 = areaCut;
    let _e390 = areaCut;
    areaChord = (_e388 * sqrt((1f - (_e389 * _e390))));
    let _e395 = (*upright);
    let _e396 = areaCut;
    let _e399 = areaCot;
    let _e400 = areaChord;
    let _e403 = (*areaShare);
    let _e405 = areaChord;
    let _e406 = areaCot;
    areaSum = ((((_e395 * acos(_e396)) - (_e399 * _e400)) * _e403) + atan2(_e405, _e406));
    let _e409 = areaSum;
    let _e410 = (*areaShare);
    return max(0f, (_e409 / (3.1415927f * _e410)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_14: f32;

    let _e360 = (*a_2);
    let _e361 = (*b_1);
    areaPerp = cross(_e360, _e361);
    let _e363 = areaPerp;
    areaSine = length(_e363);
    let _e365 = areaPerp;
    let _e366 = areaSine;
    if (_e366 > 0.0001f) {
        let _e368 = areaSine;
        let _e369 = (*a_2);
        let _e370 = (*b_1);
        let _e373 = areaSine;
        local_14 = (atan2(_e368, dot(_e369, _e370)) / _e373);
    } else {
        local_14 = 1f;
    }
    let _e375 = local_14;
    return (_e365 * _e375);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_3: vec3<f32>;
    var b_2: vec3<f32>;
    var c_6: vec3<f32>;
    var d_8: vec3<f32>;
    var total_1: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var local_15: vec3<f32>;

    let _e372 = (*areaCenter);
    let _e373 = (*areaSide);
    let _e375 = (*areaRise);
    a_3 = normalize(((_e372 - _e373) - _e375));
    let _e378 = (*areaCenter);
    let _e379 = (*areaSide);
    let _e381 = (*areaRise);
    b_2 = normalize(((_e378 + _e379) - _e381));
    let _e384 = (*areaCenter);
    let _e385 = (*areaSide);
    let _e387 = (*areaRise);
    c_6 = normalize(((_e384 + _e385) + _e387));
    let _e390 = (*areaCenter);
    let _e391 = (*areaSide);
    let _e393 = (*areaRise);
    d_8 = normalize(((_e390 - _e391) + _e393));
    let _e396 = a_3;
    param_130 = _e396;
    let _e397 = b_2;
    param_131 = _e397;
    let _e398 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    let _e399 = b_2;
    param_132 = _e399;
    let _e400 = c_6;
    param_133 = _e400;
    let _e401 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    let _e403 = c_6;
    param_134 = _e403;
    let _e404 = d_8;
    param_135 = _e404;
    let _e405 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
    let _e407 = d_8;
    param_136 = _e407;
    let _e408 = a_3;
    param_137 = _e408;
    let _e409 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_136), (&param_137));
    total_1 = ((((_e398 + _e401) + _e405) + _e409) * 0.5f);
    let _e412 = total_1;
    let _e413 = (*areaCenter);
    if (dot(_e412, _e413) < 0f) {
        let _e416 = total_1;
        local_15 = -(_e416);
    } else {
        let _e418 = total_1;
        local_15 = _e418;
    }
    let _e419 = local_15;
    return _e419;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_16: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l: vec3<f32>;
    var h_3: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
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
    var local_17: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_18: f32;
    var param_145: f32;
    var param_146: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e408 = (*v_5);
    let _e410 = (*n_10);
    areaMirror = reflect(-(_e408), _e410);
    let _e412 = areaMirror;
    let _e413 = (*areaFacing);
    slant_1 = dot(_e412, _e413);
    let _e415 = (*areaCenter_1);
    let _e416 = (*areaFacing);
    areaAhead = dot(_e415, _e416);
    let _e418 = slant_1;
    if (_e418 < -0.0001f) {
        let _e420 = areaAhead;
        let _e421 = slant_1;
        local_16 = (_e420 / _e421);
    } else {
        let _e423 = (*areaCenter_1);
        local_16 = (10000f * length(_e423));
    }
    let _e426 = local_16;
    reach_3 = _e426;
    let _e427 = areaMirror;
    let _e428 = reach_3;
    let _e430 = (*areaCenter_1);
    areaPoint = ((_e427 * _e428) - _e430);
    let _e432 = (*areaCenter_1);
    let _e433 = (*areaSide_1);
    let _e434 = areaPoint;
    let _e435 = (*areaSide_1);
    let _e437 = (*areaSide_1);
    let _e438 = (*areaSide_1);
    let _e444 = (*areaRise_1);
    let _e445 = areaPoint;
    let _e446 = (*areaRise_1);
    let _e448 = (*areaRise_1);
    let _e449 = (*areaRise_1);
    nearest_1 = ((_e432 + (_e433 * clamp((dot(_e434, _e435) / dot(_e437, _e438)), -1f, 1f))) + (_e444 * clamp((dot(_e445, _e446) / dot(_e448, _e449)), -1f, 1f)));
    let _e455 = nearest_1;
    l = normalize(_e455);
    let _e457 = (*v_5);
    let _e458 = l;
    param_138 = (_e457 + _e458);
    let _e460 = (*n_10);
    param_139 = _e460;
    let _e461 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_138), (&param_139));
    h_3 = _e461;
    let _e462 = (*n_10);
    let _e463 = l;
    nl = clamp(dot(_e462, _e463), 0f, 1f);
    let _e466 = (*n_10);
    let _e467 = (*v_5);
    nv_1 = clamp(dot(_e466, _e467), 0f, 1f);
    let _e470 = (*n_10);
    let _e471 = h_3;
    nh = clamp(dot(_e470, _e471), 0f, 1f);
    let _e474 = (*v_5);
    let _e475 = h_3;
    vh = clamp(dot(_e474, _e475), 0f, 1f);
    let _e478 = (*roughness_5);
    let _e479 = (*roughness_5);
    let _e481 = (*roughness_5);
    let _e483 = (*roughness_5);
    a2_ = (((_e478 * _e479) * _e481) * _e483);
    let _e485 = nh;
    let _e486 = nh;
    let _e489 = a2_;
    let _e490 = nh;
    let _e492 = nh;
    f_3 = ((1f - (_e485 * _e486)) + ((_e489 * _e490) * _e492));
    let _e495 = nl;
    let _e496 = nv_1;
    let _e497 = nv_1;
    let _e499 = a2_;
    let _e502 = a2_;
    let _e506 = nv_1;
    let _e507 = nl;
    let _e508 = nl;
    let _e510 = a2_;
    let _e513 = a2_;
    smith = ((_e495 * sqrt((((_e496 * _e497) * (1f - _e499)) + _e502))) + (_e506 * sqrt((((_e507 * _e508) * (1f - _e510)) + _e513))));
    let _e518 = smith;
    if (_e518 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e520 = a2_;
    let _e521 = f_3;
    let _e523 = f_3;
    let _e526 = smith;
    let _e529 = nl;
    areaLobe = (((_e520 / ((3.1415927f * _e521) * _e523)) * (0.5f / _e526)) * _e529);
    let _e531 = areaLobe;
    let _e532 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e531 * _e532), 50f))));
    let _e538 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e538);
    let _e540 = areaRough;
    if (_e540 < 1f) {
        let _e542 = (*v_5);
        let _e543 = (*n_10);
        let _e546 = (*n_10)[0u];
        if (abs(_e546) < 0.9f) {
            let _e549 = (*n_10);
            local_17 = normalize(cross(_e549, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e552 = (*n_10);
            local_17 = normalize(cross(_e552, vec3<f32>(0f, 1f, 0f)));
        }
        param_140 = cross(_e542, _e543);
        let _e555 = local_17;
        param_141 = _e555;
        let _e556 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
        areaAcross = _e556;
        let _e557 = (*roughness_5);
        let _e559 = (*roughness_5);
        areaWide = ((2f * _e557) * _e559);
        let _e561 = areaWide;
        let _e562 = nv_1;
        areaNarrow = (_e561 * max(_e562, 0.05f));
        let _e565 = areaAcross;
        let _e566 = areaWide;
        let _e568 = (_e565 / vec3(_e566));
        let _e569 = areaAcross;
        let _e570 = areaMirror;
        let _e572 = areaNarrow;
        let _e574 = (cross(_e569, _e570) / vec3(_e572));
        let _e575 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e568.x, _e568.y, _e568.z), vec3<f32>(_e574.x, _e574.y, _e574.z), vec3<f32>(_e575.x, _e575.y, _e575.z)));
        let _e590 = areaSqueeze;
        let _e591 = (*areaCenter_1);
        let _e593 = areaSqueeze;
        let _e594 = (*areaSide_1);
        let _e596 = areaSqueeze;
        let _e597 = (*areaRise_1);
        param_142 = (_e590 * _e591);
        param_143 = (_e593 * _e594);
        param_144 = (_e596 * _e597);
        let _e599 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_142), (&param_143), (&param_144));
        areaGathered = _e599;
        let _e600 = areaGathered;
        areaShare_1 = length(_e600);
        let _e602 = areaSqueeze;
        let _e603 = l;
        areaToward = (_e602 * _e603);
        let _e605 = areaToward;
        let _e606 = areaToward;
        areaSpread = dot(_e605, _e606);
        let _e609 = areaToward[2u];
        let _e611 = areaWide;
        let _e613 = areaNarrow;
        let _e615 = areaSpread;
        let _e617 = areaSpread;
        areaDensity = (max(_e609, 0f) / ((((3.1415927f * _e611) * _e613) * _e615) * _e617));
        let _e620 = areaShare_1;
        if (_e620 > 0.000000001f) {
            let _e622 = areaShare_1;
            let _e625 = areaGathered[2u];
            let _e626 = areaShare_1;
            let _e628 = areaShare_1;
            param_145 = (_e625 / _e626);
            param_146 = (_e628 / 3.1415927f);
            let _e630 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_145), (&param_146));
            let _e632 = areaLobe;
            let _e633 = areaDensity;
            local_18 = (((_e622 / 3.1415927f) * _e630) * min((_e632 / max(_e633, 0.000000001f)), 1.5f));
        } else {
            local_18 = 0f;
        }
        let _e638 = local_18;
        areaInLobe = _e638;
        let _e639 = areaInLobe;
        let _e640 = areaFilled;
        let _e641 = areaRough;
        areaFilled = mix(_e639, _e640, _e641);
    }
    let _e643 = vh;
    schlick = pow((1f - _e643), 5f);
    let _e646 = schlick;
    let _e651 = (*base_3);
    let _e652 = schlick;
    let _e655 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e646)))), mix(_e651, vec3<f32>(1f, 1f, 1f), vec3(_e652)), vec3(_e655));
    let _e658 = areaFresnel;
    let _e659 = (*highlight);
    let _e660 = areaFilled;
    let _e663 = (*solidAngle);
    return (_e658 * (((_e659 * _e660) * 3.1415927f) / max(_e663, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_7: ptr<function, f32>) -> f32 {
    var k_3: i32;
    var before_2: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e364 = (*at_7);
    (*at_7) = clamp(_e364, 0f, 8f);
    let _e366 = (*at_7);
    k_3 = min(i32(_e366), 7i);
    let _e369 = k_3;
    if (_e369 == 0i) {
        local_19 = 0f;
    } else {
        let _e371 = k_3;
        if (_e371 <= 4i) {
            let _e373 = k_3;
            let _e376 = (*smokeNear)[(_e373 - 1i)];
            local_20 = _e376;
        } else {
            let _e377 = k_3;
            let _e380 = (*smokeFar)[(_e377 - 5i)];
            local_20 = _e380;
        }
        let _e381 = local_20;
        local_19 = _e381;
    }
    let _e382 = local_19;
    before_2 = _e382;
    let _e383 = k_3;
    if (_e383 < 4i) {
        let _e385 = k_3;
        let _e387 = (*smokeNear)[_e385];
        local_21 = _e387;
    } else {
        let _e388 = k_3;
        let _e391 = (*smokeFar)[(_e388 - 4i)];
        local_21 = _e391;
    }
    let _e392 = local_21;
    smokeAfter = _e392;
    let _e393 = before_2;
    let _e394 = smokeAfter;
    let _e395 = (*at_7);
    let _e396 = k_3;
    return exp(-(mix(_e393, _e394, (_e395 - f32(_e396)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e356 = (*index_2);
    let _e358 = (*index_2);
    let _e362 = textureLoad(localLightDataTexture, vec2<i32>((_e356 & 255i), (_e358 >> u32(8i))), 0i);
    return _e362;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_8: f32;
    var param_147: i32;
    var param_148: i32;
    var o_1: vec3<f32>;
    var q_2: vec2<f32>;
    var local_22: vec2<f32>;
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
    var local_23: f32;
    var local_24: f32;
    var param_149: vec4<f32>;
    var param_150: vec4<f32>;
    var param_151: f32;
    var phi_2766_: bool;
    var phi_2785_: bool;

    let _e383 = unnamed_1.localLights[1i][3u];
    let _e385 = (*i_7);
    let _e389 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e383) + (3i * (_e385 - i32(_e389))));
    let _e394 = (*ray_1);
    let _e396 = smokeMore;
    param_147 = (_e396 + 1i);
    let _e398 = lightTexel_u0028_i1_u003b((&param_147));
    let _e401 = smokeMore;
    param_148 = (_e401 + 2i);
    let _e403 = lightTexel_u0028_i1_u003b((&param_148));
    at_8 = ((length(_e394) - _e398.w) * _e403.w);
    let _e406 = at_8;
    if (_e406 <= 0f) {
        return 1f;
    }
    let _e408 = (*ray_1);
    let _e410 = (*ray_1)[0u];
    let _e413 = (*ray_1)[1u];
    let _e417 = (*ray_1)[2u];
    o_1 = (_e408 / vec3(max(((abs(_e410) + abs(_e413)) + abs(_e417)), 0.000000001f)));
    let _e424 = o_1[2u];
    if (_e424 >= 0f) {
        let _e426 = o_1;
        local_22 = _e426.xy;
    } else {
        let _e428 = o_1;
        let _e434 = o_1[0u];
        let _e438 = o_1[1u];
        local_22 = ((vec2(1f) - abs(_e428.yx)) * vec2<f32>(select(-1f, 1f, (_e434 >= 0f)), select(-1f, 1f, (_e438 >= 0f))));
    }
    let _e443 = local_22;
    q_2 = _e443;
    let _e444 = q_2;
    uv_4 = ((((_e444 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e451 = uv_4;
    first_1 = floor(_e451);
    let _e453 = uv_4;
    let _e454 = first_1;
    f_4 = (_e453 - _e454);
    let _e459 = unnamed_1.smokeMap[3i][0u];
    let _e461 = (*smokeSlot);
    let _e474 = unnamed_1.smokeMap[3i][1u];
    let _e476 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e459) + (128i * (_e461 - (i32(floor((f32(_e461) / f32(2i)))) * 2i)))), (i32(_e474) + (64i * (_e476 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e481 = n_11;
        if (_e481 < 4i) {
            let _e483 = n_11;
            let _e485 = n_11;
            smokeStep = vec2<i32>((_e483 & 1i), (_e485 >> u32(1i)));
            let _e489 = first_1;
            let _e491 = smokeStep;
            texel_2 = (vec2<i32>(_e489) + _e491);
            let _e494 = smokeStep[0u];
            if (_e494 == 1i) {
                let _e497 = f_4[0u];
                local_23 = _e497;
            } else {
                let _e499 = f_4[0u];
                local_23 = (1f - _e499);
            }
            let _e501 = local_23;
            let _e503 = smokeStep[1u];
            if (_e503 == 1i) {
                let _e506 = f_4[1u];
                local_24 = _e506;
            } else {
                let _e508 = f_4[1u];
                local_24 = (1f - _e508);
            }
            let _e510 = local_24;
            share_1 = (_e501 * _e510);
            let _e513 = texel_2[0u];
            let _e514 = (_e513 < 0i);
            phi_2766_ = _e514;
            if !(_e514) {
                let _e517 = texel_2[0u];
                phi_2766_ = (_e517 > 63i);
            }
            let _e520 = phi_2766_;
            if _e520 {
                let _e522 = texel_2[0u];
                let _e525 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e522, 0i, 63i), (63i - _e525));
            }
            let _e529 = texel_2[1u];
            let _e530 = (_e529 < 0i);
            phi_2785_ = _e530;
            if !(_e530) {
                let _e533 = texel_2[1u];
                phi_2785_ = (_e533 > 63i);
            }
            let _e536 = phi_2785_;
            if _e536 {
                let _e538 = texel_2[0u];
                let _e541 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e538), clamp(_e541, 0i, 63i));
            }
            let _e544 = origin_1;
            let _e545 = texel_2;
            texel_2 = (_e544 + (clamp(_e545, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e549 = share_1;
            let _e550 = texel_2;
            let _e551 = textureLoad(localLightDataTexture, _e550, 0i);
            let _e553 = smokeNear_1;
            smokeNear_1 = (_e553 + (_e551 * _e549));
            let _e555 = share_1;
            let _e556 = texel_2;
            let _e558 = textureLoad(localLightDataTexture, (_e556 + vec2<i32>(1i, 0i)), 0i);
            let _e560 = smokeFar_1;
            smokeFar_1 = (_e560 + (_e558 * _e555));
            continue;
        } else {
            break;
        }
        continuing {
            let _e562 = n_11;
            n_11 = (_e562 + 1i);
        }
    }
    let _e564 = smokeNear_1;
    param_149 = _e564;
    let _e565 = smokeFar_1;
    param_150 = _e565;
    let _e566 = at_8;
    param_151 = _e566;
    let _e567 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_149), (&param_150), (&param_151));
    return _e567;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_25: f32;

    let _e357 = (*gap_3);
    if (_e357 <= 0f) {
        local_25 = 1f;
    } else {
        let _e359 = (*gap_3);
        let _e361 = lightDepth;
        local_25 = exp((-(_e359) / max(_e361, 0.000001f)));
    }
    let _e365 = local_25;
    return _e365;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e355 = lightDepth;
    return (_e355 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_152: i32;
    var param_153: i32;
    var param_154: i32;
    var param_155: i32;

    let _e364 = unnamed_1.localLights[0i][0u];
    let _e367 = (*tile_1);
    at_9 = ((4i * i32(_e364)) + (4i * _e367));
    let _e370 = at_9;
    param_152 = _e370;
    let _e371 = lightTexel_u0028_i1_u003b((&param_152));
    let _e372 = at_9;
    param_153 = (_e372 + 1i);
    let _e374 = lightTexel_u0028_i1_u003b((&param_153));
    let _e375 = at_9;
    param_154 = (_e375 + 2i);
    let _e377 = lightTexel_u0028_i1_u003b((&param_154));
    let _e378 = at_9;
    param_155 = (_e378 + 3i);
    let _e380 = lightTexel_u0028_i1_u003b((&param_155));
    return mat4x4<f32>(vec4<f32>(_e371.x, _e371.y, _e371.z, _e371.w), vec4<f32>(_e374.x, _e374.y, _e374.z, _e374.w), vec4<f32>(_e377.x, _e377.y, _e377.z, _e377.w), vec4<f32>(_e380.x, _e380.y, _e380.z, _e380.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_26: i32;
    var param_158: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_159: i32;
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
    var param_160: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_4: f32;
    var param_161: f32;
    var b_3: f32;
    var param_162: f32;
    var c_7: f32;
    var param_163: f32;
    var d_9: f32;
    var param_164: f32;
    var phi_4286_: bool;
    var phi_4297_: bool;

    let _e404 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e404));
    let _e408 = size_4[0u];
    tile_2 = vec2((_e408 / 6f));
    let _e411 = (*setting);
    slot = (i32(_e411) - 1i);
    let _e415 = size_4[1u];
    let _e417 = tile_2[1u];
    rows = i32(((_e415 / _e417) + 0.5f));
    let _e421 = (*distanceToLight);
    let _e424 = tile_2[0u];
    footprint = ((2f * _e421) / _e424);
    let _e426 = (*shadowSpread);
    let _e427 = footprint;
    footprint = (_e427 * _e426);
    let _e429 = surfaceNormal;
    param_156 = _e429;
    param_157 = vec3<f32>(0f, 1f, 0f);
    let _e430 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_156), (&param_157));
    normal = _e430;
    let _e431 = normal;
    let _e432 = (*l_1);
    nl_1 = dot(_e431, _e432);
    let _e434 = nl_1;
    if (_e434 < 0f) {
        let _e436 = normal;
        normal = -(_e436);
    }
    let _e438 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e438 > 1f));
    let _e441 = world;
    let _e442 = shadowOffset;
    let _e444 = footprint;
    let _e445 = normal;
    let _e446 = nl_1;
    let _e447 = nl_1;
    let _e453 = towardLight;
    let _e454 = (*l_1);
    receiver = ((_e441 + _e442) + (((_e445 * sqrt(max(0f, (1f - (_e446 * _e447))))) + (_e454 * _e453)) * _e444));
    let _e459 = (*spot);
    if _e459 {
        local_26 = 0i;
    } else {
        let _e460 = receiver;
        let _e461 = (*position);
        param_158 = (_e460 - _e461);
        let _e463 = pointFace_u0028_vf3_u003b((&param_158));
        local_26 = _e463;
    }
    let _e464 = local_26;
    face_3 = _e464;
    let _e465 = slot;
    let _e466 = rows;
    let _e468 = face_3;
    let _e470 = slot;
    let _e471 = rows;
    cell_2 = vec2<i32>(((_e465 / _e466) + _e468), (_e470 - (i32(floor((f32(_e470) / f32(_e471)))) * _e471)));
    let _e481 = cell_2[1u];
    let _e484 = cell_2[0u];
    param_159 = ((6i * _e481) + _e484);
    let _e486 = localShadowMatrix_u0028_i1_u003b((&param_159));
    let _e487 = receiver;
    clip_3 = (_e486 * vec4<f32>(_e487.x, _e487.y, _e487.z, 1f));
    let _e494 = clip_3[3u];
    if (_e494 <= 0f) {
        return 1f;
    }
    let _e496 = clip_3;
    let _e499 = clip_3[3u];
    p_5 = (_e496.xyz / vec3(_e499));
    let _e503 = p_5[2u];
    let _e504 = (_e503 < 0f);
    phi_4286_ = _e504;
    if !(_e504) {
        let _e507 = p_5[2u];
        phi_4286_ = (_e507 > 1f);
    }
    let _e510 = phi_4286_;
    phi_4297_ = _e510;
    if !(_e510) {
        let _e512 = p_5;
        phi_4297_ = any((abs(_e512.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e518 = phi_4297_;
    if _e518 {
        return 1f;
    }
    let _e519 = p_5;
    uv_5 = ((_e519.xy * 0.5f) + vec2(0.5f));
    let _e525 = uv_5[1u];
    uv_5[1u] = (1f - _e525);
    let _e528 = uv_5;
    let _e529 = tile_2;
    texel_3 = ((_e528 * _e529) - vec2(0.5f));
    let _e533 = texel_3;
    first_2 = (floor(_e533) + vec2(0.5f));
    let _e537 = tile_2;
    let _e538 = cell_2;
    origin_2 = (_e537 * vec2<f32>(_e538));
    let _e541 = origin_2;
    let _e542 = first_2;
    let _e543 = tile_2;
    let _e548 = size_4;
    lo_4 = ((_e541 + clamp(_e542, vec2<f32>(0.5f, 0.5f), (_e543 - vec2(0.5f)))) / _e548);
    let _e550 = origin_2;
    let _e551 = first_2;
    let _e554 = tile_2;
    let _e559 = size_4;
    hi_4 = ((_e550 + clamp((_e551 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e554 - vec2(0.5f)))) / _e559);
    let _e561 = texel_3;
    f_5 = fract(_e561);
    let _e564 = p_5[2u];
    z = (_e564 - 0.0000005f);
    let _e566 = lo_4;
    let _e567 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e566, 0f);
    let _e570 = hi_4[0u];
    let _e572 = lo_4[1u];
    let _e574 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e570, _e572), 0f);
    let _e577 = lo_4[0u];
    let _e579 = hi_4[1u];
    let _e581 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e577, _e579), 0f);
    let _e583 = hi_4;
    let _e584 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e583, 0f);
    storedDepth = vec4<f32>(_e567.x, _e574.x, _e581.x, _e584.x);
    let _e587 = entersSurface_u0028_();
    lightEnters = _e587;
    let _e588 = lightEnters;
    if _e588 {
        let _e590 = cell_2[1u];
        let _e593 = cell_2[0u];
        param_160 = ((6i * _e590) + _e593);
        let _e595 = localShadowMatrix_u0028_i1_u003b((&param_160));
        m = _e595;
        let _e598 = m[0][2u];
        let _e601 = m[1][2u];
        let _e604 = m[2][2u];
        alongZ = vec3<f32>(_e598, _e601, _e604);
        let _e608 = m[0][3u];
        let _e611 = m[1][3u];
        let _e614 = m[2][3u];
        alongW = vec3<f32>(_e608, _e611, _e614);
        let _e616 = alongZ;
        let _e617 = alongW;
        let _e619 = alongW;
        let _e620 = alongW;
        slope = (dot(_e616, _e617) / dot(_e619, _e620));
        let _e625 = m[3][2u];
        let _e626 = slope;
        let _e629 = m[3][3u];
        start_2 = (_e625 - (_e626 * _e629));
        let _e633 = clip_3[3u];
        let _e634 = start_2;
        let _e635 = storedDepth;
        let _e636 = slope;
        gap_4 = (vec4(_e633) - (vec4(_e634) / min((_e635 - vec4(_e636)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e645 = gap_4[0u];
        param_161 = _e645;
        let _e646 = pastOccluder_u0028_f1_u003b((&param_161));
        a_4 = _e646;
        let _e648 = gap_4[1u];
        param_162 = _e648;
        let _e649 = pastOccluder_u0028_f1_u003b((&param_162));
        b_3 = _e649;
        let _e651 = gap_4[2u];
        param_163 = _e651;
        let _e652 = pastOccluder_u0028_f1_u003b((&param_163));
        c_7 = _e652;
        let _e654 = gap_4[3u];
        param_164 = _e654;
        let _e655 = pastOccluder_u0028_f1_u003b((&param_164));
        d_9 = _e655;
    } else {
        let _e656 = z;
        let _e658 = storedDepth[0u];
        a_4 = step(_e656, _e658);
        let _e660 = z;
        let _e662 = storedDepth[1u];
        b_3 = step(_e660, _e662);
        let _e664 = z;
        let _e666 = storedDepth[2u];
        c_7 = step(_e664, _e666);
        let _e668 = z;
        let _e670 = storedDepth[3u];
        d_9 = step(_e668, _e670);
    }
    let _e672 = a_4;
    let _e673 = b_3;
    let _e675 = f_5[0u];
    let _e677 = c_7;
    let _e678 = d_9;
    let _e680 = f_5[0u];
    let _e683 = f_5[1u];
    let _e685 = (*setting);
    return mix(mix(mix(_e672, _e673, _e675), mix(_e677, _e678, _e680), _e683), 1f, fract(_e685));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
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
    var local_27: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e379 = (*v_6);
    let _e380 = (*l_2);
    param_165 = (_e379 + _e380);
    let _e382 = (*n_12);
    param_166 = _e382;
    let _e383 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    h_4 = _e383;
    let _e384 = (*n_12);
    let _e385 = (*l_2);
    nl_2 = clamp(dot(_e384, _e385), 0f, 1f);
    let _e388 = (*n_12);
    let _e389 = (*v_6);
    nv_2 = clamp(dot(_e388, _e389), 0f, 1f);
    let _e392 = (*n_12);
    let _e393 = h_4;
    nh_1 = clamp(dot(_e392, _e393), 0f, 1f);
    let _e396 = (*v_6);
    let _e397 = h_4;
    vh_1 = clamp(dot(_e396, _e397), 0f, 1f);
    let _e400 = (*roughness_6);
    let _e401 = (*roughness_6);
    alpha = (_e400 * _e401);
    let _e403 = alpha;
    let _e404 = alpha;
    a2_1 = (_e403 * _e404);
    let _e406 = nh_1;
    let _e407 = nh_1;
    let _e410 = a2_1;
    let _e411 = nh_1;
    let _e413 = nh_1;
    f_6 = ((1f - (_e406 * _e407)) + ((_e410 * _e411) * _e413));
    let _e416 = a2_1;
    let _e417 = f_6;
    let _e419 = f_6;
    distribution = (_e416 / ((3.1415927f * _e417) * _e419));
    let _e422 = nl_2;
    let _e423 = nv_2;
    let _e424 = nv_2;
    let _e426 = a2_1;
    let _e429 = a2_1;
    let _e433 = nv_2;
    let _e434 = nl_2;
    let _e435 = nl_2;
    let _e437 = a2_1;
    let _e440 = a2_1;
    smith_1 = ((_e422 * sqrt((((_e423 * _e424) * (1f - _e426)) + _e429))) + (_e433 * sqrt((((_e434 * _e435) * (1f - _e437)) + _e440))));
    let _e445 = smith_1;
    if (_e445 > 0f) {
        let _e447 = (*highlight_1);
        let _e448 = distribution;
        let _e450 = smith_1;
        local_27 = ((_e447 * _e448) * (0.5f / _e450));
    } else {
        local_27 = 0f;
    }
    let _e453 = local_27;
    specular = _e453;
    let _e454 = vh_1;
    schlick_1 = pow((1f - _e454), 5f);
    let _e457 = (*base_4);
    let _e460 = specular;
    let _e462 = schlick_1;
    dielectric = mix((_e457 / vec3(3.1415927f)), vec3(_e460), vec3((1f * (0.04f + (0.96f * _e462)))));
    let _e468 = (*base_4);
    let _e469 = schlick_1;
    let _e472 = specular;
    metal = (mix(_e468, vec3<f32>(1f, 1f, 1f), vec3(_e469)) * _e472);
    let _e474 = nl_2;
    let _e476 = dielectric;
    let _e477 = metal;
    let _e478 = (*metallic_3);
    return (mix(_e476, _e477, vec3(_e478)) * (3.1415927f * _e474));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e359 = (*scatter)[0u];
    let _e361 = (*scatter)[1u];
    let _e363 = (*scatter)[2u];
    mostScatter = max(_e359, max(_e361, _e363));
    let _e366 = (*shadow_1);
    let _e369 = mostScatter;
    let _e370 = (*scatter);
    return pow(vec3(max(_e366, 0.00001f)), clamp((vec3(_e369) / max(_e370, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_169: vec3<f32>;
    var param_170: f32;
    var param_171: f32;
    var param_172: f32;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;

    let _e377 = (*v_7);
    let _e378 = (*l_3);
    param_167 = (_e377 + _e378);
    let _e380 = (*n_13);
    param_168 = _e380;
    let _e381 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_167), (&param_168));
    h_5 = _e381;
    let _e382 = (*n_13);
    let _e383 = (*l_3);
    let _e386 = (*smoothNormal);
    let _e387 = (*l_3);
    let _e390 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e382, _e383)), vec3(dot(_e386, _e387)), min((_e390 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e394 = facing_1;
    let _e395 = (*scatter_1);
    let _e397 = (*scatter_1);
    wrapLight = clamp(((_e394 + _e395) / (vec3(1f) + _e397)), vec3(0f), vec3(1f));
    let _e404 = wrapLight;
    let _e406 = (*scatter_1);
    let _e410 = (*scatter_1);
    let _e414 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e404, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e406)) * (vec3(2f) + _e410)) / (vec3(2f) + (_e414 * 2f)));
    let _e419 = (*v_7);
    let _e420 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e419, _e420), 0f, 1f)), 5f))));
    let _e428 = (*base_5);
    let _e429 = fresnel;
    let _e432 = wrapDiffuse;
    param_169 = vec3<f32>(0f, 0f, 0f);
    param_170 = 0f;
    let _e434 = (*roughness_7);
    param_171 = _e434;
    let _e435 = (*highlight_2);
    param_172 = _e435;
    let _e436 = (*n_13);
    param_173 = _e436;
    let _e437 = (*v_7);
    param_174 = _e437;
    let _e438 = (*l_3);
    param_175 = _e438;
    let _e439 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174), (&param_175));
    return (((_e428 * (1f - _e429)) * _e432) + _e439);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e357 = (*width_1);
    let _e359 = (*offset);
    let _e361 = (*offset);
    let _e363 = (*width_1);
    let _e364 = (*width_1);
    return ((0.3989423f / _e357) * exp((((-0.5f * _e359) * _e361) / (_e363 * _e364))));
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
    var param_176: f32;
    var param_177: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_178: f32;
    var param_179: f32;
    var edge_3: f32;
    var param_180: f32;
    var param_181: f32;
    var facing_2: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e391 = (*highlight_3);
    (*highlight_3) = (_e391 * 1f);
    let _e393 = (*t_2);
    let _e394 = (*l_4);
    sinL = clamp(dot(_e393, _e394), -1f, 1f);
    let _e397 = (*t_2);
    let _e398 = (*v_8);
    sinV = clamp(dot(_e397, _e398), -1f, 1f);
    let _e401 = sinV;
    let _e403 = sinL;
    cosD = cos((0.5f * abs((asin(_e401) - asin(_e403)))));
    let _e409 = (*l_4);
    let _e410 = sinL;
    let _e411 = (*t_2);
    lAcross = (_e409 - (_e411 * _e410));
    let _e414 = (*v_8);
    let _e415 = sinV;
    let _e416 = (*t_2);
    vAcross = (_e414 - (_e416 * _e415));
    let _e419 = lAcross;
    let _e420 = vAcross;
    let _e422 = lAcross;
    let _e423 = lAcross;
    let _e425 = vAcross;
    let _e426 = vAcross;
    cosPhi = (dot(_e419, _e420) * inverseSqrt(((dot(_e422, _e423) * dot(_e425, _e426)) + 0.000001f)));
    let _e432 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e432)), 0f, 1f));
    let _e437 = (*roughness_8);
    let _e438 = (*roughness_8);
    width_2 = max((_e437 * _e438), 0.03f);
    let _e443 = unnamed.drawFiber[1u];
    scaleLean = _e443;
    let _e444 = sinL;
    let _e445 = sinV;
    sinSum = (_e444 + _e445);
    let _e447 = (*v_8);
    let _e448 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e447, _e448))), 0f, 1f))), 5f);
    let _e456 = (*base_6);
    hairPigment = clamp(_e456, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e458 = (*highlight_3);
    let _e459 = sinSum;
    let _e460 = scaleLean;
    let _e463 = width_2;
    param_176 = _e463;
    param_177 = (_e459 + (2f * _e460));
    let _e464 = strandLobe_u0028_f1_u003b_f1_u003b((&param_176), (&param_177));
    let _e467 = cosHalf;
    let _e469 = grazeWeight;
    light_7 = vec3(((((_e458 * _e464) * 0.25f) * _e467) * (0.0465f + (0.9535f * _e469))));
    let _e474 = cosD;
    let _e476 = cosD;
    bentIndex = ((1.19f / _e474) + (0.36f * _e476));
    let _e479 = cosPhi;
    let _e482 = bentIndex;
    let _e485 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e479)) / _e482)) * _e485);
    let _e487 = cosD;
    let _e488 = h_6;
    let _e489 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e487 * sqrt(clamp((1f - (_e488 * _e489)), 0f, 1f)))), 5f))));
    let _e500 = hairPigment;
    let _e501 = h_6;
    let _e502 = h_6;
    let _e504 = bentIndex;
    let _e505 = bentIndex;
    let _e512 = cosD;
    passOnce = pow(_e500, vec3(((0.5f * sqrt(clamp((1f - ((_e501 * _e502) / (_e504 * _e505))), 0f, 1f))) / _e512)));
    let _e518 = unnamed.drawFiber[0u];
    let _e519 = width_2;
    let _e521 = sinSum;
    let _e522 = scaleLean;
    param_178 = (0.5f * _e519);
    param_179 = (_e521 - _e522);
    let _e524 = strandLobe_u0028_f1_u003b_f1_u003b((&param_178), (&param_179));
    let _e526 = cosPhi;
    let _e531 = passIn;
    let _e533 = passIn;
    let _e535 = passOnce;
    let _e537 = light_7;
    light_7 = (_e537 + (_e535 * ((((_e518 * _e524) * exp(((-3.65f * _e526) - 3.98f))) * _e531) * _e533)));
    let _e539 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e539)), 5f))));
    let _e546 = (*highlight_3);
    let _e547 = width_2;
    let _e549 = sinSum;
    let _e550 = scaleLean;
    param_180 = (2f * _e547);
    param_181 = (_e549 - (4f * _e550));
    let _e553 = strandLobe_u0028_f1_u003b_f1_u003b((&param_180), (&param_181));
    let _e555 = cosPhi;
    let _e560 = edge_3;
    let _e562 = edge_3;
    let _e564 = edge_3;
    let _e567 = hairPigment;
    let _e568 = cosD;
    let _e573 = light_7;
    light_7 = (_e573 + (pow(_e567, vec3((0.8f / _e568))) * (((((_e546 * _e553) * exp(((17f * _e555) - 16.78f))) * _e560) * _e562) * (1f - _e564))));
    let _e575 = vAcross;
    param_182 = _e575;
    let _e576 = (*v_8);
    param_183 = _e576;
    let _e577 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_182), (&param_183));
    facing_2 = _e577;
    let _e578 = facing_2;
    let _e579 = (*l_4);
    wrapLight_1 = clamp(((dot(_e578, _e579) + 1f) * 0.25f), 0f, 1f);
    let _e584 = hairPigment;
    pigmentLuma = max(dot(_e584, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e587 = hairPigment;
    let _e589 = wrapLight_1;
    let _e593 = hairPigment;
    let _e594 = pigmentLuma;
    let _e597 = (*shadow_2);
    let _e602 = light_7;
    light_7 = (_e602 + (((sqrt(_e587) * _e589) / vec3(3.1415927f)) * pow((_e593 / vec3(_e594)), vec3((1f - _e597)))));
    let _e604 = light_7;
    return (max(_e604, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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
    var local_28: vec2<f32>;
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
    var local_29: f32;
    var param_184: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_11: f32;
    var local_30: f32;
    var param_185: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_31: f32;
    var param_186: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_32: f32;
    var param_187: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_33: f32;
    var param_188: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_34: f32;
    var param_189: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_35: f32;
    var param_190: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_36: f32;
    var param_191: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_37: f32;
    var param_192: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_38: f32;
    var param_193: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_39: f32;
    var param_194: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_40: f32;
    var param_195: f32;

    let _e452 = (*i_8);
    let _e455 = unnamed_1.cascadeTexels[_e452];
    texel_4 = _e455;
    let _e458 = unnamed_1.cascadeView[3u];
    count_4 = _e458;
    let _e459 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e459).y);
    let _e465 = unnamed_1.cascadeSettings[1u];
    let _e466 = texel_4;
    let _e467 = size_5;
    let _e470 = size_5;
    radius = max((_e465 / (_e466 * _e467)), (1.5f / _e470));
    let _e473 = (*i_8);
    let _e476 = unnamed_1.cascadeMatrices[_e473];
    m_1 = _e476;
    let _e477 = m_1;
    let _e478 = (*p_6);
    let _e479 = (*n_14);
    let _e480 = texel_4;
    let _e483 = (_e478 + (_e479 * (1.4f * _e480)));
    c_8 = (_e477 * vec4<f32>(_e483.x, _e483.y, _e483.z, 1f));
    let _e489 = m_1;
    let _e490 = (*dpdx_);
    ex = (_e489 * vec4<f32>(_e490.x, _e490.y, _e490.z, 0f)).xyz;
    let _e497 = m_1;
    let _e498 = (*dpdy_);
    ey = (_e497 * vec4<f32>(_e498.x, _e498.y, _e498.z, 0f)).xyz;
    let _e505 = ex;
    ux = (_e505.xy * 0.5f);
    let _e508 = ey;
    uy = (_e508.xy * 0.5f);
    let _e511 = c_8;
    uv_6 = ((_e511.xy * 0.5f) + vec2(0.5f));
    let _e517 = uv_6[1u];
    uv_6[1u] = (1f - _e517);
    let _e521 = ux[1u];
    ux[1u] = -(_e521);
    let _e525 = uy[1u];
    uy[1u] = -(_e525);
    let _e529 = ux[0u];
    let _e531 = uy[1u];
    let _e534 = ux[1u];
    let _e536 = uy[0u];
    det = ((_e529 * _e531) - (_e534 * _e536));
    let _e539 = det;
    if (abs(_e539) > 0.00000000000001f) {
        let _e543 = ex[2u];
        let _e545 = uy[1u];
        let _e548 = ey[2u];
        let _e550 = ux[1u];
        let _e554 = ey[2u];
        let _e556 = ux[0u];
        let _e559 = ex[2u];
        let _e561 = uy[0u];
        let _e565 = det;
        local_28 = (vec2<f32>(((_e543 * _e545) - (_e548 * _e550)), ((_e554 * _e556) - (_e559 * _e561))) / vec2(_e565));
    } else {
        local_28 = vec2<f32>(0f, 0f);
    }
    let _e568 = local_28;
    slope_1 = _e568;
    let _e569 = radius;
    let _e571 = texel_4;
    let _e573 = size_5;
    let _e575 = (*i_8);
    let _e578 = unnamed_1.cascadeDepths[_e575];
    limit_1 = ((((4f * _e569) * _e571) * _e573) / _e578);
    let _e581 = c_8[2u];
    let _e582 = texel_4;
    let _e584 = (*i_8);
    let _e587 = unnamed_1.cascadeDepths[_e584];
    let _e590 = slope_1;
    let _e592 = size_5;
    let _e594 = limit_1;
    z_1 = ((_e581 - ((0.6f * _e582) / _e587)) - min((length(_e590) / _e592), _e594));
    let _e597 = size_5;
    lo_5 = vec2((0.5f / _e597));
    let _e600 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e600);
    v_9 = 0f;
    let _e602 = entersSurface_u0028_();
    lightEnters_1 = _e602;
    let _e603 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e603);
    let _e605 = uv_6;
    let _e606 = offset_1;
    let _e608 = lo_5;
    let _e609 = hi_5;
    q_3 = clamp((_e605 + _e606), _e608, _e609);
    let _e611 = z_1;
    let _e612 = slope_1;
    let _e613 = offset_1;
    let _e615 = limit_1;
    let _e617 = limit_1;
    plane = (_e611 + clamp(dot(_e612, _e613), -(_e615), _e617));
    let _e620 = (*i_8);
    let _e623 = q_3[0u];
    let _e625 = count_4;
    let _e628 = q_3[1u];
    let _e630 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e620) + _e623) / _e625), _e628), 0f);
    d_10 = _e630.x;
    let _e632 = lightEnters_1;
    if _e632 {
        let _e633 = plane;
        let _e634 = d_10;
        let _e636 = (*i_8);
        let _e639 = unnamed_1.cascadeDepths[_e636];
        param_184 = ((_e633 - _e634) * _e639);
        let _e641 = pastOccluder_u0028_f1_u003b((&param_184));
        local_29 = _e641;
    } else {
        let _e642 = plane;
        let _e643 = d_10;
        local_29 = step(_e642, _e643);
    }
    let _e645 = local_29;
    let _e646 = v_9;
    v_9 = (_e646 + _e645);
    let _e648 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e648);
    let _e650 = uv_6;
    let _e651 = offset_2;
    let _e653 = lo_5;
    let _e654 = hi_5;
    q_4 = clamp((_e650 + _e651), _e653, _e654);
    let _e656 = z_1;
    let _e657 = slope_1;
    let _e658 = offset_2;
    let _e660 = limit_1;
    let _e662 = limit_1;
    plane_1 = (_e656 + clamp(dot(_e657, _e658), -(_e660), _e662));
    let _e665 = (*i_8);
    let _e668 = q_4[0u];
    let _e670 = count_4;
    let _e673 = q_4[1u];
    let _e675 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e665) + _e668) / _e670), _e673), 0f);
    d_11 = _e675.x;
    let _e677 = lightEnters_1;
    if _e677 {
        let _e678 = plane_1;
        let _e679 = d_11;
        let _e681 = (*i_8);
        let _e684 = unnamed_1.cascadeDepths[_e681];
        param_185 = ((_e678 - _e679) * _e684);
        let _e686 = pastOccluder_u0028_f1_u003b((&param_185));
        local_30 = _e686;
    } else {
        let _e687 = plane_1;
        let _e688 = d_11;
        local_30 = step(_e687, _e688);
    }
    let _e690 = local_30;
    let _e691 = v_9;
    v_9 = (_e691 + _e690);
    let _e693 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e693);
    let _e695 = uv_6;
    let _e696 = offset_3;
    let _e698 = lo_5;
    let _e699 = hi_5;
    q_5 = clamp((_e695 + _e696), _e698, _e699);
    let _e701 = z_1;
    let _e702 = slope_1;
    let _e703 = offset_3;
    let _e705 = limit_1;
    let _e707 = limit_1;
    plane_2 = (_e701 + clamp(dot(_e702, _e703), -(_e705), _e707));
    let _e710 = (*i_8);
    let _e713 = q_5[0u];
    let _e715 = count_4;
    let _e718 = q_5[1u];
    let _e720 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e710) + _e713) / _e715), _e718), 0f);
    d_12 = _e720.x;
    let _e722 = lightEnters_1;
    if _e722 {
        let _e723 = plane_2;
        let _e724 = d_12;
        let _e726 = (*i_8);
        let _e729 = unnamed_1.cascadeDepths[_e726];
        param_186 = ((_e723 - _e724) * _e729);
        let _e731 = pastOccluder_u0028_f1_u003b((&param_186));
        local_31 = _e731;
    } else {
        let _e732 = plane_2;
        let _e733 = d_12;
        local_31 = step(_e732, _e733);
    }
    let _e735 = local_31;
    let _e736 = v_9;
    v_9 = (_e736 + _e735);
    let _e738 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e738);
    let _e740 = uv_6;
    let _e741 = offset_4;
    let _e743 = lo_5;
    let _e744 = hi_5;
    q_6 = clamp((_e740 + _e741), _e743, _e744);
    let _e746 = z_1;
    let _e747 = slope_1;
    let _e748 = offset_4;
    let _e750 = limit_1;
    let _e752 = limit_1;
    plane_3 = (_e746 + clamp(dot(_e747, _e748), -(_e750), _e752));
    let _e755 = (*i_8);
    let _e758 = q_6[0u];
    let _e760 = count_4;
    let _e763 = q_6[1u];
    let _e765 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e755) + _e758) / _e760), _e763), 0f);
    d_13 = _e765.x;
    let _e767 = lightEnters_1;
    if _e767 {
        let _e768 = plane_3;
        let _e769 = d_13;
        let _e771 = (*i_8);
        let _e774 = unnamed_1.cascadeDepths[_e771];
        param_187 = ((_e768 - _e769) * _e774);
        let _e776 = pastOccluder_u0028_f1_u003b((&param_187));
        local_32 = _e776;
    } else {
        let _e777 = plane_3;
        let _e778 = d_13;
        local_32 = step(_e777, _e778);
    }
    let _e780 = local_32;
    let _e781 = v_9;
    v_9 = (_e781 + _e780);
    let _e783 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e783);
    let _e785 = uv_6;
    let _e786 = offset_5;
    let _e788 = lo_5;
    let _e789 = hi_5;
    q_7 = clamp((_e785 + _e786), _e788, _e789);
    let _e791 = z_1;
    let _e792 = slope_1;
    let _e793 = offset_5;
    let _e795 = limit_1;
    let _e797 = limit_1;
    plane_4 = (_e791 + clamp(dot(_e792, _e793), -(_e795), _e797));
    let _e800 = (*i_8);
    let _e803 = q_7[0u];
    let _e805 = count_4;
    let _e808 = q_7[1u];
    let _e810 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e800) + _e803) / _e805), _e808), 0f);
    d_14 = _e810.x;
    let _e812 = lightEnters_1;
    if _e812 {
        let _e813 = plane_4;
        let _e814 = d_14;
        let _e816 = (*i_8);
        let _e819 = unnamed_1.cascadeDepths[_e816];
        param_188 = ((_e813 - _e814) * _e819);
        let _e821 = pastOccluder_u0028_f1_u003b((&param_188));
        local_33 = _e821;
    } else {
        let _e822 = plane_4;
        let _e823 = d_14;
        local_33 = step(_e822, _e823);
    }
    let _e825 = local_33;
    let _e826 = v_9;
    v_9 = (_e826 + _e825);
    let _e828 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e828);
    let _e830 = uv_6;
    let _e831 = offset_6;
    let _e833 = lo_5;
    let _e834 = hi_5;
    q_8 = clamp((_e830 + _e831), _e833, _e834);
    let _e836 = z_1;
    let _e837 = slope_1;
    let _e838 = offset_6;
    let _e840 = limit_1;
    let _e842 = limit_1;
    plane_5 = (_e836 + clamp(dot(_e837, _e838), -(_e840), _e842));
    let _e845 = (*i_8);
    let _e848 = q_8[0u];
    let _e850 = count_4;
    let _e853 = q_8[1u];
    let _e855 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e845) + _e848) / _e850), _e853), 0f);
    d_15 = _e855.x;
    let _e857 = lightEnters_1;
    if _e857 {
        let _e858 = plane_5;
        let _e859 = d_15;
        let _e861 = (*i_8);
        let _e864 = unnamed_1.cascadeDepths[_e861];
        param_189 = ((_e858 - _e859) * _e864);
        let _e866 = pastOccluder_u0028_f1_u003b((&param_189));
        local_34 = _e866;
    } else {
        let _e867 = plane_5;
        let _e868 = d_15;
        local_34 = step(_e867, _e868);
    }
    let _e870 = local_34;
    let _e871 = v_9;
    v_9 = (_e871 + _e870);
    let _e873 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e873);
    let _e875 = uv_6;
    let _e876 = offset_7;
    let _e878 = lo_5;
    let _e879 = hi_5;
    q_9 = clamp((_e875 + _e876), _e878, _e879);
    let _e881 = z_1;
    let _e882 = slope_1;
    let _e883 = offset_7;
    let _e885 = limit_1;
    let _e887 = limit_1;
    plane_6 = (_e881 + clamp(dot(_e882, _e883), -(_e885), _e887));
    let _e890 = (*i_8);
    let _e893 = q_9[0u];
    let _e895 = count_4;
    let _e898 = q_9[1u];
    let _e900 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e890) + _e893) / _e895), _e898), 0f);
    d_16 = _e900.x;
    let _e902 = lightEnters_1;
    if _e902 {
        let _e903 = plane_6;
        let _e904 = d_16;
        let _e906 = (*i_8);
        let _e909 = unnamed_1.cascadeDepths[_e906];
        param_190 = ((_e903 - _e904) * _e909);
        let _e911 = pastOccluder_u0028_f1_u003b((&param_190));
        local_35 = _e911;
    } else {
        let _e912 = plane_6;
        let _e913 = d_16;
        local_35 = step(_e912, _e913);
    }
    let _e915 = local_35;
    let _e916 = v_9;
    v_9 = (_e916 + _e915);
    let _e918 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e918);
    let _e920 = uv_6;
    let _e921 = offset_8;
    let _e923 = lo_5;
    let _e924 = hi_5;
    q_10 = clamp((_e920 + _e921), _e923, _e924);
    let _e926 = z_1;
    let _e927 = slope_1;
    let _e928 = offset_8;
    let _e930 = limit_1;
    let _e932 = limit_1;
    plane_7 = (_e926 + clamp(dot(_e927, _e928), -(_e930), _e932));
    let _e935 = (*i_8);
    let _e938 = q_10[0u];
    let _e940 = count_4;
    let _e943 = q_10[1u];
    let _e945 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e935) + _e938) / _e940), _e943), 0f);
    d_17 = _e945.x;
    let _e947 = lightEnters_1;
    if _e947 {
        let _e948 = plane_7;
        let _e949 = d_17;
        let _e951 = (*i_8);
        let _e954 = unnamed_1.cascadeDepths[_e951];
        param_191 = ((_e948 - _e949) * _e954);
        let _e956 = pastOccluder_u0028_f1_u003b((&param_191));
        local_36 = _e956;
    } else {
        let _e957 = plane_7;
        let _e958 = d_17;
        local_36 = step(_e957, _e958);
    }
    let _e960 = local_36;
    let _e961 = v_9;
    v_9 = (_e961 + _e960);
    let _e963 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e963);
    let _e965 = uv_6;
    let _e966 = offset_9;
    let _e968 = lo_5;
    let _e969 = hi_5;
    q_11 = clamp((_e965 + _e966), _e968, _e969);
    let _e971 = z_1;
    let _e972 = slope_1;
    let _e973 = offset_9;
    let _e975 = limit_1;
    let _e977 = limit_1;
    plane_8 = (_e971 + clamp(dot(_e972, _e973), -(_e975), _e977));
    let _e980 = (*i_8);
    let _e983 = q_11[0u];
    let _e985 = count_4;
    let _e988 = q_11[1u];
    let _e990 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e980) + _e983) / _e985), _e988), 0f);
    d_18 = _e990.x;
    let _e992 = lightEnters_1;
    if _e992 {
        let _e993 = plane_8;
        let _e994 = d_18;
        let _e996 = (*i_8);
        let _e999 = unnamed_1.cascadeDepths[_e996];
        param_192 = ((_e993 - _e994) * _e999);
        let _e1001 = pastOccluder_u0028_f1_u003b((&param_192));
        local_37 = _e1001;
    } else {
        let _e1002 = plane_8;
        let _e1003 = d_18;
        local_37 = step(_e1002, _e1003);
    }
    let _e1005 = local_37;
    let _e1006 = v_9;
    v_9 = (_e1006 + _e1005);
    let _e1008 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1008);
    let _e1010 = uv_6;
    let _e1011 = offset_10;
    let _e1013 = lo_5;
    let _e1014 = hi_5;
    q_12 = clamp((_e1010 + _e1011), _e1013, _e1014);
    let _e1016 = z_1;
    let _e1017 = slope_1;
    let _e1018 = offset_10;
    let _e1020 = limit_1;
    let _e1022 = limit_1;
    plane_9 = (_e1016 + clamp(dot(_e1017, _e1018), -(_e1020), _e1022));
    let _e1025 = (*i_8);
    let _e1028 = q_12[0u];
    let _e1030 = count_4;
    let _e1033 = q_12[1u];
    let _e1035 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1025) + _e1028) / _e1030), _e1033), 0f);
    d_19 = _e1035.x;
    let _e1037 = lightEnters_1;
    if _e1037 {
        let _e1038 = plane_9;
        let _e1039 = d_19;
        let _e1041 = (*i_8);
        let _e1044 = unnamed_1.cascadeDepths[_e1041];
        param_193 = ((_e1038 - _e1039) * _e1044);
        let _e1046 = pastOccluder_u0028_f1_u003b((&param_193));
        local_38 = _e1046;
    } else {
        let _e1047 = plane_9;
        let _e1048 = d_19;
        local_38 = step(_e1047, _e1048);
    }
    let _e1050 = local_38;
    let _e1051 = v_9;
    v_9 = (_e1051 + _e1050);
    let _e1053 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1053);
    let _e1055 = uv_6;
    let _e1056 = offset_11;
    let _e1058 = lo_5;
    let _e1059 = hi_5;
    q_13 = clamp((_e1055 + _e1056), _e1058, _e1059);
    let _e1061 = z_1;
    let _e1062 = slope_1;
    let _e1063 = offset_11;
    let _e1065 = limit_1;
    let _e1067 = limit_1;
    plane_10 = (_e1061 + clamp(dot(_e1062, _e1063), -(_e1065), _e1067));
    let _e1070 = (*i_8);
    let _e1073 = q_13[0u];
    let _e1075 = count_4;
    let _e1078 = q_13[1u];
    let _e1080 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1070) + _e1073) / _e1075), _e1078), 0f);
    d_20 = _e1080.x;
    let _e1082 = lightEnters_1;
    if _e1082 {
        let _e1083 = plane_10;
        let _e1084 = d_20;
        let _e1086 = (*i_8);
        let _e1089 = unnamed_1.cascadeDepths[_e1086];
        param_194 = ((_e1083 - _e1084) * _e1089);
        let _e1091 = pastOccluder_u0028_f1_u003b((&param_194));
        local_39 = _e1091;
    } else {
        let _e1092 = plane_10;
        let _e1093 = d_20;
        local_39 = step(_e1092, _e1093);
    }
    let _e1095 = local_39;
    let _e1096 = v_9;
    v_9 = (_e1096 + _e1095);
    let _e1098 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1098);
    let _e1100 = uv_6;
    let _e1101 = offset_12;
    let _e1103 = lo_5;
    let _e1104 = hi_5;
    q_14 = clamp((_e1100 + _e1101), _e1103, _e1104);
    let _e1106 = z_1;
    let _e1107 = slope_1;
    let _e1108 = offset_12;
    let _e1110 = limit_1;
    let _e1112 = limit_1;
    plane_11 = (_e1106 + clamp(dot(_e1107, _e1108), -(_e1110), _e1112));
    let _e1115 = (*i_8);
    let _e1118 = q_14[0u];
    let _e1120 = count_4;
    let _e1123 = q_14[1u];
    let _e1125 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1115) + _e1118) / _e1120), _e1123), 0f);
    d_21 = _e1125.x;
    let _e1127 = lightEnters_1;
    if _e1127 {
        let _e1128 = plane_11;
        let _e1129 = d_21;
        let _e1131 = (*i_8);
        let _e1134 = unnamed_1.cascadeDepths[_e1131];
        param_195 = ((_e1128 - _e1129) * _e1134);
        let _e1136 = pastOccluder_u0028_f1_u003b((&param_195));
        local_40 = _e1136;
    } else {
        let _e1137 = plane_11;
        let _e1138 = d_21;
        local_40 = step(_e1137, _e1138);
    }
    let _e1140 = local_40;
    let _e1141 = v_9;
    v_9 = (_e1141 + _e1140);
    let _e1143 = v_9;
    return (_e1143 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_10: f32;
    var param_196: i32;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_41: f32;
    var local_42: f32;
    var param_201: i32;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;

    let _e379 = (*p_7);
    let _e381 = unnamed.camera;
    let _e385 = unnamed_1.cascadeView;
    depth = dot((_e379 - _e381.xyz), _e385.xyz);
    let _e390 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e390);
    let _e394 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e394;
    i_9 = 0i;
    loop {
        let _e395 = i_9;
        if (_e395 < 4i) {
            let _e397 = i_9;
            let _e398 = count_5;
            if (_e397 >= _e398) {
                break;
            }
            let _e400 = i_9;
            let _e403 = unnamed_1.cascadeSplits[_e400];
            split = _e403;
            let _e404 = depth;
            let _e405 = split;
            if (_e404 <= _e405) {
                let _e407 = i_9;
                param_196 = _e407;
                let _e408 = (*p_7);
                param_197 = _e408;
                let _e409 = (*n_15);
                param_198 = _e409;
                let _e410 = (*dpdx_1);
                param_199 = _e410;
                let _e411 = (*dpdy_1);
                param_200 = _e411;
                let _e412 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_196), (&param_197), (&param_198), (&param_199), (&param_200));
                v_10 = _e412;
                let _e413 = split;
                let _e414 = previous_1;
                let _e418 = unnamed_1.cascadeSettings[0u];
                band = ((_e413 - _e414) * _e418);
                let _e420 = band;
                if (_e420 > 0f) {
                    let _e422 = split;
                    let _e423 = band;
                    let _e425 = split;
                    let _e426 = depth;
                    local_41 = smoothstep((_e422 - _e423), _e425, _e426);
                } else {
                    local_41 = 0f;
                }
                let _e428 = local_41;
                f_7 = _e428;
                let _e429 = f_7;
                if (_e429 > 0f) {
                    let _e431 = v_10;
                    let _e432 = i_9;
                    let _e434 = count_5;
                    if ((_e432 + 1i) < _e434) {
                        let _e436 = i_9;
                        param_201 = (_e436 + 1i);
                        let _e438 = (*p_7);
                        param_202 = _e438;
                        let _e439 = (*n_15);
                        param_203 = _e439;
                        let _e440 = (*dpdx_1);
                        param_204 = _e440;
                        let _e441 = (*dpdy_1);
                        param_205 = _e441;
                        let _e442 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_201), (&param_202), (&param_203), (&param_204), (&param_205));
                        local_42 = _e442;
                    } else {
                        local_42 = 1f;
                    }
                    let _e443 = local_42;
                    let _e444 = f_7;
                    v_10 = mix(_e431, _e443, _e444);
                }
                let _e446 = v_10;
                return _e446;
            }
            let _e447 = split;
            previous_1 = _e447;
            continue;
        } else {
            break;
        }
        continuing {
            let _e448 = i_9;
            i_9 = (_e448 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_43: f32;
    var param_206: f32;

    let _e361 = (*uv_7);
    let _e362 = textureSample(shadowMapTexture, shadowMapSampler, _e361);
    d_22 = _e362.x;
    let _e364 = entersSurface_u0028_();
    if _e364 {
        let _e365 = (*z_2);
        let _e366 = d_22;
        let _e368 = (*range_1);
        param_206 = ((_e365 - _e366) * _e368);
        let _e370 = pastOccluder_u0028_f1_u003b((&param_206));
        local_43 = _e370;
    } else {
        let _e371 = (*z_2);
        let _e372 = d_22;
        local_43 = step(_e371, _e372);
    }
    let _e374 = local_43;
    return _e374;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_23: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_11: f32;
    var param_207: f32;
    var param_208: vec2<f32>;
    var param_209: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_210: f32;
    var param_211: vec2<f32>;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec2<f32>;
    var param_215: f32;
    var param_216: f32;
    var param_217: vec2<f32>;
    var param_218: f32;
    var param_219: f32;
    var param_220: vec2<f32>;
    var param_221: f32;
    var phi_571_: bool;
    var phi_578_: bool;

    let _e379 = (*p_8);
    let _e381 = (*p_8);
    edge_4 = min(_e379.xy, (vec2(1f) - _e381.xy));
    let _e387 = edge_4[0u];
    let _e389 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e387, _e389));
    let _e392 = fade_1;
    let _e393 = (_e392 == 0f);
    phi_571_ = _e393;
    if !(_e393) {
        let _e396 = (*p_8)[2u];
        phi_571_ = (_e396 < 0f);
    }
    let _e399 = phi_571_;
    phi_578_ = _e399;
    if !(_e399) {
        let _e402 = (*p_8)[2u];
        phi_578_ = (_e402 > 1f);
    }
    let _e405 = phi_578_;
    if _e405 {
        return 1f;
    }
    let _e406 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e406)));
    let _e412 = (*p_8)[2u];
    z_3 = (_e412 - 0.00024f);
    range_2 = 0f;
    let _e417 = unnamed.drawLightProjection[0][2u];
    let _e421 = unnamed.drawLightProjection[1][2u];
    let _e425 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e417, _e421, _e425)), 0.000001f));
    let _e430 = z_3;
    param_207 = _e430;
    let _e431 = (*p_8);
    param_208 = _e431.xy;
    let _e433 = range_2;
    param_209 = _e433;
    let _e434 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_207), (&param_208), (&param_209));
    v_11 = _e434;
    let _e435 = d_23;
    a_5 = (_e435 * vec2<f32>(0.53f, 1.23f));
    let _e437 = d_23;
    b_4 = (_e437 * vec2<f32>(1.23f, -0.53f));
    let _e439 = (*p_8);
    let _e441 = a_5;
    let _e443 = z_3;
    param_210 = _e443;
    param_211 = (_e439.xy + _e441);
    let _e444 = range_2;
    param_212 = _e444;
    let _e445 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
    let _e446 = (*p_8);
    let _e448 = a_5;
    let _e450 = z_3;
    param_213 = _e450;
    param_214 = (_e446.xy - _e448);
    let _e451 = range_2;
    param_215 = _e451;
    let _e452 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_213), (&param_214), (&param_215));
    let _e454 = v_11;
    v_11 = (_e454 + (_e445 + _e452));
    let _e456 = (*p_8);
    let _e458 = b_4;
    let _e460 = z_3;
    param_216 = _e460;
    param_217 = (_e456.xy + _e458);
    let _e461 = range_2;
    param_218 = _e461;
    let _e462 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    let _e463 = (*p_8);
    let _e465 = b_4;
    let _e467 = z_3;
    param_219 = _e467;
    param_220 = (_e463.xy - _e465);
    let _e468 = range_2;
    param_221 = _e468;
    let _e469 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    let _e471 = v_11;
    v_11 = (_e471 + (_e462 + _e469));
    let _e473 = v_11;
    let _e475 = fade_1;
    return mix(1f, (_e473 * 0.2f), _e475);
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
    var local_44: f32;
    var local_45: f32;
    var param_222: vec4<f32>;
    var param_223: vec4<f32>;
    var param_224: f32;
    var phi_2443_: bool;
    var phi_2482_: bool;
    var phi_2493_: bool;

    phi_2443_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e377 = unnamed_1.smokeMap[3i][2u];
        phi_2443_ = (_e377 < 0.5f);
    }
    let _e380 = phi_2443_;
    if _e380 {
        return 1f;
    }
    let _e383 = unnamed_1.smokeMap[2i];
    let _e384 = (*p_9);
    at_10 = dot(_e383, vec4<f32>(_e384.x, _e384.y, _e384.z, 1f));
    let _e392 = unnamed_1.smokeMap[0i];
    let _e393 = (*p_9);
    let _e401 = unnamed_1.smokeMap[1i];
    let _e402 = (*p_9);
    uv_8 = vec2<f32>(dot(_e392, vec4<f32>(_e393.x, _e393.y, _e393.z, 1f)), dot(_e401, vec4<f32>(_e402.x, _e402.y, _e402.z, 1f)));
    let _e409 = at_10;
    let _e410 = (_e409 <= 0f);
    phi_2482_ = _e410;
    if !(_e410) {
        let _e412 = uv_8;
        phi_2482_ = any((_e412 < vec2<f32>(0f, 0f)));
    }
    let _e416 = phi_2482_;
    phi_2493_ = _e416;
    if !(_e416) {
        let _e418 = uv_8;
        let _e422 = unnamed_1.smokeMap[3i][1u];
        phi_2493_ = any((_e418 >= vec2((_e422 - 1f))));
    }
    let _e428 = phi_2493_;
    if _e428 {
        return 1f;
    }
    let _e429 = uv_8;
    a_6 = vec2<i32>(_e429);
    side_3 = vec2<i32>(2i, 1i);
    let _e434 = unnamed_1.smokeMap[3i][0u];
    let _e437 = a_6;
    let _e438 = side_3;
    corner_1 = (vec2<i32>(i32(_e434), 0i) + (_e437 * _e438));
    let _e441 = uv_8;
    let _e442 = a_6;
    f_8 = (_e441 - vec2<f32>(_e442));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e445 = n_16;
        if (_e445 < 4i) {
            let _e447 = n_16;
            let _e449 = n_16;
            smokeStep_1 = vec2<i32>((_e447 & 1i), (_e449 >> u32(1i)));
            let _e453 = corner_1;
            let _e454 = smokeStep_1;
            let _e455 = side_3;
            texel_5 = (_e453 + (_e454 * _e455));
            let _e459 = smokeStep_1[0u];
            if (_e459 == 1i) {
                let _e462 = f_8[0u];
                local_44 = _e462;
            } else {
                let _e464 = f_8[0u];
                local_44 = (1f - _e464);
            }
            let _e466 = local_44;
            let _e468 = smokeStep_1[1u];
            if (_e468 == 1i) {
                let _e471 = f_8[1u];
                local_45 = _e471;
            } else {
                let _e473 = f_8[1u];
                local_45 = (1f - _e473);
            }
            let _e475 = local_45;
            share_2 = (_e466 * _e475);
            let _e477 = share_2;
            let _e478 = texel_5;
            let _e479 = textureLoad(localLightDataTexture, _e478, 0i);
            let _e481 = smokeNear_2;
            smokeNear_2 = (_e481 + (_e479 * _e477));
            let _e483 = share_2;
            let _e484 = texel_5;
            let _e486 = textureLoad(localLightDataTexture, (_e484 + vec2<i32>(1i, 0i)), 0i);
            let _e488 = smokeFar_2;
            smokeFar_2 = (_e488 + (_e486 * _e483));
            continue;
        } else {
            break;
        }
        continuing {
            let _e490 = n_16;
            n_16 = (_e490 + 1i);
        }
    }
    let _e492 = smokeNear_2;
    param_222 = _e492;
    let _e493 = smokeFar_2;
    param_223 = _e493;
    let _e494 = at_10;
    param_224 = _e494;
    let _e495 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
    return _e495;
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
    var local_46: f32;
    var phi_2179_: bool;
    var phi_2186_: bool;
    var phi_2193_: bool;

    phi_2179_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e371 = (*layer_4)[1u];
        phi_2179_ = (_e371 <= 0f);
    }
    let _e374 = phi_2179_;
    phi_2186_ = _e374;
    if !(_e374) {
        let _e377 = (*map)[3u];
        phi_2186_ = (_e377 <= 0f);
    }
    let _e380 = phi_2186_;
    phi_2193_ = _e380;
    if !(_e380) {
        let _e383 = (*l_5)[1u];
        phi_2193_ = (_e383 <= 0.01f);
    }
    let _e386 = phi_2193_;
    if _e386 {
        return 1f;
    }
    let _e388 = (*p_10)[1u];
    let _e390 = (*layer_4)[0u];
    let _e393 = (*layer_4)[1u];
    h_7 = max(((_e388 - _e390) / _e393), 0f);
    let _e396 = h_7;
    if (_e396 >= 1f) {
        return 1f;
    }
    let _e398 = (*p_10);
    let _e400 = (*l_5);
    let _e403 = (*layer_4)[0u];
    let _e405 = (*p_10)[1u];
    let _e408 = (*l_5)[1u];
    let _e412 = (*layer_4);
    let _e416 = (*map)[0u];
    at_11 = ((((_e398.xz + (_e400.xz * ((_e403 - _e405) / _e408))) - _e412.zw) * _e416) - vec2(0.5f));
    let _e420 = at_11;
    side_4 = abs(((_e420 / vec2(127.5f)) - vec2(1f)));
    let _e427 = side_4[0u];
    let _e429 = side_4[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e427, _e429)));
    let _e434 = (*map)[2u];
    light_8 = _e434;
    let _e435 = inside_5;
    if (_e435 > 0f) {
        let _e437 = at_11;
        let _e440 = (*map)[1u];
        texel_6 = (vec2<i32>(_e437) + vec2<i32>(i32(_e440), 0i));
        let _e444 = at_11;
        f_9 = fract(_e444);
        let _e446 = texel_6;
        let _e447 = textureLoad(localLightDataTexture, _e446, 0i);
        let _e448 = texel_6;
        let _e450 = textureLoad(localLightDataTexture, (_e448 + vec2<i32>(1i, 0i)), 0i);
        let _e452 = f_9[0u];
        let _e455 = texel_6;
        let _e457 = textureLoad(localLightDataTexture, (_e455 + vec2<i32>(0i, 1i)), 0i);
        let _e458 = texel_6;
        let _e460 = textureLoad(localLightDataTexture, (_e458 + vec2<i32>(1i, 1i)), 0i);
        let _e462 = f_9[0u];
        let _e466 = f_9[1u];
        depth_1 = mix(mix(_e447, _e450, vec4(_e452)), mix(_e457, _e460, vec4(_e462)), vec4(_e466));
        let _e469 = h_7;
        part_1 = i32((4f * _e469));
        let _e472 = light_8;
        let _e473 = part_1;
        let _e475 = depth_1[_e473];
        let _e476 = part_1;
        if (_e476 < 3i) {
            let _e478 = part_1;
            let _e481 = depth_1[(_e478 + 1i)];
            local_46 = _e481;
        } else {
            local_46 = 0f;
        }
        let _e482 = local_46;
        let _e483 = h_7;
        let _e489 = inside_5;
        light_8 = mix(_e472, exp(-(mix(_e475, _e482, fract((4f * _e483))))), _e489);
    }
    let _e491 = light_8;
    let _e493 = (*map)[3u];
    return mix(1f, _e491, _e493);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var clouds: f32;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec4<f32>;
    var param_230: vec4<f32>;
    var param_231: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var b_5: vec3<f32>;
    var local_47: vec3<f32>;
    var lightEnters_2: bool;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var mapped: f32;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var local_48: f32;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec2<f32>;
    var phi_2875_: bool;

    let _e401 = unnamed.sun;
    param_225 = _e401.xyz;
    param_226 = vec3<f32>(0f, 0f, 0f);
    let _e403 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
    l_6 = _e403;
    let _e404 = world;
    param_227 = _e404;
    let _e405 = l_6;
    param_228 = _e405;
    let _e407 = unnamed_1.cloudLayer;
    param_229 = _e407;
    let _e409 = unnamed_1.cloudMap;
    param_230 = _e409;
    let _e410 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_227), (&param_228), (&param_229), (&param_230));
    clouds = _e410;
    let _e411 = world;
    let _e412 = smokeBall;
    let _e416 = smokeBall[3u];
    let _e417 = l_6;
    param_231 = ((_e411 + _e412.xyz) + (_e417 * _e416));
    let _e420 = smokeSun_u0028_vf3_u003b((&param_231));
    let _e421 = clouds;
    clouds = (_e421 * _e420);
    phi_2875_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e426 = unnamed_1.cascadeView[3u];
        phi_2875_ = (_e426 < 0.5f);
    }
    let _e429 = phi_2875_;
    if _e429 {
        let _e431 = unnamed.drawLightProjection;
        let _e432 = world;
        let _e433 = surfaceNormal;
        let _e435 = (_e432 + (_e433 * 0.022f));
        shadowCoord = (_e431 * vec4<f32>(_e435.x, _e435.y, _e435.z, 1f)).xyz;
        let _e442 = shadowCoord;
        let _e446 = ((_e442.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e446.x;
        shadowCoord[1u] = _e446.y;
        let _e451 = entersSurface_u0028_();
        if _e451 {
            let _e453 = unnamed.drawLightProjection;
            let _e454 = world;
            let _e455 = shadowOffset;
            let _e456 = (_e454 + _e455);
            param_232 = (((_e453 * vec4<f32>(_e456.x, _e456.y, _e456.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e465 = visibility_u0028_vf3_u003b((&param_232));
            let _e466 = clouds;
            return (_e465 * _e466);
        }
        let _e468 = (*through);
        if (_e468 > 0f) {
            let _e470 = shadowCoord;
            let _e472 = unnamed.drawLightProjection;
            let _e473 = l_6;
            let _e474 = (*through);
            let _e475 = (_e473 * _e474);
            param_233 = (_e470 + ((_e472 * vec4<f32>(_e475.x, _e475.y, _e475.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e484 = visibility_u0028_vf3_u003b((&param_233));
            let _e485 = clouds;
            return (_e484 * _e485);
        }
        let _e487 = shadowCoord;
        param_234 = _e487;
        let _e488 = visibility_u0028_vf3_u003b((&param_234));
        let _e489 = clouds;
        return (_e488 * _e489);
    }
    let _e491 = (*n_17);
    let _e492 = l_6;
    if (dot(_e491, _e492) < 0f) {
        let _e495 = (*n_17);
        local_47 = -(_e495);
    } else {
        let _e497 = (*n_17);
        local_47 = _e497;
    }
    let _e498 = local_47;
    b_5 = _e498;
    let _e499 = entersSurface_u0028_();
    lightEnters_2 = _e499;
    let _e500 = lightEnters_2;
    if _e500 {
        let _e501 = world;
        let _e502 = shadowOffset;
        param_235 = (_e501 + _e502);
        let _e504 = l_6;
        param_236 = _e504;
        let _e505 = (*dpdx_2);
        param_237 = _e505;
        let _e506 = (*dpdy_2);
        param_238 = _e506;
        let _e507 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_235), (&param_236), (&param_237), (&param_238));
        let _e508 = clouds;
        return (_e507 * _e508);
    }
    let _e510 = (*through);
    if (_e510 > 0f) {
        let _e512 = world;
        let _e513 = l_6;
        let _e514 = (*through);
        param_239 = (_e512 + (_e513 * _e514));
        let _e517 = b_5;
        param_240 = _e517;
        let _e518 = (*dpdx_2);
        param_241 = _e518;
        let _e519 = (*dpdy_2);
        param_242 = _e519;
        let _e520 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_239), (&param_240), (&param_241), (&param_242));
        let _e521 = clouds;
        return (_e520 * _e521);
    }
    let _e523 = world;
    param_243 = _e523;
    let _e524 = b_5;
    param_244 = _e524;
    let _e525 = (*dpdx_2);
    param_245 = _e525;
    let _e526 = (*dpdy_2);
    param_246 = _e526;
    let _e527 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_243), (&param_244), (&param_245), (&param_246));
    let _e528 = clouds;
    return (_e527 * _e528);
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
    var local_49: vec2<f32>;

    let _e377 = unnamed_1.snowTracks[0i][3u];
    side_5 = _e377;
    let _e378 = (*p_11);
    let _e383 = unnamed_1.snowTracks[0i][2u];
    at_12 = (_e378.xz / vec2(_e383));
    let _e386 = at_12;
    let _e389 = unnamed_1.snowTracks[0i];
    inside_6 = (_e386 - _e389.xy);
    let _e392 = inside_6;
    let _e393 = side_5;
    let _e394 = inside_6;
    border = min(_e392, (vec2(_e393) - _e394));
    let _e399 = border[0u];
    let _e401 = border[1u];
    if (min(_e399, _e401) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e404 = at_12;
    center_1 = floor(_e404);
    let _e406 = at_12;
    let _e407 = center_1;
    f_10 = (_e406 - _e407);
    let _e410 = f_10[0u];
    let _e414 = f_10[0u];
    let _e418 = f_10[0u];
    let _e421 = f_10[0u];
    let _e423 = f_10[0u];
    let _e427 = f_10[0u];
    let _e430 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e410)) * (1f - _e414)), ((0.5f + _e418) - (_e421 * _e423)), ((0.5f * _e427) * _e430));
    let _e434 = f_10[1u];
    let _e438 = f_10[1u];
    let _e442 = f_10[1u];
    let _e445 = f_10[1u];
    let _e447 = f_10[1u];
    let _e451 = f_10[1u];
    let _e454 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e434)) * (1f - _e438)), ((0.5f + _e442) - (_e445 * _e447)), ((0.5f * _e451) * _e454));
    let _e458 = f_10[0u];
    let _e461 = f_10[0u];
    let _e465 = f_10[0u];
    dx = vec3<f32>((_e458 - 1f), (1f - (2f * _e461)), _e465);
    let _e468 = f_10[1u];
    let _e471 = f_10[1u];
    let _e475 = f_10[1u];
    dz = vec3<f32>((_e468 - 1f), (1f - (2f * _e471)), _e475);
    let _e477 = center_1;
    first_3 = (vec2<i32>(_e477) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e481 = z_4;
        if (_e481 < 3i) {
            x_3 = 0i;
            loop {
                let _e483 = x_3;
                if (_e483 < 3i) {
                    let _e485 = first_3;
                    let _e486 = x_3;
                    let _e487 = z_4;
                    let _e490 = side_5;
                    texel_7 = ((_e485 + vec2<i32>(_e486, _e487)) & vec2((i32(_e490) - 1i)));
                    let _e498 = unnamed_1.snowTracks[1i][1u];
                    let _e501 = texel_7[0u];
                    let _e506 = texel_7[1u];
                    let _e508 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e498) + (_e501 >> u32(1i))), _e506), 0i);
                    pair = _e508;
                    let _e510 = texel_7[0u];
                    if ((_e510 & 1i) == 0i) {
                        let _e513 = pair;
                        local_49 = _e513.xy;
                    } else {
                        let _e515 = pair;
                        local_49 = _e515.zw;
                    }
                    let _e517 = local_49;
                    level_2 = _e517;
                    let _e519 = level_2[1u];
                    let _e521 = (*p_11)[1u];
                    if (abs((_e519 - _e521)) > 0.6f) {
                        continue;
                    }
                    let _e526 = level_2[0u];
                    let _e530 = unnamed_1.snowTracks[1i][0u];
                    let _e533 = x_3;
                    let _e535 = dx[_e533];
                    let _e536 = z_4;
                    let _e538 = wz[_e536];
                    let _e540 = x_3;
                    let _e542 = wx[_e540];
                    let _e543 = z_4;
                    let _e545 = dz[_e543];
                    let _e547 = x_3;
                    let _e549 = wx[_e547];
                    let _e550 = z_4;
                    let _e552 = wz[_e550];
                    let _e556 = track;
                    track = (_e556 + (vec3<f32>((_e535 * _e538), (_e542 * _e545), (_e549 * _e552)) * max((_e526 - _e530), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e558 = x_3;
                    x_3 = (_e558 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e560 = z_4;
            z_4 = (_e560 + 1i);
        }
    }
    let _e565 = unnamed_1.snowTracks[0i][2u];
    let _e566 = track;
    let _e569 = (_e566.xy / vec2(_e565));
    track[0u] = _e569.x;
    track[1u] = _e569.y;
    let _e574 = track;
    let _e575 = side_5;
    let _e578 = border[0u];
    let _e580 = border[1u];
    return (_e574 * smoothstep(2f, (0.1f * _e575), min(_e578, _e580)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e357 = (*p_12);
    a_7 = fract((_e357.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e361 = a_7;
    let _e362 = a_7;
    let _e367 = a_7;
    a_7 = (_e367 + vec3(dot(_e361, (_e362.yzx + vec3(33.33f)))));
    let _e371 = a_7[0u];
    let _e373 = a_7[1u];
    let _e376 = a_7[2u];
    return fract(((_e371 + _e373) * _e376));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_257: vec2<f32>;
    var center_2: vec2<f32>;
    var param_258: vec2<f32>;
    var age: f32;
    var d_24: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_50: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e371 = layer_5;
        if (_e371 < 2i) {
            let _e373 = (*xz);
            let _e375 = layer_5;
            let _e378 = layer_5;
            p_13 = ((_e373 * 3.1f) + vec2<f32>((f32(_e375) * 17.3f), (f32(_e378) * 7.9f)));
            let _e383 = p_13;
            cell_3 = floor(_e383);
            let _e385 = cell_3;
            let _e386 = layer_5;
            param_257 = (_e385 + vec2((f32(_e386) * 31f)));
            let _e391 = hash21_u0028_vf2_u003b((&param_257));
            seed = _e391;
            let _e392 = cell_3;
            let _e395 = seed;
            let _e396 = cell_3;
            param_258 = (_e396 + vec2(5.7f));
            let _e399 = hash21_u0028_vf2_u003b((&param_258));
            center_2 = ((_e392 + vec2(0.25f)) + (vec2<f32>(_e395, _e399) * 0.5f));
            let _e403 = (*time);
            let _e405 = seed;
            age = fract(((_e403 * 1.1f) + (_e405 * 7.3f)));
            let _e409 = p_13;
            let _e410 = center_2;
            d_24 = (_e409 - _e410);
            let _e412 = d_24;
            r_4 = length(_e412);
            let _e414 = r_4;
            let _e415 = age;
            ring = (_e414 - (_e415 * 0.45f));
            let _e418 = ring;
            let _e421 = ring;
            let _e423 = ring;
            let _e428 = age;
            wave = ((sin((_e418 * 42f)) * exp(((-(_e421) * _e423) * 160f))) * (1f - _e428));
            let _e431 = r_4;
            if (_e431 > 0.0001f) {
                let _e433 = d_24;
                let _e434 = r_4;
                let _e437 = wave;
                local_50 = ((_e433 / vec2(_e434)) * _e437);
            } else {
                local_50 = vec2<f32>(0f, 0f);
            }
            let _e439 = local_50;
            let _e440 = slope_2;
            slope_2 = (_e440 + _e439);
            continue;
        } else {
            break;
        }
        continuing {
            let _e442 = layer_5;
            layer_5 = (_e442 + 1i);
        }
    }
    let _e444 = slope_2;
    return (_e444 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_259: vec2<f32>;
    var param_260: vec2<f32>;
    var param_261: vec2<f32>;
    var param_262: vec2<f32>;

    let _e362 = (*p_14);
    q_15 = floor(_e362);
    let _e364 = (*p_14);
    f_11 = fract(_e364);
    let _e366 = f_11;
    let _e367 = f_11;
    let _e369 = f_11;
    f_11 = ((_e366 * _e367) * (vec2(3f) - (_e369 * 2f)));
    let _e374 = q_15;
    param_259 = _e374;
    let _e375 = hash21_u0028_vf2_u003b((&param_259));
    let _e376 = q_15;
    param_260 = (_e376 + vec2<f32>(1f, 0f));
    let _e378 = hash21_u0028_vf2_u003b((&param_260));
    let _e380 = f_11[0u];
    let _e382 = q_15;
    param_261 = (_e382 + vec2<f32>(0f, 1f));
    let _e384 = hash21_u0028_vf2_u003b((&param_261));
    let _e385 = q_15;
    param_262 = (_e385 + vec2<f32>(1f, 1f));
    let _e387 = hash21_u0028_vf2_u003b((&param_262));
    let _e389 = f_11[0u];
    let _e392 = f_11[1u];
    return mix(mix(_e375, _e378, _e380), mix(_e384, _e387, _e389), _e392);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_263: vec3<f32>;
    var cover_2: f32;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: i32;
    var wet: f32;
    var snow: f32;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_270: vec2<f32>;
    var param_271: vec2<f32>;
    var param_272: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_51: vec2<f32>;
    var param_273: vec2<f32>;
    var param_274: f32;
    var level_3: f32;
    var track_1: vec3<f32>;
    var local_52: vec3<f32>;
    var param_275: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_276: vec2<f32>;

    let _e393 = world;
    param_263 = _e393;
    let _e394 = shelterCover_u0028_vf3_u003b((&param_263));
    boxes = _e394;
    let _e395 = boxes;
    let _e396 = world;
    param_264 = _e396;
    let _e397 = (*geometric);
    param_265 = _e397;
    param_266 = 0i;
    let _e398 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_264), (&param_265), (&param_266));
    cover_2 = max(_e395, _e398);
    let _e403 = unnamed_1.weatherData[0i][0u];
    let _e407 = unnamed_1.weatherData[1i][0u];
    let _e408 = cover_2;
    wet = mix(_e403, _e407, _e408);
    snow = 0f;
    let _e413 = unnamed_1.weatherData[0i][2u];
    let _e417 = unnamed_1.weatherData[1i][1u];
    if ((_e413 + _e417) > 0f) {
        let _e423 = unnamed_1.weatherData[0i][2u];
        let _e427 = unnamed_1.weatherData[1i][1u];
        let _e428 = boxes;
        let _e429 = world;
        param_267 = _e429;
        let _e430 = (*geometric);
        param_268 = _e430;
        param_269 = 1i;
        let _e431 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_267), (&param_268), (&param_269));
        snow = mix(_e423, _e427, max(_e428, _e431));
    }
    let _e437 = unnamed_1.weatherData[0i][1u];
    let _e438 = cover_2;
    puddles = (_e437 * (1f - _e438));
    let _e444 = unnamed_1.weatherData[20i][3u];
    let _e445 = cover_2;
    rings = (_e444 * (1f - _e445));
    let _e449 = (*geometric)[1u];
    up = clamp(_e449, 0f, 1f);
    let _e451 = world;
    let _e456 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e451.xz / vec2(max(_e456, 0.001f)));
    let _e460 = xz_1;
    param_270 = _e460;
    let _e461 = noise2_u0028_vf2_u003b((&param_270));
    let _e463 = xz_1;
    param_271 = ((_e463 * 2.7f) + vec2(3.1f));
    let _e467 = noise2_u0028_vf2_u003b((&param_271));
    let _e470 = xz_1;
    param_272 = ((_e470 * 7.3f) + vec2(1.7f));
    let _e474 = noise2_u0028_vf2_u003b((&param_272));
    pattern = (((0.62f * _e461) + (0.26f * _e467)) + (0.12f * _e474));
    let _e477 = wet;
    if (_e477 > 0f) {
        let _e479 = wet;
        let _e480 = up;
        let _e484 = pattern;
        w_2 = ((_e479 * (0.45f + (0.55f * _e480))) * (0.85f + (0.3f * _e484)));
        let _e488 = w_2;
        w_2 = clamp(_e488, 0f, 1f);
        let _e490 = w_2;
        let _e492 = (*metallic_4);
        let _e496 = (*base_7);
        (*base_7) = (_e496 * (1f - ((0.5f * _e490) * (1f - _e492))));
        let _e498 = (*roughness_9);
        let _e499 = (*roughness_9);
        let _e501 = w_2;
        (*roughness_9) = mix(_e498, min(_e499, 0.12f), _e501);
    }
    let _e503 = puddles;
    let _e505 = up;
    if ((_e503 > 0f) && (_e505 > 0.9f)) {
        let _e508 = puddles;
        let _e511 = puddles;
        let _e514 = pattern;
        let _e517 = up;
        water = (smoothstep(((1f - _e508) - 0.04f), ((1f - _e511) + 0.04f), (1f - _e514)) * smoothstep(0.9f, 0.97f, _e517));
        let _e520 = water;
        let _e522 = (*metallic_4);
        let _e526 = (*base_7);
        (*base_7) = (_e526 * (1f - ((0.35f * _e520) * (1f - _e522))));
        let _e528 = (*metallic_4);
        let _e529 = water;
        (*metallic_4) = mix(_e528, 0f, _e529);
        let _e531 = (*roughness_9);
        let _e532 = water;
        (*roughness_9) = mix(_e531, 0.02f, _e532);
        let _e534 = (*ao_2);
        let _e535 = water;
        (*ao_2) = mix(_e534, 1f, _e535);
        let _e537 = rings;
        if (_e537 > 0f) {
            let _e539 = rings;
            let _e540 = world;
            param_273 = _e540.xz;
            let _e544 = unnamed.camera[3u];
            param_274 = _e544;
            let _e545 = ripples_u0028_vf2_u003b_f1_u003b((&param_273), (&param_274));
            local_51 = (_e545 * _e539);
        } else {
            local_51 = vec2<f32>(0f, 0f);
        }
        let _e547 = local_51;
        slope_3 = _e547;
        let _e548 = (*n_18);
        let _e550 = slope_3[0u];
        let _e553 = slope_3[1u];
        let _e557 = water;
        (*n_18) = normalize(mix(_e548, normalize(vec3<f32>(-(_e550), 1f, -(_e553))), vec3(_e557)));
    }
    let _e561 = snow;
    if (_e561 > 0f) {
        let _e563 = up;
        level_3 = smoothstep(0.1f, 0.7f, _e563);
        let _e568 = unnamed_1.snowTracks[1i][3u];
        if (_e568 > 0.5f) {
            let _e570 = world;
            param_275 = _e570;
            let _e571 = snowTrack_u0028_vf3_u003b((&param_275));
            local_52 = _e571;
        } else {
            local_52 = vec3<f32>(0f, 0f, 0f);
        }
        let _e572 = local_52;
        track_1 = _e572;
        let _e573 = snow;
        let _e577 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e573 * _e577);
        let _e580 = track_1[2u];
        let _e583 = snow;
        snow = (_e583 * (1f - smoothstep(0.75f, 1f, _e580)));
        let _e585 = level_3;
        let _e586 = snow;
        let _e589 = snow;
        let _e592 = pattern;
        let _e595 = world;
        param_276 = (_e595.xz * 9.1f);
        let _e598 = noise2_u0028_vf2_u003b((&param_276));
        lying = (_e585 * smoothstep(((1f - _e586) - 0.1f), ((1f - _e589) + 0.1f), ((1f - (0.5f * _e592)) - (0.5f * _e598))));
        let _e603 = lying;
        snowCover = _e603;
        let _e604 = (*base_7);
        let _e606 = track_1[2u];
        let _e610 = lying;
        (*base_7) = mix(_e604, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e606))), vec3(_e610));
        let _e613 = (*metallic_4);
        let _e614 = lying;
        (*metallic_4) = mix(_e613, 0f, _e614);
        let _e616 = (*roughness_9);
        let _e617 = lying;
        (*roughness_9) = mix(_e616, 0.7f, _e617);
        let _e619 = (*ao_2);
        let _e620 = lying;
        let _e623 = track_1[2u];
        let _e625 = level_3;
        (*ao_2) = (mix(_e619, 1f, _e620) * (1f - ((0.45f * _e623) * _e625)));
        let _e629 = (*n_18);
        let _e630 = (*geometric);
        let _e631 = lying;
        let _e634 = level_3;
        let _e635 = thickness_1;
        let _e638 = track_1[0u];
        let _e640 = track_1[1u];
        (*n_18) = normalize((mix(_e629, _e630, vec3(_e631)) + (vec3<f32>(_e638, 0f, _e640) * (_e634 * _e635))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;

    let _e362 = coord;
    let _e363 = dpdx(_e362);
    uvX = _e363;
    let _e364 = coord;
    let _e365 = dpdy(_e364);
    uvY = _e365;
    let _e367 = uvX[0u];
    let _e369 = uvY[1u];
    let _e372 = uvX[1u];
    let _e374 = uvY[0u];
    det_1 = ((_e367 * _e369) - (_e372 * _e374));
    let _e377 = (*dpdy_3);
    let _e379 = uvX[0u];
    let _e381 = (*dpdx_3);
    let _e383 = uvY[0u];
    let _e386 = det_1;
    param_277 = (((_e377 * _e379) - (_e381 * _e383)) * select(1f, -1f, (_e386 < 0f)));
    param_278 = vec3<f32>(0f, 1f, 0f);
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_277), (&param_278));
    return _e390;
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
    var local_53: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;

    let _e370 = world;
    let _e371 = dpdx(_e370);
    dx_1 = _e371;
    let _e372 = world;
    let _e373 = dpdy(_e372);
    dy = _e373;
    let _e374 = coord;
    let _e375 = dpdx(_e374);
    uvX_1 = _e375;
    let _e376 = coord;
    let _e377 = dpdy(_e376);
    uvY_1 = _e377;
    let _e379 = uvX_1[0u];
    let _e381 = uvY_1[1u];
    let _e384 = uvX_1[1u];
    let _e386 = uvY_1[0u];
    det_2 = ((_e379 * _e381) - (_e384 * _e386));
    let _e389 = det_2;
    let _e390 = det_2;
    let _e392 = uvX_1;
    let _e393 = uvX_1;
    let _e396 = uvY_1;
    let _e397 = uvY_1;
    if ((_e389 * _e390) <= ((0.0000000001f * dot(_e392, _e393)) * dot(_e396, _e397))) {
        let _e401 = (*n_19);
        return _e401;
    }
    let _e402 = dx_1;
    let _e404 = uvY_1[1u];
    let _e406 = dy;
    let _e408 = uvX_1[1u];
    let _e411 = det_2;
    du = (((_e402 * _e404) - (_e406 * _e408)) * sign(_e411));
    let _e414 = dy;
    let _e416 = uvX_1[0u];
    let _e418 = dx_1;
    let _e420 = uvY_1[0u];
    let _e423 = det_2;
    dv = (((_e414 * _e416) - (_e418 * _e420)) * sign(_e423));
    let _e426 = du;
    let _e427 = (*n_19);
    let _e428 = (*n_19);
    let _e429 = du;
    tangent = (_e426 - (_e427 * dot(_e428, _e429)));
    let _e433 = tangent;
    let _e434 = tangent;
    let _e436 = du;
    let _e437 = du;
    if (dot(_e433, _e434) <= (0.0000000001f * dot(_e436, _e437))) {
        let _e441 = (*n_19);
        return _e441;
    }
    let _e442 = tangent;
    tangent = normalize(_e442);
    let _e444 = (*n_19);
    let _e445 = tangent;
    bitangent = cross(_e444, _e445);
    let _e447 = bitangent;
    let _e448 = dv;
    handedness = dot(_e447, _e448);
    let _e450 = handedness;
    let _e451 = handedness;
    let _e453 = dv;
    let _e454 = dv;
    if ((_e450 * _e451) <= (0.0000000001f * dot(_e453, _e454))) {
        let _e458 = (*n_19);
        return _e458;
    }
    let _e459 = (*sampleRGB);
    local_53 = ((_e459 * 2f) - vec3(1f));
    let _e465 = unnamed.emissionNormal[3u];
    let _e466 = local_53;
    let _e468 = (_e466.xy * _e465);
    local_53[0u] = _e468.x;
    local_53[1u] = _e468.y;
    let _e473 = tangent;
    let _e475 = local_53[0u];
    let _e477 = bitangent;
    let _e478 = handedness;
    let _e482 = local_53[1u];
    let _e485 = (*n_19);
    let _e487 = local_53[2u];
    param_279 = (((_e473 * _e475) + ((_e477 * sign(_e478)) * _e482)) + (_e485 * _e487));
    let _e490 = (*n_19);
    param_280 = _e490;
    let _e491 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
    return _e491;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_54: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: f32;
    var param_295: f32;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var l_7: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var local_55: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var local_56: f32;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec2<f32>;
    var param_315: f32;
    var param_316: vec3<f32>;
    var param_317: f32;
    var param_318: f32;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: f32;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: f32;
    var param_335: f32;
    var param_336: f32;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_57: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_340: i32;
    var entry: vec2<f32>;
    var local_58: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_10: i32;
    var param_341: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_342: i32;
    var intensity_1: vec4<f32>;
    var param_343: i32;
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
    var param_344: i32;
    var param_345: i32;
    var param_346: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_347: i32;
    var settings_1: vec4<f32>;
    var param_348: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_349: f32;
    var param_350: bool;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: f32;
    var local_59: f32;
    var param_355: i32;
    var param_356: i32;
    var param_357: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_361: f32;
    var param_362: f32;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: f32;
    var param_366: f32;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: f32;
    var param_376: f32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: f32;
    var param_381: vec3<f32>;
    var param_382: f32;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: f32;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: f32;
    var param_394: f32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_60: f32;
    var reflection_2: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: f32;
    var param_401: f32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored_1: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: f32;
    var param_407: f32;
    var param_408: f32;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_412: vec3<f32>;
    var param_413: f32;
    var param_414: f32;
    var param_415: vec3<f32>;
    var view_1: i32;
    var param_416: i32;
    var param_417: vec3<f32>;
    var param_418: vec3<f32>;
    var param_419: f32;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;
    var param_422: vec3<f32>;
    var param_423: f32;
    var radiance: vec3<f32>;
    var param_424: vec3<f32>;
    var param_425: vec3<f32>;
    var phi_8877_: bool;
    var phi_8933_: bool;
    var phi_9038_: bool;
    var phi_9046_: bool;
    var phi_9058_: bool;
    var phi_9073_: bool;
    var phi_9560_: bool;

    let _e589 = unnamed.baseFactor;
    let _e590 = albedo;
    base_8 = (_e589 * _e590);
    let _e593 = unnamed.emissionNormal;
    emission = _e593.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e595 = surfaceNormal;
    param_281 = _e595;
    param_282 = vec3<f32>(0f, 1f, 0f);
    let _e596 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_281), (&param_282));
    n_20 = _e596;
    let _e597 = cardWorld_1;
    let _e598 = dpdx(_e597);
    dpdx_4 = _e598;
    let _e599 = cardWorld_1;
    let _e600 = dpdy(_e599);
    dpdy_4 = _e600;
    let _e602 = gl_FragCoord_1[2u];
    let _e603 = dpdx(_e602);
    let _e605 = gl_FragCoord_1[2u];
    let _e606 = dpdy(_e605);
    depthSlope_1 = vec2<f32>(_e603, _e606);
    let _e609 = metalRoughOcclusion[3u];
    if (_e609 > 0.5f) {
        let _e611 = mapRegion;
        tile_3 = (_e611.zw * 0.5f);
        let _e614 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e614)));
        let _e619 = mapRegion;
        let _e621 = coord;
        let _e622 = tile_3;
        let _e624 = edge_5;
        let _e625 = edge_5;
        let _e626 = tile_3;
        let _e627 = edge_5;
        uv_9 = (_e619.xy + clamp((_e621 * _e622), _e624, max(_e625, (_e626 - _e627))));
        let _e632 = uv_9;
        let _e633 = textureSample(atlasTexture, atlasSampler, _e632);
        colorMap = _e633;
        let _e634 = colorMap;
        param_283 = _e634.xyz;
        let _e636 = srgbToLinear_u0028_vf3_u003b((&param_283));
        let _e638 = colorMap[3u];
        let _e643 = base_8;
        base_8 = (_e643 * vec4<f32>(_e636.x, _e636.y, _e636.z, _e638));
        let _e645 = uv_9;
        let _e647 = tile_3[0u];
        let _e650 = textureSample(atlasTexture, atlasSampler, (_e645 + vec2<f32>(_e647, 0f)));
        let _e651 = n_20;
        param_284 = _e651;
        param_285 = _e650.xyz;
        let _e653 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_284), (&param_285));
        n_20 = _e653;
        let _e654 = uv_9;
        let _e656 = tile_3[1u];
        let _e659 = textureSample(atlasTexture, atlasSampler, (_e654 + vec2<f32>(0f, _e656)));
        orm = _e659.xyz;
        let _e661 = uv_9;
        let _e662 = tile_3;
        let _e664 = textureSample(atlasTexture, atlasSampler, (_e661 + _e662));
        param_286 = _e664.xyz;
        let _e666 = srgbToLinear_u0028_vf3_u003b((&param_286));
        let _e667 = emission;
        emission = (_e667 * _e666);
    }
    let _e669 = bakedMaterial;
    orm = _e669.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e673 = unnamed.drawFiber[3u];
    isStrand = (_e673 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e675 = isStrand;
    if _e675 {
        let _e678 = unnamed.drawFiber[3u];
        if (_e678 > 1.5f) {
            let _e680 = surfaceNormal;
            param_287 = _e680;
            param_288 = vec3<f32>(0f, 1f, 0f);
            let _e681 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_287), (&param_288));
            local_54 = _e681;
        } else {
            let _e682 = dpdx_4;
            param_289 = _e682;
            let _e683 = dpdy_4;
            param_290 = _e683;
            let _e684 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_289), (&param_290));
            local_54 = _e684;
        }
        let _e685 = local_54;
        strand = _e685;
    }
    let _e687 = unnamed.drawScatter;
    scatter_2 = _e687.xyz;
    let _e690 = metalRoughOcclusion[0u];
    let _e692 = orm[2u];
    metallic_5 = clamp((_e690 * _e692), 0f, 1f);
    let _e696 = metalRoughOcclusion[1u];
    let _e698 = orm[1u];
    roughness_10 = clamp((_e696 * _e698), 0.045f, 1f);
    let _e702 = orm[0u];
    let _e704 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e702, _e704);
    let _e707 = unnamed.drawThin;
    thin = _e707.xyz;
    let _e710 = bakedMaterial[3u];
    let _e711 = thin;
    thin = (_e711 * _e710);
    let _e716 = unnamed_1.weatherData[1i][3u];
    let _e717 = (_e716 > 0f);
    phi_8877_ = _e717;
    if !(_e717) {
        let _e721 = unnamed_1.weatherData[0i];
        let _e724 = unnamed_1.weatherData[0i];
        let _e729 = unnamed_1.weatherData[1i][0u];
        let _e734 = unnamed_1.weatherData[1i][1u];
        phi_8877_ = (((dot(_e721, _e724) + _e729) + _e734) > 0f);
    }
    let _e738 = phi_8877_;
    weather = _e738;
    if NO_WEATHER {
        weather = false;
    }
    let _e739 = weather;
    if _e739 {
        let _e740 = base_8;
        b_6 = _e740.xyz;
        let _e742 = surfaceNormal;
        param_291 = _e742;
        param_292 = vec3<f32>(0f, 1f, 0f);
        let _e743 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_291), (&param_292));
        let _e744 = b_6;
        param_293 = _e744;
        let _e745 = metallic_5;
        param_294 = _e745;
        let _e746 = roughness_10;
        param_295 = _e746;
        let _e747 = ao_3;
        param_296 = _e747;
        let _e748 = n_20;
        param_297 = _e748;
        param_298 = _e743;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_293), (&param_294), (&param_295), (&param_296), (&param_297), (&param_298));
        let _e749 = param_293;
        b_6 = _e749;
        let _e750 = param_294;
        metallic_5 = _e750;
        let _e751 = param_295;
        roughness_10 = _e751;
        let _e752 = param_296;
        ao_3 = _e752;
        let _e753 = param_297;
        n_20 = _e753;
        let _e754 = b_6;
        base_8[0u] = _e754.x;
        base_8[1u] = _e754.y;
        base_8[2u] = _e754.z;
    }
    let _e761 = base_8;
    shadedBase = _e761.xyz;
    let _e763 = metallic_5;
    let _e765 = snowCover;
    let _e768 = scatter_2;
    scatter_2 = (_e768 * ((1f - _e763) * (1f - _e765)));
    let _e772 = unnamed.drawScatter[3u];
    let _e773 = (_e772 > 0f);
    phi_8933_ = _e773;
    if _e773 {
        let _e774 = scatter_2;
        phi_8933_ = any((_e774 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e778 = phi_8933_;
    isSoft = _e778;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e779 = surfaceNormal;
    param_299 = _e779;
    let _e780 = n_20;
    param_300 = _e780;
    let _e781 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_299), (&param_300));
    smoothNormal_1 = _e781;
    let _e782 = snowCover;
    if (_e782 > 0.5f) {
        isStrand = false;
    }
    let _e784 = isSoft;
    if _e784 {
        let _e787 = unnamed.drawScatter[3u];
        lightDepth = _e787;
        let _e788 = smoothNormal_1;
        let _e791 = unnamed.drawScatter[3u];
        shadowOffset = (_e788 * _e791);
    }
    let _e793 = isStrand;
    if _e793 {
        isSoft = false;
        let _e796 = unnamed.drawFiber[2u];
        lightDepth = _e796;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e797 = metallic_5;
    let _e799 = snowCover;
    let _e802 = thin;
    thin = (_e802 * ((1f - _e797) * (1f - _e799)));
    let _e804 = thin;
    translucent = any((_e804 > vec3<f32>(0f, 0f, 0f)));
    let _e807 = shadedBase;
    let _e808 = thin;
    let _e813 = shadedBase;
    shadedBase = (_e813 / max(vec3<f32>(1f, 1f, 1f), (_e807 * (vec3(1f) + _e808))));
    let _e815 = shadedBase;
    let _e816 = thin;
    farBase = (_e815 * _e816);
    let _e819 = unnamed.camera;
    let _e821 = world;
    param_301 = (_e819.xyz - _e821);
    let _e823 = n_20;
    param_302 = _e823;
    let _e824 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_301), (&param_302));
    v_12 = _e824;
    let _e826 = unnamed.sun;
    param_303 = _e826.xyz;
    param_304 = vec3<f32>(0f, 0f, 0f);
    let _e828 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_303), (&param_304));
    l_7 = _e828;
    let _e829 = isStrand;
    if _e829 {
        let _e832 = unnamed.drawFiber[3u];
        if (_e832 > 1.5f) {
            let _e834 = strand;
            let _e835 = v_12;
            param_305 = (_e834 + (_e835 * 0.5f));
            let _e838 = strand;
            param_306 = _e838;
            let _e839 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_305), (&param_306));
            local_55 = _e839;
        } else {
            let _e840 = v_12;
            let _e841 = strand;
            let _e842 = v_12;
            let _e843 = strand;
            param_307 = (_e840 - (_e841 * dot(_e842, _e843)));
            let _e847 = n_20;
            param_308 = _e847;
            let _e848 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_307), (&param_308));
            local_55 = _e848;
        }
        let _e849 = local_55;
        n_20 = _e849;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9038_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e853 = unnamed_1.cascadeView[3u];
        phi_9038_ = (_e853 < 0.5f);
    }
    let _e856 = phi_9038_;
    phi_9046_ = _e856;
    if !(_e856) {
        let _e858 = n_20;
        let _e859 = l_7;
        phi_9046_ = (dot(_e858, _e859) > 0f);
    }
    let _e863 = phi_9046_;
    let _e864 = translucent;
    let _e866 = isSoft;
    let _e868 = isStrand;
    let _e869 = (((_e863 || _e864) || _e866) || _e868);
    phi_9058_ = _e869;
    if !(_e869) {
        let _e871 = debugView_u0028_();
        phi_9058_ = (_e871 == 9i);
    }
    let _e874 = phi_9058_;
    if _e874 {
        let _e875 = surfaceNormal;
        param_309 = _e875;
        let _e876 = n_20;
        param_310 = _e876;
        let _e877 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_309), (&param_310));
        let _e878 = translucent;
        phi_9073_ = _e878;
        if _e878 {
            let _e879 = n_20;
            let _e880 = l_7;
            phi_9073_ = (dot(_e879, _e880) < 0f);
        }
        let _e884 = phi_9073_;
        if _e884 {
            let _e887 = unnamed.drawThin[3u];
            local_56 = _e887;
        } else {
            local_56 = 0f;
        }
        param_311 = _e877;
        let _e888 = dpdx_4;
        param_312 = _e888;
        let _e889 = dpdy_4;
        param_313 = _e889;
        let _e890 = depthSlope_1;
        param_314 = _e890;
        let _e891 = local_56;
        param_315 = _e891;
        let _e892 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
        shadow_3 = _e892;
        let _e893 = shadow_3;
        if (_e893 > 0f) {
            let _e895 = isStrand;
            if _e895 {
                let _e896 = shadedBase;
                param_316 = _e896;
                let _e897 = roughness_10;
                param_317 = _e897;
                param_318 = 1f;
                let _e898 = strand;
                param_319 = _e898;
                let _e899 = v_12;
                param_320 = _e899;
                let _e900 = l_7;
                param_321 = _e900;
                let _e901 = shadow_3;
                param_322 = _e901;
                let _e902 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322));
                direct_1 = _e902;
            } else {
                let _e903 = isSoft;
                if _e903 {
                    let _e904 = shadedBase;
                    param_323 = _e904;
                    let _e905 = roughness_10;
                    param_324 = _e905;
                    param_325 = 1f;
                    let _e906 = scatter_2;
                    param_326 = _e906;
                    let _e907 = n_20;
                    param_327 = _e907;
                    let _e908 = smoothNormal_1;
                    param_328 = _e908;
                    let _e909 = v_12;
                    param_329 = _e909;
                    let _e910 = l_7;
                    param_330 = _e910;
                    let _e911 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330));
                    let _e912 = shadow_3;
                    param_331 = _e912;
                    let _e913 = scatter_2;
                    param_332 = _e913;
                    let _e914 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_331), (&param_332));
                    let _e915 = shadow_3;
                    direct_1 = (_e911 * (_e914 / vec3(_e915)));
                } else {
                    let _e919 = shadedBase;
                    param_333 = _e919;
                    let _e920 = metallic_5;
                    param_334 = _e920;
                    let _e921 = roughness_10;
                    param_335 = _e921;
                    param_336 = 1f;
                    let _e922 = n_20;
                    param_337 = _e922;
                    let _e923 = v_12;
                    param_338 = _e923;
                    let _e924 = l_7;
                    param_339 = _e924;
                    let _e925 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339));
                    direct_1 = _e925;
                }
            }
            let _e926 = translucent;
            if _e926 {
                let _e927 = farBase;
                let _e928 = n_20;
                let _e929 = l_7;
                let _e935 = direct_1;
                direct_1 = (_e935 + (_e927 * (0.96f * max(-(dot(_e928, _e929)), 0f))));
            }
            let _e939 = unnamed_1.skyLight[0i];
            let _e941 = shadow_3;
            let _e943 = direct_1;
            direct_1 = (_e943 * (_e939.xyz * _e941));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e948 = unnamed_1.localLights[0i][0u];
    clustered = (_e948 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e950 = clustered;
    if _e950 {
        let _e953 = unnamed_1.localLights[1i];
        grid_3 = _e953;
        let _e956 = unnamed_1.localLights[2i];
        slices = _e956;
        let _e957 = screenPosition;
        let _e960 = screenPosition[2u];
        ndc_5 = (_e957.xy / vec2(_e960));
        let _e963 = ndc_5;
        let _e967 = grid_3;
        let _e971 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e963 * 0.5f) + vec2(0.5f)) * _e967.xy)), vec2<f32>(0f, 0f), (_e971.xy - vec2(1f))));
        let _e977 = world;
        let _e979 = unnamed.camera;
        range_3 = length((_e977 - _e979.xyz));
        let _e983 = range_3;
        let _e985 = slices[0u];
        if (_e983 <= _e985) {
            local_57 = 0i;
        } else {
            let _e987 = range_3;
            let _e989 = slices[0u];
            let _e993 = slices[1u];
            local_57 = i32(floor((log((_e987 / _e989)) * _e993)));
        }
        let _e997 = local_57;
        slice = _e997;
        let _e998 = slice;
        let _e1000 = grid_3[2u];
        if (_e998 < i32(_e1000)) {
            let _e1003 = slice;
            let _e1005 = grid_3[1u];
            let _e1009 = tile_4[1u];
            let _e1012 = grid_3[0u];
            let _e1016 = tile_4[0u];
            cluster = ((((_e1003 * i32(_e1005)) + _e1009) * i32(_e1012)) + _e1016);
            let _e1019 = grid_3[3u];
            let _e1021 = cluster;
            param_340 = (i32(_e1019) + (_e1021 / 2i));
            let _e1024 = lightTexel_u0028_i1_u003b((&param_340));
            ranges = _e1024;
            let _e1025 = cluster;
            if ((_e1025 & 1i) == 0i) {
                let _e1028 = ranges;
                local_58 = _e1028.xy;
            } else {
                let _e1030 = ranges;
                local_58 = _e1030.zw;
            }
            let _e1032 = local_58;
            entry = _e1032;
            let _e1034 = entry[0u];
            first_4 = i32(_e1034);
            let _e1037 = entry[1u];
            count_6 = i32(_e1037);
        }
    }
    k_4 = 0i;
    loop {
        let _e1039 = k_4;
        let _e1040 = count_6;
        if (_e1039 < _e1040) {
            let _e1042 = first_4;
            let _e1043 = k_4;
            item = (_e1042 + _e1043);
            let _e1048 = unnamed_1.localLights[2i][2u];
            let _e1050 = item;
            param_341 = (i32(_e1048) + (_e1050 / 4i));
            let _e1053 = lightTexel_u0028_i1_u003b((&param_341));
            let _e1054 = item;
            let _e1055 = (_e1054 & 3i);
            i_10 = i32(select(select(select(_e1053[0i], _e1053[1i], (1i == _e1055)), _e1053[2i], (2i == _e1055)), _e1053[3i], (3i == _e1055)));
            let _e1071 = i_10;
            offset_13 = (4i * _e1071);
            let _e1073 = offset_13;
            param_342 = _e1073;
            let _e1074 = lightTexel_u0028_i1_u003b((&param_342));
            source = _e1074;
            let _e1075 = offset_13;
            param_343 = (_e1075 + 1i);
            let _e1077 = lightTexel_u0028_i1_u003b((&param_343));
            intensity_1 = _e1077;
            let _e1078 = intensity_1;
            if !(any((_e1078.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1083 = source;
            let _e1085 = world;
            delta = (_e1083.xyz - _e1085);
            let _e1087 = delta;
            let _e1088 = delta;
            d2_ = dot(_e1087, _e1088);
            let _e1091 = source[3u];
            let _e1093 = source[3u];
            r2_ = (_e1091 * _e1093);
            let _e1095 = d2_;
            let _e1097 = d2_;
            let _e1098 = r2_;
            if ((_e1095 <= 0.00000000000000000001f) || (_e1097 >= _e1098)) {
                continue;
            }
            let _e1101 = delta;
            let _e1102 = d2_;
            toward = (_e1101 * inverseSqrt(_e1102));
            let _e1106 = intensity_1[3u];
            spot_1 = (_e1106 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1109 = intensity_1[3u];
            if (abs((_e1109 - 0.5f)) > 1f) {
                let _e1116 = unnamed_1.localLights[1i][3u];
                let _e1118 = i_10;
                let _e1122 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1116) + (3i * (_e1118 - i32(_e1122))));
                let _e1127 = moreAt;
                param_344 = _e1127;
                let _e1128 = lightTexel_u0028_i1_u003b((&param_344));
                lampMore = _e1128;
                let _e1130 = lampMore[0u];
                let _e1134 = unnamed.drawLayers[0u];
                if ((i32(_e1130) & i32(_e1134)) == 0i) {
                    continue;
                }
                let _e1139 = lampMore[2u];
                isArea = (_e1139 > 0f);
                let _e1141 = isArea;
                if _e1141 {
                    spot_1 = false;
                    let _e1142 = moreAt;
                    param_345 = (_e1142 + 1i);
                    let _e1144 = lightTexel_u0028_i1_u003b((&param_345));
                    areaSide_2 = _e1144;
                    let _e1145 = moreAt;
                    param_346 = (_e1145 + 2i);
                    let _e1147 = lightTexel_u0028_i1_u003b((&param_346));
                    areaRise_2 = _e1147;
                }
            }
            let _e1148 = translucent;
            let _e1149 = isSoft;
            let _e1151 = isStrand;
            litThrough = ((_e1148 || _e1149) || _e1151);
            let _e1153 = n_20;
            let _e1154 = toward;
            let _e1157 = litThrough;
            let _e1160 = isArea;
            if (((dot(_e1153, _e1154) <= 0f) && !(_e1157)) && !(_e1160)) {
                continue;
            }
            let _e1163 = d2_;
            let _e1164 = r2_;
            ratio = (_e1163 / _e1164);
            let _e1166 = ratio;
            let _e1167 = ratio;
            cutoff = max(0f, (1f - (_e1166 * _e1167)));
            let _e1171 = cutoff;
            let _e1172 = cutoff;
            let _e1174 = d2_;
            attenuation = ((_e1171 * _e1172) / max(_e1174, 0.0001f));
            let _e1178 = lampMore[1u];
            if (_e1178 != 0f) {
                let _e1180 = d2_;
                let _e1183 = lampMore[1u];
                let _e1185 = attenuation;
                attenuation = (_e1185 * pow(max(_e1180, 0.0001f), _e1183));
            }
            let _e1187 = offset_13;
            param_347 = (_e1187 + 2i);
            let _e1189 = lightTexel_u0028_i1_u003b((&param_347));
            cone = _e1189;
            let _e1190 = offset_13;
            param_348 = (_e1190 + 3i);
            let _e1192 = lightTexel_u0028_i1_u003b((&param_348));
            settings_1 = _e1192;
            shadowSpread_1 = 1f;
            let _e1193 = spot_1;
            if _e1193 {
                let _e1194 = cone;
                let _e1196 = toward;
                angle_1 = dot(_e1194.xyz, -(_e1196));
                let _e1199 = angle_1;
                let _e1201 = cone[3u];
                if (_e1199 <= _e1201) {
                    continue;
                }
                let _e1204 = settings_1[0u];
                let _e1206 = cone[3u];
                if (_e1204 > _e1206) {
                    let _e1209 = cone[3u];
                    let _e1211 = settings_1[0u];
                    let _e1212 = angle_1;
                    let _e1214 = attenuation;
                    attenuation = (_e1214 * smoothstep(_e1209, _e1211, _e1212));
                }
                let _e1217 = cone[3u];
                let _e1219 = cone[3u];
                let _e1225 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1217 * _e1219)))) / max(0.001f, _e1225));
                let _e1228 = shadowSpread_1;
                if (_e1228 > 1f) {
                    let _e1230 = shadowSpread_1;
                    let _e1231 = angle_1;
                    shadowSpread_1 = max(1f, (_e1230 * _e1231));
                }
            }
            seen_1 = 1f;
            let _e1235 = settings_1[1u];
            if (_e1235 > 0.5f) {
                let _e1237 = d2_;
                let _e1240 = settings_1[1u];
                param_349 = _e1240;
                let _e1241 = spot_1;
                param_350 = _e1241;
                let _e1242 = source;
                param_351 = _e1242.xyz;
                let _e1244 = toward;
                param_352 = _e1244;
                param_353 = sqrt(_e1237);
                let _e1245 = shadowSpread_1;
                param_354 = _e1245;
                let _e1246 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_349), (&param_350), (&param_351), (&param_352), (&param_353), (&param_354));
                seen_1 = _e1246;
            }
            phi_9560_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1249 = lampMore[3u];
                phi_9560_ = (_e1249 <= 0.5f);
            }
            let _e1252 = phi_9560_;
            if _e1252 {
                local_59 = 1f;
            } else {
                let _e1254 = lampMore[3u];
                let _e1257 = world;
                let _e1258 = smokeBall;
                let _e1262 = smokeBall[3u];
                let _e1263 = toward;
                let _e1266 = source;
                let _e1269 = i_10;
                param_355 = _e1269;
                param_356 = (i32(_e1254) - 1i);
                param_357 = (((_e1257 + _e1258.xyz) + (_e1263 * _e1262)) - _e1266.xyz);
                let _e1270 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_355), (&param_356), (&param_357));
                local_59 = _e1270;
            }
            let _e1271 = local_59;
            let _e1272 = seen_1;
            seen_1 = (_e1272 * _e1271);
            let _e1274 = seen_1;
            let _e1275 = attenuation;
            attenuation = (_e1275 * _e1274);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1277 = isArea;
            if _e1277 {
                let _e1278 = cone;
                let _e1280 = toward;
                if (dot(_e1278.xyz, _e1280) >= 0f) {
                    continue;
                }
                let _e1283 = delta;
                param_358 = _e1283;
                let _e1284 = areaSide_2;
                param_359 = _e1284.xyz;
                let _e1286 = areaRise_2;
                param_360 = _e1286.xyz;
                let _e1288 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_358), (&param_359), (&param_360));
                areaArriving = _e1288;
                let _e1289 = areaArriving;
                solidAngle_1 = length(_e1289);
                let _e1291 = solidAngle_1;
                if (_e1291 <= 0.000000001f) {
                    continue;
                }
                let _e1293 = areaArriving;
                let _e1294 = solidAngle_1;
                toward = (_e1293 / vec3(_e1294));
                let _e1297 = d2_;
                let _e1299 = solidAngle_1;
                let _e1302 = lampMore[2u];
                let _e1304 = attenuation;
                attenuation = (_e1304 * ((max(_e1297, 0.0001f) * _e1299) / _e1302));
                let _e1306 = n_20;
                let _e1307 = toward;
                areaUpright = dot(_e1306, _e1307);
                let _e1309 = litThrough;
                if !(_e1309) {
                    let _e1311 = solidAngle_1;
                    let _e1313 = areaUpright;
                    param_361 = _e1313;
                    param_362 = (_e1311 / 3.1415927f);
                    let _e1314 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_361), (&param_362));
                    areaRisen = _e1314;
                    let _e1315 = shadedBase;
                    param_363 = _e1315;
                    let _e1316 = metallic_5;
                    param_364 = _e1316;
                    let _e1317 = roughness_10;
                    param_365 = _e1317;
                    let _e1319 = settings_1[3u];
                    param_366 = _e1319;
                    let _e1320 = n_20;
                    param_367 = _e1320;
                    let _e1321 = v_12;
                    param_368 = _e1321;
                    let _e1322 = delta;
                    param_369 = _e1322;
                    let _e1323 = areaSide_2;
                    param_370 = _e1323.xyz;
                    let _e1325 = areaRise_2;
                    param_371 = _e1325.xyz;
                    let _e1327 = cone;
                    param_372 = _e1327.xyz;
                    let _e1329 = solidAngle_1;
                    param_373 = _e1329;
                    let _e1330 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373));
                    lampHighlight = _e1330;
                    let _e1331 = toward;
                    let _e1332 = n_20;
                    let _e1333 = areaUpright;
                    areaLeaning = (_e1331 - (_e1332 * _e1333));
                    let _e1336 = areaLeaning;
                    areaTilt = length(_e1336);
                    let _e1338 = areaTilt;
                    if (_e1338 > 0.00001f) {
                        let _e1340 = n_20;
                        let _e1341 = areaRisen;
                        let _e1343 = areaLeaning;
                        let _e1344 = areaRisen;
                        let _e1345 = areaRisen;
                        let _e1350 = areaTilt;
                        toward = ((_e1340 * _e1341) + (_e1343 * (sqrt(max(0f, (1f - (_e1344 * _e1345)))) / _e1350)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1355 = isStrand;
            if _e1355 {
                let _e1356 = shadedBase;
                param_374 = _e1356;
                let _e1357 = roughness_10;
                param_375 = _e1357;
                let _e1359 = settings_1[3u];
                param_376 = _e1359;
                let _e1360 = strand;
                param_377 = _e1360;
                let _e1361 = v_12;
                param_378 = _e1361;
                let _e1362 = toward;
                param_379 = _e1362;
                let _e1363 = seen_1;
                param_380 = _e1363;
                let _e1364 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380));
                reflected = _e1364;
            } else {
                let _e1365 = isSoft;
                if _e1365 {
                    let _e1366 = shadedBase;
                    param_381 = _e1366;
                    let _e1367 = roughness_10;
                    param_382 = _e1367;
                    let _e1369 = settings_1[3u];
                    param_383 = _e1369;
                    let _e1370 = scatter_2;
                    param_384 = _e1370;
                    let _e1371 = n_20;
                    param_385 = _e1371;
                    let _e1372 = smoothNormal_1;
                    param_386 = _e1372;
                    let _e1373 = v_12;
                    param_387 = _e1373;
                    let _e1374 = toward;
                    param_388 = _e1374;
                    let _e1375 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388));
                    let _e1376 = seen_1;
                    param_389 = _e1376;
                    let _e1377 = scatter_2;
                    param_390 = _e1377;
                    let _e1378 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_389), (&param_390));
                    let _e1379 = seen_1;
                    reflected = (_e1375 * (_e1378 / vec3(max(_e1379, 0.00001f))));
                } else {
                    let _e1384 = shadedBase;
                    param_391 = _e1384;
                    let _e1385 = metallic_5;
                    param_392 = _e1385;
                    let _e1386 = roughness_10;
                    param_393 = _e1386;
                    let _e1388 = settings_1[3u];
                    param_394 = _e1388;
                    let _e1389 = n_20;
                    param_395 = _e1389;
                    let _e1390 = v_12;
                    param_396 = _e1390;
                    let _e1391 = toward;
                    param_397 = _e1391;
                    let _e1392 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397));
                    reflected = _e1392;
                }
            }
            let _e1393 = lampHighlight;
            let _e1394 = reflected;
            reflected = (_e1394 + _e1393);
            let _e1396 = translucent;
            if _e1396 {
                let _e1397 = farBase;
                let _e1398 = n_20;
                let _e1399 = toward;
                let _e1405 = reflected;
                reflected = (_e1405 + (_e1397 * (0.96f * max(-(dot(_e1398, _e1399)), 0f))));
            }
            let _e1407 = reflected;
            let _e1408 = intensity_1;
            let _e1411 = attenuation;
            let _e1414 = direct_1;
            direct_1 = (_e1414 + ((_e1407 * _e1408.xyz) * (_e1411 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1416 = k_4;
            k_4 = (_e1416 + 1i);
        }
    }
    let _e1418 = isStrand;
    if _e1418 {
        let _e1419 = roughness_10;
        local_60 = max(_e1419, 0.8f);
    } else {
        let _e1421 = roughness_10;
        local_60 = _e1421;
    }
    let _e1422 = shadedBase;
    param_398 = _e1422;
    let _e1423 = metallic_5;
    param_399 = _e1423;
    let _e1424 = local_60;
    param_400 = _e1424;
    let _e1425 = ao_3;
    param_401 = _e1425;
    let _e1426 = n_20;
    param_402 = _e1426;
    let _e1427 = v_12;
    param_403 = _e1427;
    let _e1428 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404));
    let _e1429 = param_404;
    reflection_2 = _e1429;
    ambient_1 = _e1428;
    let _e1430 = translucent;
    if _e1430 {
        let _e1431 = n_20;
        let _e1433 = farBase;
        param_405 = _e1433;
        param_406 = 0f;
        param_407 = 1f;
        let _e1434 = ao_3;
        param_408 = _e1434;
        param_409 = -(_e1431);
        let _e1435 = v_12;
        param_410 = _e1435;
        let _e1436 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410), (&param_411));
        let _e1437 = param_411;
        mirrored_1 = _e1437;
        behind_1 = _e1436;
        let _e1438 = behind_1;
        let _e1439 = mirrored_1;
        let _e1441 = ambient_1;
        ambient_1 = (_e1441 + (_e1438 - _e1439));
    }
    let _e1443 = shadedBase;
    param_412 = _e1443;
    let _e1444 = metallic_5;
    param_413 = _e1444;
    let _e1445 = ao_3;
    param_414 = _e1445;
    let _e1446 = n_20;
    param_415 = _e1446;
    let _e1447 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_412), (&param_413), (&param_414), (&param_415));
    flash_1 = _e1447;
    let _e1448 = debugView_u0028_();
    view_1 = _e1448;
    let _e1449 = view_1;
    if (_e1449 != 0i) {
        let _e1451 = direct_1;
        let _e1452 = flash_1;
        let _e1456 = unnamed.sun[3u];
        let _e1458 = ambient_1;
        let _e1459 = reflection_2;
        let _e1463 = unnamed.sun[3u];
        let _e1465 = reflection_2;
        let _e1468 = unnamed.sun[3u];
        let _e1470 = view_1;
        param_416 = _e1470;
        let _e1471 = base_8;
        param_417 = _e1471.xyz;
        let _e1473 = n_20;
        param_418 = _e1473;
        let _e1474 = roughness_10;
        param_419 = _e1474;
        param_420 = ((_e1451 + _e1452) * _e1456);
        param_421 = ((_e1458 - _e1459) * _e1463);
        param_422 = (_e1465 * _e1468);
        let _e1475 = shadow_3;
        param_423 = _e1475;
        let _e1476 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422), (&param_423));
        return _e1476;
    }
    let _e1477 = flash_1;
    let _e1478 = ambient_1;
    ambient_1 = (_e1478 + _e1477);
    let _e1480 = direct_1;
    let _e1481 = ambient_1;
    let _e1483 = emission;
    param_424 = ((_e1480 + _e1481) + _e1483);
    let _e1485 = applyHaze_u0028_vf3_u003b((&param_424));
    let _e1488 = unnamed.sun[3u];
    radiance = (_e1485 * _e1488);
    let _e1491 = surfaceMode[1u];
    if (_e1491 > 0.5f) {
        let _e1493 = radiance;
        let _e1496 = clamp(_e1493, vec3(0f), vec3(65504f));
        let _e1498 = base_8[3u];
        return vec4<f32>(_e1496.x, _e1496.y, _e1496.z, _e1498);
    }
    let _e1503 = radiance;
    param_425 = _e1503;
    let _e1504 = linearToSrgb_u0028_vf3_u003b((&param_425));
    let _e1506 = base_8[3u];
    return vec4<f32>(_e1504.x, _e1504.y, _e1504.z, _e1506);
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e358 = (*p_15);
    let _e361 = unnamed.impostorTile[0u];
    let _e365 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e358 * _e361) / vec3((6f * _e365))))) + vec3(512i));
    let _e374 = cell_4[0u];
    let _e378 = cell_4[1u];
    let _e383 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e374) * 2654435761u) ^ (bitcast<u32>(_e378) * 2246822519u)) ^ (bitcast<u32>(_e383) * 3266489917u));
    let _e387 = h_8;
    let _e388 = h_8;
    h_8 = ((_e387 ^ (_e388 >> u32(15i))) * 2146121005u);
    let _e393 = h_8;
    let _e394 = h_8;
    h_8 = ((_e393 ^ (_e394 >> u32(14i))) * 2221713035u);
    let _e399 = h_8;
    let _e400 = h_8;
    return (f32(((_e399 ^ (_e400 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_13: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e359 = (*lod);
    let _e364 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e359)))) / _e364.xy);
    let _e368 = (*cell_5);
    let _e369 = (*at_13);
    let _e370 = inset;
    let _e371 = inset;
    let _e378 = unnamed.impostorShape[1u];
    let _e381 = unnamed.impostorShape[2u];
    let _e384 = unnamed.impostorTile[3u];
    return ((_e368 + clamp(_e369, _e370, (vec2(1f) - _e371))) / vec2<f32>(_e378, (_e381 * (1f + _e384))));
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
    var param_426: vec2<f32>;
    var param_427: vec2<f32>;
    var param_428: f32;
    var reach_4: f32;
    var place_1: vec2<f32>;
    var param_429: vec2<f32>;
    var param_430: vec2<f32>;
    var param_431: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_432: vec3<f32>;
    var param_433: vec2<f32>;
    var param_434: vec2<f32>;
    var param_435: f32;
    var weight_1: f32;
    var shape_2: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_10283_: bool;
    var phi_10317_: bool;
    var phi_10323_: bool;
    var phi_10341_: bool;
    var phi_10351_: bool;

    let _e394 = (*view_2)[3u];
    if (_e394 <= 0f) {
        return;
    }
    let _e396 = (*view_2);
    d_25 = _e396.xyz;
    let _e399 = d_25[2u];
    let _e401 = d_25[0u];
    right = normalize(vec3<f32>(_e399, 0f, -(_e401)));
    let _e405 = d_25;
    let _e406 = right;
    up_1 = cross(_e405, _e406);
    let _e408 = d_25;
    level_4 = length(_e408.xz);
    let _e413 = unnamed.impostorCenter[3u];
    wide = _e413;
    let _e416 = unnamed.impostorShape[0u];
    tall = _e416;
    let _e417 = wide;
    let _e418 = tall;
    let _e419 = level_4;
    let _e421 = wide;
    let _e423 = d_25[1u];
    size_6 = vec2<f32>(_e417, ((_e418 * _e419) + (_e421 * _e423)));
    let _e427 = wide;
    let _e428 = level_4;
    let _e430 = tall;
    let _e432 = d_25[1u];
    deep = ((_e427 * _e428) + (_e430 * _e432));
    let _e435 = (*toward_1);
    let _e436 = d_25;
    lean = max(dot(_e435, _e436), 0.3f);
    let _e439 = cardPoint_1;
    let _e440 = right;
    let _e442 = cardPoint_1;
    let _e443 = up_1;
    at_14 = vec2<f32>(dot(_e439, _e440), dot(_e442, _e443));
    let _e446 = (*toward_1);
    let _e447 = right;
    let _e449 = (*toward_1);
    let _e450 = up_1;
    along_1 = vec2<f32>(dot(_e446, _e447), dot(_e449, _e450));
    let _e453 = at_14;
    let _e455 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e453) / _e455));
    let _e458 = uv_10;
    param_426 = _e458;
    let _e459 = (*cell_6);
    param_427 = _e459;
    let _e460 = (*lod_1);
    param_428 = _e460;
    let _e461 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_426), (&param_427), (&param_428));
    let _e462 = (*lod_1);
    let _e463 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e461, _e462);
    depth_2 = ((_e463.z * 2f) - 1f);
    let _e467 = depth_2;
    let _e468 = deep;
    let _e470 = cardPoint_1;
    let _e471 = d_25;
    let _e474 = lean;
    reach_4 = (((_e467 * _e468) - dot(_e470, _e471)) / _e474);
    let _e476 = at_14;
    let _e477 = along_1;
    let _e478 = reach_4;
    let _e482 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e476 + (_e477 * _e478))) / _e482));
    let _e485 = uv_10;
    let _e487 = any((_e485 < vec2<f32>(0f, 0f)));
    phi_10283_ = _e487;
    if !(_e487) {
        let _e489 = uv_10;
        phi_10283_ = any((_e489 > vec2<f32>(1f, 1f)));
    }
    let _e493 = phi_10283_;
    if _e493 {
        return;
    }
    let _e494 = uv_10;
    place_1 = _e494;
    let _e495 = uv_10;
    param_429 = _e495;
    let _e496 = (*cell_6);
    param_430 = _e496;
    let _e497 = (*lod_1);
    param_431 = _e497;
    let _e498 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_429), (&param_430), (&param_431));
    uv_10 = _e498;
    let _e499 = uv_10;
    let _e500 = (*lod_1);
    let _e501 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e499, _e500);
    base_9 = _e501;
    order = 0f;
    let _e503 = cardAutumn_1[3u];
    let _e504 = (_e503 < 1f);
    phi_10317_ = _e504;
    if !(_e504) {
        let _e507 = viewColumns_1[3u];
        phi_10317_ = (_e507 > 0f);
    }
    let _e510 = phi_10317_;
    phi_10323_ = _e510;
    if _e510 {
        let _e512 = base_9[3u];
        phi_10323_ = (_e512 > 0f);
    }
    let _e515 = phi_10323_;
    if _e515 {
        let _e516 = cardPoint_1;
        let _e517 = (*toward_1);
        let _e518 = reach_4;
        param_432 = (_e516 + (_e517 * _e518));
        let _e521 = impostorOrder_u0028_vf3_u003b((&param_432));
        order = _e521;
    }
    let _e523 = cardAutumn_1[3u];
    let _e524 = (_e523 < 1f);
    phi_10341_ = _e524;
    if _e524 {
        let _e526 = base_9[3u];
        phi_10341_ = (_e526 > 0f);
    }
    let _e529 = phi_10341_;
    phi_10351_ = _e529;
    if _e529 {
        let _e530 = order;
        let _e534 = cardAutumn_1[3u];
        phi_10351_ = (((_e530 * 0.998f) + 0.001f) >= _e534);
    }
    let _e537 = phi_10351_;
    if _e537 {
        let _e538 = (*cell_6);
        let _e541 = unnamed.impostorShape[2u];
        let _e544 = place_1;
        param_433 = _e544;
        param_434 = (_e538 + vec2<f32>(0f, _e541));
        let _e545 = (*lod_1);
        param_435 = _e545;
        let _e546 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_433), (&param_434), (&param_435));
        uv_10 = _e546;
        let _e547 = uv_10;
        let _e548 = (*lod_1);
        let _e549 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e547, _e548);
        base_9 = _e549;
    }
    let _e551 = (*view_2)[3u];
    let _e553 = base_9[3u];
    weight_1 = (_e551 * _e553);
    let _e555 = weight_1;
    if (_e555 <= 0f) {
        return;
    }
    let _e557 = weight_1;
    let _e559 = (*sum).alpha;
    (*sum).alpha = (_e559 + _e557);
    let _e562 = weight_1;
    let _e563 = reach_4;
    let _e566 = (*sum).reach;
    (*sum).reach = (_e566 + (_e562 * _e563));
    let _e569 = uv_10;
    let _e570 = (*lod_1);
    let _e571 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e569, _e570);
    shape_2 = _e571;
    let _e572 = shape_2;
    tilt = ((_e572.xy * 2f) - vec2(1f));
    let _e577 = uv_10;
    let _e578 = (*lod_1);
    let _e581 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e577, max((_e578 - 1f), 0f));
    rough = _e581;
    let _e583 = viewColumns_1[3u];
    let _e585 = viewRows_1[3u];
    if ((_e583 + _e585) > 0f) {
        let _e589 = viewColumns_1[3u];
        let _e591 = order;
        turned = clamp(((_e589 * 1.6f) - (0.6f * (1f - _e591))), 0f, 1f);
        let _e597 = viewRows_1[3u];
        let _e600 = cardAutumn_1;
        let _e602 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e597)), _e600.xyz, vec3(_e602));
        let _e605 = leaf;
        let _e607 = rough[3u];
        let _e610 = base_9;
        let _e612 = (_e610.xyz * mix(vec3<f32>(1f, 1f, 1f), _e605, vec3(_e607)));
        base_9[0u] = _e612.x;
        base_9[1u] = _e612.y;
        base_9[2u] = _e612.z;
    }
    let _e619 = weight_1;
    let _e620 = base_9;
    let _e624 = (*sum).color;
    (*sum).color = (_e624 + (_e620.xyz * _e619));
    let _e627 = weight_1;
    let _e628 = right;
    let _e630 = tilt[0u];
    let _e632 = up_1;
    let _e634 = tilt[1u];
    let _e637 = d_25;
    let _e638 = tilt;
    let _e639 = tilt;
    let _e648 = (*sum).normal;
    (*sum).normal = (_e648 + ((((_e628 * _e630) + (_e632 * _e634)) + (_e637 * sqrt(max(0f, (1f - dot(_e638, _e639)))))) * _e627));
    let _e651 = weight_1;
    let _e652 = rough;
    let _e653 = _e652.xyz;
    let _e655 = shape_2[3u];
    let _e662 = (*sum).material;
    (*sum).material = (_e662 + (vec4<f32>(_e653.x, _e653.y, _e653.z, _e655) * _e651));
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
    var param_436: vec4<f32>;
    var param_437: vec2<f32>;
    var param_438: vec3<f32>;
    var param_439: f32;
    var param_440: ImpostorPoint;
    var param_441: vec4<f32>;
    var param_442: vec2<f32>;
    var param_443: vec3<f32>;
    var param_444: f32;
    var param_445: ImpostorPoint;
    var param_446: vec4<f32>;
    var param_447: vec2<f32>;
    var param_448: vec3<f32>;
    var param_449: f32;
    var param_450: ImpostorPoint;
    var share_3: f32;
    var local_61: f32;

    let _e385 = unnamed.impostorTile;
    let _e390 = unnamed.impostorCenter[3u];
    let _e393 = unnamed.impostorShape[0u];
    texels = ((_e385.xy * 0.5f) / vec2<f32>(_e390, _e393));
    let _e396 = cardPoint_1;
    let _e397 = dpdx(_e396);
    dx_2 = _e397;
    let _e398 = cardPoint_1;
    let _e399 = dpdy(_e398);
    dy_1 = _e399;
    let _e400 = dx_2;
    let _e401 = dx_2;
    let _e403 = dy_1;
    let _e404 = dy_1;
    let _e411 = texels[0u];
    let _e413 = texels[1u];
    let _e420 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e400, _e401), dot(_e403, _e404)), 0.000000000001f))) + log2(max(_e411, _e413))) - 0.5f), 0f, _e420);
    let _e422 = cardEye_1;
    let _e424 = cardPoint_1;
    ray_2 = (_e422.xyz - _e424);
    let _e426 = ray_2;
    range_4 = length(_e426);
    let _e428 = ray_2;
    let _e429 = range_4;
    toward_2 = (_e428 / vec3(_e429));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e433 = viewColumns_1[0u];
    let _e435 = viewRows_1[0u];
    let _e437 = view0_1;
    param_436 = _e437;
    param_437 = vec2<f32>(_e433, _e435);
    let _e438 = toward_2;
    param_438 = _e438;
    let _e439 = lod_2;
    param_439 = _e439;
    let _e440 = sum_1;
    param_440 = _e440;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_436), (&param_437), (&param_438), (&param_439), (&param_440));
    let _e441 = param_440;
    sum_1 = _e441;
    let _e443 = sum_1.alpha;
    let _e445 = view1_1[3u];
    let _e448 = view2_1[3u];
    if (((_e443 + _e445) + _e448) >= 0.49f) {
        let _e452 = viewColumns_1[1u];
        let _e454 = viewRows_1[1u];
        let _e456 = view1_1;
        param_441 = _e456;
        param_442 = vec2<f32>(_e452, _e454);
        let _e457 = toward_2;
        param_443 = _e457;
        let _e458 = lod_2;
        param_444 = _e458;
        let _e459 = sum_1;
        param_445 = _e459;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_441), (&param_442), (&param_443), (&param_444), (&param_445));
        let _e460 = param_445;
        sum_1 = _e460;
    }
    let _e462 = sum_1.alpha;
    let _e464 = view2_1[3u];
    if ((_e462 + _e464) >= 0.49f) {
        let _e468 = viewColumns_1[2u];
        let _e470 = viewRows_1[2u];
        let _e472 = view2_1;
        param_446 = _e472;
        param_447 = vec2<f32>(_e468, _e470);
        let _e473 = toward_2;
        param_448 = _e473;
        let _e474 = lod_2;
        param_449 = _e474;
        let _e475 = sum_1;
        param_450 = _e475;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_446), (&param_447), (&param_448), (&param_449), (&param_450));
        let _e476 = param_450;
        sum_1 = _e476;
    }
    let _e478 = sum_1.alpha;
    share_3 = (1f / max(_e478, 0.001f));
    let _e482 = sum_1.color;
    let _e483 = share_3;
    (*color) = (_e482 * _e483);
    let _e486 = sum_1.normal;
    (*normal_1) = _e486;
    let _e488 = sum_1.material;
    let _e489 = share_3;
    (*material) = (_e488 * _e489);
    let _e491 = cardPoint_1;
    let _e492 = toward_2;
    let _e494 = sum_1.reach;
    let _e495 = share_3;
    (*point) = (_e491 + (_e492 * (_e494 * _e495)));
    let _e500 = sum_1.reach;
    let _e501 = share_3;
    let _e503 = range_4;
    cardLift = min(((_e500 * _e501) / _e503), 0.95f);
    let _e507 = cardEye_1[3u];
    if (_e507 > 8f) {
        let _e510 = gl_FragCoord_1[2u];
        local_61 = _e510;
    } else {
        let _e512 = cardEye_1[3u];
        let _e514 = gl_FragCoord_1[2u];
        let _e516 = cardEye_1[3u];
        let _e518 = cardLift;
        local_61 = clamp((_e512 + ((_e514 - _e516) / (1f - _e518))), 0f, 1f);
    }
    let _e523 = local_61;
    gl_FragDepth = _e523;
    let _e524 = gl_FragDepth;
    gl_FragDepth = min((_e524 * 1.000001f), 1f);
    let _e528 = sum_1.alpha;
    return _e528;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_62: vec3<f32>;
    var param_451: vec3<f32>;
    var param_452: vec3<f32>;
    var param_453: vec4<f32>;
    var param_454: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_455: vec3<f32>;
    var param_456: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e365 = gl_FragCoord_1;
    let _e368 = unnamed.pixelToNdc;
    let _e372 = unnamed.pixelToNdc;
    let _e374 = ((_e365.xy * _e368.xy) + _e372.zw);
    let _e377 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e374.x, _e374.y, 1f, _e377);
    let _e382 = unnamed.drawMaterial;
    surfaceMode = _e382;
    let _e384 = unnamed.drawFactors;
    metalRoughOcclusion = _e384;
    let _e386 = unnamed.drawRegion;
    mapRegion = _e386;
    let _e387 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_451), (&param_452), (&param_453), (&param_454));
    let _e388 = param_451;
    albedo[0u] = _e388.x;
    albedo[1u] = _e388.y;
    albedo[2u] = _e388.z;
    let _e395 = param_452;
    facing_3 = _e395;
    let _e396 = param_453;
    bakedMaterial = _e396;
    let _e397 = param_454;
    local_62 = _e397;
    if (_e387 < 0.49f) {
        discard;
    }
    let _e399 = albedo;
    let _e401 = instanceTint_1;
    let _e402 = (_e399.xyz * _e401);
    albedo = vec4<f32>(_e402.x, _e402.y, _e402.z, 1f);
    let _e407 = turn0_1;
    let _e408 = _e407.xyz;
    let _e409 = turn1_1;
    let _e410 = _e409.xyz;
    let _e411 = turn2_1;
    let _e412 = _e411.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e408.x, _e408.y, _e408.z), vec3<f32>(_e410.x, _e410.y, _e410.z), vec3<f32>(_e412.x, _e412.y, _e412.z));
    let _e427 = turn0_1[3u];
    let _e429 = turn1_1[3u];
    let _e431 = turn2_1[3u];
    let _e433 = turn;
    let _e435 = unnamed.impostorCenter;
    let _e437 = local_62;
    let _e441 = swayed_1;
    world = ((vec3<f32>(_e427, _e429, _e431) + (_e433 * (_e435.xyz + _e437))) + _e441);
    let _e444 = turn[0];
    let _e446 = turn[0];
    let _e449 = turn[1];
    let _e451 = turn[1];
    let _e454 = turn[2];
    let _e456 = turn[2];
    lengths = vec3<f32>(dot(_e444, _e446), dot(_e449, _e451), dot(_e454, _e456));
    let _e459 = turn;
    let _e460 = facing_3;
    let _e461 = lengths;
    param_455 = (_e459 * (_e460 / max(_e461, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_456 = vec3<f32>(0f, 1f, 0f);
    let _e465 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_455), (&param_456));
    surfaceNormal = _e465;
    let _e466 = physicalColor_u0028_();
    pixel = _e466;
    let _e467 = debugView_u0028_();
    if (_e467 == 0i) {
        let _e469 = softEdge_u0028_();
        let _e471 = pixel[3u];
        pixel[3u] = (_e471 * _e469);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_21: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_5: f32;
    var size_7: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area_2: f32;
    var local_63: vec3<f32>;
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

    let _e388 = unnamed_1.cascadeSettings[2u];
    reach_5 = _e388;
    let _e389 = reach_5;
    let _e391 = (NO_CONTACT_SHADOWS || (_e389 <= 0f));
    phi_1732_ = _e391;
    if !(_e391) {
        let _e395 = unnamed.drawLayers[1u];
        phi_1732_ = (_e395 > 0.5f);
    }
    let _e398 = phi_1732_;
    phi_1740_ = _e398;
    if !(_e398) {
        let _e400 = (*n_21);
        let _e401 = (*l_8);
        phi_1740_ = (dot(_e400, _e401) <= 0f);
    }
    let _e405 = phi_1740_;
    if _e405 {
        return 1f;
    }
    let _e406 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e406));
    let _e410 = unnamed_1.cameraViewProjection;
    let _e411 = (*p_16);
    origin_3 = (_e410 * vec4<f32>(_e411.x, _e411.y, _e411.z, 1f));
    let _e418 = unnamed_1.cameraViewProjection;
    let _e419 = (*l_8);
    let _e420 = reach_5;
    let _e421 = (_e419 * _e420);
    delta_1 = (_e418 * vec4<f32>(_e421.x, _e421.y, _e421.z, 0f));
    let _e427 = origin_3;
    let _e428 = delta_1;
    end = (_e427 + _e428);
    let _e431 = origin_3[3u];
    let _e432 = (_e431 <= 0f);
    phi_1786_ = _e432;
    if !(_e432) {
        let _e435 = end[3u];
        phi_1786_ = (_e435 <= 0f);
    }
    let _e438 = phi_1786_;
    if _e438 {
        return 1f;
    }
    let _e439 = origin_3;
    let _e442 = origin_3[3u];
    screen = (_e439.xy / vec2(_e442));
    let _e445 = end;
    let _e448 = end[3u];
    let _e451 = screen;
    let _e453 = size_7;
    pixels = length((((_e445.xy / vec2(_e448)) - _e451) * (_e453 * 0.5f)));
    let _e457 = pixels;
    if (_e457 <= 1f) {
        return 1f;
    }
    let _e459 = pixels;
    weight_2 = smoothstep(1f, 4f, _e459);
    let _e461 = (*dpdx_5);
    let _e462 = (*dpdy_5);
    plane_12 = cross(_e461, _e462);
    let _e464 = plane_12;
    let _e465 = plane_12;
    area_2 = dot(_e464, _e465);
    let _e467 = area_2;
    if (_e467 > 0.00000000000000000001f) {
        let _e469 = plane_12;
        let _e470 = area_2;
        local_63 = (_e469 * inverseSqrt(_e470));
    } else {
        let _e473 = (*n_21);
        local_63 = _e473;
    }
    let _e474 = local_63;
    plane_12 = _e474;
    let _e475 = plane_12;
    let _e476 = (*l_8);
    if (dot(_e475, _e476) < 0f) {
        let _e479 = plane_12;
        plane_12 = -(_e479);
    }
    let _e481 = reach_5;
    let _e483 = (*dpdx_5);
    let _e485 = (*dpdy_5);
    clearance = max((0.01f * _e481), (0.1f * min(length(_e483), length(_e485))));
    let _e490 = origin_3;
    let _e492 = unnamed_1.cameraViewProjection;
    let _e493 = plane_12;
    let _e494 = reach_5;
    let _e496 = (_e493 * (0.02f * _e494));
    start_3 = (_e490 + (_e492 * vec4<f32>(_e496.x, _e496.y, _e496.z, 0f)));
    k_5 = 1i;
    loop {
        let _e503 = k_5;
        if (_e503 <= 8i) {
            let _e505 = k_5;
            t_3 = (f32(_e505) / 8f);
            let _e508 = start_3;
            let _e509 = delta_1;
            let _e510 = t_3;
            clip_4 = (_e508 + (_e509 * _e510));
            let _e514 = clip_4[3u];
            if (_e514 <= 0f) {
                break;
            }
            let _e516 = clip_4;
            let _e519 = clip_4[3u];
            ndc_6 = (_e516.xyz / vec3(_e519));
            let _e522 = ndc_6;
            let _e526 = any((abs(_e522.xy) > vec2<f32>(1f, 1f)));
            phi_1918_ = _e526;
            if !(_e526) {
                let _e529 = ndc_6[2u];
                phi_1918_ = (_e529 < 0f);
            }
            let _e532 = phi_1918_;
            phi_1925_ = _e532;
            if !(_e532) {
                let _e535 = ndc_6[2u];
                phi_1925_ = (_e535 > 1f);
            }
            let _e538 = phi_1925_;
            if _e538 {
                break;
            }
            let _e539 = ndc_6;
            let _e544 = size_7;
            let _e546 = size_7;
            let _e553 = size_7;
            uv_11 = ((floor(clamp((((_e539.xy * 0.5f) + vec2(0.5f)) * _e544), vec2<f32>(0f, 0f), (_e546 - vec2(1f)))) + vec2(0.5f)) / _e553);
            let _e555 = uv_11;
            center_3 = ((_e555 * 2f) - vec2(1f));
            let _e560 = uv_11[1u];
            uv_11[1u] = (1f - _e560);
            let _e563 = uv_11;
            let _e564 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e563, 0f);
            d_26 = _e564.x;
            let _e566 = d_26;
            let _e568 = ndc_6[2u];
            if (_e566 <= _e568) {
                continue;
            }
            let _e570 = uv_11;
            let _e571 = size_7;
            let _e573 = gl_FragCoord_1;
            offset_14 = ((_e570 * _e571) - _e573.xy);
            let _e577 = gl_FragCoord_1[2u];
            let _e578 = (*depthSlope_2);
            let _e579 = offset_14;
            expected = (_e577 + dot(_e578, _e579));
            let _e582 = d_26;
            let _e583 = expected;
            let _e587 = gl_FragCoord_1[2u];
            let _e591 = offset_14[0u];
            let _e595 = offset_14[1u];
            if (abs((_e582 - _e583)) <= ((0.0000001f + (0.000002f * _e587)) * ((1f + abs(_e591)) + abs(_e595)))) {
                continue;
            }
            let _e601 = unnamed_1.cameraInverse;
            let _e602 = center_3;
            let _e603 = d_26;
            hit_3 = (_e601 * vec4<f32>(_e602.x, _e602.y, _e603, 1f));
            let _e609 = hit_3[3u];
            let _e610 = hit_3;
            let _e613 = (_e610.xyz / vec3(_e609));
            hit_3[0u] = _e613.x;
            hit_3[1u] = _e613.y;
            hit_3[2u] = _e613.z;
            let _e620 = hit_3;
            let _e622 = (*p_16);
            let _e624 = plane_12;
            let _e626 = clearance;
            if (dot((_e620.xyz - _e622), _e624) <= _e626) {
                continue;
            }
            let _e628 = (*p_16);
            let _e629 = plane_12;
            let _e631 = (*l_8);
            let _e632 = t_3;
            let _e635 = reach_5;
            q_16 = (_e628 + (((_e629 * 0.02f) + (_e631 * _e632)) * _e635));
            let _e639 = unnamed.camera;
            let _e641 = q_16;
            let _e644 = unnamed.camera;
            let _e646 = hit_3;
            gap_5 = (distance(_e639.xyz, _e641) - distance(_e644.xyz, _e646.xyz));
            let _e650 = gap_5;
            let _e651 = reach_5;
            let _e654 = gap_5;
            let _e655 = reach_5;
            if ((_e650 > (0.01f * _e651)) && (_e654 < _e655)) {
                let _e658 = k_5;
                let _e662 = weight_2;
                return mix(1f, (f32((_e658 - 1i)) / 8f), _e662);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e664 = k_5;
            k_5 = (_e664 + 1i);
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
