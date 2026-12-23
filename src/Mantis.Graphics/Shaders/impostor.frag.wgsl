struct ImpostorPoint {
    color: vec3<f32>,
    alpha: f32,
    normal: vec3<f32>,
    material: vec4<f32>,
    reach: f32,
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
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
}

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

var<private> snowCover: f32;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(1) @binding(0)
var<uniform> unnamed_1: MantisDraw;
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

    let _e316 = screenPosition[3u];
    reach = _e316;
    let _e317 = reach;
    if (_e317 <= 0f) {
        return 1f;
    }
    let _e319 = screenPosition;
    let _e322 = screenPosition[2u];
    ndc = (_e319.xy / vec2(_e322));
    let _e325 = ndc;
    uv = ((_e325 * 0.5f) + vec2(0.5f));
    let _e330 = uv[1u];
    uv[1u] = (1f - _e330);
    let _e333 = uv;
    let _e334 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e333, 0f);
    d = _e334.x;
    let _e336 = d;
    if (_e336 >= 0.9999998f) {
        return 1f;
    }
    let _e339 = unnamed.cameraInverse;
    let _e340 = ndc;
    let _e341 = d;
    hit = (_e339 * vec4<f32>(_e340.x, _e340.y, _e341, 1f));
    let _e347 = hit[3u];
    let _e348 = hit;
    let _e351 = (_e348.xyz / vec3(_e347));
    hit[0u] = _e351.x;
    hit[1u] = _e351.y;
    hit[2u] = _e351.z;
    let _e358 = hit;
    let _e360 = world;
    behind = (_e358.xyz - _e360);
    let _e362 = behind;
    let _e363 = world;
    let _e365 = unnamed_1.camera;
    if (dot(_e362, (_e363 - _e365.xyz)) > 0f) {
        let _e370 = behind;
        local = length(_e370);
    } else {
        local = 0f;
    }
    let _e372 = local;
    gap = _e372;
    let _e373 = reach;
    let _e374 = gap;
    return smoothstep(0f, _e373, _e374);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e308 = surfaceMode[3u];
    return i32(_e308);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e308 = (*c);
    (*c) = clamp(_e308, vec3(0f), vec3(1f));
    let _e312 = (*c);
    let _e317 = (*c);
    let _e319 = (*c);
    return select(((pow(_e312, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e317 * 12.92f), (_e319 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e308 = (*c_1);
    let _e314 = (*c_1);
    let _e317 = (*c_1);
    return select(pow(((_e308 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e314 / vec3(12.92f)), (_e317 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e310 = unnamed.hazeColors[1i];
    let _e312 = (*light);
    let _e315 = (*light);
    return (_e310.xyz * ((0.42f * pow(_e312, 38f)) + (0.29f * pow(_e315, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e311 = unnamed_1.sun;
    let _e314 = unnamed_1.sun;
    if (dot(_e311.xyz, _e314.xyz) > 0.00000000000000000001f) {
        let _e318 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e318, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e322 = local_1;
    away = _e322;
    let _e324 = unnamed_1.fog;
    let _e328 = unnamed.hazeColors[0i];
    let _e330 = away;
    return mix(_e324.xyz, _e328.xyz, vec3(_e330));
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

    let _e318 = unnamed_1.fog[3u];
    if (_e318 <= 0f) {
        let _e320 = (*c_2);
        return _e320;
    }
    let _e321 = world;
    let _e323 = unnamed_1.camera;
    path = (_e321 - _e323.xyz);
    let _e326 = path;
    dist = length(_e326);
    let _e328 = path;
    let _e329 = dist;
    let _e334 = unnamed_1.sun;
    light_2 = max(0f, dot((_e328 / vec3(max(_e329, 0.001f))), _e334.xyz));
    let _e340 = unnamed_1.fog[3u];
    let _e342 = dist;
    let _e347 = world[1u];
    air = (1f - exp(((-(_e340) * max(0f, (_e342 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e347 * 0.05f)), 0f, 1f))))));
    let _e356 = light_2;
    param = _e356;
    let _e357 = hazeColor_u0028_f1_u003b((&param));
    let _e358 = light_2;
    param_1 = _e358;
    let _e359 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e357 + _e359);
    let _e361 = (*c_2);
    let _e362 = airColor;
    param_2 = _e362;
    let _e363 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e364 = air;
    return mix(_e361, _e363, vec3(_e364));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e311 = unnamed.bakedLight[0i];
    let _e314 = (*x);
    let _e315 = (*y);
    let _e318 = textureLoad(environmentMapTexture, (vec2<i32>(_e311.xy) + vec2<i32>(_e314, _e315)), 0i);
    return _e318;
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
    var phi_3237_: bool;
    var phi_3244_: bool;

    let _e330 = unnamed.bakedLight[3i];
    count = vec3<i32>(_e330.xyz);
    phi_3237_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e337 = unnamed.bakedLight[0i][2u];
        phi_3237_ = (_e337 < 0.5f);
    }
    let _e340 = phi_3237_;
    phi_3244_ = _e340;
    if !(_e340) {
        let _e343 = count[0u];
        phi_3244_ = (_e343 < 1i);
    }
    let _e346 = phi_3244_;
    if _e346 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e347 = world;
    let _e350 = unnamed.bakedLight[1i];
    let _e355 = unnamed.bakedLight[2i];
    cell = ((_e347 - _e350.xyz) / _e355.xyz);
    let _e358 = count;
    last = vec3<f32>((_e358 - vec3(1i)));
    let _e362 = cell;
    let _e364 = cell;
    let _e365 = last;
    beyond = max(-(_e362), (_e364 - _e365));
    let _e369 = beyond[0u];
    let _e371 = beyond[1u];
    let _e373 = beyond[2u];
    if (max(_e369, max(_e371, _e373)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e377 = cell;
    let _e381 = last;
    at = vec3<i32>(clamp(floor((_e377 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e381));
    let _e387 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e387) / 8i);
    let _e391 = at[2u];
    let _e393 = count[1u];
    let _e396 = at[1u];
    let _e399 = count[0u];
    let _e402 = at[0u];
    index = ((((_e391 * _e393) + _e396) * _e399) + _e402);
    let _e404 = index;
    let _e405 = columns;
    x_1 = ((_e404 - (i32(floor((f32(_e404) / f32(_e405)))) * _e405)) * 8i);
    let _e417 = unnamed.bakedLight[1i][3u];
    let _e419 = index;
    let _e420 = columns;
    y_1 = (i32(_e417) + ((_e419 / _e420) * 9i));
    let _e424 = x_1;
    param_3 = (_e424 + 3i);
    let _e426 = y_1;
    param_4 = _e426;
    let _e427 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e427.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e430 = (*n);
    across = vec4<f32>(1f, _e430.x, _e430.y, _e430.z);
    let _e435 = x_1;
    param_5 = _e435;
    let _e436 = y_1;
    param_6 = _e436;
    let _e437 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e438 = across;
    let _e440 = x_1;
    param_7 = (_e440 + 1i);
    let _e442 = y_1;
    param_8 = _e442;
    let _e443 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e444 = across;
    let _e446 = x_1;
    param_9 = (_e446 + 2i);
    let _e448 = y_1;
    param_10 = _e448;
    let _e449 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e450 = across;
    light_3 = vec3<f32>(dot(_e437, _e438), dot(_e443, _e444), dot(_e449, _e450));
    let _e453 = light_3;
    let _e457 = unnamed.skyLight[1i];
    let _e462 = unnamed_1.sun[3u];
    param_11 = ((max(_e453, vec3<f32>(0f, 0f, 0f)) * _e457.xyz) * _e462);
    let _e464 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e464;
}

fn debugDraw_u0028_() -> i32 {
    let _e308 = surfaceMode[2u];
    return i32(_e308);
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
    let _e322 = (*view);
    if (_e322 == 1i) {
        let _e324 = (*base);
        param_12 = _e324;
        let _e325 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e325;
    } else {
        let _e326 = (*view);
        if (_e326 == 2i) {
            let _e328 = (*n_1);
            c_3 = clamp(((_e328 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e335 = (*view);
            if (_e335 == 3i) {
                let _e337 = (*roughness);
                c_3 = vec3(_e337);
            } else {
                let _e339 = (*view);
                if (_e339 == 4i) {
                    let _e341 = world;
                    let _e343 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e341, _e343.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e352 = (*view);
                    if (_e352 == 5i) {
                        let _e354 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e354 + 1i)) * 10368889u) & 16777215u);
                        let _e359 = id;
                        let _e363 = id;
                        let _e368 = id;
                        c_3 = (vec3<f32>(f32((_e359 >> u32(16i))), f32(((_e363 >> u32(8i)) & 255u)), f32((_e368 & 255u))) / vec3(255f));
                    } else {
                        let _e374 = (*view);
                        if (_e374 == 6i) {
                            let _e376 = (*direct);
                            param_13 = _e376;
                            let _e377 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e377;
                        } else {
                            let _e378 = (*view);
                            if (_e378 == 7i) {
                                let _e380 = (*indirect);
                                param_14 = _e380;
                                let _e381 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e381;
                            } else {
                                let _e382 = (*view);
                                if (_e382 == 8i) {
                                    let _e384 = (*reflection);
                                    param_15 = _e384;
                                    let _e385 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e385;
                                } else {
                                    let _e386 = (*view);
                                    if (_e386 == 9i) {
                                        let _e388 = (*shadow);
                                        c_3 = vec3(_e388);
                                    } else {
                                        let _e390 = (*view);
                                        if (_e390 == 12i) {
                                            let _e392 = (*n_1);
                                            param_16 = _e392;
                                            let _e393 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e393;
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
    let _e394 = c_3;
    return vec4<f32>(_e394.x, _e394.y, _e394.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e313 = unnamed.rainMap[2i][1u];
    side = i32(_e313);
    let _e315 = side;
    let _e317 = (*at_1);
    (*at_1) = (_e317 & vec2((_e315 - 1i)));
    let _e320 = (*layer);
    let _e321 = side;
    let _e327 = (*at_1)[0u];
    let _e332 = (*at_1)[1u];
    let _e334 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e320 * (_e321 >> u32(2i)))) + (_e327 >> u32(2i))), _e332), 0i);
    let _e336 = (*at_1)[0u];
    let _e337 = (_e336 & 3i);
    return select(select(select(_e334[0i], _e334[1i], (1i == _e337)), _e334[2i], (2i == _e337)), _e334[3i], (3i == _e337));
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
    var phi_2315_: bool;

    let _e328 = (*layer_1);
    if (_e328 == 0i) {
        let _e333 = unnamed.rainMap[2i][2u];
        local_2 = _e333;
    } else {
        let _e337 = unnamed.rainMap[2i][3u];
        local_2 = _e337;
    }
    let _e338 = local_2;
    if (_e338 < 0.5f) {
        return 0f;
    }
    let _e340 = (*layer_1);
    let _e343 = unnamed.rainMap[_e340];
    window = _e343;
    let _e344 = (*p);
    let _e346 = window;
    let _e349 = (*p)[1u];
    let _e355 = unnamed.rainMap[2i][0u];
    let _e358 = (*n_2);
    at_2 = ((((_e344.xz + (_e346.zw * _e349)) / vec2(_e355)) + (_e358.xz * 1.5f)) - vec2(0.5f));
    let _e365 = (*p)[1u];
    let _e369 = unnamed.rainMap[2i][0u];
    let _e372 = (*n_2)[1u];
    height = (_e365 + ((1.5f * _e369) * _e372));
    let _e375 = at_2;
    first = floor(_e375);
    let _e377 = first;
    let _e378 = window;
    inside = (_e377 - _e378.xy);
    let _e381 = inside;
    let _e383 = any((_e381 < vec2<f32>(0f, 0f)));
    phi_2315_ = _e383;
    if !(_e383) {
        let _e385 = inside;
        let _e389 = unnamed.rainMap[2i][1u];
        phi_2315_ = any((_e385 >= vec2((_e389 - 1f))));
    }
    let _e395 = phi_2315_;
    if _e395 {
        return 0f;
    }
    let _e396 = first;
    texel = vec2<i32>(_e396);
    let _e398 = at_2;
    let _e399 = first;
    f = (_e398 - _e399);
    let _e401 = texel;
    param_17 = _e401;
    let _e402 = (*layer_1);
    param_18 = _e402;
    let _e403 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e404 = texel;
    param_19 = (_e404 + vec2<i32>(1i, 0i));
    let _e406 = (*layer_1);
    param_20 = _e406;
    let _e407 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e408 = texel;
    param_21 = (_e408 + vec2<i32>(0i, 1i));
    let _e410 = (*layer_1);
    param_22 = _e410;
    let _e411 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e412 = texel;
    param_23 = (_e412 + vec2<i32>(1i, 1i));
    let _e414 = (*layer_1);
    param_24 = _e414;
    let _e415 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e403, _e407, _e411, _e415);
    let _e417 = above;
    let _e418 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e417 > vec4(_e418)));
    let _e423 = covered[0u];
    let _e425 = covered[1u];
    let _e427 = f[0u];
    let _e430 = covered[2u];
    let _e432 = covered[3u];
    let _e434 = f[0u];
    let _e437 = f[1u];
    return mix(mix(_e423, _e425, _e427), mix(_e430, _e432, _e434), _e437);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e311 = (*v);
    let _e312 = (*v);
    length2_ = dot(_e311, _e312);
    let _e314 = length2_;
    if (_e314 > 0.00000000000000000001f) {
        let _e316 = (*v);
        let _e317 = length2_;
        local_3 = (_e316 * inverseSqrt(_e317));
    } else {
        let _e320 = (*fallback);
        local_3 = _e320;
    }
    let _e321 = local_3;
    return _e321;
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

    let _e321 = unnamed.weatherData[1i][3u];
    count_1 = i32(_e321);
    let _e325 = unnamed.weatherData[2i];
    let _e330 = unnamed.weatherData[3i][3u];
    slant = (_e325.xy / vec2(max(_e330, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e334 = i;
        if (_e334 < 8i) {
            let _e336 = i;
            let _e337 = count_1;
            if (_e336 >= _e337) {
                break;
            }
            let _e339 = i;
            let _e344 = unnamed.weatherData[(4i + (2i * _e339))];
            lo = _e344.xyz;
            let _e346 = i;
            let _e351 = unnamed.weatherData[(5i + (2i * _e346))];
            hi = _e351.xyz;
            let _e354 = lo[1u];
            let _e356 = (*p_1)[1u];
            h = (_e354 - _e356);
            let _e358 = h;
            if (_e358 < 0f) {
                continue;
            }
            let _e360 = (*p_1);
            let _e362 = slant;
            let _e363 = h;
            q = (_e360.xz - (_e362 * _e363));
            let _e367 = q[0u];
            let _e369 = lo[0u];
            let _e372 = hi[0u];
            let _e374 = q[0u];
            let _e378 = q[1u];
            let _e380 = lo[2u];
            let _e383 = hi[2u];
            let _e385 = q[1u];
            inside_1 = min(min((_e367 - _e369), (_e372 - _e374)), min((_e378 - _e380), (_e383 - _e385)));
            let _e389 = h;
            edge = (0.08f + (0.03f * _e389));
            let _e392 = cover;
            let _e393 = edge;
            let _e395 = edge;
            let _e396 = inside_1;
            cover = max(_e392, smoothstep(-(_e393), _e395, _e396));
            continue;
        } else {
            break;
        }
        continuing {
            let _e399 = i;
            i = (_e399 + 1i);
        }
    }
    let _e401 = cover;
    return _e401;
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

    let _e323 = unnamed.weatherData[1i][2u];
    flash = _e323;
    let _e324 = flash;
    if (NO_WEATHER || (_e324 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e327 = world;
    param_25 = _e327;
    let _e328 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e329 = surfaceNormal;
    param_26 = _e329;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e330 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e331 = world;
    param_28 = _e331;
    param_29 = _e330;
    param_30 = 0i;
    let _e332 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e328, _e332);
    let _e334 = cover_1;
    open = (1f - (0.75f * _e334));
    let _e337 = flash;
    let _e338 = open;
    let _e342 = unnamed.weatherData[3i];
    let _e345 = (*base_1);
    let _e347 = (*metallic);
    let _e350 = (*ao);
    let _e353 = (*n_3)[1u];
    return (((((_e342.xyz * (_e337 * _e338)) * _e345) * (1f - _e347)) * _e350) * (0.35f + (0.65f * max(_e353, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e309 = (*uv_1);
    let _e310 = (*pitch);
    let _e315 = (*pitch);
    return ((vec2(1f) + (_e309 * (_e310 - 2f))) / vec2(_e315));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2849_: bool;

    let _e309 = (*ray);
    a = abs(_e309);
    let _e312 = a[0u];
    let _e314 = a[1u];
    let _e315 = (_e312 >= _e314);
    phi_2849_ = _e315;
    if _e315 {
        let _e317 = a[0u];
        let _e319 = a[2u];
        phi_2849_ = (_e317 >= _e319);
    }
    let _e322 = phi_2849_;
    if _e322 {
        let _e324 = (*ray)[0u];
        return select(1i, 0i, (_e324 >= 0f));
    }
    let _e328 = a[1u];
    let _e330 = a[2u];
    if (_e328 >= _e330) {
        let _e333 = (*ray)[1u];
        return select(3i, 2i, (_e333 >= 0f));
    }
    let _e337 = (*ray)[2u];
    return select(5i, 4i, (_e337 >= 0f));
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

    let _e317 = (*d_1);
    param_31 = _e317;
    let _e318 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e318;
    let _e319 = face;
    if (_e319 < 2i) {
        let _e321 = face;
        if (_e321 == 0i) {
            let _e324 = (*d_1)[2u];
            local_4 = -(_e324);
        } else {
            let _e327 = (*d_1)[2u];
            local_4 = _e327;
        }
        let _e328 = local_4;
        let _e330 = (*d_1)[1u];
        let _e334 = (*d_1)[0u];
        st = (vec2<f32>(_e328, -(_e330)) / vec2(abs(_e334)));
    } else {
        let _e338 = face;
        if (_e338 < 4i) {
            let _e341 = (*d_1)[0u];
            let _e342 = face;
            if (_e342 == 2i) {
                let _e345 = (*d_1)[2u];
                local_5 = _e345;
            } else {
                let _e347 = (*d_1)[2u];
                local_5 = -(_e347);
            }
            let _e349 = local_5;
            let _e352 = (*d_1)[1u];
            st = (vec2<f32>(_e341, _e349) / vec2(abs(_e352)));
        } else {
            let _e356 = face;
            if (_e356 == 4i) {
                let _e359 = (*d_1)[0u];
                local_6 = _e359;
            } else {
                let _e361 = (*d_1)[0u];
                local_6 = -(_e361);
            }
            let _e363 = local_6;
            let _e365 = (*d_1)[1u];
            let _e369 = (*d_1)[2u];
            st = (vec2<f32>(_e363, -(_e365)) / vec2(abs(_e369)));
        }
    }
    let _e373 = face;
    let _e376 = st;
    param_32 = ((_e376 * 0.5f) + vec2(0.5f));
    let _e380 = (*pitch_1);
    param_33 = _e380;
    let _e381 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e373), 0f) + _e381);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e316 = unnamed.localLights[0i][2u];
    c_4 = _e316;
    let _e320 = unnamed.localLights[0i][3u];
    s = _e320;
    let _e321 = c_4;
    let _e323 = (*direction)[0u];
    let _e325 = s;
    let _e327 = (*direction)[2u];
    let _e331 = (*direction)[1u];
    let _e332 = s;
    let _e334 = (*direction)[0u];
    let _e336 = c_4;
    let _e338 = (*direction)[2u];
    param_34 = vec3<f32>(((_e321 * _e323) - (_e325 * _e327)), _e331, ((_e332 * _e334) + (_e336 * _e338)));
    let _e342 = (*pitch_2);
    param_35 = _e342;
    let _e343 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e343;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e310 = (*face_1);
    let _e311 = (*layer_2);
    let _e316 = (*grid);
    let _e318 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e310 + vec2<f32>(0f, (6f + (8f * _e311)))) / _e316), 0f);
    return _e318.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e314 = (*roughness_1);
    row = (_e314 * 5f);
    let _e316 = (*face_2);
    let _e317 = row;
    let _e319 = (*layer_3);
    lo_1 = (_e316 + vec2<f32>(0f, (floor(_e317) + (8f * _e319))));
    let _e324 = (*face_2);
    let _e325 = row;
    let _e327 = (*layer_3);
    hi_1 = (_e324 + vec2<f32>(0f, (ceil(_e325) + (8f * _e327))));
    let _e332 = lo_1;
    let _e333 = (*grid_1);
    let _e335 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e332 / _e333), 0f);
    let _e337 = hi_1;
    let _e338 = (*grid_1);
    let _e340 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e337 / _e338), 0f);
    let _e342 = row;
    return mix(_e335.xyz, _e340.xyz, vec3(fract(_e342)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e317 = (*i_1);
    let _e322 = unnamed.reflectionData[(4i + (2i * _e317))];
    center = _e322.xyz;
    let _e324 = (*i_1);
    let _e329 = unnamed.reflectionData[(5i + (2i * _e324))];
    extents = _e329.xyz;
    let _e331 = center;
    let _e332 = extents;
    let _e334 = (*p_2);
    low = ((_e331 - _e332) - _e334);
    let _e336 = center;
    let _e337 = extents;
    let _e339 = (*p_2);
    high = ((_e336 + _e337) - _e339);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e341 = axis;
        if (_e341 < 3i) {
            let _e343 = axis;
            let _e345 = (*r)[_e343];
            if (abs(_e345) >= 0.000001f) {
                let _e348 = t;
                let _e349 = axis;
                let _e351 = low[_e349];
                let _e352 = axis;
                let _e354 = (*r)[_e352];
                let _e356 = axis;
                let _e358 = high[_e356];
                let _e359 = axis;
                let _e361 = (*r)[_e359];
                t = min(_e348, max((_e351 / _e354), (_e358 / _e361)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e365 = axis;
            axis = (_e365 + 1i);
        }
    }
    let _e367 = t;
    if (_e367 < 100000000000000000000000000000f) {
        let _e369 = (*p_2);
        let _e370 = (*r);
        let _e371 = t;
        let _e375 = center;
        local_7 = ((_e369 + (_e370 * max(_e371, 0f))) - _e375);
    } else {
        let _e377 = (*r);
        local_7 = _e377;
    }
    let _e378 = local_7;
    return _e378;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e314 = (*i_2);
    let _e319 = unnamed.reflectionData[(4i + (2i * _e314))];
    shape = _e319;
    let _e320 = (*i_2);
    let _e325 = unnamed.reflectionData[(5i + (2i * _e320))];
    size = _e325;
    let _e326 = size;
    let _e328 = (*p_3);
    let _e329 = shape;
    inside_2 = (_e326.xyz - abs((_e328 - _e329.xyz)));
    let _e335 = inside_2[0u];
    let _e337 = inside_2[1u];
    let _e339 = inside_2[2u];
    margin = min(_e335, min(_e337, _e339));
    let _e342 = margin;
    if (_e342 <= 0f) {
        return 0f;
    }
    let _e345 = shape[3u];
    if (_e345 > 0f) {
        let _e347 = margin;
        let _e349 = shape[3u];
        local_8 = min((_e347 / _e349), 1f);
    } else {
        local_8 = 1f;
    }
    let _e352 = local_8;
    return _e352;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e310 = (*d_2);
    a_1 = abs(_e310);
    let _e312 = (*d_2);
    let _e315 = a_1[0u];
    let _e317 = a_1[1u];
    let _e320 = a_1[2u];
    p_4 = (_e312.xy / vec2(((_e315 + _e317) + _e320)));
    let _e325 = (*d_2)[2u];
    if (_e325 < 0f) {
        let _e327 = p_4;
        let _e333 = p_4[0u];
        let _e337 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e327.yx)) * vec2<f32>(select(-1f, 1f, (_e333 >= 0f)), select(-1f, 1f, (_e337 >= 0f))));
    }
    let _e342 = p_4;
    return ((_e342 * 0.5f) + vec2(0.5f));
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

    let _e355 = unnamed.bakedLight[3i];
    count_2 = vec3<i32>(_e355.xyz);
    let _e359 = count_2[0u];
    if (_e359 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e363 = unnamed.bakedLight[2i];
    spacing = _e363.xyz;
    let _e365 = count_2;
    last_1 = vec3<f32>((_e365 - vec3(1i)));
    let _e369 = world;
    let _e372 = unnamed.bakedLight[1i];
    let _e375 = spacing;
    cell_1 = ((_e369 - _e372.xyz) / _e375);
    let _e377 = cell_1;
    let _e379 = cell_1;
    let _e380 = last_1;
    beyond_1 = max(max(-(_e377), (_e379 - _e380)), vec3<f32>(0f, 0f, 0f));
    let _e385 = beyond_1[0u];
    let _e387 = beyond_1[1u];
    let _e389 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e385, max(_e387, _e389)))), 1f);
    let _e395 = inside_3;
    if (_e395 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e398 = spacing[0u];
    let _e400 = spacing[1u];
    let _e402 = spacing[2u];
    nearest = min(_e398, min(_e400, _e402));
    let _e405 = world;
    let _e406 = (*n_4);
    let _e408 = (*v_1);
    let _e412 = nearest;
    from_ = (_e405 + ((((_e406 * 0.6f) + (_e408 * 0.4f)) * 0.25f) * _e412));
    let _e415 = cell_1;
    let _e417 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e415), vec3<f32>(0f, 0f, 0f), _e417));
    let _e420 = cell_1;
    let _e421 = low_1;
    part = clamp((_e420 - vec3<f32>(_e421)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e428 = unnamed.bakedLight[0i][2u];
    columns_1 = (i32(_e428) / 8i);
    let _e431 = (*n_4);
    across_1 = vec4<f32>(1f, _e431.x, _e431.y, _e431.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e436 = i_3;
        if (_e436 < 8i) {
            let _e438 = i_3;
            let _e440 = i_3;
            let _e444 = i_3;
            corner = vec3<i32>((_e438 & 1i), ((_e440 >> u32(1i)) & 1i), (_e444 >> u32(2i)));
            let _e448 = part;
            let _e451 = part;
            let _e452 = corner;
            share = mix((vec3(1f) - _e448), _e451, vec3<f32>(_e452));
            let _e456 = share[0u];
            let _e458 = share[1u];
            let _e461 = share[2u];
            weight = ((_e456 * _e458) * _e461);
            let _e463 = weight;
            if (_e463 < 0.0001f) {
                continue;
            }
            let _e465 = low_1;
            let _e466 = corner;
            let _e468 = count_2;
            at_3 = min((_e465 + _e466), (_e468 - vec3(1i)));
            let _e473 = at_3[2u];
            let _e475 = count_2[1u];
            let _e478 = at_3[1u];
            let _e481 = count_2[0u];
            let _e484 = at_3[0u];
            index_1 = ((((_e473 * _e475) + _e478) * _e481) + _e484);
            let _e486 = index_1;
            let _e487 = columns_1;
            x_2 = ((_e486 - (i32(floor((f32(_e486) / f32(_e487)))) * _e487)) * 8i);
            let _e499 = unnamed.bakedLight[1i][3u];
            let _e501 = index_1;
            let _e502 = columns_1;
            y_2 = (i32(_e499) + ((_e501 / _e502) * 9i));
            let _e508 = unnamed.bakedLight[1i];
            let _e510 = at_3;
            let _e512 = spacing;
            probe = (_e508.xyz + (vec3<f32>(_e510) * _e512));
            let _e515 = probe;
            let _e516 = world;
            param_36 = (_e515 - _e516);
            let _e518 = (*n_4);
            param_37 = _e518;
            let _e519 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e520 = (*n_4);
            facing = ((0.5f * dot(_e519, _e520)) + 0.5f);
            let _e524 = facing;
            let _e525 = facing;
            let _e528 = weight;
            weight = (_e528 * ((_e524 * _e525) + 0.05f));
            let _e530 = from_;
            let _e531 = probe;
            away_1 = (_e530 - _e531);
            let _e533 = away_1;
            range = length(_e533);
            let _e535 = x_2;
            let _e537 = y_2;
            let _e543 = away_1;
            param_38 = _e543;
            let _e544 = (*n_4);
            param_39 = _e544;
            let _e545 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e545;
            let _e546 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e535), f32((_e537 + 1i))) + vec2(1f)) + (_e546 * 6f));
            let _e551 = unnamed.bakedLight[0i];
            let _e553 = tile;
            let _e555 = textureDimensions(environmentMapTexture, 0i);
            let _e559 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e551.xy + _e553) / vec2<f32>(vec2<i32>(_e555))), 0f);
            moments = _e559.xy;
            let _e561 = range;
            let _e563 = moments[0u];
            if (_e561 > _e563) {
                let _e566 = moments[1u];
                let _e568 = moments[0u];
                let _e570 = moments[0u];
                variance = abs((_e566 - (_e568 * _e570)));
                let _e574 = range;
                let _e576 = moments[0u];
                past = (_e574 - _e576);
                let _e578 = variance;
                let _e579 = variance;
                let _e580 = past;
                let _e581 = past;
                seen = (_e578 / max((_e579 + (_e580 * _e581)), 0.00000001f));
                let _e586 = seen;
                let _e587 = seen;
                let _e589 = seen;
                let _e592 = weight;
                weight = (_e592 * max(((_e586 * _e587) * _e589), 0.0001f));
            }
            let _e594 = x_2;
            param_41 = (_e594 + 3i);
            let _e596 = y_2;
            param_42 = _e596;
            let _e597 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e597.x < 0.5f) {
                let _e600 = weight;
                weight = (_e600 * 0.001f);
            }
            let _e602 = weight;
            let _e603 = x_2;
            param_43 = _e603;
            let _e604 = y_2;
            param_44 = _e604;
            let _e605 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e606 = across_1;
            let _e608 = x_2;
            param_45 = (_e608 + 1i);
            let _e610 = y_2;
            param_46 = _e610;
            let _e611 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e612 = across_1;
            let _e614 = x_2;
            param_47 = (_e614 + 2i);
            let _e616 = y_2;
            param_48 = _e616;
            let _e617 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e618 = across_1;
            let _e623 = light_4;
            light_4 = (_e623 + (max(vec3<f32>(dot(_e605, _e606), dot(_e611, _e612), dot(_e617, _e618)), vec3<f32>(0f, 0f, 0f)) * _e602));
            let _e625 = weight;
            let _e626 = total;
            total = (_e626 + _e625);
            continue;
        } else {
            break;
        }
        continuing {
            let _e628 = i_3;
            i_3 = (_e628 + 1i);
        }
    }
    let _e630 = light_4;
    let _e631 = total;
    let _e634 = (_e630 / vec3(max(_e631, 0.000000000001f)));
    let _e635 = inside_3;
    return vec4<f32>(_e634.x, _e634.y, _e634.z, _e635);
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
    let _e323 = unnamed.bakedLight[0i][2u];
    width = i32(_e323);
    let _e325 = chart;
    let _e326 = width;
    let _e337 = unnamed.bakedLight[2i][3u];
    let _e339 = chart;
    let _e340 = width;
    param_49 = (_e325 - (i32(floor((f32(_e325) / f32(_e326)))) * _e326));
    param_50 = (i32(_e337) + (_e339 / _e340));
    let _e343 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e343;
    let _e346 = unnamed.bakedLight[0i];
    let _e348 = place;
    let _e353 = place;
    at_4 = (((_e346.xy + _e348.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e353.zw - vec2(1f))));
    let _e359 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e359));
    let _e362 = at_4;
    let _e363 = size_1;
    let _e365 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e362 / _e363), 0f);
    light_5 = _e365.xyz;
    let _e367 = at_4;
    let _e371 = unnamed.bakedLight[0i][3u];
    let _e374 = size_1;
    let _e376 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e367 + vec2<f32>(0f, _e371)) / _e374), 0f);
    from_1 = _e376.xyz;
    let _e378 = from_1;
    let _e379 = surfaceNormal;
    param_51 = _e379;
    let _e380 = (*n_5);
    param_52 = _e380;
    let _e381 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e378, _e381), 0f));
    let _e385 = light_5;
    let _e386 = from_1;
    let _e387 = (*n_5);
    let _e390 = flatLight;
    return (_e385 * clamp(((1f + dot(_e386, _e387)) / _e390), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_5267_: bool;

    phi_5267_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e317 = unnamed.bakedLight[0i][2u];
        phi_5267_ = (_e317 < 0.5f);
    }
    let _e320 = phi_5267_;
    if _e320 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e323 = unnamed.skyLight[1i];
    let _e324 = _e323.xyz;
    if false {
        let _e329 = (*n_6);
        param_53 = _e329;
        let _e330 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e330.x, _e330.y, _e330.z, 1f);
    } else {
        let _e335 = (*n_6);
        param_54 = _e335;
        let _e336 = (*v_2);
        param_55 = _e336;
        let _e337 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e337;
    }
    let _e338 = local_9;
    return (vec4<f32>(_e324.x, _e324.y, _e324.z, 1f) * _e338);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4760_: bool;

    phi_4760_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e311 = unnamed.reflectionData[3i][0u];
        phi_4760_ = (_e311 < 0.5f);
    }
    let _e314 = phi_4760_;
    if _e314 {
        return 1f;
    }
    let _e315 = gl_FragCoord_1;
    let _e318 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e315.xy), 0i);
    return _e318.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e309 = (*ndc_1);
    uv_2 = ((_e309.xy * 0.5f) + vec2(0.5f));
    let _e315 = uv_2[1u];
    uv_2[1u] = (1f - _e315);
    let _e318 = uv_2;
    return _e318;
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
    var phi_4134_: bool;
    var phi_4141_: bool;
    var phi_4149_: bool;
    var phi_4156_: bool;
    var phi_4316_: bool;
    var phi_4337_: bool;

    let _e366 = unnamed.reflectionData[0i];
    settings = _e366;
    let _e369 = unnamed.reflectionData[1i];
    history = _e369;
    phi_4134_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e374 = unnamed.reflectionData[3i][1u];
        phi_4134_ = (_e374 < 0.5f);
    }
    let _e377 = phi_4134_;
    phi_4141_ = _e377;
    if !(_e377) {
        let _e380 = history[2u];
        phi_4141_ = (_e380 < 0.5f);
    }
    let _e383 = phi_4141_;
    phi_4149_ = _e383;
    if !(_e383) {
        let _e385 = (*roughness_2);
        let _e387 = history[0u];
        phi_4149_ = (_e385 >= _e387);
    }
    let _e390 = phi_4149_;
    phi_4156_ = _e390;
    if !(_e390) {
        let _e393 = settings[0u];
        phi_4156_ = (_e393 <= 0f);
    }
    let _e396 = phi_4156_;
    if _e396 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e397 = (*v_3);
    let _e399 = (*n_7);
    r_1 = reflect(-(_e397), _e399);
    let _e402 = history[0u];
    let _e405 = history[0u];
    let _e406 = (*roughness_2);
    let _e409 = r_1;
    let _e410 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e402), _e405, _e406)) * (1f - smoothstep(0.55f, 0.9f, dot(_e409, _e410))));
    let _e415 = fade;
    if (_e415 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e418 = settings[1u];
    reach_1 = _e418;
    let _e420 = settings[3u];
    thickness = _e420;
    let _e422 = settings[2u];
    steps = i32(_e422);
    let _e425 = unnamed_1.camera;
    let _e427 = world;
    eyeDistance = distance(_e425.xyz, _e427);
    let _e429 = world;
    let _e430 = (*n_7);
    let _e431 = eyeDistance;
    start = (_e429 + (_e430 * max(0.01f, (0.002f * _e431))));
    let _e438 = unnamed.reflectionMatrices[0i];
    let _e439 = start;
    origin = (_e438 * vec4<f32>(_e439.x, _e439.y, _e439.z, 1f));
    let _e447 = unnamed.reflectionMatrices[0i];
    let _e448 = r_1;
    along = (_e447 * vec4<f32>(_e448.x, _e448.y, _e448.z, 0f));
    let _e455 = history[1u];
    if (_e455 < 0f) {
        local_10 = 0f;
    } else {
        let _e457 = gl_FragCoord_1;
        let _e460 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e457.xy + vec2((5.588238f * _e460))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e468 = local_10;
    early = _e468;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e469 = k;
        if (_e469 <= 64i) {
            let _e471 = k;
            let _e472 = steps;
            if (_e471 > _e472) {
                break;
            }
            let _e474 = k;
            let _e476 = early;
            let _e478 = steps;
            f_1 = ((f32(_e474) - _e476) / f32(_e478));
            let _e481 = reach_1;
            let _e482 = f_1;
            let _e484 = f_1;
            t_1 = ((_e481 * _e482) * _e484);
            let _e486 = origin;
            let _e487 = along;
            let _e488 = t_1;
            clip = (_e486 + (_e487 * _e488));
            let _e492 = clip[3u];
            if (_e492 <= 0f) {
                break;
            }
            let _e494 = clip;
            let _e497 = clip[3u];
            ndc_2 = (_e494.xyz / vec3(_e497));
            let _e500 = ndc_2;
            let _e504 = any((abs(_e500.xy) > vec2<f32>(1f, 1f)));
            phi_4316_ = _e504;
            if !(_e504) {
                let _e507 = ndc_2[2u];
                phi_4316_ = (_e507 > 1f);
            }
            let _e510 = phi_4316_;
            if _e510 {
                break;
            }
            let _e511 = ndc_2;
            param_56 = _e511;
            let _e512 = historyUV_u0028_vf3_u003b((&param_56));
            let _e513 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e512, 0f);
            d_3 = _e513.x;
            let _e515 = d_3;
            let _e516 = (_e515 < 0.9999998f);
            phi_4337_ = _e516;
            if _e516 {
                let _e517 = d_3;
                let _e519 = ndc_2[2u];
                phi_4337_ = (_e517 < _e519);
            }
            let _e522 = phi_4337_;
            if _e522 {
                let _e525 = unnamed.reflectionMatrices[1i];
                let _e526 = ndc_2;
                let _e527 = _e526.xy;
                let _e528 = d_3;
                h_1 = (_e525 * vec4<f32>(_e527.x, _e527.y, _e528, 1f));
                let _e534 = unnamed_1.camera;
                let _e536 = start;
                let _e537 = r_1;
                let _e538 = t_1;
                let _e543 = unnamed_1.camera;
                let _e545 = h_1;
                let _e548 = h_1[3u];
                gap_1 = (distance(_e534.xyz, (_e536 + (_e537 * _e538))) - distance(_e543.xyz, (_e545.xyz / vec3(_e548))));
                let _e553 = gap_1;
                let _e554 = thickness;
                let _e555 = t_1;
                let _e556 = last_2;
                if (_e553 < (_e554 + (_e555 - _e556))) {
                    let _e560 = t_1;
                    found = _e560;
                    break;
                }
            }
            let _e561 = t_1;
            last_2 = _e561;
            continue;
        } else {
            break;
        }
        continuing {
            let _e562 = k;
            k = (_e562 + 1i);
        }
    }
    let _e564 = found;
    if (_e564 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e566 = last_2;
    lo_2 = _e566;
    let _e567 = found;
    hi_2 = _e567;
    k_1 = 0i;
    loop {
        let _e568 = k_1;
        if (_e568 < 6i) {
            let _e570 = lo_2;
            let _e571 = hi_2;
            mid = (0.5f * (_e570 + _e571));
            let _e574 = origin;
            let _e575 = along;
            let _e576 = mid;
            clip_1 = (_e574 + (_e575 * _e576));
            let _e579 = clip_1;
            let _e582 = clip_1[3u];
            ndc_3 = (_e579.xyz / vec3(_e582));
            let _e585 = ndc_3;
            param_57 = _e585;
            let _e586 = historyUV_u0028_vf3_u003b((&param_57));
            let _e587 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e586, 0f);
            d_4 = _e587.x;
            let _e589 = d_4;
            let _e591 = ndc_3[2u];
            if (_e589 < _e591) {
                let _e593 = mid;
                hi_2 = _e593;
            } else {
                let _e594 = mid;
                lo_2 = _e594;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e595 = k_1;
            k_1 = (_e595 + 1i);
        }
    }
    let _e597 = origin;
    let _e598 = along;
    let _e599 = hi_2;
    clip_2 = (_e597 + (_e598 * _e599));
    let _e602 = clip_2;
    let _e605 = clip_2[3u];
    ndc_4 = (_e602.xyz / vec3(_e605));
    let _e608 = ndc_4;
    param_58 = _e608;
    let _e609 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e609;
    let _e610 = uv_3;
    let _e611 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e610, 0f);
    d_5 = _e611.x;
    let _e613 = d_5;
    if (_e613 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e617 = unnamed.reflectionMatrices[1i];
    let _e618 = ndc_4;
    let _e619 = _e618.xy;
    let _e620 = d_5;
    h_2 = (_e617 * vec4<f32>(_e619.x, _e619.y, _e620, 1f));
    let _e625 = h_2;
    let _e628 = h_2[3u];
    hit_1 = (_e625.xyz / vec3(_e628));
    let _e633 = unnamed.reflectionMatrices[2i];
    let _e634 = hit_1;
    before = (_e633 * vec4<f32>(_e634.x, _e634.y, _e634.z, 1f));
    let _e641 = before[3u];
    if (_e641 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e643 = before;
    let _e646 = before[3u];
    previous = (_e643.xyz / vec3(_e646));
    let _e649 = previous;
    if any((abs(_e649.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e654 = previous;
    param_59 = _e654;
    let _e655 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e655;
    let _e656 = back;
    let _e657 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e656, 0f);
    pd = _e657.x;
    let _e659 = pd;
    if (_e659 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e663 = unnamed.reflectionMatrices[3i];
    let _e664 = previous;
    let _e665 = _e664.xy;
    let _e666 = pd;
    ph = (_e663 * vec4<f32>(_e665.x, _e665.y, _e666, 1f));
    let _e671 = thickness;
    let _e674 = unnamed_1.camera;
    let _e676 = hit_1;
    tolerance = max((0.5f * _e671), (0.02f * distance(_e674.xyz, _e676)));
    let _e680 = ph;
    let _e683 = ph[3u];
    let _e686 = hit_1;
    let _e688 = tolerance;
    if (distance((_e680.xyz / vec3(_e683)), _e686) > _e688) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e690 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e690));
    let _e693 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e693));
    let _e698 = back;
    let _e699 = size_2;
    let _e702 = limit;
    let _e704 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e698, (vec2(0.5f) / _e699), _e702), 0f);
    c_5 = _e704.xyz;
    let _e706 = (*roughness_2);
    let _e707 = (*roughness_2);
    let _e709 = hi_2;
    let _e712 = unnamed_1.camera;
    let _e714 = hit_1;
    spread = min((((_e706 * _e707) * _e709) / max(distance(_e712.xyz, _e714), 0.1f)), 0.05f);
    let _e719 = spread;
    let _e721 = size_2[1u];
    if ((_e719 * _e721) >= 1f) {
        let _e724 = spread;
        let _e726 = size_2[1u];
        let _e729 = size_2[0u];
        let _e731 = spread;
        o = vec2<f32>(((_e724 * _e726) / _e729), _e731);
        let _e733 = back;
        let _e734 = o;
        let _e736 = size_2;
        let _e739 = limit;
        let _e741 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e733 + _e734), (vec2(0.5f) / _e736), _e739), 0f);
        let _e743 = c_5;
        c_5 = (_e743 + _e741.xyz);
        let _e745 = back;
        let _e746 = o;
        let _e748 = size_2;
        let _e751 = limit;
        let _e753 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e745 - _e746), (vec2(0.5f) / _e748), _e751), 0f);
        let _e755 = c_5;
        c_5 = (_e755 + _e753.xyz);
        let _e757 = back;
        let _e759 = o[0u];
        let _e761 = o[1u];
        let _e765 = size_2;
        let _e768 = limit;
        let _e770 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e757 + vec2<f32>(_e759, -(_e761))), (vec2(0.5f) / _e765), _e768), 0f);
        let _e772 = c_5;
        c_5 = (_e772 + _e770.xyz);
        let _e774 = back;
        let _e776 = o[0u];
        let _e779 = o[1u];
        let _e782 = size_2;
        let _e785 = limit;
        let _e787 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e774 + vec2<f32>(-(_e776), _e779)), (vec2(0.5f) / _e782), _e785), 0f);
        let _e789 = c_5;
        c_5 = (_e789 + _e787.xyz);
        let _e791 = c_5;
        c_5 = (_e791 * 0.2f);
    }
    let _e794 = surfaceMode[1u];
    if (_e794 < 0.5f) {
        let _e796 = c_5;
        param_60 = _e796;
        let _e797 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e797;
    }
    let _e800 = unnamed_1.sun[3u];
    let _e802 = c_5;
    c_5 = (_e802 / vec3(max(_e800, 0.000001f)));
    let _e805 = uv_3;
    let _e806 = uv_3;
    let _e810 = back;
    let _e811 = back;
    edge_1 = min(min(_e805, (vec2(1f) - _e806)), min(_e810, (vec2(1f) - _e811)));
    let _e816 = fade;
    let _e818 = edge_1[0u];
    let _e820 = edge_1[1u];
    confidence = (_e816 * smoothstep(0f, 0.06f, min(_e818, _e820)));
    let _e824 = hi_2;
    let _e825 = reach_1;
    let _e829 = confidence;
    confidence = (_e829 * (1f - smoothstep(0.75f, 1f, (_e824 / _e825))));
    let _e831 = c_5;
    let _e832 = max(_e831, vec3<f32>(0f, 0f, 0f));
    let _e833 = confidence;
    let _e835 = settings[0u];
    return vec4<f32>(_e832.x, _e832.y, _e832.z, (_e833 * _e835));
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

    let _e377 = unnamed.localLights[0i][1u];
    intensity = _e377;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e378 = (*n_8);
    param_61 = _e378;
    let _e379 = (*v_4);
    param_62 = _e379;
    let _e380 = (*roughness_3);
    param_63 = _e380;
    let _e381 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e381;
    let _e382 = screenOcclusion_u0028_();
    let _e383 = (*ao_1);
    (*ao_1) = (_e383 * _e382);
    let _e385 = (*n_8);
    param_64 = _e385;
    let _e386 = (*v_4);
    param_65 = _e386;
    let _e387 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e387;
    let _e388 = intensity;
    if (_e388 < 0f) {
        let _e390 = baked;
        let _e393 = baked[3u];
        let _e396 = (*base_2);
        let _e398 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e390.xyz, vec3(_e393)) * _e396) * (1f - _e398));
        let _e402 = traced[3u];
        if (_e402 > 0f) {
            let _e404 = (*n_8);
            let _e405 = (*v_4);
            nv = clamp(dot(_e404, _e405), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e408 = (*roughness_3);
            let _e409 = c0_;
            let _e411 = c1_;
            q_1 = ((_e409 * _e408) + _e411);
            let _e414 = q_1[0u];
            let _e416 = q_1[0u];
            let _e418 = nv;
            let _e423 = q_1[0u];
            let _e426 = q_1[1u];
            a004_ = ((min((_e414 * _e416), exp2((-9.28f * _e418))) * _e423) + _e426);
            let _e428 = a004_;
            let _e430 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e428) + _e430.zw);
            let _e433 = traced;
            let _e436 = traced[3u];
            let _e438 = (*base_2);
            let _e439 = (*metallic_1);
            let _e443 = ab[0u];
            let _e446 = ab[1u];
            let _e450 = (*ao_1);
            (*reflection_1) = (((_e433.xyz * _e436) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e438, vec3(_e439)) * _e443) + vec3(_e446))) * _e450);
        }
        let _e452 = ambient;
        let _e453 = (*ao_1);
        let _e455 = (*reflection_1);
        return ((_e452 * _e453) + _e455);
    }
    let _e460 = unnamed.reflectionData[2i][1u];
    layers = max(_e460, 1f);
    let _e462 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e462));
    let _e465 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e465).x) / 6f);
    let _e473 = unnamed.bakedLight[3i][3u];
    if (_e473 > 0f) {
        let _e478 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e478;
        let _e479 = textureDimensions(environmentMapTexture, 0i);
        let _e482 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e479)) / vec2(_e482));
    }
    let _e485 = (*v_4);
    let _e487 = (*n_8);
    r_2 = reflect(-(_e485), _e487);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e492 = unnamed.reflectionData[2i][0u];
    probes = i32(_e492);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e494 = i_4;
        if (_e494 < 4i) {
            let _e496 = i_4;
            let _e497 = probes;
            let _e499 = rest;
            if ((_e496 >= _e497) || (_e499 <= 0f)) {
                break;
            }
            let _e502 = i_4;
            param_66 = _e502;
            let _e503 = world;
            param_67 = _e503;
            let _e504 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e505 = rest;
            w = min(_e504, _e505);
            let _e507 = w;
            if (_e507 <= 0f) {
                continue;
            }
            let _e509 = w;
            let _e510 = i_4;
            let _e516 = unnamed.reflectionData[(5i + (2i * _e510))][3u];
            scale = (_e509 * _e516);
            let _e518 = scale;
            let _e519 = i_4;
            param_68 = _e519;
            let _e520 = world;
            param_69 = _e520;
            let _e521 = r_2;
            param_70 = _e521;
            let _e522 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e522;
            let _e523 = pitch_3;
            param_72 = _e523;
            let _e524 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e525 = i_4;
            param_73 = _e524;
            param_74 = f32((_e525 + 1i));
            let _e528 = (*roughness_3);
            param_75 = _e528;
            let _e529 = grid_2;
            param_76 = _e529;
            let _e530 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e532 = prefiltered;
            prefiltered = (_e532 + (_e530 * _e518));
            let _e534 = scale;
            let _e535 = (*n_8);
            param_77 = _e535;
            let _e536 = pitch_3;
            param_78 = _e536;
            let _e537 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e538 = i_4;
            param_79 = _e537;
            param_80 = f32((_e538 + 1i));
            let _e541 = grid_2;
            param_81 = _e541;
            let _e542 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e544 = irradianceOverPi;
            irradianceOverPi = (_e544 + (_e542 * _e534));
            let _e546 = w;
            let _e547 = rest;
            rest = (_e547 - _e546);
            continue;
        } else {
            break;
        }
        continuing {
            let _e549 = i_4;
            i_4 = (_e549 + 1i);
        }
    }
    let _e551 = rest;
    if (_e551 > 0f) {
        let _e553 = rest;
        let _e554 = intensity;
        let _e556 = r_2;
        param_82 = _e556;
        let _e557 = pitch_3;
        param_83 = _e557;
        let _e558 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e558;
        param_85 = 0f;
        let _e559 = (*roughness_3);
        param_86 = _e559;
        let _e560 = grid_2;
        param_87 = _e560;
        let _e561 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e563 = prefiltered;
        prefiltered = (_e563 + (_e561 * (_e553 * _e554)));
        let _e565 = rest;
        let _e566 = intensity;
        let _e568 = (*n_8);
        param_88 = _e568;
        let _e569 = pitch_3;
        param_89 = _e569;
        let _e570 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e570;
        param_91 = 0f;
        let _e571 = grid_2;
        param_92 = _e571;
        let _e572 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e574 = irradianceOverPi;
        irradianceOverPi = (_e574 + (_e572 * (_e565 * _e566)));
    }
    let _e577 = baked[3u];
    if (_e577 > 0f) {
        let _e579 = baked;
        let _e582 = irradianceOverPi;
        dark = min(1f, (dot(_e579.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e582, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e587 = dark;
        let _e589 = baked[3u];
        let _e591 = prefiltered;
        prefiltered = (_e591 * mix(1f, _e587, _e589));
        let _e593 = irradianceOverPi;
        let _e594 = baked;
        let _e597 = baked[3u];
        irradianceOverPi = mix(_e593, _e594.xyz, vec3(_e597));
    }
    let _e600 = prefiltered;
    let _e601 = traced;
    let _e604 = traced[3u];
    prefiltered = mix(_e600, _e601.xyz, vec3(_e604));
    let _e607 = (*n_8);
    let _e608 = (*v_4);
    let _e611 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e607, _e608), 0f, 1f), _e611);
    let _e613 = pitch_3;
    param_94 = _e613;
    let _e614 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e614;
    let _e615 = lut;
    let _e617 = grid_2;
    let _e619 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e615 + vec2<f32>(0f, 7f)) / _e617), 0f);
    ab_1 = _e619.xy;
    let _e621 = (*base_2);
    let _e622 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e621, vec3(_e622));
    let _e625 = f0_;
    let _e627 = ab_1[0u];
    let _e630 = ab_1[1u];
    f_2 = ((_e625 * _e627) + vec3(_e630));
    let _e633 = (*ao_1);
    let _e634 = prefiltered;
    let _e636 = f_2;
    (*reflection_1) = ((_e634 * _e633) * _e636);
    let _e638 = (*reflection_1);
    let _e639 = (*ao_1);
    let _e640 = irradianceOverPi;
    let _e642 = (*base_2);
    let _e644 = (*metallic_1);
    let _e647 = f_2;
    return (_e638 + ((((_e640 * _e639) * _e642) * (1f - _e644)) * (vec3(1f) - _e647)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e308 = (*index_2);
    let _e310 = (*index_2);
    let _e314 = textureLoad(localLightDataTexture, vec2<i32>((_e308 & 255i), (_e310 >> u32(8i))), 0i);
    return _e314;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_95: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;

    let _e316 = unnamed.localLights[0i][0u];
    let _e319 = (*tile_1);
    at_5 = ((4i * i32(_e316)) + (4i * _e319));
    let _e322 = at_5;
    param_95 = _e322;
    let _e323 = lightTexel_u0028_i1_u003b((&param_95));
    let _e324 = at_5;
    param_96 = (_e324 + 1i);
    let _e326 = lightTexel_u0028_i1_u003b((&param_96));
    let _e327 = at_5;
    param_97 = (_e327 + 2i);
    let _e329 = lightTexel_u0028_i1_u003b((&param_97));
    let _e330 = at_5;
    param_98 = (_e330 + 3i);
    let _e332 = lightTexel_u0028_i1_u003b((&param_98));
    return mat4x4<f32>(vec4<f32>(_e323.x, _e323.y, _e323.z, _e323.w), vec4<f32>(_e326.x, _e326.y, _e326.z, _e326.w), vec4<f32>(_e329.x, _e329.y, _e329.z, _e329.w), vec4<f32>(_e332.x, _e332.y, _e332.z, _e332.w));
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
    var local_11: i32;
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
    var a_2: f32;
    var b: f32;
    var c_6: f32;
    var d_6: f32;
    var phi_3073_: bool;
    var phi_3084_: bool;

    let _e342 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e342));
    let _e346 = size_3[0u];
    tile_2 = vec2((_e346 / 6f));
    let _e349 = (*setting);
    slot = (i32(_e349) - 1i);
    let _e353 = size_3[1u];
    let _e355 = tile_2[1u];
    rows = i32(((_e353 / _e355) + 0.5f));
    let _e359 = (*distanceToLight);
    let _e362 = tile_2[0u];
    footprint = ((2f * _e359) / _e362);
    let _e364 = (*spot);
    if _e364 {
        let _e365 = (*outerCos);
        let _e366 = (*outerCos);
        let _e371 = (*outerCos);
        let _e375 = footprint;
        footprint = (_e375 * min(1f, (sqrt(max(0f, (1f - (_e365 * _e366)))) / max(0.001f, _e371))));
    }
    let _e377 = surfaceNormal;
    param_99 = _e377;
    param_100 = vec3<f32>(0f, 1f, 0f);
    let _e378 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    normal = _e378;
    let _e379 = normal;
    let _e380 = (*l);
    nl = dot(_e379, _e380);
    let _e382 = nl;
    if (_e382 < 0f) {
        let _e384 = normal;
        normal = -(_e384);
    }
    let _e386 = world;
    let _e387 = footprint;
    let _e388 = normal;
    let _e389 = nl;
    let _e390 = nl;
    let _e396 = (*l);
    receiver = (_e386 + (((_e388 * sqrt(max(0f, (1f - (_e389 * _e390))))) + (_e396 * 0.125f)) * _e387));
    let _e401 = (*spot);
    if _e401 {
        local_11 = 0i;
    } else {
        let _e402 = receiver;
        let _e403 = (*position);
        param_101 = (_e402 - _e403);
        let _e405 = pointFace_u0028_vf3_u003b((&param_101));
        local_11 = _e405;
    }
    let _e406 = local_11;
    face_3 = _e406;
    let _e407 = slot;
    let _e408 = rows;
    let _e410 = face_3;
    let _e412 = slot;
    let _e413 = rows;
    cell_2 = vec2<i32>(((_e407 / _e408) + _e410), (_e412 - (i32(floor((f32(_e412) / f32(_e413)))) * _e413)));
    let _e423 = cell_2[1u];
    let _e426 = cell_2[0u];
    param_102 = ((6i * _e423) + _e426);
    let _e428 = localShadowMatrix_u0028_i1_u003b((&param_102));
    let _e429 = receiver;
    clip_3 = (_e428 * vec4<f32>(_e429.x, _e429.y, _e429.z, 1f));
    let _e436 = clip_3[3u];
    if (_e436 <= 0f) {
        return 1f;
    }
    let _e438 = clip_3;
    let _e441 = clip_3[3u];
    p_5 = (_e438.xyz / vec3(_e441));
    let _e445 = p_5[2u];
    let _e446 = (_e445 < 0f);
    phi_3073_ = _e446;
    if !(_e446) {
        let _e449 = p_5[2u];
        phi_3073_ = (_e449 > 1f);
    }
    let _e452 = phi_3073_;
    phi_3084_ = _e452;
    if !(_e452) {
        let _e454 = p_5;
        phi_3084_ = any((abs(_e454.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e460 = phi_3084_;
    if _e460 {
        return 1f;
    }
    let _e461 = p_5;
    uv_4 = ((_e461.xy * 0.5f) + vec2(0.5f));
    let _e467 = uv_4[1u];
    uv_4[1u] = (1f - _e467);
    let _e470 = uv_4;
    let _e471 = tile_2;
    texel_1 = ((_e470 * _e471) - vec2(0.5f));
    let _e475 = texel_1;
    first_1 = (floor(_e475) + vec2(0.5f));
    let _e479 = tile_2;
    let _e480 = cell_2;
    origin_1 = (_e479 * vec2<f32>(_e480));
    let _e483 = origin_1;
    let _e484 = first_1;
    let _e485 = tile_2;
    let _e490 = size_3;
    lo_3 = ((_e483 + clamp(_e484, vec2<f32>(0.5f, 0.5f), (_e485 - vec2(0.5f)))) / _e490);
    let _e492 = origin_1;
    let _e493 = first_1;
    let _e496 = tile_2;
    let _e501 = size_3;
    hi_3 = ((_e492 + clamp((_e493 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e496 - vec2(0.5f)))) / _e501);
    let _e503 = texel_1;
    f_3 = fract(_e503);
    let _e506 = p_5[2u];
    z = (_e506 - 0.0000005f);
    let _e508 = z;
    let _e509 = lo_3;
    let _e510 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e509, 0f);
    a_2 = step(_e508, _e510.x);
    let _e513 = z;
    let _e515 = hi_3[0u];
    let _e517 = lo_3[1u];
    let _e519 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e515, _e517), 0f);
    b = step(_e513, _e519.x);
    let _e522 = z;
    let _e524 = lo_3[0u];
    let _e526 = hi_3[1u];
    let _e528 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e524, _e526), 0f);
    c_6 = step(_e522, _e528.x);
    let _e531 = z;
    let _e532 = hi_3;
    let _e533 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e532, 0f);
    d_6 = step(_e531, _e533.x);
    let _e536 = a_2;
    let _e537 = b;
    let _e539 = f_3[0u];
    let _e541 = c_6;
    let _e542 = d_6;
    let _e544 = f_3[0u];
    let _e547 = f_3[1u];
    let _e549 = (*setting);
    return mix(mix(mix(_e536, _e537, _e539), mix(_e541, _e542, _e544), _e547), 1f, fract(_e549));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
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
    var local_12: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e331 = (*v_5);
    let _e332 = (*l_1);
    param_103 = (_e331 + _e332);
    let _e334 = (*n_9);
    param_104 = _e334;
    let _e335 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    h_3 = _e335;
    let _e336 = (*n_9);
    let _e337 = (*l_1);
    nl_1 = clamp(dot(_e336, _e337), 0f, 1f);
    let _e340 = (*n_9);
    let _e341 = (*v_5);
    nv_1 = clamp(dot(_e340, _e341), 0f, 1f);
    let _e344 = (*n_9);
    let _e345 = h_3;
    nh = clamp(dot(_e344, _e345), 0f, 1f);
    let _e348 = (*v_5);
    let _e349 = h_3;
    vh = clamp(dot(_e348, _e349), 0f, 1f);
    let _e352 = (*roughness_4);
    let _e353 = (*roughness_4);
    alpha = (_e352 * _e353);
    let _e355 = alpha;
    let _e356 = alpha;
    a2_ = (_e355 * _e356);
    let _e358 = nh;
    let _e359 = nh;
    let _e362 = a2_;
    let _e363 = nh;
    let _e365 = nh;
    f_4 = ((1f - (_e358 * _e359)) + ((_e362 * _e363) * _e365));
    let _e368 = a2_;
    let _e369 = f_4;
    let _e371 = f_4;
    distribution = (_e368 / ((3.1415927f * _e369) * _e371));
    let _e374 = nl_1;
    let _e375 = nv_1;
    let _e376 = nv_1;
    let _e378 = a2_;
    let _e381 = a2_;
    let _e385 = nv_1;
    let _e386 = nl_1;
    let _e387 = nl_1;
    let _e389 = a2_;
    let _e392 = a2_;
    smith = ((_e374 * sqrt((((_e375 * _e376) * (1f - _e378)) + _e381))) + (_e385 * sqrt((((_e386 * _e387) * (1f - _e389)) + _e392))));
    let _e397 = smith;
    if (_e397 > 0f) {
        let _e399 = (*highlight);
        let _e400 = distribution;
        let _e402 = smith;
        local_12 = ((_e399 * _e400) * (0.5f / _e402));
    } else {
        local_12 = 0f;
    }
    let _e405 = local_12;
    specular = _e405;
    let _e406 = vh;
    schlick = pow((1f - _e406), 5f);
    let _e409 = (*base_3);
    let _e412 = specular;
    let _e414 = schlick;
    dielectric = mix((_e409 / vec3(3.1415927f)), vec3(_e412), vec3((0.04f + (0.96f * _e414))));
    let _e419 = (*base_3);
    let _e420 = schlick;
    let _e423 = specular;
    metal = (mix(_e419, vec3<f32>(1f, 1f, 1f), vec3(_e420)) * _e423);
    let _e425 = nl_1;
    let _e427 = dielectric;
    let _e428 = metal;
    let _e429 = (*metallic_2);
    return (mix(_e427, _e428, vec3(_e429)) * (3.1415927f * _e425));
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_3: f32;
    var size_4: f32;
    var radius: f32;
    var m: mat4x4<f32>;
    var c_7: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_5: vec2<f32>;
    var det: f32;
    var slope: vec2<f32>;
    var local_13: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_6: f32;
    var offset: vec2<f32>;
    var q_2: vec2<f32>;
    var plane: f32;
    var offset_1: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_1: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_2: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_3: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_4: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_5: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_6: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_7: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_8: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_9: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_10: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_11: f32;

    let _e367 = (*i_5);
    let _e370 = unnamed.cascadeTexels[_e367];
    texel_2 = _e370;
    let _e373 = unnamed.cascadeView[3u];
    count_3 = _e373;
    let _e374 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e374).y);
    let _e380 = unnamed.cascadeSettings[1u];
    let _e381 = texel_2;
    let _e382 = size_4;
    let _e385 = size_4;
    radius = max((_e380 / (_e381 * _e382)), (1.5f / _e385));
    let _e388 = (*i_5);
    let _e391 = unnamed.cascadeMatrices[_e388];
    m = _e391;
    let _e392 = m;
    let _e393 = (*p_6);
    let _e394 = (*n_10);
    let _e395 = texel_2;
    let _e398 = (_e393 + (_e394 * (1.4f * _e395)));
    c_7 = (_e392 * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f));
    let _e404 = m;
    let _e405 = (*dpdx_);
    ex = (_e404 * vec4<f32>(_e405.x, _e405.y, _e405.z, 0f)).xyz;
    let _e412 = m;
    let _e413 = (*dpdy_);
    ey = (_e412 * vec4<f32>(_e413.x, _e413.y, _e413.z, 0f)).xyz;
    let _e420 = ex;
    ux = (_e420.xy * 0.5f);
    let _e423 = ey;
    uy = (_e423.xy * 0.5f);
    let _e426 = c_7;
    uv_5 = ((_e426.xy * 0.5f) + vec2(0.5f));
    let _e432 = uv_5[1u];
    uv_5[1u] = (1f - _e432);
    let _e436 = ux[1u];
    ux[1u] = -(_e436);
    let _e440 = uy[1u];
    uy[1u] = -(_e440);
    let _e444 = ux[0u];
    let _e446 = uy[1u];
    let _e449 = ux[1u];
    let _e451 = uy[0u];
    det = ((_e444 * _e446) - (_e449 * _e451));
    let _e454 = det;
    if (abs(_e454) > 0.00000000000001f) {
        let _e458 = ex[2u];
        let _e460 = uy[1u];
        let _e463 = ey[2u];
        let _e465 = ux[1u];
        let _e469 = ey[2u];
        let _e471 = ux[0u];
        let _e474 = ex[2u];
        let _e476 = uy[0u];
        let _e480 = det;
        local_13 = (vec2<f32>(((_e458 * _e460) - (_e463 * _e465)), ((_e469 * _e471) - (_e474 * _e476))) / vec2(_e480));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e483 = local_13;
    slope = _e483;
    let _e484 = radius;
    let _e486 = texel_2;
    let _e488 = size_4;
    let _e490 = (*i_5);
    let _e493 = unnamed.cascadeDepths[_e490];
    limit_1 = ((((4f * _e484) * _e486) * _e488) / _e493);
    let _e496 = c_7[2u];
    let _e497 = texel_2;
    let _e499 = (*i_5);
    let _e502 = unnamed.cascadeDepths[_e499];
    let _e505 = slope;
    let _e507 = size_4;
    let _e509 = limit_1;
    z_1 = ((_e496 - ((0.6f * _e497) / _e502)) - min((length(_e505) / _e507), _e509));
    let _e512 = size_4;
    lo_4 = vec2((0.5f / _e512));
    let _e515 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e515);
    v_6 = 0f;
    let _e517 = radius;
    offset = (vec2<f32>(-0.326f, -0.406f) * _e517);
    let _e519 = uv_5;
    let _e520 = offset;
    let _e522 = lo_4;
    let _e523 = hi_4;
    q_2 = clamp((_e519 + _e520), _e522, _e523);
    let _e525 = z_1;
    let _e526 = slope;
    let _e527 = offset;
    let _e529 = limit_1;
    let _e531 = limit_1;
    plane = (_e525 + clamp(dot(_e526, _e527), -(_e529), _e531));
    let _e534 = plane;
    let _e535 = (*i_5);
    let _e538 = q_2[0u];
    let _e540 = count_3;
    let _e543 = q_2[1u];
    let _e545 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e535) + _e538) / _e540), _e543), 0f);
    let _e548 = v_6;
    v_6 = (_e548 + step(_e534, _e545.x));
    let _e550 = radius;
    offset_1 = (vec2<f32>(-0.84f, -0.074f) * _e550);
    let _e552 = uv_5;
    let _e553 = offset_1;
    let _e555 = lo_4;
    let _e556 = hi_4;
    q_3 = clamp((_e552 + _e553), _e555, _e556);
    let _e558 = z_1;
    let _e559 = slope;
    let _e560 = offset_1;
    let _e562 = limit_1;
    let _e564 = limit_1;
    plane_1 = (_e558 + clamp(dot(_e559, _e560), -(_e562), _e564));
    let _e567 = plane_1;
    let _e568 = (*i_5);
    let _e571 = q_3[0u];
    let _e573 = count_3;
    let _e576 = q_3[1u];
    let _e578 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e568) + _e571) / _e573), _e576), 0f);
    let _e581 = v_6;
    v_6 = (_e581 + step(_e567, _e578.x));
    let _e583 = radius;
    offset_2 = (vec2<f32>(-0.696f, 0.457f) * _e583);
    let _e585 = uv_5;
    let _e586 = offset_2;
    let _e588 = lo_4;
    let _e589 = hi_4;
    q_4 = clamp((_e585 + _e586), _e588, _e589);
    let _e591 = z_1;
    let _e592 = slope;
    let _e593 = offset_2;
    let _e595 = limit_1;
    let _e597 = limit_1;
    plane_2 = (_e591 + clamp(dot(_e592, _e593), -(_e595), _e597));
    let _e600 = plane_2;
    let _e601 = (*i_5);
    let _e604 = q_4[0u];
    let _e606 = count_3;
    let _e609 = q_4[1u];
    let _e611 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e601) + _e604) / _e606), _e609), 0f);
    let _e614 = v_6;
    v_6 = (_e614 + step(_e600, _e611.x));
    let _e616 = radius;
    offset_3 = (vec2<f32>(-0.203f, 0.621f) * _e616);
    let _e618 = uv_5;
    let _e619 = offset_3;
    let _e621 = lo_4;
    let _e622 = hi_4;
    q_5 = clamp((_e618 + _e619), _e621, _e622);
    let _e624 = z_1;
    let _e625 = slope;
    let _e626 = offset_3;
    let _e628 = limit_1;
    let _e630 = limit_1;
    plane_3 = (_e624 + clamp(dot(_e625, _e626), -(_e628), _e630));
    let _e633 = plane_3;
    let _e634 = (*i_5);
    let _e637 = q_5[0u];
    let _e639 = count_3;
    let _e642 = q_5[1u];
    let _e644 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e634) + _e637) / _e639), _e642), 0f);
    let _e647 = v_6;
    v_6 = (_e647 + step(_e633, _e644.x));
    let _e649 = radius;
    offset_4 = (vec2<f32>(0.962f, -0.195f) * _e649);
    let _e651 = uv_5;
    let _e652 = offset_4;
    let _e654 = lo_4;
    let _e655 = hi_4;
    q_6 = clamp((_e651 + _e652), _e654, _e655);
    let _e657 = z_1;
    let _e658 = slope;
    let _e659 = offset_4;
    let _e661 = limit_1;
    let _e663 = limit_1;
    plane_4 = (_e657 + clamp(dot(_e658, _e659), -(_e661), _e663));
    let _e666 = plane_4;
    let _e667 = (*i_5);
    let _e670 = q_6[0u];
    let _e672 = count_3;
    let _e675 = q_6[1u];
    let _e677 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e667) + _e670) / _e672), _e675), 0f);
    let _e680 = v_6;
    v_6 = (_e680 + step(_e666, _e677.x));
    let _e682 = radius;
    offset_5 = (vec2<f32>(0.473f, -0.48f) * _e682);
    let _e684 = uv_5;
    let _e685 = offset_5;
    let _e687 = lo_4;
    let _e688 = hi_4;
    q_7 = clamp((_e684 + _e685), _e687, _e688);
    let _e690 = z_1;
    let _e691 = slope;
    let _e692 = offset_5;
    let _e694 = limit_1;
    let _e696 = limit_1;
    plane_5 = (_e690 + clamp(dot(_e691, _e692), -(_e694), _e696));
    let _e699 = plane_5;
    let _e700 = (*i_5);
    let _e703 = q_7[0u];
    let _e705 = count_3;
    let _e708 = q_7[1u];
    let _e710 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e700) + _e703) / _e705), _e708), 0f);
    let _e713 = v_6;
    v_6 = (_e713 + step(_e699, _e710.x));
    let _e715 = radius;
    offset_6 = (vec2<f32>(0.519f, 0.767f) * _e715);
    let _e717 = uv_5;
    let _e718 = offset_6;
    let _e720 = lo_4;
    let _e721 = hi_4;
    q_8 = clamp((_e717 + _e718), _e720, _e721);
    let _e723 = z_1;
    let _e724 = slope;
    let _e725 = offset_6;
    let _e727 = limit_1;
    let _e729 = limit_1;
    plane_6 = (_e723 + clamp(dot(_e724, _e725), -(_e727), _e729));
    let _e732 = plane_6;
    let _e733 = (*i_5);
    let _e736 = q_8[0u];
    let _e738 = count_3;
    let _e741 = q_8[1u];
    let _e743 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e733) + _e736) / _e738), _e741), 0f);
    let _e746 = v_6;
    v_6 = (_e746 + step(_e732, _e743.x));
    let _e748 = radius;
    offset_7 = (vec2<f32>(0.185f, -0.893f) * _e748);
    let _e750 = uv_5;
    let _e751 = offset_7;
    let _e753 = lo_4;
    let _e754 = hi_4;
    q_9 = clamp((_e750 + _e751), _e753, _e754);
    let _e756 = z_1;
    let _e757 = slope;
    let _e758 = offset_7;
    let _e760 = limit_1;
    let _e762 = limit_1;
    plane_7 = (_e756 + clamp(dot(_e757, _e758), -(_e760), _e762));
    let _e765 = plane_7;
    let _e766 = (*i_5);
    let _e769 = q_9[0u];
    let _e771 = count_3;
    let _e774 = q_9[1u];
    let _e776 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e766) + _e769) / _e771), _e774), 0f);
    let _e779 = v_6;
    v_6 = (_e779 + step(_e765, _e776.x));
    let _e781 = radius;
    offset_8 = (vec2<f32>(0.507f, 0.064f) * _e781);
    let _e783 = uv_5;
    let _e784 = offset_8;
    let _e786 = lo_4;
    let _e787 = hi_4;
    q_10 = clamp((_e783 + _e784), _e786, _e787);
    let _e789 = z_1;
    let _e790 = slope;
    let _e791 = offset_8;
    let _e793 = limit_1;
    let _e795 = limit_1;
    plane_8 = (_e789 + clamp(dot(_e790, _e791), -(_e793), _e795));
    let _e798 = plane_8;
    let _e799 = (*i_5);
    let _e802 = q_10[0u];
    let _e804 = count_3;
    let _e807 = q_10[1u];
    let _e809 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e799) + _e802) / _e804), _e807), 0f);
    let _e812 = v_6;
    v_6 = (_e812 + step(_e798, _e809.x));
    let _e814 = radius;
    offset_9 = (vec2<f32>(0.896f, 0.412f) * _e814);
    let _e816 = uv_5;
    let _e817 = offset_9;
    let _e819 = lo_4;
    let _e820 = hi_4;
    q_11 = clamp((_e816 + _e817), _e819, _e820);
    let _e822 = z_1;
    let _e823 = slope;
    let _e824 = offset_9;
    let _e826 = limit_1;
    let _e828 = limit_1;
    plane_9 = (_e822 + clamp(dot(_e823, _e824), -(_e826), _e828));
    let _e831 = plane_9;
    let _e832 = (*i_5);
    let _e835 = q_11[0u];
    let _e837 = count_3;
    let _e840 = q_11[1u];
    let _e842 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e832) + _e835) / _e837), _e840), 0f);
    let _e845 = v_6;
    v_6 = (_e845 + step(_e831, _e842.x));
    let _e847 = radius;
    offset_10 = (vec2<f32>(-0.322f, -0.933f) * _e847);
    let _e849 = uv_5;
    let _e850 = offset_10;
    let _e852 = lo_4;
    let _e853 = hi_4;
    q_12 = clamp((_e849 + _e850), _e852, _e853);
    let _e855 = z_1;
    let _e856 = slope;
    let _e857 = offset_10;
    let _e859 = limit_1;
    let _e861 = limit_1;
    plane_10 = (_e855 + clamp(dot(_e856, _e857), -(_e859), _e861));
    let _e864 = plane_10;
    let _e865 = (*i_5);
    let _e868 = q_12[0u];
    let _e870 = count_3;
    let _e873 = q_12[1u];
    let _e875 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e865) + _e868) / _e870), _e873), 0f);
    let _e878 = v_6;
    v_6 = (_e878 + step(_e864, _e875.x));
    let _e880 = radius;
    offset_11 = (vec2<f32>(-0.792f, -0.598f) * _e880);
    let _e882 = uv_5;
    let _e883 = offset_11;
    let _e885 = lo_4;
    let _e886 = hi_4;
    q_13 = clamp((_e882 + _e883), _e885, _e886);
    let _e888 = z_1;
    let _e889 = slope;
    let _e890 = offset_11;
    let _e892 = limit_1;
    let _e894 = limit_1;
    plane_11 = (_e888 + clamp(dot(_e889, _e890), -(_e892), _e894));
    let _e897 = plane_11;
    let _e898 = (*i_5);
    let _e901 = q_13[0u];
    let _e903 = count_3;
    let _e906 = q_13[1u];
    let _e908 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e898) + _e901) / _e903), _e906), 0f);
    let _e911 = v_6;
    v_6 = (_e911 + step(_e897, _e908.x));
    let _e913 = v_6;
    return (_e913 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_4: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_7: f32;
    var param_105: i32;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_14: f32;
    var local_15: f32;
    var param_110: i32;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;

    let _e331 = (*p_7);
    let _e333 = unnamed_1.camera;
    let _e337 = unnamed.cascadeView;
    depth = dot((_e331 - _e333.xyz), _e337.xyz);
    let _e342 = unnamed.cascadeView[3u];
    count_4 = i32(_e342);
    let _e346 = unnamed.cascadeSettings[3u];
    previous_1 = _e346;
    i_6 = 0i;
    loop {
        let _e347 = i_6;
        if (_e347 < 4i) {
            let _e349 = i_6;
            let _e350 = count_4;
            if (_e349 >= _e350) {
                break;
            }
            let _e352 = i_6;
            let _e355 = unnamed.cascadeSplits[_e352];
            split = _e355;
            let _e356 = depth;
            let _e357 = split;
            if (_e356 <= _e357) {
                let _e359 = i_6;
                param_105 = _e359;
                let _e360 = (*p_7);
                param_106 = _e360;
                let _e361 = (*n_11);
                param_107 = _e361;
                let _e362 = (*dpdx_1);
                param_108 = _e362;
                let _e363 = (*dpdy_1);
                param_109 = _e363;
                let _e364 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_105), (&param_106), (&param_107), (&param_108), (&param_109));
                v_7 = _e364;
                let _e365 = split;
                let _e366 = previous_1;
                let _e370 = unnamed.cascadeSettings[0u];
                band = ((_e365 - _e366) * _e370);
                let _e372 = band;
                if (_e372 > 0f) {
                    let _e374 = split;
                    let _e375 = band;
                    let _e377 = split;
                    let _e378 = depth;
                    local_14 = smoothstep((_e374 - _e375), _e377, _e378);
                } else {
                    local_14 = 0f;
                }
                let _e380 = local_14;
                f_5 = _e380;
                let _e381 = f_5;
                if (_e381 > 0f) {
                    let _e383 = v_7;
                    let _e384 = i_6;
                    let _e386 = count_4;
                    if ((_e384 + 1i) < _e386) {
                        let _e388 = i_6;
                        param_110 = (_e388 + 1i);
                        let _e390 = (*p_7);
                        param_111 = _e390;
                        let _e391 = (*n_11);
                        param_112 = _e391;
                        let _e392 = (*dpdx_1);
                        param_113 = _e392;
                        let _e393 = (*dpdy_1);
                        param_114 = _e393;
                        let _e394 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114));
                        local_15 = _e394;
                    } else {
                        local_15 = 1f;
                    }
                    let _e395 = local_15;
                    let _e396 = f_5;
                    v_7 = mix(_e383, _e395, _e396);
                }
                let _e398 = v_7;
                return _e398;
            }
            let _e399 = split;
            previous_1 = _e399;
            continue;
        } else {
            break;
        }
        continuing {
            let _e400 = i_6;
            i_6 = (_e400 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade_1: f32;
    var d_7: vec2<f32>;
    var z_2: f32;
    var v_8: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_407_: bool;
    var phi_414_: bool;

    let _e315 = (*p_8);
    let _e317 = (*p_8);
    edge_2 = min(_e315.xy, (vec2(1f) - _e317.xy));
    let _e323 = edge_2[0u];
    let _e325 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e323, _e325));
    let _e328 = fade_1;
    let _e329 = (_e328 == 0f);
    phi_407_ = _e329;
    if !(_e329) {
        let _e332 = (*p_8)[2u];
        phi_407_ = (_e332 < 0f);
    }
    let _e335 = phi_407_;
    phi_414_ = _e335;
    if !(_e335) {
        let _e338 = (*p_8)[2u];
        phi_414_ = (_e338 > 1f);
    }
    let _e341 = phi_414_;
    if _e341 {
        return 1f;
    }
    let _e342 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e342)));
    let _e348 = (*p_8)[2u];
    z_2 = (_e348 - 0.00024f);
    let _e350 = z_2;
    let _e351 = (*p_8);
    let _e353 = textureSample(shadowMapTexture, shadowMapSampler, _e351.xy);
    v_8 = step(_e350, _e353.x);
    let _e356 = d_7;
    a_3 = (_e356 * vec2<f32>(0.53f, 1.23f));
    let _e358 = d_7;
    b_1 = (_e358 * vec2<f32>(1.23f, -0.53f));
    let _e360 = z_2;
    let _e361 = (*p_8);
    let _e363 = a_3;
    let _e365 = textureSample(shadowMapTexture, shadowMapSampler, (_e361.xy + _e363));
    let _e368 = z_2;
    let _e369 = (*p_8);
    let _e371 = a_3;
    let _e373 = textureSample(shadowMapTexture, shadowMapSampler, (_e369.xy - _e371));
    let _e377 = v_8;
    v_8 = (_e377 + (step(_e360, _e365.x) + step(_e368, _e373.x)));
    let _e379 = z_2;
    let _e380 = (*p_8);
    let _e382 = b_1;
    let _e384 = textureSample(shadowMapTexture, shadowMapSampler, (_e380.xy + _e382));
    let _e387 = z_2;
    let _e388 = (*p_8);
    let _e390 = b_1;
    let _e392 = textureSample(shadowMapTexture, shadowMapSampler, (_e388.xy - _e390));
    let _e396 = v_8;
    v_8 = (_e396 + (step(_e379, _e384.x) + step(_e387, _e392.x)));
    let _e398 = v_8;
    let _e400 = fade_1;
    return mix(1f, (_e398 * 0.2f), _e400);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e309 = (*p_9);
    a_4 = fract((_e309.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e313 = a_4;
    let _e314 = a_4;
    let _e319 = a_4;
    a_4 = (_e319 + vec3(dot(_e313, (_e314.yzx + vec3(33.33f)))));
    let _e323 = a_4[0u];
    let _e325 = a_4[1u];
    let _e328 = a_4[2u];
    return fract(((_e323 + _e325) * _e328));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_115: vec2<f32>;
    var param_116: vec2<f32>;
    var param_117: vec2<f32>;
    var param_118: vec2<f32>;

    let _e314 = (*p_10);
    q_14 = floor(_e314);
    let _e316 = (*p_10);
    f_6 = fract(_e316);
    let _e318 = f_6;
    let _e319 = f_6;
    let _e321 = f_6;
    f_6 = ((_e318 * _e319) * (vec2(3f) - (_e321 * 2f)));
    let _e326 = q_14;
    param_115 = _e326;
    let _e327 = hash21_u0028_vf2_u003b((&param_115));
    let _e328 = q_14;
    param_116 = (_e328 + vec2<f32>(1f, 0f));
    let _e330 = hash21_u0028_vf2_u003b((&param_116));
    let _e332 = f_6[0u];
    let _e334 = q_14;
    param_117 = (_e334 + vec2<f32>(0f, 1f));
    let _e336 = hash21_u0028_vf2_u003b((&param_117));
    let _e337 = q_14;
    param_118 = (_e337 + vec2<f32>(1f, 1f));
    let _e339 = hash21_u0028_vf2_u003b((&param_118));
    let _e341 = f_6[0u];
    let _e344 = f_6[1u];
    return mix(mix(_e327, _e330, _e332), mix(_e336, _e339, _e341), _e344);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_12: f32;
    var param_119: vec2<f32>;
    var param_120: vec2<f32>;
    var param_121: vec2<f32>;

    let _e316 = (*xz);
    let _e317 = (*motion);
    let _e319 = (*time);
    let _e323 = (*motion)[2u];
    p_11 = ((_e316 - (_e317.xy * _e319)) / vec2(_e323));
    let _e326 = p_11;
    param_119 = _e326;
    let _e327 = noise2_u0028_vf2_u003b((&param_119));
    let _e329 = p_11;
    param_120 = ((_e329 * 2.03f) + vec2(7.1f));
    let _e333 = noise2_u0028_vf2_u003b((&param_120));
    let _e336 = p_11;
    param_121 = ((_e336 * 4.11f) + vec2(2.3f));
    let _e340 = noise2_u0028_vf2_u003b((&param_121));
    n_12 = (((0.5f * _e327) + (0.3f * _e333)) + (0.2f * _e340));
    let _e344 = (*layer_4)[2u];
    let _e348 = (*layer_4)[2u];
    let _e351 = n_12;
    return smoothstep(((1f - _e344) - 0.12f), ((1f - _e348) + 0.12f), _e351);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_122: vec2<f32>;
    var param_123: f32;
    var param_124: vec4<f32>;
    var param_125: vec4<f32>;
    var phi_1846_: bool;
    var phi_1853_: bool;
    var phi_1860_: bool;

    phi_1846_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e320 = (*layer_5)[1u];
        phi_1846_ = (_e320 <= 0f);
    }
    let _e323 = phi_1846_;
    phi_1853_ = _e323;
    if !(_e323) {
        let _e326 = (*motion_1)[3u];
        phi_1853_ = (_e326 <= 0f);
    }
    let _e329 = phi_1853_;
    phi_1860_ = _e329;
    if !(_e329) {
        let _e332 = (*l_2)[1u];
        phi_1860_ = (_e332 <= 0.01f);
    }
    let _e335 = phi_1860_;
    if _e335 {
        return 1f;
    }
    let _e337 = (*layer_5)[0u];
    let _e339 = (*layer_5)[1u];
    let _e343 = (*p_12)[1u];
    let _e346 = (*l_2)[1u];
    t_2 = (((_e337 + (0.5f * _e339)) - _e343) / _e346);
    let _e348 = t_2;
    if (_e348 <= 0f) {
        return 1f;
    }
    let _e350 = (*p_12);
    let _e352 = (*l_2);
    let _e354 = t_2;
    param_122 = (_e350.xz + (_e352.xz * _e354));
    let _e357 = (*time_1);
    param_123 = _e357;
    let _e358 = (*layer_5);
    param_124 = _e358;
    let _e359 = (*motion_1);
    param_125 = _e359;
    let _e360 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_122), (&param_123), (&param_124), (&param_125));
    let _e362 = (*layer_5)[3u];
    let _e365 = (*layer_5)[1u];
    let _e369 = (*l_2)[1u];
    depth_1 = ((((_e360 * _e362) * _e365) * 0.6f) / _e369);
    let _e371 = depth_1;
    let _e375 = (*motion_1)[3u];
    return mix(1f, exp(-(_e371)), _e375);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_13: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_3: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var clouds: f32;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: vec4<f32>;
    var param_132: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var b_2: vec3<f32>;
    var local_16: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var mapped: f32;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var local_17: f32;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec2<f32>;
    var phi_1966_: bool;

    let _e347 = unnamed_1.sun;
    param_126 = _e347.xyz;
    param_127 = vec3<f32>(0f, 0f, 0f);
    let _e349 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    l_3 = _e349;
    let _e350 = world;
    param_128 = _e350;
    let _e351 = l_3;
    param_129 = _e351;
    let _e354 = unnamed_1.camera[3u];
    param_130 = _e354;
    let _e356 = unnamed.cloudLayer;
    param_131 = _e356;
    let _e358 = unnamed.cloudMotion;
    param_132 = _e358;
    let _e359 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_128), (&param_129), (&param_130), (&param_131), (&param_132));
    clouds = _e359;
    phi_1966_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e363 = unnamed.cascadeView[3u];
        phi_1966_ = (_e363 < 0.5f);
    }
    let _e366 = phi_1966_;
    if _e366 {
        let _e368 = unnamed_1.drawLightProjection;
        let _e369 = world;
        let _e370 = surfaceNormal;
        let _e372 = (_e369 + (_e370 * 0.022f));
        shadowCoord = (_e368 * vec4<f32>(_e372.x, _e372.y, _e372.z, 1f)).xyz;
        let _e379 = shadowCoord;
        let _e383 = ((_e379.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e383.x;
        shadowCoord[1u] = _e383.y;
        let _e388 = (*through);
        if (_e388 > 0f) {
            let _e390 = shadowCoord;
            let _e392 = unnamed_1.drawLightProjection;
            let _e393 = l_3;
            let _e394 = (*through);
            let _e395 = (_e393 * _e394);
            param_133 = (_e390 + ((_e392 * vec4<f32>(_e395.x, _e395.y, _e395.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e404 = visibility_u0028_vf3_u003b((&param_133));
            let _e405 = clouds;
            return (_e404 * _e405);
        }
        let _e407 = shadowCoord;
        param_134 = _e407;
        let _e408 = visibility_u0028_vf3_u003b((&param_134));
        let _e409 = clouds;
        return (_e408 * _e409);
    }
    let _e411 = (*n_13);
    let _e412 = l_3;
    if (dot(_e411, _e412) < 0f) {
        let _e415 = (*n_13);
        local_16 = -(_e415);
    } else {
        let _e417 = (*n_13);
        local_16 = _e417;
    }
    let _e418 = local_16;
    b_2 = _e418;
    let _e419 = (*through);
    if (_e419 > 0f) {
        let _e421 = world;
        let _e422 = l_3;
        let _e423 = (*through);
        param_135 = (_e421 + (_e422 * _e423));
        let _e426 = b_2;
        param_136 = _e426;
        let _e427 = (*dpdx_2);
        param_137 = _e427;
        let _e428 = (*dpdy_2);
        param_138 = _e428;
        let _e429 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_135), (&param_136), (&param_137), (&param_138));
        let _e430 = clouds;
        return (_e429 * _e430);
    }
    let _e432 = world;
    param_139 = _e432;
    let _e433 = b_2;
    param_140 = _e433;
    let _e434 = (*dpdx_2);
    param_141 = _e434;
    let _e435 = (*dpdy_2);
    param_142 = _e435;
    let _e436 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_139), (&param_140), (&param_141), (&param_142));
    let _e437 = clouds;
    return (_e436 * _e437);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_153: vec2<f32>;
    var center_1: vec2<f32>;
    var param_154: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_18: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e323 = layer_6;
        if (_e323 < 2i) {
            let _e325 = (*xz_1);
            let _e327 = layer_6;
            let _e330 = layer_6;
            p_13 = ((_e325 * 3.1f) + vec2<f32>((f32(_e327) * 17.3f), (f32(_e330) * 7.9f)));
            let _e335 = p_13;
            cell_3 = floor(_e335);
            let _e337 = cell_3;
            let _e338 = layer_6;
            param_153 = (_e337 + vec2((f32(_e338) * 31f)));
            let _e343 = hash21_u0028_vf2_u003b((&param_153));
            seed = _e343;
            let _e344 = cell_3;
            let _e347 = seed;
            let _e348 = cell_3;
            param_154 = (_e348 + vec2(5.7f));
            let _e351 = hash21_u0028_vf2_u003b((&param_154));
            center_1 = ((_e344 + vec2(0.25f)) + (vec2<f32>(_e347, _e351) * 0.5f));
            let _e355 = (*time_2);
            let _e357 = seed;
            age = fract(((_e355 * 1.1f) + (_e357 * 7.3f)));
            let _e361 = p_13;
            let _e362 = center_1;
            d_8 = (_e361 - _e362);
            let _e364 = d_8;
            r_3 = length(_e364);
            let _e366 = r_3;
            let _e367 = age;
            ring = (_e366 - (_e367 * 0.45f));
            let _e370 = ring;
            let _e373 = ring;
            let _e375 = ring;
            let _e380 = age;
            wave = ((sin((_e370 * 42f)) * exp(((-(_e373) * _e375) * 160f))) * (1f - _e380));
            let _e383 = r_3;
            if (_e383 > 0.0001f) {
                let _e385 = d_8;
                let _e386 = r_3;
                let _e389 = wave;
                local_18 = ((_e385 / vec2(_e386)) * _e389);
            } else {
                local_18 = vec2<f32>(0f, 0f);
            }
            let _e391 = local_18;
            let _e392 = slope_1;
            slope_1 = (_e392 + _e391);
            continue;
        } else {
            break;
        }
        continuing {
            let _e394 = layer_6;
            layer_6 = (_e394 + 1i);
        }
    }
    let _e396 = slope_1;
    return (_e396 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_155: vec3<f32>;
    var cover_2: f32;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: i32;
    var wet: f32;
    var snow: f32;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_162: vec2<f32>;
    var param_163: vec2<f32>;
    var param_164: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_19: vec2<f32>;
    var param_165: vec2<f32>;
    var param_166: f32;
    var level: f32;
    var lying: f32;
    var param_167: vec2<f32>;

    let _e341 = world;
    param_155 = _e341;
    let _e342 = shelterCover_u0028_vf3_u003b((&param_155));
    boxes = _e342;
    let _e343 = boxes;
    let _e344 = world;
    param_156 = _e344;
    let _e345 = (*geometric);
    param_157 = _e345;
    param_158 = 0i;
    let _e346 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_156), (&param_157), (&param_158));
    cover_2 = max(_e343, _e346);
    let _e351 = unnamed.weatherData[0i][0u];
    let _e355 = unnamed.weatherData[1i][0u];
    let _e356 = cover_2;
    wet = mix(_e351, _e355, _e356);
    snow = 0f;
    let _e361 = unnamed.weatherData[0i][2u];
    let _e365 = unnamed.weatherData[1i][1u];
    if ((_e361 + _e365) > 0f) {
        let _e371 = unnamed.weatherData[0i][2u];
        let _e375 = unnamed.weatherData[1i][1u];
        let _e376 = boxes;
        let _e377 = world;
        param_159 = _e377;
        let _e378 = (*geometric);
        param_160 = _e378;
        param_161 = 1i;
        let _e379 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_159), (&param_160), (&param_161));
        snow = mix(_e371, _e375, max(_e376, _e379));
    }
    let _e385 = unnamed.weatherData[0i][1u];
    let _e386 = cover_2;
    puddles = (_e385 * (1f - _e386));
    let _e392 = unnamed.weatherData[20i][3u];
    let _e393 = cover_2;
    rings = (_e392 * (1f - _e393));
    let _e397 = (*geometric)[1u];
    up = clamp(_e397, 0f, 1f);
    let _e399 = world;
    let _e404 = unnamed.weatherData[2i][3u];
    xz_2 = (_e399.xz / vec2(max(_e404, 0.001f)));
    let _e408 = xz_2;
    param_162 = _e408;
    let _e409 = noise2_u0028_vf2_u003b((&param_162));
    let _e411 = xz_2;
    param_163 = ((_e411 * 2.7f) + vec2(3.1f));
    let _e415 = noise2_u0028_vf2_u003b((&param_163));
    let _e418 = xz_2;
    param_164 = ((_e418 * 7.3f) + vec2(1.7f));
    let _e422 = noise2_u0028_vf2_u003b((&param_164));
    pattern = (((0.62f * _e409) + (0.26f * _e415)) + (0.12f * _e422));
    let _e425 = wet;
    if (_e425 > 0f) {
        let _e427 = wet;
        let _e428 = up;
        let _e432 = pattern;
        w_1 = ((_e427 * (0.45f + (0.55f * _e428))) * (0.85f + (0.3f * _e432)));
        let _e436 = w_1;
        w_1 = clamp(_e436, 0f, 1f);
        let _e438 = w_1;
        let _e440 = (*metallic_3);
        let _e444 = (*base_4);
        (*base_4) = (_e444 * (1f - ((0.5f * _e438) * (1f - _e440))));
        let _e446 = (*roughness_5);
        let _e447 = (*roughness_5);
        let _e449 = w_1;
        (*roughness_5) = mix(_e446, min(_e447, 0.12f), _e449);
    }
    let _e451 = puddles;
    let _e453 = up;
    if ((_e451 > 0f) && (_e453 > 0.9f)) {
        let _e456 = puddles;
        let _e459 = puddles;
        let _e462 = pattern;
        let _e465 = up;
        water = (smoothstep(((1f - _e456) - 0.04f), ((1f - _e459) + 0.04f), (1f - _e462)) * smoothstep(0.9f, 0.97f, _e465));
        let _e468 = water;
        let _e470 = (*metallic_3);
        let _e474 = (*base_4);
        (*base_4) = (_e474 * (1f - ((0.35f * _e468) * (1f - _e470))));
        let _e476 = (*metallic_3);
        let _e477 = water;
        (*metallic_3) = mix(_e476, 0f, _e477);
        let _e479 = (*roughness_5);
        let _e480 = water;
        (*roughness_5) = mix(_e479, 0.02f, _e480);
        let _e482 = (*ao_2);
        let _e483 = water;
        (*ao_2) = mix(_e482, 1f, _e483);
        let _e485 = rings;
        if (_e485 > 0f) {
            let _e487 = rings;
            let _e488 = world;
            param_165 = _e488.xz;
            let _e492 = unnamed_1.camera[3u];
            param_166 = _e492;
            let _e493 = ripples_u0028_vf2_u003b_f1_u003b((&param_165), (&param_166));
            local_19 = (_e493 * _e487);
        } else {
            local_19 = vec2<f32>(0f, 0f);
        }
        let _e495 = local_19;
        slope_2 = _e495;
        let _e496 = (*n_14);
        let _e498 = slope_2[0u];
        let _e501 = slope_2[1u];
        let _e505 = water;
        (*n_14) = normalize(mix(_e496, normalize(vec3<f32>(-(_e498), 1f, -(_e501))), vec3(_e505)));
    }
    let _e509 = snow;
    if (_e509 > 0f) {
        let _e511 = up;
        level = smoothstep(0.1f, 0.7f, _e511);
        let _e513 = level;
        let _e514 = snow;
        let _e517 = snow;
        let _e520 = pattern;
        let _e523 = world;
        param_167 = (_e523.xz * 9.1f);
        let _e526 = noise2_u0028_vf2_u003b((&param_167));
        lying = (_e513 * smoothstep(((1f - _e514) - 0.1f), ((1f - _e517) + 0.1f), ((1f - (0.5f * _e520)) - (0.5f * _e526))));
        let _e531 = lying;
        snowCover = _e531;
        let _e532 = (*base_4);
        let _e533 = lying;
        (*base_4) = mix(_e532, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e533));
        let _e536 = (*metallic_3);
        let _e537 = lying;
        (*metallic_3) = mix(_e536, 0f, _e537);
        let _e539 = (*roughness_5);
        let _e540 = lying;
        (*roughness_5) = mix(_e539, 0.7f, _e540);
        let _e542 = (*ao_2);
        let _e543 = lying;
        (*ao_2) = mix(_e542, 1f, _e543);
        let _e545 = (*n_14);
        let _e546 = (*geometric);
        let _e547 = lying;
        (*n_14) = normalize(mix(_e545, _e546, vec3(_e547)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_15: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_20: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;

    let _e322 = world;
    let _e323 = dpdx(_e322);
    dx = _e323;
    let _e324 = world;
    let _e325 = dpdy(_e324);
    dy = _e325;
    let _e326 = coord;
    let _e327 = dpdx(_e326);
    uvX = _e327;
    let _e328 = coord;
    let _e329 = dpdy(_e328);
    uvY = _e329;
    let _e331 = uvX[0u];
    let _e333 = uvY[1u];
    let _e336 = uvX[1u];
    let _e338 = uvY[0u];
    det_1 = ((_e331 * _e333) - (_e336 * _e338));
    let _e341 = det_1;
    let _e342 = det_1;
    let _e344 = uvX;
    let _e345 = uvX;
    let _e348 = uvY;
    let _e349 = uvY;
    if ((_e341 * _e342) <= ((0.0000000001f * dot(_e344, _e345)) * dot(_e348, _e349))) {
        let _e353 = (*n_15);
        return _e353;
    }
    let _e354 = dx;
    let _e356 = uvY[1u];
    let _e358 = dy;
    let _e360 = uvX[1u];
    let _e363 = det_1;
    du = (((_e354 * _e356) - (_e358 * _e360)) * sign(_e363));
    let _e366 = dy;
    let _e368 = uvX[0u];
    let _e370 = dx;
    let _e372 = uvY[0u];
    let _e375 = det_1;
    dv = (((_e366 * _e368) - (_e370 * _e372)) * sign(_e375));
    let _e378 = du;
    let _e379 = (*n_15);
    let _e380 = (*n_15);
    let _e381 = du;
    tangent = (_e378 - (_e379 * dot(_e380, _e381)));
    let _e385 = tangent;
    let _e386 = tangent;
    let _e388 = du;
    let _e389 = du;
    if (dot(_e385, _e386) <= (0.0000000001f * dot(_e388, _e389))) {
        let _e393 = (*n_15);
        return _e393;
    }
    let _e394 = tangent;
    tangent = normalize(_e394);
    let _e396 = (*n_15);
    let _e397 = tangent;
    bitangent = cross(_e396, _e397);
    let _e399 = bitangent;
    let _e400 = dv;
    handedness = dot(_e399, _e400);
    let _e402 = handedness;
    let _e403 = handedness;
    let _e405 = dv;
    let _e406 = dv;
    if ((_e402 * _e403) <= (0.0000000001f * dot(_e405, _e406))) {
        let _e410 = (*n_15);
        return _e410;
    }
    let _e411 = (*sampleRGB);
    local_20 = ((_e411 * 2f) - vec3(1f));
    let _e417 = unnamed_1.emissionNormal[3u];
    let _e418 = local_20;
    let _e420 = (_e418.xy * _e417);
    local_20[0u] = _e420.x;
    local_20[1u] = _e420.y;
    let _e425 = tangent;
    let _e427 = local_20[0u];
    let _e429 = bitangent;
    let _e430 = handedness;
    let _e434 = local_20[1u];
    let _e437 = (*n_15);
    let _e439 = local_20[2u];
    param_168 = (((_e425 * _e427) + ((_e429 * sign(_e430)) * _e434)) + (_e437 * _e439));
    let _e442 = (*n_15);
    param_169 = _e442;
    let _e443 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    return _e443;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_6: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var l_4: vec3<f32>;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var local_21: f32;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec2<f32>;
    var param_194: f32;
    var param_195: vec3<f32>;
    var param_196: f32;
    var param_197: f32;
    var param_198: f32;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var first_2: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_22: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_202: i32;
    var entry: vec2<f32>;
    var local_23: vec2<f32>;
    var k_2: i32;
    var item: i32;
    var i_7: i32;
    var param_203: i32;
    var offset_12: i32;
    var source: vec4<f32>;
    var param_204: i32;
    var intensity_1: vec4<f32>;
    var param_205: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_206: i32;
    var settings_1: vec4<f32>;
    var param_207: i32;
    var angle: f32;
    var param_208: f32;
    var param_209: bool;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var param_213: f32;
    var reflected: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var param_216: f32;
    var param_217: f32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: f32;
    var param_223: f32;
    var param_224: f32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: f32;
    var param_230: f32;
    var param_231: f32;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: f32;
    var param_237: f32;
    var param_238: vec3<f32>;
    var view_1: i32;
    var param_239: i32;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: f32;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: f32;
    var radiance: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var phi_5963_: bool;
    var phi_6051_: bool;
    var phi_6059_: bool;
    var phi_6067_: bool;
    var phi_6082_: bool;

    let _e451 = unnamed_1.baseFactor;
    let _e452 = albedo;
    base_5 = (_e451 * _e452);
    let _e455 = unnamed_1.emissionNormal;
    emission = _e455.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e457 = surfaceNormal;
    param_170 = _e457;
    param_171 = vec3<f32>(0f, 1f, 0f);
    let _e458 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_170), (&param_171));
    n_16 = _e458;
    let _e459 = cardWorld_1;
    let _e460 = dpdx(_e459);
    dpdx_3 = _e460;
    let _e461 = cardWorld_1;
    let _e462 = dpdy(_e461);
    dpdy_3 = _e462;
    let _e464 = gl_FragCoord_1[2u];
    let _e465 = dpdx(_e464);
    let _e467 = gl_FragCoord_1[2u];
    let _e468 = dpdy(_e467);
    depthSlope_1 = vec2<f32>(_e465, _e468);
    let _e471 = metalRoughOcclusion[3u];
    if (_e471 > 0.5f) {
        let _e473 = mapRegion;
        tile_3 = (_e473.zw * 0.5f);
        let _e476 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e476)));
        let _e481 = mapRegion;
        let _e483 = coord;
        let _e484 = tile_3;
        let _e486 = edge_3;
        let _e487 = edge_3;
        let _e488 = tile_3;
        let _e489 = edge_3;
        uv_6 = (_e481.xy + clamp((_e483 * _e484), _e486, max(_e487, (_e488 - _e489))));
        let _e494 = uv_6;
        let _e495 = textureSample(atlasTexture, atlasSampler, _e494);
        colorMap = _e495;
        let _e496 = colorMap;
        param_172 = _e496.xyz;
        let _e498 = srgbToLinear_u0028_vf3_u003b((&param_172));
        let _e500 = colorMap[3u];
        let _e505 = base_5;
        base_5 = (_e505 * vec4<f32>(_e498.x, _e498.y, _e498.z, _e500));
        let _e507 = uv_6;
        let _e509 = tile_3[0u];
        let _e512 = textureSample(atlasTexture, atlasSampler, (_e507 + vec2<f32>(_e509, 0f)));
        let _e513 = n_16;
        param_173 = _e513;
        param_174 = _e512.xyz;
        let _e515 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_173), (&param_174));
        n_16 = _e515;
        let _e516 = uv_6;
        let _e518 = tile_3[1u];
        let _e521 = textureSample(atlasTexture, atlasSampler, (_e516 + vec2<f32>(0f, _e518)));
        orm = _e521.xyz;
        let _e523 = uv_6;
        let _e524 = tile_3;
        let _e526 = textureSample(atlasTexture, atlasSampler, (_e523 + _e524));
        param_175 = _e526.xyz;
        let _e528 = srgbToLinear_u0028_vf3_u003b((&param_175));
        let _e529 = emission;
        emission = (_e529 * _e528);
    }
    let _e531 = bakedMaterial;
    orm = _e531.xyz;
    let _e534 = metalRoughOcclusion[0u];
    let _e536 = orm[2u];
    metallic_4 = clamp((_e534 * _e536), 0f, 1f);
    let _e540 = metalRoughOcclusion[1u];
    let _e542 = orm[1u];
    roughness_6 = clamp((_e540 * _e542), 0.045f, 1f);
    let _e546 = orm[0u];
    let _e548 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e546, _e548);
    let _e551 = unnamed_1.drawThin;
    thin = _e551.xyz;
    let _e554 = bakedMaterial[3u];
    let _e555 = thin;
    thin = (_e555 * _e554);
    let _e560 = unnamed.weatherData[1i][3u];
    let _e561 = (_e560 > 0f);
    phi_5963_ = _e561;
    if !(_e561) {
        let _e565 = unnamed.weatherData[0i];
        let _e568 = unnamed.weatherData[0i];
        let _e573 = unnamed.weatherData[1i][0u];
        let _e578 = unnamed.weatherData[1i][1u];
        phi_5963_ = (((dot(_e565, _e568) + _e573) + _e578) > 0f);
    }
    let _e582 = phi_5963_;
    weather = _e582;
    if NO_WEATHER {
        weather = false;
    }
    let _e583 = weather;
    if _e583 {
        let _e584 = base_5;
        b_3 = _e584.xyz;
        let _e586 = surfaceNormal;
        param_176 = _e586;
        param_177 = vec3<f32>(0f, 1f, 0f);
        let _e587 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
        let _e588 = b_3;
        param_178 = _e588;
        let _e589 = metallic_4;
        param_179 = _e589;
        let _e590 = roughness_6;
        param_180 = _e590;
        let _e591 = ao_3;
        param_181 = _e591;
        let _e592 = n_16;
        param_182 = _e592;
        param_183 = _e587;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
        let _e593 = param_178;
        b_3 = _e593;
        let _e594 = param_179;
        metallic_4 = _e594;
        let _e595 = param_180;
        roughness_6 = _e595;
        let _e596 = param_181;
        ao_3 = _e596;
        let _e597 = param_182;
        n_16 = _e597;
        let _e598 = b_3;
        base_5[0u] = _e598.x;
        base_5[1u] = _e598.y;
        base_5[2u] = _e598.z;
    }
    let _e605 = base_5;
    shadedBase = _e605.xyz;
    let _e607 = metallic_4;
    let _e609 = snowCover;
    let _e612 = thin;
    thin = (_e612 * ((1f - _e607) * (1f - _e609)));
    let _e614 = thin;
    translucent = any((_e614 > vec3<f32>(0f, 0f, 0f)));
    let _e617 = shadedBase;
    let _e618 = thin;
    let _e623 = shadedBase;
    shadedBase = (_e623 / max(vec3<f32>(1f, 1f, 1f), (_e617 * (vec3(1f) + _e618))));
    let _e625 = shadedBase;
    let _e626 = thin;
    farBase = (_e625 * _e626);
    let _e629 = unnamed_1.camera;
    let _e631 = world;
    param_184 = (_e629.xyz - _e631);
    let _e633 = n_16;
    param_185 = _e633;
    let _e634 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_184), (&param_185));
    v_9 = _e634;
    let _e636 = unnamed_1.sun;
    param_186 = _e636.xyz;
    param_187 = vec3<f32>(0f, 0f, 0f);
    let _e638 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_186), (&param_187));
    l_4 = _e638;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6051_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e642 = unnamed.cascadeView[3u];
        phi_6051_ = (_e642 < 0.5f);
    }
    let _e645 = phi_6051_;
    phi_6059_ = _e645;
    if !(_e645) {
        let _e647 = n_16;
        let _e648 = l_4;
        phi_6059_ = (dot(_e647, _e648) > 0f);
    }
    let _e652 = phi_6059_;
    let _e653 = translucent;
    let _e654 = (_e652 || _e653);
    phi_6067_ = _e654;
    if !(_e654) {
        let _e656 = debugView_u0028_();
        phi_6067_ = (_e656 == 9i);
    }
    let _e659 = phi_6067_;
    if _e659 {
        let _e660 = surfaceNormal;
        param_188 = _e660;
        let _e661 = n_16;
        param_189 = _e661;
        let _e662 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_188), (&param_189));
        let _e663 = translucent;
        phi_6082_ = _e663;
        if _e663 {
            let _e664 = n_16;
            let _e665 = l_4;
            phi_6082_ = (dot(_e664, _e665) < 0f);
        }
        let _e669 = phi_6082_;
        if _e669 {
            let _e672 = unnamed_1.drawThin[3u];
            local_21 = _e672;
        } else {
            local_21 = 0f;
        }
        param_190 = _e662;
        let _e673 = dpdx_3;
        param_191 = _e673;
        let _e674 = dpdy_3;
        param_192 = _e674;
        let _e675 = depthSlope_1;
        param_193 = _e675;
        let _e676 = local_21;
        param_194 = _e676;
        let _e677 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194));
        shadow_1 = _e677;
        let _e678 = shadow_1;
        if (_e678 > 0f) {
            let _e680 = shadedBase;
            param_195 = _e680;
            let _e681 = metallic_4;
            param_196 = _e681;
            let _e682 = roughness_6;
            param_197 = _e682;
            param_198 = 1f;
            let _e683 = n_16;
            param_199 = _e683;
            let _e684 = v_9;
            param_200 = _e684;
            let _e685 = l_4;
            param_201 = _e685;
            let _e686 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_195), (&param_196), (&param_197), (&param_198), (&param_199), (&param_200), (&param_201));
            direct_1 = _e686;
            let _e687 = translucent;
            if _e687 {
                let _e688 = farBase;
                let _e689 = n_16;
                let _e690 = l_4;
                let _e696 = direct_1;
                direct_1 = (_e696 + (_e688 * (0.96f * max(-(dot(_e689, _e690)), 0f))));
            }
            let _e700 = unnamed.skyLight[0i];
            let _e702 = shadow_1;
            let _e704 = direct_1;
            direct_1 = (_e704 * (_e700.xyz * _e702));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e709 = unnamed.localLights[0i][0u];
    clustered = (_e709 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e711 = clustered;
    if _e711 {
        let _e714 = unnamed.localLights[1i];
        grid_3 = _e714;
        let _e717 = unnamed.localLights[2i];
        slices = _e717;
        let _e718 = screenPosition;
        let _e721 = screenPosition[2u];
        ndc_5 = (_e718.xy / vec2(_e721));
        let _e724 = ndc_5;
        let _e728 = grid_3;
        let _e732 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e724 * 0.5f) + vec2(0.5f)) * _e728.xy)), vec2<f32>(0f, 0f), (_e732.xy - vec2(1f))));
        let _e738 = world;
        let _e740 = unnamed_1.camera;
        range_1 = length((_e738 - _e740.xyz));
        let _e744 = range_1;
        let _e746 = slices[0u];
        if (_e744 <= _e746) {
            local_22 = 0i;
        } else {
            let _e748 = range_1;
            let _e750 = slices[0u];
            let _e754 = slices[1u];
            local_22 = i32(floor((log((_e748 / _e750)) * _e754)));
        }
        let _e758 = local_22;
        slice = _e758;
        let _e759 = slice;
        let _e761 = grid_3[2u];
        if (_e759 < i32(_e761)) {
            let _e764 = slice;
            let _e766 = grid_3[1u];
            let _e770 = tile_4[1u];
            let _e773 = grid_3[0u];
            let _e777 = tile_4[0u];
            cluster = ((((_e764 * i32(_e766)) + _e770) * i32(_e773)) + _e777);
            let _e780 = grid_3[3u];
            let _e782 = cluster;
            param_202 = (i32(_e780) + (_e782 / 2i));
            let _e785 = lightTexel_u0028_i1_u003b((&param_202));
            ranges = _e785;
            let _e786 = cluster;
            if ((_e786 & 1i) == 0i) {
                let _e789 = ranges;
                local_23 = _e789.xy;
            } else {
                let _e791 = ranges;
                local_23 = _e791.zw;
            }
            let _e793 = local_23;
            entry = _e793;
            let _e795 = entry[0u];
            first_2 = i32(_e795);
            let _e798 = entry[1u];
            count_5 = i32(_e798);
        }
    }
    k_2 = 0i;
    loop {
        let _e800 = k_2;
        let _e801 = count_5;
        if (_e800 < _e801) {
            let _e803 = first_2;
            let _e804 = k_2;
            item = (_e803 + _e804);
            let _e809 = unnamed.localLights[2i][2u];
            let _e811 = item;
            param_203 = (i32(_e809) + (_e811 / 4i));
            let _e814 = lightTexel_u0028_i1_u003b((&param_203));
            let _e815 = item;
            let _e816 = (_e815 & 3i);
            i_7 = i32(select(select(select(_e814[0i], _e814[1i], (1i == _e816)), _e814[2i], (2i == _e816)), _e814[3i], (3i == _e816)));
            let _e832 = i_7;
            offset_12 = (4i * _e832);
            let _e834 = offset_12;
            param_204 = _e834;
            let _e835 = lightTexel_u0028_i1_u003b((&param_204));
            source = _e835;
            let _e836 = offset_12;
            param_205 = (_e836 + 1i);
            let _e838 = lightTexel_u0028_i1_u003b((&param_205));
            intensity_1 = _e838;
            let _e839 = intensity_1;
            if !(any((_e839.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e844 = source;
            let _e846 = world;
            delta = (_e844.xyz - _e846);
            let _e848 = delta;
            let _e849 = delta;
            d2_ = dot(_e848, _e849);
            let _e852 = source[3u];
            let _e854 = source[3u];
            r2_ = (_e852 * _e854);
            let _e856 = d2_;
            let _e858 = d2_;
            let _e859 = r2_;
            if ((_e856 <= 0.00000000000000000001f) || (_e858 >= _e859)) {
                continue;
            }
            let _e862 = delta;
            let _e863 = d2_;
            toward = (_e862 * inverseSqrt(_e863));
            let _e866 = n_16;
            let _e867 = toward;
            let _e870 = translucent;
            if ((dot(_e866, _e867) <= 0f) && !(_e870)) {
                continue;
            }
            let _e873 = d2_;
            let _e874 = r2_;
            ratio = (_e873 / _e874);
            let _e876 = ratio;
            let _e877 = ratio;
            cutoff = max(0f, (1f - (_e876 * _e877)));
            let _e881 = cutoff;
            let _e882 = cutoff;
            let _e884 = d2_;
            attenuation = ((_e881 * _e882) / max(_e884, 0.0001f));
            let _e888 = intensity_1[3u];
            spot_1 = (_e888 > 0.5f);
            let _e890 = offset_12;
            param_206 = (_e890 + 2i);
            let _e892 = lightTexel_u0028_i1_u003b((&param_206));
            cone = _e892;
            let _e893 = offset_12;
            param_207 = (_e893 + 3i);
            let _e895 = lightTexel_u0028_i1_u003b((&param_207));
            settings_1 = _e895;
            let _e896 = spot_1;
            if _e896 {
                let _e897 = cone;
                let _e899 = toward;
                angle = dot(_e897.xyz, -(_e899));
                let _e902 = angle;
                let _e904 = cone[3u];
                if (_e902 <= _e904) {
                    continue;
                }
                let _e907 = settings_1[0u];
                let _e909 = cone[3u];
                if (_e907 > _e909) {
                    let _e912 = cone[3u];
                    let _e914 = settings_1[0u];
                    let _e915 = angle;
                    let _e917 = attenuation;
                    attenuation = (_e917 * smoothstep(_e912, _e914, _e915));
                }
            }
            let _e920 = settings_1[1u];
            if (_e920 > 0.5f) {
                let _e922 = d2_;
                let _e925 = settings_1[1u];
                param_208 = _e925;
                let _e926 = spot_1;
                param_209 = _e926;
                let _e927 = source;
                param_210 = _e927.xyz;
                let _e929 = toward;
                param_211 = _e929;
                param_212 = sqrt(_e922);
                let _e931 = cone[3u];
                param_213 = _e931;
                let _e932 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_208), (&param_209), (&param_210), (&param_211), (&param_212), (&param_213));
                let _e933 = attenuation;
                attenuation = (_e933 * _e932);
            }
            let _e935 = shadedBase;
            param_214 = _e935;
            let _e936 = metallic_4;
            param_215 = _e936;
            let _e937 = roughness_6;
            param_216 = _e937;
            let _e939 = settings_1[3u];
            param_217 = _e939;
            let _e940 = n_16;
            param_218 = _e940;
            let _e941 = v_9;
            param_219 = _e941;
            let _e942 = toward;
            param_220 = _e942;
            let _e943 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220));
            reflected = _e943;
            let _e944 = translucent;
            if _e944 {
                let _e945 = farBase;
                let _e946 = n_16;
                let _e947 = toward;
                let _e953 = reflected;
                reflected = (_e953 + (_e945 * (0.96f * max(-(dot(_e946, _e947)), 0f))));
            }
            let _e955 = reflected;
            let _e956 = intensity_1;
            let _e959 = attenuation;
            let _e962 = direct_1;
            direct_1 = (_e962 + ((_e955 * _e956.xyz) * (_e959 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e964 = k_2;
            k_2 = (_e964 + 1i);
        }
    }
    let _e966 = shadedBase;
    param_221 = _e966;
    let _e967 = metallic_4;
    param_222 = _e967;
    let _e968 = roughness_6;
    param_223 = _e968;
    let _e969 = ao_3;
    param_224 = _e969;
    let _e970 = n_16;
    param_225 = _e970;
    let _e971 = v_9;
    param_226 = _e971;
    let _e972 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226), (&param_227));
    let _e973 = param_227;
    reflection_2 = _e973;
    ambient_1 = _e972;
    let _e974 = translucent;
    if _e974 {
        let _e975 = n_16;
        let _e977 = farBase;
        param_228 = _e977;
        param_229 = 0f;
        param_230 = 1f;
        let _e978 = ao_3;
        param_231 = _e978;
        param_232 = -(_e975);
        let _e979 = v_9;
        param_233 = _e979;
        let _e980 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234));
        let _e981 = param_234;
        mirrored = _e981;
        behind_1 = _e980;
        let _e982 = behind_1;
        let _e983 = mirrored;
        let _e985 = ambient_1;
        ambient_1 = (_e985 + (_e982 - _e983));
    }
    let _e987 = shadedBase;
    param_235 = _e987;
    let _e988 = metallic_4;
    param_236 = _e988;
    let _e989 = ao_3;
    param_237 = _e989;
    let _e990 = n_16;
    param_238 = _e990;
    let _e991 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_235), (&param_236), (&param_237), (&param_238));
    flash_1 = _e991;
    let _e992 = debugView_u0028_();
    view_1 = _e992;
    let _e993 = view_1;
    if (_e993 != 0i) {
        let _e995 = direct_1;
        let _e996 = flash_1;
        let _e1000 = unnamed_1.sun[3u];
        let _e1002 = ambient_1;
        let _e1003 = reflection_2;
        let _e1007 = unnamed_1.sun[3u];
        let _e1009 = reflection_2;
        let _e1012 = unnamed_1.sun[3u];
        let _e1014 = view_1;
        param_239 = _e1014;
        let _e1015 = base_5;
        param_240 = _e1015.xyz;
        let _e1017 = n_16;
        param_241 = _e1017;
        let _e1018 = roughness_6;
        param_242 = _e1018;
        param_243 = ((_e995 + _e996) * _e1000);
        param_244 = ((_e1002 - _e1003) * _e1007);
        param_245 = (_e1009 * _e1012);
        let _e1019 = shadow_1;
        param_246 = _e1019;
        let _e1020 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245), (&param_246));
        return _e1020;
    }
    let _e1021 = flash_1;
    let _e1022 = ambient_1;
    ambient_1 = (_e1022 + _e1021);
    let _e1024 = direct_1;
    let _e1025 = ambient_1;
    let _e1027 = emission;
    param_247 = ((_e1024 + _e1025) + _e1027);
    let _e1029 = applyHaze_u0028_vf3_u003b((&param_247));
    let _e1032 = unnamed_1.sun[3u];
    radiance = (_e1029 * _e1032);
    let _e1035 = surfaceMode[1u];
    if (_e1035 > 0.5f) {
        let _e1037 = radiance;
        let _e1040 = clamp(_e1037, vec3(0f), vec3(65504f));
        let _e1042 = base_5[3u];
        return vec4<f32>(_e1040.x, _e1040.y, _e1040.z, _e1042);
    }
    let _e1047 = radiance;
    param_248 = _e1047;
    let _e1048 = linearToSrgb_u0028_vf3_u003b((&param_248));
    let _e1050 = base_5[3u];
    return vec4<f32>(_e1048.x, _e1048.y, _e1048.z, _e1050);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_4: u32;

    let _e310 = (*p_14);
    let _e313 = unnamed_1.impostorTile[0u];
    let _e317 = unnamed_1.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e310 * _e313) / vec3((6f * _e317))))) + vec3(512i));
    let _e326 = cell_4[0u];
    let _e330 = cell_4[1u];
    let _e335 = cell_4[2u];
    h_4 = (((bitcast<u32>(_e326) * 2654435761u) ^ (bitcast<u32>(_e330) * 2246822519u)) ^ (bitcast<u32>(_e335) * 3266489917u));
    let _e339 = h_4;
    let _e340 = h_4;
    h_4 = ((_e339 ^ (_e340 >> u32(15i))) * 2146121005u);
    let _e345 = h_4;
    let _e346 = h_4;
    h_4 = ((_e345 ^ (_e346 >> u32(14i))) * 2221713035u);
    let _e351 = h_4;
    let _e352 = h_4;
    return (f32(((_e351 ^ (_e352 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_6: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e311 = (*lod);
    let _e316 = unnamed_1.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e311)))) / _e316.xy);
    let _e320 = (*cell_5);
    let _e321 = (*at_6);
    let _e322 = inset;
    let _e323 = inset;
    let _e330 = unnamed_1.impostorShape[1u];
    let _e333 = unnamed_1.impostorShape[2u];
    let _e336 = unnamed_1.impostorTile[3u];
    return ((_e320 + clamp(_e321, _e322, (vec2(1f) - _e323))) / vec2<f32>(_e330, (_e333 * (1f + _e336))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_6: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_9: vec3<f32>;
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
    var uv_7: vec2<f32>;
    var depth_2: f32;
    var param_249: vec2<f32>;
    var param_250: vec2<f32>;
    var param_251: f32;
    var reach_2: f32;
    var place_1: vec2<f32>;
    var param_252: vec2<f32>;
    var param_253: vec2<f32>;
    var param_254: f32;
    var base_6: vec4<f32>;
    var order: f32;
    var param_255: vec3<f32>;
    var param_256: vec2<f32>;
    var param_257: vec2<f32>;
    var param_258: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_6944_: bool;
    var phi_6978_: bool;
    var phi_6984_: bool;
    var phi_7002_: bool;
    var phi_7012_: bool;

    let _e346 = (*view_2)[3u];
    if (_e346 <= 0f) {
        return;
    }
    let _e348 = (*view_2);
    d_9 = _e348.xyz;
    let _e351 = d_9[2u];
    let _e353 = d_9[0u];
    right = normalize(vec3<f32>(_e351, 0f, -(_e353)));
    let _e357 = d_9;
    let _e358 = right;
    up_1 = cross(_e357, _e358);
    let _e360 = d_9;
    level_1 = length(_e360.xz);
    let _e365 = unnamed_1.impostorCenter[3u];
    wide = _e365;
    let _e368 = unnamed_1.impostorShape[0u];
    tall = _e368;
    let _e369 = wide;
    let _e370 = tall;
    let _e371 = level_1;
    let _e373 = wide;
    let _e375 = d_9[1u];
    size_5 = vec2<f32>(_e369, ((_e370 * _e371) + (_e373 * _e375)));
    let _e379 = wide;
    let _e380 = level_1;
    let _e382 = tall;
    let _e384 = d_9[1u];
    deep = ((_e379 * _e380) + (_e382 * _e384));
    let _e387 = (*toward_1);
    let _e388 = d_9;
    lean = max(dot(_e387, _e388), 0.3f);
    let _e391 = cardPoint_1;
    let _e392 = right;
    let _e394 = cardPoint_1;
    let _e395 = up_1;
    at_7 = vec2<f32>(dot(_e391, _e392), dot(_e394, _e395));
    let _e398 = (*toward_1);
    let _e399 = right;
    let _e401 = (*toward_1);
    let _e402 = up_1;
    along_1 = vec2<f32>(dot(_e398, _e399), dot(_e401, _e402));
    let _e405 = at_7;
    let _e407 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e405) / _e407));
    let _e410 = uv_7;
    param_249 = _e410;
    let _e411 = (*cell_6);
    param_250 = _e411;
    let _e412 = (*lod_1);
    param_251 = _e412;
    let _e413 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_249), (&param_250), (&param_251));
    let _e414 = (*lod_1);
    let _e415 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e413, _e414);
    depth_2 = ((_e415.z * 2f) - 1f);
    let _e419 = depth_2;
    let _e420 = deep;
    let _e422 = cardPoint_1;
    let _e423 = d_9;
    let _e426 = lean;
    reach_2 = (((_e419 * _e420) - dot(_e422, _e423)) / _e426);
    let _e428 = at_7;
    let _e429 = along_1;
    let _e430 = reach_2;
    let _e434 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e428 + (_e429 * _e430))) / _e434));
    let _e437 = uv_7;
    let _e439 = any((_e437 < vec2<f32>(0f, 0f)));
    phi_6944_ = _e439;
    if !(_e439) {
        let _e441 = uv_7;
        phi_6944_ = any((_e441 > vec2<f32>(1f, 1f)));
    }
    let _e445 = phi_6944_;
    if _e445 {
        return;
    }
    let _e446 = uv_7;
    place_1 = _e446;
    let _e447 = uv_7;
    param_252 = _e447;
    let _e448 = (*cell_6);
    param_253 = _e448;
    let _e449 = (*lod_1);
    param_254 = _e449;
    let _e450 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_252), (&param_253), (&param_254));
    uv_7 = _e450;
    let _e451 = uv_7;
    let _e452 = (*lod_1);
    let _e453 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e451, _e452);
    base_6 = _e453;
    order = 0f;
    let _e455 = cardAutumn_1[3u];
    let _e456 = (_e455 < 1f);
    phi_6978_ = _e456;
    if !(_e456) {
        let _e459 = viewColumns_1[3u];
        phi_6978_ = (_e459 > 0f);
    }
    let _e462 = phi_6978_;
    phi_6984_ = _e462;
    if _e462 {
        let _e464 = base_6[3u];
        phi_6984_ = (_e464 > 0f);
    }
    let _e467 = phi_6984_;
    if _e467 {
        let _e468 = cardPoint_1;
        let _e469 = (*toward_1);
        let _e470 = reach_2;
        param_255 = (_e468 + (_e469 * _e470));
        let _e473 = impostorOrder_u0028_vf3_u003b((&param_255));
        order = _e473;
    }
    let _e475 = cardAutumn_1[3u];
    let _e476 = (_e475 < 1f);
    phi_7002_ = _e476;
    if _e476 {
        let _e478 = base_6[3u];
        phi_7002_ = (_e478 > 0f);
    }
    let _e481 = phi_7002_;
    phi_7012_ = _e481;
    if _e481 {
        let _e482 = order;
        let _e486 = cardAutumn_1[3u];
        phi_7012_ = (((_e482 * 0.998f) + 0.001f) >= _e486);
    }
    let _e489 = phi_7012_;
    if _e489 {
        let _e490 = (*cell_6);
        let _e493 = unnamed_1.impostorShape[2u];
        let _e496 = place_1;
        param_256 = _e496;
        param_257 = (_e490 + vec2<f32>(0f, _e493));
        let _e497 = (*lod_1);
        param_258 = _e497;
        let _e498 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_256), (&param_257), (&param_258));
        uv_7 = _e498;
        let _e499 = uv_7;
        let _e500 = (*lod_1);
        let _e501 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e499, _e500);
        base_6 = _e501;
    }
    let _e503 = (*view_2)[3u];
    let _e505 = base_6[3u];
    weight_1 = (_e503 * _e505);
    let _e507 = weight_1;
    if (_e507 <= 0f) {
        return;
    }
    let _e509 = weight_1;
    let _e511 = (*sum).alpha;
    (*sum).alpha = (_e511 + _e509);
    let _e514 = uv_7;
    let _e515 = (*lod_1);
    let _e516 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e514, _e515);
    shape_1 = _e516;
    let _e517 = shape_1;
    tilt = ((_e517.xy * 2f) - vec2(1f));
    let _e522 = uv_7;
    let _e523 = (*lod_1);
    let _e526 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e522, max((_e523 - 1f), 0f));
    rough = _e526;
    let _e528 = viewColumns_1[3u];
    let _e530 = viewRows_1[3u];
    if ((_e528 + _e530) > 0f) {
        let _e534 = viewColumns_1[3u];
        let _e536 = order;
        turned = clamp(((_e534 * 1.6f) - (0.6f * (1f - _e536))), 0f, 1f);
        let _e542 = viewRows_1[3u];
        let _e545 = cardAutumn_1;
        let _e547 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e542)), _e545.xyz, vec3(_e547));
        let _e550 = leaf;
        let _e552 = rough[3u];
        let _e555 = base_6;
        let _e557 = (_e555.xyz * mix(vec3<f32>(1f, 1f, 1f), _e550, vec3(_e552)));
        base_6[0u] = _e557.x;
        base_6[1u] = _e557.y;
        base_6[2u] = _e557.z;
    }
    let _e564 = weight_1;
    let _e565 = base_6;
    let _e569 = (*sum).color;
    (*sum).color = (_e569 + (_e565.xyz * _e564));
    let _e572 = weight_1;
    let _e573 = right;
    let _e575 = tilt[0u];
    let _e577 = up_1;
    let _e579 = tilt[1u];
    let _e582 = d_9;
    let _e583 = tilt;
    let _e584 = tilt;
    let _e593 = (*sum).normal;
    (*sum).normal = (_e593 + ((((_e573 * _e575) + (_e577 * _e579)) + (_e582 * sqrt(max(0f, (1f - dot(_e583, _e584)))))) * _e572));
    let _e596 = weight_1;
    let _e597 = rough;
    let _e598 = _e597.xyz;
    let _e600 = shape_1[3u];
    let _e607 = (*sum).material;
    (*sum).material = (_e607 + (vec4<f32>(_e598.x, _e598.y, _e598.z, _e600) * _e596));
    let _e610 = weight_1;
    let _e611 = reach_2;
    let _e614 = (*sum).reach;
    (*sum).reach = (_e614 + (_e610 * _e611));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_259: vec4<f32>;
    var param_260: vec2<f32>;
    var param_261: vec3<f32>;
    var param_262: f32;
    var param_263: ImpostorPoint;
    var param_264: vec4<f32>;
    var param_265: vec2<f32>;
    var param_266: vec3<f32>;
    var param_267: f32;
    var param_268: ImpostorPoint;
    var param_269: vec4<f32>;
    var param_270: vec2<f32>;
    var param_271: vec3<f32>;
    var param_272: f32;
    var param_273: ImpostorPoint;
    var share_1: f32;

    let _e334 = unnamed_1.impostorTile;
    let _e339 = unnamed_1.impostorCenter[3u];
    let _e342 = unnamed_1.impostorShape[0u];
    texels = ((_e334.xy * 0.5f) / vec2<f32>(_e339, _e342));
    let _e345 = cardPoint_1;
    let _e346 = dpdx(_e345);
    dx_1 = _e346;
    let _e347 = cardPoint_1;
    let _e348 = dpdy(_e347);
    dy_1 = _e348;
    let _e349 = dx_1;
    let _e350 = dx_1;
    let _e352 = dy_1;
    let _e353 = dy_1;
    let _e360 = texels[0u];
    let _e362 = texels[1u];
    let _e369 = unnamed_1.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e349, _e350), dot(_e352, _e353)), 0.000000000001f))) + log2(max(_e360, _e362))) - 0.5f), 0f, _e369);
    let _e371 = cardEye_1;
    let _e372 = cardPoint_1;
    toward_2 = normalize((_e371 - _e372));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e376 = viewColumns_1[0u];
    let _e378 = viewRows_1[0u];
    let _e380 = view0_1;
    param_259 = _e380;
    param_260 = vec2<f32>(_e376, _e378);
    let _e381 = toward_2;
    param_261 = _e381;
    let _e382 = lod_2;
    param_262 = _e382;
    let _e383 = sum_1;
    param_263 = _e383;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_259), (&param_260), (&param_261), (&param_262), (&param_263));
    let _e384 = param_263;
    sum_1 = _e384;
    let _e386 = sum_1.alpha;
    let _e388 = view1_1[3u];
    let _e391 = view2_1[3u];
    if (((_e386 + _e388) + _e391) >= 0.49f) {
        let _e395 = viewColumns_1[1u];
        let _e397 = viewRows_1[1u];
        let _e399 = view1_1;
        param_264 = _e399;
        param_265 = vec2<f32>(_e395, _e397);
        let _e400 = toward_2;
        param_266 = _e400;
        let _e401 = lod_2;
        param_267 = _e401;
        let _e402 = sum_1;
        param_268 = _e402;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_264), (&param_265), (&param_266), (&param_267), (&param_268));
        let _e403 = param_268;
        sum_1 = _e403;
    }
    let _e405 = sum_1.alpha;
    let _e407 = view2_1[3u];
    if ((_e405 + _e407) >= 0.49f) {
        let _e411 = viewColumns_1[2u];
        let _e413 = viewRows_1[2u];
        let _e415 = view2_1;
        param_269 = _e415;
        param_270 = vec2<f32>(_e411, _e413);
        let _e416 = toward_2;
        param_271 = _e416;
        let _e417 = lod_2;
        param_272 = _e417;
        let _e418 = sum_1;
        param_273 = _e418;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_269), (&param_270), (&param_271), (&param_272), (&param_273));
        let _e419 = param_273;
        sum_1 = _e419;
    }
    let _e421 = sum_1.alpha;
    share_1 = (1f / max(_e421, 0.001f));
    let _e425 = sum_1.color;
    let _e426 = share_1;
    (*color) = (_e425 * _e426);
    let _e429 = sum_1.normal;
    (*normal_1) = _e429;
    let _e431 = sum_1.material;
    let _e432 = share_1;
    (*material) = (_e431 * _e432);
    let _e434 = cardPoint_1;
    let _e435 = toward_2;
    let _e437 = sum_1.reach;
    let _e438 = share_1;
    (*point) = (_e434 + (_e435 * (_e437 * _e438)));
    let _e443 = sum_1.alpha;
    return _e443;
}

