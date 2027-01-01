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
@id(16) override NO_CLEAR_COAT: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(17) override NO_LAMP_PATTERNS: bool = false;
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

    let _e379 = screenPosition[3u];
    reach = _e379;
    let _e380 = reach;
    if (_e380 <= 0f) {
        return 1f;
    }
    let _e382 = screenPosition;
    let _e385 = screenPosition[2u];
    ndc = (_e382.xy / vec2(_e385));
    let _e388 = ndc;
    uv = ((_e388 * 0.5f) + vec2(0.5f));
    let _e393 = uv[1u];
    uv[1u] = (1f - _e393);
    let _e396 = uv;
    let _e397 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e396, 0f);
    d = _e397.x;
    let _e399 = d;
    if (_e399 <= 0f) {
        return 1f;
    }
    let _e402 = unnamed_1.cameraInverse;
    let _e403 = ndc;
    let _e404 = d;
    hit = (_e402 * vec4<f32>(_e403.x, _e403.y, _e404, 1f));
    let _e410 = hit[3u];
    let _e411 = hit;
    let _e414 = (_e411.xyz / vec3(_e410));
    hit[0u] = _e414.x;
    hit[1u] = _e414.y;
    hit[2u] = _e414.z;
    let _e421 = hit;
    let _e423 = world;
    behind = (_e421.xyz - _e423);
    let _e425 = behind;
    let _e426 = world;
    let _e428 = unnamed.camera;
    if (dot(_e425, (_e426 - _e428.xyz)) > 0f) {
        let _e433 = behind;
        local = length(_e433);
    } else {
        local = 0f;
    }
    let _e435 = local;
    gap = _e435;
    let _e436 = reach;
    let _e437 = gap;
    return smoothstep(0f, _e436, _e437);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e371 = surfaceMode[3u];
    return i32(_e371);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e371 = (*c);
    (*c) = clamp(_e371, vec3(0f), vec3(1f));
    let _e375 = (*c);
    let _e380 = (*c);
    let _e382 = (*c);
    return select(((pow(_e375, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e380 * 12.92f), (_e382 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e371 = (*c_1);
    let _e377 = (*c_1);
    let _e380 = (*c_1);
    return select(pow(((_e371 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e377 / vec3(12.92f)), (_e380 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e373 = unnamed_1.hazeColors[1i];
    let _e375 = (*light);
    let _e378 = (*light);
    return (_e373.xyz * ((0.42f * pow(_e375, 38f)) + (0.29f * pow(_e378, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e374 = unnamed.sun;
    let _e377 = unnamed.sun;
    if (dot(_e374.xyz, _e377.xyz) > 0.00000000000000000001f) {
        let _e381 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e381, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e385 = local_1;
    away = _e385;
    let _e387 = unnamed.fog;
    let _e391 = unnamed_1.hazeColors[0i];
    let _e393 = away;
    return mix(_e387.xyz, _e391.xyz, vec3(_e393));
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

    let _e381 = unnamed.fog[3u];
    if (_e381 <= 0f) {
        let _e383 = (*c_2);
        return _e383;
    }
    let _e384 = world;
    let _e386 = unnamed.camera;
    path = (_e384 - _e386.xyz);
    let _e389 = path;
    dist = length(_e389);
    let _e391 = path;
    let _e392 = dist;
    let _e397 = unnamed.sun;
    light_2 = max(0f, dot((_e391 / vec3(max(_e392, 0.001f))), _e397.xyz));
    let _e403 = unnamed.fog[3u];
    let _e405 = dist;
    let _e410 = world[1u];
    air = (1f - exp(((-(_e403) * max(0f, (_e405 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e410 * 0.05f)), 0f, 1f))))));
    let _e419 = light_2;
    param = _e419;
    let _e420 = hazeColor_u0028_f1_u003b((&param));
    let _e421 = light_2;
    param_1 = _e421;
    let _e422 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e420 + _e422);
    let _e424 = (*c_2);
    let _e425 = airColor;
    param_2 = _e425;
    let _e426 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e427 = air;
    return mix(_e424, _e426, vec3(_e427));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e374 = unnamed_1.bakedLight[0i];
    let _e377 = (*x);
    let _e378 = (*y);
    let _e381 = textureLoad(environmentMapTexture, (vec2<i32>(_e374.xy) + vec2<i32>(_e377, _e378)), 0i);
    return _e381;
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
    var phi_5143_: bool;
    var phi_5150_: bool;

    let _e393 = unnamed_1.bakedLight[3i];
    count = vec3<i32>(_e393.xyz);
    phi_5143_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e400 = unnamed_1.bakedLight[0i][2u];
        phi_5143_ = (_e400 < 0.5f);
    }
    let _e403 = phi_5143_;
    phi_5150_ = _e403;
    if !(_e403) {
        let _e406 = count[0u];
        phi_5150_ = (_e406 < 1i);
    }
    let _e409 = phi_5150_;
    if _e409 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e410 = world;
    let _e413 = unnamed_1.bakedLight[1i];
    let _e418 = unnamed_1.bakedLight[2i];
    cell = ((_e410 - _e413.xyz) / _e418.xyz);
    let _e421 = count;
    last = vec3<f32>((_e421 - vec3(1i)));
    let _e425 = cell;
    let _e427 = cell;
    let _e428 = last;
    beyond = max(-(_e425), (_e427 - _e428));
    let _e432 = beyond[0u];
    let _e434 = beyond[1u];
    let _e436 = beyond[2u];
    if (max(_e432, max(_e434, _e436)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e440 = cell;
    let _e444 = last;
    at = vec3<i32>(clamp(floor((_e440 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e444));
    let _e450 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e450) / 8i);
    let _e454 = at[2u];
    let _e456 = count[1u];
    let _e459 = at[1u];
    let _e462 = count[0u];
    let _e465 = at[0u];
    index = ((((_e454 * _e456) + _e459) * _e462) + _e465);
    let _e467 = index;
    let _e468 = columns;
    x_1 = ((_e467 - (i32(floor((f32(_e467) / f32(_e468)))) * _e468)) * 8i);
    let _e480 = unnamed_1.bakedLight[1i][3u];
    let _e482 = index;
    let _e483 = columns;
    y_1 = (i32(_e480) + ((_e482 / _e483) * 9i));
    let _e487 = x_1;
    param_3 = (_e487 + 3i);
    let _e489 = y_1;
    param_4 = _e489;
    let _e490 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_3), (&param_4));
    if (_e490.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e493 = (*n);
    across = vec4<f32>(1f, _e493.x, _e493.y, _e493.z);
    let _e498 = x_1;
    param_5 = _e498;
    let _e499 = y_1;
    param_6 = _e499;
    let _e500 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_5), (&param_6));
    let _e501 = across;
    let _e503 = x_1;
    param_7 = (_e503 + 1i);
    let _e505 = y_1;
    param_8 = _e505;
    let _e506 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_7), (&param_8));
    let _e507 = across;
    let _e509 = x_1;
    param_9 = (_e509 + 2i);
    let _e511 = y_1;
    param_10 = _e511;
    let _e512 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_9), (&param_10));
    let _e513 = across;
    light_3 = vec3<f32>(dot(_e500, _e501), dot(_e506, _e507), dot(_e512, _e513));
    let _e516 = light_3;
    let _e520 = unnamed_1.skyLight[1i];
    let _e525 = unnamed.sun[3u];
    param_11 = ((max(_e516, vec3<f32>(0f, 0f, 0f)) * _e520.xyz) * _e525);
    let _e527 = linearToSrgb_u0028_vf3_u003b((&param_11));
    return _e527;
}

fn debugDraw_u0028_() -> i32 {
    let _e371 = surfaceMode[2u];
    return i32(_e371);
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
    let _e385 = (*view);
    if (_e385 == 1i) {
        let _e387 = (*base);
        param_12 = _e387;
        let _e388 = linearToSrgb_u0028_vf3_u003b((&param_12));
        c_3 = _e388;
    } else {
        let _e389 = (*view);
        if (_e389 == 2i) {
            let _e391 = (*n_1);
            c_3 = clamp(((_e391 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e398 = (*view);
            if (_e398 == 3i) {
                let _e400 = (*roughness);
                c_3 = vec3(_e400);
            } else {
                let _e402 = (*view);
                if (_e402 == 4i) {
                    let _e404 = world;
                    let _e406 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e404, _e406.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e415 = (*view);
                    if (_e415 == 5i) {
                        let _e417 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e417 + 1i)) * 10368889u) & 16777215u);
                        let _e422 = id;
                        let _e426 = id;
                        let _e431 = id;
                        c_3 = (vec3<f32>(f32((_e422 >> u32(16i))), f32(((_e426 >> u32(8i)) & 255u)), f32((_e431 & 255u))) / vec3(255f));
                    } else {
                        let _e437 = (*view);
                        if (_e437 == 6i) {
                            let _e439 = (*direct);
                            param_13 = _e439;
                            let _e440 = linearToSrgb_u0028_vf3_u003b((&param_13));
                            c_3 = _e440;
                        } else {
                            let _e441 = (*view);
                            if (_e441 == 7i) {
                                let _e443 = (*indirect);
                                param_14 = _e443;
                                let _e444 = linearToSrgb_u0028_vf3_u003b((&param_14));
                                c_3 = _e444;
                            } else {
                                let _e445 = (*view);
                                if (_e445 == 8i) {
                                    let _e447 = (*reflection);
                                    param_15 = _e447;
                                    let _e448 = linearToSrgb_u0028_vf3_u003b((&param_15));
                                    c_3 = _e448;
                                } else {
                                    let _e449 = (*view);
                                    if (_e449 == 9i) {
                                        let _e451 = (*shadow);
                                        c_3 = vec3(_e451);
                                    } else {
                                        let _e453 = (*view);
                                        if (_e453 == 12i) {
                                            let _e455 = (*n_1);
                                            param_16 = _e455;
                                            let _e456 = nearestProbe_u0028_vf3_u003b((&param_16));
                                            c_3 = _e456;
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
    let _e457 = c_3;
    return vec4<f32>(_e457.x, _e457.y, _e457.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_1: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e376 = unnamed_1.rainMap[2i][1u];
    side = i32(_e376);
    let _e378 = side;
    let _e380 = (*at_1);
    (*at_1) = (_e380 & vec2((_e378 - 1i)));
    let _e383 = (*layer);
    let _e384 = side;
    let _e390 = (*at_1)[0u];
    let _e395 = (*at_1)[1u];
    let _e397 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e383 * (_e384 >> u32(2i)))) + (_e390 >> u32(2i))), _e395), 0i);
    let _e399 = (*at_1)[0u];
    let _e400 = (_e399 & 3i);
    return select(select(select(_e397[0i], _e397[1i], (1i == _e400)), _e397[2i], (2i == _e400)), _e397[3i], (3i == _e400));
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
    var phi_3343_: bool;

    let _e391 = (*layer_1);
    if (_e391 == 0i) {
        let _e396 = unnamed_1.rainMap[2i][2u];
        local_2 = _e396;
    } else {
        let _e400 = unnamed_1.rainMap[2i][3u];
        local_2 = _e400;
    }
    let _e401 = local_2;
    if (_e401 < 0.5f) {
        return 0f;
    }
    let _e403 = (*layer_1);
    let _e406 = unnamed_1.rainMap[_e403];
    window = _e406;
    let _e407 = (*p);
    let _e409 = window;
    let _e412 = (*p)[1u];
    let _e418 = unnamed_1.rainMap[2i][0u];
    let _e421 = (*n_2);
    at_2 = ((((_e407.xz + (_e409.zw * _e412)) / vec2(_e418)) + (_e421.xz * 1.5f)) - vec2(0.5f));
    let _e428 = (*p)[1u];
    let _e432 = unnamed_1.rainMap[2i][0u];
    let _e435 = (*n_2)[1u];
    height = (_e428 + ((1.5f * _e432) * _e435));
    let _e438 = at_2;
    first = floor(_e438);
    let _e440 = first;
    let _e441 = window;
    inside = (_e440 - _e441.xy);
    let _e444 = inside;
    let _e446 = any((_e444 < vec2<f32>(0f, 0f)));
    phi_3343_ = _e446;
    if !(_e446) {
        let _e448 = inside;
        let _e452 = unnamed_1.rainMap[2i][1u];
        phi_3343_ = any((_e448 >= vec2((_e452 - 1f))));
    }
    let _e458 = phi_3343_;
    if _e458 {
        return 0f;
    }
    let _e459 = first;
    texel = vec2<i32>(_e459);
    let _e461 = at_2;
    let _e462 = first;
    f = (_e461 - _e462);
    let _e464 = texel;
    param_17 = _e464;
    let _e465 = (*layer_1);
    param_18 = _e465;
    let _e466 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_17), (&param_18));
    let _e467 = texel;
    param_19 = (_e467 + vec2<i32>(1i, 0i));
    let _e469 = (*layer_1);
    param_20 = _e469;
    let _e470 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_19), (&param_20));
    let _e471 = texel;
    param_21 = (_e471 + vec2<i32>(0i, 1i));
    let _e473 = (*layer_1);
    param_22 = _e473;
    let _e474 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_21), (&param_22));
    let _e475 = texel;
    param_23 = (_e475 + vec2<i32>(1i, 1i));
    let _e477 = (*layer_1);
    param_24 = _e477;
    let _e478 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_23), (&param_24));
    above = vec4<f32>(_e466, _e470, _e474, _e478);
    let _e480 = above;
    let _e481 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e480 > vec4(_e481)));
    let _e486 = covered[0u];
    let _e488 = covered[1u];
    let _e490 = f[0u];
    let _e493 = covered[2u];
    let _e495 = covered[3u];
    let _e497 = f[0u];
    let _e500 = f[1u];
    return mix(mix(_e486, _e488, _e490), mix(_e493, _e495, _e497), _e500);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e374 = (*v);
    let _e375 = (*v);
    length2_ = dot(_e374, _e375);
    let _e377 = length2_;
    if (_e377 > 0.00000000000000000001f) {
        let _e379 = (*v);
        let _e380 = length2_;
        local_3 = (_e379 * inverseSqrt(_e380));
    } else {
        let _e383 = (*fallback);
        local_3 = _e383;
    }
    let _e384 = local_3;
    return _e384;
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

    let _e384 = unnamed_1.weatherData[1i][3u];
    count_1 = i32(_e384);
    let _e388 = unnamed_1.weatherData[2i];
    let _e393 = unnamed_1.weatherData[3i][3u];
    slant = (_e388.xy / vec2(max(_e393, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e397 = i;
        if (_e397 < 8i) {
            let _e399 = i;
            let _e400 = count_1;
            if (_e399 >= _e400) {
                break;
            }
            let _e402 = i;
            let _e407 = unnamed_1.weatherData[(4i + (2i * _e402))];
            lo = _e407.xyz;
            let _e409 = i;
            let _e414 = unnamed_1.weatherData[(5i + (2i * _e409))];
            hi = _e414.xyz;
            let _e417 = lo[1u];
            let _e419 = (*p_1)[1u];
            h = (_e417 - _e419);
            let _e421 = h;
            if (_e421 < 0f) {
                continue;
            }
            let _e423 = (*p_1);
            let _e425 = slant;
            let _e426 = h;
            q = (_e423.xz - (_e425 * _e426));
            let _e430 = q[0u];
            let _e432 = lo[0u];
            let _e435 = hi[0u];
            let _e437 = q[0u];
            let _e441 = q[1u];
            let _e443 = lo[2u];
            let _e446 = hi[2u];
            let _e448 = q[1u];
            inside_1 = min(min((_e430 - _e432), (_e435 - _e437)), min((_e441 - _e443), (_e446 - _e448)));
            let _e452 = h;
            edge = (0.08f + (0.03f * _e452));
            let _e455 = cover;
            let _e456 = edge;
            let _e458 = edge;
            let _e459 = inside_1;
            cover = max(_e455, smoothstep(-(_e456), _e458, _e459));
            continue;
        } else {
            break;
        }
        continuing {
            let _e462 = i;
            i = (_e462 + 1i);
        }
    }
    let _e464 = cover;
    return _e464;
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

    let _e386 = unnamed_1.weatherData[1i][2u];
    flash = _e386;
    let _e387 = flash;
    if (NO_WEATHER || (_e387 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e390 = world;
    param_25 = _e390;
    let _e391 = shelterCover_u0028_vf3_u003b((&param_25));
    let _e392 = surfaceNormal;
    param_26 = _e392;
    param_27 = vec3<f32>(0f, 1f, 0f);
    let _e393 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    let _e394 = world;
    param_28 = _e394;
    param_29 = _e393;
    param_30 = 0i;
    let _e395 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_28), (&param_29), (&param_30));
    cover_1 = max(_e391, _e395);
    let _e397 = cover_1;
    open = (1f - (0.75f * _e397));
    let _e400 = flash;
    let _e401 = open;
    let _e405 = unnamed_1.weatherData[3i];
    let _e408 = (*base_1);
    let _e410 = (*metallic);
    let _e413 = (*ao);
    let _e416 = (*n_3)[1u];
    return (((((_e405.xyz * (_e400 * _e401)) * _e408) * (1f - _e410)) * _e413) * (0.35f + (0.65f * max(_e416, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e372 = (*uv_1);
    let _e373 = (*pitch);
    let _e378 = (*pitch);
    return ((vec2(1f) + (_e372 * (_e373 - 2f))) / vec2(_e378));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_4201_: bool;

    let _e372 = (*ray);
    a = abs(_e372);
    let _e375 = a[0u];
    let _e377 = a[1u];
    let _e378 = (_e375 >= _e377);
    phi_4201_ = _e378;
    if _e378 {
        let _e380 = a[0u];
        let _e382 = a[2u];
        phi_4201_ = (_e380 >= _e382);
    }
    let _e385 = phi_4201_;
    if _e385 {
        let _e387 = (*ray)[0u];
        return select(1i, 0i, (_e387 >= 0f));
    }
    let _e391 = a[1u];
    let _e393 = a[2u];
    if (_e391 >= _e393) {
        let _e396 = (*ray)[1u];
        return select(3i, 2i, (_e396 >= 0f));
    }
    let _e400 = (*ray)[2u];
    return select(5i, 4i, (_e400 >= 0f));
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

    let _e380 = (*d_1);
    param_31 = _e380;
    let _e381 = pointFace_u0028_vf3_u003b((&param_31));
    face = _e381;
    let _e382 = face;
    if (_e382 < 2i) {
        let _e384 = face;
        if (_e384 == 0i) {
            let _e387 = (*d_1)[2u];
            local_4 = -(_e387);
        } else {
            let _e390 = (*d_1)[2u];
            local_4 = _e390;
        }
        let _e391 = local_4;
        let _e393 = (*d_1)[1u];
        let _e397 = (*d_1)[0u];
        st = (vec2<f32>(_e391, -(_e393)) / vec2(abs(_e397)));
    } else {
        let _e401 = face;
        if (_e401 < 4i) {
            let _e404 = (*d_1)[0u];
            let _e405 = face;
            if (_e405 == 2i) {
                let _e408 = (*d_1)[2u];
                local_5 = _e408;
            } else {
                let _e410 = (*d_1)[2u];
                local_5 = -(_e410);
            }
            let _e412 = local_5;
            let _e415 = (*d_1)[1u];
            st = (vec2<f32>(_e404, _e412) / vec2(abs(_e415)));
        } else {
            let _e419 = face;
            if (_e419 == 4i) {
                let _e422 = (*d_1)[0u];
                local_6 = _e422;
            } else {
                let _e424 = (*d_1)[0u];
                local_6 = -(_e424);
            }
            let _e426 = local_6;
            let _e428 = (*d_1)[1u];
            let _e432 = (*d_1)[2u];
            st = (vec2<f32>(_e426, -(_e428)) / vec2(abs(_e432)));
        }
    }
    let _e436 = face;
    let _e439 = st;
    param_32 = ((_e439 * 0.5f) + vec2(0.5f));
    let _e443 = (*pitch_1);
    param_33 = _e443;
    let _e444 = innerTile_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    return (vec2<f32>(f32(_e436), 0f) + _e444);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area: ptr<function, vec4<f32>>, d_2: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_1: f32;
    var firstRow: f32;
    var i_1: i32;
    var at_3: vec2<f32>;
    var param_34: vec3<f32>;
    var param_35: f32;

    let _e380 = (*area)[2u];
    side_1 = _e380;
    firstRow = 0f;
    i_1 = 0i;
    loop {
        let _e381 = i_1;
        let _e382 = (*level);
        if (_e381 < _e382) {
            let _e384 = side_1;
            let _e386 = firstRow;
            firstRow = (_e386 + (_e384 + 2f));
            let _e388 = side_1;
            side_1 = max((0.5f * _e388), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e391 = i_1;
            i_1 = (_e391 + 1i);
        }
    }
    let _e393 = side_1;
    let _e395 = (*d_2);
    param_34 = _e395;
    param_35 = (_e393 + 2f);
    let _e396 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_34), (&param_35));
    let _e397 = side_1;
    at_3 = (_e396 * (_e397 + 2f));
    let _e400 = (*area);
    let _e403 = at_3[0u];
    let _e405 = at_3[1u];
    let _e406 = firstRow;
    let _e410 = textureDimensions(environmentMapTexture, 0i);
    let _e414 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e400.xy + vec2<f32>(_e403, (_e405 + _e406))) / vec2<f32>(vec2<i32>(_e410))), 0f);
    return _e414;
}

fn mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, spot: ptr<function, vec2<f32>>, level_1: ptr<function, i32>) -> vec4<f32> {
    var side_2: f32;
    var firstRow_1: f32;
    var at_4: vec2<f32>;

    let _e377 = (*area_1)[2u];
    let _e378 = (*level_1);
    side_2 = (_e377 * exp2(-(f32(_e378))));
    let _e384 = (*area_1)[2u];
    let _e385 = side_2;
    let _e387 = (*level_1);
    firstRow_1 = (2f * ((_e384 - _e385) + f32(_e387)));
    let _e391 = (*spot);
    let _e398 = side_2;
    at_4 = ((clamp(((vec2<f32>(0.5f, -0.5f) * _e391) + vec2(0.5f)), vec2(0f), vec2(1f)) * _e398) + vec2(1f));
    let _e402 = (*area_1);
    let _e405 = at_4[0u];
    let _e407 = at_4[1u];
    let _e408 = firstRow_1;
    let _e412 = textureDimensions(environmentMapTexture, 0i);
    let _e416 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e402.xy + vec2<f32>(_e405, (_e407 + _e408))) / vec2<f32>(vec2<i32>(_e412))), 0f);
    return _e416;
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
    var phi_8213_: bool;
    var phi_8762_: bool;
    var phi_8866_: bool;
    var phi_8897_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e469 = liveSum;
        return _e469;
    }
    let _e473 = unnamed_1.liveProbes[0i][0u];
    count_2 = i32(_e473);
    i_2 = 0i;
    loop {
        let _e475 = i_2;
        if (_e475 < 4i) {
            let _e477 = i_2;
            let _e478 = count_2;
            let _e479 = (_e477 >= _e478);
            phi_8213_ = _e479;
            if !(_e479) {
                let _e482 = liveSum[3u];
                phi_8213_ = (_e482 >= 1f);
            }
            let _e485 = phi_8213_;
            if _e485 {
                break;
            }
            let _e486 = i_2;
            let _e491 = unnamed_1.liveProbes[(1i + (3i * _e486))];
            shape = _e491;
            let _e492 = i_2;
            let _e497 = unnamed_1.liveProbes[(2i + (3i * _e492))];
            size = _e497;
            let _e498 = i_2;
            let _e503 = unnamed_1.liveProbes[(3i + (3i * _e498))];
            area_2 = _e503;
            let _e504 = size;
            let _e506 = world;
            let _e507 = shape;
            inside_2 = (_e504.xyz - abs((_e506 - _e507.xyz)));
            let _e513 = inside_2[0u];
            let _e515 = inside_2[2u];
            margin = min(_e513, _e515);
            let _e518 = area_2[3u];
            if (_e518 < 0.5f) {
                let _e520 = margin;
                let _e522 = inside_2[1u];
                margin = min(_e520, _e522);
            }
            let _e524 = margin;
            let _e526 = inside_2[1u];
            if (min(_e524, _e526) <= 0f) {
                continue;
            }
            let _e530 = shape[3u];
            if (_e530 > 0f) {
                let _e532 = margin;
                let _e534 = shape[3u];
                local_7 = min((_e532 / _e534), 1f);
            } else {
                local_7 = 1f;
            }
            let _e537 = local_7;
            let _e539 = liveSum[3u];
            w = min(_e537, (1f - _e539));
            let _e543 = area_2[3u];
            if (_e543 > 0.5f) {
                let _e546 = (*n_4)[1u];
                let _e548 = w;
                w = (_e548 * smoothstep(0.9f, 0.97f, _e546));
                let _e550 = w;
                if (_e550 <= 0f) {
                    continue;
                }
                let _e554 = unnamed_1.liveProbes[15i];
                let _e555 = world;
                eyeDepth = dot(_e554, vec4<f32>(_e555.x, _e555.y, _e555.z, 1f));
                let _e562 = unnamed.camera;
                let _e564 = world;
                eyeDistance = distance(_e562.xyz, _e564);
                rayRun = 0f;
                let _e568 = unnamed_1.liveProbes[13i];
                let _e569 = world;
                let _e577 = unnamed_1.liveProbes[14i];
                let _e578 = world;
                let _e585 = eyeDepth;
                spot_1 = (vec2<f32>(dot(_e568, vec4<f32>(_e569.x, _e569.y, _e569.z, 1f)), dot(_e577, vec4<f32>(_e578.x, _e578.y, _e578.z, 1f))) / vec2(_e585));
                k = 0i;
                loop {
                    let _e588 = k;
                    if (_e588 < 2i) {
                        let _e590 = eyeDistance;
                        let _e591 = area_2;
                        param_36 = _e591;
                        let _e592 = spot_1;
                        param_37 = _e592;
                        param_38 = 0i;
                        let _e593 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_36), (&param_37), (&param_38));
                        let _e595 = eyeDepth;
                        rayRun = clamp((_e590 * ((1f / max((_e593.w * _e595), 0.0001f)) - 1f)), 0f, 500f);
                        let _e602 = world;
                        let _e603 = rayRun;
                        let _e604 = (*r);
                        let _e606 = (_e602 + (_e604 * _e603));
                        seenAt = vec4<f32>(_e606.x, _e606.y, _e606.z, 1f);
                        let _e612 = world[1u];
                        let _e615 = seenAt[1u];
                        seenAt[1u] = ((2f * _e612) - _e615);
                        let _e620 = unnamed_1.liveProbes[13i];
                        let _e621 = seenAt;
                        let _e625 = unnamed_1.liveProbes[14i];
                        let _e626 = seenAt;
                        let _e631 = unnamed_1.liveProbes[15i];
                        let _e632 = seenAt;
                        spot_1 = (vec2<f32>(dot(_e620, _e621), dot(_e625, _e626)) / vec2(max(dot(_e631, _e632), 0.001f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e637 = k;
                        k = (_e637 + 1i);
                    }
                }
                let _e640 = area_2[2u];
                let _e642 = (*roughness_1);
                let _e643 = (*roughness_1);
                let _e648 = rayRun;
                let _e650 = eyeDistance;
                let _e651 = rayRun;
                let _e656 = unnamed_1.liveProbes[14i];
                spread = ((((((0.5f * _e640) * max(((_e642 * _e643) - 0.002025f), 0f)) * _e648) / (_e650 + _e651)) * length(_e656.xyz)) / 1.8f);
                let _e661 = spread;
                if (_e661 < 1f) {
                    let _e663 = spread;
                    let _e664 = spread;
                    local_8 = (_e663 * _e664);
                } else {
                    let _e666 = spread;
                    let _e670 = area_2[2u];
                    local_8 = min((1f + log2(_e666)), (log2(_e670) - 3f));
                }
                let _e674 = local_8;
                level_2 = _e674;
                let _e675 = level_2;
                if (_e675 > 1f) {
                    let _e677 = level_2;
                    let _e679 = level_2;
                    level_2 = (floor(_e677) + ((exp2((2f * fract(_e679))) - 1f) / 3f));
                }
                let _e686 = level_2;
                let _e689 = area_2;
                param_39 = _e689;
                let _e690 = spot_1;
                param_40 = _e690;
                param_41 = i32(floor(_e686));
                let _e691 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
                let _e693 = level_2;
                let _e696 = area_2;
                param_42 = _e696;
                let _e697 = spot_1;
                param_43 = _e697;
                param_44 = i32(ceil(_e693));
                let _e698 = mirrorTexel_u0028_vf4_u003b_vf2_u003b_i1_u003b((&param_42), (&param_43), (&param_44));
                let _e700 = level_2;
                light_4 = mix(_e691.xyz, _e698.xyz, vec3(fract(_e700)));
                let _e704 = light_4;
                let _e706 = size[3u];
                let _e707 = (_e704 * _e706);
                let _e712 = w;
                let _e714 = liveSum;
                liveSum = (_e714 + (vec4<f32>(_e707.x, _e707.y, _e707.z, 1f) * _e712));
                let _e716 = w;
                let _e717 = mirrorShare;
                mirrorShare = (_e717 + _e716);
                continue;
            }
            let _e719 = world;
            let _e720 = shape;
            from_ = (_e719 - _e720.xyz);
            let _e723 = from_;
            let _e724 = (*n_4);
            let _e725 = from_;
            start = (_e723 + (_e724 * (0.02f + (0.01f * length(_e725)))));
            let _e731 = start;
            away_1 = length(_e731);
            let _e733 = start;
            let _e734 = away_1;
            side_3 = (_e733 / vec3(_e734));
            let _e737 = (*r);
            let _e738 = (*r);
            let _e739 = side_3;
            let _e741 = side_3;
            across_1 = (_e737 - (_e741 * dot(_e738, _e739)));
            let _e744 = across_1;
            rayBend = length(_e744);
            let _e746 = rayBend;
            let _e747 = (*r);
            let _e748 = side_3;
            rayArc = atan2(_e746, dot(_e747, _e748));
            let _e751 = rayBend;
            let _e753 = across_1;
            across_1 = (_e753 / vec3(max(_e751, 0.0001f)));
            let _e756 = away_1;
            let _e757 = area_2;
            param_45 = _e757;
            let _e758 = side_3;
            param_46 = _e758;
            param_47 = 0i;
            let _e759 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_45), (&param_46), (&param_47));
            open_1 = ((_e756 * _e759.w) < 1.04f);
            let _e763 = open_1;
            rayHidden = !(_e763);
            last_1 = 0f;
            hit_1 = -1f;
            let _e766 = area_2[2u];
            texel_1 = (3f / _e766);
            edge_1 = 0f;
            gap_1 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun_1 = 0f;
            let _e768 = (*r);
            at_5 = _e768;
            angle = 0f;
            stride = 0.0125f;
            k_1 = 0i;
            loop {
                let _e769 = k_1;
                if (_e769 < 56i) {
                    let _e771 = last_1;
                    let _e772 = rayArc;
                    if (_e771 >= _e772) {
                        break;
                    }
                    let _e774 = last_1;
                    let _e775 = stride;
                    let _e776 = rayArc;
                    let _e777 = last_1;
                    let _e779 = k_1;
                    let _e785 = rayArc;
                    angle = min((_e774 + max(_e775, ((_e776 - _e777) / f32((56i - _e779))))), _e785);
                    let _e787 = angle;
                    let _e789 = side_3;
                    let _e791 = angle;
                    let _e793 = across_1;
                    d_3 = ((_e789 * cos(_e787)) + (_e793 * sin(_e791)));
                    let _e796 = away_1;
                    let _e797 = rayBend;
                    let _e799 = rayArc;
                    let _e800 = angle;
                    rayFar = ((_e796 * _e797) / max(sin((_e799 - _e800)), 0.00001f));
                    let _e805 = rayFar;
                    let _e806 = area_2;
                    param_48 = _e806;
                    let _e807 = d_3;
                    param_49 = _e807;
                    param_50 = 0i;
                    let _e808 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_48), (&param_49), (&param_50));
                    reach_1 = (_e805 * _e808.w);
                    let _e811 = reach_1;
                    if (_e811 > 1.02f) {
                        local_9 = 0.036f;
                    } else {
                        let _e813 = reach_1;
                        local_9 = clamp((0.36f * (1f - _e813)), 0.0125f, 0.0714f);
                    }
                    let _e817 = local_9;
                    stride = _e817;
                    let _e818 = reach_1;
                    if (_e818 <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e820 = d_3;
                        at_5 = _e820;
                    } else {
                        let _e821 = open_1;
                        if _e821 {
                            let _e822 = last_1;
                            lo_1 = _e822;
                            let _e823 = angle;
                            hi_1 = _e823;
                            b = 0i;
                            loop {
                                let _e824 = b;
                                if (_e824 < 5i) {
                                    let _e826 = lo_1;
                                    let _e827 = hi_1;
                                    mid = (0.5f * (_e826 + _e827));
                                    let _e830 = mid;
                                    let _e832 = side_3;
                                    let _e834 = mid;
                                    let _e836 = across_1;
                                    d_3 = ((_e832 * cos(_e830)) + (_e836 * sin(_e834)));
                                    let _e839 = away_1;
                                    let _e840 = rayBend;
                                    let _e842 = area_2;
                                    param_51 = _e842;
                                    let _e843 = d_3;
                                    param_52 = _e843;
                                    param_53 = 0i;
                                    let _e844 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_51), (&param_52), (&param_53));
                                    let _e847 = rayArc;
                                    let _e848 = mid;
                                    if (((_e839 * _e840) * _e844.w) > sin((_e847 - _e848))) {
                                        let _e852 = mid;
                                        hi_1 = _e852;
                                    } else {
                                        let _e853 = mid;
                                        lo_1 = _e853;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e854 = b;
                                    b = (_e854 + 1i);
                                }
                            }
                            let _e856 = hi_1;
                            let _e857 = texel_1;
                            let _e860 = side_3;
                            let _e862 = hi_1;
                            let _e863 = texel_1;
                            let _e866 = across_1;
                            let _e869 = area_2;
                            param_54 = _e869;
                            param_55 = ((_e860 * cos((_e856 + _e857))) + (_e866 * sin((_e862 + _e863))));
                            param_56 = 0i;
                            let _e870 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_54), (&param_55), (&param_56));
                            beyond_1 = _e870.w;
                            let _e872 = away_1;
                            let _e873 = hi_1;
                            let _e876 = rayArc;
                            let _e877 = hi_1;
                            rayRun_1 = ((_e872 * sin(_e873)) / max(sin((_e876 - _e877)), 0.00001f));
                            let _e882 = hi_1;
                            let _e883 = texel_1;
                            let _e886 = side_3;
                            let _e888 = hi_1;
                            let _e889 = texel_1;
                            let _e892 = across_1;
                            at_5 = ((_e886 * cos((_e882 - _e883))) + (_e892 * sin((_e888 - _e889))));
                            let _e895 = area_2;
                            param_57 = _e895;
                            let _e896 = at_5;
                            param_58 = _e896;
                            param_59 = 0i;
                            let _e897 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_57), (&param_58), (&param_59));
                            before = _e897.w;
                            let _e899 = before;
                            let _e900 = beyond_1;
                            jump = (_e899 <= (0.85f * _e900));
                            let _e903 = jump;
                            let _e904 = !(_e903);
                            phi_8762_ = _e904;
                            if _e904 {
                                let _e905 = before;
                                let _e906 = beyond_1;
                                phi_8762_ = (_e905 < (0.97f * _e906));
                            }
                            let _e910 = phi_8762_;
                            if _e910 {
                                let _e911 = hi_1;
                                let _e912 = texel_1;
                                let _e916 = side_3;
                                let _e918 = hi_1;
                                let _e919 = texel_1;
                                let _e923 = across_1;
                                let _e926 = area_2;
                                param_60 = _e926;
                                param_61 = ((_e916 * cos((_e911 + (2f * _e912)))) + (_e923 * sin((_e918 + (2f * _e919)))));
                                param_62 = 0i;
                                let _e927 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
                                further = _e927.w;
                                let _e929 = hi_1;
                                let _e930 = texel_1;
                                let _e934 = side_3;
                                let _e936 = hi_1;
                                let _e937 = texel_1;
                                let _e941 = across_1;
                                let _e944 = area_2;
                                param_63 = _e944;
                                param_64 = ((_e934 * cos((_e929 - (2f * _e930)))) + (_e941 * sin((_e936 - (2f * _e937)))));
                                param_65 = 0i;
                                let _e945 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_63), (&param_64), (&param_65));
                                earlier = _e945.w;
                                let _e947 = beyond_1;
                                let _e948 = before;
                                let _e950 = further;
                                let _e951 = beyond_1;
                                let _e954 = before;
                                let _e955 = earlier;
                                jump = ((_e947 - _e948) > (3f * max(abs((_e950 - _e951)), abs((_e954 - _e955)))));
                            }
                            let _e961 = jump;
                            if !(_e961) {
                                let _e963 = hi_1;
                                let _e965 = side_3;
                                let _e967 = hi_1;
                                let _e969 = across_1;
                                at_5 = ((_e965 * cos(_e963)) + (_e969 * sin(_e967)));
                                let _e972 = rayRun_1;
                                hit_1 = _e972;
                                break;
                            }
                            open_1 = false;
                            let _e973 = hi_1;
                            edge_1 = _e973;
                            let _e974 = beyond_1;
                            edgeFar = (1f / max(_e974, 0.0001f));
                            let _e977 = away_1;
                            let _e978 = rayBend;
                            let _e980 = rayArc;
                            let _e981 = hi_1;
                            let _e986 = edgeFar;
                            gap_1 = (((_e977 * _e978) / max(sin((_e980 - _e981)), 0.00001f)) - _e986);
                        }
                    }
                    let _e988 = open_1;
                    let _e989 = !(_e988);
                    phi_8866_ = _e989;
                    if _e989 {
                        let _e990 = gap_1;
                        let _e991 = angle;
                        let _e992 = edge_1;
                        let _e995 = edgeFar;
                        phi_8866_ = (_e990 < min(((0.7f * (_e991 - _e992)) * _e995), 1f));
                    }
                    let _e1000 = phi_8866_;
                    if _e1000 {
                        let _e1001 = edge_1;
                        let _e1002 = texel_1;
                        let _e1005 = side_3;
                        let _e1007 = edge_1;
                        let _e1008 = texel_1;
                        let _e1011 = across_1;
                        at_5 = ((_e1005 * cos((_e1001 + _e1002))) + (_e1011 * sin((_e1007 + _e1008))));
                        let _e1014 = rayRun_1;
                        hit_1 = _e1014;
                        break;
                    }
                    let _e1015 = angle;
                    last_1 = _e1015;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1016 = k_1;
                    k_1 = (_e1016 + 1i);
                }
            }
            let _e1018 = rayHidden;
            phi_8897_ = _e1018;
            if !(_e1018) {
                let _e1020 = open_1;
                let _e1022 = hit_1;
                phi_8897_ = (!(_e1020) && (_e1022 < 0f));
            }
            let _e1026 = phi_8897_;
            if _e1026 {
                let _e1027 = (*roughness_1);
                local_10 = max(_e1027, 0.5f);
            } else {
                let _e1029 = (*roughness_1);
                local_10 = _e1029;
            }
            let _e1030 = local_10;
            coneWidth = _e1030;
            let _e1031 = hit_1;
            if (_e1031 >= 0f) {
                let _e1033 = (*roughness_1);
                let _e1034 = hit_1;
                let _e1035 = area_2;
                param_66 = _e1035;
                let _e1036 = at_5;
                param_67 = _e1036;
                param_68 = 0i;
                let _e1037 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_66), (&param_67), (&param_68));
                coneWidth = min((_e1033 * sqrt(min((_e1034 * _e1037.w), 4f))), 1f);
            }
            let _e1044 = coneWidth;
            level_3 = (5f * _e1044);
            let _e1046 = level_3;
            let _e1049 = area_2;
            param_69 = _e1049;
            let _e1050 = at_5;
            param_70 = _e1050;
            param_71 = i32(floor(_e1046));
            let _e1051 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_69), (&param_70), (&param_71));
            let _e1053 = level_3;
            let _e1056 = area_2;
            param_72 = _e1056;
            let _e1057 = at_5;
            param_73 = _e1057;
            param_74 = i32(ceil(_e1053));
            let _e1058 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_72), (&param_73), (&param_74));
            let _e1060 = level_3;
            light_5 = mix(_e1051.xyz, _e1058.xyz, vec3(fract(_e1060)));
            let _e1064 = light_5;
            let _e1066 = size[3u];
            let _e1067 = (_e1064 * _e1066);
            let _e1072 = w;
            let _e1074 = liveSum;
            liveSum = (_e1074 + (vec4<f32>(_e1067.x, _e1067.y, _e1067.z, 1f) * _e1072));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1076 = i_2;
            i_2 = (_e1076 + 1i);
        }
    }
    let _e1078 = liveSum;
    return _e1078;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_75: vec3<f32>;
    var param_76: f32;

    let _e379 = unnamed_1.localLights[0i][2u];
    c_4 = _e379;
    let _e383 = unnamed_1.localLights[0i][3u];
    s = _e383;
    let _e384 = c_4;
    let _e386 = (*direction)[0u];
    let _e388 = s;
    let _e390 = (*direction)[2u];
    let _e394 = (*direction)[1u];
    let _e395 = s;
    let _e397 = (*direction)[0u];
    let _e399 = c_4;
    let _e401 = (*direction)[2u];
    param_75 = vec3<f32>(((_e384 * _e386) - (_e388 * _e390)), _e394, ((_e395 * _e397) + (_e399 * _e401)));
    let _e405 = (*pitch_2);
    param_76 = _e405;
    let _e406 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_75), (&param_76));
    return _e406;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e373 = (*face_1);
    let _e374 = (*layer_2);
    let _e379 = (*grid);
    let _e381 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e373 + vec2<f32>(0f, (6f + (8f * _e374)))) / _e379), 0f);
    return _e381.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e377 = (*roughness_2);
    row = (_e377 * 5f);
    let _e379 = (*face_2);
    let _e380 = row;
    let _e382 = (*layer_3);
    lo_2 = (_e379 + vec2<f32>(0f, (floor(_e380) + (8f * _e382))));
    let _e387 = (*face_2);
    let _e388 = row;
    let _e390 = (*layer_3);
    hi_2 = (_e387 + vec2<f32>(0f, (ceil(_e388) + (8f * _e390))));
    let _e395 = lo_2;
    let _e396 = (*grid_1);
    let _e398 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e395 / _e396), 0f);
    let _e400 = hi_2;
    let _e401 = (*grid_1);
    let _e403 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e400 / _e401), 0f);
    let _e405 = row;
    return mix(_e398.xyz, _e403.xyz, vec3(fract(_e405)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e380 = (*i_3);
    let _e385 = unnamed_1.reflectionData[(4i + (2i * _e380))];
    center = _e385.xyz;
    let _e387 = (*i_3);
    let _e392 = unnamed_1.reflectionData[(5i + (2i * _e387))];
    extents = _e392.xyz;
    let _e394 = center;
    let _e395 = extents;
    let _e397 = (*p_2);
    low = ((_e394 - _e395) - _e397);
    let _e399 = center;
    let _e400 = extents;
    let _e402 = (*p_2);
    high = ((_e399 + _e400) - _e402);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e404 = axis;
        if (_e404 < 3i) {
            let _e406 = axis;
            let _e408 = (*r_1)[_e406];
            if (abs(_e408) >= 0.000001f) {
                let _e411 = t;
                let _e412 = axis;
                let _e414 = low[_e412];
                let _e415 = axis;
                let _e417 = (*r_1)[_e415];
                let _e419 = axis;
                let _e421 = high[_e419];
                let _e422 = axis;
                let _e424 = (*r_1)[_e422];
                t = min(_e411, max((_e414 / _e417), (_e421 / _e424)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e428 = axis;
            axis = (_e428 + 1i);
        }
    }
    let _e430 = t;
    if (_e430 < 100000000000000000000000000000f) {
        let _e432 = (*p_2);
        let _e433 = (*r_1);
        let _e434 = t;
        let _e438 = center;
        local_11 = ((_e432 + (_e433 * max(_e434, 0f))) - _e438);
    } else {
        let _e440 = (*r_1);
        local_11 = _e440;
    }
    let _e441 = local_11;
    return _e441;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin_1: f32;
    var local_12: f32;

    let _e377 = (*i_4);
    let _e382 = unnamed_1.reflectionData[(4i + (2i * _e377))];
    shape_1 = _e382;
    let _e383 = (*i_4);
    let _e388 = unnamed_1.reflectionData[(5i + (2i * _e383))];
    size_1 = _e388;
    let _e389 = size_1;
    let _e391 = (*p_3);
    let _e392 = shape_1;
    inside_3 = (_e389.xyz - abs((_e391 - _e392.xyz)));
    let _e398 = inside_3[0u];
    let _e400 = inside_3[1u];
    let _e402 = inside_3[2u];
    margin_1 = min(_e398, min(_e400, _e402));
    let _e405 = margin_1;
    if (_e405 <= 0f) {
        return 0f;
    }
    let _e408 = shape_1[3u];
    if (_e408 > 0f) {
        let _e410 = margin_1;
        let _e412 = shape_1[3u];
        local_12 = min((_e410 / _e412), 1f);
    } else {
        local_12 = 1f;
    }
    let _e415 = local_12;
    return _e415;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e373 = (*d_4);
    a_1 = abs(_e373);
    let _e375 = (*d_4);
    let _e378 = a_1[0u];
    let _e380 = a_1[1u];
    let _e383 = a_1[2u];
    p_4 = (_e375.xy / vec2(((_e378 + _e380) + _e383)));
    let _e388 = (*d_4)[2u];
    if (_e388 < 0f) {
        let _e390 = p_4;
        let _e396 = p_4[0u];
        let _e400 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e390.yx)) * vec2<f32>(select(-1f, 1f, (_e396 >= 0f)), select(-1f, 1f, (_e400 >= 0f))));
    }
    let _e405 = p_4;
    return ((_e405 * 0.5f) + vec2(0.5f));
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

    let _e419 = unnamed_1.bakedLight[3i];
    count_3 = vec3<i32>(_e419.xyz);
    let _e423 = count_3[0u];
    if (_e423 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e427 = unnamed_1.bakedLight[2i];
    spacing = _e427.xyz;
    let _e429 = count_3;
    last_2 = vec3<f32>((_e429 - vec3(1i)));
    let _e433 = world;
    let _e436 = unnamed_1.bakedLight[1i];
    let _e439 = spacing;
    cell_1 = ((_e433 - _e436.xyz) / _e439);
    let _e441 = cell_1;
    let _e443 = cell_1;
    let _e444 = last_2;
    beyond_2 = max(max(-(_e441), (_e443 - _e444)), vec3<f32>(0f, 0f, 0f));
    let _e449 = beyond_2[0u];
    let _e451 = beyond_2[1u];
    let _e453 = beyond_2[2u];
    inside_4 = min((2f - (2f * max(_e449, max(_e451, _e453)))), 1f);
    let _e459 = inside_4;
    if (_e459 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e462 = spacing[0u];
    let _e464 = spacing[1u];
    let _e466 = spacing[2u];
    nearest = min(_e462, min(_e464, _e466));
    let _e469 = world;
    let _e470 = (*n_5);
    let _e472 = (*v_1);
    let _e476 = nearest;
    from_1 = (_e469 + ((((_e470 * 0.6f) + (_e472 * 0.4f)) * 0.25f) * _e476));
    let _e479 = cell_1;
    let _e481 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e479), vec3<f32>(0f, 0f, 0f), _e481));
    let _e484 = cell_1;
    let _e485 = low_1;
    part = clamp((_e484 - vec3<f32>(_e485)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e492 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e492) / 8i);
    let _e495 = columns_1;
    rowShift = firstLeadingBit(_e495);
    let _e497 = (*n_5);
    across_2 = vec4<f32>(1f, _e497.x, _e497.y, _e497.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e502 = i_5;
        if (_e502 < 8i) {
            let _e504 = i_5;
            let _e506 = i_5;
            let _e510 = i_5;
            corner = vec3<i32>((_e504 & 1i), ((_e506 >> u32(1i)) & 1i), (_e510 >> u32(2i)));
            let _e514 = part;
            let _e517 = part;
            let _e518 = corner;
            share = mix((vec3(1f) - _e514), _e517, vec3<f32>(_e518));
            let _e522 = share[0u];
            let _e524 = share[1u];
            let _e527 = share[2u];
            weight = ((_e522 * _e524) * _e527);
            let _e529 = weight;
            if (_e529 < 0.0001f) {
                continue;
            }
            let _e531 = low_1;
            let _e532 = corner;
            let _e534 = count_3;
            at_6 = min((_e531 + _e532), (_e534 - vec3(1i)));
            let _e539 = at_6[2u];
            let _e541 = count_3[1u];
            let _e544 = at_6[1u];
            let _e547 = count_3[0u];
            let _e550 = at_6[0u];
            index_1 = ((((_e539 * _e541) + _e544) * _e547) + _e550);
            let _e552 = index_1;
            let _e553 = columns_1;
            x_2 = ((_e552 & (_e553 - 1i)) * 8i);
            let _e560 = unnamed_1.bakedLight[1i][3u];
            let _e562 = index_1;
            let _e563 = rowShift;
            y_2 = (i32(_e560) + ((_e562 >> u32(_e563)) * 9i));
            let _e570 = unnamed_1.bakedLight[1i];
            let _e572 = at_6;
            let _e574 = spacing;
            probe = (_e570.xyz + (vec3<f32>(_e572) * _e574));
            let _e577 = probe;
            let _e578 = world;
            param_77 = (_e577 - _e578);
            let _e580 = (*n_5);
            param_78 = _e580;
            let _e581 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
            let _e582 = (*n_5);
            facing = ((0.5f * dot(_e581, _e582)) + 0.5f);
            let _e586 = facing;
            let _e587 = facing;
            let _e590 = weight;
            weight = (_e590 * ((_e586 * _e587) + 0.05f));
            let _e592 = from_1;
            let _e593 = probe;
            away_2 = (_e592 - _e593);
            let _e595 = away_2;
            range = length(_e595);
            let _e597 = x_2;
            let _e599 = y_2;
            let _e605 = away_2;
            param_79 = _e605;
            let _e606 = (*n_5);
            param_80 = _e606;
            let _e607 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_79), (&param_80));
            param_81 = _e607;
            let _e608 = octahedral_u0028_vf3_u003b((&param_81));
            tile = ((vec2<f32>(f32(_e597), f32((_e599 + 1i))) + vec2(1f)) + (_e608 * 6f));
            let _e613 = unnamed_1.bakedLight[0i];
            let _e615 = tile;
            let _e617 = textureDimensions(environmentMapTexture, 0i);
            let _e621 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e613.xy + _e615) / vec2<f32>(vec2<i32>(_e617))), 0f);
            moments = _e621.xy;
            let _e623 = range;
            let _e625 = moments[0u];
            if (_e623 > _e625) {
                let _e628 = moments[1u];
                let _e630 = moments[0u];
                let _e632 = moments[0u];
                variance = abs((_e628 - (_e630 * _e632)));
                let _e636 = range;
                let _e638 = moments[0u];
                past = (_e636 - _e638);
                let _e640 = variance;
                let _e641 = variance;
                let _e642 = past;
                let _e643 = past;
                seen = (_e640 / max((_e641 + (_e642 * _e643)), 0.00000001f));
                let _e648 = seen;
                let _e649 = seen;
                let _e651 = seen;
                let _e654 = weight;
                weight = (_e654 * max(((_e648 * _e649) * _e651), 0.0001f));
            }
            let _e657 = moments[0u];
            if (_e657 == 0f) {
                let _e659 = x_2;
                param_82 = (_e659 + 3i);
                let _e661 = y_2;
                param_83 = _e661;
                let _e662 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
                if (_e662.x < 0.5f) {
                    let _e665 = weight;
                    weight = (_e665 * 0.001f);
                }
            }
            let _e667 = weight;
            let _e668 = x_2;
            param_84 = _e668;
            let _e669 = y_2;
            param_85 = _e669;
            let _e670 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e671 = across_2;
            let _e673 = x_2;
            param_86 = (_e673 + 1i);
            let _e675 = y_2;
            param_87 = _e675;
            let _e676 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
            let _e677 = across_2;
            let _e679 = x_2;
            param_88 = (_e679 + 2i);
            let _e681 = y_2;
            param_89 = _e681;
            let _e682 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_88), (&param_89));
            let _e683 = across_2;
            let _e688 = light_6;
            light_6 = (_e688 + (max(vec3<f32>(dot(_e670, _e671), dot(_e676, _e677), dot(_e682, _e683)), vec3<f32>(0f, 0f, 0f)) * _e667));
            let _e690 = weight;
            let _e691 = total;
            total = (_e691 + _e690);
            continue;
        } else {
            break;
        }
        continuing {
            let _e693 = i_5;
            i_5 = (_e693 + 1i);
        }
    }
    let _e695 = light_6;
    let _e696 = total;
    let _e699 = (_e695 / vec3(max(_e696, 0.000000000001f)));
    let _e700 = inside_4;
    return vec4<f32>(_e699.x, _e699.y, _e699.z, _e700);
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
    let _e386 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e386);
    let _e388 = chart;
    let _e389 = width;
    let _e400 = unnamed_1.bakedLight[2i][3u];
    let _e402 = chart;
    let _e403 = width;
    param_90 = (_e388 - (i32(floor((f32(_e388) / f32(_e389)))) * _e389));
    param_91 = (i32(_e400) + (_e402 / _e403));
    let _e406 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_90), (&param_91));
    place = _e406;
    let _e409 = unnamed_1.bakedLight[0i];
    let _e411 = place;
    let _e416 = place;
    at_7 = (((_e409.xy + _e411.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e416.zw - vec2(1f))));
    let _e422 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e422));
    let _e425 = at_7;
    let _e426 = size_2;
    let _e428 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e425 / _e426), 0f);
    light_7 = _e428.xyz;
    let _e430 = at_7;
    let _e434 = unnamed_1.bakedLight[0i][3u];
    let _e437 = size_2;
    let _e439 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e430 + vec2<f32>(0f, _e434)) / _e437), 0f);
    from_2 = _e439.xyz;
    let _e441 = from_2;
    let _e442 = surfaceNormal;
    param_92 = _e442;
    let _e443 = (*n_6);
    param_93 = _e443;
    let _e444 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_92), (&param_93));
    flatLight = (1f + max(dot(_e441, _e444), 0f));
    let _e448 = light_7;
    let _e449 = from_2;
    let _e450 = (*n_6);
    let _e453 = flatLight;
    return (_e448 * clamp(((1f + dot(_e449, _e450)) / _e453), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: vec3<f32>;
    var phi_8047_: bool;

    phi_8047_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e380 = unnamed_1.bakedLight[0i][2u];
        phi_8047_ = (_e380 < 0.5f);
    }
    let _e383 = phi_8047_;
    if _e383 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e386 = unnamed_1.skyLight[1i];
    let _e387 = _e386.xyz;
    if false {
        let _e392 = (*n_7);
        param_94 = _e392;
        let _e393 = lightmapLight_u0028_vf3_u003b((&param_94));
        local_13 = vec4<f32>(_e393.x, _e393.y, _e393.z, 1f);
    } else {
        let _e398 = (*n_7);
        param_95 = _e398;
        let _e399 = (*v_2);
        param_96 = _e399;
        let _e400 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_95), (&param_96));
        local_13 = _e400;
    }
    let _e401 = local_13;
    return (vec4<f32>(_e387.x, _e387.y, _e387.z, 1f) * _e401);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7531_: bool;

    phi_7531_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e374 = unnamed_1.reflectionData[3i][0u];
        phi_7531_ = (_e374 < 0.5f);
    }
    let _e377 = phi_7531_;
    if _e377 {
        return 1f;
    }
    let _e378 = gl_FragCoord_1;
    let _e381 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e378.xy), 0i);
    return _e381.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e372 = (*ndc_1);
    uv_2 = ((_e372.xy * 0.5f) + vec2(0.5f));
    let _e378 = uv_2[1u];
    uv_2[1u] = (1f - _e378);
    let _e381 = uv_2;
    return _e381;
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
    var phi_6909_: bool;
    var phi_6916_: bool;
    var phi_6924_: bool;
    var phi_6931_: bool;
    var phi_7088_: bool;
    var phi_7109_: bool;

    let _e429 = unnamed_1.reflectionData[0i];
    settings = _e429;
    let _e432 = unnamed_1.reflectionData[1i];
    history = _e432;
    phi_6909_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e437 = unnamed_1.reflectionData[3i][1u];
        phi_6909_ = (_e437 < 0.5f);
    }
    let _e440 = phi_6909_;
    phi_6916_ = _e440;
    if !(_e440) {
        let _e443 = history[2u];
        phi_6916_ = (_e443 < 0.5f);
    }
    let _e446 = phi_6916_;
    phi_6924_ = _e446;
    if !(_e446) {
        let _e448 = (*roughness_3);
        let _e450 = history[0u];
        phi_6924_ = (_e448 >= _e450);
    }
    let _e453 = phi_6924_;
    phi_6931_ = _e453;
    if !(_e453) {
        let _e456 = settings[0u];
        phi_6931_ = (_e456 <= 0f);
    }
    let _e459 = phi_6931_;
    if _e459 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e460 = (*v_3);
    let _e462 = (*n_8);
    r_2 = reflect(-(_e460), _e462);
    let _e465 = history[0u];
    let _e468 = history[0u];
    let _e469 = (*roughness_3);
    let _e472 = r_2;
    let _e473 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e465), _e468, _e469)) * (1f - smoothstep(0.55f, 0.9f, dot(_e472, _e473))));
    let _e478 = fade;
    if (_e478 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e481 = settings[1u];
    reach_2 = _e481;
    let _e483 = settings[3u];
    thickness = _e483;
    let _e485 = settings[2u];
    steps = i32(_e485);
    let _e488 = unnamed.camera;
    let _e490 = world;
    eyeDistance_1 = distance(_e488.xyz, _e490);
    let _e492 = world;
    let _e493 = (*n_8);
    let _e494 = eyeDistance_1;
    start_1 = (_e492 + (_e493 * max(0.01f, (0.002f * _e494))));
    let _e501 = unnamed_1.reflectionMatrices[0i];
    let _e502 = start_1;
    origin = (_e501 * vec4<f32>(_e502.x, _e502.y, _e502.z, 1f));
    let _e510 = unnamed_1.reflectionMatrices[0i];
    let _e511 = r_2;
    along = (_e510 * vec4<f32>(_e511.x, _e511.y, _e511.z, 0f));
    let _e518 = history[1u];
    if (_e518 < 0f) {
        local_14 = 0f;
    } else {
        let _e520 = gl_FragCoord_1;
        let _e523 = history[1u];
        local_14 = fract((52.982918f * fract(dot((_e520.xy + vec2((5.588238f * _e523))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e531 = local_14;
    early = _e531;
    last_3 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e532 = k_2;
        if (_e532 <= 64i) {
            let _e534 = k_2;
            let _e535 = steps;
            if (_e534 > _e535) {
                break;
            }
            let _e537 = k_2;
            let _e539 = early;
            let _e541 = steps;
            f_1 = ((f32(_e537) - _e539) / f32(_e541));
            let _e544 = reach_2;
            let _e545 = f_1;
            let _e547 = f_1;
            t_1 = ((_e544 * _e545) * _e547);
            let _e549 = origin;
            let _e550 = along;
            let _e551 = t_1;
            clip = (_e549 + (_e550 * _e551));
            let _e555 = clip[3u];
            if (_e555 <= 0f) {
                break;
            }
            let _e557 = clip;
            let _e560 = clip[3u];
            ndc_2 = (_e557.xyz / vec3(_e560));
            let _e563 = ndc_2;
            let _e567 = any((abs(_e563.xy) > vec2<f32>(1f, 1f)));
            phi_7088_ = _e567;
            if !(_e567) {
                let _e570 = ndc_2[2u];
                phi_7088_ = (_e570 < 0f);
            }
            let _e573 = phi_7088_;
            if _e573 {
                break;
            }
            let _e574 = ndc_2;
            param_97 = _e574;
            let _e575 = historyUV_u0028_vf3_u003b((&param_97));
            let _e576 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e575, 0f);
            d_5 = _e576.x;
            let _e578 = d_5;
            let _e579 = (_e578 > 0f);
            phi_7109_ = _e579;
            if _e579 {
                let _e580 = d_5;
                let _e582 = ndc_2[2u];
                phi_7109_ = (_e580 > _e582);
            }
            let _e585 = phi_7109_;
            if _e585 {
                let _e588 = unnamed_1.reflectionMatrices[1i];
                let _e589 = ndc_2;
                let _e590 = _e589.xy;
                let _e591 = d_5;
                h_1 = (_e588 * vec4<f32>(_e590.x, _e590.y, _e591, 1f));
                let _e597 = unnamed.camera;
                let _e599 = start_1;
                let _e600 = r_2;
                let _e601 = t_1;
                let _e606 = unnamed.camera;
                let _e608 = h_1;
                let _e611 = h_1[3u];
                gap_2 = (distance(_e597.xyz, (_e599 + (_e600 * _e601))) - distance(_e606.xyz, (_e608.xyz / vec3(_e611))));
                let _e616 = gap_2;
                let _e617 = thickness;
                let _e618 = t_1;
                let _e619 = last_3;
                if (_e616 < (_e617 + (_e618 - _e619))) {
                    let _e623 = t_1;
                    found = _e623;
                    break;
                }
            }
            let _e624 = t_1;
            last_3 = _e624;
            continue;
        } else {
            break;
        }
        continuing {
            let _e625 = k_2;
            k_2 = (_e625 + 1i);
        }
    }
    let _e627 = found;
    if (_e627 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e629 = last_3;
    lo_3 = _e629;
    let _e630 = found;
    hi_3 = _e630;
    k_3 = 0i;
    loop {
        let _e631 = k_3;
        if (_e631 < 6i) {
            let _e633 = lo_3;
            let _e634 = hi_3;
            mid_1 = (0.5f * (_e633 + _e634));
            let _e637 = origin;
            let _e638 = along;
            let _e639 = mid_1;
            clip_1 = (_e637 + (_e638 * _e639));
            let _e642 = clip_1;
            let _e645 = clip_1[3u];
            ndc_3 = (_e642.xyz / vec3(_e645));
            let _e648 = ndc_3;
            param_98 = _e648;
            let _e649 = historyUV_u0028_vf3_u003b((&param_98));
            let _e650 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e649, 0f);
            d_6 = _e650.x;
            let _e652 = d_6;
            let _e654 = ndc_3[2u];
            if (_e652 > _e654) {
                let _e656 = mid_1;
                hi_3 = _e656;
            } else {
                let _e657 = mid_1;
                lo_3 = _e657;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e658 = k_3;
            k_3 = (_e658 + 1i);
        }
    }
    let _e660 = origin;
    let _e661 = along;
    let _e662 = hi_3;
    clip_2 = (_e660 + (_e661 * _e662));
    let _e665 = clip_2;
    let _e668 = clip_2[3u];
    ndc_4 = (_e665.xyz / vec3(_e668));
    let _e671 = ndc_4;
    param_99 = _e671;
    let _e672 = historyUV_u0028_vf3_u003b((&param_99));
    uv_3 = _e672;
    let _e673 = uv_3;
    let _e674 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e673, 0f);
    d_7 = _e674.x;
    let _e676 = d_7;
    if (_e676 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e680 = unnamed_1.reflectionMatrices[1i];
    let _e681 = ndc_4;
    let _e682 = _e681.xy;
    let _e683 = d_7;
    h_2 = (_e680 * vec4<f32>(_e682.x, _e682.y, _e683, 1f));
    let _e688 = h_2;
    let _e691 = h_2[3u];
    hit_2 = (_e688.xyz / vec3(_e691));
    let _e696 = unnamed_1.reflectionMatrices[2i];
    let _e697 = hit_2;
    before_1 = (_e696 * vec4<f32>(_e697.x, _e697.y, _e697.z, 1f));
    let _e704 = before_1[3u];
    if (_e704 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e706 = before_1;
    let _e709 = before_1[3u];
    previous = (_e706.xyz / vec3(_e709));
    let _e712 = previous;
    if any((abs(_e712.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e717 = previous;
    param_100 = _e717;
    let _e718 = historyUV_u0028_vf3_u003b((&param_100));
    back = _e718;
    let _e719 = back;
    let _e720 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e719, 0f);
    pd = _e720.x;
    let _e722 = pd;
    if (_e722 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e726 = unnamed_1.reflectionMatrices[3i];
    let _e727 = previous;
    let _e728 = _e727.xy;
    let _e729 = pd;
    ph = (_e726 * vec4<f32>(_e728.x, _e728.y, _e729, 1f));
    let _e734 = thickness;
    let _e737 = unnamed.camera;
    let _e739 = hit_2;
    tolerance = max((0.5f * _e734), (0.02f * distance(_e737.xyz, _e739)));
    let _e743 = ph;
    let _e746 = ph[3u];
    let _e749 = hit_2;
    let _e751 = tolerance;
    if (distance((_e743.xyz / vec3(_e746)), _e749) > _e751) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e753 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e753));
    let _e756 = size_3;
    limit = (vec2(1f) - (vec2(0.5f) / _e756));
    let _e761 = back;
    let _e762 = size_3;
    let _e765 = limit;
    let _e767 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e761, (vec2(0.5f) / _e762), _e765), 0f);
    c_5 = _e767.xyz;
    let _e769 = (*roughness_3);
    let _e770 = (*roughness_3);
    let _e772 = hi_3;
    let _e775 = unnamed.camera;
    let _e777 = hit_2;
    spread_1 = min((((_e769 * _e770) * _e772) / max(distance(_e775.xyz, _e777), 0.1f)), 0.05f);
    let _e782 = spread_1;
    let _e784 = size_3[1u];
    if ((_e782 * _e784) >= 1f) {
        let _e787 = spread_1;
        let _e789 = size_3[1u];
        let _e792 = size_3[0u];
        let _e794 = spread_1;
        o = vec2<f32>(((_e787 * _e789) / _e792), _e794);
        let _e796 = back;
        let _e797 = o;
        let _e799 = size_3;
        let _e802 = limit;
        let _e804 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e796 + _e797), (vec2(0.5f) / _e799), _e802), 0f);
        let _e806 = c_5;
        c_5 = (_e806 + _e804.xyz);
        let _e808 = back;
        let _e809 = o;
        let _e811 = size_3;
        let _e814 = limit;
        let _e816 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e808 - _e809), (vec2(0.5f) / _e811), _e814), 0f);
        let _e818 = c_5;
        c_5 = (_e818 + _e816.xyz);
        let _e820 = back;
        let _e822 = o[0u];
        let _e824 = o[1u];
        let _e828 = size_3;
        let _e831 = limit;
        let _e833 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e820 + vec2<f32>(_e822, -(_e824))), (vec2(0.5f) / _e828), _e831), 0f);
        let _e835 = c_5;
        c_5 = (_e835 + _e833.xyz);
        let _e837 = back;
        let _e839 = o[0u];
        let _e842 = o[1u];
        let _e845 = size_3;
        let _e848 = limit;
        let _e850 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e837 + vec2<f32>(-(_e839), _e842)), (vec2(0.5f) / _e845), _e848), 0f);
        let _e852 = c_5;
        c_5 = (_e852 + _e850.xyz);
        let _e854 = c_5;
        c_5 = (_e854 * 0.2f);
    }
    let _e857 = surfaceMode[1u];
    if (_e857 < 0.5f) {
        let _e859 = c_5;
        param_101 = _e859;
        let _e860 = srgbToLinear_u0028_vf3_u003b((&param_101));
        c_5 = _e860;
    }
    let _e863 = unnamed.sun[3u];
    let _e865 = c_5;
    c_5 = (_e865 / vec3(max(_e863, 0.000001f)));
    let _e868 = uv_3;
    let _e869 = uv_3;
    let _e873 = back;
    let _e874 = back;
    edge_2 = min(min(_e868, (vec2(1f) - _e869)), min(_e873, (vec2(1f) - _e874)));
    let _e879 = fade;
    let _e881 = edge_2[0u];
    let _e883 = edge_2[1u];
    confidence = (_e879 * smoothstep(0f, 0.06f, min(_e881, _e883)));
    let _e887 = hi_3;
    let _e888 = reach_2;
    let _e892 = confidence;
    confidence = (_e892 * (1f - smoothstep(0.75f, 1f, (_e887 / _e888))));
    let _e894 = c_5;
    let _e895 = max(_e894, vec3<f32>(0f, 0f, 0f));
    let _e896 = confidence;
    let _e898 = settings[0u];
    return vec4<f32>(_e895.x, _e895.y, _e895.z, (_e896 * _e898));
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

    let _e444 = unnamed_1.localLights[0i][1u];
    intensity = _e444;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e445 = (*n_9);
    param_102 = _e445;
    let _e446 = (*v_4);
    param_103 = _e446;
    let _e447 = (*roughness_4);
    param_104 = _e447;
    let _e448 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_102), (&param_103), (&param_104));
    traced = _e448;
    let _e449 = screenOcclusion_u0028_();
    let _e450 = (*ao_1);
    (*ao_1) = (_e450 * _e449);
    let _e452 = (*n_9);
    param_105 = _e452;
    let _e453 = (*v_4);
    param_106 = _e453;
    let _e454 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
    baked = _e454;
    let _e455 = intensity;
    if (_e455 < 0f) {
        let _e457 = baked;
        let _e460 = baked[3u];
        let _e463 = (*base_2);
        let _e465 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e457.xyz, vec3(_e460)) * _e463) * (1f - _e465));
        let _e469 = traced[3u];
        if (_e469 > 0f) {
            let _e471 = (*n_9);
            let _e472 = (*v_4);
            nv = clamp(dot(_e471, _e472), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e475 = (*roughness_4);
            let _e476 = c0_;
            let _e478 = c1_;
            q_1 = ((_e476 * _e475) + _e478);
            let _e481 = q_1[0u];
            let _e483 = q_1[0u];
            let _e485 = nv;
            let _e490 = q_1[0u];
            let _e493 = q_1[1u];
            a004_ = ((min((_e481 * _e483), exp2((-9.28f * _e485))) * _e490) + _e493);
            let _e495 = a004_;
            let _e497 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e495) + _e497.zw);
            let _e500 = traced;
            let _e503 = traced[3u];
            let _e505 = keptSpecular;
            let _e508 = (*base_2);
            let _e509 = (*metallic_1);
            let _e513 = ab[0u];
            let _e516 = ab[1u];
            let _e517 = keptSpecular;
            let _e518 = (*metallic_1);
            let _e524 = (*ao_1);
            (*reflection_1) = (((_e500.xyz * _e503) * ((mix(vec3((0.04f * _e505)), _e508, vec3(_e509)) * _e513) + vec3((_e516 * mix(_e517, 1f, _e518))))) * _e524);
        }
        let _e526 = ambient;
        let _e527 = (*ao_1);
        let _e529 = (*reflection_1);
        return ((_e526 * _e527) + _e529);
    }
    let _e534 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e534, 1f);
    let _e536 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e536));
    let _e539 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e539).x) / 6f);
    let _e547 = unnamed_1.bakedLight[3i][3u];
    if (_e547 > 0f) {
        let _e552 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e552;
        let _e553 = textureDimensions(environmentMapTexture, 0i);
        let _e556 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e553)) / vec2(_e556));
    }
    let _e559 = (*v_4);
    let _e561 = (*n_9);
    r_3 = reflect(-(_e559), _e561);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e566 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e566);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e568 = i_6;
        if (_e568 < 4i) {
            let _e570 = i_6;
            let _e571 = probes;
            let _e573 = rest;
            if ((_e570 >= _e571) || (_e573 <= 0f)) {
                break;
            }
            let _e576 = i_6;
            param_107 = _e576;
            let _e577 = world;
            param_108 = _e577;
            let _e578 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_107), (&param_108));
            let _e579 = rest;
            w_1 = min(_e578, _e579);
            let _e581 = w_1;
            if (_e581 <= 0f) {
                continue;
            }
            let _e583 = w_1;
            let _e584 = i_6;
            let _e590 = unnamed_1.reflectionData[(5i + (2i * _e584))][3u];
            scale = (_e583 * _e590);
            let _e592 = scale;
            let _e593 = i_6;
            param_109 = _e593;
            let _e594 = world;
            param_110 = _e594;
            let _e595 = r_3;
            param_111 = _e595;
            let _e596 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_109), (&param_110), (&param_111));
            param_112 = _e596;
            let _e597 = pitch_3;
            param_113 = _e597;
            let _e598 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_112), (&param_113));
            let _e599 = i_6;
            param_114 = _e598;
            param_115 = f32((_e599 + 1i));
            let _e602 = (*roughness_4);
            param_116 = _e602;
            let _e603 = grid_2;
            param_117 = _e603;
            let _e604 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_114), (&param_115), (&param_116), (&param_117));
            let _e606 = prefiltered;
            prefiltered = (_e606 + (_e604 * _e592));
            let _e608 = scale;
            let _e609 = (*n_9);
            param_118 = _e609;
            let _e610 = pitch_3;
            param_119 = _e610;
            let _e611 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
            let _e612 = i_6;
            param_120 = _e611;
            param_121 = f32((_e612 + 1i));
            let _e615 = grid_2;
            param_122 = _e615;
            let _e616 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_120), (&param_121), (&param_122));
            let _e618 = irradianceOverPi;
            irradianceOverPi = (_e618 + (_e616 * _e608));
            let _e620 = w_1;
            let _e621 = rest;
            rest = (_e621 - _e620);
            continue;
        } else {
            break;
        }
        continuing {
            let _e623 = i_6;
            i_6 = (_e623 + 1i);
        }
    }
    let _e625 = rest;
    if (_e625 > 0f) {
        let _e627 = rest;
        let _e628 = intensity;
        let _e633 = unnamed_1.hazeColors[0i][3u];
        let _e636 = r_3;
        param_123 = _e636;
        let _e637 = pitch_3;
        param_124 = _e637;
        let _e638 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_123), (&param_124));
        param_125 = _e638;
        param_126 = 0f;
        let _e639 = (*roughness_4);
        param_127 = _e639;
        let _e640 = grid_2;
        param_128 = _e640;
        let _e641 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e643 = prefiltered;
        prefiltered = (_e643 + (_e641 * ((_e627 * _e628) * (1f - _e633))));
        let _e645 = rest;
        let _e646 = intensity;
        let _e648 = (*n_9);
        param_129 = _e648;
        let _e649 = pitch_3;
        param_130 = _e649;
        let _e650 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_129), (&param_130));
        param_131 = _e650;
        param_132 = 0f;
        let _e651 = grid_2;
        param_133 = _e651;
        let _e652 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_131), (&param_132), (&param_133));
        let _e654 = irradianceOverPi;
        irradianceOverPi = (_e654 + (_e652 * (_e645 * _e646)));
    }
    let _e657 = baked[3u];
    if (_e657 > 0f) {
        let _e659 = baked;
        let _e662 = irradianceOverPi;
        dark = min(1f, (dot(_e659.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e662, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e667 = dark;
        let _e669 = baked[3u];
        let _e671 = prefiltered;
        prefiltered = (_e671 * mix(1f, _e667, _e669));
        let _e673 = irradianceOverPi;
        let _e674 = baked;
        let _e677 = baked[3u];
        irradianceOverPi = mix(_e673, _e674.xyz, vec3(_e677));
    }
    let _e680 = (*n_9);
    param_134 = _e680;
    let _e681 = r_3;
    param_135 = _e681;
    let _e682 = (*roughness_4);
    param_136 = _e682;
    let _e683 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_134), (&param_135), (&param_136));
    liveLight = _e683;
    let _e684 = mirrorShare;
    let _e687 = traced[3u];
    traced[3u] = (_e687 * (1f - _e684));
    let _e690 = prefiltered;
    let _e692 = liveLight[3u];
    let _e695 = liveLight;
    let _e698 = traced;
    let _e701 = traced[3u];
    prefiltered = mix(((_e690 * (1f - _e692)) + _e695.xyz), _e698.xyz, vec3(_e701));
    let _e704 = (*n_9);
    let _e705 = (*v_4);
    let _e708 = (*roughness_4);
    param_137 = vec2<f32>(clamp(dot(_e704, _e705), 0f, 1f), _e708);
    let _e710 = pitch_3;
    param_138 = _e710;
    let _e711 = innerTile_u0028_vf2_u003b_f1_u003b((&param_137), (&param_138));
    lut = _e711;
    let _e712 = lut;
    let _e714 = grid_2;
    let _e716 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e712 + vec2<f32>(0f, 7f)) / _e714), 0f);
    ab_1 = _e716.xy;
    let _e718 = keptSpecular;
    let _e721 = (*base_2);
    let _e722 = (*metallic_1);
    f0_ = mix(vec3((0.04f * _e718)), _e721, vec3(_e722));
    let _e725 = f0_;
    let _e727 = ab_1[0u];
    let _e730 = ab_1[1u];
    let _e731 = keptSpecular;
    let _e732 = (*metallic_1);
    f_2 = ((_e725 * _e727) + vec3((_e730 * mix(_e731, 1f, _e732))));
    let _e737 = (*ao_1);
    let _e738 = prefiltered;
    let _e740 = f_2;
    (*reflection_1) = ((_e738 * _e737) * _e740);
    let _e742 = (*reflection_1);
    let _e743 = (*ao_1);
    let _e744 = irradianceOverPi;
    let _e746 = (*base_2);
    let _e748 = (*metallic_1);
    let _e751 = f_2;
    return (_e742 + ((((_e744 * _e743) * _e746) * (1f - _e748)) * (vec3(1f) - _e751)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e377 = (*areaShare);
    (*areaShare) = clamp(_e377, 0.000001f, 0.9999f);
    let _e379 = (*upright);
    let _e380 = (*upright);
    let _e382 = (*areaShare);
    if ((_e379 * _e380) > _e382) {
        let _e384 = (*upright);
        return max(_e384, 0f);
    }
    let _e386 = (*upright);
    let _e387 = (*upright);
    areaSlope = sqrt(max((1f - (_e386 * _e387)), 0.000001f));
    let _e392 = (*areaShare);
    areaCot = sqrt(((1f / _e392) - 1f));
    let _e396 = areaCot;
    let _e398 = (*upright);
    let _e400 = areaSlope;
    areaCut = clamp(((-(_e396) * _e398) / _e400), -1f, 1f);
    let _e403 = areaSlope;
    let _e404 = areaCut;
    let _e405 = areaCut;
    areaChord = (_e403 * sqrt((1f - (_e404 * _e405))));
    let _e410 = (*upright);
    let _e411 = areaCut;
    let _e414 = areaCot;
    let _e415 = areaChord;
    let _e418 = (*areaShare);
    let _e420 = areaChord;
    let _e421 = areaCot;
    areaSum = ((((_e410 * acos(_e411)) - (_e414 * _e415)) * _e418) + atan2(_e420, _e421));
    let _e424 = areaSum;
    let _e425 = (*areaShare);
    return max(0f, (_e424 / (3.1415927f * _e425)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_15: f32;

    let _e375 = (*a_2);
    let _e376 = (*b_1);
    areaPerp = cross(_e375, _e376);
    let _e378 = areaPerp;
    areaSine = length(_e378);
    let _e380 = areaPerp;
    let _e381 = areaSine;
    if (_e381 > 0.0001f) {
        let _e383 = areaSine;
        let _e384 = (*a_2);
        let _e385 = (*b_1);
        let _e388 = areaSine;
        local_15 = (atan2(_e383, dot(_e384, _e385)) / _e388);
    } else {
        local_15 = 1f;
    }
    let _e390 = local_15;
    return (_e380 * _e390);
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

    let _e387 = (*areaCenter);
    let _e388 = (*areaSide);
    let _e390 = (*areaRise);
    a_3 = normalize(((_e387 - _e388) - _e390));
    let _e393 = (*areaCenter);
    let _e394 = (*areaSide);
    let _e396 = (*areaRise);
    b_2 = normalize(((_e393 + _e394) - _e396));
    let _e399 = (*areaCenter);
    let _e400 = (*areaSide);
    let _e402 = (*areaRise);
    c_6 = normalize(((_e399 + _e400) + _e402));
    let _e405 = (*areaCenter);
    let _e406 = (*areaSide);
    let _e408 = (*areaRise);
    d_8 = normalize(((_e405 - _e406) + _e408));
    let _e411 = a_3;
    param_139 = _e411;
    let _e412 = b_2;
    param_140 = _e412;
    let _e413 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_139), (&param_140));
    let _e414 = b_2;
    param_141 = _e414;
    let _e415 = c_6;
    param_142 = _e415;
    let _e416 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_141), (&param_142));
    let _e418 = c_6;
    param_143 = _e418;
    let _e419 = d_8;
    param_144 = _e419;
    let _e420 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
    let _e422 = d_8;
    param_145 = _e422;
    let _e423 = a_3;
    param_146 = _e423;
    let _e424 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_145), (&param_146));
    total_1 = ((((_e413 + _e416) + _e420) + _e424) * 0.5f);
    let _e427 = total_1;
    let _e428 = (*areaCenter);
    if (dot(_e427, _e428) < 0f) {
        let _e431 = total_1;
        local_16 = -(_e431);
    } else {
        let _e433 = total_1;
        local_16 = _e433;
    }
    let _e434 = local_16;
    return _e434;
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

    let _e423 = (*v_5);
    let _e425 = (*n_10);
    areaMirror = reflect(-(_e423), _e425);
    let _e427 = areaMirror;
    let _e428 = (*areaFacing);
    slant_1 = dot(_e427, _e428);
    let _e430 = (*areaCenter_1);
    let _e431 = (*areaFacing);
    areaAhead = dot(_e430, _e431);
    let _e433 = slant_1;
    if (_e433 < -0.0001f) {
        let _e435 = areaAhead;
        let _e436 = slant_1;
        local_17 = (_e435 / _e436);
    } else {
        let _e438 = (*areaCenter_1);
        local_17 = (10000f * length(_e438));
    }
    let _e441 = local_17;
    reach_3 = _e441;
    let _e442 = areaMirror;
    let _e443 = reach_3;
    let _e445 = (*areaCenter_1);
    areaPoint = ((_e442 * _e443) - _e445);
    let _e447 = (*areaCenter_1);
    let _e448 = (*areaSide_1);
    let _e449 = areaPoint;
    let _e450 = (*areaSide_1);
    let _e452 = (*areaSide_1);
    let _e453 = (*areaSide_1);
    let _e459 = (*areaRise_1);
    let _e460 = areaPoint;
    let _e461 = (*areaRise_1);
    let _e463 = (*areaRise_1);
    let _e464 = (*areaRise_1);
    nearest_1 = ((_e447 + (_e448 * clamp((dot(_e449, _e450) / dot(_e452, _e453)), -1f, 1f))) + (_e459 * clamp((dot(_e460, _e461) / dot(_e463, _e464)), -1f, 1f)));
    let _e470 = nearest_1;
    l = normalize(_e470);
    let _e472 = (*v_5);
    let _e473 = l;
    param_147 = (_e472 + _e473);
    let _e475 = (*n_10);
    param_148 = _e475;
    let _e476 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_147), (&param_148));
    h_3 = _e476;
    let _e477 = (*n_10);
    let _e478 = l;
    nl = clamp(dot(_e477, _e478), 0f, 1f);
    let _e481 = (*n_10);
    let _e482 = (*v_5);
    nv_1 = clamp(dot(_e481, _e482), 0f, 1f);
    let _e485 = (*n_10);
    let _e486 = h_3;
    nh = clamp(dot(_e485, _e486), 0f, 1f);
    let _e489 = (*v_5);
    let _e490 = h_3;
    vh = clamp(dot(_e489, _e490), 0f, 1f);
    let _e493 = (*roughness_5);
    let _e494 = (*roughness_5);
    let _e496 = (*roughness_5);
    let _e498 = (*roughness_5);
    a2_ = (((_e493 * _e494) * _e496) * _e498);
    let _e500 = nh;
    let _e501 = nh;
    let _e504 = a2_;
    let _e505 = nh;
    let _e507 = nh;
    f_3 = ((1f - (_e500 * _e501)) + ((_e504 * _e505) * _e507));
    let _e510 = nl;
    let _e511 = nv_1;
    let _e512 = nv_1;
    let _e514 = a2_;
    let _e517 = a2_;
    let _e521 = nv_1;
    let _e522 = nl;
    let _e523 = nl;
    let _e525 = a2_;
    let _e528 = a2_;
    smith = ((_e510 * sqrt((((_e511 * _e512) * (1f - _e514)) + _e517))) + (_e521 * sqrt((((_e522 * _e523) * (1f - _e525)) + _e528))));
    let _e533 = smith;
    if (_e533 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e535 = a2_;
    let _e536 = f_3;
    let _e538 = f_3;
    let _e541 = smith;
    let _e544 = nl;
    areaLobe = (((_e535 / ((3.1415927f * _e536) * _e538)) * (0.5f / _e541)) * _e544);
    let _e546 = areaLobe;
    let _e547 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e546 * _e547), 50f))));
    let _e553 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e553);
    let _e555 = areaRough;
    if (_e555 < 1f) {
        let _e557 = (*v_5);
        let _e558 = (*n_10);
        let _e561 = (*n_10)[0u];
        if (abs(_e561) < 0.9f) {
            let _e564 = (*n_10);
            local_18 = normalize(cross(_e564, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e567 = (*n_10);
            local_18 = normalize(cross(_e567, vec3<f32>(0f, 1f, 0f)));
        }
        param_149 = cross(_e557, _e558);
        let _e570 = local_18;
        param_150 = _e570;
        let _e571 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_149), (&param_150));
        areaAcross = _e571;
        let _e572 = (*roughness_5);
        let _e574 = (*roughness_5);
        areaWide = ((2f * _e572) * _e574);
        let _e576 = areaWide;
        let _e577 = nv_1;
        areaNarrow = (_e576 * max(_e577, 0.05f));
        let _e580 = areaAcross;
        let _e581 = areaWide;
        let _e583 = (_e580 / vec3(_e581));
        let _e584 = areaAcross;
        let _e585 = areaMirror;
        let _e587 = areaNarrow;
        let _e589 = (cross(_e584, _e585) / vec3(_e587));
        let _e590 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e583.x, _e583.y, _e583.z), vec3<f32>(_e589.x, _e589.y, _e589.z), vec3<f32>(_e590.x, _e590.y, _e590.z)));
        let _e605 = areaSqueeze;
        let _e606 = (*areaCenter_1);
        let _e608 = areaSqueeze;
        let _e609 = (*areaSide_1);
        let _e611 = areaSqueeze;
        let _e612 = (*areaRise_1);
        param_151 = (_e605 * _e606);
        param_152 = (_e608 * _e609);
        param_153 = (_e611 * _e612);
        let _e614 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_151), (&param_152), (&param_153));
        areaGathered = _e614;
        let _e615 = areaGathered;
        areaShare_1 = length(_e615);
        let _e617 = areaSqueeze;
        let _e618 = l;
        areaToward = (_e617 * _e618);
        let _e620 = areaToward;
        let _e621 = areaToward;
        areaSpread = dot(_e620, _e621);
        let _e624 = areaToward[2u];
        let _e626 = areaWide;
        let _e628 = areaNarrow;
        let _e630 = areaSpread;
        let _e632 = areaSpread;
        areaDensity = (max(_e624, 0f) / ((((3.1415927f * _e626) * _e628) * _e630) * _e632));
        let _e635 = areaShare_1;
        if (_e635 > 0.000000001f) {
            let _e637 = areaShare_1;
            let _e640 = areaGathered[2u];
            let _e641 = areaShare_1;
            let _e643 = areaShare_1;
            param_154 = (_e640 / _e641);
            param_155 = (_e643 / 3.1415927f);
            let _e645 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_154), (&param_155));
            let _e647 = areaLobe;
            let _e648 = areaDensity;
            local_19 = (((_e637 / 3.1415927f) * _e645) * min((_e647 / max(_e648, 0.000000001f)), 1.5f));
        } else {
            local_19 = 0f;
        }
        let _e653 = local_19;
        areaInLobe = _e653;
        let _e654 = areaInLobe;
        let _e655 = areaFilled;
        let _e656 = areaRough;
        areaFilled = mix(_e654, _e655, _e656);
    }
    let _e658 = vh;
    schlick = pow((1f - _e658), 5f);
    let _e661 = keptSpecular;
    let _e662 = schlick;
    let _e667 = (*base_3);
    let _e668 = schlick;
    let _e671 = (*metallic_2);
    areaFresnel = mix(vec3((_e661 * (0.04f + (0.96f * _e662)))), mix(_e667, vec3<f32>(1f, 1f, 1f), vec3(_e668)), vec3(_e671));
    let _e674 = areaFresnel;
    let _e675 = (*highlight);
    let _e676 = areaFilled;
    let _e679 = (*solidAngle);
    return (_e674 * (((_e675 * _e676) * 3.1415927f) / max(_e679, 0.000000001f)));
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_8: ptr<function, f32>) -> f32 {
    var k_4: i32;
    var before_2: f32;
    var local_20: f32;
    var local_21: f32;
    var smokeAfter: f32;
    var local_22: f32;

    let _e379 = (*at_8);
    (*at_8) = clamp(_e379, 0f, 8f);
    let _e381 = (*at_8);
    k_4 = min(i32(_e381), 7i);
    let _e384 = k_4;
    if (_e384 == 0i) {
        local_20 = 0f;
    } else {
        let _e386 = k_4;
        if (_e386 <= 4i) {
            let _e388 = k_4;
            let _e391 = (*smokeNear)[(_e388 - 1i)];
            local_21 = _e391;
        } else {
            let _e392 = k_4;
            let _e395 = (*smokeFar)[(_e392 - 5i)];
            local_21 = _e395;
        }
        let _e396 = local_21;
        local_20 = _e396;
    }
    let _e397 = local_20;
    before_2 = _e397;
    let _e398 = k_4;
    if (_e398 < 4i) {
        let _e400 = k_4;
        let _e402 = (*smokeNear)[_e400];
        local_22 = _e402;
    } else {
        let _e403 = k_4;
        let _e406 = (*smokeFar)[(_e403 - 4i)];
        local_22 = _e406;
    }
    let _e407 = local_22;
    smokeAfter = _e407;
    let _e408 = before_2;
    let _e409 = smokeAfter;
    let _e410 = (*at_8);
    let _e411 = k_4;
    return exp(-(mix(_e408, _e409, (_e410 - f32(_e411)))));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e371 = (*index_2);
    let _e373 = (*index_2);
    let _e377 = textureLoad(localLightDataTexture, vec2<i32>((_e371 & 255i), (_e373 >> u32(8i))), 0i);
    return _e377;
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
    var phi_2839_: bool;
    var phi_2858_: bool;

    let _e398 = unnamed_1.localLights[1i][3u];
    let _e400 = (*i_7);
    let _e404 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e398) + (3i * (_e400 - i32(_e404))));
    let _e409 = (*ray_1);
    let _e411 = smokeMore;
    param_156 = (_e411 + 1i);
    let _e413 = lightTexel_u0028_i1_u003b((&param_156));
    let _e416 = smokeMore;
    param_157 = (_e416 + 2i);
    let _e418 = lightTexel_u0028_i1_u003b((&param_157));
    at_9 = ((length(_e409) - _e413.w) * _e418.w);
    let _e421 = at_9;
    if (_e421 <= 0f) {
        return 1f;
    }
    let _e423 = (*ray_1);
    let _e425 = (*ray_1)[0u];
    let _e428 = (*ray_1)[1u];
    let _e432 = (*ray_1)[2u];
    o_1 = (_e423 / vec3(max(((abs(_e425) + abs(_e428)) + abs(_e432)), 0.000000001f)));
    let _e439 = o_1[2u];
    if (_e439 >= 0f) {
        let _e441 = o_1;
        local_23 = _e441.xy;
    } else {
        let _e443 = o_1;
        let _e449 = o_1[0u];
        let _e453 = o_1[1u];
        local_23 = ((vec2(1f) - abs(_e443.yx)) * vec2<f32>(select(-1f, 1f, (_e449 >= 0f)), select(-1f, 1f, (_e453 >= 0f))));
    }
    let _e458 = local_23;
    q_2 = _e458;
    let _e459 = q_2;
    uv_4 = ((((_e459 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e466 = uv_4;
    first_1 = floor(_e466);
    let _e468 = uv_4;
    let _e469 = first_1;
    f_4 = (_e468 - _e469);
    let _e474 = unnamed_1.smokeMap[3i][0u];
    let _e476 = (*smokeSlot);
    let _e489 = unnamed_1.smokeMap[3i][1u];
    let _e491 = (*smokeSlot);
    origin_1 = vec2<i32>((i32(_e474) + (128i * (_e476 - (i32(floor((f32(_e476) / f32(2i)))) * 2i)))), (i32(_e489) + (64i * (_e491 / 2i))));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_11 = 0i;
    loop {
        let _e496 = n_11;
        if (_e496 < 4i) {
            let _e498 = n_11;
            let _e500 = n_11;
            smokeStep = vec2<i32>((_e498 & 1i), (_e500 >> u32(1i)));
            let _e504 = first_1;
            let _e506 = smokeStep;
            texel_2 = (vec2<i32>(_e504) + _e506);
            let _e509 = smokeStep[0u];
            if (_e509 == 1i) {
                let _e512 = f_4[0u];
                local_24 = _e512;
            } else {
                let _e514 = f_4[0u];
                local_24 = (1f - _e514);
            }
            let _e516 = local_24;
            let _e518 = smokeStep[1u];
            if (_e518 == 1i) {
                let _e521 = f_4[1u];
                local_25 = _e521;
            } else {
                let _e523 = f_4[1u];
                local_25 = (1f - _e523);
            }
            let _e525 = local_25;
            share_1 = (_e516 * _e525);
            let _e528 = texel_2[0u];
            let _e529 = (_e528 < 0i);
            phi_2839_ = _e529;
            if !(_e529) {
                let _e532 = texel_2[0u];
                phi_2839_ = (_e532 > 63i);
            }
            let _e535 = phi_2839_;
            if _e535 {
                let _e537 = texel_2[0u];
                let _e540 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e537, 0i, 63i), (63i - _e540));
            }
            let _e544 = texel_2[1u];
            let _e545 = (_e544 < 0i);
            phi_2858_ = _e545;
            if !(_e545) {
                let _e548 = texel_2[1u];
                phi_2858_ = (_e548 > 63i);
            }
            let _e551 = phi_2858_;
            if _e551 {
                let _e553 = texel_2[0u];
                let _e556 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e553), clamp(_e556, 0i, 63i));
            }
            let _e559 = origin_1;
            let _e560 = texel_2;
            texel_2 = (_e559 + (clamp(_e560, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e564 = share_1;
            let _e565 = texel_2;
            let _e566 = textureLoad(localLightDataTexture, _e565, 0i);
            let _e568 = smokeNear_1;
            smokeNear_1 = (_e568 + (_e566 * _e564));
            let _e570 = share_1;
            let _e571 = texel_2;
            let _e573 = textureLoad(localLightDataTexture, (_e571 + vec2<i32>(1i, 0i)), 0i);
            let _e575 = smokeFar_1;
            smokeFar_1 = (_e575 + (_e573 * _e570));
            continue;
        } else {
            break;
        }
        continuing {
            let _e577 = n_11;
            n_11 = (_e577 + 1i);
        }
    }
    let _e579 = smokeNear_1;
    param_158 = _e579;
    let _e580 = smokeFar_1;
    param_159 = _e580;
    let _e581 = at_9;
    param_160 = _e581;
    let _e582 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_158), (&param_159), (&param_160));
    return _e582;
}

