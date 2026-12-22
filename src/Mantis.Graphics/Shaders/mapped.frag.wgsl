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
@id(8) override NO_TRANSMISSION: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;

var<private> mapRegion_1: vec4<f32>;
var<private> coord_1: vec4<f32>;
var<private> gl_FrontFacing_1: bool;
@group(1) @binding(0)
var<uniform> unnamed: MantisDraw;
var<private> albedo_1: vec4<f32>;
@group(2) @binding(0)
var baseMapTexture: texture_2d<f32>;
@group(2) @binding(1)
var baseMapSampler: sampler;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed_1: LocalLighting;
@group(2) @binding(18)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(19)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> world_1: vec3<f32>;
var<private> shadowCoord_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceNormal_1: vec3<f32>;
@group(2) @binding(6)
var environmentMapTexture: texture_2d<f32>;
@group(2) @binding(7)
var environmentMapSampler: sampler;
@group(2) @binding(26)
var previousDepthTexture: texture_2d<f32>;
@group(2) @binding(27)
var previousDepthSampler: sampler;
@group(2) @binding(24)
var reflectionHistoryTexture: texture_2d<f32>;
@group(2) @binding(25)
var reflectionHistorySampler: sampler;
var<private> surfaceMode: vec4<f32>;
@group(2) @binding(22)
var ambientOcclusionTexture: texture_2d<f32>;
@group(2) @binding(23)
var ambientOcclusionSampler: sampler;
var<private> lightmapCoord_1: vec3<f32>;
@group(2) @binding(20)
var refractionColorTexture: texture_2d<f32>;
@group(2) @binding(21)
var refractionColorSampler: sampler;
@group(2) @binding(10)
var normalMapTexture: texture_2d<f32>;
@group(2) @binding(11)
var normalMapSampler: sampler;
@group(2) @binding(12)
var metalRoughMapTexture: texture_2d<f32>;
@group(2) @binding(13)
var metalRoughMapSampler: sampler;
@group(2) @binding(14)
var occlusionMapTexture: texture_2d<f32>;
@group(2) @binding(15)
var occlusionMapSampler: sampler;
@group(2) @binding(16)
var emissiveMapTexture: texture_2d<f32>;
@group(2) @binding(17)
var emissiveMapSampler: sampler;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> pixel: vec4<f32>;
var<private> pointSource_1: vec4<f32>;

