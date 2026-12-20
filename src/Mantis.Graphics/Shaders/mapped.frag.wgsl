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
}

@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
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
var<private> gl_FragCoord_1: vec4<f32>;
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

    let _e269 = screenPosition[3u];
    reach = _e269;
    let _e270 = reach;
    if (_e270 <= 0f) {
        return 1f;
    }
    let _e272 = screenPosition;
    let _e275 = screenPosition[2u];
    ndc = (_e272.xy / vec2(_e275));
    let _e278 = ndc;
    uv = ((_e278 * 0.5f) + vec2(0.5f));
    let _e283 = uv[1u];
    uv[1u] = (1f - _e283);
    let _e286 = uv;
    let _e287 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e286, 0f);
    d = _e287.x;
    let _e289 = d;
    if (_e289 >= 0.9999998f) {
        return 1f;
    }
    let _e292 = unnamed_1.cameraInverse;
    let _e293 = ndc;
    let _e294 = d;
    hit = (_e292 * vec4<f32>(_e293.x, _e293.y, _e294, 1f));
    let _e300 = hit[3u];
    let _e301 = hit;
    let _e304 = (_e301.xyz / vec3(_e300));
    hit[0u] = _e304.x;
    hit[1u] = _e304.y;
    hit[2u] = _e304.z;
    let _e311 = hit;
    let _e313 = world_1;
    behind = (_e311.xyz - _e313);
    let _e315 = behind;
    let _e316 = world_1;
    let _e318 = unnamed.camera;
    if (dot(_e315, (_e316 - _e318.xyz)) > 0f) {
        let _e323 = behind;
        local = length(_e323);
    } else {
        local = 0f;
    }
    let _e325 = local;
    gap = _e325;
    let _e326 = reach;
    let _e327 = gap;
    return smoothstep(0f, _e326, _e327);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e261 = mapRegion_1[3u];
    return ((i32(_e261) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e261 = (*c);
    (*c) = clamp(_e261, vec3(0f), vec3(1f));
    let _e265 = (*c);
    let _e270 = (*c);
    let _e272 = (*c);
    return select(((pow(_e265, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e270 * 12.92f), (_e272 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e261 = (*c_1);
    let _e267 = (*c_1);
    let _e270 = (*c_1);
    return select(pow(((_e261 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e267 / vec3(12.92f)), (_e270 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_4141_: bool;

    let _e275 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e275));
    let _e278 = gl_FragCoord_1;
    let _e280 = size;
    uv_1 = (_e278.xy / _e280);
    let _e283 = surfaceMode[3u];
    if (_e283 > 0f) {
        let _e285 = (*v);
        let _e287 = (*n);
        let _e289 = surfaceMode[2u];
        ray = refract(-(_e285), _e287, (1f / max(_e289, 1f)));
        let _e294 = unnamed_1.cameraViewProjection;
        let _e295 = world_1;
        entry = (_e294 * vec4<f32>(_e295.x, _e295.y, _e295.z, 1f));
        let _e302 = unnamed_1.cameraViewProjection;
        let _e303 = world_1;
        let _e304 = ray;
        let _e306 = surfaceMode[3u];
        let _e308 = (_e303 + (_e304 * _e306));
        exitClip = (_e302 * vec4<f32>(_e308.x, _e308.y, _e308.z, 1f));
        let _e315 = entry[3u];
        let _e316 = (_e315 > 0f);
        phi_4141_ = _e316;
        if _e316 {
            let _e318 = exitClip[3u];
            phi_4141_ = (_e318 > 0f);
        }
        let _e321 = phi_4141_;
        if _e321 {
            let _e322 = exitClip;
            let _e325 = exitClip[3u];
            let _e328 = entry;
            let _e331 = entry[3u];
            screenShift = (((_e322.xy / vec2(_e325)) - (_e328.xy / vec2(_e331))) * 0.5f);
            let _e337 = screenShift[1u];
            screenShift[1u] = -(_e337);
            let _e340 = screenShift;
            let _e341 = uv_1;
            uv_1 = (_e341 + _e340);
        }
    }
    let _e343 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e343));
    let _e348 = uv_1;
    let _e349 = size;
    let _e352 = limit;
    let _e354 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e348, (vec2(0.5f) / _e349), _e352));
    c_2 = _e354.xyz;
    let _e356 = (*roughness);
    let _e357 = (*roughness);
    let _e361 = size[1u];
    blurTexels = (((_e356 * _e357) * 0.02f) * _e361);
    let _e363 = blurTexels;
    if (_e363 >= 1f) {
        let _e365 = blurTexels;
        let _e366 = size;
        step_ = (vec2(_e365) / _e366);
        let _e369 = uv_1;
        let _e371 = step_[0u];
        let _e373 = step_[1u];
        let _e376 = size;
        let _e379 = limit;
        let _e381 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e369 + vec2<f32>(_e371, _e373)), (vec2(0.5f) / _e376), _e379));
        let _e383 = c_2;
        c_2 = (_e383 + _e381.xyz);
        let _e385 = uv_1;
        let _e387 = step_[0u];
        let _e390 = step_[1u];
        let _e393 = size;
        let _e396 = limit;
        let _e398 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e385 + vec2<f32>(-(_e387), _e390)), (vec2(0.5f) / _e393), _e396));
        let _e400 = c_2;
        c_2 = (_e400 + _e398.xyz);
        let _e402 = uv_1;
        let _e404 = step_[0u];
        let _e406 = step_[1u];
        let _e410 = size;
        let _e413 = limit;
        let _e415 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e402 + vec2<f32>(_e404, -(_e406))), (vec2(0.5f) / _e410), _e413));
        let _e417 = c_2;
        c_2 = (_e417 + _e415.xyz);
        let _e419 = uv_1;
        let _e420 = step_;
        let _e422 = size;
        let _e425 = limit;
        let _e427 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e419 - _e420), (vec2(0.5f) / _e422), _e425));
        let _e429 = c_2;
        c_2 = (_e429 + _e427.xyz);
        let _e431 = c_2;
        c_2 = (_e431 * 0.2f);
    }
    let _e434 = surfaceMode[1u];
    if (_e434 > 0.5f) {
        let _e436 = c_2;
        local_1 = _e436;
    } else {
        let _e437 = c_2;
        param = _e437;
        let _e438 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e438;
    }
    let _e439 = local_1;
    return _e439;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e264 = unnamed.sun;
    let _e267 = unnamed.sun;
    if (dot(_e264.xyz, _e267.xyz) > 0.00000000000000000001f) {
        let _e271 = (*light);
        local_2 = (0.74f * (1f - pow(_e271, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e275 = local_2;
    away = _e275;
    let _e277 = unnamed.fog;
    let _e279 = away;
    return mix(_e277.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e279));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_1: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e270 = unnamed.fog[3u];
    if (_e270 <= 0f) {
        let _e272 = (*c_3);
        return _e272;
    }
    let _e273 = world_1;
    let _e275 = unnamed.camera;
    path = (_e273 - _e275.xyz);
    let _e278 = path;
    dist = length(_e278);
    let _e280 = path;
    let _e281 = dist;
    let _e286 = unnamed.sun;
    light_1 = max(0f, dot((_e280 / vec3(max(_e281, 0.001f))), _e286.xyz));
    let _e292 = unnamed.fog[3u];
    let _e294 = dist;
    let _e299 = world_1[1u];
    air = (1f - exp(((-(_e292) * max(0f, (_e294 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e299 * 0.05f)), 0f, 1f))))));
    let _e308 = light_1;
    param_1 = _e308;
    let _e309 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e309;
    let _e310 = light_1;
    let _e313 = light_1;
    let _e318 = airColor;
    airColor = (_e318 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e310, 38f)) + (0.29f * pow(_e313, 7f)))));
    let _e320 = (*c_3);
    let _e321 = airColor;
    param_2 = _e321;
    let _e322 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e323 = air;
    return mix(_e320, _e322, vec3(_e323));
}