fn pastOccluder_u0028_f1_u003b(gap_3: ptr<function, f32>) -> f32 {
    var local_26: f32;

    let _e372 = (*gap_3);
    if (_e372 <= 0f) {
        local_26 = 1f;
    } else {
        let _e374 = (*gap_3);
        let _e376 = lightDepth;
        local_26 = exp((-(_e374) / max(_e376, 0.000001f)));
    }
    let _e380 = local_26;
    return _e380;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e370 = lightDepth;
    return (_e370 > 0f);
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_10: i32;
    var param_161: i32;
    var param_162: i32;
    var param_163: i32;
    var param_164: i32;

    let _e379 = unnamed_1.localLights[0i][0u];
    let _e382 = (*tile_1);
    at_10 = ((4i * i32(_e379)) + (4i * _e382));
    let _e385 = at_10;
    param_161 = _e385;
    let _e386 = lightTexel_u0028_i1_u003b((&param_161));
    let _e387 = at_10;
    param_162 = (_e387 + 1i);
    let _e389 = lightTexel_u0028_i1_u003b((&param_162));
    let _e390 = at_10;
    param_163 = (_e390 + 2i);
    let _e392 = lightTexel_u0028_i1_u003b((&param_163));
    let _e393 = at_10;
    param_164 = (_e393 + 3i);
    let _e395 = lightTexel_u0028_i1_u003b((&param_164));
    return mat4x4<f32>(vec4<f32>(_e386.x, _e386.y, _e386.z, _e386.w), vec4<f32>(_e389.x, _e389.y, _e389.z, _e389.w), vec4<f32>(_e392.x, _e392.y, _e392.z, _e392.w), vec4<f32>(_e395.x, _e395.y, _e395.z, _e395.w));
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
    var phi_4407_: bool;
    var phi_4418_: bool;

    let _e419 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e419));
    let _e423 = size_4[0u];
    tile_2 = vec2((_e423 / 6f));
    let _e426 = (*setting);
    slot = (i32(_e426) - 1i);
    let _e430 = size_4[1u];
    let _e432 = tile_2[1u];
    rows = i32(((_e430 / _e432) + 0.5f));
    let _e436 = (*distanceToLight);
    let _e439 = tile_2[0u];
    footprint = ((2f * _e436) / _e439);
    let _e441 = (*shadowSpread);
    let _e442 = footprint;
    footprint = (_e442 * _e441);
    let _e444 = surfaceNormal;
    param_165 = _e444;
    param_166 = vec3<f32>(0f, 1f, 0f);
    let _e445 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
    normal = _e445;
    let _e446 = normal;
    let _e447 = (*l_1);
    nl_1 = dot(_e446, _e447);
    let _e449 = nl_1;
    if (_e449 < 0f) {
        let _e451 = normal;
        normal = -(_e451);
    }
    let _e453 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e453 > 1f));
    let _e456 = world;
    let _e457 = shadowOffset;
    let _e459 = footprint;
    let _e460 = normal;
    let _e461 = nl_1;
    let _e462 = nl_1;
    let _e468 = towardLight;
    let _e469 = (*l_1);
    receiver = ((_e456 + _e457) + (((_e460 * sqrt(max(0f, (1f - (_e461 * _e462))))) + (_e469 * _e468)) * _e459));
    let _e474 = (*spot_2);
    if _e474 {
        local_27 = 0i;
    } else {
        let _e475 = receiver;
        let _e476 = (*position);
        param_167 = (_e475 - _e476);
        let _e478 = pointFace_u0028_vf3_u003b((&param_167));
        local_27 = _e478;
    }
    let _e479 = local_27;
    face_3 = _e479;
    let _e480 = slot;
    let _e481 = rows;
    let _e483 = face_3;
    let _e485 = slot;
    let _e486 = rows;
    cell_2 = vec2<i32>(((_e480 / _e481) + _e483), (_e485 - (i32(floor((f32(_e485) / f32(_e486)))) * _e486)));
    let _e496 = cell_2[1u];
    let _e499 = cell_2[0u];
    param_168 = ((6i * _e496) + _e499);
    let _e501 = localShadowMatrix_u0028_i1_u003b((&param_168));
    let _e502 = receiver;
    clip_3 = (_e501 * vec4<f32>(_e502.x, _e502.y, _e502.z, 1f));
    let _e509 = clip_3[3u];
    if (_e509 <= 0f) {
        return 1f;
    }
    let _e511 = clip_3;
    let _e514 = clip_3[3u];
    p_5 = (_e511.xyz / vec3(_e514));
    let _e518 = p_5[2u];
    let _e519 = (_e518 < 0f);
    phi_4407_ = _e519;
    if !(_e519) {
        let _e522 = p_5[2u];
        phi_4407_ = (_e522 > 1f);
    }
    let _e525 = phi_4407_;
    phi_4418_ = _e525;
    if !(_e525) {
        let _e527 = p_5;
        phi_4418_ = any((abs(_e527.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e533 = phi_4418_;
    if _e533 {
        return 1f;
    }
    let _e534 = p_5;
    uv_5 = ((_e534.xy * 0.5f) + vec2(0.5f));
    let _e540 = uv_5[1u];
    uv_5[1u] = (1f - _e540);
    let _e543 = uv_5;
    let _e544 = tile_2;
    texel_3 = ((_e543 * _e544) - vec2(0.5f));
    let _e548 = texel_3;
    first_2 = (floor(_e548) + vec2(0.5f));
    let _e552 = tile_2;
    let _e553 = cell_2;
    origin_2 = (_e552 * vec2<f32>(_e553));
    let _e556 = origin_2;
    let _e557 = first_2;
    let _e558 = tile_2;
    let _e563 = size_4;
    lo_4 = ((_e556 + clamp(_e557, vec2<f32>(0.5f, 0.5f), (_e558 - vec2(0.5f)))) / _e563);
    let _e565 = origin_2;
    let _e566 = first_2;
    let _e569 = tile_2;
    let _e574 = size_4;
    hi_4 = ((_e565 + clamp((_e566 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e569 - vec2(0.5f)))) / _e574);
    let _e576 = texel_3;
    f_5 = fract(_e576);
    let _e579 = p_5[2u];
    z = (_e579 - 0.0000005f);
    let _e581 = lo_4;
    let _e582 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e581, 0f);
    let _e585 = hi_4[0u];
    let _e587 = lo_4[1u];
    let _e589 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e585, _e587), 0f);
    let _e592 = lo_4[0u];
    let _e594 = hi_4[1u];
    let _e596 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e592, _e594), 0f);
    let _e598 = hi_4;
    let _e599 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e598, 0f);
    storedDepth = vec4<f32>(_e582.x, _e589.x, _e596.x, _e599.x);
    let _e602 = entersSurface_u0028_();
    lightEnters = _e602;
    let _e603 = lightEnters;
    if _e603 {
        let _e605 = cell_2[1u];
        let _e608 = cell_2[0u];
        param_169 = ((6i * _e605) + _e608);
        let _e610 = localShadowMatrix_u0028_i1_u003b((&param_169));
        m = _e610;
        let _e613 = m[0][2u];
        let _e616 = m[1][2u];
        let _e619 = m[2][2u];
        alongZ = vec3<f32>(_e613, _e616, _e619);
        let _e623 = m[0][3u];
        let _e626 = m[1][3u];
        let _e629 = m[2][3u];
        alongW = vec3<f32>(_e623, _e626, _e629);
        let _e631 = alongZ;
        let _e632 = alongW;
        let _e634 = alongW;
        let _e635 = alongW;
        slope = (dot(_e631, _e632) / dot(_e634, _e635));
        let _e640 = m[3][2u];
        let _e641 = slope;
        let _e644 = m[3][3u];
        start_2 = (_e640 - (_e641 * _e644));
        let _e648 = clip_3[3u];
        let _e649 = start_2;
        let _e650 = storedDepth;
        let _e651 = slope;
        gap_4 = (vec4(_e648) - (vec4(_e649) / min((_e650 - vec4(_e651)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e660 = gap_4[0u];
        param_170 = _e660;
        let _e661 = pastOccluder_u0028_f1_u003b((&param_170));
        a_4 = _e661;
        let _e663 = gap_4[1u];
        param_171 = _e663;
        let _e664 = pastOccluder_u0028_f1_u003b((&param_171));
        b_3 = _e664;
        let _e666 = gap_4[2u];
        param_172 = _e666;
        let _e667 = pastOccluder_u0028_f1_u003b((&param_172));
        c_7 = _e667;
        let _e669 = gap_4[3u];
        param_173 = _e669;
        let _e670 = pastOccluder_u0028_f1_u003b((&param_173));
        d_9 = _e670;
    } else {
        let _e671 = z;
        let _e673 = storedDepth[0u];
        a_4 = step(_e671, _e673);
        let _e675 = z;
        let _e677 = storedDepth[1u];
        b_3 = step(_e675, _e677);
        let _e679 = z;
        let _e681 = storedDepth[2u];
        c_7 = step(_e679, _e681);
        let _e683 = z;
        let _e685 = storedDepth[3u];
        d_9 = step(_e683, _e685);
    }
    let _e687 = a_4;
    let _e688 = b_3;
    let _e690 = f_5[0u];
    let _e692 = c_7;
    let _e693 = d_9;
    let _e695 = f_5[0u];
    let _e698 = f_5[1u];
    let _e700 = (*setting);
    return mix(mix(mix(_e687, _e688, _e690), mix(_e692, _e693, _e695), _e698), 1f, fract(_e700));
}

fn patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b(patternCorner: ptr<function, vec2<i32>>, patternSpot: ptr<function, vec2<f32>>, patternMip: ptr<function, i32>, patternPlain: ptr<function, bool>) -> vec3<f32> {
    var patternCount: i32;
    var patternAt: vec2<f32>;
    var patternEntry: vec2<i32>;
    var patternPart: vec2<f32>;
    var patternFour: vec4<f32>;
    var patternShare: vec4<f32>;
    var patternRed: vec4<f32>;
    var patternGreen: vec4<f32>;
    var patternBlue: vec4<f32>;

    let _e383 = (*patternMip);
    patternCount = (256i >> u32(_e383));
    let _e386 = (*patternSpot);
    let _e390 = patternCount;
    patternAt = ((clamp(_e386, vec2(0f), vec2(1f)) * f32((_e390 - 1i))) + vec2(0.5f));
    let _e396 = patternAt;
    let _e398 = patternCount;
    patternEntry = min(vec2<i32>(_e396), vec2((_e398 - 1i)));
    let _e402 = patternAt;
    let _e403 = patternEntry;
    patternPart = (_e402 - vec2<f32>(_e403));
    let _e406 = (*patternMip);
    if (_e406 > 0i) {
        let _e408 = (*patternMip);
        let _e413 = patternEntry;
        patternEntry = (_e413 + vec2<i32>(256i, (256i - (512i >> u32(_e408)))));
    }
    let _e415 = (*patternCorner);
    let _e416 = patternEntry;
    let _e418 = textureLoad(localLightDataTexture, (_e415 + _e416), 0i);
    patternFour = _e418;
    let _e420 = patternPart[0u];
    let _e423 = patternPart[1u];
    let _e427 = patternPart[0u];
    let _e429 = patternPart[1u];
    let _e433 = patternPart[0u];
    let _e436 = patternPart[1u];
    let _e439 = patternPart[0u];
    let _e441 = patternPart[1u];
    patternShare = vec4<f32>(((1f - _e420) * (1f - _e423)), (_e427 * (1f - _e429)), ((1f - _e433) * _e436), (_e439 * _e441));
    let _e444 = (*patternPlain);
    if _e444 {
        let _e445 = patternFour;
        let _e446 = patternShare;
        return vec3(dot(_e445, _e446));
    }
    let _e449 = patternFour;
    patternRed = floor((_e449 / vec4(65536f)));
    let _e453 = patternFour;
    let _e454 = patternRed;
    patternGreen = floor(((_e453 - (_e454 * 65536f)) / vec4(256f)));
    let _e460 = patternFour;
    let _e461 = patternRed;
    let _e464 = patternGreen;
    patternBlue = ((_e460 - (_e461 * 65536f)) - (_e464 * 256f));
    let _e467 = patternRed;
    let _e468 = patternRed;
    let _e470 = patternShare;
    let _e472 = patternGreen;
    let _e473 = patternGreen;
    let _e475 = patternShare;
    let _e477 = patternBlue;
    let _e478 = patternBlue;
    let _e480 = patternShare;
    return (vec3<f32>(dot((_e467 * _e468), _e470), dot((_e472 * _e473), _e475), dot((_e477 * _e478), _e480)) / vec3(65025f));
}

fn lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(patternRecord: ptr<function, i32>, patternAxis: ptr<function, vec3<f32>>, ray_2: ptr<function, vec3<f32>>, dx: ptr<function, vec3<f32>>, dy: ptr<function, vec3<f32>>) -> vec3<f32> {
    var patternRight: vec3<f32>;
    var param_174: i32;
    var patternPlace: vec3<f32>;
    var param_175: i32;
    var patternRise: vec3<f32>;
    var patternFlat: vec2<f32>;
    var patternX: vec2<f32>;
    var patternY: vec2<f32>;
    var patternAhead: f32;
    var patternKind: i32;
    var patternSpot_1: vec2<f32>;
    var patternBlur: f32;
    var patternFar: f32;
    var patternOut: f32;
    var local_28: f32;
    var patternLine: vec3<f32>;
    var patternTurn: f32;
    var patternMip_1: f32;
    var patternSharp: i32;
    var patternMix: f32;
    var patternCorner_1: vec2<i32>;
    var patternPlain_1: bool;
    var patternLight: vec3<f32>;
    var param_176: vec2<i32>;
    var param_177: vec2<f32>;
    var param_178: i32;
    var param_179: bool;
    var param_180: vec2<i32>;
    var param_181: vec2<f32>;
    var param_182: i32;
    var param_183: bool;

    let _e406 = (*patternRecord);
    param_174 = (_e406 + 1i);
    let _e408 = lightTexel_u0028_i1_u003b((&param_174));
    patternRight = _e408.xyz;
    let _e410 = (*patternRecord);
    param_175 = (_e410 + 2i);
    let _e412 = lightTexel_u0028_i1_u003b((&param_175));
    patternPlace = _e412.xyz;
    let _e414 = patternRight;
    let _e415 = (*patternAxis);
    patternRise = cross(_e414, _e415);
    let _e417 = (*ray_2);
    let _e418 = patternRight;
    let _e420 = (*ray_2);
    let _e421 = patternRise;
    patternFlat = vec2<f32>(dot(_e417, _e418), dot(_e420, _e421));
    let _e424 = (*dx);
    let _e425 = patternRight;
    let _e427 = (*dx);
    let _e428 = patternRise;
    patternX = vec2<f32>(dot(_e424, _e425), dot(_e427, _e428));
    let _e431 = (*dy);
    let _e432 = patternRight;
    let _e434 = (*dy);
    let _e435 = patternRise;
    patternY = vec2<f32>(dot(_e431, _e432), dot(_e434, _e435));
    let _e438 = (*ray_2);
    let _e439 = (*patternAxis);
    patternAhead = dot(_e438, _e439);
    let _e442 = patternPlace[2u];
    patternKind = i32(_e442);
    let _e444 = patternKind;
    if ((_e444 & 1i) == 0i) {
        let _e447 = patternAhead;
        if (_e447 <= 0.00001f) {
            return vec3<f32>(0f, 0f, 0f);
        }
        let _e449 = patternAhead;
        let _e450 = patternFlat;
        patternFlat = (_e450 / vec2(_e449));
        let _e454 = patternFlat[0u];
        let _e456 = patternFlat[1u];
        patternSpot_1 = (vec2(0.5f) + (vec2<f32>(_e454, -(_e456)) * 0.5f));
        let _e462 = patternX;
        let _e463 = patternFlat;
        let _e464 = (*dx);
        let _e465 = (*patternAxis);
        let _e470 = patternAhead;
        patternX = (((_e462 - (_e463 * dot(_e464, _e465))) * 0.5f) / vec2(_e470));
        let _e473 = patternY;
        let _e474 = patternFlat;
        let _e475 = (*dy);
        let _e476 = (*patternAxis);
        let _e481 = patternAhead;
        patternY = (((_e473 - (_e474 * dot(_e475, _e476))) * 0.5f) / vec2(_e481));
        let _e484 = patternX;
        let _e485 = patternX;
        let _e487 = patternY;
        let _e488 = patternY;
        patternBlur = max(dot(_e484, _e485), dot(_e487, _e488));
    } else {
        let _e491 = (*ray_2);
        patternFar = max(length(_e491), 0.00001f);
        let _e494 = patternFlat;
        patternOut = length(_e494);
        let _e496 = patternOut;
        let _e497 = patternFar;
        if (_e496 > (0.000001f * _e497)) {
            let _e501 = patternFlat[0u];
            let _e503 = patternFlat[1u];
            local_28 = fract((atan2(_e501, _e503) / 6.2831855f));
        } else {
            local_28 = 0f;
        }
        let _e507 = local_28;
        let _e508 = patternAhead;
        let _e510 = patternFar;
        patternSpot_1 = vec2<f32>(_e507, (acos(clamp((-(_e508) / _e510), -1f, 1f)) / 3.1415927f));
        let _e516 = (*ray_2);
        let _e517 = patternFar;
        patternLine = (_e516 / vec3(_e517));
        let _e520 = patternLine;
        let _e521 = (*dx);
        let _e522 = patternLine;
        let _e525 = (*dx);
        (*dx) = (_e525 - (_e520 * dot(_e521, _e522)));
        let _e527 = patternLine;
        let _e528 = (*dy);
        let _e529 = patternLine;
        let _e532 = (*dy);
        (*dy) = (_e532 - (_e527 * dot(_e528, _e529)));
        let _e534 = patternFar;
        let _e536 = patternOut;
        let _e538 = patternFar;
        patternTurn = ((3.1415927f * _e534) * clamp(((2f * _e536) / _e538), 0.5f, 1f));
        let _e542 = (*dx);
        let _e543 = (*dx);
        let _e545 = (*dy);
        let _e546 = (*dy);
        let _e549 = patternTurn;
        let _e550 = patternTurn;
        patternBlur = (max(dot(_e542, _e543), dot(_e545, _e546)) / (_e549 * _e550));
    }
    let _e553 = patternBlur;
    patternMip_1 = clamp((0.5f * log2(max((_e553 * 65025f), 1f))), 0f, 7f);
    let _e559 = patternMip_1;
    patternSharp = i32(_e559);
    let _e561 = patternMip_1;
    let _e562 = patternSharp;
    patternMix = (_e561 - f32(_e562));
    let _e565 = patternPlace;
    patternCorner_1 = vec2<i32>(_e565.xy);
    let _e568 = patternKind;
    patternPlain_1 = ((_e568 & 2i) != 0i);
    let _e571 = patternCorner_1;
    param_176 = _e571;
    let _e572 = patternSpot_1;
    param_177 = _e572;
    let _e573 = patternSharp;
    param_178 = _e573;
    let _e574 = patternPlain_1;
    param_179 = _e574;
    let _e575 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_176), (&param_177), (&param_178), (&param_179));
    patternLight = _e575;
    let _e576 = patternMix;
    let _e578 = patternSharp;
    if ((_e576 > 0f) && (_e578 < 7i)) {
        let _e581 = patternLight;
        let _e582 = patternSharp;
        let _e584 = patternCorner_1;
        param_180 = _e584;
        let _e585 = patternSpot_1;
        param_181 = _e585;
        param_182 = (_e582 + 1i);
        let _e586 = patternPlain_1;
        param_183 = _e586;
        let _e587 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_180), (&param_181), (&param_182), (&param_183));
        let _e588 = patternMix;
        patternLight = mix(_e581, _e587, vec3(_e588));
    }
    let _e591 = patternLight;
    return _e591;
}

