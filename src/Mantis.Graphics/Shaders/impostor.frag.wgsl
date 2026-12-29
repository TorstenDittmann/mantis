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
@id(15) override NO_SPECULAR_ANTIALIASING: bool = false;

var<private> lightDepth: f32;
var<private> shadowOffset: vec3<f32>;
var<private> smokeBall: vec4<f32>;
var<private> keptSpecular: f32;
var<private> keptSnow: f32;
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
var<private> cardPlace_1: vec4<f32>;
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
var<private> snowShare: f32;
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

    let _e372 = screenPosition[3u];
    reach = _e372;
    let _e373 = reach;
    if (_e373 <= 0f) {
        return 1f;
    }
    let _e375 = screenPosition;
    let _e378 = screenPosition[2u];
    ndc = (_e375.xy / vec2(_e378));
    let _e381 = ndc;
    uv = ((_e381 * 0.5f) + vec2(0.5f));
    let _e386 = uv[1u];
    uv[1u] = (1f - _e386);
    let _e389 = uv;
    let _e390 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e389, 0f);
    d = _e390.x;
    let _e392 = d;
    if (_e392 <= 0f) {
        return 1f;
    }
    let _e395 = unnamed_1.cameraInverse;
    let _e396 = ndc;
    let _e397 = d;
    hit = (_e395 * vec4<f32>(_e396.x, _e396.y, _e397, 1f));
    let _e403 = hit[3u];
    let _e404 = hit;
    let _e407 = (_e404.xyz / vec3(_e403));
    hit[0u] = _e407.x;
    hit[1u] = _e407.y;
    hit[2u] = _e407.z;
    let _e414 = hit;
    let _e416 = world;
    behind = (_e414.xyz - _e416);
    let _e418 = behind;
    let _e419 = world;
    let _e421 = unnamed.camera;
    if (dot(_e418, (_e419 - _e421.xyz)) > 0f) {
        let _e426 = behind;
        local = length(_e426);
    } else {
        local = 0f;
    }
    let _e428 = local;
    gap = _e428;
    let _e429 = reach;
    let _e430 = gap;
    return smoothstep(0f, _e429, _e430);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e364 = surfaceMode[3u];
    return i32(_e364);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e364 = (*c);
    (*c) = clamp(_e364, vec3(0f), vec3(1f));
    let _e368 = (*c);
    let _e373 = (*c);
    let _e375 = (*c);
    return select(((pow(_e368, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e373 * 12.92f), (_e375 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e364 = (*c_1);
    let _e370 = (*c_1);
    let _e373 = (*c_1);
    return select(pow(((_e364 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e370 / vec3(12.92f)), (_e373 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e366 = unnamed_1.hazeColors[1i];
    let _e368 = (*light);
    let _e371 = (*light);
    return (_e366.xyz * ((0.42f * pow(_e368, 38f)) + (0.29f * pow(_e371, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e367 = unnamed.sun;
    let _e370 = unnamed.sun;
    if (dot(_e367.xyz, _e370.xyz) > 0.00000000000000000001f) {
        let _e374 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e374, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e378 = local_1;
    away = _e378;
    let _e380 = unnamed.fog;
    let _e384 = unnamed_1.hazeColors[0i];
    let _e386 = away;
    return mix(_e380.xyz, _e384.xyz, vec3(_e386));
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

    let _e374 = unnamed.fog[3u];
    if (_e374 <= 0f) {
        let _e376 = (*c_2);
        return _e376;
    }
    let _e377 = world;
    let _e379 = unnamed.camera;
    path = (_e377 - _e379.xyz);
    let _e382 = path;
    dist = length(_e382);
    let _e384 = path;
    let _e385 = dist;
    let _e390 = unnamed.sun;
    light_2 = max(0f, dot((_e384 / vec3(max(_e385, 0.001f))), _e390.xyz));
    let _e396 = unnamed.fog[3u];
    let _e398 = dist;
    let _e403 = world[1u];
    air = (1f - exp(((-(_e396) * max(0f, (_e398 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e403 * 0.05f)), 0f, 1f))))));
    let _e412 = light_2;
    param = _e412;
    let _e413 = hazeColor_u0028_f1_u003b((&param));
    let _e414 = light_2;
    param_1 = _e414;
    let _e415 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e413 + _e415);
    let _e417 = (*c_2);
    let _e418 = airColor;
    param_2 = _e418;
    let _e419 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e420 = air;
    return mix(_e417, _e419, vec3(_e420));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e367 = unnamed_1.bakedLight[0i];
    let _e370 = (*x);
    let _e371 = (*y);
    let _e374 = textureLoad(environmentMapTexture, (vec2<i32>(_e367.xy) + vec2<i32>(_e370, _e371)), 0i);
    return _e374;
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
    var phi_5113_: bool;
    var phi_5120_: bool;

    let _e386 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e386.xyz);
    phi_5113_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e393 = unnamed_1.bakedLight[0i][2u];
        phi_5113_ = (_e393 < 0.5f);
    }
    let _e396 = phi_5113_;
    phi_5120_ = _e396;
    if !(_e396) {
        let _e399 = count[0u];
        phi_5120_ = (_e399 < 1i);
    }
    let _e402 = phi_5120_;
    if _e402 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e403 = world;
    let _e406 = unnamed_1.bakedLight[1i];
    let _e411 = unnamed_1.bakedLight[2i];
    cell = ((_e403 - _e406.xyz) / _e411.xyz);
    let _e414 = count;
    last = vec3<f32>((_e414 - vec3(1i)));
    let _e418 = cell;
    let _e420 = cell;
    let _e421 = last;
    beyond = max(-(_e418), (_e420 - _e421));
    let _e425 = beyond[0u];
    let _e427 = beyond[1u];
    let _e429 = beyond[2u];
    if (max(_e425, max(_e427, _e429)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e433 = cell;
    let _e437 = last;
    at = vec3<i32>(clamp(floor((_e433 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e437));
    let _e443 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e443) / 8i);
    let _e447 = at[2u];
    let _e449 = count[1u];
    let _e452 = at[1u];
    let _e455 = count[0u];
    let _e458 = at[0u];
    index = ((((_e447 * _e449) + _e452) * _e455) + _e458);
    let _e460 = index;
    let _e461 = columns;
    x_1 = ((_e460 - (i32(floor((f32(_e460) / f32(_e461)))) * _e461)) * 8i);
    let _e473 = unnamed_1.bakedLight[1i][3u];
    let _e475 = index;
    let _e476 = columns;
    y_1 = (i32(_e473) + ((_e475 / _e476) * 9i));
    let _e480 = x_1;
    param_3 = (_e480 + 3i);
    let _e482 = y_1;
    param_4 = _e482;
    let _e483 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e483.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e486 = (*n);
    across = vec4<f32>(1f, _e486.x, _e486.y, _e486.z);
    let _e491 = x_1;
    param_5 = _e491;
    let _e492 = y_1;
    param_6 = _e492;
    let _e493 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e494 = across;
    let _e496 = x_1;
    param_7 = (_e496 + 1i);
    let _e498 = y_1;
    param_8 = _e498;
    let _e499 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e500 = across;
    let _e502 = x_1;
    param_9 = (_e502 + 2i);
    let _e504 = y_1;
    param_10 = _e504;
    let _e505 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e506 = across;
    light_3 = vec3<f32>(dot(_e493, _e494), dot(_e499, _e500), dot(_e505, _e506));
    let _e509 = light_3;
    let _e513 = unnamed_1.skyLight[1i];
    let _e518 = unnamed.sun[3u];
    param_11 = ((max(_e509, vec3<f32>(0f, 0f, 0f)) * _e513.xyz) * _e518);
    let _e520 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e520;
}

fn debugDraw_u0028_() -> i32 {
    let _e364 = surfaceMode[2u];
    return i32(_e364);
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
    let _e378 = (*view);
    if (_e378 == 1i) {
        let _e380 = (*base);
        param_12 = _e380;
        let _e381 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e381;
    } else {
        let _e382 = (*view);
        if (_e382 == 2i) {
            let _e384 = (*n_1);
            c_3 = clamp(((_e384 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e391 = (*view);
            if (_e391 == 3i) {
                let _e393 = (*roughness);
                c_3 = vec3(_e393);
            } else {
                let _e395 = (*view);
                if (_e395 == 4i) {
                    let _e397 = world;
                    let _e399 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e397, _e399.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e408 = (*view);
                    if (_e408 == 5i) {
                        let _e410 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e410 + 1i)) * 10368889u) & 16777215u);
                        let _e415 = id;
                        let _e419 = id;
                        let _e424 = id;
                        c_3 = (vec3<f32>(f32((_e415 >> u32(16i))), f32(((_e419 >> u32(8i)) & 255u)), f32((_e424 & 255u))) / vec3(255f));
                    } else {
                        let _e430 = (*view);
                        if (_e430 == 6i) {
                            let _e432 = (*direct);
                            param_13 = _e432;
                            let _e433 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e433;
                        } else {
                            let _e434 = (*view);
                            if (_e434 == 7i) {
                                let _e436 = (*indirect);
                                param_14 = _e436;
                                let _e437 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e437;
                            } else {
                                let _e438 = (*view);
                                if (_e438 == 8i) {
                                    let _e440 = (*reflection);
                                    param_15 = _e440;
                                    let _e441 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e441;
                                } else {
                                    let _e442 = (*view);
                                    if (_e442 == 9i) {
                                        let _e444 = (*shadow);
                                        c_3 = vec3(_e444);
                                    } else {
                                        let _e446 = (*view);
                                        if (_e446 == 12i) {
                                            let _e448 = (*n_1);
                                            param_16 = _e448;
                                            let _e449 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e449;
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
    let _e450 = c_3;
    return vec4<f32>(_e450.x, _e450.y, _e450.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e369 = unnamed_1.rainMap[2i][1u];
    side = i32(_e369);
    let _e371 = side;
    let _e373 = (*at_1);
    (*at_1) = (_e373 & vec2((_e371 - 1i)));
    let _e376 = (*layer);
    let _e377 = side;
    let _e383 = (*at_1)[0u];
    let _e388 = (*at_1)[1u];
    let _e390 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e376 * (_e377 >> u32(2i)))) + (_e383 >> u32(2i))), _e388), 0i);
    let _e392 = (*at_1)[0u];
    let _e393 = (_e392 & 3i);
    return select(select(select(_e390[0i], _e390[1i], (1i == _e393)), _e390[2i], (2i == _e393)), _e390[3i], (3i == _e393));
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
    var phi_3313_: bool;

    let _e384 = (*layer_1);
    if (_e384 == 0i) {
        let _e389 = unnamed_1.rainMap[2i][2u];
        local_2 = _e389;
    } else {
        let _e393 = unnamed_1.rainMap[2i][3u];
        local_2 = _e393;
    }
    let _e394 = local_2;
    if (_e394 < 0.5f) {
        return 0f;
    }
    let _e396 = (*layer_1);
    let _e399 = unnamed_1.rainMap[_e396];
    window = _e399;
    let _e400 = (*p);
    let _e402 = window;
    let _e405 = (*p)[1u];
    let _e411 = unnamed_1.rainMap[2i][0u];
    let _e414 = (*n_2);
    at_2 = ((((_e400.xz + (_e402.zw * _e405)) / vec2(_e411)) + (_e414.xz * 1.5f)) - vec2(0.5f));
    let _e421 = (*p)[1u];
    let _e425 = unnamed_1.rainMap[2i][0u];
    let _e428 = (*n_2)[1u];
    height = (_e421 + ((1.5f * _e425) * _e428));
    let _e431 = at_2;
    first = floor(_e431);
    let _e433 = first;
    let _e434 = window;
    inside = (_e433 - _e434.xy);
    let _e437 = inside;
    let _e439 = any((_e437 < vec2<f32>(0f, 0f)));
    phi_3313_ = _e439;
    if !(_e439) {
        let _e441 = inside;
        let _e445 = unnamed_1.rainMap[2i][1u];
        phi_3313_ = any((_e441 >= vec2((_e445 - 1f))));
    }
    let _e451 = phi_3313_;
    if _e451 {
        return 0f;
    }
    let _e452 = first;
    texel = vec2<i32>(_e452);
    let _e454 = at_2;
    let _e455 = first;
    f = (_e454 - _e455);
    let _e457 = texel;
    param_17 = _e457;
    let _e458 = (*layer_1);
    param_18 = _e458;
    let _e459 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e460 = texel;
    param_19 = (_e460 + vec2<i32>(1i, 0i));
    let _e462 = (*layer_1);
    param_20 = _e462;
    let _e463 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e464 = texel;
    param_21 = (_e464 + vec2<i32>(0i, 1i));
    let _e466 = (*layer_1);
    param_22 = _e466;
    let _e467 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e468 = texel;
    param_23 = (_e468 + vec2<i32>(1i, 1i));
    let _e470 = (*layer_1);
    param_24 = _e470;
    let _e471 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e459, _e463, _e467, _e471);
    let _e473 = above;
    let _e474 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e473 > vec4(_e474)));
    let _e479 = covered[0u];
    let _e481 = covered[1u];
    let _e483 = f[0u];
    let _e486 = covered[2u];
    let _e488 = covered[3u];
    let _e490 = f[0u];
    let _e493 = f[1u];
    return mix(mix(_e479, _e481, _e483), mix(_e486, _e488, _e490), _e493);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e367 = (*v);
    let _e368 = (*v);
    length2_ = dot(_e367, _e368);
    let _e370 = length2_;
    if (_e370 > 0.00000000000000000001f) {
        let _e372 = (*v);
        let _e373 = length2_;
        local_3 = (_e372 * inverseSqrt(_e373));
    } else {
        let _e376 = (*fallback);
        local_3 = _e376;
    }
    let _e377 = local_3;
    return _e377;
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

    let _e377 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e377);
    let _e381 = unnamed_1.weatherData[2i];
    let _e386 = unnamed_1.weatherData[3i][3u];
    slant = (_e381.xy / vec2(max(_e386, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e390 = i;
        if (_e390 < 8i) {
            let _e392 = i;
            let _e393 = count_1;
            if (_e392 >= _e393) {
                break;
            }
            let _e395 = i;
            let _e400 = unnamed_1.weatherData[(4i + (2i * _e395))];
            lo = _e400.xyz;
            let _e402 = i;
            let _e407 = unnamed_1.weatherData[(5i + (2i * _e402))];
            hi = _e407.xyz;
            let _e410 = lo[1u];
            let _e412 = (*p_1)[1u];
            h = (_e410 - _e412);
            let _e414 = h;
            if (_e414 < 0f) {
                continue;
            }
            let _e416 = (*p_1);
            let _e418 = slant;
            let _e419 = h;
            q = (_e416.xz - (_e418 * _e419));
            let _e423 = q[0u];
            let _e425 = lo[0u];
            let _e428 = hi[0u];
            let _e430 = q[0u];
            let _e434 = q[1u];
            let _e436 = lo[2u];
            let _e439 = hi[2u];
            let _e441 = q[1u];
            inside_1 = min(min((_e423 - _e425), (_e428 - _e430)), min((_e434 - _e436), (_e439 - _e441)));
            let _e445 = h;
            edge = (0.08f + (0.03f * _e445));
            let _e448 = cover;
            let _e449 = edge;
            let _e451 = edge;
            let _e452 = inside_1;
            cover = max(_e448, smoothstep(-(_e449), _e451, _e452));
            continue;
        } else {
            break;
        }
        continuing {
            let _e455 = i;
            i = (_e455 + 1i);
        }
    }
    let _e457 = cover;
    return _e457;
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

    let _e379 = unnamed_1.weatherData[1i][2u];
    flash = _e379;
    let _e380 = flash;
    if (NO_WEATHER || (_e380 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e383 = world;
    param_25 = _e383;
    let _e384 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e385 = surfaceNormal;
    param_26 = _e385;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e386 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e387 = world;
    param_28 = _e387;
    param_29 = _e386;
    param_30 = 0i;
    let _e388 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e384, _e388);
    let _e390 = cover_1;
    open = (1f - (0.75f * _e390));
    let _e393 = flash;
    let _e394 = open;
    let _e398 = unnamed_1.weatherData[3i];
    let _e401 = (*base_1);
    let _e403 = (*metallic);
    let _e406 = (*ao);
    let _e409 = (*n_3)[1u];
    return (((((_e398.xyz * (_e393 * _e394)) * _e401) * (1f - _e403)) * _e406) * (0.35f + (0.65f * max(_e409, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e365 = (*uv_1);
    let _e366 = (*pitch);
    let _e371 = (*pitch);
    return ((vec2(1f) + (_e365 * (_e366 - 2f))) / vec2(_e371));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4171_: bool;

    let _e365 = (*ray);
    a = abs(_e365);
    let _e368 = a[0u];
    let _e370 = a[1u];
    let _e371 = (_e368 >= _e370);
    phi_4171_ = _e371;
    if _e371 {
        let _e373 = a[0u];
        let _e375 = a[2u];
        phi_4171_ = (_e373 >= _e375);
    }
    let _e378 = phi_4171_;
    if _e378 {
        let _e380 = (*ray)[0u];
        return select(1i, 0i, (_e380 >= 0f));
    }
    let _e384 = a[1u];
    let _e386 = a[2u];
    if (_e384 >= _e386) {
        let _e389 = (*ray)[1u];
        return select(3i, 2i, (_e389 >= 0f));
    }
    let _e393 = (*ray)[2u];
    return select(5i, 4i, (_e393 >= 0f));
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

    let _e373 = (*d_1);
    param_31 = _e373;
    let _e374 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e374;
    let _e375 = face;
    if (_e375 < 2i) {
        let _e377 = face;
        if (_e377 == 0i) {
            let _e380 = (*d_1)[2u];
            local_4 = -(_e380);
        } else {
            let _e383 = (*d_1)[2u];
            local_4 = _e383;
        }
        let _e384 = local_4;
        let _e386 = (*d_1)[1u];
        let _e390 = (*d_1)[0u];
        st = (vec2<f32>(_e384, -(_e386)) / vec2(abs(_e390)));
    } else {
        let _e394 = face;
        if (_e394 < 4i) {
            let _e397 = (*d_1)[0u];
            let _e398 = face;
            if (_e398 == 2i) {
                let _e401 = (*d_1)[2u];
                local_5 = _e401;
            } else {
                let _e403 = (*d_1)[2u];
                local_5 = -(_e403);
            }
            let _e405 = local_5;
            let _e408 = (*d_1)[1u];
            st = (vec2<f32>(_e397, _e405) / vec2(abs(_e408)));
        } else {
            let _e412 = face;
            if (_e412 == 4i) {
                let _e415 = (*d_1)[0u];
                local_6 = _e415;
            } else {
                let _e417 = (*d_1)[0u];
                local_6 = -(_e417);
            }
            let _e419 = local_6;
            let _e421 = (*d_1)[1u];
            let _e425 = (*d_1)[2u];
            st = (vec2<f32>(_e419, -(_e421)) / vec2(abs(_e425)));
        }
    }
    let _e429 = face;
    let _e432 = st;
    param_32 = ((_e432 * 0.5f) + vec2(0.5f));
    let _e436 = (*pitch_1);
    param_33 = _e436;
    let _e437 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e429), 0f) + _e437);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e373 = (*area)[2u];
    side_1 = _e373;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e374 = i_1;
        let _e375 = (*level);
        if (_e374 < _e375) {
            let _e377 = side_1;
            let _e379 = firstRow;
            firstRow = (_e379 + (_e377 + 2f));
            let _e381 = side_1;
            side_1 = max((0.5f * _e381), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e384 = i_1;
            i_1 = (_e384 + 1i);
        }
    }
    let _e386 = side_1;
    let _e388 = (*d_2);
    param_34 = _e388;
    param_35 = (_e386 + 2f);
    let _e389 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e390 = side_1;
    at_3 = (_e389 * (_e390 + 2f));
    let _e393 = (*area);
    let _e396 = at_3[0u];
    let _e398 = at_3[1u];
    let _e399 = firstRow;
    let _e403 = textureDimensions(environmentMapTexture, 0i);
    let _e407 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e393.xy + vec2<f32>(_e396, (_e398 + _e399))) / vec2<f32>(vec2<i32>(_e403))), 0f);
    return _e407;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e370 = (*area_1)[2u];
    let _e371 = (*level_1);
    side_2 = (_e370 * exp2(-(f32(_e371))));
    let _e377 = (*area_1)[2u];
    let _e378 = side_2;
    let _e380 = (*level_1);
    firstRow_1 = (2f * ((_e377 - _e378) + f32(_e380)));
    let _e384 = (*spot);
    let _e391 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e384) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e391) + vec2(1f));
    let _e395 = (*area_1);
    let _e398 = at_4[0u];
    let _e400 = at_4[1u];
    let _e401 = firstRow_1;
    let _e405 = textureDimensions(environmentMapTexture, 0i);
    let _e409 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e395.xy + vec2<f32>(_e398, (_e400 + _e401))) / vec2<f32>(vec2<i32>(_e405))), 0f);
    return _e409;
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
    var phi_7719_: bool;
    var phi_8268_: bool;
    var phi_8372_: bool;
    var phi_8403_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e462 = liveSum;
        return _e462;
    }
    let _e466 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e466);
    i_2 = 0i;
    loop {
        let _e468 = i_2;
        if (_e468 < 4i) {
            let _e470 = i_2;
            let _e471 = count_2;
            let _e472 = (_e470 >= _e471);
            phi_7719_ = _e472;
            if !(_e472) {
                let _e475 = liveSum[3u];
                phi_7719_ = (_e475 >= 1f);
            }
            let _e478 = phi_7719_;
            if _e478 {
                break;
            }
            let _e479 = i_2;
            let _e484 = unnamed_1.liveProbes[(1i + (3i * _e479))];
            shape = _e484;
            let _e485 = i_2;
            let _e490 = unnamed_1.liveProbes[(2i + (3i * _e485))];
            size = _e490;
            let _e491 = i_2;
            let _e496 = unnamed_1.liveProbes[(3i + (3i * _e491))];
            area_2 = _e496;
            let _e497 = size;
            let _e499 = world;
            let _e500 = shape;
            inside_2 = (_e497.xyz - abs((_e499 - _e500.xyz)));
            let _e506 = inside_2[0u];
            let _e508 = inside_2[2u];
            margin = min(_e506, _e508);
            let _e511 = area_2[3u];
            if (_e511 < 0.5f) {
                let _e513 = margin;
                let _e515 = inside_2[1u];
                margin = min(_e513, _e515);
            }
            let _e517 = margin;
            let _e519 = inside_2[1u];
            if (min(_e517, _e519) <= 0f) {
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
            let _e536 = area_2[3u];
            if (_e536 > 0.5f) {
                let _e539 = (*n_4)[1u];
                let _e541 = w;
                w = (_e541 * smoothstep(0.9f, 0.97f, _e539));
                let _e543 = w;
                if (_e543 <= 0f) {
                    continue;
                }
                let _e547 = unnamed_1.liveProbes[15i];
                let _e548 = world;
                eyeDepth = dot(_e547, vec4<f32>(_e548.x, _e548.y, _e548.z, 1f));
                let _e555 = unnamed.camera;
                let _e557 = world;
                eyeDistance = distance(_e555.xyz, _e557);
                rayRun = 0f;
                let _e561 = unnamed_1.liveProbes[13i];
                let _e562 = world;
                let _e570 = unnamed_1.liveProbes[14i];
                let _e571 = world;
                let _e578 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e561, vec4<f32>(_e562.x, _e562.y, _e562.z, 1f)), dot(_e570, vec4<f32>(_e571.x, _e571.y, _e571.z, 1f))) / vec2(_e578));
                k = 0i;
                loop {
                    let _e581 = k;
                    if (_e581 < 2i) {
                        let _e583 = eyeDistance;
                        let _e584 = area_2;
                        param_36 = _e584;
                        let _e585 = spot_1;
                        param_37 = _e585;
                        param_38 = 0i;
                        let _e586 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
                        let _e588 = eyeDepth;
                        rayRun = clamp((_e583 * ((1f / max((_e586.w * _e588), 0.0001f)) - 1f)), 0f, 500f);
                        let _e595 = world;
                        let _e596 = rayRun;
                        let _e597 = (*r);
                        let _e599 = (_e595 + (_e597 * _e596));
                        seenAt = vec4<f32>(_e599.x, _e599.y, _e599.z, 1f);
                        let _e605 = world[1u];
                        let _e608 = seenAt[1u];
                        seenAt[1u] = ((2f * _e605) - _e608);
                        let _e613 = unnamed_1.liveProbes[13i];
                        let _e614 = seenAt;
                        let _e618 = unnamed_1.liveProbes[14i];
                        let _e619 = seenAt;
                        let _e624 = unnamed_1.liveProbes[15i];
                        let _e625 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e613, _e614), dot(_e618, _e619)) / vec2(max(dot(_e624, _e625), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e630 = k;
                        k = (_e630 + 1i);
                    }
                }
                let _e633 = area_2[2u];
                let _e635 = (*roughness_1);
                let _e636 = (*roughness_1);
                let _e641 = rayRun;
                let _e643 = eyeDistance;
                let _e644 = rayRun;
                let _e649 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e633) * max(((_e635 * _e636) - 0.002025f), 0f)) * _e641) / (_e643 + _e644)) * length(_e649.xyz)) / 1.8f);
                let _e654 = spread;
                if (_e654 < 1f) {
                    let _e656 = spread;
                    let _e657 = spread;
                    local_8 = (_e656 * _e657);
                } else {
                    let _e659 = spread;
                    let _e663 = area_2[2u];
                    local_8 = min((1f + log2(_e659)), (log2(_e663) - 3f));
                }
                let _e667 = local_8;
                level_2 = _e667;
                let _e668 = level_2;
                if (_e668 > 1f) {
                    let _e670 = level_2;
                    let _e672 = level_2;
                    level_2 = (floor(_e670) + ((exp2((2f * fract(_e672))) - 1f) / 3f));
                }
                let _e679 = level_2;
                let _e682 = area_2;
                param_39 = _e682;
                let _e683 = spot_1;
                param_40 = _e683;
                param_41 = i32(floor(_e679));
                let _e684 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                let _e686 = level_2;
                let _e689 = area_2;
                param_42 = _e689;
                let _e690 = spot_1;
                param_43 = _e690;
                param_44 = i32(ceil(_e686));
                let _e691 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                let _e693 = level_2;
                light_4 = mix(_e684.xyz, _e691.xyz, vec3(fract(_e693)));
                let _e697 = light_4;
                let _e699 = size[3u];
                let _e700 = (_e697 * _e699);
                let _e705 = w;
                let _e707 = liveSum;
                liveSum = (_e707 + (vec4<f32>(_e700.x, _e700.y, _e700.z, 1f) * _e705));
                let _e709 = w;
                let _e710 = mirrorShare;
                mirrorShare = (_e710 + _e709);
                continue;
            }
            let _e712 = world;
            let _e713 = shape;
            from_ = (_e712 - _e713.xyz);
            let _e716 = from_;
            let _e717 = (*n_4);
            let _e718 = from_;
            start = (_e716 + (_e717 * (0.02f + (0.01f * length(_e718)))));
            let _e724 = start;
            away_1 = length(_e724);
            let _e726 = start;
            let _e727 = away_1;
            side_3 = (_e726 / vec3(_e727));
            let _e730 = (*r);
            let _e731 = (*r);
            let _e732 = side_3;
            let _e734 = side_3;
            across_1 = (_e730 - (_e734 * dot(_e731, _e732)));
            let _e737 = across_1;
            rayBend = length(_e737);
            let _e739 = rayBend;
            let _e740 = (*r);
            let _e741 = side_3;
            rayArc = atan2(_e739, dot(_e740, _e741));
            let _e744 = rayBend;
            let _e746 = across_1;
            across_1 = (_e746 / vec3(max(_e744, 0.0001f)));
            let _e749 = away_1;
            let _e750 = area_2;
            param_45 = _e750;
            let _e751 = side_3;
            param_46 = _e751;
            param_47 = 0i;
            let _e752 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
            open_1 = ((_e749 * _e752.w) < 1.04f);
            let _e756 = open_1;
            rayHidden = !(_e756);
            last_1 = 0f;
            hit_1 = -1f;
            let _e759 = area_2[2u];
            texel_1 = (3f / _e759);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e761 = (*r);
            at_5 = _e761;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e762 = k_1;
                if (_e762 < 56i) {
                    let _e764 = last_1;
                    let _e765 = rayArc;
                    if (_e764 >= _e765) {
                        break;
                    }
                    let _e767 = last_1;
                    let _e768 = stride;
                    let _e769 = rayArc;
                    let _e770 = last_1;
                    let _e772 = k_1;
                    let _e778 = rayArc;
                    angle = min((_e767 + max(_e768, ((_e769 - _e770) / f32((56i - _e772))))), _e778);
                    let _e780 = angle;
                    let _e782 = side_3;
                    let _e784 = angle;
                    let _e786 = across_1;
                    d_3 = ((_e782 * cos(_e780)) + (_e786 * sin(_e784)));
                    let _e789 = away_1;
                    let _e790 = rayBend;
                    let _e792 = rayArc;
                    let _e793 = angle;
                    rayFar = ((_e789 * _e790) / max(sin((_e792 - _e793)), 0.00001f));
                    let _e798 = rayFar;
                    let _e799 = area_2;
                    param_48 = _e799;
                    let _e800 = d_3;
                    param_49 = _e800;
                    param_50 = 0i;
                    let _e801 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                    reach_1 = (_e798 * _e801.w);
                    let _e804 = reach_1;
                    if (_e804 > 1.02f) {
                        local_9 = 0.036f;
                    } else {
                        let _e806 = reach_1;
                        local_9 = clamp((0.36f * (1f - _e806)), 0.0125f, 0.0714f);
                    }
                    let _e810 = local_9;
                    stride = _e810;
                    let _e811 = reach_1;
                    if (_e811 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e813 = d_3;
                        at_5 = _e813;
                    } else {
                        let _e814 = open_1;
                        if _e814 {
                            let _e815 = last_1;
                            lo_1 = _e815;
                            let _e816 = angle;
                            hi_1 = _e816;
                            b = 0i;
                            loop {
                                let _e817 = b;
                                if (_e817 < 5i) {
                                    let _e819 = lo_1;
                                    let _e820 = hi_1;
                                    mid = (0.5f * (_e819 + _e820));
                                    let _e823 = mid;
                                    let _e825 = side_3;
                                    let _e827 = mid;
                                    let _e829 = across_1;
                                    d_3 = ((_e825 * cos(_e823)) + (_e829 * sin(_e827)));
                                    let _e832 = away_1;
                                    let _e833 = rayBend;
                                    let _e835 = area_2;
                                    param_51 = _e835;
                                    let _e836 = d_3;
                                    param_52 = _e836;
                                    param_53 = 0i;
                                    let _e837 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                                    let _e840 = rayArc;
                                    let _e841 = mid;
                                    if (((_e832 * _e833) * _e837.w) > sin((_e840 - _e841))) {
                                        let _e845 = mid;
                                        hi_1 = _e845;
                                    } else {
                                        let _e846 = mid;
                                        lo_1 = _e846;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e847 = b;
                                    b = (_e847 + 1i);
                                }
                            }
                            let _e849 = hi_1;
                            let _e850 = texel_1;
                            let _e853 = side_3;
                            let _e855 = hi_1;
                            let _e856 = texel_1;
                            let _e859 = across_1;
                            let _e862 = area_2;
                            param_54 = _e862;
                            param_55 = ((_e853 * cos((_e849 + _e850))) + (_e859 * sin((_e855 + _e856))));
                            param_56 = 0i;
                            let _e863 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
                            beyond_1 = _e863.w;
                            let _e865 = away_1;
                            let _e866 = hi_1;
                            let _e869 = rayArc;
                            let _e870 = hi_1;
                            rayRun_1 = ((_e865 * sin(_e866)) / max(sin((_e869 - _e870)), 0.00001f));
                            let _e875 = hi_1;
                            let _e876 = texel_1;
                            let _e879 = side_3;
                            let _e881 = hi_1;
                            let _e882 = texel_1;
                            let _e885 = across_1;
                            at_5 = ((_e879 * cos((_e875 - _e876))) + (_e885 * sin((_e881 - _e882))));
                            let _e888 = area_2;
                            param_57 = _e888;
                            let _e889 = at_5;
                            param_58 = _e889;
                            param_59 = 0i;
                            let _e890 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
                            before = _e890.w;
                            let _e892 = before;
                            let _e893 = beyond_1;
                            jump = (_e892 <= (0.85f * _e893));
                            let _e896 = jump;
                            let _e897 = !(_e896);
                            phi_8268_ = _e897;
                            if _e897 {
                                let _e898 = before;
                                let _e899 = beyond_1;
                                phi_8268_ = (_e898 < (0.97f * _e899));
                            }
                            let _e903 = phi_8268_;
                            if _e903 {
                                let _e904 = hi_1;
                                let _e905 = texel_1;
                                let _e909 = side_3;
                                let _e911 = hi_1;
                                let _e912 = texel_1;
                                let _e916 = across_1;
                                let _e919 = area_2;
                                param_60 = _e919;
                                param_61 = ((_e909 * cos((_e904 + (2f * _e905)))) + (_e916 * sin((_e911 + (2f * _e912)))));
                                param_62 = 0i;
                                let _e920 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
                                further = _e920.w;
                                let _e922 = hi_1;
                                let _e923 = texel_1;
                                let _e927 = side_3;
                                let _e929 = hi_1;
                                let _e930 = texel_1;
                                let _e934 = across_1;
                                let _e937 = area_2;
                                param_63 = _e937;
                                param_64 = ((_e927 * cos((_e922 - (2f * _e923)))) + (_e934 * sin((_e929 - (2f * _e930)))));
                                param_65 = 0i;
                                let _e938 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_63), (&param_64), (&param_65));
                                earlier = _e938.w;
                                let _e940 = beyond_1;
                                let _e941 = before;
                                let _e943 = further;
                                let _e944 = beyond_1;
                                let _e947 = before;
                                let _e948 = earlier;
                                jump = ((_e940 - _e941) > (3f * max(abs((_e943 - _e944)), abs((_e947 - _e948)))));
                            }
                            let _e954 = jump;
                            if !(_e954) {
                                let _e956 = hi_1;
                                let _e958 = side_3;
                                let _e960 = hi_1;
                                let _e962 = across_1;
                                at_5 = ((_e958 * cos(_e956)) + (_e962 * sin(_e960)));
                                let _e965 = rayRun_1;
                                hit_1 = _e965;
                                break;
                            }
                            open_1 = false;
                            let _e966 = hi_1;
                            edge_1 = _e966;
                            let _e967 = beyond_1;
                            edgeFar = (1f / max(_e967, 0.0001f));
                            let _e970 = away_1;
                            let _e971 = rayBend;
                            let _e973 = rayArc;
                            let _e974 = hi_1;
                            let _e979 = edgeFar;
                            gap_1 = (((_e970 * _e971) / max(sin((_e973 - _e974)), 0.00001f)) - _e979);
                        }
                    }
                    let _e981 = open_1;
                    let _e982 = !(_e981);
                    phi_8372_ = _e982;
                    if _e982 {
                        let _e983 = gap_1;
                        let _e984 = angle;
                        let _e985 = edge_1;
                        let _e988 = edgeFar;
                        phi_8372_ = (_e983 < min(((0.7f * (_e984 - _e985)) * _e988), 1f));
                    }
                    let _e993 = phi_8372_;
                    if _e993 {
                        let _e994 = edge_1;
                        let _e995 = texel_1;
                        let _e998 = side_3;
                        let _e1000 = edge_1;
                        let _e1001 = texel_1;
                        let _e1004 = across_1;
                        at_5 = ((_e998 * cos((_e994 + _e995))) + (_e1004 * sin((_e1000 + _e1001))));
                        let _e1007 = rayRun_1;
                        hit_1 = _e1007;
                        break;
                    }
                    let _e1008 = angle;
                    last_1 = _e1008;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1009 = k_1;
                    k_1 = (_e1009 + 1i);
                }
            }
            let _e1011 = rayHidden;
            phi_8403_ = _e1011;
            if !(_e1011) {
                let _e1013 = open_1;
                let _e1015 = hit_1;
                phi_8403_ = (!(_e1013) && (_e1015 < 0f));
            }
            let _e1019 = phi_8403_;
            if _e1019 {
                let _e1020 = (*roughness_1);
                local_10 = max(_e1020, 0.5f);
            } else {
                let _e1022 = (*roughness_1);
                local_10 = _e1022;
            }
            let _e1023 = local_10;
            coneWidth = _e1023;
            let _e1024 = hit_1;
            if (_e1024 >= 0f) {
                let _e1026 = (*roughness_1);
                let _e1027 = hit_1;
                let _e1028 = area_2;
                param_66 = _e1028;
                let _e1029 = at_5;
                param_67 = _e1029;
                param_68 = 0i;
                let _e1030 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_66), (&param_67), (&param_68));
                coneWidth = min((_e1026 * sqrt(min((_e1027 * _e1030.w), 4f))), 1f);
            }
            let _e1037 = coneWidth;
            level_3 = (5f * _e1037);
            let _e1039 = level_3;
            let _e1042 = area_2;
            param_69 = _e1042;
            let _e1043 = at_5;
            param_70 = _e1043;
            param_71 = i32(floor(_e1039));
            let _e1044 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_69), (&param_70), (&param_71));
            let _e1046 = level_3;
            let _e1049 = area_2;
            param_72 = _e1049;
            let _e1050 = at_5;
            param_73 = _e1050;
            param_74 = i32(ceil(_e1046));
            let _e1051 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_72), (&param_73), (&param_74));
            let _e1053 = level_3;
            light_5 = mix(_e1044.xyz, _e1051.xyz, vec3(fract(_e1053)));
            let _e1057 = light_5;
            let _e1059 = size[3u];
            let _e1060 = (_e1057 * _e1059);
            let _e1065 = w;
            let _e1067 = liveSum;
            liveSum = (_e1067 + (vec4<f32>(_e1060.x, _e1060.y, _e1060.z, 1f) * _e1065));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1069 = i_2;
            i_2 = (_e1069 + 1i);
        }
    }
    let _e1071 = liveSum;
    return _e1071;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_75: vec3<f32>;
    var param_76: f32;

    let _e372 = unnamed_1.localLights[0i][2u];
    c_4 = _e372;
    let _e376 = unnamed_1.localLights[0i][3u];
    s = _e376;
    let _e377 = c_4;
    let _e379 = (*direction)[0u];
    let _e381 = s;
    let _e383 = (*direction)[2u];
    let _e387 = (*direction)[1u];
    let _e388 = s;
    let _e390 = (*direction)[0u];
    let _e392 = c_4;
    let _e394 = (*direction)[2u];
    param_75 = vec3<f32>(((_e377 * _e379) - (_e381 * _e383)), _e387, ((_e388 * _e390) + (_e392 * _e394)));
    let _e398 = (*pitch_2);
    param_76 = _e398;
    let _e399 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_75), (&param_76));
    return _e399;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e366 = (*face_1);
    let _e367 = (*layer_2);
    let _e372 = (*grid);
    let _e374 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e366 + vec2<f32>(0f, (6f + (8f * _e367)))) / _e372), 0f);
    return _e374.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e370 = (*roughness_2);
    row = (_e370 * 5f);
    let _e372 = (*face_2);
    let _e373 = row;
    let _e375 = (*layer_3);
    lo_2 = (_e372 + vec2<f32>(0f, (floor(_e373) + (8f * _e375))));
    let _e380 = (*face_2);
    let _e381 = row;
    let _e383 = (*layer_3);
    hi_2 = (_e380 + vec2<f32>(0f, (ceil(_e381) + (8f * _e383))));
    let _e388 = lo_2;
    let _e389 = (*grid_1);
    let _e391 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e388 / _e389), 0f);
    let _e393 = hi_2;
    let _e394 = (*grid_1);
    let _e396 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e393 / _e394), 0f);
    let _e398 = row;
    return mix(_e391.xyz, _e396.xyz, vec3(fract(_e398)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e373 = (*i_3);
    let _e378 = unnamed_1.reflectionData[(4i + (2i * _e373))];
    center = _e378.xyz;
    let _e380 = (*i_3);
    let _e385 = unnamed_1.reflectionData[(5i + (2i * _e380))];
    extents = _e385.xyz;
    let _e387 = center;
    let _e388 = extents;
    let _e390 = (*p_2);
    low = ((_e387 - _e388) - _e390);
    let _e392 = center;
    let _e393 = extents;
    let _e395 = (*p_2);
    high = ((_e392 + _e393) - _e395);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e397 = axis;
        if (_e397 < 3i) {
            let _e399 = axis;
            let _e401 = (*r_1)[_e399];
            if (abs(_e401) >= 0.000001f) {
                let _e404 = t;
                let _e405 = axis;
                let _e407 = low[_e405];
                let _e408 = axis;
                let _e410 = (*r_1)[_e408];
                let _e412 = axis;
                let _e414 = high[_e412];
                let _e415 = axis;
                let _e417 = (*r_1)[_e415];
                t = min(_e404, max((_e407 / _e410), (_e414 / _e417)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e421 = axis;
            axis = (_e421 + 1i);
        }
    }
    let _e423 = t;
    if (_e423 < 100000000000000000000000000000f) {
        let _e425 = (*p_2);
        let _e426 = (*r_1);
        let _e427 = t;
        let _e431 = center;
        local_11 = ((_e425 + (_e426 * max(_e427, 0f))) - _e431);
    } else {
        let _e433 = (*r_1);
        local_11 = _e433;
    }
    let _e434 = local_11;
    return _e434;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_12: f32;

    let _e370 = (*i_4);
    let _e375 = unnamed_1.reflectionData[(4i + (2i * _e370))];
    shape_1 = _e375;
    let _e376 = (*i_4);
    let _e381 = unnamed_1.reflectionData[(5i + (2i * _e376))];
    size_1 = _e381;
    let _e382 = size_1;
    let _e384 = (*p_3);
    let _e385 = shape_1;
    inside_3 = (_e382.xyz - abs((_e384 - _e385.xyz)));
    let _e391 = inside_3[0u];
    let _e393 = inside_3[1u];
    let _e395 = inside_3[2u];
    margin_1 = min(_e391, min(_e393, _e395));
    let _e398 = margin_1;
    if (_e398 <= 0f) {
        return 0f;
    }
    let _e401 = shape_1[3u];
    if (_e401 > 0f) {
        let _e403 = margin_1;
        let _e405 = shape_1[3u];
        local_12 = min((_e403 / _e405), 1f);
    } else {
        local_12 = 1f;
    }
    let _e408 = local_12;
    return _e408;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e366 = (*d_4);
    a_1 = abs(_e366);
    let _e368 = (*d_4);
    let _e371 = a_1[0u];
    let _e373 = a_1[1u];
    let _e376 = a_1[2u];
    p_4 = (_e368.xy / vec2(((_e371 + _e373) + _e376)));
    let _e381 = (*d_4)[2u];
    if (_e381 < 0f) {
        let _e383 = p_4;
        let _e389 = p_4[0u];
        let _e393 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e383.yx)) * vec2<f32>(select(-1f, 1f, (_e389 >= 0f)), select(-1f, 1f, (_e393 >= 0f))));
    }
    let _e398 = p_4;
    return ((_e398 * 0.5f) + vec2(0.5f));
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
    var rowShift: i32;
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

    let _e412 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e412.xyz);
    let _e416 = count_3[0u];
    if (_e416 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e420 = unnamed_1.bakedLight[2i];
    spacing = _e420.xyz;
    let _e422 = count_3;
    last_2 = vec3<f32>((_e422 - vec3(1i)));
    let _e426 = world;
    let _e429 = unnamed_1.bakedLight[1i];
    let _e432 = spacing;
    cell_1 = ((_e426 - _e429.xyz) / _e432);
    let _e434 = cell_1;
    let _e436 = cell_1;
    let _e437 = last_2;
    beyond_2 = max(max(-(_e434), (_e436 - _e437)), vec3<f32>(0f, 0f, 0f));
    let _e442 = beyond_2[0u];
    let _e444 = beyond_2[1u];
    let _e446 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e442, max(_e444, _e446)))), 1f);
    let _e452 = inside_4;
    if (_e452 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e455 = spacing[0u];
    let _e457 = spacing[1u];
    let _e459 = spacing[2u];
    nearest = min(_e455, min(_e457, _e459));
    let _e462 = world;
    let _e463 = (*n_5);
    let _e465 = (*v_1);
    let _e469 = nearest;
    from_1 = (_e462 + ((((_e463 * 0.6f) + (_e465 * 0.4f)) * 0.25f) * _e469));
    let _e472 = cell_1;
    let _e474 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e472), vec3<f32>(0f, 0f, 0f), _e474));
    let _e477 = cell_1;
    let _e478 = low_1;
    part = clamp((_e477 - vec3<f32>(_e478)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e485 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e485) / 8i);
    let _e488 = columns_1;
    rowShift = firstLeadingBit(_e488);
    let _e490 = (*n_5);
    across_2 = vec4<f32>(1f, _e490.x, _e490.y, _e490.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e495 = i_5;
        if (_e495 < 8i) {
            let _e497 = i_5;
            let _e499 = i_5;
            let _e503 = i_5;
            corner = vec3<i32>((_e497 & 1i), ((_e499 >> u32(1i)) & 1i), (_e503 >> u32(2i)));
            let _e507 = part;
            let _e510 = part;
            let _e511 = corner;
            share = mix((vec3(1f) - _e507), _e510, vec3<f32>(_e511));
            let _e515 = share[0u];
            let _e517 = share[1u];
            let _e520 = share[2u];
            weight = ((_e515 * _e517) * _e520);
            let _e522 = weight;
            if (_e522 < 0.0001f) {
                continue;
            }
            let _e524 = low_1;
            let _e525 = corner;
            let _e527 = count_3;
            at_6 = min((_e524 + _e525), (_e527 - vec3(1i)));
            let _e532 = at_6[2u];
            let _e534 = count_3[1u];
            let _e537 = at_6[1u];
            let _e540 = count_3[0u];
            let _e543 = at_6[0u];
            index_1 = ((((_e532 * _e534) + _e537) * _e540) + _e543);
            let _e545 = index_1;
            let _e546 = columns_1;
            x_2 = ((_e545 & (_e546 - 1i)) * 8i);
            let _e553 = unnamed_1.bakedLight[1i][3u];
            let _e555 = index_1;
            let _e556 = rowShift;
            y_2 = (i32(_e553) + ((_e555 >> u32(_e556)) * 9i));
            let _e563 = unnamed_1.bakedLight[1i];
            let _e565 = at_6;
            let _e567 = spacing;
            probe = (_e563.xyz + (vec3<f32>(_e565) * _e567));
            let _e570 = probe;
            let _e571 = world;
            param_77 = (_e570 - _e571);
            let _e573 = (*n_5);
            param_78 = _e573;
            let _e574 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
            let _e575 = (*n_5);
            facing = ((0.5f * dot(_e574, _e575)) + 0.5f);
            let _e579 = facing;
            let _e580 = facing;
            let _e583 = weight;
            weight = (_e583 * ((_e579 * _e580) + 0.05f));
            let _e585 = from_1;
            let _e586 = probe;
            away_2 = (_e585 - _e586);
            let _e588 = away_2;
            range = length(_e588);
            let _e590 = x_2;
            let _e592 = y_2;
            let _e598 = away_2;
            param_79 = _e598;
            let _e599 = (*n_5);
            param_80 = _e599;
            let _e600 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_79), (&param_80));
            param_81 = _e600;
            let _e601 = octahedral_u0028_vf3_u003b((&param_81));
            tile = ((vec2<f32>(f32(_e590), f32((_e592 + 1i))) + vec2(1f)) + (_e601 * 6f));
            let _e606 = unnamed_1.bakedLight[0i];
            let _e608 = tile;
            let _e610 = textureDimensions(environmentMapTexture, 0i);
            let _e614 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e606.xy + _e608) / vec2<f32>(vec2<i32>(_e610))), 0f);
            moments = _e614.xy;
            let _e616 = range;
            let _e618 = moments[0u];
            if (_e616 > _e618) {
                let _e621 = moments[1u];
                let _e623 = moments[0u];
                let _e625 = moments[0u];
                variance = abs((_e621 - (_e623 * _e625)));
                let _e629 = range;
                let _e631 = moments[0u];
                past = (_e629 - _e631);
                let _e633 = variance;
                let _e634 = variance;
                let _e635 = past;
                let _e636 = past;
                seen = (_e633 / max((_e634 + (_e635 * _e636)), 0.00000001f));
                let _e641 = seen;
                let _e642 = seen;
                let _e644 = seen;
                let _e647 = weight;
                weight = (_e647 * max(((_e641 * _e642) * _e644), 0.0001f));
            }
            let _e650 = moments[0u];
            if (_e650 == 0f) {
                let _e652 = x_2;
                param_82 = (_e652 + 3i);
                let _e654 = y_2;
                param_83 = _e654;
                let _e655 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
                if (_e655.x < 0.5f) {
                    let _e658 = weight;
                    weight = (_e658 * 0.001f);
                }
            }
            let _e660 = weight;
            let _e661 = x_2;
            param_84 = _e661;
            let _e662 = y_2;
            param_85 = _e662;
            let _e663 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e664 = across_2;
            let _e666 = x_2;
            param_86 = (_e666 + 1i);
            let _e668 = y_2;
            param_87 = _e668;
            let _e669 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
            let _e670 = across_2;
            let _e672 = x_2;
            param_88 = (_e672 + 2i);
            let _e674 = y_2;
            param_89 = _e674;
            let _e675 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_88), (&param_89));
            let _e676 = across_2;
            let _e681 = light_6;
            light_6 = (_e681 + (max(vec3<f32>(dot(_e663, _e664), dot(_e669, _e670), dot(_e675, _e676)), vec3<f32>(0f, 0f, 0f)) * _e660));
            let _e683 = weight;
            let _e684 = total;
            total = (_e684 + _e683);
            continue;
        } else {
            break;
        }
        continuing {
            let _e686 = i_5;
            i_5 = (_e686 + 1i);
        }
    }
    let _e688 = light_6;
    let _e689 = total;
    let _e692 = (_e688 / vec3(max(_e689, 0.000000000001f)));
    let _e693 = inside_4;
    return vec4<f32>(_e692.x, _e692.y, _e692.z, _e693);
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
    let _e379 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e379);
    let _e381 = chart;
    let _e382 = width;
    let _e393 = unnamed_1.bakedLight[2i][3u];
    let _e395 = chart;
    let _e396 = width;
    param_90 = (_e381 - (i32(floor((f32(_e381) / f32(_e382)))) * _e382));
    param_91 = (i32(_e393) + (_e395 / _e396));
    let _e399 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_90), (&param_91));
    place = _e399;
    let _e402 = unnamed_1.bakedLight[0i];
    let _e404 = place;
    let _e409 = place;
    at_7 = (((_e402.xy + _e404.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e409.zw - vec2(1f))));
    let _e415 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e415));
    let _e418 = at_7;
    let _e419 = size_2;
    let _e421 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e418 / _e419), 0f);
    light_7 = _e421.xyz;
    let _e423 = at_7;
    let _e427 = unnamed_1.bakedLight[0i][3u];
    let _e430 = size_2;
    let _e432 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e423 + vec2<f32>(0f, _e427)) / _e430), 0f);
    from_2 = _e432.xyz;
    let _e434 = from_2;
    let _e435 = surfaceNormal;
    param_92 = _e435;
    let _e436 = (*n_6);
    param_93 = _e436;
    let _e437 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_92), (&param_93));
    flatLight = (1f + max(dot(_e434, _e437), 0f));
    let _e441 = light_7;
    let _e442 = from_2;
    let _e443 = (*n_6);
    let _e446 = flatLight;
    return (_e441 * clamp(((1f + dot(_e442, _e443)) / _e446), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var phi_7553_: bool;

    phi_7553_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e373 = unnamed_1.bakedLight[0i][2u];
        phi_7553_ = (_e373 < 0.5f);
    }
    let _e376 = phi_7553_;
    if _e376 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e379 = unnamed_1.skyLight[1i];
    let _e380 = _e379.xyz;
    if false {
        let _e385 = (*n_7);
        param_94 = _e385;
        let _e386 = lightmapLight_u0028_vf3_u003b((&param_94));
        local_13 = vec4<f32>(_e386.x, _e386.y, _e386.z, 1f);
    } else {
        let _e391 = (*n_7);
        param_95 = _e391;
        let _e392 = (*v_2);
        param_96 = _e392;
        let _e393 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
        local_13 = _e393;
    }
    let _e394 = local_13;
    return (vec4<f32>(_e380.x, _e380.y, _e380.z, 1f) * _e394);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7037_: bool;

    phi_7037_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e367 = unnamed_1.reflectionData[3i][0u];
        phi_7037_ = (_e367 < 0.5f);
    }
    let _e370 = phi_7037_;
    if _e370 {
        return 1f;
    }
    let _e371 = gl_FragCoord_1;
    let _e374 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e371.xy), 0i);
    return _e374.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e365 = (*ndc_1);
    uv_2 = ((_e365.xy * 0.5f) + vec2(0.5f));
    let _e371 = uv_2[1u];
    uv_2[1u] = (1f - _e371);
    let _e374 = uv_2;
    return _e374;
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
    var phi_6415_: bool;
    var phi_6422_: bool;
    var phi_6430_: bool;
    var phi_6437_: bool;
    var phi_6594_: bool;
    var phi_6615_: bool;

    let _e422 = unnamed_1.reflectionData[0i];
    settings = _e422;
    let _e425 = unnamed_1.reflectionData[1i];
    history = _e425;
    phi_6415_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e430 = unnamed_1.reflectionData[3i][1u];
        phi_6415_ = (_e430 < 0.5f);
    }
    let _e433 = phi_6415_;
    phi_6422_ = _e433;
    if !(_e433) {
        let _e436 = history[2u];
        phi_6422_ = (_e436 < 0.5f);
    }
    let _e439 = phi_6422_;
    phi_6430_ = _e439;
    if !(_e439) {
        let _e441 = (*roughness_3);
        let _e443 = history[0u];
        phi_6430_ = (_e441 >= _e443);
    }
    let _e446 = phi_6430_;
    phi_6437_ = _e446;
    if !(_e446) {
        let _e449 = settings[0u];
        phi_6437_ = (_e449 <= 0f);
    }
    let _e452 = phi_6437_;
    if _e452 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e453 = (*v_3);
    let _e455 = (*n_8);
    r_2 = reflect(-(_e453), _e455);
    let _e458 = history[0u];
    let _e461 = history[0u];
    let _e462 = (*roughness_3);
    let _e465 = r_2;
    let _e466 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e458), _e461, _e462)) * (1f - smoothstep(0.55f, 0.9f, dot(_e465, _e466))));
    let _e471 = fade;
    if (_e471 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e474 = settings[1u];
    reach_2 = _e474;
    let _e476 = settings[3u];
    thickness = _e476;
    let _e478 = settings[2u];
    steps = i32(_e478);
    let _e481 = unnamed.camera;
    let _e483 = world;
    eyeDistance_1 = distance(_e481.xyz, _e483);
    let _e485 = world;
    let _e486 = (*n_8);
    let _e487 = eyeDistance_1;
    start_1 = (_e485 + (_e486 * max(0.01f, (0.002f * _e487))));
    let _e494 = unnamed_1.reflectionMatrices[0i];
    let _e495 = start_1;
    origin = (_e494 * vec4<f32>(_e495.x, _e495.y, _e495.z, 1f));
    let _e503 = unnamed_1.reflectionMatrices[0i];
    let _e504 = r_2;
    along = (_e503 * vec4<f32>(_e504.x, _e504.y, _e504.z, 0f));
    let _e511 = history[1u];
    if (_e511 < 0f) {
        local_14 = 0f;
    } else {
        let _e513 = gl_FragCoord_1;
        let _e516 = history[1u];
        local_14 = fract((52.982918f * fract(dot((_e513.xy + vec2((5.588238f * _e516))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e524 = local_14;
    early = _e524;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e525 = k_2;
        if (_e525 <= 64i) {
            let _e527 = k_2;
            let _e528 = steps;
            if (_e527 > _e528) {
                break;
            }
            let _e530 = k_2;
            let _e532 = early;
            let _e534 = steps;
            f_1 = ((f32(_e530) - _e532) / f32(_e534));
            let _e537 = reach_2;
            let _e538 = f_1;
            let _e540 = f_1;
            t_1 = ((_e537 * _e538) * _e540);
            let _e542 = origin;
            let _e543 = along;
            let _e544 = t_1;
            clip = (_e542 + (_e543 * _e544));
            let _e548 = clip[3u];
            if (_e548 <= 0f) {
                break;
            }
            let _e550 = clip;
            let _e553 = clip[3u];
            ndc_2 = (_e550.xyz / vec3(_e553));
            let _e556 = ndc_2;
            let _e560 = any((abs(_e556.xy) > vec2<f32>(1f, 1f)));
            phi_6594_ = _e560;
            if !(_e560) {
                let _e563 = ndc_2[2u];
                phi_6594_ = (_e563 < 0f);
            }
            let _e566 = phi_6594_;
            if _e566 {
                break;
            }
            let _e567 = ndc_2;
            param_97 = _e567;
            let _e568 = historyUV_u0028_vf3_u003b((&param_97));
            let _e569 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e568, 0f);
            d_5 = _e569.x;
            let _e571 = d_5;
            let _e572 = (_e571 > 0f);
            phi_6615_ = _e572;
            if _e572 {
                let _e573 = d_5;
                let _e575 = ndc_2[2u];
                phi_6615_ = (_e573 > _e575);
            }
            let _e578 = phi_6615_;
            if _e578 {
                let _e581 = unnamed_1.reflectionMatrices[1i];
                let _e582 = ndc_2;
                let _e583 = _e582.xy;
                let _e584 = d_5;
                h_1 = (_e581 * vec4<f32>(_e583.x, _e583.y, _e584, 1f));
                let _e590 = unnamed.camera;
                let _e592 = start_1;
                let _e593 = r_2;
                let _e594 = t_1;
                let _e599 = unnamed.camera;
                let _e601 = h_1;
                let _e604 = h_1[3u];
                gap_2 = (distance(_e590.xyz, (_e592 + (_e593 * _e594))) - distance(_e599.xyz, (_e601.xyz / vec3(_e604))));
                let _e609 = gap_2;
                let _e610 = thickness;
                let _e611 = t_1;
                let _e612 = last_3;
                if (_e609 < (_e610 + (_e611 - _e612))) {
                    let _e616 = t_1;
                    found = _e616;
                    break;
                }
            }
            let _e617 = t_1;
            last_3 = _e617;
            continue;
        } else {
            break;
        }
        continuing {
            let _e618 = k_2;
            k_2 = (_e618 + 1i);
        }
    }
    let _e620 = found;
    if (_e620 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e622 = last_3;
    lo_3 = _e622;
    let _e623 = found;
    hi_3 = _e623;
    k_3 = 0i;
    loop {
        let _e624 = k_3;
        if (_e624 < 6i) {
            let _e626 = lo_3;
            let _e627 = hi_3;
            mid_1 = (0.5f * (_e626 + _e627));
            let _e630 = origin;
            let _e631 = along;
            let _e632 = mid_1;
            clip_1 = (_e630 + (_e631 * _e632));
            let _e635 = clip_1;
            let _e638 = clip_1[3u];
            ndc_3 = (_e635.xyz / vec3(_e638));
            let _e641 = ndc_3;
            param_98 = _e641;
            let _e642 = historyUV_u0028_vf3_u003b((&param_98));
            let _e643 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e642, 0f);
            d_6 = _e643.x;
            let _e645 = d_6;
            let _e647 = ndc_3[2u];
            if (_e645 > _e647) {
                let _e649 = mid_1;
                hi_3 = _e649;
            } else {
                let _e650 = mid_1;
                lo_3 = _e650;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e651 = k_3;
            k_3 = (_e651 + 1i);
        }
    }
    let _e653 = origin;
    let _e654 = along;
    let _e655 = hi_3;
    clip_2 = (_e653 + (_e654 * _e655));
    let _e658 = clip_2;
    let _e661 = clip_2[3u];
    ndc_4 = (_e658.xyz / vec3(_e661));
    let _e664 = ndc_4;
    param_99 = _e664;
    let _e665 = historyUV_u0028_vf3_u003b((&param_99));
    uv_3 = _e665;
    let _e666 = uv_3;
    let _e667 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e666, 0f);
    d_7 = _e667.x;
    let _e669 = d_7;
    if (_e669 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e673 = unnamed_1.reflectionMatrices[1i];
    let _e674 = ndc_4;
    let _e675 = _e674.xy;
    let _e676 = d_7;
    h_2 = (_e673 * vec4<f32>(_e675.x, _e675.y, _e676, 1f));
    let _e681 = h_2;
    let _e684 = h_2[3u];
    hit_2 = (_e681.xyz / vec3(_e684));
    let _e689 = unnamed_1.reflectionMatrices[2i];
    let _e690 = hit_2;
    before_1 = (_e689 * vec4<f32>(_e690.x, _e690.y, _e690.z, 1f));
    let _e697 = before_1[3u];
    if (_e697 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e699 = before_1;
    let _e702 = before_1[3u];
    previous = (_e699.xyz / vec3(_e702));
    let _e705 = previous;
    if any((abs(_e705.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e710 = previous;
    param_100 = _e710;
    let _e711 = historyUV_u0028_vf3_u003b((&param_100));
    back = _e711;
    let _e712 = back;
    let _e713 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e712, 0f);
    pd = _e713.x;
    let _e715 = pd;
    if (_e715 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e719 = unnamed_1.reflectionMatrices[3i];
    let _e720 = previous;
    let _e721 = _e720.xy;
    let _e722 = pd;
    ph = (_e719 * vec4<f32>(_e721.x, _e721.y, _e722, 1f));
    let _e727 = thickness;
    let _e730 = unnamed.camera;
    let _e732 = hit_2;
    tolerance = max((0.5f * _e727), (0.02f * distance(_e730.xyz, _e732)));
    let _e736 = ph;
    let _e739 = ph[3u];
    let _e742 = hit_2;
    let _e744 = tolerance;
    if (distance((_e736.xyz / vec3(_e739)), _e742) > _e744) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e746 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e746));
    let _e749 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e749));
    let _e754 = back;
    let _e755 = size_3;
    let _e758 = limit;
    let _e760 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e754, (vec2(0.5f) / _e755), _e758), 0f);
    c_5 = _e760.xyz;
    let _e762 = (*roughness_3);
    let _e763 = (*roughness_3);
    let _e765 = hi_3;
    let _e768 = unnamed.camera;
    let _e770 = hit_2;
    spread_1 = min((((_e762 * _e763) * _e765) / max(distance(_e768.xyz, _e770), 0.1f)), 0.05f);
    let _e775 = spread_1;
    let _e777 = size_3[1u];
    if ((_e775 * _e777) >= 1f) {
        let _e780 = spread_1;
        let _e782 = size_3[1u];
        let _e785 = size_3[0u];
        let _e787 = spread_1;
        o = vec2<f32>(((_e780 * _e782) / _e785), _e787);
        let _e789 = back;
        let _e790 = o;
        let _e792 = size_3;
        let _e795 = limit;
        let _e797 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e789 + _e790), (vec2(0.5f) / _e792), _e795), 0f);
        let _e799 = c_5;
        c_5 = (_e799 + _e797.xyz);
        let _e801 = back;
        let _e802 = o;
        let _e804 = size_3;
        let _e807 = limit;
        let _e809 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e801 - _e802), (vec2(0.5f) / _e804), _e807), 0f);
        let _e811 = c_5;
        c_5 = (_e811 + _e809.xyz);
        let _e813 = back;
        let _e815 = o[0u];
        let _e817 = o[1u];
        let _e821 = size_3;
        let _e824 = limit;
        let _e826 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e813 + vec2<f32>(_e815, -(_e817))), (vec2(0.5f) / _e821), _e824), 0f);
        let _e828 = c_5;
        c_5 = (_e828 + _e826.xyz);
        let _e830 = back;
        let _e832 = o[0u];
        let _e835 = o[1u];
        let _e838 = size_3;
        let _e841 = limit;
        let _e843 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e830 + vec2<f32>(-(_e832), _e835)), (vec2(0.5f) / _e838), _e841), 0f);
        let _e845 = c_5;
        c_5 = (_e845 + _e843.xyz);
        let _e847 = c_5;
        c_5 = (_e847 * 0.2f);
    }
    let _e850 = surfaceMode[1u];
    if (_e850 < 0.5f) {
        let _e852 = c_5;
        param_101 = _e852;
        let _e853 = srgbToLinear_u0028_vf3_u003b((&param_101));
        c_5 = _e853;
    }
    let _e856 = unnamed.sun[3u];
    let _e858 = c_5;
    c_5 = (_e858 / vec3(max(_e856, 0.000001f)));
    let _e861 = uv_3;
    let _e862 = uv_3;
    let _e866 = back;
    let _e867 = back;
    edge_2 = min(min(_e861, (vec2(1f) - _e862)), min(_e866, (vec2(1f) - _e867)));
    let _e872 = fade;
    let _e874 = edge_2[0u];
    let _e876 = edge_2[1u];
    confidence = (_e872 * smoothstep(0f, 0.06f, min(_e874, _e876)));
    let _e880 = hi_3;
    let _e881 = reach_2;
    let _e885 = confidence;
    confidence = (_e885 * (1f - smoothstep(0.75f, 1f, (_e880 / _e881))));
    let _e887 = c_5;
    let _e888 = max(_e887, vec3<f32>(0f, 0f, 0f));
    let _e889 = confidence;
    let _e891 = settings[0u];
    return vec4<f32>(_e888.x, _e888.y, _e888.z, (_e889 * _e891));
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

    let _e437 = unnamed_1.localLights[0i][1u];
    intensity = _e437;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e438 = (*n_9);
    param_102 = _e438;
    let _e439 = (*v_4);
    param_103 = _e439;
    let _e440 = (*roughness_4);
    param_104 = _e440;
    let _e441 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_102), (&param_103), (&param_104));
    traced = _e441;
    let _e442 = screenOcclusion_u0028_();
    let _e443 = (*ao_1);
    (*ao_1) = (_e443 * _e442);
    let _e445 = (*n_9);
    param_105 = _e445;
    let _e446 = (*v_4);
    param_106 = _e446;
    let _e447 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
    baked = _e447;
    let _e448 = intensity;
    if (_e448 < 0f) {
        let _e450 = baked;
        let _e453 = baked[3u];
        let _e456 = (*base_2);
        let _e458 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e450.xyz, vec3(_e453)) * _e456) * (1f - _e458));
        let _e462 = traced[3u];
        if (_e462 > 0f) {
            let _e464 = (*n_9);
            let _e465 = (*v_4);
            nv = clamp(dot(_e464, _e465), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e468 = (*roughness_4);
            let _e469 = c0_;
            let _e471 = c1_;
            q_1 = ((_e469 * _e468) + _e471);
            let _e474 = q_1[0u];
            let _e476 = q_1[0u];
            let _e478 = nv;
            let _e483 = q_1[0u];
            let _e486 = q_1[1u];
            a004_ = ((min((_e474 * _e476), exp2((-9.28f * _e478))) * _e483) + _e486);
            let _e488 = a004_;
            let _e490 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e488) + _e490.zw);
            let _e493 = traced;
            let _e496 = traced[3u];
            let _e498 = keptSpecular;
            let _e501 = (*base_2);
            let _e502 = (*metallic_1);
            let _e506 = ab[0u];
            let _e509 = ab[1u];
            let _e510 = keptSpecular;
            let _e511 = (*metallic_1);
            let _e517 = (*ao_1);
            (*reflection_1) = (((_e493.xyz * _e496) * ((mix(vec3((0.04f * _e498)), _e501, vec3(_e502)) * _e506) + vec3((_e509 * mix(_e510, 1f, _e511))))) * _e517);
        }
        let _e519 = ambient;
        let _e520 = (*ao_1);
        let _e522 = (*reflection_1);
        return ((_e519 * _e520) + _e522);
    }
    let _e527 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e527, 1f);
    let _e529 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e529));
    let _e532 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e532).x) / 6f);
    let _e540 = unnamed_1.bakedLight[3i][3u];
    if (_e540 > 0f) {
        let _e545 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e545;
        let _e546 = textureDimensions(environmentMapTexture, 0i);
        let _e549 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e546)) / vec2(_e549));
    }
    let _e552 = (*v_4);
    let _e554 = (*n_9);
    r_3 = reflect(-(_e552), _e554);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e559 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e559);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e561 = i_6;
        if (_e561 < 4i) {
            let _e563 = i_6;
            let _e564 = probes;
            let _e566 = rest;
            if ((_e563 >= _e564) || (_e566 <= 0f)) {
                break;
            }
            let _e569 = i_6;
            param_107 = _e569;
            let _e570 = world;
            param_108 = _e570;
            let _e571 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_107), (&param_108));
            let _e572 = rest;
            w_1 = min(_e571, _e572);
            let _e574 = w_1;
            if (_e574 <= 0f) {
                continue;
            }
            let _e576 = w_1;
            let _e577 = i_6;
            let _e583 = unnamed_1.reflectionData[(5i + (2i * _e577))][3u];
            scale = (_e576 * _e583);
            let _e585 = scale;
            let _e586 = i_6;
            param_109 = _e586;
            let _e587 = world;
            param_110 = _e587;
            let _e588 = r_3;
            param_111 = _e588;
            let _e589 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_109), (&param_110), (&param_111));
            param_112 = _e589;
            let _e590 = pitch_3;
            param_113 = _e590;
            let _e591 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_112), (&param_113));
            let _e592 = i_6;
            param_114 = _e591;
            param_115 = f32((_e592 + 1i));
            let _e595 = (*roughness_4);
            param_116 = _e595;
            let _e596 = grid_2;
            param_117 = _e596;
            let _e597 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_114), (&param_115), (&param_116), (&param_117));
            let _e599 = prefiltered;
            prefiltered = (_e599 + (_e597 * _e585));
            let _e601 = scale;
            let _e602 = (*n_9);
            param_118 = _e602;
            let _e603 = pitch_3;
            param_119 = _e603;
            let _e604 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
            let _e605 = i_6;
            param_120 = _e604;
            param_121 = f32((_e605 + 1i));
            let _e608 = grid_2;
            param_122 = _e608;
            let _e609 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_120), (&param_121), (&param_122));
            let _e611 = irradianceOverPi;
            irradianceOverPi = (_e611 + (_e609 * _e601));
            let _e613 = w_1;
            let _e614 = rest;
            rest = (_e614 - _e613);
            continue;
        } else {
            break;
        }
        continuing {
            let _e616 = i_6;
            i_6 = (_e616 + 1i);
        }
    }
    let _e618 = rest;
    if (_e618 > 0f) {
        let _e620 = rest;
        let _e621 = intensity;
        let _e626 = unnamed_1.hazeColors[0i][3u];
        let _e629 = r_3;
        param_123 = _e629;
        let _e630 = pitch_3;
        param_124 = _e630;
        let _e631 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_123), (&param_124));
        param_125 = _e631;
        param_126 = 0f;
        let _e632 = (*roughness_4);
        param_127 = _e632;
        let _e633 = grid_2;
        param_128 = _e633;
        let _e634 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e636 = prefiltered;
        prefiltered = (_e636 + (_e634 * ((_e620 * _e621) * (1f - _e626))));
        let _e638 = rest;
        let _e639 = intensity;
        let _e641 = (*n_9);
        param_129 = _e641;
        let _e642 = pitch_3;
        param_130 = _e642;
        let _e643 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_129), (&param_130));
        param_131 = _e643;
        param_132 = 0f;
        let _e644 = grid_2;
        param_133 = _e644;
        let _e645 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_131), (&param_132), (&param_133));
        let _e647 = irradianceOverPi;
        irradianceOverPi = (_e647 + (_e645 * (_e638 * _e639)));
    }
    let _e650 = baked[3u];
    if (_e650 > 0f) {
        let _e652 = baked;
        let _e655 = irradianceOverPi;
        dark = min(1f, (dot(_e652.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e655, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e660 = dark;
        let _e662 = baked[3u];
        let _e664 = prefiltered;
        prefiltered = (_e664 * mix(1f, _e660, _e662));
        let _e666 = irradianceOverPi;
        let _e667 = baked;
        let _e670 = baked[3u];
        irradianceOverPi = mix(_e666, _e667.xyz, vec3(_e670));
    }
    let _e673 = (*n_9);
    param_134 = _e673;
    let _e674 = r_3;
    param_135 = _e674;
    let _e675 = (*roughness_4);
    param_136 = _e675;
    let _e676 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_134), (&param_135), (&param_136));
    liveLight = _e676;
    let _e677 = mirrorShare;
    let _e680 = traced[3u];
    traced[3u] = (_e680 * (1f - _e677));
    let _e683 = prefiltered;
    let _e685 = liveLight[3u];
    let _e688 = liveLight;
    let _e691 = traced;
    let _e694 = traced[3u];
    prefiltered = mix(((_e683 * (1f - _e685)) + _e688.xyz), _e691.xyz, vec3(_e694));
    let _e697 = (*n_9);
    let _e698 = (*v_4);
    let _e701 = (*roughness_4);
    param_137 = vec2<f32>(clamp(dot(_e697, _e698), 0f, 1f), _e701);
    let _e703 = pitch_3;
    param_138 = _e703;
    let _e704 = innerTile_u0028_vf2_u003b_f1_u003b((&param_137), (&param_138));
    lut = _e704;
    let _e705 = lut;
    let _e707 = grid_2;
    let _e709 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e705 + vec2<f32>(0f, 7f)) / _e707), 0f);
    ab_1 = _e709.xy;
    let _e711 = keptSpecular;
    let _e714 = (*base_2);
    let _e715 = (*metallic_1);
    f0_ = mix(vec3((0.04f * _e711)), _e714, vec3(_e715));
    let _e718 = f0_;
    let _e720 = ab_1[0u];
    let _e723 = ab_1[1u];
    let _e724 = keptSpecular;
    let _e725 = (*metallic_1);
    f_2 = ((_e718 * _e720) + vec3((_e723 * mix(_e724, 1f, _e725))));
    let _e730 = (*ao_1);
    let _e731 = prefiltered;
    let _e733 = f_2;
    (*reflection_1) = ((_e731 * _e730) * _e733);
    let _e735 = (*reflection_1);
    let _e736 = (*ao_1);
    let _e737 = irradianceOverPi;
    let _e739 = (*base_2);
    let _e741 = (*metallic_1);
    let _e744 = f_2;
    return (_e735 + ((((_e737 * _e736) * _e739) * (1f - _e741)) * (vec3(1f) - _e744)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e370 = (*areaShare);
    (*areaShare) = clamp(_e370, 0.000001f, 0.9999f);
    let _e372 = (*upright);
    let _e373 = (*upright);
    let _e375 = (*areaShare);
    if ((_e372 * _e373) > _e375) {
        let _e377 = (*upright);
        return max(_e377, 0f);
    }
    let _e379 = (*upright);
    let _e380 = (*upright);
    areaSlope = sqrt(max((1f - (_e379 * _e380)), 0.000001f));
    let _e385 = (*areaShare);
    areaCot = sqrt(((1f / _e385) - 1f));
    let _e389 = areaCot;
    let _e391 = (*upright);
    let _e393 = areaSlope;
    areaCut = clamp(((-(_e389) * _e391) / _e393), -1f, 1f);
    let _e396 = areaSlope;
    let _e397 = areaCut;
    let _e398 = areaCut;
    areaChord = (_e396 * sqrt((1f - (_e397 * _e398))));
    let _e403 = (*upright);
    let _e404 = areaCut;
    let _e407 = areaCot;
    let _e408 = areaChord;
    let _e411 = (*areaShare);
    let _e413 = areaChord;
    let _e414 = areaCot;
    areaSum = ((((_e403 * acos(_e404)) - (_e407 * _e408)) * _e411) + atan2(_e413, _e414));
    let _e417 = areaSum;
    let _e418 = (*areaShare);
    return max(0f, (_e417 / (3.1415927f * _e418)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_15: f32;

    let _e368 = (*a_2);
    let _e369 = (*b_1);
    areaPerp = cross(_e368, _e369);
    let _e371 = areaPerp;
    areaSine = length(_e371);
    let _e373 = areaPerp;
    let _e374 = areaSine;
    if (_e374 > 0.0001f) {
        let _e376 = areaSine;
        let _e377 = (*a_2);
        let _e378 = (*b_1);
        let _e381 = areaSine;
        local_15 = (atan2(_e376, dot(_e377, _e378)) / _e381);
    } else {
        local_15 = 1f;
    }
    let _e383 = local_15;
    return (_e373 * _e383);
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

    let _e380 = (*areaCenter);
    let _e381 = (*areaSide);
    let _e383 = (*areaRise);
    a_3 = normalize(((_e380 - _e381) - _e383));
    let _e386 = (*areaCenter);
    let _e387 = (*areaSide);
    let _e389 = (*areaRise);
    b_2 = normalize(((_e386 + _e387) - _e389));
    let _e392 = (*areaCenter);
    let _e393 = (*areaSide);
    let _e395 = (*areaRise);
    c_6 = normalize(((_e392 + _e393) + _e395));
    let _e398 = (*areaCenter);
    let _e399 = (*areaSide);
    let _e401 = (*areaRise);
    d_8 = normalize(((_e398 - _e399) + _e401));
    let _e404 = a_3;
    param_139 = _e404;
    let _e405 = b_2;
    param_140 = _e405;
    let _e406 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_139), (&param_140));
    let _e407 = b_2;
    param_141 = _e407;
    let _e408 = c_6;
    param_142 = _e408;
    let _e409 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
    let _e411 = c_6;
    param_143 = _e411;
    let _e412 = d_8;
    param_144 = _e412;
    let _e413 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    let _e415 = d_8;
    param_145 = _e415;
    let _e416 = a_3;
    param_146 = _e416;
    let _e417 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    total_1 = ((((_e406 + _e409) + _e413) + _e417) * 0.5f);
    let _e420 = total_1;
    let _e421 = (*areaCenter);
    if (dot(_e420, _e421) < 0f) {
        let _e424 = total_1;
        local_16 = -(_e424);
    } else {
        let _e426 = total_1;
        local_16 = _e426;
    }
    let _e427 = local_16;
    return _e427;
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

    let _e416 = (*v_5);
    let _e418 = (*n_10);
    areaMirror = reflect(-(_e416), _e418);
    let _e420 = areaMirror;
    let _e421 = (*areaFacing);
    slant_1 = dot(_e420, _e421);
    let _e423 = (*areaCenter_1);
    let _e424 = (*areaFacing);
    areaAhead = dot(_e423, _e424);
    let _e426 = slant_1;
    if (_e426 < -0.0001f) {
        let _e428 = areaAhead;
        let _e429 = slant_1;
        local_17 = (_e428 / _e429);
    } else {
        let _e431 = (*areaCenter_1);
        local_17 = (10000f * length(_e431));
    }
    let _e434 = local_17;
    reach_3 = _e434;
    let _e435 = areaMirror;
    let _e436 = reach_3;
    let _e438 = (*areaCenter_1);
    areaPoint = ((_e435 * _e436) - _e438);
    let _e440 = (*areaCenter_1);
    let _e441 = (*areaSide_1);
    let _e442 = areaPoint;
    let _e443 = (*areaSide_1);
    let _e445 = (*areaSide_1);
    let _e446 = (*areaSide_1);
    let _e452 = (*areaRise_1);
    let _e453 = areaPoint;
    let _e454 = (*areaRise_1);
    let _e456 = (*areaRise_1);
    let _e457 = (*areaRise_1);
    nearest_1 = ((_e440 + (_e441 * clamp((dot(_e442, _e443) / dot(_e445, _e446)), -1f, 1f))) + (_e452 * clamp((dot(_e453, _e454) / dot(_e456, _e457)), -1f, 1f)));
    let _e463 = nearest_1;
    l = normalize(_e463);
    let _e465 = (*v_5);
    let _e466 = l;
    param_147 = (_e465 + _e466);
    let _e468 = (*n_10);
    param_148 = _e468;
    let _e469 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    h_3 = _e469;
    let _e470 = (*n_10);
    let _e471 = l;
    nl = clamp(dot(_e470, _e471), 0f, 1f);
    let _e474 = (*n_10);
    let _e475 = (*v_5);
    nv_1 = clamp(dot(_e474, _e475), 0f, 1f);
    let _e478 = (*n_10);
    let _e479 = h_3;
    nh = clamp(dot(_e478, _e479), 0f, 1f);
    let _e482 = (*v_5);
    let _e483 = h_3;
    vh = clamp(dot(_e482, _e483), 0f, 1f);
    let _e486 = (*roughness_5);
    let _e487 = (*roughness_5);
    let _e489 = (*roughness_5);
    let _e491 = (*roughness_5);
    a2_ = (((_e486 * _e487) * _e489) * _e491);
    let _e493 = nh;
    let _e494 = nh;
    let _e497 = a2_;
    let _e498 = nh;
    let _e500 = nh;
    f_3 = ((1f - (_e493 * _e494)) + ((_e497 * _e498) * _e500));
    let _e503 = nl;
    let _e504 = nv_1;
    let _e505 = nv_1;
    let _e507 = a2_;
    let _e510 = a2_;
    let _e514 = nv_1;
    let _e515 = nl;
    let _e516 = nl;
    let _e518 = a2_;
    let _e521 = a2_;
    smith = ((_e503 * sqrt((((_e504 * _e505) * (1f - _e507)) + _e510))) + (_e514 * sqrt((((_e515 * _e516) * (1f - _e518)) + _e521))));
    let _e526 = smith;
    if (_e526 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e528 = a2_;
    let _e529 = f_3;
    let _e531 = f_3;
    let _e534 = smith;
    let _e537 = nl;
    areaLobe = (((_e528 / ((3.1415927f * _e529) * _e531)) * (0.5f / _e534)) * _e537);
    let _e539 = areaLobe;
    let _e540 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e539 * _e540), 50f))));
    let _e546 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e546);
    let _e548 = areaRough;
    if (_e548 < 1f) {
        let _e550 = (*v_5);
        let _e551 = (*n_10);
        let _e554 = (*n_10)[0u];
        if (abs(_e554) < 0.9f) {
            let _e557 = (*n_10);
            local_18 = normalize(cross(_e557, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e560 = (*n_10);
            local_18 = normalize(cross(_e560, vec3<f32>(0f, 1f, 0f)));
        }
        param_149 = cross(_e550, _e551);
        let _e563 = local_18;
        param_150 = _e563;
        let _e564 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
        areaAcross = _e564;
        let _e565 = (*roughness_5);
        let _e567 = (*roughness_5);
        areaWide = ((2f * _e565) * _e567);
        let _e569 = areaWide;
        let _e570 = nv_1;
        areaNarrow = (_e569 * max(_e570, 0.05f));
        let _e573 = areaAcross;
        let _e574 = areaWide;
        let _e576 = (_e573 / vec3(_e574));
        let _e577 = areaAcross;
        let _e578 = areaMirror;
        let _e580 = areaNarrow;
        let _e582 = (cross(_e577, _e578) / vec3(_e580));
        let _e583 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e576.x, _e576.y, _e576.z), vec3<f32>(_e582.x, _e582.y, _e582.z), vec3<f32>(_e583.x, _e583.y, _e583.z)));
        let _e598 = areaSqueeze;
        let _e599 = (*areaCenter_1);
        let _e601 = areaSqueeze;
        let _e602 = (*areaSide_1);
        let _e604 = areaSqueeze;
        let _e605 = (*areaRise_1);
        param_151 = (_e598 * _e599);
        param_152 = (_e601 * _e602);
        param_153 = (_e604 * _e605);
        let _e607 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_151), (&param_152), (&param_153));
        areaGathered = _e607;
        let _e608 = areaGathered;
        areaShare_1 = length(_e608);
        let _e610 = areaSqueeze;
        let _e611 = l;
        areaToward = (_e610 * _e611);
        let _e613 = areaToward;
        let _e614 = areaToward;
        areaSpread = dot(_e613, _e614);
        let _e617 = areaToward[2u];
        let _e619 = areaWide;
        let _e621 = areaNarrow;
        let _e623 = areaSpread;
        let _e625 = areaSpread;
        areaDensity = (max(_e617, 0f) / ((((3.1415927f * _e619) * _e621) * _e623) * _e625));
        let _e628 = areaShare_1;
        if (_e628 > 0.000000001f) {
            let _e630 = areaShare_1;
            let _e633 = areaGathered[2u];
            let _e634 = areaShare_1;
            let _e636 = areaShare_1;
            param_154 = (_e633 / _e634);
            param_155 = (_e636 / 3.1415927f);
            let _e638 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_154), (&param_155));
            let _e640 = areaLobe;
            let _e641 = areaDensity;
            local_19 = (((_e630 / 3.1415927f) * _e638) * min((_e640 / max(_e641, 0.000000001f)), 1.5f));
        } else {
            local_19 = 0f;
        }
        let _e646 = local_19;
        areaInLobe = _e646;
        let _e647 = areaInLobe;
        let _e648 = areaFilled;
        let _e649 = areaRough;
        areaFilled = mix(_e647, _e648, _e649);
    }
    let _e651 = vh;
    schlick = pow((1f - _e651), 5f);
    let _e654 = keptSpecular;
    let _e655 = schlick;
    let _e660 = (*base_3);
    let _e661 = schlick;
    let _e664 = (*metallic_2);
    areaFresnel = mix(vec3((_e654 * (0.04f + (0.96f * _e655)))), mix(_e660, vec3<f32>(1f, 1f, 1f), vec3(_e661)), vec3(_e664));
    let _e667 = areaFresnel;
    let _e668 = (*highlight);
    let _e669 = areaFilled;
    let _e672 = (*solidAngle);
    return (_e667 * (((_e668 * _e669) * 3.1415927f) / max(_e672, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_20: f32;
    var local_21: f32;
    var smokeAfter: f32;
    var local_22: f32;

    let _e372 = (*at_8);
    (*at_8) = clamp(_e372, 0f, 8f);
    let _e374 = (*at_8);
    k_4 = min(i32(_e374), 7i);
    let _e377 = k_4;
    if (_e377 == 0i) {
        local_20 = 0f;
    } else {
        let _e379 = k_4;
        if (_e379 <= 4i) {
            let _e381 = k_4;
            let _e384 = (*smokeNear)[(_e381 - 1i)];
            local_21 = _e384;
        } else {
            let _e385 = k_4;
            let _e388 = (*smokeFar)[(_e385 - 5i)];
            local_21 = _e388;
        }
        let _e389 = local_21;
        local_20 = _e389;
    }
    let _e390 = local_20;
    before_2 = _e390;
    let _e391 = k_4;
    if (_e391 < 4i) {
        let _e393 = k_4;
        let _e395 = (*smokeNear)[_e393];
        local_22 = _e395;
    } else {
        let _e396 = k_4;
        let _e399 = (*smokeFar)[(_e396 - 4i)];
        local_22 = _e399;
    }
    let _e400 = local_22;
    smokeAfter = _e400;
    let _e401 = before_2;
    let _e402 = smokeAfter;
    let _e403 = (*at_8);
    let _e404 = k_4;
    return exp(-(mix(_e401, _e402, (_e403 - f32(_e404)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e364 = (*index_2);
    let _e366 = (*index_2);
    let _e370 = textureLoad(localLightDataTexture, vec2<i32>((_e364 & 255i), (_e366 >> u32(8i))), 0i);
    return _e370;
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
    var phi_2809_: bool;
    var phi_2828_: bool;

    let _e391 = unnamed_1.localLights[1i][3u];
    let _e393 = (*i_7);
    let _e397 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e391) + (3i * (_e393 - i32(_e397))));
    let _e402 = (*ray_1);
    let _e404 = smokeMore;
    param_156 = (_e404 + 1i);
    let _e406 = lightTexel_u0028_i1_u003b((&param_156));
    let _e409 = smokeMore;
    param_157 = (_e409 + 2i);
    let _e411 = lightTexel_u0028_i1_u003b((&param_157));
    at_9 = ((length(_e402) - _e406.w) * _e411.w);
    let _e414 = at_9;
    if (_e414 <= 0f) {
        return 1f;
    }
    let _e416 = (*ray_1);
    let _e418 = (*ray_1)[0u];
    let _e421 = (*ray_1)[1u];
    let _e425 = (*ray_1)[2u];
    o_1 = (_e416 / vec3(max(((abs(_e418) + abs(_e421)) + abs(_e425)), 0.000000001f)));
    let _e432 = o_1[2u];
    if (_e432 >= 0f) {
        let _e434 = o_1;
        local_23 = _e434.xy;
    } else {
        let _e436 = o_1;
        let _e442 = o_1[0u];
        let _e446 = o_1[1u];
        local_23 = ((vec2(1f) - abs(_e436.yx)) * vec2<f32>(select(-1f, 1f, (_e442 >= 0f)), select(-1f, 1f, (_e446 >= 0f))));
    }
    let _e451 = local_23;
    q_2 = _e451;
    let _e452 = q_2;
    uv_4 = ((((_e452 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e459 = uv_4;
    first_1 = floor(_e459);
    let _e461 = uv_4;
    let _e462 = first_1;
    f_4 = (_e461 - _e462);
    let _e467 = unnamed_1.smokeMap[3i][0u];
    let _e469 = (*smokeSlot);
    let _e482 = unnamed_1.smokeMap[3i][1u];
    let _e484 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e467) + (128i * (_e469 - (i32(floor((f32(_e469) / f32(2i)))) * 2i)))), (i32(_e482) + (64i * (_e484 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e489 = n_11;
        if (_e489 < 4i) {
            let _e491 = n_11;
            let _e493 = n_11;
            smokeStep = vec2<i32>((_e491 & 1i), (_e493 >> u32(1i)));
            let _e497 = first_1;
            let _e499 = smokeStep;
            texel_2 = (vec2<i32>(_e497) + _e499);
            let _e502 = smokeStep[0u];
            if (_e502 == 1i) {
                let _e505 = f_4[0u];
                local_24 = _e505;
            } else {
                let _e507 = f_4[0u];
                local_24 = (1f - _e507);
            }
            let _e509 = local_24;
            let _e511 = smokeStep[1u];
            if (_e511 == 1i) {
                let _e514 = f_4[1u];
                local_25 = _e514;
            } else {
                let _e516 = f_4[1u];
                local_25 = (1f - _e516);
            }
            let _e518 = local_25;
            share_1 = (_e509 * _e518);
            let _e521 = texel_2[0u];
            let _e522 = (_e521 < 0i);
            phi_2809_ = _e522;
            if !(_e522) {
                let _e525 = texel_2[0u];
                phi_2809_ = (_e525 > 63i);
            }
            let _e528 = phi_2809_;
            if _e528 {
                let _e530 = texel_2[0u];
                let _e533 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e530, 0i, 63i), (63i - _e533));
            }
            let _e537 = texel_2[1u];
            let _e538 = (_e537 < 0i);
            phi_2828_ = _e538;
            if !(_e538) {
                let _e541 = texel_2[1u];
                phi_2828_ = (_e541 > 63i);
            }
            let _e544 = phi_2828_;
            if _e544 {
                let _e546 = texel_2[0u];
                let _e549 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e546), clamp(_e549, 0i, 63i));
            }
            let _e552 = origin_1;
            let _e553 = texel_2;
            texel_2 = (_e552 + (clamp(_e553, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e557 = share_1;
            let _e558 = texel_2;
            let _e559 = textureLoad(localLightDataTexture, _e558, 0i);
            let _e561 = smokeNear_1;
            smokeNear_1 = (_e561 + (_e559 * _e557));
            let _e563 = share_1;
            let _e564 = texel_2;
            let _e566 = textureLoad(localLightDataTexture, (_e564 + vec2<i32>(1i, 0i)), 0i);
            let _e568 = smokeFar_1;
            smokeFar_1 = (_e568 + (_e566 * _e563));
            continue;
        } else {
            break;
        }
        continuing {
            let _e570 = n_11;
            n_11 = (_e570 + 1i);
        }
    }
    let _e572 = smokeNear_1;
    param_158 = _e572;
    let _e573 = smokeFar_1;
    param_159 = _e573;
    let _e574 = at_9;
    param_160 = _e574;
    let _e575 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_158), (&param_159), (&param_160));
    return _e575;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_26: f32;

    let _e365 = (*gap_3);
    if (_e365 <= 0f) {
        local_26 = 1f;
    } else {
        let _e367 = (*gap_3);
        let _e369 = lightDepth;
        local_26 = exp((-(_e367) / max(_e369, 0.000001f)));
    }
    let _e373 = local_26;
    return _e373;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e363 = lightDepth;
    return (_e363 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;

    let _e372 = unnamed_1.localLights[0i][0u];
    let _e375 = (*tile_1);
    at_10 = ((4i * i32(_e372)) + (4i * _e375));
    let _e378 = at_10;
    param_161 = _e378;
    let _e379 = lightTexel_u0028_i1_u003b((&param_161));
    let _e380 = at_10;
    param_162 = (_e380 + 1i);
    let _e382 = lightTexel_u0028_i1_u003b((&param_162));
    let _e383 = at_10;
    param_163 = (_e383 + 2i);
    let _e385 = lightTexel_u0028_i1_u003b((&param_163));
    let _e386 = at_10;
    param_164 = (_e386 + 3i);
    let _e388 = lightTexel_u0028_i1_u003b((&param_164));
    return mat4x4<f32>(vec4<f32>(_e379.x, _e379.y, _e379.z, _e379.w), vec4<f32>(_e382.x, _e382.y, _e382.z, _e382.w), vec4<f32>(_e385.x, _e385.y, _e385.z, _e385.w), vec4<f32>(_e388.x, _e388.y, _e388.z, _e388.w));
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
    var phi_4377_: bool;
    var phi_4388_: bool;

    let _e412 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e412));
    let _e416 = size_4[0u];
    tile_2 = vec2((_e416 / 6f));
    let _e419 = (*setting);
    slot = (i32(_e419) - 1i);
    let _e423 = size_4[1u];
    let _e425 = tile_2[1u];
    rows = i32(((_e423 / _e425) + 0.5f));
    let _e429 = (*distanceToLight);
    let _e432 = tile_2[0u];
    footprint = ((2f * _e429) / _e432);
    let _e434 = (*shadowSpread);
    let _e435 = footprint;
    footprint = (_e435 * _e434);
    let _e437 = surfaceNormal;
    param_165 = _e437;
    param_166 = vec3<f32>(0f, 1f, 0f);
    let _e438 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    normal = _e438;
    let _e439 = normal;
    let _e440 = (*l_1);
    nl_1 = dot(_e439, _e440);
    let _e442 = nl_1;
    if (_e442 < 0f) {
        let _e444 = normal;
        normal = -(_e444);
    }
    let _e446 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e446 > 1f));
    let _e449 = world;
    let _e450 = shadowOffset;
    let _e452 = footprint;
    let _e453 = normal;
    let _e454 = nl_1;
    let _e455 = nl_1;
    let _e461 = towardLight;
    let _e462 = (*l_1);
    receiver = ((_e449 + _e450) + (((_e453 * sqrt(max(0f, (1f - (_e454 * _e455))))) + (_e462 * _e461)) * _e452));
    let _e467 = (*spot_2);
    if _e467 {
        local_27 = 0i;
    } else {
        let _e468 = receiver;
        let _e469 = (*position);
        param_167 = (_e468 - _e469);
        let _e471 = pointFace_u0028_vf3_u003b((&param_167));
        local_27 = _e471;
    }
    let _e472 = local_27;
    face_3 = _e472;
    let _e473 = slot;
    let _e474 = rows;
    let _e476 = face_3;
    let _e478 = slot;
    let _e479 = rows;
    cell_2 = vec2<i32>(((_e473 / _e474) + _e476), (_e478 - (i32(floor((f32(_e478) / f32(_e479)))) * _e479)));
    let _e489 = cell_2[1u];
    let _e492 = cell_2[0u];
    param_168 = ((6i * _e489) + _e492);
    let _e494 = localShadowMatrix_u0028_i1_u003b((&param_168));
    let _e495 = receiver;
    clip_3 = (_e494 * vec4<f32>(_e495.x, _e495.y, _e495.z, 1f));
    let _e502 = clip_3[3u];
    if (_e502 <= 0f) {
        return 1f;
    }
    let _e504 = clip_3;
    let _e507 = clip_3[3u];
    p_5 = (_e504.xyz / vec3(_e507));
    let _e511 = p_5[2u];
    let _e512 = (_e511 < 0f);
    phi_4377_ = _e512;
    if !(_e512) {
        let _e515 = p_5[2u];
        phi_4377_ = (_e515 > 1f);
    }
    let _e518 = phi_4377_;
    phi_4388_ = _e518;
    if !(_e518) {
        let _e520 = p_5;
        phi_4388_ = any((abs(_e520.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e526 = phi_4388_;
    if _e526 {
        return 1f;
    }
    let _e527 = p_5;
    uv_5 = ((_e527.xy * 0.5f) + vec2(0.5f));
    let _e533 = uv_5[1u];
    uv_5[1u] = (1f - _e533);
    let _e536 = uv_5;
    let _e537 = tile_2;
    texel_3 = ((_e536 * _e537) - vec2(0.5f));
    let _e541 = texel_3;
    first_2 = (floor(_e541) + vec2(0.5f));
    let _e545 = tile_2;
    let _e546 = cell_2;
    origin_2 = (_e545 * vec2<f32>(_e546));
    let _e549 = origin_2;
    let _e550 = first_2;
    let _e551 = tile_2;
    let _e556 = size_4;
    lo_4 = ((_e549 + clamp(_e550, vec2<f32>(0.5f, 0.5f), (_e551 - vec2(0.5f)))) / _e556);
    let _e558 = origin_2;
    let _e559 = first_2;
    let _e562 = tile_2;
    let _e567 = size_4;
    hi_4 = ((_e558 + clamp((_e559 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e562 - vec2(0.5f)))) / _e567);
    let _e569 = texel_3;
    f_5 = fract(_e569);
    let _e572 = p_5[2u];
    z = (_e572 - 0.0000005f);
    let _e574 = lo_4;
    let _e575 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e574, 0f);
    let _e578 = hi_4[0u];
    let _e580 = lo_4[1u];
    let _e582 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e578, _e580), 0f);
    let _e585 = lo_4[0u];
    let _e587 = hi_4[1u];
    let _e589 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e585, _e587), 0f);
    let _e591 = hi_4;
    let _e592 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e591, 0f);
    storedDepth = vec4<f32>(_e575.x, _e582.x, _e589.x, _e592.x);
    let _e595 = entersSurface_u0028_();
    lightEnters = _e595;
    let _e596 = lightEnters;
    if _e596 {
        let _e598 = cell_2[1u];
        let _e601 = cell_2[0u];
        param_169 = ((6i * _e598) + _e601);
        let _e603 = localShadowMatrix_u0028_i1_u003b((&param_169));
        m = _e603;
        let _e606 = m[0][2u];
        let _e609 = m[1][2u];
        let _e612 = m[2][2u];
        alongZ = vec3<f32>(_e606, _e609, _e612);
        let _e616 = m[0][3u];
        let _e619 = m[1][3u];
        let _e622 = m[2][3u];
        alongW = vec3<f32>(_e616, _e619, _e622);
        let _e624 = alongZ;
        let _e625 = alongW;
        let _e627 = alongW;
        let _e628 = alongW;
        slope = (dot(_e624, _e625) / dot(_e627, _e628));
        let _e633 = m[3][2u];
        let _e634 = slope;
        let _e637 = m[3][3u];
        start_2 = (_e633 - (_e634 * _e637));
        let _e641 = clip_3[3u];
        let _e642 = start_2;
        let _e643 = storedDepth;
        let _e644 = slope;
        gap_4 = (vec4(_e641) - (vec4(_e642) / min((_e643 - vec4(_e644)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e653 = gap_4[0u];
        param_170 = _e653;
        let _e654 = pastOccluder_u0028_f1_u003b((&param_170));
        a_4 = _e654;
        let _e656 = gap_4[1u];
        param_171 = _e656;
        let _e657 = pastOccluder_u0028_f1_u003b((&param_171));
        b_3 = _e657;
        let _e659 = gap_4[2u];
        param_172 = _e659;
        let _e660 = pastOccluder_u0028_f1_u003b((&param_172));
        c_7 = _e660;
        let _e662 = gap_4[3u];
        param_173 = _e662;
        let _e663 = pastOccluder_u0028_f1_u003b((&param_173));
        d_9 = _e663;
    } else {
        let _e664 = z;
        let _e666 = storedDepth[0u];
        a_4 = step(_e664, _e666);
        let _e668 = z;
        let _e670 = storedDepth[1u];
        b_3 = step(_e668, _e670);
        let _e672 = z;
        let _e674 = storedDepth[2u];
        c_7 = step(_e672, _e674);
        let _e676 = z;
        let _e678 = storedDepth[3u];
        d_9 = step(_e676, _e678);
    }
    let _e680 = a_4;
    let _e681 = b_3;
    let _e683 = f_5[0u];
    let _e685 = c_7;
    let _e686 = d_9;
    let _e688 = f_5[0u];
    let _e691 = f_5[1u];
    let _e693 = (*setting);
    return mix(mix(mix(_e680, _e681, _e683), mix(_e685, _e686, _e688), _e691), 1f, fract(_e693));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, a2_1: ptr<function, f32>, highlight_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var f_6: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_28: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e385 = (*v_6);
    let _e386 = (*l_2);
    param_174 = (_e385 + _e386);
    let _e388 = (*n_12);
    param_175 = _e388;
    let _e389 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    h_4 = _e389;
    let _e390 = (*n_12);
    let _e391 = (*l_2);
    nl_2 = clamp(dot(_e390, _e391), 0f, 1f);
    let _e394 = (*n_12);
    let _e395 = (*v_6);
    nv_2 = clamp(dot(_e394, _e395), 0f, 1f);
    let _e398 = (*n_12);
    let _e399 = h_4;
    nh_1 = clamp(dot(_e398, _e399), 0f, 1f);
    let _e402 = (*v_6);
    let _e403 = h_4;
    vh_1 = clamp(dot(_e402, _e403), 0f, 1f);
    let _e406 = nh_1;
    let _e407 = nh_1;
    let _e410 = (*a2_1);
    let _e411 = nh_1;
    let _e413 = nh_1;
    f_6 = ((1f - (_e406 * _e407)) + ((_e410 * _e411) * _e413));
    let _e416 = (*a2_1);
    let _e417 = f_6;
    let _e419 = f_6;
    distribution = (_e416 / ((3.1415927f * _e417) * _e419));
    let _e422 = nl_2;
    let _e423 = nv_2;
    let _e424 = nv_2;
    let _e426 = (*a2_1);
    let _e429 = (*a2_1);
    let _e433 = nv_2;
    let _e434 = nl_2;
    let _e435 = nl_2;
    let _e437 = (*a2_1);
    let _e440 = (*a2_1);
    smith_1 = ((_e422 * sqrt((((_e423 * _e424) * (1f - _e426)) + _e429))) + (_e433 * sqrt((((_e434 * _e435) * (1f - _e437)) + _e440))));
    let _e445 = smith_1;
    if (_e445 > 0f) {
        let _e447 = (*highlight_1);
        let _e448 = distribution;
        let _e450 = smith_1;
        local_28 = ((_e447 * _e448) * (0.5f / _e450));
    } else {
        local_28 = 0f;
    }
    let _e453 = local_28;
    specular = _e453;
    let _e454 = vh_1;
    schlick_1 = pow((1f - _e454), 5f);
    let _e457 = (*base_4);
    let _e460 = specular;
    let _e462 = keptSpecular;
    let _e463 = schlick_1;
    dielectric = mix((_e457 / vec3(3.1415927f)), vec3(_e460), vec3((_e462 * (0.04f + (0.96f * _e463)))));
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

    let _e367 = (*scatter)[0u];
    let _e369 = (*scatter)[1u];
    let _e371 = (*scatter)[2u];
    mostScatter = max(_e367, max(_e369, _e371));
    let _e374 = (*shadow_1);
    let _e377 = mostScatter;
    let _e378 = (*scatter);
    return pow(vec3(max(_e374, 0.00001f)), clamp((vec3(_e377) / max(_e378, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, a2_2: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_13: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> vec3<f32> {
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

    let _e385 = (*v_7);
    let _e386 = (*l_3);
    param_176 = (_e385 + _e386);
    let _e388 = (*n_13);
    param_177 = _e388;
    let _e389 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    h_5 = _e389;
    let _e390 = (*n_13);
    let _e391 = (*l_3);
    let _e394 = (*smoothNormal);
    let _e395 = (*l_3);
    let _e398 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e390, _e391)), vec3(dot(_e394, _e395)), min((_e398 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e402 = facing_1;
    let _e403 = (*scatter_1);
    let _e405 = (*scatter_1);
    wrapLight = clamp(((_e402 + _e403) / (vec3(1f) + _e405)), vec3(0f), vec3(1f));
    let _e412 = wrapLight;
    let _e414 = (*scatter_1);
    let _e418 = (*scatter_1);
    let _e422 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e412, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e414)) * (vec3(2f) + _e418)) / (vec3(2f) + (_e422 * 2f)));
    let _e427 = keptSpecular;
    let _e428 = (*v_7);
    let _e429 = h_5;
    fresnel = (_e427 * (0.04f + (0.96f * pow((1f - clamp(dot(_e428, _e429), 0f, 1f)), 5f))));
    let _e437 = (*base_5);
    let _e438 = fresnel;
    let _e441 = wrapDiffuse;
    param_178 = vec3<f32>(0f, 0f, 0f);
    param_179 = 0f;
    let _e443 = (*a2_2);
    param_180 = _e443;
    let _e444 = (*highlight_2);
    param_181 = _e444;
    let _e445 = (*n_13);
    param_182 = _e445;
    let _e446 = (*v_7);
    param_183 = _e446;
    let _e447 = (*l_3);
    param_184 = _e447;
    let _e448 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
    return (((_e437 * (1f - _e438)) * _e441) + _e448);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e365 = (*width_1);
    let _e367 = (*offset);
    let _e369 = (*offset);
    let _e371 = (*width_1);
    let _e372 = (*width_1);
    return ((0.3989423f / _e365) * exp((((-0.5f * _e367) * _e369) / (_e371 * _e372))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_3: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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

    let _e399 = keptSpecular;
    let _e400 = (*highlight_3);
    (*highlight_3) = (_e400 * _e399);
    let _e402 = (*t_2);
    let _e403 = (*l_4);
    sinL = clamp(dot(_e402, _e403), -1f, 1f);
    let _e406 = (*t_2);
    let _e407 = (*v_8);
    sinV = clamp(dot(_e406, _e407), -1f, 1f);
    let _e410 = sinV;
    let _e412 = sinL;
    cosD = cos((0.5f * abs((asin(_e410) - asin(_e412)))));
    let _e418 = (*l_4);
    let _e419 = sinL;
    let _e420 = (*t_2);
    lAcross = (_e418 - (_e420 * _e419));
    let _e423 = (*v_8);
    let _e424 = sinV;
    let _e425 = (*t_2);
    vAcross = (_e423 - (_e425 * _e424));
    let _e428 = lAcross;
    let _e429 = vAcross;
    let _e431 = lAcross;
    let _e432 = lAcross;
    let _e434 = vAcross;
    let _e435 = vAcross;
    cosPhi = (dot(_e428, _e429) * inverseSqrt(((dot(_e431, _e432) * dot(_e434, _e435)) + 0.000001f)));
    let _e441 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e441)), 0f, 1f));
    let _e446 = (*roughness_6);
    let _e447 = (*roughness_6);
    width_2 = max((_e446 * _e447), 0.03f);
    let _e452 = unnamed.drawFiber[1u];
    scaleLean = _e452;
    let _e453 = sinL;
    let _e454 = sinV;
    sinSum = (_e453 + _e454);
    let _e456 = (*v_8);
    let _e457 = (*l_4);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e456, _e457))), 0f, 1f))), 5f);
    let _e465 = (*base_6);
    hairPigment = clamp(_e465, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e467 = (*highlight_3);
    let _e468 = sinSum;
    let _e469 = scaleLean;
    let _e472 = width_2;
    param_185 = _e472;
    param_186 = (_e468 + (2f * _e469));
    let _e473 = strandLobe_u0028_f1_u003b_f1_u003b((&param_185), (&param_186));
    let _e476 = cosHalf;
    let _e478 = grazeWeight;
    light_8 = vec3(((((_e467 * _e473) * 0.25f) * _e476) * (0.0465f + (0.9535f * _e478))));
    let _e483 = cosD;
    let _e485 = cosD;
    bentIndex = ((1.19f / _e483) + (0.36f * _e485));
    let _e488 = cosPhi;
    let _e491 = bentIndex;
    let _e494 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e488)) / _e491)) * _e494);
    let _e496 = cosD;
    let _e497 = h_6;
    let _e498 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e496 * sqrt(clamp((1f - (_e497 * _e498)), 0f, 1f)))), 5f))));
    let _e509 = hairPigment;
    let _e510 = h_6;
    let _e511 = h_6;
    let _e513 = bentIndex;
    let _e514 = bentIndex;
    let _e521 = cosD;
    passOnce = pow(_e509, vec3(((0.5f * sqrt(clamp((1f - ((_e510 * _e511) / (_e513 * _e514))), 0f, 1f))) / _e521)));
    let _e527 = unnamed.drawFiber[0u];
    let _e528 = width_2;
    let _e530 = sinSum;
    let _e531 = scaleLean;
    param_187 = (0.5f * _e528);
    param_188 = (_e530 - _e531);
    let _e533 = strandLobe_u0028_f1_u003b_f1_u003b((&param_187), (&param_188));
    let _e535 = cosPhi;
    let _e540 = passIn;
    let _e542 = passIn;
    let _e544 = passOnce;
    let _e546 = light_8;
    light_8 = (_e546 + (_e544 * ((((_e527 * _e533) * exp(((-3.65f * _e535) - 3.98f))) * _e540) * _e542)));
    let _e548 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e548)), 5f))));
    let _e555 = (*highlight_3);
    let _e556 = width_2;
    let _e558 = sinSum;
    let _e559 = scaleLean;
    param_189 = (2f * _e556);
    param_190 = (_e558 - (4f * _e559));
    let _e562 = strandLobe_u0028_f1_u003b_f1_u003b((&param_189), (&param_190));
    let _e564 = cosPhi;
    let _e569 = edge_3;
    let _e571 = edge_3;
    let _e573 = edge_3;
    let _e576 = hairPigment;
    let _e577 = cosD;
    let _e582 = light_8;
    light_8 = (_e582 + (pow(_e576, vec3((0.8f / _e577))) * (((((_e555 * _e562) * exp(((17f * _e564) - 16.78f))) * _e569) * _e571) * (1f - _e573))));
    let _e584 = vAcross;
    param_191 = _e584;
    let _e585 = (*v_8);
    param_192 = _e585;
    let _e586 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_191), (&param_192));
    facing_2 = _e586;
    let _e587 = facing_2;
    let _e588 = (*l_4);
    wrapLight_1 = clamp(((dot(_e587, _e588) + 1f) * 0.25f), 0f, 1f);
    let _e593 = hairPigment;
    pigmentLuma = max(dot(_e593, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e596 = hairPigment;
    let _e598 = wrapLight_1;
    let _e602 = hairPigment;
    let _e603 = pigmentLuma;
    let _e606 = (*shadow_2);
    let _e611 = light_8;
    light_8 = (_e611 + (((sqrt(_e596) * _e598) / vec3(3.1415927f)) * pow((_e602 / vec3(_e603)), vec3((1f - _e606)))));
    let _e613 = light_8;
    return (max(_e613, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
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

    let _e460 = (*i_8);
    let _e463 = unnamed_1.cascadeTexels[_e460];
    texel_4 = _e463;
    let _e466 = unnamed_1.cascadeView[3u];
    count_4 = _e466;
    let _e467 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e467).y);
    let _e473 = unnamed_1.cascadeSettings[1u];
    let _e474 = texel_4;
    let _e475 = size_5;
    let _e478 = size_5;
    radius = max((_e473 / (_e474 * _e475)), (1.5f / _e478));
    let _e481 = (*i_8);
    let _e484 = unnamed_1.cascadeMatrices[_e481];
    m_1 = _e484;
    let _e485 = m_1;
    let _e486 = (*p_6);
    let _e487 = (*n_14);
    let _e488 = texel_4;
    let _e491 = (_e486 + (_e487 * (1.4f * _e488)));
    c_8 = (_e485 * vec4<f32>(_e491.x, _e491.y, _e491.z, 1f));
    let _e497 = m_1;
    let _e498 = (*dpdx_);
    ex = (_e497 * vec4<f32>(_e498.x, _e498.y, _e498.z, 0f)).xyz;
    let _e505 = m_1;
    let _e506 = (*dpdy_);
    ey = (_e505 * vec4<f32>(_e506.x, _e506.y, _e506.z, 0f)).xyz;
    let _e513 = ex;
    ux = (_e513.xy * 0.5f);
    let _e516 = ey;
    uy = (_e516.xy * 0.5f);
    let _e519 = c_8;
    uv_6 = ((_e519.xy * 0.5f) + vec2(0.5f));
    let _e525 = uv_6[1u];
    uv_6[1u] = (1f - _e525);
    let _e529 = ux[1u];
    ux[1u] = -(_e529);
    let _e533 = uy[1u];
    uy[1u] = -(_e533);
    let _e537 = ux[0u];
    let _e539 = uy[1u];
    let _e542 = ux[1u];
    let _e544 = uy[0u];
    det = ((_e537 * _e539) - (_e542 * _e544));
    let _e547 = det;
    if (abs(_e547) > 0.00000000000001f) {
        let _e551 = ex[2u];
        let _e553 = uy[1u];
        let _e556 = ey[2u];
        let _e558 = ux[1u];
        let _e562 = ey[2u];
        let _e564 = ux[0u];
        let _e567 = ex[2u];
        let _e569 = uy[0u];
        let _e573 = det;
        local_29 = (vec2<f32>(((_e551 * _e553) - (_e556 * _e558)), ((_e562 * _e564) - (_e567 * _e569))) / vec2(_e573));
    } else {
        local_29 = vec2<f32>(0f, 0f);
    }
    let _e576 = local_29;
    slope_1 = _e576;
    let _e577 = radius;
    let _e579 = texel_4;
    let _e581 = size_5;
    let _e583 = (*i_8);
    let _e586 = unnamed_1.cascadeDepths[_e583];
    limit_1 = ((((4f * _e577) * _e579) * _e581) / _e586);
    let _e589 = c_8[2u];
    let _e590 = texel_4;
    let _e592 = (*i_8);
    let _e595 = unnamed_1.cascadeDepths[_e592];
    let _e598 = slope_1;
    let _e600 = size_5;
    let _e602 = limit_1;
    z_1 = ((_e589 - ((0.6f * _e590) / _e595)) - min((length(_e598) / _e600), _e602));
    let _e605 = size_5;
    lo_5 = vec2((0.5f / _e605));
    let _e608 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e608);
    v_9 = 0f;
    let _e610 = entersSurface_u0028_();
    lightEnters_1 = _e610;
    let _e611 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e611);
    let _e613 = uv_6;
    let _e614 = offset_1;
    let _e616 = lo_5;
    let _e617 = hi_5;
    q_3 = clamp((_e613 + _e614), _e616, _e617);
    let _e619 = z_1;
    let _e620 = slope_1;
    let _e621 = offset_1;
    let _e623 = limit_1;
    let _e625 = limit_1;
    plane = (_e619 + clamp(dot(_e620, _e621), -(_e623), _e625));
    let _e628 = (*i_8);
    let _e631 = q_3[0u];
    let _e633 = count_4;
    let _e636 = q_3[1u];
    let _e638 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e628) + _e631) / _e633), _e636), 0f);
    d_10 = _e638.x;
    let _e640 = lightEnters_1;
    if _e640 {
        let _e641 = plane;
        let _e642 = d_10;
        let _e644 = (*i_8);
        let _e647 = unnamed_1.cascadeDepths[_e644];
        param_193 = ((_e641 - _e642) * _e647);
        let _e649 = pastOccluder_u0028_f1_u003b((&param_193));
        local_30 = _e649;
    } else {
        let _e650 = plane;
        let _e651 = d_10;
        local_30 = step(_e650, _e651);
    }
    let _e653 = local_30;
    let _e654 = v_9;
    v_9 = (_e654 + _e653);
    let _e656 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e656);
    let _e658 = uv_6;
    let _e659 = offset_2;
    let _e661 = lo_5;
    let _e662 = hi_5;
    q_4 = clamp((_e658 + _e659), _e661, _e662);
    let _e664 = z_1;
    let _e665 = slope_1;
    let _e666 = offset_2;
    let _e668 = limit_1;
    let _e670 = limit_1;
    plane_1 = (_e664 + clamp(dot(_e665, _e666), -(_e668), _e670));
    let _e673 = (*i_8);
    let _e676 = q_4[0u];
    let _e678 = count_4;
    let _e681 = q_4[1u];
    let _e683 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e673) + _e676) / _e678), _e681), 0f);
    d_11 = _e683.x;
    let _e685 = lightEnters_1;
    if _e685 {
        let _e686 = plane_1;
        let _e687 = d_11;
        let _e689 = (*i_8);
        let _e692 = unnamed_1.cascadeDepths[_e689];
        param_194 = ((_e686 - _e687) * _e692);
        let _e694 = pastOccluder_u0028_f1_u003b((&param_194));
        local_31 = _e694;
    } else {
        let _e695 = plane_1;
        let _e696 = d_11;
        local_31 = step(_e695, _e696);
    }
    let _e698 = local_31;
    let _e699 = v_9;
    v_9 = (_e699 + _e698);
    let _e701 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e701);
    let _e703 = uv_6;
    let _e704 = offset_3;
    let _e706 = lo_5;
    let _e707 = hi_5;
    q_5 = clamp((_e703 + _e704), _e706, _e707);
    let _e709 = z_1;
    let _e710 = slope_1;
    let _e711 = offset_3;
    let _e713 = limit_1;
    let _e715 = limit_1;
    plane_2 = (_e709 + clamp(dot(_e710, _e711), -(_e713), _e715));
    let _e718 = (*i_8);
    let _e721 = q_5[0u];
    let _e723 = count_4;
    let _e726 = q_5[1u];
    let _e728 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e718) + _e721) / _e723), _e726), 0f);
    d_12 = _e728.x;
    let _e730 = lightEnters_1;
    if _e730 {
        let _e731 = plane_2;
        let _e732 = d_12;
        let _e734 = (*i_8);
        let _e737 = unnamed_1.cascadeDepths[_e734];
        param_195 = ((_e731 - _e732) * _e737);
        let _e739 = pastOccluder_u0028_f1_u003b((&param_195));
        local_32 = _e739;
    } else {
        let _e740 = plane_2;
        let _e741 = d_12;
        local_32 = step(_e740, _e741);
    }
    let _e743 = local_32;
    let _e744 = v_9;
    v_9 = (_e744 + _e743);
    let _e746 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e746);
    let _e748 = uv_6;
    let _e749 = offset_4;
    let _e751 = lo_5;
    let _e752 = hi_5;
    q_6 = clamp((_e748 + _e749), _e751, _e752);
    let _e754 = z_1;
    let _e755 = slope_1;
    let _e756 = offset_4;
    let _e758 = limit_1;
    let _e760 = limit_1;
    plane_3 = (_e754 + clamp(dot(_e755, _e756), -(_e758), _e760));
    let _e763 = (*i_8);
    let _e766 = q_6[0u];
    let _e768 = count_4;
    let _e771 = q_6[1u];
    let _e773 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e763) + _e766) / _e768), _e771), 0f);
    d_13 = _e773.x;
    let _e775 = lightEnters_1;
    if _e775 {
        let _e776 = plane_3;
        let _e777 = d_13;
        let _e779 = (*i_8);
        let _e782 = unnamed_1.cascadeDepths[_e779];
        param_196 = ((_e776 - _e777) * _e782);
        let _e784 = pastOccluder_u0028_f1_u003b((&param_196));
        local_33 = _e784;
    } else {
        let _e785 = plane_3;
        let _e786 = d_13;
        local_33 = step(_e785, _e786);
    }
    let _e788 = local_33;
    let _e789 = v_9;
    v_9 = (_e789 + _e788);
    let _e791 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e791);
    let _e793 = uv_6;
    let _e794 = offset_5;
    let _e796 = lo_5;
    let _e797 = hi_5;
    q_7 = clamp((_e793 + _e794), _e796, _e797);
    let _e799 = z_1;
    let _e800 = slope_1;
    let _e801 = offset_5;
    let _e803 = limit_1;
    let _e805 = limit_1;
    plane_4 = (_e799 + clamp(dot(_e800, _e801), -(_e803), _e805));
    let _e808 = (*i_8);
    let _e811 = q_7[0u];
    let _e813 = count_4;
    let _e816 = q_7[1u];
    let _e818 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e808) + _e811) / _e813), _e816), 0f);
    d_14 = _e818.x;
    let _e820 = lightEnters_1;
    if _e820 {
        let _e821 = plane_4;
        let _e822 = d_14;
        let _e824 = (*i_8);
        let _e827 = unnamed_1.cascadeDepths[_e824];
        param_197 = ((_e821 - _e822) * _e827);
        let _e829 = pastOccluder_u0028_f1_u003b((&param_197));
        local_34 = _e829;
    } else {
        let _e830 = plane_4;
        let _e831 = d_14;
        local_34 = step(_e830, _e831);
    }
    let _e833 = local_34;
    let _e834 = v_9;
    v_9 = (_e834 + _e833);
    let _e836 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e836);
    let _e838 = uv_6;
    let _e839 = offset_6;
    let _e841 = lo_5;
    let _e842 = hi_5;
    q_8 = clamp((_e838 + _e839), _e841, _e842);
    let _e844 = z_1;
    let _e845 = slope_1;
    let _e846 = offset_6;
    let _e848 = limit_1;
    let _e850 = limit_1;
    plane_5 = (_e844 + clamp(dot(_e845, _e846), -(_e848), _e850));
    let _e853 = (*i_8);
    let _e856 = q_8[0u];
    let _e858 = count_4;
    let _e861 = q_8[1u];
    let _e863 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e853) + _e856) / _e858), _e861), 0f);
    d_15 = _e863.x;
    let _e865 = lightEnters_1;
    if _e865 {
        let _e866 = plane_5;
        let _e867 = d_15;
        let _e869 = (*i_8);
        let _e872 = unnamed_1.cascadeDepths[_e869];
        param_198 = ((_e866 - _e867) * _e872);
        let _e874 = pastOccluder_u0028_f1_u003b((&param_198));
        local_35 = _e874;
    } else {
        let _e875 = plane_5;
        let _e876 = d_15;
        local_35 = step(_e875, _e876);
    }
    let _e878 = local_35;
    let _e879 = v_9;
    v_9 = (_e879 + _e878);
    let _e881 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e881);
    let _e883 = uv_6;
    let _e884 = offset_7;
    let _e886 = lo_5;
    let _e887 = hi_5;
    q_9 = clamp((_e883 + _e884), _e886, _e887);
    let _e889 = z_1;
    let _e890 = slope_1;
    let _e891 = offset_7;
    let _e893 = limit_1;
    let _e895 = limit_1;
    plane_6 = (_e889 + clamp(dot(_e890, _e891), -(_e893), _e895));
    let _e898 = (*i_8);
    let _e901 = q_9[0u];
    let _e903 = count_4;
    let _e906 = q_9[1u];
    let _e908 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e898) + _e901) / _e903), _e906), 0f);
    d_16 = _e908.x;
    let _e910 = lightEnters_1;
    if _e910 {
        let _e911 = plane_6;
        let _e912 = d_16;
        let _e914 = (*i_8);
        let _e917 = unnamed_1.cascadeDepths[_e914];
        param_199 = ((_e911 - _e912) * _e917);
        let _e919 = pastOccluder_u0028_f1_u003b((&param_199));
        local_36 = _e919;
    } else {
        let _e920 = plane_6;
        let _e921 = d_16;
        local_36 = step(_e920, _e921);
    }
    let _e923 = local_36;
    let _e924 = v_9;
    v_9 = (_e924 + _e923);
    let _e926 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e926);
    let _e928 = uv_6;
    let _e929 = offset_8;
    let _e931 = lo_5;
    let _e932 = hi_5;
    q_10 = clamp((_e928 + _e929), _e931, _e932);
    let _e934 = z_1;
    let _e935 = slope_1;
    let _e936 = offset_8;
    let _e938 = limit_1;
    let _e940 = limit_1;
    plane_7 = (_e934 + clamp(dot(_e935, _e936), -(_e938), _e940));
    let _e943 = (*i_8);
    let _e946 = q_10[0u];
    let _e948 = count_4;
    let _e951 = q_10[1u];
    let _e953 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e943) + _e946) / _e948), _e951), 0f);
    d_17 = _e953.x;
    let _e955 = lightEnters_1;
    if _e955 {
        let _e956 = plane_7;
        let _e957 = d_17;
        let _e959 = (*i_8);
        let _e962 = unnamed_1.cascadeDepths[_e959];
        param_200 = ((_e956 - _e957) * _e962);
        let _e964 = pastOccluder_u0028_f1_u003b((&param_200));
        local_37 = _e964;
    } else {
        let _e965 = plane_7;
        let _e966 = d_17;
        local_37 = step(_e965, _e966);
    }
    let _e968 = local_37;
    let _e969 = v_9;
    v_9 = (_e969 + _e968);
    let _e971 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e971);
    let _e973 = uv_6;
    let _e974 = offset_9;
    let _e976 = lo_5;
    let _e977 = hi_5;
    q_11 = clamp((_e973 + _e974), _e976, _e977);
    let _e979 = z_1;
    let _e980 = slope_1;
    let _e981 = offset_9;
    let _e983 = limit_1;
    let _e985 = limit_1;
    plane_8 = (_e979 + clamp(dot(_e980, _e981), -(_e983), _e985));
    let _e988 = (*i_8);
    let _e991 = q_11[0u];
    let _e993 = count_4;
    let _e996 = q_11[1u];
    let _e998 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e988) + _e991) / _e993), _e996), 0f);
    d_18 = _e998.x;
    let _e1000 = lightEnters_1;
    if _e1000 {
        let _e1001 = plane_8;
        let _e1002 = d_18;
        let _e1004 = (*i_8);
        let _e1007 = unnamed_1.cascadeDepths[_e1004];
        param_201 = ((_e1001 - _e1002) * _e1007);
        let _e1009 = pastOccluder_u0028_f1_u003b((&param_201));
        local_38 = _e1009;
    } else {
        let _e1010 = plane_8;
        let _e1011 = d_18;
        local_38 = step(_e1010, _e1011);
    }
    let _e1013 = local_38;
    let _e1014 = v_9;
    v_9 = (_e1014 + _e1013);
    let _e1016 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1016);
    let _e1018 = uv_6;
    let _e1019 = offset_10;
    let _e1021 = lo_5;
    let _e1022 = hi_5;
    q_12 = clamp((_e1018 + _e1019), _e1021, _e1022);
    let _e1024 = z_1;
    let _e1025 = slope_1;
    let _e1026 = offset_10;
    let _e1028 = limit_1;
    let _e1030 = limit_1;
    plane_9 = (_e1024 + clamp(dot(_e1025, _e1026), -(_e1028), _e1030));
    let _e1033 = (*i_8);
    let _e1036 = q_12[0u];
    let _e1038 = count_4;
    let _e1041 = q_12[1u];
    let _e1043 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1033) + _e1036) / _e1038), _e1041), 0f);
    d_19 = _e1043.x;
    let _e1045 = lightEnters_1;
    if _e1045 {
        let _e1046 = plane_9;
        let _e1047 = d_19;
        let _e1049 = (*i_8);
        let _e1052 = unnamed_1.cascadeDepths[_e1049];
        param_202 = ((_e1046 - _e1047) * _e1052);
        let _e1054 = pastOccluder_u0028_f1_u003b((&param_202));
        local_39 = _e1054;
    } else {
        let _e1055 = plane_9;
        let _e1056 = d_19;
        local_39 = step(_e1055, _e1056);
    }
    let _e1058 = local_39;
    let _e1059 = v_9;
    v_9 = (_e1059 + _e1058);
    let _e1061 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1061);
    let _e1063 = uv_6;
    let _e1064 = offset_11;
    let _e1066 = lo_5;
    let _e1067 = hi_5;
    q_13 = clamp((_e1063 + _e1064), _e1066, _e1067);
    let _e1069 = z_1;
    let _e1070 = slope_1;
    let _e1071 = offset_11;
    let _e1073 = limit_1;
    let _e1075 = limit_1;
    plane_10 = (_e1069 + clamp(dot(_e1070, _e1071), -(_e1073), _e1075));
    let _e1078 = (*i_8);
    let _e1081 = q_13[0u];
    let _e1083 = count_4;
    let _e1086 = q_13[1u];
    let _e1088 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1078) + _e1081) / _e1083), _e1086), 0f);
    d_20 = _e1088.x;
    let _e1090 = lightEnters_1;
    if _e1090 {
        let _e1091 = plane_10;
        let _e1092 = d_20;
        let _e1094 = (*i_8);
        let _e1097 = unnamed_1.cascadeDepths[_e1094];
        param_203 = ((_e1091 - _e1092) * _e1097);
        let _e1099 = pastOccluder_u0028_f1_u003b((&param_203));
        local_40 = _e1099;
    } else {
        let _e1100 = plane_10;
        let _e1101 = d_20;
        local_40 = step(_e1100, _e1101);
    }
    let _e1103 = local_40;
    let _e1104 = v_9;
    v_9 = (_e1104 + _e1103);
    let _e1106 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1106);
    let _e1108 = uv_6;
    let _e1109 = offset_12;
    let _e1111 = lo_5;
    let _e1112 = hi_5;
    q_14 = clamp((_e1108 + _e1109), _e1111, _e1112);
    let _e1114 = z_1;
    let _e1115 = slope_1;
    let _e1116 = offset_12;
    let _e1118 = limit_1;
    let _e1120 = limit_1;
    plane_11 = (_e1114 + clamp(dot(_e1115, _e1116), -(_e1118), _e1120));
    let _e1123 = (*i_8);
    let _e1126 = q_14[0u];
    let _e1128 = count_4;
    let _e1131 = q_14[1u];
    let _e1133 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1123) + _e1126) / _e1128), _e1131), 0f);
    d_21 = _e1133.x;
    let _e1135 = lightEnters_1;
    if _e1135 {
        let _e1136 = plane_11;
        let _e1137 = d_21;
        let _e1139 = (*i_8);
        let _e1142 = unnamed_1.cascadeDepths[_e1139];
        param_204 = ((_e1136 - _e1137) * _e1142);
        let _e1144 = pastOccluder_u0028_f1_u003b((&param_204));
        local_41 = _e1144;
    } else {
        let _e1145 = plane_11;
        let _e1146 = d_21;
        local_41 = step(_e1145, _e1146);
    }
    let _e1148 = local_41;
    let _e1149 = v_9;
    v_9 = (_e1149 + _e1148);
    let _e1151 = v_9;
    return (_e1151 / 12f);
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

    let _e387 = (*p_7);
    let _e389 = unnamed.camera;
    let _e393 = unnamed_1.cascadeView;
    depth = dot((_e387 - _e389.xyz), _e393.xyz);
    let _e398 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e398);
    let _e402 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e402;
    i_9 = 0i;
    loop {
        let _e403 = i_9;
        if (_e403 < 4i) {
            let _e405 = i_9;
            let _e406 = count_5;
            if (_e405 >= _e406) {
                break;
            }
            let _e408 = i_9;
            let _e411 = unnamed_1.cascadeSplits[_e408];
            split = _e411;
            let _e412 = depth;
            let _e413 = split;
            if (_e412 <= _e413) {
                let _e415 = i_9;
                param_205 = _e415;
                let _e416 = (*p_7);
                param_206 = _e416;
                let _e417 = (*n_15);
                param_207 = _e417;
                let _e418 = (*dpdx_1);
                param_208 = _e418;
                let _e419 = (*dpdy_1);
                param_209 = _e419;
                let _e420 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                v_10 = _e420;
                let _e421 = split;
                let _e422 = previous_1;
                let _e426 = unnamed_1.cascadeSettings[0u];
                band = ((_e421 - _e422) * _e426);
                let _e428 = band;
                if (_e428 > 0f) {
                    let _e430 = split;
                    let _e431 = band;
                    let _e433 = split;
                    let _e434 = depth;
                    local_42 = smoothstep((_e430 - _e431), _e433, _e434);
                } else {
                    local_42 = 0f;
                }
                let _e436 = local_42;
                f_7 = _e436;
                let _e437 = f_7;
                if (_e437 > 0f) {
                    let _e439 = v_10;
                    let _e440 = i_9;
                    let _e442 = count_5;
                    if ((_e440 + 1i) < _e442) {
                        let _e444 = i_9;
                        param_210 = (_e444 + 1i);
                        let _e446 = (*p_7);
                        param_211 = _e446;
                        let _e447 = (*n_15);
                        param_212 = _e447;
                        let _e448 = (*dpdx_1);
                        param_213 = _e448;
                        let _e449 = (*dpdy_1);
                        param_214 = _e449;
                        let _e450 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214));
                        local_43 = _e450;
                    } else {
                        local_43 = 1f;
                    }
                    let _e451 = local_43;
                    let _e452 = f_7;
                    v_10 = mix(_e439, _e451, _e452);
                }
                let _e454 = v_10;
                return _e454;
            }
            let _e455 = split;
            previous_1 = _e455;
            continue;
        } else {
            break;
        }
        continuing {
            let _e456 = i_9;
            i_9 = (_e456 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_44: f32;
    var param_215: f32;

    let _e369 = (*uv_7);
    let _e370 = textureSample(shadowMapTexture, shadowMapSampler, _e369);
    d_22 = _e370.x;
    let _e372 = entersSurface_u0028_();
    if _e372 {
        let _e373 = (*z_2);
        let _e374 = d_22;
        let _e376 = (*range_1);
        param_215 = ((_e373 - _e374) * _e376);
        let _e378 = pastOccluder_u0028_f1_u003b((&param_215));
        local_44 = _e378;
    } else {
        let _e379 = (*z_2);
        let _e380 = d_22;
        local_44 = step(_e379, _e380);
    }
    let _e382 = local_44;
    return _e382;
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
    var phi_587_: bool;
    var phi_594_: bool;

    let _e387 = (*p_8);
    let _e389 = (*p_8);
    edge_4 = min(_e387.xy, (vec2(1f) - _e389.xy));
    let _e395 = edge_4[0u];
    let _e397 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e395, _e397));
    let _e400 = fade_1;
    let _e401 = (_e400 == 0f);
    phi_587_ = _e401;
    if !(_e401) {
        let _e404 = (*p_8)[2u];
        phi_587_ = (_e404 < 0f);
    }
    let _e407 = phi_587_;
    phi_594_ = _e407;
    if !(_e407) {
        let _e410 = (*p_8)[2u];
        phi_594_ = (_e410 > 1f);
    }
    let _e413 = phi_594_;
    if _e413 {
        return 1f;
    }
    let _e414 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e414)));
    let _e420 = (*p_8)[2u];
    z_3 = (_e420 - 0.00024f);
    range_2 = 0f;
    let _e425 = unnamed.drawLightProjection[0][2u];
    let _e429 = unnamed.drawLightProjection[1][2u];
    let _e433 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e425, _e429, _e433)), 0.000001f));
    let _e438 = z_3;
    param_216 = _e438;
    let _e439 = (*p_8);
    param_217 = _e439.xy;
    let _e441 = range_2;
    param_218 = _e441;
    let _e442 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_216), (&param_217), (&param_218));
    v_11 = _e442;
    let _e443 = d_23;
    a_5 = (_e443 * vec2<f32>(0.53f, 1.23f));
    let _e445 = d_23;
    b_4 = (_e445 * vec2<f32>(1.23f, -0.53f));
    let _e447 = (*p_8);
    let _e449 = a_5;
    let _e451 = z_3;
    param_219 = _e451;
    param_220 = (_e447.xy + _e449);
    let _e452 = range_2;
    param_221 = _e452;
    let _e453 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    let _e454 = (*p_8);
    let _e456 = a_5;
    let _e458 = z_3;
    param_222 = _e458;
    param_223 = (_e454.xy - _e456);
    let _e459 = range_2;
    param_224 = _e459;
    let _e460 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
    let _e462 = v_11;
    v_11 = (_e462 + (_e453 + _e460));
    let _e464 = (*p_8);
    let _e466 = b_4;
    let _e468 = z_3;
    param_225 = _e468;
    param_226 = (_e464.xy + _e466);
    let _e469 = range_2;
    param_227 = _e469;
    let _e470 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_225), (&param_226), (&param_227));
    let _e471 = (*p_8);
    let _e473 = b_4;
    let _e475 = z_3;
    param_228 = _e475;
    param_229 = (_e471.xy - _e473);
    let _e476 = range_2;
    param_230 = _e476;
    let _e477 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_228), (&param_229), (&param_230));
    let _e479 = v_11;
    v_11 = (_e479 + (_e470 + _e477));
    let _e481 = v_11;
    let _e483 = fade_1;
    return mix(1f, (_e481 * 0.2f), _e483);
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
    var phi_2486_: bool;
    var phi_2525_: bool;
    var phi_2536_: bool;

    phi_2486_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e385 = unnamed_1.smokeMap[3i][2u];
        phi_2486_ = (_e385 < 0.5f);
    }
    let _e388 = phi_2486_;
    if _e388 {
        return 1f;
    }
    let _e391 = unnamed_1.smokeMap[2i];
    let _e392 = (*p_9);
    at_11 = dot(_e391, vec4<f32>(_e392.x, _e392.y, _e392.z, 1f));
    let _e400 = unnamed_1.smokeMap[0i];
    let _e401 = (*p_9);
    let _e409 = unnamed_1.smokeMap[1i];
    let _e410 = (*p_9);
    uv_8 = vec2<f32>(dot(_e400, vec4<f32>(_e401.x, _e401.y, _e401.z, 1f)), dot(_e409, vec4<f32>(_e410.x, _e410.y, _e410.z, 1f)));
    let _e417 = at_11;
    let _e418 = (_e417 <= 0f);
    phi_2525_ = _e418;
    if !(_e418) {
        let _e420 = uv_8;
        phi_2525_ = any((_e420 < vec2<f32>(0f, 0f)));
    }
    let _e424 = phi_2525_;
    phi_2536_ = _e424;
    if !(_e424) {
        let _e426 = uv_8;
        let _e430 = unnamed_1.smokeMap[3i][1u];
        phi_2536_ = any((_e426 >= vec2((_e430 - 1f))));
    }
    let _e436 = phi_2536_;
    if _e436 {
        return 1f;
    }
    let _e437 = uv_8;
    a_6 = vec2<i32>(_e437);
    side_4 = vec2<i32>(2i, 1i);
    let _e442 = unnamed_1.smokeMap[3i][0u];
    let _e445 = a_6;
    let _e446 = side_4;
    corner_1 = (vec2<i32>(i32(_e442), 0i) + (_e445 * _e446));
    let _e449 = uv_8;
    let _e450 = a_6;
    f_8 = (_e449 - vec2<f32>(_e450));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e453 = n_16;
        if (_e453 < 4i) {
            let _e455 = n_16;
            let _e457 = n_16;
            smokeStep_1 = vec2<i32>((_e455 & 1i), (_e457 >> u32(1i)));
            let _e461 = corner_1;
            let _e462 = smokeStep_1;
            let _e463 = side_4;
            texel_5 = (_e461 + (_e462 * _e463));
            let _e467 = smokeStep_1[0u];
            if (_e467 == 1i) {
                let _e470 = f_8[0u];
                local_45 = _e470;
            } else {
                let _e472 = f_8[0u];
                local_45 = (1f - _e472);
            }
            let _e474 = local_45;
            let _e476 = smokeStep_1[1u];
            if (_e476 == 1i) {
                let _e479 = f_8[1u];
                local_46 = _e479;
            } else {
                let _e481 = f_8[1u];
                local_46 = (1f - _e481);
            }
            let _e483 = local_46;
            share_2 = (_e474 * _e483);
            let _e485 = share_2;
            let _e486 = texel_5;
            let _e487 = textureLoad(localLightDataTexture, _e486, 0i);
            let _e489 = smokeNear_2;
            smokeNear_2 = (_e489 + (_e487 * _e485));
            let _e491 = share_2;
            let _e492 = texel_5;
            let _e494 = textureLoad(localLightDataTexture, (_e492 + vec2<i32>(1i, 0i)), 0i);
            let _e496 = smokeFar_2;
            smokeFar_2 = (_e496 + (_e494 * _e491));
            continue;
        } else {
            break;
        }
        continuing {
            let _e498 = n_16;
            n_16 = (_e498 + 1i);
        }
    }
    let _e500 = smokeNear_2;
    param_231 = _e500;
    let _e501 = smokeFar_2;
    param_232 = _e501;
    let _e502 = at_11;
    param_233 = _e502;
    let _e503 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_231), (&param_232), (&param_233));
    return _e503;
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
    var phi_2222_: bool;
    var phi_2229_: bool;
    var phi_2236_: bool;

    phi_2222_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e379 = (*layer_4)[1u];
        phi_2222_ = (_e379 <= 0f);
    }
    let _e382 = phi_2222_;
    phi_2229_ = _e382;
    if !(_e382) {
        let _e385 = (*map)[3u];
        phi_2229_ = (_e385 <= 0f);
    }
    let _e388 = phi_2229_;
    phi_2236_ = _e388;
    if !(_e388) {
        let _e391 = (*l_5)[1u];
        phi_2236_ = (_e391 <= 0.01f);
    }
    let _e394 = phi_2236_;
    if _e394 {
        return 1f;
    }
    let _e396 = (*p_10)[1u];
    let _e398 = (*layer_4)[0u];
    let _e401 = (*layer_4)[1u];
    h_7 = max(((_e396 - _e398) / _e401), 0f);
    let _e404 = h_7;
    if (_e404 >= 1f) {
        return 1f;
    }
    let _e406 = (*p_10);
    let _e408 = (*l_5);
    let _e411 = (*layer_4)[0u];
    let _e413 = (*p_10)[1u];
    let _e416 = (*l_5)[1u];
    let _e420 = (*layer_4);
    let _e424 = (*map)[0u];
    at_12 = ((((_e406.xz + (_e408.xz * ((_e411 - _e413) / _e416))) - _e420.zw) * _e424) - vec2(0.5f));
    let _e428 = at_12;
    side_5 = abs(((_e428 / vec2(127.5f)) - vec2(1f)));
    let _e435 = side_5[0u];
    let _e437 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e435, _e437)));
    let _e442 = (*map)[2u];
    light_9 = _e442;
    let _e443 = inside_5;
    if (_e443 > 0f) {
        let _e445 = at_12;
        let _e448 = (*map)[1u];
        texel_6 = (vec2<i32>(_e445) + vec2<i32>(i32(_e448), 0i));
        let _e452 = at_12;
        f_9 = fract(_e452);
        let _e454 = texel_6;
        let _e455 = textureLoad(localLightDataTexture, _e454, 0i);
        let _e456 = texel_6;
        let _e458 = textureLoad(localLightDataTexture, (_e456 + vec2<i32>(1i, 0i)), 0i);
        let _e460 = f_9[0u];
        let _e463 = texel_6;
        let _e465 = textureLoad(localLightDataTexture, (_e463 + vec2<i32>(0i, 1i)), 0i);
        let _e466 = texel_6;
        let _e468 = textureLoad(localLightDataTexture, (_e466 + vec2<i32>(1i, 1i)), 0i);
        let _e470 = f_9[0u];
        let _e474 = f_9[1u];
        depth_1 = mix(mix(_e455, _e458, vec4(_e460)), mix(_e465, _e468, vec4(_e470)), vec4(_e474));
        let _e477 = h_7;
        part_1 = i32((4f * _e477));
        let _e480 = light_9;
        let _e481 = part_1;
        let _e483 = depth_1[_e481];
        let _e484 = part_1;
        if (_e484 < 3i) {
            let _e486 = part_1;
            let _e489 = depth_1[(_e486 + 1i)];
            local_47 = _e489;
        } else {
            local_47 = 0f;
        }
        let _e490 = local_47;
        let _e491 = h_7;
        let _e497 = inside_5;
        light_9 = mix(_e480, exp(-(mix(_e483, _e490, fract((4f * _e491))))), _e497);
    }
    let _e499 = light_9;
    let _e501 = (*map)[3u];
    return mix(1f, _e499, _e501);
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
    var phi_2925_: bool;

    let _e409 = unnamed.sun;
    param_234 = _e409.xyz;
    param_235 = vec3<f32>(0f, 0f, 0f);
    let _e411 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_234), (&param_235));
    l_6 = _e411;
    let _e412 = world;
    param_236 = _e412;
    let _e413 = l_6;
    param_237 = _e413;
    let _e415 = unnamed_1.cloudLayer;
    param_238 = _e415;
    let _e417 = unnamed_1.cloudMap;
    param_239 = _e417;
    let _e418 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_236), (&param_237), (&param_238), (&param_239));
    clouds = _e418;
    let _e419 = world;
    let _e420 = smokeBall;
    let _e424 = smokeBall[3u];
    let _e425 = l_6;
    param_240 = ((_e419 + _e420.xyz) + (_e425 * _e424));
    let _e428 = smokeSun_u0028_vf3_u003b((&param_240));
    let _e429 = clouds;
    clouds = (_e429 * _e428);
    let _e433 = unnamed.drawLayers[2u];
    if (_e433 > 0.5f) {
        let _e435 = clouds;
        return _e435;
    }
    phi_2925_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e439 = unnamed_1.cascadeView[3u];
        phi_2925_ = (_e439 < 0.5f);
    }
    let _e442 = phi_2925_;
    if _e442 {
        let _e444 = unnamed.drawLightProjection;
        let _e445 = world;
        let _e446 = surfaceNormal;
        let _e448 = (_e445 + (_e446 * 0.022f));
        shadowCoord = (_e444 * vec4<f32>(_e448.x, _e448.y, _e448.z, 1f)).xyz;
        let _e455 = shadowCoord;
        let _e459 = ((_e455.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e459.x;
        shadowCoord[1u] = _e459.y;
        let _e464 = entersSurface_u0028_();
        if _e464 {
            let _e466 = unnamed.drawLightProjection;
            let _e467 = world;
            let _e468 = shadowOffset;
            let _e469 = (_e467 + _e468);
            param_241 = (((_e466 * vec4<f32>(_e469.x, _e469.y, _e469.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e478 = visibility_u0028_vf3_u003b((&param_241));
            let _e479 = clouds;
            return (_e478 * _e479);
        }
        let _e481 = (*through);
        if (_e481 > 0f) {
            let _e483 = shadowCoord;
            let _e485 = unnamed.drawLightProjection;
            let _e486 = l_6;
            let _e487 = (*through);
            let _e488 = (_e486 * _e487);
            param_242 = (_e483 + ((_e485 * vec4<f32>(_e488.x, _e488.y, _e488.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e497 = visibility_u0028_vf3_u003b((&param_242));
            let _e498 = clouds;
            return (_e497 * _e498);
        }
        let _e500 = shadowCoord;
        param_243 = _e500;
        let _e501 = visibility_u0028_vf3_u003b((&param_243));
        let _e502 = clouds;
        return (_e501 * _e502);
    }
    let _e504 = (*n_17);
    let _e505 = l_6;
    if (dot(_e504, _e505) < 0f) {
        let _e508 = (*n_17);
        local_48 = -(_e508);
    } else {
        let _e510 = (*n_17);
        local_48 = _e510;
    }
    let _e511 = local_48;
    b_5 = _e511;
    let _e512 = entersSurface_u0028_();
    lightEnters_2 = _e512;
    let _e513 = lightEnters_2;
    if _e513 {
        let _e514 = world;
        let _e515 = shadowOffset;
        param_244 = (_e514 + _e515);
        let _e517 = l_6;
        param_245 = _e517;
        let _e518 = (*dpdx_2);
        param_246 = _e518;
        let _e519 = (*dpdy_2);
        param_247 = _e519;
        let _e520 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_244), (&param_245), (&param_246), (&param_247));
        let _e521 = clouds;
        return (_e520 * _e521);
    }
    let _e523 = (*through);
    if (_e523 > 0f) {
        let _e525 = world;
        let _e526 = l_6;
        let _e527 = (*through);
        param_248 = (_e525 + (_e526 * _e527));
        let _e530 = b_5;
        param_249 = _e530;
        let _e531 = (*dpdx_2);
        param_250 = _e531;
        let _e532 = (*dpdy_2);
        param_251 = _e532;
        let _e533 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_248), (&param_249), (&param_250), (&param_251));
        let _e534 = clouds;
        return (_e533 * _e534);
    }
    let _e536 = world;
    param_252 = _e536;
    let _e537 = b_5;
    param_253 = _e537;
    let _e538 = (*dpdx_2);
    param_254 = _e538;
    let _e539 = (*dpdy_2);
    param_255 = _e539;
    let _e540 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_252), (&param_253), (&param_254), (&param_255));
    let _e541 = clouds;
    return (_e540 * _e541);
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

    let _e385 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e385;
    let _e386 = (*p_11);
    let _e391 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e386.xz / vec2(_e391));
    let _e394 = at_13;
    let _e397 = unnamed_1.snowTracks[0i];
    inside_6 = (_e394 - _e397.xy);
    let _e400 = inside_6;
    let _e401 = side_6;
    let _e402 = inside_6;
    border = min(_e400, (vec2(_e401) - _e402));
    let _e407 = border[0u];
    let _e409 = border[1u];
    if (min(_e407, _e409) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e412 = at_13;
    center_1 = floor(_e412);
    let _e414 = at_13;
    let _e415 = center_1;
    f_10 = (_e414 - _e415);
    let _e418 = f_10[0u];
    let _e422 = f_10[0u];
    let _e426 = f_10[0u];
    let _e429 = f_10[0u];
    let _e431 = f_10[0u];
    let _e435 = f_10[0u];
    let _e438 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e418)) * (1f - _e422)), ((0.5f + _e426) - (_e429 * _e431)), ((0.5f * _e435) * _e438));
    let _e442 = f_10[1u];
    let _e446 = f_10[1u];
    let _e450 = f_10[1u];
    let _e453 = f_10[1u];
    let _e455 = f_10[1u];
    let _e459 = f_10[1u];
    let _e462 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e442)) * (1f - _e446)), ((0.5f + _e450) - (_e453 * _e455)), ((0.5f * _e459) * _e462));
    let _e466 = f_10[0u];
    let _e469 = f_10[0u];
    let _e473 = f_10[0u];
    dx = vec3<f32>((_e466 - 1f), (1f - (2f * _e469)), _e473);
    let _e476 = f_10[1u];
    let _e479 = f_10[1u];
    let _e483 = f_10[1u];
    dz = vec3<f32>((_e476 - 1f), (1f - (2f * _e479)), _e483);
    let _e485 = center_1;
    first_3 = (vec2<i32>(_e485) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e489 = z_4;
        if (_e489 < 3i) {
            x_3 = 0i;
            loop {
                let _e491 = x_3;
                if (_e491 < 3i) {
                    let _e493 = first_3;
                    let _e494 = x_3;
                    let _e495 = z_4;
                    let _e498 = side_6;
                    texel_7 = ((_e493 + vec2<i32>(_e494, _e495)) & vec2((i32(_e498) - 1i)));
                    let _e506 = unnamed_1.snowTracks[1i][1u];
                    let _e509 = texel_7[0u];
                    let _e514 = texel_7[1u];
                    let _e516 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e506) + (_e509 >> u32(1i))), _e514), 0i);
                    pair = _e516;
                    let _e518 = texel_7[0u];
                    if ((_e518 & 1i) == 0i) {
                        let _e521 = pair;
                        local_50 = _e521.xy;
                    } else {
                        let _e523 = pair;
                        local_50 = _e523.zw;
                    }
                    let _e525 = local_50;
                    level_4 = _e525;
                    let _e527 = level_4[1u];
                    let _e529 = (*p_11)[1u];
                    if (abs((_e527 - _e529)) > 0.6f) {
                        continue;
                    }
                    let _e534 = level_4[0u];
                    let _e538 = unnamed_1.snowTracks[1i][0u];
                    let _e541 = x_3;
                    let _e543 = dx[_e541];
                    let _e544 = z_4;
                    let _e546 = wz[_e544];
                    let _e548 = x_3;
                    let _e550 = wx[_e548];
                    let _e551 = z_4;
                    let _e553 = dz[_e551];
                    let _e555 = x_3;
                    let _e557 = wx[_e555];
                    let _e558 = z_4;
                    let _e560 = wz[_e558];
                    let _e564 = track;
                    track = (_e564 + (vec3<f32>((_e543 * _e546), (_e550 * _e553), (_e557 * _e560)) * max((_e534 - _e538), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e566 = x_3;
                    x_3 = (_e566 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e568 = z_4;
            z_4 = (_e568 + 1i);
        }
    }
    let _e573 = unnamed_1.snowTracks[0i][2u];
    let _e574 = track;
    let _e577 = (_e574.xy / vec2(_e573));
    track[0u] = _e577.x;
    track[1u] = _e577.y;
    let _e582 = track;
    let _e583 = side_6;
    let _e586 = border[0u];
    let _e588 = border[1u];
    return (_e582 * smoothstep(2f, (0.1f * _e583), min(_e586, _e588)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e365 = (*p_12);
    a_7 = fract((_e365.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e369 = a_7;
    let _e370 = a_7;
    let _e375 = a_7;
    a_7 = (_e375 + vec3(dot(_e369, (_e370.yzx + vec3(33.33f)))));
    let _e379 = a_7[0u];
    let _e381 = a_7[1u];
    let _e384 = a_7[2u];
    return fract(((_e379 + _e381) * _e384));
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
        let _e379 = layer_5;
        if (_e379 < 2i) {
            let _e381 = (*xz);
            let _e383 = layer_5;
            let _e386 = layer_5;
            p_13 = ((_e381 * 3.1f) + vec2<f32>((f32(_e383) * 17.3f), (f32(_e386) * 7.9f)));
            let _e391 = p_13;
            cell_3 = floor(_e391);
            let _e393 = cell_3;
            let _e394 = layer_5;
            param_266 = (_e393 + vec2((f32(_e394) * 31f)));
            let _e399 = hash21_u0028_vf2_u003b((&param_266));
            seed = _e399;
            let _e400 = cell_3;
            let _e403 = seed;
            let _e404 = cell_3;
            param_267 = (_e404 + vec2(5.7f));
            let _e407 = hash21_u0028_vf2_u003b((&param_267));
            center_2 = ((_e400 + vec2(0.25f)) + (vec2<f32>(_e403, _e407) * 0.5f));
            let _e411 = (*time);
            let _e413 = seed;
            age = fract(((_e411 * 1.1f) + (_e413 * 7.3f)));
            let _e417 = p_13;
            let _e418 = center_2;
            d_24 = (_e417 - _e418);
            let _e420 = d_24;
            r_4 = length(_e420);
            let _e422 = r_4;
            let _e423 = age;
            ring = (_e422 - (_e423 * 0.45f));
            let _e426 = ring;
            let _e429 = ring;
            let _e431 = ring;
            let _e436 = age;
            wave = ((sin((_e426 * 42f)) * exp(((-(_e429) * _e431) * 160f))) * (1f - _e436));
            let _e439 = r_4;
            if (_e439 > 0.0001f) {
                let _e441 = d_24;
                let _e442 = r_4;
                let _e445 = wave;
                local_51 = ((_e441 / vec2(_e442)) * _e445);
            } else {
                local_51 = vec2<f32>(0f, 0f);
            }
            let _e447 = local_51;
            let _e448 = slope_2;
            slope_2 = (_e448 + _e447);
            continue;
        } else {
            break;
        }
        continuing {
            let _e450 = layer_5;
            layer_5 = (_e450 + 1i);
        }
    }
    let _e452 = slope_2;
    return (_e452 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_268: vec2<f32>;
    var param_269: vec2<f32>;
    var param_270: vec2<f32>;
    var param_271: vec2<f32>;

    let _e370 = (*p_14);
    q_15 = floor(_e370);
    let _e372 = (*p_14);
    f_11 = fract(_e372);
    let _e374 = f_11;
    let _e375 = f_11;
    let _e377 = f_11;
    f_11 = ((_e374 * _e375) * (vec2(3f) - (_e377 * 2f)));
    let _e382 = q_15;
    param_268 = _e382;
    let _e383 = hash21_u0028_vf2_u003b((&param_268));
    let _e384 = q_15;
    param_269 = (_e384 + vec2<f32>(1f, 0f));
    let _e386 = hash21_u0028_vf2_u003b((&param_269));
    let _e388 = f_11[0u];
    let _e390 = q_15;
    param_270 = (_e390 + vec2<f32>(0f, 1f));
    let _e392 = hash21_u0028_vf2_u003b((&param_270));
    let _e393 = q_15;
    param_271 = (_e393 + vec2<f32>(1f, 1f));
    let _e395 = hash21_u0028_vf2_u003b((&param_271));
    let _e397 = f_11[0u];
    let _e400 = f_11[1u];
    return mix(mix(_e383, _e386, _e388), mix(_e392, _e395, _e397), _e400);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_7: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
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
    var phi_3787_: bool;

    let _e402 = world;
    param_272 = _e402;
    let _e403 = shelterCover_u0028_vf3_u003b((&param_272));
    boxes = _e403;
    let _e404 = boxes;
    cover_2 = _e404;
    let _e408 = unnamed_1.weatherData[0i][0u];
    let _e412 = unnamed_1.weatherData[1i][0u];
    let _e417 = unnamed_1.weatherData[0i][1u];
    let _e422 = unnamed_1.weatherData[20i][3u];
    if ((((_e408 + _e412) + _e417) + _e422) > 0f) {
        let _e425 = boxes;
        let _e426 = world;
        param_273 = _e426;
        let _e427 = (*geometric);
        param_274 = _e427;
        param_275 = 0i;
        let _e428 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_273), (&param_274), (&param_275));
        cover_2 = max(_e425, _e428);
    }
    let _e433 = unnamed_1.weatherData[0i][0u];
    let _e437 = unnamed_1.weatherData[1i][0u];
    let _e438 = cover_2;
    wet = (mix(_e433, _e437, _e438) * 1f);
    let _e442 = (*geometric)[1u];
    up = clamp(_e442, 0f, 1f);
    let _e444 = up;
    level_5 = smoothstep(0.1f, 0.7f, _e444);
    let _e446 = keptSnow;
    let _e447 = level_5;
    level_5 = (_e447 * _e446);
    snow = 0f;
    let _e449 = level_5;
    let _e450 = (_e449 > 0f);
    phi_3787_ = _e450;
    if _e450 {
        let _e454 = unnamed_1.weatherData[0i][2u];
        let _e458 = unnamed_1.weatherData[1i][1u];
        phi_3787_ = ((_e454 + _e458) > 0f);
    }
    let _e462 = phi_3787_;
    if _e462 {
        let _e466 = unnamed_1.weatherData[0i][2u];
        let _e470 = unnamed_1.weatherData[1i][1u];
        let _e471 = boxes;
        let _e472 = world;
        param_276 = _e472;
        let _e473 = (*geometric);
        param_277 = _e473;
        param_278 = 1i;
        let _e474 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_276), (&param_277), (&param_278));
        snow = mix(_e466, _e470, max(_e471, _e474));
    }
    if false {
        let _e480 = unnamed_1.weatherData[0i][1u];
        let _e481 = cover_2;
        local_52 = (_e480 * (1f - _e481));
    } else {
        local_52 = 0f;
    }
    let _e484 = local_52;
    puddles = _e484;
    let _e488 = unnamed_1.weatherData[20i][3u];
    let _e489 = cover_2;
    rings = (_e488 * (1f - _e489));
    let _e492 = wet;
    let _e493 = snow;
    let _e495 = puddles;
    if (max(max(_e492, _e493), _e495) <= 0f) {
        return;
    }
    let _e498 = world;
    let _e503 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e498.xz / vec2(max(_e503, 0.001f)));
    let _e507 = xz_1;
    param_279 = _e507;
    let _e508 = noise2_u0028_vf2_u003b((&param_279));
    let _e510 = xz_1;
    param_280 = ((_e510 * 2.7f) + vec2(3.1f));
    let _e514 = noise2_u0028_vf2_u003b((&param_280));
    let _e517 = xz_1;
    param_281 = ((_e517 * 7.3f) + vec2(1.7f));
    let _e521 = noise2_u0028_vf2_u003b((&param_281));
    pattern = (((0.62f * _e508) + (0.26f * _e514)) + (0.12f * _e521));
    let _e524 = wet;
    if (_e524 > 0f) {
        let _e526 = wet;
        let _e527 = up;
        let _e531 = pattern;
        w_2 = ((_e526 * (0.45f + (0.55f * _e527))) * (0.85f + (0.3f * _e531)));
        let _e535 = w_2;
        w_2 = clamp(_e535, 0f, 1f);
        let _e537 = w_2;
        let _e539 = (*metallic_4);
        let _e543 = (*base_7);
        (*base_7) = (_e543 * (1f - ((0.5f * _e537) * (1f - _e539))));
        let _e545 = (*roughness_7);
        let _e546 = (*roughness_7);
        let _e548 = w_2;
        (*roughness_7) = mix(_e545, min(_e546, 0.12f), _e548);
    }
    let _e550 = puddles;
    let _e552 = up;
    if ((_e550 > 0f) && (_e552 > 0.9f)) {
        let _e555 = puddles;
        let _e558 = puddles;
        let _e561 = pattern;
        let _e564 = up;
        water = ((smoothstep(((1f - _e555) - 0.04f), ((1f - _e558) + 0.04f), (1f - _e561)) * smoothstep(0.9f, 0.97f, _e564)) * 0f);
        let _e568 = water;
        let _e570 = (*metallic_4);
        let _e574 = (*base_7);
        (*base_7) = (_e574 * (1f - ((0.35f * _e568) * (1f - _e570))));
        let _e576 = (*metallic_4);
        let _e577 = water;
        (*metallic_4) = mix(_e576, 0f, _e577);
        let _e579 = (*roughness_7);
        let _e580 = water;
        (*roughness_7) = mix(_e579, 0.02f, _e580);
        let _e582 = (*ao_2);
        let _e583 = water;
        (*ao_2) = mix(_e582, 1f, _e583);
        let _e585 = rings;
        if (_e585 > 0f) {
            let _e587 = rings;
            let _e588 = world;
            param_282 = _e588.xz;
            let _e592 = unnamed.camera[3u];
            param_283 = _e592;
            let _e593 = ripples_u0028_vf2_u003b_f1_u003b((&param_282), (&param_283));
            local_53 = (_e593 * _e587);
        } else {
            local_53 = vec2<f32>(0f, 0f);
        }
        let _e595 = local_53;
        slope_3 = _e595;
        let _e596 = (*n_18);
        let _e598 = slope_3[0u];
        let _e601 = slope_3[1u];
        let _e605 = water;
        (*n_18) = normalize(mix(_e596, normalize(vec3<f32>(-(_e598), 1f, -(_e601))), vec3(_e605)));
    }
    let _e609 = snow;
    if (_e609 > 0f) {
        let _e614 = unnamed_1.snowTracks[1i][3u];
        if (_e614 > 0.5f) {
            let _e616 = world;
            param_284 = _e616;
            let _e617 = snowTrack_u0028_vf3_u003b((&param_284));
            local_54 = _e617;
        } else {
            local_54 = vec3<f32>(0f, 0f, 0f);
        }
        let _e618 = local_54;
        track_1 = _e618;
        let _e619 = snow;
        let _e623 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e619 * _e623);
        let _e626 = track_1[2u];
        let _e629 = snow;
        snow = (_e629 * (1f - smoothstep(0.75f, 1f, _e626)));
        let _e631 = level_5;
        let _e632 = snow;
        let _e635 = snow;
        let _e638 = pattern;
        let _e641 = world;
        param_285 = (_e641.xz * 9.1f);
        let _e644 = noise2_u0028_vf2_u003b((&param_285));
        let _e649 = keptSnow;
        lying = ((_e631 * smoothstep(((1f - _e632) - 0.1f), ((1f - _e635) + 0.1f), ((1f - (0.5f * _e638)) - (0.5f * _e644)))) * _e649);
        let _e651 = lying;
        snowCover = _e651;
        let _e652 = (*base_7);
        let _e654 = track_1[2u];
        let _e658 = lying;
        (*base_7) = mix(_e652, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e654))), vec3(_e658));
        let _e661 = (*metallic_4);
        let _e662 = lying;
        (*metallic_4) = mix(_e661, 0f, _e662);
        let _e664 = (*roughness_7);
        let _e665 = lying;
        (*roughness_7) = mix(_e664, 0.7f, _e665);
        let _e667 = (*ao_2);
        let _e668 = lying;
        let _e671 = track_1[2u];
        let _e673 = level_5;
        (*ao_2) = (mix(_e667, 1f, _e668) * (1f - ((0.45f * _e671) * _e673)));
        let _e677 = (*n_18);
        let _e678 = (*geometric);
        let _e679 = lying;
        let _e682 = level_5;
        let _e683 = thickness_1;
        let _e686 = track_1[0u];
        let _e688 = track_1[1u];
        (*n_18) = normalize((mix(_e677, _e678, vec3(_e679)) + (vec3<f32>(_e686, 0f, _e688) * (_e682 * _e683))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;

    let _e370 = coord;
    let _e371 = dpdx(_e370);
    uvX = _e371;
    let _e372 = coord;
    let _e373 = dpdy(_e372);
    uvY = _e373;
    let _e375 = uvX[0u];
    let _e377 = uvY[1u];
    let _e380 = uvX[1u];
    let _e382 = uvY[0u];
    det_1 = ((_e375 * _e377) - (_e380 * _e382));
    let _e385 = (*dpdy_3);
    let _e387 = uvX[0u];
    let _e389 = (*dpdx_3);
    let _e391 = uvY[0u];
    let _e394 = det_1;
    param_286 = (((_e385 * _e387) - (_e389 * _e391)) * select(1f, -1f, (_e394 < 0f)));
    param_287 = vec3<f32>(0f, 1f, 0f);
    let _e398 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_286), (&param_287));
    return _e398;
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

    let _e378 = world;
    let _e379 = dpdx(_e378);
    dx_1 = _e379;
    let _e380 = world;
    let _e381 = dpdy(_e380);
    dy = _e381;
    let _e382 = coord;
    let _e383 = dpdx(_e382);
    uvX_1 = _e383;
    let _e384 = coord;
    let _e385 = dpdy(_e384);
    uvY_1 = _e385;
    let _e387 = uvX_1[0u];
    let _e389 = uvY_1[1u];
    let _e392 = uvX_1[1u];
    let _e394 = uvY_1[0u];
    det_2 = ((_e387 * _e389) - (_e392 * _e394));
    let _e397 = det_2;
    let _e398 = det_2;
    let _e400 = uvX_1;
    let _e401 = uvX_1;
    let _e404 = uvY_1;
    let _e405 = uvY_1;
    if ((_e397 * _e398) <= ((0.0000000001f * dot(_e400, _e401)) * dot(_e404, _e405))) {
        let _e409 = (*n_19);
        return _e409;
    }
    let _e410 = dx_1;
    let _e412 = uvY_1[1u];
    let _e414 = dy;
    let _e416 = uvX_1[1u];
    let _e419 = det_2;
    du = (((_e410 * _e412) - (_e414 * _e416)) * sign(_e419));
    let _e422 = dy;
    let _e424 = uvX_1[0u];
    let _e426 = dx_1;
    let _e428 = uvY_1[0u];
    let _e431 = det_2;
    dv = (((_e422 * _e424) - (_e426 * _e428)) * sign(_e431));
    let _e434 = du;
    let _e435 = (*n_19);
    let _e436 = (*n_19);
    let _e437 = du;
    tangent = (_e434 - (_e435 * dot(_e436, _e437)));
    let _e441 = tangent;
    let _e442 = tangent;
    let _e444 = du;
    let _e445 = du;
    if (dot(_e441, _e442) <= (0.0000000001f * dot(_e444, _e445))) {
        let _e449 = (*n_19);
        return _e449;
    }
    let _e450 = tangent;
    tangent = normalize(_e450);
    let _e452 = (*n_19);
    let _e453 = tangent;
    bitangent = cross(_e452, _e453);
    let _e455 = bitangent;
    let _e456 = dv;
    handedness = dot(_e455, _e456);
    let _e458 = handedness;
    let _e459 = handedness;
    let _e461 = dv;
    let _e462 = dv;
    if ((_e458 * _e459) <= (0.0000000001f * dot(_e461, _e462))) {
        let _e466 = (*n_19);
        return _e466;
    }
    let _e467 = (*sampleRGB);
    local_55 = ((_e467 * 2f) - vec3(1f));
    let _e473 = unnamed.emissionNormal[3u];
    let _e474 = local_55;
    let _e476 = (_e474.xy * _e473);
    local_55[0u] = _e476.x;
    local_55[1u] = _e476.y;
    let _e481 = tangent;
    let _e483 = local_55[0u];
    let _e485 = bitangent;
    let _e486 = handedness;
    let _e490 = local_55[1u];
    let _e493 = (*n_19);
    let _e495 = local_55[2u];
    param_288 = (((_e481 * _e483) + ((_e485 * sign(_e486)) * _e490)) + (_e493 * _e495));
    let _e498 = (*n_19);
    param_289 = _e498;
    let _e499 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_288), (&param_289));
    return _e499;
}