fn debugDraw_u0028_() -> i32 {
    let _e261 = mapRegion_1[3u];
    return (i32(_e261) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e274 = (*view);
    if (_e274 == 1i) {
        let _e276 = (*base);
        param_3 = _e276;
        let _e277 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e277;
    } else {
        let _e278 = (*view);
        if (_e278 == 2i) {
            let _e280 = (*n_1);
            c_4 = clamp(((_e280 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e287 = (*view);
            if (_e287 == 3i) {
                let _e289 = (*roughness_1);
                c_4 = vec3(_e289);
            } else {
                let _e291 = (*view);
                if (_e291 == 4i) {
                    let _e293 = world_1;
                    let _e295 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e293, _e295.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e304 = (*view);
                    if (_e304 == 5i) {
                        let _e306 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e306 + 1i)) * 10368889u) & 16777215u);
                        let _e311 = id;
                        let _e315 = id;
                        let _e320 = id;
                        c_4 = (vec3<f32>(f32((_e311 >> u32(16i))), f32(((_e315 >> u32(8i)) & 255u)), f32((_e320 & 255u))) / vec3(255f));
                    } else {
                        let _e326 = (*view);
                        if (_e326 == 6i) {
                            let _e328 = (*direct);
                            param_4 = _e328;
                            let _e329 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e329;
                        } else {
                            let _e330 = (*view);
                            if (_e330 == 7i) {
                                let _e332 = (*indirect);
                                param_5 = _e332;
                                let _e333 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e333;
                            } else {
                                let _e334 = (*view);
                                if (_e334 == 8i) {
                                    let _e336 = (*reflection);
                                    param_6 = _e336;
                                    let _e337 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e337;
                                } else {
                                    let _e338 = (*view);
                                    if (_e338 == 9i) {
                                        let _e340 = (*shadow);
                                        c_4 = vec3(_e340);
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
    let _e342 = c_4;
    return vec4<f32>(_e342.x, _e342.y, _e342.z, 1f);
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

    let _e274 = unnamed_1.weatherData[1i][3u];
    count = i32(_e274);
    let _e278 = unnamed_1.weatherData[2i];
    let _e283 = unnamed_1.weatherData[3i][3u];
    slant = (_e278.xy / vec2(max(_e283, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e287 = i;
        if (_e287 < 8i) {
            let _e289 = i;
            let _e290 = count;
            if (_e289 >= _e290) {
                break;
            }
            let _e292 = i;
            let _e297 = unnamed_1.weatherData[(4i + (2i * _e292))];
            lo = _e297.xyz;
            let _e299 = i;
            let _e304 = unnamed_1.weatherData[(5i + (2i * _e299))];
            hi = _e304.xyz;
            let _e307 = lo[1u];
            let _e309 = (*p)[1u];
            h = (_e307 - _e309);
            let _e311 = h;
            if (_e311 < 0f) {
                continue;
            }
            let _e313 = (*p);
            let _e315 = slant;
            let _e316 = h;
            q = (_e313.xz - (_e315 * _e316));
            let _e320 = q[0u];
            let _e322 = lo[0u];
            let _e325 = hi[0u];
            let _e327 = q[0u];
            let _e331 = q[1u];
            let _e333 = lo[2u];
            let _e336 = hi[2u];
            let _e338 = q[1u];
            inside = min(min((_e320 - _e322), (_e325 - _e327)), min((_e331 - _e333), (_e336 - _e338)));
            let _e342 = h;
            edge = (0.08f + (0.03f * _e342));
            let _e345 = cover;
            let _e346 = edge;
            let _e348 = edge;
            let _e349 = inside;
            cover = max(_e345, smoothstep(-(_e346), _e348, _e349));
            continue;
        } else {
            break;
        }
        continuing {
            let _e352 = i;
            i = (_e352 + 1i);
        }
    }
    let _e354 = cover;
    return _e354;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e270 = unnamed_1.weatherData[1i][2u];
    flash = _e270;
    let _e271 = flash;
    if (NO_WEATHER || (_e271 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e274 = world_1;
    param_7 = _e274;
    let _e275 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e275));
    let _e278 = flash;
    let _e279 = open;
    let _e283 = unnamed_1.weatherData[3i];
    let _e286 = (*base_1);
    let _e288 = (*metallic);
    let _e291 = (*ao);
    let _e294 = (*n_2)[1u];
    return (((((_e283.xyz * (_e278 * _e279)) * _e286) * (1f - _e288)) * _e291) * (0.35f + (0.65f * max(_e294, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e262 = (*uv_2);
    let _e263 = (*pitch);
    let _e268 = (*pitch);
    return ((vec2(1f) + (_e262 * (_e263 - 2f))) / vec2(_e268));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_1986_: bool;

    let _e262 = (*ray_1);
    a = abs(_e262);
    let _e265 = a[0u];
    let _e267 = a[1u];
    let _e268 = (_e265 >= _e267);
    phi_1986_ = _e268;
    if _e268 {
        let _e270 = a[0u];
        let _e272 = a[2u];
        phi_1986_ = (_e270 >= _e272);
    }
    let _e275 = phi_1986_;
    if _e275 {
        let _e277 = (*ray_1)[0u];
        return select(1i, 0i, (_e277 >= 0f));
    }
    let _e281 = a[1u];
    let _e283 = a[2u];
    if (_e281 >= _e283) {
        let _e286 = (*ray_1)[1u];
        return select(3i, 2i, (_e286 >= 0f));
    }
    let _e290 = (*ray_1)[2u];
    return select(5i, 4i, (_e290 >= 0f));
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

    let _e270 = (*d_1);
    param_8 = _e270;
    let _e271 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e271;
    let _e272 = face;
    if (_e272 < 2i) {
        let _e274 = face;
        if (_e274 == 0i) {
            let _e277 = (*d_1)[2u];
            local_3 = -(_e277);
        } else {
            let _e280 = (*d_1)[2u];
            local_3 = _e280;
        }
        let _e281 = local_3;
        let _e283 = (*d_1)[1u];
        let _e287 = (*d_1)[0u];
        st = (vec2<f32>(_e281, -(_e283)) / vec2(abs(_e287)));
    } else {
        let _e291 = face;
        if (_e291 < 4i) {
            let _e294 = (*d_1)[0u];
            let _e295 = face;
            if (_e295 == 2i) {
                let _e298 = (*d_1)[2u];
                local_4 = _e298;
            } else {
                let _e300 = (*d_1)[2u];
                local_4 = -(_e300);
            }
            let _e302 = local_4;
            let _e305 = (*d_1)[1u];
            st = (vec2<f32>(_e294, _e302) / vec2(abs(_e305)));
        } else {
            let _e309 = face;
            if (_e309 == 4i) {
                let _e312 = (*d_1)[0u];
                local_5 = _e312;
            } else {
                let _e314 = (*d_1)[0u];
                local_5 = -(_e314);
            }
            let _e316 = local_5;
            let _e318 = (*d_1)[1u];
            let _e322 = (*d_1)[2u];
            st = (vec2<f32>(_e316, -(_e318)) / vec2(abs(_e322)));
        }
    }
    let _e326 = face;
    let _e329 = st;
    param_9 = ((_e329 * 0.5f) + vec2(0.5f));
    let _e333 = (*pitch_1);
    param_10 = _e333;
    let _e334 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e326), 0f) + _e334);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e269 = unnamed_1.localLights[0i][2u];
    c_5 = _e269;
    let _e273 = unnamed_1.localLights[0i][3u];
    s = _e273;
    let _e274 = c_5;
    let _e276 = (*direction)[0u];
    let _e278 = s;
    let _e280 = (*direction)[2u];
    let _e284 = (*direction)[1u];
    let _e285 = s;
    let _e287 = (*direction)[0u];
    let _e289 = c_5;
    let _e291 = (*direction)[2u];
    param_11 = vec3<f32>(((_e274 * _e276) - (_e278 * _e280)), _e284, ((_e285 * _e287) + (_e289 * _e291)));
    let _e295 = (*pitch_2);
    param_12 = _e295;
    let _e296 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e296;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e263 = (*face_1);
    let _e264 = (*layer);
    let _e269 = (*grid);
    let _e271 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e263 + vec2<f32>(0f, (6f + (8f * _e264)))) / _e269), 0f);
    return _e271.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e267 = (*roughness_2);
    row = (_e267 * 5f);
    let _e269 = (*face_2);
    let _e270 = row;
    let _e272 = (*layer_1);
    lo_1 = (_e269 + vec2<f32>(0f, (floor(_e270) + (8f * _e272))));
    let _e277 = (*face_2);
    let _e278 = row;
    let _e280 = (*layer_1);
    hi_1 = (_e277 + vec2<f32>(0f, (ceil(_e278) + (8f * _e280))));
    let _e285 = lo_1;
    let _e286 = (*grid_1);
    let _e288 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e285 / _e286), 0f);
    let _e290 = hi_1;
    let _e291 = (*grid_1);
    let _e293 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e290 / _e291), 0f);
    let _e295 = row;
    return mix(_e288.xyz, _e293.xyz, vec3(fract(_e295)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e270 = (*i_1);
    let _e275 = unnamed_1.reflectionData[(4i + (2i * _e270))];
    center = _e275.xyz;
    let _e277 = (*i_1);
    let _e282 = unnamed_1.reflectionData[(5i + (2i * _e277))];
    extents = _e282.xyz;
    let _e284 = center;
    let _e285 = extents;
    let _e287 = (*p_1);
    low = ((_e284 - _e285) - _e287);
    let _e289 = center;
    let _e290 = extents;
    let _e292 = (*p_1);
    high = ((_e289 + _e290) - _e292);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e294 = axis;
        if (_e294 < 3i) {
            let _e296 = axis;
            let _e298 = (*r)[_e296];
            if (abs(_e298) >= 0.000001f) {
                let _e301 = t;
                let _e302 = axis;
                let _e304 = low[_e302];
                let _e305 = axis;
                let _e307 = (*r)[_e305];
                let _e309 = axis;
                let _e311 = high[_e309];
                let _e312 = axis;
                let _e314 = (*r)[_e312];
                t = min(_e301, max((_e304 / _e307), (_e311 / _e314)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e318 = axis;
            axis = (_e318 + 1i);
        }
    }
    let _e320 = t;
    if (_e320 < 100000000000000000000000000000f) {
        let _e322 = (*p_1);
        let _e323 = (*r);
        let _e324 = t;
        let _e328 = center;
        local_6 = ((_e322 + (_e323 * max(_e324, 0f))) - _e328);
    } else {
        let _e330 = (*r);
        local_6 = _e330;
    }
    let _e331 = local_6;
    return _e331;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e267 = (*i_2);
    let _e272 = unnamed_1.reflectionData[(4i + (2i * _e267))];
    shape = _e272;
    let _e273 = (*i_2);
    let _e278 = unnamed_1.reflectionData[(5i + (2i * _e273))];
    size_1 = _e278;
    let _e279 = size_1;
    let _e281 = (*p_2);
    let _e282 = shape;
    inside_1 = (_e279.xyz - abs((_e281 - _e282.xyz)));
    let _e288 = inside_1[0u];
    let _e290 = inside_1[1u];
    let _e292 = inside_1[2u];
    margin = min(_e288, min(_e290, _e292));
    let _e295 = margin;
    if (_e295 <= 0f) {
        return 0f;
    }
    let _e298 = shape[3u];
    if (_e298 > 0f) {
        let _e300 = margin;
        let _e302 = shape[3u];
        local_7 = min((_e300 / _e302), 1f);
    } else {
        local_7 = 1f;
    }
    let _e305 = local_7;
    return _e305;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3637_: bool;

    phi_3637_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e264 = unnamed_1.reflectionData[3i][0u];
        phi_3637_ = (_e264 < 0.5f);
    }
    let _e267 = phi_3637_;
    if _e267 {
        return 1f;
    }
    let _e268 = gl_FragCoord_1;
    let _e271 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e268.xy), 0i);
    return _e271.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e262 = (*ndc_1);
    uv_3 = ((_e262.xy * 0.5f) + vec2(0.5f));
    let _e268 = uv_3[1u];
    uv_3[1u] = (1f - _e268);
    let _e271 = uv_3;
    return _e271;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_3: ptr<function, vec3<f32>>, v_1: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_1: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start: vec3<f32>;
    var last: f32;
    var found: f32;
    var k: i32;
    var f: f32;
    var t_1: f32;
    var q_1: vec3<f32>;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_2: f32;
    var param_13: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_3: f32;
    var param_14: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_15: vec3<f32>;
    var d_4: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_16: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_17: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3040_: bool;
    var phi_3047_: bool;
    var phi_3055_: bool;
    var phi_3062_: bool;
    var phi_3167_: bool;
    var phi_3188_: bool;

    let _e315 = unnamed_1.reflectionData[0i];
    settings = _e315;
    let _e318 = unnamed_1.reflectionData[1i];
    history = _e318;
    phi_3040_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e323 = unnamed_1.reflectionData[3i][1u];
        phi_3040_ = (_e323 < 0.5f);
    }
    let _e326 = phi_3040_;
    phi_3047_ = _e326;
    if !(_e326) {
        let _e329 = history[2u];
        phi_3047_ = (_e329 < 0.5f);
    }
    let _e332 = phi_3047_;
    phi_3055_ = _e332;
    if !(_e332) {
        let _e334 = (*roughness_3);
        let _e336 = history[0u];
        phi_3055_ = (_e334 >= _e336);
    }
    let _e339 = phi_3055_;
    phi_3062_ = _e339;
    if !(_e339) {
        let _e342 = settings[0u];
        phi_3062_ = (_e342 <= 0f);
    }
    let _e345 = phi_3062_;
    if _e345 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e346 = (*v_1);
    let _e348 = (*n_3);
    r_1 = reflect(-(_e346), _e348);
    let _e351 = settings[1u];
    reach_1 = _e351;
    let _e353 = settings[3u];
    thickness = _e353;
    let _e355 = settings[2u];
    steps = i32(_e355);
    let _e358 = unnamed.camera;
    let _e360 = world_1;
    eyeDistance = distance(_e358.xyz, _e360);
    let _e362 = world_1;
    let _e363 = (*n_3);
    let _e364 = eyeDistance;
    start = (_e362 + (_e363 * max(0.01f, (0.002f * _e364))));
    last = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e369 = k;
        if (_e369 <= 64i) {
            let _e371 = k;
            let _e372 = steps;
            if (_e371 > _e372) {
                break;
            }
            let _e374 = k;
            let _e376 = steps;
            f = (f32(_e374) / f32(_e376));
            let _e379 = reach_1;
            let _e380 = f;
            let _e382 = f;
            t_1 = ((_e379 * _e380) * _e382);
            let _e384 = start;
            let _e385 = r_1;
            let _e386 = t_1;
            q_1 = (_e384 + (_e385 * _e386));
            let _e391 = unnamed_1.reflectionMatrices[0i];
            let _e392 = q_1;
            clip = (_e391 * vec4<f32>(_e392.x, _e392.y, _e392.z, 1f));
            let _e399 = clip[3u];
            if (_e399 <= 0f) {
                break;
            }
            let _e401 = clip;
            let _e404 = clip[3u];
            ndc_2 = (_e401.xyz / vec3(_e404));
            let _e407 = ndc_2;
            let _e411 = any((abs(_e407.xy) > vec2<f32>(1f, 1f)));
            phi_3167_ = _e411;
            if !(_e411) {
                let _e414 = ndc_2[2u];
                phi_3167_ = (_e414 > 1f);
            }
            let _e417 = phi_3167_;
            if _e417 {
                break;
            }
            let _e418 = ndc_2;
            param_13 = _e418;
            let _e419 = historyUV_u0028_vf3_u003b((&param_13));
            let _e420 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e419, 0f);
            d_2 = _e420.x;
            let _e422 = d_2;
            let _e423 = (_e422 < 0.9999998f);
            phi_3188_ = _e423;
            if _e423 {
                let _e424 = d_2;
                let _e426 = ndc_2[2u];
                phi_3188_ = (_e424 < _e426);
            }
            let _e429 = phi_3188_;
            if _e429 {
                let _e432 = unnamed_1.reflectionMatrices[1i];
                let _e433 = ndc_2;
                let _e434 = _e433.xy;
                let _e435 = d_2;
                h_1 = (_e432 * vec4<f32>(_e434.x, _e434.y, _e435, 1f));
                let _e441 = unnamed.camera;
                let _e443 = q_1;
                let _e446 = unnamed.camera;
                let _e448 = h_1;
                let _e451 = h_1[3u];
                gap_1 = (distance(_e441.xyz, _e443) - distance(_e446.xyz, (_e448.xyz / vec3(_e451))));
                let _e456 = gap_1;
                let _e457 = thickness;
                let _e458 = t_1;
                let _e459 = last;
                if (_e456 < (_e457 + (_e458 - _e459))) {
                    let _e463 = t_1;
                    found = _e463;
                    break;
                }
            }
            let _e464 = t_1;
            last = _e464;
            continue;
        } else {
            break;
        }
        continuing {
            let _e465 = k;
            k = (_e465 + 1i);
        }
    }
    let _e467 = found;
    if (_e467 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e469 = last;
    lo_2 = _e469;
    let _e470 = found;
    hi_2 = _e470;
    k_1 = 0i;
    loop {
        let _e471 = k_1;
        if (_e471 < 6i) {
            let _e473 = lo_2;
            let _e474 = hi_2;
            mid = (0.5f * (_e473 + _e474));
            let _e479 = unnamed_1.reflectionMatrices[0i];
            let _e480 = start;
            let _e481 = r_1;
            let _e482 = mid;
            let _e484 = (_e480 + (_e481 * _e482));
            clip_1 = (_e479 * vec4<f32>(_e484.x, _e484.y, _e484.z, 1f));
            let _e490 = clip_1;
            let _e493 = clip_1[3u];
            ndc_3 = (_e490.xyz / vec3(_e493));
            let _e496 = ndc_3;
            param_14 = _e496;
            let _e497 = historyUV_u0028_vf3_u003b((&param_14));
            let _e498 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e497, 0f);
            d_3 = _e498.x;
            let _e500 = d_3;
            let _e502 = ndc_3[2u];
            if (_e500 < _e502) {
                let _e504 = mid;
                hi_2 = _e504;
            } else {
                let _e505 = mid;
                lo_2 = _e505;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e506 = k_1;
            k_1 = (_e506 + 1i);
        }
    }
    let _e510 = unnamed_1.reflectionMatrices[0i];
    let _e511 = start;
    let _e512 = r_1;
    let _e513 = hi_2;
    let _e515 = (_e511 + (_e512 * _e513));
    clip_2 = (_e510 * vec4<f32>(_e515.x, _e515.y, _e515.z, 1f));
    let _e521 = clip_2;
    let _e524 = clip_2[3u];
    ndc_4 = (_e521.xyz / vec3(_e524));
    let _e527 = ndc_4;
    param_15 = _e527;
    let _e528 = historyUV_u0028_vf3_u003b((&param_15));
    uv_4 = _e528;
    let _e529 = uv_4;
    let _e530 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e529, 0f);
    d_4 = _e530.x;
    let _e532 = d_4;
    if (_e532 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e536 = unnamed_1.reflectionMatrices[1i];
    let _e537 = ndc_4;
    let _e538 = _e537.xy;
    let _e539 = d_4;
    h_2 = (_e536 * vec4<f32>(_e538.x, _e538.y, _e539, 1f));
    let _e544 = h_2;
    let _e547 = h_2[3u];
    hit_1 = (_e544.xyz / vec3(_e547));
    let _e552 = unnamed_1.reflectionMatrices[2i];
    let _e553 = hit_1;
    before = (_e552 * vec4<f32>(_e553.x, _e553.y, _e553.z, 1f));
    let _e560 = before[3u];
    if (_e560 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e562 = before;
    let _e565 = before[3u];
    previous = (_e562.xyz / vec3(_e565));
    let _e568 = previous;
    if any((abs(_e568.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e573 = previous;
    param_16 = _e573;
    let _e574 = historyUV_u0028_vf3_u003b((&param_16));
    back = _e574;
    let _e575 = back;
    let _e576 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e575, 0f);
    pd = _e576.x;
    let _e578 = pd;
    if (_e578 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e582 = unnamed_1.reflectionMatrices[3i];
    let _e583 = previous;
    let _e584 = _e583.xy;
    let _e585 = pd;
    ph = (_e582 * vec4<f32>(_e584.x, _e584.y, _e585, 1f));
    let _e590 = thickness;
    let _e593 = unnamed.camera;
    let _e595 = hit_1;
    tolerance = max((0.5f * _e590), (0.02f * distance(_e593.xyz, _e595)));
    let _e599 = ph;
    let _e602 = ph[3u];
    let _e605 = hit_1;
    let _e607 = tolerance;
    if (distance((_e599.xyz / vec3(_e602)), _e605) > _e607) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e609 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e609));
    let _e612 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e612));
    let _e617 = back;
    let _e618 = size_2;
    let _e621 = limit_1;
    let _e623 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e617, (vec2(0.5f) / _e618), _e621), 0f);
    c_6 = _e623.xyz;
    let _e625 = (*roughness_3);
    let _e626 = (*roughness_3);
    let _e628 = hi_2;
    let _e631 = unnamed.camera;
    let _e633 = hit_1;
    spread = min((((_e625 * _e626) * _e628) / max(distance(_e631.xyz, _e633), 0.1f)), 0.05f);
    let _e638 = spread;
    let _e640 = size_2[1u];
    if ((_e638 * _e640) >= 1f) {
        let _e643 = spread;
        let _e645 = size_2[1u];
        let _e648 = size_2[0u];
        let _e650 = spread;
        o = vec2<f32>(((_e643 * _e645) / _e648), _e650);
        let _e652 = back;
        let _e653 = o;
        let _e655 = size_2;
        let _e658 = limit_1;
        let _e660 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e652 + _e653), (vec2(0.5f) / _e655), _e658), 0f);
        let _e662 = c_6;
        c_6 = (_e662 + _e660.xyz);
        let _e664 = back;
        let _e665 = o;
        let _e667 = size_2;
        let _e670 = limit_1;
        let _e672 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e664 - _e665), (vec2(0.5f) / _e667), _e670), 0f);
        let _e674 = c_6;
        c_6 = (_e674 + _e672.xyz);
        let _e676 = back;
        let _e678 = o[0u];
        let _e680 = o[1u];
        let _e684 = size_2;
        let _e687 = limit_1;
        let _e689 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e676 + vec2<f32>(_e678, -(_e680))), (vec2(0.5f) / _e684), _e687), 0f);
        let _e691 = c_6;
        c_6 = (_e691 + _e689.xyz);
        let _e693 = back;
        let _e695 = o[0u];
        let _e698 = o[1u];
        let _e701 = size_2;
        let _e704 = limit_1;
        let _e706 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e693 + vec2<f32>(-(_e695), _e698)), (vec2(0.5f) / _e701), _e704), 0f);
        let _e708 = c_6;
        c_6 = (_e708 + _e706.xyz);
        let _e710 = c_6;
        c_6 = (_e710 * 0.2f);
    }
    let _e713 = surfaceMode[1u];
    if (_e713 < 0.5f) {
        let _e715 = c_6;
        param_17 = _e715;
        let _e716 = srgbToLinear_u0028_vf3_u003b((&param_17));
        c_6 = _e716;
    }
    let _e719 = unnamed.sun[3u];
    let _e721 = c_6;
    c_6 = (_e721 / vec3(max(_e719, 0.000001f)));
    let _e724 = uv_4;
    let _e725 = uv_4;
    let _e729 = back;
    let _e730 = back;
    edge_1 = min(min(_e724, (vec2(1f) - _e725)), min(_e729, (vec2(1f) - _e730)));
    let _e736 = edge_1[0u];
    let _e738 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e736, _e738));
    let _e741 = hi_2;
    let _e742 = reach_1;
    let _e746 = confidence;
    confidence = (_e746 * (1f - smoothstep(0.75f, 1f, (_e741 / _e742))));
    let _e749 = history[0u];
    let _e752 = history[0u];
    let _e753 = (*roughness_3);
    let _e756 = confidence;
    confidence = (_e756 * (1f - smoothstep((0.7f * _e749), _e752, _e753)));
    let _e758 = r_1;
    let _e759 = (*v_1);
    let _e763 = confidence;
    confidence = (_e763 * (1f - smoothstep(0.55f, 0.9f, dot(_e758, _e759))));
    let _e765 = c_6;
    let _e766 = max(_e765, vec3<f32>(0f, 0f, 0f));
    let _e767 = confidence;
    let _e769 = settings[0u];
    return vec4<f32>(_e766.x, _e766.y, _e766.z, (_e767 * _e769));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_4: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_18: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: f32;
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
    var i_3: i32;
    var w: f32;
    var param_21: i32;
    var param_22: vec3<f32>;
    var scale: f32;
    var param_23: i32;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: f32;
    var param_28: vec2<f32>;
    var param_29: f32;
    var param_30: f32;
    var param_31: vec2<f32>;
    var param_32: vec3<f32>;
    var param_33: f32;
    var param_34: vec2<f32>;
    var param_35: f32;
    var param_36: vec2<f32>;
    var param_37: vec3<f32>;
    var param_38: f32;
    var param_39: vec2<f32>;
    var param_40: f32;
    var param_41: f32;
    var param_42: vec2<f32>;
    var param_43: vec3<f32>;
    var param_44: f32;
    var param_45: vec2<f32>;
    var param_46: f32;
    var param_47: vec2<f32>;
    var lut: vec2<f32>;
    var param_48: vec2<f32>;
    var param_49: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_1: vec3<f32>;

    let _e326 = unnamed_1.localLights[0i][1u];
    intensity = _e326;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e327 = (*n_4);
    param_18 = _e327;
    let _e328 = (*v_2);
    param_19 = _e328;
    let _e329 = (*roughness_4);
    param_20 = _e329;
    let _e330 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_18), (&param_19), (&param_20));
    traced = _e330;
    let _e331 = screenOcclusion_u0028_();
    let _e332 = (*ao_1);
    (*ao_1) = (_e332 * _e331);
    let _e334 = intensity;
    if (_e334 < 0f) {
        let _e336 = (*base_2);
        let _e338 = (*metallic_1);
        ambient = ((_e336 * 0.12f) * (1f - _e338));
        let _e342 = traced[3u];
        if (_e342 > 0f) {
            let _e344 = (*n_4);
            let _e345 = (*v_2);
            nv = clamp(dot(_e344, _e345), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e348 = (*roughness_4);
            let _e349 = c0_;
            let _e351 = c1_;
            q_2 = ((_e349 * _e348) + _e351);
            let _e354 = q_2[0u];
            let _e356 = q_2[0u];
            let _e358 = nv;
            let _e363 = q_2[0u];
            let _e366 = q_2[1u];
            a004_ = ((min((_e354 * _e356), exp2((-9.28f * _e358))) * _e363) + _e366);
            let _e368 = a004_;
            let _e370 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e368) + _e370.zw);
            let _e373 = traced;
            let _e376 = traced[3u];
            let _e378 = (*base_2);
            let _e379 = (*metallic_1);
            let _e383 = ab[0u];
            let _e386 = ab[1u];
            let _e390 = (*ao_1);
            (*reflection_1) = (((_e373.xyz * _e376) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e378, vec3(_e379)) * _e383) + vec3(_e386))) * _e390);
        }
        let _e392 = ambient;
        let _e393 = (*ao_1);
        let _e395 = (*reflection_1);
        return ((_e392 * _e393) + _e395);
    }
    let _e400 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e400, 1f);
    let _e402 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e402));
    let _e405 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e405).x) / 6f);
    let _e410 = (*v_2);
    let _e412 = (*n_4);
    r_2 = reflect(-(_e410), _e412);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e417 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e417);
    if NO_PROBES {
        probes = 0i;
    }
    i_3 = 0i;
    loop {
        let _e419 = i_3;
        if (_e419 < 4i) {
            let _e421 = i_3;
            let _e422 = probes;
            let _e424 = rest;
            if ((_e421 >= _e422) || (_e424 <= 0f)) {
                break;
            }
            let _e427 = i_3;
            param_21 = _e427;
            let _e428 = world_1;
            param_22 = _e428;
            let _e429 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_21), (&param_22));
            let _e430 = rest;
            w = min(_e429, _e430);
            let _e432 = w;
            if (_e432 <= 0f) {
                continue;
            }
            let _e434 = w;
            let _e435 = i_3;
            let _e441 = unnamed_1.reflectionData[(5i + (2i * _e435))][3u];
            scale = (_e434 * _e441);
            let _e443 = scale;
            let _e444 = i_3;
            param_23 = _e444;
            let _e445 = world_1;
            param_24 = _e445;
            let _e446 = r_2;
            param_25 = _e446;
            let _e447 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_23), (&param_24), (&param_25));
            param_26 = _e447;
            let _e448 = pitch_3;
            param_27 = _e448;
            let _e449 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_26), (&param_27));
            let _e450 = i_3;
            param_28 = _e449;
            param_29 = f32((_e450 + 1i));
            let _e453 = (*roughness_4);
            param_30 = _e453;
            let _e454 = grid_2;
            param_31 = _e454;
            let _e455 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_28), (&param_29), (&param_30), (&param_31));
            let _e457 = prefiltered;
            prefiltered = (_e457 + (_e455 * _e443));
            let _e459 = scale;
            let _e460 = (*n_4);
            param_32 = _e460;
            let _e461 = pitch_3;
            param_33 = _e461;
            let _e462 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_32), (&param_33));
            let _e463 = i_3;
            param_34 = _e462;
            param_35 = f32((_e463 + 1i));
            let _e466 = grid_2;
            param_36 = _e466;
            let _e467 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_34), (&param_35), (&param_36));
            let _e469 = irradianceOverPi;
            irradianceOverPi = (_e469 + (_e467 * _e459));
            let _e471 = w;
            let _e472 = rest;
            rest = (_e472 - _e471);
            continue;
        } else {
            break;
        }
        continuing {
            let _e474 = i_3;
            i_3 = (_e474 + 1i);
        }
    }
    let _e476 = rest;
    if (_e476 > 0f) {
        let _e478 = rest;
        let _e479 = intensity;
        let _e481 = r_2;
        param_37 = _e481;
        let _e482 = pitch_3;
        param_38 = _e482;
        let _e483 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_37), (&param_38));
        param_39 = _e483;
        param_40 = 0f;
        let _e484 = (*roughness_4);
        param_41 = _e484;
        let _e485 = grid_2;
        param_42 = _e485;
        let _e486 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_39), (&param_40), (&param_41), (&param_42));
        let _e488 = prefiltered;
        prefiltered = (_e488 + (_e486 * (_e478 * _e479)));
        let _e490 = rest;
        let _e491 = intensity;
        let _e493 = (*n_4);
        param_43 = _e493;
        let _e494 = pitch_3;
        param_44 = _e494;
        let _e495 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_43), (&param_44));
        param_45 = _e495;
        param_46 = 0f;
        let _e496 = grid_2;
        param_47 = _e496;
        let _e497 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_45), (&param_46), (&param_47));
        let _e499 = irradianceOverPi;
        irradianceOverPi = (_e499 + (_e497 * (_e490 * _e491)));
    }
    let _e501 = prefiltered;
    let _e502 = traced;
    let _e505 = traced[3u];
    prefiltered = mix(_e501, _e502.xyz, vec3(_e505));
    let _e508 = (*n_4);
    let _e509 = (*v_2);
    let _e512 = (*roughness_4);
    param_48 = vec2<f32>(clamp(dot(_e508, _e509), 0f, 1f), _e512);
    let _e514 = pitch_3;
    param_49 = _e514;
    let _e515 = innerTile_u0028_vf2_u003b_f1_u003b((&param_48), (&param_49));
    lut = _e515;
    let _e516 = lut;
    let _e518 = grid_2;
    let _e520 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e516 + vec2<f32>(0f, 7f)) / _e518), 0f);
    ab_1 = _e520.xy;
    let _e522 = (*base_2);
    let _e523 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e522, vec3(_e523));
    let _e526 = f0_;
    let _e528 = ab_1[0u];
    let _e531 = ab_1[1u];
    f_1 = ((_e526 * _e528) + vec3(_e531));
    let _e534 = (*ao_1);
    let _e535 = prefiltered;
    let _e537 = f_1;
    (*reflection_1) = ((_e535 * _e534) * _e537);
    let _e539 = (*reflection_1);
    let _e540 = (*ao_1);
    let _e541 = irradianceOverPi;
    let _e543 = (*base_2);
    let _e545 = (*metallic_1);
    let _e548 = f_1;
    return (_e539 + ((((_e541 * _e540) * _e543) * (1f - _e545)) * (vec3(1f) - _e548)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e264 = (*v_3);
    let _e265 = (*v_3);
    length2_ = dot(_e264, _e265);
    let _e267 = length2_;
    if (_e267 > 0.00000000000000000001f) {
        let _e269 = (*v_3);
        let _e270 = length2_;
        local_8 = (_e269 * inverseSqrt(_e270));
    } else {
        let _e273 = (*fallback);
        local_8 = _e273;
    }
    let _e274 = local_8;
    return _e274;
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_50: vec3<f32>;
    var param_51: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_9: i32;
    var param_52: vec3<f32>;
    var clip_3: vec4<f32>;
    var p_3: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel: vec2<f32>;
    var first: vec2<f32>;
    var origin: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_2: vec2<f32>;
    var z: f32;
    var a_1: f32;
    var b: f32;
    var c_7: f32;
    var d_5: f32;
    var phi_2143_: bool;
    var phi_2154_: bool;

    let _e291 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e291));
    let _e294 = size_3;
    tile = (_e294 / vec2<f32>(6f, 4f));
    let _e296 = (*distanceToLight);
    let _e299 = tile[0u];
    footprint = ((2f * _e296) / _e299);
    let _e301 = (*spot);
    if _e301 {
        let _e302 = (*outerCos);
        let _e303 = (*outerCos);
        let _e308 = (*outerCos);
        let _e312 = footprint;
        footprint = (_e312 * min(1f, (sqrt(max(0f, (1f - (_e302 * _e303)))) / max(0.001f, _e308))));
    }
    let _e314 = surfaceNormal_1;
    param_50 = _e314;
    param_51 = vec3<f32>(0f, 1f, 0f);
    let _e315 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_50), (&param_51));
    normal = _e315;
    let _e316 = normal;
    let _e317 = (*l);
    nl = dot(_e316, _e317);
    let _e319 = nl;
    if (_e319 < 0f) {
        let _e321 = normal;
        normal = -(_e321);
    }
    let _e323 = world_1;
    let _e324 = footprint;
    let _e325 = normal;
    let _e326 = nl;
    let _e327 = nl;
    let _e333 = (*l);
    receiver = (_e323 + (((_e325 * sqrt(max(0f, (1f - (_e326 * _e327))))) + (_e333 * 0.125f)) * _e324));
    let _e338 = (*spot);
    if _e338 {
        local_9 = 0i;
    } else {
        let _e339 = receiver;
        let _e340 = (*position);
        param_52 = (_e339 - _e340);
        let _e342 = pointFace_u0028_vf3_u003b((&param_52));
        local_9 = _e342;
    }
    let _e343 = local_9;
    face_3 = _e343;
    let _e344 = (*slot);
    let _e346 = face_3;
    let _e350 = unnamed_1.localMatrices[((6i * _e344) + _e346)];
    let _e351 = receiver;
    clip_3 = (_e350 * vec4<f32>(_e351.x, _e351.y, _e351.z, 1f));
    let _e358 = clip_3[3u];
    if (_e358 <= 0f) {
        return 1f;
    }
    let _e360 = clip_3;
    let _e363 = clip_3[3u];
    p_3 = (_e360.xyz / vec3(_e363));
    let _e367 = p_3[2u];
    let _e368 = (_e367 < 0f);
    phi_2143_ = _e368;
    if !(_e368) {
        let _e371 = p_3[2u];
        phi_2143_ = (_e371 > 1f);
    }
    let _e374 = phi_2143_;
    phi_2154_ = _e374;
    if !(_e374) {
        let _e376 = p_3;
        phi_2154_ = any((abs(_e376.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e382 = phi_2154_;
    if _e382 {
        return 1f;
    }
    let _e383 = p_3;
    uv_5 = ((_e383.xy * 0.5f) + vec2(0.5f));
    let _e389 = uv_5[1u];
    uv_5[1u] = (1f - _e389);
    let _e392 = uv_5;
    let _e393 = tile;
    texel = ((_e392 * _e393) - vec2(0.5f));
    let _e397 = texel;
    first = (floor(_e397) + vec2(0.5f));
    let _e401 = tile;
    let _e402 = face_3;
    let _e404 = (*slot);
    origin = (_e401 * vec2<f32>(f32(_e402), f32(_e404)));
    let _e408 = origin;
    let _e409 = first;
    let _e410 = tile;
    let _e415 = size_3;
    lo_3 = ((_e408 + clamp(_e409, vec2<f32>(0.5f, 0.5f), (_e410 - vec2(0.5f)))) / _e415);
    let _e417 = origin;
    let _e418 = first;
    let _e421 = tile;
    let _e426 = size_3;
    hi_3 = ((_e417 + clamp((_e418 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e421 - vec2(0.5f)))) / _e426);
    let _e428 = texel;
    f_2 = fract(_e428);
    let _e431 = p_3[2u];
    z = (_e431 - 0.0000005f);
    let _e433 = z;
    let _e434 = lo_3;
    let _e435 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e434, 0f);
    a_1 = step(_e433, _e435.x);
    let _e438 = z;
    let _e440 = hi_3[0u];
    let _e442 = lo_3[1u];
    let _e444 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e440, _e442), 0f);
    b = step(_e438, _e444.x);
    let _e447 = z;
    let _e449 = lo_3[0u];
    let _e451 = hi_3[1u];
    let _e453 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e449, _e451), 0f);
    c_7 = step(_e447, _e453.x);
    let _e456 = z;
    let _e457 = hi_3;
    let _e458 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e457, 0f);
    d_5 = step(_e456, _e458.x);
    let _e461 = a_1;
    let _e462 = b;
    let _e464 = f_2[0u];
    let _e466 = c_7;
    let _e467 = d_5;
    let _e469 = f_2[0u];
    let _e472 = f_2[1u];
    return mix(mix(_e461, _e462, _e464), mix(_e466, _e467, _e469), _e472);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e261 = (*index);
    let _e263 = (*index);
    let _e267 = textureLoad(localLightDataTexture, vec2<i32>((_e261 & 255i), (_e263 >> u32(8i))), 0i);
    return _e267;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, n_5: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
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
    var local_10: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e283 = (*v_4);
    let _e284 = (*l_1);
    param_53 = (_e283 + _e284);
    let _e286 = (*n_5);
    param_54 = _e286;
    let _e287 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_53), (&param_54));
    h_3 = _e287;
    let _e288 = (*n_5);
    let _e289 = (*l_1);
    nl_1 = clamp(dot(_e288, _e289), 0f, 1f);
    let _e292 = (*n_5);
    let _e293 = (*v_4);
    nv_1 = clamp(dot(_e292, _e293), 0f, 1f);
    let _e296 = (*n_5);
    let _e297 = h_3;
    nh = clamp(dot(_e296, _e297), 0f, 1f);
    let _e300 = (*v_4);
    let _e301 = h_3;
    vh = clamp(dot(_e300, _e301), 0f, 1f);
    let _e304 = (*roughness_5);
    let _e305 = (*roughness_5);
    alpha = (_e304 * _e305);
    let _e307 = alpha;
    let _e308 = alpha;
    a2_ = (_e307 * _e308);
    let _e310 = nh;
    let _e311 = nh;
    let _e314 = a2_;
    let _e315 = nh;
    let _e317 = nh;
    f_3 = ((1f - (_e310 * _e311)) + ((_e314 * _e315) * _e317));
    let _e320 = a2_;
    let _e321 = f_3;
    let _e323 = f_3;
    distribution = (_e320 / ((3.1415927f * _e321) * _e323));
    let _e326 = nl_1;
    let _e327 = nv_1;
    let _e328 = nv_1;
    let _e330 = a2_;
    let _e333 = a2_;
    let _e337 = nv_1;
    let _e338 = nl_1;
    let _e339 = nl_1;
    let _e341 = a2_;
    let _e344 = a2_;
    smith = ((_e326 * sqrt((((_e327 * _e328) * (1f - _e330)) + _e333))) + (_e337 * sqrt((((_e338 * _e339) * (1f - _e341)) + _e344))));
    let _e349 = smith;
    if (_e349 > 0f) {
        let _e351 = distribution;
        let _e352 = smith;
        local_10 = (_e351 * (0.5f / _e352));
    } else {
        local_10 = 0f;
    }
    let _e355 = local_10;
    specular = _e355;
    let _e356 = vh;
    schlick = pow((1f - _e356), 5f);
    let _e359 = (*base_3);
    let _e362 = specular;
    let _e364 = schlick;
    dielectric = mix((_e359 / vec3(3.1415927f)), vec3(_e362), vec3((0.04f + (0.96f * _e364))));
    let _e369 = (*base_3);
    let _e370 = schlick;
    let _e373 = specular;
    metal = (mix(_e369, vec3<f32>(1f, 1f, 1f), vec3(_e370)) * _e373);
    let _e375 = nl_1;
    let _e377 = dielectric;
    let _e378 = metal;
    let _e379 = (*metallic_2);
    return (mix(_e377, _e378, vec3(_e379)) * (3.1415927f * _e375));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> f32 {
    var reach_2: f32;
    var start_1: vec3<f32>;
    var k_2: i32;
    var q_3: vec3<f32>;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var d_6: f32;
    var hit_2: vec4<f32>;
    var gap_2: f32;
    var phi_986_: bool;
    var phi_1051_: bool;
    var phi_1058_: bool;

    let _e275 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e275;
    let _e276 = reach_2;
    let _e278 = (NO_CONTACT_SHADOWS || (_e276 <= 0f));
    phi_986_ = _e278;
    if !(_e278) {
        let _e280 = (*n_6);
        let _e281 = (*l_2);
        phi_986_ = (dot(_e280, _e281) <= 0f);
    }
    let _e285 = phi_986_;
    if _e285 {
        return 1f;
    }
    let _e286 = (*p_4);
    let _e287 = (*n_6);
    let _e288 = reach_2;
    start_1 = (_e286 + (_e287 * (0.02f * _e288)));
    k_2 = 1i;
    loop {
        let _e292 = k_2;
        if (_e292 <= 8i) {
            let _e294 = start_1;
            let _e295 = (*l_2);
            let _e296 = reach_2;
            let _e297 = k_2;
            q_3 = (_e294 + (_e295 * ((_e296 * f32(_e297)) / 8f)));
            let _e304 = unnamed_1.cameraViewProjection;
            let _e305 = q_3;
            clip_4 = (_e304 * vec4<f32>(_e305.x, _e305.y, _e305.z, 1f));
            let _e312 = clip_4[3u];
            if (_e312 <= 0f) {
                break;
            }
            let _e314 = clip_4;
            let _e317 = clip_4[3u];
            ndc_5 = (_e314.xyz / vec3(_e317));
            let _e320 = ndc_5;
            let _e324 = any((abs(_e320.xy) > vec2<f32>(1f, 1f)));
            phi_1051_ = _e324;
            if !(_e324) {
                let _e327 = ndc_5[2u];
                phi_1051_ = (_e327 < 0f);
            }
            let _e330 = phi_1051_;
            phi_1058_ = _e330;
            if !(_e330) {
                let _e333 = ndc_5[2u];
                phi_1058_ = (_e333 > 1f);
            }
            let _e336 = phi_1058_;
            if _e336 {
                break;
            }
            let _e337 = ndc_5;
            uv_6 = ((_e337.xy * 0.5f) + vec2(0.5f));
            let _e343 = uv_6[1u];
            uv_6[1u] = (1f - _e343);
            let _e346 = uv_6;
            let _e347 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e346, 0f);
            d_6 = _e347.x;
            let _e349 = d_6;
            let _e351 = ndc_5[2u];
            if (_e349 >= _e351) {
                continue;
            }
            let _e354 = unnamed_1.cameraInverse;
            let _e355 = ndc_5;
            let _e356 = _e355.xy;
            let _e357 = d_6;
            hit_2 = (_e354 * vec4<f32>(_e356.x, _e356.y, _e357, 1f));
            let _e363 = hit_2[3u];
            let _e364 = hit_2;
            let _e367 = (_e364.xyz / vec3(_e363));
            hit_2[0u] = _e367.x;
            hit_2[1u] = _e367.y;
            hit_2[2u] = _e367.z;
            let _e375 = unnamed.camera;
            let _e377 = q_3;
            let _e380 = unnamed.camera;
            let _e382 = hit_2;
            gap_2 = (distance(_e375.xyz, _e377) - distance(_e380.xyz, _e382.xyz));
            let _e386 = gap_2;
            let _e387 = reach_2;
            let _e390 = gap_2;
            let _e391 = reach_2;
            if ((_e386 > (0.01f * _e387)) && (_e390 < _e391)) {
                let _e394 = k_2;
                return (f32((_e394 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e398 = k_2;
            k_2 = (_e398 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_4: ptr<function, i32>, p_5: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_1: f32;
    var count_1: f32;
    var size_4: f32;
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
    var local_11: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_5: f32;
    var k_3: i32;
    var offset: vec2<f32>;
    var indexable: array<vec2<f32>, 12>;
    var q_4: vec2<f32>;
    var plane: f32;

    let _e289 = (*i_4);
    let _e292 = unnamed_1.cascadeTexels[_e289];
    texel_1 = _e292;
    let _e295 = unnamed_1.cascadeView[3u];
    count_1 = _e295;
    let _e296 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e296).y);
    let _e302 = unnamed_1.cascadeSettings[1u];
    let _e303 = texel_1;
    let _e304 = size_4;
    let _e307 = size_4;
    radius = max((_e302 / (_e303 * _e304)), (1.5f / _e307));
    let _e310 = (*i_4);
    let _e313 = unnamed_1.cascadeMatrices[_e310];
    m = _e313;
    let _e314 = m;
    let _e315 = (*p_5);
    let _e316 = (*n_7);
    let _e317 = texel_1;
    let _e320 = (_e315 + (_e316 * (1.4f * _e317)));
    c_8 = (_e314 * vec4<f32>(_e320.x, _e320.y, _e320.z, 1f));
    let _e326 = m;
    let _e327 = (*dpdx_);
    ex = (_e326 * vec4<f32>(_e327.x, _e327.y, _e327.z, 0f)).xyz;
    let _e334 = m;
    let _e335 = (*dpdy_);
    ey = (_e334 * vec4<f32>(_e335.x, _e335.y, _e335.z, 0f)).xyz;
    let _e342 = ex;
    ux = (_e342.xy * 0.5f);
    let _e345 = ey;
    uy = (_e345.xy * 0.5f);
    let _e348 = c_8;
    uv_7 = ((_e348.xy * 0.5f) + vec2(0.5f));
    let _e354 = uv_7[1u];
    uv_7[1u] = (1f - _e354);
    let _e358 = ux[1u];
    ux[1u] = -(_e358);
    let _e362 = uy[1u];
    uy[1u] = -(_e362);
    let _e366 = ux[0u];
    let _e368 = uy[1u];
    let _e371 = ux[1u];
    let _e373 = uy[0u];
    det = ((_e366 * _e368) - (_e371 * _e373));
    let _e376 = det;
    if (abs(_e376) > 0.00000000000001f) {
        let _e380 = ex[2u];
        let _e382 = uy[1u];
        let _e385 = ey[2u];
        let _e387 = ux[1u];
        let _e391 = ey[2u];
        let _e393 = ux[0u];
        let _e396 = ex[2u];
        let _e398 = uy[0u];
        let _e402 = det;
        local_11 = (vec2<f32>(((_e380 * _e382) - (_e385 * _e387)), ((_e391 * _e393) - (_e396 * _e398))) / vec2(_e402));
    } else {
        local_11 = vec2<f32>(0f, 0f);
    }
    let _e405 = local_11;
    slope = _e405;
    let _e406 = radius;
    let _e408 = texel_1;
    let _e410 = size_4;
    let _e412 = (*i_4);
    let _e415 = unnamed_1.cascadeDepths[_e412];
    limit_2 = ((((4f * _e406) * _e408) * _e410) / _e415);
    let _e418 = c_8[2u];
    let _e419 = texel_1;
    let _e421 = (*i_4);
    let _e424 = unnamed_1.cascadeDepths[_e421];
    let _e427 = slope;
    let _e429 = size_4;
    let _e431 = limit_2;
    z_1 = ((_e418 - ((0.6f * _e419) / _e424)) - min((length(_e427) / _e429), _e431));
    let _e434 = size_4;
    lo_4 = vec2((0.5f / _e434));
    let _e437 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e437);
    v_5 = 0f;
    k_3 = 0i;
    loop {
        let _e439 = k_3;
        if (_e439 < 12i) {
            let _e441 = k_3;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e443 = indexable[_e441];
            let _e444 = radius;
            offset = (_e443 * _e444);
            let _e446 = uv_7;
            let _e447 = offset;
            let _e449 = lo_4;
            let _e450 = hi_4;
            q_4 = clamp((_e446 + _e447), _e449, _e450);
            let _e452 = z_1;
            let _e453 = slope;
            let _e454 = offset;
            let _e456 = limit_2;
            let _e458 = limit_2;
            plane = (_e452 + clamp(dot(_e453, _e454), -(_e456), _e458));
            let _e461 = plane;
            let _e462 = (*i_4);
            let _e465 = q_4[0u];
            let _e467 = count_1;
            let _e470 = q_4[1u];
            let _e472 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e462) + _e465) / _e467), _e470), 0f);
            let _e475 = v_5;
            v_5 = (_e475 + step(_e461, _e472.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e477 = k_3;
            k_3 = (_e477 + 1i);
        }
    }
    let _e479 = v_5;
    return (_e479 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_6: ptr<function, vec3<f32>>, n_8: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_2: i32;
    var previous_1: f32;
    var i_5: i32;
    var split: f32;
    var v_6: f32;
    var param_55: i32;
    var param_56: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var band: f32;
    var f_4: f32;
    var local_12: f32;
    var local_13: f32;
    var param_60: i32;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;

    let _e284 = (*p_6);
    let _e286 = unnamed.camera;
    let _e290 = unnamed_1.cascadeView;
    depth = dot((_e284 - _e286.xyz), _e290.xyz);
    let _e295 = unnamed_1.cascadeView[3u];
    count_2 = i32(_e295);
    let _e299 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e299;
    i_5 = 0i;
    loop {
        let _e300 = i_5;
        if (_e300 < 4i) {
            let _e302 = i_5;
            let _e303 = count_2;
            if (_e302 >= _e303) {
                break;
            }
            let _e305 = i_5;
            let _e308 = unnamed_1.cascadeSplits[_e305];
            split = _e308;
            let _e309 = depth;
            let _e310 = split;
            if (_e309 <= _e310) {
                let _e312 = i_5;
                param_55 = _e312;
                let _e313 = (*p_6);
                param_56 = _e313;
                let _e314 = (*n_8);
                param_57 = _e314;
                let _e315 = (*dpdx_1);
                param_58 = _e315;
                let _e316 = (*dpdy_1);
                param_59 = _e316;
                let _e317 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58), (&param_59));
                v_6 = _e317;
                let _e318 = split;
                let _e319 = previous_1;
                let _e323 = unnamed_1.cascadeSettings[0u];
                band = ((_e318 - _e319) * _e323);
                let _e325 = band;
                if (_e325 > 0f) {
                    let _e327 = split;
                    let _e328 = band;
                    let _e330 = split;
                    let _e331 = depth;
                    local_12 = smoothstep((_e327 - _e328), _e330, _e331);
                } else {
                    local_12 = 0f;
                }
                let _e333 = local_12;
                f_4 = _e333;
                let _e334 = f_4;
                if (_e334 > 0f) {
                    let _e336 = v_6;
                    let _e337 = i_5;
                    let _e339 = count_2;
                    if ((_e337 + 1i) < _e339) {
                        let _e341 = i_5;
                        param_60 = (_e341 + 1i);
                        let _e343 = (*p_6);
                        param_61 = _e343;
                        let _e344 = (*n_8);
                        param_62 = _e344;
                        let _e345 = (*dpdx_1);
                        param_63 = _e345;
                        let _e346 = (*dpdy_1);
                        param_64 = _e346;
                        let _e347 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_60), (&param_61), (&param_62), (&param_63), (&param_64));
                        local_13 = _e347;
                    } else {
                        local_13 = 1f;
                    }
                    let _e348 = local_13;
                    let _e349 = f_4;
                    v_6 = mix(_e336, _e348, _e349);
                }
                let _e351 = v_6;
                return _e351;
            }
            let _e352 = split;
            previous_1 = _e352;
            continue;
        } else {
            break;
        }
        continuing {
            let _e353 = i_5;
            i_5 = (_e353 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade: f32;
    var d_7: vec2<f32>;
    var z_2: f32;
    var v_7: f32;
    var a_2: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_464_: bool;
    var phi_471_: bool;

    let _e268 = (*p_7);
    let _e270 = (*p_7);
    edge_2 = min(_e268.xy, (vec2(1f) - _e270.xy));
    let _e276 = edge_2[0u];
    let _e278 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e276, _e278));
    let _e281 = fade;
    let _e282 = (_e281 == 0f);
    phi_464_ = _e282;
    if !(_e282) {
        let _e285 = (*p_7)[2u];
        phi_464_ = (_e285 < 0f);
    }
    let _e288 = phi_464_;
    phi_471_ = _e288;
    if !(_e288) {
        let _e291 = (*p_7)[2u];
        phi_471_ = (_e291 > 1f);
    }
    let _e294 = phi_471_;
    if _e294 {
        return 1f;
    }
    let _e295 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e295)));
    let _e301 = (*p_7)[2u];
    z_2 = (_e301 - 0.00024f);
    let _e303 = z_2;
    let _e304 = (*p_7);
    let _e306 = textureSample(shadowMapTexture, shadowMapSampler, _e304.xy);
    v_7 = step(_e303, _e306.x);
    let _e309 = d_7;
    a_2 = (_e309 * vec2<f32>(0.53f, 1.23f));
    let _e311 = d_7;
    b_1 = (_e311 * vec2<f32>(1.23f, -0.53f));
    let _e313 = z_2;
    let _e314 = (*p_7);
    let _e316 = a_2;
    let _e318 = textureSample(shadowMapTexture, shadowMapSampler, (_e314.xy + _e316));
    let _e321 = z_2;
    let _e322 = (*p_7);
    let _e324 = a_2;
    let _e326 = textureSample(shadowMapTexture, shadowMapSampler, (_e322.xy - _e324));
    let _e330 = v_7;
    v_7 = (_e330 + (step(_e313, _e318.x) + step(_e321, _e326.x)));
    let _e332 = z_2;
    let _e333 = (*p_7);
    let _e335 = b_1;
    let _e337 = textureSample(shadowMapTexture, shadowMapSampler, (_e333.xy + _e335));
    let _e340 = z_2;
    let _e341 = (*p_7);
    let _e343 = b_1;
    let _e345 = textureSample(shadowMapTexture, shadowMapSampler, (_e341.xy - _e343));
    let _e349 = v_7;
    v_7 = (_e349 + (step(_e332, _e337.x) + step(_e340, _e345.x)));
    let _e351 = v_7;
    let _e353 = fade;
    return mix(1f, (_e351 * 0.2f), _e353);
}

