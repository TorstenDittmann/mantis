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

    let _e340 = screenPosition[3u];
    reach = _e340;
    let _e341 = reach;
    if (_e341 <= 0f) {
        return 1f;
    }
    let _e343 = screenPosition;
    let _e346 = screenPosition[2u];
    ndc = (_e343.xy / vec2(_e346));
    let _e349 = ndc;
    uv = ((_e349 * 0.5f) + vec2(0.5f));
    let _e354 = uv[1u];
    uv[1u] = (1f - _e354);
    let _e357 = uv;
    let _e358 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e357, 0f);
    d = _e358.x;
    let _e360 = d;
    if (_e360 >= 0.9999998f) {
        return 1f;
    }
    let _e363 = unnamed_1.cameraInverse;
    let _e364 = ndc;
    let _e365 = d;
    hit = (_e363 * vec4<f32>(_e364.x, _e364.y, _e365, 1f));
    let _e371 = hit[3u];
    let _e372 = hit;
    let _e375 = (_e372.xyz / vec3(_e371));
    hit[0u] = _e375.x;
    hit[1u] = _e375.y;
    hit[2u] = _e375.z;
    let _e382 = hit;
    let _e384 = world;
    behind = (_e382.xyz - _e384);
    let _e386 = behind;
    let _e387 = world;
    let _e389 = unnamed.camera;
    if (dot(_e386, (_e387 - _e389.xyz)) > 0f) {
        let _e394 = behind;
        local = length(_e394);
    } else {
        local = 0f;
    }
    let _e396 = local;
    gap = _e396;
    let _e397 = reach;
    let _e398 = gap;
    return smoothstep(0f, _e397, _e398);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e332 = surfaceMode[3u];
    return i32(_e332);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e332 = (*c);
    (*c) = clamp(_e332, vec3(0f), vec3(1f));
    let _e336 = (*c);
    let _e341 = (*c);
    let _e343 = (*c);
    return select(((pow(_e336, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e341 * 12.92f), (_e343 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e332 = (*c_1);
    let _e338 = (*c_1);
    let _e341 = (*c_1);
    return select(pow(((_e332 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e338 / vec3(12.92f)), (_e341 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e334 = unnamed_1.hazeColors[1i];
    let _e336 = (*light);
    let _e339 = (*light);
    return (_e334.xyz * ((0.42f * pow(_e336, 38f)) + (0.29f * pow(_e339, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e335 = unnamed.sun;
    let _e338 = unnamed.sun;
    if (dot(_e335.xyz, _e338.xyz) > 0.00000000000000000001f) {
        let _e342 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e342, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e346 = local_1;
    away = _e346;
    let _e348 = unnamed.fog;
    let _e352 = unnamed_1.hazeColors[0i];
    let _e354 = away;
    return mix(_e348.xyz, _e352.xyz, vec3(_e354));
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

    let _e342 = unnamed.fog[3u];
    if (_e342 <= 0f) {
        let _e344 = (*c_2);
        return _e344;
    }
    let _e345 = world;
    let _e347 = unnamed.camera;
    path = (_e345 - _e347.xyz);
    let _e350 = path;
    dist = length(_e350);
    let _e352 = path;
    let _e353 = dist;
    let _e358 = unnamed.sun;
    light_2 = max(0f, dot((_e352 / vec3(max(_e353, 0.001f))), _e358.xyz));
    let _e364 = unnamed.fog[3u];
    let _e366 = dist;
    let _e371 = world[1u];
    air = (1f - exp(((-(_e364) * max(0f, (_e366 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e371 * 0.05f)), 0f, 1f))))));
    let _e380 = light_2;
    param = _e380;
    let _e381 = hazeColor_u0028_f1_u003b((&param));
    let _e382 = light_2;
    param_1 = _e382;
    let _e383 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e381 + _e383);
    let _e385 = (*c_2);
    let _e386 = airColor;
    param_2 = _e386;
    let _e387 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e388 = air;
    return mix(_e385, _e387, vec3(_e388));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e335 = unnamed_1.bakedLight[0i];
    let _e338 = (*x);
    let _e339 = (*y);
    let _e342 = textureLoad(environmentMapTexture, (vec2<i32>(_e335.xy) + vec2<i32>(_e338, _e339)), 0i);
    return _e342;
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

    let _e354 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e354.xyz);
    phi_3676_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e361 = unnamed_1.bakedLight[0i][2u];
        phi_3676_ = (_e361 < 0.5f);
    }
    let _e364 = phi_3676_;
    phi_3683_ = _e364;
    if !(_e364) {
        let _e367 = count[0u];
        phi_3683_ = (_e367 < 1i);
    }
    let _e370 = phi_3683_;
    if _e370 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e371 = world;
    let _e374 = unnamed_1.bakedLight[1i];
    let _e379 = unnamed_1.bakedLight[2i];
    cell = ((_e371 - _e374.xyz) / _e379.xyz);
    let _e382 = count;
    last = vec3<f32>((_e382 - vec3(1i)));
    let _e386 = cell;
    let _e388 = cell;
    let _e389 = last;
    beyond = max(-(_e386), (_e388 - _e389));
    let _e393 = beyond[0u];
    let _e395 = beyond[1u];
    let _e397 = beyond[2u];
    if (max(_e393, max(_e395, _e397)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e401 = cell;
    let _e405 = last;
    at = vec3<i32>(clamp(floor((_e401 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e405));
    let _e411 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e411) / 8i);
    let _e415 = at[2u];
    let _e417 = count[1u];
    let _e420 = at[1u];
    let _e423 = count[0u];
    let _e426 = at[0u];
    index = ((((_e415 * _e417) + _e420) * _e423) + _e426);
    let _e428 = index;
    let _e429 = columns;
    x_1 = ((_e428 - (i32(floor((f32(_e428) / f32(_e429)))) * _e429)) * 8i);
    let _e441 = unnamed_1.bakedLight[1i][3u];
    let _e443 = index;
    let _e444 = columns;
    y_1 = (i32(_e441) + ((_e443 / _e444) * 9i));
    let _e448 = x_1;
    param_3 = (_e448 + 3i);
    let _e450 = y_1;
    param_4 = _e450;
    let _e451 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e451.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e454 = (*n);
    across = vec4<f32>(1f, _e454.x, _e454.y, _e454.z);
    let _e459 = x_1;
    param_5 = _e459;
    let _e460 = y_1;
    param_6 = _e460;
    let _e461 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e462 = across;
    let _e464 = x_1;
    param_7 = (_e464 + 1i);
    let _e466 = y_1;
    param_8 = _e466;
    let _e467 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e468 = across;
    let _e470 = x_1;
    param_9 = (_e470 + 2i);
    let _e472 = y_1;
    param_10 = _e472;
    let _e473 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e474 = across;
    light_3 = vec3<f32>(dot(_e461, _e462), dot(_e467, _e468), dot(_e473, _e474));
    let _e477 = light_3;
    let _e481 = unnamed_1.skyLight[1i];
    let _e486 = unnamed.sun[3u];
    param_11 = ((max(_e477, vec3<f32>(0f, 0f, 0f)) * _e481.xyz) * _e486);
    let _e488 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e488;
}

fn debugDraw_u0028_() -> i32 {
    let _e332 = surfaceMode[2u];
    return i32(_e332);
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
    let _e346 = (*view);
    if (_e346 == 1i) {
        let _e348 = (*base);
        param_12 = _e348;
        let _e349 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e349;
    } else {
        let _e350 = (*view);
        if (_e350 == 2i) {
            let _e352 = (*n_1);
            c_3 = clamp(((_e352 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e359 = (*view);
            if (_e359 == 3i) {
                let _e361 = (*roughness);
                c_3 = vec3(_e361);
            } else {
                let _e363 = (*view);
                if (_e363 == 4i) {
                    let _e365 = world;
                    let _e367 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e365, _e367.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e376 = (*view);
                    if (_e376 == 5i) {
                        let _e378 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e378 + 1i)) * 10368889u) & 16777215u);
                        let _e383 = id;
                        let _e387 = id;
                        let _e392 = id;
                        c_3 = (vec3<f32>(f32((_e383 >> u32(16i))), f32(((_e387 >> u32(8i)) & 255u)), f32((_e392 & 255u))) / vec3(255f));
                    } else {
                        let _e398 = (*view);
                        if (_e398 == 6i) {
                            let _e400 = (*direct);
                            param_13 = _e400;
                            let _e401 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e401;
                        } else {
                            let _e402 = (*view);
                            if (_e402 == 7i) {
                                let _e404 = (*indirect);
                                param_14 = _e404;
                                let _e405 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e405;
                            } else {
                                let _e406 = (*view);
                                if (_e406 == 8i) {
                                    let _e408 = (*reflection);
                                    param_15 = _e408;
                                    let _e409 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e409;
                                } else {
                                    let _e410 = (*view);
                                    if (_e410 == 9i) {
                                        let _e412 = (*shadow);
                                        c_3 = vec3(_e412);
                                    } else {
                                        let _e414 = (*view);
                                        if (_e414 == 12i) {
                                            let _e416 = (*n_1);
                                            param_16 = _e416;
                                            let _e417 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e417;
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
    let _e418 = c_3;
    return vec4<f32>(_e418.x, _e418.y, _e418.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e337 = unnamed_1.rainMap[2i][1u];
    side = i32(_e337);
    let _e339 = side;
    let _e341 = (*at_1);
    (*at_1) = (_e341 & vec2((_e339 - 1i)));
    let _e344 = (*layer);
    let _e345 = side;
    let _e351 = (*at_1)[0u];
    let _e356 = (*at_1)[1u];
    let _e358 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e344 * (_e345 >> u32(2i)))) + (_e351 >> u32(2i))), _e356), 0i);
    let _e360 = (*at_1)[0u];
    let _e361 = (_e360 & 3i);
    return select(select(select(_e358[0i], _e358[1i], (1i == _e361)), _e358[2i], (2i == _e361)), _e358[3i], (3i == _e361));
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

    let _e352 = (*layer_1);
    if (_e352 == 0i) {
        let _e357 = unnamed_1.rainMap[2i][2u];
        local_2 = _e357;
    } else {
        let _e361 = unnamed_1.rainMap[2i][3u];
        local_2 = _e361;
    }
    let _e362 = local_2;
    if (_e362 < 0.5f) {
        return 0f;
    }
    let _e364 = (*layer_1);
    let _e367 = unnamed_1.rainMap[_e364];
    window = _e367;
    let _e368 = (*p);
    let _e370 = window;
    let _e373 = (*p)[1u];
    let _e379 = unnamed_1.rainMap[2i][0u];
    let _e382 = (*n_2);
    at_2 = ((((_e368.xz + (_e370.zw * _e373)) / vec2(_e379)) + (_e382.xz * 1.5f)) - vec2(0.5f));
    let _e389 = (*p)[1u];
    let _e393 = unnamed_1.rainMap[2i][0u];
    let _e396 = (*n_2)[1u];
    height = (_e389 + ((1.5f * _e393) * _e396));
    let _e399 = at_2;
    first = floor(_e399);
    let _e401 = first;
    let _e402 = window;
    inside = (_e401 - _e402.xy);
    let _e405 = inside;
    let _e407 = any((_e405 < vec2<f32>(0f, 0f)));
    phi_2671_ = _e407;
    if !(_e407) {
        let _e409 = inside;
        let _e413 = unnamed_1.rainMap[2i][1u];
        phi_2671_ = any((_e409 >= vec2((_e413 - 1f))));
    }
    let _e419 = phi_2671_;
    if _e419 {
        return 0f;
    }
    let _e420 = first;
    texel = vec2<i32>(_e420);
    let _e422 = at_2;
    let _e423 = first;
    f = (_e422 - _e423);
    let _e425 = texel;
    param_17 = _e425;
    let _e426 = (*layer_1);
    param_18 = _e426;
    let _e427 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e428 = texel;
    param_19 = (_e428 + vec2<i32>(1i, 0i));
    let _e430 = (*layer_1);
    param_20 = _e430;
    let _e431 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e432 = texel;
    param_21 = (_e432 + vec2<i32>(0i, 1i));
    let _e434 = (*layer_1);
    param_22 = _e434;
    let _e435 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e436 = texel;
    param_23 = (_e436 + vec2<i32>(1i, 1i));
    let _e438 = (*layer_1);
    param_24 = _e438;
    let _e439 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e427, _e431, _e435, _e439);
    let _e441 = above;
    let _e442 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e441 > vec4(_e442)));
    let _e447 = covered[0u];
    let _e449 = covered[1u];
    let _e451 = f[0u];
    let _e454 = covered[2u];
    let _e456 = covered[3u];
    let _e458 = f[0u];
    let _e461 = f[1u];
    return mix(mix(_e447, _e449, _e451), mix(_e454, _e456, _e458), _e461);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e335 = (*v);
    let _e336 = (*v);
    length2_ = dot(_e335, _e336);
    let _e338 = length2_;
    if (_e338 > 0.00000000000000000001f) {
        let _e340 = (*v);
        let _e341 = length2_;
        local_3 = (_e340 * inverseSqrt(_e341));
    } else {
        let _e344 = (*fallback);
        local_3 = _e344;
    }
    let _e345 = local_3;
    return _e345;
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

    let _e345 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e345);
    let _e349 = unnamed_1.weatherData[2i];
    let _e354 = unnamed_1.weatherData[3i][3u];
    slant = (_e349.xy / vec2(max(_e354, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e358 = i;
        if (_e358 < 8i) {
            let _e360 = i;
            let _e361 = count_1;
            if (_e360 >= _e361) {
                break;
            }
            let _e363 = i;
            let _e368 = unnamed_1.weatherData[(4i + (2i * _e363))];
            lo = _e368.xyz;
            let _e370 = i;
            let _e375 = unnamed_1.weatherData[(5i + (2i * _e370))];
            hi = _e375.xyz;
            let _e378 = lo[1u];
            let _e380 = (*p_1)[1u];
            h = (_e378 - _e380);
            let _e382 = h;
            if (_e382 < 0f) {
                continue;
            }
            let _e384 = (*p_1);
            let _e386 = slant;
            let _e387 = h;
            q = (_e384.xz - (_e386 * _e387));
            let _e391 = q[0u];
            let _e393 = lo[0u];
            let _e396 = hi[0u];
            let _e398 = q[0u];
            let _e402 = q[1u];
            let _e404 = lo[2u];
            let _e407 = hi[2u];
            let _e409 = q[1u];
            inside_1 = min(min((_e391 - _e393), (_e396 - _e398)), min((_e402 - _e404), (_e407 - _e409)));
            let _e413 = h;
            edge = (0.08f + (0.03f * _e413));
            let _e416 = cover;
            let _e417 = edge;
            let _e419 = edge;
            let _e420 = inside_1;
            cover = max(_e416, smoothstep(-(_e417), _e419, _e420));
            continue;
        } else {
            break;
        }
        continuing {
            let _e423 = i;
            i = (_e423 + 1i);
        }
    }
    let _e425 = cover;
    return _e425;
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

    let _e347 = unnamed_1.weatherData[1i][2u];
    flash = _e347;
    let _e348 = flash;
    if (NO_WEATHER || (_e348 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e351 = world;
    param_25 = _e351;
    let _e352 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e353 = surfaceNormal;
    param_26 = _e353;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e355 = world;
    param_28 = _e355;
    param_29 = _e354;
    param_30 = 0i;
    let _e356 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e352, _e356);
    let _e358 = cover_1;
    open = (1f - (0.75f * _e358));
    let _e361 = flash;
    let _e362 = open;
    let _e366 = unnamed_1.weatherData[3i];
    let _e369 = (*base_1);
    let _e371 = (*metallic);
    let _e374 = (*ao);
    let _e377 = (*n_3)[1u];
    return (((((_e366.xyz * (_e361 * _e362)) * _e369) * (1f - _e371)) * _e374) * (0.35f + (0.65f * max(_e377, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e333 = (*uv_1);
    let _e334 = (*pitch);
    let _e339 = (*pitch);
    return ((vec2(1f) + (_e333 * (_e334 - 2f))) / vec2(_e339));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_3205_: bool;

    let _e333 = (*ray);
    a = abs(_e333);
    let _e336 = a[0u];
    let _e338 = a[1u];
    let _e339 = (_e336 >= _e338);
    phi_3205_ = _e339;
    if _e339 {
        let _e341 = a[0u];
        let _e343 = a[2u];
        phi_3205_ = (_e341 >= _e343);
    }
    let _e346 = phi_3205_;
    if _e346 {
        let _e348 = (*ray)[0u];
        return select(1i, 0i, (_e348 >= 0f));
    }
    let _e352 = a[1u];
    let _e354 = a[2u];
    if (_e352 >= _e354) {
        let _e357 = (*ray)[1u];
        return select(3i, 2i, (_e357 >= 0f));
    }
    let _e361 = (*ray)[2u];
    return select(5i, 4i, (_e361 >= 0f));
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

    let _e341 = (*d_1);
    param_31 = _e341;
    let _e342 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e342;
    let _e343 = face;
    if (_e343 < 2i) {
        let _e345 = face;
        if (_e345 == 0i) {
            let _e348 = (*d_1)[2u];
            local_4 = -(_e348);
        } else {
            let _e351 = (*d_1)[2u];
            local_4 = _e351;
        }
        let _e352 = local_4;
        let _e354 = (*d_1)[1u];
        let _e358 = (*d_1)[0u];
        st = (vec2<f32>(_e352, -(_e354)) / vec2(abs(_e358)));
    } else {
        let _e362 = face;
        if (_e362 < 4i) {
            let _e365 = (*d_1)[0u];
            let _e366 = face;
            if (_e366 == 2i) {
                let _e369 = (*d_1)[2u];
                local_5 = _e369;
            } else {
                let _e371 = (*d_1)[2u];
                local_5 = -(_e371);
            }
            let _e373 = local_5;
            let _e376 = (*d_1)[1u];
            st = (vec2<f32>(_e365, _e373) / vec2(abs(_e376)));
        } else {
            let _e380 = face;
            if (_e380 == 4i) {
                let _e383 = (*d_1)[0u];
                local_6 = _e383;
            } else {
                let _e385 = (*d_1)[0u];
                local_6 = -(_e385);
            }
            let _e387 = local_6;
            let _e389 = (*d_1)[1u];
            let _e393 = (*d_1)[2u];
            st = (vec2<f32>(_e387, -(_e389)) / vec2(abs(_e393)));
        }
    }
    let _e397 = face;
    let _e400 = st;
    param_32 = ((_e400 * 0.5f) + vec2(0.5f));
    let _e404 = (*pitch_1);
    param_33 = _e404;
    let _e405 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e397), 0f) + _e405);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e340 = unnamed_1.localLights[0i][2u];
    c_4 = _e340;
    let _e344 = unnamed_1.localLights[0i][3u];
    s = _e344;
    let _e345 = c_4;
    let _e347 = (*direction)[0u];
    let _e349 = s;
    let _e351 = (*direction)[2u];
    let _e355 = (*direction)[1u];
    let _e356 = s;
    let _e358 = (*direction)[0u];
    let _e360 = c_4;
    let _e362 = (*direction)[2u];
    param_34 = vec3<f32>(((_e345 * _e347) - (_e349 * _e351)), _e355, ((_e356 * _e358) + (_e360 * _e362)));
    let _e366 = (*pitch_2);
    param_35 = _e366;
    let _e367 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    return _e367;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e334 = (*face_1);
    let _e335 = (*layer_2);
    let _e340 = (*grid);
    let _e342 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e334 + vec2<f32>(0f, (6f + (8f * _e335)))) / _e340), 0f);
    return _e342.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e338 = (*roughness_1);
    row = (_e338 * 5f);
    let _e340 = (*face_2);
    let _e341 = row;
    let _e343 = (*layer_3);
    lo_1 = (_e340 + vec2<f32>(0f, (floor(_e341) + (8f * _e343))));
    let _e348 = (*face_2);
    let _e349 = row;
    let _e351 = (*layer_3);
    hi_1 = (_e348 + vec2<f32>(0f, (ceil(_e349) + (8f * _e351))));
    let _e356 = lo_1;
    let _e357 = (*grid_1);
    let _e359 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e356 / _e357), 0f);
    let _e361 = hi_1;
    let _e362 = (*grid_1);
    let _e364 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e361 / _e362), 0f);
    let _e366 = row;
    return mix(_e359.xyz, _e364.xyz, vec3(fract(_e366)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e341 = (*i_1);
    let _e346 = unnamed_1.reflectionData[(4i + (2i * _e341))];
    center = _e346.xyz;
    let _e348 = (*i_1);
    let _e353 = unnamed_1.reflectionData[(5i + (2i * _e348))];
    extents = _e353.xyz;
    let _e355 = center;
    let _e356 = extents;
    let _e358 = (*p_2);
    low = ((_e355 - _e356) - _e358);
    let _e360 = center;
    let _e361 = extents;
    let _e363 = (*p_2);
    high = ((_e360 + _e361) - _e363);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e365 = axis;
        if (_e365 < 3i) {
            let _e367 = axis;
            let _e369 = (*r)[_e367];
            if (abs(_e369) >= 0.000001f) {
                let _e372 = t;
                let _e373 = axis;
                let _e375 = low[_e373];
                let _e376 = axis;
                let _e378 = (*r)[_e376];
                let _e380 = axis;
                let _e382 = high[_e380];
                let _e383 = axis;
                let _e385 = (*r)[_e383];
                t = min(_e372, max((_e375 / _e378), (_e382 / _e385)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e389 = axis;
            axis = (_e389 + 1i);
        }
    }
    let _e391 = t;
    if (_e391 < 100000000000000000000000000000f) {
        let _e393 = (*p_2);
        let _e394 = (*r);
        let _e395 = t;
        let _e399 = center;
        local_7 = ((_e393 + (_e394 * max(_e395, 0f))) - _e399);
    } else {
        let _e401 = (*r);
        local_7 = _e401;
    }
    let _e402 = local_7;
    return _e402;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e338 = (*i_2);
    let _e343 = unnamed_1.reflectionData[(4i + (2i * _e338))];
    shape = _e343;
    let _e344 = (*i_2);
    let _e349 = unnamed_1.reflectionData[(5i + (2i * _e344))];
    size = _e349;
    let _e350 = size;
    let _e352 = (*p_3);
    let _e353 = shape;
    inside_2 = (_e350.xyz - abs((_e352 - _e353.xyz)));
    let _e359 = inside_2[0u];
    let _e361 = inside_2[1u];
    let _e363 = inside_2[2u];
    margin = min(_e359, min(_e361, _e363));
    let _e366 = margin;
    if (_e366 <= 0f) {
        return 0f;
    }
    let _e369 = shape[3u];
    if (_e369 > 0f) {
        let _e371 = margin;
        let _e373 = shape[3u];
        local_8 = min((_e371 / _e373), 1f);
    } else {
        local_8 = 1f;
    }
    let _e376 = local_8;
    return _e376;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e334 = (*d_2);
    a_1 = abs(_e334);
    let _e336 = (*d_2);
    let _e339 = a_1[0u];
    let _e341 = a_1[1u];
    let _e344 = a_1[2u];
    p_4 = (_e336.xy / vec2(((_e339 + _e341) + _e344)));
    let _e349 = (*d_2)[2u];
    if (_e349 < 0f) {
        let _e351 = p_4;
        let _e357 = p_4[0u];
        let _e361 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e351.yx)) * vec2<f32>(select(-1f, 1f, (_e357 >= 0f)), select(-1f, 1f, (_e361 >= 0f))));
    }
    let _e366 = p_4;
    return ((_e366 * 0.5f) + vec2(0.5f));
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

    let _e379 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e379.xyz);
    let _e383 = count_2[0u];
    if (_e383 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e387 = unnamed_1.bakedLight[2i];
    spacing = _e387.xyz;
    let _e389 = count_2;
    last_1 = vec3<f32>((_e389 - vec3(1i)));
    let _e393 = world;
    let _e396 = unnamed_1.bakedLight[1i];
    let _e399 = spacing;
    cell_1 = ((_e393 - _e396.xyz) / _e399);
    let _e401 = cell_1;
    let _e403 = cell_1;
    let _e404 = last_1;
    beyond_1 = max(max(-(_e401), (_e403 - _e404)), vec3<f32>(0f, 0f, 0f));
    let _e409 = beyond_1[0u];
    let _e411 = beyond_1[1u];
    let _e413 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e409, max(_e411, _e413)))), 1f);
    let _e419 = inside_3;
    if (_e419 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e422 = spacing[0u];
    let _e424 = spacing[1u];
    let _e426 = spacing[2u];
    nearest = min(_e422, min(_e424, _e426));
    let _e429 = world;
    let _e430 = (*n_4);
    let _e432 = (*v_1);
    let _e436 = nearest;
    from_ = (_e429 + ((((_e430 * 0.6f) + (_e432 * 0.4f)) * 0.25f) * _e436));
    let _e439 = cell_1;
    let _e441 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e439), vec3<f32>(0f, 0f, 0f), _e441));
    let _e444 = cell_1;
    let _e445 = low_1;
    part = clamp((_e444 - vec3<f32>(_e445)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e452 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e452) / 8i);
    let _e455 = (*n_4);
    across_1 = vec4<f32>(1f, _e455.x, _e455.y, _e455.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e460 = i_3;
        if (_e460 < 8i) {
            let _e462 = i_3;
            let _e464 = i_3;
            let _e468 = i_3;
            corner = vec3<i32>((_e462 & 1i), ((_e464 >> u32(1i)) & 1i), (_e468 >> u32(2i)));
            let _e472 = part;
            let _e475 = part;
            let _e476 = corner;
            share = mix((vec3(1f) - _e472), _e475, vec3<f32>(_e476));
            let _e480 = share[0u];
            let _e482 = share[1u];
            let _e485 = share[2u];
            weight = ((_e480 * _e482) * _e485);
            let _e487 = weight;
            if (_e487 < 0.0001f) {
                continue;
            }
            let _e489 = low_1;
            let _e490 = corner;
            let _e492 = count_2;
            at_3 = min((_e489 + _e490), (_e492 - vec3(1i)));
            let _e497 = at_3[2u];
            let _e499 = count_2[1u];
            let _e502 = at_3[1u];
            let _e505 = count_2[0u];
            let _e508 = at_3[0u];
            index_1 = ((((_e497 * _e499) + _e502) * _e505) + _e508);
            let _e510 = index_1;
            let _e511 = columns_1;
            x_2 = ((_e510 - (i32(floor((f32(_e510) / f32(_e511)))) * _e511)) * 8i);
            let _e523 = unnamed_1.bakedLight[1i][3u];
            let _e525 = index_1;
            let _e526 = columns_1;
            y_2 = (i32(_e523) + ((_e525 / _e526) * 9i));
            let _e532 = unnamed_1.bakedLight[1i];
            let _e534 = at_3;
            let _e536 = spacing;
            probe = (_e532.xyz + (vec3<f32>(_e534) * _e536));
            let _e539 = probe;
            let _e540 = world;
            param_36 = (_e539 - _e540);
            let _e542 = (*n_4);
            param_37 = _e542;
            let _e543 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
            let _e544 = (*n_4);
            facing = ((0.5f * dot(_e543, _e544)) + 0.5f);
            let _e548 = facing;
            let _e549 = facing;
            let _e552 = weight;
            weight = (_e552 * ((_e548 * _e549) + 0.05f));
            let _e554 = from_;
            let _e555 = probe;
            away_1 = (_e554 - _e555);
            let _e557 = away_1;
            range = length(_e557);
            let _e559 = x_2;
            let _e561 = y_2;
            let _e567 = away_1;
            param_38 = _e567;
            let _e568 = (*n_4);
            param_39 = _e568;
            let _e569 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_38), (&param_39));
            param_40 = _e569;
            let _e570 = octahedral_u0028_vf3_u003b((&param_40));
            tile = ((vec2<f32>(f32(_e559), f32((_e561 + 1i))) + vec2(1f)) + (_e570 * 6f));
            let _e575 = unnamed_1.bakedLight[0i];
            let _e577 = tile;
            let _e579 = textureDimensions(environmentMapTexture, 0i);
            let _e583 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e575.xy + _e577) / vec2<f32>(vec2<i32>(_e579))), 0f);
            moments = _e583.xy;
            let _e585 = range;
            let _e587 = moments[0u];
            if (_e585 > _e587) {
                let _e590 = moments[1u];
                let _e592 = moments[0u];
                let _e594 = moments[0u];
                variance = abs((_e590 - (_e592 * _e594)));
                let _e598 = range;
                let _e600 = moments[0u];
                past = (_e598 - _e600);
                let _e602 = variance;
                let _e603 = variance;
                let _e604 = past;
                let _e605 = past;
                seen = (_e602 / max((_e603 + (_e604 * _e605)), 0.00000001f));
                let _e610 = seen;
                let _e611 = seen;
                let _e613 = seen;
                let _e616 = weight;
                weight = (_e616 * max(((_e610 * _e611) * _e613), 0.0001f));
            }
            let _e618 = x_2;
            param_41 = (_e618 + 3i);
            let _e620 = y_2;
            param_42 = _e620;
            let _e621 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_41), (&param_42));
            if (_e621.x < 0.5f) {
                let _e624 = weight;
                weight = (_e624 * 0.001f);
            }
            let _e626 = weight;
            let _e627 = x_2;
            param_43 = _e627;
            let _e628 = y_2;
            param_44 = _e628;
            let _e629 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_43), (&param_44));
            let _e630 = across_1;
            let _e632 = x_2;
            param_45 = (_e632 + 1i);
            let _e634 = y_2;
            param_46 = _e634;
            let _e635 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_45), (&param_46));
            let _e636 = across_1;
            let _e638 = x_2;
            param_47 = (_e638 + 2i);
            let _e640 = y_2;
            param_48 = _e640;
            let _e641 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_47), (&param_48));
            let _e642 = across_1;
            let _e647 = light_4;
            light_4 = (_e647 + (max(vec3<f32>(dot(_e629, _e630), dot(_e635, _e636), dot(_e641, _e642)), vec3<f32>(0f, 0f, 0f)) * _e626));
            let _e649 = weight;
            let _e650 = total;
            total = (_e650 + _e649);
            continue;
        } else {
            break;
        }
        continuing {
            let _e652 = i_3;
            i_3 = (_e652 + 1i);
        }
    }
    let _e654 = light_4;
    let _e655 = total;
    let _e658 = (_e654 / vec3(max(_e655, 0.000000000001f)));
    let _e659 = inside_3;
    return vec4<f32>(_e658.x, _e658.y, _e658.z, _e659);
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
    let _e347 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e347);
    let _e349 = chart;
    let _e350 = width;
    let _e361 = unnamed_1.bakedLight[2i][3u];
    let _e363 = chart;
    let _e364 = width;
    param_49 = (_e349 - (i32(floor((f32(_e349) / f32(_e350)))) * _e350));
    param_50 = (i32(_e361) + (_e363 / _e364));
    let _e367 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_49), (&param_50));
    place = _e367;
    let _e370 = unnamed_1.bakedLight[0i];
    let _e372 = place;
    let _e377 = place;
    at_4 = (((_e370.xy + _e372.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e377.zw - vec2(1f))));
    let _e383 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e383));
    let _e386 = at_4;
    let _e387 = size_1;
    let _e389 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e386 / _e387), 0f);
    light_5 = _e389.xyz;
    let _e391 = at_4;
    let _e395 = unnamed_1.bakedLight[0i][3u];
    let _e398 = size_1;
    let _e400 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e391 + vec2<f32>(0f, _e395)) / _e398), 0f);
    from_1 = _e400.xyz;
    let _e402 = from_1;
    let _e403 = surfaceNormal;
    param_51 = _e403;
    let _e404 = (*n_5);
    param_52 = _e404;
    let _e405 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_51), (&param_52));
    flatLight = (1f + max(dot(_e402, _e405), 0f));
    let _e409 = light_5;
    let _e410 = from_1;
    let _e411 = (*n_5);
    let _e414 = flatLight;
    return (_e409 * clamp(((1f + dot(_e410, _e411)) / _e414), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_6: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var phi_6117_: bool;

    phi_6117_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e341 = unnamed_1.bakedLight[0i][2u];
        phi_6117_ = (_e341 < 0.5f);
    }
    let _e344 = phi_6117_;
    if _e344 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e347 = unnamed_1.skyLight[1i];
    let _e348 = _e347.xyz;
    if false {
        let _e353 = (*n_6);
        param_53 = _e353;
        let _e354 = lightmapLight_u0028_vf3_u003b((&param_53));
        local_9 = vec4<f32>(_e354.x, _e354.y, _e354.z, 1f);
    } else {
        let _e359 = (*n_6);
        param_54 = _e359;
        let _e360 = (*v_2);
        param_55 = _e360;
        let _e361 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
        local_9 = _e361;
    }
    let _e362 = local_9;
    return (vec4<f32>(_e348.x, _e348.y, _e348.z, 1f) * _e362);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_5610_: bool;

    phi_5610_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e335 = unnamed_1.reflectionData[3i][0u];
        phi_5610_ = (_e335 < 0.5f);
    }
    let _e338 = phi_5610_;
    if _e338 {
        return 1f;
    }
    let _e339 = gl_FragCoord_1;
    let _e342 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e339.xy), 0i);
    return _e342.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e333 = (*ndc_1);
    uv_2 = ((_e333.xy * 0.5f) + vec2(0.5f));
    let _e339 = uv_2[1u];
    uv_2[1u] = (1f - _e339);
    let _e342 = uv_2;
    return _e342;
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

    let _e390 = unnamed_1.reflectionData[0i];
    settings = _e390;
    let _e393 = unnamed_1.reflectionData[1i];
    history = _e393;
    phi_4985_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e398 = unnamed_1.reflectionData[3i][1u];
        phi_4985_ = (_e398 < 0.5f);
    }
    let _e401 = phi_4985_;
    phi_4992_ = _e401;
    if !(_e401) {
        let _e404 = history[2u];
        phi_4992_ = (_e404 < 0.5f);
    }
    let _e407 = phi_4992_;
    phi_5000_ = _e407;
    if !(_e407) {
        let _e409 = (*roughness_2);
        let _e411 = history[0u];
        phi_5000_ = (_e409 >= _e411);
    }
    let _e414 = phi_5000_;
    phi_5007_ = _e414;
    if !(_e414) {
        let _e417 = settings[0u];
        phi_5007_ = (_e417 <= 0f);
    }
    let _e420 = phi_5007_;
    if _e420 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e421 = (*v_3);
    let _e423 = (*n_7);
    r_1 = reflect(-(_e421), _e423);
    let _e426 = history[0u];
    let _e429 = history[0u];
    let _e430 = (*roughness_2);
    let _e433 = r_1;
    let _e434 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e426), _e429, _e430)) * (1f - smoothstep(0.55f, 0.9f, dot(_e433, _e434))));
    let _e439 = fade;
    if (_e439 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e442 = settings[1u];
    reach_1 = _e442;
    let _e444 = settings[3u];
    thickness = _e444;
    let _e446 = settings[2u];
    steps = i32(_e446);
    let _e449 = unnamed.camera;
    let _e451 = world;
    eyeDistance = distance(_e449.xyz, _e451);
    let _e453 = world;
    let _e454 = (*n_7);
    let _e455 = eyeDistance;
    start = (_e453 + (_e454 * max(0.01f, (0.002f * _e455))));
    let _e462 = unnamed_1.reflectionMatrices[0i];
    let _e463 = start;
    origin = (_e462 * vec4<f32>(_e463.x, _e463.y, _e463.z, 1f));
    let _e471 = unnamed_1.reflectionMatrices[0i];
    let _e472 = r_1;
    along = (_e471 * vec4<f32>(_e472.x, _e472.y, _e472.z, 0f));
    let _e479 = history[1u];
    if (_e479 < 0f) {
        local_10 = 0f;
    } else {
        let _e481 = gl_FragCoord_1;
        let _e484 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e481.xy + vec2((5.588238f * _e484))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e492 = local_10;
    early = _e492;
    last_2 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e493 = k;
        if (_e493 <= 64i) {
            let _e495 = k;
            let _e496 = steps;
            if (_e495 > _e496) {
                break;
            }
            let _e498 = k;
            let _e500 = early;
            let _e502 = steps;
            f_1 = ((f32(_e498) - _e500) / f32(_e502));
            let _e505 = reach_1;
            let _e506 = f_1;
            let _e508 = f_1;
            t_1 = ((_e505 * _e506) * _e508);
            let _e510 = origin;
            let _e511 = along;
            let _e512 = t_1;
            clip = (_e510 + (_e511 * _e512));
            let _e516 = clip[3u];
            if (_e516 <= 0f) {
                break;
            }
            let _e518 = clip;
            let _e521 = clip[3u];
            ndc_2 = (_e518.xyz / vec3(_e521));
            let _e524 = ndc_2;
            let _e528 = any((abs(_e524.xy) > vec2<f32>(1f, 1f)));
            phi_5166_ = _e528;
            if !(_e528) {
                let _e531 = ndc_2[2u];
                phi_5166_ = (_e531 > 1f);
            }
            let _e534 = phi_5166_;
            if _e534 {
                break;
            }
            let _e535 = ndc_2;
            param_56 = _e535;
            let _e536 = historyUV_u0028_vf3_u003b((&param_56));
            let _e537 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e536, 0f);
            d_3 = _e537.x;
            let _e539 = d_3;
            let _e540 = (_e539 < 0.9999998f);
            phi_5187_ = _e540;
            if _e540 {
                let _e541 = d_3;
                let _e543 = ndc_2[2u];
                phi_5187_ = (_e541 < _e543);
            }
            let _e546 = phi_5187_;
            if _e546 {
                let _e549 = unnamed_1.reflectionMatrices[1i];
                let _e550 = ndc_2;
                let _e551 = _e550.xy;
                let _e552 = d_3;
                h_1 = (_e549 * vec4<f32>(_e551.x, _e551.y, _e552, 1f));
                let _e558 = unnamed.camera;
                let _e560 = start;
                let _e561 = r_1;
                let _e562 = t_1;
                let _e567 = unnamed.camera;
                let _e569 = h_1;
                let _e572 = h_1[3u];
                gap_1 = (distance(_e558.xyz, (_e560 + (_e561 * _e562))) - distance(_e567.xyz, (_e569.xyz / vec3(_e572))));
                let _e577 = gap_1;
                let _e578 = thickness;
                let _e579 = t_1;
                let _e580 = last_2;
                if (_e577 < (_e578 + (_e579 - _e580))) {
                    let _e584 = t_1;
                    found = _e584;
                    break;
                }
            }
            let _e585 = t_1;
            last_2 = _e585;
            continue;
        } else {
            break;
        }
        continuing {
            let _e586 = k;
            k = (_e586 + 1i);
        }
    }
    let _e588 = found;
    if (_e588 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e590 = last_2;
    lo_2 = _e590;
    let _e591 = found;
    hi_2 = _e591;
    k_1 = 0i;
    loop {
        let _e592 = k_1;
        if (_e592 < 6i) {
            let _e594 = lo_2;
            let _e595 = hi_2;
            mid = (0.5f * (_e594 + _e595));
            let _e598 = origin;
            let _e599 = along;
            let _e600 = mid;
            clip_1 = (_e598 + (_e599 * _e600));
            let _e603 = clip_1;
            let _e606 = clip_1[3u];
            ndc_3 = (_e603.xyz / vec3(_e606));
            let _e609 = ndc_3;
            param_57 = _e609;
            let _e610 = historyUV_u0028_vf3_u003b((&param_57));
            let _e611 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e610, 0f);
            d_4 = _e611.x;
            let _e613 = d_4;
            let _e615 = ndc_3[2u];
            if (_e613 < _e615) {
                let _e617 = mid;
                hi_2 = _e617;
            } else {
                let _e618 = mid;
                lo_2 = _e618;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e619 = k_1;
            k_1 = (_e619 + 1i);
        }
    }
    let _e621 = origin;
    let _e622 = along;
    let _e623 = hi_2;
    clip_2 = (_e621 + (_e622 * _e623));
    let _e626 = clip_2;
    let _e629 = clip_2[3u];
    ndc_4 = (_e626.xyz / vec3(_e629));
    let _e632 = ndc_4;
    param_58 = _e632;
    let _e633 = historyUV_u0028_vf3_u003b((&param_58));
    uv_3 = _e633;
    let _e634 = uv_3;
    let _e635 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e634, 0f);
    d_5 = _e635.x;
    let _e637 = d_5;
    if (_e637 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e641 = unnamed_1.reflectionMatrices[1i];
    let _e642 = ndc_4;
    let _e643 = _e642.xy;
    let _e644 = d_5;
    h_2 = (_e641 * vec4<f32>(_e643.x, _e643.y, _e644, 1f));
    let _e649 = h_2;
    let _e652 = h_2[3u];
    hit_1 = (_e649.xyz / vec3(_e652));
    let _e657 = unnamed_1.reflectionMatrices[2i];
    let _e658 = hit_1;
    before = (_e657 * vec4<f32>(_e658.x, _e658.y, _e658.z, 1f));
    let _e665 = before[3u];
    if (_e665 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e667 = before;
    let _e670 = before[3u];
    previous = (_e667.xyz / vec3(_e670));
    let _e673 = previous;
    if any((abs(_e673.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e678 = previous;
    param_59 = _e678;
    let _e679 = historyUV_u0028_vf3_u003b((&param_59));
    back = _e679;
    let _e680 = back;
    let _e681 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e680, 0f);
    pd = _e681.x;
    let _e683 = pd;
    if (_e683 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e687 = unnamed_1.reflectionMatrices[3i];
    let _e688 = previous;
    let _e689 = _e688.xy;
    let _e690 = pd;
    ph = (_e687 * vec4<f32>(_e689.x, _e689.y, _e690, 1f));
    let _e695 = thickness;
    let _e698 = unnamed.camera;
    let _e700 = hit_1;
    tolerance = max((0.5f * _e695), (0.02f * distance(_e698.xyz, _e700)));
    let _e704 = ph;
    let _e707 = ph[3u];
    let _e710 = hit_1;
    let _e712 = tolerance;
    if (distance((_e704.xyz / vec3(_e707)), _e710) > _e712) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e714 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e714));
    let _e717 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e717));
    let _e722 = back;
    let _e723 = size_2;
    let _e726 = limit;
    let _e728 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e722, (vec2(0.5f) / _e723), _e726), 0f);
    c_5 = _e728.xyz;
    let _e730 = (*roughness_2);
    let _e731 = (*roughness_2);
    let _e733 = hi_2;
    let _e736 = unnamed.camera;
    let _e738 = hit_1;
    spread = min((((_e730 * _e731) * _e733) / max(distance(_e736.xyz, _e738), 0.1f)), 0.05f);
    let _e743 = spread;
    let _e745 = size_2[1u];
    if ((_e743 * _e745) >= 1f) {
        let _e748 = spread;
        let _e750 = size_2[1u];
        let _e753 = size_2[0u];
        let _e755 = spread;
        o = vec2<f32>(((_e748 * _e750) / _e753), _e755);
        let _e757 = back;
        let _e758 = o;
        let _e760 = size_2;
        let _e763 = limit;
        let _e765 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e757 + _e758), (vec2(0.5f) / _e760), _e763), 0f);
        let _e767 = c_5;
        c_5 = (_e767 + _e765.xyz);
        let _e769 = back;
        let _e770 = o;
        let _e772 = size_2;
        let _e775 = limit;
        let _e777 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e769 - _e770), (vec2(0.5f) / _e772), _e775), 0f);
        let _e779 = c_5;
        c_5 = (_e779 + _e777.xyz);
        let _e781 = back;
        let _e783 = o[0u];
        let _e785 = o[1u];
        let _e789 = size_2;
        let _e792 = limit;
        let _e794 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e781 + vec2<f32>(_e783, -(_e785))), (vec2(0.5f) / _e789), _e792), 0f);
        let _e796 = c_5;
        c_5 = (_e796 + _e794.xyz);
        let _e798 = back;
        let _e800 = o[0u];
        let _e803 = o[1u];
        let _e806 = size_2;
        let _e809 = limit;
        let _e811 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e798 + vec2<f32>(-(_e800), _e803)), (vec2(0.5f) / _e806), _e809), 0f);
        let _e813 = c_5;
        c_5 = (_e813 + _e811.xyz);
        let _e815 = c_5;
        c_5 = (_e815 * 0.2f);
    }
    let _e818 = surfaceMode[1u];
    if (_e818 < 0.5f) {
        let _e820 = c_5;
        param_60 = _e820;
        let _e821 = srgbToLinear_u0028_vf3_u003b((&param_60));
        c_5 = _e821;
    }
    let _e824 = unnamed.sun[3u];
    let _e826 = c_5;
    c_5 = (_e826 / vec3(max(_e824, 0.000001f)));
    let _e829 = uv_3;
    let _e830 = uv_3;
    let _e834 = back;
    let _e835 = back;
    edge_1 = min(min(_e829, (vec2(1f) - _e830)), min(_e834, (vec2(1f) - _e835)));
    let _e840 = fade;
    let _e842 = edge_1[0u];
    let _e844 = edge_1[1u];
    confidence = (_e840 * smoothstep(0f, 0.06f, min(_e842, _e844)));
    let _e848 = hi_2;
    let _e849 = reach_1;
    let _e853 = confidence;
    confidence = (_e853 * (1f - smoothstep(0.75f, 1f, (_e848 / _e849))));
    let _e855 = c_5;
    let _e856 = max(_e855, vec3<f32>(0f, 0f, 0f));
    let _e857 = confidence;
    let _e859 = settings[0u];
    return vec4<f32>(_e856.x, _e856.y, _e856.z, (_e857 * _e859));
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

    let _e401 = unnamed_1.localLights[0i][1u];
    intensity = _e401;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e402 = (*n_8);
    param_61 = _e402;
    let _e403 = (*v_4);
    param_62 = _e403;
    let _e404 = (*roughness_3);
    param_63 = _e404;
    let _e405 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_61), (&param_62), (&param_63));
    traced = _e405;
    let _e406 = screenOcclusion_u0028_();
    let _e407 = (*ao_1);
    (*ao_1) = (_e407 * _e406);
    let _e409 = (*n_8);
    param_64 = _e409;
    let _e410 = (*v_4);
    param_65 = _e410;
    let _e411 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_64), (&param_65));
    baked = _e411;
    let _e412 = intensity;
    if (_e412 < 0f) {
        let _e414 = baked;
        let _e417 = baked[3u];
        let _e420 = (*base_2);
        let _e422 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e414.xyz, vec3(_e417)) * _e420) * (1f - _e422));
        let _e426 = traced[3u];
        if (_e426 > 0f) {
            let _e428 = (*n_8);
            let _e429 = (*v_4);
            nv = clamp(dot(_e428, _e429), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e432 = (*roughness_3);
            let _e433 = c0_;
            let _e435 = c1_;
            q_1 = ((_e433 * _e432) + _e435);
            let _e438 = q_1[0u];
            let _e440 = q_1[0u];
            let _e442 = nv;
            let _e447 = q_1[0u];
            let _e450 = q_1[1u];
            a004_ = ((min((_e438 * _e440), exp2((-9.28f * _e442))) * _e447) + _e450);
            let _e452 = a004_;
            let _e454 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e452) + _e454.zw);
            let _e457 = traced;
            let _e460 = traced[3u];
            let _e462 = (*base_2);
            let _e463 = (*metallic_1);
            let _e467 = ab[0u];
            let _e470 = ab[1u];
            let _e474 = (*ao_1);
            (*reflection_1) = (((_e457.xyz * _e460) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e462, vec3(_e463)) * _e467) + vec3(_e470))) * _e474);
        }
        let _e476 = ambient;
        let _e477 = (*ao_1);
        let _e479 = (*reflection_1);
        return ((_e476 * _e477) + _e479);
    }
    let _e484 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e484, 1f);
    let _e486 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e486));
    let _e489 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e489).x) / 6f);
    let _e497 = unnamed_1.bakedLight[3i][3u];
    if (_e497 > 0f) {
        let _e502 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e502;
        let _e503 = textureDimensions(environmentMapTexture, 0i);
        let _e506 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e503)) / vec2(_e506));
    }
    let _e509 = (*v_4);
    let _e511 = (*n_8);
    r_2 = reflect(-(_e509), _e511);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e516 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e516);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e518 = i_4;
        if (_e518 < 4i) {
            let _e520 = i_4;
            let _e521 = probes;
            let _e523 = rest;
            if ((_e520 >= _e521) || (_e523 <= 0f)) {
                break;
            }
            let _e526 = i_4;
            param_66 = _e526;
            let _e527 = world;
            param_67 = _e527;
            let _e528 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_66), (&param_67));
            let _e529 = rest;
            w = min(_e528, _e529);
            let _e531 = w;
            if (_e531 <= 0f) {
                continue;
            }
            let _e533 = w;
            let _e534 = i_4;
            let _e540 = unnamed_1.reflectionData[(5i + (2i * _e534))][3u];
            scale = (_e533 * _e540);
            let _e542 = scale;
            let _e543 = i_4;
            param_68 = _e543;
            let _e544 = world;
            param_69 = _e544;
            let _e545 = r_2;
            param_70 = _e545;
            let _e546 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_68), (&param_69), (&param_70));
            param_71 = _e546;
            let _e547 = pitch_3;
            param_72 = _e547;
            let _e548 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
            let _e549 = i_4;
            param_73 = _e548;
            param_74 = f32((_e549 + 1i));
            let _e552 = (*roughness_3);
            param_75 = _e552;
            let _e553 = grid_2;
            param_76 = _e553;
            let _e554 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_73), (&param_74), (&param_75), (&param_76));
            let _e556 = prefiltered;
            prefiltered = (_e556 + (_e554 * _e542));
            let _e558 = scale;
            let _e559 = (*n_8);
            param_77 = _e559;
            let _e560 = pitch_3;
            param_78 = _e560;
            let _e561 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_77), (&param_78));
            let _e562 = i_4;
            param_79 = _e561;
            param_80 = f32((_e562 + 1i));
            let _e565 = grid_2;
            param_81 = _e565;
            let _e566 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_79), (&param_80), (&param_81));
            let _e568 = irradianceOverPi;
            irradianceOverPi = (_e568 + (_e566 * _e558));
            let _e570 = w;
            let _e571 = rest;
            rest = (_e571 - _e570);
            continue;
        } else {
            break;
        }
        continuing {
            let _e573 = i_4;
            i_4 = (_e573 + 1i);
        }
    }
    let _e575 = rest;
    if (_e575 > 0f) {
        let _e577 = rest;
        let _e578 = intensity;
        let _e580 = r_2;
        param_82 = _e580;
        let _e581 = pitch_3;
        param_83 = _e581;
        let _e582 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_82), (&param_83));
        param_84 = _e582;
        param_85 = 0f;
        let _e583 = (*roughness_3);
        param_86 = _e583;
        let _e584 = grid_2;
        param_87 = _e584;
        let _e585 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_84), (&param_85), (&param_86), (&param_87));
        let _e587 = prefiltered;
        prefiltered = (_e587 + (_e585 * (_e577 * _e578)));
        let _e589 = rest;
        let _e590 = intensity;
        let _e592 = (*n_8);
        param_88 = _e592;
        let _e593 = pitch_3;
        param_89 = _e593;
        let _e594 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_88), (&param_89));
        param_90 = _e594;
        param_91 = 0f;
        let _e595 = grid_2;
        param_92 = _e595;
        let _e596 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_90), (&param_91), (&param_92));
        let _e598 = irradianceOverPi;
        irradianceOverPi = (_e598 + (_e596 * (_e589 * _e590)));
    }
    let _e601 = baked[3u];
    if (_e601 > 0f) {
        let _e603 = baked;
        let _e606 = irradianceOverPi;
        dark = min(1f, (dot(_e603.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e606, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e611 = dark;
        let _e613 = baked[3u];
        let _e615 = prefiltered;
        prefiltered = (_e615 * mix(1f, _e611, _e613));
        let _e617 = irradianceOverPi;
        let _e618 = baked;
        let _e621 = baked[3u];
        irradianceOverPi = mix(_e617, _e618.xyz, vec3(_e621));
    }
    let _e624 = prefiltered;
    let _e625 = traced;
    let _e628 = traced[3u];
    prefiltered = mix(_e624, _e625.xyz, vec3(_e628));
    let _e631 = (*n_8);
    let _e632 = (*v_4);
    let _e635 = (*roughness_3);
    param_93 = vec2<f32>(clamp(dot(_e631, _e632), 0f, 1f), _e635);
    let _e637 = pitch_3;
    param_94 = _e637;
    let _e638 = innerTile_u0028_vf2_u003b_f1_u003b((&param_93), (&param_94));
    lut = _e638;
    let _e639 = lut;
    let _e641 = grid_2;
    let _e643 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e639 + vec2<f32>(0f, 7f)) / _e641), 0f);
    ab_1 = _e643.xy;
    let _e645 = (*base_2);
    let _e646 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e645, vec3(_e646));
    let _e649 = f0_;
    let _e651 = ab_1[0u];
    let _e654 = ab_1[1u];
    f_2 = ((_e649 * _e651) + vec3(_e654));
    let _e657 = (*ao_1);
    let _e658 = prefiltered;
    let _e660 = f_2;
    (*reflection_1) = ((_e658 * _e657) * _e660);
    let _e662 = (*reflection_1);
    let _e663 = (*ao_1);
    let _e664 = irradianceOverPi;
    let _e666 = (*base_2);
    let _e668 = (*metallic_1);
    let _e671 = f_2;
    return (_e662 + ((((_e664 * _e663) * _e666) * (1f - _e668)) * (vec3(1f) - _e671)));
}

