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
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn softEdge_u0028_() -> f32 {
    var reach: f32;
    var ndc: vec2<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var behind: vec3<f32>;
    var gap: f32;
    var local: f32;

    let _e335 = screenPosition[3u];
    reach = _e335;
    let _e336 = reach;
    if (_e336 <= 0f) {
        return 1f;
    }
    let _e338 = screenPosition;
    let _e341 = screenPosition[2u];
    ndc = (_e338.xy / vec2(_e341));
    let _e344 = ndc;
    uv = ((_e344 * 0.5f) + vec2(0.5f));
    let _e349 = uv[1u];
    uv[1u] = (1f - _e349);
    let _e352 = uv;
    let _e353 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e352, 0f);
    d = _e353.x;
    let _e355 = d;
    if (_e355 >= 0.9999998f) {
        return 1f;
    }
    let _e358 = unnamed_1.cameraInverse;
    let _e359 = ndc;
    let _e360 = d;
    hit = (_e358 * vec4<f32>(_e359.x, _e359.y, _e360, 1f));
    let _e366 = hit[3u];
    let _e367 = hit;
    let _e370 = (_e367.xyz / vec3(_e366));
    hit[0u] = _e370.x;
    hit[1u] = _e370.y;
    hit[2u] = _e370.z;
    let _e377 = hit;
    let _e379 = world;
    behind = (_e377.xyz - _e379);
    let _e381 = behind;
    let _e382 = world;
    let _e384 = unnamed.camera;
    if (dot(_e381, (_e382 - _e384.xyz)) > 0f) {
        let _e389 = behind;
        local = length(_e389);
    } else {
        local = 0f;
    }
    let _e391 = local;
    gap = _e391;
    let _e392 = reach;
    let _e393 = gap;
    return smoothstep(0f, _e392, _e393);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e327 = surfaceMode[3u];
    return i32(_e327);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e327 = (*c);
    (*c) = clamp(_e327, vec3(0f), vec3(1f));
    let _e331 = (*c);
    let _e336 = (*c);
    let _e338 = (*c);
    return select(((pow(_e331, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e336 * 12.92f), (_e338 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e327 = (*c_1);
    let _e333 = (*c_1);
    let _e336 = (*c_1);
    return select(pow(((_e327 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e333 / vec3(12.92f)), (_e336 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e329 = unnamed_1.hazeColors[1i];
    let _e331 = (*light);
    let _e334 = (*light);
    return (_e329.xyz * ((0.42f * pow(_e331, 38f)) + (0.29f * pow(_e334, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e330 = unnamed.sun;
    let _e333 = unnamed.sun;
    if (dot(_e330.xyz, _e333.xyz) > 0.00000000000000000001f) {
        let _e337 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e337, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e341 = local_1;
    away = _e341;
    let _e343 = unnamed.fog;
    let _e347 = unnamed_1.hazeColors[0i];
    let _e349 = away;
    return mix(_e343.xyz, _e347.xyz, vec3(_e349));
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

    let _e337 = unnamed.fog[3u];
    if (_e337 <= 0f) {
        let _e339 = (*c_2);
        return _e339;
    }
    let _e340 = world;
    let _e342 = unnamed.camera;
    path = (_e340 - _e342.xyz);
    let _e345 = path;
    dist = length(_e345);
    let _e347 = path;
    let _e348 = dist;
    let _e353 = unnamed.sun;
    light_2 = max(0f, dot((_e347 / vec3(max(_e348, 0.001f))), _e353.xyz));
    let _e359 = unnamed.fog[3u];
    let _e361 = dist;
    let _e366 = world[1u];
    air = (1f - exp(((-(_e359) * max(0f, (_e361 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e366 * 0.05f)), 0f, 1f))))));
    let _e375 = light_2;
    param = _e375;
    let _e376 = hazeColor_u0028_f1_u003b((&param));
    let _e377 = light_2;
    param_1 = _e377;
    let _e378 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e376 + _e378);
    let _e380 = (*c_2);
    let _e381 = airColor;
    param_2 = _e381;
    let _e382 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e383 = air;
    return mix(_e380, _e382, vec3(_e383));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e330 = unnamed_1.bakedLight[0i];
    let _e333 = (*x);
    let _e334 = (*y);
    let _e337 = textureLoad(environmentMapTexture, (vec2<i32>(_e330.xy) + vec2<i32>(_e333, _e334)), 0i);
    return _e337;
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
    var phi_3681_: bool;
    var phi_3688_: bool;

    let _e349 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e349.xyz);
    phi_3681_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e356 = unnamed_1.bakedLight[0i][2u];
        phi_3681_ = (_e356 < 0.5f);
    }
    let _e359 = phi_3681_;
    phi_3688_ = _e359;
    if !(_e359) {
        let _e362 = count[0u];
        phi_3688_ = (_e362 < 1i);
    }
    let _e365 = phi_3688_;
    if _e365 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e366 = world;
    let _e369 = unnamed_1.bakedLight[1i];
    let _e374 = unnamed_1.bakedLight[2i];
    cell = ((_e366 - _e369.xyz) / _e374.xyz);
    let _e377 = count;
    last = vec3<f32>((_e377 - vec3(1i)));
    let _e381 = cell;
    let _e383 = cell;
    let _e384 = last;
    beyond = max(-(_e381), (_e383 - _e384));
    let _e388 = beyond[0u];
    let _e390 = beyond[1u];
    let _e392 = beyond[2u];
    if (max(_e388, max(_e390, _e392)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e396 = cell;
    let _e400 = last;
    at = vec3<i32>(clamp(floor((_e396 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e400));
    let _e406 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e406) / 8i);
    let _e410 = at[2u];
    let _e412 = count[1u];
    let _e415 = at[1u];
    let _e418 = count[0u];
    let _e421 = at[0u];
    index = ((((_e410 * _e412) + _e415) * _e418) + _e421);
    let _e423 = index;
    let _e424 = columns;
    x_1 = ((_e423 - (i32(floor((f32(_e423) / f32(_e424)))) * _e424)) * 8i);
    let _e436 = unnamed_1.bakedLight[1i][3u];
    let _e438 = index;
    let _e439 = columns;
    y_1 = (i32(_e436) + ((_e438 / _e439) * 9i));
    let _e443 = x_1;
    param_3 = (_e443 + 3i);
    let _e445 = y_1;
    param_4 = _e445;
    let _e446 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e446.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e449 = (*n);
    across = vec4<f32>(1f, _e449.x, _e449.y, _e449.z);
    let _e454 = x_1;
    param_5 = _e454;
    let _e455 = y_1;
    param_6 = _e455;
    let _e456 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e457 = across;
    let _e459 = x_1;
    param_7 = (_e459 + 1i);
    let _e461 = y_1;
    param_8 = _e461;
    let _e462 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e463 = across;
    let _e465 = x_1;
    param_9 = (_e465 + 2i);
    let _e467 = y_1;
    param_10 = _e467;
    let _e468 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e469 = across;
    light_3 = vec3<f32>(dot(_e456, _e457), dot(_e462, _e463), dot(_e468, _e469));
    let _e472 = light_3;
    let _e476 = unnamed_1.skyLight[1i];
    let _e481 = unnamed.sun[3u];
    param_11 = ((max(_e472, vec3<f32>(0f, 0f, 0f)) * _e476.xyz) * _e481);
    let _e483 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e483;
}

fn debugDraw_u0028_() -> i32 {
    let _e327 = surfaceMode[2u];
    return i32(_e327);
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
    let _e341 = (*view);
    if (_e341 == 1i) {
        let _e343 = (*base);
        param_12 = _e343;
        let _e344 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e344;
    } else {
        let _e345 = (*view);
        if (_e345 == 2i) {
            let _e347 = (*n_1);
            c_3 = clamp(((_e347 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e354 = (*view);
            if (_e354 == 3i) {
                let _e356 = (*roughness);
                c_3 = vec3(_e356);
            } else {
                let _e358 = (*view);
                if (_e358 == 4i) {
                    let _e360 = world;
                    let _e362 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e360, _e362.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e371 = (*view);
                    if (_e371 == 5i) {
                        let _e373 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e373 + 1i)) * 10368889u) & 16777215u);
                        let _e378 = id;
                        let _e382 = id;
                        let _e387 = id;
                        c_3 = (vec3<f32>(f32((_e378 >> u32(16i))), f32(((_e382 >> u32(8i)) & 255u)), f32((_e387 & 255u))) / vec3(255f));
                    } else {
                        let _e393 = (*view);
                        if (_e393 == 6i) {
                            let _e395 = (*direct);
                            param_13 = _e395;
                            let _e396 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e396;
                        } else {
                            let _e397 = (*view);
                            if (_e397 == 7i) {
                                let _e399 = (*indirect);
                                param_14 = _e399;
                                let _e400 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e400;
                            } else {
                                let _e401 = (*view);
                                if (_e401 == 8i) {
                                    let _e403 = (*reflection);
                                    param_15 = _e403;
                                    let _e404 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e404;
                                } else {
                                    let _e405 = (*view);
                                    if (_e405 == 9i) {
                                        let _e407 = (*shadow);
                                        c_3 = vec3(_e407);
                                    } else {
                                        let _e409 = (*view);
                                        if (_e409 == 12i) {
                                            let _e411 = (*n_1);
                                            param_16 = _e411;
                                            let _e412 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e412;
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
    let _e413 = c_3;
    return vec4<f32>(_e413.x, _e413.y, _e413.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e332 = unnamed_1.rainMap[2i][1u];
    side = i32(_e332);
    let _e334 = side;
    let _e336 = (*at_1);
    (*at_1) = (_e336 & vec2((_e334 - 1i)));
    let _e339 = (*layer);
    let _e340 = side;
    let _e346 = (*at_1)[0u];
    let _e351 = (*at_1)[1u];
    let _e353 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e339 * (_e340 >> u32(2i)))) + (_e346 >> u32(2i))), _e351), 0i);
    let _e355 = (*at_1)[0u];
    let _e356 = (_e355 & 3i);
    return select(select(select(_e353[0i], _e353[1i], (1i == _e356)), _e353[2i], (2i == _e356)), _e353[3i], (3i == _e356));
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
    var phi_2669_: bool;

    let _e347 = (*layer_1);
    if (_e347 == 0i) {
        let _e352 = unnamed_1.rainMap[2i][2u];
        local_2 = _e352;
    } else {
        let _e356 = unnamed_1.rainMap[2i][3u];
        local_2 = _e356;
    }
    let _e357 = local_2;
    if (_e357 < 0.5f) {
        return 0f;
    }
    let _e359 = (*layer_1);
    let _e362 = unnamed_1.rainMap[_e359];
    window = _e362;
    let _e363 = (*p);
    let _e365 = window;
    let _e368 = (*p)[1u];
    let _e374 = unnamed_1.rainMap[2i][0u];
    let _e377 = (*n_2);
    at_2 = ((((_e363.xz + (_e365.zw * _e368)) / vec2(_e374)) + (_e377.xz * 1.5f)) - vec2(0.5f));
    let _e384 = (*p)[1u];
    let _e388 = unnamed_1.rainMap[2i][0u];
    let _e391 = (*n_2)[1u];
    height = (_e384 + ((1.5f * _e388) * _e391));
    let _e394 = at_2;
    first = floor(_e394);
    let _e396 = first;
    let _e397 = window;
    inside = (_e396 - _e397.xy);
    let _e400 = inside;
    let _e402 = any((_e400 < vec2<f32>(0f, 0f)));
    phi_2669_ = _e402;
    if !(_e402) {
        let _e404 = inside;
        let _e408 = unnamed_1.rainMap[2i][1u];
        phi_2669_ = any((_e404 >= vec2((_e408 - 1f))));
    }
    let _e414 = phi_2669_;
    if _e414 {
        return 0f;
    }
    let _e415 = first;
    texel = vec2<i32>(_e415);
    let _e417 = at_2;
    let _e418 = first;
    f = (_e417 - _e418);
    let _e420 = texel;
    param_17 = _e420;
    let _e421 = (*layer_1);
    param_18 = _e421;
    let _e422 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e423 = texel;
    param_19 = (_e423 + vec2<i32>(1i, 0i));
    let _e425 = (*layer_1);
    param_20 = _e425;
    let _e426 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e427 = texel;
    param_21 = (_e427 + vec2<i32>(0i, 1i));
    let _e429 = (*layer_1);
    param_22 = _e429;
    let _e430 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e431 = texel;
    param_23 = (_e431 + vec2<i32>(1i, 1i));
    let _e433 = (*layer_1);
    param_24 = _e433;
    let _e434 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e422, _e426, _e430, _e434);
    let _e436 = above;
    let _e437 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e436 > vec4(_e437)));
    let _e442 = covered[0u];
    let _e444 = covered[1u];
    let _e446 = f[0u];
    let _e449 = covered[2u];
    let _e451 = covered[3u];
    let _e453 = f[0u];
    let _e456 = f[1u];
    return mix(mix(_e442, _e444, _e446), mix(_e449, _e451, _e453), _e456);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e330 = (*v);
    let _e331 = (*v);
    length2_ = dot(_e330, _e331);
    let _e333 = length2_;
    if (_e333 > 0.00000000000000000001f) {
        let _e335 = (*v);
        let _e336 = length2_;
        local_3 = (_e335 * inverseSqrt(_e336));
    } else {
        let _e339 = (*fallback);
        local_3 = _e339;
    }
    let _e340 = local_3;
    return _e340;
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

    let _e340 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e340);
    let _e344 = unnamed_1.weatherData[2i];
    let _e349 = unnamed_1.weatherData[3i][3u];
    slant = (_e344.xy / vec2(max(_e349, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e353 = i;
        if (_e353 < 8i) {
            let _e355 = i;
            let _e356 = count_1;
            if (_e355 >= _e356) {
                break;
            }
            let _e358 = i;
            let _e363 = unnamed_1.weatherData[(4i + (2i * _e358))];
            lo = _e363.xyz;
            let _e365 = i;
            let _e370 = unnamed_1.weatherData[(5i + (2i * _e365))];
            hi = _e370.xyz;
            let _e373 = lo[1u];
            let _e375 = (*p_1)[1u];
            h = (_e373 - _e375);
            let _e377 = h;
            if (_e377 < 0f) {
                continue;
            }
            let _e379 = (*p_1);
            let _e381 = slant;
            let _e382 = h;
            q = (_e379.xz - (_e381 * _e382));
            let _e386 = q[0u];
            let _e388 = lo[0u];
            let _e391 = hi[0u];
            let _e393 = q[0u];
            let _e397 = q[1u];
            let _e399 = lo[2u];
            let _e402 = hi[2u];
            let _e404 = q[1u];
            inside_1 = min(min((_e386 - _e388), (_e391 - _e393)), min((_e397 - _e399), (_e402 - _e404)));
            let _e408 = h;
            edge = (0.08f + (0.03f * _e408));
            let _e411 = cover;
            let _e412 = edge;
            let _e414 = edge;
            let _e415 = inside_1;
            cover = max(_e411, smoothstep(-(_e412), _e414, _e415));
            continue;
        } else {
            break;
        }
        continuing {
            let _e418 = i;
            i = (_e418 + 1i);
        }
    }
    let _e420 = cover;
    return _e420;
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

    let _e342 = unnamed_1.weatherData[1i][2u];
    flash = _e342;
    let _e343 = flash;
    if (NO_WEATHER || (_e343 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e346 = world;
    param_25 = _e346;
    let _e347 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e348 = surfaceNormal;
    param_26 = _e348;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e349 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e350 = world;
    param_28 = _e350;
    param_29 = _e349;
    param_30 = 0i;
    let _e351 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e347, _e351);
    let _e353 = cover_1;
    open = (1f - (0.75f * _e353));
    let _e356 = flash;
    let _e357 = open;
    let _e361 = unnamed_1.weatherData[3i];
    let _e364 = (*base_1);
    let _e366 = (*metallic);
    let _e369 = (*ao);
    let _e372 = (*n_3)[1u];
    return (((((_e361.xyz * (_e356 * _e357)) * _e364) * (1f - _e366)) * _e369) * (0.35f + (0.65f * max(_e372, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e328 = (*uv_1);
    let _e329 = (*pitch);
    let _e334 = (*pitch);
    return ((vec2(1f) + (_e328 * (_e329 - 2f))) / vec2(_e334));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3203_: bool;

    let _e328 = (*ray);
    a = abs(_e328);
    let _e331 = a[0u];
    let _e333 = a[1u];
    let _e334 = (_e331 >= _e333);
    phi_3203_ = _e334;
    if _e334 {
        let _e336 = a[0u];
        let _e338 = a[2u];
        phi_3203_ = (_e336 >= _e338);
    }
    let _e341 = phi_3203_;
    if _e341 {
        let _e343 = (*ray)[0u];
        return select(1i, 0i, (_e343 >= 0f));
    }
    let _e347 = a[1u];
    let _e349 = a[2u];
    if (_e347 >= _e349) {
        let _e352 = (*ray)[1u];
        return select(3i, 2i, (_e352 >= 0f));
    }
    let _e356 = (*ray)[2u];
    return select(5i, 4i, (_e356 >= 0f));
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

    let _e336 = (*d_1);
    param_31 = _e336;
    let _e337 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e337;
    let _e338 = face;
    if (_e338 < 2i) {
        let _e340 = face;
        if (_e340 == 0i) {
            let _e343 = (*d_1)[2u];
            local_4 = -(_e343);
        } else {
            let _e346 = (*d_1)[2u];
            local_4 = _e346;
        }
        let _e347 = local_4;
        let _e349 = (*d_1)[1u];
        let _e353 = (*d_1)[0u];
        st = (vec2<f32>(_e347, -(_e349)) / vec2(abs(_e353)));
    } else {
        let _e357 = face;
        if (_e357 < 4i) {
            let _e360 = (*d_1)[0u];
            let _e361 = face;
            if (_e361 == 2i) {
                let _e364 = (*d_1)[2u];
                local_5 = _e364;
            } else {
                let _e366 = (*d_1)[2u];
                local_5 = -(_e366);
            }
            let _e368 = local_5;
            let _e371 = (*d_1)[1u];
            st = (vec2<f32>(_e360, _e368) / vec2(abs(_e371)));
        } else {
            let _e375 = face;
            if (_e375 == 4i) {
                let _e378 = (*d_1)[0u];
                local_6 = _e378;
            } else {
                let _e380 = (*d_1)[0u];
                local_6 = -(_e380);
            }
            let _e382 = local_6;
            let _e384 = (*d_1)[1u];
            let _e388 = (*d_1)[2u];
            st = (vec2<f32>(_e382, -(_e384)) / vec2(abs(_e388)));
        }
    }
    let _e392 = face;
    let _e395 = st;
    param_32 = ((_e395 * 0.5f) + vec2(0.5f));
    let _e399 = (*pitch_1);
    param_33 = _e399;
    let _e400 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e392), 0f) + _e400);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e335 = unnamed_1.localLights[0i][2u];
    c_4 = _e335;
    let _e339 = unnamed_1.localLights[0i][3u];
    s = _e339;
    let _e340 = c_4;
    let _e342 = (*direction)[0u];
    let _e344 = s;
    let _e346 = (*direction)[2u];
    let _e350 = (*direction)[1u];
    let _e351 = s;
    let _e353 = (*direction)[0u];
    let _e355 = c_4;
    let _e357 = (*direction)[2u];
    param_34 = vec3<f32>(((_e340 * _e342) - (_e344 * _e346)), _e350, ((_e351 * _e353) + (_e355 * _e357)));
    let _e361 = (*pitch_2);
    param_35 = _e361;
    let _e362 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e362;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e329 = (*face_1);
    let _e330 = (*layer_2);
    let _e335 = (*grid);
    let _e337 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e329 + vec2<f32>(0f, (6f + (8f * _e330)))) / _e335), 0f);
    return _e337.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e333 = (*roughness_1);
    row = (_e333 * 5f);
    let _e335 = (*face_2);
    let _e336 = row;
    let _e338 = (*layer_3);
    lo_1 = (_e335 + vec2<f32>(0f, (floor(_e336) + (8f * _e338))));
    let _e343 = (*face_2);
    let _e344 = row;
    let _e346 = (*layer_3);
    hi_1 = (_e343 + vec2<f32>(0f, (ceil(_e344) + (8f * _e346))));
    let _e351 = lo_1;
    let _e352 = (*grid_1);
    let _e354 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e351 / _e352), 0f);
    let _e356 = hi_1;
    let _e357 = (*grid_1);
    let _e359 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e356 / _e357), 0f);
    let _e361 = row;
    return mix(_e354.xyz, _e359.xyz, vec3(fract(_e361)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e336 = (*i_1);
    let _e341 = unnamed_1.reflectionData[(4i + (2i * _e336))];
    center = _e341.xyz;
    let _e343 = (*i_1);
    let _e348 = unnamed_1.reflectionData[(5i + (2i * _e343))];
    extents = _e348.xyz;
    let _e350 = center;
    let _e351 = extents;
    let _e353 = (*p_2);
    low = ((_e350 - _e351) - _e353);
    let _e355 = center;
    let _e356 = extents;
    let _e358 = (*p_2);
    high = ((_e355 + _e356) - _e358);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e360 = axis;
        if (_e360 < 3i) {
            let _e362 = axis;
            let _e364 = (*r)[_e362];
            if (abs(_e364) >= 0.000001f) {
                let _e367 = t;
                let _e368 = axis;
                let _e370 = low[_e368];
                let _e371 = axis;
                let _e373 = (*r)[_e371];
                let _e375 = axis;
                let _e377 = high[_e375];
                let _e378 = axis;
                let _e380 = (*r)[_e378];
                t = min(_e367, max((_e370 / _e373), (_e377 / _e380)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e384 = axis;
            axis = (_e384 + 1i);
        }
    }
    let _e386 = t;
    if (_e386 < 100000000000000000000000000000f) {
        let _e388 = (*p_2);
        let _e389 = (*r);
        let _e390 = t;
        let _e394 = center;
        local_7 = ((_e388 + (_e389 * max(_e390, 0f))) - _e394);
    } else {
        let _e396 = (*r);
        local_7 = _e396;
    }
    let _e397 = local_7;
    return _e397;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e333 = (*i_2);
    let _e338 = unnamed_1.reflectionData[(4i + (2i * _e333))];
    shape = _e338;
    let _e339 = (*i_2);
    let _e344 = unnamed_1.reflectionData[(5i + (2i * _e339))];
    size = _e344;
    let _e345 = size;
    let _e347 = (*p_3);
    let _e348 = shape;
    inside_2 = (_e345.xyz - abs((_e347 - _e348.xyz)));
    let _e354 = inside_2[0u];
    let _e356 = inside_2[1u];
    let _e358 = inside_2[2u];
    margin = min(_e354, min(_e356, _e358));
    let _e361 = margin;
    if (_e361 <= 0f) {
        return 0f;
    }
    let _e364 = shape[3u];
    if (_e364 > 0f) {
        let _e366 = margin;
        let _e368 = shape[3u];
        local_8 = min((_e366 / _e368), 1f);
    } else {
        local_8 = 1f;
    }
    let _e371 = local_8;
    return _e371;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e329 = (*d_2);
    a_1 = abs(_e329);
    let _e331 = (*d_2);
    let _e334 = a_1[0u];
    let _e336 = a_1[1u];
    let _e339 = a_1[2u];
    p_4 = (_e331.xy / vec2(((_e334 + _e336) + _e339)));
    let _e344 = (*d_2)[2u];
    if (_e344 < 0f) {
        let _e346 = p_4;
        let _e352 = p_4[0u];
        let _e356 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e346.yx)) * vec2<f32>(select(-1f, 1f, (_e352 >= 0f)), select(-1f, 1f, (_e356 >= 0f))));
    }
    let _e361 = p_4;
    return ((_e361 * 0.5f) + vec2(0.5f));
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

    let _e374 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e374.xyz);
    let _e378 = count_2[0u];
    if (_e378 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e382 = unnamed_1.bakedLight[2i];
    spacing = _e382.xyz;
    let _e384 = count_2;
    last_1 = vec3<f32>((_e384 - vec3(1i)));
    let _e388 = world;
    let _e391 = unnamed_1.bakedLight[1i];
    let _e394 = spacing;
    cell_1 = ((_e388 - _e391.xyz) / _e394);
    let _e396 = cell_1;
    let _e398 = cell_1;
    let _e399 = last_1;
    beyond_1 = max(max(-(_e396), (_e398 - _e399)), vec3<f32>(0f, 0f, 0f));
    let _e404 = beyond_1[0u];
    let _e406 = beyond_1[1u];
    let _e408 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e404, max(_e406, _e408)))), 1f);
    let _e414 = inside_3;
    if (_e414 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e417 = spacing[0u];
    let _e419 = spacing[1u];
    let _e421 = spacing[2u];
    nearest = min(_e417, min(_e419, _e421));
    let _e424 = world;
    let _e425 = (*n_4);
    let _e427 = (*v_1);
    let _e431 = nearest;
    from_ = (_e424 + ((((_e425 * 0.6f) + (_e427 * 0.4f)) * 0.25f) * _e431));
    let _e434 = cell_1;
    let _e436 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e434), vec3<f32>(0f, 0f, 0f), _e436));
    let _e439 = cell_1;
    let _e440 = low_1;
    part = clamp((_e439 - vec3<f32>(_e440)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e447 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e447) / 8i);
    let _e450 = (*n_4);
    across_1 = vec4<f32>(1f, _e450.x, _e450.y, _e450.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e455 = i_3;
        if (_e455 < 8i) {
            let _e457 = i_3;
            let _e459 = i_3;
            let _e463 = i_3;
            corner = vec3<i32>((_e457 & 1i), ((_e459 >> u32(1i)) & 1i), (_e463 >> u32(2i)));
            let _e467 = part;
            let _e470 = part;
            let _e471 = corner;
            share = mix((vec3(1f) - _e467), _e470, vec3<f32>(_e471));
            let _e475 = share[0u];
            let _e477 = share[1u];
            let _e480 = share[2u];
            weight = ((_e475 * _e477) * _e480);
            let _e482 = weight;
            if (_e482 < 0.0001f) {
                continue;
            }
            let _e484 = low_1;
            let _e485 = corner;
            let _e487 = count_2;
            at_3 = min((_e484 + _e485), (_e487 - vec3(1i)));
            let _e492 = at_3[2u];
            let _e494 = count_2[1u];
            let _e497 = at_3[1u];
            let _e500 = count_2[0u];
            let _e503 = at_3[0u];
            index_1 = ((((_e492 * _e494) + _e497) * _e500) + _e503);
            let _e505 = index_1;
            let _e506 = columns_1;
            x_2 = ((_e505 - (i32(floor((f32(_e505) / f32(_e506)))) * _e506)) * 8i);
            let _e518 = unnamed_1.bakedLight[1i][3u];
            let _e520 = index_1;
            let _e521 = columns_1;
            y_2 = (i32(_e518) + ((_e520 / _e521) * 9i));
            let _e527 = unnamed_1.bakedLight[1i];
            let _e529 = at_3;
            let _e531 = spacing;
            probe = (_e527.xyz + (vec3<f32>(_e529) * _e531));
            let _e534 = probe;
            let _e535 = world;
            param_36 = (_e534 - _e535);
            let _e537 = (*n_4);
            param_37 = _e537;
            let _e538 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e539 = (*n_4);
            facing = ((0.5f * dot(_e538, _e539)) + 0.5f);
            let _e543 = facing;
            let _e544 = facing;
            let _e547 = weight;
            weight = (_e547 * ((_e543 * _e544) + 0.05f));
            let _e549 = from_;
            let _e550 = probe;
            away_1 = (_e549 - _e550);
            let _e552 = away_1;
            range = length(_e552);
            let _e554 = x_2;
            let _e556 = y_2;
            let _e562 = away_1;
            param_38 = _e562;
            let _e563 = (*n_4);
            param_39 = _e563;
            let _e564 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e564;
            let _e565 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e554), f32((_e556 + 1i))) + vec2(1f)) + (_e565 * 6f));
            let _e570 = unnamed_1.bakedLight[0i];
            let _e572 = tile;
            let _e574 = textureDimensions(environmentMapTexture, 0i);
            let _e578 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e570.xy + _e572) / vec2<f32>(vec2<i32>(_e574))), 0f);
            moments = _e578.xy;
            let _e580 = range;
            let _e582 = moments[0u];
            if (_e580 > _e582) {
                let _e585 = moments[1u];
                let _e587 = moments[0u];
                let _e589 = moments[0u];
                variance = abs((_e585 - (_e587 * _e589)));
                let _e593 = range;
                let _e595 = moments[0u];
                past = (_e593 - _e595);
                let _e597 = variance;
                let _e598 = variance;
                let _e599 = past;
                let _e600 = past;
                seen = (_e597 / max((_e598 + (_e599 * _e600)), 0.00000001f));
                let _e605 = seen;
                let _e606 = seen;
                let _e608 = seen;
                let _e611 = weight;
                weight = (_e611 * max(((_e605 * _e606) * _e608), 0.0001f));
            }
            let _e613 = x_2;
            param_41 = (_e613 + 3i);
            let _e615 = y_2;
            param_42 = _e615;
            let _e616 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e616.x < 0.5f) {
                let _e619 = weight;
                weight = (_e619 * 0.001f);
            }
            let _e621 = weight;
            let _e622 = x_2;
            param_43 = _e622;
            let _e623 = y_2;
            param_44 = _e623;
            let _e624 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e625 = across_1;
            let _e627 = x_2;
            param_45 = (_e627 + 1i);
            let _e629 = y_2;
            param_46 = _e629;
            let _e630 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e631 = across_1;
            let _e633 = x_2;
            param_47 = (_e633 + 2i);
            let _e635 = y_2;
            param_48 = _e635;
            let _e636 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e637 = across_1;
            let _e642 = light_4;
            light_4 = (_e642 + (max(vec3<f32>(dot(_e624, _e625), dot(_e630, _e631), dot(_e636, _e637)), vec3<f32>(0f, 0f, 0f)) * _e621));
            let _e644 = weight;
            let _e645 = total;
            total = (_e645 + _e644);
            continue;
        } else {
            break;
        }
        continuing {
            let _e647 = i_3;
            i_3 = (_e647 + 1i);
        }
    }
    let _e649 = light_4;
    let _e650 = total;
    let _e653 = (_e649 / vec3(max(_e650, 0.000000000001f)));
    let _e654 = inside_3;
    return vec4<f32>(_e653.x, _e653.y, _e653.z, _e654);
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
    let _e342 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e342);
    let _e344 = chart;
    let _e345 = width;
    let _e356 = unnamed_1.bakedLight[2i][3u];
    let _e358 = chart;
    let _e359 = width;
    param_49 = (_e344 - (i32(floor((f32(_e344) / f32(_e345)))) * _e345));
    param_50 = (i32(_e356) + (_e358 / _e359));
    let _e362 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e362;
    let _e365 = unnamed_1.bakedLight[0i];
    let _e367 = place;
    let _e372 = place;
    at_4 = (((_e365.xy + _e367.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e372.zw - vec2(1f))));
    let _e378 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e378));
    let _e381 = at_4;
    let _e382 = size_1;
    let _e384 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e381 / _e382), 0f);
    light_5 = _e384.xyz;
    let _e386 = at_4;
    let _e390 = unnamed_1.bakedLight[0i][3u];
    let _e393 = size_1;
    let _e395 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e386 + vec2<f32>(0f, _e390)) / _e393), 0f);
    from_1 = _e395.xyz;
    let _e397 = from_1;
    let _e398 = surfaceNormal;
    param_51 = _e398;
    let _e399 = (*n_5);
    param_52 = _e399;
    let _e400 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e397, _e400), 0f));
    let _e404 = light_5;
    let _e405 = from_1;
    let _e406 = (*n_5);
    let _e409 = flatLight;
    return (_e404 * clamp(((1f + dot(_e405, _e406)) / _e409), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_6122_: bool;

    phi_6122_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e336 = unnamed_1.bakedLight[0i][2u];
        phi_6122_ = (_e336 < 0.5f);
    }
    let _e339 = phi_6122_;
    if _e339 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e342 = unnamed_1.skyLight[1i];
    let _e343 = _e342.xyz;
    if false {
        let _e348 = (*n_6);
        param_53 = _e348;
        let _e349 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e349.x, _e349.y, _e349.z, 1f);
    } else {
        let _e354 = (*n_6);
        param_54 = _e354;
        let _e355 = (*v_2);
        param_55 = _e355;
        let _e356 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e356;
    }
    let _e357 = local_9;
    return (vec4<f32>(_e343.x, _e343.y, _e343.z, 1f) * _e357);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5615_: bool;

    phi_5615_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e330 = unnamed_1.reflectionData[3i][0u];
        phi_5615_ = (_e330 < 0.5f);
    }
    let _e333 = phi_5615_;
    if _e333 {
        return 1f;
    }
    let _e334 = gl_FragCoord_1;
    let _e337 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e334.xy), 0i);
    return _e337.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e328 = (*ndc_1);
    uv_2 = ((_e328.xy * 0.5f) + vec2(0.5f));
    let _e334 = uv_2[1u];
    uv_2[1u] = (1f - _e334);
    let _e337 = uv_2;
    return _e337;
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
    var phi_4990_: bool;
    var phi_4997_: bool;
    var phi_5005_: bool;
    var phi_5012_: bool;
    var phi_5171_: bool;
    var phi_5192_: bool;

    let _e385 = unnamed_1.reflectionData[0i];
    settings = _e385;
    let _e388 = unnamed_1.reflectionData[1i];
    history = _e388;
    phi_4990_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e393 = unnamed_1.reflectionData[3i][1u];
        phi_4990_ = (_e393 < 0.5f);
    }
    let _e396 = phi_4990_;
    phi_4997_ = _e396;
    if !(_e396) {
        let _e399 = history[2u];
        phi_4997_ = (_e399 < 0.5f);
    }
    let _e402 = phi_4997_;
    phi_5005_ = _e402;
    if !(_e402) {
        let _e404 = (*roughness_2);
        let _e406 = history[0u];
        phi_5005_ = (_e404 >= _e406);
    }
    let _e409 = phi_5005_;
    phi_5012_ = _e409;
    if !(_e409) {
        let _e412 = settings[0u];
        phi_5012_ = (_e412 <= 0f);
    }
    let _e415 = phi_5012_;
    if _e415 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e416 = (*v_3);
    let _e418 = (*n_7);
    r_1 = reflect(-(_e416), _e418);
    let _e421 = history[0u];
    let _e424 = history[0u];
    let _e425 = (*roughness_2);
    let _e428 = r_1;
    let _e429 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e421), _e424, _e425)) * (1f - smoothstep(0.55f, 0.9f, dot(_e428, _e429))));
    let _e434 = fade;
    if (_e434 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e437 = settings[1u];
    reach_1 = _e437;
    let _e439 = settings[3u];
    thickness = _e439;
    let _e441 = settings[2u];
    steps = i32(_e441);
    let _e444 = unnamed.camera;
    let _e446 = world;
    eyeDistance = distance(_e444.xyz, _e446);
    let _e448 = world;
    let _e449 = (*n_7);
    let _e450 = eyeDistance;
    start = (_e448 + (_e449 * max(0.01f, (0.002f * _e450))));
    let _e457 = unnamed_1.reflectionMatrices[0i];
    let _e458 = start;
    origin = (_e457 * vec4<f32>(_e458.x, _e458.y, _e458.z, 1f));
    let _e466 = unnamed_1.reflectionMatrices[0i];
    let _e467 = r_1;
    along = (_e466 * vec4<f32>(_e467.x, _e467.y, _e467.z, 0f));
    let _e474 = history[1u];
    if (_e474 < 0f) {
        local_10 = 0f;
    } else {
        let _e476 = gl_FragCoord_1;
        let _e479 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e476.xy + vec2((5.588238f * _e479))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e487 = local_10;
    early = _e487;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e488 = k;
        if (_e488 <= 64i) {
            let _e490 = k;
            let _e491 = steps;
            if (_e490 > _e491) {
                break;
            }
            let _e493 = k;
            let _e495 = early;
            let _e497 = steps;
            f_1 = ((f32(_e493) - _e495) / f32(_e497));
            let _e500 = reach_1;
            let _e501 = f_1;
            let _e503 = f_1;
            t_1 = ((_e500 * _e501) * _e503);
            let _e505 = origin;
            let _e506 = along;
            let _e507 = t_1;
            clip = (_e505 + (_e506 * _e507));
            let _e511 = clip[3u];
            if (_e511 <= 0f) {
                break;
            }
            let _e513 = clip;
            let _e516 = clip[3u];
            ndc_2 = (_e513.xyz / vec3(_e516));
            let _e519 = ndc_2;
            let _e523 = any((abs(_e519.xy) > vec2<f32>(1f, 1f)));
            phi_5171_ = _e523;
            if !(_e523) {
                let _e526 = ndc_2[2u];
                phi_5171_ = (_e526 > 1f);
            }
            let _e529 = phi_5171_;
            if _e529 {
                break;
            }
            let _e530 = ndc_2;
            param_56 = _e530;
            let _e531 = historyUV_u0028_vf3_u003b((&param_56));
            let _e532 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e531, 0f);
            d_3 = _e532.x;
            let _e534 = d_3;
            let _e535 = (_e534 < 0.9999998f);
            phi_5192_ = _e535;
            if _e535 {
                let _e536 = d_3;
                let _e538 = ndc_2[2u];
                phi_5192_ = (_e536 < _e538);
            }
            let _e541 = phi_5192_;
            if _e541 {
                let _e544 = unnamed_1.reflectionMatrices[1i];
                let _e545 = ndc_2;
                let _e546 = _e545.xy;
                let _e547 = d_3;
                h_1 = (_e544 * vec4<f32>(_e546.x, _e546.y, _e547, 1f));
                let _e553 = unnamed.camera;
                let _e555 = start;
                let _e556 = r_1;
                let _e557 = t_1;
                let _e562 = unnamed.camera;
                let _e564 = h_1;
                let _e567 = h_1[3u];
                gap_1 = (distance(_e553.xyz, (_e555 + (_e556 * _e557))) - distance(_e562.xyz, (_e564.xyz / vec3(_e567))));
                let _e572 = gap_1;
                let _e573 = thickness;
                let _e574 = t_1;
                let _e575 = last_2;
                if (_e572 < (_e573 + (_e574 - _e575))) {
                    let _e579 = t_1;
                    found = _e579;
                    break;
                }
            }
            let _e580 = t_1;
            last_2 = _e580;
            continue;
        } else {
            break;
        }
        continuing {
            let _e581 = k;
            k = (_e581 + 1i);
        }
    }
    let _e583 = found;
    if (_e583 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e585 = last_2;
    lo_2 = _e585;
    let _e586 = found;
    hi_2 = _e586;
    k_1 = 0i;
    loop {
        let _e587 = k_1;
        if (_e587 < 6i) {
            let _e589 = lo_2;
            let _e590 = hi_2;
            mid = (0.5f * (_e589 + _e590));
            let _e593 = origin;
            let _e594 = along;
            let _e595 = mid;
            clip_1 = (_e593 + (_e594 * _e595));
            let _e598 = clip_1;
            let _e601 = clip_1[3u];
            ndc_3 = (_e598.xyz / vec3(_e601));
            let _e604 = ndc_3;
            param_57 = _e604;
            let _e605 = historyUV_u0028_vf3_u003b((&param_57));
            let _e606 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e605, 0f);
            d_4 = _e606.x;
            let _e608 = d_4;
            let _e610 = ndc_3[2u];
            if (_e608 < _e610) {
                let _e612 = mid;
                hi_2 = _e612;
            } else {
                let _e613 = mid;
                lo_2 = _e613;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e614 = k_1;
            k_1 = (_e614 + 1i);
        }
    }
    let _e616 = origin;
    let _e617 = along;
    let _e618 = hi_2;
    clip_2 = (_e616 + (_e617 * _e618));
    let _e621 = clip_2;
    let _e624 = clip_2[3u];
    ndc_4 = (_e621.xyz / vec3(_e624));
    let _e627 = ndc_4;
    param_58 = _e627;
    let _e628 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e628;
    let _e629 = uv_3;
    let _e630 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e629, 0f);
    d_5 = _e630.x;
    let _e632 = d_5;
    if (_e632 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e636 = unnamed_1.reflectionMatrices[1i];
    let _e637 = ndc_4;
    let _e638 = _e637.xy;
    let _e639 = d_5;
    h_2 = (_e636 * vec4<f32>(_e638.x, _e638.y, _e639, 1f));
    let _e644 = h_2;
    let _e647 = h_2[3u];
    hit_1 = (_e644.xyz / vec3(_e647));
    let _e652 = unnamed_1.reflectionMatrices[2i];
    let _e653 = hit_1;
    before = (_e652 * vec4<f32>(_e653.x, _e653.y, _e653.z, 1f));
    let _e660 = before[3u];
    if (_e660 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e662 = before;
    let _e665 = before[3u];
    previous = (_e662.xyz / vec3(_e665));
    let _e668 = previous;
    if any((abs(_e668.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e673 = previous;
    param_59 = _e673;
    let _e674 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e674;
    let _e675 = back;
    let _e676 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e675, 0f);
    pd = _e676.x;
    let _e678 = pd;
    if (_e678 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e682 = unnamed_1.reflectionMatrices[3i];
    let _e683 = previous;
    let _e684 = _e683.xy;
    let _e685 = pd;
    ph = (_e682 * vec4<f32>(_e684.x, _e684.y, _e685, 1f));
    let _e690 = thickness;
    let _e693 = unnamed.camera;
    let _e695 = hit_1;
    tolerance = max((0.5f * _e690), (0.02f * distance(_e693.xyz, _e695)));
    let _e699 = ph;
    let _e702 = ph[3u];
    let _e705 = hit_1;
    let _e707 = tolerance;
    if (distance((_e699.xyz / vec3(_e702)), _e705) > _e707) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e709 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e709));
    let _e712 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e712));
    let _e717 = back;
    let _e718 = size_2;
    let _e721 = limit;
    let _e723 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e717, (vec2(0.5f) / _e718), _e721), 0f);
    c_5 = _e723.xyz;
    let _e725 = (*roughness_2);
    let _e726 = (*roughness_2);
    let _e728 = hi_2;
    let _e731 = unnamed.camera;
    let _e733 = hit_1;
    spread = min((((_e725 * _e726) * _e728) / max(distance(_e731.xyz, _e733), 0.1f)), 0.05f);
    let _e738 = spread;
    let _e740 = size_2[1u];
    if ((_e738 * _e740) >= 1f) {
        let _e743 = spread;
        let _e745 = size_2[1u];
        let _e748 = size_2[0u];
        let _e750 = spread;
        o = vec2<f32>(((_e743 * _e745) / _e748), _e750);
        let _e752 = back;
        let _e753 = o;
        let _e755 = size_2;
        let _e758 = limit;
        let _e760 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e752 + _e753), (vec2(0.5f) / _e755), _e758), 0f);
        let _e762 = c_5;
        c_5 = (_e762 + _e760.xyz);
        let _e764 = back;
        let _e765 = o;
        let _e767 = size_2;
        let _e770 = limit;
        let _e772 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e764 - _e765), (vec2(0.5f) / _e767), _e770), 0f);
        let _e774 = c_5;
        c_5 = (_e774 + _e772.xyz);
        let _e776 = back;
        let _e778 = o[0u];
        let _e780 = o[1u];
        let _e784 = size_2;
        let _e787 = limit;
        let _e789 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e776 + vec2<f32>(_e778, -(_e780))), (vec2(0.5f) / _e784), _e787), 0f);
        let _e791 = c_5;
        c_5 = (_e791 + _e789.xyz);
        let _e793 = back;
        let _e795 = o[0u];
        let _e798 = o[1u];
        let _e801 = size_2;
        let _e804 = limit;
        let _e806 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e793 + vec2<f32>(-(_e795), _e798)), (vec2(0.5f) / _e801), _e804), 0f);
        let _e808 = c_5;
        c_5 = (_e808 + _e806.xyz);
        let _e810 = c_5;
        c_5 = (_e810 * 0.2f);
    }
    let _e813 = surfaceMode[1u];
    if (_e813 < 0.5f) {
        let _e815 = c_5;
        param_60 = _e815;
        let _e816 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e816;
    }
    let _e819 = unnamed.sun[3u];
    let _e821 = c_5;
    c_5 = (_e821 / vec3(max(_e819, 0.000001f)));
    let _e824 = uv_3;
    let _e825 = uv_3;
    let _e829 = back;
    let _e830 = back;
    edge_1 = min(min(_e824, (vec2(1f) - _e825)), min(_e829, (vec2(1f) - _e830)));
    let _e835 = fade;
    let _e837 = edge_1[0u];
    let _e839 = edge_1[1u];
    confidence = (_e835 * smoothstep(0f, 0.06f, min(_e837, _e839)));
    let _e843 = hi_2;
    let _e844 = reach_1;
    let _e848 = confidence;
    confidence = (_e848 * (1f - smoothstep(0.75f, 1f, (_e843 / _e844))));
    let _e850 = c_5;
    let _e851 = max(_e850, vec3<f32>(0f, 0f, 0f));
    let _e852 = confidence;
    let _e854 = settings[0u];
    return vec4<f32>(_e851.x, _e851.y, _e851.z, (_e852 * _e854));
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

    let _e396 = unnamed_1.localLights[0i][1u];
    intensity = _e396;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e397 = (*n_8);
    param_61 = _e397;
    let _e398 = (*v_4);
    param_62 = _e398;
    let _e399 = (*roughness_3);
    param_63 = _e399;
    let _e400 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e400;
    let _e401 = screenOcclusion_u0028_();
    let _e402 = (*ao_1);
    (*ao_1) = (_e402 * _e401);
    let _e404 = (*n_8);
    param_64 = _e404;
    let _e405 = (*v_4);
    param_65 = _e405;
    let _e406 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e406;
    let _e407 = intensity;
    if (_e407 < 0f) {
        let _e409 = baked;
        let _e412 = baked[3u];
        let _e415 = (*base_2);
        let _e417 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e409.xyz, vec3(_e412)) * _e415) * (1f - _e417));
        let _e421 = traced[3u];
        if (_e421 > 0f) {
            let _e423 = (*n_8);
            let _e424 = (*v_4);
            nv = clamp(dot(_e423, _e424), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e427 = (*roughness_3);
            let _e428 = c0_;
            let _e430 = c1_;
            q_1 = ((_e428 * _e427) + _e430);
            let _e433 = q_1[0u];
            let _e435 = q_1[0u];
            let _e437 = nv;
            let _e442 = q_1[0u];
            let _e445 = q_1[1u];
            a004_ = ((min((_e433 * _e435), exp2((-9.28f * _e437))) * _e442) + _e445);
            let _e447 = a004_;
            let _e449 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e447) + _e449.zw);
            let _e452 = traced;
            let _e455 = traced[3u];
            let _e457 = (*base_2);
            let _e458 = (*metallic_1);
            let _e462 = ab[0u];
            let _e465 = ab[1u];
            let _e469 = (*ao_1);
            (*reflection_1) = (((_e452.xyz * _e455) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e457, vec3(_e458)) * _e462) + vec3(_e465))) * _e469);
        }
        let _e471 = ambient;
        let _e472 = (*ao_1);
        let _e474 = (*reflection_1);
        return ((_e471 * _e472) + _e474);
    }
    let _e479 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e479, 1f);
    let _e481 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e481));
    let _e484 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e484).x) / 6f);
    let _e492 = unnamed_1.bakedLight[3i][3u];
    if (_e492 > 0f) {
        let _e497 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e497;
        let _e498 = textureDimensions(environmentMapTexture, 0i);
        let _e501 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e498)) / vec2(_e501));
    }
    let _e504 = (*v_4);
    let _e506 = (*n_8);
    r_2 = reflect(-(_e504), _e506);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e511 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e511);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e513 = i_4;
        if (_e513 < 4i) {
            let _e515 = i_4;
            let _e516 = probes;
            let _e518 = rest;
            if ((_e515 >= _e516) || (_e518 <= 0f)) {
                break;
            }
            let _e521 = i_4;
            param_66 = _e521;
            let _e522 = world;
            param_67 = _e522;
            let _e523 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e524 = rest;
            w = min(_e523, _e524);
            let _e526 = w;
            if (_e526 <= 0f) {
                continue;
            }
            let _e528 = w;
            let _e529 = i_4;
            let _e535 = unnamed_1.reflectionData[(5i + (2i * _e529))][3u];
            scale = (_e528 * _e535);
            let _e537 = scale;
            let _e538 = i_4;
            param_68 = _e538;
            let _e539 = world;
            param_69 = _e539;
            let _e540 = r_2;
            param_70 = _e540;
            let _e541 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e541;
            let _e542 = pitch_3;
            param_72 = _e542;
            let _e543 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e544 = i_4;
            param_73 = _e543;
            param_74 = f32((_e544 + 1i));
            let _e547 = (*roughness_3);
            param_75 = _e547;
            let _e548 = grid_2;
            param_76 = _e548;
            let _e549 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e551 = prefiltered;
            prefiltered = (_e551 + (_e549 * _e537));
            let _e553 = scale;
            let _e554 = (*n_8);
            param_77 = _e554;
            let _e555 = pitch_3;
            param_78 = _e555;
            let _e556 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e557 = i_4;
            param_79 = _e556;
            param_80 = f32((_e557 + 1i));
            let _e560 = grid_2;
            param_81 = _e560;
            let _e561 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e563 = irradianceOverPi;
            irradianceOverPi = (_e563 + (_e561 * _e553));
            let _e565 = w;
            let _e566 = rest;
            rest = (_e566 - _e565);
            continue;
        } else {
            break;
        }
        continuing {
            let _e568 = i_4;
            i_4 = (_e568 + 1i);
        }
    }
    let _e570 = rest;
    if (_e570 > 0f) {
        let _e572 = rest;
        let _e573 = intensity;
        let _e575 = r_2;
        param_82 = _e575;
        let _e576 = pitch_3;
        param_83 = _e576;
        let _e577 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e577;
        param_85 = 0f;
        let _e578 = (*roughness_3);
        param_86 = _e578;
        let _e579 = grid_2;
        param_87 = _e579;
        let _e580 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e582 = prefiltered;
        prefiltered = (_e582 + (_e580 * (_e572 * _e573)));
        let _e584 = rest;
        let _e585 = intensity;
        let _e587 = (*n_8);
        param_88 = _e587;
        let _e588 = pitch_3;
        param_89 = _e588;
        let _e589 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e589;
        param_91 = 0f;
        let _e590 = grid_2;
        param_92 = _e590;
        let _e591 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e593 = irradianceOverPi;
        irradianceOverPi = (_e593 + (_e591 * (_e584 * _e585)));
    }
    let _e596 = baked[3u];
    if (_e596 > 0f) {
        let _e598 = baked;
        let _e601 = irradianceOverPi;
        dark = min(1f, (dot(_e598.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e601, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e606 = dark;
        let _e608 = baked[3u];
        let _e610 = prefiltered;
        prefiltered = (_e610 * mix(1f, _e606, _e608));
        let _e612 = irradianceOverPi;
        let _e613 = baked;
        let _e616 = baked[3u];
        irradianceOverPi = mix(_e612, _e613.xyz, vec3(_e616));
    }
    let _e619 = prefiltered;
    let _e620 = traced;
    let _e623 = traced[3u];
    prefiltered = mix(_e619, _e620.xyz, vec3(_e623));
    let _e626 = (*n_8);
    let _e627 = (*v_4);
    let _e630 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e626, _e627), 0f, 1f), _e630);
    let _e632 = pitch_3;
    param_94 = _e632;
    let _e633 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e633;
    let _e634 = lut;
    let _e636 = grid_2;
    let _e638 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e634 + vec2<f32>(0f, 7f)) / _e636), 0f);
    ab_1 = _e638.xy;
    let _e640 = (*base_2);
    let _e641 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e640, vec3(_e641));
    let _e644 = f0_;
    let _e646 = ab_1[0u];
    let _e649 = ab_1[1u];
    f_2 = ((_e644 * _e646) + vec3(_e649));
    let _e652 = (*ao_1);
    let _e653 = prefiltered;
    let _e655 = f_2;
    (*reflection_1) = ((_e653 * _e652) * _e655);
    let _e657 = (*reflection_1);
    let _e658 = (*ao_1);
    let _e659 = irradianceOverPi;
    let _e661 = (*base_2);
    let _e663 = (*metallic_1);
    let _e666 = f_2;
    return (_e657 + ((((_e659 * _e658) * _e661) * (1f - _e663)) * (vec3(1f) - _e666)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_11: f32;

    let _e328 = (*gap_2);
    if (_e328 <= 0f) {
        local_11 = 1f;
    } else {
        let _e330 = (*gap_2);
        let _e332 = lightDepth;
        local_11 = exp((-(_e330) / max(_e332, 0.000001f)));
    }
    let _e336 = local_11;
    return _e336;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e326 = lightDepth;
    return (_e326 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e327 = (*index_2);
    let _e329 = (*index_2);
    let _e333 = textureLoad(localLightDataTexture, vec2<i32>((_e327 & 255i), (_e329 >> u32(8i))), 0i);
    return _e333;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_95: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;

    let _e335 = unnamed_1.localLights[0i][0u];
    let _e338 = (*tile_1);
    at_5 = ((4i * i32(_e335)) + (4i * _e338));
    let _e341 = at_5;
    param_95 = _e341;
    let _e342 = lightTexel_u0028_i1_u003b((&param_95));
    let _e343 = at_5;
    param_96 = (_e343 + 1i);
    let _e345 = lightTexel_u0028_i1_u003b((&param_96));
    let _e346 = at_5;
    param_97 = (_e346 + 2i);
    let _e348 = lightTexel_u0028_i1_u003b((&param_97));
    let _e349 = at_5;
    param_98 = (_e349 + 3i);
    let _e351 = lightTexel_u0028_i1_u003b((&param_98));
    return mat4x4<f32>(vec4<f32>(_e342.x, _e342.y, _e342.z, _e342.w), vec4<f32>(_e345.x, _e345.y, _e345.z, _e345.w), vec4<f32>(_e348.x, _e348.y, _e348.z, _e348.w), vec4<f32>(_e351.x, _e351.y, _e351.z, _e351.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_12: i32;
    var param_101: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_102: i32;
    var p_5: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_3: vec2<f32>;
    var z: f32;
    var storedDepth: vec4<f32>;
    var lightEnters: bool;
    var m: mat4x4<f32>;
    var param_103: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope: f32;
    var start_1: f32;
    var gap_3: vec4<f32>;
    var a_2: f32;
    var param_104: f32;
    var b: f32;
    var param_105: f32;
    var c_6: f32;
    var param_106: f32;
    var d_6: f32;
    var param_107: f32;
    var phi_3429_: bool;
    var phi_3440_: bool;

    let _e374 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e374));
    let _e378 = size_3[0u];
    tile_2 = vec2((_e378 / 6f));
    let _e381 = (*setting);
    slot = (i32(_e381) - 1i);
    let _e385 = size_3[1u];
    let _e387 = tile_2[1u];
    rows = i32(((_e385 / _e387) + 0.5f));
    let _e391 = (*distanceToLight);
    let _e394 = tile_2[0u];
    footprint = ((2f * _e391) / _e394);
    let _e396 = (*spot);
    if _e396 {
        let _e397 = (*outerCos);
        let _e398 = (*outerCos);
        let _e403 = (*outerCos);
        let _e407 = footprint;
        footprint = (_e407 * min(1f, (sqrt(max(0f, (1f - (_e397 * _e398)))) / max(0.001f, _e403))));
    }
    let _e409 = surfaceNormal;
    param_99 = _e409;
    param_100 = vec3<f32>(0f, 1f, 0f);
    let _e410 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    normal = _e410;
    let _e411 = normal;
    let _e412 = (*l);
    nl = dot(_e411, _e412);
    let _e414 = nl;
    if (_e414 < 0f) {
        let _e416 = normal;
        normal = -(_e416);
    }
    let _e418 = world;
    let _e419 = shadowOffset;
    let _e421 = footprint;
    let _e422 = normal;
    let _e423 = nl;
    let _e424 = nl;
    let _e430 = (*l);
    receiver = ((_e418 + _e419) + (((_e422 * sqrt(max(0f, (1f - (_e423 * _e424))))) + (_e430 * 0.125f)) * _e421));
    let _e435 = (*spot);
    if _e435 {
        local_12 = 0i;
    } else {
        let _e436 = receiver;
        let _e437 = (*position);
        param_101 = (_e436 - _e437);
        let _e439 = pointFace_u0028_vf3_u003b((&param_101));
        local_12 = _e439;
    }
    let _e440 = local_12;
    face_3 = _e440;
    let _e441 = slot;
    let _e442 = rows;
    let _e444 = face_3;
    let _e446 = slot;
    let _e447 = rows;
    cell_2 = vec2<i32>(((_e441 / _e442) + _e444), (_e446 - (i32(floor((f32(_e446) / f32(_e447)))) * _e447)));
    let _e457 = cell_2[1u];
    let _e460 = cell_2[0u];
    param_102 = ((6i * _e457) + _e460);
    let _e462 = localShadowMatrix_u0028_i1_u003b((&param_102));
    let _e463 = receiver;
    clip_3 = (_e462 * vec4<f32>(_e463.x, _e463.y, _e463.z, 1f));
    let _e470 = clip_3[3u];
    if (_e470 <= 0f) {
        return 1f;
    }
    let _e472 = clip_3;
    let _e475 = clip_3[3u];
    p_5 = (_e472.xyz / vec3(_e475));
    let _e479 = p_5[2u];
    let _e480 = (_e479 < 0f);
    phi_3429_ = _e480;
    if !(_e480) {
        let _e483 = p_5[2u];
        phi_3429_ = (_e483 > 1f);
    }
    let _e486 = phi_3429_;
    phi_3440_ = _e486;
    if !(_e486) {
        let _e488 = p_5;
        phi_3440_ = any((abs(_e488.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e494 = phi_3440_;
    if _e494 {
        return 1f;
    }
    let _e495 = p_5;
    uv_4 = ((_e495.xy * 0.5f) + vec2(0.5f));
    let _e501 = uv_4[1u];
    uv_4[1u] = (1f - _e501);
    let _e504 = uv_4;
    let _e505 = tile_2;
    texel_1 = ((_e504 * _e505) - vec2(0.5f));
    let _e509 = texel_1;
    first_1 = (floor(_e509) + vec2(0.5f));
    let _e513 = tile_2;
    let _e514 = cell_2;
    origin_1 = (_e513 * vec2<f32>(_e514));
    let _e517 = origin_1;
    let _e518 = first_1;
    let _e519 = tile_2;
    let _e524 = size_3;
    lo_3 = ((_e517 + clamp(_e518, vec2<f32>(0.5f, 0.5f), (_e519 - vec2(0.5f)))) / _e524);
    let _e526 = origin_1;
    let _e527 = first_1;
    let _e530 = tile_2;
    let _e535 = size_3;
    hi_3 = ((_e526 + clamp((_e527 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e530 - vec2(0.5f)))) / _e535);
    let _e537 = texel_1;
    f_3 = fract(_e537);
    let _e540 = p_5[2u];
    z = (_e540 - 0.0000005f);
    let _e542 = lo_3;
    let _e543 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e542, 0f);
    let _e546 = hi_3[0u];
    let _e548 = lo_3[1u];
    let _e550 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e546, _e548), 0f);
    let _e553 = lo_3[0u];
    let _e555 = hi_3[1u];
    let _e557 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e553, _e555), 0f);
    let _e559 = hi_3;
    let _e560 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e559, 0f);
    storedDepth = vec4<f32>(_e543.x, _e550.x, _e557.x, _e560.x);
    let _e563 = entersSurface_u0028_();
    lightEnters = _e563;
    let _e564 = lightEnters;
    if _e564 {
        let _e566 = cell_2[1u];
        let _e569 = cell_2[0u];
        param_103 = ((6i * _e566) + _e569);
        let _e571 = localShadowMatrix_u0028_i1_u003b((&param_103));
        m = _e571;
        let _e574 = m[0][2u];
        let _e577 = m[1][2u];
        let _e580 = m[2][2u];
        alongZ = vec3<f32>(_e574, _e577, _e580);
        let _e584 = m[0][3u];
        let _e587 = m[1][3u];
        let _e590 = m[2][3u];
        alongW = vec3<f32>(_e584, _e587, _e590);
        let _e592 = alongZ;
        let _e593 = alongW;
        let _e595 = alongW;
        let _e596 = alongW;
        slope = (dot(_e592, _e593) / dot(_e595, _e596));
        let _e601 = m[3][2u];
        let _e602 = slope;
        let _e605 = m[3][3u];
        start_1 = (_e601 - (_e602 * _e605));
        let _e609 = clip_3[3u];
        let _e610 = start_1;
        let _e611 = storedDepth;
        let _e612 = slope;
        gap_3 = (vec4(_e609) - (vec4(_e610) / min((_e611 - vec4(_e612)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e621 = gap_3[0u];
        param_104 = _e621;
        let _e622 = pastOccluder_u0028_f1_u003b((&param_104));
        a_2 = _e622;
        let _e624 = gap_3[1u];
        param_105 = _e624;
        let _e625 = pastOccluder_u0028_f1_u003b((&param_105));
        b = _e625;
        let _e627 = gap_3[2u];
        param_106 = _e627;
        let _e628 = pastOccluder_u0028_f1_u003b((&param_106));
        c_6 = _e628;
        let _e630 = gap_3[3u];
        param_107 = _e630;
        let _e631 = pastOccluder_u0028_f1_u003b((&param_107));
        d_6 = _e631;
    } else {
        let _e632 = z;
        let _e634 = storedDepth[0u];
        a_2 = step(_e632, _e634);
        let _e636 = z;
        let _e638 = storedDepth[1u];
        b = step(_e636, _e638);
        let _e640 = z;
        let _e642 = storedDepth[2u];
        c_6 = step(_e640, _e642);
        let _e644 = z;
        let _e646 = storedDepth[3u];
        d_6 = step(_e644, _e646);
    }
    let _e648 = a_2;
    let _e649 = b;
    let _e651 = f_3[0u];
    let _e653 = c_6;
    let _e654 = d_6;
    let _e656 = f_3[0u];
    let _e659 = f_3[1u];
    let _e661 = (*setting);
    return mix(mix(mix(_e648, _e649, _e651), mix(_e653, _e654, _e656), _e659), 1f, fract(_e661));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_4: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_13: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e350 = (*v_5);
    let _e351 = (*l_1);
    param_108 = (_e350 + _e351);
    let _e353 = (*n_9);
    param_109 = _e353;
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
    h_3 = _e354;
    let _e355 = (*n_9);
    let _e356 = (*l_1);
    nl_1 = clamp(dot(_e355, _e356), 0f, 1f);
    let _e359 = (*n_9);
    let _e360 = (*v_5);
    nv_1 = clamp(dot(_e359, _e360), 0f, 1f);
    let _e363 = (*n_9);
    let _e364 = h_3;
    nh = clamp(dot(_e363, _e364), 0f, 1f);
    let _e367 = (*v_5);
    let _e368 = h_3;
    vh = clamp(dot(_e367, _e368), 0f, 1f);
    let _e371 = (*roughness_4);
    let _e372 = (*roughness_4);
    alpha = (_e371 * _e372);
    let _e374 = alpha;
    let _e375 = alpha;
    a2_ = (_e374 * _e375);
    let _e377 = nh;
    let _e378 = nh;
    let _e381 = a2_;
    let _e382 = nh;
    let _e384 = nh;
    f_4 = ((1f - (_e377 * _e378)) + ((_e381 * _e382) * _e384));
    let _e387 = a2_;
    let _e388 = f_4;
    let _e390 = f_4;
    distribution = (_e387 / ((3.1415927f * _e388) * _e390));
    let _e393 = nl_1;
    let _e394 = nv_1;
    let _e395 = nv_1;
    let _e397 = a2_;
    let _e400 = a2_;
    let _e404 = nv_1;
    let _e405 = nl_1;
    let _e406 = nl_1;
    let _e408 = a2_;
    let _e411 = a2_;
    smith = ((_e393 * sqrt((((_e394 * _e395) * (1f - _e397)) + _e400))) + (_e404 * sqrt((((_e405 * _e406) * (1f - _e408)) + _e411))));
    let _e416 = smith;
    if (_e416 > 0f) {
        let _e418 = (*highlight);
        let _e419 = distribution;
        let _e421 = smith;
        local_13 = ((_e418 * _e419) * (0.5f / _e421));
    } else {
        local_13 = 0f;
    }
    let _e424 = local_13;
    specular = _e424;
    let _e425 = vh;
    schlick = pow((1f - _e425), 5f);
    let _e428 = (*base_3);
    let _e431 = specular;
    let _e433 = schlick;
    dielectric = mix((_e428 / vec3(3.1415927f)), vec3(_e431), vec3((0.04f + (0.96f * _e433))));
    let _e438 = (*base_3);
    let _e439 = schlick;
    let _e442 = specular;
    metal = (mix(_e438, vec3<f32>(1f, 1f, 1f), vec3(_e439)) * _e442);
    let _e444 = nl_1;
    let _e446 = dielectric;
    let _e447 = metal;
    let _e448 = (*metallic_2);
    return (mix(_e446, _e447, vec3(_e448)) * (3.1415927f * _e444));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e330 = (*scatter)[0u];
    let _e332 = (*scatter)[1u];
    let _e334 = (*scatter)[2u];
    mostScatter = max(_e330, max(_e332, _e334));
    let _e337 = (*shadow_1);
    let _e340 = mostScatter;
    let _e341 = (*scatter);
    return pow(vec3(max(_e337, 0.00001f)), clamp((vec3(_e340) / max(_e341, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_112: vec3<f32>;
    var param_113: f32;
    var param_114: f32;
    var param_115: f32;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;

    let _e348 = (*v_6);
    let _e349 = (*l_2);
    param_110 = (_e348 + _e349);
    let _e351 = (*n_10);
    param_111 = _e351;
    let _e352 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_110), (&param_111));
    h_4 = _e352;
    let _e353 = (*n_10);
    let _e354 = (*l_2);
    let _e357 = (*smoothNormal);
    let _e358 = (*l_2);
    let _e361 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e353, _e354)), vec3(dot(_e357, _e358)), min((_e361 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e365 = facing_1;
    let _e366 = (*scatter_1);
    let _e368 = (*scatter_1);
    wrapLight = clamp(((_e365 + _e366) / (vec3(1f) + _e368)), vec3(0f), vec3(1f));
    let _e375 = wrapLight;
    let _e377 = (*scatter_1);
    let _e381 = (*scatter_1);
    let _e385 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e375, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e377)) * (vec3(2f) + _e381)) / (vec3(2f) + (_e385 * 2f)));
    let _e390 = (*v_6);
    let _e391 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e390, _e391), 0f, 1f)), 5f)));
    let _e398 = (*base_4);
    let _e399 = fresnel;
    let _e402 = wrapDiffuse;
    param_112 = vec3<f32>(0f, 0f, 0f);
    param_113 = 0f;
    let _e404 = (*roughness_5);
    param_114 = _e404;
    let _e405 = (*highlight_1);
    param_115 = _e405;
    let _e406 = (*n_10);
    param_116 = _e406;
    let _e407 = (*v_6);
    param_117 = _e407;
    let _e408 = (*l_2);
    param_118 = _e408;
    let _e409 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
    return (((_e398 * (1f - _e399)) * _e402) + _e409);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e328 = (*width_1);
    let _e330 = (*offset);
    let _e332 = (*offset);
    let _e334 = (*width_1);
    let _e335 = (*width_1);
    return ((0.3989423f / _e328) * exp((((-0.5f * _e330) * _e332) / (_e334 * _e335))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var param_119: f32;
    var param_120: f32;
    var bentIndex: f32;
    var h_5: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_121: f32;
    var param_122: f32;
    var edge_2: f32;
    var param_123: f32;
    var param_124: f32;
    var facing_2: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e362 = (*t_2);
    let _e363 = (*l_3);
    sinL = clamp(dot(_e362, _e363), -1f, 1f);
    let _e366 = (*t_2);
    let _e367 = (*v_7);
    sinV = clamp(dot(_e366, _e367), -1f, 1f);
    let _e370 = sinV;
    let _e372 = sinL;
    cosD = cos((0.5f * abs((asin(_e370) - asin(_e372)))));
    let _e378 = (*l_3);
    let _e379 = sinL;
    let _e380 = (*t_2);
    lAcross = (_e378 - (_e380 * _e379));
    let _e383 = (*v_7);
    let _e384 = sinV;
    let _e385 = (*t_2);
    vAcross = (_e383 - (_e385 * _e384));
    let _e388 = lAcross;
    let _e389 = vAcross;
    let _e391 = lAcross;
    let _e392 = lAcross;
    let _e394 = vAcross;
    let _e395 = vAcross;
    cosPhi = (dot(_e388, _e389) * inverseSqrt(((dot(_e391, _e392) * dot(_e394, _e395)) + 0.000001f)));
    let _e401 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e401)), 0f, 1f));
    let _e406 = (*roughness_6);
    let _e407 = (*roughness_6);
    width_2 = max((_e406 * _e407), 0.03f);
    let _e412 = unnamed.drawFiber[1u];
    scaleLean = _e412;
    let _e413 = sinL;
    let _e414 = sinV;
    sinSum = (_e413 + _e414);
    let _e416 = (*v_7);
    let _e417 = (*l_3);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e416, _e417))), 0f, 1f))), 5f);
    let _e425 = (*base_5);
    hairPigment = clamp(_e425, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e427 = (*highlight_2);
    let _e428 = sinSum;
    let _e429 = scaleLean;
    let _e432 = width_2;
    param_119 = _e432;
    param_120 = (_e428 + (2f * _e429));
    let _e433 = strandLobe_u0028_f1_u003b_f1_u003b((&param_119), (&param_120));
    let _e436 = cosHalf;
    let _e438 = grazeWeight;
    light_6 = vec3(((((_e427 * _e433) * 0.25f) * _e436) * (0.0465f + (0.9535f * _e438))));
    let _e443 = cosD;
    let _e445 = cosD;
    bentIndex = ((1.19f / _e443) + (0.36f * _e445));
    let _e448 = cosPhi;
    let _e451 = bentIndex;
    let _e454 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e448)) / _e451)) * _e454);
    let _e456 = cosD;
    let _e457 = h_5;
    let _e458 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e456 * sqrt(clamp((1f - (_e457 * _e458)), 0f, 1f)))), 5f))));
    let _e469 = hairPigment;
    let _e470 = h_5;
    let _e471 = h_5;
    let _e473 = bentIndex;
    let _e474 = bentIndex;
    let _e481 = cosD;
    passOnce = pow(_e469, vec3(((0.5f * sqrt(clamp((1f - ((_e470 * _e471) / (_e473 * _e474))), 0f, 1f))) / _e481)));
    let _e487 = unnamed.drawFiber[0u];
    let _e488 = width_2;
    let _e490 = sinSum;
    let _e491 = scaleLean;
    param_121 = (0.5f * _e488);
    param_122 = (_e490 - _e491);
    let _e493 = strandLobe_u0028_f1_u003b_f1_u003b((&param_121), (&param_122));
    let _e495 = cosPhi;
    let _e500 = passIn;
    let _e502 = passIn;
    let _e504 = passOnce;
    let _e506 = light_6;
    light_6 = (_e506 + (_e504 * ((((_e487 * _e493) * exp(((-3.65f * _e495) - 3.98f))) * _e500) * _e502)));
    let _e508 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e508)), 5f))));
    let _e515 = (*highlight_2);
    let _e516 = width_2;
    let _e518 = sinSum;
    let _e519 = scaleLean;
    param_123 = (2f * _e516);
    param_124 = (_e518 - (4f * _e519));
    let _e522 = strandLobe_u0028_f1_u003b_f1_u003b((&param_123), (&param_124));
    let _e524 = cosPhi;
    let _e529 = edge_2;
    let _e531 = edge_2;
    let _e533 = edge_2;
    let _e536 = hairPigment;
    let _e537 = cosD;
    let _e542 = light_6;
    light_6 = (_e542 + (pow(_e536, vec3((0.8f / _e537))) * (((((_e515 * _e522) * exp(((17f * _e524) - 16.78f))) * _e529) * _e531) * (1f - _e533))));
    let _e544 = vAcross;
    param_125 = _e544;
    let _e545 = (*v_7);
    param_126 = _e545;
    let _e546 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    facing_2 = _e546;
    let _e547 = facing_2;
    let _e548 = (*l_3);
    wrapLight_1 = clamp(((dot(_e547, _e548) + 1f) * 0.25f), 0f, 1f);
    let _e553 = hairPigment;
    pigmentLuma = max(dot(_e553, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e556 = hairPigment;
    let _e558 = wrapLight_1;
    let _e562 = hairPigment;
    let _e563 = pigmentLuma;
    let _e566 = (*shadow_2);
    let _e571 = light_6;
    light_6 = (_e571 + (((sqrt(_e556) * _e558) / vec3(3.1415927f)) * pow((_e562 / vec3(_e563)), vec3((1f - _e566)))));
    let _e573 = light_6;
    return (max(_e573, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_3: f32;
    var size_4: f32;
    var radius: f32;
    var m_1: mat4x4<f32>;
    var c_7: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_5: vec2<f32>;
    var det: f32;
    var slope_1: vec2<f32>;
    var local_14: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_8: f32;
    var lightEnters_1: bool;
    var offset_1: vec2<f32>;
    var q_2: vec2<f32>;
    var plane: f32;
    var d_7: f32;
    var local_15: f32;
    var param_127: f32;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_1: f32;
    var d_8: f32;
    var local_16: f32;
    var param_128: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_2: f32;
    var d_9: f32;
    var local_17: f32;
    var param_129: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_3: f32;
    var d_10: f32;
    var local_18: f32;
    var param_130: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_4: f32;
    var d_11: f32;
    var local_19: f32;
    var param_131: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_5: f32;
    var d_12: f32;
    var local_20: f32;
    var param_132: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_6: f32;
    var d_13: f32;
    var local_21: f32;
    var param_133: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_7: f32;
    var d_14: f32;
    var local_22: f32;
    var param_134: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_8: f32;
    var d_15: f32;
    var local_23: f32;
    var param_135: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_9: f32;
    var d_16: f32;
    var local_24: f32;
    var param_136: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_10: f32;
    var d_17: f32;
    var local_25: f32;
    var param_137: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_11: f32;
    var d_18: f32;
    var local_26: f32;
    var param_138: f32;

    let _e423 = (*i_5);
    let _e426 = unnamed_1.cascadeTexels[_e423];
    texel_2 = _e426;
    let _e429 = unnamed_1.cascadeView[3u];
    count_3 = _e429;
    let _e430 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e430).y);
    let _e436 = unnamed_1.cascadeSettings[1u];
    let _e437 = texel_2;
    let _e438 = size_4;
    let _e441 = size_4;
    radius = max((_e436 / (_e437 * _e438)), (1.5f / _e441));
    let _e444 = (*i_5);
    let _e447 = unnamed_1.cascadeMatrices[_e444];
    m_1 = _e447;
    let _e448 = m_1;
    let _e449 = (*p_6);
    let _e450 = (*n_11);
    let _e451 = texel_2;
    let _e454 = (_e449 + (_e450 * (1.4f * _e451)));
    c_7 = (_e448 * vec4<f32>(_e454.x, _e454.y, _e454.z, 1f));
    let _e460 = m_1;
    let _e461 = (*dpdx_);
    ex = (_e460 * vec4<f32>(_e461.x, _e461.y, _e461.z, 0f)).xyz;
    let _e468 = m_1;
    let _e469 = (*dpdy_);
    ey = (_e468 * vec4<f32>(_e469.x, _e469.y, _e469.z, 0f)).xyz;
    let _e476 = ex;
    ux = (_e476.xy * 0.5f);
    let _e479 = ey;
    uy = (_e479.xy * 0.5f);
    let _e482 = c_7;
    uv_5 = ((_e482.xy * 0.5f) + vec2(0.5f));
    let _e488 = uv_5[1u];
    uv_5[1u] = (1f - _e488);
    let _e492 = ux[1u];
    ux[1u] = -(_e492);
    let _e496 = uy[1u];
    uy[1u] = -(_e496);
    let _e500 = ux[0u];
    let _e502 = uy[1u];
    let _e505 = ux[1u];
    let _e507 = uy[0u];
    det = ((_e500 * _e502) - (_e505 * _e507));
    let _e510 = det;
    if (abs(_e510) > 0.00000000000001f) {
        let _e514 = ex[2u];
        let _e516 = uy[1u];
        let _e519 = ey[2u];
        let _e521 = ux[1u];
        let _e525 = ey[2u];
        let _e527 = ux[0u];
        let _e530 = ex[2u];
        let _e532 = uy[0u];
        let _e536 = det;
        local_14 = (vec2<f32>(((_e514 * _e516) - (_e519 * _e521)), ((_e525 * _e527) - (_e530 * _e532))) / vec2(_e536));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e539 = local_14;
    slope_1 = _e539;
    let _e540 = radius;
    let _e542 = texel_2;
    let _e544 = size_4;
    let _e546 = (*i_5);
    let _e549 = unnamed_1.cascadeDepths[_e546];
    limit_1 = ((((4f * _e540) * _e542) * _e544) / _e549);
    let _e552 = c_7[2u];
    let _e553 = texel_2;
    let _e555 = (*i_5);
    let _e558 = unnamed_1.cascadeDepths[_e555];
    let _e561 = slope_1;
    let _e563 = size_4;
    let _e565 = limit_1;
    z_1 = ((_e552 - ((0.6f * _e553) / _e558)) - min((length(_e561) / _e563), _e565));
    let _e568 = size_4;
    lo_4 = vec2((0.5f / _e568));
    let _e571 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e571);
    v_8 = 0f;
    let _e573 = entersSurface_u0028_();
    lightEnters_1 = _e573;
    let _e574 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e574);
    let _e576 = uv_5;
    let _e577 = offset_1;
    let _e579 = lo_4;
    let _e580 = hi_4;
    q_2 = clamp((_e576 + _e577), _e579, _e580);
    let _e582 = z_1;
    let _e583 = slope_1;
    let _e584 = offset_1;
    let _e586 = limit_1;
    let _e588 = limit_1;
    plane = (_e582 + clamp(dot(_e583, _e584), -(_e586), _e588));
    let _e591 = (*i_5);
    let _e594 = q_2[0u];
    let _e596 = count_3;
    let _e599 = q_2[1u];
    let _e601 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e591) + _e594) / _e596), _e599), 0f);
    d_7 = _e601.x;
    let _e603 = lightEnters_1;
    if _e603 {
        let _e604 = plane;
        let _e605 = d_7;
        let _e607 = (*i_5);
        let _e610 = unnamed_1.cascadeDepths[_e607];
        param_127 = ((_e604 - _e605) * _e610);
        let _e612 = pastOccluder_u0028_f1_u003b((&param_127));
        local_15 = _e612;
    } else {
        let _e613 = plane;
        let _e614 = d_7;
        local_15 = step(_e613, _e614);
    }
    let _e616 = local_15;
    let _e617 = v_8;
    v_8 = (_e617 + _e616);
    let _e619 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e619);
    let _e621 = uv_5;
    let _e622 = offset_2;
    let _e624 = lo_4;
    let _e625 = hi_4;
    q_3 = clamp((_e621 + _e622), _e624, _e625);
    let _e627 = z_1;
    let _e628 = slope_1;
    let _e629 = offset_2;
    let _e631 = limit_1;
    let _e633 = limit_1;
    plane_1 = (_e627 + clamp(dot(_e628, _e629), -(_e631), _e633));
    let _e636 = (*i_5);
    let _e639 = q_3[0u];
    let _e641 = count_3;
    let _e644 = q_3[1u];
    let _e646 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e636) + _e639) / _e641), _e644), 0f);
    d_8 = _e646.x;
    let _e648 = lightEnters_1;
    if _e648 {
        let _e649 = plane_1;
        let _e650 = d_8;
        let _e652 = (*i_5);
        let _e655 = unnamed_1.cascadeDepths[_e652];
        param_128 = ((_e649 - _e650) * _e655);
        let _e657 = pastOccluder_u0028_f1_u003b((&param_128));
        local_16 = _e657;
    } else {
        let _e658 = plane_1;
        let _e659 = d_8;
        local_16 = step(_e658, _e659);
    }
    let _e661 = local_16;
    let _e662 = v_8;
    v_8 = (_e662 + _e661);
    let _e664 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e664);
    let _e666 = uv_5;
    let _e667 = offset_3;
    let _e669 = lo_4;
    let _e670 = hi_4;
    q_4 = clamp((_e666 + _e667), _e669, _e670);
    let _e672 = z_1;
    let _e673 = slope_1;
    let _e674 = offset_3;
    let _e676 = limit_1;
    let _e678 = limit_1;
    plane_2 = (_e672 + clamp(dot(_e673, _e674), -(_e676), _e678));
    let _e681 = (*i_5);
    let _e684 = q_4[0u];
    let _e686 = count_3;
    let _e689 = q_4[1u];
    let _e691 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e681) + _e684) / _e686), _e689), 0f);
    d_9 = _e691.x;
    let _e693 = lightEnters_1;
    if _e693 {
        let _e694 = plane_2;
        let _e695 = d_9;
        let _e697 = (*i_5);
        let _e700 = unnamed_1.cascadeDepths[_e697];
        param_129 = ((_e694 - _e695) * _e700);
        let _e702 = pastOccluder_u0028_f1_u003b((&param_129));
        local_17 = _e702;
    } else {
        let _e703 = plane_2;
        let _e704 = d_9;
        local_17 = step(_e703, _e704);
    }
    let _e706 = local_17;
    let _e707 = v_8;
    v_8 = (_e707 + _e706);
    let _e709 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e709);
    let _e711 = uv_5;
    let _e712 = offset_4;
    let _e714 = lo_4;
    let _e715 = hi_4;
    q_5 = clamp((_e711 + _e712), _e714, _e715);
    let _e717 = z_1;
    let _e718 = slope_1;
    let _e719 = offset_4;
    let _e721 = limit_1;
    let _e723 = limit_1;
    plane_3 = (_e717 + clamp(dot(_e718, _e719), -(_e721), _e723));
    let _e726 = (*i_5);
    let _e729 = q_5[0u];
    let _e731 = count_3;
    let _e734 = q_5[1u];
    let _e736 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e726) + _e729) / _e731), _e734), 0f);
    d_10 = _e736.x;
    let _e738 = lightEnters_1;
    if _e738 {
        let _e739 = plane_3;
        let _e740 = d_10;
        let _e742 = (*i_5);
        let _e745 = unnamed_1.cascadeDepths[_e742];
        param_130 = ((_e739 - _e740) * _e745);
        let _e747 = pastOccluder_u0028_f1_u003b((&param_130));
        local_18 = _e747;
    } else {
        let _e748 = plane_3;
        let _e749 = d_10;
        local_18 = step(_e748, _e749);
    }
    let _e751 = local_18;
    let _e752 = v_8;
    v_8 = (_e752 + _e751);
    let _e754 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e754);
    let _e756 = uv_5;
    let _e757 = offset_5;
    let _e759 = lo_4;
    let _e760 = hi_4;
    q_6 = clamp((_e756 + _e757), _e759, _e760);
    let _e762 = z_1;
    let _e763 = slope_1;
    let _e764 = offset_5;
    let _e766 = limit_1;
    let _e768 = limit_1;
    plane_4 = (_e762 + clamp(dot(_e763, _e764), -(_e766), _e768));
    let _e771 = (*i_5);
    let _e774 = q_6[0u];
    let _e776 = count_3;
    let _e779 = q_6[1u];
    let _e781 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e771) + _e774) / _e776), _e779), 0f);
    d_11 = _e781.x;
    let _e783 = lightEnters_1;
    if _e783 {
        let _e784 = plane_4;
        let _e785 = d_11;
        let _e787 = (*i_5);
        let _e790 = unnamed_1.cascadeDepths[_e787];
        param_131 = ((_e784 - _e785) * _e790);
        let _e792 = pastOccluder_u0028_f1_u003b((&param_131));
        local_19 = _e792;
    } else {
        let _e793 = plane_4;
        let _e794 = d_11;
        local_19 = step(_e793, _e794);
    }
    let _e796 = local_19;
    let _e797 = v_8;
    v_8 = (_e797 + _e796);
    let _e799 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e799);
    let _e801 = uv_5;
    let _e802 = offset_6;
    let _e804 = lo_4;
    let _e805 = hi_4;
    q_7 = clamp((_e801 + _e802), _e804, _e805);
    let _e807 = z_1;
    let _e808 = slope_1;
    let _e809 = offset_6;
    let _e811 = limit_1;
    let _e813 = limit_1;
    plane_5 = (_e807 + clamp(dot(_e808, _e809), -(_e811), _e813));
    let _e816 = (*i_5);
    let _e819 = q_7[0u];
    let _e821 = count_3;
    let _e824 = q_7[1u];
    let _e826 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e816) + _e819) / _e821), _e824), 0f);
    d_12 = _e826.x;
    let _e828 = lightEnters_1;
    if _e828 {
        let _e829 = plane_5;
        let _e830 = d_12;
        let _e832 = (*i_5);
        let _e835 = unnamed_1.cascadeDepths[_e832];
        param_132 = ((_e829 - _e830) * _e835);
        let _e837 = pastOccluder_u0028_f1_u003b((&param_132));
        local_20 = _e837;
    } else {
        let _e838 = plane_5;
        let _e839 = d_12;
        local_20 = step(_e838, _e839);
    }
    let _e841 = local_20;
    let _e842 = v_8;
    v_8 = (_e842 + _e841);
    let _e844 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e844);
    let _e846 = uv_5;
    let _e847 = offset_7;
    let _e849 = lo_4;
    let _e850 = hi_4;
    q_8 = clamp((_e846 + _e847), _e849, _e850);
    let _e852 = z_1;
    let _e853 = slope_1;
    let _e854 = offset_7;
    let _e856 = limit_1;
    let _e858 = limit_1;
    plane_6 = (_e852 + clamp(dot(_e853, _e854), -(_e856), _e858));
    let _e861 = (*i_5);
    let _e864 = q_8[0u];
    let _e866 = count_3;
    let _e869 = q_8[1u];
    let _e871 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e861) + _e864) / _e866), _e869), 0f);
    d_13 = _e871.x;
    let _e873 = lightEnters_1;
    if _e873 {
        let _e874 = plane_6;
        let _e875 = d_13;
        let _e877 = (*i_5);
        let _e880 = unnamed_1.cascadeDepths[_e877];
        param_133 = ((_e874 - _e875) * _e880);
        let _e882 = pastOccluder_u0028_f1_u003b((&param_133));
        local_21 = _e882;
    } else {
        let _e883 = plane_6;
        let _e884 = d_13;
        local_21 = step(_e883, _e884);
    }
    let _e886 = local_21;
    let _e887 = v_8;
    v_8 = (_e887 + _e886);
    let _e889 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e889);
    let _e891 = uv_5;
    let _e892 = offset_8;
    let _e894 = lo_4;
    let _e895 = hi_4;
    q_9 = clamp((_e891 + _e892), _e894, _e895);
    let _e897 = z_1;
    let _e898 = slope_1;
    let _e899 = offset_8;
    let _e901 = limit_1;
    let _e903 = limit_1;
    plane_7 = (_e897 + clamp(dot(_e898, _e899), -(_e901), _e903));
    let _e906 = (*i_5);
    let _e909 = q_9[0u];
    let _e911 = count_3;
    let _e914 = q_9[1u];
    let _e916 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e906) + _e909) / _e911), _e914), 0f);
    d_14 = _e916.x;
    let _e918 = lightEnters_1;
    if _e918 {
        let _e919 = plane_7;
        let _e920 = d_14;
        let _e922 = (*i_5);
        let _e925 = unnamed_1.cascadeDepths[_e922];
        param_134 = ((_e919 - _e920) * _e925);
        let _e927 = pastOccluder_u0028_f1_u003b((&param_134));
        local_22 = _e927;
    } else {
        let _e928 = plane_7;
        let _e929 = d_14;
        local_22 = step(_e928, _e929);
    }
    let _e931 = local_22;
    let _e932 = v_8;
    v_8 = (_e932 + _e931);
    let _e934 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e934);
    let _e936 = uv_5;
    let _e937 = offset_9;
    let _e939 = lo_4;
    let _e940 = hi_4;
    q_10 = clamp((_e936 + _e937), _e939, _e940);
    let _e942 = z_1;
    let _e943 = slope_1;
    let _e944 = offset_9;
    let _e946 = limit_1;
    let _e948 = limit_1;
    plane_8 = (_e942 + clamp(dot(_e943, _e944), -(_e946), _e948));
    let _e951 = (*i_5);
    let _e954 = q_10[0u];
    let _e956 = count_3;
    let _e959 = q_10[1u];
    let _e961 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e951) + _e954) / _e956), _e959), 0f);
    d_15 = _e961.x;
    let _e963 = lightEnters_1;
    if _e963 {
        let _e964 = plane_8;
        let _e965 = d_15;
        let _e967 = (*i_5);
        let _e970 = unnamed_1.cascadeDepths[_e967];
        param_135 = ((_e964 - _e965) * _e970);
        let _e972 = pastOccluder_u0028_f1_u003b((&param_135));
        local_23 = _e972;
    } else {
        let _e973 = plane_8;
        let _e974 = d_15;
        local_23 = step(_e973, _e974);
    }
    let _e976 = local_23;
    let _e977 = v_8;
    v_8 = (_e977 + _e976);
    let _e979 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e979);
    let _e981 = uv_5;
    let _e982 = offset_10;
    let _e984 = lo_4;
    let _e985 = hi_4;
    q_11 = clamp((_e981 + _e982), _e984, _e985);
    let _e987 = z_1;
    let _e988 = slope_1;
    let _e989 = offset_10;
    let _e991 = limit_1;
    let _e993 = limit_1;
    plane_9 = (_e987 + clamp(dot(_e988, _e989), -(_e991), _e993));
    let _e996 = (*i_5);
    let _e999 = q_11[0u];
    let _e1001 = count_3;
    let _e1004 = q_11[1u];
    let _e1006 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e996) + _e999) / _e1001), _e1004), 0f);
    d_16 = _e1006.x;
    let _e1008 = lightEnters_1;
    if _e1008 {
        let _e1009 = plane_9;
        let _e1010 = d_16;
        let _e1012 = (*i_5);
        let _e1015 = unnamed_1.cascadeDepths[_e1012];
        param_136 = ((_e1009 - _e1010) * _e1015);
        let _e1017 = pastOccluder_u0028_f1_u003b((&param_136));
        local_24 = _e1017;
    } else {
        let _e1018 = plane_9;
        let _e1019 = d_16;
        local_24 = step(_e1018, _e1019);
    }
    let _e1021 = local_24;
    let _e1022 = v_8;
    v_8 = (_e1022 + _e1021);
    let _e1024 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1024);
    let _e1026 = uv_5;
    let _e1027 = offset_11;
    let _e1029 = lo_4;
    let _e1030 = hi_4;
    q_12 = clamp((_e1026 + _e1027), _e1029, _e1030);
    let _e1032 = z_1;
    let _e1033 = slope_1;
    let _e1034 = offset_11;
    let _e1036 = limit_1;
    let _e1038 = limit_1;
    plane_10 = (_e1032 + clamp(dot(_e1033, _e1034), -(_e1036), _e1038));
    let _e1041 = (*i_5);
    let _e1044 = q_12[0u];
    let _e1046 = count_3;
    let _e1049 = q_12[1u];
    let _e1051 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1041) + _e1044) / _e1046), _e1049), 0f);
    d_17 = _e1051.x;
    let _e1053 = lightEnters_1;
    if _e1053 {
        let _e1054 = plane_10;
        let _e1055 = d_17;
        let _e1057 = (*i_5);
        let _e1060 = unnamed_1.cascadeDepths[_e1057];
        param_137 = ((_e1054 - _e1055) * _e1060);
        let _e1062 = pastOccluder_u0028_f1_u003b((&param_137));
        local_25 = _e1062;
    } else {
        let _e1063 = plane_10;
        let _e1064 = d_17;
        local_25 = step(_e1063, _e1064);
    }
    let _e1066 = local_25;
    let _e1067 = v_8;
    v_8 = (_e1067 + _e1066);
    let _e1069 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1069);
    let _e1071 = uv_5;
    let _e1072 = offset_12;
    let _e1074 = lo_4;
    let _e1075 = hi_4;
    q_13 = clamp((_e1071 + _e1072), _e1074, _e1075);
    let _e1077 = z_1;
    let _e1078 = slope_1;
    let _e1079 = offset_12;
    let _e1081 = limit_1;
    let _e1083 = limit_1;
    plane_11 = (_e1077 + clamp(dot(_e1078, _e1079), -(_e1081), _e1083));
    let _e1086 = (*i_5);
    let _e1089 = q_13[0u];
    let _e1091 = count_3;
    let _e1094 = q_13[1u];
    let _e1096 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1086) + _e1089) / _e1091), _e1094), 0f);
    d_18 = _e1096.x;
    let _e1098 = lightEnters_1;
    if _e1098 {
        let _e1099 = plane_11;
        let _e1100 = d_18;
        let _e1102 = (*i_5);
        let _e1105 = unnamed_1.cascadeDepths[_e1102];
        param_138 = ((_e1099 - _e1100) * _e1105);
        let _e1107 = pastOccluder_u0028_f1_u003b((&param_138));
        local_26 = _e1107;
    } else {
        let _e1108 = plane_11;
        let _e1109 = d_18;
        local_26 = step(_e1108, _e1109);
    }
    let _e1111 = local_26;
    let _e1112 = v_8;
    v_8 = (_e1112 + _e1111);
    let _e1114 = v_8;
    return (_e1114 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_12: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_9: f32;
    var param_139: i32;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_27: f32;
    var local_28: f32;
    var param_144: i32;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;

    let _e350 = (*p_7);
    let _e352 = unnamed.camera;
    let _e356 = unnamed_1.cascadeView;
    depth = dot((_e350 - _e352.xyz), _e356.xyz);
    let _e361 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e361);
    let _e365 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e365;
    i_6 = 0i;
    loop {
        let _e366 = i_6;
        if (_e366 < 4i) {
            let _e368 = i_6;
            let _e369 = count_4;
            if (_e368 >= _e369) {
                break;
            }
            let _e371 = i_6;
            let _e374 = unnamed_1.cascadeSplits[_e371];
            split = _e374;
            let _e375 = depth;
            let _e376 = split;
            if (_e375 <= _e376) {
                let _e378 = i_6;
                param_139 = _e378;
                let _e379 = (*p_7);
                param_140 = _e379;
                let _e380 = (*n_12);
                param_141 = _e380;
                let _e381 = (*dpdx_1);
                param_142 = _e381;
                let _e382 = (*dpdy_1);
                param_143 = _e382;
                let _e383 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_139), (&param_140), (&param_141), (&param_142), (&param_143));
                v_9 = _e383;
                let _e384 = split;
                let _e385 = previous_1;
                let _e389 = unnamed_1.cascadeSettings[0u];
                band = ((_e384 - _e385) * _e389);
                let _e391 = band;
                if (_e391 > 0f) {
                    let _e393 = split;
                    let _e394 = band;
                    let _e396 = split;
                    let _e397 = depth;
                    local_27 = smoothstep((_e393 - _e394), _e396, _e397);
                } else {
                    local_27 = 0f;
                }
                let _e399 = local_27;
                f_5 = _e399;
                let _e400 = f_5;
                if (_e400 > 0f) {
                    let _e402 = v_9;
                    let _e403 = i_6;
                    let _e405 = count_4;
                    if ((_e403 + 1i) < _e405) {
                        let _e407 = i_6;
                        param_144 = (_e407 + 1i);
                        let _e409 = (*p_7);
                        param_145 = _e409;
                        let _e410 = (*n_12);
                        param_146 = _e410;
                        let _e411 = (*dpdx_1);
                        param_147 = _e411;
                        let _e412 = (*dpdy_1);
                        param_148 = _e412;
                        let _e413 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
                        local_28 = _e413;
                    } else {
                        local_28 = 1f;
                    }
                    let _e414 = local_28;
                    let _e415 = f_5;
                    v_9 = mix(_e402, _e414, _e415);
                }
                let _e417 = v_9;
                return _e417;
            }
            let _e418 = split;
            previous_1 = _e418;
            continue;
        } else {
            break;
        }
        continuing {
            let _e419 = i_6;
            i_6 = (_e419 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_6: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_19: f32;
    var local_29: f32;
    var param_149: f32;

    let _e332 = (*uv_6);
    let _e333 = textureSample(shadowMapTexture, shadowMapSampler, _e332);
    d_19 = _e333.x;
    let _e335 = entersSurface_u0028_();
    if _e335 {
        let _e336 = (*z_2);
        let _e337 = d_19;
        let _e339 = (*range_1);
        param_149 = ((_e336 - _e337) * _e339);
        let _e341 = pastOccluder_u0028_f1_u003b((&param_149));
        local_29 = _e341;
    } else {
        let _e342 = (*z_2);
        let _e343 = d_19;
        local_29 = step(_e342, _e343);
    }
    let _e345 = local_29;
    return _e345;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_3: vec2<f32>;
    var fade_1: f32;
    var d_20: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_10: f32;
    var param_150: f32;
    var param_151: vec2<f32>;
    var param_152: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var param_153: f32;
    var param_154: vec2<f32>;
    var param_155: f32;
    var param_156: f32;
    var param_157: vec2<f32>;
    var param_158: f32;
    var param_159: f32;
    var param_160: vec2<f32>;
    var param_161: f32;
    var param_162: f32;
    var param_163: vec2<f32>;
    var param_164: f32;
    var phi_519_: bool;
    var phi_526_: bool;

    let _e350 = (*p_8);
    let _e352 = (*p_8);
    edge_3 = min(_e350.xy, (vec2(1f) - _e352.xy));
    let _e358 = edge_3[0u];
    let _e360 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e358, _e360));
    let _e363 = fade_1;
    let _e364 = (_e363 == 0f);
    phi_519_ = _e364;
    if !(_e364) {
        let _e367 = (*p_8)[2u];
        phi_519_ = (_e367 < 0f);
    }
    let _e370 = phi_519_;
    phi_526_ = _e370;
    if !(_e370) {
        let _e373 = (*p_8)[2u];
        phi_526_ = (_e373 > 1f);
    }
    let _e376 = phi_526_;
    if _e376 {
        return 1f;
    }
    let _e377 = textureDimensions(shadowMapTexture, 0i);
    d_20 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e377)));
    let _e383 = (*p_8)[2u];
    z_3 = (_e383 - 0.00024f);
    range_2 = 0f;
    let _e388 = unnamed.drawLightProjection[0][2u];
    let _e392 = unnamed.drawLightProjection[1][2u];
    let _e396 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e388, _e392, _e396)), 0.000001f));
    let _e401 = z_3;
    param_150 = _e401;
    let _e402 = (*p_8);
    param_151 = _e402.xy;
    let _e404 = range_2;
    param_152 = _e404;
    let _e405 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_150), (&param_151), (&param_152));
    v_10 = _e405;
    let _e406 = d_20;
    a_3 = (_e406 * vec2<f32>(0.53f, 1.23f));
    let _e408 = d_20;
    b_1 = (_e408 * vec2<f32>(1.23f, -0.53f));
    let _e410 = (*p_8);
    let _e412 = a_3;
    let _e414 = z_3;
    param_153 = _e414;
    param_154 = (_e410.xy + _e412);
    let _e415 = range_2;
    param_155 = _e415;
    let _e416 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_153), (&param_154), (&param_155));
    let _e417 = (*p_8);
    let _e419 = a_3;
    let _e421 = z_3;
    param_156 = _e421;
    param_157 = (_e417.xy - _e419);
    let _e422 = range_2;
    param_158 = _e422;
    let _e423 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_156), (&param_157), (&param_158));
    let _e425 = v_10;
    v_10 = (_e425 + (_e416 + _e423));
    let _e427 = (*p_8);
    let _e429 = b_1;
    let _e431 = z_3;
    param_159 = _e431;
    param_160 = (_e427.xy + _e429);
    let _e432 = range_2;
    param_161 = _e432;
    let _e433 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_159), (&param_160), (&param_161));
    let _e434 = (*p_8);
    let _e436 = b_1;
    let _e438 = z_3;
    param_162 = _e438;
    param_163 = (_e434.xy - _e436);
    let _e439 = range_2;
    param_164 = _e439;
    let _e440 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_162), (&param_163), (&param_164));
    let _e442 = v_10;
    v_10 = (_e442 + (_e433 + _e440));
    let _e444 = v_10;
    let _e446 = fade_1;
    return mix(1f, (_e444 * 0.2f), _e446);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e328 = (*p_9);
    a_4 = fract((_e328.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e332 = a_4;
    let _e333 = a_4;
    let _e338 = a_4;
    a_4 = (_e338 + vec3(dot(_e332, (_e333.yzx + vec3(33.33f)))));
    let _e342 = a_4[0u];
    let _e344 = a_4[1u];
    let _e347 = a_4[2u];
    return fract(((_e342 + _e344) * _e347));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_165: vec2<f32>;
    var param_166: vec2<f32>;
    var param_167: vec2<f32>;
    var param_168: vec2<f32>;

    let _e333 = (*p_10);
    q_14 = floor(_e333);
    let _e335 = (*p_10);
    f_6 = fract(_e335);
    let _e337 = f_6;
    let _e338 = f_6;
    let _e340 = f_6;
    f_6 = ((_e337 * _e338) * (vec2(3f) - (_e340 * 2f)));
    let _e345 = q_14;
    param_165 = _e345;
    let _e346 = hash21_u0028_vf2_u003b((&param_165));
    let _e347 = q_14;
    param_166 = (_e347 + vec2<f32>(1f, 0f));
    let _e349 = hash21_u0028_vf2_u003b((&param_166));
    let _e351 = f_6[0u];
    let _e353 = q_14;
    param_167 = (_e353 + vec2<f32>(0f, 1f));
    let _e355 = hash21_u0028_vf2_u003b((&param_167));
    let _e356 = q_14;
    param_168 = (_e356 + vec2<f32>(1f, 1f));
    let _e358 = hash21_u0028_vf2_u003b((&param_168));
    let _e360 = f_6[0u];
    let _e363 = f_6[1u];
    return mix(mix(_e346, _e349, _e351), mix(_e355, _e358, _e360), _e363);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_13: f32;
    var param_169: vec2<f32>;
    var param_170: vec2<f32>;
    var param_171: vec2<f32>;

    let _e335 = (*xz);
    let _e336 = (*motion);
    let _e338 = (*time);
    let _e342 = (*motion)[2u];
    p_11 = ((_e335 - (_e336.xy * _e338)) / vec2(_e342));
    let _e345 = p_11;
    param_169 = _e345;
    let _e346 = noise2_u0028_vf2_u003b((&param_169));
    let _e348 = p_11;
    param_170 = ((_e348 * 2.03f) + vec2(7.1f));
    let _e352 = noise2_u0028_vf2_u003b((&param_170));
    let _e355 = p_11;
    param_171 = ((_e355 * 4.11f) + vec2(2.3f));
    let _e359 = noise2_u0028_vf2_u003b((&param_171));
    n_13 = (((0.5f * _e346) + (0.3f * _e352)) + (0.2f * _e359));
    let _e363 = (*layer_4)[2u];
    let _e367 = (*layer_4)[2u];
    let _e370 = n_13;
    return smoothstep(((1f - _e363) - 0.12f), ((1f - _e367) + 0.12f), _e370);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_172: vec2<f32>;
    var param_173: f32;
    var param_174: vec4<f32>;
    var param_175: vec4<f32>;
    var phi_2162_: bool;
    var phi_2169_: bool;
    var phi_2176_: bool;

    phi_2162_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e339 = (*layer_5)[1u];
        phi_2162_ = (_e339 <= 0f);
    }
    let _e342 = phi_2162_;
    phi_2169_ = _e342;
    if !(_e342) {
        let _e345 = (*motion_1)[3u];
        phi_2169_ = (_e345 <= 0f);
    }
    let _e348 = phi_2169_;
    phi_2176_ = _e348;
    if !(_e348) {
        let _e351 = (*l_4)[1u];
        phi_2176_ = (_e351 <= 0.01f);
    }
    let _e354 = phi_2176_;
    if _e354 {
        return 1f;
    }
    let _e356 = (*layer_5)[0u];
    let _e358 = (*layer_5)[1u];
    let _e362 = (*p_12)[1u];
    let _e365 = (*l_4)[1u];
    t_3 = (((_e356 + (0.5f * _e358)) - _e362) / _e365);
    let _e367 = t_3;
    if (_e367 <= 0f) {
        return 1f;
    }
    let _e369 = (*p_12);
    let _e371 = (*l_4);
    let _e373 = t_3;
    param_172 = (_e369.xz + (_e371.xz * _e373));
    let _e376 = (*time_1);
    param_173 = _e376;
    let _e377 = (*layer_5);
    param_174 = _e377;
    let _e378 = (*motion_1);
    param_175 = _e378;
    let _e379 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_172), (&param_173), (&param_174), (&param_175));
    let _e381 = (*layer_5)[3u];
    let _e384 = (*layer_5)[1u];
    let _e388 = (*l_4)[1u];
    depth_1 = ((((_e379 * _e381) * _e384) * 0.6f) / _e388);
    let _e390 = depth_1;
    let _e394 = (*motion_1)[3u];
    return mix(1f, exp(-(_e390)), _e394);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_14: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_5: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var clouds: f32;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var param_181: vec4<f32>;
    var param_182: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var b_2: vec3<f32>;
    var local_30: vec3<f32>;
    var lightEnters_2: bool;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var mapped: f32;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var local_31: f32;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec2<f32>;
    var phi_2281_: bool;

    let _e372 = unnamed.sun;
    param_176 = _e372.xyz;
    param_177 = vec3<f32>(0f, 0f, 0f);
    let _e374 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    l_5 = _e374;
    let _e375 = world;
    param_178 = _e375;
    let _e376 = l_5;
    param_179 = _e376;
    let _e379 = unnamed.camera[3u];
    param_180 = _e379;
    let _e381 = unnamed_1.cloudLayer;
    param_181 = _e381;
    let _e383 = unnamed_1.cloudMotion;
    param_182 = _e383;
    let _e384 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182));
    clouds = _e384;
    phi_2281_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e388 = unnamed_1.cascadeView[3u];
        phi_2281_ = (_e388 < 0.5f);
    }
    let _e391 = phi_2281_;
    if _e391 {
        let _e393 = unnamed.drawLightProjection;
        let _e394 = world;
        let _e395 = surfaceNormal;
        let _e397 = (_e394 + (_e395 * 0.022f));
        shadowCoord = (_e393 * vec4<f32>(_e397.x, _e397.y, _e397.z, 1f)).xyz;
        let _e404 = shadowCoord;
        let _e408 = ((_e404.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e408.x;
        shadowCoord[1u] = _e408.y;
        let _e413 = entersSurface_u0028_();
        if _e413 {
            let _e414 = shadowCoord;
            let _e416 = unnamed.drawLightProjection;
            let _e417 = shadowOffset;
            param_183 = (_e414 + ((_e416 * vec4<f32>(_e417.x, _e417.y, _e417.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e426 = visibility_u0028_vf3_u003b((&param_183));
            let _e427 = clouds;
            return (_e426 * _e427);
        }
        let _e429 = (*through);
        if (_e429 > 0f) {
            let _e431 = shadowCoord;
            let _e433 = unnamed.drawLightProjection;
            let _e434 = l_5;
            let _e435 = (*through);
            let _e436 = (_e434 * _e435);
            param_184 = (_e431 + ((_e433 * vec4<f32>(_e436.x, _e436.y, _e436.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e445 = visibility_u0028_vf3_u003b((&param_184));
            let _e446 = clouds;
            return (_e445 * _e446);
        }
        let _e448 = shadowCoord;
        param_185 = _e448;
        let _e449 = visibility_u0028_vf3_u003b((&param_185));
        let _e450 = clouds;
        return (_e449 * _e450);
    }
    let _e452 = (*n_14);
    let _e453 = l_5;
    if (dot(_e452, _e453) < 0f) {
        let _e456 = (*n_14);
        local_30 = -(_e456);
    } else {
        let _e458 = (*n_14);
        local_30 = _e458;
    }
    let _e459 = local_30;
    b_2 = _e459;
    let _e460 = entersSurface_u0028_();
    lightEnters_2 = _e460;
    let _e461 = lightEnters_2;
    if _e461 {
        let _e462 = world;
        let _e463 = shadowOffset;
        param_186 = (_e462 + _e463);
        let _e465 = l_5;
        param_187 = _e465;
        let _e466 = (*dpdx_2);
        param_188 = _e466;
        let _e467 = (*dpdy_2);
        param_189 = _e467;
        let _e468 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188), (&param_189));
        let _e469 = clouds;
        return (_e468 * _e469);
    }
    let _e471 = (*through);
    if (_e471 > 0f) {
        let _e473 = world;
        let _e474 = l_5;
        let _e475 = (*through);
        param_190 = (_e473 + (_e474 * _e475));
        let _e478 = b_2;
        param_191 = _e478;
        let _e479 = (*dpdx_2);
        param_192 = _e479;
        let _e480 = (*dpdy_2);
        param_193 = _e480;
        let _e481 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193));
        let _e482 = clouds;
        return (_e481 * _e482);
    }
    let _e484 = world;
    param_194 = _e484;
    let _e485 = b_2;
    param_195 = _e485;
    let _e486 = (*dpdx_2);
    param_196 = _e486;
    let _e487 = (*dpdy_2);
    param_197 = _e487;
    let _e488 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_194), (&param_195), (&param_196), (&param_197));
    let _e489 = clouds;
    return (_e488 * _e489);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_208: vec2<f32>;
    var center_1: vec2<f32>;
    var param_209: vec2<f32>;
    var age: f32;
    var d_21: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_32: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e342 = layer_6;
        if (_e342 < 2i) {
            let _e344 = (*xz_1);
            let _e346 = layer_6;
            let _e349 = layer_6;
            p_13 = ((_e344 * 3.1f) + vec2<f32>((f32(_e346) * 17.3f), (f32(_e349) * 7.9f)));
            let _e354 = p_13;
            cell_3 = floor(_e354);
            let _e356 = cell_3;
            let _e357 = layer_6;
            param_208 = (_e356 + vec2((f32(_e357) * 31f)));
            let _e362 = hash21_u0028_vf2_u003b((&param_208));
            seed = _e362;
            let _e363 = cell_3;
            let _e366 = seed;
            let _e367 = cell_3;
            param_209 = (_e367 + vec2(5.7f));
            let _e370 = hash21_u0028_vf2_u003b((&param_209));
            center_1 = ((_e363 + vec2(0.25f)) + (vec2<f32>(_e366, _e370) * 0.5f));
            let _e374 = (*time_2);
            let _e376 = seed;
            age = fract(((_e374 * 1.1f) + (_e376 * 7.3f)));
            let _e380 = p_13;
            let _e381 = center_1;
            d_21 = (_e380 - _e381);
            let _e383 = d_21;
            r_3 = length(_e383);
            let _e385 = r_3;
            let _e386 = age;
            ring = (_e385 - (_e386 * 0.45f));
            let _e389 = ring;
            let _e392 = ring;
            let _e394 = ring;
            let _e399 = age;
            wave = ((sin((_e389 * 42f)) * exp(((-(_e392) * _e394) * 160f))) * (1f - _e399));
            let _e402 = r_3;
            if (_e402 > 0.0001f) {
                let _e404 = d_21;
                let _e405 = r_3;
                let _e408 = wave;
                local_32 = ((_e404 / vec2(_e405)) * _e408);
            } else {
                local_32 = vec2<f32>(0f, 0f);
            }
            let _e410 = local_32;
            let _e411 = slope_2;
            slope_2 = (_e411 + _e410);
            continue;
        } else {
            break;
        }
        continuing {
            let _e413 = layer_6;
            layer_6 = (_e413 + 1i);
        }
    }
    let _e415 = slope_2;
    return (_e415 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_6: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_7: ptr<function, f32>, ao_2: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_210: vec3<f32>;
    var cover_2: f32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: i32;
    var wet: f32;
    var snow: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_217: vec2<f32>;
    var param_218: vec2<f32>;
    var param_219: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_33: vec2<f32>;
    var param_220: vec2<f32>;
    var param_221: f32;
    var level: f32;
    var lying: f32;
    var param_222: vec2<f32>;

    let _e360 = world;
    param_210 = _e360;
    let _e361 = shelterCover_u0028_vf3_u003b((&param_210));
    boxes = _e361;
    let _e362 = boxes;
    let _e363 = world;
    param_211 = _e363;
    let _e364 = (*geometric);
    param_212 = _e364;
    param_213 = 0i;
    let _e365 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_211), (&param_212), (&param_213));
    cover_2 = max(_e362, _e365);
    let _e370 = unnamed_1.weatherData[0i][0u];
    let _e374 = unnamed_1.weatherData[1i][0u];
    let _e375 = cover_2;
    wet = mix(_e370, _e374, _e375);
    snow = 0f;
    let _e380 = unnamed_1.weatherData[0i][2u];
    let _e384 = unnamed_1.weatherData[1i][1u];
    if ((_e380 + _e384) > 0f) {
        let _e390 = unnamed_1.weatherData[0i][2u];
        let _e394 = unnamed_1.weatherData[1i][1u];
        let _e395 = boxes;
        let _e396 = world;
        param_214 = _e396;
        let _e397 = (*geometric);
        param_215 = _e397;
        param_216 = 1i;
        let _e398 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_214), (&param_215), (&param_216));
        snow = mix(_e390, _e394, max(_e395, _e398));
    }
    let _e404 = unnamed_1.weatherData[0i][1u];
    let _e405 = cover_2;
    puddles = (_e404 * (1f - _e405));
    let _e411 = unnamed_1.weatherData[20i][3u];
    let _e412 = cover_2;
    rings = (_e411 * (1f - _e412));
    let _e416 = (*geometric)[1u];
    up = clamp(_e416, 0f, 1f);
    let _e418 = world;
    let _e423 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e418.xz / vec2(max(_e423, 0.001f)));
    let _e427 = xz_2;
    param_217 = _e427;
    let _e428 = noise2_u0028_vf2_u003b((&param_217));
    let _e430 = xz_2;
    param_218 = ((_e430 * 2.7f) + vec2(3.1f));
    let _e434 = noise2_u0028_vf2_u003b((&param_218));
    let _e437 = xz_2;
    param_219 = ((_e437 * 7.3f) + vec2(1.7f));
    let _e441 = noise2_u0028_vf2_u003b((&param_219));
    pattern = (((0.62f * _e428) + (0.26f * _e434)) + (0.12f * _e441));
    let _e444 = wet;
    if (_e444 > 0f) {
        let _e446 = wet;
        let _e447 = up;
        let _e451 = pattern;
        w_1 = ((_e446 * (0.45f + (0.55f * _e447))) * (0.85f + (0.3f * _e451)));
        let _e455 = w_1;
        w_1 = clamp(_e455, 0f, 1f);
        let _e457 = w_1;
        let _e459 = (*metallic_3);
        let _e463 = (*base_6);
        (*base_6) = (_e463 * (1f - ((0.5f * _e457) * (1f - _e459))));
        let _e465 = (*roughness_7);
        let _e466 = (*roughness_7);
        let _e468 = w_1;
        (*roughness_7) = mix(_e465, min(_e466, 0.12f), _e468);
    }
    let _e470 = puddles;
    let _e472 = up;
    if ((_e470 > 0f) && (_e472 > 0.9f)) {
        let _e475 = puddles;
        let _e478 = puddles;
        let _e481 = pattern;
        let _e484 = up;
        water = (smoothstep(((1f - _e475) - 0.04f), ((1f - _e478) + 0.04f), (1f - _e481)) * smoothstep(0.9f, 0.97f, _e484));
        let _e487 = water;
        let _e489 = (*metallic_3);
        let _e493 = (*base_6);
        (*base_6) = (_e493 * (1f - ((0.35f * _e487) * (1f - _e489))));
        let _e495 = (*metallic_3);
        let _e496 = water;
        (*metallic_3) = mix(_e495, 0f, _e496);
        let _e498 = (*roughness_7);
        let _e499 = water;
        (*roughness_7) = mix(_e498, 0.02f, _e499);
        let _e501 = (*ao_2);
        let _e502 = water;
        (*ao_2) = mix(_e501, 1f, _e502);
        let _e504 = rings;
        if (_e504 > 0f) {
            let _e506 = rings;
            let _e507 = world;
            param_220 = _e507.xz;
            let _e511 = unnamed.camera[3u];
            param_221 = _e511;
            let _e512 = ripples_u0028_vf2_u003b_f1_u003b((&param_220), (&param_221));
            local_33 = (_e512 * _e506);
        } else {
            local_33 = vec2<f32>(0f, 0f);
        }
        let _e514 = local_33;
        slope_3 = _e514;
        let _e515 = (*n_15);
        let _e517 = slope_3[0u];
        let _e520 = slope_3[1u];
        let _e524 = water;
        (*n_15) = normalize(mix(_e515, normalize(vec3<f32>(-(_e517), 1f, -(_e520))), vec3(_e524)));
    }
    let _e528 = snow;
    if (_e528 > 0f) {
        let _e530 = up;
        level = smoothstep(0.1f, 0.7f, _e530);
        let _e532 = level;
        let _e533 = snow;
        let _e536 = snow;
        let _e539 = pattern;
        let _e542 = world;
        param_222 = (_e542.xz * 9.1f);
        let _e545 = noise2_u0028_vf2_u003b((&param_222));
        lying = (_e532 * smoothstep(((1f - _e533) - 0.1f), ((1f - _e536) + 0.1f), ((1f - (0.5f * _e539)) - (0.5f * _e545))));
        let _e550 = lying;
        snowCover = _e550;
        let _e551 = (*base_6);
        let _e552 = lying;
        (*base_6) = mix(_e551, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e552));
        let _e555 = (*metallic_3);
        let _e556 = lying;
        (*metallic_3) = mix(_e555, 0f, _e556);
        let _e558 = (*roughness_7);
        let _e559 = lying;
        (*roughness_7) = mix(_e558, 0.7f, _e559);
        let _e561 = (*ao_2);
        let _e562 = lying;
        (*ao_2) = mix(_e561, 1f, _e562);
        let _e564 = (*n_15);
        let _e565 = (*geometric);
        let _e566 = lying;
        (*n_15) = normalize(mix(_e564, _e565, vec3(_e566)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;

    let _e333 = coord;
    let _e334 = dpdx(_e333);
    uvX = _e334;
    let _e335 = coord;
    let _e336 = dpdy(_e335);
    uvY = _e336;
    let _e338 = uvX[0u];
    let _e340 = uvY[1u];
    let _e343 = uvX[1u];
    let _e345 = uvY[0u];
    det_1 = ((_e338 * _e340) - (_e343 * _e345));
    let _e348 = (*dpdy_3);
    let _e350 = uvX[0u];
    let _e352 = (*dpdx_3);
    let _e354 = uvY[0u];
    let _e357 = det_1;
    param_223 = (((_e348 * _e350) - (_e352 * _e354)) * select(1f, -1f, (_e357 < 0f)));
    param_224 = vec3<f32>(0f, 1f, 0f);
    let _e361 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    return _e361;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_16: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_34: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;

    let _e341 = world;
    let _e342 = dpdx(_e341);
    dx = _e342;
    let _e343 = world;
    let _e344 = dpdy(_e343);
    dy = _e344;
    let _e345 = coord;
    let _e346 = dpdx(_e345);
    uvX_1 = _e346;
    let _e347 = coord;
    let _e348 = dpdy(_e347);
    uvY_1 = _e348;
    let _e350 = uvX_1[0u];
    let _e352 = uvY_1[1u];
    let _e355 = uvX_1[1u];
    let _e357 = uvY_1[0u];
    det_2 = ((_e350 * _e352) - (_e355 * _e357));
    let _e360 = det_2;
    let _e361 = det_2;
    let _e363 = uvX_1;
    let _e364 = uvX_1;
    let _e367 = uvY_1;
    let _e368 = uvY_1;
    if ((_e360 * _e361) <= ((0.0000000001f * dot(_e363, _e364)) * dot(_e367, _e368))) {
        let _e372 = (*n_16);
        return _e372;
    }
    let _e373 = dx;
    let _e375 = uvY_1[1u];
    let _e377 = dy;
    let _e379 = uvX_1[1u];
    let _e382 = det_2;
    du = (((_e373 * _e375) - (_e377 * _e379)) * sign(_e382));
    let _e385 = dy;
    let _e387 = uvX_1[0u];
    let _e389 = dx;
    let _e391 = uvY_1[0u];
    let _e394 = det_2;
    dv = (((_e385 * _e387) - (_e389 * _e391)) * sign(_e394));
    let _e397 = du;
    let _e398 = (*n_16);
    let _e399 = (*n_16);
    let _e400 = du;
    tangent = (_e397 - (_e398 * dot(_e399, _e400)));
    let _e404 = tangent;
    let _e405 = tangent;
    let _e407 = du;
    let _e408 = du;
    if (dot(_e404, _e405) <= (0.0000000001f * dot(_e407, _e408))) {
        let _e412 = (*n_16);
        return _e412;
    }
    let _e413 = tangent;
    tangent = normalize(_e413);
    let _e415 = (*n_16);
    let _e416 = tangent;
    bitangent = cross(_e415, _e416);
    let _e418 = bitangent;
    let _e419 = dv;
    handedness = dot(_e418, _e419);
    let _e421 = handedness;
    let _e422 = handedness;
    let _e424 = dv;
    let _e425 = dv;
    if ((_e421 * _e422) <= (0.0000000001f * dot(_e424, _e425))) {
        let _e429 = (*n_16);
        return _e429;
    }
    let _e430 = (*sampleRGB);
    local_34 = ((_e430 * 2f) - vec3(1f));
    let _e436 = unnamed.emissionNormal[3u];
    let _e437 = local_34;
    let _e439 = (_e437.xy * _e436);
    local_34[0u] = _e439.x;
    local_34[1u] = _e439.y;
    let _e444 = tangent;
    let _e446 = local_34[0u];
    let _e448 = bitangent;
    let _e449 = handedness;
    let _e453 = local_34[1u];
    let _e456 = (*n_16);
    let _e458 = local_34[2u];
    param_225 = (((_e444 * _e446) + ((_e448 * sign(_e449)) * _e453)) + (_e456 * _e458));
    let _e461 = (*n_16);
    param_226 = _e461;
    let _e462 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
    return _e462;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_7: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_17: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_35: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_4: f32;
    var roughness_8: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: f32;
    var param_241: f32;
    var param_242: f32;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_11: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var l_6: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var local_36: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var local_37: f32;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec2<f32>;
    var param_261: f32;
    var param_262: vec3<f32>;
    var param_263: f32;
    var param_264: f32;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: f32;
    var param_269: vec3<f32>;
    var param_270: f32;
    var param_271: f32;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: f32;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var param_280: f32;
    var param_281: f32;
    var param_282: f32;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_38: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_286: i32;
    var entry: vec2<f32>;
    var local_39: vec2<f32>;
    var k_2: i32;
    var item: i32;
    var i_7: i32;
    var param_287: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_288: i32;
    var intensity_1: vec4<f32>;
    var param_289: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_290: i32;
    var settings_1: vec4<f32>;
    var param_291: i32;
    var angle: f32;
    var seen_1: f32;
    var param_292: f32;
    var param_293: bool;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var param_296: f32;
    var param_297: f32;
    var reflected: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: f32;
    var param_300: f32;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: f32;
    var param_305: vec3<f32>;
    var param_306: f32;
    var param_307: f32;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: f32;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: f32;
    var param_318: f32;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_40: f32;
    var reflection_2: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: f32;
    var param_324: f32;
    var param_325: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: f32;
    var param_331: f32;
    var param_332: f32;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: f32;
    var param_338: f32;
    var param_339: vec3<f32>;
    var view_1: i32;
    var param_340: i32;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: f32;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: vec3<f32>;
    var param_347: f32;
    var radiance: vec3<f32>;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var phi_6844_: bool;
    var phi_6900_: bool;
    var phi_7005_: bool;
    var phi_7013_: bool;
    var phi_7025_: bool;
    var phi_7040_: bool;

    let _e523 = unnamed.baseFactor;
    let _e524 = albedo;
    base_7 = (_e523 * _e524);
    let _e527 = unnamed.emissionNormal;
    emission = _e527.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e529 = surfaceNormal;
    param_227 = _e529;
    param_228 = vec3<f32>(0f, 1f, 0f);
    let _e530 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_227), (&param_228));
    n_17 = _e530;
    let _e531 = cardWorld_1;
    let _e532 = dpdx(_e531);
    dpdx_4 = _e532;
    let _e533 = cardWorld_1;
    let _e534 = dpdy(_e533);
    dpdy_4 = _e534;
    let _e536 = gl_FragCoord_1[2u];
    let _e537 = dpdx(_e536);
    let _e539 = gl_FragCoord_1[2u];
    let _e540 = dpdy(_e539);
    depthSlope_1 = vec2<f32>(_e537, _e540);
    let _e543 = metalRoughOcclusion[3u];
    if (_e543 > 0.5f) {
        let _e545 = mapRegion;
        tile_3 = (_e545.zw * 0.5f);
        let _e548 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e548)));
        let _e553 = mapRegion;
        let _e555 = coord;
        let _e556 = tile_3;
        let _e558 = edge_4;
        let _e559 = edge_4;
        let _e560 = tile_3;
        let _e561 = edge_4;
        uv_7 = (_e553.xy + clamp((_e555 * _e556), _e558, max(_e559, (_e560 - _e561))));
        let _e566 = uv_7;
        let _e567 = textureSample(atlasTexture, atlasSampler, _e566);
        colorMap = _e567;
        let _e568 = colorMap;
        param_229 = _e568.xyz;
        let _e570 = srgbToLinear_u0028_vf3_u003b((&param_229));
        let _e572 = colorMap[3u];
        let _e577 = base_7;
        base_7 = (_e577 * vec4<f32>(_e570.x, _e570.y, _e570.z, _e572));
        let _e579 = uv_7;
        let _e581 = tile_3[0u];
        let _e584 = textureSample(atlasTexture, atlasSampler, (_e579 + vec2<f32>(_e581, 0f)));
        let _e585 = n_17;
        param_230 = _e585;
        param_231 = _e584.xyz;
        let _e587 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_230), (&param_231));
        n_17 = _e587;
        let _e588 = uv_7;
        let _e590 = tile_3[1u];
        let _e593 = textureSample(atlasTexture, atlasSampler, (_e588 + vec2<f32>(0f, _e590)));
        orm = _e593.xyz;
        let _e595 = uv_7;
        let _e596 = tile_3;
        let _e598 = textureSample(atlasTexture, atlasSampler, (_e595 + _e596));
        param_232 = _e598.xyz;
        let _e600 = srgbToLinear_u0028_vf3_u003b((&param_232));
        let _e601 = emission;
        emission = (_e601 * _e600);
    }
    let _e603 = bakedMaterial;
    orm = _e603.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e607 = unnamed.drawFiber[3u];
    isStrand = (_e607 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e609 = isStrand;
    if _e609 {
        let _e612 = unnamed.drawFiber[3u];
        if (_e612 > 1.5f) {
            let _e614 = surfaceNormal;
            param_233 = _e614;
            param_234 = vec3<f32>(0f, 1f, 0f);
            let _e615 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_233), (&param_234));
            local_35 = _e615;
        } else {
            let _e616 = dpdx_4;
            param_235 = _e616;
            let _e617 = dpdy_4;
            param_236 = _e617;
            let _e618 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
            local_35 = _e618;
        }
        let _e619 = local_35;
        strand = _e619;
    }
    let _e621 = unnamed.drawScatter;
    scatter_2 = _e621.xyz;
    let _e624 = metalRoughOcclusion[0u];
    let _e626 = orm[2u];
    metallic_4 = clamp((_e624 * _e626), 0f, 1f);
    let _e630 = metalRoughOcclusion[1u];
    let _e632 = orm[1u];
    roughness_8 = clamp((_e630 * _e632), 0.045f, 1f);
    let _e636 = orm[0u];
    let _e638 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e636, _e638);
    let _e641 = unnamed.drawThin;
    thin = _e641.xyz;
    let _e644 = bakedMaterial[3u];
    let _e645 = thin;
    thin = (_e645 * _e644);
    let _e650 = unnamed_1.weatherData[1i][3u];
    let _e651 = (_e650 > 0f);
    phi_6844_ = _e651;
    if !(_e651) {
        let _e655 = unnamed_1.weatherData[0i];
        let _e658 = unnamed_1.weatherData[0i];
        let _e663 = unnamed_1.weatherData[1i][0u];
        let _e668 = unnamed_1.weatherData[1i][1u];
        phi_6844_ = (((dot(_e655, _e658) + _e663) + _e668) > 0f);
    }
    let _e672 = phi_6844_;
    weather = _e672;
    if NO_WEATHER {
        weather = false;
    }
    let _e673 = weather;
    if _e673 {
        let _e674 = base_7;
        b_3 = _e674.xyz;
        let _e676 = surfaceNormal;
        param_237 = _e676;
        param_238 = vec3<f32>(0f, 1f, 0f);
        let _e677 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
        let _e678 = b_3;
        param_239 = _e678;
        let _e679 = metallic_4;
        param_240 = _e679;
        let _e680 = roughness_8;
        param_241 = _e680;
        let _e681 = ao_3;
        param_242 = _e681;
        let _e682 = n_17;
        param_243 = _e682;
        param_244 = _e677;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
        let _e683 = param_239;
        b_3 = _e683;
        let _e684 = param_240;
        metallic_4 = _e684;
        let _e685 = param_241;
        roughness_8 = _e685;
        let _e686 = param_242;
        ao_3 = _e686;
        let _e687 = param_243;
        n_17 = _e687;
        let _e688 = b_3;
        base_7[0u] = _e688.x;
        base_7[1u] = _e688.y;
        base_7[2u] = _e688.z;
    }
    let _e695 = base_7;
    shadedBase = _e695.xyz;
    let _e697 = metallic_4;
    let _e699 = snowCover;
    let _e702 = scatter_2;
    scatter_2 = (_e702 * ((1f - _e697) * (1f - _e699)));
    let _e706 = unnamed.drawScatter[3u];
    let _e707 = (_e706 > 0f);
    phi_6900_ = _e707;
    if _e707 {
        let _e708 = scatter_2;
        phi_6900_ = any((_e708 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e712 = phi_6900_;
    isSoft = _e712;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e713 = surfaceNormal;
    param_245 = _e713;
    let _e714 = n_17;
    param_246 = _e714;
    let _e715 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_245), (&param_246));
    smoothNormal_1 = _e715;
    let _e716 = snowCover;
    if (_e716 > 0.5f) {
        isStrand = false;
    }
    let _e718 = isSoft;
    if _e718 {
        let _e721 = unnamed.drawScatter[3u];
        lightDepth = _e721;
        let _e722 = smoothNormal_1;
        let _e725 = unnamed.drawScatter[3u];
        shadowOffset = (_e722 * _e725);
    }
    let _e727 = isStrand;
    if _e727 {
        isSoft = false;
        let _e730 = unnamed.drawFiber[2u];
        lightDepth = _e730;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e731 = metallic_4;
    let _e733 = snowCover;
    let _e736 = thin;
    thin = (_e736 * ((1f - _e731) * (1f - _e733)));
    let _e738 = thin;
    translucent = any((_e738 > vec3<f32>(0f, 0f, 0f)));
    let _e741 = shadedBase;
    let _e742 = thin;
    let _e747 = shadedBase;
    shadedBase = (_e747 / max(vec3<f32>(1f, 1f, 1f), (_e741 * (vec3(1f) + _e742))));
    let _e749 = shadedBase;
    let _e750 = thin;
    farBase = (_e749 * _e750);
    let _e753 = unnamed.camera;
    let _e755 = world;
    param_247 = (_e753.xyz - _e755);
    let _e757 = n_17;
    param_248 = _e757;
    let _e758 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_247), (&param_248));
    v_11 = _e758;
    let _e760 = unnamed.sun;
    param_249 = _e760.xyz;
    param_250 = vec3<f32>(0f, 0f, 0f);
    let _e762 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_249), (&param_250));
    l_6 = _e762;
    let _e763 = isStrand;
    if _e763 {
        let _e766 = unnamed.drawFiber[3u];
        if (_e766 > 1.5f) {
            let _e768 = strand;
            let _e769 = v_11;
            param_251 = (_e768 + (_e769 * 0.5f));
            let _e772 = strand;
            param_252 = _e772;
            let _e773 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_36 = _e773;
        } else {
            let _e774 = v_11;
            let _e775 = strand;
            let _e776 = v_11;
            let _e777 = strand;
            param_253 = (_e774 - (_e775 * dot(_e776, _e777)));
            let _e781 = n_17;
            param_254 = _e781;
            let _e782 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
            local_36 = _e782;
        }
        let _e783 = local_36;
        n_17 = _e783;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7005_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e787 = unnamed_1.cascadeView[3u];
        phi_7005_ = (_e787 < 0.5f);
    }
    let _e790 = phi_7005_;
    phi_7013_ = _e790;
    if !(_e790) {
        let _e792 = n_17;
        let _e793 = l_6;
        phi_7013_ = (dot(_e792, _e793) > 0f);
    }
    let _e797 = phi_7013_;
    let _e798 = translucent;
    let _e800 = isSoft;
    let _e802 = isStrand;
    let _e803 = (((_e797 || _e798) || _e800) || _e802);
    phi_7025_ = _e803;
    if !(_e803) {
        let _e805 = debugView_u0028_();
        phi_7025_ = (_e805 == 9i);
    }
    let _e808 = phi_7025_;
    if _e808 {
        let _e809 = surfaceNormal;
        param_255 = _e809;
        let _e810 = n_17;
        param_256 = _e810;
        let _e811 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        let _e812 = translucent;
        phi_7040_ = _e812;
        if _e812 {
            let _e813 = n_17;
            let _e814 = l_6;
            phi_7040_ = (dot(_e813, _e814) < 0f);
        }
        let _e818 = phi_7040_;
        if _e818 {
            let _e821 = unnamed.drawThin[3u];
            local_37 = _e821;
        } else {
            local_37 = 0f;
        }
        param_257 = _e811;
        let _e822 = dpdx_4;
        param_258 = _e822;
        let _e823 = dpdy_4;
        param_259 = _e823;
        let _e824 = depthSlope_1;
        param_260 = _e824;
        let _e825 = local_37;
        param_261 = _e825;
        let _e826 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261));
        shadow_3 = _e826;
        let _e827 = shadow_3;
        if (_e827 > 0f) {
            let _e829 = isStrand;
            if _e829 {
                let _e830 = shadedBase;
                param_262 = _e830;
                let _e831 = roughness_8;
                param_263 = _e831;
                param_264 = 1f;
                let _e832 = strand;
                param_265 = _e832;
                let _e833 = v_11;
                param_266 = _e833;
                let _e834 = l_6;
                param_267 = _e834;
                let _e835 = shadow_3;
                param_268 = _e835;
                let _e836 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267), (&param_268));
                direct_1 = _e836;
            } else {
                let _e837 = isSoft;
                if _e837 {
                    let _e838 = shadedBase;
                    param_269 = _e838;
                    let _e839 = roughness_8;
                    param_270 = _e839;
                    param_271 = 1f;
                    let _e840 = scatter_2;
                    param_272 = _e840;
                    let _e841 = n_17;
                    param_273 = _e841;
                    let _e842 = smoothNormal_1;
                    param_274 = _e842;
                    let _e843 = v_11;
                    param_275 = _e843;
                    let _e844 = l_6;
                    param_276 = _e844;
                    let _e845 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276));
                    let _e846 = shadow_3;
                    param_277 = _e846;
                    let _e847 = scatter_2;
                    param_278 = _e847;
                    let _e848 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_277), (&param_278));
                    let _e849 = shadow_3;
                    direct_1 = (_e845 * (_e848 / vec3(_e849)));
                } else {
                    let _e853 = shadedBase;
                    param_279 = _e853;
                    let _e854 = metallic_4;
                    param_280 = _e854;
                    let _e855 = roughness_8;
                    param_281 = _e855;
                    param_282 = 1f;
                    let _e856 = n_17;
                    param_283 = _e856;
                    let _e857 = v_11;
                    param_284 = _e857;
                    let _e858 = l_6;
                    param_285 = _e858;
                    let _e859 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285));
                    direct_1 = _e859;
                }
            }
            let _e860 = translucent;
            if _e860 {
                let _e861 = farBase;
                let _e862 = n_17;
                let _e863 = l_6;
                let _e869 = direct_1;
                direct_1 = (_e869 + (_e861 * (0.96f * max(-(dot(_e862, _e863)), 0f))));
            }
            let _e873 = unnamed_1.skyLight[0i];
            let _e875 = shadow_3;
            let _e877 = direct_1;
            direct_1 = (_e877 * (_e873.xyz * _e875));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e882 = unnamed_1.localLights[0i][0u];
    clustered = (_e882 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e884 = clustered;
    if _e884 {
        let _e887 = unnamed_1.localLights[1i];
        grid_3 = _e887;
        let _e890 = unnamed_1.localLights[2i];
        slices = _e890;
        let _e891 = screenPosition;
        let _e894 = screenPosition[2u];
        ndc_5 = (_e891.xy / vec2(_e894));
        let _e897 = ndc_5;
        let _e901 = grid_3;
        let _e905 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e897 * 0.5f) + vec2(0.5f)) * _e901.xy)), vec2<f32>(0f, 0f), (_e905.xy - vec2(1f))));
        let _e911 = world;
        let _e913 = unnamed.camera;
        range_3 = length((_e911 - _e913.xyz));
        let _e917 = range_3;
        let _e919 = slices[0u];
        if (_e917 <= _e919) {
            local_38 = 0i;
        } else {
            let _e921 = range_3;
            let _e923 = slices[0u];
            let _e927 = slices[1u];
            local_38 = i32(floor((log((_e921 / _e923)) * _e927)));
        }
        let _e931 = local_38;
        slice = _e931;
        let _e932 = slice;
        let _e934 = grid_3[2u];
        if (_e932 < i32(_e934)) {
            let _e937 = slice;
            let _e939 = grid_3[1u];
            let _e943 = tile_4[1u];
            let _e946 = grid_3[0u];
            let _e950 = tile_4[0u];
            cluster = ((((_e937 * i32(_e939)) + _e943) * i32(_e946)) + _e950);
            let _e953 = grid_3[3u];
            let _e955 = cluster;
            param_286 = (i32(_e953) + (_e955 / 2i));
            let _e958 = lightTexel_u0028_i1_u003b((&param_286));
            ranges = _e958;
            let _e959 = cluster;
            if ((_e959 & 1i) == 0i) {
                let _e962 = ranges;
                local_39 = _e962.xy;
            } else {
                let _e964 = ranges;
                local_39 = _e964.zw;
            }
            let _e966 = local_39;
            entry = _e966;
            let _e968 = entry[0u];
            first_2 = i32(_e968);
            let _e971 = entry[1u];
            count_5 = i32(_e971);
        }
    }
    k_2 = 0i;
    loop {
        let _e973 = k_2;
        let _e974 = count_5;
        if (_e973 < _e974) {
            let _e976 = first_2;
            let _e977 = k_2;
            item = (_e976 + _e977);
            let _e982 = unnamed_1.localLights[2i][2u];
            let _e984 = item;
            param_287 = (i32(_e982) + (_e984 / 4i));
            let _e987 = lightTexel_u0028_i1_u003b((&param_287));
            let _e988 = item;
            let _e989 = (_e988 & 3i);
            i_7 = i32(select(select(select(_e987[0i], _e987[1i], (1i == _e989)), _e987[2i], (2i == _e989)), _e987[3i], (3i == _e989)));
            let _e1005 = i_7;
            offset_13 = (4i * _e1005);
            let _e1007 = offset_13;
            param_288 = _e1007;
            let _e1008 = lightTexel_u0028_i1_u003b((&param_288));
            source = _e1008;
            let _e1009 = offset_13;
            param_289 = (_e1009 + 1i);
            let _e1011 = lightTexel_u0028_i1_u003b((&param_289));
            intensity_1 = _e1011;
            let _e1012 = intensity_1;
            if !(any((_e1012.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1017 = source;
            let _e1019 = world;
            delta = (_e1017.xyz - _e1019);
            let _e1021 = delta;
            let _e1022 = delta;
            d2_ = dot(_e1021, _e1022);
            let _e1025 = source[3u];
            let _e1027 = source[3u];
            r2_ = (_e1025 * _e1027);
            let _e1029 = d2_;
            let _e1031 = d2_;
            let _e1032 = r2_;
            if ((_e1029 <= 0.00000000000000000001f) || (_e1031 >= _e1032)) {
                continue;
            }
            let _e1035 = delta;
            let _e1036 = d2_;
            toward = (_e1035 * inverseSqrt(_e1036));
            let _e1039 = n_17;
            let _e1040 = toward;
            let _e1043 = translucent;
            let _e1046 = isSoft;
            let _e1049 = isStrand;
            if ((((dot(_e1039, _e1040) <= 0f) && !(_e1043)) && !(_e1046)) && !(_e1049)) {
                continue;
            }
            let _e1052 = d2_;
            let _e1053 = r2_;
            ratio = (_e1052 / _e1053);
            let _e1055 = ratio;
            let _e1056 = ratio;
            cutoff = max(0f, (1f - (_e1055 * _e1056)));
            let _e1060 = cutoff;
            let _e1061 = cutoff;
            let _e1063 = d2_;
            attenuation = ((_e1060 * _e1061) / max(_e1063, 0.0001f));
            let _e1067 = intensity_1[3u];
            spot_1 = (_e1067 > 0.5f);
            let _e1069 = offset_13;
            param_290 = (_e1069 + 2i);
            let _e1071 = lightTexel_u0028_i1_u003b((&param_290));
            cone = _e1071;
            let _e1072 = offset_13;
            param_291 = (_e1072 + 3i);
            let _e1074 = lightTexel_u0028_i1_u003b((&param_291));
            settings_1 = _e1074;
            let _e1075 = spot_1;
            if _e1075 {
                let _e1076 = cone;
                let _e1078 = toward;
                angle = dot(_e1076.xyz, -(_e1078));
                let _e1081 = angle;
                let _e1083 = cone[3u];
                if (_e1081 <= _e1083) {
                    continue;
                }
                let _e1086 = settings_1[0u];
                let _e1088 = cone[3u];
                if (_e1086 > _e1088) {
                    let _e1091 = cone[3u];
                    let _e1093 = settings_1[0u];
                    let _e1094 = angle;
                    let _e1096 = attenuation;
                    attenuation = (_e1096 * smoothstep(_e1091, _e1093, _e1094));
                }
            }
            seen_1 = 1f;
            let _e1099 = settings_1[1u];
            if (_e1099 > 0.5f) {
                let _e1101 = d2_;
                let _e1104 = settings_1[1u];
                param_292 = _e1104;
                let _e1105 = spot_1;
                param_293 = _e1105;
                let _e1106 = source;
                param_294 = _e1106.xyz;
                let _e1108 = toward;
                param_295 = _e1108;
                param_296 = sqrt(_e1101);
                let _e1110 = cone[3u];
                param_297 = _e1110;
                let _e1111 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297));
                seen_1 = _e1111;
            }
            let _e1112 = seen_1;
            let _e1113 = attenuation;
            attenuation = (_e1113 * _e1112);
            let _e1115 = isStrand;
            if _e1115 {
                let _e1116 = shadedBase;
                param_298 = _e1116;
                let _e1117 = roughness_8;
                param_299 = _e1117;
                let _e1119 = settings_1[3u];
                param_300 = _e1119;
                let _e1120 = strand;
                param_301 = _e1120;
                let _e1121 = v_11;
                param_302 = _e1121;
                let _e1122 = toward;
                param_303 = _e1122;
                let _e1123 = seen_1;
                param_304 = _e1123;
                let _e1124 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303), (&param_304));
                reflected = _e1124;
            } else {
                let _e1125 = isSoft;
                if _e1125 {
                    let _e1126 = shadedBase;
                    param_305 = _e1126;
                    let _e1127 = roughness_8;
                    param_306 = _e1127;
                    let _e1129 = settings_1[3u];
                    param_307 = _e1129;
                    let _e1130 = scatter_2;
                    param_308 = _e1130;
                    let _e1131 = n_17;
                    param_309 = _e1131;
                    let _e1132 = smoothNormal_1;
                    param_310 = _e1132;
                    let _e1133 = v_11;
                    param_311 = _e1133;
                    let _e1134 = toward;
                    param_312 = _e1134;
                    let _e1135 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310), (&param_311), (&param_312));
                    let _e1136 = seen_1;
                    param_313 = _e1136;
                    let _e1137 = scatter_2;
                    param_314 = _e1137;
                    let _e1138 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_313), (&param_314));
                    let _e1139 = seen_1;
                    reflected = (_e1135 * (_e1138 / vec3(max(_e1139, 0.00001f))));
                } else {
                    let _e1144 = shadedBase;
                    param_315 = _e1144;
                    let _e1145 = metallic_4;
                    param_316 = _e1145;
                    let _e1146 = roughness_8;
                    param_317 = _e1146;
                    let _e1148 = settings_1[3u];
                    param_318 = _e1148;
                    let _e1149 = n_17;
                    param_319 = _e1149;
                    let _e1150 = v_11;
                    param_320 = _e1150;
                    let _e1151 = toward;
                    param_321 = _e1151;
                    let _e1152 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321));
                    reflected = _e1152;
                }
            }
            let _e1153 = translucent;
            if _e1153 {
                let _e1154 = farBase;
                let _e1155 = n_17;
                let _e1156 = toward;
                let _e1162 = reflected;
                reflected = (_e1162 + (_e1154 * (0.96f * max(-(dot(_e1155, _e1156)), 0f))));
            }
            let _e1164 = reflected;
            let _e1165 = intensity_1;
            let _e1168 = attenuation;
            let _e1171 = direct_1;
            direct_1 = (_e1171 + ((_e1164 * _e1165.xyz) * (_e1168 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1173 = k_2;
            k_2 = (_e1173 + 1i);
        }
    }
    let _e1175 = isStrand;
    if _e1175 {
        let _e1176 = roughness_8;
        local_40 = max(_e1176, 0.8f);
    } else {
        let _e1178 = roughness_8;
        local_40 = _e1178;
    }
    let _e1179 = shadedBase;
    param_322 = _e1179;
    let _e1180 = metallic_4;
    param_323 = _e1180;
    let _e1181 = local_40;
    param_324 = _e1181;
    let _e1182 = ao_3;
    param_325 = _e1182;
    let _e1183 = n_17;
    param_326 = _e1183;
    let _e1184 = v_11;
    param_327 = _e1184;
    let _e1185 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328));
    let _e1186 = param_328;
    reflection_2 = _e1186;
    ambient_1 = _e1185;
    let _e1187 = translucent;
    if _e1187 {
        let _e1188 = n_17;
        let _e1190 = farBase;
        param_329 = _e1190;
        param_330 = 0f;
        param_331 = 1f;
        let _e1191 = ao_3;
        param_332 = _e1191;
        param_333 = -(_e1188);
        let _e1192 = v_11;
        param_334 = _e1192;
        let _e1193 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335));
        let _e1194 = param_335;
        mirrored = _e1194;
        behind_1 = _e1193;
        let _e1195 = behind_1;
        let _e1196 = mirrored;
        let _e1198 = ambient_1;
        ambient_1 = (_e1198 + (_e1195 - _e1196));
    }
    let _e1200 = shadedBase;
    param_336 = _e1200;
    let _e1201 = metallic_4;
    param_337 = _e1201;
    let _e1202 = ao_3;
    param_338 = _e1202;
    let _e1203 = n_17;
    param_339 = _e1203;
    let _e1204 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_336), (&param_337), (&param_338), (&param_339));
    flash_1 = _e1204;
    let _e1205 = debugView_u0028_();
    view_1 = _e1205;
    let _e1206 = view_1;
    if (_e1206 != 0i) {
        let _e1208 = direct_1;
        let _e1209 = flash_1;
        let _e1213 = unnamed.sun[3u];
        let _e1215 = ambient_1;
        let _e1216 = reflection_2;
        let _e1220 = unnamed.sun[3u];
        let _e1222 = reflection_2;
        let _e1225 = unnamed.sun[3u];
        let _e1227 = view_1;
        param_340 = _e1227;
        let _e1228 = base_7;
        param_341 = _e1228.xyz;
        let _e1230 = n_17;
        param_342 = _e1230;
        let _e1231 = roughness_8;
        param_343 = _e1231;
        param_344 = ((_e1208 + _e1209) * _e1213);
        param_345 = ((_e1215 - _e1216) * _e1220);
        param_346 = (_e1222 * _e1225);
        let _e1232 = shadow_3;
        param_347 = _e1232;
        let _e1233 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
        return _e1233;
    }
    let _e1234 = flash_1;
    let _e1235 = ambient_1;
    ambient_1 = (_e1235 + _e1234);
    let _e1237 = direct_1;
    let _e1238 = ambient_1;
    let _e1240 = emission;
    param_348 = ((_e1237 + _e1238) + _e1240);
    let _e1242 = applyHaze_u0028_vf3_u003b((&param_348));
    let _e1245 = unnamed.sun[3u];
    radiance = (_e1242 * _e1245);
    let _e1248 = surfaceMode[1u];
    if (_e1248 > 0.5f) {
        let _e1250 = radiance;
        let _e1253 = clamp(_e1250, vec3(0f), vec3(65504f));
        let _e1255 = base_7[3u];
        return vec4<f32>(_e1253.x, _e1253.y, _e1253.z, _e1255);
    }
    let _e1260 = radiance;
    param_349 = _e1260;
    let _e1261 = linearToSrgb_u0028_vf3_u003b((&param_349));
    let _e1263 = base_7[3u];
    return vec4<f32>(_e1261.x, _e1261.y, _e1261.z, _e1263);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_6: u32;

    let _e329 = (*p_14);
    let _e332 = unnamed.impostorTile[0u];
    let _e336 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e329 * _e332) / vec3((6f * _e336))))) + vec3(512i));
    let _e345 = cell_4[0u];
    let _e349 = cell_4[1u];
    let _e354 = cell_4[2u];
    h_6 = (((bitcast<u32>(_e345) * 2654435761u) ^ (bitcast<u32>(_e349) * 2246822519u)) ^ (bitcast<u32>(_e354) * 3266489917u));
    let _e358 = h_6;
    let _e359 = h_6;
    h_6 = ((_e358 ^ (_e359 >> u32(15i))) * 2146121005u);
    let _e364 = h_6;
    let _e365 = h_6;
    h_6 = ((_e364 ^ (_e365 >> u32(14i))) * 2221713035u);
    let _e370 = h_6;
    let _e371 = h_6;
    return (f32(((_e370 ^ (_e371 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_6: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e330 = (*lod);
    let _e335 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e330)))) / _e335.xy);
    let _e339 = (*cell_5);
    let _e340 = (*at_6);
    let _e341 = inset;
    let _e342 = inset;
    let _e349 = unnamed.impostorShape[1u];
    let _e352 = unnamed.impostorShape[2u];
    let _e355 = unnamed.impostorTile[3u];
    return ((_e339 + clamp(_e340, _e341, (vec2(1f) - _e342))) / vec2<f32>(_e349, (_e352 * (1f + _e355))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_22: vec3<f32>;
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
    var param_350: vec2<f32>;
    var param_351: vec2<f32>;
    var param_352: f32;
    var reach_2: f32;
    var place_1: vec2<f32>;
    var param_353: vec2<f32>;
    var param_354: vec2<f32>;
    var param_355: f32;
    var base_8: vec4<f32>;
    var order: f32;
    var param_356: vec3<f32>;
    var param_357: vec2<f32>;
    var param_358: vec2<f32>;
    var param_359: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_8017_: bool;
    var phi_8051_: bool;
    var phi_8057_: bool;
    var phi_8075_: bool;
    var phi_8085_: bool;

    let _e365 = (*view_2)[3u];
    if (_e365 <= 0f) {
        return;
    }
    let _e367 = (*view_2);
    d_22 = _e367.xyz;
    let _e370 = d_22[2u];
    let _e372 = d_22[0u];
    right = normalize(vec3<f32>(_e370, 0f, -(_e372)));
    let _e376 = d_22;
    let _e377 = right;
    up_1 = cross(_e376, _e377);
    let _e379 = d_22;
    level_1 = length(_e379.xz);
    let _e384 = unnamed.impostorCenter[3u];
    wide = _e384;
    let _e387 = unnamed.impostorShape[0u];
    tall = _e387;
    let _e388 = wide;
    let _e389 = tall;
    let _e390 = level_1;
    let _e392 = wide;
    let _e394 = d_22[1u];
    size_5 = vec2<f32>(_e388, ((_e389 * _e390) + (_e392 * _e394)));
    let _e398 = wide;
    let _e399 = level_1;
    let _e401 = tall;
    let _e403 = d_22[1u];
    deep = ((_e398 * _e399) + (_e401 * _e403));
    let _e406 = (*toward_1);
    let _e407 = d_22;
    lean = max(dot(_e406, _e407), 0.3f);
    let _e410 = cardPoint_1;
    let _e411 = right;
    let _e413 = cardPoint_1;
    let _e414 = up_1;
    at_7 = vec2<f32>(dot(_e410, _e411), dot(_e413, _e414));
    let _e417 = (*toward_1);
    let _e418 = right;
    let _e420 = (*toward_1);
    let _e421 = up_1;
    along_1 = vec2<f32>(dot(_e417, _e418), dot(_e420, _e421));
    let _e424 = at_7;
    let _e426 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e424) / _e426));
    let _e429 = uv_8;
    param_350 = _e429;
    let _e430 = (*cell_6);
    param_351 = _e430;
    let _e431 = (*lod_1);
    param_352 = _e431;
    let _e432 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_350), (&param_351), (&param_352));
    let _e433 = (*lod_1);
    let _e434 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e432, _e433);
    depth_2 = ((_e434.z * 2f) - 1f);
    let _e438 = depth_2;
    let _e439 = deep;
    let _e441 = cardPoint_1;
    let _e442 = d_22;
    let _e445 = lean;
    reach_2 = (((_e438 * _e439) - dot(_e441, _e442)) / _e445);
    let _e447 = at_7;
    let _e448 = along_1;
    let _e449 = reach_2;
    let _e453 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e447 + (_e448 * _e449))) / _e453));
    let _e456 = uv_8;
    let _e458 = any((_e456 < vec2<f32>(0f, 0f)));
    phi_8017_ = _e458;
    if !(_e458) {
        let _e460 = uv_8;
        phi_8017_ = any((_e460 > vec2<f32>(1f, 1f)));
    }
    let _e464 = phi_8017_;
    if _e464 {
        return;
    }
    let _e465 = uv_8;
    place_1 = _e465;
    let _e466 = uv_8;
    param_353 = _e466;
    let _e467 = (*cell_6);
    param_354 = _e467;
    let _e468 = (*lod_1);
    param_355 = _e468;
    let _e469 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_353), (&param_354), (&param_355));
    uv_8 = _e469;
    let _e470 = uv_8;
    let _e471 = (*lod_1);
    let _e472 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e470, _e471);
    base_8 = _e472;
    order = 0f;
    let _e474 = cardAutumn_1[3u];
    let _e475 = (_e474 < 1f);
    phi_8051_ = _e475;
    if !(_e475) {
        let _e478 = viewColumns_1[3u];
        phi_8051_ = (_e478 > 0f);
    }
    let _e481 = phi_8051_;
    phi_8057_ = _e481;
    if _e481 {
        let _e483 = base_8[3u];
        phi_8057_ = (_e483 > 0f);
    }
    let _e486 = phi_8057_;
    if _e486 {
        let _e487 = cardPoint_1;
        let _e488 = (*toward_1);
        let _e489 = reach_2;
        param_356 = (_e487 + (_e488 * _e489));
        let _e492 = impostorOrder_u0028_vf3_u003b((&param_356));
        order = _e492;
    }
    let _e494 = cardAutumn_1[3u];
    let _e495 = (_e494 < 1f);
    phi_8075_ = _e495;
    if _e495 {
        let _e497 = base_8[3u];
        phi_8075_ = (_e497 > 0f);
    }
    let _e500 = phi_8075_;
    phi_8085_ = _e500;
    if _e500 {
        let _e501 = order;
        let _e505 = cardAutumn_1[3u];
        phi_8085_ = (((_e501 * 0.998f) + 0.001f) >= _e505);
    }
    let _e508 = phi_8085_;
    if _e508 {
        let _e509 = (*cell_6);
        let _e512 = unnamed.impostorShape[2u];
        let _e515 = place_1;
        param_357 = _e515;
        param_358 = (_e509 + vec2<f32>(0f, _e512));
        let _e516 = (*lod_1);
        param_359 = _e516;
        let _e517 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_357), (&param_358), (&param_359));
        uv_8 = _e517;
        let _e518 = uv_8;
        let _e519 = (*lod_1);
        let _e520 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e518, _e519);
        base_8 = _e520;
    }
    let _e522 = (*view_2)[3u];
    let _e524 = base_8[3u];
    weight_1 = (_e522 * _e524);
    let _e526 = weight_1;
    if (_e526 <= 0f) {
        return;
    }
    let _e528 = weight_1;
    let _e530 = (*sum).alpha;
    (*sum).alpha = (_e530 + _e528);
    let _e533 = uv_8;
    let _e534 = (*lod_1);
    let _e535 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e533, _e534);
    shape_1 = _e535;
    let _e536 = shape_1;
    tilt = ((_e536.xy * 2f) - vec2(1f));
    let _e541 = uv_8;
    let _e542 = (*lod_1);
    let _e545 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e541, max((_e542 - 1f), 0f));
    rough = _e545;
    let _e547 = viewColumns_1[3u];
    let _e549 = viewRows_1[3u];
    if ((_e547 + _e549) > 0f) {
        let _e553 = viewColumns_1[3u];
        let _e555 = order;
        turned = clamp(((_e553 * 1.6f) - (0.6f * (1f - _e555))), 0f, 1f);
        let _e561 = viewRows_1[3u];
        let _e564 = cardAutumn_1;
        let _e566 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e561)), _e564.xyz, vec3(_e566));
        let _e569 = leaf;
        let _e571 = rough[3u];
        let _e574 = base_8;
        let _e576 = (_e574.xyz * mix(vec3<f32>(1f, 1f, 1f), _e569, vec3(_e571)));
        base_8[0u] = _e576.x;
        base_8[1u] = _e576.y;
        base_8[2u] = _e576.z;
    }
    let _e583 = weight_1;
    let _e584 = base_8;
    let _e588 = (*sum).color;
    (*sum).color = (_e588 + (_e584.xyz * _e583));
    let _e591 = weight_1;
    let _e592 = right;
    let _e594 = tilt[0u];
    let _e596 = up_1;
    let _e598 = tilt[1u];
    let _e601 = d_22;
    let _e602 = tilt;
    let _e603 = tilt;
    let _e612 = (*sum).normal;
    (*sum).normal = (_e612 + ((((_e592 * _e594) + (_e596 * _e598)) + (_e601 * sqrt(max(0f, (1f - dot(_e602, _e603)))))) * _e591));
    let _e615 = weight_1;
    let _e616 = rough;
    let _e617 = _e616.xyz;
    let _e619 = shape_1[3u];
    let _e626 = (*sum).material;
    (*sum).material = (_e626 + (vec4<f32>(_e617.x, _e617.y, _e617.z, _e619) * _e615));
    let _e629 = weight_1;
    let _e630 = reach_2;
    let _e633 = (*sum).reach;
    (*sum).reach = (_e633 + (_e629 * _e630));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_360: vec4<f32>;
    var param_361: vec2<f32>;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: ImpostorPoint;
    var param_365: vec4<f32>;
    var param_366: vec2<f32>;
    var param_367: vec3<f32>;
    var param_368: f32;
    var param_369: ImpostorPoint;
    var param_370: vec4<f32>;
    var param_371: vec2<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var param_374: ImpostorPoint;
    var share_1: f32;

    let _e353 = unnamed.impostorTile;
    let _e358 = unnamed.impostorCenter[3u];
    let _e361 = unnamed.impostorShape[0u];
    texels = ((_e353.xy * 0.5f) / vec2<f32>(_e358, _e361));
    let _e364 = cardPoint_1;
    let _e365 = dpdx(_e364);
    dx_1 = _e365;
    let _e366 = cardPoint_1;
    let _e367 = dpdy(_e366);
    dy_1 = _e367;
    let _e368 = dx_1;
    let _e369 = dx_1;
    let _e371 = dy_1;
    let _e372 = dy_1;
    let _e379 = texels[0u];
    let _e381 = texels[1u];
    let _e388 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e368, _e369), dot(_e371, _e372)), 0.000000000001f))) + log2(max(_e379, _e381))) - 0.5f), 0f, _e388);
    let _e390 = cardEye_1;
    let _e391 = cardPoint_1;
    toward_2 = normalize((_e390 - _e391));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e395 = viewColumns_1[0u];
    let _e397 = viewRows_1[0u];
    let _e399 = view0_1;
    param_360 = _e399;
    param_361 = vec2<f32>(_e395, _e397);
    let _e400 = toward_2;
    param_362 = _e400;
    let _e401 = lod_2;
    param_363 = _e401;
    let _e402 = sum_1;
    param_364 = _e402;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
    let _e403 = param_364;
    sum_1 = _e403;
    let _e405 = sum_1.alpha;
    let _e407 = view1_1[3u];
    let _e410 = view2_1[3u];
    if (((_e405 + _e407) + _e410) >= 0.49f) {
        let _e414 = viewColumns_1[1u];
        let _e416 = viewRows_1[1u];
        let _e418 = view1_1;
        param_365 = _e418;
        param_366 = vec2<f32>(_e414, _e416);
        let _e419 = toward_2;
        param_367 = _e419;
        let _e420 = lod_2;
        param_368 = _e420;
        let _e421 = sum_1;
        param_369 = _e421;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_365), (&param_366), (&param_367), (&param_368), (&param_369));
        let _e422 = param_369;
        sum_1 = _e422;
    }
    let _e424 = sum_1.alpha;
    let _e426 = view2_1[3u];
    if ((_e424 + _e426) >= 0.49f) {
        let _e430 = viewColumns_1[2u];
        let _e432 = viewRows_1[2u];
        let _e434 = view2_1;
        param_370 = _e434;
        param_371 = vec2<f32>(_e430, _e432);
        let _e435 = toward_2;
        param_372 = _e435;
        let _e436 = lod_2;
        param_373 = _e436;
        let _e437 = sum_1;
        param_374 = _e437;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_370), (&param_371), (&param_372), (&param_373), (&param_374));
        let _e438 = param_374;
        sum_1 = _e438;
    }
    let _e440 = sum_1.alpha;
    share_1 = (1f / max(_e440, 0.001f));
    let _e444 = sum_1.color;
    let _e445 = share_1;
    (*color) = (_e444 * _e445);
    let _e448 = sum_1.normal;
    (*normal_1) = _e448;
    let _e450 = sum_1.material;
    let _e451 = share_1;
    (*material) = (_e450 * _e451);
    let _e453 = cardPoint_1;
    let _e454 = toward_2;
    let _e456 = sum_1.reach;
    let _e457 = share_1;
    (*point) = (_e453 + (_e454 * (_e456 * _e457)));
    let _e462 = sum_1.alpha;
    return _e462;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_41: vec3<f32>;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: vec4<f32>;
    var param_378: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    snowCover = 0f;
    let _e336 = gl_FragCoord_1;
    let _e339 = unnamed.pixelToNdc;
    let _e343 = unnamed.pixelToNdc;
    let _e345 = ((_e336.xy * _e339.xy) + _e343.zw);
    let _e348 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e345.x, _e345.y, 1f, _e348);
    let _e353 = unnamed.drawMaterial;
    surfaceMode = _e353;
    let _e355 = unnamed.drawFactors;
    metalRoughOcclusion = _e355;
    let _e357 = unnamed.drawRegion;
    mapRegion = _e357;
    let _e358 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_375), (&param_376), (&param_377), (&param_378));
    let _e359 = param_375;
    albedo[0u] = _e359.x;
    albedo[1u] = _e359.y;
    albedo[2u] = _e359.z;
    let _e366 = param_376;
    facing_3 = _e366;
    let _e367 = param_377;
    bakedMaterial = _e367;
    let _e368 = param_378;
    local_41 = _e368;
    if (_e358 < 0.49f) {
        discard;
    }
    let _e370 = albedo;
    let _e372 = instanceTint_1;
    let _e373 = (_e370.xyz * _e372);
    albedo = vec4<f32>(_e373.x, _e373.y, _e373.z, 1f);
    let _e378 = turn0_1;
    let _e379 = _e378.xyz;
    let _e380 = turn1_1;
    let _e381 = _e380.xyz;
    let _e382 = turn2_1;
    let _e383 = _e382.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e379.x, _e379.y, _e379.z), vec3<f32>(_e381.x, _e381.y, _e381.z), vec3<f32>(_e383.x, _e383.y, _e383.z));
    let _e398 = turn0_1[3u];
    let _e400 = turn1_1[3u];
    let _e402 = turn2_1[3u];
    let _e404 = turn;
    let _e406 = unnamed.impostorCenter;
    let _e408 = local_41;
    let _e412 = swayed_1;
    world = ((vec3<f32>(_e398, _e400, _e402) + (_e404 * (_e406.xyz + _e408))) + _e412);
    let _e415 = turn[0];
    let _e417 = turn[0];
    let _e420 = turn[1];
    let _e422 = turn[1];
    let _e425 = turn[2];
    let _e427 = turn[2];
    lengths = vec3<f32>(dot(_e415, _e417), dot(_e420, _e422), dot(_e425, _e427));
    let _e430 = turn;
    let _e431 = facing_3;
    let _e432 = lengths;
    param_379 = (_e430 * (_e431 / max(_e432, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_380 = vec3<f32>(0f, 1f, 0f);
    let _e436 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_379), (&param_380));
    surfaceNormal = _e436;
    let _e437 = physicalColor_u0028_();
    pixel = _e437;
    let _e438 = debugView_u0028_();
    if (_e438 == 0i) {
        let _e440 = softEdge_u0028_();
        let _e442 = pixel[3u];
        pixel[3u] = (_e442 * _e440);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_15: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_3: f32;
    var size_6: vec2<f32>;
    var origin_2: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area: f32;
    var local_42: vec3<f32>;
    var clearance: f32;
    var start_2: vec4<f32>;
    var k_3: i32;
    var t_4: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_9: vec2<f32>;
    var center_2: vec2<f32>;
    var d_23: f32;
    var offset_14: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_15: vec3<f32>;
    var gap_4: f32;
    var phi_1676_: bool;
    var phi_1722_: bool;
    var phi_1854_: bool;
    var phi_1861_: bool;

    let _e359 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e359;
    let _e360 = reach_3;
    let _e362 = (NO_CONTACT_SHADOWS || (_e360 <= 0f));
    phi_1676_ = _e362;
    if !(_e362) {
        let _e364 = (*n_18);
        let _e365 = (*l_7);
        phi_1676_ = (dot(_e364, _e365) <= 0f);
    }
    let _e369 = phi_1676_;
    if _e369 {
        return 1f;
    }
    let _e370 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e370));
    let _e374 = unnamed_1.cameraViewProjection;
    let _e375 = (*p_15);
    origin_2 = (_e374 * vec4<f32>(_e375.x, _e375.y, _e375.z, 1f));
    let _e382 = unnamed_1.cameraViewProjection;
    let _e383 = (*l_7);
    let _e384 = reach_3;
    let _e385 = (_e383 * _e384);
    delta_1 = (_e382 * vec4<f32>(_e385.x, _e385.y, _e385.z, 0f));
    let _e391 = origin_2;
    let _e392 = delta_1;
    end = (_e391 + _e392);
    let _e395 = origin_2[3u];
    let _e396 = (_e395 <= 0f);
    phi_1722_ = _e396;
    if !(_e396) {
        let _e399 = end[3u];
        phi_1722_ = (_e399 <= 0f);
    }
    let _e402 = phi_1722_;
    if _e402 {
        return 1f;
    }
    let _e403 = origin_2;
    let _e406 = origin_2[3u];
    screen = (_e403.xy / vec2(_e406));
    let _e409 = end;
    let _e412 = end[3u];
    let _e415 = screen;
    let _e417 = size_6;
    pixels = length((((_e409.xy / vec2(_e412)) - _e415) * (_e417 * 0.5f)));
    let _e421 = pixels;
    if (_e421 <= 1f) {
        return 1f;
    }
    let _e423 = pixels;
    weight_2 = smoothstep(1f, 4f, _e423);
    let _e425 = (*dpdx_5);
    let _e426 = (*dpdy_5);
    plane_12 = cross(_e425, _e426);
    let _e428 = plane_12;
    let _e429 = plane_12;
    area = dot(_e428, _e429);
    let _e431 = area;
    if (_e431 > 0.00000000000000000001f) {
        let _e433 = plane_12;
        let _e434 = area;
        local_42 = (_e433 * inverseSqrt(_e434));
    } else {
        let _e437 = (*n_18);
        local_42 = _e437;
    }
    let _e438 = local_42;
    plane_12 = _e438;
    let _e439 = plane_12;
    let _e440 = (*l_7);
    if (dot(_e439, _e440) < 0f) {
        let _e443 = plane_12;
        plane_12 = -(_e443);
    }
    let _e445 = reach_3;
    let _e447 = (*dpdx_5);
    let _e449 = (*dpdy_5);
    clearance = max((0.01f * _e445), (0.1f * min(length(_e447), length(_e449))));
    let _e454 = origin_2;
    let _e456 = unnamed_1.cameraViewProjection;
    let _e457 = plane_12;
    let _e458 = reach_3;
    let _e460 = (_e457 * (0.02f * _e458));
    start_2 = (_e454 + (_e456 * vec4<f32>(_e460.x, _e460.y, _e460.z, 0f)));
    k_3 = 1i;
    loop {
        let _e467 = k_3;
        if (_e467 <= 8i) {
            let _e469 = k_3;
            t_4 = (f32(_e469) / 8f);
            let _e472 = start_2;
            let _e473 = delta_1;
            let _e474 = t_4;
            clip_4 = (_e472 + (_e473 * _e474));
            let _e478 = clip_4[3u];
            if (_e478 <= 0f) {
                break;
            }
            let _e480 = clip_4;
            let _e483 = clip_4[3u];
            ndc_6 = (_e480.xyz / vec3(_e483));
            let _e486 = ndc_6;
            let _e490 = any((abs(_e486.xy) > vec2<f32>(1f, 1f)));
            phi_1854_ = _e490;
            if !(_e490) {
                let _e493 = ndc_6[2u];
                phi_1854_ = (_e493 < 0f);
            }
            let _e496 = phi_1854_;
            phi_1861_ = _e496;
            if !(_e496) {
                let _e499 = ndc_6[2u];
                phi_1861_ = (_e499 > 1f);
            }
            let _e502 = phi_1861_;
            if _e502 {
                break;
            }
            let _e503 = ndc_6;
            let _e508 = size_6;
            let _e510 = size_6;
            let _e517 = size_6;
            uv_9 = ((floor(clamp((((_e503.xy * 0.5f) + vec2(0.5f)) * _e508), vec2<f32>(0f, 0f), (_e510 - vec2(1f)))) + vec2(0.5f)) / _e517);
            let _e519 = uv_9;
            center_2 = ((_e519 * 2f) - vec2(1f));
            let _e524 = uv_9[1u];
            uv_9[1u] = (1f - _e524);
            let _e527 = uv_9;
            let _e528 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e527, 0f);
            d_23 = _e528.x;
            let _e530 = d_23;
            let _e532 = ndc_6[2u];
            if (_e530 >= _e532) {
                continue;
            }
            let _e534 = uv_9;
            let _e535 = size_6;
            let _e537 = gl_FragCoord_1;
            offset_14 = ((_e534 * _e535) - _e537.xy);
            let _e541 = gl_FragCoord_1[2u];
            let _e542 = (*depthSlope_2);
            let _e543 = offset_14;
            expected = (_e541 + dot(_e542, _e543));
            let _e546 = d_23;
            let _e547 = expected;
            let _e551 = offset_14[0u];
            let _e555 = offset_14[1u];
            if (abs((_e546 - _e547)) <= (0.0000004f * ((1f + abs(_e551)) + abs(_e555)))) {
                continue;
            }
            let _e561 = unnamed_1.cameraInverse;
            let _e562 = center_2;
            let _e563 = d_23;
            hit_2 = (_e561 * vec4<f32>(_e562.x, _e562.y, _e563, 1f));
            let _e569 = hit_2[3u];
            let _e570 = hit_2;
            let _e573 = (_e570.xyz / vec3(_e569));
            hit_2[0u] = _e573.x;
            hit_2[1u] = _e573.y;
            hit_2[2u] = _e573.z;
            let _e580 = hit_2;
            let _e582 = (*p_15);
            let _e584 = plane_12;
            let _e586 = clearance;
            if (dot((_e580.xyz - _e582), _e584) <= _e586) {
                continue;
            }
            let _e588 = (*p_15);
            let _e589 = plane_12;
            let _e591 = (*l_7);
            let _e592 = t_4;
            let _e595 = reach_3;
            q_15 = (_e588 + (((_e589 * 0.02f) + (_e591 * _e592)) * _e595));
            let _e599 = unnamed.camera;
            let _e601 = q_15;
            let _e604 = unnamed.camera;
            let _e606 = hit_2;
            gap_4 = (distance(_e599.xyz, _e601) - distance(_e604.xyz, _e606.xyz));
            let _e610 = gap_4;
            let _e611 = reach_3;
            let _e614 = gap_4;
            let _e615 = reach_3;
            if ((_e610 > (0.01f * _e611)) && (_e614 < _e615)) {
                let _e618 = k_3;
                let _e622 = weight_2;
                return mix(1f, (f32((_e618 - 1i)) / 8f), _e622);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e624 = k_3;
            k_3 = (_e624 + 1i);
        }
    }
    return 1f;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) cardWorld: vec3<f32>, @location(0) @interpolate(flat) instanceTint: vec3<f32>, @location(3) @interpolate(flat) turn0_: vec4<f32>, @location(4) @interpolate(flat) turn1_: vec4<f32>, @location(5) @interpolate(flat) turn2_: vec4<f32>, @location(2) swayed: vec3<f32>, @location(6) cardPoint: vec3<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @location(0) vec4<f32> {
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
    let _e31 = pixel;
    return _e31;
}