fn hash21_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    var a_3: vec3<f32>;

    let _e262 = (*p_8);
    a_3 = fract((_e262.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e266 = a_3;
    let _e267 = a_3;
    let _e272 = a_3;
    a_3 = (_e272 + vec3(dot(_e266, (_e267.yzx + vec3(33.33f)))));
    let _e276 = a_3[0u];
    let _e278 = a_3[1u];
    let _e281 = a_3[2u];
    return fract(((_e276 + _e278) * _e281));
}

fn noise2_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_65: vec2<f32>;
    var param_66: vec2<f32>;
    var param_67: vec2<f32>;
    var param_68: vec2<f32>;

    let _e267 = (*p_9);
    q_5 = floor(_e267);
    let _e269 = (*p_9);
    f_5 = fract(_e269);
    let _e271 = f_5;
    let _e272 = f_5;
    let _e274 = f_5;
    f_5 = ((_e271 * _e272) * (vec2(3f) - (_e274 * 2f)));
    let _e279 = q_5;
    param_65 = _e279;
    let _e280 = hash21_u0028_vf2_u003b((&param_65));
    let _e281 = q_5;
    param_66 = (_e281 + vec2<f32>(1f, 0f));
    let _e283 = hash21_u0028_vf2_u003b((&param_66));
    let _e285 = f_5[0u];
    let _e287 = q_5;
    param_67 = (_e287 + vec2<f32>(0f, 1f));
    let _e289 = hash21_u0028_vf2_u003b((&param_67));
    let _e290 = q_5;
    param_68 = (_e290 + vec2<f32>(1f, 1f));
    let _e292 = hash21_u0028_vf2_u003b((&param_68));
    let _e294 = f_5[0u];
    let _e297 = f_5[1u];
    return mix(mix(_e280, _e283, _e285), mix(_e289, _e292, _e294), _e297);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_10: vec2<f32>;
    var n_9: f32;
    var param_69: vec2<f32>;
    var param_70: vec2<f32>;
    var param_71: vec2<f32>;

    let _e269 = (*xz);
    let _e270 = (*motion);
    let _e272 = (*time);
    let _e276 = (*motion)[2u];
    p_10 = ((_e269 - (_e270.xy * _e272)) / vec2(_e276));
    let _e279 = p_10;
    param_69 = _e279;
    let _e280 = noise2_u0028_vf2_u003b((&param_69));
    let _e282 = p_10;
    param_70 = ((_e282 * 2.03f) + vec2(7.1f));
    let _e286 = noise2_u0028_vf2_u003b((&param_70));
    let _e289 = p_10;
    param_71 = ((_e289 * 4.11f) + vec2(2.3f));
    let _e293 = noise2_u0028_vf2_u003b((&param_71));
    n_9 = (((0.5f * _e280) + (0.3f * _e286)) + (0.2f * _e293));
    let _e297 = (*layer_2)[2u];
    let _e301 = (*layer_2)[2u];
    let _e304 = n_9;
    return smoothstep(((1f - _e297) - 0.12f), ((1f - _e301) + 0.12f), _e304);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_72: vec2<f32>;
    var param_73: f32;
    var param_74: vec4<f32>;
    var param_75: vec4<f32>;
    var phi_1289_: bool;
    var phi_1296_: bool;
    var phi_1303_: bool;

    phi_1289_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e273 = (*layer_3)[1u];
        phi_1289_ = (_e273 <= 0f);
    }
    let _e276 = phi_1289_;
    phi_1296_ = _e276;
    if !(_e276) {
        let _e279 = (*motion_1)[3u];
        phi_1296_ = (_e279 <= 0f);
    }
    let _e282 = phi_1296_;
    phi_1303_ = _e282;
    if !(_e282) {
        let _e285 = (*l_3)[1u];
        phi_1303_ = (_e285 <= 0.01f);
    }
    let _e288 = phi_1303_;
    if _e288 {
        return 1f;
    }
    let _e290 = (*layer_3)[0u];
    let _e292 = (*layer_3)[1u];
    let _e296 = (*p_11)[1u];
    let _e299 = (*l_3)[1u];
    t_2 = (((_e290 + (0.5f * _e292)) - _e296) / _e299);
    let _e301 = t_2;
    if (_e301 <= 0f) {
        return 1f;
    }
    let _e303 = (*p_11);
    let _e305 = (*l_3);
    let _e307 = t_2;
    param_72 = (_e303.xz + (_e305.xz * _e307));
    let _e310 = (*time_1);
    param_73 = _e310;
    let _e311 = (*layer_3);
    param_74 = _e311;
    let _e312 = (*motion_1);
    param_75 = _e312;
    let _e313 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_72), (&param_73), (&param_74), (&param_75));
    let _e315 = (*layer_3)[3u];
    let _e318 = (*layer_3)[1u];
    let _e322 = (*l_3)[1u];
    depth_1 = ((((_e313 * _e315) * _e318) * 0.6f) / _e322);
    let _e324 = depth_1;
    let _e328 = (*motion_1)[3u];
    return mix(1f, exp(-(_e324)), _e328);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var clouds: f32;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: f32;
    var param_79: vec4<f32>;
    var param_80: vec4<f32>;
    var param_81: vec3<f32>;
    var l_4: vec3<f32>;
    var b_2: vec3<f32>;
    var local_14: vec3<f32>;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var phi_1386_: bool;

    let _e281 = unnamed.sun;
    let _e284 = world_1;
    param_76 = _e284;
    param_77 = normalize(_e281.xyz);
    let _e287 = unnamed.camera[3u];
    param_78 = _e287;
    let _e289 = unnamed_1.cloudLayer;
    param_79 = _e289;
    let _e291 = unnamed_1.cloudMotion;
    param_80 = _e291;
    let _e292 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_76), (&param_77), (&param_78), (&param_79), (&param_80));
    clouds = _e292;
    phi_1386_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e296 = unnamed_1.cascadeView[3u];
        phi_1386_ = (_e296 < 0.5f);
    }
    let _e299 = phi_1386_;
    if _e299 {
        let _e300 = shadowCoord_1;
        param_81 = _e300;
        let _e301 = visibility_u0028_vf3_u003b((&param_81));
        let _e302 = clouds;
        return (_e301 * _e302);
    }
    let _e305 = unnamed.sun;
    l_4 = normalize(_e305.xyz);
    let _e308 = (*n_10);
    let _e309 = l_4;
    if (dot(_e308, _e309) < 0f) {
        let _e312 = (*n_10);
        local_14 = -(_e312);
    } else {
        let _e314 = (*n_10);
        local_14 = _e314;
    }
    let _e315 = local_14;
    b_2 = _e315;
    let _e316 = world_1;
    param_82 = _e316;
    let _e317 = b_2;
    param_83 = _e317;
    let _e318 = (*dpdx_2);
    param_84 = _e318;
    let _e319 = (*dpdy_2);
    param_85 = _e319;
    let _e320 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85));
    let _e321 = world_1;
    param_86 = _e321;
    let _e322 = b_2;
    param_87 = _e322;
    let _e323 = l_4;
    param_88 = _e323;
    let _e324 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_86), (&param_87), (&param_88));
    let _e326 = clouds;
    return ((_e320 * _e324) * _e326);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_12: vec2<f32>;
    var cell: vec2<f32>;
    var seed: f32;
    var param_89: vec2<f32>;
    var center_1: vec2<f32>;
    var param_90: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_15: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e276 = layer_4;
        if (_e276 < 2i) {
            let _e278 = (*xz_1);
            let _e280 = layer_4;
            let _e283 = layer_4;
            p_12 = ((_e278 * 3.1f) + vec2<f32>((f32(_e280) * 17.3f), (f32(_e283) * 7.9f)));
            let _e288 = p_12;
            cell = floor(_e288);
            let _e290 = cell;
            let _e291 = layer_4;
            param_89 = (_e290 + vec2((f32(_e291) * 31f)));
            let _e296 = hash21_u0028_vf2_u003b((&param_89));
            seed = _e296;
            let _e297 = cell;
            let _e300 = seed;
            let _e301 = cell;
            param_90 = (_e301 + vec2(5.7f));
            let _e304 = hash21_u0028_vf2_u003b((&param_90));
            center_1 = ((_e297 + vec2(0.25f)) + (vec2<f32>(_e300, _e304) * 0.5f));
            let _e308 = (*time_2);
            let _e310 = seed;
            age = fract(((_e308 * 1.1f) + (_e310 * 7.3f)));
            let _e314 = p_12;
            let _e315 = center_1;
            d_8 = (_e314 - _e315);
            let _e317 = d_8;
            r_3 = length(_e317);
            let _e319 = r_3;
            let _e320 = age;
            ring = (_e319 - (_e320 * 0.45f));
            let _e323 = ring;
            let _e326 = ring;
            let _e328 = ring;
            let _e333 = age;
            wave = ((sin((_e323 * 42f)) * exp(((-(_e326) * _e328) * 160f))) * (1f - _e333));
            let _e336 = r_3;
            if (_e336 > 0.0001f) {
                let _e338 = d_8;
                let _e339 = r_3;
                let _e342 = wave;
                local_15 = ((_e338 / vec2(_e339)) * _e342);
            } else {
                local_15 = vec2<f32>(0f, 0f);
            }
            let _e344 = local_15;
            let _e345 = slope_1;
            slope_1 = (_e345 + _e344);
            continue;
        } else {
            break;
        }
        continuing {
            let _e347 = layer_4;
            layer_4 = (_e347 + 1i);
        }
    }
    let _e349 = slope_1;
    return (_e349 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_91: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_92: vec2<f32>;
    var param_93: vec2<f32>;
    var param_94: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_16: vec2<f32>;
    var param_95: vec2<f32>;
    var param_96: f32;
    var lying: f32;
    var param_97: vec2<f32>;

    let _e286 = world_1;
    param_91 = _e286;
    let _e287 = shelterCover_u0028_vf3_u003b((&param_91));
    cover_1 = _e287;
    let _e291 = unnamed_1.weatherData[0i][0u];
    let _e295 = unnamed_1.weatherData[1i][0u];
    let _e296 = cover_1;
    wet = mix(_e291, _e295, _e296);
    let _e301 = unnamed_1.weatherData[0i][2u];
    let _e305 = unnamed_1.weatherData[1i][1u];
    let _e306 = cover_1;
    snow = mix(_e301, _e305, _e306);
    let _e311 = unnamed_1.weatherData[0i][1u];
    let _e312 = cover_1;
    puddles = (_e311 * (1f - _e312));
    let _e318 = unnamed_1.weatherData[0i][3u];
    let _e319 = cover_1;
    rain = (_e318 * (1f - _e319));
    let _e323 = (*geometric)[1u];
    up = clamp(_e323, 0f, 1f);
    let _e325 = world_1;
    let _e330 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e325.xz / vec2(max(_e330, 0.001f)));
    let _e334 = xz_2;
    param_92 = _e334;
    let _e335 = noise2_u0028_vf2_u003b((&param_92));
    let _e337 = xz_2;
    param_93 = ((_e337 * 2.7f) + vec2(3.1f));
    let _e341 = noise2_u0028_vf2_u003b((&param_93));
    let _e344 = xz_2;
    param_94 = ((_e344 * 7.3f) + vec2(1.7f));
    let _e348 = noise2_u0028_vf2_u003b((&param_94));
    pattern = (((0.62f * _e335) + (0.26f * _e341)) + (0.12f * _e348));
    let _e351 = wet;
    if (_e351 > 0f) {
        let _e353 = wet;
        let _e354 = up;
        let _e358 = pattern;
        w_1 = ((_e353 * (0.45f + (0.55f * _e354))) * (0.85f + (0.3f * _e358)));
        let _e362 = w_1;
        w_1 = clamp(_e362, 0f, 1f);
        let _e364 = w_1;
        let _e366 = (*metallic_3);
        let _e370 = (*base_4);
        (*base_4) = (_e370 * (1f - ((0.5f * _e364) * (1f - _e366))));
        let _e372 = (*roughness_6);
        let _e373 = (*roughness_6);
        let _e375 = w_1;
        (*roughness_6) = mix(_e372, min(_e373, 0.12f), _e375);
    }
    let _e377 = puddles;
    let _e379 = up;
    if ((_e377 > 0f) && (_e379 > 0.9f)) {
        let _e382 = puddles;
        let _e385 = puddles;
        let _e388 = pattern;
        let _e391 = up;
        water = (smoothstep(((1f - _e382) - 0.04f), ((1f - _e385) + 0.04f), (1f - _e388)) * smoothstep(0.9f, 0.97f, _e391));
        let _e394 = water;
        let _e396 = (*metallic_3);
        let _e400 = (*base_4);
        (*base_4) = (_e400 * (1f - ((0.35f * _e394) * (1f - _e396))));
        let _e402 = (*metallic_3);
        let _e403 = water;
        (*metallic_3) = mix(_e402, 0f, _e403);
        let _e405 = (*roughness_6);
        let _e406 = water;
        (*roughness_6) = mix(_e405, 0.02f, _e406);
        let _e408 = (*ao_2);
        let _e409 = water;
        (*ao_2) = mix(_e408, 1f, _e409);
        let _e411 = rain;
        if (_e411 > 0f) {
            let _e413 = rain;
            let _e414 = world_1;
            param_95 = _e414.xz;
            let _e418 = unnamed.camera[3u];
            param_96 = _e418;
            let _e419 = ripples_u0028_vf2_u003b_f1_u003b((&param_95), (&param_96));
            local_16 = (_e419 * _e413);
        } else {
            local_16 = vec2<f32>(0f, 0f);
        }
        let _e421 = local_16;
        slope_2 = _e421;
        let _e422 = (*n_11);
        let _e424 = slope_2[0u];
        let _e427 = slope_2[1u];
        let _e431 = water;
        (*n_11) = normalize(mix(_e422, normalize(vec3<f32>(-(_e424), 1f, -(_e427))), vec3(_e431)));
    }
    let _e435 = snow;
    if (_e435 > 0f) {
        let _e437 = up;
        let _e439 = snow;
        let _e442 = snow;
        let _e445 = pattern;
        let _e448 = world_1;
        param_97 = (_e448.xz * 9.1f);
        let _e451 = noise2_u0028_vf2_u003b((&param_97));
        lying = (smoothstep(0.35f, 0.8f, _e437) * smoothstep(((1f - _e439) - 0.1f), ((1f - _e442) + 0.1f), ((1f - (0.5f * _e445)) - (0.5f * _e451))));
        let _e456 = (*base_4);
        let _e457 = lying;
        (*base_4) = mix(_e456, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e457));
        let _e460 = (*metallic_3);
        let _e461 = lying;
        (*metallic_3) = mix(_e460, 0f, _e461);
        let _e463 = (*roughness_6);
        let _e464 = lying;
        (*roughness_6) = mix(_e463, 0.7f, _e464);
        let _e466 = (*ao_2);
        let _e467 = lying;
        (*ao_2) = mix(_e466, 1f, _e467);
        let _e469 = (*n_11);
        let _e470 = (*geometric);
        let _e471 = lying;
        (*n_11) = normalize(mix(_e469, _e470, vec3(_e471)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e260 = gl_FrontFacing_1;
    let _e262 = mapRegion_1[3u];
    return (_e260 == ((i32(_e262) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_17: vec2<f32>;

    let _e263 = mapRegion_1[1u];
    let _e265 = (*bit);
    if ((i32(_e263) & _e265) != 0i) {
        let _e268 = coord_1;
        local_17 = _e268.zw;
    } else {
        let _e270 = coord_1;
        local_17 = _e270.xy;
    }
    let _e272 = local_17;
    return _e272;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e262 = mapRegion_1[0u];
    let _e264 = (*bit_1);
    return ((i32(_e262) & _e264) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_98: i32;
    var param_99: i32;
    var flags: i32;
    var mode: i32;
    var phi_336_: bool;
    var phi_350_: bool;

    let _e266 = unnamed.baseFactor;
    let _e267 = albedo_1;
    base_5 = (_e266 * _e267);
    param_98 = 1i;
    let _e269 = hasMap_u0028_i1_u003b((&param_98));
    if _e269 {
        param_99 = 1i;
        let _e270 = mapUV_u0028_i1_u003b((&param_99));
        let _e271 = textureSample(baseMapTexture, baseMapSampler, _e270);
        let _e272 = base_5;
        base_5 = (_e272 * _e271);
    }
    let _e275 = mapRegion_1[3u];
    flags = i32(_e275);
    let _e277 = flags;
    mode = (_e277 & 3i);
    let _e279 = flags;
    let _e281 = ((_e279 & 4i) == 0i);
    phi_336_ = _e281;
    if _e281 {
        let _e282 = backFace_u0028_();
        phi_336_ = _e282;
    }
    let _e284 = phi_336_;
    if _e284 {
        discard;
    }
    let _e285 = mode;
    let _e286 = (_e285 == 1i);
    phi_350_ = _e286;
    if _e286 {
        let _e288 = base_5[3u];
        let _e290 = mapRegion_1[2u];
        phi_350_ = (_e288 < _e290);
    }
    let _e293 = phi_350_;
    if _e293 {
        discard;
    }
    let _e294 = mode;
    if (_e294 != 2i) {
        base_5[3u] = 1f;
    }
    let _e297 = base_5;
    return _e297;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_100: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_18: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;

    let _e277 = world_1;
    let _e278 = dpdx(_e277);
    dx = _e278;
    let _e279 = world_1;
    let _e280 = dpdy(_e279);
    dy = _e280;
    param_100 = 2i;
    let _e281 = mapUV_u0028_i1_u003b((&param_100));
    normalUV = _e281;
    let _e282 = normalUV;
    let _e283 = dpdx(_e282);
    uvX = _e283;
    let _e284 = normalUV;
    let _e285 = dpdy(_e284);
    uvY = _e285;
    let _e287 = uvX[0u];
    let _e289 = uvY[1u];
    let _e292 = uvX[1u];
    let _e294 = uvY[0u];
    det_1 = ((_e287 * _e289) - (_e292 * _e294));
    let _e297 = det_1;
    let _e298 = det_1;
    let _e300 = uvX;
    let _e301 = uvX;
    let _e304 = uvY;
    let _e305 = uvY;
    if ((_e297 * _e298) <= ((0.0000000001f * dot(_e300, _e301)) * dot(_e304, _e305))) {
        let _e309 = (*n_12);
        return _e309;
    }
    let _e310 = dx;
    let _e312 = uvY[1u];
    let _e314 = dy;
    let _e316 = uvX[1u];
    let _e319 = det_1;
    du = (((_e310 * _e312) - (_e314 * _e316)) * sign(_e319));
    let _e322 = dy;
    let _e324 = uvX[0u];
    let _e326 = dx;
    let _e328 = uvY[0u];
    let _e331 = det_1;
    dv = (((_e322 * _e324) - (_e326 * _e328)) * sign(_e331));
    let _e334 = du;
    let _e335 = (*n_12);
    let _e336 = (*n_12);
    let _e337 = du;
    tangent = (_e334 - (_e335 * dot(_e336, _e337)));
    let _e341 = tangent;
    let _e342 = tangent;
    let _e344 = du;
    let _e345 = du;
    if (dot(_e341, _e342) <= (0.0000000001f * dot(_e344, _e345))) {
        let _e349 = (*n_12);
        return _e349;
    }
    let _e350 = tangent;
    tangent = normalize(_e350);
    let _e352 = (*n_12);
    let _e353 = tangent;
    bitangent = cross(_e352, _e353);
    let _e355 = bitangent;
    let _e356 = dv;
    handedness = dot(_e355, _e356);
    let _e358 = handedness;
    let _e359 = handedness;
    let _e361 = dv;
    let _e362 = dv;
    if ((_e358 * _e359) <= (0.0000000001f * dot(_e361, _e362))) {
        let _e366 = (*n_12);
        return _e366;
    }
    let _e367 = (*sampleRGB);
    local_18 = ((_e367 * 2f) - vec3(1f));
    let _e373 = unnamed.emissionNormal[3u];
    let _e374 = local_18;
    let _e376 = (_e374.xy * _e373);
    local_18[0u] = _e376.x;
    local_18[1u] = _e376.y;
    let _e381 = tangent;
    let _e383 = local_18[0u];
    let _e385 = bitangent;
    let _e386 = handedness;
    let _e390 = local_18[1u];
    let _e393 = (*n_12);
    let _e395 = local_18[2u];
    param_101 = (((_e381 * _e383) + ((_e385 * sign(_e386)) * _e390)) + (_e393 * _e395));
    let _e398 = (*n_12);
    param_102 = _e398;
    let _e399 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    return _e399;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_13: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var param_105: i32;
    var encoded: vec3<f32>;
    var param_106: i32;
    var xy: vec2<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: i32;
    var param_110: i32;
    var param_111: i32;
    var param_112: i32;
    var param_113: i32;
    var param_114: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: f32;
    var param_119: f32;
    var param_120: f32;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var transmittedFraction: f32;
    var local_19: f32;
    var shadedBase: vec3<f32>;
    var v_8: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var l_5: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var shadow_1: f32;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var direct_1: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: f32;
    var param_134: f32;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var first_1: i32;
    var count_3: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_1: vec2<i32>;
    var range: f32;
    var slice: i32;
    var local_20: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_138: i32;
    var entry_1: vec2<f32>;
    var local_21: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_6: i32;
    var param_139: i32;
    var offset_1: i32;
    var source: vec4<f32>;
    var param_140: i32;
    var intensity_1: vec4<f32>;
    var param_141: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_142: i32;
    var settings_1: vec4<f32>;
    var param_143: i32;
    var angle: f32;
    var param_144: i32;
    var param_145: bool;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: f32;
    var param_149: f32;
    var param_150: vec3<f32>;
    var param_151: f32;
    var param_152: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: f32;
    var param_158: f32;
    var param_159: f32;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: f32;
    var param_165: f32;
    var param_166: vec3<f32>;
    var view_1: i32;
    var param_167: i32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: f32;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var radiance: vec3<f32>;
    var param_175: vec3<f32>;
    var fresnelLoss: f32;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: vec3<f32>;
    var phi_4442_: bool;

    let _e395 = unnamed.emissionNormal;
    emission = _e395.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e397 = surfaceNormal_1;
    param_103 = _e397;
    param_104 = vec3<f32>(0f, 1f, 0f);
    let _e398 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    n_13 = _e398;
    let _e399 = world_1;
    let _e400 = dpdx(_e399);
    dpdx_3 = _e400;
    let _e401 = world_1;
    let _e402 = dpdy(_e401);
    dpdy_3 = _e402;
    param_105 = 2i;
    let _e403 = hasMap_u0028_i1_u003b((&param_105));
    if _e403 {
        param_106 = 2i;
        let _e404 = mapUV_u0028_i1_u003b((&param_106));
        let _e405 = textureSample(normalMapTexture, normalMapSampler, _e404);
        encoded = _e405.xyz;
        let _e408 = mapRegion_1[3u];
        if ((i32(_e408) & 16i) != 0i) {
            let _e412 = encoded;
            xy = ((_e412.xy * 2f) - vec2(1f));
            let _e417 = xy;
            let _e418 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e417, _e418))))));
        }
        let _e426 = n_13;
        param_107 = _e426;
        let _e427 = encoded;
        param_108 = _e427;
        let _e428 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_107), (&param_108));
        n_13 = _e428;
    }
    param_109 = 4i;
    let _e429 = hasMap_u0028_i1_u003b((&param_109));
    if _e429 {
        param_110 = 4i;
        let _e430 = mapUV_u0028_i1_u003b((&param_110));
        let _e431 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e430);
        let _e432 = _e431.yz;
        orm[1u] = _e432.x;
        orm[2u] = _e432.y;
    }
    param_111 = 8i;
    let _e437 = hasMap_u0028_i1_u003b((&param_111));
    if _e437 {
        param_112 = 8i;
        let _e438 = mapUV_u0028_i1_u003b((&param_112));
        let _e439 = textureSample(occlusionMapTexture, occlusionMapSampler, _e438);
        orm[0u] = _e439.x;
    }
    param_113 = 16i;
    let _e442 = hasMap_u0028_i1_u003b((&param_113));
    if _e442 {
        param_114 = 16i;
        let _e443 = mapUV_u0028_i1_u003b((&param_114));
        let _e444 = textureSample(emissiveMapTexture, emissiveMapSampler, _e443);
        let _e446 = emission;
        emission = (_e446 * _e444.xyz);
    }
    let _e448 = mappedBase_u0028_();
    base_6 = _e448;
    let _e449 = backFace_u0028_();
    if _e449 {
        let _e450 = n_13;
        n_13 = -(_e450);
    }
    let _e453 = metalRoughOcclusion[0u];
    let _e455 = orm[2u];
    metallic_4 = clamp((_e453 * _e455), 0f, 1f);
    let _e459 = metalRoughOcclusion[1u];
    let _e461 = orm[1u];
    roughness_7 = clamp((_e459 * _e461), 0.045f, 1f);
    let _e465 = orm[0u];
    let _e467 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e465, _e467);
    let _e472 = unnamed_1.weatherData[1i][3u];
    let _e473 = (_e472 > 0f);
    phi_4442_ = _e473;
    if !(_e473) {
        let _e477 = unnamed_1.weatherData[0i];
        let _e480 = unnamed_1.weatherData[0i];
        let _e485 = unnamed_1.weatherData[1i][0u];
        let _e490 = unnamed_1.weatherData[1i][1u];
        phi_4442_ = (((dot(_e477, _e480) + _e485) + _e490) > 0f);
    }
    let _e494 = phi_4442_;
    weather = _e494;
    if NO_WEATHER {
        weather = false;
    }
    let _e495 = weather;
    if _e495 {
        let _e496 = base_6;
        b_3 = _e496.xyz;
        let _e498 = surfaceNormal_1;
        param_115 = _e498;
        param_116 = vec3<f32>(0f, 1f, 0f);
        let _e499 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_115), (&param_116));
        let _e500 = b_3;
        param_117 = _e500;
        let _e501 = metallic_4;
        param_118 = _e501;
        let _e502 = roughness_7;
        param_119 = _e502;
        let _e503 = ao_3;
        param_120 = _e503;
        let _e504 = n_13;
        param_121 = _e504;
        param_122 = _e499;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
        let _e505 = param_117;
        b_3 = _e505;
        let _e506 = param_118;
        metallic_4 = _e506;
        let _e507 = param_119;
        roughness_7 = _e507;
        let _e508 = param_120;
        ao_3 = _e508;
        let _e509 = param_121;
        n_13 = _e509;
        let _e510 = b_3;
        base_6[0u] = _e510.x;
        base_6[1u] = _e510.y;
        base_6[2u] = _e510.z;
    }
    let _e520 = unnamed_1.localLights[2i][3u];
    if (_e520 > 0.5f) {
        let _e523 = metalRoughOcclusion[3u];
        let _e525 = metallic_4;
        local_19 = (clamp(_e523, 0f, 1f) * (1f - _e525));
    } else {
        local_19 = 0f;
    }
    let _e528 = local_19;
    transmittedFraction = _e528;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e529 = base_6;
    let _e531 = transmittedFraction;
    shadedBase = (_e529.xyz * (1f - _e531));
    let _e535 = unnamed.camera;
    let _e537 = world_1;
    param_123 = (_e535.xyz - _e537);
    let _e539 = n_13;
    param_124 = _e539;
    let _e540 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_123), (&param_124));
    v_8 = _e540;
    let _e542 = unnamed.sun;
    param_125 = _e542.xyz;
    param_126 = vec3<f32>(0f, 0f, 0f);
    let _e544 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    l_5 = _e544;
    let _e545 = surfaceNormal_1;
    param_127 = _e545;
    let _e546 = n_13;
    param_128 = _e546;
    let _e547 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    param_129 = _e547;
    let _e548 = dpdx_3;
    param_130 = _e548;
    let _e549 = dpdy_3;
    param_131 = _e549;
    let _e550 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131));
    shadow_1 = _e550;
    let _e551 = shadedBase;
    param_132 = _e551;
    let _e552 = metallic_4;
    param_133 = _e552;
    let _e553 = roughness_7;
    param_134 = _e553;
    let _e554 = n_13;
    param_135 = _e554;
    let _e555 = v_8;
    param_136 = _e555;
    let _e556 = l_5;
    param_137 = _e556;
    let _e557 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_132), (&param_133), (&param_134), (&param_135), (&param_136), (&param_137));
    let _e558 = shadow_1;
    direct_1 = (_e557 * _e558);
    first_1 = 0i;
    count_3 = 0i;
    let _e563 = unnamed_1.localLights[0i][0u];
    clustered = (_e563 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e565 = clustered;
    if _e565 {
        let _e568 = unnamed_1.localLights[1i];
        grid_3 = _e568;
        let _e571 = unnamed_1.localLights[2i];
        slices = _e571;
        let _e572 = screenPosition;
        let _e575 = screenPosition[2u];
        ndc_6 = (_e572.xy / vec2(_e575));
        let _e578 = ndc_6;
        let _e582 = grid_3;
        let _e586 = grid_3;
        tile_1 = vec2<i32>(clamp(floor((((_e578 * 0.5f) + vec2(0.5f)) * _e582.xy)), vec2<f32>(0f, 0f), (_e586.xy - vec2(1f))));
        let _e592 = world_1;
        let _e594 = unnamed.camera;
        range = length((_e592 - _e594.xyz));
        let _e598 = range;
        let _e600 = slices[0u];
        if (_e598 <= _e600) {
            local_20 = 0i;
        } else {
            let _e602 = range;
            let _e604 = slices[0u];
            let _e608 = slices[1u];
            local_20 = i32(floor((log((_e602 / _e604)) * _e608)));
        }
        let _e612 = local_20;
        slice = _e612;
        let _e613 = slice;
        let _e615 = grid_3[2u];
        if (_e613 < i32(_e615)) {
            let _e618 = slice;
            let _e620 = grid_3[1u];
            let _e624 = tile_1[1u];
            let _e627 = grid_3[0u];
            let _e631 = tile_1[0u];
            cluster = ((((_e618 * i32(_e620)) + _e624) * i32(_e627)) + _e631);
            let _e634 = grid_3[3u];
            let _e636 = cluster;
            param_138 = (i32(_e634) + (_e636 / 2i));
            let _e639 = lightTexel_u0028_i1_u003b((&param_138));
            ranges = _e639;
            let _e640 = cluster;
            if ((_e640 & 1i) == 0i) {
                let _e643 = ranges;
                local_21 = _e643.xy;
            } else {
                let _e645 = ranges;
                local_21 = _e645.zw;
            }
            let _e647 = local_21;
            entry_1 = _e647;
            let _e649 = entry_1[0u];
            first_1 = i32(_e649);
            let _e652 = entry_1[1u];
            count_3 = i32(_e652);
        }
    }
    k_4 = 0i;
    loop {
        let _e654 = k_4;
        let _e655 = count_3;
        if (_e654 < _e655) {
            let _e657 = first_1;
            let _e658 = k_4;
            item = (_e657 + _e658);
            let _e663 = unnamed_1.localLights[2i][2u];
            let _e665 = item;
            param_139 = (i32(_e663) + (_e665 / 4i));
            let _e668 = lightTexel_u0028_i1_u003b((&param_139));
            let _e669 = item;
            let _e670 = (_e669 & 3i);
            i_6 = i32(select(select(select(_e668[0i], _e668[1i], (1i == _e670)), _e668[2i], (2i == _e670)), _e668[3i], (3i == _e670)));
            let _e686 = i_6;
            offset_1 = (4i * _e686);
            let _e688 = offset_1;
            param_140 = _e688;
            let _e689 = lightTexel_u0028_i1_u003b((&param_140));
            source = _e689;
            let _e690 = offset_1;
            param_141 = (_e690 + 1i);
            let _e692 = lightTexel_u0028_i1_u003b((&param_141));
            intensity_1 = _e692;
            let _e693 = intensity_1;
            if !(any((_e693.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e698 = source;
            let _e700 = world_1;
            delta = (_e698.xyz - _e700);
            let _e702 = delta;
            let _e703 = delta;
            d2_ = dot(_e702, _e703);
            let _e706 = source[3u];
            let _e708 = source[3u];
            r2_ = (_e706 * _e708);
            let _e710 = d2_;
            let _e712 = d2_;
            let _e713 = r2_;
            if ((_e710 <= 0.00000000000000000001f) || (_e712 >= _e713)) {
                continue;
            }
            let _e716 = delta;
            let _e717 = d2_;
            toward = (_e716 * inverseSqrt(_e717));
            let _e720 = n_13;
            let _e721 = toward;
            if (dot(_e720, _e721) <= 0f) {
                continue;
            }
            let _e724 = d2_;
            let _e725 = r2_;
            ratio = (_e724 / _e725);
            let _e727 = ratio;
            let _e728 = ratio;
            cutoff = max(0f, (1f - (_e727 * _e728)));
            let _e732 = cutoff;
            let _e733 = cutoff;
            let _e735 = d2_;
            attenuation = ((_e732 * _e733) / max(_e735, 0.0001f));
            let _e739 = intensity_1[3u];
            spot_1 = (_e739 > 0.5f);
            let _e741 = offset_1;
            param_142 = (_e741 + 2i);
            let _e743 = lightTexel_u0028_i1_u003b((&param_142));
            cone = _e743;
            let _e744 = offset_1;
            param_143 = (_e744 + 3i);
            let _e746 = lightTexel_u0028_i1_u003b((&param_143));
            settings_1 = _e746;
            let _e747 = spot_1;
            if _e747 {
                let _e748 = cone;
                let _e750 = toward;
                angle = dot(_e748.xyz, -(_e750));
                let _e753 = angle;
                let _e755 = cone[3u];
                if (_e753 <= _e755) {
                    continue;
                }
                let _e758 = settings_1[0u];
                let _e760 = cone[3u];
                if (_e758 > _e760) {
                    let _e763 = cone[3u];
                    let _e765 = settings_1[0u];
                    let _e766 = angle;
                    let _e768 = attenuation;
                    attenuation = (_e768 * smoothstep(_e763, _e765, _e766));
                }
            }
            let _e771 = settings_1[1u];
            if (_e771 > 0.5f) {
                let _e774 = settings_1[1u];
                let _e777 = d2_;
                param_144 = (i32(_e774) - 1i);
                let _e779 = spot_1;
                param_145 = _e779;
                let _e780 = source;
                param_146 = _e780.xyz;
                let _e782 = toward;
                param_147 = _e782;
                param_148 = sqrt(_e777);
                let _e784 = cone[3u];
                param_149 = _e784;
                let _e785 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                let _e786 = attenuation;
                attenuation = (_e786 * _e785);
            }
            let _e788 = shadedBase;
            param_150 = _e788;
            let _e789 = metallic_4;
            param_151 = _e789;
            let _e790 = roughness_7;
            param_152 = _e790;
            let _e791 = n_13;
            param_153 = _e791;
            let _e792 = v_8;
            param_154 = _e792;
            let _e793 = toward;
            param_155 = _e793;
            let _e794 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
            let _e795 = intensity_1;
            let _e798 = attenuation;
            let _e801 = direct_1;
            direct_1 = (_e801 + ((_e794 * _e795.xyz) * (_e798 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e803 = k_4;
            k_4 = (_e803 + 1i);
        }
    }
    let _e805 = shadedBase;
    param_156 = _e805;
    let _e806 = metallic_4;
    param_157 = _e806;
    let _e807 = roughness_7;
    param_158 = _e807;
    let _e808 = ao_3;
    param_159 = _e808;
    let _e809 = n_13;
    param_160 = _e809;
    let _e810 = v_8;
    param_161 = _e810;
    let _e811 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159), (&param_160), (&param_161), (&param_162));
    let _e812 = param_162;
    reflection_2 = _e812;
    ambient_1 = _e811;
    let _e813 = shadedBase;
    param_163 = _e813;
    let _e814 = metallic_4;
    param_164 = _e814;
    let _e815 = ao_3;
    param_165 = _e815;
    let _e816 = n_13;
    param_166 = _e816;
    let _e817 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166));
    flash_1 = _e817;
    let _e818 = debugView_u0028_();
    view_1 = _e818;
    let _e819 = view_1;
    if (_e819 != 0i) {
        let _e821 = direct_1;
        let _e822 = flash_1;
        let _e826 = unnamed.sun[3u];
        let _e828 = ambient_1;
        let _e829 = reflection_2;
        let _e833 = unnamed.sun[3u];
        let _e835 = reflection_2;
        let _e838 = unnamed.sun[3u];
        let _e840 = view_1;
        param_167 = _e840;
        let _e841 = base_6;
        param_168 = _e841.xyz;
        let _e843 = n_13;
        param_169 = _e843;
        let _e844 = roughness_7;
        param_170 = _e844;
        param_171 = ((_e821 + _e822) * _e826);
        param_172 = ((_e828 - _e829) * _e833);
        param_173 = (_e835 * _e838);
        let _e845 = shadow_1;
        param_174 = _e845;
        let _e846 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174));
        return _e846;
    }
    let _e847 = flash_1;
    let _e848 = ambient_1;
    ambient_1 = (_e848 + _e847);
    let _e850 = direct_1;
    let _e851 = ambient_1;
    let _e853 = emission;
    param_175 = ((_e850 + _e851) + _e853);
    let _e855 = applyHaze_u0028_vf3_u003b((&param_175));
    let _e858 = unnamed.sun[3u];
    radiance = (_e855 * _e858);
    let _e860 = transmittedFraction;
    if (_e860 > 0f) {
        let _e862 = n_13;
        let _e863 = v_8;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e862, _e863), 0f, 1f)), 5f)));
        let _e870 = n_13;
        param_176 = _e870;
        let _e871 = v_8;
        param_177 = _e871;
        let _e872 = roughness_7;
        param_178 = _e872;
        let _e873 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
        let _e874 = base_6;
        let _e877 = transmittedFraction;
        let _e878 = fresnelLoss;
        let _e882 = radiance;
        radiance = (_e882 + ((_e873 * _e874.xyz) * (_e877 * (1f - _e878))));
    }
    let _e885 = surfaceMode[1u];
    if (_e885 > 0.5f) {
        let _e887 = radiance;
        let _e890 = clamp(_e887, vec3(0f), vec3(65504f));
        let _e892 = base_6[3u];
        return vec4<f32>(_e890.x, _e890.y, _e890.z, _e892);
    }
    let _e897 = radiance;
    param_179 = _e897;
    let _e898 = linearToSrgb_u0028_vf3_u003b((&param_179));
    let _e900 = base_6[3u];
    return vec4<f32>(_e898.x, _e898.y, _e898.z, _e900);
}