fn pastOccluder_u0028_f1_u003b(gap_2: ptr<function, f32>) -> f32 {
    var local_11: f32;

    let _e333 = (*gap_2);
    if (_e333 <= 0f) {
        local_11 = 1f;
    } else {
        let _e335 = (*gap_2);
        let _e337 = lightDepth;
        local_11 = exp((-(_e335) / max(_e337, 0.000001f)));
    }
    let _e341 = local_11;
    return _e341;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e331 = lightDepth;
    return (_e331 > 0f);
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e332 = (*index_2);
    let _e334 = (*index_2);
    let _e338 = textureLoad(localLightDataTexture, vec2<i32>((_e332 & 255i), (_e334 >> u32(8i))), 0i);
    return _e338;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_5: i32;
    var param_95: i32;
    var param_96: i32;
    var param_97: i32;
    var param_98: i32;

    let _e340 = unnamed_1.localLights[0i][0u];
    let _e343 = (*tile_1);
    at_5 = ((4i * i32(_e340)) + (4i * _e343));
    let _e346 = at_5;
    param_95 = _e346;
    let _e347 = lightTexel_u0028_i1_u003b((&param_95));
    let _e348 = at_5;
    param_96 = (_e348 + 1i);
    let _e350 = lightTexel_u0028_i1_u003b((&param_96));
    let _e351 = at_5;
    param_97 = (_e351 + 2i);
    let _e353 = lightTexel_u0028_i1_u003b((&param_97));
    let _e354 = at_5;
    param_98 = (_e354 + 3i);
    let _e356 = lightTexel_u0028_i1_u003b((&param_98));
    return mat4x4<f32>(vec4<f32>(_e347.x, _e347.y, _e347.z, _e347.w), vec4<f32>(_e350.x, _e350.y, _e350.z, _e350.w), vec4<f32>(_e353.x, _e353.y, _e353.z, _e353.w), vec4<f32>(_e356.x, _e356.y, _e356.z, _e356.w));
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

    let _e380 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e380));
    let _e384 = size_3[0u];
    tile_2 = vec2((_e384 / 6f));
    let _e387 = (*setting);
    slot = (i32(_e387) - 1i);
    let _e391 = size_3[1u];
    let _e393 = tile_2[1u];
    rows = i32(((_e391 / _e393) + 0.5f));
    let _e397 = (*distanceToLight);
    let _e400 = tile_2[0u];
    footprint = ((2f * _e397) / _e400);
    let _e402 = (*shadowSpread);
    let _e403 = footprint;
    footprint = (_e403 * _e402);
    let _e405 = surfaceNormal;
    param_99 = _e405;
    param_100 = vec3<f32>(0f, 1f, 0f);
    let _e406 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    normal = _e406;
    let _e407 = normal;
    let _e408 = (*l);
    nl = dot(_e407, _e408);
    let _e410 = nl;
    if (_e410 < 0f) {
        let _e412 = normal;
        normal = -(_e412);
    }
    let _e414 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e414 > 1f));
    let _e417 = world;
    let _e418 = shadowOffset;
    let _e420 = footprint;
    let _e421 = normal;
    let _e422 = nl;
    let _e423 = nl;
    let _e429 = towardLight;
    let _e430 = (*l);
    receiver = ((_e417 + _e418) + (((_e421 * sqrt(max(0f, (1f - (_e422 * _e423))))) + (_e430 * _e429)) * _e420));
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
    phi_3424_ = _e480;
    if !(_e480) {
        let _e483 = p_5[2u];
        phi_3424_ = (_e483 > 1f);
    }
    let _e486 = phi_3424_;
    phi_3435_ = _e486;
    if !(_e486) {
        let _e488 = p_5;
        phi_3435_ = any((abs(_e488.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e494 = phi_3435_;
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

    let _e355 = (*v_5);
    let _e356 = (*l_1);
    param_108 = (_e355 + _e356);
    let _e358 = (*n_9);
    param_109 = _e358;
    let _e359 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
    h_3 = _e359;
    let _e360 = (*n_9);
    let _e361 = (*l_1);
    nl_1 = clamp(dot(_e360, _e361), 0f, 1f);
    let _e364 = (*n_9);
    let _e365 = (*v_5);
    nv_1 = clamp(dot(_e364, _e365), 0f, 1f);
    let _e368 = (*n_9);
    let _e369 = h_3;
    nh = clamp(dot(_e368, _e369), 0f, 1f);
    let _e372 = (*v_5);
    let _e373 = h_3;
    vh = clamp(dot(_e372, _e373), 0f, 1f);
    let _e376 = (*roughness_4);
    let _e377 = (*roughness_4);
    alpha = (_e376 * _e377);
    let _e379 = alpha;
    let _e380 = alpha;
    a2_ = (_e379 * _e380);
    let _e382 = nh;
    let _e383 = nh;
    let _e386 = a2_;
    let _e387 = nh;
    let _e389 = nh;
    f_4 = ((1f - (_e382 * _e383)) + ((_e386 * _e387) * _e389));
    let _e392 = a2_;
    let _e393 = f_4;
    let _e395 = f_4;
    distribution = (_e392 / ((3.1415927f * _e393) * _e395));
    let _e398 = nl_1;
    let _e399 = nv_1;
    let _e400 = nv_1;
    let _e402 = a2_;
    let _e405 = a2_;
    let _e409 = nv_1;
    let _e410 = nl_1;
    let _e411 = nl_1;
    let _e413 = a2_;
    let _e416 = a2_;
    smith = ((_e398 * sqrt((((_e399 * _e400) * (1f - _e402)) + _e405))) + (_e409 * sqrt((((_e410 * _e411) * (1f - _e413)) + _e416))));
    let _e421 = smith;
    if (_e421 > 0f) {
        let _e423 = (*highlight);
        let _e424 = distribution;
        let _e426 = smith;
        local_13 = ((_e423 * _e424) * (0.5f / _e426));
    } else {
        local_13 = 0f;
    }
    let _e429 = local_13;
    specular = _e429;
    let _e430 = vh;
    schlick = pow((1f - _e430), 5f);
    let _e433 = (*base_3);
    let _e436 = specular;
    let _e438 = schlick;
    dielectric = mix((_e433 / vec3(3.1415927f)), vec3(_e436), vec3((0.04f + (0.96f * _e438))));
    let _e443 = (*base_3);
    let _e444 = schlick;
    let _e447 = specular;
    metal = (mix(_e443, vec3<f32>(1f, 1f, 1f), vec3(_e444)) * _e447);
    let _e449 = nl_1;
    let _e451 = dielectric;
    let _e452 = metal;
    let _e453 = (*metallic_2);
    return (mix(_e451, _e452, vec3(_e453)) * (3.1415927f * _e449));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e335 = (*scatter)[0u];
    let _e337 = (*scatter)[1u];
    let _e339 = (*scatter)[2u];
    mostScatter = max(_e335, max(_e337, _e339));
    let _e342 = (*shadow_1);
    let _e345 = mostScatter;
    let _e346 = (*scatter);
    return pow(vec3(max(_e342, 0.00001f)), clamp((vec3(_e345) / max(_e346, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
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

    let _e353 = (*v_6);
    let _e354 = (*l_2);
    param_110 = (_e353 + _e354);
    let _e356 = (*n_10);
    param_111 = _e356;
    let _e357 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_110), (&param_111));
    h_4 = _e357;
    let _e358 = (*n_10);
    let _e359 = (*l_2);
    let _e362 = (*smoothNormal);
    let _e363 = (*l_2);
    let _e366 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e358, _e359)), vec3(dot(_e362, _e363)), min((_e366 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e370 = facing_1;
    let _e371 = (*scatter_1);
    let _e373 = (*scatter_1);
    wrapLight = clamp(((_e370 + _e371) / (vec3(1f) + _e373)), vec3(0f), vec3(1f));
    let _e380 = wrapLight;
    let _e382 = (*scatter_1);
    let _e386 = (*scatter_1);
    let _e390 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e380, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e382)) * (vec3(2f) + _e386)) / (vec3(2f) + (_e390 * 2f)));
    let _e395 = (*v_6);
    let _e396 = h_4;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e395, _e396), 0f, 1f)), 5f)));
    let _e403 = (*base_4);
    let _e404 = fresnel;
    let _e407 = wrapDiffuse;
    param_112 = vec3<f32>(0f, 0f, 0f);
    param_113 = 0f;
    let _e409 = (*roughness_5);
    param_114 = _e409;
    let _e410 = (*highlight_1);
    param_115 = _e410;
    let _e411 = (*n_10);
    param_116 = _e411;
    let _e412 = (*v_6);
    param_117 = _e412;
    let _e413 = (*l_2);
    param_118 = _e413;
    let _e414 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
    return (((_e403 * (1f - _e404)) * _e407) + _e414);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e333 = (*width_1);
    let _e335 = (*offset);
    let _e337 = (*offset);
    let _e339 = (*width_1);
    let _e340 = (*width_1);
    return ((0.3989423f / _e333) * exp((((-0.5f * _e335) * _e337) / (_e339 * _e340))));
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

    let _e367 = (*t_2);
    let _e368 = (*l_3);
    sinL = clamp(dot(_e367, _e368), -1f, 1f);
    let _e371 = (*t_2);
    let _e372 = (*v_7);
    sinV = clamp(dot(_e371, _e372), -1f, 1f);
    let _e375 = sinV;
    let _e377 = sinL;
    cosD = cos((0.5f * abs((asin(_e375) - asin(_e377)))));
    let _e383 = (*l_3);
    let _e384 = sinL;
    let _e385 = (*t_2);
    lAcross = (_e383 - (_e385 * _e384));
    let _e388 = (*v_7);
    let _e389 = sinV;
    let _e390 = (*t_2);
    vAcross = (_e388 - (_e390 * _e389));
    let _e393 = lAcross;
    let _e394 = vAcross;
    let _e396 = lAcross;
    let _e397 = lAcross;
    let _e399 = vAcross;
    let _e400 = vAcross;
    cosPhi = (dot(_e393, _e394) * inverseSqrt(((dot(_e396, _e397) * dot(_e399, _e400)) + 0.000001f)));
    let _e406 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e406)), 0f, 1f));
    let _e411 = (*roughness_6);
    let _e412 = (*roughness_6);
    width_2 = max((_e411 * _e412), 0.03f);
    let _e417 = unnamed.drawFiber[1u];
    scaleLean = _e417;
    let _e418 = sinL;
    let _e419 = sinV;
    sinSum = (_e418 + _e419);
    let _e421 = (*v_7);
    let _e422 = (*l_3);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e421, _e422))), 0f, 1f))), 5f);
    let _e430 = (*base_5);
    hairPigment = clamp(_e430, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e432 = (*highlight_2);
    let _e433 = sinSum;
    let _e434 = scaleLean;
    let _e437 = width_2;
    param_119 = _e437;
    param_120 = (_e433 + (2f * _e434));
    let _e438 = strandLobe_u0028_f1_u003b_f1_u003b((&param_119), (&param_120));
    let _e441 = cosHalf;
    let _e443 = grazeWeight;
    light_6 = vec3(((((_e432 * _e438) * 0.25f) * _e441) * (0.0465f + (0.9535f * _e443))));
    let _e448 = cosD;
    let _e450 = cosD;
    bentIndex = ((1.19f / _e448) + (0.36f * _e450));
    let _e453 = cosPhi;
    let _e456 = bentIndex;
    let _e459 = cosHalf;
    h_5 = ((1f + ((0.6f - (0.8f * _e453)) / _e456)) * _e459);
    let _e461 = cosD;
    let _e462 = h_5;
    let _e463 = h_5;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e461 * sqrt(clamp((1f - (_e462 * _e463)), 0f, 1f)))), 5f))));
    let _e474 = hairPigment;
    let _e475 = h_5;
    let _e476 = h_5;
    let _e478 = bentIndex;
    let _e479 = bentIndex;
    let _e486 = cosD;
    passOnce = pow(_e474, vec3(((0.5f * sqrt(clamp((1f - ((_e475 * _e476) / (_e478 * _e479))), 0f, 1f))) / _e486)));
    let _e492 = unnamed.drawFiber[0u];
    let _e493 = width_2;
    let _e495 = sinSum;
    let _e496 = scaleLean;
    param_121 = (0.5f * _e493);
    param_122 = (_e495 - _e496);
    let _e498 = strandLobe_u0028_f1_u003b_f1_u003b((&param_121), (&param_122));
    let _e500 = cosPhi;
    let _e505 = passIn;
    let _e507 = passIn;
    let _e509 = passOnce;
    let _e511 = light_6;
    light_6 = (_e511 + (_e509 * ((((_e492 * _e498) * exp(((-3.65f * _e500) - 3.98f))) * _e505) * _e507)));
    let _e513 = cosD;
    edge_2 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e513)), 5f))));
    let _e520 = (*highlight_2);
    let _e521 = width_2;
    let _e523 = sinSum;
    let _e524 = scaleLean;
    param_123 = (2f * _e521);
    param_124 = (_e523 - (4f * _e524));
    let _e527 = strandLobe_u0028_f1_u003b_f1_u003b((&param_123), (&param_124));
    let _e529 = cosPhi;
    let _e534 = edge_2;
    let _e536 = edge_2;
    let _e538 = edge_2;
    let _e541 = hairPigment;
    let _e542 = cosD;
    let _e547 = light_6;
    light_6 = (_e547 + (pow(_e541, vec3((0.8f / _e542))) * (((((_e520 * _e527) * exp(((17f * _e529) - 16.78f))) * _e534) * _e536) * (1f - _e538))));
    let _e549 = vAcross;
    param_125 = _e549;
    let _e550 = (*v_7);
    param_126 = _e550;
    let _e551 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    facing_2 = _e551;
    let _e552 = facing_2;
    let _e553 = (*l_3);
    wrapLight_1 = clamp(((dot(_e552, _e553) + 1f) * 0.25f), 0f, 1f);
    let _e558 = hairPigment;
    pigmentLuma = max(dot(_e558, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e561 = hairPigment;
    let _e563 = wrapLight_1;
    let _e567 = hairPigment;
    let _e568 = pigmentLuma;
    let _e571 = (*shadow_2);
    let _e576 = light_6;
    light_6 = (_e576 + (((sqrt(_e561) * _e563) / vec3(3.1415927f)) * pow((_e567 / vec3(_e568)), vec3((1f - _e571)))));
    let _e578 = light_6;
    return (max(_e578, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e428 = (*i_5);
    let _e431 = unnamed_1.cascadeTexels[_e428];
    texel_2 = _e431;
    let _e434 = unnamed_1.cascadeView[3u];
    count_3 = _e434;
    let _e435 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e435).y);
    let _e441 = unnamed_1.cascadeSettings[1u];
    let _e442 = texel_2;
    let _e443 = size_4;
    let _e446 = size_4;
    radius = max((_e441 / (_e442 * _e443)), (1.5f / _e446));
    let _e449 = (*i_5);
    let _e452 = unnamed_1.cascadeMatrices[_e449];
    m_1 = _e452;
    let _e453 = m_1;
    let _e454 = (*p_6);
    let _e455 = (*n_11);
    let _e456 = texel_2;
    let _e459 = (_e454 + (_e455 * (1.4f * _e456)));
    c_7 = (_e453 * vec4<f32>(_e459.x, _e459.y, _e459.z, 1f));
    let _e465 = m_1;
    let _e466 = (*dpdx_);
    ex = (_e465 * vec4<f32>(_e466.x, _e466.y, _e466.z, 0f)).xyz;
    let _e473 = m_1;
    let _e474 = (*dpdy_);
    ey = (_e473 * vec4<f32>(_e474.x, _e474.y, _e474.z, 0f)).xyz;
    let _e481 = ex;
    ux = (_e481.xy * 0.5f);
    let _e484 = ey;
    uy = (_e484.xy * 0.5f);
    let _e487 = c_7;
    uv_5 = ((_e487.xy * 0.5f) + vec2(0.5f));
    let _e493 = uv_5[1u];
    uv_5[1u] = (1f - _e493);
    let _e497 = ux[1u];
    ux[1u] = -(_e497);
    let _e501 = uy[1u];
    uy[1u] = -(_e501);
    let _e505 = ux[0u];
    let _e507 = uy[1u];
    let _e510 = ux[1u];
    let _e512 = uy[0u];
    det = ((_e505 * _e507) - (_e510 * _e512));
    let _e515 = det;
    if (abs(_e515) > 0.00000000000001f) {
        let _e519 = ex[2u];
        let _e521 = uy[1u];
        let _e524 = ey[2u];
        let _e526 = ux[1u];
        let _e530 = ey[2u];
        let _e532 = ux[0u];
        let _e535 = ex[2u];
        let _e537 = uy[0u];
        let _e541 = det;
        local_14 = (vec2<f32>(((_e519 * _e521) - (_e524 * _e526)), ((_e530 * _e532) - (_e535 * _e537))) / vec2(_e541));
    } else {
        local_14 = vec2<f32>(0f, 0f);
    }
    let _e544 = local_14;
    slope_1 = _e544;
    let _e545 = radius;
    let _e547 = texel_2;
    let _e549 = size_4;
    let _e551 = (*i_5);
    let _e554 = unnamed_1.cascadeDepths[_e551];
    limit_1 = ((((4f * _e545) * _e547) * _e549) / _e554);
    let _e557 = c_7[2u];
    let _e558 = texel_2;
    let _e560 = (*i_5);
    let _e563 = unnamed_1.cascadeDepths[_e560];
    let _e566 = slope_1;
    let _e568 = size_4;
    let _e570 = limit_1;
    z_1 = ((_e557 - ((0.6f * _e558) / _e563)) - min((length(_e566) / _e568), _e570));
    let _e573 = size_4;
    lo_4 = vec2((0.5f / _e573));
    let _e576 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e576);
    v_8 = 0f;
    let _e578 = entersSurface_u0028_();
    lightEnters_1 = _e578;
    let _e579 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e579);
    let _e581 = uv_5;
    let _e582 = offset_1;
    let _e584 = lo_4;
    let _e585 = hi_4;
    q_2 = clamp((_e581 + _e582), _e584, _e585);
    let _e587 = z_1;
    let _e588 = slope_1;
    let _e589 = offset_1;
    let _e591 = limit_1;
    let _e593 = limit_1;
    plane = (_e587 + clamp(dot(_e588, _e589), -(_e591), _e593));
    let _e596 = (*i_5);
    let _e599 = q_2[0u];
    let _e601 = count_3;
    let _e604 = q_2[1u];
    let _e606 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e596) + _e599) / _e601), _e604), 0f);
    d_7 = _e606.x;
    let _e608 = lightEnters_1;
    if _e608 {
        let _e609 = plane;
        let _e610 = d_7;
        let _e612 = (*i_5);
        let _e615 = unnamed_1.cascadeDepths[_e612];
        param_127 = ((_e609 - _e610) * _e615);
        let _e617 = pastOccluder_u0028_f1_u003b((&param_127));
        local_15 = _e617;
    } else {
        let _e618 = plane;
        let _e619 = d_7;
        local_15 = step(_e618, _e619);
    }
    let _e621 = local_15;
    let _e622 = v_8;
    v_8 = (_e622 + _e621);
    let _e624 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e624);
    let _e626 = uv_5;
    let _e627 = offset_2;
    let _e629 = lo_4;
    let _e630 = hi_4;
    q_3 = clamp((_e626 + _e627), _e629, _e630);
    let _e632 = z_1;
    let _e633 = slope_1;
    let _e634 = offset_2;
    let _e636 = limit_1;
    let _e638 = limit_1;
    plane_1 = (_e632 + clamp(dot(_e633, _e634), -(_e636), _e638));
    let _e641 = (*i_5);
    let _e644 = q_3[0u];
    let _e646 = count_3;
    let _e649 = q_3[1u];
    let _e651 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e641) + _e644) / _e646), _e649), 0f);
    d_8 = _e651.x;
    let _e653 = lightEnters_1;
    if _e653 {
        let _e654 = plane_1;
        let _e655 = d_8;
        let _e657 = (*i_5);
        let _e660 = unnamed_1.cascadeDepths[_e657];
        param_128 = ((_e654 - _e655) * _e660);
        let _e662 = pastOccluder_u0028_f1_u003b((&param_128));
        local_16 = _e662;
    } else {
        let _e663 = plane_1;
        let _e664 = d_8;
        local_16 = step(_e663, _e664);
    }
    let _e666 = local_16;
    let _e667 = v_8;
    v_8 = (_e667 + _e666);
    let _e669 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e669);
    let _e671 = uv_5;
    let _e672 = offset_3;
    let _e674 = lo_4;
    let _e675 = hi_4;
    q_4 = clamp((_e671 + _e672), _e674, _e675);
    let _e677 = z_1;
    let _e678 = slope_1;
    let _e679 = offset_3;
    let _e681 = limit_1;
    let _e683 = limit_1;
    plane_2 = (_e677 + clamp(dot(_e678, _e679), -(_e681), _e683));
    let _e686 = (*i_5);
    let _e689 = q_4[0u];
    let _e691 = count_3;
    let _e694 = q_4[1u];
    let _e696 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e686) + _e689) / _e691), _e694), 0f);
    d_9 = _e696.x;
    let _e698 = lightEnters_1;
    if _e698 {
        let _e699 = plane_2;
        let _e700 = d_9;
        let _e702 = (*i_5);
        let _e705 = unnamed_1.cascadeDepths[_e702];
        param_129 = ((_e699 - _e700) * _e705);
        let _e707 = pastOccluder_u0028_f1_u003b((&param_129));
        local_17 = _e707;
    } else {
        let _e708 = plane_2;
        let _e709 = d_9;
        local_17 = step(_e708, _e709);
    }
    let _e711 = local_17;
    let _e712 = v_8;
    v_8 = (_e712 + _e711);
    let _e714 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e714);
    let _e716 = uv_5;
    let _e717 = offset_4;
    let _e719 = lo_4;
    let _e720 = hi_4;
    q_5 = clamp((_e716 + _e717), _e719, _e720);
    let _e722 = z_1;
    let _e723 = slope_1;
    let _e724 = offset_4;
    let _e726 = limit_1;
    let _e728 = limit_1;
    plane_3 = (_e722 + clamp(dot(_e723, _e724), -(_e726), _e728));
    let _e731 = (*i_5);
    let _e734 = q_5[0u];
    let _e736 = count_3;
    let _e739 = q_5[1u];
    let _e741 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e731) + _e734) / _e736), _e739), 0f);
    d_10 = _e741.x;
    let _e743 = lightEnters_1;
    if _e743 {
        let _e744 = plane_3;
        let _e745 = d_10;
        let _e747 = (*i_5);
        let _e750 = unnamed_1.cascadeDepths[_e747];
        param_130 = ((_e744 - _e745) * _e750);
        let _e752 = pastOccluder_u0028_f1_u003b((&param_130));
        local_18 = _e752;
    } else {
        let _e753 = plane_3;
        let _e754 = d_10;
        local_18 = step(_e753, _e754);
    }
    let _e756 = local_18;
    let _e757 = v_8;
    v_8 = (_e757 + _e756);
    let _e759 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e759);
    let _e761 = uv_5;
    let _e762 = offset_5;
    let _e764 = lo_4;
    let _e765 = hi_4;
    q_6 = clamp((_e761 + _e762), _e764, _e765);
    let _e767 = z_1;
    let _e768 = slope_1;
    let _e769 = offset_5;
    let _e771 = limit_1;
    let _e773 = limit_1;
    plane_4 = (_e767 + clamp(dot(_e768, _e769), -(_e771), _e773));
    let _e776 = (*i_5);
    let _e779 = q_6[0u];
    let _e781 = count_3;
    let _e784 = q_6[1u];
    let _e786 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e776) + _e779) / _e781), _e784), 0f);
    d_11 = _e786.x;
    let _e788 = lightEnters_1;
    if _e788 {
        let _e789 = plane_4;
        let _e790 = d_11;
        let _e792 = (*i_5);
        let _e795 = unnamed_1.cascadeDepths[_e792];
        param_131 = ((_e789 - _e790) * _e795);
        let _e797 = pastOccluder_u0028_f1_u003b((&param_131));
        local_19 = _e797;
    } else {
        let _e798 = plane_4;
        let _e799 = d_11;
        local_19 = step(_e798, _e799);
    }
    let _e801 = local_19;
    let _e802 = v_8;
    v_8 = (_e802 + _e801);
    let _e804 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e804);
    let _e806 = uv_5;
    let _e807 = offset_6;
    let _e809 = lo_4;
    let _e810 = hi_4;
    q_7 = clamp((_e806 + _e807), _e809, _e810);
    let _e812 = z_1;
    let _e813 = slope_1;
    let _e814 = offset_6;
    let _e816 = limit_1;
    let _e818 = limit_1;
    plane_5 = (_e812 + clamp(dot(_e813, _e814), -(_e816), _e818));
    let _e821 = (*i_5);
    let _e824 = q_7[0u];
    let _e826 = count_3;
    let _e829 = q_7[1u];
    let _e831 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e821) + _e824) / _e826), _e829), 0f);
    d_12 = _e831.x;
    let _e833 = lightEnters_1;
    if _e833 {
        let _e834 = plane_5;
        let _e835 = d_12;
        let _e837 = (*i_5);
        let _e840 = unnamed_1.cascadeDepths[_e837];
        param_132 = ((_e834 - _e835) * _e840);
        let _e842 = pastOccluder_u0028_f1_u003b((&param_132));
        local_20 = _e842;
    } else {
        let _e843 = plane_5;
        let _e844 = d_12;
        local_20 = step(_e843, _e844);
    }
    let _e846 = local_20;
    let _e847 = v_8;
    v_8 = (_e847 + _e846);
    let _e849 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e849);
    let _e851 = uv_5;
    let _e852 = offset_7;
    let _e854 = lo_4;
    let _e855 = hi_4;
    q_8 = clamp((_e851 + _e852), _e854, _e855);
    let _e857 = z_1;
    let _e858 = slope_1;
    let _e859 = offset_7;
    let _e861 = limit_1;
    let _e863 = limit_1;
    plane_6 = (_e857 + clamp(dot(_e858, _e859), -(_e861), _e863));
    let _e866 = (*i_5);
    let _e869 = q_8[0u];
    let _e871 = count_3;
    let _e874 = q_8[1u];
    let _e876 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e866) + _e869) / _e871), _e874), 0f);
    d_13 = _e876.x;
    let _e878 = lightEnters_1;
    if _e878 {
        let _e879 = plane_6;
        let _e880 = d_13;
        let _e882 = (*i_5);
        let _e885 = unnamed_1.cascadeDepths[_e882];
        param_133 = ((_e879 - _e880) * _e885);
        let _e887 = pastOccluder_u0028_f1_u003b((&param_133));
        local_21 = _e887;
    } else {
        let _e888 = plane_6;
        let _e889 = d_13;
        local_21 = step(_e888, _e889);
    }
    let _e891 = local_21;
    let _e892 = v_8;
    v_8 = (_e892 + _e891);
    let _e894 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e894);
    let _e896 = uv_5;
    let _e897 = offset_8;
    let _e899 = lo_4;
    let _e900 = hi_4;
    q_9 = clamp((_e896 + _e897), _e899, _e900);
    let _e902 = z_1;
    let _e903 = slope_1;
    let _e904 = offset_8;
    let _e906 = limit_1;
    let _e908 = limit_1;
    plane_7 = (_e902 + clamp(dot(_e903, _e904), -(_e906), _e908));
    let _e911 = (*i_5);
    let _e914 = q_9[0u];
    let _e916 = count_3;
    let _e919 = q_9[1u];
    let _e921 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e911) + _e914) / _e916), _e919), 0f);
    d_14 = _e921.x;
    let _e923 = lightEnters_1;
    if _e923 {
        let _e924 = plane_7;
        let _e925 = d_14;
        let _e927 = (*i_5);
        let _e930 = unnamed_1.cascadeDepths[_e927];
        param_134 = ((_e924 - _e925) * _e930);
        let _e932 = pastOccluder_u0028_f1_u003b((&param_134));
        local_22 = _e932;
    } else {
        let _e933 = plane_7;
        let _e934 = d_14;
        local_22 = step(_e933, _e934);
    }
    let _e936 = local_22;
    let _e937 = v_8;
    v_8 = (_e937 + _e936);
    let _e939 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e939);
    let _e941 = uv_5;
    let _e942 = offset_9;
    let _e944 = lo_4;
    let _e945 = hi_4;
    q_10 = clamp((_e941 + _e942), _e944, _e945);
    let _e947 = z_1;
    let _e948 = slope_1;
    let _e949 = offset_9;
    let _e951 = limit_1;
    let _e953 = limit_1;
    plane_8 = (_e947 + clamp(dot(_e948, _e949), -(_e951), _e953));
    let _e956 = (*i_5);
    let _e959 = q_10[0u];
    let _e961 = count_3;
    let _e964 = q_10[1u];
    let _e966 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e956) + _e959) / _e961), _e964), 0f);
    d_15 = _e966.x;
    let _e968 = lightEnters_1;
    if _e968 {
        let _e969 = plane_8;
        let _e970 = d_15;
        let _e972 = (*i_5);
        let _e975 = unnamed_1.cascadeDepths[_e972];
        param_135 = ((_e969 - _e970) * _e975);
        let _e977 = pastOccluder_u0028_f1_u003b((&param_135));
        local_23 = _e977;
    } else {
        let _e978 = plane_8;
        let _e979 = d_15;
        local_23 = step(_e978, _e979);
    }
    let _e981 = local_23;
    let _e982 = v_8;
    v_8 = (_e982 + _e981);
    let _e984 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e984);
    let _e986 = uv_5;
    let _e987 = offset_10;
    let _e989 = lo_4;
    let _e990 = hi_4;
    q_11 = clamp((_e986 + _e987), _e989, _e990);
    let _e992 = z_1;
    let _e993 = slope_1;
    let _e994 = offset_10;
    let _e996 = limit_1;
    let _e998 = limit_1;
    plane_9 = (_e992 + clamp(dot(_e993, _e994), -(_e996), _e998));
    let _e1001 = (*i_5);
    let _e1004 = q_11[0u];
    let _e1006 = count_3;
    let _e1009 = q_11[1u];
    let _e1011 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1001) + _e1004) / _e1006), _e1009), 0f);
    d_16 = _e1011.x;
    let _e1013 = lightEnters_1;
    if _e1013 {
        let _e1014 = plane_9;
        let _e1015 = d_16;
        let _e1017 = (*i_5);
        let _e1020 = unnamed_1.cascadeDepths[_e1017];
        param_136 = ((_e1014 - _e1015) * _e1020);
        let _e1022 = pastOccluder_u0028_f1_u003b((&param_136));
        local_24 = _e1022;
    } else {
        let _e1023 = plane_9;
        let _e1024 = d_16;
        local_24 = step(_e1023, _e1024);
    }
    let _e1026 = local_24;
    let _e1027 = v_8;
    v_8 = (_e1027 + _e1026);
    let _e1029 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1029);
    let _e1031 = uv_5;
    let _e1032 = offset_11;
    let _e1034 = lo_4;
    let _e1035 = hi_4;
    q_12 = clamp((_e1031 + _e1032), _e1034, _e1035);
    let _e1037 = z_1;
    let _e1038 = slope_1;
    let _e1039 = offset_11;
    let _e1041 = limit_1;
    let _e1043 = limit_1;
    plane_10 = (_e1037 + clamp(dot(_e1038, _e1039), -(_e1041), _e1043));
    let _e1046 = (*i_5);
    let _e1049 = q_12[0u];
    let _e1051 = count_3;
    let _e1054 = q_12[1u];
    let _e1056 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1046) + _e1049) / _e1051), _e1054), 0f);
    d_17 = _e1056.x;
    let _e1058 = lightEnters_1;
    if _e1058 {
        let _e1059 = plane_10;
        let _e1060 = d_17;
        let _e1062 = (*i_5);
        let _e1065 = unnamed_1.cascadeDepths[_e1062];
        param_137 = ((_e1059 - _e1060) * _e1065);
        let _e1067 = pastOccluder_u0028_f1_u003b((&param_137));
        local_25 = _e1067;
    } else {
        let _e1068 = plane_10;
        let _e1069 = d_17;
        local_25 = step(_e1068, _e1069);
    }
    let _e1071 = local_25;
    let _e1072 = v_8;
    v_8 = (_e1072 + _e1071);
    let _e1074 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1074);
    let _e1076 = uv_5;
    let _e1077 = offset_12;
    let _e1079 = lo_4;
    let _e1080 = hi_4;
    q_13 = clamp((_e1076 + _e1077), _e1079, _e1080);
    let _e1082 = z_1;
    let _e1083 = slope_1;
    let _e1084 = offset_12;
    let _e1086 = limit_1;
    let _e1088 = limit_1;
    plane_11 = (_e1082 + clamp(dot(_e1083, _e1084), -(_e1086), _e1088));
    let _e1091 = (*i_5);
    let _e1094 = q_13[0u];
    let _e1096 = count_3;
    let _e1099 = q_13[1u];
    let _e1101 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1091) + _e1094) / _e1096), _e1099), 0f);
    d_18 = _e1101.x;
    let _e1103 = lightEnters_1;
    if _e1103 {
        let _e1104 = plane_11;
        let _e1105 = d_18;
        let _e1107 = (*i_5);
        let _e1110 = unnamed_1.cascadeDepths[_e1107];
        param_138 = ((_e1104 - _e1105) * _e1110);
        let _e1112 = pastOccluder_u0028_f1_u003b((&param_138));
        local_26 = _e1112;
    } else {
        let _e1113 = plane_11;
        let _e1114 = d_18;
        local_26 = step(_e1113, _e1114);
    }
    let _e1116 = local_26;
    let _e1117 = v_8;
    v_8 = (_e1117 + _e1116);
    let _e1119 = v_8;
    return (_e1119 / 12f);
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

    let _e355 = (*p_7);
    let _e357 = unnamed.camera;
    let _e361 = unnamed_1.cascadeView;
    depth = dot((_e355 - _e357.xyz), _e361.xyz);
    let _e366 = unnamed_1.cascadeView[3u];
    count_4 = i32(_e366);
    let _e370 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e370;
    i_6 = 0i;
    loop {
        let _e371 = i_6;
        if (_e371 < 4i) {
            let _e373 = i_6;
            let _e374 = count_4;
            if (_e373 >= _e374) {
                break;
            }
            let _e376 = i_6;
            let _e379 = unnamed_1.cascadeSplits[_e376];
            split = _e379;
            let _e380 = depth;
            let _e381 = split;
            if (_e380 <= _e381) {
                let _e383 = i_6;
                param_139 = _e383;
                let _e384 = (*p_7);
                param_140 = _e384;
                let _e385 = (*n_12);
                param_141 = _e385;
                let _e386 = (*dpdx_1);
                param_142 = _e386;
                let _e387 = (*dpdy_1);
                param_143 = _e387;
                let _e388 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_139), (&param_140), (&param_141), (&param_142), (&param_143));
                v_9 = _e388;
                let _e389 = split;
                let _e390 = previous_1;
                let _e394 = unnamed_1.cascadeSettings[0u];
                band = ((_e389 - _e390) * _e394);
                let _e396 = band;
                if (_e396 > 0f) {
                    let _e398 = split;
                    let _e399 = band;
                    let _e401 = split;
                    let _e402 = depth;
                    local_27 = smoothstep((_e398 - _e399), _e401, _e402);
                } else {
                    local_27 = 0f;
                }
                let _e404 = local_27;
                f_5 = _e404;
                let _e405 = f_5;
                if (_e405 > 0f) {
                    let _e407 = v_9;
                    let _e408 = i_6;
                    let _e410 = count_4;
                    if ((_e408 + 1i) < _e410) {
                        let _e412 = i_6;
                        param_144 = (_e412 + 1i);
                        let _e414 = (*p_7);
                        param_145 = _e414;
                        let _e415 = (*n_12);
                        param_146 = _e415;
                        let _e416 = (*dpdx_1);
                        param_147 = _e416;
                        let _e417 = (*dpdy_1);
                        param_148 = _e417;
                        let _e418 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
                        local_28 = _e418;
                    } else {
                        local_28 = 1f;
                    }
                    let _e419 = local_28;
                    let _e420 = f_5;
                    v_9 = mix(_e407, _e419, _e420);
                }
                let _e422 = v_9;
                return _e422;
            }
            let _e423 = split;
            previous_1 = _e423;
            continue;
        } else {
            break;
        }
        continuing {
            let _e424 = i_6;
            i_6 = (_e424 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_6: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_19: f32;
    var local_29: f32;
    var param_149: f32;

    let _e337 = (*uv_6);
    let _e338 = textureSample(shadowMapTexture, shadowMapSampler, _e337);
    d_19 = _e338.x;
    let _e340 = entersSurface_u0028_();
    if _e340 {
        let _e341 = (*z_2);
        let _e342 = d_19;
        let _e344 = (*range_1);
        param_149 = ((_e341 - _e342) * _e344);
        let _e346 = pastOccluder_u0028_f1_u003b((&param_149));
        local_29 = _e346;
    } else {
        let _e347 = (*z_2);
        let _e348 = d_19;
        local_29 = step(_e347, _e348);
    }
    let _e350 = local_29;
    return _e350;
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

    let _e355 = (*p_8);
    let _e357 = (*p_8);
    edge_3 = min(_e355.xy, (vec2(1f) - _e357.xy));
    let _e363 = edge_3[0u];
    let _e365 = edge_3[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e363, _e365));
    let _e368 = fade_1;
    let _e369 = (_e368 == 0f);
    phi_519_ = _e369;
    if !(_e369) {
        let _e372 = (*p_8)[2u];
        phi_519_ = (_e372 < 0f);
    }
    let _e375 = phi_519_;
    phi_526_ = _e375;
    if !(_e375) {
        let _e378 = (*p_8)[2u];
        phi_526_ = (_e378 > 1f);
    }
    let _e381 = phi_526_;
    if _e381 {
        return 1f;
    }
    let _e382 = textureDimensions(shadowMapTexture, 0i);
    d_20 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e382)));
    let _e388 = (*p_8)[2u];
    z_3 = (_e388 - 0.00024f);
    range_2 = 0f;
    let _e393 = unnamed.drawLightProjection[0][2u];
    let _e397 = unnamed.drawLightProjection[1][2u];
    let _e401 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e393, _e397, _e401)), 0.000001f));
    let _e406 = z_3;
    param_150 = _e406;
    let _e407 = (*p_8);
    param_151 = _e407.xy;
    let _e409 = range_2;
    param_152 = _e409;
    let _e410 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_150), (&param_151), (&param_152));
    v_10 = _e410;
    let _e411 = d_20;
    a_3 = (_e411 * vec2<f32>(0.53f, 1.23f));
    let _e413 = d_20;
    b_1 = (_e413 * vec2<f32>(1.23f, -0.53f));
    let _e415 = (*p_8);
    let _e417 = a_3;
    let _e419 = z_3;
    param_153 = _e419;
    param_154 = (_e415.xy + _e417);
    let _e420 = range_2;
    param_155 = _e420;
    let _e421 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_153), (&param_154), (&param_155));
    let _e422 = (*p_8);
    let _e424 = a_3;
    let _e426 = z_3;
    param_156 = _e426;
    param_157 = (_e422.xy - _e424);
    let _e427 = range_2;
    param_158 = _e427;
    let _e428 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_156), (&param_157), (&param_158));
    let _e430 = v_10;
    v_10 = (_e430 + (_e421 + _e428));
    let _e432 = (*p_8);
    let _e434 = b_1;
    let _e436 = z_3;
    param_159 = _e436;
    param_160 = (_e432.xy + _e434);
    let _e437 = range_2;
    param_161 = _e437;
    let _e438 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_159), (&param_160), (&param_161));
    let _e439 = (*p_8);
    let _e441 = b_1;
    let _e443 = z_3;
    param_162 = _e443;
    param_163 = (_e439.xy - _e441);
    let _e444 = range_2;
    param_164 = _e444;
    let _e445 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_162), (&param_163), (&param_164));
    let _e447 = v_10;
    v_10 = (_e447 + (_e438 + _e445));
    let _e449 = v_10;
    let _e451 = fade_1;
    return mix(1f, (_e449 * 0.2f), _e451);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e333 = (*p_9);
    a_4 = fract((_e333.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e337 = a_4;
    let _e338 = a_4;
    let _e343 = a_4;
    a_4 = (_e343 + vec3(dot(_e337, (_e338.yzx + vec3(33.33f)))));
    let _e347 = a_4[0u];
    let _e349 = a_4[1u];
    let _e352 = a_4[2u];
    return fract(((_e347 + _e349) * _e352));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_165: vec2<f32>;
    var param_166: vec2<f32>;
    var param_167: vec2<f32>;
    var param_168: vec2<f32>;

    let _e338 = (*p_10);
    q_14 = floor(_e338);
    let _e340 = (*p_10);
    f_6 = fract(_e340);
    let _e342 = f_6;
    let _e343 = f_6;
    let _e345 = f_6;
    f_6 = ((_e342 * _e343) * (vec2(3f) - (_e345 * 2f)));
    let _e350 = q_14;
    param_165 = _e350;
    let _e351 = hash21_u0028_vf2_u003b((&param_165));
    let _e352 = q_14;
    param_166 = (_e352 + vec2<f32>(1f, 0f));
    let _e354 = hash21_u0028_vf2_u003b((&param_166));
    let _e356 = f_6[0u];
    let _e358 = q_14;
    param_167 = (_e358 + vec2<f32>(0f, 1f));
    let _e360 = hash21_u0028_vf2_u003b((&param_167));
    let _e361 = q_14;
    param_168 = (_e361 + vec2<f32>(1f, 1f));
    let _e363 = hash21_u0028_vf2_u003b((&param_168));
    let _e365 = f_6[0u];
    let _e368 = f_6[1u];
    return mix(mix(_e351, _e354, _e356), mix(_e360, _e363, _e365), _e368);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_13: f32;
    var param_169: vec2<f32>;
    var param_170: vec2<f32>;
    var param_171: vec2<f32>;

    let _e340 = (*xz);
    let _e341 = (*motion);
    let _e343 = (*time);
    let _e347 = (*motion)[2u];
    p_11 = ((_e340 - (_e341.xy * _e343)) / vec2(_e347));
    let _e350 = p_11;
    param_169 = _e350;
    let _e351 = noise2_u0028_vf2_u003b((&param_169));
    let _e353 = p_11;
    param_170 = ((_e353 * 2.03f) + vec2(7.1f));
    let _e357 = noise2_u0028_vf2_u003b((&param_170));
    let _e360 = p_11;
    param_171 = ((_e360 * 4.11f) + vec2(2.3f));
    let _e364 = noise2_u0028_vf2_u003b((&param_171));
    n_13 = (((0.5f * _e351) + (0.3f * _e357)) + (0.2f * _e364));
    let _e368 = (*layer_4)[2u];
    let _e372 = (*layer_4)[2u];
    let _e375 = n_13;
    return smoothstep(((1f - _e368) - 0.12f), ((1f - _e372) + 0.12f), _e375);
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
        let _e344 = (*layer_5)[1u];
        phi_2162_ = (_e344 <= 0f);
    }
    let _e347 = phi_2162_;
    phi_2169_ = _e347;
    if !(_e347) {
        let _e350 = (*motion_1)[3u];
        phi_2169_ = (_e350 <= 0f);
    }
    let _e353 = phi_2169_;
    phi_2176_ = _e353;
    if !(_e353) {
        let _e356 = (*l_4)[1u];
        phi_2176_ = (_e356 <= 0.01f);
    }
    let _e359 = phi_2176_;
    if _e359 {
        return 1f;
    }
    let _e361 = (*layer_5)[0u];
    let _e363 = (*layer_5)[1u];
    let _e367 = (*p_12)[1u];
    let _e370 = (*l_4)[1u];
    t_3 = (((_e361 + (0.5f * _e363)) - _e367) / _e370);
    let _e372 = t_3;
    if (_e372 <= 0f) {
        return 1f;
    }
    let _e374 = (*p_12);
    let _e376 = (*l_4);
    let _e378 = t_3;
    param_172 = (_e374.xz + (_e376.xz * _e378));
    let _e381 = (*time_1);
    param_173 = _e381;
    let _e382 = (*layer_5);
    param_174 = _e382;
    let _e383 = (*motion_1);
    param_175 = _e383;
    let _e384 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_172), (&param_173), (&param_174), (&param_175));
    let _e386 = (*layer_5)[3u];
    let _e389 = (*layer_5)[1u];
    let _e393 = (*l_4)[1u];
    depth_1 = ((((_e384 * _e386) * _e389) * 0.6f) / _e393);
    let _e395 = depth_1;
    let _e399 = (*motion_1)[3u];
    return mix(1f, exp(-(_e395)), _e399);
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

    let _e377 = unnamed.sun;
    param_176 = _e377.xyz;
    param_177 = vec3<f32>(0f, 0f, 0f);
    let _e379 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    l_5 = _e379;
    let _e380 = world;
    param_178 = _e380;
    let _e381 = l_5;
    param_179 = _e381;
    let _e384 = unnamed.camera[3u];
    param_180 = _e384;
    let _e386 = unnamed_1.cloudLayer;
    param_181 = _e386;
    let _e388 = unnamed_1.cloudMotion;
    param_182 = _e388;
    let _e389 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182));
    clouds = _e389;
    phi_2281_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e393 = unnamed_1.cascadeView[3u];
        phi_2281_ = (_e393 < 0.5f);
    }
    let _e396 = phi_2281_;
    if _e396 {
        let _e398 = unnamed.drawLightProjection;
        let _e399 = world;
        let _e400 = surfaceNormal;
        let _e402 = (_e399 + (_e400 * 0.022f));
        shadowCoord = (_e398 * vec4<f32>(_e402.x, _e402.y, _e402.z, 1f)).xyz;
        let _e409 = shadowCoord;
        let _e413 = ((_e409.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e413.x;
        shadowCoord[1u] = _e413.y;
        let _e418 = entersSurface_u0028_();
        if _e418 {
            let _e420 = unnamed.drawLightProjection;
            let _e421 = world;
            let _e422 = shadowOffset;
            let _e423 = (_e421 + _e422);
            param_183 = (((_e420 * vec4<f32>(_e423.x, _e423.y, _e423.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e432 = visibility_u0028_vf3_u003b((&param_183));
            let _e433 = clouds;
            return (_e432 * _e433);
        }
        let _e435 = (*through);
        if (_e435 > 0f) {
            let _e437 = shadowCoord;
            let _e439 = unnamed.drawLightProjection;
            let _e440 = l_5;
            let _e441 = (*through);
            let _e442 = (_e440 * _e441);
            param_184 = (_e437 + ((_e439 * vec4<f32>(_e442.x, _e442.y, _e442.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e451 = visibility_u0028_vf3_u003b((&param_184));
            let _e452 = clouds;
            return (_e451 * _e452);
        }
        let _e454 = shadowCoord;
        param_185 = _e454;
        let _e455 = visibility_u0028_vf3_u003b((&param_185));
        let _e456 = clouds;
        return (_e455 * _e456);
    }
    let _e458 = (*n_14);
    let _e459 = l_5;
    if (dot(_e458, _e459) < 0f) {
        let _e462 = (*n_14);
        local_30 = -(_e462);
    } else {
        let _e464 = (*n_14);
        local_30 = _e464;
    }
    let _e465 = local_30;
    b_2 = _e465;
    let _e466 = entersSurface_u0028_();
    lightEnters_2 = _e466;
    let _e467 = lightEnters_2;
    if _e467 {
        let _e468 = world;
        let _e469 = shadowOffset;
        param_186 = (_e468 + _e469);
        let _e471 = l_5;
        param_187 = _e471;
        let _e472 = (*dpdx_2);
        param_188 = _e472;
        let _e473 = (*dpdy_2);
        param_189 = _e473;
        let _e474 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188), (&param_189));
        let _e475 = clouds;
        return (_e474 * _e475);
    }
    let _e477 = (*through);
    if (_e477 > 0f) {
        let _e479 = world;
        let _e480 = l_5;
        let _e481 = (*through);
        param_190 = (_e479 + (_e480 * _e481));
        let _e484 = b_2;
        param_191 = _e484;
        let _e485 = (*dpdx_2);
        param_192 = _e485;
        let _e486 = (*dpdy_2);
        param_193 = _e486;
        let _e487 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193));
        let _e488 = clouds;
        return (_e487 * _e488);
    }
    let _e490 = world;
    param_194 = _e490;
    let _e491 = b_2;
    param_195 = _e491;
    let _e492 = (*dpdx_2);
    param_196 = _e492;
    let _e493 = (*dpdy_2);
    param_197 = _e493;
    let _e494 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_194), (&param_195), (&param_196), (&param_197));
    let _e495 = clouds;
    return (_e494 * _e495);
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
        let _e347 = layer_6;
        if (_e347 < 2i) {
            let _e349 = (*xz_1);
            let _e351 = layer_6;
            let _e354 = layer_6;
            p_13 = ((_e349 * 3.1f) + vec2<f32>((f32(_e351) * 17.3f), (f32(_e354) * 7.9f)));
            let _e359 = p_13;
            cell_3 = floor(_e359);
            let _e361 = cell_3;
            let _e362 = layer_6;
            param_208 = (_e361 + vec2((f32(_e362) * 31f)));
            let _e367 = hash21_u0028_vf2_u003b((&param_208));
            seed = _e367;
            let _e368 = cell_3;
            let _e371 = seed;
            let _e372 = cell_3;
            param_209 = (_e372 + vec2(5.7f));
            let _e375 = hash21_u0028_vf2_u003b((&param_209));
            center_1 = ((_e368 + vec2(0.25f)) + (vec2<f32>(_e371, _e375) * 0.5f));
            let _e379 = (*time_2);
            let _e381 = seed;
            age = fract(((_e379 * 1.1f) + (_e381 * 7.3f)));
            let _e385 = p_13;
            let _e386 = center_1;
            d_21 = (_e385 - _e386);
            let _e388 = d_21;
            r_3 = length(_e388);
            let _e390 = r_3;
            let _e391 = age;
            ring = (_e390 - (_e391 * 0.45f));
            let _e394 = ring;
            let _e397 = ring;
            let _e399 = ring;
            let _e404 = age;
            wave = ((sin((_e394 * 42f)) * exp(((-(_e397) * _e399) * 160f))) * (1f - _e404));
            let _e407 = r_3;
            if (_e407 > 0.0001f) {
                let _e409 = d_21;
                let _e410 = r_3;
                let _e413 = wave;
                local_32 = ((_e409 / vec2(_e410)) * _e413);
            } else {
                local_32 = vec2<f32>(0f, 0f);
            }
            let _e415 = local_32;
            let _e416 = slope_2;
            slope_2 = (_e416 + _e415);
            continue;
        } else {
            break;
        }
        continuing {
            let _e418 = layer_6;
            layer_6 = (_e418 + 1i);
        }
    }
    let _e420 = slope_2;
    return (_e420 * 0.5f);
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

    let _e365 = world;
    param_210 = _e365;
    let _e366 = shelterCover_u0028_vf3_u003b((&param_210));
    boxes = _e366;
    let _e367 = boxes;
    let _e368 = world;
    param_211 = _e368;
    let _e369 = (*geometric);
    param_212 = _e369;
    param_213 = 0i;
    let _e370 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_211), (&param_212), (&param_213));
    cover_2 = max(_e367, _e370);
    let _e375 = unnamed_1.weatherData[0i][0u];
    let _e379 = unnamed_1.weatherData[1i][0u];
    let _e380 = cover_2;
    wet = mix(_e375, _e379, _e380);
    snow = 0f;
    let _e385 = unnamed_1.weatherData[0i][2u];
    let _e389 = unnamed_1.weatherData[1i][1u];
    if ((_e385 + _e389) > 0f) {
        let _e395 = unnamed_1.weatherData[0i][2u];
        let _e399 = unnamed_1.weatherData[1i][1u];
        let _e400 = boxes;
        let _e401 = world;
        param_214 = _e401;
        let _e402 = (*geometric);
        param_215 = _e402;
        param_216 = 1i;
        let _e403 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_214), (&param_215), (&param_216));
        snow = mix(_e395, _e399, max(_e400, _e403));
    }
    let _e409 = unnamed_1.weatherData[0i][1u];
    let _e410 = cover_2;
    puddles = (_e409 * (1f - _e410));
    let _e416 = unnamed_1.weatherData[20i][3u];
    let _e417 = cover_2;
    rings = (_e416 * (1f - _e417));
    let _e421 = (*geometric)[1u];
    up = clamp(_e421, 0f, 1f);
    let _e423 = world;
    let _e428 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e423.xz / vec2(max(_e428, 0.001f)));
    let _e432 = xz_2;
    param_217 = _e432;
    let _e433 = noise2_u0028_vf2_u003b((&param_217));
    let _e435 = xz_2;
    param_218 = ((_e435 * 2.7f) + vec2(3.1f));
    let _e439 = noise2_u0028_vf2_u003b((&param_218));
    let _e442 = xz_2;
    param_219 = ((_e442 * 7.3f) + vec2(1.7f));
    let _e446 = noise2_u0028_vf2_u003b((&param_219));
    pattern = (((0.62f * _e433) + (0.26f * _e439)) + (0.12f * _e446));
    let _e449 = wet;
    if (_e449 > 0f) {
        let _e451 = wet;
        let _e452 = up;
        let _e456 = pattern;
        w_1 = ((_e451 * (0.45f + (0.55f * _e452))) * (0.85f + (0.3f * _e456)));
        let _e460 = w_1;
        w_1 = clamp(_e460, 0f, 1f);
        let _e462 = w_1;
        let _e464 = (*metallic_3);
        let _e468 = (*base_6);
        (*base_6) = (_e468 * (1f - ((0.5f * _e462) * (1f - _e464))));
        let _e470 = (*roughness_7);
        let _e471 = (*roughness_7);
        let _e473 = w_1;
        (*roughness_7) = mix(_e470, min(_e471, 0.12f), _e473);
    }
    let _e475 = puddles;
    let _e477 = up;
    if ((_e475 > 0f) && (_e477 > 0.9f)) {
        let _e480 = puddles;
        let _e483 = puddles;
        let _e486 = pattern;
        let _e489 = up;
        water = (smoothstep(((1f - _e480) - 0.04f), ((1f - _e483) + 0.04f), (1f - _e486)) * smoothstep(0.9f, 0.97f, _e489));
        let _e492 = water;
        let _e494 = (*metallic_3);
        let _e498 = (*base_6);
        (*base_6) = (_e498 * (1f - ((0.35f * _e492) * (1f - _e494))));
        let _e500 = (*metallic_3);
        let _e501 = water;
        (*metallic_3) = mix(_e500, 0f, _e501);
        let _e503 = (*roughness_7);
        let _e504 = water;
        (*roughness_7) = mix(_e503, 0.02f, _e504);
        let _e506 = (*ao_2);
        let _e507 = water;
        (*ao_2) = mix(_e506, 1f, _e507);
        let _e509 = rings;
        if (_e509 > 0f) {
            let _e511 = rings;
            let _e512 = world;
            param_220 = _e512.xz;
            let _e516 = unnamed.camera[3u];
            param_221 = _e516;
            let _e517 = ripples_u0028_vf2_u003b_f1_u003b((&param_220), (&param_221));
            local_33 = (_e517 * _e511);
        } else {
            local_33 = vec2<f32>(0f, 0f);
        }
        let _e519 = local_33;
        slope_3 = _e519;
        let _e520 = (*n_15);
        let _e522 = slope_3[0u];
        let _e525 = slope_3[1u];
        let _e529 = water;
        (*n_15) = normalize(mix(_e520, normalize(vec3<f32>(-(_e522), 1f, -(_e525))), vec3(_e529)));
    }
    let _e533 = snow;
    if (_e533 > 0f) {
        let _e535 = up;
        level = smoothstep(0.1f, 0.7f, _e535);
        let _e537 = level;
        let _e538 = snow;
        let _e541 = snow;
        let _e544 = pattern;
        let _e547 = world;
        param_222 = (_e547.xz * 9.1f);
        let _e550 = noise2_u0028_vf2_u003b((&param_222));
        lying = (_e537 * smoothstep(((1f - _e538) - 0.1f), ((1f - _e541) + 0.1f), ((1f - (0.5f * _e544)) - (0.5f * _e550))));
        let _e555 = lying;
        snowCover = _e555;
        let _e556 = (*base_6);
        let _e557 = lying;
        (*base_6) = mix(_e556, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e557));
        let _e560 = (*metallic_3);
        let _e561 = lying;
        (*metallic_3) = mix(_e560, 0f, _e561);
        let _e563 = (*roughness_7);
        let _e564 = lying;
        (*roughness_7) = mix(_e563, 0.7f, _e564);
        let _e566 = (*ao_2);
        let _e567 = lying;
        (*ao_2) = mix(_e566, 1f, _e567);
        let _e569 = (*n_15);
        let _e570 = (*geometric);
        let _e571 = lying;
        (*n_15) = normalize(mix(_e569, _e570, vec3(_e571)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;

    let _e338 = coord;
    let _e339 = dpdx(_e338);
    uvX = _e339;
    let _e340 = coord;
    let _e341 = dpdy(_e340);
    uvY = _e341;
    let _e343 = uvX[0u];
    let _e345 = uvY[1u];
    let _e348 = uvX[1u];
    let _e350 = uvY[0u];
    det_1 = ((_e343 * _e345) - (_e348 * _e350));
    let _e353 = (*dpdy_3);
    let _e355 = uvX[0u];
    let _e357 = (*dpdx_3);
    let _e359 = uvY[0u];
    let _e362 = det_1;
    param_223 = (((_e353 * _e355) - (_e357 * _e359)) * select(1f, -1f, (_e362 < 0f)));
    param_224 = vec3<f32>(0f, 1f, 0f);
    let _e366 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    return _e366;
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

    let _e346 = world;
    let _e347 = dpdx(_e346);
    dx = _e347;
    let _e348 = world;
    let _e349 = dpdy(_e348);
    dy = _e349;
    let _e350 = coord;
    let _e351 = dpdx(_e350);
    uvX_1 = _e351;
    let _e352 = coord;
    let _e353 = dpdy(_e352);
    uvY_1 = _e353;
    let _e355 = uvX_1[0u];
    let _e357 = uvY_1[1u];
    let _e360 = uvX_1[1u];
    let _e362 = uvY_1[0u];
    det_2 = ((_e355 * _e357) - (_e360 * _e362));
    let _e365 = det_2;
    let _e366 = det_2;
    let _e368 = uvX_1;
    let _e369 = uvX_1;
    let _e372 = uvY_1;
    let _e373 = uvY_1;
    if ((_e365 * _e366) <= ((0.0000000001f * dot(_e368, _e369)) * dot(_e372, _e373))) {
        let _e377 = (*n_16);
        return _e377;
    }
    let _e378 = dx;
    let _e380 = uvY_1[1u];
    let _e382 = dy;
    let _e384 = uvX_1[1u];
    let _e387 = det_2;
    du = (((_e378 * _e380) - (_e382 * _e384)) * sign(_e387));
    let _e390 = dy;
    let _e392 = uvX_1[0u];
    let _e394 = dx;
    let _e396 = uvY_1[0u];
    let _e399 = det_2;
    dv = (((_e390 * _e392) - (_e394 * _e396)) * sign(_e399));
    let _e402 = du;
    let _e403 = (*n_16);
    let _e404 = (*n_16);
    let _e405 = du;
    tangent = (_e402 - (_e403 * dot(_e404, _e405)));
    let _e409 = tangent;
    let _e410 = tangent;
    let _e412 = du;
    let _e413 = du;
    if (dot(_e409, _e410) <= (0.0000000001f * dot(_e412, _e413))) {
        let _e417 = (*n_16);
        return _e417;
    }
    let _e418 = tangent;
    tangent = normalize(_e418);
    let _e420 = (*n_16);
    let _e421 = tangent;
    bitangent = cross(_e420, _e421);
    let _e423 = bitangent;
    let _e424 = dv;
    handedness = dot(_e423, _e424);
    let _e426 = handedness;
    let _e427 = handedness;
    let _e429 = dv;
    let _e430 = dv;
    if ((_e426 * _e427) <= (0.0000000001f * dot(_e429, _e430))) {
        let _e434 = (*n_16);
        return _e434;
    }
    let _e435 = (*sampleRGB);
    local_34 = ((_e435 * 2f) - vec3(1f));
    let _e441 = unnamed.emissionNormal[3u];
    let _e442 = local_34;
    let _e444 = (_e442.xy * _e441);
    local_34[0u] = _e444.x;
    local_34[1u] = _e444.y;
    let _e449 = tangent;
    let _e451 = local_34[0u];
    let _e453 = bitangent;
    let _e454 = handedness;
    let _e458 = local_34[1u];
    let _e461 = (*n_16);
    let _e463 = local_34[2u];
    param_225 = (((_e449 * _e451) + ((_e453 * sign(_e454)) * _e458)) + (_e461 * _e463));
    let _e466 = (*n_16);
    param_226 = _e466;
    let _e467 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_225), (&param_226));
    return _e467;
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

    let _e529 = unnamed.baseFactor;
    let _e530 = albedo;
    base_7 = (_e529 * _e530);
    let _e533 = unnamed.emissionNormal;
    emission = _e533.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e535 = surfaceNormal;
    param_227 = _e535;
    param_228 = vec3<f32>(0f, 1f, 0f);
    let _e536 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_227), (&param_228));
    n_17 = _e536;
    let _e537 = cardWorld_1;
    let _e538 = dpdx(_e537);
    dpdx_4 = _e538;
    let _e539 = cardWorld_1;
    let _e540 = dpdy(_e539);
    dpdy_4 = _e540;
    let _e542 = gl_FragCoord_1[2u];
    let _e543 = dpdx(_e542);
    let _e545 = gl_FragCoord_1[2u];
    let _e546 = dpdy(_e545);
    depthSlope_1 = vec2<f32>(_e543, _e546);
    let _e549 = metalRoughOcclusion[3u];
    if (_e549 > 0.5f) {
        let _e551 = mapRegion;
        tile_3 = (_e551.zw * 0.5f);
        let _e554 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e554)));
        let _e559 = mapRegion;
        let _e561 = coord;
        let _e562 = tile_3;
        let _e564 = edge_4;
        let _e565 = edge_4;
        let _e566 = tile_3;
        let _e567 = edge_4;
        uv_7 = (_e559.xy + clamp((_e561 * _e562), _e564, max(_e565, (_e566 - _e567))));
        let _e572 = uv_7;
        let _e573 = textureSample(atlasTexture, atlasSampler, _e572);
        colorMap = _e573;
        let _e574 = colorMap;
        param_229 = _e574.xyz;
        let _e576 = srgbToLinear_u0028_vf3_u003b((&param_229));
        let _e578 = colorMap[3u];
        let _e583 = base_7;
        base_7 = (_e583 * vec4<f32>(_e576.x, _e576.y, _e576.z, _e578));
        let _e585 = uv_7;
        let _e587 = tile_3[0u];
        let _e590 = textureSample(atlasTexture, atlasSampler, (_e585 + vec2<f32>(_e587, 0f)));
        let _e591 = n_17;
        param_230 = _e591;
        param_231 = _e590.xyz;
        let _e593 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_230), (&param_231));
        n_17 = _e593;
        let _e594 = uv_7;
        let _e596 = tile_3[1u];
        let _e599 = textureSample(atlasTexture, atlasSampler, (_e594 + vec2<f32>(0f, _e596)));
        orm = _e599.xyz;
        let _e601 = uv_7;
        let _e602 = tile_3;
        let _e604 = textureSample(atlasTexture, atlasSampler, (_e601 + _e602));
        param_232 = _e604.xyz;
        let _e606 = srgbToLinear_u0028_vf3_u003b((&param_232));
        let _e607 = emission;
        emission = (_e607 * _e606);
    }
    let _e609 = bakedMaterial;
    orm = _e609.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e613 = unnamed.drawFiber[3u];
    isStrand = (_e613 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e615 = isStrand;
    if _e615 {
        let _e618 = unnamed.drawFiber[3u];
        if (_e618 > 1.5f) {
            let _e620 = surfaceNormal;
            param_233 = _e620;
            param_234 = vec3<f32>(0f, 1f, 0f);
            let _e621 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_233), (&param_234));
            local_35 = _e621;
        } else {
            let _e622 = dpdx_4;
            param_235 = _e622;
            let _e623 = dpdy_4;
            param_236 = _e623;
            let _e624 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
            local_35 = _e624;
        }
        let _e625 = local_35;
        strand = _e625;
    }
    let _e627 = unnamed.drawScatter;
    scatter_2 = _e627.xyz;
    let _e630 = metalRoughOcclusion[0u];
    let _e632 = orm[2u];
    metallic_4 = clamp((_e630 * _e632), 0f, 1f);
    let _e636 = metalRoughOcclusion[1u];
    let _e638 = orm[1u];
    roughness_8 = clamp((_e636 * _e638), 0.045f, 1f);
    let _e642 = orm[0u];
    let _e644 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e642, _e644);
    let _e647 = unnamed.drawThin;
    thin = _e647.xyz;
    let _e650 = bakedMaterial[3u];
    let _e651 = thin;
    thin = (_e651 * _e650);
    let _e656 = unnamed_1.weatherData[1i][3u];
    let _e657 = (_e656 > 0f);
    phi_6839_ = _e657;
    if !(_e657) {
        let _e661 = unnamed_1.weatherData[0i];
        let _e664 = unnamed_1.weatherData[0i];
        let _e669 = unnamed_1.weatherData[1i][0u];
        let _e674 = unnamed_1.weatherData[1i][1u];
        phi_6839_ = (((dot(_e661, _e664) + _e669) + _e674) > 0f);
    }
    let _e678 = phi_6839_;
    weather = _e678;
    if NO_WEATHER {
        weather = false;
    }
    let _e679 = weather;
    if _e679 {
        let _e680 = base_7;
        b_3 = _e680.xyz;
        let _e682 = surfaceNormal;
        param_237 = _e682;
        param_238 = vec3<f32>(0f, 1f, 0f);
        let _e683 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
        let _e684 = b_3;
        param_239 = _e684;
        let _e685 = metallic_4;
        param_240 = _e685;
        let _e686 = roughness_8;
        param_241 = _e686;
        let _e687 = ao_3;
        param_242 = _e687;
        let _e688 = n_17;
        param_243 = _e688;
        param_244 = _e683;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
        let _e689 = param_239;
        b_3 = _e689;
        let _e690 = param_240;
        metallic_4 = _e690;
        let _e691 = param_241;
        roughness_8 = _e691;
        let _e692 = param_242;
        ao_3 = _e692;
        let _e693 = param_243;
        n_17 = _e693;
        let _e694 = b_3;
        base_7[0u] = _e694.x;
        base_7[1u] = _e694.y;
        base_7[2u] = _e694.z;
    }
    let _e701 = base_7;
    shadedBase = _e701.xyz;
    let _e703 = metallic_4;
    let _e705 = snowCover;
    let _e708 = scatter_2;
    scatter_2 = (_e708 * ((1f - _e703) * (1f - _e705)));
    let _e712 = unnamed.drawScatter[3u];
    let _e713 = (_e712 > 0f);
    phi_6895_ = _e713;
    if _e713 {
        let _e714 = scatter_2;
        phi_6895_ = any((_e714 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e718 = phi_6895_;
    isSoft = _e718;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e719 = surfaceNormal;
    param_245 = _e719;
    let _e720 = n_17;
    param_246 = _e720;
    let _e721 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_245), (&param_246));
    smoothNormal_1 = _e721;
    let _e722 = snowCover;
    if (_e722 > 0.5f) {
        isStrand = false;
    }
    let _e724 = isSoft;
    if _e724 {
        let _e727 = unnamed.drawScatter[3u];
        lightDepth = _e727;
        let _e728 = smoothNormal_1;
        let _e731 = unnamed.drawScatter[3u];
        shadowOffset = (_e728 * _e731);
    }
    let _e733 = isStrand;
    if _e733 {
        isSoft = false;
        let _e736 = unnamed.drawFiber[2u];
        lightDepth = _e736;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e737 = metallic_4;
    let _e739 = snowCover;
    let _e742 = thin;
    thin = (_e742 * ((1f - _e737) * (1f - _e739)));
    let _e744 = thin;
    translucent = any((_e744 > vec3<f32>(0f, 0f, 0f)));
    let _e747 = shadedBase;
    let _e748 = thin;
    let _e753 = shadedBase;
    shadedBase = (_e753 / max(vec3<f32>(1f, 1f, 1f), (_e747 * (vec3(1f) + _e748))));
    let _e755 = shadedBase;
    let _e756 = thin;
    farBase = (_e755 * _e756);
    let _e759 = unnamed.camera;
    let _e761 = world;
    param_247 = (_e759.xyz - _e761);
    let _e763 = n_17;
    param_248 = _e763;
    let _e764 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_247), (&param_248));
    v_11 = _e764;
    let _e766 = unnamed.sun;
    param_249 = _e766.xyz;
    param_250 = vec3<f32>(0f, 0f, 0f);
    let _e768 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_249), (&param_250));
    l_6 = _e768;
    let _e769 = isStrand;
    if _e769 {
        let _e772 = unnamed.drawFiber[3u];
        if (_e772 > 1.5f) {
            let _e774 = strand;
            let _e775 = v_11;
            param_251 = (_e774 + (_e775 * 0.5f));
            let _e778 = strand;
            param_252 = _e778;
            let _e779 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_36 = _e779;
        } else {
            let _e780 = v_11;
            let _e781 = strand;
            let _e782 = v_11;
            let _e783 = strand;
            param_253 = (_e780 - (_e781 * dot(_e782, _e783)));
            let _e787 = n_17;
            param_254 = _e787;
            let _e788 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
            local_36 = _e788;
        }
        let _e789 = local_36;
        n_17 = _e789;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_7000_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e793 = unnamed_1.cascadeView[3u];
        phi_7000_ = (_e793 < 0.5f);
    }
    let _e796 = phi_7000_;
    phi_7008_ = _e796;
    if !(_e796) {
        let _e798 = n_17;
        let _e799 = l_6;
        phi_7008_ = (dot(_e798, _e799) > 0f);
    }
    let _e803 = phi_7008_;
    let _e804 = translucent;
    let _e806 = isSoft;
    let _e808 = isStrand;
    let _e809 = (((_e803 || _e804) || _e806) || _e808);
    phi_7020_ = _e809;
    if !(_e809) {
        let _e811 = debugView_u0028_();
        phi_7020_ = (_e811 == 9i);
    }
    let _e814 = phi_7020_;
    if _e814 {
        let _e815 = surfaceNormal;
        param_255 = _e815;
        let _e816 = n_17;
        param_256 = _e816;
        let _e817 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        let _e818 = translucent;
        phi_7035_ = _e818;
        if _e818 {
            let _e819 = n_17;
            let _e820 = l_6;
            phi_7035_ = (dot(_e819, _e820) < 0f);
        }
        let _e824 = phi_7035_;
        if _e824 {
            let _e827 = unnamed.drawThin[3u];
            local_37 = _e827;
        } else {
            local_37 = 0f;
        }
        param_257 = _e817;
        let _e828 = dpdx_4;
        param_258 = _e828;
        let _e829 = dpdy_4;
        param_259 = _e829;
        let _e830 = depthSlope_1;
        param_260 = _e830;
        let _e831 = local_37;
        param_261 = _e831;
        let _e832 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261));
        shadow_3 = _e832;
        let _e833 = shadow_3;
        if (_e833 > 0f) {
            let _e835 = isStrand;
            if _e835 {
                let _e836 = shadedBase;
                param_262 = _e836;
                let _e837 = roughness_8;
                param_263 = _e837;
                param_264 = 1f;
                let _e838 = strand;
                param_265 = _e838;
                let _e839 = v_11;
                param_266 = _e839;
                let _e840 = l_6;
                param_267 = _e840;
                let _e841 = shadow_3;
                param_268 = _e841;
                let _e842 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267), (&param_268));
                direct_1 = _e842;
            } else {
                let _e843 = isSoft;
                if _e843 {
                    let _e844 = shadedBase;
                    param_269 = _e844;
                    let _e845 = roughness_8;
                    param_270 = _e845;
                    param_271 = 1f;
                    let _e846 = scatter_2;
                    param_272 = _e846;
                    let _e847 = n_17;
                    param_273 = _e847;
                    let _e848 = smoothNormal_1;
                    param_274 = _e848;
                    let _e849 = v_11;
                    param_275 = _e849;
                    let _e850 = l_6;
                    param_276 = _e850;
                    let _e851 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274), (&param_275), (&param_276));
                    let _e852 = shadow_3;
                    param_277 = _e852;
                    let _e853 = scatter_2;
                    param_278 = _e853;
                    let _e854 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_277), (&param_278));
                    let _e855 = shadow_3;
                    direct_1 = (_e851 * (_e854 / vec3(_e855)));
                } else {
                    let _e859 = shadedBase;
                    param_279 = _e859;
                    let _e860 = metallic_4;
                    param_280 = _e860;
                    let _e861 = roughness_8;
                    param_281 = _e861;
                    param_282 = 1f;
                    let _e862 = n_17;
                    param_283 = _e862;
                    let _e863 = v_11;
                    param_284 = _e863;
                    let _e864 = l_6;
                    param_285 = _e864;
                    let _e865 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_279), (&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285));
                    direct_1 = _e865;
                }
            }
            let _e866 = translucent;
            if _e866 {
                let _e867 = farBase;
                let _e868 = n_17;
                let _e869 = l_6;
                let _e875 = direct_1;
                direct_1 = (_e875 + (_e867 * (0.96f * max(-(dot(_e868, _e869)), 0f))));
            }
            let _e879 = unnamed_1.skyLight[0i];
            let _e881 = shadow_3;
            let _e883 = direct_1;
            direct_1 = (_e883 * (_e879.xyz * _e881));
        }
    }
    first_2 = 0i;
    count_5 = 0i;
    let _e888 = unnamed_1.localLights[0i][0u];
    clustered = (_e888 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e890 = clustered;
    if _e890 {
        let _e893 = unnamed_1.localLights[1i];
        grid_3 = _e893;
        let _e896 = unnamed_1.localLights[2i];
        slices = _e896;
        let _e897 = screenPosition;
        let _e900 = screenPosition[2u];
        ndc_5 = (_e897.xy / vec2(_e900));
        let _e903 = ndc_5;
        let _e907 = grid_3;
        let _e911 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e903 * 0.5f) + vec2(0.5f)) * _e907.xy)), vec2<f32>(0f, 0f), (_e911.xy - vec2(1f))));
        let _e917 = world;
        let _e919 = unnamed.camera;
        range_3 = length((_e917 - _e919.xyz));
        let _e923 = range_3;
        let _e925 = slices[0u];
        if (_e923 <= _e925) {
            local_38 = 0i;
        } else {
            let _e927 = range_3;
            let _e929 = slices[0u];
            let _e933 = slices[1u];
            local_38 = i32(floor((log((_e927 / _e929)) * _e933)));
        }
        let _e937 = local_38;
        slice = _e937;
        let _e938 = slice;
        let _e940 = grid_3[2u];
        if (_e938 < i32(_e940)) {
            let _e943 = slice;
            let _e945 = grid_3[1u];
            let _e949 = tile_4[1u];
            let _e952 = grid_3[0u];
            let _e956 = tile_4[0u];
            cluster = ((((_e943 * i32(_e945)) + _e949) * i32(_e952)) + _e956);
            let _e959 = grid_3[3u];
            let _e961 = cluster;
            param_286 = (i32(_e959) + (_e961 / 2i));
            let _e964 = lightTexel_u0028_i1_u003b((&param_286));
            ranges = _e964;
            let _e965 = cluster;
            if ((_e965 & 1i) == 0i) {
                let _e968 = ranges;
                local_39 = _e968.xy;
            } else {
                let _e970 = ranges;
                local_39 = _e970.zw;
            }
            let _e972 = local_39;
            entry = _e972;
            let _e974 = entry[0u];
            first_2 = i32(_e974);
            let _e977 = entry[1u];
            count_5 = i32(_e977);
        }
    }
    k_2 = 0i;
    loop {
        let _e979 = k_2;
        let _e980 = count_5;
        if (_e979 < _e980) {
            let _e982 = first_2;
            let _e983 = k_2;
            item = (_e982 + _e983);
            let _e988 = unnamed_1.localLights[2i][2u];
            let _e990 = item;
            param_287 = (i32(_e988) + (_e990 / 4i));
            let _e993 = lightTexel_u0028_i1_u003b((&param_287));
            let _e994 = item;
            let _e995 = (_e994 & 3i);
            i_7 = i32(select(select(select(_e993[0i], _e993[1i], (1i == _e995)), _e993[2i], (2i == _e995)), _e993[3i], (3i == _e995)));
            let _e1011 = i_7;
            offset_13 = (4i * _e1011);
            let _e1013 = offset_13;
            param_288 = _e1013;
            let _e1014 = lightTexel_u0028_i1_u003b((&param_288));
            source = _e1014;
            let _e1015 = offset_13;
            param_289 = (_e1015 + 1i);
            let _e1017 = lightTexel_u0028_i1_u003b((&param_289));
            intensity_1 = _e1017;
            let _e1018 = intensity_1;
            if !(any((_e1018.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1023 = source;
            let _e1025 = world;
            delta = (_e1023.xyz - _e1025);
            let _e1027 = delta;
            let _e1028 = delta;
            d2_ = dot(_e1027, _e1028);
            let _e1031 = source[3u];
            let _e1033 = source[3u];
            r2_ = (_e1031 * _e1033);
            let _e1035 = d2_;
            let _e1037 = d2_;
            let _e1038 = r2_;
            if ((_e1035 <= 0.00000000000000000001f) || (_e1037 >= _e1038)) {
                continue;
            }
            let _e1041 = delta;
            let _e1042 = d2_;
            toward = (_e1041 * inverseSqrt(_e1042));
            let _e1045 = n_17;
            let _e1046 = toward;
            let _e1049 = translucent;
            let _e1052 = isSoft;
            let _e1055 = isStrand;
            if ((((dot(_e1045, _e1046) <= 0f) && !(_e1049)) && !(_e1052)) && !(_e1055)) {
                continue;
            }
            let _e1058 = d2_;
            let _e1059 = r2_;
            ratio = (_e1058 / _e1059);
            let _e1061 = ratio;
            let _e1062 = ratio;
            cutoff = max(0f, (1f - (_e1061 * _e1062)));
            let _e1066 = cutoff;
            let _e1067 = cutoff;
            let _e1069 = d2_;
            attenuation = ((_e1066 * _e1067) / max(_e1069, 0.0001f));
            let _e1073 = intensity_1[3u];
            spot_1 = (_e1073 > 0.5f);
            let _e1075 = offset_13;
            param_290 = (_e1075 + 2i);
            let _e1077 = lightTexel_u0028_i1_u003b((&param_290));
            cone = _e1077;
            let _e1078 = offset_13;
            param_291 = (_e1078 + 3i);
            let _e1080 = lightTexel_u0028_i1_u003b((&param_291));
            settings_1 = _e1080;
            shadowSpread_1 = 1f;
            let _e1081 = spot_1;
            if _e1081 {
                let _e1082 = cone;
                let _e1084 = toward;
                angle = dot(_e1082.xyz, -(_e1084));
                let _e1087 = angle;
                let _e1089 = cone[3u];
                if (_e1087 <= _e1089) {
                    continue;
                }
                let _e1092 = settings_1[0u];
                let _e1094 = cone[3u];
                if (_e1092 > _e1094) {
                    let _e1097 = cone[3u];
                    let _e1099 = settings_1[0u];
                    let _e1100 = angle;
                    let _e1102 = attenuation;
                    attenuation = (_e1102 * smoothstep(_e1097, _e1099, _e1100));
                }
                let _e1105 = cone[3u];
                let _e1107 = cone[3u];
                let _e1113 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1105 * _e1107)))) / max(0.001f, _e1113));
                let _e1116 = shadowSpread_1;
                if (_e1116 > 1f) {
                    let _e1118 = shadowSpread_1;
                    let _e1119 = angle;
                    shadowSpread_1 = max(1f, (_e1118 * _e1119));
                }
            }
            seen_1 = 1f;
            let _e1123 = settings_1[1u];
            if (_e1123 > 0.5f) {
                let _e1125 = d2_;
                let _e1128 = settings_1[1u];
                param_292 = _e1128;
                let _e1129 = spot_1;
                param_293 = _e1129;
                let _e1130 = source;
                param_294 = _e1130.xyz;
                let _e1132 = toward;
                param_295 = _e1132;
                param_296 = sqrt(_e1125);
                let _e1133 = shadowSpread_1;
                param_297 = _e1133;
                let _e1134 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_292), (&param_293), (&param_294), (&param_295), (&param_296), (&param_297));
                seen_1 = _e1134;
            }
            let _e1135 = seen_1;
            let _e1136 = attenuation;
            attenuation = (_e1136 * _e1135);
            let _e1138 = isStrand;
            if _e1138 {
                let _e1139 = shadedBase;
                param_298 = _e1139;
                let _e1140 = roughness_8;
                param_299 = _e1140;
                let _e1142 = settings_1[3u];
                param_300 = _e1142;
                let _e1143 = strand;
                param_301 = _e1143;
                let _e1144 = v_11;
                param_302 = _e1144;
                let _e1145 = toward;
                param_303 = _e1145;
                let _e1146 = seen_1;
                param_304 = _e1146;
                let _e1147 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303), (&param_304));
                reflected = _e1147;
            } else {
                let _e1148 = isSoft;
                if _e1148 {
                    let _e1149 = shadedBase;
                    param_305 = _e1149;
                    let _e1150 = roughness_8;
                    param_306 = _e1150;
                    let _e1152 = settings_1[3u];
                    param_307 = _e1152;
                    let _e1153 = scatter_2;
                    param_308 = _e1153;
                    let _e1154 = n_17;
                    param_309 = _e1154;
                    let _e1155 = smoothNormal_1;
                    param_310 = _e1155;
                    let _e1156 = v_11;
                    param_311 = _e1156;
                    let _e1157 = toward;
                    param_312 = _e1157;
                    let _e1158 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310), (&param_311), (&param_312));
                    let _e1159 = seen_1;
                    param_313 = _e1159;
                    let _e1160 = scatter_2;
                    param_314 = _e1160;
                    let _e1161 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_313), (&param_314));
                    let _e1162 = seen_1;
                    reflected = (_e1158 * (_e1161 / vec3(max(_e1162, 0.00001f))));
                } else {
                    let _e1167 = shadedBase;
                    param_315 = _e1167;
                    let _e1168 = metallic_4;
                    param_316 = _e1168;
                    let _e1169 = roughness_8;
                    param_317 = _e1169;
                    let _e1171 = settings_1[3u];
                    param_318 = _e1171;
                    let _e1172 = n_17;
                    param_319 = _e1172;
                    let _e1173 = v_11;
                    param_320 = _e1173;
                    let _e1174 = toward;
                    param_321 = _e1174;
                    let _e1175 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321));
                    reflected = _e1175;
                }
            }
            let _e1176 = translucent;
            if _e1176 {
                let _e1177 = farBase;
                let _e1178 = n_17;
                let _e1179 = toward;
                let _e1185 = reflected;
                reflected = (_e1185 + (_e1177 * (0.96f * max(-(dot(_e1178, _e1179)), 0f))));
            }
            let _e1187 = reflected;
            let _e1188 = intensity_1;
            let _e1191 = attenuation;
            let _e1194 = direct_1;
            direct_1 = (_e1194 + ((_e1187 * _e1188.xyz) * (_e1191 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1196 = k_2;
            k_2 = (_e1196 + 1i);
        }
    }
    let _e1198 = isStrand;
    if _e1198 {
        let _e1199 = roughness_8;
        local_40 = max(_e1199, 0.8f);
    } else {
        let _e1201 = roughness_8;
        local_40 = _e1201;
    }
    let _e1202 = shadedBase;
    param_322 = _e1202;
    let _e1203 = metallic_4;
    param_323 = _e1203;
    let _e1204 = local_40;
    param_324 = _e1204;
    let _e1205 = ao_3;
    param_325 = _e1205;
    let _e1206 = n_17;
    param_326 = _e1206;
    let _e1207 = v_11;
    param_327 = _e1207;
    let _e1208 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328));
    let _e1209 = param_328;
    reflection_2 = _e1209;
    ambient_1 = _e1208;
    let _e1210 = translucent;
    if _e1210 {
        let _e1211 = n_17;
        let _e1213 = farBase;
        param_329 = _e1213;
        param_330 = 0f;
        param_331 = 1f;
        let _e1214 = ao_3;
        param_332 = _e1214;
        param_333 = -(_e1211);
        let _e1215 = v_11;
        param_334 = _e1215;
        let _e1216 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335));
        let _e1217 = param_335;
        mirrored = _e1217;
        behind_1 = _e1216;
        let _e1218 = behind_1;
        let _e1219 = mirrored;
        let _e1221 = ambient_1;
        ambient_1 = (_e1221 + (_e1218 - _e1219));
    }
    let _e1223 = shadedBase;
    param_336 = _e1223;
    let _e1224 = metallic_4;
    param_337 = _e1224;
    let _e1225 = ao_3;
    param_338 = _e1225;
    let _e1226 = n_17;
    param_339 = _e1226;
    let _e1227 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_336), (&param_337), (&param_338), (&param_339));
    flash_1 = _e1227;
    let _e1228 = debugView_u0028_();
    view_1 = _e1228;
    let _e1229 = view_1;
    if (_e1229 != 0i) {
        let _e1231 = direct_1;
        let _e1232 = flash_1;
        let _e1236 = unnamed.sun[3u];
        let _e1238 = ambient_1;
        let _e1239 = reflection_2;
        let _e1243 = unnamed.sun[3u];
        let _e1245 = reflection_2;
        let _e1248 = unnamed.sun[3u];
        let _e1250 = view_1;
        param_340 = _e1250;
        let _e1251 = base_7;
        param_341 = _e1251.xyz;
        let _e1253 = n_17;
        param_342 = _e1253;
        let _e1254 = roughness_8;
        param_343 = _e1254;
        param_344 = ((_e1231 + _e1232) * _e1236);
        param_345 = ((_e1238 - _e1239) * _e1243);
        param_346 = (_e1245 * _e1248);
        let _e1255 = shadow_3;
        param_347 = _e1255;
        let _e1256 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
        return _e1256;
    }
    let _e1257 = flash_1;
    let _e1258 = ambient_1;
    ambient_1 = (_e1258 + _e1257);
    let _e1260 = direct_1;
    let _e1261 = ambient_1;
    let _e1263 = emission;
    param_348 = ((_e1260 + _e1261) + _e1263);
    let _e1265 = applyHaze_u0028_vf3_u003b((&param_348));
    let _e1268 = unnamed.sun[3u];
    radiance = (_e1265 * _e1268);
    let _e1271 = surfaceMode[1u];
    if (_e1271 > 0.5f) {
        let _e1273 = radiance;
        let _e1276 = clamp(_e1273, vec3(0f), vec3(65504f));
        let _e1278 = base_7[3u];
        return vec4<f32>(_e1276.x, _e1276.y, _e1276.z, _e1278);
    }
    let _e1283 = radiance;
    param_349 = _e1283;
    let _e1284 = linearToSrgb_u0028_vf3_u003b((&param_349));
    let _e1286 = base_7[3u];
    return vec4<f32>(_e1284.x, _e1284.y, _e1284.z, _e1286);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_6: u32;

    let _e334 = (*p_14);
    let _e337 = unnamed.impostorTile[0u];
    let _e341 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e334 * _e337) / vec3((6f * _e341))))) + vec3(512i));
    let _e350 = cell_4[0u];
    let _e354 = cell_4[1u];
    let _e359 = cell_4[2u];
    h_6 = (((bitcast<u32>(_e350) * 2654435761u) ^ (bitcast<u32>(_e354) * 2246822519u)) ^ (bitcast<u32>(_e359) * 3266489917u));
    let _e363 = h_6;
    let _e364 = h_6;
    h_6 = ((_e363 ^ (_e364 >> u32(15i))) * 2146121005u);
    let _e369 = h_6;
    let _e370 = h_6;
    h_6 = ((_e369 ^ (_e370 >> u32(14i))) * 2221713035u);
    let _e375 = h_6;
    let _e376 = h_6;
    return (f32(((_e375 ^ (_e376 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_6: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e335 = (*lod);
    let _e340 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e335)))) / _e340.xy);
    let _e344 = (*cell_5);
    let _e345 = (*at_6);
    let _e346 = inset;
    let _e347 = inset;
    let _e354 = unnamed.impostorShape[1u];
    let _e357 = unnamed.impostorShape[2u];
    let _e360 = unnamed.impostorTile[3u];
    return ((_e344 + clamp(_e345, _e346, (vec2(1f) - _e347))) / vec2<f32>(_e354, (_e357 * (1f + _e360))));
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

    let _e370 = (*view_2)[3u];
    if (_e370 <= 0f) {
        return;
    }
    let _e372 = (*view_2);
    d_22 = _e372.xyz;
    let _e375 = d_22[2u];
    let _e377 = d_22[0u];
    right = normalize(vec3<f32>(_e375, 0f, -(_e377)));
    let _e381 = d_22;
    let _e382 = right;
    up_1 = cross(_e381, _e382);
    let _e384 = d_22;
    level_1 = length(_e384.xz);
    let _e389 = unnamed.impostorCenter[3u];
    wide = _e389;
    let _e392 = unnamed.impostorShape[0u];
    tall = _e392;
    let _e393 = wide;
    let _e394 = tall;
    let _e395 = level_1;
    let _e397 = wide;
    let _e399 = d_22[1u];
    size_5 = vec2<f32>(_e393, ((_e394 * _e395) + (_e397 * _e399)));
    let _e403 = wide;
    let _e404 = level_1;
    let _e406 = tall;
    let _e408 = d_22[1u];
    deep = ((_e403 * _e404) + (_e406 * _e408));
    let _e411 = (*toward_1);
    let _e412 = d_22;
    lean = max(dot(_e411, _e412), 0.3f);
    let _e415 = cardPoint_1;
    let _e416 = right;
    let _e418 = cardPoint_1;
    let _e419 = up_1;
    at_7 = vec2<f32>(dot(_e415, _e416), dot(_e418, _e419));
    let _e422 = (*toward_1);
    let _e423 = right;
    let _e425 = (*toward_1);
    let _e426 = up_1;
    along_1 = vec2<f32>(dot(_e422, _e423), dot(_e425, _e426));
    let _e429 = at_7;
    let _e431 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e429) / _e431));
    let _e434 = uv_8;
    param_350 = _e434;
    let _e435 = (*cell_6);
    param_351 = _e435;
    let _e436 = (*lod_1);
    param_352 = _e436;
    let _e437 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_350), (&param_351), (&param_352));
    let _e438 = (*lod_1);
    let _e439 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e437, _e438);
    depth_2 = ((_e439.z * 2f) - 1f);
    let _e443 = depth_2;
    let _e444 = deep;
    let _e446 = cardPoint_1;
    let _e447 = d_22;
    let _e450 = lean;
    reach_2 = (((_e443 * _e444) - dot(_e446, _e447)) / _e450);
    let _e452 = at_7;
    let _e453 = along_1;
    let _e454 = reach_2;
    let _e458 = size_5;
    uv_8 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e452 + (_e453 * _e454))) / _e458));
    let _e461 = uv_8;
    let _e463 = any((_e461 < vec2<f32>(0f, 0f)));
    phi_8032_ = _e463;
    if !(_e463) {
        let _e465 = uv_8;
        phi_8032_ = any((_e465 > vec2<f32>(1f, 1f)));
    }
    let _e469 = phi_8032_;
    if _e469 {
        return;
    }
    let _e470 = uv_8;
    place_1 = _e470;
    let _e471 = uv_8;
    param_353 = _e471;
    let _e472 = (*cell_6);
    param_354 = _e472;
    let _e473 = (*lod_1);
    param_355 = _e473;
    let _e474 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_353), (&param_354), (&param_355));
    uv_8 = _e474;
    let _e475 = uv_8;
    let _e476 = (*lod_1);
    let _e477 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e475, _e476);
    base_8 = _e477;
    order = 0f;
    let _e479 = cardAutumn_1[3u];
    let _e480 = (_e479 < 1f);
    phi_8066_ = _e480;
    if !(_e480) {
        let _e483 = viewColumns_1[3u];
        phi_8066_ = (_e483 > 0f);
    }
    let _e486 = phi_8066_;
    phi_8072_ = _e486;
    if _e486 {
        let _e488 = base_8[3u];
        phi_8072_ = (_e488 > 0f);
    }
    let _e491 = phi_8072_;
    if _e491 {
        let _e492 = cardPoint_1;
        let _e493 = (*toward_1);
        let _e494 = reach_2;
        param_356 = (_e492 + (_e493 * _e494));
        let _e497 = impostorOrder_u0028_vf3_u003b((&param_356));
        order = _e497;
    }
    let _e499 = cardAutumn_1[3u];
    let _e500 = (_e499 < 1f);
    phi_8090_ = _e500;
    if _e500 {
        let _e502 = base_8[3u];
        phi_8090_ = (_e502 > 0f);
    }
    let _e505 = phi_8090_;
    phi_8100_ = _e505;
    if _e505 {
        let _e506 = order;
        let _e510 = cardAutumn_1[3u];
        phi_8100_ = (((_e506 * 0.998f) + 0.001f) >= _e510);
    }
    let _e513 = phi_8100_;
    if _e513 {
        let _e514 = (*cell_6);
        let _e517 = unnamed.impostorShape[2u];
        let _e520 = place_1;
        param_357 = _e520;
        param_358 = (_e514 + vec2<f32>(0f, _e517));
        let _e521 = (*lod_1);
        param_359 = _e521;
        let _e522 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_357), (&param_358), (&param_359));
        uv_8 = _e522;
        let _e523 = uv_8;
        let _e524 = (*lod_1);
        let _e525 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e523, _e524);
        base_8 = _e525;
    }
    let _e527 = (*view_2)[3u];
    let _e529 = base_8[3u];
    weight_1 = (_e527 * _e529);
    let _e531 = weight_1;
    if (_e531 <= 0f) {
        return;
    }
    let _e533 = weight_1;
    let _e535 = (*sum).alpha;
    (*sum).alpha = (_e535 + _e533);
    let _e538 = weight_1;
    let _e539 = reach_2;
    let _e542 = (*sum).reach;
    (*sum).reach = (_e542 + (_e538 * _e539));
    let _e545 = uv_8;
    let _e546 = (*lod_1);
    let _e547 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e545, _e546);
    shape_1 = _e547;
    let _e548 = shape_1;
    tilt = ((_e548.xy * 2f) - vec2(1f));
    let _e553 = uv_8;
    let _e554 = (*lod_1);
    let _e557 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e553, max((_e554 - 1f), 0f));
    rough = _e557;
    let _e559 = viewColumns_1[3u];
    let _e561 = viewRows_1[3u];
    if ((_e559 + _e561) > 0f) {
        let _e565 = viewColumns_1[3u];
        let _e567 = order;
        turned = clamp(((_e565 * 1.6f) - (0.6f * (1f - _e567))), 0f, 1f);
        let _e573 = viewRows_1[3u];
        let _e576 = cardAutumn_1;
        let _e578 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e573)), _e576.xyz, vec3(_e578));
        let _e581 = leaf;
        let _e583 = rough[3u];
        let _e586 = base_8;
        let _e588 = (_e586.xyz * mix(vec3<f32>(1f, 1f, 1f), _e581, vec3(_e583)));
        base_8[0u] = _e588.x;
        base_8[1u] = _e588.y;
        base_8[2u] = _e588.z;
    }
    let _e595 = weight_1;
    let _e596 = base_8;
    let _e600 = (*sum).color;
    (*sum).color = (_e600 + (_e596.xyz * _e595));
    let _e603 = weight_1;
    let _e604 = right;
    let _e606 = tilt[0u];
    let _e608 = up_1;
    let _e610 = tilt[1u];
    let _e613 = d_22;
    let _e614 = tilt;
    let _e615 = tilt;
    let _e624 = (*sum).normal;
    (*sum).normal = (_e624 + ((((_e604 * _e606) + (_e608 * _e610)) + (_e613 * sqrt(max(0f, (1f - dot(_e614, _e615)))))) * _e603));
    let _e627 = weight_1;
    let _e628 = rough;
    let _e629 = _e628.xyz;
    let _e631 = shape_1[3u];
    let _e638 = (*sum).material;
    (*sum).material = (_e638 + (vec4<f32>(_e629.x, _e629.y, _e629.z, _e631) * _e627));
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
    var local_41: f32;

    let _e361 = unnamed.impostorTile;
    let _e366 = unnamed.impostorCenter[3u];
    let _e369 = unnamed.impostorShape[0u];
    texels = ((_e361.xy * 0.5f) / vec2<f32>(_e366, _e369));
    let _e372 = cardPoint_1;
    let _e373 = dpdx(_e372);
    dx_1 = _e373;
    let _e374 = cardPoint_1;
    let _e375 = dpdy(_e374);
    dy_1 = _e375;
    let _e376 = dx_1;
    let _e377 = dx_1;
    let _e379 = dy_1;
    let _e380 = dy_1;
    let _e387 = texels[0u];
    let _e389 = texels[1u];
    let _e396 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e376, _e377), dot(_e379, _e380)), 0.000000000001f))) + log2(max(_e387, _e389))) - 0.5f), 0f, _e396);
    let _e398 = cardEye_1;
    let _e400 = cardPoint_1;
    ray_1 = (_e398.xyz - _e400);
    let _e402 = ray_1;
    range_4 = length(_e402);
    let _e404 = ray_1;
    let _e405 = range_4;
    toward_2 = (_e404 / vec3(_e405));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e409 = viewColumns_1[0u];
    let _e411 = viewRows_1[0u];
    let _e413 = view0_1;
    param_360 = _e413;
    param_361 = vec2<f32>(_e409, _e411);
    let _e414 = toward_2;
    param_362 = _e414;
    let _e415 = lod_2;
    param_363 = _e415;
    let _e416 = sum_1;
    param_364 = _e416;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
    let _e417 = param_364;
    sum_1 = _e417;
    let _e419 = sum_1.alpha;
    let _e421 = view1_1[3u];
    let _e424 = view2_1[3u];
    if (((_e419 + _e421) + _e424) >= 0.49f) {
        let _e428 = viewColumns_1[1u];
        let _e430 = viewRows_1[1u];
        let _e432 = view1_1;
        param_365 = _e432;
        param_366 = vec2<f32>(_e428, _e430);
        let _e433 = toward_2;
        param_367 = _e433;
        let _e434 = lod_2;
        param_368 = _e434;
        let _e435 = sum_1;
        param_369 = _e435;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_365), (&param_366), (&param_367), (&param_368), (&param_369));
        let _e436 = param_369;
        sum_1 = _e436;
    }
    let _e438 = sum_1.alpha;
    let _e440 = view2_1[3u];
    if ((_e438 + _e440) >= 0.49f) {
        let _e444 = viewColumns_1[2u];
        let _e446 = viewRows_1[2u];
        let _e448 = view2_1;
        param_370 = _e448;
        param_371 = vec2<f32>(_e444, _e446);
        let _e449 = toward_2;
        param_372 = _e449;
        let _e450 = lod_2;
        param_373 = _e450;
        let _e451 = sum_1;
        param_374 = _e451;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_370), (&param_371), (&param_372), (&param_373), (&param_374));
        let _e452 = param_374;
        sum_1 = _e452;
    }
    let _e454 = sum_1.alpha;
    share_1 = (1f / max(_e454, 0.001f));
    let _e458 = sum_1.color;
    let _e459 = share_1;
    (*color) = (_e458 * _e459);
    let _e462 = sum_1.normal;
    (*normal_1) = _e462;
    let _e464 = sum_1.material;
    let _e465 = share_1;
    (*material) = (_e464 * _e465);
    let _e467 = cardPoint_1;
    let _e468 = toward_2;
    let _e470 = sum_1.reach;
    let _e471 = share_1;
    (*point) = (_e467 + (_e468 * (_e470 * _e471)));
    let _e476 = sum_1.reach;
    let _e477 = share_1;
    let _e479 = range_4;
    cardLift = min(((_e476 * _e477) / _e479), 0.95f);
    let _e483 = cardEye_1[3u];
    if (_e483 > 8f) {
        let _e486 = gl_FragCoord_1[2u];
        local_41 = _e486;
    } else {
        let _e488 = cardEye_1[3u];
        let _e490 = gl_FragCoord_1[2u];
        let _e492 = cardEye_1[3u];
        let _e494 = cardLift;
        local_41 = clamp((_e488 + ((_e490 - _e492) / (1f - _e494))), 0f, 1f);
    }
    let _e499 = local_41;
    gl_FragDepth = _e499;
    let _e500 = gl_FragDepth;
    gl_FragDepth = max((_e500 - 0.00000024f), 0f);
    let _e504 = sum_1.alpha;
    return _e504;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_42: vec3<f32>;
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
    let _e341 = gl_FragCoord_1;
    let _e344 = unnamed.pixelToNdc;
    let _e348 = unnamed.pixelToNdc;
    let _e350 = ((_e341.xy * _e344.xy) + _e348.zw);
    let _e353 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e350.x, _e350.y, 1f, _e353);
    let _e358 = unnamed.drawMaterial;
    surfaceMode = _e358;
    let _e360 = unnamed.drawFactors;
    metalRoughOcclusion = _e360;
    let _e362 = unnamed.drawRegion;
    mapRegion = _e362;
    let _e363 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_375), (&param_376), (&param_377), (&param_378));
    let _e364 = param_375;
    albedo[0u] = _e364.x;
    albedo[1u] = _e364.y;
    albedo[2u] = _e364.z;
    let _e371 = param_376;
    facing_3 = _e371;
    let _e372 = param_377;
    bakedMaterial = _e372;
    let _e373 = param_378;
    local_42 = _e373;
    if (_e363 < 0.49f) {
        discard;
    }
    let _e375 = albedo;
    let _e377 = instanceTint_1;
    let _e378 = (_e375.xyz * _e377);
    albedo = vec4<f32>(_e378.x, _e378.y, _e378.z, 1f);
    let _e383 = turn0_1;
    let _e384 = _e383.xyz;
    let _e385 = turn1_1;
    let _e386 = _e385.xyz;
    let _e387 = turn2_1;
    let _e388 = _e387.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e384.x, _e384.y, _e384.z), vec3<f32>(_e386.x, _e386.y, _e386.z), vec3<f32>(_e388.x, _e388.y, _e388.z));
    let _e403 = turn0_1[3u];
    let _e405 = turn1_1[3u];
    let _e407 = turn2_1[3u];
    let _e409 = turn;
    let _e411 = unnamed.impostorCenter;
    let _e413 = local_42;
    let _e417 = swayed_1;
    world = ((vec3<f32>(_e403, _e405, _e407) + (_e409 * (_e411.xyz + _e413))) + _e417);
    let _e420 = turn[0];
    let _e422 = turn[0];
    let _e425 = turn[1];
    let _e427 = turn[1];
    let _e430 = turn[2];
    let _e432 = turn[2];
    lengths = vec3<f32>(dot(_e420, _e422), dot(_e425, _e427), dot(_e430, _e432));
    let _e435 = turn;
    let _e436 = facing_3;
    let _e437 = lengths;
    param_379 = (_e435 * (_e436 / max(_e437, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_380 = vec3<f32>(0f, 1f, 0f);
    let _e441 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_379), (&param_380));
    surfaceNormal = _e441;
    let _e442 = physicalColor_u0028_();
    pixel = _e442;
    let _e443 = debugView_u0028_();
    if (_e443 == 0i) {
        let _e445 = softEdge_u0028_();
        let _e447 = pixel[3u];
        pixel[3u] = (_e447 * _e445);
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
    var local_43: vec3<f32>;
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

    let _e364 = unnamed_1.cascadeSettings[2u];
    reach_3 = _e364;
    let _e365 = reach_3;
    let _e367 = (NO_CONTACT_SHADOWS || (_e365 <= 0f));
    phi_1676_ = _e367;
    if !(_e367) {
        let _e369 = (*n_18);
        let _e370 = (*l_7);
        phi_1676_ = (dot(_e369, _e370) <= 0f);
    }
    let _e374 = phi_1676_;
    if _e374 {
        return 1f;
    }
    let _e375 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e375));
    let _e379 = unnamed_1.cameraViewProjection;
    let _e380 = (*p_15);
    origin_2 = (_e379 * vec4<f32>(_e380.x, _e380.y, _e380.z, 1f));
    let _e387 = unnamed_1.cameraViewProjection;
    let _e388 = (*l_7);
    let _e389 = reach_3;
    let _e390 = (_e388 * _e389);
    delta_1 = (_e387 * vec4<f32>(_e390.x, _e390.y, _e390.z, 0f));
    let _e396 = origin_2;
    let _e397 = delta_1;
    end = (_e396 + _e397);
    let _e400 = origin_2[3u];
    let _e401 = (_e400 <= 0f);
    phi_1722_ = _e401;
    if !(_e401) {
        let _e404 = end[3u];
        phi_1722_ = (_e404 <= 0f);
    }
    let _e407 = phi_1722_;
    if _e407 {
        return 1f;
    }
    let _e408 = origin_2;
    let _e411 = origin_2[3u];
    screen = (_e408.xy / vec2(_e411));
    let _e414 = end;
    let _e417 = end[3u];
    let _e420 = screen;
    let _e422 = size_6;
    pixels = length((((_e414.xy / vec2(_e417)) - _e420) * (_e422 * 0.5f)));
    let _e426 = pixels;
    if (_e426 <= 1f) {
        return 1f;
    }
    let _e428 = pixels;
    weight_2 = smoothstep(1f, 4f, _e428);
    let _e430 = (*dpdx_5);
    let _e431 = (*dpdy_5);
    plane_12 = cross(_e430, _e431);
    let _e433 = plane_12;
    let _e434 = plane_12;
    area = dot(_e433, _e434);
    let _e436 = area;
    if (_e436 > 0.00000000000000000001f) {
        let _e438 = plane_12;
        let _e439 = area;
        local_43 = (_e438 * inverseSqrt(_e439));
    } else {
        let _e442 = (*n_18);
        local_43 = _e442;
    }
    let _e443 = local_43;
    plane_12 = _e443;
    let _e444 = plane_12;
    let _e445 = (*l_7);
    if (dot(_e444, _e445) < 0f) {
        let _e448 = plane_12;
        plane_12 = -(_e448);
    }
    let _e450 = reach_3;
    let _e452 = (*dpdx_5);
    let _e454 = (*dpdy_5);
    clearance = max((0.01f * _e450), (0.1f * min(length(_e452), length(_e454))));
    let _e459 = origin_2;
    let _e461 = unnamed_1.cameraViewProjection;
    let _e462 = plane_12;
    let _e463 = reach_3;
    let _e465 = (_e462 * (0.02f * _e463));
    start_2 = (_e459 + (_e461 * vec4<f32>(_e465.x, _e465.y, _e465.z, 0f)));
    k_3 = 1i;
    loop {
        let _e472 = k_3;
        if (_e472 <= 8i) {
            let _e474 = k_3;
            t_4 = (f32(_e474) / 8f);
            let _e477 = start_2;
            let _e478 = delta_1;
            let _e479 = t_4;
            clip_4 = (_e477 + (_e478 * _e479));
            let _e483 = clip_4[3u];
            if (_e483 <= 0f) {
                break;
            }
            let _e485 = clip_4;
            let _e488 = clip_4[3u];
            ndc_6 = (_e485.xyz / vec3(_e488));
            let _e491 = ndc_6;
            let _e495 = any((abs(_e491.xy) > vec2<f32>(1f, 1f)));
            phi_1854_ = _e495;
            if !(_e495) {
                let _e498 = ndc_6[2u];
                phi_1854_ = (_e498 < 0f);
            }
            let _e501 = phi_1854_;
            phi_1861_ = _e501;
            if !(_e501) {
                let _e504 = ndc_6[2u];
                phi_1861_ = (_e504 > 1f);
            }
            let _e507 = phi_1861_;
            if _e507 {
                break;
            }
            let _e508 = ndc_6;
            let _e513 = size_6;
            let _e515 = size_6;
            let _e522 = size_6;
            uv_9 = ((floor(clamp((((_e508.xy * 0.5f) + vec2(0.5f)) * _e513), vec2<f32>(0f, 0f), (_e515 - vec2(1f)))) + vec2(0.5f)) / _e522);
            let _e524 = uv_9;
            center_2 = ((_e524 * 2f) - vec2(1f));
            let _e529 = uv_9[1u];
            uv_9[1u] = (1f - _e529);
            let _e532 = uv_9;
            let _e533 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e532, 0f);
            d_23 = _e533.x;
            let _e535 = d_23;
            let _e537 = ndc_6[2u];
            if (_e535 >= _e537) {
                continue;
            }
            let _e539 = uv_9;
            let _e540 = size_6;
            let _e542 = gl_FragCoord_1;
            offset_14 = ((_e539 * _e540) - _e542.xy);
            let _e546 = gl_FragCoord_1[2u];
            let _e547 = (*depthSlope_2);
            let _e548 = offset_14;
            expected = (_e546 + dot(_e547, _e548));
            let _e551 = d_23;
            let _e552 = expected;
            let _e556 = offset_14[0u];
            let _e560 = offset_14[1u];
            if (abs((_e551 - _e552)) <= (0.0000004f * ((1f + abs(_e556)) + abs(_e560)))) {
                continue;
            }
            let _e566 = unnamed_1.cameraInverse;
            let _e567 = center_2;
            let _e568 = d_23;
            hit_2 = (_e566 * vec4<f32>(_e567.x, _e567.y, _e568, 1f));
            let _e574 = hit_2[3u];
            let _e575 = hit_2;
            let _e578 = (_e575.xyz / vec3(_e574));
            hit_2[0u] = _e578.x;
            hit_2[1u] = _e578.y;
            hit_2[2u] = _e578.z;
            let _e585 = hit_2;
            let _e587 = (*p_15);
            let _e589 = plane_12;
            let _e591 = clearance;
            if (dot((_e585.xyz - _e587), _e589) <= _e591) {
                continue;
            }
            let _e593 = (*p_15);
            let _e594 = plane_12;
            let _e596 = (*l_7);
            let _e597 = t_4;
            let _e600 = reach_3;
            q_15 = (_e593 + (((_e594 * 0.02f) + (_e596 * _e597)) * _e600));
            let _e604 = unnamed.camera;
            let _e606 = q_15;
            let _e609 = unnamed.camera;
            let _e611 = hit_2;
            gap_4 = (distance(_e604.xyz, _e606) - distance(_e609.xyz, _e611.xyz));
            let _e615 = gap_4;
            let _e616 = reach_3;
            let _e619 = gap_4;
            let _e620 = reach_3;
            if ((_e615 > (0.01f * _e616)) && (_e619 < _e620)) {
                let _e623 = k_3;
                let _e627 = weight_2;
                return mix(1f, (f32((_e623 - 1i)) / 8f), _e627);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e629 = k_3;
            k_3 = (_e629 + 1i);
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
