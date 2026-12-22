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

    let _e282 = screenPosition[3u];
    reach = _e282;
    let _e283 = reach;
    if (_e283 <= 0f) {
        return 1f;
    }
    let _e285 = screenPosition;
    let _e288 = screenPosition[2u];
    ndc = (_e285.xy / vec2(_e288));
    let _e291 = ndc;
    uv = ((_e291 * 0.5f) + vec2(0.5f));
    let _e296 = uv[1u];
    uv[1u] = (1f - _e296);
    let _e299 = uv;
    let _e300 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e299, 0f);
    d = _e300.x;
    let _e302 = d;
    if (_e302 >= 0.9999998f) {
        return 1f;
    }
    let _e305 = unnamed_1.cameraInverse;
    let _e306 = ndc;
    let _e307 = d;
    hit = (_e305 * vec4<f32>(_e306.x, _e306.y, _e307, 1f));
    let _e313 = hit[3u];
    let _e314 = hit;
    let _e317 = (_e314.xyz / vec3(_e313));
    hit[0u] = _e317.x;
    hit[1u] = _e317.y;
    hit[2u] = _e317.z;
    let _e324 = hit;
    let _e326 = world_1;
    behind = (_e324.xyz - _e326);
    let _e328 = behind;
    let _e329 = world_1;
    let _e331 = unnamed.camera;
    if (dot(_e328, (_e329 - _e331.xyz)) > 0f) {
        let _e336 = behind;
        local = length(_e336);
    } else {
        local = 0f;
    }
    let _e338 = local;
    gap = _e338;
    let _e339 = reach;
    let _e340 = gap;
    return smoothstep(0f, _e339, _e340);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e274 = mapRegion_1[3u];
    return ((i32(_e274) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e274 = (*c);
    (*c) = clamp(_e274, vec3(0f), vec3(1f));
    let _e278 = (*c);
    let _e283 = (*c);
    let _e285 = (*c);
    return select(((pow(_e278, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e283 * 12.92f), (_e285 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e274 = (*c_1);
    let _e280 = (*c_1);
    let _e283 = (*c_1);
    return select(pow(((_e274 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e280 / vec3(12.92f)), (_e283 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5361_: bool;

    let _e288 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e288));
    let _e291 = gl_FragCoord_1;
    let _e293 = size;
    uv_1 = (_e291.xy / _e293);
    let _e296 = surfaceMode[3u];
    if (_e296 > 0f) {
        let _e298 = (*v);
        let _e300 = (*n);
        let _e302 = surfaceMode[2u];
        ray = refract(-(_e298), _e300, (1f / max(_e302, 1f)));
        let _e307 = unnamed_1.cameraViewProjection;
        let _e308 = world_1;
        entry = (_e307 * vec4<f32>(_e308.x, _e308.y, _e308.z, 1f));
        let _e315 = unnamed_1.cameraViewProjection;
        let _e316 = world_1;
        let _e317 = ray;
        let _e319 = surfaceMode[3u];
        let _e321 = (_e316 + (_e317 * _e319));
        exitClip = (_e315 * vec4<f32>(_e321.x, _e321.y, _e321.z, 1f));
        let _e328 = entry[3u];
        let _e329 = (_e328 > 0f);
        phi_5361_ = _e329;
        if _e329 {
            let _e331 = exitClip[3u];
            phi_5361_ = (_e331 > 0f);
        }
        let _e334 = phi_5361_;
        if _e334 {
            let _e335 = exitClip;
            let _e338 = exitClip[3u];
            let _e341 = entry;
            let _e344 = entry[3u];
            screenShift = (((_e335.xy / vec2(_e338)) - (_e341.xy / vec2(_e344))) * 0.5f);
            let _e350 = screenShift[1u];
            screenShift[1u] = -(_e350);
            let _e353 = screenShift;
            let _e354 = uv_1;
            uv_1 = (_e354 + _e353);
        }
    }
    let _e356 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e356));
    let _e361 = uv_1;
    let _e362 = size;
    let _e365 = limit;
    let _e367 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e361, (vec2(0.5f) / _e362), _e365));
    c_2 = _e367.xyz;
    let _e369 = (*roughness);
    let _e370 = (*roughness);
    let _e374 = size[1u];
    blurTexels = (((_e369 * _e370) * 0.02f) * _e374);
    let _e376 = blurTexels;
    if (_e376 >= 1f) {
        let _e378 = blurTexels;
        let _e379 = size;
        step_ = (vec2(_e378) / _e379);
        let _e382 = uv_1;
        let _e384 = step_[0u];
        let _e386 = step_[1u];
        let _e389 = size;
        let _e392 = limit;
        let _e394 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e382 + vec2<f32>(_e384, _e386)), (vec2(0.5f) / _e389), _e392));
        let _e396 = c_2;
        c_2 = (_e396 + _e394.xyz);
        let _e398 = uv_1;
        let _e400 = step_[0u];
        let _e403 = step_[1u];
        let _e406 = size;
        let _e409 = limit;
        let _e411 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e398 + vec2<f32>(-(_e400), _e403)), (vec2(0.5f) / _e406), _e409));
        let _e413 = c_2;
        c_2 = (_e413 + _e411.xyz);
        let _e415 = uv_1;
        let _e417 = step_[0u];
        let _e419 = step_[1u];
        let _e423 = size;
        let _e426 = limit;
        let _e428 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e415 + vec2<f32>(_e417, -(_e419))), (vec2(0.5f) / _e423), _e426));
        let _e430 = c_2;
        c_2 = (_e430 + _e428.xyz);
        let _e432 = uv_1;
        let _e433 = step_;
        let _e435 = size;
        let _e438 = limit;
        let _e440 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e432 - _e433), (vec2(0.5f) / _e435), _e438));
        let _e442 = c_2;
        c_2 = (_e442 + _e440.xyz);
        let _e444 = c_2;
        c_2 = (_e444 * 0.2f);
    }
    let _e447 = surfaceMode[1u];
    if (_e447 > 0.5f) {
        let _e449 = c_2;
        local_1 = _e449;
    } else {
        let _e450 = c_2;
        param = _e450;
        let _e451 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e451;
    }
    let _e452 = local_1;
    return _e452;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e277 = unnamed.sun;
    let _e280 = unnamed.sun;
    if (dot(_e277.xyz, _e280.xyz) > 0.00000000000000000001f) {
        let _e284 = (*light);
        local_2 = (0.74f * (1f - pow(_e284, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e288 = local_2;
    away = _e288;
    let _e290 = unnamed.fog;
    let _e292 = away;
    return mix(_e290.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e292));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_1: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e283 = unnamed.fog[3u];
    if (_e283 <= 0f) {
        let _e285 = (*c_3);
        return _e285;
    }
    let _e286 = world_1;
    let _e288 = unnamed.camera;
    path = (_e286 - _e288.xyz);
    let _e291 = path;
    dist = length(_e291);
    let _e293 = path;
    let _e294 = dist;
    let _e299 = unnamed.sun;
    light_1 = max(0f, dot((_e293 / vec3(max(_e294, 0.001f))), _e299.xyz));
    let _e305 = unnamed.fog[3u];
    let _e307 = dist;
    let _e312 = world_1[1u];
    air = (1f - exp(((-(_e305) * max(0f, (_e307 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e312 * 0.05f)), 0f, 1f))))));
    let _e321 = light_1;
    param_1 = _e321;
    let _e322 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e322;
    let _e323 = light_1;
    let _e326 = light_1;
    let _e331 = airColor;
    airColor = (_e331 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e323, 38f)) + (0.29f * pow(_e326, 7f)))));
    let _e333 = (*c_3);
    let _e334 = airColor;
    param_2 = _e334;
    let _e335 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e336 = air;
    return mix(_e333, _e335, vec3(_e336));
}

