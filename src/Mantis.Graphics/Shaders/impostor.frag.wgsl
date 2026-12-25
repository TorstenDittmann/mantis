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

    let _e365 = screenPosition[3u];
    reach = _e365;
    let _e366 = reach;
    if (_e366 <= 0f) {
        return 1f;
    }
    let _e368 = screenPosition;
    let _e371 = screenPosition[2u];
    ndc = (_e368.xy / vec2(_e371));
    let _e374 = ndc;
    uv = ((_e374 * 0.5f) + vec2(0.5f));
    let _e379 = uv[1u];
    uv[1u] = (1f - _e379);
    let _e382 = uv;
    let _e383 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e382, 0f);
    d = _e383.x;
    let _e385 = d;
    if (_e385 <= 0f) {
        return 1f;
    }
    let _e388 = unnamed_1.cameraInverse;
    let _e389 = ndc;
    let _e390 = d;
    hit = (_e388 * vec4<f32>(_e389.x, _e389.y, _e390, 1f));
    let _e396 = hit[3u];
    let _e397 = hit;
    let _e400 = (_e397.xyz / vec3(_e396));
    hit[0u] = _e400.x;
    hit[1u] = _e400.y;
    hit[2u] = _e400.z;
    let _e407 = hit;
    let _e409 = world;
    behind = (_e407.xyz - _e409);
    let _e411 = behind;
    let _e412 = world;
    let _e414 = unnamed.camera;
    if (dot(_e411, (_e412 - _e414.xyz)) > 0f) {
        let _e419 = behind;
        local = length(_e419);
    } else {
        local = 0f;
    }
    let _e421 = local;
    gap = _e421;
    let _e422 = reach;
    let _e423 = gap;
    return smoothstep(0f, _e422, _e423);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e357 = surfaceMode[3u];
    return i32(_e357);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e357 = (*c);
    (*c) = clamp(_e357, vec3(0f), vec3(1f));
    let _e361 = (*c);
    let _e366 = (*c);
    let _e368 = (*c);
    return select(((pow(_e361, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e366 * 12.92f), (_e368 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e357 = (*c_1);
    let _e363 = (*c_1);
    let _e366 = (*c_1);
    return select(pow(((_e357 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e363 / vec3(12.92f)), (_e366 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e359 = unnamed_1.hazeColors[1i];
    let _e361 = (*light);
    let _e364 = (*light);
    return (_e359.xyz * ((0.42f * pow(_e361, 38f)) + (0.29f * pow(_e364, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e360 = unnamed.sun;
    let _e363 = unnamed.sun;
    if (dot(_e360.xyz, _e363.xyz) > 0.00000000000000000001f) {
        let _e367 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e367, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e371 = local_1;
    away = _e371;
    let _e373 = unnamed.fog;
    let _e377 = unnamed_1.hazeColors[0i];
    let _e379 = away;
    return mix(_e373.xyz, _e377.xyz, vec3(_e379));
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

    let _e367 = unnamed.fog[3u];
    if (_e367 <= 0f) {
        let _e369 = (*c_2);
        return _e369;
    }
    let _e370 = world;
    let _e372 = unnamed.camera;
    path = (_e370 - _e372.xyz);
    let _e375 = path;
    dist = length(_e375);
    let _e377 = path;
    let _e378 = dist;
    let _e383 = unnamed.sun;
    light_2 = max(0f, dot((_e377 / vec3(max(_e378, 0.001f))), _e383.xyz));
    let _e389 = unnamed.fog[3u];
    let _e391 = dist;
    let _e396 = world[1u];
    air = (1f - exp(((-(_e389) * max(0f, (_e391 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e396 * 0.05f)), 0f, 1f))))));
    let _e405 = light_2;
    param = _e405;
    let _e406 = hazeColor_u0028_f1_u003b((&param));
    let _e407 = light_2;
    param_1 = _e407;
    let _e408 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e406 + _e408);
    let _e410 = (*c_2);
    let _e411 = airColor;
    param_2 = _e411;
    let _e412 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e413 = air;
    return mix(_e410, _e412, vec3(_e413));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e360 = unnamed_1.bakedLight[0i];
    let _e363 = (*x);
    let _e364 = (*y);
    let _e367 = textureLoad(environmentMapTexture, (vec2<i32>(_e360.xy) + vec2<i32>(_e363, _e364)), 0i);
    return _e367;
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
    var phi_5104_: bool;
    var phi_5111_: bool;

    let _e379 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e379.xyz);
    phi_5104_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e386 = unnamed_1.bakedLight[0i][2u];
        phi_5104_ = (_e386 < 0.5f);
    }
    let _e389 = phi_5104_;
    phi_5111_ = _e389;
    if !(_e389) {
        let _e392 = count[0u];
        phi_5111_ = (_e392 < 1i);
    }
    let _e395 = phi_5111_;
    if _e395 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e396 = world;
    let _e399 = unnamed_1.bakedLight[1i];
    let _e404 = unnamed_1.bakedLight[2i];
    cell = ((_e396 - _e399.xyz) / _e404.xyz);
    let _e407 = count;
    last = vec3<f32>((_e407 - vec3(1i)));
    let _e411 = cell;
    let _e413 = cell;
    let _e414 = last;
    beyond = max(-(_e411), (_e413 - _e414));
    let _e418 = beyond[0u];
    let _e420 = beyond[1u];
    let _e422 = beyond[2u];
    if (max(_e418, max(_e420, _e422)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e426 = cell;
    let _e430 = last;
    at = vec3<i32>(clamp(floor((_e426 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e430));
    let _e436 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e436) / 8i);
    let _e440 = at[2u];
    let _e442 = count[1u];
    let _e445 = at[1u];
    let _e448 = count[0u];
    let _e451 = at[0u];
    index = ((((_e440 * _e442) + _e445) * _e448) + _e451);
    let _e453 = index;
    let _e454 = columns;
    x_1 = ((_e453 - (i32(floor((f32(_e453) / f32(_e454)))) * _e454)) * 8i);
    let _e466 = unnamed_1.bakedLight[1i][3u];
    let _e468 = index;
    let _e469 = columns;
    y_1 = (i32(_e466) + ((_e468 / _e469) * 9i));
    let _e473 = x_1;
    param_3 = (_e473 + 3i);
    let _e475 = y_1;
    param_4 = _e475;
    let _e476 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e476.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e479 = (*n);
    across = vec4<f32>(1f, _e479.x, _e479.y, _e479.z);
    let _e484 = x_1;
    param_5 = _e484;
    let _e485 = y_1;
    param_6 = _e485;
    let _e486 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e487 = across;
    let _e489 = x_1;
    param_7 = (_e489 + 1i);
    let _e491 = y_1;
    param_8 = _e491;
    let _e492 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e493 = across;
    let _e495 = x_1;
    param_9 = (_e495 + 2i);
    let _e497 = y_1;
    param_10 = _e497;
    let _e498 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e499 = across;
    light_3 = vec3<f32>(dot(_e486, _e487), dot(_e492, _e493), dot(_e498, _e499));
    let _e502 = light_3;
    let _e506 = unnamed_1.skyLight[1i];
    let _e511 = unnamed.sun[3u];
    param_11 = ((max(_e502, vec3<f32>(0f, 0f, 0f)) * _e506.xyz) * _e511);
    let _e513 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e513;
}

fn debugDraw_u0028_() -> i32 {
    let _e357 = surfaceMode[2u];
    return i32(_e357);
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
    let _e371 = (*view);
    if (_e371 == 1i) {
        let _e373 = (*base);
        param_12 = _e373;
        let _e374 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e374;
    } else {
        let _e375 = (*view);
        if (_e375 == 2i) {
            let _e377 = (*n_1);
            c_3 = clamp(((_e377 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e384 = (*view);
            if (_e384 == 3i) {
                let _e386 = (*roughness);
                c_3 = vec3(_e386);
            } else {
                let _e388 = (*view);
                if (_e388 == 4i) {
                    let _e390 = world;
                    let _e392 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e390, _e392.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e401 = (*view);
                    if (_e401 == 5i) {
                        let _e403 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e403 + 1i)) * 10368889u) & 16777215u);
                        let _e408 = id;
                        let _e412 = id;
                        let _e417 = id;
                        c_3 = (vec3<f32>(f32((_e408 >> u32(16i))), f32(((_e412 >> u32(8i)) & 255u)), f32((_e417 & 255u))) / vec3(255f));
                    } else {
                        let _e423 = (*view);
                        if (_e423 == 6i) {
                            let _e425 = (*direct);
                            param_13 = _e425;
                            let _e426 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e426;
                        } else {
                            let _e427 = (*view);
                            if (_e427 == 7i) {
                                let _e429 = (*indirect);
                                param_14 = _e429;
                                let _e430 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e430;
                            } else {
                                let _e431 = (*view);
                                if (_e431 == 8i) {
                                    let _e433 = (*reflection);
                                    param_15 = _e433;
                                    let _e434 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e434;
                                } else {
                                    let _e435 = (*view);
                                    if (_e435 == 9i) {
                                        let _e437 = (*shadow);
                                        c_3 = vec3(_e437);
                                    } else {
                                        let _e439 = (*view);
                                        if (_e439 == 12i) {
                                            let _e441 = (*n_1);
                                            param_16 = _e441;
                                            let _e442 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e442;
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
    let _e443 = c_3;
    return vec4<f32>(_e443.x, _e443.y, _e443.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e362 = unnamed_1.rainMap[2i][1u];
    side = i32(_e362);
    let _e364 = side;
    let _e366 = (*at_1);
    (*at_1) = (_e366 & vec2((_e364 - 1i)));
    let _e369 = (*layer);
    let _e370 = side;
    let _e376 = (*at_1)[0u];
    let _e381 = (*at_1)[1u];
    let _e383 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e369 * (_e370 >> u32(2i)))) + (_e376 >> u32(2i))), _e381), 0i);
    let _e385 = (*at_1)[0u];
    let _e386 = (_e385 & 3i);
    return select(select(select(_e383[0i], _e383[1i], (1i == _e386)), _e383[2i], (2i == _e386)), _e383[3i], (3i == _e386));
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
    var phi_3307_: bool;

    let _e377 = (*layer_1);
    if (_e377 == 0i) {
        let _e382 = unnamed_1.rainMap[2i][2u];
        local_2 = _e382;
    } else {
        let _e386 = unnamed_1.rainMap[2i][3u];
        local_2 = _e386;
    }
    let _e387 = local_2;
    if (_e387 < 0.5f) {
        return 0f;
    }
    let _e389 = (*layer_1);
    let _e392 = unnamed_1.rainMap[_e389];
    window = _e392;
    let _e393 = (*p);
    let _e395 = window;
    let _e398 = (*p)[1u];
    let _e404 = unnamed_1.rainMap[2i][0u];
    let _e407 = (*n_2);
    at_2 = ((((_e393.xz + (_e395.zw * _e398)) / vec2(_e404)) + (_e407.xz * 1.5f)) - vec2(0.5f));
    let _e414 = (*p)[1u];
    let _e418 = unnamed_1.rainMap[2i][0u];
    let _e421 = (*n_2)[1u];
    height = (_e414 + ((1.5f * _e418) * _e421));
    let _e424 = at_2;
    first = floor(_e424);
    let _e426 = first;
    let _e427 = window;
    inside = (_e426 - _e427.xy);
    let _e430 = inside;
    let _e432 = any((_e430 < vec2<f32>(0f, 0f)));
    phi_3307_ = _e432;
    if !(_e432) {
        let _e434 = inside;
        let _e438 = unnamed_1.rainMap[2i][1u];
        phi_3307_ = any((_e434 >= vec2((_e438 - 1f))));
    }
    let _e444 = phi_3307_;
    if _e444 {
        return 0f;
    }
    let _e445 = first;
    texel = vec2<i32>(_e445);
    let _e447 = at_2;
    let _e448 = first;
    f = (_e447 - _e448);
    let _e450 = texel;
    param_17 = _e450;
    let _e451 = (*layer_1);
    param_18 = _e451;
    let _e452 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e453 = texel;
    param_19 = (_e453 + vec2<i32>(1i, 0i));
    let _e455 = (*layer_1);
    param_20 = _e455;
    let _e456 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e457 = texel;
    param_21 = (_e457 + vec2<i32>(0i, 1i));
    let _e459 = (*layer_1);
    param_22 = _e459;
    let _e460 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e461 = texel;
    param_23 = (_e461 + vec2<i32>(1i, 1i));
    let _e463 = (*layer_1);
    param_24 = _e463;
    let _e464 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e452, _e456, _e460, _e464);
    let _e466 = above;
    let _e467 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e466 > vec4(_e467)));
    let _e472 = covered[0u];
    let _e474 = covered[1u];
    let _e476 = f[0u];
    let _e479 = covered[2u];
    let _e481 = covered[3u];
    let _e483 = f[0u];
    let _e486 = f[1u];
    return mix(mix(_e472, _e474, _e476), mix(_e479, _e481, _e483), _e486);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e360 = (*v);
    let _e361 = (*v);
    length2_ = dot(_e360, _e361);
    let _e363 = length2_;
    if (_e363 > 0.00000000000000000001f) {
        let _e365 = (*v);
        let _e366 = length2_;
        local_3 = (_e365 * inverseSqrt(_e366));
    } else {
        let _e369 = (*fallback);
        local_3 = _e369;
    }
    let _e370 = local_3;
    return _e370;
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

    let _e370 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e370);
    let _e374 = unnamed_1.weatherData[2i];
    let _e379 = unnamed_1.weatherData[3i][3u];
    slant = (_e374.xy / vec2(max(_e379, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e383 = i;
        if (_e383 < 8i) {
            let _e385 = i;
            let _e386 = count_1;
            if (_e385 >= _e386) {
                break;
            }
            let _e388 = i;
            let _e393 = unnamed_1.weatherData[(4i + (2i * _e388))];
            lo = _e393.xyz;
            let _e395 = i;
            let _e400 = unnamed_1.weatherData[(5i + (2i * _e395))];
            hi = _e400.xyz;
            let _e403 = lo[1u];
            let _e405 = (*p_1)[1u];
            h = (_e403 - _e405);
            let _e407 = h;
            if (_e407 < 0f) {
                continue;
            }
            let _e409 = (*p_1);
            let _e411 = slant;
            let _e412 = h;
            q = (_e409.xz - (_e411 * _e412));
            let _e416 = q[0u];
            let _e418 = lo[0u];
            let _e421 = hi[0u];
            let _e423 = q[0u];
            let _e427 = q[1u];
            let _e429 = lo[2u];
            let _e432 = hi[2u];
            let _e434 = q[1u];
            inside_1 = min(min((_e416 - _e418), (_e421 - _e423)), min((_e427 - _e429), (_e432 - _e434)));
            let _e438 = h;
            edge = (0.08f + (0.03f * _e438));
            let _e441 = cover;
            let _e442 = edge;
            let _e444 = edge;
            let _e445 = inside_1;
            cover = max(_e441, smoothstep(-(_e442), _e444, _e445));
            continue;
        } else {
            break;
        }
        continuing {
            let _e448 = i;
            i = (_e448 + 1i);
        }
    }
    let _e450 = cover;
    return _e450;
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

    let _e372 = unnamed_1.weatherData[1i][2u];
    flash = _e372;
    let _e373 = flash;
    if (NO_WEATHER || (_e373 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e376 = world;
    param_25 = _e376;
    let _e377 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e378 = surfaceNormal;
    param_26 = _e378;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e379 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e380 = world;
    param_28 = _e380;
    param_29 = _e379;
    param_30 = 0i;
    let _e381 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e377, _e381);
    let _e383 = cover_1;
    open = (1f - (0.75f * _e383));
    let _e386 = flash;
    let _e387 = open;
    let _e391 = unnamed_1.weatherData[3i];
    let _e394 = (*base_1);
    let _e396 = (*metallic);
    let _e399 = (*ao);
    let _e402 = (*n_3)[1u];
    return (((((_e391.xyz * (_e386 * _e387)) * _e394) * (1f - _e396)) * _e399) * (0.35f + (0.65f * max(_e402, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e358 = (*uv_1);
    let _e359 = (*pitch);
    let _e364 = (*pitch);
    return ((vec2(1f) + (_e358 * (_e359 - 2f))) / vec2(_e364));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4163_: bool;

    let _e358 = (*ray);
    a = abs(_e358);
    let _e361 = a[0u];
    let _e363 = a[1u];
    let _e364 = (_e361 >= _e363);
    phi_4163_ = _e364;
    if _e364 {
        let _e366 = a[0u];
        let _e368 = a[2u];
        phi_4163_ = (_e366 >= _e368);
    }
    let _e371 = phi_4163_;
    if _e371 {
        let _e373 = (*ray)[0u];
        return select(1i, 0i, (_e373 >= 0f));
    }
    let _e377 = a[1u];
    let _e379 = a[2u];
    if (_e377 >= _e379) {
        let _e382 = (*ray)[1u];
        return select(3i, 2i, (_e382 >= 0f));
    }
    let _e386 = (*ray)[2u];
    return select(5i, 4i, (_e386 >= 0f));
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

    let _e366 = (*d_1);
    param_31 = _e366;
    let _e367 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e367;
    let _e368 = face;
    if (_e368 < 2i) {
        let _e370 = face;
        if (_e370 == 0i) {
            let _e373 = (*d_1)[2u];
            local_4 = -(_e373);
        } else {
            let _e376 = (*d_1)[2u];
            local_4 = _e376;
        }
        let _e377 = local_4;
        let _e379 = (*d_1)[1u];
        let _e383 = (*d_1)[0u];
        st = (vec2<f32>(_e377, -(_e379)) / vec2(abs(_e383)));
    } else {
        let _e387 = face;
        if (_e387 < 4i) {
            let _e390 = (*d_1)[0u];
            let _e391 = face;
            if (_e391 == 2i) {
                let _e394 = (*d_1)[2u];
                local_5 = _e394;
            } else {
                let _e396 = (*d_1)[2u];
                local_5 = -(_e396);
            }
            let _e398 = local_5;
            let _e401 = (*d_1)[1u];
            st = (vec2<f32>(_e390, _e398) / vec2(abs(_e401)));
        } else {
            let _e405 = face;
            if (_e405 == 4i) {
                let _e408 = (*d_1)[0u];
                local_6 = _e408;
            } else {
                let _e410 = (*d_1)[0u];
                local_6 = -(_e410);
            }
            let _e412 = local_6;
            let _e414 = (*d_1)[1u];
            let _e418 = (*d_1)[2u];
            st = (vec2<f32>(_e412, -(_e414)) / vec2(abs(_e418)));
        }
    }
    let _e422 = face;
    let _e425 = st;
    param_32 = ((_e425 * 0.5f) + vec2(0.5f));
    let _e429 = (*pitch_1);
    param_33 = _e429;
    let _e430 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e422), 0f) + _e430);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e366 = (*area)[2u];
    side_1 = _e366;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e367 = i_1;
        let _e368 = (*level);
        if (_e367 < _e368) {
            let _e370 = side_1;
            let _e372 = firstRow;
            firstRow = (_e372 + (_e370 + 2f));
            let _e374 = side_1;
            side_1 = max((0.5f * _e374), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e377 = i_1;
            i_1 = (_e377 + 1i);
        }
    }
    let _e379 = side_1;
    let _e381 = (*d_2);
    param_34 = _e381;
    param_35 = (_e379 + 2f);
    let _e382 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e383 = side_1;
    at_3 = (_e382 * (_e383 + 2f));
    let _e386 = (*area);
    let _e389 = at_3[0u];
    let _e391 = at_3[1u];
    let _e392 = firstRow;
    let _e396 = textureDimensions(environmentMapTexture, 0i);
    let _e400 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e386.xy + vec2<f32>(_e389, (_e391 + _e392))) / vec2<f32>(vec2<i32>(_e396))), 0f);
    return _e400;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e363 = (*area_1)[2u];
    let _e364 = (*level_1);
    side_2 = (_e363 * exp2(-(f32(_e364))));
    let _e370 = (*area_1)[2u];
    let _e371 = side_2;
    let _e373 = (*level_1);
    firstRow_1 = (2f * ((_e370 - _e371) + f32(_e373)));
    let _e377 = (*spot);
    let _e384 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e377) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e384) + vec2(1f));
    let _e388 = (*area_1);
    let _e391 = at_4[0u];
    let _e393 = at_4[1u];
    let _e394 = firstRow_1;
    let _e398 = textureDimensions(environmentMapTexture, 0i);
    let _e402 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e388.xy + vec2<f32>(_e391, (_e393 + _e394))) / vec2<f32>(vec2<i32>(_e398))), 0f);
    return _e402;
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
    var phi_7706_: bool;
    var phi_8255_: bool;
    var phi_8359_: bool;
    var phi_8390_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e455 = liveSum;
        return _e455;
    }
    let _e459 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e459);
    i_2 = 0i;
    loop {
        let _e461 = i_2;
        if (_e461 < 4i) {
            let _e463 = i_2;
            let _e464 = count_2;
            let _e465 = (_e463 >= _e464);
            phi_7706_ = _e465;
            if !(_e465) {
                let _e468 = liveSum[3u];
                phi_7706_ = (_e468 >= 1f);
            }
            let _e471 = phi_7706_;
            if _e471 {
                break;
            }
            let _e472 = i_2;
            let _e477 = unnamed_1.liveProbes[(1i + (3i * _e472))];
            shape = _e477;
            let _e478 = i_2;
            let _e483 = unnamed_1.liveProbes[(2i + (3i * _e478))];
            size = _e483;
            let _e484 = i_2;
            let _e489 = unnamed_1.liveProbes[(3i + (3i * _e484))];
            area_2 = _e489;
            let _e490 = size;
            let _e492 = world;
            let _e493 = shape;
            inside_2 = (_e490.xyz - abs((_e492 - _e493.xyz)));
            let _e499 = inside_2[0u];
            let _e501 = inside_2[2u];
            margin = min(_e499, _e501);
            let _e504 = area_2[3u];
            if (_e504 < 0.5f) {
                let _e506 = margin;
                let _e508 = inside_2[1u];
                margin = min(_e506, _e508);
            }
            let _e510 = margin;
            let _e512 = inside_2[1u];
            if (min(_e510, _e512) <= 0f) {
                continue;
            }
            let _e516 = shape[3u];
            if (_e516 > 0f) {
                let _e518 = margin;
                let _e520 = shape[3u];
                local_7 = min((_e518 / _e520), 1f);
            } else {
                local_7 = 1f;
            }
            let _e523 = local_7;
            let _e525 = liveSum[3u];
            w = min(_e523, (1f - _e525));
            let _e529 = area_2[3u];
            if (_e529 > 0.5f) {
                let _e532 = (*n_4)[1u];
                let _e534 = w;
                w = (_e534 * smoothstep(0.9f, 0.97f, _e532));
                let _e536 = w;
                if (_e536 <= 0f) {
                    continue;
                }
                let _e540 = unnamed_1.liveProbes[15i];
                let _e541 = world;
                eyeDepth = dot(_e540, vec4<f32>(_e541.x, _e541.y, _e541.z, 1f));
                let _e548 = unnamed.camera;
                let _e550 = world;
                eyeDistance = distance(_e548.xyz, _e550);
                rayRun = 0f;
                let _e554 = unnamed_1.liveProbes[13i];
                let _e555 = world;
                let _e563 = unnamed_1.liveProbes[14i];
                let _e564 = world;
                let _e571 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e554, vec4<f32>(_e555.x, _e555.y, _e555.z, 1f)), dot(_e563, vec4<f32>(_e564.x, _e564.y, _e564.z, 1f))) / vec2(_e571));
                k = 0i;
                loop {
                    let _e574 = k;
                    if (_e574 < 2i) {
                        let _e576 = eyeDistance;
                        let _e577 = area_2;
                        param_36 = _e577;
                        let _e578 = spot_1;
                        param_37 = _e578;
                        param_38 = 0i;
                        let _e579 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
                        let _e581 = eyeDepth;
                        rayRun = clamp((_e576 * ((1f / max((_e579.w * _e581), 0.0001f)) - 1f)), 0f, 500f);
                        let _e588 = world;
                        let _e589 = rayRun;
                        let _e590 = (*r);
                        let _e592 = (_e588 + (_e590 * _e589));
                        seenAt = vec4<f32>(_e592.x, _e592.y, _e592.z, 1f);
                        let _e598 = world[1u];
                        let _e601 = seenAt[1u];
                        seenAt[1u] = ((2f * _e598) - _e601);
                        let _e606 = unnamed_1.liveProbes[13i];
                        let _e607 = seenAt;
                        let _e611 = unnamed_1.liveProbes[14i];
                        let _e612 = seenAt;
                        let _e617 = unnamed_1.liveProbes[15i];
                        let _e618 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e606, _e607), dot(_e611, _e612)) / vec2(max(dot(_e617, _e618), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e623 = k;
                        k = (_e623 + 1i);
                    }
                }
                let _e626 = area_2[2u];
                let _e628 = (*roughness_1);
                let _e629 = (*roughness_1);
                let _e634 = rayRun;
                let _e636 = eyeDistance;
                let _e637 = rayRun;
                let _e642 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e626) * max(((_e628 * _e629) - 0.002025f), 0f)) * _e634) / (_e636 + _e637)) * length(_e642.xyz)) / 1.8f);
                let _e647 = spread;
                if (_e647 < 1f) {
                    let _e649 = spread;
                    let _e650 = spread;
                    local_8 = (_e649 * _e650);
                } else {
                    let _e652 = spread;
                    let _e656 = area_2[2u];
                    local_8 = min((1f + log2(_e652)), (log2(_e656) - 3f));
                }
                let _e660 = local_8;
                level_2 = _e660;
                let _e661 = level_2;
                if (_e661 > 1f) {
                    let _e663 = level_2;
                    let _e665 = level_2;
                    level_2 = (floor(_e663) + ((exp2((2f * fract(_e665))) - 1f) / 3f));
                }
                let _e672 = level_2;
                let _e675 = area_2;
                param_39 = _e675;
                let _e676 = spot_1;
                param_40 = _e676;
                param_41 = i32(floor(_e672));
                let _e677 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                let _e679 = level_2;
                let _e682 = area_2;
                param_42 = _e682;
                let _e683 = spot_1;
                param_43 = _e683;
                param_44 = i32(ceil(_e679));
                let _e684 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                let _e686 = level_2;
                light_4 = mix(_e677.xyz, _e684.xyz, vec3(fract(_e686)));
                let _e690 = light_4;
                let _e692 = size[3u];
                let _e693 = (_e690 * _e692);
                let _e698 = w;
                let _e700 = liveSum;
                liveSum = (_e700 + (vec4<f32>(_e693.x, _e693.y, _e693.z, 1f) * _e698));
                let _e702 = w;
                let _e703 = mirrorShare;
                mirrorShare = (_e703 + _e702);
                continue;
            }
            let _e705 = world;
            let _e706 = shape;
            from_ = (_e705 - _e706.xyz);
            let _e709 = from_;
            let _e710 = (*n_4);
            let _e711 = from_;
            start = (_e709 + (_e710 * (0.02f + (0.01f * length(_e711)))));
            let _e717 = start;
            away_1 = length(_e717);
            let _e719 = start;
            let _e720 = away_1;
            side_3 = (_e719 / vec3(_e720));
            let _e723 = (*r);
            let _e724 = (*r);
            let _e725 = side_3;
            let _e727 = side_3;
            across_1 = (_e723 - (_e727 * dot(_e724, _e725)));
            let _e730 = across_1;
            rayBend = length(_e730);
            let _e732 = rayBend;
            let _e733 = (*r);
            let _e734 = side_3;
            rayArc = atan2(_e732, dot(_e733, _e734));
            let _e737 = rayBend;
            let _e739 = across_1;
            across_1 = (_e739 / vec3(max(_e737, 0.0001f)));
            let _e742 = away_1;
            let _e743 = area_2;
            param_45 = _e743;
            let _e744 = side_3;
            param_46 = _e744;
            param_47 = 0i;
            let _e745 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
            open_1 = ((_e742 * _e745.w) < 1.04f);
            let _e749 = open_1;
            rayHidden = !(_e749);
            last_1 = 0f;
            hit_1 = -1f;
            let _e752 = area_2[2u];
            texel_1 = (3f / _e752);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e754 = (*r);
            at_5 = _e754;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e755 = k_1;
                if (_e755 < 56i) {
                    let _e757 = last_1;
                    let _e758 = rayArc;
                    if (_e757 >= _e758) {
                        break;
                    }
                    let _e760 = last_1;
                    let _e761 = stride;
                    let _e762 = rayArc;
                    let _e763 = last_1;
                    let _e765 = k_1;
                    let _e771 = rayArc;
                    angle = min((_e760 + max(_e761, ((_e762 - _e763) / f32((56i - _e765))))), _e771);
                    let _e773 = angle;
                    let _e775 = side_3;
                    let _e777 = angle;
                    let _e779 = across_1;
                    d_3 = ((_e775 * cos(_e773)) + (_e779 * sin(_e777)));
                    let _e782 = away_1;
                    let _e783 = rayBend;
                    let _e785 = rayArc;
                    let _e786 = angle;
                    rayFar = ((_e782 * _e783) / max(sin((_e785 - _e786)), 0.00001f));
                    let _e791 = rayFar;
                    let _e792 = area_2;
                    param_48 = _e792;
                    let _e793 = d_3;
                    param_49 = _e793;
                    param_50 = 0i;
                    let _e794 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                    reach_1 = (_e791 * _e794.w);
                    let _e797 = reach_1;
                    if (_e797 > 1.02f) {
                        local_9 = 0.036f;
                    } else {
                        let _e799 = reach_1;
                        local_9 = clamp((0.36f * (1f - _e799)), 0.0125f, 0.0714f);
                    }
                    let _e803 = local_9;
                    stride = _e803;
                    let _e804 = reach_1;
                    if (_e804 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e806 = d_3;
                        at_5 = _e806;
                    } else {
                        let _e807 = open_1;
                        if _e807 {
                            let _e808 = last_1;
                            lo_1 = _e808;
                            let _e809 = angle;
                            hi_1 = _e809;
                            b = 0i;
                            loop {
                                let _e810 = b;
                                if (_e810 < 5i) {
                                    let _e812 = lo_1;
                                    let _e813 = hi_1;
                                    mid = (0.5f * (_e812 + _e813));
                                    let _e816 = mid;
                                    let _e818 = side_3;
                                    let _e820 = mid;
                                    let _e822 = across_1;
                                    d_3 = ((_e818 * cos(_e816)) + (_e822 * sin(_e820)));
                                    let _e825 = away_1;
                                    let _e826 = rayBend;
                                    let _e828 = area_2;
                                    param_51 = _e828;
                                    let _e829 = d_3;
                                    param_52 = _e829;
                                    param_53 = 0i;
                                    let _e830 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                                    let _e833 = rayArc;
                                    let _e834 = mid;
                                    if (((_e825 * _e826) * _e830.w) > sin((_e833 - _e834))) {
                                        let _e838 = mid;
                                        hi_1 = _e838;
                                    } else {
                                        let _e839 = mid;
                                        lo_1 = _e839;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e840 = b;
                                    b = (_e840 + 1i);
                                }
                            }
                            let _e842 = hi_1;
                            let _e843 = texel_1;
                            let _e846 = side_3;
                            let _e848 = hi_1;
                            let _e849 = texel_1;
                            let _e852 = across_1;
                            let _e855 = area_2;
                            param_54 = _e855;
                            param_55 = ((_e846 * cos((_e842 + _e843))) + (_e852 * sin((_e848 + _e849))));
                            param_56 = 0i;
                            let _e856 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
                            beyond_1 = _e856.w;
                            let _e858 = away_1;
                            let _e859 = hi_1;
                            let _e862 = rayArc;
                            let _e863 = hi_1;
                            rayRun_1 = ((_e858 * sin(_e859)) / max(sin((_e862 - _e863)), 0.00001f));
                            let _e868 = hi_1;
                            let _e869 = texel_1;
                            let _e872 = side_3;
                            let _e874 = hi_1;
                            let _e875 = texel_1;
                            let _e878 = across_1;
                            at_5 = ((_e872 * cos((_e868 - _e869))) + (_e878 * sin((_e874 - _e875))));
                            let _e881 = area_2;
                            param_57 = _e881;
                            let _e882 = at_5;
                            param_58 = _e882;
                            param_59 = 0i;
                            let _e883 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
                            before = _e883.w;
                            let _e885 = before;
                            let _e886 = beyond_1;
                            jump = (_e885 <= (0.85f * _e886));
                            let _e889 = jump;
                            let _e890 = !(_e889);
                            phi_8255_ = _e890;
                            if _e890 {
                                let _e891 = before;
                                let _e892 = beyond_1;
                                phi_8255_ = (_e891 < (0.97f * _e892));
                            }
                            let _e896 = phi_8255_;
                            if _e896 {
                                let _e897 = hi_1;
                                let _e898 = texel_1;
                                let _e902 = side_3;
                                let _e904 = hi_1;
                                let _e905 = texel_1;
                                let _e909 = across_1;
                                let _e912 = area_2;
                                param_60 = _e912;
                                param_61 = ((_e902 * cos((_e897 + (2f * _e898)))) + (_e909 * sin((_e904 + (2f * _e905)))));
                                param_62 = 0i;
                                let _e913 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
                                further = _e913.w;
                                let _e915 = hi_1;
                                let _e916 = texel_1;
                                let _e920 = side_3;
                                let _e922 = hi_1;
                                let _e923 = texel_1;
                                let _e927 = across_1;
                                let _e930 = area_2;
                                param_63 = _e930;
                                param_64 = ((_e920 * cos((_e915 - (2f * _e916)))) + (_e927 * sin((_e922 - (2f * _e923)))));
                                param_65 = 0i;
                                let _e931 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_63), (&param_64), (&param_65));
                                earlier = _e931.w;
                                let _e933 = beyond_1;
                                let _e934 = before;
                                let _e936 = further;
                                let _e937 = beyond_1;
                                let _e940 = before;
                                let _e941 = earlier;
                                jump = ((_e933 - _e934) > (3f * max(abs((_e936 - _e937)), abs((_e940 - _e941)))));
                            }
                            let _e947 = jump;
                            if !(_e947) {
                                let _e949 = hi_1;
                                let _e951 = side_3;
                                let _e953 = hi_1;
                                let _e955 = across_1;
                                at_5 = ((_e951 * cos(_e949)) + (_e955 * sin(_e953)));
                                let _e958 = rayRun_1;
                                hit_1 = _e958;
                                break;
                            }
                            open_1 = false;
                            let _e959 = hi_1;
                            edge_1 = _e959;
                            let _e960 = beyond_1;
                            edgeFar = (1f / max(_e960, 0.0001f));
                            let _e963 = away_1;
                            let _e964 = rayBend;
                            let _e966 = rayArc;
                            let _e967 = hi_1;
                            let _e972 = edgeFar;
                            gap_1 = (((_e963 * _e964) / max(sin((_e966 - _e967)), 0.00001f)) - _e972);
                        }
                    }
                    let _e974 = open_1;
                    let _e975 = !(_e974);
                    phi_8359_ = _e975;
                    if _e975 {
                        let _e976 = gap_1;
                        let _e977 = angle;
                        let _e978 = edge_1;
                        let _e981 = edgeFar;
                        phi_8359_ = (_e976 < min(((0.7f * (_e977 - _e978)) * _e981), 1f));
                    }
                    let _e986 = phi_8359_;
                    if _e986 {
                        let _e987 = edge_1;
                        let _e988 = texel_1;
                        let _e991 = side_3;
                        let _e993 = edge_1;
                        let _e994 = texel_1;
                        let _e997 = across_1;
                        at_5 = ((_e991 * cos((_e987 + _e988))) + (_e997 * sin((_e993 + _e994))));
                        let _e1000 = rayRun_1;
                        hit_1 = _e1000;
                        break;
                    }
                    let _e1001 = angle;
                    last_1 = _e1001;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1002 = k_1;
                    k_1 = (_e1002 + 1i);
                }
            }
            let _e1004 = rayHidden;
            phi_8390_ = _e1004;
            if !(_e1004) {
                let _e1006 = open_1;
                let _e1008 = hit_1;
                phi_8390_ = (!(_e1006) && (_e1008 < 0f));
            }
            let _e1012 = phi_8390_;
            if _e1012 {
                let _e1013 = (*roughness_1);
                local_10 = max(_e1013, 0.5f);
            } else {
                let _e1015 = (*roughness_1);
                local_10 = _e1015;
            }
            let _e1016 = local_10;
            coneWidth = _e1016;
            let _e1017 = hit_1;
            if (_e1017 >= 0f) {
                let _e1019 = (*roughness_1);
                let _e1020 = hit_1;
                let _e1021 = area_2;
                param_66 = _e1021;
                let _e1022 = at_5;
                param_67 = _e1022;
                param_68 = 0i;
                let _e1023 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_66), (&param_67), (&param_68));
                coneWidth = min((_e1019 * sqrt(min((_e1020 * _e1023.w), 4f))), 1f);
            }
            let _e1030 = coneWidth;
            level_3 = (5f * _e1030);
            let _e1032 = level_3;
            let _e1035 = area_2;
            param_69 = _e1035;
            let _e1036 = at_5;
            param_70 = _e1036;
            param_71 = i32(floor(_e1032));
            let _e1037 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_69), (&param_70), (&param_71));
            let _e1039 = level_3;
            let _e1042 = area_2;
            param_72 = _e1042;
            let _e1043 = at_5;
            param_73 = _e1043;
            param_74 = i32(ceil(_e1039));
            let _e1044 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_72), (&param_73), (&param_74));
            let _e1046 = level_3;
            light_5 = mix(_e1037.xyz, _e1044.xyz, vec3(fract(_e1046)));
            let _e1050 = light_5;
            let _e1052 = size[3u];
            let _e1053 = (_e1050 * _e1052);
            let _e1058 = w;
            let _e1060 = liveSum;
            liveSum = (_e1060 + (vec4<f32>(_e1053.x, _e1053.y, _e1053.z, 1f) * _e1058));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1062 = i_2;
            i_2 = (_e1062 + 1i);
        }
    }
    let _e1064 = liveSum;
    return _e1064;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_75: vec3<f32>;
    var param_76: f32;

    let _e365 = unnamed_1.localLights[0i][2u];
    c_4 = _e365;
    let _e369 = unnamed_1.localLights[0i][3u];
    s = _e369;
    let _e370 = c_4;
    let _e372 = (*direction)[0u];
    let _e374 = s;
    let _e376 = (*direction)[2u];
    let _e380 = (*direction)[1u];
    let _e381 = s;
    let _e383 = (*direction)[0u];
    let _e385 = c_4;
    let _e387 = (*direction)[2u];
    param_75 = vec3<f32>(((_e370 * _e372) - (_e374 * _e376)), _e380, ((_e381 * _e383) + (_e385 * _e387)));
    let _e391 = (*pitch_2);
    param_76 = _e391;
    let _e392 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_75), (&param_76));
    return _e392;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e359 = (*face_1);
    let _e360 = (*layer_2);
    let _e365 = (*grid);
    let _e367 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e359 + vec2<f32>(0f, (6f + (8f * _e360)))) / _e365), 0f);
    return _e367.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e363 = (*roughness_2);
    row = (_e363 * 5f);
    let _e365 = (*face_2);
    let _e366 = row;
    let _e368 = (*layer_3);
    lo_2 = (_e365 + vec2<f32>(0f, (floor(_e366) + (8f * _e368))));
    let _e373 = (*face_2);
    let _e374 = row;
    let _e376 = (*layer_3);
    hi_2 = (_e373 + vec2<f32>(0f, (ceil(_e374) + (8f * _e376))));
    let _e381 = lo_2;
    let _e382 = (*grid_1);
    let _e384 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e381 / _e382), 0f);
    let _e386 = hi_2;
    let _e387 = (*grid_1);
    let _e389 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e386 / _e387), 0f);
    let _e391 = row;
    return mix(_e384.xyz, _e389.xyz, vec3(fract(_e391)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e366 = (*i_3);
    let _e371 = unnamed_1.reflectionData[(4i + (2i * _e366))];
    center = _e371.xyz;
    let _e373 = (*i_3);
    let _e378 = unnamed_1.reflectionData[(5i + (2i * _e373))];
    extents = _e378.xyz;
    let _e380 = center;
    let _e381 = extents;
    let _e383 = (*p_2);
    low = ((_e380 - _e381) - _e383);
    let _e385 = center;
    let _e386 = extents;
    let _e388 = (*p_2);
    high = ((_e385 + _e386) - _e388);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e390 = axis;
        if (_e390 < 3i) {
            let _e392 = axis;
            let _e394 = (*r_1)[_e392];
            if (abs(_e394) >= 0.000001f) {
                let _e397 = t;
                let _e398 = axis;
                let _e400 = low[_e398];
                let _e401 = axis;
                let _e403 = (*r_1)[_e401];
                let _e405 = axis;
                let _e407 = high[_e405];
                let _e408 = axis;
                let _e410 = (*r_1)[_e408];
                t = min(_e397, max((_e400 / _e403), (_e407 / _e410)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e414 = axis;
            axis = (_e414 + 1i);
        }
    }
    let _e416 = t;
    if (_e416 < 100000000000000000000000000000f) {
        let _e418 = (*p_2);
        let _e419 = (*r_1);
        let _e420 = t;
        let _e424 = center;
        local_11 = ((_e418 + (_e419 * max(_e420, 0f))) - _e424);
    } else {
        let _e426 = (*r_1);
        local_11 = _e426;
    }
    let _e427 = local_11;
    return _e427;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_12: f32;

    let _e363 = (*i_4);
    let _e368 = unnamed_1.reflectionData[(4i + (2i * _e363))];
    shape_1 = _e368;
    let _e369 = (*i_4);
    let _e374 = unnamed_1.reflectionData[(5i + (2i * _e369))];
    size_1 = _e374;
    let _e375 = size_1;
    let _e377 = (*p_3);
    let _e378 = shape_1;
    inside_3 = (_e375.xyz - abs((_e377 - _e378.xyz)));
    let _e384 = inside_3[0u];
    let _e386 = inside_3[1u];
    let _e388 = inside_3[2u];
    margin_1 = min(_e384, min(_e386, _e388));
    let _e391 = margin_1;
    if (_e391 <= 0f) {
        return 0f;
    }
    let _e394 = shape_1[3u];
    if (_e394 > 0f) {
        let _e396 = margin_1;
        let _e398 = shape_1[3u];
        local_12 = min((_e396 / _e398), 1f);
    } else {
        local_12 = 1f;
    }
    let _e401 = local_12;
    return _e401;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e359 = (*d_4);
    a_1 = abs(_e359);
    let _e361 = (*d_4);
    let _e364 = a_1[0u];
    let _e366 = a_1[1u];
    let _e369 = a_1[2u];
    p_4 = (_e361.xy / vec2(((_e364 + _e366) + _e369)));
    let _e374 = (*d_4)[2u];
    if (_e374 < 0f) {
        let _e376 = p_4;
        let _e382 = p_4[0u];
        let _e386 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e376.yx)) * vec2<f32>(select(-1f, 1f, (_e382 >= 0f)), select(-1f, 1f, (_e386 >= 0f))));
    }
    let _e391 = p_4;
    return ((_e391 * 0.5f) + vec2(0.5f));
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

    let _e404 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e404.xyz);
    let _e408 = count_3[0u];
    if (_e408 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e412 = unnamed_1.bakedLight[2i];
    spacing = _e412.xyz;
    let _e414 = count_3;
    last_2 = vec3<f32>((_e414 - vec3(1i)));
    let _e418 = world;
    let _e421 = unnamed_1.bakedLight[1i];
    let _e424 = spacing;
    cell_1 = ((_e418 - _e421.xyz) / _e424);
    let _e426 = cell_1;
    let _e428 = cell_1;
    let _e429 = last_2;
    beyond_2 = max(max(-(_e426), (_e428 - _e429)), vec3<f32>(0f, 0f, 0f));
    let _e434 = beyond_2[0u];
    let _e436 = beyond_2[1u];
    let _e438 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e434, max(_e436, _e438)))), 1f);
    let _e444 = inside_4;
    if (_e444 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e447 = spacing[0u];
    let _e449 = spacing[1u];
    let _e451 = spacing[2u];
    nearest = min(_e447, min(_e449, _e451));
    let _e454 = world;
    let _e455 = (*n_5);
    let _e457 = (*v_1);
    let _e461 = nearest;
    from_1 = (_e454 + ((((_e455 * 0.6f) + (_e457 * 0.4f)) * 0.25f) * _e461));
    let _e464 = cell_1;
    let _e466 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e464), vec3<f32>(0f, 0f, 0f), _e466));
    let _e469 = cell_1;
    let _e470 = low_1;
    part = clamp((_e469 - vec3<f32>(_e470)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e477 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e477) / 8i);
    let _e480 = (*n_5);
    across_2 = vec4<f32>(1f, _e480.x, _e480.y, _e480.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e485 = i_5;
        if (_e485 < 8i) {
            let _e487 = i_5;
            let _e489 = i_5;
            let _e493 = i_5;
            corner = vec3<i32>((_e487 & 1i), ((_e489 >> u32(1i)) & 1i), (_e493 >> u32(2i)));
            let _e497 = part;
            let _e500 = part;
            let _e501 = corner;
            share = mix((vec3(1f) - _e497), _e500, vec3<f32>(_e501));
            let _e505 = share[0u];
            let _e507 = share[1u];
            let _e510 = share[2u];
            weight = ((_e505 * _e507) * _e510);
            let _e512 = weight;
            if (_e512 < 0.0001f) {
                continue;
            }
            let _e514 = low_1;
            let _e515 = corner;
            let _e517 = count_3;
            at_6 = min((_e514 + _e515), (_e517 - vec3(1i)));
            let _e522 = at_6[2u];
            let _e524 = count_3[1u];
            let _e527 = at_6[1u];
            let _e530 = count_3[0u];
            let _e533 = at_6[0u];
            index_1 = ((((_e522 * _e524) + _e527) * _e530) + _e533);
            let _e535 = index_1;
            let _e536 = columns_1;
            x_2 = ((_e535 - (i32(floor((f32(_e535) / f32(_e536)))) * _e536)) * 8i);
            let _e548 = unnamed_1.bakedLight[1i][3u];
            let _e550 = index_1;
            let _e551 = columns_1;
            y_2 = (i32(_e548) + ((_e550 / _e551) * 9i));
            let _e557 = unnamed_1.bakedLight[1i];
            let _e559 = at_6;
            let _e561 = spacing;
            probe = (_e557.xyz + (vec3<f32>(_e559) * _e561));
            let _e564 = probe;
            let _e565 = world;
            param_77 = (_e564 - _e565);
            let _e567 = (*n_5);
            param_78 = _e567;
            let _e568 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
            let _e569 = (*n_5);
            facing = ((0.5f * dot(_e568, _e569)) + 0.5f);
            let _e573 = facing;
            let _e574 = facing;
            let _e577 = weight;
            weight = (_e577 * ((_e573 * _e574) + 0.05f));
            let _e579 = from_1;
            let _e580 = probe;
            away_2 = (_e579 - _e580);
            let _e582 = away_2;
            range = length(_e582);
            let _e584 = x_2;
            let _e586 = y_2;
            let _e592 = away_2;
            param_79 = _e592;
            let _e593 = (*n_5);
            param_80 = _e593;
            let _e594 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_79), (&param_80));
            param_81 = _e594;
            let _e595 = octahedral_u0028_vf3_u003b((&param_81));
            tile = ((vec2<f32>(f32(_e584), f32((_e586 + 1i))) + vec2(1f)) + (_e595 * 6f));
            let _e600 = unnamed_1.bakedLight[0i];
            let _e602 = tile;
            let _e604 = textureDimensions(environmentMapTexture, 0i);
            let _e608 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e600.xy + _e602) / vec2<f32>(vec2<i32>(_e604))), 0f);
            moments = _e608.xy;
            let _e610 = range;
            let _e612 = moments[0u];
            if (_e610 > _e612) {
                let _e615 = moments[1u];
                let _e617 = moments[0u];
                let _e619 = moments[0u];
                variance = abs((_e615 - (_e617 * _e619)));
                let _e623 = range;
                let _e625 = moments[0u];
                past = (_e623 - _e625);
                let _e627 = variance;
                let _e628 = variance;
                let _e629 = past;
                let _e630 = past;
                seen = (_e627 / max((_e628 + (_e629 * _e630)), 0.00000001f));
                let _e635 = seen;
                let _e636 = seen;
                let _e638 = seen;
                let _e641 = weight;
                weight = (_e641 * max(((_e635 * _e636) * _e638), 0.0001f));
            }
            let _e643 = x_2;
            param_82 = (_e643 + 3i);
            let _e645 = y_2;
            param_83 = _e645;
            let _e646 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
            if (_e646.x < 0.5f) {
                let _e649 = weight;
                weight = (_e649 * 0.001f);
            }
            let _e651 = weight;
            let _e652 = x_2;
            param_84 = _e652;
            let _e653 = y_2;
            param_85 = _e653;
            let _e654 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e655 = across_2;
            let _e657 = x_2;
            param_86 = (_e657 + 1i);
            let _e659 = y_2;
            param_87 = _e659;
            let _e660 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
            let _e661 = across_2;
            let _e663 = x_2;
            param_88 = (_e663 + 2i);
            let _e665 = y_2;
            param_89 = _e665;
            let _e666 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_88), (&param_89));
            let _e667 = across_2;
            let _e672 = light_6;
            light_6 = (_e672 + (max(vec3<f32>(dot(_e654, _e655), dot(_e660, _e661), dot(_e666, _e667)), vec3<f32>(0f, 0f, 0f)) * _e651));
            let _e674 = weight;
            let _e675 = total;
            total = (_e675 + _e674);
            continue;
        } else {
            break;
        }
        continuing {
            let _e677 = i_5;
            i_5 = (_e677 + 1i);
        }
    }
    let _e679 = light_6;
    let _e680 = total;
    let _e683 = (_e679 / vec3(max(_e680, 0.000000000001f)));
    let _e684 = inside_4;
    return vec4<f32>(_e683.x, _e683.y, _e683.z, _e684);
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
    let _e372 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e372);
    let _e374 = chart;
    let _e375 = width;
    let _e386 = unnamed_1.bakedLight[2i][3u];
    let _e388 = chart;
    let _e389 = width;
    param_90 = (_e374 - (i32(floor((f32(_e374) / f32(_e375)))) * _e375));
    param_91 = (i32(_e386) + (_e388 / _e389));
    let _e392 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_90), (&param_91));
    place = _e392;
    let _e395 = unnamed_1.bakedLight[0i];
    let _e397 = place;
    let _e402 = place;
    at_7 = (((_e395.xy + _e397.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e402.zw - vec2(1f))));
    let _e408 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e408));
    let _e411 = at_7;
    let _e412 = size_2;
    let _e414 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e411 / _e412), 0f);
    light_7 = _e414.xyz;
    let _e416 = at_7;
    let _e420 = unnamed_1.bakedLight[0i][3u];
    let _e423 = size_2;
    let _e425 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e416 + vec2<f32>(0f, _e420)) / _e423), 0f);
    from_2 = _e425.xyz;
    let _e427 = from_2;
    let _e428 = surfaceNormal;
    param_92 = _e428;
    let _e429 = (*n_6);
    param_93 = _e429;
    let _e430 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_92), (&param_93));
    flatLight = (1f + max(dot(_e427, _e430), 0f));
    let _e434 = light_7;
    let _e435 = from_2;
    let _e436 = (*n_6);
    let _e439 = flatLight;
    return (_e434 * clamp(((1f + dot(_e435, _e436)) / _e439), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var phi_7540_: bool;

    phi_7540_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e366 = unnamed_1.bakedLight[0i][2u];
        phi_7540_ = (_e366 < 0.5f);
    }
    let _e369 = phi_7540_;
    if _e369 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e372 = unnamed_1.skyLight[1i];
    let _e373 = _e372.xyz;
    if false {
        let _e378 = (*n_7);
        param_94 = _e378;
        let _e379 = lightmapLight_u0028_vf3_u003b((&param_94));
        local_13 = vec4<f32>(_e379.x, _e379.y, _e379.z, 1f);
    } else {
        let _e384 = (*n_7);
        param_95 = _e384;
        let _e385 = (*v_2);
        param_96 = _e385;
        let _e386 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
        local_13 = _e386;
    }
    let _e387 = local_13;
    return (vec4<f32>(_e373.x, _e373.y, _e373.z, 1f) * _e387);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7033_: bool;

    phi_7033_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e360 = unnamed_1.reflectionData[3i][0u];
        phi_7033_ = (_e360 < 0.5f);
    }
    let _e363 = phi_7033_;
    if _e363 {
        return 1f;
    }
    let _e364 = gl_FragCoord_1;
    let _e367 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e364.xy), 0i);
    return _e367.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e358 = (*ndc_1);
    uv_2 = ((_e358.xy * 0.5f) + vec2(0.5f));
    let _e364 = uv_2[1u];
    uv_2[1u] = (1f - _e364);
    let _e367 = uv_2;
    return _e367;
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
    var phi_6411_: bool;
    var phi_6418_: bool;
    var phi_6426_: bool;
    var phi_6433_: bool;
    var phi_6590_: bool;
    var phi_6611_: bool;

    let _e415 = unnamed_1.reflectionData[0i];
    settings = _e415;
    let _e418 = unnamed_1.reflectionData[1i];
    history = _e418;
    phi_6411_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e423 = unnamed_1.reflectionData[3i][1u];
        phi_6411_ = (_e423 < 0.5f);
    }
    let _e426 = phi_6411_;
    phi_6418_ = _e426;
    if !(_e426) {
        let _e429 = history[2u];
        phi_6418_ = (_e429 < 0.5f);
    }
    let _e432 = phi_6418_;
    phi_6426_ = _e432;
    if !(_e432) {
        let _e434 = (*roughness_3);
        let _e436 = history[0u];
        phi_6426_ = (_e434 >= _e436);
    }
    let _e439 = phi_6426_;
    phi_6433_ = _e439;
    if !(_e439) {
        let _e442 = settings[0u];
        phi_6433_ = (_e442 <= 0f);
    }
    let _e445 = phi_6433_;
    if _e445 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e446 = (*v_3);
    let _e448 = (*n_8);
    r_2 = reflect(-(_e446), _e448);
    let _e451 = history[0u];
    let _e454 = history[0u];
    let _e455 = (*roughness_3);
    let _e458 = r_2;
    let _e459 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e451), _e454, _e455)) * (1f - smoothstep(0.55f, 0.9f, dot(_e458, _e459))));
    let _e464 = fade;
    if (_e464 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e467 = settings[1u];
    reach_2 = _e467;
    let _e469 = settings[3u];
    thickness = _e469;
    let _e471 = settings[2u];
    steps = i32(_e471);
    let _e474 = unnamed.camera;
    let _e476 = world;
    eyeDistance_1 = distance(_e474.xyz, _e476);
    let _e478 = world;
    let _e479 = (*n_8);
    let _e480 = eyeDistance_1;
    start_1 = (_e478 + (_e479 * max(0.01f, (0.002f * _e480))));
    let _e487 = unnamed_1.reflectionMatrices[0i];
    let _e488 = start_1;
    origin = (_e487 * vec4<f32>(_e488.x, _e488.y, _e488.z, 1f));
    let _e496 = unnamed_1.reflectionMatrices[0i];
    let _e497 = r_2;
    along = (_e496 * vec4<f32>(_e497.x, _e497.y, _e497.z, 0f));
    let _e504 = history[1u];
    if (_e504 < 0f) {
        local_14 = 0f;
    } else {
        let _e506 = gl_FragCoord_1;
        let _e509 = history[1u];
        local_14 = fract((52.982918f * fract(dot((_e506.xy + vec2((5.588238f * _e509))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e517 = local_14;
    early = _e517;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e518 = k_2;
        if (_e518 <= 64i) {
            let _e520 = k_2;
            let _e521 = steps;
            if (_e520 > _e521) {
                break;
            }
            let _e523 = k_2;
            let _e525 = early;
            let _e527 = steps;
            f_1 = ((f32(_e523) - _e525) / f32(_e527));
            let _e530 = reach_2;
            let _e531 = f_1;
            let _e533 = f_1;
            t_1 = ((_e530 * _e531) * _e533);
            let _e535 = origin;
            let _e536 = along;
            let _e537 = t_1;
            clip = (_e535 + (_e536 * _e537));
            let _e541 = clip[3u];
            if (_e541 <= 0f) {
                break;
            }
            let _e543 = clip;
            let _e546 = clip[3u];
            ndc_2 = (_e543.xyz / vec3(_e546));
            let _e549 = ndc_2;
            let _e553 = any((abs(_e549.xy) > vec2<f32>(1f, 1f)));
            phi_6590_ = _e553;
            if !(_e553) {
                let _e556 = ndc_2[2u];
                phi_6590_ = (_e556 < 0f);
            }
            let _e559 = phi_6590_;
            if _e559 {
                break;
            }
            let _e560 = ndc_2;
            param_97 = _e560;
            let _e561 = historyUV_u0028_vf3_u003b((&param_97));
            let _e562 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e561, 0f);
            d_5 = _e562.x;
            let _e564 = d_5;
            let _e565 = (_e564 > 0f);
            phi_6611_ = _e565;
            if _e565 {
                let _e566 = d_5;
                let _e568 = ndc_2[2u];
                phi_6611_ = (_e566 > _e568);
            }
            let _e571 = phi_6611_;
            if _e571 {
                let _e574 = unnamed_1.reflectionMatrices[1i];
                let _e575 = ndc_2;
                let _e576 = _e575.xy;
                let _e577 = d_5;
                h_1 = (_e574 * vec4<f32>(_e576.x, _e576.y, _e577, 1f));
                let _e583 = unnamed.camera;
                let _e585 = start_1;
                let _e586 = r_2;
                let _e587 = t_1;
                let _e592 = unnamed.camera;
                let _e594 = h_1;
                let _e597 = h_1[3u];
                gap_2 = (distance(_e583.xyz, (_e585 + (_e586 * _e587))) - distance(_e592.xyz, (_e594.xyz / vec3(_e597))));
                let _e602 = gap_2;
                let _e603 = thickness;
                let _e604 = t_1;
                let _e605 = last_3;
                if (_e602 < (_e603 + (_e604 - _e605))) {
                    let _e609 = t_1;
                    found = _e609;
                    break;
                }
            }
            let _e610 = t_1;
            last_3 = _e610;
            continue;
        } else {
            break;
        }
        continuing {
            let _e611 = k_2;
            k_2 = (_e611 + 1i);
        }
    }
    let _e613 = found;
    if (_e613 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e615 = last_3;
    lo_3 = _e615;
    let _e616 = found;
    hi_3 = _e616;
    k_3 = 0i;
    loop {
        let _e617 = k_3;
        if (_e617 < 6i) {
            let _e619 = lo_3;
            let _e620 = hi_3;
            mid_1 = (0.5f * (_e619 + _e620));
            let _e623 = origin;
            let _e624 = along;
            let _e625 = mid_1;
            clip_1 = (_e623 + (_e624 * _e625));
            let _e628 = clip_1;
            let _e631 = clip_1[3u];
            ndc_3 = (_e628.xyz / vec3(_e631));
            let _e634 = ndc_3;
            param_98 = _e634;
            let _e635 = historyUV_u0028_vf3_u003b((&param_98));
            let _e636 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e635, 0f);
            d_6 = _e636.x;
            let _e638 = d_6;
            let _e640 = ndc_3[2u];
            if (_e638 > _e640) {
                let _e642 = mid_1;
                hi_3 = _e642;
            } else {
                let _e643 = mid_1;
                lo_3 = _e643;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e644 = k_3;
            k_3 = (_e644 + 1i);
        }
    }
    let _e646 = origin;
    let _e647 = along;
    let _e648 = hi_3;
    clip_2 = (_e646 + (_e647 * _e648));
    let _e651 = clip_2;
    let _e654 = clip_2[3u];
    ndc_4 = (_e651.xyz / vec3(_e654));
    let _e657 = ndc_4;
    param_99 = _e657;
    let _e658 = historyUV_u0028_vf3_u003b((&param_99));
    uv_3 = _e658;
    let _e659 = uv_3;
    let _e660 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e659, 0f);
    d_7 = _e660.x;
    let _e662 = d_7;
    if (_e662 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e666 = unnamed_1.reflectionMatrices[1i];
    let _e667 = ndc_4;
    let _e668 = _e667.xy;
    let _e669 = d_7;
    h_2 = (_e666 * vec4<f32>(_e668.x, _e668.y, _e669, 1f));
    let _e674 = h_2;
    let _e677 = h_2[3u];
    hit_2 = (_e674.xyz / vec3(_e677));
    let _e682 = unnamed_1.reflectionMatrices[2i];
    let _e683 = hit_2;
    before_1 = (_e682 * vec4<f32>(_e683.x, _e683.y, _e683.z, 1f));
    let _e690 = before_1[3u];
    if (_e690 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e692 = before_1;
    let _e695 = before_1[3u];
    previous = (_e692.xyz / vec3(_e695));
    let _e698 = previous;
    if any((abs(_e698.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e703 = previous;
    param_100 = _e703;
    let _e704 = historyUV_u0028_vf3_u003b((&param_100));
    back = _e704;
    let _e705 = back;
    let _e706 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e705, 0f);
    pd = _e706.x;
    let _e708 = pd;
    if (_e708 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e712 = unnamed_1.reflectionMatrices[3i];
    let _e713 = previous;
    let _e714 = _e713.xy;
    let _e715 = pd;
    ph = (_e712 * vec4<f32>(_e714.x, _e714.y, _e715, 1f));
    let _e720 = thickness;
    let _e723 = unnamed.camera;
    let _e725 = hit_2;
    tolerance = max((0.5f * _e720), (0.02f * distance(_e723.xyz, _e725)));
    let _e729 = ph;
    let _e732 = ph[3u];
    let _e735 = hit_2;
    let _e737 = tolerance;
    if (distance((_e729.xyz / vec3(_e732)), _e735) > _e737) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e739 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e739));
    let _e742 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e742));
    let _e747 = back;
    let _e748 = size_3;
    let _e751 = limit;
    let _e753 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e747, (vec2(0.5f) / _e748), _e751), 0f);
    c_5 = _e753.xyz;
    let _e755 = (*roughness_3);
    let _e756 = (*roughness_3);
    let _e758 = hi_3;
    let _e761 = unnamed.camera;
    let _e763 = hit_2;
    spread_1 = min((((_e755 * _e756) * _e758) / max(distance(_e761.xyz, _e763), 0.1f)), 0.05f);
    let _e768 = spread_1;
    let _e770 = size_3[1u];
    if ((_e768 * _e770) >= 1f) {
        let _e773 = spread_1;
        let _e775 = size_3[1u];
        let _e778 = size_3[0u];
        let _e780 = spread_1;
        o = vec2<f32>(((_e773 * _e775) / _e778), _e780);
        let _e782 = back;
        let _e783 = o;
        let _e785 = size_3;
        let _e788 = limit;
        let _e790 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e782 + _e783), (vec2(0.5f) / _e785), _e788), 0f);
        let _e792 = c_5;
        c_5 = (_e792 + _e790.xyz);
        let _e794 = back;
        let _e795 = o;
        let _e797 = size_3;
        let _e800 = limit;
        let _e802 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e794 - _e795), (vec2(0.5f) / _e797), _e800), 0f);
        let _e804 = c_5;
        c_5 = (_e804 + _e802.xyz);
        let _e806 = back;
        let _e808 = o[0u];
        let _e810 = o[1u];
        let _e814 = size_3;
        let _e817 = limit;
        let _e819 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e806 + vec2<f32>(_e808, -(_e810))), (vec2(0.5f) / _e814), _e817), 0f);
        let _e821 = c_5;
        c_5 = (_e821 + _e819.xyz);
        let _e823 = back;
        let _e825 = o[0u];
        let _e828 = o[1u];
        let _e831 = size_3;
        let _e834 = limit;
        let _e836 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e823 + vec2<f32>(-(_e825), _e828)), (vec2(0.5f) / _e831), _e834), 0f);
        let _e838 = c_5;
        c_5 = (_e838 + _e836.xyz);
        let _e840 = c_5;
        c_5 = (_e840 * 0.2f);
    }
    let _e843 = surfaceMode[1u];
    if (_e843 < 0.5f) {
        let _e845 = c_5;
        param_101 = _e845;
        let _e846 = srgbToLinear_u0028_vf3_u003b((&param_101));
        c_5 = _e846;
    }
    let _e849 = unnamed.sun[3u];
    let _e851 = c_5;
    c_5 = (_e851 / vec3(max(_e849, 0.000001f)));
    let _e854 = uv_3;
    let _e855 = uv_3;
    let _e859 = back;
    let _e860 = back;
    edge_2 = min(min(_e854, (vec2(1f) - _e855)), min(_e859, (vec2(1f) - _e860)));
    let _e865 = fade;
    let _e867 = edge_2[0u];
    let _e869 = edge_2[1u];
    confidence = (_e865 * smoothstep(0f, 0.06f, min(_e867, _e869)));
    let _e873 = hi_3;
    let _e874 = reach_2;
    let _e878 = confidence;
    confidence = (_e878 * (1f - smoothstep(0.75f, 1f, (_e873 / _e874))));
    let _e880 = c_5;
    let _e881 = max(_e880, vec3<f32>(0f, 0f, 0f));
    let _e882 = confidence;
    let _e884 = settings[0u];
    return vec4<f32>(_e881.x, _e881.y, _e881.z, (_e882 * _e884));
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

    let _e430 = unnamed_1.localLights[0i][1u];
    intensity = _e430;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e431 = (*n_9);
    param_102 = _e431;
    let _e432 = (*v_4);
    param_103 = _e432;
    let _e433 = (*roughness_4);
    param_104 = _e433;
    let _e434 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_102), (&param_103), (&param_104));
    traced = _e434;
    let _e435 = screenOcclusion_u0028_();
    let _e436 = (*ao_1);
    (*ao_1) = (_e436 * _e435);
    let _e438 = (*n_9);
    param_105 = _e438;
    let _e439 = (*v_4);
    param_106 = _e439;
    let _e440 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
    baked = _e440;
    let _e441 = intensity;
    if (_e441 < 0f) {
        let _e443 = baked;
        let _e446 = baked[3u];
        let _e449 = (*base_2);
        let _e451 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e443.xyz, vec3(_e446)) * _e449) * (1f - _e451));
        let _e455 = traced[3u];
        if (_e455 > 0f) {
            let _e457 = (*n_9);
            let _e458 = (*v_4);
            nv = clamp(dot(_e457, _e458), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e461 = (*roughness_4);
            let _e462 = c0_;
            let _e464 = c1_;
            q_1 = ((_e462 * _e461) + _e464);
            let _e467 = q_1[0u];
            let _e469 = q_1[0u];
            let _e471 = nv;
            let _e476 = q_1[0u];
            let _e479 = q_1[1u];
            a004_ = ((min((_e467 * _e469), exp2((-9.28f * _e471))) * _e476) + _e479);
            let _e481 = a004_;
            let _e483 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e481) + _e483.zw);
            let _e486 = traced;
            let _e489 = traced[3u];
            let _e491 = (*base_2);
            let _e492 = (*metallic_1);
            let _e496 = ab[0u];
            let _e499 = ab[1u];
            let _e500 = (*metallic_1);
            let _e506 = (*ao_1);
            (*reflection_1) = (((_e486.xyz * _e489) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e491, vec3(_e492)) * _e496) + vec3((_e499 * mix(1f, 1f, _e500))))) * _e506);
        }
        let _e508 = ambient;
        let _e509 = (*ao_1);
        let _e511 = (*reflection_1);
        return ((_e508 * _e509) + _e511);
    }
    let _e516 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e516, 1f);
    let _e518 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e518));
    let _e521 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e521).x) / 6f);
    let _e529 = unnamed_1.bakedLight[3i][3u];
    if (_e529 > 0f) {
        let _e534 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e534;
        let _e535 = textureDimensions(environmentMapTexture, 0i);
        let _e538 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e535)) / vec2(_e538));
    }
    let _e541 = (*v_4);
    let _e543 = (*n_9);
    r_3 = reflect(-(_e541), _e543);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e548 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e548);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e550 = i_6;
        if (_e550 < 4i) {
            let _e552 = i_6;
            let _e553 = probes;
            let _e555 = rest;
            if ((_e552 >= _e553) || (_e555 <= 0f)) {
                break;
            }
            let _e558 = i_6;
            param_107 = _e558;
            let _e559 = world;
            param_108 = _e559;
            let _e560 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_107), (&param_108));
            let _e561 = rest;
            w_1 = min(_e560, _e561);
            let _e563 = w_1;
            if (_e563 <= 0f) {
                continue;
            }
            let _e565 = w_1;
            let _e566 = i_6;
            let _e572 = unnamed_1.reflectionData[(5i + (2i * _e566))][3u];
            scale = (_e565 * _e572);
            let _e574 = scale;
            let _e575 = i_6;
            param_109 = _e575;
            let _e576 = world;
            param_110 = _e576;
            let _e577 = r_3;
            param_111 = _e577;
            let _e578 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_109), (&param_110), (&param_111));
            param_112 = _e578;
            let _e579 = pitch_3;
            param_113 = _e579;
            let _e580 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_112), (&param_113));
            let _e581 = i_6;
            param_114 = _e580;
            param_115 = f32((_e581 + 1i));
            let _e584 = (*roughness_4);
            param_116 = _e584;
            let _e585 = grid_2;
            param_117 = _e585;
            let _e586 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_114), (&param_115), (&param_116), (&param_117));
            let _e588 = prefiltered;
            prefiltered = (_e588 + (_e586 * _e574));
            let _e590 = scale;
            let _e591 = (*n_9);
            param_118 = _e591;
            let _e592 = pitch_3;
            param_119 = _e592;
            let _e593 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
            let _e594 = i_6;
            param_120 = _e593;
            param_121 = f32((_e594 + 1i));
            let _e597 = grid_2;
            param_122 = _e597;
            let _e598 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_120), (&param_121), (&param_122));
            let _e600 = irradianceOverPi;
            irradianceOverPi = (_e600 + (_e598 * _e590));
            let _e602 = w_1;
            let _e603 = rest;
            rest = (_e603 - _e602);
            continue;
        } else {
            break;
        }
        continuing {
            let _e605 = i_6;
            i_6 = (_e605 + 1i);
        }
    }
    let _e607 = rest;
    if (_e607 > 0f) {
        let _e609 = rest;
        let _e610 = intensity;
        let _e615 = unnamed_1.hazeColors[0i][3u];
        let _e618 = r_3;
        param_123 = _e618;
        let _e619 = pitch_3;
        param_124 = _e619;
        let _e620 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_123), (&param_124));
        param_125 = _e620;
        param_126 = 0f;
        let _e621 = (*roughness_4);
        param_127 = _e621;
        let _e622 = grid_2;
        param_128 = _e622;
        let _e623 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e625 = prefiltered;
        prefiltered = (_e625 + (_e623 * ((_e609 * _e610) * (1f - _e615))));
        let _e627 = rest;
        let _e628 = intensity;
        let _e630 = (*n_9);
        param_129 = _e630;
        let _e631 = pitch_3;
        param_130 = _e631;
        let _e632 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_129), (&param_130));
        param_131 = _e632;
        param_132 = 0f;
        let _e633 = grid_2;
        param_133 = _e633;
        let _e634 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_131), (&param_132), (&param_133));
        let _e636 = irradianceOverPi;
        irradianceOverPi = (_e636 + (_e634 * (_e627 * _e628)));
    }
    let _e639 = baked[3u];
    if (_e639 > 0f) {
        let _e641 = baked;
        let _e644 = irradianceOverPi;
        dark = min(1f, (dot(_e641.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e644, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e649 = dark;
        let _e651 = baked[3u];
        let _e653 = prefiltered;
        prefiltered = (_e653 * mix(1f, _e649, _e651));
        let _e655 = irradianceOverPi;
        let _e656 = baked;
        let _e659 = baked[3u];
        irradianceOverPi = mix(_e655, _e656.xyz, vec3(_e659));
    }
    let _e662 = (*n_9);
    param_134 = _e662;
    let _e663 = r_3;
    param_135 = _e663;
    let _e664 = (*roughness_4);
    param_136 = _e664;
    let _e665 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_134), (&param_135), (&param_136));
    liveLight = _e665;
    let _e666 = mirrorShare;
    let _e669 = traced[3u];
    traced[3u] = (_e669 * (1f - _e666));
    let _e672 = prefiltered;
    let _e674 = liveLight[3u];
    let _e677 = liveLight;
    let _e680 = traced;
    let _e683 = traced[3u];
    prefiltered = mix(((_e672 * (1f - _e674)) + _e677.xyz), _e680.xyz, vec3(_e683));
    let _e686 = (*n_9);
    let _e687 = (*v_4);
    let _e690 = (*roughness_4);
    param_137 = vec2<f32>(clamp(dot(_e686, _e687), 0f, 1f), _e690);
    let _e692 = pitch_3;
    param_138 = _e692;
    let _e693 = innerTile_u0028_vf2_u003b_f1_u003b((&param_137), (&param_138));
    lut = _e693;
    let _e694 = lut;
    let _e696 = grid_2;
    let _e698 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e694 + vec2<f32>(0f, 7f)) / _e696), 0f);
    ab_1 = _e698.xy;
    let _e700 = (*base_2);
    let _e701 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e700, vec3(_e701));
    let _e704 = f0_;
    let _e706 = ab_1[0u];
    let _e709 = ab_1[1u];
    let _e710 = (*metallic_1);
    f_2 = ((_e704 * _e706) + vec3((_e709 * mix(1f, 1f, _e710))));
    let _e715 = (*ao_1);
    let _e716 = prefiltered;
    let _e718 = f_2;
    (*reflection_1) = ((_e716 * _e715) * _e718);
    let _e720 = (*reflection_1);
    let _e721 = (*ao_1);
    let _e722 = irradianceOverPi;
    let _e724 = (*base_2);
    let _e726 = (*metallic_1);
    let _e729 = f_2;
    return (_e720 + ((((_e722 * _e721) * _e724) * (1f - _e726)) * (vec3(1f) - _e729)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e363 = (*areaShare);
    (*areaShare) = clamp(_e363, 0.000001f, 0.9999f);
    let _e365 = (*upright);
    let _e366 = (*upright);
    let _e368 = (*areaShare);
    if ((_e365 * _e366) > _e368) {
        let _e370 = (*upright);
        return max(_e370, 0f);
    }
    let _e372 = (*upright);
    let _e373 = (*upright);
    areaSlope = sqrt(max((1f - (_e372 * _e373)), 0.000001f));
    let _e378 = (*areaShare);
    areaCot = sqrt(((1f / _e378) - 1f));
    let _e382 = areaCot;
    let _e384 = (*upright);
    let _e386 = areaSlope;
    areaCut = clamp(((-(_e382) * _e384) / _e386), -1f, 1f);
    let _e389 = areaSlope;
    let _e390 = areaCut;
    let _e391 = areaCut;
    areaChord = (_e389 * sqrt((1f - (_e390 * _e391))));
    let _e396 = (*upright);
    let _e397 = areaCut;
    let _e400 = areaCot;
    let _e401 = areaChord;
    let _e404 = (*areaShare);
    let _e406 = areaChord;
    let _e407 = areaCot;
    areaSum = ((((_e396 * acos(_e397)) - (_e400 * _e401)) * _e404) + atan2(_e406, _e407));
    let _e410 = areaSum;
    let _e411 = (*areaShare);
    return max(0f, (_e410 / (3.1415927f * _e411)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_15: f32;

    let _e361 = (*a_2);
    let _e362 = (*b_1);
    areaPerp = cross(_e361, _e362);
    let _e364 = areaPerp;
    areaSine = length(_e364);
    let _e366 = areaPerp;
    let _e367 = areaSine;
    if (_e367 > 0.0001f) {
        let _e369 = areaSine;
        let _e370 = (*a_2);
        let _e371 = (*b_1);
        let _e374 = areaSine;
        local_15 = (atan2(_e369, dot(_e370, _e371)) / _e374);
    } else {
        local_15 = 1f;
    }
    let _e376 = local_15;
    return (_e366 * _e376);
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

    let _e373 = (*areaCenter);
    let _e374 = (*areaSide);
    let _e376 = (*areaRise);
    a_3 = normalize(((_e373 - _e374) - _e376));
    let _e379 = (*areaCenter);
    let _e380 = (*areaSide);
    let _e382 = (*areaRise);
    b_2 = normalize(((_e379 + _e380) - _e382));
    let _e385 = (*areaCenter);
    let _e386 = (*areaSide);
    let _e388 = (*areaRise);
    c_6 = normalize(((_e385 + _e386) + _e388));
    let _e391 = (*areaCenter);
    let _e392 = (*areaSide);
    let _e394 = (*areaRise);
    d_8 = normalize(((_e391 - _e392) + _e394));
    let _e397 = a_3;
    param_139 = _e397;
    let _e398 = b_2;
    param_140 = _e398;
    let _e399 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_139), (&param_140));
    let _e400 = b_2;
    param_141 = _e400;
    let _e401 = c_6;
    param_142 = _e401;
    let _e402 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
    let _e404 = c_6;
    param_143 = _e404;
    let _e405 = d_8;
    param_144 = _e405;
    let _e406 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    let _e408 = d_8;
    param_145 = _e408;
    let _e409 = a_3;
    param_146 = _e409;
    let _e410 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    total_1 = ((((_e399 + _e402) + _e406) + _e410) * 0.5f);
    let _e413 = total_1;
    let _e414 = (*areaCenter);
    if (dot(_e413, _e414) < 0f) {
        let _e417 = total_1;
        local_16 = -(_e417);
    } else {
        let _e419 = total_1;
        local_16 = _e419;
    }
    let _e420 = local_16;
    return _e420;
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

    let _e409 = (*v_5);
    let _e411 = (*n_10);
    areaMirror = reflect(-(_e409), _e411);
    let _e413 = areaMirror;
    let _e414 = (*areaFacing);
    slant_1 = dot(_e413, _e414);
    let _e416 = (*areaCenter_1);
    let _e417 = (*areaFacing);
    areaAhead = dot(_e416, _e417);
    let _e419 = slant_1;
    if (_e419 < -0.0001f) {
        let _e421 = areaAhead;
        let _e422 = slant_1;
        local_17 = (_e421 / _e422);
    } else {
        let _e424 = (*areaCenter_1);
        local_17 = (10000f * length(_e424));
    }
    let _e427 = local_17;
    reach_3 = _e427;
    let _e428 = areaMirror;
    let _e429 = reach_3;
    let _e431 = (*areaCenter_1);
    areaPoint = ((_e428 * _e429) - _e431);
    let _e433 = (*areaCenter_1);
    let _e434 = (*areaSide_1);
    let _e435 = areaPoint;
    let _e436 = (*areaSide_1);
    let _e438 = (*areaSide_1);
    let _e439 = (*areaSide_1);
    let _e445 = (*areaRise_1);
    let _e446 = areaPoint;
    let _e447 = (*areaRise_1);
    let _e449 = (*areaRise_1);
    let _e450 = (*areaRise_1);
    nearest_1 = ((_e433 + (_e434 * clamp((dot(_e435, _e436) / dot(_e438, _e439)), -1f, 1f))) + (_e445 * clamp((dot(_e446, _e447) / dot(_e449, _e450)), -1f, 1f)));
    let _e456 = nearest_1;
    l = normalize(_e456);
    let _e458 = (*v_5);
    let _e459 = l;
    param_147 = (_e458 + _e459);
    let _e461 = (*n_10);
    param_148 = _e461;
    let _e462 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    h_3 = _e462;
    let _e463 = (*n_10);
    let _e464 = l;
    nl = clamp(dot(_e463, _e464), 0f, 1f);
    let _e467 = (*n_10);
    let _e468 = (*v_5);
    nv_1 = clamp(dot(_e467, _e468), 0f, 1f);
    let _e471 = (*n_10);
    let _e472 = h_3;
    nh = clamp(dot(_e471, _e472), 0f, 1f);
    let _e475 = (*v_5);
    let _e476 = h_3;
    vh = clamp(dot(_e475, _e476), 0f, 1f);
    let _e479 = (*roughness_5);
    let _e480 = (*roughness_5);
    let _e482 = (*roughness_5);
    let _e484 = (*roughness_5);
    a2_ = (((_e479 * _e480) * _e482) * _e484);
    let _e486 = nh;
    let _e487 = nh;
    let _e490 = a2_;
    let _e491 = nh;
    let _e493 = nh;
    f_3 = ((1f - (_e486 * _e487)) + ((_e490 * _e491) * _e493));
    let _e496 = nl;
    let _e497 = nv_1;
    let _e498 = nv_1;
    let _e500 = a2_;
    let _e503 = a2_;
    let _e507 = nv_1;
    let _e508 = nl;
    let _e509 = nl;
    let _e511 = a2_;
    let _e514 = a2_;
    smith = ((_e496 * sqrt((((_e497 * _e498) * (1f - _e500)) + _e503))) + (_e507 * sqrt((((_e508 * _e509) * (1f - _e511)) + _e514))));
    let _e519 = smith;
    if (_e519 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e521 = a2_;
    let _e522 = f_3;
    let _e524 = f_3;
    let _e527 = smith;
    let _e530 = nl;
    areaLobe = (((_e521 / ((3.1415927f * _e522) * _e524)) * (0.5f / _e527)) * _e530);
    let _e532 = areaLobe;
    let _e533 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e532 * _e533), 50f))));
    let _e539 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e539);
    let _e541 = areaRough;
    if (_e541 < 1f) {
        let _e543 = (*v_5);
        let _e544 = (*n_10);
        let _e547 = (*n_10)[0u];
        if (abs(_e547) < 0.9f) {
            let _e550 = (*n_10);
            local_18 = normalize(cross(_e550, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e553 = (*n_10);
            local_18 = normalize(cross(_e553, vec3<f32>(0f, 1f, 0f)));
        }
        param_149 = cross(_e543, _e544);
        let _e556 = local_18;
        param_150 = _e556;
        let _e557 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
        areaAcross = _e557;
        let _e558 = (*roughness_5);
        let _e560 = (*roughness_5);
        areaWide = ((2f * _e558) * _e560);
        let _e562 = areaWide;
        let _e563 = nv_1;
        areaNarrow = (_e562 * max(_e563, 0.05f));
        let _e566 = areaAcross;
        let _e567 = areaWide;
        let _e569 = (_e566 / vec3(_e567));
        let _e570 = areaAcross;
        let _e571 = areaMirror;
        let _e573 = areaNarrow;
        let _e575 = (cross(_e570, _e571) / vec3(_e573));
        let _e576 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e569.x, _e569.y, _e569.z), vec3<f32>(_e575.x, _e575.y, _e575.z), vec3<f32>(_e576.x, _e576.y, _e576.z)));
        let _e591 = areaSqueeze;
        let _e592 = (*areaCenter_1);
        let _e594 = areaSqueeze;
        let _e595 = (*areaSide_1);
        let _e597 = areaSqueeze;
        let _e598 = (*areaRise_1);
        param_151 = (_e591 * _e592);
        param_152 = (_e594 * _e595);
        param_153 = (_e597 * _e598);
        let _e600 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_151), (&param_152), (&param_153));
        areaGathered = _e600;
        let _e601 = areaGathered;
        areaShare_1 = length(_e601);
        let _e603 = areaSqueeze;
        let _e604 = l;
        areaToward = (_e603 * _e604);
        let _e606 = areaToward;
        let _e607 = areaToward;
        areaSpread = dot(_e606, _e607);
        let _e610 = areaToward[2u];
        let _e612 = areaWide;
        let _e614 = areaNarrow;
        let _e616 = areaSpread;
        let _e618 = areaSpread;
        areaDensity = (max(_e610, 0f) / ((((3.1415927f * _e612) * _e614) * _e616) * _e618));
        let _e621 = areaShare_1;
        if (_e621 > 0.000000001f) {
            let _e623 = areaShare_1;
            let _e626 = areaGathered[2u];
            let _e627 = areaShare_1;
            let _e629 = areaShare_1;
            param_154 = (_e626 / _e627);
            param_155 = (_e629 / 3.1415927f);
            let _e631 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_154), (&param_155));
            let _e633 = areaLobe;
            let _e634 = areaDensity;
            local_19 = (((_e623 / 3.1415927f) * _e631) * min((_e633 / max(_e634, 0.000000001f)), 1.5f));
        } else {
            local_19 = 0f;
        }
        let _e639 = local_19;
        areaInLobe = _e639;
        let _e640 = areaInLobe;
        let _e641 = areaFilled;
        let _e642 = areaRough;
        areaFilled = mix(_e640, _e641, _e642);
    }
    let _e644 = vh;
    schlick = pow((1f - _e644), 5f);
    let _e647 = schlick;
    let _e652 = (*base_3);
    let _e653 = schlick;
    let _e656 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e647)))), mix(_e652, vec3<f32>(1f, 1f, 1f), vec3(_e653)), vec3(_e656));
    let _e659 = areaFresnel;
    let _e660 = (*highlight);
    let _e661 = areaFilled;
    let _e664 = (*solidAngle);
    return (_e659 * (((_e660 * _e661) * 3.1415927f) / max(_e664, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_20: f32;
    var local_21: f32;
    var smokeAfter: f32;
    var local_22: f32;

    let _e365 = (*at_8);
    (*at_8) = clamp(_e365, 0f, 8f);
    let _e367 = (*at_8);
    k_4 = min(i32(_e367), 7i);
    let _e370 = k_4;
    if (_e370 == 0i) {
        local_20 = 0f;
    } else {
        let _e372 = k_4;
        if (_e372 <= 4i) {
            let _e374 = k_4;
            let _e377 = (*smokeNear)[(_e374 - 1i)];
            local_21 = _e377;
        } else {
            let _e378 = k_4;
            let _e381 = (*smokeFar)[(_e378 - 5i)];
            local_21 = _e381;
        }
        let _e382 = local_21;
        local_20 = _e382;
    }
    let _e383 = local_20;
    before_2 = _e383;
    let _e384 = k_4;
    if (_e384 < 4i) {
        let _e386 = k_4;
        let _e388 = (*smokeNear)[_e386];
        local_22 = _e388;
    } else {
        let _e389 = k_4;
        let _e392 = (*smokeFar)[(_e389 - 4i)];
        local_22 = _e392;
    }
    let _e393 = local_22;
    smokeAfter = _e393;
    let _e394 = before_2;
    let _e395 = smokeAfter;
    let _e396 = (*at_8);
    let _e397 = k_4;
    return exp(-(mix(_e394, _e395, (_e396 - f32(_e397)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e357 = (*index_2);
    let _e359 = (*index_2);
    let _e363 = textureLoad(localLightDataTexture, vec2<i32>((_e357 & 255i), (_e359 >> u32(8i))), 0i);
    return _e363;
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
    var phi_2803_: bool;
    var phi_2822_: bool;

    let _e384 = unnamed_1.localLights[1i][3u];
    let _e386 = (*i_7);
    let _e390 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e384) + (3i * (_e386 - i32(_e390))));
    let _e395 = (*ray_1);
    let _e397 = smokeMore;
    param_156 = (_e397 + 1i);
    let _e399 = lightTexel_u0028_i1_u003b((&param_156));
    let _e402 = smokeMore;
    param_157 = (_e402 + 2i);
    let _e404 = lightTexel_u0028_i1_u003b((&param_157));
    at_9 = ((length(_e395) - _e399.w) * _e404.w);
    let _e407 = at_9;
    if (_e407 <= 0f) {
        return 1f;
    }
    let _e409 = (*ray_1);
    let _e411 = (*ray_1)[0u];
    let _e414 = (*ray_1)[1u];
    let _e418 = (*ray_1)[2u];
    o_1 = (_e409 / vec3(max(((abs(_e411) + abs(_e414)) + abs(_e418)), 0.000000001f)));
    let _e425 = o_1[2u];
    if (_e425 >= 0f) {
        let _e427 = o_1;
        local_23 = _e427.xy;
    } else {
        let _e429 = o_1;
        let _e435 = o_1[0u];
        let _e439 = o_1[1u];
        local_23 = ((vec2(1f) - abs(_e429.yx)) * vec2<f32>(select(-1f, 1f, (_e435 >= 0f)), select(-1f, 1f, (_e439 >= 0f))));
    }
    let _e444 = local_23;
    q_2 = _e444;
    let _e445 = q_2;
    uv_4 = ((((_e445 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e452 = uv_4;
    first_1 = floor(_e452);
    let _e454 = uv_4;
    let _e455 = first_1;
    f_4 = (_e454 - _e455);
    let _e460 = unnamed_1.smokeMap[3i][0u];
    let _e462 = (*smokeSlot);
    let _e475 = unnamed_1.smokeMap[3i][1u];
    let _e477 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e460) + (128i * (_e462 - (i32(floor((f32(_e462) / f32(2i)))) * 2i)))), (i32(_e475) + (64i * (_e477 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e482 = n_11;
        if (_e482 < 4i) {
            let _e484 = n_11;
            let _e486 = n_11;
            smokeStep = vec2<i32>((_e484 & 1i), (_e486 >> u32(1i)));
            let _e490 = first_1;
            let _e492 = smokeStep;
            texel_2 = (vec2<i32>(_e490) + _e492);
            let _e495 = smokeStep[0u];
            if (_e495 == 1i) {
                let _e498 = f_4[0u];
                local_24 = _e498;
            } else {
                let _e500 = f_4[0u];
                local_24 = (1f - _e500);
            }
            let _e502 = local_24;
            let _e504 = smokeStep[1u];
            if (_e504 == 1i) {
                let _e507 = f_4[1u];
                local_25 = _e507;
            } else {
                let _e509 = f_4[1u];
                local_25 = (1f - _e509);
            }
            let _e511 = local_25;
            share_1 = (_e502 * _e511);
            let _e514 = texel_2[0u];
            let _e515 = (_e514 < 0i);
            phi_2803_ = _e515;
            if !(_e515) {
                let _e518 = texel_2[0u];
                phi_2803_ = (_e518 > 63i);
            }
            let _e521 = phi_2803_;
            if _e521 {
                let _e523 = texel_2[0u];
                let _e526 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e523, 0i, 63i), (63i - _e526));
            }
            let _e530 = texel_2[1u];
            let _e531 = (_e530 < 0i);
            phi_2822_ = _e531;
            if !(_e531) {
                let _e534 = texel_2[1u];
                phi_2822_ = (_e534 > 63i);
            }
            let _e537 = phi_2822_;
            if _e537 {
                let _e539 = texel_2[0u];
                let _e542 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e539), clamp(_e542, 0i, 63i));
            }
            let _e545 = origin_1;
            let _e546 = texel_2;
            texel_2 = (_e545 + (clamp(_e546, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e550 = share_1;
            let _e551 = texel_2;
            let _e552 = textureLoad(localLightDataTexture, _e551, 0i);
            let _e554 = smokeNear_1;
            smokeNear_1 = (_e554 + (_e552 * _e550));
            let _e556 = share_1;
            let _e557 = texel_2;
            let _e559 = textureLoad(localLightDataTexture, (_e557 + vec2<i32>(1i, 0i)), 0i);
            let _e561 = smokeFar_1;
            smokeFar_1 = (_e561 + (_e559 * _e556));
            continue;
        } else {
            break;
        }
        continuing {
            let _e563 = n_11;
            n_11 = (_e563 + 1i);
        }
    }
    let _e565 = smokeNear_1;
    param_158 = _e565;
    let _e566 = smokeFar_1;
    param_159 = _e566;
    let _e567 = at_9;
    param_160 = _e567;
    let _e568 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_158), (&param_159), (&param_160));
    return _e568;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_26: f32;

    let _e358 = (*gap_3);
    if (_e358 <= 0f) {
        local_26 = 1f;
    } else {
        let _e360 = (*gap_3);
        let _e362 = lightDepth;
        local_26 = exp((-(_e360) / max(_e362, 0.000001f)));
    }
    let _e366 = local_26;
    return _e366;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e356 = lightDepth;
    return (_e356 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;

    let _e365 = unnamed_1.localLights[0i][0u];
    let _e368 = (*tile_1);
    at_10 = ((4i * i32(_e365)) + (4i * _e368));
    let _e371 = at_10;
    param_161 = _e371;
    let _e372 = lightTexel_u0028_i1_u003b((&param_161));
    let _e373 = at_10;
    param_162 = (_e373 + 1i);
    let _e375 = lightTexel_u0028_i1_u003b((&param_162));
    let _e376 = at_10;
    param_163 = (_e376 + 2i);
    let _e378 = lightTexel_u0028_i1_u003b((&param_163));
    let _e379 = at_10;
    param_164 = (_e379 + 3i);
    let _e381 = lightTexel_u0028_i1_u003b((&param_164));
    return mat4x4<f32>(vec4<f32>(_e372.x, _e372.y, _e372.z, _e372.w), vec4<f32>(_e375.x, _e375.y, _e375.z, _e375.w), vec4<f32>(_e378.x, _e378.y, _e378.z, _e378.w), vec4<f32>(_e381.x, _e381.y, _e381.z, _e381.w));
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
    var phi_4369_: bool;
    var phi_4380_: bool;

    let _e405 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e405));
    let _e409 = size_4[0u];
    tile_2 = vec2((_e409 / 6f));
    let _e412 = (*setting);
    slot = (i32(_e412) - 1i);
    let _e416 = size_4[1u];
    let _e418 = tile_2[1u];
    rows = i32(((_e416 / _e418) + 0.5f));
    let _e422 = (*distanceToLight);
    let _e425 = tile_2[0u];
    footprint = ((2f * _e422) / _e425);
    let _e427 = (*shadowSpread);
    let _e428 = footprint;
    footprint = (_e428 * _e427);
    let _e430 = surfaceNormal;
    param_165 = _e430;
    param_166 = vec3<f32>(0f, 1f, 0f);
    let _e431 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    normal = _e431;
    let _e432 = normal;
    let _e433 = (*l_1);
    nl_1 = dot(_e432, _e433);
    let _e435 = nl_1;
    if (_e435 < 0f) {
        let _e437 = normal;
        normal = -(_e437);
    }
    let _e439 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e439 > 1f));
    let _e442 = world;
    let _e443 = shadowOffset;
    let _e445 = footprint;
    let _e446 = normal;
    let _e447 = nl_1;
    let _e448 = nl_1;
    let _e454 = towardLight;
    let _e455 = (*l_1);
    receiver = ((_e442 + _e443) + (((_e446 * sqrt(max(0f, (1f - (_e447 * _e448))))) + (_e455 * _e454)) * _e445));
    let _e460 = (*spot_2);
    if _e460 {
        local_27 = 0i;
    } else {
        let _e461 = receiver;
        let _e462 = (*position);
        param_167 = (_e461 - _e462);
        let _e464 = pointFace_u0028_vf3_u003b((&param_167));
        local_27 = _e464;
    }
    let _e465 = local_27;
    face_3 = _e465;
    let _e466 = slot;
    let _e467 = rows;
    let _e469 = face_3;
    let _e471 = slot;
    let _e472 = rows;
    cell_2 = vec2<i32>(((_e466 / _e467) + _e469), (_e471 - (i32(floor((f32(_e471) / f32(_e472)))) * _e472)));
    let _e482 = cell_2[1u];
    let _e485 = cell_2[0u];
    param_168 = ((6i * _e482) + _e485);
    let _e487 = localShadowMatrix_u0028_i1_u003b((&param_168));
    let _e488 = receiver;
    clip_3 = (_e487 * vec4<f32>(_e488.x, _e488.y, _e488.z, 1f));
    let _e495 = clip_3[3u];
    if (_e495 <= 0f) {
        return 1f;
    }
    let _e497 = clip_3;
    let _e500 = clip_3[3u];
    p_5 = (_e497.xyz / vec3(_e500));
    let _e504 = p_5[2u];
    let _e505 = (_e504 < 0f);
    phi_4369_ = _e505;
    if !(_e505) {
        let _e508 = p_5[2u];
        phi_4369_ = (_e508 > 1f);
    }
    let _e511 = phi_4369_;
    phi_4380_ = _e511;
    if !(_e511) {
        let _e513 = p_5;
        phi_4380_ = any((abs(_e513.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e519 = phi_4380_;
    if _e519 {
        return 1f;
    }
    let _e520 = p_5;
    uv_5 = ((_e520.xy * 0.5f) + vec2(0.5f));
    let _e526 = uv_5[1u];
    uv_5[1u] = (1f - _e526);
    let _e529 = uv_5;
    let _e530 = tile_2;
    texel_3 = ((_e529 * _e530) - vec2(0.5f));
    let _e534 = texel_3;
    first_2 = (floor(_e534) + vec2(0.5f));
    let _e538 = tile_2;
    let _e539 = cell_2;
    origin_2 = (_e538 * vec2<f32>(_e539));
    let _e542 = origin_2;
    let _e543 = first_2;
    let _e544 = tile_2;
    let _e549 = size_4;
    lo_4 = ((_e542 + clamp(_e543, vec2<f32>(0.5f, 0.5f), (_e544 - vec2(0.5f)))) / _e549);
    let _e551 = origin_2;
    let _e552 = first_2;
    let _e555 = tile_2;
    let _e560 = size_4;
    hi_4 = ((_e551 + clamp((_e552 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e555 - vec2(0.5f)))) / _e560);
    let _e562 = texel_3;
    f_5 = fract(_e562);
    let _e565 = p_5[2u];
    z = (_e565 - 0.0000005f);
    let _e567 = lo_4;
    let _e568 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e567, 0f);
    let _e571 = hi_4[0u];
    let _e573 = lo_4[1u];
    let _e575 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e571, _e573), 0f);
    let _e578 = lo_4[0u];
    let _e580 = hi_4[1u];
    let _e582 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e578, _e580), 0f);
    let _e584 = hi_4;
    let _e585 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e584, 0f);
    storedDepth = vec4<f32>(_e568.x, _e575.x, _e582.x, _e585.x);
    let _e588 = entersSurface_u0028_();
    lightEnters = _e588;
    let _e589 = lightEnters;
    if _e589 {
        let _e591 = cell_2[1u];
        let _e594 = cell_2[0u];
        param_169 = ((6i * _e591) + _e594);
        let _e596 = localShadowMatrix_u0028_i1_u003b((&param_169));
        m = _e596;
        let _e599 = m[0][2u];
        let _e602 = m[1][2u];
        let _e605 = m[2][2u];
        alongZ = vec3<f32>(_e599, _e602, _e605);
        let _e609 = m[0][3u];
        let _e612 = m[1][3u];
        let _e615 = m[2][3u];
        alongW = vec3<f32>(_e609, _e612, _e615);
        let _e617 = alongZ;
        let _e618 = alongW;
        let _e620 = alongW;
        let _e621 = alongW;
        slope = (dot(_e617, _e618) / dot(_e620, _e621));
        let _e626 = m[3][2u];
        let _e627 = slope;
        let _e630 = m[3][3u];
        start_2 = (_e626 - (_e627 * _e630));
        let _e634 = clip_3[3u];
        let _e635 = start_2;
        let _e636 = storedDepth;
        let _e637 = slope;
        gap_4 = (vec4(_e634) - (vec4(_e635) / min((_e636 - vec4(_e637)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e646 = gap_4[0u];
        param_170 = _e646;
        let _e647 = pastOccluder_u0028_f1_u003b((&param_170));
        a_4 = _e647;
        let _e649 = gap_4[1u];
        param_171 = _e649;
        let _e650 = pastOccluder_u0028_f1_u003b((&param_171));
        b_3 = _e650;
        let _e652 = gap_4[2u];
        param_172 = _e652;
        let _e653 = pastOccluder_u0028_f1_u003b((&param_172));
        c_7 = _e653;
        let _e655 = gap_4[3u];
        param_173 = _e655;
        let _e656 = pastOccluder_u0028_f1_u003b((&param_173));
        d_9 = _e656;
    } else {
        let _e657 = z;
        let _e659 = storedDepth[0u];
        a_4 = step(_e657, _e659);
        let _e661 = z;
        let _e663 = storedDepth[1u];
        b_3 = step(_e661, _e663);
        let _e665 = z;
        let _e667 = storedDepth[2u];
        c_7 = step(_e665, _e667);
        let _e669 = z;
        let _e671 = storedDepth[3u];
        d_9 = step(_e669, _e671);
    }
    let _e673 = a_4;
    let _e674 = b_3;
    let _e676 = f_5[0u];
    let _e678 = c_7;
    let _e679 = d_9;
    let _e681 = f_5[0u];
    let _e684 = f_5[1u];
    let _e686 = (*setting);
    return mix(mix(mix(_e673, _e674, _e676), mix(_e678, _e679, _e681), _e684), 1f, fract(_e686));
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

    let _e380 = (*v_6);
    let _e381 = (*l_2);
    param_174 = (_e380 + _e381);
    let _e383 = (*n_12);
    param_175 = _e383;
    let _e384 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    h_4 = _e384;
    let _e385 = (*n_12);
    let _e386 = (*l_2);
    nl_2 = clamp(dot(_e385, _e386), 0f, 1f);
    let _e389 = (*n_12);
    let _e390 = (*v_6);
    nv_2 = clamp(dot(_e389, _e390), 0f, 1f);
    let _e393 = (*n_12);
    let _e394 = h_4;
    nh_1 = clamp(dot(_e393, _e394), 0f, 1f);
    let _e397 = (*v_6);
    let _e398 = h_4;
    vh_1 = clamp(dot(_e397, _e398), 0f, 1f);
    let _e401 = (*roughness_6);
    let _e402 = (*roughness_6);
    alpha = (_e401 * _e402);
    let _e404 = alpha;
    let _e405 = alpha;
    a2_1 = (_e404 * _e405);
    let _e407 = nh_1;
    let _e408 = nh_1;
    let _e411 = a2_1;
    let _e412 = nh_1;
    let _e414 = nh_1;
    f_6 = ((1f - (_e407 * _e408)) + ((_e411 * _e412) * _e414));
    let _e417 = a2_1;
    let _e418 = f_6;
    let _e420 = f_6;
    distribution = (_e417 / ((3.1415927f * _e418) * _e420));
    let _e423 = nl_2;
    let _e424 = nv_2;
    let _e425 = nv_2;
    let _e427 = a2_1;
    let _e430 = a2_1;
    let _e434 = nv_2;
    let _e435 = nl_2;
    let _e436 = nl_2;
    let _e438 = a2_1;
    let _e441 = a2_1;
    smith_1 = ((_e423 * sqrt((((_e424 * _e425) * (1f - _e427)) + _e430))) + (_e434 * sqrt((((_e435 * _e436) * (1f - _e438)) + _e441))));
    let _e446 = smith_1;
    if (_e446 > 0f) {
        let _e448 = (*highlight_1);
        let _e449 = distribution;
        let _e451 = smith_1;
        local_28 = ((_e448 * _e449) * (0.5f / _e451));
    } else {
        local_28 = 0f;
    }
    let _e454 = local_28;
    specular = _e454;
    let _e455 = vh_1;
    schlick_1 = pow((1f - _e455), 5f);
    let _e458 = (*base_4);
    let _e461 = specular;
    let _e463 = schlick_1;
    dielectric = mix((_e458 / vec3(3.1415927f)), vec3(_e461), vec3((1f * (0.04f + (0.96f * _e463)))));
    let _e469 = (*base_4);
    let _e470 = schlick_1;
    let _e473 = specular;
    metal = (mix(_e469, vec3<f32>(1f, 1f, 1f), vec3(_e470)) * _e473);
    let _e475 = nl_2;
    let _e477 = dielectric;
    let _e478 = metal;
    let _e479 = (*metallic_3);
    return (mix(_e477, _e478, vec3(_e479)) * (3.1415927f * _e475));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e360 = (*scatter)[0u];
    let _e362 = (*scatter)[1u];
    let _e364 = (*scatter)[2u];
    mostScatter = max(_e360, max(_e362, _e364));
    let _e367 = (*shadow_1);
    let _e370 = mostScatter;
    let _e371 = (*scatter);
    return pow(vec3(max(_e367, 0.00001f)), clamp((vec3(_e370) / max(_e371, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e378 = (*v_7);
    let _e379 = (*l_3);
    param_176 = (_e378 + _e379);
    let _e381 = (*n_13);
    param_177 = _e381;
    let _e382 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    h_5 = _e382;
    let _e383 = (*n_13);
    let _e384 = (*l_3);
    let _e387 = (*smoothNormal);
    let _e388 = (*l_3);
    let _e391 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e383, _e384)), vec3(dot(_e387, _e388)), min((_e391 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e395 = facing_1;
    let _e396 = (*scatter_1);
    let _e398 = (*scatter_1);
    wrapLight = clamp(((_e395 + _e396) / (vec3(1f) + _e398)), vec3(0f), vec3(1f));
    let _e405 = wrapLight;
    let _e407 = (*scatter_1);
    let _e411 = (*scatter_1);
    let _e415 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e405, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e407)) * (vec3(2f) + _e411)) / (vec3(2f) + (_e415 * 2f)));
    let _e420 = (*v_7);
    let _e421 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e420, _e421), 0f, 1f)), 5f))));
    let _e429 = (*base_5);
    let _e430 = fresnel;
    let _e433 = wrapDiffuse;
    param_178 = vec3<f32>(0f, 0f, 0f);
    param_179 = 0f;
    let _e435 = (*roughness_7);
    param_180 = _e435;
    let _e436 = (*highlight_2);
    param_181 = _e436;
    let _e437 = (*n_13);
    param_182 = _e437;
    let _e438 = (*v_7);
    param_183 = _e438;
    let _e439 = (*l_3);
    param_184 = _e439;
    let _e440 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
    return (((_e429 * (1f - _e430)) * _e433) + _e440);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e358 = (*width_1);
    let _e360 = (*offset);
    let _e362 = (*offset);
    let _e364 = (*width_1);
    let _e365 = (*width_1);
    return ((0.3989423f / _e358) * exp((((-0.5f * _e360) * _e362) / (_e364 * _e365))));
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

    let _e392 = (*highlight_3);
    (*highlight_3) = (_e392 * 1f);
    let _e394 = (*t_2);
    let _e395 = (*l_4);
    sinL = clamp(dot(_e394, _e395), -1f, 1f);
    let _e398 = (*t_2);
    let _e399 = (*v_8);
    sinV = clamp(dot(_e398, _e399), -1f, 1f);
    let _e402 = sinV;
    let _e404 = sinL;
    cosD = cos((0.5f * abs((asin(_e402) - asin(_e404)))));
    let _e410 = (*l_4);
    let _e411 = sinL;
    let _e412 = (*t_2);
    lAcross = (_e410 - (_e412 * _e411));
    let _e415 = (*v_8);
    let _e416 = sinV;
    let _e417 = (*t_2);
    vAcross = (_e415 - (_e417 * _e416));
    let _e420 = lAcross;
    let _e421 = vAcross;
    let _e423 = lAcross;
    let _e424 = lAcross;
    let _e426 = vAcross;
    let _e427 = vAcross;
    cosPhi = (dot(_e420, _e421) * inverseSqrt(((dot(_e423, _e424) * dot(_e426, _e427)) + 0.000001f)));
    let _e433 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e433)), 0f, 1f));
    let _e438 = (*roughness_8);
    let _e439 = (*roughness_8);
    width_2 = max((_e438 * _e439), 0.03f);
    let _e444 = unnamed.drawFiber[1u];
    scaleLean = _e444;
    let _e445 = sinL;
    let _e446 = sinV;
    sinSum = (_e445 + _e446);
    let _e448 = (*v_8);
    let _e449 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e448, _e449))), 0f, 1f))), 5f);
    let _e457 = (*base_6);
    hairPigment = clamp(_e457, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e459 = (*highlight_3);
    let _e460 = sinSum;
    let _e461 = scaleLean;
    let _e464 = width_2;
    param_185 = _e464;
    param_186 = (_e460 + (2f * _e461));
    let _e465 = strandLobe_u0028_f1_u003b_f1_u003b((&param_185), (&param_186));
    let _e468 = cosHalf;
    let _e470 = grazeWeight;
    light_8 = vec3(((((_e459 * _e465) * 0.25f) * _e468) * (0.0465f + (0.9535f * _e470))));
    let _e475 = cosD;
    let _e477 = cosD;
    bentIndex = ((1.19f / _e475) + (0.36f * _e477));
    let _e480 = cosPhi;
    let _e483 = bentIndex;
    let _e486 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e480)) / _e483)) * _e486);
    let _e488 = cosD;
    let _e489 = h_6;
    let _e490 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e488 * sqrt(clamp((1f - (_e489 * _e490)), 0f, 1f)))), 5f))));
    let _e501 = hairPigment;
    let _e502 = h_6;
    let _e503 = h_6;
    let _e505 = bentIndex;
    let _e506 = bentIndex;
    let _e513 = cosD;
    passOnce = pow(_e501, vec3(((0.5f * sqrt(clamp((1f - ((_e502 * _e503) / (_e505 * _e506))), 0f, 1f))) / _e513)));
    let _e519 = unnamed.drawFiber[0u];
    let _e520 = width_2;
    let _e522 = sinSum;
    let _e523 = scaleLean;
    param_187 = (0.5f * _e520);
    param_188 = (_e522 - _e523);
    let _e525 = strandLobe_u0028_f1_u003b_f1_u003b((&param_187), (&param_188));
    let _e527 = cosPhi;
    let _e532 = passIn;
    let _e534 = passIn;
    let _e536 = passOnce;
    let _e538 = light_8;
    light_8 = (_e538 + (_e536 * ((((_e519 * _e525) * exp(((-3.65f * _e527) - 3.98f))) * _e532) * _e534)));
    let _e540 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e540)), 5f))));
    let _e547 = (*highlight_3);
    let _e548 = width_2;
    let _e550 = sinSum;
    let _e551 = scaleLean;
    param_189 = (2f * _e548);
    param_190 = (_e550 - (4f * _e551));
    let _e554 = strandLobe_u0028_f1_u003b_f1_u003b((&param_189), (&param_190));
    let _e556 = cosPhi;
    let _e561 = edge_3;
    let _e563 = edge_3;
    let _e565 = edge_3;
    let _e568 = hairPigment;
    let _e569 = cosD;
    let _e574 = light_8;
    light_8 = (_e574 + (pow(_e568, vec3((0.8f / _e569))) * (((((_e547 * _e554) * exp(((17f * _e556) - 16.78f))) * _e561) * _e563) * (1f - _e565))));
    let _e576 = vAcross;
    param_191 = _e576;
    let _e577 = (*v_8);
    param_192 = _e577;
    let _e578 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_191), (&param_192));
    facing_2 = _e578;
    let _e579 = facing_2;
    let _e580 = (*l_4);
    wrapLight_1 = clamp(((dot(_e579, _e580) + 1f) * 0.25f), 0f, 1f);
    let _e585 = hairPigment;
    pigmentLuma = max(dot(_e585, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e588 = hairPigment;
    let _e590 = wrapLight_1;
    let _e594 = hairPigment;
    let _e595 = pigmentLuma;
    let _e598 = (*shadow_2);
    let _e603 = light_8;
    light_8 = (_e603 + (((sqrt(_e588) * _e590) / vec3(3.1415927f)) * pow((_e594 / vec3(_e595)), vec3((1f - _e598)))));
    let _e605 = light_8;
    return (max(_e605, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e453 = (*i_8);
    let _e456 = unnamed_1.cascadeTexels[_e453];
    texel_4 = _e456;
    let _e459 = unnamed_1.cascadeView[3u];
    count_4 = _e459;
    let _e460 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e460).y);
    let _e466 = unnamed_1.cascadeSettings[1u];
    let _e467 = texel_4;
    let _e468 = size_5;
    let _e471 = size_5;
    radius = max((_e466 / (_e467 * _e468)), (1.5f / _e471));
    let _e474 = (*i_8);
    let _e477 = unnamed_1.cascadeMatrices[_e474];
    m_1 = _e477;
    let _e478 = m_1;
    let _e479 = (*p_6);
    let _e480 = (*n_14);
    let _e481 = texel_4;
    let _e484 = (_e479 + (_e480 * (1.4f * _e481)));
    c_8 = (_e478 * vec4<f32>(_e484.x, _e484.y, _e484.z, 1f));
    let _e490 = m_1;
    let _e491 = (*dpdx_);
    ex = (_e490 * vec4<f32>(_e491.x, _e491.y, _e491.z, 0f)).xyz;
    let _e498 = m_1;
    let _e499 = (*dpdy_);
    ey = (_e498 * vec4<f32>(_e499.x, _e499.y, _e499.z, 0f)).xyz;
    let _e506 = ex;
    ux = (_e506.xy * 0.5f);
    let _e509 = ey;
    uy = (_e509.xy * 0.5f);
    let _e512 = c_8;
    uv_6 = ((_e512.xy * 0.5f) + vec2(0.5f));
    let _e518 = uv_6[1u];
    uv_6[1u] = (1f - _e518);
    let _e522 = ux[1u];
    ux[1u] = -(_e522);
    let _e526 = uy[1u];
    uy[1u] = -(_e526);
    let _e530 = ux[0u];
    let _e532 = uy[1u];
    let _e535 = ux[1u];
    let _e537 = uy[0u];
    det = ((_e530 * _e532) - (_e535 * _e537));
    let _e540 = det;
    if (abs(_e540) > 0.00000000000001f) {
        let _e544 = ex[2u];
        let _e546 = uy[1u];
        let _e549 = ey[2u];
        let _e551 = ux[1u];
        let _e555 = ey[2u];
        let _e557 = ux[0u];
        let _e560 = ex[2u];
        let _e562 = uy[0u];
        let _e566 = det;
        local_29 = (vec2<f32>(((_e544 * _e546) - (_e549 * _e551)), ((_e555 * _e557) - (_e560 * _e562))) / vec2(_e566));
    } else {
        local_29 = vec2<f32>(0f, 0f);
    }
    let _e569 = local_29;
    slope_1 = _e569;
    let _e570 = radius;
    let _e572 = texel_4;
    let _e574 = size_5;
    let _e576 = (*i_8);
    let _e579 = unnamed_1.cascadeDepths[_e576];
    limit_1 = ((((4f * _e570) * _e572) * _e574) / _e579);
    let _e582 = c_8[2u];
    let _e583 = texel_4;
    let _e585 = (*i_8);
    let _e588 = unnamed_1.cascadeDepths[_e585];
    let _e591 = slope_1;
    let _e593 = size_5;
    let _e595 = limit_1;
    z_1 = ((_e582 - ((0.6f * _e583) / _e588)) - min((length(_e591) / _e593), _e595));
    let _e598 = size_5;
    lo_5 = vec2((0.5f / _e598));
    let _e601 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e601);
    v_9 = 0f;
    let _e603 = entersSurface_u0028_();
    lightEnters_1 = _e603;
    let _e604 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e604);
    let _e606 = uv_6;
    let _e607 = offset_1;
    let _e609 = lo_5;
    let _e610 = hi_5;
    q_3 = clamp((_e606 + _e607), _e609, _e610);
    let _e612 = z_1;
    let _e613 = slope_1;
    let _e614 = offset_1;
    let _e616 = limit_1;
    let _e618 = limit_1;
    plane = (_e612 + clamp(dot(_e613, _e614), -(_e616), _e618));
    let _e621 = (*i_8);
    let _e624 = q_3[0u];
    let _e626 = count_4;
    let _e629 = q_3[1u];
    let _e631 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e621) + _e624) / _e626), _e629), 0f);
    d_10 = _e631.x;
    let _e633 = lightEnters_1;
    if _e633 {
        let _e634 = plane;
        let _e635 = d_10;
        let _e637 = (*i_8);
        let _e640 = unnamed_1.cascadeDepths[_e637];
        param_193 = ((_e634 - _e635) * _e640);
        let _e642 = pastOccluder_u0028_f1_u003b((&param_193));
        local_30 = _e642;
    } else {
        let _e643 = plane;
        let _e644 = d_10;
        local_30 = step(_e643, _e644);
    }
    let _e646 = local_30;
    let _e647 = v_9;
    v_9 = (_e647 + _e646);
    let _e649 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e649);
    let _e651 = uv_6;
    let _e652 = offset_2;
    let _e654 = lo_5;
    let _e655 = hi_5;
    q_4 = clamp((_e651 + _e652), _e654, _e655);
    let _e657 = z_1;
    let _e658 = slope_1;
    let _e659 = offset_2;
    let _e661 = limit_1;
    let _e663 = limit_1;
    plane_1 = (_e657 + clamp(dot(_e658, _e659), -(_e661), _e663));
    let _e666 = (*i_8);
    let _e669 = q_4[0u];
    let _e671 = count_4;
    let _e674 = q_4[1u];
    let _e676 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e666) + _e669) / _e671), _e674), 0f);
    d_11 = _e676.x;
    let _e678 = lightEnters_1;
    if _e678 {
        let _e679 = plane_1;
        let _e680 = d_11;
        let _e682 = (*i_8);
        let _e685 = unnamed_1.cascadeDepths[_e682];
        param_194 = ((_e679 - _e680) * _e685);
        let _e687 = pastOccluder_u0028_f1_u003b((&param_194));
        local_31 = _e687;
    } else {
        let _e688 = plane_1;
        let _e689 = d_11;
        local_31 = step(_e688, _e689);
    }
    let _e691 = local_31;
    let _e692 = v_9;
    v_9 = (_e692 + _e691);
    let _e694 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e694);
    let _e696 = uv_6;
    let _e697 = offset_3;
    let _e699 = lo_5;
    let _e700 = hi_5;
    q_5 = clamp((_e696 + _e697), _e699, _e700);
    let _e702 = z_1;
    let _e703 = slope_1;
    let _e704 = offset_3;
    let _e706 = limit_1;
    let _e708 = limit_1;
    plane_2 = (_e702 + clamp(dot(_e703, _e704), -(_e706), _e708));
    let _e711 = (*i_8);
    let _e714 = q_5[0u];
    let _e716 = count_4;
    let _e719 = q_5[1u];
    let _e721 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e711) + _e714) / _e716), _e719), 0f);
    d_12 = _e721.x;
    let _e723 = lightEnters_1;
    if _e723 {
        let _e724 = plane_2;
        let _e725 = d_12;
        let _e727 = (*i_8);
        let _e730 = unnamed_1.cascadeDepths[_e727];
        param_195 = ((_e724 - _e725) * _e730);
        let _e732 = pastOccluder_u0028_f1_u003b((&param_195));
        local_32 = _e732;
    } else {
        let _e733 = plane_2;
        let _e734 = d_12;
        local_32 = step(_e733, _e734);
    }
    let _e736 = local_32;
    let _e737 = v_9;
    v_9 = (_e737 + _e736);
    let _e739 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e739);
    let _e741 = uv_6;
    let _e742 = offset_4;
    let _e744 = lo_5;
    let _e745 = hi_5;
    q_6 = clamp((_e741 + _e742), _e744, _e745);
    let _e747 = z_1;
    let _e748 = slope_1;
    let _e749 = offset_4;
    let _e751 = limit_1;
    let _e753 = limit_1;
    plane_3 = (_e747 + clamp(dot(_e748, _e749), -(_e751), _e753));
    let _e756 = (*i_8);
    let _e759 = q_6[0u];
    let _e761 = count_4;
    let _e764 = q_6[1u];
    let _e766 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e756) + _e759) / _e761), _e764), 0f);
    d_13 = _e766.x;
    let _e768 = lightEnters_1;
    if _e768 {
        let _e769 = plane_3;
        let _e770 = d_13;
        let _e772 = (*i_8);
        let _e775 = unnamed_1.cascadeDepths[_e772];
        param_196 = ((_e769 - _e770) * _e775);
        let _e777 = pastOccluder_u0028_f1_u003b((&param_196));
        local_33 = _e777;
    } else {
        let _e778 = plane_3;
        let _e779 = d_13;
        local_33 = step(_e778, _e779);
    }
    let _e781 = local_33;
    let _e782 = v_9;
    v_9 = (_e782 + _e781);
    let _e784 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e784);
    let _e786 = uv_6;
    let _e787 = offset_5;
    let _e789 = lo_5;
    let _e790 = hi_5;
    q_7 = clamp((_e786 + _e787), _e789, _e790);
    let _e792 = z_1;
    let _e793 = slope_1;
    let _e794 = offset_5;
    let _e796 = limit_1;
    let _e798 = limit_1;
    plane_4 = (_e792 + clamp(dot(_e793, _e794), -(_e796), _e798));
    let _e801 = (*i_8);
    let _e804 = q_7[0u];
    let _e806 = count_4;
    let _e809 = q_7[1u];
    let _e811 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e801) + _e804) / _e806), _e809), 0f);
    d_14 = _e811.x;
    let _e813 = lightEnters_1;
    if _e813 {
        let _e814 = plane_4;
        let _e815 = d_14;
        let _e817 = (*i_8);
        let _e820 = unnamed_1.cascadeDepths[_e817];
        param_197 = ((_e814 - _e815) * _e820);
        let _e822 = pastOccluder_u0028_f1_u003b((&param_197));
        local_34 = _e822;
    } else {
        let _e823 = plane_4;
        let _e824 = d_14;
        local_34 = step(_e823, _e824);
    }
    let _e826 = local_34;
    let _e827 = v_9;
    v_9 = (_e827 + _e826);
    let _e829 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e829);
    let _e831 = uv_6;
    let _e832 = offset_6;
    let _e834 = lo_5;
    let _e835 = hi_5;
    q_8 = clamp((_e831 + _e832), _e834, _e835);
    let _e837 = z_1;
    let _e838 = slope_1;
    let _e839 = offset_6;
    let _e841 = limit_1;
    let _e843 = limit_1;
    plane_5 = (_e837 + clamp(dot(_e838, _e839), -(_e841), _e843));
    let _e846 = (*i_8);
    let _e849 = q_8[0u];
    let _e851 = count_4;
    let _e854 = q_8[1u];
    let _e856 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e846) + _e849) / _e851), _e854), 0f);
    d_15 = _e856.x;
    let _e858 = lightEnters_1;
    if _e858 {
        let _e859 = plane_5;
        let _e860 = d_15;
        let _e862 = (*i_8);
        let _e865 = unnamed_1.cascadeDepths[_e862];
        param_198 = ((_e859 - _e860) * _e865);
        let _e867 = pastOccluder_u0028_f1_u003b((&param_198));
        local_35 = _e867;
    } else {
        let _e868 = plane_5;
        let _e869 = d_15;
        local_35 = step(_e868, _e869);
    }
    let _e871 = local_35;
    let _e872 = v_9;
    v_9 = (_e872 + _e871);
    let _e874 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e874);
    let _e876 = uv_6;
    let _e877 = offset_7;
    let _e879 = lo_5;
    let _e880 = hi_5;
    q_9 = clamp((_e876 + _e877), _e879, _e880);
    let _e882 = z_1;
    let _e883 = slope_1;
    let _e884 = offset_7;
    let _e886 = limit_1;
    let _e888 = limit_1;
    plane_6 = (_e882 + clamp(dot(_e883, _e884), -(_e886), _e888));
    let _e891 = (*i_8);
    let _e894 = q_9[0u];
    let _e896 = count_4;
    let _e899 = q_9[1u];
    let _e901 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e891) + _e894) / _e896), _e899), 0f);
    d_16 = _e901.x;
    let _e903 = lightEnters_1;
    if _e903 {
        let _e904 = plane_6;
        let _e905 = d_16;
        let _e907 = (*i_8);
        let _e910 = unnamed_1.cascadeDepths[_e907];
        param_199 = ((_e904 - _e905) * _e910);
        let _e912 = pastOccluder_u0028_f1_u003b((&param_199));
        local_36 = _e912;
    } else {
        let _e913 = plane_6;
        let _e914 = d_16;
        local_36 = step(_e913, _e914);
    }
    let _e916 = local_36;
    let _e917 = v_9;
    v_9 = (_e917 + _e916);
    let _e919 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e919);
    let _e921 = uv_6;
    let _e922 = offset_8;
    let _e924 = lo_5;
    let _e925 = hi_5;
    q_10 = clamp((_e921 + _e922), _e924, _e925);
    let _e927 = z_1;
    let _e928 = slope_1;
    let _e929 = offset_8;
    let _e931 = limit_1;
    let _e933 = limit_1;
    plane_7 = (_e927 + clamp(dot(_e928, _e929), -(_e931), _e933));
    let _e936 = (*i_8);
    let _e939 = q_10[0u];
    let _e941 = count_4;
    let _e944 = q_10[1u];
    let _e946 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e936) + _e939) / _e941), _e944), 0f);
    d_17 = _e946.x;
    let _e948 = lightEnters_1;
    if _e948 {
        let _e949 = plane_7;
        let _e950 = d_17;
        let _e952 = (*i_8);
        let _e955 = unnamed_1.cascadeDepths[_e952];
        param_200 = ((_e949 - _e950) * _e955);
        let _e957 = pastOccluder_u0028_f1_u003b((&param_200));
        local_37 = _e957;
    } else {
        let _e958 = plane_7;
        let _e959 = d_17;
        local_37 = step(_e958, _e959);
    }
    let _e961 = local_37;
    let _e962 = v_9;
    v_9 = (_e962 + _e961);
    let _e964 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e964);
    let _e966 = uv_6;
    let _e967 = offset_9;
    let _e969 = lo_5;
    let _e970 = hi_5;
    q_11 = clamp((_e966 + _e967), _e969, _e970);
    let _e972 = z_1;
    let _e973 = slope_1;
    let _e974 = offset_9;
    let _e976 = limit_1;
    let _e978 = limit_1;
    plane_8 = (_e972 + clamp(dot(_e973, _e974), -(_e976), _e978));
    let _e981 = (*i_8);
    let _e984 = q_11[0u];
    let _e986 = count_4;
    let _e989 = q_11[1u];
    let _e991 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e981) + _e984) / _e986), _e989), 0f);
    d_18 = _e991.x;
    let _e993 = lightEnters_1;
    if _e993 {
        let _e994 = plane_8;
        let _e995 = d_18;
        let _e997 = (*i_8);
        let _e1000 = unnamed_1.cascadeDepths[_e997];
        param_201 = ((_e994 - _e995) * _e1000);
        let _e1002 = pastOccluder_u0028_f1_u003b((&param_201));
        local_38 = _e1002;
    } else {
        let _e1003 = plane_8;
        let _e1004 = d_18;
        local_38 = step(_e1003, _e1004);
    }
    let _e1006 = local_38;
    let _e1007 = v_9;
    v_9 = (_e1007 + _e1006);
    let _e1009 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1009);
    let _e1011 = uv_6;
    let _e1012 = offset_10;
    let _e1014 = lo_5;
    let _e1015 = hi_5;
    q_12 = clamp((_e1011 + _e1012), _e1014, _e1015);
    let _e1017 = z_1;
    let _e1018 = slope_1;
    let _e1019 = offset_10;
    let _e1021 = limit_1;
    let _e1023 = limit_1;
    plane_9 = (_e1017 + clamp(dot(_e1018, _e1019), -(_e1021), _e1023));
    let _e1026 = (*i_8);
    let _e1029 = q_12[0u];
    let _e1031 = count_4;
    let _e1034 = q_12[1u];
    let _e1036 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1026) + _e1029) / _e1031), _e1034), 0f);
    d_19 = _e1036.x;
    let _e1038 = lightEnters_1;
    if _e1038 {
        let _e1039 = plane_9;
        let _e1040 = d_19;
        let _e1042 = (*i_8);
        let _e1045 = unnamed_1.cascadeDepths[_e1042];
        param_202 = ((_e1039 - _e1040) * _e1045);
        let _e1047 = pastOccluder_u0028_f1_u003b((&param_202));
        local_39 = _e1047;
    } else {
        let _e1048 = plane_9;
        let _e1049 = d_19;
        local_39 = step(_e1048, _e1049);
    }
    let _e1051 = local_39;
    let _e1052 = v_9;
    v_9 = (_e1052 + _e1051);
    let _e1054 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1054);
    let _e1056 = uv_6;
    let _e1057 = offset_11;
    let _e1059 = lo_5;
    let _e1060 = hi_5;
    q_13 = clamp((_e1056 + _e1057), _e1059, _e1060);
    let _e1062 = z_1;
    let _e1063 = slope_1;
    let _e1064 = offset_11;
    let _e1066 = limit_1;
    let _e1068 = limit_1;
    plane_10 = (_e1062 + clamp(dot(_e1063, _e1064), -(_e1066), _e1068));
    let _e1071 = (*i_8);
    let _e1074 = q_13[0u];
    let _e1076 = count_4;
    let _e1079 = q_13[1u];
    let _e1081 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1071) + _e1074) / _e1076), _e1079), 0f);
    d_20 = _e1081.x;
    let _e1083 = lightEnters_1;
    if _e1083 {
        let _e1084 = plane_10;
        let _e1085 = d_20;
        let _e1087 = (*i_8);
        let _e1090 = unnamed_1.cascadeDepths[_e1087];
        param_203 = ((_e1084 - _e1085) * _e1090);
        let _e1092 = pastOccluder_u0028_f1_u003b((&param_203));
        local_40 = _e1092;
    } else {
        let _e1093 = plane_10;
        let _e1094 = d_20;
        local_40 = step(_e1093, _e1094);
    }
    let _e1096 = local_40;
    let _e1097 = v_9;
    v_9 = (_e1097 + _e1096);
    let _e1099 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1099);
    let _e1101 = uv_6;
    let _e1102 = offset_12;
    let _e1104 = lo_5;
    let _e1105 = hi_5;
    q_14 = clamp((_e1101 + _e1102), _e1104, _e1105);
    let _e1107 = z_1;
    let _e1108 = slope_1;
    let _e1109 = offset_12;
    let _e1111 = limit_1;
    let _e1113 = limit_1;
    plane_11 = (_e1107 + clamp(dot(_e1108, _e1109), -(_e1111), _e1113));
    let _e1116 = (*i_8);
    let _e1119 = q_14[0u];
    let _e1121 = count_4;
    let _e1124 = q_14[1u];
    let _e1126 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1116) + _e1119) / _e1121), _e1124), 0f);
    d_21 = _e1126.x;
    let _e1128 = lightEnters_1;
    if _e1128 {
        let _e1129 = plane_11;
        let _e1130 = d_21;
        let _e1132 = (*i_8);
        let _e1135 = unnamed_1.cascadeDepths[_e1132];
        param_204 = ((_e1129 - _e1130) * _e1135);
        let _e1137 = pastOccluder_u0028_f1_u003b((&param_204));
        local_41 = _e1137;
    } else {
        let _e1138 = plane_11;
        let _e1139 = d_21;
        local_41 = step(_e1138, _e1139);
    }
    let _e1141 = local_41;
    let _e1142 = v_9;
    v_9 = (_e1142 + _e1141);
    let _e1144 = v_9;
    return (_e1144 / 12f);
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

    let _e380 = (*p_7);
    let _e382 = unnamed.camera;
    let _e386 = unnamed_1.cascadeView;
    depth = dot((_e380 - _e382.xyz), _e386.xyz);
    let _e391 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e391);
    let _e395 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e395;
    i_9 = 0i;
    loop {
        let _e396 = i_9;
        if (_e396 < 4i) {
            let _e398 = i_9;
            let _e399 = count_5;
            if (_e398 >= _e399) {
                break;
            }
            let _e401 = i_9;
            let _e404 = unnamed_1.cascadeSplits[_e401];
            split = _e404;
            let _e405 = depth;
            let _e406 = split;
            if (_e405 <= _e406) {
                let _e408 = i_9;
                param_205 = _e408;
                let _e409 = (*p_7);
                param_206 = _e409;
                let _e410 = (*n_15);
                param_207 = _e410;
                let _e411 = (*dpdx_1);
                param_208 = _e411;
                let _e412 = (*dpdy_1);
                param_209 = _e412;
                let _e413 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                v_10 = _e413;
                let _e414 = split;
                let _e415 = previous_1;
                let _e419 = unnamed_1.cascadeSettings[0u];
                band = ((_e414 - _e415) * _e419);
                let _e421 = band;
                if (_e421 > 0f) {
                    let _e423 = split;
                    let _e424 = band;
                    let _e426 = split;
                    let _e427 = depth;
                    local_42 = smoothstep((_e423 - _e424), _e426, _e427);
                } else {
                    local_42 = 0f;
                }
                let _e429 = local_42;
                f_7 = _e429;
                let _e430 = f_7;
                if (_e430 > 0f) {
                    let _e432 = v_10;
                    let _e433 = i_9;
                    let _e435 = count_5;
                    if ((_e433 + 1i) < _e435) {
                        let _e437 = i_9;
                        param_210 = (_e437 + 1i);
                        let _e439 = (*p_7);
                        param_211 = _e439;
                        let _e440 = (*n_15);
                        param_212 = _e440;
                        let _e441 = (*dpdx_1);
                        param_213 = _e441;
                        let _e442 = (*dpdy_1);
                        param_214 = _e442;
                        let _e443 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214));
                        local_43 = _e443;
                    } else {
                        local_43 = 1f;
                    }
                    let _e444 = local_43;
                    let _e445 = f_7;
                    v_10 = mix(_e432, _e444, _e445);
                }
                let _e447 = v_10;
                return _e447;
            }
            let _e448 = split;
            previous_1 = _e448;
            continue;
        } else {
            break;
        }
        continuing {
            let _e449 = i_9;
            i_9 = (_e449 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_44: f32;
    var param_215: f32;

    let _e362 = (*uv_7);
    let _e363 = textureSample(shadowMapTexture, shadowMapSampler, _e362);
    d_22 = _e363.x;
    let _e365 = entersSurface_u0028_();
    if _e365 {
        let _e366 = (*z_2);
        let _e367 = d_22;
        let _e369 = (*range_1);
        param_215 = ((_e366 - _e367) * _e369);
        let _e371 = pastOccluder_u0028_f1_u003b((&param_215));
        local_44 = _e371;
    } else {
        let _e372 = (*z_2);
        let _e373 = d_22;
        local_44 = step(_e372, _e373);
    }
    let _e375 = local_44;
    return _e375;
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
    var phi_578_: bool;
    var phi_585_: bool;

    let _e380 = (*p_8);
    let _e382 = (*p_8);
    edge_4 = min(_e380.xy, (vec2(1f) - _e382.xy));
    let _e388 = edge_4[0u];
    let _e390 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e388, _e390));
    let _e393 = fade_1;
    let _e394 = (_e393 == 0f);
    phi_578_ = _e394;
    if !(_e394) {
        let _e397 = (*p_8)[2u];
        phi_578_ = (_e397 < 0f);
    }
    let _e400 = phi_578_;
    phi_585_ = _e400;
    if !(_e400) {
        let _e403 = (*p_8)[2u];
        phi_585_ = (_e403 > 1f);
    }
    let _e406 = phi_585_;
    if _e406 {
        return 1f;
    }
    let _e407 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e407)));
    let _e413 = (*p_8)[2u];
    z_3 = (_e413 - 0.00024f);
    range_2 = 0f;
    let _e418 = unnamed.drawLightProjection[0][2u];
    let _e422 = unnamed.drawLightProjection[1][2u];
    let _e426 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e418, _e422, _e426)), 0.000001f));
    let _e431 = z_3;
    param_216 = _e431;
    let _e432 = (*p_8);
    param_217 = _e432.xy;
    let _e434 = range_2;
    param_218 = _e434;
    let _e435 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    v_11 = _e435;
    let _e436 = d_23;
    a_5 = (_e436 * vec2<f32>(0.53f, 1.23f));
    let _e438 = d_23;
    b_4 = (_e438 * vec2<f32>(1.23f, -0.53f));
    let _e440 = (*p_8);
    let _e442 = a_5;
    let _e444 = z_3;
    param_219 = _e444;
    param_220 = (_e440.xy + _e442);
    let _e445 = range_2;
    param_221 = _e445;
    let _e446 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    let _e447 = (*p_8);
    let _e449 = a_5;
    let _e451 = z_3;
    param_222 = _e451;
    param_223 = (_e447.xy - _e449);
    let _e452 = range_2;
    param_224 = _e452;
    let _e453 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
    let _e455 = v_11;
    v_11 = (_e455 + (_e446 + _e453));
    let _e457 = (*p_8);
    let _e459 = b_4;
    let _e461 = z_3;
    param_225 = _e461;
    param_226 = (_e457.xy + _e459);
    let _e462 = range_2;
    param_227 = _e462;
    let _e463 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_225), (&param_226), (&param_227));
    let _e464 = (*p_8);
    let _e466 = b_4;
    let _e468 = z_3;
    param_228 = _e468;
    param_229 = (_e464.xy - _e466);
    let _e469 = range_2;
    param_230 = _e469;
    let _e470 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_228), (&param_229), (&param_230));
    let _e472 = v_11;
    v_11 = (_e472 + (_e463 + _e470));
    let _e474 = v_11;
    let _e476 = fade_1;
    return mix(1f, (_e474 * 0.2f), _e476);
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
    var phi_2480_: bool;
    var phi_2519_: bool;
    var phi_2530_: bool;

    phi_2480_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e378 = unnamed_1.smokeMap[3i][2u];
        phi_2480_ = (_e378 < 0.5f);
    }
    let _e381 = phi_2480_;
    if _e381 {
        return 1f;
    }
    let _e384 = unnamed_1.smokeMap[2i];
    let _e385 = (*p_9);
    at_11 = dot(_e384, vec4<f32>(_e385.x, _e385.y, _e385.z, 1f));
    let _e393 = unnamed_1.smokeMap[0i];
    let _e394 = (*p_9);
    let _e402 = unnamed_1.smokeMap[1i];
    let _e403 = (*p_9);
    uv_8 = vec2<f32>(dot(_e393, vec4<f32>(_e394.x, _e394.y, _e394.z, 1f)), dot(_e402, vec4<f32>(_e403.x, _e403.y, _e403.z, 1f)));
    let _e410 = at_11;
    let _e411 = (_e410 <= 0f);
    phi_2519_ = _e411;
    if !(_e411) {
        let _e413 = uv_8;
        phi_2519_ = any((_e413 < vec2<f32>(0f, 0f)));
    }
    let _e417 = phi_2519_;
    phi_2530_ = _e417;
    if !(_e417) {
        let _e419 = uv_8;
        let _e423 = unnamed_1.smokeMap[3i][1u];
        phi_2530_ = any((_e419 >= vec2((_e423 - 1f))));
    }
    let _e429 = phi_2530_;
    if _e429 {
        return 1f;
    }
    let _e430 = uv_8;
    a_6 = vec2<i32>(_e430);
    side_4 = vec2<i32>(2i, 1i);
    let _e435 = unnamed_1.smokeMap[3i][0u];
    let _e438 = a_6;
    let _e439 = side_4;
    corner_1 = (vec2<i32>(i32(_e435), 0i) + (_e438 * _e439));
    let _e442 = uv_8;
    let _e443 = a_6;
    f_8 = (_e442 - vec2<f32>(_e443));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e446 = n_16;
        if (_e446 < 4i) {
            let _e448 = n_16;
            let _e450 = n_16;
            smokeStep_1 = vec2<i32>((_e448 & 1i), (_e450 >> u32(1i)));
            let _e454 = corner_1;
            let _e455 = smokeStep_1;
            let _e456 = side_4;
            texel_5 = (_e454 + (_e455 * _e456));
            let _e460 = smokeStep_1[0u];
            if (_e460 == 1i) {
                let _e463 = f_8[0u];
                local_45 = _e463;
            } else {
                let _e465 = f_8[0u];
                local_45 = (1f - _e465);
            }
            let _e467 = local_45;
            let _e469 = smokeStep_1[1u];
            if (_e469 == 1i) {
                let _e472 = f_8[1u];
                local_46 = _e472;
            } else {
                let _e474 = f_8[1u];
                local_46 = (1f - _e474);
            }
            let _e476 = local_46;
            share_2 = (_e467 * _e476);
            let _e478 = share_2;
            let _e479 = texel_5;
            let _e480 = textureLoad(localLightDataTexture, _e479, 0i);
            let _e482 = smokeNear_2;
            smokeNear_2 = (_e482 + (_e480 * _e478));
            let _e484 = share_2;
            let _e485 = texel_5;
            let _e487 = textureLoad(localLightDataTexture, (_e485 + vec2<i32>(1i, 0i)), 0i);
            let _e489 = smokeFar_2;
            smokeFar_2 = (_e489 + (_e487 * _e484));
            continue;
        } else {
            break;
        }
        continuing {
            let _e491 = n_16;
            n_16 = (_e491 + 1i);
        }
    }
    let _e493 = smokeNear_2;
    param_231 = _e493;
    let _e494 = smokeFar_2;
    param_232 = _e494;
    let _e495 = at_11;
    param_233 = _e495;
    let _e496 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_231), (&param_232), (&param_233));
    return _e496;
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
    var phi_2216_: bool;
    var phi_2223_: bool;
    var phi_2230_: bool;

    phi_2216_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e372 = (*layer_4)[1u];
        phi_2216_ = (_e372 <= 0f);
    }
    let _e375 = phi_2216_;
    phi_2223_ = _e375;
    if !(_e375) {
        let _e378 = (*map)[3u];
        phi_2223_ = (_e378 <= 0f);
    }
    let _e381 = phi_2223_;
    phi_2230_ = _e381;
    if !(_e381) {
        let _e384 = (*l_5)[1u];
        phi_2230_ = (_e384 <= 0.01f);
    }
    let _e387 = phi_2230_;
    if _e387 {
        return 1f;
    }
    let _e389 = (*p_10)[1u];
    let _e391 = (*layer_4)[0u];
    let _e394 = (*layer_4)[1u];
    h_7 = max(((_e389 - _e391) / _e394), 0f);
    let _e397 = h_7;
    if (_e397 >= 1f) {
        return 1f;
    }
    let _e399 = (*p_10);
    let _e401 = (*l_5);
    let _e404 = (*layer_4)[0u];
    let _e406 = (*p_10)[1u];
    let _e409 = (*l_5)[1u];
    let _e413 = (*layer_4);
    let _e417 = (*map)[0u];
    at_12 = ((((_e399.xz + (_e401.xz * ((_e404 - _e406) / _e409))) - _e413.zw) * _e417) - vec2(0.5f));
    let _e421 = at_12;
    side_5 = abs(((_e421 / vec2(127.5f)) - vec2(1f)));
    let _e428 = side_5[0u];
    let _e430 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e428, _e430)));
    let _e435 = (*map)[2u];
    light_9 = _e435;
    let _e436 = inside_5;
    if (_e436 > 0f) {
        let _e438 = at_12;
        let _e441 = (*map)[1u];
        texel_6 = (vec2<i32>(_e438) + vec2<i32>(i32(_e441), 0i));
        let _e445 = at_12;
        f_9 = fract(_e445);
        let _e447 = texel_6;
        let _e448 = textureLoad(localLightDataTexture, _e447, 0i);
        let _e449 = texel_6;
        let _e451 = textureLoad(localLightDataTexture, (_e449 + vec2<i32>(1i, 0i)), 0i);
        let _e453 = f_9[0u];
        let _e456 = texel_6;
        let _e458 = textureLoad(localLightDataTexture, (_e456 + vec2<i32>(0i, 1i)), 0i);
        let _e459 = texel_6;
        let _e461 = textureLoad(localLightDataTexture, (_e459 + vec2<i32>(1i, 1i)), 0i);
        let _e463 = f_9[0u];
        let _e467 = f_9[1u];
        depth_1 = mix(mix(_e448, _e451, vec4(_e453)), mix(_e458, _e461, vec4(_e463)), vec4(_e467));
        let _e470 = h_7;
        part_1 = i32((4f * _e470));
        let _e473 = light_9;
        let _e474 = part_1;
        let _e476 = depth_1[_e474];
        let _e477 = part_1;
        if (_e477 < 3i) {
            let _e479 = part_1;
            let _e482 = depth_1[(_e479 + 1i)];
            local_47 = _e482;
        } else {
            local_47 = 0f;
        }
        let _e483 = local_47;
        let _e484 = h_7;
        let _e490 = inside_5;
        light_9 = mix(_e473, exp(-(mix(_e476, _e483, fract((4f * _e484))))), _e490);
    }
    let _e492 = light_9;
    let _e494 = (*map)[3u];
    return mix(1f, _e492, _e494);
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
    var phi_2919_: bool;

    let _e402 = unnamed.sun;
    param_234 = _e402.xyz;
    param_235 = vec3<f32>(0f, 0f, 0f);
    let _e404 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_234), (&param_235));
    l_6 = _e404;
    let _e405 = world;
    param_236 = _e405;
    let _e406 = l_6;
    param_237 = _e406;
    let _e408 = unnamed_1.cloudLayer;
    param_238 = _e408;
    let _e410 = unnamed_1.cloudMap;
    param_239 = _e410;
    let _e411 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_236), (&param_237), (&param_238), (&param_239));
    clouds = _e411;
    let _e412 = world;
    let _e413 = smokeBall;
    let _e417 = smokeBall[3u];
    let _e418 = l_6;
    param_240 = ((_e412 + _e413.xyz) + (_e418 * _e417));
    let _e421 = smokeSun_u0028_vf3_u003b((&param_240));
    let _e422 = clouds;
    clouds = (_e422 * _e421);
    let _e426 = unnamed.drawLayers[2u];
    if (_e426 > 0.5f) {
        let _e428 = clouds;
        return _e428;
    }
    phi_2919_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e432 = unnamed_1.cascadeView[3u];
        phi_2919_ = (_e432 < 0.5f);
    }
    let _e435 = phi_2919_;
    if _e435 {
        let _e437 = unnamed.drawLightProjection;
        let _e438 = world;
        let _e439 = surfaceNormal;
        let _e441 = (_e438 + (_e439 * 0.022f));
        shadowCoord = (_e437 * vec4<f32>(_e441.x, _e441.y, _e441.z, 1f)).xyz;
        let _e448 = shadowCoord;
        let _e452 = ((_e448.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e452.x;
        shadowCoord[1u] = _e452.y;
        let _e457 = entersSurface_u0028_();
        if _e457 {
            let _e459 = unnamed.drawLightProjection;
            let _e460 = world;
            let _e461 = shadowOffset;
            let _e462 = (_e460 + _e461);
            param_241 = (((_e459 * vec4<f32>(_e462.x, _e462.y, _e462.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e471 = visibility_u0028_vf3_u003b((&param_241));
            let _e472 = clouds;
            return (_e471 * _e472);
        }
        let _e474 = (*through);
        if (_e474 > 0f) {
            let _e476 = shadowCoord;
            let _e478 = unnamed.drawLightProjection;
            let _e479 = l_6;
            let _e480 = (*through);
            let _e481 = (_e479 * _e480);
            param_242 = (_e476 + ((_e478 * vec4<f32>(_e481.x, _e481.y, _e481.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e490 = visibility_u0028_vf3_u003b((&param_242));
            let _e491 = clouds;
            return (_e490 * _e491);
        }
        let _e493 = shadowCoord;
        param_243 = _e493;
        let _e494 = visibility_u0028_vf3_u003b((&param_243));
        let _e495 = clouds;
        return (_e494 * _e495);
    }
    let _e497 = (*n_17);
    let _e498 = l_6;
    if (dot(_e497, _e498) < 0f) {
        let _e501 = (*n_17);
        local_48 = -(_e501);
    } else {
        let _e503 = (*n_17);
        local_48 = _e503;
    }
    let _e504 = local_48;
    b_5 = _e504;
    let _e505 = entersSurface_u0028_();
    lightEnters_2 = _e505;
    let _e506 = lightEnters_2;
    if _e506 {
        let _e507 = world;
        let _e508 = shadowOffset;
        param_244 = (_e507 + _e508);
        let _e510 = l_6;
        param_245 = _e510;
        let _e511 = (*dpdx_2);
        param_246 = _e511;
        let _e512 = (*dpdy_2);
        param_247 = _e512;
        let _e513 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_244), (&param_245), (&param_246), (&param_247));
        let _e514 = clouds;
        return (_e513 * _e514);
    }
    let _e516 = (*through);
    if (_e516 > 0f) {
        let _e518 = world;
        let _e519 = l_6;
        let _e520 = (*through);
        param_248 = (_e518 + (_e519 * _e520));
        let _e523 = b_5;
        param_249 = _e523;
        let _e524 = (*dpdx_2);
        param_250 = _e524;
        let _e525 = (*dpdy_2);
        param_251 = _e525;
        let _e526 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_248), (&param_249), (&param_250), (&param_251));
        let _e527 = clouds;
        return (_e526 * _e527);
    }
    let _e529 = world;
    param_252 = _e529;
    let _e530 = b_5;
    param_253 = _e530;
    let _e531 = (*dpdx_2);
    param_254 = _e531;
    let _e532 = (*dpdy_2);
    param_255 = _e532;
    let _e533 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_252), (&param_253), (&param_254), (&param_255));
    let _e534 = clouds;
    return (_e533 * _e534);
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

    let _e378 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e378;
    let _e379 = (*p_11);
    let _e384 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e379.xz / vec2(_e384));
    let _e387 = at_13;
    let _e390 = unnamed_1.snowTracks[0i];
    inside_6 = (_e387 - _e390.xy);
    let _e393 = inside_6;
    let _e394 = side_6;
    let _e395 = inside_6;
    border = min(_e393, (vec2(_e394) - _e395));
    let _e400 = border[0u];
    let _e402 = border[1u];
    if (min(_e400, _e402) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e405 = at_13;
    center_1 = floor(_e405);
    let _e407 = at_13;
    let _e408 = center_1;
    f_10 = (_e407 - _e408);
    let _e411 = f_10[0u];
    let _e415 = f_10[0u];
    let _e419 = f_10[0u];
    let _e422 = f_10[0u];
    let _e424 = f_10[0u];
    let _e428 = f_10[0u];
    let _e431 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e411)) * (1f - _e415)), ((0.5f + _e419) - (_e422 * _e424)), ((0.5f * _e428) * _e431));
    let _e435 = f_10[1u];
    let _e439 = f_10[1u];
    let _e443 = f_10[1u];
    let _e446 = f_10[1u];
    let _e448 = f_10[1u];
    let _e452 = f_10[1u];
    let _e455 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e435)) * (1f - _e439)), ((0.5f + _e443) - (_e446 * _e448)), ((0.5f * _e452) * _e455));
    let _e459 = f_10[0u];
    let _e462 = f_10[0u];
    let _e466 = f_10[0u];
    dx = vec3<f32>((_e459 - 1f), (1f - (2f * _e462)), _e466);
    let _e469 = f_10[1u];
    let _e472 = f_10[1u];
    let _e476 = f_10[1u];
    dz = vec3<f32>((_e469 - 1f), (1f - (2f * _e472)), _e476);
    let _e478 = center_1;
    first_3 = (vec2<i32>(_e478) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e482 = z_4;
        if (_e482 < 3i) {
            x_3 = 0i;
            loop {
                let _e484 = x_3;
                if (_e484 < 3i) {
                    let _e486 = first_3;
                    let _e487 = x_3;
                    let _e488 = z_4;
                    let _e491 = side_6;
                    texel_7 = ((_e486 + vec2<i32>(_e487, _e488)) & vec2((i32(_e491) - 1i)));
                    let _e499 = unnamed_1.snowTracks[1i][1u];
                    let _e502 = texel_7[0u];
                    let _e507 = texel_7[1u];
                    let _e509 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e499) + (_e502 >> u32(1i))), _e507), 0i);
                    pair = _e509;
                    let _e511 = texel_7[0u];
                    if ((_e511 & 1i) == 0i) {
                        let _e514 = pair;
                        local_50 = _e514.xy;
                    } else {
                        let _e516 = pair;
                        local_50 = _e516.zw;
                    }
                    let _e518 = local_50;
                    level_4 = _e518;
                    let _e520 = level_4[1u];
                    let _e522 = (*p_11)[1u];
                    if (abs((_e520 - _e522)) > 0.6f) {
                        continue;
                    }
                    let _e527 = level_4[0u];
                    let _e531 = unnamed_1.snowTracks[1i][0u];
                    let _e534 = x_3;
                    let _e536 = dx[_e534];
                    let _e537 = z_4;
                    let _e539 = wz[_e537];
                    let _e541 = x_3;
                    let _e543 = wx[_e541];
                    let _e544 = z_4;
                    let _e546 = dz[_e544];
                    let _e548 = x_3;
                    let _e550 = wx[_e548];
                    let _e551 = z_4;
                    let _e553 = wz[_e551];
                    let _e557 = track;
                    track = (_e557 + (vec3<f32>((_e536 * _e539), (_e543 * _e546), (_e550 * _e553)) * max((_e527 - _e531), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e559 = x_3;
                    x_3 = (_e559 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e561 = z_4;
            z_4 = (_e561 + 1i);
        }
    }
    let _e566 = unnamed_1.snowTracks[0i][2u];
    let _e567 = track;
    let _e570 = (_e567.xy / vec2(_e566));
    track[0u] = _e570.x;
    track[1u] = _e570.y;
    let _e575 = track;
    let _e576 = side_6;
    let _e579 = border[0u];
    let _e581 = border[1u];
    return (_e575 * smoothstep(2f, (0.1f * _e576), min(_e579, _e581)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e358 = (*p_12);
    a_7 = fract((_e358.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e362 = a_7;
    let _e363 = a_7;
    let _e368 = a_7;
    a_7 = (_e368 + vec3(dot(_e362, (_e363.yzx + vec3(33.33f)))));
    let _e372 = a_7[0u];
    let _e374 = a_7[1u];
    let _e377 = a_7[2u];
    return fract(((_e372 + _e374) * _e377));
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
        let _e372 = layer_5;
        if (_e372 < 2i) {
            let _e374 = (*xz);
            let _e376 = layer_5;
            let _e379 = layer_5;
            p_13 = ((_e374 * 3.1f) + vec2<f32>((f32(_e376) * 17.3f), (f32(_e379) * 7.9f)));
            let _e384 = p_13;
            cell_3 = floor(_e384);
            let _e386 = cell_3;
            let _e387 = layer_5;
            param_266 = (_e386 + vec2((f32(_e387) * 31f)));
            let _e392 = hash21_u0028_vf2_u003b((&param_266));
            seed = _e392;
            let _e393 = cell_3;
            let _e396 = seed;
            let _e397 = cell_3;
            param_267 = (_e397 + vec2(5.7f));
            let _e400 = hash21_u0028_vf2_u003b((&param_267));
            center_2 = ((_e393 + vec2(0.25f)) + (vec2<f32>(_e396, _e400) * 0.5f));
            let _e404 = (*time);
            let _e406 = seed;
            age = fract(((_e404 * 1.1f) + (_e406 * 7.3f)));
            let _e410 = p_13;
            let _e411 = center_2;
            d_24 = (_e410 - _e411);
            let _e413 = d_24;
            r_4 = length(_e413);
            let _e415 = r_4;
            let _e416 = age;
            ring = (_e415 - (_e416 * 0.45f));
            let _e419 = ring;
            let _e422 = ring;
            let _e424 = ring;
            let _e429 = age;
            wave = ((sin((_e419 * 42f)) * exp(((-(_e422) * _e424) * 160f))) * (1f - _e429));
            let _e432 = r_4;
            if (_e432 > 0.0001f) {
                let _e434 = d_24;
                let _e435 = r_4;
                let _e438 = wave;
                local_51 = ((_e434 / vec2(_e435)) * _e438);
            } else {
                local_51 = vec2<f32>(0f, 0f);
            }
            let _e440 = local_51;
            let _e441 = slope_2;
            slope_2 = (_e441 + _e440);
            continue;
        } else {
            break;
        }
        continuing {
            let _e443 = layer_5;
            layer_5 = (_e443 + 1i);
        }
    }
    let _e445 = slope_2;
    return (_e445 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_268: vec2<f32>;
    var param_269: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<f32>;

    let _e363 = (*p_14);
    q_15 = floor(_e363);
    let _e365 = (*p_14);
    f_11 = fract(_e365);
    let _e367 = f_11;
    let _e368 = f_11;
    let _e370 = f_11;
    f_11 = ((_e367 * _e368) * (vec2(3f) - (_e370 * 2f)));
    let _e375 = q_15;
    param_268 = _e375;
    let _e376 = hash21_u0028_vf2_u003b((&param_268));
    let _e377 = q_15;
    param_269 = (_e377 + vec2<f32>(1f, 0f));
    let _e379 = hash21_u0028_vf2_u003b((&param_269));
    let _e381 = f_11[0u];
    let _e383 = q_15;
    param_270 = (_e383 + vec2<f32>(0f, 1f));
    let _e385 = hash21_u0028_vf2_u003b((&param_270));
    let _e386 = q_15;
    param_271 = (_e386 + vec2<f32>(1f, 1f));
    let _e388 = hash21_u0028_vf2_u003b((&param_271));
    let _e390 = f_11[0u];
    let _e393 = f_11[1u];
    return mix(mix(_e376, _e379, _e381), mix(_e385, _e388, _e390), _e393);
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
    var phi_3780_: bool;

    let _e395 = world;
    param_272 = _e395;
    let _e396 = shelterCover_u0028_vf3_u003b((&param_272));
    boxes = _e396;
    let _e397 = boxes;
    cover_2 = _e397;
    let _e401 = unnamed_1.weatherData[0i][0u];
    let _e405 = unnamed_1.weatherData[1i][0u];
    let _e410 = unnamed_1.weatherData[0i][1u];
    let _e415 = unnamed_1.weatherData[20i][3u];
    if ((((_e401 + _e405) + _e410) + _e415) > 0f) {
        let _e418 = boxes;
        let _e419 = world;
        param_273 = _e419;
        let _e420 = (*geometric);
        param_274 = _e420;
        param_275 = 0i;
        let _e421 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_273), (&param_274), (&param_275));
        cover_2 = max(_e418, _e421);
    }
    let _e426 = unnamed_1.weatherData[0i][0u];
    let _e430 = unnamed_1.weatherData[1i][0u];
    let _e431 = cover_2;
    wet = (mix(_e426, _e430, _e431) * 1f);
    let _e435 = (*geometric)[1u];
    up = clamp(_e435, 0f, 1f);
    let _e437 = up;
    level_5 = smoothstep(0.1f, 0.7f, _e437);
    let _e439 = level_5;
    level_5 = (_e439 * 1f);
    snow = 0f;
    let _e441 = level_5;
    let _e442 = (_e441 > 0f);
    phi_3780_ = _e442;
    if _e442 {
        let _e446 = unnamed_1.weatherData[0i][2u];
        let _e450 = unnamed_1.weatherData[1i][1u];
        phi_3780_ = ((_e446 + _e450) > 0f);
    }
    let _e454 = phi_3780_;
    if _e454 {
        let _e458 = unnamed_1.weatherData[0i][2u];
        let _e462 = unnamed_1.weatherData[1i][1u];
        let _e463 = boxes;
        let _e464 = world;
        param_276 = _e464;
        let _e465 = (*geometric);
        param_277 = _e465;
        param_278 = 1i;
        let _e466 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_276), (&param_277), (&param_278));
        snow = mix(_e458, _e462, max(_e463, _e466));
    }
    if false {
        let _e472 = unnamed_1.weatherData[0i][1u];
        let _e473 = cover_2;
        local_52 = (_e472 * (1f - _e473));
    } else {
        local_52 = 0f;
    }
    let _e476 = local_52;
    puddles = _e476;
    let _e480 = unnamed_1.weatherData[20i][3u];
    let _e481 = cover_2;
    rings = (_e480 * (1f - _e481));
    let _e484 = wet;
    let _e485 = snow;
    let _e487 = puddles;
    if (max(max(_e484, _e485), _e487) <= 0f) {
        return;
    }
    let _e490 = world;
    let _e495 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e490.xz / vec2(max(_e495, 0.001f)));
    let _e499 = xz_1;
    param_279 = _e499;
    let _e500 = noise2_u0028_vf2_u003b((&param_279));
    let _e502 = xz_1;
    param_280 = ((_e502 * 2.7f) + vec2(3.1f));
    let _e506 = noise2_u0028_vf2_u003b((&param_280));
    let _e509 = xz_1;
    param_281 = ((_e509 * 7.3f) + vec2(1.7f));
    let _e513 = noise2_u0028_vf2_u003b((&param_281));
    pattern = (((0.62f * _e500) + (0.26f * _e506)) + (0.12f * _e513));
    let _e516 = wet;
    if (_e516 > 0f) {
        let _e518 = wet;
        let _e519 = up;
        let _e523 = pattern;
        w_2 = ((_e518 * (0.45f + (0.55f * _e519))) * (0.85f + (0.3f * _e523)));
        let _e527 = w_2;
        w_2 = clamp(_e527, 0f, 1f);
        let _e529 = w_2;
        let _e531 = (*metallic_4);
        let _e535 = (*base_7);
        (*base_7) = (_e535 * (1f - ((0.5f * _e529) * (1f - _e531))));
        let _e537 = (*roughness_9);
        let _e538 = (*roughness_9);
        let _e540 = w_2;
        (*roughness_9) = mix(_e537, min(_e538, 0.12f), _e540);
    }
    let _e542 = puddles;
    let _e544 = up;
    if ((_e542 > 0f) && (_e544 > 0.9f)) {
        let _e547 = puddles;
        let _e550 = puddles;
        let _e553 = pattern;
        let _e556 = up;
        water = ((smoothstep(((1f - _e547) - 0.04f), ((1f - _e550) + 0.04f), (1f - _e553)) * smoothstep(0.9f, 0.97f, _e556)) * 0f);
        let _e560 = water;
        let _e562 = (*metallic_4);
        let _e566 = (*base_7);
        (*base_7) = (_e566 * (1f - ((0.35f * _e560) * (1f - _e562))));
        let _e568 = (*metallic_4);
        let _e569 = water;
        (*metallic_4) = mix(_e568, 0f, _e569);
        let _e571 = (*roughness_9);
        let _e572 = water;
        (*roughness_9) = mix(_e571, 0.02f, _e572);
        let _e574 = (*ao_2);
        let _e575 = water;
        (*ao_2) = mix(_e574, 1f, _e575);
        let _e577 = rings;
        if (_e577 > 0f) {
            let _e579 = rings;
            let _e580 = world;
            param_282 = _e580.xz;
            let _e584 = unnamed.camera[3u];
            param_283 = _e584;
            let _e585 = ripples_u0028_vf2_u003b_f1_u003b((&param_282), (&param_283));
            local_53 = (_e585 * _e579);
        } else {
            local_53 = vec2<f32>(0f, 0f);
        }
        let _e587 = local_53;
        slope_3 = _e587;
        let _e588 = (*n_18);
        let _e590 = slope_3[0u];
        let _e593 = slope_3[1u];
        let _e597 = water;
        (*n_18) = normalize(mix(_e588, normalize(vec3<f32>(-(_e590), 1f, -(_e593))), vec3(_e597)));
    }
    let _e601 = snow;
    if (_e601 > 0f) {
        let _e606 = unnamed_1.snowTracks[1i][3u];
        if (_e606 > 0.5f) {
            let _e608 = world;
            param_284 = _e608;
            let _e609 = snowTrack_u0028_vf3_u003b((&param_284));
            local_54 = _e609;
        } else {
            local_54 = vec3<f32>(0f, 0f, 0f);
        }
        let _e610 = local_54;
        track_1 = _e610;
        let _e611 = snow;
        let _e615 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e611 * _e615);
        let _e618 = track_1[2u];
        let _e621 = snow;
        snow = (_e621 * (1f - smoothstep(0.75f, 1f, _e618)));
        let _e623 = level_5;
        let _e624 = snow;
        let _e627 = snow;
        let _e630 = pattern;
        let _e633 = world;
        param_285 = (_e633.xz * 9.1f);
        let _e636 = noise2_u0028_vf2_u003b((&param_285));
        lying = ((_e623 * smoothstep(((1f - _e624) - 0.1f), ((1f - _e627) + 0.1f), ((1f - (0.5f * _e630)) - (0.5f * _e636)))) * 1f);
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

    let _e363 = coord;
    let _e364 = dpdx(_e363);
    uvX = _e364;
    let _e365 = coord;
    let _e366 = dpdy(_e365);
    uvY = _e366;
    let _e368 = uvX[0u];
    let _e370 = uvY[1u];
    let _e373 = uvX[1u];
    let _e375 = uvY[0u];
    det_1 = ((_e368 * _e370) - (_e373 * _e375));
    let _e378 = (*dpdy_3);
    let _e380 = uvX[0u];
    let _e382 = (*dpdx_3);
    let _e384 = uvY[0u];
    let _e387 = det_1;
    param_286 = (((_e378 * _e380) - (_e382 * _e384)) * select(1f, -1f, (_e387 < 0f)));
    param_287 = vec3<f32>(0f, 1f, 0f);
    let _e391 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_286), (&param_287));
    return _e391;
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

    let _e371 = world;
    let _e372 = dpdx(_e371);
    dx_1 = _e372;
    let _e373 = world;
    let _e374 = dpdy(_e373);
    dy = _e374;
    let _e375 = coord;
    let _e376 = dpdx(_e375);
    uvX_1 = _e376;
    let _e377 = coord;
    let _e378 = dpdy(_e377);
    uvY_1 = _e378;
    let _e380 = uvX_1[0u];
    let _e382 = uvY_1[1u];
    let _e385 = uvX_1[1u];
    let _e387 = uvY_1[0u];
    det_2 = ((_e380 * _e382) - (_e385 * _e387));
    let _e390 = det_2;
    let _e391 = det_2;
    let _e393 = uvX_1;
    let _e394 = uvX_1;
    let _e397 = uvY_1;
    let _e398 = uvY_1;
    if ((_e390 * _e391) <= ((0.0000000001f * dot(_e393, _e394)) * dot(_e397, _e398))) {
        let _e402 = (*n_19);
        return _e402;
    }
    let _e403 = dx_1;
    let _e405 = uvY_1[1u];
    let _e407 = dy;
    let _e409 = uvX_1[1u];
    let _e412 = det_2;
    du = (((_e403 * _e405) - (_e407 * _e409)) * sign(_e412));
    let _e415 = dy;
    let _e417 = uvX_1[0u];
    let _e419 = dx_1;
    let _e421 = uvY_1[0u];
    let _e424 = det_2;
    dv = (((_e415 * _e417) - (_e419 * _e421)) * sign(_e424));
    let _e427 = du;
    let _e428 = (*n_19);
    let _e429 = (*n_19);
    let _e430 = du;
    tangent = (_e427 - (_e428 * dot(_e429, _e430)));
    let _e434 = tangent;
    let _e435 = tangent;
    let _e437 = du;
    let _e438 = du;
    if (dot(_e434, _e435) <= (0.0000000001f * dot(_e437, _e438))) {
        let _e442 = (*n_19);
        return _e442;
    }
    let _e443 = tangent;
    tangent = normalize(_e443);
    let _e445 = (*n_19);
    let _e446 = tangent;
    bitangent = cross(_e445, _e446);
    let _e448 = bitangent;
    let _e449 = dv;
    handedness = dot(_e448, _e449);
    let _e451 = handedness;
    let _e452 = handedness;
    let _e454 = dv;
    let _e455 = dv;
    if ((_e451 * _e452) <= (0.0000000001f * dot(_e454, _e455))) {
        let _e459 = (*n_19);
        return _e459;
    }
    let _e460 = (*sampleRGB);
    local_55 = ((_e460 * 2f) - vec3(1f));
    let _e466 = unnamed.emissionNormal[3u];
    let _e467 = local_55;
    let _e469 = (_e467.xy * _e466);
    local_55[0u] = _e469.x;
    local_55[1u] = _e469.y;
    let _e474 = tangent;
    let _e476 = local_55[0u];
    let _e478 = bitangent;
    let _e479 = handedness;
    let _e483 = local_55[1u];
    let _e486 = (*n_19);
    let _e488 = local_55[2u];
    param_288 = (((_e474 * _e476) + ((_e478 * sign(_e479)) * _e483)) + (_e486 * _e488));
    let _e491 = (*n_19);
    param_289 = _e491;
    let _e492 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
    return _e492;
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
    var phi_9183_: bool;
    var phi_9239_: bool;
    var phi_9394_: bool;
    var phi_9402_: bool;
    var phi_9414_: bool;
    var phi_9429_: bool;
    var phi_9916_: bool;

    let _e595 = unnamed.baseFactor;
    let _e596 = albedo;
    base_8 = (_e595 * _e596);
    let _e599 = unnamed.emissionNormal;
    emission = _e599.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e601 = surfaceNormal;
    param_290 = _e601;
    param_291 = vec3<f32>(0f, 1f, 0f);
    let _e602 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
    n_20 = _e602;
    let _e603 = cardWorld_1;
    let _e604 = dpdx(_e603);
    dpdx_4 = _e604;
    let _e605 = cardWorld_1;
    let _e606 = dpdy(_e605);
    dpdy_4 = _e606;
    let _e608 = gl_FragCoord_1[2u];
    let _e609 = dpdx(_e608);
    let _e611 = gl_FragCoord_1[2u];
    let _e612 = dpdy(_e611);
    depthSlope_1 = vec2<f32>(_e609, _e612);
    let _e615 = metalRoughOcclusion[3u];
    if (_e615 > 0.5f) {
        let _e617 = mapRegion;
        tile_3 = (_e617.zw * 0.5f);
        let _e620 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e620)));
        let _e625 = mapRegion;
        let _e627 = coord;
        let _e628 = tile_3;
        let _e630 = edge_5;
        let _e631 = edge_5;
        let _e632 = tile_3;
        let _e633 = edge_5;
        uv_9 = (_e625.xy + clamp((_e627 * _e628), _e630, max(_e631, (_e632 - _e633))));
        let _e638 = uv_9;
        let _e639 = textureSample(atlasTexture, atlasSampler, _e638);
        colorMap = _e639;
        let _e640 = colorMap;
        param_292 = _e640.xyz;
        let _e642 = srgbToLinear_u0028_vf3_u003b((&param_292));
        let _e644 = colorMap[3u];
        let _e649 = base_8;
        base_8 = (_e649 * vec4<f32>(_e642.x, _e642.y, _e642.z, _e644));
        let _e651 = uv_9;
        let _e653 = tile_3[0u];
        let _e656 = textureSample(atlasTexture, atlasSampler, (_e651 + vec2<f32>(_e653, 0f)));
        let _e657 = n_20;
        param_293 = _e657;
        param_294 = _e656.xyz;
        let _e659 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
        n_20 = _e659;
        let _e660 = uv_9;
        let _e662 = tile_3[1u];
        let _e665 = textureSample(atlasTexture, atlasSampler, (_e660 + vec2<f32>(0f, _e662)));
        orm = _e665.xyz;
        let _e667 = uv_9;
        let _e668 = tile_3;
        let _e670 = textureSample(atlasTexture, atlasSampler, (_e667 + _e668));
        param_295 = _e670.xyz;
        let _e672 = srgbToLinear_u0028_vf3_u003b((&param_295));
        let _e673 = emission;
        emission = (_e673 * _e672);
    }
    let _e675 = bakedMaterial;
    orm = _e675.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e679 = unnamed.drawFiber[3u];
    isStrand = (_e679 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e681 = isStrand;
    if _e681 {
        let _e684 = unnamed.drawFiber[3u];
        if (_e684 > 1.5f) {
            let _e686 = surfaceNormal;
            param_296 = _e686;
            param_297 = vec3<f32>(0f, 1f, 0f);
            let _e687 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_296), (&param_297));
            local_56 = _e687;
        } else {
            let _e688 = dpdx_4;
            param_298 = _e688;
            let _e689 = dpdy_4;
            param_299 = _e689;
            let _e690 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
            local_56 = _e690;
        }
        let _e691 = local_56;
        strand = _e691;
    }
    let _e693 = unnamed.drawScatter;
    scatter_2 = _e693.xyz;
    let _e696 = metalRoughOcclusion[0u];
    let _e698 = orm[2u];
    metallic_5 = clamp((_e696 * _e698), 0f, 1f);
    let _e702 = metalRoughOcclusion[1u];
    let _e704 = orm[1u];
    roughness_10 = clamp((_e702 * _e704), 0.045f, 1f);
    let _e708 = orm[0u];
    let _e710 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e708, _e710);
    let _e713 = unnamed.drawThin;
    thin = _e713.xyz;
    let _e716 = bakedMaterial[3u];
    let _e717 = thin;
    thin = (_e717 * _e716);
    let _e722 = unnamed_1.weatherData[1i][3u];
    let _e723 = (_e722 > 0f);
    phi_9183_ = _e723;
    if !(_e723) {
        let _e727 = unnamed_1.weatherData[0i];
        let _e730 = unnamed_1.weatherData[0i];
        let _e735 = unnamed_1.weatherData[1i][0u];
        let _e740 = unnamed_1.weatherData[1i][1u];
        phi_9183_ = (((dot(_e727, _e730) + _e735) + _e740) > 0f);
    }
    let _e744 = phi_9183_;
    weather = _e744;
    if NO_WEATHER {
        weather = false;
    }
    let _e745 = weather;
    if _e745 {
        let _e746 = base_8;
        b_6 = _e746.xyz;
        let _e748 = surfaceNormal;
        param_300 = _e748;
        param_301 = vec3<f32>(0f, 1f, 0f);
        let _e749 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
        let _e750 = b_6;
        param_302 = _e750;
        let _e751 = metallic_5;
        param_303 = _e751;
        let _e752 = roughness_10;
        param_304 = _e752;
        let _e753 = ao_3;
        param_305 = _e753;
        let _e754 = n_20;
        param_306 = _e754;
        param_307 = _e749;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307));
        let _e755 = param_302;
        b_6 = _e755;
        let _e756 = param_303;
        metallic_5 = _e756;
        let _e757 = param_304;
        roughness_10 = _e757;
        let _e758 = param_305;
        ao_3 = _e758;
        let _e759 = param_306;
        n_20 = _e759;
        let _e760 = b_6;
        base_8[0u] = _e760.x;
        base_8[1u] = _e760.y;
        base_8[2u] = _e760.z;
    }
    let _e767 = base_8;
    shadedBase = _e767.xyz;
    let _e769 = metallic_5;
    let _e771 = snowCover;
    let _e774 = scatter_2;
    scatter_2 = (_e774 * ((1f - _e769) * (1f - _e771)));
    let _e778 = unnamed.drawScatter[3u];
    let _e779 = (_e778 > 0f);
    phi_9239_ = _e779;
    if _e779 {
        let _e780 = scatter_2;
        phi_9239_ = any((_e780 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e784 = phi_9239_;
    isSoft = _e784;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e785 = surfaceNormal;
    param_308 = _e785;
    let _e786 = n_20;
    param_309 = _e786;
    let _e787 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
    smoothNormal_1 = _e787;
    let _e788 = snowCover;
    if (_e788 > 0.5f) {
        isStrand = false;
    }
    let _e790 = isSoft;
    if _e790 {
        let _e793 = unnamed.drawScatter[3u];
        lightDepth = _e793;
        let _e794 = smoothNormal_1;
        let _e797 = unnamed.drawScatter[3u];
        shadowOffset = (_e794 * _e797);
        let _e800 = unnamed.sun;
        param_310 = _e800.xyz;
        param_311 = vec3<f32>(0f, 0f, 0f);
        let _e802 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_310), (&param_311));
        toSun = _e802;
        let _e803 = smoothNormal_1;
        let _e804 = toSun;
        slant_2 = dot(_e803, _e804);
        let _e806 = slant_2;
        let _e807 = slant_2;
        let _e808 = slant_2;
        lean = (_e806 / ((_e807 * _e808) + 0.03f));
        let _e812 = toSun;
        let _e813 = dpdx_4;
        let _e814 = toSun;
        let _e817 = dpdx_4;
        dpdx_4 = (_e817 - (_e812 * dot(_e813, _e814)));
        let _e819 = toSun;
        let _e820 = dpdy_4;
        let _e821 = toSun;
        let _e824 = dpdy_4;
        dpdy_4 = (_e824 - (_e819 * dot(_e820, _e821)));
        let _e826 = toSun;
        let _e827 = dpdx_4;
        let _e828 = smoothNormal_1;
        let _e831 = lean;
        let _e833 = dpdx_4;
        dpdx_4 = (_e833 - ((_e826 * dot(_e827, _e828)) * _e831));
        let _e835 = toSun;
        let _e836 = dpdy_4;
        let _e837 = smoothNormal_1;
        let _e840 = lean;
        let _e842 = dpdy_4;
        dpdy_4 = (_e842 - ((_e835 * dot(_e836, _e837)) * _e840));
    }
    let _e844 = isStrand;
    if _e844 {
        isSoft = false;
        let _e847 = unnamed.drawFiber[2u];
        lightDepth = _e847;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e848 = metallic_5;
    let _e850 = snowCover;
    let _e853 = thin;
    thin = (_e853 * ((1f - _e848) * (1f - _e850)));
    let _e855 = thin;
    translucent = any((_e855 > vec3<f32>(0f, 0f, 0f)));
    let _e858 = shadedBase;
    let _e859 = thin;
    let _e864 = shadedBase;
    shadedBase = (_e864 / max(vec3<f32>(1f, 1f, 1f), (_e858 * (vec3(1f) + _e859))));
    let _e866 = shadedBase;
    let _e867 = thin;
    farBase = (_e866 * _e867);
    let _e870 = unnamed.camera;
    let _e872 = world;
    param_312 = (_e870.xyz - _e872);
    let _e874 = n_20;
    param_313 = _e874;
    let _e875 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_312), (&param_313));
    v_12 = _e875;
    let _e877 = unnamed.sun;
    param_314 = _e877.xyz;
    param_315 = vec3<f32>(0f, 0f, 0f);
    let _e879 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
    l_7 = _e879;
    let _e880 = isStrand;
    if _e880 {
        let _e883 = unnamed.drawFiber[3u];
        if (_e883 > 1.5f) {
            let _e885 = strand;
            let _e886 = v_12;
            param_316 = (_e885 + (_e886 * 0.5f));
            let _e889 = strand;
            param_317 = _e889;
            let _e890 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
            local_57 = _e890;
        } else {
            let _e891 = v_12;
            let _e892 = strand;
            let _e893 = v_12;
            let _e894 = strand;
            param_318 = (_e891 - (_e892 * dot(_e893, _e894)));
            let _e898 = n_20;
            param_319 = _e898;
            let _e899 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
            local_57 = _e899;
        }
        let _e900 = local_57;
        n_20 = _e900;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9394_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e904 = unnamed_1.cascadeView[3u];
        phi_9394_ = (_e904 < 0.5f);
    }
    let _e907 = phi_9394_;
    phi_9402_ = _e907;
    if !(_e907) {
        let _e909 = n_20;
        let _e910 = l_7;
        phi_9402_ = (dot(_e909, _e910) > 0f);
    }
    let _e914 = phi_9402_;
    let _e915 = translucent;
    let _e917 = isSoft;
    let _e919 = isStrand;
    let _e920 = (((_e914 || _e915) || _e917) || _e919);
    phi_9414_ = _e920;
    if !(_e920) {
        let _e922 = debugView_u0028_();
        phi_9414_ = (_e922 == 9i);
    }
    let _e925 = phi_9414_;
    if _e925 {
        let _e926 = surfaceNormal;
        param_320 = _e926;
        let _e927 = n_20;
        param_321 = _e927;
        let _e928 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
        let _e929 = translucent;
        phi_9429_ = _e929;
        if _e929 {
            let _e930 = n_20;
            let _e931 = l_7;
            phi_9429_ = (dot(_e930, _e931) < 0f);
        }
        let _e935 = phi_9429_;
        if _e935 {
            let _e938 = unnamed.drawThin[3u];
            local_58 = _e938;
        } else {
            local_58 = 0f;
        }
        param_322 = _e928;
        let _e939 = dpdx_4;
        param_323 = _e939;
        let _e940 = dpdy_4;
        param_324 = _e940;
        let _e941 = depthSlope_1;
        param_325 = _e941;
        let _e942 = local_58;
        param_326 = _e942;
        let _e943 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326));
        shadow_3 = _e943;
        let _e944 = shadow_3;
        if (_e944 > 0f) {
            let _e946 = isStrand;
            if _e946 {
                let _e947 = shadedBase;
                param_327 = _e947;
                let _e948 = roughness_10;
                param_328 = _e948;
                param_329 = 1f;
                let _e949 = strand;
                param_330 = _e949;
                let _e950 = v_12;
                param_331 = _e950;
                let _e951 = l_7;
                param_332 = _e951;
                let _e952 = shadow_3;
                param_333 = _e952;
                let _e953 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                direct_1 = _e953;
            } else {
                let _e954 = isSoft;
                if _e954 {
                    let _e955 = shadedBase;
                    param_334 = _e955;
                    let _e956 = roughness_10;
                    param_335 = _e956;
                    param_336 = 1f;
                    let _e957 = scatter_2;
                    param_337 = _e957;
                    let _e958 = n_20;
                    param_338 = _e958;
                    let _e959 = smoothNormal_1;
                    param_339 = _e959;
                    let _e960 = v_12;
                    param_340 = _e960;
                    let _e961 = l_7;
                    param_341 = _e961;
                    let _e962 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
                    let _e963 = shadow_3;
                    param_342 = _e963;
                    let _e964 = scatter_2;
                    param_343 = _e964;
                    let _e965 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_342), (&param_343));
                    let _e966 = shadow_3;
                    direct_1 = (_e962 * (_e965 / vec3(_e966)));
                } else {
                    let _e970 = shadedBase;
                    param_344 = _e970;
                    let _e971 = metallic_5;
                    param_345 = _e971;
                    let _e972 = roughness_10;
                    param_346 = _e972;
                    param_347 = 1f;
                    let _e973 = n_20;
                    param_348 = _e973;
                    let _e974 = v_12;
                    param_349 = _e974;
                    let _e975 = l_7;
                    param_350 = _e975;
                    let _e976 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
                    direct_1 = _e976;
                }
            }
            let _e977 = translucent;
            if _e977 {
                let _e978 = farBase;
                let _e979 = n_20;
                let _e980 = l_7;
                let _e986 = direct_1;
                direct_1 = (_e986 + (_e978 * (0.96f * max(-(dot(_e979, _e980)), 0f))));
            }
            let _e990 = unnamed_1.skyLight[0i];
            let _e992 = shadow_3;
            let _e994 = direct_1;
            direct_1 = (_e994 * (_e990.xyz * _e992));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e999 = unnamed_1.localLights[0i][0u];
    clustered = (_e999 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1001 = clustered;
    if _e1001 {
        let _e1004 = unnamed_1.localLights[1i];
        grid_3 = _e1004;
        let _e1007 = unnamed_1.localLights[2i];
        slices = _e1007;
        let _e1008 = screenPosition;
        let _e1011 = screenPosition[2u];
        ndc_5 = (_e1008.xy / vec2(_e1011));
        let _e1014 = ndc_5;
        let _e1018 = grid_3;
        let _e1022 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1014 * 0.5f) + vec2(0.5f)) * _e1018.xy)), vec2<f32>(0f, 0f), (_e1022.xy - vec2(1f))));
        let _e1028 = world;
        let _e1030 = unnamed.camera;
        range_3 = length((_e1028 - _e1030.xyz));
        let _e1034 = range_3;
        let _e1036 = slices[0u];
        if (_e1034 <= _e1036) {
            local_59 = 0i;
        } else {
            let _e1038 = range_3;
            let _e1040 = slices[0u];
            let _e1044 = slices[1u];
            local_59 = i32(floor((log((_e1038 / _e1040)) * _e1044)));
        }
        let _e1048 = local_59;
        slice = _e1048;
        let _e1049 = slice;
        let _e1051 = grid_3[2u];
        if (_e1049 < i32(_e1051)) {
            let _e1054 = slice;
            let _e1056 = grid_3[1u];
            let _e1060 = tile_4[1u];
            let _e1063 = grid_3[0u];
            let _e1067 = tile_4[0u];
            cluster = ((((_e1054 * i32(_e1056)) + _e1060) * i32(_e1063)) + _e1067);
            let _e1070 = grid_3[3u];
            let _e1072 = cluster;
            param_351 = (i32(_e1070) + (_e1072 / 2i));
            let _e1075 = lightTexel_u0028_i1_u003b((&param_351));
            ranges = _e1075;
            let _e1076 = cluster;
            if ((_e1076 & 1i) == 0i) {
                let _e1079 = ranges;
                local_60 = _e1079.xy;
            } else {
                let _e1081 = ranges;
                local_60 = _e1081.zw;
            }
            let _e1083 = local_60;
            entry = _e1083;
            let _e1085 = entry[0u];
            first_4 = i32(_e1085);
            let _e1088 = entry[1u];
            count_6 = i32(_e1088);
        }
    }
    k_5 = 0i;
    loop {
        let _e1090 = k_5;
        let _e1091 = count_6;
        if (_e1090 < _e1091) {
            let _e1093 = first_4;
            let _e1094 = k_5;
            item = (_e1093 + _e1094);
            let _e1099 = unnamed_1.localLights[2i][2u];
            let _e1101 = item;
            param_352 = (i32(_e1099) + (_e1101 / 4i));
            let _e1104 = lightTexel_u0028_i1_u003b((&param_352));
            let _e1105 = item;
            let _e1106 = (_e1105 & 3i);
            i_10 = i32(select(select(select(_e1104[0i], _e1104[1i], (1i == _e1106)), _e1104[2i], (2i == _e1106)), _e1104[3i], (3i == _e1106)));
            let _e1122 = i_10;
            offset_13 = (4i * _e1122);
            let _e1124 = offset_13;
            param_353 = _e1124;
            let _e1125 = lightTexel_u0028_i1_u003b((&param_353));
            source = _e1125;
            let _e1126 = offset_13;
            param_354 = (_e1126 + 1i);
            let _e1128 = lightTexel_u0028_i1_u003b((&param_354));
            intensity_1 = _e1128;
            let _e1129 = intensity_1;
            if !(any((_e1129.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1134 = source;
            let _e1136 = world;
            delta = (_e1134.xyz - _e1136);
            let _e1138 = delta;
            let _e1139 = delta;
            d2_ = dot(_e1138, _e1139);
            let _e1142 = source[3u];
            let _e1144 = source[3u];
            r2_ = (_e1142 * _e1144);
            let _e1146 = d2_;
            let _e1148 = d2_;
            let _e1149 = r2_;
            if ((_e1146 <= 0.00000000000000000001f) || (_e1148 >= _e1149)) {
                continue;
            }
            let _e1152 = delta;
            let _e1153 = d2_;
            toward = (_e1152 * inverseSqrt(_e1153));
            let _e1157 = intensity_1[3u];
            spot_3 = (_e1157 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1160 = intensity_1[3u];
            if (abs((_e1160 - 0.5f)) > 1f) {
                let _e1167 = unnamed_1.localLights[1i][3u];
                let _e1169 = i_10;
                let _e1173 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1167) + (3i * (_e1169 - i32(_e1173))));
                let _e1178 = moreAt;
                param_355 = _e1178;
                let _e1179 = lightTexel_u0028_i1_u003b((&param_355));
                lampMore = _e1179;
                let _e1181 = lampMore[0u];
                let _e1185 = unnamed.drawLayers[0u];
                if ((i32(_e1181) & i32(_e1185)) == 0i) {
                    continue;
                }
                let _e1190 = lampMore[2u];
                isArea = (_e1190 > 0f);
                let _e1192 = isArea;
                if _e1192 {
                    spot_3 = false;
                    let _e1193 = moreAt;
                    param_356 = (_e1193 + 1i);
                    let _e1195 = lightTexel_u0028_i1_u003b((&param_356));
                    areaSide_2 = _e1195;
                    let _e1196 = moreAt;
                    param_357 = (_e1196 + 2i);
                    let _e1198 = lightTexel_u0028_i1_u003b((&param_357));
                    areaRise_2 = _e1198;
                }
            }
            let _e1199 = translucent;
            let _e1200 = isSoft;
            let _e1202 = isStrand;
            litThrough = ((_e1199 || _e1200) || _e1202);
            let _e1204 = n_20;
            let _e1205 = toward;
            let _e1208 = litThrough;
            let _e1211 = isArea;
            if (((dot(_e1204, _e1205) <= 0f) && !(_e1208)) && !(_e1211)) {
                continue;
            }
            let _e1214 = d2_;
            let _e1215 = r2_;
            ratio = (_e1214 / _e1215);
            let _e1217 = ratio;
            let _e1218 = ratio;
            cutoff = max(0f, (1f - (_e1217 * _e1218)));
            let _e1222 = cutoff;
            let _e1223 = cutoff;
            let _e1225 = d2_;
            attenuation = ((_e1222 * _e1223) / max(_e1225, 0.0001f));
            let _e1229 = lampMore[1u];
            if (_e1229 != 0f) {
                let _e1231 = d2_;
                let _e1234 = lampMore[1u];
                let _e1236 = attenuation;
                attenuation = (_e1236 * pow(max(_e1231, 0.0001f), _e1234));
            }
            let _e1238 = offset_13;
            param_358 = (_e1238 + 2i);
            let _e1240 = lightTexel_u0028_i1_u003b((&param_358));
            cone = _e1240;
            let _e1241 = offset_13;
            param_359 = (_e1241 + 3i);
            let _e1243 = lightTexel_u0028_i1_u003b((&param_359));
            settings_1 = _e1243;
            shadowSpread_1 = 1f;
            let _e1244 = spot_3;
            if _e1244 {
                let _e1245 = cone;
                let _e1247 = toward;
                angle_1 = dot(_e1245.xyz, -(_e1247));
                let _e1250 = angle_1;
                let _e1252 = cone[3u];
                if (_e1250 <= _e1252) {
                    continue;
                }
                let _e1255 = settings_1[0u];
                let _e1257 = cone[3u];
                if (_e1255 > _e1257) {
                    let _e1260 = cone[3u];
                    let _e1262 = settings_1[0u];
                    let _e1263 = angle_1;
                    let _e1265 = attenuation;
                    attenuation = (_e1265 * smoothstep(_e1260, _e1262, _e1263));
                }
                let _e1268 = cone[3u];
                let _e1270 = cone[3u];
                let _e1276 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1268 * _e1270)))) / max(0.001f, _e1276));
                let _e1279 = shadowSpread_1;
                if (_e1279 > 1f) {
                    let _e1281 = shadowSpread_1;
                    let _e1282 = angle_1;
                    shadowSpread_1 = max(1f, (_e1281 * _e1282));
                }
            }
            seen_1 = 1f;
            let _e1286 = settings_1[1u];
            if (_e1286 > 0.5f) {
                let _e1288 = d2_;
                let _e1291 = settings_1[1u];
                param_360 = _e1291;
                let _e1292 = spot_3;
                param_361 = _e1292;
                let _e1293 = source;
                param_362 = _e1293.xyz;
                let _e1295 = toward;
                param_363 = _e1295;
                param_364 = sqrt(_e1288);
                let _e1296 = shadowSpread_1;
                param_365 = _e1296;
                let _e1297 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
                seen_1 = _e1297;
            }
            phi_9916_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1300 = lampMore[3u];
                phi_9916_ = (_e1300 <= 0.5f);
            }
            let _e1303 = phi_9916_;
            if _e1303 {
                local_61 = 1f;
            } else {
                let _e1305 = lampMore[3u];
                let _e1308 = world;
                let _e1309 = smokeBall;
                let _e1313 = smokeBall[3u];
                let _e1314 = toward;
                let _e1317 = source;
                let _e1320 = i_10;
                param_366 = _e1320;
                param_367 = (i32(_e1305) - 1i);
                param_368 = (((_e1308 + _e1309.xyz) + (_e1314 * _e1313)) - _e1317.xyz);
                let _e1321 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_366), (&param_367), (&param_368));
                local_61 = _e1321;
            }
            let _e1322 = local_61;
            let _e1323 = seen_1;
            seen_1 = (_e1323 * _e1322);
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
                let _e1334 = delta;
                param_369 = _e1334;
                let _e1335 = areaSide_2;
                param_370 = _e1335.xyz;
                let _e1337 = areaRise_2;
                param_371 = _e1337.xyz;
                let _e1339 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371));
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
                    param_372 = _e1364;
                    param_373 = (_e1362 / 3.1415927f);
                    let _e1365 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_372), (&param_373));
                    areaRisen = _e1365;
                    let _e1366 = shadedBase;
                    param_374 = _e1366;
                    let _e1367 = metallic_5;
                    param_375 = _e1367;
                    let _e1368 = roughness_10;
                    param_376 = _e1368;
                    let _e1370 = settings_1[3u];
                    param_377 = _e1370;
                    let _e1371 = n_20;
                    param_378 = _e1371;
                    let _e1372 = v_12;
                    param_379 = _e1372;
                    let _e1373 = delta;
                    param_380 = _e1373;
                    let _e1374 = areaSide_2;
                    param_381 = _e1374.xyz;
                    let _e1376 = areaRise_2;
                    param_382 = _e1376.xyz;
                    let _e1378 = cone;
                    param_383 = _e1378.xyz;
                    let _e1380 = solidAngle_1;
                    param_384 = _e1380;
                    let _e1381 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383), (&param_384));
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
                param_385 = _e1407;
                let _e1408 = roughness_10;
                param_386 = _e1408;
                let _e1410 = settings_1[3u];
                param_387 = _e1410;
                let _e1411 = strand;
                param_388 = _e1411;
                let _e1412 = v_12;
                param_389 = _e1412;
                let _e1413 = toward;
                param_390 = _e1413;
                let _e1414 = seen_1;
                param_391 = _e1414;
                let _e1415 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390), (&param_391));
                reflected = _e1415;
            } else {
                let _e1416 = isSoft;
                if _e1416 {
                    let _e1417 = shadedBase;
                    param_392 = _e1417;
                    let _e1418 = roughness_10;
                    param_393 = _e1418;
                    let _e1420 = settings_1[3u];
                    param_394 = _e1420;
                    let _e1421 = scatter_2;
                    param_395 = _e1421;
                    let _e1422 = n_20;
                    param_396 = _e1422;
                    let _e1423 = smoothNormal_1;
                    param_397 = _e1423;
                    let _e1424 = v_12;
                    param_398 = _e1424;
                    let _e1425 = toward;
                    param_399 = _e1425;
                    let _e1426 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399));
                    let _e1427 = seen_1;
                    param_400 = _e1427;
                    let _e1428 = scatter_2;
                    param_401 = _e1428;
                    let _e1429 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_400), (&param_401));
                    let _e1430 = seen_1;
                    reflected = (_e1426 * (_e1429 / vec3(max(_e1430, 0.00001f))));
                } else {
                    let _e1435 = shadedBase;
                    param_402 = _e1435;
                    let _e1436 = metallic_5;
                    param_403 = _e1436;
                    let _e1437 = roughness_10;
                    param_404 = _e1437;
                    let _e1439 = settings_1[3u];
                    param_405 = _e1439;
                    let _e1440 = n_20;
                    param_406 = _e1440;
                    let _e1441 = v_12;
                    param_407 = _e1441;
                    let _e1442 = toward;
                    param_408 = _e1442;
                    let _e1443 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408));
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
            let _e1467 = k_5;
            k_5 = (_e1467 + 1i);
        }
    }
    let _e1469 = isStrand;
    if _e1469 {
        let _e1470 = roughness_10;
        local_62 = max(_e1470, 0.8f);
    } else {
        let _e1472 = roughness_10;
        local_62 = _e1472;
    }
    let _e1473 = shadedBase;
    param_409 = _e1473;
    let _e1474 = metallic_5;
    param_410 = _e1474;
    let _e1475 = local_62;
    param_411 = _e1475;
    let _e1476 = ao_3;
    param_412 = _e1476;
    let _e1477 = n_20;
    param_413 = _e1477;
    let _e1478 = v_12;
    param_414 = _e1478;
    let _e1479 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415));
    let _e1480 = param_415;
    reflection_2 = _e1480;
    ambient_1 = _e1479;
    let _e1481 = translucent;
    if _e1481 {
        let _e1482 = n_20;
        let _e1484 = farBase;
        param_416 = _e1484;
        param_417 = 0f;
        param_418 = 1f;
        let _e1485 = ao_3;
        param_419 = _e1485;
        param_420 = -(_e1482);
        let _e1486 = v_12;
        param_421 = _e1486;
        let _e1487 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        let _e1488 = param_422;
        mirrored = _e1488;
        behind_1 = _e1487;
        let _e1489 = behind_1;
        let _e1490 = mirrored;
        let _e1492 = ambient_1;
        ambient_1 = (_e1492 + (_e1489 - _e1490));
    }
    let _e1494 = shadedBase;
    param_423 = _e1494;
    let _e1495 = metallic_5;
    param_424 = _e1495;
    let _e1496 = ao_3;
    param_425 = _e1496;
    let _e1497 = n_20;
    param_426 = _e1497;
    let _e1498 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_423), (&param_424), (&param_425), (&param_426));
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
        param_427 = _e1521;
        let _e1522 = base_8;
        param_428 = _e1522.xyz;
        let _e1524 = n_20;
        param_429 = _e1524;
        let _e1525 = roughness_10;
        param_430 = _e1525;
        param_431 = ((_e1502 + _e1503) * _e1507);
        param_432 = ((_e1509 - _e1510) * _e1514);
        param_433 = (_e1516 * _e1519);
        let _e1526 = shadow_3;
        param_434 = _e1526;
        let _e1527 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433), (&param_434));
        return _e1527;
    }
    let _e1528 = flash_1;
    let _e1529 = ambient_1;
    ambient_1 = (_e1529 + _e1528);
    let _e1531 = direct_1;
    let _e1532 = ambient_1;
    let _e1534 = emission;
    param_435 = ((_e1531 + _e1532) + _e1534);
    let _e1536 = applyHaze_u0028_vf3_u003b((&param_435));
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
    param_436 = _e1554;
    let _e1555 = linearToSrgb_u0028_vf3_u003b((&param_436));
    let _e1557 = base_8[3u];
    return vec4<f32>(_e1555.x, _e1555.y, _e1555.z, _e1557);
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e359 = (*p_15);
    let _e362 = unnamed.impostorTile[0u];
    let _e366 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e359 * _e362) / vec3((6f * _e366))))) + vec3(512i));
    let _e375 = cell_4[0u];
    let _e379 = cell_4[1u];
    let _e384 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e375) * 2654435761u) ^ (bitcast<u32>(_e379) * 2246822519u)) ^ (bitcast<u32>(_e384) * 3266489917u));
    let _e388 = h_8;
    let _e389 = h_8;
    h_8 = ((_e388 ^ (_e389 >> u32(15i))) * 2146121005u);
    let _e394 = h_8;
    let _e395 = h_8;
    h_8 = ((_e394 ^ (_e395 >> u32(14i))) * 2221713035u);
    let _e400 = h_8;
    let _e401 = h_8;
    return (f32(((_e400 ^ (_e401 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_14: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e360 = (*lod);
    let _e365 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e360)))) / _e365.xy);
    let _e369 = (*cell_5);
    let _e370 = (*at_14);
    let _e371 = inset;
    let _e372 = inset;
    let _e379 = unnamed.impostorShape[1u];
    let _e382 = unnamed.impostorShape[2u];
    let _e385 = unnamed.impostorTile[3u];
    return ((_e369 + clamp(_e370, _e371, (vec2(1f) - _e372))) / vec2<f32>(_e379, (_e382 * (1f + _e385))));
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
    var phi_10639_: bool;
    var phi_10673_: bool;
    var phi_10679_: bool;
    var phi_10697_: bool;
    var phi_10707_: bool;

    let _e395 = (*view_2)[3u];
    if (_e395 <= 0f) {
        return;
    }
    let _e397 = (*view_2);
    d_25 = _e397.xyz;
    let _e400 = d_25[2u];
    let _e402 = d_25[0u];
    right = normalize(vec3<f32>(_e400, 0f, -(_e402)));
    let _e406 = d_25;
    let _e407 = right;
    up_1 = cross(_e406, _e407);
    let _e409 = d_25;
    level_6 = length(_e409.xz);
    let _e414 = unnamed.impostorCenter[3u];
    wide = _e414;
    let _e417 = unnamed.impostorShape[0u];
    tall = _e417;
    let _e418 = wide;
    let _e419 = tall;
    let _e420 = level_6;
    let _e422 = wide;
    let _e424 = d_25[1u];
    size_6 = vec2<f32>(_e418, ((_e419 * _e420) + (_e422 * _e424)));
    let _e428 = wide;
    let _e429 = level_6;
    let _e431 = tall;
    let _e433 = d_25[1u];
    deep = ((_e428 * _e429) + (_e431 * _e433));
    let _e436 = (*toward_1);
    let _e437 = d_25;
    lean_1 = max(dot(_e436, _e437), 0.3f);
    let _e440 = cardPoint_1;
    let _e441 = right;
    let _e443 = cardPoint_1;
    let _e444 = up_1;
    at_15 = vec2<f32>(dot(_e440, _e441), dot(_e443, _e444));
    let _e447 = (*toward_1);
    let _e448 = right;
    let _e450 = (*toward_1);
    let _e451 = up_1;
    along_1 = vec2<f32>(dot(_e447, _e448), dot(_e450, _e451));
    let _e454 = at_15;
    let _e456 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e454) / _e456));
    let _e459 = uv_10;
    param_437 = _e459;
    let _e460 = (*cell_6);
    param_438 = _e460;
    let _e461 = (*lod_1);
    param_439 = _e461;
    let _e462 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_437), (&param_438), (&param_439));
    let _e463 = (*lod_1);
    let _e464 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e462, _e463);
    depth_2 = ((_e464.z * 2f) - 1f);
    let _e468 = depth_2;
    let _e469 = deep;
    let _e471 = cardPoint_1;
    let _e472 = d_25;
    let _e475 = lean_1;
    reach_4 = (((_e468 * _e469) - dot(_e471, _e472)) / _e475);
    let _e477 = at_15;
    let _e478 = along_1;
    let _e479 = reach_4;
    let _e483 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e477 + (_e478 * _e479))) / _e483));
    let _e486 = uv_10;
    let _e488 = any((_e486 < vec2<f32>(0f, 0f)));
    phi_10639_ = _e488;
    if !(_e488) {
        let _e490 = uv_10;
        phi_10639_ = any((_e490 > vec2<f32>(1f, 1f)));
    }
    let _e494 = phi_10639_;
    if _e494 {
        return;
    }
    let _e495 = uv_10;
    place_1 = _e495;
    let _e496 = uv_10;
    param_440 = _e496;
    let _e497 = (*cell_6);
    param_441 = _e497;
    let _e498 = (*lod_1);
    param_442 = _e498;
    let _e499 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_440), (&param_441), (&param_442));
    uv_10 = _e499;
    let _e500 = uv_10;
    let _e501 = (*lod_1);
    let _e502 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e500, _e501);
    base_9 = _e502;
    order = 0f;
    let _e504 = cardAutumn_1[3u];
    let _e505 = (_e504 < 1f);
    phi_10673_ = _e505;
    if !(_e505) {
        let _e508 = viewColumns_1[3u];
        phi_10673_ = (_e508 > 0f);
    }
    let _e511 = phi_10673_;
    phi_10679_ = _e511;
    if _e511 {
        let _e513 = base_9[3u];
        phi_10679_ = (_e513 > 0f);
    }
    let _e516 = phi_10679_;
    if _e516 {
        let _e517 = cardPoint_1;
        let _e518 = (*toward_1);
        let _e519 = reach_4;
        param_443 = (_e517 + (_e518 * _e519));
        let _e522 = impostorOrder_u0028_vf3_u003b((&param_443));
        order = _e522;
    }
    let _e524 = cardAutumn_1[3u];
    let _e525 = (_e524 < 1f);
    phi_10697_ = _e525;
    if _e525 {
        let _e527 = base_9[3u];
        phi_10697_ = (_e527 > 0f);
    }
    let _e530 = phi_10697_;
    phi_10707_ = _e530;
    if _e530 {
        let _e531 = order;
        let _e535 = cardAutumn_1[3u];
        phi_10707_ = (((_e531 * 0.998f) + 0.001f) >= _e535);
    }
    let _e538 = phi_10707_;
    if _e538 {
        let _e539 = (*cell_6);
        let _e542 = unnamed.impostorShape[2u];
        let _e545 = place_1;
        param_444 = _e545;
        param_445 = (_e539 + vec2<f32>(0f, _e542));
        let _e546 = (*lod_1);
        param_446 = _e546;
        let _e547 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_444), (&param_445), (&param_446));
        uv_10 = _e547;
        let _e548 = uv_10;
        let _e549 = (*lod_1);
        let _e550 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e548, _e549);
        base_9 = _e550;
    }
    let _e552 = (*view_2)[3u];
    let _e554 = base_9[3u];
    weight_1 = (_e552 * _e554);
    let _e556 = weight_1;
    if (_e556 <= 0f) {
        return;
    }
    let _e558 = weight_1;
    let _e560 = (*sum).alpha;
    (*sum).alpha = (_e560 + _e558);
    let _e563 = weight_1;
    let _e564 = reach_4;
    let _e567 = (*sum).reach;
    (*sum).reach = (_e567 + (_e563 * _e564));
    let _e570 = uv_10;
    let _e571 = (*lod_1);
    let _e572 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e570, _e571);
    shape_2 = _e572;
    let _e573 = shape_2;
    tilt = ((_e573.xy * 2f) - vec2(1f));
    let _e578 = uv_10;
    let _e579 = (*lod_1);
    let _e582 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e578, max((_e579 - 1f), 0f));
    rough = _e582;
    let _e584 = viewColumns_1[3u];
    let _e586 = viewRows_1[3u];
    if ((_e584 + _e586) > 0f) {
        let _e590 = viewColumns_1[3u];
        let _e592 = order;
        turned = clamp(((_e590 * 1.6f) - (0.6f * (1f - _e592))), 0f, 1f);
        let _e598 = viewRows_1[3u];
        let _e601 = cardAutumn_1;
        let _e603 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e598)), _e601.xyz, vec3(_e603));
        let _e606 = leaf;
        let _e608 = rough[3u];
        let _e611 = base_9;
        let _e613 = (_e611.xyz * mix(vec3<f32>(1f, 1f, 1f), _e606, vec3(_e608)));
        base_9[0u] = _e613.x;
        base_9[1u] = _e613.y;
        base_9[2u] = _e613.z;
    }
    let _e620 = weight_1;
    let _e621 = base_9;
    let _e625 = (*sum).color;
    (*sum).color = (_e625 + (_e621.xyz * _e620));
    let _e628 = weight_1;
    let _e629 = right;
    let _e631 = tilt[0u];
    let _e633 = up_1;
    let _e635 = tilt[1u];
    let _e638 = d_25;
    let _e639 = tilt;
    let _e640 = tilt;
    let _e649 = (*sum).normal;
    (*sum).normal = (_e649 + ((((_e629 * _e631) + (_e633 * _e635)) + (_e638 * sqrt(max(0f, (1f - dot(_e639, _e640)))))) * _e628));
    let _e652 = weight_1;
    let _e653 = rough;
    let _e654 = _e653.xyz;
    let _e656 = shape_2[3u];
    let _e663 = (*sum).material;
    (*sum).material = (_e663 + (vec4<f32>(_e654.x, _e654.y, _e654.z, _e656) * _e652));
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
    var local_63: f32;

    let _e386 = unnamed.impostorTile;
    let _e391 = unnamed.impostorCenter[3u];
    let _e394 = unnamed.impostorShape[0u];
    texels = ((_e386.xy * 0.5f) / vec2<f32>(_e391, _e394));
    let _e397 = cardPoint_1;
    let _e398 = dpdx(_e397);
    dx_2 = _e398;
    let _e399 = cardPoint_1;
    let _e400 = dpdy(_e399);
    dy_1 = _e400;
    let _e401 = dx_2;
    let _e402 = dx_2;
    let _e404 = dy_1;
    let _e405 = dy_1;
    let _e412 = texels[0u];
    let _e414 = texels[1u];
    let _e421 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e401, _e402), dot(_e404, _e405)), 0.000000000001f))) + log2(max(_e412, _e414))) - 0.5f), 0f, _e421);
    let _e423 = cardEye_1;
    let _e425 = cardPoint_1;
    ray_2 = (_e423.xyz - _e425);
    let _e427 = ray_2;
    range_4 = length(_e427);
    let _e429 = ray_2;
    let _e430 = range_4;
    toward_2 = (_e429 / vec3(_e430));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e434 = viewColumns_1[0u];
    let _e436 = viewRows_1[0u];
    let _e438 = view0_1;
    param_447 = _e438;
    param_448 = vec2<f32>(_e434, _e436);
    let _e439 = toward_2;
    param_449 = _e439;
    let _e440 = lod_2;
    param_450 = _e440;
    let _e441 = sum_1;
    param_451 = _e441;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_447), (&param_448), (&param_449), (&param_450), (&param_451));
    let _e442 = param_451;
    sum_1 = _e442;
    let _e444 = sum_1.alpha;
    let _e446 = view1_1[3u];
    let _e449 = view2_1[3u];
    if (((_e444 + _e446) + _e449) >= 0.49f) {
        let _e453 = viewColumns_1[1u];
        let _e455 = viewRows_1[1u];
        let _e457 = view1_1;
        param_452 = _e457;
        param_453 = vec2<f32>(_e453, _e455);
        let _e458 = toward_2;
        param_454 = _e458;
        let _e459 = lod_2;
        param_455 = _e459;
        let _e460 = sum_1;
        param_456 = _e460;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_452), (&param_453), (&param_454), (&param_455), (&param_456));
        let _e461 = param_456;
        sum_1 = _e461;
    }
    let _e463 = sum_1.alpha;
    let _e465 = view2_1[3u];
    if ((_e463 + _e465) >= 0.49f) {
        let _e469 = viewColumns_1[2u];
        let _e471 = viewRows_1[2u];
        let _e473 = view2_1;
        param_457 = _e473;
        param_458 = vec2<f32>(_e469, _e471);
        let _e474 = toward_2;
        param_459 = _e474;
        let _e475 = lod_2;
        param_460 = _e475;
        let _e476 = sum_1;
        param_461 = _e476;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_457), (&param_458), (&param_459), (&param_460), (&param_461));
        let _e477 = param_461;
        sum_1 = _e477;
    }
    let _e479 = sum_1.alpha;
    share_3 = (1f / max(_e479, 0.001f));
    let _e483 = sum_1.color;
    let _e484 = share_3;
    (*color) = (_e483 * _e484);
    let _e487 = sum_1.normal;
    (*normal_1) = _e487;
    let _e489 = sum_1.material;
    let _e490 = share_3;
    (*material) = (_e489 * _e490);
    let _e492 = cardPoint_1;
    let _e493 = toward_2;
    let _e495 = sum_1.reach;
    let _e496 = share_3;
    (*point) = (_e492 + (_e493 * (_e495 * _e496)));
    let _e501 = sum_1.reach;
    let _e502 = share_3;
    let _e504 = range_4;
    cardLift = min(((_e501 * _e502) / _e504), 0.95f);
    let _e508 = cardEye_1[3u];
    if (_e508 > 8f) {
        let _e511 = gl_FragCoord_1[2u];
        local_63 = _e511;
    } else {
        let _e513 = cardEye_1[3u];
        let _e515 = gl_FragCoord_1[2u];
        let _e517 = cardEye_1[3u];
        let _e519 = cardLift;
        local_63 = clamp((_e513 + ((_e515 - _e517) / (1f - _e519))), 0f, 1f);
    }
    let _e524 = local_63;
    gl_FragDepth = _e524;
    let _e525 = gl_FragDepth;
    gl_FragDepth = min((_e525 * 1.000001f), 1f);
    let _e529 = sum_1.alpha;
    return _e529;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_64: vec3<f32>;
    var param_462: vec3<f32>;
    var param_463: vec3<f32>;
    var param_464: vec4<f32>;
    var param_465: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_466: vec3<f32>;
    var param_467: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    mirrorShare = 0f;
    let _e366 = gl_FragCoord_1;
    let _e369 = unnamed.pixelToNdc;
    let _e373 = unnamed.pixelToNdc;
    let _e375 = ((_e366.xy * _e369.xy) + _e373.zw);
    let _e378 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e375.x, _e375.y, 1f, _e378);
    let _e383 = unnamed.drawMaterial;
    surfaceMode = _e383;
    let _e385 = unnamed.drawFactors;
    metalRoughOcclusion = _e385;
    let _e387 = unnamed.drawRegion;
    mapRegion = _e387;
    let _e388 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_462), (&param_463), (&param_464), (&param_465));
    let _e389 = param_462;
    albedo[0u] = _e389.x;
    albedo[1u] = _e389.y;
    albedo[2u] = _e389.z;
    let _e396 = param_463;
    facing_3 = _e396;
    let _e397 = param_464;
    bakedMaterial = _e397;
    let _e398 = param_465;
    local_64 = _e398;
    if (_e388 < 0.49f) {
        discard;
    }
    let _e400 = albedo;
    let _e402 = instanceTint_1;
    let _e403 = (_e400.xyz * _e402);
    albedo = vec4<f32>(_e403.x, _e403.y, _e403.z, 1f);
    let _e408 = turn0_1;
    let _e409 = _e408.xyz;
    let _e410 = turn1_1;
    let _e411 = _e410.xyz;
    let _e412 = turn2_1;
    let _e413 = _e412.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e409.x, _e409.y, _e409.z), vec3<f32>(_e411.x, _e411.y, _e411.z), vec3<f32>(_e413.x, _e413.y, _e413.z));
    let _e428 = turn0_1[3u];
    let _e430 = turn1_1[3u];
    let _e432 = turn2_1[3u];
    let _e434 = turn;
    let _e436 = unnamed.impostorCenter;
    let _e438 = local_64;
    let _e442 = swayed_1;
    world = ((vec3<f32>(_e428, _e430, _e432) + (_e434 * (_e436.xyz + _e438))) + _e442);
    let _e445 = turn[0];
    let _e447 = turn[0];
    let _e450 = turn[1];
    let _e452 = turn[1];
    let _e455 = turn[2];
    let _e457 = turn[2];
    lengths = vec3<f32>(dot(_e445, _e447), dot(_e450, _e452), dot(_e455, _e457));
    let _e460 = turn;
    let _e461 = facing_3;
    let _e462 = lengths;
    param_466 = (_e460 * (_e461 / max(_e462, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_467 = vec3<f32>(0f, 1f, 0f);
    let _e466 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_466), (&param_467));
    surfaceNormal = _e466;
    let _e467 = physicalColor_u0028_();
    pixel = _e467;
    let _e468 = debugView_u0028_();
    if (_e468 == 0i) {
        let _e470 = softEdge_u0028_();
        let _e472 = pixel[3u];
        pixel[3u] = (_e472 * _e470);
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
    var area_3: f32;
    var local_65: vec3<f32>;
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
    var phi_1747_: bool;
    var phi_1755_: bool;
    var phi_1801_: bool;
    var phi_1942_: bool;
    var phi_1949_: bool;
    var phi_2002_: bool;

    let _e389 = unnamed_1.cascadeSettings[2u];
    reach_5 = _e389;
    let _e392 = unnamed.drawThin[3u];
    let _e393 = reach_5;
    if (_e392 >= _e393) {
        return 1f;
    }
    let _e395 = reach_5;
    let _e397 = (NO_CONTACT_SHADOWS || (_e395 <= 0f));
    phi_1747_ = _e397;
    if !(_e397) {
        let _e401 = unnamed.drawLayers[1u];
        phi_1747_ = (_e401 > 0.5f);
    }
    let _e404 = phi_1747_;
    phi_1755_ = _e404;
    if !(_e404) {
        let _e406 = (*n_21);
        let _e407 = (*l_8);
        phi_1755_ = (dot(_e406, _e407) <= 0f);
    }
    let _e411 = phi_1755_;
    if _e411 {
        return 1f;
    }
    let _e412 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e412));
    let _e416 = unnamed_1.cameraViewProjection;
    let _e417 = (*p_16);
    origin_3 = (_e416 * vec4<f32>(_e417.x, _e417.y, _e417.z, 1f));
    let _e424 = unnamed_1.cameraViewProjection;
    let _e425 = (*l_8);
    let _e426 = reach_5;
    let _e427 = (_e425 * _e426);
    delta_1 = (_e424 * vec4<f32>(_e427.x, _e427.y, _e427.z, 0f));
    let _e433 = origin_3;
    let _e434 = delta_1;
    end = (_e433 + _e434);
    let _e437 = origin_3[3u];
    let _e438 = (_e437 <= 0f);
    phi_1801_ = _e438;
    if !(_e438) {
        let _e441 = end[3u];
        phi_1801_ = (_e441 <= 0f);
    }
    let _e444 = phi_1801_;
    if _e444 {
        return 1f;
    }
    let _e445 = origin_3;
    let _e448 = origin_3[3u];
    screen = (_e445.xy / vec2(_e448));
    let _e451 = end;
    let _e454 = end[3u];
    let _e457 = screen;
    let _e459 = size_7;
    pixels = length((((_e451.xy / vec2(_e454)) - _e457) * (_e459 * 0.5f)));
    let _e463 = pixels;
    if (_e463 <= 1f) {
        return 1f;
    }
    let _e465 = pixels;
    weight_2 = smoothstep(1f, 4f, _e465);
    let _e467 = (*dpdx_5);
    let _e468 = (*dpdy_5);
    plane_12 = cross(_e467, _e468);
    let _e470 = plane_12;
    let _e471 = plane_12;
    area_3 = dot(_e470, _e471);
    let _e473 = area_3;
    if (_e473 > 0.00000000000000000001f) {
        let _e475 = plane_12;
        let _e476 = area_3;
        local_65 = (_e475 * inverseSqrt(_e476));
    } else {
        let _e479 = (*n_21);
        local_65 = _e479;
    }
    let _e480 = local_65;
    plane_12 = _e480;
    let _e481 = plane_12;
    let _e482 = (*l_8);
    if (dot(_e481, _e482) < 0f) {
        let _e485 = plane_12;
        plane_12 = -(_e485);
    }
    let _e487 = reach_5;
    let _e489 = (*dpdx_5);
    let _e491 = (*dpdy_5);
    clearance = max((0.01f * _e487), (0.1f * min(length(_e489), length(_e491))));
    let _e496 = origin_3;
    let _e498 = unnamed_1.cameraViewProjection;
    let _e499 = plane_12;
    let _e500 = reach_5;
    let _e502 = (_e499 * (0.02f * _e500));
    start_3 = (_e496 + (_e498 * vec4<f32>(_e502.x, _e502.y, _e502.z, 0f)));
    k_6 = 1i;
    loop {
        let _e509 = k_6;
        if (_e509 <= 8i) {
            let _e511 = k_6;
            t_3 = (f32(_e511) / 8f);
            let _e514 = t_3;
            let _e515 = reach_5;
            let _e519 = unnamed.drawThin[3u];
            if ((_e514 * _e515) <= _e519) {
                continue;
            }
            let _e521 = start_3;
            let _e522 = delta_1;
            let _e523 = t_3;
            clip_4 = (_e521 + (_e522 * _e523));
            let _e527 = clip_4[3u];
            if (_e527 <= 0f) {
                break;
            }
            let _e529 = clip_4;
            let _e532 = clip_4[3u];
            ndc_6 = (_e529.xyz / vec3(_e532));
            let _e535 = ndc_6;
            let _e539 = any((abs(_e535.xy) > vec2<f32>(1f, 1f)));
            phi_1942_ = _e539;
            if !(_e539) {
                let _e542 = ndc_6[2u];
                phi_1942_ = (_e542 < 0f);
            }
            let _e545 = phi_1942_;
            phi_1949_ = _e545;
            if !(_e545) {
                let _e548 = ndc_6[2u];
                phi_1949_ = (_e548 > 1f);
            }
            let _e551 = phi_1949_;
            if _e551 {
                break;
            }
            let _e552 = ndc_6;
            let _e557 = size_7;
            let _e559 = size_7;
            let _e566 = size_7;
            uv_11 = ((floor(clamp((((_e552.xy * 0.5f) + vec2(0.5f)) * _e557), vec2<f32>(0f, 0f), (_e559 - vec2(1f)))) + vec2(0.5f)) / _e566);
            let _e568 = uv_11;
            center_3 = ((_e568 * 2f) - vec2(1f));
            let _e573 = uv_11[1u];
            uv_11[1u] = (1f - _e573);
            let _e576 = uv_11;
            let _e577 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e576, 0f);
            d_26 = _e577.x;
            let _e579 = d_26;
            let _e581 = ndc_6[2u];
            if (_e579 <= _e581) {
                continue;
            }
            let _e585 = unnamed.drawLayers[3u];
            let _e586 = (_e585 > 0.5f);
            phi_2002_ = _e586;
            if _e586 {
                let _e587 = d_26;
                phi_2002_ = ((bitcast<u32>(_e587) & 1u) != 0u);
            }
            let _e592 = phi_2002_;
            if _e592 {
                continue;
            }
            let _e593 = uv_11;
            let _e594 = size_7;
            let _e596 = gl_FragCoord_1;
            offset_14 = ((_e593 * _e594) - _e596.xy);
            let _e600 = gl_FragCoord_1[2u];
            let _e601 = (*depthSlope_2);
            let _e602 = offset_14;
            expected = (_e600 + dot(_e601, _e602));
            let _e605 = d_26;
            let _e606 = expected;
            let _e610 = gl_FragCoord_1[2u];
            let _e614 = offset_14[0u];
            let _e618 = offset_14[1u];
            if (abs((_e605 - _e606)) <= ((0.0000001f + (0.000002f * _e610)) * ((1f + abs(_e614)) + abs(_e618)))) {
                continue;
            }
            let _e624 = unnamed_1.cameraInverse;
            let _e625 = center_3;
            let _e626 = d_26;
            hit_3 = (_e624 * vec4<f32>(_e625.x, _e625.y, _e626, 1f));
            let _e632 = hit_3[3u];
            let _e633 = hit_3;
            let _e636 = (_e633.xyz / vec3(_e632));
            hit_3[0u] = _e636.x;
            hit_3[1u] = _e636.y;
            hit_3[2u] = _e636.z;
            let _e643 = hit_3;
            let _e645 = (*p_16);
            let _e647 = plane_12;
            let _e649 = clearance;
            if (dot((_e643.xyz - _e645), _e647) <= _e649) {
                continue;
            }
            let _e651 = (*p_16);
            let _e652 = plane_12;
            let _e654 = (*l_8);
            let _e655 = t_3;
            let _e658 = reach_5;
            q_16 = (_e651 + (((_e652 * 0.02f) + (_e654 * _e655)) * _e658));
            let _e662 = unnamed.camera;
            let _e664 = q_16;
            let _e667 = unnamed.camera;
            let _e669 = hit_3;
            gap_5 = (distance(_e662.xyz, _e664) - distance(_e667.xyz, _e669.xyz));
            let _e673 = gap_5;
            let _e674 = reach_5;
            let _e677 = gap_5;
            let _e678 = reach_5;
            if ((_e673 > (0.01f * _e674)) && (_e677 < _e678)) {
                let _e681 = k_6;
                let _e685 = weight_2;
                return mix(1f, (f32((_e681 - 1i)) / 8f), _e685);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e687 = k_6;
            k_6 = (_e687 + 1i);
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