fn coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(a2_1: ptr<function, f32>, highlight_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var coatHalf: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var coatFall: f32;
    var smith_1: f32;

    let _e383 = (*v_6);
    let _e384 = (*l_2);
    param_184 = (_e383 + _e384);
    let _e386 = (*n_12);
    param_185 = _e386;
    let _e387 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_184), (&param_185));
    coatHalf = _e387;
    let _e388 = (*n_12);
    let _e389 = (*l_2);
    nl_2 = clamp(dot(_e388, _e389), 0f, 1f);
    let _e392 = (*n_12);
    let _e393 = (*v_6);
    nv_2 = clamp(dot(_e392, _e393), 0f, 1f);
    let _e396 = (*n_12);
    let _e397 = coatHalf;
    nh_1 = clamp(dot(_e396, _e397), 0f, 1f);
    let _e400 = nh_1;
    let _e401 = nh_1;
    let _e404 = (*a2_1);
    let _e405 = nh_1;
    let _e407 = nh_1;
    coatFall = ((1f - (_e400 * _e401)) + ((_e404 * _e405) * _e407));
    let _e410 = nl_2;
    let _e411 = nv_2;
    let _e412 = nv_2;
    let _e414 = (*a2_1);
    let _e417 = (*a2_1);
    let _e421 = nv_2;
    let _e422 = nl_2;
    let _e423 = nl_2;
    let _e425 = (*a2_1);
    let _e428 = (*a2_1);
    smith_1 = ((_e410 * sqrt((((_e411 * _e412) * (1f - _e414)) + _e417))) + (_e421 * sqrt((((_e422 * _e423) * (1f - _e425)) + _e428))));
    let _e433 = smith_1;
    if (_e433 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e435 = nl_2;
    let _e436 = (*highlight_1);
    let _e438 = (*a2_1);
    let _e440 = coatFall;
    let _e441 = coatFall;
    let _e444 = smith_1;
    let _e447 = (*v_6);
    let _e448 = coatHalf;
    return vec3((((((_e435 * _e436) * _e438) / (_e440 * _e441)) * (0.5f / _e444)) * (0.04f + (0.96f * pow((1f - clamp(dot(_e447, _e448), 0f, 1f)), 5f)))));
}

