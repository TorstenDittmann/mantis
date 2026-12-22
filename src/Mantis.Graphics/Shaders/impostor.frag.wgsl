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
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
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

    let _e315 = screenPosition[3u];
    reach = _e315;
    let _e316 = reach;
    if (_e316 <= 0f) {
        return 1f;
    }
    let _e318 = screenPosition;
    let _e321 = screenPosition[2u];
    ndc = (_e318.xy / vec2(_e321));
    let _e324 = ndc;
    uv = ((_e324 * 0.5f) + vec2(0.5f));
    let _e329 = uv[1u];
    uv[1u] = (1f - _e329);
    let _e332 = uv;
    let _e333 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e332, 0f);
    d = _e333.x;
    let _e335 = d;
    if (_e335 >= 0.9999998f) {
        return 1f;
    }
    let _e338 = unnamed.cameraInverse;
    let _e339 = ndc;
    let _e340 = d;
    hit = (_e338 * vec4<f32>(_e339.x, _e339.y, _e340, 1f));
    let _e346 = hit[3u];
    let _e347 = hit;
    let _e350 = (_e347.xyz / vec3(_e346));
    hit[0u] = _e350.x;
    hit[1u] = _e350.y;
    hit[2u] = _e350.z;
    let _e357 = hit;
    let _e359 = world;
    behind = (_e357.xyz - _e359);
    let _e361 = behind;
    let _e362 = world;
    let _e364 = unnamed_1.camera;
    if (dot(_e361, (_e362 - _e364.xyz)) > 0f) {
        let _e369 = behind;
        local = length(_e369);
    } else {
        local = 0f;
    }
    let _e371 = local;
    gap = _e371;
    let _e372 = reach;
    let _e373 = gap;
    return smoothstep(0f, _e372, _e373);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e307 = surfaceMode[3u];
    return i32(_e307);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e307 = (*c);
    (*c) = clamp(_e307, vec3(0f), vec3(1f));
    let _e311 = (*c);
    let _e316 = (*c);
    let _e318 = (*c);
    return select(((pow(_e311, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e316 * 12.92f), (_e318 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e307 = (*c_1);
    let _e313 = (*c_1);
    let _e316 = (*c_1);
    return select(pow(((_e307 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e313 / vec3(12.92f)), (_e316 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e309 = unnamed.hazeColors[1i];
    let _e311 = (*light);
    let _e314 = (*light);
    return (_e309.xyz * ((0.42f * pow(_e311, 38f)) + (0.29f * pow(_e314, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e310 = unnamed_1.sun;
    let _e313 = unnamed_1.sun;
    if (dot(_e310.xyz, _e313.xyz) > 0.00000000000000000001f) {
        let _e317 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e317, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e321 = local_1;
    away = _e321;
    let _e323 = unnamed_1.fog;
    let _e327 = unnamed.hazeColors[0i];
    let _e329 = away;
    return mix(_e323.xyz, _e327.xyz, vec3(_e329));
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

    let _e317 = unnamed_1.fog[3u];
    if (_e317 <= 0f) {
        let _e319 = (*c_2);
        return _e319;
    }
    let _e320 = world;
    let _e322 = unnamed_1.camera;
    path = (_e320 - _e322.xyz);
    let _e325 = path;
    dist = length(_e325);
    let _e327 = path;
    let _e328 = dist;
    let _e333 = unnamed_1.sun;
    light_2 = max(0f, dot((_e327 / vec3(max(_e328, 0.001f))), _e333.xyz));
    let _e339 = unnamed_1.fog[3u];
    let _e341 = dist;
    let _e346 = world[1u];
    air = (1f - exp(((-(_e339) * max(0f, (_e341 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e346 * 0.05f)), 0f, 1f))))));
    let _e355 = light_2;
    param = _e355;
    let _e356 = hazeColor_u0028_f1_u003b((&param));
    let _e357 = light_2;
    param_1 = _e357;
    let _e358 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e356 + _e358);
    let _e360 = (*c_2);
    let _e361 = airColor;
    param_2 = _e361;
    let _e362 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e363 = air;
    return mix(_e360, _e362, vec3(_e363));
}

fn debugDraw_u0028_() -> i32 {
    let _e307 = surfaceMode[2u];
    return i32(_e307);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e320 = (*view);
    if (_e320 == 1i) {
        let _e322 = (*base);
        param_3 = _e322;
        let _e323 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_3 = _e323;
    } else {
        let _e324 = (*view);
        if (_e324 == 2i) {
            let _e326 = (*n);
            c_3 = clamp(((_e326 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e333 = (*view);
            if (_e333 == 3i) {
                let _e335 = (*roughness);
                c_3 = vec3(_e335);
            } else {
                let _e337 = (*view);
                if (_e337 == 4i) {
                    let _e339 = world;
                    let _e341 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e339, _e341.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e350 = (*view);
                    if (_e350 == 5i) {
                        let _e352 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e352 + 1i)) * 10368889u) & 16777215u);
                        let _e357 = id;
                        let _e361 = id;
                        let _e366 = id;
                        c_3 = (vec3<f32>(f32((_e357 >> u32(16i))), f32(((_e361 >> u32(8i)) & 255u)), f32((_e366 & 255u))) / vec3(255f));
                    } else {
                        let _e372 = (*view);
                        if (_e372 == 6i) {
                            let _e374 = (*direct);
                            param_4 = _e374;
                            let _e375 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_3 = _e375;
                        } else {
                            let _e376 = (*view);
                            if (_e376 == 7i) {
                                let _e378 = (*indirect);
                                param_5 = _e378;
                                let _e379 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_3 = _e379;
                            } else {
                                let _e380 = (*view);
                                if (_e380 == 8i) {
                                    let _e382 = (*reflection);
                                    param_6 = _e382;
                                    let _e383 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_3 = _e383;
                                } else {
                                    let _e384 = (*view);
                                    if (_e384 == 9i) {
                                        let _e386 = (*shadow);
                                        c_3 = vec3(_e386);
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
    let _e388 = c_3;
    return vec4<f32>(_e388.x, _e388.y, _e388.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e312 = unnamed.rainMap[2i][1u];
    side = i32(_e312);
    let _e314 = side;
    let _e316 = (*at);
    (*at) = (_e316 & vec2((_e314 - 1i)));
    let _e319 = (*layer);
    let _e320 = side;
    let _e326 = (*at)[0u];
    let _e331 = (*at)[1u];
    let _e333 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e319 * (_e320 >> u32(2i)))) + (_e326 >> u32(2i))), _e331), 0i);
    let _e335 = (*at)[0u];
    let _e336 = (_e335 & 3i);
    return select(select(select(_e333[0i], _e333[1i], (1i == _e336)), _e333[2i], (2i == _e336)), _e333[3i], (3i == _e336));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, layer_1: ptr<function, i32>) -> f32 {
    var local_2: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var above: vec4<f32>;
    var param_7: vec2<i32>;
    var param_8: i32;
    var param_9: vec2<i32>;
    var param_10: i32;
    var param_11: vec2<i32>;
    var param_12: i32;
    var param_13: vec2<i32>;
    var param_14: i32;
    var covered: vec4<f32>;
    var phi_2312_: bool;

    let _e327 = (*layer_1);
    if (_e327 == 0i) {
        let _e332 = unnamed.rainMap[2i][2u];
        local_2 = _e332;
    } else {
        let _e336 = unnamed.rainMap[2i][3u];
        local_2 = _e336;
    }
    let _e337 = local_2;
    if (_e337 < 0.5f) {
        return 0f;
    }
    let _e339 = (*layer_1);
    let _e342 = unnamed.rainMap[_e339];
    window = _e342;
    let _e343 = (*p);
    let _e345 = window;
    let _e348 = (*p)[1u];
    let _e354 = unnamed.rainMap[2i][0u];
    let _e357 = (*n_1);
    at_1 = ((((_e343.xz + (_e345.zw * _e348)) / vec2(_e354)) + (_e357.xz * 1.5f)) - vec2(0.5f));
    let _e364 = (*p)[1u];
    let _e368 = unnamed.rainMap[2i][0u];
    let _e371 = (*n_1)[1u];
    height = (_e364 + ((1.5f * _e368) * _e371));
    let _e374 = at_1;
    first = floor(_e374);
    let _e376 = first;
    let _e377 = window;
    inside = (_e376 - _e377.xy);
    let _e380 = inside;
    let _e382 = any((_e380 < vec2<f32>(0f, 0f)));
    phi_2312_ = _e382;
    if !(_e382) {
        let _e384 = inside;
        let _e388 = unnamed.rainMap[2i][1u];
        phi_2312_ = any((_e384 >= vec2((_e388 - 1f))));
    }
    let _e394 = phi_2312_;
    if _e394 {
        return 0f;
    }
    let _e395 = first;
    texel = vec2<i32>(_e395);
    let _e397 = at_1;
    let _e398 = first;
    f = (_e397 - _e398);
    let _e400 = texel;
    param_7 = _e400;
    let _e401 = (*layer_1);
    param_8 = _e401;
    let _e402 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_7), (&param_8));
    let _e403 = texel;
    param_9 = (_e403 + vec2<i32>(1i, 0i));
    let _e405 = (*layer_1);
    param_10 = _e405;
    let _e406 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_9), (&param_10));
    let _e407 = texel;
    param_11 = (_e407 + vec2<i32>(0i, 1i));
    let _e409 = (*layer_1);
    param_12 = _e409;
    let _e410 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_11), (&param_12));
    let _e411 = texel;
    param_13 = (_e411 + vec2<i32>(1i, 1i));
    let _e413 = (*layer_1);
    param_14 = _e413;
    let _e414 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_13), (&param_14));
    above = vec4<f32>(_e402, _e406, _e410, _e414);
    let _e416 = above;
    let _e417 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e416 > vec4(_e417)));
    let _e422 = covered[0u];
    let _e424 = covered[1u];
    let _e426 = f[0u];
    let _e429 = covered[2u];
    let _e431 = covered[3u];
    let _e433 = f[0u];
    let _e436 = f[1u];
    return mix(mix(_e422, _e424, _e426), mix(_e429, _e431, _e433), _e436);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e310 = (*v);
    let _e311 = (*v);
    length2_ = dot(_e310, _e311);
    let _e313 = length2_;
    if (_e313 > 0.00000000000000000001f) {
        let _e315 = (*v);
        let _e316 = length2_;
        local_3 = (_e315 * inverseSqrt(_e316));
    } else {
        let _e319 = (*fallback);
        local_3 = _e319;
    }
    let _e320 = local_3;
    return _e320;
}

fn shelterCover_u0028_vf3_u003b(p_1: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e320 = unnamed.weatherData[1i][3u];
    count = i32(_e320);
    let _e324 = unnamed.weatherData[2i];
    let _e329 = unnamed.weatherData[3i][3u];
    slant = (_e324.xy / vec2(max(_e329, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e333 = i;
        if (_e333 < 8i) {
            let _e335 = i;
            let _e336 = count;
            if (_e335 >= _e336) {
                break;
            }
            let _e338 = i;
            let _e343 = unnamed.weatherData[(4i + (2i * _e338))];
            lo = _e343.xyz;
            let _e345 = i;
            let _e350 = unnamed.weatherData[(5i + (2i * _e345))];
            hi = _e350.xyz;
            let _e353 = lo[1u];
            let _e355 = (*p_1)[1u];
            h = (_e353 - _e355);
            let _e357 = h;
            if (_e357 < 0f) {
                continue;
            }
            let _e359 = (*p_1);
            let _e361 = slant;
            let _e362 = h;
            q = (_e359.xz - (_e361 * _e362));
            let _e366 = q[0u];
            let _e368 = lo[0u];
            let _e371 = hi[0u];
            let _e373 = q[0u];
            let _e377 = q[1u];
            let _e379 = lo[2u];
            let _e382 = hi[2u];
            let _e384 = q[1u];
            inside_1 = min(min((_e366 - _e368), (_e371 - _e373)), min((_e377 - _e379), (_e382 - _e384)));
            let _e388 = h;
            edge = (0.08f + (0.03f * _e388));
            let _e391 = cover;
            let _e392 = edge;
            let _e394 = edge;
            let _e395 = inside_1;
            cover = max(_e391, smoothstep(-(_e392), _e394, _e395));
            continue;
        } else {
            break;
        }
        continuing {
            let _e398 = i;
            i = (_e398 + 1i);
        }
    }
    let _e400 = cover;
    return _e400;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_1: f32;
    var param_15: vec3<f32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var param_18: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: i32;
    var open: f32;

    let _e322 = unnamed.weatherData[1i][2u];
    flash = _e322;
    let _e323 = flash;
    if (NO_WEATHER || (_e323 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e326 = world;
    param_15 = _e326;
    let _e327 = shelterCover_u0028_vf3_u003b((&param_15));
    let _e328 = surfaceNormal;
    param_16 = _e328;
    param_17 = vec3<f32>(0f, 1f, 0f);
    let _e329 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_16), (&param_17));
    let _e330 = world;
    param_18 = _e330;
    param_19 = _e329;
    param_20 = 0i;
    let _e331 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_18), (&param_19), (&param_20));
    cover_1 = max(_e327, _e331);
    let _e333 = cover_1;
    open = (1f - (0.75f * _e333));
    let _e336 = flash;
    let _e337 = open;
    let _e341 = unnamed.weatherData[3i];
    let _e344 = (*base_1);
    let _e346 = (*metallic);
    let _e349 = (*ao);
    let _e352 = (*n_2)[1u];
    return (((((_e341.xyz * (_e336 * _e337)) * _e344) * (1f - _e346)) * _e349) * (0.35f + (0.65f * max(_e352, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e308 = (*uv_1);
    let _e309 = (*pitch);
    let _e314 = (*pitch);
    return ((vec2(1f) + (_e308 * (_e309 - 2f))) / vec2(_e314));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2846_: bool;

    let _e308 = (*ray);
    a = abs(_e308);
    let _e311 = a[0u];
    let _e313 = a[1u];
    let _e314 = (_e311 >= _e313);
    phi_2846_ = _e314;
    if _e314 {
        let _e316 = a[0u];
        let _e318 = a[2u];
        phi_2846_ = (_e316 >= _e318);
    }
    let _e321 = phi_2846_;
    if _e321 {
        let _e323 = (*ray)[0u];
        return select(1i, 0i, (_e323 >= 0f));
    }
    let _e327 = a[1u];
    let _e329 = a[2u];
    if (_e327 >= _e329) {
        let _e332 = (*ray)[1u];
        return select(3i, 2i, (_e332 >= 0f));
    }
    let _e336 = (*ray)[2u];
    return select(5i, 4i, (_e336 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_21: vec3<f32>;
    var st: vec2<f32>;
    var local_4: f32;
    var local_5: f32;
    var local_6: f32;
    var param_22: vec2<f32>;
    var param_23: f32;

    let _e316 = (*d_1);
    param_21 = _e316;
    let _e317 = pointFace_u0028_vf3_u003b((&param_21));
    face = _e317;
    let _e318 = face;
    if (_e318 < 2i) {
        let _e320 = face;
        if (_e320 == 0i) {
            let _e323 = (*d_1)[2u];
            local_4 = -(_e323);
        } else {
            let _e326 = (*d_1)[2u];
            local_4 = _e326;
        }
        let _e327 = local_4;
        let _e329 = (*d_1)[1u];
        let _e333 = (*d_1)[0u];
        st = (vec2<f32>(_e327, -(_e329)) / vec2(abs(_e333)));
    } else {
        let _e337 = face;
        if (_e337 < 4i) {
            let _e340 = (*d_1)[0u];
            let _e341 = face;
            if (_e341 == 2i) {
                let _e344 = (*d_1)[2u];
                local_5 = _e344;
            } else {
                let _e346 = (*d_1)[2u];
                local_5 = -(_e346);
            }
            let _e348 = local_5;
            let _e351 = (*d_1)[1u];
            st = (vec2<f32>(_e340, _e348) / vec2(abs(_e351)));
        } else {
            let _e355 = face;
            if (_e355 == 4i) {
                let _e358 = (*d_1)[0u];
                local_6 = _e358;
            } else {
                let _e360 = (*d_1)[0u];
                local_6 = -(_e360);
            }
            let _e362 = local_6;
            let _e364 = (*d_1)[1u];
            let _e368 = (*d_1)[2u];
            st = (vec2<f32>(_e362, -(_e364)) / vec2(abs(_e368)));
        }
    }
    let _e372 = face;
    let _e375 = st;
    param_22 = ((_e375 * 0.5f) + vec2(0.5f));
    let _e379 = (*pitch_1);
    param_23 = _e379;
    let _e380 = innerTile_u0028_vf2_u003b_f1_u003b((&param_22), (&param_23));
    return (vec2<f32>(f32(_e372), 0f) + _e380);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_24: vec3<f32>;
    var param_25: f32;

    let _e315 = unnamed.localLights[0i][2u];
    c_4 = _e315;
    let _e319 = unnamed.localLights[0i][3u];
    s = _e319;
    let _e320 = c_4;
    let _e322 = (*direction)[0u];
    let _e324 = s;
    let _e326 = (*direction)[2u];
    let _e330 = (*direction)[1u];
    let _e331 = s;
    let _e333 = (*direction)[0u];
    let _e335 = c_4;
    let _e337 = (*direction)[2u];
    param_24 = vec3<f32>(((_e320 * _e322) - (_e324 * _e326)), _e330, ((_e331 * _e333) + (_e335 * _e337)));
    let _e341 = (*pitch_2);
    param_25 = _e341;
    let _e342 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_24), (&param_25));
    return _e342;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e309 = (*face_1);
    let _e310 = (*layer_2);
    let _e315 = (*grid);
    let _e317 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e309 + vec2<f32>(0f, (6f + (8f * _e310)))) / _e315), 0f);
    return _e317.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e313 = (*roughness_1);
    row = (_e313 * 5f);
    let _e315 = (*face_2);
    let _e316 = row;
    let _e318 = (*layer_3);
    lo_1 = (_e315 + vec2<f32>(0f, (floor(_e316) + (8f * _e318))));
    let _e323 = (*face_2);
    let _e324 = row;
    let _e326 = (*layer_3);
    hi_1 = (_e323 + vec2<f32>(0f, (ceil(_e324) + (8f * _e326))));
    let _e331 = lo_1;
    let _e332 = (*grid_1);
    let _e334 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e331 / _e332), 0f);
    let _e336 = hi_1;
    let _e337 = (*grid_1);
    let _e339 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e336 / _e337), 0f);
    let _e341 = row;
    return mix(_e334.xyz, _e339.xyz, vec3(fract(_e341)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e316 = (*i_1);
    let _e321 = unnamed.reflectionData[(4i + (2i * _e316))];
    center = _e321.xyz;
    let _e323 = (*i_1);
    let _e328 = unnamed.reflectionData[(5i + (2i * _e323))];
    extents = _e328.xyz;
    let _e330 = center;
    let _e331 = extents;
    let _e333 = (*p_2);
    low = ((_e330 - _e331) - _e333);
    let _e335 = center;
    let _e336 = extents;
    let _e338 = (*p_2);
    high = ((_e335 + _e336) - _e338);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e340 = axis;
        if (_e340 < 3i) {
            let _e342 = axis;
            let _e344 = (*r)[_e342];
            if (abs(_e344) >= 0.000001f) {
                let _e347 = t;
                let _e348 = axis;
                let _e350 = low[_e348];
                let _e351 = axis;
                let _e353 = (*r)[_e351];
                let _e355 = axis;
                let _e357 = high[_e355];
                let _e358 = axis;
                let _e360 = (*r)[_e358];
                t = min(_e347, max((_e350 / _e353), (_e357 / _e360)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e364 = axis;
            axis = (_e364 + 1i);
        }
    }
    let _e366 = t;
    if (_e366 < 100000000000000000000000000000f) {
        let _e368 = (*p_2);
        let _e369 = (*r);
        let _e370 = t;
        let _e374 = center;
        local_7 = ((_e368 + (_e369 * max(_e370, 0f))) - _e374);
    } else {
        let _e376 = (*r);
        local_7 = _e376;
    }
    let _e377 = local_7;
    return _e377;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e313 = (*i_2);
    let _e318 = unnamed.reflectionData[(4i + (2i * _e313))];
    shape = _e318;
    let _e319 = (*i_2);
    let _e324 = unnamed.reflectionData[(5i + (2i * _e319))];
    size = _e324;
    let _e325 = size;
    let _e327 = (*p_3);
    let _e328 = shape;
    inside_2 = (_e325.xyz - abs((_e327 - _e328.xyz)));
    let _e334 = inside_2[0u];
    let _e336 = inside_2[1u];
    let _e338 = inside_2[2u];
    margin = min(_e334, min(_e336, _e338));
    let _e341 = margin;
    if (_e341 <= 0f) {
        return 0f;
    }
    let _e344 = shape[3u];
    if (_e344 > 0f) {
        let _e346 = margin;
        let _e348 = shape[3u];
        local_8 = min((_e346 / _e348), 1f);
    } else {
        local_8 = 1f;
    }
    let _e351 = local_8;
    return _e351;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e310 = unnamed.bakedLight[0i];
    let _e313 = (*x);
    let _e314 = (*y);
    let _e317 = textureLoad(environmentMapTexture, (vec2<i32>(_e310.xy) + vec2<i32>(_e313, _e314)), 0i);
    return _e317;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e309 = (*d_2);
    a_1 = abs(_e309);
    let _e311 = (*d_2);
    let _e314 = a_1[0u];
    let _e316 = a_1[1u];
    let _e319 = a_1[2u];
    p_4 = (_e311.xy / vec2(((_e314 + _e316) + _e319)));
    let _e324 = (*d_2)[2u];
    if (_e324 < 0f) {
        let _e326 = p_4;
        let _e332 = p_4[0u];
        let _e336 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e326.yx)) * vec2<f32>(select(-1f, 1f, (_e332 >= 0f)), select(-1f, 1f, (_e336 >= 0f))));
    }
    let _e341 = p_4;
    return ((_e341 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_3: ptr<function, vec3<f32>>, v_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_1: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_3: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns: i32;
    var across: vec4<f32>;
    var light_3: vec3<f32>;
    var total: f32;
    var i_3: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight: f32;
    var at_2: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_31: i32;
    var param_32: i32;
    var param_33: i32;
    var param_34: i32;
    var param_35: i32;
    var param_36: i32;
    var param_37: i32;
    var param_38: i32;

    let _e354 = unnamed.bakedLight[3i];
    count_1 = vec3<i32>(_e354.xyz);
    let _e358 = count_1[0u];
    if (_e358 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e362 = unnamed.bakedLight[2i];
    spacing = _e362.xyz;
    let _e364 = count_1;
    last = vec3<f32>((_e364 - vec3(1i)));
    let _e368 = world;
    let _e371 = unnamed.bakedLight[1i];
    let _e374 = spacing;
    cell = ((_e368 - _e371.xyz) / _e374);
    let _e376 = cell;
    let _e378 = cell;
    let _e379 = last;
    beyond = max(max(-(_e376), (_e378 - _e379)), vec3<f32>(0f, 0f, 0f));
    let _e384 = beyond[0u];
    let _e386 = beyond[1u];
    let _e388 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e384, max(_e386, _e388)))), 1f);
    let _e394 = inside_3;
    if (_e394 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e397 = spacing[0u];
    let _e399 = spacing[1u];
    let _e401 = spacing[2u];
    nearest = min(_e397, min(_e399, _e401));
    let _e404 = world;
    let _e405 = (*n_3);
    let _e407 = (*v_1);
    let _e411 = nearest;
    from_ = (_e404 + ((((_e405 * 0.6f) + (_e407 * 0.4f)) * 0.25f) * _e411));
    let _e414 = cell;
    let _e416 = last;
    low_1 = vec3<i32>(clamp(floor(_e414), vec3<f32>(0f, 0f, 0f), _e416));
    let _e419 = cell;
    let _e420 = low_1;
    part = clamp((_e419 - vec3<f32>(_e420)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e427 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e427) / 8i);
    let _e430 = (*n_3);
    across = vec4<f32>(1f, _e430.x, _e430.y, _e430.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e435 = i_3;
        if (_e435 < 8i) {
            let _e437 = i_3;
            let _e439 = i_3;
            let _e443 = i_3;
            corner = vec3<i32>((_e437 & 1i), ((_e439 >> u32(1i)) & 1i), (_e443 >> u32(2i)));
            let _e447 = part;
            let _e450 = part;
            let _e451 = corner;
            share = mix((vec3(1f) - _e447), _e450, vec3<f32>(_e451));
            let _e455 = share[0u];
            let _e457 = share[1u];
            let _e460 = share[2u];
            weight = ((_e455 * _e457) * _e460);
            let _e462 = weight;
            if (_e462 < 0.0001f) {
                continue;
            }
            let _e464 = low_1;
            let _e465 = corner;
            let _e467 = count_1;
            at_2 = min((_e464 + _e465), (_e467 - vec3(1i)));
            let _e472 = at_2[2u];
            let _e474 = count_1[1u];
            let _e477 = at_2[1u];
            let _e480 = count_1[0u];
            let _e483 = at_2[0u];
            index = ((((_e472 * _e474) + _e477) * _e480) + _e483);
            let _e485 = index;
            let _e486 = columns;
            x_1 = ((_e485 - (i32(floor((f32(_e485) / f32(_e486)))) * _e486)) * 8i);
            let _e498 = unnamed.bakedLight[1i][3u];
            let _e500 = index;
            let _e501 = columns;
            y_1 = (i32(_e498) + ((_e500 / _e501) * 9i));
            let _e507 = unnamed.bakedLight[1i];
            let _e509 = at_2;
            let _e511 = spacing;
            probe = (_e507.xyz + (vec3<f32>(_e509) * _e511));
            let _e514 = probe;
            let _e515 = world;
            param_26 = (_e514 - _e515);
            let _e517 = (*n_3);
            param_27 = _e517;
            let _e518 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
            let _e519 = (*n_3);
            facing = ((0.5f * dot(_e518, _e519)) + 0.5f);
            let _e523 = facing;
            let _e524 = facing;
            let _e527 = weight;
            weight = (_e527 * ((_e523 * _e524) + 0.05f));
            let _e529 = from_;
            let _e530 = probe;
            away_1 = (_e529 - _e530);
            let _e532 = away_1;
            range = length(_e532);
            let _e534 = x_1;
            let _e536 = y_1;
            let _e542 = away_1;
            param_28 = _e542;
            let _e543 = (*n_3);
            param_29 = _e543;
            let _e544 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_28), (&param_29));
            param_30 = _e544;
            let _e545 = octahedral_u0028_vf3_u003b((&param_30));
            tile = ((vec2<f32>(f32(_e534), f32((_e536 + 1i))) + vec2(1f)) + (_e545 * 6f));
            let _e550 = unnamed.bakedLight[0i];
            let _e552 = tile;
            let _e554 = textureDimensions(environmentMapTexture, 0i);
            let _e558 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e550.xy + _e552) / vec2<f32>(vec2<i32>(_e554))), 0f);
            moments = _e558.xy;
            let _e560 = range;
            let _e562 = moments[0u];
            if (_e560 > _e562) {
                let _e565 = moments[1u];
                let _e567 = moments[0u];
                let _e569 = moments[0u];
                variance = abs((_e565 - (_e567 * _e569)));
                let _e573 = range;
                let _e575 = moments[0u];
                past = (_e573 - _e575);
                let _e577 = variance;
                let _e578 = variance;
                let _e579 = past;
                let _e580 = past;
                seen = (_e577 / max((_e578 + (_e579 * _e580)), 0.00000001f));
                let _e585 = seen;
                let _e586 = seen;
                let _e588 = seen;
                let _e591 = weight;
                weight = (_e591 * max(((_e585 * _e586) * _e588), 0.0001f));
            }
            let _e593 = x_1;
            param_31 = (_e593 + 3i);
            let _e595 = y_1;
            param_32 = _e595;
            let _e596 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_31), (&param_32));
            if (_e596.x < 0.5f) {
                let _e599 = weight;
                weight = (_e599 * 0.001f);
            }
            let _e601 = weight;
            let _e602 = x_1;
            param_33 = _e602;
            let _e603 = y_1;
            param_34 = _e603;
            let _e604 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_33), (&param_34));
            let _e605 = across;
            let _e607 = x_1;
            param_35 = (_e607 + 1i);
            let _e609 = y_1;
            param_36 = _e609;
            let _e610 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_35), (&param_36));
            let _e611 = across;
            let _e613 = x_1;
            param_37 = (_e613 + 2i);
            let _e615 = y_1;
            param_38 = _e615;
            let _e616 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_37), (&param_38));
            let _e617 = across;
            let _e622 = light_3;
            light_3 = (_e622 + (max(vec3<f32>(dot(_e604, _e605), dot(_e610, _e611), dot(_e616, _e617)), vec3<f32>(0f, 0f, 0f)) * _e601));
            let _e624 = weight;
            let _e625 = total;
            total = (_e625 + _e624);
            continue;
        } else {
            break;
        }
        continuing {
            let _e627 = i_3;
            i_3 = (_e627 + 1i);
        }
    }
    let _e629 = light_3;
    let _e630 = total;
    let _e633 = (_e629 / vec3(max(_e630, 0.000000000001f)));
    let _e634 = inside_3;
    return vec4<f32>(_e633.x, _e633.y, _e633.z, _e634);
}

