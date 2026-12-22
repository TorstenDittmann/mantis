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
@group(2) @binding(22)
var impostorMaterialTexture: texture_2d<f32>;
@group(2) @binding(23)
var impostorMaterialSampler: sampler;
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewColumns_1: vec3<f32>;
var<private> viewRows_1: vec3<f32>;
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

    let _e299 = screenPosition[3u];
    reach = _e299;
    let _e300 = reach;
    if (_e300 <= 0f) {
        return 1f;
    }
    let _e302 = screenPosition;
    let _e305 = screenPosition[2u];
    ndc = (_e302.xy / vec2(_e305));
    let _e308 = ndc;
    uv = ((_e308 * 0.5f) + vec2(0.5f));
    let _e313 = uv[1u];
    uv[1u] = (1f - _e313);
    let _e316 = uv;
    let _e317 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e316, 0f);
    d = _e317.x;
    let _e319 = d;
    if (_e319 >= 0.9999998f) {
        return 1f;
    }
    let _e322 = unnamed.cameraInverse;
    let _e323 = ndc;
    let _e324 = d;
    hit = (_e322 * vec4<f32>(_e323.x, _e323.y, _e324, 1f));
    let _e330 = hit[3u];
    let _e331 = hit;
    let _e334 = (_e331.xyz / vec3(_e330));
    hit[0u] = _e334.x;
    hit[1u] = _e334.y;
    hit[2u] = _e334.z;
    let _e341 = hit;
    let _e343 = world;
    behind = (_e341.xyz - _e343);
    let _e345 = behind;
    let _e346 = world;
    let _e348 = unnamed_1.camera;
    if (dot(_e345, (_e346 - _e348.xyz)) > 0f) {
        let _e353 = behind;
        local = length(_e353);
    } else {
        local = 0f;
    }
    let _e355 = local;
    gap = _e355;
    let _e356 = reach;
    let _e357 = gap;
    return smoothstep(0f, _e356, _e357);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e291 = surfaceMode[3u];
    return i32(_e291);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e291 = (*c);
    (*c) = clamp(_e291, vec3(0f), vec3(1f));
    let _e295 = (*c);
    let _e300 = (*c);
    let _e302 = (*c);
    return select(((pow(_e295, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e300 * 12.92f), (_e302 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e291 = (*c_1);
    let _e297 = (*c_1);
    let _e300 = (*c_1);
    return select(pow(((_e291 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e297 / vec3(12.92f)), (_e300 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e293 = unnamed.hazeColors[1i];
    let _e295 = (*light);
    let _e298 = (*light);
    return (_e293.xyz * ((0.42f * pow(_e295, 38f)) + (0.29f * pow(_e298, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e294 = unnamed_1.sun;
    let _e297 = unnamed_1.sun;
    if (dot(_e294.xyz, _e297.xyz) > 0.00000000000000000001f) {
        let _e301 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e301, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e305 = local_1;
    away = _e305;
    let _e307 = unnamed_1.fog;
    let _e311 = unnamed.hazeColors[0i];
    let _e313 = away;
    return mix(_e307.xyz, _e311.xyz, vec3(_e313));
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

    let _e301 = unnamed_1.fog[3u];
    if (_e301 <= 0f) {
        let _e303 = (*c_2);
        return _e303;
    }
    let _e304 = world;
    let _e306 = unnamed_1.camera;
    path = (_e304 - _e306.xyz);
    let _e309 = path;
    dist = length(_e309);
    let _e311 = path;
    let _e312 = dist;
    let _e317 = unnamed_1.sun;
    light_2 = max(0f, dot((_e311 / vec3(max(_e312, 0.001f))), _e317.xyz));
    let _e323 = unnamed_1.fog[3u];
    let _e325 = dist;
    let _e330 = world[1u];
    air = (1f - exp(((-(_e323) * max(0f, (_e325 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e330 * 0.05f)), 0f, 1f))))));
    let _e339 = light_2;
    param = _e339;
    let _e340 = hazeColor_u0028_f1_u003b((&param));
    let _e341 = light_2;
    param_1 = _e341;
    let _e342 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e340 + _e342);
    let _e344 = (*c_2);
    let _e345 = airColor;
    param_2 = _e345;
    let _e346 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e347 = air;
    return mix(_e344, _e346, vec3(_e347));
}

fn debugDraw_u0028_() -> i32 {
    let _e291 = surfaceMode[2u];
    return i32(_e291);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e304 = (*view);
    if (_e304 == 1i) {
        let _e306 = (*base);
        param_3 = _e306;
        let _e307 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_3 = _e307;
    } else {
        let _e308 = (*view);
        if (_e308 == 2i) {
            let _e310 = (*n);
            c_3 = clamp(((_e310 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e317 = (*view);
            if (_e317 == 3i) {
                let _e319 = (*roughness);
                c_3 = vec3(_e319);
            } else {
                let _e321 = (*view);
                if (_e321 == 4i) {
                    let _e323 = world;
                    let _e325 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e323, _e325.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e334 = (*view);
                    if (_e334 == 5i) {
                        let _e336 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e336 + 1i)) * 10368889u) & 16777215u);
                        let _e341 = id;
                        let _e345 = id;
                        let _e350 = id;
                        c_3 = (vec3<f32>(f32((_e341 >> u32(16i))), f32(((_e345 >> u32(8i)) & 255u)), f32((_e350 & 255u))) / vec3(255f));
                    } else {
                        let _e356 = (*view);
                        if (_e356 == 6i) {
                            let _e358 = (*direct);
                            param_4 = _e358;
                            let _e359 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_3 = _e359;
                        } else {
                            let _e360 = (*view);
                            if (_e360 == 7i) {
                                let _e362 = (*indirect);
                                param_5 = _e362;
                                let _e363 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_3 = _e363;
                            } else {
                                let _e364 = (*view);
                                if (_e364 == 8i) {
                                    let _e366 = (*reflection);
                                    param_6 = _e366;
                                    let _e367 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_3 = _e367;
                                } else {
                                    let _e368 = (*view);
                                    if (_e368 == 9i) {
                                        let _e370 = (*shadow);
                                        c_3 = vec3(_e370);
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
    let _e372 = c_3;
    return vec4<f32>(_e372.x, _e372.y, _e372.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e296 = unnamed.rainMap[2i][1u];
    side = i32(_e296);
    let _e298 = side;
    let _e300 = (*at);
    (*at) = (_e300 & vec2((_e298 - 1i)));
    let _e303 = (*layer);
    let _e304 = side;
    let _e310 = (*at)[0u];
    let _e315 = (*at)[1u];
    let _e317 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e303 * (_e304 >> u32(2i)))) + (_e310 >> u32(2i))), _e315), 0i);
    let _e319 = (*at)[0u];
    let _e320 = (_e319 & 3i);
    return select(select(select(_e317[0i], _e317[1i], (1i == _e320)), _e317[2i], (2i == _e320)), _e317[3i], (3i == _e320));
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
    var phi_2296_: bool;

    let _e311 = (*layer_1);
    if (_e311 == 0i) {
        let _e316 = unnamed.rainMap[2i][2u];
        local_2 = _e316;
    } else {
        let _e320 = unnamed.rainMap[2i][3u];
        local_2 = _e320;
    }
    let _e321 = local_2;
    if (_e321 < 0.5f) {
        return 0f;
    }
    let _e323 = (*layer_1);
    let _e326 = unnamed.rainMap[_e323];
    window = _e326;
    let _e327 = (*p);
    let _e329 = window;
    let _e332 = (*p)[1u];
    let _e338 = unnamed.rainMap[2i][0u];
    let _e341 = (*n_1);
    at_1 = ((((_e327.xz + (_e329.zw * _e332)) / vec2(_e338)) + (_e341.xz * 1.5f)) - vec2(0.5f));
    let _e348 = (*p)[1u];
    let _e352 = unnamed.rainMap[2i][0u];
    let _e355 = (*n_1)[1u];
    height = (_e348 + ((1.5f * _e352) * _e355));
    let _e358 = at_1;
    first = floor(_e358);
    let _e360 = first;
    let _e361 = window;
    inside = (_e360 - _e361.xy);
    let _e364 = inside;
    let _e366 = any((_e364 < vec2<f32>(0f, 0f)));
    phi_2296_ = _e366;
    if !(_e366) {
        let _e368 = inside;
        let _e372 = unnamed.rainMap[2i][1u];
        phi_2296_ = any((_e368 >= vec2((_e372 - 1f))));
    }
    let _e378 = phi_2296_;
    if _e378 {
        return 0f;
    }
    let _e379 = first;
    texel = vec2<i32>(_e379);
    let _e381 = at_1;
    let _e382 = first;
    f = (_e381 - _e382);
    let _e384 = texel;
    param_7 = _e384;
    let _e385 = (*layer_1);
    param_8 = _e385;
    let _e386 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_7), (&param_8));
    let _e387 = texel;
    param_9 = (_e387 + vec2<i32>(1i, 0i));
    let _e389 = (*layer_1);
    param_10 = _e389;
    let _e390 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_9), (&param_10));
    let _e391 = texel;
    param_11 = (_e391 + vec2<i32>(0i, 1i));
    let _e393 = (*layer_1);
    param_12 = _e393;
    let _e394 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_11), (&param_12));
    let _e395 = texel;
    param_13 = (_e395 + vec2<i32>(1i, 1i));
    let _e397 = (*layer_1);
    param_14 = _e397;
    let _e398 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_13), (&param_14));
    above = vec4<f32>(_e386, _e390, _e394, _e398);
    let _e400 = above;
    let _e401 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e400 > vec4(_e401)));
    let _e406 = covered[0u];
    let _e408 = covered[1u];
    let _e410 = f[0u];
    let _e413 = covered[2u];
    let _e415 = covered[3u];
    let _e417 = f[0u];
    let _e420 = f[1u];
    return mix(mix(_e406, _e408, _e410), mix(_e413, _e415, _e417), _e420);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e294 = (*v);
    let _e295 = (*v);
    length2_ = dot(_e294, _e295);
    let _e297 = length2_;
    if (_e297 > 0.00000000000000000001f) {
        let _e299 = (*v);
        let _e300 = length2_;
        local_3 = (_e299 * inverseSqrt(_e300));
    } else {
        let _e303 = (*fallback);
        local_3 = _e303;
    }
    let _e304 = local_3;
    return _e304;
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

    let _e304 = unnamed.weatherData[1i][3u];
    count = i32(_e304);
    let _e308 = unnamed.weatherData[2i];
    let _e313 = unnamed.weatherData[3i][3u];
    slant = (_e308.xy / vec2(max(_e313, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e317 = i;
        if (_e317 < 8i) {
            let _e319 = i;
            let _e320 = count;
            if (_e319 >= _e320) {
                break;
            }
            let _e322 = i;
            let _e327 = unnamed.weatherData[(4i + (2i * _e322))];
            lo = _e327.xyz;
            let _e329 = i;
            let _e334 = unnamed.weatherData[(5i + (2i * _e329))];
            hi = _e334.xyz;
            let _e337 = lo[1u];
            let _e339 = (*p_1)[1u];
            h = (_e337 - _e339);
            let _e341 = h;
            if (_e341 < 0f) {
                continue;
            }
            let _e343 = (*p_1);
            let _e345 = slant;
            let _e346 = h;
            q = (_e343.xz - (_e345 * _e346));
            let _e350 = q[0u];
            let _e352 = lo[0u];
            let _e355 = hi[0u];
            let _e357 = q[0u];
            let _e361 = q[1u];
            let _e363 = lo[2u];
            let _e366 = hi[2u];
            let _e368 = q[1u];
            inside_1 = min(min((_e350 - _e352), (_e355 - _e357)), min((_e361 - _e363), (_e366 - _e368)));
            let _e372 = h;
            edge = (0.08f + (0.03f * _e372));
            let _e375 = cover;
            let _e376 = edge;
            let _e378 = edge;
            let _e379 = inside_1;
            cover = max(_e375, smoothstep(-(_e376), _e378, _e379));
            continue;
        } else {
            break;
        }
        continuing {
            let _e382 = i;
            i = (_e382 + 1i);
        }
    }
    let _e384 = cover;
    return _e384;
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

    let _e306 = unnamed.weatherData[1i][2u];
    flash = _e306;
    let _e307 = flash;
    if (NO_WEATHER || (_e307 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e310 = world;
    param_15 = _e310;
    let _e311 = shelterCover_u0028_vf3_u003b((&param_15));
    let _e312 = surfaceNormal;
    param_16 = _e312;
    param_17 = vec3<f32>(0f, 1f, 0f);
    let _e313 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_16), (&param_17));
    let _e314 = world;
    param_18 = _e314;
    param_19 = _e313;
    param_20 = 0i;
    let _e315 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_18), (&param_19), (&param_20));
    cover_1 = max(_e311, _e315);
    let _e317 = cover_1;
    open = (1f - (0.75f * _e317));
    let _e320 = flash;
    let _e321 = open;
    let _e325 = unnamed.weatherData[3i];
    let _e328 = (*base_1);
    let _e330 = (*metallic);
    let _e333 = (*ao);
    let _e336 = (*n_2)[1u];
    return (((((_e325.xyz * (_e320 * _e321)) * _e328) * (1f - _e330)) * _e333) * (0.35f + (0.65f * max(_e336, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e292 = (*uv_1);
    let _e293 = (*pitch);
    let _e298 = (*pitch);
    return ((vec2(1f) + (_e292 * (_e293 - 2f))) / vec2(_e298));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2829_: bool;

    let _e292 = (*ray);
    a = abs(_e292);
    let _e295 = a[0u];
    let _e297 = a[1u];
    let _e298 = (_e295 >= _e297);
    phi_2829_ = _e298;
    if _e298 {
        let _e300 = a[0u];
        let _e302 = a[2u];
        phi_2829_ = (_e300 >= _e302);
    }
    let _e305 = phi_2829_;
    if _e305 {
        let _e307 = (*ray)[0u];
        return select(1i, 0i, (_e307 >= 0f));
    }
    let _e311 = a[1u];
    let _e313 = a[2u];
    if (_e311 >= _e313) {
        let _e316 = (*ray)[1u];
        return select(3i, 2i, (_e316 >= 0f));
    }
    let _e320 = (*ray)[2u];
    return select(5i, 4i, (_e320 >= 0f));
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

    let _e300 = (*d_1);
    param_21 = _e300;
    let _e301 = pointFace_u0028_vf3_u003b((&param_21));
    face = _e301;
    let _e302 = face;
    if (_e302 < 2i) {
        let _e304 = face;
        if (_e304 == 0i) {
            let _e307 = (*d_1)[2u];
            local_4 = -(_e307);
        } else {
            let _e310 = (*d_1)[2u];
            local_4 = _e310;
        }
        let _e311 = local_4;
        let _e313 = (*d_1)[1u];
        let _e317 = (*d_1)[0u];
        st = (vec2<f32>(_e311, -(_e313)) / vec2(abs(_e317)));
    } else {
        let _e321 = face;
        if (_e321 < 4i) {
            let _e324 = (*d_1)[0u];
            let _e325 = face;
            if (_e325 == 2i) {
                let _e328 = (*d_1)[2u];
                local_5 = _e328;
            } else {
                let _e330 = (*d_1)[2u];
                local_5 = -(_e330);
            }
            let _e332 = local_5;
            let _e335 = (*d_1)[1u];
            st = (vec2<f32>(_e324, _e332) / vec2(abs(_e335)));
        } else {
            let _e339 = face;
            if (_e339 == 4i) {
                let _e342 = (*d_1)[0u];
                local_6 = _e342;
            } else {
                let _e344 = (*d_1)[0u];
                local_6 = -(_e344);
            }
            let _e346 = local_6;
            let _e348 = (*d_1)[1u];
            let _e352 = (*d_1)[2u];
            st = (vec2<f32>(_e346, -(_e348)) / vec2(abs(_e352)));
        }
    }
    let _e356 = face;
    let _e359 = st;
    param_22 = ((_e359 * 0.5f) + vec2(0.5f));
    let _e363 = (*pitch_1);
    param_23 = _e363;
    let _e364 = innerTile_u0028_vf2_u003b_f1_u003b((&param_22), (&param_23));
    return (vec2<f32>(f32(_e356), 0f) + _e364);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_24: vec3<f32>;
    var param_25: f32;

    let _e299 = unnamed.localLights[0i][2u];
    c_4 = _e299;
    let _e303 = unnamed.localLights[0i][3u];
    s = _e303;
    let _e304 = c_4;
    let _e306 = (*direction)[0u];
    let _e308 = s;
    let _e310 = (*direction)[2u];
    let _e314 = (*direction)[1u];
    let _e315 = s;
    let _e317 = (*direction)[0u];
    let _e319 = c_4;
    let _e321 = (*direction)[2u];
    param_24 = vec3<f32>(((_e304 * _e306) - (_e308 * _e310)), _e314, ((_e315 * _e317) + (_e319 * _e321)));
    let _e325 = (*pitch_2);
    param_25 = _e325;
    let _e326 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_24), (&param_25));
    return _e326;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e293 = (*face_1);
    let _e294 = (*layer_2);
    let _e299 = (*grid);
    let _e301 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e293 + vec2<f32>(0f, (6f + (8f * _e294)))) / _e299), 0f);
    return _e301.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e297 = (*roughness_1);
    row = (_e297 * 5f);
    let _e299 = (*face_2);
    let _e300 = row;
    let _e302 = (*layer_3);
    lo_1 = (_e299 + vec2<f32>(0f, (floor(_e300) + (8f * _e302))));
    let _e307 = (*face_2);
    let _e308 = row;
    let _e310 = (*layer_3);
    hi_1 = (_e307 + vec2<f32>(0f, (ceil(_e308) + (8f * _e310))));
    let _e315 = lo_1;
    let _e316 = (*grid_1);
    let _e318 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e315 / _e316), 0f);
    let _e320 = hi_1;
    let _e321 = (*grid_1);
    let _e323 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e320 / _e321), 0f);
    let _e325 = row;
    return mix(_e318.xyz, _e323.xyz, vec3(fract(_e325)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e300 = (*i_1);
    let _e305 = unnamed.reflectionData[(4i + (2i * _e300))];
    center = _e305.xyz;
    let _e307 = (*i_1);
    let _e312 = unnamed.reflectionData[(5i + (2i * _e307))];
    extents = _e312.xyz;
    let _e314 = center;
    let _e315 = extents;
    let _e317 = (*p_2);
    low = ((_e314 - _e315) - _e317);
    let _e319 = center;
    let _e320 = extents;
    let _e322 = (*p_2);
    high = ((_e319 + _e320) - _e322);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e324 = axis;
        if (_e324 < 3i) {
            let _e326 = axis;
            let _e328 = (*r)[_e326];
            if (abs(_e328) >= 0.000001f) {
                let _e331 = t;
                let _e332 = axis;
                let _e334 = low[_e332];
                let _e335 = axis;
                let _e337 = (*r)[_e335];
                let _e339 = axis;
                let _e341 = high[_e339];
                let _e342 = axis;
                let _e344 = (*r)[_e342];
                t = min(_e331, max((_e334 / _e337), (_e341 / _e344)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e348 = axis;
            axis = (_e348 + 1i);
        }
    }
    let _e350 = t;
    if (_e350 < 100000000000000000000000000000f) {
        let _e352 = (*p_2);
        let _e353 = (*r);
        let _e354 = t;
        let _e358 = center;
        local_7 = ((_e352 + (_e353 * max(_e354, 0f))) - _e358);
    } else {
        let _e360 = (*r);
        local_7 = _e360;
    }
    let _e361 = local_7;
    return _e361;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e297 = (*i_2);
    let _e302 = unnamed.reflectionData[(4i + (2i * _e297))];
    shape = _e302;
    let _e303 = (*i_2);
    let _e308 = unnamed.reflectionData[(5i + (2i * _e303))];
    size = _e308;
    let _e309 = size;
    let _e311 = (*p_3);
    let _e312 = shape;
    inside_2 = (_e309.xyz - abs((_e311 - _e312.xyz)));
    let _e318 = inside_2[0u];
    let _e320 = inside_2[1u];
    let _e322 = inside_2[2u];
    margin = min(_e318, min(_e320, _e322));
    let _e325 = margin;
    if (_e325 <= 0f) {
        return 0f;
    }
    let _e328 = shape[3u];
    if (_e328 > 0f) {
        let _e330 = margin;
        let _e332 = shape[3u];
        local_8 = min((_e330 / _e332), 1f);
    } else {
        local_8 = 1f;
    }
    let _e335 = local_8;
    return _e335;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e294 = unnamed.bakedLight[0i];
    let _e297 = (*x);
    let _e298 = (*y);
    let _e301 = textureLoad(environmentMapTexture, (vec2<i32>(_e294.xy) + vec2<i32>(_e297, _e298)), 0i);
    return _e301;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e293 = (*d_2);
    a_1 = abs(_e293);
    let _e295 = (*d_2);
    let _e298 = a_1[0u];
    let _e300 = a_1[1u];
    let _e303 = a_1[2u];
    p_4 = (_e295.xy / vec2(((_e298 + _e300) + _e303)));
    let _e308 = (*d_2)[2u];
    if (_e308 < 0f) {
        let _e310 = p_4;
        let _e316 = p_4[0u];
        let _e320 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e310.yx)) * vec2<f32>(select(-1f, 1f, (_e316 >= 0f)), select(-1f, 1f, (_e320 >= 0f))));
    }
    let _e325 = p_4;
    return ((_e325 * 0.5f) + vec2(0.5f));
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

    let _e338 = unnamed.bakedLight[3i];
    count_1 = vec3<i32>(_e338.xyz);
    let _e342 = count_1[0u];
    if (_e342 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e346 = unnamed.bakedLight[2i];
    spacing = _e346.xyz;
    let _e348 = count_1;
    last = vec3<f32>((_e348 - vec3(1i)));
    let _e352 = world;
    let _e355 = unnamed.bakedLight[1i];
    let _e358 = spacing;
    cell = ((_e352 - _e355.xyz) / _e358);
    let _e360 = cell;
    let _e362 = cell;
    let _e363 = last;
    beyond = max(max(-(_e360), (_e362 - _e363)), vec3<f32>(0f, 0f, 0f));
    let _e368 = beyond[0u];
    let _e370 = beyond[1u];
    let _e372 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e368, max(_e370, _e372)))), 1f);
    let _e378 = inside_3;
    if (_e378 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e381 = spacing[0u];
    let _e383 = spacing[1u];
    let _e385 = spacing[2u];
    nearest = min(_e381, min(_e383, _e385));
    let _e388 = world;
    let _e389 = (*n_3);
    let _e391 = (*v_1);
    let _e395 = nearest;
    from_ = (_e388 + ((((_e389 * 0.6f) + (_e391 * 0.4f)) * 0.25f) * _e395));
    let _e398 = cell;
    let _e400 = last;
    low_1 = vec3<i32>(clamp(floor(_e398), vec3<f32>(0f, 0f, 0f), _e400));
    let _e403 = cell;
    let _e404 = low_1;
    part = clamp((_e403 - vec3<f32>(_e404)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e411 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e411) / 8i);
    let _e414 = (*n_3);
    across = vec4<f32>(1f, _e414.x, _e414.y, _e414.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e419 = i_3;
        if (_e419 < 8i) {
            let _e421 = i_3;
            let _e423 = i_3;
            let _e427 = i_3;
            corner = vec3<i32>((_e421 & 1i), ((_e423 >> u32(1i)) & 1i), (_e427 >> u32(2i)));
            let _e431 = part;
            let _e434 = part;
            let _e435 = corner;
            share = mix((vec3(1f) - _e431), _e434, vec3<f32>(_e435));
            let _e439 = share[0u];
            let _e441 = share[1u];
            let _e444 = share[2u];
            weight = ((_e439 * _e441) * _e444);
            let _e446 = weight;
            if (_e446 < 0.0001f) {
                continue;
            }
            let _e448 = low_1;
            let _e449 = corner;
            let _e451 = count_1;
            at_2 = min((_e448 + _e449), (_e451 - vec3(1i)));
            let _e456 = at_2[2u];
            let _e458 = count_1[1u];
            let _e461 = at_2[1u];
            let _e464 = count_1[0u];
            let _e467 = at_2[0u];
            index = ((((_e456 * _e458) + _e461) * _e464) + _e467);
            let _e469 = index;
            let _e470 = columns;
            x_1 = ((_e469 - (i32(floor((f32(_e469) / f32(_e470)))) * _e470)) * 8i);
            let _e482 = unnamed.bakedLight[1i][3u];
            let _e484 = index;
            let _e485 = columns;
            y_1 = (i32(_e482) + ((_e484 / _e485) * 9i));
            let _e491 = unnamed.bakedLight[1i];
            let _e493 = at_2;
            let _e495 = spacing;
            probe = (_e491.xyz + (vec3<f32>(_e493) * _e495));
            let _e498 = probe;
            let _e499 = world;
            param_26 = (_e498 - _e499);
            let _e501 = (*n_3);
            param_27 = _e501;
            let _e502 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
            let _e503 = (*n_3);
            facing = ((0.5f * dot(_e502, _e503)) + 0.5f);
            let _e507 = facing;
            let _e508 = facing;
            let _e511 = weight;
            weight = (_e511 * ((_e507 * _e508) + 0.05f));
            let _e513 = from_;
            let _e514 = probe;
            away_1 = (_e513 - _e514);
            let _e516 = away_1;
            range = length(_e516);
            let _e518 = x_1;
            let _e520 = y_1;
            let _e526 = away_1;
            param_28 = _e526;
            let _e527 = (*n_3);
            param_29 = _e527;
            let _e528 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_28), (&param_29));
            param_30 = _e528;
            let _e529 = octahedral_u0028_vf3_u003b((&param_30));
            tile = ((vec2<f32>(f32(_e518), f32((_e520 + 1i))) + vec2(1f)) + (_e529 * 6f));
            let _e534 = unnamed.bakedLight[0i];
            let _e536 = tile;
            let _e538 = textureDimensions(environmentMapTexture, 0i);
            let _e542 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e534.xy + _e536) / vec2<f32>(vec2<i32>(_e538))), 0f);
            moments = _e542.xy;
            let _e544 = range;
            let _e546 = moments[0u];
            if (_e544 > _e546) {
                let _e549 = moments[1u];
                let _e551 = moments[0u];
                let _e553 = moments[0u];
                variance = abs((_e549 - (_e551 * _e553)));
                let _e557 = range;
                let _e559 = moments[0u];
                past = (_e557 - _e559);
                let _e561 = variance;
                let _e562 = variance;
                let _e563 = past;
                let _e564 = past;
                seen = (_e561 / max((_e562 + (_e563 * _e564)), 0.00000001f));
                let _e569 = seen;
                let _e570 = seen;
                let _e572 = seen;
                let _e575 = weight;
                weight = (_e575 * max(((_e569 * _e570) * _e572), 0.0001f));
            }
            let _e577 = x_1;
            param_31 = (_e577 + 3i);
            let _e579 = y_1;
            param_32 = _e579;
            let _e580 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_31), (&param_32));
            if (_e580.x < 0.5f) {
                let _e583 = weight;
                weight = (_e583 * 0.001f);
            }
            let _e585 = weight;
            let _e586 = x_1;
            param_33 = _e586;
            let _e587 = y_1;
            param_34 = _e587;
            let _e588 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_33), (&param_34));
            let _e589 = across;
            let _e591 = x_1;
            param_35 = (_e591 + 1i);
            let _e593 = y_1;
            param_36 = _e593;
            let _e594 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_35), (&param_36));
            let _e595 = across;
            let _e597 = x_1;
            param_37 = (_e597 + 2i);
            let _e599 = y_1;
            param_38 = _e599;
            let _e600 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_37), (&param_38));
            let _e601 = across;
            let _e606 = light_3;
            light_3 = (_e606 + (max(vec3<f32>(dot(_e588, _e589), dot(_e594, _e595), dot(_e600, _e601)), vec3<f32>(0f, 0f, 0f)) * _e585));
            let _e608 = weight;
            let _e609 = total;
            total = (_e609 + _e608);
            continue;
        } else {
            break;
        }
        continuing {
            let _e611 = i_3;
            i_3 = (_e611 + 1i);
        }
    }
    let _e613 = light_3;
    let _e614 = total;
    let _e617 = (_e613 / vec3(max(_e614, 0.000000000001f)));
    let _e618 = inside_3;
    return vec4<f32>(_e617.x, _e617.y, _e617.z, _e618);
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
    let _e306 = unnamed.bakedLight[0i][2u];
    width = i32(_e306);
    let _e308 = chart;
    let _e309 = width;
    let _e320 = unnamed.bakedLight[2i][3u];
    let _e322 = chart;
    let _e323 = width;
    param_39 = (_e308 - (i32(floor((f32(_e308) / f32(_e309)))) * _e309));
    param_40 = (i32(_e320) + (_e322 / _e323));
    let _e326 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_39), (&param_40));
    place = _e326;
    let _e329 = unnamed.bakedLight[0i];
    let _e331 = place;
    let _e336 = place;
    at_3 = (((_e329.xy + _e331.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e336.zw - vec2(1f))));
    let _e342 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e342));
    let _e345 = at_3;
    let _e346 = size_1;
    let _e348 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e345 / _e346), 0f);
    light_4 = _e348.xyz;
    let _e350 = at_3;
    let _e354 = unnamed.bakedLight[0i][3u];
    let _e357 = size_1;
    let _e359 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e350 + vec2<f32>(0f, _e354)) / _e357), 0f);
    from_1 = _e359.xyz;
    let _e361 = from_1;
    let _e362 = surfaceNormal;
    param_41 = _e362;
    let _e363 = (*n_4);
    param_42 = _e363;
    let _e364 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_41), (&param_42));
    flatLight = (1f + max(dot(_e361, _e364), 0f));
    let _e368 = light_4;
    let _e369 = from_1;
    let _e370 = (*n_4);
    let _e373 = flatLight;
    return (_e368 * clamp(((1f + dot(_e369, _e370)) / _e373), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var phi_4983_: bool;

    phi_4983_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e300 = unnamed.bakedLight[0i][2u];
        phi_4983_ = (_e300 < 0.5f);
    }
    let _e303 = phi_4983_;
    if _e303 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e306 = unnamed.skyLight[1i];
    let _e307 = _e306.xyz;
    if false {
        let _e312 = (*n_5);
        param_43 = _e312;
        let _e313 = lightmapLight_u0028_vf3_u003b((&param_43));
        local_9 = vec4<f32>(_e313.x, _e313.y, _e313.z, 1f);
    } else {
        let _e318 = (*n_5);
        param_44 = _e318;
        let _e319 = (*v_2);
        param_45 = _e319;
        let _e320 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_44), (&param_45));
        local_9 = _e320;
    }
    let _e321 = local_9;
    return (vec4<f32>(_e307.x, _e307.y, _e307.z, 1f) * _e321);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4472_: bool;

    phi_4472_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e294 = unnamed.reflectionData[3i][0u];
        phi_4472_ = (_e294 < 0.5f);
    }
    let _e297 = phi_4472_;
    if _e297 {
        return 1f;
    }
    let _e298 = gl_FragCoord_1;
    let _e301 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e298.xy), 0i);
    return _e301.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e292 = (*ndc_1);
    uv_2 = ((_e292.xy * 0.5f) + vec2(0.5f));
    let _e298 = uv_2[1u];
    uv_2[1u] = (1f - _e298);
    let _e301 = uv_2;
    return _e301;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var f_1: f32;
    var t_1: f32;
    var q_1: vec3<f32>;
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
    var phi_3877_: bool;
    var phi_3884_: bool;
    var phi_3892_: bool;
    var phi_3899_: bool;
    var phi_4003_: bool;
    var phi_4024_: bool;

    let _e345 = unnamed.reflectionData[0i];
    settings = _e345;
    let _e348 = unnamed.reflectionData[1i];
    history = _e348;
    phi_3877_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e353 = unnamed.reflectionData[3i][1u];
        phi_3877_ = (_e353 < 0.5f);
    }
    let _e356 = phi_3877_;
    phi_3884_ = _e356;
    if !(_e356) {
        let _e359 = history[2u];
        phi_3884_ = (_e359 < 0.5f);
    }
    let _e362 = phi_3884_;
    phi_3892_ = _e362;
    if !(_e362) {
        let _e364 = (*roughness_2);
        let _e366 = history[0u];
        phi_3892_ = (_e364 >= _e366);
    }
    let _e369 = phi_3892_;
    phi_3899_ = _e369;
    if !(_e369) {
        let _e372 = settings[0u];
        phi_3899_ = (_e372 <= 0f);
    }
    let _e375 = phi_3899_;
    if _e375 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e376 = (*v_3);
    let _e378 = (*n_6);
    r_1 = reflect(-(_e376), _e378);
    let _e381 = settings[1u];
    reach_1 = _e381;
    let _e383 = settings[3u];
    thickness = _e383;
    let _e385 = settings[2u];
    steps = i32(_e385);
    let _e388 = unnamed_1.camera;
    let _e390 = world;
    eyeDistance = distance(_e388.xyz, _e390);
    let _e392 = world;
    let _e393 = (*n_6);
    let _e394 = eyeDistance;
    start = (_e392 + (_e393 * max(0.01f, (0.002f * _e394))));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e399 = k;
        if (_e399 <= 64i) {
            let _e401 = k;
            let _e402 = steps;
            if (_e401 > _e402) {
                break;
            }
            let _e404 = k;
            let _e406 = steps;
            f_1 = (f32(_e404) / f32(_e406));
            let _e409 = reach_1;
            let _e410 = f_1;
            let _e412 = f_1;
            t_1 = ((_e409 * _e410) * _e412);
            let _e414 = start;
            let _e415 = r_1;
            let _e416 = t_1;
            q_1 = (_e414 + (_e415 * _e416));
            let _e421 = unnamed.reflectionMatrices[0i];
            let _e422 = q_1;
            clip = (_e421 * vec4<f32>(_e422.x, _e422.y, _e422.z, 1f));
            let _e429 = clip[3u];
            if (_e429 <= 0f) {
                break;
            }
            let _e431 = clip;
            let _e434 = clip[3u];
            ndc_2 = (_e431.xyz / vec3(_e434));
            let _e437 = ndc_2;
            let _e441 = any((abs(_e437.xy) > vec2<f32>(1f, 1f)));
            phi_4003_ = _e441;
            if !(_e441) {
                let _e444 = ndc_2[2u];
                phi_4003_ = (_e444 > 1f);
            }
            let _e447 = phi_4003_;
            if _e447 {
                break;
            }
            let _e448 = ndc_2;
            param_46 = _e448;
            let _e449 = historyUV_u0028_vf3_u003b((&param_46));
            let _e450 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e449, 0f);
            d_3 = _e450.x;
            let _e452 = d_3;
            let _e453 = (_e452 < 0.9999998f);
            phi_4024_ = _e453;
            if _e453 {
                let _e454 = d_3;
                let _e456 = ndc_2[2u];
                phi_4024_ = (_e454 < _e456);
            }
            let _e459 = phi_4024_;
            if _e459 {
                let _e462 = unnamed.reflectionMatrices[1i];
                let _e463 = ndc_2;
                let _e464 = _e463.xy;
                let _e465 = d_3;
                h_1 = (_e462 * vec4<f32>(_e464.x, _e464.y, _e465, 1f));
                let _e471 = unnamed_1.camera;
                let _e473 = q_1;
                let _e476 = unnamed_1.camera;
                let _e478 = h_1;
                let _e481 = h_1[3u];
                gap_1 = (distance(_e471.xyz, _e473) - distance(_e476.xyz, (_e478.xyz / vec3(_e481))));
                let _e486 = gap_1;
                let _e487 = thickness;
                let _e488 = t_1;
                let _e489 = last_1;
                if (_e486 < (_e487 + (_e488 - _e489))) {
                    let _e493 = t_1;
                    found = _e493;
                    break;
                }
            }
            let _e494 = t_1;
            last_1 = _e494;
            continue;
        } else {
            break;
        }
        continuing {
            let _e495 = k;
            k = (_e495 + 1i);
        }
    }
    let _e497 = found;
    if (_e497 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e499 = last_1;
    lo_2 = _e499;
    let _e500 = found;
    hi_2 = _e500;
    k_1 = 0i;
    loop {
        let _e501 = k_1;
        if (_e501 < 6i) {
            let _e503 = lo_2;
            let _e504 = hi_2;
            mid = (0.5f * (_e503 + _e504));
            let _e509 = unnamed.reflectionMatrices[0i];
            let _e510 = start;
            let _e511 = r_1;
            let _e512 = mid;
            let _e514 = (_e510 + (_e511 * _e512));
            clip_1 = (_e509 * vec4<f32>(_e514.x, _e514.y, _e514.z, 1f));
            let _e520 = clip_1;
            let _e523 = clip_1[3u];
            ndc_3 = (_e520.xyz / vec3(_e523));
            let _e526 = ndc_3;
            param_47 = _e526;
            let _e527 = historyUV_u0028_vf3_u003b((&param_47));
            let _e528 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e527, 0f);
            d_4 = _e528.x;
            let _e530 = d_4;
            let _e532 = ndc_3[2u];
            if (_e530 < _e532) {
                let _e534 = mid;
                hi_2 = _e534;
            } else {
                let _e535 = mid;
                lo_2 = _e535;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e536 = k_1;
            k_1 = (_e536 + 1i);
        }
    }
    let _e540 = unnamed.reflectionMatrices[0i];
    let _e541 = start;
    let _e542 = r_1;
    let _e543 = hi_2;
    let _e545 = (_e541 + (_e542 * _e543));
    clip_2 = (_e540 * vec4<f32>(_e545.x, _e545.y, _e545.z, 1f));
    let _e551 = clip_2;
    let _e554 = clip_2[3u];
    ndc_4 = (_e551.xyz / vec3(_e554));
    let _e557 = ndc_4;
    param_48 = _e557;
    let _e558 = historyUV_u0028_vf3_u003b((&param_48));
    uv_3 = _e558;
    let _e559 = uv_3;
    let _e560 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e559, 0f);
    d_5 = _e560.x;
    let _e562 = d_5;
    if (_e562 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e566 = unnamed.reflectionMatrices[1i];
    let _e567 = ndc_4;
    let _e568 = _e567.xy;
    let _e569 = d_5;
    h_2 = (_e566 * vec4<f32>(_e568.x, _e568.y, _e569, 1f));
    let _e574 = h_2;
    let _e577 = h_2[3u];
    hit_1 = (_e574.xyz / vec3(_e577));
    let _e582 = unnamed.reflectionMatrices[2i];
    let _e583 = hit_1;
    before = (_e582 * vec4<f32>(_e583.x, _e583.y, _e583.z, 1f));
    let _e590 = before[3u];
    if (_e590 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e592 = before;
    let _e595 = before[3u];
    previous = (_e592.xyz / vec3(_e595));
    let _e598 = previous;
    if any((abs(_e598.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e603 = previous;
    param_49 = _e603;
    let _e604 = historyUV_u0028_vf3_u003b((&param_49));
    back = _e604;
    let _e605 = back;
    let _e606 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e605, 0f);
    pd = _e606.x;
    let _e608 = pd;
    if (_e608 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e612 = unnamed.reflectionMatrices[3i];
    let _e613 = previous;
    let _e614 = _e613.xy;
    let _e615 = pd;
    ph = (_e612 * vec4<f32>(_e614.x, _e614.y, _e615, 1f));
    let _e620 = thickness;
    let _e623 = unnamed_1.camera;
    let _e625 = hit_1;
    tolerance = max((0.5f * _e620), (0.02f * distance(_e623.xyz, _e625)));
    let _e629 = ph;
    let _e632 = ph[3u];
    let _e635 = hit_1;
    let _e637 = tolerance;
    if (distance((_e629.xyz / vec3(_e632)), _e635) > _e637) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e639 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e639));
    let _e642 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e642));
    let _e647 = back;
    let _e648 = size_2;
    let _e651 = limit;
    let _e653 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e647, (vec2(0.5f) / _e648), _e651), 0f);
    c_5 = _e653.xyz;
    let _e655 = (*roughness_2);
    let _e656 = (*roughness_2);
    let _e658 = hi_2;
    let _e661 = unnamed_1.camera;
    let _e663 = hit_1;
    spread = min((((_e655 * _e656) * _e658) / max(distance(_e661.xyz, _e663), 0.1f)), 0.05f);
    let _e668 = spread;
    let _e670 = size_2[1u];
    if ((_e668 * _e670) >= 1f) {
        let _e673 = spread;
        let _e675 = size_2[1u];
        let _e678 = size_2[0u];
        let _e680 = spread;
        o = vec2<f32>(((_e673 * _e675) / _e678), _e680);
        let _e682 = back;
        let _e683 = o;
        let _e685 = size_2;
        let _e688 = limit;
        let _e690 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e682 + _e683), (vec2(0.5f) / _e685), _e688), 0f);
        let _e692 = c_5;
        c_5 = (_e692 + _e690.xyz);
        let _e694 = back;
        let _e695 = o;
        let _e697 = size_2;
        let _e700 = limit;
        let _e702 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e694 - _e695), (vec2(0.5f) / _e697), _e700), 0f);
        let _e704 = c_5;
        c_5 = (_e704 + _e702.xyz);
        let _e706 = back;
        let _e708 = o[0u];
        let _e710 = o[1u];
        let _e714 = size_2;
        let _e717 = limit;
        let _e719 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e706 + vec2<f32>(_e708, -(_e710))), (vec2(0.5f) / _e714), _e717), 0f);
        let _e721 = c_5;
        c_5 = (_e721 + _e719.xyz);
        let _e723 = back;
        let _e725 = o[0u];
        let _e728 = o[1u];
        let _e731 = size_2;
        let _e734 = limit;
        let _e736 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e723 + vec2<f32>(-(_e725), _e728)), (vec2(0.5f) / _e731), _e734), 0f);
        let _e738 = c_5;
        c_5 = (_e738 + _e736.xyz);
        let _e740 = c_5;
        c_5 = (_e740 * 0.2f);
    }
    let _e743 = surfaceMode[1u];
    if (_e743 < 0.5f) {
        let _e745 = c_5;
        param_50 = _e745;
        let _e746 = srgbToLinear_u0028_vf3_u003b((&param_50));
        c_5 = _e746;
    }
    let _e749 = unnamed_1.sun[3u];
    let _e751 = c_5;
    c_5 = (_e751 / vec3(max(_e749, 0.000001f)));
    let _e754 = uv_3;
    let _e755 = uv_3;
    let _e759 = back;
    let _e760 = back;
    edge_1 = min(min(_e754, (vec2(1f) - _e755)), min(_e759, (vec2(1f) - _e760)));
    let _e766 = edge_1[0u];
    let _e768 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e766, _e768));
    let _e771 = hi_2;
    let _e772 = reach_1;
    let _e776 = confidence;
    confidence = (_e776 * (1f - smoothstep(0.75f, 1f, (_e771 / _e772))));
    let _e779 = history[0u];
    let _e782 = history[0u];
    let _e783 = (*roughness_2);
    let _e786 = confidence;
    confidence = (_e786 * (1f - smoothstep((0.7f * _e779), _e782, _e783)));
    let _e788 = r_1;
    let _e789 = (*v_3);
    let _e793 = confidence;
    confidence = (_e793 * (1f - smoothstep(0.55f, 0.9f, dot(_e788, _e789))));
    let _e795 = c_5;
    let _e796 = max(_e795, vec3<f32>(0f, 0f, 0f));
    let _e797 = confidence;
    let _e799 = settings[0u];
    return vec4<f32>(_e796.x, _e796.y, _e796.z, (_e797 * _e799));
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

    let _e360 = unnamed.localLights[0i][1u];
    intensity = _e360;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e361 = (*n_7);
    param_51 = _e361;
    let _e362 = (*v_4);
    param_52 = _e362;
    let _e363 = (*roughness_3);
    param_53 = _e363;
    let _e364 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_51), (&param_52), (&param_53));
    traced = _e364;
    let _e365 = screenOcclusion_u0028_();
    let _e366 = (*ao_1);
    (*ao_1) = (_e366 * _e365);
    let _e368 = (*n_7);
    param_54 = _e368;
    let _e369 = (*v_4);
    param_55 = _e369;
    let _e370 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
    baked = _e370;
    let _e371 = intensity;
    if (_e371 < 0f) {
        let _e373 = baked;
        let _e376 = baked[3u];
        let _e379 = (*base_2);
        let _e381 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e373.xyz, vec3(_e376)) * _e379) * (1f - _e381));
        let _e385 = traced[3u];
        if (_e385 > 0f) {
            let _e387 = (*n_7);
            let _e388 = (*v_4);
            nv = clamp(dot(_e387, _e388), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e391 = (*roughness_3);
            let _e392 = c0_;
            let _e394 = c1_;
            q_2 = ((_e392 * _e391) + _e394);
            let _e397 = q_2[0u];
            let _e399 = q_2[0u];
            let _e401 = nv;
            let _e406 = q_2[0u];
            let _e409 = q_2[1u];
            a004_ = ((min((_e397 * _e399), exp2((-9.28f * _e401))) * _e406) + _e409);
            let _e411 = a004_;
            let _e413 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e411) + _e413.zw);
            let _e416 = traced;
            let _e419 = traced[3u];
            let _e421 = (*base_2);
            let _e422 = (*metallic_1);
            let _e426 = ab[0u];
            let _e429 = ab[1u];
            let _e433 = (*ao_1);
            (*reflection_1) = (((_e416.xyz * _e419) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e421, vec3(_e422)) * _e426) + vec3(_e429))) * _e433);
        }
        let _e435 = ambient;
        let _e436 = (*ao_1);
        let _e438 = (*reflection_1);
        return ((_e435 * _e436) + _e438);
    }
    let _e443 = unnamed.reflectionData[2i][1u];
    layers = max(_e443, 1f);
    let _e445 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e445));
    let _e448 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e448).x) / 6f);
    let _e456 = unnamed.bakedLight[3i][3u];
    if (_e456 > 0f) {
        let _e461 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e461;
        let _e462 = textureDimensions(environmentMapTexture, 0i);
        let _e465 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e462)) / vec2(_e465));
    }
    let _e468 = (*v_4);
    let _e470 = (*n_7);
    r_2 = reflect(-(_e468), _e470);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e475 = unnamed.reflectionData[2i][0u];
    probes = i32(_e475);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e477 = i_4;
        if (_e477 < 4i) {
            let _e479 = i_4;
            let _e480 = probes;
            let _e482 = rest;
            if ((_e479 >= _e480) || (_e482 <= 0f)) {
                break;
            }
            let _e485 = i_4;
            param_56 = _e485;
            let _e486 = world;
            param_57 = _e486;
            let _e487 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_56), (&param_57));
            let _e488 = rest;
            w = min(_e487, _e488);
            let _e490 = w;
            if (_e490 <= 0f) {
                continue;
            }
            let _e492 = w;
            let _e493 = i_4;
            let _e499 = unnamed.reflectionData[(5i + (2i * _e493))][3u];
            scale = (_e492 * _e499);
            let _e501 = scale;
            let _e502 = i_4;
            param_58 = _e502;
            let _e503 = world;
            param_59 = _e503;
            let _e504 = r_2;
            param_60 = _e504;
            let _e505 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_58), (&param_59), (&param_60));
            param_61 = _e505;
            let _e506 = pitch_3;
            param_62 = _e506;
            let _e507 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_61), (&param_62));
            let _e508 = i_4;
            param_63 = _e507;
            param_64 = f32((_e508 + 1i));
            let _e511 = (*roughness_3);
            param_65 = _e511;
            let _e512 = grid_2;
            param_66 = _e512;
            let _e513 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_63), (&param_64), (&param_65), (&param_66));
            let _e515 = prefiltered;
            prefiltered = (_e515 + (_e513 * _e501));
            let _e517 = scale;
            let _e518 = (*n_7);
            param_67 = _e518;
            let _e519 = pitch_3;
            param_68 = _e519;
            let _e520 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_67), (&param_68));
            let _e521 = i_4;
            param_69 = _e520;
            param_70 = f32((_e521 + 1i));
            let _e524 = grid_2;
            param_71 = _e524;
            let _e525 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_69), (&param_70), (&param_71));
            let _e527 = irradianceOverPi;
            irradianceOverPi = (_e527 + (_e525 * _e517));
            let _e529 = w;
            let _e530 = rest;
            rest = (_e530 - _e529);
            continue;
        } else {
            break;
        }
        continuing {
            let _e532 = i_4;
            i_4 = (_e532 + 1i);
        }
    }
    let _e534 = rest;
    if (_e534 > 0f) {
        let _e536 = rest;
        let _e537 = intensity;
        let _e539 = r_2;
        param_72 = _e539;
        let _e540 = pitch_3;
        param_73 = _e540;
        let _e541 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
        param_74 = _e541;
        param_75 = 0f;
        let _e542 = (*roughness_3);
        param_76 = _e542;
        let _e543 = grid_2;
        param_77 = _e543;
        let _e544 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
        let _e546 = prefiltered;
        prefiltered = (_e546 + (_e544 * (_e536 * _e537)));
        let _e548 = rest;
        let _e549 = intensity;
        let _e551 = (*n_7);
        param_78 = _e551;
        let _e552 = pitch_3;
        param_79 = _e552;
        let _e553 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
        param_80 = _e553;
        param_81 = 0f;
        let _e554 = grid_2;
        param_82 = _e554;
        let _e555 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
        let _e557 = irradianceOverPi;
        irradianceOverPi = (_e557 + (_e555 * (_e548 * _e549)));
    }
    let _e560 = baked[3u];
    if (_e560 > 0f) {
        let _e562 = baked;
        let _e565 = irradianceOverPi;
        dark = min(1f, (dot(_e562.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e565, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e570 = dark;
        let _e572 = baked[3u];
        let _e574 = prefiltered;
        prefiltered = (_e574 * mix(1f, _e570, _e572));
        let _e576 = irradianceOverPi;
        let _e577 = baked;
        let _e580 = baked[3u];
        irradianceOverPi = mix(_e576, _e577.xyz, vec3(_e580));
    }
    let _e583 = prefiltered;
    let _e584 = traced;
    let _e587 = traced[3u];
    prefiltered = mix(_e583, _e584.xyz, vec3(_e587));
    let _e590 = (*n_7);
    let _e591 = (*v_4);
    let _e594 = (*roughness_3);
    param_83 = vec2<f32>(clamp(dot(_e590, _e591), 0f, 1f), _e594);
    let _e596 = pitch_3;
    param_84 = _e596;
    let _e597 = innerTile_u0028_vf2_u003b_f1_u003b((&param_83), (&param_84));
    lut = _e597;
    let _e598 = lut;
    let _e600 = grid_2;
    let _e602 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e598 + vec2<f32>(0f, 7f)) / _e600), 0f);
    ab_1 = _e602.xy;
    let _e604 = (*base_2);
    let _e605 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e604, vec3(_e605));
    let _e608 = f0_;
    let _e610 = ab_1[0u];
    let _e613 = ab_1[1u];
    f_2 = ((_e608 * _e610) + vec3(_e613));
    let _e616 = (*ao_1);
    let _e617 = prefiltered;
    let _e619 = f_2;
    (*reflection_1) = ((_e617 * _e616) * _e619);
    let _e621 = (*reflection_1);
    let _e622 = (*ao_1);
    let _e623 = irradianceOverPi;
    let _e625 = (*base_2);
    let _e627 = (*metallic_1);
    let _e630 = f_2;
    return (_e621 + ((((_e623 * _e622) * _e625) * (1f - _e627)) * (vec3(1f) - _e630)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_10: i32;
    var param_87: vec3<f32>;
    var clip_3: vec4<f32>;
    var p_5: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_3: vec2<f32>;
    var z: f32;
    var a_2: f32;
    var b: f32;
    var c_6: f32;
    var d_6: f32;
    var phi_2982_: bool;
    var phi_2993_: bool;

    let _e321 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e321));
    let _e324 = size_3;
    tile_1 = (_e324 / vec2<f32>(6f, 4f));
    let _e326 = (*distanceToLight);
    let _e329 = tile_1[0u];
    footprint = ((2f * _e326) / _e329);
    let _e331 = (*spot);
    if _e331 {
        let _e332 = (*outerCos);
        let _e333 = (*outerCos);
        let _e338 = (*outerCos);
        let _e342 = footprint;
        footprint = (_e342 * min(1f, (sqrt(max(0f, (1f - (_e332 * _e333)))) / max(0.001f, _e338))));
    }
    let _e344 = surfaceNormal;
    param_85 = _e344;
    param_86 = vec3<f32>(0f, 1f, 0f);
    let _e345 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_85), (&param_86));
    normal = _e345;
    let _e346 = normal;
    let _e347 = (*l);
    nl = dot(_e346, _e347);
    let _e349 = nl;
    if (_e349 < 0f) {
        let _e351 = normal;
        normal = -(_e351);
    }
    let _e353 = world;
    let _e354 = footprint;
    let _e355 = normal;
    let _e356 = nl;
    let _e357 = nl;
    let _e363 = (*l);
    receiver = (_e353 + (((_e355 * sqrt(max(0f, (1f - (_e356 * _e357))))) + (_e363 * 0.125f)) * _e354));
    let _e368 = (*spot);
    if _e368 {
        local_10 = 0i;
    } else {
        let _e369 = receiver;
        let _e370 = (*position);
        param_87 = (_e369 - _e370);
        let _e372 = pointFace_u0028_vf3_u003b((&param_87));
        local_10 = _e372;
    }
    let _e373 = local_10;
    face_3 = _e373;
    let _e374 = (*slot);
    let _e376 = face_3;
    let _e380 = unnamed.localMatrices[((6i * _e374) + _e376)];
    let _e381 = receiver;
    clip_3 = (_e380 * vec4<f32>(_e381.x, _e381.y, _e381.z, 1f));
    let _e388 = clip_3[3u];
    if (_e388 <= 0f) {
        return 1f;
    }
    let _e390 = clip_3;
    let _e393 = clip_3[3u];
    p_5 = (_e390.xyz / vec3(_e393));
    let _e397 = p_5[2u];
    let _e398 = (_e397 < 0f);
    phi_2982_ = _e398;
    if !(_e398) {
        let _e401 = p_5[2u];
        phi_2982_ = (_e401 > 1f);
    }
    let _e404 = phi_2982_;
    phi_2993_ = _e404;
    if !(_e404) {
        let _e406 = p_5;
        phi_2993_ = any((abs(_e406.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e412 = phi_2993_;
    if _e412 {
        return 1f;
    }
    let _e413 = p_5;
    uv_4 = ((_e413.xy * 0.5f) + vec2(0.5f));
    let _e419 = uv_4[1u];
    uv_4[1u] = (1f - _e419);
    let _e422 = uv_4;
    let _e423 = tile_1;
    texel_1 = ((_e422 * _e423) - vec2(0.5f));
    let _e427 = texel_1;
    first_1 = (floor(_e427) + vec2(0.5f));
    let _e431 = tile_1;
    let _e432 = face_3;
    let _e434 = (*slot);
    origin = (_e431 * vec2<f32>(f32(_e432), f32(_e434)));
    let _e438 = origin;
    let _e439 = first_1;
    let _e440 = tile_1;
    let _e445 = size_3;
    lo_3 = ((_e438 + clamp(_e439, vec2<f32>(0.5f, 0.5f), (_e440 - vec2(0.5f)))) / _e445);
    let _e447 = origin;
    let _e448 = first_1;
    let _e451 = tile_1;
    let _e456 = size_3;
    hi_3 = ((_e447 + clamp((_e448 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e451 - vec2(0.5f)))) / _e456);
    let _e458 = texel_1;
    f_3 = fract(_e458);
    let _e461 = p_5[2u];
    z = (_e461 - 0.0000005f);
    let _e463 = z;
    let _e464 = lo_3;
    let _e465 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e464, 0f);
    a_2 = step(_e463, _e465.x);
    let _e468 = z;
    let _e470 = hi_3[0u];
    let _e472 = lo_3[1u];
    let _e474 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e470, _e472), 0f);
    b = step(_e468, _e474.x);
    let _e477 = z;
    let _e479 = lo_3[0u];
    let _e481 = hi_3[1u];
    let _e483 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e479, _e481), 0f);
    c_6 = step(_e477, _e483.x);
    let _e486 = z;
    let _e487 = hi_3;
    let _e488 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e487, 0f);
    d_6 = step(_e486, _e488.x);
    let _e491 = a_2;
    let _e492 = b;
    let _e494 = f_3[0u];
    let _e496 = c_6;
    let _e497 = d_6;
    let _e499 = f_3[0u];
    let _e502 = f_3[1u];
    return mix(mix(_e491, _e492, _e494), mix(_e496, _e497, _e499), _e502);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e291 = (*index_1);
    let _e293 = (*index_1);
    let _e297 = textureLoad(localLightDataTexture, vec2<i32>((_e291 & 255i), (_e293 >> u32(8i))), 0i);
    return _e297;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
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
    var local_11: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e314 = (*v_5);
    let _e315 = (*l_1);
    param_88 = (_e314 + _e315);
    let _e317 = (*n_8);
    param_89 = _e317;
    let _e318 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_88), (&param_89));
    h_3 = _e318;
    let _e319 = (*n_8);
    let _e320 = (*l_1);
    nl_1 = clamp(dot(_e319, _e320), 0f, 1f);
    let _e323 = (*n_8);
    let _e324 = (*v_5);
    nv_1 = clamp(dot(_e323, _e324), 0f, 1f);
    let _e327 = (*n_8);
    let _e328 = h_3;
    nh = clamp(dot(_e327, _e328), 0f, 1f);
    let _e331 = (*v_5);
    let _e332 = h_3;
    vh = clamp(dot(_e331, _e332), 0f, 1f);
    let _e335 = (*roughness_4);
    let _e336 = (*roughness_4);
    alpha = (_e335 * _e336);
    let _e338 = alpha;
    let _e339 = alpha;
    a2_ = (_e338 * _e339);
    let _e341 = nh;
    let _e342 = nh;
    let _e345 = a2_;
    let _e346 = nh;
    let _e348 = nh;
    f_4 = ((1f - (_e341 * _e342)) + ((_e345 * _e346) * _e348));
    let _e351 = a2_;
    let _e352 = f_4;
    let _e354 = f_4;
    distribution = (_e351 / ((3.1415927f * _e352) * _e354));
    let _e357 = nl_1;
    let _e358 = nv_1;
    let _e359 = nv_1;
    let _e361 = a2_;
    let _e364 = a2_;
    let _e368 = nv_1;
    let _e369 = nl_1;
    let _e370 = nl_1;
    let _e372 = a2_;
    let _e375 = a2_;
    smith = ((_e357 * sqrt((((_e358 * _e359) * (1f - _e361)) + _e364))) + (_e368 * sqrt((((_e369 * _e370) * (1f - _e372)) + _e375))));
    let _e380 = smith;
    if (_e380 > 0f) {
        let _e382 = (*highlight);
        let _e383 = distribution;
        let _e385 = smith;
        local_11 = ((_e382 * _e383) * (0.5f / _e385));
    } else {
        local_11 = 0f;
    }
    let _e388 = local_11;
    specular = _e388;
    let _e389 = vh;
    schlick = pow((1f - _e389), 5f);
    let _e392 = (*base_3);
    let _e395 = specular;
    let _e397 = schlick;
    dielectric = mix((_e392 / vec3(3.1415927f)), vec3(_e395), vec3((0.04f + (0.96f * _e397))));
    let _e402 = (*base_3);
    let _e403 = schlick;
    let _e406 = specular;
    metal = (mix(_e402, vec3<f32>(1f, 1f, 1f), vec3(_e403)) * _e406);
    let _e408 = nl_1;
    let _e410 = dielectric;
    let _e411 = metal;
    let _e412 = (*metallic_2);
    return (mix(_e410, _e411, vec3(_e412)) * (3.1415927f * _e408));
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
    var local_12: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_6: f32;
    var offset: vec2<f32>;
    var q_3: vec2<f32>;
    var plane: f32;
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

    let _e350 = (*i_5);
    let _e353 = unnamed.cascadeTexels[_e350];
    texel_2 = _e353;
    let _e356 = unnamed.cascadeView[3u];
    count_2 = _e356;
    let _e357 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e357).y);
    let _e363 = unnamed.cascadeSettings[1u];
    let _e364 = texel_2;
    let _e365 = size_4;
    let _e368 = size_4;
    radius = max((_e363 / (_e364 * _e365)), (1.5f / _e368));
    let _e371 = (*i_5);
    let _e374 = unnamed.cascadeMatrices[_e371];
    m = _e374;
    let _e375 = m;
    let _e376 = (*p_6);
    let _e377 = (*n_9);
    let _e378 = texel_2;
    let _e381 = (_e376 + (_e377 * (1.4f * _e378)));
    c_7 = (_e375 * vec4<f32>(_e381.x, _e381.y, _e381.z, 1f));
    let _e387 = m;
    let _e388 = (*dpdx_);
    ex = (_e387 * vec4<f32>(_e388.x, _e388.y, _e388.z, 0f)).xyz;
    let _e395 = m;
    let _e396 = (*dpdy_);
    ey = (_e395 * vec4<f32>(_e396.x, _e396.y, _e396.z, 0f)).xyz;
    let _e403 = ex;
    ux = (_e403.xy * 0.5f);
    let _e406 = ey;
    uy = (_e406.xy * 0.5f);
    let _e409 = c_7;
    uv_5 = ((_e409.xy * 0.5f) + vec2(0.5f));
    let _e415 = uv_5[1u];
    uv_5[1u] = (1f - _e415);
    let _e419 = ux[1u];
    ux[1u] = -(_e419);
    let _e423 = uy[1u];
    uy[1u] = -(_e423);
    let _e427 = ux[0u];
    let _e429 = uy[1u];
    let _e432 = ux[1u];
    let _e434 = uy[0u];
    det = ((_e427 * _e429) - (_e432 * _e434));
    let _e437 = det;
    if (abs(_e437) > 0.00000000000001f) {
        let _e441 = ex[2u];
        let _e443 = uy[1u];
        let _e446 = ey[2u];
        let _e448 = ux[1u];
        let _e452 = ey[2u];
        let _e454 = ux[0u];
        let _e457 = ex[2u];
        let _e459 = uy[0u];
        let _e463 = det;
        local_12 = (vec2<f32>(((_e441 * _e443) - (_e446 * _e448)), ((_e452 * _e454) - (_e457 * _e459))) / vec2(_e463));
    } else {
        local_12 = vec2<f32>(0f, 0f);
    }
    let _e466 = local_12;
    slope = _e466;
    let _e467 = radius;
    let _e469 = texel_2;
    let _e471 = size_4;
    let _e473 = (*i_5);
    let _e476 = unnamed.cascadeDepths[_e473];
    limit_1 = ((((4f * _e467) * _e469) * _e471) / _e476);
    let _e479 = c_7[2u];
    let _e480 = texel_2;
    let _e482 = (*i_5);
    let _e485 = unnamed.cascadeDepths[_e482];
    let _e488 = slope;
    let _e490 = size_4;
    let _e492 = limit_1;
    z_1 = ((_e479 - ((0.6f * _e480) / _e485)) - min((length(_e488) / _e490), _e492));
    let _e495 = size_4;
    lo_4 = vec2((0.5f / _e495));
    let _e498 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e498);
    v_6 = 0f;
    let _e500 = radius;
    offset = (vec2<f32>(-0.326f, -0.406f) * _e500);
    let _e502 = uv_5;
    let _e503 = offset;
    let _e505 = lo_4;
    let _e506 = hi_4;
    q_3 = clamp((_e502 + _e503), _e505, _e506);
    let _e508 = z_1;
    let _e509 = slope;
    let _e510 = offset;
    let _e512 = limit_1;
    let _e514 = limit_1;
    plane = (_e508 + clamp(dot(_e509, _e510), -(_e512), _e514));
    let _e517 = plane;
    let _e518 = (*i_5);
    let _e521 = q_3[0u];
    let _e523 = count_2;
    let _e526 = q_3[1u];
    let _e528 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e518) + _e521) / _e523), _e526), 0f);
    let _e531 = v_6;
    v_6 = (_e531 + step(_e517, _e528.x));
    let _e533 = radius;
    offset_1 = (vec2<f32>(-0.84f, -0.074f) * _e533);
    let _e535 = uv_5;
    let _e536 = offset_1;
    let _e538 = lo_4;
    let _e539 = hi_4;
    q_4 = clamp((_e535 + _e536), _e538, _e539);
    let _e541 = z_1;
    let _e542 = slope;
    let _e543 = offset_1;
    let _e545 = limit_1;
    let _e547 = limit_1;
    plane_1 = (_e541 + clamp(dot(_e542, _e543), -(_e545), _e547));
    let _e550 = plane_1;
    let _e551 = (*i_5);
    let _e554 = q_4[0u];
    let _e556 = count_2;
    let _e559 = q_4[1u];
    let _e561 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e551) + _e554) / _e556), _e559), 0f);
    let _e564 = v_6;
    v_6 = (_e564 + step(_e550, _e561.x));
    let _e566 = radius;
    offset_2 = (vec2<f32>(-0.696f, 0.457f) * _e566);
    let _e568 = uv_5;
    let _e569 = offset_2;
    let _e571 = lo_4;
    let _e572 = hi_4;
    q_5 = clamp((_e568 + _e569), _e571, _e572);
    let _e574 = z_1;
    let _e575 = slope;
    let _e576 = offset_2;
    let _e578 = limit_1;
    let _e580 = limit_1;
    plane_2 = (_e574 + clamp(dot(_e575, _e576), -(_e578), _e580));
    let _e583 = plane_2;
    let _e584 = (*i_5);
    let _e587 = q_5[0u];
    let _e589 = count_2;
    let _e592 = q_5[1u];
    let _e594 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e584) + _e587) / _e589), _e592), 0f);
    let _e597 = v_6;
    v_6 = (_e597 + step(_e583, _e594.x));
    let _e599 = radius;
    offset_3 = (vec2<f32>(-0.203f, 0.621f) * _e599);
    let _e601 = uv_5;
    let _e602 = offset_3;
    let _e604 = lo_4;
    let _e605 = hi_4;
    q_6 = clamp((_e601 + _e602), _e604, _e605);
    let _e607 = z_1;
    let _e608 = slope;
    let _e609 = offset_3;
    let _e611 = limit_1;
    let _e613 = limit_1;
    plane_3 = (_e607 + clamp(dot(_e608, _e609), -(_e611), _e613));
    let _e616 = plane_3;
    let _e617 = (*i_5);
    let _e620 = q_6[0u];
    let _e622 = count_2;
    let _e625 = q_6[1u];
    let _e627 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e617) + _e620) / _e622), _e625), 0f);
    let _e630 = v_6;
    v_6 = (_e630 + step(_e616, _e627.x));
    let _e632 = radius;
    offset_4 = (vec2<f32>(0.962f, -0.195f) * _e632);
    let _e634 = uv_5;
    let _e635 = offset_4;
    let _e637 = lo_4;
    let _e638 = hi_4;
    q_7 = clamp((_e634 + _e635), _e637, _e638);
    let _e640 = z_1;
    let _e641 = slope;
    let _e642 = offset_4;
    let _e644 = limit_1;
    let _e646 = limit_1;
    plane_4 = (_e640 + clamp(dot(_e641, _e642), -(_e644), _e646));
    let _e649 = plane_4;
    let _e650 = (*i_5);
    let _e653 = q_7[0u];
    let _e655 = count_2;
    let _e658 = q_7[1u];
    let _e660 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e650) + _e653) / _e655), _e658), 0f);
    let _e663 = v_6;
    v_6 = (_e663 + step(_e649, _e660.x));
    let _e665 = radius;
    offset_5 = (vec2<f32>(0.473f, -0.48f) * _e665);
    let _e667 = uv_5;
    let _e668 = offset_5;
    let _e670 = lo_4;
    let _e671 = hi_4;
    q_8 = clamp((_e667 + _e668), _e670, _e671);
    let _e673 = z_1;
    let _e674 = slope;
    let _e675 = offset_5;
    let _e677 = limit_1;
    let _e679 = limit_1;
    plane_5 = (_e673 + clamp(dot(_e674, _e675), -(_e677), _e679));
    let _e682 = plane_5;
    let _e683 = (*i_5);
    let _e686 = q_8[0u];
    let _e688 = count_2;
    let _e691 = q_8[1u];
    let _e693 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e683) + _e686) / _e688), _e691), 0f);
    let _e696 = v_6;
    v_6 = (_e696 + step(_e682, _e693.x));
    let _e698 = radius;
    offset_6 = (vec2<f32>(0.519f, 0.767f) * _e698);
    let _e700 = uv_5;
    let _e701 = offset_6;
    let _e703 = lo_4;
    let _e704 = hi_4;
    q_9 = clamp((_e700 + _e701), _e703, _e704);
    let _e706 = z_1;
    let _e707 = slope;
    let _e708 = offset_6;
    let _e710 = limit_1;
    let _e712 = limit_1;
    plane_6 = (_e706 + clamp(dot(_e707, _e708), -(_e710), _e712));
    let _e715 = plane_6;
    let _e716 = (*i_5);
    let _e719 = q_9[0u];
    let _e721 = count_2;
    let _e724 = q_9[1u];
    let _e726 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e716) + _e719) / _e721), _e724), 0f);
    let _e729 = v_6;
    v_6 = (_e729 + step(_e715, _e726.x));
    let _e731 = radius;
    offset_7 = (vec2<f32>(0.185f, -0.893f) * _e731);
    let _e733 = uv_5;
    let _e734 = offset_7;
    let _e736 = lo_4;
    let _e737 = hi_4;
    q_10 = clamp((_e733 + _e734), _e736, _e737);
    let _e739 = z_1;
    let _e740 = slope;
    let _e741 = offset_7;
    let _e743 = limit_1;
    let _e745 = limit_1;
    plane_7 = (_e739 + clamp(dot(_e740, _e741), -(_e743), _e745));
    let _e748 = plane_7;
    let _e749 = (*i_5);
    let _e752 = q_10[0u];
    let _e754 = count_2;
    let _e757 = q_10[1u];
    let _e759 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e749) + _e752) / _e754), _e757), 0f);
    let _e762 = v_6;
    v_6 = (_e762 + step(_e748, _e759.x));
    let _e764 = radius;
    offset_8 = (vec2<f32>(0.507f, 0.064f) * _e764);
    let _e766 = uv_5;
    let _e767 = offset_8;
    let _e769 = lo_4;
    let _e770 = hi_4;
    q_11 = clamp((_e766 + _e767), _e769, _e770);
    let _e772 = z_1;
    let _e773 = slope;
    let _e774 = offset_8;
    let _e776 = limit_1;
    let _e778 = limit_1;
    plane_8 = (_e772 + clamp(dot(_e773, _e774), -(_e776), _e778));
    let _e781 = plane_8;
    let _e782 = (*i_5);
    let _e785 = q_11[0u];
    let _e787 = count_2;
    let _e790 = q_11[1u];
    let _e792 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e782) + _e785) / _e787), _e790), 0f);
    let _e795 = v_6;
    v_6 = (_e795 + step(_e781, _e792.x));
    let _e797 = radius;
    offset_9 = (vec2<f32>(0.896f, 0.412f) * _e797);
    let _e799 = uv_5;
    let _e800 = offset_9;
    let _e802 = lo_4;
    let _e803 = hi_4;
    q_12 = clamp((_e799 + _e800), _e802, _e803);
    let _e805 = z_1;
    let _e806 = slope;
    let _e807 = offset_9;
    let _e809 = limit_1;
    let _e811 = limit_1;
    plane_9 = (_e805 + clamp(dot(_e806, _e807), -(_e809), _e811));
    let _e814 = plane_9;
    let _e815 = (*i_5);
    let _e818 = q_12[0u];
    let _e820 = count_2;
    let _e823 = q_12[1u];
    let _e825 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e815) + _e818) / _e820), _e823), 0f);
    let _e828 = v_6;
    v_6 = (_e828 + step(_e814, _e825.x));
    let _e830 = radius;
    offset_10 = (vec2<f32>(-0.322f, -0.933f) * _e830);
    let _e832 = uv_5;
    let _e833 = offset_10;
    let _e835 = lo_4;
    let _e836 = hi_4;
    q_13 = clamp((_e832 + _e833), _e835, _e836);
    let _e838 = z_1;
    let _e839 = slope;
    let _e840 = offset_10;
    let _e842 = limit_1;
    let _e844 = limit_1;
    plane_10 = (_e838 + clamp(dot(_e839, _e840), -(_e842), _e844));
    let _e847 = plane_10;
    let _e848 = (*i_5);
    let _e851 = q_13[0u];
    let _e853 = count_2;
    let _e856 = q_13[1u];
    let _e858 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e848) + _e851) / _e853), _e856), 0f);
    let _e861 = v_6;
    v_6 = (_e861 + step(_e847, _e858.x));
    let _e863 = radius;
    offset_11 = (vec2<f32>(-0.792f, -0.598f) * _e863);
    let _e865 = uv_5;
    let _e866 = offset_11;
    let _e868 = lo_4;
    let _e869 = hi_4;
    q_14 = clamp((_e865 + _e866), _e868, _e869);
    let _e871 = z_1;
    let _e872 = slope;
    let _e873 = offset_11;
    let _e875 = limit_1;
    let _e877 = limit_1;
    plane_11 = (_e871 + clamp(dot(_e872, _e873), -(_e875), _e877));
    let _e880 = plane_11;
    let _e881 = (*i_5);
    let _e884 = q_14[0u];
    let _e886 = count_2;
    let _e889 = q_14[1u];
    let _e891 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e881) + _e884) / _e886), _e889), 0f);
    let _e894 = v_6;
    v_6 = (_e894 + step(_e880, _e891.x));
    let _e896 = v_6;
    return (_e896 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_7: f32;
    var param_90: i32;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_13: f32;
    var local_14: f32;
    var param_95: i32;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;

    let _e314 = (*p_7);
    let _e316 = unnamed_1.camera;
    let _e320 = unnamed.cascadeView;
    depth = dot((_e314 - _e316.xyz), _e320.xyz);
    let _e325 = unnamed.cascadeView[3u];
    count_3 = i32(_e325);
    let _e329 = unnamed.cascadeSettings[3u];
    previous_1 = _e329;
    i_6 = 0i;
    loop {
        let _e330 = i_6;
        if (_e330 < 4i) {
            let _e332 = i_6;
            let _e333 = count_3;
            if (_e332 >= _e333) {
                break;
            }
            let _e335 = i_6;
            let _e338 = unnamed.cascadeSplits[_e335];
            split = _e338;
            let _e339 = depth;
            let _e340 = split;
            if (_e339 <= _e340) {
                let _e342 = i_6;
                param_90 = _e342;
                let _e343 = (*p_7);
                param_91 = _e343;
                let _e344 = (*n_10);
                param_92 = _e344;
                let _e345 = (*dpdx_1);
                param_93 = _e345;
                let _e346 = (*dpdy_1);
                param_94 = _e346;
                let _e347 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                v_7 = _e347;
                let _e348 = split;
                let _e349 = previous_1;
                let _e353 = unnamed.cascadeSettings[0u];
                band = ((_e348 - _e349) * _e353);
                let _e355 = band;
                if (_e355 > 0f) {
                    let _e357 = split;
                    let _e358 = band;
                    let _e360 = split;
                    let _e361 = depth;
                    local_13 = smoothstep((_e357 - _e358), _e360, _e361);
                } else {
                    local_13 = 0f;
                }
                let _e363 = local_13;
                f_5 = _e363;
                let _e364 = f_5;
                if (_e364 > 0f) {
                    let _e366 = v_7;
                    let _e367 = i_6;
                    let _e369 = count_3;
                    if ((_e367 + 1i) < _e369) {
                        let _e371 = i_6;
                        param_95 = (_e371 + 1i);
                        let _e373 = (*p_7);
                        param_96 = _e373;
                        let _e374 = (*n_10);
                        param_97 = _e374;
                        let _e375 = (*dpdx_1);
                        param_98 = _e375;
                        let _e376 = (*dpdy_1);
                        param_99 = _e376;
                        let _e377 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_95), (&param_96), (&param_97), (&param_98), (&param_99));
                        local_14 = _e377;
                    } else {
                        local_14 = 1f;
                    }
                    let _e378 = local_14;
                    let _e379 = f_5;
                    v_7 = mix(_e366, _e378, _e379);
                }
                let _e381 = v_7;
                return _e381;
            }
            let _e382 = split;
            previous_1 = _e382;
            continue;
        } else {
            break;
        }
        continuing {
            let _e383 = i_6;
            i_6 = (_e383 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade: f32;
    var d_7: vec2<f32>;
    var z_2: f32;
    var v_8: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_396_: bool;
    var phi_403_: bool;

    let _e298 = (*p_8);
    let _e300 = (*p_8);
    edge_2 = min(_e298.xy, (vec2(1f) - _e300.xy));
    let _e306 = edge_2[0u];
    let _e308 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e306, _e308));
    let _e311 = fade;
    let _e312 = (_e311 == 0f);
    phi_396_ = _e312;
    if !(_e312) {
        let _e315 = (*p_8)[2u];
        phi_396_ = (_e315 < 0f);
    }
    let _e318 = phi_396_;
    phi_403_ = _e318;
    if !(_e318) {
        let _e321 = (*p_8)[2u];
        phi_403_ = (_e321 > 1f);
    }
    let _e324 = phi_403_;
    if _e324 {
        return 1f;
    }
    let _e325 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e325)));
    let _e331 = (*p_8)[2u];
    z_2 = (_e331 - 0.00024f);
    let _e333 = z_2;
    let _e334 = (*p_8);
    let _e336 = textureSample(shadowMapTexture, shadowMapSampler, _e334.xy);
    v_8 = step(_e333, _e336.x);
    let _e339 = d_7;
    a_3 = (_e339 * vec2<f32>(0.53f, 1.23f));
    let _e341 = d_7;
    b_1 = (_e341 * vec2<f32>(1.23f, -0.53f));
    let _e343 = z_2;
    let _e344 = (*p_8);
    let _e346 = a_3;
    let _e348 = textureSample(shadowMapTexture, shadowMapSampler, (_e344.xy + _e346));
    let _e351 = z_2;
    let _e352 = (*p_8);
    let _e354 = a_3;
    let _e356 = textureSample(shadowMapTexture, shadowMapSampler, (_e352.xy - _e354));
    let _e360 = v_8;
    v_8 = (_e360 + (step(_e343, _e348.x) + step(_e351, _e356.x)));
    let _e362 = z_2;
    let _e363 = (*p_8);
    let _e365 = b_1;
    let _e367 = textureSample(shadowMapTexture, shadowMapSampler, (_e363.xy + _e365));
    let _e370 = z_2;
    let _e371 = (*p_8);
    let _e373 = b_1;
    let _e375 = textureSample(shadowMapTexture, shadowMapSampler, (_e371.xy - _e373));
    let _e379 = v_8;
    v_8 = (_e379 + (step(_e362, _e367.x) + step(_e370, _e375.x)));
    let _e381 = v_8;
    let _e383 = fade;
    return mix(1f, (_e381 * 0.2f), _e383);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e292 = (*p_9);
    a_4 = fract((_e292.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e296 = a_4;
    let _e297 = a_4;
    let _e302 = a_4;
    a_4 = (_e302 + vec3(dot(_e296, (_e297.yzx + vec3(33.33f)))));
    let _e306 = a_4[0u];
    let _e308 = a_4[1u];
    let _e311 = a_4[2u];
    return fract(((_e306 + _e308) * _e311));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_15: vec2<f32>;
    var f_6: vec2<f32>;
    var param_100: vec2<f32>;
    var param_101: vec2<f32>;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;

    let _e297 = (*p_10);
    q_15 = floor(_e297);
    let _e299 = (*p_10);
    f_6 = fract(_e299);
    let _e301 = f_6;
    let _e302 = f_6;
    let _e304 = f_6;
    f_6 = ((_e301 * _e302) * (vec2(3f) - (_e304 * 2f)));
    let _e309 = q_15;
    param_100 = _e309;
    let _e310 = hash21_u0028_vf2_u003b((&param_100));
    let _e311 = q_15;
    param_101 = (_e311 + vec2<f32>(1f, 0f));
    let _e313 = hash21_u0028_vf2_u003b((&param_101));
    let _e315 = f_6[0u];
    let _e317 = q_15;
    param_102 = (_e317 + vec2<f32>(0f, 1f));
    let _e319 = hash21_u0028_vf2_u003b((&param_102));
    let _e320 = q_15;
    param_103 = (_e320 + vec2<f32>(1f, 1f));
    let _e322 = hash21_u0028_vf2_u003b((&param_103));
    let _e324 = f_6[0u];
    let _e327 = f_6[1u];
    return mix(mix(_e310, _e313, _e315), mix(_e319, _e322, _e324), _e327);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_11: f32;
    var param_104: vec2<f32>;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;

    let _e299 = (*xz);
    let _e300 = (*motion);
    let _e302 = (*time);
    let _e306 = (*motion)[2u];
    p_11 = ((_e299 - (_e300.xy * _e302)) / vec2(_e306));
    let _e309 = p_11;
    param_104 = _e309;
    let _e310 = noise2_u0028_vf2_u003b((&param_104));
    let _e312 = p_11;
    param_105 = ((_e312 * 2.03f) + vec2(7.1f));
    let _e316 = noise2_u0028_vf2_u003b((&param_105));
    let _e319 = p_11;
    param_106 = ((_e319 * 4.11f) + vec2(2.3f));
    let _e323 = noise2_u0028_vf2_u003b((&param_106));
    n_11 = (((0.5f * _e310) + (0.3f * _e316)) + (0.2f * _e323));
    let _e327 = (*layer_4)[2u];
    let _e331 = (*layer_4)[2u];
    let _e334 = n_11;
    return smoothstep(((1f - _e327) - 0.12f), ((1f - _e331) + 0.12f), _e334);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_107: vec2<f32>;
    var param_108: f32;
    var param_109: vec4<f32>;
    var param_110: vec4<f32>;
    var phi_1836_: bool;
    var phi_1843_: bool;
    var phi_1850_: bool;

    phi_1836_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e303 = (*layer_5)[1u];
        phi_1836_ = (_e303 <= 0f);
    }
    let _e306 = phi_1836_;
    phi_1843_ = _e306;
    if !(_e306) {
        let _e309 = (*motion_1)[3u];
        phi_1843_ = (_e309 <= 0f);
    }
    let _e312 = phi_1843_;
    phi_1850_ = _e312;
    if !(_e312) {
        let _e315 = (*l_2)[1u];
        phi_1850_ = (_e315 <= 0.01f);
    }
    let _e318 = phi_1850_;
    if _e318 {
        return 1f;
    }
    let _e320 = (*layer_5)[0u];
    let _e322 = (*layer_5)[1u];
    let _e326 = (*p_12)[1u];
    let _e329 = (*l_2)[1u];
    t_2 = (((_e320 + (0.5f * _e322)) - _e326) / _e329);
    let _e331 = t_2;
    if (_e331 <= 0f) {
        return 1f;
    }
    let _e333 = (*p_12);
    let _e335 = (*l_2);
    let _e337 = t_2;
    param_107 = (_e333.xz + (_e335.xz * _e337));
    let _e340 = (*time_1);
    param_108 = _e340;
    let _e341 = (*layer_5);
    param_109 = _e341;
    let _e342 = (*motion_1);
    param_110 = _e342;
    let _e343 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_107), (&param_108), (&param_109), (&param_110));
    let _e345 = (*layer_5)[3u];
    let _e348 = (*layer_5)[1u];
    let _e352 = (*l_2)[1u];
    depth_1 = ((((_e343 * _e345) * _e348) * 0.6f) / _e352);
    let _e354 = depth_1;
    let _e358 = (*motion_1)[3u];
    return mix(1f, exp(-(_e354)), _e358);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_12: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_3: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var clouds: f32;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec4<f32>;
    var param_117: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var b_2: vec3<f32>;
    var local_15: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec2<f32>;
    var phi_1956_: bool;

    let _e328 = unnamed_1.sun;
    param_111 = _e328.xyz;
    param_112 = vec3<f32>(0f, 0f, 0f);
    let _e330 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_111), (&param_112));
    l_3 = _e330;
    let _e331 = world;
    param_113 = _e331;
    let _e332 = l_3;
    param_114 = _e332;
    let _e335 = unnamed_1.camera[3u];
    param_115 = _e335;
    let _e337 = unnamed.cloudLayer;
    param_116 = _e337;
    let _e339 = unnamed.cloudMotion;
    param_117 = _e339;
    let _e340 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_113), (&param_114), (&param_115), (&param_116), (&param_117));
    clouds = _e340;
    phi_1956_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e344 = unnamed.cascadeView[3u];
        phi_1956_ = (_e344 < 0.5f);
    }
    let _e347 = phi_1956_;
    if _e347 {
        let _e349 = unnamed_1.drawLightProjection;
        let _e350 = world;
        let _e351 = surfaceNormal;
        let _e353 = (_e350 + (_e351 * 0.022f));
        shadowCoord = (_e349 * vec4<f32>(_e353.x, _e353.y, _e353.z, 1f)).xyz;
        let _e360 = shadowCoord;
        let _e364 = ((_e360.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e364.x;
        shadowCoord[1u] = _e364.y;
        let _e369 = (*through);
        if (_e369 > 0f) {
            let _e371 = shadowCoord;
            let _e373 = unnamed_1.drawLightProjection;
            let _e374 = l_3;
            let _e375 = (*through);
            let _e376 = (_e374 * _e375);
            param_118 = (_e371 + ((_e373 * vec4<f32>(_e376.x, _e376.y, _e376.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e385 = visibility_u0028_vf3_u003b((&param_118));
            let _e386 = clouds;
            return (_e385 * _e386);
        }
        let _e388 = shadowCoord;
        param_119 = _e388;
        let _e389 = visibility_u0028_vf3_u003b((&param_119));
        let _e390 = clouds;
        return (_e389 * _e390);
    }
    let _e392 = (*n_12);
    let _e393 = l_3;
    if (dot(_e392, _e393) < 0f) {
        let _e396 = (*n_12);
        local_15 = -(_e396);
    } else {
        let _e398 = (*n_12);
        local_15 = _e398;
    }
    let _e399 = local_15;
    b_2 = _e399;
    let _e400 = (*through);
    if (_e400 > 0f) {
        let _e402 = world;
        let _e403 = l_3;
        let _e404 = (*through);
        param_120 = (_e402 + (_e403 * _e404));
        let _e407 = b_2;
        param_121 = _e407;
        let _e408 = (*dpdx_2);
        param_122 = _e408;
        let _e409 = (*dpdy_2);
        param_123 = _e409;
        let _e410 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_120), (&param_121), (&param_122), (&param_123));
        let _e411 = clouds;
        return (_e410 * _e411);
    }
    let _e413 = world;
    param_124 = _e413;
    let _e414 = b_2;
    param_125 = _e414;
    let _e415 = (*dpdx_2);
    param_126 = _e415;
    let _e416 = (*dpdy_2);
    param_127 = _e416;
    let _e417 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_124), (&param_125), (&param_126), (&param_127));
    let _e418 = clouds;
    return (_e417 * _e418);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_13: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_138: vec2<f32>;
    var center_1: vec2<f32>;
    var param_139: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_16: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e306 = layer_6;
        if (_e306 < 2i) {
            let _e308 = (*xz_1);
            let _e310 = layer_6;
            let _e313 = layer_6;
            p_13 = ((_e308 * 3.1f) + vec2<f32>((f32(_e310) * 17.3f), (f32(_e313) * 7.9f)));
            let _e318 = p_13;
            cell_1 = floor(_e318);
            let _e320 = cell_1;
            let _e321 = layer_6;
            param_138 = (_e320 + vec2((f32(_e321) * 31f)));
            let _e326 = hash21_u0028_vf2_u003b((&param_138));
            seed = _e326;
            let _e327 = cell_1;
            let _e330 = seed;
            let _e331 = cell_1;
            param_139 = (_e331 + vec2(5.7f));
            let _e334 = hash21_u0028_vf2_u003b((&param_139));
            center_1 = ((_e327 + vec2(0.25f)) + (vec2<f32>(_e330, _e334) * 0.5f));
            let _e338 = (*time_2);
            let _e340 = seed;
            age = fract(((_e338 * 1.1f) + (_e340 * 7.3f)));
            let _e344 = p_13;
            let _e345 = center_1;
            d_8 = (_e344 - _e345);
            let _e347 = d_8;
            r_3 = length(_e347);
            let _e349 = r_3;
            let _e350 = age;
            ring = (_e349 - (_e350 * 0.45f));
            let _e353 = ring;
            let _e356 = ring;
            let _e358 = ring;
            let _e363 = age;
            wave = ((sin((_e353 * 42f)) * exp(((-(_e356) * _e358) * 160f))) * (1f - _e363));
            let _e366 = r_3;
            if (_e366 > 0.0001f) {
                let _e368 = d_8;
                let _e369 = r_3;
                let _e372 = wave;
                local_16 = ((_e368 / vec2(_e369)) * _e372);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e374 = local_16;
            let _e375 = slope_1;
            slope_1 = (_e375 + _e374);
            continue;
        } else {
            break;
        }
        continuing {
            let _e377 = layer_6;
            layer_6 = (_e377 + 1i);
        }
    }
    let _e379 = slope_1;
    return (_e379 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_140: vec3<f32>;
    var cover_2: f32;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var param_143: i32;
    var wet: f32;
    var snow: f32;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_147: vec2<f32>;
    var param_148: vec2<f32>;
    var param_149: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_17: vec2<f32>;
    var param_150: vec2<f32>;
    var param_151: f32;
    var lying: f32;
    var param_152: vec2<f32>;

    let _e323 = world;
    param_140 = _e323;
    let _e324 = shelterCover_u0028_vf3_u003b((&param_140));
    boxes = _e324;
    let _e325 = boxes;
    let _e326 = world;
    param_141 = _e326;
    let _e327 = (*geometric);
    param_142 = _e327;
    param_143 = 0i;
    let _e328 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_141), (&param_142), (&param_143));
    cover_2 = max(_e325, _e328);
    let _e333 = unnamed.weatherData[0i][0u];
    let _e337 = unnamed.weatherData[1i][0u];
    let _e338 = cover_2;
    wet = mix(_e333, _e337, _e338);
    snow = 0f;
    let _e343 = unnamed.weatherData[0i][2u];
    let _e347 = unnamed.weatherData[1i][1u];
    if ((_e343 + _e347) > 0f) {
        let _e353 = unnamed.weatherData[0i][2u];
        let _e357 = unnamed.weatherData[1i][1u];
        let _e358 = boxes;
        let _e359 = world;
        param_144 = _e359;
        let _e360 = (*geometric);
        param_145 = _e360;
        param_146 = 1i;
        let _e361 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_144), (&param_145), (&param_146));
        snow = mix(_e353, _e357, max(_e358, _e361));
    }
    let _e367 = unnamed.weatherData[0i][1u];
    let _e368 = cover_2;
    puddles = (_e367 * (1f - _e368));
    let _e374 = unnamed.weatherData[20i][3u];
    let _e375 = cover_2;
    rings = (_e374 * (1f - _e375));
    let _e379 = (*geometric)[1u];
    up = clamp(_e379, 0f, 1f);
    let _e381 = world;
    let _e386 = unnamed.weatherData[2i][3u];
    xz_2 = (_e381.xz / vec2(max(_e386, 0.001f)));
    let _e390 = xz_2;
    param_147 = _e390;
    let _e391 = noise2_u0028_vf2_u003b((&param_147));
    let _e393 = xz_2;
    param_148 = ((_e393 * 2.7f) + vec2(3.1f));
    let _e397 = noise2_u0028_vf2_u003b((&param_148));
    let _e400 = xz_2;
    param_149 = ((_e400 * 7.3f) + vec2(1.7f));
    let _e404 = noise2_u0028_vf2_u003b((&param_149));
    pattern = (((0.62f * _e391) + (0.26f * _e397)) + (0.12f * _e404));
    let _e407 = wet;
    if (_e407 > 0f) {
        let _e409 = wet;
        let _e410 = up;
        let _e414 = pattern;
        w_1 = ((_e409 * (0.45f + (0.55f * _e410))) * (0.85f + (0.3f * _e414)));
        let _e418 = w_1;
        w_1 = clamp(_e418, 0f, 1f);
        let _e420 = w_1;
        let _e422 = (*metallic_3);
        let _e426 = (*base_4);
        (*base_4) = (_e426 * (1f - ((0.5f * _e420) * (1f - _e422))));
        let _e428 = (*roughness_5);
        let _e429 = (*roughness_5);
        let _e431 = w_1;
        (*roughness_5) = mix(_e428, min(_e429, 0.12f), _e431);
    }
    let _e433 = puddles;
    let _e435 = up;
    if ((_e433 > 0f) && (_e435 > 0.9f)) {
        let _e438 = puddles;
        let _e441 = puddles;
        let _e444 = pattern;
        let _e447 = up;
        water = (smoothstep(((1f - _e438) - 0.04f), ((1f - _e441) + 0.04f), (1f - _e444)) * smoothstep(0.9f, 0.97f, _e447));
        let _e450 = water;
        let _e452 = (*metallic_3);
        let _e456 = (*base_4);
        (*base_4) = (_e456 * (1f - ((0.35f * _e450) * (1f - _e452))));
        let _e458 = (*metallic_3);
        let _e459 = water;
        (*metallic_3) = mix(_e458, 0f, _e459);
        let _e461 = (*roughness_5);
        let _e462 = water;
        (*roughness_5) = mix(_e461, 0.02f, _e462);
        let _e464 = (*ao_2);
        let _e465 = water;
        (*ao_2) = mix(_e464, 1f, _e465);
        let _e467 = rings;
        if (_e467 > 0f) {
            let _e469 = rings;
            let _e470 = world;
            param_150 = _e470.xz;
            let _e474 = unnamed_1.camera[3u];
            param_151 = _e474;
            let _e475 = ripples_u0028_vf2_u003b_f1_u003b((&param_150), (&param_151));
            local_17 = (_e475 * _e469);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e477 = local_17;
        slope_2 = _e477;
        let _e478 = (*n_13);
        let _e480 = slope_2[0u];
        let _e483 = slope_2[1u];
        let _e487 = water;
        (*n_13) = normalize(mix(_e478, normalize(vec3<f32>(-(_e480), 1f, -(_e483))), vec3(_e487)));
    }
    let _e491 = snow;
    if (_e491 > 0f) {
        let _e493 = up;
        let _e495 = snow;
        let _e498 = snow;
        let _e501 = pattern;
        let _e504 = world;
        param_152 = (_e504.xz * 9.1f);
        let _e507 = noise2_u0028_vf2_u003b((&param_152));
        lying = (smoothstep(0.35f, 0.8f, _e493) * smoothstep(((1f - _e495) - 0.1f), ((1f - _e498) + 0.1f), ((1f - (0.5f * _e501)) - (0.5f * _e507))));
        let _e512 = lying;
        snowCover = _e512;
        let _e513 = (*base_4);
        let _e514 = lying;
        (*base_4) = mix(_e513, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e514));
        let _e517 = (*metallic_3);
        let _e518 = lying;
        (*metallic_3) = mix(_e517, 0f, _e518);
        let _e520 = (*roughness_5);
        let _e521 = lying;
        (*roughness_5) = mix(_e520, 0.7f, _e521);
        let _e523 = (*ao_2);
        let _e524 = lying;
        (*ao_2) = mix(_e523, 1f, _e524);
        let _e526 = (*n_13);
        let _e527 = (*geometric);
        let _e528 = lying;
        (*n_13) = normalize(mix(_e526, _e527, vec3(_e528)));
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
    var local_18: vec3<f32>;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;

    let _e305 = world;
    let _e306 = dpdx(_e305);
    dx = _e306;
    let _e307 = world;
    let _e308 = dpdy(_e307);
    dy = _e308;
    let _e309 = coord;
    let _e310 = dpdx(_e309);
    uvX = _e310;
    let _e311 = coord;
    let _e312 = dpdy(_e311);
    uvY = _e312;
    let _e314 = uvX[0u];
    let _e316 = uvY[1u];
    let _e319 = uvX[1u];
    let _e321 = uvY[0u];
    det_1 = ((_e314 * _e316) - (_e319 * _e321));
    let _e324 = det_1;
    let _e325 = det_1;
    let _e327 = uvX;
    let _e328 = uvX;
    let _e331 = uvY;
    let _e332 = uvY;
    if ((_e324 * _e325) <= ((0.0000000001f * dot(_e327, _e328)) * dot(_e331, _e332))) {
        let _e336 = (*n_14);
        return _e336;
    }
    let _e337 = dx;
    let _e339 = uvY[1u];
    let _e341 = dy;
    let _e343 = uvX[1u];
    let _e346 = det_1;
    du = (((_e337 * _e339) - (_e341 * _e343)) * sign(_e346));
    let _e349 = dy;
    let _e351 = uvX[0u];
    let _e353 = dx;
    let _e355 = uvY[0u];
    let _e358 = det_1;
    dv = (((_e349 * _e351) - (_e353 * _e355)) * sign(_e358));
    let _e361 = du;
    let _e362 = (*n_14);
    let _e363 = (*n_14);
    let _e364 = du;
    tangent = (_e361 - (_e362 * dot(_e363, _e364)));
    let _e368 = tangent;
    let _e369 = tangent;
    let _e371 = du;
    let _e372 = du;
    if (dot(_e368, _e369) <= (0.0000000001f * dot(_e371, _e372))) {
        let _e376 = (*n_14);
        return _e376;
    }
    let _e377 = tangent;
    tangent = normalize(_e377);
    let _e379 = (*n_14);
    let _e380 = tangent;
    bitangent = cross(_e379, _e380);
    let _e382 = bitangent;
    let _e383 = dv;
    handedness = dot(_e382, _e383);
    let _e385 = handedness;
    let _e386 = handedness;
    let _e388 = dv;
    let _e389 = dv;
    if ((_e385 * _e386) <= (0.0000000001f * dot(_e388, _e389))) {
        let _e393 = (*n_14);
        return _e393;
    }
    let _e394 = (*sampleRGB);
    local_18 = ((_e394 * 2f) - vec3(1f));
    let _e400 = unnamed_1.emissionNormal[3u];
    let _e401 = local_18;
    let _e403 = (_e401.xy * _e400);
    local_18[0u] = _e403.x;
    local_18[1u] = _e403.y;
    let _e408 = tangent;
    let _e410 = local_18[0u];
    let _e412 = bitangent;
    let _e413 = handedness;
    let _e417 = local_18[1u];
    let _e420 = (*n_14);
    let _e422 = local_18[2u];
    param_153 = (((_e408 * _e410) + ((_e412 * sign(_e413)) * _e417)) + (_e420 * _e422));
    let _e425 = (*n_14);
    param_154 = _e425;
    let _e426 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
    return _e426;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_15: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_2: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_6: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: f32;
    var param_165: f32;
    var param_166: f32;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var l_4: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var local_19: f32;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec2<f32>;
    var param_179: f32;
    var param_180: vec3<f32>;
    var param_181: f32;
    var param_182: f32;
    var param_183: f32;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_5: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_20: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_187: i32;
    var entry: vec2<f32>;
    var local_21: vec2<f32>;
    var k_2: i32;
    var item: i32;
    var i_7: i32;
    var param_188: i32;
    var offset_12: i32;
    var source: vec4<f32>;
    var param_189: i32;
    var intensity_1: vec4<f32>;
    var param_190: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_191: i32;
    var settings_1: vec4<f32>;
    var param_192: i32;
    var angle: f32;
    var param_193: i32;
    var param_194: bool;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var param_198: f32;
    var reflected: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: f32;
    var param_201: f32;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: f32;
    var param_208: f32;
    var param_209: f32;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var param_215: f32;
    var param_216: f32;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: f32;
    var param_222: f32;
    var param_223: vec3<f32>;
    var view_1: i32;
    var param_224: i32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: f32;
    var radiance: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var phi_5679_: bool;
    var phi_5767_: bool;
    var phi_5775_: bool;
    var phi_5783_: bool;
    var phi_5798_: bool;

    let _e434 = unnamed_1.baseFactor;
    let _e435 = albedo;
    base_5 = (_e434 * _e435);
    let _e438 = unnamed_1.emissionNormal;
    emission = _e438.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e440 = surfaceNormal;
    param_155 = _e440;
    param_156 = vec3<f32>(0f, 1f, 0f);
    let _e441 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_155), (&param_156));
    n_15 = _e441;
    let _e442 = cardWorld_1;
    let _e443 = dpdx(_e442);
    dpdx_3 = _e443;
    let _e444 = cardWorld_1;
    let _e445 = dpdy(_e444);
    dpdy_3 = _e445;
    let _e447 = gl_FragCoord_1[2u];
    let _e448 = dpdx(_e447);
    let _e450 = gl_FragCoord_1[2u];
    let _e451 = dpdy(_e450);
    depthSlope_1 = vec2<f32>(_e448, _e451);
    let _e454 = metalRoughOcclusion[3u];
    if (_e454 > 0.5f) {
        let _e456 = mapRegion;
        tile_2 = (_e456.zw * 0.5f);
        let _e459 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e459)));
        let _e464 = mapRegion;
        let _e466 = coord;
        let _e467 = tile_2;
        let _e469 = edge_3;
        let _e470 = edge_3;
        let _e471 = tile_2;
        let _e472 = edge_3;
        uv_6 = (_e464.xy + clamp((_e466 * _e467), _e469, max(_e470, (_e471 - _e472))));
        let _e477 = uv_6;
        let _e478 = textureSample(atlasTexture, atlasSampler, _e477);
        colorMap = _e478;
        let _e479 = colorMap;
        param_157 = _e479.xyz;
        let _e481 = srgbToLinear_u0028_vf3_u003b((&param_157));
        let _e483 = colorMap[3u];
        let _e488 = base_5;
        base_5 = (_e488 * vec4<f32>(_e481.x, _e481.y, _e481.z, _e483));
        let _e490 = uv_6;
        let _e492 = tile_2[0u];
        let _e495 = textureSample(atlasTexture, atlasSampler, (_e490 + vec2<f32>(_e492, 0f)));
        let _e496 = n_15;
        param_158 = _e496;
        param_159 = _e495.xyz;
        let _e498 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
        n_15 = _e498;
        let _e499 = uv_6;
        let _e501 = tile_2[1u];
        let _e504 = textureSample(atlasTexture, atlasSampler, (_e499 + vec2<f32>(0f, _e501)));
        orm = _e504.xyz;
        let _e506 = uv_6;
        let _e507 = tile_2;
        let _e509 = textureSample(atlasTexture, atlasSampler, (_e506 + _e507));
        param_160 = _e509.xyz;
        let _e511 = srgbToLinear_u0028_vf3_u003b((&param_160));
        let _e512 = emission;
        emission = (_e512 * _e511);
    }
    let _e514 = bakedMaterial;
    orm = _e514.xyz;
    let _e517 = metalRoughOcclusion[0u];
    let _e519 = orm[2u];
    metallic_4 = clamp((_e517 * _e519), 0f, 1f);
    let _e523 = metalRoughOcclusion[1u];
    let _e525 = orm[1u];
    roughness_6 = clamp((_e523 * _e525), 0.045f, 1f);
    let _e529 = orm[0u];
    let _e531 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e529, _e531);
    let _e534 = unnamed_1.drawThin;
    thin = _e534.xyz;
    let _e537 = bakedMaterial[3u];
    let _e538 = thin;
    thin = (_e538 * _e537);
    let _e543 = unnamed.weatherData[1i][3u];
    let _e544 = (_e543 > 0f);
    phi_5679_ = _e544;
    if !(_e544) {
        let _e548 = unnamed.weatherData[0i];
        let _e551 = unnamed.weatherData[0i];
        let _e556 = unnamed.weatherData[1i][0u];
        let _e561 = unnamed.weatherData[1i][1u];
        phi_5679_ = (((dot(_e548, _e551) + _e556) + _e561) > 0f);
    }
    let _e565 = phi_5679_;
    weather = _e565;
    if NO_WEATHER {
        weather = false;
    }
    let _e566 = weather;
    if _e566 {
        let _e567 = base_5;
        b_3 = _e567.xyz;
        let _e569 = surfaceNormal;
        param_161 = _e569;
        param_162 = vec3<f32>(0f, 1f, 0f);
        let _e570 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_161), (&param_162));
        let _e571 = b_3;
        param_163 = _e571;
        let _e572 = metallic_4;
        param_164 = _e572;
        let _e573 = roughness_6;
        param_165 = _e573;
        let _e574 = ao_3;
        param_166 = _e574;
        let _e575 = n_15;
        param_167 = _e575;
        param_168 = _e570;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166), (&param_167), (&param_168));
        let _e576 = param_163;
        b_3 = _e576;
        let _e577 = param_164;
        metallic_4 = _e577;
        let _e578 = param_165;
        roughness_6 = _e578;
        let _e579 = param_166;
        ao_3 = _e579;
        let _e580 = param_167;
        n_15 = _e580;
        let _e581 = b_3;
        base_5[0u] = _e581.x;
        base_5[1u] = _e581.y;
        base_5[2u] = _e581.z;
    }
    let _e588 = base_5;
    shadedBase = _e588.xyz;
    let _e590 = metallic_4;
    let _e592 = snowCover;
    let _e595 = thin;
    thin = (_e595 * ((1f - _e590) * (1f - _e592)));
    let _e597 = thin;
    translucent = any((_e597 > vec3<f32>(0f, 0f, 0f)));
    let _e600 = shadedBase;
    let _e601 = thin;
    let _e606 = shadedBase;
    shadedBase = (_e606 / max(vec3<f32>(1f, 1f, 1f), (_e600 * (vec3(1f) + _e601))));
    let _e608 = shadedBase;
    let _e609 = thin;
    farBase = (_e608 * _e609);
    let _e612 = unnamed_1.camera;
    let _e614 = world;
    param_169 = (_e612.xyz - _e614);
    let _e616 = n_15;
    param_170 = _e616;
    let _e617 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_169), (&param_170));
    v_9 = _e617;
    let _e619 = unnamed_1.sun;
    param_171 = _e619.xyz;
    param_172 = vec3<f32>(0f, 0f, 0f);
    let _e621 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_171), (&param_172));
    l_4 = _e621;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5767_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e625 = unnamed.cascadeView[3u];
        phi_5767_ = (_e625 < 0.5f);
    }
    let _e628 = phi_5767_;
    phi_5775_ = _e628;
    if !(_e628) {
        let _e630 = n_15;
        let _e631 = l_4;
        phi_5775_ = (dot(_e630, _e631) > 0f);
    }
    let _e635 = phi_5775_;
    let _e636 = translucent;
    let _e637 = (_e635 || _e636);
    phi_5783_ = _e637;
    if !(_e637) {
        let _e639 = debugView_u0028_();
        phi_5783_ = (_e639 == 9i);
    }
    let _e642 = phi_5783_;
    if _e642 {
        let _e643 = surfaceNormal;
        param_173 = _e643;
        let _e644 = n_15;
        param_174 = _e644;
        let _e645 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_173), (&param_174));
        let _e646 = translucent;
        phi_5798_ = _e646;
        if _e646 {
            let _e647 = n_15;
            let _e648 = l_4;
            phi_5798_ = (dot(_e647, _e648) < 0f);
        }
        let _e652 = phi_5798_;
        if _e652 {
            let _e655 = unnamed_1.drawThin[3u];
            local_19 = _e655;
        } else {
            local_19 = 0f;
        }
        param_175 = _e645;
        let _e656 = dpdx_3;
        param_176 = _e656;
        let _e657 = dpdy_3;
        param_177 = _e657;
        let _e658 = depthSlope_1;
        param_178 = _e658;
        let _e659 = local_19;
        param_179 = _e659;
        let _e660 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_175), (&param_176), (&param_177), (&param_178), (&param_179));
        shadow_1 = _e660;
        let _e661 = shadow_1;
        if (_e661 > 0f) {
            let _e663 = shadedBase;
            param_180 = _e663;
            let _e664 = metallic_4;
            param_181 = _e664;
            let _e665 = roughness_6;
            param_182 = _e665;
            param_183 = 1f;
            let _e666 = n_15;
            param_184 = _e666;
            let _e667 = v_9;
            param_185 = _e667;
            let _e668 = l_4;
            param_186 = _e668;
            let _e669 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185), (&param_186));
            direct_1 = _e669;
            let _e670 = translucent;
            if _e670 {
                let _e671 = farBase;
                let _e672 = n_15;
                let _e673 = l_4;
                let _e679 = direct_1;
                direct_1 = (_e679 + (_e671 * (0.96f * max(-(dot(_e672, _e673)), 0f))));
            }
            let _e683 = unnamed.skyLight[0i];
            let _e685 = shadow_1;
            let _e687 = direct_1;
            direct_1 = (_e687 * (_e683.xyz * _e685));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e692 = unnamed.localLights[0i][0u];
    clustered = (_e692 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e694 = clustered;
    if _e694 {
        let _e697 = unnamed.localLights[1i];
        grid_3 = _e697;
        let _e700 = unnamed.localLights[2i];
        slices = _e700;
        let _e701 = screenPosition;
        let _e704 = screenPosition[2u];
        ndc_5 = (_e701.xy / vec2(_e704));
        let _e707 = ndc_5;
        let _e711 = grid_3;
        let _e715 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e707 * 0.5f) + vec2(0.5f)) * _e711.xy)), vec2<f32>(0f, 0f), (_e715.xy - vec2(1f))));
        let _e721 = world;
        let _e723 = unnamed_1.camera;
        range_1 = length((_e721 - _e723.xyz));
        let _e727 = range_1;
        let _e729 = slices[0u];
        if (_e727 <= _e729) {
            local_20 = 0i;
        } else {
            let _e731 = range_1;
            let _e733 = slices[0u];
            let _e737 = slices[1u];
            local_20 = i32(floor((log((_e731 / _e733)) * _e737)));
        }
        let _e741 = local_20;
        slice = _e741;
        let _e742 = slice;
        let _e744 = grid_3[2u];
        if (_e742 < i32(_e744)) {
            let _e747 = slice;
            let _e749 = grid_3[1u];
            let _e753 = tile_3[1u];
            let _e756 = grid_3[0u];
            let _e760 = tile_3[0u];
            cluster = ((((_e747 * i32(_e749)) + _e753) * i32(_e756)) + _e760);
            let _e763 = grid_3[3u];
            let _e765 = cluster;
            param_187 = (i32(_e763) + (_e765 / 2i));
            let _e768 = lightTexel_u0028_i1_u003b((&param_187));
            ranges = _e768;
            let _e769 = cluster;
            if ((_e769 & 1i) == 0i) {
                let _e772 = ranges;
                local_21 = _e772.xy;
            } else {
                let _e774 = ranges;
                local_21 = _e774.zw;
            }
            let _e776 = local_21;
            entry = _e776;
            let _e778 = entry[0u];
            first_2 = i32(_e778);
            let _e781 = entry[1u];
            count_4 = i32(_e781);
        }
    }
    k_2 = 0i;
    loop {
        let _e783 = k_2;
        let _e784 = count_4;
        if (_e783 < _e784) {
            let _e786 = first_2;
            let _e787 = k_2;
            item = (_e786 + _e787);
            let _e792 = unnamed.localLights[2i][2u];
            let _e794 = item;
            param_188 = (i32(_e792) + (_e794 / 4i));
            let _e797 = lightTexel_u0028_i1_u003b((&param_188));
            let _e798 = item;
            let _e799 = (_e798 & 3i);
            i_7 = i32(select(select(select(_e797[0i], _e797[1i], (1i == _e799)), _e797[2i], (2i == _e799)), _e797[3i], (3i == _e799)));
            let _e815 = i_7;
            offset_12 = (4i * _e815);
            let _e817 = offset_12;
            param_189 = _e817;
            let _e818 = lightTexel_u0028_i1_u003b((&param_189));
            source = _e818;
            let _e819 = offset_12;
            param_190 = (_e819 + 1i);
            let _e821 = lightTexel_u0028_i1_u003b((&param_190));
            intensity_1 = _e821;
            let _e822 = intensity_1;
            if !(any((_e822.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e827 = source;
            let _e829 = world;
            delta = (_e827.xyz - _e829);
            let _e831 = delta;
            let _e832 = delta;
            d2_ = dot(_e831, _e832);
            let _e835 = source[3u];
            let _e837 = source[3u];
            r2_ = (_e835 * _e837);
            let _e839 = d2_;
            let _e841 = d2_;
            let _e842 = r2_;
            if ((_e839 <= 0.00000000000000000001f) || (_e841 >= _e842)) {
                continue;
            }
            let _e845 = delta;
            let _e846 = d2_;
            toward = (_e845 * inverseSqrt(_e846));
            let _e849 = n_15;
            let _e850 = toward;
            let _e853 = translucent;
            if ((dot(_e849, _e850) <= 0f) && !(_e853)) {
                continue;
            }
            let _e856 = d2_;
            let _e857 = r2_;
            ratio = (_e856 / _e857);
            let _e859 = ratio;
            let _e860 = ratio;
            cutoff = max(0f, (1f - (_e859 * _e860)));
            let _e864 = cutoff;
            let _e865 = cutoff;
            let _e867 = d2_;
            attenuation = ((_e864 * _e865) / max(_e867, 0.0001f));
            let _e871 = intensity_1[3u];
            spot_1 = (_e871 > 0.5f);
            let _e873 = offset_12;
            param_191 = (_e873 + 2i);
            let _e875 = lightTexel_u0028_i1_u003b((&param_191));
            cone = _e875;
            let _e876 = offset_12;
            param_192 = (_e876 + 3i);
            let _e878 = lightTexel_u0028_i1_u003b((&param_192));
            settings_1 = _e878;
            let _e879 = spot_1;
            if _e879 {
                let _e880 = cone;
                let _e882 = toward;
                angle = dot(_e880.xyz, -(_e882));
                let _e885 = angle;
                let _e887 = cone[3u];
                if (_e885 <= _e887) {
                    continue;
                }
                let _e890 = settings_1[0u];
                let _e892 = cone[3u];
                if (_e890 > _e892) {
                    let _e895 = cone[3u];
                    let _e897 = settings_1[0u];
                    let _e898 = angle;
                    let _e900 = attenuation;
                    attenuation = (_e900 * smoothstep(_e895, _e897, _e898));
                }
            }
            let _e903 = settings_1[1u];
            if (_e903 > 0.5f) {
                let _e906 = settings_1[1u];
                let _e909 = d2_;
                param_193 = (i32(_e906) - 1i);
                let _e911 = spot_1;
                param_194 = _e911;
                let _e912 = source;
                param_195 = _e912.xyz;
                let _e914 = toward;
                param_196 = _e914;
                param_197 = sqrt(_e909);
                let _e916 = cone[3u];
                param_198 = _e916;
                let _e917 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
                let _e918 = attenuation;
                attenuation = (_e918 * _e917);
            }
            let _e920 = shadedBase;
            param_199 = _e920;
            let _e921 = metallic_4;
            param_200 = _e921;
            let _e922 = roughness_6;
            param_201 = _e922;
            let _e924 = settings_1[3u];
            param_202 = _e924;
            let _e925 = n_15;
            param_203 = _e925;
            let _e926 = v_9;
            param_204 = _e926;
            let _e927 = toward;
            param_205 = _e927;
            let _e928 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204), (&param_205));
            reflected = _e928;
            let _e929 = translucent;
            if _e929 {
                let _e930 = farBase;
                let _e931 = n_15;
                let _e932 = toward;
                let _e938 = reflected;
                reflected = (_e938 + (_e930 * (0.96f * max(-(dot(_e931, _e932)), 0f))));
            }
            let _e940 = reflected;
            let _e941 = intensity_1;
            let _e944 = attenuation;
            let _e947 = direct_1;
            direct_1 = (_e947 + ((_e940 * _e941.xyz) * (_e944 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e949 = k_2;
            k_2 = (_e949 + 1i);
        }
    }
    let _e951 = shadedBase;
    param_206 = _e951;
    let _e952 = metallic_4;
    param_207 = _e952;
    let _e953 = roughness_6;
    param_208 = _e953;
    let _e954 = ao_3;
    param_209 = _e954;
    let _e955 = n_15;
    param_210 = _e955;
    let _e956 = v_9;
    param_211 = _e956;
    let _e957 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
    let _e958 = param_212;
    reflection_2 = _e958;
    ambient_1 = _e957;
    let _e959 = translucent;
    if _e959 {
        let _e960 = n_15;
        let _e962 = farBase;
        param_213 = _e962;
        param_214 = 0f;
        param_215 = 1f;
        let _e963 = ao_3;
        param_216 = _e963;
        param_217 = -(_e960);
        let _e964 = v_9;
        param_218 = _e964;
        let _e965 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219));
        let _e966 = param_219;
        mirrored = _e966;
        behind_1 = _e965;
        let _e967 = behind_1;
        let _e968 = mirrored;
        let _e970 = ambient_1;
        ambient_1 = (_e970 + (_e967 - _e968));
    }
    let _e972 = shadedBase;
    param_220 = _e972;
    let _e973 = metallic_4;
    param_221 = _e973;
    let _e974 = ao_3;
    param_222 = _e974;
    let _e975 = n_15;
    param_223 = _e975;
    let _e976 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_220), (&param_221), (&param_222), (&param_223));
    flash_1 = _e976;
    let _e977 = debugView_u0028_();
    view_1 = _e977;
    let _e978 = view_1;
    if (_e978 != 0i) {
        let _e980 = direct_1;
        let _e981 = flash_1;
        let _e985 = unnamed_1.sun[3u];
        let _e987 = ambient_1;
        let _e988 = reflection_2;
        let _e992 = unnamed_1.sun[3u];
        let _e994 = reflection_2;
        let _e997 = unnamed_1.sun[3u];
        let _e999 = view_1;
        param_224 = _e999;
        let _e1000 = base_5;
        param_225 = _e1000.xyz;
        let _e1002 = n_15;
        param_226 = _e1002;
        let _e1003 = roughness_6;
        param_227 = _e1003;
        param_228 = ((_e980 + _e981) * _e985);
        param_229 = ((_e987 - _e988) * _e992);
        param_230 = (_e994 * _e997);
        let _e1004 = shadow_1;
        param_231 = _e1004;
        let _e1005 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230), (&param_231));
        return _e1005;
    }
    let _e1006 = flash_1;
    let _e1007 = ambient_1;
    ambient_1 = (_e1007 + _e1006);
    let _e1009 = direct_1;
    let _e1010 = ambient_1;
    let _e1012 = emission;
    param_232 = ((_e1009 + _e1010) + _e1012);
    let _e1014 = applyHaze_u0028_vf3_u003b((&param_232));
    let _e1017 = unnamed_1.sun[3u];
    radiance = (_e1014 * _e1017);
    let _e1020 = surfaceMode[1u];
    if (_e1020 > 0.5f) {
        let _e1022 = radiance;
        let _e1025 = clamp(_e1022, vec3(0f), vec3(65504f));
        let _e1027 = base_5[3u];
        return vec4<f32>(_e1025.x, _e1025.y, _e1025.z, _e1027);
    }
    let _e1032 = radiance;
    param_233 = _e1032;
    let _e1033 = linearToSrgb_u0028_vf3_u003b((&param_233));
    let _e1035 = base_5[3u];
    return vec4<f32>(_e1033.x, _e1033.y, _e1033.z, _e1035);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_4: ptr<function, vec2<f32>>, cell_2: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e294 = (*lod);
    let _e299 = unnamed_1.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e294)))) / _e299.xy);
    let _e303 = (*cell_2);
    let _e304 = (*at_4);
    let _e305 = inset;
    let _e306 = inset;
    let _e312 = unnamed_1.impostorShape;
    return ((_e303 + clamp(_e304, _e305, (vec2(1f) - _e306))) / _e312.yz);
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_3: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_9: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level: f32;
    var wide: f32;
    var tall: f32;
    var size_5: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_5: vec2<f32>;
    var along: vec2<f32>;
    var uv_7: vec2<f32>;
    var depth_2: f32;
    var param_234: vec2<f32>;
    var param_235: vec2<f32>;
    var param_236: f32;
    var reach_2: f32;
    var param_237: vec2<f32>;
    var param_238: vec2<f32>;
    var param_239: f32;
    var base_6: vec4<f32>;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var phi_6601_: bool;

    let _e320 = (*view_2)[3u];
    if (_e320 <= 0f) {
        return;
    }
    let _e322 = (*view_2);
    d_9 = _e322.xyz;
    let _e325 = d_9[2u];
    let _e327 = d_9[0u];
    right = normalize(vec3<f32>(_e325, 0f, -(_e327)));
    let _e331 = d_9;
    let _e332 = right;
    up_1 = cross(_e331, _e332);
    let _e334 = d_9;
    level = length(_e334.xz);
    let _e339 = unnamed_1.impostorCenter[3u];
    wide = _e339;
    let _e342 = unnamed_1.impostorShape[0u];
    tall = _e342;
    let _e343 = wide;
    let _e344 = tall;
    let _e345 = level;
    let _e347 = wide;
    let _e349 = d_9[1u];
    size_5 = vec2<f32>(_e343, ((_e344 * _e345) + (_e347 * _e349)));
    let _e353 = wide;
    let _e354 = level;
    let _e356 = tall;
    let _e358 = d_9[1u];
    deep = ((_e353 * _e354) + (_e356 * _e358));
    let _e361 = (*toward_1);
    let _e362 = d_9;
    lean = max(dot(_e361, _e362), 0.3f);
    let _e365 = cardPoint_1;
    let _e366 = right;
    let _e368 = cardPoint_1;
    let _e369 = up_1;
    at_5 = vec2<f32>(dot(_e365, _e366), dot(_e368, _e369));
    let _e372 = (*toward_1);
    let _e373 = right;
    let _e375 = (*toward_1);
    let _e376 = up_1;
    along = vec2<f32>(dot(_e372, _e373), dot(_e375, _e376));
    let _e379 = at_5;
    let _e381 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e379) / _e381));
    let _e384 = uv_7;
    param_234 = _e384;
    let _e385 = (*cell_3);
    param_235 = _e385;
    let _e386 = (*lod_1);
    param_236 = _e386;
    let _e387 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
    let _e388 = (*lod_1);
    let _e389 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e387, _e388);
    depth_2 = ((_e389.z * 2f) - 1f);
    let _e393 = depth_2;
    let _e394 = deep;
    let _e396 = cardPoint_1;
    let _e397 = d_9;
    let _e400 = lean;
    reach_2 = (((_e393 * _e394) - dot(_e396, _e397)) / _e400);
    let _e402 = at_5;
    let _e403 = along;
    let _e404 = reach_2;
    let _e408 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e402 + (_e403 * _e404))) / _e408));
    let _e411 = uv_7;
    let _e413 = any((_e411 < vec2<f32>(0f, 0f)));
    phi_6601_ = _e413;
    if !(_e413) {
        let _e415 = uv_7;
        phi_6601_ = any((_e415 > vec2<f32>(1f, 1f)));
    }
    let _e419 = phi_6601_;
    if _e419 {
        return;
    }
    let _e420 = uv_7;
    param_237 = _e420;
    let _e421 = (*cell_3);
    param_238 = _e421;
    let _e422 = (*lod_1);
    param_239 = _e422;
    let _e423 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_237), (&param_238), (&param_239));
    uv_7 = _e423;
    let _e424 = uv_7;
    let _e425 = (*lod_1);
    let _e426 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e424, _e425);
    base_6 = _e426;
    let _e428 = (*view_2)[3u];
    let _e430 = base_6[3u];
    weight_1 = (_e428 * _e430);
    let _e432 = weight_1;
    if (_e432 <= 0f) {
        return;
    }
    let _e434 = weight_1;
    let _e436 = (*sum).alpha;
    (*sum).alpha = (_e436 + _e434);
    let _e439 = uv_7;
    let _e440 = (*lod_1);
    let _e441 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e439, _e440);
    shape_1 = _e441;
    let _e442 = shape_1;
    tilt = ((_e442.xy * 2f) - vec2(1f));
    let _e447 = weight_1;
    let _e448 = base_6;
    let _e452 = (*sum).color;
    (*sum).color = (_e452 + (_e448.xyz * _e447));
    let _e455 = weight_1;
    let _e456 = right;
    let _e458 = tilt[0u];
    let _e460 = up_1;
    let _e462 = tilt[1u];
    let _e465 = d_9;
    let _e466 = tilt;
    let _e467 = tilt;
    let _e476 = (*sum).normal;
    (*sum).normal = (_e476 + ((((_e456 * _e458) + (_e460 * _e462)) + (_e465 * sqrt(max(0f, (1f - dot(_e466, _e467)))))) * _e455));
    let _e479 = weight_1;
    let _e480 = uv_7;
    let _e481 = (*lod_1);
    let _e484 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e480, max((_e481 - 1f), 0f));
    let _e485 = _e484.xyz;
    let _e487 = shape_1[3u];
    let _e494 = (*sum).material;
    (*sum).material = (_e494 + (vec4<f32>(_e485.x, _e485.y, _e485.z, _e487) * _e479));
    let _e497 = weight_1;
    let _e498 = reach_2;
    let _e501 = (*sum).reach;
    (*sum).reach = (_e501 + (_e497 * _e498));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_240: vec4<f32>;
    var param_241: vec2<f32>;
    var param_242: vec3<f32>;
    var param_243: f32;
    var param_244: ImpostorPoint;
    var param_245: vec4<f32>;
    var param_246: vec2<f32>;
    var param_247: vec3<f32>;
    var param_248: f32;
    var param_249: ImpostorPoint;
    var param_250: vec4<f32>;
    var param_251: vec2<f32>;
    var param_252: vec3<f32>;
    var param_253: f32;
    var param_254: ImpostorPoint;
    var share_1: f32;

    let _e317 = unnamed_1.impostorTile;
    let _e322 = unnamed_1.impostorCenter[3u];
    let _e325 = unnamed_1.impostorShape[0u];
    texels = ((_e317.xy * 0.5f) / vec2<f32>(_e322, _e325));
    let _e328 = cardPoint_1;
    let _e329 = dpdx(_e328);
    dx_1 = _e329;
    let _e330 = cardPoint_1;
    let _e331 = dpdy(_e330);
    dy_1 = _e331;
    let _e332 = dx_1;
    let _e333 = dx_1;
    let _e335 = dy_1;
    let _e336 = dy_1;
    let _e343 = texels[0u];
    let _e345 = texels[1u];
    let _e352 = unnamed_1.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e332, _e333), dot(_e335, _e336)), 0.000000000001f))) + log2(max(_e343, _e345))) - 0.5f), 0f, _e352);
    let _e354 = cardEye_1;
    let _e355 = cardPoint_1;
    toward_2 = normalize((_e354 - _e355));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e359 = viewColumns_1[0u];
    let _e361 = viewRows_1[0u];
    let _e363 = view0_1;
    param_240 = _e363;
    param_241 = vec2<f32>(_e359, _e361);
    let _e364 = toward_2;
    param_242 = _e364;
    let _e365 = lod_2;
    param_243 = _e365;
    let _e366 = sum_1;
    param_244 = _e366;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
    let _e367 = param_244;
    sum_1 = _e367;
    let _e369 = sum_1.alpha;
    let _e371 = view1_1[3u];
    let _e374 = view2_1[3u];
    if (((_e369 + _e371) + _e374) >= 0.49f) {
        let _e378 = viewColumns_1[1u];
        let _e380 = viewRows_1[1u];
        let _e382 = view1_1;
        param_245 = _e382;
        param_246 = vec2<f32>(_e378, _e380);
        let _e383 = toward_2;
        param_247 = _e383;
        let _e384 = lod_2;
        param_248 = _e384;
        let _e385 = sum_1;
        param_249 = _e385;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249));
        let _e386 = param_249;
        sum_1 = _e386;
    }
    let _e388 = sum_1.alpha;
    let _e390 = view2_1[3u];
    if ((_e388 + _e390) >= 0.49f) {
        let _e394 = viewColumns_1[2u];
        let _e396 = viewRows_1[2u];
        let _e398 = view2_1;
        param_250 = _e398;
        param_251 = vec2<f32>(_e394, _e396);
        let _e399 = toward_2;
        param_252 = _e399;
        let _e400 = lod_2;
        param_253 = _e400;
        let _e401 = sum_1;
        param_254 = _e401;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_250), (&param_251), (&param_252), (&param_253), (&param_254));
        let _e402 = param_254;
        sum_1 = _e402;
    }
    let _e404 = sum_1.alpha;
    share_1 = (1f / max(_e404, 0.001f));
    let _e408 = sum_1.color;
    let _e409 = share_1;
    (*color) = (_e408 * _e409);
    let _e412 = sum_1.normal;
    (*normal_1) = _e412;
    let _e414 = sum_1.material;
    let _e415 = share_1;
    (*material) = (_e414 * _e415);
    let _e417 = cardPoint_1;
    let _e418 = toward_2;
    let _e420 = sum_1.reach;
    let _e421 = share_1;
    (*point) = (_e417 + (_e418 * (_e420 * _e421)));
    let _e426 = sum_1.alpha;
    return _e426;
}

