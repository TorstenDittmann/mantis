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

    let _e359 = screenPosition[3u];
    reach = _e359;
    let _e360 = reach;
    if (_e360 <= 0f) {
        return 1f;
    }
    let _e362 = screenPosition;
    let _e365 = screenPosition[2u];
    ndc = (_e362.xy / vec2(_e365));
    let _e368 = ndc;
    uv = ((_e368 * 0.5f) + vec2(0.5f));
    let _e373 = uv[1u];
    uv[1u] = (1f - _e373);
    let _e376 = uv;
    let _e377 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e376, 0f);
    d = _e377.x;
    let _e379 = d;
    if (_e379 <= 0f) {
        return 1f;
    }
    let _e382 = unnamed_1.cameraInverse;
    let _e383 = ndc;
    let _e384 = d;
    hit = (_e382 * vec4<f32>(_e383.x, _e383.y, _e384, 1f));
    let _e390 = hit[3u];
    let _e391 = hit;
    let _e394 = (_e391.xyz / vec3(_e390));
    hit[0u] = _e394.x;
    hit[1u] = _e394.y;
    hit[2u] = _e394.z;
    let _e401 = hit;
    let _e403 = world;
    behind = (_e401.xyz - _e403);
    let _e405 = behind;
    let _e406 = world;
    let _e408 = unnamed.camera;
    if (dot(_e405, (_e406 - _e408.xyz)) > 0f) {
        let _e413 = behind;
        local = length(_e413);
    } else {
        local = 0f;
    }
    let _e415 = local;
    gap = _e415;
    let _e416 = reach;
    let _e417 = gap;
    return smoothstep(0f, _e416, _e417);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e351 = surfaceMode[3u];
    return i32(_e351);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e351 = (*c);
    (*c) = clamp(_e351, vec3(0f), vec3(1f));
    let _e355 = (*c);
    let _e360 = (*c);
    let _e362 = (*c);
    return select(((pow(_e355, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e360 * 12.92f), (_e362 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e351 = (*c_1);
    let _e357 = (*c_1);
    let _e360 = (*c_1);
    return select(pow(((_e351 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e357 / vec3(12.92f)), (_e360 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e353 = unnamed_1.hazeColors[1i];
    let _e355 = (*light);
    let _e358 = (*light);
    return (_e353.xyz * ((0.42f * pow(_e355, 38f)) + (0.29f * pow(_e358, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e354 = unnamed.sun;
    let _e357 = unnamed.sun;
    if (dot(_e354.xyz, _e357.xyz) > 0.00000000000000000001f) {
        let _e361 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e361, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e365 = local_1;
    away = _e365;
    let _e367 = unnamed.fog;
    let _e371 = unnamed_1.hazeColors[0i];
    let _e373 = away;
    return mix(_e367.xyz, _e371.xyz, vec3(_e373));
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

    let _e361 = unnamed.fog[3u];
    if (_e361 <= 0f) {
        let _e363 = (*c_2);
        return _e363;
    }
    let _e364 = world;
    let _e366 = unnamed.camera;
    path = (_e364 - _e366.xyz);
    let _e369 = path;
    dist = length(_e369);
    let _e371 = path;
    let _e372 = dist;
    let _e377 = unnamed.sun;
    light_2 = max(0f, dot((_e371 / vec3(max(_e372, 0.001f))), _e377.xyz));
    let _e383 = unnamed.fog[3u];
    let _e385 = dist;
    let _e390 = world[1u];
    air = (1f - exp(((-(_e383) * max(0f, (_e385 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e390 * 0.05f)), 0f, 1f))))));
    let _e399 = light_2;
    param = _e399;
    let _e400 = hazeColor_u0028_f1_u003b((&param));
    let _e401 = light_2;
    param_1 = _e401;
    let _e402 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e400 + _e402);
    let _e404 = (*c_2);
    let _e405 = airColor;
    param_2 = _e405;
    let _e406 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e407 = air;
    return mix(_e404, _e406, vec3(_e407));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e354 = unnamed_1.bakedLight[0i];
    let _e357 = (*x);
    let _e358 = (*y);
    let _e361 = textureLoad(environmentMapTexture, (vec2<i32>(_e354.xy) + vec2<i32>(_e357, _e358)), 0i);
    return _e361;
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
    var phi_4731_: bool;
    var phi_4738_: bool;

    let _e373 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e373.xyz);
    phi_4731_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e380 = unnamed_1.bakedLight[0i][2u];
        phi_4731_ = (_e380 < 0.5f);
    }
    let _e383 = phi_4731_;
    phi_4738_ = _e383;
    if !(_e383) {
        let _e386 = count[0u];
        phi_4738_ = (_e386 < 1i);
    }
    let _e389 = phi_4738_;
    if _e389 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e390 = world;
    let _e393 = unnamed_1.bakedLight[1i];
    let _e398 = unnamed_1.bakedLight[2i];
    cell = ((_e390 - _e393.xyz) / _e398.xyz);
    let _e401 = count;
    last = vec3<f32>((_e401 - vec3(1i)));
    let _e405 = cell;
    let _e407 = cell;
    let _e408 = last;
    beyond = max(-(_e405), (_e407 - _e408));
    let _e412 = beyond[0u];
    let _e414 = beyond[1u];
    let _e416 = beyond[2u];
    if (max(_e412, max(_e414, _e416)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e420 = cell;
    let _e424 = last;
    at = vec3<i32>(clamp(floor((_e420 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e424));
    let _e430 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e430) / 8i);
    let _e434 = at[2u];
    let _e436 = count[1u];
    let _e439 = at[1u];
    let _e442 = count[0u];
    let _e445 = at[0u];
    index = ((((_e434 * _e436) + _e439) * _e442) + _e445);
    let _e447 = index;
    let _e448 = columns;
    x_1 = ((_e447 - (i32(floor((f32(_e447) / f32(_e448)))) * _e448)) * 8i);
    let _e460 = unnamed_1.bakedLight[1i][3u];
    let _e462 = index;
    let _e463 = columns;
    y_1 = (i32(_e460) + ((_e462 / _e463) * 9i));
    let _e467 = x_1;
    param_3 = (_e467 + 3i);
    let _e469 = y_1;
    param_4 = _e469;
    let _e470 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e470.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e473 = (*n);
    across = vec4<f32>(1f, _e473.x, _e473.y, _e473.z);
    let _e478 = x_1;
    param_5 = _e478;
    let _e479 = y_1;
    param_6 = _e479;
    let _e480 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e481 = across;
    let _e483 = x_1;
    param_7 = (_e483 + 1i);
    let _e485 = y_1;
    param_8 = _e485;
    let _e486 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e487 = across;
    let _e489 = x_1;
    param_9 = (_e489 + 2i);
    let _e491 = y_1;
    param_10 = _e491;
    let _e492 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e493 = across;
    light_3 = vec3<f32>(dot(_e480, _e481), dot(_e486, _e487), dot(_e492, _e493));
    let _e496 = light_3;
    let _e500 = unnamed_1.skyLight[1i];
    let _e505 = unnamed.sun[3u];
    param_11 = ((max(_e496, vec3<f32>(0f, 0f, 0f)) * _e500.xyz) * _e505);
    let _e507 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e507;
}

fn debugDraw_u0028_() -> i32 {
    let _e351 = surfaceMode[2u];
    return i32(_e351);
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
    let _e365 = (*view);
    if (_e365 == 1i) {
        let _e367 = (*base);
        param_12 = _e367;
        let _e368 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e368;
    } else {
        let _e369 = (*view);
        if (_e369 == 2i) {
            let _e371 = (*n_1);
            c_3 = clamp(((_e371 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e378 = (*view);
            if (_e378 == 3i) {
                let _e380 = (*roughness);
                c_3 = vec3(_e380);
            } else {
                let _e382 = (*view);
                if (_e382 == 4i) {
                    let _e384 = world;
                    let _e386 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e384, _e386.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e395 = (*view);
                    if (_e395 == 5i) {
                        let _e397 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e397 + 1i)) * 10368889u) & 16777215u);
                        let _e402 = id;
                        let _e406 = id;
                        let _e411 = id;
                        c_3 = (vec3<f32>(f32((_e402 >> u32(16i))), f32(((_e406 >> u32(8i)) & 255u)), f32((_e411 & 255u))) / vec3(255f));
                    } else {
                        let _e417 = (*view);
                        if (_e417 == 6i) {
                            let _e419 = (*direct);
                            param_13 = _e419;
                            let _e420 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e420;
                        } else {
                            let _e421 = (*view);
                            if (_e421 == 7i) {
                                let _e423 = (*indirect);
                                param_14 = _e423;
                                let _e424 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e424;
                            } else {
                                let _e425 = (*view);
                                if (_e425 == 8i) {
                                    let _e427 = (*reflection);
                                    param_15 = _e427;
                                    let _e428 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e428;
                                } else {
                                    let _e429 = (*view);
                                    if (_e429 == 9i) {
                                        let _e431 = (*shadow);
                                        c_3 = vec3(_e431);
                                    } else {
                                        let _e433 = (*view);
                                        if (_e433 == 12i) {
                                            let _e435 = (*n_1);
                                            param_16 = _e435;
                                            let _e436 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e436;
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
    let _e437 = c_3;
    return vec4<f32>(_e437.x, _e437.y, _e437.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e356 = unnamed_1.rainMap[2i][1u];
    side = i32(_e356);
    let _e358 = side;
    let _e360 = (*at_1);
    (*at_1) = (_e360 & vec2((_e358 - 1i)));
    let _e363 = (*layer);
    let _e364 = side;
    let _e370 = (*at_1)[0u];
    let _e375 = (*at_1)[1u];
    let _e377 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e363 * (_e364 >> u32(2i)))) + (_e370 >> u32(2i))), _e375), 0i);
    let _e379 = (*at_1)[0u];
    let _e380 = (_e379 & 3i);
    return select(select(select(_e377[0i], _e377[1i], (1i == _e380)), _e377[2i], (2i == _e380)), _e377[3i], (3i == _e380));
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
    var phi_3259_: bool;

    let _e371 = (*layer_1);
    if (_e371 == 0i) {
        let _e376 = unnamed_1.rainMap[2i][2u];
        local_2 = _e376;
    } else {
        let _e380 = unnamed_1.rainMap[2i][3u];
        local_2 = _e380;
    }
    let _e381 = local_2;
    if (_e381 < 0.5f) {
        return 0f;
    }
    let _e383 = (*layer_1);
    let _e386 = unnamed_1.rainMap[_e383];
    window = _e386;
    let _e387 = (*p);
    let _e389 = window;
    let _e392 = (*p)[1u];
    let _e398 = unnamed_1.rainMap[2i][0u];
    let _e401 = (*n_2);
    at_2 = ((((_e387.xz + (_e389.zw * _e392)) / vec2(_e398)) + (_e401.xz * 1.5f)) - vec2(0.5f));
    let _e408 = (*p)[1u];
    let _e412 = unnamed_1.rainMap[2i][0u];
    let _e415 = (*n_2)[1u];
    height = (_e408 + ((1.5f * _e412) * _e415));
    let _e418 = at_2;
    first = floor(_e418);
    let _e420 = first;
    let _e421 = window;
    inside = (_e420 - _e421.xy);
    let _e424 = inside;
    let _e426 = any((_e424 < vec2<f32>(0f, 0f)));
    phi_3259_ = _e426;
    if !(_e426) {
        let _e428 = inside;
        let _e432 = unnamed_1.rainMap[2i][1u];
        phi_3259_ = any((_e428 >= vec2((_e432 - 1f))));
    }
    let _e438 = phi_3259_;
    if _e438 {
        return 0f;
    }
    let _e439 = first;
    texel = vec2<i32>(_e439);
    let _e441 = at_2;
    let _e442 = first;
    f = (_e441 - _e442);
    let _e444 = texel;
    param_17 = _e444;
    let _e445 = (*layer_1);
    param_18 = _e445;
    let _e446 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e447 = texel;
    param_19 = (_e447 + vec2<i32>(1i, 0i));
    let _e449 = (*layer_1);
    param_20 = _e449;
    let _e450 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e451 = texel;
    param_21 = (_e451 + vec2<i32>(0i, 1i));
    let _e453 = (*layer_1);
    param_22 = _e453;
    let _e454 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e455 = texel;
    param_23 = (_e455 + vec2<i32>(1i, 1i));
    let _e457 = (*layer_1);
    param_24 = _e457;
    let _e458 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e446, _e450, _e454, _e458);
    let _e460 = above;
    let _e461 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e460 > vec4(_e461)));
    let _e466 = covered[0u];
    let _e468 = covered[1u];
    let _e470 = f[0u];
    let _e473 = covered[2u];
    let _e475 = covered[3u];
    let _e477 = f[0u];
    let _e480 = f[1u];
    return mix(mix(_e466, _e468, _e470), mix(_e473, _e475, _e477), _e480);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e354 = (*v);
    let _e355 = (*v);
    length2_ = dot(_e354, _e355);
    let _e357 = length2_;
    if (_e357 > 0.00000000000000000001f) {
        let _e359 = (*v);
        let _e360 = length2_;
        local_3 = (_e359 * inverseSqrt(_e360));
    } else {
        let _e363 = (*fallback);
        local_3 = _e363;
    }
    let _e364 = local_3;
    return _e364;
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

    let _e364 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e364);
    let _e368 = unnamed_1.weatherData[2i];
    let _e373 = unnamed_1.weatherData[3i][3u];
    slant = (_e368.xy / vec2(max(_e373, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e377 = i;
        if (_e377 < 8i) {
            let _e379 = i;
            let _e380 = count_1;
            if (_e379 >= _e380) {
                break;
            }
            let _e382 = i;
            let _e387 = unnamed_1.weatherData[(4i + (2i * _e382))];
            lo = _e387.xyz;
            let _e389 = i;
            let _e394 = unnamed_1.weatherData[(5i + (2i * _e389))];
            hi = _e394.xyz;
            let _e397 = lo[1u];
            let _e399 = (*p_1)[1u];
            h = (_e397 - _e399);
            let _e401 = h;
            if (_e401 < 0f) {
                continue;
            }
            let _e403 = (*p_1);
            let _e405 = slant;
            let _e406 = h;
            q = (_e403.xz - (_e405 * _e406));
            let _e410 = q[0u];
            let _e412 = lo[0u];
            let _e415 = hi[0u];
            let _e417 = q[0u];
            let _e421 = q[1u];
            let _e423 = lo[2u];
            let _e426 = hi[2u];
            let _e428 = q[1u];
            inside_1 = min(min((_e410 - _e412), (_e415 - _e417)), min((_e421 - _e423), (_e426 - _e428)));
            let _e432 = h;
            edge = (0.08f + (0.03f * _e432));
            let _e435 = cover;
            let _e436 = edge;
            let _e438 = edge;
            let _e439 = inside_1;
            cover = max(_e435, smoothstep(-(_e436), _e438, _e439));
            continue;
        } else {
            break;
        }
        continuing {
            let _e442 = i;
            i = (_e442 + 1i);
        }
    }
    let _e444 = cover;
    return _e444;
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

    let _e366 = unnamed_1.weatherData[1i][2u];
    flash = _e366;
    let _e367 = flash;
    if (NO_WEATHER || (_e367 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e370 = world;
    param_25 = _e370;
    let _e371 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e372 = surfaceNormal;
    param_26 = _e372;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e373 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e374 = world;
    param_28 = _e374;
    param_29 = _e373;
    param_30 = 0i;
    let _e375 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e371, _e375);
    let _e377 = cover_1;
    open = (1f - (0.75f * _e377));
    let _e380 = flash;
    let _e381 = open;
    let _e385 = unnamed_1.weatherData[3i];
    let _e388 = (*base_1);
    let _e390 = (*metallic);
    let _e393 = (*ao);
    let _e396 = (*n_3)[1u];
    return (((((_e385.xyz * (_e380 * _e381)) * _e388) * (1f - _e390)) * _e393) * (0.35f + (0.65f * max(_e396, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e352 = (*uv_1);
    let _e353 = (*pitch);
    let _e358 = (*pitch);
    return ((vec2(1f) + (_e352 * (_e353 - 2f))) / vec2(_e358));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3790_: bool;

    let _e352 = (*ray);
    a = abs(_e352);
    let _e355 = a[0u];
    let _e357 = a[1u];
    let _e358 = (_e355 >= _e357);
    phi_3790_ = _e358;
    if _e358 {
        let _e360 = a[0u];
        let _e362 = a[2u];
        phi_3790_ = (_e360 >= _e362);
    }
    let _e365 = phi_3790_;
    if _e365 {
        let _e367 = (*ray)[0u];
        return select(1i, 0i, (_e367 >= 0f));
    }
    let _e371 = a[1u];
    let _e373 = a[2u];
    if (_e371 >= _e373) {
        let _e376 = (*ray)[1u];
        return select(3i, 2i, (_e376 >= 0f));
    }
    let _e380 = (*ray)[2u];
    return select(5i, 4i, (_e380 >= 0f));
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

    let _e360 = (*d_1);
    param_31 = _e360;
    let _e361 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e361;
    let _e362 = face;
    if (_e362 < 2i) {
        let _e364 = face;
        if (_e364 == 0i) {
            let _e367 = (*d_1)[2u];
            local_4 = -(_e367);
        } else {
            let _e370 = (*d_1)[2u];
            local_4 = _e370;
        }
        let _e371 = local_4;
        let _e373 = (*d_1)[1u];
        let _e377 = (*d_1)[0u];
        st = (vec2<f32>(_e371, -(_e373)) / vec2(abs(_e377)));
    } else {
        let _e381 = face;
        if (_e381 < 4i) {
            let _e384 = (*d_1)[0u];
            let _e385 = face;
            if (_e385 == 2i) {
                let _e388 = (*d_1)[2u];
                local_5 = _e388;
            } else {
                let _e390 = (*d_1)[2u];
                local_5 = -(_e390);
            }
            let _e392 = local_5;
            let _e395 = (*d_1)[1u];
            st = (vec2<f32>(_e384, _e392) / vec2(abs(_e395)));
        } else {
            let _e399 = face;
            if (_e399 == 4i) {
                let _e402 = (*d_1)[0u];
                local_6 = _e402;
            } else {
                let _e404 = (*d_1)[0u];
                local_6 = -(_e404);
            }
            let _e406 = local_6;
            let _e408 = (*d_1)[1u];
            let _e412 = (*d_1)[2u];
            st = (vec2<f32>(_e406, -(_e408)) / vec2(abs(_e412)));
        }
    }
    let _e416 = face;
    let _e419 = st;
    param_32 = ((_e419 * 0.5f) + vec2(0.5f));
    let _e423 = (*pitch_1);
    param_33 = _e423;
    let _e424 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e416), 0f) + _e424);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var top: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e360 = (*area)[2u];
    side_1 = _e360;
    top = 0f;
    i_1 = 0i;
    loop {
        let _e361 = i_1;
        let _e362 = (*level);
        if (_e361 < _e362) {
            let _e364 = side_1;
            let _e366 = top;
            top = (_e366 + (_e364 + 2f));
            let _e368 = side_1;
            side_1 = max((0.5f * _e368), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e371 = i_1;
            i_1 = (_e371 + 1i);
        }
    }
    let _e373 = side_1;
    let _e375 = (*d_2);
    param_34 = _e375;
    param_35 = (_e373 + 2f);
    let _e376 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e377 = side_1;
    at_3 = (_e376 * (_e377 + 2f));
    let _e380 = (*area);
    let _e383 = at_3[0u];
    let _e385 = at_3[1u];
    let _e386 = top;
    let _e390 = textureDimensions(environmentMapTexture, 0i);
    let _e394 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e380.xy + vec2<f32>(_e383, (_e385 + _e386))) / vec2<f32>(vec2<i32>(_e390))), 0f);
    return _e394;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var sum: vec4<f32>;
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
    var bend: f32;
    var arc: f32;
    var steps: i32;
    var open_1: bool;
    var param_36: vec4<f32>;
    var param_37: vec3<f32>;
    var param_38: i32;
    var hidden: bool;
    var last_1: f32;
    var hit_1: f32;
    var texel_1: f32;
    var edge_1: f32;
    var gap_1: f32;
    var there: f32;
    var run: f32;
    var at_4: vec3<f32>;
    var k: i32;
    var angle: f32;
    var d_3: vec3<f32>;
    var far: f32;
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
    var blur: f32;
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
    var phi_7281_: bool;
    var phi_7628_: bool;

    sum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e418 = sum;
        return _e418;
    }
    let _e422 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e422);
    i_2 = 0i;
    loop {
        let _e424 = i_2;
        if (_e424 < 4i) {
            let _e426 = i_2;
            let _e427 = count_2;
            let _e428 = (_e426 >= _e427);
            phi_7281_ = _e428;
            if !(_e428) {
                let _e431 = sum[3u];
                phi_7281_ = (_e431 >= 1f);
            }
            let _e434 = phi_7281_;
            if _e434 {
                break;
            }
            let _e435 = i_2;
            let _e440 = unnamed_1.liveProbes[(1i + (3i * _e435))];
            shape = _e440;
            let _e441 = i_2;
            let _e446 = unnamed_1.liveProbes[(2i + (3i * _e441))];
            size = _e446;
            let _e447 = i_2;
            let _e452 = unnamed_1.liveProbes[(3i + (3i * _e447))];
            area_1 = _e452;
            let _e453 = size;
            let _e455 = world;
            let _e456 = shape;
            inside_2 = (_e453.xyz - abs((_e455 - _e456.xyz)));
            let _e462 = inside_2[0u];
            let _e464 = inside_2[1u];
            let _e466 = inside_2[2u];
            margin = min(_e462, min(_e464, _e466));
            let _e469 = margin;
            if (_e469 <= 0f) {
                continue;
            }
            let _e472 = shape[3u];
            if (_e472 > 0f) {
                let _e474 = margin;
                let _e476 = shape[3u];
                local_7 = min((_e474 / _e476), 1f);
            } else {
                local_7 = 1f;
            }
            let _e479 = local_7;
            let _e481 = sum[3u];
            w = min(_e479, (1f - _e481));
            let _e484 = world;
            let _e485 = shape;
            from_ = (_e484 - _e485.xyz);
            let _e488 = from_;
            let _e489 = (*n_4);
            let _e490 = from_;
            start = (_e488 + (_e489 * (0.02f + (0.01f * length(_e490)))));
            let _e496 = start;
            away_1 = length(_e496);
            let _e498 = start;
            let _e499 = away_1;
            side_2 = (_e498 / vec3(_e499));
            let _e502 = (*r);
            let _e503 = (*r);
            let _e504 = side_2;
            let _e506 = side_2;
            across_1 = (_e502 - (_e506 * dot(_e503, _e504)));
            let _e509 = across_1;
            bend = length(_e509);
            let _e511 = bend;
            let _e512 = (*r);
            let _e513 = side_2;
            arc = atan2(_e511, dot(_e512, _e513));
            let _e516 = bend;
            let _e518 = across_1;
            across_1 = (_e518 / vec3(max(_e516, 0.0001f)));
            let _e521 = arc;
            steps = i32(clamp(ceil((_e521 * 14f)), 2f, 40f));
            let _e526 = away_1;
            let _e527 = area_1;
            param_36 = _e527;
            let _e528 = side_2;
            param_37 = _e528;
            param_38 = 0i;
            let _e529 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
            open_1 = ((_e526 * _e529.w) < 1.04f);
            let _e533 = open_1;
            hidden = !(_e533);
            last_1 = 0f;
            hit_1 = -1f;
            let _e536 = area_1[2u];
            texel_1 = (3f / _e536);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            there = 0f;
            run = 0f;
            let _e538 = (*r);
            at_4 = _e538;
            k = 1i;
            loop {
                let _e539 = k;
                if (_e539 <= 40i) {
                    let _e541 = k;
                    let _e542 = steps;
                    if (_e541 > _e542) {
                        break;
                    }
                    let _e544 = arc;
                    let _e545 = k;
                    let _e548 = steps;
                    angle = ((_e544 * f32(_e545)) / f32(_e548));
                    let _e551 = angle;
                    let _e553 = side_2;
                    let _e555 = angle;
                    let _e557 = across_1;
                    d_3 = ((_e553 * cos(_e551)) + (_e557 * sin(_e555)));
                    let _e560 = away_1;
                    let _e561 = bend;
                    let _e563 = arc;
                    let _e564 = angle;
                    far = ((_e560 * _e561) / max(sin((_e563 - _e564)), 0.00001f));
                    let _e569 = far;
                    let _e570 = area_1;
                    param_39 = _e570;
                    let _e571 = d_3;
                    param_40 = _e571;
                    param_41 = 0i;
                    let _e572 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                    if ((_e569 * _e572.w) <= 1.02f) {
                        open_1 = true;
                        hidden = false;
                        let _e576 = d_3;
                        at_4 = _e576;
                    } else {
                        let _e577 = open_1;
                        if _e577 {
                            let _e578 = last_1;
                            lo_1 = _e578;
                            let _e579 = angle;
                            hi_1 = _e579;
                            b = 0i;
                            loop {
                                let _e580 = b;
                                if (_e580 < 5i) {
                                    let _e582 = lo_1;
                                    let _e583 = hi_1;
                                    mid = (0.5f * (_e582 + _e583));
                                    let _e586 = mid;
                                    let _e588 = side_2;
                                    let _e590 = mid;
                                    let _e592 = across_1;
                                    d_3 = ((_e588 * cos(_e586)) + (_e592 * sin(_e590)));
                                    let _e595 = away_1;
                                    let _e596 = bend;
                                    let _e598 = area_1;
                                    param_42 = _e598;
                                    let _e599 = d_3;
                                    param_43 = _e599;
                                    param_44 = 0i;
                                    let _e600 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                                    let _e603 = arc;
                                    let _e604 = mid;
                                    if (((_e595 * _e596) * _e600.w) > sin((_e603 - _e604))) {
                                        let _e608 = mid;
                                        hi_1 = _e608;
                                    } else {
                                        let _e609 = mid;
                                        lo_1 = _e609;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e610 = b;
                                    b = (_e610 + 1i);
                                }
                            }
                            let _e612 = hi_1;
                            let _e613 = texel_1;
                            let _e616 = side_2;
                            let _e618 = hi_1;
                            let _e619 = texel_1;
                            let _e622 = across_1;
                            let _e625 = area_1;
                            param_45 = _e625;
                            param_46 = ((_e616 * cos((_e612 + _e613))) + (_e622 * sin((_e618 + _e619))));
                            param_47 = 0i;
                            let _e626 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
                            beyond_1 = _e626.w;
                            let _e628 = away_1;
                            let _e629 = hi_1;
                            let _e632 = arc;
                            let _e633 = hi_1;
                            run = ((_e628 * sin(_e629)) / max(sin((_e632 - _e633)), 0.00001f));
                            let _e638 = hi_1;
                            let _e639 = texel_1;
                            let _e642 = side_2;
                            let _e644 = hi_1;
                            let _e645 = texel_1;
                            let _e648 = across_1;
                            at_4 = ((_e642 * cos((_e638 - _e639))) + (_e648 * sin((_e644 - _e645))));
                            let _e651 = area_1;
                            param_48 = _e651;
                            let _e652 = at_4;
                            param_49 = _e652;
                            param_50 = 0i;
                            let _e653 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                            let _e655 = beyond_1;
                            if (_e653.w > (0.85f * _e655)) {
                                let _e658 = hi_1;
                                let _e660 = side_2;
                                let _e662 = hi_1;
                                let _e664 = across_1;
                                at_4 = ((_e660 * cos(_e658)) + (_e664 * sin(_e662)));
                                let _e667 = run;
                                hit_1 = _e667;
                                break;
                            }
                            open_1 = false;
                            let _e668 = hi_1;
                            edge_1 = _e668;
                            let _e669 = beyond_1;
                            there = (1f / max(_e669, 0.0001f));
                            let _e672 = away_1;
                            let _e673 = bend;
                            let _e675 = arc;
                            let _e676 = hi_1;
                            let _e681 = there;
                            gap_1 = (((_e672 * _e673) / max(sin((_e675 - _e676)), 0.00001f)) - _e681);
                        }
                    }
                    let _e683 = open_1;
                    let _e684 = !(_e683);
                    phi_7628_ = _e684;
                    if _e684 {
                        let _e685 = gap_1;
                        let _e686 = angle;
                        let _e687 = edge_1;
                        let _e690 = there;
                        phi_7628_ = (_e685 < min(((0.7f * (_e686 - _e687)) * _e690), 1f));
                    }
                    let _e695 = phi_7628_;
                    if _e695 {
                        let _e696 = edge_1;
                        let _e697 = texel_1;
                        let _e700 = side_2;
                        let _e702 = edge_1;
                        let _e703 = texel_1;
                        let _e706 = across_1;
                        at_4 = ((_e700 * cos((_e696 + _e697))) + (_e706 * sin((_e702 + _e703))));
                        let _e709 = run;
                        hit_1 = _e709;
                        break;
                    }
                    let _e710 = angle;
                    last_1 = _e710;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e711 = k;
                    k = (_e711 + 1i);
                }
            }
            let _e713 = hidden;
            if _e713 {
                let _e714 = (*roughness_1);
                local_8 = max(_e714, 0.5f);
            } else {
                let _e716 = (*roughness_1);
                local_8 = _e716;
            }
            let _e717 = local_8;
            blur = _e717;
            let _e718 = hit_1;
            if (_e718 >= 0f) {
                let _e720 = (*roughness_1);
                let _e721 = hit_1;
                let _e722 = area_1;
                param_51 = _e722;
                let _e723 = at_4;
                param_52 = _e723;
                param_53 = 0i;
                let _e724 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                blur = min((_e720 * sqrt(min((_e721 * _e724.w), 4f))), 1f);
            }
            let _e731 = blur;
            level_1 = (5f * _e731);
            let _e733 = level_1;
            let _e736 = area_1;
            param_54 = _e736;
            let _e737 = at_4;
            param_55 = _e737;
            param_56 = i32(floor(_e733));
            let _e738 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
            let _e740 = level_1;
            let _e743 = area_1;
            param_57 = _e743;
            let _e744 = at_4;
            param_58 = _e744;
            param_59 = i32(ceil(_e740));
            let _e745 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
            let _e747 = level_1;
            light_4 = mix(_e738.xyz, _e745.xyz, vec3(fract(_e747)));
            let _e751 = light_4;
            let _e753 = size[3u];
            let _e754 = (_e751 * _e753);
            let _e759 = w;
            let _e761 = sum;
            sum = (_e761 + (vec4<f32>(_e754.x, _e754.y, _e754.z, 1f) * _e759));
            continue;
        } else {
            break;
        }
        continuing {
            let _e763 = i_2;
            i_2 = (_e763 + 1i);
        }
    }
    let _e765 = sum;
    return _e765;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_60: vec3<f32>;
    var param_61: f32;

    let _e359 = unnamed_1.localLights[0i][2u];
    c_4 = _e359;
    let _e363 = unnamed_1.localLights[0i][3u];
    s = _e363;
    let _e364 = c_4;
    let _e366 = (*direction)[0u];
    let _e368 = s;
    let _e370 = (*direction)[2u];
    let _e374 = (*direction)[1u];
    let _e375 = s;
    let _e377 = (*direction)[0u];
    let _e379 = c_4;
    let _e381 = (*direction)[2u];
    param_60 = vec3<f32>(((_e364 * _e366) - (_e368 * _e370)), _e374, ((_e375 * _e377) + (_e379 * _e381)));
    let _e385 = (*pitch_2);
    param_61 = _e385;
    let _e386 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_60), (&param_61));
    return _e386;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e353 = (*face_1);
    let _e354 = (*layer_2);
    let _e359 = (*grid);
    let _e361 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e353 + vec2<f32>(0f, (6f + (8f * _e354)))) / _e359), 0f);
    return _e361.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e357 = (*roughness_2);
    row = (_e357 * 5f);
    let _e359 = (*face_2);
    let _e360 = row;
    let _e362 = (*layer_3);
    lo_2 = (_e359 + vec2<f32>(0f, (floor(_e360) + (8f * _e362))));
    let _e367 = (*face_2);
    let _e368 = row;
    let _e370 = (*layer_3);
    hi_2 = (_e367 + vec2<f32>(0f, (ceil(_e368) + (8f * _e370))));
    let _e375 = lo_2;
    let _e376 = (*grid_1);
    let _e378 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e375 / _e376), 0f);
    let _e380 = hi_2;
    let _e381 = (*grid_1);
    let _e383 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e380 / _e381), 0f);
    let _e385 = row;
    return mix(_e378.xyz, _e383.xyz, vec3(fract(_e385)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_9: vec3<f32>;

    let _e360 = (*i_3);
    let _e365 = unnamed_1.reflectionData[(4i + (2i * _e360))];
    center = _e365.xyz;
    let _e367 = (*i_3);
    let _e372 = unnamed_1.reflectionData[(5i + (2i * _e367))];
    extents = _e372.xyz;
    let _e374 = center;
    let _e375 = extents;
    let _e377 = (*p_2);
    low = ((_e374 - _e375) - _e377);
    let _e379 = center;
    let _e380 = extents;
    let _e382 = (*p_2);
    high = ((_e379 + _e380) - _e382);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e384 = axis;
        if (_e384 < 3i) {
            let _e386 = axis;
            let _e388 = (*r_1)[_e386];
            if (abs(_e388) >= 0.000001f) {
                let _e391 = t;
                let _e392 = axis;
                let _e394 = low[_e392];
                let _e395 = axis;
                let _e397 = (*r_1)[_e395];
                let _e399 = axis;
                let _e401 = high[_e399];
                let _e402 = axis;
                let _e404 = (*r_1)[_e402];
                t = min(_e391, max((_e394 / _e397), (_e401 / _e404)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e408 = axis;
            axis = (_e408 + 1i);
        }
    }
    let _e410 = t;
    if (_e410 < 100000000000000000000000000000f) {
        let _e412 = (*p_2);
        let _e413 = (*r_1);
        let _e414 = t;
        let _e418 = center;
        local_9 = ((_e412 + (_e413 * max(_e414, 0f))) - _e418);
    } else {
        let _e420 = (*r_1);
        local_9 = _e420;
    }
    let _e421 = local_9;
    return _e421;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_10: f32;

    let _e357 = (*i_4);
    let _e362 = unnamed_1.reflectionData[(4i + (2i * _e357))];
    shape_1 = _e362;
    let _e363 = (*i_4);
    let _e368 = unnamed_1.reflectionData[(5i + (2i * _e363))];
    size_1 = _e368;
    let _e369 = size_1;
    let _e371 = (*p_3);
    let _e372 = shape_1;
    inside_3 = (_e369.xyz - abs((_e371 - _e372.xyz)));
    let _e378 = inside_3[0u];
    let _e380 = inside_3[1u];
    let _e382 = inside_3[2u];
    margin_1 = min(_e378, min(_e380, _e382));
    let _e385 = margin_1;
    if (_e385 <= 0f) {
        return 0f;
    }
    let _e388 = shape_1[3u];
    if (_e388 > 0f) {
        let _e390 = margin_1;
        let _e392 = shape_1[3u];
        local_10 = min((_e390 / _e392), 1f);
    } else {
        local_10 = 1f;
    }
    let _e395 = local_10;
    return _e395;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e353 = (*d_4);
    a_1 = abs(_e353);
    let _e355 = (*d_4);
    let _e358 = a_1[0u];
    let _e360 = a_1[1u];
    let _e363 = a_1[2u];
    p_4 = (_e355.xy / vec2(((_e358 + _e360) + _e363)));
    let _e368 = (*d_4)[2u];
    if (_e368 < 0f) {
        let _e370 = p_4;
        let _e376 = p_4[0u];
        let _e380 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e370.yx)) * vec2<f32>(select(-1f, 1f, (_e376 >= 0f)), select(-1f, 1f, (_e380 >= 0f))));
    }
    let _e385 = p_4;
    return ((_e385 * 0.5f) + vec2(0.5f));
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

    let _e398 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e398.xyz);
    let _e402 = count_3[0u];
    if (_e402 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e406 = unnamed_1.bakedLight[2i];
    spacing = _e406.xyz;
    let _e408 = count_3;
    last_2 = vec3<f32>((_e408 - vec3(1i)));
    let _e412 = world;
    let _e415 = unnamed_1.bakedLight[1i];
    let _e418 = spacing;
    cell_1 = ((_e412 - _e415.xyz) / _e418);
    let _e420 = cell_1;
    let _e422 = cell_1;
    let _e423 = last_2;
    beyond_2 = max(max(-(_e420), (_e422 - _e423)), vec3<f32>(0f, 0f, 0f));
    let _e428 = beyond_2[0u];
    let _e430 = beyond_2[1u];
    let _e432 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e428, max(_e430, _e432)))), 1f);
    let _e438 = inside_4;
    if (_e438 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e441 = spacing[0u];
    let _e443 = spacing[1u];
    let _e445 = spacing[2u];
    nearest = min(_e441, min(_e443, _e445));
    let _e448 = world;
    let _e449 = (*n_5);
    let _e451 = (*v_1);
    let _e455 = nearest;
    from_1 = (_e448 + ((((_e449 * 0.6f) + (_e451 * 0.4f)) * 0.25f) * _e455));
    let _e458 = cell_1;
    let _e460 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e458), vec3<f32>(0f, 0f, 0f), _e460));
    let _e463 = cell_1;
    let _e464 = low_1;
    part = clamp((_e463 - vec3<f32>(_e464)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e471 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e471) / 8i);
    let _e474 = (*n_5);
    across_2 = vec4<f32>(1f, _e474.x, _e474.y, _e474.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e479 = i_5;
        if (_e479 < 8i) {
            let _e481 = i_5;
            let _e483 = i_5;
            let _e487 = i_5;
            corner = vec3<i32>((_e481 & 1i), ((_e483 >> u32(1i)) & 1i), (_e487 >> u32(2i)));
            let _e491 = part;
            let _e494 = part;
            let _e495 = corner;
            share = mix((vec3(1f) - _e491), _e494, vec3<f32>(_e495));
            let _e499 = share[0u];
            let _e501 = share[1u];
            let _e504 = share[2u];
            weight = ((_e499 * _e501) * _e504);
            let _e506 = weight;
            if (_e506 < 0.0001f) {
                continue;
            }
            let _e508 = low_1;
            let _e509 = corner;
            let _e511 = count_3;
            at_5 = min((_e508 + _e509), (_e511 - vec3(1i)));
            let _e516 = at_5[2u];
            let _e518 = count_3[1u];
            let _e521 = at_5[1u];
            let _e524 = count_3[0u];
            let _e527 = at_5[0u];
            index_1 = ((((_e516 * _e518) + _e521) * _e524) + _e527);
            let _e529 = index_1;
            let _e530 = columns_1;
            x_2 = ((_e529 - (i32(floor((f32(_e529) / f32(_e530)))) * _e530)) * 8i);
            let _e542 = unnamed_1.bakedLight[1i][3u];
            let _e544 = index_1;
            let _e545 = columns_1;
            y_2 = (i32(_e542) + ((_e544 / _e545) * 9i));
            let _e551 = unnamed_1.bakedLight[1i];
            let _e553 = at_5;
            let _e555 = spacing;
            probe = (_e551.xyz + (vec3<f32>(_e553) * _e555));
            let _e558 = probe;
            let _e559 = world;
            param_62 = (_e558 - _e559);
            let _e561 = (*n_5);
            param_63 = _e561;
            let _e562 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_62), (&param_63));
            let _e563 = (*n_5);
            facing = ((0.5f * dot(_e562, _e563)) + 0.5f);
            let _e567 = facing;
            let _e568 = facing;
            let _e571 = weight;
            weight = (_e571 * ((_e567 * _e568) + 0.05f));
            let _e573 = from_1;
            let _e574 = probe;
            away_2 = (_e573 - _e574);
            let _e576 = away_2;
            range = length(_e576);
            let _e578 = x_2;
            let _e580 = y_2;
            let _e586 = away_2;
            param_64 = _e586;
            let _e587 = (*n_5);
            param_65 = _e587;
            let _e588 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
            param_66 = _e588;
            let _e589 = octahedral_u0028_vf3_u003b((&param_66));
            tile = ((vec2<f32>(f32(_e578), f32((_e580 + 1i))) + vec2(1f)) + (_e589 * 6f));
            let _e594 = unnamed_1.bakedLight[0i];
            let _e596 = tile;
            let _e598 = textureDimensions(environmentMapTexture, 0i);
            let _e602 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e594.xy + _e596) / vec2<f32>(vec2<i32>(_e598))), 0f);
            moments = _e602.xy;
            let _e604 = range;
            let _e606 = moments[0u];
            if (_e604 > _e606) {
                let _e609 = moments[1u];
                let _e611 = moments[0u];
                let _e613 = moments[0u];
                variance = abs((_e609 - (_e611 * _e613)));
                let _e617 = range;
                let _e619 = moments[0u];
                past = (_e617 - _e619);
                let _e621 = variance;
                let _e622 = variance;
                let _e623 = past;
                let _e624 = past;
                seen = (_e621 / max((_e622 + (_e623 * _e624)), 0.00000001f));
                let _e629 = seen;
                let _e630 = seen;
                let _e632 = seen;
                let _e635 = weight;
                weight = (_e635 * max(((_e629 * _e630) * _e632), 0.0001f));
            }
            let _e637 = x_2;
            param_67 = (_e637 + 3i);
            let _e639 = y_2;
            param_68 = _e639;
            let _e640 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_67), (&param_68));
            if (_e640.x < 0.5f) {
                let _e643 = weight;
                weight = (_e643 * 0.001f);
            }
            let _e645 = weight;
            let _e646 = x_2;
            param_69 = _e646;
            let _e647 = y_2;
            param_70 = _e647;
            let _e648 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_69), (&param_70));
            let _e649 = across_2;
            let _e651 = x_2;
            param_71 = (_e651 + 1i);
            let _e653 = y_2;
            param_72 = _e653;
            let _e654 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_71), (&param_72));
            let _e655 = across_2;
            let _e657 = x_2;
            param_73 = (_e657 + 2i);
            let _e659 = y_2;
            param_74 = _e659;
            let _e660 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
            let _e661 = across_2;
            let _e666 = light_5;
            light_5 = (_e666 + (max(vec3<f32>(dot(_e648, _e649), dot(_e654, _e655), dot(_e660, _e661)), vec3<f32>(0f, 0f, 0f)) * _e645));
            let _e668 = weight;
            let _e669 = total;
            total = (_e669 + _e668);
            continue;
        } else {
            break;
        }
        continuing {
            let _e671 = i_5;
            i_5 = (_e671 + 1i);
        }
    }
    let _e673 = light_5;
    let _e674 = total;
    let _e677 = (_e673 / vec3(max(_e674, 0.000000000001f)));
    let _e678 = inside_4;
    return vec4<f32>(_e677.x, _e677.y, _e677.z, _e678);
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
    let _e366 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e366);
    let _e368 = chart;
    let _e369 = width;
    let _e380 = unnamed_1.bakedLight[2i][3u];
    let _e382 = chart;
    let _e383 = width;
    param_75 = (_e368 - (i32(floor((f32(_e368) / f32(_e369)))) * _e369));
    param_76 = (i32(_e380) + (_e382 / _e383));
    let _e386 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    place = _e386;
    let _e389 = unnamed_1.bakedLight[0i];
    let _e391 = place;
    let _e396 = place;
    at_6 = (((_e389.xy + _e391.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e396.zw - vec2(1f))));
    let _e402 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e402));
    let _e405 = at_6;
    let _e406 = size_2;
    let _e408 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e405 / _e406), 0f);
    light_6 = _e408.xyz;
    let _e410 = at_6;
    let _e414 = unnamed_1.bakedLight[0i][3u];
    let _e417 = size_2;
    let _e419 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e410 + vec2<f32>(0f, _e414)) / _e417), 0f);
    from_2 = _e419.xyz;
    let _e421 = from_2;
    let _e422 = surfaceNormal;
    param_77 = _e422;
    let _e423 = (*n_6);
    param_78 = _e423;
    let _e424 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
    flatLight = (1f + max(dot(_e421, _e424), 0f));
    let _e428 = light_6;
    let _e429 = from_2;
    let _e430 = (*n_6);
    let _e433 = flatLight;
    return (_e428 * clamp(((1f + dot(_e429, _e430)) / _e433), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_11: vec4<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var phi_7168_: bool;

    phi_7168_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e360 = unnamed_1.bakedLight[0i][2u];
        phi_7168_ = (_e360 < 0.5f);
    }
    let _e363 = phi_7168_;
    if _e363 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e366 = unnamed_1.skyLight[1i];
    let _e367 = _e366.xyz;
    if false {
        let _e372 = (*n_7);
        param_79 = _e372;
        let _e373 = lightmapLight_u0028_vf3_u003b((&param_79));
        local_11 = vec4<f32>(_e373.x, _e373.y, _e373.z, 1f);
    } else {
        let _e378 = (*n_7);
        param_80 = _e378;
        let _e379 = (*v_2);
        param_81 = _e379;
        let _e380 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_80), (&param_81));
        local_11 = _e380;
    }
    let _e381 = local_11;
    return (vec4<f32>(_e367.x, _e367.y, _e367.z, 1f) * _e381);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6661_: bool;

    phi_6661_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e354 = unnamed_1.reflectionData[3i][0u];
        phi_6661_ = (_e354 < 0.5f);
    }
    let _e357 = phi_6661_;
    if _e357 {
        return 1f;
    }
    let _e358 = gl_FragCoord_1;
    let _e361 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e358.xy), 0i);
    return _e361.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e352 = (*ndc_1);
    uv_2 = ((_e352.xy * 0.5f) + vec2(0.5f));
    let _e358 = uv_2[1u];
    uv_2[1u] = (1f - _e358);
    let _e361 = uv_2;
    return _e361;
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
    var phi_6038_: bool;
    var phi_6045_: bool;
    var phi_6053_: bool;
    var phi_6060_: bool;
    var phi_6218_: bool;
    var phi_6239_: bool;

    let _e409 = unnamed_1.reflectionData[0i];
    settings = _e409;
    let _e412 = unnamed_1.reflectionData[1i];
    history = _e412;
    phi_6038_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e417 = unnamed_1.reflectionData[3i][1u];
        phi_6038_ = (_e417 < 0.5f);
    }
    let _e420 = phi_6038_;
    phi_6045_ = _e420;
    if !(_e420) {
        let _e423 = history[2u];
        phi_6045_ = (_e423 < 0.5f);
    }
    let _e426 = phi_6045_;
    phi_6053_ = _e426;
    if !(_e426) {
        let _e428 = (*roughness_3);
        let _e430 = history[0u];
        phi_6053_ = (_e428 >= _e430);
    }
    let _e433 = phi_6053_;
    phi_6060_ = _e433;
    if !(_e433) {
        let _e436 = settings[0u];
        phi_6060_ = (_e436 <= 0f);
    }
    let _e439 = phi_6060_;
    if _e439 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e440 = (*v_3);
    let _e442 = (*n_8);
    r_2 = reflect(-(_e440), _e442);
    let _e445 = history[0u];
    let _e448 = history[0u];
    let _e449 = (*roughness_3);
    let _e452 = r_2;
    let _e453 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e445), _e448, _e449)) * (1f - smoothstep(0.55f, 0.9f, dot(_e452, _e453))));
    let _e458 = fade;
    if (_e458 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e461 = settings[1u];
    reach_1 = _e461;
    let _e463 = settings[3u];
    thickness = _e463;
    let _e465 = settings[2u];
    steps_1 = i32(_e465);
    let _e468 = unnamed.camera;
    let _e470 = world;
    eyeDistance = distance(_e468.xyz, _e470);
    let _e472 = world;
    let _e473 = (*n_8);
    let _e474 = eyeDistance;
    start_1 = (_e472 + (_e473 * max(0.01f, (0.002f * _e474))));
    let _e481 = unnamed_1.reflectionMatrices[0i];
    let _e482 = start_1;
    origin = (_e481 * vec4<f32>(_e482.x, _e482.y, _e482.z, 1f));
    let _e490 = unnamed_1.reflectionMatrices[0i];
    let _e491 = r_2;
    along = (_e490 * vec4<f32>(_e491.x, _e491.y, _e491.z, 0f));
    let _e498 = history[1u];
    if (_e498 < 0f) {
        local_12 = 0f;
    } else {
        let _e500 = gl_FragCoord_1;
        let _e503 = history[1u];
        local_12 = fract((52.982918f * fract(dot((_e500.xy + vec2((5.588238f * _e503))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e511 = local_12;
    early = _e511;
    last_3 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e512 = k_1;
        if (_e512 <= 64i) {
            let _e514 = k_1;
            let _e515 = steps_1;
            if (_e514 > _e515) {
                break;
            }
            let _e517 = k_1;
            let _e519 = early;
            let _e521 = steps_1;
            f_1 = ((f32(_e517) - _e519) / f32(_e521));
            let _e524 = reach_1;
            let _e525 = f_1;
            let _e527 = f_1;
            t_1 = ((_e524 * _e525) * _e527);
            let _e529 = origin;
            let _e530 = along;
            let _e531 = t_1;
            clip = (_e529 + (_e530 * _e531));
            let _e535 = clip[3u];
            if (_e535 <= 0f) {
                break;
            }
            let _e537 = clip;
            let _e540 = clip[3u];
            ndc_2 = (_e537.xyz / vec3(_e540));
            let _e543 = ndc_2;
            let _e547 = any((abs(_e543.xy) > vec2<f32>(1f, 1f)));
            phi_6218_ = _e547;
            if !(_e547) {
                let _e550 = ndc_2[2u];
                phi_6218_ = (_e550 < 0f);
            }
            let _e553 = phi_6218_;
            if _e553 {
                break;
            }
            let _e554 = ndc_2;
            param_82 = _e554;
            let _e555 = historyUV_u0028_vf3_u003b((&param_82));
            let _e556 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e555, 0f);
            d_5 = _e556.x;
            let _e558 = d_5;
            let _e559 = (_e558 > 0f);
            phi_6239_ = _e559;
            if _e559 {
                let _e560 = d_5;
                let _e562 = ndc_2[2u];
                phi_6239_ = (_e560 > _e562);
            }
            let _e565 = phi_6239_;
            if _e565 {
                let _e568 = unnamed_1.reflectionMatrices[1i];
                let _e569 = ndc_2;
                let _e570 = _e569.xy;
                let _e571 = d_5;
                h_1 = (_e568 * vec4<f32>(_e570.x, _e570.y, _e571, 1f));
                let _e577 = unnamed.camera;
                let _e579 = start_1;
                let _e580 = r_2;
                let _e581 = t_1;
                let _e586 = unnamed.camera;
                let _e588 = h_1;
                let _e591 = h_1[3u];
                gap_2 = (distance(_e577.xyz, (_e579 + (_e580 * _e581))) - distance(_e586.xyz, (_e588.xyz / vec3(_e591))));
                let _e596 = gap_2;
                let _e597 = thickness;
                let _e598 = t_1;
                let _e599 = last_3;
                if (_e596 < (_e597 + (_e598 - _e599))) {
                    let _e603 = t_1;
                    found = _e603;
                    break;
                }
            }
            let _e604 = t_1;
            last_3 = _e604;
            continue;
        } else {
            break;
        }
        continuing {
            let _e605 = k_1;
            k_1 = (_e605 + 1i);
        }
    }
    let _e607 = found;
    if (_e607 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e609 = last_3;
    lo_3 = _e609;
    let _e610 = found;
    hi_3 = _e610;
    k_2 = 0i;
    loop {
        let _e611 = k_2;
        if (_e611 < 6i) {
            let _e613 = lo_3;
            let _e614 = hi_3;
            mid_1 = (0.5f * (_e613 + _e614));
            let _e617 = origin;
            let _e618 = along;
            let _e619 = mid_1;
            clip_1 = (_e617 + (_e618 * _e619));
            let _e622 = clip_1;
            let _e625 = clip_1[3u];
            ndc_3 = (_e622.xyz / vec3(_e625));
            let _e628 = ndc_3;
            param_83 = _e628;
            let _e629 = historyUV_u0028_vf3_u003b((&param_83));
            let _e630 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e629, 0f);
            d_6 = _e630.x;
            let _e632 = d_6;
            let _e634 = ndc_3[2u];
            if (_e632 > _e634) {
                let _e636 = mid_1;
                hi_3 = _e636;
            } else {
                let _e637 = mid_1;
                lo_3 = _e637;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e638 = k_2;
            k_2 = (_e638 + 1i);
        }
    }
    let _e640 = origin;
    let _e641 = along;
    let _e642 = hi_3;
    clip_2 = (_e640 + (_e641 * _e642));
    let _e645 = clip_2;
    let _e648 = clip_2[3u];
    ndc_4 = (_e645.xyz / vec3(_e648));
    let _e651 = ndc_4;
    param_84 = _e651;
    let _e652 = historyUV_u0028_vf3_u003b((&param_84));
    uv_3 = _e652;
    let _e653 = uv_3;
    let _e654 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e653, 0f);
    d_7 = _e654.x;
    let _e656 = d_7;
    if (_e656 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e660 = unnamed_1.reflectionMatrices[1i];
    let _e661 = ndc_4;
    let _e662 = _e661.xy;
    let _e663 = d_7;
    h_2 = (_e660 * vec4<f32>(_e662.x, _e662.y, _e663, 1f));
    let _e668 = h_2;
    let _e671 = h_2[3u];
    hit_2 = (_e668.xyz / vec3(_e671));
    let _e676 = unnamed_1.reflectionMatrices[2i];
    let _e677 = hit_2;
    before = (_e676 * vec4<f32>(_e677.x, _e677.y, _e677.z, 1f));
    let _e684 = before[3u];
    if (_e684 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e686 = before;
    let _e689 = before[3u];
    previous = (_e686.xyz / vec3(_e689));
    let _e692 = previous;
    if any((abs(_e692.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e697 = previous;
    param_85 = _e697;
    let _e698 = historyUV_u0028_vf3_u003b((&param_85));
    back = _e698;
    let _e699 = back;
    let _e700 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e699, 0f);
    pd = _e700.x;
    let _e702 = pd;
    if (_e702 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e706 = unnamed_1.reflectionMatrices[3i];
    let _e707 = previous;
    let _e708 = _e707.xy;
    let _e709 = pd;
    ph = (_e706 * vec4<f32>(_e708.x, _e708.y, _e709, 1f));
    let _e714 = thickness;
    let _e717 = unnamed.camera;
    let _e719 = hit_2;
    tolerance = max((0.5f * _e714), (0.02f * distance(_e717.xyz, _e719)));
    let _e723 = ph;
    let _e726 = ph[3u];
    let _e729 = hit_2;
    let _e731 = tolerance;
    if (distance((_e723.xyz / vec3(_e726)), _e729) > _e731) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e733 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e733));
    let _e736 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e736));
    let _e741 = back;
    let _e742 = size_3;
    let _e745 = limit;
    let _e747 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e741, (vec2(0.5f) / _e742), _e745), 0f);
    c_5 = _e747.xyz;
    let _e749 = (*roughness_3);
    let _e750 = (*roughness_3);
    let _e752 = hi_3;
    let _e755 = unnamed.camera;
    let _e757 = hit_2;
    spread = min((((_e749 * _e750) * _e752) / max(distance(_e755.xyz, _e757), 0.1f)), 0.05f);
    let _e762 = spread;
    let _e764 = size_3[1u];
    if ((_e762 * _e764) >= 1f) {
        let _e767 = spread;
        let _e769 = size_3[1u];
        let _e772 = size_3[0u];
        let _e774 = spread;
        o = vec2<f32>(((_e767 * _e769) / _e772), _e774);
        let _e776 = back;
        let _e777 = o;
        let _e779 = size_3;
        let _e782 = limit;
        let _e784 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e776 + _e777), (vec2(0.5f) / _e779), _e782), 0f);
        let _e786 = c_5;
        c_5 = (_e786 + _e784.xyz);
        let _e788 = back;
        let _e789 = o;
        let _e791 = size_3;
        let _e794 = limit;
        let _e796 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e788 - _e789), (vec2(0.5f) / _e791), _e794), 0f);
        let _e798 = c_5;
        c_5 = (_e798 + _e796.xyz);
        let _e800 = back;
        let _e802 = o[0u];
        let _e804 = o[1u];
        let _e808 = size_3;
        let _e811 = limit;
        let _e813 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e800 + vec2<f32>(_e802, -(_e804))), (vec2(0.5f) / _e808), _e811), 0f);
        let _e815 = c_5;
        c_5 = (_e815 + _e813.xyz);
        let _e817 = back;
        let _e819 = o[0u];
        let _e822 = o[1u];
        let _e825 = size_3;
        let _e828 = limit;
        let _e830 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e817 + vec2<f32>(-(_e819), _e822)), (vec2(0.5f) / _e825), _e828), 0f);
        let _e832 = c_5;
        c_5 = (_e832 + _e830.xyz);
        let _e834 = c_5;
        c_5 = (_e834 * 0.2f);
    }
    let _e837 = surfaceMode[1u];
    if (_e837 < 0.5f) {
        let _e839 = c_5;
        param_86 = _e839;
        let _e840 = srgbToLinear_u0028_vf3_u003b((&param_86));
        c_5 = _e840;
    }
    let _e843 = unnamed.sun[3u];
    let _e845 = c_5;
    c_5 = (_e845 / vec3(max(_e843, 0.000001f)));
    let _e848 = uv_3;
    let _e849 = uv_3;
    let _e853 = back;
    let _e854 = back;
    edge_2 = min(min(_e848, (vec2(1f) - _e849)), min(_e853, (vec2(1f) - _e854)));
    let _e859 = fade;
    let _e861 = edge_2[0u];
    let _e863 = edge_2[1u];
    confidence = (_e859 * smoothstep(0f, 0.06f, min(_e861, _e863)));
    let _e867 = hi_3;
    let _e868 = reach_1;
    let _e872 = confidence;
    confidence = (_e872 * (1f - smoothstep(0.75f, 1f, (_e867 / _e868))));
    let _e874 = c_5;
    let _e875 = max(_e874, vec3<f32>(0f, 0f, 0f));
    let _e876 = confidence;
    let _e878 = settings[0u];
    return vec4<f32>(_e875.x, _e875.y, _e875.z, (_e876 * _e878));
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
    var live: vec4<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var lut: vec2<f32>;
    var param_122: vec2<f32>;
    var param_123: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e424 = unnamed_1.localLights[0i][1u];
    intensity = _e424;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e425 = (*n_9);
    param_87 = _e425;
    let _e426 = (*v_4);
    param_88 = _e426;
    let _e427 = (*roughness_4);
    param_89 = _e427;
    let _e428 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_87), (&param_88), (&param_89));
    traced = _e428;
    let _e429 = screenOcclusion_u0028_();
    let _e430 = (*ao_1);
    (*ao_1) = (_e430 * _e429);
    let _e432 = (*n_9);
    param_90 = _e432;
    let _e433 = (*v_4);
    param_91 = _e433;
    let _e434 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_90), (&param_91));
    baked = _e434;
    let _e435 = intensity;
    if (_e435 < 0f) {
        let _e437 = baked;
        let _e440 = baked[3u];
        let _e443 = (*base_2);
        let _e445 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e437.xyz, vec3(_e440)) * _e443) * (1f - _e445));
        let _e449 = traced[3u];
        if (_e449 > 0f) {
            let _e451 = (*n_9);
            let _e452 = (*v_4);
            nv = clamp(dot(_e451, _e452), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e455 = (*roughness_4);
            let _e456 = c0_;
            let _e458 = c1_;
            q_1 = ((_e456 * _e455) + _e458);
            let _e461 = q_1[0u];
            let _e463 = q_1[0u];
            let _e465 = nv;
            let _e470 = q_1[0u];
            let _e473 = q_1[1u];
            a004_ = ((min((_e461 * _e463), exp2((-9.28f * _e465))) * _e470) + _e473);
            let _e475 = a004_;
            let _e477 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e475) + _e477.zw);
            let _e480 = traced;
            let _e483 = traced[3u];
            let _e485 = (*base_2);
            let _e486 = (*metallic_1);
            let _e490 = ab[0u];
            let _e493 = ab[1u];
            let _e494 = (*metallic_1);
            let _e500 = (*ao_1);
            (*reflection_1) = (((_e480.xyz * _e483) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e485, vec3(_e486)) * _e490) + vec3((_e493 * mix(1f, 1f, _e494))))) * _e500);
        }
        let _e502 = ambient;
        let _e503 = (*ao_1);
        let _e505 = (*reflection_1);
        return ((_e502 * _e503) + _e505);
    }
    let _e510 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e510, 1f);
    let _e512 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e512));
    let _e515 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e515).x) / 6f);
    let _e523 = unnamed_1.bakedLight[3i][3u];
    if (_e523 > 0f) {
        let _e528 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e528;
        let _e529 = textureDimensions(environmentMapTexture, 0i);
        let _e532 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e529)) / vec2(_e532));
    }
    let _e535 = (*v_4);
    let _e537 = (*n_9);
    r_3 = reflect(-(_e535), _e537);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e542 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e542);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e544 = i_6;
        if (_e544 < 4i) {
            let _e546 = i_6;
            let _e547 = probes;
            let _e549 = rest;
            if ((_e546 >= _e547) || (_e549 <= 0f)) {
                break;
            }
            let _e552 = i_6;
            param_92 = _e552;
            let _e553 = world;
            param_93 = _e553;
            let _e554 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_92), (&param_93));
            let _e555 = rest;
            w_1 = min(_e554, _e555);
            let _e557 = w_1;
            if (_e557 <= 0f) {
                continue;
            }
            let _e559 = w_1;
            let _e560 = i_6;
            let _e566 = unnamed_1.reflectionData[(5i + (2i * _e560))][3u];
            scale = (_e559 * _e566);
            let _e568 = scale;
            let _e569 = i_6;
            param_94 = _e569;
            let _e570 = world;
            param_95 = _e570;
            let _e571 = r_3;
            param_96 = _e571;
            let _e572 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_94), (&param_95), (&param_96));
            param_97 = _e572;
            let _e573 = pitch_3;
            param_98 = _e573;
            let _e574 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_97), (&param_98));
            let _e575 = i_6;
            param_99 = _e574;
            param_100 = f32((_e575 + 1i));
            let _e578 = (*roughness_4);
            param_101 = _e578;
            let _e579 = grid_2;
            param_102 = _e579;
            let _e580 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_99), (&param_100), (&param_101), (&param_102));
            let _e582 = prefiltered;
            prefiltered = (_e582 + (_e580 * _e568));
            let _e584 = scale;
            let _e585 = (*n_9);
            param_103 = _e585;
            let _e586 = pitch_3;
            param_104 = _e586;
            let _e587 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_103), (&param_104));
            let _e588 = i_6;
            param_105 = _e587;
            param_106 = f32((_e588 + 1i));
            let _e591 = grid_2;
            param_107 = _e591;
            let _e592 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_105), (&param_106), (&param_107));
            let _e594 = irradianceOverPi;
            irradianceOverPi = (_e594 + (_e592 * _e584));
            let _e596 = w_1;
            let _e597 = rest;
            rest = (_e597 - _e596);
            continue;
        } else {
            break;
        }
        continuing {
            let _e599 = i_6;
            i_6 = (_e599 + 1i);
        }
    }
    let _e601 = rest;
    if (_e601 > 0f) {
        let _e603 = rest;
        let _e604 = intensity;
        let _e606 = r_3;
        param_108 = _e606;
        let _e607 = pitch_3;
        param_109 = _e607;
        let _e608 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_108), (&param_109));
        param_110 = _e608;
        param_111 = 0f;
        let _e609 = (*roughness_4);
        param_112 = _e609;
        let _e610 = grid_2;
        param_113 = _e610;
        let _e611 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113));
        let _e613 = prefiltered;
        prefiltered = (_e613 + (_e611 * (_e603 * _e604)));
        let _e615 = rest;
        let _e616 = intensity;
        let _e618 = (*n_9);
        param_114 = _e618;
        let _e619 = pitch_3;
        param_115 = _e619;
        let _e620 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
        param_116 = _e620;
        param_117 = 0f;
        let _e621 = grid_2;
        param_118 = _e621;
        let _e622 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118));
        let _e624 = irradianceOverPi;
        irradianceOverPi = (_e624 + (_e622 * (_e615 * _e616)));
    }
    let _e627 = baked[3u];
    if (_e627 > 0f) {
        let _e629 = baked;
        let _e632 = irradianceOverPi;
        dark = min(1f, (dot(_e629.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e632, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e637 = dark;
        let _e639 = baked[3u];
        let _e641 = prefiltered;
        prefiltered = (_e641 * mix(1f, _e637, _e639));
        let _e643 = irradianceOverPi;
        let _e644 = baked;
        let _e647 = baked[3u];
        irradianceOverPi = mix(_e643, _e644.xyz, vec3(_e647));
    }
    let _e650 = (*n_9);
    param_119 = _e650;
    let _e651 = r_3;
    param_120 = _e651;
    let _e652 = (*roughness_4);
    param_121 = _e652;
    let _e653 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_119), (&param_120), (&param_121));
    live = _e653;
    let _e654 = prefiltered;
    let _e656 = live[3u];
    let _e659 = live;
    let _e662 = traced;
    let _e665 = traced[3u];
    prefiltered = mix(((_e654 * (1f - _e656)) + _e659.xyz), _e662.xyz, vec3(_e665));
    let _e668 = (*n_9);
    let _e669 = (*v_4);
    let _e672 = (*roughness_4);
    param_122 = vec2<f32>(clamp(dot(_e668, _e669), 0f, 1f), _e672);
    let _e674 = pitch_3;
    param_123 = _e674;
    let _e675 = innerTile_u0028_vf2_u003b_f1_u003b((&param_122), (&param_123));
    lut = _e675;
    let _e676 = lut;
    let _e678 = grid_2;
    let _e680 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e676 + vec2<f32>(0f, 7f)) / _e678), 0f);
    ab_1 = _e680.xy;
    let _e682 = (*base_2);
    let _e683 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e682, vec3(_e683));
    let _e686 = f0_;
    let _e688 = ab_1[0u];
    let _e691 = ab_1[1u];
    let _e692 = (*metallic_1);
    f_2 = ((_e686 * _e688) + vec3((_e691 * mix(1f, 1f, _e692))));
    let _e697 = (*ao_1);
    let _e698 = prefiltered;
    let _e700 = f_2;
    (*reflection_1) = ((_e698 * _e697) * _e700);
    let _e702 = (*reflection_1);
    let _e703 = (*ao_1);
    let _e704 = irradianceOverPi;
    let _e706 = (*base_2);
    let _e708 = (*metallic_1);
    let _e711 = f_2;
    return (_e702 + ((((_e704 * _e703) * _e706) * (1f - _e708)) * (vec3(1f) - _e711)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e357 = (*areaShare);
    (*areaShare) = clamp(_e357, 0.000001f, 0.9999f);
    let _e359 = (*upright);
    let _e360 = (*upright);
    let _e362 = (*areaShare);
    if ((_e359 * _e360) > _e362) {
        let _e364 = (*upright);
        return max(_e364, 0f);
    }
    let _e366 = (*upright);
    let _e367 = (*upright);
    areaSlope = sqrt(max((1f - (_e366 * _e367)), 0.000001f));
    let _e372 = (*areaShare);
    areaCot = sqrt(((1f / _e372) - 1f));
    let _e376 = areaCot;
    let _e378 = (*upright);
    let _e380 = areaSlope;
    areaCut = clamp(((-(_e376) * _e378) / _e380), -1f, 1f);
    let _e383 = areaSlope;
    let _e384 = areaCut;
    let _e385 = areaCut;
    areaChord = (_e383 * sqrt((1f - (_e384 * _e385))));
    let _e390 = (*upright);
    let _e391 = areaCut;
    let _e394 = areaCot;
    let _e395 = areaChord;
    let _e398 = (*areaShare);
    let _e400 = areaChord;
    let _e401 = areaCot;
    areaSum = ((((_e390 * acos(_e391)) - (_e394 * _e395)) * _e398) + atan2(_e400, _e401));
    let _e404 = areaSum;
    let _e405 = (*areaShare);
    return max(0f, (_e404 / (3.1415927f * _e405)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_13: f32;

    let _e355 = (*a_2);
    let _e356 = (*b_1);
    areaPerp = cross(_e355, _e356);
    let _e358 = areaPerp;
    areaSine = length(_e358);
    let _e360 = areaPerp;
    let _e361 = areaSine;
    if (_e361 > 0.0001f) {
        let _e363 = areaSine;
        let _e364 = (*a_2);
        let _e365 = (*b_1);
        let _e368 = areaSine;
        local_13 = (atan2(_e363, dot(_e364, _e365)) / _e368);
    } else {
        local_13 = 1f;
    }
    let _e370 = local_13;
    return (_e360 * _e370);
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

    let _e367 = (*areaCenter);
    let _e368 = (*areaSide);
    let _e370 = (*areaRise);
    a_3 = normalize(((_e367 - _e368) - _e370));
    let _e373 = (*areaCenter);
    let _e374 = (*areaSide);
    let _e376 = (*areaRise);
    b_2 = normalize(((_e373 + _e374) - _e376));
    let _e379 = (*areaCenter);
    let _e380 = (*areaSide);
    let _e382 = (*areaRise);
    c_6 = normalize(((_e379 + _e380) + _e382));
    let _e385 = (*areaCenter);
    let _e386 = (*areaSide);
    let _e388 = (*areaRise);
    d_8 = normalize(((_e385 - _e386) + _e388));
    let _e391 = a_3;
    param_124 = _e391;
    let _e392 = b_2;
    param_125 = _e392;
    let _e393 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_124), (&param_125));
    let _e394 = b_2;
    param_126 = _e394;
    let _e395 = c_6;
    param_127 = _e395;
    let _e396 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    let _e398 = c_6;
    param_128 = _e398;
    let _e399 = d_8;
    param_129 = _e399;
    let _e400 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    let _e402 = d_8;
    param_130 = _e402;
    let _e403 = a_3;
    param_131 = _e403;
    let _e404 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    total_1 = ((((_e393 + _e396) + _e400) + _e404) * 0.5f);
    let _e407 = total_1;
    let _e408 = (*areaCenter);
    if (dot(_e407, _e408) < 0f) {
        let _e411 = total_1;
        local_14 = -(_e411);
    } else {
        let _e413 = total_1;
        local_14 = _e413;
    }
    let _e414 = local_14;
    return _e414;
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

    let _e403 = (*v_5);
    let _e405 = (*n_10);
    areaMirror = reflect(-(_e403), _e405);
    let _e407 = areaMirror;
    let _e408 = (*areaFacing);
    slant_1 = dot(_e407, _e408);
    let _e410 = (*areaCenter_1);
    let _e411 = (*areaFacing);
    areaAhead = dot(_e410, _e411);
    let _e413 = slant_1;
    if (_e413 < -0.0001f) {
        let _e415 = areaAhead;
        let _e416 = slant_1;
        local_15 = (_e415 / _e416);
    } else {
        let _e418 = (*areaCenter_1);
        local_15 = (10000f * length(_e418));
    }
    let _e421 = local_15;
    reach_2 = _e421;
    let _e422 = areaMirror;
    let _e423 = reach_2;
    let _e425 = (*areaCenter_1);
    areaPoint = ((_e422 * _e423) - _e425);
    let _e427 = (*areaCenter_1);
    let _e428 = (*areaSide_1);
    let _e429 = areaPoint;
    let _e430 = (*areaSide_1);
    let _e432 = (*areaSide_1);
    let _e433 = (*areaSide_1);
    let _e439 = (*areaRise_1);
    let _e440 = areaPoint;
    let _e441 = (*areaRise_1);
    let _e443 = (*areaRise_1);
    let _e444 = (*areaRise_1);
    nearest_1 = ((_e427 + (_e428 * clamp((dot(_e429, _e430) / dot(_e432, _e433)), -1f, 1f))) + (_e439 * clamp((dot(_e440, _e441) / dot(_e443, _e444)), -1f, 1f)));
    let _e450 = nearest_1;
    l = normalize(_e450);
    let _e452 = (*v_5);
    let _e453 = l;
    param_132 = (_e452 + _e453);
    let _e455 = (*n_10);
    param_133 = _e455;
    let _e456 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    h_3 = _e456;
    let _e457 = (*n_10);
    let _e458 = l;
    nl = clamp(dot(_e457, _e458), 0f, 1f);
    let _e461 = (*n_10);
    let _e462 = (*v_5);
    nv_1 = clamp(dot(_e461, _e462), 0f, 1f);
    let _e465 = (*n_10);
    let _e466 = h_3;
    nh = clamp(dot(_e465, _e466), 0f, 1f);
    let _e469 = (*v_5);
    let _e470 = h_3;
    vh = clamp(dot(_e469, _e470), 0f, 1f);
    let _e473 = (*roughness_5);
    let _e474 = (*roughness_5);
    let _e476 = (*roughness_5);
    let _e478 = (*roughness_5);
    a2_ = (((_e473 * _e474) * _e476) * _e478);
    let _e480 = nh;
    let _e481 = nh;
    let _e484 = a2_;
    let _e485 = nh;
    let _e487 = nh;
    f_3 = ((1f - (_e480 * _e481)) + ((_e484 * _e485) * _e487));
    let _e490 = nl;
    let _e491 = nv_1;
    let _e492 = nv_1;
    let _e494 = a2_;
    let _e497 = a2_;
    let _e501 = nv_1;
    let _e502 = nl;
    let _e503 = nl;
    let _e505 = a2_;
    let _e508 = a2_;
    smith = ((_e490 * sqrt((((_e491 * _e492) * (1f - _e494)) + _e497))) + (_e501 * sqrt((((_e502 * _e503) * (1f - _e505)) + _e508))));
    let _e513 = smith;
    if (_e513 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e515 = a2_;
    let _e516 = f_3;
    let _e518 = f_3;
    let _e521 = smith;
    let _e524 = nl;
    areaLobe = (((_e515 / ((3.1415927f * _e516) * _e518)) * (0.5f / _e521)) * _e524);
    let _e526 = areaLobe;
    let _e527 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e526 * _e527), 50f))));
    let _e533 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e533);
    let _e535 = areaRough;
    if (_e535 < 1f) {
        let _e537 = (*v_5);
        let _e538 = (*n_10);
        let _e541 = (*n_10)[0u];
        if (abs(_e541) < 0.9f) {
            let _e544 = (*n_10);
            local_16 = normalize(cross(_e544, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e547 = (*n_10);
            local_16 = normalize(cross(_e547, vec3<f32>(0f, 1f, 0f)));
        }
        param_134 = cross(_e537, _e538);
        let _e550 = local_16;
        param_135 = _e550;
        let _e551 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        areaAcross = _e551;
        let _e552 = (*roughness_5);
        let _e554 = (*roughness_5);
        areaWide = ((2f * _e552) * _e554);
        let _e556 = areaWide;
        let _e557 = nv_1;
        areaNarrow = (_e556 * max(_e557, 0.05f));
        let _e560 = areaAcross;
        let _e561 = areaWide;
        let _e563 = (_e560 / vec3(_e561));
        let _e564 = areaAcross;
        let _e565 = areaMirror;
        let _e567 = areaNarrow;
        let _e569 = (cross(_e564, _e565) / vec3(_e567));
        let _e570 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e563.x, _e563.y, _e563.z), vec3<f32>(_e569.x, _e569.y, _e569.z), vec3<f32>(_e570.x, _e570.y, _e570.z)));
        let _e585 = areaSqueeze;
        let _e586 = (*areaCenter_1);
        let _e588 = areaSqueeze;
        let _e589 = (*areaSide_1);
        let _e591 = areaSqueeze;
        let _e592 = (*areaRise_1);
        param_136 = (_e585 * _e586);
        param_137 = (_e588 * _e589);
        param_138 = (_e591 * _e592);
        let _e594 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_136), (&param_137), (&param_138));
        areaGathered = _e594;
        let _e595 = areaGathered;
        areaShare_1 = length(_e595);
        let _e597 = areaSqueeze;
        let _e598 = l;
        areaToward = (_e597 * _e598);
        let _e600 = areaToward;
        let _e601 = areaToward;
        areaSpread = dot(_e600, _e601);
        let _e604 = areaToward[2u];
        let _e606 = areaWide;
        let _e608 = areaNarrow;
        let _e610 = areaSpread;
        let _e612 = areaSpread;
        areaDensity = (max(_e604, 0f) / ((((3.1415927f * _e606) * _e608) * _e610) * _e612));
        let _e615 = areaShare_1;
        if (_e615 > 0.000000001f) {
            let _e617 = areaShare_1;
            let _e620 = areaGathered[2u];
            let _e621 = areaShare_1;
            let _e623 = areaShare_1;
            param_139 = (_e620 / _e621);
            param_140 = (_e623 / 3.1415927f);
            let _e625 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_139), (&param_140));
            let _e627 = areaLobe;
            let _e628 = areaDensity;
            local_17 = (((_e617 / 3.1415927f) * _e625) * min((_e627 / max(_e628, 0.000000001f)), 1.5f));
        } else {
            local_17 = 0f;
        }
        let _e633 = local_17;
        areaInLobe = _e633;
        let _e634 = areaInLobe;
        let _e635 = areaFilled;
        let _e636 = areaRough;
        areaFilled = mix(_e634, _e635, _e636);
    }
    let _e638 = vh;
    schlick = pow((1f - _e638), 5f);
    let _e641 = schlick;
    let _e646 = (*base_3);
    let _e647 = schlick;
    let _e650 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e641)))), mix(_e646, vec3<f32>(1f, 1f, 1f), vec3(_e647)), vec3(_e650));
    let _e653 = areaFresnel;
    let _e654 = (*highlight);
    let _e655 = areaFilled;
    let _e658 = (*solidAngle);
    return (_e653 * (((_e654 * _e655) * 3.1415927f) / max(_e658, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_7: ptr<function, f32>) -> f32 {
    var k_3: i32;
    var before_1: f32;
    var local_18: f32;
    var local_19: f32;
    var smokeAfter: f32;
    var local_20: f32;

    let _e359 = (*at_7);
    (*at_7) = clamp(_e359, 0f, 8f);
    let _e361 = (*at_7);
    k_3 = min(i32(_e361), 7i);
    let _e364 = k_3;
    if (_e364 == 0i) {
        local_18 = 0f;
    } else {
        let _e366 = k_3;
        if (_e366 <= 4i) {
            let _e368 = k_3;
            let _e371 = (*smokeNear)[(_e368 - 1i)];
            local_19 = _e371;
        } else {
            let _e372 = k_3;
            let _e375 = (*smokeFar)[(_e372 - 5i)];
            local_19 = _e375;
        }
        let _e376 = local_19;
        local_18 = _e376;
    }
    let _e377 = local_18;
    before_1 = _e377;
    let _e378 = k_3;
    if (_e378 < 4i) {
        let _e380 = k_3;
        let _e382 = (*smokeNear)[_e380];
        local_20 = _e382;
    } else {
        let _e383 = k_3;
        let _e386 = (*smokeFar)[(_e383 - 4i)];
        local_20 = _e386;
    }
    let _e387 = local_20;
    smokeAfter = _e387;
    let _e388 = before_1;
    let _e389 = smokeAfter;
    let _e390 = (*at_7);
    let _e391 = k_3;
    return exp(-(mix(_e388, _e389, (_e390 - f32(_e391)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e351 = (*index_2);
    let _e353 = (*index_2);
    let _e357 = textureLoad(localLightDataTexture, vec2<i32>((_e351 & 255i), (_e353 >> u32(8i))), 0i);
    return _e357;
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
    var phi_2762_: bool;
    var phi_2781_: bool;

    let _e378 = unnamed_1.localLights[1i][3u];
    let _e380 = (*i_7);
    let _e384 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e378) + (3i * (_e380 - i32(_e384))));
    let _e389 = (*ray_1);
    let _e391 = smokeMore;
    param_141 = (_e391 + 1i);
    let _e393 = lightTexel_u0028_i1_u003b((&param_141));
    let _e396 = smokeMore;
    param_142 = (_e396 + 2i);
    let _e398 = lightTexel_u0028_i1_u003b((&param_142));
    at_8 = ((length(_e389) - _e393.w) * _e398.w);
    let _e401 = at_8;
    if (_e401 <= 0f) {
        return 1f;
    }
    let _e403 = (*ray_1);
    let _e405 = (*ray_1)[0u];
    let _e408 = (*ray_1)[1u];
    let _e412 = (*ray_1)[2u];
    o_1 = (_e403 / vec3(max(((abs(_e405) + abs(_e408)) + abs(_e412)), 0.000000001f)));
    let _e419 = o_1[2u];
    if (_e419 >= 0f) {
        let _e421 = o_1;
        local_21 = _e421.xy;
    } else {
        let _e423 = o_1;
        let _e429 = o_1[0u];
        let _e433 = o_1[1u];
        local_21 = ((vec2(1f) - abs(_e423.yx)) * vec2<f32>(select(-1f, 1f, (_e429 >= 0f)), select(-1f, 1f, (_e433 >= 0f))));
    }
    let _e438 = local_21;
    q_2 = _e438;
    let _e439 = q_2;
    uv_4 = ((((_e439 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e446 = uv_4;
    first_1 = floor(_e446);
    let _e448 = uv_4;
    let _e449 = first_1;
    f_4 = (_e448 - _e449);
    let _e454 = unnamed_1.smokeMap[3i][0u];
    let _e456 = (*smokeSlot);
    let _e469 = unnamed_1.smokeMap[3i][1u];
    let _e471 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e454) + (128i * (_e456 - (i32(floor((f32(_e456) / f32(2i)))) * 2i)))), (i32(_e469) + (64i * (_e471 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e476 = n_11;
        if (_e476 < 4i) {
            let _e478 = n_11;
            let _e480 = n_11;
            smokeStep = vec2<i32>((_e478 & 1i), (_e480 >> u32(1i)));
            let _e484 = first_1;
            let _e486 = smokeStep;
            texel_2 = (vec2<i32>(_e484) + _e486);
            let _e489 = smokeStep[0u];
            if (_e489 == 1i) {
                let _e492 = f_4[0u];
                local_22 = _e492;
            } else {
                let _e494 = f_4[0u];
                local_22 = (1f - _e494);
            }
            let _e496 = local_22;
            let _e498 = smokeStep[1u];
            if (_e498 == 1i) {
                let _e501 = f_4[1u];
                local_23 = _e501;
            } else {
                let _e503 = f_4[1u];
                local_23 = (1f - _e503);
            }
            let _e505 = local_23;
            share_1 = (_e496 * _e505);
            let _e508 = texel_2[0u];
            let _e509 = (_e508 < 0i);
            phi_2762_ = _e509;
            if !(_e509) {
                let _e512 = texel_2[0u];
                phi_2762_ = (_e512 > 63i);
            }
            let _e515 = phi_2762_;
            if _e515 {
                let _e517 = texel_2[0u];
                let _e520 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e517, 0i, 63i), (63i - _e520));
            }
            let _e524 = texel_2[1u];
            let _e525 = (_e524 < 0i);
            phi_2781_ = _e525;
            if !(_e525) {
                let _e528 = texel_2[1u];
                phi_2781_ = (_e528 > 63i);
            }
            let _e531 = phi_2781_;
            if _e531 {
                let _e533 = texel_2[0u];
                let _e536 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e533), clamp(_e536, 0i, 63i));
            }
            let _e539 = origin_1;
            let _e540 = texel_2;
            texel_2 = (_e539 + (clamp(_e540, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e544 = share_1;
            let _e545 = texel_2;
            let _e546 = textureLoad(localLightDataTexture, _e545, 0i);
            let _e548 = smokeNear_1;
            smokeNear_1 = (_e548 + (_e546 * _e544));
            let _e550 = share_1;
            let _e551 = texel_2;
            let _e553 = textureLoad(localLightDataTexture, (_e551 + vec2<i32>(1i, 0i)), 0i);
            let _e555 = smokeFar_1;
            smokeFar_1 = (_e555 + (_e553 * _e550));
            continue;
        } else {
            break;
        }
        continuing {
            let _e557 = n_11;
            n_11 = (_e557 + 1i);
        }
    }
    let _e559 = smokeNear_1;
    param_143 = _e559;
    let _e560 = smokeFar_1;
    param_144 = _e560;
    let _e561 = at_8;
    param_145 = _e561;
    let _e562 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_143), (&param_144), (&param_145));
    return _e562;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_24: f32;

    let _e352 = (*gap_3);
    if (_e352 <= 0f) {
        local_24 = 1f;
    } else {
        let _e354 = (*gap_3);
        let _e356 = lightDepth;
        local_24 = exp((-(_e354) / max(_e356, 0.000001f)));
    }
    let _e360 = local_24;
    return _e360;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e350 = lightDepth;
    return (_e350 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_146: i32;
    var param_147: i32;
    var param_148: i32;
    var param_149: i32;

    let _e359 = unnamed_1.localLights[0i][0u];
    let _e362 = (*tile_1);
    at_9 = ((4i * i32(_e359)) + (4i * _e362));
    let _e365 = at_9;
    param_146 = _e365;
    let _e366 = lightTexel_u0028_i1_u003b((&param_146));
    let _e367 = at_9;
    param_147 = (_e367 + 1i);
    let _e369 = lightTexel_u0028_i1_u003b((&param_147));
    let _e370 = at_9;
    param_148 = (_e370 + 2i);
    let _e372 = lightTexel_u0028_i1_u003b((&param_148));
    let _e373 = at_9;
    param_149 = (_e373 + 3i);
    let _e375 = lightTexel_u0028_i1_u003b((&param_149));
    return mat4x4<f32>(vec4<f32>(_e366.x, _e366.y, _e366.z, _e366.w), vec4<f32>(_e369.x, _e369.y, _e369.z, _e369.w), vec4<f32>(_e372.x, _e372.y, _e372.z, _e372.w), vec4<f32>(_e375.x, _e375.y, _e375.z, _e375.w));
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
    var phi_3996_: bool;
    var phi_4007_: bool;

    let _e399 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e399));
    let _e403 = size_4[0u];
    tile_2 = vec2((_e403 / 6f));
    let _e406 = (*setting);
    slot = (i32(_e406) - 1i);
    let _e410 = size_4[1u];
    let _e412 = tile_2[1u];
    rows = i32(((_e410 / _e412) + 0.5f));
    let _e416 = (*distanceToLight);
    let _e419 = tile_2[0u];
    footprint = ((2f * _e416) / _e419);
    let _e421 = (*shadowSpread);
    let _e422 = footprint;
    footprint = (_e422 * _e421);
    let _e424 = surfaceNormal;
    param_150 = _e424;
    param_151 = vec3<f32>(0f, 1f, 0f);
    let _e425 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
    normal = _e425;
    let _e426 = normal;
    let _e427 = (*l_1);
    nl_1 = dot(_e426, _e427);
    let _e429 = nl_1;
    if (_e429 < 0f) {
        let _e431 = normal;
        normal = -(_e431);
    }
    let _e433 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e433 > 1f));
    let _e436 = world;
    let _e437 = shadowOffset;
    let _e439 = footprint;
    let _e440 = normal;
    let _e441 = nl_1;
    let _e442 = nl_1;
    let _e448 = towardLight;
    let _e449 = (*l_1);
    receiver = ((_e436 + _e437) + (((_e440 * sqrt(max(0f, (1f - (_e441 * _e442))))) + (_e449 * _e448)) * _e439));
    let _e454 = (*spot);
    if _e454 {
        local_25 = 0i;
    } else {
        let _e455 = receiver;
        let _e456 = (*position);
        param_152 = (_e455 - _e456);
        let _e458 = pointFace_u0028_vf3_u003b((&param_152));
        local_25 = _e458;
    }
    let _e459 = local_25;
    face_3 = _e459;
    let _e460 = slot;
    let _e461 = rows;
    let _e463 = face_3;
    let _e465 = slot;
    let _e466 = rows;
    cell_2 = vec2<i32>(((_e460 / _e461) + _e463), (_e465 - (i32(floor((f32(_e465) / f32(_e466)))) * _e466)));
    let _e476 = cell_2[1u];
    let _e479 = cell_2[0u];
    param_153 = ((6i * _e476) + _e479);
    let _e481 = localShadowMatrix_u0028_i1_u003b((&param_153));
    let _e482 = receiver;
    clip_3 = (_e481 * vec4<f32>(_e482.x, _e482.y, _e482.z, 1f));
    let _e489 = clip_3[3u];
    if (_e489 <= 0f) {
        return 1f;
    }
    let _e491 = clip_3;
    let _e494 = clip_3[3u];
    p_5 = (_e491.xyz / vec3(_e494));
    let _e498 = p_5[2u];
    let _e499 = (_e498 < 0f);
    phi_3996_ = _e499;
    if !(_e499) {
        let _e502 = p_5[2u];
        phi_3996_ = (_e502 > 1f);
    }
    let _e505 = phi_3996_;
    phi_4007_ = _e505;
    if !(_e505) {
        let _e507 = p_5;
        phi_4007_ = any((abs(_e507.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e513 = phi_4007_;
    if _e513 {
        return 1f;
    }
    let _e514 = p_5;
    uv_5 = ((_e514.xy * 0.5f) + vec2(0.5f));
    let _e520 = uv_5[1u];
    uv_5[1u] = (1f - _e520);
    let _e523 = uv_5;
    let _e524 = tile_2;
    texel_3 = ((_e523 * _e524) - vec2(0.5f));
    let _e528 = texel_3;
    first_2 = (floor(_e528) + vec2(0.5f));
    let _e532 = tile_2;
    let _e533 = cell_2;
    origin_2 = (_e532 * vec2<f32>(_e533));
    let _e536 = origin_2;
    let _e537 = first_2;
    let _e538 = tile_2;
    let _e543 = size_4;
    lo_4 = ((_e536 + clamp(_e537, vec2<f32>(0.5f, 0.5f), (_e538 - vec2(0.5f)))) / _e543);
    let _e545 = origin_2;
    let _e546 = first_2;
    let _e549 = tile_2;
    let _e554 = size_4;
    hi_4 = ((_e545 + clamp((_e546 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e549 - vec2(0.5f)))) / _e554);
    let _e556 = texel_3;
    f_5 = fract(_e556);
    let _e559 = p_5[2u];
    z = (_e559 - 0.0000005f);
    let _e561 = lo_4;
    let _e562 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e561, 0f);
    let _e565 = hi_4[0u];
    let _e567 = lo_4[1u];
    let _e569 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e565, _e567), 0f);
    let _e572 = lo_4[0u];
    let _e574 = hi_4[1u];
    let _e576 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e572, _e574), 0f);
    let _e578 = hi_4;
    let _e579 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e578, 0f);
    storedDepth = vec4<f32>(_e562.x, _e569.x, _e576.x, _e579.x);
    let _e582 = entersSurface_u0028_();
    lightEnters = _e582;
    let _e583 = lightEnters;
    if _e583 {
        let _e585 = cell_2[1u];
        let _e588 = cell_2[0u];
        param_154 = ((6i * _e585) + _e588);
        let _e590 = localShadowMatrix_u0028_i1_u003b((&param_154));
        m = _e590;
        let _e593 = m[0][2u];
        let _e596 = m[1][2u];
        let _e599 = m[2][2u];
        alongZ = vec3<f32>(_e593, _e596, _e599);
        let _e603 = m[0][3u];
        let _e606 = m[1][3u];
        let _e609 = m[2][3u];
        alongW = vec3<f32>(_e603, _e606, _e609);
        let _e611 = alongZ;
        let _e612 = alongW;
        let _e614 = alongW;
        let _e615 = alongW;
        slope = (dot(_e611, _e612) / dot(_e614, _e615));
        let _e620 = m[3][2u];
        let _e621 = slope;
        let _e624 = m[3][3u];
        start_2 = (_e620 - (_e621 * _e624));
        let _e628 = clip_3[3u];
        let _e629 = start_2;
        let _e630 = storedDepth;
        let _e631 = slope;
        gap_4 = (vec4(_e628) - (vec4(_e629) / min((_e630 - vec4(_e631)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e640 = gap_4[0u];
        param_155 = _e640;
        let _e641 = pastOccluder_u0028_f1_u003b((&param_155));
        a_4 = _e641;
        let _e643 = gap_4[1u];
        param_156 = _e643;
        let _e644 = pastOccluder_u0028_f1_u003b((&param_156));
        b_3 = _e644;
        let _e646 = gap_4[2u];
        param_157 = _e646;
        let _e647 = pastOccluder_u0028_f1_u003b((&param_157));
        c_7 = _e647;
        let _e649 = gap_4[3u];
        param_158 = _e649;
        let _e650 = pastOccluder_u0028_f1_u003b((&param_158));
        d_9 = _e650;
    } else {
        let _e651 = z;
        let _e653 = storedDepth[0u];
        a_4 = step(_e651, _e653);
        let _e655 = z;
        let _e657 = storedDepth[1u];
        b_3 = step(_e655, _e657);
        let _e659 = z;
        let _e661 = storedDepth[2u];
        c_7 = step(_e659, _e661);
        let _e663 = z;
        let _e665 = storedDepth[3u];
        d_9 = step(_e663, _e665);
    }
    let _e667 = a_4;
    let _e668 = b_3;
    let _e670 = f_5[0u];
    let _e672 = c_7;
    let _e673 = d_9;
    let _e675 = f_5[0u];
    let _e678 = f_5[1u];
    let _e680 = (*setting);
    return mix(mix(mix(_e667, _e668, _e670), mix(_e672, _e673, _e675), _e678), 1f, fract(_e680));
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

    let _e374 = (*v_6);
    let _e375 = (*l_2);
    param_159 = (_e374 + _e375);
    let _e377 = (*n_12);
    param_160 = _e377;
    let _e378 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
    h_4 = _e378;
    let _e379 = (*n_12);
    let _e380 = (*l_2);
    nl_2 = clamp(dot(_e379, _e380), 0f, 1f);
    let _e383 = (*n_12);
    let _e384 = (*v_6);
    nv_2 = clamp(dot(_e383, _e384), 0f, 1f);
    let _e387 = (*n_12);
    let _e388 = h_4;
    nh_1 = clamp(dot(_e387, _e388), 0f, 1f);
    let _e391 = (*v_6);
    let _e392 = h_4;
    vh_1 = clamp(dot(_e391, _e392), 0f, 1f);
    let _e395 = (*roughness_6);
    let _e396 = (*roughness_6);
    alpha = (_e395 * _e396);
    let _e398 = alpha;
    let _e399 = alpha;
    a2_1 = (_e398 * _e399);
    let _e401 = nh_1;
    let _e402 = nh_1;
    let _e405 = a2_1;
    let _e406 = nh_1;
    let _e408 = nh_1;
    f_6 = ((1f - (_e401 * _e402)) + ((_e405 * _e406) * _e408));
    let _e411 = a2_1;
    let _e412 = f_6;
    let _e414 = f_6;
    distribution = (_e411 / ((3.1415927f * _e412) * _e414));
    let _e417 = nl_2;
    let _e418 = nv_2;
    let _e419 = nv_2;
    let _e421 = a2_1;
    let _e424 = a2_1;
    let _e428 = nv_2;
    let _e429 = nl_2;
    let _e430 = nl_2;
    let _e432 = a2_1;
    let _e435 = a2_1;
    smith_1 = ((_e417 * sqrt((((_e418 * _e419) * (1f - _e421)) + _e424))) + (_e428 * sqrt((((_e429 * _e430) * (1f - _e432)) + _e435))));
    let _e440 = smith_1;
    if (_e440 > 0f) {
        let _e442 = (*highlight_1);
        let _e443 = distribution;
        let _e445 = smith_1;
        local_26 = ((_e442 * _e443) * (0.5f / _e445));
    } else {
        local_26 = 0f;
    }
    let _e448 = local_26;
    specular = _e448;
    let _e449 = vh_1;
    schlick_1 = pow((1f - _e449), 5f);
    let _e452 = (*base_4);
    let _e455 = specular;
    let _e457 = schlick_1;
    dielectric = mix((_e452 / vec3(3.1415927f)), vec3(_e455), vec3((1f * (0.04f + (0.96f * _e457)))));
    let _e463 = (*base_4);
    let _e464 = schlick_1;
    let _e467 = specular;
    metal = (mix(_e463, vec3<f32>(1f, 1f, 1f), vec3(_e464)) * _e467);
    let _e469 = nl_2;
    let _e471 = dielectric;
    let _e472 = metal;
    let _e473 = (*metallic_3);
    return (mix(_e471, _e472, vec3(_e473)) * (3.1415927f * _e469));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e354 = (*scatter)[0u];
    let _e356 = (*scatter)[1u];
    let _e358 = (*scatter)[2u];
    mostScatter = max(_e354, max(_e356, _e358));
    let _e361 = (*shadow_1);
    let _e364 = mostScatter;
    let _e365 = (*scatter);
    return pow(vec3(max(_e361, 0.00001f)), clamp((vec3(_e364) / max(_e365, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e372 = (*v_7);
    let _e373 = (*l_3);
    param_161 = (_e372 + _e373);
    let _e375 = (*n_13);
    param_162 = _e375;
    let _e376 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_161), (&param_162));
    h_5 = _e376;
    let _e377 = (*n_13);
    let _e378 = (*l_3);
    let _e381 = (*smoothNormal);
    let _e382 = (*l_3);
    let _e385 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e377, _e378)), vec3(dot(_e381, _e382)), min((_e385 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e389 = facing_1;
    let _e390 = (*scatter_1);
    let _e392 = (*scatter_1);
    wrapLight = clamp(((_e389 + _e390) / (vec3(1f) + _e392)), vec3(0f), vec3(1f));
    let _e399 = wrapLight;
    let _e401 = (*scatter_1);
    let _e405 = (*scatter_1);
    let _e409 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e399, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e401)) * (vec3(2f) + _e405)) / (vec3(2f) + (_e409 * 2f)));
    let _e414 = (*v_7);
    let _e415 = h_5;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e414, _e415), 0f, 1f)), 5f))));
    let _e423 = (*base_5);
    let _e424 = fresnel;
    let _e427 = wrapDiffuse;
    param_163 = vec3<f32>(0f, 0f, 0f);
    param_164 = 0f;
    let _e429 = (*roughness_7);
    param_165 = _e429;
    let _e430 = (*highlight_2);
    param_166 = _e430;
    let _e431 = (*n_13);
    param_167 = _e431;
    let _e432 = (*v_7);
    param_168 = _e432;
    let _e433 = (*l_3);
    param_169 = _e433;
    let _e434 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166), (&param_167), (&param_168), (&param_169));
    return (((_e423 * (1f - _e424)) * _e427) + _e434);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e352 = (*width_1);
    let _e354 = (*offset);
    let _e356 = (*offset);
    let _e358 = (*width_1);
    let _e359 = (*width_1);
    return ((0.3989423f / _e352) * exp((((-0.5f * _e354) * _e356) / (_e358 * _e359))));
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

    let _e386 = (*highlight_3);
    (*highlight_3) = (_e386 * 1f);
    let _e388 = (*t_2);
    let _e389 = (*l_4);
    sinL = clamp(dot(_e388, _e389), -1f, 1f);
    let _e392 = (*t_2);
    let _e393 = (*v_8);
    sinV = clamp(dot(_e392, _e393), -1f, 1f);
    let _e396 = sinV;
    let _e398 = sinL;
    cosD = cos((0.5f * abs((asin(_e396) - asin(_e398)))));
    let _e404 = (*l_4);
    let _e405 = sinL;
    let _e406 = (*t_2);
    lAcross = (_e404 - (_e406 * _e405));
    let _e409 = (*v_8);
    let _e410 = sinV;
    let _e411 = (*t_2);
    vAcross = (_e409 - (_e411 * _e410));
    let _e414 = lAcross;
    let _e415 = vAcross;
    let _e417 = lAcross;
    let _e418 = lAcross;
    let _e420 = vAcross;
    let _e421 = vAcross;
    cosPhi = (dot(_e414, _e415) * inverseSqrt(((dot(_e417, _e418) * dot(_e420, _e421)) + 0.000001f)));
    let _e427 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e427)), 0f, 1f));
    let _e432 = (*roughness_8);
    let _e433 = (*roughness_8);
    width_2 = max((_e432 * _e433), 0.03f);
    let _e438 = unnamed.drawFiber[1u];
    scaleLean = _e438;
    let _e439 = sinL;
    let _e440 = sinV;
    sinSum = (_e439 + _e440);
    let _e442 = (*v_8);
    let _e443 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e442, _e443))), 0f, 1f))), 5f);
    let _e451 = (*base_6);
    hairPigment = clamp(_e451, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e453 = (*highlight_3);
    let _e454 = sinSum;
    let _e455 = scaleLean;
    let _e458 = width_2;
    param_170 = _e458;
    param_171 = (_e454 + (2f * _e455));
    let _e459 = strandLobe_u0028_f1_u003b_f1_u003b((&param_170), (&param_171));
    let _e462 = cosHalf;
    let _e464 = grazeWeight;
    light_7 = vec3(((((_e453 * _e459) * 0.25f) * _e462) * (0.0465f + (0.9535f * _e464))));
    let _e469 = cosD;
    let _e471 = cosD;
    bentIndex = ((1.19f / _e469) + (0.36f * _e471));
    let _e474 = cosPhi;
    let _e477 = bentIndex;
    let _e480 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e474)) / _e477)) * _e480);
    let _e482 = cosD;
    let _e483 = h_6;
    let _e484 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e482 * sqrt(clamp((1f - (_e483 * _e484)), 0f, 1f)))), 5f))));
    let _e495 = hairPigment;
    let _e496 = h_6;
    let _e497 = h_6;
    let _e499 = bentIndex;
    let _e500 = bentIndex;
    let _e507 = cosD;
    passOnce = pow(_e495, vec3(((0.5f * sqrt(clamp((1f - ((_e496 * _e497) / (_e499 * _e500))), 0f, 1f))) / _e507)));
    let _e513 = unnamed.drawFiber[0u];
    let _e514 = width_2;
    let _e516 = sinSum;
    let _e517 = scaleLean;
    param_172 = (0.5f * _e514);
    param_173 = (_e516 - _e517);
    let _e519 = strandLobe_u0028_f1_u003b_f1_u003b((&param_172), (&param_173));
    let _e521 = cosPhi;
    let _e526 = passIn;
    let _e528 = passIn;
    let _e530 = passOnce;
    let _e532 = light_7;
    light_7 = (_e532 + (_e530 * ((((_e513 * _e519) * exp(((-3.65f * _e521) - 3.98f))) * _e526) * _e528)));
    let _e534 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e534)), 5f))));
    let _e541 = (*highlight_3);
    let _e542 = width_2;
    let _e544 = sinSum;
    let _e545 = scaleLean;
    param_174 = (2f * _e542);
    param_175 = (_e544 - (4f * _e545));
    let _e548 = strandLobe_u0028_f1_u003b_f1_u003b((&param_174), (&param_175));
    let _e550 = cosPhi;
    let _e555 = edge_3;
    let _e557 = edge_3;
    let _e559 = edge_3;
    let _e562 = hairPigment;
    let _e563 = cosD;
    let _e568 = light_7;
    light_7 = (_e568 + (pow(_e562, vec3((0.8f / _e563))) * (((((_e541 * _e548) * exp(((17f * _e550) - 16.78f))) * _e555) * _e557) * (1f - _e559))));
    let _e570 = vAcross;
    param_176 = _e570;
    let _e571 = (*v_8);
    param_177 = _e571;
    let _e572 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    facing_2 = _e572;
    let _e573 = facing_2;
    let _e574 = (*l_4);
    wrapLight_1 = clamp(((dot(_e573, _e574) + 1f) * 0.25f), 0f, 1f);
    let _e579 = hairPigment;
    pigmentLuma = max(dot(_e579, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e582 = hairPigment;
    let _e584 = wrapLight_1;
    let _e588 = hairPigment;
    let _e589 = pigmentLuma;
    let _e592 = (*shadow_2);
    let _e597 = light_7;
    light_7 = (_e597 + (((sqrt(_e582) * _e584) / vec3(3.1415927f)) * pow((_e588 / vec3(_e589)), vec3((1f - _e592)))));
    let _e599 = light_7;
    return (max(_e599, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e447 = (*i_8);
    let _e450 = unnamed_1.cascadeTexels[_e447];
    texel_4 = _e450;
    let _e453 = unnamed_1.cascadeView[3u];
    count_4 = _e453;
    let _e454 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e454).y);
    let _e460 = unnamed_1.cascadeSettings[1u];
    let _e461 = texel_4;
    let _e462 = size_5;
    let _e465 = size_5;
    radius = max((_e460 / (_e461 * _e462)), (1.5f / _e465));
    let _e468 = (*i_8);
    let _e471 = unnamed_1.cascadeMatrices[_e468];
    m_1 = _e471;
    let _e472 = m_1;
    let _e473 = (*p_6);
    let _e474 = (*n_14);
    let _e475 = texel_4;
    let _e478 = (_e473 + (_e474 * (1.4f * _e475)));
    c_8 = (_e472 * vec4<f32>(_e478.x, _e478.y, _e478.z, 1f));
    let _e484 = m_1;
    let _e485 = (*dpdx_);
    ex = (_e484 * vec4<f32>(_e485.x, _e485.y, _e485.z, 0f)).xyz;
    let _e492 = m_1;
    let _e493 = (*dpdy_);
    ey = (_e492 * vec4<f32>(_e493.x, _e493.y, _e493.z, 0f)).xyz;
    let _e500 = ex;
    ux = (_e500.xy * 0.5f);
    let _e503 = ey;
    uy = (_e503.xy * 0.5f);
    let _e506 = c_8;
    uv_6 = ((_e506.xy * 0.5f) + vec2(0.5f));
    let _e512 = uv_6[1u];
    uv_6[1u] = (1f - _e512);
    let _e516 = ux[1u];
    ux[1u] = -(_e516);
    let _e520 = uy[1u];
    uy[1u] = -(_e520);
    let _e524 = ux[0u];
    let _e526 = uy[1u];
    let _e529 = ux[1u];
    let _e531 = uy[0u];
    det = ((_e524 * _e526) - (_e529 * _e531));
    let _e534 = det;
    if (abs(_e534) > 0.00000000000001f) {
        let _e538 = ex[2u];
        let _e540 = uy[1u];
        let _e543 = ey[2u];
        let _e545 = ux[1u];
        let _e549 = ey[2u];
        let _e551 = ux[0u];
        let _e554 = ex[2u];
        let _e556 = uy[0u];
        let _e560 = det;
        local_27 = (vec2<f32>(((_e538 * _e540) - (_e543 * _e545)), ((_e549 * _e551) - (_e554 * _e556))) / vec2(_e560));
    } else {
        local_27 = vec2<f32>(0f, 0f);
    }
    let _e563 = local_27;
    slope_1 = _e563;
    let _e564 = radius;
    let _e566 = texel_4;
    let _e568 = size_5;
    let _e570 = (*i_8);
    let _e573 = unnamed_1.cascadeDepths[_e570];
    limit_1 = ((((4f * _e564) * _e566) * _e568) / _e573);
    let _e576 = c_8[2u];
    let _e577 = texel_4;
    let _e579 = (*i_8);
    let _e582 = unnamed_1.cascadeDepths[_e579];
    let _e585 = slope_1;
    let _e587 = size_5;
    let _e589 = limit_1;
    z_1 = ((_e576 - ((0.6f * _e577) / _e582)) - min((length(_e585) / _e587), _e589));
    let _e592 = size_5;
    lo_5 = vec2((0.5f / _e592));
    let _e595 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e595);
    v_9 = 0f;
    let _e597 = entersSurface_u0028_();
    lightEnters_1 = _e597;
    let _e598 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e598);
    let _e600 = uv_6;
    let _e601 = offset_1;
    let _e603 = lo_5;
    let _e604 = hi_5;
    q_3 = clamp((_e600 + _e601), _e603, _e604);
    let _e606 = z_1;
    let _e607 = slope_1;
    let _e608 = offset_1;
    let _e610 = limit_1;
    let _e612 = limit_1;
    plane = (_e606 + clamp(dot(_e607, _e608), -(_e610), _e612));
    let _e615 = (*i_8);
    let _e618 = q_3[0u];
    let _e620 = count_4;
    let _e623 = q_3[1u];
    let _e625 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e615) + _e618) / _e620), _e623), 0f);
    d_10 = _e625.x;
    let _e627 = lightEnters_1;
    if _e627 {
        let _e628 = plane;
        let _e629 = d_10;
        let _e631 = (*i_8);
        let _e634 = unnamed_1.cascadeDepths[_e631];
        param_178 = ((_e628 - _e629) * _e634);
        let _e636 = pastOccluder_u0028_f1_u003b((&param_178));
        local_28 = _e636;
    } else {
        let _e637 = plane;
        let _e638 = d_10;
        local_28 = step(_e637, _e638);
    }
    let _e640 = local_28;
    let _e641 = v_9;
    v_9 = (_e641 + _e640);
    let _e643 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e643);
    let _e645 = uv_6;
    let _e646 = offset_2;
    let _e648 = lo_5;
    let _e649 = hi_5;
    q_4 = clamp((_e645 + _e646), _e648, _e649);
    let _e651 = z_1;
    let _e652 = slope_1;
    let _e653 = offset_2;
    let _e655 = limit_1;
    let _e657 = limit_1;
    plane_1 = (_e651 + clamp(dot(_e652, _e653), -(_e655), _e657));
    let _e660 = (*i_8);
    let _e663 = q_4[0u];
    let _e665 = count_4;
    let _e668 = q_4[1u];
    let _e670 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e660) + _e663) / _e665), _e668), 0f);
    d_11 = _e670.x;
    let _e672 = lightEnters_1;
    if _e672 {
        let _e673 = plane_1;
        let _e674 = d_11;
        let _e676 = (*i_8);
        let _e679 = unnamed_1.cascadeDepths[_e676];
        param_179 = ((_e673 - _e674) * _e679);
        let _e681 = pastOccluder_u0028_f1_u003b((&param_179));
        local_29 = _e681;
    } else {
        let _e682 = plane_1;
        let _e683 = d_11;
        local_29 = step(_e682, _e683);
    }
    let _e685 = local_29;
    let _e686 = v_9;
    v_9 = (_e686 + _e685);
    let _e688 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e688);
    let _e690 = uv_6;
    let _e691 = offset_3;
    let _e693 = lo_5;
    let _e694 = hi_5;
    q_5 = clamp((_e690 + _e691), _e693, _e694);
    let _e696 = z_1;
    let _e697 = slope_1;
    let _e698 = offset_3;
    let _e700 = limit_1;
    let _e702 = limit_1;
    plane_2 = (_e696 + clamp(dot(_e697, _e698), -(_e700), _e702));
    let _e705 = (*i_8);
    let _e708 = q_5[0u];
    let _e710 = count_4;
    let _e713 = q_5[1u];
    let _e715 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e705) + _e708) / _e710), _e713), 0f);
    d_12 = _e715.x;
    let _e717 = lightEnters_1;
    if _e717 {
        let _e718 = plane_2;
        let _e719 = d_12;
        let _e721 = (*i_8);
        let _e724 = unnamed_1.cascadeDepths[_e721];
        param_180 = ((_e718 - _e719) * _e724);
        let _e726 = pastOccluder_u0028_f1_u003b((&param_180));
        local_30 = _e726;
    } else {
        let _e727 = plane_2;
        let _e728 = d_12;
        local_30 = step(_e727, _e728);
    }
    let _e730 = local_30;
    let _e731 = v_9;
    v_9 = (_e731 + _e730);
    let _e733 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e733);
    let _e735 = uv_6;
    let _e736 = offset_4;
    let _e738 = lo_5;
    let _e739 = hi_5;
    q_6 = clamp((_e735 + _e736), _e738, _e739);
    let _e741 = z_1;
    let _e742 = slope_1;
    let _e743 = offset_4;
    let _e745 = limit_1;
    let _e747 = limit_1;
    plane_3 = (_e741 + clamp(dot(_e742, _e743), -(_e745), _e747));
    let _e750 = (*i_8);
    let _e753 = q_6[0u];
    let _e755 = count_4;
    let _e758 = q_6[1u];
    let _e760 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e750) + _e753) / _e755), _e758), 0f);
    d_13 = _e760.x;
    let _e762 = lightEnters_1;
    if _e762 {
        let _e763 = plane_3;
        let _e764 = d_13;
        let _e766 = (*i_8);
        let _e769 = unnamed_1.cascadeDepths[_e766];
        param_181 = ((_e763 - _e764) * _e769);
        let _e771 = pastOccluder_u0028_f1_u003b((&param_181));
        local_31 = _e771;
    } else {
        let _e772 = plane_3;
        let _e773 = d_13;
        local_31 = step(_e772, _e773);
    }
    let _e775 = local_31;
    let _e776 = v_9;
    v_9 = (_e776 + _e775);
    let _e778 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e778);
    let _e780 = uv_6;
    let _e781 = offset_5;
    let _e783 = lo_5;
    let _e784 = hi_5;
    q_7 = clamp((_e780 + _e781), _e783, _e784);
    let _e786 = z_1;
    let _e787 = slope_1;
    let _e788 = offset_5;
    let _e790 = limit_1;
    let _e792 = limit_1;
    plane_4 = (_e786 + clamp(dot(_e787, _e788), -(_e790), _e792));
    let _e795 = (*i_8);
    let _e798 = q_7[0u];
    let _e800 = count_4;
    let _e803 = q_7[1u];
    let _e805 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e795) + _e798) / _e800), _e803), 0f);
    d_14 = _e805.x;
    let _e807 = lightEnters_1;
    if _e807 {
        let _e808 = plane_4;
        let _e809 = d_14;
        let _e811 = (*i_8);
        let _e814 = unnamed_1.cascadeDepths[_e811];
        param_182 = ((_e808 - _e809) * _e814);
        let _e816 = pastOccluder_u0028_f1_u003b((&param_182));
        local_32 = _e816;
    } else {
        let _e817 = plane_4;
        let _e818 = d_14;
        local_32 = step(_e817, _e818);
    }
    let _e820 = local_32;
    let _e821 = v_9;
    v_9 = (_e821 + _e820);
    let _e823 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e823);
    let _e825 = uv_6;
    let _e826 = offset_6;
    let _e828 = lo_5;
    let _e829 = hi_5;
    q_8 = clamp((_e825 + _e826), _e828, _e829);
    let _e831 = z_1;
    let _e832 = slope_1;
    let _e833 = offset_6;
    let _e835 = limit_1;
    let _e837 = limit_1;
    plane_5 = (_e831 + clamp(dot(_e832, _e833), -(_e835), _e837));
    let _e840 = (*i_8);
    let _e843 = q_8[0u];
    let _e845 = count_4;
    let _e848 = q_8[1u];
    let _e850 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e840) + _e843) / _e845), _e848), 0f);
    d_15 = _e850.x;
    let _e852 = lightEnters_1;
    if _e852 {
        let _e853 = plane_5;
        let _e854 = d_15;
        let _e856 = (*i_8);
        let _e859 = unnamed_1.cascadeDepths[_e856];
        param_183 = ((_e853 - _e854) * _e859);
        let _e861 = pastOccluder_u0028_f1_u003b((&param_183));
        local_33 = _e861;
    } else {
        let _e862 = plane_5;
        let _e863 = d_15;
        local_33 = step(_e862, _e863);
    }
    let _e865 = local_33;
    let _e866 = v_9;
    v_9 = (_e866 + _e865);
    let _e868 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e868);
    let _e870 = uv_6;
    let _e871 = offset_7;
    let _e873 = lo_5;
    let _e874 = hi_5;
    q_9 = clamp((_e870 + _e871), _e873, _e874);
    let _e876 = z_1;
    let _e877 = slope_1;
    let _e878 = offset_7;
    let _e880 = limit_1;
    let _e882 = limit_1;
    plane_6 = (_e876 + clamp(dot(_e877, _e878), -(_e880), _e882));
    let _e885 = (*i_8);
    let _e888 = q_9[0u];
    let _e890 = count_4;
    let _e893 = q_9[1u];
    let _e895 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e885) + _e888) / _e890), _e893), 0f);
    d_16 = _e895.x;
    let _e897 = lightEnters_1;
    if _e897 {
        let _e898 = plane_6;
        let _e899 = d_16;
        let _e901 = (*i_8);
        let _e904 = unnamed_1.cascadeDepths[_e901];
        param_184 = ((_e898 - _e899) * _e904);
        let _e906 = pastOccluder_u0028_f1_u003b((&param_184));
        local_34 = _e906;
    } else {
        let _e907 = plane_6;
        let _e908 = d_16;
        local_34 = step(_e907, _e908);
    }
    let _e910 = local_34;
    let _e911 = v_9;
    v_9 = (_e911 + _e910);
    let _e913 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e913);
    let _e915 = uv_6;
    let _e916 = offset_8;
    let _e918 = lo_5;
    let _e919 = hi_5;
    q_10 = clamp((_e915 + _e916), _e918, _e919);
    let _e921 = z_1;
    let _e922 = slope_1;
    let _e923 = offset_8;
    let _e925 = limit_1;
    let _e927 = limit_1;
    plane_7 = (_e921 + clamp(dot(_e922, _e923), -(_e925), _e927));
    let _e930 = (*i_8);
    let _e933 = q_10[0u];
    let _e935 = count_4;
    let _e938 = q_10[1u];
    let _e940 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e930) + _e933) / _e935), _e938), 0f);
    d_17 = _e940.x;
    let _e942 = lightEnters_1;
    if _e942 {
        let _e943 = plane_7;
        let _e944 = d_17;
        let _e946 = (*i_8);
        let _e949 = unnamed_1.cascadeDepths[_e946];
        param_185 = ((_e943 - _e944) * _e949);
        let _e951 = pastOccluder_u0028_f1_u003b((&param_185));
        local_35 = _e951;
    } else {
        let _e952 = plane_7;
        let _e953 = d_17;
        local_35 = step(_e952, _e953);
    }
    let _e955 = local_35;
    let _e956 = v_9;
    v_9 = (_e956 + _e955);
    let _e958 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e958);
    let _e960 = uv_6;
    let _e961 = offset_9;
    let _e963 = lo_5;
    let _e964 = hi_5;
    q_11 = clamp((_e960 + _e961), _e963, _e964);
    let _e966 = z_1;
    let _e967 = slope_1;
    let _e968 = offset_9;
    let _e970 = limit_1;
    let _e972 = limit_1;
    plane_8 = (_e966 + clamp(dot(_e967, _e968), -(_e970), _e972));
    let _e975 = (*i_8);
    let _e978 = q_11[0u];
    let _e980 = count_4;
    let _e983 = q_11[1u];
    let _e985 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e975) + _e978) / _e980), _e983), 0f);
    d_18 = _e985.x;
    let _e987 = lightEnters_1;
    if _e987 {
        let _e988 = plane_8;
        let _e989 = d_18;
        let _e991 = (*i_8);
        let _e994 = unnamed_1.cascadeDepths[_e991];
        param_186 = ((_e988 - _e989) * _e994);
        let _e996 = pastOccluder_u0028_f1_u003b((&param_186));
        local_36 = _e996;
    } else {
        let _e997 = plane_8;
        let _e998 = d_18;
        local_36 = step(_e997, _e998);
    }
    let _e1000 = local_36;
    let _e1001 = v_9;
    v_9 = (_e1001 + _e1000);
    let _e1003 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1003);
    let _e1005 = uv_6;
    let _e1006 = offset_10;
    let _e1008 = lo_5;
    let _e1009 = hi_5;
    q_12 = clamp((_e1005 + _e1006), _e1008, _e1009);
    let _e1011 = z_1;
    let _e1012 = slope_1;
    let _e1013 = offset_10;
    let _e1015 = limit_1;
    let _e1017 = limit_1;
    plane_9 = (_e1011 + clamp(dot(_e1012, _e1013), -(_e1015), _e1017));
    let _e1020 = (*i_8);
    let _e1023 = q_12[0u];
    let _e1025 = count_4;
    let _e1028 = q_12[1u];
    let _e1030 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1020) + _e1023) / _e1025), _e1028), 0f);
    d_19 = _e1030.x;
    let _e1032 = lightEnters_1;
    if _e1032 {
        let _e1033 = plane_9;
        let _e1034 = d_19;
        let _e1036 = (*i_8);
        let _e1039 = unnamed_1.cascadeDepths[_e1036];
        param_187 = ((_e1033 - _e1034) * _e1039);
        let _e1041 = pastOccluder_u0028_f1_u003b((&param_187));
        local_37 = _e1041;
    } else {
        let _e1042 = plane_9;
        let _e1043 = d_19;
        local_37 = step(_e1042, _e1043);
    }
    let _e1045 = local_37;
    let _e1046 = v_9;
    v_9 = (_e1046 + _e1045);
    let _e1048 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1048);
    let _e1050 = uv_6;
    let _e1051 = offset_11;
    let _e1053 = lo_5;
    let _e1054 = hi_5;
    q_13 = clamp((_e1050 + _e1051), _e1053, _e1054);
    let _e1056 = z_1;
    let _e1057 = slope_1;
    let _e1058 = offset_11;
    let _e1060 = limit_1;
    let _e1062 = limit_1;
    plane_10 = (_e1056 + clamp(dot(_e1057, _e1058), -(_e1060), _e1062));
    let _e1065 = (*i_8);
    let _e1068 = q_13[0u];
    let _e1070 = count_4;
    let _e1073 = q_13[1u];
    let _e1075 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1065) + _e1068) / _e1070), _e1073), 0f);
    d_20 = _e1075.x;
    let _e1077 = lightEnters_1;
    if _e1077 {
        let _e1078 = plane_10;
        let _e1079 = d_20;
        let _e1081 = (*i_8);
        let _e1084 = unnamed_1.cascadeDepths[_e1081];
        param_188 = ((_e1078 - _e1079) * _e1084);
        let _e1086 = pastOccluder_u0028_f1_u003b((&param_188));
        local_38 = _e1086;
    } else {
        let _e1087 = plane_10;
        let _e1088 = d_20;
        local_38 = step(_e1087, _e1088);
    }
    let _e1090 = local_38;
    let _e1091 = v_9;
    v_9 = (_e1091 + _e1090);
    let _e1093 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1093);
    let _e1095 = uv_6;
    let _e1096 = offset_12;
    let _e1098 = lo_5;
    let _e1099 = hi_5;
    q_14 = clamp((_e1095 + _e1096), _e1098, _e1099);
    let _e1101 = z_1;
    let _e1102 = slope_1;
    let _e1103 = offset_12;
    let _e1105 = limit_1;
    let _e1107 = limit_1;
    plane_11 = (_e1101 + clamp(dot(_e1102, _e1103), -(_e1105), _e1107));
    let _e1110 = (*i_8);
    let _e1113 = q_14[0u];
    let _e1115 = count_4;
    let _e1118 = q_14[1u];
    let _e1120 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1110) + _e1113) / _e1115), _e1118), 0f);
    d_21 = _e1120.x;
    let _e1122 = lightEnters_1;
    if _e1122 {
        let _e1123 = plane_11;
        let _e1124 = d_21;
        let _e1126 = (*i_8);
        let _e1129 = unnamed_1.cascadeDepths[_e1126];
        param_189 = ((_e1123 - _e1124) * _e1129);
        let _e1131 = pastOccluder_u0028_f1_u003b((&param_189));
        local_39 = _e1131;
    } else {
        let _e1132 = plane_11;
        let _e1133 = d_21;
        local_39 = step(_e1132, _e1133);
    }
    let _e1135 = local_39;
    let _e1136 = v_9;
    v_9 = (_e1136 + _e1135);
    let _e1138 = v_9;
    return (_e1138 / 12f);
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

    let _e374 = (*p_7);
    let _e376 = unnamed.camera;
    let _e380 = unnamed_1.cascadeView;
    depth = dot((_e374 - _e376.xyz), _e380.xyz);
    let _e385 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e385);
    let _e389 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e389;
    i_9 = 0i;
    loop {
        let _e390 = i_9;
        if (_e390 < 4i) {
            let _e392 = i_9;
            let _e393 = count_5;
            if (_e392 >= _e393) {
                break;
            }
            let _e395 = i_9;
            let _e398 = unnamed_1.cascadeSplits[_e395];
            split = _e398;
            let _e399 = depth;
            let _e400 = split;
            if (_e399 <= _e400) {
                let _e402 = i_9;
                param_190 = _e402;
                let _e403 = (*p_7);
                param_191 = _e403;
                let _e404 = (*n_15);
                param_192 = _e404;
                let _e405 = (*dpdx_1);
                param_193 = _e405;
                let _e406 = (*dpdy_1);
                param_194 = _e406;
                let _e407 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194));
                v_10 = _e407;
                let _e408 = split;
                let _e409 = previous_1;
                let _e413 = unnamed_1.cascadeSettings[0u];
                band = ((_e408 - _e409) * _e413);
                let _e415 = band;
                if (_e415 > 0f) {
                    let _e417 = split;
                    let _e418 = band;
                    let _e420 = split;
                    let _e421 = depth;
                    local_40 = smoothstep((_e417 - _e418), _e420, _e421);
                } else {
                    local_40 = 0f;
                }
                let _e423 = local_40;
                f_7 = _e423;
                let _e424 = f_7;
                if (_e424 > 0f) {
                    let _e426 = v_10;
                    let _e427 = i_9;
                    let _e429 = count_5;
                    if ((_e427 + 1i) < _e429) {
                        let _e431 = i_9;
                        param_195 = (_e431 + 1i);
                        let _e433 = (*p_7);
                        param_196 = _e433;
                        let _e434 = (*n_15);
                        param_197 = _e434;
                        let _e435 = (*dpdx_1);
                        param_198 = _e435;
                        let _e436 = (*dpdy_1);
                        param_199 = _e436;
                        let _e437 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_195), (&param_196), (&param_197), (&param_198), (&param_199));
                        local_41 = _e437;
                    } else {
                        local_41 = 1f;
                    }
                    let _e438 = local_41;
                    let _e439 = f_7;
                    v_10 = mix(_e426, _e438, _e439);
                }
                let _e441 = v_10;
                return _e441;
            }
            let _e442 = split;
            previous_1 = _e442;
            continue;
        } else {
            break;
        }
        continuing {
            let _e443 = i_9;
            i_9 = (_e443 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_42: f32;
    var param_200: f32;

    let _e356 = (*uv_7);
    let _e357 = textureSample(shadowMapTexture, shadowMapSampler, _e356);
    d_22 = _e357.x;
    let _e359 = entersSurface_u0028_();
    if _e359 {
        let _e360 = (*z_2);
        let _e361 = d_22;
        let _e363 = (*range_1);
        param_200 = ((_e360 - _e361) * _e363);
        let _e365 = pastOccluder_u0028_f1_u003b((&param_200));
        local_42 = _e365;
    } else {
        let _e366 = (*z_2);
        let _e367 = d_22;
        local_42 = step(_e366, _e367);
    }
    let _e369 = local_42;
    return _e369;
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
    var phi_568_: bool;
    var phi_575_: bool;

    let _e374 = (*p_8);
    let _e376 = (*p_8);
    edge_4 = min(_e374.xy, (vec2(1f) - _e376.xy));
    let _e382 = edge_4[0u];
    let _e384 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e382, _e384));
    let _e387 = fade_1;
    let _e388 = (_e387 == 0f);
    phi_568_ = _e388;
    if !(_e388) {
        let _e391 = (*p_8)[2u];
        phi_568_ = (_e391 < 0f);
    }
    let _e394 = phi_568_;
    phi_575_ = _e394;
    if !(_e394) {
        let _e397 = (*p_8)[2u];
        phi_575_ = (_e397 > 1f);
    }
    let _e400 = phi_575_;
    if _e400 {
        return 1f;
    }
    let _e401 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e401)));
    let _e407 = (*p_8)[2u];
    z_3 = (_e407 - 0.00024f);
    range_2 = 0f;
    let _e412 = unnamed.drawLightProjection[0][2u];
    let _e416 = unnamed.drawLightProjection[1][2u];
    let _e420 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e412, _e416, _e420)), 0.000001f));
    let _e425 = z_3;
    param_201 = _e425;
    let _e426 = (*p_8);
    param_202 = _e426.xy;
    let _e428 = range_2;
    param_203 = _e428;
    let _e429 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_201), (&param_202), (&param_203));
    v_11 = _e429;
    let _e430 = d_23;
    a_5 = (_e430 * vec2<f32>(0.53f, 1.23f));
    let _e432 = d_23;
    b_4 = (_e432 * vec2<f32>(1.23f, -0.53f));
    let _e434 = (*p_8);
    let _e436 = a_5;
    let _e438 = z_3;
    param_204 = _e438;
    param_205 = (_e434.xy + _e436);
    let _e439 = range_2;
    param_206 = _e439;
    let _e440 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_204), (&param_205), (&param_206));
    let _e441 = (*p_8);
    let _e443 = a_5;
    let _e445 = z_3;
    param_207 = _e445;
    param_208 = (_e441.xy - _e443);
    let _e446 = range_2;
    param_209 = _e446;
    let _e447 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_207), (&param_208), (&param_209));
    let _e449 = v_11;
    v_11 = (_e449 + (_e440 + _e447));
    let _e451 = (*p_8);
    let _e453 = b_4;
    let _e455 = z_3;
    param_210 = _e455;
    param_211 = (_e451.xy + _e453);
    let _e456 = range_2;
    param_212 = _e456;
    let _e457 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_210), (&param_211), (&param_212));
    let _e458 = (*p_8);
    let _e460 = b_4;
    let _e462 = z_3;
    param_213 = _e462;
    param_214 = (_e458.xy - _e460);
    let _e463 = range_2;
    param_215 = _e463;
    let _e464 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_213), (&param_214), (&param_215));
    let _e466 = v_11;
    v_11 = (_e466 + (_e457 + _e464));
    let _e468 = v_11;
    let _e470 = fade_1;
    return mix(1f, (_e468 * 0.2f), _e470);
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
    var phi_2439_: bool;
    var phi_2478_: bool;
    var phi_2489_: bool;

    phi_2439_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e372 = unnamed_1.smokeMap[3i][2u];
        phi_2439_ = (_e372 < 0.5f);
    }
    let _e375 = phi_2439_;
    if _e375 {
        return 1f;
    }
    let _e378 = unnamed_1.smokeMap[2i];
    let _e379 = (*p_9);
    at_10 = dot(_e378, vec4<f32>(_e379.x, _e379.y, _e379.z, 1f));
    let _e387 = unnamed_1.smokeMap[0i];
    let _e388 = (*p_9);
    let _e396 = unnamed_1.smokeMap[1i];
    let _e397 = (*p_9);
    uv_8 = vec2<f32>(dot(_e387, vec4<f32>(_e388.x, _e388.y, _e388.z, 1f)), dot(_e396, vec4<f32>(_e397.x, _e397.y, _e397.z, 1f)));
    let _e404 = at_10;
    let _e405 = (_e404 <= 0f);
    phi_2478_ = _e405;
    if !(_e405) {
        let _e407 = uv_8;
        phi_2478_ = any((_e407 < vec2<f32>(0f, 0f)));
    }
    let _e411 = phi_2478_;
    phi_2489_ = _e411;
    if !(_e411) {
        let _e413 = uv_8;
        let _e417 = unnamed_1.smokeMap[3i][1u];
        phi_2489_ = any((_e413 >= vec2((_e417 - 1f))));
    }
    let _e423 = phi_2489_;
    if _e423 {
        return 1f;
    }
    let _e424 = uv_8;
    a_6 = vec2<i32>(_e424);
    side_3 = vec2<i32>(2i, 1i);
    let _e429 = unnamed_1.smokeMap[3i][0u];
    let _e432 = a_6;
    let _e433 = side_3;
    corner_1 = (vec2<i32>(i32(_e429), 0i) + (_e432 * _e433));
    let _e436 = uv_8;
    let _e437 = a_6;
    f_8 = (_e436 - vec2<f32>(_e437));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e440 = n_16;
        if (_e440 < 4i) {
            let _e442 = n_16;
            let _e444 = n_16;
            smokeStep_1 = vec2<i32>((_e442 & 1i), (_e444 >> u32(1i)));
            let _e448 = corner_1;
            let _e449 = smokeStep_1;
            let _e450 = side_3;
            texel_5 = (_e448 + (_e449 * _e450));
            let _e454 = smokeStep_1[0u];
            if (_e454 == 1i) {
                let _e457 = f_8[0u];
                local_43 = _e457;
            } else {
                let _e459 = f_8[0u];
                local_43 = (1f - _e459);
            }
            let _e461 = local_43;
            let _e463 = smokeStep_1[1u];
            if (_e463 == 1i) {
                let _e466 = f_8[1u];
                local_44 = _e466;
            } else {
                let _e468 = f_8[1u];
                local_44 = (1f - _e468);
            }
            let _e470 = local_44;
            share_2 = (_e461 * _e470);
            let _e472 = share_2;
            let _e473 = texel_5;
            let _e474 = textureLoad(localLightDataTexture, _e473, 0i);
            let _e476 = smokeNear_2;
            smokeNear_2 = (_e476 + (_e474 * _e472));
            let _e478 = share_2;
            let _e479 = texel_5;
            let _e481 = textureLoad(localLightDataTexture, (_e479 + vec2<i32>(1i, 0i)), 0i);
            let _e483 = smokeFar_2;
            smokeFar_2 = (_e483 + (_e481 * _e478));
            continue;
        } else {
            break;
        }
        continuing {
            let _e485 = n_16;
            n_16 = (_e485 + 1i);
        }
    }
    let _e487 = smokeNear_2;
    param_216 = _e487;
    let _e488 = smokeFar_2;
    param_217 = _e488;
    let _e489 = at_10;
    param_218 = _e489;
    let _e490 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    return _e490;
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
    var phi_2175_: bool;
    var phi_2182_: bool;
    var phi_2189_: bool;

    phi_2175_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e366 = (*layer_4)[1u];
        phi_2175_ = (_e366 <= 0f);
    }
    let _e369 = phi_2175_;
    phi_2182_ = _e369;
    if !(_e369) {
        let _e372 = (*map)[3u];
        phi_2182_ = (_e372 <= 0f);
    }
    let _e375 = phi_2182_;
    phi_2189_ = _e375;
    if !(_e375) {
        let _e378 = (*l_5)[1u];
        phi_2189_ = (_e378 <= 0.01f);
    }
    let _e381 = phi_2189_;
    if _e381 {
        return 1f;
    }
    let _e383 = (*p_10)[1u];
    let _e385 = (*layer_4)[0u];
    let _e388 = (*layer_4)[1u];
    h_7 = max(((_e383 - _e385) / _e388), 0f);
    let _e391 = h_7;
    if (_e391 >= 1f) {
        return 1f;
    }
    let _e393 = (*p_10);
    let _e395 = (*l_5);
    let _e398 = (*layer_4)[0u];
    let _e400 = (*p_10)[1u];
    let _e403 = (*l_5)[1u];
    let _e407 = (*layer_4);
    let _e411 = (*map)[0u];
    at_11 = ((((_e393.xz + (_e395.xz * ((_e398 - _e400) / _e403))) - _e407.zw) * _e411) - vec2(0.5f));
    let _e415 = at_11;
    side_4 = abs(((_e415 / vec2(127.5f)) - vec2(1f)));
    let _e422 = side_4[0u];
    let _e424 = side_4[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e422, _e424)));
    let _e429 = (*map)[2u];
    light_8 = _e429;
    let _e430 = inside_5;
    if (_e430 > 0f) {
        let _e432 = at_11;
        let _e435 = (*map)[1u];
        texel_6 = (vec2<i32>(_e432) + vec2<i32>(i32(_e435), 0i));
        let _e439 = at_11;
        f_9 = fract(_e439);
        let _e441 = texel_6;
        let _e442 = textureLoad(localLightDataTexture, _e441, 0i);
        let _e443 = texel_6;
        let _e445 = textureLoad(localLightDataTexture, (_e443 + vec2<i32>(1i, 0i)), 0i);
        let _e447 = f_9[0u];
        let _e450 = texel_6;
        let _e452 = textureLoad(localLightDataTexture, (_e450 + vec2<i32>(0i, 1i)), 0i);
        let _e453 = texel_6;
        let _e455 = textureLoad(localLightDataTexture, (_e453 + vec2<i32>(1i, 1i)), 0i);
        let _e457 = f_9[0u];
        let _e461 = f_9[1u];
        depth_1 = mix(mix(_e442, _e445, vec4(_e447)), mix(_e452, _e455, vec4(_e457)), vec4(_e461));
        let _e464 = h_7;
        part_1 = i32((4f * _e464));
        let _e467 = light_8;
        let _e468 = part_1;
        let _e470 = depth_1[_e468];
        let _e471 = part_1;
        if (_e471 < 3i) {
            let _e473 = part_1;
            let _e476 = depth_1[(_e473 + 1i)];
            local_45 = _e476;
        } else {
            local_45 = 0f;
        }
        let _e477 = local_45;
        let _e478 = h_7;
        let _e484 = inside_5;
        light_8 = mix(_e467, exp(-(mix(_e470, _e477, fract((4f * _e478))))), _e484);
    }
    let _e486 = light_8;
    let _e488 = (*map)[3u];
    return mix(1f, _e486, _e488);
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
    var phi_2871_: bool;

    let _e396 = unnamed.sun;
    param_219 = _e396.xyz;
    param_220 = vec3<f32>(0f, 0f, 0f);
    let _e398 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_219), (&param_220));
    l_6 = _e398;
    let _e399 = world;
    param_221 = _e399;
    let _e400 = l_6;
    param_222 = _e400;
    let _e402 = unnamed_1.cloudLayer;
    param_223 = _e402;
    let _e404 = unnamed_1.cloudMap;
    param_224 = _e404;
    let _e405 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_221), (&param_222), (&param_223), (&param_224));
    clouds = _e405;
    let _e406 = world;
    let _e407 = smokeBall;
    let _e411 = smokeBall[3u];
    let _e412 = l_6;
    param_225 = ((_e406 + _e407.xyz) + (_e412 * _e411));
    let _e415 = smokeSun_u0028_vf3_u003b((&param_225));
    let _e416 = clouds;
    clouds = (_e416 * _e415);
    phi_2871_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e421 = unnamed_1.cascadeView[3u];
        phi_2871_ = (_e421 < 0.5f);
    }
    let _e424 = phi_2871_;
    if _e424 {
        let _e426 = unnamed.drawLightProjection;
        let _e427 = world;
        let _e428 = surfaceNormal;
        let _e430 = (_e427 + (_e428 * 0.022f));
        shadowCoord = (_e426 * vec4<f32>(_e430.x, _e430.y, _e430.z, 1f)).xyz;
        let _e437 = shadowCoord;
        let _e441 = ((_e437.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e441.x;
        shadowCoord[1u] = _e441.y;
        let _e446 = entersSurface_u0028_();
        if _e446 {
            let _e448 = unnamed.drawLightProjection;
            let _e449 = world;
            let _e450 = shadowOffset;
            let _e451 = (_e449 + _e450);
            param_226 = (((_e448 * vec4<f32>(_e451.x, _e451.y, _e451.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e460 = visibility_u0028_vf3_u003b((&param_226));
            let _e461 = clouds;
            return (_e460 * _e461);
        }
        let _e463 = (*through);
        if (_e463 > 0f) {
            let _e465 = shadowCoord;
            let _e467 = unnamed.drawLightProjection;
            let _e468 = l_6;
            let _e469 = (*through);
            let _e470 = (_e468 * _e469);
            param_227 = (_e465 + ((_e467 * vec4<f32>(_e470.x, _e470.y, _e470.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e479 = visibility_u0028_vf3_u003b((&param_227));
            let _e480 = clouds;
            return (_e479 * _e480);
        }
        let _e482 = shadowCoord;
        param_228 = _e482;
        let _e483 = visibility_u0028_vf3_u003b((&param_228));
        let _e484 = clouds;
        return (_e483 * _e484);
    }
    let _e486 = (*n_17);
    let _e487 = l_6;
    if (dot(_e486, _e487) < 0f) {
        let _e490 = (*n_17);
        local_46 = -(_e490);
    } else {
        let _e492 = (*n_17);
        local_46 = _e492;
    }
    let _e493 = local_46;
    b_5 = _e493;
    let _e494 = entersSurface_u0028_();
    lightEnters_2 = _e494;
    let _e495 = lightEnters_2;
    if _e495 {
        let _e496 = world;
        let _e497 = shadowOffset;
        param_229 = (_e496 + _e497);
        let _e499 = l_6;
        param_230 = _e499;
        let _e500 = (*dpdx_2);
        param_231 = _e500;
        let _e501 = (*dpdy_2);
        param_232 = _e501;
        let _e502 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_229), (&param_230), (&param_231), (&param_232));
        let _e503 = clouds;
        return (_e502 * _e503);
    }
    let _e505 = (*through);
    if (_e505 > 0f) {
        let _e507 = world;
        let _e508 = l_6;
        let _e509 = (*through);
        param_233 = (_e507 + (_e508 * _e509));
        let _e512 = b_5;
        param_234 = _e512;
        let _e513 = (*dpdx_2);
        param_235 = _e513;
        let _e514 = (*dpdy_2);
        param_236 = _e514;
        let _e515 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_233), (&param_234), (&param_235), (&param_236));
        let _e516 = clouds;
        return (_e515 * _e516);
    }
    let _e518 = world;
    param_237 = _e518;
    let _e519 = b_5;
    param_238 = _e519;
    let _e520 = (*dpdx_2);
    param_239 = _e520;
    let _e521 = (*dpdy_2);
    param_240 = _e521;
    let _e522 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_237), (&param_238), (&param_239), (&param_240));
    let _e523 = clouds;
    return (_e522 * _e523);
}

fn hash21_u0028_vf2_u003b(p_11: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e352 = (*p_11);
    a_7 = fract((_e352.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e356 = a_7;
    let _e357 = a_7;
    let _e362 = a_7;
    a_7 = (_e362 + vec3(dot(_e356, (_e357.yzx + vec3(33.33f)))));
    let _e366 = a_7[0u];
    let _e368 = a_7[1u];
    let _e371 = a_7[2u];
    return fract(((_e366 + _e368) * _e371));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_12: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_251: vec2<f32>;
    var center_1: vec2<f32>;
    var param_252: vec2<f32>;
    var age: f32;
    var d_24: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_48: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e366 = layer_5;
        if (_e366 < 2i) {
            let _e368 = (*xz);
            let _e370 = layer_5;
            let _e373 = layer_5;
            p_12 = ((_e368 * 3.1f) + vec2<f32>((f32(_e370) * 17.3f), (f32(_e373) * 7.9f)));
            let _e378 = p_12;
            cell_3 = floor(_e378);
            let _e380 = cell_3;
            let _e381 = layer_5;
            param_251 = (_e380 + vec2((f32(_e381) * 31f)));
            let _e386 = hash21_u0028_vf2_u003b((&param_251));
            seed = _e386;
            let _e387 = cell_3;
            let _e390 = seed;
            let _e391 = cell_3;
            param_252 = (_e391 + vec2(5.7f));
            let _e394 = hash21_u0028_vf2_u003b((&param_252));
            center_1 = ((_e387 + vec2(0.25f)) + (vec2<f32>(_e390, _e394) * 0.5f));
            let _e398 = (*time);
            let _e400 = seed;
            age = fract(((_e398 * 1.1f) + (_e400 * 7.3f)));
            let _e404 = p_12;
            let _e405 = center_1;
            d_24 = (_e404 - _e405);
            let _e407 = d_24;
            r_4 = length(_e407);
            let _e409 = r_4;
            let _e410 = age;
            ring = (_e409 - (_e410 * 0.45f));
            let _e413 = ring;
            let _e416 = ring;
            let _e418 = ring;
            let _e423 = age;
            wave = ((sin((_e413 * 42f)) * exp(((-(_e416) * _e418) * 160f))) * (1f - _e423));
            let _e426 = r_4;
            if (_e426 > 0.0001f) {
                let _e428 = d_24;
                let _e429 = r_4;
                let _e432 = wave;
                local_48 = ((_e428 / vec2(_e429)) * _e432);
            } else {
                local_48 = vec2<f32>(0f, 0f);
            }
            let _e434 = local_48;
            let _e435 = slope_2;
            slope_2 = (_e435 + _e434);
            continue;
        } else {
            break;
        }
        continuing {
            let _e437 = layer_5;
            layer_5 = (_e437 + 1i);
        }
    }
    let _e439 = slope_2;
    return (_e439 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_10: vec2<f32>;
    var param_253: vec2<f32>;
    var param_254: vec2<f32>;
    var param_255: vec2<f32>;
    var param_256: vec2<f32>;

    let _e357 = (*p_13);
    q_15 = floor(_e357);
    let _e359 = (*p_13);
    f_10 = fract(_e359);
    let _e361 = f_10;
    let _e362 = f_10;
    let _e364 = f_10;
    f_10 = ((_e361 * _e362) * (vec2(3f) - (_e364 * 2f)));
    let _e369 = q_15;
    param_253 = _e369;
    let _e370 = hash21_u0028_vf2_u003b((&param_253));
    let _e371 = q_15;
    param_254 = (_e371 + vec2<f32>(1f, 0f));
    let _e373 = hash21_u0028_vf2_u003b((&param_254));
    let _e375 = f_10[0u];
    let _e377 = q_15;
    param_255 = (_e377 + vec2<f32>(0f, 1f));
    let _e379 = hash21_u0028_vf2_u003b((&param_255));
    let _e380 = q_15;
    param_256 = (_e380 + vec2<f32>(1f, 1f));
    let _e382 = hash21_u0028_vf2_u003b((&param_256));
    let _e384 = f_10[0u];
    let _e387 = f_10[1u];
    return mix(mix(_e370, _e373, _e375), mix(_e379, _e382, _e384), _e387);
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
    var local_49: vec2<f32>;
    var param_267: vec2<f32>;
    var param_268: f32;
    var level_2: f32;
    var lying: f32;
    var param_269: vec2<f32>;

    let _e384 = world;
    param_257 = _e384;
    let _e385 = shelterCover_u0028_vf3_u003b((&param_257));
    boxes = _e385;
    let _e386 = boxes;
    let _e387 = world;
    param_258 = _e387;
    let _e388 = (*geometric);
    param_259 = _e388;
    param_260 = 0i;
    let _e389 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_258), (&param_259), (&param_260));
    cover_2 = max(_e386, _e389);
    let _e394 = unnamed_1.weatherData[0i][0u];
    let _e398 = unnamed_1.weatherData[1i][0u];
    let _e399 = cover_2;
    wet = mix(_e394, _e398, _e399);
    snow = 0f;
    let _e404 = unnamed_1.weatherData[0i][2u];
    let _e408 = unnamed_1.weatherData[1i][1u];
    if ((_e404 + _e408) > 0f) {
        let _e414 = unnamed_1.weatherData[0i][2u];
        let _e418 = unnamed_1.weatherData[1i][1u];
        let _e419 = boxes;
        let _e420 = world;
        param_261 = _e420;
        let _e421 = (*geometric);
        param_262 = _e421;
        param_263 = 1i;
        let _e422 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_261), (&param_262), (&param_263));
        snow = mix(_e414, _e418, max(_e419, _e422));
    }
    let _e428 = unnamed_1.weatherData[0i][1u];
    let _e429 = cover_2;
    puddles = (_e428 * (1f - _e429));
    let _e435 = unnamed_1.weatherData[20i][3u];
    let _e436 = cover_2;
    rings = (_e435 * (1f - _e436));
    let _e440 = (*geometric)[1u];
    up = clamp(_e440, 0f, 1f);
    let _e442 = world;
    let _e447 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e442.xz / vec2(max(_e447, 0.001f)));
    let _e451 = xz_1;
    param_264 = _e451;
    let _e452 = noise2_u0028_vf2_u003b((&param_264));
    let _e454 = xz_1;
    param_265 = ((_e454 * 2.7f) + vec2(3.1f));
    let _e458 = noise2_u0028_vf2_u003b((&param_265));
    let _e461 = xz_1;
    param_266 = ((_e461 * 7.3f) + vec2(1.7f));
    let _e465 = noise2_u0028_vf2_u003b((&param_266));
    pattern = (((0.62f * _e452) + (0.26f * _e458)) + (0.12f * _e465));
    let _e468 = wet;
    if (_e468 > 0f) {
        let _e470 = wet;
        let _e471 = up;
        let _e475 = pattern;
        w_2 = ((_e470 * (0.45f + (0.55f * _e471))) * (0.85f + (0.3f * _e475)));
        let _e479 = w_2;
        w_2 = clamp(_e479, 0f, 1f);
        let _e481 = w_2;
        let _e483 = (*metallic_4);
        let _e487 = (*base_7);
        (*base_7) = (_e487 * (1f - ((0.5f * _e481) * (1f - _e483))));
        let _e489 = (*roughness_9);
        let _e490 = (*roughness_9);
        let _e492 = w_2;
        (*roughness_9) = mix(_e489, min(_e490, 0.12f), _e492);
    }
    let _e494 = puddles;
    let _e496 = up;
    if ((_e494 > 0f) && (_e496 > 0.9f)) {
        let _e499 = puddles;
        let _e502 = puddles;
        let _e505 = pattern;
        let _e508 = up;
        water = (smoothstep(((1f - _e499) - 0.04f), ((1f - _e502) + 0.04f), (1f - _e505)) * smoothstep(0.9f, 0.97f, _e508));
        let _e511 = water;
        let _e513 = (*metallic_4);
        let _e517 = (*base_7);
        (*base_7) = (_e517 * (1f - ((0.35f * _e511) * (1f - _e513))));
        let _e519 = (*metallic_4);
        let _e520 = water;
        (*metallic_4) = mix(_e519, 0f, _e520);
        let _e522 = (*roughness_9);
        let _e523 = water;
        (*roughness_9) = mix(_e522, 0.02f, _e523);
        let _e525 = (*ao_2);
        let _e526 = water;
        (*ao_2) = mix(_e525, 1f, _e526);
        let _e528 = rings;
        if (_e528 > 0f) {
            let _e530 = rings;
            let _e531 = world;
            param_267 = _e531.xz;
            let _e535 = unnamed.camera[3u];
            param_268 = _e535;
            let _e536 = ripples_u0028_vf2_u003b_f1_u003b((&param_267), (&param_268));
            local_49 = (_e536 * _e530);
        } else {
            local_49 = vec2<f32>(0f, 0f);
        }
        let _e538 = local_49;
        slope_3 = _e538;
        let _e539 = (*n_18);
        let _e541 = slope_3[0u];
        let _e544 = slope_3[1u];
        let _e548 = water;
        (*n_18) = normalize(mix(_e539, normalize(vec3<f32>(-(_e541), 1f, -(_e544))), vec3(_e548)));
    }
    let _e552 = snow;
    if (_e552 > 0f) {
        let _e554 = up;
        level_2 = smoothstep(0.1f, 0.7f, _e554);
        let _e556 = level_2;
        let _e557 = snow;
        let _e560 = snow;
        let _e563 = pattern;
        let _e566 = world;
        param_269 = (_e566.xz * 9.1f);
        let _e569 = noise2_u0028_vf2_u003b((&param_269));
        lying = (_e556 * smoothstep(((1f - _e557) - 0.1f), ((1f - _e560) + 0.1f), ((1f - (0.5f * _e563)) - (0.5f * _e569))));
        let _e574 = lying;
        snowCover = _e574;
        let _e575 = (*base_7);
        let _e576 = lying;
        (*base_7) = mix(_e575, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e576));
        let _e579 = (*metallic_4);
        let _e580 = lying;
        (*metallic_4) = mix(_e579, 0f, _e580);
        let _e582 = (*roughness_9);
        let _e583 = lying;
        (*roughness_9) = mix(_e582, 0.7f, _e583);
        let _e585 = (*ao_2);
        let _e586 = lying;
        (*ao_2) = mix(_e585, 1f, _e586);
        let _e588 = (*n_18);
        let _e589 = (*geometric);
        let _e590 = lying;
        (*n_18) = normalize(mix(_e588, _e589, vec3(_e590)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;

    let _e357 = coord;
    let _e358 = dpdx(_e357);
    uvX = _e358;
    let _e359 = coord;
    let _e360 = dpdy(_e359);
    uvY = _e360;
    let _e362 = uvX[0u];
    let _e364 = uvY[1u];
    let _e367 = uvX[1u];
    let _e369 = uvY[0u];
    det_1 = ((_e362 * _e364) - (_e367 * _e369));
    let _e372 = (*dpdy_3);
    let _e374 = uvX[0u];
    let _e376 = (*dpdx_3);
    let _e378 = uvY[0u];
    let _e381 = det_1;
    param_270 = (((_e372 * _e374) - (_e376 * _e378)) * select(1f, -1f, (_e381 < 0f)));
    param_271 = vec3<f32>(0f, 1f, 0f);
    let _e385 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
    return _e385;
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
    var local_50: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;

    let _e365 = world;
    let _e366 = dpdx(_e365);
    dx = _e366;
    let _e367 = world;
    let _e368 = dpdy(_e367);
    dy = _e368;
    let _e369 = coord;
    let _e370 = dpdx(_e369);
    uvX_1 = _e370;
    let _e371 = coord;
    let _e372 = dpdy(_e371);
    uvY_1 = _e372;
    let _e374 = uvX_1[0u];
    let _e376 = uvY_1[1u];
    let _e379 = uvX_1[1u];
    let _e381 = uvY_1[0u];
    det_2 = ((_e374 * _e376) - (_e379 * _e381));
    let _e384 = det_2;
    let _e385 = det_2;
    let _e387 = uvX_1;
    let _e388 = uvX_1;
    let _e391 = uvY_1;
    let _e392 = uvY_1;
    if ((_e384 * _e385) <= ((0.0000000001f * dot(_e387, _e388)) * dot(_e391, _e392))) {
        let _e396 = (*n_19);
        return _e396;
    }
    let _e397 = dx;
    let _e399 = uvY_1[1u];
    let _e401 = dy;
    let _e403 = uvX_1[1u];
    let _e406 = det_2;
    du = (((_e397 * _e399) - (_e401 * _e403)) * sign(_e406));
    let _e409 = dy;
    let _e411 = uvX_1[0u];
    let _e413 = dx;
    let _e415 = uvY_1[0u];
    let _e418 = det_2;
    dv = (((_e409 * _e411) - (_e413 * _e415)) * sign(_e418));
    let _e421 = du;
    let _e422 = (*n_19);
    let _e423 = (*n_19);
    let _e424 = du;
    tangent = (_e421 - (_e422 * dot(_e423, _e424)));
    let _e428 = tangent;
    let _e429 = tangent;
    let _e431 = du;
    let _e432 = du;
    if (dot(_e428, _e429) <= (0.0000000001f * dot(_e431, _e432))) {
        let _e436 = (*n_19);
        return _e436;
    }
    let _e437 = tangent;
    tangent = normalize(_e437);
    let _e439 = (*n_19);
    let _e440 = tangent;
    bitangent = cross(_e439, _e440);
    let _e442 = bitangent;
    let _e443 = dv;
    handedness = dot(_e442, _e443);
    let _e445 = handedness;
    let _e446 = handedness;
    let _e448 = dv;
    let _e449 = dv;
    if ((_e445 * _e446) <= (0.0000000001f * dot(_e448, _e449))) {
        let _e453 = (*n_19);
        return _e453;
    }
    let _e454 = (*sampleRGB);
    local_50 = ((_e454 * 2f) - vec3(1f));
    let _e460 = unnamed.emissionNormal[3u];
    let _e461 = local_50;
    let _e463 = (_e461.xy * _e460);
    local_50[0u] = _e463.x;
    local_50[1u] = _e463.y;
    let _e468 = tangent;
    let _e470 = local_50[0u];
    let _e472 = bitangent;
    let _e473 = handedness;
    let _e477 = local_50[1u];
    let _e480 = (*n_19);
    let _e482 = local_50[2u];
    param_272 = (((_e468 * _e470) + ((_e472 * sign(_e473)) * _e477)) + (_e480 * _e482));
    let _e485 = (*n_19);
    param_273 = _e485;
    let _e486 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    return _e486;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_51: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: f32;
    var param_288: f32;
    var param_289: f32;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var l_7: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var local_52: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var local_53: f32;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec2<f32>;
    var param_308: f32;
    var param_309: vec3<f32>;
    var param_310: f32;
    var param_311: f32;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: f32;
    var param_316: vec3<f32>;
    var param_317: f32;
    var param_318: f32;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: f32;
    var param_329: f32;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var first_3: i32;
    var count_6: i32;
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
    var param_333: i32;
    var entry: vec2<f32>;
    var local_55: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_10: i32;
    var param_334: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_335: i32;
    var intensity_1: vec4<f32>;
    var param_336: i32;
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
    var param_337: i32;
    var param_338: i32;
    var param_339: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_340: i32;
    var settings_1: vec4<f32>;
    var param_341: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_342: f32;
    var param_343: bool;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: f32;
    var local_56: f32;
    var param_348: i32;
    var param_349: i32;
    var param_350: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_354: f32;
    var param_355: f32;
    var param_356: vec3<f32>;
    var param_357: f32;
    var param_358: f32;
    var param_359: f32;
    var param_360: vec3<f32>;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: f32;
    var param_369: f32;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var param_374: vec3<f32>;
    var param_375: f32;
    var param_376: f32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: f32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: f32;
    var param_386: f32;
    var param_387: f32;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_57: f32;
    var reflection_2: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: f32;
    var param_394: f32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: f32;
    var param_401: f32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: f32;
    var param_407: f32;
    var param_408: vec3<f32>;
    var view_1: i32;
    var param_409: i32;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: f32;
    var radiance: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: vec3<f32>;
    var phi_8433_: bool;
    var phi_8489_: bool;
    var phi_8594_: bool;
    var phi_8602_: bool;
    var phi_8614_: bool;
    var phi_8629_: bool;
    var phi_9116_: bool;

    let _e584 = unnamed.baseFactor;
    let _e585 = albedo;
    base_8 = (_e584 * _e585);
    let _e588 = unnamed.emissionNormal;
    emission = _e588.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e590 = surfaceNormal;
    param_274 = _e590;
    param_275 = vec3<f32>(0f, 1f, 0f);
    let _e591 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    n_20 = _e591;
    let _e592 = cardWorld_1;
    let _e593 = dpdx(_e592);
    dpdx_4 = _e593;
    let _e594 = cardWorld_1;
    let _e595 = dpdy(_e594);
    dpdy_4 = _e595;
    let _e597 = gl_FragCoord_1[2u];
    let _e598 = dpdx(_e597);
    let _e600 = gl_FragCoord_1[2u];
    let _e601 = dpdy(_e600);
    depthSlope_1 = vec2<f32>(_e598, _e601);
    let _e604 = metalRoughOcclusion[3u];
    if (_e604 > 0.5f) {
        let _e606 = mapRegion;
        tile_3 = (_e606.zw * 0.5f);
        let _e609 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e609)));
        let _e614 = mapRegion;
        let _e616 = coord;
        let _e617 = tile_3;
        let _e619 = edge_5;
        let _e620 = edge_5;
        let _e621 = tile_3;
        let _e622 = edge_5;
        uv_9 = (_e614.xy + clamp((_e616 * _e617), _e619, max(_e620, (_e621 - _e622))));
        let _e627 = uv_9;
        let _e628 = textureSample(atlasTexture, atlasSampler, _e627);
        colorMap = _e628;
        let _e629 = colorMap;
        param_276 = _e629.xyz;
        let _e631 = srgbToLinear_u0028_vf3_u003b((&param_276));
        let _e633 = colorMap[3u];
        let _e638 = base_8;
        base_8 = (_e638 * vec4<f32>(_e631.x, _e631.y, _e631.z, _e633));
        let _e640 = uv_9;
        let _e642 = tile_3[0u];
        let _e645 = textureSample(atlasTexture, atlasSampler, (_e640 + vec2<f32>(_e642, 0f)));
        let _e646 = n_20;
        param_277 = _e646;
        param_278 = _e645.xyz;
        let _e648 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_277), (&param_278));
        n_20 = _e648;
        let _e649 = uv_9;
        let _e651 = tile_3[1u];
        let _e654 = textureSample(atlasTexture, atlasSampler, (_e649 + vec2<f32>(0f, _e651)));
        orm = _e654.xyz;
        let _e656 = uv_9;
        let _e657 = tile_3;
        let _e659 = textureSample(atlasTexture, atlasSampler, (_e656 + _e657));
        param_279 = _e659.xyz;
        let _e661 = srgbToLinear_u0028_vf3_u003b((&param_279));
        let _e662 = emission;
        emission = (_e662 * _e661);
    }
    let _e664 = bakedMaterial;
    orm = _e664.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e668 = unnamed.drawFiber[3u];
    isStrand = (_e668 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e670 = isStrand;
    if _e670 {
        let _e673 = unnamed.drawFiber[3u];
        if (_e673 > 1.5f) {
            let _e675 = surfaceNormal;
            param_280 = _e675;
            param_281 = vec3<f32>(0f, 1f, 0f);
            let _e676 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_280), (&param_281));
            local_51 = _e676;
        } else {
            let _e677 = dpdx_4;
            param_282 = _e677;
            let _e678 = dpdy_4;
            param_283 = _e678;
            let _e679 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_282), (&param_283));
            local_51 = _e679;
        }
        let _e680 = local_51;
        strand = _e680;
    }
    let _e682 = unnamed.drawScatter;
    scatter_2 = _e682.xyz;
    let _e685 = metalRoughOcclusion[0u];
    let _e687 = orm[2u];
    metallic_5 = clamp((_e685 * _e687), 0f, 1f);
    let _e691 = metalRoughOcclusion[1u];
    let _e693 = orm[1u];
    roughness_10 = clamp((_e691 * _e693), 0.045f, 1f);
    let _e697 = orm[0u];
    let _e699 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e697, _e699);
    let _e702 = unnamed.drawThin;
    thin = _e702.xyz;
    let _e705 = bakedMaterial[3u];
    let _e706 = thin;
    thin = (_e706 * _e705);
    let _e711 = unnamed_1.weatherData[1i][3u];
    let _e712 = (_e711 > 0f);
    phi_8433_ = _e712;
    if !(_e712) {
        let _e716 = unnamed_1.weatherData[0i];
        let _e719 = unnamed_1.weatherData[0i];
        let _e724 = unnamed_1.weatherData[1i][0u];
        let _e729 = unnamed_1.weatherData[1i][1u];
        phi_8433_ = (((dot(_e716, _e719) + _e724) + _e729) > 0f);
    }
    let _e733 = phi_8433_;
    weather = _e733;
    if NO_WEATHER {
        weather = false;
    }
    let _e734 = weather;
    if _e734 {
        let _e735 = base_8;
        b_6 = _e735.xyz;
        let _e737 = surfaceNormal;
        param_284 = _e737;
        param_285 = vec3<f32>(0f, 1f, 0f);
        let _e738 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_284), (&param_285));
        let _e739 = b_6;
        param_286 = _e739;
        let _e740 = metallic_5;
        param_287 = _e740;
        let _e741 = roughness_10;
        param_288 = _e741;
        let _e742 = ao_3;
        param_289 = _e742;
        let _e743 = n_20;
        param_290 = _e743;
        param_291 = _e738;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291));
        let _e744 = param_286;
        b_6 = _e744;
        let _e745 = param_287;
        metallic_5 = _e745;
        let _e746 = param_288;
        roughness_10 = _e746;
        let _e747 = param_289;
        ao_3 = _e747;
        let _e748 = param_290;
        n_20 = _e748;
        let _e749 = b_6;
        base_8[0u] = _e749.x;
        base_8[1u] = _e749.y;
        base_8[2u] = _e749.z;
    }
    let _e756 = base_8;
    shadedBase = _e756.xyz;
    let _e758 = metallic_5;
    let _e760 = snowCover;
    let _e763 = scatter_2;
    scatter_2 = (_e763 * ((1f - _e758) * (1f - _e760)));
    let _e767 = unnamed.drawScatter[3u];
    let _e768 = (_e767 > 0f);
    phi_8489_ = _e768;
    if _e768 {
        let _e769 = scatter_2;
        phi_8489_ = any((_e769 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e773 = phi_8489_;
    isSoft = _e773;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e774 = surfaceNormal;
    param_292 = _e774;
    let _e775 = n_20;
    param_293 = _e775;
    let _e776 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_292), (&param_293));
    smoothNormal_1 = _e776;
    let _e777 = snowCover;
    if (_e777 > 0.5f) {
        isStrand = false;
    }
    let _e779 = isSoft;
    if _e779 {
        let _e782 = unnamed.drawScatter[3u];
        lightDepth = _e782;
        let _e783 = smoothNormal_1;
        let _e786 = unnamed.drawScatter[3u];
        shadowOffset = (_e783 * _e786);
    }
    let _e788 = isStrand;
    if _e788 {
        isSoft = false;
        let _e791 = unnamed.drawFiber[2u];
        lightDepth = _e791;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e792 = metallic_5;
    let _e794 = snowCover;
    let _e797 = thin;
    thin = (_e797 * ((1f - _e792) * (1f - _e794)));
    let _e799 = thin;
    translucent = any((_e799 > vec3<f32>(0f, 0f, 0f)));
    let _e802 = shadedBase;
    let _e803 = thin;
    let _e808 = shadedBase;
    shadedBase = (_e808 / max(vec3<f32>(1f, 1f, 1f), (_e802 * (vec3(1f) + _e803))));
    let _e810 = shadedBase;
    let _e811 = thin;
    farBase = (_e810 * _e811);
    let _e814 = unnamed.camera;
    let _e816 = world;
    param_294 = (_e814.xyz - _e816);
    let _e818 = n_20;
    param_295 = _e818;
    let _e819 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_294), (&param_295));
    v_12 = _e819;
    let _e821 = unnamed.sun;
    param_296 = _e821.xyz;
    param_297 = vec3<f32>(0f, 0f, 0f);
    let _e823 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_296), (&param_297));
    l_7 = _e823;
    let _e824 = isStrand;
    if _e824 {
        let _e827 = unnamed.drawFiber[3u];
        if (_e827 > 1.5f) {
            let _e829 = strand;
            let _e830 = v_12;
            param_298 = (_e829 + (_e830 * 0.5f));
            let _e833 = strand;
            param_299 = _e833;
            let _e834 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
            local_52 = _e834;
        } else {
            let _e835 = v_12;
            let _e836 = strand;
            let _e837 = v_12;
            let _e838 = strand;
            param_300 = (_e835 - (_e836 * dot(_e837, _e838)));
            let _e842 = n_20;
            param_301 = _e842;
            let _e843 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
            local_52 = _e843;
        }
        let _e844 = local_52;
        n_20 = _e844;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8594_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e848 = unnamed_1.cascadeView[3u];
        phi_8594_ = (_e848 < 0.5f);
    }
    let _e851 = phi_8594_;
    phi_8602_ = _e851;
    if !(_e851) {
        let _e853 = n_20;
        let _e854 = l_7;
        phi_8602_ = (dot(_e853, _e854) > 0f);
    }
    let _e858 = phi_8602_;
    let _e859 = translucent;
    let _e861 = isSoft;
    let _e863 = isStrand;
    let _e864 = (((_e858 || _e859) || _e861) || _e863);
    phi_8614_ = _e864;
    if !(_e864) {
        let _e866 = debugView_u0028_();
        phi_8614_ = (_e866 == 9i);
    }
    let _e869 = phi_8614_;
    if _e869 {
        let _e870 = surfaceNormal;
        param_302 = _e870;
        let _e871 = n_20;
        param_303 = _e871;
        let _e872 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
        let _e873 = translucent;
        phi_8629_ = _e873;
        if _e873 {
            let _e874 = n_20;
            let _e875 = l_7;
            phi_8629_ = (dot(_e874, _e875) < 0f);
        }
        let _e879 = phi_8629_;
        if _e879 {
            let _e882 = unnamed.drawThin[3u];
            local_53 = _e882;
        } else {
            local_53 = 0f;
        }
        param_304 = _e872;
        let _e883 = dpdx_4;
        param_305 = _e883;
        let _e884 = dpdy_4;
        param_306 = _e884;
        let _e885 = depthSlope_1;
        param_307 = _e885;
        let _e886 = local_53;
        param_308 = _e886;
        let _e887 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308));
        shadow_3 = _e887;
        let _e888 = shadow_3;
        if (_e888 > 0f) {
            let _e890 = isStrand;
            if _e890 {
                let _e891 = shadedBase;
                param_309 = _e891;
                let _e892 = roughness_10;
                param_310 = _e892;
                param_311 = 1f;
                let _e893 = strand;
                param_312 = _e893;
                let _e894 = v_12;
                param_313 = _e894;
                let _e895 = l_7;
                param_314 = _e895;
                let _e896 = shadow_3;
                param_315 = _e896;
                let _e897 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
                direct_1 = _e897;
            } else {
                let _e898 = isSoft;
                if _e898 {
                    let _e899 = shadedBase;
                    param_316 = _e899;
                    let _e900 = roughness_10;
                    param_317 = _e900;
                    param_318 = 1f;
                    let _e901 = scatter_2;
                    param_319 = _e901;
                    let _e902 = n_20;
                    param_320 = _e902;
                    let _e903 = smoothNormal_1;
                    param_321 = _e903;
                    let _e904 = v_12;
                    param_322 = _e904;
                    let _e905 = l_7;
                    param_323 = _e905;
                    let _e906 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323));
                    let _e907 = shadow_3;
                    param_324 = _e907;
                    let _e908 = scatter_2;
                    param_325 = _e908;
                    let _e909 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_324), (&param_325));
                    let _e910 = shadow_3;
                    direct_1 = (_e906 * (_e909 / vec3(_e910)));
                } else {
                    let _e914 = shadedBase;
                    param_326 = _e914;
                    let _e915 = metallic_5;
                    param_327 = _e915;
                    let _e916 = roughness_10;
                    param_328 = _e916;
                    param_329 = 1f;
                    let _e917 = n_20;
                    param_330 = _e917;
                    let _e918 = v_12;
                    param_331 = _e918;
                    let _e919 = l_7;
                    param_332 = _e919;
                    let _e920 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                    direct_1 = _e920;
                }
            }
            let _e921 = translucent;
            if _e921 {
                let _e922 = farBase;
                let _e923 = n_20;
                let _e924 = l_7;
                let _e930 = direct_1;
                direct_1 = (_e930 + (_e922 * (0.96f * max(-(dot(_e923, _e924)), 0f))));
            }
            let _e934 = unnamed_1.skyLight[0i];
            let _e936 = shadow_3;
            let _e938 = direct_1;
            direct_1 = (_e938 * (_e934.xyz * _e936));
        }
    }
    first_3 = 0i;
    count_6 = 0i;
    let _e943 = unnamed_1.localLights[0i][0u];
    clustered = (_e943 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e945 = clustered;
    if _e945 {
        let _e948 = unnamed_1.localLights[1i];
        grid_3 = _e948;
        let _e951 = unnamed_1.localLights[2i];
        slices = _e951;
        let _e952 = screenPosition;
        let _e955 = screenPosition[2u];
        ndc_5 = (_e952.xy / vec2(_e955));
        let _e958 = ndc_5;
        let _e962 = grid_3;
        let _e966 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e958 * 0.5f) + vec2(0.5f)) * _e962.xy)), vec2<f32>(0f, 0f), (_e966.xy - vec2(1f))));
        let _e972 = world;
        let _e974 = unnamed.camera;
        range_3 = length((_e972 - _e974.xyz));
        let _e978 = range_3;
        let _e980 = slices[0u];
        if (_e978 <= _e980) {
            local_54 = 0i;
        } else {
            let _e982 = range_3;
            let _e984 = slices[0u];
            let _e988 = slices[1u];
            local_54 = i32(floor((log((_e982 / _e984)) * _e988)));
        }
        let _e992 = local_54;
        slice = _e992;
        let _e993 = slice;
        let _e995 = grid_3[2u];
        if (_e993 < i32(_e995)) {
            let _e998 = slice;
            let _e1000 = grid_3[1u];
            let _e1004 = tile_4[1u];
            let _e1007 = grid_3[0u];
            let _e1011 = tile_4[0u];
            cluster = ((((_e998 * i32(_e1000)) + _e1004) * i32(_e1007)) + _e1011);
            let _e1014 = grid_3[3u];
            let _e1016 = cluster;
            param_333 = (i32(_e1014) + (_e1016 / 2i));
            let _e1019 = lightTexel_u0028_i1_u003b((&param_333));
            ranges = _e1019;
            let _e1020 = cluster;
            if ((_e1020 & 1i) == 0i) {
                let _e1023 = ranges;
                local_55 = _e1023.xy;
            } else {
                let _e1025 = ranges;
                local_55 = _e1025.zw;
            }
            let _e1027 = local_55;
            entry = _e1027;
            let _e1029 = entry[0u];
            first_3 = i32(_e1029);
            let _e1032 = entry[1u];
            count_6 = i32(_e1032);
        }
    }
    k_4 = 0i;
    loop {
        let _e1034 = k_4;
        let _e1035 = count_6;
        if (_e1034 < _e1035) {
            let _e1037 = first_3;
            let _e1038 = k_4;
            item = (_e1037 + _e1038);
            let _e1043 = unnamed_1.localLights[2i][2u];
            let _e1045 = item;
            param_334 = (i32(_e1043) + (_e1045 / 4i));
            let _e1048 = lightTexel_u0028_i1_u003b((&param_334));
            let _e1049 = item;
            let _e1050 = (_e1049 & 3i);
            i_10 = i32(select(select(select(_e1048[0i], _e1048[1i], (1i == _e1050)), _e1048[2i], (2i == _e1050)), _e1048[3i], (3i == _e1050)));
            let _e1066 = i_10;
            offset_13 = (4i * _e1066);
            let _e1068 = offset_13;
            param_335 = _e1068;
            let _e1069 = lightTexel_u0028_i1_u003b((&param_335));
            source = _e1069;
            let _e1070 = offset_13;
            param_336 = (_e1070 + 1i);
            let _e1072 = lightTexel_u0028_i1_u003b((&param_336));
            intensity_1 = _e1072;
            let _e1073 = intensity_1;
            if !(any((_e1073.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1078 = source;
            let _e1080 = world;
            delta = (_e1078.xyz - _e1080);
            let _e1082 = delta;
            let _e1083 = delta;
            d2_ = dot(_e1082, _e1083);
            let _e1086 = source[3u];
            let _e1088 = source[3u];
            r2_ = (_e1086 * _e1088);
            let _e1090 = d2_;
            let _e1092 = d2_;
            let _e1093 = r2_;
            if ((_e1090 <= 0.00000000000000000001f) || (_e1092 >= _e1093)) {
                continue;
            }
            let _e1096 = delta;
            let _e1097 = d2_;
            toward = (_e1096 * inverseSqrt(_e1097));
            let _e1101 = intensity_1[3u];
            spot_1 = (_e1101 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1104 = intensity_1[3u];
            if (abs((_e1104 - 0.5f)) > 1f) {
                let _e1111 = unnamed_1.localLights[1i][3u];
                let _e1113 = i_10;
                let _e1117 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1111) + (3i * (_e1113 - i32(_e1117))));
                let _e1122 = moreAt;
                param_337 = _e1122;
                let _e1123 = lightTexel_u0028_i1_u003b((&param_337));
                lampMore = _e1123;
                let _e1125 = lampMore[0u];
                let _e1129 = unnamed.drawLayers[0u];
                if ((i32(_e1125) & i32(_e1129)) == 0i) {
                    continue;
                }
                let _e1134 = lampMore[2u];
                isArea = (_e1134 > 0f);
                let _e1136 = isArea;
                if _e1136 {
                    spot_1 = false;
                    let _e1137 = moreAt;
                    param_338 = (_e1137 + 1i);
                    let _e1139 = lightTexel_u0028_i1_u003b((&param_338));
                    areaSide_2 = _e1139;
                    let _e1140 = moreAt;
                    param_339 = (_e1140 + 2i);
                    let _e1142 = lightTexel_u0028_i1_u003b((&param_339));
                    areaRise_2 = _e1142;
                }
            }
            let _e1143 = translucent;
            let _e1144 = isSoft;
            let _e1146 = isStrand;
            litThrough = ((_e1143 || _e1144) || _e1146);
            let _e1148 = n_20;
            let _e1149 = toward;
            let _e1152 = litThrough;
            let _e1155 = isArea;
            if (((dot(_e1148, _e1149) <= 0f) && !(_e1152)) && !(_e1155)) {
                continue;
            }
            let _e1158 = d2_;
            let _e1159 = r2_;
            ratio = (_e1158 / _e1159);
            let _e1161 = ratio;
            let _e1162 = ratio;
            cutoff = max(0f, (1f - (_e1161 * _e1162)));
            let _e1166 = cutoff;
            let _e1167 = cutoff;
            let _e1169 = d2_;
            attenuation = ((_e1166 * _e1167) / max(_e1169, 0.0001f));
            let _e1173 = lampMore[1u];
            if (_e1173 != 0f) {
                let _e1175 = d2_;
                let _e1178 = lampMore[1u];
                let _e1180 = attenuation;
                attenuation = (_e1180 * pow(max(_e1175, 0.0001f), _e1178));
            }
            let _e1182 = offset_13;
            param_340 = (_e1182 + 2i);
            let _e1184 = lightTexel_u0028_i1_u003b((&param_340));
            cone = _e1184;
            let _e1185 = offset_13;
            param_341 = (_e1185 + 3i);
            let _e1187 = lightTexel_u0028_i1_u003b((&param_341));
            settings_1 = _e1187;
            shadowSpread_1 = 1f;
            let _e1188 = spot_1;
            if _e1188 {
                let _e1189 = cone;
                let _e1191 = toward;
                angle_1 = dot(_e1189.xyz, -(_e1191));
                let _e1194 = angle_1;
                let _e1196 = cone[3u];
                if (_e1194 <= _e1196) {
                    continue;
                }
                let _e1199 = settings_1[0u];
                let _e1201 = cone[3u];
                if (_e1199 > _e1201) {
                    let _e1204 = cone[3u];
                    let _e1206 = settings_1[0u];
                    let _e1207 = angle_1;
                    let _e1209 = attenuation;
                    attenuation = (_e1209 * smoothstep(_e1204, _e1206, _e1207));
                }
                let _e1212 = cone[3u];
                let _e1214 = cone[3u];
                let _e1220 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1212 * _e1214)))) / max(0.001f, _e1220));
                let _e1223 = shadowSpread_1;
                if (_e1223 > 1f) {
                    let _e1225 = shadowSpread_1;
                    let _e1226 = angle_1;
                    shadowSpread_1 = max(1f, (_e1225 * _e1226));
                }
            }
            seen_1 = 1f;
            let _e1230 = settings_1[1u];
            if (_e1230 > 0.5f) {
                let _e1232 = d2_;
                let _e1235 = settings_1[1u];
                param_342 = _e1235;
                let _e1236 = spot_1;
                param_343 = _e1236;
                let _e1237 = source;
                param_344 = _e1237.xyz;
                let _e1239 = toward;
                param_345 = _e1239;
                param_346 = sqrt(_e1232);
                let _e1240 = shadowSpread_1;
                param_347 = _e1240;
                let _e1241 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
                seen_1 = _e1241;
            }
            phi_9116_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1244 = lampMore[3u];
                phi_9116_ = (_e1244 <= 0.5f);
            }
            let _e1247 = phi_9116_;
            if _e1247 {
                local_56 = 1f;
            } else {
                let _e1249 = lampMore[3u];
                let _e1252 = world;
                let _e1253 = smokeBall;
                let _e1257 = smokeBall[3u];
                let _e1258 = toward;
                let _e1261 = source;
                let _e1264 = i_10;
                param_348 = _e1264;
                param_349 = (i32(_e1249) - 1i);
                param_350 = (((_e1252 + _e1253.xyz) + (_e1258 * _e1257)) - _e1261.xyz);
                let _e1265 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_348), (&param_349), (&param_350));
                local_56 = _e1265;
            }
            let _e1266 = local_56;
            let _e1267 = seen_1;
            seen_1 = (_e1267 * _e1266);
            let _e1269 = seen_1;
            let _e1270 = attenuation;
            attenuation = (_e1270 * _e1269);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1272 = isArea;
            if _e1272 {
                let _e1273 = cone;
                let _e1275 = toward;
                if (dot(_e1273.xyz, _e1275) >= 0f) {
                    continue;
                }
                let _e1278 = delta;
                param_351 = _e1278;
                let _e1279 = areaSide_2;
                param_352 = _e1279.xyz;
                let _e1281 = areaRise_2;
                param_353 = _e1281.xyz;
                let _e1283 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_351), (&param_352), (&param_353));
                areaArriving = _e1283;
                let _e1284 = areaArriving;
                solidAngle_1 = length(_e1284);
                let _e1286 = solidAngle_1;
                if (_e1286 <= 0.000000001f) {
                    continue;
                }
                let _e1288 = areaArriving;
                let _e1289 = solidAngle_1;
                toward = (_e1288 / vec3(_e1289));
                let _e1292 = d2_;
                let _e1294 = solidAngle_1;
                let _e1297 = lampMore[2u];
                let _e1299 = attenuation;
                attenuation = (_e1299 * ((max(_e1292, 0.0001f) * _e1294) / _e1297));
                let _e1301 = n_20;
                let _e1302 = toward;
                areaUpright = dot(_e1301, _e1302);
                let _e1304 = litThrough;
                if !(_e1304) {
                    let _e1306 = solidAngle_1;
                    let _e1308 = areaUpright;
                    param_354 = _e1308;
                    param_355 = (_e1306 / 3.1415927f);
                    let _e1309 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_354), (&param_355));
                    areaRisen = _e1309;
                    let _e1310 = shadedBase;
                    param_356 = _e1310;
                    let _e1311 = metallic_5;
                    param_357 = _e1311;
                    let _e1312 = roughness_10;
                    param_358 = _e1312;
                    let _e1314 = settings_1[3u];
                    param_359 = _e1314;
                    let _e1315 = n_20;
                    param_360 = _e1315;
                    let _e1316 = v_12;
                    param_361 = _e1316;
                    let _e1317 = delta;
                    param_362 = _e1317;
                    let _e1318 = areaSide_2;
                    param_363 = _e1318.xyz;
                    let _e1320 = areaRise_2;
                    param_364 = _e1320.xyz;
                    let _e1322 = cone;
                    param_365 = _e1322.xyz;
                    let _e1324 = solidAngle_1;
                    param_366 = _e1324;
                    let _e1325 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366));
                    lampHighlight = _e1325;
                    let _e1326 = toward;
                    let _e1327 = n_20;
                    let _e1328 = areaUpright;
                    areaLeaning = (_e1326 - (_e1327 * _e1328));
                    let _e1331 = areaLeaning;
                    areaTilt = length(_e1331);
                    let _e1333 = areaTilt;
                    if (_e1333 > 0.00001f) {
                        let _e1335 = n_20;
                        let _e1336 = areaRisen;
                        let _e1338 = areaLeaning;
                        let _e1339 = areaRisen;
                        let _e1340 = areaRisen;
                        let _e1345 = areaTilt;
                        toward = ((_e1335 * _e1336) + (_e1338 * (sqrt(max(0f, (1f - (_e1339 * _e1340)))) / _e1345)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1350 = isStrand;
            if _e1350 {
                let _e1351 = shadedBase;
                param_367 = _e1351;
                let _e1352 = roughness_10;
                param_368 = _e1352;
                let _e1354 = settings_1[3u];
                param_369 = _e1354;
                let _e1355 = strand;
                param_370 = _e1355;
                let _e1356 = v_12;
                param_371 = _e1356;
                let _e1357 = toward;
                param_372 = _e1357;
                let _e1358 = seen_1;
                param_373 = _e1358;
                let _e1359 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373));
                reflected = _e1359;
            } else {
                let _e1360 = isSoft;
                if _e1360 {
                    let _e1361 = shadedBase;
                    param_374 = _e1361;
                    let _e1362 = roughness_10;
                    param_375 = _e1362;
                    let _e1364 = settings_1[3u];
                    param_376 = _e1364;
                    let _e1365 = scatter_2;
                    param_377 = _e1365;
                    let _e1366 = n_20;
                    param_378 = _e1366;
                    let _e1367 = smoothNormal_1;
                    param_379 = _e1367;
                    let _e1368 = v_12;
                    param_380 = _e1368;
                    let _e1369 = toward;
                    param_381 = _e1369;
                    let _e1370 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381));
                    let _e1371 = seen_1;
                    param_382 = _e1371;
                    let _e1372 = scatter_2;
                    param_383 = _e1372;
                    let _e1373 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_382), (&param_383));
                    let _e1374 = seen_1;
                    reflected = (_e1370 * (_e1373 / vec3(max(_e1374, 0.00001f))));
                } else {
                    let _e1379 = shadedBase;
                    param_384 = _e1379;
                    let _e1380 = metallic_5;
                    param_385 = _e1380;
                    let _e1381 = roughness_10;
                    param_386 = _e1381;
                    let _e1383 = settings_1[3u];
                    param_387 = _e1383;
                    let _e1384 = n_20;
                    param_388 = _e1384;
                    let _e1385 = v_12;
                    param_389 = _e1385;
                    let _e1386 = toward;
                    param_390 = _e1386;
                    let _e1387 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
                    reflected = _e1387;
                }
            }
            let _e1388 = lampHighlight;
            let _e1389 = reflected;
            reflected = (_e1389 + _e1388);
            let _e1391 = translucent;
            if _e1391 {
                let _e1392 = farBase;
                let _e1393 = n_20;
                let _e1394 = toward;
                let _e1400 = reflected;
                reflected = (_e1400 + (_e1392 * (0.96f * max(-(dot(_e1393, _e1394)), 0f))));
            }
            let _e1402 = reflected;
            let _e1403 = intensity_1;
            let _e1406 = attenuation;
            let _e1409 = direct_1;
            direct_1 = (_e1409 + ((_e1402 * _e1403.xyz) * (_e1406 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1411 = k_4;
            k_4 = (_e1411 + 1i);
        }
    }
    let _e1413 = isStrand;
    if _e1413 {
        let _e1414 = roughness_10;
        local_57 = max(_e1414, 0.8f);
    } else {
        let _e1416 = roughness_10;
        local_57 = _e1416;
    }
    let _e1417 = shadedBase;
    param_391 = _e1417;
    let _e1418 = metallic_5;
    param_392 = _e1418;
    let _e1419 = local_57;
    param_393 = _e1419;
    let _e1420 = ao_3;
    param_394 = _e1420;
    let _e1421 = n_20;
    param_395 = _e1421;
    let _e1422 = v_12;
    param_396 = _e1422;
    let _e1423 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397));
    let _e1424 = param_397;
    reflection_2 = _e1424;
    ambient_1 = _e1423;
    let _e1425 = translucent;
    if _e1425 {
        let _e1426 = n_20;
        let _e1428 = farBase;
        param_398 = _e1428;
        param_399 = 0f;
        param_400 = 1f;
        let _e1429 = ao_3;
        param_401 = _e1429;
        param_402 = -(_e1426);
        let _e1430 = v_12;
        param_403 = _e1430;
        let _e1431 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404));
        let _e1432 = param_404;
        mirrored = _e1432;
        behind_1 = _e1431;
        let _e1433 = behind_1;
        let _e1434 = mirrored;
        let _e1436 = ambient_1;
        ambient_1 = (_e1436 + (_e1433 - _e1434));
    }
    let _e1438 = shadedBase;
    param_405 = _e1438;
    let _e1439 = metallic_5;
    param_406 = _e1439;
    let _e1440 = ao_3;
    param_407 = _e1440;
    let _e1441 = n_20;
    param_408 = _e1441;
    let _e1442 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_405), (&param_406), (&param_407), (&param_408));
    flash_1 = _e1442;
    let _e1443 = debugView_u0028_();
    view_1 = _e1443;
    let _e1444 = view_1;
    if (_e1444 != 0i) {
        let _e1446 = direct_1;
        let _e1447 = flash_1;
        let _e1451 = unnamed.sun[3u];
        let _e1453 = ambient_1;
        let _e1454 = reflection_2;
        let _e1458 = unnamed.sun[3u];
        let _e1460 = reflection_2;
        let _e1463 = unnamed.sun[3u];
        let _e1465 = view_1;
        param_409 = _e1465;
        let _e1466 = base_8;
        param_410 = _e1466.xyz;
        let _e1468 = n_20;
        param_411 = _e1468;
        let _e1469 = roughness_10;
        param_412 = _e1469;
        param_413 = ((_e1446 + _e1447) * _e1451);
        param_414 = ((_e1453 - _e1454) * _e1458);
        param_415 = (_e1460 * _e1463);
        let _e1470 = shadow_3;
        param_416 = _e1470;
        let _e1471 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416));
        return _e1471;
    }
    let _e1472 = flash_1;
    let _e1473 = ambient_1;
    ambient_1 = (_e1473 + _e1472);
    let _e1475 = direct_1;
    let _e1476 = ambient_1;
    let _e1478 = emission;
    param_417 = ((_e1475 + _e1476) + _e1478);
    let _e1480 = applyHaze_u0028_vf3_u003b((&param_417));
    let _e1483 = unnamed.sun[3u];
    radiance = (_e1480 * _e1483);
    let _e1486 = surfaceMode[1u];
    if (_e1486 > 0.5f) {
        let _e1488 = radiance;
        let _e1491 = clamp(_e1488, vec3(0f), vec3(65504f));
        let _e1493 = base_8[3u];
        return vec4<f32>(_e1491.x, _e1491.y, _e1491.z, _e1493);
    }
    let _e1498 = radiance;
    param_418 = _e1498;
    let _e1499 = linearToSrgb_u0028_vf3_u003b((&param_418));
    let _e1501 = base_8[3u];
    return vec4<f32>(_e1499.x, _e1499.y, _e1499.z, _e1501);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e353 = (*p_14);
    let _e356 = unnamed.impostorTile[0u];
    let _e360 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e353 * _e356) / vec3((6f * _e360))))) + vec3(512i));
    let _e369 = cell_4[0u];
    let _e373 = cell_4[1u];
    let _e378 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e369) * 2654435761u) ^ (bitcast<u32>(_e373) * 2246822519u)) ^ (bitcast<u32>(_e378) * 3266489917u));
    let _e382 = h_8;
    let _e383 = h_8;
    h_8 = ((_e382 ^ (_e383 >> u32(15i))) * 2146121005u);
    let _e388 = h_8;
    let _e389 = h_8;
    h_8 = ((_e388 ^ (_e389 >> u32(14i))) * 2221713035u);
    let _e394 = h_8;
    let _e395 = h_8;
    return (f32(((_e394 ^ (_e395 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_12: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e354 = (*lod);
    let _e359 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e354)))) / _e359.xy);
    let _e363 = (*cell_5);
    let _e364 = (*at_12);
    let _e365 = inset;
    let _e366 = inset;
    let _e373 = unnamed.impostorShape[1u];
    let _e376 = unnamed.impostorShape[2u];
    let _e379 = unnamed.impostorTile[3u];
    return ((_e363 + clamp(_e364, _e365, (vec2(1f) - _e366))) / vec2<f32>(_e373, (_e376 * (1f + _e379))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum_1: ptr<function, ImpostorPoint>) {
    var d_25: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_3: f32;
    var wide: f32;
    var tall: f32;
    var size_6: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_13: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_10: vec2<f32>;
    var depth_2: f32;
    var param_419: vec2<f32>;
    var param_420: vec2<f32>;
    var param_421: f32;
    var reach_3: f32;
    var place_1: vec2<f32>;
    var param_422: vec2<f32>;
    var param_423: vec2<f32>;
    var param_424: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_425: vec3<f32>;
    var param_426: vec2<f32>;
    var param_427: vec2<f32>;
    var param_428: f32;
    var weight_1: f32;
    var shape_2: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_9839_: bool;
    var phi_9873_: bool;
    var phi_9879_: bool;
    var phi_9897_: bool;
    var phi_9907_: bool;

    let _e389 = (*view_2)[3u];
    if (_e389 <= 0f) {
        return;
    }
    let _e391 = (*view_2);
    d_25 = _e391.xyz;
    let _e394 = d_25[2u];
    let _e396 = d_25[0u];
    right = normalize(vec3<f32>(_e394, 0f, -(_e396)));
    let _e400 = d_25;
    let _e401 = right;
    up_1 = cross(_e400, _e401);
    let _e403 = d_25;
    level_3 = length(_e403.xz);
    let _e408 = unnamed.impostorCenter[3u];
    wide = _e408;
    let _e411 = unnamed.impostorShape[0u];
    tall = _e411;
    let _e412 = wide;
    let _e413 = tall;
    let _e414 = level_3;
    let _e416 = wide;
    let _e418 = d_25[1u];
    size_6 = vec2<f32>(_e412, ((_e413 * _e414) + (_e416 * _e418)));
    let _e422 = wide;
    let _e423 = level_3;
    let _e425 = tall;
    let _e427 = d_25[1u];
    deep = ((_e422 * _e423) + (_e425 * _e427));
    let _e430 = (*toward_1);
    let _e431 = d_25;
    lean = max(dot(_e430, _e431), 0.3f);
    let _e434 = cardPoint_1;
    let _e435 = right;
    let _e437 = cardPoint_1;
    let _e438 = up_1;
    at_13 = vec2<f32>(dot(_e434, _e435), dot(_e437, _e438));
    let _e441 = (*toward_1);
    let _e442 = right;
    let _e444 = (*toward_1);
    let _e445 = up_1;
    along_1 = vec2<f32>(dot(_e441, _e442), dot(_e444, _e445));
    let _e448 = at_13;
    let _e450 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e448) / _e450));
    let _e453 = uv_10;
    param_419 = _e453;
    let _e454 = (*cell_6);
    param_420 = _e454;
    let _e455 = (*lod_1);
    param_421 = _e455;
    let _e456 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_419), (&param_420), (&param_421));
    let _e457 = (*lod_1);
    let _e458 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e456, _e457);
    depth_2 = ((_e458.z * 2f) - 1f);
    let _e462 = depth_2;
    let _e463 = deep;
    let _e465 = cardPoint_1;
    let _e466 = d_25;
    let _e469 = lean;
    reach_3 = (((_e462 * _e463) - dot(_e465, _e466)) / _e469);
    let _e471 = at_13;
    let _e472 = along_1;
    let _e473 = reach_3;
    let _e477 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e471 + (_e472 * _e473))) / _e477));
    let _e480 = uv_10;
    let _e482 = any((_e480 < vec2<f32>(0f, 0f)));
    phi_9839_ = _e482;
    if !(_e482) {
        let _e484 = uv_10;
        phi_9839_ = any((_e484 > vec2<f32>(1f, 1f)));
    }
    let _e488 = phi_9839_;
    if _e488 {
        return;
    }
    let _e489 = uv_10;
    place_1 = _e489;
    let _e490 = uv_10;
    param_422 = _e490;
    let _e491 = (*cell_6);
    param_423 = _e491;
    let _e492 = (*lod_1);
    param_424 = _e492;
    let _e493 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_422), (&param_423), (&param_424));
    uv_10 = _e493;
    let _e494 = uv_10;
    let _e495 = (*lod_1);
    let _e496 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e494, _e495);
    base_9 = _e496;
    order = 0f;
    let _e498 = cardAutumn_1[3u];
    let _e499 = (_e498 < 1f);
    phi_9873_ = _e499;
    if !(_e499) {
        let _e502 = viewColumns_1[3u];
        phi_9873_ = (_e502 > 0f);
    }
    let _e505 = phi_9873_;
    phi_9879_ = _e505;
    if _e505 {
        let _e507 = base_9[3u];
        phi_9879_ = (_e507 > 0f);
    }
    let _e510 = phi_9879_;
    if _e510 {
        let _e511 = cardPoint_1;
        let _e512 = (*toward_1);
        let _e513 = reach_3;
        param_425 = (_e511 + (_e512 * _e513));
        let _e516 = impostorOrder_u0028_vf3_u003b((&param_425));
        order = _e516;
    }
    let _e518 = cardAutumn_1[3u];
    let _e519 = (_e518 < 1f);
    phi_9897_ = _e519;
    if _e519 {
        let _e521 = base_9[3u];
        phi_9897_ = (_e521 > 0f);
    }
    let _e524 = phi_9897_;
    phi_9907_ = _e524;
    if _e524 {
        let _e525 = order;
        let _e529 = cardAutumn_1[3u];
        phi_9907_ = (((_e525 * 0.998f) + 0.001f) >= _e529);
    }
    let _e532 = phi_9907_;
    if _e532 {
        let _e533 = (*cell_6);
        let _e536 = unnamed.impostorShape[2u];
        let _e539 = place_1;
        param_426 = _e539;
        param_427 = (_e533 + vec2<f32>(0f, _e536));
        let _e540 = (*lod_1);
        param_428 = _e540;
        let _e541 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_426), (&param_427), (&param_428));
        uv_10 = _e541;
        let _e542 = uv_10;
        let _e543 = (*lod_1);
        let _e544 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e542, _e543);
        base_9 = _e544;
    }
    let _e546 = (*view_2)[3u];
    let _e548 = base_9[3u];
    weight_1 = (_e546 * _e548);
    let _e550 = weight_1;
    if (_e550 <= 0f) {
        return;
    }
    let _e552 = weight_1;
    let _e554 = (*sum_1).alpha;
    (*sum_1).alpha = (_e554 + _e552);
    let _e557 = weight_1;
    let _e558 = reach_3;
    let _e561 = (*sum_1).reach;
    (*sum_1).reach = (_e561 + (_e557 * _e558));
    let _e564 = uv_10;
    let _e565 = (*lod_1);
    let _e566 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e564, _e565);
    shape_2 = _e566;
    let _e567 = shape_2;
    tilt = ((_e567.xy * 2f) - vec2(1f));
    let _e572 = uv_10;
    let _e573 = (*lod_1);
    let _e576 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e572, max((_e573 - 1f), 0f));
    rough = _e576;
    let _e578 = viewColumns_1[3u];
    let _e580 = viewRows_1[3u];
    if ((_e578 + _e580) > 0f) {
        let _e584 = viewColumns_1[3u];
        let _e586 = order;
        turned = clamp(((_e584 * 1.6f) - (0.6f * (1f - _e586))), 0f, 1f);
        let _e592 = viewRows_1[3u];
        let _e595 = cardAutumn_1;
        let _e597 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e592)), _e595.xyz, vec3(_e597));
        let _e600 = leaf;
        let _e602 = rough[3u];
        let _e605 = base_9;
        let _e607 = (_e605.xyz * mix(vec3<f32>(1f, 1f, 1f), _e600, vec3(_e602)));
        base_9[0u] = _e607.x;
        base_9[1u] = _e607.y;
        base_9[2u] = _e607.z;
    }
    let _e614 = weight_1;
    let _e615 = base_9;
    let _e619 = (*sum_1).color;
    (*sum_1).color = (_e619 + (_e615.xyz * _e614));
    let _e622 = weight_1;
    let _e623 = right;
    let _e625 = tilt[0u];
    let _e627 = up_1;
    let _e629 = tilt[1u];
    let _e632 = d_25;
    let _e633 = tilt;
    let _e634 = tilt;
    let _e643 = (*sum_1).normal;
    (*sum_1).normal = (_e643 + ((((_e623 * _e625) + (_e627 * _e629)) + (_e632 * sqrt(max(0f, (1f - dot(_e633, _e634)))))) * _e622));
    let _e646 = weight_1;
    let _e647 = rough;
    let _e648 = _e647.xyz;
    let _e650 = shape_2[3u];
    let _e657 = (*sum_1).material;
    (*sum_1).material = (_e657 + (vec4<f32>(_e648.x, _e648.y, _e648.z, _e650) * _e646));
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
    var sum_2: ImpostorPoint;
    var param_429: vec4<f32>;
    var param_430: vec2<f32>;
    var param_431: vec3<f32>;
    var param_432: f32;
    var param_433: ImpostorPoint;
    var param_434: vec4<f32>;
    var param_435: vec2<f32>;
    var param_436: vec3<f32>;
    var param_437: f32;
    var param_438: ImpostorPoint;
    var param_439: vec4<f32>;
    var param_440: vec2<f32>;
    var param_441: vec3<f32>;
    var param_442: f32;
    var param_443: ImpostorPoint;
    var share_3: f32;
    var local_58: f32;

    let _e380 = unnamed.impostorTile;
    let _e385 = unnamed.impostorCenter[3u];
    let _e388 = unnamed.impostorShape[0u];
    texels = ((_e380.xy * 0.5f) / vec2<f32>(_e385, _e388));
    let _e391 = cardPoint_1;
    let _e392 = dpdx(_e391);
    dx_1 = _e392;
    let _e393 = cardPoint_1;
    let _e394 = dpdy(_e393);
    dy_1 = _e394;
    let _e395 = dx_1;
    let _e396 = dx_1;
    let _e398 = dy_1;
    let _e399 = dy_1;
    let _e406 = texels[0u];
    let _e408 = texels[1u];
    let _e415 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e395, _e396), dot(_e398, _e399)), 0.000000000001f))) + log2(max(_e406, _e408))) - 0.5f), 0f, _e415);
    let _e417 = cardEye_1;
    let _e419 = cardPoint_1;
    ray_2 = (_e417.xyz - _e419);
    let _e421 = ray_2;
    range_4 = length(_e421);
    let _e423 = ray_2;
    let _e424 = range_4;
    toward_2 = (_e423 / vec3(_e424));
    sum_2 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e428 = viewColumns_1[0u];
    let _e430 = viewRows_1[0u];
    let _e432 = view0_1;
    param_429 = _e432;
    param_430 = vec2<f32>(_e428, _e430);
    let _e433 = toward_2;
    param_431 = _e433;
    let _e434 = lod_2;
    param_432 = _e434;
    let _e435 = sum_2;
    param_433 = _e435;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_429), (&param_430), (&param_431), (&param_432), (&param_433));
    let _e436 = param_433;
    sum_2 = _e436;
    let _e438 = sum_2.alpha;
    let _e440 = view1_1[3u];
    let _e443 = view2_1[3u];
    if (((_e438 + _e440) + _e443) >= 0.49f) {
        let _e447 = viewColumns_1[1u];
        let _e449 = viewRows_1[1u];
        let _e451 = view1_1;
        param_434 = _e451;
        param_435 = vec2<f32>(_e447, _e449);
        let _e452 = toward_2;
        param_436 = _e452;
        let _e453 = lod_2;
        param_437 = _e453;
        let _e454 = sum_2;
        param_438 = _e454;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_434), (&param_435), (&param_436), (&param_437), (&param_438));
        let _e455 = param_438;
        sum_2 = _e455;
    }
    let _e457 = sum_2.alpha;
    let _e459 = view2_1[3u];
    if ((_e457 + _e459) >= 0.49f) {
        let _e463 = viewColumns_1[2u];
        let _e465 = viewRows_1[2u];
        let _e467 = view2_1;
        param_439 = _e467;
        param_440 = vec2<f32>(_e463, _e465);
        let _e468 = toward_2;
        param_441 = _e468;
        let _e469 = lod_2;
        param_442 = _e469;
        let _e470 = sum_2;
        param_443 = _e470;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_439), (&param_440), (&param_441), (&param_442), (&param_443));
        let _e471 = param_443;
        sum_2 = _e471;
    }
    let _e473 = sum_2.alpha;
    share_3 = (1f / max(_e473, 0.001f));
    let _e477 = sum_2.color;
    let _e478 = share_3;
    (*color) = (_e477 * _e478);
    let _e481 = sum_2.normal;
    (*normal_1) = _e481;
    let _e483 = sum_2.material;
    let _e484 = share_3;
    (*material) = (_e483 * _e484);
    let _e486 = cardPoint_1;
    let _e487 = toward_2;
    let _e489 = sum_2.reach;
    let _e490 = share_3;
    (*point) = (_e486 + (_e487 * (_e489 * _e490)));
    let _e495 = sum_2.reach;
    let _e496 = share_3;
    let _e498 = range_4;
    cardLift = min(((_e495 * _e496) / _e498), 0.95f);
    let _e502 = cardEye_1[3u];
    if (_e502 > 8f) {
        let _e505 = gl_FragCoord_1[2u];
        local_58 = _e505;
    } else {
        let _e507 = cardEye_1[3u];
        let _e509 = gl_FragCoord_1[2u];
        let _e511 = cardEye_1[3u];
        let _e513 = cardLift;
        local_58 = clamp((_e507 + ((_e509 - _e511) / (1f - _e513))), 0f, 1f);
    }
    let _e518 = local_58;
    gl_FragDepth = _e518;
    let _e519 = gl_FragDepth;
    gl_FragDepth = min((_e519 * 1.000001f), 1f);
    let _e523 = sum_2.alpha;
    return _e523;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_59: vec3<f32>;
    var param_444: vec3<f32>;
    var param_445: vec3<f32>;
    var param_446: vec4<f32>;
    var param_447: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_448: vec3<f32>;
    var param_449: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e360 = gl_FragCoord_1;
    let _e363 = unnamed.pixelToNdc;
    let _e367 = unnamed.pixelToNdc;
    let _e369 = ((_e360.xy * _e363.xy) + _e367.zw);
    let _e372 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e369.x, _e369.y, 1f, _e372);
    let _e377 = unnamed.drawMaterial;
    surfaceMode = _e377;
    let _e379 = unnamed.drawFactors;
    metalRoughOcclusion = _e379;
    let _e381 = unnamed.drawRegion;
    mapRegion = _e381;
    let _e382 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_444), (&param_445), (&param_446), (&param_447));
    let _e383 = param_444;
    albedo[0u] = _e383.x;
    albedo[1u] = _e383.y;
    albedo[2u] = _e383.z;
    let _e390 = param_445;
    facing_3 = _e390;
    let _e391 = param_446;
    bakedMaterial = _e391;
    let _e392 = param_447;
    local_59 = _e392;
    if (_e382 < 0.49f) {
        discard;
    }
    let _e394 = albedo;
    let _e396 = instanceTint_1;
    let _e397 = (_e394.xyz * _e396);
    albedo = vec4<f32>(_e397.x, _e397.y, _e397.z, 1f);
    let _e402 = turn0_1;
    let _e403 = _e402.xyz;
    let _e404 = turn1_1;
    let _e405 = _e404.xyz;
    let _e406 = turn2_1;
    let _e407 = _e406.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e403.x, _e403.y, _e403.z), vec3<f32>(_e405.x, _e405.y, _e405.z), vec3<f32>(_e407.x, _e407.y, _e407.z));
    let _e422 = turn0_1[3u];
    let _e424 = turn1_1[3u];
    let _e426 = turn2_1[3u];
    let _e428 = turn;
    let _e430 = unnamed.impostorCenter;
    let _e432 = local_59;
    let _e436 = swayed_1;
    world = ((vec3<f32>(_e422, _e424, _e426) + (_e428 * (_e430.xyz + _e432))) + _e436);
    let _e439 = turn[0];
    let _e441 = turn[0];
    let _e444 = turn[1];
    let _e446 = turn[1];
    let _e449 = turn[2];
    let _e451 = turn[2];
    lengths = vec3<f32>(dot(_e439, _e441), dot(_e444, _e446), dot(_e449, _e451));
    let _e454 = turn;
    let _e455 = facing_3;
    let _e456 = lengths;
    param_448 = (_e454 * (_e455 / max(_e456, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_449 = vec3<f32>(0f, 1f, 0f);
    let _e460 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_448), (&param_449));
    surfaceNormal = _e460;
    let _e461 = physicalColor_u0028_();
    pixel = _e461;
    let _e462 = debugView_u0028_();
    if (_e462 == 0i) {
        let _e464 = softEdge_u0028_();
        let _e466 = pixel[3u];
        pixel[3u] = (_e466 * _e464);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_15: ptr<function, vec3<f32>>, n_21: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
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
    var local_60: vec3<f32>;
    var clearance: f32;
    var start_3: vec4<f32>;
    var k_5: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_11: vec2<f32>;
    var center_2: vec2<f32>;
    var d_26: f32;
    var offset_14: vec2<f32>;
    var expected: f32;
    var hit_3: vec4<f32>;
    var q_16: vec3<f32>;
    var gap_5: f32;
    var phi_1728_: bool;
    var phi_1736_: bool;
    var phi_1782_: bool;
    var phi_1914_: bool;
    var phi_1921_: bool;

    let _e383 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e383;
    let _e384 = reach_4;
    let _e386 = (NO_CONTACT_SHADOWS || (_e384 <= 0f));
    phi_1728_ = _e386;
    if !(_e386) {
        let _e390 = unnamed.drawLayers[1u];
        phi_1728_ = (_e390 > 0.5f);
    }
    let _e393 = phi_1728_;
    phi_1736_ = _e393;
    if !(_e393) {
        let _e395 = (*n_21);
        let _e396 = (*l_8);
        phi_1736_ = (dot(_e395, _e396) <= 0f);
    }
    let _e400 = phi_1736_;
    if _e400 {
        return 1f;
    }
    let _e401 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e401));
    let _e405 = unnamed_1.cameraViewProjection;
    let _e406 = (*p_15);
    origin_3 = (_e405 * vec4<f32>(_e406.x, _e406.y, _e406.z, 1f));
    let _e413 = unnamed_1.cameraViewProjection;
    let _e414 = (*l_8);
    let _e415 = reach_4;
    let _e416 = (_e414 * _e415);
    delta_1 = (_e413 * vec4<f32>(_e416.x, _e416.y, _e416.z, 0f));
    let _e422 = origin_3;
    let _e423 = delta_1;
    end = (_e422 + _e423);
    let _e426 = origin_3[3u];
    let _e427 = (_e426 <= 0f);
    phi_1782_ = _e427;
    if !(_e427) {
        let _e430 = end[3u];
        phi_1782_ = (_e430 <= 0f);
    }
    let _e433 = phi_1782_;
    if _e433 {
        return 1f;
    }
    let _e434 = origin_3;
    let _e437 = origin_3[3u];
    screen = (_e434.xy / vec2(_e437));
    let _e440 = end;
    let _e443 = end[3u];
    let _e446 = screen;
    let _e448 = size_7;
    pixels = length((((_e440.xy / vec2(_e443)) - _e446) * (_e448 * 0.5f)));
    let _e452 = pixels;
    if (_e452 <= 1f) {
        return 1f;
    }
    let _e454 = pixels;
    weight_2 = smoothstep(1f, 4f, _e454);
    let _e456 = (*dpdx_5);
    let _e457 = (*dpdy_5);
    plane_12 = cross(_e456, _e457);
    let _e459 = plane_12;
    let _e460 = plane_12;
    area_2 = dot(_e459, _e460);
    let _e462 = area_2;
    if (_e462 > 0.00000000000000000001f) {
        let _e464 = plane_12;
        let _e465 = area_2;
        local_60 = (_e464 * inverseSqrt(_e465));
    } else {
        let _e468 = (*n_21);
        local_60 = _e468;
    }
    let _e469 = local_60;
    plane_12 = _e469;
    let _e470 = plane_12;
    let _e471 = (*l_8);
    if (dot(_e470, _e471) < 0f) {
        let _e474 = plane_12;
        plane_12 = -(_e474);
    }
    let _e476 = reach_4;
    let _e478 = (*dpdx_5);
    let _e480 = (*dpdy_5);
    clearance = max((0.01f * _e476), (0.1f * min(length(_e478), length(_e480))));
    let _e485 = origin_3;
    let _e487 = unnamed_1.cameraViewProjection;
    let _e488 = plane_12;
    let _e489 = reach_4;
    let _e491 = (_e488 * (0.02f * _e489));
    start_3 = (_e485 + (_e487 * vec4<f32>(_e491.x, _e491.y, _e491.z, 0f)));
    k_5 = 1i;
    loop {
        let _e498 = k_5;
        if (_e498 <= 8i) {
            let _e500 = k_5;
            t_3 = (f32(_e500) / 8f);
            let _e503 = start_3;
            let _e504 = delta_1;
            let _e505 = t_3;
            clip_4 = (_e503 + (_e504 * _e505));
            let _e509 = clip_4[3u];
            if (_e509 <= 0f) {
                break;
            }
            let _e511 = clip_4;
            let _e514 = clip_4[3u];
            ndc_6 = (_e511.xyz / vec3(_e514));
            let _e517 = ndc_6;
            let _e521 = any((abs(_e517.xy) > vec2<f32>(1f, 1f)));
            phi_1914_ = _e521;
            if !(_e521) {
                let _e524 = ndc_6[2u];
                phi_1914_ = (_e524 < 0f);
            }
            let _e527 = phi_1914_;
            phi_1921_ = _e527;
            if !(_e527) {
                let _e530 = ndc_6[2u];
                phi_1921_ = (_e530 > 1f);
            }
            let _e533 = phi_1921_;
            if _e533 {
                break;
            }
            let _e534 = ndc_6;
            let _e539 = size_7;
            let _e541 = size_7;
            let _e548 = size_7;
            uv_11 = ((floor(clamp((((_e534.xy * 0.5f) + vec2(0.5f)) * _e539), vec2<f32>(0f, 0f), (_e541 - vec2(1f)))) + vec2(0.5f)) / _e548);
            let _e550 = uv_11;
            center_2 = ((_e550 * 2f) - vec2(1f));
            let _e555 = uv_11[1u];
            uv_11[1u] = (1f - _e555);
            let _e558 = uv_11;
            let _e559 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e558, 0f);
            d_26 = _e559.x;
            let _e561 = d_26;
            let _e563 = ndc_6[2u];
            if (_e561 <= _e563) {
                continue;
            }
            let _e565 = uv_11;
            let _e566 = size_7;
            let _e568 = gl_FragCoord_1;
            offset_14 = ((_e565 * _e566) - _e568.xy);
            let _e572 = gl_FragCoord_1[2u];
            let _e573 = (*depthSlope_2);
            let _e574 = offset_14;
            expected = (_e572 + dot(_e573, _e574));
            let _e577 = d_26;
            let _e578 = expected;
            let _e582 = gl_FragCoord_1[2u];
            let _e586 = offset_14[0u];
            let _e590 = offset_14[1u];
            if (abs((_e577 - _e578)) <= ((0.0000001f + (0.000002f * _e582)) * ((1f + abs(_e586)) + abs(_e590)))) {
                continue;
            }
            let _e596 = unnamed_1.cameraInverse;
            let _e597 = center_2;
            let _e598 = d_26;
            hit_3 = (_e596 * vec4<f32>(_e597.x, _e597.y, _e598, 1f));
            let _e604 = hit_3[3u];
            let _e605 = hit_3;
            let _e608 = (_e605.xyz / vec3(_e604));
            hit_3[0u] = _e608.x;
            hit_3[1u] = _e608.y;
            hit_3[2u] = _e608.z;
            let _e615 = hit_3;
            let _e617 = (*p_15);
            let _e619 = plane_12;
            let _e621 = clearance;
            if (dot((_e615.xyz - _e617), _e619) <= _e621) {
                continue;
            }
            let _e623 = (*p_15);
            let _e624 = plane_12;
            let _e626 = (*l_8);
            let _e627 = t_3;
            let _e630 = reach_4;
            q_16 = (_e623 + (((_e624 * 0.02f) + (_e626 * _e627)) * _e630));
            let _e634 = unnamed.camera;
            let _e636 = q_16;
            let _e639 = unnamed.camera;
            let _e641 = hit_3;
            gap_5 = (distance(_e634.xyz, _e636) - distance(_e639.xyz, _e641.xyz));
            let _e645 = gap_5;
            let _e646 = reach_4;
            let _e649 = gap_5;
            let _e650 = reach_4;
            if ((_e645 > (0.01f * _e646)) && (_e649 < _e650)) {
                let _e653 = k_5;
                let _e657 = weight_2;
                return mix(1f, (f32((_e653 - 1i)) / 8f), _e657);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e659 = k_5;
            k_5 = (_e659 + 1i);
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
