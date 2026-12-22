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
    weatherData: array<vec4<f32>, 20>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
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

    let _e281 = screenPosition[3u];
    reach = _e281;
    let _e282 = reach;
    if (_e282 <= 0f) {
        return 1f;
    }
    let _e284 = screenPosition;
    let _e287 = screenPosition[2u];
    ndc = (_e284.xy / vec2(_e287));
    let _e290 = ndc;
    uv = ((_e290 * 0.5f) + vec2(0.5f));
    let _e295 = uv[1u];
    uv[1u] = (1f - _e295);
    let _e298 = uv;
    let _e299 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e298, 0f);
    d = _e299.x;
    let _e301 = d;
    if (_e301 >= 0.9999998f) {
        return 1f;
    }
    let _e304 = unnamed_1.cameraInverse;
    let _e305 = ndc;
    let _e306 = d;
    hit = (_e304 * vec4<f32>(_e305.x, _e305.y, _e306, 1f));
    let _e312 = hit[3u];
    let _e313 = hit;
    let _e316 = (_e313.xyz / vec3(_e312));
    hit[0u] = _e316.x;
    hit[1u] = _e316.y;
    hit[2u] = _e316.z;
    let _e323 = hit;
    let _e325 = world_1;
    behind = (_e323.xyz - _e325);
    let _e327 = behind;
    let _e328 = world_1;
    let _e330 = unnamed.camera;
    if (dot(_e327, (_e328 - _e330.xyz)) > 0f) {
        let _e335 = behind;
        local = length(_e335);
    } else {
        local = 0f;
    }
    let _e337 = local;
    gap = _e337;
    let _e338 = reach;
    let _e339 = gap;
    return smoothstep(0f, _e338, _e339);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e273 = mapRegion_1[3u];
    return ((i32(_e273) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e273 = (*c);
    (*c) = clamp(_e273, vec3(0f), vec3(1f));
    let _e277 = (*c);
    let _e282 = (*c);
    let _e284 = (*c);
    return select(((pow(_e277, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e282 * 12.92f), (_e284 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e273 = (*c_1);
    let _e279 = (*c_1);
    let _e282 = (*c_1);
    return select(pow(((_e273 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e279 / vec3(12.92f)), (_e282 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5360_: bool;

    let _e287 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e287));
    let _e290 = gl_FragCoord_1;
    let _e292 = size;
    uv_1 = (_e290.xy / _e292);
    let _e295 = surfaceMode[3u];
    if (_e295 > 0f) {
        let _e297 = (*v);
        let _e299 = (*n);
        let _e301 = surfaceMode[2u];
        ray = refract(-(_e297), _e299, (1f / max(_e301, 1f)));
        let _e306 = unnamed_1.cameraViewProjection;
        let _e307 = world_1;
        entry = (_e306 * vec4<f32>(_e307.x, _e307.y, _e307.z, 1f));
        let _e314 = unnamed_1.cameraViewProjection;
        let _e315 = world_1;
        let _e316 = ray;
        let _e318 = surfaceMode[3u];
        let _e320 = (_e315 + (_e316 * _e318));
        exitClip = (_e314 * vec4<f32>(_e320.x, _e320.y, _e320.z, 1f));
        let _e327 = entry[3u];
        let _e328 = (_e327 > 0f);
        phi_5360_ = _e328;
        if _e328 {
            let _e330 = exitClip[3u];
            phi_5360_ = (_e330 > 0f);
        }
        let _e333 = phi_5360_;
        if _e333 {
            let _e334 = exitClip;
            let _e337 = exitClip[3u];
            let _e340 = entry;
            let _e343 = entry[3u];
            screenShift = (((_e334.xy / vec2(_e337)) - (_e340.xy / vec2(_e343))) * 0.5f);
            let _e349 = screenShift[1u];
            screenShift[1u] = -(_e349);
            let _e352 = screenShift;
            let _e353 = uv_1;
            uv_1 = (_e353 + _e352);
        }
    }
    let _e355 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e355));
    let _e360 = uv_1;
    let _e361 = size;
    let _e364 = limit;
    let _e366 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e360, (vec2(0.5f) / _e361), _e364));
    c_2 = _e366.xyz;
    let _e368 = (*roughness);
    let _e369 = (*roughness);
    let _e373 = size[1u];
    blurTexels = (((_e368 * _e369) * 0.02f) * _e373);
    let _e375 = blurTexels;
    if (_e375 >= 1f) {
        let _e377 = blurTexels;
        let _e378 = size;
        step_ = (vec2(_e377) / _e378);
        let _e381 = uv_1;
        let _e383 = step_[0u];
        let _e385 = step_[1u];
        let _e388 = size;
        let _e391 = limit;
        let _e393 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e381 + vec2<f32>(_e383, _e385)), (vec2(0.5f) / _e388), _e391));
        let _e395 = c_2;
        c_2 = (_e395 + _e393.xyz);
        let _e397 = uv_1;
        let _e399 = step_[0u];
        let _e402 = step_[1u];
        let _e405 = size;
        let _e408 = limit;
        let _e410 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e397 + vec2<f32>(-(_e399), _e402)), (vec2(0.5f) / _e405), _e408));
        let _e412 = c_2;
        c_2 = (_e412 + _e410.xyz);
        let _e414 = uv_1;
        let _e416 = step_[0u];
        let _e418 = step_[1u];
        let _e422 = size;
        let _e425 = limit;
        let _e427 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e414 + vec2<f32>(_e416, -(_e418))), (vec2(0.5f) / _e422), _e425));
        let _e429 = c_2;
        c_2 = (_e429 + _e427.xyz);
        let _e431 = uv_1;
        let _e432 = step_;
        let _e434 = size;
        let _e437 = limit;
        let _e439 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e431 - _e432), (vec2(0.5f) / _e434), _e437));
        let _e441 = c_2;
        c_2 = (_e441 + _e439.xyz);
        let _e443 = c_2;
        c_2 = (_e443 * 0.2f);
    }
    let _e446 = surfaceMode[1u];
    if (_e446 > 0.5f) {
        let _e448 = c_2;
        local_1 = _e448;
    } else {
        let _e449 = c_2;
        param = _e449;
        let _e450 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e450;
    }
    let _e451 = local_1;
    return _e451;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e276 = unnamed.sun;
    let _e279 = unnamed.sun;
    if (dot(_e276.xyz, _e279.xyz) > 0.00000000000000000001f) {
        let _e283 = (*light);
        local_2 = (0.74f * (1f - pow(_e283, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e287 = local_2;
    away = _e287;
    let _e289 = unnamed.fog;
    let _e291 = away;
    return mix(_e289.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e291));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_1: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e282 = unnamed.fog[3u];
    if (_e282 <= 0f) {
        let _e284 = (*c_3);
        return _e284;
    }
    let _e285 = world_1;
    let _e287 = unnamed.camera;
    path = (_e285 - _e287.xyz);
    let _e290 = path;
    dist = length(_e290);
    let _e292 = path;
    let _e293 = dist;
    let _e298 = unnamed.sun;
    light_1 = max(0f, dot((_e292 / vec3(max(_e293, 0.001f))), _e298.xyz));
    let _e304 = unnamed.fog[3u];
    let _e306 = dist;
    let _e311 = world_1[1u];
    air = (1f - exp(((-(_e304) * max(0f, (_e306 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e311 * 0.05f)), 0f, 1f))))));
    let _e320 = light_1;
    param_1 = _e320;
    let _e321 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e321;
    let _e322 = light_1;
    let _e325 = light_1;
    let _e330 = airColor;
    airColor = (_e330 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e322, 38f)) + (0.29f * pow(_e325, 7f)))));
    let _e332 = (*c_3);
    let _e333 = airColor;
    param_2 = _e333;
    let _e334 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e335 = air;
    return mix(_e332, _e334, vec3(_e335));
}