fn cardDepth_u0028_() -> f32 {
    var local_56: f32;

    let _e365 = cardEye_1[3u];
    if (_e365 > 8f) {
        let _e368 = gl_FragCoord_1[2u];
        local_56 = _e368;
    } else {
        let _e370 = cardEye_1[3u];
        let _e372 = cardPlace_1[3u];
        let _e374 = gl_FragCoord_1[3u];
        local_56 = (_e370 + (_e372 * _e374));
    }
    let _e377 = local_56;
    return _e377;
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
    var local_57: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_8: f32;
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
    var alpha: f32;
    var a2_3: f32;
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
    var local_58: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var local_59: f32;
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
    var local_60: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_351: i32;
    var entry: vec2<f32>;
    var local_61: vec2<f32>;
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
    var local_62: f32;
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
    var local_63: f32;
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
    var phi_9201_: bool;
    var phi_9265_: bool;
    var phi_9420_: bool;
    var phi_9428_: bool;
    var phi_9440_: bool;
    var phi_9455_: bool;
    var phi_9942_: bool;

    let _e604 = unnamed.baseFactor;
    let _e605 = albedo;
    base_8 = (_e604 * _e605);
    let _e608 = unnamed.emissionNormal;
    emission = _e608.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e610 = surfaceNormal;
    param_290 = _e610;
    param_291 = vec3<f32>(0f, 1f, 0f);
    let _e611 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_290), (&param_291));
    n_20 = _e611;
    let _e612 = cardWorld_1;
    let _e613 = dpdx(_e612);
    dpdx_4 = _e613;
    let _e614 = cardWorld_1;
    let _e615 = dpdy(_e614);
    dpdy_4 = _e615;
    let _e616 = cardDepth_u0028_();
    let _e617 = dpdx(_e616);
    let _e618 = cardDepth_u0028_();
    let _e619 = dpdy(_e618);
    depthSlope_1 = vec2<f32>(_e617, _e619);
    let _e622 = metalRoughOcclusion[3u];
    if (_e622 > 0.5f) {
        let _e624 = mapRegion;
        tile_3 = (_e624.zw * 0.5f);
        let _e627 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e627)));
        let _e632 = mapRegion;
        let _e634 = coord;
        let _e635 = tile_3;
        let _e637 = edge_5;
        let _e638 = edge_5;
        let _e639 = tile_3;
        let _e640 = edge_5;
        uv_9 = (_e632.xy + clamp((_e634 * _e635), _e637, max(_e638, (_e639 - _e640))));
        let _e645 = uv_9;
        let _e646 = textureSample(atlasTexture, atlasSampler, _e645);
        colorMap = _e646;
        let _e647 = colorMap;
        param_292 = _e647.xyz;
        let _e649 = srgbToLinear_u0028_vf3_u003b((&param_292));
        let _e651 = colorMap[3u];
        let _e656 = base_8;
        base_8 = (_e656 * vec4<f32>(_e649.x, _e649.y, _e649.z, _e651));
        let _e658 = uv_9;
        let _e660 = tile_3[0u];
        let _e663 = textureSample(atlasTexture, atlasSampler, (_e658 + vec2<f32>(_e660, 0f)));
        let _e664 = n_20;
        param_293 = _e664;
        param_294 = _e663.xyz;
        let _e666 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_293), (&param_294));
        n_20 = _e666;
        let _e667 = uv_9;
        let _e669 = tile_3[1u];
        let _e672 = textureSample(atlasTexture, atlasSampler, (_e667 + vec2<f32>(0f, _e669)));
        orm = _e672.xyz;
        let _e674 = uv_9;
        let _e675 = tile_3;
        let _e677 = textureSample(atlasTexture, atlasSampler, (_e674 + _e675));
        param_295 = _e677.xyz;
        let _e679 = srgbToLinear_u0028_vf3_u003b((&param_295));
        let _e680 = emission;
        emission = (_e680 * _e679);
    }
    let _e682 = bakedMaterial;
    orm = _e682.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e686 = unnamed.drawFiber[3u];
    isStrand = (_e686 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e688 = isStrand;
    if _e688 {
        let _e691 = unnamed.drawFiber[3u];
        if (_e691 > 1.5f) {
            let _e693 = surfaceNormal;
            param_296 = _e693;
            param_297 = vec3<f32>(0f, 1f, 0f);
            let _e694 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_296), (&param_297));
            local_57 = _e694;
        } else {
            let _e695 = dpdx_4;
            param_298 = _e695;
            let _e696 = dpdy_4;
            param_299 = _e696;
            let _e697 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
            local_57 = _e697;
        }
        let _e698 = local_57;
        strand = _e698;
    }
    let _e700 = unnamed.drawScatter;
    scatter_2 = _e700.xyz;
    let _e703 = metalRoughOcclusion[0u];
    let _e705 = orm[2u];
    metallic_5 = clamp((_e703 * _e705), 0f, 1f);
    let _e709 = metalRoughOcclusion[1u];
    let _e711 = orm[1u];
    roughness_8 = clamp((_e709 * _e711), 0.045f, 1f);
    let _e715 = orm[0u];
    let _e717 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e715, _e717);
    let _e720 = unnamed.drawThin;
    thin = _e720.xyz;
    let _e723 = bakedMaterial[3u];
    let _e724 = thin;
    thin = (_e724 * _e723);
    let _e729 = unnamed_1.weatherData[1i][3u];
    let _e730 = (_e729 > 0f);
    phi_9201_ = _e730;
    if !(_e730) {
        let _e734 = unnamed_1.weatherData[0i];
        let _e737 = unnamed_1.weatherData[0i];
        let _e742 = unnamed_1.weatherData[1i][0u];
        let _e747 = unnamed_1.weatherData[1i][1u];
        phi_9201_ = (((dot(_e734, _e737) + _e742) + _e747) > 0f);
    }
    let _e751 = phi_9201_;
    weather = _e751;
    if NO_WEATHER {
        weather = false;
    }
    let _e752 = weather;
    if _e752 {
        let _e753 = base_8;
        b_6 = _e753.xyz;
        let _e755 = surfaceNormal;
        param_300 = _e755;
        param_301 = vec3<f32>(0f, 1f, 0f);
        let _e756 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
        let _e757 = b_6;
        param_302 = _e757;
        let _e758 = metallic_5;
        param_303 = _e758;
        let _e759 = roughness_8;
        param_304 = _e759;
        let _e760 = ao_3;
        param_305 = _e760;
        let _e761 = n_20;
        param_306 = _e761;
        param_307 = _e756;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_302), (&param_303), (&param_304), (&param_305), (&param_306), (&param_307));
        let _e762 = param_302;
        b_6 = _e762;
        let _e763 = param_303;
        metallic_5 = _e763;
        let _e764 = param_304;
        roughness_8 = _e764;
        let _e765 = param_305;
        ao_3 = _e765;
        let _e766 = param_306;
        n_20 = _e766;
        let _e767 = b_6;
        base_8[0u] = _e767.x;
        base_8[1u] = _e767.y;
        base_8[2u] = _e767.z;
    }
    let _e774 = roughness_8;
    let _e775 = roughness_8;
    alpha = (_e774 * _e775);
    let _e777 = alpha;
    let _e778 = alpha;
    a2_3 = (_e777 * _e778);
    let _e780 = base_8;
    shadedBase = _e780.xyz;
    let _e782 = metallic_5;
    let _e784 = snowCover;
    let _e787 = scatter_2;
    scatter_2 = (_e787 * ((1f - _e782) * (1f - _e784)));
    let _e791 = unnamed.drawScatter[3u];
    let _e792 = (_e791 > 0f);
    phi_9265_ = _e792;
    if _e792 {
        let _e793 = scatter_2;
        phi_9265_ = any((_e793 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e797 = phi_9265_;
    isSoft = _e797;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e798 = surfaceNormal;
    param_308 = _e798;
    let _e799 = n_20;
    param_309 = _e799;
    let _e800 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
    smoothNormal_1 = _e800;
    let _e801 = snowCover;
    if (_e801 > 0.5f) {
        isStrand = false;
    }
    let _e803 = isSoft;
    if _e803 {
        let _e806 = unnamed.drawScatter[3u];
        lightDepth = _e806;
        let _e807 = smoothNormal_1;
        let _e810 = unnamed.drawScatter[3u];
        shadowOffset = (_e807 * _e810);
        let _e813 = unnamed.sun;
        param_310 = _e813.xyz;
        param_311 = vec3<f32>(0f, 0f, 0f);
        let _e815 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_310), (&param_311));
        toSun = _e815;
        let _e816 = smoothNormal_1;
        let _e817 = toSun;
        slant_2 = dot(_e816, _e817);
        let _e819 = slant_2;
        let _e820 = slant_2;
        let _e821 = slant_2;
        lean = (_e819 / ((_e820 * _e821) + 0.03f));
        let _e825 = toSun;
        let _e826 = dpdx_4;
        let _e827 = toSun;
        let _e830 = dpdx_4;
        dpdx_4 = (_e830 - (_e825 * dot(_e826, _e827)));
        let _e832 = toSun;
        let _e833 = dpdy_4;
        let _e834 = toSun;
        let _e837 = dpdy_4;
        dpdy_4 = (_e837 - (_e832 * dot(_e833, _e834)));
        let _e839 = toSun;
        let _e840 = dpdx_4;
        let _e841 = smoothNormal_1;
        let _e844 = lean;
        let _e846 = dpdx_4;
        dpdx_4 = (_e846 - ((_e839 * dot(_e840, _e841)) * _e844));
        let _e848 = toSun;
        let _e849 = dpdy_4;
        let _e850 = smoothNormal_1;
        let _e853 = lean;
        let _e855 = dpdy_4;
        dpdy_4 = (_e855 - ((_e848 * dot(_e849, _e850)) * _e853));
    }
    let _e857 = isStrand;
    if _e857 {
        isSoft = false;
        let _e860 = unnamed.drawFiber[2u];
        lightDepth = _e860;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e861 = metallic_5;
    let _e863 = snowCover;
    let _e866 = thin;
    thin = (_e866 * ((1f - _e861) * (1f - _e863)));
    let _e868 = thin;
    translucent = any((_e868 > vec3<f32>(0f, 0f, 0f)));
    let _e871 = shadedBase;
    let _e872 = thin;
    let _e877 = shadedBase;
    shadedBase = (_e877 / max(vec3<f32>(1f, 1f, 1f), (_e871 * (vec3(1f) + _e872))));
    let _e879 = shadedBase;
    let _e880 = thin;
    farBase = (_e879 * _e880);
    let _e883 = unnamed.camera;
    let _e885 = world;
    param_312 = (_e883.xyz - _e885);
    let _e887 = n_20;
    param_313 = _e887;
    let _e888 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_312), (&param_313));
    v_12 = _e888;
    let _e890 = unnamed.sun;
    param_314 = _e890.xyz;
    param_315 = vec3<f32>(0f, 0f, 0f);
    let _e892 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_314), (&param_315));
    l_7 = _e892;
    let _e893 = isStrand;
    if _e893 {
        let _e896 = unnamed.drawFiber[3u];
        if (_e896 > 1.5f) {
            let _e898 = strand;
            let _e899 = v_12;
            param_316 = (_e898 + (_e899 * 0.5f));
            let _e902 = strand;
            param_317 = _e902;
            let _e903 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_316), (&param_317));
            local_58 = _e903;
        } else {
            let _e904 = v_12;
            let _e905 = strand;
            let _e906 = v_12;
            let _e907 = strand;
            param_318 = (_e904 - (_e905 * dot(_e906, _e907)));
            let _e911 = n_20;
            param_319 = _e911;
            let _e912 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_318), (&param_319));
            local_58 = _e912;
        }
        let _e913 = local_58;
        n_20 = _e913;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9420_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e917 = unnamed_1.cascadeView[3u];
        phi_9420_ = (_e917 < 0.5f);
    }
    let _e920 = phi_9420_;
    phi_9428_ = _e920;
    if !(_e920) {
        let _e922 = n_20;
        let _e923 = l_7;
        phi_9428_ = (dot(_e922, _e923) > 0f);
    }
    let _e927 = phi_9428_;
    let _e928 = translucent;
    let _e930 = isSoft;
    let _e932 = isStrand;
    let _e933 = (((_e927 || _e928) || _e930) || _e932);
    phi_9440_ = _e933;
    if !(_e933) {
        let _e935 = debugView_u0028_();
        phi_9440_ = (_e935 == 9i);
    }
    let _e938 = phi_9440_;
    if _e938 {
        let _e939 = surfaceNormal;
        param_320 = _e939;
        let _e940 = n_20;
        param_321 = _e940;
        let _e941 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
        let _e942 = translucent;
        phi_9455_ = _e942;
        if _e942 {
            let _e943 = n_20;
            let _e944 = l_7;
            phi_9455_ = (dot(_e943, _e944) < 0f);
        }
        let _e948 = phi_9455_;
        if _e948 {
            let _e951 = unnamed.drawThin[3u];
            local_59 = _e951;
        } else {
            local_59 = 0f;
        }
        param_322 = _e941;
        let _e952 = dpdx_4;
        param_323 = _e952;
        let _e953 = dpdy_4;
        param_324 = _e953;
        let _e954 = depthSlope_1;
        param_325 = _e954;
        let _e955 = local_59;
        param_326 = _e955;
        let _e956 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326));
        shadow_3 = _e956;
        let _e957 = shadow_3;
        if (_e957 > 0f) {
            let _e959 = isStrand;
            if _e959 {
                let _e960 = shadedBase;
                param_327 = _e960;
                let _e961 = roughness_8;
                param_328 = _e961;
                param_329 = 1f;
                let _e962 = strand;
                param_330 = _e962;
                let _e963 = v_12;
                param_331 = _e963;
                let _e964 = l_7;
                param_332 = _e964;
                let _e965 = shadow_3;
                param_333 = _e965;
                let _e966 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333));
                direct_1 = _e966;
            } else {
                let _e967 = isSoft;
                if _e967 {
                    let _e968 = shadedBase;
                    param_334 = _e968;
                    let _e969 = a2_3;
                    param_335 = _e969;
                    param_336 = 1f;
                    let _e970 = scatter_2;
                    param_337 = _e970;
                    let _e971 = n_20;
                    param_338 = _e971;
                    let _e972 = smoothNormal_1;
                    param_339 = _e972;
                    let _e973 = v_12;
                    param_340 = _e973;
                    let _e974 = l_7;
                    param_341 = _e974;
                    let _e975 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341));
                    let _e976 = shadow_3;
                    param_342 = _e976;
                    let _e977 = scatter_2;
                    param_343 = _e977;
                    let _e978 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_342), (&param_343));
                    let _e979 = shadow_3;
                    direct_1 = (_e975 * (_e978 / vec3(_e979)));
                } else {
                    let _e983 = shadedBase;
                    param_344 = _e983;
                    let _e984 = metallic_5;
                    param_345 = _e984;
                    let _e985 = a2_3;
                    param_346 = _e985;
                    param_347 = 1f;
                    let _e986 = n_20;
                    param_348 = _e986;
                    let _e987 = v_12;
                    param_349 = _e987;
                    let _e988 = l_7;
                    param_350 = _e988;
                    let _e989 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
                    direct_1 = _e989;
                }
            }
            let _e990 = translucent;
            if _e990 {
                let _e991 = farBase;
                let _e992 = n_20;
                let _e993 = l_7;
                let _e999 = direct_1;
                direct_1 = (_e999 + (_e991 * (0.96f * max(-(dot(_e992, _e993)), 0f))));
            }
            let _e1003 = unnamed_1.skyLight[0i];
            let _e1005 = shadow_3;
            let _e1007 = direct_1;
            direct_1 = (_e1007 * (_e1003.xyz * _e1005));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1012 = unnamed_1.localLights[0i][0u];
    clustered = (_e1012 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1014 = clustered;
    if _e1014 {
        let _e1017 = unnamed_1.localLights[1i];
        grid_3 = _e1017;
        let _e1020 = unnamed_1.localLights[2i];
        slices = _e1020;
        let _e1021 = screenPosition;
        let _e1024 = screenPosition[2u];
        ndc_5 = (_e1021.xy / vec2(_e1024));
        let _e1027 = ndc_5;
        let _e1031 = grid_3;
        let _e1035 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1027 * 0.5f) + vec2(0.5f)) * _e1031.xy)), vec2<f32>(0f, 0f), (_e1035.xy - vec2(1f))));
        let _e1041 = world;
        let _e1043 = unnamed.camera;
        range_3 = length((_e1041 - _e1043.xyz));
        let _e1047 = range_3;
        let _e1049 = slices[0u];
        if (_e1047 <= _e1049) {
            local_60 = 0i;
        } else {
            let _e1051 = range_3;
            let _e1053 = slices[0u];
            let _e1057 = slices[1u];
            local_60 = i32(floor((log((_e1051 / _e1053)) * _e1057)));
        }
        let _e1061 = local_60;
        slice = _e1061;
        let _e1062 = slice;
        let _e1064 = grid_3[2u];
        if (_e1062 < i32(_e1064)) {
            let _e1067 = slice;
            let _e1069 = grid_3[1u];
            let _e1073 = tile_4[1u];
            let _e1076 = grid_3[0u];
            let _e1080 = tile_4[0u];
            cluster = ((((_e1067 * i32(_e1069)) + _e1073) * i32(_e1076)) + _e1080);
            let _e1083 = grid_3[3u];
            let _e1085 = cluster;
            param_351 = (i32(_e1083) + (_e1085 / 2i));
            let _e1088 = lightTexel_u0028_i1_u003b((&param_351));
            ranges = _e1088;
            let _e1089 = cluster;
            if ((_e1089 & 1i) == 0i) {
                let _e1092 = ranges;
                local_61 = _e1092.xy;
            } else {
                let _e1094 = ranges;
                local_61 = _e1094.zw;
            }
            let _e1096 = local_61;
            entry = _e1096;
            let _e1098 = entry[0u];
            first_4 = i32(_e1098);
            let _e1101 = entry[1u];
            count_6 = i32(_e1101);
        }
    }
    k_5 = 0i;
    loop {
        let _e1103 = k_5;
        let _e1104 = count_6;
        if (_e1103 < _e1104) {
            let _e1106 = first_4;
            let _e1107 = k_5;
            item = (_e1106 + _e1107);
            let _e1112 = unnamed_1.localLights[2i][2u];
            let _e1114 = item;
            param_352 = (i32(_e1112) + (_e1114 / 4i));
            let _e1117 = lightTexel_u0028_i1_u003b((&param_352));
            let _e1118 = item;
            let _e1119 = (_e1118 & 3i);
            i_10 = i32(select(select(select(_e1117[0i], _e1117[1i], (1i == _e1119)), _e1117[2i], (2i == _e1119)), _e1117[3i], (3i == _e1119)));
            let _e1135 = i_10;
            offset_13 = (4i * _e1135);
            let _e1137 = offset_13;
            param_353 = _e1137;
            let _e1138 = lightTexel_u0028_i1_u003b((&param_353));
            source = _e1138;
            let _e1139 = offset_13;
            param_354 = (_e1139 + 1i);
            let _e1141 = lightTexel_u0028_i1_u003b((&param_354));
            intensity_1 = _e1141;
            let _e1142 = intensity_1;
            if !(any((_e1142.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1147 = source;
            let _e1149 = world;
            delta = (_e1147.xyz - _e1149);
            let _e1151 = delta;
            let _e1152 = delta;
            d2_ = dot(_e1151, _e1152);
            let _e1155 = source[3u];
            let _e1157 = source[3u];
            r2_ = (_e1155 * _e1157);
            let _e1159 = d2_;
            let _e1161 = d2_;
            let _e1162 = r2_;
            if ((_e1159 <= 0.00000000000000000001f) || (_e1161 >= _e1162)) {
                continue;
            }
            let _e1165 = delta;
            let _e1166 = d2_;
            toward = (_e1165 * inverseSqrt(_e1166));
            let _e1170 = intensity_1[3u];
            spot_3 = (_e1170 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1173 = intensity_1[3u];
            if (abs((_e1173 - 0.5f)) > 1f) {
                let _e1180 = unnamed_1.localLights[1i][3u];
                let _e1182 = i_10;
                let _e1186 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1180) + (3i * (_e1182 - i32(_e1186))));
                let _e1191 = moreAt;
                param_355 = _e1191;
                let _e1192 = lightTexel_u0028_i1_u003b((&param_355));
                lampMore = _e1192;
                let _e1194 = lampMore[0u];
                let _e1198 = unnamed.drawLayers[0u];
                if ((i32(_e1194) & i32(_e1198)) == 0i) {
                    continue;
                }
                let _e1203 = lampMore[2u];
                isArea = (_e1203 > 0f);
                let _e1205 = isArea;
                if _e1205 {
                    spot_3 = false;
                    let _e1206 = moreAt;
                    param_356 = (_e1206 + 1i);
                    let _e1208 = lightTexel_u0028_i1_u003b((&param_356));
                    areaSide_2 = _e1208;
                    let _e1209 = moreAt;
                    param_357 = (_e1209 + 2i);
                    let _e1211 = lightTexel_u0028_i1_u003b((&param_357));
                    areaRise_2 = _e1211;
                }
            }
            let _e1212 = translucent;
            let _e1213 = isSoft;
            let _e1215 = isStrand;
            litThrough = ((_e1212 || _e1213) || _e1215);
            let _e1217 = n_20;
            let _e1218 = toward;
            let _e1221 = litThrough;
            let _e1224 = isArea;
            if (((dot(_e1217, _e1218) <= 0f) && !(_e1221)) && !(_e1224)) {
                continue;
            }
            let _e1227 = d2_;
            let _e1228 = r2_;
            ratio = (_e1227 / _e1228);
            let _e1230 = ratio;
            let _e1231 = ratio;
            cutoff = max(0f, (1f - (_e1230 * _e1231)));
            let _e1235 = cutoff;
            let _e1236 = cutoff;
            let _e1238 = d2_;
            attenuation = ((_e1235 * _e1236) / max(_e1238, 0.0001f));
            let _e1242 = lampMore[1u];
            if (_e1242 != 0f) {
                let _e1244 = d2_;
                let _e1247 = lampMore[1u];
                let _e1249 = attenuation;
                attenuation = (_e1249 * pow(max(_e1244, 0.0001f), _e1247));
            }
            let _e1251 = offset_13;
            param_358 = (_e1251 + 2i);
            let _e1253 = lightTexel_u0028_i1_u003b((&param_358));
            cone = _e1253;
            let _e1254 = offset_13;
            param_359 = (_e1254 + 3i);
            let _e1256 = lightTexel_u0028_i1_u003b((&param_359));
            settings_1 = _e1256;
            shadowSpread_1 = 1f;
            let _e1257 = spot_3;
            if _e1257 {
                let _e1258 = cone;
                let _e1260 = toward;
                angle_1 = dot(_e1258.xyz, -(_e1260));
                let _e1263 = angle_1;
                let _e1265 = cone[3u];
                if (_e1263 <= _e1265) {
                    continue;
                }
                let _e1268 = settings_1[0u];
                let _e1270 = cone[3u];
                if (_e1268 > _e1270) {
                    let _e1273 = cone[3u];
                    let _e1275 = settings_1[0u];
                    let _e1276 = angle_1;
                    let _e1278 = attenuation;
                    attenuation = (_e1278 * smoothstep(_e1273, _e1275, _e1276));
                }
                let _e1281 = cone[3u];
                let _e1283 = cone[3u];
                let _e1289 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1281 * _e1283)))) / max(0.001f, _e1289));
                let _e1292 = shadowSpread_1;
                if (_e1292 > 1f) {
                    let _e1294 = shadowSpread_1;
                    let _e1295 = angle_1;
                    shadowSpread_1 = max(1f, (_e1294 * _e1295));
                }
            }
            seen_1 = 1f;
            let _e1299 = settings_1[1u];
            if (_e1299 > 0.5f) {
                let _e1301 = d2_;
                let _e1304 = settings_1[1u];
                param_360 = _e1304;
                let _e1305 = spot_3;
                param_361 = _e1305;
                let _e1306 = source;
                param_362 = _e1306.xyz;
                let _e1308 = toward;
                param_363 = _e1308;
                param_364 = sqrt(_e1301);
                let _e1309 = shadowSpread_1;
                param_365 = _e1309;
                let _e1310 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365));
                seen_1 = _e1310;
            }
            phi_9942_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1313 = lampMore[3u];
                phi_9942_ = (_e1313 <= 0.5f);
            }
            let _e1316 = phi_9942_;
            if _e1316 {
                local_62 = 1f;
            } else {
                let _e1318 = lampMore[3u];
                let _e1321 = world;
                let _e1322 = smokeBall;
                let _e1326 = smokeBall[3u];
                let _e1327 = toward;
                let _e1330 = source;
                let _e1333 = i_10;
                param_366 = _e1333;
                param_367 = (i32(_e1318) - 1i);
                param_368 = (((_e1321 + _e1322.xyz) + (_e1327 * _e1326)) - _e1330.xyz);
                let _e1334 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_366), (&param_367), (&param_368));
                local_62 = _e1334;
            }
            let _e1335 = local_62;
            let _e1336 = seen_1;
            seen_1 = (_e1336 * _e1335);
            let _e1338 = seen_1;
            let _e1339 = attenuation;
            attenuation = (_e1339 * _e1338);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1341 = isArea;
            if _e1341 {
                let _e1342 = cone;
                let _e1344 = toward;
                if (dot(_e1342.xyz, _e1344) >= 0f) {
                    continue;
                }
                let _e1347 = delta;
                param_369 = _e1347;
                let _e1348 = areaSide_2;
                param_370 = _e1348.xyz;
                let _e1350 = areaRise_2;
                param_371 = _e1350.xyz;
                let _e1352 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371));
                areaArriving = _e1352;
                let _e1353 = areaArriving;
                solidAngle_1 = length(_e1353);
                let _e1355 = solidAngle_1;
                if (_e1355 <= 0.000000001f) {
                    continue;
                }
                let _e1357 = areaArriving;
                let _e1358 = solidAngle_1;
                toward = (_e1357 / vec3(_e1358));
                let _e1361 = d2_;
                let _e1363 = solidAngle_1;
                let _e1366 = lampMore[2u];
                let _e1368 = attenuation;
                attenuation = (_e1368 * ((max(_e1361, 0.0001f) * _e1363) / _e1366));
                let _e1370 = n_20;
                let _e1371 = toward;
                areaUpright = dot(_e1370, _e1371);
                let _e1373 = litThrough;
                if !(_e1373) {
                    let _e1375 = solidAngle_1;
                    let _e1377 = areaUpright;
                    param_372 = _e1377;
                    param_373 = (_e1375 / 3.1415927f);
                    let _e1378 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_372), (&param_373));
                    areaRisen = _e1378;
                    let _e1379 = shadedBase;
                    param_374 = _e1379;
                    let _e1380 = metallic_5;
                    param_375 = _e1380;
                    let _e1381 = roughness_8;
                    param_376 = _e1381;
                    let _e1383 = settings_1[3u];
                    param_377 = _e1383;
                    let _e1384 = n_20;
                    param_378 = _e1384;
                    let _e1385 = v_12;
                    param_379 = _e1385;
                    let _e1386 = delta;
                    param_380 = _e1386;
                    let _e1387 = areaSide_2;
                    param_381 = _e1387.xyz;
                    let _e1389 = areaRise_2;
                    param_382 = _e1389.xyz;
                    let _e1391 = cone;
                    param_383 = _e1391.xyz;
                    let _e1393 = solidAngle_1;
                    param_384 = _e1393;
                    let _e1394 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383), (&param_384));
                    lampHighlight = _e1394;
                    let _e1395 = toward;
                    let _e1396 = n_20;
                    let _e1397 = areaUpright;
                    areaLeaning = (_e1395 - (_e1396 * _e1397));
                    let _e1400 = areaLeaning;
                    areaTilt = length(_e1400);
                    let _e1402 = areaTilt;
                    if (_e1402 > 0.00001f) {
                        let _e1404 = n_20;
                        let _e1405 = areaRisen;
                        let _e1407 = areaLeaning;
                        let _e1408 = areaRisen;
                        let _e1409 = areaRisen;
                        let _e1414 = areaTilt;
                        toward = ((_e1404 * _e1405) + (_e1407 * (sqrt(max(0f, (1f - (_e1408 * _e1409)))) / _e1414)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1419 = isStrand;
            if _e1419 {
                let _e1420 = shadedBase;
                param_385 = _e1420;
                let _e1421 = roughness_8;
                param_386 = _e1421;
                let _e1423 = settings_1[3u];
                param_387 = _e1423;
                let _e1424 = strand;
                param_388 = _e1424;
                let _e1425 = v_12;
                param_389 = _e1425;
                let _e1426 = toward;
                param_390 = _e1426;
                let _e1427 = seen_1;
                param_391 = _e1427;
                let _e1428 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390), (&param_391));
                reflected = _e1428;
            } else {
                let _e1429 = isSoft;
                if _e1429 {
                    let _e1430 = shadedBase;
                    param_392 = _e1430;
                    let _e1431 = a2_3;
                    param_393 = _e1431;
                    let _e1433 = settings_1[3u];
                    param_394 = _e1433;
                    let _e1434 = scatter_2;
                    param_395 = _e1434;
                    let _e1435 = n_20;
                    param_396 = _e1435;
                    let _e1436 = smoothNormal_1;
                    param_397 = _e1436;
                    let _e1437 = v_12;
                    param_398 = _e1437;
                    let _e1438 = toward;
                    param_399 = _e1438;
                    let _e1439 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399));
                    let _e1440 = seen_1;
                    param_400 = _e1440;
                    let _e1441 = scatter_2;
                    param_401 = _e1441;
                    let _e1442 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_400), (&param_401));
                    let _e1443 = seen_1;
                    reflected = (_e1439 * (_e1442 / vec3(max(_e1443, 0.00001f))));
                } else {
                    let _e1448 = shadedBase;
                    param_402 = _e1448;
                    let _e1449 = metallic_5;
                    param_403 = _e1449;
                    let _e1450 = a2_3;
                    param_404 = _e1450;
                    let _e1452 = settings_1[3u];
                    param_405 = _e1452;
                    let _e1453 = n_20;
                    param_406 = _e1453;
                    let _e1454 = v_12;
                    param_407 = _e1454;
                    let _e1455 = toward;
                    param_408 = _e1455;
                    let _e1456 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408));
                    reflected = _e1456;
                }
            }
            let _e1457 = lampHighlight;
            let _e1458 = reflected;
            reflected = (_e1458 + _e1457);
            let _e1460 = translucent;
            if _e1460 {
                let _e1461 = farBase;
                let _e1462 = n_20;
                let _e1463 = toward;
                let _e1469 = reflected;
                reflected = (_e1469 + (_e1461 * (0.96f * max(-(dot(_e1462, _e1463)), 0f))));
            }
            let _e1471 = reflected;
            let _e1472 = intensity_1;
            let _e1475 = attenuation;
            let _e1478 = direct_1;
            direct_1 = (_e1478 + ((_e1471 * _e1472.xyz) * (_e1475 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1480 = k_5;
            k_5 = (_e1480 + 1i);
        }
    }
    let _e1482 = isStrand;
    if _e1482 {
        let _e1483 = roughness_8;
        local_63 = max(_e1483, 0.8f);
    } else {
        let _e1485 = roughness_8;
        local_63 = _e1485;
    }
    let _e1486 = shadedBase;
    param_409 = _e1486;
    let _e1487 = metallic_5;
    param_410 = _e1487;
    let _e1488 = local_63;
    param_411 = _e1488;
    let _e1489 = ao_3;
    param_412 = _e1489;
    let _e1490 = n_20;
    param_413 = _e1490;
    let _e1491 = v_12;
    param_414 = _e1491;
    let _e1492 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415));
    let _e1493 = param_415;
    reflection_2 = _e1493;
    ambient_1 = _e1492;
    let _e1494 = translucent;
    if _e1494 {
        let _e1495 = n_20;
        let _e1497 = farBase;
        param_416 = _e1497;
        param_417 = 0f;
        param_418 = 1f;
        let _e1498 = ao_3;
        param_419 = _e1498;
        param_420 = -(_e1495);
        let _e1499 = v_12;
        param_421 = _e1499;
        let _e1500 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422));
        let _e1501 = param_422;
        mirrored = _e1501;
        behind_1 = _e1500;
        let _e1502 = behind_1;
        let _e1503 = mirrored;
        let _e1505 = ambient_1;
        ambient_1 = (_e1505 + (_e1502 - _e1503));
    }
    let _e1507 = shadedBase;
    param_423 = _e1507;
    let _e1508 = metallic_5;
    param_424 = _e1508;
    let _e1509 = ao_3;
    param_425 = _e1509;
    let _e1510 = n_20;
    param_426 = _e1510;
    let _e1511 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_423), (&param_424), (&param_425), (&param_426));
    flash_1 = _e1511;
    let _e1512 = debugView_u0028_();
    view_1 = _e1512;
    let _e1513 = view_1;
    if (_e1513 != 0i) {
        let _e1515 = direct_1;
        let _e1516 = flash_1;
        let _e1520 = unnamed.sun[3u];
        let _e1522 = ambient_1;
        let _e1523 = reflection_2;
        let _e1527 = unnamed.sun[3u];
        let _e1529 = reflection_2;
        let _e1532 = unnamed.sun[3u];
        let _e1534 = view_1;
        param_427 = _e1534;
        let _e1535 = base_8;
        param_428 = _e1535.xyz;
        let _e1537 = n_20;
        param_429 = _e1537;
        let _e1538 = roughness_8;
        param_430 = _e1538;
        param_431 = ((_e1515 + _e1516) * _e1520);
        param_432 = ((_e1522 - _e1523) * _e1527);
        param_433 = (_e1529 * _e1532);
        let _e1539 = shadow_3;
        param_434 = _e1539;
        let _e1540 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433), (&param_434));
        return _e1540;
    }
    let _e1541 = flash_1;
    let _e1542 = ambient_1;
    ambient_1 = (_e1542 + _e1541);
    let _e1544 = direct_1;
    let _e1545 = ambient_1;
    let _e1547 = emission;
    param_435 = ((_e1544 + _e1545) + _e1547);
    let _e1549 = applyHaze_u0028_vf3_u003b((&param_435));
    let _e1552 = unnamed.sun[3u];
    radiance = (_e1549 * _e1552);
    let _e1555 = surfaceMode[1u];
    if (_e1555 > 0.5f) {
        let _e1557 = radiance;
        let _e1560 = clamp(_e1557, vec3(0f), vec3(65504f));
        let _e1562 = base_8[3u];
        return vec4<f32>(_e1560.x, _e1560.y, _e1560.z, _e1562);
    }
    let _e1567 = radiance;
    param_436 = _e1567;
    let _e1568 = linearToSrgb_u0028_vf3_u003b((&param_436));
    let _e1570 = base_8[3u];
    return vec4<f32>(_e1568.x, _e1568.y, _e1568.z, _e1570);
}