fn throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(coatShare: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>) -> f32 {
    let _e374 = (*n_13);
    let _e375 = (*v_7);
    let _e382 = (*n_13);
    let _e383 = (*l_3);
    let _e391 = (*coatShare);
    return mix(1f, ((0.96f - (0.96f * pow((1f - clamp(dot(_e374, _e375), 0f, 1f)), 5f))) * (0.96f - (0.96f * pow((1f - clamp(dot(_e382, _e383), 0f, 1f)), 5f)))), _e391);
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, a2_2: ptr<function, f32>, highlight_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var nl_3: f32;
    var nv_3: f32;
    var nh_2: f32;
    var vh_1: f32;
    var f_6: f32;
    var distribution: f32;
    var smith_2: f32;
    var specular: f32;
    var local_29: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e392 = (*v_8);
    let _e393 = (*l_4);
    param_186 = (_e392 + _e393);
    let _e395 = (*n_14);
    param_187 = _e395;
    let _e396 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_186), (&param_187));
    h_4 = _e396;
    let _e397 = (*n_14);
    let _e398 = (*l_4);
    nl_3 = clamp(dot(_e397, _e398), 0f, 1f);
    let _e401 = (*n_14);
    let _e402 = (*v_8);
    nv_3 = clamp(dot(_e401, _e402), 0f, 1f);
    let _e405 = (*n_14);
    let _e406 = h_4;
    nh_2 = clamp(dot(_e405, _e406), 0f, 1f);
    let _e409 = (*v_8);
    let _e410 = h_4;
    vh_1 = clamp(dot(_e409, _e410), 0f, 1f);
    let _e413 = nh_2;
    let _e414 = nh_2;
    let _e417 = (*a2_2);
    let _e418 = nh_2;
    let _e420 = nh_2;
    f_6 = ((1f - (_e413 * _e414)) + ((_e417 * _e418) * _e420));
    let _e423 = (*a2_2);
    let _e424 = f_6;
    let _e426 = f_6;
    distribution = (_e423 / ((3.1415927f * _e424) * _e426));
    let _e429 = nl_3;
    let _e430 = nv_3;
    let _e431 = nv_3;
    let _e433 = (*a2_2);
    let _e436 = (*a2_2);
    let _e440 = nv_3;
    let _e441 = nl_3;
    let _e442 = nl_3;
    let _e444 = (*a2_2);
    let _e447 = (*a2_2);
    smith_2 = ((_e429 * sqrt((((_e430 * _e431) * (1f - _e433)) + _e436))) + (_e440 * sqrt((((_e441 * _e442) * (1f - _e444)) + _e447))));
    let _e452 = smith_2;
    if (_e452 > 0f) {
        let _e454 = (*highlight_2);
        let _e455 = distribution;
        let _e457 = smith_2;
        local_29 = ((_e454 * _e455) * (0.5f / _e457));
    } else {
        local_29 = 0f;
    }
    let _e460 = local_29;
    specular = _e460;
    let _e461 = vh_1;
    schlick_1 = pow((1f - _e461), 5f);
    let _e464 = (*base_4);
    let _e467 = specular;
    let _e469 = keptSpecular;
    let _e470 = schlick_1;
    dielectric = mix((_e464 / vec3(3.1415927f)), vec3(_e467), vec3((_e469 * (0.04f + (0.96f * _e470)))));
    let _e476 = (*base_4);
    let _e477 = schlick_1;
    let _e480 = specular;
    metal = (mix(_e476, vec3<f32>(1f, 1f, 1f), vec3(_e477)) * _e480);
    let _e482 = nl_3;
    let _e484 = dielectric;
    let _e485 = metal;
    let _e486 = (*metallic_3);
    return (mix(_e484, _e485, vec3(_e486)) * (3.1415927f * _e482));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e374 = (*scatter)[0u];
    let _e376 = (*scatter)[1u];
    let _e378 = (*scatter)[2u];
    mostScatter = max(_e374, max(_e376, _e378));
    let _e381 = (*shadow_1);
    let _e384 = mostScatter;
    let _e385 = (*scatter);
    return pow(vec3(max(_e381, 0.00001f)), clamp((vec3(_e384) / max(_e385, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, a2_3: ptr<function, f32>, highlight_3: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_15: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_190: vec3<f32>;
    var param_191: f32;
    var param_192: f32;
    var param_193: f32;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;

    let _e392 = (*v_9);
    let _e393 = (*l_5);
    param_188 = (_e392 + _e393);
    let _e395 = (*n_15);
    param_189 = _e395;
    let _e396 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_188), (&param_189));
    h_5 = _e396;
    let _e397 = (*n_15);
    let _e398 = (*l_5);
    let _e401 = (*smoothNormal);
    let _e402 = (*l_5);
    let _e405 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e397, _e398)), vec3(dot(_e401, _e402)), min((_e405 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e409 = facing_1;
    let _e410 = (*scatter_1);
    let _e412 = (*scatter_1);
    wrapLight = clamp(((_e409 + _e410) / (vec3(1f) + _e412)), vec3(0f), vec3(1f));
    let _e419 = wrapLight;
    let _e421 = (*scatter_1);
    let _e425 = (*scatter_1);
    let _e429 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e419, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e421)) * (vec3(2f) + _e425)) / (vec3(2f) + (_e429 * 2f)));
    let _e434 = keptSpecular;
    let _e435 = (*v_9);
    let _e436 = h_5;
    fresnel = (_e434 * (0.04f + (0.96f * pow((1f - clamp(dot(_e435, _e436), 0f, 1f)), 5f))));
    let _e444 = (*base_5);
    let _e445 = fresnel;
    let _e448 = wrapDiffuse;
    param_190 = vec3<f32>(0f, 0f, 0f);
    param_191 = 0f;
    let _e450 = (*a2_3);
    param_192 = _e450;
    let _e451 = (*highlight_3);
    param_193 = _e451;
    let _e452 = (*n_15);
    param_194 = _e452;
    let _e453 = (*v_9);
    param_195 = _e453;
    let _e454 = (*l_5);
    param_196 = _e454;
    let _e455 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196));
    return (((_e444 * (1f - _e445)) * _e448) + _e455);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset: ptr<function, f32>) -> f32 {
    let _e372 = (*width_1);
    let _e374 = (*offset);
    let _e376 = (*offset);
    let _e378 = (*width_1);
    let _e379 = (*width_1);
    return ((0.3989423f / _e372) * exp((((-0.5f * _e374) * _e376) / (_e378 * _e379))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_4: ptr<function, f32>, t_2: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var param_197: f32;
    var param_198: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_199: f32;
    var param_200: f32;
    var edge_3: f32;
    var param_201: f32;
    var param_202: f32;
    var facing_2: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e406 = keptSpecular;
    let _e407 = (*highlight_4);
    (*highlight_4) = (_e407 * _e406);
    let _e409 = (*t_2);
    let _e410 = (*l_6);
    sinL = clamp(dot(_e409, _e410), -1f, 1f);
    let _e413 = (*t_2);
    let _e414 = (*v_10);
    sinV = clamp(dot(_e413, _e414), -1f, 1f);
    let _e417 = sinV;
    let _e419 = sinL;
    cosD = cos((0.5f * abs((asin(_e417) - asin(_e419)))));
    let _e425 = (*l_6);
    let _e426 = sinL;
    let _e427 = (*t_2);
    lAcross = (_e425 - (_e427 * _e426));
    let _e430 = (*v_10);
    let _e431 = sinV;
    let _e432 = (*t_2);
    vAcross = (_e430 - (_e432 * _e431));
    let _e435 = lAcross;
    let _e436 = vAcross;
    let _e438 = lAcross;
    let _e439 = lAcross;
    let _e441 = vAcross;
    let _e442 = vAcross;
    cosPhi = (dot(_e435, _e436) * inverseSqrt(((dot(_e438, _e439) * dot(_e441, _e442)) + 0.000001f)));
    let _e448 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e448)), 0f, 1f));
    let _e453 = (*roughness_6);
    let _e454 = (*roughness_6);
    width_2 = max((_e453 * _e454), 0.03f);
    let _e459 = unnamed.drawFiber[1u];
    scaleLean = _e459;
    let _e460 = sinL;
    let _e461 = sinV;
    sinSum = (_e460 + _e461);
    let _e463 = (*v_10);
    let _e464 = (*l_6);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e463, _e464))), 0f, 1f))), 5f);
    let _e472 = (*base_6);
    hairPigment = clamp(_e472, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e474 = (*highlight_4);
    let _e475 = sinSum;
    let _e476 = scaleLean;
    let _e479 = width_2;
    param_197 = _e479;
    param_198 = (_e475 + (2f * _e476));
    let _e480 = strandLobe_u0028_f1_u003b_f1_u003b((&param_197), (&param_198));
    let _e483 = cosHalf;
    let _e485 = grazeWeight;
    light_8 = vec3(((((_e474 * _e480) * 0.25f) * _e483) * (0.0465f + (0.9535f * _e485))));
    let _e490 = cosD;
    let _e492 = cosD;
    bentIndex = ((1.19f / _e490) + (0.36f * _e492));
    let _e495 = cosPhi;
    let _e498 = bentIndex;
    let _e501 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e495)) / _e498)) * _e501);
    let _e503 = cosD;
    let _e504 = h_6;
    let _e505 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e503 * sqrt(clamp((1f - (_e504 * _e505)), 0f, 1f)))), 5f))));
    let _e516 = hairPigment;
    let _e517 = h_6;
    let _e518 = h_6;
    let _e520 = bentIndex;
    let _e521 = bentIndex;
    let _e528 = cosD;
    passOnce = pow(_e516, vec3(((0.5f * sqrt(clamp((1f - ((_e517 * _e518) / (_e520 * _e521))), 0f, 1f))) / _e528)));
    let _e534 = unnamed.drawFiber[0u];
    let _e535 = width_2;
    let _e537 = sinSum;
    let _e538 = scaleLean;
    param_199 = (0.5f * _e535);
    param_200 = (_e537 - _e538);
    let _e540 = strandLobe_u0028_f1_u003b_f1_u003b((&param_199), (&param_200));
    let _e542 = cosPhi;
    let _e547 = passIn;
    let _e549 = passIn;
    let _e551 = passOnce;
    let _e553 = light_8;
    light_8 = (_e553 + (_e551 * ((((_e534 * _e540) * exp(((-3.65f * _e542) - 3.98f))) * _e547) * _e549)));
    let _e555 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e555)), 5f))));
    let _e562 = (*highlight_4);
    let _e563 = width_2;
    let _e565 = sinSum;
    let _e566 = scaleLean;
    param_201 = (2f * _e563);
    param_202 = (_e565 - (4f * _e566));
    let _e569 = strandLobe_u0028_f1_u003b_f1_u003b((&param_201), (&param_202));
    let _e571 = cosPhi;
    let _e576 = edge_3;
    let _e578 = edge_3;
    let _e580 = edge_3;
    let _e583 = hairPigment;
    let _e584 = cosD;
    let _e589 = light_8;
    light_8 = (_e589 + (pow(_e583, vec3((0.8f / _e584))) * (((((_e562 * _e569) * exp(((17f * _e571) - 16.78f))) * _e576) * _e578) * (1f - _e580))));
    let _e591 = vAcross;
    param_203 = _e591;
    let _e592 = (*v_10);
    param_204 = _e592;
    let _e593 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_203), (&param_204));
    facing_2 = _e593;
    let _e594 = facing_2;
    let _e595 = (*l_6);
    wrapLight_1 = clamp(((dot(_e594, _e595) + 1f) * 0.25f), 0f, 1f);
    let _e600 = hairPigment;
    pigmentLuma = max(dot(_e600, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e603 = hairPigment;
    let _e605 = wrapLight_1;
    let _e609 = hairPigment;
    let _e610 = pigmentLuma;
    let _e613 = (*shadow_2);
    let _e618 = light_8;
    light_8 = (_e618 + (((sqrt(_e603) * _e605) / vec3(3.1415927f)) * pow((_e609 / vec3(_e610)), vec3((1f - _e613)))));
    let _e620 = light_8;
    return (max(_e620, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_8: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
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
    var local_30: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_5: vec2<f32>;
    var hi_5: vec2<f32>;
    var v_11: f32;
    var lightEnters_1: bool;
    var offset_1: vec2<f32>;
    var q_3: vec2<f32>;
    var plane: f32;
    var d_10: f32;
    var local_31: f32;
    var param_205: f32;
    var offset_2: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var d_11: f32;
    var local_32: f32;
    var param_206: f32;
    var offset_3: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var d_12: f32;
    var local_33: f32;
    var param_207: f32;
    var offset_4: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var d_13: f32;
    var local_34: f32;
    var param_208: f32;
    var offset_5: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var d_14: f32;
    var local_35: f32;
    var param_209: f32;
    var offset_6: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var d_15: f32;
    var local_36: f32;
    var param_210: f32;
    var offset_7: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var d_16: f32;
    var local_37: f32;
    var param_211: f32;
    var offset_8: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var d_17: f32;
    var local_38: f32;
    var param_212: f32;
    var offset_9: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var d_18: f32;
    var local_39: f32;
    var param_213: f32;
    var offset_10: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var d_19: f32;
    var local_40: f32;
    var param_214: f32;
    var offset_11: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var d_20: f32;
    var local_41: f32;
    var param_215: f32;
    var offset_12: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var d_21: f32;
    var local_42: f32;
    var param_216: f32;

    let _e467 = (*i_8);
    let _e470 = unnamed_1.cascadeTexels[_e467];
    texel_4 = _e470;
    let _e473 = unnamed_1.cascadeView[3u];
    count_4 = _e473;
    let _e474 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e474).y);
    let _e480 = unnamed_1.cascadeSettings[1u];
    let _e481 = texel_4;
    let _e482 = size_5;
    let _e485 = size_5;
    radius = max((_e480 / (_e481 * _e482)), (1.5f / _e485));
    let _e488 = (*i_8);
    let _e491 = unnamed_1.cascadeMatrices[_e488];
    m_1 = _e491;
    let _e492 = m_1;
    let _e493 = (*p_6);
    let _e494 = (*n_16);
    let _e495 = texel_4;
    let _e498 = (_e493 + (_e494 * (1.4f * _e495)));
    c_8 = (_e492 * vec4<f32>(_e498.x, _e498.y, _e498.z, 1f));
    let _e504 = m_1;
    let _e505 = (*dpdx_);
    ex = (_e504 * vec4<f32>(_e505.x, _e505.y, _e505.z, 0f)).xyz;
    let _e512 = m_1;
    let _e513 = (*dpdy_);
    ey = (_e512 * vec4<f32>(_e513.x, _e513.y, _e513.z, 0f)).xyz;
    let _e520 = ex;
    ux = (_e520.xy * 0.5f);
    let _e523 = ey;
    uy = (_e523.xy * 0.5f);
    let _e526 = c_8;
    uv_6 = ((_e526.xy * 0.5f) + vec2(0.5f));
    let _e532 = uv_6[1u];
    uv_6[1u] = (1f - _e532);
    let _e536 = ux[1u];
    ux[1u] = -(_e536);
    let _e540 = uy[1u];
    uy[1u] = -(_e540);
    let _e544 = ux[0u];
    let _e546 = uy[1u];
    let _e549 = ux[1u];
    let _e551 = uy[0u];
    det = ((_e544 * _e546) - (_e549 * _e551));
    let _e554 = det;
    if (abs(_e554) > 0.00000000000001f) {
        let _e558 = ex[2u];
        let _e560 = uy[1u];
        let _e563 = ey[2u];
        let _e565 = ux[1u];
        let _e569 = ey[2u];
        let _e571 = ux[0u];
        let _e574 = ex[2u];
        let _e576 = uy[0u];
        let _e580 = det;
        local_30 = (vec2<f32>(((_e558 * _e560) - (_e563 * _e565)), ((_e569 * _e571) - (_e574 * _e576))) / vec2(_e580));
    } else {
        local_30 = vec2<f32>(0f, 0f);
    }
    let _e583 = local_30;
    slope_1 = _e583;
    let _e584 = radius;
    let _e586 = texel_4;
    let _e588 = size_5;
    let _e590 = (*i_8);
    let _e593 = unnamed_1.cascadeDepths[_e590];
    limit_1 = ((((4f * _e584) * _e586) * _e588) / _e593);
    let _e596 = c_8[2u];
    let _e597 = texel_4;
    let _e599 = (*i_8);
    let _e602 = unnamed_1.cascadeDepths[_e599];
    let _e605 = slope_1;
    let _e607 = size_5;
    let _e609 = limit_1;
    z_1 = ((_e596 - ((0.6f * _e597) / _e602)) - min((length(_e605) / _e607), _e609));
    let _e612 = size_5;
    lo_5 = vec2((0.5f / _e612));
    let _e615 = lo_5;
    hi_5 = (vec2<f32>(1f, 1f) - _e615);
    v_11 = 0f;
    let _e617 = entersSurface_u0028_();
    lightEnters_1 = _e617;
    let _e618 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e618);
    let _e620 = uv_6;
    let _e621 = offset_1;
    let _e623 = lo_5;
    let _e624 = hi_5;
    q_3 = clamp((_e620 + _e621), _e623, _e624);
    let _e626 = z_1;
    let _e627 = slope_1;
    let _e628 = offset_1;
    let _e630 = limit_1;
    let _e632 = limit_1;
    plane = (_e626 + clamp(dot(_e627, _e628), -(_e630), _e632));
    let _e635 = (*i_8);
    let _e638 = q_3[0u];
    let _e640 = count_4;
    let _e643 = q_3[1u];
    let _e645 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e635) + _e638) / _e640), _e643), 0f);
    d_10 = _e645.x;
    let _e647 = lightEnters_1;
    if _e647 {
        let _e648 = plane;
        let _e649 = d_10;
        let _e651 = (*i_8);
        let _e654 = unnamed_1.cascadeDepths[_e651];
        param_205 = ((_e648 - _e649) * _e654);
        let _e656 = pastOccluder_u0028_f1_u003b((&param_205));
        local_31 = _e656;
    } else {
        let _e657 = plane;
        let _e658 = d_10;
        local_31 = step(_e657, _e658);
    }
    let _e660 = local_31;
    let _e661 = v_11;
    v_11 = (_e661 + _e660);
    let _e663 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e663);
    let _e665 = uv_6;
    let _e666 = offset_2;
    let _e668 = lo_5;
    let _e669 = hi_5;
    q_4 = clamp((_e665 + _e666), _e668, _e669);
    let _e671 = z_1;
    let _e672 = slope_1;
    let _e673 = offset_2;
    let _e675 = limit_1;
    let _e677 = limit_1;
    plane_1 = (_e671 + clamp(dot(_e672, _e673), -(_e675), _e677));
    let _e680 = (*i_8);
    let _e683 = q_4[0u];
    let _e685 = count_4;
    let _e688 = q_4[1u];
    let _e690 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e680) + _e683) / _e685), _e688), 0f);
    d_11 = _e690.x;
    let _e692 = lightEnters_1;
    if _e692 {
        let _e693 = plane_1;
        let _e694 = d_11;
        let _e696 = (*i_8);
        let _e699 = unnamed_1.cascadeDepths[_e696];
        param_206 = ((_e693 - _e694) * _e699);
        let _e701 = pastOccluder_u0028_f1_u003b((&param_206));
        local_32 = _e701;
    } else {
        let _e702 = plane_1;
        let _e703 = d_11;
        local_32 = step(_e702, _e703);
    }
    let _e705 = local_32;
    let _e706 = v_11;
    v_11 = (_e706 + _e705);
    let _e708 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e708);
    let _e710 = uv_6;
    let _e711 = offset_3;
    let _e713 = lo_5;
    let _e714 = hi_5;
    q_5 = clamp((_e710 + _e711), _e713, _e714);
    let _e716 = z_1;
    let _e717 = slope_1;
    let _e718 = offset_3;
    let _e720 = limit_1;
    let _e722 = limit_1;
    plane_2 = (_e716 + clamp(dot(_e717, _e718), -(_e720), _e722));
    let _e725 = (*i_8);
    let _e728 = q_5[0u];
    let _e730 = count_4;
    let _e733 = q_5[1u];
    let _e735 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e725) + _e728) / _e730), _e733), 0f);
    d_12 = _e735.x;
    let _e737 = lightEnters_1;
    if _e737 {
        let _e738 = plane_2;
        let _e739 = d_12;
        let _e741 = (*i_8);
        let _e744 = unnamed_1.cascadeDepths[_e741];
        param_207 = ((_e738 - _e739) * _e744);
        let _e746 = pastOccluder_u0028_f1_u003b((&param_207));
        local_33 = _e746;
    } else {
        let _e747 = plane_2;
        let _e748 = d_12;
        local_33 = step(_e747, _e748);
    }
    let _e750 = local_33;
    let _e751 = v_11;
    v_11 = (_e751 + _e750);
    let _e753 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e753);
    let _e755 = uv_6;
    let _e756 = offset_4;
    let _e758 = lo_5;
    let _e759 = hi_5;
    q_6 = clamp((_e755 + _e756), _e758, _e759);
    let _e761 = z_1;
    let _e762 = slope_1;
    let _e763 = offset_4;
    let _e765 = limit_1;
    let _e767 = limit_1;
    plane_3 = (_e761 + clamp(dot(_e762, _e763), -(_e765), _e767));
    let _e770 = (*i_8);
    let _e773 = q_6[0u];
    let _e775 = count_4;
    let _e778 = q_6[1u];
    let _e780 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e770) + _e773) / _e775), _e778), 0f);
    d_13 = _e780.x;
    let _e782 = lightEnters_1;
    if _e782 {
        let _e783 = plane_3;
        let _e784 = d_13;
        let _e786 = (*i_8);
        let _e789 = unnamed_1.cascadeDepths[_e786];
        param_208 = ((_e783 - _e784) * _e789);
        let _e791 = pastOccluder_u0028_f1_u003b((&param_208));
        local_34 = _e791;
    } else {
        let _e792 = plane_3;
        let _e793 = d_13;
        local_34 = step(_e792, _e793);
    }
    let _e795 = local_34;
    let _e796 = v_11;
    v_11 = (_e796 + _e795);
    let _e798 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e798);
    let _e800 = uv_6;
    let _e801 = offset_5;
    let _e803 = lo_5;
    let _e804 = hi_5;
    q_7 = clamp((_e800 + _e801), _e803, _e804);
    let _e806 = z_1;
    let _e807 = slope_1;
    let _e808 = offset_5;
    let _e810 = limit_1;
    let _e812 = limit_1;
    plane_4 = (_e806 + clamp(dot(_e807, _e808), -(_e810), _e812));
    let _e815 = (*i_8);
    let _e818 = q_7[0u];
    let _e820 = count_4;
    let _e823 = q_7[1u];
    let _e825 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e815) + _e818) / _e820), _e823), 0f);
    d_14 = _e825.x;
    let _e827 = lightEnters_1;
    if _e827 {
        let _e828 = plane_4;
        let _e829 = d_14;
        let _e831 = (*i_8);
        let _e834 = unnamed_1.cascadeDepths[_e831];
        param_209 = ((_e828 - _e829) * _e834);
        let _e836 = pastOccluder_u0028_f1_u003b((&param_209));
        local_35 = _e836;
    } else {
        let _e837 = plane_4;
        let _e838 = d_14;
        local_35 = step(_e837, _e838);
    }
    let _e840 = local_35;
    let _e841 = v_11;
    v_11 = (_e841 + _e840);
    let _e843 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e843);
    let _e845 = uv_6;
    let _e846 = offset_6;
    let _e848 = lo_5;
    let _e849 = hi_5;
    q_8 = clamp((_e845 + _e846), _e848, _e849);
    let _e851 = z_1;
    let _e852 = slope_1;
    let _e853 = offset_6;
    let _e855 = limit_1;
    let _e857 = limit_1;
    plane_5 = (_e851 + clamp(dot(_e852, _e853), -(_e855), _e857));
    let _e860 = (*i_8);
    let _e863 = q_8[0u];
    let _e865 = count_4;
    let _e868 = q_8[1u];
    let _e870 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e860) + _e863) / _e865), _e868), 0f);
    d_15 = _e870.x;
    let _e872 = lightEnters_1;
    if _e872 {
        let _e873 = plane_5;
        let _e874 = d_15;
        let _e876 = (*i_8);
        let _e879 = unnamed_1.cascadeDepths[_e876];
        param_210 = ((_e873 - _e874) * _e879);
        let _e881 = pastOccluder_u0028_f1_u003b((&param_210));
        local_36 = _e881;
    } else {
        let _e882 = plane_5;
        let _e883 = d_15;
        local_36 = step(_e882, _e883);
    }
    let _e885 = local_36;
    let _e886 = v_11;
    v_11 = (_e886 + _e885);
    let _e888 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e888);
    let _e890 = uv_6;
    let _e891 = offset_7;
    let _e893 = lo_5;
    let _e894 = hi_5;
    q_9 = clamp((_e890 + _e891), _e893, _e894);
    let _e896 = z_1;
    let _e897 = slope_1;
    let _e898 = offset_7;
    let _e900 = limit_1;
    let _e902 = limit_1;
    plane_6 = (_e896 + clamp(dot(_e897, _e898), -(_e900), _e902));
    let _e905 = (*i_8);
    let _e908 = q_9[0u];
    let _e910 = count_4;
    let _e913 = q_9[1u];
    let _e915 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e905) + _e908) / _e910), _e913), 0f);
    d_16 = _e915.x;
    let _e917 = lightEnters_1;
    if _e917 {
        let _e918 = plane_6;
        let _e919 = d_16;
        let _e921 = (*i_8);
        let _e924 = unnamed_1.cascadeDepths[_e921];
        param_211 = ((_e918 - _e919) * _e924);
        let _e926 = pastOccluder_u0028_f1_u003b((&param_211));
        local_37 = _e926;
    } else {
        let _e927 = plane_6;
        let _e928 = d_16;
        local_37 = step(_e927, _e928);
    }
    let _e930 = local_37;
    let _e931 = v_11;
    v_11 = (_e931 + _e930);
    let _e933 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e933);
    let _e935 = uv_6;
    let _e936 = offset_8;
    let _e938 = lo_5;
    let _e939 = hi_5;
    q_10 = clamp((_e935 + _e936), _e938, _e939);
    let _e941 = z_1;
    let _e942 = slope_1;
    let _e943 = offset_8;
    let _e945 = limit_1;
    let _e947 = limit_1;
    plane_7 = (_e941 + clamp(dot(_e942, _e943), -(_e945), _e947));
    let _e950 = (*i_8);
    let _e953 = q_10[0u];
    let _e955 = count_4;
    let _e958 = q_10[1u];
    let _e960 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e950) + _e953) / _e955), _e958), 0f);
    d_17 = _e960.x;
    let _e962 = lightEnters_1;
    if _e962 {
        let _e963 = plane_7;
        let _e964 = d_17;
        let _e966 = (*i_8);
        let _e969 = unnamed_1.cascadeDepths[_e966];
        param_212 = ((_e963 - _e964) * _e969);
        let _e971 = pastOccluder_u0028_f1_u003b((&param_212));
        local_38 = _e971;
    } else {
        let _e972 = plane_7;
        let _e973 = d_17;
        local_38 = step(_e972, _e973);
    }
    let _e975 = local_38;
    let _e976 = v_11;
    v_11 = (_e976 + _e975);
    let _e978 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e978);
    let _e980 = uv_6;
    let _e981 = offset_9;
    let _e983 = lo_5;
    let _e984 = hi_5;
    q_11 = clamp((_e980 + _e981), _e983, _e984);
    let _e986 = z_1;
    let _e987 = slope_1;
    let _e988 = offset_9;
    let _e990 = limit_1;
    let _e992 = limit_1;
    plane_8 = (_e986 + clamp(dot(_e987, _e988), -(_e990), _e992));
    let _e995 = (*i_8);
    let _e998 = q_11[0u];
    let _e1000 = count_4;
    let _e1003 = q_11[1u];
    let _e1005 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e995) + _e998) / _e1000), _e1003), 0f);
    d_18 = _e1005.x;
    let _e1007 = lightEnters_1;
    if _e1007 {
        let _e1008 = plane_8;
        let _e1009 = d_18;
        let _e1011 = (*i_8);
        let _e1014 = unnamed_1.cascadeDepths[_e1011];
        param_213 = ((_e1008 - _e1009) * _e1014);
        let _e1016 = pastOccluder_u0028_f1_u003b((&param_213));
        local_39 = _e1016;
    } else {
        let _e1017 = plane_8;
        let _e1018 = d_18;
        local_39 = step(_e1017, _e1018);
    }
    let _e1020 = local_39;
    let _e1021 = v_11;
    v_11 = (_e1021 + _e1020);
    let _e1023 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1023);
    let _e1025 = uv_6;
    let _e1026 = offset_10;
    let _e1028 = lo_5;
    let _e1029 = hi_5;
    q_12 = clamp((_e1025 + _e1026), _e1028, _e1029);
    let _e1031 = z_1;
    let _e1032 = slope_1;
    let _e1033 = offset_10;
    let _e1035 = limit_1;
    let _e1037 = limit_1;
    plane_9 = (_e1031 + clamp(dot(_e1032, _e1033), -(_e1035), _e1037));
    let _e1040 = (*i_8);
    let _e1043 = q_12[0u];
    let _e1045 = count_4;
    let _e1048 = q_12[1u];
    let _e1050 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1040) + _e1043) / _e1045), _e1048), 0f);
    d_19 = _e1050.x;
    let _e1052 = lightEnters_1;
    if _e1052 {
        let _e1053 = plane_9;
        let _e1054 = d_19;
        let _e1056 = (*i_8);
        let _e1059 = unnamed_1.cascadeDepths[_e1056];
        param_214 = ((_e1053 - _e1054) * _e1059);
        let _e1061 = pastOccluder_u0028_f1_u003b((&param_214));
        local_40 = _e1061;
    } else {
        let _e1062 = plane_9;
        let _e1063 = d_19;
        local_40 = step(_e1062, _e1063);
    }
    let _e1065 = local_40;
    let _e1066 = v_11;
    v_11 = (_e1066 + _e1065);
    let _e1068 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1068);
    let _e1070 = uv_6;
    let _e1071 = offset_11;
    let _e1073 = lo_5;
    let _e1074 = hi_5;
    q_13 = clamp((_e1070 + _e1071), _e1073, _e1074);
    let _e1076 = z_1;
    let _e1077 = slope_1;
    let _e1078 = offset_11;
    let _e1080 = limit_1;
    let _e1082 = limit_1;
    plane_10 = (_e1076 + clamp(dot(_e1077, _e1078), -(_e1080), _e1082));
    let _e1085 = (*i_8);
    let _e1088 = q_13[0u];
    let _e1090 = count_4;
    let _e1093 = q_13[1u];
    let _e1095 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1085) + _e1088) / _e1090), _e1093), 0f);
    d_20 = _e1095.x;
    let _e1097 = lightEnters_1;
    if _e1097 {
        let _e1098 = plane_10;
        let _e1099 = d_20;
        let _e1101 = (*i_8);
        let _e1104 = unnamed_1.cascadeDepths[_e1101];
        param_215 = ((_e1098 - _e1099) * _e1104);
        let _e1106 = pastOccluder_u0028_f1_u003b((&param_215));
        local_41 = _e1106;
    } else {
        let _e1107 = plane_10;
        let _e1108 = d_20;
        local_41 = step(_e1107, _e1108);
    }
    let _e1110 = local_41;
    let _e1111 = v_11;
    v_11 = (_e1111 + _e1110);
    let _e1113 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1113);
    let _e1115 = uv_6;
    let _e1116 = offset_12;
    let _e1118 = lo_5;
    let _e1119 = hi_5;
    q_14 = clamp((_e1115 + _e1116), _e1118, _e1119);
    let _e1121 = z_1;
    let _e1122 = slope_1;
    let _e1123 = offset_12;
    let _e1125 = limit_1;
    let _e1127 = limit_1;
    plane_11 = (_e1121 + clamp(dot(_e1122, _e1123), -(_e1125), _e1127));
    let _e1130 = (*i_8);
    let _e1133 = q_14[0u];
    let _e1135 = count_4;
    let _e1138 = q_14[1u];
    let _e1140 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1130) + _e1133) / _e1135), _e1138), 0f);
    d_21 = _e1140.x;
    let _e1142 = lightEnters_1;
    if _e1142 {
        let _e1143 = plane_11;
        let _e1144 = d_21;
        let _e1146 = (*i_8);
        let _e1149 = unnamed_1.cascadeDepths[_e1146];
        param_216 = ((_e1143 - _e1144) * _e1149);
        let _e1151 = pastOccluder_u0028_f1_u003b((&param_216));
        local_42 = _e1151;
    } else {
        let _e1152 = plane_11;
        let _e1153 = d_21;
        local_42 = step(_e1152, _e1153);
    }
    let _e1155 = local_42;
    let _e1156 = v_11;
    v_11 = (_e1156 + _e1155);
    let _e1158 = v_11;
    return (_e1158 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_5: i32;
    var previous_1: f32;
    var i_9: i32;
    var split: f32;
    var v_12: f32;
    var param_217: i32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var band: f32;
    var f_7: f32;
    var local_43: f32;
    var local_44: f32;
    var param_222: i32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;

    let _e394 = (*p_7);
    let _e396 = unnamed.camera;
    let _e400 = unnamed_1.cascadeView;
    depth = dot((_e394 - _e396.xyz), _e400.xyz);
    let _e405 = unnamed_1.cascadeView[3u];
    count_5 = i32(_e405);
    let _e409 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e409;
    i_9 = 0i;
    loop {
        let _e410 = i_9;
        if (_e410 < 4i) {
            let _e412 = i_9;
            let _e413 = count_5;
            if (_e412 >= _e413) {
                break;
            }
            let _e415 = i_9;
            let _e418 = unnamed_1.cascadeSplits[_e415];
            split = _e418;
            let _e419 = depth;
            let _e420 = split;
            if (_e419 <= _e420) {
                let _e422 = i_9;
                param_217 = _e422;
                let _e423 = (*p_7);
                param_218 = _e423;
                let _e424 = (*n_17);
                param_219 = _e424;
                let _e425 = (*dpdx_1);
                param_220 = _e425;
                let _e426 = (*dpdy_1);
                param_221 = _e426;
                let _e427 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221));
                v_12 = _e427;
                let _e428 = split;
                let _e429 = previous_1;
                let _e433 = unnamed_1.cascadeSettings[0u];
                band = ((_e428 - _e429) * _e433);
                let _e435 = band;
                if (_e435 > 0f) {
                    let _e437 = split;
                    let _e438 = band;
                    let _e440 = split;
                    let _e441 = depth;
                    local_43 = smoothstep((_e437 - _e438), _e440, _e441);
                } else {
                    local_43 = 0f;
                }
                let _e443 = local_43;
                f_7 = _e443;
                let _e444 = f_7;
                if (_e444 > 0f) {
                    let _e446 = v_12;
                    let _e447 = i_9;
                    let _e449 = count_5;
                    if ((_e447 + 1i) < _e449) {
                        let _e451 = i_9;
                        param_222 = (_e451 + 1i);
                        let _e453 = (*p_7);
                        param_223 = _e453;
                        let _e454 = (*n_17);
                        param_224 = _e454;
                        let _e455 = (*dpdx_1);
                        param_225 = _e455;
                        let _e456 = (*dpdy_1);
                        param_226 = _e456;
                        let _e457 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_222), (&param_223), (&param_224), (&param_225), (&param_226));
                        local_44 = _e457;
                    } else {
                        local_44 = 1f;
                    }
                    let _e458 = local_44;
                    let _e459 = f_7;
                    v_12 = mix(_e446, _e458, _e459);
                }
                let _e461 = v_12;
                return _e461;
            }
            let _e462 = split;
            previous_1 = _e462;
            continue;
        } else {
            break;
        }
        continuing {
            let _e463 = i_9;
            i_9 = (_e463 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_2: ptr<function, f32>, uv_7: ptr<function, vec2<f32>>, range_1: ptr<function, f32>) -> f32 {
    var d_22: f32;
    var local_45: f32;
    var param_227: f32;

    let _e376 = (*uv_7);
    let _e377 = textureSample(shadowMapTexture, shadowMapSampler, _e376);
    d_22 = _e377.x;
    let _e379 = entersSurface_u0028_();
    if _e379 {
        let _e380 = (*z_2);
        let _e381 = d_22;
        let _e383 = (*range_1);
        param_227 = ((_e380 - _e381) * _e383);
        let _e385 = pastOccluder_u0028_f1_u003b((&param_227));
        local_45 = _e385;
    } else {
        let _e386 = (*z_2);
        let _e387 = d_22;
        local_45 = step(_e386, _e387);
    }
    let _e389 = local_45;
    return _e389;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_4: vec2<f32>;
    var fade_1: f32;
    var d_23: vec2<f32>;
    var z_3: f32;
    var range_2: f32;
    var v_13: f32;
    var param_228: f32;
    var param_229: vec2<f32>;
    var param_230: f32;
    var a_5: vec2<f32>;
    var b_4: vec2<f32>;
    var param_231: f32;
    var param_232: vec2<f32>;
    var param_233: f32;
    var param_234: f32;
    var param_235: vec2<f32>;
    var param_236: f32;
    var param_237: f32;
    var param_238: vec2<f32>;
    var param_239: f32;
    var param_240: f32;
    var param_241: vec2<f32>;
    var param_242: f32;
    var phi_617_: bool;
    var phi_624_: bool;

    let _e394 = (*p_8);
    let _e396 = (*p_8);
    edge_4 = min(_e394.xy, (vec2(1f) - _e396.xy));
    let _e402 = edge_4[0u];
    let _e404 = edge_4[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e402, _e404));
    let _e407 = fade_1;
    let _e408 = (_e407 == 0f);
    phi_617_ = _e408;
    if !(_e408) {
        let _e411 = (*p_8)[2u];
        phi_617_ = (_e411 < 0f);
    }
    let _e414 = phi_617_;
    phi_624_ = _e414;
    if !(_e414) {
        let _e417 = (*p_8)[2u];
        phi_624_ = (_e417 > 1f);
    }
    let _e420 = phi_624_;
    if _e420 {
        return 1f;
    }
    let _e421 = textureDimensions(shadowMapTexture, 0i);
    d_23 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e421)));
    let _e427 = (*p_8)[2u];
    z_3 = (_e427 - 0.00024f);
    range_2 = 0f;
    let _e432 = unnamed.drawLightProjection[0][2u];
    let _e436 = unnamed.drawLightProjection[1][2u];
    let _e440 = unnamed.drawLightProjection[2][2u];
    range_2 = (1f / max(length(vec3<f32>(_e432, _e436, _e440)), 0.000001f));
    let _e445 = z_3;
    param_228 = _e445;
    let _e446 = (*p_8);
    param_229 = _e446.xy;
    let _e448 = range_2;
    param_230 = _e448;
    let _e449 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_228), (&param_229), (&param_230));
    v_13 = _e449;
    let _e450 = d_23;
    a_5 = (_e450 * vec2<f32>(0.53f, 1.23f));
    let _e452 = d_23;
    b_4 = (_e452 * vec2<f32>(1.23f, -0.53f));
    let _e454 = (*p_8);
    let _e456 = a_5;
    let _e458 = z_3;
    param_231 = _e458;
    param_232 = (_e454.xy + _e456);
    let _e459 = range_2;
    param_233 = _e459;
    let _e460 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_231), (&param_232), (&param_233));
    let _e461 = (*p_8);
    let _e463 = a_5;
    let _e465 = z_3;
    param_234 = _e465;
    param_235 = (_e461.xy - _e463);
    let _e466 = range_2;
    param_236 = _e466;
    let _e467 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
    let _e469 = v_13;
    v_13 = (_e469 + (_e460 + _e467));
    let _e471 = (*p_8);
    let _e473 = b_4;
    let _e475 = z_3;
    param_237 = _e475;
    param_238 = (_e471.xy + _e473);
    let _e476 = range_2;
    param_239 = _e476;
    let _e477 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_237), (&param_238), (&param_239));
    let _e478 = (*p_8);
    let _e480 = b_4;
    let _e482 = z_3;
    param_240 = _e482;
    param_241 = (_e478.xy - _e480);
    let _e483 = range_2;
    param_242 = _e483;
    let _e484 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_240), (&param_241), (&param_242));
    let _e486 = v_13;
    v_13 = (_e486 + (_e477 + _e484));
    let _e488 = v_13;
    let _e490 = fade_1;
    return mix(1f, (_e488 * 0.2f), _e490);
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
    var n_18: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_46: f32;
    var local_47: f32;
    var param_243: vec4<f32>;
    var param_244: vec4<f32>;
    var param_245: f32;
    var phi_2516_: bool;
    var phi_2555_: bool;
    var phi_2566_: bool;

    phi_2516_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e392 = unnamed_1.smokeMap[3i][2u];
        phi_2516_ = (_e392 < 0.5f);
    }
    let _e395 = phi_2516_;
    if _e395 {
        return 1f;
    }
    let _e398 = unnamed_1.smokeMap[2i];
    let _e399 = (*p_9);
    at_11 = dot(_e398, vec4<f32>(_e399.x, _e399.y, _e399.z, 1f));
    let _e407 = unnamed_1.smokeMap[0i];
    let _e408 = (*p_9);
    let _e416 = unnamed_1.smokeMap[1i];
    let _e417 = (*p_9);
    uv_8 = vec2<f32>(dot(_e407, vec4<f32>(_e408.x, _e408.y, _e408.z, 1f)), dot(_e416, vec4<f32>(_e417.x, _e417.y, _e417.z, 1f)));
    let _e424 = at_11;
    let _e425 = (_e424 <= 0f);
    phi_2555_ = _e425;
    if !(_e425) {
        let _e427 = uv_8;
        phi_2555_ = any((_e427 < vec2<f32>(0f, 0f)));
    }
    let _e431 = phi_2555_;
    phi_2566_ = _e431;
    if !(_e431) {
        let _e433 = uv_8;
        let _e437 = unnamed_1.smokeMap[3i][1u];
        phi_2566_ = any((_e433 >= vec2((_e437 - 1f))));
    }
    let _e443 = phi_2566_;
    if _e443 {
        return 1f;
    }
    let _e444 = uv_8;
    a_6 = vec2<i32>(_e444);
    side_4 = vec2<i32>(2i, 1i);
    let _e449 = unnamed_1.smokeMap[3i][0u];
    let _e452 = a_6;
    let _e453 = side_4;
    corner_1 = (vec2<i32>(i32(_e449), 0i) + (_e452 * _e453));
    let _e456 = uv_8;
    let _e457 = a_6;
    f_8 = (_e456 - vec2<f32>(_e457));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_18 = 0i;
    loop {
        let _e460 = n_18;
        if (_e460 < 4i) {
            let _e462 = n_18;
            let _e464 = n_18;
            smokeStep_1 = vec2<i32>((_e462 & 1i), (_e464 >> u32(1i)));
            let _e468 = corner_1;
            let _e469 = smokeStep_1;
            let _e470 = side_4;
            texel_5 = (_e468 + (_e469 * _e470));
            let _e474 = smokeStep_1[0u];
            if (_e474 == 1i) {
                let _e477 = f_8[0u];
                local_46 = _e477;
            } else {
                let _e479 = f_8[0u];
                local_46 = (1f - _e479);
            }
            let _e481 = local_46;
            let _e483 = smokeStep_1[1u];
            if (_e483 == 1i) {
                let _e486 = f_8[1u];
                local_47 = _e486;
            } else {
                let _e488 = f_8[1u];
                local_47 = (1f - _e488);
            }
            let _e490 = local_47;
            share_2 = (_e481 * _e490);
            let _e492 = share_2;
            let _e493 = texel_5;
            let _e494 = textureLoad(localLightDataTexture, _e493, 0i);
            let _e496 = smokeNear_2;
            smokeNear_2 = (_e496 + (_e494 * _e492));
            let _e498 = share_2;
            let _e499 = texel_5;
            let _e501 = textureLoad(localLightDataTexture, (_e499 + vec2<i32>(1i, 0i)), 0i);
            let _e503 = smokeFar_2;
            smokeFar_2 = (_e503 + (_e501 * _e498));
            continue;
        } else {
            break;
        }
        continuing {
            let _e505 = n_18;
            n_18 = (_e505 + 1i);
        }
    }
    let _e507 = smokeNear_2;
    param_243 = _e507;
    let _e508 = smokeFar_2;
    param_244 = _e508;
    let _e509 = at_11;
    param_245 = _e509;
    let _e510 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_243), (&param_244), (&param_245));
    return _e510;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_10: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, layer_4: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h_7: f32;
    var at_12: vec2<f32>;
    var side_5: vec2<f32>;
    var inside_5: f32;
    var light_9: f32;
    var texel_6: vec2<i32>;
    var f_9: vec2<f32>;
    var depth_1: vec4<f32>;
    var part_1: i32;
    var local_48: f32;
    var phi_2252_: bool;
    var phi_2259_: bool;
    var phi_2266_: bool;

    phi_2252_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e386 = (*layer_4)[1u];
        phi_2252_ = (_e386 <= 0f);
    }
    let _e389 = phi_2252_;
    phi_2259_ = _e389;
    if !(_e389) {
        let _e392 = (*map)[3u];
        phi_2259_ = (_e392 <= 0f);
    }
    let _e395 = phi_2259_;
    phi_2266_ = _e395;
    if !(_e395) {
        let _e398 = (*l_7)[1u];
        phi_2266_ = (_e398 <= 0.01f);
    }
    let _e401 = phi_2266_;
    if _e401 {
        return 1f;
    }
    let _e403 = (*p_10)[1u];
    let _e405 = (*layer_4)[0u];
    let _e408 = (*layer_4)[1u];
    h_7 = max(((_e403 - _e405) / _e408), 0f);
    let _e411 = h_7;
    if (_e411 >= 1f) {
        return 1f;
    }
    let _e413 = (*p_10);
    let _e415 = (*l_7);
    let _e418 = (*layer_4)[0u];
    let _e420 = (*p_10)[1u];
    let _e423 = (*l_7)[1u];
    let _e427 = (*layer_4);
    let _e431 = (*map)[0u];
    at_12 = ((((_e413.xz + (_e415.xz * ((_e418 - _e420) / _e423))) - _e427.zw) * _e431) - vec2(0.5f));
    let _e435 = at_12;
    side_5 = abs(((_e435 / vec2(127.5f)) - vec2(1f)));
    let _e442 = side_5[0u];
    let _e444 = side_5[1u];
    inside_5 = (1f - smoothstep(0.85f, 0.99f, max(_e442, _e444)));
    let _e449 = (*map)[2u];
    light_9 = _e449;
    let _e450 = inside_5;
    if (_e450 > 0f) {
        let _e452 = at_12;
        let _e455 = (*map)[1u];
        texel_6 = (vec2<i32>(_e452) + vec2<i32>(i32(_e455), 0i));
        let _e459 = at_12;
        f_9 = fract(_e459);
        let _e461 = texel_6;
        let _e462 = textureLoad(localLightDataTexture, _e461, 0i);
        let _e463 = texel_6;
        let _e465 = textureLoad(localLightDataTexture, (_e463 + vec2<i32>(1i, 0i)), 0i);
        let _e467 = f_9[0u];
        let _e470 = texel_6;
        let _e472 = textureLoad(localLightDataTexture, (_e470 + vec2<i32>(0i, 1i)), 0i);
        let _e473 = texel_6;
        let _e475 = textureLoad(localLightDataTexture, (_e473 + vec2<i32>(1i, 1i)), 0i);
        let _e477 = f_9[0u];
        let _e481 = f_9[1u];
        depth_1 = mix(mix(_e462, _e465, vec4(_e467)), mix(_e472, _e475, vec4(_e477)), vec4(_e481));
        let _e484 = h_7;
        part_1 = i32((4f * _e484));
        let _e487 = light_9;
        let _e488 = part_1;
        let _e490 = depth_1[_e488];
        let _e491 = part_1;
        if (_e491 < 3i) {
            let _e493 = part_1;
            let _e496 = depth_1[(_e493 + 1i)];
            local_48 = _e496;
        } else {
            local_48 = 0f;
        }
        let _e497 = local_48;
        let _e498 = h_7;
        let _e504 = inside_5;
        light_9 = mix(_e487, exp(-(mix(_e490, _e497, fract((4f * _e498))))), _e504);
    }
    let _e506 = light_9;
    let _e508 = (*map)[3u];
    return mix(1f, _e506, _e508);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_19: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_8: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var clouds: f32;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec4<f32>;
    var param_251: vec4<f32>;
    var param_252: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var b_5: vec3<f32>;
    var local_49: vec3<f32>;
    var lightEnters_2: bool;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var mapped: f32;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var local_50: f32;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec2<f32>;
    var phi_2955_: bool;

    let _e416 = unnamed.sun;
    param_246 = _e416.xyz;
    param_247 = vec3<f32>(0f, 0f, 0f);
    let _e418 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_246), (&param_247));
    l_8 = _e418;
    let _e419 = world;
    param_248 = _e419;
    let _e420 = l_8;
    param_249 = _e420;
    let _e422 = unnamed_1.cloudLayer;
    param_250 = _e422;
    let _e424 = unnamed_1.cloudMap;
    param_251 = _e424;
    let _e425 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_248), (&param_249), (&param_250), (&param_251));
    clouds = _e425;
    let _e426 = world;
    let _e427 = smokeBall;
    let _e431 = smokeBall[3u];
    let _e432 = l_8;
    param_252 = ((_e426 + _e427.xyz) + (_e432 * _e431));
    let _e435 = smokeSun_u0028_vf3_u003b((&param_252));
    let _e436 = clouds;
    clouds = (_e436 * _e435);
    let _e440 = unnamed.drawLayers[2u];
    if (_e440 > 0.5f) {
        let _e442 = clouds;
        return _e442;
    }
    phi_2955_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e446 = unnamed_1.cascadeView[3u];
        phi_2955_ = (_e446 < 0.5f);
    }
    let _e449 = phi_2955_;
    if _e449 {
        let _e451 = unnamed.drawLightProjection;
        let _e452 = world;
        let _e453 = surfaceNormal;
        let _e455 = (_e452 + (_e453 * 0.022f));
        shadowCoord = (_e451 * vec4<f32>(_e455.x, _e455.y, _e455.z, 1f)).xyz;
        let _e462 = shadowCoord;
        let _e466 = ((_e462.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e466.x;
        shadowCoord[1u] = _e466.y;
        let _e471 = entersSurface_u0028_();
        if _e471 {
            let _e473 = unnamed.drawLightProjection;
            let _e474 = world;
            let _e475 = shadowOffset;
            let _e476 = (_e474 + _e475);
            param_253 = (((_e473 * vec4<f32>(_e476.x, _e476.y, _e476.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e485 = visibility_u0028_vf3_u003b((&param_253));
            let _e486 = clouds;
            return (_e485 * _e486);
        }
        let _e488 = (*through);
        if (_e488 > 0f) {
            let _e490 = shadowCoord;
            let _e492 = unnamed.drawLightProjection;
            let _e493 = l_8;
            let _e494 = (*through);
            let _e495 = (_e493 * _e494);
            param_254 = (_e490 + ((_e492 * vec4<f32>(_e495.x, _e495.y, _e495.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e504 = visibility_u0028_vf3_u003b((&param_254));
            let _e505 = clouds;
            return (_e504 * _e505);
        }
        let _e507 = shadowCoord;
        param_255 = _e507;
        let _e508 = visibility_u0028_vf3_u003b((&param_255));
        let _e509 = clouds;
        return (_e508 * _e509);
    }
    let _e511 = (*n_19);
    let _e512 = l_8;
    if (dot(_e511, _e512) < 0f) {
        let _e515 = (*n_19);
        local_49 = -(_e515);
    } else {
        let _e517 = (*n_19);
        local_49 = _e517;
    }
    let _e518 = local_49;
    b_5 = _e518;
    let _e519 = entersSurface_u0028_();
    lightEnters_2 = _e519;
    let _e520 = lightEnters_2;
    if _e520 {
        let _e521 = world;
        let _e522 = shadowOffset;
        param_256 = (_e521 + _e522);
        let _e524 = l_8;
        param_257 = _e524;
        let _e525 = (*dpdx_2);
        param_258 = _e525;
        let _e526 = (*dpdy_2);
        param_259 = _e526;
        let _e527 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_256), (&param_257), (&param_258), (&param_259));
        let _e528 = clouds;
        return (_e527 * _e528);
    }
    let _e530 = (*through);
    if (_e530 > 0f) {
        let _e532 = world;
        let _e533 = l_8;
        let _e534 = (*through);
        param_260 = (_e532 + (_e533 * _e534));
        let _e537 = b_5;
        param_261 = _e537;
        let _e538 = (*dpdx_2);
        param_262 = _e538;
        let _e539 = (*dpdy_2);
        param_263 = _e539;
        let _e540 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_260), (&param_261), (&param_262), (&param_263));
        let _e541 = clouds;
        return (_e540 * _e541);
    }
    let _e543 = world;
    param_264 = _e543;
    let _e544 = b_5;
    param_265 = _e544;
    let _e545 = (*dpdx_2);
    param_266 = _e545;
    let _e546 = (*dpdy_2);
    param_267 = _e546;
    let _e547 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_264), (&param_265), (&param_266), (&param_267));
    let _e548 = clouds;
    return (_e547 * _e548);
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
    var dx_1: vec3<f32>;
    var dz: vec3<f32>;
    var first_3: vec2<i32>;
    var track: vec3<f32>;
    var z_4: i32;
    var x_3: i32;
    var texel_7: vec2<i32>;
    var pair: vec4<f32>;
    var level_4: vec2<f32>;
    var local_51: vec2<f32>;

    let _e392 = unnamed_1.snowTracks[0i][3u];
    side_6 = _e392;
    let _e393 = (*p_11);
    let _e398 = unnamed_1.snowTracks[0i][2u];
    at_13 = (_e393.xz / vec2(_e398));
    let _e401 = at_13;
    let _e404 = unnamed_1.snowTracks[0i];
    inside_6 = (_e401 - _e404.xy);
    let _e407 = inside_6;
    let _e408 = side_6;
    let _e409 = inside_6;
    border = min(_e407, (vec2(_e408) - _e409));
    let _e414 = border[0u];
    let _e416 = border[1u];
    if (min(_e414, _e416) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e419 = at_13;
    center_1 = floor(_e419);
    let _e421 = at_13;
    let _e422 = center_1;
    f_10 = (_e421 - _e422);
    let _e425 = f_10[0u];
    let _e429 = f_10[0u];
    let _e433 = f_10[0u];
    let _e436 = f_10[0u];
    let _e438 = f_10[0u];
    let _e442 = f_10[0u];
    let _e445 = f_10[0u];
    wx = vec3<f32>(((0.5f * (1f - _e425)) * (1f - _e429)), ((0.5f + _e433) - (_e436 * _e438)), ((0.5f * _e442) * _e445));
    let _e449 = f_10[1u];
    let _e453 = f_10[1u];
    let _e457 = f_10[1u];
    let _e460 = f_10[1u];
    let _e462 = f_10[1u];
    let _e466 = f_10[1u];
    let _e469 = f_10[1u];
    wz = vec3<f32>(((0.5f * (1f - _e449)) * (1f - _e453)), ((0.5f + _e457) - (_e460 * _e462)), ((0.5f * _e466) * _e469));
    let _e473 = f_10[0u];
    let _e476 = f_10[0u];
    let _e480 = f_10[0u];
    dx_1 = vec3<f32>((_e473 - 1f), (1f - (2f * _e476)), _e480);
    let _e483 = f_10[1u];
    let _e486 = f_10[1u];
    let _e490 = f_10[1u];
    dz = vec3<f32>((_e483 - 1f), (1f - (2f * _e486)), _e490);
    let _e492 = center_1;
    first_3 = (vec2<i32>(_e492) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e496 = z_4;
        if (_e496 < 3i) {
            x_3 = 0i;
            loop {
                let _e498 = x_3;
                if (_e498 < 3i) {
                    let _e500 = first_3;
                    let _e501 = x_3;
                    let _e502 = z_4;
                    let _e505 = side_6;
                    texel_7 = ((_e500 + vec2<i32>(_e501, _e502)) & vec2((i32(_e505) - 1i)));
                    let _e513 = unnamed_1.snowTracks[1i][1u];
                    let _e516 = texel_7[0u];
                    let _e521 = texel_7[1u];
                    let _e523 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e513) + (_e516 >> u32(1i))), _e521), 0i);
                    pair = _e523;
                    let _e525 = texel_7[0u];
                    if ((_e525 & 1i) == 0i) {
                        let _e528 = pair;
                        local_51 = _e528.xy;
                    } else {
                        let _e530 = pair;
                        local_51 = _e530.zw;
                    }
                    let _e532 = local_51;
                    level_4 = _e532;
                    let _e534 = level_4[1u];
                    let _e536 = (*p_11)[1u];
                    if (abs((_e534 - _e536)) > 0.6f) {
                        continue;
                    }
                    let _e541 = level_4[0u];
                    let _e545 = unnamed_1.snowTracks[1i][0u];
                    let _e548 = x_3;
                    let _e550 = dx_1[_e548];
                    let _e551 = z_4;
                    let _e553 = wz[_e551];
                    let _e555 = x_3;
                    let _e557 = wx[_e555];
                    let _e558 = z_4;
                    let _e560 = dz[_e558];
                    let _e562 = x_3;
                    let _e564 = wx[_e562];
                    let _e565 = z_4;
                    let _e567 = wz[_e565];
                    let _e571 = track;
                    track = (_e571 + (vec3<f32>((_e550 * _e553), (_e557 * _e560), (_e564 * _e567)) * max((_e541 - _e545), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e573 = x_3;
                    x_3 = (_e573 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e575 = z_4;
            z_4 = (_e575 + 1i);
        }
    }
    let _e580 = unnamed_1.snowTracks[0i][2u];
    let _e581 = track;
    let _e584 = (_e581.xy / vec2(_e580));
    track[0u] = _e584.x;
    track[1u] = _e584.y;
    let _e589 = track;
    let _e590 = side_6;
    let _e593 = border[0u];
    let _e595 = border[1u];
    return (_e589 * smoothstep(2f, (0.1f * _e590), min(_e593, _e595)));
}

fn hash21_u0028_vf2_u003b(p_12: ptr<function, vec2<f32>>) -> f32 {
    var a_7: vec3<f32>;

    let _e372 = (*p_12);
    a_7 = fract((_e372.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e376 = a_7;
    let _e377 = a_7;
    let _e382 = a_7;
    a_7 = (_e382 + vec3(dot(_e376, (_e377.yzx + vec3(33.33f)))));
    let _e386 = a_7[0u];
    let _e388 = a_7[1u];
    let _e391 = a_7[2u];
    return fract(((_e386 + _e388) * _e391));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_13: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_278: vec2<f32>;
    var center_2: vec2<f32>;
    var param_279: vec2<f32>;
    var age: f32;
    var d_24: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_52: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e386 = layer_5;
        if (_e386 < 2i) {
            let _e388 = (*xz);
            let _e390 = layer_5;
            let _e393 = layer_5;
            p_13 = ((_e388 * 3.1f) + vec2<f32>((f32(_e390) * 17.3f), (f32(_e393) * 7.9f)));
            let _e398 = p_13;
            cell_3 = floor(_e398);
            let _e400 = cell_3;
            let _e401 = layer_5;
            param_278 = (_e400 + vec2((f32(_e401) * 31f)));
            let _e406 = hash21_u0028_vf2_u003b((&param_278));
            seed = _e406;
            let _e407 = cell_3;
            let _e410 = seed;
            let _e411 = cell_3;
            param_279 = (_e411 + vec2(5.7f));
            let _e414 = hash21_u0028_vf2_u003b((&param_279));
            center_2 = ((_e407 + vec2(0.25f)) + (vec2<f32>(_e410, _e414) * 0.5f));
            let _e418 = (*time);
            let _e420 = seed;
            age = fract(((_e418 * 1.1f) + (_e420 * 7.3f)));
            let _e424 = p_13;
            let _e425 = center_2;
            d_24 = (_e424 - _e425);
            let _e427 = d_24;
            r_4 = length(_e427);
            let _e429 = r_4;
            let _e430 = age;
            ring = (_e429 - (_e430 * 0.45f));
            let _e433 = ring;
            let _e436 = ring;
            let _e438 = ring;
            let _e443 = age;
            wave = ((sin((_e433 * 42f)) * exp(((-(_e436) * _e438) * 160f))) * (1f - _e443));
            let _e446 = r_4;
            if (_e446 > 0.0001f) {
                let _e448 = d_24;
                let _e449 = r_4;
                let _e452 = wave;
                local_52 = ((_e448 / vec2(_e449)) * _e452);
            } else {
                local_52 = vec2<f32>(0f, 0f);
            }
            let _e454 = local_52;
            let _e455 = slope_2;
            slope_2 = (_e455 + _e454);
            continue;
        } else {
            break;
        }
        continuing {
            let _e457 = layer_5;
            layer_5 = (_e457 + 1i);
        }
    }
    let _e459 = slope_2;
    return (_e459 * 0.5f);
}

fn noise2_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_11: vec2<f32>;
    var param_280: vec2<f32>;
    var param_281: vec2<f32>;
    var param_282: vec2<f32>;
    var param_283: vec2<f32>;

    let _e377 = (*p_14);
    q_15 = floor(_e377);
    let _e379 = (*p_14);
    f_11 = fract(_e379);
    let _e381 = f_11;
    let _e382 = f_11;
    let _e384 = f_11;
    f_11 = ((_e381 * _e382) * (vec2(3f) - (_e384 * 2f)));
    let _e389 = q_15;
    param_280 = _e389;
    let _e390 = hash21_u0028_vf2_u003b((&param_280));
    let _e391 = q_15;
    param_281 = (_e391 + vec2<f32>(1f, 0f));
    let _e393 = hash21_u0028_vf2_u003b((&param_281));
    let _e395 = f_11[0u];
    let _e397 = q_15;
    param_282 = (_e397 + vec2<f32>(0f, 1f));
    let _e399 = hash21_u0028_vf2_u003b((&param_282));
    let _e400 = q_15;
    param_283 = (_e400 + vec2<f32>(1f, 1f));
    let _e402 = hash21_u0028_vf2_u003b((&param_283));
    let _e404 = f_11[0u];
    let _e407 = f_11[1u];
    return mix(mix(_e390, _e393, _e395), mix(_e399, _e402, _e404), _e407);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_7: ptr<function, f32>, ao_2: ptr<function, f32>, n_20: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_284: vec3<f32>;
    var cover_2: f32;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: i32;
    var wet: f32;
    var up: f32;
    var level_5: f32;
    var snow: f32;
    var param_288: vec3<f32>;
    var param_289: vec3<f32>;
    var param_290: i32;
    var puddles: f32;
    var local_53: f32;
    var rings: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_291: vec2<f32>;
    var param_292: vec2<f32>;
    var param_293: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_54: vec2<f32>;
    var param_294: vec2<f32>;
    var param_295: f32;
    var track_1: vec3<f32>;
    var local_55: vec3<f32>;
    var param_296: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_297: vec2<f32>;
    var phi_3817_: bool;

    let _e409 = world;
    param_284 = _e409;
    let _e410 = shelterCover_u0028_vf3_u003b((&param_284));
    boxes = _e410;
    let _e411 = boxes;
    cover_2 = _e411;
    let _e415 = unnamed_1.weatherData[0i][0u];
    let _e419 = unnamed_1.weatherData[1i][0u];
    let _e424 = unnamed_1.weatherData[0i][1u];
    let _e429 = unnamed_1.weatherData[20i][3u];
    if ((((_e415 + _e419) + _e424) + _e429) > 0f) {
        let _e432 = boxes;
        let _e433 = world;
        param_285 = _e433;
        let _e434 = (*geometric);
        param_286 = _e434;
        param_287 = 0i;
        let _e435 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_285), (&param_286), (&param_287));
        cover_2 = max(_e432, _e435);
    }
    let _e440 = unnamed_1.weatherData[0i][0u];
    let _e444 = unnamed_1.weatherData[1i][0u];
    let _e445 = cover_2;
    wet = (mix(_e440, _e444, _e445) * 1f);
    let _e449 = (*geometric)[1u];
    up = clamp(_e449, 0f, 1f);
    let _e451 = up;
    level_5 = smoothstep(0.1f, 0.7f, _e451);
    let _e453 = keptSnow;
    let _e454 = level_5;
    level_5 = (_e454 * _e453);
    snow = 0f;
    let _e456 = level_5;
    let _e457 = (_e456 > 0f);
    phi_3817_ = _e457;
    if _e457 {
        let _e461 = unnamed_1.weatherData[0i][2u];
        let _e465 = unnamed_1.weatherData[1i][1u];
        phi_3817_ = ((_e461 + _e465) > 0f);
    }
    let _e469 = phi_3817_;
    if _e469 {
        let _e473 = unnamed_1.weatherData[0i][2u];
        let _e477 = unnamed_1.weatherData[1i][1u];
        let _e478 = boxes;
        let _e479 = world;
        param_288 = _e479;
        let _e480 = (*geometric);
        param_289 = _e480;
        param_290 = 1i;
        let _e481 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_288), (&param_289), (&param_290));
        snow = mix(_e473, _e477, max(_e478, _e481));
    }
    if false {
        let _e487 = unnamed_1.weatherData[0i][1u];
        let _e488 = cover_2;
        local_53 = (_e487 * (1f - _e488));
    } else {
        local_53 = 0f;
    }
    let _e491 = local_53;
    puddles = _e491;
    let _e495 = unnamed_1.weatherData[20i][3u];
    let _e496 = cover_2;
    rings = (_e495 * (1f - _e496));
    let _e499 = wet;
    let _e500 = snow;
    let _e502 = puddles;
    if (max(max(_e499, _e500), _e502) <= 0f) {
        return;
    }
    let _e505 = world;
    let _e510 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e505.xz / vec2(max(_e510, 0.001f)));
    let _e514 = xz_1;
    param_291 = _e514;
    let _e515 = noise2_u0028_vf2_u003b((&param_291));
    let _e517 = xz_1;
    param_292 = ((_e517 * 2.7f) + vec2(3.1f));
    let _e521 = noise2_u0028_vf2_u003b((&param_292));
    let _e524 = xz_1;
    param_293 = ((_e524 * 7.3f) + vec2(1.7f));
    let _e528 = noise2_u0028_vf2_u003b((&param_293));
    pattern = (((0.62f * _e515) + (0.26f * _e521)) + (0.12f * _e528));
    let _e531 = wet;
    if (_e531 > 0f) {
        let _e533 = wet;
        let _e534 = up;
        let _e538 = pattern;
        w_2 = ((_e533 * (0.45f + (0.55f * _e534))) * (0.85f + (0.3f * _e538)));
        let _e542 = w_2;
        w_2 = clamp(_e542, 0f, 1f);
        let _e544 = w_2;
        let _e546 = (*metallic_4);
        let _e550 = (*base_7);
        (*base_7) = (_e550 * (1f - ((0.5f * _e544) * (1f - _e546))));
        let _e552 = (*roughness_7);
        let _e553 = (*roughness_7);
        let _e555 = w_2;
        (*roughness_7) = mix(_e552, min(_e553, 0.12f), _e555);
    }
    let _e557 = puddles;
    let _e559 = up;
    if ((_e557 > 0f) && (_e559 > 0.9f)) {
        let _e562 = puddles;
        let _e565 = puddles;
        let _e568 = pattern;
        let _e571 = up;
        water = ((smoothstep(((1f - _e562) - 0.04f), ((1f - _e565) + 0.04f), (1f - _e568)) * smoothstep(0.9f, 0.97f, _e571)) * 0f);
        let _e575 = water;
        let _e577 = (*metallic_4);
        let _e581 = (*base_7);
        (*base_7) = (_e581 * (1f - ((0.35f * _e575) * (1f - _e577))));
        let _e583 = (*metallic_4);
        let _e584 = water;
        (*metallic_4) = mix(_e583, 0f, _e584);
        let _e586 = (*roughness_7);
        let _e587 = water;
        (*roughness_7) = mix(_e586, 0.02f, _e587);
        let _e589 = (*ao_2);
        let _e590 = water;
        (*ao_2) = mix(_e589, 1f, _e590);
        let _e592 = rings;
        if (_e592 > 0f) {
            let _e594 = rings;
            let _e595 = world;
            param_294 = _e595.xz;
            let _e599 = unnamed.camera[3u];
            param_295 = _e599;
            let _e600 = ripples_u0028_vf2_u003b_f1_u003b((&param_294), (&param_295));
            local_54 = (_e600 * _e594);
        } else {
            local_54 = vec2<f32>(0f, 0f);
        }
        let _e602 = local_54;
        slope_3 = _e602;
        let _e603 = (*n_20);
        let _e605 = slope_3[0u];
        let _e608 = slope_3[1u];
        let _e612 = water;
        (*n_20) = normalize(mix(_e603, normalize(vec3<f32>(-(_e605), 1f, -(_e608))), vec3(_e612)));
    }
    let _e616 = snow;
    if (_e616 > 0f) {
        let _e621 = unnamed_1.snowTracks[1i][3u];
        if (_e621 > 0.5f) {
            let _e623 = world;
            param_296 = _e623;
            let _e624 = snowTrack_u0028_vf3_u003b((&param_296));
            local_55 = _e624;
        } else {
            local_55 = vec3<f32>(0f, 0f, 0f);
        }
        let _e625 = local_55;
        track_1 = _e625;
        let _e626 = snow;
        let _e630 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e626 * _e630);
        let _e633 = track_1[2u];
        let _e636 = snow;
        snow = (_e636 * (1f - smoothstep(0.75f, 1f, _e633)));
        let _e638 = level_5;
        let _e639 = snow;
        let _e642 = snow;
        let _e645 = pattern;
        let _e648 = world;
        param_297 = (_e648.xz * 9.1f);
        let _e651 = noise2_u0028_vf2_u003b((&param_297));
        let _e656 = keptSnow;
        lying = ((_e638 * smoothstep(((1f - _e639) - 0.1f), ((1f - _e642) + 0.1f), ((1f - (0.5f * _e645)) - (0.5f * _e651)))) * _e656);
        let _e658 = lying;
        snowCover = _e658;
        let _e659 = (*base_7);
        let _e661 = track_1[2u];
        let _e665 = lying;
        (*base_7) = mix(_e659, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e661))), vec3(_e665));
        let _e668 = (*metallic_4);
        let _e669 = lying;
        (*metallic_4) = mix(_e668, 0f, _e669);
        let _e671 = (*roughness_7);
        let _e672 = lying;
        (*roughness_7) = mix(_e671, 0.7f, _e672);
        let _e674 = (*ao_2);
        let _e675 = lying;
        let _e678 = track_1[2u];
        let _e680 = level_5;
        (*ao_2) = (mix(_e674, 1f, _e675) * (1f - ((0.45f * _e678) * _e680)));
        let _e684 = (*n_20);
        let _e685 = (*geometric);
        let _e686 = lying;
        let _e689 = level_5;
        let _e690 = thickness_1;
        let _e693 = track_1[0u];
        let _e695 = track_1[1u];
        (*n_20) = normalize((mix(_e684, _e685, vec3(_e686)) + (vec3<f32>(_e693, 0f, _e695) * (_e689 * _e690))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;

    let _e377 = coord;
    let _e378 = dpdx(_e377);
    uvX = _e378;
    let _e379 = coord;
    let _e380 = dpdy(_e379);
    uvY = _e380;
    let _e382 = uvX[0u];
    let _e384 = uvY[1u];
    let _e387 = uvX[1u];
    let _e389 = uvY[0u];
    det_1 = ((_e382 * _e384) - (_e387 * _e389));
    let _e392 = (*dpdy_3);
    let _e394 = uvX[0u];
    let _e396 = (*dpdx_3);
    let _e398 = uvY[0u];
    let _e401 = det_1;
    param_298 = (((_e392 * _e394) - (_e396 * _e398)) * select(1f, -1f, (_e401 < 0f)));
    param_299 = vec3<f32>(0f, 1f, 0f);
    let _e405 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
    return _e405;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_21: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_2: vec3<f32>;
    var dy_1: vec3<f32>;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_56: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;

    let _e385 = world;
    let _e386 = dpdx(_e385);
    dx_2 = _e386;
    let _e387 = world;
    let _e388 = dpdy(_e387);
    dy_1 = _e388;
    let _e389 = coord;
    let _e390 = dpdx(_e389);
    uvX_1 = _e390;
    let _e391 = coord;
    let _e392 = dpdy(_e391);
    uvY_1 = _e392;
    let _e394 = uvX_1[0u];
    let _e396 = uvY_1[1u];
    let _e399 = uvX_1[1u];
    let _e401 = uvY_1[0u];
    det_2 = ((_e394 * _e396) - (_e399 * _e401));
    let _e404 = det_2;
    let _e405 = det_2;
    let _e407 = uvX_1;
    let _e408 = uvX_1;
    let _e411 = uvY_1;
    let _e412 = uvY_1;
    if ((_e404 * _e405) <= ((0.0000000001f * dot(_e407, _e408)) * dot(_e411, _e412))) {
        let _e416 = (*n_21);
        return _e416;
    }
    let _e417 = dx_2;
    let _e419 = uvY_1[1u];
    let _e421 = dy_1;
    let _e423 = uvX_1[1u];
    let _e426 = det_2;
    du = (((_e417 * _e419) - (_e421 * _e423)) * sign(_e426));
    let _e429 = dy_1;
    let _e431 = uvX_1[0u];
    let _e433 = dx_2;
    let _e435 = uvY_1[0u];
    let _e438 = det_2;
    dv = (((_e429 * _e431) - (_e433 * _e435)) * sign(_e438));
    let _e441 = du;
    let _e442 = (*n_21);
    let _e443 = (*n_21);
    let _e444 = du;
    tangent = (_e441 - (_e442 * dot(_e443, _e444)));
    let _e448 = tangent;
    let _e449 = tangent;
    let _e451 = du;
    let _e452 = du;
    if (dot(_e448, _e449) <= (0.0000000001f * dot(_e451, _e452))) {
        let _e456 = (*n_21);
        return _e456;
    }
    let _e457 = tangent;
    tangent = normalize(_e457);
    let _e459 = (*n_21);
    let _e460 = tangent;
    bitangent = cross(_e459, _e460);
    let _e462 = bitangent;
    let _e463 = dv;
    handedness = dot(_e462, _e463);
    let _e465 = handedness;
    let _e466 = handedness;
    let _e468 = dv;
    let _e469 = dv;
    if ((_e465 * _e466) <= (0.0000000001f * dot(_e468, _e469))) {
        let _e473 = (*n_21);
        return _e473;
    }
    let _e474 = (*sampleRGB);
    local_56 = ((_e474 * 2f) - vec3(1f));
    let _e480 = unnamed.emissionNormal[3u];
    let _e481 = local_56;
    let _e483 = (_e481.xy * _e480);
    local_56[0u] = _e483.x;
    local_56[1u] = _e483.y;
    let _e488 = tangent;
    let _e490 = local_56[0u];
    let _e492 = bitangent;
    let _e493 = handedness;
    let _e497 = local_56[1u];
    let _e500 = (*n_21);
    let _e502 = local_56[2u];
    param_300 = (((_e488 * _e490) + ((_e492 * sign(_e493)) * _e497)) + (_e500 * _e502));
    let _e505 = (*n_21);
    param_301 = _e505;
    let _e506 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
    return _e506;
}

fn cardDepth_u0028_() -> f32 {
    var local_57: f32;

    let _e372 = cardEye_1[3u];
    if (_e372 > 8f) {
        let _e375 = gl_FragCoord_1[2u];
        local_57 = _e375;
    } else {
        let _e377 = cardEye_1[3u];
        let _e379 = cardPlace_1[3u];
        let _e381 = gl_FragCoord_1[3u];
        local_57 = (_e377 + (_e379 * _e381));
    }
    let _e384 = local_57;
    return _e384;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_22: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var pixelX: vec3<f32>;
    var pixelY: vec3<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_9: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_58: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_8: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var coatShare_1: f32;
    var coatLobe: f32;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: f32;
    var param_316: f32;
    var param_317: f32;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var alpha: f32;
    var a2_4: f32;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var isCoated: bool;
    var coatA2_: f32;
    var toSun: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var slant_2: f32;
    var lean: f32;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_14: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var l_9: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var local_59: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var local_60: f32;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec2<f32>;
    var param_338: f32;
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
    var param_363: f32;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: f32;
    var param_368: f32;
    var param_369: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_61: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_372: i32;
    var entry: vec2<f32>;
    var local_62: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_373: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_374: i32;
    var intensity_1: vec4<f32>;
    var param_375: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_3: bool;
    var isArea: bool;
    var isPatterned: bool;
    var moreAt: i32;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var param_376: i32;
    var param_377: i32;
    var param_378: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_379: i32;
    var settings_1: vec4<f32>;
    var param_380: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var param_381: i32;
    var param_382: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var seen_1: f32;
    var param_386: f32;
    var param_387: bool;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: f32;
    var param_391: f32;
    var local_63: f32;
    var param_392: i32;
    var param_393: i32;
    var param_394: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var coatReflected: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var solidAngle_1: f32;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: f32;
    var param_401: f32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: vec3<f32>;
    var param_407: vec3<f32>;
    var param_408: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_409: f32;
    var param_410: f32;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: f32;
    var param_414: f32;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: vec3<f32>;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_422: vec3<f32>;
    var param_423: f32;
    var param_424: f32;
    var param_425: vec3<f32>;
    var param_426: vec3<f32>;
    var param_427: vec3<f32>;
    var param_428: f32;
    var param_429: vec3<f32>;
    var param_430: f32;
    var param_431: f32;
    var param_432: vec3<f32>;
    var param_433: vec3<f32>;
    var param_434: vec3<f32>;
    var param_435: vec3<f32>;
    var param_436: vec3<f32>;
    var param_437: f32;
    var param_438: vec3<f32>;
    var param_439: vec3<f32>;
    var param_440: f32;
    var param_441: f32;
    var param_442: f32;
    var param_443: vec3<f32>;
    var param_444: vec3<f32>;
    var param_445: vec3<f32>;
    var param_446: f32;
    var param_447: f32;
    var param_448: vec3<f32>;
    var param_449: vec3<f32>;
    var param_450: vec3<f32>;
    var param_451: f32;
    var param_452: vec3<f32>;
    var param_453: vec3<f32>;
    var param_454: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_64: f32;
    var reflection_2: vec3<f32>;
    var param_455: vec3<f32>;
    var param_456: f32;
    var param_457: f32;
    var param_458: f32;
    var param_459: vec3<f32>;
    var param_460: vec3<f32>;
    var param_461: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_462: vec3<f32>;
    var param_463: f32;
    var param_464: f32;
    var param_465: f32;
    var param_466: vec3<f32>;
    var param_467: vec3<f32>;
    var param_468: vec3<f32>;
    var coatFresnel: f32;
    var spread_2: vec3<f32>;
    var coatMirror: vec3<f32>;
    var param_469: vec3<f32>;
    var param_470: f32;
    var param_471: f32;
    var param_472: f32;
    var param_473: vec3<f32>;
    var param_474: vec3<f32>;
    var param_475: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_476: vec3<f32>;
    var param_477: f32;
    var param_478: f32;
    var param_479: vec3<f32>;
    var view_1: i32;
    var param_480: i32;
    var param_481: vec3<f32>;
    var param_482: vec3<f32>;
    var param_483: f32;
    var param_484: vec3<f32>;
    var param_485: vec3<f32>;
    var param_486: vec3<f32>;
    var param_487: f32;
    var radiance: vec3<f32>;
    var param_488: vec3<f32>;
    var param_489: vec3<f32>;
    var phi_9705_: bool;
    var phi_9769_: bool;
    var phi_9952_: bool;
    var phi_9960_: bool;
    var phi_9977_: bool;
    var phi_9978_: bool;
    var phi_9984_: bool;
    var phi_9999_: bool;
    var phi_10404_: bool;
    var phi_10406_: bool;
    var phi_10565_: bool;

    let _e663 = unnamed.baseFactor;
    let _e664 = albedo;
    base_8 = (_e663 * _e664);
    let _e667 = unnamed.emissionNormal;
    emission = _e667.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e669 = surfaceNormal;
    param_302 = _e669;
    param_303 = vec3<f32>(0f, 1f, 0f);
    let _e670 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
    n_22 = _e670;
    let _e671 = cardWorld_1;
    let _e672 = dpdx(_e671);
    dpdx_4 = _e672;
    let _e673 = cardWorld_1;
    let _e674 = dpdy(_e673);
    dpdy_4 = _e674;
    let _e675 = cardDepth_u0028_();
    let _e676 = dpdx(_e675);
    let _e677 = cardDepth_u0028_();
    let _e678 = dpdy(_e677);
    depthSlope_1 = vec2<f32>(_e676, _e678);
    let _e680 = dpdx_4;
    pixelX = _e680;
    let _e681 = dpdy_4;
    pixelY = _e681;
    let _e683 = metalRoughOcclusion[3u];
    if (_e683 > 0.5f) {
        let _e685 = mapRegion;
        tile_3 = (_e685.zw * 0.5f);
        let _e688 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e688)));
        let _e693 = mapRegion;
        let _e695 = coord;
        let _e696 = tile_3;
        let _e698 = edge_5;
        let _e699 = edge_5;
        let _e700 = tile_3;
        let _e701 = edge_5;
        uv_9 = (_e693.xy + clamp((_e695 * _e696), _e698, max(_e699, (_e700 - _e701))));
        let _e706 = uv_9;
        let _e707 = textureSample(atlasTexture, atlasSampler, _e706);
        colorMap = _e707;
        let _e708 = colorMap;
        param_304 = _e708.xyz;
        let _e710 = srgbToLinear_u0028_vf3_u003b((&param_304));
        let _e712 = colorMap[3u];
        let _e717 = base_8;
        base_8 = (_e717 * vec4<f32>(_e710.x, _e710.y, _e710.z, _e712));
        let _e719 = uv_9;
        let _e721 = tile_3[0u];
        let _e724 = textureSample(atlasTexture, atlasSampler, (_e719 + vec2<f32>(_e721, 0f)));
        let _e725 = n_22;
        param_305 = _e725;
        param_306 = _e724.xyz;
        let _e727 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_305), (&param_306));
        n_22 = _e727;
        let _e728 = uv_9;
        let _e730 = tile_3[1u];
        let _e733 = textureSample(atlasTexture, atlasSampler, (_e728 + vec2<f32>(0f, _e730)));
        orm = _e733.xyz;
        let _e735 = uv_9;
        let _e736 = tile_3;
        let _e738 = textureSample(atlasTexture, atlasSampler, (_e735 + _e736));
        param_307 = _e738.xyz;
        let _e740 = srgbToLinear_u0028_vf3_u003b((&param_307));
        let _e741 = emission;
        emission = (_e741 * _e740);
    }
    let _e743 = bakedMaterial;
    orm = _e743.xyz;
    strand = vec3<f32>(0f, 0f, 0f);
    let _e747 = unnamed.drawFiber[3u];
    isStrand = (_e747 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e749 = isStrand;
    if _e749 {
        let _e752 = unnamed.drawFiber[3u];
        if (_e752 > 1.5f) {
            let _e754 = surfaceNormal;
            param_308 = _e754;
            param_309 = vec3<f32>(0f, 1f, 0f);
            let _e755 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_308), (&param_309));
            local_58 = _e755;
        } else {
            let _e756 = dpdx_4;
            param_310 = _e756;
            let _e757 = dpdy_4;
            param_311 = _e757;
            let _e758 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_310), (&param_311));
            local_58 = _e758;
        }
        let _e759 = local_58;
        strand = _e759;
    }
    let _e761 = unnamed.drawScatter;
    scatter_2 = _e761.xyz;
    let _e764 = metalRoughOcclusion[0u];
    let _e766 = orm[2u];
    metallic_5 = clamp((_e764 * _e766), 0f, 1f);
    let _e770 = metalRoughOcclusion[1u];
    let _e772 = orm[1u];
    roughness_8 = clamp((_e770 * _e772), 0.045f, 1f);
    let _e776 = orm[0u];
    let _e778 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e776, _e778);
    let _e781 = unnamed.drawThin;
    thin = _e781.xyz;
    let _e785 = unnamed.drawFiber[0u];
    coatShare_1 = _e785;
    let _e788 = unnamed.drawFiber[1u];
    coatLobe = clamp(_e788, 0.045f, 1f);
    let _e791 = bakedMaterial[3u];
    let _e792 = thin;
    thin = (_e792 * _e791);
    let _e797 = unnamed_1.weatherData[1i][3u];
    let _e798 = (_e797 > 0f);
    phi_9705_ = _e798;
    if !(_e798) {
        let _e802 = unnamed_1.weatherData[0i];
        let _e805 = unnamed_1.weatherData[0i];
        let _e810 = unnamed_1.weatherData[1i][0u];
        let _e815 = unnamed_1.weatherData[1i][1u];
        phi_9705_ = (((dot(_e802, _e805) + _e810) + _e815) > 0f);
    }
    let _e819 = phi_9705_;
    weather = _e819;
    if NO_WEATHER {
        weather = false;
    }
    let _e820 = weather;
    if _e820 {
        let _e821 = base_8;
        b_6 = _e821.xyz;
        let _e823 = surfaceNormal;
        param_312 = _e823;
        param_313 = vec3<f32>(0f, 1f, 0f);
        let _e824 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_312), (&param_313));
        let _e825 = b_6;
        param_314 = _e825;
        let _e826 = metallic_5;
        param_315 = _e826;
        let _e827 = roughness_8;
        param_316 = _e827;
        let _e828 = ao_3;
        param_317 = _e828;
        let _e829 = n_22;
        param_318 = _e829;
        param_319 = _e824;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_314), (&param_315), (&param_316), (&param_317), (&param_318), (&param_319));
        let _e830 = param_314;
        b_6 = _e830;
        let _e831 = param_315;
        metallic_5 = _e831;
        let _e832 = param_316;
        roughness_8 = _e832;
        let _e833 = param_317;
        ao_3 = _e833;
        let _e834 = param_318;
        n_22 = _e834;
        let _e835 = b_6;
        base_8[0u] = _e835.x;
        base_8[1u] = _e835.y;
        base_8[2u] = _e835.z;
    }
    let _e842 = roughness_8;
    let _e843 = roughness_8;
    alpha = (_e842 * _e843);
    let _e845 = alpha;
    let _e846 = alpha;
    a2_4 = (_e845 * _e846);
    let _e848 = base_8;
    shadedBase = _e848.xyz;
    let _e850 = metallic_5;
    let _e852 = snowCover;
    let _e855 = scatter_2;
    scatter_2 = (_e855 * ((1f - _e850) * (1f - _e852)));
    let _e859 = unnamed.drawScatter[3u];
    let _e860 = (_e859 > 0f);
    phi_9769_ = _e860;
    if _e860 {
        let _e861 = scatter_2;
        phi_9769_ = any((_e861 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e865 = phi_9769_;
    isSoft = _e865;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e866 = surfaceNormal;
    param_320 = _e866;
    let _e867 = n_22;
    param_321 = _e867;
    let _e868 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
    smoothNormal_1 = _e868;
    let _e871 = unnamed.drawFiber[3u];
    let _e873 = coatShare_1;
    let _e876 = snowCover;
    isCoated = (((_e871 < -0.5f) && (_e873 > 0f)) && (_e876 < 1f));
    if NO_CLEAR_COAT {
        isCoated = false;
    }
    coatA2_ = 1f;
    let _e879 = isCoated;
    if _e879 {
        let _e880 = snowCover;
        let _e882 = coatShare_1;
        coatShare_1 = (_e882 * (1f - _e880));
        let _e884 = coatLobe;
        let _e885 = coatLobe;
        let _e887 = coatLobe;
        let _e889 = coatLobe;
        coatA2_ = (((_e884 * _e885) * _e887) * _e889);
    }
    let _e891 = snowCover;
    if (_e891 > 0.5f) {
        isStrand = false;
    }
    let _e893 = isSoft;
    if _e893 {
        let _e896 = unnamed.drawScatter[3u];
        lightDepth = _e896;
        let _e897 = smoothNormal_1;
        let _e900 = unnamed.drawScatter[3u];
        shadowOffset = (_e897 * _e900);
        let _e903 = unnamed.sun;
        param_322 = _e903.xyz;
        param_323 = vec3<f32>(0f, 0f, 0f);
        let _e905 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_322), (&param_323));
        toSun = _e905;
        let _e906 = smoothNormal_1;
        let _e907 = toSun;
        slant_2 = dot(_e906, _e907);
        let _e909 = slant_2;
        let _e910 = slant_2;
        let _e911 = slant_2;
        lean = (_e909 / ((_e910 * _e911) + 0.03f));
        let _e915 = toSun;
        let _e916 = dpdx_4;
        let _e917 = toSun;
        let _e920 = dpdx_4;
        dpdx_4 = (_e920 - (_e915 * dot(_e916, _e917)));
        let _e922 = toSun;
        let _e923 = dpdy_4;
        let _e924 = toSun;
        let _e927 = dpdy_4;
        dpdy_4 = (_e927 - (_e922 * dot(_e923, _e924)));
        let _e929 = toSun;
        let _e930 = dpdx_4;
        let _e931 = smoothNormal_1;
        let _e934 = lean;
        let _e936 = dpdx_4;
        dpdx_4 = (_e936 - ((_e929 * dot(_e930, _e931)) * _e934));
        let _e938 = toSun;
        let _e939 = dpdy_4;
        let _e940 = smoothNormal_1;
        let _e943 = lean;
        let _e945 = dpdy_4;
        dpdy_4 = (_e945 - ((_e938 * dot(_e939, _e940)) * _e943));
    }
    let _e947 = isStrand;
    if _e947 {
        isSoft = false;
        let _e950 = unnamed.drawFiber[2u];
        lightDepth = _e950;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_4 = vec3<f32>(0f, 0f, 0f);
        dpdx_4 = vec3<f32>(0f, 0f, 0f);
    }
    let _e951 = metallic_5;
    let _e953 = snowCover;
    let _e956 = thin;
    thin = (_e956 * ((1f - _e951) * (1f - _e953)));
    let _e958 = thin;
    translucent = any((_e958 > vec3<f32>(0f, 0f, 0f)));
    let _e961 = shadedBase;
    let _e962 = thin;
    let _e967 = shadedBase;
    shadedBase = (_e967 / max(vec3<f32>(1f, 1f, 1f), (_e961 * (vec3(1f) + _e962))));
    let _e969 = shadedBase;
    let _e970 = thin;
    farBase = (_e969 * _e970);
    let _e973 = unnamed.camera;
    let _e975 = world;
    param_324 = (_e973.xyz - _e975);
    let _e977 = n_22;
    param_325 = _e977;
    let _e978 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_324), (&param_325));
    v_14 = _e978;
    let _e980 = unnamed.sun;
    param_326 = _e980.xyz;
    param_327 = vec3<f32>(0f, 0f, 0f);
    let _e982 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_326), (&param_327));
    l_9 = _e982;
    let _e983 = isStrand;
    if _e983 {
        let _e986 = unnamed.drawFiber[3u];
        if (_e986 > 1.5f) {
            let _e988 = strand;
            let _e989 = v_14;
            param_328 = (_e988 + (_e989 * 0.5f));
            let _e992 = strand;
            param_329 = _e992;
            let _e993 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_328), (&param_329));
            local_59 = _e993;
        } else {
            let _e994 = v_14;
            let _e995 = strand;
            let _e996 = v_14;
            let _e997 = strand;
            param_330 = (_e994 - (_e995 * dot(_e996, _e997)));
            let _e1001 = n_22;
            param_331 = _e1001;
            let _e1002 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_330), (&param_331));
            local_59 = _e1002;
        }
        let _e1003 = local_59;
        n_22 = _e1003;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9952_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e1007 = unnamed_1.cascadeView[3u];
        phi_9952_ = (_e1007 < 0.5f);
    }
    let _e1010 = phi_9952_;
    phi_9960_ = _e1010;
    if !(_e1010) {
        let _e1012 = n_22;
        let _e1013 = l_9;
        phi_9960_ = (dot(_e1012, _e1013) > 0f);
    }
    let _e1017 = phi_9960_;
    let _e1018 = translucent;
    let _e1020 = isSoft;
    let _e1022 = isStrand;
    let _e1023 = (((_e1017 || _e1018) || _e1020) || _e1022);
    phi_9978_ = _e1023;
    if !(_e1023) {
        let _e1025 = isCoated;
        phi_9977_ = _e1025;
        if _e1025 {
            let _e1026 = smoothNormal_1;
            let _e1027 = l_9;
            phi_9977_ = (dot(_e1026, _e1027) > 0f);
        }
        let _e1031 = phi_9977_;
        phi_9978_ = _e1031;
    }
    let _e1033 = phi_9978_;
    phi_9984_ = _e1033;
    if !(_e1033) {
        let _e1035 = debugView_u0028_();
        phi_9984_ = (_e1035 == 9i);
    }
    let _e1038 = phi_9984_;
    if _e1038 {
        let _e1039 = surfaceNormal;
        param_332 = _e1039;
        let _e1040 = n_22;
        param_333 = _e1040;
        let _e1041 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_332), (&param_333));
        let _e1042 = translucent;
        phi_9999_ = _e1042;
        if _e1042 {
            let _e1043 = n_22;
            let _e1044 = l_9;
            phi_9999_ = (dot(_e1043, _e1044) < 0f);
        }
        let _e1048 = phi_9999_;
        if _e1048 {
            let _e1051 = unnamed.drawThin[3u];
            local_60 = _e1051;
        } else {
            local_60 = 0f;
        }
        param_334 = _e1041;
        let _e1052 = dpdx_4;
        param_335 = _e1052;
        let _e1053 = dpdy_4;
        param_336 = _e1053;
        let _e1054 = depthSlope_1;
        param_337 = _e1054;
        let _e1055 = local_60;
        param_338 = _e1055;
        let _e1056 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338));
        shadow_3 = _e1056;
        let _e1057 = shadow_3;
        if (_e1057 > 0f) {
            let _e1059 = isStrand;
            if _e1059 {
                let _e1060 = shadedBase;
                param_339 = _e1060;
                let _e1061 = roughness_8;
                param_340 = _e1061;
                param_341 = 1f;
                let _e1062 = strand;
                param_342 = _e1062;
                let _e1063 = v_14;
                param_343 = _e1063;
                let _e1064 = l_9;
                param_344 = _e1064;
                let _e1065 = shadow_3;
                param_345 = _e1065;
                let _e1066 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345));
                direct_1 = _e1066;
            } else {
                let _e1067 = isSoft;
                if _e1067 {
                    let _e1068 = shadedBase;
                    param_346 = _e1068;
                    let _e1069 = a2_4;
                    param_347 = _e1069;
                    param_348 = 1f;
                    let _e1070 = scatter_2;
                    param_349 = _e1070;
                    let _e1071 = n_22;
                    param_350 = _e1071;
                    let _e1072 = smoothNormal_1;
                    param_351 = _e1072;
                    let _e1073 = v_14;
                    param_352 = _e1073;
                    let _e1074 = l_9;
                    param_353 = _e1074;
                    let _e1075 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352), (&param_353));
                    let _e1076 = shadow_3;
                    param_354 = _e1076;
                    let _e1077 = scatter_2;
                    param_355 = _e1077;
                    let _e1078 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_354), (&param_355));
                    let _e1079 = shadow_3;
                    direct_1 = (_e1075 * (_e1078 / vec3(_e1079)));
                } else {
                    let _e1083 = shadedBase;
                    param_356 = _e1083;
                    let _e1084 = metallic_5;
                    param_357 = _e1084;
                    let _e1085 = a2_4;
                    param_358 = _e1085;
                    param_359 = 1f;
                    let _e1086 = n_22;
                    param_360 = _e1086;
                    let _e1087 = v_14;
                    param_361 = _e1087;
                    let _e1088 = l_9;
                    param_362 = _e1088;
                    let _e1089 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362));
                    direct_1 = _e1089;
                }
            }
            let _e1090 = translucent;
            if _e1090 {
                let _e1091 = farBase;
                let _e1092 = n_22;
                let _e1093 = l_9;
                let _e1099 = direct_1;
                direct_1 = (_e1099 + (_e1091 * (0.96f * max(-(dot(_e1092, _e1093)), 0f))));
            }
            let _e1101 = isCoated;
            if _e1101 {
                let _e1102 = direct_1;
                let _e1103 = coatShare_1;
                param_363 = _e1103;
                let _e1104 = smoothNormal_1;
                param_364 = _e1104;
                let _e1105 = v_14;
                param_365 = _e1105;
                let _e1106 = l_9;
                param_366 = _e1106;
                let _e1107 = throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_363), (&param_364), (&param_365), (&param_366));
                let _e1109 = coatShare_1;
                let _e1110 = coatA2_;
                param_367 = _e1110;
                param_368 = 1f;
                let _e1111 = smoothNormal_1;
                param_369 = _e1111;
                let _e1112 = v_14;
                param_370 = _e1112;
                let _e1113 = l_9;
                param_371 = _e1113;
                let _e1114 = coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_367), (&param_368), (&param_369), (&param_370), (&param_371));
                direct_1 = ((_e1102 * _e1107) + (_e1114 * _e1109));
            }
            let _e1119 = unnamed_1.skyLight[0i];
            let _e1121 = shadow_3;
            let _e1123 = direct_1;
            direct_1 = (_e1123 * (_e1119.xyz * _e1121));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1128 = unnamed_1.localLights[0i][0u];
    clustered = (_e1128 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1130 = clustered;
    if _e1130 {
        let _e1133 = unnamed_1.localLights[1i];
        grid_3 = _e1133;
        let _e1136 = unnamed_1.localLights[2i];
        slices = _e1136;
        let _e1137 = screenPosition;
        let _e1140 = screenPosition[2u];
        ndc_5 = (_e1137.xy / vec2(_e1140));
        let _e1143 = ndc_5;
        let _e1147 = grid_3;
        let _e1151 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1143 * 0.5f) + vec2(0.5f)) * _e1147.xy)), vec2<f32>(0f, 0f), (_e1151.xy - vec2(1f))));
        let _e1157 = world;
        let _e1159 = unnamed.camera;
        range_3 = length((_e1157 - _e1159.xyz));
        let _e1163 = range_3;
        let _e1165 = slices[0u];
        if (_e1163 <= _e1165) {
            local_61 = 0i;
        } else {
            let _e1167 = range_3;
            let _e1169 = slices[0u];
            let _e1173 = slices[1u];
            local_61 = i32(floor((log((_e1167 / _e1169)) * _e1173)));
        }
        let _e1177 = local_61;
        slice = _e1177;
        let _e1178 = slice;
        let _e1180 = grid_3[2u];
        if (_e1178 < i32(_e1180)) {
            let _e1183 = slice;
            let _e1185 = grid_3[1u];
            let _e1189 = tile_4[1u];
            let _e1192 = grid_3[0u];
            let _e1196 = tile_4[0u];
            cluster = ((((_e1183 * i32(_e1185)) + _e1189) * i32(_e1192)) + _e1196);
            let _e1199 = grid_3[3u];
            let _e1201 = cluster;
            param_372 = (i32(_e1199) + (_e1201 / 2i));
            let _e1204 = lightTexel_u0028_i1_u003b((&param_372));
            ranges = _e1204;
            let _e1205 = cluster;
            if ((_e1205 & 1i) == 0i) {
                let _e1208 = ranges;
                local_62 = _e1208.xy;
            } else {
                let _e1210 = ranges;
                local_62 = _e1210.zw;
            }
            let _e1212 = local_62;
            entry = _e1212;
            let _e1214 = entry[0u];
            first_4 = i32(_e1214);
            let _e1217 = entry[1u];
            count_6 = i32(_e1217);
        }
    }
    k_5 = 0i;
    loop {
        let _e1219 = k_5;
        let _e1220 = count_6;
        if (_e1219 < _e1220) {
            let _e1222 = first_4;
            let _e1223 = k_5;
            item = (_e1222 + _e1223);
            let _e1228 = unnamed_1.localLights[2i][2u];
            let _e1230 = item;
            param_373 = (i32(_e1228) + (_e1230 / 4i));
            let _e1233 = lightTexel_u0028_i1_u003b((&param_373));
            let _e1234 = item;
            let _e1235 = (_e1234 & 3i);
            i_10 = i32(select(select(select(_e1233[0i], _e1233[1i], (1i == _e1235)), _e1233[2i], (2i == _e1235)), _e1233[3i], (3i == _e1235)));
            let _e1251 = i_10;
            offset_13 = (4i * _e1251);
            let _e1253 = offset_13;
            param_374 = _e1253;
            let _e1254 = lightTexel_u0028_i1_u003b((&param_374));
            source = _e1254;
            let _e1255 = offset_13;
            param_375 = (_e1255 + 1i);
            let _e1257 = lightTexel_u0028_i1_u003b((&param_375));
            intensity_1 = _e1257;
            let _e1258 = intensity_1;
            if !(any((_e1258.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1263 = source;
            let _e1265 = world;
            delta = (_e1263.xyz - _e1265);
            let _e1267 = delta;
            let _e1268 = delta;
            d2_ = dot(_e1267, _e1268);
            let _e1271 = source[3u];
            let _e1273 = source[3u];
            r2_ = (_e1271 * _e1273);
            let _e1275 = d2_;
            let _e1277 = d2_;
            let _e1278 = r2_;
            if ((_e1275 <= 0.00000000000000000001f) || (_e1277 >= _e1278)) {
                continue;
            }
            let _e1281 = delta;
            let _e1282 = d2_;
            toward = (_e1281 * inverseSqrt(_e1282));
            let _e1286 = intensity_1[3u];
            spot_3 = (_e1286 > 0.5f);
            isArea = false;
            isPatterned = false;
            moreAt = 0i;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1289 = intensity_1[3u];
            if (abs((_e1289 - 0.5f)) > 1f) {
                let _e1296 = unnamed_1.localLights[1i][3u];
                let _e1298 = i_10;
                let _e1302 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1296) + (3i * (_e1298 - i32(_e1302))));
                let _e1307 = moreAt;
                param_376 = _e1307;
                let _e1308 = lightTexel_u0028_i1_u003b((&param_376));
                lampMore = _e1308;
                let _e1310 = lampMore[0u];
                let _e1314 = unnamed.drawLayers[0u];
                if ((i32(_e1310) & i32(_e1314)) == 0i) {
                    continue;
                }
                let _e1319 = lampMore[2u];
                isArea = (_e1319 > 0f);
                let _e1322 = lampMore[2u];
                isPatterned = (_e1322 < 0f);
                let _e1324 = isArea;
                if _e1324 {
                    spot_3 = false;
                    let _e1325 = moreAt;
                    param_377 = (_e1325 + 1i);
                    let _e1327 = lightTexel_u0028_i1_u003b((&param_377));
                    areaSide_2 = _e1327;
                    let _e1328 = moreAt;
                    param_378 = (_e1328 + 2i);
                    let _e1330 = lightTexel_u0028_i1_u003b((&param_378));
                    areaRise_2 = _e1330;
                }
            }
            let _e1331 = translucent;
            let _e1332 = isSoft;
            let _e1334 = isStrand;
            litThrough = ((_e1331 || _e1332) || _e1334);
            let _e1336 = n_22;
            let _e1337 = toward;
            let _e1340 = litThrough;
            let _e1343 = isArea;
            let _e1345 = (((dot(_e1336, _e1337) <= 0f) && !(_e1340)) && !(_e1343));
            phi_10406_ = _e1345;
            if _e1345 {
                let _e1346 = isCoated;
                phi_10404_ = _e1346;
                if _e1346 {
                    let _e1347 = smoothNormal_1;
                    let _e1348 = toward;
                    phi_10404_ = (dot(_e1347, _e1348) > 0f);
                }
                let _e1352 = phi_10404_;
                phi_10406_ = !(_e1352);
            }
            let _e1355 = phi_10406_;
            if _e1355 {
                continue;
            }
            let _e1356 = d2_;
            let _e1357 = r2_;
            ratio = (_e1356 / _e1357);
            let _e1359 = ratio;
            let _e1360 = ratio;
            cutoff = max(0f, (1f - (_e1359 * _e1360)));
            let _e1364 = cutoff;
            let _e1365 = cutoff;
            let _e1367 = d2_;
            attenuation = ((_e1364 * _e1365) / max(_e1367, 0.0001f));
            let _e1371 = lampMore[1u];
            if (_e1371 != 0f) {
                let _e1373 = d2_;
                let _e1376 = lampMore[1u];
                let _e1378 = attenuation;
                attenuation = (_e1378 * pow(max(_e1373, 0.0001f), _e1376));
            }
            let _e1380 = offset_13;
            param_379 = (_e1380 + 2i);
            let _e1382 = lightTexel_u0028_i1_u003b((&param_379));
            cone = _e1382;
            let _e1383 = offset_13;
            param_380 = (_e1383 + 3i);
            let _e1385 = lightTexel_u0028_i1_u003b((&param_380));
            settings_1 = _e1385;
            shadowSpread_1 = 1f;
            let _e1386 = spot_3;
            if _e1386 {
                let _e1387 = cone;
                let _e1389 = toward;
                angle_1 = dot(_e1387.xyz, -(_e1389));
                let _e1392 = angle_1;
                let _e1394 = cone[3u];
                if (_e1392 <= _e1394) {
                    continue;
                }
                let _e1397 = settings_1[0u];
                let _e1399 = cone[3u];
                if (_e1397 > _e1399) {
                    let _e1402 = cone[3u];
                    let _e1404 = settings_1[0u];
                    let _e1405 = angle_1;
                    let _e1407 = attenuation;
                    attenuation = (_e1407 * smoothstep(_e1402, _e1404, _e1405));
                }
                let _e1410 = cone[3u];
                let _e1412 = cone[3u];
                let _e1418 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1410 * _e1412)))) / max(0.001f, _e1418));
                let _e1421 = shadowSpread_1;
                if (_e1421 > 1f) {
                    let _e1423 = shadowSpread_1;
                    let _e1424 = angle_1;
                    shadowSpread_1 = max(1f, (_e1423 * _e1424));
                }
            }
            if NO_LAMP_PATTERNS {
                isPatterned = false;
            }
            let _e1427 = isPatterned;
            if _e1427 {
                let _e1428 = delta;
                let _e1430 = moreAt;
                param_381 = _e1430;
                let _e1431 = cone;
                param_382 = _e1431.xyz;
                param_383 = -(_e1428);
                let _e1433 = pixelX;
                param_384 = _e1433;
                let _e1434 = pixelY;
                param_385 = _e1434;
                let _e1435 = lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_381), (&param_382), (&param_383), (&param_384), (&param_385));
                let _e1436 = intensity_1;
                let _e1438 = (_e1436.xyz * _e1435);
                intensity_1[0u] = _e1438.x;
                intensity_1[1u] = _e1438.y;
                intensity_1[2u] = _e1438.z;
                let _e1445 = intensity_1;
                if !(any((_e1445.xyz > vec3<f32>(0f, 0f, 0f)))) {
                    continue;
                }
            }
            seen_1 = 1f;
            let _e1451 = settings_1[1u];
            if (_e1451 > 0.5f) {
                let _e1453 = d2_;
                let _e1456 = settings_1[1u];
                param_386 = _e1456;
                let _e1457 = spot_3;
                param_387 = _e1457;
                let _e1458 = source;
                param_388 = _e1458.xyz;
                let _e1460 = toward;
                param_389 = _e1460;
                param_390 = sqrt(_e1453);
                let _e1461 = shadowSpread_1;
                param_391 = _e1461;
                let _e1462 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_386), (&param_387), (&param_388), (&param_389), (&param_390), (&param_391));
                seen_1 = _e1462;
            }
            phi_10565_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1465 = lampMore[3u];
                phi_10565_ = (_e1465 <= 0.5f);
            }
            let _e1468 = phi_10565_;
            if _e1468 {
                local_63 = 1f;
            } else {
                let _e1470 = lampMore[3u];
                let _e1473 = world;
                let _e1474 = smokeBall;
                let _e1478 = smokeBall[3u];
                let _e1479 = toward;
                let _e1482 = source;
                let _e1485 = i_10;
                param_392 = _e1485;
                param_393 = (i32(_e1470) - 1i);
                param_394 = (((_e1473 + _e1474.xyz) + (_e1479 * _e1478)) - _e1482.xyz);
                let _e1486 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_392), (&param_393), (&param_394));
                local_63 = _e1486;
            }
            let _e1487 = local_63;
            let _e1488 = seen_1;
            seen_1 = (_e1488 * _e1487);
            let _e1490 = seen_1;
            let _e1491 = attenuation;
            attenuation = (_e1491 * _e1490);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            coatReflected = vec3<f32>(0f, 0f, 0f);
            let _e1493 = isArea;
            if _e1493 {
                let _e1494 = cone;
                let _e1496 = toward;
                if (dot(_e1494.xyz, _e1496) >= 0f) {
                    continue;
                }
                let _e1499 = delta;
                param_395 = _e1499;
                let _e1500 = areaSide_2;
                param_396 = _e1500.xyz;
                let _e1502 = areaRise_2;
                param_397 = _e1502.xyz;
                let _e1504 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_395), (&param_396), (&param_397));
                areaArriving = _e1504;
                let _e1505 = areaArriving;
                solidAngle_1 = length(_e1505);
                let _e1507 = solidAngle_1;
                if (_e1507 <= 0.000000001f) {
                    continue;
                }
                let _e1509 = areaArriving;
                let _e1510 = solidAngle_1;
                toward = (_e1509 / vec3(_e1510));
                let _e1513 = d2_;
                let _e1515 = solidAngle_1;
                let _e1518 = lampMore[2u];
                let _e1520 = attenuation;
                attenuation = (_e1520 * ((max(_e1513, 0.0001f) * _e1515) / _e1518));
                let _e1522 = isCoated;
                if _e1522 {
                    param_398 = vec3<f32>(0f, 0f, 0f);
                    param_399 = 0f;
                    let _e1523 = coatLobe;
                    param_400 = _e1523;
                    let _e1525 = settings_1[3u];
                    param_401 = _e1525;
                    let _e1526 = smoothNormal_1;
                    param_402 = _e1526;
                    let _e1527 = v_14;
                    param_403 = _e1527;
                    let _e1528 = delta;
                    param_404 = _e1528;
                    let _e1529 = areaSide_2;
                    param_405 = _e1529.xyz;
                    let _e1531 = areaRise_2;
                    param_406 = _e1531.xyz;
                    let _e1533 = cone;
                    param_407 = _e1533.xyz;
                    let _e1535 = solidAngle_1;
                    param_408 = _e1535;
                    let _e1536 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408));
                    coatReflected = _e1536;
                }
                let _e1537 = n_22;
                let _e1538 = toward;
                areaUpright = dot(_e1537, _e1538);
                let _e1540 = litThrough;
                if !(_e1540) {
                    let _e1542 = solidAngle_1;
                    let _e1544 = areaUpright;
                    param_409 = _e1544;
                    param_410 = (_e1542 / 3.1415927f);
                    let _e1545 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_409), (&param_410));
                    areaRisen = _e1545;
                    let _e1546 = shadedBase;
                    param_411 = _e1546;
                    let _e1547 = metallic_5;
                    param_412 = _e1547;
                    let _e1548 = roughness_8;
                    param_413 = _e1548;
                    let _e1550 = settings_1[3u];
                    param_414 = _e1550;
                    let _e1551 = n_22;
                    param_415 = _e1551;
                    let _e1552 = v_14;
                    param_416 = _e1552;
                    let _e1553 = delta;
                    param_417 = _e1553;
                    let _e1554 = areaSide_2;
                    param_418 = _e1554.xyz;
                    let _e1556 = areaRise_2;
                    param_419 = _e1556.xyz;
                    let _e1558 = cone;
                    param_420 = _e1558.xyz;
                    let _e1560 = solidAngle_1;
                    param_421 = _e1560;
                    let _e1561 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416), (&param_417), (&param_418), (&param_419), (&param_420), (&param_421));
                    lampHighlight = _e1561;
                    let _e1562 = toward;
                    let _e1563 = n_22;
                    let _e1564 = areaUpright;
                    areaLeaning = (_e1562 - (_e1563 * _e1564));
                    let _e1567 = areaLeaning;
                    areaTilt = length(_e1567);
                    let _e1569 = areaTilt;
                    if (_e1569 > 0.00001f) {
                        let _e1571 = n_22;
                        let _e1572 = areaRisen;
                        let _e1574 = areaLeaning;
                        let _e1575 = areaRisen;
                        let _e1576 = areaRisen;
                        let _e1581 = areaTilt;
                        toward = ((_e1571 * _e1572) + (_e1574 * (sqrt(max(0f, (1f - (_e1575 * _e1576)))) / _e1581)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1586 = isStrand;
            if _e1586 {
                let _e1587 = shadedBase;
                param_422 = _e1587;
                let _e1588 = roughness_8;
                param_423 = _e1588;
                let _e1590 = settings_1[3u];
                param_424 = _e1590;
                let _e1591 = strand;
                param_425 = _e1591;
                let _e1592 = v_14;
                param_426 = _e1592;
                let _e1593 = toward;
                param_427 = _e1593;
                let _e1594 = seen_1;
                param_428 = _e1594;
                let _e1595 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_422), (&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428));
                reflected = _e1595;
            } else {
                let _e1596 = isSoft;
                if _e1596 {
                    let _e1597 = shadedBase;
                    param_429 = _e1597;
                    let _e1598 = a2_4;
                    param_430 = _e1598;
                    let _e1600 = settings_1[3u];
                    param_431 = _e1600;
                    let _e1601 = scatter_2;
                    param_432 = _e1601;
                    let _e1602 = n_22;
                    param_433 = _e1602;
                    let _e1603 = smoothNormal_1;
                    param_434 = _e1603;
                    let _e1604 = v_14;
                    param_435 = _e1604;
                    let _e1605 = toward;
                    param_436 = _e1605;
                    let _e1606 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_429), (&param_430), (&param_431), (&param_432), (&param_433), (&param_434), (&param_435), (&param_436));
                    let _e1607 = seen_1;
                    param_437 = _e1607;
                    let _e1608 = scatter_2;
                    param_438 = _e1608;
                    let _e1609 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_437), (&param_438));
                    let _e1610 = seen_1;
                    reflected = (_e1606 * (_e1609 / vec3(max(_e1610, 0.00001f))));
                } else {
                    let _e1615 = shadedBase;
                    param_439 = _e1615;
                    let _e1616 = metallic_5;
                    param_440 = _e1616;
                    let _e1617 = a2_4;
                    param_441 = _e1617;
                    let _e1619 = settings_1[3u];
                    param_442 = _e1619;
                    let _e1620 = n_22;
                    param_443 = _e1620;
                    let _e1621 = v_14;
                    param_444 = _e1621;
                    let _e1622 = toward;
                    param_445 = _e1622;
                    let _e1623 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_439), (&param_440), (&param_441), (&param_442), (&param_443), (&param_444), (&param_445));
                    reflected = _e1623;
                }
            }
            let _e1624 = lampHighlight;
            let _e1625 = reflected;
            reflected = (_e1625 + _e1624);
            let _e1627 = translucent;
            if _e1627 {
                let _e1628 = farBase;
                let _e1629 = n_22;
                let _e1630 = toward;
                let _e1636 = reflected;
                reflected = (_e1636 + (_e1628 * (0.96f * max(-(dot(_e1629, _e1630)), 0f))));
            }
            let _e1638 = isCoated;
            if _e1638 {
                let _e1639 = isArea;
                if !(_e1639) {
                    let _e1641 = coatA2_;
                    param_446 = _e1641;
                    let _e1643 = settings_1[3u];
                    param_447 = _e1643;
                    let _e1644 = smoothNormal_1;
                    param_448 = _e1644;
                    let _e1645 = v_14;
                    param_449 = _e1645;
                    let _e1646 = toward;
                    param_450 = _e1646;
                    let _e1647 = coatLight_u0028_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_446), (&param_447), (&param_448), (&param_449), (&param_450));
                    coatReflected = _e1647;
                }
                let _e1648 = reflected;
                let _e1649 = coatShare_1;
                param_451 = _e1649;
                let _e1650 = smoothNormal_1;
                param_452 = _e1650;
                let _e1651 = v_14;
                param_453 = _e1651;
                let _e1652 = toward;
                param_454 = _e1652;
                let _e1653 = throughCoat_u0028_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_451), (&param_452), (&param_453), (&param_454));
                let _e1655 = coatShare_1;
                let _e1656 = coatReflected;
                reflected = ((_e1648 * _e1653) + (_e1656 * _e1655));
            }
            let _e1659 = reflected;
            let _e1660 = intensity_1;
            let _e1663 = attenuation;
            let _e1666 = direct_1;
            direct_1 = (_e1666 + ((_e1659 * _e1660.xyz) * (_e1663 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1668 = k_5;
            k_5 = (_e1668 + 1i);
        }
    }
    let _e1670 = isStrand;
    if _e1670 {
        let _e1671 = roughness_8;
        local_64 = max(_e1671, 0.8f);
    } else {
        let _e1673 = roughness_8;
        local_64 = _e1673;
    }
    let _e1674 = shadedBase;
    param_455 = _e1674;
    let _e1675 = metallic_5;
    param_456 = _e1675;
    let _e1676 = local_64;
    param_457 = _e1676;
    let _e1677 = ao_3;
    param_458 = _e1677;
    let _e1678 = n_22;
    param_459 = _e1678;
    let _e1679 = v_14;
    param_460 = _e1679;
    let _e1680 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_455), (&param_456), (&param_457), (&param_458), (&param_459), (&param_460), (&param_461));
    let _e1681 = param_461;
    reflection_2 = _e1681;
    ambient_1 = _e1680;
    let _e1682 = translucent;
    if _e1682 {
        let _e1683 = n_22;
        let _e1685 = farBase;
        param_462 = _e1685;
        param_463 = 0f;
        param_464 = 1f;
        let _e1686 = ao_3;
        param_465 = _e1686;
        param_466 = -(_e1683);
        let _e1687 = v_14;
        param_467 = _e1687;
        let _e1688 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_462), (&param_463), (&param_464), (&param_465), (&param_466), (&param_467), (&param_468));
        let _e1689 = param_468;
        mirrored = _e1689;
        behind_1 = _e1688;
        let _e1690 = behind_1;
        let _e1691 = mirrored;
        let _e1693 = ambient_1;
        ambient_1 = (_e1693 + (_e1690 - _e1691));
    }
    let _e1695 = isCoated;
    if _e1695 {
        let _e1696 = smoothNormal_1;
        let _e1697 = v_14;
        coatFresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e1696, _e1697), 0f, 1f)), 5f)));
        let _e1704 = ambient_1;
        let _e1705 = reflection_2;
        let _e1707 = coatFresnel;
        let _e1710 = coatShare_1;
        spread_2 = ((_e1704 - _e1705) * mix(1f, ((1f - _e1707) * 0.9143f), _e1710));
        let _e1713 = coatFresnel;
        let _e1715 = coatFresnel;
        let _e1718 = coatShare_1;
        let _e1720 = reflection_2;
        reflection_2 = (_e1720 * mix(1f, ((1f - _e1713) * (1f - _e1715)), _e1718));
        let _e1722 = coatShare_1;
        let _e1723 = coatFresnel;
        let _e1726 = emission;
        emission = (_e1726 * (1f - (_e1722 * _e1723)));
        param_469 = vec3<f32>(0f, 0f, 0f);
        param_470 = 0f;
        let _e1728 = coatLobe;
        param_471 = _e1728;
        let _e1729 = ao_3;
        param_472 = _e1729;
        let _e1730 = smoothNormal_1;
        param_473 = _e1730;
        let _e1731 = v_14;
        param_474 = _e1731;
        let _e1732 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_469), (&param_470), (&param_471), (&param_472), (&param_473), (&param_474), (&param_475));
        let _e1733 = param_475;
        coatMirror = _e1733;
        let _e1734 = coatShare_1;
        let _e1735 = coatMirror;
        let _e1737 = reflection_2;
        reflection_2 = (_e1737 + (_e1735 * _e1734));
        let _e1739 = spread_2;
        let _e1740 = reflection_2;
        ambient_1 = (_e1739 + _e1740);
    }
    let _e1742 = shadedBase;
    param_476 = _e1742;
    let _e1743 = metallic_5;
    param_477 = _e1743;
    let _e1744 = ao_3;
    param_478 = _e1744;
    let _e1745 = n_22;
    param_479 = _e1745;
    let _e1746 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_476), (&param_477), (&param_478), (&param_479));
    flash_1 = _e1746;
    let _e1747 = debugView_u0028_();
    view_1 = _e1747;
    let _e1748 = view_1;
    if (_e1748 != 0i) {
        let _e1750 = direct_1;
        let _e1751 = flash_1;
        let _e1755 = unnamed.sun[3u];
        let _e1757 = ambient_1;
        let _e1758 = reflection_2;
        let _e1762 = unnamed.sun[3u];
        let _e1764 = reflection_2;
        let _e1767 = unnamed.sun[3u];
        let _e1769 = view_1;
        param_480 = _e1769;
        let _e1770 = base_8;
        param_481 = _e1770.xyz;
        let _e1772 = n_22;
        param_482 = _e1772;
        let _e1773 = roughness_8;
        param_483 = _e1773;
        param_484 = ((_e1750 + _e1751) * _e1755);
        param_485 = ((_e1757 - _e1758) * _e1762);
        param_486 = (_e1764 * _e1767);
        let _e1774 = shadow_3;
        param_487 = _e1774;
        let _e1775 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_480), (&param_481), (&param_482), (&param_483), (&param_484), (&param_485), (&param_486), (&param_487));
        return _e1775;
    }
    let _e1776 = flash_1;
    let _e1777 = ambient_1;
    ambient_1 = (_e1777 + _e1776);
    let _e1779 = direct_1;
    let _e1780 = ambient_1;
    let _e1782 = emission;
    param_488 = ((_e1779 + _e1780) + _e1782);
    let _e1784 = applyHaze_u0028_vf3_u003b((&param_488));
    let _e1787 = unnamed.sun[3u];
    radiance = (_e1784 * _e1787);
    let _e1790 = surfaceMode[1u];
    if (_e1790 > 0.5f) {
        let _e1792 = radiance;
        let _e1795 = clamp(_e1792, vec3(0f), vec3(65504f));
        let _e1797 = base_8[3u];
        return vec4<f32>(_e1795.x, _e1795.y, _e1795.z, _e1797);
    }
    let _e1802 = radiance;
    param_489 = _e1802;
    let _e1803 = linearToSrgb_u0028_vf3_u003b((&param_489));
    let _e1805 = base_8[3u];
    return vec4<f32>(_e1803.x, _e1803.y, _e1803.z, _e1805);
}