fn main_1() {
    var facing_1: vec3<f32>;
    var local_22: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec4<f32>;
    var param_258: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;

    snowCover = 0f;
    let _e300 = gl_FragCoord_1;
    let _e303 = unnamed_1.pixelToNdc;
    let _e307 = unnamed_1.pixelToNdc;
    let _e309 = ((_e300.xy * _e303.xy) + _e307.zw);
    let _e312 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e309.x, _e309.y, 1f, _e312);
    let _e317 = unnamed_1.drawMaterial;
    surfaceMode = _e317;
    let _e319 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e319;
    let _e321 = unnamed_1.drawRegion;
    mapRegion = _e321;
    let _e322 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_255), (&param_256), (&param_257), (&param_258));
    let _e323 = param_255;
    albedo[0u] = _e323.x;
    albedo[1u] = _e323.y;
    albedo[2u] = _e323.z;
    let _e330 = param_256;
    facing_1 = _e330;
    let _e331 = param_257;
    bakedMaterial = _e331;
    let _e332 = param_258;
    local_22 = _e332;
    if (_e322 < 0.49f) {
        discard;
    }
    let _e334 = albedo;
    let _e336 = instanceTint_1;
    let _e337 = (_e334.xyz * _e336);
    albedo = vec4<f32>(_e337.x, _e337.y, _e337.z, 1f);
    let _e342 = turn0_1;
    let _e343 = _e342.xyz;
    let _e344 = turn1_1;
    let _e345 = _e344.xyz;
    let _e346 = turn2_1;
    let _e347 = _e346.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e343.x, _e343.y, _e343.z), vec3<f32>(_e345.x, _e345.y, _e345.z), vec3<f32>(_e347.x, _e347.y, _e347.z));
    let _e362 = turn0_1[3u];
    let _e364 = turn1_1[3u];
    let _e366 = turn2_1[3u];
    let _e368 = turn;
    let _e370 = unnamed_1.impostorCenter;
    let _e372 = local_22;
    let _e376 = swayed_1;
    world = ((vec3<f32>(_e362, _e364, _e366) + (_e368 * (_e370.xyz + _e372))) + _e376);
    let _e379 = turn[0];
    let _e381 = turn[0];
    let _e384 = turn[1];
    let _e386 = turn[1];
    let _e389 = turn[2];
    let _e391 = turn[2];
    lengths = vec3<f32>(dot(_e379, _e381), dot(_e384, _e386), dot(_e389, _e391));
    let _e394 = turn;
    let _e395 = facing_1;
    let _e396 = lengths;
    param_259 = (_e394 * (_e395 / max(_e396, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_260 = vec3<f32>(0f, 1f, 0f);
    let _e400 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_259), (&param_260));
    surfaceNormal = _e400;
    let _e401 = physicalColor_u0028_();
    pixel = _e401;
    let _e402 = debugView_u0028_();
    if (_e402 == 0i) {
        let _e404 = softEdge_u0028_();
        let _e406 = pixel[3u];
        pixel[3u] = (_e406 * _e404);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_14: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_3: f32;
    var size_6: vec2<f32>;
    var origin_1: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area: f32;
    var local_23: vec3<f32>;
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
    var q_16: vec3<f32>;
    var gap_2: f32;
    var phi_1349_: bool;
    var phi_1395_: bool;
    var phi_1527_: bool;
    var phi_1534_: bool;

    let _e323 = unnamed.cascadeSettings[2u];
    reach_3 = _e323;
    let _e324 = reach_3;
    let _e326 = (NO_CONTACT_SHADOWS || (_e324 <= 0f));
    phi_1349_ = _e326;
    if !(_e326) {
        let _e328 = (*n_16);
        let _e329 = (*l_5);
        phi_1349_ = (dot(_e328, _e329) <= 0f);
    }
    let _e333 = phi_1349_;
    if _e333 {
        return 1f;
    }
    let _e334 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e334));
    let _e338 = unnamed.cameraViewProjection;
    let _e339 = (*p_14);
    origin_1 = (_e338 * vec4<f32>(_e339.x, _e339.y, _e339.z, 1f));
    let _e346 = unnamed.cameraViewProjection;
    let _e347 = (*l_5);
    let _e348 = reach_3;
    let _e349 = (_e347 * _e348);
    delta_1 = (_e346 * vec4<f32>(_e349.x, _e349.y, _e349.z, 0f));
    let _e355 = origin_1;
    let _e356 = delta_1;
    end = (_e355 + _e356);
    let _e359 = origin_1[3u];
    let _e360 = (_e359 <= 0f);
    phi_1395_ = _e360;
    if !(_e360) {
        let _e363 = end[3u];
        phi_1395_ = (_e363 <= 0f);
    }
    let _e366 = phi_1395_;
    if _e366 {
        return 1f;
    }
    let _e367 = origin_1;
    let _e370 = origin_1[3u];
    screen = (_e367.xy / vec2(_e370));
    let _e373 = end;
    let _e376 = end[3u];
    let _e379 = screen;
    let _e381 = size_6;
    pixels = length((((_e373.xy / vec2(_e376)) - _e379) * (_e381 * 0.5f)));
    let _e385 = pixels;
    if (_e385 <= 1f) {
        return 1f;
    }
    let _e387 = pixels;
    weight_2 = smoothstep(1f, 4f, _e387);
    let _e389 = (*dpdx_4);
    let _e390 = (*dpdy_4);
    plane_12 = cross(_e389, _e390);
    let _e392 = plane_12;
    let _e393 = plane_12;
    area = dot(_e392, _e393);
    let _e395 = area;
    if (_e395 > 0.00000000000000000001f) {
        let _e397 = plane_12;
        let _e398 = area;
        local_23 = (_e397 * inverseSqrt(_e398));
    } else {
        let _e401 = (*n_16);
        local_23 = _e401;
    }
    let _e402 = local_23;
    plane_12 = _e402;
    let _e403 = plane_12;
    let _e404 = (*l_5);
    if (dot(_e403, _e404) < 0f) {
        let _e407 = plane_12;
        plane_12 = -(_e407);
    }
    let _e409 = reach_3;
    let _e411 = (*dpdx_4);
    let _e413 = (*dpdy_4);
    clearance = max((0.01f * _e409), (0.1f * min(length(_e411), length(_e413))));
    let _e418 = origin_1;
    let _e420 = unnamed.cameraViewProjection;
    let _e421 = plane_12;
    let _e422 = reach_3;
    let _e424 = (_e421 * (0.02f * _e422));
    start_1 = (_e418 + (_e420 * vec4<f32>(_e424.x, _e424.y, _e424.z, 0f)));
    k_3 = 1i;
    loop {
        let _e431 = k_3;
        if (_e431 <= 8i) {
            let _e433 = k_3;
            t_3 = (f32(_e433) / 8f);
            let _e436 = start_1;
            let _e437 = delta_1;
            let _e438 = t_3;
            clip_4 = (_e436 + (_e437 * _e438));
            let _e442 = clip_4[3u];
            if (_e442 <= 0f) {
                break;
            }
            let _e444 = clip_4;
            let _e447 = clip_4[3u];
            ndc_6 = (_e444.xyz / vec3(_e447));
            let _e450 = ndc_6;
            let _e454 = any((abs(_e450.xy) > vec2<f32>(1f, 1f)));
            phi_1527_ = _e454;
            if !(_e454) {
                let _e457 = ndc_6[2u];
                phi_1527_ = (_e457 < 0f);
            }
            let _e460 = phi_1527_;
            phi_1534_ = _e460;
            if !(_e460) {
                let _e463 = ndc_6[2u];
                phi_1534_ = (_e463 > 1f);
            }
            let _e466 = phi_1534_;
            if _e466 {
                break;
            }
            let _e467 = ndc_6;
            let _e472 = size_6;
            let _e474 = size_6;
            let _e481 = size_6;
            uv_8 = ((floor(clamp((((_e467.xy * 0.5f) + vec2(0.5f)) * _e472), vec2<f32>(0f, 0f), (_e474 - vec2(1f)))) + vec2(0.5f)) / _e481);
            let _e483 = uv_8;
            center_2 = ((_e483 * 2f) - vec2(1f));
            let _e488 = uv_8[1u];
            uv_8[1u] = (1f - _e488);
            let _e491 = uv_8;
            let _e492 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e491, 0f);
            d_10 = _e492.x;
            let _e494 = d_10;
            let _e496 = ndc_6[2u];
            if (_e494 >= _e496) {
                continue;
            }
            let _e498 = uv_8;
            let _e499 = size_6;
            let _e501 = gl_FragCoord_1;
            offset_13 = ((_e498 * _e499) - _e501.xy);
            let _e505 = gl_FragCoord_1[2u];
            let _e506 = (*depthSlope_2);
            let _e507 = offset_13;
            expected = (_e505 + dot(_e506, _e507));
            let _e510 = d_10;
            let _e511 = expected;
            let _e515 = offset_13[0u];
            let _e519 = offset_13[1u];
            if (abs((_e510 - _e511)) <= (0.0000004f * ((1f + abs(_e515)) + abs(_e519)))) {
                continue;
            }
            let _e525 = unnamed.cameraInverse;
            let _e526 = center_2;
            let _e527 = d_10;
            hit_2 = (_e525 * vec4<f32>(_e526.x, _e526.y, _e527, 1f));
            let _e533 = hit_2[3u];
            let _e534 = hit_2;
            let _e537 = (_e534.xyz / vec3(_e533));
            hit_2[0u] = _e537.x;
            hit_2[1u] = _e537.y;
            hit_2[2u] = _e537.z;
            let _e544 = hit_2;
            let _e546 = (*p_14);
            let _e548 = plane_12;
            let _e550 = clearance;
            if (dot((_e544.xyz - _e546), _e548) <= _e550) {
                continue;
            }
            let _e552 = (*p_14);
            let _e553 = plane_12;
            let _e555 = (*l_5);
            let _e556 = t_3;
            let _e559 = reach_3;
            q_16 = (_e552 + (((_e553 * 0.02f) + (_e555 * _e556)) * _e559));
            let _e563 = unnamed_1.camera;
            let _e565 = q_16;
            let _e568 = unnamed_1.camera;
            let _e570 = hit_2;
            gap_2 = (distance(_e563.xyz, _e565) - distance(_e568.xyz, _e570.xyz));
            let _e574 = gap_2;
            let _e575 = reach_3;
            let _e578 = gap_2;
            let _e579 = reach_3;
            if ((_e574 > (0.01f * _e575)) && (_e578 < _e579)) {
                let _e582 = k_3;
                let _e586 = weight_2;
                return mix(1f, (f32((_e582 - 1i)) / 8f), _e586);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e588 = k_3;
            k_3 = (_e588 + 1i);
        }
    }
    return 1f;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) cardWorld: vec3<f32>, @location(0) @interpolate(flat) instanceTint: vec3<f32>, @location(3) @interpolate(flat) turn0_: vec4<f32>, @location(4) @interpolate(flat) turn1_: vec4<f32>, @location(5) @interpolate(flat) turn2_: vec4<f32>, @location(2) swayed: vec3<f32>, @location(6) cardPoint: vec3<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec3<f32>, @location(12) @interpolate(flat) viewRows: vec3<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    cardWorld_1 = cardWorld;
    instanceTint_1 = instanceTint;
    turn0_1 = turn0_;
    turn1_1 = turn1_;
    turn2_1 = turn2_;
    swayed_1 = swayed;
    cardPoint_1 = cardPoint;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    viewColumns_1 = viewColumns;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
    let _e29 = pixel;
    return _e29;
}
