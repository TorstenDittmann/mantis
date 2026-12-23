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

    let _e336 = screenPosition[3u];
    reach = _e336;
    let _e337 = reach;
    if (_e337 <= 0f) {
        return 1f;
    }
    let _e339 = screenPosition;
    let _e342 = screenPosition[2u];
    ndc = (_e339.xy / vec2(_e342));
    let _e345 = ndc;
    uv = ((_e345 * 0.5f) + vec2(0.5f));
    let _e350 = uv[1u];
    uv[1u] = (1f - _e350);
    let _e353 = uv;
    let _e354 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e353, 0f);
    d = _e354.x;
    let _e356 = d;
    if (_e356 >= 0.9999998f) {
        return 1f;
    }
    let _e359 = unnamed_1.cameraInverse;
    let _e360 = ndc;
    let _e361 = d;
    hit = (_e359 * vec4<f32>(_e360.x, _e360.y, _e361, 1f));
    let _e367 = hit[3u];
    let _e368 = hit;
    let _e371 = (_e368.xyz / vec3(_e367));
    hit[0u] = _e371.x;
    hit[1u] = _e371.y;
    hit[2u] = _e371.z;
    let _e378 = hit;
    let _e380 = world;
    behind = (_e378.xyz - _e380);
    let _e382 = behind;
    let _e383 = world;
    let _e385 = unnamed.camera;
    if (dot(_e382, (_e383 - _e385.xyz)) > 0f) {
        let _e390 = behind;
        local = length(_e390);
    } else {
        local = 0f;
    }
    let _e392 = local;
    gap = _e392;
    let _e393 = reach;
    let _e394 = gap;
    return smoothstep(0f, _e393, _e394);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e328 = surfaceMode[3u];
    return i32(_e328);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e328 = (*c);
    (*c) = clamp(_e328, vec3(0f), vec3(1f));
    let _e332 = (*c);
    let _e337 = (*c);
    let _e339 = (*c);
    return select(((pow(_e332, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e337 * 12.92f), (_e339 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e328 = (*c_1);
    let _e334 = (*c_1);
    let _e337 = (*c_1);
    return select(pow(((_e328 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e334 / vec3(12.92f)), (_e337 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e330 = unnamed_1.hazeColors[1i];
    let _e332 = (*light);
    let _e335 = (*light);
    return (_e330.xyz * ((0.42f * pow(_e332, 38f)) + (0.29f * pow(_e335, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e331 = unnamed.sun;
    let _e334 = unnamed.sun;
    if (dot(_e331.xyz, _e334.xyz) > 0.00000000000000000001f) {
        let _e338 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e338, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e342 = local_1;
    away = _e342;
    let _e344 = unnamed.fog;
    let _e348 = unnamed_1.hazeColors[0i];
    let _e350 = away;
    return mix(_e344.xyz, _e348.xyz, vec3(_e350));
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

    let _e338 = unnamed.fog[3u];
    if (_e338 <= 0f) {
        let _e340 = (*c_2);
        return _e340;
    }
    let _e341 = world;
    let _e343 = unnamed.camera;
    path = (_e341 - _e343.xyz);
    let _e346 = path;
    dist = length(_e346);
    let _e348 = path;
    let _e349 = dist;
    let _e354 = unnamed.sun;
    light_2 = max(0f, dot((_e348 / vec3(max(_e349, 0.001f))), _e354.xyz));
    let _e360 = unnamed.fog[3u];
    let _e362 = dist;
    let _e367 = world[1u];
    air = (1f - exp(((-(_e360) * max(0f, (_e362 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e367 * 0.05f)), 0f, 1f))))));
    let _e376 = light_2;
    param = _e376;
    let _e377 = hazeColor_u0028_f1_u003b((&param));
    let _e378 = light_2;
    param_1 = _e378;
    let _e379 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e377 + _e379);
    let _e381 = (*c_2);
    let _e382 = airColor;
    param_2 = _e382;
    let _e383 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e384 = air;
    return mix(_e381, _e383, vec3(_e384));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e331 = unnamed_1.bakedLight[0i];
    let _e334 = (*x);
    let _e335 = (*y);
    let _e338 = textureLoad(environmentMapTexture, (vec2<i32>(_e331.xy) + vec2<i32>(_e334, _e335)), 0i);
    return _e338;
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
    var phi_3676_: bool;
    var phi_3683_: bool;

    let _e350 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e350.xyz);
    phi_3676_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e357 = unnamed_1.bakedLight[0i][2u];
        phi_3676_ = (_e357 < 0.5f);
    }
    let _e360 = phi_3676_;
    phi_3683_ = _e360;
    if !(_e360) {
        let _e363 = count[0u];
        phi_3683_ = (_e363 < 1i);
    }
    let _e366 = phi_3683_;
    if _e366 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e367 = world;
    let _e370 = unnamed_1.bakedLight[1i];
    let _e375 = unnamed_1.bakedLight[2i];
    cell = ((_e367 - _e370.xyz) / _e375.xyz);
    let _e378 = count;
    last = vec3<f32>((_e378 - vec3(1i)));
    let _e382 = cell;
    let _e384 = cell;
    let _e385 = last;
    beyond = max(-(_e382), (_e384 - _e385));
    let _e389 = beyond[0u];
    let _e391 = beyond[1u];
    let _e393 = beyond[2u];
    if (max(_e389, max(_e391, _e393)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e397 = cell;
    let _e401 = last;
    at = vec3<i32>(clamp(floor((_e397 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e401));
    let _e407 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e407) / 8i);
    let _e411 = at[2u];
    let _e413 = count[1u];
    let _e416 = at[1u];
    let _e419 = count[0u];
    let _e422 = at[0u];
    index = ((((_e411 * _e413) + _e416) * _e419) + _e422);
    let _e424 = index;
    let _e425 = columns;
    x_1 = ((_e424 - (i32(floor((f32(_e424) / f32(_e425)))) * _e425)) * 8i);
    let _e437 = unnamed_1.bakedLight[1i][3u];
    let _e439 = index;
    let _e440 = columns;
    y_1 = (i32(_e437) + ((_e439 / _e440) * 9i));
    let _e444 = x_1;
    param_3 = (_e444 + 3i);
    let _e446 = y_1;
    param_4 = _e446;
    let _e447 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e447.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e450 = (*n);
    across = vec4<f32>(1f, _e450.x, _e450.y, _e450.z);
    let _e455 = x_1;
    param_5 = _e455;
    let _e456 = y_1;
    param_6 = _e456;
    let _e457 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e458 = across;
    let _e460 = x_1;
    param_7 = (_e460 + 1i);
    let _e462 = y_1;
    param_8 = _e462;
    let _e463 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e464 = across;
    let _e466 = x_1;
    param_9 = (_e466 + 2i);
    let _e468 = y_1;
    param_10 = _e468;
    let _e469 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e470 = across;
    light_3 = vec3<f32>(dot(_e457, _e458), dot(_e463, _e464), dot(_e469, _e470));
    let _e473 = light_3;
    let _e477 = unnamed_1.skyLight[1i];
    let _e482 = unnamed.sun[3u];
    param_11 = ((max(_e473, vec3<f32>(0f, 0f, 0f)) * _e477.xyz) * _e482);
    let _e484 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e484;
}

fn debugDraw_u0028_() -> i32 {
    let _e328 = surfaceMode[2u];
    return i32(_e328);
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
    let _e342 = (*view);
    if (_e342 == 1i) {
        let _e344 = (*base);
        param_12 = _e344;
        let _e345 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e345;
    } else {
        let _e346 = (*view);
        if (_e346 == 2i) {
            let _e348 = (*n_1);
            c_3 = clamp(((_e348 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e355 = (*view);
            if (_e355 == 3i) {
                let _e357 = (*roughness);
                c_3 = vec3(_e357);
            } else {
                let _e359 = (*view);
                if (_e359 == 4i) {
                    let _e361 = world;
                    let _e363 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e361, _e363.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e372 = (*view);
                    if (_e372 == 5i) {
                        let _e374 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e374 + 1i)) * 10368889u) & 16777215u);
                        let _e379 = id;
                        let _e383 = id;
                        let _e388 = id;
                        c_3 = (vec3<f32>(f32((_e379 >> u32(16i))), f32(((_e383 >> u32(8i)) & 255u)), f32((_e388 & 255u))) / vec3(255f));
                    } else {
                        let _e394 = (*view);
                        if (_e394 == 6i) {
                            let _e396 = (*direct);
                            param_13 = _e396;
                            let _e397 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e397;
                        } else {
                            let _e398 = (*view);
                            if (_e398 == 7i) {
                                let _e400 = (*indirect);
                                param_14 = _e400;
                                let _e401 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e401;
                            } else {
                                let _e402 = (*view);
                                if (_e402 == 8i) {
                                    let _e404 = (*reflection);
                                    param_15 = _e404;
                                    let _e405 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e405;
                                } else {
                                    let _e406 = (*view);
                                    if (_e406 == 9i) {
                                        let _e408 = (*shadow);
                                        c_3 = vec3(_e408);
                                    } else {
                                        let _e410 = (*view);
                                        if (_e410 == 12i) {
                                            let _e412 = (*n_1);
                                            param_16 = _e412;
                                            let _e413 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e413;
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
    let _e414 = c_3;
    return vec4<f32>(_e414.x, _e414.y, _e414.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e333 = unnamed_1.rainMap[2i][1u];
    side = i32(_e333);
    let _e335 = side;
    let _e337 = (*at_1);
    (*at_1) = (_e337 & vec2((_e335 - 1i)));
    let _e340 = (*layer);
    let _e341 = side;
    let _e347 = (*at_1)[0u];
    let _e352 = (*at_1)[1u];
    let _e354 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e340 * (_e341 >> u32(2i)))) + (_e347 >> u32(2i))), _e352), 0i);
    let _e356 = (*at_1)[0u];
    let _e357 = (_e356 & 3i);
    return select(select(select(_e354[0i], _e354[1i], (1i == _e357)), _e354[2i], (2i == _e357)), _e354[3i], (3i == _e357));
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
    var phi_2671_: bool;

    let _e348 = (*layer_1);
    if (_e348 == 0i) {
        let _e353 = unnamed_1.rainMap[2i][2u];
        local_2 = _e353;
    } else {
        let _e357 = unnamed_1.rainMap[2i][3u];
        local_2 = _e357;
    }
    let _e358 = local_2;
    if (_e358 < 0.5f) {
        return 0f;
    }
    let _e360 = (*layer_1);
    let _e363 = unnamed_1.rainMap[_e360];
    window = _e363;
    let _e364 = (*p);
    let _e366 = window;
    let _e369 = (*p)[1u];
    let _e375 = unnamed_1.rainMap[2i][0u];
    let _e378 = (*n_2);
    at_2 = ((((_e364.xz + (_e366.zw * _e369)) / vec2(_e375)) + (_e378.xz * 1.5f)) - vec2(0.5f));
    let _e385 = (*p)[1u];
    let _e389 = unnamed_1.rainMap[2i][0u];
    let _e392 = (*n_2)[1u];
    height = (_e385 + ((1.5f * _e389) * _e392));
    let _e395 = at_2;
    first = floor(_e395);
    let _e397 = first;
    let _e398 = window;
    inside = (_e397 - _e398.xy);
    let _e401 = inside;
    let _e403 = any((_e401 < vec2<f32>(0f, 0f)));
    phi_2671_ = _e403;
    if !(_e403) {
        let _e405 = inside;
        let _e409 = unnamed_1.rainMap[2i][1u];
        phi_2671_ = any((_e405 >= vec2((_e409 - 1f))));
    }
    let _e415 = phi_2671_;
    if _e415 {
        return 0f;
    }
    let _e416 = first;
    texel = vec2<i32>(_e416);
    let _e418 = at_2;
    let _e419 = first;
    f = (_e418 - _e419);
    let _e421 = texel;
    param_17 = _e421;
    let _e422 = (*layer_1);
    param_18 = _e422;
    let _e423 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e424 = texel;
    param_19 = (_e424 + vec2<i32>(1i, 0i));
    let _e426 = (*layer_1);
    param_20 = _e426;
    let _e427 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e428 = texel;
    param_21 = (_e428 + vec2<i32>(0i, 1i));
    let _e430 = (*layer_1);
    param_22 = _e430;
    let _e431 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e432 = texel;
    param_23 = (_e432 + vec2<i32>(1i, 1i));
    let _e434 = (*layer_1);
    param_24 = _e434;
    let _e435 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e423, _e427, _e431, _e435);
    let _e437 = above;
    let _e438 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e437 > vec4(_e438)));
    let _e443 = covered[0u];
    let _e445 = covered[1u];
    let _e447 = f[0u];
    let _e450 = covered[2u];
    let _e452 = covered[3u];
    let _e454 = f[0u];
    let _e457 = f[1u];
    return mix(mix(_e443, _e445, _e447), mix(_e450, _e452, _e454), _e457);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e331 = (*v);
    let _e332 = (*v);
    length2_ = dot(_e331, _e332);
    let _e334 = length2_;
    if (_e334 > 0.00000000000000000001f) {
        let _e336 = (*v);
        let _e337 = length2_;
        local_3 = (_e336 * inverseSqrt(_e337));
    } else {
        let _e340 = (*fallback);
        local_3 = _e340;
    }
    let _e341 = local_3;
    return _e341;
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

    let _e341 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e341);
    let _e345 = unnamed_1.weatherData[2i];
    let _e350 = unnamed_1.weatherData[3i][3u];
    slant = (_e345.xy / vec2(max(_e350, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e354 = i;
        if (_e354 < 8i) {
            let _e356 = i;
            let _e357 = count_1;
            if (_e356 >= _e357) {
                break;
            }
            let _e359 = i;
            let _e364 = unnamed_1.weatherData[(4i + (2i * _e359))];
            lo = _e364.xyz;
            let _e366 = i;
            let _e371 = unnamed_1.weatherData[(5i + (2i * _e366))];
            hi = _e371.xyz;
            let _e374 = lo[1u];
            let _e376 = (*p_1)[1u];
            h = (_e374 - _e376);
            let _e378 = h;
            if (_e378 < 0f) {
                continue;
            }
            let _e380 = (*p_1);
            let _e382 = slant;
            let _e383 = h;
            q = (_e380.xz - (_e382 * _e383));
            let _e387 = q[0u];
            let _e389 = lo[0u];
            let _e392 = hi[0u];
            let _e394 = q[0u];
            let _e398 = q[1u];
            let _e400 = lo[2u];
            let _e403 = hi[2u];
            let _e405 = q[1u];
            inside_1 = min(min((_e387 - _e389), (_e392 - _e394)), min((_e398 - _e400), (_e403 - _e405)));
            let _e409 = h;
            edge = (0.08f + (0.03f * _e409));
            let _e412 = cover;
            let _e413 = edge;
            let _e415 = edge;
            let _e416 = inside_1;
            cover = max(_e412, smoothstep(-(_e413), _e415, _e416));
            continue;
        } else {
            break;
        }
        continuing {
            let _e419 = i;
            i = (_e419 + 1i);
        }
    }
    let _e421 = cover;
    return _e421;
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

    let _e343 = unnamed_1.weatherData[1i][2u];
    flash = _e343;
    let _e344 = flash;
    if (NO_WEATHER || (_e344 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e347 = world;
    param_25 = _e347;
    let _e348 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e349 = surfaceNormal;
    param_26 = _e349;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e350 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e351 = world;
    param_28 = _e351;
    param_29 = _e350;
    param_30 = 0i;
    let _e352 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e348, _e352);
    let _e354 = cover_1;
    open = (1f - (0.75f * _e354));
    let _e357 = flash;
    let _e358 = open;
    let _e362 = unnamed_1.weatherData[3i];
    let _e365 = (*base_1);
    let _e367 = (*metallic);
    let _e370 = (*ao);
    let _e373 = (*n_3)[1u];
    return (((((_e362.xyz * (_e357 * _e358)) * _e365) * (1f - _e367)) * _e370) * (0.35f + (0.65f * max(_e373, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e329 = (*uv_1);
    let _e330 = (*pitch);
    let _e335 = (*pitch);
    return ((vec2(1f) + (_e329 * (_e330 - 2f))) / vec2(_e335));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3205_: bool;

    let _e329 = (*ray);
    a = abs(_e329);
    let _e332 = a[0u];
    let _e334 = a[1u];
    let _e335 = (_e332 >= _e334);
    phi_3205_ = _e335;
    if _e335 {
        let _e337 = a[0u];
        let _e339 = a[2u];
        phi_3205_ = (_e337 >= _e339);
    }
    let _e342 = phi_3205_;
    if _e342 {
        let _e344 = (*ray)[0u];
        return select(1i, 0i, (_e344 >= 0f));
    }
    let _e348 = a[1u];
    let _e350 = a[2u];
    if (_e348 >= _e350) {
        let _e353 = (*ray)[1u];
        return select(3i, 2i, (_e353 >= 0f));
    }
    let _e357 = (*ray)[2u];
    return select(5i, 4i, (_e357 >= 0f));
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

    let _e337 = (*d_1);
    param_31 = _e337;
    let _e338 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e338;
    let _e339 = face;
    if (_e339 < 2i) {
        let _e341 = face;
        if (_e341 == 0i) {
            let _e344 = (*d_1)[2u];
            local_4 = -(_e344);
        } else {
            let _e347 = (*d_1)[2u];
            local_4 = _e347;
        }
        let _e348 = local_4;
        let _e350 = (*d_1)[1u];
        let _e354 = (*d_1)[0u];
        st = (vec2<f32>(_e348, -(_e350)) / vec2(abs(_e354)));
    } else {
        let _e358 = face;
        if (_e358 < 4i) {
            let _e361 = (*d_1)[0u];
            let _e362 = face;
            if (_e362 == 2i) {
                let _e365 = (*d_1)[2u];
                local_5 = _e365;
            } else {
                let _e367 = (*d_1)[2u];
                local_5 = -(_e367);
            }
            let _e369 = local_5;
            let _e372 = (*d_1)[1u];
            st = (vec2<f32>(_e361, _e369) / vec2(abs(_e372)));
        } else {
            let _e376 = face;
            if (_e376 == 4i) {
                let _e379 = (*d_1)[0u];
                local_6 = _e379;
            } else {
                let _e381 = (*d_1)[0u];
                local_6 = -(_e381);
            }
            let _e383 = local_6;
            let _e385 = (*d_1)[1u];
            let _e389 = (*d_1)[2u];
            st = (vec2<f32>(_e383, -(_e385)) / vec2(abs(_e389)));
        }
    }
    let _e393 = face;
    let _e396 = st;
    param_32 = ((_e396 * 0.5f) + vec2(0.5f));
    let _e400 = (*pitch_1);
    param_33 = _e400;
    let _e401 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e393), 0f) + _e401);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e336 = unnamed_1.localLights[0i][2u];
    c_4 = _e336;
    let _e340 = unnamed_1.localLights[0i][3u];
    s = _e340;
    let _e341 = c_4;
    let _e343 = (*direction)[0u];
    let _e345 = s;
    let _e347 = (*direction)[2u];
    let _e351 = (*direction)[1u];
    let _e352 = s;
    let _e354 = (*direction)[0u];
    let _e356 = c_4;
    let _e358 = (*direction)[2u];
    param_34 = vec3<f32>(((_e341 * _e343) - (_e345 * _e347)), _e351, ((_e352 * _e354) + (_e356 * _e358)));
    let _e362 = (*pitch_2);
    param_35 = _e362;
    let _e363 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e363;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e330 = (*face_1);
    let _e331 = (*layer_2);
    let _e336 = (*grid);
    let _e338 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e330 + vec2<f32>(0f, (6f + (8f * _e331)))) / _e336), 0f);
    return _e338.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e334 = (*roughness_1);
    row = (_e334 * 5f);
    let _e336 = (*face_2);
    let _e337 = row;
    let _e339 = (*layer_3);
    lo_1 = (_e336 + vec2<f32>(0f, (floor(_e337) + (8f * _e339))));
    let _e344 = (*face_2);
    let _e345 = row;
    let _e347 = (*layer_3);
    hi_1 = (_e344 + vec2<f32>(0f, (ceil(_e345) + (8f * _e347))));
    let _e352 = lo_1;
    let _e353 = (*grid_1);
    let _e355 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e352 / _e353), 0f);
    let _e357 = hi_1;
    let _e358 = (*grid_1);
    let _e360 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e357 / _e358), 0f);
    let _e362 = row;
    return mix(_e355.xyz, _e360.xyz, vec3(fract(_e362)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e337 = (*i_1);
    let _e342 = unnamed_1.reflectionData[(4i + (2i * _e337))];
    center = _e342.xyz;
    let _e344 = (*i_1);
    let _e349 = unnamed_1.reflectionData[(5i + (2i * _e344))];
    extents = _e349.xyz;
    let _e351 = center;
    let _e352 = extents;
    let _e354 = (*p_2);
    low = ((_e351 - _e352) - _e354);
    let _e356 = center;
    let _e357 = extents;
    let _e359 = (*p_2);
    high = ((_e356 + _e357) - _e359);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e361 = axis;
        if (_e361 < 3i) {
            let _e363 = axis;
            let _e365 = (*r)[_e363];
            if (abs(_e365) >= 0.000001f) {
                let _e368 = t;
                let _e369 = axis;
                let _e371 = low[_e369];
                let _e372 = axis;
                let _e374 = (*r)[_e372];
                let _e376 = axis;
                let _e378 = high[_e376];
                let _e379 = axis;
                let _e381 = (*r)[_e379];
                t = min(_e368, max((_e371 / _e374), (_e378 / _e381)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e385 = axis;
            axis = (_e385 + 1i);
        }
    }
    let _e387 = t;
    if (_e387 < 100000000000000000000000000000f) {
        let _e389 = (*p_2);
        let _e390 = (*r);
        let _e391 = t;
        let _e395 = center;
        local_7 = ((_e389 + (_e390 * max(_e391, 0f))) - _e395);
    } else {
        let _e397 = (*r);
        local_7 = _e397;
    }
    let _e398 = local_7;
    return _e398;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e334 = (*i_2);
    let _e339 = unnamed_1.reflectionData[(4i + (2i * _e334))];
    shape = _e339;
    let _e340 = (*i_2);
    let _e345 = unnamed_1.reflectionData[(5i + (2i * _e340))];
    size = _e345;
    let _e346 = size;
    let _e348 = (*p_3);
    let _e349 = shape;
    inside_2 = (_e346.xyz - abs((_e348 - _e349.xyz)));
    let _e355 = inside_2[0u];
    let _e357 = inside_2[1u];
    let _e359 = inside_2[2u];
    margin = min(_e355, min(_e357, _e359));
    let _e362 = margin;
    if (_e362 <= 0f) {
        return 0f;
    }
    let _e365 = shape[3u];
    if (_e365 > 0f) {
        let _e367 = margin;
        let _e369 = shape[3u];
        local_8 = min((_e367 / _e369), 1f);
    } else {
        local_8 = 1f;
    }
    let _e372 = local_8;
    return _e372;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e330 = (*d_2);
    a_1 = abs(_e330);
    let _e332 = (*d_2);
    let _e335 = a_1[0u];
    let _e337 = a_1[1u];
    let _e340 = a_1[2u];
    p_4 = (_e332.xy / vec2(((_e335 + _e337) + _e340)));
    let _e345 = (*d_2)[2u];
    if (_e345 < 0f) {
        let _e347 = p_4;
        let _e353 = p_4[0u];
        let _e357 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e347.yx)) * vec2<f32>(select(-1f, 1f, (_e353 >= 0f)), select(-1f, 1f, (_e357 >= 0f))));
    }
    let _e362 = p_4;
    return ((_e362 * 0.5f) + vec2(0.5f));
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

    let _e375 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e375.xyz);
    let _e379 = count_2[0u];
    if (_e379 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e383 = unnamed_1.bakedLight[2i];
    spacing = _e383.xyz;
    let _e385 = count_2;
    last_1 = vec3<f32>((_e385 - vec3(1i)));
    let _e389 = world;
    let _e392 = unnamed_1.bakedLight[1i];
    let _e395 = spacing;
    cell_1 = ((_e389 - _e392.xyz) / _e395);
    let _e397 = cell_1;
    let _e399 = cell_1;
    let _e400 = last_1;
    beyond_1 = max(max(-(_e397), (_e399 - _e400)), vec3<f32>(0f, 0f, 0f));
    let _e405 = beyond_1[0u];
    let _e407 = beyond_1[1u];
    let _e409 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e405, max(_e407, _e409)))), 1f);
    let _e415 = inside_3;
    if (_e415 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e418 = spacing[0u];
    let _e420 = spacing[1u];
    let _e422 = spacing[2u];
    nearest = min(_e418, min(_e420, _e422));
    let _e425 = world;
    let _e426 = (*n_4);
    let _e428 = (*v_1);
    let _e432 = nearest;
    from_ = (_e425 + ((((_e426 * 0.6f) + (_e428 * 0.4f)) * 0.25f) * _e432));
    let _e435 = cell_1;
    let _e437 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e435), vec3<f32>(0f, 0f, 0f), _e437));
    let _e440 = cell_1;
    let _e441 = low_1;
    part = clamp((_e440 - vec3<f32>(_e441)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e448 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e448) / 8i);
    let _e451 = (*n_4);
    across_1 = vec4<f32>(1f, _e451.x, _e451.y, _e451.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e456 = i_3;
        if (_e456 < 8i) {
            let _e458 = i_3;
            let _e460 = i_3;
            let _e464 = i_3;
            corner = vec3<i32>((_e458 & 1i), ((_e460 >> u32(1i)) & 1i), (_e464 >> u32(2i)));
            let _e468 = part;
            let _e471 = part;
            let _e472 = corner;
            share = mix((vec3(1f) - _e468), _e471, vec3<f32>(_e472));
            let _e476 = share[0u];
            let _e478 = share[1u];
            let _e481 = share[2u];
            weight = ((_e476 * _e478) * _e481);
            let _e483 = weight;
            if (_e483 < 0.0001f) {
                continue;
            }
            let _e485 = low_1;
            let _e486 = corner;
            let _e488 = count_2;
            at_3 = min((_e485 + _e486), (_e488 - vec3(1i)));
            let _e493 = at_3[2u];
            let _e495 = count_2[1u];
            let _e498 = at_3[1u];
            let _e501 = count_2[0u];
            let _e504 = at_3[0u];
            index_1 = ((((_e493 * _e495) + _e498) * _e501) + _e504);
            let _e506 = index_1;
            let _e507 = columns_1;
            x_2 = ((_e506 - (i32(floor((f32(_e506) / f32(_e507)))) * _e507)) * 8i);
            let _e519 = unnamed_1.bakedLight[1i][3u];
            let _e521 = index_1;
            let _e522 = columns_1;
            y_2 = (i32(_e519) + ((_e521 / _e522) * 9i));
            let _e528 = unnamed_1.bakedLight[1i];
            let _e530 = at_3;
            let _e532 = spacing;
            probe = (_e528.xyz + (vec3<f32>(_e530) * _e532));
            let _e535 = probe;
            let _e536 = world;
            param_36 = (_e535 - _e536);
            let _e538 = (*n_4);
            param_37 = _e538;
            let _e539 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e540 = (*n_4);
            facing = ((0.5f * dot(_e539, _e540)) + 0.5f);
            let _e544 = facing;
            let _e545 = facing;
            let _e548 = weight;
            weight = (_e548 * ((_e544 * _e545) + 0.05f));
            let _e550 = from_;
            let _e551 = probe;
            away_1 = (_e550 - _e551);
            let _e553 = away_1;
            range = length(_e553);
            let _e555 = x_2;
            let _e557 = y_2;
            let _e563 = away_1;
            param_38 = _e563;
            let _e564 = (*n_4);
            param_39 = _e564;
            let _e565 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e565;
            let _e566 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e555), f32((_e557 + 1i))) + vec2(1f)) + (_e566 * 6f));
            let _e571 = unnamed_1.bakedLight[0i];
            let _e573 = tile;
            let _e575 = textureDimensions(environmentMapTexture, 0i);
            let _e579 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e571.xy + _e573) / vec2<f32>(vec2<i32>(_e575))), 0f);
            moments = _e579.xy;
            let _e581 = range;
            let _e583 = moments[0u];
            if (_e581 > _e583) {
                let _e586 = moments[1u];
                let _e588 = moments[0u];
                let _e590 = moments[0u];
                variance = abs((_e586 - (_e588 * _e590)));
                let _e594 = range;
                let _e596 = moments[0u];
                past = (_e594 - _e596);
                let _e598 = variance;
                let _e599 = variance;
                let _e600 = past;
                let _e601 = past;
                seen = (_e598 / max((_e599 + (_e600 * _e601)), 0.00000001f));
                let _e606 = seen;
                let _e607 = seen;
                let _e609 = seen;
                let _e612 = weight;
                weight = (_e612 * max(((_e606 * _e607) * _e609), 0.0001f));
            }
            let _e614 = x_2;
            param_41 = (_e614 + 3i);
            let _e616 = y_2;
            param_42 = _e616;
            let _e617 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e617.x < 0.5f) {
                let _e620 = weight;
                weight = (_e620 * 0.001f);
            }
            let _e622 = weight;
            let _e623 = x_2;
            param_43 = _e623;
            let _e624 = y_2;
            param_44 = _e624;
            let _e625 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e626 = across_1;
            let _e628 = x_2;
            param_45 = (_e628 + 1i);
            let _e630 = y_2;
            param_46 = _e630;
            let _e631 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e632 = across_1;
            let _e634 = x_2;
            param_47 = (_e634 + 2i);
            let _e636 = y_2;
            param_48 = _e636;
            let _e637 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e638 = across_1;
            let _e643 = light_4;
            light_4 = (_e643 + (max(vec3<f32>(dot(_e625, _e626), dot(_e631, _e632), dot(_e637, _e638)), vec3<f32>(0f, 0f, 0f)) * _e622));
            let _e645 = weight;
            let _e646 = total;
            total = (_e646 + _e645);
            continue;
        } else {
            break;
        }
        continuing {
            let _e648 = i_3;
            i_3 = (_e648 + 1i);
        }
    }
    let _e650 = light_4;
    let _e651 = total;
    let _e654 = (_e650 / vec3(max(_e651, 0.000000000001f)));
    let _e655 = inside_3;
    return vec4<f32>(_e654.x, _e654.y, _e654.z, _e655);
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
    let _e343 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e343);
    let _e345 = chart;
    let _e346 = width;
    let _e357 = unnamed_1.bakedLight[2i][3u];
    let _e359 = chart;
    let _e360 = width;
    param_49 = (_e345 - (i32(floor((f32(_e345) / f32(_e346)))) * _e346));
    param_50 = (i32(_e357) + (_e359 / _e360));
    let _e363 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e363;
    let _e366 = unnamed_1.bakedLight[0i];
    let _e368 = place;
    let _e373 = place;
    at_4 = (((_e366.xy + _e368.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e373.zw - vec2(1f))));
    let _e379 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e379));
    let _e382 = at_4;
    let _e383 = size_1;
    let _e385 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e382 / _e383), 0f);
    light_5 = _e385.xyz;
    let _e387 = at_4;
    let _e391 = unnamed_1.bakedLight[0i][3u];
    let _e394 = size_1;
    let _e396 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e387 + vec2<f32>(0f, _e391)) / _e394), 0f);
    from_1 = _e396.xyz;
    let _e398 = from_1;
    let _e399 = surfaceNormal;
    param_51 = _e399;
    let _e400 = (*n_5);
    param_52 = _e400;
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e398, _e401), 0f));
    let _e405 = light_5;
    let _e406 = from_1;
    let _e407 = (*n_5);
    let _e410 = flatLight;
    return (_e405 * clamp(((1f + dot(_e406, _e407)) / _e410), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_6117_: bool;

    phi_6117_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e337 = unnamed_1.bakedLight[0i][2u];
        phi_6117_ = (_e337 < 0.5f);
    }
    let _e340 = phi_6117_;
    if _e340 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e343 = unnamed_1.skyLight[1i];
    let _e344 = _e343.xyz;
    if false {
        let _e349 = (*n_6);
        param_53 = _e349;
        let _e350 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e350.x, _e350.y, _e350.z, 1f);
    } else {
        let _e355 = (*n_6);
        param_54 = _e355;
        let _e356 = (*v_2);
        param_55 = _e356;
        let _e357 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e357;
    }
    let _e358 = local_9;
    return (vec4<f32>(_e344.x, _e344.y, _e344.z, 1f) * _e358);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5610_: bool;

    phi_5610_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e331 = unnamed_1.reflectionData[3i][0u];
        phi_5610_ = (_e331 < 0.5f);
    }
    let _e334 = phi_5610_;
    if _e334 {
        return 1f;
    }
    let _e335 = gl_FragCoord_1;
    let _e338 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e335.xy), 0i);
    return _e338.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e329 = (*ndc_1);
    uv_2 = ((_e329.xy * 0.5f) + vec2(0.5f));
    let _e335 = uv_2[1u];
    uv_2[1u] = (1f - _e335);
    let _e338 = uv_2;
    return _e338;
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
    var phi_4985_: bool;
    var phi_4992_: bool;
    var phi_5000_: bool;
    var phi_5007_: bool;
    var phi_5166_: bool;
    var phi_5187_: bool;

    let _e386 = unnamed_1.reflectionData[0i];
    settings = _e386;
    let _e389 = unnamed_1.reflectionData[1i];
    history = _e389;
    phi_4985_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e394 = unnamed_1.reflectionData[3i][1u];
        phi_4985_ = (_e394 < 0.5f);
    }
    let _e397 = phi_4985_;
    phi_4992_ = _e397;
    if !(_e397) {
        let _e400 = history[2u];
        phi_4992_ = (_e400 < 0.5f);
    }
    let _e403 = phi_4992_;
    phi_5000_ = _e403;
    if !(_e403) {
        let _e405 = (*roughness_2);
        let _e407 = history[0u];
        phi_5000_ = (_e405 >= _e407);
    }
    let _e410 = phi_5000_;
    phi_5007_ = _e410;
    if !(_e410) {
        let _e413 = settings[0u];
        phi_5007_ = (_e413 <= 0f);
    }
    let _e416 = phi_5007_;
    if _e416 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e417 = (*v_3);
    let _e419 = (*n_7);
    r_1 = reflect(-(_e417), _e419);
    let _e422 = history[0u];
    let _e425 = history[0u];
    let _e426 = (*roughness_2);
    let _e429 = r_1;
    let _e430 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e422), _e425, _e426)) * (1f - smoothstep(0.55f, 0.9f, dot(_e429, _e430))));
    let _e435 = fade;
    if (_e435 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e438 = settings[1u];
    reach_1 = _e438;
    let _e440 = settings[3u];
    thickness = _e440;
    let _e442 = settings[2u];
    steps = i32(_e442);
    let _e445 = unnamed.camera;
    let _e447 = world;
    eyeDistance = distance(_e445.xyz, _e447);
    let _e449 = world;
    let _e450 = (*n_7);
    let _e451 = eyeDistance;
    start = (_e449 + (_e450 * max(0.01f, (0.002f * _e451))));
    let _e458 = unnamed_1.reflectionMatrices[0i];
    let _e459 = start;
    origin = (_e458 * vec4<f32>(_e459.x, _e459.y, _e459.z, 1f));
    let _e467 = unnamed_1.reflectionMatrices[0i];
    let _e468 = r_1;
    along = (_e467 * vec4<f32>(_e468.x, _e468.y, _e468.z, 0f));
    let _e475 = history[1u];
    if (_e475 < 0f) {
        local_10 = 0f;
    } else {
        let _e477 = gl_FragCoord_1;
        let _e480 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e477.xy + vec2((5.588238f * _e480))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e488 = local_10;
    early = _e488;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e489 = k;
        if (_e489 <= 64i) {
            let _e491 = k;
            let _e492 = steps;
            if (_e491 > _e492) {
                break;
            }
            let _e494 = k;
            let _e496 = early;
            let _e498 = steps;
            f_1 = ((f32(_e494) - _e496) / f32(_e498));
            let _e501 = reach_1;
            let _e502 = f_1;
            let _e504 = f_1;
            t_1 = ((_e501 * _e502) * _e504);
            let _e506 = origin;
            let _e507 = along;
            let _e508 = t_1;
            clip = (_e506 + (_e507 * _e508));
            let _e512 = clip[3u];
            if (_e512 <= 0f) {
                break;
            }
            let _e514 = clip;
            let _e517 = clip[3u];
            ndc_2 = (_e514.xyz / vec3(_e517));
            let _e520 = ndc_2;
            let _e524 = any((abs(_e520.xy) > vec2<f32>(1f, 1f)));
            phi_5166_ = _e524;
            if !(_e524) {
                let _e527 = ndc_2[2u];
                phi_5166_ = (_e527 > 1f);
            }
            let _e530 = phi_5166_;
            if _e530 {
                break;
            }
            let _e531 = ndc_2;
            param_56 = _e531;
            let _e532 = historyUV_u0028_vf3_u003b((&param_56));
            let _e533 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e532, 0f);
            d_3 = _e533.x;
            let _e535 = d_3;
            let _e536 = (_e535 < 0.9999998f);
            phi_5187_ = _e536;
            if _e536 {
                let _e537 = d_3;
                let _e539 = ndc_2[2u];
                phi_5187_ = (_e537 < _e539);
            }
            let _e542 = phi_5187_;
            if _e542 {
                let _e545 = unnamed_1.reflectionMatrices[1i];
                let _e546 = ndc_2;
                let _e547 = _e546.xy;
                let _e548 = d_3;
                h_1 = (_e545 * vec4<f32>(_e547.x, _e547.y, _e548, 1f));
                let _e554 = unnamed.camera;
                let _e556 = start;
                let _e557 = r_1;
                let _e558 = t_1;
                let _e563 = unnamed.camera;
                let _e565 = h_1;
                let _e568 = h_1[3u];
                gap_1 = (distance(_e554.xyz, (_e556 + (_e557 * _e558))) - distance(_e563.xyz, (_e565.xyz / vec3(_e568))));
                let _e573 = gap_1;
                let _e574 = thickness;
                let _e575 = t_1;
                let _e576 = last_2;
                if (_e573 < (_e574 + (_e575 - _e576))) {
                    let _e580 = t_1;
                    found = _e580;
                    break;
                }
            }
            let _e581 = t_1;
            last_2 = _e581;
            continue;
        } else {
            break;
        }
        continuing {
            let _e582 = k;
            k = (_e582 + 1i);
        }
    }
    let _e584 = found;
    if (_e584 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e586 = last_2;
    lo_2 = _e586;
    let _e587 = found;
    hi_2 = _e587;
    k_1 = 0i;
    loop {
        let _e588 = k_1;
        if (_e588 < 6i) {
            let _e590 = lo_2;
            let _e591 = hi_2;
            mid = (0.5f * (_e590 + _e591));
            let _e594 = origin;
            let _e595 = along;
            let _e596 = mid;
            clip_1 = (_e594 + (_e595 * _e596));
            let _e599 = clip_1;
            let _e602 = clip_1[3u];
            ndc_3 = (_e599.xyz / vec3(_e602));
            let _e605 = ndc_3;
            param_57 = _e605;
            let _e606 = historyUV_u0028_vf3_u003b((&param_57));
            let _e607 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e606, 0f);
            d_4 = _e607.x;
            let _e609 = d_4;
            let _e611 = ndc_3[2u];
            if (_e609 < _e611) {
                let _e613 = mid;
                hi_2 = _e613;
            } else {
                let _e614 = mid;
                lo_2 = _e614;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e615 = k_1;
            k_1 = (_e615 + 1i);
        }
    }
    let _e617 = origin;
    let _e618 = along;
    let _e619 = hi_2;
    clip_2 = (_e617 + (_e618 * _e619));
    let _e622 = clip_2;
    let _e625 = clip_2[3u];
    ndc_4 = (_e622.xyz / vec3(_e625));
    let _e628 = ndc_4;
    param_58 = _e628;
    let _e629 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e629;
    let _e630 = uv_3;
    let _e631 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e630, 0f);
    d_5 = _e631.x;
    let _e633 = d_5;
    if (_e633 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e637 = unnamed_1.reflectionMatrices[1i];
    let _e638 = ndc_4;
    let _e639 = _e638.xy;
    let _e640 = d_5;
    h_2 = (_e637 * vec4<f32>(_e639.x, _e639.y, _e640, 1f));
    let _e645 = h_2;
    let _e648 = h_2[3u];
    hit_1 = (_e645.xyz / vec3(_e648));
    let _e653 = unnamed_1.reflectionMatrices[2i];
    let _e654 = hit_1;
    before = (_e653 * vec4<f32>(_e654.x, _e654.y, _e654.z, 1f));
    let _e661 = before[3u];
    if (_e661 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e663 = before;
    let _e666 = before[3u];
    previous = (_e663.xyz / vec3(_e666));
    let _e669 = previous;
    if any((abs(_e669.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e674 = previous;
    param_59 = _e674;
    let _e675 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e675;
    let _e676 = back;
    let _e677 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e676, 0f);
    pd = _e677.x;
    let _e679 = pd;
    if (_e679 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e683 = unnamed_1.reflectionMatrices[3i];
    let _e684 = previous;
    let _e685 = _e684.xy;
    let _e686 = pd;
    ph = (_e683 * vec4<f32>(_e685.x, _e685.y, _e686, 1f));
    let _e691 = thickness;
    let _e694 = unnamed.camera;
    let _e696 = hit_1;
    tolerance = max((0.5f * _e691), (0.02f * distance(_e694.xyz, _e696)));
    let _e700 = ph;
    let _e703 = ph[3u];
    let _e706 = hit_1;
    let _e708 = tolerance;
    if (distance((_e700.xyz / vec3(_e703)), _e706) > _e708) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e710 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e710));
    let _e713 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e713));
    let _e718 = back;
    let _e719 = size_2;
    let _e722 = limit;
    let _e724 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e718, (vec2(0.5f) / _e719), _e722), 0f);
    c_5 = _e724.xyz;
    let _e726 = (*roughness_2);
    let _e727 = (*roughness_2);
    let _e729 = hi_2;
    let _e732 = unnamed.camera;
    let _e734 = hit_1;
    spread = min((((_e726 * _e727) * _e729) / max(distance(_e732.xyz, _e734), 0.1f)), 0.05f);
    let _e739 = spread;
    let _e741 = size_2[1u];
    if ((_e739 * _e741) >= 1f) {
        let _e744 = spread;
        let _e746 = size_2[1u];
        let _e749 = size_2[0u];
        let _e751 = spread;
        o = vec2<f32>(((_e744 * _e746) / _e749), _e751);
        let _e753 = back;
        let _e754 = o;
        let _e756 = size_2;
        let _e759 = limit;
        let _e761 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e753 + _e754), (vec2(0.5f) / _e756), _e759), 0f);
        let _e763 = c_5;
        c_5 = (_e763 + _e761.xyz);
        let _e765 = back;
        let _e766 = o;
        let _e768 = size_2;
        let _e771 = limit;
        let _e773 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e765 - _e766), (vec2(0.5f) / _e768), _e771), 0f);
        let _e775 = c_5;
        c_5 = (_e775 + _e773.xyz);
        let _e777 = back;
        let _e779 = o[0u];
        let _e781 = o[1u];
        let _e785 = size_2;
        let _e788 = limit;
        let _e790 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e777 + vec2<f32>(_e779, -(_e781))), (vec2(0.5f) / _e785), _e788), 0f);
        let _e792 = c_5;
        c_5 = (_e792 + _e790.xyz);
        let _e794 = back;
        let _e796 = o[0u];
        let _e799 = o[1u];
        let _e802 = size_2;
        let _e805 = limit;
        let _e807 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e794 + vec2<f32>(-(_e796), _e799)), (vec2(0.5f) / _e802), _e805), 0f);
        let _e809 = c_5;
        c_5 = (_e809 + _e807.xyz);
        let _e811 = c_5;
        c_5 = (_e811 * 0.2f);
    }
    let _e814 = surfaceMode[1u];
    if (_e814 < 0.5f) {
        let _e816 = c_5;
        param_60 = _e816;
        let _e817 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e817;
    }
    let _e820 = unnamed.sun[3u];
    let _e822 = c_5;
    c_5 = (_e822 / vec3(max(_e820, 0.000001f)));
    let _e825 = uv_3;
    let _e826 = uv_3;
    let _e830 = back;
    let _e831 = back;
    edge_1 = min(min(_e825, (vec2(1f) - _e826)), min(_e830, (vec2(1f) - _e831)));
    let _e836 = fade;
    let _e838 = edge_1[0u];
    let _e840 = edge_1[1u];
    confidence = (_e836 * smoothstep(0f, 0.06f, min(_e838, _e840)));
    let _e844 = hi_2;
    let _e845 = reach_1;
    let _e849 = confidence;
    confidence = (_e849 * (1f - smoothstep(0.75f, 1f, (_e844 / _e845))));
    let _e851 = c_5;
    let _e852 = max(_e851, vec3<f32>(0f, 0f, 0f));
    let _e853 = confidence;
    let _e855 = settings[0u];
    return vec4<f32>(_e852.x, _e852.y, _e852.z, (_e853 * _e855));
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

    let _e397 = unnamed_1.localLights[0i][1u];
    intensity = _e397;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e398 = (*n_8);
    param_61 = _e398;
    let _e399 = (*v_4);
    param_62 = _e399;
    let _e400 = (*roughness_3);
    param_63 = _e400;
    let _e401 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e401;
    let _e402 = screenOcclusion_u0028_();
    let _e403 = (*ao_1);
    (*ao_1) = (_e403 * _e402);
    let _e405 = (*n_8);
    param_64 = _e405;
    let _e406 = (*v_4);
    param_65 = _e406;
    let _e407 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e407;
    let _e408 = intensity;
    if (_e408 < 0f) {
        let _e410 = baked;
        let _e413 = baked[3u];
        let _e416 = (*base_2);
        let _e418 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e410.xyz, vec3(_e413)) * _e416) * (1f - _e418));
        let _e422 = traced[3u];
        if (_e422 > 0f) {
            let _e424 = (*n_8);
            let _e425 = (*v_4);
            nv = clamp(dot(_e424, _e425), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e428 = (*roughness_3);
            let _e429 = c0_;
            let _e431 = c1_;
            q_1 = ((_e429 * _e428) + _e431);
            let _e434 = q_1[0u];
            let _e436 = q_1[0u];
            let _e438 = nv;
            let _e443 = q_1[0u];
            let _e446 = q_1[1u];
            a004_ = ((min((_e434 * _e436), exp2((-9.28f * _e438))) * _e443) + _e446);
            let _e448 = a004_;
            let _e450 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e448) + _e450.zw);
            let _e453 = traced;
            let _e456 = traced[3u];
            let _e458 = (*base_2);
            let _e459 = (*metallic_1);
            let _e463 = ab[0u];
            let _e466 = ab[1u];
            let _e470 = (*ao_1);
            (*reflection_1) = (((_e453.xyz * _e456) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e458, vec3(_e459)) * _e463) + vec3(_e466))) * _e470);
        }
        let _e472 = ambient;
        let _e473 = (*ao_1);
        let _e475 = (*reflection_1);
        return ((_e472 * _e473) + _e475);
    }
    let _e480 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e480, 1f);
    let _e482 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e482));
    let _e485 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e485).x) / 6f);
    let _e493 = unnamed_1.bakedLight[3i][3u];
    if (_e493 > 0f) {
        let _e498 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e498;
        let _e499 = textureDimensions(environmentMapTexture, 0i);
        let _e502 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e499)) / vec2(_e502));
    }
    let _e505 = (*v_4);
    let _e507 = (*n_8);
    r_2 = reflect(-(_e505), _e507);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e512 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e512);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e514 = i_4;
        if (_e514 < 4i) {
            let _e516 = i_4;
            let _e517 = probes;
            let _e519 = rest;
            if ((_e516 >= _e517) || (_e519 <= 0f)) {
                break;
            }
            let _e522 = i_4;
            param_66 = _e522;
            let _e523 = world;
            param_67 = _e523;
            let _e524 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e525 = rest;
            w = min(_e524, _e525);
            let _e527 = w;
            if (_e527 <= 0f) {
                continue;
            }
            let _e529 = w;
            let _e530 = i_4;
            let _e536 = unnamed_1.reflectionData[(5i + (2i * _e530))][3u];
            scale = (_e529 * _e536);
            let _e538 = scale;
            let _e539 = i_4;
            param_68 = _e539;
            let _e540 = world;
            param_69 = _e540;
            let _e541 = r_2;
            param_70 = _e541;
            let _e542 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e542;
            let _e543 = pitch_3;
            param_72 = _e543;
            let _e544 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e545 = i_4;
            param_73 = _e544;
            param_74 = f32((_e545 + 1i));
            let _e548 = (*roughness_3);
            param_75 = _e548;
            let _e549 = grid_2;
            param_76 = _e549;
            let _e550 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e552 = prefiltered;
            prefiltered = (_e552 + (_e550 * _e538));
            let _e554 = scale;
            let _e555 = (*n_8);
            param_77 = _e555;
            let _e556 = pitch_3;
            param_78 = _e556;
            let _e557 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e558 = i_4;
            param_79 = _e557;
            param_80 = f32((_e558 + 1i));
            let _e561 = grid_2;
            param_81 = _e561;
            let _e562 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e564 = irradianceOverPi;
            irradianceOverPi = (_e564 + (_e562 * _e554));
            let _e566 = w;
            let _e567 = rest;
            rest = (_e567 - _e566);
            continue;
        } else {
            break;
        }
        continuing {
            let _e569 = i_4;
            i_4 = (_e569 + 1i);
        }
    }
    let _e571 = rest;
    if (_e571 > 0f) {
        let _e573 = rest;
        let _e574 = intensity;
        let _e576 = r_2;
        param_82 = _e576;
        let _e577 = pitch_3;
        param_83 = _e577;
        let _e578 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e578;
        param_85 = 0f;
        let _e579 = (*roughness_3);
        param_86 = _e579;
        let _e580 = grid_2;
        param_87 = _e580;
        let _e581 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e583 = prefiltered;
        prefiltered = (_e583 + (_e581 * (_e573 * _e574)));
        let _e585 = rest;
        let _e586 = intensity;
        let _e588 = (*n_8);
        param_88 = _e588;
        let _e589 = pitch_3;
        param_89 = _e589;
        let _e590 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e590;
        param_91 = 0f;
        let _e591 = grid_2;
        param_92 = _e591;
        let _e592 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e594 = irradianceOverPi;
        irradianceOverPi = (_e594 + (_e592 * (_e585 * _e586)));
    }
    let _e597 = baked[3u];
    if (_e597 > 0f) {
        let _e599 = baked;
        let _e602 = irradianceOverPi;
        dark = min(1f, (dot(_e599.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e602, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e607 = dark;
        let _e609 = baked[3u];
        let _e611 = prefiltered;
        prefiltered = (_e611 * mix(1f, _e607, _e609));
        let _e613 = irradianceOverPi;
        let _e614 = baked;
        let _e617 = baked[3u];
        irradianceOverPi = mix(_e613, _e614.xyz, vec3(_e617));
    }
    let _e620 = prefiltered;
    let _e621 = traced;
    let _e624 = traced[3u];
    prefiltered = mix(_e620, _e621.xyz, vec3(_e624));
    let _e627 = (*n_8);
    let _e628 = (*v_4);
    let _e631 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e627, _e628), 0f, 1f), _e631);
    let _e633 = pitch_3;
    param_94 = _e633;
    let _e634 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e634;
    let _e635 = lut;
    let _e637 = grid_2;
    let _e639 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e635 + vec2<f32>(0f, 7f)) / _e637), 0f);
    ab_1 = _e639.xy;
    let _e641 = (*base_2);
    let _e642 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e641, vec3(_e642));
    let _e645 = f0_;
    let _e647 = ab_1[0u];
    let _e650 = ab_1[1u];
    f_2 = ((_e645 * _e647) + vec3(_e650));
    let _e653 = (*ao_1);
    let _e654 = prefiltered;
    let _e656 = f_2;
    (*reflection_1) = ((_e654 * _e653) * _e656);
    let _e658 = (*reflection_1);
    let _e659 = (*ao_1);
    let _e660 = irradianceOverPi;
    let _e662 = (*base_2);
    let _e664 = (*metallic_1);
    let _e667 = f_2;
    return (_e658 + ((((_e660 * _e659) * _e662) * (1f - _e664)) * (vec3(1f) - _e667)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_11: f32;

    let _e329 = (*gap_2);
    if (_e329 <= 0f) {
        local_11 = 1f;
    } else {
        let _e331 = (*gap_2);
        let _e333 = lightDepth;
        local_11 = exp((-(_e331) / max(_e333, 0.000001f)));
    }
    let _e337 = local_11;
    return _e337;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e327 = lightDepth;
    return (_e327 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e328 = (*index_2);
    let _e330 = (*index_2);
    let _e334 = textureLoad(localLightDataTexture, vec2<i32>((_e328 & 255i), (_e330 >> u32(8i))), 0i);
    return _e334;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_95: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;

    let _e336 = unnamed_1.localLights[0i][0u];
    let _e339 = (*tile_1);
    at_5 = ((4i * i32(_e336)) + (4i * _e339));
    let _e342 = at_5;
    param_95 = _e342;
    let _e343 = lightTexel_u0028_i1_u003b((&param_95));
    let _e344 = at_5;
    param_96 = (_e344 + 1i);
    let _e346 = lightTexel_u0028_i1_u003b((&param_96));
    let _e347 = at_5;
    param_97 = (_e347 + 2i);
    let _e349 = lightTexel_u0028_i1_u003b((&param_97));
    let _e350 = at_5;
    param_98 = (_e350 + 3i);
    let _e352 = lightTexel_u0028_i1_u003b((&param_98));
    return mat4x4<f32>(vec4<f32>(_e343.x, _e343.y, _e343.z, _e343.w), vec4<f32>(_e346.x, _e346.y, _e346.z, _e346.w), vec4<f32>(_e349.x, _e349.y, _e349.z, _e349.w), vec4<f32>(_e352.x, _e352.y, _e352.z, _e352.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var nl: f32;
    var towardLight: f32;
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
    var phi_3424_: bool;
    var phi_3435_: bool;

    let _e376 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e376));
    let _e380 = size_3[0u];
    tile_2 = vec2((_e380 / 6f));
    let _e383 = (*setting);
    slot = (i32(_e383) - 1i);
    let _e387 = size_3[1u];
    let _e389 = tile_2[1u];
    rows = i32(((_e387 / _e389) + 0.5f));
    let _e393 = (*distanceToLight);
    let _e396 = tile_2[0u];
    footprint = ((2f * _e393) / _e396);
    let _e398 = (*shadowSpread);
    let _e399 = footprint;
    footprint = (_e399 * _e398);
    let _e401 = surfaceNormal;
    param_99 = _e401;
    param_100 = vec3<f32>(0f, 1f, 0f);
    let _e402 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    normal = _e402;
    let _e403 = normal;
    let _e404 = (*l);
    nl = dot(_e403, _e404);
    let _e406 = nl;
    if (_e406 < 0f) {
        let _e408 = normal;
        normal = -(_e408);
    }
    let _e410 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e410 > 1f));
    let _e413 = world;
    let _e414 = shadowOffset;
    let _e416 = footprint;
    let _e417 = normal;
    let _e418 = nl;
    let _e419 = nl;
    let _e425 = towardLight;
    let _e426 = (*l);
    receiver = ((_e413 + _e414) + (((_e417 * sqrt(max(0f, (1f - (_e418 * _e419))))) + (_e426 * _e425)) * _e416));
    let _e431 = (*spot);
    if _e431 {
        local_12 = 0i;
    } else {
        let _e432 = receiver;
        let _e433 = (*position);
        param_101 = (_e432 - _e433);
        let _e435 = pointFace_u0028_vf3_u003b((&param_101));
        local_12 = _e435;
    }
    let _e436 = local_12;
    face_3 = _e436;
    let _e437 = slot;
    let _e438 = rows;
    let _e440 = face_3;
    let _e442 = slot;
    let _e443 = rows;
    cell_2 = vec2<i32>(((_e437 / _e438) + _e440), (_e442 - (i32(floor((f32(_e442) / f32(_e443)))) * _e443)));
    let _e453 = cell_2[1u];
    let _e456 = cell_2[0u];
    param_102 = ((6i * _e453) + _e456);
    let _e458 = localShadowMatrix_u0028_i1_u003b((&param_102));
    let _e459 = receiver;
    clip_3 = (_e458 * vec4<f32>(_e459.x, _e459.y, _e459.z, 1f));
    let _e466 = clip_3[3u];
    if (_e466 <= 0f) {
        return 1f;
    }
    let _e468 = clip_3;
    let _e471 = clip_3[3u];
    p_5 = (_e468.xyz / vec3(_e471));
    let _e475 = p_5[2u];
    let _e476 = (_e475 < 0f);
    phi_3424_ = _e476;
    if !(_e476) {
        let _e479 = p_5[2u];
        phi_3424_ = (_e479 > 1f);
    }
    let _e482 = phi_3424_;
    phi_3435_ = _e482;
    if !(_e482) {
        let _e484 = p_5;
        phi_3435_ = any((abs(_e484.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e490 = phi_3435_;
    if _e490 {
        return 1f;
    }
    let _e491 = p_5;
    uv_4 = ((_e491.xy * 0.5f) + vec2(0.5f));
    let _e497 = uv_4[1u];
    uv_4[1u] = (1f - _e497);
    let _e500 = uv_4;
    let _e501 = tile_2;
    texel_1 = ((_e500 * _e501) - vec2(0.5f));
    let _e505 = texel_1;
    first_1 = (floor(_e505) + vec2(0.5f));
    let _e509 = tile_2;
    let _e510 = cell_2;
    origin_1 = (_e509 * vec2<f32>(_e510));
    let _e513 = origin_1;
    let _e514 = first_1;
    let _e515 = tile_2;
    let _e520 = size_3;
    lo_3 = ((_e513 + clamp(_e514, vec2<f32>(0.5f, 0.5f), (_e515 - vec2(0.5f)))) / _e520);
    let _e522 = origin_1;
    let _e523 = first_1;
    let _e526 = tile_2;
    let _e531 = size_3;
    hi_3 = ((_e522 + clamp((_e523 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e526 - vec2(0.5f)))) / _e531);
    let _e533 = texel_1;
    f_3 = fract(_e533);
    let _e536 = p_5[2u];
    z = (_e536 - 0.0000005f);
    let _e538 = lo_3;
    let _e539 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e538, 0f);
    let _e542 = hi_3[0u];
    let _e544 = lo_3[1u];
    let _e546 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e542, _e544), 0f);
    let _e549 = lo_3[0u];
    let _e551 = hi_3[1u];
    let _e553 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e549, _e551), 0f);
    let _e555 = hi_3;
    let _e556 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e555, 0f);
    storedDepth = vec4<f32>(_e539.x, _e546.x, _e553.x, _e556.x);
    let _e559 = entersSurface_u0028_();
    lightEnters = _e559;
    let _e560 = lightEnters;
    if _e560 {
        let _e562 = cell_2[1u];
        let _e565 = cell_2[0u];
        param_103 = ((6i * _e562) + _e565);
        let _e567 = localShadowMatrix_u0028_i1_u003b((&param_103));
        m = _e567;
        let _e570 = m[0][2u];
        let _e573 = m[1][2u];
        let _e576 = m[2][2u];
        alongZ = vec3<f32>(_e570, _e573, _e576);
        let _e580 = m[0][3u];
        let _e583 = m[1][3u];
        let _e586 = m[2][3u];
        alongW = vec3<f32>(_e580, _e583, _e586);
        let _e588 = alongZ;
        let _e589 = alongW;
        let _e591 = alongW;
        let _e592 = alongW;
        slope = (dot(_e588, _e589) / dot(_e591, _e592));
        let _e597 = m[3][2u];
        let _e598 = slope;
        let _e601 = m[3][3u];
        start_1 = (_e597 - (_e598 * _e601));
        let _e605 = clip_3[3u];
        let _e606 = start_1;
        let _e607 = storedDepth;
        let _e608 = slope;
        gap_3 = (vec4(_e605) - (vec4(_e606) / min((_e607 - vec4(_e608)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e617 = gap_3[0u];
        param_104 = _e617;
        let _e618 = pastOccluder_u0028_f1_u003b((&param_104));
        a_2 = _e618;
        let _e620 = gap_3[1u];
        param_105 = _e620;
        let _e621 = pastOccluder_u0028_f1_u003b((&param_105));
        b = _e621;
        let _e623 = gap_3[2u];
        param_106 = _e623;
        let _e624 = pastOccluder_u0028_f1_u003b((&param_106));
        c_6 = _e624;
        let _e626 = gap_3[3u];
        param_107 = _e626;
        let _e627 = pastOccluder_u0028_f1_u003b((&param_107));
        d_6 = _e627;
    } else {
        let _e628 = z;
        let _e630 = storedDepth[0u];
        a_2 = step(_e628, _e630);
        let _e632 = z;
        let _e634 = storedDepth[1u];
        b = step(_e632, _e634);
        let _e636 = z;
        let _e638 = storedDepth[2u];
        c_6 = step(_e636, _e638);
        let _e640 = z;
        let _e642 = storedDepth[3u];
        d_6 = step(_e640, _e642);
    }
    let _e644 = a_2;
    let _e645 = b;
    let _e647 = f_3[0u];
    let _e649 = c_6;
    let _e650 = d_6;
    let _e652 = f_3[0u];
    let _e655 = f_3[1u];
    let _e657 = (*setting);
    return mix(mix(mix(_e644, _e645, _e647), mix(_e649, _e650, _e652), _e655), 1f, fract(_e657));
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

    let _e351 = (*v_5);
    let _e352 = (*l_1);
    param_108 = (_e351 + _e352);
    let _e354 = (*n_9);
    param_109 = _e354;
    let _e355 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
    h_3 = _e355;
    let _e356 = (*n_9);
    let _e357 = (*l_1);
    nl_1 = clamp(dot(_e356, _e357), 0f, 1f);
    let _e360 = (*n_9);
    let _e361 = (*v_5);
    nv_1 = clamp(dot(_e360, _e361), 0f, 1f);
    let _e364 = (*n_9);
    let _e365 = h_3;
    nh = clamp(dot(_e364, _e365), 0f, 1f);
    let _e368 = (*v_5);
    let _e369 = h_3;
    vh = clamp(dot(_e368, _e369), 0f, 1f);
    let _e372 = (*roughness_4);
    let _e373 = (*roughness_4);
    alpha = (_e372 * _e373);
    let _e375 = alpha;
    let _e376 = alpha;
    a2_ = (_e375 * _e376);
    let _e378 = nh;
    let _e379 = nh;
    let _e382 = a2_;
    let _e383 = nh;
    let _e385 = nh;
    f_4 = ((1f - (_e378 * _e379)) + ((_e382 * _e383) * _e385));
    let _e388 = a2_;
    let _e389 = f_4;
    let _e391 = f_4;
    distribution = (_e388 / ((3.1415927f * _e389) * _e391));
    let _e394 = nl_1;
    let _e395 = nv_1;
    let _e396 = nv_1;
    let _e398 = a2_;
    let _e401 = a2_;
    let _e405 = nv_1;
    let _e406 = nl_1;
    let _e407 = nl_1;
    let _e409 = a2_;
    let _e412 = a2_;
    smith = ((_e394 * sqrt((((_e395 * _e396) * (1f - _e398)) + _e401))) + (_e405 * sqrt((((_e406 * _e407) * (1f - _e409)) + _e412))));
    let _e417 = smith;
    if (_e417 > 0f) {
        let _e419 = (*highlight);
        let _e420 = distribution;
        let _e422 = smith;
        local_13 = ((_e419 * _e420) * (0.5f / _e422));
    } else {
        local_13 = 0f;
    }
    let _e425 = local_13;
    specular = _e425;
    let _e426 = vh;
    schlick = pow((1f - _e426), 5f);
    let _e429 = (*base_3);
    let _e432 = specular;
    let _e434 = schlick;
    dielectric = mix((_e429 / vec3(3.1415927f)), vec3(_e432), vec3((0.04f + (0.96f * _e434))));
    let _e439 = (*base_3);
    let _e440 = schlick;
    let _e443 = specular;
    metal = (mix(_e439, vec3<f32>(1f, 1f, 1f), vec3(_e440)) * _e443);
    let _e445 = nl_1;
    let _e447 = dielectric;
    let _e448 = metal;
    let _e449 = (*metallic_2);
    return (mix(_e447, _e448, vec3(_e449)) * (3.1415927f * _e445));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e331 = (*scatter)[0u];
    let _e333 = (*scatter)[1u];
    let _e335 = (*scatter)[2u];
    mostScatter = max(_e331, max(_e333, _e335));
    let _e338 = (*shadow_1);
    let _e341 = mostScatter;
    let _e342 = (*scatter);
    return pow(vec3(max(_e338, 0.00001f)), clamp((vec3(_e341) / max(_e342, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e349 = (*v_6);
    let _e350 = (*l_2);
    param_110 = (_e349 + _e350);
    let _e352 = (*n_10);
    param_111 = _e352;
    let _e353 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_110), (&param_111));
    h_4 = _e353;
    let _e354 = (*n_10);
    let _e355 = (*l_2);
    let _e358 = (*smoothNormal);
    let _e359 = (*l_2);
    let _e362 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e354, _e355)), vec3(dot(_e358, _e359)), min((_e362 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e366 = facing_1;
    let _e367 = (*scatter_1);
    let _e369 = (*scatter_1);
    wrapLight = clamp(((_e366 + _e367) / (vec3(1f) + _e369)), vec3(0f), vec3(1f));
    let _e376 = wrapLight;
    let _e378 = (*scatter_1);
    let _e382 = (*scatter_1);
    let _e386 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e376, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e378)) * (vec3(2f) + _e382)) / (vec3(2f) + (_e386 * 2f)));
    let _e391 = (*v_6);
    let _e392 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e391, _e392), 0f, 1f)), 5f)));
    let _e399 = (*base_4);
    let _e400 = fresnel;
    let _e403 = wrapDiffuse;
    param_112 = vec3<f32>(0f, 0f, 0f);
    param_113 = 0f;
    let _e405 = (*roughness_5);
    param_114 = _e405;
    let _e406 = (*highlight_1);
    param_115 = _e406;
    let _e407 = (*n_10);
    param_116 = _e407;
    let _e408 = (*v_6);
    param_117 = _e408;
    let _e409 = (*l_2);
    param_118 = _e409;
    let _e410 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
    return (((_e399 * (1f - _e400)) * _e403) + _e410);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e329 = (*width_1);
    let _e331 = (*offset);
    let _e333 = (*offset);
    let _e335 = (*width_1);
    let _e336 = (*width_1);
    return ((0.3989423f / _e329) * exp((((-0.5f * _e331) * _e333) / (_e335 * _e336))));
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

    let _e363 = (*t_2);
    let _e364 = (*l_3);
    sinL = clamp(dot(_e363, _e364), -1f, 1f);
    let _e367 = (*t_2);
    let _e368 = (*v_7);
    sinV = clamp(dot(_e367, _e368), -1f, 1f);
    let _e371 = sinV;
    let _e373 = sinL;
    cosD = cos((0.5f * abs((asin(_e371) - asin(_e373)))));
    let _e379 = (*l_3);
    let _e380 = sinL;
    let _e381 = (*t_2);
    lAcross = (_e379 - (_e381 * _e380));
    let _e384 = (*v_7);
    let _e385 = sinV;
    let _e386 = (*t_2);
    vAcross = (_e384 - (_e386 * _e385));
    let _e389 = lAcross;
    let _e390 = vAcross;
    let _e392 = lAcross;
    let _e393 = lAcross;
    let _e395 = vAcross;
    let _e396 = vAcross;
    cosPhi = (dot(_e389, _e390) * inverseSqrt(((dot(_e392, _e393) * dot(_e395, _e396)) + 0.000001f)));
    let _e402 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e402)), 0f, 1f));
    let _e407 = (*roughness_6);
    let _e408 = (*roughness_6);
    width_2 = max((_e407 * _e408), 0.03f);
    let _e413 = unnamed.drawFiber[1u];
    scaleLean = _e413;
    let _e414 = sinL;
    let _e415 = sinV;
    sinSum = (_e414 + _e415);
    let _e417 = (*v_7);
    let _e418 = (*l_3);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e417, _e418))), 0f, 1f))), 5f);
    let _e426 = (*base_5);
    hairPigment = clamp(_e426, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e428 = (*highlight_2);
    let _e429 = sinSum;
    let _e430 = scaleLean;
    let _e433 = width_2;
    param_119 = _e433;
    param_120 = (_e429 + (2f * _e430));
    let _e434 = strandLobe_u0028_f1_u003b_f1_u003b((&param_119), (&param_120));
    let _e437 = cosHalf;
    let _e439 = grazeWeight;
    light_6 = vec3(((((_e428 * _e434) * 0.25f) * _e437) * (0.0465f + (0.9535f * _e439))));
    let _e444 = cosD;
    let _e446 = cosD;
    bentIndex = ((1.19f / _e444) + (0.36f * _e446));
    let _e449 = cosPhi;
    let _e452 = bentIndex;
    let _e455 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e449)) / _e452)) * _e455);
    let _e457 = cosD;
    let _e458 = h_5;
    let _e459 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e457 * sqrt(clamp((1f - (_e458 * _e459)), 0f, 1f)))), 5f))));
    let _e470 = hairPigment;
    let _e471 = h_5;
    let _e472 = h_5;
    let _e474 = bentIndex;
    let _e475 = bentIndex;
    let _e482 = cosD;
    passOnce = pow(_e470, vec3(((0.5f * sqrt(clamp((1f - ((_e471 * _e472) / (_e474 * _e475))), 0f, 1f))) / _e482)));
    let _e488 = unnamed.drawFiber[0u];
    let _e489 = width_2;
    let _e491 = sinSum;
    let _e492 = scaleLean;
    param_121 = (0.5f * _e489);
    param_122 = (_e491 - _e492);
    let _e494 = strandLobe_u0028_f1_u003b_f1_u003b((&param_121), (&param_122));
    let _e496 = cosPhi;
    let _e501 = passIn;
    let _e503 = passIn;
    let _e505 = passOnce;
    let _e507 = light_6;
    light_6 = (_e507 + (_e505 * ((((_e488 * _e494) * exp(((-3.65f * _e496) - 3.98f))) * _e501) * _e503)));
    let _e509 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e509)), 5f))));
    let _e516 = (*highlight_2);
    let _e517 = width_2;
    let _e519 = sinSum;
    let _e520 = scaleLean;
    param_123 = (2f * _e517);
    param_124 = (_e519 - (4f * _e520));
    let _e523 = strandLobe_u0028_f1_u003b_f1_u003b((&param_123), (&param_124));
    let _e525 = cosPhi;
    let _e530 = edge_2;
    let _e532 = edge_2;
    let _e534 = edge_2;
    let _e537 = hairPigment;
    let _e538 = cosD;
    let _e543 = light_6;
    light_6 = (_e543 + (pow(_e537, vec3((0.8f / _e538))) * (((((_e516 * _e523) * exp(((17f * _e525) - 16.78f))) * _e530) * _e532) * (1f - _e534))));
    let _e545 = vAcross;
    param_125 = _e545;
    let _e546 = (*v_7);
    param_126 = _e546;
    let _e547 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    facing_2 = _e547;
    let _e548 = facing_2;
    let _e549 = (*l_3);
    wrapLight_1 = clamp(((dot(_e548, _e549) + 1f) * 0.25f), 0f, 1f);
    let _e554 = hairPigment;
    pigmentLuma = max(dot(_e554, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e557 = hairPigment;
    let _e559 = wrapLight_1;
    let _e563 = hairPigment;
    let _e564 = pigmentLuma;
    let _e567 = (*shadow_2);
    let _e572 = light_6;
    light_6 = (_e572 + (((sqrt(_e557) * _e559) / vec3(3.1415927f)) * pow((_e563 / vec3(_e564)), vec3((1f - _e567)))));
    let _e574 = light_6;
    return (max(_e574, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e424 = (*i_5);
    let _e427 = unnamed_1.cascadeTexels[_e424];
    texel_2 = _e427;
    let _e430 = unnamed_1.cascadeView[3u];
    count_3 = _e430;
    let _e431 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e431).y);
    let _e437 = unnamed_1.cascadeSettings[1u];
    let _e438 = texel_2;
    let _e439 = size_4;
    let _e442 = size_4;
    radius = max((_e437 / (_e438 * _e439)), (1.5f / _e442));
    let _e445 = (*i_5);
    let _e448 = unnamed_1.cascadeMatrices[_e445];
    m_1 = _e448;
    let _e449 = m_1;
    let _e450 = (*p_6);
    let _e451 = (*n_11);
    let _e452 = texel_2;
    let _e455 = (_e450 + (_e451 * (1.4f * _e452)));
    c_7 = (_e449 * vec4<f32>(_e455.x, _e455.y, _e455.z, 1f));
    let _e461 = m_1;
    let _e462 = (*dpdx_);
    ex = (_e461 * vec4<f32>(_e462.x, _e462.y, _e462.z, 0f)).xyz;
    let _e469 = m_1;
    let _e470 = (*dpdy_);
    ey = (_e469 * vec4<f32>(_e470.x, _e470.y, _e470.z, 0f)).xyz;
    let _e477 = ex;
    ux = (_e477.xy * 0.5f);
    let _e480 = ey;
    uy = (_e480.xy * 0.5f);
    let _e483 = c_7;
    uv_5 = ((_e483.xy * 0.5f) + vec2(0.5f));
    let _e489 = uv_5[1u];
    uv_5[1u] = (1f - _e489);
    let _e493 = ux[1u];
    ux[1u] = -(_e493);
    let _e497 = uy[1u];
    uy[1u] = -(_e497);
    let _e501 = ux[0u];
    let _e503 = uy[1u];
    let _e506 = ux[1u];
    let _e508 = uy[0u];
    det = ((_e501 * _e503) - (_e506 * _e508));
    let _e511 = det;
    if (abs(_e511) > 0.00000000000001f) {
        let _e515 = ex[2u];
        let _e517 = uy[1u];
        let _e520 = ey[2u];
        let _e522 = ux[1u];
        let _e526 = ey[2u];
        let _e528 = ux[0u];
        let _e531 = ex[2u];
        let _e533 = uy[0u];
        let _e537 = det;
        local_14 = (vec2<f32>(((_e515 * _e517) - (_e520 * _e522)), ((_e526 * _e528) - (_e531 * _e533))) / vec2(_e537));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e540 = local_14;
    slope_1 = _e540;
    let _e541 = radius;
    let _e543 = texel_2;
    let _e545 = size_4;
    let _e547 = (*i_5);
    let _e550 = unnamed_1.cascadeDepths[_e547];
    limit_1 = ((((4f * _e541) * _e543) * _e545) / _e550);
    let _e553 = c_7[2u];
    let _e554 = texel_2;
    let _e556 = (*i_5);
    let _e559 = unnamed_1.cascadeDepths[_e556];
    let _e562 = slope_1;
    let _e564 = size_4;
    let _e566 = limit_1;
    z_1 = ((_e553 - ((0.6f * _e554) / _e559)) - min((length(_e562) / _e564), _e566));
    let _e569 = size_4;
    lo_4 = vec2((0.5f / _e569));
    let _e572 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e572);
    v_8 = 0f;
    let _e574 = entersSurface_u0028_();
    lightEnters_1 = _e574;
    let _e575 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e575);
    let _e577 = uv_5;
    let _e578 = offset_1;
    let _e580 = lo_4;
    let _e581 = hi_4;
    q_2 = clamp((_e577 + _e578), _e580, _e581);
    let _e583 = z_1;
    let _e584 = slope_1;
    let _e585 = offset_1;
    let _e587 = limit_1;
    let _e589 = limit_1;
    plane = (_e583 + clamp(dot(_e584, _e585), -(_e587), _e589));
    let _e592 = (*i_5);
    let _e595 = q_2[0u];
    let _e597 = count_3;
    let _e600 = q_2[1u];
    let _e602 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e592) + _e595) / _e597), _e600), 0f);
    d_7 = _e602.x;
    let _e604 = lightEnters_1;
    if _e604 {
        let _e605 = plane;
        let _e606 = d_7;
        let _e608 = (*i_5);
        let _e611 = unnamed_1.cascadeDepths[_e608];
        param_127 = ((_e605 - _e606) * _e611);
        let _e613 = pastOccluder_u0028_f1_u003b((&param_127));
        local_15 = _e613;
    } else {
        let _e614 = plane;
        let _e615 = d_7;
        local_15 = step(_e614, _e615);
    }
    let _e617 = local_15;
    let _e618 = v_8;
    v_8 = (_e618 + _e617);
    let _e620 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e620);
    let _e622 = uv_5;
    let _e623 = offset_2;
    let _e625 = lo_4;
    let _e626 = hi_4;
    q_3 = clamp((_e622 + _e623), _e625, _e626);
    let _e628 = z_1;
    let _e629 = slope_1;
    let _e630 = offset_2;
    let _e632 = limit_1;
    let _e634 = limit_1;
    plane_1 = (_e628 + clamp(dot(_e629, _e630), -(_e632), _e634));
    let _e637 = (*i_5);
    let _e640 = q_3[0u];
    let _e642 = count_3;
    let _e645 = q_3[1u];
    let _e647 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e637) + _e640) / _e642), _e645), 0f);
    d_8 = _e647.x;
    let _e649 = lightEnters_1;
    if _e649 {
        let _e650 = plane_1;
        let _e651 = d_8;
        let _e653 = (*i_5);
        let _e656 = unnamed_1.cascadeDepths[_e653];
        param_128 = ((_e650 - _e651) * _e656);
        let _e658 = pastOccluder_u0028_f1_u003b((&param_128));
        local_16 = _e658;
    } else {
        let _e659 = plane_1;
        let _e660 = d_8;
        local_16 = step(_e659, _e660);
    }
    let _e662 = local_16;
    let _e663 = v_8;
    v_8 = (_e663 + _e662);
    let _e665 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e665);
    let _e667 = uv_5;
    let _e668 = offset_3;
    let _e670 = lo_4;
    let _e671 = hi_4;
    q_4 = clamp((_e667 + _e668), _e670, _e671);
    let _e673 = z_1;
    let _e674 = slope_1;
    let _e675 = offset_3;
    let _e677 = limit_1;
    let _e679 = limit_1;
    plane_2 = (_e673 + clamp(dot(_e674, _e675), -(_e677), _e679));
    let _e682 = (*i_5);
    let _e685 = q_4[0u];
    let _e687 = count_3;
    let _e690 = q_4[1u];
    let _e692 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e682) + _e685) / _e687), _e690), 0f);
    d_9 = _e692.x;
    let _e694 = lightEnters_1;
    if _e694 {
        let _e695 = plane_2;
        let _e696 = d_9;
        let _e698 = (*i_5);
        let _e701 = unnamed_1.cascadeDepths[_e698];
        param_129 = ((_e695 - _e696) * _e701);
        let _e703 = pastOccluder_u0028_f1_u003b((&param_129));
        local_17 = _e703;
    } else {
        let _e704 = plane_2;
        let _e705 = d_9;
        local_17 = step(_e704, _e705);
    }
    let _e707 = local_17;
    let _e708 = v_8;
    v_8 = (_e708 + _e707);
    let _e710 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e710);
    let _e712 = uv_5;
    let _e713 = offset_4;
    let _e715 = lo_4;
    let _e716 = hi_4;
    q_5 = clamp((_e712 + _e713), _e715, _e716);
    let _e718 = z_1;
    let _e719 = slope_1;
    let _e720 = offset_4;
    let _e722 = limit_1;
    let _e724 = limit_1;
    plane_3 = (_e718 + clamp(dot(_e719, _e720), -(_e722), _e724));
    let _e727 = (*i_5);
    let _e730 = q_5[0u];
    let _e732 = count_3;
    let _e735 = q_5[1u];
    let _e737 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e727) + _e730) / _e732), _e735), 0f);
    d_10 = _e737.x;
    let _e739 = lightEnters_1;
    if _e739 {
        let _e740 = plane_3;
        let _e741 = d_10;
        let _e743 = (*i_5);
        let _e746 = unnamed_1.cascadeDepths[_e743];
        param_130 = ((_e740 - _e741) * _e746);
        let _e748 = pastOccluder_u0028_f1_u003b((&param_130));
        local_18 = _e748;
    } else {
        let _e749 = plane_3;
        let _e750 = d_10;
        local_18 = step(_e749, _e750);
    }
    let _e752 = local_18;
    let _e753 = v_8;
    v_8 = (_e753 + _e752);
    let _e755 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e755);
    let _e757 = uv_5;
    let _e758 = offset_5;
    let _e760 = lo_4;
    let _e761 = hi_4;
    q_6 = clamp((_e757 + _e758), _e760, _e761);
    let _e763 = z_1;
    let _e764 = slope_1;
    let _e765 = offset_5;
    let _e767 = limit_1;
    let _e769 = limit_1;
    plane_4 = (_e763 + clamp(dot(_e764, _e765), -(_e767), _e769));
    let _e772 = (*i_5);
    let _e775 = q_6[0u];
    let _e777 = count_3;
    let _e780 = q_6[1u];
    let _e782 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e772) + _e775) / _e777), _e780), 0f);
    d_11 = _e782.x;
    let _e784 = lightEnters_1;
    if _e784 {
        let _e785 = plane_4;
        let _e786 = d_11;
        let _e788 = (*i_5);
        let _e791 = unnamed_1.cascadeDepths[_e788];
        param_131 = ((_e785 - _e786) * _e791);
        let _e793 = pastOccluder_u0028_f1_u003b((&param_131));
        local_19 = _e793;
    } else {
        let _e794 = plane_4;
        let _e795 = d_11;
        local_19 = step(_e794, _e795);
    }
    let _e797 = local_19;
    let _e798 = v_8;
    v_8 = (_e798 + _e797);
    let _e800 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e800);
    let _e802 = uv_5;
    let _e803 = offset_6;
    let _e805 = lo_4;
    let _e806 = hi_4;
    q_7 = clamp((_e802 + _e803), _e805, _e806);
    let _e808 = z_1;
    let _e809 = slope_1;
    let _e810 = offset_6;
    let _e812 = limit_1;
    let _e814 = limit_1;
    plane_5 = (_e808 + clamp(dot(_e809, _e810), -(_e812), _e814));
    let _e817 = (*i_5);
    let _e820 = q_7[0u];
    let _e822 = count_3;
    let _e825 = q_7[1u];
    let _e827 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e817) + _e820) / _e822), _e825), 0f);
    d_12 = _e827.x;
    let _e829 = lightEnters_1;
    if _e829 {
        let _e830 = plane_5;
        let _e831 = d_12;
        let _e833 = (*i_5);
        let _e836 = unnamed_1.cascadeDepths[_e833];
        param_132 = ((_e830 - _e831) * _e836);
        let _e838 = pastOccluder_u0028_f1_u003b((&param_132));
        local_20 = _e838;
    } else {
        let _e839 = plane_5;
        let _e840 = d_12;
        local_20 = step(_e839, _e840);
    }
    let _e842 = local_20;
    let _e843 = v_8;
    v_8 = (_e843 + _e842);
    let _e845 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e845);
    let _e847 = uv_5;
    let _e848 = offset_7;
    let _e850 = lo_4;
    let _e851 = hi_4;
    q_8 = clamp((_e847 + _e848), _e850, _e851);
    let _e853 = z_1;
    let _e854 = slope_1;
    let _e855 = offset_7;
    let _e857 = limit_1;
    let _e859 = limit_1;
    plane_6 = (_e853 + clamp(dot(_e854, _e855), -(_e857), _e859));
    let _e862 = (*i_5);
    let _e865 = q_8[0u];
    let _e867 = count_3;
    let _e870 = q_8[1u];
    let _e872 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e862) + _e865) / _e867), _e870), 0f);
    d_13 = _e872.x;
    let _e874 = lightEnters_1;
    if _e874 {
        let _e875 = plane_6;
        let _e876 = d_13;
        let _e878 = (*i_5);
        let _e881 = unnamed_1.cascadeDepths[_e878];
        param_133 = ((_e875 - _e876) * _e881);
        let _e883 = pastOccluder_u0028_f1_u003b((&param_133));
        local_21 = _e883;
    } else {
        let _e884 = plane_6;
        let _e885 = d_13;
        local_21 = step(_e884, _e885);
    }
    let _e887 = local_21;
    let _e888 = v_8;
    v_8 = (_e888 + _e887);
    let _e890 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e890);
    let _e892 = uv_5;
    let _e893 = offset_8;
    let _e895 = lo_4;
    let _e896 = hi_4;
    q_9 = clamp((_e892 + _e893), _e895, _e896);
    let _e898 = z_1;
    let _e899 = slope_1;
    let _e900 = offset_8;
    let _e902 = limit_1;
    let _e904 = limit_1;
    plane_7 = (_e898 + clamp(dot(_e899, _e900), -(_e902), _e904));
    let _e907 = (*i_5);
    let _e910 = q_9[0u];
    let _e912 = count_3;
    let _e915 = q_9[1u];
    let _e917 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e907) + _e910) / _e912), _e915), 0f);
    d_14 = _e917.x;
    let _e919 = lightEnters_1;
    if _e919 {
        let _e920 = plane_7;
        let _e921 = d_14;
        let _e923 = (*i_5);
        let _e926 = unnamed_1.cascadeDepths[_e923];
        param_134 = ((_e920 - _e921) * _e926);
        let _e928 = pastOccluder_u0028_f1_u003b((&param_134));
        local_22 = _e928;
    } else {
        let _e929 = plane_7;
        let _e930 = d_14;
        local_22 = step(_e929, _e930);
    }
    let _e932 = local_22;
    let _e933 = v_8;
    v_8 = (_e933 + _e932);
    let _e935 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e935);
    let _e937 = uv_5;
    let _e938 = offset_9;
    let _e940 = lo_4;
    let _e941 = hi_4;
    q_10 = clamp((_e937 + _e938), _e940, _e941);
    let _e943 = z_1;
    let _e944 = slope_1;
    let _e945 = offset_9;
    let _e947 = limit_1;
    let _e949 = limit_1;
    plane_8 = (_e943 + clamp(dot(_e944, _e945), -(_e947), _e949));
    let _e952 = (*i_5);
    let _e955 = q_10[0u];
    let _e957 = count_3;
    let _e960 = q_10[1u];
    let _e962 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e952) + _e955) / _e957), _e960), 0f);
    d_15 = _e962.x;
    let _e964 = lightEnters_1;
    if _e964 {
        let _e965 = plane_8;
        let _e966 = d_15;
        let _e968 = (*i_5);
        let _e971 = unnamed_1.cascadeDepths[_e968];
        param_135 = ((_e965 - _e966) * _e971);
        let _e973 = pastOccluder_u0028_f1_u003b((&param_135));
        local_23 = _e973;
    } else {
        let _e974 = plane_8;
        let _e975 = d_15;
        local_23 = step(_e974, _e975);
    }
    let _e977 = local_23;
    let _e978 = v_8;
    v_8 = (_e978 + _e977);
    let _e980 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e980);
    let _e982 = uv_5;
    let _e983 = offset_10;
    let _e985 = lo_4;
    let _e986 = hi_4;
    q_11 = clamp((_e982 + _e983), _e985, _e986);
    let _e988 = z_1;
    let _e989 = slope_1;
    let _e990 = offset_10;
    let _e992 = limit_1;
    let _e994 = limit_1;
    plane_9 = (_e988 + clamp(dot(_e989, _e990), -(_e992), _e994));
    let _e997 = (*i_5);
    let _e1000 = q_11[0u];
    let _e1002 = count_3;
    let _e1005 = q_11[1u];
    let _e1007 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e997) + _e1000) / _e1002), _e1005), 0f);
    d_16 = _e1007.x;
    let _e1009 = lightEnters_1;
    if _e1009 {
        let _e1010 = plane_9;
        let _e1011 = d_16;
        let _e1013 = (*i_5);
        let _e1016 = unnamed_1.cascadeDepths[_e1013];
        param_136 = ((_e1010 - _e1011) * _e1016);
        let _e1018 = pastOccluder_u0028_f1_u003b((&param_136));
        local_24 = _e1018;
    } else {
        let _e1019 = plane_9;
        let _e1020 = d_16;
        local_24 = step(_e1019, _e1020);
    }
    let _e1022 = local_24;
    let _e1023 = v_8;
    v_8 = (_e1023 + _e1022);
    let _e1025 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1025);
    let _e1027 = uv_5;
    let _e1028 = offset_11;
    let _e1030 = lo_4;
    let _e1031 = hi_4;
    q_12 = clamp((_e1027 + _e1028), _e1030, _e1031);
    let _e1033 = z_1;
    let _e1034 = slope_1;
    let _e1035 = offset_11;
    let _e1037 = limit_1;
    let _e1039 = limit_1;
    plane_10 = (_e1033 + clamp(dot(_e1034, _e1035), -(_e1037), _e1039));
    let _e1042 = (*i_5);
    let _e1045 = q_12[0u];
    let _e1047 = count_3;
    let _e1050 = q_12[1u];
    let _e1052 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1042) + _e1045) / _e1047), _e1050), 0f);
    d_17 = _e1052.x;
    let _e1054 = lightEnters_1;
    if _e1054 {
        let _e1055 = plane_10;
        let _e1056 = d_17;
        let _e1058 = (*i_5);
        let _e1061 = unnamed_1.cascadeDepths[_e1058];
        param_137 = ((_e1055 - _e1056) * _e1061);
        let _e1063 = pastOccluder_u0028_f1_u003b((&param_137));
        local_25 = _e1063;
    } else {
        let _e1064 = plane_10;
        let _e1065 = d_17;
        local_25 = step(_e1064, _e1065);
    }
    let _e1067 = local_25;
    let _e1068 = v_8;
    v_8 = (_e1068 + _e1067);
    let _e1070 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1070);
    let _e1072 = uv_5;
    let _e1073 = offset_12;
    let _e1075 = lo_4;
    let _e1076 = hi_4;
    q_13 = clamp((_e1072 + _e1073), _e1075, _e1076);
    let _e1078 = z_1;
    let _e1079 = slope_1;
    let _e1080 = offset_12;
    let _e1082 = limit_1;
    let _e1084 = limit_1;
    plane_11 = (_e1078 + clamp(dot(_e1079, _e1080), -(_e1082), _e1084));
    let _e1087 = (*i_5);
    let _e1090 = q_13[0u];
    let _e1092 = count_3;
    let _e1095 = q_13[1u];
    let _e1097 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1087) + _e1090) / _e1092), _e1095), 0f);
    d_18 = _e1097.x;
    let _e1099 = lightEnters_1;
    if _e1099 {
        let _e1100 = plane_11;
        let _e1101 = d_18;
        let _e1103 = (*i_5);
        let _e1106 = unnamed_1.cascadeDepths[_e1103];
        param_138 = ((_e1100 - _e1101) * _e1106);
        let _e1108 = pastOccluder_u0028_f1_u003b((&param_138));
        local_26 = _e1108;
    } else {
        let _e1109 = plane_11;
        let _e1110 = d_18;
        local_26 = step(_e1109, _e1110);
    }
    let _e1112 = local_26;
    let _e1113 = v_8;
    v_8 = (_e1113 + _e1112);
    let _e1115 = v_8;
    return (_e1115 / 12f);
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

    let _e351 = (*p_7);
    let _e353 = unnamed.camera;
    let _e357 = unnamed_1.cascadeView;
    depth = dot((_e351 - _e353.xyz), _e357.xyz);
    let _e362 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e362);
    let _e366 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e366;
    i_6 = 0i;
    loop {
        let _e367 = i_6;
        if (_e367 < 4i) {
            let _e369 = i_6;
            let _e370 = count_4;
            if (_e369 >= _e370) {
                break;
            }
            let _e372 = i_6;
            let _e375 = unnamed_1.cascadeSplits[_e372];
            split = _e375;
            let _e376 = depth;
            let _e377 = split;
            if (_e376 <= _e377) {
                let _e379 = i_6;
                param_139 = _e379;
                let _e380 = (*p_7);
                param_140 = _e380;
                let _e381 = (*n_12);
                param_141 = _e381;
                let _e382 = (*dpdx_1);
                param_142 = _e382;
                let _e383 = (*dpdy_1);
                param_143 = _e383;
                let _e384 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_139), (&param_140), (&param_141), (&param_142), (&param_143));
                v_9 = _e384;
                let _e385 = split;
                let _e386 = previous_1;
                let _e390 = unnamed_1.cascadeSettings[0u];
                band = ((_e385 - _e386) * _e390);
                let _e392 = band;
                if (_e392 > 0f) {
                    let _e394 = split;
                    let _e395 = band;
                    let _e397 = split;
                    let _e398 = depth;
                    local_27 = smoothstep((_e394 - _e395), _e397, _e398);
                } else {
                    local_27 = 0f;
                }
                let _e400 = local_27;
                f_5 = _e400;
                let _e401 = f_5;
                if (_e401 > 0f) {
                    let _e403 = v_9;
                    let _e404 = i_6;
                    let _e406 = count_4;
                    if ((_e404 + 1i) < _e406) {
                        let _e408 = i_6;
                        param_144 = (_e408 + 1i);
                        let _e410 = (*p_7);
                        param_145 = _e410;
                        let _e411 = (*n_12);
                        param_146 = _e411;
                        let _e412 = (*dpdx_1);
                        param_147 = _e412;
                        let _e413 = (*dpdy_1);
                        param_148 = _e413;
                        let _e414 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
                        local_28 = _e414;
                    } else {
                        local_28 = 1f;
                    }
                    let _e415 = local_28;
                    let _e416 = f_5;
                    v_9 = mix(_e403, _e415, _e416);
                }
                let _e418 = v_9;
                return _e418;
            }
            let _e419 = split;
            previous_1 = _e419;
            continue;
        } else {
            break;
        }
        continuing {
            let _e420 = i_6;
            i_6 = (_e420 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_6: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_19: f32;
    var local_29: f32;
    var param_149: f32;

    let _e333 = (*uv_6);
    let _e334 = textureSample(shadowMapTexture, shadowMapSampler, _e333);
    d_19 = _e334.x;
    let _e336 = entersSurface_u0028_();
    if _e336 {
        let _e337 = (*z_2);
        let _e338 = d_19;
        let _e340 = (*range_1);
        param_149 = ((_e337 - _e338) * _e340);
        let _e342 = pastOccluder_u0028_f1_u003b((&param_149));
        local_29 = _e342;
    } else {
        let _e343 = (*z_2);
        let _e344 = d_19;
        local_29 = step(_e343, _e344);
    }
    let _e346 = local_29;
    return _e346;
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

    let _e351 = (*p_8);
    let _e353 = (*p_8);
    edge_3 = min(_e351.xy, (vec2(1f) - _e353.xy));
    let _e359 = edge_3[0u];
    let _e361 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e359, _e361));
    let _e364 = fade_1;
    let _e365 = (_e364 == 0f);
    phi_519_ = _e365;
    if !(_e365) {
        let _e368 = (*p_8)[2u];
        phi_519_ = (_e368 < 0f);
    }
    let _e371 = phi_519_;
    phi_526_ = _e371;
    if !(_e371) {
        let _e374 = (*p_8)[2u];
        phi_526_ = (_e374 > 1f);
    }
    let _e377 = phi_526_;
    if _e377 {
        return 1f;
    }
    let _e378 = textureDimensions(shadowMapTexture, 0i);
    d_20 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e378)));
    let _e384 = (*p_8)[2u];
    z_3 = (_e384 - 0.00024f);
    range_2 = 0f;
    let _e389 = unnamed.drawLightProjection[0][2u];
    let _e393 = unnamed.drawLightProjection[1][2u];
    let _e397 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e389, _e393, _e397)), 0.000001f));
    let _e402 = z_3;
    param_150 = _e402;
    let _e403 = (*p_8);
    param_151 = _e403.xy;
    let _e405 = range_2;
    param_152 = _e405;
    let _e406 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_150), (&param_151), (&param_152));
    v_10 = _e406;
    let _e407 = d_20;
    a_3 = (_e407 * vec2<f32>(0.53f, 1.23f));
    let _e409 = d_20;
    b_1 = (_e409 * vec2<f32>(1.23f, -0.53f));
    let _e411 = (*p_8);
    let _e413 = a_3;
    let _e415 = z_3;
    param_153 = _e415;
    param_154 = (_e411.xy + _e413);
    let _e416 = range_2;
    param_155 = _e416;
    let _e417 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_153), (&param_154), (&param_155));
    let _e418 = (*p_8);
    let _e420 = a_3;
    let _e422 = z_3;
    param_156 = _e422;
    param_157 = (_e418.xy - _e420);
    let _e423 = range_2;
    param_158 = _e423;
    let _e424 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_156), (&param_157), (&param_158));
    let _e426 = v_10;
    v_10 = (_e426 + (_e417 + _e424));
    let _e428 = (*p_8);
    let _e430 = b_1;
    let _e432 = z_3;
    param_159 = _e432;
    param_160 = (_e428.xy + _e430);
    let _e433 = range_2;
    param_161 = _e433;
    let _e434 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_159), (&param_160), (&param_161));
    let _e435 = (*p_8);
    let _e437 = b_1;
    let _e439 = z_3;
    param_162 = _e439;
    param_163 = (_e435.xy - _e437);
    let _e440 = range_2;
    param_164 = _e440;
    let _e441 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_162), (&param_163), (&param_164));
    let _e443 = v_10;
    v_10 = (_e443 + (_e434 + _e441));
    let _e445 = v_10;
    let _e447 = fade_1;
    return mix(1f, (_e445 * 0.2f), _e447);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e329 = (*p_9);
    a_4 = fract((_e329.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e333 = a_4;
    let _e334 = a_4;
    let _e339 = a_4;
    a_4 = (_e339 + vec3(dot(_e333, (_e334.yzx + vec3(33.33f)))));
    let _e343 = a_4[0u];
    let _e345 = a_4[1u];
    let _e348 = a_4[2u];
    return fract(((_e343 + _e345) * _e348));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_165: vec2<f32>;
    var param_166: vec2<f32>;
    var param_167: vec2<f32>;
    var param_168: vec2<f32>;

    let _e334 = (*p_10);
    q_14 = floor(_e334);
    let _e336 = (*p_10);
    f_6 = fract(_e336);
    let _e338 = f_6;
    let _e339 = f_6;
    let _e341 = f_6;
    f_6 = ((_e338 * _e339) * (vec2(3f) - (_e341 * 2f)));
    let _e346 = q_14;
    param_165 = _e346;
    let _e347 = hash21_u0028_vf2_u003b((&param_165));
    let _e348 = q_14;
    param_166 = (_e348 + vec2<f32>(1f, 0f));
    let _e350 = hash21_u0028_vf2_u003b((&param_166));
    let _e352 = f_6[0u];
    let _e354 = q_14;
    param_167 = (_e354 + vec2<f32>(0f, 1f));
    let _e356 = hash21_u0028_vf2_u003b((&param_167));
    let _e357 = q_14;
    param_168 = (_e357 + vec2<f32>(1f, 1f));
    let _e359 = hash21_u0028_vf2_u003b((&param_168));
    let _e361 = f_6[0u];
    let _e364 = f_6[1u];
    return mix(mix(_e347, _e350, _e352), mix(_e356, _e359, _e361), _e364);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_13: f32;
    var param_169: vec2<f32>;
    var param_170: vec2<f32>;
    var param_171: vec2<f32>;

    let _e336 = (*xz);
    let _e337 = (*motion);
    let _e339 = (*time);
    let _e343 = (*motion)[2u];
    p_11 = ((_e336 - (_e337.xy * _e339)) / vec2(_e343));
    let _e346 = p_11;
    param_169 = _e346;
    let _e347 = noise2_u0028_vf2_u003b((&param_169));
    let _e349 = p_11;
    param_170 = ((_e349 * 2.03f) + vec2(7.1f));
    let _e353 = noise2_u0028_vf2_u003b((&param_170));
    let _e356 = p_11;
    param_171 = ((_e356 * 4.11f) + vec2(2.3f));
    let _e360 = noise2_u0028_vf2_u003b((&param_171));
    n_13 = (((0.5f * _e347) + (0.3f * _e353)) + (0.2f * _e360));
    let _e364 = (*layer_4)[2u];
    let _e368 = (*layer_4)[2u];
    let _e371 = n_13;
    return smoothstep(((1f - _e364) - 0.12f), ((1f - _e368) + 0.12f), _e371);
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
        let _e340 = (*layer_5)[1u];
        phi_2162_ = (_e340 <= 0f);
    }
    let _e343 = phi_2162_;
    phi_2169_ = _e343;
    if !(_e343) {
        let _e346 = (*motion_1)[3u];
        phi_2169_ = (_e346 <= 0f);
    }
    let _e349 = phi_2169_;
    phi_2176_ = _e349;
    if !(_e349) {
        let _e352 = (*l_4)[1u];
        phi_2176_ = (_e352 <= 0.01f);
    }
    let _e355 = phi_2176_;
    if _e355 {
        return 1f;
    }
    let _e357 = (*layer_5)[0u];
    let _e359 = (*layer_5)[1u];
    let _e363 = (*p_12)[1u];
    let _e366 = (*l_4)[1u];
    t_3 = (((_e357 + (0.5f * _e359)) - _e363) / _e366);
    let _e368 = t_3;
    if (_e368 <= 0f) {
        return 1f;
    }
    let _e370 = (*p_12);
    let _e372 = (*l_4);
    let _e374 = t_3;
    param_172 = (_e370.xz + (_e372.xz * _e374));
    let _e377 = (*time_1);
    param_173 = _e377;
    let _e378 = (*layer_5);
    param_174 = _e378;
    let _e379 = (*motion_1);
    param_175 = _e379;
    let _e380 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_172), (&param_173), (&param_174), (&param_175));
    let _e382 = (*layer_5)[3u];
    let _e385 = (*layer_5)[1u];
    let _e389 = (*l_4)[1u];
    depth_1 = ((((_e380 * _e382) * _e385) * 0.6f) / _e389);
    let _e391 = depth_1;
    let _e395 = (*motion_1)[3u];
    return mix(1f, exp(-(_e391)), _e395);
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

    let _e373 = unnamed.sun;
    param_176 = _e373.xyz;
    param_177 = vec3<f32>(0f, 0f, 0f);
    let _e375 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    l_5 = _e375;
    let _e376 = world;
    param_178 = _e376;
    let _e377 = l_5;
    param_179 = _e377;
    let _e380 = unnamed.camera[3u];
    param_180 = _e380;
    let _e382 = unnamed_1.cloudLayer;
    param_181 = _e382;
    let _e384 = unnamed_1.cloudMotion;
    param_182 = _e384;
    let _e385 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182));
    clouds = _e385;
    phi_2281_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e389 = unnamed_1.cascadeView[3u];
        phi_2281_ = (_e389 < 0.5f);
    }
    let _e392 = phi_2281_;
    if _e392 {
        let _e394 = unnamed.drawLightProjection;
        let _e395 = world;
        let _e396 = surfaceNormal;
        let _e398 = (_e395 + (_e396 * 0.022f));
        shadowCoord = (_e394 * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f)).xyz;
        let _e405 = shadowCoord;
        let _e409 = ((_e405.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e409.x;
        shadowCoord[1u] = _e409.y;
        let _e414 = entersSurface_u0028_();
        if _e414 {
            let _e416 = unnamed.drawLightProjection;
            let _e417 = world;
            let _e418 = shadowOffset;
            let _e419 = (_e417 + _e418);
            param_183 = (((_e416 * vec4<f32>(_e419.x, _e419.y, _e419.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e428 = visibility_u0028_vf3_u003b((&param_183));
            let _e429 = clouds;
            return (_e428 * _e429);
        }
        let _e431 = (*through);
        if (_e431 > 0f) {
            let _e433 = shadowCoord;
            let _e435 = unnamed.drawLightProjection;
            let _e436 = l_5;
            let _e437 = (*through);
            let _e438 = (_e436 * _e437);
            param_184 = (_e433 + ((_e435 * vec4<f32>(_e438.x, _e438.y, _e438.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e447 = visibility_u0028_vf3_u003b((&param_184));
            let _e448 = clouds;
            return (_e447 * _e448);
        }
        let _e450 = shadowCoord;
        param_185 = _e450;
        let _e451 = visibility_u0028_vf3_u003b((&param_185));
        let _e452 = clouds;
        return (_e451 * _e452);
    }
    let _e454 = (*n_14);
    let _e455 = l_5;
    if (dot(_e454, _e455) < 0f) {
        let _e458 = (*n_14);
        local_30 = -(_e458);
    } else {
        let _e460 = (*n_14);
        local_30 = _e460;
    }
    let _e461 = local_30;
    b_2 = _e461;
    let _e462 = entersSurface_u0028_();
    lightEnters_2 = _e462;
    let _e463 = lightEnters_2;
    if _e463 {
        let _e464 = world;
        let _e465 = shadowOffset;
        param_186 = (_e464 + _e465);
        let _e467 = l_5;
        param_187 = _e467;
        let _e468 = (*dpdx_2);
        param_188 = _e468;
        let _e469 = (*dpdy_2);
        param_189 = _e469;
        let _e470 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188), (&param_189));
        let _e471 = clouds;
        return (_e470 * _e471);
    }
    let _e473 = (*through);
    if (_e473 > 0f) {
        let _e475 = world;
        let _e476 = l_5;
        let _e477 = (*through);
        param_190 = (_e475 + (_e476 * _e477));
        let _e480 = b_2;
        param_191 = _e480;
        let _e481 = (*dpdx_2);
        param_192 = _e481;
        let _e482 = (*dpdy_2);
        param_193 = _e482;
        let _e483 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193));
        let _e484 = clouds;
        return (_e483 * _e484);
    }
    let _e486 = world;
    param_194 = _e486;
    let _e487 = b_2;
    param_195 = _e487;
    let _e488 = (*dpdx_2);
    param_196 = _e488;
    let _e489 = (*dpdy_2);
    param_197 = _e489;
    let _e490 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_194), (&param_195), (&param_196), (&param_197));
    let _e491 = clouds;
    return (_e490 * _e491);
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
        let _e343 = layer_6;
        if (_e343 < 2i) {
            let _e345 = (*xz_1);
            let _e347 = layer_6;
            let _e350 = layer_6;
            p_13 = ((_e345 * 3.1f) + vec2<f32>((f32(_e347) * 17.3f), (f32(_e350) * 7.9f)));
            let _e355 = p_13;
            cell_3 = floor(_e355);
            let _e357 = cell_3;
            let _e358 = layer_6;
            param_208 = (_e357 + vec2((f32(_e358) * 31f)));
            let _e363 = hash21_u0028_vf2_u003b((&param_208));
            seed = _e363;
            let _e364 = cell_3;
            let _e367 = seed;
            let _e368 = cell_3;
            param_209 = (_e368 + vec2(5.7f));
            let _e371 = hash21_u0028_vf2_u003b((&param_209));
            center_1 = ((_e364 + vec2(0.25f)) + (vec2<f32>(_e367, _e371) * 0.5f));
            let _e375 = (*time_2);
            let _e377 = seed;
            age = fract(((_e375 * 1.1f) + (_e377 * 7.3f)));
            let _e381 = p_13;
            let _e382 = center_1;
            d_21 = (_e381 - _e382);
            let _e384 = d_21;
            r_3 = length(_e384);
            let _e386 = r_3;
            let _e387 = age;
            ring = (_e386 - (_e387 * 0.45f));
            let _e390 = ring;
            let _e393 = ring;
            let _e395 = ring;
            let _e400 = age;
            wave = ((sin((_e390 * 42f)) * exp(((-(_e393) * _e395) * 160f))) * (1f - _e400));
            let _e403 = r_3;
            if (_e403 > 0.0001f) {
                let _e405 = d_21;
                let _e406 = r_3;
                let _e409 = wave;
                local_32 = ((_e405 / vec2(_e406)) * _e409);
            } else {
                local_32 = vec2<f32>(0f, 0f);
            }
            let _e411 = local_32;
            let _e412 = slope_2;
            slope_2 = (_e412 + _e411);
            continue;
        } else {
            break;
        }
        continuing {
            let _e414 = layer_6;
            layer_6 = (_e414 + 1i);
        }
    }
    let _e416 = slope_2;
    return (_e416 * 0.5f);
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

    let _e361 = world;
    param_210 = _e361;
    let _e362 = shelterCover_u0028_vf3_u003b((&param_210));
    boxes = _e362;
    let _e363 = boxes;
    let _e364 = world;
    param_211 = _e364;
    let _e365 = (*geometric);
    param_212 = _e365;
    param_213 = 0i;
    let _e366 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_211), (&param_212), (&param_213));
    cover_2 = max(_e363, _e366);
    let _e371 = unnamed_1.weatherData[0i][0u];
    let _e375 = unnamed_1.weatherData[1i][0u];
    let _e376 = cover_2;
    wet = mix(_e371, _e375, _e376);
    snow = 0f;
    let _e381 = unnamed_1.weatherData[0i][2u];
    let _e385 = unnamed_1.weatherData[1i][1u];
    if ((_e381 + _e385) > 0f) {
        let _e391 = unnamed_1.weatherData[0i][2u];
        let _e395 = unnamed_1.weatherData[1i][1u];
        let _e396 = boxes;
        let _e397 = world;
        param_214 = _e397;
        let _e398 = (*geometric);
        param_215 = _e398;
        param_216 = 1i;
        let _e399 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_214), (&param_215), (&param_216));
        snow = mix(_e391, _e395, max(_e396, _e399));
    }
    let _e405 = unnamed_1.weatherData[0i][1u];
    let _e406 = cover_2;
    puddles = (_e405 * (1f - _e406));
    let _e412 = unnamed_1.weatherData[20i][3u];
    let _e413 = cover_2;
    rings = (_e412 * (1f - _e413));
    let _e417 = (*geometric)[1u];
    up = clamp(_e417, 0f, 1f);
    let _e419 = world;
    let _e424 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e419.xz / vec2(max(_e424, 0.001f)));
    let _e428 = xz_2;
    param_217 = _e428;
    let _e429 = noise2_u0028_vf2_u003b((&param_217));
    let _e431 = xz_2;
    param_218 = ((_e431 * 2.7f) + vec2(3.1f));
    let _e435 = noise2_u0028_vf2_u003b((&param_218));
    let _e438 = xz_2;
    param_219 = ((_e438 * 7.3f) + vec2(1.7f));
    let _e442 = noise2_u0028_vf2_u003b((&param_219));
    pattern = (((0.62f * _e429) + (0.26f * _e435)) + (0.12f * _e442));
    let _e445 = wet;
    if (_e445 > 0f) {
        let _e447 = wet;
        let _e448 = up;
        let _e452 = pattern;
        w_1 = ((_e447 * (0.45f + (0.55f * _e448))) * (0.85f + (0.3f * _e452)));
        let _e456 = w_1;
        w_1 = clamp(_e456, 0f, 1f);
        let _e458 = w_1;
        let _e460 = (*metallic_3);
        let _e464 = (*base_6);
        (*base_6) = (_e464 * (1f - ((0.5f * _e458) * (1f - _e460))));
        let _e466 = (*roughness_7);
        let _e467 = (*roughness_7);
        let _e469 = w_1;
        (*roughness_7) = mix(_e466, min(_e467, 0.12f), _e469);
    }
    let _e471 = puddles;
    let _e473 = up;
    if ((_e471 > 0f) && (_e473 > 0.9f)) {
        let _e476 = puddles;
        let _e479 = puddles;
        let _e482 = pattern;
        let _e485 = up;
        water = (smoothstep(((1f - _e476) - 0.04f), ((1f - _e479) + 0.04f), (1f - _e482)) * smoothstep(0.9f, 0.97f, _e485));
        let _e488 = water;
        let _e490 = (*metallic_3);
        let _e494 = (*base_6);
        (*base_6) = (_e494 * (1f - ((0.35f * _e488) * (1f - _e490))));
        let _e496 = (*metallic_3);
        let _e497 = water;
        (*metallic_3) = mix(_e496, 0f, _e497);
        let _e499 = (*roughness_7);
        let _e500 = water;
        (*roughness_7) = mix(_e499, 0.02f, _e500);
        let _e502 = (*ao_2);
        let _e503 = water;
        (*ao_2) = mix(_e502, 1f, _e503);
        let _e505 = rings;
        if (_e505 > 0f) {
            let _e507 = rings;
            let _e508 = world;
            param_220 = _e508.xz;
            let _e512 = unnamed.camera[3u];
            param_221 = _e512;
            let _e513 = ripples_u0028_vf2_u003b_f1_u003b((&param_220), (&param_221));
            local_33 = (_e513 * _e507);
        } else {
            local_33 = vec2<f32>(0f, 0f);
        }
        let _e515 = local_33;
        slope_3 = _e515;
        let _e516 = (*n_15);
        let _e518 = slope_3[0u];
        let _e521 = slope_3[1u];
        let _e525 = water;
        (*n_15) = normalize(mix(_e516, normalize(vec3<f32>(-(_e518), 1f, -(_e521))), vec3(_e525)));
    }
    let _e529 = snow;
    if (_e529 > 0f) {
        let _e531 = up;
        level = smoothstep(0.1f, 0.7f, _e531);
        let _e533 = level;
        let _e534 = snow;
        let _e537 = snow;
        let _e540 = pattern;
        let _e543 = world;
        param_222 = (_e543.xz * 9.1f);
        let _e546 = noise2_u0028_vf2_u003b((&param_222));
        lying = (_e533 * smoothstep(((1f - _e534) - 0.1f), ((1f - _e537) + 0.1f), ((1f - (0.5f * _e540)) - (0.5f * _e546))));
        let _e551 = lying;
        snowCover = _e551;
        let _e552 = (*base_6);
        let _e553 = lying;
        (*base_6) = mix(_e552, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e553));
        let _e556 = (*metallic_3);
        let _e557 = lying;
        (*metallic_3) = mix(_e556, 0f, _e557);
        let _e559 = (*roughness_7);
        let _e560 = lying;
        (*roughness_7) = mix(_e559, 0.7f, _e560);
        let _e562 = (*ao_2);
        let _e563 = lying;
        (*ao_2) = mix(_e562, 1f, _e563);
        let _e565 = (*n_15);
        let _e566 = (*geometric);
        let _e567 = lying;
        (*n_15) = normalize(mix(_e565, _e566, vec3(_e567)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;

    let _e334 = coord;
    let _e335 = dpdx(_e334);
    uvX = _e335;
    let _e336 = coord;
    let _e337 = dpdy(_e336);
    uvY = _e337;
    let _e339 = uvX[0u];
    let _e341 = uvY[1u];
    let _e344 = uvX[1u];
    let _e346 = uvY[0u];
    det_1 = ((_e339 * _e341) - (_e344 * _e346));
    let _e349 = (*dpdy_3);
    let _e351 = uvX[0u];
    let _e353 = (*dpdx_3);
    let _e355 = uvY[0u];
    let _e358 = det_1;
    param_223 = (((_e349 * _e351) - (_e353 * _e355)) * select(1f, -1f, (_e358 < 0f)));
    param_224 = vec3<f32>(0f, 1f, 0f);
    let _e362 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    return _e362;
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

    let _e342 = world;
    let _e343 = dpdx(_e342);
    dx = _e343;
    let _e344 = world;
    let _e345 = dpdy(_e344);
    dy = _e345;
    let _e346 = coord;
    let _e347 = dpdx(_e346);
    uvX_1 = _e347;
    let _e348 = coord;
    let _e349 = dpdy(_e348);
    uvY_1 = _e349;
    let _e351 = uvX_1[0u];
    let _e353 = uvY_1[1u];
    let _e356 = uvX_1[1u];
    let _e358 = uvY_1[0u];
    det_2 = ((_e351 * _e353) - (_e356 * _e358));
    let _e361 = det_2;
    let _e362 = det_2;
    let _e364 = uvX_1;
    let _e365 = uvX_1;
    let _e368 = uvY_1;
    let _e369 = uvY_1;
    if ((_e361 * _e362) <= ((0.0000000001f * dot(_e364, _e365)) * dot(_e368, _e369))) {
        let _e373 = (*n_16);
        return _e373;
    }
    let _e374 = dx;
    let _e376 = uvY_1[1u];
    let _e378 = dy;
    let _e380 = uvX_1[1u];
    let _e383 = det_2;
    du = (((_e374 * _e376) - (_e378 * _e380)) * sign(_e383));
    let _e386 = dy;
    let _e388 = uvX_1[0u];
    let _e390 = dx;
    let _e392 = uvY_1[0u];
    let _e395 = det_2;
    dv = (((_e386 * _e388) - (_e390 * _e392)) * sign(_e395));
    let _e398 = du;
    let _e399 = (*n_16);
    let _e400 = (*n_16);
    let _e401 = du;
    tangent = (_e398 - (_e399 * dot(_e400, _e401)));
    let _e405 = tangent;
    let _e406 = tangent;
    let _e408 = du;
    let _e409 = du;
    if (dot(_e405, _e406) <= (0.0000000001f * dot(_e408, _e409))) {
        let _e413 = (*n_16);
        return _e413;
    }
    let _e414 = tangent;
    tangent = normalize(_e414);
    let _e416 = (*n_16);
    let _e417 = tangent;
    bitangent = cross(_e416, _e417);
    let _e419 = bitangent;
    let _e420 = dv;
    handedness = dot(_e419, _e420);
    let _e422 = handedness;
    let _e423 = handedness;
    let _e425 = dv;
    let _e426 = dv;
    if ((_e422 * _e423) <= (0.0000000001f * dot(_e425, _e426))) {
        let _e430 = (*n_16);
        return _e430;
    }
    let _e431 = (*sampleRGB);
    local_34 = ((_e431 * 2f) - vec3(1f));
    let _e437 = unnamed.emissionNormal[3u];
    let _e438 = local_34;
    let _e440 = (_e438.xy * _e437);
    local_34[0u] = _e440.x;
    local_34[1u] = _e440.y;
    let _e445 = tangent;
    let _e447 = local_34[0u];
    let _e449 = bitangent;
    let _e450 = handedness;
    let _e454 = local_34[1u];
    let _e457 = (*n_16);
    let _e459 = local_34[2u];
    param_225 = (((_e445 * _e447) + ((_e449 * sign(_e450)) * _e454)) + (_e457 * _e459));
    let _e462 = (*n_16);
    param_226 = _e462;
    let _e463 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
    return _e463;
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
    var shadowSpread_1: f32;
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
    var phi_6839_: bool;
    var phi_6895_: bool;
    var phi_7000_: bool;
    var phi_7008_: bool;
    var phi_7020_: bool;
    var phi_7035_: bool;

    let _e525 = unnamed.baseFactor;
    let _e526 = albedo;
    base_7 = (_e525 * _e526);
    let _e529 = unnamed.emissionNormal;
    emission = _e529.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e531 = surfaceNormal;
    param_227 = _e531;
    param_228 = vec3<f32>(0f, 1f, 0f);
    let _e532 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_227), (&param_228));
    n_17 = _e532;
    let _e533 = cardWorld_1;
    let _e534 = dpdx(_e533);
    dpdx_4 = _e534;
    let _e535 = cardWorld_1;
    let _e536 = dpdy(_e535);
    dpdy_4 = _e536;
    let _e538 = gl_FragCoord_1[2u];
    let _e539 = dpdx(_e538);
    let _e541 = gl_FragCoord_1[2u];
    let _e542 = dpdy(_e541);
    depthSlope_1 = vec2<f32>(_e539, _e542);
    let _e545 = metalRoughOcclusion[3u];
    if (_e545 > 0.5f) {
        let _e547 = mapRegion;
        tile_3 = (_e547.zw * 0.5f);
        let _e550 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e550)));
        let _e555 = mapRegion;
        let _e557 = coord;
        let _e558 = tile_3;
        let _e560 = edge_4;
        let _e561 = edge_4;
        let _e562 = tile_3;
        let _e563 = edge_4;
        uv_7 = (_e555.xy + clamp((_e557 * _e558), _e560, max(_e561, (_e562 - _e563))));
        let _e568 = uv_7;
        let _e569 = textureSample(atlasTexture, atlasSampler, _e568);
        colorMap = _e569;
        let _e570 = colorMap;
        param_229 = _e570.xyz;
        let _e572 = srgbToLinear_u0028_vf3_u003b((&param_229));
        let _e574 = colorMap[3u];
        let _e579 = base_7;
        base_7 = (_e579 * vec4<f32>(_e572.x, _e572.y, _e572.z, _e574));
        let _e581 = uv_7;
        let _e583 = tile_3[0u];
        let _e586 = textureSample(atlasTexture, atlasSampler, (_e581 + vec2<f32>(_e583, 0f)));
        let _e587 = n_17;
        param_230 = _e587;
        param_231 = _e586.xyz;
        let _e589 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_230), (&param_231));
        n_17 = _e589;
        let _e590 = uv_7;
        let _e592 = tile_3[1u];
        let _e595 = textureSample(atlasTexture, atlasSampler, (_e590 + vec2<f32>(0f, _e592)));
        orm = _e595.xyz;
        let _e597 = uv_7;
        let _e598 = tile_3;
        let _e600 = textureSample(atlasTexture, atlasSampler, (_e597 + _e598));
        param_232 = _e600.xyz;
        let _e602 = srgbToLinear_u0028_vf3_u003b((&param_232));
        let _e603 = emission;
        emission = (_e603 * _e602);
    }
    let _e605 = bakedMaterial;
    orm = _e605.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e609 = unnamed.drawFiber[3u];
    isStrand = (_e609 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e611 = isStrand;
    if _e611 {
        let _e614 = unnamed.drawFiber[3u];
        if (_e614 > 1.5f) {
            let _e616 = surfaceNormal;
            param_233 = _e616;
            param_234 = vec3<f32>(0f, 1f, 0f);
            let _e617 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_233), (&param_234));
            local_35 = _e617;
        } else {
            let _e618 = dpdx_4;
            param_235 = _e618;
            let _e619 = dpdy_4;
            param_236 = _e619;
            let _e620 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
            local_35 = _e620;
        }
        let _e621 = local_35;
        strand = _e621;
    }
    let _e623 = unnamed.drawScatter;
    scatter_2 = _e623.xyz;
    let _e626 = metalRoughOcclusion[0u];
    let _e628 = orm[2u];
    metallic_4 = clamp((_e626 * _e628), 0f, 1f);
    let _e632 = metalRoughOcclusion[1u];
    let _e634 = orm[1u];
    roughness_8 = clamp((_e632 * _e634), 0.045f, 1f);
    let _e638 = orm[0u];
    let _e640 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e638, _e640);
    let _e643 = unnamed.drawThin;
    thin = _e643.xyz;
    let _e646 = bakedMaterial[3u];
    let _e647 = thin;
    thin = (_e647 * _e646);
    let _e652 = unnamed_1.weatherData[1i][3u];
    let _e653 = (_e652 > 0f);
    phi_6839_ = _e653;
    if !(_e653) {
        let _e657 = unnamed_1.weatherData[0i];
        let _e660 = unnamed_1.weatherData[0i];
        let _e665 = unnamed_1.weatherData[1i][0u];
        let _e670 = unnamed_1.weatherData[1i][1u];
        phi_6839_ = (((dot(_e657, _e660) + _e665) + _e670) > 0f);
    }
    let _e674 = phi_6839_;
    weather = _e674;
    if NO_WEATHER {
        weather = false;
    }
    let _e675 = weather;
    if _e675 {
        let _e676 = base_7;
        b_3 = _e676.xyz;
        let _e678 = surfaceNormal;
        param_237 = _e678;
        param_238 = vec3<f32>(0f, 1f, 0f);
        let _e679 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
        let _e680 = b_3;
        param_239 = _e680;
        let _e681 = metallic_4;
        param_240 = _e681;
        let _e682 = roughness_8;
        param_241 = _e682;
        let _e683 = ao_3;
        param_242 = _e683;
        let _e684 = n_17;
        param_243 = _e684;
        param_244 = _e679;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
        let _e685 = param_239;
        b_3 = _e685;
        let _e686 = param_240;
        metallic_4 = _e686;
        let _e687 = param_241;
        roughness_8 = _e687;
        let _e688 = param_242;
        ao_3 = _e688;
        let _e689 = param_243;
        n_17 = _e689;
        let _e690 = b_3;
        base_7[0u] = _e690.x;
        base_7[1u] = _e690.y;
        base_7[2u] = _e690.z;
    }
    let _e697 = base_7;
    shadedBase = _e697.xyz;
    let _e699 = metallic_4;
    let _e701 = snowCover;
    let _e704 = scatter_2;
    scatter_2 = (_e704 * ((1f - _e699) * (1f - _e701)));
    let _e708 = unnamed.drawScatter[3u];
    let _e709 = (_e708 > 0f);
    phi_6895_ = _e709;
    if _e709 {
        let _e710 = scatter_2;
        phi_6895_ = any((_e710 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e714 = phi_6895_;
    isSoft = _e714;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e715 = surfaceNormal;
    param_245 = _e715;
    let _e716 = n_17;
    param_246 = _e716;
    let _e717 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_245), (&param_246));
    smoothNormal_1 = _e717;
    let _e718 = snowCover;
    if (_e718 > 0.5f) {
        isStrand = false;
    }
    let _e720 = isSoft;
    if _e720 {
        let _e723 = unnamed.drawScatter[3u];
        lightDepth = _e723;
        let _e724 = smoothNormal_1;
        let _e727 = unnamed.drawScatter[3u];
        shadowOffset = (_e724 * _e727);
    }
    let _e729 = isStrand;
    if _e729 {
        isSoft = false;
        let _e732 = unnamed.drawFiber[2u];
        lightDepth = _e732;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e733 = metallic_4;
    let _e735 = snowCover;
    let _e738 = thin;
    thin = (_e738 * ((1f - _e733) * (1f - _e735)));
    let _e740 = thin;
    translucent = any((_e740 > vec3<f32>(0f, 0f, 0f)));
    let _e743 = shadedBase;
    let _e744 = thin;
    let _e749 = shadedBase;
    shadedBase = (_e749 / max(vec3<f32>(1f, 1f, 1f), (_e743 * (vec3(1f) + _e744))));
    let _e751 = shadedBase;
    let _e752 = thin;
    farBase = (_e751 * _e752);
    let _e755 = unnamed.camera;
    let _e757 = world;
    param_247 = (_e755.xyz - _e757);
    let _e759 = n_17;
    param_248 = _e759;
    let _e760 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_247), (&param_248));
    v_11 = _e760;
    let _e762 = unnamed.sun;
    param_249 = _e762.xyz;
    param_250 = vec3<f32>(0f, 0f, 0f);
    let _e764 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_249), (&param_250));
    l_6 = _e764;
    let _e765 = isStrand;
    if _e765 {
        let _e768 = unnamed.drawFiber[3u];
        if (_e768 > 1.5f) {
            let _e770 = strand;
            let _e771 = v_11;
            param_251 = (_e770 + (_e771 * 0.5f));
            let _e774 = strand;
            param_252 = _e774;
            let _e775 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_36 = _e775;
        } else {
            let _e776 = v_11;
            let _e777 = strand;
            let _e778 = v_11;
            let _e779 = strand;
            param_253 = (_e776 - (_e777 * dot(_e778, _e779)));
            let _e783 = n_17;
            param_254 = _e783;
            let _e784 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
            local_36 = _e784;
        }
        let _e785 = local_36;
        n_17 = _e785;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7000_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e789 = unnamed_1.cascadeView[3u];
        phi_7000_ = (_e789 < 0.5f);
    }
    let _e792 = phi_7000_;
    phi_7008_ = _e792;
    if !(_e792) {
        let _e794 = n_17;
        let _e795 = l_6;
        phi_7008_ = (dot(_e794, _e795) > 0f);
    }
    let _e799 = phi_7008_;
    let _e800 = translucent;
    let _e802 = isSoft;
    let _e804 = isStrand;
    let _e805 = (((_e799 || _e800) || _e802) || _e804);
    phi_7020_ = _e805;
    if !(_e805) {
        let _e807 = debugView_u0028_();
        phi_7020_ = (_e807 == 9i);
    }
    let _e810 = phi_7020_;
    if _e810 {
        let _e811 = surfaceNormal;
        param_255 = _e811;
        let _e812 = n_17;
        param_256 = _e812;
        let _e813 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        let _e814 = translucent;
        phi_7035_ = _e814;
        if _e814 {
            let _e815 = n_17;
            let _e816 = l_6;
            phi_7035_ = (dot(_e815, _e816) < 0f);
        }
        let _e820 = phi_7035_;
        if _e820 {
            let _e823 = unnamed.drawThin[3u];
            local_37 = _e823;
        } else {
            local_37 = 0f;
        }
        param_257 = _e813;
        let _e824 = dpdx_4;
        param_258 = _e824;
        let _e825 = dpdy_4;
        param_259 = _e825;
        let _e826 = depthSlope_1;
        param_260 = _e826;
        let _e827 = local_37;
        param_261 = _e827;
        let _e828 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261));
        shadow_3 = _e828;
        let _e829 = shadow_3;
        if (_e829 > 0f) {
            let _e831 = isStrand;
            if _e831 {
                let _e832 = shadedBase;
                param_262 = _e832;
                let _e833 = roughness_8;
                param_263 = _e833;
                param_264 = 1f;
                let _e834 = strand;
                param_265 = _e834;
                let _e835 = v_11;
                param_266 = _e835;
                let _e836 = l_6;
                param_267 = _e836;
                let _e837 = shadow_3;
                param_268 = _e837;
                let _e838 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267), (&param_268));
                direct_1 = _e838;
            } else {
                let _e839 = isSoft;
                if _e839 {
                    let _e840 = shadedBase;
                    param_269 = _e840;
                    let _e841 = roughness_8;
                    param_270 = _e841;
                    param_271 = 1f;
                    let _e842 = scatter_2;
                    param_272 = _e842;
                    let _e843 = n_17;
                    param_273 = _e843;
                    let _e844 = smoothNormal_1;
                    param_274 = _e844;
                    let _e845 = v_11;
                    param_275 = _e845;
                    let _e846 = l_6;
                    param_276 = _e846;
                    let _e847 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276));
                    let _e848 = shadow_3;
                    param_277 = _e848;
                    let _e849 = scatter_2;
                    param_278 = _e849;
                    let _e850 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_277), (&param_278));
                    let _e851 = shadow_3;
                    direct_1 = (_e847 * (_e850 / vec3(_e851)));
                } else {
                    let _e855 = shadedBase;
                    param_279 = _e855;
                    let _e856 = metallic_4;
                    param_280 = _e856;
                    let _e857 = roughness_8;
                    param_281 = _e857;
                    param_282 = 1f;
                    let _e858 = n_17;
                    param_283 = _e858;
                    let _e859 = v_11;
                    param_284 = _e859;
                    let _e860 = l_6;
                    param_285 = _e860;
                    let _e861 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285));
                    direct_1 = _e861;
                }
            }
            let _e862 = translucent;
            if _e862 {
                let _e863 = farBase;
                let _e864 = n_17;
                let _e865 = l_6;
                let _e871 = direct_1;
                direct_1 = (_e871 + (_e863 * (0.96f * max(-(dot(_e864, _e865)), 0f))));
            }
            let _e875 = unnamed_1.skyLight[0i];
            let _e877 = shadow_3;
            let _e879 = direct_1;
            direct_1 = (_e879 * (_e875.xyz * _e877));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e884 = unnamed_1.localLights[0i][0u];
    clustered = (_e884 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e886 = clustered;
    if _e886 {
        let _e889 = unnamed_1.localLights[1i];
        grid_3 = _e889;
        let _e892 = unnamed_1.localLights[2i];
        slices = _e892;
        let _e893 = screenPosition;
        let _e896 = screenPosition[2u];
        ndc_5 = (_e893.xy / vec2(_e896));
        let _e899 = ndc_5;
        let _e903 = grid_3;
        let _e907 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e899 * 0.5f) + vec2(0.5f)) * _e903.xy)), vec2<f32>(0f, 0f), (_e907.xy - vec2(1f))));
        let _e913 = world;
        let _e915 = unnamed.camera;
        range_3 = length((_e913 - _e915.xyz));
        let _e919 = range_3;
        let _e921 = slices[0u];
        if (_e919 <= _e921) {
            local_38 = 0i;
        } else {
            let _e923 = range_3;
            let _e925 = slices[0u];
            let _e929 = slices[1u];
            local_38 = i32(floor((log((_e923 / _e925)) * _e929)));
        }
        let _e933 = local_38;
        slice = _e933;
        let _e934 = slice;
        let _e936 = grid_3[2u];
        if (_e934 < i32(_e936)) {
            let _e939 = slice;
            let _e941 = grid_3[1u];
            let _e945 = tile_4[1u];
            let _e948 = grid_3[0u];
            let _e952 = tile_4[0u];
            cluster = ((((_e939 * i32(_e941)) + _e945) * i32(_e948)) + _e952);
            let _e955 = grid_3[3u];
            let _e957 = cluster;
            param_286 = (i32(_e955) + (_e957 / 2i));
            let _e960 = lightTexel_u0028_i1_u003b((&param_286));
            ranges = _e960;
            let _e961 = cluster;
            if ((_e961 & 1i) == 0i) {
                let _e964 = ranges;
                local_39 = _e964.xy;
            } else {
                let _e966 = ranges;
                local_39 = _e966.zw;
            }
            let _e968 = local_39;
            entry = _e968;
            let _e970 = entry[0u];
            first_2 = i32(_e970);
            let _e973 = entry[1u];
            count_5 = i32(_e973);
        }
    }
    k_2 = 0i;
    loop {
        let _e975 = k_2;
        let _e976 = count_5;
        if (_e975 < _e976) {
            let _e978 = first_2;
            let _e979 = k_2;
            item = (_e978 + _e979);
            let _e984 = unnamed_1.localLights[2i][2u];
            let _e986 = item;
            param_287 = (i32(_e984) + (_e986 / 4i));
            let _e989 = lightTexel_u0028_i1_u003b((&param_287));
            let _e990 = item;
            let _e991 = (_e990 & 3i);
            i_7 = i32(select(select(select(_e989[0i], _e989[1i], (1i == _e991)), _e989[2i], (2i == _e991)), _e989[3i], (3i == _e991)));
            let _e1007 = i_7;
            offset_13 = (4i * _e1007);
            let _e1009 = offset_13;
            param_288 = _e1009;
            let _e1010 = lightTexel_u0028_i1_u003b((&param_288));
            source = _e1010;
            let _e1011 = offset_13;
            param_289 = (_e1011 + 1i);
            let _e1013 = lightTexel_u0028_i1_u003b((&param_289));
            intensity_1 = _e1013;
            let _e1014 = intensity_1;
            if !(any((_e1014.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1019 = source;
            let _e1021 = world;
            delta = (_e1019.xyz - _e1021);
            let _e1023 = delta;
            let _e1024 = delta;
            d2_ = dot(_e1023, _e1024);
            let _e1027 = source[3u];
            let _e1029 = source[3u];
            r2_ = (_e1027 * _e1029);
            let _e1031 = d2_;
            let _e1033 = d2_;
            let _e1034 = r2_;
            if ((_e1031 <= 0.00000000000000000001f) || (_e1033 >= _e1034)) {
                continue;
            }
            let _e1037 = delta;
            let _e1038 = d2_;
            toward = (_e1037 * inverseSqrt(_e1038));
            let _e1041 = n_17;
            let _e1042 = toward;
            let _e1045 = translucent;
            let _e1048 = isSoft;
            let _e1051 = isStrand;
            if ((((dot(_e1041, _e1042) <= 0f) && !(_e1045)) && !(_e1048)) && !(_e1051)) {
                continue;
            }
            let _e1054 = d2_;
            let _e1055 = r2_;
            ratio = (_e1054 / _e1055);
            let _e1057 = ratio;
            let _e1058 = ratio;
            cutoff = max(0f, (1f - (_e1057 * _e1058)));
            let _e1062 = cutoff;
            let _e1063 = cutoff;
            let _e1065 = d2_;
            attenuation = ((_e1062 * _e1063) / max(_e1065, 0.0001f));
            let _e1069 = intensity_1[3u];
            spot_1 = (_e1069 > 0.5f);
            let _e1071 = offset_13;
            param_290 = (_e1071 + 2i);
            let _e1073 = lightTexel_u0028_i1_u003b((&param_290));
            cone = _e1073;
            let _e1074 = offset_13;
            param_291 = (_e1074 + 3i);
            let _e1076 = lightTexel_u0028_i1_u003b((&param_291));
            settings_1 = _e1076;
            shadowSpread_1 = 1f;
            let _e1077 = spot_1;
            if _e1077 {
                let _e1078 = cone;
                let _e1080 = toward;
                angle = dot(_e1078.xyz, -(_e1080));
                let _e1083 = angle;
                let _e1085 = cone[3u];
                if (_e1083 <= _e1085) {
                    continue;
                }
                let _e1088 = settings_1[0u];
                let _e1090 = cone[3u];
                if (_e1088 > _e1090) {
                    let _e1093 = cone[3u];
                    let _e1095 = settings_1[0u];
                    let _e1096 = angle;
                    let _e1098 = attenuation;
                    attenuation = (_e1098 * smoothstep(_e1093, _e1095, _e1096));
                }
                let _e1101 = cone[3u];
                let _e1103 = cone[3u];
                let _e1109 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1101 * _e1103)))) / max(0.001f, _e1109));
                let _e1112 = shadowSpread_1;
                if (_e1112 > 1f) {
                    let _e1114 = shadowSpread_1;
                    let _e1115 = angle;
                    shadowSpread_1 = max(1f, (_e1114 * _e1115));
                }
            }
            seen_1 = 1f;
            let _e1119 = settings_1[1u];
            if (_e1119 > 0.5f) {
                let _e1121 = d2_;
                let _e1124 = settings_1[1u];
                param_292 = _e1124;
                let _e1125 = spot_1;
                param_293 = _e1125;
                let _e1126 = source;
                param_294 = _e1126.xyz;
                let _e1128 = toward;
                param_295 = _e1128;
                param_296 = sqrt(_e1121);
                let _e1129 = shadowSpread_1;
                param_297 = _e1129;
                let _e1130 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297));
                seen_1 = _e1130;
            }
            let _e1131 = seen_1;
            let _e1132 = attenuation;
            attenuation = (_e1132 * _e1131);
            let _e1134 = isStrand;
            if _e1134 {
                let _e1135 = shadedBase;
                param_298 = _e1135;
                let _e1136 = roughness_8;
                param_299 = _e1136;
                let _e1138 = settings_1[3u];
                param_300 = _e1138;
                let _e1139 = strand;
                param_301 = _e1139;
                let _e1140 = v_11;
                param_302 = _e1140;
                let _e1141 = toward;
                param_303 = _e1141;
                let _e1142 = seen_1;
                param_304 = _e1142;
                let _e1143 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303), (&param_304));
                reflected = _e1143;
            } else {
                let _e1144 = isSoft;
                if _e1144 {
                    let _e1145 = shadedBase;
                    param_305 = _e1145;
                    let _e1146 = roughness_8;
                    param_306 = _e1146;
                    let _e1148 = settings_1[3u];
                    param_307 = _e1148;
                    let _e1149 = scatter_2;
                    param_308 = _e1149;
                    let _e1150 = n_17;
                    param_309 = _e1150;
                    let _e1151 = smoothNormal_1;
                    param_310 = _e1151;
                    let _e1152 = v_11;
                    param_311 = _e1152;
                    let _e1153 = toward;
                    param_312 = _e1153;
                    let _e1154 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310), (&param_311), (&param_312));
                    let _e1155 = seen_1;
                    param_313 = _e1155;
                    let _e1156 = scatter_2;
                    param_314 = _e1156;
                    let _e1157 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_313), (&param_314));
                    let _e1158 = seen_1;
                    reflected = (_e1154 * (_e1157 / vec3(max(_e1158, 0.00001f))));
                } else {
                    let _e1163 = shadedBase;
                    param_315 = _e1163;
                    let _e1164 = metallic_4;
                    param_316 = _e1164;
                    let _e1165 = roughness_8;
                    param_317 = _e1165;
                    let _e1167 = settings_1[3u];
                    param_318 = _e1167;
                    let _e1168 = n_17;
                    param_319 = _e1168;
                    let _e1169 = v_11;
                    param_320 = _e1169;
                    let _e1170 = toward;
                    param_321 = _e1170;
                    let _e1171 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321));
                    reflected = _e1171;
                }
            }
            let _e1172 = translucent;
            if _e1172 {
                let _e1173 = farBase;
                let _e1174 = n_17;
                let _e1175 = toward;
                let _e1181 = reflected;
                reflected = (_e1181 + (_e1173 * (0.96f * max(-(dot(_e1174, _e1175)), 0f))));
            }
            let _e1183 = reflected;
            let _e1184 = intensity_1;
            let _e1187 = attenuation;
            let _e1190 = direct_1;
            direct_1 = (_e1190 + ((_e1183 * _e1184.xyz) * (_e1187 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1192 = k_2;
            k_2 = (_e1192 + 1i);
        }
    }
    let _e1194 = isStrand;
    if _e1194 {
        let _e1195 = roughness_8;
        local_40 = max(_e1195, 0.8f);
    } else {
        let _e1197 = roughness_8;
        local_40 = _e1197;
    }
    let _e1198 = shadedBase;
    param_322 = _e1198;
    let _e1199 = metallic_4;
    param_323 = _e1199;
    let _e1200 = local_40;
    param_324 = _e1200;
    let _e1201 = ao_3;
    param_325 = _e1201;
    let _e1202 = n_17;
    param_326 = _e1202;
    let _e1203 = v_11;
    param_327 = _e1203;
    let _e1204 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328));
    let _e1205 = param_328;
    reflection_2 = _e1205;
    ambient_1 = _e1204;
    let _e1206 = translucent;
    if _e1206 {
        let _e1207 = n_17;
        let _e1209 = farBase;
        param_329 = _e1209;
        param_330 = 0f;
        param_331 = 1f;
        let _e1210 = ao_3;
        param_332 = _e1210;
        param_333 = -(_e1207);
        let _e1211 = v_11;
        param_334 = _e1211;
        let _e1212 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335));
        let _e1213 = param_335;
        mirrored = _e1213;
        behind_1 = _e1212;
        let _e1214 = behind_1;
        let _e1215 = mirrored;
        let _e1217 = ambient_1;
        ambient_1 = (_e1217 + (_e1214 - _e1215));
    }
    let _e1219 = shadedBase;
    param_336 = _e1219;
    let _e1220 = metallic_4;
    param_337 = _e1220;
    let _e1221 = ao_3;
    param_338 = _e1221;
    let _e1222 = n_17;
    param_339 = _e1222;
    let _e1223 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_336), (&param_337), (&param_338), (&param_339));
    flash_1 = _e1223;
    let _e1224 = debugView_u0028_();
    view_1 = _e1224;
    let _e1225 = view_1;
    if (_e1225 != 0i) {
        let _e1227 = direct_1;
        let _e1228 = flash_1;
        let _e1232 = unnamed.sun[3u];
        let _e1234 = ambient_1;
        let _e1235 = reflection_2;
        let _e1239 = unnamed.sun[3u];
        let _e1241 = reflection_2;
        let _e1244 = unnamed.sun[3u];
        let _e1246 = view_1;
        param_340 = _e1246;
        let _e1247 = base_7;
        param_341 = _e1247.xyz;
        let _e1249 = n_17;
        param_342 = _e1249;
        let _e1250 = roughness_8;
        param_343 = _e1250;
        param_344 = ((_e1227 + _e1228) * _e1232);
        param_345 = ((_e1234 - _e1235) * _e1239);
        param_346 = (_e1241 * _e1244);
        let _e1251 = shadow_3;
        param_347 = _e1251;
        let _e1252 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
        return _e1252;
    }
    let _e1253 = flash_1;
    let _e1254 = ambient_1;
    ambient_1 = (_e1254 + _e1253);
    let _e1256 = direct_1;
    let _e1257 = ambient_1;
    let _e1259 = emission;
    param_348 = ((_e1256 + _e1257) + _e1259);
    let _e1261 = applyHaze_u0028_vf3_u003b((&param_348));
    let _e1264 = unnamed.sun[3u];
    radiance = (_e1261 * _e1264);
    let _e1267 = surfaceMode[1u];
    if (_e1267 > 0.5f) {
        let _e1269 = radiance;
        let _e1272 = clamp(_e1269, vec3(0f), vec3(65504f));
        let _e1274 = base_7[3u];
        return vec4<f32>(_e1272.x, _e1272.y, _e1272.z, _e1274);
    }
    let _e1279 = radiance;
    param_349 = _e1279;
    let _e1280 = linearToSrgb_u0028_vf3_u003b((&param_349));
    let _e1282 = base_7[3u];
    return vec4<f32>(_e1280.x, _e1280.y, _e1280.z, _e1282);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_6: u32;

    let _e330 = (*p_14);
    let _e333 = unnamed.impostorTile[0u];
    let _e337 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e330 * _e333) / vec3((6f * _e337))))) + vec3(512i));
    let _e346 = cell_4[0u];
    let _e350 = cell_4[1u];
    let _e355 = cell_4[2u];
    h_6 = (((bitcast<u32>(_e346) * 2654435761u) ^ (bitcast<u32>(_e350) * 2246822519u)) ^ (bitcast<u32>(_e355) * 3266489917u));
    let _e359 = h_6;
    let _e360 = h_6;
    h_6 = ((_e359 ^ (_e360 >> u32(15i))) * 2146121005u);
    let _e365 = h_6;
    let _e366 = h_6;
    h_6 = ((_e365 ^ (_e366 >> u32(14i))) * 2221713035u);
    let _e371 = h_6;
    let _e372 = h_6;
    return (f32(((_e371 ^ (_e372 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_6: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e331 = (*lod);
    let _e336 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e331)))) / _e336.xy);
    let _e340 = (*cell_5);
    let _e341 = (*at_6);
    let _e342 = inset;
    let _e343 = inset;
    let _e350 = unnamed.impostorShape[1u];
    let _e353 = unnamed.impostorShape[2u];
    let _e356 = unnamed.impostorTile[3u];
    return ((_e340 + clamp(_e341, _e342, (vec2(1f) - _e343))) / vec2<f32>(_e350, (_e353 * (1f + _e356))));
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
    var phi_8032_: bool;
    var phi_8066_: bool;
    var phi_8072_: bool;
    var phi_8090_: bool;
    var phi_8100_: bool;

    let _e366 = (*view_2)[3u];
    if (_e366 <= 0f) {
        return;
    }
    let _e368 = (*view_2);
    d_22 = _e368.xyz;
    let _e371 = d_22[2u];
    let _e373 = d_22[0u];
    right = normalize(vec3<f32>(_e371, 0f, -(_e373)));
    let _e377 = d_22;
    let _e378 = right;
    up_1 = cross(_e377, _e378);
    let _e380 = d_22;
    level_1 = length(_e380.xz);
    let _e385 = unnamed.impostorCenter[3u];
    wide = _e385;
    let _e388 = unnamed.impostorShape[0u];
    tall = _e388;
    let _e389 = wide;
    let _e390 = tall;
    let _e391 = level_1;
    let _e393 = wide;
    let _e395 = d_22[1u];
    size_5 = vec2<f32>(_e389, ((_e390 * _e391) + (_e393 * _e395)));
    let _e399 = wide;
    let _e400 = level_1;
    let _e402 = tall;
    let _e404 = d_22[1u];
    deep = ((_e399 * _e400) + (_e402 * _e404));
    let _e407 = (*toward_1);
    let _e408 = d_22;
    lean = max(dot(_e407, _e408), 0.3f);
    let _e411 = cardPoint_1;
    let _e412 = right;
    let _e414 = cardPoint_1;
    let _e415 = up_1;
    at_7 = vec2<f32>(dot(_e411, _e412), dot(_e414, _e415));
    let _e418 = (*toward_1);
    let _e419 = right;
    let _e421 = (*toward_1);
    let _e422 = up_1;
    along_1 = vec2<f32>(dot(_e418, _e419), dot(_e421, _e422));
    let _e425 = at_7;
    let _e427 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e425) / _e427));
    let _e430 = uv_8;
    param_350 = _e430;
    let _e431 = (*cell_6);
    param_351 = _e431;
    let _e432 = (*lod_1);
    param_352 = _e432;
    let _e433 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_350), (&param_351), (&param_352));
    let _e434 = (*lod_1);
    let _e435 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e433, _e434);
    depth_2 = ((_e435.z * 2f) - 1f);
    let _e439 = depth_2;
    let _e440 = deep;
    let _e442 = cardPoint_1;
    let _e443 = d_22;
    let _e446 = lean;
    reach_2 = (((_e439 * _e440) - dot(_e442, _e443)) / _e446);
    let _e448 = at_7;
    let _e449 = along_1;
    let _e450 = reach_2;
    let _e454 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e448 + (_e449 * _e450))) / _e454));
    let _e457 = uv_8;
    let _e459 = any((_e457 < vec2<f32>(0f, 0f)));
    phi_8032_ = _e459;
    if !(_e459) {
        let _e461 = uv_8;
        phi_8032_ = any((_e461 > vec2<f32>(1f, 1f)));
    }
    let _e465 = phi_8032_;
    if _e465 {
        return;
    }
    let _e466 = uv_8;
    place_1 = _e466;
    let _e467 = uv_8;
    param_353 = _e467;
    let _e468 = (*cell_6);
    param_354 = _e468;
    let _e469 = (*lod_1);
    param_355 = _e469;
    let _e470 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_353), (&param_354), (&param_355));
    uv_8 = _e470;
    let _e471 = uv_8;
    let _e472 = (*lod_1);
    let _e473 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e471, _e472);
    base_8 = _e473;
    order = 0f;
    let _e475 = cardAutumn_1[3u];
    let _e476 = (_e475 < 1f);
    phi_8066_ = _e476;
    if !(_e476) {
        let _e479 = viewColumns_1[3u];
        phi_8066_ = (_e479 > 0f);
    }
    let _e482 = phi_8066_;
    phi_8072_ = _e482;
    if _e482 {
        let _e484 = base_8[3u];
        phi_8072_ = (_e484 > 0f);
    }
    let _e487 = phi_8072_;
    if _e487 {
        let _e488 = cardPoint_1;
        let _e489 = (*toward_1);
        let _e490 = reach_2;
        param_356 = (_e488 + (_e489 * _e490));
        let _e493 = impostorOrder_u0028_vf3_u003b((&param_356));
        order = _e493;
    }
    let _e495 = cardAutumn_1[3u];
    let _e496 = (_e495 < 1f);
    phi_8090_ = _e496;
    if _e496 {
        let _e498 = base_8[3u];
        phi_8090_ = (_e498 > 0f);
    }
    let _e501 = phi_8090_;
    phi_8100_ = _e501;
    if _e501 {
        let _e502 = order;
        let _e506 = cardAutumn_1[3u];
        phi_8100_ = (((_e502 * 0.998f) + 0.001f) >= _e506);
    }
    let _e509 = phi_8100_;
    if _e509 {
        let _e510 = (*cell_6);
        let _e513 = unnamed.impostorShape[2u];
        let _e516 = place_1;
        param_357 = _e516;
        param_358 = (_e510 + vec2<f32>(0f, _e513));
        let _e517 = (*lod_1);
        param_359 = _e517;
        let _e518 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_357), (&param_358), (&param_359));
        uv_8 = _e518;
        let _e519 = uv_8;
        let _e520 = (*lod_1);
        let _e521 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e519, _e520);
        base_8 = _e521;
    }
    let _e523 = (*view_2)[3u];
    let _e525 = base_8[3u];
    weight_1 = (_e523 * _e525);
    let _e527 = weight_1;
    if (_e527 <= 0f) {
        return;
    }
    let _e529 = weight_1;
    let _e531 = (*sum).alpha;
    (*sum).alpha = (_e531 + _e529);
    let _e534 = uv_8;
    let _e535 = (*lod_1);
    let _e536 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e534, _e535);
    shape_1 = _e536;
    let _e537 = shape_1;
    tilt = ((_e537.xy * 2f) - vec2(1f));
    let _e542 = uv_8;
    let _e543 = (*lod_1);
    let _e546 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e542, max((_e543 - 1f), 0f));
    rough = _e546;
    let _e548 = viewColumns_1[3u];
    let _e550 = viewRows_1[3u];
    if ((_e548 + _e550) > 0f) {
        let _e554 = viewColumns_1[3u];
        let _e556 = order;
        turned = clamp(((_e554 * 1.6f) - (0.6f * (1f - _e556))), 0f, 1f);
        let _e562 = viewRows_1[3u];
        let _e565 = cardAutumn_1;
        let _e567 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e562)), _e565.xyz, vec3(_e567));
        let _e570 = leaf;
        let _e572 = rough[3u];
        let _e575 = base_8;
        let _e577 = (_e575.xyz * mix(vec3<f32>(1f, 1f, 1f), _e570, vec3(_e572)));
        base_8[0u] = _e577.x;
        base_8[1u] = _e577.y;
        base_8[2u] = _e577.z;
    }
    let _e584 = weight_1;
    let _e585 = base_8;
    let _e589 = (*sum).color;
    (*sum).color = (_e589 + (_e585.xyz * _e584));
    let _e592 = weight_1;
    let _e593 = right;
    let _e595 = tilt[0u];
    let _e597 = up_1;
    let _e599 = tilt[1u];
    let _e602 = d_22;
    let _e603 = tilt;
    let _e604 = tilt;
    let _e613 = (*sum).normal;
    (*sum).normal = (_e613 + ((((_e593 * _e595) + (_e597 * _e599)) + (_e602 * sqrt(max(0f, (1f - dot(_e603, _e604)))))) * _e592));
    let _e616 = weight_1;
    let _e617 = rough;
    let _e618 = _e617.xyz;
    let _e620 = shape_1[3u];
    let _e627 = (*sum).material;
    (*sum).material = (_e627 + (vec4<f32>(_e618.x, _e618.y, _e618.z, _e620) * _e616));
    let _e630 = weight_1;
    let _e631 = reach_2;
    let _e634 = (*sum).reach;
    (*sum).reach = (_e634 + (_e630 * _e631));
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

    let _e354 = unnamed.impostorTile;
    let _e359 = unnamed.impostorCenter[3u];
    let _e362 = unnamed.impostorShape[0u];
    texels = ((_e354.xy * 0.5f) / vec2<f32>(_e359, _e362));
    let _e365 = cardPoint_1;
    let _e366 = dpdx(_e365);
    dx_1 = _e366;
    let _e367 = cardPoint_1;
    let _e368 = dpdy(_e367);
    dy_1 = _e368;
    let _e369 = dx_1;
    let _e370 = dx_1;
    let _e372 = dy_1;
    let _e373 = dy_1;
    let _e380 = texels[0u];
    let _e382 = texels[1u];
    let _e389 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e369, _e370), dot(_e372, _e373)), 0.000000000001f))) + log2(max(_e380, _e382))) - 0.5f), 0f, _e389);
    let _e391 = cardEye_1;
    let _e392 = cardPoint_1;
    toward_2 = normalize((_e391 - _e392));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e396 = viewColumns_1[0u];
    let _e398 = viewRows_1[0u];
    let _e400 = view0_1;
    param_360 = _e400;
    param_361 = vec2<f32>(_e396, _e398);
    let _e401 = toward_2;
    param_362 = _e401;
    let _e402 = lod_2;
    param_363 = _e402;
    let _e403 = sum_1;
    param_364 = _e403;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
    let _e404 = param_364;
    sum_1 = _e404;
    let _e406 = sum_1.alpha;
    let _e408 = view1_1[3u];
    let _e411 = view2_1[3u];
    if (((_e406 + _e408) + _e411) >= 0.49f) {
        let _e415 = viewColumns_1[1u];
        let _e417 = viewRows_1[1u];
        let _e419 = view1_1;
        param_365 = _e419;
        param_366 = vec2<f32>(_e415, _e417);
        let _e420 = toward_2;
        param_367 = _e420;
        let _e421 = lod_2;
        param_368 = _e421;
        let _e422 = sum_1;
        param_369 = _e422;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_365), (&param_366), (&param_367), (&param_368), (&param_369));
        let _e423 = param_369;
        sum_1 = _e423;
    }
    let _e425 = sum_1.alpha;
    let _e427 = view2_1[3u];
    if ((_e425 + _e427) >= 0.49f) {
        let _e431 = viewColumns_1[2u];
        let _e433 = viewRows_1[2u];
        let _e435 = view2_1;
        param_370 = _e435;
        param_371 = vec2<f32>(_e431, _e433);
        let _e436 = toward_2;
        param_372 = _e436;
        let _e437 = lod_2;
        param_373 = _e437;
        let _e438 = sum_1;
        param_374 = _e438;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_370), (&param_371), (&param_372), (&param_373), (&param_374));
        let _e439 = param_374;
        sum_1 = _e439;
    }
    let _e441 = sum_1.alpha;
    share_1 = (1f / max(_e441, 0.001f));
    let _e445 = sum_1.color;
    let _e446 = share_1;
    (*color) = (_e445 * _e446);
    let _e449 = sum_1.normal;
    (*normal_1) = _e449;
    let _e451 = sum_1.material;
    let _e452 = share_1;
    (*material) = (_e451 * _e452);
    let _e454 = cardPoint_1;
    let _e455 = toward_2;
    let _e457 = sum_1.reach;
    let _e458 = share_1;
    (*point) = (_e454 + (_e455 * (_e457 * _e458)));
    let _e463 = sum_1.alpha;
    return _e463;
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
    let _e337 = gl_FragCoord_1;
    let _e340 = unnamed.pixelToNdc;
    let _e344 = unnamed.pixelToNdc;
    let _e346 = ((_e337.xy * _e340.xy) + _e344.zw);
    let _e349 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e346.x, _e346.y, 1f, _e349);
    let _e354 = unnamed.drawMaterial;
    surfaceMode = _e354;
    let _e356 = unnamed.drawFactors;
    metalRoughOcclusion = _e356;
    let _e358 = unnamed.drawRegion;
    mapRegion = _e358;
    let _e359 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_375), (&param_376), (&param_377), (&param_378));
    let _e360 = param_375;
    albedo[0u] = _e360.x;
    albedo[1u] = _e360.y;
    albedo[2u] = _e360.z;
    let _e367 = param_376;
    facing_3 = _e367;
    let _e368 = param_377;
    bakedMaterial = _e368;
    let _e369 = param_378;
    local_41 = _e369;
    if (_e359 < 0.49f) {
        discard;
    }
    let _e371 = albedo;
    let _e373 = instanceTint_1;
    let _e374 = (_e371.xyz * _e373);
    albedo = vec4<f32>(_e374.x, _e374.y, _e374.z, 1f);
    let _e379 = turn0_1;
    let _e380 = _e379.xyz;
    let _e381 = turn1_1;
    let _e382 = _e381.xyz;
    let _e383 = turn2_1;
    let _e384 = _e383.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e380.x, _e380.y, _e380.z), vec3<f32>(_e382.x, _e382.y, _e382.z), vec3<f32>(_e384.x, _e384.y, _e384.z));
    let _e399 = turn0_1[3u];
    let _e401 = turn1_1[3u];
    let _e403 = turn2_1[3u];
    let _e405 = turn;
    let _e407 = unnamed.impostorCenter;
    let _e409 = local_41;
    let _e413 = swayed_1;
    world = ((vec3<f32>(_e399, _e401, _e403) + (_e405 * (_e407.xyz + _e409))) + _e413);
    let _e416 = turn[0];
    let _e418 = turn[0];
    let _e421 = turn[1];
    let _e423 = turn[1];
    let _e426 = turn[2];
    let _e428 = turn[2];
    lengths = vec3<f32>(dot(_e416, _e418), dot(_e421, _e423), dot(_e426, _e428));
    let _e431 = turn;
    let _e432 = facing_3;
    let _e433 = lengths;
    param_379 = (_e431 * (_e432 / max(_e433, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_380 = vec3<f32>(0f, 1f, 0f);
    let _e437 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_379), (&param_380));
    surfaceNormal = _e437;
    let _e438 = physicalColor_u0028_();
    pixel = _e438;
    let _e439 = debugView_u0028_();
    if (_e439 == 0i) {
        let _e441 = softEdge_u0028_();
        let _e443 = pixel[3u];
        pixel[3u] = (_e443 * _e441);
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

    let _e360 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e360;
    let _e361 = reach_3;
    let _e363 = (NO_CONTACT_SHADOWS || (_e361 <= 0f));
    phi_1676_ = _e363;
    if !(_e363) {
        let _e365 = (*n_18);
        let _e366 = (*l_7);
        phi_1676_ = (dot(_e365, _e366) <= 0f);
    }
    let _e370 = phi_1676_;
    if _e370 {
        return 1f;
    }
    let _e371 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e371));
    let _e375 = unnamed_1.cameraViewProjection;
    let _e376 = (*p_15);
    origin_2 = (_e375 * vec4<f32>(_e376.x, _e376.y, _e376.z, 1f));
    let _e383 = unnamed_1.cameraViewProjection;
    let _e384 = (*l_7);
    let _e385 = reach_3;
    let _e386 = (_e384 * _e385);
    delta_1 = (_e383 * vec4<f32>(_e386.x, _e386.y, _e386.z, 0f));
    let _e392 = origin_2;
    let _e393 = delta_1;
    end = (_e392 + _e393);
    let _e396 = origin_2[3u];
    let _e397 = (_e396 <= 0f);
    phi_1722_ = _e397;
    if !(_e397) {
        let _e400 = end[3u];
        phi_1722_ = (_e400 <= 0f);
    }
    let _e403 = phi_1722_;
    if _e403 {
        return 1f;
    }
    let _e404 = origin_2;
    let _e407 = origin_2[3u];
    screen = (_e404.xy / vec2(_e407));
    let _e410 = end;
    let _e413 = end[3u];
    let _e416 = screen;
    let _e418 = size_6;
    pixels = length((((_e410.xy / vec2(_e413)) - _e416) * (_e418 * 0.5f)));
    let _e422 = pixels;
    if (_e422 <= 1f) {
        return 1f;
    }
    let _e424 = pixels;
    weight_2 = smoothstep(1f, 4f, _e424);
    let _e426 = (*dpdx_5);
    let _e427 = (*dpdy_5);
    plane_12 = cross(_e426, _e427);
    let _e429 = plane_12;
    let _e430 = plane_12;
    area = dot(_e429, _e430);
    let _e432 = area;
    if (_e432 > 0.00000000000000000001f) {
        let _e434 = plane_12;
        let _e435 = area;
        local_42 = (_e434 * inverseSqrt(_e435));
    } else {
        let _e438 = (*n_18);
        local_42 = _e438;
    }
    let _e439 = local_42;
    plane_12 = _e439;
    let _e440 = plane_12;
    let _e441 = (*l_7);
    if (dot(_e440, _e441) < 0f) {
        let _e444 = plane_12;
        plane_12 = -(_e444);
    }
    let _e446 = reach_3;
    let _e448 = (*dpdx_5);
    let _e450 = (*dpdy_5);
    clearance = max((0.01f * _e446), (0.1f * min(length(_e448), length(_e450))));
    let _e455 = origin_2;
    let _e457 = unnamed_1.cameraViewProjection;
    let _e458 = plane_12;
    let _e459 = reach_3;
    let _e461 = (_e458 * (0.02f * _e459));
    start_2 = (_e455 + (_e457 * vec4<f32>(_e461.x, _e461.y, _e461.z, 0f)));
    k_3 = 1i;
    loop {
        let _e468 = k_3;
        if (_e468 <= 8i) {
            let _e470 = k_3;
            t_4 = (f32(_e470) / 8f);
            let _e473 = start_2;
            let _e474 = delta_1;
            let _e475 = t_4;
            clip_4 = (_e473 + (_e474 * _e475));
            let _e479 = clip_4[3u];
            if (_e479 <= 0f) {
                break;
            }
            let _e481 = clip_4;
            let _e484 = clip_4[3u];
            ndc_6 = (_e481.xyz / vec3(_e484));
            let _e487 = ndc_6;
            let _e491 = any((abs(_e487.xy) > vec2<f32>(1f, 1f)));
            phi_1854_ = _e491;
            if !(_e491) {
                let _e494 = ndc_6[2u];
                phi_1854_ = (_e494 < 0f);
            }
            let _e497 = phi_1854_;
            phi_1861_ = _e497;
            if !(_e497) {
                let _e500 = ndc_6[2u];
                phi_1861_ = (_e500 > 1f);
            }
            let _e503 = phi_1861_;
            if _e503 {
                break;
            }
            let _e504 = ndc_6;
            let _e509 = size_6;
            let _e511 = size_6;
            let _e518 = size_6;
            uv_9 = ((floor(clamp((((_e504.xy * 0.5f) + vec2(0.5f)) * _e509), vec2<f32>(0f, 0f), (_e511 - vec2(1f)))) + vec2(0.5f)) / _e518);
            let _e520 = uv_9;
            center_2 = ((_e520 * 2f) - vec2(1f));
            let _e525 = uv_9[1u];
            uv_9[1u] = (1f - _e525);
            let _e528 = uv_9;
            let _e529 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e528, 0f);
            d_23 = _e529.x;
            let _e531 = d_23;
            let _e533 = ndc_6[2u];
            if (_e531 >= _e533) {
                continue;
            }
            let _e535 = uv_9;
            let _e536 = size_6;
            let _e538 = gl_FragCoord_1;
            offset_14 = ((_e535 * _e536) - _e538.xy);
            let _e542 = gl_FragCoord_1[2u];
            let _e543 = (*depthSlope_2);
            let _e544 = offset_14;
            expected = (_e542 + dot(_e543, _e544));
            let _e547 = d_23;
            let _e548 = expected;
            let _e552 = offset_14[0u];
            let _e556 = offset_14[1u];
            if (abs((_e547 - _e548)) <= (0.0000004f * ((1f + abs(_e552)) + abs(_e556)))) {
                continue;
            }
            let _e562 = unnamed_1.cameraInverse;
            let _e563 = center_2;
            let _e564 = d_23;
            hit_2 = (_e562 * vec4<f32>(_e563.x, _e563.y, _e564, 1f));
            let _e570 = hit_2[3u];
            let _e571 = hit_2;
            let _e574 = (_e571.xyz / vec3(_e570));
            hit_2[0u] = _e574.x;
            hit_2[1u] = _e574.y;
            hit_2[2u] = _e574.z;
            let _e581 = hit_2;
            let _e583 = (*p_15);
            let _e585 = plane_12;
            let _e587 = clearance;
            if (dot((_e581.xyz - _e583), _e585) <= _e587) {
                continue;
            }
            let _e589 = (*p_15);
            let _e590 = plane_12;
            let _e592 = (*l_7);
            let _e593 = t_4;
            let _e596 = reach_3;
            q_15 = (_e589 + (((_e590 * 0.02f) + (_e592 * _e593)) * _e596));
            let _e600 = unnamed.camera;
            let _e602 = q_15;
            let _e605 = unnamed.camera;
            let _e607 = hit_2;
            gap_4 = (distance(_e600.xyz, _e602) - distance(_e605.xyz, _e607.xyz));
            let _e611 = gap_4;
            let _e612 = reach_3;
            let _e615 = gap_4;
            let _e616 = reach_3;
            if ((_e611 > (0.01f * _e612)) && (_e615 < _e616)) {
                let _e619 = k_3;
                let _e623 = weight_2;
                return mix(1f, (f32((_e619 - 1i)) / 8f), _e623);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e625 = k_3;
            k_3 = (_e625 + 1i);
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