fn impostorDepth_u0028_f1_u003b(lift: ptr<function, f32>) -> f32 {
    var local_65: f32;

    let _e373 = cardEye_1[3u];
    if (_e373 > 8f) {
        let _e376 = gl_FragCoord_1[2u];
        local_65 = _e376;
    } else {
        let _e378 = cardEye_1[3u];
        let _e380 = cardPlace_1[3u];
        let _e382 = gl_FragCoord_1[3u];
        let _e384 = (*lift);
        local_65 = clamp((_e378 + ((_e380 * _e382) / (1f - _e384))), 0f, 1f);
    }
    let _e389 = local_65;
    return _e389;
}

fn impostorOrder_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var cell_4: vec3<i32>;
    var h_8: u32;

    let _e373 = (*p_15);
    let _e376 = unnamed.impostorTile[0u];
    let _e380 = unnamed.impostorCenter[3u];
    cell_4 = (vec3<i32>(floor(((_e373 * _e376) / vec3((6f * _e380))))) + vec3(512i));
    let _e389 = cell_4[0u];
    let _e393 = cell_4[1u];
    let _e398 = cell_4[2u];
    h_8 = (((bitcast<u32>(_e389) * 2654435761u) ^ (bitcast<u32>(_e393) * 2246822519u)) ^ (bitcast<u32>(_e398) * 3266489917u));
    let _e402 = h_8;
    let _e403 = h_8;
    h_8 = ((_e402 ^ (_e403 >> u32(15i))) * 2146121005u);
    let _e408 = h_8;
    let _e409 = h_8;
    h_8 = ((_e408 ^ (_e409 >> u32(14i))) * 2221713035u);
    let _e414 = h_8;
    let _e415 = h_8;
    return (f32(((_e414 ^ (_e415 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_14: ptr<function, vec2<f32>>, cell_5: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e374 = (*lod);
    let _e379 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e374)))) / _e379.xy);
    let _e383 = (*cell_5);
    let _e384 = (*at_14);
    let _e385 = inset;
    let _e386 = inset;
    let _e393 = unnamed.impostorShape[1u];
    let _e396 = unnamed.impostorShape[2u];
    let _e399 = unnamed.impostorTile[3u];
    return ((_e383 + clamp(_e384, _e385, (vec2(1f) - _e386))) / vec2<f32>(_e393, (_e396 * (1f + _e399))));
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
    var param_490: vec2<f32>;
    var param_491: vec2<f32>;
    var param_492: f32;
    var reach_4: f32;
    var place_1: vec2<f32>;
    var param_493: vec2<f32>;
    var param_494: vec2<f32>;
    var param_495: f32;
    var base_9: vec4<f32>;
    var order: f32;
    var param_496: vec3<f32>;
    var param_497: vec2<f32>;
    var param_498: vec2<f32>;
    var param_499: f32;
    var weight_1: f32;
    var shape_2: vec4<f32>;
    var tilt: vec2<f32>;
    var bits: f32;
    var part_2: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_11414_: bool;
    var phi_11448_: bool;
    var phi_11454_: bool;
    var phi_11473_: bool;
    var phi_11483_: bool;
    var phi_11572_: bool;

    let _e411 = (*view_2)[3u];
    if (_e411 <= 0f) {
        return;
    }
    let _e413 = (*view_2);
    d_25 = _e413.xyz;
    let _e416 = d_25[2u];
    let _e418 = d_25[0u];
    right = normalize(vec3<f32>(_e416, 0f, -(_e418)));
    let _e422 = d_25;
    let _e423 = right;
    up_1 = cross(_e422, _e423);
    let _e425 = d_25;
    level_6 = length(_e425.xz);
    let _e430 = unnamed.impostorCenter[3u];
    wide = _e430;
    let _e433 = unnamed.impostorShape[0u];
    tall = _e433;
    let _e434 = wide;
    let _e435 = tall;
    let _e436 = level_6;
    let _e438 = wide;
    let _e440 = d_25[1u];
    size_6 = vec2<f32>(_e434, ((_e435 * _e436) + (_e438 * _e440)));
    let _e444 = wide;
    let _e445 = level_6;
    let _e447 = tall;
    let _e449 = d_25[1u];
    deep = ((_e444 * _e445) + (_e447 * _e449));
    let _e452 = (*toward_1);
    let _e453 = d_25;
    lean_1 = max(dot(_e452, _e453), 0.3f);
    let _e456 = cardPlace_1;
    let _e458 = right;
    let _e460 = cardPlace_1;
    let _e462 = up_1;
    at_15 = vec2<f32>(dot(_e456.xyz, _e458), dot(_e460.xyz, _e462));
    let _e465 = (*toward_1);
    let _e466 = right;
    let _e468 = (*toward_1);
    let _e469 = up_1;
    along_1 = vec2<f32>(dot(_e465, _e466), dot(_e468, _e469));
    let _e472 = at_15;
    let _e474 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e472) / _e474));
    let _e477 = uv_10;
    param_490 = _e477;
    let _e478 = (*cell_6);
    param_491 = _e478;
    let _e479 = (*lod_1);
    param_492 = _e479;
    let _e480 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_490), (&param_491), (&param_492));
    let _e481 = (*lod_1);
    let _e482 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e480, _e481);
    depth_2 = ((_e482.z * 2f) - 1f);
    let _e486 = depth_2;
    let _e487 = deep;
    let _e489 = cardPlace_1;
    let _e491 = d_25;
    let _e494 = lean_1;
    reach_4 = (((_e486 * _e487) - dot(_e489.xyz, _e491)) / _e494);
    let _e496 = at_15;
    let _e497 = along_1;
    let _e498 = reach_4;
    let _e502 = size_6;
    uv_10 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e496 + (_e497 * _e498))) / _e502));
    let _e505 = uv_10;
    let _e507 = any((_e505 < vec2<f32>(0f, 0f)));
    phi_11414_ = _e507;
    if !(_e507) {
        let _e509 = uv_10;
        phi_11414_ = any((_e509 > vec2<f32>(1f, 1f)));
    }
    let _e513 = phi_11414_;
    if _e513 {
        return;
    }
    let _e514 = uv_10;
    place_1 = _e514;
    let _e515 = uv_10;
    param_493 = _e515;
    let _e516 = (*cell_6);
    param_494 = _e516;
    let _e517 = (*lod_1);
    param_495 = _e517;
    let _e518 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_493), (&param_494), (&param_495));
    uv_10 = _e518;
    let _e519 = uv_10;
    let _e520 = (*lod_1);
    let _e521 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e519, _e520);
    base_9 = _e521;
    order = 0f;
    let _e523 = cardAutumn_1[3u];
    let _e524 = (_e523 < 1f);
    phi_11448_ = _e524;
    if !(_e524) {
        let _e527 = viewColumns_1[3u];
        phi_11448_ = (_e527 > 0f);
    }
    let _e530 = phi_11448_;
    phi_11454_ = _e530;
    if _e530 {
        let _e532 = base_9[3u];
        phi_11454_ = (_e532 > 0f);
    }
    let _e535 = phi_11454_;
    if _e535 {
        let _e536 = cardPlace_1;
        let _e538 = (*toward_1);
        let _e539 = reach_4;
        param_496 = (_e536.xyz + (_e538 * _e539));
        let _e542 = impostorOrder_u0028_vf3_u003b((&param_496));
        order = _e542;
    }
    let _e544 = cardAutumn_1[3u];
    let _e545 = (_e544 < 1f);
    phi_11473_ = _e545;
    if _e545 {
        let _e547 = base_9[3u];
        phi_11473_ = (_e547 > 0f);
    }
    let _e550 = phi_11473_;
    phi_11483_ = _e550;
    if _e550 {
        let _e551 = order;
        let _e555 = cardAutumn_1[3u];
        phi_11483_ = (((_e551 * 0.998f) + 0.001f) >= _e555);
    }
    let _e558 = phi_11483_;
    if _e558 {
        let _e559 = (*cell_6);
        let _e562 = unnamed.impostorShape[2u];
        let _e565 = place_1;
        param_497 = _e565;
        param_498 = (_e559 + vec2<f32>(0f, _e562));
        let _e566 = (*lod_1);
        param_499 = _e566;
        let _e567 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_497), (&param_498), (&param_499));
        uv_10 = _e567;
        let _e568 = uv_10;
        let _e569 = (*lod_1);
        let _e570 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e568, _e569);
        base_9 = _e570;
    }
    let _e572 = (*view_2)[3u];
    let _e574 = base_9[3u];
    weight_1 = (_e572 * _e574);
    let _e576 = weight_1;
    if (_e576 <= 0f) {
        return;
    }
    let _e578 = weight_1;
    let _e580 = (*sum).alpha;
    (*sum).alpha = (_e580 + _e578);
    let _e583 = weight_1;
    let _e584 = reach_4;
    let _e587 = (*sum).reach;
    (*sum).reach = (_e587 + (_e583 * _e584));
    let _e590 = uv_10;
    let _e591 = (*lod_1);
    let _e592 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e590, _e591);
    shape_2 = _e592;
    let _e593 = shape_2;
    tilt = ((_e593.xy * 2f) - vec2(1f));
    let _e600 = unnamed.impostorSway[3u];
    bits = (_e600 - (floor((_e600 / 4f)) * 4f));
    let _e605 = bits;
    part_2 = select(vec2<f32>(1f, 1f), vec2<f32>(1f, 0.5f), vec2((_e605 >= 2f)));
    let _e609 = uv_10;
    let _e610 = part_2;
    let _e612 = (*lod_1);
    let _e615 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, (_e609 * _e610), max((_e612 - 1f), 0f));
    rough = _e615;
    let _e616 = bits;
    let _e617 = (_e616 >= 2f);
    phi_11572_ = _e617;
    if _e617 {
        let _e621 = unnamed_1.weatherData[0i][2u];
        let _e625 = unnamed_1.weatherData[1i][1u];
        phi_11572_ = ((_e621 + _e625) > 0f);
    }
    let _e629 = phi_11572_;
    if _e629 {
        let _e630 = weight_1;
        let _e631 = uv_10;
        let _e632 = part_2;
        let _e635 = (*lod_1);
        let _e638 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, ((_e631 * _e632) + vec2<f32>(0f, 0.5f)), max((_e635 - 1f), 0f));
        let _e642 = snowShare;
        snowShare = (_e642 + (_e630 * (_e638.x - 1f)));
    }
    let _e645 = viewColumns_1[3u];
    let _e647 = viewRows_1[3u];
    if ((_e645 + _e647) > 0f) {
        let _e651 = viewColumns_1[3u];
        let _e653 = order;
        turned = clamp(((_e651 * 1.6f) - (0.6f * (1f - _e653))), 0f, 1f);
        let _e659 = viewRows_1[3u];
        let _e662 = cardAutumn_1;
        let _e664 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e659)), _e662.xyz, vec3(_e664));
        let _e667 = leaf;
        let _e669 = rough[3u];
        let _e672 = base_9;
        let _e674 = (_e672.xyz * mix(vec3<f32>(1f, 1f, 1f), _e667, vec3(_e669)));
        base_9[0u] = _e674.x;
        base_9[1u] = _e674.y;
        base_9[2u] = _e674.z;
    }
    let _e681 = weight_1;
    let _e682 = base_9;
    let _e686 = (*sum).color;
    (*sum).color = (_e686 + (_e682.xyz * _e681));
    let _e689 = weight_1;
    let _e690 = right;
    let _e692 = tilt[0u];
    let _e694 = up_1;
    let _e696 = tilt[1u];
    let _e699 = d_25;
    let _e700 = tilt;
    let _e701 = tilt;
    let _e710 = (*sum).normal;
    (*sum).normal = (_e710 + ((((_e690 * _e692) + (_e694 * _e696)) + (_e699 * sqrt(max(0f, (1f - dot(_e700, _e701)))))) * _e689));
    let _e713 = weight_1;
    let _e714 = rough;
    let _e715 = _e714.xyz;
    let _e717 = shape_2[3u];
    let _e724 = (*sum).material;
    (*sum).material = (_e724 + (vec4<f32>(_e715.x, _e715.y, _e715.z, _e717) * _e713));
    return;
}