fn debugDraw_u0028_() -> i32 {
    let _e274 = mapRegion_1[3u];
    return (i32(_e274) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e287 = (*view);
    if (_e287 == 1i) {
        let _e289 = (*base);
        param_3 = _e289;
        let _e290 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e290;
    } else {
        let _e291 = (*view);
        if (_e291 == 2i) {
            let _e293 = (*n_1);
            c_4 = clamp(((_e293 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e300 = (*view);
            if (_e300 == 3i) {
                let _e302 = (*roughness_1);
                c_4 = vec3(_e302);
            } else {
                let _e304 = (*view);
                if (_e304 == 4i) {
                    let _e306 = world_1;
                    let _e308 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e306, _e308.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e317 = (*view);
                    if (_e317 == 5i) {
                        let _e319 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e319 + 1i)) * 10368889u) & 16777215u);
                        let _e324 = id;
                        let _e328 = id;
                        let _e333 = id;
                        c_4 = (vec3<f32>(f32((_e324 >> u32(16i))), f32(((_e328 >> u32(8i)) & 255u)), f32((_e333 & 255u))) / vec3(255f));
                    } else {
                        let _e339 = (*view);
                        if (_e339 == 6i) {
                            let _e341 = (*direct);
                            param_4 = _e341;
                            let _e342 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e342;
                        } else {
                            let _e343 = (*view);
                            if (_e343 == 7i) {
                                let _e345 = (*indirect);
                                param_5 = _e345;
                                let _e346 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e346;
                            } else {
                                let _e347 = (*view);
                                if (_e347 == 8i) {
                                    let _e349 = (*reflection);
                                    param_6 = _e349;
                                    let _e350 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e350;
                                } else {
                                    let _e351 = (*view);
                                    if (_e351 == 9i) {
                                        let _e353 = (*shadow);
                                        c_4 = vec3(_e353);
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
    let _e355 = c_4;
    return vec4<f32>(_e355.x, _e355.y, _e355.z, 1f);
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

    let _e287 = unnamed_1.weatherData[1i][3u];
    count = i32(_e287);
    let _e291 = unnamed_1.weatherData[2i];
    let _e296 = unnamed_1.weatherData[3i][3u];
    slant = (_e291.xy / vec2(max(_e296, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e300 = i;
        if (_e300 < 8i) {
            let _e302 = i;
            let _e303 = count;
            if (_e302 >= _e303) {
                break;
            }
            let _e305 = i;
            let _e310 = unnamed_1.weatherData[(4i + (2i * _e305))];
            lo = _e310.xyz;
            let _e312 = i;
            let _e317 = unnamed_1.weatherData[(5i + (2i * _e312))];
            hi = _e317.xyz;
            let _e320 = lo[1u];
            let _e322 = (*p)[1u];
            h = (_e320 - _e322);
            let _e324 = h;
            if (_e324 < 0f) {
                continue;
            }
            let _e326 = (*p);
            let _e328 = slant;
            let _e329 = h;
            q = (_e326.xz - (_e328 * _e329));
            let _e333 = q[0u];
            let _e335 = lo[0u];
            let _e338 = hi[0u];
            let _e340 = q[0u];
            let _e344 = q[1u];
            let _e346 = lo[2u];
            let _e349 = hi[2u];
            let _e351 = q[1u];
            inside = min(min((_e333 - _e335), (_e338 - _e340)), min((_e344 - _e346), (_e349 - _e351)));
            let _e355 = h;
            edge = (0.08f + (0.03f * _e355));
            let _e358 = cover;
            let _e359 = edge;
            let _e361 = edge;
            let _e362 = inside;
            cover = max(_e358, smoothstep(-(_e359), _e361, _e362));
            continue;
        } else {
            break;
        }
        continuing {
            let _e365 = i;
            i = (_e365 + 1i);
        }
    }
    let _e367 = cover;
    return _e367;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e283 = unnamed_1.weatherData[1i][2u];
    flash = _e283;
    let _e284 = flash;
    if (NO_WEATHER || (_e284 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e287 = world_1;
    param_7 = _e287;
    let _e288 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e288));
    let _e291 = flash;
    let _e292 = open;
    let _e296 = unnamed_1.weatherData[3i];
    let _e299 = (*base_1);
    let _e301 = (*metallic);
    let _e304 = (*ao);
    let _e307 = (*n_2)[1u];
    return (((((_e296.xyz * (_e291 * _e292)) * _e299) * (1f - _e301)) * _e304) * (0.35f + (0.65f * max(_e307, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e275 = (*uv_2);
    let _e276 = (*pitch);
    let _e281 = (*pitch);
    return ((vec2(1f) + (_e275 * (_e276 - 2f))) / vec2(_e281));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2611_: bool;

    let _e275 = (*ray_1);
    a = abs(_e275);
    let _e278 = a[0u];
    let _e280 = a[1u];
    let _e281 = (_e278 >= _e280);
    phi_2611_ = _e281;
    if _e281 {
        let _e283 = a[0u];
        let _e285 = a[2u];
        phi_2611_ = (_e283 >= _e285);
    }
    let _e288 = phi_2611_;
    if _e288 {
        let _e290 = (*ray_1)[0u];
        return select(1i, 0i, (_e290 >= 0f));
    }
    let _e294 = a[1u];
    let _e296 = a[2u];
    if (_e294 >= _e296) {
        let _e299 = (*ray_1)[1u];
        return select(3i, 2i, (_e299 >= 0f));
    }
    let _e303 = (*ray_1)[2u];
    return select(5i, 4i, (_e303 >= 0f));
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

    let _e283 = (*d_1);
    param_8 = _e283;
    let _e284 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e284;
    let _e285 = face;
    if (_e285 < 2i) {
        let _e287 = face;
        if (_e287 == 0i) {
            let _e290 = (*d_1)[2u];
            local_3 = -(_e290);
        } else {
            let _e293 = (*d_1)[2u];
            local_3 = _e293;
        }
        let _e294 = local_3;
        let _e296 = (*d_1)[1u];
        let _e300 = (*d_1)[0u];
        st = (vec2<f32>(_e294, -(_e296)) / vec2(abs(_e300)));
    } else {
        let _e304 = face;
        if (_e304 < 4i) {
            let _e307 = (*d_1)[0u];
            let _e308 = face;
            if (_e308 == 2i) {
                let _e311 = (*d_1)[2u];
                local_4 = _e311;
            } else {
                let _e313 = (*d_1)[2u];
                local_4 = -(_e313);
            }
            let _e315 = local_4;
            let _e318 = (*d_1)[1u];
            st = (vec2<f32>(_e307, _e315) / vec2(abs(_e318)));
        } else {
            let _e322 = face;
            if (_e322 == 4i) {
                let _e325 = (*d_1)[0u];
                local_5 = _e325;
            } else {
                let _e327 = (*d_1)[0u];
                local_5 = -(_e327);
            }
            let _e329 = local_5;
            let _e331 = (*d_1)[1u];
            let _e335 = (*d_1)[2u];
            st = (vec2<f32>(_e329, -(_e331)) / vec2(abs(_e335)));
        }
    }
    let _e339 = face;
    let _e342 = st;
    param_9 = ((_e342 * 0.5f) + vec2(0.5f));
    let _e346 = (*pitch_1);
    param_10 = _e346;
    let _e347 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e339), 0f) + _e347);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e282 = unnamed_1.localLights[0i][2u];
    c_5 = _e282;
    let _e286 = unnamed_1.localLights[0i][3u];
    s = _e286;
    let _e287 = c_5;
    let _e289 = (*direction)[0u];
    let _e291 = s;
    let _e293 = (*direction)[2u];
    let _e297 = (*direction)[1u];
    let _e298 = s;
    let _e300 = (*direction)[0u];
    let _e302 = c_5;
    let _e304 = (*direction)[2u];
    param_11 = vec3<f32>(((_e287 * _e289) - (_e291 * _e293)), _e297, ((_e298 * _e300) + (_e302 * _e304)));
    let _e308 = (*pitch_2);
    param_12 = _e308;
    let _e309 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e309;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e276 = (*face_1);
    let _e277 = (*layer);
    let _e282 = (*grid);
    let _e284 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e276 + vec2<f32>(0f, (6f + (8f * _e277)))) / _e282), 0f);
    return _e284.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e280 = (*roughness_2);
    row = (_e280 * 5f);
    let _e282 = (*face_2);
    let _e283 = row;
    let _e285 = (*layer_1);
    lo_1 = (_e282 + vec2<f32>(0f, (floor(_e283) + (8f * _e285))));
    let _e290 = (*face_2);
    let _e291 = row;
    let _e293 = (*layer_1);
    hi_1 = (_e290 + vec2<f32>(0f, (ceil(_e291) + (8f * _e293))));
    let _e298 = lo_1;
    let _e299 = (*grid_1);
    let _e301 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e298 / _e299), 0f);
    let _e303 = hi_1;
    let _e304 = (*grid_1);
    let _e306 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e303 / _e304), 0f);
    let _e308 = row;
    return mix(_e301.xyz, _e306.xyz, vec3(fract(_e308)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e283 = (*i_1);
    let _e288 = unnamed_1.reflectionData[(4i + (2i * _e283))];
    center = _e288.xyz;
    let _e290 = (*i_1);
    let _e295 = unnamed_1.reflectionData[(5i + (2i * _e290))];
    extents = _e295.xyz;
    let _e297 = center;
    let _e298 = extents;
    let _e300 = (*p_1);
    low = ((_e297 - _e298) - _e300);
    let _e302 = center;
    let _e303 = extents;
    let _e305 = (*p_1);
    high = ((_e302 + _e303) - _e305);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e307 = axis;
        if (_e307 < 3i) {
            let _e309 = axis;
            let _e311 = (*r)[_e309];
            if (abs(_e311) >= 0.000001f) {
                let _e314 = t;
                let _e315 = axis;
                let _e317 = low[_e315];
                let _e318 = axis;
                let _e320 = (*r)[_e318];
                let _e322 = axis;
                let _e324 = high[_e322];
                let _e325 = axis;
                let _e327 = (*r)[_e325];
                t = min(_e314, max((_e317 / _e320), (_e324 / _e327)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e331 = axis;
            axis = (_e331 + 1i);
        }
    }
    let _e333 = t;
    if (_e333 < 100000000000000000000000000000f) {
        let _e335 = (*p_1);
        let _e336 = (*r);
        let _e337 = t;
        let _e341 = center;
        local_6 = ((_e335 + (_e336 * max(_e337, 0f))) - _e341);
    } else {
        let _e343 = (*r);
        local_6 = _e343;
    }
    let _e344 = local_6;
    return _e344;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e280 = (*i_2);
    let _e285 = unnamed_1.reflectionData[(4i + (2i * _e280))];
    shape = _e285;
    let _e286 = (*i_2);
    let _e291 = unnamed_1.reflectionData[(5i + (2i * _e286))];
    size_1 = _e291;
    let _e292 = size_1;
    let _e294 = (*p_2);
    let _e295 = shape;
    inside_1 = (_e292.xyz - abs((_e294 - _e295.xyz)));
    let _e301 = inside_1[0u];
    let _e303 = inside_1[1u];
    let _e305 = inside_1[2u];
    margin = min(_e301, min(_e303, _e305));
    let _e308 = margin;
    if (_e308 <= 0f) {
        return 0f;
    }
    let _e311 = shape[3u];
    if (_e311 > 0f) {
        let _e313 = margin;
        let _e315 = shape[3u];
        local_7 = min((_e313 / _e315), 1f);
    } else {
        local_7 = 1f;
    }
    let _e318 = local_7;
    return _e318;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e277 = unnamed_1.bakedLight[0i];
    let _e280 = (*x);
    let _e281 = (*y);
    let _e284 = textureLoad(environmentMapTexture, (vec2<i32>(_e277.xy) + vec2<i32>(_e280, _e281)), 0i);
    return _e284;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_3: vec2<f32>;

    let _e276 = (*d_2);
    a_1 = abs(_e276);
    let _e278 = (*d_2);
    let _e281 = a_1[0u];
    let _e283 = a_1[1u];
    let _e286 = a_1[2u];
    p_3 = (_e278.xy / vec2(((_e281 + _e283) + _e286)));
    let _e291 = (*d_2)[2u];
    if (_e291 < 0f) {
        let _e293 = p_3;
        let _e299 = p_3[0u];
        let _e303 = p_3[1u];
        p_3 = ((vec2(1f) - abs(_e293.yx)) * vec2<f32>(select(-1f, 1f, (_e299 >= 0f)), select(-1f, 1f, (_e303 >= 0f))));
    }
    let _e308 = p_3;
    return ((_e308 * 0.5f) + vec2(0.5f));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e277 = (*v_1);
    let _e278 = (*v_1);
    length2_ = dot(_e277, _e278);
    let _e280 = length2_;
    if (_e280 > 0.00000000000000000001f) {
        let _e282 = (*v_1);
        let _e283 = length2_;
        local_8 = (_e282 * inverseSqrt(_e283));
    } else {
        let _e286 = (*fallback);
        local_8 = _e286;
    }
    let _e287 = local_8;
    return _e287;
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

    let _e321 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e321.xyz);
    let _e325 = count_1[0u];
    if (_e325 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e329 = unnamed_1.bakedLight[2i];
    spacing = _e329.xyz;
    let _e331 = count_1;
    last = vec3<f32>((_e331 - vec3(1i)));
    let _e335 = world_1;
    let _e338 = unnamed_1.bakedLight[1i];
    let _e341 = spacing;
    cell = ((_e335 - _e338.xyz) / _e341);
    let _e343 = cell;
    let _e345 = cell;
    let _e346 = last;
    beyond = max(max(-(_e343), (_e345 - _e346)), vec3<f32>(0f, 0f, 0f));
    let _e351 = beyond[0u];
    let _e353 = beyond[1u];
    let _e355 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e351, max(_e353, _e355)))), 1f);
    let _e361 = inside_2;
    if (_e361 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e364 = spacing[0u];
    let _e366 = spacing[1u];
    let _e368 = spacing[2u];
    nearest = min(_e364, min(_e366, _e368));
    let _e371 = world_1;
    let _e372 = (*n_3);
    let _e374 = (*v_2);
    let _e378 = nearest;
    from_ = (_e371 + ((((_e372 * 0.6f) + (_e374 * 0.4f)) * 0.25f) * _e378));
    let _e381 = cell;
    let _e383 = last;
    low_1 = vec3<i32>(clamp(floor(_e381), vec3<f32>(0f, 0f, 0f), _e383));
    let _e386 = cell;
    let _e387 = low_1;
    part = clamp((_e386 - vec3<f32>(_e387)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e394 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e394) / 8i);
    let _e397 = (*n_3);
    across = vec4<f32>(1f, _e397.x, _e397.y, _e397.z);
    light_2 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e402 = i_3;
        if (_e402 < 8i) {
            let _e404 = i_3;
            let _e406 = i_3;
            let _e410 = i_3;
            corner = vec3<i32>((_e404 & 1i), ((_e406 >> u32(1i)) & 1i), (_e410 >> u32(2i)));
            let _e414 = part;
            let _e417 = part;
            let _e418 = corner;
            share = mix((vec3(1f) - _e414), _e417, vec3<f32>(_e418));
            let _e422 = share[0u];
            let _e424 = share[1u];
            let _e427 = share[2u];
            weight = ((_e422 * _e424) * _e427);
            let _e429 = weight;
            if (_e429 < 0.0001f) {
                continue;
            }
            let _e431 = low_1;
            let _e432 = corner;
            let _e434 = count_1;
            at = min((_e431 + _e432), (_e434 - vec3(1i)));
            let _e439 = at[2u];
            let _e441 = count_1[1u];
            let _e444 = at[1u];
            let _e447 = count_1[0u];
            let _e450 = at[0u];
            index = ((((_e439 * _e441) + _e444) * _e447) + _e450);
            let _e452 = index;
            let _e453 = columns;
            x_1 = ((_e452 - (i32(floor((f32(_e452) / f32(_e453)))) * _e453)) * 8i);
            let _e465 = unnamed_1.bakedLight[1i][3u];
            let _e467 = index;
            let _e468 = columns;
            y_1 = (i32(_e465) + ((_e467 / _e468) * 9i));
            let _e474 = unnamed_1.bakedLight[1i];
            let _e476 = at;
            let _e478 = spacing;
            probe = (_e474.xyz + (vec3<f32>(_e476) * _e478));
            let _e481 = probe;
            let _e482 = world_1;
            param_13 = (_e481 - _e482);
            let _e484 = (*n_3);
            param_14 = _e484;
            let _e485 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_13), (&param_14));
            let _e486 = (*n_3);
            facing = ((0.5f * dot(_e485, _e486)) + 0.5f);
            let _e490 = facing;
            let _e491 = facing;
            let _e494 = weight;
            weight = (_e494 * ((_e490 * _e491) + 0.05f));
            let _e496 = from_;
            let _e497 = probe;
            away_1 = (_e496 - _e497);
            let _e499 = away_1;
            range = length(_e499);
            let _e501 = x_1;
            let _e503 = y_1;
            let _e509 = away_1;
            param_15 = _e509;
            let _e510 = (*n_3);
            param_16 = _e510;
            let _e511 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_15), (&param_16));
            param_17 = _e511;
            let _e512 = octahedral_u0028_vf3_u003b((&param_17));
            tile = ((vec2<f32>(f32(_e501), f32((_e503 + 1i))) + vec2(1f)) + (_e512 * 6f));
            let _e517 = unnamed_1.bakedLight[0i];
            let _e519 = tile;
            let _e521 = textureDimensions(environmentMapTexture, 0i);
            let _e525 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e517.xy + _e519) / vec2<f32>(vec2<i32>(_e521))), 0f);
            moments = _e525.xy;
            let _e527 = range;
            let _e529 = moments[0u];
            if (_e527 > _e529) {
                let _e532 = moments[1u];
                let _e534 = moments[0u];
                let _e536 = moments[0u];
                variance = abs((_e532 - (_e534 * _e536)));
                let _e540 = range;
                let _e542 = moments[0u];
                past = (_e540 - _e542);
                let _e544 = variance;
                let _e545 = variance;
                let _e546 = past;
                let _e547 = past;
                seen = (_e544 / max((_e545 + (_e546 * _e547)), 0.00000001f));
                let _e552 = seen;
                let _e553 = seen;
                let _e555 = seen;
                let _e558 = weight;
                weight = (_e558 * max(((_e552 * _e553) * _e555), 0.0001f));
            }
            let _e560 = x_1;
            param_18 = (_e560 + 3i);
            let _e562 = y_1;
            param_19 = _e562;
            let _e563 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_18), (&param_19));
            if (_e563.x < 0.5f) {
                let _e566 = weight;
                weight = (_e566 * 0.001f);
            }
            let _e568 = weight;
            let _e569 = x_1;
            param_20 = _e569;
            let _e570 = y_1;
            param_21 = _e570;
            let _e571 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_20), (&param_21));
            let _e572 = across;
            let _e574 = x_1;
            param_22 = (_e574 + 1i);
            let _e576 = y_1;
            param_23 = _e576;
            let _e577 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_22), (&param_23));
            let _e578 = across;
            let _e580 = x_1;
            param_24 = (_e580 + 2i);
            let _e582 = y_1;
            param_25 = _e582;
            let _e583 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_24), (&param_25));
            let _e584 = across;
            let _e589 = light_2;
            light_2 = (_e589 + (max(vec3<f32>(dot(_e571, _e572), dot(_e577, _e578), dot(_e583, _e584)), vec3<f32>(0f, 0f, 0f)) * _e568));
            let _e591 = weight;
            let _e592 = total;
            total = (_e592 + _e591);
            continue;
        } else {
            break;
        }
        continuing {
            let _e594 = i_3;
            i_3 = (_e594 + 1i);
        }
    }
    let _e596 = light_2;
    let _e597 = total;
    let _e600 = (_e596 / vec3(max(_e597, 0.000000000001f)));
    let _e601 = inside_2;
    return vec4<f32>(_e600.x, _e600.y, _e600.z, _e601);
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

    let _e287 = lightmapCoord_1[2u];
    chart = i32((_e287 + 0.5f));
    let _e293 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e293);
    let _e295 = chart;
    let _e296 = width;
    let _e307 = unnamed_1.bakedLight[2i][3u];
    let _e309 = chart;
    let _e310 = width;
    param_26 = (_e295 - (i32(floor((f32(_e295) / f32(_e296)))) * _e296));
    param_27 = (i32(_e307) + (_e309 / _e310));
    let _e313 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_26), (&param_27));
    place = _e313;
    let _e316 = unnamed_1.bakedLight[0i];
    let _e318 = place;
    let _e323 = lightmapCoord_1;
    let _e326 = place;
    at_1 = (((_e316.xy + _e318.xy) + vec2(0.5f)) + (clamp(_e323.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e326.zw - vec2(1f))));
    let _e332 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e332));
    let _e335 = at_1;
    let _e336 = size_2;
    let _e338 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e335 / _e336), 0f);
    light_3 = _e338.xyz;
    let _e340 = at_1;
    let _e344 = unnamed_1.bakedLight[0i][3u];
    let _e347 = size_2;
    let _e349 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e340 + vec2<f32>(0f, _e344)) / _e347), 0f);
    from_1 = _e349.xyz;
    let _e351 = from_1;
    let _e352 = surfaceNormal_1;
    param_28 = _e352;
    let _e353 = (*n_4);
    param_29 = _e353;
    let _e354 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_28), (&param_29));
    flatLight = (1f + max(dot(_e351, _e354), 0f));
    let _e358 = light_3;
    let _e359 = from_1;
    let _e360 = (*n_4);
    let _e363 = flatLight;
    return (_e358 * clamp(((1f + dot(_e359, _e360)) / _e363), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var phi_4780_: bool;

    phi_4780_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e283 = unnamed_1.bakedLight[0i][2u];
        phi_4780_ = (_e283 < 0.5f);
    }
    let _e286 = phi_4780_;
    if _e286 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e289 = unnamed_1.skyLight[1i];
    let _e290 = _e289.xyz;
    let _e296 = lightmapCoord_1[2u];
    if (_e296 > -0.5f) {
        let _e298 = (*n_5);
        param_30 = _e298;
        let _e299 = lightmapLight_u0028_vf3_u003b((&param_30));
        local_9 = vec4<f32>(_e299.x, _e299.y, _e299.z, 1f);
    } else {
        let _e304 = (*n_5);
        param_31 = _e304;
        let _e305 = (*v_3);
        param_32 = _e305;
        let _e306 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_31), (&param_32));
        local_9 = _e306;
    }
    let _e307 = local_9;
    return (vec4<f32>(_e290.x, _e290.y, _e290.z, 1f) * _e307);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4262_: bool;

    phi_4262_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e277 = unnamed_1.reflectionData[3i][0u];
        phi_4262_ = (_e277 < 0.5f);
    }
    let _e280 = phi_4262_;
    if _e280 {
        return 1f;
    }
    let _e281 = gl_FragCoord_1;
    let _e284 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e281.xy), 0i);
    return _e284.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e275 = (*ndc_1);
    uv_3 = ((_e275.xy * 0.5f) + vec2(0.5f));
    let _e281 = uv_3[1u];
    uv_3[1u] = (1f - _e281);
    let _e284 = uv_3;
    return _e284;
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
    var phi_3665_: bool;
    var phi_3672_: bool;
    var phi_3680_: bool;
    var phi_3687_: bool;
    var phi_3792_: bool;
    var phi_3813_: bool;

    let _e328 = unnamed_1.reflectionData[0i];
    settings = _e328;
    let _e331 = unnamed_1.reflectionData[1i];
    history = _e331;
    phi_3665_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e336 = unnamed_1.reflectionData[3i][1u];
        phi_3665_ = (_e336 < 0.5f);
    }
    let _e339 = phi_3665_;
    phi_3672_ = _e339;
    if !(_e339) {
        let _e342 = history[2u];
        phi_3672_ = (_e342 < 0.5f);
    }
    let _e345 = phi_3672_;
    phi_3680_ = _e345;
    if !(_e345) {
        let _e347 = (*roughness_3);
        let _e349 = history[0u];
        phi_3680_ = (_e347 >= _e349);
    }
    let _e352 = phi_3680_;
    phi_3687_ = _e352;
    if !(_e352) {
        let _e355 = settings[0u];
        phi_3687_ = (_e355 <= 0f);
    }
    let _e358 = phi_3687_;
    if _e358 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e359 = (*v_4);
    let _e361 = (*n_6);
    r_1 = reflect(-(_e359), _e361);
    let _e364 = settings[1u];
    reach_1 = _e364;
    let _e366 = settings[3u];
    thickness = _e366;
    let _e368 = settings[2u];
    steps = i32(_e368);
    let _e371 = unnamed.camera;
    let _e373 = world_1;
    eyeDistance = distance(_e371.xyz, _e373);
    let _e375 = world_1;
    let _e376 = (*n_6);
    let _e377 = eyeDistance;
    start = (_e375 + (_e376 * max(0.01f, (0.002f * _e377))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e382 = k;
        if (_e382 <= 64i) {
            let _e384 = k;
            let _e385 = steps;
            if (_e384 > _e385) {
                break;
            }
            let _e387 = k;
            let _e389 = steps;
            f = (f32(_e387) / f32(_e389));
            let _e392 = reach_1;
            let _e393 = f;
            let _e395 = f;
            t_1 = ((_e392 * _e393) * _e395);
            let _e397 = start;
            let _e398 = r_1;
            let _e399 = t_1;
            q_1 = (_e397 + (_e398 * _e399));
            let _e404 = unnamed_1.reflectionMatrices[0i];
            let _e405 = q_1;
            clip = (_e404 * vec4<f32>(_e405.x, _e405.y, _e405.z, 1f));
            let _e412 = clip[3u];
            if (_e412 <= 0f) {
                break;
            }
            let _e414 = clip;
            let _e417 = clip[3u];
            ndc_2 = (_e414.xyz / vec3(_e417));
            let _e420 = ndc_2;
            let _e424 = any((abs(_e420.xy) > vec2<f32>(1f, 1f)));
            phi_3792_ = _e424;
            if !(_e424) {
                let _e427 = ndc_2[2u];
                phi_3792_ = (_e427 > 1f);
            }
            let _e430 = phi_3792_;
            if _e430 {
                break;
            }
            let _e431 = ndc_2;
            param_33 = _e431;
            let _e432 = historyUV_u0028_vf3_u003b((&param_33));
            let _e433 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e432, 0f);
            d_3 = _e433.x;
            let _e435 = d_3;
            let _e436 = (_e435 < 0.9999998f);
            phi_3813_ = _e436;
            if _e436 {
                let _e437 = d_3;
                let _e439 = ndc_2[2u];
                phi_3813_ = (_e437 < _e439);
            }
            let _e442 = phi_3813_;
            if _e442 {
                let _e445 = unnamed_1.reflectionMatrices[1i];
                let _e446 = ndc_2;
                let _e447 = _e446.xy;
                let _e448 = d_3;
                h_1 = (_e445 * vec4<f32>(_e447.x, _e447.y, _e448, 1f));
                let _e454 = unnamed.camera;
                let _e456 = q_1;
                let _e459 = unnamed.camera;
                let _e461 = h_1;
                let _e464 = h_1[3u];
                gap_1 = (distance(_e454.xyz, _e456) - distance(_e459.xyz, (_e461.xyz / vec3(_e464))));
                let _e469 = gap_1;
                let _e470 = thickness;
                let _e471 = t_1;
                let _e472 = last_1;
                if (_e469 < (_e470 + (_e471 - _e472))) {
                    let _e476 = t_1;
                    found = _e476;
                    break;
                }
            }
            let _e477 = t_1;
            last_1 = _e477;
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = k;
            k = (_e478 + 1i);
        }
    }
    let _e480 = found;
    if (_e480 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e482 = last_1;
    lo_2 = _e482;
    let _e483 = found;
    hi_2 = _e483;
    k_1 = 0i;
    loop {
        let _e484 = k_1;
        if (_e484 < 6i) {
            let _e486 = lo_2;
            let _e487 = hi_2;
            mid = (0.5f * (_e486 + _e487));
            let _e492 = unnamed_1.reflectionMatrices[0i];
            let _e493 = start;
            let _e494 = r_1;
            let _e495 = mid;
            let _e497 = (_e493 + (_e494 * _e495));
            clip_1 = (_e492 * vec4<f32>(_e497.x, _e497.y, _e497.z, 1f));
            let _e503 = clip_1;
            let _e506 = clip_1[3u];
            ndc_3 = (_e503.xyz / vec3(_e506));
            let _e509 = ndc_3;
            param_34 = _e509;
            let _e510 = historyUV_u0028_vf3_u003b((&param_34));
            let _e511 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e510, 0f);
            d_4 = _e511.x;
            let _e513 = d_4;
            let _e515 = ndc_3[2u];
            if (_e513 < _e515) {
                let _e517 = mid;
                hi_2 = _e517;
            } else {
                let _e518 = mid;
                lo_2 = _e518;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e519 = k_1;
            k_1 = (_e519 + 1i);
        }
    }
    let _e523 = unnamed_1.reflectionMatrices[0i];
    let _e524 = start;
    let _e525 = r_1;
    let _e526 = hi_2;
    let _e528 = (_e524 + (_e525 * _e526));
    clip_2 = (_e523 * vec4<f32>(_e528.x, _e528.y, _e528.z, 1f));
    let _e534 = clip_2;
    let _e537 = clip_2[3u];
    ndc_4 = (_e534.xyz / vec3(_e537));
    let _e540 = ndc_4;
    param_35 = _e540;
    let _e541 = historyUV_u0028_vf3_u003b((&param_35));
    uv_4 = _e541;
    let _e542 = uv_4;
    let _e543 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e542, 0f);
    d_5 = _e543.x;
    let _e545 = d_5;
    if (_e545 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e549 = unnamed_1.reflectionMatrices[1i];
    let _e550 = ndc_4;
    let _e551 = _e550.xy;
    let _e552 = d_5;
    h_2 = (_e549 * vec4<f32>(_e551.x, _e551.y, _e552, 1f));
    let _e557 = h_2;
    let _e560 = h_2[3u];
    hit_1 = (_e557.xyz / vec3(_e560));
    let _e565 = unnamed_1.reflectionMatrices[2i];
    let _e566 = hit_1;
    before = (_e565 * vec4<f32>(_e566.x, _e566.y, _e566.z, 1f));
    let _e573 = before[3u];
    if (_e573 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e575 = before;
    let _e578 = before[3u];
    previous = (_e575.xyz / vec3(_e578));
    let _e581 = previous;
    if any((abs(_e581.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e586 = previous;
    param_36 = _e586;
    let _e587 = historyUV_u0028_vf3_u003b((&param_36));
    back = _e587;
    let _e588 = back;
    let _e589 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e588, 0f);
    pd = _e589.x;
    let _e591 = pd;
    if (_e591 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e595 = unnamed_1.reflectionMatrices[3i];
    let _e596 = previous;
    let _e597 = _e596.xy;
    let _e598 = pd;
    ph = (_e595 * vec4<f32>(_e597.x, _e597.y, _e598, 1f));
    let _e603 = thickness;
    let _e606 = unnamed.camera;
    let _e608 = hit_1;
    tolerance = max((0.5f * _e603), (0.02f * distance(_e606.xyz, _e608)));
    let _e612 = ph;
    let _e615 = ph[3u];
    let _e618 = hit_1;
    let _e620 = tolerance;
    if (distance((_e612.xyz / vec3(_e615)), _e618) > _e620) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e622 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e622));
    let _e625 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e625));
    let _e630 = back;
    let _e631 = size_3;
    let _e634 = limit_1;
    let _e636 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e630, (vec2(0.5f) / _e631), _e634), 0f);
    c_6 = _e636.xyz;
    let _e638 = (*roughness_3);
    let _e639 = (*roughness_3);
    let _e641 = hi_2;
    let _e644 = unnamed.camera;
    let _e646 = hit_1;
    spread = min((((_e638 * _e639) * _e641) / max(distance(_e644.xyz, _e646), 0.1f)), 0.05f);
    let _e651 = spread;
    let _e653 = size_3[1u];
    if ((_e651 * _e653) >= 1f) {
        let _e656 = spread;
        let _e658 = size_3[1u];
        let _e661 = size_3[0u];
        let _e663 = spread;
        o = vec2<f32>(((_e656 * _e658) / _e661), _e663);
        let _e665 = back;
        let _e666 = o;
        let _e668 = size_3;
        let _e671 = limit_1;
        let _e673 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e665 + _e666), (vec2(0.5f) / _e668), _e671), 0f);
        let _e675 = c_6;
        c_6 = (_e675 + _e673.xyz);
        let _e677 = back;
        let _e678 = o;
        let _e680 = size_3;
        let _e683 = limit_1;
        let _e685 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e677 - _e678), (vec2(0.5f) / _e680), _e683), 0f);
        let _e687 = c_6;
        c_6 = (_e687 + _e685.xyz);
        let _e689 = back;
        let _e691 = o[0u];
        let _e693 = o[1u];
        let _e697 = size_3;
        let _e700 = limit_1;
        let _e702 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e689 + vec2<f32>(_e691, -(_e693))), (vec2(0.5f) / _e697), _e700), 0f);
        let _e704 = c_6;
        c_6 = (_e704 + _e702.xyz);
        let _e706 = back;
        let _e708 = o[0u];
        let _e711 = o[1u];
        let _e714 = size_3;
        let _e717 = limit_1;
        let _e719 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e706 + vec2<f32>(-(_e708), _e711)), (vec2(0.5f) / _e714), _e717), 0f);
        let _e721 = c_6;
        c_6 = (_e721 + _e719.xyz);
        let _e723 = c_6;
        c_6 = (_e723 * 0.2f);
    }
    let _e726 = surfaceMode[1u];
    if (_e726 < 0.5f) {
        let _e728 = c_6;
        param_37 = _e728;
        let _e729 = srgbToLinear_u0028_vf3_u003b((&param_37));
        c_6 = _e729;
    }
    let _e732 = unnamed.sun[3u];
    let _e734 = c_6;
    c_6 = (_e734 / vec3(max(_e732, 0.000001f)));
    let _e737 = uv_4;
    let _e738 = uv_4;
    let _e742 = back;
    let _e743 = back;
    edge_1 = min(min(_e737, (vec2(1f) - _e738)), min(_e742, (vec2(1f) - _e743)));
    let _e749 = edge_1[0u];
    let _e751 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e749, _e751));
    let _e754 = hi_2;
    let _e755 = reach_1;
    let _e759 = confidence;
    confidence = (_e759 * (1f - smoothstep(0.75f, 1f, (_e754 / _e755))));
    let _e762 = history[0u];
    let _e765 = history[0u];
    let _e766 = (*roughness_3);
    let _e769 = confidence;
    confidence = (_e769 * (1f - smoothstep((0.7f * _e762), _e765, _e766)));
    let _e771 = r_1;
    let _e772 = (*v_4);
    let _e776 = confidence;
    confidence = (_e776 * (1f - smoothstep(0.55f, 0.9f, dot(_e771, _e772))));
    let _e778 = c_6;
    let _e779 = max(_e778, vec3<f32>(0f, 0f, 0f));
    let _e780 = confidence;
    let _e782 = settings[0u];
    return vec4<f32>(_e779.x, _e779.y, _e779.z, (_e780 * _e782));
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

    let _e343 = unnamed_1.localLights[0i][1u];
    intensity = _e343;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e344 = (*n_7);
    param_38 = _e344;
    let _e345 = (*v_5);
    param_39 = _e345;
    let _e346 = (*roughness_4);
    param_40 = _e346;
    let _e347 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_38), (&param_39), (&param_40));
    traced = _e347;
    let _e348 = screenOcclusion_u0028_();
    let _e349 = (*ao_1);
    (*ao_1) = (_e349 * _e348);
    let _e351 = (*n_7);
    param_41 = _e351;
    let _e352 = (*v_5);
    param_42 = _e352;
    let _e353 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_41), (&param_42));
    baked = _e353;
    let _e354 = intensity;
    if (_e354 < 0f) {
        let _e356 = baked;
        let _e359 = baked[3u];
        let _e362 = (*base_2);
        let _e364 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e356.xyz, vec3(_e359)) * _e362) * (1f - _e364));
        let _e368 = traced[3u];
        if (_e368 > 0f) {
            let _e370 = (*n_7);
            let _e371 = (*v_5);
            nv = clamp(dot(_e370, _e371), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e374 = (*roughness_4);
            let _e375 = c0_;
            let _e377 = c1_;
            q_2 = ((_e375 * _e374) + _e377);
            let _e380 = q_2[0u];
            let _e382 = q_2[0u];
            let _e384 = nv;
            let _e389 = q_2[0u];
            let _e392 = q_2[1u];
            a004_ = ((min((_e380 * _e382), exp2((-9.28f * _e384))) * _e389) + _e392);
            let _e394 = a004_;
            let _e396 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e394) + _e396.zw);
            let _e399 = traced;
            let _e402 = traced[3u];
            let _e404 = (*base_2);
            let _e405 = (*metallic_1);
            let _e409 = ab[0u];
            let _e412 = ab[1u];
            let _e416 = (*ao_1);
            (*reflection_1) = (((_e399.xyz * _e402) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e404, vec3(_e405)) * _e409) + vec3(_e412))) * _e416);
        }
        let _e418 = ambient;
        let _e419 = (*ao_1);
        let _e421 = (*reflection_1);
        return ((_e418 * _e419) + _e421);
    }
    let _e426 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e426, 1f);
    let _e428 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e428));
    let _e431 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e431).x) / 6f);
    let _e439 = unnamed_1.bakedLight[3i][3u];
    if (_e439 > 0f) {
        let _e444 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e444;
        let _e445 = textureDimensions(environmentMapTexture, 0i);
        let _e448 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e445)) / vec2(_e448));
    }
    let _e451 = (*v_5);
    let _e453 = (*n_7);
    r_2 = reflect(-(_e451), _e453);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e458 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e458);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e460 = i_4;
        if (_e460 < 4i) {
            let _e462 = i_4;
            let _e463 = probes;
            let _e465 = rest;
            if ((_e462 >= _e463) || (_e465 <= 0f)) {
                break;
            }
            let _e468 = i_4;
            param_43 = _e468;
            let _e469 = world_1;
            param_44 = _e469;
            let _e470 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_43), (&param_44));
            let _e471 = rest;
            w = min(_e470, _e471);
            let _e473 = w;
            if (_e473 <= 0f) {
                continue;
            }
            let _e475 = w;
            let _e476 = i_4;
            let _e482 = unnamed_1.reflectionData[(5i + (2i * _e476))][3u];
            scale = (_e475 * _e482);
            let _e484 = scale;
            let _e485 = i_4;
            param_45 = _e485;
            let _e486 = world_1;
            param_46 = _e486;
            let _e487 = r_2;
            param_47 = _e487;
            let _e488 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_45), (&param_46), (&param_47));
            param_48 = _e488;
            let _e489 = pitch_3;
            param_49 = _e489;
            let _e490 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_48), (&param_49));
            let _e491 = i_4;
            param_50 = _e490;
            param_51 = f32((_e491 + 1i));
            let _e494 = (*roughness_4);
            param_52 = _e494;
            let _e495 = grid_2;
            param_53 = _e495;
            let _e496 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_50), (&param_51), (&param_52), (&param_53));
            let _e498 = prefiltered;
            prefiltered = (_e498 + (_e496 * _e484));
            let _e500 = scale;
            let _e501 = (*n_7);
            param_54 = _e501;
            let _e502 = pitch_3;
            param_55 = _e502;
            let _e503 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_54), (&param_55));
            let _e504 = i_4;
            param_56 = _e503;
            param_57 = f32((_e504 + 1i));
            let _e507 = grid_2;
            param_58 = _e507;
            let _e508 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_56), (&param_57), (&param_58));
            let _e510 = irradianceOverPi;
            irradianceOverPi = (_e510 + (_e508 * _e500));
            let _e512 = w;
            let _e513 = rest;
            rest = (_e513 - _e512);
            continue;
        } else {
            break;
        }
        continuing {
            let _e515 = i_4;
            i_4 = (_e515 + 1i);
        }
    }
    let _e517 = rest;
    if (_e517 > 0f) {
        let _e519 = rest;
        let _e520 = intensity;
        let _e522 = r_2;
        param_59 = _e522;
        let _e523 = pitch_3;
        param_60 = _e523;
        let _e524 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_59), (&param_60));
        param_61 = _e524;
        param_62 = 0f;
        let _e525 = (*roughness_4);
        param_63 = _e525;
        let _e526 = grid_2;
        param_64 = _e526;
        let _e527 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_61), (&param_62), (&param_63), (&param_64));
        let _e529 = prefiltered;
        prefiltered = (_e529 + (_e527 * (_e519 * _e520)));
        let _e531 = rest;
        let _e532 = intensity;
        let _e534 = (*n_7);
        param_65 = _e534;
        let _e535 = pitch_3;
        param_66 = _e535;
        let _e536 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_65), (&param_66));
        param_67 = _e536;
        param_68 = 0f;
        let _e537 = grid_2;
        param_69 = _e537;
        let _e538 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_67), (&param_68), (&param_69));
        let _e540 = irradianceOverPi;
        irradianceOverPi = (_e540 + (_e538 * (_e531 * _e532)));
    }
    let _e543 = baked[3u];
    if (_e543 > 0f) {
        let _e545 = baked;
        let _e548 = irradianceOverPi;
        dark = min(1f, (dot(_e545.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e548, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e553 = dark;
        let _e555 = baked[3u];
        let _e557 = prefiltered;
        prefiltered = (_e557 * mix(1f, _e553, _e555));
        let _e559 = irradianceOverPi;
        let _e560 = baked;
        let _e563 = baked[3u];
        irradianceOverPi = mix(_e559, _e560.xyz, vec3(_e563));
    }
    let _e566 = prefiltered;
    let _e567 = traced;
    let _e570 = traced[3u];
    prefiltered = mix(_e566, _e567.xyz, vec3(_e570));
    let _e573 = (*n_7);
    let _e574 = (*v_5);
    let _e577 = (*roughness_4);
    param_70 = vec2<f32>(clamp(dot(_e573, _e574), 0f, 1f), _e577);
    let _e579 = pitch_3;
    param_71 = _e579;
    let _e580 = innerTile_u0028_vf2_u003b_f1_u003b((&param_70), (&param_71));
    lut = _e580;
    let _e581 = lut;
    let _e583 = grid_2;
    let _e585 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e581 + vec2<f32>(0f, 7f)) / _e583), 0f);
    ab_1 = _e585.xy;
    let _e587 = (*base_2);
    let _e588 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e587, vec3(_e588));
    let _e591 = f0_;
    let _e593 = ab_1[0u];
    let _e596 = ab_1[1u];
    f_1 = ((_e591 * _e593) + vec3(_e596));
    let _e599 = (*ao_1);
    let _e600 = prefiltered;
    let _e602 = f_1;
    (*reflection_1) = ((_e600 * _e599) * _e602);
    let _e604 = (*reflection_1);
    let _e605 = (*ao_1);
    let _e606 = irradianceOverPi;
    let _e608 = (*base_2);
    let _e610 = (*metallic_1);
    let _e613 = f_1;
    return (_e604 + ((((_e606 * _e605) * _e608) * (1f - _e610)) * (vec3(1f) - _e613)));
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
    var phi_2768_: bool;
    var phi_2779_: bool;

    let _e304 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e304));
    let _e307 = size_4;
    tile_1 = (_e307 / vec2<f32>(6f, 4f));
    let _e309 = (*distanceToLight);
    let _e312 = tile_1[0u];
    footprint = ((2f * _e309) / _e312);
    let _e314 = (*spot);
    if _e314 {
        let _e315 = (*outerCos);
        let _e316 = (*outerCos);
        let _e321 = (*outerCos);
        let _e325 = footprint;
        footprint = (_e325 * min(1f, (sqrt(max(0f, (1f - (_e315 * _e316)))) / max(0.001f, _e321))));
    }
    let _e327 = surfaceNormal_1;
    param_72 = _e327;
    param_73 = vec3<f32>(0f, 1f, 0f);
    let _e328 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_72), (&param_73));
    normal = _e328;
    let _e329 = normal;
    let _e330 = (*l);
    nl = dot(_e329, _e330);
    let _e332 = nl;
    if (_e332 < 0f) {
        let _e334 = normal;
        normal = -(_e334);
    }
    let _e336 = world_1;
    let _e337 = footprint;
    let _e338 = normal;
    let _e339 = nl;
    let _e340 = nl;
    let _e346 = (*l);
    receiver = (_e336 + (((_e338 * sqrt(max(0f, (1f - (_e339 * _e340))))) + (_e346 * 0.125f)) * _e337));
    let _e351 = (*spot);
    if _e351 {
        local_10 = 0i;
    } else {
        let _e352 = receiver;
        let _e353 = (*position);
        param_74 = (_e352 - _e353);
        let _e355 = pointFace_u0028_vf3_u003b((&param_74));
        local_10 = _e355;
    }
    let _e356 = local_10;
    face_3 = _e356;
    let _e357 = (*slot);
    let _e359 = face_3;
    let _e363 = unnamed_1.localMatrices[((6i * _e357) + _e359)];
    let _e364 = receiver;
    clip_3 = (_e363 * vec4<f32>(_e364.x, _e364.y, _e364.z, 1f));
    let _e371 = clip_3[3u];
    if (_e371 <= 0f) {
        return 1f;
    }
    let _e373 = clip_3;
    let _e376 = clip_3[3u];
    p_4 = (_e373.xyz / vec3(_e376));
    let _e380 = p_4[2u];
    let _e381 = (_e380 < 0f);
    phi_2768_ = _e381;
    if !(_e381) {
        let _e384 = p_4[2u];
        phi_2768_ = (_e384 > 1f);
    }
    let _e387 = phi_2768_;
    phi_2779_ = _e387;
    if !(_e387) {
        let _e389 = p_4;
        phi_2779_ = any((abs(_e389.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e395 = phi_2779_;
    if _e395 {
        return 1f;
    }
    let _e396 = p_4;
    uv_5 = ((_e396.xy * 0.5f) + vec2(0.5f));
    let _e402 = uv_5[1u];
    uv_5[1u] = (1f - _e402);
    let _e405 = uv_5;
    let _e406 = tile_1;
    texel = ((_e405 * _e406) - vec2(0.5f));
    let _e410 = texel;
    first = (floor(_e410) + vec2(0.5f));
    let _e414 = tile_1;
    let _e415 = face_3;
    let _e417 = (*slot);
    origin = (_e414 * vec2<f32>(f32(_e415), f32(_e417)));
    let _e421 = origin;
    let _e422 = first;
    let _e423 = tile_1;
    let _e428 = size_4;
    lo_3 = ((_e421 + clamp(_e422, vec2<f32>(0.5f, 0.5f), (_e423 - vec2(0.5f)))) / _e428);
    let _e430 = origin;
    let _e431 = first;
    let _e434 = tile_1;
    let _e439 = size_4;
    hi_3 = ((_e430 + clamp((_e431 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e434 - vec2(0.5f)))) / _e439);
    let _e441 = texel;
    f_2 = fract(_e441);
    let _e444 = p_4[2u];
    z = (_e444 - 0.0000005f);
    let _e446 = z;
    let _e447 = lo_3;
    let _e448 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e447, 0f);
    a_2 = step(_e446, _e448.x);
    let _e451 = z;
    let _e453 = hi_3[0u];
    let _e455 = lo_3[1u];
    let _e457 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e453, _e455), 0f);
    b = step(_e451, _e457.x);
    let _e460 = z;
    let _e462 = lo_3[0u];
    let _e464 = hi_3[1u];
    let _e466 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e462, _e464), 0f);
    c_7 = step(_e460, _e466.x);
    let _e469 = z;
    let _e470 = hi_3;
    let _e471 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e470, 0f);
    d_6 = step(_e469, _e471.x);
    let _e474 = a_2;
    let _e475 = b;
    let _e477 = f_2[0u];
    let _e479 = c_7;
    let _e480 = d_6;
    let _e482 = f_2[0u];
    let _e485 = f_2[1u];
    return mix(mix(_e474, _e475, _e477), mix(_e479, _e480, _e482), _e485);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e274 = (*index_1);
    let _e276 = (*index_1);
    let _e280 = textureLoad(localLightDataTexture, vec2<i32>((_e274 & 255i), (_e276 >> u32(8i))), 0i);
    return _e280;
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

    let _e296 = (*v_6);
    let _e297 = (*l_1);
    param_75 = (_e296 + _e297);
    let _e299 = (*n_8);
    param_76 = _e299;
    let _e300 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_75), (&param_76));
    h_3 = _e300;
    let _e301 = (*n_8);
    let _e302 = (*l_1);
    nl_1 = clamp(dot(_e301, _e302), 0f, 1f);
    let _e305 = (*n_8);
    let _e306 = (*v_6);
    nv_1 = clamp(dot(_e305, _e306), 0f, 1f);
    let _e309 = (*n_8);
    let _e310 = h_3;
    nh = clamp(dot(_e309, _e310), 0f, 1f);
    let _e313 = (*v_6);
    let _e314 = h_3;
    vh = clamp(dot(_e313, _e314), 0f, 1f);
    let _e317 = (*roughness_5);
    let _e318 = (*roughness_5);
    alpha = (_e317 * _e318);
    let _e320 = alpha;
    let _e321 = alpha;
    a2_ = (_e320 * _e321);
    let _e323 = nh;
    let _e324 = nh;
    let _e327 = a2_;
    let _e328 = nh;
    let _e330 = nh;
    f_3 = ((1f - (_e323 * _e324)) + ((_e327 * _e328) * _e330));
    let _e333 = a2_;
    let _e334 = f_3;
    let _e336 = f_3;
    distribution = (_e333 / ((3.1415927f * _e334) * _e336));
    let _e339 = nl_1;
    let _e340 = nv_1;
    let _e341 = nv_1;
    let _e343 = a2_;
    let _e346 = a2_;
    let _e350 = nv_1;
    let _e351 = nl_1;
    let _e352 = nl_1;
    let _e354 = a2_;
    let _e357 = a2_;
    smith = ((_e339 * sqrt((((_e340 * _e341) * (1f - _e343)) + _e346))) + (_e350 * sqrt((((_e351 * _e352) * (1f - _e354)) + _e357))));
    let _e362 = smith;
    if (_e362 > 0f) {
        let _e364 = distribution;
        let _e365 = smith;
        local_11 = (_e364 * (0.5f / _e365));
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
    var phi_1424_: bool;
    var phi_1470_: bool;
    var phi_1602_: bool;
    var phi_1609_: bool;

    let _e306 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e306;
    let _e307 = reach_2;
    let _e309 = (NO_CONTACT_SHADOWS || (_e307 <= 0f));
    phi_1424_ = _e309;
    if !(_e309) {
        let _e311 = (*n_9);
        let _e312 = (*l_2);
        phi_1424_ = (dot(_e311, _e312) <= 0f);
    }
    let _e316 = phi_1424_;
    if _e316 {
        return 1f;
    }
    let _e317 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e317));
    let _e321 = unnamed_1.cameraViewProjection;
    let _e322 = (*p_5);
    origin_1 = (_e321 * vec4<f32>(_e322.x, _e322.y, _e322.z, 1f));
    let _e329 = unnamed_1.cameraViewProjection;
    let _e330 = (*l_2);
    let _e331 = reach_2;
    let _e332 = (_e330 * _e331);
    delta = (_e329 * vec4<f32>(_e332.x, _e332.y, _e332.z, 0f));
    let _e338 = origin_1;
    let _e339 = delta;
    end = (_e338 + _e339);
    let _e342 = origin_1[3u];
    let _e343 = (_e342 <= 0f);
    phi_1470_ = _e343;
    if !(_e343) {
        let _e346 = end[3u];
        phi_1470_ = (_e346 <= 0f);
    }
    let _e349 = phi_1470_;
    if _e349 {
        return 1f;
    }
    let _e350 = origin_1;
    let _e353 = origin_1[3u];
    screen = (_e350.xy / vec2(_e353));
    let _e356 = end;
    let _e359 = end[3u];
    let _e362 = screen;
    let _e364 = size_5;
    pixels = length((((_e356.xy / vec2(_e359)) - _e362) * (_e364 * 0.5f)));
    let _e368 = pixels;
    if (_e368 <= 1f) {
        return 1f;
    }
    let _e370 = pixels;
    weight_1 = smoothstep(1f, 4f, _e370);
    let _e372 = (*dpdx_);
    let _e373 = (*dpdy_);
    plane = cross(_e372, _e373);
    let _e375 = plane;
    let _e376 = plane;
    area = dot(_e375, _e376);
    let _e378 = area;
    if (_e378 > 0.00000000000000000001f) {
        let _e380 = plane;
        let _e381 = area;
        local_12 = (_e380 * inverseSqrt(_e381));
    } else {
        let _e384 = (*n_9);
        local_12 = _e384;
    }
    let _e385 = local_12;
    plane = _e385;
    let _e386 = plane;
    let _e387 = (*l_2);
    if (dot(_e386, _e387) < 0f) {
        let _e390 = plane;
        plane = -(_e390);
    }
    let _e392 = reach_2;
    let _e394 = (*dpdx_);
    let _e396 = (*dpdy_);
    clearance = max((0.01f * _e392), (0.1f * min(length(_e394), length(_e396))));
    let _e401 = origin_1;
    let _e403 = unnamed_1.cameraViewProjection;
    let _e404 = plane;
    let _e405 = reach_2;
    let _e407 = (_e404 * (0.02f * _e405));
    start_1 = (_e401 + (_e403 * vec4<f32>(_e407.x, _e407.y, _e407.z, 0f)));
    k_2 = 1i;
    loop {
        let _e414 = k_2;
        if (_e414 <= 8i) {
            let _e416 = k_2;
            t_2 = (f32(_e416) / 8f);
            let _e419 = start_1;
            let _e420 = delta;
            let _e421 = t_2;
            clip_4 = (_e419 + (_e420 * _e421));
            let _e425 = clip_4[3u];
            if (_e425 <= 0f) {
                break;
            }
            let _e427 = clip_4;
            let _e430 = clip_4[3u];
            ndc_5 = (_e427.xyz / vec3(_e430));
            let _e433 = ndc_5;
            let _e437 = any((abs(_e433.xy) > vec2<f32>(1f, 1f)));
            phi_1602_ = _e437;
            if !(_e437) {
                let _e440 = ndc_5[2u];
                phi_1602_ = (_e440 < 0f);
            }
            let _e443 = phi_1602_;
            phi_1609_ = _e443;
            if !(_e443) {
                let _e446 = ndc_5[2u];
                phi_1609_ = (_e446 > 1f);
            }
            let _e449 = phi_1609_;
            if _e449 {
                break;
            }
            let _e450 = ndc_5;
            let _e455 = size_5;
            let _e457 = size_5;
            let _e464 = size_5;
            uv_6 = ((floor(clamp((((_e450.xy * 0.5f) + vec2(0.5f)) * _e455), vec2<f32>(0f, 0f), (_e457 - vec2(1f)))) + vec2(0.5f)) / _e464);
            let _e466 = uv_6;
            center_1 = ((_e466 * 2f) - vec2(1f));
            let _e471 = uv_6[1u];
            uv_6[1u] = (1f - _e471);
            let _e474 = uv_6;
            let _e475 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e474, 0f);
            d_7 = _e475.x;
            let _e477 = d_7;
            let _e479 = ndc_5[2u];
            if (_e477 >= _e479) {
                continue;
            }
            let _e481 = uv_6;
            let _e482 = size_5;
            let _e484 = gl_FragCoord_1;
            offset = ((_e481 * _e482) - _e484.xy);
            let _e488 = gl_FragCoord_1[2u];
            let _e489 = (*depthSlope);
            let _e490 = offset;
            expected = (_e488 + dot(_e489, _e490));
            let _e493 = d_7;
            let _e494 = expected;
            let _e498 = offset[0u];
            let _e502 = offset[1u];
            if (abs((_e493 - _e494)) <= (0.0000004f * ((1f + abs(_e498)) + abs(_e502)))) {
                continue;
            }
            let _e508 = unnamed_1.cameraInverse;
            let _e509 = center_1;
            let _e510 = d_7;
            hit_2 = (_e508 * vec4<f32>(_e509.x, _e509.y, _e510, 1f));
            let _e516 = hit_2[3u];
            let _e517 = hit_2;
            let _e520 = (_e517.xyz / vec3(_e516));
            hit_2[0u] = _e520.x;
            hit_2[1u] = _e520.y;
            hit_2[2u] = _e520.z;
            let _e527 = hit_2;
            let _e529 = (*p_5);
            let _e531 = plane;
            let _e533 = clearance;
            if (dot((_e527.xyz - _e529), _e531) <= _e533) {
                continue;
            }
            let _e535 = (*p_5);
            let _e536 = plane;
            let _e538 = (*l_2);
            let _e539 = t_2;
            let _e542 = reach_2;
            q_3 = (_e535 + (((_e536 * 0.02f) + (_e538 * _e539)) * _e542));
            let _e546 = unnamed.camera;
            let _e548 = q_3;
            let _e551 = unnamed.camera;
            let _e553 = hit_2;
            gap_2 = (distance(_e546.xyz, _e548) - distance(_e551.xyz, _e553.xyz));
            let _e557 = gap_2;
            let _e558 = reach_2;
            let _e561 = gap_2;
            let _e562 = reach_2;
            if ((_e557 > (0.01f * _e558)) && (_e561 < _e562)) {
                let _e565 = k_2;
                let _e569 = weight_1;
                return mix(1f, (f32((_e565 - 1i)) / 8f), _e569);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e571 = k_2;
            k_2 = (_e571 + 1i);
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

    let _e333 = (*i_5);
    let _e336 = unnamed_1.cascadeTexels[_e333];
    texel_1 = _e336;
    let _e339 = unnamed_1.cascadeView[3u];
    count_2 = _e339;
    let _e340 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e340).y);
    let _e346 = unnamed_1.cascadeSettings[1u];
    let _e347 = texel_1;
    let _e348 = size_6;
    let _e351 = size_6;
    radius = max((_e346 / (_e347 * _e348)), (1.5f / _e351));
    let _e354 = (*i_5);
    let _e357 = unnamed_1.cascadeMatrices[_e354];
    m = _e357;
    let _e358 = m;
    let _e359 = (*p_6);
    let _e360 = (*n_10);
    let _e361 = texel_1;
    let _e364 = (_e359 + (_e360 * (1.4f * _e361)));
    c_8 = (_e358 * vec4<f32>(_e364.x, _e364.y, _e364.z, 1f));
    let _e370 = m;
    let _e371 = (*dpdx_1);
    ex = (_e370 * vec4<f32>(_e371.x, _e371.y, _e371.z, 0f)).xyz;
    let _e378 = m;
    let _e379 = (*dpdy_1);
    ey = (_e378 * vec4<f32>(_e379.x, _e379.y, _e379.z, 0f)).xyz;
    let _e386 = ex;
    ux = (_e386.xy * 0.5f);
    let _e389 = ey;
    uy = (_e389.xy * 0.5f);
    let _e392 = c_8;
    uv_7 = ((_e392.xy * 0.5f) + vec2(0.5f));
    let _e398 = uv_7[1u];
    uv_7[1u] = (1f - _e398);
    let _e402 = ux[1u];
    ux[1u] = -(_e402);
    let _e406 = uy[1u];
    uy[1u] = -(_e406);
    let _e410 = ux[0u];
    let _e412 = uy[1u];
    let _e415 = ux[1u];
    let _e417 = uy[0u];
    det = ((_e410 * _e412) - (_e415 * _e417));
    let _e420 = det;
    if (abs(_e420) > 0.00000000000001f) {
        let _e424 = ex[2u];
        let _e426 = uy[1u];
        let _e429 = ey[2u];
        let _e431 = ux[1u];
        let _e435 = ey[2u];
        let _e437 = ux[0u];
        let _e440 = ex[2u];
        let _e442 = uy[0u];
        let _e446 = det;
        local_13 = (vec2<f32>(((_e424 * _e426) - (_e429 * _e431)), ((_e435 * _e437) - (_e440 * _e442))) / vec2(_e446));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e449 = local_13;
    slope = _e449;
    let _e450 = radius;
    let _e452 = texel_1;
    let _e454 = size_6;
    let _e456 = (*i_5);
    let _e459 = unnamed_1.cascadeDepths[_e456];
    limit_2 = ((((4f * _e450) * _e452) * _e454) / _e459);
    let _e462 = c_8[2u];
    let _e463 = texel_1;
    let _e465 = (*i_5);
    let _e468 = unnamed_1.cascadeDepths[_e465];
    let _e471 = slope;
    let _e473 = size_6;
    let _e475 = limit_2;
    z_1 = ((_e462 - ((0.6f * _e463) / _e468)) - min((length(_e471) / _e473), _e475));
    let _e478 = size_6;
    lo_4 = vec2((0.5f / _e478));
    let _e481 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e481);
    v_7 = 0f;
    let _e483 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e483);
    let _e485 = uv_7;
    let _e486 = offset_1;
    let _e488 = lo_4;
    let _e489 = hi_4;
    q_4 = clamp((_e485 + _e486), _e488, _e489);
    let _e491 = z_1;
    let _e492 = slope;
    let _e493 = offset_1;
    let _e495 = limit_2;
    let _e497 = limit_2;
    plane_1 = (_e491 + clamp(dot(_e492, _e493), -(_e495), _e497));
    let _e500 = plane_1;
    let _e501 = (*i_5);
    let _e504 = q_4[0u];
    let _e506 = count_2;
    let _e509 = q_4[1u];
    let _e511 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e501) + _e504) / _e506), _e509), 0f);
    let _e514 = v_7;
    v_7 = (_e514 + step(_e500, _e511.x));
    let _e516 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e516);
    let _e518 = uv_7;
    let _e519 = offset_2;
    let _e521 = lo_4;
    let _e522 = hi_4;
    q_5 = clamp((_e518 + _e519), _e521, _e522);
    let _e524 = z_1;
    let _e525 = slope;
    let _e526 = offset_2;
    let _e528 = limit_2;
    let _e530 = limit_2;
    plane_2 = (_e524 + clamp(dot(_e525, _e526), -(_e528), _e530));
    let _e533 = plane_2;
    let _e534 = (*i_5);
    let _e537 = q_5[0u];
    let _e539 = count_2;
    let _e542 = q_5[1u];
    let _e544 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e534) + _e537) / _e539), _e542), 0f);
    let _e547 = v_7;
    v_7 = (_e547 + step(_e533, _e544.x));
    let _e549 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e549);
    let _e551 = uv_7;
    let _e552 = offset_3;
    let _e554 = lo_4;
    let _e555 = hi_4;
    q_6 = clamp((_e551 + _e552), _e554, _e555);
    let _e557 = z_1;
    let _e558 = slope;
    let _e559 = offset_3;
    let _e561 = limit_2;
    let _e563 = limit_2;
    plane_3 = (_e557 + clamp(dot(_e558, _e559), -(_e561), _e563));
    let _e566 = plane_3;
    let _e567 = (*i_5);
    let _e570 = q_6[0u];
    let _e572 = count_2;
    let _e575 = q_6[1u];
    let _e577 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e567) + _e570) / _e572), _e575), 0f);
    let _e580 = v_7;
    v_7 = (_e580 + step(_e566, _e577.x));
    let _e582 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e582);
    let _e584 = uv_7;
    let _e585 = offset_4;
    let _e587 = lo_4;
    let _e588 = hi_4;
    q_7 = clamp((_e584 + _e585), _e587, _e588);
    let _e590 = z_1;
    let _e591 = slope;
    let _e592 = offset_4;
    let _e594 = limit_2;
    let _e596 = limit_2;
    plane_4 = (_e590 + clamp(dot(_e591, _e592), -(_e594), _e596));
    let _e599 = plane_4;
    let _e600 = (*i_5);
    let _e603 = q_7[0u];
    let _e605 = count_2;
    let _e608 = q_7[1u];
    let _e610 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e600) + _e603) / _e605), _e608), 0f);
    let _e613 = v_7;
    v_7 = (_e613 + step(_e599, _e610.x));
    let _e615 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e615);
    let _e617 = uv_7;
    let _e618 = offset_5;
    let _e620 = lo_4;
    let _e621 = hi_4;
    q_8 = clamp((_e617 + _e618), _e620, _e621);
    let _e623 = z_1;
    let _e624 = slope;
    let _e625 = offset_5;
    let _e627 = limit_2;
    let _e629 = limit_2;
    plane_5 = (_e623 + clamp(dot(_e624, _e625), -(_e627), _e629));
    let _e632 = plane_5;
    let _e633 = (*i_5);
    let _e636 = q_8[0u];
    let _e638 = count_2;
    let _e641 = q_8[1u];
    let _e643 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e633) + _e636) / _e638), _e641), 0f);
    let _e646 = v_7;
    v_7 = (_e646 + step(_e632, _e643.x));
    let _e648 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e648);
    let _e650 = uv_7;
    let _e651 = offset_6;
    let _e653 = lo_4;
    let _e654 = hi_4;
    q_9 = clamp((_e650 + _e651), _e653, _e654);
    let _e656 = z_1;
    let _e657 = slope;
    let _e658 = offset_6;
    let _e660 = limit_2;
    let _e662 = limit_2;
    plane_6 = (_e656 + clamp(dot(_e657, _e658), -(_e660), _e662));
    let _e665 = plane_6;
    let _e666 = (*i_5);
    let _e669 = q_9[0u];
    let _e671 = count_2;
    let _e674 = q_9[1u];
    let _e676 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e666) + _e669) / _e671), _e674), 0f);
    let _e679 = v_7;
    v_7 = (_e679 + step(_e665, _e676.x));
    let _e681 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e681);
    let _e683 = uv_7;
    let _e684 = offset_7;
    let _e686 = lo_4;
    let _e687 = hi_4;
    q_10 = clamp((_e683 + _e684), _e686, _e687);
    let _e689 = z_1;
    let _e690 = slope;
    let _e691 = offset_7;
    let _e693 = limit_2;
    let _e695 = limit_2;
    plane_7 = (_e689 + clamp(dot(_e690, _e691), -(_e693), _e695));
    let _e698 = plane_7;
    let _e699 = (*i_5);
    let _e702 = q_10[0u];
    let _e704 = count_2;
    let _e707 = q_10[1u];
    let _e709 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e699) + _e702) / _e704), _e707), 0f);
    let _e712 = v_7;
    v_7 = (_e712 + step(_e698, _e709.x));
    let _e714 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e714);
    let _e716 = uv_7;
    let _e717 = offset_8;
    let _e719 = lo_4;
    let _e720 = hi_4;
    q_11 = clamp((_e716 + _e717), _e719, _e720);
    let _e722 = z_1;
    let _e723 = slope;
    let _e724 = offset_8;
    let _e726 = limit_2;
    let _e728 = limit_2;
    plane_8 = (_e722 + clamp(dot(_e723, _e724), -(_e726), _e728));
    let _e731 = plane_8;
    let _e732 = (*i_5);
    let _e735 = q_11[0u];
    let _e737 = count_2;
    let _e740 = q_11[1u];
    let _e742 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e732) + _e735) / _e737), _e740), 0f);
    let _e745 = v_7;
    v_7 = (_e745 + step(_e731, _e742.x));
    let _e747 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e747);
    let _e749 = uv_7;
    let _e750 = offset_9;
    let _e752 = lo_4;
    let _e753 = hi_4;
    q_12 = clamp((_e749 + _e750), _e752, _e753);
    let _e755 = z_1;
    let _e756 = slope;
    let _e757 = offset_9;
    let _e759 = limit_2;
    let _e761 = limit_2;
    plane_9 = (_e755 + clamp(dot(_e756, _e757), -(_e759), _e761));
    let _e764 = plane_9;
    let _e765 = (*i_5);
    let _e768 = q_12[0u];
    let _e770 = count_2;
    let _e773 = q_12[1u];
    let _e775 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e765) + _e768) / _e770), _e773), 0f);
    let _e778 = v_7;
    v_7 = (_e778 + step(_e764, _e775.x));
    let _e780 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e780);
    let _e782 = uv_7;
    let _e783 = offset_10;
    let _e785 = lo_4;
    let _e786 = hi_4;
    q_13 = clamp((_e782 + _e783), _e785, _e786);
    let _e788 = z_1;
    let _e789 = slope;
    let _e790 = offset_10;
    let _e792 = limit_2;
    let _e794 = limit_2;
    plane_10 = (_e788 + clamp(dot(_e789, _e790), -(_e792), _e794));
    let _e797 = plane_10;
    let _e798 = (*i_5);
    let _e801 = q_13[0u];
    let _e803 = count_2;
    let _e806 = q_13[1u];
    let _e808 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e798) + _e801) / _e803), _e806), 0f);
    let _e811 = v_7;
    v_7 = (_e811 + step(_e797, _e808.x));
    let _e813 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e813);
    let _e815 = uv_7;
    let _e816 = offset_11;
    let _e818 = lo_4;
    let _e819 = hi_4;
    q_14 = clamp((_e815 + _e816), _e818, _e819);
    let _e821 = z_1;
    let _e822 = slope;
    let _e823 = offset_11;
    let _e825 = limit_2;
    let _e827 = limit_2;
    plane_11 = (_e821 + clamp(dot(_e822, _e823), -(_e825), _e827));
    let _e830 = plane_11;
    let _e831 = (*i_5);
    let _e834 = q_14[0u];
    let _e836 = count_2;
    let _e839 = q_14[1u];
    let _e841 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e831) + _e834) / _e836), _e839), 0f);
    let _e844 = v_7;
    v_7 = (_e844 + step(_e830, _e841.x));
    let _e846 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e846);
    let _e848 = uv_7;
    let _e849 = offset_12;
    let _e851 = lo_4;
    let _e852 = hi_4;
    q_15 = clamp((_e848 + _e849), _e851, _e852);
    let _e854 = z_1;
    let _e855 = slope;
    let _e856 = offset_12;
    let _e858 = limit_2;
    let _e860 = limit_2;
    plane_12 = (_e854 + clamp(dot(_e855, _e856), -(_e858), _e860));
    let _e863 = plane_12;
    let _e864 = (*i_5);
    let _e867 = q_15[0u];
    let _e869 = count_2;
    let _e872 = q_15[1u];
    let _e874 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e864) + _e867) / _e869), _e872), 0f);
    let _e877 = v_7;
    v_7 = (_e877 + step(_e863, _e874.x));
    let _e879 = v_7;
    return (_e879 / 12f);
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

    let _e297 = (*p_7);
    let _e299 = unnamed.camera;
    let _e303 = unnamed_1.cascadeView;
    depth = dot((_e297 - _e299.xyz), _e303.xyz);
    let _e308 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e308);
    let _e312 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e312;
    i_6 = 0i;
    loop {
        let _e313 = i_6;
        if (_e313 < 4i) {
            let _e315 = i_6;
            let _e316 = count_3;
            if (_e315 >= _e316) {
                break;
            }
            let _e318 = i_6;
            let _e321 = unnamed_1.cascadeSplits[_e318];
            split = _e321;
            let _e322 = depth;
            let _e323 = split;
            if (_e322 <= _e323) {
                let _e325 = i_6;
                param_77 = _e325;
                let _e326 = (*p_7);
                param_78 = _e326;
                let _e327 = (*n_11);
                param_79 = _e327;
                let _e328 = (*dpdx_2);
                param_80 = _e328;
                let _e329 = (*dpdy_2);
                param_81 = _e329;
                let _e330 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_77), (&param_78), (&param_79), (&param_80), (&param_81));
                v_8 = _e330;
                let _e331 = split;
                let _e332 = previous_1;
                let _e336 = unnamed_1.cascadeSettings[0u];
                band = ((_e331 - _e332) * _e336);
                let _e338 = band;
                if (_e338 > 0f) {
                    let _e340 = split;
                    let _e341 = band;
                    let _e343 = split;
                    let _e344 = depth;
                    local_14 = smoothstep((_e340 - _e341), _e343, _e344);
                } else {
                    local_14 = 0f;
                }
                let _e346 = local_14;
                f_4 = _e346;
                let _e347 = f_4;
                if (_e347 > 0f) {
                    let _e349 = v_8;
                    let _e350 = i_6;
                    let _e352 = count_3;
                    if ((_e350 + 1i) < _e352) {
                        let _e354 = i_6;
                        param_82 = (_e354 + 1i);
                        let _e356 = (*p_7);
                        param_83 = _e356;
                        let _e357 = (*n_11);
                        param_84 = _e357;
                        let _e358 = (*dpdx_2);
                        param_85 = _e358;
                        let _e359 = (*dpdy_2);
                        param_86 = _e359;
                        let _e360 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85), (&param_86));
                        local_15 = _e360;
                    } else {
                        local_15 = 1f;
                    }
                    let _e361 = local_15;
                    let _e362 = f_4;
                    v_8 = mix(_e349, _e361, _e362);
                }
                let _e364 = v_8;
                return _e364;
            }
            let _e365 = split;
            previous_1 = _e365;
            continue;
        } else {
            break;
        }
        continuing {
            let _e366 = i_6;
            i_6 = (_e366 + 1i);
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

    let _e281 = (*p_8);
    let _e283 = (*p_8);
    edge_2 = min(_e281.xy, (vec2(1f) - _e283.xy));
    let _e289 = edge_2[0u];
    let _e291 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e289, _e291));
    let _e294 = fade;
    let _e295 = (_e294 == 0f);
    phi_489_ = _e295;
    if !(_e295) {
        let _e298 = (*p_8)[2u];
        phi_489_ = (_e298 < 0f);
    }
    let _e301 = phi_489_;
    phi_496_ = _e301;
    if !(_e301) {
        let _e304 = (*p_8)[2u];
        phi_496_ = (_e304 > 1f);
    }
    let _e307 = phi_496_;
    if _e307 {
        return 1f;
    }
    let _e308 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e308)));
    let _e314 = (*p_8)[2u];
    z_2 = (_e314 - 0.00024f);
    let _e316 = z_2;
    let _e317 = (*p_8);
    let _e319 = textureSample(shadowMapTexture, shadowMapSampler, _e317.xy);
    v_9 = step(_e316, _e319.x);
    let _e322 = d_8;
    a_3 = (_e322 * vec2<f32>(0.53f, 1.23f));
    let _e324 = d_8;
    b_1 = (_e324 * vec2<f32>(1.23f, -0.53f));
    let _e326 = z_2;
    let _e327 = (*p_8);
    let _e329 = a_3;
    let _e331 = textureSample(shadowMapTexture, shadowMapSampler, (_e327.xy + _e329));
    let _e334 = z_2;
    let _e335 = (*p_8);
    let _e337 = a_3;
    let _e339 = textureSample(shadowMapTexture, shadowMapSampler, (_e335.xy - _e337));
    let _e343 = v_9;
    v_9 = (_e343 + (step(_e326, _e331.x) + step(_e334, _e339.x)));
    let _e345 = z_2;
    let _e346 = (*p_8);
    let _e348 = b_1;
    let _e350 = textureSample(shadowMapTexture, shadowMapSampler, (_e346.xy + _e348));
    let _e353 = z_2;
    let _e354 = (*p_8);
    let _e356 = b_1;
    let _e358 = textureSample(shadowMapTexture, shadowMapSampler, (_e354.xy - _e356));
    let _e362 = v_9;
    v_9 = (_e362 + (step(_e345, _e350.x) + step(_e353, _e358.x)));
    let _e364 = v_9;
    let _e366 = fade;
    return mix(1f, (_e364 * 0.2f), _e366);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e275 = (*p_9);
    a_4 = fract((_e275.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e279 = a_4;
    let _e280 = a_4;
    let _e285 = a_4;
    a_4 = (_e285 + vec3(dot(_e279, (_e280.yzx + vec3(33.33f)))));
    let _e289 = a_4[0u];
    let _e291 = a_4[1u];
    let _e294 = a_4[2u];
    return fract(((_e289 + _e291) * _e294));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_5: vec2<f32>;
    var param_87: vec2<f32>;
    var param_88: vec2<f32>;
    var param_89: vec2<f32>;
    var param_90: vec2<f32>;

    let _e280 = (*p_10);
    q_16 = floor(_e280);
    let _e282 = (*p_10);
    f_5 = fract(_e282);
    let _e284 = f_5;
    let _e285 = f_5;
    let _e287 = f_5;
    f_5 = ((_e284 * _e285) * (vec2(3f) - (_e287 * 2f)));
    let _e292 = q_16;
    param_87 = _e292;
    let _e293 = hash21_u0028_vf2_u003b((&param_87));
    let _e294 = q_16;
    param_88 = (_e294 + vec2<f32>(1f, 0f));
    let _e296 = hash21_u0028_vf2_u003b((&param_88));
    let _e298 = f_5[0u];
    let _e300 = q_16;
    param_89 = (_e300 + vec2<f32>(0f, 1f));
    let _e302 = hash21_u0028_vf2_u003b((&param_89));
    let _e303 = q_16;
    param_90 = (_e303 + vec2<f32>(1f, 1f));
    let _e305 = hash21_u0028_vf2_u003b((&param_90));
    let _e307 = f_5[0u];
    let _e310 = f_5[1u];
    return mix(mix(_e293, _e296, _e298), mix(_e302, _e305, _e307), _e310);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_12: f32;
    var param_91: vec2<f32>;
    var param_92: vec2<f32>;
    var param_93: vec2<f32>;

    let _e282 = (*xz);
    let _e283 = (*motion);
    let _e285 = (*time);
    let _e289 = (*motion)[2u];
    p_11 = ((_e282 - (_e283.xy * _e285)) / vec2(_e289));
    let _e292 = p_11;
    param_91 = _e292;
    let _e293 = noise2_u0028_vf2_u003b((&param_91));
    let _e295 = p_11;
    param_92 = ((_e295 * 2.03f) + vec2(7.1f));
    let _e299 = noise2_u0028_vf2_u003b((&param_92));
    let _e302 = p_11;
    param_93 = ((_e302 * 4.11f) + vec2(2.3f));
    let _e306 = noise2_u0028_vf2_u003b((&param_93));
    n_12 = (((0.5f * _e293) + (0.3f * _e299)) + (0.2f * _e306));
    let _e310 = (*layer_2)[2u];
    let _e314 = (*layer_2)[2u];
    let _e317 = n_12;
    return smoothstep(((1f - _e310) - 0.12f), ((1f - _e314) + 0.12f), _e317);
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
        let _e286 = (*layer_3)[1u];
        phi_1909_ = (_e286 <= 0f);
    }
    let _e289 = phi_1909_;
    phi_1916_ = _e289;
    if !(_e289) {
        let _e292 = (*motion_1)[3u];
        phi_1916_ = (_e292 <= 0f);
    }
    let _e295 = phi_1916_;
    phi_1923_ = _e295;
    if !(_e295) {
        let _e298 = (*l_3)[1u];
        phi_1923_ = (_e298 <= 0.01f);
    }
    let _e301 = phi_1923_;
    if _e301 {
        return 1f;
    }
    let _e303 = (*layer_3)[0u];
    let _e305 = (*layer_3)[1u];
    let _e309 = (*p_12)[1u];
    let _e312 = (*l_3)[1u];
    t_3 = (((_e303 + (0.5f * _e305)) - _e309) / _e312);
    let _e314 = t_3;
    if (_e314 <= 0f) {
        return 1f;
    }
    let _e316 = (*p_12);
    let _e318 = (*l_3);
    let _e320 = t_3;
    param_94 = (_e316.xz + (_e318.xz * _e320));
    let _e323 = (*time_1);
    param_95 = _e323;
    let _e324 = (*layer_3);
    param_96 = _e324;
    let _e325 = (*motion_1);
    param_97 = _e325;
    let _e326 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_94), (&param_95), (&param_96), (&param_97));
    let _e328 = (*layer_3)[3u];
    let _e331 = (*layer_3)[1u];
    let _e335 = (*l_3)[1u];
    depth_1 = ((((_e326 * _e328) * _e331) * 0.6f) / _e335);
    let _e337 = depth_1;
    let _e341 = (*motion_1)[3u];
    return mix(1f, exp(-(_e337)), _e341);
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

    let _e300 = unnamed.sun;
    param_98 = _e300.xyz;
    param_99 = vec3<f32>(0f, 0f, 0f);
    let _e302 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_98), (&param_99));
    l_4 = _e302;
    let _e303 = world_1;
    param_100 = _e303;
    let _e304 = l_4;
    param_101 = _e304;
    let _e307 = unnamed.camera[3u];
    param_102 = _e307;
    let _e309 = unnamed_1.cloudLayer;
    param_103 = _e309;
    let _e311 = unnamed_1.cloudMotion;
    param_104 = _e311;
    let _e312 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104));
    clouds = _e312;
    phi_2029_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e316 = unnamed_1.cascadeView[3u];
        phi_2029_ = (_e316 < 0.5f);
    }
    let _e319 = phi_2029_;
    if _e319 {
        let _e320 = shadowCoord_1;
        param_105 = _e320;
        let _e321 = visibility_u0028_vf3_u003b((&param_105));
        let _e322 = clouds;
        return (_e321 * _e322);
    }
    let _e324 = (*n_13);
    let _e325 = l_4;
    if (dot(_e324, _e325) < 0f) {
        let _e328 = (*n_13);
        local_16 = -(_e328);
    } else {
        let _e330 = (*n_13);
        local_16 = _e330;
    }
    let _e331 = local_16;
    b_2 = _e331;
    let _e332 = world_1;
    param_106 = _e332;
    let _e333 = b_2;
    param_107 = _e333;
    let _e334 = (*dpdx_3);
    param_108 = _e334;
    let _e335 = (*dpdy_3);
    param_109 = _e335;
    let _e336 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_106), (&param_107), (&param_108), (&param_109));
    let _e337 = world_1;
    param_110 = _e337;
    let _e338 = b_2;
    param_111 = _e338;
    let _e339 = l_4;
    param_112 = _e339;
    let _e340 = (*dpdx_3);
    param_113 = _e340;
    let _e341 = (*dpdy_3);
    param_114 = _e341;
    let _e342 = (*depthSlope_1);
    param_115 = _e342;
    let _e343 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
    let _e345 = clouds;
    return ((_e336 * _e343) * _e345);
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
        let _e289 = layer_4;
        if (_e289 < 2i) {
            let _e291 = (*xz_1);
            let _e293 = layer_4;
            let _e296 = layer_4;
            p_13 = ((_e291 * 3.1f) + vec2<f32>((f32(_e293) * 17.3f), (f32(_e296) * 7.9f)));
            let _e301 = p_13;
            cell_1 = floor(_e301);
            let _e303 = cell_1;
            let _e304 = layer_4;
            param_116 = (_e303 + vec2((f32(_e304) * 31f)));
            let _e309 = hash21_u0028_vf2_u003b((&param_116));
            seed = _e309;
            let _e310 = cell_1;
            let _e313 = seed;
            let _e314 = cell_1;
            param_117 = (_e314 + vec2(5.7f));
            let _e317 = hash21_u0028_vf2_u003b((&param_117));
            center_2 = ((_e310 + vec2(0.25f)) + (vec2<f32>(_e313, _e317) * 0.5f));
            let _e321 = (*time_2);
            let _e323 = seed;
            age = fract(((_e321 * 1.1f) + (_e323 * 7.3f)));
            let _e327 = p_13;
            let _e328 = center_2;
            d_9 = (_e327 - _e328);
            let _e330 = d_9;
            r_3 = length(_e330);
            let _e332 = r_3;
            let _e333 = age;
            ring = (_e332 - (_e333 * 0.45f));
            let _e336 = ring;
            let _e339 = ring;
            let _e341 = ring;
            let _e346 = age;
            wave = ((sin((_e336 * 42f)) * exp(((-(_e339) * _e341) * 160f))) * (1f - _e346));
            let _e349 = r_3;
            if (_e349 > 0.0001f) {
                let _e351 = d_9;
                let _e352 = r_3;
                let _e355 = wave;
                local_17 = ((_e351 / vec2(_e352)) * _e355);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e357 = local_17;
            let _e358 = slope_1;
            slope_1 = (_e358 + _e357);
            continue;
        } else {
            break;
        }
        continuing {
            let _e360 = layer_4;
            layer_4 = (_e360 + 1i);
        }
    }
    let _e362 = slope_1;
    return (_e362 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_118: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rings: f32;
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

    let _e299 = world_1;
    param_118 = _e299;
    let _e300 = shelterCover_u0028_vf3_u003b((&param_118));
    cover_1 = _e300;
    let _e304 = unnamed_1.weatherData[0i][0u];
    let _e308 = unnamed_1.weatherData[1i][0u];
    let _e309 = cover_1;
    wet = mix(_e304, _e308, _e309);
    let _e314 = unnamed_1.weatherData[0i][2u];
    let _e318 = unnamed_1.weatherData[1i][1u];
    let _e319 = cover_1;
    snow = mix(_e314, _e318, _e319);
    let _e324 = unnamed_1.weatherData[0i][1u];
    let _e325 = cover_1;
    puddles = (_e324 * (1f - _e325));
    let _e331 = unnamed_1.weatherData[20i][3u];
    let _e332 = cover_1;
    rings = (_e331 * (1f - _e332));
    let _e336 = (*geometric)[1u];
    up = clamp(_e336, 0f, 1f);
    let _e338 = world_1;
    let _e343 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e338.xz / vec2(max(_e343, 0.001f)));
    let _e347 = xz_2;
    param_119 = _e347;
    let _e348 = noise2_u0028_vf2_u003b((&param_119));
    let _e350 = xz_2;
    param_120 = ((_e350 * 2.7f) + vec2(3.1f));
    let _e354 = noise2_u0028_vf2_u003b((&param_120));
    let _e357 = xz_2;
    param_121 = ((_e357 * 7.3f) + vec2(1.7f));
    let _e361 = noise2_u0028_vf2_u003b((&param_121));
    pattern = (((0.62f * _e348) + (0.26f * _e354)) + (0.12f * _e361));
    let _e364 = wet;
    if (_e364 > 0f) {
        let _e366 = wet;
        let _e367 = up;
        let _e371 = pattern;
        w_1 = ((_e366 * (0.45f + (0.55f * _e367))) * (0.85f + (0.3f * _e371)));
        let _e375 = w_1;
        w_1 = clamp(_e375, 0f, 1f);
        let _e377 = w_1;
        let _e379 = (*metallic_3);
        let _e383 = (*base_4);
        (*base_4) = (_e383 * (1f - ((0.5f * _e377) * (1f - _e379))));
        let _e385 = (*roughness_6);
        let _e386 = (*roughness_6);
        let _e388 = w_1;
        (*roughness_6) = mix(_e385, min(_e386, 0.12f), _e388);
    }
    let _e390 = puddles;
    let _e392 = up;
    if ((_e390 > 0f) && (_e392 > 0.9f)) {
        let _e395 = puddles;
        let _e398 = puddles;
        let _e401 = pattern;
        let _e404 = up;
        water = (smoothstep(((1f - _e395) - 0.04f), ((1f - _e398) + 0.04f), (1f - _e401)) * smoothstep(0.9f, 0.97f, _e404));
        let _e407 = water;
        let _e409 = (*metallic_3);
        let _e413 = (*base_4);
        (*base_4) = (_e413 * (1f - ((0.35f * _e407) * (1f - _e409))));
        let _e415 = (*metallic_3);
        let _e416 = water;
        (*metallic_3) = mix(_e415, 0f, _e416);
        let _e418 = (*roughness_6);
        let _e419 = water;
        (*roughness_6) = mix(_e418, 0.02f, _e419);
        let _e421 = (*ao_2);
        let _e422 = water;
        (*ao_2) = mix(_e421, 1f, _e422);
        let _e424 = rings;
        if (_e424 > 0f) {
            let _e426 = rings;
            let _e427 = world_1;
            param_122 = _e427.xz;
            let _e431 = unnamed.camera[3u];
            param_123 = _e431;
            let _e432 = ripples_u0028_vf2_u003b_f1_u003b((&param_122), (&param_123));
            local_18 = (_e432 * _e426);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e434 = local_18;
        slope_2 = _e434;
        let _e435 = (*n_14);
        let _e437 = slope_2[0u];
        let _e440 = slope_2[1u];
        let _e444 = water;
        (*n_14) = normalize(mix(_e435, normalize(vec3<f32>(-(_e437), 1f, -(_e440))), vec3(_e444)));
    }
    let _e448 = snow;
    if (_e448 > 0f) {
        let _e450 = up;
        let _e452 = snow;
        let _e455 = snow;
        let _e458 = pattern;
        let _e461 = world_1;
        param_124 = (_e461.xz * 9.1f);
        let _e464 = noise2_u0028_vf2_u003b((&param_124));
        lying = (smoothstep(0.35f, 0.8f, _e450) * smoothstep(((1f - _e452) - 0.1f), ((1f - _e455) + 0.1f), ((1f - (0.5f * _e458)) - (0.5f * _e464))));
        let _e469 = (*base_4);
        let _e470 = lying;
        (*base_4) = mix(_e469, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e470));
        let _e473 = (*metallic_3);
        let _e474 = lying;
        (*metallic_3) = mix(_e473, 0f, _e474);
        let _e476 = (*roughness_6);
        let _e477 = lying;
        (*roughness_6) = mix(_e476, 0.7f, _e477);
        let _e479 = (*ao_2);
        let _e480 = lying;
        (*ao_2) = mix(_e479, 1f, _e480);
        let _e482 = (*n_14);
        let _e483 = (*geometric);
        let _e484 = lying;
        (*n_14) = normalize(mix(_e482, _e483, vec3(_e484)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e273 = gl_FrontFacing_1;
    let _e275 = mapRegion_1[3u];
    return (_e273 == ((i32(_e275) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_19: vec2<f32>;

    let _e276 = mapRegion_1[1u];
    let _e278 = (*bit);
    if ((i32(_e276) & _e278) != 0i) {
        let _e281 = coord_1;
        local_19 = _e281.zw;
    } else {
        let _e283 = coord_1;
        local_19 = _e283.xy;
    }
    let _e285 = local_19;
    return _e285;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e275 = mapRegion_1[0u];
    let _e277 = (*bit_1);
    return ((i32(_e275) & _e277) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_125: i32;
    var param_126: i32;
    var flags: i32;
    var mode: i32;
    var phi_361_: bool;
    var phi_375_: bool;

    let _e279 = unnamed.baseFactor;
    let _e280 = albedo_1;
    base_5 = (_e279 * _e280);
    param_125 = 1i;
    let _e282 = hasMap_u0028_i1_u003b((&param_125));
    if _e282 {
        param_126 = 1i;
        let _e283 = mapUV_u0028_i1_u003b((&param_126));
        let _e284 = textureSample(baseMapTexture, baseMapSampler, _e283);
        let _e285 = base_5;
        base_5 = (_e285 * _e284);
    }
    let _e288 = mapRegion_1[3u];
    flags = i32(_e288);
    let _e290 = flags;
    mode = (_e290 & 3i);
    let _e292 = flags;
    let _e294 = ((_e292 & 4i) == 0i);
    phi_361_ = _e294;
    if _e294 {
        let _e295 = backFace_u0028_();
        phi_361_ = _e295;
    }
    let _e297 = phi_361_;
    if _e297 {
        discard;
    }
    let _e298 = mode;
    let _e299 = (_e298 == 1i);
    phi_375_ = _e299;
    if _e299 {
        let _e301 = base_5[3u];
        let _e303 = mapRegion_1[2u];
        phi_375_ = (_e301 < _e303);
    }
    let _e306 = phi_375_;
    if _e306 {
        discard;
    }
    let _e307 = mode;
    if (_e307 != 2i) {
        base_5[3u] = 1f;
    }
    let _e310 = base_5;
    return _e310;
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

    let _e290 = world_1;
    let _e291 = dpdx(_e290);
    dx = _e291;
    let _e292 = world_1;
    let _e293 = dpdy(_e292);
    dy = _e293;
    param_127 = 2i;
    let _e294 = mapUV_u0028_i1_u003b((&param_127));
    normalUV = _e294;
    let _e295 = normalUV;
    let _e296 = dpdx(_e295);
    uvX = _e296;
    let _e297 = normalUV;
    let _e298 = dpdy(_e297);
    uvY = _e298;
    let _e300 = uvX[0u];
    let _e302 = uvY[1u];
    let _e305 = uvX[1u];
    let _e307 = uvY[0u];
    det_1 = ((_e300 * _e302) - (_e305 * _e307));
    let _e310 = det_1;
    let _e311 = det_1;
    let _e313 = uvX;
    let _e314 = uvX;
    let _e317 = uvY;
    let _e318 = uvY;
    if ((_e310 * _e311) <= ((0.0000000001f * dot(_e313, _e314)) * dot(_e317, _e318))) {
        let _e322 = (*n_15);
        return _e322;
    }
    let _e323 = dx;
    let _e325 = uvY[1u];
    let _e327 = dy;
    let _e329 = uvX[1u];
    let _e332 = det_1;
    du = (((_e323 * _e325) - (_e327 * _e329)) * sign(_e332));
    let _e335 = dy;
    let _e337 = uvX[0u];
    let _e339 = dx;
    let _e341 = uvY[0u];
    let _e344 = det_1;
    dv = (((_e335 * _e337) - (_e339 * _e341)) * sign(_e344));
    let _e347 = du;
    let _e348 = (*n_15);
    let _e349 = (*n_15);
    let _e350 = du;
    tangent = (_e347 - (_e348 * dot(_e349, _e350)));
    let _e354 = tangent;
    let _e355 = tangent;
    let _e357 = du;
    let _e358 = du;
    if (dot(_e354, _e355) <= (0.0000000001f * dot(_e357, _e358))) {
        let _e362 = (*n_15);
        return _e362;
    }
    let _e363 = tangent;
    tangent = normalize(_e363);
    let _e365 = (*n_15);
    let _e366 = tangent;
    bitangent = cross(_e365, _e366);
    let _e368 = bitangent;
    let _e369 = dv;
    handedness = dot(_e368, _e369);
    let _e371 = handedness;
    let _e372 = handedness;
    let _e374 = dv;
    let _e375 = dv;
    if ((_e371 * _e372) <= (0.0000000001f * dot(_e374, _e375))) {
        let _e379 = (*n_15);
        return _e379;
    }
    let _e380 = (*sampleRGB);
    local_20 = ((_e380 * 2f) - vec3(1f));
    let _e386 = unnamed.emissionNormal[3u];
    let _e387 = local_20;
    let _e389 = (_e387.xy * _e386);
    local_20[0u] = _e389.x;
    local_20[1u] = _e389.y;
    let _e394 = tangent;
    let _e396 = local_20[0u];
    let _e398 = bitangent;
    let _e399 = handedness;
    let _e403 = local_20[1u];
    let _e406 = (*n_15);
    let _e408 = local_20[2u];
    param_128 = (((_e394 * _e396) + ((_e398 * sign(_e399)) * _e403)) + (_e406 * _e408));
    let _e411 = (*n_15);
    param_129 = _e411;
    let _e412 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    return _e412;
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
    var phi_5670_: bool;
    var phi_5757_: bool;
    var phi_5765_: bool;
    var phi_5771_: bool;

    let _e410 = unnamed.emissionNormal;
    emission = _e410.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e412 = surfaceNormal_1;
    param_130 = _e412;
    param_131 = vec3<f32>(0f, 1f, 0f);
    let _e413 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    n_16 = _e413;
    let _e414 = world_1;
    let _e415 = dpdx(_e414);
    dpdx_4 = _e415;
    let _e416 = world_1;
    let _e417 = dpdy(_e416);
    dpdy_4 = _e417;
    let _e419 = gl_FragCoord_1[2u];
    let _e420 = dpdx(_e419);
    let _e422 = gl_FragCoord_1[2u];
    let _e423 = dpdy(_e422);
    depthSlope_2 = vec2<f32>(_e420, _e423);
    param_132 = 2i;
    let _e425 = hasMap_u0028_i1_u003b((&param_132));
    if _e425 {
        param_133 = 2i;
        let _e426 = mapUV_u0028_i1_u003b((&param_133));
        let _e427 = textureSample(normalMapTexture, normalMapSampler, _e426);
        encoded = _e427.xyz;
        let _e430 = mapRegion_1[3u];
        if ((i32(_e430) & 16i) != 0i) {
            let _e434 = encoded;
            xy = ((_e434.xy * 2f) - vec2(1f));
            let _e439 = xy;
            let _e440 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e439, _e440))))));
        }
        let _e448 = n_16;
        param_134 = _e448;
        let _e449 = encoded;
        param_135 = _e449;
        let _e450 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_134), (&param_135));
        n_16 = _e450;
    }
    param_136 = 4i;
    let _e451 = hasMap_u0028_i1_u003b((&param_136));
    if _e451 {
        param_137 = 4i;
        let _e452 = mapUV_u0028_i1_u003b((&param_137));
        let _e453 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e452);
        let _e454 = _e453.yz;
        orm[1u] = _e454.x;
        orm[2u] = _e454.y;
    }
    param_138 = 8i;
    let _e459 = hasMap_u0028_i1_u003b((&param_138));
    if _e459 {
        param_139 = 8i;
        let _e460 = mapUV_u0028_i1_u003b((&param_139));
        let _e461 = textureSample(occlusionMapTexture, occlusionMapSampler, _e460);
        orm[0u] = _e461.x;
    }
    param_140 = 16i;
    let _e464 = hasMap_u0028_i1_u003b((&param_140));
    if _e464 {
        param_141 = 16i;
        let _e465 = mapUV_u0028_i1_u003b((&param_141));
        let _e466 = textureSample(emissiveMapTexture, emissiveMapSampler, _e465);
        let _e468 = emission;
        emission = (_e468 * _e466.xyz);
    }
    let _e470 = mappedBase_u0028_();
    base_6 = _e470;
    let _e471 = backFace_u0028_();
    if _e471 {
        let _e472 = n_16;
        n_16 = -(_e472);
    }
    let _e475 = metalRoughOcclusion[0u];
    let _e477 = orm[2u];
    metallic_4 = clamp((_e475 * _e477), 0f, 1f);
    let _e481 = metalRoughOcclusion[1u];
    let _e483 = orm[1u];
    roughness_7 = clamp((_e481 * _e483), 0.045f, 1f);
    let _e487 = orm[0u];
    let _e489 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e487, _e489);
    let _e494 = unnamed_1.weatherData[1i][3u];
    let _e495 = (_e494 > 0f);
    phi_5670_ = _e495;
    if !(_e495) {
        let _e499 = unnamed_1.weatherData[0i];
        let _e502 = unnamed_1.weatherData[0i];
        let _e507 = unnamed_1.weatherData[1i][0u];
        let _e512 = unnamed_1.weatherData[1i][1u];
        phi_5670_ = (((dot(_e499, _e502) + _e507) + _e512) > 0f);
    }
    let _e516 = phi_5670_;
    weather = _e516;
    if NO_WEATHER {
        weather = false;
    }
    let _e517 = weather;
    if _e517 {
        let _e518 = base_6;
        b_3 = _e518.xyz;
        let _e520 = surfaceNormal_1;
        param_142 = _e520;
        param_143 = vec3<f32>(0f, 1f, 0f);
        let _e521 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_142), (&param_143));
        let _e522 = b_3;
        param_144 = _e522;
        let _e523 = metallic_4;
        param_145 = _e523;
        let _e524 = roughness_7;
        param_146 = _e524;
        let _e525 = ao_3;
        param_147 = _e525;
        let _e526 = n_16;
        param_148 = _e526;
        param_149 = _e521;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
        let _e527 = param_144;
        b_3 = _e527;
        let _e528 = param_145;
        metallic_4 = _e528;
        let _e529 = param_146;
        roughness_7 = _e529;
        let _e530 = param_147;
        ao_3 = _e530;
        let _e531 = param_148;
        n_16 = _e531;
        let _e532 = b_3;
        base_6[0u] = _e532.x;
        base_6[1u] = _e532.y;
        base_6[2u] = _e532.z;
    }
    let _e542 = unnamed_1.localLights[2i][3u];
    if (_e542 > 0.5f) {
        let _e545 = metalRoughOcclusion[3u];
        let _e547 = metallic_4;
        local_21 = (clamp(_e545, 0f, 1f) * (1f - _e547));
    } else {
        local_21 = 0f;
    }
    let _e550 = local_21;
    transmittedFraction = _e550;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e551 = base_6;
    let _e553 = transmittedFraction;
    shadedBase = (_e551.xyz * (1f - _e553));
    let _e557 = unnamed.camera;
    let _e559 = world_1;
    param_150 = (_e557.xyz - _e559);
    let _e561 = n_16;
    param_151 = _e561;
    let _e562 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_150), (&param_151));
    v_10 = _e562;
    let _e564 = unnamed.sun;
    param_152 = _e564.xyz;
    param_153 = vec3<f32>(0f, 0f, 0f);
    let _e566 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_152), (&param_153));
    l_5 = _e566;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5757_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e570 = unnamed_1.cascadeView[3u];
        phi_5757_ = (_e570 < 0.5f);
    }
    let _e573 = phi_5757_;
    phi_5765_ = _e573;
    if !(_e573) {
        let _e575 = n_16;
        let _e576 = l_5;
        phi_5765_ = (dot(_e575, _e576) > 0f);
    }
    let _e580 = phi_5765_;
    phi_5771_ = _e580;
    if !(_e580) {
        let _e582 = debugView_u0028_();
        phi_5771_ = (_e582 == 9i);
    }
    let _e585 = phi_5771_;
    if _e585 {
        let _e586 = surfaceNormal_1;
        param_154 = _e586;
        let _e587 = n_16;
        param_155 = _e587;
        let _e588 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_154), (&param_155));
        param_156 = _e588;
        let _e589 = dpdx_4;
        param_157 = _e589;
        let _e590 = dpdy_4;
        param_158 = _e590;
        let _e591 = depthSlope_2;
        param_159 = _e591;
        let _e592 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_156), (&param_157), (&param_158), (&param_159));
        shadow_1 = _e592;
        let _e593 = shadow_1;
        if (_e593 > 0f) {
            let _e597 = unnamed_1.skyLight[0i];
            let _e599 = shadedBase;
            param_160 = _e599;
            let _e600 = metallic_4;
            param_161 = _e600;
            let _e601 = roughness_7;
            param_162 = _e601;
            let _e602 = n_16;
            param_163 = _e602;
            let _e603 = v_10;
            param_164 = _e603;
            let _e604 = l_5;
            param_165 = _e604;
            let _e605 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
            let _e607 = shadow_1;
            direct_1 = ((_e597.xyz * _e605) * _e607);
        }
    }
    first_1 = 0i;
    count_4 = 0i;
    let _e612 = unnamed_1.localLights[0i][0u];
    clustered = (_e612 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e614 = clustered;
    if _e614 {
        let _e617 = unnamed_1.localLights[1i];
        grid_3 = _e617;
        let _e620 = unnamed_1.localLights[2i];
        slices = _e620;
        let _e621 = screenPosition;
        let _e624 = screenPosition[2u];
        ndc_6 = (_e621.xy / vec2(_e624));
        let _e627 = ndc_6;
        let _e631 = grid_3;
        let _e635 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e627 * 0.5f) + vec2(0.5f)) * _e631.xy)), vec2<f32>(0f, 0f), (_e635.xy - vec2(1f))));
        let _e641 = world_1;
        let _e643 = unnamed.camera;
        range_1 = length((_e641 - _e643.xyz));
        let _e647 = range_1;
        let _e649 = slices[0u];
        if (_e647 <= _e649) {
            local_22 = 0i;
        } else {
            let _e651 = range_1;
            let _e653 = slices[0u];
            let _e657 = slices[1u];
            local_22 = i32(floor((log((_e651 / _e653)) * _e657)));
        }
        let _e661 = local_22;
        slice = _e661;
        let _e662 = slice;
        let _e664 = grid_3[2u];
        if (_e662 < i32(_e664)) {
            let _e667 = slice;
            let _e669 = grid_3[1u];
            let _e673 = tile_2[1u];
            let _e676 = grid_3[0u];
            let _e680 = tile_2[0u];
            cluster = ((((_e667 * i32(_e669)) + _e673) * i32(_e676)) + _e680);
            let _e683 = grid_3[3u];
            let _e685 = cluster;
            param_166 = (i32(_e683) + (_e685 / 2i));
            let _e688 = lightTexel_u0028_i1_u003b((&param_166));
            ranges = _e688;
            let _e689 = cluster;
            if ((_e689 & 1i) == 0i) {
                let _e692 = ranges;
                local_23 = _e692.xy;
            } else {
                let _e694 = ranges;
                local_23 = _e694.zw;
            }
            let _e696 = local_23;
            entry_1 = _e696;
            let _e698 = entry_1[0u];
            first_1 = i32(_e698);
            let _e701 = entry_1[1u];
            count_4 = i32(_e701);
        }
    }
    k_3 = 0i;
    loop {
        let _e703 = k_3;
        let _e704 = count_4;
        if (_e703 < _e704) {
            let _e706 = first_1;
            let _e707 = k_3;
            item = (_e706 + _e707);
            let _e712 = unnamed_1.localLights[2i][2u];
            let _e714 = item;
            param_167 = (i32(_e712) + (_e714 / 4i));
            let _e717 = lightTexel_u0028_i1_u003b((&param_167));
            let _e718 = item;
            let _e719 = (_e718 & 3i);
            i_7 = i32(select(select(select(_e717[0i], _e717[1i], (1i == _e719)), _e717[2i], (2i == _e719)), _e717[3i], (3i == _e719)));
            let _e735 = i_7;
            offset_13 = (4i * _e735);
            let _e737 = offset_13;
            param_168 = _e737;
            let _e738 = lightTexel_u0028_i1_u003b((&param_168));
            source = _e738;
            let _e739 = offset_13;
            param_169 = (_e739 + 1i);
            let _e741 = lightTexel_u0028_i1_u003b((&param_169));
            intensity_1 = _e741;
            let _e742 = intensity_1;
            if !(any((_e742.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e747 = source;
            let _e749 = world_1;
            delta_1 = (_e747.xyz - _e749);
            let _e751 = delta_1;
            let _e752 = delta_1;
            d2_ = dot(_e751, _e752);
            let _e755 = source[3u];
            let _e757 = source[3u];
            r2_ = (_e755 * _e757);
            let _e759 = d2_;
            let _e761 = d2_;
            let _e762 = r2_;
            if ((_e759 <= 0.00000000000000000001f) || (_e761 >= _e762)) {
                continue;
            }
            let _e765 = delta_1;
            let _e766 = d2_;
            toward = (_e765 * inverseSqrt(_e766));
            let _e769 = n_16;
            let _e770 = toward;
            if (dot(_e769, _e770) <= 0f) {
                continue;
            }
            let _e773 = d2_;
            let _e774 = r2_;
            ratio = (_e773 / _e774);
            let _e776 = ratio;
            let _e777 = ratio;
            cutoff = max(0f, (1f - (_e776 * _e777)));
            let _e781 = cutoff;
            let _e782 = cutoff;
            let _e784 = d2_;
            attenuation = ((_e781 * _e782) / max(_e784, 0.0001f));
            let _e788 = intensity_1[3u];
            spot_1 = (_e788 > 0.5f);
            let _e790 = offset_13;
            param_170 = (_e790 + 2i);
            let _e792 = lightTexel_u0028_i1_u003b((&param_170));
            cone = _e792;
            let _e793 = offset_13;
            param_171 = (_e793 + 3i);
            let _e795 = lightTexel_u0028_i1_u003b((&param_171));
            settings_1 = _e795;
            let _e796 = spot_1;
            if _e796 {
                let _e797 = cone;
                let _e799 = toward;
                angle = dot(_e797.xyz, -(_e799));
                let _e802 = angle;
                let _e804 = cone[3u];
                if (_e802 <= _e804) {
                    continue;
                }
                let _e807 = settings_1[0u];
                let _e809 = cone[3u];
                if (_e807 > _e809) {
                    let _e812 = cone[3u];
                    let _e814 = settings_1[0u];
                    let _e815 = angle;
                    let _e817 = attenuation;
                    attenuation = (_e817 * smoothstep(_e812, _e814, _e815));
                }
            }
            let _e820 = settings_1[1u];
            if (_e820 > 0.5f) {
                let _e823 = settings_1[1u];
                let _e826 = d2_;
                param_172 = (i32(_e823) - 1i);
                let _e828 = spot_1;
                param_173 = _e828;
                let _e829 = source;
                param_174 = _e829.xyz;
                let _e831 = toward;
                param_175 = _e831;
                param_176 = sqrt(_e826);
                let _e833 = cone[3u];
                param_177 = _e833;
                let _e834 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176), (&param_177));
                let _e835 = attenuation;
                attenuation = (_e835 * _e834);
            }
            let _e837 = shadedBase;
            param_178 = _e837;
            let _e838 = metallic_4;
            param_179 = _e838;
            let _e839 = roughness_7;
            param_180 = _e839;
            let _e840 = n_16;
            param_181 = _e840;
            let _e841 = v_10;
            param_182 = _e841;
            let _e842 = toward;
            param_183 = _e842;
            let _e843 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
            let _e844 = intensity_1;
            let _e847 = attenuation;
            let _e850 = direct_1;
            direct_1 = (_e850 + ((_e843 * _e844.xyz) * (_e847 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e852 = k_3;
            k_3 = (_e852 + 1i);
        }
    }
    let _e854 = shadedBase;
    param_184 = _e854;
    let _e855 = metallic_4;
    param_185 = _e855;
    let _e856 = roughness_7;
    param_186 = _e856;
    let _e857 = ao_3;
    param_187 = _e857;
    let _e858 = n_16;
    param_188 = _e858;
    let _e859 = v_10;
    param_189 = _e859;
    let _e860 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190));
    let _e861 = param_190;
    reflection_2 = _e861;
    ambient_1 = _e860;
    let _e862 = shadedBase;
    param_191 = _e862;
    let _e863 = metallic_4;
    param_192 = _e863;
    let _e864 = ao_3;
    param_193 = _e864;
    let _e865 = n_16;
    param_194 = _e865;
    let _e866 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_191), (&param_192), (&param_193), (&param_194));
    flash_1 = _e866;
    let _e867 = debugView_u0028_();
    view_1 = _e867;
    let _e868 = view_1;
    if (_e868 != 0i) {
        let _e870 = direct_1;
        let _e871 = flash_1;
        let _e875 = unnamed.sun[3u];
        let _e877 = ambient_1;
        let _e878 = reflection_2;
        let _e882 = unnamed.sun[3u];
        let _e884 = reflection_2;
        let _e887 = unnamed.sun[3u];
        let _e889 = view_1;
        param_195 = _e889;
        let _e890 = base_6;
        param_196 = _e890.xyz;
        let _e892 = n_16;
        param_197 = _e892;
        let _e893 = roughness_7;
        param_198 = _e893;
        param_199 = ((_e870 + _e871) * _e875);
        param_200 = ((_e877 - _e878) * _e882);
        param_201 = (_e884 * _e887);
        let _e894 = shadow_1;
        param_202 = _e894;
        let _e895 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_195), (&param_196), (&param_197), (&param_198), (&param_199), (&param_200), (&param_201), (&param_202));
        return _e895;
    }
    let _e896 = flash_1;
    let _e897 = ambient_1;
    ambient_1 = (_e897 + _e896);
    let _e899 = direct_1;
    let _e900 = ambient_1;
    let _e902 = emission;
    param_203 = ((_e899 + _e900) + _e902);
    let _e904 = applyHaze_u0028_vf3_u003b((&param_203));
    let _e907 = unnamed.sun[3u];
    radiance = (_e904 * _e907);
    let _e909 = transmittedFraction;
    if (_e909 > 0f) {
        let _e911 = n_16;
        let _e912 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e911, _e912), 0f, 1f)), 5f)));
        let _e919 = n_16;
        param_204 = _e919;
        let _e920 = v_10;
        param_205 = _e920;
        let _e921 = roughness_7;
        param_206 = _e921;
        let _e922 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_204), (&param_205), (&param_206));
        let _e923 = base_6;
        let _e926 = transmittedFraction;
        let _e927 = fresnelLoss;
        let _e931 = radiance;
        radiance = (_e931 + ((_e922 * _e923.xyz) * (_e926 * (1f - _e927))));
    }
    let _e934 = surfaceMode[1u];
    if (_e934 > 0.5f) {
        let _e936 = radiance;
        let _e939 = clamp(_e936, vec3(0f), vec3(65504f));
        let _e941 = base_6[3u];
        return vec4<f32>(_e939.x, _e939.y, _e939.z, _e941);
    }
    let _e946 = radiance;
    param_207 = _e946;
    let _e947 = linearToSrgb_u0028_vf3_u003b((&param_207));
    let _e949 = base_6[3u];
    return vec4<f32>(_e947.x, _e947.y, _e947.z, _e949);
}

fn main_1() {
    let _e273 = gl_FragCoord_1;
    let _e276 = unnamed.pixelToNdc;
    let _e280 = unnamed.pixelToNdc;
    let _e282 = ((_e273.xy * _e276.xy) + _e280.zw);
    let _e285 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e282.x, _e282.y, 1f, _e285);
    let _e290 = unnamed.drawMaterial;
    let _e291 = _e290.xy;
    let _e293 = unnamed.drawTransmission;
    let _e294 = _e293.yz;
    surfaceMode = vec4<f32>(_e291.x, _e291.y, _e294.x, _e294.y);
    let _e301 = unnamed.drawFactors;
    let _e302 = _e301.xyz;
    let _e305 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e302.x, _e302.y, _e302.z, _e305);
    let _e310 = physicalColor_u0028_();
    pixel = _e310;
    let _e311 = debugView_u0028_();
    if (_e311 == 0i) {
        let _e313 = softEdge_u0028_();
        let _e315 = pixel[3u];
        pixel[3u] = (_e315 * _e313);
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
