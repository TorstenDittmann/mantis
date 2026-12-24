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
var<private> surfaceNormal: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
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

    let _e347 = screenPosition[3u];
    reach = _e347;
    let _e348 = reach;
    if (_e348 <= 0f) {
        return 1f;
    }
    let _e350 = screenPosition;
    let _e353 = screenPosition[2u];
    ndc = (_e350.xy / vec2(_e353));
    let _e356 = ndc;
    uv = ((_e356 * 0.5f) + vec2(0.5f));
    let _e361 = uv[1u];
    uv[1u] = (1f - _e361);
    let _e364 = uv;
    let _e365 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e364, 0f);
    d = _e365.x;
    let _e367 = d;
    if (_e367 >= 0.9999998f) {
        return 1f;
    }
    let _e370 = unnamed_1.cameraInverse;
    let _e371 = ndc;
    let _e372 = d;
    hit = (_e370 * vec4<f32>(_e371.x, _e371.y, _e372, 1f));
    let _e378 = hit[3u];
    let _e379 = hit;
    let _e382 = (_e379.xyz / vec3(_e378));
    hit[0u] = _e382.x;
    hit[1u] = _e382.y;
    hit[2u] = _e382.z;
    let _e389 = hit;
    let _e391 = world;
    behind = (_e389.xyz - _e391);
    let _e393 = behind;
    let _e394 = world;
    let _e396 = unnamed.camera;
    if (dot(_e393, (_e394 - _e396.xyz)) > 0f) {
        let _e401 = behind;
        local = length(_e401);
    } else {
        local = 0f;
    }
    let _e403 = local;
    gap = _e403;
    let _e404 = reach;
    let _e405 = gap;
    return smoothstep(0f, _e404, _e405);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e339 = surfaceMode[3u];
    return i32(_e339);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e339 = (*c);
    (*c) = clamp(_e339, vec3(0f), vec3(1f));
    let _e343 = (*c);
    let _e348 = (*c);
    let _e350 = (*c);
    return select(((pow(_e343, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e348 * 12.92f), (_e350 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e339 = (*c_1);
    let _e345 = (*c_1);
    let _e348 = (*c_1);
    return select(pow(((_e339 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e345 / vec3(12.92f)), (_e348 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e341 = unnamed_1.hazeColors[1i];
    let _e343 = (*light);
    let _e346 = (*light);
    return (_e341.xyz * ((0.42f * pow(_e343, 38f)) + (0.29f * pow(_e346, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e342 = unnamed.sun;
    let _e345 = unnamed.sun;
    if (dot(_e342.xyz, _e345.xyz) > 0.00000000000000000001f) {
        let _e349 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e349, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e353 = local_1;
    away = _e353;
    let _e355 = unnamed.fog;
    let _e359 = unnamed_1.hazeColors[0i];
    let _e361 = away;
    return mix(_e355.xyz, _e359.xyz, vec3(_e361));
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

    let _e349 = unnamed.fog[3u];
    if (_e349 <= 0f) {
        let _e351 = (*c_2);
        return _e351;
    }
    let _e352 = world;
    let _e354 = unnamed.camera;
    path = (_e352 - _e354.xyz);
    let _e357 = path;
    dist = length(_e357);
    let _e359 = path;
    let _e360 = dist;
    let _e365 = unnamed.sun;
    light_2 = max(0f, dot((_e359 / vec3(max(_e360, 0.001f))), _e365.xyz));
    let _e371 = unnamed.fog[3u];
    let _e373 = dist;
    let _e378 = world[1u];
    air = (1f - exp(((-(_e371) * max(0f, (_e373 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e378 * 0.05f)), 0f, 1f))))));
    let _e387 = light_2;
    param = _e387;
    let _e388 = hazeColor_u0028_f1_u003b((&param));
    let _e389 = light_2;
    param_1 = _e389;
    let _e390 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e388 + _e390);
    let _e392 = (*c_2);
    let _e393 = airColor;
    param_2 = _e393;
    let _e394 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e395 = air;
    return mix(_e392, _e394, vec3(_e395));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e342 = unnamed_1.bakedLight[0i];
    let _e345 = (*x);
    let _e346 = (*y);
    let _e349 = textureLoad(environmentMapTexture, (vec2<i32>(_e342.xy) + vec2<i32>(_e345, _e346)), 0i);
    return _e349;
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
    var phi_4188_: bool;
    var phi_4195_: bool;

    let _e361 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e361.xyz);
    phi_4188_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e368 = unnamed_1.bakedLight[0i][2u];
        phi_4188_ = (_e368 < 0.5f);
    }
    let _e371 = phi_4188_;
    phi_4195_ = _e371;
    if !(_e371) {
        let _e374 = count[0u];
        phi_4195_ = (_e374 < 1i);
    }
    let _e377 = phi_4195_;
    if _e377 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e378 = world;
    let _e381 = unnamed_1.bakedLight[1i];
    let _e386 = unnamed_1.bakedLight[2i];
    cell = ((_e378 - _e381.xyz) / _e386.xyz);
    let _e389 = count;
    last = vec3<f32>((_e389 - vec3(1i)));
    let _e393 = cell;
    let _e395 = cell;
    let _e396 = last;
    beyond = max(-(_e393), (_e395 - _e396));
    let _e400 = beyond[0u];
    let _e402 = beyond[1u];
    let _e404 = beyond[2u];
    if (max(_e400, max(_e402, _e404)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e408 = cell;
    let _e412 = last;
    at = vec3<i32>(clamp(floor((_e408 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e412));
    let _e418 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e418) / 8i);
    let _e422 = at[2u];
    let _e424 = count[1u];
    let _e427 = at[1u];
    let _e430 = count[0u];
    let _e433 = at[0u];
    index = ((((_e422 * _e424) + _e427) * _e430) + _e433);
    let _e435 = index;
    let _e436 = columns;
    x_1 = ((_e435 - (i32(floor((f32(_e435) / f32(_e436)))) * _e436)) * 8i);
    let _e448 = unnamed_1.bakedLight[1i][3u];
    let _e450 = index;
    let _e451 = columns;
    y_1 = (i32(_e448) + ((_e450 / _e451) * 9i));
    let _e455 = x_1;
    param_3 = (_e455 + 3i);
    let _e457 = y_1;
    param_4 = _e457;
    let _e458 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e458.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e461 = (*n);
    across = vec4<f32>(1f, _e461.x, _e461.y, _e461.z);
    let _e466 = x_1;
    param_5 = _e466;
    let _e467 = y_1;
    param_6 = _e467;
    let _e468 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e469 = across;
    let _e471 = x_1;
    param_7 = (_e471 + 1i);
    let _e473 = y_1;
    param_8 = _e473;
    let _e474 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e475 = across;
    let _e477 = x_1;
    param_9 = (_e477 + 2i);
    let _e479 = y_1;
    param_10 = _e479;
    let _e480 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e481 = across;
    light_3 = vec3<f32>(dot(_e468, _e469), dot(_e474, _e475), dot(_e480, _e481));
    let _e484 = light_3;
    let _e488 = unnamed_1.skyLight[1i];
    let _e493 = unnamed.sun[3u];
    param_11 = ((max(_e484, vec3<f32>(0f, 0f, 0f)) * _e488.xyz) * _e493);
    let _e495 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e495;
}

fn debugDraw_u0028_() -> i32 {
    let _e339 = surfaceMode[2u];
    return i32(_e339);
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
    let _e353 = (*view);
    if (_e353 == 1i) {
        let _e355 = (*base);
        param_12 = _e355;
        let _e356 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e356;
    } else {
        let _e357 = (*view);
        if (_e357 == 2i) {
            let _e359 = (*n_1);
            c_3 = clamp(((_e359 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e366 = (*view);
            if (_e366 == 3i) {
                let _e368 = (*roughness);
                c_3 = vec3(_e368);
            } else {
                let _e370 = (*view);
                if (_e370 == 4i) {
                    let _e372 = world;
                    let _e374 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e372, _e374.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e383 = (*view);
                    if (_e383 == 5i) {
                        let _e385 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e385 + 1i)) * 10368889u) & 16777215u);
                        let _e390 = id;
                        let _e394 = id;
                        let _e399 = id;
                        c_3 = (vec3<f32>(f32((_e390 >> u32(16i))), f32(((_e394 >> u32(8i)) & 255u)), f32((_e399 & 255u))) / vec3(255f));
                    } else {
                        let _e405 = (*view);
                        if (_e405 == 6i) {
                            let _e407 = (*direct);
                            param_13 = _e407;
                            let _e408 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e408;
                        } else {
                            let _e409 = (*view);
                            if (_e409 == 7i) {
                                let _e411 = (*indirect);
                                param_14 = _e411;
                                let _e412 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e412;
                            } else {
                                let _e413 = (*view);
                                if (_e413 == 8i) {
                                    let _e415 = (*reflection);
                                    param_15 = _e415;
                                    let _e416 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e416;
                                } else {
                                    let _e417 = (*view);
                                    if (_e417 == 9i) {
                                        let _e419 = (*shadow);
                                        c_3 = vec3(_e419);
                                    } else {
                                        let _e421 = (*view);
                                        if (_e421 == 12i) {
                                            let _e423 = (*n_1);
                                            param_16 = _e423;
                                            let _e424 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e424;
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
    let _e425 = c_3;
    return vec4<f32>(_e425.x, _e425.y, _e425.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e344 = unnamed_1.rainMap[2i][1u];
    side = i32(_e344);
    let _e346 = side;
    let _e348 = (*at_1);
    (*at_1) = (_e348 & vec2((_e346 - 1i)));
    let _e351 = (*layer);
    let _e352 = side;
    let _e358 = (*at_1)[0u];
    let _e363 = (*at_1)[1u];
    let _e365 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e351 * (_e352 >> u32(2i)))) + (_e358 >> u32(2i))), _e363), 0i);
    let _e367 = (*at_1)[0u];
    let _e368 = (_e367 & 3i);
    return select(select(select(_e365[0i], _e365[1i], (1i == _e368)), _e365[2i], (2i == _e368)), _e365[3i], (3i == _e368));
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
    var phi_2699_: bool;

    let _e359 = (*layer_1);
    if (_e359 == 0i) {
        let _e364 = unnamed_1.rainMap[2i][2u];
        local_2 = _e364;
    } else {
        let _e368 = unnamed_1.rainMap[2i][3u];
        local_2 = _e368;
    }
    let _e369 = local_2;
    if (_e369 < 0.5f) {
        return 0f;
    }
    let _e371 = (*layer_1);
    let _e374 = unnamed_1.rainMap[_e371];
    window = _e374;
    let _e375 = (*p);
    let _e377 = window;
    let _e380 = (*p)[1u];
    let _e386 = unnamed_1.rainMap[2i][0u];
    let _e389 = (*n_2);
    at_2 = ((((_e375.xz + (_e377.zw * _e380)) / vec2(_e386)) + (_e389.xz * 1.5f)) - vec2(0.5f));
    let _e396 = (*p)[1u];
    let _e400 = unnamed_1.rainMap[2i][0u];
    let _e403 = (*n_2)[1u];
    height = (_e396 + ((1.5f * _e400) * _e403));
    let _e406 = at_2;
    first = floor(_e406);
    let _e408 = first;
    let _e409 = window;
    inside = (_e408 - _e409.xy);
    let _e412 = inside;
    let _e414 = any((_e412 < vec2<f32>(0f, 0f)));
    phi_2699_ = _e414;
    if !(_e414) {
        let _e416 = inside;
        let _e420 = unnamed_1.rainMap[2i][1u];
        phi_2699_ = any((_e416 >= vec2((_e420 - 1f))));
    }
    let _e426 = phi_2699_;
    if _e426 {
        return 0f;
    }
    let _e427 = first;
    texel = vec2<i32>(_e427);
    let _e429 = at_2;
    let _e430 = first;
    f = (_e429 - _e430);
    let _e432 = texel;
    param_17 = _e432;
    let _e433 = (*layer_1);
    param_18 = _e433;
    let _e434 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e435 = texel;
    param_19 = (_e435 + vec2<i32>(1i, 0i));
    let _e437 = (*layer_1);
    param_20 = _e437;
    let _e438 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e439 = texel;
    param_21 = (_e439 + vec2<i32>(0i, 1i));
    let _e441 = (*layer_1);
    param_22 = _e441;
    let _e442 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e443 = texel;
    param_23 = (_e443 + vec2<i32>(1i, 1i));
    let _e445 = (*layer_1);
    param_24 = _e445;
    let _e446 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e434, _e438, _e442, _e446);
    let _e448 = above;
    let _e449 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e448 > vec4(_e449)));
    let _e454 = covered[0u];
    let _e456 = covered[1u];
    let _e458 = f[0u];
    let _e461 = covered[2u];
    let _e463 = covered[3u];
    let _e465 = f[0u];
    let _e468 = f[1u];
    return mix(mix(_e454, _e456, _e458), mix(_e461, _e463, _e465), _e468);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e342 = (*v);
    let _e343 = (*v);
    length2_ = dot(_e342, _e343);
    let _e345 = length2_;
    if (_e345 > 0.00000000000000000001f) {
        let _e347 = (*v);
        let _e348 = length2_;
        local_3 = (_e347 * inverseSqrt(_e348));
    } else {
        let _e351 = (*fallback);
        local_3 = _e351;
    }
    let _e352 = local_3;
    return _e352;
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

    let _e352 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e352);
    let _e356 = unnamed_1.weatherData[2i];
    let _e361 = unnamed_1.weatherData[3i][3u];
    slant = (_e356.xy / vec2(max(_e361, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e365 = i;
        if (_e365 < 8i) {
            let _e367 = i;
            let _e368 = count_1;
            if (_e367 >= _e368) {
                break;
            }
            let _e370 = i;
            let _e375 = unnamed_1.weatherData[(4i + (2i * _e370))];
            lo = _e375.xyz;
            let _e377 = i;
            let _e382 = unnamed_1.weatherData[(5i + (2i * _e377))];
            hi = _e382.xyz;
            let _e385 = lo[1u];
            let _e387 = (*p_1)[1u];
            h = (_e385 - _e387);
            let _e389 = h;
            if (_e389 < 0f) {
                continue;
            }
            let _e391 = (*p_1);
            let _e393 = slant;
            let _e394 = h;
            q = (_e391.xz - (_e393 * _e394));
            let _e398 = q[0u];
            let _e400 = lo[0u];
            let _e403 = hi[0u];
            let _e405 = q[0u];
            let _e409 = q[1u];
            let _e411 = lo[2u];
            let _e414 = hi[2u];
            let _e416 = q[1u];
            inside_1 = min(min((_e398 - _e400), (_e403 - _e405)), min((_e409 - _e411), (_e414 - _e416)));
            let _e420 = h;
            edge = (0.08f + (0.03f * _e420));
            let _e423 = cover;
            let _e424 = edge;
            let _e426 = edge;
            let _e427 = inside_1;
            cover = max(_e423, smoothstep(-(_e424), _e426, _e427));
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = i;
            i = (_e430 + 1i);
        }
    }
    let _e432 = cover;
    return _e432;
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

    let _e354 = unnamed_1.weatherData[1i][2u];
    flash = _e354;
    let _e355 = flash;
    if (NO_WEATHER || (_e355 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e358 = world;
    param_25 = _e358;
    let _e359 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e360 = surfaceNormal;
    param_26 = _e360;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e361 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e362 = world;
    param_28 = _e362;
    param_29 = _e361;
    param_30 = 0i;
    let _e363 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e359, _e363);
    let _e365 = cover_1;
    open = (1f - (0.75f * _e365));
    let _e368 = flash;
    let _e369 = open;
    let _e373 = unnamed_1.weatherData[3i];
    let _e376 = (*base_1);
    let _e378 = (*metallic);
    let _e381 = (*ao);
    let _e384 = (*n_3)[1u];
    return (((((_e373.xyz * (_e368 * _e369)) * _e376) * (1f - _e378)) * _e381) * (0.35f + (0.65f * max(_e384, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e340 = (*uv_1);
    let _e341 = (*pitch);
    let _e346 = (*pitch);
    return ((vec2(1f) + (_e340 * (_e341 - 2f))) / vec2(_e346));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3233_: bool;

    let _e340 = (*ray);
    a = abs(_e340);
    let _e343 = a[0u];
    let _e345 = a[1u];
    let _e346 = (_e343 >= _e345);
    phi_3233_ = _e346;
    if _e346 {
        let _e348 = a[0u];
        let _e350 = a[2u];
        phi_3233_ = (_e348 >= _e350);
    }
    let _e353 = phi_3233_;
    if _e353 {
        let _e355 = (*ray)[0u];
        return select(1i, 0i, (_e355 >= 0f));
    }
    let _e359 = a[1u];
    let _e361 = a[2u];
    if (_e359 >= _e361) {
        let _e364 = (*ray)[1u];
        return select(3i, 2i, (_e364 >= 0f));
    }
    let _e368 = (*ray)[2u];
    return select(5i, 4i, (_e368 >= 0f));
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

    let _e348 = (*d_1);
    param_31 = _e348;
    let _e349 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e349;
    let _e350 = face;
    if (_e350 < 2i) {
        let _e352 = face;
        if (_e352 == 0i) {
            let _e355 = (*d_1)[2u];
            local_4 = -(_e355);
        } else {
            let _e358 = (*d_1)[2u];
            local_4 = _e358;
        }
        let _e359 = local_4;
        let _e361 = (*d_1)[1u];
        let _e365 = (*d_1)[0u];
        st = (vec2<f32>(_e359, -(_e361)) / vec2(abs(_e365)));
    } else {
        let _e369 = face;
        if (_e369 < 4i) {
            let _e372 = (*d_1)[0u];
            let _e373 = face;
            if (_e373 == 2i) {
                let _e376 = (*d_1)[2u];
                local_5 = _e376;
            } else {
                let _e378 = (*d_1)[2u];
                local_5 = -(_e378);
            }
            let _e380 = local_5;
            let _e383 = (*d_1)[1u];
            st = (vec2<f32>(_e372, _e380) / vec2(abs(_e383)));
        } else {
            let _e387 = face;
            if (_e387 == 4i) {
                let _e390 = (*d_1)[0u];
                local_6 = _e390;
            } else {
                let _e392 = (*d_1)[0u];
                local_6 = -(_e392);
            }
            let _e394 = local_6;
            let _e396 = (*d_1)[1u];
            let _e400 = (*d_1)[2u];
            st = (vec2<f32>(_e394, -(_e396)) / vec2(abs(_e400)));
        }
    }
    let _e404 = face;
    let _e407 = st;
    param_32 = ((_e407 * 0.5f) + vec2(0.5f));
    let _e411 = (*pitch_1);
    param_33 = _e411;
    let _e412 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e404), 0f) + _e412);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e347 = unnamed_1.localLights[0i][2u];
    c_4 = _e347;
    let _e351 = unnamed_1.localLights[0i][3u];
    s = _e351;
    let _e352 = c_4;
    let _e354 = (*direction)[0u];
    let _e356 = s;
    let _e358 = (*direction)[2u];
    let _e362 = (*direction)[1u];
    let _e363 = s;
    let _e365 = (*direction)[0u];
    let _e367 = c_4;
    let _e369 = (*direction)[2u];
    param_34 = vec3<f32>(((_e352 * _e354) - (_e356 * _e358)), _e362, ((_e363 * _e365) + (_e367 * _e369)));
    let _e373 = (*pitch_2);
    param_35 = _e373;
    let _e374 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e374;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e341 = (*face_1);
    let _e342 = (*layer_2);
    let _e347 = (*grid);
    let _e349 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e341 + vec2<f32>(0f, (6f + (8f * _e342)))) / _e347), 0f);
    return _e349.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e345 = (*roughness_1);
    row = (_e345 * 5f);
    let _e347 = (*face_2);
    let _e348 = row;
    let _e350 = (*layer_3);
    lo_1 = (_e347 + vec2<f32>(0f, (floor(_e348) + (8f * _e350))));
    let _e355 = (*face_2);
    let _e356 = row;
    let _e358 = (*layer_3);
    hi_1 = (_e355 + vec2<f32>(0f, (ceil(_e356) + (8f * _e358))));
    let _e363 = lo_1;
    let _e364 = (*grid_1);
    let _e366 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e363 / _e364), 0f);
    let _e368 = hi_1;
    let _e369 = (*grid_1);
    let _e371 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e368 / _e369), 0f);
    let _e373 = row;
    return mix(_e366.xyz, _e371.xyz, vec3(fract(_e373)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e348 = (*i_1);
    let _e353 = unnamed_1.reflectionData[(4i + (2i * _e348))];
    center = _e353.xyz;
    let _e355 = (*i_1);
    let _e360 = unnamed_1.reflectionData[(5i + (2i * _e355))];
    extents = _e360.xyz;
    let _e362 = center;
    let _e363 = extents;
    let _e365 = (*p_2);
    low = ((_e362 - _e363) - _e365);
    let _e367 = center;
    let _e368 = extents;
    let _e370 = (*p_2);
    high = ((_e367 + _e368) - _e370);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e372 = axis;
        if (_e372 < 3i) {
            let _e374 = axis;
            let _e376 = (*r)[_e374];
            if (abs(_e376) >= 0.000001f) {
                let _e379 = t;
                let _e380 = axis;
                let _e382 = low[_e380];
                let _e383 = axis;
                let _e385 = (*r)[_e383];
                let _e387 = axis;
                let _e389 = high[_e387];
                let _e390 = axis;
                let _e392 = (*r)[_e390];
                t = min(_e379, max((_e382 / _e385), (_e389 / _e392)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e396 = axis;
            axis = (_e396 + 1i);
        }
    }
    let _e398 = t;
    if (_e398 < 100000000000000000000000000000f) {
        let _e400 = (*p_2);
        let _e401 = (*r);
        let _e402 = t;
        let _e406 = center;
        local_7 = ((_e400 + (_e401 * max(_e402, 0f))) - _e406);
    } else {
        let _e408 = (*r);
        local_7 = _e408;
    }
    let _e409 = local_7;
    return _e409;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e345 = (*i_2);
    let _e350 = unnamed_1.reflectionData[(4i + (2i * _e345))];
    shape = _e350;
    let _e351 = (*i_2);
    let _e356 = unnamed_1.reflectionData[(5i + (2i * _e351))];
    size = _e356;
    let _e357 = size;
    let _e359 = (*p_3);
    let _e360 = shape;
    inside_2 = (_e357.xyz - abs((_e359 - _e360.xyz)));
    let _e366 = inside_2[0u];
    let _e368 = inside_2[1u];
    let _e370 = inside_2[2u];
    margin = min(_e366, min(_e368, _e370));
    let _e373 = margin;
    if (_e373 <= 0f) {
        return 0f;
    }
    let _e376 = shape[3u];
    if (_e376 > 0f) {
        let _e378 = margin;
        let _e380 = shape[3u];
        local_8 = min((_e378 / _e380), 1f);
    } else {
        local_8 = 1f;
    }
    let _e383 = local_8;
    return _e383;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e341 = (*d_2);
    a_1 = abs(_e341);
    let _e343 = (*d_2);
    let _e346 = a_1[0u];
    let _e348 = a_1[1u];
    let _e351 = a_1[2u];
    p_4 = (_e343.xy / vec2(((_e346 + _e348) + _e351)));
    let _e356 = (*d_2)[2u];
    if (_e356 < 0f) {
        let _e358 = p_4;
        let _e364 = p_4[0u];
        let _e368 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e358.yx)) * vec2<f32>(select(-1f, 1f, (_e364 >= 0f)), select(-1f, 1f, (_e368 >= 0f))));
    }
    let _e373 = p_4;
    return ((_e373 * 0.5f) + vec2(0.5f));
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

    let _e386 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e386.xyz);
    let _e390 = count_2[0u];
    if (_e390 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e394 = unnamed_1.bakedLight[2i];
    spacing = _e394.xyz;
    let _e396 = count_2;
    last_1 = vec3<f32>((_e396 - vec3(1i)));
    let _e400 = world;
    let _e403 = unnamed_1.bakedLight[1i];
    let _e406 = spacing;
    cell_1 = ((_e400 - _e403.xyz) / _e406);
    let _e408 = cell_1;
    let _e410 = cell_1;
    let _e411 = last_1;
    beyond_1 = max(max(-(_e408), (_e410 - _e411)), vec3<f32>(0f, 0f, 0f));
    let _e416 = beyond_1[0u];
    let _e418 = beyond_1[1u];
    let _e420 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e416, max(_e418, _e420)))), 1f);
    let _e426 = inside_3;
    if (_e426 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e429 = spacing[0u];
    let _e431 = spacing[1u];
    let _e433 = spacing[2u];
    nearest = min(_e429, min(_e431, _e433));
    let _e436 = world;
    let _e437 = (*n_4);
    let _e439 = (*v_1);
    let _e443 = nearest;
    from_ = (_e436 + ((((_e437 * 0.6f) + (_e439 * 0.4f)) * 0.25f) * _e443));
    let _e446 = cell_1;
    let _e448 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e446), vec3<f32>(0f, 0f, 0f), _e448));
    let _e451 = cell_1;
    let _e452 = low_1;
    part = clamp((_e451 - vec3<f32>(_e452)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e459 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e459) / 8i);
    let _e462 = (*n_4);
    across_1 = vec4<f32>(1f, _e462.x, _e462.y, _e462.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e467 = i_3;
        if (_e467 < 8i) {
            let _e469 = i_3;
            let _e471 = i_3;
            let _e475 = i_3;
            corner = vec3<i32>((_e469 & 1i), ((_e471 >> u32(1i)) & 1i), (_e475 >> u32(2i)));
            let _e479 = part;
            let _e482 = part;
            let _e483 = corner;
            share = mix((vec3(1f) - _e479), _e482, vec3<f32>(_e483));
            let _e487 = share[0u];
            let _e489 = share[1u];
            let _e492 = share[2u];
            weight = ((_e487 * _e489) * _e492);
            let _e494 = weight;
            if (_e494 < 0.0001f) {
                continue;
            }
            let _e496 = low_1;
            let _e497 = corner;
            let _e499 = count_2;
            at_3 = min((_e496 + _e497), (_e499 - vec3(1i)));
            let _e504 = at_3[2u];
            let _e506 = count_2[1u];
            let _e509 = at_3[1u];
            let _e512 = count_2[0u];
            let _e515 = at_3[0u];
            index_1 = ((((_e504 * _e506) + _e509) * _e512) + _e515);
            let _e517 = index_1;
            let _e518 = columns_1;
            x_2 = ((_e517 - (i32(floor((f32(_e517) / f32(_e518)))) * _e518)) * 8i);
            let _e530 = unnamed_1.bakedLight[1i][3u];
            let _e532 = index_1;
            let _e533 = columns_1;
            y_2 = (i32(_e530) + ((_e532 / _e533) * 9i));
            let _e539 = unnamed_1.bakedLight[1i];
            let _e541 = at_3;
            let _e543 = spacing;
            probe = (_e539.xyz + (vec3<f32>(_e541) * _e543));
            let _e546 = probe;
            let _e547 = world;
            param_36 = (_e546 - _e547);
            let _e549 = (*n_4);
            param_37 = _e549;
            let _e550 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e551 = (*n_4);
            facing = ((0.5f * dot(_e550, _e551)) + 0.5f);
            let _e555 = facing;
            let _e556 = facing;
            let _e559 = weight;
            weight = (_e559 * ((_e555 * _e556) + 0.05f));
            let _e561 = from_;
            let _e562 = probe;
            away_1 = (_e561 - _e562);
            let _e564 = away_1;
            range = length(_e564);
            let _e566 = x_2;
            let _e568 = y_2;
            let _e574 = away_1;
            param_38 = _e574;
            let _e575 = (*n_4);
            param_39 = _e575;
            let _e576 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e576;
            let _e577 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e566), f32((_e568 + 1i))) + vec2(1f)) + (_e577 * 6f));
            let _e582 = unnamed_1.bakedLight[0i];
            let _e584 = tile;
            let _e586 = textureDimensions(environmentMapTexture, 0i);
            let _e590 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e582.xy + _e584) / vec2<f32>(vec2<i32>(_e586))), 0f);
            moments = _e590.xy;
            let _e592 = range;
            let _e594 = moments[0u];
            if (_e592 > _e594) {
                let _e597 = moments[1u];
                let _e599 = moments[0u];
                let _e601 = moments[0u];
                variance = abs((_e597 - (_e599 * _e601)));
                let _e605 = range;
                let _e607 = moments[0u];
                past = (_e605 - _e607);
                let _e609 = variance;
                let _e610 = variance;
                let _e611 = past;
                let _e612 = past;
                seen = (_e609 / max((_e610 + (_e611 * _e612)), 0.00000001f));
                let _e617 = seen;
                let _e618 = seen;
                let _e620 = seen;
                let _e623 = weight;
                weight = (_e623 * max(((_e617 * _e618) * _e620), 0.0001f));
            }
            let _e625 = x_2;
            param_41 = (_e625 + 3i);
            let _e627 = y_2;
            param_42 = _e627;
            let _e628 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e628.x < 0.5f) {
                let _e631 = weight;
                weight = (_e631 * 0.001f);
            }
            let _e633 = weight;
            let _e634 = x_2;
            param_43 = _e634;
            let _e635 = y_2;
            param_44 = _e635;
            let _e636 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e637 = across_1;
            let _e639 = x_2;
            param_45 = (_e639 + 1i);
            let _e641 = y_2;
            param_46 = _e641;
            let _e642 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e643 = across_1;
            let _e645 = x_2;
            param_47 = (_e645 + 2i);
            let _e647 = y_2;
            param_48 = _e647;
            let _e648 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e649 = across_1;
            let _e654 = light_4;
            light_4 = (_e654 + (max(vec3<f32>(dot(_e636, _e637), dot(_e642, _e643), dot(_e648, _e649)), vec3<f32>(0f, 0f, 0f)) * _e633));
            let _e656 = weight;
            let _e657 = total;
            total = (_e657 + _e656);
            continue;
        } else {
            break;
        }
        continuing {
            let _e659 = i_3;
            i_3 = (_e659 + 1i);
        }
    }
    let _e661 = light_4;
    let _e662 = total;
    let _e665 = (_e661 / vec3(max(_e662, 0.000000000001f)));
    let _e666 = inside_3;
    return vec4<f32>(_e665.x, _e665.y, _e665.z, _e666);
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
    let _e354 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e354);
    let _e356 = chart;
    let _e357 = width;
    let _e368 = unnamed_1.bakedLight[2i][3u];
    let _e370 = chart;
    let _e371 = width;
    param_49 = (_e356 - (i32(floor((f32(_e356) / f32(_e357)))) * _e357));
    param_50 = (i32(_e368) + (_e370 / _e371));
    let _e374 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e374;
    let _e377 = unnamed_1.bakedLight[0i];
    let _e379 = place;
    let _e384 = place;
    at_4 = (((_e377.xy + _e379.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e384.zw - vec2(1f))));
    let _e390 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e390));
    let _e393 = at_4;
    let _e394 = size_1;
    let _e396 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e393 / _e394), 0f);
    light_5 = _e396.xyz;
    let _e398 = at_4;
    let _e402 = unnamed_1.bakedLight[0i][3u];
    let _e405 = size_1;
    let _e407 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e398 + vec2<f32>(0f, _e402)) / _e405), 0f);
    from_1 = _e407.xyz;
    let _e409 = from_1;
    let _e410 = surfaceNormal;
    param_51 = _e410;
    let _e411 = (*n_5);
    param_52 = _e411;
    let _e412 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e409, _e412), 0f));
    let _e416 = light_5;
    let _e417 = from_1;
    let _e418 = (*n_5);
    let _e421 = flatLight;
    return (_e416 * clamp(((1f + dot(_e417, _e418)) / _e421), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_6623_: bool;

    phi_6623_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e348 = unnamed_1.bakedLight[0i][2u];
        phi_6623_ = (_e348 < 0.5f);
    }
    let _e351 = phi_6623_;
    if _e351 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e354 = unnamed_1.skyLight[1i];
    let _e355 = _e354.xyz;
    if false {
        let _e360 = (*n_6);
        param_53 = _e360;
        let _e361 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e361.x, _e361.y, _e361.z, 1f);
    } else {
        let _e366 = (*n_6);
        param_54 = _e366;
        let _e367 = (*v_2);
        param_55 = _e367;
        let _e368 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e368;
    }
    let _e369 = local_9;
    return (vec4<f32>(_e355.x, _e355.y, _e355.z, 1f) * _e369);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6116_: bool;

    phi_6116_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e342 = unnamed_1.reflectionData[3i][0u];
        phi_6116_ = (_e342 < 0.5f);
    }
    let _e345 = phi_6116_;
    if _e345 {
        return 1f;
    }
    let _e346 = gl_FragCoord_1;
    let _e349 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e346.xy), 0i);
    return _e349.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e340 = (*ndc_1);
    uv_2 = ((_e340.xy * 0.5f) + vec2(0.5f));
    let _e346 = uv_2[1u];
    uv_2[1u] = (1f - _e346);
    let _e349 = uv_2;
    return _e349;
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
    var phi_5492_: bool;
    var phi_5499_: bool;
    var phi_5507_: bool;
    var phi_5514_: bool;
    var phi_5673_: bool;
    var phi_5694_: bool;

    let _e397 = unnamed_1.reflectionData[0i];
    settings = _e397;
    let _e400 = unnamed_1.reflectionData[1i];
    history = _e400;
    phi_5492_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e405 = unnamed_1.reflectionData[3i][1u];
        phi_5492_ = (_e405 < 0.5f);
    }
    let _e408 = phi_5492_;
    phi_5499_ = _e408;
    if !(_e408) {
        let _e411 = history[2u];
        phi_5499_ = (_e411 < 0.5f);
    }
    let _e414 = phi_5499_;
    phi_5507_ = _e414;
    if !(_e414) {
        let _e416 = (*roughness_2);
        let _e418 = history[0u];
        phi_5507_ = (_e416 >= _e418);
    }
    let _e421 = phi_5507_;
    phi_5514_ = _e421;
    if !(_e421) {
        let _e424 = settings[0u];
        phi_5514_ = (_e424 <= 0f);
    }
    let _e427 = phi_5514_;
    if _e427 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e428 = (*v_3);
    let _e430 = (*n_7);
    r_1 = reflect(-(_e428), _e430);
    let _e433 = history[0u];
    let _e436 = history[0u];
    let _e437 = (*roughness_2);
    let _e440 = r_1;
    let _e441 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e433), _e436, _e437)) * (1f - smoothstep(0.55f, 0.9f, dot(_e440, _e441))));
    let _e446 = fade;
    if (_e446 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e449 = settings[1u];
    reach_1 = _e449;
    let _e451 = settings[3u];
    thickness = _e451;
    let _e453 = settings[2u];
    steps = i32(_e453);
    let _e456 = unnamed.camera;
    let _e458 = world;
    eyeDistance = distance(_e456.xyz, _e458);
    let _e460 = world;
    let _e461 = (*n_7);
    let _e462 = eyeDistance;
    start = (_e460 + (_e461 * max(0.01f, (0.002f * _e462))));
    let _e469 = unnamed_1.reflectionMatrices[0i];
    let _e470 = start;
    origin = (_e469 * vec4<f32>(_e470.x, _e470.y, _e470.z, 1f));
    let _e478 = unnamed_1.reflectionMatrices[0i];
    let _e479 = r_1;
    along = (_e478 * vec4<f32>(_e479.x, _e479.y, _e479.z, 0f));
    let _e486 = history[1u];
    if (_e486 < 0f) {
        local_10 = 0f;
    } else {
        let _e488 = gl_FragCoord_1;
        let _e491 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e488.xy + vec2((5.588238f * _e491))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e499 = local_10;
    early = _e499;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e500 = k;
        if (_e500 <= 64i) {
            let _e502 = k;
            let _e503 = steps;
            if (_e502 > _e503) {
                break;
            }
            let _e505 = k;
            let _e507 = early;
            let _e509 = steps;
            f_1 = ((f32(_e505) - _e507) / f32(_e509));
            let _e512 = reach_1;
            let _e513 = f_1;
            let _e515 = f_1;
            t_1 = ((_e512 * _e513) * _e515);
            let _e517 = origin;
            let _e518 = along;
            let _e519 = t_1;
            clip = (_e517 + (_e518 * _e519));
            let _e523 = clip[3u];
            if (_e523 <= 0f) {
                break;
            }
            let _e525 = clip;
            let _e528 = clip[3u];
            ndc_2 = (_e525.xyz / vec3(_e528));
            let _e531 = ndc_2;
            let _e535 = any((abs(_e531.xy) > vec2<f32>(1f, 1f)));
            phi_5673_ = _e535;
            if !(_e535) {
                let _e538 = ndc_2[2u];
                phi_5673_ = (_e538 > 1f);
            }
            let _e541 = phi_5673_;
            if _e541 {
                break;
            }
            let _e542 = ndc_2;
            param_56 = _e542;
            let _e543 = historyUV_u0028_vf3_u003b((&param_56));
            let _e544 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e543, 0f);
            d_3 = _e544.x;
            let _e546 = d_3;
            let _e547 = (_e546 < 0.9999998f);
            phi_5694_ = _e547;
            if _e547 {
                let _e548 = d_3;
                let _e550 = ndc_2[2u];
                phi_5694_ = (_e548 < _e550);
            }
            let _e553 = phi_5694_;
            if _e553 {
                let _e556 = unnamed_1.reflectionMatrices[1i];
                let _e557 = ndc_2;
                let _e558 = _e557.xy;
                let _e559 = d_3;
                h_1 = (_e556 * vec4<f32>(_e558.x, _e558.y, _e559, 1f));
                let _e565 = unnamed.camera;
                let _e567 = start;
                let _e568 = r_1;
                let _e569 = t_1;
                let _e574 = unnamed.camera;
                let _e576 = h_1;
                let _e579 = h_1[3u];
                gap_1 = (distance(_e565.xyz, (_e567 + (_e568 * _e569))) - distance(_e574.xyz, (_e576.xyz / vec3(_e579))));
                let _e584 = gap_1;
                let _e585 = thickness;
                let _e586 = t_1;
                let _e587 = last_2;
                if (_e584 < (_e585 + (_e586 - _e587))) {
                    let _e591 = t_1;
                    found = _e591;
                    break;
                }
            }
            let _e592 = t_1;
            last_2 = _e592;
            continue;
        } else {
            break;
        }
        continuing {
            let _e593 = k;
            k = (_e593 + 1i);
        }
    }
    let _e595 = found;
    if (_e595 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e597 = last_2;
    lo_2 = _e597;
    let _e598 = found;
    hi_2 = _e598;
    k_1 = 0i;
    loop {
        let _e599 = k_1;
        if (_e599 < 6i) {
            let _e601 = lo_2;
            let _e602 = hi_2;
            mid = (0.5f * (_e601 + _e602));
            let _e605 = origin;
            let _e606 = along;
            let _e607 = mid;
            clip_1 = (_e605 + (_e606 * _e607));
            let _e610 = clip_1;
            let _e613 = clip_1[3u];
            ndc_3 = (_e610.xyz / vec3(_e613));
            let _e616 = ndc_3;
            param_57 = _e616;
            let _e617 = historyUV_u0028_vf3_u003b((&param_57));
            let _e618 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e617, 0f);
            d_4 = _e618.x;
            let _e620 = d_4;
            let _e622 = ndc_3[2u];
            if (_e620 < _e622) {
                let _e624 = mid;
                hi_2 = _e624;
            } else {
                let _e625 = mid;
                lo_2 = _e625;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e626 = k_1;
            k_1 = (_e626 + 1i);
        }
    }
    let _e628 = origin;
    let _e629 = along;
    let _e630 = hi_2;
    clip_2 = (_e628 + (_e629 * _e630));
    let _e633 = clip_2;
    let _e636 = clip_2[3u];
    ndc_4 = (_e633.xyz / vec3(_e636));
    let _e639 = ndc_4;
    param_58 = _e639;
    let _e640 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e640;
    let _e641 = uv_3;
    let _e642 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e641, 0f);
    d_5 = _e642.x;
    let _e644 = d_5;
    if (_e644 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e648 = unnamed_1.reflectionMatrices[1i];
    let _e649 = ndc_4;
    let _e650 = _e649.xy;
    let _e651 = d_5;
    h_2 = (_e648 * vec4<f32>(_e650.x, _e650.y, _e651, 1f));
    let _e656 = h_2;
    let _e659 = h_2[3u];
    hit_1 = (_e656.xyz / vec3(_e659));
    let _e664 = unnamed_1.reflectionMatrices[2i];
    let _e665 = hit_1;
    before = (_e664 * vec4<f32>(_e665.x, _e665.y, _e665.z, 1f));
    let _e672 = before[3u];
    if (_e672 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e674 = before;
    let _e677 = before[3u];
    previous = (_e674.xyz / vec3(_e677));
    let _e680 = previous;
    if any((abs(_e680.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e685 = previous;
    param_59 = _e685;
    let _e686 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e686;
    let _e687 = back;
    let _e688 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e687, 0f);
    pd = _e688.x;
    let _e690 = pd;
    if (_e690 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e694 = unnamed_1.reflectionMatrices[3i];
    let _e695 = previous;
    let _e696 = _e695.xy;
    let _e697 = pd;
    ph = (_e694 * vec4<f32>(_e696.x, _e696.y, _e697, 1f));
    let _e702 = thickness;
    let _e705 = unnamed.camera;
    let _e707 = hit_1;
    tolerance = max((0.5f * _e702), (0.02f * distance(_e705.xyz, _e707)));
    let _e711 = ph;
    let _e714 = ph[3u];
    let _e717 = hit_1;
    let _e719 = tolerance;
    if (distance((_e711.xyz / vec3(_e714)), _e717) > _e719) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e721 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e721));
    let _e724 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e724));
    let _e729 = back;
    let _e730 = size_2;
    let _e733 = limit;
    let _e735 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e729, (vec2(0.5f) / _e730), _e733), 0f);
    c_5 = _e735.xyz;
    let _e737 = (*roughness_2);
    let _e738 = (*roughness_2);
    let _e740 = hi_2;
    let _e743 = unnamed.camera;
    let _e745 = hit_1;
    spread = min((((_e737 * _e738) * _e740) / max(distance(_e743.xyz, _e745), 0.1f)), 0.05f);
    let _e750 = spread;
    let _e752 = size_2[1u];
    if ((_e750 * _e752) >= 1f) {
        let _e755 = spread;
        let _e757 = size_2[1u];
        let _e760 = size_2[0u];
        let _e762 = spread;
        o = vec2<f32>(((_e755 * _e757) / _e760), _e762);
        let _e764 = back;
        let _e765 = o;
        let _e767 = size_2;
        let _e770 = limit;
        let _e772 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e764 + _e765), (vec2(0.5f) / _e767), _e770), 0f);
        let _e774 = c_5;
        c_5 = (_e774 + _e772.xyz);
        let _e776 = back;
        let _e777 = o;
        let _e779 = size_2;
        let _e782 = limit;
        let _e784 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e776 - _e777), (vec2(0.5f) / _e779), _e782), 0f);
        let _e786 = c_5;
        c_5 = (_e786 + _e784.xyz);
        let _e788 = back;
        let _e790 = o[0u];
        let _e792 = o[1u];
        let _e796 = size_2;
        let _e799 = limit;
        let _e801 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e788 + vec2<f32>(_e790, -(_e792))), (vec2(0.5f) / _e796), _e799), 0f);
        let _e803 = c_5;
        c_5 = (_e803 + _e801.xyz);
        let _e805 = back;
        let _e807 = o[0u];
        let _e810 = o[1u];
        let _e813 = size_2;
        let _e816 = limit;
        let _e818 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e805 + vec2<f32>(-(_e807), _e810)), (vec2(0.5f) / _e813), _e816), 0f);
        let _e820 = c_5;
        c_5 = (_e820 + _e818.xyz);
        let _e822 = c_5;
        c_5 = (_e822 * 0.2f);
    }
    let _e825 = surfaceMode[1u];
    if (_e825 < 0.5f) {
        let _e827 = c_5;
        param_60 = _e827;
        let _e828 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e828;
    }
    let _e831 = unnamed.sun[3u];
    let _e833 = c_5;
    c_5 = (_e833 / vec3(max(_e831, 0.000001f)));
    let _e836 = uv_3;
    let _e837 = uv_3;
    let _e841 = back;
    let _e842 = back;
    edge_1 = min(min(_e836, (vec2(1f) - _e837)), min(_e841, (vec2(1f) - _e842)));
    let _e847 = fade;
    let _e849 = edge_1[0u];
    let _e851 = edge_1[1u];
    confidence = (_e847 * smoothstep(0f, 0.06f, min(_e849, _e851)));
    let _e855 = hi_2;
    let _e856 = reach_1;
    let _e860 = confidence;
    confidence = (_e860 * (1f - smoothstep(0.75f, 1f, (_e855 / _e856))));
    let _e862 = c_5;
    let _e863 = max(_e862, vec3<f32>(0f, 0f, 0f));
    let _e864 = confidence;
    let _e866 = settings[0u];
    return vec4<f32>(_e863.x, _e863.y, _e863.z, (_e864 * _e866));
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

    let _e408 = unnamed_1.localLights[0i][1u];
    intensity = _e408;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e409 = (*n_8);
    param_61 = _e409;
    let _e410 = (*v_4);
    param_62 = _e410;
    let _e411 = (*roughness_3);
    param_63 = _e411;
    let _e412 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e412;
    let _e413 = screenOcclusion_u0028_();
    let _e414 = (*ao_1);
    (*ao_1) = (_e414 * _e413);
    let _e416 = (*n_8);
    param_64 = _e416;
    let _e417 = (*v_4);
    param_65 = _e417;
    let _e418 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e418;
    let _e419 = intensity;
    if (_e419 < 0f) {
        let _e421 = baked;
        let _e424 = baked[3u];
        let _e427 = (*base_2);
        let _e429 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e421.xyz, vec3(_e424)) * _e427) * (1f - _e429));
        let _e433 = traced[3u];
        if (_e433 > 0f) {
            let _e435 = (*n_8);
            let _e436 = (*v_4);
            nv = clamp(dot(_e435, _e436), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e439 = (*roughness_3);
            let _e440 = c0_;
            let _e442 = c1_;
            q_1 = ((_e440 * _e439) + _e442);
            let _e445 = q_1[0u];
            let _e447 = q_1[0u];
            let _e449 = nv;
            let _e454 = q_1[0u];
            let _e457 = q_1[1u];
            a004_ = ((min((_e445 * _e447), exp2((-9.28f * _e449))) * _e454) + _e457);
            let _e459 = a004_;
            let _e461 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e459) + _e461.zw);
            let _e464 = traced;
            let _e467 = traced[3u];
            let _e469 = (*base_2);
            let _e470 = (*metallic_1);
            let _e474 = ab[0u];
            let _e477 = ab[1u];
            let _e481 = (*ao_1);
            (*reflection_1) = (((_e464.xyz * _e467) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e469, vec3(_e470)) * _e474) + vec3(_e477))) * _e481);
        }
        let _e483 = ambient;
        let _e484 = (*ao_1);
        let _e486 = (*reflection_1);
        return ((_e483 * _e484) + _e486);
    }
    let _e491 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e491, 1f);
    let _e493 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e493));
    let _e496 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e496).x) / 6f);
    let _e504 = unnamed_1.bakedLight[3i][3u];
    if (_e504 > 0f) {
        let _e509 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e509;
        let _e510 = textureDimensions(environmentMapTexture, 0i);
        let _e513 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e510)) / vec2(_e513));
    }
    let _e516 = (*v_4);
    let _e518 = (*n_8);
    r_2 = reflect(-(_e516), _e518);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e523 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e523);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e525 = i_4;
        if (_e525 < 4i) {
            let _e527 = i_4;
            let _e528 = probes;
            let _e530 = rest;
            if ((_e527 >= _e528) || (_e530 <= 0f)) {
                break;
            }
            let _e533 = i_4;
            param_66 = _e533;
            let _e534 = world;
            param_67 = _e534;
            let _e535 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e536 = rest;
            w = min(_e535, _e536);
            let _e538 = w;
            if (_e538 <= 0f) {
                continue;
            }
            let _e540 = w;
            let _e541 = i_4;
            let _e547 = unnamed_1.reflectionData[(5i + (2i * _e541))][3u];
            scale = (_e540 * _e547);
            let _e549 = scale;
            let _e550 = i_4;
            param_68 = _e550;
            let _e551 = world;
            param_69 = _e551;
            let _e552 = r_2;
            param_70 = _e552;
            let _e553 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e553;
            let _e554 = pitch_3;
            param_72 = _e554;
            let _e555 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e556 = i_4;
            param_73 = _e555;
            param_74 = f32((_e556 + 1i));
            let _e559 = (*roughness_3);
            param_75 = _e559;
            let _e560 = grid_2;
            param_76 = _e560;
            let _e561 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e563 = prefiltered;
            prefiltered = (_e563 + (_e561 * _e549));
            let _e565 = scale;
            let _e566 = (*n_8);
            param_77 = _e566;
            let _e567 = pitch_3;
            param_78 = _e567;
            let _e568 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e569 = i_4;
            param_79 = _e568;
            param_80 = f32((_e569 + 1i));
            let _e572 = grid_2;
            param_81 = _e572;
            let _e573 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e575 = irradianceOverPi;
            irradianceOverPi = (_e575 + (_e573 * _e565));
            let _e577 = w;
            let _e578 = rest;
            rest = (_e578 - _e577);
            continue;
        } else {
            break;
        }
        continuing {
            let _e580 = i_4;
            i_4 = (_e580 + 1i);
        }
    }
    let _e582 = rest;
    if (_e582 > 0f) {
        let _e584 = rest;
        let _e585 = intensity;
        let _e587 = r_2;
        param_82 = _e587;
        let _e588 = pitch_3;
        param_83 = _e588;
        let _e589 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e589;
        param_85 = 0f;
        let _e590 = (*roughness_3);
        param_86 = _e590;
        let _e591 = grid_2;
        param_87 = _e591;
        let _e592 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e594 = prefiltered;
        prefiltered = (_e594 + (_e592 * (_e584 * _e585)));
        let _e596 = rest;
        let _e597 = intensity;
        let _e599 = (*n_8);
        param_88 = _e599;
        let _e600 = pitch_3;
        param_89 = _e600;
        let _e601 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e601;
        param_91 = 0f;
        let _e602 = grid_2;
        param_92 = _e602;
        let _e603 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e605 = irradianceOverPi;
        irradianceOverPi = (_e605 + (_e603 * (_e596 * _e597)));
    }
    let _e608 = baked[3u];
    if (_e608 > 0f) {
        let _e610 = baked;
        let _e613 = irradianceOverPi;
        dark = min(1f, (dot(_e610.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e613, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e618 = dark;
        let _e620 = baked[3u];
        let _e622 = prefiltered;
        prefiltered = (_e622 * mix(1f, _e618, _e620));
        let _e624 = irradianceOverPi;
        let _e625 = baked;
        let _e628 = baked[3u];
        irradianceOverPi = mix(_e624, _e625.xyz, vec3(_e628));
    }
    let _e631 = prefiltered;
    let _e632 = traced;
    let _e635 = traced[3u];
    prefiltered = mix(_e631, _e632.xyz, vec3(_e635));
    let _e638 = (*n_8);
    let _e639 = (*v_4);
    let _e642 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e638, _e639), 0f, 1f), _e642);
    let _e644 = pitch_3;
    param_94 = _e644;
    let _e645 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e645;
    let _e646 = lut;
    let _e648 = grid_2;
    let _e650 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e646 + vec2<f32>(0f, 7f)) / _e648), 0f);
    ab_1 = _e650.xy;
    let _e652 = (*base_2);
    let _e653 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e652, vec3(_e653));
    let _e656 = f0_;
    let _e658 = ab_1[0u];
    let _e661 = ab_1[1u];
    f_2 = ((_e656 * _e658) + vec3(_e661));
    let _e664 = (*ao_1);
    let _e665 = prefiltered;
    let _e667 = f_2;
    (*reflection_1) = ((_e665 * _e664) * _e667);
    let _e669 = (*reflection_1);
    let _e670 = (*ao_1);
    let _e671 = irradianceOverPi;
    let _e673 = (*base_2);
    let _e675 = (*metallic_1);
    let _e678 = f_2;
    return (_e669 + ((((_e671 * _e670) * _e673) * (1f - _e675)) * (vec3(1f) - _e678)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e345 = (*areaShare);
    (*areaShare) = clamp(_e345, 0.000001f, 0.9999f);
    let _e347 = (*upright);
    let _e348 = (*upright);
    let _e350 = (*areaShare);
    if ((_e347 * _e348) > _e350) {
        let _e352 = (*upright);
        return max(_e352, 0f);
    }
    let _e354 = (*upright);
    let _e355 = (*upright);
    areaSlope = sqrt(max((1f - (_e354 * _e355)), 0.000001f));
    let _e360 = (*areaShare);
    areaCot = sqrt(((1f / _e360) - 1f));
    let _e364 = areaCot;
    let _e366 = (*upright);
    let _e368 = areaSlope;
    areaCut = clamp(((-(_e364) * _e366) / _e368), -1f, 1f);
    let _e371 = areaSlope;
    let _e372 = areaCut;
    let _e373 = areaCut;
    areaChord = (_e371 * sqrt((1f - (_e372 * _e373))));
    let _e378 = (*upright);
    let _e379 = areaCut;
    let _e382 = areaCot;
    let _e383 = areaChord;
    let _e386 = (*areaShare);
    let _e388 = areaChord;
    let _e389 = areaCot;
    areaSum = ((((_e378 * acos(_e379)) - (_e382 * _e383)) * _e386) + atan2(_e388, _e389));
    let _e392 = areaSum;
    let _e393 = (*areaShare);
    return max(0f, (_e392 / (3.1415927f * _e393)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_11: f32;

    let _e343 = (*a_2);
    let _e344 = (*b);
    areaPerp = cross(_e343, _e344);
    let _e346 = areaPerp;
    areaSine = length(_e346);
    let _e348 = areaPerp;
    let _e349 = areaSine;
    if (_e349 > 0.0001f) {
        let _e351 = areaSine;
        let _e352 = (*a_2);
        let _e353 = (*b);
        let _e356 = areaSine;
        local_11 = (atan2(_e351, dot(_e352, _e353)) / _e356);
    } else {
        local_11 = 1f;
    }
    let _e358 = local_11;
    return (_e348 * _e358);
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

    let _e355 = (*areaCenter);
    let _e356 = (*areaSide);
    let _e358 = (*areaRise);
    a_3 = normalize(((_e355 - _e356) - _e358));
    let _e361 = (*areaCenter);
    let _e362 = (*areaSide);
    let _e364 = (*areaRise);
    b_1 = normalize(((_e361 + _e362) - _e364));
    let _e367 = (*areaCenter);
    let _e368 = (*areaSide);
    let _e370 = (*areaRise);
    c_6 = normalize(((_e367 + _e368) + _e370));
    let _e373 = (*areaCenter);
    let _e374 = (*areaSide);
    let _e376 = (*areaRise);
    d_6 = normalize(((_e373 - _e374) + _e376));
    let _e379 = a_3;
    param_95 = _e379;
    let _e380 = b_1;
    param_96 = _e380;
    let _e381 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
    let _e382 = b_1;
    param_97 = _e382;
    let _e383 = c_6;
    param_98 = _e383;
    let _e384 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_97), (&param_98));
    let _e386 = c_6;
    param_99 = _e386;
    let _e387 = d_6;
    param_100 = _e387;
    let _e388 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    let _e390 = d_6;
    param_101 = _e390;
    let _e391 = a_3;
    param_102 = _e391;
    let _e392 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    total_1 = ((((_e381 + _e384) + _e388) + _e392) * 0.5f);
    let _e395 = total_1;
    let _e396 = (*areaCenter);
    if (dot(_e395, _e396) < 0f) {
        let _e399 = total_1;
        local_12 = -(_e399);
    } else {
        let _e401 = total_1;
        local_12 = _e401;
    }
    let _e402 = local_12;
    return _e402;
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

    let _e391 = (*v_5);
    let _e393 = (*n_9);
    areaMirror = reflect(-(_e391), _e393);
    let _e395 = areaMirror;
    let _e396 = (*areaFacing);
    slant_1 = dot(_e395, _e396);
    let _e398 = (*areaCenter_1);
    let _e399 = (*areaFacing);
    areaAhead = dot(_e398, _e399);
    let _e401 = slant_1;
    if (_e401 < -0.0001f) {
        let _e403 = areaAhead;
        let _e404 = slant_1;
        local_13 = (_e403 / _e404);
    } else {
        let _e406 = (*areaCenter_1);
        local_13 = (10000f * length(_e406));
    }
    let _e409 = local_13;
    reach_2 = _e409;
    let _e410 = areaMirror;
    let _e411 = reach_2;
    let _e413 = (*areaCenter_1);
    areaPoint = ((_e410 * _e411) - _e413);
    let _e415 = (*areaCenter_1);
    let _e416 = (*areaSide_1);
    let _e417 = areaPoint;
    let _e418 = (*areaSide_1);
    let _e420 = (*areaSide_1);
    let _e421 = (*areaSide_1);
    let _e427 = (*areaRise_1);
    let _e428 = areaPoint;
    let _e429 = (*areaRise_1);
    let _e431 = (*areaRise_1);
    let _e432 = (*areaRise_1);
    nearest_1 = ((_e415 + (_e416 * clamp((dot(_e417, _e418) / dot(_e420, _e421)), -1f, 1f))) + (_e427 * clamp((dot(_e428, _e429) / dot(_e431, _e432)), -1f, 1f)));
    let _e438 = nearest_1;
    l = normalize(_e438);
    let _e440 = (*v_5);
    let _e441 = l;
    param_103 = (_e440 + _e441);
    let _e443 = (*n_9);
    param_104 = _e443;
    let _e444 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    h_3 = _e444;
    let _e445 = (*n_9);
    let _e446 = l;
    nl = clamp(dot(_e445, _e446), 0f, 1f);
    let _e449 = (*n_9);
    let _e450 = (*v_5);
    nv_1 = clamp(dot(_e449, _e450), 0f, 1f);
    let _e453 = (*n_9);
    let _e454 = h_3;
    nh = clamp(dot(_e453, _e454), 0f, 1f);
    let _e457 = (*v_5);
    let _e458 = h_3;
    vh = clamp(dot(_e457, _e458), 0f, 1f);
    let _e461 = (*roughness_4);
    let _e462 = (*roughness_4);
    let _e464 = (*roughness_4);
    let _e466 = (*roughness_4);
    a2_ = (((_e461 * _e462) * _e464) * _e466);
    let _e468 = nh;
    let _e469 = nh;
    let _e472 = a2_;
    let _e473 = nh;
    let _e475 = nh;
    f_3 = ((1f - (_e468 * _e469)) + ((_e472 * _e473) * _e475));
    let _e478 = nl;
    let _e479 = nv_1;
    let _e480 = nv_1;
    let _e482 = a2_;
    let _e485 = a2_;
    let _e489 = nv_1;
    let _e490 = nl;
    let _e491 = nl;
    let _e493 = a2_;
    let _e496 = a2_;
    smith = ((_e478 * sqrt((((_e479 * _e480) * (1f - _e482)) + _e485))) + (_e489 * sqrt((((_e490 * _e491) * (1f - _e493)) + _e496))));
    let _e501 = smith;
    if (_e501 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e503 = a2_;
    let _e504 = f_3;
    let _e506 = f_3;
    let _e509 = smith;
    let _e512 = nl;
    areaLobe = (((_e503 / ((3.1415927f * _e504) * _e506)) * (0.5f / _e509)) * _e512);
    let _e514 = areaLobe;
    let _e515 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e514 * _e515), 50f))));
    let _e521 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e521);
    let _e523 = areaRough;
    if (_e523 < 1f) {
        let _e525 = (*v_5);
        let _e526 = (*n_9);
        let _e529 = (*n_9)[0u];
        if (abs(_e529) < 0.9f) {
            let _e532 = (*n_9);
            local_14 = normalize(cross(_e532, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e535 = (*n_9);
            local_14 = normalize(cross(_e535, vec3<f32>(0f, 1f, 0f)));
        }
        param_105 = cross(_e525, _e526);
        let _e538 = local_14;
        param_106 = _e538;
        let _e539 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        areaAcross = _e539;
        let _e540 = (*roughness_4);
        let _e542 = (*roughness_4);
        areaWide = ((2f * _e540) * _e542);
        let _e544 = areaWide;
        let _e545 = nv_1;
        areaNarrow = (_e544 * max(_e545, 0.05f));
        let _e548 = areaAcross;
        let _e549 = areaWide;
        let _e551 = (_e548 / vec3(_e549));
        let _e552 = areaAcross;
        let _e553 = areaMirror;
        let _e555 = areaNarrow;
        let _e557 = (cross(_e552, _e553) / vec3(_e555));
        let _e558 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e551.x, _e551.y, _e551.z), vec3<f32>(_e557.x, _e557.y, _e557.z), vec3<f32>(_e558.x, _e558.y, _e558.z)));
        let _e573 = areaSqueeze;
        let _e574 = (*areaCenter_1);
        let _e576 = areaSqueeze;
        let _e577 = (*areaSide_1);
        let _e579 = areaSqueeze;
        let _e580 = (*areaRise_1);
        param_107 = (_e573 * _e574);
        param_108 = (_e576 * _e577);
        param_109 = (_e579 * _e580);
        let _e582 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_107), (&param_108), (&param_109));
        areaGathered = _e582;
        let _e583 = areaGathered;
        areaShare_1 = length(_e583);
        let _e585 = areaSqueeze;
        let _e586 = l;
        areaToward = (_e585 * _e586);
        let _e588 = areaToward;
        let _e589 = areaToward;
        areaSpread = dot(_e588, _e589);
        let _e592 = areaToward[2u];
        let _e594 = areaWide;
        let _e596 = areaNarrow;
        let _e598 = areaSpread;
        let _e600 = areaSpread;
        areaDensity = (max(_e592, 0f) / ((((3.1415927f * _e594) * _e596) * _e598) * _e600));
        let _e603 = areaShare_1;
        if (_e603 > 0.000000001f) {
            let _e605 = areaShare_1;
            let _e608 = areaGathered[2u];
            let _e609 = areaShare_1;
            let _e611 = areaShare_1;
            param_110 = (_e608 / _e609);
            param_111 = (_e611 / 3.1415927f);
            let _e613 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_110), (&param_111));
            let _e615 = areaLobe;
            let _e616 = areaDensity;
            local_15 = (((_e605 / 3.1415927f) * _e613) * min((_e615 / max(_e616, 0.000000001f)), 1.5f));
        } else {
            local_15 = 0f;
        }
        let _e621 = local_15;
        areaInLobe = _e621;
        let _e622 = areaInLobe;
        let _e623 = areaFilled;
        let _e624 = areaRough;
        areaFilled = mix(_e622, _e623, _e624);
    }
    let _e626 = vh;
    schlick = pow((1f - _e626), 5f);
    let _e629 = schlick;
    let _e633 = (*base_3);
    let _e634 = schlick;
    let _e637 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e629))), mix(_e633, vec3<f32>(1f, 1f, 1f), vec3(_e634)), vec3(_e637));
    let _e640 = areaFresnel;
    let _e641 = (*highlight);
    let _e642 = areaFilled;
    let _e645 = (*solidAngle);
    return (_e640 * (((_e641 * _e642) * 3.1415927f) / max(_e645, 0.000000001f)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_16: f32;

    let _e340 = (*gap_2);
    if (_e340 <= 0f) {
        local_16 = 1f;
    } else {
        let _e342 = (*gap_2);
        let _e344 = lightDepth;
        local_16 = exp((-(_e342) / max(_e344, 0.000001f)));
    }
    let _e348 = local_16;
    return _e348;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e338 = lightDepth;
    return (_e338 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e339 = (*index_2);
    let _e341 = (*index_2);
    let _e345 = textureLoad(localLightDataTexture, vec2<i32>((_e339 & 255i), (_e341 >> u32(8i))), 0i);
    return _e345;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_112: i32;
    var param_113: i32;
    var param_114: i32;
    var param_115: i32;

    let _e347 = unnamed_1.localLights[0i][0u];
    let _e350 = (*tile_1);
    at_5 = ((4i * i32(_e347)) + (4i * _e350));
    let _e353 = at_5;
    param_112 = _e353;
    let _e354 = lightTexel_u0028_i1_u003b((&param_112));
    let _e355 = at_5;
    param_113 = (_e355 + 1i);
    let _e357 = lightTexel_u0028_i1_u003b((&param_113));
    let _e358 = at_5;
    param_114 = (_e358 + 2i);
    let _e360 = lightTexel_u0028_i1_u003b((&param_114));
    let _e361 = at_5;
    param_115 = (_e361 + 3i);
    let _e363 = lightTexel_u0028_i1_u003b((&param_115));
    return mat4x4<f32>(vec4<f32>(_e354.x, _e354.y, _e354.z, _e354.w), vec4<f32>(_e357.x, _e357.y, _e357.z, _e357.w), vec4<f32>(_e360.x, _e360.y, _e360.z, _e360.w), vec4<f32>(_e363.x, _e363.y, _e363.z, _e363.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_17: i32;
    var param_118: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_119: i32;
    var p_5: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_4: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_120: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_1: f32;
    var gap_3: vec4<f32>;
    var a_4: f32;
    var param_121: f32;
    var b_2: f32;
    var param_122: f32;
    var c_7: f32;
    var param_123: f32;
    var d_7: f32;
    var param_124: f32;
    var phi_3452_: bool;
    var phi_3463_: bool;

    let _e387 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e387));
    let _e391 = size_3[0u];
    tile_2 = vec2((_e391 / 6f));
    let _e394 = (*setting);
    slot = (i32(_e394) - 1i);
    let _e398 = size_3[1u];
    let _e400 = tile_2[1u];
    rows = i32(((_e398 / _e400) + 0.5f));
    let _e404 = (*distanceToLight);
    let _e407 = tile_2[0u];
    footprint = ((2f * _e404) / _e407);
    let _e409 = (*shadowSpread);
    let _e410 = footprint;
    footprint = (_e410 * _e409);
    let _e412 = surfaceNormal;
    param_116 = _e412;
    param_117 = vec3<f32>(0f, 1f, 0f);
    let _e413 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    normal = _e413;
    let _e414 = normal;
    let _e415 = (*l_1);
    nl_1 = dot(_e414, _e415);
    let _e417 = nl_1;
    if (_e417 < 0f) {
        let _e419 = normal;
        normal = -(_e419);
    }
    let _e421 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e421 > 1f));
    let _e424 = world;
    let _e425 = shadowOffset;
    let _e427 = footprint;
    let _e428 = normal;
    let _e429 = nl_1;
    let _e430 = nl_1;
    let _e436 = towardLight;
    let _e437 = (*l_1);
    receiver = ((_e424 + _e425) + (((_e428 * sqrt(max(0f, (1f - (_e429 * _e430))))) + (_e437 * _e436)) * _e427));
    let _e442 = (*spot);
    if _e442 {
        local_17 = 0i;
    } else {
        let _e443 = receiver;
        let _e444 = (*position);
        param_118 = (_e443 - _e444);
        let _e446 = pointFace_u0028_vf3_u003b((&param_118));
        local_17 = _e446;
    }
    let _e447 = local_17;
    face_3 = _e447;
    let _e448 = slot;
    let _e449 = rows;
    let _e451 = face_3;
    let _e453 = slot;
    let _e454 = rows;
    cell_2 = vec2<i32>(((_e448 / _e449) + _e451), (_e453 - (i32(floor((f32(_e453) / f32(_e454)))) * _e454)));
    let _e464 = cell_2[1u];
    let _e467 = cell_2[0u];
    param_119 = ((6i * _e464) + _e467);
    let _e469 = localShadowMatrix_u0028_i1_u003b((&param_119));
    let _e470 = receiver;
    clip_3 = (_e469 * vec4<f32>(_e470.x, _e470.y, _e470.z, 1f));
    let _e477 = clip_3[3u];
    if (_e477 <= 0f) {
        return 1f;
    }
    let _e479 = clip_3;
    let _e482 = clip_3[3u];
    p_5 = (_e479.xyz / vec3(_e482));
    let _e486 = p_5[2u];
    let _e487 = (_e486 < 0f);
    phi_3452_ = _e487;
    if !(_e487) {
        let _e490 = p_5[2u];
        phi_3452_ = (_e490 > 1f);
    }
    let _e493 = phi_3452_;
    phi_3463_ = _e493;
    if !(_e493) {
        let _e495 = p_5;
        phi_3463_ = any((abs(_e495.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e501 = phi_3463_;
    if _e501 {
        return 1f;
    }
    let _e502 = p_5;
    uv_4 = ((_e502.xy * 0.5f) + vec2(0.5f));
    let _e508 = uv_4[1u];
    uv_4[1u] = (1f - _e508);
    let _e511 = uv_4;
    let _e512 = tile_2;
    texel_1 = ((_e511 * _e512) - vec2(0.5f));
    let _e516 = texel_1;
    first_1 = (floor(_e516) + vec2(0.5f));
    let _e520 = tile_2;
    let _e521 = cell_2;
    origin_1 = (_e520 * vec2<f32>(_e521));
    let _e524 = origin_1;
    let _e525 = first_1;
    let _e526 = tile_2;
    let _e531 = size_3;
    lo_3 = ((_e524 + clamp(_e525, vec2<f32>(0.5f, 0.5f), (_e526 - vec2(0.5f)))) / _e531);
    let _e533 = origin_1;
    let _e534 = first_1;
    let _e537 = tile_2;
    let _e542 = size_3;
    hi_3 = ((_e533 + clamp((_e534 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e537 - vec2(0.5f)))) / _e542);
    let _e544 = texel_1;
    f_4 = fract(_e544);
    let _e547 = p_5[2u];
    z = (_e547 - 0.0000005f);
    let _e549 = lo_3;
    let _e550 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e549, 0f);
    let _e553 = hi_3[0u];
    let _e555 = lo_3[1u];
    let _e557 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e553, _e555), 0f);
    let _e560 = lo_3[0u];
    let _e562 = hi_3[1u];
    let _e564 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e560, _e562), 0f);
    let _e566 = hi_3;
    let _e567 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e566, 0f);
    storedDepth = vec4<f32>(_e550.x, _e557.x, _e564.x, _e567.x);
    let _e570 = entersSurface_u0028_();
    lightEnters = _e570;
    let _e571 = lightEnters;
    if _e571 {
        let _e573 = cell_2[1u];
        let _e576 = cell_2[0u];
        param_120 = ((6i * _e573) + _e576);
        let _e578 = localShadowMatrix_u0028_i1_u003b((&param_120));
        m = _e578;
        let _e581 = m[0][2u];
        let _e584 = m[1][2u];
        let _e587 = m[2][2u];
        alongZ = vec3<f32>(_e581, _e584, _e587);
        let _e591 = m[0][3u];
        let _e594 = m[1][3u];
        let _e597 = m[2][3u];
        alongW = vec3<f32>(_e591, _e594, _e597);
        let _e599 = alongZ;
        let _e600 = alongW;
        let _e602 = alongW;
        let _e603 = alongW;
        slope = (dot(_e599, _e600) / dot(_e602, _e603));
        let _e608 = m[3][2u];
        let _e609 = slope;
        let _e612 = m[3][3u];
        start_1 = (_e608 - (_e609 * _e612));
        let _e616 = clip_3[3u];
        let _e617 = start_1;
        let _e618 = storedDepth;
        let _e619 = slope;
        gap_3 = (vec4(_e616) - (vec4(_e617) / min((_e618 - vec4(_e619)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e628 = gap_3[0u];
        param_121 = _e628;
        let _e629 = pastOccluder_u0028_f1_u003b((&param_121));
        a_4 = _e629;
        let _e631 = gap_3[1u];
        param_122 = _e631;
        let _e632 = pastOccluder_u0028_f1_u003b((&param_122));
        b_2 = _e632;
        let _e634 = gap_3[2u];
        param_123 = _e634;
        let _e635 = pastOccluder_u0028_f1_u003b((&param_123));
        c_7 = _e635;
        let _e637 = gap_3[3u];
        param_124 = _e637;
        let _e638 = pastOccluder_u0028_f1_u003b((&param_124));
        d_7 = _e638;
    } else {
        let _e639 = z;
        let _e641 = storedDepth[0u];
        a_4 = step(_e639, _e641);
        let _e643 = z;
        let _e645 = storedDepth[1u];
        b_2 = step(_e643, _e645);
        let _e647 = z;
        let _e649 = storedDepth[2u];
        c_7 = step(_e647, _e649);
        let _e651 = z;
        let _e653 = storedDepth[3u];
        d_7 = step(_e651, _e653);
    }
    let _e655 = a_4;
    let _e656 = b_2;
    let _e658 = f_4[0u];
    let _e660 = c_7;
    let _e661 = d_7;
    let _e663 = f_4[0u];
    let _e666 = f_4[1u];
    let _e668 = (*setting);
    return mix(mix(mix(_e655, _e656, _e658), mix(_e660, _e661, _e663), _e666), 1f, fract(_e668));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_5: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_18: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e362 = (*v_6);
    let _e363 = (*l_2);
    param_125 = (_e362 + _e363);
    let _e365 = (*n_10);
    param_126 = _e365;
    let _e366 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    h_4 = _e366;
    let _e367 = (*n_10);
    let _e368 = (*l_2);
    nl_2 = clamp(dot(_e367, _e368), 0f, 1f);
    let _e371 = (*n_10);
    let _e372 = (*v_6);
    nv_2 = clamp(dot(_e371, _e372), 0f, 1f);
    let _e375 = (*n_10);
    let _e376 = h_4;
    nh_1 = clamp(dot(_e375, _e376), 0f, 1f);
    let _e379 = (*v_6);
    let _e380 = h_4;
    vh_1 = clamp(dot(_e379, _e380), 0f, 1f);
    let _e383 = (*roughness_5);
    let _e384 = (*roughness_5);
    alpha = (_e383 * _e384);
    let _e386 = alpha;
    let _e387 = alpha;
    a2_1 = (_e386 * _e387);
    let _e389 = nh_1;
    let _e390 = nh_1;
    let _e393 = a2_1;
    let _e394 = nh_1;
    let _e396 = nh_1;
    f_5 = ((1f - (_e389 * _e390)) + ((_e393 * _e394) * _e396));
    let _e399 = a2_1;
    let _e400 = f_5;
    let _e402 = f_5;
    distribution = (_e399 / ((3.1415927f * _e400) * _e402));
    let _e405 = nl_2;
    let _e406 = nv_2;
    let _e407 = nv_2;
    let _e409 = a2_1;
    let _e412 = a2_1;
    let _e416 = nv_2;
    let _e417 = nl_2;
    let _e418 = nl_2;
    let _e420 = a2_1;
    let _e423 = a2_1;
    smith_1 = ((_e405 * sqrt((((_e406 * _e407) * (1f - _e409)) + _e412))) + (_e416 * sqrt((((_e417 * _e418) * (1f - _e420)) + _e423))));
    let _e428 = smith_1;
    if (_e428 > 0f) {
        let _e430 = (*highlight_1);
        let _e431 = distribution;
        let _e433 = smith_1;
        local_18 = ((_e430 * _e431) * (0.5f / _e433));
    } else {
        local_18 = 0f;
    }
    let _e436 = local_18;
    specular = _e436;
    let _e437 = vh_1;
    schlick_1 = pow((1f - _e437), 5f);
    let _e440 = (*base_4);
    let _e443 = specular;
    let _e445 = schlick_1;
    dielectric = mix((_e440 / vec3(3.1415927f)), vec3(_e443), vec3((0.04f + (0.96f * _e445))));
    let _e450 = (*base_4);
    let _e451 = schlick_1;
    let _e454 = specular;
    metal = (mix(_e450, vec3<f32>(1f, 1f, 1f), vec3(_e451)) * _e454);
    let _e456 = nl_2;
    let _e458 = dielectric;
    let _e459 = metal;
    let _e460 = (*metallic_3);
    return (mix(_e458, _e459, vec3(_e460)) * (3.1415927f * _e456));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e342 = (*scatter)[0u];
    let _e344 = (*scatter)[1u];
    let _e346 = (*scatter)[2u];
    mostScatter = max(_e342, max(_e344, _e346));
    let _e349 = (*shadow_1);
    let _e352 = mostScatter;
    let _e353 = (*scatter);
    return pow(vec3(max(_e349, 0.00001f)), clamp((vec3(_e352) / max(_e353, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: f32;
    var param_132: f32;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;

    let _e360 = (*v_7);
    let _e361 = (*l_3);
    param_127 = (_e360 + _e361);
    let _e363 = (*n_11);
    param_128 = _e363;
    let _e364 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    h_5 = _e364;
    let _e365 = (*n_11);
    let _e366 = (*l_3);
    let _e369 = (*smoothNormal);
    let _e370 = (*l_3);
    let _e373 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e365, _e366)), vec3(dot(_e369, _e370)), min((_e373 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e377 = facing_1;
    let _e378 = (*scatter_1);
    let _e380 = (*scatter_1);
    wrapLight = clamp(((_e377 + _e378) / (vec3(1f) + _e380)), vec3(0f), vec3(1f));
    let _e387 = wrapLight;
    let _e389 = (*scatter_1);
    let _e393 = (*scatter_1);
    let _e397 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e387, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e389)) * (vec3(2f) + _e393)) / (vec3(2f) + (_e397 * 2f)));
    let _e402 = (*v_7);
    let _e403 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e402, _e403), 0f, 1f)), 5f)));
    let _e410 = (*base_5);
    let _e411 = fresnel;
    let _e414 = wrapDiffuse;
    param_129 = vec3<f32>(0f, 0f, 0f);
    param_130 = 0f;
    let _e416 = (*roughness_6);
    param_131 = _e416;
    let _e417 = (*highlight_2);
    param_132 = _e417;
    let _e418 = (*n_11);
    param_133 = _e418;
    let _e419 = (*v_7);
    param_134 = _e419;
    let _e420 = (*l_3);
    param_135 = _e420;
    let _e421 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131), (&param_132), (&param_133), (&param_134), (&param_135));
    return (((_e410 * (1f - _e411)) * _e414) + _e421);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e340 = (*width_1);
    let _e342 = (*offset);
    let _e344 = (*offset);
    let _e346 = (*width_1);
    let _e347 = (*width_1);
    return ((0.3989423f / _e340) * exp((((-0.5f * _e342) * _e344) / (_e346 * _e347))));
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
    var param_136: f32;
    var param_137: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_138: f32;
    var param_139: f32;
    var edge_2: f32;
    var param_140: f32;
    var param_141: f32;
    var facing_2: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e374 = (*t_2);
    let _e375 = (*l_4);
    sinL = clamp(dot(_e374, _e375), -1f, 1f);
    let _e378 = (*t_2);
    let _e379 = (*v_8);
    sinV = clamp(dot(_e378, _e379), -1f, 1f);
    let _e382 = sinV;
    let _e384 = sinL;
    cosD = cos((0.5f * abs((asin(_e382) - asin(_e384)))));
    let _e390 = (*l_4);
    let _e391 = sinL;
    let _e392 = (*t_2);
    lAcross = (_e390 - (_e392 * _e391));
    let _e395 = (*v_8);
    let _e396 = sinV;
    let _e397 = (*t_2);
    vAcross = (_e395 - (_e397 * _e396));
    let _e400 = lAcross;
    let _e401 = vAcross;
    let _e403 = lAcross;
    let _e404 = lAcross;
    let _e406 = vAcross;
    let _e407 = vAcross;
    cosPhi = (dot(_e400, _e401) * inverseSqrt(((dot(_e403, _e404) * dot(_e406, _e407)) + 0.000001f)));
    let _e413 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e413)), 0f, 1f));
    let _e418 = (*roughness_7);
    let _e419 = (*roughness_7);
    width_2 = max((_e418 * _e419), 0.03f);
    let _e424 = unnamed.drawFiber[1u];
    scaleLean = _e424;
    let _e425 = sinL;
    let _e426 = sinV;
    sinSum = (_e425 + _e426);
    let _e428 = (*v_8);
    let _e429 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e428, _e429))), 0f, 1f))), 5f);
    let _e437 = (*base_6);
    hairPigment = clamp(_e437, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e439 = (*highlight_3);
    let _e440 = sinSum;
    let _e441 = scaleLean;
    let _e444 = width_2;
    param_136 = _e444;
    param_137 = (_e440 + (2f * _e441));
    let _e445 = strandLobe_u0028_f1_u003b_f1_u003b((&param_136), (&param_137));
    let _e448 = cosHalf;
    let _e450 = grazeWeight;
    light_6 = vec3(((((_e439 * _e445) * 0.25f) * _e448) * (0.0465f + (0.9535f * _e450))));
    let _e455 = cosD;
    let _e457 = cosD;
    bentIndex = ((1.19f / _e455) + (0.36f * _e457));
    let _e460 = cosPhi;
    let _e463 = bentIndex;
    let _e466 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e460)) / _e463)) * _e466);
    let _e468 = cosD;
    let _e469 = h_6;
    let _e470 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e468 * sqrt(clamp((1f - (_e469 * _e470)), 0f, 1f)))), 5f))));
    let _e481 = hairPigment;
    let _e482 = h_6;
    let _e483 = h_6;
    let _e485 = bentIndex;
    let _e486 = bentIndex;
    let _e493 = cosD;
    passOnce = pow(_e481, vec3(((0.5f * sqrt(clamp((1f - ((_e482 * _e483) / (_e485 * _e486))), 0f, 1f))) / _e493)));
    let _e499 = unnamed.drawFiber[0u];
    let _e500 = width_2;
    let _e502 = sinSum;
    let _e503 = scaleLean;
    param_138 = (0.5f * _e500);
    param_139 = (_e502 - _e503);
    let _e505 = strandLobe_u0028_f1_u003b_f1_u003b((&param_138), (&param_139));
    let _e507 = cosPhi;
    let _e512 = passIn;
    let _e514 = passIn;
    let _e516 = passOnce;
    let _e518 = light_6;
    light_6 = (_e518 + (_e516 * ((((_e499 * _e505) * exp(((-3.65f * _e507) - 3.98f))) * _e512) * _e514)));
    let _e520 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e520)), 5f))));
    let _e527 = (*highlight_3);
    let _e528 = width_2;
    let _e530 = sinSum;
    let _e531 = scaleLean;
    param_140 = (2f * _e528);
    param_141 = (_e530 - (4f * _e531));
    let _e534 = strandLobe_u0028_f1_u003b_f1_u003b((&param_140), (&param_141));
    let _e536 = cosPhi;
    let _e541 = edge_2;
    let _e543 = edge_2;
    let _e545 = edge_2;
    let _e548 = hairPigment;
    let _e549 = cosD;
    let _e554 = light_6;
    light_6 = (_e554 + (pow(_e548, vec3((0.8f / _e549))) * (((((_e527 * _e534) * exp(((17f * _e536) - 16.78f))) * _e541) * _e543) * (1f - _e545))));
    let _e556 = vAcross;
    param_142 = _e556;
    let _e557 = (*v_8);
    param_143 = _e557;
    let _e558 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_142), (&param_143));
    facing_2 = _e558;
    let _e559 = facing_2;
    let _e560 = (*l_4);
    wrapLight_1 = clamp(((dot(_e559, _e560) + 1f) * 0.25f), 0f, 1f);
    let _e565 = hairPigment;
    pigmentLuma = max(dot(_e565, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e568 = hairPigment;
    let _e570 = wrapLight_1;
    let _e574 = hairPigment;
    let _e575 = pigmentLuma;
    let _e578 = (*shadow_2);
    let _e583 = light_6;
    light_6 = (_e583 + (((sqrt(_e568) * _e570) / vec3(3.1415927f)) * pow((_e574 / vec3(_e575)), vec3((1f - _e578)))));
    let _e585 = light_6;
    return (max(_e585, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_3: f32;
    var size_4: f32;
    var radius: f32;
    var m_1: mat4x4<f32>;
    var c_8: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_5: vec2<f32>;
    var det: f32;
    var slope_1: vec2<f32>;
    var local_19: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_9: f32;
    var lightEnters_1: bool;
    var offset_1: vec2<f32>;
    var q_2: vec2<f32>;
    var plane: f32;
    var d_8: f32;
    var local_20: f32;
    var param_144: f32;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_1: f32;
    var d_9: f32;
    var local_21: f32;
    var param_145: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_2: f32;
    var d_10: f32;
    var local_22: f32;
    var param_146: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_3: f32;
    var d_11: f32;
    var local_23: f32;
    var param_147: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_4: f32;
    var d_12: f32;
    var local_24: f32;
    var param_148: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_5: f32;
    var d_13: f32;
    var local_25: f32;
    var param_149: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_6: f32;
    var d_14: f32;
    var local_26: f32;
    var param_150: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_7: f32;
    var d_15: f32;
    var local_27: f32;
    var param_151: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_8: f32;
    var d_16: f32;
    var local_28: f32;
    var param_152: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_9: f32;
    var d_17: f32;
    var local_29: f32;
    var param_153: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_10: f32;
    var d_18: f32;
    var local_30: f32;
    var param_154: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_11: f32;
    var d_19: f32;
    var local_31: f32;
    var param_155: f32;

    let _e435 = (*i_5);
    let _e438 = unnamed_1.cascadeTexels[_e435];
    texel_2 = _e438;
    let _e441 = unnamed_1.cascadeView[3u];
    count_3 = _e441;
    let _e442 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e442).y);
    let _e448 = unnamed_1.cascadeSettings[1u];
    let _e449 = texel_2;
    let _e450 = size_4;
    let _e453 = size_4;
    radius = max((_e448 / (_e449 * _e450)), (1.5f / _e453));
    let _e456 = (*i_5);
    let _e459 = unnamed_1.cascadeMatrices[_e456];
    m_1 = _e459;
    let _e460 = m_1;
    let _e461 = (*p_6);
    let _e462 = (*n_12);
    let _e463 = texel_2;
    let _e466 = (_e461 + (_e462 * (1.4f * _e463)));
    c_8 = (_e460 * vec4<f32>(_e466.x, _e466.y, _e466.z, 1f));
    let _e472 = m_1;
    let _e473 = (*dpdx_);
    ex = (_e472 * vec4<f32>(_e473.x, _e473.y, _e473.z, 0f)).xyz;
    let _e480 = m_1;
    let _e481 = (*dpdy_);
    ey = (_e480 * vec4<f32>(_e481.x, _e481.y, _e481.z, 0f)).xyz;
    let _e488 = ex;
    ux = (_e488.xy * 0.5f);
    let _e491 = ey;
    uy = (_e491.xy * 0.5f);
    let _e494 = c_8;
    uv_5 = ((_e494.xy * 0.5f) + vec2(0.5f));
    let _e500 = uv_5[1u];
    uv_5[1u] = (1f - _e500);
    let _e504 = ux[1u];
    ux[1u] = -(_e504);
    let _e508 = uy[1u];
    uy[1u] = -(_e508);
    let _e512 = ux[0u];
    let _e514 = uy[1u];
    let _e517 = ux[1u];
    let _e519 = uy[0u];
    det = ((_e512 * _e514) - (_e517 * _e519));
    let _e522 = det;
    if (abs(_e522) > 0.00000000000001f) {
        let _e526 = ex[2u];
        let _e528 = uy[1u];
        let _e531 = ey[2u];
        let _e533 = ux[1u];
        let _e537 = ey[2u];
        let _e539 = ux[0u];
        let _e542 = ex[2u];
        let _e544 = uy[0u];
        let _e548 = det;
        local_19 = (vec2<f32>(((_e526 * _e528) - (_e531 * _e533)), ((_e537 * _e539) - (_e542 * _e544))) / vec2(_e548));
    } else {
        local_19 = vec2<f32>(0f, 0f);
    }
    let _e551 = local_19;
    slope_1 = _e551;
    let _e552 = radius;
    let _e554 = texel_2;
    let _e556 = size_4;
    let _e558 = (*i_5);
    let _e561 = unnamed_1.cascadeDepths[_e558];
    limit_1 = ((((4f * _e552) * _e554) * _e556) / _e561);
    let _e564 = c_8[2u];
    let _e565 = texel_2;
    let _e567 = (*i_5);
    let _e570 = unnamed_1.cascadeDepths[_e567];
    let _e573 = slope_1;
    let _e575 = size_4;
    let _e577 = limit_1;
    z_1 = ((_e564 - ((0.6f * _e565) / _e570)) - min((length(_e573) / _e575), _e577));
    let _e580 = size_4;
    lo_4 = vec2((0.5f / _e580));
    let _e583 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e583);
    v_9 = 0f;
    let _e585 = entersSurface_u0028_();
    lightEnters_1 = _e585;
    let _e586 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e586);
    let _e588 = uv_5;
    let _e589 = offset_1;
    let _e591 = lo_4;
    let _e592 = hi_4;
    q_2 = clamp((_e588 + _e589), _e591, _e592);
    let _e594 = z_1;
    let _e595 = slope_1;
    let _e596 = offset_1;
    let _e598 = limit_1;
    let _e600 = limit_1;
    plane = (_e594 + clamp(dot(_e595, _e596), -(_e598), _e600));
    let _e603 = (*i_5);
    let _e606 = q_2[0u];
    let _e608 = count_3;
    let _e611 = q_2[1u];
    let _e613 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e603) + _e606) / _e608), _e611), 0f);
    d_8 = _e613.x;
    let _e615 = lightEnters_1;
    if _e615 {
        let _e616 = plane;
        let _e617 = d_8;
        let _e619 = (*i_5);
        let _e622 = unnamed_1.cascadeDepths[_e619];
        param_144 = ((_e616 - _e617) * _e622);
        let _e624 = pastOccluder_u0028_f1_u003b((&param_144));
        local_20 = _e624;
    } else {
        let _e625 = plane;
        let _e626 = d_8;
        local_20 = step(_e625, _e626);
    }
    let _e628 = local_20;
    let _e629 = v_9;
    v_9 = (_e629 + _e628);
    let _e631 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e631);
    let _e633 = uv_5;
    let _e634 = offset_2;
    let _e636 = lo_4;
    let _e637 = hi_4;
    q_3 = clamp((_e633 + _e634), _e636, _e637);
    let _e639 = z_1;
    let _e640 = slope_1;
    let _e641 = offset_2;
    let _e643 = limit_1;
    let _e645 = limit_1;
    plane_1 = (_e639 + clamp(dot(_e640, _e641), -(_e643), _e645));
    let _e648 = (*i_5);
    let _e651 = q_3[0u];
    let _e653 = count_3;
    let _e656 = q_3[1u];
    let _e658 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e648) + _e651) / _e653), _e656), 0f);
    d_9 = _e658.x;
    let _e660 = lightEnters_1;
    if _e660 {
        let _e661 = plane_1;
        let _e662 = d_9;
        let _e664 = (*i_5);
        let _e667 = unnamed_1.cascadeDepths[_e664];
        param_145 = ((_e661 - _e662) * _e667);
        let _e669 = pastOccluder_u0028_f1_u003b((&param_145));
        local_21 = _e669;
    } else {
        let _e670 = plane_1;
        let _e671 = d_9;
        local_21 = step(_e670, _e671);
    }
    let _e673 = local_21;
    let _e674 = v_9;
    v_9 = (_e674 + _e673);
    let _e676 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e676);
    let _e678 = uv_5;
    let _e679 = offset_3;
    let _e681 = lo_4;
    let _e682 = hi_4;
    q_4 = clamp((_e678 + _e679), _e681, _e682);
    let _e684 = z_1;
    let _e685 = slope_1;
    let _e686 = offset_3;
    let _e688 = limit_1;
    let _e690 = limit_1;
    plane_2 = (_e684 + clamp(dot(_e685, _e686), -(_e688), _e690));
    let _e693 = (*i_5);
    let _e696 = q_4[0u];
    let _e698 = count_3;
    let _e701 = q_4[1u];
    let _e703 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e693) + _e696) / _e698), _e701), 0f);
    d_10 = _e703.x;
    let _e705 = lightEnters_1;
    if _e705 {
        let _e706 = plane_2;
        let _e707 = d_10;
        let _e709 = (*i_5);
        let _e712 = unnamed_1.cascadeDepths[_e709];
        param_146 = ((_e706 - _e707) * _e712);
        let _e714 = pastOccluder_u0028_f1_u003b((&param_146));
        local_22 = _e714;
    } else {
        let _e715 = plane_2;
        let _e716 = d_10;
        local_22 = step(_e715, _e716);
    }
    let _e718 = local_22;
    let _e719 = v_9;
    v_9 = (_e719 + _e718);
    let _e721 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e721);
    let _e723 = uv_5;
    let _e724 = offset_4;
    let _e726 = lo_4;
    let _e727 = hi_4;
    q_5 = clamp((_e723 + _e724), _e726, _e727);
    let _e729 = z_1;
    let _e730 = slope_1;
    let _e731 = offset_4;
    let _e733 = limit_1;
    let _e735 = limit_1;
    plane_3 = (_e729 + clamp(dot(_e730, _e731), -(_e733), _e735));
    let _e738 = (*i_5);
    let _e741 = q_5[0u];
    let _e743 = count_3;
    let _e746 = q_5[1u];
    let _e748 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e738) + _e741) / _e743), _e746), 0f);
    d_11 = _e748.x;
    let _e750 = lightEnters_1;
    if _e750 {
        let _e751 = plane_3;
        let _e752 = d_11;
        let _e754 = (*i_5);
        let _e757 = unnamed_1.cascadeDepths[_e754];
        param_147 = ((_e751 - _e752) * _e757);
        let _e759 = pastOccluder_u0028_f1_u003b((&param_147));
        local_23 = _e759;
    } else {
        let _e760 = plane_3;
        let _e761 = d_11;
        local_23 = step(_e760, _e761);
    }
    let _e763 = local_23;
    let _e764 = v_9;
    v_9 = (_e764 + _e763);
    let _e766 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e766);
    let _e768 = uv_5;
    let _e769 = offset_5;
    let _e771 = lo_4;
    let _e772 = hi_4;
    q_6 = clamp((_e768 + _e769), _e771, _e772);
    let _e774 = z_1;
    let _e775 = slope_1;
    let _e776 = offset_5;
    let _e778 = limit_1;
    let _e780 = limit_1;
    plane_4 = (_e774 + clamp(dot(_e775, _e776), -(_e778), _e780));
    let _e783 = (*i_5);
    let _e786 = q_6[0u];
    let _e788 = count_3;
    let _e791 = q_6[1u];
    let _e793 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e783) + _e786) / _e788), _e791), 0f);
    d_12 = _e793.x;
    let _e795 = lightEnters_1;
    if _e795 {
        let _e796 = plane_4;
        let _e797 = d_12;
        let _e799 = (*i_5);
        let _e802 = unnamed_1.cascadeDepths[_e799];
        param_148 = ((_e796 - _e797) * _e802);
        let _e804 = pastOccluder_u0028_f1_u003b((&param_148));
        local_24 = _e804;
    } else {
        let _e805 = plane_4;
        let _e806 = d_12;
        local_24 = step(_e805, _e806);
    }
    let _e808 = local_24;
    let _e809 = v_9;
    v_9 = (_e809 + _e808);
    let _e811 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e811);
    let _e813 = uv_5;
    let _e814 = offset_6;
    let _e816 = lo_4;
    let _e817 = hi_4;
    q_7 = clamp((_e813 + _e814), _e816, _e817);
    let _e819 = z_1;
    let _e820 = slope_1;
    let _e821 = offset_6;
    let _e823 = limit_1;
    let _e825 = limit_1;
    plane_5 = (_e819 + clamp(dot(_e820, _e821), -(_e823), _e825));
    let _e828 = (*i_5);
    let _e831 = q_7[0u];
    let _e833 = count_3;
    let _e836 = q_7[1u];
    let _e838 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e828) + _e831) / _e833), _e836), 0f);
    d_13 = _e838.x;
    let _e840 = lightEnters_1;
    if _e840 {
        let _e841 = plane_5;
        let _e842 = d_13;
        let _e844 = (*i_5);
        let _e847 = unnamed_1.cascadeDepths[_e844];
        param_149 = ((_e841 - _e842) * _e847);
        let _e849 = pastOccluder_u0028_f1_u003b((&param_149));
        local_25 = _e849;
    } else {
        let _e850 = plane_5;
        let _e851 = d_13;
        local_25 = step(_e850, _e851);
    }
    let _e853 = local_25;
    let _e854 = v_9;
    v_9 = (_e854 + _e853);
    let _e856 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e856);
    let _e858 = uv_5;
    let _e859 = offset_7;
    let _e861 = lo_4;
    let _e862 = hi_4;
    q_8 = clamp((_e858 + _e859), _e861, _e862);
    let _e864 = z_1;
    let _e865 = slope_1;
    let _e866 = offset_7;
    let _e868 = limit_1;
    let _e870 = limit_1;
    plane_6 = (_e864 + clamp(dot(_e865, _e866), -(_e868), _e870));
    let _e873 = (*i_5);
    let _e876 = q_8[0u];
    let _e878 = count_3;
    let _e881 = q_8[1u];
    let _e883 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e873) + _e876) / _e878), _e881), 0f);
    d_14 = _e883.x;
    let _e885 = lightEnters_1;
    if _e885 {
        let _e886 = plane_6;
        let _e887 = d_14;
        let _e889 = (*i_5);
        let _e892 = unnamed_1.cascadeDepths[_e889];
        param_150 = ((_e886 - _e887) * _e892);
        let _e894 = pastOccluder_u0028_f1_u003b((&param_150));
        local_26 = _e894;
    } else {
        let _e895 = plane_6;
        let _e896 = d_14;
        local_26 = step(_e895, _e896);
    }
    let _e898 = local_26;
    let _e899 = v_9;
    v_9 = (_e899 + _e898);
    let _e901 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e901);
    let _e903 = uv_5;
    let _e904 = offset_8;
    let _e906 = lo_4;
    let _e907 = hi_4;
    q_9 = clamp((_e903 + _e904), _e906, _e907);
    let _e909 = z_1;
    let _e910 = slope_1;
    let _e911 = offset_8;
    let _e913 = limit_1;
    let _e915 = limit_1;
    plane_7 = (_e909 + clamp(dot(_e910, _e911), -(_e913), _e915));
    let _e918 = (*i_5);
    let _e921 = q_9[0u];
    let _e923 = count_3;
    let _e926 = q_9[1u];
    let _e928 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e918) + _e921) / _e923), _e926), 0f);
    d_15 = _e928.x;
    let _e930 = lightEnters_1;
    if _e930 {
        let _e931 = plane_7;
        let _e932 = d_15;
        let _e934 = (*i_5);
        let _e937 = unnamed_1.cascadeDepths[_e934];
        param_151 = ((_e931 - _e932) * _e937);
        let _e939 = pastOccluder_u0028_f1_u003b((&param_151));
        local_27 = _e939;
    } else {
        let _e940 = plane_7;
        let _e941 = d_15;
        local_27 = step(_e940, _e941);
    }
    let _e943 = local_27;
    let _e944 = v_9;
    v_9 = (_e944 + _e943);
    let _e946 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e946);
    let _e948 = uv_5;
    let _e949 = offset_9;
    let _e951 = lo_4;
    let _e952 = hi_4;
    q_10 = clamp((_e948 + _e949), _e951, _e952);
    let _e954 = z_1;
    let _e955 = slope_1;
    let _e956 = offset_9;
    let _e958 = limit_1;
    let _e960 = limit_1;
    plane_8 = (_e954 + clamp(dot(_e955, _e956), -(_e958), _e960));
    let _e963 = (*i_5);
    let _e966 = q_10[0u];
    let _e968 = count_3;
    let _e971 = q_10[1u];
    let _e973 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e963) + _e966) / _e968), _e971), 0f);
    d_16 = _e973.x;
    let _e975 = lightEnters_1;
    if _e975 {
        let _e976 = plane_8;
        let _e977 = d_16;
        let _e979 = (*i_5);
        let _e982 = unnamed_1.cascadeDepths[_e979];
        param_152 = ((_e976 - _e977) * _e982);
        let _e984 = pastOccluder_u0028_f1_u003b((&param_152));
        local_28 = _e984;
    } else {
        let _e985 = plane_8;
        let _e986 = d_16;
        local_28 = step(_e985, _e986);
    }
    let _e988 = local_28;
    let _e989 = v_9;
    v_9 = (_e989 + _e988);
    let _e991 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e991);
    let _e993 = uv_5;
    let _e994 = offset_10;
    let _e996 = lo_4;
    let _e997 = hi_4;
    q_11 = clamp((_e993 + _e994), _e996, _e997);
    let _e999 = z_1;
    let _e1000 = slope_1;
    let _e1001 = offset_10;
    let _e1003 = limit_1;
    let _e1005 = limit_1;
    plane_9 = (_e999 + clamp(dot(_e1000, _e1001), -(_e1003), _e1005));
    let _e1008 = (*i_5);
    let _e1011 = q_11[0u];
    let _e1013 = count_3;
    let _e1016 = q_11[1u];
    let _e1018 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1008) + _e1011) / _e1013), _e1016), 0f);
    d_17 = _e1018.x;
    let _e1020 = lightEnters_1;
    if _e1020 {
        let _e1021 = plane_9;
        let _e1022 = d_17;
        let _e1024 = (*i_5);
        let _e1027 = unnamed_1.cascadeDepths[_e1024];
        param_153 = ((_e1021 - _e1022) * _e1027);
        let _e1029 = pastOccluder_u0028_f1_u003b((&param_153));
        local_29 = _e1029;
    } else {
        let _e1030 = plane_9;
        let _e1031 = d_17;
        local_29 = step(_e1030, _e1031);
    }
    let _e1033 = local_29;
    let _e1034 = v_9;
    v_9 = (_e1034 + _e1033);
    let _e1036 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1036);
    let _e1038 = uv_5;
    let _e1039 = offset_11;
    let _e1041 = lo_4;
    let _e1042 = hi_4;
    q_12 = clamp((_e1038 + _e1039), _e1041, _e1042);
    let _e1044 = z_1;
    let _e1045 = slope_1;
    let _e1046 = offset_11;
    let _e1048 = limit_1;
    let _e1050 = limit_1;
    plane_10 = (_e1044 + clamp(dot(_e1045, _e1046), -(_e1048), _e1050));
    let _e1053 = (*i_5);
    let _e1056 = q_12[0u];
    let _e1058 = count_3;
    let _e1061 = q_12[1u];
    let _e1063 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1053) + _e1056) / _e1058), _e1061), 0f);
    d_18 = _e1063.x;
    let _e1065 = lightEnters_1;
    if _e1065 {
        let _e1066 = plane_10;
        let _e1067 = d_18;
        let _e1069 = (*i_5);
        let _e1072 = unnamed_1.cascadeDepths[_e1069];
        param_154 = ((_e1066 - _e1067) * _e1072);
        let _e1074 = pastOccluder_u0028_f1_u003b((&param_154));
        local_30 = _e1074;
    } else {
        let _e1075 = plane_10;
        let _e1076 = d_18;
        local_30 = step(_e1075, _e1076);
    }
    let _e1078 = local_30;
    let _e1079 = v_9;
    v_9 = (_e1079 + _e1078);
    let _e1081 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1081);
    let _e1083 = uv_5;
    let _e1084 = offset_12;
    let _e1086 = lo_4;
    let _e1087 = hi_4;
    q_13 = clamp((_e1083 + _e1084), _e1086, _e1087);
    let _e1089 = z_1;
    let _e1090 = slope_1;
    let _e1091 = offset_12;
    let _e1093 = limit_1;
    let _e1095 = limit_1;
    plane_11 = (_e1089 + clamp(dot(_e1090, _e1091), -(_e1093), _e1095));
    let _e1098 = (*i_5);
    let _e1101 = q_13[0u];
    let _e1103 = count_3;
    let _e1106 = q_13[1u];
    let _e1108 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1098) + _e1101) / _e1103), _e1106), 0f);
    d_19 = _e1108.x;
    let _e1110 = lightEnters_1;
    if _e1110 {
        let _e1111 = plane_11;
        let _e1112 = d_19;
        let _e1114 = (*i_5);
        let _e1117 = unnamed_1.cascadeDepths[_e1114];
        param_155 = ((_e1111 - _e1112) * _e1117);
        let _e1119 = pastOccluder_u0028_f1_u003b((&param_155));
        local_31 = _e1119;
    } else {
        let _e1120 = plane_11;
        let _e1121 = d_19;
        local_31 = step(_e1120, _e1121);
    }
    let _e1123 = local_31;
    let _e1124 = v_9;
    v_9 = (_e1124 + _e1123);
    let _e1126 = v_9;
    return (_e1126 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_10: f32;
    var param_156: i32;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var band: f32;
    var f_6: f32;
    var local_32: f32;
    var local_33: f32;
    var param_161: i32;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;

    let _e362 = (*p_7);
    let _e364 = unnamed.camera;
    let _e368 = unnamed_1.cascadeView;
    depth = dot((_e362 - _e364.xyz), _e368.xyz);
    let _e373 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e373);
    let _e377 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e377;
    i_6 = 0i;
    loop {
        let _e378 = i_6;
        if (_e378 < 4i) {
            let _e380 = i_6;
            let _e381 = count_4;
            if (_e380 >= _e381) {
                break;
            }
            let _e383 = i_6;
            let _e386 = unnamed_1.cascadeSplits[_e383];
            split = _e386;
            let _e387 = depth;
            let _e388 = split;
            if (_e387 <= _e388) {
                let _e390 = i_6;
                param_156 = _e390;
                let _e391 = (*p_7);
                param_157 = _e391;
                let _e392 = (*n_13);
                param_158 = _e392;
                let _e393 = (*dpdx_1);
                param_159 = _e393;
                let _e394 = (*dpdy_1);
                param_160 = _e394;
                let _e395 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159), (&param_160));
                v_10 = _e395;
                let _e396 = split;
                let _e397 = previous_1;
                let _e401 = unnamed_1.cascadeSettings[0u];
                band = ((_e396 - _e397) * _e401);
                let _e403 = band;
                if (_e403 > 0f) {
                    let _e405 = split;
                    let _e406 = band;
                    let _e408 = split;
                    let _e409 = depth;
                    local_32 = smoothstep((_e405 - _e406), _e408, _e409);
                } else {
                    local_32 = 0f;
                }
                let _e411 = local_32;
                f_6 = _e411;
                let _e412 = f_6;
                if (_e412 > 0f) {
                    let _e414 = v_10;
                    let _e415 = i_6;
                    let _e417 = count_4;
                    if ((_e415 + 1i) < _e417) {
                        let _e419 = i_6;
                        param_161 = (_e419 + 1i);
                        let _e421 = (*p_7);
                        param_162 = _e421;
                        let _e422 = (*n_13);
                        param_163 = _e422;
                        let _e423 = (*dpdx_1);
                        param_164 = _e423;
                        let _e424 = (*dpdy_1);
                        param_165 = _e424;
                        let _e425 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
                        local_33 = _e425;
                    } else {
                        local_33 = 1f;
                    }
                    let _e426 = local_33;
                    let _e427 = f_6;
                    v_10 = mix(_e414, _e426, _e427);
                }
                let _e429 = v_10;
                return _e429;
            }
            let _e430 = split;
            previous_1 = _e430;
            continue;
        } else {
            break;
        }
        continuing {
            let _e431 = i_6;
            i_6 = (_e431 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_6: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_20: f32;
    var local_34: f32;
    var param_166: f32;

    let _e344 = (*uv_6);
    let _e345 = textureSample(shadowMapTexture, shadowMapSampler, _e344);
    d_20 = _e345.x;
    let _e347 = entersSurface_u0028_();
    if _e347 {
        let _e348 = (*z_2);
        let _e349 = d_20;
        let _e351 = (*range_1);
        param_166 = ((_e348 - _e349) * _e351);
        let _e353 = pastOccluder_u0028_f1_u003b((&param_166));
        local_34 = _e353;
    } else {
        let _e354 = (*z_2);
        let _e355 = d_20;
        local_34 = step(_e354, _e355);
    }
    let _e357 = local_34;
    return _e357;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_3: vec2<f32>;
    var fade_1: f32;
    var d_21: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_11: f32;
    var param_167: f32;
    var param_168: vec2<f32>;
    var param_169: f32;
    var a_5: vec2<f32>;
    var b_3: vec2<f32>;
    var param_170: f32;
    var param_171: vec2<f32>;
    var param_172: f32;
    var param_173: f32;
    var param_174: vec2<f32>;
    var param_175: f32;
    var param_176: f32;
    var param_177: vec2<f32>;
    var param_178: f32;
    var param_179: f32;
    var param_180: vec2<f32>;
    var param_181: f32;
    var phi_547_: bool;
    var phi_554_: bool;

    let _e362 = (*p_8);
    let _e364 = (*p_8);
    edge_3 = min(_e362.xy, (vec2(1f) - _e364.xy));
    let _e370 = edge_3[0u];
    let _e372 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e370, _e372));
    let _e375 = fade_1;
    let _e376 = (_e375 == 0f);
    phi_547_ = _e376;
    if !(_e376) {
        let _e379 = (*p_8)[2u];
        phi_547_ = (_e379 < 0f);
    }
    let _e382 = phi_547_;
    phi_554_ = _e382;
    if !(_e382) {
        let _e385 = (*p_8)[2u];
        phi_554_ = (_e385 > 1f);
    }
    let _e388 = phi_554_;
    if _e388 {
        return 1f;
    }
    let _e389 = textureDimensions(shadowMapTexture, 0i);
    d_21 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e389)));
    let _e395 = (*p_8)[2u];
    z_3 = (_e395 - 0.00024f);
    range_2 = 0f;
    let _e400 = unnamed.drawLightProjection[0][2u];
    let _e404 = unnamed.drawLightProjection[1][2u];
    let _e408 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e400, _e404, _e408)), 0.000001f));
    let _e413 = z_3;
    param_167 = _e413;
    let _e414 = (*p_8);
    param_168 = _e414.xy;
    let _e416 = range_2;
    param_169 = _e416;
    let _e417 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_167), (&param_168), (&param_169));
    v_11 = _e417;
    let _e418 = d_21;
    a_5 = (_e418 * vec2<f32>(0.53f, 1.23f));
    let _e420 = d_21;
    b_3 = (_e420 * vec2<f32>(1.23f, -0.53f));
    let _e422 = (*p_8);
    let _e424 = a_5;
    let _e426 = z_3;
    param_170 = _e426;
    param_171 = (_e422.xy + _e424);
    let _e427 = range_2;
    param_172 = _e427;
    let _e428 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_170), (&param_171), (&param_172));
    let _e429 = (*p_8);
    let _e431 = a_5;
    let _e433 = z_3;
    param_173 = _e433;
    param_174 = (_e429.xy - _e431);
    let _e434 = range_2;
    param_175 = _e434;
    let _e435 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_173), (&param_174), (&param_175));
    let _e437 = v_11;
    v_11 = (_e437 + (_e428 + _e435));
    let _e439 = (*p_8);
    let _e441 = b_3;
    let _e443 = z_3;
    param_176 = _e443;
    param_177 = (_e439.xy + _e441);
    let _e444 = range_2;
    param_178 = _e444;
    let _e445 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
    let _e446 = (*p_8);
    let _e448 = b_3;
    let _e450 = z_3;
    param_179 = _e450;
    param_180 = (_e446.xy - _e448);
    let _e451 = range_2;
    param_181 = _e451;
    let _e452 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_179), (&param_180), (&param_181));
    let _e454 = v_11;
    v_11 = (_e454 + (_e445 + _e452));
    let _e456 = v_11;
    let _e458 = fade_1;
    return mix(1f, (_e456 * 0.2f), _e458);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_6: vec3<f32>;

    let _e340 = (*p_9);
    a_6 = fract((_e340.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e344 = a_6;
    let _e345 = a_6;
    let _e350 = a_6;
    a_6 = (_e350 + vec3(dot(_e344, (_e345.yzx + vec3(33.33f)))));
    let _e354 = a_6[0u];
    let _e356 = a_6[1u];
    let _e359 = a_6[2u];
    return fract(((_e354 + _e356) * _e359));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_7: vec2<f32>;
    var param_182: vec2<f32>;
    var param_183: vec2<f32>;
    var param_184: vec2<f32>;
    var param_185: vec2<f32>;

    let _e345 = (*p_10);
    q_14 = floor(_e345);
    let _e347 = (*p_10);
    f_7 = fract(_e347);
    let _e349 = f_7;
    let _e350 = f_7;
    let _e352 = f_7;
    f_7 = ((_e349 * _e350) * (vec2(3f) - (_e352 * 2f)));
    let _e357 = q_14;
    param_182 = _e357;
    let _e358 = hash21_u0028_vf2_u003b((&param_182));
    let _e359 = q_14;
    param_183 = (_e359 + vec2<f32>(1f, 0f));
    let _e361 = hash21_u0028_vf2_u003b((&param_183));
    let _e363 = f_7[0u];
    let _e365 = q_14;
    param_184 = (_e365 + vec2<f32>(0f, 1f));
    let _e367 = hash21_u0028_vf2_u003b((&param_184));
    let _e368 = q_14;
    param_185 = (_e368 + vec2<f32>(1f, 1f));
    let _e370 = hash21_u0028_vf2_u003b((&param_185));
    let _e372 = f_7[0u];
    let _e375 = f_7[1u];
    return mix(mix(_e358, _e361, _e363), mix(_e367, _e370, _e372), _e375);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_14: f32;
    var param_186: vec2<f32>;
    var param_187: vec2<f32>;
    var param_188: vec2<f32>;

    let _e347 = (*xz);
    let _e348 = (*motion);
    let _e350 = (*time);
    let _e354 = (*motion)[2u];
    p_11 = ((_e347 - (_e348.xy * _e350)) / vec2(_e354));
    let _e357 = p_11;
    param_186 = _e357;
    let _e358 = noise2_u0028_vf2_u003b((&param_186));
    let _e360 = p_11;
    param_187 = ((_e360 * 2.03f) + vec2(7.1f));
    let _e364 = noise2_u0028_vf2_u003b((&param_187));
    let _e367 = p_11;
    param_188 = ((_e367 * 4.11f) + vec2(2.3f));
    let _e371 = noise2_u0028_vf2_u003b((&param_188));
    n_14 = (((0.5f * _e358) + (0.3f * _e364)) + (0.2f * _e371));
    let _e375 = (*layer_4)[2u];
    let _e379 = (*layer_4)[2u];
    let _e382 = n_14;
    return smoothstep(((1f - _e375) - 0.12f), ((1f - _e379) + 0.12f), _e382);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_189: vec2<f32>;
    var param_190: f32;
    var param_191: vec4<f32>;
    var param_192: vec4<f32>;
    var phi_2190_: bool;
    var phi_2197_: bool;
    var phi_2204_: bool;

    phi_2190_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e351 = (*layer_5)[1u];
        phi_2190_ = (_e351 <= 0f);
    }
    let _e354 = phi_2190_;
    phi_2197_ = _e354;
    if !(_e354) {
        let _e357 = (*motion_1)[3u];
        phi_2197_ = (_e357 <= 0f);
    }
    let _e360 = phi_2197_;
    phi_2204_ = _e360;
    if !(_e360) {
        let _e363 = (*l_5)[1u];
        phi_2204_ = (_e363 <= 0.01f);
    }
    let _e366 = phi_2204_;
    if _e366 {
        return 1f;
    }
    let _e368 = (*layer_5)[0u];
    let _e370 = (*layer_5)[1u];
    let _e374 = (*p_12)[1u];
    let _e377 = (*l_5)[1u];
    t_3 = (((_e368 + (0.5f * _e370)) - _e374) / _e377);
    let _e379 = t_3;
    if (_e379 <= 0f) {
        return 1f;
    }
    let _e381 = (*p_12);
    let _e383 = (*l_5);
    let _e385 = t_3;
    param_189 = (_e381.xz + (_e383.xz * _e385));
    let _e388 = (*time_1);
    param_190 = _e388;
    let _e389 = (*layer_5);
    param_191 = _e389;
    let _e390 = (*motion_1);
    param_192 = _e390;
    let _e391 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_189), (&param_190), (&param_191), (&param_192));
    let _e393 = (*layer_5)[3u];
    let _e396 = (*layer_5)[1u];
    let _e400 = (*l_5)[1u];
    depth_1 = ((((_e391 * _e393) * _e396) * 0.6f) / _e400);
    let _e402 = depth_1;
    let _e406 = (*motion_1)[3u];
    return mix(1f, exp(-(_e402)), _e406);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_15: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_6: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var clouds: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var param_198: vec4<f32>;
    var param_199: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var b_4: vec3<f32>;
    var local_35: vec3<f32>;
    var lightEnters_2: bool;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var mapped: f32;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var local_36: f32;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec2<f32>;
    var phi_2309_: bool;

    let _e384 = unnamed.sun;
    param_193 = _e384.xyz;
    param_194 = vec3<f32>(0f, 0f, 0f);
    let _e386 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_193), (&param_194));
    l_6 = _e386;
    let _e387 = world;
    param_195 = _e387;
    let _e388 = l_6;
    param_196 = _e388;
    let _e391 = unnamed.camera[3u];
    param_197 = _e391;
    let _e393 = unnamed_1.cloudLayer;
    param_198 = _e393;
    let _e395 = unnamed_1.cloudMotion;
    param_199 = _e395;
    let _e396 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_195), (&param_196), (&param_197), (&param_198), (&param_199));
    clouds = _e396;
    phi_2309_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e400 = unnamed_1.cascadeView[3u];
        phi_2309_ = (_e400 < 0.5f);
    }
    let _e403 = phi_2309_;
    if _e403 {
        let _e405 = unnamed.drawLightProjection;
        let _e406 = world;
        let _e407 = surfaceNormal;
        let _e409 = (_e406 + (_e407 * 0.022f));
        shadowCoord = (_e405 * vec4<f32>(_e409.x, _e409.y, _e409.z, 1f)).xyz;
        let _e416 = shadowCoord;
        let _e420 = ((_e416.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e420.x;
        shadowCoord[1u] = _e420.y;
        let _e425 = entersSurface_u0028_();
        if _e425 {
            let _e427 = unnamed.drawLightProjection;
            let _e428 = world;
            let _e429 = shadowOffset;
            let _e430 = (_e428 + _e429);
            param_200 = (((_e427 * vec4<f32>(_e430.x, _e430.y, _e430.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e439 = visibility_u0028_vf3_u003b((&param_200));
            let _e440 = clouds;
            return (_e439 * _e440);
        }
        let _e442 = (*through);
        if (_e442 > 0f) {
            let _e444 = shadowCoord;
            let _e446 = unnamed.drawLightProjection;
            let _e447 = l_6;
            let _e448 = (*through);
            let _e449 = (_e447 * _e448);
            param_201 = (_e444 + ((_e446 * vec4<f32>(_e449.x, _e449.y, _e449.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e458 = visibility_u0028_vf3_u003b((&param_201));
            let _e459 = clouds;
            return (_e458 * _e459);
        }
        let _e461 = shadowCoord;
        param_202 = _e461;
        let _e462 = visibility_u0028_vf3_u003b((&param_202));
        let _e463 = clouds;
        return (_e462 * _e463);
    }
    let _e465 = (*n_15);
    let _e466 = l_6;
    if (dot(_e465, _e466) < 0f) {
        let _e469 = (*n_15);
        local_35 = -(_e469);
    } else {
        let _e471 = (*n_15);
        local_35 = _e471;
    }
    let _e472 = local_35;
    b_4 = _e472;
    let _e473 = entersSurface_u0028_();
    lightEnters_2 = _e473;
    let _e474 = lightEnters_2;
    if _e474 {
        let _e475 = world;
        let _e476 = shadowOffset;
        param_203 = (_e475 + _e476);
        let _e478 = l_6;
        param_204 = _e478;
        let _e479 = (*dpdx_2);
        param_205 = _e479;
        let _e480 = (*dpdy_2);
        param_206 = _e480;
        let _e481 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_203), (&param_204), (&param_205), (&param_206));
        let _e482 = clouds;
        return (_e481 * _e482);
    }
    let _e484 = (*through);
    if (_e484 > 0f) {
        let _e486 = world;
        let _e487 = l_6;
        let _e488 = (*through);
        param_207 = (_e486 + (_e487 * _e488));
        let _e491 = b_4;
        param_208 = _e491;
        let _e492 = (*dpdx_2);
        param_209 = _e492;
        let _e493 = (*dpdy_2);
        param_210 = _e493;
        let _e494 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_207), (&param_208), (&param_209), (&param_210));
        let _e495 = clouds;
        return (_e494 * _e495);
    }
    let _e497 = world;
    param_211 = _e497;
    let _e498 = b_4;
    param_212 = _e498;
    let _e499 = (*dpdx_2);
    param_213 = _e499;
    let _e500 = (*dpdy_2);
    param_214 = _e500;
    let _e501 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214));
    let _e502 = clouds;
    return (_e501 * _e502);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_225: vec2<f32>;
    var center_1: vec2<f32>;
    var param_226: vec2<f32>;
    var age: f32;
    var d_22: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_37: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e354 = layer_6;
        if (_e354 < 2i) {
            let _e356 = (*xz_1);
            let _e358 = layer_6;
            let _e361 = layer_6;
            p_13 = ((_e356 * 3.1f) + vec2<f32>((f32(_e358) * 17.3f), (f32(_e361) * 7.9f)));
            let _e366 = p_13;
            cell_3 = floor(_e366);
            let _e368 = cell_3;
            let _e369 = layer_6;
            param_225 = (_e368 + vec2((f32(_e369) * 31f)));
            let _e374 = hash21_u0028_vf2_u003b((&param_225));
            seed = _e374;
            let _e375 = cell_3;
            let _e378 = seed;
            let _e379 = cell_3;
            param_226 = (_e379 + vec2(5.7f));
            let _e382 = hash21_u0028_vf2_u003b((&param_226));
            center_1 = ((_e375 + vec2(0.25f)) + (vec2<f32>(_e378, _e382) * 0.5f));
            let _e386 = (*time_2);
            let _e388 = seed;
            age = fract(((_e386 * 1.1f) + (_e388 * 7.3f)));
            let _e392 = p_13;
            let _e393 = center_1;
            d_22 = (_e392 - _e393);
            let _e395 = d_22;
            r_3 = length(_e395);
            let _e397 = r_3;
            let _e398 = age;
            ring = (_e397 - (_e398 * 0.45f));
            let _e401 = ring;
            let _e404 = ring;
            let _e406 = ring;
            let _e411 = age;
            wave = ((sin((_e401 * 42f)) * exp(((-(_e404) * _e406) * 160f))) * (1f - _e411));
            let _e414 = r_3;
            if (_e414 > 0.0001f) {
                let _e416 = d_22;
                let _e417 = r_3;
                let _e420 = wave;
                local_37 = ((_e416 / vec2(_e417)) * _e420);
            } else {
                local_37 = vec2<f32>(0f, 0f);
            }
            let _e422 = local_37;
            let _e423 = slope_2;
            slope_2 = (_e423 + _e422);
            continue;
        } else {
            break;
        }
        continuing {
            let _e425 = layer_6;
            layer_6 = (_e425 + 1i);
        }
    }
    let _e427 = slope_2;
    return (_e427 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_16: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_227: vec3<f32>;
    var cover_2: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: i32;
    var wet: f32;
    var snow: f32;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_234: vec2<f32>;
    var param_235: vec2<f32>;
    var param_236: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_38: vec2<f32>;
    var param_237: vec2<f32>;
    var param_238: f32;
    var level: f32;
    var lying: f32;
    var param_239: vec2<f32>;

    let _e372 = world;
    param_227 = _e372;
    let _e373 = shelterCover_u0028_vf3_u003b((&param_227));
    boxes = _e373;
    let _e374 = boxes;
    let _e375 = world;
    param_228 = _e375;
    let _e376 = (*geometric);
    param_229 = _e376;
    param_230 = 0i;
    let _e377 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_228), (&param_229), (&param_230));
    cover_2 = max(_e374, _e377);
    let _e382 = unnamed_1.weatherData[0i][0u];
    let _e386 = unnamed_1.weatherData[1i][0u];
    let _e387 = cover_2;
    wet = mix(_e382, _e386, _e387);
    snow = 0f;
    let _e392 = unnamed_1.weatherData[0i][2u];
    let _e396 = unnamed_1.weatherData[1i][1u];
    if ((_e392 + _e396) > 0f) {
        let _e402 = unnamed_1.weatherData[0i][2u];
        let _e406 = unnamed_1.weatherData[1i][1u];
        let _e407 = boxes;
        let _e408 = world;
        param_231 = _e408;
        let _e409 = (*geometric);
        param_232 = _e409;
        param_233 = 1i;
        let _e410 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_231), (&param_232), (&param_233));
        snow = mix(_e402, _e406, max(_e407, _e410));
    }
    let _e416 = unnamed_1.weatherData[0i][1u];
    let _e417 = cover_2;
    puddles = (_e416 * (1f - _e417));
    let _e423 = unnamed_1.weatherData[20i][3u];
    let _e424 = cover_2;
    rings = (_e423 * (1f - _e424));
    let _e428 = (*geometric)[1u];
    up = clamp(_e428, 0f, 1f);
    let _e430 = world;
    let _e435 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e430.xz / vec2(max(_e435, 0.001f)));
    let _e439 = xz_2;
    param_234 = _e439;
    let _e440 = noise2_u0028_vf2_u003b((&param_234));
    let _e442 = xz_2;
    param_235 = ((_e442 * 2.7f) + vec2(3.1f));
    let _e446 = noise2_u0028_vf2_u003b((&param_235));
    let _e449 = xz_2;
    param_236 = ((_e449 * 7.3f) + vec2(1.7f));
    let _e453 = noise2_u0028_vf2_u003b((&param_236));
    pattern = (((0.62f * _e440) + (0.26f * _e446)) + (0.12f * _e453));
    let _e456 = wet;
    if (_e456 > 0f) {
        let _e458 = wet;
        let _e459 = up;
        let _e463 = pattern;
        w_1 = ((_e458 * (0.45f + (0.55f * _e459))) * (0.85f + (0.3f * _e463)));
        let _e467 = w_1;
        w_1 = clamp(_e467, 0f, 1f);
        let _e469 = w_1;
        let _e471 = (*metallic_4);
        let _e475 = (*base_7);
        (*base_7) = (_e475 * (1f - ((0.5f * _e469) * (1f - _e471))));
        let _e477 = (*roughness_8);
        let _e478 = (*roughness_8);
        let _e480 = w_1;
        (*roughness_8) = mix(_e477, min(_e478, 0.12f), _e480);
    }
    let _e482 = puddles;
    let _e484 = up;
    if ((_e482 > 0f) && (_e484 > 0.9f)) {
        let _e487 = puddles;
        let _e490 = puddles;
        let _e493 = pattern;
        let _e496 = up;
        water = (smoothstep(((1f - _e487) - 0.04f), ((1f - _e490) + 0.04f), (1f - _e493)) * smoothstep(0.9f, 0.97f, _e496));
        let _e499 = water;
        let _e501 = (*metallic_4);
        let _e505 = (*base_7);
        (*base_7) = (_e505 * (1f - ((0.35f * _e499) * (1f - _e501))));
        let _e507 = (*metallic_4);
        let _e508 = water;
        (*metallic_4) = mix(_e507, 0f, _e508);
        let _e510 = (*roughness_8);
        let _e511 = water;
        (*roughness_8) = mix(_e510, 0.02f, _e511);
        let _e513 = (*ao_2);
        let _e514 = water;
        (*ao_2) = mix(_e513, 1f, _e514);
        let _e516 = rings;
        if (_e516 > 0f) {
            let _e518 = rings;
            let _e519 = world;
            param_237 = _e519.xz;
            let _e523 = unnamed.camera[3u];
            param_238 = _e523;
            let _e524 = ripples_u0028_vf2_u003b_f1_u003b((&param_237), (&param_238));
            local_38 = (_e524 * _e518);
        } else {
            local_38 = vec2<f32>(0f, 0f);
        }
        let _e526 = local_38;
        slope_3 = _e526;
        let _e527 = (*n_16);
        let _e529 = slope_3[0u];
        let _e532 = slope_3[1u];
        let _e536 = water;
        (*n_16) = normalize(mix(_e527, normalize(vec3<f32>(-(_e529), 1f, -(_e532))), vec3(_e536)));
    }
    let _e540 = snow;
    if (_e540 > 0f) {
        let _e542 = up;
        level = smoothstep(0.1f, 0.7f, _e542);
        let _e544 = level;
        let _e545 = snow;
        let _e548 = snow;
        let _e551 = pattern;
        let _e554 = world;
        param_239 = (_e554.xz * 9.1f);
        let _e557 = noise2_u0028_vf2_u003b((&param_239));
        lying = (_e544 * smoothstep(((1f - _e545) - 0.1f), ((1f - _e548) + 0.1f), ((1f - (0.5f * _e551)) - (0.5f * _e557))));
        let _e562 = lying;
        snowCover = _e562;
        let _e563 = (*base_7);
        let _e564 = lying;
        (*base_7) = mix(_e563, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e564));
        let _e567 = (*metallic_4);
        let _e568 = lying;
        (*metallic_4) = mix(_e567, 0f, _e568);
        let _e570 = (*roughness_8);
        let _e571 = lying;
        (*roughness_8) = mix(_e570, 0.7f, _e571);
        let _e573 = (*ao_2);
        let _e574 = lying;
        (*ao_2) = mix(_e573, 1f, _e574);
        let _e576 = (*n_16);
        let _e577 = (*geometric);
        let _e578 = lying;
        (*n_16) = normalize(mix(_e576, _e577, vec3(_e578)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;

    let _e345 = coord;
    let _e346 = dpdx(_e345);
    uvX = _e346;
    let _e347 = coord;
    let _e348 = dpdy(_e347);
    uvY = _e348;
    let _e350 = uvX[0u];
    let _e352 = uvY[1u];
    let _e355 = uvX[1u];
    let _e357 = uvY[0u];
    det_1 = ((_e350 * _e352) - (_e355 * _e357));
    let _e360 = (*dpdy_3);
    let _e362 = uvX[0u];
    let _e364 = (*dpdx_3);
    let _e366 = uvY[0u];
    let _e369 = det_1;
    param_240 = (((_e360 * _e362) - (_e364 * _e366)) * select(1f, -1f, (_e369 < 0f)));
    param_241 = vec3<f32>(0f, 1f, 0f);
    let _e373 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_240), (&param_241));
    return _e373;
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
    var local_39: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;

    let _e353 = world;
    let _e354 = dpdx(_e353);
    dx = _e354;
    let _e355 = world;
    let _e356 = dpdy(_e355);
    dy = _e356;
    let _e357 = coord;
    let _e358 = dpdx(_e357);
    uvX_1 = _e358;
    let _e359 = coord;
    let _e360 = dpdy(_e359);
    uvY_1 = _e360;
    let _e362 = uvX_1[0u];
    let _e364 = uvY_1[1u];
    let _e367 = uvX_1[1u];
    let _e369 = uvY_1[0u];
    det_2 = ((_e362 * _e364) - (_e367 * _e369));
    let _e372 = det_2;
    let _e373 = det_2;
    let _e375 = uvX_1;
    let _e376 = uvX_1;
    let _e379 = uvY_1;
    let _e380 = uvY_1;
    if ((_e372 * _e373) <= ((0.0000000001f * dot(_e375, _e376)) * dot(_e379, _e380))) {
        let _e384 = (*n_17);
        return _e384;
    }
    let _e385 = dx;
    let _e387 = uvY_1[1u];
    let _e389 = dy;
    let _e391 = uvX_1[1u];
    let _e394 = det_2;
    du = (((_e385 * _e387) - (_e389 * _e391)) * sign(_e394));
    let _e397 = dy;
    let _e399 = uvX_1[0u];
    let _e401 = dx;
    let _e403 = uvY_1[0u];
    let _e406 = det_2;
    dv = (((_e397 * _e399) - (_e401 * _e403)) * sign(_e406));
    let _e409 = du;
    let _e410 = (*n_17);
    let _e411 = (*n_17);
    let _e412 = du;
    tangent = (_e409 - (_e410 * dot(_e411, _e412)));
    let _e416 = tangent;
    let _e417 = tangent;
    let _e419 = du;
    let _e420 = du;
    if (dot(_e416, _e417) <= (0.0000000001f * dot(_e419, _e420))) {
        let _e424 = (*n_17);
        return _e424;
    }
    let _e425 = tangent;
    tangent = normalize(_e425);
    let _e427 = (*n_17);
    let _e428 = tangent;
    bitangent = cross(_e427, _e428);
    let _e430 = bitangent;
    let _e431 = dv;
    handedness = dot(_e430, _e431);
    let _e433 = handedness;
    let _e434 = handedness;
    let _e436 = dv;
    let _e437 = dv;
    if ((_e433 * _e434) <= (0.0000000001f * dot(_e436, _e437))) {
        let _e441 = (*n_17);
        return _e441;
    }
    let _e442 = (*sampleRGB);
    local_39 = ((_e442 * 2f) - vec3(1f));
    let _e448 = unnamed.emissionNormal[3u];
    let _e449 = local_39;
    let _e451 = (_e449.xy * _e448);
    local_39[0u] = _e451.x;
    local_39[1u] = _e451.y;
    let _e456 = tangent;
    let _e458 = local_39[0u];
    let _e460 = bitangent;
    let _e461 = handedness;
    let _e465 = local_39[1u];
    let _e468 = (*n_17);
    let _e470 = local_39[2u];
    param_242 = (((_e456 * _e458) + ((_e460 * sign(_e461)) * _e465)) + (_e468 * _e470));
    let _e473 = (*n_17);
    param_243 = _e473;
    let _e474 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_242), (&param_243));
    return _e474;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_18: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_40: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: f32;
    var param_258: f32;
    var param_259: f32;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var l_7: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var local_41: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var local_42: f32;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec2<f32>;
    var param_278: f32;
    var param_279: vec3<f32>;
    var param_280: f32;
    var param_281: f32;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: f32;
    var param_286: vec3<f32>;
    var param_287: f32;
    var param_288: f32;
    var param_289: vec3<f32>;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: f32;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: f32;
    var param_298: f32;
    var param_299: f32;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_43: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_303: i32;
    var entry: vec2<f32>;
    var local_44: vec2<f32>;
    var k_2: i32;
    var item: i32;
    var i_7: i32;
    var param_304: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_305: i32;
    var intensity_1: vec4<f32>;
    var param_306: i32;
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
    var param_307: i32;
    var param_308: i32;
    var param_309: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_310: i32;
    var settings_1: vec4<f32>;
    var param_311: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_312: f32;
    var param_313: bool;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: f32;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_321: f32;
    var param_322: f32;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: f32;
    var param_326: f32;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: f32;
    var param_336: f32;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: f32;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: f32;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var param_349: f32;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: f32;
    var param_353: f32;
    var param_354: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_45: f32;
    var reflection_2: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: f32;
    var param_360: f32;
    var param_361: f32;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: f32;
    var param_367: f32;
    var param_368: f32;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var param_374: f32;
    var param_375: vec3<f32>;
    var view_1: i32;
    var param_376: i32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: f32;
    var radiance: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var phi_7345_: bool;
    var phi_7401_: bool;
    var phi_7506_: bool;
    var phi_7514_: bool;
    var phi_7526_: bool;
    var phi_7541_: bool;

    let _e568 = unnamed.baseFactor;
    let _e569 = albedo;
    base_8 = (_e568 * _e569);
    let _e572 = unnamed.emissionNormal;
    emission = _e572.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e574 = surfaceNormal;
    param_244 = _e574;
    param_245 = vec3<f32>(0f, 1f, 0f);
    let _e575 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_244), (&param_245));
    n_18 = _e575;
    let _e576 = cardWorld_1;
    let _e577 = dpdx(_e576);
    dpdx_4 = _e577;
    let _e578 = cardWorld_1;
    let _e579 = dpdy(_e578);
    dpdy_4 = _e579;
    let _e581 = gl_FragCoord_1[2u];
    let _e582 = dpdx(_e581);
    let _e584 = gl_FragCoord_1[2u];
    let _e585 = dpdy(_e584);
    depthSlope_1 = vec2<f32>(_e582, _e585);
    let _e588 = metalRoughOcclusion[3u];
    if (_e588 > 0.5f) {
        let _e590 = mapRegion;
        tile_3 = (_e590.zw * 0.5f);
        let _e593 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e593)));
        let _e598 = mapRegion;
        let _e600 = coord;
        let _e601 = tile_3;
        let _e603 = edge_4;
        let _e604 = edge_4;
        let _e605 = tile_3;
        let _e606 = edge_4;
        uv_7 = (_e598.xy + clamp((_e600 * _e601), _e603, max(_e604, (_e605 - _e606))));
        let _e611 = uv_7;
        let _e612 = textureSample(atlasTexture, atlasSampler, _e611);
        colorMap = _e612;
        let _e613 = colorMap;
        param_246 = _e613.xyz;
        let _e615 = srgbToLinear_u0028_vf3_u003b((&param_246));
        let _e617 = colorMap[3u];
        let _e622 = base_8;
        base_8 = (_e622 * vec4<f32>(_e615.x, _e615.y, _e615.z, _e617));
        let _e624 = uv_7;
        let _e626 = tile_3[0u];
        let _e629 = textureSample(atlasTexture, atlasSampler, (_e624 + vec2<f32>(_e626, 0f)));
        let _e630 = n_18;
        param_247 = _e630;
        param_248 = _e629.xyz;
        let _e632 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_247), (&param_248));
        n_18 = _e632;
        let _e633 = uv_7;
        let _e635 = tile_3[1u];
        let _e638 = textureSample(atlasTexture, atlasSampler, (_e633 + vec2<f32>(0f, _e635)));
        orm = _e638.xyz;
        let _e640 = uv_7;
        let _e641 = tile_3;
        let _e643 = textureSample(atlasTexture, atlasSampler, (_e640 + _e641));
        param_249 = _e643.xyz;
        let _e645 = srgbToLinear_u0028_vf3_u003b((&param_249));
        let _e646 = emission;
        emission = (_e646 * _e645);
    }
    let _e648 = bakedMaterial;
    orm = _e648.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e652 = unnamed.drawFiber[3u];
    isStrand = (_e652 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e654 = isStrand;
    if _e654 {
        let _e657 = unnamed.drawFiber[3u];
        if (_e657 > 1.5f) {
            let _e659 = surfaceNormal;
            param_250 = _e659;
            param_251 = vec3<f32>(0f, 1f, 0f);
            let _e660 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
            local_40 = _e660;
        } else {
            let _e661 = dpdx_4;
            param_252 = _e661;
            let _e662 = dpdy_4;
            param_253 = _e662;
            let _e663 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
            local_40 = _e663;
        }
        let _e664 = local_40;
        strand = _e664;
    }
    let _e666 = unnamed.drawScatter;
    scatter_2 = _e666.xyz;
    let _e669 = metalRoughOcclusion[0u];
    let _e671 = orm[2u];
    metallic_5 = clamp((_e669 * _e671), 0f, 1f);
    let _e675 = metalRoughOcclusion[1u];
    let _e677 = orm[1u];
    roughness_9 = clamp((_e675 * _e677), 0.045f, 1f);
    let _e681 = orm[0u];
    let _e683 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e681, _e683);
    let _e686 = unnamed.drawThin;
    thin = _e686.xyz;
    let _e689 = bakedMaterial[3u];
    let _e690 = thin;
    thin = (_e690 * _e689);
    let _e695 = unnamed_1.weatherData[1i][3u];
    let _e696 = (_e695 > 0f);
    phi_7345_ = _e696;
    if !(_e696) {
        let _e700 = unnamed_1.weatherData[0i];
        let _e703 = unnamed_1.weatherData[0i];
        let _e708 = unnamed_1.weatherData[1i][0u];
        let _e713 = unnamed_1.weatherData[1i][1u];
        phi_7345_ = (((dot(_e700, _e703) + _e708) + _e713) > 0f);
    }
    let _e717 = phi_7345_;
    weather = _e717;
    if NO_WEATHER {
        weather = false;
    }
    let _e718 = weather;
    if _e718 {
        let _e719 = base_8;
        b_5 = _e719.xyz;
        let _e721 = surfaceNormal;
        param_254 = _e721;
        param_255 = vec3<f32>(0f, 1f, 0f);
        let _e722 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_254), (&param_255));
        let _e723 = b_5;
        param_256 = _e723;
        let _e724 = metallic_5;
        param_257 = _e724;
        let _e725 = roughness_9;
        param_258 = _e725;
        let _e726 = ao_3;
        param_259 = _e726;
        let _e727 = n_18;
        param_260 = _e727;
        param_261 = _e722;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_256), (&param_257), (&param_258), (&param_259), (&param_260), (&param_261));
        let _e728 = param_256;
        b_5 = _e728;
        let _e729 = param_257;
        metallic_5 = _e729;
        let _e730 = param_258;
        roughness_9 = _e730;
        let _e731 = param_259;
        ao_3 = _e731;
        let _e732 = param_260;
        n_18 = _e732;
        let _e733 = b_5;
        base_8[0u] = _e733.x;
        base_8[1u] = _e733.y;
        base_8[2u] = _e733.z;
    }
    let _e740 = base_8;
    shadedBase = _e740.xyz;
    let _e742 = metallic_5;
    let _e744 = snowCover;
    let _e747 = scatter_2;
    scatter_2 = (_e747 * ((1f - _e742) * (1f - _e744)));
    let _e751 = unnamed.drawScatter[3u];
    let _e752 = (_e751 > 0f);
    phi_7401_ = _e752;
    if _e752 {
        let _e753 = scatter_2;
        phi_7401_ = any((_e753 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e757 = phi_7401_;
    isSoft = _e757;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e758 = surfaceNormal;
    param_262 = _e758;
    let _e759 = n_18;
    param_263 = _e759;
    let _e760 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_262), (&param_263));
    smoothNormal_1 = _e760;
    let _e761 = snowCover;
    if (_e761 > 0.5f) {
        isStrand = false;
    }
    let _e763 = isSoft;
    if _e763 {
        let _e766 = unnamed.drawScatter[3u];
        lightDepth = _e766;
        let _e767 = smoothNormal_1;
        let _e770 = unnamed.drawScatter[3u];
        shadowOffset = (_e767 * _e770);
    }
    let _e772 = isStrand;
    if _e772 {
        isSoft = false;
        let _e775 = unnamed.drawFiber[2u];
        lightDepth = _e775;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e776 = metallic_5;
    let _e778 = snowCover;
    let _e781 = thin;
    thin = (_e781 * ((1f - _e776) * (1f - _e778)));
    let _e783 = thin;
    translucent = any((_e783 > vec3<f32>(0f, 0f, 0f)));
    let _e786 = shadedBase;
    let _e787 = thin;
    let _e792 = shadedBase;
    shadedBase = (_e792 / max(vec3<f32>(1f, 1f, 1f), (_e786 * (vec3(1f) + _e787))));
    let _e794 = shadedBase;
    let _e795 = thin;
    farBase = (_e794 * _e795);
    let _e798 = unnamed.camera;
    let _e800 = world;
    param_264 = (_e798.xyz - _e800);
    let _e802 = n_18;
    param_265 = _e802;
    let _e803 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_264), (&param_265));
    v_12 = _e803;
    let _e805 = unnamed.sun;
    param_266 = _e805.xyz;
    param_267 = vec3<f32>(0f, 0f, 0f);
    let _e807 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_266), (&param_267));
    l_7 = _e807;
    let _e808 = isStrand;
    if _e808 {
        let _e811 = unnamed.drawFiber[3u];
        if (_e811 > 1.5f) {
            let _e813 = strand;
            let _e814 = v_12;
            param_268 = (_e813 + (_e814 * 0.5f));
            let _e817 = strand;
            param_269 = _e817;
            let _e818 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_268), (&param_269));
            local_41 = _e818;
        } else {
            let _e819 = v_12;
            let _e820 = strand;
            let _e821 = v_12;
            let _e822 = strand;
            param_270 = (_e819 - (_e820 * dot(_e821, _e822)));
            let _e826 = n_18;
            param_271 = _e826;
            let _e827 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
            local_41 = _e827;
        }
        let _e828 = local_41;
        n_18 = _e828;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7506_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e832 = unnamed_1.cascadeView[3u];
        phi_7506_ = (_e832 < 0.5f);
    }
    let _e835 = phi_7506_;
    phi_7514_ = _e835;
    if !(_e835) {
        let _e837 = n_18;
        let _e838 = l_7;
        phi_7514_ = (dot(_e837, _e838) > 0f);
    }
    let _e842 = phi_7514_;
    let _e843 = translucent;
    let _e845 = isSoft;
    let _e847 = isStrand;
    let _e848 = (((_e842 || _e843) || _e845) || _e847);
    phi_7526_ = _e848;
    if !(_e848) {
        let _e850 = debugView_u0028_();
        phi_7526_ = (_e850 == 9i);
    }
    let _e853 = phi_7526_;
    if _e853 {
        let _e854 = surfaceNormal;
        param_272 = _e854;
        let _e855 = n_18;
        param_273 = _e855;
        let _e856 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
        let _e857 = translucent;
        phi_7541_ = _e857;
        if _e857 {
            let _e858 = n_18;
            let _e859 = l_7;
            phi_7541_ = (dot(_e858, _e859) < 0f);
        }
        let _e863 = phi_7541_;
        if _e863 {
            let _e866 = unnamed.drawThin[3u];
            local_42 = _e866;
        } else {
            local_42 = 0f;
        }
        param_274 = _e856;
        let _e867 = dpdx_4;
        param_275 = _e867;
        let _e868 = dpdy_4;
        param_276 = _e868;
        let _e869 = depthSlope_1;
        param_277 = _e869;
        let _e870 = local_42;
        param_278 = _e870;
        let _e871 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_274), (&param_275), (&param_276), (&param_277), (&param_278));
        shadow_3 = _e871;
        let _e872 = shadow_3;
        if (_e872 > 0f) {
            let _e874 = isStrand;
            if _e874 {
                let _e875 = shadedBase;
                param_279 = _e875;
                let _e876 = roughness_9;
                param_280 = _e876;
                param_281 = 1f;
                let _e877 = strand;
                param_282 = _e877;
                let _e878 = v_12;
                param_283 = _e878;
                let _e879 = l_7;
                param_284 = _e879;
                let _e880 = shadow_3;
                param_285 = _e880;
                let _e881 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285));
                direct_1 = _e881;
            } else {
                let _e882 = isSoft;
                if _e882 {
                    let _e883 = shadedBase;
                    param_286 = _e883;
                    let _e884 = roughness_9;
                    param_287 = _e884;
                    param_288 = 1f;
                    let _e885 = scatter_2;
                    param_289 = _e885;
                    let _e886 = n_18;
                    param_290 = _e886;
                    let _e887 = smoothNormal_1;
                    param_291 = _e887;
                    let _e888 = v_12;
                    param_292 = _e888;
                    let _e889 = l_7;
                    param_293 = _e889;
                    let _e890 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293));
                    let _e891 = shadow_3;
                    param_294 = _e891;
                    let _e892 = scatter_2;
                    param_295 = _e892;
                    let _e893 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_294), (&param_295));
                    let _e894 = shadow_3;
                    direct_1 = (_e890 * (_e893 / vec3(_e894)));
                } else {
                    let _e898 = shadedBase;
                    param_296 = _e898;
                    let _e899 = metallic_5;
                    param_297 = _e899;
                    let _e900 = roughness_9;
                    param_298 = _e900;
                    param_299 = 1f;
                    let _e901 = n_18;
                    param_300 = _e901;
                    let _e902 = v_12;
                    param_301 = _e902;
                    let _e903 = l_7;
                    param_302 = _e903;
                    let _e904 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302));
                    direct_1 = _e904;
                }
            }
            let _e905 = translucent;
            if _e905 {
                let _e906 = farBase;
                let _e907 = n_18;
                let _e908 = l_7;
                let _e914 = direct_1;
                direct_1 = (_e914 + (_e906 * (0.96f * max(-(dot(_e907, _e908)), 0f))));
            }
            let _e918 = unnamed_1.skyLight[0i];
            let _e920 = shadow_3;
            let _e922 = direct_1;
            direct_1 = (_e922 * (_e918.xyz * _e920));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e927 = unnamed_1.localLights[0i][0u];
    clustered = (_e927 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e929 = clustered;
    if _e929 {
        let _e932 = unnamed_1.localLights[1i];
        grid_3 = _e932;
        let _e935 = unnamed_1.localLights[2i];
        slices = _e935;
        let _e936 = screenPosition;
        let _e939 = screenPosition[2u];
        ndc_5 = (_e936.xy / vec2(_e939));
        let _e942 = ndc_5;
        let _e946 = grid_3;
        let _e950 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e942 * 0.5f) + vec2(0.5f)) * _e946.xy)), vec2<f32>(0f, 0f), (_e950.xy - vec2(1f))));
        let _e956 = world;
        let _e958 = unnamed.camera;
        range_3 = length((_e956 - _e958.xyz));
        let _e962 = range_3;
        let _e964 = slices[0u];
        if (_e962 <= _e964) {
            local_43 = 0i;
        } else {
            let _e966 = range_3;
            let _e968 = slices[0u];
            let _e972 = slices[1u];
            local_43 = i32(floor((log((_e966 / _e968)) * _e972)));
        }
        let _e976 = local_43;
        slice = _e976;
        let _e977 = slice;
        let _e979 = grid_3[2u];
        if (_e977 < i32(_e979)) {
            let _e982 = slice;
            let _e984 = grid_3[1u];
            let _e988 = tile_4[1u];
            let _e991 = grid_3[0u];
            let _e995 = tile_4[0u];
            cluster = ((((_e982 * i32(_e984)) + _e988) * i32(_e991)) + _e995);
            let _e998 = grid_3[3u];
            let _e1000 = cluster;
            param_303 = (i32(_e998) + (_e1000 / 2i));
            let _e1003 = lightTexel_u0028_i1_u003b((&param_303));
            ranges = _e1003;
            let _e1004 = cluster;
            if ((_e1004 & 1i) == 0i) {
                let _e1007 = ranges;
                local_44 = _e1007.xy;
            } else {
                let _e1009 = ranges;
                local_44 = _e1009.zw;
            }
            let _e1011 = local_44;
            entry = _e1011;
            let _e1013 = entry[0u];
            first_2 = i32(_e1013);
            let _e1016 = entry[1u];
            count_5 = i32(_e1016);
        }
    }
    k_2 = 0i;
    loop {
        let _e1018 = k_2;
        let _e1019 = count_5;
        if (_e1018 < _e1019) {
            let _e1021 = first_2;
            let _e1022 = k_2;
            item = (_e1021 + _e1022);
            let _e1027 = unnamed_1.localLights[2i][2u];
            let _e1029 = item;
            param_304 = (i32(_e1027) + (_e1029 / 4i));
            let _e1032 = lightTexel_u0028_i1_u003b((&param_304));
            let _e1033 = item;
            let _e1034 = (_e1033 & 3i);
            i_7 = i32(select(select(select(_e1032[0i], _e1032[1i], (1i == _e1034)), _e1032[2i], (2i == _e1034)), _e1032[3i], (3i == _e1034)));
            let _e1050 = i_7;
            offset_13 = (4i * _e1050);
            let _e1052 = offset_13;
            param_305 = _e1052;
            let _e1053 = lightTexel_u0028_i1_u003b((&param_305));
            source = _e1053;
            let _e1054 = offset_13;
            param_306 = (_e1054 + 1i);
            let _e1056 = lightTexel_u0028_i1_u003b((&param_306));
            intensity_1 = _e1056;
            let _e1057 = intensity_1;
            if !(any((_e1057.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1062 = source;
            let _e1064 = world;
            delta = (_e1062.xyz - _e1064);
            let _e1066 = delta;
            let _e1067 = delta;
            d2_ = dot(_e1066, _e1067);
            let _e1070 = source[3u];
            let _e1072 = source[3u];
            r2_ = (_e1070 * _e1072);
            let _e1074 = d2_;
            let _e1076 = d2_;
            let _e1077 = r2_;
            if ((_e1074 <= 0.00000000000000000001f) || (_e1076 >= _e1077)) {
                continue;
            }
            let _e1080 = delta;
            let _e1081 = d2_;
            toward = (_e1080 * inverseSqrt(_e1081));
            let _e1085 = intensity_1[3u];
            spot_1 = (_e1085 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1088 = intensity_1[3u];
            if (abs((_e1088 - 0.5f)) > 1f) {
                let _e1095 = unnamed_1.localLights[1i][3u];
                let _e1097 = i_7;
                let _e1101 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1095) + (3i * (_e1097 - i32(_e1101))));
                let _e1106 = moreAt;
                param_307 = _e1106;
                let _e1107 = lightTexel_u0028_i1_u003b((&param_307));
                lampMore = _e1107;
                let _e1109 = lampMore[0u];
                let _e1113 = unnamed.drawLayers[0u];
                if ((i32(_e1109) & i32(_e1113)) == 0i) {
                    continue;
                }
                let _e1118 = lampMore[2u];
                isArea = (_e1118 > 0f);
                let _e1120 = isArea;
                if _e1120 {
                    spot_1 = false;
                    let _e1121 = moreAt;
                    param_308 = (_e1121 + 1i);
                    let _e1123 = lightTexel_u0028_i1_u003b((&param_308));
                    areaSide_2 = _e1123;
                    let _e1124 = moreAt;
                    param_309 = (_e1124 + 2i);
                    let _e1126 = lightTexel_u0028_i1_u003b((&param_309));
                    areaRise_2 = _e1126;
                }
            }
            let _e1127 = translucent;
            let _e1128 = isSoft;
            let _e1130 = isStrand;
            litThrough = ((_e1127 || _e1128) || _e1130);
            let _e1132 = n_18;
            let _e1133 = toward;
            let _e1136 = litThrough;
            let _e1139 = isArea;
            if (((dot(_e1132, _e1133) <= 0f) && !(_e1136)) && !(_e1139)) {
                continue;
            }
            let _e1142 = d2_;
            let _e1143 = r2_;
            ratio = (_e1142 / _e1143);
            let _e1145 = ratio;
            let _e1146 = ratio;
            cutoff = max(0f, (1f - (_e1145 * _e1146)));
            let _e1150 = cutoff;
            let _e1151 = cutoff;
            let _e1153 = d2_;
            attenuation = ((_e1150 * _e1151) / max(_e1153, 0.0001f));
            let _e1157 = lampMore[1u];
            if (_e1157 != 0f) {
                let _e1159 = d2_;
                let _e1162 = lampMore[1u];
                let _e1164 = attenuation;
                attenuation = (_e1164 * pow(max(_e1159, 0.0001f), _e1162));
            }
            let _e1166 = offset_13;
            param_310 = (_e1166 + 2i);
            let _e1168 = lightTexel_u0028_i1_u003b((&param_310));
            cone = _e1168;
            let _e1169 = offset_13;
            param_311 = (_e1169 + 3i);
            let _e1171 = lightTexel_u0028_i1_u003b((&param_311));
            settings_1 = _e1171;
            shadowSpread_1 = 1f;
            let _e1172 = spot_1;
            if _e1172 {
                let _e1173 = cone;
                let _e1175 = toward;
                angle = dot(_e1173.xyz, -(_e1175));
                let _e1178 = angle;
                let _e1180 = cone[3u];
                if (_e1178 <= _e1180) {
                    continue;
                }
                let _e1183 = settings_1[0u];
                let _e1185 = cone[3u];
                if (_e1183 > _e1185) {
                    let _e1188 = cone[3u];
                    let _e1190 = settings_1[0u];
                    let _e1191 = angle;
                    let _e1193 = attenuation;
                    attenuation = (_e1193 * smoothstep(_e1188, _e1190, _e1191));
                }
                let _e1196 = cone[3u];
                let _e1198 = cone[3u];
                let _e1204 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1196 * _e1198)))) / max(0.001f, _e1204));
                let _e1207 = shadowSpread_1;
                if (_e1207 > 1f) {
                    let _e1209 = shadowSpread_1;
                    let _e1210 = angle;
                    shadowSpread_1 = max(1f, (_e1209 * _e1210));
                }
            }
            seen_1 = 1f;
            let _e1214 = settings_1[1u];
            if (_e1214 > 0.5f) {
                let _e1216 = d2_;
                let _e1219 = settings_1[1u];
                param_312 = _e1219;
                let _e1220 = spot_1;
                param_313 = _e1220;
                let _e1221 = source;
                param_314 = _e1221.xyz;
                let _e1223 = toward;
                param_315 = _e1223;
                param_316 = sqrt(_e1216);
                let _e1224 = shadowSpread_1;
                param_317 = _e1224;
                let _e1225 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_312), (&param_313), (&param_314), (&param_315), (&param_316), (&param_317));
                seen_1 = _e1225;
            }
            let _e1226 = seen_1;
            let _e1227 = attenuation;
            attenuation = (_e1227 * _e1226);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1229 = isArea;
            if _e1229 {
                let _e1230 = cone;
                let _e1232 = toward;
                if (dot(_e1230.xyz, _e1232) >= 0f) {
                    continue;
                }
                let _e1235 = delta;
                param_318 = _e1235;
                let _e1236 = areaSide_2;
                param_319 = _e1236.xyz;
                let _e1238 = areaRise_2;
                param_320 = _e1238.xyz;
                let _e1240 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_318), (&param_319), (&param_320));
                areaArriving = _e1240;
                let _e1241 = areaArriving;
                solidAngle_1 = length(_e1241);
                let _e1243 = solidAngle_1;
                if (_e1243 <= 0.000000001f) {
                    continue;
                }
                let _e1245 = areaArriving;
                let _e1246 = solidAngle_1;
                toward = (_e1245 / vec3(_e1246));
                let _e1249 = d2_;
                let _e1251 = solidAngle_1;
                let _e1254 = lampMore[2u];
                let _e1256 = attenuation;
                attenuation = (_e1256 * ((max(_e1249, 0.0001f) * _e1251) / _e1254));
                let _e1258 = n_18;
                let _e1259 = toward;
                areaUpright = dot(_e1258, _e1259);
                let _e1261 = litThrough;
                if !(_e1261) {
                    let _e1263 = solidAngle_1;
                    let _e1265 = areaUpright;
                    param_321 = _e1265;
                    param_322 = (_e1263 / 3.1415927f);
                    let _e1266 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_321), (&param_322));
                    areaRisen = _e1266;
                    let _e1267 = shadedBase;
                    param_323 = _e1267;
                    let _e1268 = metallic_5;
                    param_324 = _e1268;
                    let _e1269 = roughness_9;
                    param_325 = _e1269;
                    let _e1271 = settings_1[3u];
                    param_326 = _e1271;
                    let _e1272 = n_18;
                    param_327 = _e1272;
                    let _e1273 = v_12;
                    param_328 = _e1273;
                    let _e1274 = delta;
                    param_329 = _e1274;
                    let _e1275 = areaSide_2;
                    param_330 = _e1275.xyz;
                    let _e1277 = areaRise_2;
                    param_331 = _e1277.xyz;
                    let _e1279 = cone;
                    param_332 = _e1279.xyz;
                    let _e1281 = solidAngle_1;
                    param_333 = _e1281;
                    let _e1282 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                    lampHighlight = _e1282;
                    let _e1283 = toward;
                    let _e1284 = n_18;
                    let _e1285 = areaUpright;
                    areaLeaning = (_e1283 - (_e1284 * _e1285));
                    let _e1288 = areaLeaning;
                    areaTilt = length(_e1288);
                    let _e1290 = areaTilt;
                    if (_e1290 > 0.00001f) {
                        let _e1292 = n_18;
                        let _e1293 = areaRisen;
                        let _e1295 = areaLeaning;
                        let _e1296 = areaRisen;
                        let _e1297 = areaRisen;
                        let _e1302 = areaTilt;
                        toward = ((_e1292 * _e1293) + (_e1295 * (sqrt(max(0f, (1f - (_e1296 * _e1297)))) / _e1302)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1307 = isStrand;
            if _e1307 {
                let _e1308 = shadedBase;
                param_334 = _e1308;
                let _e1309 = roughness_9;
                param_335 = _e1309;
                let _e1311 = settings_1[3u];
                param_336 = _e1311;
                let _e1312 = strand;
                param_337 = _e1312;
                let _e1313 = v_12;
                param_338 = _e1313;
                let _e1314 = toward;
                param_339 = _e1314;
                let _e1315 = seen_1;
                param_340 = _e1315;
                let _e1316 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340));
                reflected = _e1316;
            } else {
                let _e1317 = isSoft;
                if _e1317 {
                    let _e1318 = shadedBase;
                    param_341 = _e1318;
                    let _e1319 = roughness_9;
                    param_342 = _e1319;
                    let _e1321 = settings_1[3u];
                    param_343 = _e1321;
                    let _e1322 = scatter_2;
                    param_344 = _e1322;
                    let _e1323 = n_18;
                    param_345 = _e1323;
                    let _e1324 = smoothNormal_1;
                    param_346 = _e1324;
                    let _e1325 = v_12;
                    param_347 = _e1325;
                    let _e1326 = toward;
                    param_348 = _e1326;
                    let _e1327 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348));
                    let _e1328 = seen_1;
                    param_349 = _e1328;
                    let _e1329 = scatter_2;
                    param_350 = _e1329;
                    let _e1330 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_349), (&param_350));
                    let _e1331 = seen_1;
                    reflected = (_e1327 * (_e1330 / vec3(max(_e1331, 0.00001f))));
                } else {
                    let _e1336 = shadedBase;
                    param_351 = _e1336;
                    let _e1337 = metallic_5;
                    param_352 = _e1337;
                    let _e1338 = roughness_9;
                    param_353 = _e1338;
                    let _e1340 = settings_1[3u];
                    param_354 = _e1340;
                    let _e1341 = n_18;
                    param_355 = _e1341;
                    let _e1342 = v_12;
                    param_356 = _e1342;
                    let _e1343 = toward;
                    param_357 = _e1343;
                    let _e1344 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_351), (&param_352), (&param_353), (&param_354), (&param_355), (&param_356), (&param_357));
                    reflected = _e1344;
                }
            }
            let _e1345 = lampHighlight;
            let _e1346 = reflected;
            reflected = (_e1346 + _e1345);
            let _e1348 = translucent;
            if _e1348 {
                let _e1349 = farBase;
                let _e1350 = n_18;
                let _e1351 = toward;
                let _e1357 = reflected;
                reflected = (_e1357 + (_e1349 * (0.96f * max(-(dot(_e1350, _e1351)), 0f))));
            }
            let _e1359 = reflected;
            let _e1360 = intensity_1;
            let _e1363 = attenuation;
            let _e1366 = direct_1;
            direct_1 = (_e1366 + ((_e1359 * _e1360.xyz) * (_e1363 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1368 = k_2;
            k_2 = (_e1368 + 1i);
        }
    }
    let _e1370 = isStrand;
    if _e1370 {
        let _e1371 = roughness_9;
        local_45 = max(_e1371, 0.8f);
    } else {
        let _e1373 = roughness_9;
        local_45 = _e1373;
    }
    let _e1374 = shadedBase;
    param_358 = _e1374;
    let _e1375 = metallic_5;
    param_359 = _e1375;
    let _e1376 = local_45;
    param_360 = _e1376;
    let _e1377 = ao_3;
    param_361 = _e1377;
    let _e1378 = n_18;
    param_362 = _e1378;
    let _e1379 = v_12;
    param_363 = _e1379;
    let _e1380 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
    let _e1381 = param_364;
    reflection_2 = _e1381;
    ambient_1 = _e1380;
    let _e1382 = translucent;
    if _e1382 {
        let _e1383 = n_18;
        let _e1385 = farBase;
        param_365 = _e1385;
        param_366 = 0f;
        param_367 = 1f;
        let _e1386 = ao_3;
        param_368 = _e1386;
        param_369 = -(_e1383);
        let _e1387 = v_12;
        param_370 = _e1387;
        let _e1388 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371));
        let _e1389 = param_371;
        mirrored = _e1389;
        behind_1 = _e1388;
        let _e1390 = behind_1;
        let _e1391 = mirrored;
        let _e1393 = ambient_1;
        ambient_1 = (_e1393 + (_e1390 - _e1391));
    }
    let _e1395 = shadedBase;
    param_372 = _e1395;
    let _e1396 = metallic_5;
    param_373 = _e1396;
    let _e1397 = ao_3;
    param_374 = _e1397;
    let _e1398 = n_18;
    param_375 = _e1398;
    let _e1399 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_372), (&param_373), (&param_374), (&param_375));
    flash_1 = _e1399;
    let _e1400 = debugView_u0028_();
    view_1 = _e1400;
    let _e1401 = view_1;
    if (_e1401 != 0i) {
        let _e1403 = direct_1;
        let _e1404 = flash_1;
        let _e1408 = unnamed.sun[3u];
        let _e1410 = ambient_1;
        let _e1411 = reflection_2;
        let _e1415 = unnamed.sun[3u];
        let _e1417 = reflection_2;
        let _e1420 = unnamed.sun[3u];
        let _e1422 = view_1;
        param_376 = _e1422;
        let _e1423 = base_8;
        param_377 = _e1423.xyz;
        let _e1425 = n_18;
        param_378 = _e1425;
        let _e1426 = roughness_9;
        param_379 = _e1426;
        param_380 = ((_e1403 + _e1404) * _e1408);
        param_381 = ((_e1410 - _e1411) * _e1415);
        param_382 = (_e1417 * _e1420);
        let _e1427 = shadow_3;
        param_383 = _e1427;
        let _e1428 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383));
        return _e1428;
    }
    let _e1429 = flash_1;
    let _e1430 = ambient_1;
    ambient_1 = (_e1430 + _e1429);
    let _e1432 = direct_1;
    let _e1433 = ambient_1;
    let _e1435 = emission;
    param_384 = ((_e1432 + _e1433) + _e1435);
    let _e1437 = applyHaze_u0028_vf3_u003b((&param_384));
    let _e1440 = unnamed.sun[3u];
    radiance = (_e1437 * _e1440);
    let _e1443 = surfaceMode[1u];
    if (_e1443 > 0.5f) {
        let _e1445 = radiance;
        let _e1448 = clamp(_e1445, vec3(0f), vec3(65504f));
        let _e1450 = base_8[3u];
        return vec4<f32>(_e1448.x, _e1448.y, _e1448.z, _e1450);
    }
    let _e1455 = radiance;
    param_385 = _e1455;
    let _e1456 = linearToSrgb_u0028_vf3_u003b((&param_385));
    let _e1458 = base_8[3u];
    return vec4<f32>(_e1456.x, _e1456.y, _e1456.z, _e1458);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_7: u32;

    let _e341 = (*p_14);
    let _e344 = unnamed.impostorTile[0u];
    let _e348 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e341 * _e344) / vec3((6f * _e348))))) + vec3(512i));
    let _e357 = cell_4[0u];
    let _e361 = cell_4[1u];
    let _e366 = cell_4[2u];
    h_7 = (((bitcast<u32>(_e357) * 2654435761u) ^ (bitcast<u32>(_e361) * 2246822519u)) ^ (bitcast<u32>(_e366) * 3266489917u));
    let _e370 = h_7;
    let _e371 = h_7;
    h_7 = ((_e370 ^ (_e371 >> u32(15i))) * 2146121005u);
    let _e376 = h_7;
    let _e377 = h_7;
    h_7 = ((_e376 ^ (_e377 >> u32(14i))) * 2221713035u);
    let _e382 = h_7;
    let _e383 = h_7;
    return (f32(((_e382 ^ (_e383 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_6: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e342 = (*lod);
    let _e347 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e342)))) / _e347.xy);
    let _e351 = (*cell_5);
    let _e352 = (*at_6);
    let _e353 = inset;
    let _e354 = inset;
    let _e361 = unnamed.impostorShape[1u];
    let _e364 = unnamed.impostorShape[2u];
    let _e367 = unnamed.impostorTile[3u];
    return ((_e351 + clamp(_e352, _e353, (vec2(1f) - _e354))) / vec2<f32>(_e361, (_e364 * (1f + _e367))));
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
    var at_7: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_8: vec2<f32>;
    var depth_2: f32;
    var param_386: vec2<f32>;
    var param_387: vec2<f32>;
    var param_388: f32;
    var reach_3: f32;
    var place_1: vec2<f32>;
    var param_389: vec2<f32>;
    var param_390: vec2<f32>;
    var param_391: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_392: vec3<f32>;
    var param_393: vec2<f32>;
    var param_394: vec2<f32>;
    var param_395: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_8718_: bool;
    var phi_8752_: bool;
    var phi_8758_: bool;
    var phi_8776_: bool;
    var phi_8786_: bool;

    let _e377 = (*view_2)[3u];
    if (_e377 <= 0f) {
        return;
    }
    let _e379 = (*view_2);
    d_23 = _e379.xyz;
    let _e382 = d_23[2u];
    let _e384 = d_23[0u];
    right = normalize(vec3<f32>(_e382, 0f, -(_e384)));
    let _e388 = d_23;
    let _e389 = right;
    up_1 = cross(_e388, _e389);
    let _e391 = d_23;
    level_1 = length(_e391.xz);
    let _e396 = unnamed.impostorCenter[3u];
    wide = _e396;
    let _e399 = unnamed.impostorShape[0u];
    tall = _e399;
    let _e400 = wide;
    let _e401 = tall;
    let _e402 = level_1;
    let _e404 = wide;
    let _e406 = d_23[1u];
    size_5 = vec2<f32>(_e400, ((_e401 * _e402) + (_e404 * _e406)));
    let _e410 = wide;
    let _e411 = level_1;
    let _e413 = tall;
    let _e415 = d_23[1u];
    deep = ((_e410 * _e411) + (_e413 * _e415));
    let _e418 = (*toward_1);
    let _e419 = d_23;
    lean = max(dot(_e418, _e419), 0.3f);
    let _e422 = cardPoint_1;
    let _e423 = right;
    let _e425 = cardPoint_1;
    let _e426 = up_1;
    at_7 = vec2<f32>(dot(_e422, _e423), dot(_e425, _e426));
    let _e429 = (*toward_1);
    let _e430 = right;
    let _e432 = (*toward_1);
    let _e433 = up_1;
    along_1 = vec2<f32>(dot(_e429, _e430), dot(_e432, _e433));
    let _e436 = at_7;
    let _e438 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e436) / _e438));
    let _e441 = uv_8;
    param_386 = _e441;
    let _e442 = (*cell_6);
    param_387 = _e442;
    let _e443 = (*lod_1);
    param_388 = _e443;
    let _e444 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_386), (&param_387), (&param_388));
    let _e445 = (*lod_1);
    let _e446 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e444, _e445);
    depth_2 = ((_e446.z * 2f) - 1f);
    let _e450 = depth_2;
    let _e451 = deep;
    let _e453 = cardPoint_1;
    let _e454 = d_23;
    let _e457 = lean;
    reach_3 = (((_e450 * _e451) - dot(_e453, _e454)) / _e457);
    let _e459 = at_7;
    let _e460 = along_1;
    let _e461 = reach_3;
    let _e465 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e459 + (_e460 * _e461))) / _e465));
    let _e468 = uv_8;
    let _e470 = any((_e468 < vec2<f32>(0f, 0f)));
    phi_8718_ = _e470;
    if !(_e470) {
        let _e472 = uv_8;
        phi_8718_ = any((_e472 > vec2<f32>(1f, 1f)));
    }
    let _e476 = phi_8718_;
    if _e476 {
        return;
    }
    let _e477 = uv_8;
    place_1 = _e477;
    let _e478 = uv_8;
    param_389 = _e478;
    let _e479 = (*cell_6);
    param_390 = _e479;
    let _e480 = (*lod_1);
    param_391 = _e480;
    let _e481 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_389), (&param_390), (&param_391));
    uv_8 = _e481;
    let _e482 = uv_8;
    let _e483 = (*lod_1);
    let _e484 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e482, _e483);
    base_9 = _e484;
    order = 0f;
    let _e486 = cardAutumn_1[3u];
    let _e487 = (_e486 < 1f);
    phi_8752_ = _e487;
    if !(_e487) {
        let _e490 = viewColumns_1[3u];
        phi_8752_ = (_e490 > 0f);
    }
    let _e493 = phi_8752_;
    phi_8758_ = _e493;
    if _e493 {
        let _e495 = base_9[3u];
        phi_8758_ = (_e495 > 0f);
    }
    let _e498 = phi_8758_;
    if _e498 {
        let _e499 = cardPoint_1;
        let _e500 = (*toward_1);
        let _e501 = reach_3;
        param_392 = (_e499 + (_e500 * _e501));
        let _e504 = impostorOrder_u0028_vf3_u003b((&param_392));
        order = _e504;
    }
    let _e506 = cardAutumn_1[3u];
    let _e507 = (_e506 < 1f);
    phi_8776_ = _e507;
    if _e507 {
        let _e509 = base_9[3u];
        phi_8776_ = (_e509 > 0f);
    }
    let _e512 = phi_8776_;
    phi_8786_ = _e512;
    if _e512 {
        let _e513 = order;
        let _e517 = cardAutumn_1[3u];
        phi_8786_ = (((_e513 * 0.998f) + 0.001f) >= _e517);
    }
    let _e520 = phi_8786_;
    if _e520 {
        let _e521 = (*cell_6);
        let _e524 = unnamed.impostorShape[2u];
        let _e527 = place_1;
        param_393 = _e527;
        param_394 = (_e521 + vec2<f32>(0f, _e524));
        let _e528 = (*lod_1);
        param_395 = _e528;
        let _e529 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_393), (&param_394), (&param_395));
        uv_8 = _e529;
        let _e530 = uv_8;
        let _e531 = (*lod_1);
        let _e532 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e530, _e531);
        base_9 = _e532;
    }
    let _e534 = (*view_2)[3u];
    let _e536 = base_9[3u];
    weight_1 = (_e534 * _e536);
    let _e538 = weight_1;
    if (_e538 <= 0f) {
        return;
    }
    let _e540 = weight_1;
    let _e542 = (*sum).alpha;
    (*sum).alpha = (_e542 + _e540);
    let _e545 = weight_1;
    let _e546 = reach_3;
    let _e549 = (*sum).reach;
    (*sum).reach = (_e549 + (_e545 * _e546));
    let _e552 = uv_8;
    let _e553 = (*lod_1);
    let _e554 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e552, _e553);
    shape_1 = _e554;
    let _e555 = shape_1;
    tilt = ((_e555.xy * 2f) - vec2(1f));
    let _e560 = uv_8;
    let _e561 = (*lod_1);
    let _e564 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e560, max((_e561 - 1f), 0f));
    rough = _e564;
    let _e566 = viewColumns_1[3u];
    let _e568 = viewRows_1[3u];
    if ((_e566 + _e568) > 0f) {
        let _e572 = viewColumns_1[3u];
        let _e574 = order;
        turned = clamp(((_e572 * 1.6f) - (0.6f * (1f - _e574))), 0f, 1f);
        let _e580 = viewRows_1[3u];
        let _e583 = cardAutumn_1;
        let _e585 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e580)), _e583.xyz, vec3(_e585));
        let _e588 = leaf;
        let _e590 = rough[3u];
        let _e593 = base_9;
        let _e595 = (_e593.xyz * mix(vec3<f32>(1f, 1f, 1f), _e588, vec3(_e590)));
        base_9[0u] = _e595.x;
        base_9[1u] = _e595.y;
        base_9[2u] = _e595.z;
    }
    let _e602 = weight_1;
    let _e603 = base_9;
    let _e607 = (*sum).color;
    (*sum).color = (_e607 + (_e603.xyz * _e602));
    let _e610 = weight_1;
    let _e611 = right;
    let _e613 = tilt[0u];
    let _e615 = up_1;
    let _e617 = tilt[1u];
    let _e620 = d_23;
    let _e621 = tilt;
    let _e622 = tilt;
    let _e631 = (*sum).normal;
    (*sum).normal = (_e631 + ((((_e611 * _e613) + (_e615 * _e617)) + (_e620 * sqrt(max(0f, (1f - dot(_e621, _e622)))))) * _e610));
    let _e634 = weight_1;
    let _e635 = rough;
    let _e636 = _e635.xyz;
    let _e638 = shape_1[3u];
    let _e645 = (*sum).material;
    (*sum).material = (_e645 + (vec4<f32>(_e636.x, _e636.y, _e636.z, _e638) * _e634));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var ray_1: vec3<f32>;
    var range_4: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_396: vec4<f32>;
    var param_397: vec2<f32>;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: ImpostorPoint;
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
    var share_1: f32;
    var local_46: f32;

    let _e368 = unnamed.impostorTile;
    let _e373 = unnamed.impostorCenter[3u];
    let _e376 = unnamed.impostorShape[0u];
    texels = ((_e368.xy * 0.5f) / vec2<f32>(_e373, _e376));
    let _e379 = cardPoint_1;
    let _e380 = dpdx(_e379);
    dx_1 = _e380;
    let _e381 = cardPoint_1;
    let _e382 = dpdy(_e381);
    dy_1 = _e382;
    let _e383 = dx_1;
    let _e384 = dx_1;
    let _e386 = dy_1;
    let _e387 = dy_1;
    let _e394 = texels[0u];
    let _e396 = texels[1u];
    let _e403 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e383, _e384), dot(_e386, _e387)), 0.000000000001f))) + log2(max(_e394, _e396))) - 0.5f), 0f, _e403);
    let _e405 = cardEye_1;
    let _e407 = cardPoint_1;
    ray_1 = (_e405.xyz - _e407);
    let _e409 = ray_1;
    range_4 = length(_e409);
    let _e411 = ray_1;
    let _e412 = range_4;
    toward_2 = (_e411 / vec3(_e412));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e416 = viewColumns_1[0u];
    let _e418 = viewRows_1[0u];
    let _e420 = view0_1;
    param_396 = _e420;
    param_397 = vec2<f32>(_e416, _e418);
    let _e421 = toward_2;
    param_398 = _e421;
    let _e422 = lod_2;
    param_399 = _e422;
    let _e423 = sum_1;
    param_400 = _e423;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_396), (&param_397), (&param_398), (&param_399), (&param_400));
    let _e424 = param_400;
    sum_1 = _e424;
    let _e426 = sum_1.alpha;
    let _e428 = view1_1[3u];
    let _e431 = view2_1[3u];
    if (((_e426 + _e428) + _e431) >= 0.49f) {
        let _e435 = viewColumns_1[1u];
        let _e437 = viewRows_1[1u];
        let _e439 = view1_1;
        param_401 = _e439;
        param_402 = vec2<f32>(_e435, _e437);
        let _e440 = toward_2;
        param_403 = _e440;
        let _e441 = lod_2;
        param_404 = _e441;
        let _e442 = sum_1;
        param_405 = _e442;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_401), (&param_402), (&param_403), (&param_404), (&param_405));
        let _e443 = param_405;
        sum_1 = _e443;
    }
    let _e445 = sum_1.alpha;
    let _e447 = view2_1[3u];
    if ((_e445 + _e447) >= 0.49f) {
        let _e451 = viewColumns_1[2u];
        let _e453 = viewRows_1[2u];
        let _e455 = view2_1;
        param_406 = _e455;
        param_407 = vec2<f32>(_e451, _e453);
        let _e456 = toward_2;
        param_408 = _e456;
        let _e457 = lod_2;
        param_409 = _e457;
        let _e458 = sum_1;
        param_410 = _e458;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_406), (&param_407), (&param_408), (&param_409), (&param_410));
        let _e459 = param_410;
        sum_1 = _e459;
    }
    let _e461 = sum_1.alpha;
    share_1 = (1f / max(_e461, 0.001f));
    let _e465 = sum_1.color;
    let _e466 = share_1;
    (*color) = (_e465 * _e466);
    let _e469 = sum_1.normal;
    (*normal_1) = _e469;
    let _e471 = sum_1.material;
    let _e472 = share_1;
    (*material) = (_e471 * _e472);
    let _e474 = cardPoint_1;
    let _e475 = toward_2;
    let _e477 = sum_1.reach;
    let _e478 = share_1;
    (*point) = (_e474 + (_e475 * (_e477 * _e478)));
    let _e483 = sum_1.reach;
    let _e484 = share_1;
    let _e486 = range_4;
    cardLift = min(((_e483 * _e484) / _e486), 0.95f);
    let _e490 = cardEye_1[3u];
    if (_e490 > 8f) {
        let _e493 = gl_FragCoord_1[2u];
        local_46 = _e493;
    } else {
        let _e495 = cardEye_1[3u];
        let _e497 = gl_FragCoord_1[2u];
        let _e499 = cardEye_1[3u];
        let _e501 = cardLift;
        local_46 = clamp((_e495 + ((_e497 - _e499) / (1f - _e501))), 0f, 1f);
    }
    let _e506 = local_46;
    gl_FragDepth = _e506;
    let _e507 = gl_FragDepth;
    gl_FragDepth = max((_e507 - 0.00000024f), 0f);
    let _e511 = sum_1.alpha;
    return _e511;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_47: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: vec3<f32>;
    var param_413: vec4<f32>;
    var param_414: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e348 = gl_FragCoord_1;
    let _e351 = unnamed.pixelToNdc;
    let _e355 = unnamed.pixelToNdc;
    let _e357 = ((_e348.xy * _e351.xy) + _e355.zw);
    let _e360 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e357.x, _e357.y, 1f, _e360);
    let _e365 = unnamed.drawMaterial;
    surfaceMode = _e365;
    let _e367 = unnamed.drawFactors;
    metalRoughOcclusion = _e367;
    let _e369 = unnamed.drawRegion;
    mapRegion = _e369;
    let _e370 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_411), (&param_412), (&param_413), (&param_414));
    let _e371 = param_411;
    albedo[0u] = _e371.x;
    albedo[1u] = _e371.y;
    albedo[2u] = _e371.z;
    let _e378 = param_412;
    facing_3 = _e378;
    let _e379 = param_413;
    bakedMaterial = _e379;
    let _e380 = param_414;
    local_47 = _e380;
    if (_e370 < 0.49f) {
        discard;
    }
    let _e382 = albedo;
    let _e384 = instanceTint_1;
    let _e385 = (_e382.xyz * _e384);
    albedo = vec4<f32>(_e385.x, _e385.y, _e385.z, 1f);
    let _e390 = turn0_1;
    let _e391 = _e390.xyz;
    let _e392 = turn1_1;
    let _e393 = _e392.xyz;
    let _e394 = turn2_1;
    let _e395 = _e394.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e391.x, _e391.y, _e391.z), vec3<f32>(_e393.x, _e393.y, _e393.z), vec3<f32>(_e395.x, _e395.y, _e395.z));
    let _e410 = turn0_1[3u];
    let _e412 = turn1_1[3u];
    let _e414 = turn2_1[3u];
    let _e416 = turn;
    let _e418 = unnamed.impostorCenter;
    let _e420 = local_47;
    let _e424 = swayed_1;
    world = ((vec3<f32>(_e410, _e412, _e414) + (_e416 * (_e418.xyz + _e420))) + _e424);
    let _e427 = turn[0];
    let _e429 = turn[0];
    let _e432 = turn[1];
    let _e434 = turn[1];
    let _e437 = turn[2];
    let _e439 = turn[2];
    lengths = vec3<f32>(dot(_e427, _e429), dot(_e432, _e434), dot(_e437, _e439));
    let _e442 = turn;
    let _e443 = facing_3;
    let _e444 = lengths;
    param_415 = (_e442 * (_e443 / max(_e444, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_416 = vec3<f32>(0f, 1f, 0f);
    let _e448 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_415), (&param_416));
    surfaceNormal = _e448;
    let _e449 = physicalColor_u0028_();
    pixel = _e449;
    let _e450 = debugView_u0028_();
    if (_e450 == 0i) {
        let _e452 = softEdge_u0028_();
        let _e454 = pixel[3u];
        pixel[3u] = (_e454 * _e452);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_15: ptr<function, vec3<f32>>, n_19: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_4: f32;
    var size_6: vec2<f32>;
    var origin_2: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area: f32;
    var local_48: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_3: i32;
    var t_4: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_9: vec2<f32>;
    var center_2: vec2<f32>;
    var d_24: f32;
    var offset_14: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_15: vec3<f32>;
    var gap_4: f32;
    var phi_1704_: bool;
    var phi_1750_: bool;
    var phi_1882_: bool;
    var phi_1889_: bool;

    let _e371 = unnamed_1.cascadeSettings[2u];
    reach_4 = _e371;
    let _e372 = reach_4;
    let _e374 = (NO_CONTACT_SHADOWS || (_e372 <= 0f));
    phi_1704_ = _e374;
    if !(_e374) {
        let _e376 = (*n_19);
        let _e377 = (*l_8);
        phi_1704_ = (dot(_e376, _e377) <= 0f);
    }
    let _e381 = phi_1704_;
    if _e381 {
        return 1f;
    }
    let _e382 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e382));
    let _e386 = unnamed_1.cameraViewProjection;
    let _e387 = (*p_15);
    origin_2 = (_e386 * vec4<f32>(_e387.x, _e387.y, _e387.z, 1f));
    let _e394 = unnamed_1.cameraViewProjection;
    let _e395 = (*l_8);
    let _e396 = reach_4;
    let _e397 = (_e395 * _e396);
    delta_1 = (_e394 * vec4<f32>(_e397.x, _e397.y, _e397.z, 0f));
    let _e403 = origin_2;
    let _e404 = delta_1;
    end = (_e403 + _e404);
    let _e407 = origin_2[3u];
    let _e408 = (_e407 <= 0f);
    phi_1750_ = _e408;
    if !(_e408) {
        let _e411 = end[3u];
        phi_1750_ = (_e411 <= 0f);
    }
    let _e414 = phi_1750_;
    if _e414 {
        return 1f;
    }
    let _e415 = origin_2;
    let _e418 = origin_2[3u];
    screen = (_e415.xy / vec2(_e418));
    let _e421 = end;
    let _e424 = end[3u];
    let _e427 = screen;
    let _e429 = size_6;
    pixels = length((((_e421.xy / vec2(_e424)) - _e427) * (_e429 * 0.5f)));
    let _e433 = pixels;
    if (_e433 <= 1f) {
        return 1f;
    }
    let _e435 = pixels;
    weight_2 = smoothstep(1f, 4f, _e435);
    let _e437 = (*dpdx_5);
    let _e438 = (*dpdy_5);
    plane_12 = cross(_e437, _e438);
    let _e440 = plane_12;
    let _e441 = plane_12;
    area = dot(_e440, _e441);
    let _e443 = area;
    if (_e443 > 0.00000000000000000001f) {
        let _e445 = plane_12;
        let _e446 = area;
        local_48 = (_e445 * inverseSqrt(_e446));
    } else {
        let _e449 = (*n_19);
        local_48 = _e449;
    }
    let _e450 = local_48;
    plane_12 = _e450;
    let _e451 = plane_12;
    let _e452 = (*l_8);
    if (dot(_e451, _e452) < 0f) {
        let _e455 = plane_12;
        plane_12 = -(_e455);
    }
    let _e457 = reach_4;
    let _e459 = (*dpdx_5);
    let _e461 = (*dpdy_5);
    clearance = max((0.01f * _e457), (0.1f * min(length(_e459), length(_e461))));
    let _e466 = origin_2;
    let _e468 = unnamed_1.cameraViewProjection;
    let _e469 = plane_12;
    let _e470 = reach_4;
    let _e472 = (_e469 * (0.02f * _e470));
    start_2 = (_e466 + (_e468 * vec4<f32>(_e472.x, _e472.y, _e472.z, 0f)));
    k_3 = 1i;
    loop {
        let _e479 = k_3;
        if (_e479 <= 8i) {
            let _e481 = k_3;
            t_4 = (f32(_e481) / 8f);
            let _e484 = start_2;
            let _e485 = delta_1;
            let _e486 = t_4;
            clip_4 = (_e484 + (_e485 * _e486));
            let _e490 = clip_4[3u];
            if (_e490 <= 0f) {
                break;
            }
            let _e492 = clip_4;
            let _e495 = clip_4[3u];
            ndc_6 = (_e492.xyz / vec3(_e495));
            let _e498 = ndc_6;
            let _e502 = any((abs(_e498.xy) > vec2<f32>(1f, 1f)));
            phi_1882_ = _e502;
            if !(_e502) {
                let _e505 = ndc_6[2u];
                phi_1882_ = (_e505 < 0f);
            }
            let _e508 = phi_1882_;
            phi_1889_ = _e508;
            if !(_e508) {
                let _e511 = ndc_6[2u];
                phi_1889_ = (_e511 > 1f);
            }
            let _e514 = phi_1889_;
            if _e514 {
                break;
            }
            let _e515 = ndc_6;
            let _e520 = size_6;
            let _e522 = size_6;
            let _e529 = size_6;
            uv_9 = ((floor(clamp((((_e515.xy * 0.5f) + vec2(0.5f)) * _e520), vec2<f32>(0f, 0f), (_e522 - vec2(1f)))) + vec2(0.5f)) / _e529);
            let _e531 = uv_9;
            center_2 = ((_e531 * 2f) - vec2(1f));
            let _e536 = uv_9[1u];
            uv_9[1u] = (1f - _e536);
            let _e539 = uv_9;
            let _e540 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e539, 0f);
            d_24 = _e540.x;
            let _e542 = d_24;
            let _e544 = ndc_6[2u];
            if (_e542 >= _e544) {
                continue;
            }
            let _e546 = uv_9;
            let _e547 = size_6;
            let _e549 = gl_FragCoord_1;
            offset_14 = ((_e546 * _e547) - _e549.xy);
            let _e553 = gl_FragCoord_1[2u];
            let _e554 = (*depthSlope_2);
            let _e555 = offset_14;
            expected = (_e553 + dot(_e554, _e555));
            let _e558 = d_24;
            let _e559 = expected;
            let _e563 = offset_14[0u];
            let _e567 = offset_14[1u];
            if (abs((_e558 - _e559)) <= (0.0000004f * ((1f + abs(_e563)) + abs(_e567)))) {
                continue;
            }
            let _e573 = unnamed_1.cameraInverse;
            let _e574 = center_2;
            let _e575 = d_24;
            hit_2 = (_e573 * vec4<f32>(_e574.x, _e574.y, _e575, 1f));
            let _e581 = hit_2[3u];
            let _e582 = hit_2;
            let _e585 = (_e582.xyz / vec3(_e581));
            hit_2[0u] = _e585.x;
            hit_2[1u] = _e585.y;
            hit_2[2u] = _e585.z;
            let _e592 = hit_2;
            let _e594 = (*p_15);
            let _e596 = plane_12;
            let _e598 = clearance;
            if (dot((_e592.xyz - _e594), _e596) <= _e598) {
                continue;
            }
            let _e600 = (*p_15);
            let _e601 = plane_12;
            let _e603 = (*l_8);
            let _e604 = t_4;
            let _e607 = reach_4;
            q_15 = (_e600 + (((_e601 * 0.02f) + (_e603 * _e604)) * _e607));
            let _e611 = unnamed.camera;
            let _e613 = q_15;
            let _e616 = unnamed.camera;
            let _e618 = hit_2;
            gap_4 = (distance(_e611.xyz, _e613) - distance(_e616.xyz, _e618.xyz));
            let _e622 = gap_4;
            let _e623 = reach_4;
            let _e626 = gap_4;
            let _e627 = reach_4;
            if ((_e622 > (0.01f * _e623)) && (_e626 < _e627)) {
                let _e630 = k_3;
                let _e634 = weight_2;
                return mix(1f, (f32((_e630 - 1i)) / 8f), _e634);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e636 = k_3;
            k_3 = (_e636 + 1i);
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