fn impostorFront_u0028_() -> f32 {
    var ray_3: vec3<f32>;
    var range_4: f32;
    var reach_5: f32;
    var i_11: i32;
    var view_3: vec4<f32>;
    var local_66: vec4<f32>;
    var deep_1: f32;
    var param_500: f32;

    let _e378 = cardEye_1;
    let _e380 = cardPlace_1;
    ray_3 = (_e378.xyz - _e380.xyz);
    let _e383 = ray_3;
    range_4 = length(_e383);
    reach_5 = -1000000000f;
    i_11 = 0i;
    loop {
        let _e385 = i_11;
        if (_e385 < 3i) {
            let _e387 = i_11;
            if (_e387 == 0i) {
                let _e389 = view0_1;
                local_66 = _e389;
            } else {
                let _e390 = i_11;
                let _e392 = view1_1;
                let _e393 = view2_1;
                local_66 = select(_e393, _e392, vec4((_e390 == 1i)));
            }
            let _e396 = local_66;
            view_3 = _e396;
            let _e398 = view_3[3u];
            if (_e398 <= 0f) {
                continue;
            }
            let _e402 = unnamed.impostorCenter[3u];
            let _e403 = view_3;
            let _e409 = unnamed.impostorShape[0u];
            let _e411 = view_3[1u];
            deep_1 = ((_e402 * length(_e403.xz)) + (_e409 * _e411));
            let _e414 = reach_5;
            let _e415 = deep_1;
            let _e416 = cardPlace_1;
            let _e418 = view_3;
            let _e422 = ray_3;
            let _e423 = range_4;
            let _e426 = view_3;
            reach_5 = max(_e414, ((_e415 - dot(_e416.xyz, _e418.xyz)) / max(dot((_e422 / vec3(_e423)), _e426.xyz), 0.3f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e432 = i_11;
            i_11 = (_e432 + 1i);
        }
    }
    let _e434 = reach_5;
    let _e435 = range_4;
    param_500 = min((_e434 / _e435), 0.95f);
    let _e438 = impostorDepth_u0028_f1_u003b((&param_500));
    return min((_e438 * 1.0001f), 1f);
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var nearest_2: f32;
    var local_67: f32;
    var texels: vec2<f32>;
    var dx_3: vec3<f32>;
    var dy_2: vec3<f32>;
    var lod_2: f32;
    var ray_4: vec3<f32>;
    var range_5: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_501: vec4<f32>;
    var param_502: vec2<f32>;
    var param_503: vec3<f32>;
    var param_504: f32;
    var param_505: ImpostorPoint;
    var param_506: vec4<f32>;
    var param_507: vec2<f32>;
    var param_508: vec3<f32>;
    var param_509: f32;
    var param_510: ImpostorPoint;
    var param_511: vec4<f32>;
    var param_512: vec2<f32>;
    var param_513: vec3<f32>;
    var param_514: f32;
    var param_515: ImpostorPoint;
    var share_3: f32;
    var param_516: f32;

    let _e404 = unnamed_1.reflectionData[3i][2u];
    if (_e404 > 0.5f) {
        let _e406 = gl_FragCoord_1;
        let _e409 = textureLoad(sceneDepthTexture, vec2<i32>(_e406.xy), 0i);
        local_67 = _e409.x;
    } else {
        local_67 = 0f;
    }
    let _e411 = local_67;
    nearest_2 = _e411;
    let _e412 = impostorFront_u0028_();
    let _e413 = nearest_2;
    if (_e412 < _e413) {
        discard;
    }
    let _e416 = unnamed.impostorTile;
    let _e421 = unnamed.impostorCenter[3u];
    let _e424 = unnamed.impostorShape[0u];
    texels = ((_e416.xy * 0.5f) / vec2<f32>(_e421, _e424));
    let _e427 = cardPlace_1;
    let _e429 = dpdx(_e427.xyz);
    dx_3 = _e429;
    let _e430 = cardPlace_1;
    let _e432 = dpdy(_e430.xyz);
    dy_2 = _e432;
    let _e433 = dx_3;
    let _e434 = dx_3;
    let _e436 = dy_2;
    let _e437 = dy_2;
    let _e444 = texels[0u];
    let _e446 = texels[1u];
    let _e453 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e433, _e434), dot(_e436, _e437)), 0.000000000001f))) + log2(max(_e444, _e446))) - 0.5f), 0f, _e453);
    let _e455 = cardEye_1;
    let _e457 = cardPlace_1;
    ray_4 = (_e455.xyz - _e457.xyz);
    let _e460 = ray_4;
    range_5 = length(_e460);
    let _e462 = ray_4;
    let _e463 = range_5;
    toward_2 = (_e462 / vec3(_e463));
    snowShare = 0f;
    let _e468 = unnamed.impostorSway[3u];
    keptSpecular = (1f - (_e468 - (floor((_e468 / 2f)) * 2f)));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e475 = viewColumns_1[0u];
    let _e477 = viewRows_1[0u];
    let _e479 = view0_1;
    param_501 = _e479;
    param_502 = vec2<f32>(_e475, _e477);
    let _e480 = toward_2;
    param_503 = _e480;
    let _e481 = lod_2;
    param_504 = _e481;
    let _e482 = sum_1;
    param_505 = _e482;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_501), (&param_502), (&param_503), (&param_504), (&param_505));
    let _e483 = param_505;
    sum_1 = _e483;
    let _e485 = sum_1.alpha;
    let _e487 = view1_1[3u];
    let _e490 = view2_1[3u];
    if (((_e485 + _e487) + _e490) >= 0.49f) {
        let _e494 = viewColumns_1[1u];
        let _e496 = viewRows_1[1u];
        let _e498 = view1_1;
        param_506 = _e498;
        param_507 = vec2<f32>(_e494, _e496);
        let _e499 = toward_2;
        param_508 = _e499;
        let _e500 = lod_2;
        param_509 = _e500;
        let _e501 = sum_1;
        param_510 = _e501;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_506), (&param_507), (&param_508), (&param_509), (&param_510));
        let _e502 = param_510;
        sum_1 = _e502;
    }
    let _e504 = sum_1.alpha;
    let _e506 = view2_1[3u];
    if ((_e504 + _e506) >= 0.49f) {
        let _e510 = viewColumns_1[2u];
        let _e512 = viewRows_1[2u];
        let _e514 = view2_1;
        param_511 = _e514;
        param_512 = vec2<f32>(_e510, _e512);
        let _e515 = toward_2;
        param_513 = _e515;
        let _e516 = lod_2;
        param_514 = _e516;
        let _e517 = sum_1;
        param_515 = _e517;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_511), (&param_512), (&param_513), (&param_514), (&param_515));
        let _e518 = param_515;
        sum_1 = _e518;
    }
    let _e520 = sum_1.alpha;
    share_3 = (1f / max(_e520, 0.001f));
    let _e524 = sum_1.color;
    let _e525 = share_3;
    (*color) = (_e524 * _e525);
    let _e527 = snowShare;
    let _e528 = share_3;
    keptSnow = clamp((1f + (_e527 * _e528)), 0f, 1f);
    let _e533 = sum_1.normal;
    (*normal_1) = _e533;
    let _e535 = sum_1.material;
    let _e536 = share_3;
    (*material) = (_e535 * _e536);
    let _e538 = cardPlace_1;
    let _e540 = toward_2;
    let _e542 = sum_1.reach;
    let _e543 = share_3;
    (*point) = (_e538.xyz + (_e540 * (_e542 * _e543)));
    let _e548 = sum_1.reach;
    let _e549 = share_3;
    let _e551 = range_5;
    cardLift = min(((_e548 * _e549) / _e551), 0.95f);
    let _e554 = cardLift;
    param_516 = _e554;
    let _e555 = impostorDepth_u0028_f1_u003b((&param_516));
    gl_FragDepth = _e555;
    let _e556 = gl_FragDepth;
    gl_FragDepth = min((_e556 * 1.000001f), 1f);
    let _e559 = gl_FragDepth;
    let _e560 = nearest_2;
    if (_e559 < _e560) {
        discard;
    }
    let _e562 = gl_FragDepth;
    let _e564 = gl_FragCoord_1[2u];
    gl_FragDepth = min(_e562, _e564);
    let _e567 = sum_1.alpha;
    return _e567;
}