fn impostorDepth_u0028_f1_u003b(lift: ptr<function, f32>) -> f32 {
    var local_64: f32;

    let _e366 = cardEye_1[3u];
    if (_e366 > 8f) {
        let _e369 = gl_FragCoord_1[2u];
        local_64 = _e369;
    } else {
        let _e371 = cardEye_1[3u];
        let _e373 = cardPlace_1[3u];
        let _e375 = gl_FragCoord_1[3u];
        let _e377 = (*lift);
        local_64 = clamp((_e371 + ((_e373 * _e375) / (1f - _e377))), 0f, 1f);
    }
    let _e382 = local_64;
    return _e382;
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e366 = (*p_15);
    let _e369 = unnamed.impostorTile[0u];
    let _e373 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e366 * _e369) / vec3((6f * _e373))))) + vec3(512i));
    let _e382 = cell_4[0u];
    let _e386 = cell_4[1u];
    let _e391 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e382) * 2654435761u) ^ (bitcast<u32>(_e386) * 2246822519u)) ^ (bitcast<u32>(_e391) * 3266489917u));
    let _e395 = h_8;
    let _e396 = h_8;
    h_8 = ((_e395 ^ (_e396 >> u32(15i))) * 2146121005u);
    let _e401 = h_8;
    let _e402 = h_8;
    h_8 = ((_e401 ^ (_e402 >> u32(14i))) * 2221713035u);
    let _e407 = h_8;
    let _e408 = h_8;
    return (f32(((_e407 ^ (_e408 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_14: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e367 = (*lod);
    let _e372 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e367)))) / _e372.xy);
    let _e376 = (*cell_5);
    let _e377 = (*at_14);
    let _e378 = inset;
    let _e379 = inset;
    let _e386 = unnamed.impostorShape[1u];
    let _e389 = unnamed.impostorShape[2u];
    let _e392 = unnamed.impostorTile[3u];
    return ((_e376 + clamp(_e377, _e378, (vec2(1f) - _e379))) / vec2<f32>(_e386, (_e389 * (1f + _e392))));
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
    var bits: f32;
    var part_2: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_10669_: bool;
    var phi_10703_: bool;
    var phi_10709_: bool;
    var phi_10728_: bool;
    var phi_10738_: bool;
    var phi_10827_: bool;

    let _e404 = (*view_2)[3u];
    if (_e404 <= 0f) {
        return;
    }
    let _e406 = (*view_2);
    d_25 = _e406.xyz;
    let _e409 = d_25[2u];
    let _e411 = d_25[0u];
    right = normalize(vec3<f32>(_e409, 0f, -(_e411)));
    let _e415 = d_25;
    let _e416 = right;
    up_1 = cross(_e415, _e416);
    let _e418 = d_25;
    level_6 = length(_e418.xz);
    let _e423 = unnamed.impostorCenter[3u];
    wide = _e423;
    let _e426 = unnamed.impostorShape[0u];
    tall = _e426;
    let _e427 = wide;
    let _e428 = tall;
    let _e429 = level_6;
    let _e431 = wide;
    let _e433 = d_25[1u];
    size_6 = vec2<f32>(_e427, ((_e428 * _e429) + (_e431 * _e433)));
    let _e437 = wide;
    let _e438 = level_6;
    let _e440 = tall;
    let _e442 = d_25[1u];
    deep = ((_e437 * _e438) + (_e440 * _e442));
    let _e445 = (*toward_1);
    let _e446 = d_25;
    lean_1 = max(dot(_e445, _e446), 0.3f);
    let _e449 = cardPlace_1;
    let _e451 = right;
    let _e453 = cardPlace_1;
    let _e455 = up_1;
    at_15 = vec2<f32>(dot(_e449.xyz, _e451), dot(_e453.xyz, _e455));
    let _e458 = (*toward_1);
    let _e459 = right;
    let _e461 = (*toward_1);
    let _e462 = up_1;
    along_1 = vec2<f32>(dot(_e458, _e459), dot(_e461, _e462));
    let _e465 = at_15;
    let _e467 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e465) / _e467));
    let _e470 = uv_10;
    param_437 = _e470;
    let _e471 = (*cell_6);
    param_438 = _e471;
    let _e472 = (*lod_1);
    param_439 = _e472;
    let _e473 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_437), (&param_438), (&param_439));
    let _e474 = (*lod_1);
    let _e475 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e473, _e474);
    depth_2 = ((_e475.z * 2f) - 1f);
    let _e479 = depth_2;
    let _e480 = deep;
    let _e482 = cardPlace_1;
    let _e484 = d_25;
    let _e487 = lean_1;
    reach_4 = (((_e479 * _e480) - dot(_e482.xyz, _e484)) / _e487);
    let _e489 = at_15;
    let _e490 = along_1;
    let _e491 = reach_4;
    let _e495 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e489 + (_e490 * _e491))) / _e495));
    let _e498 = uv_10;
    let _e500 = any((_e498 < vec2<f32>(0f, 0f)));
    phi_10669_ = _e500;
    if !(_e500) {
        let _e502 = uv_10;
        phi_10669_ = any((_e502 > vec2<f32>(1f, 1f)));
    }
    let _e506 = phi_10669_;
    if _e506 {
        return;
    }
    let _e507 = uv_10;
    place_1 = _e507;
    let _e508 = uv_10;
    param_440 = _e508;
    let _e509 = (*cell_6);
    param_441 = _e509;
    let _e510 = (*lod_1);
    param_442 = _e510;
    let _e511 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_440), (&param_441), (&param_442));
    uv_10 = _e511;
    let _e512 = uv_10;
    let _e513 = (*lod_1);
    let _e514 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e512, _e513);
    base_9 = _e514;
    order = 0f;
    let _e516 = cardAutumn_1[3u];
    let _e517 = (_e516 < 1f);
    phi_10703_ = _e517;
    if !(_e517) {
        let _e520 = viewColumns_1[3u];
        phi_10703_ = (_e520 > 0f);
    }
    let _e523 = phi_10703_;
    phi_10709_ = _e523;
    if _e523 {
        let _e525 = base_9[3u];
        phi_10709_ = (_e525 > 0f);
    }
    let _e528 = phi_10709_;
    if _e528 {
        let _e529 = cardPlace_1;
        let _e531 = (*toward_1);
        let _e532 = reach_4;
        param_443 = (_e529.xyz + (_e531 * _e532));
        let _e535 = impostorOrder_u0028_vf3_u003b((&param_443));
        order = _e535;
    }
    let _e537 = cardAutumn_1[3u];
    let _e538 = (_e537 < 1f);
    phi_10728_ = _e538;
    if _e538 {
        let _e540 = base_9[3u];
        phi_10728_ = (_e540 > 0f);
    }
    let _e543 = phi_10728_;
    phi_10738_ = _e543;
    if _e543 {
        let _e544 = order;
        let _e548 = cardAutumn_1[3u];
        phi_10738_ = (((_e544 * 0.998f) + 0.001f) >= _e548);
    }
    let _e551 = phi_10738_;
    if _e551 {
        let _e552 = (*cell_6);
        let _e555 = unnamed.impostorShape[2u];
        let _e558 = place_1;
        param_444 = _e558;
        param_445 = (_e552 + vec2<f32>(0f, _e555));
        let _e559 = (*lod_1);
        param_446 = _e559;
        let _e560 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_444), (&param_445), (&param_446));
        uv_10 = _e560;
        let _e561 = uv_10;
        let _e562 = (*lod_1);
        let _e563 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e561, _e562);
        base_9 = _e563;
    }
    let _e565 = (*view_2)[3u];
    let _e567 = base_9[3u];
    weight_1 = (_e565 * _e567);
    let _e569 = weight_1;
    if (_e569 <= 0f) {
        return;
    }
    let _e571 = weight_1;
    let _e573 = (*sum).alpha;
    (*sum).alpha = (_e573 + _e571);
    let _e576 = weight_1;
    let _e577 = reach_4;
    let _e580 = (*sum).reach;
    (*sum).reach = (_e580 + (_e576 * _e577));
    let _e583 = uv_10;
    let _e584 = (*lod_1);
    let _e585 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e583, _e584);
    shape_2 = _e585;
    let _e586 = shape_2;
    tilt = ((_e586.xy * 2f) - vec2(1f));
    let _e593 = unnamed.impostorSway[3u];
    bits = (_e593 - (floor((_e593 / 4f)) * 4f));
    let _e598 = bits;
    part_2 = select(vec2<f32>(1f, 1f), vec2<f32>(1f, 0.5f), vec2((_e598 >= 2f)));
    let _e602 = uv_10;
    let _e603 = part_2;
    let _e605 = (*lod_1);
    let _e608 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, (_e602 * _e603), max((_e605 - 1f), 0f));
    rough = _e608;
    let _e609 = bits;
    let _e610 = (_e609 >= 2f);
    phi_10827_ = _e610;
    if _e610 {
        let _e614 = unnamed_1.weatherData[0i][2u];
        let _e618 = unnamed_1.weatherData[1i][1u];
        phi_10827_ = ((_e614 + _e618) > 0f);
    }
    let _e622 = phi_10827_;
    if _e622 {
        let _e623 = weight_1;
        let _e624 = uv_10;
        let _e625 = part_2;
        let _e628 = (*lod_1);
        let _e631 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, ((_e624 * _e625) + vec2<f32>(0f, 0.5f)), max((_e628 - 1f), 0f));
        let _e635 = snowShare;
        snowShare = (_e635 + (_e623 * (_e631.x - 1f)));
    }
    let _e638 = viewColumns_1[3u];
    let _e640 = viewRows_1[3u];
    if ((_e638 + _e640) > 0f) {
        let _e644 = viewColumns_1[3u];
        let _e646 = order;
        turned = clamp(((_e644 * 1.6f) - (0.6f * (1f - _e646))), 0f, 1f);
        let _e652 = viewRows_1[3u];
        let _e655 = cardAutumn_1;
        let _e657 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e652)), _e655.xyz, vec3(_e657));
        let _e660 = leaf;
        let _e662 = rough[3u];
        let _e665 = base_9;
        let _e667 = (_e665.xyz * mix(vec3<f32>(1f, 1f, 1f), _e660, vec3(_e662)));
        base_9[0u] = _e667.x;
        base_9[1u] = _e667.y;
        base_9[2u] = _e667.z;
    }
    let _e674 = weight_1;
    let _e675 = base_9;
    let _e679 = (*sum).color;
    (*sum).color = (_e679 + (_e675.xyz * _e674));
    let _e682 = weight_1;
    let _e683 = right;
    let _e685 = tilt[0u];
    let _e687 = up_1;
    let _e689 = tilt[1u];
    let _e692 = d_25;
    let _e693 = tilt;
    let _e694 = tilt;
    let _e703 = (*sum).normal;
    (*sum).normal = (_e703 + ((((_e683 * _e685) + (_e687 * _e689)) + (_e692 * sqrt(max(0f, (1f - dot(_e693, _e694)))))) * _e682));
    let _e706 = weight_1;
    let _e707 = rough;
    let _e708 = _e707.xyz;
    let _e710 = shape_2[3u];
    let _e717 = (*sum).material;
    (*sum).material = (_e717 + (vec4<f32>(_e708.x, _e708.y, _e708.z, _e710) * _e706));
    return;
}