fn softEdge_u0028_() -> f32 {
    var reach: f32;
    var ndc: vec2<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var behind: vec3<f32>;
    var gap: f32;
    var local: f32;

    let _e279 = screenPosition[3u];
    reach = _e279;
    let _e280 = reach;
    if (_e280 <= 0f) {
        return 1f;
    }
    let _e282 = screenPosition;
    let _e285 = screenPosition[2u];
    ndc = (_e282.xy / vec2(_e285));
    let _e288 = ndc;
    uv = ((_e288 * 0.5f) + vec2(0.5f));
    let _e293 = uv[1u];
    uv[1u] = (1f - _e293);
    let _e296 = uv;
    let _e297 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e296, 0f);
    d = _e297.x;
    let _e299 = d;
    if (_e299 >= 0.9999998f) {
        return 1f;
    }
    let _e302 = unnamed_1.cameraInverse;
    let _e303 = ndc;
    let _e304 = d;
    hit = (_e302 * vec4<f32>(_e303.x, _e303.y, _e304, 1f));
    let _e310 = hit[3u];
    let _e311 = hit;
    let _e314 = (_e311.xyz / vec3(_e310));
    hit[0u] = _e314.x;
    hit[1u] = _e314.y;
    hit[2u] = _e314.z;
    let _e321 = hit;
    let _e323 = world_1;
    behind = (_e321.xyz - _e323);
    let _e325 = behind;
    let _e326 = world_1;
    let _e328 = unnamed.camera;
    if (dot(_e325, (_e326 - _e328.xyz)) > 0f) {
        let _e333 = behind;
        local = length(_e333);
    } else {
        local = 0f;
    }
    let _e335 = local;
    gap = _e335;
    let _e336 = reach;
    let _e337 = gap;
    return smoothstep(0f, _e336, _e337);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e271 = mapRegion_1[3u];
    return ((i32(_e271) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e271 = (*c);
    (*c) = clamp(_e271, vec3(0f), vec3(1f));
    let _e275 = (*c);
    let _e280 = (*c);
    let _e282 = (*c);
    return select(((pow(_e275, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e280 * 12.92f), (_e282 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e271 = (*c_1);
    let _e277 = (*c_1);
    let _e280 = (*c_1);
    return select(pow(((_e271 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e277 / vec3(12.92f)), (_e280 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b(n: ptr<function, vec3<f32>>, v: ptr<function, vec3<f32>>, roughness: ptr<function, f32>) -> vec3<f32> {
    var size: vec2<f32>;
    var uv_1: vec2<f32>;
    var ray: vec3<f32>;
    var entry: vec4<f32>;
    var exitClip: vec4<f32>;
    var screenShift: vec2<f32>;
    var limit: vec2<f32>;
    var c_2: vec3<f32>;
    var blurTexels: f32;
    var step_: vec2<f32>;
    var local_1: vec3<f32>;
    var param: vec3<f32>;
    var phi_5448_: bool;

    let _e285 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e285));
    let _e288 = gl_FragCoord_1;
    let _e290 = size;
    uv_1 = (_e288.xy / _e290);
    let _e293 = surfaceMode[3u];
    if (_e293 > 0f) {
        let _e295 = (*v);
        let _e297 = (*n);
        let _e299 = surfaceMode[2u];
        ray = refract(-(_e295), _e297, (1f / max(_e299, 1f)));
        let _e304 = unnamed_1.cameraViewProjection;
        let _e305 = world_1;
        entry = (_e304 * vec4<f32>(_e305.x, _e305.y, _e305.z, 1f));
        let _e312 = unnamed_1.cameraViewProjection;
        let _e313 = world_1;
        let _e314 = ray;
        let _e316 = surfaceMode[3u];
        let _e318 = (_e313 + (_e314 * _e316));
        exitClip = (_e312 * vec4<f32>(_e318.x, _e318.y, _e318.z, 1f));
        let _e325 = entry[3u];
        let _e326 = (_e325 > 0f);
        phi_5448_ = _e326;
        if _e326 {
            let _e328 = exitClip[3u];
            phi_5448_ = (_e328 > 0f);
        }
        let _e331 = phi_5448_;
        if _e331 {
            let _e332 = exitClip;
            let _e335 = exitClip[3u];
            let _e338 = entry;
            let _e341 = entry[3u];
            screenShift = (((_e332.xy / vec2(_e335)) - (_e338.xy / vec2(_e341))) * 0.5f);
            let _e347 = screenShift[1u];
            screenShift[1u] = -(_e347);
            let _e350 = screenShift;
            let _e351 = uv_1;
            uv_1 = (_e351 + _e350);
        }
    }
    let _e353 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e353));
    let _e358 = uv_1;
    let _e359 = size;
    let _e362 = limit;
    let _e364 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e358, (vec2(0.5f) / _e359), _e362));
    c_2 = _e364.xyz;
    let _e366 = (*roughness);
    let _e367 = (*roughness);
    let _e371 = size[1u];
    blurTexels = (((_e366 * _e367) * 0.02f) * _e371);
    let _e373 = blurTexels;
    if (_e373 >= 1f) {
        let _e375 = blurTexels;
        let _e376 = size;
        step_ = (vec2(_e375) / _e376);
        let _e379 = uv_1;
        let _e381 = step_[0u];
        let _e383 = step_[1u];
        let _e386 = size;
        let _e389 = limit;
        let _e391 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e379 + vec2<f32>(_e381, _e383)), (vec2(0.5f) / _e386), _e389));
        let _e393 = c_2;
        c_2 = (_e393 + _e391.xyz);
        let _e395 = uv_1;
        let _e397 = step_[0u];
        let _e400 = step_[1u];
        let _e403 = size;
        let _e406 = limit;
        let _e408 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e395 + vec2<f32>(-(_e397), _e400)), (vec2(0.5f) / _e403), _e406));
        let _e410 = c_2;
        c_2 = (_e410 + _e408.xyz);
        let _e412 = uv_1;
        let _e414 = step_[0u];
        let _e416 = step_[1u];
        let _e420 = size;
        let _e423 = limit;
        let _e425 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e412 + vec2<f32>(_e414, -(_e416))), (vec2(0.5f) / _e420), _e423));
        let _e427 = c_2;
        c_2 = (_e427 + _e425.xyz);
        let _e429 = uv_1;
        let _e430 = step_;
        let _e432 = size;
        let _e435 = limit;
        let _e437 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e429 - _e430), (vec2(0.5f) / _e432), _e435));
        let _e439 = c_2;
        c_2 = (_e439 + _e437.xyz);
        let _e441 = c_2;
        c_2 = (_e441 * 0.2f);
    }
    let _e444 = surfaceMode[1u];
    if (_e444 > 0.5f) {
        let _e446 = c_2;
        local_1 = _e446;
    } else {
        let _e447 = c_2;
        param = _e447;
        let _e448 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e448;
    }
    let _e449 = local_1;
    return _e449;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e273 = unnamed_1.hazeColors[1i];
    let _e275 = (*light);
    let _e278 = (*light);
    return (_e273.xyz * ((0.42f * pow(_e275, 38f)) + (0.29f * pow(_e278, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e274 = unnamed.sun;
    let _e277 = unnamed.sun;
    if (dot(_e274.xyz, _e277.xyz) > 0.00000000000000000001f) {
        let _e281 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e281, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e285 = local_2;
    away = _e285;
    let _e287 = unnamed.fog;
    let _e291 = unnamed_1.hazeColors[0i];
    let _e293 = away;
    return mix(_e287.xyz, _e291.xyz, vec3(_e293));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: f32;
    var param_3: vec3<f32>;

    let _e281 = unnamed.fog[3u];
    if (_e281 <= 0f) {
        let _e283 = (*c_3);
        return _e283;
    }
    let _e284 = world_1;
    let _e286 = unnamed.camera;
    path = (_e284 - _e286.xyz);
    let _e289 = path;
    dist = length(_e289);
    let _e291 = path;
    let _e292 = dist;
    let _e297 = unnamed.sun;
    light_2 = max(0f, dot((_e291 / vec3(max(_e292, 0.001f))), _e297.xyz));
    let _e303 = unnamed.fog[3u];
    let _e305 = dist;
    let _e310 = world_1[1u];
    air = (1f - exp(((-(_e303) * max(0f, (_e305 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e310 * 0.05f)), 0f, 1f))))));
    let _e319 = light_2;
    param_1 = _e319;
    let _e320 = hazeColor_u0028_f1_u003b((&param_1));
    let _e321 = light_2;
    param_2 = _e321;
    let _e322 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e320 + _e322);
    let _e324 = (*c_3);
    let _e325 = airColor;
    param_3 = _e325;
    let _e326 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e327 = air;
    return mix(_e324, _e326, vec3(_e327));
}

fn debugDraw_u0028_() -> i32 {
    let _e271 = mapRegion_1[3u];
    return (i32(_e271) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e284 = (*view);
    if (_e284 == 1i) {
        let _e286 = (*base);
        param_4 = _e286;
        let _e287 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e287;
    } else {
        let _e288 = (*view);
        if (_e288 == 2i) {
            let _e290 = (*n_1);
            c_4 = clamp(((_e290 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e297 = (*view);
            if (_e297 == 3i) {
                let _e299 = (*roughness_1);
                c_4 = vec3(_e299);
            } else {
                let _e301 = (*view);
                if (_e301 == 4i) {
                    let _e303 = world_1;
                    let _e305 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e303, _e305.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e314 = (*view);
                    if (_e314 == 5i) {
                        let _e316 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e316 + 1i)) * 10368889u) & 16777215u);
                        let _e321 = id;
                        let _e325 = id;
                        let _e330 = id;
                        c_4 = (vec3<f32>(f32((_e321 >> u32(16i))), f32(((_e325 >> u32(8i)) & 255u)), f32((_e330 & 255u))) / vec3(255f));
                    } else {
                        let _e336 = (*view);
                        if (_e336 == 6i) {
                            let _e338 = (*direct);
                            param_5 = _e338;
                            let _e339 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e339;
                        } else {
                            let _e340 = (*view);
                            if (_e340 == 7i) {
                                let _e342 = (*indirect);
                                param_6 = _e342;
                                let _e343 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e343;
                            } else {
                                let _e344 = (*view);
                                if (_e344 == 8i) {
                                    let _e346 = (*reflection);
                                    param_7 = _e346;
                                    let _e347 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e347;
                                } else {
                                    let _e348 = (*view);
                                    if (_e348 == 9i) {
                                        let _e350 = (*shadow);
                                        c_4 = vec3(_e350);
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
    let _e352 = c_4;
    return vec4<f32>(_e352.x, _e352.y, _e352.z, 1f);
}

fn shelterCover_u0028_vf3_u003b(p: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q: vec2<f32>;
    var inside: f32;
    var edge: f32;

    let _e284 = unnamed_1.weatherData[1i][3u];
    count = i32(_e284);
    let _e288 = unnamed_1.weatherData[2i];
    let _e293 = unnamed_1.weatherData[3i][3u];
    slant = (_e288.xy / vec2(max(_e293, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e297 = i;
        if (_e297 < 8i) {
            let _e299 = i;
            let _e300 = count;
            if (_e299 >= _e300) {
                break;
            }
            let _e302 = i;
            let _e307 = unnamed_1.weatherData[(4i + (2i * _e302))];
            lo = _e307.xyz;
            let _e309 = i;
            let _e314 = unnamed_1.weatherData[(5i + (2i * _e309))];
            hi = _e314.xyz;
            let _e317 = lo[1u];
            let _e319 = (*p)[1u];
            h = (_e317 - _e319);
            let _e321 = h;
            if (_e321 < 0f) {
                continue;
            }
            let _e323 = (*p);
            let _e325 = slant;
            let _e326 = h;
            q = (_e323.xz - (_e325 * _e326));
            let _e330 = q[0u];
            let _e332 = lo[0u];
            let _e335 = hi[0u];
            let _e337 = q[0u];
            let _e341 = q[1u];
            let _e343 = lo[2u];
            let _e346 = hi[2u];
            let _e348 = q[1u];
            inside = min(min((_e330 - _e332), (_e335 - _e337)), min((_e341 - _e343), (_e346 - _e348)));
            let _e352 = h;
            edge = (0.08f + (0.03f * _e352));
            let _e355 = cover;
            let _e356 = edge;
            let _e358 = edge;
            let _e359 = inside;
            cover = max(_e355, smoothstep(-(_e356), _e358, _e359));
            continue;
        } else {
            break;
        }
        continuing {
            let _e362 = i;
            i = (_e362 + 1i);
        }
    }
    let _e364 = cover;
    return _e364;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_8: vec3<f32>;

    let _e280 = unnamed_1.weatherData[1i][2u];
    flash = _e280;
    let _e281 = flash;
    if (NO_WEATHER || (_e281 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e284 = world_1;
    param_8 = _e284;
    let _e285 = shelterCover_u0028_vf3_u003b((&param_8));
    open = (1f - (0.75f * _e285));
    let _e288 = flash;
    let _e289 = open;
    let _e293 = unnamed_1.weatherData[3i];
    let _e296 = (*base_1);
    let _e298 = (*metallic);
    let _e301 = (*ao);
    let _e304 = (*n_2)[1u];
    return (((((_e293.xyz * (_e288 * _e289)) * _e296) * (1f - _e298)) * _e301) * (0.35f + (0.65f * max(_e304, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e272 = (*uv_2);
    let _e273 = (*pitch);
    let _e278 = (*pitch);
    return ((vec2(1f) + (_e272 * (_e273 - 2f))) / vec2(_e278));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2619_: bool;

    let _e272 = (*ray_1);
    a = abs(_e272);
    let _e275 = a[0u];
    let _e277 = a[1u];
    let _e278 = (_e275 >= _e277);
    phi_2619_ = _e278;
    if _e278 {
        let _e280 = a[0u];
        let _e282 = a[2u];
        phi_2619_ = (_e280 >= _e282);
    }
    let _e285 = phi_2619_;
    if _e285 {
        let _e287 = (*ray_1)[0u];
        return select(1i, 0i, (_e287 >= 0f));
    }
    let _e291 = a[1u];
    let _e293 = a[2u];
    if (_e291 >= _e293) {
        let _e296 = (*ray_1)[1u];
        return select(3i, 2i, (_e296 >= 0f));
    }
    let _e300 = (*ray_1)[2u];
    return select(5i, 4i, (_e300 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_9: vec3<f32>;
    var st: vec2<f32>;
    var local_3: f32;
    var local_4: f32;
    var local_5: f32;
    var param_10: vec2<f32>;
    var param_11: f32;

    let _e280 = (*d_1);
    param_9 = _e280;
    let _e281 = pointFace_u0028_vf3_u003b((&param_9));
    face = _e281;
    let _e282 = face;
    if (_e282 < 2i) {
        let _e284 = face;
        if (_e284 == 0i) {
            let _e287 = (*d_1)[2u];
            local_3 = -(_e287);
        } else {
            let _e290 = (*d_1)[2u];
            local_3 = _e290;
        }
        let _e291 = local_3;
        let _e293 = (*d_1)[1u];
        let _e297 = (*d_1)[0u];
        st = (vec2<f32>(_e291, -(_e293)) / vec2(abs(_e297)));
    } else {
        let _e301 = face;
        if (_e301 < 4i) {
            let _e304 = (*d_1)[0u];
            let _e305 = face;
            if (_e305 == 2i) {
                let _e308 = (*d_1)[2u];
                local_4 = _e308;
            } else {
                let _e310 = (*d_1)[2u];
                local_4 = -(_e310);
            }
            let _e312 = local_4;
            let _e315 = (*d_1)[1u];
            st = (vec2<f32>(_e304, _e312) / vec2(abs(_e315)));
        } else {
            let _e319 = face;
            if (_e319 == 4i) {
                let _e322 = (*d_1)[0u];
                local_5 = _e322;
            } else {
                let _e324 = (*d_1)[0u];
                local_5 = -(_e324);
            }
            let _e326 = local_5;
            let _e328 = (*d_1)[1u];
            let _e332 = (*d_1)[2u];
            st = (vec2<f32>(_e326, -(_e328)) / vec2(abs(_e332)));
        }
    }
    let _e336 = face;
    let _e339 = st;
    param_10 = ((_e339 * 0.5f) + vec2(0.5f));
    let _e343 = (*pitch_1);
    param_11 = _e343;
    let _e344 = innerTile_u0028_vf2_u003b_f1_u003b((&param_10), (&param_11));
    return (vec2<f32>(f32(_e336), 0f) + _e344);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_12: vec3<f32>;
    var param_13: f32;

    let _e279 = unnamed_1.localLights[0i][2u];
    c_5 = _e279;
    let _e283 = unnamed_1.localLights[0i][3u];
    s = _e283;
    let _e284 = c_5;
    let _e286 = (*direction)[0u];
    let _e288 = s;
    let _e290 = (*direction)[2u];
    let _e294 = (*direction)[1u];
    let _e295 = s;
    let _e297 = (*direction)[0u];
    let _e299 = c_5;
    let _e301 = (*direction)[2u];
    param_12 = vec3<f32>(((_e284 * _e286) - (_e288 * _e290)), _e294, ((_e295 * _e297) + (_e299 * _e301)));
    let _e305 = (*pitch_2);
    param_13 = _e305;
    let _e306 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_12), (&param_13));
    return _e306;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e273 = (*face_1);
    let _e274 = (*layer);
    let _e279 = (*grid);
    let _e281 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e273 + vec2<f32>(0f, (6f + (8f * _e274)))) / _e279), 0f);
    return _e281.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e277 = (*roughness_2);
    row = (_e277 * 5f);
    let _e279 = (*face_2);
    let _e280 = row;
    let _e282 = (*layer_1);
    lo_1 = (_e279 + vec2<f32>(0f, (floor(_e280) + (8f * _e282))));
    let _e287 = (*face_2);
    let _e288 = row;
    let _e290 = (*layer_1);
    hi_1 = (_e287 + vec2<f32>(0f, (ceil(_e288) + (8f * _e290))));
    let _e295 = lo_1;
    let _e296 = (*grid_1);
    let _e298 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e295 / _e296), 0f);
    let _e300 = hi_1;
    let _e301 = (*grid_1);
    let _e303 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e300 / _e301), 0f);
    let _e305 = row;
    return mix(_e298.xyz, _e303.xyz, vec3(fract(_e305)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e280 = (*i_1);
    let _e285 = unnamed_1.reflectionData[(4i + (2i * _e280))];
    center = _e285.xyz;
    let _e287 = (*i_1);
    let _e292 = unnamed_1.reflectionData[(5i + (2i * _e287))];
    extents = _e292.xyz;
    let _e294 = center;
    let _e295 = extents;
    let _e297 = (*p_1);
    low = ((_e294 - _e295) - _e297);
    let _e299 = center;
    let _e300 = extents;
    let _e302 = (*p_1);
    high = ((_e299 + _e300) - _e302);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e304 = axis;
        if (_e304 < 3i) {
            let _e306 = axis;
            let _e308 = (*r)[_e306];
            if (abs(_e308) >= 0.000001f) {
                let _e311 = t;
                let _e312 = axis;
                let _e314 = low[_e312];
                let _e315 = axis;
                let _e317 = (*r)[_e315];
                let _e319 = axis;
                let _e321 = high[_e319];
                let _e322 = axis;
                let _e324 = (*r)[_e322];
                t = min(_e311, max((_e314 / _e317), (_e321 / _e324)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e328 = axis;
            axis = (_e328 + 1i);
        }
    }
    let _e330 = t;
    if (_e330 < 100000000000000000000000000000f) {
        let _e332 = (*p_1);
        let _e333 = (*r);
        let _e334 = t;
        let _e338 = center;
        local_6 = ((_e332 + (_e333 * max(_e334, 0f))) - _e338);
    } else {
        let _e340 = (*r);
        local_6 = _e340;
    }
    let _e341 = local_6;
    return _e341;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e277 = (*i_2);
    let _e282 = unnamed_1.reflectionData[(4i + (2i * _e277))];
    shape = _e282;
    let _e283 = (*i_2);
    let _e288 = unnamed_1.reflectionData[(5i + (2i * _e283))];
    size_1 = _e288;
    let _e289 = size_1;
    let _e291 = (*p_2);
    let _e292 = shape;
    inside_1 = (_e289.xyz - abs((_e291 - _e292.xyz)));
    let _e298 = inside_1[0u];
    let _e300 = inside_1[1u];
    let _e302 = inside_1[2u];
    margin = min(_e298, min(_e300, _e302));
    let _e305 = margin;
    if (_e305 <= 0f) {
        return 0f;
    }
    let _e308 = shape[3u];
    if (_e308 > 0f) {
        let _e310 = margin;
        let _e312 = shape[3u];
        local_7 = min((_e310 / _e312), 1f);
    } else {
        local_7 = 1f;
    }
    let _e315 = local_7;
    return _e315;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e274 = unnamed_1.bakedLight[0i];
    let _e277 = (*x);
    let _e278 = (*y);
    let _e281 = textureLoad(environmentMapTexture, (vec2<i32>(_e274.xy) + vec2<i32>(_e277, _e278)), 0i);
    return _e281;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_3: vec2<f32>;

    let _e273 = (*d_2);
    a_1 = abs(_e273);
    let _e275 = (*d_2);
    let _e278 = a_1[0u];
    let _e280 = a_1[1u];
    let _e283 = a_1[2u];
    p_3 = (_e275.xy / vec2(((_e278 + _e280) + _e283)));
    let _e288 = (*d_2)[2u];
    if (_e288 < 0f) {
        let _e290 = p_3;
        let _e296 = p_3[0u];
        let _e300 = p_3[1u];
        p_3 = ((vec2(1f) - abs(_e290.yx)) * vec2<f32>(select(-1f, 1f, (_e296 >= 0f)), select(-1f, 1f, (_e300 >= 0f))));
    }
    let _e305 = p_3;
    return ((_e305 * 0.5f) + vec2(0.5f));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e274 = (*v_1);
    let _e275 = (*v_1);
    length2_ = dot(_e274, _e275);
    let _e277 = length2_;
    if (_e277 > 0.00000000000000000001f) {
        let _e279 = (*v_1);
        let _e280 = length2_;
        local_8 = (_e279 * inverseSqrt(_e280));
    } else {
        let _e283 = (*fallback);
        local_8 = _e283;
    }
    let _e284 = local_8;
    return _e284;
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_3: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_1: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_2: f32;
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
    var at: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_14: vec3<f32>;
    var param_15: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var param_18: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_19: i32;
    var param_20: i32;
    var param_21: i32;
    var param_22: i32;
    var param_23: i32;
    var param_24: i32;
    var param_25: i32;
    var param_26: i32;

    let _e318 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e318.xyz);
    let _e322 = count_1[0u];
    if (_e322 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e326 = unnamed_1.bakedLight[2i];
    spacing = _e326.xyz;
    let _e328 = count_1;
    last = vec3<f32>((_e328 - vec3(1i)));
    let _e332 = world_1;
    let _e335 = unnamed_1.bakedLight[1i];
    let _e338 = spacing;
    cell = ((_e332 - _e335.xyz) / _e338);
    let _e340 = cell;
    let _e342 = cell;
    let _e343 = last;
    beyond = max(max(-(_e340), (_e342 - _e343)), vec3<f32>(0f, 0f, 0f));
    let _e348 = beyond[0u];
    let _e350 = beyond[1u];
    let _e352 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e348, max(_e350, _e352)))), 1f);
    let _e358 = inside_2;
    if (_e358 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e361 = spacing[0u];
    let _e363 = spacing[1u];
    let _e365 = spacing[2u];
    nearest = min(_e361, min(_e363, _e365));
    let _e368 = world_1;
    let _e369 = (*n_3);
    let _e371 = (*v_2);
    let _e375 = nearest;
    from_ = (_e368 + ((((_e369 * 0.6f) + (_e371 * 0.4f)) * 0.25f) * _e375));
    let _e378 = cell;
    let _e380 = last;
    low_1 = vec3<i32>(clamp(floor(_e378), vec3<f32>(0f, 0f, 0f), _e380));
    let _e383 = cell;
    let _e384 = low_1;
    part = clamp((_e383 - vec3<f32>(_e384)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e391 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e391) / 8i);
    let _e394 = (*n_3);
    across = vec4<f32>(1f, _e394.x, _e394.y, _e394.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e399 = i_3;
        if (_e399 < 8i) {
            let _e401 = i_3;
            let _e403 = i_3;
            let _e407 = i_3;
            corner = vec3<i32>((_e401 & 1i), ((_e403 >> u32(1i)) & 1i), (_e407 >> u32(2i)));
            let _e411 = part;
            let _e414 = part;
            let _e415 = corner;
            share = mix((vec3(1f) - _e411), _e414, vec3<f32>(_e415));
            let _e419 = share[0u];
            let _e421 = share[1u];
            let _e424 = share[2u];
            weight = ((_e419 * _e421) * _e424);
            let _e426 = weight;
            if (_e426 < 0.0001f) {
                continue;
            }
            let _e428 = low_1;
            let _e429 = corner;
            let _e431 = count_1;
            at = min((_e428 + _e429), (_e431 - vec3(1i)));
            let _e436 = at[2u];
            let _e438 = count_1[1u];
            let _e441 = at[1u];
            let _e444 = count_1[0u];
            let _e447 = at[0u];
            index = ((((_e436 * _e438) + _e441) * _e444) + _e447);
            let _e449 = index;
            let _e450 = columns;
            x_1 = ((_e449 - (i32(floor((f32(_e449) / f32(_e450)))) * _e450)) * 8i);
            let _e462 = unnamed_1.bakedLight[1i][3u];
            let _e464 = index;
            let _e465 = columns;
            y_1 = (i32(_e462) + ((_e464 / _e465) * 9i));
            let _e471 = unnamed_1.bakedLight[1i];
            let _e473 = at;
            let _e475 = spacing;
            probe = (_e471.xyz + (vec3<f32>(_e473) * _e475));
            let _e478 = probe;
            let _e479 = world_1;
            param_14 = (_e478 - _e479);
            let _e481 = (*n_3);
            param_15 = _e481;
            let _e482 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_14), (&param_15));
            let _e483 = (*n_3);
            facing = ((0.5f * dot(_e482, _e483)) + 0.5f);
            let _e487 = facing;
            let _e488 = facing;
            let _e491 = weight;
            weight = (_e491 * ((_e487 * _e488) + 0.05f));
            let _e493 = from_;
            let _e494 = probe;
            away_1 = (_e493 - _e494);
            let _e496 = away_1;
            range = length(_e496);
            let _e498 = x_1;
            let _e500 = y_1;
            let _e506 = away_1;
            param_16 = _e506;
            let _e507 = (*n_3);
            param_17 = _e507;
            let _e508 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_16), (&param_17));
            param_18 = _e508;
            let _e509 = octahedral_u0028_vf3_u003b((&param_18));
            tile = ((vec2<f32>(f32(_e498), f32((_e500 + 1i))) + vec2(1f)) + (_e509 * 6f));
            let _e514 = unnamed_1.bakedLight[0i];
            let _e516 = tile;
            let _e518 = textureDimensions(environmentMapTexture, 0i);
            let _e522 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e514.xy + _e516) / vec2<f32>(vec2<i32>(_e518))), 0f);
            moments = _e522.xy;
            let _e524 = range;
            let _e526 = moments[0u];
            if (_e524 > _e526) {
                let _e529 = moments[1u];
                let _e531 = moments[0u];
                let _e533 = moments[0u];
                variance = abs((_e529 - (_e531 * _e533)));
                let _e537 = range;
                let _e539 = moments[0u];
                past = (_e537 - _e539);
                let _e541 = variance;
                let _e542 = variance;
                let _e543 = past;
                let _e544 = past;
                seen = (_e541 / max((_e542 + (_e543 * _e544)), 0.00000001f));
                let _e549 = seen;
                let _e550 = seen;
                let _e552 = seen;
                let _e555 = weight;
                weight = (_e555 * max(((_e549 * _e550) * _e552), 0.0001f));
            }
            let _e557 = x_1;
            param_19 = (_e557 + 3i);
            let _e559 = y_1;
            param_20 = _e559;
            let _e560 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_19), (&param_20));
            if (_e560.x < 0.5f) {
                let _e563 = weight;
                weight = (_e563 * 0.001f);
            }
            let _e565 = weight;
            let _e566 = x_1;
            param_21 = _e566;
            let _e567 = y_1;
            param_22 = _e567;
            let _e568 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_21), (&param_22));
            let _e569 = across;
            let _e571 = x_1;
            param_23 = (_e571 + 1i);
            let _e573 = y_1;
            param_24 = _e573;
            let _e574 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_23), (&param_24));
            let _e575 = across;
            let _e577 = x_1;
            param_25 = (_e577 + 2i);
            let _e579 = y_1;
            param_26 = _e579;
            let _e580 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_25), (&param_26));
            let _e581 = across;
            let _e586 = light_3;
            light_3 = (_e586 + (max(vec3<f32>(dot(_e568, _e569), dot(_e574, _e575), dot(_e580, _e581)), vec3<f32>(0f, 0f, 0f)) * _e565));
            let _e588 = weight;
            let _e589 = total;
            total = (_e589 + _e588);
            continue;
        } else {
            break;
        }
        continuing {
            let _e591 = i_3;
            i_3 = (_e591 + 1i);
        }
    }
    let _e593 = light_3;
    let _e594 = total;
    let _e597 = (_e593 / vec3(max(_e594, 0.000000000001f)));
    let _e598 = inside_2;
    return vec4<f32>(_e597.x, _e597.y, _e597.z, _e598);
}

