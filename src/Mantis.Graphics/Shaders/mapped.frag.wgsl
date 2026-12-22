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

    let _e280 = screenPosition[3u];
    reach = _e280;
    let _e281 = reach;
    if (_e281 <= 0f) {
        return 1f;
    }
    let _e283 = screenPosition;
    let _e286 = screenPosition[2u];
    ndc = (_e283.xy / vec2(_e286));
    let _e289 = ndc;
    uv = ((_e289 * 0.5f) + vec2(0.5f));
    let _e294 = uv[1u];
    uv[1u] = (1f - _e294);
    let _e297 = uv;
    let _e298 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e297, 0f);
    d = _e298.x;
    let _e300 = d;
    if (_e300 >= 0.9999998f) {
        return 1f;
    }
    let _e303 = unnamed_1.cameraInverse;
    let _e304 = ndc;
    let _e305 = d;
    hit = (_e303 * vec4<f32>(_e304.x, _e304.y, _e305, 1f));
    let _e311 = hit[3u];
    let _e312 = hit;
    let _e315 = (_e312.xyz / vec3(_e311));
    hit[0u] = _e315.x;
    hit[1u] = _e315.y;
    hit[2u] = _e315.z;
    let _e322 = hit;
    let _e324 = world_1;
    behind = (_e322.xyz - _e324);
    let _e326 = behind;
    let _e327 = world_1;
    let _e329 = unnamed.camera;
    if (dot(_e326, (_e327 - _e329.xyz)) > 0f) {
        let _e334 = behind;
        local = length(_e334);
    } else {
        local = 0f;
    }
    let _e336 = local;
    gap = _e336;
    let _e337 = reach;
    let _e338 = gap;
    return smoothstep(0f, _e337, _e338);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e272 = mapRegion_1[3u];
    return ((i32(_e272) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e272 = (*c);
    (*c) = clamp(_e272, vec3(0f), vec3(1f));
    let _e276 = (*c);
    let _e281 = (*c);
    let _e283 = (*c);
    return select(((pow(_e276, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e281 * 12.92f), (_e283 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e272 = (*c_1);
    let _e278 = (*c_1);
    let _e281 = (*c_1);
    return select(pow(((_e272 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e278 / vec3(12.92f)), (_e281 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_5372_: bool;

    let _e286 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e286));
    let _e289 = gl_FragCoord_1;
    let _e291 = size;
    uv_1 = (_e289.xy / _e291);
    let _e294 = surfaceMode[3u];
    if (_e294 > 0f) {
        let _e296 = (*v);
        let _e298 = (*n);
        let _e300 = surfaceMode[2u];
        ray = refract(-(_e296), _e298, (1f / max(_e300, 1f)));
        let _e305 = unnamed_1.cameraViewProjection;
        let _e306 = world_1;
        entry = (_e305 * vec4<f32>(_e306.x, _e306.y, _e306.z, 1f));
        let _e313 = unnamed_1.cameraViewProjection;
        let _e314 = world_1;
        let _e315 = ray;
        let _e317 = surfaceMode[3u];
        let _e319 = (_e314 + (_e315 * _e317));
        exitClip = (_e313 * vec4<f32>(_e319.x, _e319.y, _e319.z, 1f));
        let _e326 = entry[3u];
        let _e327 = (_e326 > 0f);
        phi_5372_ = _e327;
        if _e327 {
            let _e329 = exitClip[3u];
            phi_5372_ = (_e329 > 0f);
        }
        let _e332 = phi_5372_;
        if _e332 {
            let _e333 = exitClip;
            let _e336 = exitClip[3u];
            let _e339 = entry;
            let _e342 = entry[3u];
            screenShift = (((_e333.xy / vec2(_e336)) - (_e339.xy / vec2(_e342))) * 0.5f);
            let _e348 = screenShift[1u];
            screenShift[1u] = -(_e348);
            let _e351 = screenShift;
            let _e352 = uv_1;
            uv_1 = (_e352 + _e351);
        }
    }
    let _e354 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e354));
    let _e359 = uv_1;
    let _e360 = size;
    let _e363 = limit;
    let _e365 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e359, (vec2(0.5f) / _e360), _e363));
    c_2 = _e365.xyz;
    let _e367 = (*roughness);
    let _e368 = (*roughness);
    let _e372 = size[1u];
    blurTexels = (((_e367 * _e368) * 0.02f) * _e372);
    let _e374 = blurTexels;
    if (_e374 >= 1f) {
        let _e376 = blurTexels;
        let _e377 = size;
        step_ = (vec2(_e376) / _e377);
        let _e380 = uv_1;
        let _e382 = step_[0u];
        let _e384 = step_[1u];
        let _e387 = size;
        let _e390 = limit;
        let _e392 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e380 + vec2<f32>(_e382, _e384)), (vec2(0.5f) / _e387), _e390));
        let _e394 = c_2;
        c_2 = (_e394 + _e392.xyz);
        let _e396 = uv_1;
        let _e398 = step_[0u];
        let _e401 = step_[1u];
        let _e404 = size;
        let _e407 = limit;
        let _e409 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e396 + vec2<f32>(-(_e398), _e401)), (vec2(0.5f) / _e404), _e407));
        let _e411 = c_2;
        c_2 = (_e411 + _e409.xyz);
        let _e413 = uv_1;
        let _e415 = step_[0u];
        let _e417 = step_[1u];
        let _e421 = size;
        let _e424 = limit;
        let _e426 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e413 + vec2<f32>(_e415, -(_e417))), (vec2(0.5f) / _e421), _e424));
        let _e428 = c_2;
        c_2 = (_e428 + _e426.xyz);
        let _e430 = uv_1;
        let _e431 = step_;
        let _e433 = size;
        let _e436 = limit;
        let _e438 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e430 - _e431), (vec2(0.5f) / _e433), _e436));
        let _e440 = c_2;
        c_2 = (_e440 + _e438.xyz);
        let _e442 = c_2;
        c_2 = (_e442 * 0.2f);
    }
    let _e445 = surfaceMode[1u];
    if (_e445 > 0.5f) {
        let _e447 = c_2;
        local_1 = _e447;
    } else {
        let _e448 = c_2;
        param = _e448;
        let _e449 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e449;
    }
    let _e450 = local_1;
    return _e450;
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e274 = unnamed_1.hazeColors[1i];
    let _e276 = (*light);
    let _e279 = (*light);
    return (_e274.xyz * ((0.42f * pow(_e276, 38f)) + (0.29f * pow(_e279, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e275 = unnamed.sun;
    let _e278 = unnamed.sun;
    if (dot(_e275.xyz, _e278.xyz) > 0.00000000000000000001f) {
        let _e282 = (*light_1);
        local_2 = (0.74f * (1f - pow(_e282, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e286 = local_2;
    away = _e286;
    let _e288 = unnamed.fog;
    let _e292 = unnamed_1.hazeColors[0i];
    let _e294 = away;
    return mix(_e288.xyz, _e292.xyz, vec3(_e294));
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
    light_2 = max(0f, dot((_e292 / vec3(max(_e293, 0.001f))), _e298.xyz));
    let _e304 = unnamed.fog[3u];
    let _e306 = dist;
    let _e311 = world_1[1u];
    air = (1f - exp(((-(_e304) * max(0f, (_e306 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e311 * 0.05f)), 0f, 1f))))));
    let _e320 = light_2;
    param_1 = _e320;
    let _e321 = hazeColor_u0028_f1_u003b((&param_1));
    let _e322 = light_2;
    param_2 = _e322;
    let _e323 = hazeGlow_u0028_f1_u003b((&param_2));
    airColor = (_e321 + _e323);
    let _e325 = (*c_3);
    let _e326 = airColor;
    param_3 = _e326;
    let _e327 = srgbToLinear_u0028_vf3_u003b((&param_3));
    let _e328 = air;
    return mix(_e325, _e327, vec3(_e328));
}

fn debugDraw_u0028_() -> i32 {
    let _e272 = mapRegion_1[3u];
    return (i32(_e272) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_4: vec3<f32>;
    var id: u32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e285 = (*view);
    if (_e285 == 1i) {
        let _e287 = (*base);
        param_4 = _e287;
        let _e288 = linearToSrgb_u0028_vf3_u003b((&param_4));
        c_4 = _e288;
    } else {
        let _e289 = (*view);
        if (_e289 == 2i) {
            let _e291 = (*n_1);
            c_4 = clamp(((_e291 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e298 = (*view);
            if (_e298 == 3i) {
                let _e300 = (*roughness_1);
                c_4 = vec3(_e300);
            } else {
                let _e302 = (*view);
                if (_e302 == 4i) {
                    let _e304 = world_1;
                    let _e306 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e304, _e306.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e315 = (*view);
                    if (_e315 == 5i) {
                        let _e317 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e317 + 1i)) * 10368889u) & 16777215u);
                        let _e322 = id;
                        let _e326 = id;
                        let _e331 = id;
                        c_4 = (vec3<f32>(f32((_e322 >> u32(16i))), f32(((_e326 >> u32(8i)) & 255u)), f32((_e331 & 255u))) / vec3(255f));
                    } else {
                        let _e337 = (*view);
                        if (_e337 == 6i) {
                            let _e339 = (*direct);
                            param_5 = _e339;
                            let _e340 = linearToSrgb_u0028_vf3_u003b((&param_5));
                            c_4 = _e340;
                        } else {
                            let _e341 = (*view);
                            if (_e341 == 7i) {
                                let _e343 = (*indirect);
                                param_6 = _e343;
                                let _e344 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                c_4 = _e344;
                            } else {
                                let _e345 = (*view);
                                if (_e345 == 8i) {
                                    let _e347 = (*reflection);
                                    param_7 = _e347;
                                    let _e348 = linearToSrgb_u0028_vf3_u003b((&param_7));
                                    c_4 = _e348;
                                } else {
                                    let _e349 = (*view);
                                    if (_e349 == 9i) {
                                        let _e351 = (*shadow);
                                        c_4 = vec3(_e351);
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
    let _e353 = c_4;
    return vec4<f32>(_e353.x, _e353.y, _e353.z, 1f);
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

    let _e285 = unnamed_1.weatherData[1i][3u];
    count = i32(_e285);
    let _e289 = unnamed_1.weatherData[2i];
    let _e294 = unnamed_1.weatherData[3i][3u];
    slant = (_e289.xy / vec2(max(_e294, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e298 = i;
        if (_e298 < 8i) {
            let _e300 = i;
            let _e301 = count;
            if (_e300 >= _e301) {
                break;
            }
            let _e303 = i;
            let _e308 = unnamed_1.weatherData[(4i + (2i * _e303))];
            lo = _e308.xyz;
            let _e310 = i;
            let _e315 = unnamed_1.weatherData[(5i + (2i * _e310))];
            hi = _e315.xyz;
            let _e318 = lo[1u];
            let _e320 = (*p)[1u];
            h = (_e318 - _e320);
            let _e322 = h;
            if (_e322 < 0f) {
                continue;
            }
            let _e324 = (*p);
            let _e326 = slant;
            let _e327 = h;
            q = (_e324.xz - (_e326 * _e327));
            let _e331 = q[0u];
            let _e333 = lo[0u];
            let _e336 = hi[0u];
            let _e338 = q[0u];
            let _e342 = q[1u];
            let _e344 = lo[2u];
            let _e347 = hi[2u];
            let _e349 = q[1u];
            inside = min(min((_e331 - _e333), (_e336 - _e338)), min((_e342 - _e344), (_e347 - _e349)));
            let _e353 = h;
            edge = (0.08f + (0.03f * _e353));
            let _e356 = cover;
            let _e357 = edge;
            let _e359 = edge;
            let _e360 = inside;
            cover = max(_e356, smoothstep(-(_e357), _e359, _e360));
            continue;
        } else {
            break;
        }
        continuing {
            let _e363 = i;
            i = (_e363 + 1i);
        }
    }
    let _e365 = cover;
    return _e365;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_8: vec3<f32>;

    let _e281 = unnamed_1.weatherData[1i][2u];
    flash = _e281;
    let _e282 = flash;
    if (NO_WEATHER || (_e282 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e285 = world_1;
    param_8 = _e285;
    let _e286 = shelterCover_u0028_vf3_u003b((&param_8));
    open = (1f - (0.75f * _e286));
    let _e289 = flash;
    let _e290 = open;
    let _e294 = unnamed_1.weatherData[3i];
    let _e297 = (*base_1);
    let _e299 = (*metallic);
    let _e302 = (*ao);
    let _e305 = (*n_2)[1u];
    return (((((_e294.xyz * (_e289 * _e290)) * _e297) * (1f - _e299)) * _e302) * (0.35f + (0.65f * max(_e305, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e273 = (*uv_2);
    let _e274 = (*pitch);
    let _e279 = (*pitch);
    return ((vec2(1f) + (_e273 * (_e274 - 2f))) / vec2(_e279));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2615_: bool;

    let _e273 = (*ray_1);
    a = abs(_e273);
    let _e276 = a[0u];
    let _e278 = a[1u];
    let _e279 = (_e276 >= _e278);
    phi_2615_ = _e279;
    if _e279 {
        let _e281 = a[0u];
        let _e283 = a[2u];
        phi_2615_ = (_e281 >= _e283);
    }
    let _e286 = phi_2615_;
    if _e286 {
        let _e288 = (*ray_1)[0u];
        return select(1i, 0i, (_e288 >= 0f));
    }
    let _e292 = a[1u];
    let _e294 = a[2u];
    if (_e292 >= _e294) {
        let _e297 = (*ray_1)[1u];
        return select(3i, 2i, (_e297 >= 0f));
    }
    let _e301 = (*ray_1)[2u];
    return select(5i, 4i, (_e301 >= 0f));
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

    let _e281 = (*d_1);
    param_9 = _e281;
    let _e282 = pointFace_u0028_vf3_u003b((&param_9));
    face = _e282;
    let _e283 = face;
    if (_e283 < 2i) {
        let _e285 = face;
        if (_e285 == 0i) {
            let _e288 = (*d_1)[2u];
            local_3 = -(_e288);
        } else {
            let _e291 = (*d_1)[2u];
            local_3 = _e291;
        }
        let _e292 = local_3;
        let _e294 = (*d_1)[1u];
        let _e298 = (*d_1)[0u];
        st = (vec2<f32>(_e292, -(_e294)) / vec2(abs(_e298)));
    } else {
        let _e302 = face;
        if (_e302 < 4i) {
            let _e305 = (*d_1)[0u];
            let _e306 = face;
            if (_e306 == 2i) {
                let _e309 = (*d_1)[2u];
                local_4 = _e309;
            } else {
                let _e311 = (*d_1)[2u];
                local_4 = -(_e311);
            }
            let _e313 = local_4;
            let _e316 = (*d_1)[1u];
            st = (vec2<f32>(_e305, _e313) / vec2(abs(_e316)));
        } else {
            let _e320 = face;
            if (_e320 == 4i) {
                let _e323 = (*d_1)[0u];
                local_5 = _e323;
            } else {
                let _e325 = (*d_1)[0u];
                local_5 = -(_e325);
            }
            let _e327 = local_5;
            let _e329 = (*d_1)[1u];
            let _e333 = (*d_1)[2u];
            st = (vec2<f32>(_e327, -(_e329)) / vec2(abs(_e333)));
        }
    }
    let _e337 = face;
    let _e340 = st;
    param_10 = ((_e340 * 0.5f) + vec2(0.5f));
    let _e344 = (*pitch_1);
    param_11 = _e344;
    let _e345 = innerTile_u0028_vf2_u003b_f1_u003b((&param_10), (&param_11));
    return (vec2<f32>(f32(_e337), 0f) + _e345);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_12: vec3<f32>;
    var param_13: f32;

    let _e280 = unnamed_1.localLights[0i][2u];
    c_5 = _e280;
    let _e284 = unnamed_1.localLights[0i][3u];
    s = _e284;
    let _e285 = c_5;
    let _e287 = (*direction)[0u];
    let _e289 = s;
    let _e291 = (*direction)[2u];
    let _e295 = (*direction)[1u];
    let _e296 = s;
    let _e298 = (*direction)[0u];
    let _e300 = c_5;
    let _e302 = (*direction)[2u];
    param_12 = vec3<f32>(((_e285 * _e287) - (_e289 * _e291)), _e295, ((_e296 * _e298) + (_e300 * _e302)));
    let _e306 = (*pitch_2);
    param_13 = _e306;
    let _e307 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_12), (&param_13));
    return _e307;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e274 = (*face_1);
    let _e275 = (*layer);
    let _e280 = (*grid);
    let _e282 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e274 + vec2<f32>(0f, (6f + (8f * _e275)))) / _e280), 0f);
    return _e282.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e278 = (*roughness_2);
    row = (_e278 * 5f);
    let _e280 = (*face_2);
    let _e281 = row;
    let _e283 = (*layer_1);
    lo_1 = (_e280 + vec2<f32>(0f, (floor(_e281) + (8f * _e283))));
    let _e288 = (*face_2);
    let _e289 = row;
    let _e291 = (*layer_1);
    hi_1 = (_e288 + vec2<f32>(0f, (ceil(_e289) + (8f * _e291))));
    let _e296 = lo_1;
    let _e297 = (*grid_1);
    let _e299 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e296 / _e297), 0f);
    let _e301 = hi_1;
    let _e302 = (*grid_1);
    let _e304 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e301 / _e302), 0f);
    let _e306 = row;
    return mix(_e299.xyz, _e304.xyz, vec3(fract(_e306)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e281 = (*i_1);
    let _e286 = unnamed_1.reflectionData[(4i + (2i * _e281))];
    center = _e286.xyz;
    let _e288 = (*i_1);
    let _e293 = unnamed_1.reflectionData[(5i + (2i * _e288))];
    extents = _e293.xyz;
    let _e295 = center;
    let _e296 = extents;
    let _e298 = (*p_1);
    low = ((_e295 - _e296) - _e298);
    let _e300 = center;
    let _e301 = extents;
    let _e303 = (*p_1);
    high = ((_e300 + _e301) - _e303);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e305 = axis;
        if (_e305 < 3i) {
            let _e307 = axis;
            let _e309 = (*r)[_e307];
            if (abs(_e309) >= 0.000001f) {
                let _e312 = t;
                let _e313 = axis;
                let _e315 = low[_e313];
                let _e316 = axis;
                let _e318 = (*r)[_e316];
                let _e320 = axis;
                let _e322 = high[_e320];
                let _e323 = axis;
                let _e325 = (*r)[_e323];
                t = min(_e312, max((_e315 / _e318), (_e322 / _e325)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e329 = axis;
            axis = (_e329 + 1i);
        }
    }
    let _e331 = t;
    if (_e331 < 100000000000000000000000000000f) {
        let _e333 = (*p_1);
        let _e334 = (*r);
        let _e335 = t;
        let _e339 = center;
        local_6 = ((_e333 + (_e334 * max(_e335, 0f))) - _e339);
    } else {
        let _e341 = (*r);
        local_6 = _e341;
    }
    let _e342 = local_6;
    return _e342;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e278 = (*i_2);
    let _e283 = unnamed_1.reflectionData[(4i + (2i * _e278))];
    shape = _e283;
    let _e284 = (*i_2);
    let _e289 = unnamed_1.reflectionData[(5i + (2i * _e284))];
    size_1 = _e289;
    let _e290 = size_1;
    let _e292 = (*p_2);
    let _e293 = shape;
    inside_1 = (_e290.xyz - abs((_e292 - _e293.xyz)));
    let _e299 = inside_1[0u];
    let _e301 = inside_1[1u];
    let _e303 = inside_1[2u];
    margin = min(_e299, min(_e301, _e303));
    let _e306 = margin;
    if (_e306 <= 0f) {
        return 0f;
    }
    let _e309 = shape[3u];
    if (_e309 > 0f) {
        let _e311 = margin;
        let _e313 = shape[3u];
        local_7 = min((_e311 / _e313), 1f);
    } else {
        local_7 = 1f;
    }
    let _e316 = local_7;
    return _e316;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e275 = unnamed_1.bakedLight[0i];
    let _e278 = (*x);
    let _e279 = (*y);
    let _e282 = textureLoad(environmentMapTexture, (vec2<i32>(_e275.xy) + vec2<i32>(_e278, _e279)), 0i);
    return _e282;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_3: vec2<f32>;

    let _e274 = (*d_2);
    a_1 = abs(_e274);
    let _e276 = (*d_2);
    let _e279 = a_1[0u];
    let _e281 = a_1[1u];
    let _e284 = a_1[2u];
    p_3 = (_e276.xy / vec2(((_e279 + _e281) + _e284)));
    let _e289 = (*d_2)[2u];
    if (_e289 < 0f) {
        let _e291 = p_3;
        let _e297 = p_3[0u];
        let _e301 = p_3[1u];
        p_3 = ((vec2(1f) - abs(_e291.yx)) * vec2<f32>(select(-1f, 1f, (_e297 >= 0f)), select(-1f, 1f, (_e301 >= 0f))));
    }
    let _e306 = p_3;
    return ((_e306 * 0.5f) + vec2(0.5f));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_1: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e275 = (*v_1);
    let _e276 = (*v_1);
    length2_ = dot(_e275, _e276);
    let _e278 = length2_;
    if (_e278 > 0.00000000000000000001f) {
        let _e280 = (*v_1);
        let _e281 = length2_;
        local_8 = (_e280 * inverseSqrt(_e281));
    } else {
        let _e284 = (*fallback);
        local_8 = _e284;
    }
    let _e285 = local_8;
    return _e285;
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

    let _e319 = unnamed_1.bakedLight[3i];
    count_1 = vec3<i32>(_e319.xyz);
    let _e323 = count_1[0u];
    if (_e323 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e327 = unnamed_1.bakedLight[2i];
    spacing = _e327.xyz;
    let _e329 = count_1;
    last = vec3<f32>((_e329 - vec3(1i)));
    let _e333 = world_1;
    let _e336 = unnamed_1.bakedLight[1i];
    let _e339 = spacing;
    cell = ((_e333 - _e336.xyz) / _e339);
    let _e341 = cell;
    let _e343 = cell;
    let _e344 = last;
    beyond = max(max(-(_e341), (_e343 - _e344)), vec3<f32>(0f, 0f, 0f));
    let _e349 = beyond[0u];
    let _e351 = beyond[1u];
    let _e353 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e349, max(_e351, _e353)))), 1f);
    let _e359 = inside_2;
    if (_e359 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e362 = spacing[0u];
    let _e364 = spacing[1u];
    let _e366 = spacing[2u];
    nearest = min(_e362, min(_e364, _e366));
    let _e369 = world_1;
    let _e370 = (*n_3);
    let _e372 = (*v_2);
    let _e376 = nearest;
    from_ = (_e369 + ((((_e370 * 0.6f) + (_e372 * 0.4f)) * 0.25f) * _e376));
    let _e379 = cell;
    let _e381 = last;
    low_1 = vec3<i32>(clamp(floor(_e379), vec3<f32>(0f, 0f, 0f), _e381));
    let _e384 = cell;
    let _e385 = low_1;
    part = clamp((_e384 - vec3<f32>(_e385)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e392 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e392) / 8i);
    let _e395 = (*n_3);
    across = vec4<f32>(1f, _e395.x, _e395.y, _e395.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e400 = i_3;
        if (_e400 < 8i) {
            let _e402 = i_3;
            let _e404 = i_3;
            let _e408 = i_3;
            corner = vec3<i32>((_e402 & 1i), ((_e404 >> u32(1i)) & 1i), (_e408 >> u32(2i)));
            let _e412 = part;
            let _e415 = part;
            let _e416 = corner;
            share = mix((vec3(1f) - _e412), _e415, vec3<f32>(_e416));
            let _e420 = share[0u];
            let _e422 = share[1u];
            let _e425 = share[2u];
            weight = ((_e420 * _e422) * _e425);
            let _e427 = weight;
            if (_e427 < 0.0001f) {
                continue;
            }
            let _e429 = low_1;
            let _e430 = corner;
            let _e432 = count_1;
            at = min((_e429 + _e430), (_e432 - vec3(1i)));
            let _e437 = at[2u];
            let _e439 = count_1[1u];
            let _e442 = at[1u];
            let _e445 = count_1[0u];
            let _e448 = at[0u];
            index = ((((_e437 * _e439) + _e442) * _e445) + _e448);
            let _e450 = index;
            let _e451 = columns;
            x_1 = ((_e450 - (i32(floor((f32(_e450) / f32(_e451)))) * _e451)) * 8i);
            let _e463 = unnamed_1.bakedLight[1i][3u];
            let _e465 = index;
            let _e466 = columns;
            y_1 = (i32(_e463) + ((_e465 / _e466) * 9i));
            let _e472 = unnamed_1.bakedLight[1i];
            let _e474 = at;
            let _e476 = spacing;
            probe = (_e472.xyz + (vec3<f32>(_e474) * _e476));
            let _e479 = probe;
            let _e480 = world_1;
            param_14 = (_e479 - _e480);
            let _e482 = (*n_3);
            param_15 = _e482;
            let _e483 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_14), (&param_15));
            let _e484 = (*n_3);
            facing = ((0.5f * dot(_e483, _e484)) + 0.5f);
            let _e488 = facing;
            let _e489 = facing;
            let _e492 = weight;
            weight = (_e492 * ((_e488 * _e489) + 0.05f));
            let _e494 = from_;
            let _e495 = probe;
            away_1 = (_e494 - _e495);
            let _e497 = away_1;
            range = length(_e497);
            let _e499 = x_1;
            let _e501 = y_1;
            let _e507 = away_1;
            param_16 = _e507;
            let _e508 = (*n_3);
            param_17 = _e508;
            let _e509 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_16), (&param_17));
            param_18 = _e509;
            let _e510 = octahedral_u0028_vf3_u003b((&param_18));
            tile = ((vec2<f32>(f32(_e499), f32((_e501 + 1i))) + vec2(1f)) + (_e510 * 6f));
            let _e515 = unnamed_1.bakedLight[0i];
            let _e517 = tile;
            let _e519 = textureDimensions(environmentMapTexture, 0i);
            let _e523 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e515.xy + _e517) / vec2<f32>(vec2<i32>(_e519))), 0f);
            moments = _e523.xy;
            let _e525 = range;
            let _e527 = moments[0u];
            if (_e525 > _e527) {
                let _e530 = moments[1u];
                let _e532 = moments[0u];
                let _e534 = moments[0u];
                variance = abs((_e530 - (_e532 * _e534)));
                let _e538 = range;
                let _e540 = moments[0u];
                past = (_e538 - _e540);
                let _e542 = variance;
                let _e543 = variance;
                let _e544 = past;
                let _e545 = past;
                seen = (_e542 / max((_e543 + (_e544 * _e545)), 0.00000001f));
                let _e550 = seen;
                let _e551 = seen;
                let _e553 = seen;
                let _e556 = weight;
                weight = (_e556 * max(((_e550 * _e551) * _e553), 0.0001f));
            }
            let _e558 = x_1;
            param_19 = (_e558 + 3i);
            let _e560 = y_1;
            param_20 = _e560;
            let _e561 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_19), (&param_20));
            if (_e561.x < 0.5f) {
                let _e564 = weight;
                weight = (_e564 * 0.001f);
            }
            let _e566 = weight;
            let _e567 = x_1;
            param_21 = _e567;
            let _e568 = y_1;
            param_22 = _e568;
            let _e569 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_21), (&param_22));
            let _e570 = across;
            let _e572 = x_1;
            param_23 = (_e572 + 1i);
            let _e574 = y_1;
            param_24 = _e574;
            let _e575 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_23), (&param_24));
            let _e576 = across;
            let _e578 = x_1;
            param_25 = (_e578 + 2i);
            let _e580 = y_1;
            param_26 = _e580;
            let _e581 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_25), (&param_26));
            let _e582 = across;
            let _e587 = light_3;
            light_3 = (_e587 + (max(vec3<f32>(dot(_e569, _e570), dot(_e575, _e576), dot(_e581, _e582)), vec3<f32>(0f, 0f, 0f)) * _e566));
            let _e589 = weight;
            let _e590 = total;
            total = (_e590 + _e589);
            continue;
        } else {
            break;
        }
        continuing {
            let _e592 = i_3;
            i_3 = (_e592 + 1i);
        }
    }
    let _e594 = light_3;
    let _e595 = total;
    let _e598 = (_e594 / vec3(max(_e595, 0.000000000001f)));
    let _e599 = inside_2;
    return vec4<f32>(_e598.x, _e598.y, _e598.z, _e599);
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

    let _e285 = lightmapCoord_1[2u];
    chart = i32((_e285 + 0.5f));
    let _e291 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e291);
    let _e293 = chart;
    let _e294 = width;
    let _e305 = unnamed_1.bakedLight[2i][3u];
    let _e307 = chart;
    let _e308 = width;
    param_27 = (_e293 - (i32(floor((f32(_e293) / f32(_e294)))) * _e294));
    param_28 = (i32(_e305) + (_e307 / _e308));
    let _e311 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_27), (&param_28));
    place = _e311;
    let _e314 = unnamed_1.bakedLight[0i];
    let _e316 = place;
    let _e321 = lightmapCoord_1;
    let _e324 = place;
    at_1 = (((_e314.xy + _e316.xy) + vec2(0.5f)) + (clamp(_e321.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e324.zw - vec2(1f))));
    let _e330 = textureDimensions(environmentMapTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e330));
    let _e333 = at_1;
    let _e334 = size_2;
    let _e336 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e333 / _e334), 0f);
    light_4 = _e336.xyz;
    let _e338 = at_1;
    let _e342 = unnamed_1.bakedLight[0i][3u];
    let _e345 = size_2;
    let _e347 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e338 + vec2<f32>(0f, _e342)) / _e345), 0f);
    from_1 = _e347.xyz;
    let _e349 = from_1;
    let _e350 = surfaceNormal_1;
    param_29 = _e350;
    let _e351 = (*n_4);
    param_30 = _e351;
    let _e352 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_29), (&param_30));
    flatLight = (1f + max(dot(_e349, _e352), 0f));
    let _e356 = light_4;
    let _e357 = from_1;
    let _e358 = (*n_4);
    let _e361 = flatLight;
    return (_e356 * clamp(((1f + dot(_e357, _e358)) / _e361), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var phi_4786_: bool;

    phi_4786_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e281 = unnamed_1.bakedLight[0i][2u];
        phi_4786_ = (_e281 < 0.5f);
    }
    let _e284 = phi_4786_;
    if _e284 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e287 = unnamed_1.skyLight[1i];
    let _e288 = _e287.xyz;
    let _e294 = lightmapCoord_1[2u];
    if (_e294 > -0.5f) {
        let _e296 = (*n_5);
        param_31 = _e296;
        let _e297 = lightmapLight_u0028_vf3_u003b((&param_31));
        local_9 = vec4<f32>(_e297.x, _e297.y, _e297.z, 1f);
    } else {
        let _e302 = (*n_5);
        param_32 = _e302;
        let _e303 = (*v_3);
        param_33 = _e303;
        let _e304 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_32), (&param_33));
        local_9 = _e304;
    }
    let _e305 = local_9;
    return (vec4<f32>(_e288.x, _e288.y, _e288.z, 1f) * _e305);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4268_: bool;

    phi_4268_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e275 = unnamed_1.reflectionData[3i][0u];
        phi_4268_ = (_e275 < 0.5f);
    }
    let _e278 = phi_4268_;
    if _e278 {
        return 1f;
    }
    let _e279 = gl_FragCoord_1;
    let _e282 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e279.xy), 0i);
    return _e282.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e273 = (*ndc_1);
    uv_3 = ((_e273.xy * 0.5f) + vec2(0.5f));
    let _e279 = uv_3[1u];
    uv_3[1u] = (1f - _e279);
    let _e282 = uv_3;
    return _e282;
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
    var phi_3671_: bool;
    var phi_3678_: bool;
    var phi_3686_: bool;
    var phi_3693_: bool;
    var phi_3798_: bool;
    var phi_3819_: bool;

    let _e326 = unnamed_1.reflectionData[0i];
    settings = _e326;
    let _e329 = unnamed_1.reflectionData[1i];
    history = _e329;
    phi_3671_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e334 = unnamed_1.reflectionData[3i][1u];
        phi_3671_ = (_e334 < 0.5f);
    }
    let _e337 = phi_3671_;
    phi_3678_ = _e337;
    if !(_e337) {
        let _e340 = history[2u];
        phi_3678_ = (_e340 < 0.5f);
    }
    let _e343 = phi_3678_;
    phi_3686_ = _e343;
    if !(_e343) {
        let _e345 = (*roughness_3);
        let _e347 = history[0u];
        phi_3686_ = (_e345 >= _e347);
    }
    let _e350 = phi_3686_;
    phi_3693_ = _e350;
    if !(_e350) {
        let _e353 = settings[0u];
        phi_3693_ = (_e353 <= 0f);
    }
    let _e356 = phi_3693_;
    if _e356 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e357 = (*v_4);
    let _e359 = (*n_6);
    r_1 = reflect(-(_e357), _e359);
    let _e362 = settings[1u];
    reach_1 = _e362;
    let _e364 = settings[3u];
    thickness = _e364;
    let _e366 = settings[2u];
    steps = i32(_e366);
    let _e369 = unnamed.camera;
    let _e371 = world_1;
    eyeDistance = distance(_e369.xyz, _e371);
    let _e373 = world_1;
    let _e374 = (*n_6);
    let _e375 = eyeDistance;
    start = (_e373 + (_e374 * max(0.01f, (0.002f * _e375))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e380 = k;
        if (_e380 <= 64i) {
            let _e382 = k;
            let _e383 = steps;
            if (_e382 > _e383) {
                break;
            }
            let _e385 = k;
            let _e387 = steps;
            f = (f32(_e385) / f32(_e387));
            let _e390 = reach_1;
            let _e391 = f;
            let _e393 = f;
            t_1 = ((_e390 * _e391) * _e393);
            let _e395 = start;
            let _e396 = r_1;
            let _e397 = t_1;
            q_1 = (_e395 + (_e396 * _e397));
            let _e402 = unnamed_1.reflectionMatrices[0i];
            let _e403 = q_1;
            clip = (_e402 * vec4<f32>(_e403.x, _e403.y, _e403.z, 1f));
            let _e410 = clip[3u];
            if (_e410 <= 0f) {
                break;
            }
            let _e412 = clip;
            let _e415 = clip[3u];
            ndc_2 = (_e412.xyz / vec3(_e415));
            let _e418 = ndc_2;
            let _e422 = any((abs(_e418.xy) > vec2<f32>(1f, 1f)));
            phi_3798_ = _e422;
            if !(_e422) {
                let _e425 = ndc_2[2u];
                phi_3798_ = (_e425 > 1f);
            }
            let _e428 = phi_3798_;
            if _e428 {
                break;
            }
            let _e429 = ndc_2;
            param_34 = _e429;
            let _e430 = historyUV_u0028_vf3_u003b((&param_34));
            let _e431 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e430, 0f);
            d_3 = _e431.x;
            let _e433 = d_3;
            let _e434 = (_e433 < 0.9999998f);
            phi_3819_ = _e434;
            if _e434 {
                let _e435 = d_3;
                let _e437 = ndc_2[2u];
                phi_3819_ = (_e435 < _e437);
            }
            let _e440 = phi_3819_;
            if _e440 {
                let _e443 = unnamed_1.reflectionMatrices[1i];
                let _e444 = ndc_2;
                let _e445 = _e444.xy;
                let _e446 = d_3;
                h_1 = (_e443 * vec4<f32>(_e445.x, _e445.y, _e446, 1f));
                let _e452 = unnamed.camera;
                let _e454 = q_1;
                let _e457 = unnamed.camera;
                let _e459 = h_1;
                let _e462 = h_1[3u];
                gap_1 = (distance(_e452.xyz, _e454) - distance(_e457.xyz, (_e459.xyz / vec3(_e462))));
                let _e467 = gap_1;
                let _e468 = thickness;
                let _e469 = t_1;
                let _e470 = last_1;
                if (_e467 < (_e468 + (_e469 - _e470))) {
                    let _e474 = t_1;
                    found = _e474;
                    break;
                }
            }
            let _e475 = t_1;
            last_1 = _e475;
            continue;
        } else {
            break;
        }
        continuing {
            let _e476 = k;
            k = (_e476 + 1i);
        }
    }
    let _e478 = found;
    if (_e478 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e480 = last_1;
    lo_2 = _e480;
    let _e481 = found;
    hi_2 = _e481;
    k_1 = 0i;
    loop {
        let _e482 = k_1;
        if (_e482 < 6i) {
            let _e484 = lo_2;
            let _e485 = hi_2;
            mid = (0.5f * (_e484 + _e485));
            let _e490 = unnamed_1.reflectionMatrices[0i];
            let _e491 = start;
            let _e492 = r_1;
            let _e493 = mid;
            let _e495 = (_e491 + (_e492 * _e493));
            clip_1 = (_e490 * vec4<f32>(_e495.x, _e495.y, _e495.z, 1f));
            let _e501 = clip_1;
            let _e504 = clip_1[3u];
            ndc_3 = (_e501.xyz / vec3(_e504));
            let _e507 = ndc_3;
            param_35 = _e507;
            let _e508 = historyUV_u0028_vf3_u003b((&param_35));
            let _e509 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e508, 0f);
            d_4 = _e509.x;
            let _e511 = d_4;
            let _e513 = ndc_3[2u];
            if (_e511 < _e513) {
                let _e515 = mid;
                hi_2 = _e515;
            } else {
                let _e516 = mid;
                lo_2 = _e516;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e517 = k_1;
            k_1 = (_e517 + 1i);
        }
    }
    let _e521 = unnamed_1.reflectionMatrices[0i];
    let _e522 = start;
    let _e523 = r_1;
    let _e524 = hi_2;
    let _e526 = (_e522 + (_e523 * _e524));
    clip_2 = (_e521 * vec4<f32>(_e526.x, _e526.y, _e526.z, 1f));
    let _e532 = clip_2;
    let _e535 = clip_2[3u];
    ndc_4 = (_e532.xyz / vec3(_e535));
    let _e538 = ndc_4;
    param_36 = _e538;
    let _e539 = historyUV_u0028_vf3_u003b((&param_36));
    uv_4 = _e539;
    let _e540 = uv_4;
    let _e541 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e540, 0f);
    d_5 = _e541.x;
    let _e543 = d_5;
    if (_e543 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e547 = unnamed_1.reflectionMatrices[1i];
    let _e548 = ndc_4;
    let _e549 = _e548.xy;
    let _e550 = d_5;
    h_2 = (_e547 * vec4<f32>(_e549.x, _e549.y, _e550, 1f));
    let _e555 = h_2;
    let _e558 = h_2[3u];
    hit_1 = (_e555.xyz / vec3(_e558));
    let _e563 = unnamed_1.reflectionMatrices[2i];
    let _e564 = hit_1;
    before = (_e563 * vec4<f32>(_e564.x, _e564.y, _e564.z, 1f));
    let _e571 = before[3u];
    if (_e571 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e573 = before;
    let _e576 = before[3u];
    previous = (_e573.xyz / vec3(_e576));
    let _e579 = previous;
    if any((abs(_e579.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e584 = previous;
    param_37 = _e584;
    let _e585 = historyUV_u0028_vf3_u003b((&param_37));
    back = _e585;
    let _e586 = back;
    let _e587 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e586, 0f);
    pd = _e587.x;
    let _e589 = pd;
    if (_e589 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e593 = unnamed_1.reflectionMatrices[3i];
    let _e594 = previous;
    let _e595 = _e594.xy;
    let _e596 = pd;
    ph = (_e593 * vec4<f32>(_e595.x, _e595.y, _e596, 1f));
    let _e601 = thickness;
    let _e604 = unnamed.camera;
    let _e606 = hit_1;
    tolerance = max((0.5f * _e601), (0.02f * distance(_e604.xyz, _e606)));
    let _e610 = ph;
    let _e613 = ph[3u];
    let _e616 = hit_1;
    let _e618 = tolerance;
    if (distance((_e610.xyz / vec3(_e613)), _e616) > _e618) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e620 = textureDimensions(reflectionHistoryTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e620));
    let _e623 = size_3;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e623));
    let _e628 = back;
    let _e629 = size_3;
    let _e632 = limit_1;
    let _e634 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e628, (vec2(0.5f) / _e629), _e632), 0f);
    c_6 = _e634.xyz;
    let _e636 = (*roughness_3);
    let _e637 = (*roughness_3);
    let _e639 = hi_2;
    let _e642 = unnamed.camera;
    let _e644 = hit_1;
    spread = min((((_e636 * _e637) * _e639) / max(distance(_e642.xyz, _e644), 0.1f)), 0.05f);
    let _e649 = spread;
    let _e651 = size_3[1u];
    if ((_e649 * _e651) >= 1f) {
        let _e654 = spread;
        let _e656 = size_3[1u];
        let _e659 = size_3[0u];
        let _e661 = spread;
        o = vec2<f32>(((_e654 * _e656) / _e659), _e661);
        let _e663 = back;
        let _e664 = o;
        let _e666 = size_3;
        let _e669 = limit_1;
        let _e671 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e663 + _e664), (vec2(0.5f) / _e666), _e669), 0f);
        let _e673 = c_6;
        c_6 = (_e673 + _e671.xyz);
        let _e675 = back;
        let _e676 = o;
        let _e678 = size_3;
        let _e681 = limit_1;
        let _e683 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e675 - _e676), (vec2(0.5f) / _e678), _e681), 0f);
        let _e685 = c_6;
        c_6 = (_e685 + _e683.xyz);
        let _e687 = back;
        let _e689 = o[0u];
        let _e691 = o[1u];
        let _e695 = size_3;
        let _e698 = limit_1;
        let _e700 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e687 + vec2<f32>(_e689, -(_e691))), (vec2(0.5f) / _e695), _e698), 0f);
        let _e702 = c_6;
        c_6 = (_e702 + _e700.xyz);
        let _e704 = back;
        let _e706 = o[0u];
        let _e709 = o[1u];
        let _e712 = size_3;
        let _e715 = limit_1;
        let _e717 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e704 + vec2<f32>(-(_e706), _e709)), (vec2(0.5f) / _e712), _e715), 0f);
        let _e719 = c_6;
        c_6 = (_e719 + _e717.xyz);
        let _e721 = c_6;
        c_6 = (_e721 * 0.2f);
    }
    let _e724 = surfaceMode[1u];
    if (_e724 < 0.5f) {
        let _e726 = c_6;
        param_38 = _e726;
        let _e727 = srgbToLinear_u0028_vf3_u003b((&param_38));
        c_6 = _e727;
    }
    let _e730 = unnamed.sun[3u];
    let _e732 = c_6;
    c_6 = (_e732 / vec3(max(_e730, 0.000001f)));
    let _e735 = uv_4;
    let _e736 = uv_4;
    let _e740 = back;
    let _e741 = back;
    edge_1 = min(min(_e735, (vec2(1f) - _e736)), min(_e740, (vec2(1f) - _e741)));
    let _e747 = edge_1[0u];
    let _e749 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e747, _e749));
    let _e752 = hi_2;
    let _e753 = reach_1;
    let _e757 = confidence;
    confidence = (_e757 * (1f - smoothstep(0.75f, 1f, (_e752 / _e753))));
    let _e760 = history[0u];
    let _e763 = history[0u];
    let _e764 = (*roughness_3);
    let _e767 = confidence;
    confidence = (_e767 * (1f - smoothstep((0.7f * _e760), _e763, _e764)));
    let _e769 = r_1;
    let _e770 = (*v_4);
    let _e774 = confidence;
    confidence = (_e774 * (1f - smoothstep(0.55f, 0.9f, dot(_e769, _e770))));
    let _e776 = c_6;
    let _e777 = max(_e776, vec3<f32>(0f, 0f, 0f));
    let _e778 = confidence;
    let _e780 = settings[0u];
    return vec4<f32>(_e777.x, _e777.y, _e777.z, (_e778 * _e780));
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

    let _e341 = unnamed_1.localLights[0i][1u];
    intensity = _e341;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e342 = (*n_7);
    param_39 = _e342;
    let _e343 = (*v_5);
    param_40 = _e343;
    let _e344 = (*roughness_4);
    param_41 = _e344;
    let _e345 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    traced = _e345;
    let _e346 = screenOcclusion_u0028_();
    let _e347 = (*ao_1);
    (*ao_1) = (_e347 * _e346);
    let _e349 = (*n_7);
    param_42 = _e349;
    let _e350 = (*v_5);
    param_43 = _e350;
    let _e351 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_42), (&param_43));
    baked = _e351;
    let _e352 = intensity;
    if (_e352 < 0f) {
        let _e354 = baked;
        let _e357 = baked[3u];
        let _e360 = (*base_2);
        let _e362 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e354.xyz, vec3(_e357)) * _e360) * (1f - _e362));
        let _e366 = traced[3u];
        if (_e366 > 0f) {
            let _e368 = (*n_7);
            let _e369 = (*v_5);
            nv = clamp(dot(_e368, _e369), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e372 = (*roughness_4);
            let _e373 = c0_;
            let _e375 = c1_;
            q_2 = ((_e373 * _e372) + _e375);
            let _e378 = q_2[0u];
            let _e380 = q_2[0u];
            let _e382 = nv;
            let _e387 = q_2[0u];
            let _e390 = q_2[1u];
            a004_ = ((min((_e378 * _e380), exp2((-9.28f * _e382))) * _e387) + _e390);
            let _e392 = a004_;
            let _e394 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e392) + _e394.zw);
            let _e397 = traced;
            let _e400 = traced[3u];
            let _e402 = (*base_2);
            let _e403 = (*metallic_1);
            let _e407 = ab[0u];
            let _e410 = ab[1u];
            let _e414 = (*ao_1);
            (*reflection_1) = (((_e397.xyz * _e400) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e402, vec3(_e403)) * _e407) + vec3(_e410))) * _e414);
        }
        let _e416 = ambient;
        let _e417 = (*ao_1);
        let _e419 = (*reflection_1);
        return ((_e416 * _e417) + _e419);
    }
    let _e424 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e424, 1f);
    let _e426 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e426));
    let _e429 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e429).x) / 6f);
    let _e437 = unnamed_1.bakedLight[3i][3u];
    if (_e437 > 0f) {
        let _e442 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e442;
        let _e443 = textureDimensions(environmentMapTexture, 0i);
        let _e446 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e443)) / vec2(_e446));
    }
    let _e449 = (*v_5);
    let _e451 = (*n_7);
    r_2 = reflect(-(_e449), _e451);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e456 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e456);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e458 = i_4;
        if (_e458 < 4i) {
            let _e460 = i_4;
            let _e461 = probes;
            let _e463 = rest;
            if ((_e460 >= _e461) || (_e463 <= 0f)) {
                break;
            }
            let _e466 = i_4;
            param_44 = _e466;
            let _e467 = world_1;
            param_45 = _e467;
            let _e468 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_44), (&param_45));
            let _e469 = rest;
            w = min(_e468, _e469);
            let _e471 = w;
            if (_e471 <= 0f) {
                continue;
            }
            let _e473 = w;
            let _e474 = i_4;
            let _e480 = unnamed_1.reflectionData[(5i + (2i * _e474))][3u];
            scale = (_e473 * _e480);
            let _e482 = scale;
            let _e483 = i_4;
            param_46 = _e483;
            let _e484 = world_1;
            param_47 = _e484;
            let _e485 = r_2;
            param_48 = _e485;
            let _e486 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
            param_49 = _e486;
            let _e487 = pitch_3;
            param_50 = _e487;
            let _e488 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_49), (&param_50));
            let _e489 = i_4;
            param_51 = _e488;
            param_52 = f32((_e489 + 1i));
            let _e492 = (*roughness_4);
            param_53 = _e492;
            let _e493 = grid_2;
            param_54 = _e493;
            let _e494 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_51), (&param_52), (&param_53), (&param_54));
            let _e496 = prefiltered;
            prefiltered = (_e496 + (_e494 * _e482));
            let _e498 = scale;
            let _e499 = (*n_7);
            param_55 = _e499;
            let _e500 = pitch_3;
            param_56 = _e500;
            let _e501 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_55), (&param_56));
            let _e502 = i_4;
            param_57 = _e501;
            param_58 = f32((_e502 + 1i));
            let _e505 = grid_2;
            param_59 = _e505;
            let _e506 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_57), (&param_58), (&param_59));
            let _e508 = irradianceOverPi;
            irradianceOverPi = (_e508 + (_e506 * _e498));
            let _e510 = w;
            let _e511 = rest;
            rest = (_e511 - _e510);
            continue;
        } else {
            break;
        }
        continuing {
            let _e513 = i_4;
            i_4 = (_e513 + 1i);
        }
    }
    let _e515 = rest;
    if (_e515 > 0f) {
        let _e517 = rest;
        let _e518 = intensity;
        let _e520 = r_2;
        param_60 = _e520;
        let _e521 = pitch_3;
        param_61 = _e521;
        let _e522 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_60), (&param_61));
        param_62 = _e522;
        param_63 = 0f;
        let _e523 = (*roughness_4);
        param_64 = _e523;
        let _e524 = grid_2;
        param_65 = _e524;
        let _e525 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_62), (&param_63), (&param_64), (&param_65));
        let _e527 = prefiltered;
        prefiltered = (_e527 + (_e525 * (_e517 * _e518)));
        let _e529 = rest;
        let _e530 = intensity;
        let _e532 = (*n_7);
        param_66 = _e532;
        let _e533 = pitch_3;
        param_67 = _e533;
        let _e534 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_66), (&param_67));
        param_68 = _e534;
        param_69 = 0f;
        let _e535 = grid_2;
        param_70 = _e535;
        let _e536 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_68), (&param_69), (&param_70));
        let _e538 = irradianceOverPi;
        irradianceOverPi = (_e538 + (_e536 * (_e529 * _e530)));
    }
    let _e541 = baked[3u];
    if (_e541 > 0f) {
        let _e543 = baked;
        let _e546 = irradianceOverPi;
        dark = min(1f, (dot(_e543.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e546, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e551 = dark;
        let _e553 = baked[3u];
        let _e555 = prefiltered;
        prefiltered = (_e555 * mix(1f, _e551, _e553));
        let _e557 = irradianceOverPi;
        let _e558 = baked;
        let _e561 = baked[3u];
        irradianceOverPi = mix(_e557, _e558.xyz, vec3(_e561));
    }
    let _e564 = prefiltered;
    let _e565 = traced;
    let _e568 = traced[3u];
    prefiltered = mix(_e564, _e565.xyz, vec3(_e568));
    let _e571 = (*n_7);
    let _e572 = (*v_5);
    let _e575 = (*roughness_4);
    param_71 = vec2<f32>(clamp(dot(_e571, _e572), 0f, 1f), _e575);
    let _e577 = pitch_3;
    param_72 = _e577;
    let _e578 = innerTile_u0028_vf2_u003b_f1_u003b((&param_71), (&param_72));
    lut = _e578;
    let _e579 = lut;
    let _e581 = grid_2;
    let _e583 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e579 + vec2<f32>(0f, 7f)) / _e581), 0f);
    ab_1 = _e583.xy;
    let _e585 = (*base_2);
    let _e586 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e585, vec3(_e586));
    let _e589 = f0_;
    let _e591 = ab_1[0u];
    let _e594 = ab_1[1u];
    f_1 = ((_e589 * _e591) + vec3(_e594));
    let _e597 = (*ao_1);
    let _e598 = prefiltered;
    let _e600 = f_1;
    (*reflection_1) = ((_e598 * _e597) * _e600);
    let _e602 = (*reflection_1);
    let _e603 = (*ao_1);
    let _e604 = irradianceOverPi;
    let _e606 = (*base_2);
    let _e608 = (*metallic_1);
    let _e611 = f_1;
    return (_e602 + ((((_e604 * _e603) * _e606) * (1f - _e608)) * (vec3(1f) - _e611)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_4: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_10: i32;
    var param_75: vec3<f32>;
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
    var phi_2772_: bool;
    var phi_2783_: bool;

    let _e302 = textureDimensions(localShadowMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e302));
    let _e305 = size_4;
    tile_1 = (_e305 / vec2<f32>(6f, 4f));
    let _e307 = (*distanceToLight);
    let _e310 = tile_1[0u];
    footprint = ((2f * _e307) / _e310);
    let _e312 = (*spot);
    if _e312 {
        let _e313 = (*outerCos);
        let _e314 = (*outerCos);
        let _e319 = (*outerCos);
        let _e323 = footprint;
        footprint = (_e323 * min(1f, (sqrt(max(0f, (1f - (_e313 * _e314)))) / max(0.001f, _e319))));
    }
    let _e325 = surfaceNormal_1;
    param_73 = _e325;
    param_74 = vec3<f32>(0f, 1f, 0f);
    let _e326 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
    normal = _e326;
    let _e327 = normal;
    let _e328 = (*l);
    nl = dot(_e327, _e328);
    let _e330 = nl;
    if (_e330 < 0f) {
        let _e332 = normal;
        normal = -(_e332);
    }
    let _e334 = world_1;
    let _e335 = footprint;
    let _e336 = normal;
    let _e337 = nl;
    let _e338 = nl;
    let _e344 = (*l);
    receiver = (_e334 + (((_e336 * sqrt(max(0f, (1f - (_e337 * _e338))))) + (_e344 * 0.125f)) * _e335));
    let _e349 = (*spot);
    if _e349 {
        local_10 = 0i;
    } else {
        let _e350 = receiver;
        let _e351 = (*position);
        param_75 = (_e350 - _e351);
        let _e353 = pointFace_u0028_vf3_u003b((&param_75));
        local_10 = _e353;
    }
    let _e354 = local_10;
    face_3 = _e354;
    let _e355 = (*slot);
    let _e357 = face_3;
    let _e361 = unnamed_1.localMatrices[((6i * _e355) + _e357)];
    let _e362 = receiver;
    clip_3 = (_e361 * vec4<f32>(_e362.x, _e362.y, _e362.z, 1f));
    let _e369 = clip_3[3u];
    if (_e369 <= 0f) {
        return 1f;
    }
    let _e371 = clip_3;
    let _e374 = clip_3[3u];
    p_4 = (_e371.xyz / vec3(_e374));
    let _e378 = p_4[2u];
    let _e379 = (_e378 < 0f);
    phi_2772_ = _e379;
    if !(_e379) {
        let _e382 = p_4[2u];
        phi_2772_ = (_e382 > 1f);
    }
    let _e385 = phi_2772_;
    phi_2783_ = _e385;
    if !(_e385) {
        let _e387 = p_4;
        phi_2783_ = any((abs(_e387.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e393 = phi_2783_;
    if _e393 {
        return 1f;
    }
    let _e394 = p_4;
    uv_5 = ((_e394.xy * 0.5f) + vec2(0.5f));
    let _e400 = uv_5[1u];
    uv_5[1u] = (1f - _e400);
    let _e403 = uv_5;
    let _e404 = tile_1;
    texel = ((_e403 * _e404) - vec2(0.5f));
    let _e408 = texel;
    first = (floor(_e408) + vec2(0.5f));
    let _e412 = tile_1;
    let _e413 = face_3;
    let _e415 = (*slot);
    origin = (_e412 * vec2<f32>(f32(_e413), f32(_e415)));
    let _e419 = origin;
    let _e420 = first;
    let _e421 = tile_1;
    let _e426 = size_4;
    lo_3 = ((_e419 + clamp(_e420, vec2<f32>(0.5f, 0.5f), (_e421 - vec2(0.5f)))) / _e426);
    let _e428 = origin;
    let _e429 = first;
    let _e432 = tile_1;
    let _e437 = size_4;
    hi_3 = ((_e428 + clamp((_e429 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e432 - vec2(0.5f)))) / _e437);
    let _e439 = texel;
    f_2 = fract(_e439);
    let _e442 = p_4[2u];
    z = (_e442 - 0.0000005f);
    let _e444 = z;
    let _e445 = lo_3;
    let _e446 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e445, 0f);
    a_2 = step(_e444, _e446.x);
    let _e449 = z;
    let _e451 = hi_3[0u];
    let _e453 = lo_3[1u];
    let _e455 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e451, _e453), 0f);
    b = step(_e449, _e455.x);
    let _e458 = z;
    let _e460 = lo_3[0u];
    let _e462 = hi_3[1u];
    let _e464 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e460, _e462), 0f);
    c_7 = step(_e458, _e464.x);
    let _e467 = z;
    let _e468 = hi_3;
    let _e469 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e468, 0f);
    d_6 = step(_e467, _e469.x);
    let _e472 = a_2;
    let _e473 = b;
    let _e475 = f_2[0u];
    let _e477 = c_7;
    let _e478 = d_6;
    let _e480 = f_2[0u];
    let _e483 = f_2[1u];
    return mix(mix(_e472, _e473, _e475), mix(_e477, _e478, _e480), _e483);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e272 = (*index_1);
    let _e274 = (*index_1);
    let _e278 = textureLoad(localLightDataTexture, vec2<i32>((_e272 & 255i), (_e274 >> u32(8i))), 0i);
    return _e278;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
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
    param_76 = (_e295 + _e296);
    let _e298 = (*n_8);
    param_77 = _e298;
    let _e299 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_76), (&param_77));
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
        let _e363 = (*highlight);
        let _e364 = distribution;
        let _e366 = smith;
        local_11 = ((_e363 * _e364) * (0.5f / _e366));
    } else {
        local_11 = 0f;
    }
    let _e369 = local_11;
    specular = _e369;
    let _e370 = vh;
    schlick = pow((1f - _e370), 5f);
    let _e373 = (*base_3);
    let _e376 = specular;
    let _e378 = schlick;
    dielectric = mix((_e373 / vec3(3.1415927f)), vec3(_e376), vec3((0.04f + (0.96f * _e378))));
    let _e383 = (*base_3);
    let _e384 = schlick;
    let _e387 = specular;
    metal = (mix(_e383, vec3<f32>(1f, 1f, 1f), vec3(_e384)) * _e387);
    let _e389 = nl_1;
    let _e391 = dielectric;
    let _e392 = metal;
    let _e393 = (*metallic_2);
    return (mix(_e391, _e392, vec3(_e393)) * (3.1415927f * _e389));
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
    var phi_1428_: bool;
    var phi_1474_: bool;
    var phi_1606_: bool;
    var phi_1613_: bool;

    let _e304 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e304;
    let _e305 = reach_2;
    let _e307 = (NO_CONTACT_SHADOWS || (_e305 <= 0f));
    phi_1428_ = _e307;
    if !(_e307) {
        let _e309 = (*n_9);
        let _e310 = (*l_2);
        phi_1428_ = (dot(_e309, _e310) <= 0f);
    }
    let _e314 = phi_1428_;
    if _e314 {
        return 1f;
    }
    let _e315 = textureDimensions(sceneDepthTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e315));
    let _e319 = unnamed_1.cameraViewProjection;
    let _e320 = (*p_5);
    origin_1 = (_e319 * vec4<f32>(_e320.x, _e320.y, _e320.z, 1f));
    let _e327 = unnamed_1.cameraViewProjection;
    let _e328 = (*l_2);
    let _e329 = reach_2;
    let _e330 = (_e328 * _e329);
    delta = (_e327 * vec4<f32>(_e330.x, _e330.y, _e330.z, 0f));
    let _e336 = origin_1;
    let _e337 = delta;
    end = (_e336 + _e337);
    let _e340 = origin_1[3u];
    let _e341 = (_e340 <= 0f);
    phi_1474_ = _e341;
    if !(_e341) {
        let _e344 = end[3u];
        phi_1474_ = (_e344 <= 0f);
    }
    let _e347 = phi_1474_;
    if _e347 {
        return 1f;
    }
    let _e348 = origin_1;
    let _e351 = origin_1[3u];
    screen = (_e348.xy / vec2(_e351));
    let _e354 = end;
    let _e357 = end[3u];
    let _e360 = screen;
    let _e362 = size_5;
    pixels = length((((_e354.xy / vec2(_e357)) - _e360) * (_e362 * 0.5f)));
    let _e366 = pixels;
    if (_e366 <= 1f) {
        return 1f;
    }
    let _e368 = pixels;
    weight_1 = smoothstep(1f, 4f, _e368);
    let _e370 = (*dpdx_);
    let _e371 = (*dpdy_);
    plane = cross(_e370, _e371);
    let _e373 = plane;
    let _e374 = plane;
    area = dot(_e373, _e374);
    let _e376 = area;
    if (_e376 > 0.00000000000000000001f) {
        let _e378 = plane;
        let _e379 = area;
        local_12 = (_e378 * inverseSqrt(_e379));
    } else {
        let _e382 = (*n_9);
        local_12 = _e382;
    }
    let _e383 = local_12;
    plane = _e383;
    let _e384 = plane;
    let _e385 = (*l_2);
    if (dot(_e384, _e385) < 0f) {
        let _e388 = plane;
        plane = -(_e388);
    }
    let _e390 = reach_2;
    let _e392 = (*dpdx_);
    let _e394 = (*dpdy_);
    clearance = max((0.01f * _e390), (0.1f * min(length(_e392), length(_e394))));
    let _e399 = origin_1;
    let _e401 = unnamed_1.cameraViewProjection;
    let _e402 = plane;
    let _e403 = reach_2;
    let _e405 = (_e402 * (0.02f * _e403));
    start_1 = (_e399 + (_e401 * vec4<f32>(_e405.x, _e405.y, _e405.z, 0f)));
    k_2 = 1i;
    loop {
        let _e412 = k_2;
        if (_e412 <= 8i) {
            let _e414 = k_2;
            t_2 = (f32(_e414) / 8f);
            let _e417 = start_1;
            let _e418 = delta;
            let _e419 = t_2;
            clip_4 = (_e417 + (_e418 * _e419));
            let _e423 = clip_4[3u];
            if (_e423 <= 0f) {
                break;
            }
            let _e425 = clip_4;
            let _e428 = clip_4[3u];
            ndc_5 = (_e425.xyz / vec3(_e428));
            let _e431 = ndc_5;
            let _e435 = any((abs(_e431.xy) > vec2<f32>(1f, 1f)));
            phi_1606_ = _e435;
            if !(_e435) {
                let _e438 = ndc_5[2u];
                phi_1606_ = (_e438 < 0f);
            }
            let _e441 = phi_1606_;
            phi_1613_ = _e441;
            if !(_e441) {
                let _e444 = ndc_5[2u];
                phi_1613_ = (_e444 > 1f);
            }
            let _e447 = phi_1613_;
            if _e447 {
                break;
            }
            let _e448 = ndc_5;
            let _e453 = size_5;
            let _e455 = size_5;
            let _e462 = size_5;
            uv_6 = ((floor(clamp((((_e448.xy * 0.5f) + vec2(0.5f)) * _e453), vec2<f32>(0f, 0f), (_e455 - vec2(1f)))) + vec2(0.5f)) / _e462);
            let _e464 = uv_6;
            center_1 = ((_e464 * 2f) - vec2(1f));
            let _e469 = uv_6[1u];
            uv_6[1u] = (1f - _e469);
            let _e472 = uv_6;
            let _e473 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e472, 0f);
            d_7 = _e473.x;
            let _e475 = d_7;
            let _e477 = ndc_5[2u];
            if (_e475 >= _e477) {
                continue;
            }
            let _e479 = uv_6;
            let _e480 = size_5;
            let _e482 = gl_FragCoord_1;
            offset = ((_e479 * _e480) - _e482.xy);
            let _e486 = gl_FragCoord_1[2u];
            let _e487 = (*depthSlope);
            let _e488 = offset;
            expected = (_e486 + dot(_e487, _e488));
            let _e491 = d_7;
            let _e492 = expected;
            let _e496 = offset[0u];
            let _e500 = offset[1u];
            if (abs((_e491 - _e492)) <= (0.0000004f * ((1f + abs(_e496)) + abs(_e500)))) {
                continue;
            }
            let _e506 = unnamed_1.cameraInverse;
            let _e507 = center_1;
            let _e508 = d_7;
            hit_2 = (_e506 * vec4<f32>(_e507.x, _e507.y, _e508, 1f));
            let _e514 = hit_2[3u];
            let _e515 = hit_2;
            let _e518 = (_e515.xyz / vec3(_e514));
            hit_2[0u] = _e518.x;
            hit_2[1u] = _e518.y;
            hit_2[2u] = _e518.z;
            let _e525 = hit_2;
            let _e527 = (*p_5);
            let _e529 = plane;
            let _e531 = clearance;
            if (dot((_e525.xyz - _e527), _e529) <= _e531) {
                continue;
            }
            let _e533 = (*p_5);
            let _e534 = plane;
            let _e536 = (*l_2);
            let _e537 = t_2;
            let _e540 = reach_2;
            q_3 = (_e533 + (((_e534 * 0.02f) + (_e536 * _e537)) * _e540));
            let _e544 = unnamed.camera;
            let _e546 = q_3;
            let _e549 = unnamed.camera;
            let _e551 = hit_2;
            gap_2 = (distance(_e544.xyz, _e546) - distance(_e549.xyz, _e551.xyz));
            let _e555 = gap_2;
            let _e556 = reach_2;
            let _e559 = gap_2;
            let _e560 = reach_2;
            if ((_e555 > (0.01f * _e556)) && (_e559 < _e560)) {
                let _e563 = k_2;
                let _e567 = weight_1;
                return mix(1f, (f32((_e563 - 1i)) / 8f), _e567);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e569 = k_2;
            k_2 = (_e569 + 1i);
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

    let _e331 = (*i_5);
    let _e334 = unnamed_1.cascadeTexels[_e331];
    texel_1 = _e334;
    let _e337 = unnamed_1.cascadeView[3u];
    count_2 = _e337;
    let _e338 = textureDimensions(shadowMapTexture, 0i);
    size_6 = f32(vec2<i32>(_e338).y);
    let _e344 = unnamed_1.cascadeSettings[1u];
    let _e345 = texel_1;
    let _e346 = size_6;
    let _e349 = size_6;
    radius = max((_e344 / (_e345 * _e346)), (1.5f / _e349));
    let _e352 = (*i_5);
    let _e355 = unnamed_1.cascadeMatrices[_e352];
    m = _e355;
    let _e356 = m;
    let _e357 = (*p_6);
    let _e358 = (*n_10);
    let _e359 = texel_1;
    let _e362 = (_e357 + (_e358 * (1.4f * _e359)));
    c_8 = (_e356 * vec4<f32>(_e362.x, _e362.y, _e362.z, 1f));
    let _e368 = m;
    let _e369 = (*dpdx_1);
    ex = (_e368 * vec4<f32>(_e369.x, _e369.y, _e369.z, 0f)).xyz;
    let _e376 = m;
    let _e377 = (*dpdy_1);
    ey = (_e376 * vec4<f32>(_e377.x, _e377.y, _e377.z, 0f)).xyz;
    let _e384 = ex;
    ux = (_e384.xy * 0.5f);
    let _e387 = ey;
    uy = (_e387.xy * 0.5f);
    let _e390 = c_8;
    uv_7 = ((_e390.xy * 0.5f) + vec2(0.5f));
    let _e396 = uv_7[1u];
    uv_7[1u] = (1f - _e396);
    let _e400 = ux[1u];
    ux[1u] = -(_e400);
    let _e404 = uy[1u];
    uy[1u] = -(_e404);
    let _e408 = ux[0u];
    let _e410 = uy[1u];
    let _e413 = ux[1u];
    let _e415 = uy[0u];
    det = ((_e408 * _e410) - (_e413 * _e415));
    let _e418 = det;
    if (abs(_e418) > 0.00000000000001f) {
        let _e422 = ex[2u];
        let _e424 = uy[1u];
        let _e427 = ey[2u];
        let _e429 = ux[1u];
        let _e433 = ey[2u];
        let _e435 = ux[0u];
        let _e438 = ex[2u];
        let _e440 = uy[0u];
        let _e444 = det;
        local_13 = (vec2<f32>(((_e422 * _e424) - (_e427 * _e429)), ((_e433 * _e435) - (_e438 * _e440))) / vec2(_e444));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e447 = local_13;
    slope = _e447;
    let _e448 = radius;
    let _e450 = texel_1;
    let _e452 = size_6;
    let _e454 = (*i_5);
    let _e457 = unnamed_1.cascadeDepths[_e454];
    limit_2 = ((((4f * _e448) * _e450) * _e452) / _e457);
    let _e460 = c_8[2u];
    let _e461 = texel_1;
    let _e463 = (*i_5);
    let _e466 = unnamed_1.cascadeDepths[_e463];
    let _e469 = slope;
    let _e471 = size_6;
    let _e473 = limit_2;
    z_1 = ((_e460 - ((0.6f * _e461) / _e466)) - min((length(_e469) / _e471), _e473));
    let _e476 = size_6;
    lo_4 = vec2((0.5f / _e476));
    let _e479 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e479);
    v_7 = 0f;
    let _e481 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e481);
    let _e483 = uv_7;
    let _e484 = offset_1;
    let _e486 = lo_4;
    let _e487 = hi_4;
    q_4 = clamp((_e483 + _e484), _e486, _e487);
    let _e489 = z_1;
    let _e490 = slope;
    let _e491 = offset_1;
    let _e493 = limit_2;
    let _e495 = limit_2;
    plane_1 = (_e489 + clamp(dot(_e490, _e491), -(_e493), _e495));
    let _e498 = plane_1;
    let _e499 = (*i_5);
    let _e502 = q_4[0u];
    let _e504 = count_2;
    let _e507 = q_4[1u];
    let _e509 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e499) + _e502) / _e504), _e507), 0f);
    let _e512 = v_7;
    v_7 = (_e512 + step(_e498, _e509.x));
    let _e514 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e514);
    let _e516 = uv_7;
    let _e517 = offset_2;
    let _e519 = lo_4;
    let _e520 = hi_4;
    q_5 = clamp((_e516 + _e517), _e519, _e520);
    let _e522 = z_1;
    let _e523 = slope;
    let _e524 = offset_2;
    let _e526 = limit_2;
    let _e528 = limit_2;
    plane_2 = (_e522 + clamp(dot(_e523, _e524), -(_e526), _e528));
    let _e531 = plane_2;
    let _e532 = (*i_5);
    let _e535 = q_5[0u];
    let _e537 = count_2;
    let _e540 = q_5[1u];
    let _e542 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e532) + _e535) / _e537), _e540), 0f);
    let _e545 = v_7;
    v_7 = (_e545 + step(_e531, _e542.x));
    let _e547 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e547);
    let _e549 = uv_7;
    let _e550 = offset_3;
    let _e552 = lo_4;
    let _e553 = hi_4;
    q_6 = clamp((_e549 + _e550), _e552, _e553);
    let _e555 = z_1;
    let _e556 = slope;
    let _e557 = offset_3;
    let _e559 = limit_2;
    let _e561 = limit_2;
    plane_3 = (_e555 + clamp(dot(_e556, _e557), -(_e559), _e561));
    let _e564 = plane_3;
    let _e565 = (*i_5);
    let _e568 = q_6[0u];
    let _e570 = count_2;
    let _e573 = q_6[1u];
    let _e575 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e565) + _e568) / _e570), _e573), 0f);
    let _e578 = v_7;
    v_7 = (_e578 + step(_e564, _e575.x));
    let _e580 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e580);
    let _e582 = uv_7;
    let _e583 = offset_4;
    let _e585 = lo_4;
    let _e586 = hi_4;
    q_7 = clamp((_e582 + _e583), _e585, _e586);
    let _e588 = z_1;
    let _e589 = slope;
    let _e590 = offset_4;
    let _e592 = limit_2;
    let _e594 = limit_2;
    plane_4 = (_e588 + clamp(dot(_e589, _e590), -(_e592), _e594));
    let _e597 = plane_4;
    let _e598 = (*i_5);
    let _e601 = q_7[0u];
    let _e603 = count_2;
    let _e606 = q_7[1u];
    let _e608 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e598) + _e601) / _e603), _e606), 0f);
    let _e611 = v_7;
    v_7 = (_e611 + step(_e597, _e608.x));
    let _e613 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e613);
    let _e615 = uv_7;
    let _e616 = offset_5;
    let _e618 = lo_4;
    let _e619 = hi_4;
    q_8 = clamp((_e615 + _e616), _e618, _e619);
    let _e621 = z_1;
    let _e622 = slope;
    let _e623 = offset_5;
    let _e625 = limit_2;
    let _e627 = limit_2;
    plane_5 = (_e621 + clamp(dot(_e622, _e623), -(_e625), _e627));
    let _e630 = plane_5;
    let _e631 = (*i_5);
    let _e634 = q_8[0u];
    let _e636 = count_2;
    let _e639 = q_8[1u];
    let _e641 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e631) + _e634) / _e636), _e639), 0f);
    let _e644 = v_7;
    v_7 = (_e644 + step(_e630, _e641.x));
    let _e646 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e646);
    let _e648 = uv_7;
    let _e649 = offset_6;
    let _e651 = lo_4;
    let _e652 = hi_4;
    q_9 = clamp((_e648 + _e649), _e651, _e652);
    let _e654 = z_1;
    let _e655 = slope;
    let _e656 = offset_6;
    let _e658 = limit_2;
    let _e660 = limit_2;
    plane_6 = (_e654 + clamp(dot(_e655, _e656), -(_e658), _e660));
    let _e663 = plane_6;
    let _e664 = (*i_5);
    let _e667 = q_9[0u];
    let _e669 = count_2;
    let _e672 = q_9[1u];
    let _e674 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e664) + _e667) / _e669), _e672), 0f);
    let _e677 = v_7;
    v_7 = (_e677 + step(_e663, _e674.x));
    let _e679 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e679);
    let _e681 = uv_7;
    let _e682 = offset_7;
    let _e684 = lo_4;
    let _e685 = hi_4;
    q_10 = clamp((_e681 + _e682), _e684, _e685);
    let _e687 = z_1;
    let _e688 = slope;
    let _e689 = offset_7;
    let _e691 = limit_2;
    let _e693 = limit_2;
    plane_7 = (_e687 + clamp(dot(_e688, _e689), -(_e691), _e693));
    let _e696 = plane_7;
    let _e697 = (*i_5);
    let _e700 = q_10[0u];
    let _e702 = count_2;
    let _e705 = q_10[1u];
    let _e707 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e697) + _e700) / _e702), _e705), 0f);
    let _e710 = v_7;
    v_7 = (_e710 + step(_e696, _e707.x));
    let _e712 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e712);
    let _e714 = uv_7;
    let _e715 = offset_8;
    let _e717 = lo_4;
    let _e718 = hi_4;
    q_11 = clamp((_e714 + _e715), _e717, _e718);
    let _e720 = z_1;
    let _e721 = slope;
    let _e722 = offset_8;
    let _e724 = limit_2;
    let _e726 = limit_2;
    plane_8 = (_e720 + clamp(dot(_e721, _e722), -(_e724), _e726));
    let _e729 = plane_8;
    let _e730 = (*i_5);
    let _e733 = q_11[0u];
    let _e735 = count_2;
    let _e738 = q_11[1u];
    let _e740 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e730) + _e733) / _e735), _e738), 0f);
    let _e743 = v_7;
    v_7 = (_e743 + step(_e729, _e740.x));
    let _e745 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e745);
    let _e747 = uv_7;
    let _e748 = offset_9;
    let _e750 = lo_4;
    let _e751 = hi_4;
    q_12 = clamp((_e747 + _e748), _e750, _e751);
    let _e753 = z_1;
    let _e754 = slope;
    let _e755 = offset_9;
    let _e757 = limit_2;
    let _e759 = limit_2;
    plane_9 = (_e753 + clamp(dot(_e754, _e755), -(_e757), _e759));
    let _e762 = plane_9;
    let _e763 = (*i_5);
    let _e766 = q_12[0u];
    let _e768 = count_2;
    let _e771 = q_12[1u];
    let _e773 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e763) + _e766) / _e768), _e771), 0f);
    let _e776 = v_7;
    v_7 = (_e776 + step(_e762, _e773.x));
    let _e778 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e778);
    let _e780 = uv_7;
    let _e781 = offset_10;
    let _e783 = lo_4;
    let _e784 = hi_4;
    q_13 = clamp((_e780 + _e781), _e783, _e784);
    let _e786 = z_1;
    let _e787 = slope;
    let _e788 = offset_10;
    let _e790 = limit_2;
    let _e792 = limit_2;
    plane_10 = (_e786 + clamp(dot(_e787, _e788), -(_e790), _e792));
    let _e795 = plane_10;
    let _e796 = (*i_5);
    let _e799 = q_13[0u];
    let _e801 = count_2;
    let _e804 = q_13[1u];
    let _e806 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e796) + _e799) / _e801), _e804), 0f);
    let _e809 = v_7;
    v_7 = (_e809 + step(_e795, _e806.x));
    let _e811 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e811);
    let _e813 = uv_7;
    let _e814 = offset_11;
    let _e816 = lo_4;
    let _e817 = hi_4;
    q_14 = clamp((_e813 + _e814), _e816, _e817);
    let _e819 = z_1;
    let _e820 = slope;
    let _e821 = offset_11;
    let _e823 = limit_2;
    let _e825 = limit_2;
    plane_11 = (_e819 + clamp(dot(_e820, _e821), -(_e823), _e825));
    let _e828 = plane_11;
    let _e829 = (*i_5);
    let _e832 = q_14[0u];
    let _e834 = count_2;
    let _e837 = q_14[1u];
    let _e839 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e829) + _e832) / _e834), _e837), 0f);
    let _e842 = v_7;
    v_7 = (_e842 + step(_e828, _e839.x));
    let _e844 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e844);
    let _e846 = uv_7;
    let _e847 = offset_12;
    let _e849 = lo_4;
    let _e850 = hi_4;
    q_15 = clamp((_e846 + _e847), _e849, _e850);
    let _e852 = z_1;
    let _e853 = slope;
    let _e854 = offset_12;
    let _e856 = limit_2;
    let _e858 = limit_2;
    plane_12 = (_e852 + clamp(dot(_e853, _e854), -(_e856), _e858));
    let _e861 = plane_12;
    let _e862 = (*i_5);
    let _e865 = q_15[0u];
    let _e867 = count_2;
    let _e870 = q_15[1u];
    let _e872 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e862) + _e865) / _e867), _e870), 0f);
    let _e875 = v_7;
    v_7 = (_e875 + step(_e861, _e872.x));
    let _e877 = v_7;
    return (_e877 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_11: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_8: f32;
    var param_78: i32;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var band: f32;
    var f_4: f32;
    var local_14: f32;
    var local_15: f32;
    var param_83: i32;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;

    let _e295 = (*p_7);
    let _e297 = unnamed.camera;
    let _e301 = unnamed_1.cascadeView;
    depth = dot((_e295 - _e297.xyz), _e301.xyz);
    let _e306 = unnamed_1.cascadeView[3u];
    count_3 = i32(_e306);
    let _e310 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e310;
    i_6 = 0i;
    loop {
        let _e311 = i_6;
        if (_e311 < 4i) {
            let _e313 = i_6;
            let _e314 = count_3;
            if (_e313 >= _e314) {
                break;
            }
            let _e316 = i_6;
            let _e319 = unnamed_1.cascadeSplits[_e316];
            split = _e319;
            let _e320 = depth;
            let _e321 = split;
            if (_e320 <= _e321) {
                let _e323 = i_6;
                param_78 = _e323;
                let _e324 = (*p_7);
                param_79 = _e324;
                let _e325 = (*n_11);
                param_80 = _e325;
                let _e326 = (*dpdx_2);
                param_81 = _e326;
                let _e327 = (*dpdy_2);
                param_82 = _e327;
                let _e328 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_78), (&param_79), (&param_80), (&param_81), (&param_82));
                v_8 = _e328;
                let _e329 = split;
                let _e330 = previous_1;
                let _e334 = unnamed_1.cascadeSettings[0u];
                band = ((_e329 - _e330) * _e334);
                let _e336 = band;
                if (_e336 > 0f) {
                    let _e338 = split;
                    let _e339 = band;
                    let _e341 = split;
                    let _e342 = depth;
                    local_14 = smoothstep((_e338 - _e339), _e341, _e342);
                } else {
                    local_14 = 0f;
                }
                let _e344 = local_14;
                f_4 = _e344;
                let _e345 = f_4;
                if (_e345 > 0f) {
                    let _e347 = v_8;
                    let _e348 = i_6;
                    let _e350 = count_3;
                    if ((_e348 + 1i) < _e350) {
                        let _e352 = i_6;
                        param_83 = (_e352 + 1i);
                        let _e354 = (*p_7);
                        param_84 = _e354;
                        let _e355 = (*n_11);
                        param_85 = _e355;
                        let _e356 = (*dpdx_2);
                        param_86 = _e356;
                        let _e357 = (*dpdy_2);
                        param_87 = _e357;
                        let _e358 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_83), (&param_84), (&param_85), (&param_86), (&param_87));
                        local_15 = _e358;
                    } else {
                        local_15 = 1f;
                    }
                    let _e359 = local_15;
                    let _e360 = f_4;
                    v_8 = mix(_e347, _e359, _e360);
                }
                let _e362 = v_8;
                return _e362;
            }
            let _e363 = split;
            previous_1 = _e363;
            continue;
        } else {
            break;
        }
        continuing {
            let _e364 = i_6;
            i_6 = (_e364 + 1i);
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
    var phi_492_: bool;
    var phi_499_: bool;

    let _e279 = (*p_8);
    let _e281 = (*p_8);
    edge_2 = min(_e279.xy, (vec2(1f) - _e281.xy));
    let _e287 = edge_2[0u];
    let _e289 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e287, _e289));
    let _e292 = fade;
    let _e293 = (_e292 == 0f);
    phi_492_ = _e293;
    if !(_e293) {
        let _e296 = (*p_8)[2u];
        phi_492_ = (_e296 < 0f);
    }
    let _e299 = phi_492_;
    phi_499_ = _e299;
    if !(_e299) {
        let _e302 = (*p_8)[2u];
        phi_499_ = (_e302 > 1f);
    }
    let _e305 = phi_499_;
    if _e305 {
        return 1f;
    }
    let _e306 = textureDimensions(shadowMapTexture, 0i);
    d_8 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e306)));
    let _e312 = (*p_8)[2u];
    z_2 = (_e312 - 0.00024f);
    let _e314 = z_2;
    let _e315 = (*p_8);
    let _e317 = textureSample(shadowMapTexture, shadowMapSampler, _e315.xy);
    v_9 = step(_e314, _e317.x);
    let _e320 = d_8;
    a_3 = (_e320 * vec2<f32>(0.53f, 1.23f));
    let _e322 = d_8;
    b_1 = (_e322 * vec2<f32>(1.23f, -0.53f));
    let _e324 = z_2;
    let _e325 = (*p_8);
    let _e327 = a_3;
    let _e329 = textureSample(shadowMapTexture, shadowMapSampler, (_e325.xy + _e327));
    let _e332 = z_2;
    let _e333 = (*p_8);
    let _e335 = a_3;
    let _e337 = textureSample(shadowMapTexture, shadowMapSampler, (_e333.xy - _e335));
    let _e341 = v_9;
    v_9 = (_e341 + (step(_e324, _e329.x) + step(_e332, _e337.x)));
    let _e343 = z_2;
    let _e344 = (*p_8);
    let _e346 = b_1;
    let _e348 = textureSample(shadowMapTexture, shadowMapSampler, (_e344.xy + _e346));
    let _e351 = z_2;
    let _e352 = (*p_8);
    let _e354 = b_1;
    let _e356 = textureSample(shadowMapTexture, shadowMapSampler, (_e352.xy - _e354));
    let _e360 = v_9;
    v_9 = (_e360 + (step(_e343, _e348.x) + step(_e351, _e356.x)));
    let _e362 = v_9;
    let _e364 = fade;
    return mix(1f, (_e362 * 0.2f), _e364);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e273 = (*p_9);
    a_4 = fract((_e273.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e277 = a_4;
    let _e278 = a_4;
    let _e283 = a_4;
    a_4 = (_e283 + vec3(dot(_e277, (_e278.yzx + vec3(33.33f)))));
    let _e287 = a_4[0u];
    let _e289 = a_4[1u];
    let _e292 = a_4[2u];
    return fract(((_e287 + _e289) * _e292));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_5: vec2<f32>;
    var param_88: vec2<f32>;
    var param_89: vec2<f32>;
    var param_90: vec2<f32>;
    var param_91: vec2<f32>;

    let _e278 = (*p_10);
    q_16 = floor(_e278);
    let _e280 = (*p_10);
    f_5 = fract(_e280);
    let _e282 = f_5;
    let _e283 = f_5;
    let _e285 = f_5;
    f_5 = ((_e282 * _e283) * (vec2(3f) - (_e285 * 2f)));
    let _e290 = q_16;
    param_88 = _e290;
    let _e291 = hash21_u0028_vf2_u003b((&param_88));
    let _e292 = q_16;
    param_89 = (_e292 + vec2<f32>(1f, 0f));
    let _e294 = hash21_u0028_vf2_u003b((&param_89));
    let _e296 = f_5[0u];
    let _e298 = q_16;
    param_90 = (_e298 + vec2<f32>(0f, 1f));
    let _e300 = hash21_u0028_vf2_u003b((&param_90));
    let _e301 = q_16;
    param_91 = (_e301 + vec2<f32>(1f, 1f));
    let _e303 = hash21_u0028_vf2_u003b((&param_91));
    let _e305 = f_5[0u];
    let _e308 = f_5[1u];
    return mix(mix(_e291, _e294, _e296), mix(_e300, _e303, _e305), _e308);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_12: f32;
    var param_92: vec2<f32>;
    var param_93: vec2<f32>;
    var param_94: vec2<f32>;

    let _e280 = (*xz);
    let _e281 = (*motion);
    let _e283 = (*time);
    let _e287 = (*motion)[2u];
    p_11 = ((_e280 - (_e281.xy * _e283)) / vec2(_e287));
    let _e290 = p_11;
    param_92 = _e290;
    let _e291 = noise2_u0028_vf2_u003b((&param_92));
    let _e293 = p_11;
    param_93 = ((_e293 * 2.03f) + vec2(7.1f));
    let _e297 = noise2_u0028_vf2_u003b((&param_93));
    let _e300 = p_11;
    param_94 = ((_e300 * 4.11f) + vec2(2.3f));
    let _e304 = noise2_u0028_vf2_u003b((&param_94));
    n_12 = (((0.5f * _e291) + (0.3f * _e297)) + (0.2f * _e304));
    let _e308 = (*layer_2)[2u];
    let _e312 = (*layer_2)[2u];
    let _e315 = n_12;
    return smoothstep(((1f - _e308) - 0.12f), ((1f - _e312) + 0.12f), _e315);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_95: vec2<f32>;
    var param_96: f32;
    var param_97: vec4<f32>;
    var param_98: vec4<f32>;
    var phi_1913_: bool;
    var phi_1920_: bool;
    var phi_1927_: bool;

    phi_1913_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e284 = (*layer_3)[1u];
        phi_1913_ = (_e284 <= 0f);
    }
    let _e287 = phi_1913_;
    phi_1920_ = _e287;
    if !(_e287) {
        let _e290 = (*motion_1)[3u];
        phi_1920_ = (_e290 <= 0f);
    }
    let _e293 = phi_1920_;
    phi_1927_ = _e293;
    if !(_e293) {
        let _e296 = (*l_3)[1u];
        phi_1927_ = (_e296 <= 0.01f);
    }
    let _e299 = phi_1927_;
    if _e299 {
        return 1f;
    }
    let _e301 = (*layer_3)[0u];
    let _e303 = (*layer_3)[1u];
    let _e307 = (*p_12)[1u];
    let _e310 = (*l_3)[1u];
    t_3 = (((_e301 + (0.5f * _e303)) - _e307) / _e310);
    let _e312 = t_3;
    if (_e312 <= 0f) {
        return 1f;
    }
    let _e314 = (*p_12);
    let _e316 = (*l_3);
    let _e318 = t_3;
    param_95 = (_e314.xz + (_e316.xz * _e318));
    let _e321 = (*time_1);
    param_96 = _e321;
    let _e322 = (*layer_3);
    param_97 = _e322;
    let _e323 = (*motion_1);
    param_98 = _e323;
    let _e324 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_95), (&param_96), (&param_97), (&param_98));
    let _e326 = (*layer_3)[3u];
    let _e329 = (*layer_3)[1u];
    let _e333 = (*l_3)[1u];
    depth_1 = ((((_e324 * _e326) * _e329) * 0.6f) / _e333);
    let _e335 = depth_1;
    let _e339 = (*motion_1)[3u];
    return mix(1f, exp(-(_e335)), _e339);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_13: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
    var l_4: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: vec3<f32>;
    var clouds: f32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: f32;
    var param_104: vec4<f32>;
    var param_105: vec4<f32>;
    var param_106: vec3<f32>;
    var b_2: vec3<f32>;
    var local_16: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: vec2<f32>;
    var phi_2033_: bool;

    let _e298 = unnamed.sun;
    param_99 = _e298.xyz;
    param_100 = vec3<f32>(0f, 0f, 0f);
    let _e300 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_99), (&param_100));
    l_4 = _e300;
    let _e301 = world_1;
    param_101 = _e301;
    let _e302 = l_4;
    param_102 = _e302;
    let _e305 = unnamed.camera[3u];
    param_103 = _e305;
    let _e307 = unnamed_1.cloudLayer;
    param_104 = _e307;
    let _e309 = unnamed_1.cloudMotion;
    param_105 = _e309;
    let _e310 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105));
    clouds = _e310;
    phi_2033_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e314 = unnamed_1.cascadeView[3u];
        phi_2033_ = (_e314 < 0.5f);
    }
    let _e317 = phi_2033_;
    if _e317 {
        let _e318 = shadowCoord_1;
        param_106 = _e318;
        let _e319 = visibility_u0028_vf3_u003b((&param_106));
        let _e320 = clouds;
        return (_e319 * _e320);
    }
    let _e322 = (*n_13);
    let _e323 = l_4;
    if (dot(_e322, _e323) < 0f) {
        let _e326 = (*n_13);
        local_16 = -(_e326);
    } else {
        let _e328 = (*n_13);
        local_16 = _e328;
    }
    let _e329 = local_16;
    b_2 = _e329;
    let _e330 = world_1;
    param_107 = _e330;
    let _e331 = b_2;
    param_108 = _e331;
    let _e332 = (*dpdx_3);
    param_109 = _e332;
    let _e333 = (*dpdy_3);
    param_110 = _e333;
    let _e334 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_107), (&param_108), (&param_109), (&param_110));
    let _e335 = world_1;
    param_111 = _e335;
    let _e336 = b_2;
    param_112 = _e336;
    let _e337 = l_4;
    param_113 = _e337;
    let _e338 = (*dpdx_3);
    param_114 = _e338;
    let _e339 = (*dpdy_3);
    param_115 = _e339;
    let _e340 = (*depthSlope_1);
    param_116 = _e340;
    let _e341 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_111), (&param_112), (&param_113), (&param_114), (&param_115), (&param_116));
    let _e343 = clouds;
    return ((_e334 * _e341) * _e343);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_13: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_117: vec2<f32>;
    var center_2: vec2<f32>;
    var param_118: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e287 = layer_4;
        if (_e287 < 2i) {
            let _e289 = (*xz_1);
            let _e291 = layer_4;
            let _e294 = layer_4;
            p_13 = ((_e289 * 3.1f) + vec2<f32>((f32(_e291) * 17.3f), (f32(_e294) * 7.9f)));
            let _e299 = p_13;
            cell_1 = floor(_e299);
            let _e301 = cell_1;
            let _e302 = layer_4;
            param_117 = (_e301 + vec2((f32(_e302) * 31f)));
            let _e307 = hash21_u0028_vf2_u003b((&param_117));
            seed = _e307;
            let _e308 = cell_1;
            let _e311 = seed;
            let _e312 = cell_1;
            param_118 = (_e312 + vec2(5.7f));
            let _e315 = hash21_u0028_vf2_u003b((&param_118));
            center_2 = ((_e308 + vec2(0.25f)) + (vec2<f32>(_e311, _e315) * 0.5f));
            let _e319 = (*time_2);
            let _e321 = seed;
            age = fract(((_e319 * 1.1f) + (_e321 * 7.3f)));
            let _e325 = p_13;
            let _e326 = center_2;
            d_9 = (_e325 - _e326);
            let _e328 = d_9;
            r_3 = length(_e328);
            let _e330 = r_3;
            let _e331 = age;
            ring = (_e330 - (_e331 * 0.45f));
            let _e334 = ring;
            let _e337 = ring;
            let _e339 = ring;
            let _e344 = age;
            wave = ((sin((_e334 * 42f)) * exp(((-(_e337) * _e339) * 160f))) * (1f - _e344));
            let _e347 = r_3;
            if (_e347 > 0.0001f) {
                let _e349 = d_9;
                let _e350 = r_3;
                let _e353 = wave;
                local_17 = ((_e349 / vec2(_e350)) * _e353);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e355 = local_17;
            let _e356 = slope_1;
            slope_1 = (_e356 + _e355);
            continue;
        } else {
            break;
        }
        continuing {
            let _e358 = layer_4;
            layer_4 = (_e358 + 1i);
        }
    }
    let _e360 = slope_1;
    return (_e360 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_119: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_120: vec2<f32>;
    var param_121: vec2<f32>;
    var param_122: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_18: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: f32;
    var lying: f32;
    var param_125: vec2<f32>;

    let _e297 = world_1;
    param_119 = _e297;
    let _e298 = shelterCover_u0028_vf3_u003b((&param_119));
    cover_1 = _e298;
    let _e302 = unnamed_1.weatherData[0i][0u];
    let _e306 = unnamed_1.weatherData[1i][0u];
    let _e307 = cover_1;
    wet = mix(_e302, _e306, _e307);
    let _e312 = unnamed_1.weatherData[0i][2u];
    let _e316 = unnamed_1.weatherData[1i][1u];
    let _e317 = cover_1;
    snow = mix(_e312, _e316, _e317);
    let _e322 = unnamed_1.weatherData[0i][1u];
    let _e323 = cover_1;
    puddles = (_e322 * (1f - _e323));
    let _e329 = unnamed_1.weatherData[20i][3u];
    let _e330 = cover_1;
    rings = (_e329 * (1f - _e330));
    let _e334 = (*geometric)[1u];
    up = clamp(_e334, 0f, 1f);
    let _e336 = world_1;
    let _e341 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e336.xz / vec2(max(_e341, 0.001f)));
    let _e345 = xz_2;
    param_120 = _e345;
    let _e346 = noise2_u0028_vf2_u003b((&param_120));
    let _e348 = xz_2;
    param_121 = ((_e348 * 2.7f) + vec2(3.1f));
    let _e352 = noise2_u0028_vf2_u003b((&param_121));
    let _e355 = xz_2;
    param_122 = ((_e355 * 7.3f) + vec2(1.7f));
    let _e359 = noise2_u0028_vf2_u003b((&param_122));
    pattern = (((0.62f * _e346) + (0.26f * _e352)) + (0.12f * _e359));
    let _e362 = wet;
    if (_e362 > 0f) {
        let _e364 = wet;
        let _e365 = up;
        let _e369 = pattern;
        w_1 = ((_e364 * (0.45f + (0.55f * _e365))) * (0.85f + (0.3f * _e369)));
        let _e373 = w_1;
        w_1 = clamp(_e373, 0f, 1f);
        let _e375 = w_1;
        let _e377 = (*metallic_3);
        let _e381 = (*base_4);
        (*base_4) = (_e381 * (1f - ((0.5f * _e375) * (1f - _e377))));
        let _e383 = (*roughness_6);
        let _e384 = (*roughness_6);
        let _e386 = w_1;
        (*roughness_6) = mix(_e383, min(_e384, 0.12f), _e386);
    }
    let _e388 = puddles;
    let _e390 = up;
    if ((_e388 > 0f) && (_e390 > 0.9f)) {
        let _e393 = puddles;
        let _e396 = puddles;
        let _e399 = pattern;
        let _e402 = up;
        water = (smoothstep(((1f - _e393) - 0.04f), ((1f - _e396) + 0.04f), (1f - _e399)) * smoothstep(0.9f, 0.97f, _e402));
        let _e405 = water;
        let _e407 = (*metallic_3);
        let _e411 = (*base_4);
        (*base_4) = (_e411 * (1f - ((0.35f * _e405) * (1f - _e407))));
        let _e413 = (*metallic_3);
        let _e414 = water;
        (*metallic_3) = mix(_e413, 0f, _e414);
        let _e416 = (*roughness_6);
        let _e417 = water;
        (*roughness_6) = mix(_e416, 0.02f, _e417);
        let _e419 = (*ao_2);
        let _e420 = water;
        (*ao_2) = mix(_e419, 1f, _e420);
        let _e422 = rings;
        if (_e422 > 0f) {
            let _e424 = rings;
            let _e425 = world_1;
            param_123 = _e425.xz;
            let _e429 = unnamed.camera[3u];
            param_124 = _e429;
            let _e430 = ripples_u0028_vf2_u003b_f1_u003b((&param_123), (&param_124));
            local_18 = (_e430 * _e424);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e432 = local_18;
        slope_2 = _e432;
        let _e433 = (*n_14);
        let _e435 = slope_2[0u];
        let _e438 = slope_2[1u];
        let _e442 = water;
        (*n_14) = normalize(mix(_e433, normalize(vec3<f32>(-(_e435), 1f, -(_e438))), vec3(_e442)));
    }
    let _e446 = snow;
    if (_e446 > 0f) {
        let _e448 = up;
        let _e450 = snow;
        let _e453 = snow;
        let _e456 = pattern;
        let _e459 = world_1;
        param_125 = (_e459.xz * 9.1f);
        let _e462 = noise2_u0028_vf2_u003b((&param_125));
        lying = (smoothstep(0.35f, 0.8f, _e448) * smoothstep(((1f - _e450) - 0.1f), ((1f - _e453) + 0.1f), ((1f - (0.5f * _e456)) - (0.5f * _e462))));
        let _e467 = (*base_4);
        let _e468 = lying;
        (*base_4) = mix(_e467, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e468));
        let _e471 = (*metallic_3);
        let _e472 = lying;
        (*metallic_3) = mix(_e471, 0f, _e472);
        let _e474 = (*roughness_6);
        let _e475 = lying;
        (*roughness_6) = mix(_e474, 0.7f, _e475);
        let _e477 = (*ao_2);
        let _e478 = lying;
        (*ao_2) = mix(_e477, 1f, _e478);
        let _e480 = (*n_14);
        let _e481 = (*geometric);
        let _e482 = lying;
        (*n_14) = normalize(mix(_e480, _e481, vec3(_e482)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e271 = gl_FrontFacing_1;
    let _e273 = mapRegion_1[3u];
    return (_e271 == ((i32(_e273) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_19: vec2<f32>;

    let _e274 = mapRegion_1[1u];
    let _e276 = (*bit);
    if ((i32(_e274) & _e276) != 0i) {
        let _e279 = coord_1;
        local_19 = _e279.zw;
    } else {
        let _e281 = coord_1;
        local_19 = _e281.xy;
    }
    let _e283 = local_19;
    return _e283;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e273 = mapRegion_1[0u];
    let _e275 = (*bit_1);
    return ((i32(_e273) & _e275) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_126: i32;
    var param_127: i32;
    var flags: i32;
    var mode: i32;
    var phi_364_: bool;
    var phi_378_: bool;

    let _e277 = unnamed.baseFactor;
    let _e278 = albedo_1;
    base_5 = (_e277 * _e278);
    param_126 = 1i;
    let _e280 = hasMap_u0028_i1_u003b((&param_126));
    if _e280 {
        param_127 = 1i;
        let _e281 = mapUV_u0028_i1_u003b((&param_127));
        let _e282 = textureSample(baseMapTexture, baseMapSampler, _e281);
        let _e283 = base_5;
        base_5 = (_e283 * _e282);
    }
    let _e286 = mapRegion_1[3u];
    flags = i32(_e286);
    let _e288 = flags;
    mode = (_e288 & 3i);
    let _e290 = flags;
    let _e292 = ((_e290 & 4i) == 0i);
    phi_364_ = _e292;
    if _e292 {
        let _e293 = backFace_u0028_();
        phi_364_ = _e293;
    }
    let _e295 = phi_364_;
    if _e295 {
        discard;
    }
    let _e296 = mode;
    let _e297 = (_e296 == 1i);
    phi_378_ = _e297;
    if _e297 {
        let _e299 = base_5[3u];
        let _e301 = mapRegion_1[2u];
        phi_378_ = (_e299 < _e301);
    }
    let _e304 = phi_378_;
    if _e304 {
        discard;
    }
    let _e305 = mode;
    if (_e305 != 2i) {
        base_5[3u] = 1f;
    }
    let _e308 = base_5;
    return _e308;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_15: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_128: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_20: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;

    let _e288 = world_1;
    let _e289 = dpdx(_e288);
    dx = _e289;
    let _e290 = world_1;
    let _e291 = dpdy(_e290);
    dy = _e291;
    param_128 = 2i;
    let _e292 = mapUV_u0028_i1_u003b((&param_128));
    normalUV = _e292;
    let _e293 = normalUV;
    let _e294 = dpdx(_e293);
    uvX = _e294;
    let _e295 = normalUV;
    let _e296 = dpdy(_e295);
    uvY = _e296;
    let _e298 = uvX[0u];
    let _e300 = uvY[1u];
    let _e303 = uvX[1u];
    let _e305 = uvY[0u];
    det_1 = ((_e298 * _e300) - (_e303 * _e305));
    let _e308 = det_1;
    let _e309 = det_1;
    let _e311 = uvX;
    let _e312 = uvX;
    let _e315 = uvY;
    let _e316 = uvY;
    if ((_e308 * _e309) <= ((0.0000000001f * dot(_e311, _e312)) * dot(_e315, _e316))) {
        let _e320 = (*n_15);
        return _e320;
    }
    let _e321 = dx;
    let _e323 = uvY[1u];
    let _e325 = dy;
    let _e327 = uvX[1u];
    let _e330 = det_1;
    du = (((_e321 * _e323) - (_e325 * _e327)) * sign(_e330));
    let _e333 = dy;
    let _e335 = uvX[0u];
    let _e337 = dx;
    let _e339 = uvY[0u];
    let _e342 = det_1;
    dv = (((_e333 * _e335) - (_e337 * _e339)) * sign(_e342));
    let _e345 = du;
    let _e346 = (*n_15);
    let _e347 = (*n_15);
    let _e348 = du;
    tangent = (_e345 - (_e346 * dot(_e347, _e348)));
    let _e352 = tangent;
    let _e353 = tangent;
    let _e355 = du;
    let _e356 = du;
    if (dot(_e352, _e353) <= (0.0000000001f * dot(_e355, _e356))) {
        let _e360 = (*n_15);
        return _e360;
    }
    let _e361 = tangent;
    tangent = normalize(_e361);
    let _e363 = (*n_15);
    let _e364 = tangent;
    bitangent = cross(_e363, _e364);
    let _e366 = bitangent;
    let _e367 = dv;
    handedness = dot(_e366, _e367);
    let _e369 = handedness;
    let _e370 = handedness;
    let _e372 = dv;
    let _e373 = dv;
    if ((_e369 * _e370) <= (0.0000000001f * dot(_e372, _e373))) {
        let _e377 = (*n_15);
        return _e377;
    }
    let _e378 = (*sampleRGB);
    local_20 = ((_e378 * 2f) - vec3(1f));
    let _e384 = unnamed.emissionNormal[3u];
    let _e385 = local_20;
    let _e387 = (_e385.xy * _e384);
    local_20[0u] = _e387.x;
    local_20[1u] = _e387.y;
    let _e392 = tangent;
    let _e394 = local_20[0u];
    let _e396 = bitangent;
    let _e397 = handedness;
    let _e401 = local_20[1u];
    let _e404 = (*n_15);
    let _e406 = local_20[2u];
    param_129 = (((_e392 * _e394) + ((_e396 * sign(_e397)) * _e401)) + (_e404 * _e406));
    let _e409 = (*n_15);
    param_130 = _e409;
    let _e410 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_129), (&param_130));
    return _e410;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_133: i32;
    var encoded: vec3<f32>;
    var param_134: i32;
    var xy: vec2<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: i32;
    var param_138: i32;
    var param_139: i32;
    var param_140: i32;
    var param_141: i32;
    var param_142: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: f32;
    var param_147: f32;
    var param_148: f32;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var transmittedFraction: f32;
    var local_21: f32;
    var shadedBase: vec3<f32>;
    var v_10: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var l_5: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec2<f32>;
    var param_161: vec3<f32>;
    var param_162: f32;
    var param_163: f32;
    var param_164: f32;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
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
    var param_168: i32;
    var entry_1: vec2<f32>;
    var local_23: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_169: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_170: i32;
    var intensity_1: vec4<f32>;
    var param_171: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_172: i32;
    var settings_1: vec4<f32>;
    var param_173: i32;
    var angle: f32;
    var param_174: i32;
    var param_175: bool;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: f32;
    var param_180: vec3<f32>;
    var param_181: f32;
    var param_182: f32;
    var param_183: f32;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: f32;
    var param_189: f32;
    var param_190: f32;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var param_196: f32;
    var param_197: vec3<f32>;
    var view_1: i32;
    var param_198: i32;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: f32;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var radiance: vec3<f32>;
    var param_206: vec3<f32>;
    var fresnelLoss: f32;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: f32;
    var param_210: vec3<f32>;
    var phi_5681_: bool;
    var phi_5768_: bool;
    var phi_5776_: bool;
    var phi_5782_: bool;

    let _e410 = unnamed.emissionNormal;
    emission = _e410.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e412 = surfaceNormal_1;
    param_131 = _e412;
    param_132 = vec3<f32>(0f, 1f, 0f);
    let _e413 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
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
    param_133 = 2i;
    let _e425 = hasMap_u0028_i1_u003b((&param_133));
    if _e425 {
        param_134 = 2i;
        let _e426 = mapUV_u0028_i1_u003b((&param_134));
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
        param_135 = _e448;
        let _e449 = encoded;
        param_136 = _e449;
        let _e450 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
        n_16 = _e450;
    }
    param_137 = 4i;
    let _e451 = hasMap_u0028_i1_u003b((&param_137));
    if _e451 {
        param_138 = 4i;
        let _e452 = mapUV_u0028_i1_u003b((&param_138));
        let _e453 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e452);
        let _e454 = _e453.yz;
        orm[1u] = _e454.x;
        orm[2u] = _e454.y;
    }
    param_139 = 8i;
    let _e459 = hasMap_u0028_i1_u003b((&param_139));
    if _e459 {
        param_140 = 8i;
        let _e460 = mapUV_u0028_i1_u003b((&param_140));
        let _e461 = textureSample(occlusionMapTexture, occlusionMapSampler, _e460);
        orm[0u] = _e461.x;
    }
    param_141 = 16i;
    let _e464 = hasMap_u0028_i1_u003b((&param_141));
    if _e464 {
        param_142 = 16i;
        let _e465 = mapUV_u0028_i1_u003b((&param_142));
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
    phi_5681_ = _e495;
    if !(_e495) {
        let _e499 = unnamed_1.weatherData[0i];
        let _e502 = unnamed_1.weatherData[0i];
        let _e507 = unnamed_1.weatherData[1i][0u];
        let _e512 = unnamed_1.weatherData[1i][1u];
        phi_5681_ = (((dot(_e499, _e502) + _e507) + _e512) > 0f);
    }
    let _e516 = phi_5681_;
    weather = _e516;
    if NO_WEATHER {
        weather = false;
    }
    let _e517 = weather;
    if _e517 {
        let _e518 = base_6;
        b_3 = _e518.xyz;
        let _e520 = surfaceNormal_1;
        param_143 = _e520;
        param_144 = vec3<f32>(0f, 1f, 0f);
        let _e521 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_143), (&param_144));
        let _e522 = b_3;
        param_145 = _e522;
        let _e523 = metallic_4;
        param_146 = _e523;
        let _e524 = roughness_7;
        param_147 = _e524;
        let _e525 = ao_3;
        param_148 = _e525;
        let _e526 = n_16;
        param_149 = _e526;
        param_150 = _e521;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_145), (&param_146), (&param_147), (&param_148), (&param_149), (&param_150));
        let _e527 = param_145;
        b_3 = _e527;
        let _e528 = param_146;
        metallic_4 = _e528;
        let _e529 = param_147;
        roughness_7 = _e529;
        let _e530 = param_148;
        ao_3 = _e530;
        let _e531 = param_149;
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
    param_151 = (_e557.xyz - _e559);
    let _e561 = n_16;
    param_152 = _e561;
    let _e562 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_151), (&param_152));
    v_10 = _e562;
    let _e564 = unnamed.sun;
    param_153 = _e564.xyz;
    param_154 = vec3<f32>(0f, 0f, 0f);
    let _e566 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
    l_5 = _e566;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5768_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e570 = unnamed_1.cascadeView[3u];
        phi_5768_ = (_e570 < 0.5f);
    }
    let _e573 = phi_5768_;
    phi_5776_ = _e573;
    if !(_e573) {
        let _e575 = n_16;
        let _e576 = l_5;
        phi_5776_ = (dot(_e575, _e576) > 0f);
    }
    let _e580 = phi_5776_;
    phi_5782_ = _e580;
    if !(_e580) {
        let _e582 = debugView_u0028_();
        phi_5782_ = (_e582 == 9i);
    }
    let _e585 = phi_5782_;
    if _e585 {
        let _e586 = surfaceNormal_1;
        param_155 = _e586;
        let _e587 = n_16;
        param_156 = _e587;
        let _e588 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
        param_157 = _e588;
        let _e589 = dpdx_4;
        param_158 = _e589;
        let _e590 = dpdy_4;
        param_159 = _e590;
        let _e591 = depthSlope_2;
        param_160 = _e591;
        let _e592 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_157), (&param_158), (&param_159), (&param_160));
        shadow_1 = _e592;
        let _e593 = shadow_1;
        if (_e593 > 0f) {
            let _e597 = unnamed_1.skyLight[0i];
            let _e599 = shadedBase;
            param_161 = _e599;
            let _e600 = metallic_4;
            param_162 = _e600;
            let _e601 = roughness_7;
            param_163 = _e601;
            param_164 = 1f;
            let _e602 = n_16;
            param_165 = _e602;
            let _e603 = v_10;
            param_166 = _e603;
            let _e604 = l_5;
            param_167 = _e604;
            let _e605 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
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
            param_168 = (i32(_e683) + (_e685 / 2i));
            let _e688 = lightTexel_u0028_i1_u003b((&param_168));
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
            param_169 = (i32(_e712) + (_e714 / 4i));
            let _e717 = lightTexel_u0028_i1_u003b((&param_169));
            let _e718 = item;
            let _e719 = (_e718 & 3i);
            i_7 = i32(select(select(select(_e717[0i], _e717[1i], (1i == _e719)), _e717[2i], (2i == _e719)), _e717[3i], (3i == _e719)));
            let _e735 = i_7;
            offset_13 = (4i * _e735);
            let _e737 = offset_13;
            param_170 = _e737;
            let _e738 = lightTexel_u0028_i1_u003b((&param_170));
            source = _e738;
            let _e739 = offset_13;
            param_171 = (_e739 + 1i);
            let _e741 = lightTexel_u0028_i1_u003b((&param_171));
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
            param_172 = (_e790 + 2i);
            let _e792 = lightTexel_u0028_i1_u003b((&param_172));
            cone = _e792;
            let _e793 = offset_13;
            param_173 = (_e793 + 3i);
            let _e795 = lightTexel_u0028_i1_u003b((&param_173));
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
                param_174 = (i32(_e823) - 1i);
                let _e828 = spot_1;
                param_175 = _e828;
                let _e829 = source;
                param_176 = _e829.xyz;
                let _e831 = toward;
                param_177 = _e831;
                param_178 = sqrt(_e826);
                let _e833 = cone[3u];
                param_179 = _e833;
                let _e834 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179));
                let _e835 = attenuation;
                attenuation = (_e835 * _e834);
            }
            let _e837 = shadedBase;
            param_180 = _e837;
            let _e838 = metallic_4;
            param_181 = _e838;
            let _e839 = roughness_7;
            param_182 = _e839;
            let _e841 = settings_1[3u];
            param_183 = _e841;
            let _e842 = n_16;
            param_184 = _e842;
            let _e843 = v_10;
            param_185 = _e843;
            let _e844 = toward;
            param_186 = _e844;
            let _e845 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185), (&param_186));
            let _e846 = intensity_1;
            let _e849 = attenuation;
            let _e852 = direct_1;
            direct_1 = (_e852 + ((_e845 * _e846.xyz) * (_e849 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e854 = k_3;
            k_3 = (_e854 + 1i);
        }
    }
    let _e856 = shadedBase;
    param_187 = _e856;
    let _e857 = metallic_4;
    param_188 = _e857;
    let _e858 = roughness_7;
    param_189 = _e858;
    let _e859 = ao_3;
    param_190 = _e859;
    let _e860 = n_16;
    param_191 = _e860;
    let _e861 = v_10;
    param_192 = _e861;
    let _e862 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_187), (&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193));
    let _e863 = param_193;
    reflection_2 = _e863;
    ambient_1 = _e862;
    let _e864 = shadedBase;
    param_194 = _e864;
    let _e865 = metallic_4;
    param_195 = _e865;
    let _e866 = ao_3;
    param_196 = _e866;
    let _e867 = n_16;
    param_197 = _e867;
    let _e868 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_194), (&param_195), (&param_196), (&param_197));
    flash_1 = _e868;
    let _e869 = debugView_u0028_();
    view_1 = _e869;
    let _e870 = view_1;
    if (_e870 != 0i) {
        let _e872 = direct_1;
        let _e873 = flash_1;
        let _e877 = unnamed.sun[3u];
        let _e879 = ambient_1;
        let _e880 = reflection_2;
        let _e884 = unnamed.sun[3u];
        let _e886 = reflection_2;
        let _e889 = unnamed.sun[3u];
        let _e891 = view_1;
        param_198 = _e891;
        let _e892 = base_6;
        param_199 = _e892.xyz;
        let _e894 = n_16;
        param_200 = _e894;
        let _e895 = roughness_7;
        param_201 = _e895;
        param_202 = ((_e872 + _e873) * _e877);
        param_203 = ((_e879 - _e880) * _e884);
        param_204 = (_e886 * _e889);
        let _e896 = shadow_1;
        param_205 = _e896;
        let _e897 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204), (&param_205));
        return _e897;
    }
    let _e898 = flash_1;
    let _e899 = ambient_1;
    ambient_1 = (_e899 + _e898);
    let _e901 = direct_1;
    let _e902 = ambient_1;
    let _e904 = emission;
    param_206 = ((_e901 + _e902) + _e904);
    let _e906 = applyHaze_u0028_vf3_u003b((&param_206));
    let _e909 = unnamed.sun[3u];
    radiance = (_e906 * _e909);
    let _e911 = transmittedFraction;
    if (_e911 > 0f) {
        let _e913 = n_16;
        let _e914 = v_10;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e913, _e914), 0f, 1f)), 5f)));
        let _e921 = n_16;
        param_207 = _e921;
        let _e922 = v_10;
        param_208 = _e922;
        let _e923 = roughness_7;
        param_209 = _e923;
        let _e924 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_207), (&param_208), (&param_209));
        let _e925 = base_6;
        let _e928 = transmittedFraction;
        let _e929 = fresnelLoss;
        let _e933 = radiance;
        radiance = (_e933 + ((_e924 * _e925.xyz) * (_e928 * (1f - _e929))));
    }
    let _e936 = surfaceMode[1u];
    if (_e936 > 0.5f) {
        let _e938 = radiance;
        let _e941 = clamp(_e938, vec3(0f), vec3(65504f));
        let _e943 = base_6[3u];
        return vec4<f32>(_e941.x, _e941.y, _e941.z, _e943);
    }
    let _e948 = radiance;
    param_210 = _e948;
    let _e949 = linearToSrgb_u0028_vf3_u003b((&param_210));
    let _e951 = base_6[3u];
    return vec4<f32>(_e949.x, _e949.y, _e949.z, _e951);
}

fn main_1() {
    let _e271 = gl_FragCoord_1;
    let _e274 = unnamed.pixelToNdc;
    let _e278 = unnamed.pixelToNdc;
    let _e280 = ((_e271.xy * _e274.xy) + _e278.zw);
    let _e283 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e280.x, _e280.y, 1f, _e283);
    let _e288 = unnamed.drawMaterial;
    let _e289 = _e288.xy;
    let _e291 = unnamed.drawTransmission;
    let _e292 = _e291.yz;
    surfaceMode = vec4<f32>(_e289.x, _e289.y, _e292.x, _e292.y);
    let _e299 = unnamed.drawFactors;
    let _e300 = _e299.xyz;
    let _e303 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e300.x, _e300.y, _e300.z, _e303);
    let _e308 = physicalColor_u0028_();
    pixel = _e308;
    let _e309 = debugView_u0028_();
    if (_e309 == 0i) {
        let _e311 = softEdge_u0028_();
        let _e313 = pixel[3u];
        pixel[3u] = (_e313 * _e311);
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