fn impostorFront_u0028_() -> f32 {
    var ray_2: vec3<f32>;
    var range_4: f32;
    var reach_5: f32;
    var i_11: i32;
    var view_3: vec4<f32>;
    var local_65: vec4<f32>;
    var deep_1: f32;
    var param_447: f32;

    let _e371 = cardEye_1;
    let _e373 = cardPlace_1;
    ray_2 = (_e371.xyz - _e373.xyz);
    let _e376 = ray_2;
    range_4 = length(_e376);
    reach_5 = -1000000000f;
    i_11 = 0i;
    loop {
        let _e378 = i_11;
        if (_e378 < 3i) {
            let _e380 = i_11;
            if (_e380 == 0i) {
                let _e382 = view0_1;
                local_65 = _e382;
            } else {
                let _e383 = i_11;
                let _e385 = view1_1;
                let _e386 = view2_1;
                local_65 = select(_e386, _e385, vec4((_e383 == 1i)));
            }
            let _e389 = local_65;
            view_3 = _e389;
            let _e391 = view_3[3u];
            if (_e391 <= 0f) {
                continue;
            }
            let _e395 = unnamed.impostorCenter[3u];
            let _e396 = view_3;
            let _e402 = unnamed.impostorShape[0u];
            let _e404 = view_3[1u];
            deep_1 = ((_e395 * length(_e396.xz)) + (_e402 * _e404));
            let _e407 = reach_5;
            let _e408 = deep_1;
            let _e409 = cardPlace_1;
            let _e411 = view_3;
            let _e415 = ray_2;
            let _e416 = range_4;
            let _e419 = view_3;
            reach_5 = max(_e407, ((_e408 - dot(_e409.xyz, _e411.xyz)) / max(dot((_e415 / vec3(_e416)), _e419.xyz), 0.3f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e425 = i_11;
            i_11 = (_e425 + 1i);
        }
    }
    let _e427 = reach_5;
    let _e428 = range_4;
    param_447 = min((_e427 / _e428), 0.95f);
    let _e431 = impostorDepth_u0028_f1_u003b((&param_447));
    return min((_e431 * 1.0001f), 1f);
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var nearest_2: f32;
    var local_66: f32;
    var texels: vec2<f32>;
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var ray_3: vec3<f32>;
    var range_5: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_448: vec4<f32>;
    var param_449: vec2<f32>;
    var param_450: vec3<f32>;
    var param_451: f32;
    var param_452: ImpostorPoint;
    var param_453: vec4<f32>;
    var param_454: vec2<f32>;
    var param_455: vec3<f32>;
    var param_456: f32;
    var param_457: ImpostorPoint;
    var param_458: vec4<f32>;
    var param_459: vec2<f32>;
    var param_460: vec3<f32>;
    var param_461: f32;
    var param_462: ImpostorPoint;
    var share_3: f32;
    var param_463: f32;

    let _e397 = unnamed_1.reflectionData[3i][2u];
    if (_e397 > 0.5f) {
        let _e399 = gl_FragCoord_1;
        let _e402 = textureLoad(sceneDepthTexture, vec2<i32>(_e399.xy), 0i);
        local_66 = _e402.x;
    } else {
        local_66 = 0f;
    }
    let _e404 = local_66;
    nearest_2 = _e404;
    let _e405 = impostorFront_u0028_();
    let _e406 = nearest_2;
    if (_e405 < _e406) {
        discard;
    }
    let _e409 = unnamed.impostorTile;
    let _e414 = unnamed.impostorCenter[3u];
    let _e417 = unnamed.impostorShape[0u];
    texels = ((_e409.xy * 0.5f) / vec2<f32>(_e414, _e417));
    let _e420 = cardPlace_1;
    let _e422 = dpdx(_e420.xyz);
    dx_2 = _e422;
    let _e423 = cardPlace_1;
    let _e425 = dpdy(_e423.xyz);
    dy_1 = _e425;
    let _e426 = dx_2;
    let _e427 = dx_2;
    let _e429 = dy_1;
    let _e430 = dy_1;
    let _e437 = texels[0u];
    let _e439 = texels[1u];
    let _e446 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e426, _e427), dot(_e429, _e430)), 0.000000000001f))) + log2(max(_e437, _e439))) - 0.5f), 0f, _e446);
    let _e448 = cardEye_1;
    let _e450 = cardPlace_1;
    ray_3 = (_e448.xyz - _e450.xyz);
    let _e453 = ray_3;
    range_5 = length(_e453);
    let _e455 = ray_3;
    let _e456 = range_5;
    toward_2 = (_e455 / vec3(_e456));
    snowShare = 0f;
    let _e461 = unnamed.impostorSway[3u];
    keptSpecular = (1f - (_e461 - (floor((_e461 / 2f)) * 2f)));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e468 = viewColumns_1[0u];
    let _e470 = viewRows_1[0u];
    let _e472 = view0_1;
    param_448 = _e472;
    param_449 = vec2<f32>(_e468, _e470);
    let _e473 = toward_2;
    param_450 = _e473;
    let _e474 = lod_2;
    param_451 = _e474;
    let _e475 = sum_1;
    param_452 = _e475;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_448), (&param_449), (&param_450), (&param_451), (&param_452));
    let _e476 = param_452;
    sum_1 = _e476;
    let _e478 = sum_1.alpha;
    let _e480 = view1_1[3u];
    let _e483 = view2_1[3u];
    if (((_e478 + _e480) + _e483) >= 0.49f) {
        let _e487 = viewColumns_1[1u];
        let _e489 = viewRows_1[1u];
        let _e491 = view1_1;
        param_453 = _e491;
        param_454 = vec2<f32>(_e487, _e489);
        let _e492 = toward_2;
        param_455 = _e492;
        let _e493 = lod_2;
        param_456 = _e493;
        let _e494 = sum_1;
        param_457 = _e494;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_453), (&param_454), (&param_455), (&param_456), (&param_457));
        let _e495 = param_457;
        sum_1 = _e495;
    }
    let _e497 = sum_1.alpha;
    let _e499 = view2_1[3u];
    if ((_e497 + _e499) >= 0.49f) {
        let _e503 = viewColumns_1[2u];
        let _e505 = viewRows_1[2u];
        let _e507 = view2_1;
        param_458 = _e507;
        param_459 = vec2<f32>(_e503, _e505);
        let _e508 = toward_2;
        param_460 = _e508;
        let _e509 = lod_2;
        param_461 = _e509;
        let _e510 = sum_1;
        param_462 = _e510;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_458), (&param_459), (&param_460), (&param_461), (&param_462));
        let _e511 = param_462;
        sum_1 = _e511;
    }
    let _e513 = sum_1.alpha;
    share_3 = (1f / max(_e513, 0.001f));
    let _e517 = sum_1.color;
    let _e518 = share_3;
    (*color) = (_e517 * _e518);
    let _e520 = snowShare;
    let _e521 = share_3;
    keptSnow = clamp((1f + (_e520 * _e521)), 0f, 1f);
    let _e526 = sum_1.normal;
    (*normal_1) = _e526;
    let _e528 = sum_1.material;
    let _e529 = share_3;
    (*material) = (_e528 * _e529);
    let _e531 = cardPlace_1;
    let _e533 = toward_2;
    let _e535 = sum_1.reach;
    let _e536 = share_3;
    (*point) = (_e531.xyz + (_e533 * (_e535 * _e536)));
    let _e541 = sum_1.reach;
    let _e542 = share_3;
    let _e544 = range_5;
    cardLift = min(((_e541 * _e542) / _e544), 0.95f);
    let _e547 = cardLift;
    param_463 = _e547;
    let _e548 = impostorDepth_u0028_f1_u003b((&param_463));
    gl_FragDepth = _e548;
    let _e549 = gl_FragDepth;
    gl_FragDepth = min((_e549 * 1.000001f), 1f);
    let _e552 = gl_FragDepth;
    let _e553 = nearest_2;
    if (_e552 < _e553) {
        discard;
    }
    let _e555 = gl_FragDepth;
    let _e557 = gl_FragCoord_1[2u];
    gl_FragDepth = min(_e555, _e557);
    let _e560 = sum_1.alpha;
    return _e560;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_67: vec3<f32>;
    var param_464: vec3<f32>;
    var param_465: vec3<f32>;
    var param_466: vec4<f32>;
    var param_467: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_468: vec3<f32>;
    var param_469: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    keptSpecular = 1f;
    keptSnow = 1f;
    snowCover = 0f;
    mirrorShare = 0f;
    let _e373 = gl_FragCoord_1;
    let _e376 = unnamed.pixelToNdc;
    let _e380 = unnamed.pixelToNdc;
    let _e382 = ((_e373.xy * _e376.xy) + _e380.zw);
    let _e385 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e382.x, _e382.y, 1f, _e385);
    let _e390 = unnamed.drawMaterial;
    surfaceMode = _e390;
    let _e392 = unnamed.drawFactors;
    metalRoughOcclusion = _e392;
    let _e394 = unnamed.drawRegion;
    mapRegion = _e394;
    let _e395 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_464), (&param_465), (&param_466), (&param_467));
    let _e396 = param_464;
    albedo[0u] = _e396.x;
    albedo[1u] = _e396.y;
    albedo[2u] = _e396.z;
    let _e403 = param_465;
    facing_3 = _e403;
    let _e404 = param_466;
    bakedMaterial = _e404;
    let _e405 = param_467;
    local_67 = _e405;
    if (_e395 < 0.49f) {
        discard;
    }
    let _e407 = albedo;
    let _e409 = instanceTint_1;
    let _e410 = (_e407.xyz * _e409);
    albedo = vec4<f32>(_e410.x, _e410.y, _e410.z, 1f);
    let _e415 = turn0_1;
    let _e416 = _e415.xyz;
    let _e417 = turn1_1;
    let _e418 = _e417.xyz;
    let _e419 = turn2_1;
    let _e420 = _e419.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e416.x, _e416.y, _e416.z), vec3<f32>(_e418.x, _e418.y, _e418.z), vec3<f32>(_e420.x, _e420.y, _e420.z));
    let _e435 = turn0_1[3u];
    let _e437 = turn1_1[3u];
    let _e439 = turn2_1[3u];
    let _e441 = turn;
    let _e443 = unnamed.impostorCenter;
    let _e445 = local_67;
    let _e449 = swayed_1;
    world = ((vec3<f32>(_e435, _e437, _e439) + (_e441 * (_e443.xyz + _e445))) + _e449);
    let _e452 = turn[0];
    let _e454 = turn[0];
    let _e457 = turn[1];
    let _e459 = turn[1];
    let _e462 = turn[2];
    let _e464 = turn[2];
    lengths = vec3<f32>(dot(_e452, _e454), dot(_e457, _e459), dot(_e462, _e464));
    let _e467 = turn;
    let _e468 = facing_3;
    let _e469 = lengths;
    param_468 = (_e467 * (_e468 / max(_e469, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_469 = vec3<f32>(0f, 1f, 0f);
    let _e473 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_468), (&param_469));
    surfaceNormal = _e473;
    let _e474 = physicalColor_u0028_();
    pixel = _e474;
    let _e475 = debugView_u0028_();
    if (_e475 == 0i) {
        let _e477 = softEdge_u0028_();
        let _e479 = pixel[3u];
        pixel[3u] = (_e479 * _e477);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_21: ptr<function, vec3<f32>>, l_8: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_6: f32;
    var size_7: vec2<f32>;
    var origin_3: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area_3: f32;
    var local_68: vec3<f32>;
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
    var phi_1756_: bool;
    var phi_1764_: bool;
    var phi_1810_: bool;
    var phi_1951_: bool;
    var phi_1958_: bool;
    var phi_2011_: bool;

    let _e396 = unnamed_1.cascadeSettings[2u];
    reach_6 = _e396;
    let _e399 = unnamed.drawThin[3u];
    let _e400 = reach_6;
    if (_e399 >= _e400) {
        return 1f;
    }
    let _e402 = reach_6;
    let _e404 = (NO_CONTACT_SHADOWS || (_e402 <= 0f));
    phi_1756_ = _e404;
    if !(_e404) {
        let _e408 = unnamed.drawLayers[1u];
        phi_1756_ = (_e408 > 0.5f);
    }
    let _e411 = phi_1756_;
    phi_1764_ = _e411;
    if !(_e411) {
        let _e413 = (*n_21);
        let _e414 = (*l_8);
        phi_1764_ = (dot(_e413, _e414) <= 0f);
    }
    let _e418 = phi_1764_;
    if _e418 {
        return 1f;
    }
    let _e419 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e419));
    let _e423 = unnamed_1.cameraViewProjection;
    let _e424 = (*p_16);
    origin_3 = (_e423 * vec4<f32>(_e424.x, _e424.y, _e424.z, 1f));
    let _e431 = unnamed_1.cameraViewProjection;
    let _e432 = (*l_8);
    let _e433 = reach_6;
    let _e434 = (_e432 * _e433);
    delta_1 = (_e431 * vec4<f32>(_e434.x, _e434.y, _e434.z, 0f));
    let _e440 = origin_3;
    let _e441 = delta_1;
    end = (_e440 + _e441);
    let _e444 = origin_3[3u];
    let _e445 = (_e444 <= 0f);
    phi_1810_ = _e445;
    if !(_e445) {
        let _e448 = end[3u];
        phi_1810_ = (_e448 <= 0f);
    }
    let _e451 = phi_1810_;
    if _e451 {
        return 1f;
    }
    let _e452 = origin_3;
    let _e455 = origin_3[3u];
    screen = (_e452.xy / vec2(_e455));
    let _e458 = end;
    let _e461 = end[3u];
    let _e464 = screen;
    let _e466 = size_7;
    pixels = length((((_e458.xy / vec2(_e461)) - _e464) * (_e466 * 0.5f)));
    let _e470 = pixels;
    if (_e470 <= 1f) {
        return 1f;
    }
    let _e472 = pixels;
    weight_2 = smoothstep(1f, 4f, _e472);
    let _e474 = (*dpdx_5);
    let _e475 = (*dpdy_5);
    plane_12 = cross(_e474, _e475);
    let _e477 = plane_12;
    let _e478 = plane_12;
    area_3 = dot(_e477, _e478);
    let _e480 = area_3;
    if (_e480 > 0.00000000000000000001f) {
        let _e482 = plane_12;
        let _e483 = area_3;
        local_68 = (_e482 * inverseSqrt(_e483));
    } else {
        let _e486 = (*n_21);
        local_68 = _e486;
    }
    let _e487 = local_68;
    plane_12 = _e487;
    let _e488 = plane_12;
    let _e489 = (*l_8);
    if (dot(_e488, _e489) < 0f) {
        let _e492 = plane_12;
        plane_12 = -(_e492);
    }
    let _e494 = reach_6;
    let _e496 = (*dpdx_5);
    let _e498 = (*dpdy_5);
    clearance = max((0.01f * _e494), (0.1f * min(length(_e496), length(_e498))));
    let _e503 = origin_3;
    let _e505 = unnamed_1.cameraViewProjection;
    let _e506 = plane_12;
    let _e507 = reach_6;
    let _e509 = (_e506 * (0.02f * _e507));
    start_3 = (_e503 + (_e505 * vec4<f32>(_e509.x, _e509.y, _e509.z, 0f)));
    k_6 = 1i;
    loop {
        let _e516 = k_6;
        if (_e516 <= 8i) {
            let _e518 = k_6;
            t_3 = (f32(_e518) / 8f);
            let _e521 = t_3;
            let _e522 = reach_6;
            let _e526 = unnamed.drawThin[3u];
            if ((_e521 * _e522) <= _e526) {
                continue;
            }
            let _e528 = start_3;
            let _e529 = delta_1;
            let _e530 = t_3;
            clip_4 = (_e528 + (_e529 * _e530));
            let _e534 = clip_4[3u];
            if (_e534 <= 0f) {
                break;
            }
            let _e536 = clip_4;
            let _e539 = clip_4[3u];
            ndc_6 = (_e536.xyz / vec3(_e539));
            let _e542 = ndc_6;
            let _e546 = any((abs(_e542.xy) > vec2<f32>(1f, 1f)));
            phi_1951_ = _e546;
            if !(_e546) {
                let _e549 = ndc_6[2u];
                phi_1951_ = (_e549 < 0f);
            }
            let _e552 = phi_1951_;
            phi_1958_ = _e552;
            if !(_e552) {
                let _e555 = ndc_6[2u];
                phi_1958_ = (_e555 > 1f);
            }
            let _e558 = phi_1958_;
            if _e558 {
                break;
            }
            let _e559 = ndc_6;
            let _e564 = size_7;
            let _e566 = size_7;
            let _e573 = size_7;
            uv_11 = ((floor(clamp((((_e559.xy * 0.5f) + vec2(0.5f)) * _e564), vec2<f32>(0f, 0f), (_e566 - vec2(1f)))) + vec2(0.5f)) / _e573);
            let _e575 = uv_11;
            center_3 = ((_e575 * 2f) - vec2(1f));
            let _e580 = uv_11[1u];
            uv_11[1u] = (1f - _e580);
            let _e583 = uv_11;
            let _e584 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e583, 0f);
            d_26 = _e584.x;
            let _e586 = d_26;
            let _e588 = ndc_6[2u];
            if (_e586 <= _e588) {
                continue;
            }
            let _e592 = unnamed.drawLayers[3u];
            let _e593 = (_e592 > 0.5f);
            phi_2011_ = _e593;
            if _e593 {
                let _e594 = d_26;
                phi_2011_ = ((bitcast<u32>(_e594) & 1u) != 0u);
            }
            let _e599 = phi_2011_;
            if _e599 {
                continue;
            }
            let _e600 = uv_11;
            let _e601 = size_7;
            let _e603 = gl_FragCoord_1;
            offset_14 = ((_e600 * _e601) - _e603.xy);
            let _e606 = cardDepth_u0028_();
            let _e607 = (*depthSlope_2);
            let _e608 = offset_14;
            expected = (_e606 + dot(_e607, _e608));
            let _e611 = d_26;
            let _e612 = expected;
            let _e615 = cardDepth_u0028_();
            let _e619 = offset_14[0u];
            let _e623 = offset_14[1u];
            if (abs((_e611 - _e612)) <= ((0.0000001f + (0.000002f * _e615)) * ((1f + abs(_e619)) + abs(_e623)))) {
                continue;
            }
            let _e629 = unnamed_1.cameraInverse;
            let _e630 = center_3;
            let _e631 = d_26;
            hit_3 = (_e629 * vec4<f32>(_e630.x, _e630.y, _e631, 1f));
            let _e637 = hit_3[3u];
            let _e638 = hit_3;
            let _e641 = (_e638.xyz / vec3(_e637));
            hit_3[0u] = _e641.x;
            hit_3[1u] = _e641.y;
            hit_3[2u] = _e641.z;
            let _e648 = hit_3;
            let _e650 = (*p_16);
            let _e652 = plane_12;
            let _e654 = clearance;
            if (dot((_e648.xyz - _e650), _e652) <= _e654) {
                continue;
            }
            let _e656 = (*p_16);
            let _e657 = plane_12;
            let _e659 = (*l_8);
            let _e660 = t_3;
            let _e663 = reach_6;
            q_16 = (_e656 + (((_e657 * 0.02f) + (_e659 * _e660)) * _e663));
            let _e667 = unnamed.camera;
            let _e669 = q_16;
            let _e672 = unnamed.camera;
            let _e674 = hit_3;
            gap_5 = (distance(_e667.xyz, _e669) - distance(_e672.xyz, _e674.xyz));
            let _e678 = gap_5;
            let _e679 = reach_6;
            let _e682 = gap_5;
            let _e683 = reach_6;
            if ((_e678 > (0.01f * _e679)) && (_e682 < _e683)) {
                let _e686 = k_6;
                let _e690 = weight_2;
                return mix(1f, (f32((_e686 - 1i)) / 8f), _e690);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e692 = k_6;
            k_6 = (_e692 + 1i);
        }
    }
    return 1f;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) cardWorld: vec3<f32>, @location(0) @interpolate(flat) instanceTint: vec3<f32>, @location(3) @interpolate(flat) turn0_: vec4<f32>, @location(4) @interpolate(flat) turn1_: vec4<f32>, @location(5) @interpolate(flat) turn2_: vec4<f32>, @location(2) swayed: vec3<f32>, @location(6) cardPlace: vec4<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> FragmentOutput {
    gl_FragCoord_1 = gl_FragCoord;
    cardWorld_1 = cardWorld;
    instanceTint_1 = instanceTint;
    turn0_1 = turn0_;
    turn1_1 = turn1_;
    turn2_1 = turn2_;
    swayed_1 = swayed;
    cardPlace_1 = cardPlace;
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