fn lightmapLight_u0028_vf3_u003b(n_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_39: i32;
    var param_40: i32;
    var at_3: vec2<f32>;
    var size_1: vec2<f32>;
    var light_4: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    chart = 0i;
    let _e322 = unnamed.bakedLight[0i][2u];
    width = i32(_e322);
    let _e324 = chart;
    let _e325 = width;
    let _e336 = unnamed.bakedLight[2i][3u];
    let _e338 = chart;
    let _e339 = width;
    param_39 = (_e324 - (i32(floor((f32(_e324) / f32(_e325)))) * _e325));
    param_40 = (i32(_e336) + (_e338 / _e339));
    let _e342 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_39), (&param_40));
    place = _e342;
    let _e345 = unnamed.bakedLight[0i];
    let _e347 = place;
    let _e352 = place;
    at_3 = (((_e345.xy + _e347.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e352.zw - vec2(1f))));
    let _e358 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e358));
    let _e361 = at_3;
    let _e362 = size_1;
    let _e364 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e361 / _e362), 0f);
    light_4 = _e364.xyz;
    let _e366 = at_3;
    let _e370 = unnamed.bakedLight[0i][3u];
    let _e373 = size_1;
    let _e375 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e366 + vec2<f32>(0f, _e370)) / _e373), 0f);
    from_1 = _e375.xyz;
    let _e377 = from_1;
    let _e378 = surfaceNormal;
    param_41 = _e378;
    let _e379 = (*n_4);
    param_42 = _e379;
    let _e380 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_41), (&param_42));
    flatLight = (1f + max(dot(_e377, _e380), 0f));
    let _e384 = light_4;
    let _e385 = from_1;
    let _e386 = (*n_4);
    let _e389 = flatLight;
    return (_e384 * clamp(((1f + dot(_e385, _e386)) / _e389), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var phi_5102_: bool;

    phi_5102_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e316 = unnamed.bakedLight[0i][2u];
        phi_5102_ = (_e316 < 0.5f);
    }
    let _e319 = phi_5102_;
    if _e319 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e322 = unnamed.skyLight[1i];
    let _e323 = _e322.xyz;
    if false {
        let _e328 = (*n_5);
        param_43 = _e328;
        let _e329 = lightmapLight_u0028_vf3_u003b((&param_43));
        local_9 = vec4<f32>(_e329.x, _e329.y, _e329.z, 1f);
    } else {
        let _e334 = (*n_5);
        param_44 = _e334;
        let _e335 = (*v_2);
        param_45 = _e335;
        let _e336 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_44), (&param_45));
        local_9 = _e336;
    }
    let _e337 = local_9;
    return (vec4<f32>(_e323.x, _e323.y, _e323.z, 1f) * _e337);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4591_: bool;

    phi_4591_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e310 = unnamed.reflectionData[3i][0u];
        phi_4591_ = (_e310 < 0.5f);
    }
    let _e313 = phi_4591_;
    if _e313 {
        return 1f;
    }
    let _e314 = gl_FragCoord_1;
    let _e317 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e314.xy), 0i);
    return _e317.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e308 = (*ndc_1);
    uv_2 = ((_e308.xy * 0.5f) + vec2(0.5f));
    let _e314 = uv_2[1u];
    uv_2[1u] = (1f - _e314);
    let _e317 = uv_2;
    return _e317;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var last_1: f32;
    var found: f32;
    var k: i32;
    var f_1: f32;
    var t_1: f32;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_3: f32;
    var param_46: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_47: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_3: vec2<f32>;
    var param_48: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_49: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit: vec2<f32>;
    var c_5: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_50: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3965_: bool;
    var phi_3972_: bool;
    var phi_3980_: bool;
    var phi_3987_: bool;
    var phi_4147_: bool;
    var phi_4168_: bool;

    let _e365 = unnamed.reflectionData[0i];
    settings = _e365;
    let _e368 = unnamed.reflectionData[1i];
    history = _e368;
    phi_3965_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e373 = unnamed.reflectionData[3i][1u];
        phi_3965_ = (_e373 < 0.5f);
    }
    let _e376 = phi_3965_;
    phi_3972_ = _e376;
    if !(_e376) {
        let _e379 = history[2u];
        phi_3972_ = (_e379 < 0.5f);
    }
    let _e382 = phi_3972_;
    phi_3980_ = _e382;
    if !(_e382) {
        let _e384 = (*roughness_2);
        let _e386 = history[0u];
        phi_3980_ = (_e384 >= _e386);
    }
    let _e389 = phi_3980_;
    phi_3987_ = _e389;
    if !(_e389) {
        let _e392 = settings[0u];
        phi_3987_ = (_e392 <= 0f);
    }
    let _e395 = phi_3987_;
    if _e395 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e396 = (*v_3);
    let _e398 = (*n_6);
    r_1 = reflect(-(_e396), _e398);
    let _e401 = history[0u];
    let _e404 = history[0u];
    let _e405 = (*roughness_2);
    let _e408 = r_1;
    let _e409 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e401), _e404, _e405)) * (1f - smoothstep(0.55f, 0.9f, dot(_e408, _e409))));
    let _e414 = fade;
    if (_e414 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e417 = settings[1u];
    reach_1 = _e417;
    let _e419 = settings[3u];
    thickness = _e419;
    let _e421 = settings[2u];
    steps = i32(_e421);
    let _e424 = unnamed_1.camera;
    let _e426 = world;
    eyeDistance = distance(_e424.xyz, _e426);
    let _e428 = world;
    let _e429 = (*n_6);
    let _e430 = eyeDistance;
    start = (_e428 + (_e429 * max(0.01f, (0.002f * _e430))));
    let _e437 = unnamed.reflectionMatrices[0i];
    let _e438 = start;
    origin = (_e437 * vec4<f32>(_e438.x, _e438.y, _e438.z, 1f));
    let _e446 = unnamed.reflectionMatrices[0i];
    let _e447 = r_1;
    along = (_e446 * vec4<f32>(_e447.x, _e447.y, _e447.z, 0f));
    let _e454 = history[1u];
    if (_e454 < 0f) {
        local_10 = 0f;
    } else {
        let _e456 = gl_FragCoord_1;
        let _e459 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e456.xy + vec2((5.588238f * _e459))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e467 = local_10;
    early = _e467;
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e468 = k;
        if (_e468 <= 64i) {
            let _e470 = k;
            let _e471 = steps;
            if (_e470 > _e471) {
                break;
            }
            let _e473 = k;
            let _e475 = early;
            let _e477 = steps;
            f_1 = ((f32(_e473) - _e475) / f32(_e477));
            let _e480 = reach_1;
            let _e481 = f_1;
            let _e483 = f_1;
            t_1 = ((_e480 * _e481) * _e483);
            let _e485 = origin;
            let _e486 = along;
            let _e487 = t_1;
            clip = (_e485 + (_e486 * _e487));
            let _e491 = clip[3u];
            if (_e491 <= 0f) {
                break;
            }
            let _e493 = clip;
            let _e496 = clip[3u];
            ndc_2 = (_e493.xyz / vec3(_e496));
            let _e499 = ndc_2;
            let _e503 = any((abs(_e499.xy) > vec2<f32>(1f, 1f)));
            phi_4147_ = _e503;
            if !(_e503) {
                let _e506 = ndc_2[2u];
                phi_4147_ = (_e506 > 1f);
            }
            let _e509 = phi_4147_;
            if _e509 {
                break;
            }
            let _e510 = ndc_2;
            param_46 = _e510;
            let _e511 = historyUV_u0028_vf3_u003b((&param_46));
            let _e512 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e511, 0f);
            d_3 = _e512.x;
            let _e514 = d_3;
            let _e515 = (_e514 < 0.9999998f);
            phi_4168_ = _e515;
            if _e515 {
                let _e516 = d_3;
                let _e518 = ndc_2[2u];
                phi_4168_ = (_e516 < _e518);
            }
            let _e521 = phi_4168_;
            if _e521 {
                let _e524 = unnamed.reflectionMatrices[1i];
                let _e525 = ndc_2;
                let _e526 = _e525.xy;
                let _e527 = d_3;
                h_1 = (_e524 * vec4<f32>(_e526.x, _e526.y, _e527, 1f));
                let _e533 = unnamed_1.camera;
                let _e535 = start;
                let _e536 = r_1;
                let _e537 = t_1;
                let _e542 = unnamed_1.camera;
                let _e544 = h_1;
                let _e547 = h_1[3u];
                gap_1 = (distance(_e533.xyz, (_e535 + (_e536 * _e537))) - distance(_e542.xyz, (_e544.xyz / vec3(_e547))));
                let _e552 = gap_1;
                let _e553 = thickness;
                let _e554 = t_1;
                let _e555 = last_1;
                if (_e552 < (_e553 + (_e554 - _e555))) {
                    let _e559 = t_1;
                    found = _e559;
                    break;
                }
            }
            let _e560 = t_1;
            last_1 = _e560;
            continue;
        } else {
            break;
        }
        continuing {
            let _e561 = k;
            k = (_e561 + 1i);
        }
    }
    let _e563 = found;
    if (_e563 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e565 = last_1;
    lo_2 = _e565;
    let _e566 = found;
    hi_2 = _e566;
    k_1 = 0i;
    loop {
        let _e567 = k_1;
        if (_e567 < 6i) {
            let _e569 = lo_2;
            let _e570 = hi_2;
            mid = (0.5f * (_e569 + _e570));
            let _e573 = origin;
            let _e574 = along;
            let _e575 = mid;
            clip_1 = (_e573 + (_e574 * _e575));
            let _e578 = clip_1;
            let _e581 = clip_1[3u];
            ndc_3 = (_e578.xyz / vec3(_e581));
            let _e584 = ndc_3;
            param_47 = _e584;
            let _e585 = historyUV_u0028_vf3_u003b((&param_47));
            let _e586 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e585, 0f);
            d_4 = _e586.x;
            let _e588 = d_4;
            let _e590 = ndc_3[2u];
            if (_e588 < _e590) {
                let _e592 = mid;
                hi_2 = _e592;
            } else {
                let _e593 = mid;
                lo_2 = _e593;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e594 = k_1;
            k_1 = (_e594 + 1i);
        }
    }
    let _e596 = origin;
    let _e597 = along;
    let _e598 = hi_2;
    clip_2 = (_e596 + (_e597 * _e598));
    let _e601 = clip_2;
    let _e604 = clip_2[3u];
    ndc_4 = (_e601.xyz / vec3(_e604));
    let _e607 = ndc_4;
    param_48 = _e607;
    let _e608 = historyUV_u0028_vf3_u003b((&param_48));
    uv_3 = _e608;
    let _e609 = uv_3;
    let _e610 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e609, 0f);
    d_5 = _e610.x;
    let _e612 = d_5;
    if (_e612 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e616 = unnamed.reflectionMatrices[1i];
    let _e617 = ndc_4;
    let _e618 = _e617.xy;
    let _e619 = d_5;
    h_2 = (_e616 * vec4<f32>(_e618.x, _e618.y, _e619, 1f));
    let _e624 = h_2;
    let _e627 = h_2[3u];
    hit_1 = (_e624.xyz / vec3(_e627));
    let _e632 = unnamed.reflectionMatrices[2i];
    let _e633 = hit_1;
    before = (_e632 * vec4<f32>(_e633.x, _e633.y, _e633.z, 1f));
    let _e640 = before[3u];
    if (_e640 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e642 = before;
    let _e645 = before[3u];
    previous = (_e642.xyz / vec3(_e645));
    let _e648 = previous;
    if any((abs(_e648.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e653 = previous;
    param_49 = _e653;
    let _e654 = historyUV_u0028_vf3_u003b((&param_49));
    back = _e654;
    let _e655 = back;
    let _e656 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e655, 0f);
    pd = _e656.x;
    let _e658 = pd;
    if (_e658 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e662 = unnamed.reflectionMatrices[3i];
    let _e663 = previous;
    let _e664 = _e663.xy;
    let _e665 = pd;
    ph = (_e662 * vec4<f32>(_e664.x, _e664.y, _e665, 1f));
    let _e670 = thickness;
    let _e673 = unnamed_1.camera;
    let _e675 = hit_1;
    tolerance = max((0.5f * _e670), (0.02f * distance(_e673.xyz, _e675)));
    let _e679 = ph;
    let _e682 = ph[3u];
    let _e685 = hit_1;
    let _e687 = tolerance;
    if (distance((_e679.xyz / vec3(_e682)), _e685) > _e687) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e689 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e689));
    let _e692 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e692));
    let _e697 = back;
    let _e698 = size_2;
    let _e701 = limit;
    let _e703 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e697, (vec2(0.5f) / _e698), _e701), 0f);
    c_5 = _e703.xyz;
    let _e705 = (*roughness_2);
    let _e706 = (*roughness_2);
    let _e708 = hi_2;
    let _e711 = unnamed_1.camera;
    let _e713 = hit_1;
    spread = min((((_e705 * _e706) * _e708) / max(distance(_e711.xyz, _e713), 0.1f)), 0.05f);
    let _e718 = spread;
    let _e720 = size_2[1u];
    if ((_e718 * _e720) >= 1f) {
        let _e723 = spread;
        let _e725 = size_2[1u];
        let _e728 = size_2[0u];
        let _e730 = spread;
        o = vec2<f32>(((_e723 * _e725) / _e728), _e730);
        let _e732 = back;
        let _e733 = o;
        let _e735 = size_2;
        let _e738 = limit;
        let _e740 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e732 + _e733), (vec2(0.5f) / _e735), _e738), 0f);
        let _e742 = c_5;
        c_5 = (_e742 + _e740.xyz);
        let _e744 = back;
        let _e745 = o;
        let _e747 = size_2;
        let _e750 = limit;
        let _e752 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e744 - _e745), (vec2(0.5f) / _e747), _e750), 0f);
        let _e754 = c_5;
        c_5 = (_e754 + _e752.xyz);
        let _e756 = back;
        let _e758 = o[0u];
        let _e760 = o[1u];
        let _e764 = size_2;
        let _e767 = limit;
        let _e769 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e756 + vec2<f32>(_e758, -(_e760))), (vec2(0.5f) / _e764), _e767), 0f);
        let _e771 = c_5;
        c_5 = (_e771 + _e769.xyz);
        let _e773 = back;
        let _e775 = o[0u];
        let _e778 = o[1u];
        let _e781 = size_2;
        let _e784 = limit;
        let _e786 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e773 + vec2<f32>(-(_e775), _e778)), (vec2(0.5f) / _e781), _e784), 0f);
        let _e788 = c_5;
        c_5 = (_e788 + _e786.xyz);
        let _e790 = c_5;
        c_5 = (_e790 * 0.2f);
    }
    let _e793 = surfaceMode[1u];
    if (_e793 < 0.5f) {
        let _e795 = c_5;
        param_50 = _e795;
        let _e796 = srgbToLinear_u0028_vf3_u003b((&param_50));
        c_5 = _e796;
    }
    let _e799 = unnamed_1.sun[3u];
    let _e801 = c_5;
    c_5 = (_e801 / vec3(max(_e799, 0.000001f)));
    let _e804 = uv_3;
    let _e805 = uv_3;
    let _e809 = back;
    let _e810 = back;
    edge_1 = min(min(_e804, (vec2(1f) - _e805)), min(_e809, (vec2(1f) - _e810)));
    let _e815 = fade;
    let _e817 = edge_1[0u];
    let _e819 = edge_1[1u];
    confidence = (_e815 * smoothstep(0f, 0.06f, min(_e817, _e819)));
    let _e823 = hi_2;
    let _e824 = reach_1;
    let _e828 = confidence;
    confidence = (_e828 * (1f - smoothstep(0.75f, 1f, (_e823 / _e824))));
    let _e830 = c_5;
    let _e831 = max(_e830, vec3<f32>(0f, 0f, 0f));
    let _e832 = confidence;
    let _e834 = settings[0u];
    return vec4<f32>(_e831.x, _e831.y, _e831.z, (_e832 * _e834));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_7: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var baked: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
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
    var param_56: i32;
    var param_57: vec3<f32>;
    var scale: f32;
    var param_58: i32;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: f32;
    var param_63: vec2<f32>;
    var param_64: f32;
    var param_65: f32;
    var param_66: vec2<f32>;
    var param_67: vec3<f32>;
    var param_68: f32;
    var param_69: vec2<f32>;
    var param_70: f32;
    var param_71: vec2<f32>;
    var param_72: vec3<f32>;
    var param_73: f32;
    var param_74: vec2<f32>;
    var param_75: f32;
    var param_76: f32;
    var param_77: vec2<f32>;
    var param_78: vec3<f32>;
    var param_79: f32;
    var param_80: vec2<f32>;
    var param_81: f32;
    var param_82: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_83: vec2<f32>;
    var param_84: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e376 = unnamed.localLights[0i][1u];
    intensity = _e376;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e377 = (*n_7);
    param_51 = _e377;
    let _e378 = (*v_4);
    param_52 = _e378;
    let _e379 = (*roughness_3);
    param_53 = _e379;
    let _e380 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_51), (&param_52), (&param_53));
    traced = _e380;
    let _e381 = screenOcclusion_u0028_();
    let _e382 = (*ao_1);
    (*ao_1) = (_e382 * _e381);
    let _e384 = (*n_7);
    param_54 = _e384;
    let _e385 = (*v_4);
    param_55 = _e385;
    let _e386 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
    baked = _e386;
    let _e387 = intensity;
    if (_e387 < 0f) {
        let _e389 = baked;
        let _e392 = baked[3u];
        let _e395 = (*base_2);
        let _e397 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e389.xyz, vec3(_e392)) * _e395) * (1f - _e397));
        let _e401 = traced[3u];
        if (_e401 > 0f) {
            let _e403 = (*n_7);
            let _e404 = (*v_4);
            nv = clamp(dot(_e403, _e404), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e407 = (*roughness_3);
            let _e408 = c0_;
            let _e410 = c1_;
            q_1 = ((_e408 * _e407) + _e410);
            let _e413 = q_1[0u];
            let _e415 = q_1[0u];
            let _e417 = nv;
            let _e422 = q_1[0u];
            let _e425 = q_1[1u];
            a004_ = ((min((_e413 * _e415), exp2((-9.28f * _e417))) * _e422) + _e425);
            let _e427 = a004_;
            let _e429 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e427) + _e429.zw);
            let _e432 = traced;
            let _e435 = traced[3u];
            let _e437 = (*base_2);
            let _e438 = (*metallic_1);
            let _e442 = ab[0u];
            let _e445 = ab[1u];
            let _e449 = (*ao_1);
            (*reflection_1) = (((_e432.xyz * _e435) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e437, vec3(_e438)) * _e442) + vec3(_e445))) * _e449);
        }
        let _e451 = ambient;
        let _e452 = (*ao_1);
        let _e454 = (*reflection_1);
        return ((_e451 * _e452) + _e454);
    }
    let _e459 = unnamed.reflectionData[2i][1u];
    layers = max(_e459, 1f);
    let _e461 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e461));
    let _e464 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e464).x) / 6f);
    let _e472 = unnamed.bakedLight[3i][3u];
    if (_e472 > 0f) {
        let _e477 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e477;
        let _e478 = textureDimensions(environmentMapTexture, 0i);
        let _e481 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e478)) / vec2(_e481));
    }
    let _e484 = (*v_4);
    let _e486 = (*n_7);
    r_2 = reflect(-(_e484), _e486);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e491 = unnamed.reflectionData[2i][0u];
    probes = i32(_e491);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e493 = i_4;
        if (_e493 < 4i) {
            let _e495 = i_4;
            let _e496 = probes;
            let _e498 = rest;
            if ((_e495 >= _e496) || (_e498 <= 0f)) {
                break;
            }
            let _e501 = i_4;
            param_56 = _e501;
            let _e502 = world;
            param_57 = _e502;
            let _e503 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_56), (&param_57));
            let _e504 = rest;
            w = min(_e503, _e504);
            let _e506 = w;
            if (_e506 <= 0f) {
                continue;
            }
            let _e508 = w;
            let _e509 = i_4;
            let _e515 = unnamed.reflectionData[(5i + (2i * _e509))][3u];
            scale = (_e508 * _e515);
            let _e517 = scale;
            let _e518 = i_4;
            param_58 = _e518;
            let _e519 = world;
            param_59 = _e519;
            let _e520 = r_2;
            param_60 = _e520;
            let _e521 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_58), (&param_59), (&param_60));
            param_61 = _e521;
            let _e522 = pitch_3;
            param_62 = _e522;
            let _e523 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_61), (&param_62));
            let _e524 = i_4;
            param_63 = _e523;
            param_64 = f32((_e524 + 1i));
            let _e527 = (*roughness_3);
            param_65 = _e527;
            let _e528 = grid_2;
            param_66 = _e528;
            let _e529 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_63), (&param_64), (&param_65), (&param_66));
            let _e531 = prefiltered;
            prefiltered = (_e531 + (_e529 * _e517));
            let _e533 = scale;
            let _e534 = (*n_7);
            param_67 = _e534;
            let _e535 = pitch_3;
            param_68 = _e535;
            let _e536 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_67), (&param_68));
            let _e537 = i_4;
            param_69 = _e536;
            param_70 = f32((_e537 + 1i));
            let _e540 = grid_2;
            param_71 = _e540;
            let _e541 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_69), (&param_70), (&param_71));
            let _e543 = irradianceOverPi;
            irradianceOverPi = (_e543 + (_e541 * _e533));
            let _e545 = w;
            let _e546 = rest;
            rest = (_e546 - _e545);
            continue;
        } else {
            break;
        }
        continuing {
            let _e548 = i_4;
            i_4 = (_e548 + 1i);
        }
    }
    let _e550 = rest;
    if (_e550 > 0f) {
        let _e552 = rest;
        let _e553 = intensity;
        let _e555 = r_2;
        param_72 = _e555;
        let _e556 = pitch_3;
        param_73 = _e556;
        let _e557 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
        param_74 = _e557;
        param_75 = 0f;
        let _e558 = (*roughness_3);
        param_76 = _e558;
        let _e559 = grid_2;
        param_77 = _e559;
        let _e560 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
        let _e562 = prefiltered;
        prefiltered = (_e562 + (_e560 * (_e552 * _e553)));
        let _e564 = rest;
        let _e565 = intensity;
        let _e567 = (*n_7);
        param_78 = _e567;
        let _e568 = pitch_3;
        param_79 = _e568;
        let _e569 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
        param_80 = _e569;
        param_81 = 0f;
        let _e570 = grid_2;
        param_82 = _e570;
        let _e571 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
        let _e573 = irradianceOverPi;
        irradianceOverPi = (_e573 + (_e571 * (_e564 * _e565)));
    }
    let _e576 = baked[3u];
    if (_e576 > 0f) {
        let _e578 = baked;
        let _e581 = irradianceOverPi;
        dark = min(1f, (dot(_e578.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e581, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e586 = dark;
        let _e588 = baked[3u];
        let _e590 = prefiltered;
        prefiltered = (_e590 * mix(1f, _e586, _e588));
        let _e592 = irradianceOverPi;
        let _e593 = baked;
        let _e596 = baked[3u];
        irradianceOverPi = mix(_e592, _e593.xyz, vec3(_e596));
    }
    let _e599 = prefiltered;
    let _e600 = traced;
    let _e603 = traced[3u];
    prefiltered = mix(_e599, _e600.xyz, vec3(_e603));
    let _e606 = (*n_7);
    let _e607 = (*v_4);
    let _e610 = (*roughness_3);
    param_83 = vec2<f32>(clamp(dot(_e606, _e607), 0f, 1f), _e610);
    let _e612 = pitch_3;
    param_84 = _e612;
    let _e613 = innerTile_u0028_vf2_u003b_f1_u003b((&param_83), (&param_84));
    lut = _e613;
    let _e614 = lut;
    let _e616 = grid_2;
    let _e618 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e614 + vec2<f32>(0f, 7f)) / _e616), 0f);
    ab_1 = _e618.xy;
    let _e620 = (*base_2);
    let _e621 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e620, vec3(_e621));
    let _e624 = f0_;
    let _e626 = ab_1[0u];
    let _e629 = ab_1[1u];
    f_2 = ((_e624 * _e626) + vec3(_e629));
    let _e632 = (*ao_1);
    let _e633 = prefiltered;
    let _e635 = f_2;
    (*reflection_1) = ((_e633 * _e632) * _e635);
    let _e637 = (*reflection_1);
    let _e638 = (*ao_1);
    let _e639 = irradianceOverPi;
    let _e641 = (*base_2);
    let _e643 = (*metallic_1);
    let _e646 = f_2;
    return (_e637 + ((((_e639 * _e638) * _e641) * (1f - _e643)) * (vec3(1f) - _e646)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e307 = (*index_1);
    let _e309 = (*index_1);
    let _e313 = textureLoad(localLightDataTexture, vec2<i32>((_e307 & 255i), (_e309 >> u32(8i))), 0i);
    return _e313;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_85: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;

    let _e315 = unnamed.localLights[0i][0u];
    let _e318 = (*tile_1);
    at_4 = ((4i * i32(_e315)) + (4i * _e318));
    let _e321 = at_4;
    param_85 = _e321;
    let _e322 = lightTexel_u0028_i1_u003b((&param_85));
    let _e323 = at_4;
    param_86 = (_e323 + 1i);
    let _e325 = lightTexel_u0028_i1_u003b((&param_86));
    let _e326 = at_4;
    param_87 = (_e326 + 2i);
    let _e328 = lightTexel_u0028_i1_u003b((&param_87));
    let _e329 = at_4;
    param_88 = (_e329 + 3i);
    let _e331 = lightTexel_u0028_i1_u003b((&param_88));
    return mat4x4<f32>(vec4<f32>(_e322.x, _e322.y, _e322.z, _e322.w), vec4<f32>(_e325.x, _e325.y, _e325.z, _e325.w), vec4<f32>(_e328.x, _e328.y, _e328.z, _e328.w), vec4<f32>(_e331.x, _e331.y, _e331.z, _e331.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_11: i32;
    var param_91: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_92: i32;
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
    var phi_3070_: bool;
    var phi_3081_: bool;

    let _e341 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e341));
    let _e345 = size_3[0u];
    tile_2 = vec2((_e345 / 6f));
    let _e348 = (*setting);
    slot = (i32(_e348) - 1i);
    let _e352 = size_3[1u];
    let _e354 = tile_2[1u];
    rows = i32(((_e352 / _e354) + 0.5f));
    let _e358 = (*distanceToLight);
    let _e361 = tile_2[0u];
    footprint = ((2f * _e358) / _e361);
    let _e363 = (*spot);
    if _e363 {
        let _e364 = (*outerCos);
        let _e365 = (*outerCos);
        let _e370 = (*outerCos);
        let _e374 = footprint;
        footprint = (_e374 * min(1f, (sqrt(max(0f, (1f - (_e364 * _e365)))) / max(0.001f, _e370))));
    }
    let _e376 = surfaceNormal;
    param_89 = _e376;
    param_90 = vec3<f32>(0f, 1f, 0f);
    let _e377 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    normal = _e377;
    let _e378 = normal;
    let _e379 = (*l);
    nl = dot(_e378, _e379);
    let _e381 = nl;
    if (_e381 < 0f) {
        let _e383 = normal;
        normal = -(_e383);
    }
    let _e385 = world;
    let _e386 = footprint;
    let _e387 = normal;
    let _e388 = nl;
    let _e389 = nl;
    let _e395 = (*l);
    receiver = (_e385 + (((_e387 * sqrt(max(0f, (1f - (_e388 * _e389))))) + (_e395 * 0.125f)) * _e386));
    let _e400 = (*spot);
    if _e400 {
        local_11 = 0i;
    } else {
        let _e401 = receiver;
        let _e402 = (*position);
        param_91 = (_e401 - _e402);
        let _e404 = pointFace_u0028_vf3_u003b((&param_91));
        local_11 = _e404;
    }
    let _e405 = local_11;
    face_3 = _e405;
    let _e406 = slot;
    let _e407 = rows;
    let _e409 = face_3;
    let _e411 = slot;
    let _e412 = rows;
    cell_1 = vec2<i32>(((_e406 / _e407) + _e409), (_e411 - (i32(floor((f32(_e411) / f32(_e412)))) * _e412)));
    let _e422 = cell_1[1u];
    let _e425 = cell_1[0u];
    param_92 = ((6i * _e422) + _e425);
    let _e427 = localShadowMatrix_u0028_i1_u003b((&param_92));
    let _e428 = receiver;
    clip_3 = (_e427 * vec4<f32>(_e428.x, _e428.y, _e428.z, 1f));
    let _e435 = clip_3[3u];
    if (_e435 <= 0f) {
        return 1f;
    }
    let _e437 = clip_3;
    let _e440 = clip_3[3u];
    p_5 = (_e437.xyz / vec3(_e440));
    let _e444 = p_5[2u];
    let _e445 = (_e444 < 0f);
    phi_3070_ = _e445;
    if !(_e445) {
        let _e448 = p_5[2u];
        phi_3070_ = (_e448 > 1f);
    }
    let _e451 = phi_3070_;
    phi_3081_ = _e451;
    if !(_e451) {
        let _e453 = p_5;
        phi_3081_ = any((abs(_e453.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e459 = phi_3081_;
    if _e459 {
        return 1f;
    }
    let _e460 = p_5;
    uv_4 = ((_e460.xy * 0.5f) + vec2(0.5f));
    let _e466 = uv_4[1u];
    uv_4[1u] = (1f - _e466);
    let _e469 = uv_4;
    let _e470 = tile_2;
    texel_1 = ((_e469 * _e470) - vec2(0.5f));
    let _e474 = texel_1;
    first_1 = (floor(_e474) + vec2(0.5f));
    let _e478 = tile_2;
    let _e479 = cell_1;
    origin_1 = (_e478 * vec2<f32>(_e479));
    let _e482 = origin_1;
    let _e483 = first_1;
    let _e484 = tile_2;
    let _e489 = size_3;
    lo_3 = ((_e482 + clamp(_e483, vec2<f32>(0.5f, 0.5f), (_e484 - vec2(0.5f)))) / _e489);
    let _e491 = origin_1;
    let _e492 = first_1;
    let _e495 = tile_2;
    let _e500 = size_3;
    hi_3 = ((_e491 + clamp((_e492 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e495 - vec2(0.5f)))) / _e500);
    let _e502 = texel_1;
    f_3 = fract(_e502);
    let _e505 = p_5[2u];
    z = (_e505 - 0.0000005f);
    let _e507 = z;
    let _e508 = lo_3;
    let _e509 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e508, 0f);
    a_2 = step(_e507, _e509.x);
    let _e512 = z;
    let _e514 = hi_3[0u];
    let _e516 = lo_3[1u];
    let _e518 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e514, _e516), 0f);
    b = step(_e512, _e518.x);
    let _e521 = z;
    let _e523 = lo_3[0u];
    let _e525 = hi_3[1u];
    let _e527 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e523, _e525), 0f);
    c_6 = step(_e521, _e527.x);
    let _e530 = z;
    let _e531 = hi_3;
    let _e532 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e531, 0f);
    d_6 = step(_e530, _e532.x);
    let _e535 = a_2;
    let _e536 = b;
    let _e538 = f_3[0u];
    let _e540 = c_6;
    let _e541 = d_6;
    let _e543 = f_3[0u];
    let _e546 = f_3[1u];
    let _e548 = (*setting);
    return mix(mix(mix(_e535, _e536, _e538), mix(_e540, _e541, _e543), _e546), 1f, fract(_e548));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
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

    let _e330 = (*v_5);
    let _e331 = (*l_1);
    param_93 = (_e330 + _e331);
    let _e333 = (*n_8);
    param_94 = _e333;
    let _e334 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_93), (&param_94));
    h_3 = _e334;
    let _e335 = (*n_8);
    let _e336 = (*l_1);
    nl_1 = clamp(dot(_e335, _e336), 0f, 1f);
    let _e339 = (*n_8);
    let _e340 = (*v_5);
    nv_1 = clamp(dot(_e339, _e340), 0f, 1f);
    let _e343 = (*n_8);
    let _e344 = h_3;
    nh = clamp(dot(_e343, _e344), 0f, 1f);
    let _e347 = (*v_5);
    let _e348 = h_3;
    vh = clamp(dot(_e347, _e348), 0f, 1f);
    let _e351 = (*roughness_4);
    let _e352 = (*roughness_4);
    alpha = (_e351 * _e352);
    let _e354 = alpha;
    let _e355 = alpha;
    a2_ = (_e354 * _e355);
    let _e357 = nh;
    let _e358 = nh;
    let _e361 = a2_;
    let _e362 = nh;
    let _e364 = nh;
    f_4 = ((1f - (_e357 * _e358)) + ((_e361 * _e362) * _e364));
    let _e367 = a2_;
    let _e368 = f_4;
    let _e370 = f_4;
    distribution = (_e367 / ((3.1415927f * _e368) * _e370));
    let _e373 = nl_1;
    let _e374 = nv_1;
    let _e375 = nv_1;
    let _e377 = a2_;
    let _e380 = a2_;
    let _e384 = nv_1;
    let _e385 = nl_1;
    let _e386 = nl_1;
    let _e388 = a2_;
    let _e391 = a2_;
    smith = ((_e373 * sqrt((((_e374 * _e375) * (1f - _e377)) + _e380))) + (_e384 * sqrt((((_e385 * _e386) * (1f - _e388)) + _e391))));
    let _e396 = smith;
    if (_e396 > 0f) {
        let _e398 = (*highlight);
        let _e399 = distribution;
        let _e401 = smith;
        local_12 = ((_e398 * _e399) * (0.5f / _e401));
    } else {
        local_12 = 0f;
    }
    let _e404 = local_12;
    specular = _e404;
    let _e405 = vh;
    schlick = pow((1f - _e405), 5f);
    let _e408 = (*base_3);
    let _e411 = specular;
    let _e413 = schlick;
    dielectric = mix((_e408 / vec3(3.1415927f)), vec3(_e411), vec3((0.04f + (0.96f * _e413))));
    let _e418 = (*base_3);
    let _e419 = schlick;
    let _e422 = specular;
    metal = (mix(_e418, vec3<f32>(1f, 1f, 1f), vec3(_e419)) * _e422);
    let _e424 = nl_1;
    let _e426 = dielectric;
    let _e427 = metal;
    let _e428 = (*metallic_2);
    return (mix(_e426, _e427, vec3(_e428)) * (3.1415927f * _e424));
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_9: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_2: f32;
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

    let _e366 = (*i_5);
    let _e369 = unnamed.cascadeTexels[_e366];
    texel_2 = _e369;
    let _e372 = unnamed.cascadeView[3u];
    count_2 = _e372;
    let _e373 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e373).y);
    let _e379 = unnamed.cascadeSettings[1u];
    let _e380 = texel_2;
    let _e381 = size_4;
    let _e384 = size_4;
    radius = max((_e379 / (_e380 * _e381)), (1.5f / _e384));
    let _e387 = (*i_5);
    let _e390 = unnamed.cascadeMatrices[_e387];
    m = _e390;
    let _e391 = m;
    let _e392 = (*p_6);
    let _e393 = (*n_9);
    let _e394 = texel_2;
    let _e397 = (_e392 + (_e393 * (1.4f * _e394)));
    c_7 = (_e391 * vec4<f32>(_e397.x, _e397.y, _e397.z, 1f));
    let _e403 = m;
    let _e404 = (*dpdx_);
    ex = (_e403 * vec4<f32>(_e404.x, _e404.y, _e404.z, 0f)).xyz;
    let _e411 = m;
    let _e412 = (*dpdy_);
    ey = (_e411 * vec4<f32>(_e412.x, _e412.y, _e412.z, 0f)).xyz;
    let _e419 = ex;
    ux = (_e419.xy * 0.5f);
    let _e422 = ey;
    uy = (_e422.xy * 0.5f);
    let _e425 = c_7;
    uv_5 = ((_e425.xy * 0.5f) + vec2(0.5f));
    let _e431 = uv_5[1u];
    uv_5[1u] = (1f - _e431);
    let _e435 = ux[1u];
    ux[1u] = -(_e435);
    let _e439 = uy[1u];
    uy[1u] = -(_e439);
    let _e443 = ux[0u];
    let _e445 = uy[1u];
    let _e448 = ux[1u];
    let _e450 = uy[0u];
    det = ((_e443 * _e445) - (_e448 * _e450));
    let _e453 = det;
    if (abs(_e453) > 0.00000000000001f) {
        let _e457 = ex[2u];
        let _e459 = uy[1u];
        let _e462 = ey[2u];
        let _e464 = ux[1u];
        let _e468 = ey[2u];
        let _e470 = ux[0u];
        let _e473 = ex[2u];
        let _e475 = uy[0u];
        let _e479 = det;
        local_13 = (vec2<f32>(((_e457 * _e459) - (_e462 * _e464)), ((_e468 * _e470) - (_e473 * _e475))) / vec2(_e479));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e482 = local_13;
    slope = _e482;
    let _e483 = radius;
    let _e485 = texel_2;
    let _e487 = size_4;
    let _e489 = (*i_5);
    let _e492 = unnamed.cascadeDepths[_e489];
    limit_1 = ((((4f * _e483) * _e485) * _e487) / _e492);
    let _e495 = c_7[2u];
    let _e496 = texel_2;
    let _e498 = (*i_5);
    let _e501 = unnamed.cascadeDepths[_e498];
    let _e504 = slope;
    let _e506 = size_4;
    let _e508 = limit_1;
    z_1 = ((_e495 - ((0.6f * _e496) / _e501)) - min((length(_e504) / _e506), _e508));
    let _e511 = size_4;
    lo_4 = vec2((0.5f / _e511));
    let _e514 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e514);
    v_6 = 0f;
    let _e516 = radius;
    offset = (vec2<f32>(-0.326f, -0.406f) * _e516);
    let _e518 = uv_5;
    let _e519 = offset;
    let _e521 = lo_4;
    let _e522 = hi_4;
    q_2 = clamp((_e518 + _e519), _e521, _e522);
    let _e524 = z_1;
    let _e525 = slope;
    let _e526 = offset;
    let _e528 = limit_1;
    let _e530 = limit_1;
    plane = (_e524 + clamp(dot(_e525, _e526), -(_e528), _e530));
    let _e533 = plane;
    let _e534 = (*i_5);
    let _e537 = q_2[0u];
    let _e539 = count_2;
    let _e542 = q_2[1u];
    let _e544 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e534) + _e537) / _e539), _e542), 0f);
    let _e547 = v_6;
    v_6 = (_e547 + step(_e533, _e544.x));
    let _e549 = radius;
    offset_1 = (vec2<f32>(-0.84f, -0.074f) * _e549);
    let _e551 = uv_5;
    let _e552 = offset_1;
    let _e554 = lo_4;
    let _e555 = hi_4;
    q_3 = clamp((_e551 + _e552), _e554, _e555);
    let _e557 = z_1;
    let _e558 = slope;
    let _e559 = offset_1;
    let _e561 = limit_1;
    let _e563 = limit_1;
    plane_1 = (_e557 + clamp(dot(_e558, _e559), -(_e561), _e563));
    let _e566 = plane_1;
    let _e567 = (*i_5);
    let _e570 = q_3[0u];
    let _e572 = count_2;
    let _e575 = q_3[1u];
    let _e577 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e567) + _e570) / _e572), _e575), 0f);
    let _e580 = v_6;
    v_6 = (_e580 + step(_e566, _e577.x));
    let _e582 = radius;
    offset_2 = (vec2<f32>(-0.696f, 0.457f) * _e582);
    let _e584 = uv_5;
    let _e585 = offset_2;
    let _e587 = lo_4;
    let _e588 = hi_4;
    q_4 = clamp((_e584 + _e585), _e587, _e588);
    let _e590 = z_1;
    let _e591 = slope;
    let _e592 = offset_2;
    let _e594 = limit_1;
    let _e596 = limit_1;
    plane_2 = (_e590 + clamp(dot(_e591, _e592), -(_e594), _e596));
    let _e599 = plane_2;
    let _e600 = (*i_5);
    let _e603 = q_4[0u];
    let _e605 = count_2;
    let _e608 = q_4[1u];
    let _e610 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e600) + _e603) / _e605), _e608), 0f);
    let _e613 = v_6;
    v_6 = (_e613 + step(_e599, _e610.x));
    let _e615 = radius;
    offset_3 = (vec2<f32>(-0.203f, 0.621f) * _e615);
    let _e617 = uv_5;
    let _e618 = offset_3;
    let _e620 = lo_4;
    let _e621 = hi_4;
    q_5 = clamp((_e617 + _e618), _e620, _e621);
    let _e623 = z_1;
    let _e624 = slope;
    let _e625 = offset_3;
    let _e627 = limit_1;
    let _e629 = limit_1;
    plane_3 = (_e623 + clamp(dot(_e624, _e625), -(_e627), _e629));
    let _e632 = plane_3;
    let _e633 = (*i_5);
    let _e636 = q_5[0u];
    let _e638 = count_2;
    let _e641 = q_5[1u];
    let _e643 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e633) + _e636) / _e638), _e641), 0f);
    let _e646 = v_6;
    v_6 = (_e646 + step(_e632, _e643.x));
    let _e648 = radius;
    offset_4 = (vec2<f32>(0.962f, -0.195f) * _e648);
    let _e650 = uv_5;
    let _e651 = offset_4;
    let _e653 = lo_4;
    let _e654 = hi_4;
    q_6 = clamp((_e650 + _e651), _e653, _e654);
    let _e656 = z_1;
    let _e657 = slope;
    let _e658 = offset_4;
    let _e660 = limit_1;
    let _e662 = limit_1;
    plane_4 = (_e656 + clamp(dot(_e657, _e658), -(_e660), _e662));
    let _e665 = plane_4;
    let _e666 = (*i_5);
    let _e669 = q_6[0u];
    let _e671 = count_2;
    let _e674 = q_6[1u];
    let _e676 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e666) + _e669) / _e671), _e674), 0f);
    let _e679 = v_6;
    v_6 = (_e679 + step(_e665, _e676.x));
    let _e681 = radius;
    offset_5 = (vec2<f32>(0.473f, -0.48f) * _e681);
    let _e683 = uv_5;
    let _e684 = offset_5;
    let _e686 = lo_4;
    let _e687 = hi_4;
    q_7 = clamp((_e683 + _e684), _e686, _e687);
    let _e689 = z_1;
    let _e690 = slope;
    let _e691 = offset_5;
    let _e693 = limit_1;
    let _e695 = limit_1;
    plane_5 = (_e689 + clamp(dot(_e690, _e691), -(_e693), _e695));
    let _e698 = plane_5;
    let _e699 = (*i_5);
    let _e702 = q_7[0u];
    let _e704 = count_2;
    let _e707 = q_7[1u];
    let _e709 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e699) + _e702) / _e704), _e707), 0f);
    let _e712 = v_6;
    v_6 = (_e712 + step(_e698, _e709.x));
    let _e714 = radius;
    offset_6 = (vec2<f32>(0.519f, 0.767f) * _e714);
    let _e716 = uv_5;
    let _e717 = offset_6;
    let _e719 = lo_4;
    let _e720 = hi_4;
    q_8 = clamp((_e716 + _e717), _e719, _e720);
    let _e722 = z_1;
    let _e723 = slope;
    let _e724 = offset_6;
    let _e726 = limit_1;
    let _e728 = limit_1;
    plane_6 = (_e722 + clamp(dot(_e723, _e724), -(_e726), _e728));
    let _e731 = plane_6;
    let _e732 = (*i_5);
    let _e735 = q_8[0u];
    let _e737 = count_2;
    let _e740 = q_8[1u];
    let _e742 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e732) + _e735) / _e737), _e740), 0f);
    let _e745 = v_6;
    v_6 = (_e745 + step(_e731, _e742.x));
    let _e747 = radius;
    offset_7 = (vec2<f32>(0.185f, -0.893f) * _e747);
    let _e749 = uv_5;
    let _e750 = offset_7;
    let _e752 = lo_4;
    let _e753 = hi_4;
    q_9 = clamp((_e749 + _e750), _e752, _e753);
    let _e755 = z_1;
    let _e756 = slope;
    let _e757 = offset_7;
    let _e759 = limit_1;
    let _e761 = limit_1;
    plane_7 = (_e755 + clamp(dot(_e756, _e757), -(_e759), _e761));
    let _e764 = plane_7;
    let _e765 = (*i_5);
    let _e768 = q_9[0u];
    let _e770 = count_2;
    let _e773 = q_9[1u];
    let _e775 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e765) + _e768) / _e770), _e773), 0f);
    let _e778 = v_6;
    v_6 = (_e778 + step(_e764, _e775.x));
    let _e780 = radius;
    offset_8 = (vec2<f32>(0.507f, 0.064f) * _e780);
    let _e782 = uv_5;
    let _e783 = offset_8;
    let _e785 = lo_4;
    let _e786 = hi_4;
    q_10 = clamp((_e782 + _e783), _e785, _e786);
    let _e788 = z_1;
    let _e789 = slope;
    let _e790 = offset_8;
    let _e792 = limit_1;
    let _e794 = limit_1;
    plane_8 = (_e788 + clamp(dot(_e789, _e790), -(_e792), _e794));
    let _e797 = plane_8;
    let _e798 = (*i_5);
    let _e801 = q_10[0u];
    let _e803 = count_2;
    let _e806 = q_10[1u];
    let _e808 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e798) + _e801) / _e803), _e806), 0f);
    let _e811 = v_6;
    v_6 = (_e811 + step(_e797, _e808.x));
    let _e813 = radius;
    offset_9 = (vec2<f32>(0.896f, 0.412f) * _e813);
    let _e815 = uv_5;
    let _e816 = offset_9;
    let _e818 = lo_4;
    let _e819 = hi_4;
    q_11 = clamp((_e815 + _e816), _e818, _e819);
    let _e821 = z_1;
    let _e822 = slope;
    let _e823 = offset_9;
    let _e825 = limit_1;
    let _e827 = limit_1;
    plane_9 = (_e821 + clamp(dot(_e822, _e823), -(_e825), _e827));
    let _e830 = plane_9;
    let _e831 = (*i_5);
    let _e834 = q_11[0u];
    let _e836 = count_2;
    let _e839 = q_11[1u];
    let _e841 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e831) + _e834) / _e836), _e839), 0f);
    let _e844 = v_6;
    v_6 = (_e844 + step(_e830, _e841.x));
    let _e846 = radius;
    offset_10 = (vec2<f32>(-0.322f, -0.933f) * _e846);
    let _e848 = uv_5;
    let _e849 = offset_10;
    let _e851 = lo_4;
    let _e852 = hi_4;
    q_12 = clamp((_e848 + _e849), _e851, _e852);
    let _e854 = z_1;
    let _e855 = slope;
    let _e856 = offset_10;
    let _e858 = limit_1;
    let _e860 = limit_1;
    plane_10 = (_e854 + clamp(dot(_e855, _e856), -(_e858), _e860));
    let _e863 = plane_10;
    let _e864 = (*i_5);
    let _e867 = q_12[0u];
    let _e869 = count_2;
    let _e872 = q_12[1u];
    let _e874 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e864) + _e867) / _e869), _e872), 0f);
    let _e877 = v_6;
    v_6 = (_e877 + step(_e863, _e874.x));
    let _e879 = radius;
    offset_11 = (vec2<f32>(-0.792f, -0.598f) * _e879);
    let _e881 = uv_5;
    let _e882 = offset_11;
    let _e884 = lo_4;
    let _e885 = hi_4;
    q_13 = clamp((_e881 + _e882), _e884, _e885);
    let _e887 = z_1;
    let _e888 = slope;
    let _e889 = offset_11;
    let _e891 = limit_1;
    let _e893 = limit_1;
    plane_11 = (_e887 + clamp(dot(_e888, _e889), -(_e891), _e893));
    let _e896 = plane_11;
    let _e897 = (*i_5);
    let _e900 = q_13[0u];
    let _e902 = count_2;
    let _e905 = q_13[1u];
    let _e907 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e897) + _e900) / _e902), _e905), 0f);
    let _e910 = v_6;
    v_6 = (_e910 + step(_e896, _e907.x));
    let _e912 = v_6;
    return (_e912 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_7: f32;
    var param_95: i32;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_14: f32;
    var local_15: f32;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;

    let _e330 = (*p_7);
    let _e332 = unnamed_1.camera;
    let _e336 = unnamed.cascadeView;
    depth = dot((_e330 - _e332.xyz), _e336.xyz);
    let _e341 = unnamed.cascadeView[3u];
    count_3 = i32(_e341);
    let _e345 = unnamed.cascadeSettings[3u];
    previous_1 = _e345;
    i_6 = 0i;
    loop {
        let _e346 = i_6;
        if (_e346 < 4i) {
            let _e348 = i_6;
            let _e349 = count_3;
            if (_e348 >= _e349) {
                break;
            }
            let _e351 = i_6;
            let _e354 = unnamed.cascadeSplits[_e351];
            split = _e354;
            let _e355 = depth;
            let _e356 = split;
            if (_e355 <= _e356) {
                let _e358 = i_6;
                param_95 = _e358;
                let _e359 = (*p_7);
                param_96 = _e359;
                let _e360 = (*n_10);
                param_97 = _e360;
                let _e361 = (*dpdx_1);
                param_98 = _e361;
                let _e362 = (*dpdy_1);
                param_99 = _e362;
                let _e363 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_95), (&param_96), (&param_97), (&param_98), (&param_99));
                v_7 = _e363;
                let _e364 = split;
                let _e365 = previous_1;
                let _e369 = unnamed.cascadeSettings[0u];
                band = ((_e364 - _e365) * _e369);
                let _e371 = band;
                if (_e371 > 0f) {
                    let _e373 = split;
                    let _e374 = band;
                    let _e376 = split;
                    let _e377 = depth;
                    local_14 = smoothstep((_e373 - _e374), _e376, _e377);
                } else {
                    local_14 = 0f;
                }
                let _e379 = local_14;
                f_5 = _e379;
                let _e380 = f_5;
                if (_e380 > 0f) {
                    let _e382 = v_7;
                    let _e383 = i_6;
                    let _e385 = count_3;
                    if ((_e383 + 1i) < _e385) {
                        let _e387 = i_6;
                        param_100 = (_e387 + 1i);
                        let _e389 = (*p_7);
                        param_101 = _e389;
                        let _e390 = (*n_10);
                        param_102 = _e390;
                        let _e391 = (*dpdx_1);
                        param_103 = _e391;
                        let _e392 = (*dpdy_1);
                        param_104 = _e392;
                        let _e393 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104));
                        local_15 = _e393;
                    } else {
                        local_15 = 1f;
                    }
                    let _e394 = local_15;
                    let _e395 = f_5;
                    v_7 = mix(_e382, _e394, _e395);
                }
                let _e397 = v_7;
                return _e397;
            }
            let _e398 = split;
            previous_1 = _e398;
            continue;
        } else {
            break;
        }
        continuing {
            let _e399 = i_6;
            i_6 = (_e399 + 1i);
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
    var phi_404_: bool;
    var phi_411_: bool;

    let _e314 = (*p_8);
    let _e316 = (*p_8);
    edge_2 = min(_e314.xy, (vec2(1f) - _e316.xy));
    let _e322 = edge_2[0u];
    let _e324 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e322, _e324));
    let _e327 = fade_1;
    let _e328 = (_e327 == 0f);
    phi_404_ = _e328;
    if !(_e328) {
        let _e331 = (*p_8)[2u];
        phi_404_ = (_e331 < 0f);
    }
    let _e334 = phi_404_;
    phi_411_ = _e334;
    if !(_e334) {
        let _e337 = (*p_8)[2u];
        phi_411_ = (_e337 > 1f);
    }
    let _e340 = phi_411_;
    if _e340 {
        return 1f;
    }
    let _e341 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e341)));
    let _e347 = (*p_8)[2u];
    z_2 = (_e347 - 0.00024f);
    let _e349 = z_2;
    let _e350 = (*p_8);
    let _e352 = textureSample(shadowMapTexture, shadowMapSampler, _e350.xy);
    v_8 = step(_e349, _e352.x);
    let _e355 = d_7;
    a_3 = (_e355 * vec2<f32>(0.53f, 1.23f));
    let _e357 = d_7;
    b_1 = (_e357 * vec2<f32>(1.23f, -0.53f));
    let _e359 = z_2;
    let _e360 = (*p_8);
    let _e362 = a_3;
    let _e364 = textureSample(shadowMapTexture, shadowMapSampler, (_e360.xy + _e362));
    let _e367 = z_2;
    let _e368 = (*p_8);
    let _e370 = a_3;
    let _e372 = textureSample(shadowMapTexture, shadowMapSampler, (_e368.xy - _e370));
    let _e376 = v_8;
    v_8 = (_e376 + (step(_e359, _e364.x) + step(_e367, _e372.x)));
    let _e378 = z_2;
    let _e379 = (*p_8);
    let _e381 = b_1;
    let _e383 = textureSample(shadowMapTexture, shadowMapSampler, (_e379.xy + _e381));
    let _e386 = z_2;
    let _e387 = (*p_8);
    let _e389 = b_1;
    let _e391 = textureSample(shadowMapTexture, shadowMapSampler, (_e387.xy - _e389));
    let _e395 = v_8;
    v_8 = (_e395 + (step(_e378, _e383.x) + step(_e386, _e391.x)));
    let _e397 = v_8;
    let _e399 = fade_1;
    return mix(1f, (_e397 * 0.2f), _e399);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e308 = (*p_9);
    a_4 = fract((_e308.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e312 = a_4;
    let _e313 = a_4;
    let _e318 = a_4;
    a_4 = (_e318 + vec3(dot(_e312, (_e313.yzx + vec3(33.33f)))));
    let _e322 = a_4[0u];
    let _e324 = a_4[1u];
    let _e327 = a_4[2u];
    return fract(((_e322 + _e324) * _e327));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;

    let _e313 = (*p_10);
    q_14 = floor(_e313);
    let _e315 = (*p_10);
    f_6 = fract(_e315);
    let _e317 = f_6;
    let _e318 = f_6;
    let _e320 = f_6;
    f_6 = ((_e317 * _e318) * (vec2(3f) - (_e320 * 2f)));
    let _e325 = q_14;
    param_105 = _e325;
    let _e326 = hash21_u0028_vf2_u003b((&param_105));
    let _e327 = q_14;
    param_106 = (_e327 + vec2<f32>(1f, 0f));
    let _e329 = hash21_u0028_vf2_u003b((&param_106));
    let _e331 = f_6[0u];
    let _e333 = q_14;
    param_107 = (_e333 + vec2<f32>(0f, 1f));
    let _e335 = hash21_u0028_vf2_u003b((&param_107));
    let _e336 = q_14;
    param_108 = (_e336 + vec2<f32>(1f, 1f));
    let _e338 = hash21_u0028_vf2_u003b((&param_108));
    let _e340 = f_6[0u];
    let _e343 = f_6[1u];
    return mix(mix(_e326, _e329, _e331), mix(_e335, _e338, _e340), _e343);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_11: f32;
    var param_109: vec2<f32>;
    var param_110: vec2<f32>;
    var param_111: vec2<f32>;

    let _e315 = (*xz);
    let _e316 = (*motion);
    let _e318 = (*time);
    let _e322 = (*motion)[2u];
    p_11 = ((_e315 - (_e316.xy * _e318)) / vec2(_e322));
    let _e325 = p_11;
    param_109 = _e325;
    let _e326 = noise2_u0028_vf2_u003b((&param_109));
    let _e328 = p_11;
    param_110 = ((_e328 * 2.03f) + vec2(7.1f));
    let _e332 = noise2_u0028_vf2_u003b((&param_110));
    let _e335 = p_11;
    param_111 = ((_e335 * 4.11f) + vec2(2.3f));
    let _e339 = noise2_u0028_vf2_u003b((&param_111));
    n_11 = (((0.5f * _e326) + (0.3f * _e332)) + (0.2f * _e339));
    let _e343 = (*layer_4)[2u];
    let _e347 = (*layer_4)[2u];
    let _e350 = n_11;
    return smoothstep(((1f - _e343) - 0.12f), ((1f - _e347) + 0.12f), _e350);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_112: vec2<f32>;
    var param_113: f32;
    var param_114: vec4<f32>;
    var param_115: vec4<f32>;
    var phi_1843_: bool;
    var phi_1850_: bool;
    var phi_1857_: bool;

    phi_1843_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e319 = (*layer_5)[1u];
        phi_1843_ = (_e319 <= 0f);
    }
    let _e322 = phi_1843_;
    phi_1850_ = _e322;
    if !(_e322) {
        let _e325 = (*motion_1)[3u];
        phi_1850_ = (_e325 <= 0f);
    }
    let _e328 = phi_1850_;
    phi_1857_ = _e328;
    if !(_e328) {
        let _e331 = (*l_2)[1u];
        phi_1857_ = (_e331 <= 0.01f);
    }
    let _e334 = phi_1857_;
    if _e334 {
        return 1f;
    }
    let _e336 = (*layer_5)[0u];
    let _e338 = (*layer_5)[1u];
    let _e342 = (*p_12)[1u];
    let _e345 = (*l_2)[1u];
    t_2 = (((_e336 + (0.5f * _e338)) - _e342) / _e345);
    let _e347 = t_2;
    if (_e347 <= 0f) {
        return 1f;
    }
    let _e349 = (*p_12);
    let _e351 = (*l_2);
    let _e353 = t_2;
    param_112 = (_e349.xz + (_e351.xz * _e353));
    let _e356 = (*time_1);
    param_113 = _e356;
    let _e357 = (*layer_5);
    param_114 = _e357;
    let _e358 = (*motion_1);
    param_115 = _e358;
    let _e359 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_112), (&param_113), (&param_114), (&param_115));
    let _e361 = (*layer_5)[3u];
    let _e364 = (*layer_5)[1u];
    let _e368 = (*l_2)[1u];
    depth_1 = ((((_e359 * _e361) * _e364) * 0.6f) / _e368);
    let _e370 = depth_1;
    let _e374 = (*motion_1)[3u];
    return mix(1f, exp(-(_e370)), _e374);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_12: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_3: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var clouds: f32;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: f32;
    var param_121: vec4<f32>;
    var param_122: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var b_2: vec3<f32>;
    var local_16: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var mapped: f32;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var local_17: f32;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec2<f32>;
    var phi_1963_: bool;

    let _e346 = unnamed_1.sun;
    param_116 = _e346.xyz;
    param_117 = vec3<f32>(0f, 0f, 0f);
    let _e348 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    l_3 = _e348;
    let _e349 = world;
    param_118 = _e349;
    let _e350 = l_3;
    param_119 = _e350;
    let _e353 = unnamed_1.camera[3u];
    param_120 = _e353;
    let _e355 = unnamed.cloudLayer;
    param_121 = _e355;
    let _e357 = unnamed.cloudMotion;
    param_122 = _e357;
    let _e358 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
    clouds = _e358;
    phi_1963_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e362 = unnamed.cascadeView[3u];
        phi_1963_ = (_e362 < 0.5f);
    }
    let _e365 = phi_1963_;
    if _e365 {
        let _e367 = unnamed_1.drawLightProjection;
        let _e368 = world;
        let _e369 = surfaceNormal;
        let _e371 = (_e368 + (_e369 * 0.022f));
        shadowCoord = (_e367 * vec4<f32>(_e371.x, _e371.y, _e371.z, 1f)).xyz;
        let _e378 = shadowCoord;
        let _e382 = ((_e378.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e382.x;
        shadowCoord[1u] = _e382.y;
        let _e387 = (*through);
        if (_e387 > 0f) {
            let _e389 = shadowCoord;
            let _e391 = unnamed_1.drawLightProjection;
            let _e392 = l_3;
            let _e393 = (*through);
            let _e394 = (_e392 * _e393);
            param_123 = (_e389 + ((_e391 * vec4<f32>(_e394.x, _e394.y, _e394.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e403 = visibility_u0028_vf3_u003b((&param_123));
            let _e404 = clouds;
            return (_e403 * _e404);
        }
        let _e406 = shadowCoord;
        param_124 = _e406;
        let _e407 = visibility_u0028_vf3_u003b((&param_124));
        let _e408 = clouds;
        return (_e407 * _e408);
    }
    let _e410 = (*n_12);
    let _e411 = l_3;
    if (dot(_e410, _e411) < 0f) {
        let _e414 = (*n_12);
        local_16 = -(_e414);
    } else {
        let _e416 = (*n_12);
        local_16 = _e416;
    }
    let _e417 = local_16;
    b_2 = _e417;
    let _e418 = (*through);
    if (_e418 > 0f) {
        let _e420 = world;
        let _e421 = l_3;
        let _e422 = (*through);
        param_125 = (_e420 + (_e421 * _e422));
        let _e425 = b_2;
        param_126 = _e425;
        let _e426 = (*dpdx_2);
        param_127 = _e426;
        let _e427 = (*dpdy_2);
        param_128 = _e427;
        let _e428 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e429 = clouds;
        return (_e428 * _e429);
    }
    let _e431 = world;
    param_129 = _e431;
    let _e432 = b_2;
    param_130 = _e432;
    let _e433 = (*dpdx_2);
    param_131 = _e433;
    let _e434 = (*dpdy_2);
    param_132 = _e434;
    let _e435 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131), (&param_132));
    let _e436 = clouds;
    return (_e435 * _e436);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_13: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_143: vec2<f32>;
    var center_1: vec2<f32>;
    var param_144: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_18: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e322 = layer_6;
        if (_e322 < 2i) {
            let _e324 = (*xz_1);
            let _e326 = layer_6;
            let _e329 = layer_6;
            p_13 = ((_e324 * 3.1f) + vec2<f32>((f32(_e326) * 17.3f), (f32(_e329) * 7.9f)));
            let _e334 = p_13;
            cell_2 = floor(_e334);
            let _e336 = cell_2;
            let _e337 = layer_6;
            param_143 = (_e336 + vec2((f32(_e337) * 31f)));
            let _e342 = hash21_u0028_vf2_u003b((&param_143));
            seed = _e342;
            let _e343 = cell_2;
            let _e346 = seed;
            let _e347 = cell_2;
            param_144 = (_e347 + vec2(5.7f));
            let _e350 = hash21_u0028_vf2_u003b((&param_144));
            center_1 = ((_e343 + vec2(0.25f)) + (vec2<f32>(_e346, _e350) * 0.5f));
            let _e354 = (*time_2);
            let _e356 = seed;
            age = fract(((_e354 * 1.1f) + (_e356 * 7.3f)));
            let _e360 = p_13;
            let _e361 = center_1;
            d_8 = (_e360 - _e361);
            let _e363 = d_8;
            r_3 = length(_e363);
            let _e365 = r_3;
            let _e366 = age;
            ring = (_e365 - (_e366 * 0.45f));
            let _e369 = ring;
            let _e372 = ring;
            let _e374 = ring;
            let _e379 = age;
            wave = ((sin((_e369 * 42f)) * exp(((-(_e372) * _e374) * 160f))) * (1f - _e379));
            let _e382 = r_3;
            if (_e382 > 0.0001f) {
                let _e384 = d_8;
                let _e385 = r_3;
                let _e388 = wave;
                local_18 = ((_e384 / vec2(_e385)) * _e388);
            } else {
                local_18 = vec2<f32>(0f, 0f);
            }
            let _e390 = local_18;
            let _e391 = slope_1;
            slope_1 = (_e391 + _e390);
            continue;
        } else {
            break;
        }
        continuing {
            let _e393 = layer_6;
            layer_6 = (_e393 + 1i);
        }
    }
    let _e395 = slope_1;
    return (_e395 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_145: vec3<f32>;
    var cover_2: f32;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: i32;
    var wet: f32;
    var snow: f32;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_152: vec2<f32>;
    var param_153: vec2<f32>;
    var param_154: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_19: vec2<f32>;
    var param_155: vec2<f32>;
    var param_156: f32;
    var level: f32;
    var lying: f32;
    var param_157: vec2<f32>;

    let _e340 = world;
    param_145 = _e340;
    let _e341 = shelterCover_u0028_vf3_u003b((&param_145));
    boxes = _e341;
    let _e342 = boxes;
    let _e343 = world;
    param_146 = _e343;
    let _e344 = (*geometric);
    param_147 = _e344;
    param_148 = 0i;
    let _e345 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_146), (&param_147), (&param_148));
    cover_2 = max(_e342, _e345);
    let _e350 = unnamed.weatherData[0i][0u];
    let _e354 = unnamed.weatherData[1i][0u];
    let _e355 = cover_2;
    wet = mix(_e350, _e354, _e355);
    snow = 0f;
    let _e360 = unnamed.weatherData[0i][2u];
    let _e364 = unnamed.weatherData[1i][1u];
    if ((_e360 + _e364) > 0f) {
        let _e370 = unnamed.weatherData[0i][2u];
        let _e374 = unnamed.weatherData[1i][1u];
        let _e375 = boxes;
        let _e376 = world;
        param_149 = _e376;
        let _e377 = (*geometric);
        param_150 = _e377;
        param_151 = 1i;
        let _e378 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_149), (&param_150), (&param_151));
        snow = mix(_e370, _e374, max(_e375, _e378));
    }
    let _e384 = unnamed.weatherData[0i][1u];
    let _e385 = cover_2;
    puddles = (_e384 * (1f - _e385));
    let _e391 = unnamed.weatherData[20i][3u];
    let _e392 = cover_2;
    rings = (_e391 * (1f - _e392));
    let _e396 = (*geometric)[1u];
    up = clamp(_e396, 0f, 1f);
    let _e398 = world;
    let _e403 = unnamed.weatherData[2i][3u];
    xz_2 = (_e398.xz / vec2(max(_e403, 0.001f)));
    let _e407 = xz_2;
    param_152 = _e407;
    let _e408 = noise2_u0028_vf2_u003b((&param_152));
    let _e410 = xz_2;
    param_153 = ((_e410 * 2.7f) + vec2(3.1f));
    let _e414 = noise2_u0028_vf2_u003b((&param_153));
    let _e417 = xz_2;
    param_154 = ((_e417 * 7.3f) + vec2(1.7f));
    let _e421 = noise2_u0028_vf2_u003b((&param_154));
    pattern = (((0.62f * _e408) + (0.26f * _e414)) + (0.12f * _e421));
    let _e424 = wet;
    if (_e424 > 0f) {
        let _e426 = wet;
        let _e427 = up;
        let _e431 = pattern;
        w_1 = ((_e426 * (0.45f + (0.55f * _e427))) * (0.85f + (0.3f * _e431)));
        let _e435 = w_1;
        w_1 = clamp(_e435, 0f, 1f);
        let _e437 = w_1;
        let _e439 = (*metallic_3);
        let _e443 = (*base_4);
        (*base_4) = (_e443 * (1f - ((0.5f * _e437) * (1f - _e439))));
        let _e445 = (*roughness_5);
        let _e446 = (*roughness_5);
        let _e448 = w_1;
        (*roughness_5) = mix(_e445, min(_e446, 0.12f), _e448);
    }
    let _e450 = puddles;
    let _e452 = up;
    if ((_e450 > 0f) && (_e452 > 0.9f)) {
        let _e455 = puddles;
        let _e458 = puddles;
        let _e461 = pattern;
        let _e464 = up;
        water = (smoothstep(((1f - _e455) - 0.04f), ((1f - _e458) + 0.04f), (1f - _e461)) * smoothstep(0.9f, 0.97f, _e464));
        let _e467 = water;
        let _e469 = (*metallic_3);
        let _e473 = (*base_4);
        (*base_4) = (_e473 * (1f - ((0.35f * _e467) * (1f - _e469))));
        let _e475 = (*metallic_3);
        let _e476 = water;
        (*metallic_3) = mix(_e475, 0f, _e476);
        let _e478 = (*roughness_5);
        let _e479 = water;
        (*roughness_5) = mix(_e478, 0.02f, _e479);
        let _e481 = (*ao_2);
        let _e482 = water;
        (*ao_2) = mix(_e481, 1f, _e482);
        let _e484 = rings;
        if (_e484 > 0f) {
            let _e486 = rings;
            let _e487 = world;
            param_155 = _e487.xz;
            let _e491 = unnamed_1.camera[3u];
            param_156 = _e491;
            let _e492 = ripples_u0028_vf2_u003b_f1_u003b((&param_155), (&param_156));
            local_19 = (_e492 * _e486);
        } else {
            local_19 = vec2<f32>(0f, 0f);
        }
        let _e494 = local_19;
        slope_2 = _e494;
        let _e495 = (*n_13);
        let _e497 = slope_2[0u];
        let _e500 = slope_2[1u];
        let _e504 = water;
        (*n_13) = normalize(mix(_e495, normalize(vec3<f32>(-(_e497), 1f, -(_e500))), vec3(_e504)));
    }
    let _e508 = snow;
    if (_e508 > 0f) {
        let _e510 = up;
        level = smoothstep(0.1f, 0.7f, _e510);
        let _e512 = level;
        let _e513 = snow;
        let _e516 = snow;
        let _e519 = pattern;
        let _e522 = world;
        param_157 = (_e522.xz * 9.1f);
        let _e525 = noise2_u0028_vf2_u003b((&param_157));
        lying = (_e512 * smoothstep(((1f - _e513) - 0.1f), ((1f - _e516) + 0.1f), ((1f - (0.5f * _e519)) - (0.5f * _e525))));
        let _e530 = lying;
        snowCover = _e530;
        let _e531 = (*base_4);
        let _e532 = lying;
        (*base_4) = mix(_e531, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e532));
        let _e535 = (*metallic_3);
        let _e536 = lying;
        (*metallic_3) = mix(_e535, 0f, _e536);
        let _e538 = (*roughness_5);
        let _e539 = lying;
        (*roughness_5) = mix(_e538, 0.7f, _e539);
        let _e541 = (*ao_2);
        let _e542 = lying;
        (*ao_2) = mix(_e541, 1f, _e542);
        let _e544 = (*n_13);
        let _e545 = (*geometric);
        let _e546 = lying;
        (*n_13) = normalize(mix(_e544, _e545, vec3(_e546)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_14: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;

    let _e321 = world;
    let _e322 = dpdx(_e321);
    dx = _e322;
    let _e323 = world;
    let _e324 = dpdy(_e323);
    dy = _e324;
    let _e325 = coord;
    let _e326 = dpdx(_e325);
    uvX = _e326;
    let _e327 = coord;
    let _e328 = dpdy(_e327);
    uvY = _e328;
    let _e330 = uvX[0u];
    let _e332 = uvY[1u];
    let _e335 = uvX[1u];
    let _e337 = uvY[0u];
    det_1 = ((_e330 * _e332) - (_e335 * _e337));
    let _e340 = det_1;
    let _e341 = det_1;
    let _e343 = uvX;
    let _e344 = uvX;
    let _e347 = uvY;
    let _e348 = uvY;
    if ((_e340 * _e341) <= ((0.0000000001f * dot(_e343, _e344)) * dot(_e347, _e348))) {
        let _e352 = (*n_14);
        return _e352;
    }
    let _e353 = dx;
    let _e355 = uvY[1u];
    let _e357 = dy;
    let _e359 = uvX[1u];
    let _e362 = det_1;
    du = (((_e353 * _e355) - (_e357 * _e359)) * sign(_e362));
    let _e365 = dy;
    let _e367 = uvX[0u];
    let _e369 = dx;
    let _e371 = uvY[0u];
    let _e374 = det_1;
    dv = (((_e365 * _e367) - (_e369 * _e371)) * sign(_e374));
    let _e377 = du;
    let _e378 = (*n_14);
    let _e379 = (*n_14);
    let _e380 = du;
    tangent = (_e377 - (_e378 * dot(_e379, _e380)));
    let _e384 = tangent;
    let _e385 = tangent;
    let _e387 = du;
    let _e388 = du;
    if (dot(_e384, _e385) <= (0.0000000001f * dot(_e387, _e388))) {
        let _e392 = (*n_14);
        return _e392;
    }
    let _e393 = tangent;
    tangent = normalize(_e393);
    let _e395 = (*n_14);
    let _e396 = tangent;
    bitangent = cross(_e395, _e396);
    let _e398 = bitangent;
    let _e399 = dv;
    handedness = dot(_e398, _e399);
    let _e401 = handedness;
    let _e402 = handedness;
    let _e404 = dv;
    let _e405 = dv;
    if ((_e401 * _e402) <= (0.0000000001f * dot(_e404, _e405))) {
        let _e409 = (*n_14);
        return _e409;
    }
    let _e410 = (*sampleRGB);
    local_20 = ((_e410 * 2f) - vec3(1f));
    let _e416 = unnamed_1.emissionNormal[3u];
    let _e417 = local_20;
    let _e419 = (_e417.xy * _e416);
    local_20[0u] = _e419.x;
    local_20[1u] = _e419.y;
    let _e424 = tangent;
    let _e426 = local_20[0u];
    let _e428 = bitangent;
    let _e429 = handedness;
    let _e433 = local_20[1u];
    let _e436 = (*n_14);
    let _e438 = local_20[2u];
    param_158 = (((_e424 * _e426) + ((_e428 * sign(_e429)) * _e433)) + (_e436 * _e438));
    let _e441 = (*n_14);
    param_159 = _e441;
    let _e442 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
    return _e442;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_15: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_6: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: f32;
    var param_170: f32;
    var param_171: f32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var l_4: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var local_21: f32;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec2<f32>;
    var param_184: f32;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: f32;
    var param_188: f32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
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
    var param_192: i32;
    var entry: vec2<f32>;
    var local_23: vec2<f32>;
    var k_2: i32;
    var item: i32;
    var i_7: i32;
    var param_193: i32;
    var offset_12: i32;
    var source: vec4<f32>;
    var param_194: i32;
    var intensity_1: vec4<f32>;
    var param_195: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_196: i32;
    var settings_1: vec4<f32>;
    var param_197: i32;
    var angle: f32;
    var param_198: f32;
    var param_199: bool;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: f32;
    var reflected: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: f32;
    var param_207: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var param_213: f32;
    var param_214: f32;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: f32;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: f32;
    var param_227: f32;
    var param_228: vec3<f32>;
    var view_1: i32;
    var param_229: i32;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: f32;
    var radiance: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var phi_5798_: bool;
    var phi_5886_: bool;
    var phi_5894_: bool;
    var phi_5902_: bool;
    var phi_5917_: bool;

    let _e450 = unnamed_1.baseFactor;
    let _e451 = albedo;
    base_5 = (_e450 * _e451);
    let _e454 = unnamed_1.emissionNormal;
    emission = _e454.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e456 = surfaceNormal;
    param_160 = _e456;
    param_161 = vec3<f32>(0f, 1f, 0f);
    let _e457 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    n_15 = _e457;
    let _e458 = cardWorld_1;
    let _e459 = dpdx(_e458);
    dpdx_3 = _e459;
    let _e460 = cardWorld_1;
    let _e461 = dpdy(_e460);
    dpdy_3 = _e461;
    let _e463 = gl_FragCoord_1[2u];
    let _e464 = dpdx(_e463);
    let _e466 = gl_FragCoord_1[2u];
    let _e467 = dpdy(_e466);
    depthSlope_1 = vec2<f32>(_e464, _e467);
    let _e470 = metalRoughOcclusion[3u];
    if (_e470 > 0.5f) {
        let _e472 = mapRegion;
        tile_3 = (_e472.zw * 0.5f);
        let _e475 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e475)));
        let _e480 = mapRegion;
        let _e482 = coord;
        let _e483 = tile_3;
        let _e485 = edge_3;
        let _e486 = edge_3;
        let _e487 = tile_3;
        let _e488 = edge_3;
        uv_6 = (_e480.xy + clamp((_e482 * _e483), _e485, max(_e486, (_e487 - _e488))));
        let _e493 = uv_6;
        let _e494 = textureSample(atlasTexture, atlasSampler, _e493);
        colorMap = _e494;
        let _e495 = colorMap;
        param_162 = _e495.xyz;
        let _e497 = srgbToLinear_u0028_vf3_u003b((&param_162));
        let _e499 = colorMap[3u];
        let _e504 = base_5;
        base_5 = (_e504 * vec4<f32>(_e497.x, _e497.y, _e497.z, _e499));
        let _e506 = uv_6;
        let _e508 = tile_3[0u];
        let _e511 = textureSample(atlasTexture, atlasSampler, (_e506 + vec2<f32>(_e508, 0f)));
        let _e512 = n_15;
        param_163 = _e512;
        param_164 = _e511.xyz;
        let _e514 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_163), (&param_164));
        n_15 = _e514;
        let _e515 = uv_6;
        let _e517 = tile_3[1u];
        let _e520 = textureSample(atlasTexture, atlasSampler, (_e515 + vec2<f32>(0f, _e517)));
        orm = _e520.xyz;
        let _e522 = uv_6;
        let _e523 = tile_3;
        let _e525 = textureSample(atlasTexture, atlasSampler, (_e522 + _e523));
        param_165 = _e525.xyz;
        let _e527 = srgbToLinear_u0028_vf3_u003b((&param_165));
        let _e528 = emission;
        emission = (_e528 * _e527);
    }
    let _e530 = bakedMaterial;
    orm = _e530.xyz;
    let _e533 = metalRoughOcclusion[0u];
    let _e535 = orm[2u];
    metallic_4 = clamp((_e533 * _e535), 0f, 1f);
    let _e539 = metalRoughOcclusion[1u];
    let _e541 = orm[1u];
    roughness_6 = clamp((_e539 * _e541), 0.045f, 1f);
    let _e545 = orm[0u];
    let _e547 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e545, _e547);
    let _e550 = unnamed_1.drawThin;
    thin = _e550.xyz;
    let _e553 = bakedMaterial[3u];
    let _e554 = thin;
    thin = (_e554 * _e553);
    let _e559 = unnamed.weatherData[1i][3u];
    let _e560 = (_e559 > 0f);
    phi_5798_ = _e560;
    if !(_e560) {
        let _e564 = unnamed.weatherData[0i];
        let _e567 = unnamed.weatherData[0i];
        let _e572 = unnamed.weatherData[1i][0u];
        let _e577 = unnamed.weatherData[1i][1u];
        phi_5798_ = (((dot(_e564, _e567) + _e572) + _e577) > 0f);
    }
    let _e581 = phi_5798_;
    weather = _e581;
    if NO_WEATHER {
        weather = false;
    }
    let _e582 = weather;
    if _e582 {
        let _e583 = base_5;
        b_3 = _e583.xyz;
        let _e585 = surfaceNormal;
        param_166 = _e585;
        param_167 = vec3<f32>(0f, 1f, 0f);
        let _e586 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
        let _e587 = b_3;
        param_168 = _e587;
        let _e588 = metallic_4;
        param_169 = _e588;
        let _e589 = roughness_6;
        param_170 = _e589;
        let _e590 = ao_3;
        param_171 = _e590;
        let _e591 = n_15;
        param_172 = _e591;
        param_173 = _e586;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173));
        let _e592 = param_168;
        b_3 = _e592;
        let _e593 = param_169;
        metallic_4 = _e593;
        let _e594 = param_170;
        roughness_6 = _e594;
        let _e595 = param_171;
        ao_3 = _e595;
        let _e596 = param_172;
        n_15 = _e596;
        let _e597 = b_3;
        base_5[0u] = _e597.x;
        base_5[1u] = _e597.y;
        base_5[2u] = _e597.z;
    }
    let _e604 = base_5;
    shadedBase = _e604.xyz;
    let _e606 = metallic_4;
    let _e608 = snowCover;
    let _e611 = thin;
    thin = (_e611 * ((1f - _e606) * (1f - _e608)));
    let _e613 = thin;
    translucent = any((_e613 > vec3<f32>(0f, 0f, 0f)));
    let _e616 = shadedBase;
    let _e617 = thin;
    let _e622 = shadedBase;
    shadedBase = (_e622 / max(vec3<f32>(1f, 1f, 1f), (_e616 * (vec3(1f) + _e617))));
    let _e624 = shadedBase;
    let _e625 = thin;
    farBase = (_e624 * _e625);
    let _e628 = unnamed_1.camera;
    let _e630 = world;
    param_174 = (_e628.xyz - _e630);
    let _e632 = n_15;
    param_175 = _e632;
    let _e633 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    v_9 = _e633;
    let _e635 = unnamed_1.sun;
    param_176 = _e635.xyz;
    param_177 = vec3<f32>(0f, 0f, 0f);
    let _e637 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    l_4 = _e637;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5886_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e641 = unnamed.cascadeView[3u];
        phi_5886_ = (_e641 < 0.5f);
    }
    let _e644 = phi_5886_;
    phi_5894_ = _e644;
    if !(_e644) {
        let _e646 = n_15;
        let _e647 = l_4;
        phi_5894_ = (dot(_e646, _e647) > 0f);
    }
    let _e651 = phi_5894_;
    let _e652 = translucent;
    let _e653 = (_e651 || _e652);
    phi_5902_ = _e653;
    if !(_e653) {
        let _e655 = debugView_u0028_();
        phi_5902_ = (_e655 == 9i);
    }
    let _e658 = phi_5902_;
    if _e658 {
        let _e659 = surfaceNormal;
        param_178 = _e659;
        let _e660 = n_15;
        param_179 = _e660;
        let _e661 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_178), (&param_179));
        let _e662 = translucent;
        phi_5917_ = _e662;
        if _e662 {
            let _e663 = n_15;
            let _e664 = l_4;
            phi_5917_ = (dot(_e663, _e664) < 0f);
        }
        let _e668 = phi_5917_;
        if _e668 {
            let _e671 = unnamed_1.drawThin[3u];
            local_21 = _e671;
        } else {
            local_21 = 0f;
        }
        param_180 = _e661;
        let _e672 = dpdx_3;
        param_181 = _e672;
        let _e673 = dpdy_3;
        param_182 = _e673;
        let _e674 = depthSlope_1;
        param_183 = _e674;
        let _e675 = local_21;
        param_184 = _e675;
        let _e676 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
        shadow_1 = _e676;
        let _e677 = shadow_1;
        if (_e677 > 0f) {
            let _e679 = shadedBase;
            param_185 = _e679;
            let _e680 = metallic_4;
            param_186 = _e680;
            let _e681 = roughness_6;
            param_187 = _e681;
            param_188 = 1f;
            let _e682 = n_15;
            param_189 = _e682;
            let _e683 = v_9;
            param_190 = _e683;
            let _e684 = l_4;
            param_191 = _e684;
            let _e685 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
            direct_1 = _e685;
            let _e686 = translucent;
            if _e686 {
                let _e687 = farBase;
                let _e688 = n_15;
                let _e689 = l_4;
                let _e695 = direct_1;
                direct_1 = (_e695 + (_e687 * (0.96f * max(-(dot(_e688, _e689)), 0f))));
            }
            let _e699 = unnamed.skyLight[0i];
            let _e701 = shadow_1;
            let _e703 = direct_1;
            direct_1 = (_e703 * (_e699.xyz * _e701));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e708 = unnamed.localLights[0i][0u];
    clustered = (_e708 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e710 = clustered;
    if _e710 {
        let _e713 = unnamed.localLights[1i];
        grid_3 = _e713;
        let _e716 = unnamed.localLights[2i];
        slices = _e716;
        let _e717 = screenPosition;
        let _e720 = screenPosition[2u];
        ndc_5 = (_e717.xy / vec2(_e720));
        let _e723 = ndc_5;
        let _e727 = grid_3;
        let _e731 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e723 * 0.5f) + vec2(0.5f)) * _e727.xy)), vec2<f32>(0f, 0f), (_e731.xy - vec2(1f))));
        let _e737 = world;
        let _e739 = unnamed_1.camera;
        range_1 = length((_e737 - _e739.xyz));
        let _e743 = range_1;
        let _e745 = slices[0u];
        if (_e743 <= _e745) {
            local_22 = 0i;
        } else {
            let _e747 = range_1;
            let _e749 = slices[0u];
            let _e753 = slices[1u];
            local_22 = i32(floor((log((_e747 / _e749)) * _e753)));
        }
        let _e757 = local_22;
        slice = _e757;
        let _e758 = slice;
        let _e760 = grid_3[2u];
        if (_e758 < i32(_e760)) {
            let _e763 = slice;
            let _e765 = grid_3[1u];
            let _e769 = tile_4[1u];
            let _e772 = grid_3[0u];
            let _e776 = tile_4[0u];
            cluster = ((((_e763 * i32(_e765)) + _e769) * i32(_e772)) + _e776);
            let _e779 = grid_3[3u];
            let _e781 = cluster;
            param_192 = (i32(_e779) + (_e781 / 2i));
            let _e784 = lightTexel_u0028_i1_u003b((&param_192));
            ranges = _e784;
            let _e785 = cluster;
            if ((_e785 & 1i) == 0i) {
                let _e788 = ranges;
                local_23 = _e788.xy;
            } else {
                let _e790 = ranges;
                local_23 = _e790.zw;
            }
            let _e792 = local_23;
            entry = _e792;
            let _e794 = entry[0u];
            first_2 = i32(_e794);
            let _e797 = entry[1u];
            count_4 = i32(_e797);
        }
    }
    k_2 = 0i;
    loop {
        let _e799 = k_2;
        let _e800 = count_4;
        if (_e799 < _e800) {
            let _e802 = first_2;
            let _e803 = k_2;
            item = (_e802 + _e803);
            let _e808 = unnamed.localLights[2i][2u];
            let _e810 = item;
            param_193 = (i32(_e808) + (_e810 / 4i));
            let _e813 = lightTexel_u0028_i1_u003b((&param_193));
            let _e814 = item;
            let _e815 = (_e814 & 3i);
            i_7 = i32(select(select(select(_e813[0i], _e813[1i], (1i == _e815)), _e813[2i], (2i == _e815)), _e813[3i], (3i == _e815)));
            let _e831 = i_7;
            offset_12 = (4i * _e831);
            let _e833 = offset_12;
            param_194 = _e833;
            let _e834 = lightTexel_u0028_i1_u003b((&param_194));
            source = _e834;
            let _e835 = offset_12;
            param_195 = (_e835 + 1i);
            let _e837 = lightTexel_u0028_i1_u003b((&param_195));
            intensity_1 = _e837;
            let _e838 = intensity_1;
            if !(any((_e838.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e843 = source;
            let _e845 = world;
            delta = (_e843.xyz - _e845);
            let _e847 = delta;
            let _e848 = delta;
            d2_ = dot(_e847, _e848);
            let _e851 = source[3u];
            let _e853 = source[3u];
            r2_ = (_e851 * _e853);
            let _e855 = d2_;
            let _e857 = d2_;
            let _e858 = r2_;
            if ((_e855 <= 0.00000000000000000001f) || (_e857 >= _e858)) {
                continue;
            }
            let _e861 = delta;
            let _e862 = d2_;
            toward = (_e861 * inverseSqrt(_e862));
            let _e865 = n_15;
            let _e866 = toward;
            let _e869 = translucent;
            if ((dot(_e865, _e866) <= 0f) && !(_e869)) {
                continue;
            }
            let _e872 = d2_;
            let _e873 = r2_;
            ratio = (_e872 / _e873);
            let _e875 = ratio;
            let _e876 = ratio;
            cutoff = max(0f, (1f - (_e875 * _e876)));
            let _e880 = cutoff;
            let _e881 = cutoff;
            let _e883 = d2_;
            attenuation = ((_e880 * _e881) / max(_e883, 0.0001f));
            let _e887 = intensity_1[3u];
            spot_1 = (_e887 > 0.5f);
            let _e889 = offset_12;
            param_196 = (_e889 + 2i);
            let _e891 = lightTexel_u0028_i1_u003b((&param_196));
            cone = _e891;
            let _e892 = offset_12;
            param_197 = (_e892 + 3i);
            let _e894 = lightTexel_u0028_i1_u003b((&param_197));
            settings_1 = _e894;
            let _e895 = spot_1;
            if _e895 {
                let _e896 = cone;
                let _e898 = toward;
                angle = dot(_e896.xyz, -(_e898));
                let _e901 = angle;
                let _e903 = cone[3u];
                if (_e901 <= _e903) {
                    continue;
                }
                let _e906 = settings_1[0u];
                let _e908 = cone[3u];
                if (_e906 > _e908) {
                    let _e911 = cone[3u];
                    let _e913 = settings_1[0u];
                    let _e914 = angle;
                    let _e916 = attenuation;
                    attenuation = (_e916 * smoothstep(_e911, _e913, _e914));
                }
            }
            let _e919 = settings_1[1u];
            if (_e919 > 0.5f) {
                let _e921 = d2_;
                let _e924 = settings_1[1u];
                param_198 = _e924;
                let _e925 = spot_1;
                param_199 = _e925;
                let _e926 = source;
                param_200 = _e926.xyz;
                let _e928 = toward;
                param_201 = _e928;
                param_202 = sqrt(_e921);
                let _e930 = cone[3u];
                param_203 = _e930;
                let _e931 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203));
                let _e932 = attenuation;
                attenuation = (_e932 * _e931);
            }
            let _e934 = shadedBase;
            param_204 = _e934;
            let _e935 = metallic_4;
            param_205 = _e935;
            let _e936 = roughness_6;
            param_206 = _e936;
            let _e938 = settings_1[3u];
            param_207 = _e938;
            let _e939 = n_15;
            param_208 = _e939;
            let _e940 = v_9;
            param_209 = _e940;
            let _e941 = toward;
            param_210 = _e941;
            let _e942 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
            reflected = _e942;
            let _e943 = translucent;
            if _e943 {
                let _e944 = farBase;
                let _e945 = n_15;
                let _e946 = toward;
                let _e952 = reflected;
                reflected = (_e952 + (_e944 * (0.96f * max(-(dot(_e945, _e946)), 0f))));
            }
            let _e954 = reflected;
            let _e955 = intensity_1;
            let _e958 = attenuation;
            let _e961 = direct_1;
            direct_1 = (_e961 + ((_e954 * _e955.xyz) * (_e958 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e963 = k_2;
            k_2 = (_e963 + 1i);
        }
    }
    let _e965 = shadedBase;
    param_211 = _e965;
    let _e966 = metallic_4;
    param_212 = _e966;
    let _e967 = roughness_6;
    param_213 = _e967;
    let _e968 = ao_3;
    param_214 = _e968;
    let _e969 = n_15;
    param_215 = _e969;
    let _e970 = v_9;
    param_216 = _e970;
    let _e971 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
    let _e972 = param_217;
    reflection_2 = _e972;
    ambient_1 = _e971;
    let _e973 = translucent;
    if _e973 {
        let _e974 = n_15;
        let _e976 = farBase;
        param_218 = _e976;
        param_219 = 0f;
        param_220 = 1f;
        let _e977 = ao_3;
        param_221 = _e977;
        param_222 = -(_e974);
        let _e978 = v_9;
        param_223 = _e978;
        let _e979 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        let _e980 = param_224;
        mirrored = _e980;
        behind_1 = _e979;
        let _e981 = behind_1;
        let _e982 = mirrored;
        let _e984 = ambient_1;
        ambient_1 = (_e984 + (_e981 - _e982));
    }
    let _e986 = shadedBase;
    param_225 = _e986;
    let _e987 = metallic_4;
    param_226 = _e987;
    let _e988 = ao_3;
    param_227 = _e988;
    let _e989 = n_15;
    param_228 = _e989;
    let _e990 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_225), (&param_226), (&param_227), (&param_228));
    flash_1 = _e990;
    let _e991 = debugView_u0028_();
    view_1 = _e991;
    let _e992 = view_1;
    if (_e992 != 0i) {
        let _e994 = direct_1;
        let _e995 = flash_1;
        let _e999 = unnamed_1.sun[3u];
        let _e1001 = ambient_1;
        let _e1002 = reflection_2;
        let _e1006 = unnamed_1.sun[3u];
        let _e1008 = reflection_2;
        let _e1011 = unnamed_1.sun[3u];
        let _e1013 = view_1;
        param_229 = _e1013;
        let _e1014 = base_5;
        param_230 = _e1014.xyz;
        let _e1016 = n_15;
        param_231 = _e1016;
        let _e1017 = roughness_6;
        param_232 = _e1017;
        param_233 = ((_e994 + _e995) * _e999);
        param_234 = ((_e1001 - _e1002) * _e1006);
        param_235 = (_e1008 * _e1011);
        let _e1018 = shadow_1;
        param_236 = _e1018;
        let _e1019 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235), (&param_236));
        return _e1019;
    }
    let _e1020 = flash_1;
    let _e1021 = ambient_1;
    ambient_1 = (_e1021 + _e1020);
    let _e1023 = direct_1;
    let _e1024 = ambient_1;
    let _e1026 = emission;
    param_237 = ((_e1023 + _e1024) + _e1026);
    let _e1028 = applyHaze_u0028_vf3_u003b((&param_237));
    let _e1031 = unnamed_1.sun[3u];
    radiance = (_e1028 * _e1031);
    let _e1034 = surfaceMode[1u];
    if (_e1034 > 0.5f) {
        let _e1036 = radiance;
        let _e1039 = clamp(_e1036, vec3(0f), vec3(65504f));
        let _e1041 = base_5[3u];
        return vec4<f32>(_e1039.x, _e1039.y, _e1039.z, _e1041);
    }
    let _e1046 = radiance;
    param_238 = _e1046;
    let _e1047 = linearToSrgb_u0028_vf3_u003b((&param_238));
    let _e1049 = base_5[3u];
    return vec4<f32>(_e1047.x, _e1047.y, _e1047.z, _e1049);
}