fn main_1() {
    let _e260 = gl_FragCoord_1;
    let _e263 = unnamed.pixelToNdc;
    let _e267 = unnamed.pixelToNdc;
    let _e269 = ((_e260.xy * _e263.xy) + _e267.zw);
    let _e272 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e269.x, _e269.y, 1f, _e272);
    let _e277 = unnamed.drawMaterial;
    let _e278 = _e277.xy;
    let _e280 = unnamed.drawTransmission;
    let _e281 = _e280.yz;
    surfaceMode = vec4<f32>(_e278.x, _e278.y, _e281.x, _e281.y);
    let _e288 = unnamed.drawFactors;
    let _e289 = _e288.xyz;
    let _e292 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e289.x, _e289.y, _e289.z, _e292);
    let _e297 = physicalColor_u0028_();
    pixel = _e297;
    let _e298 = debugView_u0028_();
    if (_e298 == 0i) {
        let _e300 = softEdge_u0028_();
        let _e302 = pixel[3u];
        pixel[3u] = (_e302 * _e300);
    }
    return;
}

@fragment
fn main(@location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(1) coord: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(0) albedo: vec4<f32>, @location(2) world: vec3<f32>, @location(4) shadowCoord: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(7) @interpolate(flat) pointSource: vec4<f32>) -> @location(0) vec4<f32> {
    mapRegion_1 = mapRegion;
    coord_1 = coord;
    gl_FrontFacing_1 = gl_FrontFacing;
    albedo_1 = albedo;
    world_1 = world;
    shadowCoord_1 = shadowCoord;
    surfaceNormal_1 = surfaceNormal;
    gl_FragCoord_1 = gl_FragCoord;
    pointSource_1 = pointSource;
    main_1();
    let _e19 = pixel;
    return _e19;
}