fn main_1() {
    var facing_1: vec3<f32>;
    var local_24: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec4<f32>;
    var param_277: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;

    snowCover = 0f;
    let _e317 = gl_FragCoord_1;
    let _e320 = unnamed_1.pixelToNdc;
    let _e324 = unnamed_1.pixelToNdc;
    let _e326 = ((_e317.xy * _e320.xy) + _e324.zw);
    let _e329 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e326.x, _e326.y, 1f, _e329);
    let _e334 = unnamed_1.drawMaterial;
    surfaceMode = _e334;
    let _e336 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e336;
    let _e338 = unnamed_1.drawRegion;
    mapRegion = _e338;
    let _e339 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_274), (&param_275), (&param_276), (&param_277));
    let _e340 = param_274;
    albedo[0u] = _e340.x;
    albedo[1u] = _e340.y;
    albedo[2u] = _e340.z;
    let _e347 = param_275;
    facing_1 = _e347;
    let _e348 = param_276;
    bakedMaterial = _e348;
    let _e349 = param_277;
    local_24 = _e349;
    if (_e339 < 0.49f) {
        discard;
    }
    let _e351 = albedo;
    let _e353 = instanceTint_1;
    let _e354 = (_e351.xyz * _e353);
    albedo = vec4<f32>(_e354.x, _e354.y, _e354.z, 1f);
    let _e359 = turn0_1;
    let _e360 = _e359.xyz;
    let _e361 = turn1_1;
    let _e362 = _e361.xyz;
    let _e363 = turn2_1;
    let _e364 = _e363.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e360.x, _e360.y, _e360.z), vec3<f32>(_e362.x, _e362.y, _e362.z), vec3<f32>(_e364.x, _e364.y, _e364.z));
    let _e379 = turn0_1[3u];
    let _e381 = turn1_1[3u];
    let _e383 = turn2_1[3u];
    let _e385 = turn;
    let _e387 = unnamed_1.impostorCenter;
    let _e389 = local_24;
    let _e393 = swayed_1;
    world = ((vec3<f32>(_e379, _e381, _e383) + (_e385 * (_e387.xyz + _e389))) + _e393);
    let _e396 = turn[0];
    let _e398 = turn[0];
    let _e401 = turn[1];
    let _e403 = turn[1];
    let _e406 = turn[2];
    let _e408 = turn[2];
    lengths = vec3<f32>(dot(_e396, _e398), dot(_e401, _e403), dot(_e406, _e408));
    let _e411 = turn;
    let _e412 = facing_1;
    let _e413 = lengths;
    param_278 = (_e411 * (_e412 / max(_e413, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_279 = vec3<f32>(0f, 1f, 0f);
    let _e417 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
    surfaceNormal = _e417;
    let _e418 = physicalColor_u0028_();
    pixel = _e418;
    let _e419 = debugView_u0028_();
    if (_e419 == 0i) {
        let _e421 = softEdge_u0028_();
        let _e423 = pixel[3u];
        pixel[3u] = (_e423 * _e421);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_15: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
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
    var local_25: vec3<f32>;
    var clearance: f32;
    var start_1: vec4<f32>;
    var k_3: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_8: vec2<f32>;
    var center_2: vec2<f32>;
    var d_10: f32;
    var offset_13: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_15: vec3<f32>;
    var gap_2: f32;
    var phi_1359_: bool;
    var phi_1405_: bool;
    var phi_1537_: bool;
    var phi_1544_: bool;

    let _e340 = unnamed.cascadeSettings[2u];
    reach_3 = _e340;
    let _e341 = reach_3;
    let _e343 = (NO_CONTACT_SHADOWS || (_e341 <= 0f));
    phi_1359_ = _e343;
    if !(_e343) {
        let _e345 = (*n_17);
        let _e346 = (*l_5);
        phi_1359_ = (dot(_e345, _e346) <= 0f);
    }
    let _e350 = phi_1359_;
    if _e350 {
        return 1f;
    }
    let _e351 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e351));
    let _e355 = unnamed.cameraViewProjection;
    let _e356 = (*p_15);
    origin_2 = (_e355 * vec4<f32>(_e356.x, _e356.y, _e356.z, 1f));
    let _e363 = unnamed.cameraViewProjection;
    let _e364 = (*l_5);
    let _e365 = reach_3;
    let _e366 = (_e364 * _e365);
    delta_1 = (_e363 * vec4<f32>(_e366.x, _e366.y, _e366.z, 0f));
    let _e372 = origin_2;
    let _e373 = delta_1;
    end = (_e372 + _e373);
    let _e376 = origin_2[3u];
    let _e377 = (_e376 <= 0f);
    phi_1405_ = _e377;
    if !(_e377) {
        let _e380 = end[3u];
        phi_1405_ = (_e380 <= 0f);
    }
    let _e383 = phi_1405_;
    if _e383 {
        return 1f;
    }
    let _e384 = origin_2;
    let _e387 = origin_2[3u];
    screen = (_e384.xy / vec2(_e387));
    let _e390 = end;
    let _e393 = end[3u];
    let _e396 = screen;
    let _e398 = size_6;
    pixels = length((((_e390.xy / vec2(_e393)) - _e396) * (_e398 * 0.5f)));
    let _e402 = pixels;
    if (_e402 <= 1f) {
        return 1f;
    }
    let _e404 = pixels;
    weight_2 = smoothstep(1f, 4f, _e404);
    let _e406 = (*dpdx_4);
    let _e407 = (*dpdy_4);
    plane_12 = cross(_e406, _e407);
    let _e409 = plane_12;
    let _e410 = plane_12;
    area = dot(_e409, _e410);
    let _e412 = area;
    if (_e412 > 0.00000000000000000001f) {
        let _e414 = plane_12;
        let _e415 = area;
        local_25 = (_e414 * inverseSqrt(_e415));
    } else {
        let _e418 = (*n_17);
        local_25 = _e418;
    }
    let _e419 = local_25;
    plane_12 = _e419;
    let _e420 = plane_12;
    let _e421 = (*l_5);
    if (dot(_e420, _e421) < 0f) {
        let _e424 = plane_12;
        plane_12 = -(_e424);
    }
    let _e426 = reach_3;
    let _e428 = (*dpdx_4);
    let _e430 = (*dpdy_4);
    clearance = max((0.01f * _e426), (0.1f * min(length(_e428), length(_e430))));
    let _e435 = origin_2;
    let _e437 = unnamed.cameraViewProjection;
    let _e438 = plane_12;
    let _e439 = reach_3;
    let _e441 = (_e438 * (0.02f * _e439));
    start_1 = (_e435 + (_e437 * vec4<f32>(_e441.x, _e441.y, _e441.z, 0f)));
    k_3 = 1i;
    loop {
        let _e448 = k_3;
        if (_e448 <= 8i) {
            let _e450 = k_3;
            t_3 = (f32(_e450) / 8f);
            let _e453 = start_1;
            let _e454 = delta_1;
            let _e455 = t_3;
            clip_4 = (_e453 + (_e454 * _e455));
            let _e459 = clip_4[3u];
            if (_e459 <= 0f) {
                break;
            }
            let _e461 = clip_4;
            let _e464 = clip_4[3u];
            ndc_6 = (_e461.xyz / vec3(_e464));
            let _e467 = ndc_6;
            let _e471 = any((abs(_e467.xy) > vec2<f32>(1f, 1f)));
            phi_1537_ = _e471;
            if !(_e471) {
                let _e474 = ndc_6[2u];
                phi_1537_ = (_e474 < 0f);
            }
            let _e477 = phi_1537_;
            phi_1544_ = _e477;
            if !(_e477) {
                let _e480 = ndc_6[2u];
                phi_1544_ = (_e480 > 1f);
            }
            let _e483 = phi_1544_;
            if _e483 {
                break;
            }
            let _e484 = ndc_6;
            let _e489 = size_6;
            let _e491 = size_6;
            let _e498 = size_6;
            uv_8 = ((floor(clamp((((_e484.xy * 0.5f) + vec2(0.5f)) * _e489), vec2<f32>(0f, 0f), (_e491 - vec2(1f)))) + vec2(0.5f)) / _e498);
            let _e500 = uv_8;
            center_2 = ((_e500 * 2f) - vec2(1f));
            let _e505 = uv_8[1u];
            uv_8[1u] = (1f - _e505);
            let _e508 = uv_8;
            let _e509 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e508, 0f);
            d_10 = _e509.x;
            let _e511 = d_10;
            let _e513 = ndc_6[2u];
            if (_e511 >= _e513) {
                continue;
            }
            let _e515 = uv_8;
            let _e516 = size_6;
            let _e518 = gl_FragCoord_1;
            offset_13 = ((_e515 * _e516) - _e518.xy);
            let _e522 = gl_FragCoord_1[2u];
            let _e523 = (*depthSlope_2);
            let _e524 = offset_13;
            expected = (_e522 + dot(_e523, _e524));
            let _e527 = d_10;
            let _e528 = expected;
            let _e532 = offset_13[0u];
            let _e536 = offset_13[1u];
            if (abs((_e527 - _e528)) <= (0.0000004f * ((1f + abs(_e532)) + abs(_e536)))) {
                continue;
            }
            let _e542 = unnamed.cameraInverse;
            let _e543 = center_2;
            let _e544 = d_10;
            hit_2 = (_e542 * vec4<f32>(_e543.x, _e543.y, _e544, 1f));
            let _e550 = hit_2[3u];
            let _e551 = hit_2;
            let _e554 = (_e551.xyz / vec3(_e550));
            hit_2[0u] = _e554.x;
            hit_2[1u] = _e554.y;
            hit_2[2u] = _e554.z;
            let _e561 = hit_2;
            let _e563 = (*p_15);
            let _e565 = plane_12;
            let _e567 = clearance;
            if (dot((_e561.xyz - _e563), _e565) <= _e567) {
                continue;
            }
            let _e569 = (*p_15);
            let _e570 = plane_12;
            let _e572 = (*l_5);
            let _e573 = t_3;
            let _e576 = reach_3;
            q_15 = (_e569 + (((_e570 * 0.02f) + (_e572 * _e573)) * _e576));
            let _e580 = unnamed_1.camera;
            let _e582 = q_15;
            let _e585 = unnamed_1.camera;
            let _e587 = hit_2;
            gap_2 = (distance(_e580.xyz, _e582) - distance(_e585.xyz, _e587.xyz));
            let _e591 = gap_2;
            let _e592 = reach_3;
            let _e595 = gap_2;
            let _e596 = reach_3;
            if ((_e591 > (0.01f * _e592)) && (_e595 < _e596)) {
                let _e599 = k_3;
                let _e603 = weight_2;
                return mix(1f, (f32((_e599 - 1i)) / 8f), _e603);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e605 = k_3;
            k_3 = (_e605 + 1i);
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