fn debugDraw_u0028_() -> i32 {
    let _e273 = mapRegion_1[3u];
    return (i32(_e273) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e286 = (*view);
    if (_e286 == 1i) {
        let _e288 = (*base);
        param_3 = _e288;
        let _e289 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e289;
    } else {
        let _e290 = (*view);
        if (_e290 == 2i) {
            let _e292 = (*n_1);
            c_4 = clamp(((_e292 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e299 = (*view);
            if (_e299 == 3i) {
                let _e301 = (*roughness_1);
                c_4 = vec3(_e301);
            } else {
                let _e303 = (*view);
                if (_e303 == 4i) {
                    let _e305 = world_1;
                    let _e307 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e305, _e307.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e316 = (*view);
                    if (_e316 == 5i) {
                        let _e318 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e318 + 1i)) * 10368889u) & 16777215u);
                        let _e323 = id;
                        let _e327 = id;
                        let _e332 = id;
                        c_4 = (vec3<f32>(f32((_e323 >> u32(16i))), f32(((_e327 >> u32(8i)) & 255u)), f32((_e332 & 255u))) / vec3(255f));
                    } else {
                        let _e338 = (*view);
                        if (_e338 == 6i) {
                            let _e340 = (*direct);
                            param_4 = _e340;
                            let _e341 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e341;
                        } else {
                            let _e342 = (*view);
                            if (_e342 == 7i) {
                                let _e344 = (*indirect);
                                param_5 = _e344;
                                let _e345 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e345;
                            } else {
                                let _e346 = (*view);
                                if (_e346 == 8i) {
                                    let _e348 = (*reflection);
                                    param_6 = _e348;
                                    let _e349 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e349;
                                } else {
                                    let _e350 = (*view);
                                    if (_e350 == 9i) {
                                        let _e352 = (*shadow);
                                        c_4 = vec3(_e352);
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
    let _e354 = c_4;
    return vec4<f32>(_e354.x, _e354.y, _e354.z, 1f);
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

    let _e286 = unnamed_1.weatherData[1i][3u];
    count = i32(_e286);
    let _e290 = unnamed_1.weatherData[2i];
    let _e295 = unnamed_1.weatherData[3i][3u];
    slant = (_e290.xy / vec2(max(_e295, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e299 = i;
        if (_e299 < 8i) {
            let _e301 = i;
            let _e302 = count;
            if (_e301 >= _e302) {
                break;
            }
            let _e304 = i;
            let _e309 = unnamed_1.weatherData[(4i + (2i * _e304))];
            lo = _e309.xyz;
            let _e311 = i;
            let _e316 = unnamed_1.weatherData[(5i + (2i * _e311))];
            hi = _e316.xyz;
            let _e319 = lo[1u];
            let _e321 = (*p)[1u];
            h = (_e319 - _e321);
            let _e323 = h;
            if (_e323 < 0f) {
                continue;
            }
            let _e325 = (*p);
            let _e327 = slant;
            let _e328 = h;
            q = (_e325.xz - (_e327 * _e328));
            let _e332 = q[0u];
            let _e334 = lo[0u];
            let _e337 = hi[0u];
            let _e339 = q[0u];
            let _e343 = q[1u];
            let _e345 = lo[2u];
            let _e348 = hi[2u];
            let _e350 = q[1u];
            inside = min(min((_e332 - _e334), (_e337 - _e339)), min((_e343 - _e345), (_e348 - _e350)));
            let _e354 = h;
            edge = (0.08f + (0.03f * _e354));
            let _e357 = cover;
            let _e358 = edge;
            let _e360 = edge;
            let _e361 = inside;
            cover = max(_e357, smoothstep(-(_e358), _e360, _e361));
            continue;
        } else {
            break;
        }
        continuing {
            let _e364 = i;
            i = (_e364 + 1i);
        }
    }
    let _e366 = cover;
    return _e366;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e282 = unnamed_1.weatherData[1i][2u];
    flash = _e282;
    let _e283 = flash;
    if (NO_WEATHER || (_e283 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e286 = world_1;
    param_7 = _e286;
    let _e287 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e287));
    let _e290 = flash;
    let _e291 = open;
    let _e295 = unnamed_1.weatherData[3i];
    let _e298 = (*base_1);
    let _e300 = (*metallic);
    let _e303 = (*ao);
    let _e306 = (*n_2)[1u];
    return (((((_e295.xyz * (_e290 * _e291)) * _e298) * (1f - _e300)) * _e303) * (0.35f + (0.65f * max(_e306, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e274 = (*uv_2);
    let _e275 = (*pitch);
    let _e280 = (*pitch);
    return ((vec2(1f) + (_e274 * (_e275 - 2f))) / vec2(_e280));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2610_: bool;

    let _e274 = (*ray_1);
    a = abs(_e274);
    let _e277 = a[0u];
    let _e279 = a[1u];
    let _e280 = (_e277 >= _e279);
    phi_2610_ = _e280;
    if _e280 {
        let _e282 = a[0u];
        let _e284 = a[2u];
        phi_2610_ = (_e282 >= _e284);
    }
    let _e287 = phi_2610_;
    if _e287 {
        let _e289 = (*ray_1)[0u];
        return select(1i, 0i, (_e289 >= 0f));
    }
    let _e293 = a[1u];
    let _e295 = a[2u];
    if (_e293 >= _e295) {
        let _e298 = (*ray_1)[1u];
        return select(3i, 2i, (_e298 >= 0f));
    }
    let _e302 = (*ray_1)[2u];
    return select(5i, 4i, (_e302 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_8: vec3<f32>;
    var st: vec2<f32>;
    var local_3: f32;
    var local_4: f32;
    var local_5: f32;
    var param_9: vec2<f32>;
    var param_10: f32;

    let _e282 = (*d_1);
    param_8 = _e282;
    let _e283 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e283;
    let _e284 = face;
    if (_e284 < 2i) {
        let _e286 = face;
        if (_e286 == 0i) {
            let _e289 = (*d_1)[2u];
            local_3 = -(_e289);
        } else {
            let _e292 = (*d_1)[2u];
            local_3 = _e292;
        }
        let _e293 = local_3;
        let _e295 = (*d_1)[1u];
        let _e299 = (*d_1)[0u];
        st = (vec2<f32>(_e293, -(_e295)) / vec2(abs(_e299)));
    } else {
        let _e303 = face;
        if (_e303 < 4i) {
            let _e306 = (*d_1)[0u];
            let _e307 = face;
            if (_e307 == 2i) {
                let _e310 = (*d_1)[2u];
                local_4 = _e310;
            } else {
                let _e312 = (*d_1)[2u];
                local_4 = -(_e312);
            }
            let _e314 = local_4;
            let _e317 = (*d_1)[1u];
            st = (vec2<f32>(_e306, _e314) / vec2(abs(_e317)));
        } else {
            let _e321 = face;
            if (_e321 == 4i) {
                let _e324 = (*d_1)[0u];
                local_5 = _e324;
            } else {
                let _e326 = (*d_1)[0u];
                local_5 = -(_e326);
            }
            let _e328 = local_5;
            let _e330 = (*d_1)[1u];
            let _e334 = (*d_1)[2u];
            st = (vec2<f32>(_e328, -(_e330)) / vec2(abs(_e334)));
        }
    }
    let _e338 = face;
    let _e341 = st;
    param_9 = ((_e341 * 0.5f) + vec2(0.5f));
    let _e345 = (*pitch_1);
    param_10 = _e345;
    let _e346 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e338), 0f) + _e346);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e281 = unnamed_1.localLights[0i][2u];
    c_5 = _e281;
    let _e285 = unnamed_1.localLights[0i][3u];
    s = _e285;
    let _e286 = c_5;
    let _e288 = (*direction)[0u];
    let _e290 = s;
    let _e292 = (*direction)[2u];
    let _e296 = (*direction)[1u];
    let _e297 = s;
    let _e299 = (*direction)[0u];
    let _e301 = c_5;
    let _e303 = (*direction)[2u];
    param_11 = vec3<f32>(((_e286 * _e288) - (_e290 * _e292)), _e296, ((_e297 * _e299) + (_e301 * _e303)));
    let _e307 = (*pitch_2);
    param_12 = _e307;
    let _e308 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e308;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e275 = (*face_1);
    let _e276 = (*layer);
    let _e281 = (*grid);
    let _e283 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e275 + vec2<f32>(0f, (6f + (8f * _e276)))) / _e281), 0f);
    return _e283.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e279 = (*roughness_2);
    row = (_e279 * 5f);
    let _e281 = (*face_2);
    let _e282 = row;
    let _e284 = (*layer_1);
    lo_1 = (_e281 + vec2<f32>(0f, (floor(_e282) + (8f * _e284))));
    let _e289 = (*face_2);
    let _e290 = row;
    let _e292 = (*layer_1);
    hi_1 = (_e289 + vec2<f32>(0f, (ceil(_e290) + (8f * _e292))));
    let _e297 = lo_1;
    let _e298 = (*grid_1);
    let _e300 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e297 / _e298), 0f);
    let _e302 = hi_1;
    let _e303 = (*grid_1);
    let _e305 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e302 / _e303), 0f);
    let _e307 = row;
    return mix(_e300.xyz, _e305.xyz, vec3(fract(_e307)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e282 = (*i_1);
    let _e287 = unnamed_1.reflectionData[(4i + (2i * _e282))];
    center = _e287.xyz;
    let _e289 = (*i_1);
    let _e294 = unnamed_1.reflectionData[(5i + (2i * _e289))];
    extents = _e294.xyz;
    let _e296 = center;
    let _e297 = extents;
    let _e299 = (*p_1);
    low = ((_e296 - _e297) - _e299);
    let _e301 = center;
    let _e302 = extents;
    let _e304 = (*p_1);
    high = ((_e301 + _e302) - _e304);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e306 = axis;
        if (_e306 < 3i) {
            let _e308 = axis;
            let _e310 = (*r)[_e308];
            if (abs(_e310) >= 0.000001f) {
                let _e313 = t;
                let _e314 = axis;
                let _e316 = low[_e314];
                let _e317 = axis;
                let _e319 = (*r)[_e317];
                let _e321 = axis;
                let _e323 = high[_e321];
                let _e324 = axis;
                let _e326 = (*r)[_e324];
                t = min(_e313, max((_e316 / _e319), (_e323 / _e326)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e330 = axis;
            axis = (_e330 + 1i);
        }
    }
    let _e332 = t;
    if (_e332 < 100000000000000000000000000000f) {
        let _e334 = (*p_1);
        let _e335 = (*r);
        let _e336 = t;
        let _e340 = center;
        local_6 = ((_e334 + (_e335 * max(_e336, 0f))) - _e340);
    } else {
        let _e342 = (*r);
        local_6 = _e342;
    }
    let _e343 = local_6;
    return _e343;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e279 = (*i_2);
    let _e284 = unnamed_1.reflectionData[(4i + (2i * _e279))];
    shape = _e284;
    let _e285 = (*i_2);
    let _e290 = unnamed_1.reflectionData[(5i + (2i * _e285))];
    size_1 = _e290;
    let _e291 = size_1;
    let _e293 = (*p_2);
    let _e294 = shape;
    inside_1 = (_e291.xyz - abs((_e293 - _e294.xyz)));
    let _e300 = inside_1[0u];
    let _e302 = inside_1[1u];
    let _e304 = inside_1[2u];
    margin = min(_e300, min(_e302, _e304));
    let _e307 = margin;
    if (_e307 <= 0f) {
        return 0f;
    }
    let _e310 = shape[3u];
    if (_e310 > 0f) {
        let _e312 = margin;
        let _e314 = shape[3u];
        local_7 = min((_e312 / _e314), 1f);
    } else {
        local_7 = 1f;
    }
    let _e317 = local_7;
    return _e317;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e276 = unnamed_1.bakedLight[0i];
    let _e279 = (*x);
    let _e280 = (*y);
    let _e283 = textureLoad(environmentMapTexture, (vec2<i32>(_e276.xy) + vec2<i32>(_e279, _e280)), 0i);
    return _e283;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_3: vec2<f32>;

    let _e275 = (*d_2);
    a_1 = abs(_e275);
    let _e277 = (*d_2);
    let _e280 = a_1[0u];
    let _e282 = a_1[1u];
    let _e285 = a_1[2u];
    p_3 = (_e277.xy / vec2(((_e280 + _e282) + _e285)));
    let _e290 = (*d_2)[2u];
    if (_e290 < 0f) {
        let _e292 = p_3;
        let _e298 = p_3[0u];
        let _e302 = p_3[1u];
        p_3 = ((vec2(1f) - abs(_e292.yx)) * vec2<f32>(select(-1f, 1f, (_e298 >= 0f)), select(-1f, 1f, (_e302 >= 0f))));
    }
    let _e307 = p_3;
    return ((_e307 * 0.5f) + vec2(0.5f));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e276 = (*v_1);
    let _e277 = (*v_1);
    length2_ = dot(_e276, _e277);
    let _e279 = length2_;
    if (_e279 > 0.00000000000000000001f) {
        let _e281 = (*v_1);
        let _e282 = length2_;
        local_8 = (_e281 * inverseSqrt(_e282));
    } else {
        let _e285 = (*fallback);
        local_8 = _e285;
    }
    let _e286 = local_8;
    return _e286;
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
    var light_2: vec3<f32>;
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
    var param_13: vec3<f32>;
    var param_14: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_15: vec3<f32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_18: i32;
    var param_19: i32;
    var param_20: i32;
    var param_21: i32;
    var param_22: i32;
    var param_23: i32;
    var param_24: i32;
    var param_25: i32;

    let _e320 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e320.xyz);
    let _e324 = count_1[0u];
    if (_e324 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e328 = unnamed_1.bakedLight[2i];
    spacing = _e328.xyz;
    let _e330 = count_1;
    last = vec3<f32>((_e330 - vec3(1i)));
    let _e334 = world_1;
    let _e337 = unnamed_1.bakedLight[1i];
    let _e340 = spacing;
    cell = ((_e334 - _e337.xyz) / _e340);
    let _e342 = cell;
    let _e344 = cell;
    let _e345 = last;
    beyond = max(max(-(_e342), (_e344 - _e345)), vec3<f32>(0f, 0f, 0f));
    let _e350 = beyond[0u];
    let _e352 = beyond[1u];
    let _e354 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e350, max(_e352, _e354)))), 1f);
    let _e360 = inside_2;
    if (_e360 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e363 = spacing[0u];
    let _e365 = spacing[1u];
    let _e367 = spacing[2u];
    nearest = min(_e363, min(_e365, _e367));
    let _e370 = world_1;
    let _e371 = (*n_3);
    let _e373 = (*v_2);
    let _e377 = nearest;
    from_ = (_e370 + ((((_e371 * 0.6f) + (_e373 * 0.4f)) * 0.25f) * _e377));
    let _e380 = cell;
    let _e382 = last;
    low_1 = vec3<i32>(clamp(floor(_e380), vec3<f32>(0f, 0f, 0f), _e382));
    let _e385 = cell;
    let _e386 = low_1;
    part = clamp((_e385 - vec3<f32>(_e386)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e393 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e393) / 8i);
    let _e396 = (*n_3);
    across = vec4<f32>(1f, _e396.x, _e396.y, _e396.z);
    light_2 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e401 = i_3;
        if (_e401 < 8i) {
            let _e403 = i_3;
            let _e405 = i_3;
            let _e409 = i_3;
            corner = vec3<i32>((_e403 & 1i), ((_e405 >> u32(1i)) & 1i), (_e409 >> u32(2i)));
            let _e413 = part;
            let _e416 = part;
            let _e417 = corner;
            share = mix((vec3(1f) - _e413), _e416, vec3<f32>(_e417));
            let _e421 = share[0u];
            let _e423 = share[1u];
            let _e426 = share[2u];
            weight = ((_e421 * _e423) * _e426);
            let _e428 = weight;
            if (_e428 < 0.0001f) {
                continue;
            }
            let _e430 = low_1;
            let _e431 = corner;
            let _e433 = count_1;
            at = min((_e430 + _e431), (_e433 - vec3(1i)));
            let _e438 = at[2u];
            let _e440 = count_1[1u];
            let _e443 = at[1u];
            let _e446 = count_1[0u];
            let _e449 = at[0u];
            index = ((((_e438 * _e440) + _e443) * _e446) + _e449);
            let _e451 = index;
            let _e452 = columns;
            x_1 = ((_e451 - (i32(floor((f32(_e451) / f32(_e452)))) * _e452)) * 8i);
            let _e464 = unnamed_1.bakedLight[1i][3u];
            let _e466 = index;
            let _e467 = columns;
            y_1 = (i32(_e464) + ((_e466 / _e467) * 9i));
            let _e473 = unnamed_1.bakedLight[1i];
            let _e475 = at;
            let _e477 = spacing;
            probe = (_e473.xyz + (vec3<f32>(_e475) * _e477));
            let _e480 = probe;
            let _e481 = world_1;
            param_13 = (_e480 - _e481);
            let _e483 = (*n_3);
            param_14 = _e483;
            let _e484 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_13), (&param_14));
            let _e485 = (*n_3);
            facing = ((0.5f * dot(_e484, _e485)) + 0.5f);
            let _e489 = facing;
            let _e490 = facing;
            let _e493 = weight;
            weight = (_e493 * ((_e489 * _e490) + 0.05f));
            let _e495 = from_;
            let _e496 = probe;
            away_1 = (_e495 - _e496);
            let _e498 = away_1;
            range = length(_e498);
            let _e500 = x_1;
            let _e502 = y_1;
            let _e508 = away_1;
            param_15 = _e508;
            let _e509 = (*n_3);
            param_16 = _e509;
            let _e510 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_15), (&param_16));
            param_17 = _e510;
            let _e511 = octahedral_u0028_vf3_u003b((&param_17));
            tile = ((vec2<f32>(f32(_e500), f32((_e502 + 1i))) + vec2(1f)) + (_e511 * 6f));
            let _e516 = unnamed_1.bakedLight[0i];
            let _e518 = tile;
            let _e520 = textureDimensions(environmentMapTexture, 0i);
            let _e524 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e516.xy + _e518) / vec2<f32>(vec2<i32>(_e520))), 0f);
            moments = _e524.xy;
            let _e526 = range;
            let _e528 = moments[0u];
            if (_e526 > _e528) {
                let _e531 = moments[1u];
                let _e533 = moments[0u];
                let _e535 = moments[0u];
                variance = abs((_e531 - (_e533 * _e535)));
                let _e539 = range;
                let _e541 = moments[0u];
                past = (_e539 - _e541);
                let _e543 = variance;
                let _e544 = variance;
                let _e545 = past;
                let _e546 = past;
                seen = (_e543 / max((_e544 + (_e545 * _e546)), 0.00000001f));
                let _e551 = seen;
                let _e552 = seen;
                let _e554 = seen;
                let _e557 = weight;
                weight = (_e557 * max(((_e551 * _e552) * _e554), 0.0001f));
            }
            let _e559 = x_1;
            param_18 = (_e559 + 3i);
            let _e561 = y_1;
            param_19 = _e561;
            let _e562 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_18), (&param_19));
            if (_e562.x < 0.5f) {
                let _e565 = weight;
                weight = (_e565 * 0.001f);
            }
            let _e567 = weight;
            let _e568 = x_1;
            param_20 = _e568;
            let _e569 = y_1;
            param_21 = _e569;
            let _e570 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_20), (&param_21));
            let _e571 = across;
            let _e573 = x_1;
            param_22 = (_e573 + 1i);
            let _e575 = y_1;
            param_23 = _e575;
            let _e576 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_22), (&param_23));
            let _e577 = across;
            let _e579 = x_1;
            param_24 = (_e579 + 2i);
            let _e581 = y_1;
            param_25 = _e581;
            let _e582 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_24), (&param_25));
            let _e583 = across;
            let _e588 = light_2;
            light_2 = (_e588 + (max(vec3<f32>(dot(_e570, _e571), dot(_e576, _e577), dot(_e582, _e583)), vec3<f32>(0f, 0f, 0f)) * _e567));
            let _e590 = weight;
            let _e591 = total;
            total = (_e591 + _e590);
            continue;
        } else {
            break;
        }
        continuing {
            let _e593 = i_3;
            i_3 = (_e593 + 1i);
        }
    }
    let _e595 = light_2;
    let _e596 = total;
    let _e599 = (_e595 / vec3(max(_e596, 0.000000000001f)));
    let _e600 = inside_2;
    return vec4<f32>(_e599.x, _e599.y, _e599.z, _e600);
}