fn lightmapLight_u0028_vf3_u003b(n_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_27: i32;
    var param_28: i32;
    var at_1: vec2<f32>;
    var size_2: vec2<f32>;
    var light_4: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;

    let _e284 = lightmapCoord_1[2u];
    chart = i32((_e284 + 0.5f));
    let _e290 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e290);
    let _e292 = chart;
    let _e293 = width;
    let _e304 = unnamed_1.bakedLight[2i][3u];
    let _e306 = chart;
    let _e307 = width;
    param_27 = (_e292 - (i32(floor((f32(_e292) / f32(_e293)))) * _e293));
    param_28 = (i32(_e304) + (_e306 / _e307));
    let _e310 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_27), (&param_28));
    place = _e310;
    let _e313 = unnamed_1.bakedLight[0i];
    let _e315 = place;
    let _e320 = lightmapCoord_1;
    let _e323 = place;
    at_1 = (((_e313.xy + _e315.xy) + vec2(0.5f)) + (clamp(_e320.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e323.zw - vec2(1f))));
    let _e329 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e329));
    let _e332 = at_1;
    let _e333 = size_2;
    let _e335 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e332 / _e333), 0f);
    light_4 = _e335.xyz;
    let _e337 = at_1;
    let _e341 = unnamed_1.bakedLight[0i][3u];
    let _e344 = size_2;
    let _e346 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e337 + vec2<f32>(0f, _e341)) / _e344), 0f);
    from_1 = _e346.xyz;
    let _e348 = from_1;
    let _e349 = surfaceNormal_1;
    param_29 = _e349;
    let _e350 = (*n_4);
    param_30 = _e350;
    let _e351 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
    flatLight = (1f + max(dot(_e348, _e351), 0f));
    let _e355 = light_4;
    let _e356 = from_1;
    let _e357 = (*n_4);
    let _e360 = flatLight;
    return (_e355 * clamp(((1f + dot(_e356, _e357)) / _e360), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var phi_4862_: bool;

    phi_4862_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e280 = unnamed_1.bakedLight[0i][2u];
        phi_4862_ = (_e280 < 0.5f);
    }
    let _e283 = phi_4862_;
    if _e283 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e286 = unnamed_1.skyLight[1i];
    let _e287 = _e286.xyz;
    let _e293 = lightmapCoord_1[2u];
    if (_e293 > -0.5f) {
        let _e295 = (*n_5);
        param_31 = _e295;
        let _e296 = lightmapLight_u0028_vf3_u003b((&param_31));
        local_9 = vec4<f32>(_e296.x, _e296.y, _e296.z, 1f);
    } else {
        let _e301 = (*n_5);
        param_32 = _e301;
        let _e302 = (*v_3);
        param_33 = _e302;
        let _e303 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_32), (&param_33));
        local_9 = _e303;
    }
    let _e304 = local_9;
    return (vec4<f32>(_e287.x, _e287.y, _e287.z, 1f) * _e304);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4344_: bool;

    phi_4344_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e274 = unnamed_1.reflectionData[3i][0u];
        phi_4344_ = (_e274 < 0.5f);
    }
    let _e277 = phi_4344_;
    if _e277 {
        return 1f;
    }
    let _e278 = gl_FragCoord_1;
    let _e281 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e278.xy), 0i);
    return _e281.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e272 = (*ndc_1);
    uv_3 = ((_e272.xy * 0.5f) + vec2(0.5f));
    let _e278 = uv_3[1u];
    uv_3[1u] = (1f - _e278);
    let _e281 = uv_3;
    return _e281;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_6: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_1: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start: vec3<f32>;
    var last_1: f32;
    var found: f32;
    var k: i32;
    var f: f32;
    var t_1: f32;
    var q_1: vec3<f32>;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_3: f32;
    var param_34: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_35: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_36: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_37: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_38: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3747_: bool;
    var phi_3754_: bool;
    var phi_3762_: bool;
    var phi_3769_: bool;
    var phi_3874_: bool;
    var phi_3895_: bool;

    let _e325 = unnamed_1.reflectionData[0i];
    settings = _e325;
    let _e328 = unnamed_1.reflectionData[1i];
    history = _e328;
    phi_3747_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e333 = unnamed_1.reflectionData[3i][1u];
        phi_3747_ = (_e333 < 0.5f);
    }
    let _e336 = phi_3747_;
    phi_3754_ = _e336;
    if !(_e336) {
        let _e339 = history[2u];
        phi_3754_ = (_e339 < 0.5f);
    }
    let _e342 = phi_3754_;
    phi_3762_ = _e342;
    if !(_e342) {
        let _e344 = (*roughness_3);
        let _e346 = history[0u];
        phi_3762_ = (_e344 >= _e346);
    }
    let _e349 = phi_3762_;
    phi_3769_ = _e349;
    if !(_e349) {
        let _e352 = settings[0u];
        phi_3769_ = (_e352 <= 0f);
    }
    let _e355 = phi_3769_;
    if _e355 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e356 = (*v_4);
    let _e358 = (*n_6);
    r_1 = reflect(-(_e356), _e358);
    let _e361 = settings[1u];
    reach_1 = _e361;
    let _e363 = settings[3u];
    thickness = _e363;
    let _e365 = settings[2u];
    steps = i32(_e365);
    let _e368 = unnamed.camera;
    let _e370 = world_1;
    eyeDistance = distance(_e368.xyz, _e370);
    let _e372 = world_1;
    let _e373 = (*n_6);
    let _e374 = eyeDistance;
    start = (_e372 + (_e373 * max(0.01f, (0.002f * _e374))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e379 = k;
        if (_e379 <= 64i) {
            let _e381 = k;
            let _e382 = steps;
            if (_e381 > _e382) {
                break;
            }
            let _e384 = k;
            let _e386 = steps;
            f = (f32(_e384) / f32(_e386));
            let _e389 = reach_1;
            let _e390 = f;
            let _e392 = f;
            t_1 = ((_e389 * _e390) * _e392);
            let _e394 = start;
            let _e395 = r_1;
            let _e396 = t_1;
            q_1 = (_e394 + (_e395 * _e396));
            let _e401 = unnamed_1.reflectionMatrices[0i];
            let _e402 = q_1;
            clip = (_e401 * vec4<f32>(_e402.x, _e402.y, _e402.z, 1f));
            let _e409 = clip[3u];
            if (_e409 <= 0f) {
                break;
            }
            let _e411 = clip;
            let _e414 = clip[3u];
            ndc_2 = (_e411.xyz / vec3(_e414));
            let _e417 = ndc_2;
            let _e421 = any((abs(_e417.xy) > vec2<f32>(1f, 1f)));
            phi_3874_ = _e421;
            if !(_e421) {
                let _e424 = ndc_2[2u];
                phi_3874_ = (_e424 > 1f);
            }
            let _e427 = phi_3874_;
            if _e427 {
                break;
            }
            let _e428 = ndc_2;
            param_34 = _e428;
            let _e429 = historyUV_u0028_vf3_u003b((&param_34));
            let _e430 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e429, 0f);
            d_3 = _e430.x;
            let _e432 = d_3;
            let _e433 = (_e432 < 0.9999998f);
            phi_3895_ = _e433;
            if _e433 {
                let _e434 = d_3;
                let _e436 = ndc_2[2u];
                phi_3895_ = (_e434 < _e436);
            }
            let _e439 = phi_3895_;
            if _e439 {
                let _e442 = unnamed_1.reflectionMatrices[1i];
                let _e443 = ndc_2;
                let _e444 = _e443.xy;
                let _e445 = d_3;
                h_1 = (_e442 * vec4<f32>(_e444.x, _e444.y, _e445, 1f));
                let _e451 = unnamed.camera;
                let _e453 = q_1;
                let _e456 = unnamed.camera;
                let _e458 = h_1;
                let _e461 = h_1[3u];
                gap_1 = (distance(_e451.xyz, _e453) - distance(_e456.xyz, (_e458.xyz / vec3(_e461))));
                let _e466 = gap_1;
                let _e467 = thickness;
                let _e468 = t_1;
                let _e469 = last_1;
                if (_e466 < (_e467 + (_e468 - _e469))) {
                    let _e473 = t_1;
                    found = _e473;
                    break;
                }
            }
            let _e474 = t_1;
            last_1 = _e474;
            continue;
        } else {
            break;
        }
        continuing {
            let _e475 = k;
            k = (_e475 + 1i);
        }
    }
    let _e477 = found;
    if (_e477 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e479 = last_1;
    lo_2 = _e479;
    let _e480 = found;
    hi_2 = _e480;
    k_1 = 0i;
    loop {
        let _e481 = k_1;
        if (_e481 < 6i) {
            let _e483 = lo_2;
            let _e484 = hi_2;
            mid = (0.5f * (_e483 + _e484));
            let _e489 = unnamed_1.reflectionMatrices[0i];
            let _e490 = start;
            let _e491 = r_1;
            let _e492 = mid;
            let _e494 = (_e490 + (_e491 * _e492));
            clip_1 = (_e489 * vec4<f32>(_e494.x, _e494.y, _e494.z, 1f));
            let _e500 = clip_1;
            let _e503 = clip_1[3u];
            ndc_3 = (_e500.xyz / vec3(_e503));
            let _e506 = ndc_3;
            param_35 = _e506;
            let _e507 = historyUV_u0028_vf3_u003b((&param_35));
            let _e508 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e507, 0f);
            d_4 = _e508.x;
            let _e510 = d_4;
            let _e512 = ndc_3[2u];
            if (_e510 < _e512) {
                let _e514 = mid;
                hi_2 = _e514;
            } else {
                let _e515 = mid;
                lo_2 = _e515;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e516 = k_1;
            k_1 = (_e516 + 1i);
        }
    }
    let _e520 = unnamed_1.reflectionMatrices[0i];
    let _e521 = start;
    let _e522 = r_1;
    let _e523 = hi_2;
    let _e525 = (_e521 + (_e522 * _e523));
    clip_2 = (_e520 * vec4<f32>(_e525.x, _e525.y, _e525.z, 1f));
    let _e531 = clip_2;
    let _e534 = clip_2[3u];
    ndc_4 = (_e531.xyz / vec3(_e534));
    let _e537 = ndc_4;
    param_36 = _e537;
    let _e538 = historyUV_u0028_vf3_u003b((&param_36));
    uv_4 = _e538;
    let _e539 = uv_4;
    let _e540 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e539, 0f);
    d_5 = _e540.x;
    let _e542 = d_5;
    if (_e542 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e546 = unnamed_1.reflectionMatrices[1i];
    let _e547 = ndc_4;
    let _e548 = _e547.xy;
    let _e549 = d_5;
    h_2 = (_e546 * vec4<f32>(_e548.x, _e548.y, _e549, 1f));
    let _e554 = h_2;
    let _e557 = h_2[3u];
    hit_1 = (_e554.xyz / vec3(_e557));
    let _e562 = unnamed_1.reflectionMatrices[2i];
    let _e563 = hit_1;
    before = (_e562 * vec4<f32>(_e563.x, _e563.y, _e563.z, 1f));
    let _e570 = before[3u];
    if (_e570 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e572 = before;
    let _e575 = before[3u];
    previous = (_e572.xyz / vec3(_e575));
    let _e578 = previous;
    if any((abs(_e578.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e583 = previous;
    param_37 = _e583;
    let _e584 = historyUV_u0028_vf3_u003b((&param_37));
    back = _e584;
    let _e585 = back;
    let _e586 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e585, 0f);
    pd = _e586.x;
    let _e588 = pd;
    if (_e588 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e592 = unnamed_1.reflectionMatrices[3i];
    let _e593 = previous;
    let _e594 = _e593.xy;
    let _e595 = pd;
    ph = (_e592 * vec4<f32>(_e594.x, _e594.y, _e595, 1f));
    let _e600 = thickness;
    let _e603 = unnamed.camera;
    let _e605 = hit_1;
    tolerance = max((0.5f * _e600), (0.02f * distance(_e603.xyz, _e605)));
    let _e609 = ph;
    let _e612 = ph[3u];
    let _e615 = hit_1;
    let _e617 = tolerance;
    if (distance((_e609.xyz / vec3(_e612)), _e615) > _e617) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e619 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e619));
    let _e622 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e622));
    let _e627 = back;
    let _e628 = size_3;
    let _e631 = limit_1;
    let _e633 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e627, (vec2(0.5f) / _e628), _e631), 0f);
    c_6 = _e633.xyz;
    let _e635 = (*roughness_3);
    let _e636 = (*roughness_3);
    let _e638 = hi_2;
    let _e641 = unnamed.camera;
    let _e643 = hit_1;
    spread = min((((_e635 * _e636) * _e638) / max(distance(_e641.xyz, _e643), 0.1f)), 0.05f);
    let _e648 = spread;
    let _e650 = size_3[1u];
    if ((_e648 * _e650) >= 1f) {
        let _e653 = spread;
        let _e655 = size_3[1u];
        let _e658 = size_3[0u];
        let _e660 = spread;
        o = vec2<f32>(((_e653 * _e655) / _e658), _e660);
        let _e662 = back;
        let _e663 = o;
        let _e665 = size_3;
        let _e668 = limit_1;
        let _e670 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e662 + _e663), (vec2(0.5f) / _e665), _e668), 0f);
        let _e672 = c_6;
        c_6 = (_e672 + _e670.xyz);
        let _e674 = back;
        let _e675 = o;
        let _e677 = size_3;
        let _e680 = limit_1;
        let _e682 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e674 - _e675), (vec2(0.5f) / _e677), _e680), 0f);
        let _e684 = c_6;
        c_6 = (_e684 + _e682.xyz);
        let _e686 = back;
        let _e688 = o[0u];
        let _e690 = o[1u];
        let _e694 = size_3;
        let _e697 = limit_1;
        let _e699 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e686 + vec2<f32>(_e688, -(_e690))), (vec2(0.5f) / _e694), _e697), 0f);
        let _e701 = c_6;
        c_6 = (_e701 + _e699.xyz);
        let _e703 = back;
        let _e705 = o[0u];
        let _e708 = o[1u];
        let _e711 = size_3;
        let _e714 = limit_1;
        let _e716 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e703 + vec2<f32>(-(_e705), _e708)), (vec2(0.5f) / _e711), _e714), 0f);
        let _e718 = c_6;
        c_6 = (_e718 + _e716.xyz);
        let _e720 = c_6;
        c_6 = (_e720 * 0.2f);
    }
    let _e723 = surfaceMode[1u];
    if (_e723 < 0.5f) {
        let _e725 = c_6;
        param_38 = _e725;
        let _e726 = srgbToLinear_u0028_vf3_u003b((&param_38));
        c_6 = _e726;
    }
    let _e729 = unnamed.sun[3u];
    let _e731 = c_6;
    c_6 = (_e731 / vec3(max(_e729, 0.000001f)));
    let _e734 = uv_4;
    let _e735 = uv_4;
    let _e739 = back;
    let _e740 = back;
    edge_1 = min(min(_e734, (vec2(1f) - _e735)), min(_e739, (vec2(1f) - _e740)));
    let _e746 = edge_1[0u];
    let _e748 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e746, _e748));
    let _e751 = hi_2;
    let _e752 = reach_1;
    let _e756 = confidence;
    confidence = (_e756 * (1f - smoothstep(0.75f, 1f, (_e751 / _e752))));
    let _e759 = history[0u];
    let _e762 = history[0u];
    let _e763 = (*roughness_3);
    let _e766 = confidence;
    confidence = (_e766 * (1f - smoothstep((0.7f * _e759), _e762, _e763)));
    let _e768 = r_1;
    let _e769 = (*v_4);
    let _e773 = confidence;
    confidence = (_e773 * (1f - smoothstep(0.55f, 0.9f, dot(_e768, _e769))));
    let _e775 = c_6;
    let _e776 = max(_e775, vec3<f32>(0f, 0f, 0f));
    let _e777 = confidence;
    let _e779 = settings[0u];
    return vec4<f32>(_e776.x, _e776.y, _e776.z, (_e777 * _e779));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_7: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: f32;
    var baked: vec4<f32>;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_2: vec4<f32>;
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
    var param_44: i32;
    var param_45: vec3<f32>;
    var scale: f32;
    var param_46: i32;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var param_49: vec3<f32>;
    var param_50: f32;
    var param_51: vec2<f32>;
    var param_52: f32;
    var param_53: f32;
    var param_54: vec2<f32>;
    var param_55: vec3<f32>;
    var param_56: f32;
    var param_57: vec2<f32>;
    var param_58: f32;
    var param_59: vec2<f32>;
    var param_60: vec3<f32>;
    var param_61: f32;
    var param_62: vec2<f32>;
    var param_63: f32;
    var param_64: f32;
    var param_65: vec2<f32>;
    var param_66: vec3<f32>;
    var param_67: f32;
    var param_68: vec2<f32>;
    var param_69: f32;
    var param_70: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_71: vec2<f32>;
    var param_72: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_1: vec3<f32>;

    let _e340 = unnamed_1.localLights[0i][1u];
    intensity = _e340;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e341 = (*n_7);
    param_39 = _e341;
    let _e342 = (*v_5);
    param_40 = _e342;
    let _e343 = (*roughness_4);
    param_41 = _e343;
    let _e344 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    traced = _e344;
    let _e345 = screenOcclusion_u0028_();
    let _e346 = (*ao_1);
    (*ao_1) = (_e346 * _e345);
    let _e348 = (*n_7);
    param_42 = _e348;
    let _e349 = (*v_5);
    param_43 = _e349;
    let _e350 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    baked = _e350;
    let _e351 = intensity;
    if (_e351 < 0f) {
        let _e353 = baked;
        let _e356 = baked[3u];
        let _e359 = (*base_2);
        let _e361 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e353.xyz, vec3(_e356)) * _e359) * (1f - _e361));
        let _e365 = traced[3u];
        if (_e365 > 0f) {
            let _e367 = (*n_7);
            let _e368 = (*v_5);
            nv = clamp(dot(_e367, _e368), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e371 = (*roughness_4);
            let _e372 = c0_;
            let _e374 = c1_;
            q_2 = ((_e372 * _e371) + _e374);
            let _e377 = q_2[0u];
            let _e379 = q_2[0u];
            let _e381 = nv;
            let _e386 = q_2[0u];
            let _e389 = q_2[1u];
            a004_ = ((min((_e377 * _e379), exp2((-9.28f * _e381))) * _e386) + _e389);
            let _e391 = a004_;
            let _e393 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e391) + _e393.zw);
            let _e396 = traced;
            let _e399 = traced[3u];
            let _e401 = (*base_2);
            let _e402 = (*metallic_1);
            let _e406 = ab[0u];
            let _e409 = ab[1u];
            let _e413 = (*ao_1);
            (*reflection_1) = (((_e396.xyz * _e399) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e401, vec3(_e402)) * _e406) + vec3(_e409))) * _e413);
        }
        let _e415 = ambient;
        let _e416 = (*ao_1);
        let _e418 = (*reflection_1);
        return ((_e415 * _e416) + _e418);
    }
    let _e423 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e423, 1f);
    let _e425 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e425));
    let _e428 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e428).x) / 6f);
    let _e436 = unnamed_1.bakedLight[3i][3u];
    if (_e436 > 0f) {
        let _e441 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e441;
        let _e442 = textureDimensions(environmentMapTexture, 0i);
        let _e445 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e442)) / vec2(_e445));
    }
    let _e448 = (*v_5);
    let _e450 = (*n_7);
    r_2 = reflect(-(_e448), _e450);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e455 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e455);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e457 = i_4;
        if (_e457 < 4i) {
            let _e459 = i_4;
            let _e460 = probes;
            let _e462 = rest;
            if ((_e459 >= _e460) || (_e462 <= 0f)) {
                break;
            }
            let _e465 = i_4;
            param_44 = _e465;
            let _e466 = world_1;
            param_45 = _e466;
            let _e467 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_44), (&param_45));
            let _e468 = rest;
            w = min(_e467, _e468);
            let _e470 = w;
            if (_e470 <= 0f) {
                continue;
            }
            let _e472 = w;
            let _e473 = i_4;
            let _e479 = unnamed_1.reflectionData[(5i + (2i * _e473))][3u];
            scale = (_e472 * _e479);
            let _e481 = scale;
            let _e482 = i_4;
            param_46 = _e482;
            let _e483 = world_1;
            param_47 = _e483;
            let _e484 = r_2;
            param_48 = _e484;
            let _e485 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
            param_49 = _e485;
            let _e486 = pitch_3;
            param_50 = _e486;
            let _e487 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_49), (&param_50));
            let _e488 = i_4;
            param_51 = _e487;
            param_52 = f32((_e488 + 1i));
            let _e491 = (*roughness_4);
            param_53 = _e491;
            let _e492 = grid_2;
            param_54 = _e492;
            let _e493 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_51), (&param_52), (&param_53), (&param_54));
            let _e495 = prefiltered;
            prefiltered = (_e495 + (_e493 * _e481));
            let _e497 = scale;
            let _e498 = (*n_7);
            param_55 = _e498;
            let _e499 = pitch_3;
            param_56 = _e499;
            let _e500 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_55), (&param_56));
            let _e501 = i_4;
            param_57 = _e500;
            param_58 = f32((_e501 + 1i));
            let _e504 = grid_2;
            param_59 = _e504;
            let _e505 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_57), (&param_58), (&param_59));
            let _e507 = irradianceOverPi;
            irradianceOverPi = (_e507 + (_e505 * _e497));
            let _e509 = w;
            let _e510 = rest;
            rest = (_e510 - _e509);
            continue;
        } else {
            break;
        }
        continuing {
            let _e512 = i_4;
            i_4 = (_e512 + 1i);
        }
    }
    let _e514 = rest;
    if (_e514 > 0f) {
        let _e516 = rest;
        let _e517 = intensity;
        let _e519 = r_2;
        param_60 = _e519;
        let _e520 = pitch_3;
        param_61 = _e520;
        let _e521 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_60), (&param_61));
        param_62 = _e521;
        param_63 = 0f;
        let _e522 = (*roughness_4);
        param_64 = _e522;
        let _e523 = grid_2;
        param_65 = _e523;
        let _e524 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_62), (&param_63), (&param_64), (&param_65));
        let _e526 = prefiltered;
        prefiltered = (_e526 + (_e524 * (_e516 * _e517)));
        let _e528 = rest;
        let _e529 = intensity;
        let _e531 = (*n_7);
        param_66 = _e531;
        let _e532 = pitch_3;
        param_67 = _e532;
        let _e533 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_66), (&param_67));
        param_68 = _e533;
        param_69 = 0f;
        let _e534 = grid_2;
        param_70 = _e534;
        let _e535 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_68), (&param_69), (&param_70));
        let _e537 = irradianceOverPi;
        irradianceOverPi = (_e537 + (_e535 * (_e528 * _e529)));
    }
    let _e540 = baked[3u];
    if (_e540 > 0f) {
        let _e542 = baked;
        let _e545 = irradianceOverPi;
        dark = min(1f, (dot(_e542.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e545, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e550 = dark;
        let _e552 = baked[3u];
        let _e554 = prefiltered;
        prefiltered = (_e554 * mix(1f, _e550, _e552));
        let _e556 = irradianceOverPi;
        let _e557 = baked;
        let _e560 = baked[3u];
        irradianceOverPi = mix(_e556, _e557.xyz, vec3(_e560));
    }
    let _e563 = prefiltered;
    let _e564 = traced;
    let _e567 = traced[3u];
    prefiltered = mix(_e563, _e564.xyz, vec3(_e567));
    let _e570 = (*n_7);
    let _e571 = (*v_5);
    let _e574 = (*roughness_4);
    param_71 = vec2<f32>(clamp(dot(_e570, _e571), 0f, 1f), _e574);
    let _e576 = pitch_3;
    param_72 = _e576;
    let _e577 = innerTile_u0028_vf2_u003b_f1_u003b((&param_71), (&param_72));
    lut = _e577;
    let _e578 = lut;
    let _e580 = grid_2;
    let _e582 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e578 + vec2<f32>(0f, 7f)) / _e580), 0f);
    ab_1 = _e582.xy;
    let _e584 = (*base_2);
    let _e585 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e584, vec3(_e585));
    let _e588 = f0_;
    let _e590 = ab_1[0u];
    let _e593 = ab_1[1u];
    f_1 = ((_e588 * _e590) + vec3(_e593));
    let _e596 = (*ao_1);
    let _e597 = prefiltered;
    let _e599 = f_1;
    (*reflection_1) = ((_e597 * _e596) * _e599);
    let _e601 = (*reflection_1);
    let _e602 = (*ao_1);
    let _e603 = irradianceOverPi;
    let _e605 = (*base_2);
    let _e607 = (*metallic_1);
    let _e610 = f_1;
    return (_e601 + ((((_e603 * _e602) * _e605) * (1f - _e607)) * (vec3(1f) - _e610)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e271 = (*index_1);
    let _e273 = (*index_1);
    let _e277 = textureLoad(localLightDataTexture, vec2<i32>((_e271 & 255i), (_e273 >> u32(8i))), 0i);
    return _e277;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_2: i32;
    var param_73: i32;
    var param_74: i32;
    var param_75: i32;
    var param_76: i32;

    let _e279 = unnamed_1.localLights[0i][0u];
    let _e282 = (*tile_1);
    at_2 = ((4i * i32(_e279)) + (4i * _e282));
    let _e285 = at_2;
    param_73 = _e285;
    let _e286 = lightTexel_u0028_i1_u003b((&param_73));
    let _e287 = at_2;
    param_74 = (_e287 + 1i);
    let _e289 = lightTexel_u0028_i1_u003b((&param_74));
    let _e290 = at_2;
    param_75 = (_e290 + 2i);
    let _e292 = lightTexel_u0028_i1_u003b((&param_75));
    let _e293 = at_2;
    param_76 = (_e293 + 3i);
    let _e295 = lightTexel_u0028_i1_u003b((&param_76));
    return mat4x4<f32>(vec4<f32>(_e286.x, _e286.y, _e286.z, _e286.w), vec4<f32>(_e289.x, _e289.y, _e289.z, _e289.w), vec4<f32>(_e292.x, _e292.y, _e292.z, _e292.w), vec4<f32>(_e295.x, _e295.y, _e295.z, _e295.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_10: i32;
    var param_79: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_80: i32;
    var p_4: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel: vec2<f32>;
    var first: vec2<f32>;
    var origin: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_2: vec2<f32>;
    var z: f32;
    var a_2: f32;
    var b: f32;
    var c_7: f32;
    var d_6: f32;
    var phi_2848_: bool;
    var phi_2859_: bool;

    let _e305 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e305));
    let _e309 = size_4[0u];
    tile_2 = vec2((_e309 / 6f));
    let _e312 = (*setting);
    slot = (i32(_e312) - 1i);
    let _e316 = size_4[1u];
    let _e318 = tile_2[1u];
    rows = i32(((_e316 / _e318) + 0.5f));
    let _e322 = (*distanceToLight);
    let _e325 = tile_2[0u];
    footprint = ((2f * _e322) / _e325);
    let _e327 = (*spot);
    if _e327 {
        let _e328 = (*outerCos);
        let _e329 = (*outerCos);
        let _e334 = (*outerCos);
        let _e338 = footprint;
        footprint = (_e338 * min(1f, (sqrt(max(0f, (1f - (_e328 * _e329)))) / max(0.001f, _e334))));
    }
    let _e340 = surfaceNormal_1;
    param_77 = _e340;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e341 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_77), (&param_78));
    normal = _e341;
    let _e342 = normal;
    let _e343 = (*l);
    nl = dot(_e342, _e343);
    let _e345 = nl;
    if (_e345 < 0f) {
        let _e347 = normal;
        normal = -(_e347);
    }
    let _e349 = world_1;
    let _e350 = footprint;
    let _e351 = normal;
    let _e352 = nl;
    let _e353 = nl;
    let _e359 = (*l);
    receiver = (_e349 + (((_e351 * sqrt(max(0f, (1f - (_e352 * _e353))))) + (_e359 * 0.125f)) * _e350));
    let _e364 = (*spot);
    if _e364 {
        local_10 = 0i;
    } else {
        let _e365 = receiver;
        let _e366 = (*position);
        param_79 = (_e365 - _e366);
        let _e368 = pointFace_u0028_vf3_u003b((&param_79));
        local_10 = _e368;
    }
    let _e369 = local_10;
    face_3 = _e369;
    let _e370 = slot;
    let _e371 = rows;
    let _e373 = face_3;
    let _e375 = slot;
    let _e376 = rows;
    cell_1 = vec2<i32>(((_e370 / _e371) + _e373), (_e375 - (i32(floor((f32(_e375) / f32(_e376)))) * _e376)));
    let _e386 = cell_1[1u];
    let _e389 = cell_1[0u];
    param_80 = ((6i * _e386) + _e389);
    let _e391 = localShadowMatrix_u0028_i1_u003b((&param_80));
    let _e392 = receiver;
    clip_3 = (_e391 * vec4<f32>(_e392.x, _e392.y, _e392.z, 1f));
    let _e399 = clip_3[3u];
    if (_e399 <= 0f) {
        return 1f;
    }
    let _e401 = clip_3;
    let _e404 = clip_3[3u];
    p_4 = (_e401.xyz / vec3(_e404));
    let _e408 = p_4[2u];
    let _e409 = (_e408 < 0f);
    phi_2848_ = _e409;
    if !(_e409) {
        let _e412 = p_4[2u];
        phi_2848_ = (_e412 > 1f);
    }
    let _e415 = phi_2848_;
    phi_2859_ = _e415;
    if !(_e415) {
        let _e417 = p_4;
        phi_2859_ = any((abs(_e417.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e423 = phi_2859_;
    if _e423 {
        return 1f;
    }
    let _e424 = p_4;
    uv_5 = ((_e424.xy * 0.5f) + vec2(0.5f));
    let _e430 = uv_5[1u];
    uv_5[1u] = (1f - _e430);
    let _e433 = uv_5;
    let _e434 = tile_2;
    texel = ((_e433 * _e434) - vec2(0.5f));
    let _e438 = texel;
    first = (floor(_e438) + vec2(0.5f));
    let _e442 = tile_2;
    let _e443 = cell_1;
    origin = (_e442 * vec2<f32>(_e443));
    let _e446 = origin;
    let _e447 = first;
    let _e448 = tile_2;
    let _e453 = size_4;
    lo_3 = ((_e446 + clamp(_e447, vec2<f32>(0.5f, 0.5f), (_e448 - vec2(0.5f)))) / _e453);
    let _e455 = origin;
    let _e456 = first;
    let _e459 = tile_2;
    let _e464 = size_4;
    hi_3 = ((_e455 + clamp((_e456 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e459 - vec2(0.5f)))) / _e464);
    let _e466 = texel;
    f_2 = fract(_e466);
    let _e469 = p_4[2u];
    z = (_e469 - 0.0000005f);
    let _e471 = z;
    let _e472 = lo_3;
    let _e473 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e472, 0f);
    a_2 = step(_e471, _e473.x);
    let _e476 = z;
    let _e478 = hi_3[0u];
    let _e480 = lo_3[1u];
    let _e482 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e478, _e480), 0f);
    b = step(_e476, _e482.x);
    let _e485 = z;
    let _e487 = lo_3[0u];
    let _e489 = hi_3[1u];
    let _e491 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e487, _e489), 0f);
    c_7 = step(_e485, _e491.x);
    let _e494 = z;
    let _e495 = hi_3;
    let _e496 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e495, 0f);
    d_6 = step(_e494, _e496.x);
    let _e499 = a_2;
    let _e500 = b;
    let _e502 = f_2[0u];
    let _e504 = c_7;
    let _e505 = d_6;
    let _e507 = f_2[0u];
    let _e510 = f_2[1u];
    let _e512 = (*setting);
    return mix(mix(mix(_e499, _e500, _e502), mix(_e504, _e505, _e507), _e510), 1f, fract(_e512));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_3: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_11: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e294 = (*v_6);
    let _e295 = (*l_1);
    param_81 = (_e294 + _e295);
    let _e297 = (*n_8);
    param_82 = _e297;
    let _e298 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_81), (&param_82));
    h_3 = _e298;
    let _e299 = (*n_8);
    let _e300 = (*l_1);
    nl_1 = clamp(dot(_e299, _e300), 0f, 1f);
    let _e303 = (*n_8);
    let _e304 = (*v_6);
    nv_1 = clamp(dot(_e303, _e304), 0f, 1f);
    let _e307 = (*n_8);
    let _e308 = h_3;
    nh = clamp(dot(_e307, _e308), 0f, 1f);
    let _e311 = (*v_6);
    let _e312 = h_3;
    vh = clamp(dot(_e311, _e312), 0f, 1f);
    let _e315 = (*roughness_5);
    let _e316 = (*roughness_5);
    alpha = (_e315 * _e316);
    let _e318 = alpha;
    let _e319 = alpha;
    a2_ = (_e318 * _e319);
    let _e321 = nh;
    let _e322 = nh;
    let _e325 = a2_;
    let _e326 = nh;
    let _e328 = nh;
    f_3 = ((1f - (_e321 * _e322)) + ((_e325 * _e326) * _e328));
    let _e331 = a2_;
    let _e332 = f_3;
    let _e334 = f_3;
    distribution = (_e331 / ((3.1415927f * _e332) * _e334));
    let _e337 = nl_1;
    let _e338 = nv_1;
    let _e339 = nv_1;
    let _e341 = a2_;
    let _e344 = a2_;
    let _e348 = nv_1;
    let _e349 = nl_1;
    let _e350 = nl_1;
    let _e352 = a2_;
    let _e355 = a2_;
    smith = ((_e337 * sqrt((((_e338 * _e339) * (1f - _e341)) + _e344))) + (_e348 * sqrt((((_e349 * _e350) * (1f - _e352)) + _e355))));
    let _e360 = smith;
    if (_e360 > 0f) {
        let _e362 = (*highlight);
        let _e363 = distribution;
        let _e365 = smith;
        local_11 = ((_e362 * _e363) * (0.5f / _e365));
    } else {
        local_11 = 0f;
    }
    let _e368 = local_11;
    specular = _e368;
    let _e369 = vh;
    schlick = pow((1f - _e369), 5f);
    let _e372 = (*base_3);
    let _e375 = specular;
    let _e377 = schlick;
    dielectric = mix((_e372 / vec3(3.1415927f)), vec3(_e375), vec3((0.04f + (0.96f * _e377))));
    let _e382 = (*base_3);
    let _e383 = schlick;
    let _e386 = specular;
    metal = (mix(_e382, vec3<f32>(1f, 1f, 1f), vec3(_e383)) * _e386);
    let _e388 = nl_1;
    let _e390 = dielectric;
    let _e391 = metal;
    let _e392 = (*metallic_2);
    return (mix(_e390, _e391, vec3(_e392)) * (3.1415927f * _e388));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_5: ptr<function, vec3<f32>>, n_9: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_2: f32;
    var size_5: vec2<f32>;
    var origin_1: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_1: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_12: vec3<f32>;
    var clearance: f32;
    var start_1: vec4<f32>;
    var k_2: i32;
    var t_2: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var center_1: vec2<f32>;
    var d_7: f32;
    var offset: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_3: vec3<f32>;
    var gap_2: f32;
    var phi_1432_: bool;
    var phi_1478_: bool;
    var phi_1610_: bool;
    var phi_1617_: bool;

    let _e303 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e303;
    let _e304 = reach_2;
    let _e306 = (NO_CONTACT_SHADOWS || (_e304 <= 0f));
    phi_1432_ = _e306;
    if !(_e306) {
        let _e308 = (*n_9);
        let _e309 = (*l_2);
        phi_1432_ = (dot(_e308, _e309) <= 0f);
    }
    let _e313 = phi_1432_;
    if _e313 {
        return 1f;
    }
    let _e314 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e314));
    let _e318 = unnamed_1.cameraViewProjection;
    let _e319 = (*p_5);
    origin_1 = (_e318 * vec4<f32>(_e319.x, _e319.y, _e319.z, 1f));
    let _e326 = unnamed_1.cameraViewProjection;
    let _e327 = (*l_2);
    let _e328 = reach_2;
    let _e329 = (_e327 * _e328);
    delta = (_e326 * vec4<f32>(_e329.x, _e329.y, _e329.z, 0f));
    let _e335 = origin_1;
    let _e336 = delta;
    end = (_e335 + _e336);
    let _e339 = origin_1[3u];
    let _e340 = (_e339 <= 0f);
    phi_1478_ = _e340;
    if !(_e340) {
        let _e343 = end[3u];
        phi_1478_ = (_e343 <= 0f);
    }
    let _e346 = phi_1478_;
    if _e346 {
        return 1f;
    }
    let _e347 = origin_1;
    let _e350 = origin_1[3u];
    screen = (_e347.xy / vec2(_e350));
    let _e353 = end;
    let _e356 = end[3u];
    let _e359 = screen;
    let _e361 = size_5;
    pixels = length((((_e353.xy / vec2(_e356)) - _e359) * (_e361 * 0.5f)));
    let _e365 = pixels;
    if (_e365 <= 1f) {
        return 1f;
    }
    let _e367 = pixels;
    weight_1 = smoothstep(1f, 4f, _e367);
    let _e369 = (*dpdx_);
    let _e370 = (*dpdy_);
    plane = cross(_e369, _e370);
    let _e372 = plane;
    let _e373 = plane;
    area = dot(_e372, _e373);
    let _e375 = area;
    if (_e375 > 0.00000000000000000001f) {
        let _e377 = plane;
        let _e378 = area;
        local_12 = (_e377 * inverseSqrt(_e378));
    } else {
        let _e381 = (*n_9);
        local_12 = _e381;
    }
    let _e382 = local_12;
    plane = _e382;
    let _e383 = plane;
    let _e384 = (*l_2);
    if (dot(_e383, _e384) < 0f) {
        let _e387 = plane;
        plane = -(_e387);
    }
    let _e389 = reach_2;
    let _e391 = (*dpdx_);
    let _e393 = (*dpdy_);
    clearance = max((0.01f * _e389), (0.1f * min(length(_e391), length(_e393))));
    let _e398 = origin_1;
    let _e400 = unnamed_1.cameraViewProjection;
    let _e401 = plane;
    let _e402 = reach_2;
    let _e404 = (_e401 * (0.02f * _e402));
    start_1 = (_e398 + (_e400 * vec4<f32>(_e404.x, _e404.y, _e404.z, 0f)));
    k_2 = 1i;
    loop {
        let _e411 = k_2;
        if (_e411 <= 8i) {
            let _e413 = k_2;
            t_2 = (f32(_e413) / 8f);
            let _e416 = start_1;
            let _e417 = delta;
            let _e418 = t_2;
            clip_4 = (_e416 + (_e417 * _e418));
            let _e422 = clip_4[3u];
            if (_e422 <= 0f) {
                break;
            }
            let _e424 = clip_4;
            let _e427 = clip_4[3u];
            ndc_5 = (_e424.xyz / vec3(_e427));
            let _e430 = ndc_5;
            let _e434 = any((abs(_e430.xy) > vec2<f32>(1f, 1f)));
            phi_1610_ = _e434;
            if !(_e434) {
                let _e437 = ndc_5[2u];
                phi_1610_ = (_e437 < 0f);
            }
            let _e440 = phi_1610_;
            phi_1617_ = _e440;
            if !(_e440) {
                let _e443 = ndc_5[2u];
                phi_1617_ = (_e443 > 1f);
            }
            let _e446 = phi_1617_;
            if _e446 {
                break;
            }
            let _e447 = ndc_5;
            let _e452 = size_5;
            let _e454 = size_5;
            let _e461 = size_5;
            uv_6 = ((floor(clamp((((_e447.xy * 0.5f) + vec2(0.5f)) * _e452), vec2<f32>(0f, 0f), (_e454 - vec2(1f)))) + vec2(0.5f)) / _e461);
            let _e463 = uv_6;
            center_1 = ((_e463 * 2f) - vec2(1f));
            let _e468 = uv_6[1u];
            uv_6[1u] = (1f - _e468);
            let _e471 = uv_6;
            let _e472 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e471, 0f);
            d_7 = _e472.x;
            let _e474 = d_7;
            let _e476 = ndc_5[2u];
            if (_e474 >= _e476) {
                continue;
            }
            let _e478 = uv_6;
            let _e479 = size_5;
            let _e481 = gl_FragCoord_1;
            offset = ((_e478 * _e479) - _e481.xy);
            let _e485 = gl_FragCoord_1[2u];
            let _e486 = (*depthSlope);
            let _e487 = offset;
            expected = (_e485 + dot(_e486, _e487));
            let _e490 = d_7;
            let _e491 = expected;
            let _e495 = offset[0u];
            let _e499 = offset[1u];
            if (abs((_e490 - _e491)) <= (0.0000004f * ((1f + abs(_e495)) + abs(_e499)))) {
                continue;
            }
            let _e505 = unnamed_1.cameraInverse;
            let _e506 = center_1;
            let _e507 = d_7;
            hit_2 = (_e505 * vec4<f32>(_e506.x, _e506.y, _e507, 1f));
            let _e513 = hit_2[3u];
            let _e514 = hit_2;
            let _e517 = (_e514.xyz / vec3(_e513));
            hit_2[0u] = _e517.x;
            hit_2[1u] = _e517.y;
            hit_2[2u] = _e517.z;
            let _e524 = hit_2;
            let _e526 = (*p_5);
            let _e528 = plane;
            let _e530 = clearance;
            if (dot((_e524.xyz - _e526), _e528) <= _e530) {
                continue;
            }
            let _e532 = (*p_5);
            let _e533 = plane;
            let _e535 = (*l_2);
            let _e536 = t_2;
            let _e539 = reach_2;
            q_3 = (_e532 + (((_e533 * 0.02f) + (_e535 * _e536)) * _e539));
            let _e543 = unnamed.camera;
            let _e545 = q_3;
            let _e548 = unnamed.camera;
            let _e550 = hit_2;
            gap_2 = (distance(_e543.xyz, _e545) - distance(_e548.xyz, _e550.xyz));
            let _e554 = gap_2;
            let _e555 = reach_2;
            let _e558 = gap_2;
            let _e559 = reach_2;
            if ((_e554 > (0.01f * _e555)) && (_e558 < _e559)) {
                let _e562 = k_2;
                let _e566 = weight_1;
                return mix(1f, (f32((_e562 - 1i)) / 8f), _e566);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e568 = k_2;
            k_2 = (_e568 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_1: f32;
    var count_2: f32;
    var size_6: f32;
    var radius: f32;
    var m: mat4x4<f32>;
    var c_8: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_7: vec2<f32>;
    var det: f32;
    var slope: vec2<f32>;
    var local_13: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_7: f32;
    var offset_1: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_1: f32;
    var offset_2: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_2: f32;
    var offset_3: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_3: f32;
    var offset_4: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_4: f32;
    var offset_5: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_5: f32;
    var offset_6: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_6: f32;
    var offset_7: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_7: f32;
    var offset_8: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_8: f32;
    var offset_9: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_9: f32;
    var offset_10: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_10: f32;
    var offset_11: vec2<f32>;
    var q_14: vec2<f32>;
    var plane_11: f32;
    var offset_12: vec2<f32>;
    var q_15: vec2<f32>;
    var plane_12: f32;

    let _e330 = (*i_5);
    let _e333 = unnamed_1.cascadeTexels[_e330];
    texel_1 = _e333;
    let _e336 = unnamed_1.cascadeView[3u];
    count_2 = _e336;
    let _e337 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e337).y);
    let _e343 = unnamed_1.cascadeSettings[1u];
    let _e344 = texel_1;
    let _e345 = size_6;
    let _e348 = size_6;
    radius = max((_e343 / (_e344 * _e345)), (1.5f / _e348));
    let _e351 = (*i_5);
    let _e354 = unnamed_1.cascadeMatrices[_e351];
    m = _e354;
    let _e355 = m;
    let _e356 = (*p_6);
    let _e357 = (*n_10);
    let _e358 = texel_1;
    let _e361 = (_e356 + (_e357 * (1.4f * _e358)));
    c_8 = (_e355 * vec4<f32>(_e361.x, _e361.y, _e361.z, 1f));
    let _e367 = m;
    let _e368 = (*dpdx_1);
    ex = (_e367 * vec4<f32>(_e368.x, _e368.y, _e368.z, 0f)).xyz;
    let _e375 = m;
    let _e376 = (*dpdy_1);
    ey = (_e375 * vec4<f32>(_e376.x, _e376.y, _e376.z, 0f)).xyz;
    let _e383 = ex;
    ux = (_e383.xy * 0.5f);
    let _e386 = ey;
    uy = (_e386.xy * 0.5f);
    let _e389 = c_8;
    uv_7 = ((_e389.xy * 0.5f) + vec2(0.5f));
    let _e395 = uv_7[1u];
    uv_7[1u] = (1f - _e395);
    let _e399 = ux[1u];
    ux[1u] = -(_e399);
    let _e403 = uy[1u];
    uy[1u] = -(_e403);
    let _e407 = ux[0u];
    let _e409 = uy[1u];
    let _e412 = ux[1u];
    let _e414 = uy[0u];
    det = ((_e407 * _e409) - (_e412 * _e414));
    let _e417 = det;
    if (abs(_e417) > 0.00000000000001f) {
        let _e421 = ex[2u];
        let _e423 = uy[1u];
        let _e426 = ey[2u];
        let _e428 = ux[1u];
        let _e432 = ey[2u];
        let _e434 = ux[0u];
        let _e437 = ex[2u];
        let _e439 = uy[0u];
        let _e443 = det;
        local_13 = (vec2<f32>(((_e421 * _e423) - (_e426 * _e428)), ((_e432 * _e434) - (_e437 * _e439))) / vec2(_e443));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e446 = local_13;
    slope = _e446;
    let _e447 = radius;
    let _e449 = texel_1;
    let _e451 = size_6;
    let _e453 = (*i_5);
    let _e456 = unnamed_1.cascadeDepths[_e453];
    limit_2 = ((((4f * _e447) * _e449) * _e451) / _e456);
    let _e459 = c_8[2u];
    let _e460 = texel_1;
    let _e462 = (*i_5);
    let _e465 = unnamed_1.cascadeDepths[_e462];
    let _e468 = slope;
    let _e470 = size_6;
    let _e472 = limit_2;
    z_1 = ((_e459 - ((0.6f * _e460) / _e465)) - min((length(_e468) / _e470), _e472));
    let _e475 = size_6;
    lo_4 = vec2((0.5f / _e475));
    let _e478 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e478);
    v_7 = 0f;
    let _e480 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e480);
    let _e482 = uv_7;
    let _e483 = offset_1;
    let _e485 = lo_4;
    let _e486 = hi_4;
    q_4 = clamp((_e482 + _e483), _e485, _e486);
    let _e488 = z_1;
    let _e489 = slope;
    let _e490 = offset_1;
    let _e492 = limit_2;
    let _e494 = limit_2;
    plane_1 = (_e488 + clamp(dot(_e489, _e490), -(_e492), _e494));
    let _e497 = plane_1;
    let _e498 = (*i_5);
    let _e501 = q_4[0u];
    let _e503 = count_2;
    let _e506 = q_4[1u];
    let _e508 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e498) + _e501) / _e503), _e506), 0f);
    let _e511 = v_7;
    v_7 = (_e511 + step(_e497, _e508.x));
    let _e513 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e513);
    let _e515 = uv_7;
    let _e516 = offset_2;
    let _e518 = lo_4;
    let _e519 = hi_4;
    q_5 = clamp((_e515 + _e516), _e518, _e519);
    let _e521 = z_1;
    let _e522 = slope;
    let _e523 = offset_2;
    let _e525 = limit_2;
    let _e527 = limit_2;
    plane_2 = (_e521 + clamp(dot(_e522, _e523), -(_e525), _e527));
    let _e530 = plane_2;
    let _e531 = (*i_5);
    let _e534 = q_5[0u];
    let _e536 = count_2;
    let _e539 = q_5[1u];
    let _e541 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e531) + _e534) / _e536), _e539), 0f);
    let _e544 = v_7;
    v_7 = (_e544 + step(_e530, _e541.x));
    let _e546 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e546);
    let _e548 = uv_7;
    let _e549 = offset_3;
    let _e551 = lo_4;
    let _e552 = hi_4;
    q_6 = clamp((_e548 + _e549), _e551, _e552);
    let _e554 = z_1;
    let _e555 = slope;
    let _e556 = offset_3;
    let _e558 = limit_2;
    let _e560 = limit_2;
    plane_3 = (_e554 + clamp(dot(_e555, _e556), -(_e558), _e560));
    let _e563 = plane_3;
    let _e564 = (*i_5);
    let _e567 = q_6[0u];
    let _e569 = count_2;
    let _e572 = q_6[1u];
    let _e574 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e564) + _e567) / _e569), _e572), 0f);
    let _e577 = v_7;
    v_7 = (_e577 + step(_e563, _e574.x));
    let _e579 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e579);
    let _e581 = uv_7;
    let _e582 = offset_4;
    let _e584 = lo_4;
    let _e585 = hi_4;
    q_7 = clamp((_e581 + _e582), _e584, _e585);
    let _e587 = z_1;
    let _e588 = slope;
    let _e589 = offset_4;
    let _e591 = limit_2;
    let _e593 = limit_2;
    plane_4 = (_e587 + clamp(dot(_e588, _e589), -(_e591), _e593));
    let _e596 = plane_4;
    let _e597 = (*i_5);
    let _e600 = q_7[0u];
    let _e602 = count_2;
    let _e605 = q_7[1u];
    let _e607 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e597) + _e600) / _e602), _e605), 0f);
    let _e610 = v_7;
    v_7 = (_e610 + step(_e596, _e607.x));
    let _e612 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e612);
    let _e614 = uv_7;
    let _e615 = offset_5;
    let _e617 = lo_4;
    let _e618 = hi_4;
    q_8 = clamp((_e614 + _e615), _e617, _e618);
    let _e620 = z_1;
    let _e621 = slope;
    let _e622 = offset_5;
    let _e624 = limit_2;
    let _e626 = limit_2;
    plane_5 = (_e620 + clamp(dot(_e621, _e622), -(_e624), _e626));
    let _e629 = plane_5;
    let _e630 = (*i_5);
    let _e633 = q_8[0u];
    let _e635 = count_2;
    let _e638 = q_8[1u];
    let _e640 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e630) + _e633) / _e635), _e638), 0f);
    let _e643 = v_7;
    v_7 = (_e643 + step(_e629, _e640.x));
    let _e645 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e645);
    let _e647 = uv_7;
    let _e648 = offset_6;
    let _e650 = lo_4;
    let _e651 = hi_4;
    q_9 = clamp((_e647 + _e648), _e650, _e651);
    let _e653 = z_1;
    let _e654 = slope;
    let _e655 = offset_6;
    let _e657 = limit_2;
    let _e659 = limit_2;
    plane_6 = (_e653 + clamp(dot(_e654, _e655), -(_e657), _e659));
    let _e662 = plane_6;
    let _e663 = (*i_5);
    let _e666 = q_9[0u];
    let _e668 = count_2;
    let _e671 = q_9[1u];
    let _e673 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e663) + _e666) / _e668), _e671), 0f);
    let _e676 = v_7;
    v_7 = (_e676 + step(_e662, _e673.x));
    let _e678 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e678);
    let _e680 = uv_7;
    let _e681 = offset_7;
    let _e683 = lo_4;
    let _e684 = hi_4;
    q_10 = clamp((_e680 + _e681), _e683, _e684);
    let _e686 = z_1;
    let _e687 = slope;
    let _e688 = offset_7;
    let _e690 = limit_2;
    let _e692 = limit_2;
    plane_7 = (_e686 + clamp(dot(_e687, _e688), -(_e690), _e692));
    let _e695 = plane_7;
    let _e696 = (*i_5);
    let _e699 = q_10[0u];
    let _e701 = count_2;
    let _e704 = q_10[1u];
    let _e706 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e696) + _e699) / _e701), _e704), 0f);
    let _e709 = v_7;
    v_7 = (_e709 + step(_e695, _e706.x));
    let _e711 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e711);
    let _e713 = uv_7;
    let _e714 = offset_8;
    let _e716 = lo_4;
    let _e717 = hi_4;
    q_11 = clamp((_e713 + _e714), _e716, _e717);
    let _e719 = z_1;
    let _e720 = slope;
    let _e721 = offset_8;
    let _e723 = limit_2;
    let _e725 = limit_2;
    plane_8 = (_e719 + clamp(dot(_e720, _e721), -(_e723), _e725));
    let _e728 = plane_8;
    let _e729 = (*i_5);
    let _e732 = q_11[0u];
    let _e734 = count_2;
    let _e737 = q_11[1u];
    let _e739 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e729) + _e732) / _e734), _e737), 0f);
    let _e742 = v_7;
    v_7 = (_e742 + step(_e728, _e739.x));
    let _e744 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e744);
    let _e746 = uv_7;
    let _e747 = offset_9;
    let _e749 = lo_4;
    let _e750 = hi_4;
    q_12 = clamp((_e746 + _e747), _e749, _e750);
    let _e752 = z_1;
    let _e753 = slope;
    let _e754 = offset_9;
    let _e756 = limit_2;
    let _e758 = limit_2;
    plane_9 = (_e752 + clamp(dot(_e753, _e754), -(_e756), _e758));
    let _e761 = plane_9;
    let _e762 = (*i_5);
    let _e765 = q_12[0u];
    let _e767 = count_2;
    let _e770 = q_12[1u];
    let _e772 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e762) + _e765) / _e767), _e770), 0f);
    let _e775 = v_7;
    v_7 = (_e775 + step(_e761, _e772.x));
    let _e777 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e777);
    let _e779 = uv_7;
    let _e780 = offset_10;
    let _e782 = lo_4;
    let _e783 = hi_4;
    q_13 = clamp((_e779 + _e780), _e782, _e783);
    let _e785 = z_1;
    let _e786 = slope;
    let _e787 = offset_10;
    let _e789 = limit_2;
    let _e791 = limit_2;
    plane_10 = (_e785 + clamp(dot(_e786, _e787), -(_e789), _e791));
    let _e794 = plane_10;
    let _e795 = (*i_5);
    let _e798 = q_13[0u];
    let _e800 = count_2;
    let _e803 = q_13[1u];
    let _e805 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e795) + _e798) / _e800), _e803), 0f);
    let _e808 = v_7;
    v_7 = (_e808 + step(_e794, _e805.x));
    let _e810 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e810);
    let _e812 = uv_7;
    let _e813 = offset_11;
    let _e815 = lo_4;
    let _e816 = hi_4;
    q_14 = clamp((_e812 + _e813), _e815, _e816);
    let _e818 = z_1;
    let _e819 = slope;
    let _e820 = offset_11;
    let _e822 = limit_2;
    let _e824 = limit_2;
    plane_11 = (_e818 + clamp(dot(_e819, _e820), -(_e822), _e824));
    let _e827 = plane_11;
    let _e828 = (*i_5);
    let _e831 = q_14[0u];
    let _e833 = count_2;
    let _e836 = q_14[1u];
    let _e838 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e828) + _e831) / _e833), _e836), 0f);
    let _e841 = v_7;
    v_7 = (_e841 + step(_e827, _e838.x));
    let _e843 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e843);
    let _e845 = uv_7;
    let _e846 = offset_12;
    let _e848 = lo_4;
    let _e849 = hi_4;
    q_15 = clamp((_e845 + _e846), _e848, _e849);
    let _e851 = z_1;
    let _e852 = slope;
    let _e853 = offset_12;
    let _e855 = limit_2;
    let _e857 = limit_2;
    plane_12 = (_e851 + clamp(dot(_e852, _e853), -(_e855), _e857));
    let _e860 = plane_12;
    let _e861 = (*i_5);
    let _e864 = q_15[0u];
    let _e866 = count_2;
    let _e869 = q_15[1u];
    let _e871 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e861) + _e864) / _e866), _e869), 0f);
    let _e874 = v_7;
    v_7 = (_e874 + step(_e860, _e871.x));
    let _e876 = v_7;
    return (_e876 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_8: f32;
    var param_83: i32;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var band: f32;
    var f_4: f32;
    var local_14: f32;
    var local_15: f32;
    var param_88: i32;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;

    let _e294 = (*p_7);
    let _e296 = unnamed.camera;
    let _e300 = unnamed_1.cascadeView;
    depth = dot((_e294 - _e296.xyz), _e300.xyz);
    let _e305 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e305);
    let _e309 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e309;
    i_6 = 0i;
    loop {
        let _e310 = i_6;
        if (_e310 < 4i) {
            let _e312 = i_6;
            let _e313 = count_3;
            if (_e312 >= _e313) {
                break;
            }
            let _e315 = i_6;
            let _e318 = unnamed_1.cascadeSplits[_e315];
            split = _e318;
            let _e319 = depth;
            let _e320 = split;
            if (_e319 <= _e320) {
                let _e322 = i_6;
                param_83 = _e322;
                let _e323 = (*p_7);
                param_84 = _e323;
                let _e324 = (*n_11);
                param_85 = _e324;
                let _e325 = (*dpdx_2);
                param_86 = _e325;
                let _e326 = (*dpdy_2);
                param_87 = _e326;
                let _e327 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_83), (&param_84), (&param_85), (&param_86), (&param_87));
                v_8 = _e327;
                let _e328 = split;
                let _e329 = previous_1;
                let _e333 = unnamed_1.cascadeSettings[0u];
                band = ((_e328 - _e329) * _e333);
                let _e335 = band;
                if (_e335 > 0f) {
                    let _e337 = split;
                    let _e338 = band;
                    let _e340 = split;
                    let _e341 = depth;
                    local_14 = smoothstep((_e337 - _e338), _e340, _e341);
                } else {
                    local_14 = 0f;
                }
                let _e343 = local_14;
                f_4 = _e343;
                let _e344 = f_4;
                if (_e344 > 0f) {
                    let _e346 = v_8;
                    let _e347 = i_6;
                    let _e349 = count_3;
                    if ((_e347 + 1i) < _e349) {
                        let _e351 = i_6;
                        param_88 = (_e351 + 1i);
                        let _e353 = (*p_7);
                        param_89 = _e353;
                        let _e354 = (*n_11);
                        param_90 = _e354;
                        let _e355 = (*dpdx_2);
                        param_91 = _e355;
                        let _e356 = (*dpdy_2);
                        param_92 = _e356;
                        let _e357 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_88), (&param_89), (&param_90), (&param_91), (&param_92));
                        local_15 = _e357;
                    } else {
                        local_15 = 1f;
                    }
                    let _e358 = local_15;
                    let _e359 = f_4;
                    v_8 = mix(_e346, _e358, _e359);
                }
                let _e361 = v_8;
                return _e361;
            }
            let _e362 = split;
            previous_1 = _e362;
            continue;
        } else {
            break;
        }
        continuing {
            let _e363 = i_6;
            i_6 = (_e363 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade: f32;
    var d_8: vec2<f32>;
    var z_2: f32;
    var v_9: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_496_: bool;
    var phi_503_: bool;

    let _e278 = (*p_8);
    let _e280 = (*p_8);
    edge_2 = min(_e278.xy, (vec2(1f) - _e280.xy));
    let _e286 = edge_2[0u];
    let _e288 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e286, _e288));
    let _e291 = fade;
    let _e292 = (_e291 == 0f);
    phi_496_ = _e292;
    if !(_e292) {
        let _e295 = (*p_8)[2u];
        phi_496_ = (_e295 < 0f);
    }
    let _e298 = phi_496_;
    phi_503_ = _e298;
    if !(_e298) {
        let _e301 = (*p_8)[2u];
        phi_503_ = (_e301 > 1f);
    }
    let _e304 = phi_503_;
    if _e304 {
        return 1f;
    }
    let _e305 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e305)));
    let _e311 = (*p_8)[2u];
    z_2 = (_e311 - 0.00024f);
    let _e313 = z_2;
    let _e314 = (*p_8);
    let _e316 = textureSample(shadowMapTexture, shadowMapSampler, _e314.xy);
    v_9 = step(_e313, _e316.x);
    let _e319 = d_8;
    a_3 = (_e319 * vec2<f32>(0.53f, 1.23f));
    let _e321 = d_8;
    b_1 = (_e321 * vec2<f32>(1.23f, -0.53f));
    let _e323 = z_2;
    let _e324 = (*p_8);
    let _e326 = a_3;
    let _e328 = textureSample(shadowMapTexture, shadowMapSampler, (_e324.xy + _e326));
    let _e331 = z_2;
    let _e332 = (*p_8);
    let _e334 = a_3;
    let _e336 = textureSample(shadowMapTexture, shadowMapSampler, (_e332.xy - _e334));
    let _e340 = v_9;
    v_9 = (_e340 + (step(_e323, _e328.x) + step(_e331, _e336.x)));
    let _e342 = z_2;
    let _e343 = (*p_8);
    let _e345 = b_1;
    let _e347 = textureSample(shadowMapTexture, shadowMapSampler, (_e343.xy + _e345));
    let _e350 = z_2;
    let _e351 = (*p_8);
    let _e353 = b_1;
    let _e355 = textureSample(shadowMapTexture, shadowMapSampler, (_e351.xy - _e353));
    let _e359 = v_9;
    v_9 = (_e359 + (step(_e342, _e347.x) + step(_e350, _e355.x)));
    let _e361 = v_9;
    let _e363 = fade;
    return mix(1f, (_e361 * 0.2f), _e363);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e272 = (*p_9);
    a_4 = fract((_e272.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e276 = a_4;
    let _e277 = a_4;
    let _e282 = a_4;
    a_4 = (_e282 + vec3(dot(_e276, (_e277.yzx + vec3(33.33f)))));
    let _e286 = a_4[0u];
    let _e288 = a_4[1u];
    let _e291 = a_4[2u];
    return fract(((_e286 + _e288) * _e291));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_5: vec2<f32>;
    var param_93: vec2<f32>;
    var param_94: vec2<f32>;
    var param_95: vec2<f32>;
    var param_96: vec2<f32>;

    let _e277 = (*p_10);
    q_16 = floor(_e277);
    let _e279 = (*p_10);
    f_5 = fract(_e279);
    let _e281 = f_5;
    let _e282 = f_5;
    let _e284 = f_5;
    f_5 = ((_e281 * _e282) * (vec2(3f) - (_e284 * 2f)));
    let _e289 = q_16;
    param_93 = _e289;
    let _e290 = hash21_u0028_vf2_u003b((&param_93));
    let _e291 = q_16;
    param_94 = (_e291 + vec2<f32>(1f, 0f));
    let _e293 = hash21_u0028_vf2_u003b((&param_94));
    let _e295 = f_5[0u];
    let _e297 = q_16;
    param_95 = (_e297 + vec2<f32>(0f, 1f));
    let _e299 = hash21_u0028_vf2_u003b((&param_95));
    let _e300 = q_16;
    param_96 = (_e300 + vec2<f32>(1f, 1f));
    let _e302 = hash21_u0028_vf2_u003b((&param_96));
    let _e304 = f_5[0u];
    let _e307 = f_5[1u];
    return mix(mix(_e290, _e293, _e295), mix(_e299, _e302, _e304), _e307);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_12: f32;
    var param_97: vec2<f32>;
    var param_98: vec2<f32>;
    var param_99: vec2<f32>;

    let _e279 = (*xz);
    let _e280 = (*motion);
    let _e282 = (*time);
    let _e286 = (*motion)[2u];
    p_11 = ((_e279 - (_e280.xy * _e282)) / vec2(_e286));
    let _e289 = p_11;
    param_97 = _e289;
    let _e290 = noise2_u0028_vf2_u003b((&param_97));
    let _e292 = p_11;
    param_98 = ((_e292 * 2.03f) + vec2(7.1f));
    let _e296 = noise2_u0028_vf2_u003b((&param_98));
    let _e299 = p_11;
    param_99 = ((_e299 * 4.11f) + vec2(2.3f));
    let _e303 = noise2_u0028_vf2_u003b((&param_99));
    n_12 = (((0.5f * _e290) + (0.3f * _e296)) + (0.2f * _e303));
    let _e307 = (*layer_2)[2u];
    let _e311 = (*layer_2)[2u];
    let _e314 = n_12;
    return smoothstep(((1f - _e307) - 0.12f), ((1f - _e311) + 0.12f), _e314);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_100: vec2<f32>;
    var param_101: f32;
    var param_102: vec4<f32>;
    var param_103: vec4<f32>;
    var phi_1917_: bool;
    var phi_1924_: bool;
    var phi_1931_: bool;

    phi_1917_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e283 = (*layer_3)[1u];
        phi_1917_ = (_e283 <= 0f);
    }
    let _e286 = phi_1917_;
    phi_1924_ = _e286;
    if !(_e286) {
        let _e289 = (*motion_1)[3u];
        phi_1924_ = (_e289 <= 0f);
    }
    let _e292 = phi_1924_;
    phi_1931_ = _e292;
    if !(_e292) {
        let _e295 = (*l_3)[1u];
        phi_1931_ = (_e295 <= 0.01f);
    }
    let _e298 = phi_1931_;
    if _e298 {
        return 1f;
    }
    let _e300 = (*layer_3)[0u];
    let _e302 = (*layer_3)[1u];
    let _e306 = (*p_12)[1u];
    let _e309 = (*l_3)[1u];
    t_3 = (((_e300 + (0.5f * _e302)) - _e306) / _e309);
    let _e311 = t_3;
    if (_e311 <= 0f) {
        return 1f;
    }
    let _e313 = (*p_12);
    let _e315 = (*l_3);
    let _e317 = t_3;
    param_100 = (_e313.xz + (_e315.xz * _e317));
    let _e320 = (*time_1);
    param_101 = _e320;
    let _e321 = (*layer_3);
    param_102 = _e321;
    let _e322 = (*motion_1);
    param_103 = _e322;
    let _e323 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_100), (&param_101), (&param_102), (&param_103));
    let _e325 = (*layer_3)[3u];
    let _e328 = (*layer_3)[1u];
    let _e332 = (*l_3)[1u];
    depth_1 = ((((_e323 * _e325) * _e328) * 0.6f) / _e332);
    let _e334 = depth_1;
    let _e338 = (*motion_1)[3u];
    return mix(1f, exp(-(_e334)), _e338);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_13: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
    var l_4: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
    var clouds: f32;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: f32;
    var param_109: vec4<f32>;
    var param_110: vec4<f32>;
    var param_111: vec3<f32>;
    var b_2: vec3<f32>;
    var local_16: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: vec2<f32>;
    var phi_2037_: bool;

    let _e297 = unnamed.sun;
    param_104 = _e297.xyz;
    param_105 = vec3<f32>(0f, 0f, 0f);
    let _e299 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    l_4 = _e299;
    let _e300 = world_1;
    param_106 = _e300;
    let _e301 = l_4;
    param_107 = _e301;
    let _e304 = unnamed.camera[3u];
    param_108 = _e304;
    let _e306 = unnamed_1.cloudLayer;
    param_109 = _e306;
    let _e308 = unnamed_1.cloudMotion;
    param_110 = _e308;
    let _e309 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_106), (&param_107), (&param_108), (&param_109), (&param_110));
    clouds = _e309;
    phi_2037_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e313 = unnamed_1.cascadeView[3u];
        phi_2037_ = (_e313 < 0.5f);
    }
    let _e316 = phi_2037_;
    if _e316 {
        let _e317 = shadowCoord_1;
        param_111 = _e317;
        let _e318 = visibility_u0028_vf3_u003b((&param_111));
        let _e319 = clouds;
        return (_e318 * _e319);
    }
    let _e321 = (*n_13);
    let _e322 = l_4;
    if (dot(_e321, _e322) < 0f) {
        let _e325 = (*n_13);
        local_16 = -(_e325);
    } else {
        let _e327 = (*n_13);
        local_16 = _e327;
    }
    let _e328 = local_16;
    b_2 = _e328;
    let _e329 = world_1;
    param_112 = _e329;
    let _e330 = b_2;
    param_113 = _e330;
    let _e331 = (*dpdx_3);
    param_114 = _e331;
    let _e332 = (*dpdy_3);
    param_115 = _e332;
    let _e333 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_112), (&param_113), (&param_114), (&param_115));
    let _e334 = world_1;
    param_116 = _e334;
    let _e335 = b_2;
    param_117 = _e335;
    let _e336 = l_4;
    param_118 = _e336;
    let _e337 = (*dpdx_3);
    param_119 = _e337;
    let _e338 = (*dpdy_3);
    param_120 = _e338;
    let _e339 = (*depthSlope_1);
    param_121 = _e339;
    let _e340 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_116), (&param_117), (&param_118), (&param_119), (&param_120), (&param_121));
    let _e342 = clouds;
    return ((_e333 * _e340) * _e342);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_13: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_122: vec2<f32>;
    var center_2: vec2<f32>;
    var param_123: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e286 = layer_4;
        if (_e286 < 2i) {
            let _e288 = (*xz_1);
            let _e290 = layer_4;
            let _e293 = layer_4;
            p_13 = ((_e288 * 3.1f) + vec2<f32>((f32(_e290) * 17.3f), (f32(_e293) * 7.9f)));
            let _e298 = p_13;
            cell_2 = floor(_e298);
            let _e300 = cell_2;
            let _e301 = layer_4;
            param_122 = (_e300 + vec2((f32(_e301) * 31f)));
            let _e306 = hash21_u0028_vf2_u003b((&param_122));
            seed = _e306;
            let _e307 = cell_2;
            let _e310 = seed;
            let _e311 = cell_2;
            param_123 = (_e311 + vec2(5.7f));
            let _e314 = hash21_u0028_vf2_u003b((&param_123));
            center_2 = ((_e307 + vec2(0.25f)) + (vec2<f32>(_e310, _e314) * 0.5f));
            let _e318 = (*time_2);
            let _e320 = seed;
            age = fract(((_e318 * 1.1f) + (_e320 * 7.3f)));
            let _e324 = p_13;
            let _e325 = center_2;
            d_9 = (_e324 - _e325);
            let _e327 = d_9;
            r_3 = length(_e327);
            let _e329 = r_3;
            let _e330 = age;
            ring = (_e329 - (_e330 * 0.45f));
            let _e333 = ring;
            let _e336 = ring;
            let _e338 = ring;
            let _e343 = age;
            wave = ((sin((_e333 * 42f)) * exp(((-(_e336) * _e338) * 160f))) * (1f - _e343));
            let _e346 = r_3;
            if (_e346 > 0.0001f) {
                let _e348 = d_9;
                let _e349 = r_3;
                let _e352 = wave;
                local_17 = ((_e348 / vec2(_e349)) * _e352);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e354 = local_17;
            let _e355 = slope_1;
            slope_1 = (_e355 + _e354);
            continue;
        } else {
            break;
        }
        continuing {
            let _e357 = layer_4;
            layer_4 = (_e357 + 1i);
        }
    }
    let _e359 = slope_1;
    return (_e359 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_124: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var param_127: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_18: vec2<f32>;
    var param_128: vec2<f32>;
    var param_129: f32;
    var lying: f32;
    var param_130: vec2<f32>;

    let _e296 = world_1;
    param_124 = _e296;
    let _e297 = shelterCover_u0028_vf3_u003b((&param_124));
    cover_1 = _e297;
    let _e301 = unnamed_1.weatherData[0i][0u];
    let _e305 = unnamed_1.weatherData[1i][0u];
    let _e306 = cover_1;
    wet = mix(_e301, _e305, _e306);
    let _e311 = unnamed_1.weatherData[0i][2u];
    let _e315 = unnamed_1.weatherData[1i][1u];
    let _e316 = cover_1;
    snow = mix(_e311, _e315, _e316);
    let _e321 = unnamed_1.weatherData[0i][1u];
    let _e322 = cover_1;
    puddles = (_e321 * (1f - _e322));
    let _e328 = unnamed_1.weatherData[20i][3u];
    let _e329 = cover_1;
    rings = (_e328 * (1f - _e329));
    let _e333 = (*geometric)[1u];
    up = clamp(_e333, 0f, 1f);
    let _e335 = world_1;
    let _e340 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e335.xz / vec2(max(_e340, 0.001f)));
    let _e344 = xz_2;
    param_125 = _e344;
    let _e345 = noise2_u0028_vf2_u003b((&param_125));
    let _e347 = xz_2;
    param_126 = ((_e347 * 2.7f) + vec2(3.1f));
    let _e351 = noise2_u0028_vf2_u003b((&param_126));
    let _e354 = xz_2;
    param_127 = ((_e354 * 7.3f) + vec2(1.7f));
    let _e358 = noise2_u0028_vf2_u003b((&param_127));
    pattern = (((0.62f * _e345) + (0.26f * _e351)) + (0.12f * _e358));
    let _e361 = wet;
    if (_e361 > 0f) {
        let _e363 = wet;
        let _e364 = up;
        let _e368 = pattern;
        w_1 = ((_e363 * (0.45f + (0.55f * _e364))) * (0.85f + (0.3f * _e368)));
        let _e372 = w_1;
        w_1 = clamp(_e372, 0f, 1f);
        let _e374 = w_1;
        let _e376 = (*metallic_3);
        let _e380 = (*base_4);
        (*base_4) = (_e380 * (1f - ((0.5f * _e374) * (1f - _e376))));
        let _e382 = (*roughness_6);
        let _e383 = (*roughness_6);
        let _e385 = w_1;
        (*roughness_6) = mix(_e382, min(_e383, 0.12f), _e385);
    }
    let _e387 = puddles;
    let _e389 = up;
    if ((_e387 > 0f) && (_e389 > 0.9f)) {
        let _e392 = puddles;
        let _e395 = puddles;
        let _e398 = pattern;
        let _e401 = up;
        water = (smoothstep(((1f - _e392) - 0.04f), ((1f - _e395) + 0.04f), (1f - _e398)) * smoothstep(0.9f, 0.97f, _e401));
        let _e404 = water;
        let _e406 = (*metallic_3);
        let _e410 = (*base_4);
        (*base_4) = (_e410 * (1f - ((0.35f * _e404) * (1f - _e406))));
        let _e412 = (*metallic_3);
        let _e413 = water;
        (*metallic_3) = mix(_e412, 0f, _e413);
        let _e415 = (*roughness_6);
        let _e416 = water;
        (*roughness_6) = mix(_e415, 0.02f, _e416);
        let _e418 = (*ao_2);
        let _e419 = water;
        (*ao_2) = mix(_e418, 1f, _e419);
        let _e421 = rings;
        if (_e421 > 0f) {
            let _e423 = rings;
            let _e424 = world_1;
            param_128 = _e424.xz;
            let _e428 = unnamed.camera[3u];
            param_129 = _e428;
            let _e429 = ripples_u0028_vf2_u003b_f1_u003b((&param_128), (&param_129));
            local_18 = (_e429 * _e423);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e431 = local_18;
        slope_2 = _e431;
        let _e432 = (*n_14);
        let _e434 = slope_2[0u];
        let _e437 = slope_2[1u];
        let _e441 = water;
        (*n_14) = normalize(mix(_e432, normalize(vec3<f32>(-(_e434), 1f, -(_e437))), vec3(_e441)));
    }
    let _e445 = snow;
    if (_e445 > 0f) {
        let _e447 = up;
        let _e449 = snow;
        let _e452 = snow;
        let _e455 = pattern;
        let _e458 = world_1;
        param_130 = (_e458.xz * 9.1f);
        let _e461 = noise2_u0028_vf2_u003b((&param_130));
        lying = (smoothstep(0.35f, 0.8f, _e447) * smoothstep(((1f - _e449) - 0.1f), ((1f - _e452) + 0.1f), ((1f - (0.5f * _e455)) - (0.5f * _e461))));
        let _e466 = (*base_4);
        let _e467 = lying;
        (*base_4) = mix(_e466, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e467));
        let _e470 = (*metallic_3);
        let _e471 = lying;
        (*metallic_3) = mix(_e470, 0f, _e471);
        let _e473 = (*roughness_6);
        let _e474 = lying;
        (*roughness_6) = mix(_e473, 0.7f, _e474);
        let _e476 = (*ao_2);
        let _e477 = lying;
        (*ao_2) = mix(_e476, 1f, _e477);
        let _e479 = (*n_14);
        let _e480 = (*geometric);
        let _e481 = lying;
        (*n_14) = normalize(mix(_e479, _e480, vec3(_e481)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e270 = gl_FrontFacing_1;
    let _e272 = mapRegion_1[3u];
    return (_e270 == ((i32(_e272) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_19: vec2<f32>;

    let _e273 = mapRegion_1[1u];
    let _e275 = (*bit);
    if ((i32(_e273) & _e275) != 0i) {
        let _e278 = coord_1;
        local_19 = _e278.zw;
    } else {
        let _e280 = coord_1;
        local_19 = _e280.xy;
    }
    let _e282 = local_19;
    return _e282;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e272 = mapRegion_1[0u];
    let _e274 = (*bit_1);
    return ((i32(_e272) & _e274) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_131: i32;
    var param_132: i32;
    var flags: i32;
    var mode: i32;
    var phi_368_: bool;
    var phi_382_: bool;

    let _e276 = unnamed.baseFactor;
    let _e277 = albedo_1;
    base_5 = (_e276 * _e277);
    param_131 = 1i;
    let _e279 = hasMap_u0028_i1_u003b((&param_131));
    if _e279 {
        param_132 = 1i;
        let _e280 = mapUV_u0028_i1_u003b((&param_132));
        let _e281 = textureSample(baseMapTexture, baseMapSampler, _e280);
        let _e282 = base_5;
        base_5 = (_e282 * _e281);
    }
    let _e285 = mapRegion_1[3u];
    flags = i32(_e285);
    let _e287 = flags;
    mode = (_e287 & 3i);
    let _e289 = flags;
    let _e291 = ((_e289 & 4i) == 0i);
    phi_368_ = _e291;
    if _e291 {
        let _e292 = backFace_u0028_();
        phi_368_ = _e292;
    }
    let _e294 = phi_368_;
    if _e294 {
        discard;
    }
    let _e295 = mode;
    let _e296 = (_e295 == 1i);
    phi_382_ = _e296;
    if _e296 {
        let _e298 = base_5[3u];
        let _e300 = mapRegion_1[2u];
        phi_382_ = (_e298 < _e300);
    }
    let _e303 = phi_382_;
    if _e303 {
        discard;
    }
    let _e304 = mode;
    if (_e304 != 2i) {
        base_5[3u] = 1f;
    }
    let _e307 = base_5;
    return _e307;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_15: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_133: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_20: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;

    let _e287 = world_1;
    let _e288 = dpdx(_e287);
    dx = _e288;
    let _e289 = world_1;
    let _e290 = dpdy(_e289);
    dy = _e290;
    param_133 = 2i;
    let _e291 = mapUV_u0028_i1_u003b((&param_133));
    normalUV = _e291;
    let _e292 = normalUV;
    let _e293 = dpdx(_e292);
    uvX = _e293;
    let _e294 = normalUV;
    let _e295 = dpdy(_e294);
    uvY = _e295;
    let _e297 = uvX[0u];
    let _e299 = uvY[1u];
    let _e302 = uvX[1u];
    let _e304 = uvY[0u];
    det_1 = ((_e297 * _e299) - (_e302 * _e304));
    let _e307 = det_1;
    let _e308 = det_1;
    let _e310 = uvX;
    let _e311 = uvX;
    let _e314 = uvY;
    let _e315 = uvY;
    if ((_e307 * _e308) <= ((0.0000000001f * dot(_e310, _e311)) * dot(_e314, _e315))) {
        let _e319 = (*n_15);
        return _e319;
    }
    let _e320 = dx;
    let _e322 = uvY[1u];
    let _e324 = dy;
    let _e326 = uvX[1u];
    let _e329 = det_1;
    du = (((_e320 * _e322) - (_e324 * _e326)) * sign(_e329));
    let _e332 = dy;
    let _e334 = uvX[0u];
    let _e336 = dx;
    let _e338 = uvY[0u];
    let _e341 = det_1;
    dv = (((_e332 * _e334) - (_e336 * _e338)) * sign(_e341));
    let _e344 = du;
    let _e345 = (*n_15);
    let _e346 = (*n_15);
    let _e347 = du;
    tangent = (_e344 - (_e345 * dot(_e346, _e347)));
    let _e351 = tangent;
    let _e352 = tangent;
    let _e354 = du;
    let _e355 = du;
    if (dot(_e351, _e352) <= (0.0000000001f * dot(_e354, _e355))) {
        let _e359 = (*n_15);
        return _e359;
    }
    let _e360 = tangent;
    tangent = normalize(_e360);
    let _e362 = (*n_15);
    let _e363 = tangent;
    bitangent = cross(_e362, _e363);
    let _e365 = bitangent;
    let _e366 = dv;
    handedness = dot(_e365, _e366);
    let _e368 = handedness;
    let _e369 = handedness;
    let _e371 = dv;
    let _e372 = dv;
    if ((_e368 * _e369) <= (0.0000000001f * dot(_e371, _e372))) {
        let _e376 = (*n_15);
        return _e376;
    }
    let _e377 = (*sampleRGB);
    local_20 = ((_e377 * 2f) - vec3(1f));
    let _e383 = unnamed.emissionNormal[3u];
    let _e384 = local_20;
    let _e386 = (_e384.xy * _e383);
    local_20[0u] = _e386.x;
    local_20[1u] = _e386.y;
    let _e391 = tangent;
    let _e393 = local_20[0u];
    let _e395 = bitangent;
    let _e396 = handedness;
    let _e400 = local_20[1u];
    let _e403 = (*n_15);
    let _e405 = local_20[2u];
    param_134 = (((_e391 * _e393) + ((_e395 * sign(_e396)) * _e400)) + (_e403 * _e405));
    let _e408 = (*n_15);
    param_135 = _e408;
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
    return _e409;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_138: i32;
    var encoded: vec3<f32>;
    var param_139: i32;
    var xy: vec2<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: i32;
    var param_143: i32;
    var param_144: i32;
    var param_145: i32;
    var param_146: i32;
    var param_147: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: f32;
    var param_152: f32;
    var param_153: f32;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var transmittedFraction: f32;
    var local_21: f32;
    var shadedBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var l_5: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec2<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var param_168: f32;
    var param_169: f32;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var first_1: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_22: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_173: i32;
    var entry_1: vec2<f32>;
    var local_23: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_174: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_175: i32;
    var intensity_1: vec4<f32>;
    var param_176: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_177: i32;
    var settings_1: vec4<f32>;
    var param_178: i32;
    var angle: f32;
    var param_179: f32;
    var param_180: bool;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: f32;
    var param_184: f32;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: f32;
    var param_188: f32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: f32;
    var param_194: f32;
    var param_195: f32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var param_201: f32;
    var param_202: vec3<f32>;
    var view_1: i32;
    var param_203: i32;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: f32;
    var radiance: vec3<f32>;
    var param_211: vec3<f32>;
    var fresnelLoss: f32;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var param_215: vec3<f32>;
    var phi_5757_: bool;
    var phi_5844_: bool;
    var phi_5852_: bool;
    var phi_5858_: bool;

    let _e409 = unnamed.emissionNormal;
    emission = _e409.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e411 = surfaceNormal_1;
    param_136 = _e411;
    param_137 = vec3<f32>(0f, 1f, 0f);
    let _e412 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_136), (&param_137));
    n_16 = _e412;
    let _e413 = world_1;
    let _e414 = dpdx(_e413);
    dpdx_4 = _e414;
    let _e415 = world_1;
    let _e416 = dpdy(_e415);
    dpdy_4 = _e416;
    let _e418 = gl_FragCoord_1[2u];
    let _e419 = dpdx(_e418);
    let _e421 = gl_FragCoord_1[2u];
    let _e422 = dpdy(_e421);
    depthSlope_2 = vec2<f32>(_e419, _e422);
    param_138 = 2i;
    let _e424 = hasMap_u0028_i1_u003b((&param_138));
    if _e424 {
        param_139 = 2i;
        let _e425 = mapUV_u0028_i1_u003b((&param_139));
        let _e426 = textureSample(normalMapTexture, normalMapSampler, _e425);
        encoded = _e426.xyz;
        let _e429 = mapRegion_1[3u];
        if ((i32(_e429) & 16i) != 0i) {
            let _e433 = encoded;
            xy = ((_e433.xy * 2f) - vec2(1f));
            let _e438 = xy;
            let _e439 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e438, _e439))))));
        }
        let _e447 = n_16;
        param_140 = _e447;
        let _e448 = encoded;
        param_141 = _e448;
        let _e449 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
        n_16 = _e449;
    }
    param_142 = 4i;
    let _e450 = hasMap_u0028_i1_u003b((&param_142));
    if _e450 {
        param_143 = 4i;
        let _e451 = mapUV_u0028_i1_u003b((&param_143));
        let _e452 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e451);
        let _e453 = _e452.yz;
        orm[1u] = _e453.x;
        orm[2u] = _e453.y;
    }
    param_144 = 8i;
    let _e458 = hasMap_u0028_i1_u003b((&param_144));
    if _e458 {
        param_145 = 8i;
        let _e459 = mapUV_u0028_i1_u003b((&param_145));
        let _e460 = textureSample(occlusionMapTexture, occlusionMapSampler, _e459);
        orm[0u] = _e460.x;
    }
    param_146 = 16i;
    let _e463 = hasMap_u0028_i1_u003b((&param_146));
    if _e463 {
        param_147 = 16i;
        let _e464 = mapUV_u0028_i1_u003b((&param_147));
        let _e465 = textureSample(emissiveMapTexture, emissiveMapSampler, _e464);
        let _e467 = emission;
        emission = (_e467 * _e465.xyz);
    }
    let _e469 = mappedBase_u0028_();
    base_6 = _e469;
    let _e470 = backFace_u0028_();
    if _e470 {
        let _e471 = n_16;
        n_16 = -(_e471);
    }
    let _e474 = metalRoughOcclusion[0u];
    let _e476 = orm[2u];
    metallic_4 = clamp((_e474 * _e476), 0f, 1f);
    let _e480 = metalRoughOcclusion[1u];
    let _e482 = orm[1u];
    roughness_7 = clamp((_e480 * _e482), 0.045f, 1f);
    let _e486 = orm[0u];
    let _e488 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e486, _e488);
    let _e493 = unnamed_1.weatherData[1i][3u];
    let _e494 = (_e493 > 0f);
    phi_5757_ = _e494;
    if !(_e494) {
        let _e498 = unnamed_1.weatherData[0i];
        let _e501 = unnamed_1.weatherData[0i];
        let _e506 = unnamed_1.weatherData[1i][0u];
        let _e511 = unnamed_1.weatherData[1i][1u];
        phi_5757_ = (((dot(_e498, _e501) + _e506) + _e511) > 0f);
    }
    let _e515 = phi_5757_;
    weather = _e515;
    if NO_WEATHER {
        weather = false;
    }
    let _e516 = weather;
    if _e516 {
        let _e517 = base_6;
        b_3 = _e517.xyz;
        let _e519 = surfaceNormal_1;
        param_148 = _e519;
        param_149 = vec3<f32>(0f, 1f, 0f);
        let _e520 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
        let _e521 = b_3;
        param_150 = _e521;
        let _e522 = metallic_4;
        param_151 = _e522;
        let _e523 = roughness_7;
        param_152 = _e523;
        let _e524 = ao_3;
        param_153 = _e524;
        let _e525 = n_16;
        param_154 = _e525;
        param_155 = _e520;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
        let _e526 = param_150;
        b_3 = _e526;
        let _e527 = param_151;
        metallic_4 = _e527;
        let _e528 = param_152;
        roughness_7 = _e528;
        let _e529 = param_153;
        ao_3 = _e529;
        let _e530 = param_154;
        n_16 = _e530;
        let _e531 = b_3;
        base_6[0u] = _e531.x;
        base_6[1u] = _e531.y;
        base_6[2u] = _e531.z;
    }
    let _e541 = unnamed_1.localLights[2i][3u];
    if (_e541 > 0.5f) {
        let _e544 = metalRoughOcclusion[3u];
        let _e546 = metallic_4;
        local_21 = (clamp(_e544, 0f, 1f) * (1f - _e546));
    } else {
        local_21 = 0f;
    }
    let _e549 = local_21;
    transmittedFraction = _e549;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e550 = base_6;
    let _e552 = transmittedFraction;
    shadedBase = (_e550.xyz * (1f - _e552));
    let _e556 = unnamed.camera;
    let _e558 = world_1;
    param_156 = (_e556.xyz - _e558);
    let _e560 = n_16;
    param_157 = _e560;
    let _e561 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_156), (&param_157));
    v_10 = _e561;
    let _e563 = unnamed.sun;
    param_158 = _e563.xyz;
    param_159 = vec3<f32>(0f, 0f, 0f);
    let _e565 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
    l_5 = _e565;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5844_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e569 = unnamed_1.cascadeView[3u];
        phi_5844_ = (_e569 < 0.5f);
    }
    let _e572 = phi_5844_;
    phi_5852_ = _e572;
    if !(_e572) {
        let _e574 = n_16;
        let _e575 = l_5;
        phi_5852_ = (dot(_e574, _e575) > 0f);
    }
    let _e579 = phi_5852_;
    phi_5858_ = _e579;
    if !(_e579) {
        let _e581 = debugView_u0028_();
        phi_5858_ = (_e581 == 9i);
    }
    let _e584 = phi_5858_;
    if _e584 {
        let _e585 = surfaceNormal_1;
        param_160 = _e585;
        let _e586 = n_16;
        param_161 = _e586;
        let _e587 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
        param_162 = _e587;
        let _e588 = dpdx_4;
        param_163 = _e588;
        let _e589 = dpdy_4;
        param_164 = _e589;
        let _e590 = depthSlope_2;
        param_165 = _e590;
        let _e591 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_162), (&param_163), (&param_164), (&param_165));
        shadow_1 = _e591;
        let _e592 = shadow_1;
        if (_e592 > 0f) {
            let _e596 = unnamed_1.skyLight[0i];
            let _e598 = shadedBase;
            param_166 = _e598;
            let _e599 = metallic_4;
            param_167 = _e599;
            let _e600 = roughness_7;
            param_168 = _e600;
            param_169 = 1f;
            let _e601 = n_16;
            param_170 = _e601;
            let _e602 = v_10;
            param_171 = _e602;
            let _e603 = l_5;
            param_172 = _e603;
            let _e604 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_166), (&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172));
            let _e606 = shadow_1;
            direct_1 = ((_e596.xyz * _e604) * _e606);
        }
    }
    first_1 = 0i;
    count_4 = 0i;
    let _e611 = unnamed_1.localLights[0i][0u];
    clustered = (_e611 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e613 = clustered;
    if _e613 {
        let _e616 = unnamed_1.localLights[1i];
        grid_3 = _e616;
        let _e619 = unnamed_1.localLights[2i];
        slices = _e619;
        let _e620 = screenPosition;
        let _e623 = screenPosition[2u];
        ndc_6 = (_e620.xy / vec2(_e623));
        let _e626 = ndc_6;
        let _e630 = grid_3;
        let _e634 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e626 * 0.5f) + vec2(0.5f)) * _e630.xy)), vec2<f32>(0f, 0f), (_e634.xy - vec2(1f))));
        let _e640 = world_1;
        let _e642 = unnamed.camera;
        range_1 = length((_e640 - _e642.xyz));
        let _e646 = range_1;
        let _e648 = slices[0u];
        if (_e646 <= _e648) {
            local_22 = 0i;
        } else {
            let _e650 = range_1;
            let _e652 = slices[0u];
            let _e656 = slices[1u];
            local_22 = i32(floor((log((_e650 / _e652)) * _e656)));
        }
        let _e660 = local_22;
        slice = _e660;
        let _e661 = slice;
        let _e663 = grid_3[2u];
        if (_e661 < i32(_e663)) {
            let _e666 = slice;
            let _e668 = grid_3[1u];
            let _e672 = tile_3[1u];
            let _e675 = grid_3[0u];
            let _e679 = tile_3[0u];
            cluster = ((((_e666 * i32(_e668)) + _e672) * i32(_e675)) + _e679);
            let _e682 = grid_3[3u];
            let _e684 = cluster;
            param_173 = (i32(_e682) + (_e684 / 2i));
            let _e687 = lightTexel_u0028_i1_u003b((&param_173));
            ranges = _e687;
            let _e688 = cluster;
            if ((_e688 & 1i) == 0i) {
                let _e691 = ranges;
                local_23 = _e691.xy;
            } else {
                let _e693 = ranges;
                local_23 = _e693.zw;
            }
            let _e695 = local_23;
            entry_1 = _e695;
            let _e697 = entry_1[0u];
            first_1 = i32(_e697);
            let _e700 = entry_1[1u];
            count_4 = i32(_e700);
        }
    }
    k_3 = 0i;
    loop {
        let _e702 = k_3;
        let _e703 = count_4;
        if (_e702 < _e703) {
            let _e705 = first_1;
            let _e706 = k_3;
            item = (_e705 + _e706);
            let _e711 = unnamed_1.localLights[2i][2u];
            let _e713 = item;
            param_174 = (i32(_e711) + (_e713 / 4i));
            let _e716 = lightTexel_u0028_i1_u003b((&param_174));
            let _e717 = item;
            let _e718 = (_e717 & 3i);
            i_7 = i32(select(select(select(_e716[0i], _e716[1i], (1i == _e718)), _e716[2i], (2i == _e718)), _e716[3i], (3i == _e718)));
            let _e734 = i_7;
            offset_13 = (4i * _e734);
            let _e736 = offset_13;
            param_175 = _e736;
            let _e737 = lightTexel_u0028_i1_u003b((&param_175));
            source = _e737;
            let _e738 = offset_13;
            param_176 = (_e738 + 1i);
            let _e740 = lightTexel_u0028_i1_u003b((&param_176));
            intensity_1 = _e740;
            let _e741 = intensity_1;
            if !(any((_e741.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e746 = source;
            let _e748 = world_1;
            delta_1 = (_e746.xyz - _e748);
            let _e750 = delta_1;
            let _e751 = delta_1;
            d2_ = dot(_e750, _e751);
            let _e754 = source[3u];
            let _e756 = source[3u];
            r2_ = (_e754 * _e756);
            let _e758 = d2_;
            let _e760 = d2_;
            let _e761 = r2_;
            if ((_e758 <= 0.00000000000000000001f) || (_e760 >= _e761)) {
                continue;
            }
            let _e764 = delta_1;
            let _e765 = d2_;
            toward = (_e764 * inverseSqrt(_e765));
            let _e768 = n_16;
            let _e769 = toward;
            if (dot(_e768, _e769) <= 0f) {
                continue;
            }
            let _e772 = d2_;
            let _e773 = r2_;
            ratio = (_e772 / _e773);
            let _e775 = ratio;
            let _e776 = ratio;
            cutoff = max(0f, (1f - (_e775 * _e776)));
            let _e780 = cutoff;
            let _e781 = cutoff;
            let _e783 = d2_;
            attenuation = ((_e780 * _e781) / max(_e783, 0.0001f));
            let _e787 = intensity_1[3u];
            spot_1 = (_e787 > 0.5f);
            let _e789 = offset_13;
            param_177 = (_e789 + 2i);
            let _e791 = lightTexel_u0028_i1_u003b((&param_177));
            cone = _e791;
            let _e792 = offset_13;
            param_178 = (_e792 + 3i);
            let _e794 = lightTexel_u0028_i1_u003b((&param_178));
            settings_1 = _e794;
            let _e795 = spot_1;
            if _e795 {
                let _e796 = cone;
                let _e798 = toward;
                angle = dot(_e796.xyz, -(_e798));
                let _e801 = angle;
                let _e803 = cone[3u];
                if (_e801 <= _e803) {
                    continue;
                }
                let _e806 = settings_1[0u];
                let _e808 = cone[3u];
                if (_e806 > _e808) {
                    let _e811 = cone[3u];
                    let _e813 = settings_1[0u];
                    let _e814 = angle;
                    let _e816 = attenuation;
                    attenuation = (_e816 * smoothstep(_e811, _e813, _e814));
                }
            }
            let _e819 = settings_1[1u];
            if (_e819 > 0.5f) {
                let _e821 = d2_;
                let _e824 = settings_1[1u];
                param_179 = _e824;
                let _e825 = spot_1;
                param_180 = _e825;
                let _e826 = source;
                param_181 = _e826.xyz;
                let _e828 = toward;
                param_182 = _e828;
                param_183 = sqrt(_e821);
                let _e830 = cone[3u];
                param_184 = _e830;
                let _e831 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
                let _e832 = attenuation;
                attenuation = (_e832 * _e831);
            }
            let _e834 = shadedBase;
            param_185 = _e834;
            let _e835 = metallic_4;
            param_186 = _e835;
            let _e836 = roughness_7;
            param_187 = _e836;
            let _e838 = settings_1[3u];
            param_188 = _e838;
            let _e839 = n_16;
            param_189 = _e839;
            let _e840 = v_10;
            param_190 = _e840;
            let _e841 = toward;
            param_191 = _e841;
            let _e842 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
            let _e843 = intensity_1;
            let _e846 = attenuation;
            let _e849 = direct_1;
            direct_1 = (_e849 + ((_e842 * _e843.xyz) * (_e846 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e851 = k_3;
            k_3 = (_e851 + 1i);
        }
    }
    let _e853 = shadedBase;
    param_192 = _e853;
    let _e854 = metallic_4;
    param_193 = _e854;
    let _e855 = roughness_7;
    param_194 = _e855;
    let _e856 = ao_3;
    param_195 = _e856;
    let _e857 = n_16;
    param_196 = _e857;
    let _e858 = v_10;
    param_197 = _e858;
    let _e859 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
    let _e860 = param_198;
    reflection_2 = _e860;
    ambient_1 = _e859;
    let _e861 = shadedBase;
    param_199 = _e861;
    let _e862 = metallic_4;
    param_200 = _e862;
    let _e863 = ao_3;
    param_201 = _e863;
    let _e864 = n_16;
    param_202 = _e864;
    let _e865 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_199), (&param_200), (&param_201), (&param_202));
    flash_1 = _e865;
    let _e866 = debugView_u0028_();
    view_1 = _e866;
    let _e867 = view_1;
    if (_e867 != 0i) {
        let _e869 = direct_1;
        let _e870 = flash_1;
        let _e874 = unnamed.sun[3u];
        let _e876 = ambient_1;
        let _e877 = reflection_2;
        let _e881 = unnamed.sun[3u];
        let _e883 = reflection_2;
        let _e886 = unnamed.sun[3u];
        let _e888 = view_1;
        param_203 = _e888;
        let _e889 = base_6;
        param_204 = _e889.xyz;
        let _e891 = n_16;
        param_205 = _e891;
        let _e892 = roughness_7;
        param_206 = _e892;
        param_207 = ((_e869 + _e870) * _e874);
        param_208 = ((_e876 - _e877) * _e881);
        param_209 = (_e883 * _e886);
        let _e893 = shadow_1;
        param_210 = _e893;
        let _e894 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
        return _e894;
    }
    let _e895 = flash_1;
    let _e896 = ambient_1;
    ambient_1 = (_e896 + _e895);
    let _e898 = direct_1;
    let _e899 = ambient_1;
    let _e901 = emission;
    param_211 = ((_e898 + _e899) + _e901);
    let _e903 = applyHaze_u0028_vf3_u003b((&param_211));
    let _e906 = unnamed.sun[3u];
    radiance = (_e903 * _e906);
    let _e908 = transmittedFraction;
    if (_e908 > 0f) {
        let _e910 = n_16;
        let _e911 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e910, _e911), 0f, 1f)), 5f)));
        let _e918 = n_16;
        param_212 = _e918;
        let _e919 = v_10;
        param_213 = _e919;
        let _e920 = roughness_7;
        param_214 = _e920;
        let _e921 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_212), (&param_213), (&param_214));
        let _e922 = base_6;
        let _e925 = transmittedFraction;
        let _e926 = fresnelLoss;
        let _e930 = radiance;
        radiance = (_e930 + ((_e921 * _e922.xyz) * (_e925 * (1f - _e926))));
    }
    let _e933 = surfaceMode[1u];
    if (_e933 > 0.5f) {
        let _e935 = radiance;
        let _e938 = clamp(_e935, vec3(0f), vec3(65504f));
        let _e940 = base_6[3u];
        return vec4<f32>(_e938.x, _e938.y, _e938.z, _e940);
    }
    let _e945 = radiance;
    param_215 = _e945;
    let _e946 = linearToSrgb_u0028_vf3_u003b((&param_215));
    let _e948 = base_6[3u];
    return vec4<f32>(_e946.x, _e946.y, _e946.z, _e948);
}