fn main_1() {
    var facing_3: vec3<f32>;
    var local_68: vec3<f32>;
    var param_517: vec3<f32>;
    var param_518: vec3<f32>;
    var param_519: vec4<f32>;
    var param_520: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_521: vec3<f32>;
    var param_522: vec3<f32>;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    keptSpecular = 1f;
    keptSnow = 1f;
    snowCover = 0f;
    mirrorShare = 0f;
    let _e380 = gl_FragCoord_1;
    let _e383 = unnamed.pixelToNdc;
    let _e387 = unnamed.pixelToNdc;
    let _e389 = ((_e380.xy * _e383.xy) + _e387.zw);
    let _e392 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e389.x, _e389.y, 1f, _e392);
    let _e397 = unnamed.drawMaterial;
    surfaceMode = _e397;
    let _e399 = unnamed.drawFactors;
    metalRoughOcclusion = _e399;
    let _e401 = unnamed.drawRegion;
    mapRegion = _e401;
    let _e402 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_517), (&param_518), (&param_519), (&param_520));
    let _e403 = param_517;
    albedo[0u] = _e403.x;
    albedo[1u] = _e403.y;
    albedo[2u] = _e403.z;
    let _e410 = param_518;
    facing_3 = _e410;
    let _e411 = param_519;
    bakedMaterial = _e411;
    let _e412 = param_520;
    local_68 = _e412;
    if (_e402 < 0.49f) {
        discard;
    }
    let _e414 = albedo;
    let _e416 = instanceTint_1;
    let _e417 = (_e414.xyz * _e416);
    albedo = vec4<f32>(_e417.x, _e417.y, _e417.z, 1f);
    let _e422 = turn0_1;
    let _e423 = _e422.xyz;
    let _e424 = turn1_1;
    let _e425 = _e424.xyz;
    let _e426 = turn2_1;
    let _e427 = _e426.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e423.x, _e423.y, _e423.z), vec3<f32>(_e425.x, _e425.y, _e425.z), vec3<f32>(_e427.x, _e427.y, _e427.z));
    let _e442 = turn0_1[3u];
    let _e444 = turn1_1[3u];
    let _e446 = turn2_1[3u];
    let _e448 = turn;
    let _e450 = unnamed.impostorCenter;
    let _e452 = local_68;
    let _e456 = swayed_1;
    world = ((vec3<f32>(_e442, _e444, _e446) + (_e448 * (_e450.xyz + _e452))) + _e456);
    let _e459 = turn[0];
    let _e461 = turn[0];
    let _e464 = turn[1];
    let _e466 = turn[1];
    let _e469 = turn[2];
    let _e471 = turn[2];
    lengths = vec3<f32>(dot(_e459, _e461), dot(_e464, _e466), dot(_e469, _e471));
    let _e474 = turn;
    let _e475 = facing_3;
    let _e476 = lengths;
    param_521 = (_e474 * (_e475 / max(_e476, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_522 = vec3<f32>(0f, 1f, 0f);
    let _e480 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_521), (&param_522));
    surfaceNormal = _e480;
    let _e481 = physicalColor_u0028_();
    pixel = _e481;
    let _e482 = debugView_u0028_();
    if (_e482 == 0i) {
        let _e484 = softEdge_u0028_();
        let _e486 = pixel[3u];
        pixel[3u] = (_e486 * _e484);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_16: ptr<function, vec3<f32>>, n_23: ptr<function, vec3<f32>>, l_10: ptr<function, vec3<f32>>, dpdx_5: ptr<function, vec3<f32>>, dpdy_5: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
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
    var local_69: vec3<f32>;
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
    var phi_1786_: bool;
    var phi_1794_: bool;
    var phi_1840_: bool;
    var phi_1981_: bool;
    var phi_1988_: bool;
    var phi_2041_: bool;

    let _e403 = unnamed_1.cascadeSettings[2u];
    reach_6 = _e403;
    let _e406 = unnamed.drawThin[3u];
    let _e407 = reach_6;
    if (_e406 >= _e407) {
        return 1f;
    }
    let _e409 = reach_6;
    let _e411 = (NO_CONTACT_SHADOWS || (_e409 <= 0f));
    phi_1786_ = _e411;
    if !(_e411) {
        let _e415 = unnamed.drawLayers[1u];
        phi_1786_ = (_e415 > 0.5f);
    }
    let _e418 = phi_1786_;
    phi_1794_ = _e418;
    if !(_e418) {
        let _e420 = (*n_23);
        let _e421 = (*l_10);
        phi_1794_ = (dot(_e420, _e421) <= 0f);
    }
    let _e425 = phi_1794_;
    if _e425 {
        return 1f;
    }
    let _e426 = textureDimensions(sceneDepthTexture, 0i);
    size_7 = vec2<f32>(vec2<i32>(_e426));
    let _e430 = unnamed_1.cameraViewProjection;
    let _e431 = (*p_16);
    origin_3 = (_e430 * vec4<f32>(_e431.x, _e431.y, _e431.z, 1f));
    let _e438 = unnamed_1.cameraViewProjection;
    let _e439 = (*l_10);
    let _e440 = reach_6;
    let _e441 = (_e439 * _e440);
    delta_1 = (_e438 * vec4<f32>(_e441.x, _e441.y, _e441.z, 0f));
    let _e447 = origin_3;
    let _e448 = delta_1;
    end = (_e447 + _e448);
    let _e451 = origin_3[3u];
    let _e452 = (_e451 <= 0f);
    phi_1840_ = _e452;
    if !(_e452) {
        let _e455 = end[3u];
        phi_1840_ = (_e455 <= 0f);
    }
    let _e458 = phi_1840_;
    if _e458 {
        return 1f;
    }
    let _e459 = origin_3;
    let _e462 = origin_3[3u];
    screen = (_e459.xy / vec2(_e462));
    let _e465 = end;
    let _e468 = end[3u];
    let _e471 = screen;
    let _e473 = size_7;
    pixels = length((((_e465.xy / vec2(_e468)) - _e471) * (_e473 * 0.5f)));
    let _e477 = pixels;
    if (_e477 <= 1f) {
        return 1f;
    }
    let _e479 = pixels;
    weight_2 = smoothstep(1f, 4f, _e479);
    let _e481 = (*dpdx_5);
    let _e482 = (*dpdy_5);
    plane_12 = cross(_e481, _e482);
    let _e484 = plane_12;
    let _e485 = plane_12;
    area_3 = dot(_e484, _e485);
    let _e487 = area_3;
    if (_e487 > 0.00000000000000000001f) {
        let _e489 = plane_12;
        let _e490 = area_3;
        local_69 = (_e489 * inverseSqrt(_e490));
    } else {
        let _e493 = (*n_23);
        local_69 = _e493;
    }
    let _e494 = local_69;
    plane_12 = _e494;
    let _e495 = plane_12;
    let _e496 = (*l_10);
    if (dot(_e495, _e496) < 0f) {
        let _e499 = plane_12;
        plane_12 = -(_e499);
    }
    let _e501 = reach_6;
    let _e503 = (*dpdx_5);
    let _e505 = (*dpdy_5);
    clearance = max((0.01f * _e501), (0.1f * min(length(_e503), length(_e505))));
    let _e510 = origin_3;
    let _e512 = unnamed_1.cameraViewProjection;
    let _e513 = plane_12;
    let _e514 = reach_6;
    let _e516 = (_e513 * (0.02f * _e514));
    start_3 = (_e510 + (_e512 * vec4<f32>(_e516.x, _e516.y, _e516.z, 0f)));
    k_6 = 1i;
    loop {
        let _e523 = k_6;
        if (_e523 <= 8i) {
            let _e525 = k_6;
            t_3 = (f32(_e525) / 8f);
            let _e528 = t_3;
            let _e529 = reach_6;
            let _e533 = unnamed.drawThin[3u];
            if ((_e528 * _e529) <= _e533) {
                continue;
            }
            let _e535 = start_3;
            let _e536 = delta_1;
            let _e537 = t_3;
            clip_4 = (_e535 + (_e536 * _e537));
            let _e541 = clip_4[3u];
            if (_e541 <= 0f) {
                break;
            }
            let _e543 = clip_4;
            let _e546 = clip_4[3u];
            ndc_6 = (_e543.xyz / vec3(_e546));
            let _e549 = ndc_6;
            let _e553 = any((abs(_e549.xy) > vec2<f32>(1f, 1f)));
            phi_1981_ = _e553;
            if !(_e553) {
                let _e556 = ndc_6[2u];
                phi_1981_ = (_e556 < 0f);
            }
            let _e559 = phi_1981_;
            phi_1988_ = _e559;
            if !(_e559) {
                let _e562 = ndc_6[2u];
                phi_1988_ = (_e562 > 1f);
            }
            let _e565 = phi_1988_;
            if _e565 {
                break;
            }
            let _e566 = ndc_6;
            let _e571 = size_7;
            let _e573 = size_7;
            let _e580 = size_7;
            uv_11 = ((floor(clamp((((_e566.xy * 0.5f) + vec2(0.5f)) * _e571), vec2<f32>(0f, 0f), (_e573 - vec2(1f)))) + vec2(0.5f)) / _e580);
            let _e582 = uv_11;
            center_3 = ((_e582 * 2f) - vec2(1f));
            let _e587 = uv_11[1u];
            uv_11[1u] = (1f - _e587);
            let _e590 = uv_11;
            let _e591 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e590, 0f);
            d_26 = _e591.x;
            let _e593 = d_26;
            let _e595 = ndc_6[2u];
            if (_e593 <= _e595) {
                continue;
            }
            let _e599 = unnamed.drawLayers[3u];
            let _e600 = (_e599 > 0.5f);
            phi_2041_ = _e600;
            if _e600 {
                let _e601 = d_26;
                phi_2041_ = ((bitcast<u32>(_e601) & 1u) != 0u);
            }
            let _e606 = phi_2041_;
            if _e606 {
                continue;
            }
            let _e607 = uv_11;
            let _e608 = size_7;
            let _e610 = gl_FragCoord_1;
            offset_14 = ((_e607 * _e608) - _e610.xy);
            let _e613 = cardDepth_u0028_();
            let _e614 = (*depthSlope_2);
            let _e615 = offset_14;
            expected = (_e613 + dot(_e614, _e615));
            let _e618 = d_26;
            let _e619 = expected;
            let _e622 = cardDepth_u0028_();
            let _e626 = offset_14[0u];
            let _e630 = offset_14[1u];
            if (abs((_e618 - _e619)) <= ((0.0000001f + (0.000002f * _e622)) * ((1f + abs(_e626)) + abs(_e630)))) {
                continue;
            }
            let _e636 = unnamed_1.cameraInverse;
            let _e637 = center_3;
            let _e638 = d_26;
            hit_3 = (_e636 * vec4<f32>(_e637.x, _e637.y, _e638, 1f));
            let _e644 = hit_3[3u];
            let _e645 = hit_3;
            let _e648 = (_e645.xyz / vec3(_e644));
            hit_3[0u] = _e648.x;
            hit_3[1u] = _e648.y;
            hit_3[2u] = _e648.z;
            let _e655 = hit_3;
            let _e657 = (*p_16);
            let _e659 = plane_12;
            let _e661 = clearance;
            if (dot((_e655.xyz - _e657), _e659) <= _e661) {
                continue;
            }
            let _e663 = (*p_16);
            let _e664 = plane_12;
            let _e666 = (*l_10);
            let _e667 = t_3;
            let _e670 = reach_6;
            q_16 = (_e663 + (((_e664 * 0.02f) + (_e666 * _e667)) * _e670));
            let _e674 = unnamed.camera;
            let _e676 = q_16;
            let _e679 = unnamed.camera;
            let _e681 = hit_3;
            gap_5 = (distance(_e674.xyz, _e676) - distance(_e679.xyz, _e681.xyz));
            let _e685 = gap_5;
            let _e686 = reach_6;
            let _e689 = gap_5;
            let _e690 = reach_6;
            if ((_e685 > (0.01f * _e686)) && (_e689 < _e690)) {
                let _e693 = k_6;
                let _e697 = weight_2;
                return mix(1f, (f32((_e693 - 1i)) / 8f), _e697);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e699 = k_6;
            k_6 = (_e699 + 1i);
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
