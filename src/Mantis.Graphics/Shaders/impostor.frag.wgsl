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

    let _e352 = screenPosition[3u];
    reach = _e352;
    let _e353 = reach;
    if (_e353 <= 0f) {
        return 1f;
    }
    let _e355 = screenPosition;
    let _e358 = screenPosition[2u];
    ndc = (_e355.xy / vec2(_e358));
    let _e361 = ndc;
    uv = ((_e361 * 0.5f) + vec2(0.5f));
    let _e366 = uv[1u];
    uv[1u] = (1f - _e366);
    let _e369 = uv;
    let _e370 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e369, 0f);
    d = _e370.x;
    let _e372 = d;
    if (_e372 <= 0f) {
        return 1f;
    }
    let _e375 = unnamed_1.cameraInverse;
    let _e376 = ndc;
    let _e377 = d;
    hit = (_e375 * vec4<f32>(_e376.x, _e376.y, _e377, 1f));
    let _e383 = hit[3u];
    let _e384 = hit;
    let _e387 = (_e384.xyz / vec3(_e383));
    hit[0u] = _e387.x;
    hit[1u] = _e387.y;
    hit[2u] = _e387.z;
    let _e394 = hit;
    let _e396 = world;
    behind = (_e394.xyz - _e396);
    let _e398 = behind;
    let _e399 = world;
    let _e401 = unnamed.camera;
    if (dot(_e398, (_e399 - _e401.xyz)) > 0f) {
        let _e406 = behind;
        local = length(_e406);
    } else {
        local = 0f;
    }
    let _e408 = local;
    gap = _e408;
    let _e409 = reach;
    let _e410 = gap;
    return smoothstep(0f, _e409, _e410);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e344 = surfaceMode[3u];
    return i32(_e344);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e344 = (*c);
    (*c) = clamp(_e344, vec3(0f), vec3(1f));
    let _e348 = (*c);
    let _e353 = (*c);
    let _e355 = (*c);
    return select(((pow(_e348, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e353 * 12.92f), (_e355 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e344 = (*c_1);
    let _e350 = (*c_1);
    let _e353 = (*c_1);
    return select(pow(((_e344 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e350 / vec3(12.92f)), (_e353 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e346 = unnamed_1.hazeColors[1i];
    let _e348 = (*light);
    let _e351 = (*light);
    return (_e346.xyz * ((0.42f * pow(_e348, 38f)) + (0.29f * pow(_e351, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e347 = unnamed.sun;
    let _e350 = unnamed.sun;
    if (dot(_e347.xyz, _e350.xyz) > 0.00000000000000000001f) {
        let _e354 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e354, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e358 = local_1;
    away = _e358;
    let _e360 = unnamed.fog;
    let _e364 = unnamed_1.hazeColors[0i];
    let _e366 = away;
    return mix(_e360.xyz, _e364.xyz, vec3(_e366));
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

    let _e354 = unnamed.fog[3u];
    if (_e354 <= 0f) {
        let _e356 = (*c_2);
        return _e356;
    }
    let _e357 = world;
    let _e359 = unnamed.camera;
    path = (_e357 - _e359.xyz);
    let _e362 = path;
    dist = length(_e362);
    let _e364 = path;
    let _e365 = dist;
    let _e370 = unnamed.sun;
    light_2 = max(0f, dot((_e364 / vec3(max(_e365, 0.001f))), _e370.xyz));
    let _e376 = unnamed.fog[3u];
    let _e378 = dist;
    let _e383 = world[1u];
    air = (1f - exp(((-(_e376) * max(0f, (_e378 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e383 * 0.05f)), 0f, 1f))))));
    let _e392 = light_2;
    param = _e392;
    let _e393 = hazeColor_u0028_f1_u003b((&param));
    let _e394 = light_2;
    param_1 = _e394;
    let _e395 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e393 + _e395);
    let _e397 = (*c_2);
    let _e398 = airColor;
    param_2 = _e398;
    let _e399 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e400 = air;
    return mix(_e397, _e399, vec3(_e400));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e347 = unnamed_1.bakedLight[0i];
    let _e350 = (*x);
    let _e351 = (*y);
    let _e354 = textureLoad(environmentMapTexture, (vec2<i32>(_e347.xy) + vec2<i32>(_e350, _e351)), 0i);
    return _e354;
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
    var phi_5008_: bool;
    var phi_5015_: bool;

    let _e366 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e366.xyz);
    phi_5008_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e373 = unnamed_1.bakedLight[0i][2u];
        phi_5008_ = (_e373 < 0.5f);
    }
    let _e376 = phi_5008_;
    phi_5015_ = _e376;
    if !(_e376) {
        let _e379 = count[0u];
        phi_5015_ = (_e379 < 1i);
    }
    let _e382 = phi_5015_;
    if _e382 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e383 = world;
    let _e386 = unnamed_1.bakedLight[1i];
    let _e391 = unnamed_1.bakedLight[2i];
    cell = ((_e383 - _e386.xyz) / _e391.xyz);
    let _e394 = count;
    last = vec3<f32>((_e394 - vec3(1i)));
    let _e398 = cell;
    let _e400 = cell;
    let _e401 = last;
    beyond = max(-(_e398), (_e400 - _e401));
    let _e405 = beyond[0u];
    let _e407 = beyond[1u];
    let _e409 = beyond[2u];
    if (max(_e405, max(_e407, _e409)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e413 = cell;
    let _e417 = last;
    at = vec3<i32>(clamp(floor((_e413 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e417));
    let _e423 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e423) / 8i);
    let _e427 = at[2u];
    let _e429 = count[1u];
    let _e432 = at[1u];
    let _e435 = count[0u];
    let _e438 = at[0u];
    index = ((((_e427 * _e429) + _e432) * _e435) + _e438);
    let _e440 = index;
    let _e441 = columns;
    x_1 = ((_e440 - (i32(floor((f32(_e440) / f32(_e441)))) * _e441)) * 8i);
    let _e453 = unnamed_1.bakedLight[1i][3u];
    let _e455 = index;
    let _e456 = columns;
    y_1 = (i32(_e453) + ((_e455 / _e456) * 9i));
    let _e460 = x_1;
    param_3 = (_e460 + 3i);
    let _e462 = y_1;
    param_4 = _e462;
    let _e463 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e463.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e466 = (*n);
    across = vec4<f32>(1f, _e466.x, _e466.y, _e466.z);
    let _e471 = x_1;
    param_5 = _e471;
    let _e472 = y_1;
    param_6 = _e472;
    let _e473 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e474 = across;
    let _e476 = x_1;
    param_7 = (_e476 + 1i);
    let _e478 = y_1;
    param_8 = _e478;
    let _e479 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e480 = across;
    let _e482 = x_1;
    param_9 = (_e482 + 2i);
    let _e484 = y_1;
    param_10 = _e484;
    let _e485 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e486 = across;
    light_3 = vec3<f32>(dot(_e473, _e474), dot(_e479, _e480), dot(_e485, _e486));
    let _e489 = light_3;
    let _e493 = unnamed_1.skyLight[1i];
    let _e498 = unnamed.sun[3u];
    param_11 = ((max(_e489, vec3<f32>(0f, 0f, 0f)) * _e493.xyz) * _e498);
    let _e500 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e500;
}

fn debugDraw_u0028_() -> i32 {
    let _e344 = surfaceMode[2u];
    return i32(_e344);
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
    let _e358 = (*view);
    if (_e358 == 1i) {
        let _e360 = (*base);
        param_12 = _e360;
        let _e361 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e361;
    } else {
        let _e362 = (*view);
        if (_e362 == 2i) {
            let _e364 = (*n_1);
            c_3 = clamp(((_e364 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e371 = (*view);
            if (_e371 == 3i) {
                let _e373 = (*roughness);
                c_3 = vec3(_e373);
            } else {
                let _e375 = (*view);
                if (_e375 == 4i) {
                    let _e377 = world;
                    let _e379 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e377, _e379.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e388 = (*view);
                    if (_e388 == 5i) {
                        let _e390 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e390 + 1i)) * 10368889u) & 16777215u);
                        let _e395 = id;
                        let _e399 = id;
                        let _e404 = id;
                        c_3 = (vec3<f32>(f32((_e395 >> u32(16i))), f32(((_e399 >> u32(8i)) & 255u)), f32((_e404 & 255u))) / vec3(255f));
                    } else {
                        let _e410 = (*view);
                        if (_e410 == 6i) {
                            let _e412 = (*direct);
                            param_13 = _e412;
                            let _e413 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e413;
                        } else {
                            let _e414 = (*view);
                            if (_e414 == 7i) {
                                let _e416 = (*indirect);
                                param_14 = _e416;
                                let _e417 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e417;
                            } else {
                                let _e418 = (*view);
                                if (_e418 == 8i) {
                                    let _e420 = (*reflection);
                                    param_15 = _e420;
                                    let _e421 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e421;
                                } else {
                                    let _e422 = (*view);
                                    if (_e422 == 9i) {
                                        let _e424 = (*shadow);
                                        c_3 = vec3(_e424);
                                    } else {
                                        let _e426 = (*view);
                                        if (_e426 == 12i) {
                                            let _e428 = (*n_1);
                                            param_16 = _e428;
                                            let _e429 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e429;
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
    let _e430 = c_3;
    return vec4<f32>(_e430.x, _e430.y, _e430.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e349 = unnamed_1.rainMap[2i][1u];
    side = i32(_e349);
    let _e351 = side;
    let _e353 = (*at_1);
    (*at_1) = (_e353 & vec2((_e351 - 1i)));
    let _e356 = (*layer);
    let _e357 = side;
    let _e363 = (*at_1)[0u];
    let _e368 = (*at_1)[1u];
    let _e370 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e356 * (_e357 >> u32(2i)))) + (_e363 >> u32(2i))), _e368), 0i);
    let _e372 = (*at_1)[0u];
    let _e373 = (_e372 & 3i);
    return select(select(select(_e370[0i], _e370[1i], (1i == _e373)), _e370[2i], (2i == _e373)), _e370[3i], (3i == _e373));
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
    var phi_3250_: bool;

    let _e364 = (*layer_1);
    if (_e364 == 0i) {
        let _e369 = unnamed_1.rainMap[2i][2u];
        local_2 = _e369;
    } else {
        let _e373 = unnamed_1.rainMap[2i][3u];
        local_2 = _e373;
    }
    let _e374 = local_2;
    if (_e374 < 0.5f) {
        return 0f;
    }
    let _e376 = (*layer_1);
    let _e379 = unnamed_1.rainMap[_e376];
    window = _e379;
    let _e380 = (*p);
    let _e382 = window;
    let _e385 = (*p)[1u];
    let _e391 = unnamed_1.rainMap[2i][0u];
    let _e394 = (*n_2);
    at_2 = ((((_e380.xz + (_e382.zw * _e385)) / vec2(_e391)) + (_e394.xz * 1.5f)) - vec2(0.5f));
    let _e401 = (*p)[1u];
    let _e405 = unnamed_1.rainMap[2i][0u];
    let _e408 = (*n_2)[1u];
    height = (_e401 + ((1.5f * _e405) * _e408));
    let _e411 = at_2;
    first = floor(_e411);
    let _e413 = first;
    let _e414 = window;
    inside = (_e413 - _e414.xy);
    let _e417 = inside;
    let _e419 = any((_e417 < vec2<f32>(0f, 0f)));
    phi_3250_ = _e419;
    if !(_e419) {
        let _e421 = inside;
        let _e425 = unnamed_1.rainMap[2i][1u];
        phi_3250_ = any((_e421 >= vec2((_e425 - 1f))));
    }
    let _e431 = phi_3250_;
    if _e431 {
        return 0f;
    }
    let _e432 = first;
    texel = vec2<i32>(_e432);
    let _e434 = at_2;
    let _e435 = first;
    f = (_e434 - _e435);
    let _e437 = texel;
    param_17 = _e437;
    let _e438 = (*layer_1);
    param_18 = _e438;
    let _e439 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e440 = texel;
    param_19 = (_e440 + vec2<i32>(1i, 0i));
    let _e442 = (*layer_1);
    param_20 = _e442;
    let _e443 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e444 = texel;
    param_21 = (_e444 + vec2<i32>(0i, 1i));
    let _e446 = (*layer_1);
    param_22 = _e446;
    let _e447 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e448 = texel;
    param_23 = (_e448 + vec2<i32>(1i, 1i));
    let _e450 = (*layer_1);
    param_24 = _e450;
    let _e451 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e439, _e443, _e447, _e451);
    let _e453 = above;
    let _e454 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e453 > vec4(_e454)));
    let _e459 = covered[0u];
    let _e461 = covered[1u];
    let _e463 = f[0u];
    let _e466 = covered[2u];
    let _e468 = covered[3u];
    let _e470 = f[0u];
    let _e473 = f[1u];
    return mix(mix(_e459, _e461, _e463), mix(_e466, _e468, _e470), _e473);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e347 = (*v);
    let _e348 = (*v);
    length2_ = dot(_e347, _e348);
    let _e350 = length2_;
    if (_e350 > 0.00000000000000000001f) {
        let _e352 = (*v);
        let _e353 = length2_;
        local_3 = (_e352 * inverseSqrt(_e353));
    } else {
        let _e356 = (*fallback);
        local_3 = _e356;
    }
    let _e357 = local_3;
    return _e357;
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

    let _e357 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e357);
    let _e361 = unnamed_1.weatherData[2i];
    let _e366 = unnamed_1.weatherData[3i][3u];
    slant = (_e361.xy / vec2(max(_e366, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e370 = i;
        if (_e370 < 8i) {
            let _e372 = i;
            let _e373 = count_1;
            if (_e372 >= _e373) {
                break;
            }
            let _e375 = i;
            let _e380 = unnamed_1.weatherData[(4i + (2i * _e375))];
            lo = _e380.xyz;
            let _e382 = i;
            let _e387 = unnamed_1.weatherData[(5i + (2i * _e382))];
            hi = _e387.xyz;
            let _e390 = lo[1u];
            let _e392 = (*p_1)[1u];
            h = (_e390 - _e392);
            let _e394 = h;
            if (_e394 < 0f) {
                continue;
            }
            let _e396 = (*p_1);
            let _e398 = slant;
            let _e399 = h;
            q = (_e396.xz - (_e398 * _e399));
            let _e403 = q[0u];
            let _e405 = lo[0u];
            let _e408 = hi[0u];
            let _e410 = q[0u];
            let _e414 = q[1u];
            let _e416 = lo[2u];
            let _e419 = hi[2u];
            let _e421 = q[1u];
            inside_1 = min(min((_e403 - _e405), (_e408 - _e410)), min((_e414 - _e416), (_e419 - _e421)));
            let _e425 = h;
            edge = (0.08f + (0.03f * _e425));
            let _e428 = cover;
            let _e429 = edge;
            let _e431 = edge;
            let _e432 = inside_1;
            cover = max(_e428, smoothstep(-(_e429), _e431, _e432));
            continue;
        } else {
            break;
        }
        continuing {
            let _e435 = i;
            i = (_e435 + 1i);
        }
    }
    let _e437 = cover;
    return _e437;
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

    let _e359 = unnamed_1.weatherData[1i][2u];
    flash = _e359;
    let _e360 = flash;
    if (NO_WEATHER || (_e360 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e363 = world;
    param_25 = _e363;
    let _e364 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e365 = surfaceNormal;
    param_26 = _e365;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e366 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e367 = world;
    param_28 = _e367;
    param_29 = _e366;
    param_30 = 0i;
    let _e368 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e364, _e368);
    let _e370 = cover_1;
    open = (1f - (0.75f * _e370));
    let _e373 = flash;
    let _e374 = open;
    let _e378 = unnamed_1.weatherData[3i];
    let _e381 = (*base_1);
    let _e383 = (*metallic);
    let _e386 = (*ao);
    let _e389 = (*n_3)[1u];
    return (((((_e378.xyz * (_e373 * _e374)) * _e381) * (1f - _e383)) * _e386) * (0.35f + (0.65f * max(_e389, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e345 = (*uv_1);
    let _e346 = (*pitch);
    let _e351 = (*pitch);
    return ((vec2(1f) + (_e345 * (_e346 - 2f))) / vec2(_e351));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4067_: bool;

    let _e345 = (*ray);
    a = abs(_e345);
    let _e348 = a[0u];
    let _e350 = a[1u];
    let _e351 = (_e348 >= _e350);
    phi_4067_ = _e351;
    if _e351 {
        let _e353 = a[0u];
        let _e355 = a[2u];
        phi_4067_ = (_e353 >= _e355);
    }
    let _e358 = phi_4067_;
    if _e358 {
        let _e360 = (*ray)[0u];
        return select(1i, 0i, (_e360 >= 0f));
    }
    let _e364 = a[1u];
    let _e366 = a[2u];
    if (_e364 >= _e366) {
        let _e369 = (*ray)[1u];
        return select(3i, 2i, (_e369 >= 0f));
    }
    let _e373 = (*ray)[2u];
    return select(5i, 4i, (_e373 >= 0f));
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

    let _e353 = (*d_1);
    param_31 = _e353;
    let _e354 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e354;
    let _e355 = face;
    if (_e355 < 2i) {
        let _e357 = face;
        if (_e357 == 0i) {
            let _e360 = (*d_1)[2u];
            local_4 = -(_e360);
        } else {
            let _e363 = (*d_1)[2u];
            local_4 = _e363;
        }
        let _e364 = local_4;
        let _e366 = (*d_1)[1u];
        let _e370 = (*d_1)[0u];
        st = (vec2<f32>(_e364, -(_e366)) / vec2(abs(_e370)));
    } else {
        let _e374 = face;
        if (_e374 < 4i) {
            let _e377 = (*d_1)[0u];
            let _e378 = face;
            if (_e378 == 2i) {
                let _e381 = (*d_1)[2u];
                local_5 = _e381;
            } else {
                let _e383 = (*d_1)[2u];
                local_5 = -(_e383);
            }
            let _e385 = local_5;
            let _e388 = (*d_1)[1u];
            st = (vec2<f32>(_e377, _e385) / vec2(abs(_e388)));
        } else {
            let _e392 = face;
            if (_e392 == 4i) {
                let _e395 = (*d_1)[0u];
                local_6 = _e395;
            } else {
                let _e397 = (*d_1)[0u];
                local_6 = -(_e397);
            }
            let _e399 = local_6;
            let _e401 = (*d_1)[1u];
            let _e405 = (*d_1)[2u];
            st = (vec2<f32>(_e399, -(_e401)) / vec2(abs(_e405)));
        }
    }
    let _e409 = face;
    let _e412 = st;
    param_32 = ((_e412 * 0.5f) + vec2(0.5f));
    let _e416 = (*pitch_1);
    param_33 = _e416;
    let _e417 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e409), 0f) + _e417);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e352 = unnamed_1.localLights[0i][2u];
    c_4 = _e352;
    let _e356 = unnamed_1.localLights[0i][3u];
    s = _e356;
    let _e357 = c_4;
    let _e359 = (*direction)[0u];
    let _e361 = s;
    let _e363 = (*direction)[2u];
    let _e367 = (*direction)[1u];
    let _e368 = s;
    let _e370 = (*direction)[0u];
    let _e372 = c_4;
    let _e374 = (*direction)[2u];
    param_34 = vec3<f32>(((_e357 * _e359) - (_e361 * _e363)), _e367, ((_e368 * _e370) + (_e372 * _e374)));
    let _e378 = (*pitch_2);
    param_35 = _e378;
    let _e379 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e379;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e346 = (*face_1);
    let _e347 = (*layer_2);
    let _e352 = (*grid);
    let _e354 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e346 + vec2<f32>(0f, (6f + (8f * _e347)))) / _e352), 0f);
    return _e354.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e350 = (*roughness_1);
    row = (_e350 * 5f);
    let _e352 = (*face_2);
    let _e353 = row;
    let _e355 = (*layer_3);
    lo_1 = (_e352 + vec2<f32>(0f, (floor(_e353) + (8f * _e355))));
    let _e360 = (*face_2);
    let _e361 = row;
    let _e363 = (*layer_3);
    hi_1 = (_e360 + vec2<f32>(0f, (ceil(_e361) + (8f * _e363))));
    let _e368 = lo_1;
    let _e369 = (*grid_1);
    let _e371 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e368 / _e369), 0f);
    let _e373 = hi_1;
    let _e374 = (*grid_1);
    let _e376 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e373 / _e374), 0f);
    let _e378 = row;
    return mix(_e371.xyz, _e376.xyz, vec3(fract(_e378)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e353 = (*i_1);
    let _e358 = unnamed_1.reflectionData[(4i + (2i * _e353))];
    center = _e358.xyz;
    let _e360 = (*i_1);
    let _e365 = unnamed_1.reflectionData[(5i + (2i * _e360))];
    extents = _e365.xyz;
    let _e367 = center;
    let _e368 = extents;
    let _e370 = (*p_2);
    low = ((_e367 - _e368) - _e370);
    let _e372 = center;
    let _e373 = extents;
    let _e375 = (*p_2);
    high = ((_e372 + _e373) - _e375);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e377 = axis;
        if (_e377 < 3i) {
            let _e379 = axis;
            let _e381 = (*r)[_e379];
            if (abs(_e381) >= 0.000001f) {
                let _e384 = t;
                let _e385 = axis;
                let _e387 = low[_e385];
                let _e388 = axis;
                let _e390 = (*r)[_e388];
                let _e392 = axis;
                let _e394 = high[_e392];
                let _e395 = axis;
                let _e397 = (*r)[_e395];
                t = min(_e384, max((_e387 / _e390), (_e394 / _e397)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e401 = axis;
            axis = (_e401 + 1i);
        }
    }
    let _e403 = t;
    if (_e403 < 100000000000000000000000000000f) {
        let _e405 = (*p_2);
        let _e406 = (*r);
        let _e407 = t;
        let _e411 = center;
        local_7 = ((_e405 + (_e406 * max(_e407, 0f))) - _e411);
    } else {
        let _e413 = (*r);
        local_7 = _e413;
    }
    let _e414 = local_7;
    return _e414;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e350 = (*i_2);
    let _e355 = unnamed_1.reflectionData[(4i + (2i * _e350))];
    shape = _e355;
    let _e356 = (*i_2);
    let _e361 = unnamed_1.reflectionData[(5i + (2i * _e356))];
    size = _e361;
    let _e362 = size;
    let _e364 = (*p_3);
    let _e365 = shape;
    inside_2 = (_e362.xyz - abs((_e364 - _e365.xyz)));
    let _e371 = inside_2[0u];
    let _e373 = inside_2[1u];
    let _e375 = inside_2[2u];
    margin = min(_e371, min(_e373, _e375));
    let _e378 = margin;
    if (_e378 <= 0f) {
        return 0f;
    }
    let _e381 = shape[3u];
    if (_e381 > 0f) {
        let _e383 = margin;
        let _e385 = shape[3u];
        local_8 = min((_e383 / _e385), 1f);
    } else {
        local_8 = 1f;
    }
    let _e388 = local_8;
    return _e388;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e346 = (*d_2);
    a_1 = abs(_e346);
    let _e348 = (*d_2);
    let _e351 = a_1[0u];
    let _e353 = a_1[1u];
    let _e356 = a_1[2u];
    p_4 = (_e348.xy / vec2(((_e351 + _e353) + _e356)));
    let _e361 = (*d_2)[2u];
    if (_e361 < 0f) {
        let _e363 = p_4;
        let _e369 = p_4[0u];
        let _e373 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e363.yx)) * vec2<f32>(select(-1f, 1f, (_e369 >= 0f)), select(-1f, 1f, (_e373 >= 0f))));
    }
    let _e378 = p_4;
    return ((_e378 * 0.5f) + vec2(0.5f));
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

    let _e391 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e391.xyz);
    let _e395 = count_2[0u];
    if (_e395 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e399 = unnamed_1.bakedLight[2i];
    spacing = _e399.xyz;
    let _e401 = count_2;
    last_1 = vec3<f32>((_e401 - vec3(1i)));
    let _e405 = world;
    let _e408 = unnamed_1.bakedLight[1i];
    let _e411 = spacing;
    cell_1 = ((_e405 - _e408.xyz) / _e411);
    let _e413 = cell_1;
    let _e415 = cell_1;
    let _e416 = last_1;
    beyond_1 = max(max(-(_e413), (_e415 - _e416)), vec3<f32>(0f, 0f, 0f));
    let _e421 = beyond_1[0u];
    let _e423 = beyond_1[1u];
    let _e425 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e421, max(_e423, _e425)))), 1f);
    let _e431 = inside_3;
    if (_e431 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e434 = spacing[0u];
    let _e436 = spacing[1u];
    let _e438 = spacing[2u];
    nearest = min(_e434, min(_e436, _e438));
    let _e441 = world;
    let _e442 = (*n_4);
    let _e444 = (*v_1);
    let _e448 = nearest;
    from_ = (_e441 + ((((_e442 * 0.6f) + (_e444 * 0.4f)) * 0.25f) * _e448));
    let _e451 = cell_1;
    let _e453 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e451), vec3<f32>(0f, 0f, 0f), _e453));
    let _e456 = cell_1;
    let _e457 = low_1;
    part = clamp((_e456 - vec3<f32>(_e457)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e464 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e464) / 8i);
    let _e467 = (*n_4);
    across_1 = vec4<f32>(1f, _e467.x, _e467.y, _e467.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e472 = i_3;
        if (_e472 < 8i) {
            let _e474 = i_3;
            let _e476 = i_3;
            let _e480 = i_3;
            corner = vec3<i32>((_e474 & 1i), ((_e476 >> u32(1i)) & 1i), (_e480 >> u32(2i)));
            let _e484 = part;
            let _e487 = part;
            let _e488 = corner;
            share = mix((vec3(1f) - _e484), _e487, vec3<f32>(_e488));
            let _e492 = share[0u];
            let _e494 = share[1u];
            let _e497 = share[2u];
            weight = ((_e492 * _e494) * _e497);
            let _e499 = weight;
            if (_e499 < 0.0001f) {
                continue;
            }
            let _e501 = low_1;
            let _e502 = corner;
            let _e504 = count_2;
            at_3 = min((_e501 + _e502), (_e504 - vec3(1i)));
            let _e509 = at_3[2u];
            let _e511 = count_2[1u];
            let _e514 = at_3[1u];
            let _e517 = count_2[0u];
            let _e520 = at_3[0u];
            index_1 = ((((_e509 * _e511) + _e514) * _e517) + _e520);
            let _e522 = index_1;
            let _e523 = columns_1;
            x_2 = ((_e522 - (i32(floor((f32(_e522) / f32(_e523)))) * _e523)) * 8i);
            let _e535 = unnamed_1.bakedLight[1i][3u];
            let _e537 = index_1;
            let _e538 = columns_1;
            y_2 = (i32(_e535) + ((_e537 / _e538) * 9i));
            let _e544 = unnamed_1.bakedLight[1i];
            let _e546 = at_3;
            let _e548 = spacing;
            probe = (_e544.xyz + (vec3<f32>(_e546) * _e548));
            let _e551 = probe;
            let _e552 = world;
            param_36 = (_e551 - _e552);
            let _e554 = (*n_4);
            param_37 = _e554;
            let _e555 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e556 = (*n_4);
            facing = ((0.5f * dot(_e555, _e556)) + 0.5f);
            let _e560 = facing;
            let _e561 = facing;
            let _e564 = weight;
            weight = (_e564 * ((_e560 * _e561) + 0.05f));
            let _e566 = from_;
            let _e567 = probe;
            away_1 = (_e566 - _e567);
            let _e569 = away_1;
            range = length(_e569);
            let _e571 = x_2;
            let _e573 = y_2;
            let _e579 = away_1;
            param_38 = _e579;
            let _e580 = (*n_4);
            param_39 = _e580;
            let _e581 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e581;
            let _e582 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e571), f32((_e573 + 1i))) + vec2(1f)) + (_e582 * 6f));
            let _e587 = unnamed_1.bakedLight[0i];
            let _e589 = tile;
            let _e591 = textureDimensions(environmentMapTexture, 0i);
            let _e595 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e587.xy + _e589) / vec2<f32>(vec2<i32>(_e591))), 0f);
            moments = _e595.xy;
            let _e597 = range;
            let _e599 = moments[0u];
            if (_e597 > _e599) {
                let _e602 = moments[1u];
                let _e604 = moments[0u];
                let _e606 = moments[0u];
                variance = abs((_e602 - (_e604 * _e606)));
                let _e610 = range;
                let _e612 = moments[0u];
                past = (_e610 - _e612);
                let _e614 = variance;
                let _e615 = variance;
                let _e616 = past;
                let _e617 = past;
                seen = (_e614 / max((_e615 + (_e616 * _e617)), 0.00000001f));
                let _e622 = seen;
                let _e623 = seen;
                let _e625 = seen;
                let _e628 = weight;
                weight = (_e628 * max(((_e622 * _e623) * _e625), 0.0001f));
            }
            let _e630 = x_2;
            param_41 = (_e630 + 3i);
            let _e632 = y_2;
            param_42 = _e632;
            let _e633 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e633.x < 0.5f) {
                let _e636 = weight;
                weight = (_e636 * 0.001f);
            }
            let _e638 = weight;
            let _e639 = x_2;
            param_43 = _e639;
            let _e640 = y_2;
            param_44 = _e640;
            let _e641 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e642 = across_1;
            let _e644 = x_2;
            param_45 = (_e644 + 1i);
            let _e646 = y_2;
            param_46 = _e646;
            let _e647 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e648 = across_1;
            let _e650 = x_2;
            param_47 = (_e650 + 2i);
            let _e652 = y_2;
            param_48 = _e652;
            let _e653 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e654 = across_1;
            let _e659 = light_4;
            light_4 = (_e659 + (max(vec3<f32>(dot(_e641, _e642), dot(_e647, _e648), dot(_e653, _e654)), vec3<f32>(0f, 0f, 0f)) * _e638));
            let _e661 = weight;
            let _e662 = total;
            total = (_e662 + _e661);
            continue;
        } else {
            break;
        }
        continuing {
            let _e664 = i_3;
            i_3 = (_e664 + 1i);
        }
    }
    let _e666 = light_4;
    let _e667 = total;
    let _e670 = (_e666 / vec3(max(_e667, 0.000000000001f)));
    let _e671 = inside_3;
    return vec4<f32>(_e670.x, _e670.y, _e670.z, _e671);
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
    let _e359 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e359);
    let _e361 = chart;
    let _e362 = width;
    let _e373 = unnamed_1.bakedLight[2i][3u];
    let _e375 = chart;
    let _e376 = width;
    param_49 = (_e361 - (i32(floor((f32(_e361) / f32(_e362)))) * _e362));
    param_50 = (i32(_e373) + (_e375 / _e376));
    let _e379 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e379;
    let _e382 = unnamed_1.bakedLight[0i];
    let _e384 = place;
    let _e389 = place;
    at_4 = (((_e382.xy + _e384.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e389.zw - vec2(1f))));
    let _e395 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e395));
    let _e398 = at_4;
    let _e399 = size_1;
    let _e401 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e398 / _e399), 0f);
    light_5 = _e401.xyz;
    let _e403 = at_4;
    let _e407 = unnamed_1.bakedLight[0i][3u];
    let _e410 = size_1;
    let _e412 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e403 + vec2<f32>(0f, _e407)) / _e410), 0f);
    from_1 = _e412.xyz;
    let _e414 = from_1;
    let _e415 = surfaceNormal;
    param_51 = _e415;
    let _e416 = (*n_5);
    param_52 = _e416;
    let _e417 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e414, _e417), 0f));
    let _e421 = light_5;
    let _e422 = from_1;
    let _e423 = (*n_5);
    let _e426 = flatLight;
    return (_e421 * clamp(((1f + dot(_e422, _e423)) / _e426), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_7445_: bool;

    phi_7445_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e353 = unnamed_1.bakedLight[0i][2u];
        phi_7445_ = (_e353 < 0.5f);
    }
    let _e356 = phi_7445_;
    if _e356 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e359 = unnamed_1.skyLight[1i];
    let _e360 = _e359.xyz;
    if false {
        let _e365 = (*n_6);
        param_53 = _e365;
        let _e366 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e366.x, _e366.y, _e366.z, 1f);
    } else {
        let _e371 = (*n_6);
        param_54 = _e371;
        let _e372 = (*v_2);
        param_55 = _e372;
        let _e373 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e373;
    }
    let _e374 = local_9;
    return (vec4<f32>(_e360.x, _e360.y, _e360.z, 1f) * _e374);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6938_: bool;

    phi_6938_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e347 = unnamed_1.reflectionData[3i][0u];
        phi_6938_ = (_e347 < 0.5f);
    }
    let _e350 = phi_6938_;
    if _e350 {
        return 1f;
    }
    let _e351 = gl_FragCoord_1;
    let _e354 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e351.xy), 0i);
    return _e354.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e345 = (*ndc_1);
    uv_2 = ((_e345.xy * 0.5f) + vec2(0.5f));
    let _e351 = uv_2[1u];
    uv_2[1u] = (1f - _e351);
    let _e354 = uv_2;
    return _e354;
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
    var phi_6315_: bool;
    var phi_6322_: bool;
    var phi_6330_: bool;
    var phi_6337_: bool;
    var phi_6495_: bool;
    var phi_6516_: bool;

    let _e402 = unnamed_1.reflectionData[0i];
    settings = _e402;
    let _e405 = unnamed_1.reflectionData[1i];
    history = _e405;
    phi_6315_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e410 = unnamed_1.reflectionData[3i][1u];
        phi_6315_ = (_e410 < 0.5f);
    }
    let _e413 = phi_6315_;
    phi_6322_ = _e413;
    if !(_e413) {
        let _e416 = history[2u];
        phi_6322_ = (_e416 < 0.5f);
    }
    let _e419 = phi_6322_;
    phi_6330_ = _e419;
    if !(_e419) {
        let _e421 = (*roughness_2);
        let _e423 = history[0u];
        phi_6330_ = (_e421 >= _e423);
    }
    let _e426 = phi_6330_;
    phi_6337_ = _e426;
    if !(_e426) {
        let _e429 = settings[0u];
        phi_6337_ = (_e429 <= 0f);
    }
    let _e432 = phi_6337_;
    if _e432 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e433 = (*v_3);
    let _e435 = (*n_7);
    r_1 = reflect(-(_e433), _e435);
    let _e438 = history[0u];
    let _e441 = history[0u];
    let _e442 = (*roughness_2);
    let _e445 = r_1;
    let _e446 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e438), _e441, _e442)) * (1f - smoothstep(0.55f, 0.9f, dot(_e445, _e446))));
    let _e451 = fade;
    if (_e451 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e454 = settings[1u];
    reach_1 = _e454;
    let _e456 = settings[3u];
    thickness = _e456;
    let _e458 = settings[2u];
    steps = i32(_e458);
    let _e461 = unnamed.camera;
    let _e463 = world;
    eyeDistance = distance(_e461.xyz, _e463);
    let _e465 = world;
    let _e466 = (*n_7);
    let _e467 = eyeDistance;
    start = (_e465 + (_e466 * max(0.01f, (0.002f * _e467))));
    let _e474 = unnamed_1.reflectionMatrices[0i];
    let _e475 = start;
    origin = (_e474 * vec4<f32>(_e475.x, _e475.y, _e475.z, 1f));
    let _e483 = unnamed_1.reflectionMatrices[0i];
    let _e484 = r_1;
    along = (_e483 * vec4<f32>(_e484.x, _e484.y, _e484.z, 0f));
    let _e491 = history[1u];
    if (_e491 < 0f) {
        local_10 = 0f;
    } else {
        let _e493 = gl_FragCoord_1;
        let _e496 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e493.xy + vec2((5.588238f * _e496))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e504 = local_10;
    early = _e504;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e505 = k;
        if (_e505 <= 64i) {
            let _e507 = k;
            let _e508 = steps;
            if (_e507 > _e508) {
                break;
            }
            let _e510 = k;
            let _e512 = early;
            let _e514 = steps;
            f_1 = ((f32(_e510) - _e512) / f32(_e514));
            let _e517 = reach_1;
            let _e518 = f_1;
            let _e520 = f_1;
            t_1 = ((_e517 * _e518) * _e520);
            let _e522 = origin;
            let _e523 = along;
            let _e524 = t_1;
            clip = (_e522 + (_e523 * _e524));
            let _e528 = clip[3u];
            if (_e528 <= 0f) {
                break;
            }
            let _e530 = clip;
            let _e533 = clip[3u];
            ndc_2 = (_e530.xyz / vec3(_e533));
            let _e536 = ndc_2;
            let _e540 = any((abs(_e536.xy) > vec2<f32>(1f, 1f)));
            phi_6495_ = _e540;
            if !(_e540) {
                let _e543 = ndc_2[2u];
                phi_6495_ = (_e543 < 0f);
            }
            let _e546 = phi_6495_;
            if _e546 {
                break;
            }
            let _e547 = ndc_2;
            param_56 = _e547;
            let _e548 = historyUV_u0028_vf3_u003b((&param_56));
            let _e549 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e548, 0f);
            d_3 = _e549.x;
            let _e551 = d_3;
            let _e552 = (_e551 > 0f);
            phi_6516_ = _e552;
            if _e552 {
                let _e553 = d_3;
                let _e555 = ndc_2[2u];
                phi_6516_ = (_e553 > _e555);
            }
            let _e558 = phi_6516_;
            if _e558 {
                let _e561 = unnamed_1.reflectionMatrices[1i];
                let _e562 = ndc_2;
                let _e563 = _e562.xy;
                let _e564 = d_3;
                h_1 = (_e561 * vec4<f32>(_e563.x, _e563.y, _e564, 1f));
                let _e570 = unnamed.camera;
                let _e572 = start;
                let _e573 = r_1;
                let _e574 = t_1;
                let _e579 = unnamed.camera;
                let _e581 = h_1;
                let _e584 = h_1[3u];
                gap_1 = (distance(_e570.xyz, (_e572 + (_e573 * _e574))) - distance(_e579.xyz, (_e581.xyz / vec3(_e584))));
                let _e589 = gap_1;
                let _e590 = thickness;
                let _e591 = t_1;
                let _e592 = last_2;
                if (_e589 < (_e590 + (_e591 - _e592))) {
                    let _e596 = t_1;
                    found = _e596;
                    break;
                }
            }
            let _e597 = t_1;
            last_2 = _e597;
            continue;
        } else {
            break;
        }
        continuing {
            let _e598 = k;
            k = (_e598 + 1i);
        }
    }
    let _e600 = found;
    if (_e600 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e602 = last_2;
    lo_2 = _e602;
    let _e603 = found;
    hi_2 = _e603;
    k_1 = 0i;
    loop {
        let _e604 = k_1;
        if (_e604 < 6i) {
            let _e606 = lo_2;
            let _e607 = hi_2;
            mid = (0.5f * (_e606 + _e607));
            let _e610 = origin;
            let _e611 = along;
            let _e612 = mid;
            clip_1 = (_e610 + (_e611 * _e612));
            let _e615 = clip_1;
            let _e618 = clip_1[3u];
            ndc_3 = (_e615.xyz / vec3(_e618));
            let _e621 = ndc_3;
            param_57 = _e621;
            let _e622 = historyUV_u0028_vf3_u003b((&param_57));
            let _e623 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e622, 0f);
            d_4 = _e623.x;
            let _e625 = d_4;
            let _e627 = ndc_3[2u];
            if (_e625 > _e627) {
                let _e629 = mid;
                hi_2 = _e629;
            } else {
                let _e630 = mid;
                lo_2 = _e630;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e631 = k_1;
            k_1 = (_e631 + 1i);
        }
    }
    let _e633 = origin;
    let _e634 = along;
    let _e635 = hi_2;
    clip_2 = (_e633 + (_e634 * _e635));
    let _e638 = clip_2;
    let _e641 = clip_2[3u];
    ndc_4 = (_e638.xyz / vec3(_e641));
    let _e644 = ndc_4;
    param_58 = _e644;
    let _e645 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e645;
    let _e646 = uv_3;
    let _e647 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e646, 0f);
    d_5 = _e647.x;
    let _e649 = d_5;
    if (_e649 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e653 = unnamed_1.reflectionMatrices[1i];
    let _e654 = ndc_4;
    let _e655 = _e654.xy;
    let _e656 = d_5;
    h_2 = (_e653 * vec4<f32>(_e655.x, _e655.y, _e656, 1f));
    let _e661 = h_2;
    let _e664 = h_2[3u];
    hit_1 = (_e661.xyz / vec3(_e664));
    let _e669 = unnamed_1.reflectionMatrices[2i];
    let _e670 = hit_1;
    before = (_e669 * vec4<f32>(_e670.x, _e670.y, _e670.z, 1f));
    let _e677 = before[3u];
    if (_e677 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e679 = before;
    let _e682 = before[3u];
    previous = (_e679.xyz / vec3(_e682));
    let _e685 = previous;
    if any((abs(_e685.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e690 = previous;
    param_59 = _e690;
    let _e691 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e691;
    let _e692 = back;
    let _e693 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e692, 0f);
    pd = _e693.x;
    let _e695 = pd;
    if (_e695 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e699 = unnamed_1.reflectionMatrices[3i];
    let _e700 = previous;
    let _e701 = _e700.xy;
    let _e702 = pd;
    ph = (_e699 * vec4<f32>(_e701.x, _e701.y, _e702, 1f));
    let _e707 = thickness;
    let _e710 = unnamed.camera;
    let _e712 = hit_1;
    tolerance = max((0.5f * _e707), (0.02f * distance(_e710.xyz, _e712)));
    let _e716 = ph;
    let _e719 = ph[3u];
    let _e722 = hit_1;
    let _e724 = tolerance;
    if (distance((_e716.xyz / vec3(_e719)), _e722) > _e724) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e726 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e726));
    let _e729 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e729));
    let _e734 = back;
    let _e735 = size_2;
    let _e738 = limit;
    let _e740 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e734, (vec2(0.5f) / _e735), _e738), 0f);
    c_5 = _e740.xyz;
    let _e742 = (*roughness_2);
    let _e743 = (*roughness_2);
    let _e745 = hi_2;
    let _e748 = unnamed.camera;
    let _e750 = hit_1;
    spread = min((((_e742 * _e743) * _e745) / max(distance(_e748.xyz, _e750), 0.1f)), 0.05f);
    let _e755 = spread;
    let _e757 = size_2[1u];
    if ((_e755 * _e757) >= 1f) {
        let _e760 = spread;
        let _e762 = size_2[1u];
        let _e765 = size_2[0u];
        let _e767 = spread;
        o = vec2<f32>(((_e760 * _e762) / _e765), _e767);
        let _e769 = back;
        let _e770 = o;
        let _e772 = size_2;
        let _e775 = limit;
        let _e777 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e769 + _e770), (vec2(0.5f) / _e772), _e775), 0f);
        let _e779 = c_5;
        c_5 = (_e779 + _e777.xyz);
        let _e781 = back;
        let _e782 = o;
        let _e784 = size_2;
        let _e787 = limit;
        let _e789 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e781 - _e782), (vec2(0.5f) / _e784), _e787), 0f);
        let _e791 = c_5;
        c_5 = (_e791 + _e789.xyz);
        let _e793 = back;
        let _e795 = o[0u];
        let _e797 = o[1u];
        let _e801 = size_2;
        let _e804 = limit;
        let _e806 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e793 + vec2<f32>(_e795, -(_e797))), (vec2(0.5f) / _e801), _e804), 0f);
        let _e808 = c_5;
        c_5 = (_e808 + _e806.xyz);
        let _e810 = back;
        let _e812 = o[0u];
        let _e815 = o[1u];
        let _e818 = size_2;
        let _e821 = limit;
        let _e823 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e810 + vec2<f32>(-(_e812), _e815)), (vec2(0.5f) / _e818), _e821), 0f);
        let _e825 = c_5;
        c_5 = (_e825 + _e823.xyz);
        let _e827 = c_5;
        c_5 = (_e827 * 0.2f);
    }
    let _e830 = surfaceMode[1u];
    if (_e830 < 0.5f) {
        let _e832 = c_5;
        param_60 = _e832;
        let _e833 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e833;
    }
    let _e836 = unnamed.sun[3u];
    let _e838 = c_5;
    c_5 = (_e838 / vec3(max(_e836, 0.000001f)));
    let _e841 = uv_3;
    let _e842 = uv_3;
    let _e846 = back;
    let _e847 = back;
    edge_1 = min(min(_e841, (vec2(1f) - _e842)), min(_e846, (vec2(1f) - _e847)));
    let _e852 = fade;
    let _e854 = edge_1[0u];
    let _e856 = edge_1[1u];
    confidence = (_e852 * smoothstep(0f, 0.06f, min(_e854, _e856)));
    let _e860 = hi_2;
    let _e861 = reach_1;
    let _e865 = confidence;
    confidence = (_e865 * (1f - smoothstep(0.75f, 1f, (_e860 / _e861))));
    let _e867 = c_5;
    let _e868 = max(_e867, vec3<f32>(0f, 0f, 0f));
    let _e869 = confidence;
    let _e871 = settings[0u];
    return vec4<f32>(_e868.x, _e868.y, _e868.z, (_e869 * _e871));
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

    let _e413 = unnamed_1.localLights[0i][1u];
    intensity = _e413;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e414 = (*n_8);
    param_61 = _e414;
    let _e415 = (*v_4);
    param_62 = _e415;
    let _e416 = (*roughness_3);
    param_63 = _e416;
    let _e417 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e417;
    let _e418 = screenOcclusion_u0028_();
    let _e419 = (*ao_1);
    (*ao_1) = (_e419 * _e418);
    let _e421 = (*n_8);
    param_64 = _e421;
    let _e422 = (*v_4);
    param_65 = _e422;
    let _e423 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e423;
    let _e424 = intensity;
    if (_e424 < 0f) {
        let _e426 = baked;
        let _e429 = baked[3u];
        let _e432 = (*base_2);
        let _e434 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e426.xyz, vec3(_e429)) * _e432) * (1f - _e434));
        let _e438 = traced[3u];
        if (_e438 > 0f) {
            let _e440 = (*n_8);
            let _e441 = (*v_4);
            nv = clamp(dot(_e440, _e441), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e444 = (*roughness_3);
            let _e445 = c0_;
            let _e447 = c1_;
            q_1 = ((_e445 * _e444) + _e447);
            let _e450 = q_1[0u];
            let _e452 = q_1[0u];
            let _e454 = nv;
            let _e459 = q_1[0u];
            let _e462 = q_1[1u];
            a004_ = ((min((_e450 * _e452), exp2((-9.28f * _e454))) * _e459) + _e462);
            let _e464 = a004_;
            let _e466 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e464) + _e466.zw);
            let _e469 = traced;
            let _e472 = traced[3u];
            let _e474 = (*base_2);
            let _e475 = (*metallic_1);
            let _e479 = ab[0u];
            let _e482 = ab[1u];
            let _e483 = (*metallic_1);
            let _e489 = (*ao_1);
            (*reflection_1) = (((_e469.xyz * _e472) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e474, vec3(_e475)) * _e479) + vec3((_e482 * mix(1f, 1f, _e483))))) * _e489);
        }
        let _e491 = ambient;
        let _e492 = (*ao_1);
        let _e494 = (*reflection_1);
        return ((_e491 * _e492) + _e494);
    }
    let _e499 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e499, 1f);
    let _e501 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e501));
    let _e504 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e504).x) / 6f);
    let _e512 = unnamed_1.bakedLight[3i][3u];
    if (_e512 > 0f) {
        let _e517 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e517;
        let _e518 = textureDimensions(environmentMapTexture, 0i);
        let _e521 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e518)) / vec2(_e521));
    }
    let _e524 = (*v_4);
    let _e526 = (*n_8);
    r_2 = reflect(-(_e524), _e526);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e531 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e531);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e533 = i_4;
        if (_e533 < 4i) {
            let _e535 = i_4;
            let _e536 = probes;
            let _e538 = rest;
            if ((_e535 >= _e536) || (_e538 <= 0f)) {
                break;
            }
            let _e541 = i_4;
            param_66 = _e541;
            let _e542 = world;
            param_67 = _e542;
            let _e543 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e544 = rest;
            w = min(_e543, _e544);
            let _e546 = w;
            if (_e546 <= 0f) {
                continue;
            }
            let _e548 = w;
            let _e549 = i_4;
            let _e555 = unnamed_1.reflectionData[(5i + (2i * _e549))][3u];
            scale = (_e548 * _e555);
            let _e557 = scale;
            let _e558 = i_4;
            param_68 = _e558;
            let _e559 = world;
            param_69 = _e559;
            let _e560 = r_2;
            param_70 = _e560;
            let _e561 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e561;
            let _e562 = pitch_3;
            param_72 = _e562;
            let _e563 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e564 = i_4;
            param_73 = _e563;
            param_74 = f32((_e564 + 1i));
            let _e567 = (*roughness_3);
            param_75 = _e567;
            let _e568 = grid_2;
            param_76 = _e568;
            let _e569 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e571 = prefiltered;
            prefiltered = (_e571 + (_e569 * _e557));
            let _e573 = scale;
            let _e574 = (*n_8);
            param_77 = _e574;
            let _e575 = pitch_3;
            param_78 = _e575;
            let _e576 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e577 = i_4;
            param_79 = _e576;
            param_80 = f32((_e577 + 1i));
            let _e580 = grid_2;
            param_81 = _e580;
            let _e581 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e583 = irradianceOverPi;
            irradianceOverPi = (_e583 + (_e581 * _e573));
            let _e585 = w;
            let _e586 = rest;
            rest = (_e586 - _e585);
            continue;
        } else {
            break;
        }
        continuing {
            let _e588 = i_4;
            i_4 = (_e588 + 1i);
        }
    }
    let _e590 = rest;
    if (_e590 > 0f) {
        let _e592 = rest;
        let _e593 = intensity;
        let _e595 = r_2;
        param_82 = _e595;
        let _e596 = pitch_3;
        param_83 = _e596;
        let _e597 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e597;
        param_85 = 0f;
        let _e598 = (*roughness_3);
        param_86 = _e598;
        let _e599 = grid_2;
        param_87 = _e599;
        let _e600 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e602 = prefiltered;
        prefiltered = (_e602 + (_e600 * (_e592 * _e593)));
        let _e604 = rest;
        let _e605 = intensity;
        let _e607 = (*n_8);
        param_88 = _e607;
        let _e608 = pitch_3;
        param_89 = _e608;
        let _e609 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e609;
        param_91 = 0f;
        let _e610 = grid_2;
        param_92 = _e610;
        let _e611 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e613 = irradianceOverPi;
        irradianceOverPi = (_e613 + (_e611 * (_e604 * _e605)));
    }
    let _e616 = baked[3u];
    if (_e616 > 0f) {
        let _e618 = baked;
        let _e621 = irradianceOverPi;
        dark = min(1f, (dot(_e618.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e621, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e626 = dark;
        let _e628 = baked[3u];
        let _e630 = prefiltered;
        prefiltered = (_e630 * mix(1f, _e626, _e628));
        let _e632 = irradianceOverPi;
        let _e633 = baked;
        let _e636 = baked[3u];
        irradianceOverPi = mix(_e632, _e633.xyz, vec3(_e636));
    }
    let _e639 = prefiltered;
    let _e640 = traced;
    let _e643 = traced[3u];
    prefiltered = mix(_e639, _e640.xyz, vec3(_e643));
    let _e646 = (*n_8);
    let _e647 = (*v_4);
    let _e650 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e646, _e647), 0f, 1f), _e650);
    let _e652 = pitch_3;
    param_94 = _e652;
    let _e653 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e653;
    let _e654 = lut;
    let _e656 = grid_2;
    let _e658 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e654 + vec2<f32>(0f, 7f)) / _e656), 0f);
    ab_1 = _e658.xy;
    let _e660 = (*base_2);
    let _e661 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e660, vec3(_e661));
    let _e664 = f0_;
    let _e666 = ab_1[0u];
    let _e669 = ab_1[1u];
    let _e670 = (*metallic_1);
    f_2 = ((_e664 * _e666) + vec3((_e669 * mix(1f, 1f, _e670))));
    let _e675 = (*ao_1);
    let _e676 = prefiltered;
    let _e678 = f_2;
    (*reflection_1) = ((_e676 * _e675) * _e678);
    let _e680 = (*reflection_1);
    let _e681 = (*ao_1);
    let _e682 = irradianceOverPi;
    let _e684 = (*base_2);
    let _e686 = (*metallic_1);
    let _e689 = f_2;
    return (_e680 + ((((_e682 * _e681) * _e684) * (1f - _e686)) * (vec3(1f) - _e689)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e350 = (*areaShare);
    (*areaShare) = clamp(_e350, 0.000001f, 0.9999f);
    let _e352 = (*upright);
    let _e353 = (*upright);
    let _e355 = (*areaShare);
    if ((_e352 * _e353) > _e355) {
        let _e357 = (*upright);
        return max(_e357, 0f);
    }
    let _e359 = (*upright);
    let _e360 = (*upright);
    areaSlope = sqrt(max((1f - (_e359 * _e360)), 0.000001f));
    let _e365 = (*areaShare);
    areaCot = sqrt(((1f / _e365) - 1f));
    let _e369 = areaCot;
    let _e371 = (*upright);
    let _e373 = areaSlope;
    areaCut = clamp(((-(_e369) * _e371) / _e373), -1f, 1f);
    let _e376 = areaSlope;
    let _e377 = areaCut;
    let _e378 = areaCut;
    areaChord = (_e376 * sqrt((1f - (_e377 * _e378))));
    let _e383 = (*upright);
    let _e384 = areaCut;
    let _e387 = areaCot;
    let _e388 = areaChord;
    let _e391 = (*areaShare);
    let _e393 = areaChord;
    let _e394 = areaCot;
    areaSum = ((((_e383 * acos(_e384)) - (_e387 * _e388)) * _e391) + atan2(_e393, _e394));
    let _e397 = areaSum;
    let _e398 = (*areaShare);
    return max(0f, (_e397 / (3.1415927f * _e398)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_11: f32;

    let _e348 = (*a_2);
    let _e349 = (*b);
    areaPerp = cross(_e348, _e349);
    let _e351 = areaPerp;
    areaSine = length(_e351);
    let _e353 = areaPerp;
    let _e354 = areaSine;
    if (_e354 > 0.0001f) {
        let _e356 = areaSine;
        let _e357 = (*a_2);
        let _e358 = (*b);
        let _e361 = areaSine;
        local_11 = (atan2(_e356, dot(_e357, _e358)) / _e361);
    } else {
        local_11 = 1f;
    }
    let _e363 = local_11;
    return (_e353 * _e363);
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

    let _e360 = (*areaCenter);
    let _e361 = (*areaSide);
    let _e363 = (*areaRise);
    a_3 = normalize(((_e360 - _e361) - _e363));
    let _e366 = (*areaCenter);
    let _e367 = (*areaSide);
    let _e369 = (*areaRise);
    b_1 = normalize(((_e366 + _e367) - _e369));
    let _e372 = (*areaCenter);
    let _e373 = (*areaSide);
    let _e375 = (*areaRise);
    c_6 = normalize(((_e372 + _e373) + _e375));
    let _e378 = (*areaCenter);
    let _e379 = (*areaSide);
    let _e381 = (*areaRise);
    d_6 = normalize(((_e378 - _e379) + _e381));
    let _e384 = a_3;
    param_95 = _e384;
    let _e385 = b_1;
    param_96 = _e385;
    let _e386 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
    let _e387 = b_1;
    param_97 = _e387;
    let _e388 = c_6;
    param_98 = _e388;
    let _e389 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_97), (&param_98));
    let _e391 = c_6;
    param_99 = _e391;
    let _e392 = d_6;
    param_100 = _e392;
    let _e393 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    let _e395 = d_6;
    param_101 = _e395;
    let _e396 = a_3;
    param_102 = _e396;
    let _e397 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    total_1 = ((((_e386 + _e389) + _e393) + _e397) * 0.5f);
    let _e400 = total_1;
    let _e401 = (*areaCenter);
    if (dot(_e400, _e401) < 0f) {
        let _e404 = total_1;
        local_12 = -(_e404);
    } else {
        let _e406 = total_1;
        local_12 = _e406;
    }
    let _e407 = local_12;
    return _e407;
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

    let _e396 = (*v_5);
    let _e398 = (*n_9);
    areaMirror = reflect(-(_e396), _e398);
    let _e400 = areaMirror;
    let _e401 = (*areaFacing);
    slant_1 = dot(_e400, _e401);
    let _e403 = (*areaCenter_1);
    let _e404 = (*areaFacing);
    areaAhead = dot(_e403, _e404);
    let _e406 = slant_1;
    if (_e406 < -0.0001f) {
        let _e408 = areaAhead;
        let _e409 = slant_1;
        local_13 = (_e408 / _e409);
    } else {
        let _e411 = (*areaCenter_1);
        local_13 = (10000f * length(_e411));
    }
    let _e414 = local_13;
    reach_2 = _e414;
    let _e415 = areaMirror;
    let _e416 = reach_2;
    let _e418 = (*areaCenter_1);
    areaPoint = ((_e415 * _e416) - _e418);
    let _e420 = (*areaCenter_1);
    let _e421 = (*areaSide_1);
    let _e422 = areaPoint;
    let _e423 = (*areaSide_1);
    let _e425 = (*areaSide_1);
    let _e426 = (*areaSide_1);
    let _e432 = (*areaRise_1);
    let _e433 = areaPoint;
    let _e434 = (*areaRise_1);
    let _e436 = (*areaRise_1);
    let _e437 = (*areaRise_1);
    nearest_1 = ((_e420 + (_e421 * clamp((dot(_e422, _e423) / dot(_e425, _e426)), -1f, 1f))) + (_e432 * clamp((dot(_e433, _e434) / dot(_e436, _e437)), -1f, 1f)));
    let _e443 = nearest_1;
    l = normalize(_e443);
    let _e445 = (*v_5);
    let _e446 = l;
    param_103 = (_e445 + _e446);
    let _e448 = (*n_9);
    param_104 = _e448;
    let _e449 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    h_3 = _e449;
    let _e450 = (*n_9);
    let _e451 = l;
    nl = clamp(dot(_e450, _e451), 0f, 1f);
    let _e454 = (*n_9);
    let _e455 = (*v_5);
    nv_1 = clamp(dot(_e454, _e455), 0f, 1f);
    let _e458 = (*n_9);
    let _e459 = h_3;
    nh = clamp(dot(_e458, _e459), 0f, 1f);
    let _e462 = (*v_5);
    let _e463 = h_3;
    vh = clamp(dot(_e462, _e463), 0f, 1f);
    let _e466 = (*roughness_4);
    let _e467 = (*roughness_4);
    let _e469 = (*roughness_4);
    let _e471 = (*roughness_4);
    a2_ = (((_e466 * _e467) * _e469) * _e471);
    let _e473 = nh;
    let _e474 = nh;
    let _e477 = a2_;
    let _e478 = nh;
    let _e480 = nh;
    f_3 = ((1f - (_e473 * _e474)) + ((_e477 * _e478) * _e480));
    let _e483 = nl;
    let _e484 = nv_1;
    let _e485 = nv_1;
    let _e487 = a2_;
    let _e490 = a2_;
    let _e494 = nv_1;
    let _e495 = nl;
    let _e496 = nl;
    let _e498 = a2_;
    let _e501 = a2_;
    smith = ((_e483 * sqrt((((_e484 * _e485) * (1f - _e487)) + _e490))) + (_e494 * sqrt((((_e495 * _e496) * (1f - _e498)) + _e501))));
    let _e506 = smith;
    if (_e506 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e508 = a2_;
    let _e509 = f_3;
    let _e511 = f_3;
    let _e514 = smith;
    let _e517 = nl;
    areaLobe = (((_e508 / ((3.1415927f * _e509) * _e511)) * (0.5f / _e514)) * _e517);
    let _e519 = areaLobe;
    let _e520 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e519 * _e520), 50f))));
    let _e526 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e526);
    let _e528 = areaRough;
    if (_e528 < 1f) {
        let _e530 = (*v_5);
        let _e531 = (*n_9);
        let _e534 = (*n_9)[0u];
        if (abs(_e534) < 0.9f) {
            let _e537 = (*n_9);
            local_14 = normalize(cross(_e537, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e540 = (*n_9);
            local_14 = normalize(cross(_e540, vec3<f32>(0f, 1f, 0f)));
        }
        param_105 = cross(_e530, _e531);
        let _e543 = local_14;
        param_106 = _e543;
        let _e544 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        areaAcross = _e544;
        let _e545 = (*roughness_4);
        let _e547 = (*roughness_4);
        areaWide = ((2f * _e545) * _e547);
        let _e549 = areaWide;
        let _e550 = nv_1;
        areaNarrow = (_e549 * max(_e550, 0.05f));
        let _e553 = areaAcross;
        let _e554 = areaWide;
        let _e556 = (_e553 / vec3(_e554));
        let _e557 = areaAcross;
        let _e558 = areaMirror;
        let _e560 = areaNarrow;
        let _e562 = (cross(_e557, _e558) / vec3(_e560));
        let _e563 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e556.x, _e556.y, _e556.z), vec3<f32>(_e562.x, _e562.y, _e562.z), vec3<f32>(_e563.x, _e563.y, _e563.z)));
        let _e578 = areaSqueeze;
        let _e579 = (*areaCenter_1);
        let _e581 = areaSqueeze;
        let _e582 = (*areaSide_1);
        let _e584 = areaSqueeze;
        let _e585 = (*areaRise_1);
        param_107 = (_e578 * _e579);
        param_108 = (_e581 * _e582);
        param_109 = (_e584 * _e585);
        let _e587 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_107), (&param_108), (&param_109));
        areaGathered = _e587;
        let _e588 = areaGathered;
        areaShare_1 = length(_e588);
        let _e590 = areaSqueeze;
        let _e591 = l;
        areaToward = (_e590 * _e591);
        let _e593 = areaToward;
        let _e594 = areaToward;
        areaSpread = dot(_e593, _e594);
        let _e597 = areaToward[2u];
        let _e599 = areaWide;
        let _e601 = areaNarrow;
        let _e603 = areaSpread;
        let _e605 = areaSpread;
        areaDensity = (max(_e597, 0f) / ((((3.1415927f * _e599) * _e601) * _e603) * _e605));
        let _e608 = areaShare_1;
        if (_e608 > 0.000000001f) {
            let _e610 = areaShare_1;
            let _e613 = areaGathered[2u];
            let _e614 = areaShare_1;
            let _e616 = areaShare_1;
            param_110 = (_e613 / _e614);
            param_111 = (_e616 / 3.1415927f);
            let _e618 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
            let _e620 = areaLobe;
            let _e621 = areaDensity;
            local_15 = (((_e610 / 3.1415927f) * _e618) * min((_e620 / max(_e621, 0.000000001f)), 1.5f));
        } else {
            local_15 = 0f;
        }
        let _e626 = local_15;
        areaInLobe = _e626;
        let _e627 = areaInLobe;
        let _e628 = areaFilled;
        let _e629 = areaRough;
        areaFilled = mix(_e627, _e628, _e629);
    }
    let _e631 = vh;
    schlick = pow((1f - _e631), 5f);
    let _e634 = schlick;
    let _e639 = (*base_3);
    let _e640 = schlick;
    let _e643 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e634)))), mix(_e639, vec3<f32>(1f, 1f, 1f), vec3(_e640)), vec3(_e643));
    let _e646 = areaFresnel;
    let _e647 = (*highlight);
    let _e648 = areaFilled;
    let _e651 = (*solidAngle);
    return (_e646 * (((_e647 * _e648) * 3.1415927f) / max(_e651, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_5: ptr<function, f32>) -> f32 {
    var k_2: i32;
    var before_1: f32;
    var local_16: f32;
    var local_17: f32;
    var smokeAfter: f32;
    var local_18: f32;

    let _e352 = (*at_5);
    (*at_5) = clamp(_e352, 0f, 8f);
    let _e354 = (*at_5);
    k_2 = min(i32(_e354), 7i);
    let _e357 = k_2;
    if (_e357 == 0i) {
        local_16 = 0f;
    } else {
        let _e359 = k_2;
        if (_e359 <= 4i) {
            let _e361 = k_2;
            let _e364 = (*smokeNear)[(_e361 - 1i)];
            local_17 = _e364;
        } else {
            let _e365 = k_2;
            let _e368 = (*smokeFar)[(_e365 - 5i)];
            local_17 = _e368;
        }
        let _e369 = local_17;
        local_16 = _e369;
    }
    let _e370 = local_16;
    before_1 = _e370;
    let _e371 = k_2;
    if (_e371 < 4i) {
        let _e373 = k_2;
        let _e375 = (*smokeNear)[_e373];
        local_18 = _e375;
    } else {
        let _e376 = k_2;
        let _e379 = (*smokeFar)[(_e376 - 4i)];
        local_18 = _e379;
    }
    let _e380 = local_18;
    smokeAfter = _e380;
    let _e381 = before_1;
    let _e382 = smokeAfter;
    let _e383 = (*at_5);
    let _e384 = k_2;
    return exp(-(mix(_e381, _e382, (_e383 - f32(_e384)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e344 = (*index_2);
    let _e346 = (*index_2);
    let _e350 = textureLoad(localLightDataTexture, vec2<i32>((_e344 & 255i), (_e346 >> u32(8i))), 0i);
    return _e350;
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
    var phi_2753_: bool;
    var phi_2772_: bool;

    let _e371 = unnamed_1.localLights[1i][3u];
    let _e373 = (*i_5);
    let _e377 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e371) + (3i * (_e373 - i32(_e377))));
    let _e382 = (*ray_1);
    let _e384 = smokeMore;
    param_112 = (_e384 + 1i);
    let _e386 = lightTexel_u0028_i1_u003b((&param_112));
    let _e389 = smokeMore;
    param_113 = (_e389 + 2i);
    let _e391 = lightTexel_u0028_i1_u003b((&param_113));
    at_6 = ((length(_e382) - _e386.w) * _e391.w);
    let _e394 = at_6;
    if (_e394 <= 0f) {
        return 1f;
    }
    let _e396 = (*ray_1);
    let _e398 = (*ray_1)[0u];
    let _e401 = (*ray_1)[1u];
    let _e405 = (*ray_1)[2u];
    o_1 = (_e396 / vec3(max(((abs(_e398) + abs(_e401)) + abs(_e405)), 0.000000001f)));
    let _e412 = o_1[2u];
    if (_e412 >= 0f) {
        let _e414 = o_1;
        local_19 = _e414.xy;
    } else {
        let _e416 = o_1;
        let _e422 = o_1[0u];
        let _e426 = o_1[1u];
        local_19 = ((vec2(1f) - abs(_e416.yx)) * vec2<f32>(select(-1f, 1f, (_e422 >= 0f)), select(-1f, 1f, (_e426 >= 0f))));
    }
    let _e431 = local_19;
    q_2 = _e431;
    let _e432 = q_2;
    uv_4 = ((((_e432 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e439 = uv_4;
    first_1 = floor(_e439);
    let _e441 = uv_4;
    let _e442 = first_1;
    f_4 = (_e441 - _e442);
    let _e447 = unnamed_1.smokeMap[3i][0u];
    let _e449 = (*smokeSlot);
    let _e462 = unnamed_1.smokeMap[3i][1u];
    let _e464 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e447) + (128i * (_e449 - (i32(floor((f32(_e449) / f32(2i)))) * 2i)))), (i32(_e462) + (64i * (_e464 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_10 = 0i;
    loop {
        let _e469 = n_10;
        if (_e469 < 4i) {
            let _e471 = n_10;
            let _e473 = n_10;
            smokeStep = vec2<i32>((_e471 & 1i), (_e473 >> u32(1i)));
            let _e477 = first_1;
            let _e479 = smokeStep;
            texel_1 = (vec2<i32>(_e477) + _e479);
            let _e482 = smokeStep[0u];
            if (_e482 == 1i) {
                let _e485 = f_4[0u];
                local_20 = _e485;
            } else {
                let _e487 = f_4[0u];
                local_20 = (1f - _e487);
            }
            let _e489 = local_20;
            let _e491 = smokeStep[1u];
            if (_e491 == 1i) {
                let _e494 = f_4[1u];
                local_21 = _e494;
            } else {
                let _e496 = f_4[1u];
                local_21 = (1f - _e496);
            }
            let _e498 = local_21;
            share_1 = (_e489 * _e498);
            let _e501 = texel_1[0u];
            let _e502 = (_e501 < 0i);
            phi_2753_ = _e502;
            if !(_e502) {
                let _e505 = texel_1[0u];
                phi_2753_ = (_e505 > 63i);
            }
            let _e508 = phi_2753_;
            if _e508 {
                let _e510 = texel_1[0u];
                let _e513 = texel_1[1u];
                texel_1 = vec2<i32>(clamp(_e510, 0i, 63i), (63i - _e513));
            }
            let _e517 = texel_1[1u];
            let _e518 = (_e517 < 0i);
            phi_2772_ = _e518;
            if !(_e518) {
                let _e521 = texel_1[1u];
                phi_2772_ = (_e521 > 63i);
            }
            let _e524 = phi_2772_;
            if _e524 {
                let _e526 = texel_1[0u];
                let _e529 = texel_1[1u];
                texel_1 = vec2<i32>((63i - _e526), clamp(_e529, 0i, 63i));
            }
            let _e532 = origin_1;
            let _e533 = texel_1;
            texel_1 = (_e532 + (clamp(_e533, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e537 = share_1;
            let _e538 = texel_1;
            let _e539 = textureLoad(localLightDataTexture, _e538, 0i);
            let _e541 = smokeNear_1;
            smokeNear_1 = (_e541 + (_e539 * _e537));
            let _e543 = share_1;
            let _e544 = texel_1;
            let _e546 = textureLoad(localLightDataTexture, (_e544 + vec2<i32>(1i, 0i)), 0i);
            let _e548 = smokeFar_1;
            smokeFar_1 = (_e548 + (_e546 * _e543));
            continue;
        } else {
            break;
        }
        continuing {
            let _e550 = n_10;
            n_10 = (_e550 + 1i);
        }
    }
    let _e552 = smokeNear_1;
    param_114 = _e552;
    let _e553 = smokeFar_1;
    param_115 = _e553;
    let _e554 = at_6;
    param_116 = _e554;
    let _e555 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_114), (&param_115), (&param_116));
    return _e555;
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_22: f32;

    let _e345 = (*gap_2);
    if (_e345 <= 0f) {
        local_22 = 1f;
    } else {
        let _e347 = (*gap_2);
        let _e349 = lightDepth;
        local_22 = exp((-(_e347) / max(_e349, 0.000001f)));
    }
    let _e353 = local_22;
    return _e353;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e343 = lightDepth;
    return (_e343 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_7: i32;
    var param_117: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;

    let _e352 = unnamed_1.localLights[0i][0u];
    let _e355 = (*tile_1);
    at_7 = ((4i * i32(_e352)) + (4i * _e355));
    let _e358 = at_7;
    param_117 = _e358;
    let _e359 = lightTexel_u0028_i1_u003b((&param_117));
    let _e360 = at_7;
    param_118 = (_e360 + 1i);
    let _e362 = lightTexel_u0028_i1_u003b((&param_118));
    let _e363 = at_7;
    param_119 = (_e363 + 2i);
    let _e365 = lightTexel_u0028_i1_u003b((&param_119));
    let _e366 = at_7;
    param_120 = (_e366 + 3i);
    let _e368 = lightTexel_u0028_i1_u003b((&param_120));
    return mat4x4<f32>(vec4<f32>(_e359.x, _e359.y, _e359.z, _e359.w), vec4<f32>(_e362.x, _e362.y, _e362.z, _e362.w), vec4<f32>(_e365.x, _e365.y, _e365.z, _e365.w), vec4<f32>(_e368.x, _e368.y, _e368.z, _e368.w));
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
    var phi_4273_: bool;
    var phi_4284_: bool;

    let _e392 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e392));
    let _e396 = size_3[0u];
    tile_2 = vec2((_e396 / 6f));
    let _e399 = (*setting);
    slot = (i32(_e399) - 1i);
    let _e403 = size_3[1u];
    let _e405 = tile_2[1u];
    rows = i32(((_e403 / _e405) + 0.5f));
    let _e409 = (*distanceToLight);
    let _e412 = tile_2[0u];
    footprint = ((2f * _e409) / _e412);
    let _e414 = (*shadowSpread);
    let _e415 = footprint;
    footprint = (_e415 * _e414);
    let _e417 = surfaceNormal;
    param_121 = _e417;
    param_122 = vec3<f32>(0f, 1f, 0f);
    let _e418 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_121), (&param_122));
    normal = _e418;
    let _e419 = normal;
    let _e420 = (*l_1);
    nl_1 = dot(_e419, _e420);
    let _e422 = nl_1;
    if (_e422 < 0f) {
        let _e424 = normal;
        normal = -(_e424);
    }
    let _e426 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e426 > 1f));
    let _e429 = world;
    let _e430 = shadowOffset;
    let _e432 = footprint;
    let _e433 = normal;
    let _e434 = nl_1;
    let _e435 = nl_1;
    let _e441 = towardLight;
    let _e442 = (*l_1);
    receiver = ((_e429 + _e430) + (((_e433 * sqrt(max(0f, (1f - (_e434 * _e435))))) + (_e442 * _e441)) * _e432));
    let _e447 = (*spot);
    if _e447 {
        local_23 = 0i;
    } else {
        let _e448 = receiver;
        let _e449 = (*position);
        param_123 = (_e448 - _e449);
        let _e451 = pointFace_u0028_vf3_u003b((&param_123));
        local_23 = _e451;
    }
    let _e452 = local_23;
    face_3 = _e452;
    let _e453 = slot;
    let _e454 = rows;
    let _e456 = face_3;
    let _e458 = slot;
    let _e459 = rows;
    cell_2 = vec2<i32>(((_e453 / _e454) + _e456), (_e458 - (i32(floor((f32(_e458) / f32(_e459)))) * _e459)));
    let _e469 = cell_2[1u];
    let _e472 = cell_2[0u];
    param_124 = ((6i * _e469) + _e472);
    let _e474 = localShadowMatrix_u0028_i1_u003b((&param_124));
    let _e475 = receiver;
    clip_3 = (_e474 * vec4<f32>(_e475.x, _e475.y, _e475.z, 1f));
    let _e482 = clip_3[3u];
    if (_e482 <= 0f) {
        return 1f;
    }
    let _e484 = clip_3;
    let _e487 = clip_3[3u];
    p_5 = (_e484.xyz / vec3(_e487));
    let _e491 = p_5[2u];
    let _e492 = (_e491 < 0f);
    phi_4273_ = _e492;
    if !(_e492) {
        let _e495 = p_5[2u];
        phi_4273_ = (_e495 > 1f);
    }
    let _e498 = phi_4273_;
    phi_4284_ = _e498;
    if !(_e498) {
        let _e500 = p_5;
        phi_4284_ = any((abs(_e500.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e506 = phi_4284_;
    if _e506 {
        return 1f;
    }
    let _e507 = p_5;
    uv_5 = ((_e507.xy * 0.5f) + vec2(0.5f));
    let _e513 = uv_5[1u];
    uv_5[1u] = (1f - _e513);
    let _e516 = uv_5;
    let _e517 = tile_2;
    texel_2 = ((_e516 * _e517) - vec2(0.5f));
    let _e521 = texel_2;
    first_2 = (floor(_e521) + vec2(0.5f));
    let _e525 = tile_2;
    let _e526 = cell_2;
    origin_2 = (_e525 * vec2<f32>(_e526));
    let _e529 = origin_2;
    let _e530 = first_2;
    let _e531 = tile_2;
    let _e536 = size_3;
    lo_3 = ((_e529 + clamp(_e530, vec2<f32>(0.5f, 0.5f), (_e531 - vec2(0.5f)))) / _e536);
    let _e538 = origin_2;
    let _e539 = first_2;
    let _e542 = tile_2;
    let _e547 = size_3;
    hi_3 = ((_e538 + clamp((_e539 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e542 - vec2(0.5f)))) / _e547);
    let _e549 = texel_2;
    f_5 = fract(_e549);
    let _e552 = p_5[2u];
    z = (_e552 - 0.0000005f);
    let _e554 = lo_3;
    let _e555 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e554, 0f);
    let _e558 = hi_3[0u];
    let _e560 = lo_3[1u];
    let _e562 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e558, _e560), 0f);
    let _e565 = lo_3[0u];
    let _e567 = hi_3[1u];
    let _e569 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e565, _e567), 0f);
    let _e571 = hi_3;
    let _e572 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e571, 0f);
    storedDepth = vec4<f32>(_e555.x, _e562.x, _e569.x, _e572.x);
    let _e575 = entersSurface_u0028_();
    lightEnters = _e575;
    let _e576 = lightEnters;
    if _e576 {
        let _e578 = cell_2[1u];
        let _e581 = cell_2[0u];
        param_125 = ((6i * _e578) + _e581);
        let _e583 = localShadowMatrix_u0028_i1_u003b((&param_125));
        m = _e583;
        let _e586 = m[0][2u];
        let _e589 = m[1][2u];
        let _e592 = m[2][2u];
        alongZ = vec3<f32>(_e586, _e589, _e592);
        let _e596 = m[0][3u];
        let _e599 = m[1][3u];
        let _e602 = m[2][3u];
        alongW = vec3<f32>(_e596, _e599, _e602);
        let _e604 = alongZ;
        let _e605 = alongW;
        let _e607 = alongW;
        let _e608 = alongW;
        slope = (dot(_e604, _e605) / dot(_e607, _e608));
        let _e613 = m[3][2u];
        let _e614 = slope;
        let _e617 = m[3][3u];
        start_1 = (_e613 - (_e614 * _e617));
        let _e621 = clip_3[3u];
        let _e622 = start_1;
        let _e623 = storedDepth;
        let _e624 = slope;
        gap_3 = (vec4(_e621) - (vec4(_e622) / min((_e623 - vec4(_e624)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e633 = gap_3[0u];
        param_126 = _e633;
        let _e634 = pastOccluder_u0028_f1_u003b((&param_126));
        a_4 = _e634;
        let _e636 = gap_3[1u];
        param_127 = _e636;
        let _e637 = pastOccluder_u0028_f1_u003b((&param_127));
        b_2 = _e637;
        let _e639 = gap_3[2u];
        param_128 = _e639;
        let _e640 = pastOccluder_u0028_f1_u003b((&param_128));
        c_7 = _e640;
        let _e642 = gap_3[3u];
        param_129 = _e642;
        let _e643 = pastOccluder_u0028_f1_u003b((&param_129));
        d_7 = _e643;
    } else {
        let _e644 = z;
        let _e646 = storedDepth[0u];
        a_4 = step(_e644, _e646);
        let _e648 = z;
        let _e650 = storedDepth[1u];
        b_2 = step(_e648, _e650);
        let _e652 = z;
        let _e654 = storedDepth[2u];
        c_7 = step(_e652, _e654);
        let _e656 = z;
        let _e658 = storedDepth[3u];
        d_7 = step(_e656, _e658);
    }
    let _e660 = a_4;
    let _e661 = b_2;
    let _e663 = f_5[0u];
    let _e665 = c_7;
    let _e666 = d_7;
    let _e668 = f_5[0u];
    let _e671 = f_5[1u];
    let _e673 = (*setting);
    return mix(mix(mix(_e660, _e661, _e663), mix(_e665, _e666, _e668), _e671), 1f, fract(_e673));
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

    let _e367 = (*v_6);
    let _e368 = (*l_2);
    param_130 = (_e367 + _e368);
    let _e370 = (*n_11);
    param_131 = _e370;
    let _e371 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    h_4 = _e371;
    let _e372 = (*n_11);
    let _e373 = (*l_2);
    nl_2 = clamp(dot(_e372, _e373), 0f, 1f);
    let _e376 = (*n_11);
    let _e377 = (*v_6);
    nv_2 = clamp(dot(_e376, _e377), 0f, 1f);
    let _e380 = (*n_11);
    let _e381 = h_4;
    nh_1 = clamp(dot(_e380, _e381), 0f, 1f);
    let _e384 = (*v_6);
    let _e385 = h_4;
    vh_1 = clamp(dot(_e384, _e385), 0f, 1f);
    let _e388 = (*roughness_5);
    let _e389 = (*roughness_5);
    alpha = (_e388 * _e389);
    let _e391 = alpha;
    let _e392 = alpha;
    a2_1 = (_e391 * _e392);
    let _e394 = nh_1;
    let _e395 = nh_1;
    let _e398 = a2_1;
    let _e399 = nh_1;
    let _e401 = nh_1;
    f_6 = ((1f - (_e394 * _e395)) + ((_e398 * _e399) * _e401));
    let _e404 = a2_1;
    let _e405 = f_6;
    let _e407 = f_6;
    distribution = (_e404 / ((3.1415927f * _e405) * _e407));
    let _e410 = nl_2;
    let _e411 = nv_2;
    let _e412 = nv_2;
    let _e414 = a2_1;
    let _e417 = a2_1;
    let _e421 = nv_2;
    let _e422 = nl_2;
    let _e423 = nl_2;
    let _e425 = a2_1;
    let _e428 = a2_1;
    smith_1 = ((_e410 * sqrt((((_e411 * _e412) * (1f - _e414)) + _e417))) + (_e421 * sqrt((((_e422 * _e423) * (1f - _e425)) + _e428))));
    let _e433 = smith_1;
    if (_e433 > 0f) {
        let _e435 = (*highlight_1);
        let _e436 = distribution;
        let _e438 = smith_1;
        local_24 = ((_e435 * _e436) * (0.5f / _e438));
    } else {
        local_24 = 0f;
    }
    let _e441 = local_24;
    specular = _e441;
    let _e442 = vh_1;
    schlick_1 = pow((1f - _e442), 5f);
    let _e445 = (*base_4);
    let _e448 = specular;
    let _e450 = schlick_1;
    dielectric = mix((_e445 / vec3(3.1415927f)), vec3(_e448), vec3((1f * (0.04f + (0.96f * _e450)))));
    let _e456 = (*base_4);
    let _e457 = schlick_1;
    let _e460 = specular;
    metal = (mix(_e456, vec3<f32>(1f, 1f, 1f), vec3(_e457)) * _e460);
    let _e462 = nl_2;
    let _e464 = dielectric;
    let _e465 = metal;
    let _e466 = (*metallic_3);
    return (mix(_e464, _e465, vec3(_e466)) * (3.1415927f * _e462));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e347 = (*scatter)[0u];
    let _e349 = (*scatter)[1u];
    let _e351 = (*scatter)[2u];
    mostScatter = max(_e347, max(_e349, _e351));
    let _e354 = (*shadow_1);
    let _e357 = mostScatter;
    let _e358 = (*scatter);
    return pow(vec3(max(_e354, 0.00001f)), clamp((vec3(_e357) / max(_e358, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e365 = (*v_7);
    let _e366 = (*l_3);
    param_132 = (_e365 + _e366);
    let _e368 = (*n_12);
    param_133 = _e368;
    let _e369 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    h_5 = _e369;
    let _e370 = (*n_12);
    let _e371 = (*l_3);
    let _e374 = (*smoothNormal);
    let _e375 = (*l_3);
    let _e378 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e370, _e371)), vec3(dot(_e374, _e375)), min((_e378 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e382 = facing_1;
    let _e383 = (*scatter_1);
    let _e385 = (*scatter_1);
    wrapLight = clamp(((_e382 + _e383) / (vec3(1f) + _e385)), vec3(0f), vec3(1f));
    let _e392 = wrapLight;
    let _e394 = (*scatter_1);
    let _e398 = (*scatter_1);
    let _e402 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e392, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e394)) * (vec3(2f) + _e398)) / (vec3(2f) + (_e402 * 2f)));
    let _e407 = (*v_7);
    let _e408 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e407, _e408), 0f, 1f)), 5f))));
    let _e416 = (*base_5);
    let _e417 = fresnel;
    let _e420 = wrapDiffuse;
    param_134 = vec3<f32>(0f, 0f, 0f);
    param_135 = 0f;
    let _e422 = (*roughness_6);
    param_136 = _e422;
    let _e423 = (*highlight_2);
    param_137 = _e423;
    let _e424 = (*n_12);
    param_138 = _e424;
    let _e425 = (*v_7);
    param_139 = _e425;
    let _e426 = (*l_3);
    param_140 = _e426;
    let _e427 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_134), (&param_135), (&param_136), (&param_137), (&param_138), (&param_139), (&param_140));
    return (((_e416 * (1f - _e417)) * _e420) + _e427);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e345 = (*width_1);
    let _e347 = (*offset);
    let _e349 = (*offset);
    let _e351 = (*width_1);
    let _e352 = (*width_1);
    return ((0.3989423f / _e345) * exp((((-0.5f * _e347) * _e349) / (_e351 * _e352))));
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

    let _e379 = (*highlight_3);
    (*highlight_3) = (_e379 * 1f);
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

    let _e440 = (*i_6);
    let _e443 = unnamed_1.cascadeTexels[_e440];
    texel_3 = _e443;
    let _e446 = unnamed_1.cascadeView[3u];
    count_3 = _e446;
    let _e447 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e447).y);
    let _e453 = unnamed_1.cascadeSettings[1u];
    let _e454 = texel_3;
    let _e455 = size_4;
    let _e458 = size_4;
    radius = max((_e453 / (_e454 * _e455)), (1.5f / _e458));
    let _e461 = (*i_6);
    let _e464 = unnamed_1.cascadeMatrices[_e461];
    m_1 = _e464;
    let _e465 = m_1;
    let _e466 = (*p_6);
    let _e467 = (*n_13);
    let _e468 = texel_3;
    let _e471 = (_e466 + (_e467 * (1.4f * _e468)));
    c_8 = (_e465 * vec4<f32>(_e471.x, _e471.y, _e471.z, 1f));
    let _e477 = m_1;
    let _e478 = (*dpdx_);
    ex = (_e477 * vec4<f32>(_e478.x, _e478.y, _e478.z, 0f)).xyz;
    let _e485 = m_1;
    let _e486 = (*dpdy_);
    ey = (_e485 * vec4<f32>(_e486.x, _e486.y, _e486.z, 0f)).xyz;
    let _e493 = ex;
    ux = (_e493.xy * 0.5f);
    let _e496 = ey;
    uy = (_e496.xy * 0.5f);
    let _e499 = c_8;
    uv_6 = ((_e499.xy * 0.5f) + vec2(0.5f));
    let _e505 = uv_6[1u];
    uv_6[1u] = (1f - _e505);
    let _e509 = ux[1u];
    ux[1u] = -(_e509);
    let _e513 = uy[1u];
    uy[1u] = -(_e513);
    let _e517 = ux[0u];
    let _e519 = uy[1u];
    let _e522 = ux[1u];
    let _e524 = uy[0u];
    det = ((_e517 * _e519) - (_e522 * _e524));
    let _e527 = det;
    if (abs(_e527) > 0.00000000000001f) {
        let _e531 = ex[2u];
        let _e533 = uy[1u];
        let _e536 = ey[2u];
        let _e538 = ux[1u];
        let _e542 = ey[2u];
        let _e544 = ux[0u];
        let _e547 = ex[2u];
        let _e549 = uy[0u];
        let _e553 = det;
        local_25 = (vec2<f32>(((_e531 * _e533) - (_e536 * _e538)), ((_e542 * _e544) - (_e547 * _e549))) / vec2(_e553));
    } else {
        local_25 = vec2<f32>(0f, 0f);
    }
    let _e556 = local_25;
    slope_1 = _e556;
    let _e557 = radius;
    let _e559 = texel_3;
    let _e561 = size_4;
    let _e563 = (*i_6);
    let _e566 = unnamed_1.cascadeDepths[_e563];
    limit_1 = ((((4f * _e557) * _e559) * _e561) / _e566);
    let _e569 = c_8[2u];
    let _e570 = texel_3;
    let _e572 = (*i_6);
    let _e575 = unnamed_1.cascadeDepths[_e572];
    let _e578 = slope_1;
    let _e580 = size_4;
    let _e582 = limit_1;
    z_1 = ((_e569 - ((0.6f * _e570) / _e575)) - min((length(_e578) / _e580), _e582));
    let _e585 = size_4;
    lo_4 = vec2((0.5f / _e585));
    let _e588 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e588);
    v_9 = 0f;
    let _e590 = entersSurface_u0028_();
    lightEnters_1 = _e590;
    let _e591 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e591);
    let _e593 = uv_6;
    let _e594 = offset_1;
    let _e596 = lo_4;
    let _e597 = hi_4;
    q_3 = clamp((_e593 + _e594), _e596, _e597);
    let _e599 = z_1;
    let _e600 = slope_1;
    let _e601 = offset_1;
    let _e603 = limit_1;
    let _e605 = limit_1;
    plane = (_e599 + clamp(dot(_e600, _e601), -(_e603), _e605));
    let _e608 = (*i_6);
    let _e611 = q_3[0u];
    let _e613 = count_3;
    let _e616 = q_3[1u];
    let _e618 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e608) + _e611) / _e613), _e616), 0f);
    d_8 = _e618.x;
    let _e620 = lightEnters_1;
    if _e620 {
        let _e621 = plane;
        let _e622 = d_8;
        let _e624 = (*i_6);
        let _e627 = unnamed_1.cascadeDepths[_e624];
        param_149 = ((_e621 - _e622) * _e627);
        let _e629 = pastOccluder_u0028_f1_u003b((&param_149));
        local_26 = _e629;
    } else {
        let _e630 = plane;
        let _e631 = d_8;
        local_26 = step(_e630, _e631);
    }
    let _e633 = local_26;
    let _e634 = v_9;
    v_9 = (_e634 + _e633);
    let _e636 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e636);
    let _e638 = uv_6;
    let _e639 = offset_2;
    let _e641 = lo_4;
    let _e642 = hi_4;
    q_4 = clamp((_e638 + _e639), _e641, _e642);
    let _e644 = z_1;
    let _e645 = slope_1;
    let _e646 = offset_2;
    let _e648 = limit_1;
    let _e650 = limit_1;
    plane_1 = (_e644 + clamp(dot(_e645, _e646), -(_e648), _e650));
    let _e653 = (*i_6);
    let _e656 = q_4[0u];
    let _e658 = count_3;
    let _e661 = q_4[1u];
    let _e663 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e653) + _e656) / _e658), _e661), 0f);
    d_9 = _e663.x;
    let _e665 = lightEnters_1;
    if _e665 {
        let _e666 = plane_1;
        let _e667 = d_9;
        let _e669 = (*i_6);
        let _e672 = unnamed_1.cascadeDepths[_e669];
        param_150 = ((_e666 - _e667) * _e672);
        let _e674 = pastOccluder_u0028_f1_u003b((&param_150));
        local_27 = _e674;
    } else {
        let _e675 = plane_1;
        let _e676 = d_9;
        local_27 = step(_e675, _e676);
    }
    let _e678 = local_27;
    let _e679 = v_9;
    v_9 = (_e679 + _e678);
    let _e681 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e681);
    let _e683 = uv_6;
    let _e684 = offset_3;
    let _e686 = lo_4;
    let _e687 = hi_4;
    q_5 = clamp((_e683 + _e684), _e686, _e687);
    let _e689 = z_1;
    let _e690 = slope_1;
    let _e691 = offset_3;
    let _e693 = limit_1;
    let _e695 = limit_1;
    plane_2 = (_e689 + clamp(dot(_e690, _e691), -(_e693), _e695));
    let _e698 = (*i_6);
    let _e701 = q_5[0u];
    let _e703 = count_3;
    let _e706 = q_5[1u];
    let _e708 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e698) + _e701) / _e703), _e706), 0f);
    d_10 = _e708.x;
    let _e710 = lightEnters_1;
    if _e710 {
        let _e711 = plane_2;
        let _e712 = d_10;
        let _e714 = (*i_6);
        let _e717 = unnamed_1.cascadeDepths[_e714];
        param_151 = ((_e711 - _e712) * _e717);
        let _e719 = pastOccluder_u0028_f1_u003b((&param_151));
        local_28 = _e719;
    } else {
        let _e720 = plane_2;
        let _e721 = d_10;
        local_28 = step(_e720, _e721);
    }
    let _e723 = local_28;
    let _e724 = v_9;
    v_9 = (_e724 + _e723);
    let _e726 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e726);
    let _e728 = uv_6;
    let _e729 = offset_4;
    let _e731 = lo_4;
    let _e732 = hi_4;
    q_6 = clamp((_e728 + _e729), _e731, _e732);
    let _e734 = z_1;
    let _e735 = slope_1;
    let _e736 = offset_4;
    let _e738 = limit_1;
    let _e740 = limit_1;
    plane_3 = (_e734 + clamp(dot(_e735, _e736), -(_e738), _e740));
    let _e743 = (*i_6);
    let _e746 = q_6[0u];
    let _e748 = count_3;
    let _e751 = q_6[1u];
    let _e753 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e743) + _e746) / _e748), _e751), 0f);
    d_11 = _e753.x;
    let _e755 = lightEnters_1;
    if _e755 {
        let _e756 = plane_3;
        let _e757 = d_11;
        let _e759 = (*i_6);
        let _e762 = unnamed_1.cascadeDepths[_e759];
        param_152 = ((_e756 - _e757) * _e762);
        let _e764 = pastOccluder_u0028_f1_u003b((&param_152));
        local_29 = _e764;
    } else {
        let _e765 = plane_3;
        let _e766 = d_11;
        local_29 = step(_e765, _e766);
    }
    let _e768 = local_29;
    let _e769 = v_9;
    v_9 = (_e769 + _e768);
    let _e771 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e771);
    let _e773 = uv_6;
    let _e774 = offset_5;
    let _e776 = lo_4;
    let _e777 = hi_4;
    q_7 = clamp((_e773 + _e774), _e776, _e777);
    let _e779 = z_1;
    let _e780 = slope_1;
    let _e781 = offset_5;
    let _e783 = limit_1;
    let _e785 = limit_1;
    plane_4 = (_e779 + clamp(dot(_e780, _e781), -(_e783), _e785));
    let _e788 = (*i_6);
    let _e791 = q_7[0u];
    let _e793 = count_3;
    let _e796 = q_7[1u];
    let _e798 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e788) + _e791) / _e793), _e796), 0f);
    d_12 = _e798.x;
    let _e800 = lightEnters_1;
    if _e800 {
        let _e801 = plane_4;
        let _e802 = d_12;
        let _e804 = (*i_6);
        let _e807 = unnamed_1.cascadeDepths[_e804];
        param_153 = ((_e801 - _e802) * _e807);
        let _e809 = pastOccluder_u0028_f1_u003b((&param_153));
        local_30 = _e809;
    } else {
        let _e810 = plane_4;
        let _e811 = d_12;
        local_30 = step(_e810, _e811);
    }
    let _e813 = local_30;
    let _e814 = v_9;
    v_9 = (_e814 + _e813);
    let _e816 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e816);
    let _e818 = uv_6;
    let _e819 = offset_6;
    let _e821 = lo_4;
    let _e822 = hi_4;
    q_8 = clamp((_e818 + _e819), _e821, _e822);
    let _e824 = z_1;
    let _e825 = slope_1;
    let _e826 = offset_6;
    let _e828 = limit_1;
    let _e830 = limit_1;
    plane_5 = (_e824 + clamp(dot(_e825, _e826), -(_e828), _e830));
    let _e833 = (*i_6);
    let _e836 = q_8[0u];
    let _e838 = count_3;
    let _e841 = q_8[1u];
    let _e843 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e833) + _e836) / _e838), _e841), 0f);
    d_13 = _e843.x;
    let _e845 = lightEnters_1;
    if _e845 {
        let _e846 = plane_5;
        let _e847 = d_13;
        let _e849 = (*i_6);
        let _e852 = unnamed_1.cascadeDepths[_e849];
        param_154 = ((_e846 - _e847) * _e852);
        let _e854 = pastOccluder_u0028_f1_u003b((&param_154));
        local_31 = _e854;
    } else {
        let _e855 = plane_5;
        let _e856 = d_13;
        local_31 = step(_e855, _e856);
    }
    let _e858 = local_31;
    let _e859 = v_9;
    v_9 = (_e859 + _e858);
    let _e861 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e861);
    let _e863 = uv_6;
    let _e864 = offset_7;
    let _e866 = lo_4;
    let _e867 = hi_4;
    q_9 = clamp((_e863 + _e864), _e866, _e867);
    let _e869 = z_1;
    let _e870 = slope_1;
    let _e871 = offset_7;
    let _e873 = limit_1;
    let _e875 = limit_1;
    plane_6 = (_e869 + clamp(dot(_e870, _e871), -(_e873), _e875));
    let _e878 = (*i_6);
    let _e881 = q_9[0u];
    let _e883 = count_3;
    let _e886 = q_9[1u];
    let _e888 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e878) + _e881) / _e883), _e886), 0f);
    d_14 = _e888.x;
    let _e890 = lightEnters_1;
    if _e890 {
        let _e891 = plane_6;
        let _e892 = d_14;
        let _e894 = (*i_6);
        let _e897 = unnamed_1.cascadeDepths[_e894];
        param_155 = ((_e891 - _e892) * _e897);
        let _e899 = pastOccluder_u0028_f1_u003b((&param_155));
        local_32 = _e899;
    } else {
        let _e900 = plane_6;
        let _e901 = d_14;
        local_32 = step(_e900, _e901);
    }
    let _e903 = local_32;
    let _e904 = v_9;
    v_9 = (_e904 + _e903);
    let _e906 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e906);
    let _e908 = uv_6;
    let _e909 = offset_8;
    let _e911 = lo_4;
    let _e912 = hi_4;
    q_10 = clamp((_e908 + _e909), _e911, _e912);
    let _e914 = z_1;
    let _e915 = slope_1;
    let _e916 = offset_8;
    let _e918 = limit_1;
    let _e920 = limit_1;
    plane_7 = (_e914 + clamp(dot(_e915, _e916), -(_e918), _e920));
    let _e923 = (*i_6);
    let _e926 = q_10[0u];
    let _e928 = count_3;
    let _e931 = q_10[1u];
    let _e933 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e923) + _e926) / _e928), _e931), 0f);
    d_15 = _e933.x;
    let _e935 = lightEnters_1;
    if _e935 {
        let _e936 = plane_7;
        let _e937 = d_15;
        let _e939 = (*i_6);
        let _e942 = unnamed_1.cascadeDepths[_e939];
        param_156 = ((_e936 - _e937) * _e942);
        let _e944 = pastOccluder_u0028_f1_u003b((&param_156));
        local_33 = _e944;
    } else {
        let _e945 = plane_7;
        let _e946 = d_15;
        local_33 = step(_e945, _e946);
    }
    let _e948 = local_33;
    let _e949 = v_9;
    v_9 = (_e949 + _e948);
    let _e951 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e951);
    let _e953 = uv_6;
    let _e954 = offset_9;
    let _e956 = lo_4;
    let _e957 = hi_4;
    q_11 = clamp((_e953 + _e954), _e956, _e957);
    let _e959 = z_1;
    let _e960 = slope_1;
    let _e961 = offset_9;
    let _e963 = limit_1;
    let _e965 = limit_1;
    plane_8 = (_e959 + clamp(dot(_e960, _e961), -(_e963), _e965));
    let _e968 = (*i_6);
    let _e971 = q_11[0u];
    let _e973 = count_3;
    let _e976 = q_11[1u];
    let _e978 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e968) + _e971) / _e973), _e976), 0f);
    d_16 = _e978.x;
    let _e980 = lightEnters_1;
    if _e980 {
        let _e981 = plane_8;
        let _e982 = d_16;
        let _e984 = (*i_6);
        let _e987 = unnamed_1.cascadeDepths[_e984];
        param_157 = ((_e981 - _e982) * _e987);
        let _e989 = pastOccluder_u0028_f1_u003b((&param_157));
        local_34 = _e989;
    } else {
        let _e990 = plane_8;
        let _e991 = d_16;
        local_34 = step(_e990, _e991);
    }
    let _e993 = local_34;
    let _e994 = v_9;
    v_9 = (_e994 + _e993);
    let _e996 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e996);
    let _e998 = uv_6;
    let _e999 = offset_10;
    let _e1001 = lo_4;
    let _e1002 = hi_4;
    q_12 = clamp((_e998 + _e999), _e1001, _e1002);
    let _e1004 = z_1;
    let _e1005 = slope_1;
    let _e1006 = offset_10;
    let _e1008 = limit_1;
    let _e1010 = limit_1;
    plane_9 = (_e1004 + clamp(dot(_e1005, _e1006), -(_e1008), _e1010));
    let _e1013 = (*i_6);
    let _e1016 = q_12[0u];
    let _e1018 = count_3;
    let _e1021 = q_12[1u];
    let _e1023 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1013) + _e1016) / _e1018), _e1021), 0f);
    d_17 = _e1023.x;
    let _e1025 = lightEnters_1;
    if _e1025 {
        let _e1026 = plane_9;
        let _e1027 = d_17;
        let _e1029 = (*i_6);
        let _e1032 = unnamed_1.cascadeDepths[_e1029];
        param_158 = ((_e1026 - _e1027) * _e1032);
        let _e1034 = pastOccluder_u0028_f1_u003b((&param_158));
        local_35 = _e1034;
    } else {
        let _e1035 = plane_9;
        let _e1036 = d_17;
        local_35 = step(_e1035, _e1036);
    }
    let _e1038 = local_35;
    let _e1039 = v_9;
    v_9 = (_e1039 + _e1038);
    let _e1041 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1041);
    let _e1043 = uv_6;
    let _e1044 = offset_11;
    let _e1046 = lo_4;
    let _e1047 = hi_4;
    q_13 = clamp((_e1043 + _e1044), _e1046, _e1047);
    let _e1049 = z_1;
    let _e1050 = slope_1;
    let _e1051 = offset_11;
    let _e1053 = limit_1;
    let _e1055 = limit_1;
    plane_10 = (_e1049 + clamp(dot(_e1050, _e1051), -(_e1053), _e1055));
    let _e1058 = (*i_6);
    let _e1061 = q_13[0u];
    let _e1063 = count_3;
    let _e1066 = q_13[1u];
    let _e1068 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1058) + _e1061) / _e1063), _e1066), 0f);
    d_18 = _e1068.x;
    let _e1070 = lightEnters_1;
    if _e1070 {
        let _e1071 = plane_10;
        let _e1072 = d_18;
        let _e1074 = (*i_6);
        let _e1077 = unnamed_1.cascadeDepths[_e1074];
        param_159 = ((_e1071 - _e1072) * _e1077);
        let _e1079 = pastOccluder_u0028_f1_u003b((&param_159));
        local_36 = _e1079;
    } else {
        let _e1080 = plane_10;
        let _e1081 = d_18;
        local_36 = step(_e1080, _e1081);
    }
    let _e1083 = local_36;
    let _e1084 = v_9;
    v_9 = (_e1084 + _e1083);
    let _e1086 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1086);
    let _e1088 = uv_6;
    let _e1089 = offset_12;
    let _e1091 = lo_4;
    let _e1092 = hi_4;
    q_14 = clamp((_e1088 + _e1089), _e1091, _e1092);
    let _e1094 = z_1;
    let _e1095 = slope_1;
    let _e1096 = offset_12;
    let _e1098 = limit_1;
    let _e1100 = limit_1;
    plane_11 = (_e1094 + clamp(dot(_e1095, _e1096), -(_e1098), _e1100));
    let _e1103 = (*i_6);
    let _e1106 = q_14[0u];
    let _e1108 = count_3;
    let _e1111 = q_14[1u];
    let _e1113 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1103) + _e1106) / _e1108), _e1111), 0f);
    d_19 = _e1113.x;
    let _e1115 = lightEnters_1;
    if _e1115 {
        let _e1116 = plane_11;
        let _e1117 = d_19;
        let _e1119 = (*i_6);
        let _e1122 = unnamed_1.cascadeDepths[_e1119];
        param_160 = ((_e1116 - _e1117) * _e1122);
        let _e1124 = pastOccluder_u0028_f1_u003b((&param_160));
        local_37 = _e1124;
    } else {
        let _e1125 = plane_11;
        let _e1126 = d_19;
        local_37 = step(_e1125, _e1126);
    }
    let _e1128 = local_37;
    let _e1129 = v_9;
    v_9 = (_e1129 + _e1128);
    let _e1131 = v_9;
    return (_e1131 / 12f);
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

    let _e367 = (*p_7);
    let _e369 = unnamed.camera;
    let _e373 = unnamed_1.cascadeView;
    depth = dot((_e367 - _e369.xyz), _e373.xyz);
    let _e378 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e378);
    let _e382 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e382;
    i_7 = 0i;
    loop {
        let _e383 = i_7;
        if (_e383 < 4i) {
            let _e385 = i_7;
            let _e386 = count_4;
            if (_e385 >= _e386) {
                break;
            }
            let _e388 = i_7;
            let _e391 = unnamed_1.cascadeSplits[_e388];
            split = _e391;
            let _e392 = depth;
            let _e393 = split;
            if (_e392 <= _e393) {
                let _e395 = i_7;
                param_161 = _e395;
                let _e396 = (*p_7);
                param_162 = _e396;
                let _e397 = (*n_14);
                param_163 = _e397;
                let _e398 = (*dpdx_1);
                param_164 = _e398;
                let _e399 = (*dpdy_1);
                param_165 = _e399;
                let _e400 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
                v_10 = _e400;
                let _e401 = split;
                let _e402 = previous_1;
                let _e406 = unnamed_1.cascadeSettings[0u];
                band = ((_e401 - _e402) * _e406);
                let _e408 = band;
                if (_e408 > 0f) {
                    let _e410 = split;
                    let _e411 = band;
                    let _e413 = split;
                    let _e414 = depth;
                    local_38 = smoothstep((_e410 - _e411), _e413, _e414);
                } else {
                    local_38 = 0f;
                }
                let _e416 = local_38;
                f_7 = _e416;
                let _e417 = f_7;
                if (_e417 > 0f) {
                    let _e419 = v_10;
                    let _e420 = i_7;
                    let _e422 = count_4;
                    if ((_e420 + 1i) < _e422) {
                        let _e424 = i_7;
                        param_166 = (_e424 + 1i);
                        let _e426 = (*p_7);
                        param_167 = _e426;
                        let _e427 = (*n_14);
                        param_168 = _e427;
                        let _e428 = (*dpdx_1);
                        param_169 = _e428;
                        let _e429 = (*dpdy_1);
                        param_170 = _e429;
                        let _e430 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_166), (&param_167), (&param_168), (&param_169), (&param_170));
                        local_39 = _e430;
                    } else {
                        local_39 = 1f;
                    }
                    let _e431 = local_39;
                    let _e432 = f_7;
                    v_10 = mix(_e419, _e431, _e432);
                }
                let _e434 = v_10;
                return _e434;
            }
            let _e435 = split;
            previous_1 = _e435;
            continue;
        } else {
            break;
        }
        continuing {
            let _e436 = i_7;
            i_7 = (_e436 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_20: f32;
    var local_40: f32;
    var param_171: f32;

    let _e349 = (*uv_7);
    let _e350 = textureSample(shadowMapTexture, shadowMapSampler, _e349);
    d_20 = _e350.x;
    let _e352 = entersSurface_u0028_();
    if _e352 {
        let _e353 = (*z_2);
        let _e354 = d_20;
        let _e356 = (*range_1);
        param_171 = ((_e353 - _e354) * _e356);
        let _e358 = pastOccluder_u0028_f1_u003b((&param_171));
        local_40 = _e358;
    } else {
        let _e359 = (*z_2);
        let _e360 = d_20;
        local_40 = step(_e359, _e360);
    }
    let _e362 = local_40;
    return _e362;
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
    var phi_560_: bool;
    var phi_567_: bool;

    let _e367 = (*p_8);
    let _e369 = (*p_8);
    edge_3 = min(_e367.xy, (vec2(1f) - _e369.xy));
    let _e375 = edge_3[0u];
    let _e377 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e375, _e377));
    let _e380 = fade_1;
    let _e381 = (_e380 == 0f);
    phi_560_ = _e381;
    if !(_e381) {
        let _e384 = (*p_8)[2u];
        phi_560_ = (_e384 < 0f);
    }
    let _e387 = phi_560_;
    phi_567_ = _e387;
    if !(_e387) {
        let _e390 = (*p_8)[2u];
        phi_567_ = (_e390 > 1f);
    }
    let _e393 = phi_567_;
    if _e393 {
        return 1f;
    }
    let _e394 = textureDimensions(shadowMapTexture, 0i);
    d_21 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e394)));
    let _e400 = (*p_8)[2u];
    z_3 = (_e400 - 0.00024f);
    range_2 = 0f;
    let _e405 = unnamed.drawLightProjection[0][2u];
    let _e409 = unnamed.drawLightProjection[1][2u];
    let _e413 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e405, _e409, _e413)), 0.000001f));
    let _e418 = z_3;
    param_172 = _e418;
    let _e419 = (*p_8);
    param_173 = _e419.xy;
    let _e421 = range_2;
    param_174 = _e421;
    let _e422 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_172), (&param_173), (&param_174));
    v_11 = _e422;
    let _e423 = d_21;
    a_5 = (_e423 * vec2<f32>(0.53f, 1.23f));
    let _e425 = d_21;
    b_3 = (_e425 * vec2<f32>(1.23f, -0.53f));
    let _e427 = (*p_8);
    let _e429 = a_5;
    let _e431 = z_3;
    param_175 = _e431;
    param_176 = (_e427.xy + _e429);
    let _e432 = range_2;
    param_177 = _e432;
    let _e433 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_175), (&param_176), (&param_177));
    let _e434 = (*p_8);
    let _e436 = a_5;
    let _e438 = z_3;
    param_178 = _e438;
    param_179 = (_e434.xy - _e436);
    let _e439 = range_2;
    param_180 = _e439;
    let _e440 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_178), (&param_179), (&param_180));
    let _e442 = v_11;
    v_11 = (_e442 + (_e433 + _e440));
    let _e444 = (*p_8);
    let _e446 = b_3;
    let _e448 = z_3;
    param_181 = _e448;
    param_182 = (_e444.xy + _e446);
    let _e449 = range_2;
    param_183 = _e449;
    let _e450 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_181), (&param_182), (&param_183));
    let _e451 = (*p_8);
    let _e453 = b_3;
    let _e455 = z_3;
    param_184 = _e455;
    param_185 = (_e451.xy - _e453);
    let _e456 = range_2;
    param_186 = _e456;
    let _e457 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_184), (&param_185), (&param_186));
    let _e459 = v_11;
    v_11 = (_e459 + (_e450 + _e457));
    let _e461 = v_11;
    let _e463 = fade_1;
    return mix(1f, (_e461 * 0.2f), _e463);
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
    var phi_2430_: bool;
    var phi_2469_: bool;
    var phi_2480_: bool;

    phi_2430_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e365 = unnamed_1.smokeMap[3i][2u];
        phi_2430_ = (_e365 < 0.5f);
    }
    let _e368 = phi_2430_;
    if _e368 {
        return 1f;
    }
    let _e371 = unnamed_1.smokeMap[2i];
    let _e372 = (*p_9);
    at_8 = dot(_e371, vec4<f32>(_e372.x, _e372.y, _e372.z, 1f));
    let _e380 = unnamed_1.smokeMap[0i];
    let _e381 = (*p_9);
    let _e389 = unnamed_1.smokeMap[1i];
    let _e390 = (*p_9);
    uv_8 = vec2<f32>(dot(_e380, vec4<f32>(_e381.x, _e381.y, _e381.z, 1f)), dot(_e389, vec4<f32>(_e390.x, _e390.y, _e390.z, 1f)));
    let _e397 = at_8;
    let _e398 = (_e397 <= 0f);
    phi_2469_ = _e398;
    if !(_e398) {
        let _e400 = uv_8;
        phi_2469_ = any((_e400 < vec2<f32>(0f, 0f)));
    }
    let _e404 = phi_2469_;
    phi_2480_ = _e404;
    if !(_e404) {
        let _e406 = uv_8;
        let _e410 = unnamed_1.smokeMap[3i][1u];
        phi_2480_ = any((_e406 >= vec2((_e410 - 1f))));
    }
    let _e416 = phi_2480_;
    if _e416 {
        return 1f;
    }
    let _e417 = uv_8;
    a_6 = vec2<i32>(_e417);
    side_1 = vec2<i32>(2i, 1i);
    let _e422 = unnamed_1.smokeMap[3i][0u];
    let _e425 = a_6;
    let _e426 = side_1;
    corner_1 = (vec2<i32>(i32(_e422), 0i) + (_e425 * _e426));
    let _e429 = uv_8;
    let _e430 = a_6;
    f_8 = (_e429 - vec2<f32>(_e430));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_15 = 0i;
    loop {
        let _e433 = n_15;
        if (_e433 < 4i) {
            let _e435 = n_15;
            let _e437 = n_15;
            smokeStep_1 = vec2<i32>((_e435 & 1i), (_e437 >> u32(1i)));
            let _e441 = corner_1;
            let _e442 = smokeStep_1;
            let _e443 = side_1;
            texel_4 = (_e441 + (_e442 * _e443));
            let _e447 = smokeStep_1[0u];
            if (_e447 == 1i) {
                let _e450 = f_8[0u];
                local_41 = _e450;
            } else {
                let _e452 = f_8[0u];
                local_41 = (1f - _e452);
            }
            let _e454 = local_41;
            let _e456 = smokeStep_1[1u];
            if (_e456 == 1i) {
                let _e459 = f_8[1u];
                local_42 = _e459;
            } else {
                let _e461 = f_8[1u];
                local_42 = (1f - _e461);
            }
            let _e463 = local_42;
            share_2 = (_e454 * _e463);
            let _e465 = share_2;
            let _e466 = texel_4;
            let _e467 = textureLoad(localLightDataTexture, _e466, 0i);
            let _e469 = smokeNear_2;
            smokeNear_2 = (_e469 + (_e467 * _e465));
            let _e471 = share_2;
            let _e472 = texel_4;
            let _e474 = textureLoad(localLightDataTexture, (_e472 + vec2<i32>(1i, 0i)), 0i);
            let _e476 = smokeFar_2;
            smokeFar_2 = (_e476 + (_e474 * _e471));
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = n_15;
            n_15 = (_e478 + 1i);
        }
    }
    let _e480 = smokeNear_2;
    param_187 = _e480;
    let _e481 = smokeFar_2;
    param_188 = _e481;
    let _e482 = at_8;
    param_189 = _e482;
    let _e483 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_187), (&param_188), (&param_189));
    return _e483;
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
    var phi_2166_: bool;
    var phi_2173_: bool;
    var phi_2180_: bool;

    phi_2166_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e359 = (*layer_4)[1u];
        phi_2166_ = (_e359 <= 0f);
    }
    let _e362 = phi_2166_;
    phi_2173_ = _e362;
    if !(_e362) {
        let _e365 = (*map)[3u];
        phi_2173_ = (_e365 <= 0f);
    }
    let _e368 = phi_2173_;
    phi_2180_ = _e368;
    if !(_e368) {
        let _e371 = (*l_5)[1u];
        phi_2180_ = (_e371 <= 0.01f);
    }
    let _e374 = phi_2180_;
    if _e374 {
        return 1f;
    }
    let _e376 = (*p_10)[1u];
    let _e378 = (*layer_4)[0u];
    let _e381 = (*layer_4)[1u];
    h_7 = max(((_e376 - _e378) / _e381), 0f);
    let _e384 = h_7;
    if (_e384 >= 1f) {
        return 1f;
    }
    let _e386 = (*p_10);
    let _e388 = (*l_5);
    let _e391 = (*layer_4)[0u];
    let _e393 = (*p_10)[1u];
    let _e396 = (*l_5)[1u];
    let _e400 = (*layer_4);
    let _e404 = (*map)[0u];
    at_9 = ((((_e386.xz + (_e388.xz * ((_e391 - _e393) / _e396))) - _e400.zw) * _e404) - vec2(0.5f));
    let _e408 = at_9;
    side_2 = abs(((_e408 / vec2(127.5f)) - vec2(1f)));
    let _e415 = side_2[0u];
    let _e417 = side_2[1u];
    inside_4 = (1f - smoothstep(0.85f, 0.99f, max(_e415, _e417)));
    let _e422 = (*map)[2u];
    light_7 = _e422;
    let _e423 = inside_4;
    if (_e423 > 0f) {
        let _e425 = at_9;
        let _e428 = (*map)[1u];
        texel_5 = (vec2<i32>(_e425) + vec2<i32>(i32(_e428), 0i));
        let _e432 = at_9;
        f_9 = fract(_e432);
        let _e434 = texel_5;
        let _e435 = textureLoad(localLightDataTexture, _e434, 0i);
        let _e436 = texel_5;
        let _e438 = textureLoad(localLightDataTexture, (_e436 + vec2<i32>(1i, 0i)), 0i);
        let _e440 = f_9[0u];
        let _e443 = texel_5;
        let _e445 = textureLoad(localLightDataTexture, (_e443 + vec2<i32>(0i, 1i)), 0i);
        let _e446 = texel_5;
        let _e448 = textureLoad(localLightDataTexture, (_e446 + vec2<i32>(1i, 1i)), 0i);
        let _e450 = f_9[0u];
        let _e454 = f_9[1u];
        depth_1 = mix(mix(_e435, _e438, vec4(_e440)), mix(_e445, _e448, vec4(_e450)), vec4(_e454));
        let _e457 = h_7;
        part_1 = i32((4f * _e457));
        let _e460 = light_7;
        let _e461 = part_1;
        let _e463 = depth_1[_e461];
        let _e464 = part_1;
        if (_e464 < 3i) {
            let _e466 = part_1;
            let _e469 = depth_1[(_e466 + 1i)];
            local_43 = _e469;
        } else {
            local_43 = 0f;
        }
        let _e470 = local_43;
        let _e471 = h_7;
        let _e477 = inside_4;
        light_7 = mix(_e460, exp(-(mix(_e463, _e470, fract((4f * _e471))))), _e477);
    }
    let _e479 = light_7;
    let _e481 = (*map)[3u];
    return mix(1f, _e479, _e481);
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
    var phi_2862_: bool;

    let _e389 = unnamed.sun;
    param_190 = _e389.xyz;
    param_191 = vec3<f32>(0f, 0f, 0f);
    let _e391 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    l_6 = _e391;
    let _e392 = world;
    param_192 = _e392;
    let _e393 = l_6;
    param_193 = _e393;
    let _e395 = unnamed_1.cloudLayer;
    param_194 = _e395;
    let _e397 = unnamed_1.cloudMap;
    param_195 = _e397;
    let _e398 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_192), (&param_193), (&param_194), (&param_195));
    clouds = _e398;
    let _e399 = world;
    let _e400 = smokeBall;
    let _e404 = smokeBall[3u];
    let _e405 = l_6;
    param_196 = ((_e399 + _e400.xyz) + (_e405 * _e404));
    let _e408 = smokeSun_u0028_vf3_u003b((&param_196));
    let _e409 = clouds;
    clouds = (_e409 * _e408);
    phi_2862_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e414 = unnamed_1.cascadeView[3u];
        phi_2862_ = (_e414 < 0.5f);
    }
    let _e417 = phi_2862_;
    if _e417 {
        let _e419 = unnamed.drawLightProjection;
        let _e420 = world;
        let _e421 = surfaceNormal;
        let _e423 = (_e420 + (_e421 * 0.022f));
        shadowCoord = (_e419 * vec4<f32>(_e423.x, _e423.y, _e423.z, 1f)).xyz;
        let _e430 = shadowCoord;
        let _e434 = ((_e430.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e434.x;
        shadowCoord[1u] = _e434.y;
        let _e439 = entersSurface_u0028_();
        if _e439 {
            let _e441 = unnamed.drawLightProjection;
            let _e442 = world;
            let _e443 = shadowOffset;
            let _e444 = (_e442 + _e443);
            param_197 = (((_e441 * vec4<f32>(_e444.x, _e444.y, _e444.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e453 = visibility_u0028_vf3_u003b((&param_197));
            let _e454 = clouds;
            return (_e453 * _e454);
        }
        let _e456 = (*through);
        if (_e456 > 0f) {
            let _e458 = shadowCoord;
            let _e460 = unnamed.drawLightProjection;
            let _e461 = l_6;
            let _e462 = (*through);
            let _e463 = (_e461 * _e462);
            param_198 = (_e458 + ((_e460 * vec4<f32>(_e463.x, _e463.y, _e463.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e472 = visibility_u0028_vf3_u003b((&param_198));
            let _e473 = clouds;
            return (_e472 * _e473);
        }
        let _e475 = shadowCoord;
        param_199 = _e475;
        let _e476 = visibility_u0028_vf3_u003b((&param_199));
        let _e477 = clouds;
        return (_e476 * _e477);
    }
    let _e479 = (*n_16);
    let _e480 = l_6;
    if (dot(_e479, _e480) < 0f) {
        let _e483 = (*n_16);
        local_44 = -(_e483);
    } else {
        let _e485 = (*n_16);
        local_44 = _e485;
    }
    let _e486 = local_44;
    b_4 = _e486;
    let _e487 = entersSurface_u0028_();
    lightEnters_2 = _e487;
    let _e488 = lightEnters_2;
    if _e488 {
        let _e489 = world;
        let _e490 = shadowOffset;
        param_200 = (_e489 + _e490);
        let _e492 = l_6;
        param_201 = _e492;
        let _e493 = (*dpdx_2);
        param_202 = _e493;
        let _e494 = (*dpdy_2);
        param_203 = _e494;
        let _e495 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_200), (&param_201), (&param_202), (&param_203));
        let _e496 = clouds;
        return (_e495 * _e496);
    }
    let _e498 = (*through);
    if (_e498 > 0f) {
        let _e500 = world;
        let _e501 = l_6;
        let _e502 = (*through);
        param_204 = (_e500 + (_e501 * _e502));
        let _e505 = b_4;
        param_205 = _e505;
        let _e506 = (*dpdx_2);
        param_206 = _e506;
        let _e507 = (*dpdy_2);
        param_207 = _e507;
        let _e508 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207));
        let _e509 = clouds;
        return (_e508 * _e509);
    }
    let _e511 = world;
    param_208 = _e511;
    let _e512 = b_4;
    param_209 = _e512;
    let _e513 = (*dpdx_2);
    param_210 = _e513;
    let _e514 = (*dpdy_2);
    param_211 = _e514;
    let _e515 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_208), (&param_209), (&param_210), (&param_211));
    let _e516 = clouds;
    return (_e515 * _e516);
}

fn snowTrack_u0028_vf3_u003b(p_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_3: f32;
    var at_10: vec2<f32>;
    var inside_5: vec2<f32>;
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
    var texel_6: vec2<i32>;
    var pair: vec4<f32>;
    var level: vec2<f32>;
    var local_46: vec2<f32>;

    let _e365 = unnamed_1.snowTracks[0i][3u];
    side_3 = _e365;
    let _e366 = (*p_11);
    let _e371 = unnamed_1.snowTracks[0i][2u];
    at_10 = (_e366.xz / vec2(_e371));
    let _e374 = at_10;
    let _e377 = unnamed_1.snowTracks[0i];
    inside_5 = (_e374 - _e377.xy);
    let _e380 = inside_5;
    let _e381 = side_3;
    let _e382 = inside_5;
    border = min(_e380, (vec2(_e381) - _e382));
    let _e387 = border[0u];
    let _e389 = border[1u];
    if (min(_e387, _e389) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e392 = at_10;
    center_1 = floor(_e392);
    let _e394 = at_10;
    let _e395 = center_1;
    f_10 = (_e394 - _e395);
    let _e398 = f_10[0u];
    let _e402 = f_10[0u];
    let _e406 = f_10[0u];
    let _e409 = f_10[0u];
    let _e411 = f_10[0u];
    let _e415 = f_10[0u];
    let _e418 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e398)) * (1f - _e402)), ((0.5f + _e406) - (_e409 * _e411)), ((0.5f * _e415) * _e418));
    let _e422 = f_10[1u];
    let _e426 = f_10[1u];
    let _e430 = f_10[1u];
    let _e433 = f_10[1u];
    let _e435 = f_10[1u];
    let _e439 = f_10[1u];
    let _e442 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e422)) * (1f - _e426)), ((0.5f + _e430) - (_e433 * _e435)), ((0.5f * _e439) * _e442));
    let _e446 = f_10[0u];
    let _e449 = f_10[0u];
    let _e453 = f_10[0u];
    dx = vec3<f32>((_e446 - 1f), (1f - (2f * _e449)), _e453);
    let _e456 = f_10[1u];
    let _e459 = f_10[1u];
    let _e463 = f_10[1u];
    dz = vec3<f32>((_e456 - 1f), (1f - (2f * _e459)), _e463);
    let _e465 = center_1;
    first_3 = (vec2<i32>(_e465) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e469 = z_4;
        if (_e469 < 3i) {
            x_3 = 0i;
            loop {
                let _e471 = x_3;
                if (_e471 < 3i) {
                    let _e473 = first_3;
                    let _e474 = x_3;
                    let _e475 = z_4;
                    let _e478 = side_3;
                    texel_6 = ((_e473 + vec2<i32>(_e474, _e475)) & vec2((i32(_e478) - 1i)));
                    let _e486 = unnamed_1.snowTracks[1i][1u];
                    let _e489 = texel_6[0u];
                    let _e494 = texel_6[1u];
                    let _e496 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e486) + (_e489 >> u32(1i))), _e494), 0i);
                    pair = _e496;
                    let _e498 = texel_6[0u];
                    if ((_e498 & 1i) == 0i) {
                        let _e501 = pair;
                        local_46 = _e501.xy;
                    } else {
                        let _e503 = pair;
                        local_46 = _e503.zw;
                    }
                    let _e505 = local_46;
                    level = _e505;
                    let _e507 = level[1u];
                    let _e509 = (*p_11)[1u];
                    if (abs((_e507 - _e509)) > 0.6f) {
                        continue;
                    }
                    let _e514 = level[0u];
                    let _e518 = unnamed_1.snowTracks[1i][0u];
                    let _e521 = x_3;
                    let _e523 = dx[_e521];
                    let _e524 = z_4;
                    let _e526 = wz[_e524];
                    let _e528 = x_3;
                    let _e530 = wx[_e528];
                    let _e531 = z_4;
                    let _e533 = dz[_e531];
                    let _e535 = x_3;
                    let _e537 = wx[_e535];
                    let _e538 = z_4;
                    let _e540 = wz[_e538];
                    let _e544 = track;
                    track = (_e544 + (vec3<f32>((_e523 * _e526), (_e530 * _e533), (_e537 * _e540)) * max((_e514 - _e518), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e546 = x_3;
                    x_3 = (_e546 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e548 = z_4;
            z_4 = (_e548 + 1i);
        }
    }
    let _e553 = unnamed_1.snowTracks[0i][2u];
    let _e554 = track;
    let _e557 = (_e554.xy / vec2(_e553));
    track[0u] = _e557.x;
    track[1u] = _e557.y;
    let _e562 = track;
    let _e563 = side_3;
    let _e566 = border[0u];
    let _e568 = border[1u];
    return (_e562 * smoothstep(2f, (0.1f * _e563), min(_e566, _e568)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e345 = (*p_12);
    a_7 = fract((_e345.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e349 = a_7;
    let _e350 = a_7;
    let _e355 = a_7;
    a_7 = (_e355 + vec3(dot(_e349, (_e350.yzx + vec3(33.33f)))));
    let _e359 = a_7[0u];
    let _e361 = a_7[1u];
    let _e364 = a_7[2u];
    return fract(((_e359 + _e361) * _e364));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_222: vec2<f32>;
    var center_2: vec2<f32>;
    var param_223: vec2<f32>;
    var age: f32;
    var d_22: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_47: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e359 = layer_5;
        if (_e359 < 2i) {
            let _e361 = (*xz);
            let _e363 = layer_5;
            let _e366 = layer_5;
            p_13 = ((_e361 * 3.1f) + vec2<f32>((f32(_e363) * 17.3f), (f32(_e366) * 7.9f)));
            let _e371 = p_13;
            cell_3 = floor(_e371);
            let _e373 = cell_3;
            let _e374 = layer_5;
            param_222 = (_e373 + vec2((f32(_e374) * 31f)));
            let _e379 = hash21_u0028_vf2_u003b((&param_222));
            seed = _e379;
            let _e380 = cell_3;
            let _e383 = seed;
            let _e384 = cell_3;
            param_223 = (_e384 + vec2(5.7f));
            let _e387 = hash21_u0028_vf2_u003b((&param_223));
            center_2 = ((_e380 + vec2(0.25f)) + (vec2<f32>(_e383, _e387) * 0.5f));
            let _e391 = (*time);
            let _e393 = seed;
            age = fract(((_e391 * 1.1f) + (_e393 * 7.3f)));
            let _e397 = p_13;
            let _e398 = center_2;
            d_22 = (_e397 - _e398);
            let _e400 = d_22;
            r_3 = length(_e400);
            let _e402 = r_3;
            let _e403 = age;
            ring = (_e402 - (_e403 * 0.45f));
            let _e406 = ring;
            let _e409 = ring;
            let _e411 = ring;
            let _e416 = age;
            wave = ((sin((_e406 * 42f)) * exp(((-(_e409) * _e411) * 160f))) * (1f - _e416));
            let _e419 = r_3;
            if (_e419 > 0.0001f) {
                let _e421 = d_22;
                let _e422 = r_3;
                let _e425 = wave;
                local_47 = ((_e421 / vec2(_e422)) * _e425);
            } else {
                local_47 = vec2<f32>(0f, 0f);
            }
            let _e427 = local_47;
            let _e428 = slope_2;
            slope_2 = (_e428 + _e427);
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = layer_5;
            layer_5 = (_e430 + 1i);
        }
    }
    let _e432 = slope_2;
    return (_e432 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_224: vec2<f32>;
    var param_225: vec2<f32>;
    var param_226: vec2<f32>;
    var param_227: vec2<f32>;

    let _e350 = (*p_14);
    q_15 = floor(_e350);
    let _e352 = (*p_14);
    f_11 = fract(_e352);
    let _e354 = f_11;
    let _e355 = f_11;
    let _e357 = f_11;
    f_11 = ((_e354 * _e355) * (vec2(3f) - (_e357 * 2f)));
    let _e362 = q_15;
    param_224 = _e362;
    let _e363 = hash21_u0028_vf2_u003b((&param_224));
    let _e364 = q_15;
    param_225 = (_e364 + vec2<f32>(1f, 0f));
    let _e366 = hash21_u0028_vf2_u003b((&param_225));
    let _e368 = f_11[0u];
    let _e370 = q_15;
    param_226 = (_e370 + vec2<f32>(0f, 1f));
    let _e372 = hash21_u0028_vf2_u003b((&param_226));
    let _e373 = q_15;
    param_227 = (_e373 + vec2<f32>(1f, 1f));
    let _e375 = hash21_u0028_vf2_u003b((&param_227));
    let _e377 = f_11[0u];
    let _e380 = f_11[1u];
    return mix(mix(_e363, _e366, _e368), mix(_e372, _e375, _e377), _e380);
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
    var local_48: vec2<f32>;
    var param_238: vec2<f32>;
    var param_239: f32;
    var level_1: f32;
    var track_1: vec3<f32>;
    var local_49: vec3<f32>;
    var param_240: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_241: vec2<f32>;

    let _e381 = world;
    param_228 = _e381;
    let _e382 = shelterCover_u0028_vf3_u003b((&param_228));
    boxes = _e382;
    let _e383 = boxes;
    let _e384 = world;
    param_229 = _e384;
    let _e385 = (*geometric);
    param_230 = _e385;
    param_231 = 0i;
    let _e386 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_229), (&param_230), (&param_231));
    cover_2 = max(_e383, _e386);
    let _e391 = unnamed_1.weatherData[0i][0u];
    let _e395 = unnamed_1.weatherData[1i][0u];
    let _e396 = cover_2;
    wet = mix(_e391, _e395, _e396);
    snow = 0f;
    let _e401 = unnamed_1.weatherData[0i][2u];
    let _e405 = unnamed_1.weatherData[1i][1u];
    if ((_e401 + _e405) > 0f) {
        let _e411 = unnamed_1.weatherData[0i][2u];
        let _e415 = unnamed_1.weatherData[1i][1u];
        let _e416 = boxes;
        let _e417 = world;
        param_232 = _e417;
        let _e418 = (*geometric);
        param_233 = _e418;
        param_234 = 1i;
        let _e419 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_232), (&param_233), (&param_234));
        snow = mix(_e411, _e415, max(_e416, _e419));
    }
    let _e425 = unnamed_1.weatherData[0i][1u];
    let _e426 = cover_2;
    puddles = (_e425 * (1f - _e426));
    let _e432 = unnamed_1.weatherData[20i][3u];
    let _e433 = cover_2;
    rings = (_e432 * (1f - _e433));
    let _e437 = (*geometric)[1u];
    up = clamp(_e437, 0f, 1f);
    let _e439 = world;
    let _e444 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e439.xz / vec2(max(_e444, 0.001f)));
    let _e448 = xz_1;
    param_235 = _e448;
    let _e449 = noise2_u0028_vf2_u003b((&param_235));
    let _e451 = xz_1;
    param_236 = ((_e451 * 2.7f) + vec2(3.1f));
    let _e455 = noise2_u0028_vf2_u003b((&param_236));
    let _e458 = xz_1;
    param_237 = ((_e458 * 7.3f) + vec2(1.7f));
    let _e462 = noise2_u0028_vf2_u003b((&param_237));
    pattern = (((0.62f * _e449) + (0.26f * _e455)) + (0.12f * _e462));
    let _e465 = wet;
    if (_e465 > 0f) {
        let _e467 = wet;
        let _e468 = up;
        let _e472 = pattern;
        w_1 = ((_e467 * (0.45f + (0.55f * _e468))) * (0.85f + (0.3f * _e472)));
        let _e476 = w_1;
        w_1 = clamp(_e476, 0f, 1f);
        let _e478 = w_1;
        let _e480 = (*metallic_4);
        let _e484 = (*base_7);
        (*base_7) = (_e484 * (1f - ((0.5f * _e478) * (1f - _e480))));
        let _e486 = (*roughness_8);
        let _e487 = (*roughness_8);
        let _e489 = w_1;
        (*roughness_8) = mix(_e486, min(_e487, 0.12f), _e489);
    }
    let _e491 = puddles;
    let _e493 = up;
    if ((_e491 > 0f) && (_e493 > 0.9f)) {
        let _e496 = puddles;
        let _e499 = puddles;
        let _e502 = pattern;
        let _e505 = up;
        water = (smoothstep(((1f - _e496) - 0.04f), ((1f - _e499) + 0.04f), (1f - _e502)) * smoothstep(0.9f, 0.97f, _e505));
        let _e508 = water;
        let _e510 = (*metallic_4);
        let _e514 = (*base_7);
        (*base_7) = (_e514 * (1f - ((0.35f * _e508) * (1f - _e510))));
        let _e516 = (*metallic_4);
        let _e517 = water;
        (*metallic_4) = mix(_e516, 0f, _e517);
        let _e519 = (*roughness_8);
        let _e520 = water;
        (*roughness_8) = mix(_e519, 0.02f, _e520);
        let _e522 = (*ao_2);
        let _e523 = water;
        (*ao_2) = mix(_e522, 1f, _e523);
        let _e525 = rings;
        if (_e525 > 0f) {
            let _e527 = rings;
            let _e528 = world;
            param_238 = _e528.xz;
            let _e532 = unnamed.camera[3u];
            param_239 = _e532;
            let _e533 = ripples_u0028_vf2_u003b_f1_u003b((&param_238), (&param_239));
            local_48 = (_e533 * _e527);
        } else {
            local_48 = vec2<f32>(0f, 0f);
        }
        let _e535 = local_48;
        slope_3 = _e535;
        let _e536 = (*n_17);
        let _e538 = slope_3[0u];
        let _e541 = slope_3[1u];
        let _e545 = water;
        (*n_17) = normalize(mix(_e536, normalize(vec3<f32>(-(_e538), 1f, -(_e541))), vec3(_e545)));
    }
    let _e549 = snow;
    if (_e549 > 0f) {
        let _e551 = up;
        level_1 = smoothstep(0.1f, 0.7f, _e551);
        let _e556 = unnamed_1.snowTracks[1i][3u];
        if (_e556 > 0.5f) {
            let _e558 = world;
            param_240 = _e558;
            let _e559 = snowTrack_u0028_vf3_u003b((&param_240));
            local_49 = _e559;
        } else {
            local_49 = vec3<f32>(0f, 0f, 0f);
        }
        let _e560 = local_49;
        track_1 = _e560;
        let _e561 = snow;
        let _e565 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e561 * _e565);
        let _e568 = track_1[2u];
        let _e571 = snow;
        snow = (_e571 * (1f - smoothstep(0.75f, 1f, _e568)));
        let _e573 = level_1;
        let _e574 = snow;
        let _e577 = snow;
        let _e580 = pattern;
        let _e583 = world;
        param_241 = (_e583.xz * 9.1f);
        let _e586 = noise2_u0028_vf2_u003b((&param_241));
        lying = (_e573 * smoothstep(((1f - _e574) - 0.1f), ((1f - _e577) + 0.1f), ((1f - (0.5f * _e580)) - (0.5f * _e586))));
        let _e591 = lying;
        snowCover = _e591;
        let _e592 = (*base_7);
        let _e594 = track_1[2u];
        let _e598 = lying;
        (*base_7) = mix(_e592, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e594))), vec3(_e598));
        let _e601 = (*metallic_4);
        let _e602 = lying;
        (*metallic_4) = mix(_e601, 0f, _e602);
        let _e604 = (*roughness_8);
        let _e605 = lying;
        (*roughness_8) = mix(_e604, 0.7f, _e605);
        let _e607 = (*ao_2);
        let _e608 = lying;
        let _e611 = track_1[2u];
        let _e613 = level_1;
        (*ao_2) = (mix(_e607, 1f, _e608) * (1f - ((0.45f * _e611) * _e613)));
        let _e617 = (*n_17);
        let _e618 = (*geometric);
        let _e619 = lying;
        let _e622 = level_1;
        let _e623 = thickness_1;
        let _e626 = track_1[0u];
        let _e628 = track_1[1u];
        (*n_17) = normalize((mix(_e617, _e618, vec3(_e619)) + (vec3<f32>(_e626, 0f, _e628) * (_e622 * _e623))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;

    let _e350 = coord;
    let _e351 = dpdx(_e350);
    uvX = _e351;
    let _e352 = coord;
    let _e353 = dpdy(_e352);
    uvY = _e353;
    let _e355 = uvX[0u];
    let _e357 = uvY[1u];
    let _e360 = uvX[1u];
    let _e362 = uvY[0u];
    det_1 = ((_e355 * _e357) - (_e360 * _e362));
    let _e365 = (*dpdy_3);
    let _e367 = uvX[0u];
    let _e369 = (*dpdx_3);
    let _e371 = uvY[0u];
    let _e374 = det_1;
    param_242 = (((_e365 * _e367) - (_e369 * _e371)) * select(1f, -1f, (_e374 < 0f)));
    param_243 = vec3<f32>(0f, 1f, 0f);
    let _e378 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_242), (&param_243));
    return _e378;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_18: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_50: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;

    let _e358 = world;
    let _e359 = dpdx(_e358);
    dx_1 = _e359;
    let _e360 = world;
    let _e361 = dpdy(_e360);
    dy = _e361;
    let _e362 = coord;
    let _e363 = dpdx(_e362);
    uvX_1 = _e363;
    let _e364 = coord;
    let _e365 = dpdy(_e364);
    uvY_1 = _e365;
    let _e367 = uvX_1[0u];
    let _e369 = uvY_1[1u];
    let _e372 = uvX_1[1u];
    let _e374 = uvY_1[0u];
    det_2 = ((_e367 * _e369) - (_e372 * _e374));
    let _e377 = det_2;
    let _e378 = det_2;
    let _e380 = uvX_1;
    let _e381 = uvX_1;
    let _e384 = uvY_1;
    let _e385 = uvY_1;
    if ((_e377 * _e378) <= ((0.0000000001f * dot(_e380, _e381)) * dot(_e384, _e385))) {
        let _e389 = (*n_18);
        return _e389;
    }
    let _e390 = dx_1;
    let _e392 = uvY_1[1u];
    let _e394 = dy;
    let _e396 = uvX_1[1u];
    let _e399 = det_2;
    du = (((_e390 * _e392) - (_e394 * _e396)) * sign(_e399));
    let _e402 = dy;
    let _e404 = uvX_1[0u];
    let _e406 = dx_1;
    let _e408 = uvY_1[0u];
    let _e411 = det_2;
    dv = (((_e402 * _e404) - (_e406 * _e408)) * sign(_e411));
    let _e414 = du;
    let _e415 = (*n_18);
    let _e416 = (*n_18);
    let _e417 = du;
    tangent = (_e414 - (_e415 * dot(_e416, _e417)));
    let _e421 = tangent;
    let _e422 = tangent;
    let _e424 = du;
    let _e425 = du;
    if (dot(_e421, _e422) <= (0.0000000001f * dot(_e424, _e425))) {
        let _e429 = (*n_18);
        return _e429;
    }
    let _e430 = tangent;
    tangent = normalize(_e430);
    let _e432 = (*n_18);
    let _e433 = tangent;
    bitangent = cross(_e432, _e433);
    let _e435 = bitangent;
    let _e436 = dv;
    handedness = dot(_e435, _e436);
    let _e438 = handedness;
    let _e439 = handedness;
    let _e441 = dv;
    let _e442 = dv;
    if ((_e438 * _e439) <= (0.0000000001f * dot(_e441, _e442))) {
        let _e446 = (*n_18);
        return _e446;
    }
    let _e447 = (*sampleRGB);
    local_50 = ((_e447 * 2f) - vec3(1f));
    let _e453 = unnamed.emissionNormal[3u];
    let _e454 = local_50;
    let _e456 = (_e454.xy * _e453);
    local_50[0u] = _e456.x;
    local_50[1u] = _e456.y;
    let _e461 = tangent;
    let _e463 = local_50[0u];
    let _e465 = bitangent;
    let _e466 = handedness;
    let _e470 = local_50[1u];
    let _e473 = (*n_18);
    let _e475 = local_50[2u];
    param_244 = (((_e461 * _e463) + ((_e465 * sign(_e466)) * _e470)) + (_e473 * _e475));
    let _e478 = (*n_18);
    param_245 = _e478;
    let _e479 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    return _e479;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_19: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_51: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: f32;
    var param_260: f32;
    var param_261: f32;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var l_7: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var local_52: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var local_53: f32;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec2<f32>;
    var param_280: f32;
    var param_281: vec3<f32>;
    var param_282: f32;
    var param_283: f32;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: f32;
    var param_288: vec3<f32>;
    var param_289: f32;
    var param_290: f32;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: f32;
    var param_300: f32;
    var param_301: f32;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var first_4: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_54: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_305: i32;
    var entry: vec2<f32>;
    var local_55: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_8: i32;
    var param_306: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_307: i32;
    var intensity_1: vec4<f32>;
    var param_308: i32;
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
    var param_309: i32;
    var param_310: i32;
    var param_311: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_312: i32;
    var settings_1: vec4<f32>;
    var param_313: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_314: f32;
    var param_315: bool;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: f32;
    var param_319: f32;
    var local_56: f32;
    var param_320: i32;
    var param_321: i32;
    var param_322: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_326: f32;
    var param_327: f32;
    var param_328: vec3<f32>;
    var param_329: f32;
    var param_330: f32;
    var param_331: f32;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: f32;
    var param_341: f32;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: vec3<f32>;
    var param_345: f32;
    var param_346: vec3<f32>;
    var param_347: f32;
    var param_348: f32;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: f32;
    var param_358: f32;
    var param_359: f32;
    var param_360: vec3<f32>;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_57: f32;
    var reflection_2: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: f32;
    var param_366: f32;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: f32;
    var param_372: f32;
    var param_373: f32;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: f32;
    var param_379: f32;
    var param_380: vec3<f32>;
    var view_1: i32;
    var param_381: i32;
    var param_382: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: f32;
    var radiance: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var phi_8173_: bool;
    var phi_8229_: bool;
    var phi_8334_: bool;
    var phi_8342_: bool;
    var phi_8354_: bool;
    var phi_8369_: bool;
    var phi_8856_: bool;

    let _e577 = unnamed.baseFactor;
    let _e578 = albedo;
    base_8 = (_e577 * _e578);
    let _e581 = unnamed.emissionNormal;
    emission = _e581.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e583 = surfaceNormal;
    param_246 = _e583;
    param_247 = vec3<f32>(0f, 1f, 0f);
    let _e584 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    n_19 = _e584;
    let _e585 = cardWorld_1;
    let _e586 = dpdx(_e585);
    dpdx_4 = _e586;
    let _e587 = cardWorld_1;
    let _e588 = dpdy(_e587);
    dpdy_4 = _e588;
    let _e590 = gl_FragCoord_1[2u];
    let _e591 = dpdx(_e590);
    let _e593 = gl_FragCoord_1[2u];
    let _e594 = dpdy(_e593);
    depthSlope_1 = vec2<f32>(_e591, _e594);
    let _e597 = metalRoughOcclusion[3u];
    if (_e597 > 0.5f) {
        let _e599 = mapRegion;
        tile_3 = (_e599.zw * 0.5f);
        let _e602 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e602)));
        let _e607 = mapRegion;
        let _e609 = coord;
        let _e610 = tile_3;
        let _e612 = edge_4;
        let _e613 = edge_4;
        let _e614 = tile_3;
        let _e615 = edge_4;
        uv_9 = (_e607.xy + clamp((_e609 * _e610), _e612, max(_e613, (_e614 - _e615))));
        let _e620 = uv_9;
        let _e621 = textureSample(atlasTexture, atlasSampler, _e620);
        colorMap = _e621;
        let _e622 = colorMap;
        param_248 = _e622.xyz;
        let _e624 = srgbToLinear_u0028_vf3_u003b((&param_248));
        let _e626 = colorMap[3u];
        let _e631 = base_8;
        base_8 = (_e631 * vec4<f32>(_e624.x, _e624.y, _e624.z, _e626));
        let _e633 = uv_9;
        let _e635 = tile_3[0u];
        let _e638 = textureSample(atlasTexture, atlasSampler, (_e633 + vec2<f32>(_e635, 0f)));
        let _e639 = n_19;
        param_249 = _e639;
        param_250 = _e638.xyz;
        let _e641 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_249), (&param_250));
        n_19 = _e641;
        let _e642 = uv_9;
        let _e644 = tile_3[1u];
        let _e647 = textureSample(atlasTexture, atlasSampler, (_e642 + vec2<f32>(0f, _e644)));
        orm = _e647.xyz;
        let _e649 = uv_9;
        let _e650 = tile_3;
        let _e652 = textureSample(atlasTexture, atlasSampler, (_e649 + _e650));
        param_251 = _e652.xyz;
        let _e654 = srgbToLinear_u0028_vf3_u003b((&param_251));
        let _e655 = emission;
        emission = (_e655 * _e654);
    }
    let _e657 = bakedMaterial;
    orm = _e657.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e661 = unnamed.drawFiber[3u];
    isStrand = (_e661 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e663 = isStrand;
    if _e663 {
        let _e666 = unnamed.drawFiber[3u];
        if (_e666 > 1.5f) {
            let _e668 = surfaceNormal;
            param_252 = _e668;
            param_253 = vec3<f32>(0f, 1f, 0f);
            let _e669 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
            local_51 = _e669;
        } else {
            let _e670 = dpdx_4;
            param_254 = _e670;
            let _e671 = dpdy_4;
            param_255 = _e671;
            let _e672 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_254), (&param_255));
            local_51 = _e672;
        }
        let _e673 = local_51;
        strand = _e673;
    }
    let _e675 = unnamed.drawScatter;
    scatter_2 = _e675.xyz;
    let _e678 = metalRoughOcclusion[0u];
    let _e680 = orm[2u];
    metallic_5 = clamp((_e678 * _e680), 0f, 1f);
    let _e684 = metalRoughOcclusion[1u];
    let _e686 = orm[1u];
    roughness_9 = clamp((_e684 * _e686), 0.045f, 1f);
    let _e690 = orm[0u];
    let _e692 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e690, _e692);
    let _e695 = unnamed.drawThin;
    thin = _e695.xyz;
    let _e698 = bakedMaterial[3u];
    let _e699 = thin;
    thin = (_e699 * _e698);
    let _e704 = unnamed_1.weatherData[1i][3u];
    let _e705 = (_e704 > 0f);
    phi_8173_ = _e705;
    if !(_e705) {
        let _e709 = unnamed_1.weatherData[0i];
        let _e712 = unnamed_1.weatherData[0i];
        let _e717 = unnamed_1.weatherData[1i][0u];
        let _e722 = unnamed_1.weatherData[1i][1u];
        phi_8173_ = (((dot(_e709, _e712) + _e717) + _e722) > 0f);
    }
    let _e726 = phi_8173_;
    weather = _e726;
    if NO_WEATHER {
        weather = false;
    }
    let _e727 = weather;
    if _e727 {
        let _e728 = base_8;
        b_5 = _e728.xyz;
        let _e730 = surfaceNormal;
        param_256 = _e730;
        param_257 = vec3<f32>(0f, 1f, 0f);
        let _e731 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_256), (&param_257));
        let _e732 = b_5;
        param_258 = _e732;
        let _e733 = metallic_5;
        param_259 = _e733;
        let _e734 = roughness_9;
        param_260 = _e734;
        let _e735 = ao_3;
        param_261 = _e735;
        let _e736 = n_19;
        param_262 = _e736;
        param_263 = _e731;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_258), (&param_259), (&param_260), (&param_261), (&param_262), (&param_263));
        let _e737 = param_258;
        b_5 = _e737;
        let _e738 = param_259;
        metallic_5 = _e738;
        let _e739 = param_260;
        roughness_9 = _e739;
        let _e740 = param_261;
        ao_3 = _e740;
        let _e741 = param_262;
        n_19 = _e741;
        let _e742 = b_5;
        base_8[0u] = _e742.x;
        base_8[1u] = _e742.y;
        base_8[2u] = _e742.z;
    }
    let _e749 = base_8;
    shadedBase = _e749.xyz;
    let _e751 = metallic_5;
    let _e753 = snowCover;
    let _e756 = scatter_2;
    scatter_2 = (_e756 * ((1f - _e751) * (1f - _e753)));
    let _e760 = unnamed.drawScatter[3u];
    let _e761 = (_e760 > 0f);
    phi_8229_ = _e761;
    if _e761 {
        let _e762 = scatter_2;
        phi_8229_ = any((_e762 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e766 = phi_8229_;
    isSoft = _e766;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e767 = surfaceNormal;
    param_264 = _e767;
    let _e768 = n_19;
    param_265 = _e768;
    let _e769 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_264), (&param_265));
    smoothNormal_1 = _e769;
    let _e770 = snowCover;
    if (_e770 > 0.5f) {
        isStrand = false;
    }
    let _e772 = isSoft;
    if _e772 {
        let _e775 = unnamed.drawScatter[3u];
        lightDepth = _e775;
        let _e776 = smoothNormal_1;
        let _e779 = unnamed.drawScatter[3u];
        shadowOffset = (_e776 * _e779);
    }
    let _e781 = isStrand;
    if _e781 {
        isSoft = false;
        let _e784 = unnamed.drawFiber[2u];
        lightDepth = _e784;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e785 = metallic_5;
    let _e787 = snowCover;
    let _e790 = thin;
    thin = (_e790 * ((1f - _e785) * (1f - _e787)));
    let _e792 = thin;
    translucent = any((_e792 > vec3<f32>(0f, 0f, 0f)));
    let _e795 = shadedBase;
    let _e796 = thin;
    let _e801 = shadedBase;
    shadedBase = (_e801 / max(vec3<f32>(1f, 1f, 1f), (_e795 * (vec3(1f) + _e796))));
    let _e803 = shadedBase;
    let _e804 = thin;
    farBase = (_e803 * _e804);
    let _e807 = unnamed.camera;
    let _e809 = world;
    param_266 = (_e807.xyz - _e809);
    let _e811 = n_19;
    param_267 = _e811;
    let _e812 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_266), (&param_267));
    v_12 = _e812;
    let _e814 = unnamed.sun;
    param_268 = _e814.xyz;
    param_269 = vec3<f32>(0f, 0f, 0f);
    let _e816 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_268), (&param_269));
    l_7 = _e816;
    let _e817 = isStrand;
    if _e817 {
        let _e820 = unnamed.drawFiber[3u];
        if (_e820 > 1.5f) {
            let _e822 = strand;
            let _e823 = v_12;
            param_270 = (_e822 + (_e823 * 0.5f));
            let _e826 = strand;
            param_271 = _e826;
            let _e827 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
            local_52 = _e827;
        } else {
            let _e828 = v_12;
            let _e829 = strand;
            let _e830 = v_12;
            let _e831 = strand;
            param_272 = (_e828 - (_e829 * dot(_e830, _e831)));
            let _e835 = n_19;
            param_273 = _e835;
            let _e836 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
            local_52 = _e836;
        }
        let _e837 = local_52;
        n_19 = _e837;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8334_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e841 = unnamed_1.cascadeView[3u];
        phi_8334_ = (_e841 < 0.5f);
    }
    let _e844 = phi_8334_;
    phi_8342_ = _e844;
    if !(_e844) {
        let _e846 = n_19;
        let _e847 = l_7;
        phi_8342_ = (dot(_e846, _e847) > 0f);
    }
    let _e851 = phi_8342_;
    let _e852 = translucent;
    let _e854 = isSoft;
    let _e856 = isStrand;
    let _e857 = (((_e851 || _e852) || _e854) || _e856);
    phi_8354_ = _e857;
    if !(_e857) {
        let _e859 = debugView_u0028_();
        phi_8354_ = (_e859 == 9i);
    }
    let _e862 = phi_8354_;
    if _e862 {
        let _e863 = surfaceNormal;
        param_274 = _e863;
        let _e864 = n_19;
        param_275 = _e864;
        let _e865 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
        let _e866 = translucent;
        phi_8369_ = _e866;
        if _e866 {
            let _e867 = n_19;
            let _e868 = l_7;
            phi_8369_ = (dot(_e867, _e868) < 0f);
        }
        let _e872 = phi_8369_;
        if _e872 {
            let _e875 = unnamed.drawThin[3u];
            local_53 = _e875;
        } else {
            local_53 = 0f;
        }
        param_276 = _e865;
        let _e876 = dpdx_4;
        param_277 = _e876;
        let _e877 = dpdy_4;
        param_278 = _e877;
        let _e878 = depthSlope_1;
        param_279 = _e878;
        let _e879 = local_53;
        param_280 = _e879;
        let _e880 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_276), (&param_277), (&param_278), (&param_279), (&param_280));
        shadow_3 = _e880;
        let _e881 = shadow_3;
        if (_e881 > 0f) {
            let _e883 = isStrand;
            if _e883 {
                let _e884 = shadedBase;
                param_281 = _e884;
                let _e885 = roughness_9;
                param_282 = _e885;
                param_283 = 1f;
                let _e886 = strand;
                param_284 = _e886;
                let _e887 = v_12;
                param_285 = _e887;
                let _e888 = l_7;
                param_286 = _e888;
                let _e889 = shadow_3;
                param_287 = _e889;
                let _e890 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_281), (&param_282), (&param_283), (&param_284), (&param_285), (&param_286), (&param_287));
                direct_1 = _e890;
            } else {
                let _e891 = isSoft;
                if _e891 {
                    let _e892 = shadedBase;
                    param_288 = _e892;
                    let _e893 = roughness_9;
                    param_289 = _e893;
                    param_290 = 1f;
                    let _e894 = scatter_2;
                    param_291 = _e894;
                    let _e895 = n_19;
                    param_292 = _e895;
                    let _e896 = smoothNormal_1;
                    param_293 = _e896;
                    let _e897 = v_12;
                    param_294 = _e897;
                    let _e898 = l_7;
                    param_295 = _e898;
                    let _e899 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293), (&param_294), (&param_295));
                    let _e900 = shadow_3;
                    param_296 = _e900;
                    let _e901 = scatter_2;
                    param_297 = _e901;
                    let _e902 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_296), (&param_297));
                    let _e903 = shadow_3;
                    direct_1 = (_e899 * (_e902 / vec3(_e903)));
                } else {
                    let _e907 = shadedBase;
                    param_298 = _e907;
                    let _e908 = metallic_5;
                    param_299 = _e908;
                    let _e909 = roughness_9;
                    param_300 = _e909;
                    param_301 = 1f;
                    let _e910 = n_19;
                    param_302 = _e910;
                    let _e911 = v_12;
                    param_303 = _e911;
                    let _e912 = l_7;
                    param_304 = _e912;
                    let _e913 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303), (&param_304));
                    direct_1 = _e913;
                }
            }
            let _e914 = translucent;
            if _e914 {
                let _e915 = farBase;
                let _e916 = n_19;
                let _e917 = l_7;
                let _e923 = direct_1;
                direct_1 = (_e923 + (_e915 * (0.96f * max(-(dot(_e916, _e917)), 0f))));
            }
            let _e927 = unnamed_1.skyLight[0i];
            let _e929 = shadow_3;
            let _e931 = direct_1;
            direct_1 = (_e931 * (_e927.xyz * _e929));
        }
    }
    first_4 = 0i;
    count_5 = 0i;
    let _e936 = unnamed_1.localLights[0i][0u];
    clustered = (_e936 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e938 = clustered;
    if _e938 {
        let _e941 = unnamed_1.localLights[1i];
        grid_3 = _e941;
        let _e944 = unnamed_1.localLights[2i];
        slices = _e944;
        let _e945 = screenPosition;
        let _e948 = screenPosition[2u];
        ndc_5 = (_e945.xy / vec2(_e948));
        let _e951 = ndc_5;
        let _e955 = grid_3;
        let _e959 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e951 * 0.5f) + vec2(0.5f)) * _e955.xy)), vec2<f32>(0f, 0f), (_e959.xy - vec2(1f))));
        let _e965 = world;
        let _e967 = unnamed.camera;
        range_3 = length((_e965 - _e967.xyz));
        let _e971 = range_3;
        let _e973 = slices[0u];
        if (_e971 <= _e973) {
            local_54 = 0i;
        } else {
            let _e975 = range_3;
            let _e977 = slices[0u];
            let _e981 = slices[1u];
            local_54 = i32(floor((log((_e975 / _e977)) * _e981)));
        }
        let _e985 = local_54;
        slice = _e985;
        let _e986 = slice;
        let _e988 = grid_3[2u];
        if (_e986 < i32(_e988)) {
            let _e991 = slice;
            let _e993 = grid_3[1u];
            let _e997 = tile_4[1u];
            let _e1000 = grid_3[0u];
            let _e1004 = tile_4[0u];
            cluster = ((((_e991 * i32(_e993)) + _e997) * i32(_e1000)) + _e1004);
            let _e1007 = grid_3[3u];
            let _e1009 = cluster;
            param_305 = (i32(_e1007) + (_e1009 / 2i));
            let _e1012 = lightTexel_u0028_i1_u003b((&param_305));
            ranges = _e1012;
            let _e1013 = cluster;
            if ((_e1013 & 1i) == 0i) {
                let _e1016 = ranges;
                local_55 = _e1016.xy;
            } else {
                let _e1018 = ranges;
                local_55 = _e1018.zw;
            }
            let _e1020 = local_55;
            entry = _e1020;
            let _e1022 = entry[0u];
            first_4 = i32(_e1022);
            let _e1025 = entry[1u];
            count_5 = i32(_e1025);
        }
    }
    k_3 = 0i;
    loop {
        let _e1027 = k_3;
        let _e1028 = count_5;
        if (_e1027 < _e1028) {
            let _e1030 = first_4;
            let _e1031 = k_3;
            item = (_e1030 + _e1031);
            let _e1036 = unnamed_1.localLights[2i][2u];
            let _e1038 = item;
            param_306 = (i32(_e1036) + (_e1038 / 4i));
            let _e1041 = lightTexel_u0028_i1_u003b((&param_306));
            let _e1042 = item;
            let _e1043 = (_e1042 & 3i);
            i_8 = i32(select(select(select(_e1041[0i], _e1041[1i], (1i == _e1043)), _e1041[2i], (2i == _e1043)), _e1041[3i], (3i == _e1043)));
            let _e1059 = i_8;
            offset_13 = (4i * _e1059);
            let _e1061 = offset_13;
            param_307 = _e1061;
            let _e1062 = lightTexel_u0028_i1_u003b((&param_307));
            source = _e1062;
            let _e1063 = offset_13;
            param_308 = (_e1063 + 1i);
            let _e1065 = lightTexel_u0028_i1_u003b((&param_308));
            intensity_1 = _e1065;
            let _e1066 = intensity_1;
            if !(any((_e1066.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1071 = source;
            let _e1073 = world;
            delta = (_e1071.xyz - _e1073);
            let _e1075 = delta;
            let _e1076 = delta;
            d2_ = dot(_e1075, _e1076);
            let _e1079 = source[3u];
            let _e1081 = source[3u];
            r2_ = (_e1079 * _e1081);
            let _e1083 = d2_;
            let _e1085 = d2_;
            let _e1086 = r2_;
            if ((_e1083 <= 0.00000000000000000001f) || (_e1085 >= _e1086)) {
                continue;
            }
            let _e1089 = delta;
            let _e1090 = d2_;
            toward = (_e1089 * inverseSqrt(_e1090));
            let _e1094 = intensity_1[3u];
            spot_1 = (_e1094 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1097 = intensity_1[3u];
            if (abs((_e1097 - 0.5f)) > 1f) {
                let _e1104 = unnamed_1.localLights[1i][3u];
                let _e1106 = i_8;
                let _e1110 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1104) + (3i * (_e1106 - i32(_e1110))));
                let _e1115 = moreAt;
                param_309 = _e1115;
                let _e1116 = lightTexel_u0028_i1_u003b((&param_309));
                lampMore = _e1116;
                let _e1118 = lampMore[0u];
                let _e1122 = unnamed.drawLayers[0u];
                if ((i32(_e1118) & i32(_e1122)) == 0i) {
                    continue;
                }
                let _e1127 = lampMore[2u];
                isArea = (_e1127 > 0f);
                let _e1129 = isArea;
                if _e1129 {
                    spot_1 = false;
                    let _e1130 = moreAt;
                    param_310 = (_e1130 + 1i);
                    let _e1132 = lightTexel_u0028_i1_u003b((&param_310));
                    areaSide_2 = _e1132;
                    let _e1133 = moreAt;
                    param_311 = (_e1133 + 2i);
                    let _e1135 = lightTexel_u0028_i1_u003b((&param_311));
                    areaRise_2 = _e1135;
                }
            }
            let _e1136 = translucent;
            let _e1137 = isSoft;
            let _e1139 = isStrand;
            litThrough = ((_e1136 || _e1137) || _e1139);
            let _e1141 = n_19;
            let _e1142 = toward;
            let _e1145 = litThrough;
            let _e1148 = isArea;
            if (((dot(_e1141, _e1142) <= 0f) && !(_e1145)) && !(_e1148)) {
                continue;
            }
            let _e1151 = d2_;
            let _e1152 = r2_;
            ratio = (_e1151 / _e1152);
            let _e1154 = ratio;
            let _e1155 = ratio;
            cutoff = max(0f, (1f - (_e1154 * _e1155)));
            let _e1159 = cutoff;
            let _e1160 = cutoff;
            let _e1162 = d2_;
            attenuation = ((_e1159 * _e1160) / max(_e1162, 0.0001f));
            let _e1166 = lampMore[1u];
            if (_e1166 != 0f) {
                let _e1168 = d2_;
                let _e1171 = lampMore[1u];
                let _e1173 = attenuation;
                attenuation = (_e1173 * pow(max(_e1168, 0.0001f), _e1171));
            }
            let _e1175 = offset_13;
            param_312 = (_e1175 + 2i);
            let _e1177 = lightTexel_u0028_i1_u003b((&param_312));
            cone = _e1177;
            let _e1178 = offset_13;
            param_313 = (_e1178 + 3i);
            let _e1180 = lightTexel_u0028_i1_u003b((&param_313));
            settings_1 = _e1180;
            shadowSpread_1 = 1f;
            let _e1181 = spot_1;
            if _e1181 {
                let _e1182 = cone;
                let _e1184 = toward;
                angle = dot(_e1182.xyz, -(_e1184));
                let _e1187 = angle;
                let _e1189 = cone[3u];
                if (_e1187 <= _e1189) {
                    continue;
                }
                let _e1192 = settings_1[0u];
                let _e1194 = cone[3u];
                if (_e1192 > _e1194) {
                    let _e1197 = cone[3u];
                    let _e1199 = settings_1[0u];
                    let _e1200 = angle;
                    let _e1202 = attenuation;
                    attenuation = (_e1202 * smoothstep(_e1197, _e1199, _e1200));
                }
                let _e1205 = cone[3u];
                let _e1207 = cone[3u];
                let _e1213 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1205 * _e1207)))) / max(0.001f, _e1213));
                let _e1216 = shadowSpread_1;
                if (_e1216 > 1f) {
                    let _e1218 = shadowSpread_1;
                    let _e1219 = angle;
                    shadowSpread_1 = max(1f, (_e1218 * _e1219));
                }
            }
            seen_1 = 1f;
            let _e1223 = settings_1[1u];
            if (_e1223 > 0.5f) {
                let _e1225 = d2_;
                let _e1228 = settings_1[1u];
                param_314 = _e1228;
                let _e1229 = spot_1;
                param_315 = _e1229;
                let _e1230 = source;
                param_316 = _e1230.xyz;
                let _e1232 = toward;
                param_317 = _e1232;
                param_318 = sqrt(_e1225);
                let _e1233 = shadowSpread_1;
                param_319 = _e1233;
                let _e1234 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_314), (&param_315), (&param_316), (&param_317), (&param_318), (&param_319));
                seen_1 = _e1234;
            }
            phi_8856_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1237 = lampMore[3u];
                phi_8856_ = (_e1237 <= 0.5f);
            }
            let _e1240 = phi_8856_;
            if _e1240 {
                local_56 = 1f;
            } else {
                let _e1242 = lampMore[3u];
                let _e1245 = world;
                let _e1246 = smokeBall;
                let _e1250 = smokeBall[3u];
                let _e1251 = toward;
                let _e1254 = source;
                let _e1257 = i_8;
                param_320 = _e1257;
                param_321 = (i32(_e1242) - 1i);
                param_322 = (((_e1245 + _e1246.xyz) + (_e1251 * _e1250)) - _e1254.xyz);
                let _e1258 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_320), (&param_321), (&param_322));
                local_56 = _e1258;
            }
            let _e1259 = local_56;
            let _e1260 = seen_1;
            seen_1 = (_e1260 * _e1259);
            let _e1262 = seen_1;
            let _e1263 = attenuation;
            attenuation = (_e1263 * _e1262);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1265 = isArea;
            if _e1265 {
                let _e1266 = cone;
                let _e1268 = toward;
                if (dot(_e1266.xyz, _e1268) >= 0f) {
                    continue;
                }
                let _e1271 = delta;
                param_323 = _e1271;
                let _e1272 = areaSide_2;
                param_324 = _e1272.xyz;
                let _e1274 = areaRise_2;
                param_325 = _e1274.xyz;
                let _e1276 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_323), (&param_324), (&param_325));
                areaArriving = _e1276;
                let _e1277 = areaArriving;
                solidAngle_1 = length(_e1277);
                let _e1279 = solidAngle_1;
                if (_e1279 <= 0.000000001f) {
                    continue;
                }
                let _e1281 = areaArriving;
                let _e1282 = solidAngle_1;
                toward = (_e1281 / vec3(_e1282));
                let _e1285 = d2_;
                let _e1287 = solidAngle_1;
                let _e1290 = lampMore[2u];
                let _e1292 = attenuation;
                attenuation = (_e1292 * ((max(_e1285, 0.0001f) * _e1287) / _e1290));
                let _e1294 = n_19;
                let _e1295 = toward;
                areaUpright = dot(_e1294, _e1295);
                let _e1297 = litThrough;
                if !(_e1297) {
                    let _e1299 = solidAngle_1;
                    let _e1301 = areaUpright;
                    param_326 = _e1301;
                    param_327 = (_e1299 / 3.1415927f);
                    let _e1302 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_326), (&param_327));
                    areaRisen = _e1302;
                    let _e1303 = shadedBase;
                    param_328 = _e1303;
                    let _e1304 = metallic_5;
                    param_329 = _e1304;
                    let _e1305 = roughness_9;
                    param_330 = _e1305;
                    let _e1307 = settings_1[3u];
                    param_331 = _e1307;
                    let _e1308 = n_19;
                    param_332 = _e1308;
                    let _e1309 = v_12;
                    param_333 = _e1309;
                    let _e1310 = delta;
                    param_334 = _e1310;
                    let _e1311 = areaSide_2;
                    param_335 = _e1311.xyz;
                    let _e1313 = areaRise_2;
                    param_336 = _e1313.xyz;
                    let _e1315 = cone;
                    param_337 = _e1315.xyz;
                    let _e1317 = solidAngle_1;
                    param_338 = _e1317;
                    let _e1318 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337), (&param_338));
                    lampHighlight = _e1318;
                    let _e1319 = toward;
                    let _e1320 = n_19;
                    let _e1321 = areaUpright;
                    areaLeaning = (_e1319 - (_e1320 * _e1321));
                    let _e1324 = areaLeaning;
                    areaTilt = length(_e1324);
                    let _e1326 = areaTilt;
                    if (_e1326 > 0.00001f) {
                        let _e1328 = n_19;
                        let _e1329 = areaRisen;
                        let _e1331 = areaLeaning;
                        let _e1332 = areaRisen;
                        let _e1333 = areaRisen;
                        let _e1338 = areaTilt;
                        toward = ((_e1328 * _e1329) + (_e1331 * (sqrt(max(0f, (1f - (_e1332 * _e1333)))) / _e1338)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1343 = isStrand;
            if _e1343 {
                let _e1344 = shadedBase;
                param_339 = _e1344;
                let _e1345 = roughness_9;
                param_340 = _e1345;
                let _e1347 = settings_1[3u];
                param_341 = _e1347;
                let _e1348 = strand;
                param_342 = _e1348;
                let _e1349 = v_12;
                param_343 = _e1349;
                let _e1350 = toward;
                param_344 = _e1350;
                let _e1351 = seen_1;
                param_345 = _e1351;
                let _e1352 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345));
                reflected = _e1352;
            } else {
                let _e1353 = isSoft;
                if _e1353 {
                    let _e1354 = shadedBase;
                    param_346 = _e1354;
                    let _e1355 = roughness_9;
                    param_347 = _e1355;
                    let _e1357 = settings_1[3u];
                    param_348 = _e1357;
                    let _e1358 = scatter_2;
                    param_349 = _e1358;
                    let _e1359 = n_19;
                    param_350 = _e1359;
                    let _e1360 = smoothNormal_1;
                    param_351 = _e1360;
                    let _e1361 = v_12;
                    param_352 = _e1361;
                    let _e1362 = toward;
                    param_353 = _e1362;
                    let _e1363 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
                    let _e1364 = seen_1;
                    param_354 = _e1364;
                    let _e1365 = scatter_2;
                    param_355 = _e1365;
                    let _e1366 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_354), (&param_355));
                    let _e1367 = seen_1;
                    reflected = (_e1363 * (_e1366 / vec3(max(_e1367, 0.00001f))));
                } else {
                    let _e1372 = shadedBase;
                    param_356 = _e1372;
                    let _e1373 = metallic_5;
                    param_357 = _e1373;
                    let _e1374 = roughness_9;
                    param_358 = _e1374;
                    let _e1376 = settings_1[3u];
                    param_359 = _e1376;
                    let _e1377 = n_19;
                    param_360 = _e1377;
                    let _e1378 = v_12;
                    param_361 = _e1378;
                    let _e1379 = toward;
                    param_362 = _e1379;
                    let _e1380 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362));
                    reflected = _e1380;
                }
            }
            let _e1381 = lampHighlight;
            let _e1382 = reflected;
            reflected = (_e1382 + _e1381);
            let _e1384 = translucent;
            if _e1384 {
                let _e1385 = farBase;
                let _e1386 = n_19;
                let _e1387 = toward;
                let _e1393 = reflected;
                reflected = (_e1393 + (_e1385 * (0.96f * max(-(dot(_e1386, _e1387)), 0f))));
            }
            let _e1395 = reflected;
            let _e1396 = intensity_1;
            let _e1399 = attenuation;
            let _e1402 = direct_1;
            direct_1 = (_e1402 + ((_e1395 * _e1396.xyz) * (_e1399 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1404 = k_3;
            k_3 = (_e1404 + 1i);
        }
    }
    let _e1406 = isStrand;
    if _e1406 {
        let _e1407 = roughness_9;
        local_57 = max(_e1407, 0.8f);
    } else {
        let _e1409 = roughness_9;
        local_57 = _e1409;
    }
    let _e1410 = shadedBase;
    param_363 = _e1410;
    let _e1411 = metallic_5;
    param_364 = _e1411;
    let _e1412 = local_57;
    param_365 = _e1412;
    let _e1413 = ao_3;
    param_366 = _e1413;
    let _e1414 = n_19;
    param_367 = _e1414;
    let _e1415 = v_12;
    param_368 = _e1415;
    let _e1416 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369));
    let _e1417 = param_369;
    reflection_2 = _e1417;
    ambient_1 = _e1416;
    let _e1418 = translucent;
    if _e1418 {
        let _e1419 = n_19;
        let _e1421 = farBase;
        param_370 = _e1421;
        param_371 = 0f;
        param_372 = 1f;
        let _e1422 = ao_3;
        param_373 = _e1422;
        param_374 = -(_e1419);
        let _e1423 = v_12;
        param_375 = _e1423;
        let _e1424 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375), (&param_376));
        let _e1425 = param_376;
        mirrored = _e1425;
        behind_1 = _e1424;
        let _e1426 = behind_1;
        let _e1427 = mirrored;
        let _e1429 = ambient_1;
        ambient_1 = (_e1429 + (_e1426 - _e1427));
    }
    let _e1431 = shadedBase;
    param_377 = _e1431;
    let _e1432 = metallic_5;
    param_378 = _e1432;
    let _e1433 = ao_3;
    param_379 = _e1433;
    let _e1434 = n_19;
    param_380 = _e1434;
    let _e1435 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_377), (&param_378), (&param_379), (&param_380));
    flash_1 = _e1435;
    let _e1436 = debugView_u0028_();
    view_1 = _e1436;
    let _e1437 = view_1;
    if (_e1437 != 0i) {
        let _e1439 = direct_1;
        let _e1440 = flash_1;
        let _e1444 = unnamed.sun[3u];
        let _e1446 = ambient_1;
        let _e1447 = reflection_2;
        let _e1451 = unnamed.sun[3u];
        let _e1453 = reflection_2;
        let _e1456 = unnamed.sun[3u];
        let _e1458 = view_1;
        param_381 = _e1458;
        let _e1459 = base_8;
        param_382 = _e1459.xyz;
        let _e1461 = n_19;
        param_383 = _e1461;
        let _e1462 = roughness_9;
        param_384 = _e1462;
        param_385 = ((_e1439 + _e1440) * _e1444);
        param_386 = ((_e1446 - _e1447) * _e1451);
        param_387 = (_e1453 * _e1456);
        let _e1463 = shadow_3;
        param_388 = _e1463;
        let _e1464 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387), (&param_388));
        return _e1464;
    }
    let _e1465 = flash_1;
    let _e1466 = ambient_1;
    ambient_1 = (_e1466 + _e1465);
    let _e1468 = direct_1;
    let _e1469 = ambient_1;
    let _e1471 = emission;
    param_389 = ((_e1468 + _e1469) + _e1471);
    let _e1473 = applyHaze_u0028_vf3_u003b((&param_389));
    let _e1476 = unnamed.sun[3u];
    radiance = (_e1473 * _e1476);
    let _e1479 = surfaceMode[1u];
    if (_e1479 > 0.5f) {
        let _e1481 = radiance;
        let _e1484 = clamp(_e1481, vec3(0f), vec3(65504f));
        let _e1486 = base_8[3u];
        return vec4<f32>(_e1484.x, _e1484.y, _e1484.z, _e1486);
    }
    let _e1491 = radiance;
    param_390 = _e1491;
    let _e1492 = linearToSrgb_u0028_vf3_u003b((&param_390));
    let _e1494 = base_8[3u];
    return vec4<f32>(_e1492.x, _e1492.y, _e1492.z, _e1494);
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e346 = (*p_15);
    let _e349 = unnamed.impostorTile[0u];
    let _e353 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e346 * _e349) / vec3((6f * _e353))))) + vec3(512i));
    let _e362 = cell_4[0u];
    let _e366 = cell_4[1u];
    let _e371 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e362) * 2654435761u) ^ (bitcast<u32>(_e366) * 2246822519u)) ^ (bitcast<u32>(_e371) * 3266489917u));
    let _e375 = h_8;
    let _e376 = h_8;
    h_8 = ((_e375 ^ (_e376 >> u32(15i))) * 2146121005u);
    let _e381 = h_8;
    let _e382 = h_8;
    h_8 = ((_e381 ^ (_e382 >> u32(14i))) * 2221713035u);
    let _e387 = h_8;
    let _e388 = h_8;
    return (f32(((_e387 ^ (_e388 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_11: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e347 = (*lod);
    let _e352 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e347)))) / _e352.xy);
    let _e356 = (*cell_5);
    let _e357 = (*at_11);
    let _e358 = inset;
    let _e359 = inset;
    let _e366 = unnamed.impostorShape[1u];
    let _e369 = unnamed.impostorShape[2u];
    let _e372 = unnamed.impostorTile[3u];
    return ((_e356 + clamp(_e357, _e358, (vec2(1f) - _e359))) / vec2<f32>(_e366, (_e369 * (1f + _e372))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_23: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_2: f32;
    var wide: f32;
    var tall: f32;
    var size_5: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_12: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_10: vec2<f32>;
    var depth_2: f32;
    var param_391: vec2<f32>;
    var param_392: vec2<f32>;
    var param_393: f32;
    var reach_3: f32;
    var place_1: vec2<f32>;
    var param_394: vec2<f32>;
    var param_395: vec2<f32>;
    var param_396: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_397: vec3<f32>;
    var param_398: vec2<f32>;
    var param_399: vec2<f32>;
    var param_400: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_9579_: bool;
    var phi_9613_: bool;
    var phi_9619_: bool;
    var phi_9637_: bool;
    var phi_9647_: bool;

    let _e382 = (*view_2)[3u];
    if (_e382 <= 0f) {
        return;
    }
    let _e384 = (*view_2);
    d_23 = _e384.xyz;
    let _e387 = d_23[2u];
    let _e389 = d_23[0u];
    right = normalize(vec3<f32>(_e387, 0f, -(_e389)));
    let _e393 = d_23;
    let _e394 = right;
    up_1 = cross(_e393, _e394);
    let _e396 = d_23;
    level_2 = length(_e396.xz);
    let _e401 = unnamed.impostorCenter[3u];
    wide = _e401;
    let _e404 = unnamed.impostorShape[0u];
    tall = _e404;
    let _e405 = wide;
    let _e406 = tall;
    let _e407 = level_2;
    let _e409 = wide;
    let _e411 = d_23[1u];
    size_5 = vec2<f32>(_e405, ((_e406 * _e407) + (_e409 * _e411)));
    let _e415 = wide;
    let _e416 = level_2;
    let _e418 = tall;
    let _e420 = d_23[1u];
    deep = ((_e415 * _e416) + (_e418 * _e420));
    let _e423 = (*toward_1);
    let _e424 = d_23;
    lean = max(dot(_e423, _e424), 0.3f);
    let _e427 = cardPoint_1;
    let _e428 = right;
    let _e430 = cardPoint_1;
    let _e431 = up_1;
    at_12 = vec2<f32>(dot(_e427, _e428), dot(_e430, _e431));
    let _e434 = (*toward_1);
    let _e435 = right;
    let _e437 = (*toward_1);
    let _e438 = up_1;
    along_1 = vec2<f32>(dot(_e434, _e435), dot(_e437, _e438));
    let _e441 = at_12;
    let _e443 = size_5;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e441) / _e443));
    let _e446 = uv_10;
    param_391 = _e446;
    let _e447 = (*cell_6);
    param_392 = _e447;
    let _e448 = (*lod_1);
    param_393 = _e448;
    let _e449 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_391), (&param_392), (&param_393));
    let _e450 = (*lod_1);
    let _e451 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e449, _e450);
    depth_2 = ((_e451.z * 2f) - 1f);
    let _e455 = depth_2;
    let _e456 = deep;
    let _e458 = cardPoint_1;
    let _e459 = d_23;
    let _e462 = lean;
    reach_3 = (((_e455 * _e456) - dot(_e458, _e459)) / _e462);
    let _e464 = at_12;
    let _e465 = along_1;
    let _e466 = reach_3;
    let _e470 = size_5;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e464 + (_e465 * _e466))) / _e470));
    let _e473 = uv_10;
    let _e475 = any((_e473 < vec2<f32>(0f, 0f)));
    phi_9579_ = _e475;
    if !(_e475) {
        let _e477 = uv_10;
        phi_9579_ = any((_e477 > vec2<f32>(1f, 1f)));
    }
    let _e481 = phi_9579_;
    if _e481 {
        return;
    }
    let _e482 = uv_10;
    place_1 = _e482;
    let _e483 = uv_10;
    param_394 = _e483;
    let _e484 = (*cell_6);
    param_395 = _e484;
    let _e485 = (*lod_1);
    param_396 = _e485;
    let _e486 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_394), (&param_395), (&param_396));
    uv_10 = _e486;
    let _e487 = uv_10;
    let _e488 = (*lod_1);
    let _e489 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e487, _e488);
    base_9 = _e489;
    order = 0f;
    let _e491 = cardAutumn_1[3u];
    let _e492 = (_e491 < 1f);
    phi_9613_ = _e492;
    if !(_e492) {
        let _e495 = viewColumns_1[3u];
        phi_9613_ = (_e495 > 0f);
    }
    let _e498 = phi_9613_;
    phi_9619_ = _e498;
    if _e498 {
        let _e500 = base_9[3u];
        phi_9619_ = (_e500 > 0f);
    }
    let _e503 = phi_9619_;
    if _e503 {
        let _e504 = cardPoint_1;
        let _e505 = (*toward_1);
        let _e506 = reach_3;
        param_397 = (_e504 + (_e505 * _e506));
        let _e509 = impostorOrder_u0028_vf3_u003b((&param_397));
        order = _e509;
    }
    let _e511 = cardAutumn_1[3u];
    let _e512 = (_e511 < 1f);
    phi_9637_ = _e512;
    if _e512 {
        let _e514 = base_9[3u];
        phi_9637_ = (_e514 > 0f);
    }
    let _e517 = phi_9637_;
    phi_9647_ = _e517;
    if _e517 {
        let _e518 = order;
        let _e522 = cardAutumn_1[3u];
        phi_9647_ = (((_e518 * 0.998f) + 0.001f) >= _e522);
    }
    let _e525 = phi_9647_;
    if _e525 {
        let _e526 = (*cell_6);
        let _e529 = unnamed.impostorShape[2u];
        let _e532 = place_1;
        param_398 = _e532;
        param_399 = (_e526 + vec2<f32>(0f, _e529));
        let _e533 = (*lod_1);
        param_400 = _e533;
        let _e534 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_398), (&param_399), (&param_400));
        uv_10 = _e534;
        let _e535 = uv_10;
        let _e536 = (*lod_1);
        let _e537 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e535, _e536);
        base_9 = _e537;
    }
    let _e539 = (*view_2)[3u];
    let _e541 = base_9[3u];
    weight_1 = (_e539 * _e541);
    let _e543 = weight_1;
    if (_e543 <= 0f) {
        return;
    }
    let _e545 = weight_1;
    let _e547 = (*sum).alpha;
    (*sum).alpha = (_e547 + _e545);
    let _e550 = weight_1;
    let _e551 = reach_3;
    let _e554 = (*sum).reach;
    (*sum).reach = (_e554 + (_e550 * _e551));
    let _e557 = uv_10;
    let _e558 = (*lod_1);
    let _e559 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e557, _e558);
    shape_1 = _e559;
    let _e560 = shape_1;
    tilt = ((_e560.xy * 2f) - vec2(1f));
    let _e565 = uv_10;
    let _e566 = (*lod_1);
    let _e569 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e565, max((_e566 - 1f), 0f));
    rough = _e569;
    let _e571 = viewColumns_1[3u];
    let _e573 = viewRows_1[3u];
    if ((_e571 + _e573) > 0f) {
        let _e577 = viewColumns_1[3u];
        let _e579 = order;
        turned = clamp(((_e577 * 1.6f) - (0.6f * (1f - _e579))), 0f, 1f);
        let _e585 = viewRows_1[3u];
        let _e588 = cardAutumn_1;
        let _e590 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e585)), _e588.xyz, vec3(_e590));
        let _e593 = leaf;
        let _e595 = rough[3u];
        let _e598 = base_9;
        let _e600 = (_e598.xyz * mix(vec3<f32>(1f, 1f, 1f), _e593, vec3(_e595)));
        base_9[0u] = _e600.x;
        base_9[1u] = _e600.y;
        base_9[2u] = _e600.z;
    }
    let _e607 = weight_1;
    let _e608 = base_9;
    let _e612 = (*sum).color;
    (*sum).color = (_e612 + (_e608.xyz * _e607));
    let _e615 = weight_1;
    let _e616 = right;
    let _e618 = tilt[0u];
    let _e620 = up_1;
    let _e622 = tilt[1u];
    let _e625 = d_23;
    let _e626 = tilt;
    let _e627 = tilt;
    let _e636 = (*sum).normal;
    (*sum).normal = (_e636 + ((((_e616 * _e618) + (_e620 * _e622)) + (_e625 * sqrt(max(0f, (1f - dot(_e626, _e627)))))) * _e615));
    let _e639 = weight_1;
    let _e640 = rough;
    let _e641 = _e640.xyz;
    let _e643 = shape_1[3u];
    let _e650 = (*sum).material;
    (*sum).material = (_e650 + (vec4<f32>(_e641.x, _e641.y, _e641.z, _e643) * _e639));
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
    var param_401: vec4<f32>;
    var param_402: vec2<f32>;
    var param_403: vec3<f32>;
    var param_404: f32;
    var param_405: ImpostorPoint;
    var param_406: vec4<f32>;
    var param_407: vec2<f32>;
    var param_408: vec3<f32>;
    var param_409: f32;
    var param_410: ImpostorPoint;
    var param_411: vec4<f32>;
    var param_412: vec2<f32>;
    var param_413: vec3<f32>;
    var param_414: f32;
    var param_415: ImpostorPoint;
    var share_3: f32;
    var local_58: f32;

    let _e373 = unnamed.impostorTile;
    let _e378 = unnamed.impostorCenter[3u];
    let _e381 = unnamed.impostorShape[0u];
    texels = ((_e373.xy * 0.5f) / vec2<f32>(_e378, _e381));
    let _e384 = cardPoint_1;
    let _e385 = dpdx(_e384);
    dx_2 = _e385;
    let _e386 = cardPoint_1;
    let _e387 = dpdy(_e386);
    dy_1 = _e387;
    let _e388 = dx_2;
    let _e389 = dx_2;
    let _e391 = dy_1;
    let _e392 = dy_1;
    let _e399 = texels[0u];
    let _e401 = texels[1u];
    let _e408 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e388, _e389), dot(_e391, _e392)), 0.000000000001f))) + log2(max(_e399, _e401))) - 0.5f), 0f, _e408);
    let _e410 = cardEye_1;
    let _e412 = cardPoint_1;
    ray_2 = (_e410.xyz - _e412);
    let _e414 = ray_2;
    range_4 = length(_e414);
    let _e416 = ray_2;
    let _e417 = range_4;
    toward_2 = (_e416 / vec3(_e417));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e421 = viewColumns_1[0u];
    let _e423 = viewRows_1[0u];
    let _e425 = view0_1;
    param_401 = _e425;
    param_402 = vec2<f32>(_e421, _e423);
    let _e426 = toward_2;
    param_403 = _e426;
    let _e427 = lod_2;
    param_404 = _e427;
    let _e428 = sum_1;
    param_405 = _e428;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_401), (&param_402), (&param_403), (&param_404), (&param_405));
    let _e429 = param_405;
    sum_1 = _e429;
    let _e431 = sum_1.alpha;
    let _e433 = view1_1[3u];
    let _e436 = view2_1[3u];
    if (((_e431 + _e433) + _e436) >= 0.49f) {
        let _e440 = viewColumns_1[1u];
        let _e442 = viewRows_1[1u];
        let _e444 = view1_1;
        param_406 = _e444;
        param_407 = vec2<f32>(_e440, _e442);
        let _e445 = toward_2;
        param_408 = _e445;
        let _e446 = lod_2;
        param_409 = _e446;
        let _e447 = sum_1;
        param_410 = _e447;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_406), (&param_407), (&param_408), (&param_409), (&param_410));
        let _e448 = param_410;
        sum_1 = _e448;
    }
    let _e450 = sum_1.alpha;
    let _e452 = view2_1[3u];
    if ((_e450 + _e452) >= 0.49f) {
        let _e456 = viewColumns_1[2u];
        let _e458 = viewRows_1[2u];
        let _e460 = view2_1;
        param_411 = _e460;
        param_412 = vec2<f32>(_e456, _e458);
        let _e461 = toward_2;
        param_413 = _e461;
        let _e462 = lod_2;
        param_414 = _e462;
        let _e463 = sum_1;
        param_415 = _e463;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_411), (&param_412), (&param_413), (&param_414), (&param_415));
        let _e464 = param_415;
        sum_1 = _e464;
    }
    let _e466 = sum_1.alpha;
    share_3 = (1f / max(_e466, 0.001f));
    let _e470 = sum_1.color;
    let _e471 = share_3;
    (*color) = (_e470 * _e471);
    let _e474 = sum_1.normal;
    (*normal_1) = _e474;
    let _e476 = sum_1.material;
    let _e477 = share_3;
    (*material) = (_e476 * _e477);
    let _e479 = cardPoint_1;
    let _e480 = toward_2;
    let _e482 = sum_1.reach;
    let _e483 = share_3;
    (*point) = (_e479 + (_e480 * (_e482 * _e483)));
    let _e488 = sum_1.reach;
    let _e489 = share_3;
    let _e491 = range_4;
    cardLift = min(((_e488 * _e489) / _e491), 0.95f);
    let _e495 = cardEye_1[3u];
    if (_e495 > 8f) {
        let _e498 = gl_FragCoord_1[2u];
        local_58 = _e498;
    } else {
        let _e500 = cardEye_1[3u];
        let _e502 = gl_FragCoord_1[2u];
        let _e504 = cardEye_1[3u];
        let _e506 = cardLift;
        local_58 = clamp((_e500 + ((_e502 - _e504) / (1f - _e506))), 0f, 1f);
    }
    let _e511 = local_58;
    gl_FragDepth = _e511;
    let _e512 = gl_FragDepth;
    gl_FragDepth = min((_e512 * 1.000001f), 1f);
    let _e516 = sum_1.alpha;
    return _e516;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_59: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: vec4<f32>;
    var param_419: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e353 = gl_FragCoord_1;
    let _e356 = unnamed.pixelToNdc;
    let _e360 = unnamed.pixelToNdc;
    let _e362 = ((_e353.xy * _e356.xy) + _e360.zw);
    let _e365 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e362.x, _e362.y, 1f, _e365);
    let _e370 = unnamed.drawMaterial;
    surfaceMode = _e370;
    let _e372 = unnamed.drawFactors;
    metalRoughOcclusion = _e372;
    let _e374 = unnamed.drawRegion;
    mapRegion = _e374;
    let _e375 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_416), (&param_417), (&param_418), (&param_419));
    let _e376 = param_416;
    albedo[0u] = _e376.x;
    albedo[1u] = _e376.y;
    albedo[2u] = _e376.z;
    let _e383 = param_417;
    facing_3 = _e383;
    let _e384 = param_418;
    bakedMaterial = _e384;
    let _e385 = param_419;
    local_59 = _e385;
    if (_e375 < 0.49f) {
        discard;
    }
    let _e387 = albedo;
    let _e389 = instanceTint_1;
    let _e390 = (_e387.xyz * _e389);
    albedo = vec4<f32>(_e390.x, _e390.y, _e390.z, 1f);
    let _e395 = turn0_1;
    let _e396 = _e395.xyz;
    let _e397 = turn1_1;
    let _e398 = _e397.xyz;
    let _e399 = turn2_1;
    let _e400 = _e399.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e396.x, _e396.y, _e396.z), vec3<f32>(_e398.x, _e398.y, _e398.z), vec3<f32>(_e400.x, _e400.y, _e400.z));
    let _e415 = turn0_1[3u];
    let _e417 = turn1_1[3u];
    let _e419 = turn2_1[3u];
    let _e421 = turn;
    let _e423 = unnamed.impostorCenter;
    let _e425 = local_59;
    let _e429 = swayed_1;
    world = ((vec3<f32>(_e415, _e417, _e419) + (_e421 * (_e423.xyz + _e425))) + _e429);
    let _e432 = turn[0];
    let _e434 = turn[0];
    let _e437 = turn[1];
    let _e439 = turn[1];
    let _e442 = turn[2];
    let _e444 = turn[2];
    lengths = vec3<f32>(dot(_e432, _e434), dot(_e437, _e439), dot(_e442, _e444));
    let _e447 = turn;
    let _e448 = facing_3;
    let _e449 = lengths;
    param_420 = (_e447 * (_e448 / max(_e449, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_421 = vec3<f32>(0f, 1f, 0f);
    let _e453 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_420), (&param_421));
    surfaceNormal = _e453;
    let _e454 = physicalColor_u0028_();
    pixel = _e454;
    let _e455 = debugView_u0028_();
    if (_e455 == 0i) {
        let _e457 = softEdge_u0028_();
        let _e459 = pixel[3u];
        pixel[3u] = (_e459 * _e457);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_20: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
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
    var local_60: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_4: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_11: vec2<f32>;
    var center_3: vec2<f32>;
    var d_24: f32;
    var offset_14: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_16: vec3<f32>;
    var gap_4: f32;
    var phi_1719_: bool;
    var phi_1727_: bool;
    var phi_1773_: bool;
    var phi_1905_: bool;
    var phi_1912_: bool;

    let _e376 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e376;
    let _e377 = reach_4;
    let _e379 = (NO_CONTACT_SHADOWS || (_e377 <= 0f));
    phi_1719_ = _e379;
    if !(_e379) {
        let _e383 = unnamed.drawLayers[1u];
        phi_1719_ = (_e383 > 0.5f);
    }
    let _e386 = phi_1719_;
    phi_1727_ = _e386;
    if !(_e386) {
        let _e388 = (*n_20);
        let _e389 = (*l_8);
        phi_1727_ = (dot(_e388, _e389) <= 0f);
    }
    let _e393 = phi_1727_;
    if _e393 {
        return 1f;
    }
    let _e394 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e394));
    let _e398 = unnamed_1.cameraViewProjection;
    let _e399 = (*p_16);
    origin_3 = (_e398 * vec4<f32>(_e399.x, _e399.y, _e399.z, 1f));
    let _e406 = unnamed_1.cameraViewProjection;
    let _e407 = (*l_8);
    let _e408 = reach_4;
    let _e409 = (_e407 * _e408);
    delta_1 = (_e406 * vec4<f32>(_e409.x, _e409.y, _e409.z, 0f));
    let _e415 = origin_3;
    let _e416 = delta_1;
    end = (_e415 + _e416);
    let _e419 = origin_3[3u];
    let _e420 = (_e419 <= 0f);
    phi_1773_ = _e420;
    if !(_e420) {
        let _e423 = end[3u];
        phi_1773_ = (_e423 <= 0f);
    }
    let _e426 = phi_1773_;
    if _e426 {
        return 1f;
    }
    let _e427 = origin_3;
    let _e430 = origin_3[3u];
    screen = (_e427.xy / vec2(_e430));
    let _e433 = end;
    let _e436 = end[3u];
    let _e439 = screen;
    let _e441 = size_6;
    pixels = length((((_e433.xy / vec2(_e436)) - _e439) * (_e441 * 0.5f)));
    let _e445 = pixels;
    if (_e445 <= 1f) {
        return 1f;
    }
    let _e447 = pixels;
    weight_2 = smoothstep(1f, 4f, _e447);
    let _e449 = (*dpdx_5);
    let _e450 = (*dpdy_5);
    plane_12 = cross(_e449, _e450);
    let _e452 = plane_12;
    let _e453 = plane_12;
    area = dot(_e452, _e453);
    let _e455 = area;
    if (_e455 > 0.00000000000000000001f) {
        let _e457 = plane_12;
        let _e458 = area;
        local_60 = (_e457 * inverseSqrt(_e458));
    } else {
        let _e461 = (*n_20);
        local_60 = _e461;
    }
    let _e462 = local_60;
    plane_12 = _e462;
    let _e463 = plane_12;
    let _e464 = (*l_8);
    if (dot(_e463, _e464) < 0f) {
        let _e467 = plane_12;
        plane_12 = -(_e467);
    }
    let _e469 = reach_4;
    let _e471 = (*dpdx_5);
    let _e473 = (*dpdy_5);
    clearance = max((0.01f * _e469), (0.1f * min(length(_e471), length(_e473))));
    let _e478 = origin_3;
    let _e480 = unnamed_1.cameraViewProjection;
    let _e481 = plane_12;
    let _e482 = reach_4;
    let _e484 = (_e481 * (0.02f * _e482));
    start_2 = (_e478 + (_e480 * vec4<f32>(_e484.x, _e484.y, _e484.z, 0f)));
    k_4 = 1i;
    loop {
        let _e491 = k_4;
        if (_e491 <= 8i) {
            let _e493 = k_4;
            t_3 = (f32(_e493) / 8f);
            let _e496 = start_2;
            let _e497 = delta_1;
            let _e498 = t_3;
            clip_4 = (_e496 + (_e497 * _e498));
            let _e502 = clip_4[3u];
            if (_e502 <= 0f) {
                break;
            }
            let _e504 = clip_4;
            let _e507 = clip_4[3u];
            ndc_6 = (_e504.xyz / vec3(_e507));
            let _e510 = ndc_6;
            let _e514 = any((abs(_e510.xy) > vec2<f32>(1f, 1f)));
            phi_1905_ = _e514;
            if !(_e514) {
                let _e517 = ndc_6[2u];
                phi_1905_ = (_e517 < 0f);
            }
            let _e520 = phi_1905_;
            phi_1912_ = _e520;
            if !(_e520) {
                let _e523 = ndc_6[2u];
                phi_1912_ = (_e523 > 1f);
            }
            let _e526 = phi_1912_;
            if _e526 {
                break;
            }
            let _e527 = ndc_6;
            let _e532 = size_6;
            let _e534 = size_6;
            let _e541 = size_6;
            uv_11 = ((floor(clamp((((_e527.xy * 0.5f) + vec2(0.5f)) * _e532), vec2<f32>(0f, 0f), (_e534 - vec2(1f)))) + vec2(0.5f)) / _e541);
            let _e543 = uv_11;
            center_3 = ((_e543 * 2f) - vec2(1f));
            let _e548 = uv_11[1u];
            uv_11[1u] = (1f - _e548);
            let _e551 = uv_11;
            let _e552 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e551, 0f);
            d_24 = _e552.x;
            let _e554 = d_24;
            let _e556 = ndc_6[2u];
            if (_e554 <= _e556) {
                continue;
            }
            let _e558 = uv_11;
            let _e559 = size_6;
            let _e561 = gl_FragCoord_1;
            offset_14 = ((_e558 * _e559) - _e561.xy);
            let _e565 = gl_FragCoord_1[2u];
            let _e566 = (*depthSlope_2);
            let _e567 = offset_14;
            expected = (_e565 + dot(_e566, _e567));
            let _e570 = d_24;
            let _e571 = expected;
            let _e575 = gl_FragCoord_1[2u];
            let _e579 = offset_14[0u];
            let _e583 = offset_14[1u];
            if (abs((_e570 - _e571)) <= ((0.0000001f + (0.000002f * _e575)) * ((1f + abs(_e579)) + abs(_e583)))) {
                continue;
            }
            let _e589 = unnamed_1.cameraInverse;
            let _e590 = center_3;
            let _e591 = d_24;
            hit_2 = (_e589 * vec4<f32>(_e590.x, _e590.y, _e591, 1f));
            let _e597 = hit_2[3u];
            let _e598 = hit_2;
            let _e601 = (_e598.xyz / vec3(_e597));
            hit_2[0u] = _e601.x;
            hit_2[1u] = _e601.y;
            hit_2[2u] = _e601.z;
            let _e608 = hit_2;
            let _e610 = (*p_16);
            let _e612 = plane_12;
            let _e614 = clearance;
            if (dot((_e608.xyz - _e610), _e612) <= _e614) {
                continue;
            }
            let _e616 = (*p_16);
            let _e617 = plane_12;
            let _e619 = (*l_8);
            let _e620 = t_3;
            let _e623 = reach_4;
            q_16 = (_e616 + (((_e617 * 0.02f) + (_e619 * _e620)) * _e623));
            let _e627 = unnamed.camera;
            let _e629 = q_16;
            let _e632 = unnamed.camera;
            let _e634 = hit_2;
            gap_4 = (distance(_e627.xyz, _e629) - distance(_e632.xyz, _e634.xyz));
            let _e638 = gap_4;
            let _e639 = reach_4;
            let _e642 = gap_4;
            let _e643 = reach_4;
            if ((_e638 > (0.01f * _e639)) && (_e642 < _e643)) {
                let _e646 = k_4;
                let _e650 = weight_2;
                return mix(1f, (f32((_e646 - 1i)) / 8f), _e650);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e652 = k_4;
            k_4 = (_e652 + 1i);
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