fn main_1() {
    let _e270 = gl_FragCoord_1;
    let _e273 = unnamed.pixelToNdc;
    let _e277 = unnamed.pixelToNdc;
    let _e279 = ((_e270.xy * _e273.xy) + _e277.zw);
    let _e282 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e279.x, _e279.y, 1f, _e282);
    let _e287 = unnamed.drawMaterial;
    let _e288 = _e287.xy;
    let _e290 = unnamed.drawTransmission;
    let _e291 = _e290.yz;
    surfaceMode = vec4<f32>(_e288.x, _e288.y, _e291.x, _e291.y);
    let _e298 = unnamed.drawFactors;
    let _e299 = _e298.xyz;
    let _e302 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e299.x, _e299.y, _e299.z, _e302);
    let _e307 = physicalColor_u0028_();
    pixel = _e307;
    let _e308 = debugView_u0028_();
    if (_e308 == 0i) {
        let _e310 = softEdge_u0028_();
        let _e312 = pixel[3u];
        pixel[3u] = (_e312 * _e310);
    }
    return;
}

@fragment
fn main(@location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(1) coord: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(0) albedo: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(2) world: vec3<f32>, @location(4) shadowCoord: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(5) lightmapCoord: vec3<f32>, @location(7) @interpolate(flat) pointSource: vec4<f32>) -> @location(0) vec4<f32> {
    mapRegion_1 = mapRegion;
    coord_1 = coord;
    gl_FrontFacing_1 = gl_FrontFacing;
    albedo_1 = albedo;
    gl_FragCoord_1 = gl_FragCoord;
    world_1 = world;
    shadowCoord_1 = shadowCoord;
    surfaceNormal_1 = surfaceNormal;
    lightmapCoord_1 = lightmapCoord;
    pointSource_1 = pointSource;
    main_1();
    let _e21 = pixel;
    return _e21;
}