fn impostorOrder_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> f32 {
    var cell_3: vec3<i32>;
    var h_4: u32;

    let _e309 = (*p_14);
    let _e312 = unnamed_1.impostorTile[0u];
    let _e316 = unnamed_1.impostorCenter[3u];
    cell_3 = (vec3<i32>(floor(((_e309 * _e312) / vec3((6f * _e316))))) + vec3(512i));
    let _e325 = cell_3[0u];
    let _e329 = cell_3[1u];
    let _e334 = cell_3[2u];
    h_4 = (((bitcast<u32>(_e325) * 2654435761u) ^ (bitcast<u32>(_e329) * 2246822519u)) ^ (bitcast<u32>(_e334) * 3266489917u));
    let _e338 = h_4;
    let _e339 = h_4;
    h_4 = ((_e338 ^ (_e339 >> u32(15i))) * 2146121005u);
    let _e344 = h_4;
    let _e345 = h_4;
    h_4 = ((_e344 ^ (_e345 >> u32(14i))) * 2221713035u);
    let _e350 = h_4;
    let _e351 = h_4;
    return (f32(((_e350 ^ (_e351 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_5: ptr<function, vec2<f32>>, cell_4: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e310 = (*lod);
    let _e315 = unnamed_1.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e310)))) / _e315.xy);
    let _e319 = (*cell_4);
    let _e320 = (*at_5);
    let _e321 = inset;
    let _e322 = inset;
    let _e329 = unnamed_1.impostorShape[1u];
    let _e332 = unnamed_1.impostorShape[2u];
    let _e335 = unnamed_1.impostorTile[3u];
    return ((_e319 + clamp(_e320, _e321, (vec2(1f) - _e322))) / vec2<f32>(_e329, (_e332 * (1f + _e335))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_5: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_9: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_1: f32;
    var wide: f32;
    var tall: f32;
    var size_5: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_6: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_7: vec2<f32>;
    var depth_2: f32;
    var param_239: vec2<f32>;
    var param_240: vec2<f32>;
    var param_241: f32;
    var reach_2: f32;
    var place_1: vec2<f32>;
    var param_242: vec2<f32>;
    var param_243: vec2<f32>;
    var param_244: f32;
    var base_6: vec4<f32>;
    var order: f32;
    var param_245: vec3<f32>;
    var param_246: vec2<f32>;
    var param_247: vec2<f32>;
    var param_248: f32;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var rough: vec4<f32>;
    var turned: f32;
    var leaf: vec3<f32>;
    var phi_6779_: bool;
    var phi_6813_: bool;
    var phi_6819_: bool;
    var phi_6837_: bool;
    var phi_6847_: bool;

    let _e345 = (*view_2)[3u];
    if (_e345 <= 0f) {
        return;
    }
    let _e347 = (*view_2);
    d_9 = _e347.xyz;
    let _e350 = d_9[2u];
    let _e352 = d_9[0u];
    right = normalize(vec3<f32>(_e350, 0f, -(_e352)));
    let _e356 = d_9;
    let _e357 = right;
    up_1 = cross(_e356, _e357);
    let _e359 = d_9;
    level_1 = length(_e359.xz);
    let _e364 = unnamed_1.impostorCenter[3u];
    wide = _e364;
    let _e367 = unnamed_1.impostorShape[0u];
    tall = _e367;
    let _e368 = wide;
    let _e369 = tall;
    let _e370 = level_1;
    let _e372 = wide;
    let _e374 = d_9[1u];
    size_5 = vec2<f32>(_e368, ((_e369 * _e370) + (_e372 * _e374)));
    let _e378 = wide;
    let _e379 = level_1;
    let _e381 = tall;
    let _e383 = d_9[1u];
    deep = ((_e378 * _e379) + (_e381 * _e383));
    let _e386 = (*toward_1);
    let _e387 = d_9;
    lean = max(dot(_e386, _e387), 0.3f);
    let _e390 = cardPoint_1;
    let _e391 = right;
    let _e393 = cardPoint_1;
    let _e394 = up_1;
    at_6 = vec2<f32>(dot(_e390, _e391), dot(_e393, _e394));
    let _e397 = (*toward_1);
    let _e398 = right;
    let _e400 = (*toward_1);
    let _e401 = up_1;
    along_1 = vec2<f32>(dot(_e397, _e398), dot(_e400, _e401));
    let _e404 = at_6;
    let _e406 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e404) / _e406));
    let _e409 = uv_7;
    param_239 = _e409;
    let _e410 = (*cell_5);
    param_240 = _e410;
    let _e411 = (*lod_1);
    param_241 = _e411;
    let _e412 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_239), (&param_240), (&param_241));
    let _e413 = (*lod_1);
    let _e414 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e412, _e413);
    depth_2 = ((_e414.z * 2f) - 1f);
    let _e418 = depth_2;
    let _e419 = deep;
    let _e421 = cardPoint_1;
    let _e422 = d_9;
    let _e425 = lean;
    reach_2 = (((_e418 * _e419) - dot(_e421, _e422)) / _e425);
    let _e427 = at_6;
    let _e428 = along_1;
    let _e429 = reach_2;
    let _e433 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e427 + (_e428 * _e429))) / _e433));
    let _e436 = uv_7;
    let _e438 = any((_e436 < vec2<f32>(0f, 0f)));
    phi_6779_ = _e438;
    if !(_e438) {
        let _e440 = uv_7;
        phi_6779_ = any((_e440 > vec2<f32>(1f, 1f)));
    }
    let _e444 = phi_6779_;
    if _e444 {
        return;
    }
    let _e445 = uv_7;
    place_1 = _e445;
    let _e446 = uv_7;
    param_242 = _e446;
    let _e447 = (*cell_5);
    param_243 = _e447;
    let _e448 = (*lod_1);
    param_244 = _e448;
    let _e449 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_242), (&param_243), (&param_244));
    uv_7 = _e449;
    let _e450 = uv_7;
    let _e451 = (*lod_1);
    let _e452 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e450, _e451);
    base_6 = _e452;
    order = 0f;
    let _e454 = cardAutumn_1[3u];
    let _e455 = (_e454 < 1f);
    phi_6813_ = _e455;
    if !(_e455) {
        let _e458 = viewColumns_1[3u];
        phi_6813_ = (_e458 > 0f);
    }
    let _e461 = phi_6813_;
    phi_6819_ = _e461;
    if _e461 {
        let _e463 = base_6[3u];
        phi_6819_ = (_e463 > 0f);
    }
    let _e466 = phi_6819_;
    if _e466 {
        let _e467 = cardPoint_1;
        let _e468 = (*toward_1);
        let _e469 = reach_2;
        param_245 = (_e467 + (_e468 * _e469));
        let _e472 = impostorOrder_u0028_vf3_u003b((&param_245));
        order = _e472;
    }
    let _e474 = cardAutumn_1[3u];
    let _e475 = (_e474 < 1f);
    phi_6837_ = _e475;
    if _e475 {
        let _e477 = base_6[3u];
        phi_6837_ = (_e477 > 0f);
    }
    let _e480 = phi_6837_;
    phi_6847_ = _e480;
    if _e480 {
        let _e481 = order;
        let _e485 = cardAutumn_1[3u];
        phi_6847_ = (((_e481 * 0.998f) + 0.001f) >= _e485);
    }
    let _e488 = phi_6847_;
    if _e488 {
        let _e489 = (*cell_5);
        let _e492 = unnamed_1.impostorShape[2u];
        let _e495 = place_1;
        param_246 = _e495;
        param_247 = (_e489 + vec2<f32>(0f, _e492));
        let _e496 = (*lod_1);
        param_248 = _e496;
        let _e497 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_246), (&param_247), (&param_248));
        uv_7 = _e497;
        let _e498 = uv_7;
        let _e499 = (*lod_1);
        let _e500 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e498, _e499);
        base_6 = _e500;
    }
    let _e502 = (*view_2)[3u];
    let _e504 = base_6[3u];
    weight_1 = (_e502 * _e504);
    let _e506 = weight_1;
    if (_e506 <= 0f) {
        return;
    }
    let _e508 = weight_1;
    let _e510 = (*sum).alpha;
    (*sum).alpha = (_e510 + _e508);
    let _e513 = uv_7;
    let _e514 = (*lod_1);
    let _e515 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e513, _e514);
    shape_1 = _e515;
    let _e516 = shape_1;
    tilt = ((_e516.xy * 2f) - vec2(1f));
    let _e521 = uv_7;
    let _e522 = (*lod_1);
    let _e525 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e521, max((_e522 - 1f), 0f));
    rough = _e525;
    let _e527 = viewColumns_1[3u];
    let _e529 = viewRows_1[3u];
    if ((_e527 + _e529) > 0f) {
        let _e533 = viewColumns_1[3u];
        let _e535 = order;
        turned = clamp(((_e533 * 1.6f) - (0.6f * (1f - _e535))), 0f, 1f);
        let _e541 = viewRows_1[3u];
        let _e544 = cardAutumn_1;
        let _e546 = turned;
        leaf = mix(mix(vec3<f32>(1f, 1f, 1f), vec3<f32>(1.45f, 1.3f, 0.7f), vec3(_e541)), _e544.xyz, vec3(_e546));
        let _e549 = leaf;
        let _e551 = rough[3u];
        let _e554 = base_6;
        let _e556 = (_e554.xyz * mix(vec3<f32>(1f, 1f, 1f), _e549, vec3(_e551)));
        base_6[0u] = _e556.x;
        base_6[1u] = _e556.y;
        base_6[2u] = _e556.z;
    }
    let _e563 = weight_1;
    let _e564 = base_6;
    let _e568 = (*sum).color;
    (*sum).color = (_e568 + (_e564.xyz * _e563));
    let _e571 = weight_1;
    let _e572 = right;
    let _e574 = tilt[0u];
    let _e576 = up_1;
    let _e578 = tilt[1u];
    let _e581 = d_9;
    let _e582 = tilt;
    let _e583 = tilt;
    let _e592 = (*sum).normal;
    (*sum).normal = (_e592 + ((((_e572 * _e574) + (_e576 * _e578)) + (_e581 * sqrt(max(0f, (1f - dot(_e582, _e583)))))) * _e571));
    let _e595 = weight_1;
    let _e596 = rough;
    let _e597 = _e596.xyz;
    let _e599 = shape_1[3u];
    let _e606 = (*sum).material;
    (*sum).material = (_e606 + (vec4<f32>(_e597.x, _e597.y, _e597.z, _e599) * _e595));
    let _e609 = weight_1;
    let _e610 = reach_2;
    let _e613 = (*sum).reach;
    (*sum).reach = (_e613 + (_e609 * _e610));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_249: vec4<f32>;
    var param_250: vec2<f32>;
    var param_251: vec3<f32>;
    var param_252: f32;
    var param_253: ImpostorPoint;
    var param_254: vec4<f32>;
    var param_255: vec2<f32>;
    var param_256: vec3<f32>;
    var param_257: f32;
    var param_258: ImpostorPoint;
    var param_259: vec4<f32>;
    var param_260: vec2<f32>;
    var param_261: vec3<f32>;
    var param_262: f32;
    var param_263: ImpostorPoint;
    var share_1: f32;

    let _e333 = unnamed_1.impostorTile;
    let _e338 = unnamed_1.impostorCenter[3u];
    let _e341 = unnamed_1.impostorShape[0u];
    texels = ((_e333.xy * 0.5f) / vec2<f32>(_e338, _e341));
    let _e344 = cardPoint_1;
    let _e345 = dpdx(_e344);
    dx_1 = _e345;
    let _e346 = cardPoint_1;
    let _e347 = dpdy(_e346);
    dy_1 = _e347;
    let _e348 = dx_1;
    let _e349 = dx_1;
    let _e351 = dy_1;
    let _e352 = dy_1;
    let _e359 = texels[0u];
    let _e361 = texels[1u];
    let _e368 = unnamed_1.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e348, _e349), dot(_e351, _e352)), 0.000000000001f))) + log2(max(_e359, _e361))) - 0.5f), 0f, _e368);
    let _e370 = cardEye_1;
    let _e371 = cardPoint_1;
    toward_2 = normalize((_e370 - _e371));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e375 = viewColumns_1[0u];
    let _e377 = viewRows_1[0u];
    let _e379 = view0_1;
    param_249 = _e379;
    param_250 = vec2<f32>(_e375, _e377);
    let _e380 = toward_2;
    param_251 = _e380;
    let _e381 = lod_2;
    param_252 = _e381;
    let _e382 = sum_1;
    param_253 = _e382;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_249), (&param_250), (&param_251), (&param_252), (&param_253));
    let _e383 = param_253;
    sum_1 = _e383;
    let _e385 = sum_1.alpha;
    let _e387 = view1_1[3u];
    let _e390 = view2_1[3u];
    if (((_e385 + _e387) + _e390) >= 0.49f) {
        let _e394 = viewColumns_1[1u];
        let _e396 = viewRows_1[1u];
        let _e398 = view1_1;
        param_254 = _e398;
        param_255 = vec2<f32>(_e394, _e396);
        let _e399 = toward_2;
        param_256 = _e399;
        let _e400 = lod_2;
        param_257 = _e400;
        let _e401 = sum_1;
        param_258 = _e401;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_254), (&param_255), (&param_256), (&param_257), (&param_258));
        let _e402 = param_258;
        sum_1 = _e402;
    }
    let _e404 = sum_1.alpha;
    let _e406 = view2_1[3u];
    if ((_e404 + _e406) >= 0.49f) {
        let _e410 = viewColumns_1[2u];
        let _e412 = viewRows_1[2u];
        let _e414 = view2_1;
        param_259 = _e414;
        param_260 = vec2<f32>(_e410, _e412);
        let _e415 = toward_2;
        param_261 = _e415;
        let _e416 = lod_2;
        param_262 = _e416;
        let _e417 = sum_1;
        param_263 = _e417;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_259), (&param_260), (&param_261), (&param_262), (&param_263));
        let _e418 = param_263;
        sum_1 = _e418;
    }
    let _e420 = sum_1.alpha;
    share_1 = (1f / max(_e420, 0.001f));
    let _e424 = sum_1.color;
    let _e425 = share_1;
    (*color) = (_e424 * _e425);
    let _e428 = sum_1.normal;
    (*normal_1) = _e428;
    let _e430 = sum_1.material;
    let _e431 = share_1;
    (*material) = (_e430 * _e431);
    let _e433 = cardPoint_1;
    let _e434 = toward_2;
    let _e436 = sum_1.reach;
    let _e437 = share_1;
    (*point) = (_e433 + (_e434 * (_e436 * _e437)));
    let _e442 = sum_1.alpha;
    return _e442;
}

