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
    cloudMotion: vec4<f32>,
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

    let _e354 = screenPosition[3u];
    reach = _e354;
    let _e355 = reach;
    if (_e355 <= 0f) {
        return 1f;
    }
    let _e357 = screenPosition;
    let _e360 = screenPosition[2u];
    ndc = (_e357.xy / vec2(_e360));
    let _e363 = ndc;
    uv = ((_e363 * 0.5f) + vec2(0.5f));
    let _e368 = uv[1u];
    uv[1u] = (1f - _e368);
    let _e371 = uv;
    let _e372 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e371, 0f);
    d = _e372.x;
    let _e374 = d;
    if (_e374 >= 0.9999998f) {
        return 1f;
    }
    let _e377 = unnamed_1.cameraInverse;
    let _e378 = ndc;
    let _e379 = d;
    hit = (_e377 * vec4<f32>(_e378.x, _e378.y, _e379, 1f));
    let _e385 = hit[3u];
    let _e386 = hit;
    let _e389 = (_e386.xyz / vec3(_e385));
    hit[0u] = _e389.x;
    hit[1u] = _e389.y;
    hit[2u] = _e389.z;
    let _e396 = hit;
    let _e398 = world;
    behind = (_e396.xyz - _e398);
    let _e400 = behind;
    let _e401 = world;
    let _e403 = unnamed.camera;
    if (dot(_e400, (_e401 - _e403.xyz)) > 0f) {
        let _e408 = behind;
        local = length(_e408);
    } else {
        local = 0f;
    }
    let _e410 = local;
    gap = _e410;
    let _e411 = reach;
    let _e412 = gap;
    return smoothstep(0f, _e411, _e412);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e346 = surfaceMode[3u];
    return i32(_e346);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e346 = (*c);
    (*c) = clamp(_e346, vec3(0f), vec3(1f));
    let _e350 = (*c);
    let _e355 = (*c);
    let _e357 = (*c);
    return select(((pow(_e350, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e355 * 12.92f), (_e357 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e346 = (*c_1);
    let _e352 = (*c_1);
    let _e355 = (*c_1);
    return select(pow(((_e346 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e352 / vec3(12.92f)), (_e355 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e348 = unnamed_1.hazeColors[1i];
    let _e350 = (*light);
    let _e353 = (*light);
    return (_e348.xyz * ((0.42f * pow(_e350, 38f)) + (0.29f * pow(_e353, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e349 = unnamed.sun;
    let _e352 = unnamed.sun;
    if (dot(_e349.xyz, _e352.xyz) > 0.00000000000000000001f) {
        let _e356 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e356, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e360 = local_1;
    away = _e360;
    let _e362 = unnamed.fog;
    let _e366 = unnamed_1.hazeColors[0i];
    let _e368 = away;
    return mix(_e362.xyz, _e366.xyz, vec3(_e368));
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

    let _e356 = unnamed.fog[3u];
    if (_e356 <= 0f) {
        let _e358 = (*c_2);
        return _e358;
    }
    let _e359 = world;
    let _e361 = unnamed.camera;
    path = (_e359 - _e361.xyz);
    let _e364 = path;
    dist = length(_e364);
    let _e366 = path;
    let _e367 = dist;
    let _e372 = unnamed.sun;
    light_2 = max(0f, dot((_e366 / vec3(max(_e367, 0.001f))), _e372.xyz));
    let _e378 = unnamed.fog[3u];
    let _e380 = dist;
    let _e385 = world[1u];
    air = (1f - exp(((-(_e378) * max(0f, (_e380 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e385 * 0.05f)), 0f, 1f))))));
    let _e394 = light_2;
    param = _e394;
    let _e395 = hazeColor_u0028_f1_u003b((&param));
    let _e396 = light_2;
    param_1 = _e396;
    let _e397 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e395 + _e397);
    let _e399 = (*c_2);
    let _e400 = airColor;
    param_2 = _e400;
    let _e401 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e402 = air;
    return mix(_e399, _e401, vec3(_e402));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e349 = unnamed_1.bakedLight[0i];
    let _e352 = (*x);
    let _e353 = (*y);
    let _e356 = textureLoad(environmentMapTexture, (vec2<i32>(_e349.xy) + vec2<i32>(_e352, _e353)), 0i);
    return _e356;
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
    var phi_4665_: bool;
    var phi_4672_: bool;

    let _e368 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e368.xyz);
    phi_4665_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e375 = unnamed_1.bakedLight[0i][2u];
        phi_4665_ = (_e375 < 0.5f);
    }
    let _e378 = phi_4665_;
    phi_4672_ = _e378;
    if !(_e378) {
        let _e381 = count[0u];
        phi_4672_ = (_e381 < 1i);
    }
    let _e384 = phi_4672_;
    if _e384 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e385 = world;
    let _e388 = unnamed_1.bakedLight[1i];
    let _e393 = unnamed_1.bakedLight[2i];
    cell = ((_e385 - _e388.xyz) / _e393.xyz);
    let _e396 = count;
    last = vec3<f32>((_e396 - vec3(1i)));
    let _e400 = cell;
    let _e402 = cell;
    let _e403 = last;
    beyond = max(-(_e400), (_e402 - _e403));
    let _e407 = beyond[0u];
    let _e409 = beyond[1u];
    let _e411 = beyond[2u];
    if (max(_e407, max(_e409, _e411)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e415 = cell;
    let _e419 = last;
    at = vec3<i32>(clamp(floor((_e415 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e419));
    let _e425 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e425) / 8i);
    let _e429 = at[2u];
    let _e431 = count[1u];
    let _e434 = at[1u];
    let _e437 = count[0u];
    let _e440 = at[0u];
    index = ((((_e429 * _e431) + _e434) * _e437) + _e440);
    let _e442 = index;
    let _e443 = columns;
    x_1 = ((_e442 - (i32(floor((f32(_e442) / f32(_e443)))) * _e443)) * 8i);
    let _e455 = unnamed_1.bakedLight[1i][3u];
    let _e457 = index;
    let _e458 = columns;
    y_1 = (i32(_e455) + ((_e457 / _e458) * 9i));
    let _e462 = x_1;
    param_3 = (_e462 + 3i);
    let _e464 = y_1;
    param_4 = _e464;
    let _e465 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e465.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e468 = (*n);
    across = vec4<f32>(1f, _e468.x, _e468.y, _e468.z);
    let _e473 = x_1;
    param_5 = _e473;
    let _e474 = y_1;
    param_6 = _e474;
    let _e475 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e476 = across;
    let _e478 = x_1;
    param_7 = (_e478 + 1i);
    let _e480 = y_1;
    param_8 = _e480;
    let _e481 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e482 = across;
    let _e484 = x_1;
    param_9 = (_e484 + 2i);
    let _e486 = y_1;
    param_10 = _e486;
    let _e487 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e488 = across;
    light_3 = vec3<f32>(dot(_e475, _e476), dot(_e481, _e482), dot(_e487, _e488));
    let _e491 = light_3;
    let _e495 = unnamed_1.skyLight[1i];
    let _e500 = unnamed.sun[3u];
    param_11 = ((max(_e491, vec3<f32>(0f, 0f, 0f)) * _e495.xyz) * _e500);
    let _e502 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e502;
}

fn debugDraw_u0028_() -> i32 {
    let _e346 = surfaceMode[2u];
    return i32(_e346);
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
    let _e360 = (*view);
    if (_e360 == 1i) {
        let _e362 = (*base);
        param_12 = _e362;
        let _e363 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e363;
    } else {
        let _e364 = (*view);
        if (_e364 == 2i) {
            let _e366 = (*n_1);
            c_3 = clamp(((_e366 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e373 = (*view);
            if (_e373 == 3i) {
                let _e375 = (*roughness);
                c_3 = vec3(_e375);
            } else {
                let _e377 = (*view);
                if (_e377 == 4i) {
                    let _e379 = world;
                    let _e381 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e379, _e381.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e390 = (*view);
                    if (_e390 == 5i) {
                        let _e392 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e392 + 1i)) * 10368889u) & 16777215u);
                        let _e397 = id;
                        let _e401 = id;
                        let _e406 = id;
                        c_3 = (vec3<f32>(f32((_e397 >> u32(16i))), f32(((_e401 >> u32(8i)) & 255u)), f32((_e406 & 255u))) / vec3(255f));
                    } else {
                        let _e412 = (*view);
                        if (_e412 == 6i) {
                            let _e414 = (*direct);
                            param_13 = _e414;
                            let _e415 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e415;
                        } else {
                            let _e416 = (*view);
                            if (_e416 == 7i) {
                                let _e418 = (*indirect);
                                param_14 = _e418;
                                let _e419 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e419;
                            } else {
                                let _e420 = (*view);
                                if (_e420 == 8i) {
                                    let _e422 = (*reflection);
                                    param_15 = _e422;
                                    let _e423 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e423;
                                } else {
                                    let _e424 = (*view);
                                    if (_e424 == 9i) {
                                        let _e426 = (*shadow);
                                        c_3 = vec3(_e426);
                                    } else {
                                        let _e428 = (*view);
                                        if (_e428 == 12i) {
                                            let _e430 = (*n_1);
                                            param_16 = _e430;
                                            let _e431 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e431;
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
    let _e432 = c_3;
    return vec4<f32>(_e432.x, _e432.y, _e432.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e351 = unnamed_1.rainMap[2i][1u];
    side = i32(_e351);
    let _e353 = side;
    let _e355 = (*at_1);
    (*at_1) = (_e355 & vec2((_e353 - 1i)));
    let _e358 = (*layer);
    let _e359 = side;
    let _e365 = (*at_1)[0u];
    let _e370 = (*at_1)[1u];
    let _e372 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e358 * (_e359 >> u32(2i)))) + (_e365 >> u32(2i))), _e370), 0i);
    let _e374 = (*at_1)[0u];
    let _e375 = (_e374 & 3i);
    return select(select(select(_e372[0i], _e372[1i], (1i == _e375)), _e372[2i], (2i == _e375)), _e372[3i], (3i == _e375));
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
    var phi_3193_: bool;

    let _e366 = (*layer_1);
    if (_e366 == 0i) {
        let _e371 = unnamed_1.rainMap[2i][2u];
        local_2 = _e371;
    } else {
        let _e375 = unnamed_1.rainMap[2i][3u];
        local_2 = _e375;
    }
    let _e376 = local_2;
    if (_e376 < 0.5f) {
        return 0f;
    }
    let _e378 = (*layer_1);
    let _e381 = unnamed_1.rainMap[_e378];
    window = _e381;
    let _e382 = (*p);
    let _e384 = window;
    let _e387 = (*p)[1u];
    let _e393 = unnamed_1.rainMap[2i][0u];
    let _e396 = (*n_2);
    at_2 = ((((_e382.xz + (_e384.zw * _e387)) / vec2(_e393)) + (_e396.xz * 1.5f)) - vec2(0.5f));
    let _e403 = (*p)[1u];
    let _e407 = unnamed_1.rainMap[2i][0u];
    let _e410 = (*n_2)[1u];
    height = (_e403 + ((1.5f * _e407) * _e410));
    let _e413 = at_2;
    first = floor(_e413);
    let _e415 = first;
    let _e416 = window;
    inside = (_e415 - _e416.xy);
    let _e419 = inside;
    let _e421 = any((_e419 < vec2<f32>(0f, 0f)));
    phi_3193_ = _e421;
    if !(_e421) {
        let _e423 = inside;
        let _e427 = unnamed_1.rainMap[2i][1u];
        phi_3193_ = any((_e423 >= vec2((_e427 - 1f))));
    }
    let _e433 = phi_3193_;
    if _e433 {
        return 0f;
    }
    let _e434 = first;
    texel = vec2<i32>(_e434);
    let _e436 = at_2;
    let _e437 = first;
    f = (_e436 - _e437);
    let _e439 = texel;
    param_17 = _e439;
    let _e440 = (*layer_1);
    param_18 = _e440;
    let _e441 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e442 = texel;
    param_19 = (_e442 + vec2<i32>(1i, 0i));
    let _e444 = (*layer_1);
    param_20 = _e444;
    let _e445 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e446 = texel;
    param_21 = (_e446 + vec2<i32>(0i, 1i));
    let _e448 = (*layer_1);
    param_22 = _e448;
    let _e449 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e450 = texel;
    param_23 = (_e450 + vec2<i32>(1i, 1i));
    let _e452 = (*layer_1);
    param_24 = _e452;
    let _e453 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e441, _e445, _e449, _e453);
    let _e455 = above;
    let _e456 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e455 > vec4(_e456)));
    let _e461 = covered[0u];
    let _e463 = covered[1u];
    let _e465 = f[0u];
    let _e468 = covered[2u];
    let _e470 = covered[3u];
    let _e472 = f[0u];
    let _e475 = f[1u];
    return mix(mix(_e461, _e463, _e465), mix(_e468, _e470, _e472), _e475);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e349 = (*v);
    let _e350 = (*v);
    length2_ = dot(_e349, _e350);
    let _e352 = length2_;
    if (_e352 > 0.00000000000000000001f) {
        let _e354 = (*v);
        let _e355 = length2_;
        local_3 = (_e354 * inverseSqrt(_e355));
    } else {
        let _e358 = (*fallback);
        local_3 = _e358;
    }
    let _e359 = local_3;
    return _e359;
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

    let _e359 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e359);
    let _e363 = unnamed_1.weatherData[2i];
    let _e368 = unnamed_1.weatherData[3i][3u];
    slant = (_e363.xy / vec2(max(_e368, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e372 = i;
        if (_e372 < 8i) {
            let _e374 = i;
            let _e375 = count_1;
            if (_e374 >= _e375) {
                break;
            }
            let _e377 = i;
            let _e382 = unnamed_1.weatherData[(4i + (2i * _e377))];
            lo = _e382.xyz;
            let _e384 = i;
            let _e389 = unnamed_1.weatherData[(5i + (2i * _e384))];
            hi = _e389.xyz;
            let _e392 = lo[1u];
            let _e394 = (*p_1)[1u];
            h = (_e392 - _e394);
            let _e396 = h;
            if (_e396 < 0f) {
                continue;
            }
            let _e398 = (*p_1);
            let _e400 = slant;
            let _e401 = h;
            q = (_e398.xz - (_e400 * _e401));
            let _e405 = q[0u];
            let _e407 = lo[0u];
            let _e410 = hi[0u];
            let _e412 = q[0u];
            let _e416 = q[1u];
            let _e418 = lo[2u];
            let _e421 = hi[2u];
            let _e423 = q[1u];
            inside_1 = min(min((_e405 - _e407), (_e410 - _e412)), min((_e416 - _e418), (_e421 - _e423)));
            let _e427 = h;
            edge = (0.08f + (0.03f * _e427));
            let _e430 = cover;
            let _e431 = edge;
            let _e433 = edge;
            let _e434 = inside_1;
            cover = max(_e430, smoothstep(-(_e431), _e433, _e434));
            continue;
        } else {
            break;
        }
        continuing {
            let _e437 = i;
            i = (_e437 + 1i);
        }
    }
    let _e439 = cover;
    return _e439;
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

    let _e361 = unnamed_1.weatherData[1i][2u];
    flash = _e361;
    let _e362 = flash;
    if (NO_WEATHER || (_e362 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e365 = world;
    param_25 = _e365;
    let _e366 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e367 = surfaceNormal;
    param_26 = _e367;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e368 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e369 = world;
    param_28 = _e369;
    param_29 = _e368;
    param_30 = 0i;
    let _e370 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e366, _e370);
    let _e372 = cover_1;
    open = (1f - (0.75f * _e372));
    let _e375 = flash;
    let _e376 = open;
    let _e380 = unnamed_1.weatherData[3i];
    let _e383 = (*base_1);
    let _e385 = (*metallic);
    let _e388 = (*ao);
    let _e391 = (*n_3)[1u];
    return (((((_e380.xyz * (_e375 * _e376)) * _e383) * (1f - _e385)) * _e388) * (0.35f + (0.65f * max(_e391, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e347 = (*uv_1);
    let _e348 = (*pitch);
    let _e353 = (*pitch);
    return ((vec2(1f) + (_e347 * (_e348 - 2f))) / vec2(_e353));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3725_: bool;

    let _e347 = (*ray);
    a = abs(_e347);
    let _e350 = a[0u];
    let _e352 = a[1u];
    let _e353 = (_e350 >= _e352);
    phi_3725_ = _e353;
    if _e353 {
        let _e355 = a[0u];
        let _e357 = a[2u];
        phi_3725_ = (_e355 >= _e357);
    }
    let _e360 = phi_3725_;
    if _e360 {
        let _e362 = (*ray)[0u];
        return select(1i, 0i, (_e362 >= 0f));
    }
    let _e366 = a[1u];
    let _e368 = a[2u];
    if (_e366 >= _e368) {
        let _e371 = (*ray)[1u];
        return select(3i, 2i, (_e371 >= 0f));
    }
    let _e375 = (*ray)[2u];
    return select(5i, 4i, (_e375 >= 0f));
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

    let _e355 = (*d_1);
    param_31 = _e355;
    let _e356 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e356;
    let _e357 = face;
    if (_e357 < 2i) {
        let _e359 = face;
        if (_e359 == 0i) {
            let _e362 = (*d_1)[2u];
            local_4 = -(_e362);
        } else {
            let _e365 = (*d_1)[2u];
            local_4 = _e365;
        }
        let _e366 = local_4;
        let _e368 = (*d_1)[1u];
        let _e372 = (*d_1)[0u];
        st = (vec2<f32>(_e366, -(_e368)) / vec2(abs(_e372)));
    } else {
        let _e376 = face;
        if (_e376 < 4i) {
            let _e379 = (*d_1)[0u];
            let _e380 = face;
            if (_e380 == 2i) {
                let _e383 = (*d_1)[2u];
                local_5 = _e383;
            } else {
                let _e385 = (*d_1)[2u];
                local_5 = -(_e385);
            }
            let _e387 = local_5;
            let _e390 = (*d_1)[1u];
            st = (vec2<f32>(_e379, _e387) / vec2(abs(_e390)));
        } else {
            let _e394 = face;
            if (_e394 == 4i) {
                let _e397 = (*d_1)[0u];
                local_6 = _e397;
            } else {
                let _e399 = (*d_1)[0u];
                local_6 = -(_e399);
            }
            let _e401 = local_6;
            let _e403 = (*d_1)[1u];
            let _e407 = (*d_1)[2u];
            st = (vec2<f32>(_e401, -(_e403)) / vec2(abs(_e407)));
        }
    }
    let _e411 = face;
    let _e414 = st;
    param_32 = ((_e414 * 0.5f) + vec2(0.5f));
    let _e418 = (*pitch_1);
    param_33 = _e418;
    let _e419 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e411), 0f) + _e419);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e354 = unnamed_1.localLights[0i][2u];
    c_4 = _e354;
    let _e358 = unnamed_1.localLights[0i][3u];
    s = _e358;
    let _e359 = c_4;
    let _e361 = (*direction)[0u];
    let _e363 = s;
    let _e365 = (*direction)[2u];
    let _e369 = (*direction)[1u];
    let _e370 = s;
    let _e372 = (*direction)[0u];
    let _e374 = c_4;
    let _e376 = (*direction)[2u];
    param_34 = vec3<f32>(((_e359 * _e361) - (_e363 * _e365)), _e369, ((_e370 * _e372) + (_e374 * _e376)));
    let _e380 = (*pitch_2);
    param_35 = _e380;
    let _e381 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e381;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e348 = (*face_1);
    let _e349 = (*layer_2);
    let _e354 = (*grid);
    let _e356 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e348 + vec2<f32>(0f, (6f + (8f * _e349)))) / _e354), 0f);
    return _e356.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e352 = (*roughness_1);
    row = (_e352 * 5f);
    let _e354 = (*face_2);
    let _e355 = row;
    let _e357 = (*layer_3);
    lo_1 = (_e354 + vec2<f32>(0f, (floor(_e355) + (8f * _e357))));
    let _e362 = (*face_2);
    let _e363 = row;
    let _e365 = (*layer_3);
    hi_1 = (_e362 + vec2<f32>(0f, (ceil(_e363) + (8f * _e365))));
    let _e370 = lo_1;
    let _e371 = (*grid_1);
    let _e373 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e370 / _e371), 0f);
    let _e375 = hi_1;
    let _e376 = (*grid_1);
    let _e378 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e375 / _e376), 0f);
    let _e380 = row;
    return mix(_e373.xyz, _e378.xyz, vec3(fract(_e380)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e355 = (*i_1);
    let _e360 = unnamed_1.reflectionData[(4i + (2i * _e355))];
    center = _e360.xyz;
    let _e362 = (*i_1);
    let _e367 = unnamed_1.reflectionData[(5i + (2i * _e362))];
    extents = _e367.xyz;
    let _e369 = center;
    let _e370 = extents;
    let _e372 = (*p_2);
    low = ((_e369 - _e370) - _e372);
    let _e374 = center;
    let _e375 = extents;
    let _e377 = (*p_2);
    high = ((_e374 + _e375) - _e377);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e379 = axis;
        if (_e379 < 3i) {
            let _e381 = axis;
            let _e383 = (*r)[_e381];
            if (abs(_e383) >= 0.000001f) {
                let _e386 = t;
                let _e387 = axis;
                let _e389 = low[_e387];
                let _e390 = axis;
                let _e392 = (*r)[_e390];
                let _e394 = axis;
                let _e396 = high[_e394];
                let _e397 = axis;
                let _e399 = (*r)[_e397];
                t = min(_e386, max((_e389 / _e392), (_e396 / _e399)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e403 = axis;
            axis = (_e403 + 1i);
        }
    }
    let _e405 = t;
    if (_e405 < 100000000000000000000000000000f) {
        let _e407 = (*p_2);
        let _e408 = (*r);
        let _e409 = t;
        let _e413 = center;
        local_7 = ((_e407 + (_e408 * max(_e409, 0f))) - _e413);
    } else {
        let _e415 = (*r);
        local_7 = _e415;
    }
    let _e416 = local_7;
    return _e416;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e352 = (*i_2);
    let _e357 = unnamed_1.reflectionData[(4i + (2i * _e352))];
    shape = _e357;
    let _e358 = (*i_2);
    let _e363 = unnamed_1.reflectionData[(5i + (2i * _e358))];
    size = _e363;
    let _e364 = size;
    let _e366 = (*p_3);
    let _e367 = shape;
    inside_2 = (_e364.xyz - abs((_e366 - _e367.xyz)));
    let _e373 = inside_2[0u];
    let _e375 = inside_2[1u];
    let _e377 = inside_2[2u];
    margin = min(_e373, min(_e375, _e377));
    let _e380 = margin;
    if (_e380 <= 0f) {
        return 0f;
    }
    let _e383 = shape[3u];
    if (_e383 > 0f) {
        let _e385 = margin;
        let _e387 = shape[3u];
        local_8 = min((_e385 / _e387), 1f);
    } else {
        local_8 = 1f;
    }
    let _e390 = local_8;
    return _e390;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e348 = (*d_2);
    a_1 = abs(_e348);
    let _e350 = (*d_2);
    let _e353 = a_1[0u];
    let _e355 = a_1[1u];
    let _e358 = a_1[2u];
    p_4 = (_e350.xy / vec2(((_e353 + _e355) + _e358)));
    let _e363 = (*d_2)[2u];
    if (_e363 < 0f) {
        let _e365 = p_4;
        let _e371 = p_4[0u];
        let _e375 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e365.yx)) * vec2<f32>(select(-1f, 1f, (_e371 >= 0f)), select(-1f, 1f, (_e375 >= 0f))));
    }
    let _e380 = p_4;
    return ((_e380 * 0.5f) + vec2(0.5f));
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

    let _e393 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e393.xyz);
    let _e397 = count_2[0u];
    if (_e397 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e401 = unnamed_1.bakedLight[2i];
    spacing = _e401.xyz;
    let _e403 = count_2;
    last_1 = vec3<f32>((_e403 - vec3(1i)));
    let _e407 = world;
    let _e410 = unnamed_1.bakedLight[1i];
    let _e413 = spacing;
    cell_1 = ((_e407 - _e410.xyz) / _e413);
    let _e415 = cell_1;
    let _e417 = cell_1;
    let _e418 = last_1;
    beyond_1 = max(max(-(_e415), (_e417 - _e418)), vec3<f32>(0f, 0f, 0f));
    let _e423 = beyond_1[0u];
    let _e425 = beyond_1[1u];
    let _e427 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e423, max(_e425, _e427)))), 1f);
    let _e433 = inside_3;
    if (_e433 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e436 = spacing[0u];
    let _e438 = spacing[1u];
    let _e440 = spacing[2u];
    nearest = min(_e436, min(_e438, _e440));
    let _e443 = world;
    let _e444 = (*n_4);
    let _e446 = (*v_1);
    let _e450 = nearest;
    from_ = (_e443 + ((((_e444 * 0.6f) + (_e446 * 0.4f)) * 0.25f) * _e450));
    let _e453 = cell_1;
    let _e455 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e453), vec3<f32>(0f, 0f, 0f), _e455));
    let _e458 = cell_1;
    let _e459 = low_1;
    part = clamp((_e458 - vec3<f32>(_e459)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e466 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e466) / 8i);
    let _e469 = (*n_4);
    across_1 = vec4<f32>(1f, _e469.x, _e469.y, _e469.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e474 = i_3;
        if (_e474 < 8i) {
            let _e476 = i_3;
            let _e478 = i_3;
            let _e482 = i_3;
            corner = vec3<i32>((_e476 & 1i), ((_e478 >> u32(1i)) & 1i), (_e482 >> u32(2i)));
            let _e486 = part;
            let _e489 = part;
            let _e490 = corner;
            share = mix((vec3(1f) - _e486), _e489, vec3<f32>(_e490));
            let _e494 = share[0u];
            let _e496 = share[1u];
            let _e499 = share[2u];
            weight = ((_e494 * _e496) * _e499);
            let _e501 = weight;
            if (_e501 < 0.0001f) {
                continue;
            }
            let _e503 = low_1;
            let _e504 = corner;
            let _e506 = count_2;
            at_3 = min((_e503 + _e504), (_e506 - vec3(1i)));
            let _e511 = at_3[2u];
            let _e513 = count_2[1u];
            let _e516 = at_3[1u];
            let _e519 = count_2[0u];
            let _e522 = at_3[0u];
            index_1 = ((((_e511 * _e513) + _e516) * _e519) + _e522);
            let _e524 = index_1;
            let _e525 = columns_1;
            x_2 = ((_e524 - (i32(floor((f32(_e524) / f32(_e525)))) * _e525)) * 8i);
            let _e537 = unnamed_1.bakedLight[1i][3u];
            let _e539 = index_1;
            let _e540 = columns_1;
            y_2 = (i32(_e537) + ((_e539 / _e540) * 9i));
            let _e546 = unnamed_1.bakedLight[1i];
            let _e548 = at_3;
            let _e550 = spacing;
            probe = (_e546.xyz + (vec3<f32>(_e548) * _e550));
            let _e553 = probe;
            let _e554 = world;
            param_36 = (_e553 - _e554);
            let _e556 = (*n_4);
            param_37 = _e556;
            let _e557 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e558 = (*n_4);
            facing = ((0.5f * dot(_e557, _e558)) + 0.5f);
            let _e562 = facing;
            let _e563 = facing;
            let _e566 = weight;
            weight = (_e566 * ((_e562 * _e563) + 0.05f));
            let _e568 = from_;
            let _e569 = probe;
            away_1 = (_e568 - _e569);
            let _e571 = away_1;
            range = length(_e571);
            let _e573 = x_2;
            let _e575 = y_2;
            let _e581 = away_1;
            param_38 = _e581;
            let _e582 = (*n_4);
            param_39 = _e582;
            let _e583 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e583;
            let _e584 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e573), f32((_e575 + 1i))) + vec2(1f)) + (_e584 * 6f));
            let _e589 = unnamed_1.bakedLight[0i];
            let _e591 = tile;
            let _e593 = textureDimensions(environmentMapTexture, 0i);
            let _e597 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e589.xy + _e591) / vec2<f32>(vec2<i32>(_e593))), 0f);
            moments = _e597.xy;
            let _e599 = range;
            let _e601 = moments[0u];
            if (_e599 > _e601) {
                let _e604 = moments[1u];
                let _e606 = moments[0u];
                let _e608 = moments[0u];
                variance = abs((_e604 - (_e606 * _e608)));
                let _e612 = range;
                let _e614 = moments[0u];
                past = (_e612 - _e614);
                let _e616 = variance;
                let _e617 = variance;
                let _e618 = past;
                let _e619 = past;
                seen = (_e616 / max((_e617 + (_e618 * _e619)), 0.00000001f));
                let _e624 = seen;
                let _e625 = seen;
                let _e627 = seen;
                let _e630 = weight;
                weight = (_e630 * max(((_e624 * _e625) * _e627), 0.0001f));
            }
            let _e632 = x_2;
            param_41 = (_e632 + 3i);
            let _e634 = y_2;
            param_42 = _e634;
            let _e635 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e635.x < 0.5f) {
                let _e638 = weight;
                weight = (_e638 * 0.001f);
            }
            let _e640 = weight;
            let _e641 = x_2;
            param_43 = _e641;
            let _e642 = y_2;
            param_44 = _e642;
            let _e643 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e644 = across_1;
            let _e646 = x_2;
            param_45 = (_e646 + 1i);
            let _e648 = y_2;
            param_46 = _e648;
            let _e649 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e650 = across_1;
            let _e652 = x_2;
            param_47 = (_e652 + 2i);
            let _e654 = y_2;
            param_48 = _e654;
            let _e655 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e656 = across_1;
            let _e661 = light_4;
            light_4 = (_e661 + (max(vec3<f32>(dot(_e643, _e644), dot(_e649, _e650), dot(_e655, _e656)), vec3<f32>(0f, 0f, 0f)) * _e640));
            let _e663 = weight;
            let _e664 = total;
            total = (_e664 + _e663);
            continue;
        } else {
            break;
        }
        continuing {
            let _e666 = i_3;
            i_3 = (_e666 + 1i);
        }
    }
    let _e668 = light_4;
    let _e669 = total;
    let _e672 = (_e668 / vec3(max(_e669, 0.000000000001f)));
    let _e673 = inside_3;
    return vec4<f32>(_e672.x, _e672.y, _e672.z, _e673);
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
    let _e361 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e361);
    let _e363 = chart;
    let _e364 = width;
    let _e375 = unnamed_1.bakedLight[2i][3u];
    let _e377 = chart;
    let _e378 = width;
    param_49 = (_e363 - (i32(floor((f32(_e363) / f32(_e364)))) * _e364));
    param_50 = (i32(_e375) + (_e377 / _e378));
    let _e381 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e381;
    let _e384 = unnamed_1.bakedLight[0i];
    let _e386 = place;
    let _e391 = place;
    at_4 = (((_e384.xy + _e386.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e391.zw - vec2(1f))));
    let _e397 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e397));
    let _e400 = at_4;
    let _e401 = size_1;
    let _e403 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e400 / _e401), 0f);
    light_5 = _e403.xyz;
    let _e405 = at_4;
    let _e409 = unnamed_1.bakedLight[0i][3u];
    let _e412 = size_1;
    let _e414 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e405 + vec2<f32>(0f, _e409)) / _e412), 0f);
    from_1 = _e414.xyz;
    let _e416 = from_1;
    let _e417 = surfaceNormal;
    param_51 = _e417;
    let _e418 = (*n_5);
    param_52 = _e418;
    let _e419 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e416, _e419), 0f));
    let _e423 = light_5;
    let _e424 = from_1;
    let _e425 = (*n_5);
    let _e428 = flatLight;
    return (_e423 * clamp(((1f + dot(_e424, _e425)) / _e428), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_7099_: bool;

    phi_7099_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e355 = unnamed_1.bakedLight[0i][2u];
        phi_7099_ = (_e355 < 0.5f);
    }
    let _e358 = phi_7099_;
    if _e358 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e361 = unnamed_1.skyLight[1i];
    let _e362 = _e361.xyz;
    if false {
        let _e367 = (*n_6);
        param_53 = _e367;
        let _e368 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e368.x, _e368.y, _e368.z, 1f);
    } else {
        let _e373 = (*n_6);
        param_54 = _e373;
        let _e374 = (*v_2);
        param_55 = _e374;
        let _e375 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e375;
    }
    let _e376 = local_9;
    return (vec4<f32>(_e362.x, _e362.y, _e362.z, 1f) * _e376);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6592_: bool;

    phi_6592_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e349 = unnamed_1.reflectionData[3i][0u];
        phi_6592_ = (_e349 < 0.5f);
    }
    let _e352 = phi_6592_;
    if _e352 {
        return 1f;
    }
    let _e353 = gl_FragCoord_1;
    let _e356 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e353.xy), 0i);
    return _e356.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e347 = (*ndc_1);
    uv_2 = ((_e347.xy * 0.5f) + vec2(0.5f));
    let _e353 = uv_2[1u];
    uv_2[1u] = (1f - _e353);
    let _e356 = uv_2;
    return _e356;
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
    var phi_5969_: bool;
    var phi_5976_: bool;
    var phi_5984_: bool;
    var phi_5991_: bool;
    var phi_6149_: bool;
    var phi_6170_: bool;

    let _e404 = unnamed_1.reflectionData[0i];
    settings = _e404;
    let _e407 = unnamed_1.reflectionData[1i];
    history = _e407;
    phi_5969_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e412 = unnamed_1.reflectionData[3i][1u];
        phi_5969_ = (_e412 < 0.5f);
    }
    let _e415 = phi_5969_;
    phi_5976_ = _e415;
    if !(_e415) {
        let _e418 = history[2u];
        phi_5976_ = (_e418 < 0.5f);
    }
    let _e421 = phi_5976_;
    phi_5984_ = _e421;
    if !(_e421) {
        let _e423 = (*roughness_2);
        let _e425 = history[0u];
        phi_5984_ = (_e423 >= _e425);
    }
    let _e428 = phi_5984_;
    phi_5991_ = _e428;
    if !(_e428) {
        let _e431 = settings[0u];
        phi_5991_ = (_e431 <= 0f);
    }
    let _e434 = phi_5991_;
    if _e434 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e435 = (*v_3);
    let _e437 = (*n_7);
    r_1 = reflect(-(_e435), _e437);
    let _e440 = history[0u];
    let _e443 = history[0u];
    let _e444 = (*roughness_2);
    let _e447 = r_1;
    let _e448 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e440), _e443, _e444)) * (1f - smoothstep(0.55f, 0.9f, dot(_e447, _e448))));
    let _e453 = fade;
    if (_e453 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e456 = settings[1u];
    reach_1 = _e456;
    let _e458 = settings[3u];
    thickness = _e458;
    let _e460 = settings[2u];
    steps = i32(_e460);
    let _e463 = unnamed.camera;
    let _e465 = world;
    eyeDistance = distance(_e463.xyz, _e465);
    let _e467 = world;
    let _e468 = (*n_7);
    let _e469 = eyeDistance;
    start = (_e467 + (_e468 * max(0.01f, (0.002f * _e469))));
    let _e476 = unnamed_1.reflectionMatrices[0i];
    let _e477 = start;
    origin = (_e476 * vec4<f32>(_e477.x, _e477.y, _e477.z, 1f));
    let _e485 = unnamed_1.reflectionMatrices[0i];
    let _e486 = r_1;
    along = (_e485 * vec4<f32>(_e486.x, _e486.y, _e486.z, 0f));
    let _e493 = history[1u];
    if (_e493 < 0f) {
        local_10 = 0f;
    } else {
        let _e495 = gl_FragCoord_1;
        let _e498 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e495.xy + vec2((5.588238f * _e498))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e506 = local_10;
    early = _e506;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e507 = k;
        if (_e507 <= 64i) {
            let _e509 = k;
            let _e510 = steps;
            if (_e509 > _e510) {
                break;
            }
            let _e512 = k;
            let _e514 = early;
            let _e516 = steps;
            f_1 = ((f32(_e512) - _e514) / f32(_e516));
            let _e519 = reach_1;
            let _e520 = f_1;
            let _e522 = f_1;
            t_1 = ((_e519 * _e520) * _e522);
            let _e524 = origin;
            let _e525 = along;
            let _e526 = t_1;
            clip = (_e524 + (_e525 * _e526));
            let _e530 = clip[3u];
            if (_e530 <= 0f) {
                break;
            }
            let _e532 = clip;
            let _e535 = clip[3u];
            ndc_2 = (_e532.xyz / vec3(_e535));
            let _e538 = ndc_2;
            let _e542 = any((abs(_e538.xy) > vec2<f32>(1f, 1f)));
            phi_6149_ = _e542;
            if !(_e542) {
                let _e545 = ndc_2[2u];
                phi_6149_ = (_e545 > 1f);
            }
            let _e548 = phi_6149_;
            if _e548 {
                break;
            }
            let _e549 = ndc_2;
            param_56 = _e549;
            let _e550 = historyUV_u0028_vf3_u003b((&param_56));
            let _e551 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e550, 0f);
            d_3 = _e551.x;
            let _e553 = d_3;
            let _e554 = (_e553 < 0.9999998f);
            phi_6170_ = _e554;
            if _e554 {
                let _e555 = d_3;
                let _e557 = ndc_2[2u];
                phi_6170_ = (_e555 < _e557);
            }
            let _e560 = phi_6170_;
            if _e560 {
                let _e563 = unnamed_1.reflectionMatrices[1i];
                let _e564 = ndc_2;
                let _e565 = _e564.xy;
                let _e566 = d_3;
                h_1 = (_e563 * vec4<f32>(_e565.x, _e565.y, _e566, 1f));
                let _e572 = unnamed.camera;
                let _e574 = start;
                let _e575 = r_1;
                let _e576 = t_1;
                let _e581 = unnamed.camera;
                let _e583 = h_1;
                let _e586 = h_1[3u];
                gap_1 = (distance(_e572.xyz, (_e574 + (_e575 * _e576))) - distance(_e581.xyz, (_e583.xyz / vec3(_e586))));
                let _e591 = gap_1;
                let _e592 = thickness;
                let _e593 = t_1;
                let _e594 = last_2;
                if (_e591 < (_e592 + (_e593 - _e594))) {
                    let _e598 = t_1;
                    found = _e598;
                    break;
                }
            }
            let _e599 = t_1;
            last_2 = _e599;
            continue;
        } else {
            break;
        }
        continuing {
            let _e600 = k;
            k = (_e600 + 1i);
        }
    }
    let _e602 = found;
    if (_e602 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e604 = last_2;
    lo_2 = _e604;
    let _e605 = found;
    hi_2 = _e605;
    k_1 = 0i;
    loop {
        let _e606 = k_1;
        if (_e606 < 6i) {
            let _e608 = lo_2;
            let _e609 = hi_2;
            mid = (0.5f * (_e608 + _e609));
            let _e612 = origin;
            let _e613 = along;
            let _e614 = mid;
            clip_1 = (_e612 + (_e613 * _e614));
            let _e617 = clip_1;
            let _e620 = clip_1[3u];
            ndc_3 = (_e617.xyz / vec3(_e620));
            let _e623 = ndc_3;
            param_57 = _e623;
            let _e624 = historyUV_u0028_vf3_u003b((&param_57));
            let _e625 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e624, 0f);
            d_4 = _e625.x;
            let _e627 = d_4;
            let _e629 = ndc_3[2u];
            if (_e627 < _e629) {
                let _e631 = mid;
                hi_2 = _e631;
            } else {
                let _e632 = mid;
                lo_2 = _e632;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e633 = k_1;
            k_1 = (_e633 + 1i);
        }
    }
    let _e635 = origin;
    let _e636 = along;
    let _e637 = hi_2;
    clip_2 = (_e635 + (_e636 * _e637));
    let _e640 = clip_2;
    let _e643 = clip_2[3u];
    ndc_4 = (_e640.xyz / vec3(_e643));
    let _e646 = ndc_4;
    param_58 = _e646;
    let _e647 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e647;
    let _e648 = uv_3;
    let _e649 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e648, 0f);
    d_5 = _e649.x;
    let _e651 = d_5;
    if (_e651 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e655 = unnamed_1.reflectionMatrices[1i];
    let _e656 = ndc_4;
    let _e657 = _e656.xy;
    let _e658 = d_5;
    h_2 = (_e655 * vec4<f32>(_e657.x, _e657.y, _e658, 1f));
    let _e663 = h_2;
    let _e666 = h_2[3u];
    hit_1 = (_e663.xyz / vec3(_e666));
    let _e671 = unnamed_1.reflectionMatrices[2i];
    let _e672 = hit_1;
    before = (_e671 * vec4<f32>(_e672.x, _e672.y, _e672.z, 1f));
    let _e679 = before[3u];
    if (_e679 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e681 = before;
    let _e684 = before[3u];
    previous = (_e681.xyz / vec3(_e684));
    let _e687 = previous;
    if any((abs(_e687.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e692 = previous;
    param_59 = _e692;
    let _e693 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e693;
    let _e694 = back;
    let _e695 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e694, 0f);
    pd = _e695.x;
    let _e697 = pd;
    if (_e697 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e701 = unnamed_1.reflectionMatrices[3i];
    let _e702 = previous;
    let _e703 = _e702.xy;
    let _e704 = pd;
    ph = (_e701 * vec4<f32>(_e703.x, _e703.y, _e704, 1f));
    let _e709 = thickness;
    let _e712 = unnamed.camera;
    let _e714 = hit_1;
    tolerance = max((0.5f * _e709), (0.02f * distance(_e712.xyz, _e714)));
    let _e718 = ph;
    let _e721 = ph[3u];
    let _e724 = hit_1;
    let _e726 = tolerance;
    if (distance((_e718.xyz / vec3(_e721)), _e724) > _e726) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e728 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e728));
    let _e731 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e731));
    let _e736 = back;
    let _e737 = size_2;
    let _e740 = limit;
    let _e742 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e736, (vec2(0.5f) / _e737), _e740), 0f);
    c_5 = _e742.xyz;
    let _e744 = (*roughness_2);
    let _e745 = (*roughness_2);
    let _e747 = hi_2;
    let _e750 = unnamed.camera;
    let _e752 = hit_1;
    spread = min((((_e744 * _e745) * _e747) / max(distance(_e750.xyz, _e752), 0.1f)), 0.05f);
    let _e757 = spread;
    let _e759 = size_2[1u];
    if ((_e757 * _e759) >= 1f) {
        let _e762 = spread;
        let _e764 = size_2[1u];
        let _e767 = size_2[0u];
        let _e769 = spread;
        o = vec2<f32>(((_e762 * _e764) / _e767), _e769);
        let _e771 = back;
        let _e772 = o;
        let _e774 = size_2;
        let _e777 = limit;
        let _e779 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e771 + _e772), (vec2(0.5f) / _e774), _e777), 0f);
        let _e781 = c_5;
        c_5 = (_e781 + _e779.xyz);
        let _e783 = back;
        let _e784 = o;
        let _e786 = size_2;
        let _e789 = limit;
        let _e791 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e783 - _e784), (vec2(0.5f) / _e786), _e789), 0f);
        let _e793 = c_5;
        c_5 = (_e793 + _e791.xyz);
        let _e795 = back;
        let _e797 = o[0u];
        let _e799 = o[1u];
        let _e803 = size_2;
        let _e806 = limit;
        let _e808 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e795 + vec2<f32>(_e797, -(_e799))), (vec2(0.5f) / _e803), _e806), 0f);
        let _e810 = c_5;
        c_5 = (_e810 + _e808.xyz);
        let _e812 = back;
        let _e814 = o[0u];
        let _e817 = o[1u];
        let _e820 = size_2;
        let _e823 = limit;
        let _e825 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e812 + vec2<f32>(-(_e814), _e817)), (vec2(0.5f) / _e820), _e823), 0f);
        let _e827 = c_5;
        c_5 = (_e827 + _e825.xyz);
        let _e829 = c_5;
        c_5 = (_e829 * 0.2f);
    }
    let _e832 = surfaceMode[1u];
    if (_e832 < 0.5f) {
        let _e834 = c_5;
        param_60 = _e834;
        let _e835 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e835;
    }
    let _e838 = unnamed.sun[3u];
    let _e840 = c_5;
    c_5 = (_e840 / vec3(max(_e838, 0.000001f)));
    let _e843 = uv_3;
    let _e844 = uv_3;
    let _e848 = back;
    let _e849 = back;
    edge_1 = min(min(_e843, (vec2(1f) - _e844)), min(_e848, (vec2(1f) - _e849)));
    let _e854 = fade;
    let _e856 = edge_1[0u];
    let _e858 = edge_1[1u];
    confidence = (_e854 * smoothstep(0f, 0.06f, min(_e856, _e858)));
    let _e862 = hi_2;
    let _e863 = reach_1;
    let _e867 = confidence;
    confidence = (_e867 * (1f - smoothstep(0.75f, 1f, (_e862 / _e863))));
    let _e869 = c_5;
    let _e870 = max(_e869, vec3<f32>(0f, 0f, 0f));
    let _e871 = confidence;
    let _e873 = settings[0u];
    return vec4<f32>(_e870.x, _e870.y, _e870.z, (_e871 * _e873));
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

    let _e415 = unnamed_1.localLights[0i][1u];
    intensity = _e415;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e416 = (*n_8);
    param_61 = _e416;
    let _e417 = (*v_4);
    param_62 = _e417;
    let _e418 = (*roughness_3);
    param_63 = _e418;
    let _e419 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e419;
    let _e420 = screenOcclusion_u0028_();
    let _e421 = (*ao_1);
    (*ao_1) = (_e421 * _e420);
    let _e423 = (*n_8);
    param_64 = _e423;
    let _e424 = (*v_4);
    param_65 = _e424;
    let _e425 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e425;
    let _e426 = intensity;
    if (_e426 < 0f) {
        let _e428 = baked;
        let _e431 = baked[3u];
        let _e434 = (*base_2);
        let _e436 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e428.xyz, vec3(_e431)) * _e434) * (1f - _e436));
        let _e440 = traced[3u];
        if (_e440 > 0f) {
            let _e442 = (*n_8);
            let _e443 = (*v_4);
            nv = clamp(dot(_e442, _e443), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e446 = (*roughness_3);
            let _e447 = c0_;
            let _e449 = c1_;
            q_1 = ((_e447 * _e446) + _e449);
            let _e452 = q_1[0u];
            let _e454 = q_1[0u];
            let _e456 = nv;
            let _e461 = q_1[0u];
            let _e464 = q_1[1u];
            a004_ = ((min((_e452 * _e454), exp2((-9.28f * _e456))) * _e461) + _e464);
            let _e466 = a004_;
            let _e468 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e466) + _e468.zw);
            let _e471 = traced;
            let _e474 = traced[3u];
            let _e476 = (*base_2);
            let _e477 = (*metallic_1);
            let _e481 = ab[0u];
            let _e484 = ab[1u];
            let _e488 = (*ao_1);
            (*reflection_1) = (((_e471.xyz * _e474) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e476, vec3(_e477)) * _e481) + vec3(_e484))) * _e488);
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
    f_2 = ((_e663 * _e665) + vec3(_e668));
    let _e671 = (*ao_1);
    let _e672 = prefiltered;
    let _e674 = f_2;
    (*reflection_1) = ((_e672 * _e671) * _e674);
    let _e676 = (*reflection_1);
    let _e677 = (*ao_1);
    let _e678 = irradianceOverPi;
    let _e680 = (*base_2);
    let _e682 = (*metallic_1);
    let _e685 = f_2;
    return (_e676 + ((((_e678 * _e677) * _e680) * (1f - _e682)) * (vec3(1f) - _e685)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e352 = (*areaShare);
    (*areaShare) = clamp(_e352, 0.000001f, 0.9999f);
    let _e354 = (*upright);
    let _e355 = (*upright);
    let _e357 = (*areaShare);
    if ((_e354 * _e355) > _e357) {
        let _e359 = (*upright);
        return max(_e359, 0f);
    }
    let _e361 = (*upright);
    let _e362 = (*upright);
    areaSlope = sqrt(max((1f - (_e361 * _e362)), 0.000001f));
    let _e367 = (*areaShare);
    areaCot = sqrt(((1f / _e367) - 1f));
    let _e371 = areaCot;
    let _e373 = (*upright);
    let _e375 = areaSlope;
    areaCut = clamp(((-(_e371) * _e373) / _e375), -1f, 1f);
    let _e378 = areaSlope;
    let _e379 = areaCut;
    let _e380 = areaCut;
    areaChord = (_e378 * sqrt((1f - (_e379 * _e380))));
    let _e385 = (*upright);
    let _e386 = areaCut;
    let _e389 = areaCot;
    let _e390 = areaChord;
    let _e393 = (*areaShare);
    let _e395 = areaChord;
    let _e396 = areaCot;
    areaSum = ((((_e385 * acos(_e386)) - (_e389 * _e390)) * _e393) + atan2(_e395, _e396));
    let _e399 = areaSum;
    let _e400 = (*areaShare);
    return max(0f, (_e399 / (3.1415927f * _e400)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_11: f32;

    let _e350 = (*a_2);
    let _e351 = (*b);
    areaPerp = cross(_e350, _e351);
    let _e353 = areaPerp;
    areaSine = length(_e353);
    let _e355 = areaPerp;
    let _e356 = areaSine;
    if (_e356 > 0.0001f) {
        let _e358 = areaSine;
        let _e359 = (*a_2);
        let _e360 = (*b);
        let _e363 = areaSine;
        local_11 = (atan2(_e358, dot(_e359, _e360)) / _e363);
    } else {
        local_11 = 1f;
    }
    let _e365 = local_11;
    return (_e355 * _e365);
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

    let _e362 = (*areaCenter);
    let _e363 = (*areaSide);
    let _e365 = (*areaRise);
    a_3 = normalize(((_e362 - _e363) - _e365));
    let _e368 = (*areaCenter);
    let _e369 = (*areaSide);
    let _e371 = (*areaRise);
    b_1 = normalize(((_e368 + _e369) - _e371));
    let _e374 = (*areaCenter);
    let _e375 = (*areaSide);
    let _e377 = (*areaRise);
    c_6 = normalize(((_e374 + _e375) + _e377));
    let _e380 = (*areaCenter);
    let _e381 = (*areaSide);
    let _e383 = (*areaRise);
    d_6 = normalize(((_e380 - _e381) + _e383));
    let _e386 = a_3;
    param_95 = _e386;
    let _e387 = b_1;
    param_96 = _e387;
    let _e388 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
    let _e389 = b_1;
    param_97 = _e389;
    let _e390 = c_6;
    param_98 = _e390;
    let _e391 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_97), (&param_98));
    let _e393 = c_6;
    param_99 = _e393;
    let _e394 = d_6;
    param_100 = _e394;
    let _e395 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    let _e397 = d_6;
    param_101 = _e397;
    let _e398 = a_3;
    param_102 = _e398;
    let _e399 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    total_1 = ((((_e388 + _e391) + _e395) + _e399) * 0.5f);
    let _e402 = total_1;
    let _e403 = (*areaCenter);
    if (dot(_e402, _e403) < 0f) {
        let _e406 = total_1;
        local_12 = -(_e406);
    } else {
        let _e408 = total_1;
        local_12 = _e408;
    }
    let _e409 = local_12;
    return _e409;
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

    let _e398 = (*v_5);
    let _e400 = (*n_9);
    areaMirror = reflect(-(_e398), _e400);
    let _e402 = areaMirror;
    let _e403 = (*areaFacing);
    slant_1 = dot(_e402, _e403);
    let _e405 = (*areaCenter_1);
    let _e406 = (*areaFacing);
    areaAhead = dot(_e405, _e406);
    let _e408 = slant_1;
    if (_e408 < -0.0001f) {
        let _e410 = areaAhead;
        let _e411 = slant_1;
        local_13 = (_e410 / _e411);
    } else {
        let _e413 = (*areaCenter_1);
        local_13 = (10000f * length(_e413));
    }
    let _e416 = local_13;
    reach_2 = _e416;
    let _e417 = areaMirror;
    let _e418 = reach_2;
    let _e420 = (*areaCenter_1);
    areaPoint = ((_e417 * _e418) - _e420);
    let _e422 = (*areaCenter_1);
    let _e423 = (*areaSide_1);
    let _e424 = areaPoint;
    let _e425 = (*areaSide_1);
    let _e427 = (*areaSide_1);
    let _e428 = (*areaSide_1);
    let _e434 = (*areaRise_1);
    let _e435 = areaPoint;
    let _e436 = (*areaRise_1);
    let _e438 = (*areaRise_1);
    let _e439 = (*areaRise_1);
    nearest_1 = ((_e422 + (_e423 * clamp((dot(_e424, _e425) / dot(_e427, _e428)), -1f, 1f))) + (_e434 * clamp((dot(_e435, _e436) / dot(_e438, _e439)), -1f, 1f)));
    let _e445 = nearest_1;
    l = normalize(_e445);
    let _e447 = (*v_5);
    let _e448 = l;
    param_103 = (_e447 + _e448);
    let _e450 = (*n_9);
    param_104 = _e450;
    let _e451 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    h_3 = _e451;
    let _e452 = (*n_9);
    let _e453 = l;
    nl = clamp(dot(_e452, _e453), 0f, 1f);
    let _e456 = (*n_9);
    let _e457 = (*v_5);
    nv_1 = clamp(dot(_e456, _e457), 0f, 1f);
    let _e460 = (*n_9);
    let _e461 = h_3;
    nh = clamp(dot(_e460, _e461), 0f, 1f);
    let _e464 = (*v_5);
    let _e465 = h_3;
    vh = clamp(dot(_e464, _e465), 0f, 1f);
    let _e468 = (*roughness_4);
    let _e469 = (*roughness_4);
    let _e471 = (*roughness_4);
    let _e473 = (*roughness_4);
    a2_ = (((_e468 * _e469) * _e471) * _e473);
    let _e475 = nh;
    let _e476 = nh;
    let _e479 = a2_;
    let _e480 = nh;
    let _e482 = nh;
    f_3 = ((1f - (_e475 * _e476)) + ((_e479 * _e480) * _e482));
    let _e485 = nl;
    let _e486 = nv_1;
    let _e487 = nv_1;
    let _e489 = a2_;
    let _e492 = a2_;
    let _e496 = nv_1;
    let _e497 = nl;
    let _e498 = nl;
    let _e500 = a2_;
    let _e503 = a2_;
    smith = ((_e485 * sqrt((((_e486 * _e487) * (1f - _e489)) + _e492))) + (_e496 * sqrt((((_e497 * _e498) * (1f - _e500)) + _e503))));
    let _e508 = smith;
    if (_e508 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e510 = a2_;
    let _e511 = f_3;
    let _e513 = f_3;
    let _e516 = smith;
    let _e519 = nl;
    areaLobe = (((_e510 / ((3.1415927f * _e511) * _e513)) * (0.5f / _e516)) * _e519);
    let _e521 = areaLobe;
    let _e522 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e521 * _e522), 50f))));
    let _e528 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e528);
    let _e530 = areaRough;
    if (_e530 < 1f) {
        let _e532 = (*v_5);
        let _e533 = (*n_9);
        let _e536 = (*n_9)[0u];
        if (abs(_e536) < 0.9f) {
            let _e539 = (*n_9);
            local_14 = normalize(cross(_e539, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e542 = (*n_9);
            local_14 = normalize(cross(_e542, vec3<f32>(0f, 1f, 0f)));
        }
        param_105 = cross(_e532, _e533);
        let _e545 = local_14;
        param_106 = _e545;
        let _e546 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        areaAcross = _e546;
        let _e547 = (*roughness_4);
        let _e549 = (*roughness_4);
        areaWide = ((2f * _e547) * _e549);
        let _e551 = areaWide;
        let _e552 = nv_1;
        areaNarrow = (_e551 * max(_e552, 0.05f));
        let _e555 = areaAcross;
        let _e556 = areaWide;
        let _e558 = (_e555 / vec3(_e556));
        let _e559 = areaAcross;
        let _e560 = areaMirror;
        let _e562 = areaNarrow;
        let _e564 = (cross(_e559, _e560) / vec3(_e562));
        let _e565 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e558.x, _e558.y, _e558.z), vec3<f32>(_e564.x, _e564.y, _e564.z), vec3<f32>(_e565.x, _e565.y, _e565.z)));
        let _e580 = areaSqueeze;
        let _e581 = (*areaCenter_1);
        let _e583 = areaSqueeze;
        let _e584 = (*areaSide_1);
        let _e586 = areaSqueeze;
        let _e587 = (*areaRise_1);
        param_107 = (_e580 * _e581);
        param_108 = (_e583 * _e584);
        param_109 = (_e586 * _e587);
        let _e589 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_107), (&param_108), (&param_109));
        areaGathered = _e589;
        let _e590 = areaGathered;
        areaShare_1 = length(_e590);
        let _e592 = areaSqueeze;
        let _e593 = l;
        areaToward = (_e592 * _e593);
        let _e595 = areaToward;
        let _e596 = areaToward;
        areaSpread = dot(_e595, _e596);
        let _e599 = areaToward[2u];
        let _e601 = areaWide;
        let _e603 = areaNarrow;
        let _e605 = areaSpread;
        let _e607 = areaSpread;
        areaDensity = (max(_e599, 0f) / ((((3.1415927f * _e601) * _e603) * _e605) * _e607));
        let _e610 = areaShare_1;
        if (_e610 > 0.000000001f) {
            let _e612 = areaShare_1;
            let _e615 = areaGathered[2u];
            let _e616 = areaShare_1;
            let _e618 = areaShare_1;
            param_110 = (_e615 / _e616);
            param_111 = (_e618 / 3.1415927f);
            let _e620 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
            let _e622 = areaLobe;
            let _e623 = areaDensity;
            local_15 = (((_e612 / 3.1415927f) * _e620) * min((_e622 / max(_e623, 0.000000001f)), 1.5f));
        } else {
            local_15 = 0f;
        }
        let _e628 = local_15;
        areaInLobe = _e628;
        let _e629 = areaInLobe;
        let _e630 = areaFilled;
        let _e631 = areaRough;
        areaFilled = mix(_e629, _e630, _e631);
    }
    let _e633 = vh;
    schlick = pow((1f - _e633), 5f);
    let _e636 = schlick;
    let _e640 = (*base_3);
    let _e641 = schlick;
    let _e644 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e636))), mix(_e640, vec3<f32>(1f, 1f, 1f), vec3(_e641)), vec3(_e644));
    let _e647 = areaFresnel;
    let _e648 = (*highlight);
    let _e649 = areaFilled;
    let _e652 = (*solidAngle);
    return (_e647 * (((_e648 * _e649) * 3.1415927f) / max(_e652, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_5: ptr<function, f32>) -> f32 {
    var k_2: i32;
    var before_1: f32;
    var local_16: f32;
    var local_17: f32;
    var smokeAfter: f32;
    var local_18: f32;

    let _e354 = (*at_5);
    (*at_5) = clamp(_e354, 0f, 8f);
    let _e356 = (*at_5);
    k_2 = min(i32(_e356), 7i);
    let _e359 = k_2;
    if (_e359 == 0i) {
        local_16 = 0f;
    } else {
        let _e361 = k_2;
        if (_e361 <= 4i) {
            let _e363 = k_2;
            let _e366 = (*smokeNear)[(_e363 - 1i)];
            local_17 = _e366;
        } else {
            let _e367 = k_2;
            let _e370 = (*smokeFar)[(_e367 - 5i)];
            local_17 = _e370;
        }
        let _e371 = local_17;
        local_16 = _e371;
    }
    let _e372 = local_16;
    before_1 = _e372;
    let _e373 = k_2;
    if (_e373 < 4i) {
        let _e375 = k_2;
        let _e377 = (*smokeNear)[_e375];
        local_18 = _e377;
    } else {
        let _e378 = k_2;
        let _e381 = (*smokeFar)[(_e378 - 4i)];
        local_18 = _e381;
    }
    let _e382 = local_18;
    smokeAfter = _e382;
    let _e383 = before_1;
    let _e384 = smokeAfter;
    let _e385 = (*at_5);
    let _e386 = k_2;
    return exp(-(mix(_e383, _e384, (_e385 - f32(_e386)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e346 = (*index_2);
    let _e348 = (*index_2);
    let _e352 = textureLoad(localLightDataTexture, vec2<i32>((_e346 & 255i), (_e348 >> u32(8i))), 0i);
    return _e352;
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
    var phi_2693_: bool;
    var phi_2712_: bool;

    let _e373 = unnamed_1.localLights[1i][3u];
    let _e375 = (*i_5);
    let _e379 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e373) + (3i * (_e375 - i32(_e379))));
    let _e384 = (*ray_1);
    let _e386 = smokeMore;
    param_112 = (_e386 + 1i);
    let _e388 = lightTexel_u0028_i1_u003b((&param_112));
    let _e391 = smokeMore;
    param_113 = (_e391 + 2i);
    let _e393 = lightTexel_u0028_i1_u003b((&param_113));
    at_6 = ((length(_e384) - _e388.w) * _e393.w);
    let _e396 = at_6;
    if (_e396 <= 0f) {
        return 1f;
    }
    let _e398 = (*ray_1);
    let _e400 = (*ray_1)[0u];
    let _e403 = (*ray_1)[1u];
    let _e407 = (*ray_1)[2u];
    o_1 = (_e398 / vec3(max(((abs(_e400) + abs(_e403)) + abs(_e407)), 0.000000001f)));
    let _e414 = o_1[2u];
    if (_e414 >= 0f) {
        let _e416 = o_1;
        local_19 = _e416.xy;
    } else {
        let _e418 = o_1;
        let _e424 = o_1[0u];
        let _e428 = o_1[1u];
        local_19 = ((vec2(1f) - abs(_e418.yx)) * vec2<f32>(select(-1f, 1f, (_e424 >= 0f)), select(-1f, 1f, (_e428 >= 0f))));
    }
    let _e433 = local_19;
    q_2 = _e433;
    let _e434 = q_2;
    uv_4 = ((((_e434 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e441 = uv_4;
    first_1 = floor(_e441);
    let _e443 = uv_4;
    let _e444 = first_1;
    f_4 = (_e443 - _e444);
    let _e449 = unnamed_1.smokeMap[3i][0u];
    let _e451 = (*smokeSlot);
    let _e464 = unnamed_1.smokeMap[3i][1u];
    let _e466 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e449) + (128i * (_e451 - (i32(floor((f32(_e451) / f32(2i)))) * 2i)))), (i32(_e464) + (64i * (_e466 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_10 = 0i;
    loop {
        let _e471 = n_10;
        if (_e471 < 4i) {
            let _e473 = n_10;
            let _e475 = n_10;
            smokeStep = vec2<i32>((_e473 & 1i), (_e475 >> u32(1i)));
            let _e479 = first_1;
            let _e481 = smokeStep;
            texel_1 = (vec2<i32>(_e479) + _e481);
            let _e484 = smokeStep[0u];
            if (_e484 == 1i) {
                let _e487 = f_4[0u];
                local_20 = _e487;
            } else {
                let _e489 = f_4[0u];
                local_20 = (1f - _e489);
            }
            let _e491 = local_20;
            let _e493 = smokeStep[1u];
            if (_e493 == 1i) {
                let _e496 = f_4[1u];
                local_21 = _e496;
            } else {
                let _e498 = f_4[1u];
                local_21 = (1f - _e498);
            }
            let _e500 = local_21;
            share_1 = (_e491 * _e500);
            let _e503 = texel_1[0u];
            let _e504 = (_e503 < 0i);
            phi_2693_ = _e504;
            if !(_e504) {
                let _e507 = texel_1[0u];
                phi_2693_ = (_e507 > 63i);
            }
            let _e510 = phi_2693_;
            if _e510 {
                let _e512 = texel_1[0u];
                let _e515 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e512, 0i, 63i), (63i - _e515));
            }
            let _e519 = texel_1[1u];
            let _e520 = (_e519 < 0i);
            phi_2712_ = _e520;
            if !(_e520) {
                let _e523 = texel_1[1u];
                phi_2712_ = (_e523 > 63i);
            }
            let _e526 = phi_2712_;
            if _e526 {
                let _e528 = texel_1[0u];
                let _e531 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e528), clamp(_e531, 0i, 63i));
            }
            let _e534 = origin_1;
            let _e535 = texel_1;
            texel_1 = (_e534 + (clamp(_e535, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e539 = share_1;
            let _e540 = texel_1;
            let _e541 = textureLoad(localLightDataTexture, _e540, 0i);
            let _e543 = smokeNear_1;
            smokeNear_1 = (_e543 + (_e541 * _e539));
            let _e545 = share_1;
            let _e546 = texel_1;
            let _e548 = textureLoad(localLightDataTexture, (_e546 + vec2<i32>(1i, 0i)), 0i);
            let _e550 = smokeFar_1;
            smokeFar_1 = (_e550 + (_e548 * _e545));
            continue;
        } else {
            break;
        }
        continuing {
            let _e552 = n_10;
            n_10 = (_e552 + 1i);
        }
    }
    let _e554 = smokeNear_1;
    param_114 = _e554;
    let _e555 = smokeFar_1;
    param_115 = _e555;
    let _e556 = at_6;
    param_116 = _e556;
    let _e557 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_114), (&param_115), (&param_116));
    return _e557;
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_22: f32;

    let _e347 = (*gap_2);
    if (_e347 <= 0f) {
        local_22 = 1f;
    } else {
        let _e349 = (*gap_2);
        let _e351 = lightDepth;
        local_22 = exp((-(_e349) / max(_e351, 0.000001f)));
    }
    let _e355 = local_22;
    return _e355;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e345 = lightDepth;
    return (_e345 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_7: i32;
    var param_117: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;

    let _e354 = unnamed_1.localLights[0i][0u];
    let _e357 = (*tile_1);
    at_7 = ((4i * i32(_e354)) + (4i * _e357));
    let _e360 = at_7;
    param_117 = _e360;
    let _e361 = lightTexel_u0028_i1_u003b((&param_117));
    let _e362 = at_7;
    param_118 = (_e362 + 1i);
    let _e364 = lightTexel_u0028_i1_u003b((&param_118));
    let _e365 = at_7;
    param_119 = (_e365 + 2i);
    let _e367 = lightTexel_u0028_i1_u003b((&param_119));
    let _e368 = at_7;
    param_120 = (_e368 + 3i);
    let _e370 = lightTexel_u0028_i1_u003b((&param_120));
    return mat4x4<f32>(vec4<f32>(_e361.x, _e361.y, _e361.z, _e361.w), vec4<f32>(_e364.x, _e364.y, _e364.z, _e364.w), vec4<f32>(_e367.x, _e367.y, _e367.z, _e367.w), vec4<f32>(_e370.x, _e370.y, _e370.z, _e370.w));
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
    var phi_3931_: bool;
    var phi_3942_: bool;

    let _e394 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e394));
    let _e398 = size_3[0u];
    tile_2 = vec2((_e398 / 6f));
    let _e401 = (*setting);
    slot = (i32(_e401) - 1i);
    let _e405 = size_3[1u];
    let _e407 = tile_2[1u];
    rows = i32(((_e405 / _e407) + 0.5f));
    let _e411 = (*distanceToLight);
    let _e414 = tile_2[0u];
    footprint = ((2f * _e411) / _e414);
    let _e416 = (*shadowSpread);
    let _e417 = footprint;
    footprint = (_e417 * _e416);
    let _e419 = surfaceNormal;
    param_121 = _e419;
    param_122 = vec3<f32>(0f, 1f, 0f);
    let _e420 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_121), (&param_122));
    normal = _e420;
    let _e421 = normal;
    let _e422 = (*l_1);
    nl_1 = dot(_e421, _e422);
    let _e424 = nl_1;
    if (_e424 < 0f) {
        let _e426 = normal;
        normal = -(_e426);
    }
    let _e428 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e428 > 1f));
    let _e431 = world;
    let _e432 = shadowOffset;
    let _e434 = footprint;
    let _e435 = normal;
    let _e436 = nl_1;
    let _e437 = nl_1;
    let _e443 = towardLight;
    let _e444 = (*l_1);
    receiver = ((_e431 + _e432) + (((_e435 * sqrt(max(0f, (1f - (_e436 * _e437))))) + (_e444 * _e443)) * _e434));
    let _e449 = (*spot);
    if _e449 {
        local_23 = 0i;
    } else {
        let _e450 = receiver;
        let _e451 = (*position);
        param_123 = (_e450 - _e451);
        let _e453 = pointFace_u0028_vf3_u003b((&param_123));
        local_23 = _e453;
    }
    let _e454 = local_23;
    face_3 = _e454;
    let _e455 = slot;
    let _e456 = rows;
    let _e458 = face_3;
    let _e460 = slot;
    let _e461 = rows;
    cell_2 = vec2<i32>(((_e455 / _e456) + _e458), (_e460 - (i32(floor((f32(_e460) / f32(_e461)))) * _e461)));
    let _e471 = cell_2[1u];
    let _e474 = cell_2[0u];
    param_124 = ((6i * _e471) + _e474);
    let _e476 = localShadowMatrix_u0028_i1_u003b((&param_124));
    let _e477 = receiver;
    clip_3 = (_e476 * vec4<f32>(_e477.x, _e477.y, _e477.z, 1f));
    let _e484 = clip_3[3u];
    if (_e484 <= 0f) {
        return 1f;
    }
    let _e486 = clip_3;
    let _e489 = clip_3[3u];
    p_5 = (_e486.xyz / vec3(_e489));
    let _e493 = p_5[2u];
    let _e494 = (_e493 < 0f);
    phi_3931_ = _e494;
    if !(_e494) {
        let _e497 = p_5[2u];
        phi_3931_ = (_e497 > 1f);
    }
    let _e500 = phi_3931_;
    phi_3942_ = _e500;
    if !(_e500) {
        let _e502 = p_5;
        phi_3942_ = any((abs(_e502.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e508 = phi_3942_;
    if _e508 {
        return 1f;
    }
    let _e509 = p_5;
    uv_5 = ((_e509.xy * 0.5f) + vec2(0.5f));
    let _e515 = uv_5[1u];
    uv_5[1u] = (1f - _e515);
    let _e518 = uv_5;
    let _e519 = tile_2;
    texel_2 = ((_e518 * _e519) - vec2(0.5f));
    let _e523 = texel_2;
    first_2 = (floor(_e523) + vec2(0.5f));
    let _e527 = tile_2;
    let _e528 = cell_2;
    origin_2 = (_e527 * vec2<f32>(_e528));
    let _e531 = origin_2;
    let _e532 = first_2;
    let _e533 = tile_2;
    let _e538 = size_3;
    lo_3 = ((_e531 + clamp(_e532, vec2<f32>(0.5f, 0.5f), (_e533 - vec2(0.5f)))) / _e538);
    let _e540 = origin_2;
    let _e541 = first_2;
    let _e544 = tile_2;
    let _e549 = size_3;
    hi_3 = ((_e540 + clamp((_e541 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e544 - vec2(0.5f)))) / _e549);
    let _e551 = texel_2;
    f_5 = fract(_e551);
    let _e554 = p_5[2u];
    z = (_e554 - 0.0000005f);
    let _e556 = lo_3;
    let _e557 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e556, 0f);
    let _e560 = hi_3[0u];
    let _e562 = lo_3[1u];
    let _e564 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e560, _e562), 0f);
    let _e567 = lo_3[0u];
    let _e569 = hi_3[1u];
    let _e571 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e567, _e569), 0f);
    let _e573 = hi_3;
    let _e574 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e573, 0f);
    storedDepth = vec4<f32>(_e557.x, _e564.x, _e571.x, _e574.x);
    let _e577 = entersSurface_u0028_();
    lightEnters = _e577;
    let _e578 = lightEnters;
    if _e578 {
        let _e580 = cell_2[1u];
        let _e583 = cell_2[0u];
        param_125 = ((6i * _e580) + _e583);
        let _e585 = localShadowMatrix_u0028_i1_u003b((&param_125));
        m = _e585;
        let _e588 = m[0][2u];
        let _e591 = m[1][2u];
        let _e594 = m[2][2u];
        alongZ = vec3<f32>(_e588, _e591, _e594);
        let _e598 = m[0][3u];
        let _e601 = m[1][3u];
        let _e604 = m[2][3u];
        alongW = vec3<f32>(_e598, _e601, _e604);
        let _e606 = alongZ;
        let _e607 = alongW;
        let _e609 = alongW;
        let _e610 = alongW;
        slope = (dot(_e606, _e607) / dot(_e609, _e610));
        let _e615 = m[3][2u];
        let _e616 = slope;
        let _e619 = m[3][3u];
        start_1 = (_e615 - (_e616 * _e619));
        let _e623 = clip_3[3u];
        let _e624 = start_1;
        let _e625 = storedDepth;
        let _e626 = slope;
        gap_3 = (vec4(_e623) - (vec4(_e624) / min((_e625 - vec4(_e626)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e635 = gap_3[0u];
        param_126 = _e635;
        let _e636 = pastOccluder_u0028_f1_u003b((&param_126));
        a_4 = _e636;
        let _e638 = gap_3[1u];
        param_127 = _e638;
        let _e639 = pastOccluder_u0028_f1_u003b((&param_127));
        b_2 = _e639;
        let _e641 = gap_3[2u];
        param_128 = _e641;
        let _e642 = pastOccluder_u0028_f1_u003b((&param_128));
        c_7 = _e642;
        let _e644 = gap_3[3u];
        param_129 = _e644;
        let _e645 = pastOccluder_u0028_f1_u003b((&param_129));
        d_7 = _e645;
    } else {
        let _e646 = z;
        let _e648 = storedDepth[0u];
        a_4 = step(_e646, _e648);
        let _e650 = z;
        let _e652 = storedDepth[1u];
        b_2 = step(_e650, _e652);
        let _e654 = z;
        let _e656 = storedDepth[2u];
        c_7 = step(_e654, _e656);
        let _e658 = z;
        let _e660 = storedDepth[3u];
        d_7 = step(_e658, _e660);
    }
    let _e662 = a_4;
    let _e663 = b_2;
    let _e665 = f_5[0u];
    let _e667 = c_7;
    let _e668 = d_7;
    let _e670 = f_5[0u];
    let _e673 = f_5[1u];
    let _e675 = (*setting);
    return mix(mix(mix(_e662, _e663, _e665), mix(_e667, _e668, _e670), _e673), 1f, fract(_e675));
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

    let _e369 = (*v_6);
    let _e370 = (*l_2);
    param_130 = (_e369 + _e370);
    let _e372 = (*n_11);
    param_131 = _e372;
    let _e373 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    h_4 = _e373;
    let _e374 = (*n_11);
    let _e375 = (*l_2);
    nl_2 = clamp(dot(_e374, _e375), 0f, 1f);
    let _e378 = (*n_11);
    let _e379 = (*v_6);
    nv_2 = clamp(dot(_e378, _e379), 0f, 1f);
    let _e382 = (*n_11);
    let _e383 = h_4;
    nh_1 = clamp(dot(_e382, _e383), 0f, 1f);
    let _e386 = (*v_6);
    let _e387 = h_4;
    vh_1 = clamp(dot(_e386, _e387), 0f, 1f);
    let _e390 = (*roughness_5);
    let _e391 = (*roughness_5);
    alpha = (_e390 * _e391);
    let _e393 = alpha;
    let _e394 = alpha;
    a2_1 = (_e393 * _e394);
    let _e396 = nh_1;
    let _e397 = nh_1;
    let _e400 = a2_1;
    let _e401 = nh_1;
    let _e403 = nh_1;
    f_6 = ((1f - (_e396 * _e397)) + ((_e400 * _e401) * _e403));
    let _e406 = a2_1;
    let _e407 = f_6;
    let _e409 = f_6;
    distribution = (_e406 / ((3.1415927f * _e407) * _e409));
    let _e412 = nl_2;
    let _e413 = nv_2;
    let _e414 = nv_2;
    let _e416 = a2_1;
    let _e419 = a2_1;
    let _e423 = nv_2;
    let _e424 = nl_2;
    let _e425 = nl_2;
    let _e427 = a2_1;
    let _e430 = a2_1;
    smith_1 = ((_e412 * sqrt((((_e413 * _e414) * (1f - _e416)) + _e419))) + (_e423 * sqrt((((_e424 * _e425) * (1f - _e427)) + _e430))));
    let _e435 = smith_1;
    if (_e435 > 0f) {
        let _e437 = (*highlight_1);
        let _e438 = distribution;
        let _e440 = smith_1;
        local_24 = ((_e437 * _e438) * (0.5f / _e440));
    } else {
        local_24 = 0f;
    }
    let _e443 = local_24;
    specular = _e443;
    let _e444 = vh_1;
    schlick_1 = pow((1f - _e444), 5f);
    let _e447 = (*base_4);
    let _e450 = specular;
    let _e452 = schlick_1;
    dielectric = mix((_e447 / vec3(3.1415927f)), vec3(_e450), vec3((0.04f + (0.96f * _e452))));
    let _e457 = (*base_4);
    let _e458 = schlick_1;
    let _e461 = specular;
    metal = (mix(_e457, vec3<f32>(1f, 1f, 1f), vec3(_e458)) * _e461);
    let _e463 = nl_2;
    let _e465 = dielectric;
    let _e466 = metal;
    let _e467 = (*metallic_3);
    return (mix(_e465, _e466, vec3(_e467)) * (3.1415927f * _e463));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e349 = (*scatter)[0u];
    let _e351 = (*scatter)[1u];
    let _e353 = (*scatter)[2u];
    mostScatter = max(_e349, max(_e351, _e353));
    let _e356 = (*shadow_1);
    let _e359 = mostScatter;
    let _e360 = (*scatter);
    return pow(vec3(max(_e356, 0.00001f)), clamp((vec3(_e359) / max(_e360, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e367 = (*v_7);
    let _e368 = (*l_3);
    param_132 = (_e367 + _e368);
    let _e370 = (*n_12);
    param_133 = _e370;
    let _e371 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    h_5 = _e371;
    let _e372 = (*n_12);
    let _e373 = (*l_3);
    let _e376 = (*smoothNormal);
    let _e377 = (*l_3);
    let _e380 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e372, _e373)), vec3(dot(_e376, _e377)), min((_e380 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e384 = facing_1;
    let _e385 = (*scatter_1);
    let _e387 = (*scatter_1);
    wrapLight = clamp(((_e384 + _e385) / (vec3(1f) + _e387)), vec3(0f), vec3(1f));
    let _e394 = wrapLight;
    let _e396 = (*scatter_1);
    let _e400 = (*scatter_1);
    let _e404 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e394, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e396)) * (vec3(2f) + _e400)) / (vec3(2f) + (_e404 * 2f)));
    let _e409 = (*v_7);
    let _e410 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e409, _e410), 0f, 1f)), 5f)));
    let _e417 = (*base_5);
    let _e418 = fresnel;
    let _e421 = wrapDiffuse;
    param_134 = vec3<f32>(0f, 0f, 0f);
    param_135 = 0f;
    let _e423 = (*roughness_6);
    param_136 = _e423;
    let _e424 = (*highlight_2);
    param_137 = _e424;
    let _e425 = (*n_12);
    param_138 = _e425;
    let _e426 = (*v_7);
    param_139 = _e426;
    let _e427 = (*l_3);
    param_140 = _e427;
    let _e428 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_134), (&param_135), (&param_136), (&param_137), (&param_138), (&param_139), (&param_140));
    return (((_e417 * (1f - _e418)) * _e421) + _e428);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e347 = (*width_1);
    let _e349 = (*offset);
    let _e351 = (*offset);
    let _e353 = (*width_1);
    let _e354 = (*width_1);
    return ((0.3989423f / _e347) * exp((((-0.5f * _e349) * _e351) / (_e353 * _e354))));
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

    let _e381 = (*t_2);
    let _e382 = (*l_4);
    sinL = clamp(dot(_e381, _e382), -1f, 1f);
    let _e385 = (*t_2);
    let _e386 = (*v_8);
    sinV = clamp(dot(_e385, _e386), -1f, 1f);
    let _e389 = sinV;
    let _e391 = sinL;
    cosD = cos((0.5f * abs((asin(_e389) - asin(_e391)))));
    let _e397 = (*l_4);
    let _e398 = sinL;
    let _e399 = (*t_2);
    lAcross = (_e397 - (_e399 * _e398));
    let _e402 = (*v_8);
    let _e403 = sinV;
    let _e404 = (*t_2);
    vAcross = (_e402 - (_e404 * _e403));
    let _e407 = lAcross;
    let _e408 = vAcross;
    let _e410 = lAcross;
    let _e411 = lAcross;
    let _e413 = vAcross;
    let _e414 = vAcross;
    cosPhi = (dot(_e407, _e408) * inverseSqrt(((dot(_e410, _e411) * dot(_e413, _e414)) + 0.000001f)));
    let _e420 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e420)), 0f, 1f));
    let _e425 = (*roughness_7);
    let _e426 = (*roughness_7);
    width_2 = max((_e425 * _e426), 0.03f);
    let _e431 = unnamed.drawFiber[1u];
    scaleLean = _e431;
    let _e432 = sinL;
    let _e433 = sinV;
    sinSum = (_e432 + _e433);
    let _e435 = (*v_8);
    let _e436 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e435, _e436))), 0f, 1f))), 5f);
    let _e444 = (*base_6);
    hairPigment = clamp(_e444, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e446 = (*highlight_3);
    let _e447 = sinSum;
    let _e448 = scaleLean;
    let _e451 = width_2;
    param_141 = _e451;
    param_142 = (_e447 + (2f * _e448));
    let _e452 = strandLobe_u0028_f1_u003b_f1_u003b((&param_141), (&param_142));
    let _e455 = cosHalf;
    let _e457 = grazeWeight;
    light_6 = vec3(((((_e446 * _e452) * 0.25f) * _e455) * (0.0465f + (0.9535f * _e457))));
    let _e462 = cosD;
    let _e464 = cosD;
    bentIndex = ((1.19f / _e462) + (0.36f * _e464));
    let _e467 = cosPhi;
    let _e470 = bentIndex;
    let _e473 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e467)) / _e470)) * _e473);
    let _e475 = cosD;
    let _e476 = h_6;
    let _e477 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e475 * sqrt(clamp((1f - (_e476 * _e477)), 0f, 1f)))), 5f))));
    let _e488 = hairPigment;
    let _e489 = h_6;
    let _e490 = h_6;
    let _e492 = bentIndex;
    let _e493 = bentIndex;
    let _e500 = cosD;
    passOnce = pow(_e488, vec3(((0.5f * sqrt(clamp((1f - ((_e489 * _e490) / (_e492 * _e493))), 0f, 1f))) / _e500)));
    let _e506 = unnamed.drawFiber[0u];
    let _e507 = width_2;
    let _e509 = sinSum;
    let _e510 = scaleLean;
    param_143 = (0.5f * _e507);
    param_144 = (_e509 - _e510);
    let _e512 = strandLobe_u0028_f1_u003b_f1_u003b((&param_143), (&param_144));
    let _e514 = cosPhi;
    let _e519 = passIn;
    let _e521 = passIn;
    let _e523 = passOnce;
    let _e525 = light_6;
    light_6 = (_e525 + (_e523 * ((((_e506 * _e512) * exp(((-3.65f * _e514) - 3.98f))) * _e519) * _e521)));
    let _e527 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e527)), 5f))));
    let _e534 = (*highlight_3);
    let _e535 = width_2;
    let _e537 = sinSum;
    let _e538 = scaleLean;
    param_145 = (2f * _e535);
    param_146 = (_e537 - (4f * _e538));
    let _e541 = strandLobe_u0028_f1_u003b_f1_u003b((&param_145), (&param_146));
    let _e543 = cosPhi;
    let _e548 = edge_2;
    let _e550 = edge_2;
    let _e552 = edge_2;
    let _e555 = hairPigment;
    let _e556 = cosD;
    let _e561 = light_6;
    light_6 = (_e561 + (pow(_e555, vec3((0.8f / _e556))) * (((((_e534 * _e541) * exp(((17f * _e543) - 16.78f))) * _e548) * _e550) * (1f - _e552))));
    let _e563 = vAcross;
    param_147 = _e563;
    let _e564 = (*v_8);
    param_148 = _e564;
    let _e565 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    facing_2 = _e565;
    let _e566 = facing_2;
    let _e567 = (*l_4);
    wrapLight_1 = clamp(((dot(_e566, _e567) + 1f) * 0.25f), 0f, 1f);
    let _e572 = hairPigment;
    pigmentLuma = max(dot(_e572, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e575 = hairPigment;
    let _e577 = wrapLight_1;
    let _e581 = hairPigment;
    let _e582 = pigmentLuma;
    let _e585 = (*shadow_2);
    let _e590 = light_6;
    light_6 = (_e590 + (((sqrt(_e575) * _e577) / vec3(3.1415927f)) * pow((_e581 / vec3(_e582)), vec3((1f - _e585)))));
    let _e592 = light_6;
    return (max(_e592, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e442 = (*i_6);
    let _e445 = unnamed_1.cascadeTexels[_e442];
    texel_3 = _e445;
    let _e448 = unnamed_1.cascadeView[3u];
    count_3 = _e448;
    let _e449 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e449).y);
    let _e455 = unnamed_1.cascadeSettings[1u];
    let _e456 = texel_3;
    let _e457 = size_4;
    let _e460 = size_4;
    radius = max((_e455 / (_e456 * _e457)), (1.5f / _e460));
    let _e463 = (*i_6);
    let _e466 = unnamed_1.cascadeMatrices[_e463];
    m_1 = _e466;
    let _e467 = m_1;
    let _e468 = (*p_6);
    let _e469 = (*n_13);
    let _e470 = texel_3;
    let _e473 = (_e468 + (_e469 * (1.4f * _e470)));
    c_8 = (_e467 * vec4<f32>(_e473.x, _e473.y, _e473.z, 1f));
    let _e479 = m_1;
    let _e480 = (*dpdx_);
    ex = (_e479 * vec4<f32>(_e480.x, _e480.y, _e480.z, 0f)).xyz;
    let _e487 = m_1;
    let _e488 = (*dpdy_);
    ey = (_e487 * vec4<f32>(_e488.x, _e488.y, _e488.z, 0f)).xyz;
    let _e495 = ex;
    ux = (_e495.xy * 0.5f);
    let _e498 = ey;
    uy = (_e498.xy * 0.5f);
    let _e501 = c_8;
    uv_6 = ((_e501.xy * 0.5f) + vec2(0.5f));
    let _e507 = uv_6[1u];
    uv_6[1u] = (1f - _e507);
    let _e511 = ux[1u];
    ux[1u] = -(_e511);
    let _e515 = uy[1u];
    uy[1u] = -(_e515);
    let _e519 = ux[0u];
    let _e521 = uy[1u];
    let _e524 = ux[1u];
    let _e526 = uy[0u];
    det = ((_e519 * _e521) - (_e524 * _e526));
    let _e529 = det;
    if (abs(_e529) > 0.00000000000001f) {
        let _e533 = ex[2u];
        let _e535 = uy[1u];
        let _e538 = ey[2u];
        let _e540 = ux[1u];
        let _e544 = ey[2u];
        let _e546 = ux[0u];
        let _e549 = ex[2u];
        let _e551 = uy[0u];
        let _e555 = det;
        local_25 = (vec2<f32>(((_e533 * _e535) - (_e538 * _e540)), ((_e544 * _e546) - (_e549 * _e551))) / vec2(_e555));
    } else {
        local_25 = vec2<f32>(0f, 0f);
    }
    let _e558 = local_25;
    slope_1 = _e558;
    let _e559 = radius;
    let _e561 = texel_3;
    let _e563 = size_4;
    let _e565 = (*i_6);
    let _e568 = unnamed_1.cascadeDepths[_e565];
    limit_1 = ((((4f * _e559) * _e561) * _e563) / _e568);
    let _e571 = c_8[2u];
    let _e572 = texel_3;
    let _e574 = (*i_6);
    let _e577 = unnamed_1.cascadeDepths[_e574];
    let _e580 = slope_1;
    let _e582 = size_4;
    let _e584 = limit_1;
    z_1 = ((_e571 - ((0.6f * _e572) / _e577)) - min((length(_e580) / _e582), _e584));
    let _e587 = size_4;
    lo_4 = vec2((0.5f / _e587));
    let _e590 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e590);
    v_9 = 0f;
    let _e592 = entersSurface_u0028_();
    lightEnters_1 = _e592;
    let _e593 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e593);
    let _e595 = uv_6;
    let _e596 = offset_1;
    let _e598 = lo_4;
    let _e599 = hi_4;
    q_3 = clamp((_e595 + _e596), _e598, _e599);
    let _e601 = z_1;
    let _e602 = slope_1;
    let _e603 = offset_1;
    let _e605 = limit_1;
    let _e607 = limit_1;
    plane = (_e601 + clamp(dot(_e602, _e603), -(_e605), _e607));
    let _e610 = (*i_6);
    let _e613 = q_3[0u];
    let _e615 = count_3;
    let _e618 = q_3[1u];
    let _e620 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e610) + _e613) / _e615), _e618), 0f);
    d_8 = _e620.x;
    let _e622 = lightEnters_1;
    if _e622 {
        let _e623 = plane;
        let _e624 = d_8;
        let _e626 = (*i_6);
        let _e629 = unnamed_1.cascadeDepths[_e626];
        param_149 = ((_e623 - _e624) * _e629);
        let _e631 = pastOccluder_u0028_f1_u003b((&param_149));
        local_26 = _e631;
    } else {
        let _e632 = plane;
        let _e633 = d_8;
        local_26 = step(_e632, _e633);
    }
    let _e635 = local_26;
    let _e636 = v_9;
    v_9 = (_e636 + _e635);
    let _e638 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e638);
    let _e640 = uv_6;
    let _e641 = offset_2;
    let _e643 = lo_4;
    let _e644 = hi_4;
    q_4 = clamp((_e640 + _e641), _e643, _e644);
    let _e646 = z_1;
    let _e647 = slope_1;
    let _e648 = offset_2;
    let _e650 = limit_1;
    let _e652 = limit_1;
    plane_1 = (_e646 + clamp(dot(_e647, _e648), -(_e650), _e652));
    let _e655 = (*i_6);
    let _e658 = q_4[0u];
    let _e660 = count_3;
    let _e663 = q_4[1u];
    let _e665 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e655) + _e658) / _e660), _e663), 0f);
    d_9 = _e665.x;
    let _e667 = lightEnters_1;
    if _e667 {
        let _e668 = plane_1;
        let _e669 = d_9;
        let _e671 = (*i_6);
        let _e674 = unnamed_1.cascadeDepths[_e671];
        param_150 = ((_e668 - _e669) * _e674);
        let _e676 = pastOccluder_u0028_f1_u003b((&param_150));
        local_27 = _e676;
    } else {
        let _e677 = plane_1;
        let _e678 = d_9;
        local_27 = step(_e677, _e678);
    }
    let _e680 = local_27;
    let _e681 = v_9;
    v_9 = (_e681 + _e680);
    let _e683 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e683);
    let _e685 = uv_6;
    let _e686 = offset_3;
    let _e688 = lo_4;
    let _e689 = hi_4;
    q_5 = clamp((_e685 + _e686), _e688, _e689);
    let _e691 = z_1;
    let _e692 = slope_1;
    let _e693 = offset_3;
    let _e695 = limit_1;
    let _e697 = limit_1;
    plane_2 = (_e691 + clamp(dot(_e692, _e693), -(_e695), _e697));
    let _e700 = (*i_6);
    let _e703 = q_5[0u];
    let _e705 = count_3;
    let _e708 = q_5[1u];
    let _e710 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e700) + _e703) / _e705), _e708), 0f);
    d_10 = _e710.x;
    let _e712 = lightEnters_1;
    if _e712 {
        let _e713 = plane_2;
        let _e714 = d_10;
        let _e716 = (*i_6);
        let _e719 = unnamed_1.cascadeDepths[_e716];
        param_151 = ((_e713 - _e714) * _e719);
        let _e721 = pastOccluder_u0028_f1_u003b((&param_151));
        local_28 = _e721;
    } else {
        let _e722 = plane_2;
        let _e723 = d_10;
        local_28 = step(_e722, _e723);
    }
    let _e725 = local_28;
    let _e726 = v_9;
    v_9 = (_e726 + _e725);
    let _e728 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e728);
    let _e730 = uv_6;
    let _e731 = offset_4;
    let _e733 = lo_4;
    let _e734 = hi_4;
    q_6 = clamp((_e730 + _e731), _e733, _e734);
    let _e736 = z_1;
    let _e737 = slope_1;
    let _e738 = offset_4;
    let _e740 = limit_1;
    let _e742 = limit_1;
    plane_3 = (_e736 + clamp(dot(_e737, _e738), -(_e740), _e742));
    let _e745 = (*i_6);
    let _e748 = q_6[0u];
    let _e750 = count_3;
    let _e753 = q_6[1u];
    let _e755 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e745) + _e748) / _e750), _e753), 0f);
    d_11 = _e755.x;
    let _e757 = lightEnters_1;
    if _e757 {
        let _e758 = plane_3;
        let _e759 = d_11;
        let _e761 = (*i_6);
        let _e764 = unnamed_1.cascadeDepths[_e761];
        param_152 = ((_e758 - _e759) * _e764);
        let _e766 = pastOccluder_u0028_f1_u003b((&param_152));
        local_29 = _e766;
    } else {
        let _e767 = plane_3;
        let _e768 = d_11;
        local_29 = step(_e767, _e768);
    }
    let _e770 = local_29;
    let _e771 = v_9;
    v_9 = (_e771 + _e770);
    let _e773 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e773);
    let _e775 = uv_6;
    let _e776 = offset_5;
    let _e778 = lo_4;
    let _e779 = hi_4;
    q_7 = clamp((_e775 + _e776), _e778, _e779);
    let _e781 = z_1;
    let _e782 = slope_1;
    let _e783 = offset_5;
    let _e785 = limit_1;
    let _e787 = limit_1;
    plane_4 = (_e781 + clamp(dot(_e782, _e783), -(_e785), _e787));
    let _e790 = (*i_6);
    let _e793 = q_7[0u];
    let _e795 = count_3;
    let _e798 = q_7[1u];
    let _e800 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e790) + _e793) / _e795), _e798), 0f);
    d_12 = _e800.x;
    let _e802 = lightEnters_1;
    if _e802 {
        let _e803 = plane_4;
        let _e804 = d_12;
        let _e806 = (*i_6);
        let _e809 = unnamed_1.cascadeDepths[_e806];
        param_153 = ((_e803 - _e804) * _e809);
        let _e811 = pastOccluder_u0028_f1_u003b((&param_153));
        local_30 = _e811;
    } else {
        let _e812 = plane_4;
        let _e813 = d_12;
        local_30 = step(_e812, _e813);
    }
    let _e815 = local_30;
    let _e816 = v_9;
    v_9 = (_e816 + _e815);
    let _e818 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e818);
    let _e820 = uv_6;
    let _e821 = offset_6;
    let _e823 = lo_4;
    let _e824 = hi_4;
    q_8 = clamp((_e820 + _e821), _e823, _e824);
    let _e826 = z_1;
    let _e827 = slope_1;
    let _e828 = offset_6;
    let _e830 = limit_1;
    let _e832 = limit_1;
    plane_5 = (_e826 + clamp(dot(_e827, _e828), -(_e830), _e832));
    let _e835 = (*i_6);
    let _e838 = q_8[0u];
    let _e840 = count_3;
    let _e843 = q_8[1u];
    let _e845 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e835) + _e838) / _e840), _e843), 0f);
    d_13 = _e845.x;
    let _e847 = lightEnters_1;
    if _e847 {
        let _e848 = plane_5;
        let _e849 = d_13;
        let _e851 = (*i_6);
        let _e854 = unnamed_1.cascadeDepths[_e851];
        param_154 = ((_e848 - _e849) * _e854);
        let _e856 = pastOccluder_u0028_f1_u003b((&param_154));
        local_31 = _e856;
    } else {
        let _e857 = plane_5;
        let _e858 = d_13;
        local_31 = step(_e857, _e858);
    }
    let _e860 = local_31;
    let _e861 = v_9;
    v_9 = (_e861 + _e860);
    let _e863 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e863);
    let _e865 = uv_6;
    let _e866 = offset_7;
    let _e868 = lo_4;
    let _e869 = hi_4;
    q_9 = clamp((_e865 + _e866), _e868, _e869);
    let _e871 = z_1;
    let _e872 = slope_1;
    let _e873 = offset_7;
    let _e875 = limit_1;
    let _e877 = limit_1;
    plane_6 = (_e871 + clamp(dot(_e872, _e873), -(_e875), _e877));
    let _e880 = (*i_6);
    let _e883 = q_9[0u];
    let _e885 = count_3;
    let _e888 = q_9[1u];
    let _e890 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e880) + _e883) / _e885), _e888), 0f);
    d_14 = _e890.x;
    let _e892 = lightEnters_1;
    if _e892 {
        let _e893 = plane_6;
        let _e894 = d_14;
        let _e896 = (*i_6);
        let _e899 = unnamed_1.cascadeDepths[_e896];
        param_155 = ((_e893 - _e894) * _e899);
        let _e901 = pastOccluder_u0028_f1_u003b((&param_155));
        local_32 = _e901;
    } else {
        let _e902 = plane_6;
        let _e903 = d_14;
        local_32 = step(_e902, _e903);
    }
    let _e905 = local_32;
    let _e906 = v_9;
    v_9 = (_e906 + _e905);
    let _e908 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e908);
    let _e910 = uv_6;
    let _e911 = offset_8;
    let _e913 = lo_4;
    let _e914 = hi_4;
    q_10 = clamp((_e910 + _e911), _e913, _e914);
    let _e916 = z_1;
    let _e917 = slope_1;
    let _e918 = offset_8;
    let _e920 = limit_1;
    let _e922 = limit_1;
    plane_7 = (_e916 + clamp(dot(_e917, _e918), -(_e920), _e922));
    let _e925 = (*i_6);
    let _e928 = q_10[0u];
    let _e930 = count_3;
    let _e933 = q_10[1u];
    let _e935 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e925) + _e928) / _e930), _e933), 0f);
    d_15 = _e935.x;
    let _e937 = lightEnters_1;
    if _e937 {
        let _e938 = plane_7;
        let _e939 = d_15;
        let _e941 = (*i_6);
        let _e944 = unnamed_1.cascadeDepths[_e941];
        param_156 = ((_e938 - _e939) * _e944);
        let _e946 = pastOccluder_u0028_f1_u003b((&param_156));
        local_33 = _e946;
    } else {
        let _e947 = plane_7;
        let _e948 = d_15;
        local_33 = step(_e947, _e948);
    }
    let _e950 = local_33;
    let _e951 = v_9;
    v_9 = (_e951 + _e950);
    let _e953 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e953);
    let _e955 = uv_6;
    let _e956 = offset_9;
    let _e958 = lo_4;
    let _e959 = hi_4;
    q_11 = clamp((_e955 + _e956), _e958, _e959);
    let _e961 = z_1;
    let _e962 = slope_1;
    let _e963 = offset_9;
    let _e965 = limit_1;
    let _e967 = limit_1;
    plane_8 = (_e961 + clamp(dot(_e962, _e963), -(_e965), _e967));
    let _e970 = (*i_6);
    let _e973 = q_11[0u];
    let _e975 = count_3;
    let _e978 = q_11[1u];
    let _e980 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e970) + _e973) / _e975), _e978), 0f);
    d_16 = _e980.x;
    let _e982 = lightEnters_1;
    if _e982 {
        let _e983 = plane_8;
        let _e984 = d_16;
        let _e986 = (*i_6);
        let _e989 = unnamed_1.cascadeDepths[_e986];
        param_157 = ((_e983 - _e984) * _e989);
        let _e991 = pastOccluder_u0028_f1_u003b((&param_157));
        local_34 = _e991;
    } else {
        let _e992 = plane_8;
        let _e993 = d_16;
        local_34 = step(_e992, _e993);
    }
    let _e995 = local_34;
    let _e996 = v_9;
    v_9 = (_e996 + _e995);
    let _e998 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e998);
    let _e1000 = uv_6;
    let _e1001 = offset_10;
    let _e1003 = lo_4;
    let _e1004 = hi_4;
    q_12 = clamp((_e1000 + _e1001), _e1003, _e1004);
    let _e1006 = z_1;
    let _e1007 = slope_1;
    let _e1008 = offset_10;
    let _e1010 = limit_1;
    let _e1012 = limit_1;
    plane_9 = (_e1006 + clamp(dot(_e1007, _e1008), -(_e1010), _e1012));
    let _e1015 = (*i_6);
    let _e1018 = q_12[0u];
    let _e1020 = count_3;
    let _e1023 = q_12[1u];
    let _e1025 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1015) + _e1018) / _e1020), _e1023), 0f);
    d_17 = _e1025.x;
    let _e1027 = lightEnters_1;
    if _e1027 {
        let _e1028 = plane_9;
        let _e1029 = d_17;
        let _e1031 = (*i_6);
        let _e1034 = unnamed_1.cascadeDepths[_e1031];
        param_158 = ((_e1028 - _e1029) * _e1034);
        let _e1036 = pastOccluder_u0028_f1_u003b((&param_158));
        local_35 = _e1036;
    } else {
        let _e1037 = plane_9;
        let _e1038 = d_17;
        local_35 = step(_e1037, _e1038);
    }
    let _e1040 = local_35;
    let _e1041 = v_9;
    v_9 = (_e1041 + _e1040);
    let _e1043 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1043);
    let _e1045 = uv_6;
    let _e1046 = offset_11;
    let _e1048 = lo_4;
    let _e1049 = hi_4;
    q_13 = clamp((_e1045 + _e1046), _e1048, _e1049);
    let _e1051 = z_1;
    let _e1052 = slope_1;
    let _e1053 = offset_11;
    let _e1055 = limit_1;
    let _e1057 = limit_1;
    plane_10 = (_e1051 + clamp(dot(_e1052, _e1053), -(_e1055), _e1057));
    let _e1060 = (*i_6);
    let _e1063 = q_13[0u];
    let _e1065 = count_3;
    let _e1068 = q_13[1u];
    let _e1070 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1060) + _e1063) / _e1065), _e1068), 0f);
    d_18 = _e1070.x;
    let _e1072 = lightEnters_1;
    if _e1072 {
        let _e1073 = plane_10;
        let _e1074 = d_18;
        let _e1076 = (*i_6);
        let _e1079 = unnamed_1.cascadeDepths[_e1076];
        param_159 = ((_e1073 - _e1074) * _e1079);
        let _e1081 = pastOccluder_u0028_f1_u003b((&param_159));
        local_36 = _e1081;
    } else {
        let _e1082 = plane_10;
        let _e1083 = d_18;
        local_36 = step(_e1082, _e1083);
    }
    let _e1085 = local_36;
    let _e1086 = v_9;
    v_9 = (_e1086 + _e1085);
    let _e1088 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1088);
    let _e1090 = uv_6;
    let _e1091 = offset_12;
    let _e1093 = lo_4;
    let _e1094 = hi_4;
    q_14 = clamp((_e1090 + _e1091), _e1093, _e1094);
    let _e1096 = z_1;
    let _e1097 = slope_1;
    let _e1098 = offset_12;
    let _e1100 = limit_1;
    let _e1102 = limit_1;
    plane_11 = (_e1096 + clamp(dot(_e1097, _e1098), -(_e1100), _e1102));
    let _e1105 = (*i_6);
    let _e1108 = q_14[0u];
    let _e1110 = count_3;
    let _e1113 = q_14[1u];
    let _e1115 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1105) + _e1108) / _e1110), _e1113), 0f);
    d_19 = _e1115.x;
    let _e1117 = lightEnters_1;
    if _e1117 {
        let _e1118 = plane_11;
        let _e1119 = d_19;
        let _e1121 = (*i_6);
        let _e1124 = unnamed_1.cascadeDepths[_e1121];
        param_160 = ((_e1118 - _e1119) * _e1124);
        let _e1126 = pastOccluder_u0028_f1_u003b((&param_160));
        local_37 = _e1126;
    } else {
        let _e1127 = plane_11;
        let _e1128 = d_19;
        local_37 = step(_e1127, _e1128);
    }
    let _e1130 = local_37;
    let _e1131 = v_9;
    v_9 = (_e1131 + _e1130);
    let _e1133 = v_9;
    return (_e1133 / 12f);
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

    let _e369 = (*p_7);
    let _e371 = unnamed.camera;
    let _e375 = unnamed_1.cascadeView;
    depth = dot((_e369 - _e371.xyz), _e375.xyz);
    let _e380 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e380);
    let _e384 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e384;
    i_7 = 0i;
    loop {
        let _e385 = i_7;
        if (_e385 < 4i) {
            let _e387 = i_7;
            let _e388 = count_4;
            if (_e387 >= _e388) {
                break;
            }
            let _e390 = i_7;
            let _e393 = unnamed_1.cascadeSplits[_e390];
            split = _e393;
            let _e394 = depth;
            let _e395 = split;
            if (_e394 <= _e395) {
                let _e397 = i_7;
                param_161 = _e397;
                let _e398 = (*p_7);
                param_162 = _e398;
                let _e399 = (*n_14);
                param_163 = _e399;
                let _e400 = (*dpdx_1);
                param_164 = _e400;
                let _e401 = (*dpdy_1);
                param_165 = _e401;
                let _e402 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
                v_10 = _e402;
                let _e403 = split;
                let _e404 = previous_1;
                let _e408 = unnamed_1.cascadeSettings[0u];
                band = ((_e403 - _e404) * _e408);
                let _e410 = band;
                if (_e410 > 0f) {
                    let _e412 = split;
                    let _e413 = band;
                    let _e415 = split;
                    let _e416 = depth;
                    local_38 = smoothstep((_e412 - _e413), _e415, _e416);
                } else {
                    local_38 = 0f;
                }
                let _e418 = local_38;
                f_7 = _e418;
                let _e419 = f_7;
                if (_e419 > 0f) {
                    let _e421 = v_10;
                    let _e422 = i_7;
                    let _e424 = count_4;
                    if ((_e422 + 1i) < _e424) {
                        let _e426 = i_7;
                        param_166 = (_e426 + 1i);
                        let _e428 = (*p_7);
                        param_167 = _e428;
                        let _e429 = (*n_14);
                        param_168 = _e429;
                        let _e430 = (*dpdx_1);
                        param_169 = _e430;
                        let _e431 = (*dpdy_1);
                        param_170 = _e431;
                        let _e432 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
                        local_39 = _e432;
                    } else {
                        local_39 = 1f;
                    }
                    let _e433 = local_39;
                    let _e434 = f_7;
                    v_10 = mix(_e421, _e433, _e434);
                }
                let _e436 = v_10;
                return _e436;
            }
            let _e437 = split;
            previous_1 = _e437;
            continue;
        } else {
            break;
        }
        continuing {
            let _e438 = i_7;
            i_7 = (_e438 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_20: f32;
    var local_40: f32;
    var param_171: f32;

    let _e351 = (*uv_7);
    let _e352 = textureSample(shadowMapTexture, shadowMapSampler, _e351);
    d_20 = _e352.x;
    let _e354 = entersSurface_u0028_();
    if _e354 {
        let _e355 = (*z_2);
        let _e356 = d_20;
        let _e358 = (*range_1);
        param_171 = ((_e355 - _e356) * _e358);
        let _e360 = pastOccluder_u0028_f1_u003b((&param_171));
        local_40 = _e360;
    } else {
        let _e361 = (*z_2);
        let _e362 = d_20;
        local_40 = step(_e361, _e362);
    }
    let _e364 = local_40;
    return _e364;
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
    var phi_565_: bool;
    var phi_572_: bool;

    let _e369 = (*p_8);
    let _e371 = (*p_8);
    edge_3 = min(_e369.xy, (vec2(1f) - _e371.xy));
    let _e377 = edge_3[0u];
    let _e379 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e377, _e379));
    let _e382 = fade_1;
    let _e383 = (_e382 == 0f);
    phi_565_ = _e383;
    if !(_e383) {
        let _e386 = (*p_8)[2u];
        phi_565_ = (_e386 < 0f);
    }
    let _e389 = phi_565_;
    phi_572_ = _e389;
    if !(_e389) {
        let _e392 = (*p_8)[2u];
        phi_572_ = (_e392 > 1f);
    }
    let _e395 = phi_572_;
    if _e395 {
        return 1f;
    }
    let _e396 = textureDimensions(shadowMapTexture, 0i);
    d_21 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e396)));
    let _e402 = (*p_8)[2u];
    z_3 = (_e402 - 0.00024f);
    range_2 = 0f;
    let _e407 = unnamed.drawLightProjection[0][2u];
    let _e411 = unnamed.drawLightProjection[1][2u];
    let _e415 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e407, _e411, _e415)), 0.000001f));
    let _e420 = z_3;
    param_172 = _e420;
    let _e421 = (*p_8);
    param_173 = _e421.xy;
    let _e423 = range_2;
    param_174 = _e423;
    let _e424 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_172), (&param_173), (&param_174));
    v_11 = _e424;
    let _e425 = d_21;
    a_5 = (_e425 * vec2<f32>(0.53f, 1.23f));
    let _e427 = d_21;
    b_3 = (_e427 * vec2<f32>(1.23f, -0.53f));
    let _e429 = (*p_8);
    let _e431 = a_5;
    let _e433 = z_3;
    param_175 = _e433;
    param_176 = (_e429.xy + _e431);
    let _e434 = range_2;
    param_177 = _e434;
    let _e435 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_175), (&param_176), (&param_177));
    let _e436 = (*p_8);
    let _e438 = a_5;
    let _e440 = z_3;
    param_178 = _e440;
    param_179 = (_e436.xy - _e438);
    let _e441 = range_2;
    param_180 = _e441;
    let _e442 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
    let _e444 = v_11;
    v_11 = (_e444 + (_e435 + _e442));
    let _e446 = (*p_8);
    let _e448 = b_3;
    let _e450 = z_3;
    param_181 = _e450;
    param_182 = (_e446.xy + _e448);
    let _e451 = range_2;
    param_183 = _e451;
    let _e452 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_181), (&param_182), (&param_183));
    let _e453 = (*p_8);
    let _e455 = b_3;
    let _e457 = z_3;
    param_184 = _e457;
    param_185 = (_e453.xy - _e455);
    let _e458 = range_2;
    param_186 = _e458;
    let _e459 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_184), (&param_185), (&param_186));
    let _e461 = v_11;
    v_11 = (_e461 + (_e452 + _e459));
    let _e463 = v_11;
    let _e465 = fade_1;
    return mix(1f, (_e463 * 0.2f), _e465);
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
    var phi_2408_: bool;
    var phi_2419_: bool;

    let _e366 = unnamed_1.smokeMap[3i][2u];
    if (_e366 < 0.5f) {
        return 1f;
    }
    let _e370 = unnamed_1.smokeMap[2i];
    let _e371 = (*p_9);
    at_8 = dot(_e370, vec4<f32>(_e371.x, _e371.y, _e371.z, 1f));
    let _e379 = unnamed_1.smokeMap[0i];
    let _e380 = (*p_9);
    let _e388 = unnamed_1.smokeMap[1i];
    let _e389 = (*p_9);
    uv_8 = vec2<f32>(dot(_e379, vec4<f32>(_e380.x, _e380.y, _e380.z, 1f)), dot(_e388, vec4<f32>(_e389.x, _e389.y, _e389.z, 1f)));
    let _e396 = at_8;
    let _e397 = (_e396 <= 0f);
    phi_2408_ = _e397;
    if !(_e397) {
        let _e399 = uv_8;
        phi_2408_ = any((_e399 < vec2<f32>(0f, 0f)));
    }
    let _e403 = phi_2408_;
    phi_2419_ = _e403;
    if !(_e403) {
        let _e405 = uv_8;
        let _e409 = unnamed_1.smokeMap[3i][1u];
        phi_2419_ = any((_e405 >= vec2((_e409 - 1f))));
    }
    let _e415 = phi_2419_;
    if _e415 {
        return 1f;
    }
    let _e416 = uv_8;
    a_6 = vec2<i32>(_e416);
    side_1 = vec2<i32>(2i, 1i);
    let _e421 = unnamed_1.smokeMap[3i][0u];
    let _e424 = a_6;
    let _e425 = side_1;
    corner_1 = (vec2<i32>(i32(_e421), 0i) + (_e424 * _e425));
    let _e428 = uv_8;
    let _e429 = a_6;
    f_8 = (_e428 - vec2<f32>(_e429));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_15 = 0i;
    loop {
        let _e432 = n_15;
        if (_e432 < 4i) {
            let _e434 = n_15;
            let _e436 = n_15;
            smokeStep_1 = vec2<i32>((_e434 & 1i), (_e436 >> u32(1i)));
            let _e440 = corner_1;
            let _e441 = smokeStep_1;
            let _e442 = side_1;
            texel_4 = (_e440 + (_e441 * _e442));
            let _e446 = smokeStep_1[0u];
            if (_e446 == 1i) {
                let _e449 = f_8[0u];
                local_41 = _e449;
            } else {
                let _e451 = f_8[0u];
                local_41 = (1f - _e451);
            }
            let _e453 = local_41;
            let _e455 = smokeStep_1[1u];
            if (_e455 == 1i) {
                let _e458 = f_8[1u];
                local_42 = _e458;
            } else {
                let _e460 = f_8[1u];
                local_42 = (1f - _e460);
            }
            let _e462 = local_42;
            share_2 = (_e453 * _e462);
            let _e464 = share_2;
            let _e465 = texel_4;
            let _e466 = textureLoad(localLightDataTexture, _e465, 0i);
            let _e468 = smokeNear_2;
            smokeNear_2 = (_e468 + (_e466 * _e464));
            let _e470 = share_2;
            let _e471 = texel_4;
            let _e473 = textureLoad(localLightDataTexture, (_e471 + vec2<i32>(1i, 0i)), 0i);
            let _e475 = smokeFar_2;
            smokeFar_2 = (_e475 + (_e473 * _e470));
            continue;
        } else {
            break;
        }
        continuing {
            let _e477 = n_15;
            n_15 = (_e477 + 1i);
        }
    }
    let _e479 = smokeNear_2;
    param_187 = _e479;
    let _e480 = smokeFar_2;
    param_188 = _e480;
    let _e481 = at_8;
    param_189 = _e481;
    let _e482 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_187), (&param_188), (&param_189));
    return _e482;
}