fn lightmapLight_u0028_vf3_u003b(n_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_26: i32;
    var param_27: i32;
    var at_1: vec2<f32>;
    var size_2: vec2<f32>;
    var light_3: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;

    let _e286 = lightmapCoord_1[2u];
    chart = i32((_e286 + 0.5f));
    let _e292 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e292);
    let _e294 = chart;
    let _e295 = width;
    let _e306 = unnamed_1.bakedLight[2i][3u];
    let _e308 = chart;
    let _e309 = width;
    param_26 = (_e294 - (i32(floor((f32(_e294) / f32(_e295)))) * _e295));
    param_27 = (i32(_e306) + (_e308 / _e309));
    let _e312 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_26), (&param_27));
    place = _e312;
    let _e315 = unnamed_1.bakedLight[0i];
    let _e317 = place;
    let _e322 = lightmapCoord_1;
    let _e325 = place;
    at_1 = (((_e315.xy + _e317.xy) + vec2(0.5f)) + (clamp(_e322.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e325.zw - vec2(1f))));
    let _e331 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e331));
    let _e334 = at_1;
    let _e335 = size_2;
    let _e337 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e334 / _e335), 0f);
    light_3 = _e337.xyz;
    let _e339 = at_1;
    let _e343 = unnamed_1.bakedLight[0i][3u];
    let _e346 = size_2;
    let _e348 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e339 + vec2<f32>(0f, _e343)) / _e346), 0f);
    from_1 = _e348.xyz;
    let _e350 = from_1;
    let _e351 = surfaceNormal_1;
    param_28 = _e351;
    let _e352 = (*n_4);
    param_29 = _e352;
    let _e353 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_28), (&param_29));
    flatLight = (1f + max(dot(_e350, _e353), 0f));
    let _e357 = light_3;
    let _e358 = from_1;
    let _e359 = (*n_4);
    let _e362 = flatLight;
    return (_e357 * clamp(((1f + dot(_e358, _e359)) / _e362), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var phi_4779_: bool;

    phi_4779_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e282 = unnamed_1.bakedLight[0i][2u];
        phi_4779_ = (_e282 < 0.5f);
    }
    let _e285 = phi_4779_;
    if _e285 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e288 = unnamed_1.skyLight[1i];
    let _e289 = _e288.xyz;
    let _e295 = lightmapCoord_1[2u];
    if (_e295 > -0.5f) {
        let _e297 = (*n_5);
        param_30 = _e297;
        let _e298 = lightmapLight_u0028_vf3_u003b((&param_30));
        local_9 = vec4<f32>(_e298.x, _e298.y, _e298.z, 1f);
    } else {
        let _e303 = (*n_5);
        param_31 = _e303;
        let _e304 = (*v_3);
        param_32 = _e304;
        let _e305 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_31), (&param_32));
        local_9 = _e305;
    }
    let _e306 = local_9;
    return (vec4<f32>(_e289.x, _e289.y, _e289.z, 1f) * _e306);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4261_: bool;

    phi_4261_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e276 = unnamed_1.reflectionData[3i][0u];
        phi_4261_ = (_e276 < 0.5f);
    }
    let _e279 = phi_4261_;
    if _e279 {
        return 1f;
    }
    let _e280 = gl_FragCoord_1;
    let _e283 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e280.xy), 0i);
    return _e283.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e274 = (*ndc_1);
    uv_3 = ((_e274.xy * 0.5f) + vec2(0.5f));
    let _e280 = uv_3[1u];
    uv_3[1u] = (1f - _e280);
    let _e283 = uv_3;
    return _e283;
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
    var param_33: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_34: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_35: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_36: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_3: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_37: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3664_: bool;
    var phi_3671_: bool;
    var phi_3679_: bool;
    var phi_3686_: bool;
    var phi_3791_: bool;
    var phi_3812_: bool;

    let _e327 = unnamed_1.reflectionData[0i];
    settings = _e327;
    let _e330 = unnamed_1.reflectionData[1i];
    history = _e330;
    phi_3664_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e335 = unnamed_1.reflectionData[3i][1u];
        phi_3664_ = (_e335 < 0.5f);
    }
    let _e338 = phi_3664_;
    phi_3671_ = _e338;
    if !(_e338) {
        let _e341 = history[2u];
        phi_3671_ = (_e341 < 0.5f);
    }
    let _e344 = phi_3671_;
    phi_3679_ = _e344;
    if !(_e344) {
        let _e346 = (*roughness_3);
        let _e348 = history[0u];
        phi_3679_ = (_e346 >= _e348);
    }
    let _e351 = phi_3679_;
    phi_3686_ = _e351;
    if !(_e351) {
        let _e354 = settings[0u];
        phi_3686_ = (_e354 <= 0f);
    }
    let _e357 = phi_3686_;
    if _e357 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e358 = (*v_4);
    let _e360 = (*n_6);
    r_1 = reflect(-(_e358), _e360);
    let _e363 = settings[1u];
    reach_1 = _e363;
    let _e365 = settings[3u];
    thickness = _e365;
    let _e367 = settings[2u];
    steps = i32(_e367);
    let _e370 = unnamed.camera;
    let _e372 = world_1;
    eyeDistance = distance(_e370.xyz, _e372);
    let _e374 = world_1;
    let _e375 = (*n_6);
    let _e376 = eyeDistance;
    start = (_e374 + (_e375 * max(0.01f, (0.002f * _e376))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e381 = k;
        if (_e381 <= 64i) {
            let _e383 = k;
            let _e384 = steps;
            if (_e383 > _e384) {
                break;
            }
            let _e386 = k;
            let _e388 = steps;
            f = (f32(_e386) / f32(_e388));
            let _e391 = reach_1;
            let _e392 = f;
            let _e394 = f;
            t_1 = ((_e391 * _e392) * _e394);
            let _e396 = start;
            let _e397 = r_1;
            let _e398 = t_1;
            q_1 = (_e396 + (_e397 * _e398));
            let _e403 = unnamed_1.reflectionMatrices[0i];
            let _e404 = q_1;
            clip = (_e403 * vec4<f32>(_e404.x, _e404.y, _e404.z, 1f));
            let _e411 = clip[3u];
            if (_e411 <= 0f) {
                break;
            }
            let _e413 = clip;
            let _e416 = clip[3u];
            ndc_2 = (_e413.xyz / vec3(_e416));
            let _e419 = ndc_2;
            let _e423 = any((abs(_e419.xy) > vec2<f32>(1f, 1f)));
            phi_3791_ = _e423;
            if !(_e423) {
                let _e426 = ndc_2[2u];
                phi_3791_ = (_e426 > 1f);
            }
            let _e429 = phi_3791_;
            if _e429 {
                break;
            }
            let _e430 = ndc_2;
            param_33 = _e430;
            let _e431 = historyUV_u0028_vf3_u003b((&param_33));
            let _e432 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e431, 0f);
            d_3 = _e432.x;
            let _e434 = d_3;
            let _e435 = (_e434 < 0.9999998f);
            phi_3812_ = _e435;
            if _e435 {
                let _e436 = d_3;
                let _e438 = ndc_2[2u];
                phi_3812_ = (_e436 < _e438);
            }
            let _e441 = phi_3812_;
            if _e441 {
                let _e444 = unnamed_1.reflectionMatrices[1i];
                let _e445 = ndc_2;
                let _e446 = _e445.xy;
                let _e447 = d_3;
                h_1 = (_e444 * vec4<f32>(_e446.x, _e446.y, _e447, 1f));
                let _e453 = unnamed.camera;
                let _e455 = q_1;
                let _e458 = unnamed.camera;
                let _e460 = h_1;
                let _e463 = h_1[3u];
                gap_1 = (distance(_e453.xyz, _e455) - distance(_e458.xyz, (_e460.xyz / vec3(_e463))));
                let _e468 = gap_1;
                let _e469 = thickness;
                let _e470 = t_1;
                let _e471 = last_1;
                if (_e468 < (_e469 + (_e470 - _e471))) {
                    let _e475 = t_1;
                    found = _e475;
                    break;
                }
            }
            let _e476 = t_1;
            last_1 = _e476;
            continue;
        } else {
            break;
        }
        continuing {
            let _e477 = k;
            k = (_e477 + 1i);
        }
    }
    let _e479 = found;
    if (_e479 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e481 = last_1;
    lo_2 = _e481;
    let _e482 = found;
    hi_2 = _e482;
    k_1 = 0i;
    loop {
        let _e483 = k_1;
        if (_e483 < 6i) {
            let _e485 = lo_2;
            let _e486 = hi_2;
            mid = (0.5f * (_e485 + _e486));
            let _e491 = unnamed_1.reflectionMatrices[0i];
            let _e492 = start;
            let _e493 = r_1;
            let _e494 = mid;
            let _e496 = (_e492 + (_e493 * _e494));
            clip_1 = (_e491 * vec4<f32>(_e496.x, _e496.y, _e496.z, 1f));
            let _e502 = clip_1;
            let _e505 = clip_1[3u];
            ndc_3 = (_e502.xyz / vec3(_e505));
            let _e508 = ndc_3;
            param_34 = _e508;
            let _e509 = historyUV_u0028_vf3_u003b((&param_34));
            let _e510 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e509, 0f);
            d_4 = _e510.x;
            let _e512 = d_4;
            let _e514 = ndc_3[2u];
            if (_e512 < _e514) {
                let _e516 = mid;
                hi_2 = _e516;
            } else {
                let _e517 = mid;
                lo_2 = _e517;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e518 = k_1;
            k_1 = (_e518 + 1i);
        }
    }
    let _e522 = unnamed_1.reflectionMatrices[0i];
    let _e523 = start;
    let _e524 = r_1;
    let _e525 = hi_2;
    let _e527 = (_e523 + (_e524 * _e525));
    clip_2 = (_e522 * vec4<f32>(_e527.x, _e527.y, _e527.z, 1f));
    let _e533 = clip_2;
    let _e536 = clip_2[3u];
    ndc_4 = (_e533.xyz / vec3(_e536));
    let _e539 = ndc_4;
    param_35 = _e539;
    let _e540 = historyUV_u0028_vf3_u003b((&param_35));
    uv_4 = _e540;
    let _e541 = uv_4;
    let _e542 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e541, 0f);
    d_5 = _e542.x;
    let _e544 = d_5;
    if (_e544 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e548 = unnamed_1.reflectionMatrices[1i];
    let _e549 = ndc_4;
    let _e550 = _e549.xy;
    let _e551 = d_5;
    h_2 = (_e548 * vec4<f32>(_e550.x, _e550.y, _e551, 1f));
    let _e556 = h_2;
    let _e559 = h_2[3u];
    hit_1 = (_e556.xyz / vec3(_e559));
    let _e564 = unnamed_1.reflectionMatrices[2i];
    let _e565 = hit_1;
    before = (_e564 * vec4<f32>(_e565.x, _e565.y, _e565.z, 1f));
    let _e572 = before[3u];
    if (_e572 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e574 = before;
    let _e577 = before[3u];
    previous = (_e574.xyz / vec3(_e577));
    let _e580 = previous;
    if any((abs(_e580.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e585 = previous;
    param_36 = _e585;
    let _e586 = historyUV_u0028_vf3_u003b((&param_36));
    back = _e586;
    let _e587 = back;
    let _e588 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e587, 0f);
    pd = _e588.x;
    let _e590 = pd;
    if (_e590 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e594 = unnamed_1.reflectionMatrices[3i];
    let _e595 = previous;
    let _e596 = _e595.xy;
    let _e597 = pd;
    ph = (_e594 * vec4<f32>(_e596.x, _e596.y, _e597, 1f));
    let _e602 = thickness;
    let _e605 = unnamed.camera;
    let _e607 = hit_1;
    tolerance = max((0.5f * _e602), (0.02f * distance(_e605.xyz, _e607)));
    let _e611 = ph;
    let _e614 = ph[3u];
    let _e617 = hit_1;
    let _e619 = tolerance;
    if (distance((_e611.xyz / vec3(_e614)), _e617) > _e619) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e621 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e621));
    let _e624 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e624));
    let _e629 = back;
    let _e630 = size_3;
    let _e633 = limit_1;
    let _e635 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e629, (vec2(0.5f) / _e630), _e633), 0f);
    c_6 = _e635.xyz;
    let _e637 = (*roughness_3);
    let _e638 = (*roughness_3);
    let _e640 = hi_2;
    let _e643 = unnamed.camera;
    let _e645 = hit_1;
    spread = min((((_e637 * _e638) * _e640) / max(distance(_e643.xyz, _e645), 0.1f)), 0.05f);
    let _e650 = spread;
    let _e652 = size_3[1u];
    if ((_e650 * _e652) >= 1f) {
        let _e655 = spread;
        let _e657 = size_3[1u];
        let _e660 = size_3[0u];
        let _e662 = spread;
        o = vec2<f32>(((_e655 * _e657) / _e660), _e662);
        let _e664 = back;
        let _e665 = o;
        let _e667 = size_3;
        let _e670 = limit_1;
        let _e672 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e664 + _e665), (vec2(0.5f) / _e667), _e670), 0f);
        let _e674 = c_6;
        c_6 = (_e674 + _e672.xyz);
        let _e676 = back;
        let _e677 = o;
        let _e679 = size_3;
        let _e682 = limit_1;
        let _e684 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e676 - _e677), (vec2(0.5f) / _e679), _e682), 0f);
        let _e686 = c_6;
        c_6 = (_e686 + _e684.xyz);
        let _e688 = back;
        let _e690 = o[0u];
        let _e692 = o[1u];
        let _e696 = size_3;
        let _e699 = limit_1;
        let _e701 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e688 + vec2<f32>(_e690, -(_e692))), (vec2(0.5f) / _e696), _e699), 0f);
        let _e703 = c_6;
        c_6 = (_e703 + _e701.xyz);
        let _e705 = back;
        let _e707 = o[0u];
        let _e710 = o[1u];
        let _e713 = size_3;
        let _e716 = limit_1;
        let _e718 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e705 + vec2<f32>(-(_e707), _e710)), (vec2(0.5f) / _e713), _e716), 0f);
        let _e720 = c_6;
        c_6 = (_e720 + _e718.xyz);
        let _e722 = c_6;
        c_6 = (_e722 * 0.2f);
    }
    let _e725 = surfaceMode[1u];
    if (_e725 < 0.5f) {
        let _e727 = c_6;
        param_37 = _e727;
        let _e728 = srgbToLinear_u0028_vf3_u003b((&param_37));
        c_6 = _e728;
    }
    let _e731 = unnamed.sun[3u];
    let _e733 = c_6;
    c_6 = (_e733 / vec3(max(_e731, 0.000001f)));
    let _e736 = uv_4;
    let _e737 = uv_4;
    let _e741 = back;
    let _e742 = back;
    edge_1 = min(min(_e736, (vec2(1f) - _e737)), min(_e741, (vec2(1f) - _e742)));
    let _e748 = edge_1[0u];
    let _e750 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e748, _e750));
    let _e753 = hi_2;
    let _e754 = reach_1;
    let _e758 = confidence;
    confidence = (_e758 * (1f - smoothstep(0.75f, 1f, (_e753 / _e754))));
    let _e761 = history[0u];
    let _e764 = history[0u];
    let _e765 = (*roughness_3);
    let _e768 = confidence;
    confidence = (_e768 * (1f - smoothstep((0.7f * _e761), _e764, _e765)));
    let _e770 = r_1;
    let _e771 = (*v_4);
    let _e775 = confidence;
    confidence = (_e775 * (1f - smoothstep(0.55f, 0.9f, dot(_e770, _e771))));
    let _e777 = c_6;
    let _e778 = max(_e777, vec3<f32>(0f, 0f, 0f));
    let _e779 = confidence;
    let _e781 = settings[0u];
    return vec4<f32>(_e778.x, _e778.y, _e778.z, (_e779 * _e781));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_7: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: f32;
    var baked: vec4<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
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
    var param_43: i32;
    var param_44: vec3<f32>;
    var scale: f32;
    var param_45: i32;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var param_49: f32;
    var param_50: vec2<f32>;
    var param_51: f32;
    var param_52: f32;
    var param_53: vec2<f32>;
    var param_54: vec3<f32>;
    var param_55: f32;
    var param_56: vec2<f32>;
    var param_57: f32;
    var param_58: vec2<f32>;
    var param_59: vec3<f32>;
    var param_60: f32;
    var param_61: vec2<f32>;
    var param_62: f32;
    var param_63: f32;
    var param_64: vec2<f32>;
    var param_65: vec3<f32>;
    var param_66: f32;
    var param_67: vec2<f32>;
    var param_68: f32;
    var param_69: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_70: vec2<f32>;
    var param_71: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_1: vec3<f32>;

    let _e342 = unnamed_1.localLights[0i][1u];
    intensity = _e342;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e343 = (*n_7);
    param_38 = _e343;
    let _e344 = (*v_5);
    param_39 = _e344;
    let _e345 = (*roughness_4);
    param_40 = _e345;
    let _e346 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_38), (&param_39), (&param_40));
    traced = _e346;
    let _e347 = screenOcclusion_u0028_();
    let _e348 = (*ao_1);
    (*ao_1) = (_e348 * _e347);
    let _e350 = (*n_7);
    param_41 = _e350;
    let _e351 = (*v_5);
    param_42 = _e351;
    let _e352 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_41), (&param_42));
    baked = _e352;
    let _e353 = intensity;
    if (_e353 < 0f) {
        let _e355 = baked;
        let _e358 = baked[3u];
        let _e361 = (*base_2);
        let _e363 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e355.xyz, vec3(_e358)) * _e361) * (1f - _e363));
        let _e367 = traced[3u];
        if (_e367 > 0f) {
            let _e369 = (*n_7);
            let _e370 = (*v_5);
            nv = clamp(dot(_e369, _e370), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e373 = (*roughness_4);
            let _e374 = c0_;
            let _e376 = c1_;
            q_2 = ((_e374 * _e373) + _e376);
            let _e379 = q_2[0u];
            let _e381 = q_2[0u];
            let _e383 = nv;
            let _e388 = q_2[0u];
            let _e391 = q_2[1u];
            a004_ = ((min((_e379 * _e381), exp2((-9.28f * _e383))) * _e388) + _e391);
            let _e393 = a004_;
            let _e395 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e393) + _e395.zw);
            let _e398 = traced;
            let _e401 = traced[3u];
            let _e403 = (*base_2);
            let _e404 = (*metallic_1);
            let _e408 = ab[0u];
            let _e411 = ab[1u];
            let _e415 = (*ao_1);
            (*reflection_1) = (((_e398.xyz * _e401) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e403, vec3(_e404)) * _e408) + vec3(_e411))) * _e415);
        }
        let _e417 = ambient;
        let _e418 = (*ao_1);
        let _e420 = (*reflection_1);
        return ((_e417 * _e418) + _e420);
    }
    let _e425 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e425, 1f);
    let _e427 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e427));
    let _e430 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e430).x) / 6f);
    let _e438 = unnamed_1.bakedLight[3i][3u];
    if (_e438 > 0f) {
        let _e443 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e443;
        let _e444 = textureDimensions(environmentMapTexture, 0i);
        let _e447 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e444)) / vec2(_e447));
    }
    let _e450 = (*v_5);
    let _e452 = (*n_7);
    r_2 = reflect(-(_e450), _e452);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e457 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e457);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e459 = i_4;
        if (_e459 < 4i) {
            let _e461 = i_4;
            let _e462 = probes;
            let _e464 = rest;
            if ((_e461 >= _e462) || (_e464 <= 0f)) {
                break;
            }
            let _e467 = i_4;
            param_43 = _e467;
            let _e468 = world_1;
            param_44 = _e468;
            let _e469 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_43), (&param_44));
            let _e470 = rest;
            w = min(_e469, _e470);
            let _e472 = w;
            if (_e472 <= 0f) {
                continue;
            }
            let _e474 = w;
            let _e475 = i_4;
            let _e481 = unnamed_1.reflectionData[(5i + (2i * _e475))][3u];
            scale = (_e474 * _e481);
            let _e483 = scale;
            let _e484 = i_4;
            param_45 = _e484;
            let _e485 = world_1;
            param_46 = _e485;
            let _e486 = r_2;
            param_47 = _e486;
            let _e487 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_45), (&param_46), (&param_47));
            param_48 = _e487;
            let _e488 = pitch_3;
            param_49 = _e488;
            let _e489 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_48), (&param_49));
            let _e490 = i_4;
            param_50 = _e489;
            param_51 = f32((_e490 + 1i));
            let _e493 = (*roughness_4);
            param_52 = _e493;
            let _e494 = grid_2;
            param_53 = _e494;
            let _e495 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_50), (&param_51), (&param_52), (&param_53));
            let _e497 = prefiltered;
            prefiltered = (_e497 + (_e495 * _e483));
            let _e499 = scale;
            let _e500 = (*n_7);
            param_54 = _e500;
            let _e501 = pitch_3;
            param_55 = _e501;
            let _e502 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_54), (&param_55));
            let _e503 = i_4;
            param_56 = _e502;
            param_57 = f32((_e503 + 1i));
            let _e506 = grid_2;
            param_58 = _e506;
            let _e507 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_56), (&param_57), (&param_58));
            let _e509 = irradianceOverPi;
            irradianceOverPi = (_e509 + (_e507 * _e499));
            let _e511 = w;
            let _e512 = rest;
            rest = (_e512 - _e511);
            continue;
        } else {
            break;
        }
        continuing {
            let _e514 = i_4;
            i_4 = (_e514 + 1i);
        }
    }
    let _e516 = rest;
    if (_e516 > 0f) {
        let _e518 = rest;
        let _e519 = intensity;
        let _e521 = r_2;
        param_59 = _e521;
        let _e522 = pitch_3;
        param_60 = _e522;
        let _e523 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_59), (&param_60));
        param_61 = _e523;
        param_62 = 0f;
        let _e524 = (*roughness_4);
        param_63 = _e524;
        let _e525 = grid_2;
        param_64 = _e525;
        let _e526 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_61), (&param_62), (&param_63), (&param_64));
        let _e528 = prefiltered;
        prefiltered = (_e528 + (_e526 * (_e518 * _e519)));
        let _e530 = rest;
        let _e531 = intensity;
        let _e533 = (*n_7);
        param_65 = _e533;
        let _e534 = pitch_3;
        param_66 = _e534;
        let _e535 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_65), (&param_66));
        param_67 = _e535;
        param_68 = 0f;
        let _e536 = grid_2;
        param_69 = _e536;
        let _e537 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_67), (&param_68), (&param_69));
        let _e539 = irradianceOverPi;
        irradianceOverPi = (_e539 + (_e537 * (_e530 * _e531)));
    }
    let _e542 = baked[3u];
    if (_e542 > 0f) {
        let _e544 = baked;
        let _e547 = irradianceOverPi;
        dark = min(1f, (dot(_e544.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e547, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e552 = dark;
        let _e554 = baked[3u];
        let _e556 = prefiltered;
        prefiltered = (_e556 * mix(1f, _e552, _e554));
        let _e558 = irradianceOverPi;
        let _e559 = baked;
        let _e562 = baked[3u];
        irradianceOverPi = mix(_e558, _e559.xyz, vec3(_e562));
    }
    let _e565 = prefiltered;
    let _e566 = traced;
    let _e569 = traced[3u];
    prefiltered = mix(_e565, _e566.xyz, vec3(_e569));
    let _e572 = (*n_7);
    let _e573 = (*v_5);
    let _e576 = (*roughness_4);
    param_70 = vec2<f32>(clamp(dot(_e572, _e573), 0f, 1f), _e576);
    let _e578 = pitch_3;
    param_71 = _e578;
    let _e579 = innerTile_u0028_vf2_u003b_f1_u003b((&param_70), (&param_71));
    lut = _e579;
    let _e580 = lut;
    let _e582 = grid_2;
    let _e584 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e580 + vec2<f32>(0f, 7f)) / _e582), 0f);
    ab_1 = _e584.xy;
    let _e586 = (*base_2);
    let _e587 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e586, vec3(_e587));
    let _e590 = f0_;
    let _e592 = ab_1[0u];
    let _e595 = ab_1[1u];
    f_1 = ((_e590 * _e592) + vec3(_e595));
    let _e598 = (*ao_1);
    let _e599 = prefiltered;
    let _e601 = f_1;
    (*reflection_1) = ((_e599 * _e598) * _e601);
    let _e603 = (*reflection_1);
    let _e604 = (*ao_1);
    let _e605 = irradianceOverPi;
    let _e607 = (*base_2);
    let _e609 = (*metallic_1);
    let _e612 = f_1;
    return (_e603 + ((((_e605 * _e604) * _e607) * (1f - _e609)) * (vec3(1f) - _e612)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_10: i32;
    var param_74: vec3<f32>;
    var clip_3: vec4<f32>;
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
    var phi_2767_: bool;
    var phi_2778_: bool;

    let _e303 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e303));
    let _e306 = size_4;
    tile_1 = (_e306 / vec2<f32>(6f, 4f));
    let _e308 = (*distanceToLight);
    let _e311 = tile_1[0u];
    footprint = ((2f * _e308) / _e311);
    let _e313 = (*spot);
    if _e313 {
        let _e314 = (*outerCos);
        let _e315 = (*outerCos);
        let _e320 = (*outerCos);
        let _e324 = footprint;
        footprint = (_e324 * min(1f, (sqrt(max(0f, (1f - (_e314 * _e315)))) / max(0.001f, _e320))));
    }
    let _e326 = surfaceNormal_1;
    param_72 = _e326;
    param_73 = vec3<f32>(0f, 1f, 0f);
    let _e327 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_72), (&param_73));
    normal = _e327;
    let _e328 = normal;
    let _e329 = (*l);
    nl = dot(_e328, _e329);
    let _e331 = nl;
    if (_e331 < 0f) {
        let _e333 = normal;
        normal = -(_e333);
    }
    let _e335 = world_1;
    let _e336 = footprint;
    let _e337 = normal;
    let _e338 = nl;
    let _e339 = nl;
    let _e345 = (*l);
    receiver = (_e335 + (((_e337 * sqrt(max(0f, (1f - (_e338 * _e339))))) + (_e345 * 0.125f)) * _e336));
    let _e350 = (*spot);
    if _e350 {
        local_10 = 0i;
    } else {
        let _e351 = receiver;
        let _e352 = (*position);
        param_74 = (_e351 - _e352);
        let _e354 = pointFace_u0028_vf3_u003b((&param_74));
        local_10 = _e354;
    }
    let _e355 = local_10;
    face_3 = _e355;
    let _e356 = (*slot);
    let _e358 = face_3;
    let _e362 = unnamed_1.localMatrices[((6i * _e356) + _e358)];
    let _e363 = receiver;
    clip_3 = (_e362 * vec4<f32>(_e363.x, _e363.y, _e363.z, 1f));
    let _e370 = clip_3[3u];
    if (_e370 <= 0f) {
        return 1f;
    }
    let _e372 = clip_3;
    let _e375 = clip_3[3u];
    p_4 = (_e372.xyz / vec3(_e375));
    let _e379 = p_4[2u];
    let _e380 = (_e379 < 0f);
    phi_2767_ = _e380;
    if !(_e380) {
        let _e383 = p_4[2u];
        phi_2767_ = (_e383 > 1f);
    }
    let _e386 = phi_2767_;
    phi_2778_ = _e386;
    if !(_e386) {
        let _e388 = p_4;
        phi_2778_ = any((abs(_e388.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e394 = phi_2778_;
    if _e394 {
        return 1f;
    }
    let _e395 = p_4;
    uv_5 = ((_e395.xy * 0.5f) + vec2(0.5f));
    let _e401 = uv_5[1u];
    uv_5[1u] = (1f - _e401);
    let _e404 = uv_5;
    let _e405 = tile_1;
    texel = ((_e404 * _e405) - vec2(0.5f));
    let _e409 = texel;
    first = (floor(_e409) + vec2(0.5f));
    let _e413 = tile_1;
    let _e414 = face_3;
    let _e416 = (*slot);
    origin = (_e413 * vec2<f32>(f32(_e414), f32(_e416)));
    let _e420 = origin;
    let _e421 = first;
    let _e422 = tile_1;
    let _e427 = size_4;
    lo_3 = ((_e420 + clamp(_e421, vec2<f32>(0.5f, 0.5f), (_e422 - vec2(0.5f)))) / _e427);
    let _e429 = origin;
    let _e430 = first;
    let _e433 = tile_1;
    let _e438 = size_4;
    hi_3 = ((_e429 + clamp((_e430 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e433 - vec2(0.5f)))) / _e438);
    let _e440 = texel;
    f_2 = fract(_e440);
    let _e443 = p_4[2u];
    z = (_e443 - 0.0000005f);
    let _e445 = z;
    let _e446 = lo_3;
    let _e447 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e446, 0f);
    a_2 = step(_e445, _e447.x);
    let _e450 = z;
    let _e452 = hi_3[0u];
    let _e454 = lo_3[1u];
    let _e456 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e452, _e454), 0f);
    b = step(_e450, _e456.x);
    let _e459 = z;
    let _e461 = lo_3[0u];
    let _e463 = hi_3[1u];
    let _e465 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e461, _e463), 0f);
    c_7 = step(_e459, _e465.x);
    let _e468 = z;
    let _e469 = hi_3;
    let _e470 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e469, 0f);
    d_6 = step(_e468, _e470.x);
    let _e473 = a_2;
    let _e474 = b;
    let _e476 = f_2[0u];
    let _e478 = c_7;
    let _e479 = d_6;
    let _e481 = f_2[0u];
    let _e484 = f_2[1u];
    return mix(mix(_e473, _e474, _e476), mix(_e478, _e479, _e481), _e484);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e273 = (*index_1);
    let _e275 = (*index_1);
    let _e279 = textureLoad(localLightDataTexture, vec2<i32>((_e273 & 255i), (_e275 >> u32(8i))), 0i);
    return _e279;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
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

    let _e295 = (*v_6);
    let _e296 = (*l_1);
    param_75 = (_e295 + _e296);
    let _e298 = (*n_8);
    param_76 = _e298;
    let _e299 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_75), (&param_76));
    h_3 = _e299;
    let _e300 = (*n_8);
    let _e301 = (*l_1);
    nl_1 = clamp(dot(_e300, _e301), 0f, 1f);
    let _e304 = (*n_8);
    let _e305 = (*v_6);
    nv_1 = clamp(dot(_e304, _e305), 0f, 1f);
    let _e308 = (*n_8);
    let _e309 = h_3;
    nh = clamp(dot(_e308, _e309), 0f, 1f);
    let _e312 = (*v_6);
    let _e313 = h_3;
    vh = clamp(dot(_e312, _e313), 0f, 1f);
    let _e316 = (*roughness_5);
    let _e317 = (*roughness_5);
    alpha = (_e316 * _e317);
    let _e319 = alpha;
    let _e320 = alpha;
    a2_ = (_e319 * _e320);
    let _e322 = nh;
    let _e323 = nh;
    let _e326 = a2_;
    let _e327 = nh;
    let _e329 = nh;
    f_3 = ((1f - (_e322 * _e323)) + ((_e326 * _e327) * _e329));
    let _e332 = a2_;
    let _e333 = f_3;
    let _e335 = f_3;
    distribution = (_e332 / ((3.1415927f * _e333) * _e335));
    let _e338 = nl_1;
    let _e339 = nv_1;
    let _e340 = nv_1;
    let _e342 = a2_;
    let _e345 = a2_;
    let _e349 = nv_1;
    let _e350 = nl_1;
    let _e351 = nl_1;
    let _e353 = a2_;
    let _e356 = a2_;
    smith = ((_e338 * sqrt((((_e339 * _e340) * (1f - _e342)) + _e345))) + (_e349 * sqrt((((_e350 * _e351) * (1f - _e353)) + _e356))));
    let _e361 = smith;
    if (_e361 > 0f) {
        let _e363 = distribution;
        let _e364 = smith;
        local_11 = (_e363 * (0.5f / _e364));
    } else {
        local_11 = 0f;
    }
    let _e367 = local_11;
    specular = _e367;
    let _e368 = vh;
    schlick = pow((1f - _e368), 5f);
    let _e371 = (*base_3);
    let _e374 = specular;
    let _e376 = schlick;
    dielectric = mix((_e371 / vec3(3.1415927f)), vec3(_e374), vec3((0.04f + (0.96f * _e376))));
    let _e381 = (*base_3);
    let _e382 = schlick;
    let _e385 = specular;
    metal = (mix(_e381, vec3<f32>(1f, 1f, 1f), vec3(_e382)) * _e385);
    let _e387 = nl_1;
    let _e389 = dielectric;
    let _e390 = metal;
    let _e391 = (*metallic_2);
    return (mix(_e389, _e390, vec3(_e391)) * (3.1415927f * _e387));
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
    var phi_1424_: bool;
    var phi_1470_: bool;
    var phi_1602_: bool;
    var phi_1609_: bool;

    let _e305 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e305;
    let _e306 = reach_2;
    let _e308 = (NO_CONTACT_SHADOWS || (_e306 <= 0f));
    phi_1424_ = _e308;
    if !(_e308) {
        let _e310 = (*n_9);
        let _e311 = (*l_2);
        phi_1424_ = (dot(_e310, _e311) <= 0f);
    }
    let _e315 = phi_1424_;
    if _e315 {
        return 1f;
    }
    let _e316 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e316));
    let _e320 = unnamed_1.cameraViewProjection;
    let _e321 = (*p_5);
    origin_1 = (_e320 * vec4<f32>(_e321.x, _e321.y, _e321.z, 1f));
    let _e328 = unnamed_1.cameraViewProjection;
    let _e329 = (*l_2);
    let _e330 = reach_2;
    let _e331 = (_e329 * _e330);
    delta = (_e328 * vec4<f32>(_e331.x, _e331.y, _e331.z, 0f));
    let _e337 = origin_1;
    let _e338 = delta;
    end = (_e337 + _e338);
    let _e341 = origin_1[3u];
    let _e342 = (_e341 <= 0f);
    phi_1470_ = _e342;
    if !(_e342) {
        let _e345 = end[3u];
        phi_1470_ = (_e345 <= 0f);
    }
    let _e348 = phi_1470_;
    if _e348 {
        return 1f;
    }
    let _e349 = origin_1;
    let _e352 = origin_1[3u];
    screen = (_e349.xy / vec2(_e352));
    let _e355 = end;
    let _e358 = end[3u];
    let _e361 = screen;
    let _e363 = size_5;
    pixels = length((((_e355.xy / vec2(_e358)) - _e361) * (_e363 * 0.5f)));
    let _e367 = pixels;
    if (_e367 <= 1f) {
        return 1f;
    }
    let _e369 = pixels;
    weight_1 = smoothstep(1f, 4f, _e369);
    let _e371 = (*dpdx_);
    let _e372 = (*dpdy_);
    plane = cross(_e371, _e372);
    let _e374 = plane;
    let _e375 = plane;
    area = dot(_e374, _e375);
    let _e377 = area;
    if (_e377 > 0.00000000000000000001f) {
        let _e379 = plane;
        let _e380 = area;
        local_12 = (_e379 * inverseSqrt(_e380));
    } else {
        let _e383 = (*n_9);
        local_12 = _e383;
    }
    let _e384 = local_12;
    plane = _e384;
    let _e385 = plane;
    let _e386 = (*l_2);
    if (dot(_e385, _e386) < 0f) {
        let _e389 = plane;
        plane = -(_e389);
    }
    let _e391 = reach_2;
    let _e393 = (*dpdx_);
    let _e395 = (*dpdy_);
    clearance = max((0.01f * _e391), (0.1f * min(length(_e393), length(_e395))));
    let _e400 = origin_1;
    let _e402 = unnamed_1.cameraViewProjection;
    let _e403 = plane;
    let _e404 = reach_2;
    let _e406 = (_e403 * (0.02f * _e404));
    start_1 = (_e400 + (_e402 * vec4<f32>(_e406.x, _e406.y, _e406.z, 0f)));
    k_2 = 1i;
    loop {
        let _e413 = k_2;
        if (_e413 <= 8i) {
            let _e415 = k_2;
            t_2 = (f32(_e415) / 8f);
            let _e418 = start_1;
            let _e419 = delta;
            let _e420 = t_2;
            clip_4 = (_e418 + (_e419 * _e420));
            let _e424 = clip_4[3u];
            if (_e424 <= 0f) {
                break;
            }
            let _e426 = clip_4;
            let _e429 = clip_4[3u];
            ndc_5 = (_e426.xyz / vec3(_e429));
            let _e432 = ndc_5;
            let _e436 = any((abs(_e432.xy) > vec2<f32>(1f, 1f)));
            phi_1602_ = _e436;
            if !(_e436) {
                let _e439 = ndc_5[2u];
                phi_1602_ = (_e439 < 0f);
            }
            let _e442 = phi_1602_;
            phi_1609_ = _e442;
            if !(_e442) {
                let _e445 = ndc_5[2u];
                phi_1609_ = (_e445 > 1f);
            }
            let _e448 = phi_1609_;
            if _e448 {
                break;
            }
            let _e449 = ndc_5;
            let _e454 = size_5;
            let _e456 = size_5;
            let _e463 = size_5;
            uv_6 = ((floor(clamp((((_e449.xy * 0.5f) + vec2(0.5f)) * _e454), vec2<f32>(0f, 0f), (_e456 - vec2(1f)))) + vec2(0.5f)) / _e463);
            let _e465 = uv_6;
            center_1 = ((_e465 * 2f) - vec2(1f));
            let _e470 = uv_6[1u];
            uv_6[1u] = (1f - _e470);
            let _e473 = uv_6;
            let _e474 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e473, 0f);
            d_7 = _e474.x;
            let _e476 = d_7;
            let _e478 = ndc_5[2u];
            if (_e476 >= _e478) {
                continue;
            }
            let _e480 = uv_6;
            let _e481 = size_5;
            let _e483 = gl_FragCoord_1;
            offset = ((_e480 * _e481) - _e483.xy);
            let _e487 = gl_FragCoord_1[2u];
            let _e488 = (*depthSlope);
            let _e489 = offset;
            expected = (_e487 + dot(_e488, _e489));
            let _e492 = d_7;
            let _e493 = expected;
            let _e497 = offset[0u];
            let _e501 = offset[1u];
            if (abs((_e492 - _e493)) <= (0.0000004f * ((1f + abs(_e497)) + abs(_e501)))) {
                continue;
            }
            let _e507 = unnamed_1.cameraInverse;
            let _e508 = center_1;
            let _e509 = d_7;
            hit_2 = (_e507 * vec4<f32>(_e508.x, _e508.y, _e509, 1f));
            let _e515 = hit_2[3u];
            let _e516 = hit_2;
            let _e519 = (_e516.xyz / vec3(_e515));
            hit_2[0u] = _e519.x;
            hit_2[1u] = _e519.y;
            hit_2[2u] = _e519.z;
            let _e526 = hit_2;
            let _e528 = (*p_5);
            let _e530 = plane;
            let _e532 = clearance;
            if (dot((_e526.xyz - _e528), _e530) <= _e532) {
                continue;
            }
            let _e534 = (*p_5);
            let _e535 = plane;
            let _e537 = (*l_2);
            let _e538 = t_2;
            let _e541 = reach_2;
            q_3 = (_e534 + (((_e535 * 0.02f) + (_e537 * _e538)) * _e541));
            let _e545 = unnamed.camera;
            let _e547 = q_3;
            let _e550 = unnamed.camera;
            let _e552 = hit_2;
            gap_2 = (distance(_e545.xyz, _e547) - distance(_e550.xyz, _e552.xyz));
            let _e556 = gap_2;
            let _e557 = reach_2;
            let _e560 = gap_2;
            let _e561 = reach_2;
            if ((_e556 > (0.01f * _e557)) && (_e560 < _e561)) {
                let _e564 = k_2;
                let _e568 = weight_1;
                return mix(1f, (f32((_e564 - 1i)) / 8f), _e568);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e570 = k_2;
            k_2 = (_e570 + 1i);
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

    let _e332 = (*i_5);
    let _e335 = unnamed_1.cascadeTexels[_e332];
    texel_1 = _e335;
    let _e338 = unnamed_1.cascadeView[3u];
    count_2 = _e338;
    let _e339 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e339).y);
    let _e345 = unnamed_1.cascadeSettings[1u];
    let _e346 = texel_1;
    let _e347 = size_6;
    let _e350 = size_6;
    radius = max((_e345 / (_e346 * _e347)), (1.5f / _e350));
    let _e353 = (*i_5);
    let _e356 = unnamed_1.cascadeMatrices[_e353];
    m = _e356;
    let _e357 = m;
    let _e358 = (*p_6);
    let _e359 = (*n_10);
    let _e360 = texel_1;
    let _e363 = (_e358 + (_e359 * (1.4f * _e360)));
    c_8 = (_e357 * vec4<f32>(_e363.x, _e363.y, _e363.z, 1f));
    let _e369 = m;
    let _e370 = (*dpdx_1);
    ex = (_e369 * vec4<f32>(_e370.x, _e370.y, _e370.z, 0f)).xyz;
    let _e377 = m;
    let _e378 = (*dpdy_1);
    ey = (_e377 * vec4<f32>(_e378.x, _e378.y, _e378.z, 0f)).xyz;
    let _e385 = ex;
    ux = (_e385.xy * 0.5f);
    let _e388 = ey;
    uy = (_e388.xy * 0.5f);
    let _e391 = c_8;
    uv_7 = ((_e391.xy * 0.5f) + vec2(0.5f));
    let _e397 = uv_7[1u];
    uv_7[1u] = (1f - _e397);
    let _e401 = ux[1u];
    ux[1u] = -(_e401);
    let _e405 = uy[1u];
    uy[1u] = -(_e405);
    let _e409 = ux[0u];
    let _e411 = uy[1u];
    let _e414 = ux[1u];
    let _e416 = uy[0u];
    det = ((_e409 * _e411) - (_e414 * _e416));
    let _e419 = det;
    if (abs(_e419) > 0.00000000000001f) {
        let _e423 = ex[2u];
        let _e425 = uy[1u];
        let _e428 = ey[2u];
        let _e430 = ux[1u];
        let _e434 = ey[2u];
        let _e436 = ux[0u];
        let _e439 = ex[2u];
        let _e441 = uy[0u];
        let _e445 = det;
        local_13 = (vec2<f32>(((_e423 * _e425) - (_e428 * _e430)), ((_e434 * _e436) - (_e439 * _e441))) / vec2(_e445));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e448 = local_13;
    slope = _e448;
    let _e449 = radius;
    let _e451 = texel_1;
    let _e453 = size_6;
    let _e455 = (*i_5);
    let _e458 = unnamed_1.cascadeDepths[_e455];
    limit_2 = ((((4f * _e449) * _e451) * _e453) / _e458);
    let _e461 = c_8[2u];
    let _e462 = texel_1;
    let _e464 = (*i_5);
    let _e467 = unnamed_1.cascadeDepths[_e464];
    let _e470 = slope;
    let _e472 = size_6;
    let _e474 = limit_2;
    z_1 = ((_e461 - ((0.6f * _e462) / _e467)) - min((length(_e470) / _e472), _e474));
    let _e477 = size_6;
    lo_4 = vec2((0.5f / _e477));
    let _e480 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e480);
    v_7 = 0f;
    let _e482 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e482);
    let _e484 = uv_7;
    let _e485 = offset_1;
    let _e487 = lo_4;
    let _e488 = hi_4;
    q_4 = clamp((_e484 + _e485), _e487, _e488);
    let _e490 = z_1;
    let _e491 = slope;
    let _e492 = offset_1;
    let _e494 = limit_2;
    let _e496 = limit_2;
    plane_1 = (_e490 + clamp(dot(_e491, _e492), -(_e494), _e496));
    let _e499 = plane_1;
    let _e500 = (*i_5);
    let _e503 = q_4[0u];
    let _e505 = count_2;
    let _e508 = q_4[1u];
    let _e510 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e500) + _e503) / _e505), _e508), 0f);
    let _e513 = v_7;
    v_7 = (_e513 + step(_e499, _e510.x));
    let _e515 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e515);
    let _e517 = uv_7;
    let _e518 = offset_2;
    let _e520 = lo_4;
    let _e521 = hi_4;
    q_5 = clamp((_e517 + _e518), _e520, _e521);
    let _e523 = z_1;
    let _e524 = slope;
    let _e525 = offset_2;
    let _e527 = limit_2;
    let _e529 = limit_2;
    plane_2 = (_e523 + clamp(dot(_e524, _e525), -(_e527), _e529));
    let _e532 = plane_2;
    let _e533 = (*i_5);
    let _e536 = q_5[0u];
    let _e538 = count_2;
    let _e541 = q_5[1u];
    let _e543 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e533) + _e536) / _e538), _e541), 0f);
    let _e546 = v_7;
    v_7 = (_e546 + step(_e532, _e543.x));
    let _e548 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e548);
    let _e550 = uv_7;
    let _e551 = offset_3;
    let _e553 = lo_4;
    let _e554 = hi_4;
    q_6 = clamp((_e550 + _e551), _e553, _e554);
    let _e556 = z_1;
    let _e557 = slope;
    let _e558 = offset_3;
    let _e560 = limit_2;
    let _e562 = limit_2;
    plane_3 = (_e556 + clamp(dot(_e557, _e558), -(_e560), _e562));
    let _e565 = plane_3;
    let _e566 = (*i_5);
    let _e569 = q_6[0u];
    let _e571 = count_2;
    let _e574 = q_6[1u];
    let _e576 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e566) + _e569) / _e571), _e574), 0f);
    let _e579 = v_7;
    v_7 = (_e579 + step(_e565, _e576.x));
    let _e581 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e581);
    let _e583 = uv_7;
    let _e584 = offset_4;
    let _e586 = lo_4;
    let _e587 = hi_4;
    q_7 = clamp((_e583 + _e584), _e586, _e587);
    let _e589 = z_1;
    let _e590 = slope;
    let _e591 = offset_4;
    let _e593 = limit_2;
    let _e595 = limit_2;
    plane_4 = (_e589 + clamp(dot(_e590, _e591), -(_e593), _e595));
    let _e598 = plane_4;
    let _e599 = (*i_5);
    let _e602 = q_7[0u];
    let _e604 = count_2;
    let _e607 = q_7[1u];
    let _e609 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e599) + _e602) / _e604), _e607), 0f);
    let _e612 = v_7;
    v_7 = (_e612 + step(_e598, _e609.x));
    let _e614 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e614);
    let _e616 = uv_7;
    let _e617 = offset_5;
    let _e619 = lo_4;
    let _e620 = hi_4;
    q_8 = clamp((_e616 + _e617), _e619, _e620);
    let _e622 = z_1;
    let _e623 = slope;
    let _e624 = offset_5;
    let _e626 = limit_2;
    let _e628 = limit_2;
    plane_5 = (_e622 + clamp(dot(_e623, _e624), -(_e626), _e628));
    let _e631 = plane_5;
    let _e632 = (*i_5);
    let _e635 = q_8[0u];
    let _e637 = count_2;
    let _e640 = q_8[1u];
    let _e642 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e632) + _e635) / _e637), _e640), 0f);
    let _e645 = v_7;
    v_7 = (_e645 + step(_e631, _e642.x));
    let _e647 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e647);
    let _e649 = uv_7;
    let _e650 = offset_6;
    let _e652 = lo_4;
    let _e653 = hi_4;
    q_9 = clamp((_e649 + _e650), _e652, _e653);
    let _e655 = z_1;
    let _e656 = slope;
    let _e657 = offset_6;
    let _e659 = limit_2;
    let _e661 = limit_2;
    plane_6 = (_e655 + clamp(dot(_e656, _e657), -(_e659), _e661));
    let _e664 = plane_6;
    let _e665 = (*i_5);
    let _e668 = q_9[0u];
    let _e670 = count_2;
    let _e673 = q_9[1u];
    let _e675 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e665) + _e668) / _e670), _e673), 0f);
    let _e678 = v_7;
    v_7 = (_e678 + step(_e664, _e675.x));
    let _e680 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e680);
    let _e682 = uv_7;
    let _e683 = offset_7;
    let _e685 = lo_4;
    let _e686 = hi_4;
    q_10 = clamp((_e682 + _e683), _e685, _e686);
    let _e688 = z_1;
    let _e689 = slope;
    let _e690 = offset_7;
    let _e692 = limit_2;
    let _e694 = limit_2;
    plane_7 = (_e688 + clamp(dot(_e689, _e690), -(_e692), _e694));
    let _e697 = plane_7;
    let _e698 = (*i_5);
    let _e701 = q_10[0u];
    let _e703 = count_2;
    let _e706 = q_10[1u];
    let _e708 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e698) + _e701) / _e703), _e706), 0f);
    let _e711 = v_7;
    v_7 = (_e711 + step(_e697, _e708.x));
    let _e713 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e713);
    let _e715 = uv_7;
    let _e716 = offset_8;
    let _e718 = lo_4;
    let _e719 = hi_4;
    q_11 = clamp((_e715 + _e716), _e718, _e719);
    let _e721 = z_1;
    let _e722 = slope;
    let _e723 = offset_8;
    let _e725 = limit_2;
    let _e727 = limit_2;
    plane_8 = (_e721 + clamp(dot(_e722, _e723), -(_e725), _e727));
    let _e730 = plane_8;
    let _e731 = (*i_5);
    let _e734 = q_11[0u];
    let _e736 = count_2;
    let _e739 = q_11[1u];
    let _e741 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e731) + _e734) / _e736), _e739), 0f);
    let _e744 = v_7;
    v_7 = (_e744 + step(_e730, _e741.x));
    let _e746 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e746);
    let _e748 = uv_7;
    let _e749 = offset_9;
    let _e751 = lo_4;
    let _e752 = hi_4;
    q_12 = clamp((_e748 + _e749), _e751, _e752);
    let _e754 = z_1;
    let _e755 = slope;
    let _e756 = offset_9;
    let _e758 = limit_2;
    let _e760 = limit_2;
    plane_9 = (_e754 + clamp(dot(_e755, _e756), -(_e758), _e760));
    let _e763 = plane_9;
    let _e764 = (*i_5);
    let _e767 = q_12[0u];
    let _e769 = count_2;
    let _e772 = q_12[1u];
    let _e774 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e764) + _e767) / _e769), _e772), 0f);
    let _e777 = v_7;
    v_7 = (_e777 + step(_e763, _e774.x));
    let _e779 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e779);
    let _e781 = uv_7;
    let _e782 = offset_10;
    let _e784 = lo_4;
    let _e785 = hi_4;
    q_13 = clamp((_e781 + _e782), _e784, _e785);
    let _e787 = z_1;
    let _e788 = slope;
    let _e789 = offset_10;
    let _e791 = limit_2;
    let _e793 = limit_2;
    plane_10 = (_e787 + clamp(dot(_e788, _e789), -(_e791), _e793));
    let _e796 = plane_10;
    let _e797 = (*i_5);
    let _e800 = q_13[0u];
    let _e802 = count_2;
    let _e805 = q_13[1u];
    let _e807 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e797) + _e800) / _e802), _e805), 0f);
    let _e810 = v_7;
    v_7 = (_e810 + step(_e796, _e807.x));
    let _e812 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e812);
    let _e814 = uv_7;
    let _e815 = offset_11;
    let _e817 = lo_4;
    let _e818 = hi_4;
    q_14 = clamp((_e814 + _e815), _e817, _e818);
    let _e820 = z_1;
    let _e821 = slope;
    let _e822 = offset_11;
    let _e824 = limit_2;
    let _e826 = limit_2;
    plane_11 = (_e820 + clamp(dot(_e821, _e822), -(_e824), _e826));
    let _e829 = plane_11;
    let _e830 = (*i_5);
    let _e833 = q_14[0u];
    let _e835 = count_2;
    let _e838 = q_14[1u];
    let _e840 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e830) + _e833) / _e835), _e838), 0f);
    let _e843 = v_7;
    v_7 = (_e843 + step(_e829, _e840.x));
    let _e845 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e845);
    let _e847 = uv_7;
    let _e848 = offset_12;
    let _e850 = lo_4;
    let _e851 = hi_4;
    q_15 = clamp((_e847 + _e848), _e850, _e851);
    let _e853 = z_1;
    let _e854 = slope;
    let _e855 = offset_12;
    let _e857 = limit_2;
    let _e859 = limit_2;
    plane_12 = (_e853 + clamp(dot(_e854, _e855), -(_e857), _e859));
    let _e862 = plane_12;
    let _e863 = (*i_5);
    let _e866 = q_15[0u];
    let _e868 = count_2;
    let _e871 = q_15[1u];
    let _e873 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e863) + _e866) / _e868), _e871), 0f);
    let _e876 = v_7;
    v_7 = (_e876 + step(_e862, _e873.x));
    let _e878 = v_7;
    return (_e878 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_8: f32;
    var param_77: i32;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var band: f32;
    var f_4: f32;
    var local_14: f32;
    var local_15: f32;
    var param_82: i32;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;

    let _e296 = (*p_7);
    let _e298 = unnamed.camera;
    let _e302 = unnamed_1.cascadeView;
    depth = dot((_e296 - _e298.xyz), _e302.xyz);
    let _e307 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e307);
    let _e311 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e311;
    i_6 = 0i;
    loop {
        let _e312 = i_6;
        if (_e312 < 4i) {
            let _e314 = i_6;
            let _e315 = count_3;
            if (_e314 >= _e315) {
                break;
            }
            let _e317 = i_6;
            let _e320 = unnamed_1.cascadeSplits[_e317];
            split = _e320;
            let _e321 = depth;
            let _e322 = split;
            if (_e321 <= _e322) {
                let _e324 = i_6;
                param_77 = _e324;
                let _e325 = (*p_7);
                param_78 = _e325;
                let _e326 = (*n_11);
                param_79 = _e326;
                let _e327 = (*dpdx_2);
                param_80 = _e327;
                let _e328 = (*dpdy_2);
                param_81 = _e328;
                let _e329 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_77), (&param_78), (&param_79), (&param_80), (&param_81));
                v_8 = _e329;
                let _e330 = split;
                let _e331 = previous_1;
                let _e335 = unnamed_1.cascadeSettings[0u];
                band = ((_e330 - _e331) * _e335);
                let _e337 = band;
                if (_e337 > 0f) {
                    let _e339 = split;
                    let _e340 = band;
                    let _e342 = split;
                    let _e343 = depth;
                    local_14 = smoothstep((_e339 - _e340), _e342, _e343);
                } else {
                    local_14 = 0f;
                }
                let _e345 = local_14;
                f_4 = _e345;
                let _e346 = f_4;
                if (_e346 > 0f) {
                    let _e348 = v_8;
                    let _e349 = i_6;
                    let _e351 = count_3;
                    if ((_e349 + 1i) < _e351) {
                        let _e353 = i_6;
                        param_82 = (_e353 + 1i);
                        let _e355 = (*p_7);
                        param_83 = _e355;
                        let _e356 = (*n_11);
                        param_84 = _e356;
                        let _e357 = (*dpdx_2);
                        param_85 = _e357;
                        let _e358 = (*dpdy_2);
                        param_86 = _e358;
                        let _e359 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85), (&param_86));
                        local_15 = _e359;
                    } else {
                        local_15 = 1f;
                    }
                    let _e360 = local_15;
                    let _e361 = f_4;
                    v_8 = mix(_e348, _e360, _e361);
                }
                let _e363 = v_8;
                return _e363;
            }
            let _e364 = split;
            previous_1 = _e364;
            continue;
        } else {
            break;
        }
        continuing {
            let _e365 = i_6;
            i_6 = (_e365 + 1i);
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
    var phi_489_: bool;
    var phi_496_: bool;

    let _e280 = (*p_8);
    let _e282 = (*p_8);
    edge_2 = min(_e280.xy, (vec2(1f) - _e282.xy));
    let _e288 = edge_2[0u];
    let _e290 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e288, _e290));
    let _e293 = fade;
    let _e294 = (_e293 == 0f);
    phi_489_ = _e294;
    if !(_e294) {
        let _e297 = (*p_8)[2u];
        phi_489_ = (_e297 < 0f);
    }
    let _e300 = phi_489_;
    phi_496_ = _e300;
    if !(_e300) {
        let _e303 = (*p_8)[2u];
        phi_496_ = (_e303 > 1f);
    }
    let _e306 = phi_496_;
    if _e306 {
        return 1f;
    }
    let _e307 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e307)));
    let _e313 = (*p_8)[2u];
    z_2 = (_e313 - 0.00024f);
    let _e315 = z_2;
    let _e316 = (*p_8);
    let _e318 = textureSample(shadowMapTexture, shadowMapSampler, _e316.xy);
    v_9 = step(_e315, _e318.x);
    let _e321 = d_8;
    a_3 = (_e321 * vec2<f32>(0.53f, 1.23f));
    let _e323 = d_8;
    b_1 = (_e323 * vec2<f32>(1.23f, -0.53f));
    let _e325 = z_2;
    let _e326 = (*p_8);
    let _e328 = a_3;
    let _e330 = textureSample(shadowMapTexture, shadowMapSampler, (_e326.xy + _e328));
    let _e333 = z_2;
    let _e334 = (*p_8);
    let _e336 = a_3;
    let _e338 = textureSample(shadowMapTexture, shadowMapSampler, (_e334.xy - _e336));
    let _e342 = v_9;
    v_9 = (_e342 + (step(_e325, _e330.x) + step(_e333, _e338.x)));
    let _e344 = z_2;
    let _e345 = (*p_8);
    let _e347 = b_1;
    let _e349 = textureSample(shadowMapTexture, shadowMapSampler, (_e345.xy + _e347));
    let _e352 = z_2;
    let _e353 = (*p_8);
    let _e355 = b_1;
    let _e357 = textureSample(shadowMapTexture, shadowMapSampler, (_e353.xy - _e355));
    let _e361 = v_9;
    v_9 = (_e361 + (step(_e344, _e349.x) + step(_e352, _e357.x)));
    let _e363 = v_9;
    let _e365 = fade;
    return mix(1f, (_e363 * 0.2f), _e365);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e274 = (*p_9);
    a_4 = fract((_e274.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e278 = a_4;
    let _e279 = a_4;
    let _e284 = a_4;
    a_4 = (_e284 + vec3(dot(_e278, (_e279.yzx + vec3(33.33f)))));
    let _e288 = a_4[0u];
    let _e290 = a_4[1u];
    let _e293 = a_4[2u];
    return fract(((_e288 + _e290) * _e293));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_5: vec2<f32>;
    var param_87: vec2<f32>;
    var param_88: vec2<f32>;
    var param_89: vec2<f32>;
    var param_90: vec2<f32>;

    let _e279 = (*p_10);
    q_16 = floor(_e279);
    let _e281 = (*p_10);
    f_5 = fract(_e281);
    let _e283 = f_5;
    let _e284 = f_5;
    let _e286 = f_5;
    f_5 = ((_e283 * _e284) * (vec2(3f) - (_e286 * 2f)));
    let _e291 = q_16;
    param_87 = _e291;
    let _e292 = hash21_u0028_vf2_u003b((&param_87));
    let _e293 = q_16;
    param_88 = (_e293 + vec2<f32>(1f, 0f));
    let _e295 = hash21_u0028_vf2_u003b((&param_88));
    let _e297 = f_5[0u];
    let _e299 = q_16;
    param_89 = (_e299 + vec2<f32>(0f, 1f));
    let _e301 = hash21_u0028_vf2_u003b((&param_89));
    let _e302 = q_16;
    param_90 = (_e302 + vec2<f32>(1f, 1f));
    let _e304 = hash21_u0028_vf2_u003b((&param_90));
    let _e306 = f_5[0u];
    let _e309 = f_5[1u];
    return mix(mix(_e292, _e295, _e297), mix(_e301, _e304, _e306), _e309);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_12: f32;
    var param_91: vec2<f32>;
    var param_92: vec2<f32>;
    var param_93: vec2<f32>;

    let _e281 = (*xz);
    let _e282 = (*motion);
    let _e284 = (*time);
    let _e288 = (*motion)[2u];
    p_11 = ((_e281 - (_e282.xy * _e284)) / vec2(_e288));
    let _e291 = p_11;
    param_91 = _e291;
    let _e292 = noise2_u0028_vf2_u003b((&param_91));
    let _e294 = p_11;
    param_92 = ((_e294 * 2.03f) + vec2(7.1f));
    let _e298 = noise2_u0028_vf2_u003b((&param_92));
    let _e301 = p_11;
    param_93 = ((_e301 * 4.11f) + vec2(2.3f));
    let _e305 = noise2_u0028_vf2_u003b((&param_93));
    n_12 = (((0.5f * _e292) + (0.3f * _e298)) + (0.2f * _e305));
    let _e309 = (*layer_2)[2u];
    let _e313 = (*layer_2)[2u];
    let _e316 = n_12;
    return smoothstep(((1f - _e309) - 0.12f), ((1f - _e313) + 0.12f), _e316);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_94: vec2<f32>;
    var param_95: f32;
    var param_96: vec4<f32>;
    var param_97: vec4<f32>;
    var phi_1909_: bool;
    var phi_1916_: bool;
    var phi_1923_: bool;

    phi_1909_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e285 = (*layer_3)[1u];
        phi_1909_ = (_e285 <= 0f);
    }
    let _e288 = phi_1909_;
    phi_1916_ = _e288;
    if !(_e288) {
        let _e291 = (*motion_1)[3u];
        phi_1916_ = (_e291 <= 0f);
    }
    let _e294 = phi_1916_;
    phi_1923_ = _e294;
    if !(_e294) {
        let _e297 = (*l_3)[1u];
        phi_1923_ = (_e297 <= 0.01f);
    }
    let _e300 = phi_1923_;
    if _e300 {
        return 1f;
    }
    let _e302 = (*layer_3)[0u];
    let _e304 = (*layer_3)[1u];
    let _e308 = (*p_12)[1u];
    let _e311 = (*l_3)[1u];
    t_3 = (((_e302 + (0.5f * _e304)) - _e308) / _e311);
    let _e313 = t_3;
    if (_e313 <= 0f) {
        return 1f;
    }
    let _e315 = (*p_12);
    let _e317 = (*l_3);
    let _e319 = t_3;
    param_94 = (_e315.xz + (_e317.xz * _e319));
    let _e322 = (*time_1);
    param_95 = _e322;
    let _e323 = (*layer_3);
    param_96 = _e323;
    let _e324 = (*motion_1);
    param_97 = _e324;
    let _e325 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_94), (&param_95), (&param_96), (&param_97));
    let _e327 = (*layer_3)[3u];
    let _e330 = (*layer_3)[1u];
    let _e334 = (*l_3)[1u];
    depth_1 = ((((_e325 * _e327) * _e330) * 0.6f) / _e334);
    let _e336 = depth_1;
    let _e340 = (*motion_1)[3u];
    return mix(1f, exp(-(_e336)), _e340);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_13: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
    var l_4: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var clouds: f32;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: vec4<f32>;
    var param_104: vec4<f32>;
    var param_105: vec3<f32>;
    var b_2: vec3<f32>;
    var local_16: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: vec2<f32>;
    var phi_2029_: bool;

    let _e299 = unnamed.sun;
    param_98 = _e299.xyz;
    param_99 = vec3<f32>(0f, 0f, 0f);
    let _e301 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    l_4 = _e301;
    let _e302 = world_1;
    param_100 = _e302;
    let _e303 = l_4;
    param_101 = _e303;
    let _e306 = unnamed.camera[3u];
    param_102 = _e306;
    let _e308 = unnamed_1.cloudLayer;
    param_103 = _e308;
    let _e310 = unnamed_1.cloudMotion;
    param_104 = _e310;
    let _e311 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104));
    clouds = _e311;
    phi_2029_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e315 = unnamed_1.cascadeView[3u];
        phi_2029_ = (_e315 < 0.5f);
    }
    let _e318 = phi_2029_;
    if _e318 {
        let _e319 = shadowCoord_1;
        param_105 = _e319;
        let _e320 = visibility_u0028_vf3_u003b((&param_105));
        let _e321 = clouds;
        return (_e320 * _e321);
    }
    let _e323 = (*n_13);
    let _e324 = l_4;
    if (dot(_e323, _e324) < 0f) {
        let _e327 = (*n_13);
        local_16 = -(_e327);
    } else {
        let _e329 = (*n_13);
        local_16 = _e329;
    }
    let _e330 = local_16;
    b_2 = _e330;
    let _e331 = world_1;
    param_106 = _e331;
    let _e332 = b_2;
    param_107 = _e332;
    let _e333 = (*dpdx_3);
    param_108 = _e333;
    let _e334 = (*dpdy_3);
    param_109 = _e334;
    let _e335 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_106), (&param_107), (&param_108), (&param_109));
    let _e336 = world_1;
    param_110 = _e336;
    let _e337 = b_2;
    param_111 = _e337;
    let _e338 = l_4;
    param_112 = _e338;
    let _e339 = (*dpdx_3);
    param_113 = _e339;
    let _e340 = (*dpdy_3);
    param_114 = _e340;
    let _e341 = (*depthSlope_1);
    param_115 = _e341;
    let _e342 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
    let _e344 = clouds;
    return ((_e335 * _e342) * _e344);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_13: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_116: vec2<f32>;
    var center_2: vec2<f32>;
    var param_117: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e288 = layer_4;
        if (_e288 < 2i) {
            let _e290 = (*xz_1);
            let _e292 = layer_4;
            let _e295 = layer_4;
            p_13 = ((_e290 * 3.1f) + vec2<f32>((f32(_e292) * 17.3f), (f32(_e295) * 7.9f)));
            let _e300 = p_13;
            cell_1 = floor(_e300);
            let _e302 = cell_1;
            let _e303 = layer_4;
            param_116 = (_e302 + vec2((f32(_e303) * 31f)));
            let _e308 = hash21_u0028_vf2_u003b((&param_116));
            seed = _e308;
            let _e309 = cell_1;
            let _e312 = seed;
            let _e313 = cell_1;
            param_117 = (_e313 + vec2(5.7f));
            let _e316 = hash21_u0028_vf2_u003b((&param_117));
            center_2 = ((_e309 + vec2(0.25f)) + (vec2<f32>(_e312, _e316) * 0.5f));
            let _e320 = (*time_2);
            let _e322 = seed;
            age = fract(((_e320 * 1.1f) + (_e322 * 7.3f)));
            let _e326 = p_13;
            let _e327 = center_2;
            d_9 = (_e326 - _e327);
            let _e329 = d_9;
            r_3 = length(_e329);
            let _e331 = r_3;
            let _e332 = age;
            ring = (_e331 - (_e332 * 0.45f));
            let _e335 = ring;
            let _e338 = ring;
            let _e340 = ring;
            let _e345 = age;
            wave = ((sin((_e335 * 42f)) * exp(((-(_e338) * _e340) * 160f))) * (1f - _e345));
            let _e348 = r_3;
            if (_e348 > 0.0001f) {
                let _e350 = d_9;
                let _e351 = r_3;
                let _e354 = wave;
                local_17 = ((_e350 / vec2(_e351)) * _e354);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e356 = local_17;
            let _e357 = slope_1;
            slope_1 = (_e357 + _e356);
            continue;
        } else {
            break;
        }
        continuing {
            let _e359 = layer_4;
            layer_4 = (_e359 + 1i);
        }
    }
    let _e361 = slope_1;
    return (_e361 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_118: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_119: vec2<f32>;
    var param_120: vec2<f32>;
    var param_121: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_18: vec2<f32>;
    var param_122: vec2<f32>;
    var param_123: f32;
    var lying: f32;
    var param_124: vec2<f32>;

    let _e298 = world_1;
    param_118 = _e298;
    let _e299 = shelterCover_u0028_vf3_u003b((&param_118));
    cover_1 = _e299;
    let _e303 = unnamed_1.weatherData[0i][0u];
    let _e307 = unnamed_1.weatherData[1i][0u];
    let _e308 = cover_1;
    wet = mix(_e303, _e307, _e308);
    let _e313 = unnamed_1.weatherData[0i][2u];
    let _e317 = unnamed_1.weatherData[1i][1u];
    let _e318 = cover_1;
    snow = mix(_e313, _e317, _e318);
    let _e323 = unnamed_1.weatherData[0i][1u];
    let _e324 = cover_1;
    puddles = (_e323 * (1f - _e324));
    let _e330 = unnamed_1.weatherData[0i][3u];
    let _e331 = cover_1;
    rain = (_e330 * (1f - _e331));
    let _e335 = (*geometric)[1u];
    up = clamp(_e335, 0f, 1f);
    let _e337 = world_1;
    let _e342 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e337.xz / vec2(max(_e342, 0.001f)));
    let _e346 = xz_2;
    param_119 = _e346;
    let _e347 = noise2_u0028_vf2_u003b((&param_119));
    let _e349 = xz_2;
    param_120 = ((_e349 * 2.7f) + vec2(3.1f));
    let _e353 = noise2_u0028_vf2_u003b((&param_120));
    let _e356 = xz_2;
    param_121 = ((_e356 * 7.3f) + vec2(1.7f));
    let _e360 = noise2_u0028_vf2_u003b((&param_121));
    pattern = (((0.62f * _e347) + (0.26f * _e353)) + (0.12f * _e360));
    let _e363 = wet;
    if (_e363 > 0f) {
        let _e365 = wet;
        let _e366 = up;
        let _e370 = pattern;
        w_1 = ((_e365 * (0.45f + (0.55f * _e366))) * (0.85f + (0.3f * _e370)));
        let _e374 = w_1;
        w_1 = clamp(_e374, 0f, 1f);
        let _e376 = w_1;
        let _e378 = (*metallic_3);
        let _e382 = (*base_4);
        (*base_4) = (_e382 * (1f - ((0.5f * _e376) * (1f - _e378))));
        let _e384 = (*roughness_6);
        let _e385 = (*roughness_6);
        let _e387 = w_1;
        (*roughness_6) = mix(_e384, min(_e385, 0.12f), _e387);
    }
    let _e389 = puddles;
    let _e391 = up;
    if ((_e389 > 0f) && (_e391 > 0.9f)) {
        let _e394 = puddles;
        let _e397 = puddles;
        let _e400 = pattern;
        let _e403 = up;
        water = (smoothstep(((1f - _e394) - 0.04f), ((1f - _e397) + 0.04f), (1f - _e400)) * smoothstep(0.9f, 0.97f, _e403));
        let _e406 = water;
        let _e408 = (*metallic_3);
        let _e412 = (*base_4);
        (*base_4) = (_e412 * (1f - ((0.35f * _e406) * (1f - _e408))));
        let _e414 = (*metallic_3);
        let _e415 = water;
        (*metallic_3) = mix(_e414, 0f, _e415);
        let _e417 = (*roughness_6);
        let _e418 = water;
        (*roughness_6) = mix(_e417, 0.02f, _e418);
        let _e420 = (*ao_2);
        let _e421 = water;
        (*ao_2) = mix(_e420, 1f, _e421);
        let _e423 = rain;
        if (_e423 > 0f) {
            let _e425 = rain;
            let _e426 = world_1;
            param_122 = _e426.xz;
            let _e430 = unnamed.camera[3u];
            param_123 = _e430;
            let _e431 = ripples_u0028_vf2_u003b_f1_u003b((&param_122), (&param_123));
            local_18 = (_e431 * _e425);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e433 = local_18;
        slope_2 = _e433;
        let _e434 = (*n_14);
        let _e436 = slope_2[0u];
        let _e439 = slope_2[1u];
        let _e443 = water;
        (*n_14) = normalize(mix(_e434, normalize(vec3<f32>(-(_e436), 1f, -(_e439))), vec3(_e443)));
    }
    let _e447 = snow;
    if (_e447 > 0f) {
        let _e449 = up;
        let _e451 = snow;
        let _e454 = snow;
        let _e457 = pattern;
        let _e460 = world_1;
        param_124 = (_e460.xz * 9.1f);
        let _e463 = noise2_u0028_vf2_u003b((&param_124));
        lying = (smoothstep(0.35f, 0.8f, _e449) * smoothstep(((1f - _e451) - 0.1f), ((1f - _e454) + 0.1f), ((1f - (0.5f * _e457)) - (0.5f * _e463))));
        let _e468 = (*base_4);
        let _e469 = lying;
        (*base_4) = mix(_e468, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e469));
        let _e472 = (*metallic_3);
        let _e473 = lying;
        (*metallic_3) = mix(_e472, 0f, _e473);
        let _e475 = (*roughness_6);
        let _e476 = lying;
        (*roughness_6) = mix(_e475, 0.7f, _e476);
        let _e478 = (*ao_2);
        let _e479 = lying;
        (*ao_2) = mix(_e478, 1f, _e479);
        let _e481 = (*n_14);
        let _e482 = (*geometric);
        let _e483 = lying;
        (*n_14) = normalize(mix(_e481, _e482, vec3(_e483)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e272 = gl_FrontFacing_1;
    let _e274 = mapRegion_1[3u];
    return (_e272 == ((i32(_e274) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_19: vec2<f32>;

    let _e275 = mapRegion_1[1u];
    let _e277 = (*bit);
    if ((i32(_e275) & _e277) != 0i) {
        let _e280 = coord_1;
        local_19 = _e280.zw;
    } else {
        let _e282 = coord_1;
        local_19 = _e282.xy;
    }
    let _e284 = local_19;
    return _e284;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e274 = mapRegion_1[0u];
    let _e276 = (*bit_1);
    return ((i32(_e274) & _e276) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_125: i32;
    var param_126: i32;
    var flags: i32;
    var mode: i32;
    var phi_361_: bool;
    var phi_375_: bool;

    let _e278 = unnamed.baseFactor;
    let _e279 = albedo_1;
    base_5 = (_e278 * _e279);
    param_125 = 1i;
    let _e281 = hasMap_u0028_i1_u003b((&param_125));
    if _e281 {
        param_126 = 1i;
        let _e282 = mapUV_u0028_i1_u003b((&param_126));
        let _e283 = textureSample(baseMapTexture, baseMapSampler, _e282);
        let _e284 = base_5;
        base_5 = (_e284 * _e283);
    }
    let _e287 = mapRegion_1[3u];
    flags = i32(_e287);
    let _e289 = flags;
    mode = (_e289 & 3i);
    let _e291 = flags;
    let _e293 = ((_e291 & 4i) == 0i);
    phi_361_ = _e293;
    if _e293 {
        let _e294 = backFace_u0028_();
        phi_361_ = _e294;
    }
    let _e296 = phi_361_;
    if _e296 {
        discard;
    }
    let _e297 = mode;
    let _e298 = (_e297 == 1i);
    phi_375_ = _e298;
    if _e298 {
        let _e300 = base_5[3u];
        let _e302 = mapRegion_1[2u];
        phi_375_ = (_e300 < _e302);
    }
    let _e305 = phi_375_;
    if _e305 {
        discard;
    }
    let _e306 = mode;
    if (_e306 != 2i) {
        base_5[3u] = 1f;
    }
    let _e309 = base_5;
    return _e309;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_15: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_127: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_20: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;

    let _e289 = world_1;
    let _e290 = dpdx(_e289);
    dx = _e290;
    let _e291 = world_1;
    let _e292 = dpdy(_e291);
    dy = _e292;
    param_127 = 2i;
    let _e293 = mapUV_u0028_i1_u003b((&param_127));
    normalUV = _e293;
    let _e294 = normalUV;
    let _e295 = dpdx(_e294);
    uvX = _e295;
    let _e296 = normalUV;
    let _e297 = dpdy(_e296);
    uvY = _e297;
    let _e299 = uvX[0u];
    let _e301 = uvY[1u];
    let _e304 = uvX[1u];
    let _e306 = uvY[0u];
    det_1 = ((_e299 * _e301) - (_e304 * _e306));
    let _e309 = det_1;
    let _e310 = det_1;
    let _e312 = uvX;
    let _e313 = uvX;
    let _e316 = uvY;
    let _e317 = uvY;
    if ((_e309 * _e310) <= ((0.0000000001f * dot(_e312, _e313)) * dot(_e316, _e317))) {
        let _e321 = (*n_15);
        return _e321;
    }
    let _e322 = dx;
    let _e324 = uvY[1u];
    let _e326 = dy;
    let _e328 = uvX[1u];
    let _e331 = det_1;
    du = (((_e322 * _e324) - (_e326 * _e328)) * sign(_e331));
    let _e334 = dy;
    let _e336 = uvX[0u];
    let _e338 = dx;
    let _e340 = uvY[0u];
    let _e343 = det_1;
    dv = (((_e334 * _e336) - (_e338 * _e340)) * sign(_e343));
    let _e346 = du;
    let _e347 = (*n_15);
    let _e348 = (*n_15);
    let _e349 = du;
    tangent = (_e346 - (_e347 * dot(_e348, _e349)));
    let _e353 = tangent;
    let _e354 = tangent;
    let _e356 = du;
    let _e357 = du;
    if (dot(_e353, _e354) <= (0.0000000001f * dot(_e356, _e357))) {
        let _e361 = (*n_15);
        return _e361;
    }
    let _e362 = tangent;
    tangent = normalize(_e362);
    let _e364 = (*n_15);
    let _e365 = tangent;
    bitangent = cross(_e364, _e365);
    let _e367 = bitangent;
    let _e368 = dv;
    handedness = dot(_e367, _e368);
    let _e370 = handedness;
    let _e371 = handedness;
    let _e373 = dv;
    let _e374 = dv;
    if ((_e370 * _e371) <= (0.0000000001f * dot(_e373, _e374))) {
        let _e378 = (*n_15);
        return _e378;
    }
    let _e379 = (*sampleRGB);
    local_20 = ((_e379 * 2f) - vec3(1f));
    let _e385 = unnamed.emissionNormal[3u];
    let _e386 = local_20;
    let _e388 = (_e386.xy * _e385);
    local_20[0u] = _e388.x;
    local_20[1u] = _e388.y;
    let _e393 = tangent;
    let _e395 = local_20[0u];
    let _e397 = bitangent;
    let _e398 = handedness;
    let _e402 = local_20[1u];
    let _e405 = (*n_15);
    let _e407 = local_20[2u];
    param_128 = (((_e393 * _e395) + ((_e397 * sign(_e398)) * _e402)) + (_e405 * _e407));
    let _e410 = (*n_15);
    param_129 = _e410;
    let _e411 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    return _e411;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_132: i32;
    var encoded: vec3<f32>;
    var param_133: i32;
    var xy: vec2<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: i32;
    var param_137: i32;
    var param_138: i32;
    var param_139: i32;
    var param_140: i32;
    var param_141: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: f32;
    var param_146: f32;
    var param_147: f32;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var transmittedFraction: f32;
    var local_21: f32;
    var shadedBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var l_5: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec2<f32>;
    var param_160: vec3<f32>;
    var param_161: f32;
    var param_162: f32;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var first_1: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_2: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_22: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_166: i32;
    var entry_1: vec2<f32>;
    var local_23: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_167: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_168: i32;
    var intensity_1: vec4<f32>;
    var param_169: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_170: i32;
    var settings_1: vec4<f32>;
    var param_171: i32;
    var angle: f32;
    var param_172: i32;
    var param_173: bool;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: f32;
    var param_177: f32;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var param_187: f32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: f32;
    var param_193: f32;
    var param_194: vec3<f32>;
    var view_1: i32;
    var param_195: i32;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: f32;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var radiance: vec3<f32>;
    var param_203: vec3<f32>;
    var fresnelLoss: f32;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: vec3<f32>;
    var phi_5669_: bool;
    var phi_5756_: bool;
    var phi_5764_: bool;
    var phi_5770_: bool;

    let _e409 = unnamed.emissionNormal;
    emission = _e409.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e411 = surfaceNormal_1;
    param_130 = _e411;
    param_131 = vec3<f32>(0f, 1f, 0f);
    let _e412 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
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
    param_132 = 2i;
    let _e424 = hasMap_u0028_i1_u003b((&param_132));
    if _e424 {
        param_133 = 2i;
        let _e425 = mapUV_u0028_i1_u003b((&param_133));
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
        param_134 = _e447;
        let _e448 = encoded;
        param_135 = _e448;
        let _e449 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        n_16 = _e449;
    }
    param_136 = 4i;
    let _e450 = hasMap_u0028_i1_u003b((&param_136));
    if _e450 {
        param_137 = 4i;
        let _e451 = mapUV_u0028_i1_u003b((&param_137));
        let _e452 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e451);
        let _e453 = _e452.yz;
        orm[1u] = _e453.x;
        orm[2u] = _e453.y;
    }
    param_138 = 8i;
    let _e458 = hasMap_u0028_i1_u003b((&param_138));
    if _e458 {
        param_139 = 8i;
        let _e459 = mapUV_u0028_i1_u003b((&param_139));
        let _e460 = textureSample(occlusionMapTexture, occlusionMapSampler, _e459);
        orm[0u] = _e460.x;
    }
    param_140 = 16i;
    let _e463 = hasMap_u0028_i1_u003b((&param_140));
    if _e463 {
        param_141 = 16i;
        let _e464 = mapUV_u0028_i1_u003b((&param_141));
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
    phi_5669_ = _e494;
    if !(_e494) {
        let _e498 = unnamed_1.weatherData[0i];
        let _e501 = unnamed_1.weatherData[0i];
        let _e506 = unnamed_1.weatherData[1i][0u];
        let _e511 = unnamed_1.weatherData[1i][1u];
        phi_5669_ = (((dot(_e498, _e501) + _e506) + _e511) > 0f);
    }
    let _e515 = phi_5669_;
    weather = _e515;
    if NO_WEATHER {
        weather = false;
    }
    let _e516 = weather;
    if _e516 {
        let _e517 = base_6;
        b_3 = _e517.xyz;
        let _e519 = surfaceNormal_1;
        param_142 = _e519;
        param_143 = vec3<f32>(0f, 1f, 0f);
        let _e520 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_142), (&param_143));
        let _e521 = b_3;
        param_144 = _e521;
        let _e522 = metallic_4;
        param_145 = _e522;
        let _e523 = roughness_7;
        param_146 = _e523;
        let _e524 = ao_3;
        param_147 = _e524;
        let _e525 = n_16;
        param_148 = _e525;
        param_149 = _e520;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
        let _e526 = param_144;
        b_3 = _e526;
        let _e527 = param_145;
        metallic_4 = _e527;
        let _e528 = param_146;
        roughness_7 = _e528;
        let _e529 = param_147;
        ao_3 = _e529;
        let _e530 = param_148;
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
    param_150 = (_e556.xyz - _e558);
    let _e560 = n_16;
    param_151 = _e560;
    let _e561 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
    v_10 = _e561;
    let _e563 = unnamed.sun;
    param_152 = _e563.xyz;
    param_153 = vec3<f32>(0f, 0f, 0f);
    let _e565 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_152), (&param_153));
    l_5 = _e565;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5756_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e569 = unnamed_1.cascadeView[3u];
        phi_5756_ = (_e569 < 0.5f);
    }
    let _e572 = phi_5756_;
    phi_5764_ = _e572;
    if !(_e572) {
        let _e574 = n_16;
        let _e575 = l_5;
        phi_5764_ = (dot(_e574, _e575) > 0f);
    }
    let _e579 = phi_5764_;
    phi_5770_ = _e579;
    if !(_e579) {
        let _e581 = debugView_u0028_();
        phi_5770_ = (_e581 == 9i);
    }
    let _e584 = phi_5770_;
    if _e584 {
        let _e585 = surfaceNormal_1;
        param_154 = _e585;
        let _e586 = n_16;
        param_155 = _e586;
        let _e587 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_154), (&param_155));
        param_156 = _e587;
        let _e588 = dpdx_4;
        param_157 = _e588;
        let _e589 = dpdy_4;
        param_158 = _e589;
        let _e590 = depthSlope_2;
        param_159 = _e590;
        let _e591 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_156), (&param_157), (&param_158), (&param_159));
        shadow_1 = _e591;
        let _e592 = shadow_1;
        if (_e592 > 0f) {
            let _e596 = unnamed_1.skyLight[0i];
            let _e598 = shadedBase;
            param_160 = _e598;
            let _e599 = metallic_4;
            param_161 = _e599;
            let _e600 = roughness_7;
            param_162 = _e600;
            let _e601 = n_16;
            param_163 = _e601;
            let _e602 = v_10;
            param_164 = _e602;
            let _e603 = l_5;
            param_165 = _e603;
            let _e604 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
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
        tile_2 = vec2<i32>(clamp(floor((((_e626 * 0.5f) + vec2(0.5f)) * _e630.xy)), vec2<f32>(0f, 0f), (_e634.xy - vec2(1f))));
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
            let _e672 = tile_2[1u];
            let _e675 = grid_3[0u];
            let _e679 = tile_2[0u];
            cluster = ((((_e666 * i32(_e668)) + _e672) * i32(_e675)) + _e679);
            let _e682 = grid_3[3u];
            let _e684 = cluster;
            param_166 = (i32(_e682) + (_e684 / 2i));
            let _e687 = lightTexel_u0028_i1_u003b((&param_166));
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
            param_167 = (i32(_e711) + (_e713 / 4i));
            let _e716 = lightTexel_u0028_i1_u003b((&param_167));
            let _e717 = item;
            let _e718 = (_e717 & 3i);
            i_7 = i32(select(select(select(_e716[0i], _e716[1i], (1i == _e718)), _e716[2i], (2i == _e718)), _e716[3i], (3i == _e718)));
            let _e734 = i_7;
            offset_13 = (4i * _e734);
            let _e736 = offset_13;
            param_168 = _e736;
            let _e737 = lightTexel_u0028_i1_u003b((&param_168));
            source = _e737;
            let _e738 = offset_13;
            param_169 = (_e738 + 1i);
            let _e740 = lightTexel_u0028_i1_u003b((&param_169));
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
            param_170 = (_e789 + 2i);
            let _e791 = lightTexel_u0028_i1_u003b((&param_170));
            cone = _e791;
            let _e792 = offset_13;
            param_171 = (_e792 + 3i);
            let _e794 = lightTexel_u0028_i1_u003b((&param_171));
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
                let _e822 = settings_1[1u];
                let _e825 = d2_;
                param_172 = (i32(_e822) - 1i);
                let _e827 = spot_1;
                param_173 = _e827;
                let _e828 = source;
                param_174 = _e828.xyz;
                let _e830 = toward;
                param_175 = _e830;
                param_176 = sqrt(_e825);
                let _e832 = cone[3u];
                param_177 = _e832;
                let _e833 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176), (&param_177));
                let _e834 = attenuation;
                attenuation = (_e834 * _e833);
            }
            let _e836 = shadedBase;
            param_178 = _e836;
            let _e837 = metallic_4;
            param_179 = _e837;
            let _e838 = roughness_7;
            param_180 = _e838;
            let _e839 = n_16;
            param_181 = _e839;
            let _e840 = v_10;
            param_182 = _e840;
            let _e841 = toward;
            param_183 = _e841;
            let _e842 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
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
    param_184 = _e853;
    let _e854 = metallic_4;
    param_185 = _e854;
    let _e855 = roughness_7;
    param_186 = _e855;
    let _e856 = ao_3;
    param_187 = _e856;
    let _e857 = n_16;
    param_188 = _e857;
    let _e858 = v_10;
    param_189 = _e858;
    let _e859 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190));
    let _e860 = param_190;
    reflection_2 = _e860;
    ambient_1 = _e859;
    let _e861 = shadedBase;
    param_191 = _e861;
    let _e862 = metallic_4;
    param_192 = _e862;
    let _e863 = ao_3;
    param_193 = _e863;
    let _e864 = n_16;
    param_194 = _e864;
    let _e865 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194));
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
        param_195 = _e888;
        let _e889 = base_6;
        param_196 = _e889.xyz;
        let _e891 = n_16;
        param_197 = _e891;
        let _e892 = roughness_7;
        param_198 = _e892;
        param_199 = ((_e869 + _e870) * _e874);
        param_200 = ((_e876 - _e877) * _e881);
        param_201 = (_e883 * _e886);
        let _e893 = shadow_1;
        param_202 = _e893;
        let _e894 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_195), (&param_196), (&param_197), (&param_198), (&param_199), (&param_200), (&param_201), (&param_202));
        return _e894;
    }
    let _e895 = flash_1;
    let _e896 = ambient_1;
    ambient_1 = (_e896 + _e895);
    let _e898 = direct_1;
    let _e899 = ambient_1;
    let _e901 = emission;
    param_203 = ((_e898 + _e899) + _e901);
    let _e903 = applyHaze_u0028_vf3_u003b((&param_203));
    let _e906 = unnamed.sun[3u];
    radiance = (_e903 * _e906);
    let _e908 = transmittedFraction;
    if (_e908 > 0f) {
        let _e910 = n_16;
        let _e911 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e910, _e911), 0f, 1f)), 5f)));
        let _e918 = n_16;
        param_204 = _e918;
        let _e919 = v_10;
        param_205 = _e919;
        let _e920 = roughness_7;
        param_206 = _e920;
        let _e921 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_204), (&param_205), (&param_206));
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
    param_207 = _e945;
    let _e946 = linearToSrgb_u0028_vf3_u003b((&param_207));
    let _e948 = base_6[3u];
    return vec4<f32>(_e946.x, _e946.y, _e946.z, _e948);
}

fn main_1() {
    let _e272 = gl_FragCoord_1;
    let _e275 = unnamed.pixelToNdc;
    let _e279 = unnamed.pixelToNdc;
    let _e281 = ((_e272.xy * _e275.xy) + _e279.zw);
    let _e284 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e281.x, _e281.y, 1f, _e284);
    let _e289 = unnamed.drawMaterial;
    let _e290 = _e289.xy;
    let _e292 = unnamed.drawTransmission;
    let _e293 = _e292.yz;
    surfaceMode = vec4<f32>(_e290.x, _e290.y, _e293.x, _e293.y);
    let _e300 = unnamed.drawFactors;
    let _e301 = _e300.xyz;
    let _e304 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e301.x, _e301.y, _e301.z, _e304);
    let _e309 = physicalColor_u0028_();
    pixel = _e309;
    let _e310 = debugView_u0028_();
    if (_e310 == 0i) {
        let _e312 = softEdge_u0028_();
        let _e314 = pixel[3u];
        pixel[3u] = (_e314 * _e312);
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