fn main_1() {
    var facing_1: vec3<f32>;
    var local_24: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec4<f32>;
    var param_267: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;

    snowCover = 0f;
    let _e316 = gl_FragCoord_1;
    let _e319 = unnamed_1.pixelToNdc;
    let _e323 = unnamed_1.pixelToNdc;
    let _e325 = ((_e316.xy * _e319.xy) + _e323.zw);
    let _e328 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e325.x, _e325.y, 1f, _e328);
    let _e333 = unnamed_1.drawMaterial;
    surfaceMode = _e333;
    let _e335 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e335;
    let _e337 = unnamed_1.drawRegion;
    mapRegion = _e337;
    let _e338 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_264), (&param_265), (&param_266), (&param_267));
    let _e339 = param_264;
    albedo[0u] = _e339.x;
    albedo[1u] = _e339.y;
    albedo[2u] = _e339.z;
    let _e346 = param_265;
    facing_1 = _e346;
    let _e347 = param_266;
    bakedMaterial = _e347;
    let _e348 = param_267;
    local_24 = _e348;
    if (_e338 < 0.49f) {
        discard;
    }
    let _e350 = albedo;
    let _e352 = instanceTint_1;
    let _e353 = (_e350.xyz * _e352);
    albedo = vec4<f32>(_e353.x, _e353.y, _e353.z, 1f);
    let _e358 = turn0_1;
    let _e359 = _e358.xyz;
    let _e360 = turn1_1;
    let _e361 = _e360.xyz;
    let _e362 = turn2_1;
    let _e363 = _e362.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e359.x, _e359.y, _e359.z), vec3<f32>(_e361.x, _e361.y, _e361.z), vec3<f32>(_e363.x, _e363.y, _e363.z));
    let _e378 = turn0_1[3u];
    let _e380 = turn1_1[3u];
    let _e382 = turn2_1[3u];
    let _e384 = turn;
    let _e386 = unnamed_1.impostorCenter;
    let _e388 = local_24;
    let _e392 = swayed_1;
    world = ((vec3<f32>(_e378, _e380, _e382) + (_e384 * (_e386.xyz + _e388))) + _e392);
    let _e395 = turn[0];
    let _e397 = turn[0];
    let _e400 = turn[1];
    let _e402 = turn[1];
    let _e405 = turn[2];
    let _e407 = turn[2];
    lengths = vec3<f32>(dot(_e395, _e397), dot(_e400, _e402), dot(_e405, _e407));
    let _e410 = turn;
    let _e411 = facing_1;
    let _e412 = lengths;
    param_268 = (_e410 * (_e411 / max(_e412, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_269 = vec3<f32>(0f, 1f, 0f);
    let _e416 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_268), (&param_269));
    surfaceNormal = _e416;
    let _e417 = physicalColor_u0028_();
    pixel = _e417;
    let _e418 = debugView_u0028_();
    if (_e418 == 0i) {
        let _e420 = softEdge_u0028_();
        let _e422 = pixel[3u];
        pixel[3u] = (_e422 * _e420);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_15: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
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
    var phi_1356_: bool;
    var phi_1402_: bool;
    var phi_1534_: bool;
    var phi_1541_: bool;

    let _e339 = unnamed.cascadeSettings[2u];
    reach_3 = _e339;
    let _e340 = reach_3;
    let _e342 = (NO_CONTACT_SHADOWS || (_e340 <= 0f));
    phi_1356_ = _e342;
    if !(_e342) {
        let _e344 = (*n_16);
        let _e345 = (*l_5);
        phi_1356_ = (dot(_e344, _e345) <= 0f);
    }
    let _e349 = phi_1356_;
    if _e349 {
        return 1f;
    }
    let _e350 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e350));
    let _e354 = unnamed.cameraViewProjection;
    let _e355 = (*p_15);
    origin_2 = (_e354 * vec4<f32>(_e355.x, _e355.y, _e355.z, 1f));
    let _e362 = unnamed.cameraViewProjection;
    let _e363 = (*l_5);
    let _e364 = reach_3;
    let _e365 = (_e363 * _e364);
    delta_1 = (_e362 * vec4<f32>(_e365.x, _e365.y, _e365.z, 0f));
    let _e371 = origin_2;
    let _e372 = delta_1;
    end = (_e371 + _e372);
    let _e375 = origin_2[3u];
    let _e376 = (_e375 <= 0f);
    phi_1402_ = _e376;
    if !(_e376) {
        let _e379 = end[3u];
        phi_1402_ = (_e379 <= 0f);
    }
    let _e382 = phi_1402_;
    if _e382 {
        return 1f;
    }
    let _e383 = origin_2;
    let _e386 = origin_2[3u];
    screen = (_e383.xy / vec2(_e386));
    let _e389 = end;
    let _e392 = end[3u];
    let _e395 = screen;
    let _e397 = size_6;
    pixels = length((((_e389.xy / vec2(_e392)) - _e395) * (_e397 * 0.5f)));
    let _e401 = pixels;
    if (_e401 <= 1f) {
        return 1f;
    }
    let _e403 = pixels;
    weight_2 = smoothstep(1f, 4f, _e403);
    let _e405 = (*dpdx_4);
    let _e406 = (*dpdy_4);
    plane_12 = cross(_e405, _e406);
    let _e408 = plane_12;
    let _e409 = plane_12;
    area = dot(_e408, _e409);
    let _e411 = area;
    if (_e411 > 0.00000000000000000001f) {
        let _e413 = plane_12;
        let _e414 = area;
        local_25 = (_e413 * inverseSqrt(_e414));
    } else {
        let _e417 = (*n_16);
        local_25 = _e417;
    }
    let _e418 = local_25;
    plane_12 = _e418;
    let _e419 = plane_12;
    let _e420 = (*l_5);
    if (dot(_e419, _e420) < 0f) {
        let _e423 = plane_12;
        plane_12 = -(_e423);
    }
    let _e425 = reach_3;
    let _e427 = (*dpdx_4);
    let _e429 = (*dpdy_4);
    clearance = max((0.01f * _e425), (0.1f * min(length(_e427), length(_e429))));
    let _e434 = origin_2;
    let _e436 = unnamed.cameraViewProjection;
    let _e437 = plane_12;
    let _e438 = reach_3;
    let _e440 = (_e437 * (0.02f * _e438));
    start_1 = (_e434 + (_e436 * vec4<f32>(_e440.x, _e440.y, _e440.z, 0f)));
    k_3 = 1i;
    loop {
        let _e447 = k_3;
        if (_e447 <= 8i) {
            let _e449 = k_3;
            t_3 = (f32(_e449) / 8f);
            let _e452 = start_1;
            let _e453 = delta_1;
            let _e454 = t_3;
            clip_4 = (_e452 + (_e453 * _e454));
            let _e458 = clip_4[3u];
            if (_e458 <= 0f) {
                break;
            }
            let _e460 = clip_4;
            let _e463 = clip_4[3u];
            ndc_6 = (_e460.xyz / vec3(_e463));
            let _e466 = ndc_6;
            let _e470 = any((abs(_e466.xy) > vec2<f32>(1f, 1f)));
            phi_1534_ = _e470;
            if !(_e470) {
                let _e473 = ndc_6[2u];
                phi_1534_ = (_e473 < 0f);
            }
            let _e476 = phi_1534_;
            phi_1541_ = _e476;
            if !(_e476) {
                let _e479 = ndc_6[2u];
                phi_1541_ = (_e479 > 1f);
            }
            let _e482 = phi_1541_;
            if _e482 {
                break;
            }
            let _e483 = ndc_6;
            let _e488 = size_6;
            let _e490 = size_6;
            let _e497 = size_6;
            uv_8 = ((floor(clamp((((_e483.xy * 0.5f) + vec2(0.5f)) * _e488), vec2<f32>(0f, 0f), (_e490 - vec2(1f)))) + vec2(0.5f)) / _e497);
            let _e499 = uv_8;
            center_2 = ((_e499 * 2f) - vec2(1f));
            let _e504 = uv_8[1u];
            uv_8[1u] = (1f - _e504);
            let _e507 = uv_8;
            let _e508 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e507, 0f);
            d_10 = _e508.x;
            let _e510 = d_10;
            let _e512 = ndc_6[2u];
            if (_e510 >= _e512) {
                continue;
            }
            let _e514 = uv_8;
            let _e515 = size_6;
            let _e517 = gl_FragCoord_1;
            offset_13 = ((_e514 * _e515) - _e517.xy);
            let _e521 = gl_FragCoord_1[2u];
            let _e522 = (*depthSlope_2);
            let _e523 = offset_13;
            expected = (_e521 + dot(_e522, _e523));
            let _e526 = d_10;
            let _e527 = expected;
            let _e531 = offset_13[0u];
            let _e535 = offset_13[1u];
            if (abs((_e526 - _e527)) <= (0.0000004f * ((1f + abs(_e531)) + abs(_e535)))) {
                continue;
            }
            let _e541 = unnamed.cameraInverse;
            let _e542 = center_2;
            let _e543 = d_10;
            hit_2 = (_e541 * vec4<f32>(_e542.x, _e542.y, _e543, 1f));
            let _e549 = hit_2[3u];
            let _e550 = hit_2;
            let _e553 = (_e550.xyz / vec3(_e549));
            hit_2[0u] = _e553.x;
            hit_2[1u] = _e553.y;
            hit_2[2u] = _e553.z;
            let _e560 = hit_2;
            let _e562 = (*p_15);
            let _e564 = plane_12;
            let _e566 = clearance;
            if (dot((_e560.xyz - _e562), _e564) <= _e566) {
                continue;
            }
            let _e568 = (*p_15);
            let _e569 = plane_12;
            let _e571 = (*l_5);
            let _e572 = t_3;
            let _e575 = reach_3;
            q_15 = (_e568 + (((_e569 * 0.02f) + (_e571 * _e572)) * _e575));
            let _e579 = unnamed_1.camera;
            let _e581 = q_15;
            let _e584 = unnamed_1.camera;
            let _e586 = hit_2;
            gap_2 = (distance(_e579.xyz, _e581) - distance(_e584.xyz, _e586.xyz));
            let _e590 = gap_2;
            let _e591 = reach_3;
            let _e594 = gap_2;
            let _e595 = reach_3;
            if ((_e590 > (0.01f * _e591)) && (_e594 < _e595)) {
                let _e598 = k_3;
                let _e602 = weight_2;
                return mix(1f, (f32((_e598 - 1i)) / 8f), _e602);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e604 = k_3;
            k_3 = (_e604 + 1i);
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