fn hash21_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e347 = (*p_10);
    a_7 = fract((_e347.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e351 = a_7;
    let _e352 = a_7;
    let _e357 = a_7;
    a_7 = (_e357 + vec3(dot(_e351, (_e352.yzx + vec3(33.33f)))));
    let _e361 = a_7[0u];
    let _e363 = a_7[1u];
    let _e366 = a_7[2u];
    return fract(((_e361 + _e363) * _e366));
}

fn noise2_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_9: vec2<f32>;
    var param_190: vec2<f32>;
    var param_191: vec2<f32>;
    var param_192: vec2<f32>;
    var param_193: vec2<f32>;

    let _e352 = (*p_11);
    q_15 = floor(_e352);
    let _e354 = (*p_11);
    f_9 = fract(_e354);
    let _e356 = f_9;
    let _e357 = f_9;
    let _e359 = f_9;
    f_9 = ((_e356 * _e357) * (vec2(3f) - (_e359 * 2f)));
    let _e364 = q_15;
    param_190 = _e364;
    let _e365 = hash21_u0028_vf2_u003b((&param_190));
    let _e366 = q_15;
    param_191 = (_e366 + vec2<f32>(1f, 0f));
    let _e368 = hash21_u0028_vf2_u003b((&param_191));
    let _e370 = f_9[0u];
    let _e372 = q_15;
    param_192 = (_e372 + vec2<f32>(0f, 1f));
    let _e374 = hash21_u0028_vf2_u003b((&param_192));
    let _e375 = q_15;
    param_193 = (_e375 + vec2<f32>(1f, 1f));
    let _e377 = hash21_u0028_vf2_u003b((&param_193));
    let _e379 = f_9[0u];
    let _e382 = f_9[1u];
    return mix(mix(_e365, _e368, _e370), mix(_e374, _e377, _e379), _e382);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_12: vec2<f32>;
    var n_16: f32;
    var param_194: vec2<f32>;
    var param_195: vec2<f32>;
    var param_196: vec2<f32>;

    let _e354 = (*xz);
    let _e355 = (*motion);
    let _e357 = (*time);
    let _e361 = (*motion)[2u];
    p_12 = ((_e354 - (_e355.xy * _e357)) / vec2(_e361));
    let _e364 = p_12;
    param_194 = _e364;
    let _e365 = noise2_u0028_vf2_u003b((&param_194));
    let _e367 = p_12;
    param_195 = ((_e367 * 2.03f) + vec2(7.1f));
    let _e371 = noise2_u0028_vf2_u003b((&param_195));
    let _e374 = p_12;
    param_196 = ((_e374 * 4.11f) + vec2(2.3f));
    let _e378 = noise2_u0028_vf2_u003b((&param_196));
    n_16 = (((0.5f * _e365) + (0.3f * _e371)) + (0.2f * _e378));
    let _e382 = (*layer_4)[2u];
    let _e386 = (*layer_4)[2u];
    let _e389 = n_16;
    return smoothstep(((1f - _e382) - 0.12f), ((1f - _e386) + 0.12f), _e389);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_13: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_197: vec2<f32>;
    var param_198: f32;
    var param_199: vec4<f32>;
    var param_200: vec4<f32>;
    var phi_2208_: bool;
    var phi_2215_: bool;
    var phi_2222_: bool;

    phi_2208_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e358 = (*layer_5)[1u];
        phi_2208_ = (_e358 <= 0f);
    }
    let _e361 = phi_2208_;
    phi_2215_ = _e361;
    if !(_e361) {
        let _e364 = (*motion_1)[3u];
        phi_2215_ = (_e364 <= 0f);
    }
    let _e367 = phi_2215_;
    phi_2222_ = _e367;
    if !(_e367) {
        let _e370 = (*l_5)[1u];
        phi_2222_ = (_e370 <= 0.01f);
    }
    let _e373 = phi_2222_;
    if _e373 {
        return 1f;
    }
    let _e375 = (*layer_5)[0u];
    let _e377 = (*layer_5)[1u];
    let _e381 = (*p_13)[1u];
    let _e384 = (*l_5)[1u];
    t_3 = (((_e375 + (0.5f * _e377)) - _e381) / _e384);
    let _e386 = t_3;
    if (_e386 <= 0f) {
        return 1f;
    }
    let _e388 = (*p_13);
    let _e390 = (*l_5);
    let _e392 = t_3;
    param_197 = (_e388.xz + (_e390.xz * _e392));
    let _e395 = (*time_1);
    param_198 = _e395;
    let _e396 = (*layer_5);
    param_199 = _e396;
    let _e397 = (*motion_1);
    param_200 = _e397;
    let _e398 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_197), (&param_198), (&param_199), (&param_200));
    let _e400 = (*layer_5)[3u];
    let _e403 = (*layer_5)[1u];
    let _e407 = (*l_5)[1u];
    depth_1 = ((((_e398 * _e400) * _e403) * 0.6f) / _e407);
    let _e409 = depth_1;
    let _e413 = (*motion_1)[3u];
    return mix(1f, exp(-(_e409)), _e413);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_17: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var clouds: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: vec4<f32>;
    var param_207: vec4<f32>;
    var param_208: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var b_4: vec3<f32>;
    var local_43: vec3<f32>;
    var lightEnters_2: bool;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var mapped: f32;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var local_44: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec2<f32>;
    var phi_2805_: bool;

    let _e392 = unnamed.sun;
    param_201 = _e392.xyz;
    param_202 = vec3<f32>(0f, 0f, 0f);
    let _e394 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_201), (&param_202));
    l_6 = _e394;
    let _e395 = world;
    param_203 = _e395;
    let _e396 = l_6;
    param_204 = _e396;
    let _e399 = unnamed.camera[3u];
    param_205 = _e399;
    let _e401 = unnamed_1.cloudLayer;
    param_206 = _e401;
    let _e403 = unnamed_1.cloudMotion;
    param_207 = _e403;
    let _e404 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207));
    clouds = _e404;
    let _e405 = world;
    let _e406 = smokeBall;
    let _e410 = smokeBall[3u];
    let _e411 = l_6;
    param_208 = ((_e405 + _e406.xyz) + (_e411 * _e410));
    let _e414 = smokeSun_u0028_vf3_u003b((&param_208));
    let _e415 = clouds;
    clouds = (_e415 * _e414);
    phi_2805_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e420 = unnamed_1.cascadeView[3u];
        phi_2805_ = (_e420 < 0.5f);
    }
    let _e423 = phi_2805_;
    if _e423 {
        let _e425 = unnamed.drawLightProjection;
        let _e426 = world;
        let _e427 = surfaceNormal;
        let _e429 = (_e426 + (_e427 * 0.022f));
        shadowCoord = (_e425 * vec4<f32>(_e429.x, _e429.y, _e429.z, 1f)).xyz;
        let _e436 = shadowCoord;
        let _e440 = ((_e436.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e440.x;
        shadowCoord[1u] = _e440.y;
        let _e445 = entersSurface_u0028_();
        if _e445 {
            let _e447 = unnamed.drawLightProjection;
            let _e448 = world;
            let _e449 = shadowOffset;
            let _e450 = (_e448 + _e449);
            param_209 = (((_e447 * vec4<f32>(_e450.x, _e450.y, _e450.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e459 = visibility_u0028_vf3_u003b((&param_209));
            let _e460 = clouds;
            return (_e459 * _e460);
        }
        let _e462 = (*through);
        if (_e462 > 0f) {
            let _e464 = shadowCoord;
            let _e466 = unnamed.drawLightProjection;
            let _e467 = l_6;
            let _e468 = (*through);
            let _e469 = (_e467 * _e468);
            param_210 = (_e464 + ((_e466 * vec4<f32>(_e469.x, _e469.y, _e469.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e478 = visibility_u0028_vf3_u003b((&param_210));
            let _e479 = clouds;
            return (_e478 * _e479);
        }
        let _e481 = shadowCoord;
        param_211 = _e481;
        let _e482 = visibility_u0028_vf3_u003b((&param_211));
        let _e483 = clouds;
        return (_e482 * _e483);
    }
    let _e485 = (*n_17);
    let _e486 = l_6;
    if (dot(_e485, _e486) < 0f) {
        let _e489 = (*n_17);
        local_43 = -(_e489);
    } else {
        let _e491 = (*n_17);
        local_43 = _e491;
    }
    let _e492 = local_43;
    b_4 = _e492;
    let _e493 = entersSurface_u0028_();
    lightEnters_2 = _e493;
    let _e494 = lightEnters_2;
    if _e494 {
        let _e495 = world;
        let _e496 = shadowOffset;
        param_212 = (_e495 + _e496);
        let _e498 = l_6;
        param_213 = _e498;
        let _e499 = (*dpdx_2);
        param_214 = _e499;
        let _e500 = (*dpdy_2);
        param_215 = _e500;
        let _e501 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_212), (&param_213), (&param_214), (&param_215));
        let _e502 = clouds;
        return (_e501 * _e502);
    }
    let _e504 = (*through);
    if (_e504 > 0f) {
        let _e506 = world;
        let _e507 = l_6;
        let _e508 = (*through);
        param_216 = (_e506 + (_e507 * _e508));
        let _e511 = b_4;
        param_217 = _e511;
        let _e512 = (*dpdx_2);
        param_218 = _e512;
        let _e513 = (*dpdy_2);
        param_219 = _e513;
        let _e514 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_216), (&param_217), (&param_218), (&param_219));
        let _e515 = clouds;
        return (_e514 * _e515);
    }
    let _e517 = world;
    param_220 = _e517;
    let _e518 = b_4;
    param_221 = _e518;
    let _e519 = (*dpdx_2);
    param_222 = _e519;
    let _e520 = (*dpdy_2);
    param_223 = _e520;
    let _e521 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_220), (&param_221), (&param_222), (&param_223));
    let _e522 = clouds;
    return (_e521 * _e522);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_234: vec2<f32>;
    var center_1: vec2<f32>;
    var param_235: vec2<f32>;
    var age: f32;
    var d_22: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_45: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e361 = layer_6;
        if (_e361 < 2i) {
            let _e363 = (*xz_1);
            let _e365 = layer_6;
            let _e368 = layer_6;
            p_14 = ((_e363 * 3.1f) + vec2<f32>((f32(_e365) * 17.3f), (f32(_e368) * 7.9f)));
            let _e373 = p_14;
            cell_3 = floor(_e373);
            let _e375 = cell_3;
            let _e376 = layer_6;
            param_234 = (_e375 + vec2((f32(_e376) * 31f)));
            let _e381 = hash21_u0028_vf2_u003b((&param_234));
            seed = _e381;
            let _e382 = cell_3;
            let _e385 = seed;
            let _e386 = cell_3;
            param_235 = (_e386 + vec2(5.7f));
            let _e389 = hash21_u0028_vf2_u003b((&param_235));
            center_1 = ((_e382 + vec2(0.25f)) + (vec2<f32>(_e385, _e389) * 0.5f));
            let _e393 = (*time_2);
            let _e395 = seed;
            age = fract(((_e393 * 1.1f) + (_e395 * 7.3f)));
            let _e399 = p_14;
            let _e400 = center_1;
            d_22 = (_e399 - _e400);
            let _e402 = d_22;
            r_3 = length(_e402);
            let _e404 = r_3;
            let _e405 = age;
            ring = (_e404 - (_e405 * 0.45f));
            let _e408 = ring;
            let _e411 = ring;
            let _e413 = ring;
            let _e418 = age;
            wave = ((sin((_e408 * 42f)) * exp(((-(_e411) * _e413) * 160f))) * (1f - _e418));
            let _e421 = r_3;
            if (_e421 > 0.0001f) {
                let _e423 = d_22;
                let _e424 = r_3;
                let _e427 = wave;
                local_45 = ((_e423 / vec2(_e424)) * _e427);
            } else {
                local_45 = vec2<f32>(0f, 0f);
            }
            let _e429 = local_45;
            let _e430 = slope_2;
            slope_2 = (_e430 + _e429);
            continue;
        } else {
            break;
        }
        continuing {
            let _e432 = layer_6;
            layer_6 = (_e432 + 1i);
        }
    }
    let _e434 = slope_2;
    return (_e434 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_236: vec3<f32>;
    var cover_2: f32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: i32;
    var wet: f32;
    var snow: f32;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_243: vec2<f32>;
    var param_244: vec2<f32>;
    var param_245: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_46: vec2<f32>;
    var param_246: vec2<f32>;
    var param_247: f32;
    var level: f32;
    var lying: f32;
    var param_248: vec2<f32>;

    let _e379 = world;
    param_236 = _e379;
    let _e380 = shelterCover_u0028_vf3_u003b((&param_236));
    boxes = _e380;
    let _e381 = boxes;
    let _e382 = world;
    param_237 = _e382;
    let _e383 = (*geometric);
    param_238 = _e383;
    param_239 = 0i;
    let _e384 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_237), (&param_238), (&param_239));
    cover_2 = max(_e381, _e384);
    let _e389 = unnamed_1.weatherData[0i][0u];
    let _e393 = unnamed_1.weatherData[1i][0u];
    let _e394 = cover_2;
    wet = mix(_e389, _e393, _e394);
    snow = 0f;
    let _e399 = unnamed_1.weatherData[0i][2u];
    let _e403 = unnamed_1.weatherData[1i][1u];
    if ((_e399 + _e403) > 0f) {
        let _e409 = unnamed_1.weatherData[0i][2u];
        let _e413 = unnamed_1.weatherData[1i][1u];
        let _e414 = boxes;
        let _e415 = world;
        param_240 = _e415;
        let _e416 = (*geometric);
        param_241 = _e416;
        param_242 = 1i;
        let _e417 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_240), (&param_241), (&param_242));
        snow = mix(_e409, _e413, max(_e414, _e417));
    }
    let _e423 = unnamed_1.weatherData[0i][1u];
    let _e424 = cover_2;
    puddles = (_e423 * (1f - _e424));
    let _e430 = unnamed_1.weatherData[20i][3u];
    let _e431 = cover_2;
    rings = (_e430 * (1f - _e431));
    let _e435 = (*geometric)[1u];
    up = clamp(_e435, 0f, 1f);
    let _e437 = world;
    let _e442 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e437.xz / vec2(max(_e442, 0.001f)));
    let _e446 = xz_2;
    param_243 = _e446;
    let _e447 = noise2_u0028_vf2_u003b((&param_243));
    let _e449 = xz_2;
    param_244 = ((_e449 * 2.7f) + vec2(3.1f));
    let _e453 = noise2_u0028_vf2_u003b((&param_244));
    let _e456 = xz_2;
    param_245 = ((_e456 * 7.3f) + vec2(1.7f));
    let _e460 = noise2_u0028_vf2_u003b((&param_245));
    pattern = (((0.62f * _e447) + (0.26f * _e453)) + (0.12f * _e460));
    let _e463 = wet;
    if (_e463 > 0f) {
        let _e465 = wet;
        let _e466 = up;
        let _e470 = pattern;
        w_1 = ((_e465 * (0.45f + (0.55f * _e466))) * (0.85f + (0.3f * _e470)));
        let _e474 = w_1;
        w_1 = clamp(_e474, 0f, 1f);
        let _e476 = w_1;
        let _e478 = (*metallic_4);
        let _e482 = (*base_7);
        (*base_7) = (_e482 * (1f - ((0.5f * _e476) * (1f - _e478))));
        let _e484 = (*roughness_8);
        let _e485 = (*roughness_8);
        let _e487 = w_1;
        (*roughness_8) = mix(_e484, min(_e485, 0.12f), _e487);
    }
    let _e489 = puddles;
    let _e491 = up;
    if ((_e489 > 0f) && (_e491 > 0.9f)) {
        let _e494 = puddles;
        let _e497 = puddles;
        let _e500 = pattern;
        let _e503 = up;
        water = (smoothstep(((1f - _e494) - 0.04f), ((1f - _e497) + 0.04f), (1f - _e500)) * smoothstep(0.9f, 0.97f, _e503));
        let _e506 = water;
        let _e508 = (*metallic_4);
        let _e512 = (*base_7);
        (*base_7) = (_e512 * (1f - ((0.35f * _e506) * (1f - _e508))));
        let _e514 = (*metallic_4);
        let _e515 = water;
        (*metallic_4) = mix(_e514, 0f, _e515);
        let _e517 = (*roughness_8);
        let _e518 = water;
        (*roughness_8) = mix(_e517, 0.02f, _e518);
        let _e520 = (*ao_2);
        let _e521 = water;
        (*ao_2) = mix(_e520, 1f, _e521);
        let _e523 = rings;
        if (_e523 > 0f) {
            let _e525 = rings;
            let _e526 = world;
            param_246 = _e526.xz;
            let _e530 = unnamed.camera[3u];
            param_247 = _e530;
            let _e531 = ripples_u0028_vf2_u003b_f1_u003b((&param_246), (&param_247));
            local_46 = (_e531 * _e525);
        } else {
            local_46 = vec2<f32>(0f, 0f);
        }
        let _e533 = local_46;
        slope_3 = _e533;
        let _e534 = (*n_18);
        let _e536 = slope_3[0u];
        let _e539 = slope_3[1u];
        let _e543 = water;
        (*n_18) = normalize(mix(_e534, normalize(vec3<f32>(-(_e536), 1f, -(_e539))), vec3(_e543)));
    }
    let _e547 = snow;
    if (_e547 > 0f) {
        let _e549 = up;
        level = smoothstep(0.1f, 0.7f, _e549);
        let _e551 = level;
        let _e552 = snow;
        let _e555 = snow;
        let _e558 = pattern;
        let _e561 = world;
        param_248 = (_e561.xz * 9.1f);
        let _e564 = noise2_u0028_vf2_u003b((&param_248));
        lying = (_e551 * smoothstep(((1f - _e552) - 0.1f), ((1f - _e555) + 0.1f), ((1f - (0.5f * _e558)) - (0.5f * _e564))));
        let _e569 = lying;
        snowCover = _e569;
        let _e570 = (*base_7);
        let _e571 = lying;
        (*base_7) = mix(_e570, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e571));
        let _e574 = (*metallic_4);
        let _e575 = lying;
        (*metallic_4) = mix(_e574, 0f, _e575);
        let _e577 = (*roughness_8);
        let _e578 = lying;
        (*roughness_8) = mix(_e577, 0.7f, _e578);
        let _e580 = (*ao_2);
        let _e581 = lying;
        (*ao_2) = mix(_e580, 1f, _e581);
        let _e583 = (*n_18);
        let _e584 = (*geometric);
        let _e585 = lying;
        (*n_18) = normalize(mix(_e583, _e584, vec3(_e585)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;

    let _e352 = coord;
    let _e353 = dpdx(_e352);
    uvX = _e353;
    let _e354 = coord;
    let _e355 = dpdy(_e354);
    uvY = _e355;
    let _e357 = uvX[0u];
    let _e359 = uvY[1u];
    let _e362 = uvX[1u];
    let _e364 = uvY[0u];
    det_1 = ((_e357 * _e359) - (_e362 * _e364));
    let _e367 = (*dpdy_3);
    let _e369 = uvX[0u];
    let _e371 = (*dpdx_3);
    let _e373 = uvY[0u];
    let _e376 = det_1;
    param_249 = (((_e367 * _e369) - (_e371 * _e373)) * select(1f, -1f, (_e376 < 0f)));
    param_250 = vec3<f32>(0f, 1f, 0f);
    let _e380 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_249), (&param_250));
    return _e380;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_19: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_47: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;

    let _e360 = world;
    let _e361 = dpdx(_e360);
    dx = _e361;
    let _e362 = world;
    let _e363 = dpdy(_e362);
    dy = _e363;
    let _e364 = coord;
    let _e365 = dpdx(_e364);
    uvX_1 = _e365;
    let _e366 = coord;
    let _e367 = dpdy(_e366);
    uvY_1 = _e367;
    let _e369 = uvX_1[0u];
    let _e371 = uvY_1[1u];
    let _e374 = uvX_1[1u];
    let _e376 = uvY_1[0u];
    det_2 = ((_e369 * _e371) - (_e374 * _e376));
    let _e379 = det_2;
    let _e380 = det_2;
    let _e382 = uvX_1;
    let _e383 = uvX_1;
    let _e386 = uvY_1;
    let _e387 = uvY_1;
    if ((_e379 * _e380) <= ((0.0000000001f * dot(_e382, _e383)) * dot(_e386, _e387))) {
        let _e391 = (*n_19);
        return _e391;
    }
    let _e392 = dx;
    let _e394 = uvY_1[1u];
    let _e396 = dy;
    let _e398 = uvX_1[1u];
    let _e401 = det_2;
    du = (((_e392 * _e394) - (_e396 * _e398)) * sign(_e401));
    let _e404 = dy;
    let _e406 = uvX_1[0u];
    let _e408 = dx;
    let _e410 = uvY_1[0u];
    let _e413 = det_2;
    dv = (((_e404 * _e406) - (_e408 * _e410)) * sign(_e413));
    let _e416 = du;
    let _e417 = (*n_19);
    let _e418 = (*n_19);
    let _e419 = du;
    tangent = (_e416 - (_e417 * dot(_e418, _e419)));
    let _e423 = tangent;
    let _e424 = tangent;
    let _e426 = du;
    let _e427 = du;
    if (dot(_e423, _e424) <= (0.0000000001f * dot(_e426, _e427))) {
        let _e431 = (*n_19);
        return _e431;
    }
    let _e432 = tangent;
    tangent = normalize(_e432);
    let _e434 = (*n_19);
    let _e435 = tangent;
    bitangent = cross(_e434, _e435);
    let _e437 = bitangent;
    let _e438 = dv;
    handedness = dot(_e437, _e438);
    let _e440 = handedness;
    let _e441 = handedness;
    let _e443 = dv;
    let _e444 = dv;
    if ((_e440 * _e441) <= (0.0000000001f * dot(_e443, _e444))) {
        let _e448 = (*n_19);
        return _e448;
    }
    let _e449 = (*sampleRGB);
    local_47 = ((_e449 * 2f) - vec3(1f));
    let _e455 = unnamed.emissionNormal[3u];
    let _e456 = local_47;
    let _e458 = (_e456.xy * _e455);
    local_47[0u] = _e458.x;
    local_47[1u] = _e458.y;
    let _e463 = tangent;
    let _e465 = local_47[0u];
    let _e467 = bitangent;
    let _e468 = handedness;
    let _e472 = local_47[1u];
    let _e475 = (*n_19);
    let _e477 = local_47[2u];
    param_251 = (((_e463 * _e465) + ((_e467 * sign(_e468)) * _e472)) + (_e475 * _e477));
    let _e480 = (*n_19);
    param_252 = _e480;
    let _e481 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
    return _e481;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_48: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: f32;
    var param_267: f32;
    var param_268: f32;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var l_7: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var local_49: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var local_50: f32;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec2<f32>;
    var param_287: f32;
    var param_288: vec3<f32>;
    var param_289: f32;
    var param_290: f32;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: f32;
    var param_295: vec3<f32>;
    var param_296: f32;
    var param_297: f32;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: f32;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: f32;
    var param_307: f32;
    var param_308: f32;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var first_3: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_51: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_312: i32;
    var entry: vec2<f32>;
    var local_52: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_8: i32;
    var param_313: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_314: i32;
    var intensity_1: vec4<f32>;
    var param_315: i32;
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
    var param_316: i32;
    var param_317: i32;
    var param_318: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_319: i32;
    var settings_1: vec4<f32>;
    var param_320: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_321: f32;
    var param_322: bool;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: f32;
    var param_326: f32;
    var param_327: i32;
    var param_328: i32;
    var param_329: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_333: f32;
    var param_334: f32;
    var param_335: vec3<f32>;
    var param_336: f32;
    var param_337: f32;
    var param_338: f32;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: f32;
    var param_348: f32;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: f32;
    var param_353: vec3<f32>;
    var param_354: f32;
    var param_355: f32;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var param_361: f32;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: f32;
    var param_366: f32;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_53: f32;
    var reflection_2: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: f32;
    var param_372: f32;
    var param_373: f32;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: f32;
    var param_379: f32;
    var param_380: f32;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: f32;
    var param_386: f32;
    var param_387: vec3<f32>;
    var view_1: i32;
    var param_388: i32;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: vec3<f32>;
    var param_393: vec3<f32>;
    var param_394: vec3<f32>;
    var param_395: f32;
    var radiance: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var phi_7821_: bool;
    var phi_7877_: bool;
    var phi_7982_: bool;
    var phi_7990_: bool;
    var phi_8002_: bool;
    var phi_8017_: bool;

    let _e578 = unnamed.baseFactor;
    let _e579 = albedo;
    base_8 = (_e578 * _e579);
    let _e582 = unnamed.emissionNormal;
    emission = _e582.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e584 = surfaceNormal;
    param_253 = _e584;
    param_254 = vec3<f32>(0f, 1f, 0f);
    let _e585 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
    n_20 = _e585;
    let _e586 = cardWorld_1;
    let _e587 = dpdx(_e586);
    dpdx_4 = _e587;
    let _e588 = cardWorld_1;
    let _e589 = dpdy(_e588);
    dpdy_4 = _e589;
    let _e591 = gl_FragCoord_1[2u];
    let _e592 = dpdx(_e591);
    let _e594 = gl_FragCoord_1[2u];
    let _e595 = dpdy(_e594);
    depthSlope_1 = vec2<f32>(_e592, _e595);
    let _e598 = metalRoughOcclusion[3u];
    if (_e598 > 0.5f) {
        let _e600 = mapRegion;
        tile_3 = (_e600.zw * 0.5f);
        let _e603 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e603)));
        let _e608 = mapRegion;
        let _e610 = coord;
        let _e611 = tile_3;
        let _e613 = edge_4;
        let _e614 = edge_4;
        let _e615 = tile_3;
        let _e616 = edge_4;
        uv_9 = (_e608.xy + clamp((_e610 * _e611), _e613, max(_e614, (_e615 - _e616))));
        let _e621 = uv_9;
        let _e622 = textureSample(atlasTexture, atlasSampler, _e621);
        colorMap = _e622;
        let _e623 = colorMap;
        param_255 = _e623.xyz;
        let _e625 = srgbToLinear_u0028_vf3_u003b((&param_255));
        let _e627 = colorMap[3u];
        let _e632 = base_8;
        base_8 = (_e632 * vec4<f32>(_e625.x, _e625.y, _e625.z, _e627));
        let _e634 = uv_9;
        let _e636 = tile_3[0u];
        let _e639 = textureSample(atlasTexture, atlasSampler, (_e634 + vec2<f32>(_e636, 0f)));
        let _e640 = n_20;
        param_256 = _e640;
        param_257 = _e639.xyz;
        let _e642 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_256), (&param_257));
        n_20 = _e642;
        let _e643 = uv_9;
        let _e645 = tile_3[1u];
        let _e648 = textureSample(atlasTexture, atlasSampler, (_e643 + vec2<f32>(0f, _e645)));
        orm = _e648.xyz;
        let _e650 = uv_9;
        let _e651 = tile_3;
        let _e653 = textureSample(atlasTexture, atlasSampler, (_e650 + _e651));
        param_258 = _e653.xyz;
        let _e655 = srgbToLinear_u0028_vf3_u003b((&param_258));
        let _e656 = emission;
        emission = (_e656 * _e655);
    }
    let _e658 = bakedMaterial;
    orm = _e658.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e662 = unnamed.drawFiber[3u];
    isStrand = (_e662 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e664 = isStrand;
    if _e664 {
        let _e667 = unnamed.drawFiber[3u];
        if (_e667 > 1.5f) {
            let _e669 = surfaceNormal;
            param_259 = _e669;
            param_260 = vec3<f32>(0f, 1f, 0f);
            let _e670 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_259), (&param_260));
            local_48 = _e670;
        } else {
            let _e671 = dpdx_4;
            param_261 = _e671;
            let _e672 = dpdy_4;
            param_262 = _e672;
            let _e673 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_261), (&param_262));
            local_48 = _e673;
        }
        let _e674 = local_48;
        strand = _e674;
    }
    let _e676 = unnamed.drawScatter;
    scatter_2 = _e676.xyz;
    let _e679 = metalRoughOcclusion[0u];
    let _e681 = orm[2u];
    metallic_5 = clamp((_e679 * _e681), 0f, 1f);
    let _e685 = metalRoughOcclusion[1u];
    let _e687 = orm[1u];
    roughness_9 = clamp((_e685 * _e687), 0.045f, 1f);
    let _e691 = orm[0u];
    let _e693 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e691, _e693);
    let _e696 = unnamed.drawThin;
    thin = _e696.xyz;
    let _e699 = bakedMaterial[3u];
    let _e700 = thin;
    thin = (_e700 * _e699);
    let _e705 = unnamed_1.weatherData[1i][3u];
    let _e706 = (_e705 > 0f);
    phi_7821_ = _e706;
    if !(_e706) {
        let _e710 = unnamed_1.weatherData[0i];
        let _e713 = unnamed_1.weatherData[0i];
        let _e718 = unnamed_1.weatherData[1i][0u];
        let _e723 = unnamed_1.weatherData[1i][1u];
        phi_7821_ = (((dot(_e710, _e713) + _e718) + _e723) > 0f);
    }
    let _e727 = phi_7821_;
    weather = _e727;
    if NO_WEATHER {
        weather = false;
    }
    let _e728 = weather;
    if _e728 {
        let _e729 = base_8;
        b_5 = _e729.xyz;
        let _e731 = surfaceNormal;
        param_263 = _e731;
        param_264 = vec3<f32>(0f, 1f, 0f);
        let _e732 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_263), (&param_264));
        let _e733 = b_5;
        param_265 = _e733;
        let _e734 = metallic_5;
        param_266 = _e734;
        let _e735 = roughness_9;
        param_267 = _e735;
        let _e736 = ao_3;
        param_268 = _e736;
        let _e737 = n_20;
        param_269 = _e737;
        param_270 = _e732;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_265), (&param_266), (&param_267), (&param_268), (&param_269), (&param_270));
        let _e738 = param_265;
        b_5 = _e738;
        let _e739 = param_266;
        metallic_5 = _e739;
        let _e740 = param_267;
        roughness_9 = _e740;
        let _e741 = param_268;
        ao_3 = _e741;
        let _e742 = param_269;
        n_20 = _e742;
        let _e743 = b_5;
        base_8[0u] = _e743.x;
        base_8[1u] = _e743.y;
        base_8[2u] = _e743.z;
    }
    let _e750 = base_8;
    shadedBase = _e750.xyz;
    let _e752 = metallic_5;
    let _e754 = snowCover;
    let _e757 = scatter_2;
    scatter_2 = (_e757 * ((1f - _e752) * (1f - _e754)));
    let _e761 = unnamed.drawScatter[3u];
    let _e762 = (_e761 > 0f);
    phi_7877_ = _e762;
    if _e762 {
        let _e763 = scatter_2;
        phi_7877_ = any((_e763 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e767 = phi_7877_;
    isSoft = _e767;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e768 = surfaceNormal;
    param_271 = _e768;
    let _e769 = n_20;
    param_272 = _e769;
    let _e770 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
    smoothNormal_1 = _e770;
    let _e771 = snowCover;
    if (_e771 > 0.5f) {
        isStrand = false;
    }
    let _e773 = isSoft;
    if _e773 {
        let _e776 = unnamed.drawScatter[3u];
        lightDepth = _e776;
        let _e777 = smoothNormal_1;
        let _e780 = unnamed.drawScatter[3u];
        shadowOffset = (_e777 * _e780);
    }
    let _e782 = isStrand;
    if _e782 {
        isSoft = false;
        let _e785 = unnamed.drawFiber[2u];
        lightDepth = _e785;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e786 = metallic_5;
    let _e788 = snowCover;
    let _e791 = thin;
    thin = (_e791 * ((1f - _e786) * (1f - _e788)));
    let _e793 = thin;
    translucent = any((_e793 > vec3<f32>(0f, 0f, 0f)));
    let _e796 = shadedBase;
    let _e797 = thin;
    let _e802 = shadedBase;
    shadedBase = (_e802 / max(vec3<f32>(1f, 1f, 1f), (_e796 * (vec3(1f) + _e797))));
    let _e804 = shadedBase;
    let _e805 = thin;
    farBase = (_e804 * _e805);
    let _e808 = unnamed.camera;
    let _e810 = world;
    param_273 = (_e808.xyz - _e810);
    let _e812 = n_20;
    param_274 = _e812;
    let _e813 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
    v_12 = _e813;
    let _e815 = unnamed.sun;
    param_275 = _e815.xyz;
    param_276 = vec3<f32>(0f, 0f, 0f);
    let _e817 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_275), (&param_276));
    l_7 = _e817;
    let _e818 = isStrand;
    if _e818 {
        let _e821 = unnamed.drawFiber[3u];
        if (_e821 > 1.5f) {
            let _e823 = strand;
            let _e824 = v_12;
            param_277 = (_e823 + (_e824 * 0.5f));
            let _e827 = strand;
            param_278 = _e827;
            let _e828 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_277), (&param_278));
            local_49 = _e828;
        } else {
            let _e829 = v_12;
            let _e830 = strand;
            let _e831 = v_12;
            let _e832 = strand;
            param_279 = (_e829 - (_e830 * dot(_e831, _e832)));
            let _e836 = n_20;
            param_280 = _e836;
            let _e837 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_279), (&param_280));
            local_49 = _e837;
        }
        let _e838 = local_49;
        n_20 = _e838;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7982_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e842 = unnamed_1.cascadeView[3u];
        phi_7982_ = (_e842 < 0.5f);
    }
    let _e845 = phi_7982_;
    phi_7990_ = _e845;
    if !(_e845) {
        let _e847 = n_20;
        let _e848 = l_7;
        phi_7990_ = (dot(_e847, _e848) > 0f);
    }
    let _e852 = phi_7990_;
    let _e853 = translucent;
    let _e855 = isSoft;
    let _e857 = isStrand;
    let _e858 = (((_e852 || _e853) || _e855) || _e857);
    phi_8002_ = _e858;
    if !(_e858) {
        let _e860 = debugView_u0028_();
        phi_8002_ = (_e860 == 9i);
    }
    let _e863 = phi_8002_;
    if _e863 {
        let _e864 = surfaceNormal;
        param_281 = _e864;
        let _e865 = n_20;
        param_282 = _e865;
        let _e866 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_281), (&param_282));
        let _e867 = translucent;
        phi_8017_ = _e867;
        if _e867 {
            let _e868 = n_20;
            let _e869 = l_7;
            phi_8017_ = (dot(_e868, _e869) < 0f);
        }
        let _e873 = phi_8017_;
        if _e873 {
            let _e876 = unnamed.drawThin[3u];
            local_50 = _e876;
        } else {
            local_50 = 0f;
        }
        param_283 = _e866;
        let _e877 = dpdx_4;
        param_284 = _e877;
        let _e878 = dpdy_4;
        param_285 = _e878;
        let _e879 = depthSlope_1;
        param_286 = _e879;
        let _e880 = local_50;
        param_287 = _e880;
        let _e881 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_283), (&param_284), (&param_285), (&param_286), (&param_287));
        shadow_3 = _e881;
        let _e882 = shadow_3;
        if (_e882 > 0f) {
            let _e884 = isStrand;
            if _e884 {
                let _e885 = shadedBase;
                param_288 = _e885;
                let _e886 = roughness_9;
                param_289 = _e886;
                param_290 = 1f;
                let _e887 = strand;
                param_291 = _e887;
                let _e888 = v_12;
                param_292 = _e888;
                let _e889 = l_7;
                param_293 = _e889;
                let _e890 = shadow_3;
                param_294 = _e890;
                let _e891 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293), (&param_294));
                direct_1 = _e891;
            } else {
                let _e892 = isSoft;
                if _e892 {
                    let _e893 = shadedBase;
                    param_295 = _e893;
                    let _e894 = roughness_9;
                    param_296 = _e894;
                    param_297 = 1f;
                    let _e895 = scatter_2;
                    param_298 = _e895;
                    let _e896 = n_20;
                    param_299 = _e896;
                    let _e897 = smoothNormal_1;
                    param_300 = _e897;
                    let _e898 = v_12;
                    param_301 = _e898;
                    let _e899 = l_7;
                    param_302 = _e899;
                    let _e900 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_295), (&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302));
                    let _e901 = shadow_3;
                    param_303 = _e901;
                    let _e902 = scatter_2;
                    param_304 = _e902;
                    let _e903 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_303), (&param_304));
                    let _e904 = shadow_3;
                    direct_1 = (_e900 * (_e903 / vec3(_e904)));
                } else {
                    let _e908 = shadedBase;
                    param_305 = _e908;
                    let _e909 = metallic_5;
                    param_306 = _e909;
                    let _e910 = roughness_9;
                    param_307 = _e910;
                    param_308 = 1f;
                    let _e911 = n_20;
                    param_309 = _e911;
                    let _e912 = v_12;
                    param_310 = _e912;
                    let _e913 = l_7;
                    param_311 = _e913;
                    let _e914 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310), (&param_311));
                    direct_1 = _e914;
                }
            }
            let _e915 = translucent;
            if _e915 {
                let _e916 = farBase;
                let _e917 = n_20;
                let _e918 = l_7;
                let _e924 = direct_1;
                direct_1 = (_e924 + (_e916 * (0.96f * max(-(dot(_e917, _e918)), 0f))));
            }
            let _e928 = unnamed_1.skyLight[0i];
            let _e930 = shadow_3;
            let _e932 = direct_1;
            direct_1 = (_e932 * (_e928.xyz * _e930));
        }
    }
    first_3 = 0i;
    count_5 = 0i;
    let _e937 = unnamed_1.localLights[0i][0u];
    clustered = (_e937 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e939 = clustered;
    if _e939 {
        let _e942 = unnamed_1.localLights[1i];
        grid_3 = _e942;
        let _e945 = unnamed_1.localLights[2i];
        slices = _e945;
        let _e946 = screenPosition;
        let _e949 = screenPosition[2u];
        ndc_5 = (_e946.xy / vec2(_e949));
        let _e952 = ndc_5;
        let _e956 = grid_3;
        let _e960 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e952 * 0.5f) + vec2(0.5f)) * _e956.xy)), vec2<f32>(0f, 0f), (_e960.xy - vec2(1f))));
        let _e966 = world;
        let _e968 = unnamed.camera;
        range_3 = length((_e966 - _e968.xyz));
        let _e972 = range_3;
        let _e974 = slices[0u];
        if (_e972 <= _e974) {
            local_51 = 0i;
        } else {
            let _e976 = range_3;
            let _e978 = slices[0u];
            let _e982 = slices[1u];
            local_51 = i32(floor((log((_e976 / _e978)) * _e982)));
        }
        let _e986 = local_51;
        slice = _e986;
        let _e987 = slice;
        let _e989 = grid_3[2u];
        if (_e987 < i32(_e989)) {
            let _e992 = slice;
            let _e994 = grid_3[1u];
            let _e998 = tile_4[1u];
            let _e1001 = grid_3[0u];
            let _e1005 = tile_4[0u];
            cluster = ((((_e992 * i32(_e994)) + _e998) * i32(_e1001)) + _e1005);
            let _e1008 = grid_3[3u];
            let _e1010 = cluster;
            param_312 = (i32(_e1008) + (_e1010 / 2i));
            let _e1013 = lightTexel_u0028_i1_u003b((&param_312));
            ranges = _e1013;
            let _e1014 = cluster;
            if ((_e1014 & 1i) == 0i) {
                let _e1017 = ranges;
                local_52 = _e1017.xy;
            } else {
                let _e1019 = ranges;
                local_52 = _e1019.zw;
            }
            let _e1021 = local_52;
            entry = _e1021;
            let _e1023 = entry[0u];
            first_3 = i32(_e1023);
            let _e1026 = entry[1u];
            count_5 = i32(_e1026);
        }
    }
    k_3 = 0i;
    loop {
        let _e1028 = k_3;
        let _e1029 = count_5;
        if (_e1028 < _e1029) {
            let _e1031 = first_3;
            let _e1032 = k_3;
            item = (_e1031 + _e1032);
            let _e1037 = unnamed_1.localLights[2i][2u];
            let _e1039 = item;
            param_313 = (i32(_e1037) + (_e1039 / 4i));
            let _e1042 = lightTexel_u0028_i1_u003b((&param_313));
            let _e1043 = item;
            let _e1044 = (_e1043 & 3i);
            i_8 = i32(select(select(select(_e1042[0i], _e1042[1i], (1i == _e1044)), _e1042[2i], (2i == _e1044)), _e1042[3i], (3i == _e1044)));
            let _e1060 = i_8;
            offset_13 = (4i * _e1060);
            let _e1062 = offset_13;
            param_314 = _e1062;
            let _e1063 = lightTexel_u0028_i1_u003b((&param_314));
            source = _e1063;
            let _e1064 = offset_13;
            param_315 = (_e1064 + 1i);
            let _e1066 = lightTexel_u0028_i1_u003b((&param_315));
            intensity_1 = _e1066;
            let _e1067 = intensity_1;
            if !(any((_e1067.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1072 = source;
            let _e1074 = world;
            delta = (_e1072.xyz - _e1074);
            let _e1076 = delta;
            let _e1077 = delta;
            d2_ = dot(_e1076, _e1077);
            let _e1080 = source[3u];
            let _e1082 = source[3u];
            r2_ = (_e1080 * _e1082);
            let _e1084 = d2_;
            let _e1086 = d2_;
            let _e1087 = r2_;
            if ((_e1084 <= 0.00000000000000000001f) || (_e1086 >= _e1087)) {
                continue;
            }
            let _e1090 = delta;
            let _e1091 = d2_;
            toward = (_e1090 * inverseSqrt(_e1091));
            let _e1095 = intensity_1[3u];
            spot_1 = (_e1095 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1098 = intensity_1[3u];
            if (abs((_e1098 - 0.5f)) > 1f) {
                let _e1105 = unnamed_1.localLights[1i][3u];
                let _e1107 = i_8;
                let _e1111 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1105) + (3i * (_e1107 - i32(_e1111))));
                let _e1116 = moreAt;
                param_316 = _e1116;
                let _e1117 = lightTexel_u0028_i1_u003b((&param_316));
                lampMore = _e1117;
                let _e1119 = lampMore[0u];
                let _e1123 = unnamed.drawLayers[0u];
                if ((i32(_e1119) & i32(_e1123)) == 0i) {
                    continue;
                }
                let _e1128 = lampMore[2u];
                isArea = (_e1128 > 0f);
                let _e1130 = isArea;
                if _e1130 {
                    spot_1 = false;
                    let _e1131 = moreAt;
                    param_317 = (_e1131 + 1i);
                    let _e1133 = lightTexel_u0028_i1_u003b((&param_317));
                    areaSide_2 = _e1133;
                    let _e1134 = moreAt;
                    param_318 = (_e1134 + 2i);
                    let _e1136 = lightTexel_u0028_i1_u003b((&param_318));
                    areaRise_2 = _e1136;
                }
            }
            let _e1137 = translucent;
            let _e1138 = isSoft;
            let _e1140 = isStrand;
            litThrough = ((_e1137 || _e1138) || _e1140);
            let _e1142 = n_20;
            let _e1143 = toward;
            let _e1146 = litThrough;
            let _e1149 = isArea;
            if (((dot(_e1142, _e1143) <= 0f) && !(_e1146)) && !(_e1149)) {
                continue;
            }
            let _e1152 = d2_;
            let _e1153 = r2_;
            ratio = (_e1152 / _e1153);
            let _e1155 = ratio;
            let _e1156 = ratio;
            cutoff = max(0f, (1f - (_e1155 * _e1156)));
            let _e1160 = cutoff;
            let _e1161 = cutoff;
            let _e1163 = d2_;
            attenuation = ((_e1160 * _e1161) / max(_e1163, 0.0001f));
            let _e1167 = lampMore[1u];
            if (_e1167 != 0f) {
                let _e1169 = d2_;
                let _e1172 = lampMore[1u];
                let _e1174 = attenuation;
                attenuation = (_e1174 * pow(max(_e1169, 0.0001f), _e1172));
            }
            let _e1176 = offset_13;
            param_319 = (_e1176 + 2i);
            let _e1178 = lightTexel_u0028_i1_u003b((&param_319));
            cone = _e1178;
            let _e1179 = offset_13;
            param_320 = (_e1179 + 3i);
            let _e1181 = lightTexel_u0028_i1_u003b((&param_320));
            settings_1 = _e1181;
            shadowSpread_1 = 1f;
            let _e1182 = spot_1;
            if _e1182 {
                let _e1183 = cone;
                let _e1185 = toward;
                angle = dot(_e1183.xyz, -(_e1185));
                let _e1188 = angle;
                let _e1190 = cone[3u];
                if (_e1188 <= _e1190) {
                    continue;
                }
                let _e1193 = settings_1[0u];
                let _e1195 = cone[3u];
                if (_e1193 > _e1195) {
                    let _e1198 = cone[3u];
                    let _e1200 = settings_1[0u];
                    let _e1201 = angle;
                    let _e1203 = attenuation;
                    attenuation = (_e1203 * smoothstep(_e1198, _e1200, _e1201));
                }
                let _e1206 = cone[3u];
                let _e1208 = cone[3u];
                let _e1214 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1206 * _e1208)))) / max(0.001f, _e1214));
                let _e1217 = shadowSpread_1;
                if (_e1217 > 1f) {
                    let _e1219 = shadowSpread_1;
                    let _e1220 = angle;
                    shadowSpread_1 = max(1f, (_e1219 * _e1220));
                }
            }
            seen_1 = 1f;
            let _e1224 = settings_1[1u];
            if (_e1224 > 0.5f) {
                let _e1226 = d2_;
                let _e1229 = settings_1[1u];
                param_321 = _e1229;
                let _e1230 = spot_1;
                param_322 = _e1230;
                let _e1231 = source;
                param_323 = _e1231.xyz;
                let _e1233 = toward;
                param_324 = _e1233;
                param_325 = sqrt(_e1226);
                let _e1234 = shadowSpread_1;
                param_326 = _e1234;
                let _e1235 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_321), (&param_322), (&param_323), (&param_324), (&param_325), (&param_326));
                seen_1 = _e1235;
            }
            let _e1237 = lampMore[3u];
            if (_e1237 > 0.5f) {
                let _e1240 = lampMore[3u];
                let _e1243 = world;
                let _e1244 = smokeBall;
                let _e1248 = smokeBall[3u];
                let _e1249 = toward;
                let _e1252 = source;
                let _e1255 = i_8;
                param_327 = _e1255;
                param_328 = (i32(_e1240) - 1i);
                param_329 = (((_e1243 + _e1244.xyz) + (_e1249 * _e1248)) - _e1252.xyz);
                let _e1256 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_327), (&param_328), (&param_329));
                let _e1257 = seen_1;
                seen_1 = (_e1257 * _e1256);
            }
            let _e1259 = seen_1;
            let _e1260 = attenuation;
            attenuation = (_e1260 * _e1259);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1262 = isArea;
            if _e1262 {
                let _e1263 = cone;
                let _e1265 = toward;
                if (dot(_e1263.xyz, _e1265) >= 0f) {
                    continue;
                }
                let _e1268 = delta;
                param_330 = _e1268;
                let _e1269 = areaSide_2;
                param_331 = _e1269.xyz;
                let _e1271 = areaRise_2;
                param_332 = _e1271.xyz;
                let _e1273 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_330), (&param_331), (&param_332));
                areaArriving = _e1273;
                let _e1274 = areaArriving;
                solidAngle_1 = length(_e1274);
                let _e1276 = solidAngle_1;
                if (_e1276 <= 0.000000001f) {
                    continue;
                }
                let _e1278 = areaArriving;
                let _e1279 = solidAngle_1;
                toward = (_e1278 / vec3(_e1279));
                let _e1282 = d2_;
                let _e1284 = solidAngle_1;
                let _e1287 = lampMore[2u];
                let _e1289 = attenuation;
                attenuation = (_e1289 * ((max(_e1282, 0.0001f) * _e1284) / _e1287));
                let _e1291 = n_20;
                let _e1292 = toward;
                areaUpright = dot(_e1291, _e1292);
                let _e1294 = litThrough;
                if !(_e1294) {
                    let _e1296 = solidAngle_1;
                    let _e1298 = areaUpright;
                    param_333 = _e1298;
                    param_334 = (_e1296 / 3.1415927f);
                    let _e1299 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_333), (&param_334));
                    areaRisen = _e1299;
                    let _e1300 = shadedBase;
                    param_335 = _e1300;
                    let _e1301 = metallic_5;
                    param_336 = _e1301;
                    let _e1302 = roughness_9;
                    param_337 = _e1302;
                    let _e1304 = settings_1[3u];
                    param_338 = _e1304;
                    let _e1305 = n_20;
                    param_339 = _e1305;
                    let _e1306 = v_12;
                    param_340 = _e1306;
                    let _e1307 = delta;
                    param_341 = _e1307;
                    let _e1308 = areaSide_2;
                    param_342 = _e1308.xyz;
                    let _e1310 = areaRise_2;
                    param_343 = _e1310.xyz;
                    let _e1312 = cone;
                    param_344 = _e1312.xyz;
                    let _e1314 = solidAngle_1;
                    param_345 = _e1314;
                    let _e1315 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345));
                    lampHighlight = _e1315;
                    let _e1316 = toward;
                    let _e1317 = n_20;
                    let _e1318 = areaUpright;
                    areaLeaning = (_e1316 - (_e1317 * _e1318));
                    let _e1321 = areaLeaning;
                    areaTilt = length(_e1321);
                    let _e1323 = areaTilt;
                    if (_e1323 > 0.00001f) {
                        let _e1325 = n_20;
                        let _e1326 = areaRisen;
                        let _e1328 = areaLeaning;
                        let _e1329 = areaRisen;
                        let _e1330 = areaRisen;
                        let _e1335 = areaTilt;
                        toward = ((_e1325 * _e1326) + (_e1328 * (sqrt(max(0f, (1f - (_e1329 * _e1330)))) / _e1335)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1340 = isStrand;
            if _e1340 {
                let _e1341 = shadedBase;
                param_346 = _e1341;
                let _e1342 = roughness_9;
                param_347 = _e1342;
                let _e1344 = settings_1[3u];
                param_348 = _e1344;
                let _e1345 = strand;
                param_349 = _e1345;
                let _e1346 = v_12;
                param_350 = _e1346;
                let _e1347 = toward;
                param_351 = _e1347;
                let _e1348 = seen_1;
                param_352 = _e1348;
                let _e1349 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352));
                reflected = _e1349;
            } else {
                let _e1350 = isSoft;
                if _e1350 {
                    let _e1351 = shadedBase;
                    param_353 = _e1351;
                    let _e1352 = roughness_9;
                    param_354 = _e1352;
                    let _e1354 = settings_1[3u];
                    param_355 = _e1354;
                    let _e1355 = scatter_2;
                    param_356 = _e1355;
                    let _e1356 = n_20;
                    param_357 = _e1356;
                    let _e1357 = smoothNormal_1;
                    param_358 = _e1357;
                    let _e1358 = v_12;
                    param_359 = _e1358;
                    let _e1359 = toward;
                    param_360 = _e1359;
                    let _e1360 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360));
                    let _e1361 = seen_1;
                    param_361 = _e1361;
                    let _e1362 = scatter_2;
                    param_362 = _e1362;
                    let _e1363 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_361), (&param_362));
                    let _e1364 = seen_1;
                    reflected = (_e1360 * (_e1363 / vec3(max(_e1364, 0.00001f))));
                } else {
                    let _e1369 = shadedBase;
                    param_363 = _e1369;
                    let _e1370 = metallic_5;
                    param_364 = _e1370;
                    let _e1371 = roughness_9;
                    param_365 = _e1371;
                    let _e1373 = settings_1[3u];
                    param_366 = _e1373;
                    let _e1374 = n_20;
                    param_367 = _e1374;
                    let _e1375 = v_12;
                    param_368 = _e1375;
                    let _e1376 = toward;
                    param_369 = _e1376;
                    let _e1377 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369));
                    reflected = _e1377;
                }
            }
            let _e1378 = lampHighlight;
            let _e1379 = reflected;
            reflected = (_e1379 + _e1378);
            let _e1381 = translucent;
            if _e1381 {
                let _e1382 = farBase;
                let _e1383 = n_20;
                let _e1384 = toward;
                let _e1390 = reflected;
                reflected = (_e1390 + (_e1382 * (0.96f * max(-(dot(_e1383, _e1384)), 0f))));
            }
            let _e1392 = reflected;
            let _e1393 = intensity_1;
            let _e1396 = attenuation;
            let _e1399 = direct_1;
            direct_1 = (_e1399 + ((_e1392 * _e1393.xyz) * (_e1396 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1401 = k_3;
            k_3 = (_e1401 + 1i);
        }
    }
    let _e1403 = isStrand;
    if _e1403 {
        let _e1404 = roughness_9;
        local_53 = max(_e1404, 0.8f);
    } else {
        let _e1406 = roughness_9;
        local_53 = _e1406;
    }
    let _e1407 = shadedBase;
    param_370 = _e1407;
    let _e1408 = metallic_5;
    param_371 = _e1408;
    let _e1409 = local_53;
    param_372 = _e1409;
    let _e1410 = ao_3;
    param_373 = _e1410;
    let _e1411 = n_20;
    param_374 = _e1411;
    let _e1412 = v_12;
    param_375 = _e1412;
    let _e1413 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375), (&param_376));
    let _e1414 = param_376;
    reflection_2 = _e1414;
    ambient_1 = _e1413;
    let _e1415 = translucent;
    if _e1415 {
        let _e1416 = n_20;
        let _e1418 = farBase;
        param_377 = _e1418;
        param_378 = 0f;
        param_379 = 1f;
        let _e1419 = ao_3;
        param_380 = _e1419;
        param_381 = -(_e1416);
        let _e1420 = v_12;
        param_382 = _e1420;
        let _e1421 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383));
        let _e1422 = param_383;
        mirrored = _e1422;
        behind_1 = _e1421;
        let _e1423 = behind_1;
        let _e1424 = mirrored;
        let _e1426 = ambient_1;
        ambient_1 = (_e1426 + (_e1423 - _e1424));
    }
    let _e1428 = shadedBase;
    param_384 = _e1428;
    let _e1429 = metallic_5;
    param_385 = _e1429;
    let _e1430 = ao_3;
    param_386 = _e1430;
    let _e1431 = n_20;
    param_387 = _e1431;
    let _e1432 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_384), (&param_385), (&param_386), (&param_387));
    flash_1 = _e1432;
    let _e1433 = debugView_u0028_();
    view_1 = _e1433;
    let _e1434 = view_1;
    if (_e1434 != 0i) {
        let _e1436 = direct_1;
        let _e1437 = flash_1;
        let _e1441 = unnamed.sun[3u];
        let _e1443 = ambient_1;
        let _e1444 = reflection_2;
        let _e1448 = unnamed.sun[3u];
        let _e1450 = reflection_2;
        let _e1453 = unnamed.sun[3u];
        let _e1455 = view_1;
        param_388 = _e1455;
        let _e1456 = base_8;
        param_389 = _e1456.xyz;
        let _e1458 = n_20;
        param_390 = _e1458;
        let _e1459 = roughness_9;
        param_391 = _e1459;
        param_392 = ((_e1436 + _e1437) * _e1441);
        param_393 = ((_e1443 - _e1444) * _e1448);
        param_394 = (_e1450 * _e1453);
        let _e1460 = shadow_3;
        param_395 = _e1460;
        let _e1461 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_388), (&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395));
        return _e1461;
    }
    let _e1462 = flash_1;
    let _e1463 = ambient_1;
    ambient_1 = (_e1463 + _e1462);
    let _e1465 = direct_1;
    let _e1466 = ambient_1;
    let _e1468 = emission;
    param_396 = ((_e1465 + _e1466) + _e1468);
    let _e1470 = applyHaze_u0028_vf3_u003b((&param_396));
    let _e1473 = unnamed.sun[3u];
    radiance = (_e1470 * _e1473);
    let _e1476 = surfaceMode[1u];
    if (_e1476 > 0.5f) {
        let _e1478 = radiance;
        let _e1481 = clamp(_e1478, vec3(0f), vec3(65504f));
        let _e1483 = base_8[3u];
        return vec4<f32>(_e1481.x, _e1481.y, _e1481.z, _e1483);
    }
    let _e1488 = radiance;
    param_397 = _e1488;
    let _e1489 = linearToSrgb_u0028_vf3_u003b((&param_397));
    let _e1491 = base_8[3u];
    return vec4<f32>(_e1489.x, _e1489.y, _e1489.z, _e1491);
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_7: u32;

    let _e348 = (*p_15);
    let _e351 = unnamed.impostorTile[0u];
    let _e355 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e348 * _e351) / vec3((6f * _e355))))) + vec3(512i));
    let _e364 = cell_4[0u];
    let _e368 = cell_4[1u];
    let _e373 = cell_4[2u];
    h_7 = (((bitcast<u32>(_e364) * 2654435761u) ^ (bitcast<u32>(_e368) * 2246822519u)) ^ (bitcast<u32>(_e373) * 3266489917u));
    let _e377 = h_7;
    let _e378 = h_7;
    h_7 = ((_e377 ^ (_e378 >> u32(15i))) * 2146121005u);
    let _e383 = h_7;
    let _e384 = h_7;
    h_7 = ((_e383 ^ (_e384 >> u32(14i))) * 2221713035u);
    let _e389 = h_7;
    let _e390 = h_7;
    return (f32(((_e389 ^ (_e390 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_9: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e349 = (*lod);
    let _e354 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e349)))) / _e354.xy);
    let _e358 = (*cell_5);
    let _e359 = (*at_9);
    let _e360 = inset;
    let _e361 = inset;
    let _e368 = unnamed.impostorShape[1u];
    let _e371 = unnamed.impostorShape[2u];
    let _e374 = unnamed.impostorTile[3u];
    return ((_e358 + clamp(_e359, _e360, (vec2(1f) - _e361))) / vec2<f32>(_e368, (_e371 * (1f + _e374))));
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
    var at_10: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_10: vec2<f32>;
    var depth_2: f32;
    var param_398: vec2<f32>;
    var param_399: vec2<f32>;
    var param_400: f32;
    var reach_3: f32;
    var place_1: vec2<f32>;
    var param_401: vec2<f32>;
    var param_402: vec2<f32>;
    var param_403: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_404: vec3<f32>;
    var param_405: vec2<f32>;
    var param_406: vec2<f32>;
    var param_407: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_9221_: bool;
    var phi_9255_: bool;
    var phi_9261_: bool;
    var phi_9279_: bool;
    var phi_9289_: bool;

    let _e384 = (*view_2)[3u];
    if (_e384 <= 0f) {
        return;
    }
    let _e386 = (*view_2);
    d_23 = _e386.xyz;
    let _e389 = d_23[2u];
    let _e391 = d_23[0u];
    right = normalize(vec3<f32>(_e389, 0f, -(_e391)));
    let _e395 = d_23;
    let _e396 = right;
    up_1 = cross(_e395, _e396);
    let _e398 = d_23;
    level_1 = length(_e398.xz);
    let _e403 = unnamed.impostorCenter[3u];
    wide = _e403;
    let _e406 = unnamed.impostorShape[0u];
    tall = _e406;
    let _e407 = wide;
    let _e408 = tall;
    let _e409 = level_1;
    let _e411 = wide;
    let _e413 = d_23[1u];
    size_5 = vec2<f32>(_e407, ((_e408 * _e409) + (_e411 * _e413)));
    let _e417 = wide;
    let _e418 = level_1;
    let _e420 = tall;
    let _e422 = d_23[1u];
    deep = ((_e417 * _e418) + (_e420 * _e422));
    let _e425 = (*toward_1);
    let _e426 = d_23;
    lean = max(dot(_e425, _e426), 0.3f);
    let _e429 = cardPoint_1;
    let _e430 = right;
    let _e432 = cardPoint_1;
    let _e433 = up_1;
    at_10 = vec2<f32>(dot(_e429, _e430), dot(_e432, _e433));
    let _e436 = (*toward_1);
    let _e437 = right;
    let _e439 = (*toward_1);
    let _e440 = up_1;
    along_1 = vec2<f32>(dot(_e436, _e437), dot(_e439, _e440));
    let _e443 = at_10;
    let _e445 = size_5;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e443) / _e445));
    let _e448 = uv_10;
    param_398 = _e448;
    let _e449 = (*cell_6);
    param_399 = _e449;
    let _e450 = (*lod_1);
    param_400 = _e450;
    let _e451 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_398), (&param_399), (&param_400));
    let _e452 = (*lod_1);
    let _e453 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e451, _e452);
    depth_2 = ((_e453.z * 2f) - 1f);
    let _e457 = depth_2;
    let _e458 = deep;
    let _e460 = cardPoint_1;
    let _e461 = d_23;
    let _e464 = lean;
    reach_3 = (((_e457 * _e458) - dot(_e460, _e461)) / _e464);
    let _e466 = at_10;
    let _e467 = along_1;
    let _e468 = reach_3;
    let _e472 = size_5;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e466 + (_e467 * _e468))) / _e472));
    let _e475 = uv_10;
    let _e477 = any((_e475 < vec2<f32>(0f, 0f)));
    phi_9221_ = _e477;
    if !(_e477) {
        let _e479 = uv_10;
        phi_9221_ = any((_e479 > vec2<f32>(1f, 1f)));
    }
    let _e483 = phi_9221_;
    if _e483 {
        return;
    }
    let _e484 = uv_10;
    place_1 = _e484;
    let _e485 = uv_10;
    param_401 = _e485;
    let _e486 = (*cell_6);
    param_402 = _e486;
    let _e487 = (*lod_1);
    param_403 = _e487;
    let _e488 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_401), (&param_402), (&param_403));
    uv_10 = _e488;
    let _e489 = uv_10;
    let _e490 = (*lod_1);
    let _e491 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e489, _e490);
    base_9 = _e491;
    order = 0f;
    let _e493 = cardAutumn_1[3u];
    let _e494 = (_e493 < 1f);
    phi_9255_ = _e494;
    if !(_e494) {
        let _e497 = viewColumns_1[3u];
        phi_9255_ = (_e497 > 0f);
    }
    let _e500 = phi_9255_;
    phi_9261_ = _e500;
    if _e500 {
        let _e502 = base_9[3u];
        phi_9261_ = (_e502 > 0f);
    }
    let _e505 = phi_9261_;
    if _e505 {
        let _e506 = cardPoint_1;
        let _e507 = (*toward_1);
        let _e508 = reach_3;
        param_404 = (_e506 + (_e507 * _e508));
        let _e511 = impostorOrder_u0028_vf3_u003b((&param_404));
        order = _e511;
    }
    let _e513 = cardAutumn_1[3u];
    let _e514 = (_e513 < 1f);
    phi_9279_ = _e514;
    if _e514 {
        let _e516 = base_9[3u];
        phi_9279_ = (_e516 > 0f);
    }
    let _e519 = phi_9279_;
    phi_9289_ = _e519;
    if _e519 {
        let _e520 = order;
        let _e524 = cardAutumn_1[3u];
        phi_9289_ = (((_e520 * 0.998f) + 0.001f) >= _e524);
    }
    let _e527 = phi_9289_;
    if _e527 {
        let _e528 = (*cell_6);
        let _e531 = unnamed.impostorShape[2u];
        let _e534 = place_1;
        param_405 = _e534;
        param_406 = (_e528 + vec2<f32>(0f, _e531));
        let _e535 = (*lod_1);
        param_407 = _e535;
        let _e536 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_405), (&param_406), (&param_407));
        uv_10 = _e536;
        let _e537 = uv_10;
        let _e538 = (*lod_1);
        let _e539 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e537, _e538);
        base_9 = _e539;
    }
    let _e541 = (*view_2)[3u];
    let _e543 = base_9[3u];
    weight_1 = (_e541 * _e543);
    let _e545 = weight_1;
    if (_e545 <= 0f) {
        return;
    }
    let _e547 = weight_1;
    let _e549 = (*sum).alpha;
    (*sum).alpha = (_e549 + _e547);
    let _e552 = weight_1;
    let _e553 = reach_3;
    let _e556 = (*sum).reach;
    (*sum).reach = (_e556 + (_e552 * _e553));
    let _e559 = uv_10;
    let _e560 = (*lod_1);
    let _e561 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e559, _e560);
    shape_1 = _e561;
    let _e562 = shape_1;
    tilt = ((_e562.xy * 2f) - vec2(1f));
    let _e567 = uv_10;
    let _e568 = (*lod_1);
    let _e571 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e567, max((_e568 - 1f), 0f));
    rough = _e571;
    let _e573 = viewColumns_1[3u];
    let _e575 = viewRows_1[3u];
    if ((_e573 + _e575) > 0f) {
        let _e579 = viewColumns_1[3u];
        let _e581 = order;
        turned = clamp(((_e579 * 1.6f) - (0.6f * (1f - _e581))), 0f, 1f);
        let _e587 = viewRows_1[3u];
        let _e590 = cardAutumn_1;
        let _e592 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e587)), _e590.xyz, vec3(_e592));
        let _e595 = leaf;
        let _e597 = rough[3u];
        let _e600 = base_9;
        let _e602 = (_e600.xyz * mix(vec3<f32>(1f, 1f, 1f), _e595, vec3(_e597)));
        base_9[0u] = _e602.x;
        base_9[1u] = _e602.y;
        base_9[2u] = _e602.z;
    }
    let _e609 = weight_1;
    let _e610 = base_9;
    let _e614 = (*sum).color;
    (*sum).color = (_e614 + (_e610.xyz * _e609));
    let _e617 = weight_1;
    let _e618 = right;
    let _e620 = tilt[0u];
    let _e622 = up_1;
    let _e624 = tilt[1u];
    let _e627 = d_23;
    let _e628 = tilt;
    let _e629 = tilt;
    let _e638 = (*sum).normal;
    (*sum).normal = (_e638 + ((((_e618 * _e620) + (_e622 * _e624)) + (_e627 * sqrt(max(0f, (1f - dot(_e628, _e629)))))) * _e617));
    let _e641 = weight_1;
    let _e642 = rough;
    let _e643 = _e642.xyz;
    let _e645 = shape_1[3u];
    let _e652 = (*sum).material;
    (*sum).material = (_e652 + (vec4<f32>(_e643.x, _e643.y, _e643.z, _e645) * _e641));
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
    var param_408: vec4<f32>;
    var param_409: vec2<f32>;
    var param_410: vec3<f32>;
    var param_411: f32;
    var param_412: ImpostorPoint;
    var param_413: vec4<f32>;
    var param_414: vec2<f32>;
    var param_415: vec3<f32>;
    var param_416: f32;
    var param_417: ImpostorPoint;
    var param_418: vec4<f32>;
    var param_419: vec2<f32>;
    var param_420: vec3<f32>;
    var param_421: f32;
    var param_422: ImpostorPoint;
    var share_3: f32;
    var local_54: f32;

    let _e375 = unnamed.impostorTile;
    let _e380 = unnamed.impostorCenter[3u];
    let _e383 = unnamed.impostorShape[0u];
    texels = ((_e375.xy * 0.5f) / vec2<f32>(_e380, _e383));
    let _e386 = cardPoint_1;
    let _e387 = dpdx(_e386);
    dx_1 = _e387;
    let _e388 = cardPoint_1;
    let _e389 = dpdy(_e388);
    dy_1 = _e389;
    let _e390 = dx_1;
    let _e391 = dx_1;
    let _e393 = dy_1;
    let _e394 = dy_1;
    let _e401 = texels[0u];
    let _e403 = texels[1u];
    let _e410 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e390, _e391), dot(_e393, _e394)), 0.000000000001f))) + log2(max(_e401, _e403))) - 0.5f), 0f, _e410);
    let _e412 = cardEye_1;
    let _e414 = cardPoint_1;
    ray_2 = (_e412.xyz - _e414);
    let _e416 = ray_2;
    range_4 = length(_e416);
    let _e418 = ray_2;
    let _e419 = range_4;
    toward_2 = (_e418 / vec3(_e419));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e423 = viewColumns_1[0u];
    let _e425 = viewRows_1[0u];
    let _e427 = view0_1;
    param_408 = _e427;
    param_409 = vec2<f32>(_e423, _e425);
    let _e428 = toward_2;
    param_410 = _e428;
    let _e429 = lod_2;
    param_411 = _e429;
    let _e430 = sum_1;
    param_412 = _e430;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_408), (&param_409), (&param_410), (&param_411), (&param_412));
    let _e431 = param_412;
    sum_1 = _e431;
    let _e433 = sum_1.alpha;
    let _e435 = view1_1[3u];
    let _e438 = view2_1[3u];
    if (((_e433 + _e435) + _e438) >= 0.49f) {
        let _e442 = viewColumns_1[1u];
        let _e444 = viewRows_1[1u];
        let _e446 = view1_1;
        param_413 = _e446;
        param_414 = vec2<f32>(_e442, _e444);
        let _e447 = toward_2;
        param_415 = _e447;
        let _e448 = lod_2;
        param_416 = _e448;
        let _e449 = sum_1;
        param_417 = _e449;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_413), (&param_414), (&param_415), (&param_416), (&param_417));
        let _e450 = param_417;
        sum_1 = _e450;
    }
    let _e452 = sum_1.alpha;
    let _e454 = view2_1[3u];
    if ((_e452 + _e454) >= 0.49f) {
        let _e458 = viewColumns_1[2u];
        let _e460 = viewRows_1[2u];
        let _e462 = view2_1;
        param_418 = _e462;
        param_419 = vec2<f32>(_e458, _e460);
        let _e463 = toward_2;
        param_420 = _e463;
        let _e464 = lod_2;
        param_421 = _e464;
        let _e465 = sum_1;
        param_422 = _e465;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        let _e466 = param_422;
        sum_1 = _e466;
    }
    let _e468 = sum_1.alpha;
    share_3 = (1f / max(_e468, 0.001f));
    let _e472 = sum_1.color;
    let _e473 = share_3;
    (*color) = (_e472 * _e473);
    let _e476 = sum_1.normal;
    (*normal_1) = _e476;
    let _e478 = sum_1.material;
    let _e479 = share_3;
    (*material) = (_e478 * _e479);
    let _e481 = cardPoint_1;
    let _e482 = toward_2;
    let _e484 = sum_1.reach;
    let _e485 = share_3;
    (*point) = (_e481 + (_e482 * (_e484 * _e485)));
    let _e490 = sum_1.reach;
    let _e491 = share_3;
    let _e493 = range_4;
    cardLift = min(((_e490 * _e491) / _e493), 0.95f);
    let _e497 = cardEye_1[3u];
    if (_e497 > 8f) {
        let _e500 = gl_FragCoord_1[2u];
        local_54 = _e500;
    } else {
        let _e502 = cardEye_1[3u];
        let _e504 = gl_FragCoord_1[2u];
        let _e506 = cardEye_1[3u];
        let _e508 = cardLift;
        local_54 = clamp((_e502 + ((_e504 - _e506) / (1f - _e508))), 0f, 1f);
    }
    let _e513 = local_54;
    gl_FragDepth = _e513;
    let _e514 = gl_FragDepth;
    gl_FragDepth = max((_e514 - 0.00000024f), 0f);
    let _e518 = sum_1.alpha;
    return _e518;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_55: vec3<f32>;
    var param_423: vec3<f32>;
    var param_424: vec3<f32>;
    var param_425: vec4<f32>;
    var param_426: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e355 = gl_FragCoord_1;
    let _e358 = unnamed.pixelToNdc;
    let _e362 = unnamed.pixelToNdc;
    let _e364 = ((_e355.xy * _e358.xy) + _e362.zw);
    let _e367 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e364.x, _e364.y, 1f, _e367);
    let _e372 = unnamed.drawMaterial;
    surfaceMode = _e372;
    let _e374 = unnamed.drawFactors;
    metalRoughOcclusion = _e374;
    let _e376 = unnamed.drawRegion;
    mapRegion = _e376;
    let _e377 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_423), (&param_424), (&param_425), (&param_426));
    let _e378 = param_423;
    albedo[0u] = _e378.x;
    albedo[1u] = _e378.y;
    albedo[2u] = _e378.z;
    let _e385 = param_424;
    facing_3 = _e385;
    let _e386 = param_425;
    bakedMaterial = _e386;
    let _e387 = param_426;
    local_55 = _e387;
    if (_e377 < 0.49f) {
        discard;
    }
    let _e389 = albedo;
    let _e391 = instanceTint_1;
    let _e392 = (_e389.xyz * _e391);
    albedo = vec4<f32>(_e392.x, _e392.y, _e392.z, 1f);
    let _e397 = turn0_1;
    let _e398 = _e397.xyz;
    let _e399 = turn1_1;
    let _e400 = _e399.xyz;
    let _e401 = turn2_1;
    let _e402 = _e401.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e398.x, _e398.y, _e398.z), vec3<f32>(_e400.x, _e400.y, _e400.z), vec3<f32>(_e402.x, _e402.y, _e402.z));
    let _e417 = turn0_1[3u];
    let _e419 = turn1_1[3u];
    let _e421 = turn2_1[3u];
    let _e423 = turn;
    let _e425 = unnamed.impostorCenter;
    let _e427 = local_55;
    let _e431 = swayed_1;
    world = ((vec3<f32>(_e417, _e419, _e421) + (_e423 * (_e425.xyz + _e427))) + _e431);
    let _e434 = turn[0];
    let _e436 = turn[0];
    let _e439 = turn[1];
    let _e441 = turn[1];
    let _e444 = turn[2];
    let _e446 = turn[2];
    lengths = vec3<f32>(dot(_e434, _e436), dot(_e439, _e441), dot(_e444, _e446));
    let _e449 = turn;
    let _e450 = facing_3;
    let _e451 = lengths;
    param_427 = (_e449 * (_e450 / max(_e451, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_428 = vec3<f32>(0f, 1f, 0f);
    let _e455 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_427), (&param_428));
    surfaceNormal = _e455;
    let _e456 = physicalColor_u0028_();
    pixel = _e456;
    let _e457 = debugView_u0028_();
    if (_e457 == 0i) {
        let _e459 = softEdge_u0028_();
        let _e461 = pixel[3u];
        pixel[3u] = (_e461 * _e459);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_21: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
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
    var local_56: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_4: i32;
    var t_4: f32;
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
    var phi_1723_: bool;
    var phi_1769_: bool;
    var phi_1901_: bool;
    var phi_1908_: bool;

    let _e378 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e378;
    let _e379 = reach_4;
    let _e381 = (NO_CONTACT_SHADOWS || (_e379 <= 0f));
    phi_1723_ = _e381;
    if !(_e381) {
        let _e383 = (*n_21);
        let _e384 = (*l_8);
        phi_1723_ = (dot(_e383, _e384) <= 0f);
    }
    let _e388 = phi_1723_;
    if _e388 {
        return 1f;
    }
    let _e389 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e389));
    let _e393 = unnamed_1.cameraViewProjection;
    let _e394 = (*p_16);
    origin_3 = (_e393 * vec4<f32>(_e394.x, _e394.y, _e394.z, 1f));
    let _e401 = unnamed_1.cameraViewProjection;
    let _e402 = (*l_8);
    let _e403 = reach_4;
    let _e404 = (_e402 * _e403);
    delta_1 = (_e401 * vec4<f32>(_e404.x, _e404.y, _e404.z, 0f));
    let _e410 = origin_3;
    let _e411 = delta_1;
    end = (_e410 + _e411);
    let _e414 = origin_3[3u];
    let _e415 = (_e414 <= 0f);
    phi_1769_ = _e415;
    if !(_e415) {
        let _e418 = end[3u];
        phi_1769_ = (_e418 <= 0f);
    }
    let _e421 = phi_1769_;
    if _e421 {
        return 1f;
    }
    let _e422 = origin_3;
    let _e425 = origin_3[3u];
    screen = (_e422.xy / vec2(_e425));
    let _e428 = end;
    let _e431 = end[3u];
    let _e434 = screen;
    let _e436 = size_6;
    pixels = length((((_e428.xy / vec2(_e431)) - _e434) * (_e436 * 0.5f)));
    let _e440 = pixels;
    if (_e440 <= 1f) {
        return 1f;
    }
    let _e442 = pixels;
    weight_2 = smoothstep(1f, 4f, _e442);
    let _e444 = (*dpdx_5);
    let _e445 = (*dpdy_5);
    plane_12 = cross(_e444, _e445);
    let _e447 = plane_12;
    let _e448 = plane_12;
    area = dot(_e447, _e448);
    let _e450 = area;
    if (_e450 > 0.00000000000000000001f) {
        let _e452 = plane_12;
        let _e453 = area;
        local_56 = (_e452 * inverseSqrt(_e453));
    } else {
        let _e456 = (*n_21);
        local_56 = _e456;
    }
    let _e457 = local_56;
    plane_12 = _e457;
    let _e458 = plane_12;
    let _e459 = (*l_8);
    if (dot(_e458, _e459) < 0f) {
        let _e462 = plane_12;
        plane_12 = -(_e462);
    }
    let _e464 = reach_4;
    let _e466 = (*dpdx_5);
    let _e468 = (*dpdy_5);
    clearance = max((0.01f * _e464), (0.1f * min(length(_e466), length(_e468))));
    let _e473 = origin_3;
    let _e475 = unnamed_1.cameraViewProjection;
    let _e476 = plane_12;
    let _e477 = reach_4;
    let _e479 = (_e476 * (0.02f * _e477));
    start_2 = (_e473 + (_e475 * vec4<f32>(_e479.x, _e479.y, _e479.z, 0f)));
    k_4 = 1i;
    loop {
        let _e486 = k_4;
        if (_e486 <= 8i) {
            let _e488 = k_4;
            t_4 = (f32(_e488) / 8f);
            let _e491 = start_2;
            let _e492 = delta_1;
            let _e493 = t_4;
            clip_4 = (_e491 + (_e492 * _e493));
            let _e497 = clip_4[3u];
            if (_e497 <= 0f) {
                break;
            }
            let _e499 = clip_4;
            let _e502 = clip_4[3u];
            ndc_6 = (_e499.xyz / vec3(_e502));
            let _e505 = ndc_6;
            let _e509 = any((abs(_e505.xy) > vec2<f32>(1f, 1f)));
            phi_1901_ = _e509;
            if !(_e509) {
                let _e512 = ndc_6[2u];
                phi_1901_ = (_e512 < 0f);
            }
            let _e515 = phi_1901_;
            phi_1908_ = _e515;
            if !(_e515) {
                let _e518 = ndc_6[2u];
                phi_1908_ = (_e518 > 1f);
            }
            let _e521 = phi_1908_;
            if _e521 {
                break;
            }
            let _e522 = ndc_6;
            let _e527 = size_6;
            let _e529 = size_6;
            let _e536 = size_6;
            uv_11 = ((floor(clamp((((_e522.xy * 0.5f) + vec2(0.5f)) * _e527), vec2<f32>(0f, 0f), (_e529 - vec2(1f)))) + vec2(0.5f)) / _e536);
            let _e538 = uv_11;
            center_2 = ((_e538 * 2f) - vec2(1f));
            let _e543 = uv_11[1u];
            uv_11[1u] = (1f - _e543);
            let _e546 = uv_11;
            let _e547 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e546, 0f);
            d_24 = _e547.x;
            let _e549 = d_24;
            let _e551 = ndc_6[2u];
            if (_e549 >= _e551) {
                continue;
            }
            let _e553 = uv_11;
            let _e554 = size_6;
            let _e556 = gl_FragCoord_1;
            offset_14 = ((_e553 * _e554) - _e556.xy);
            let _e560 = gl_FragCoord_1[2u];
            let _e561 = (*depthSlope_2);
            let _e562 = offset_14;
            expected = (_e560 + dot(_e561, _e562));
            let _e565 = d_24;
            let _e566 = expected;
            let _e570 = offset_14[0u];
            let _e574 = offset_14[1u];
            if (abs((_e565 - _e566)) <= (0.0000004f * ((1f + abs(_e570)) + abs(_e574)))) {
                continue;
            }
            let _e580 = unnamed_1.cameraInverse;
            let _e581 = center_2;
            let _e582 = d_24;
            hit_2 = (_e580 * vec4<f32>(_e581.x, _e581.y, _e582, 1f));
            let _e588 = hit_2[3u];
            let _e589 = hit_2;
            let _e592 = (_e589.xyz / vec3(_e588));
            hit_2[0u] = _e592.x;
            hit_2[1u] = _e592.y;
            hit_2[2u] = _e592.z;
            let _e599 = hit_2;
            let _e601 = (*p_16);
            let _e603 = plane_12;
            let _e605 = clearance;
            if (dot((_e599.xyz - _e601), _e603) <= _e605) {
                continue;
            }
            let _e607 = (*p_16);
            let _e608 = plane_12;
            let _e610 = (*l_8);
            let _e611 = t_4;
            let _e614 = reach_4;
            q_16 = (_e607 + (((_e608 * 0.02f) + (_e610 * _e611)) * _e614));
            let _e618 = unnamed.camera;
            let _e620 = q_16;
            let _e623 = unnamed.camera;
            let _e625 = hit_2;
            gap_4 = (distance(_e618.xyz, _e620) - distance(_e623.xyz, _e625.xyz));
            let _e629 = gap_4;
            let _e630 = reach_4;
            let _e633 = gap_4;
            let _e634 = reach_4;
            if ((_e629 > (0.01f * _e630)) && (_e633 < _e634)) {
                let _e637 = k_4;
                let _e641 = weight_2;
                return mix(1f, (f32((_e637 - 1i)) / 8f), _e641);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e643 = k_4;
            k_4 = (_e643 + 1i);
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
