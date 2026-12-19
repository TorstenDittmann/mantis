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
}

struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 32>,
}

@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(3) @binding(1)
var<uniform> unnamed_1: Fog;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e112 = (*c);
    (*c) = clamp(_e112, vec3(0f), vec3(1f));
    let _e116 = (*c);
    let _e121 = (*c);
    let _e123 = (*c);
    return select(((pow(_e116, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e121 * 12.92f), (_e123 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e113 = (*p);
    a = fract((_e113.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e117 = a;
    let _e118 = a;
    let _e123 = a;
    a = (_e123 + vec3(dot(_e117, (_e118.yzx + vec3(33.33f)))));
    let _e127 = a[0u];
    let _e129 = a[1u];
    let _e132 = a[2u];
    return fract(((_e127 + _e129) * _e132));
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
    var inside: f32;
    var edge: f32;

    let _e125 = unnamed.weatherData[1i][3u];
    count = i32(_e125);
    let _e129 = unnamed.weatherData[2i];
    let _e134 = unnamed.weatherData[3i][3u];
    slant = (_e129.xy / vec2(max(_e134, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e138 = i;
        if (_e138 < 8i) {
            let _e140 = i;
            let _e141 = count;
            if (_e140 >= _e141) {
                break;
            }
            let _e143 = i;
            let _e148 = unnamed.weatherData[(4i + (2i * _e143))];
            lo = _e148.xyz;
            let _e150 = i;
            let _e155 = unnamed.weatherData[(5i + (2i * _e150))];
            hi = _e155.xyz;
            let _e158 = lo[1u];
            let _e160 = (*p_1)[1u];
            h = (_e158 - _e160);
            let _e162 = h;
            if (_e162 < 0f) {
                continue;
            }
            let _e164 = (*p_1);
            let _e166 = slant;
            let _e167 = h;
            q = (_e164.xz - (_e166 * _e167));
            let _e171 = q[0u];
            let _e173 = lo[0u];
            let _e176 = hi[0u];
            let _e178 = q[0u];
            let _e182 = q[1u];
            let _e184 = lo[2u];
            let _e187 = hi[2u];
            let _e189 = q[1u];
            inside = min(min((_e171 - _e173), (_e176 - _e178)), min((_e182 - _e184), (_e187 - _e189)));
            let _e193 = h;
            edge = (0.08f + (0.03f * _e193));
            let _e196 = cover;
            let _e197 = edge;
            let _e199 = edge;
            let _e200 = inside;
            cover = max(_e196, smoothstep(-(_e197), _e199, _e200));
            continue;
        } else {
            break;
        }
        continuing {
            let _e203 = i;
            i = (_e203 + 1i);
        }
    }
    let _e205 = cover;
    return _e205;
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time: ptr<function, f32>, sky: ptr<function, vec3<f32>>, sunlit: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle: f32;
    var tangent: vec2<f32>;
    var sum: vec3<f32>;
    var covered: f32;
    var layer: i32;
    var radius: f32;
    var t: f32;
    var p_2: vec3<f32>;
    var param: vec3<f32>;
    var u: f32;
    var seed: f32;
    var fall: f32;
    var x: f32;
    var y: f32;
    var cell: vec2<f32>;
    var h_1: f32;
    var param_1: vec2<f32>;
    var cx: f32;
    var param_2: vec2<f32>;
    var cy: f32;
    var param_3: vec2<f32>;
    var across: f32;
    var along: f32;
    var a_1: f32;
    var fall_1: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_1: vec2<f32>;
    var param_4: vec2<f32>;
    var center: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;
    var param_7: vec2<f32>;
    var r: f32;
    var a_2: f32;

    let _e159 = unnamed.weatherData[0i][3u];
    rain = _e159;
    let _e163 = unnamed.weatherData[2i][2u];
    snow = _e163;
    let _e164 = (*ray);
    let _e166 = (*ray);
    flat2_ = dot(_e164.xz, _e166.xz);
    let _e169 = rain;
    let _e170 = snow;
    let _e173 = flat2_;
    if (((_e169 + _e170) <= 0f) || (_e173 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e176 = flat2_;
    flatLength = sqrt(_e176);
    let _e179 = (*ray)[2u];
    let _e181 = (*ray)[0u];
    angle = atan2(_e179, _e181);
    let _e184 = (*ray)[2u];
    let _e187 = (*ray)[0u];
    let _e189 = flatLength;
    tangent = (vec2<f32>(-(_e184), _e187) / vec2(_e189));
    sum = vec3<f32>(0f, 0f, 0f);
    covered = 0f;
    layer = 0i;
    loop {
        let _e192 = layer;
        if (_e192 < 4i) {
            let _e194 = layer;
            radius = (1.5f * exp2(f32(_e194)));
            let _e198 = radius;
            let _e199 = flatLength;
            t = (_e198 / _e199);
            let _e201 = t;
            let _e202 = (*dist);
            if (_e201 >= _e202) {
                break;
            }
            let _e204 = (*eye);
            let _e205 = (*ray);
            let _e206 = t;
            p_2 = (_e204 + (_e205 * _e206));
            let _e209 = p_2;
            param = _e209;
            let _e210 = shelterCover_u0028_vf3_u003b((&param));
            if (_e210 > 0.5f) {
                continue;
            }
            let _e212 = angle;
            let _e213 = radius;
            u = (_e212 * _e213);
            let _e215 = layer;
            seed = (f32(_e215) * 13.7f);
            let _e218 = rain;
            if (_e218 > 0f) {
                fall = 9f;
                let _e220 = u;
                let _e222 = p_2[1u];
                let _e225 = unnamed.weatherData[2i];
                let _e227 = tangent;
                let _e230 = fall;
                x = (_e220 + ((_e222 * dot(_e225.xy, _e227)) / _e230));
                let _e234 = p_2[1u];
                let _e235 = fall;
                let _e236 = (*time);
                y = (_e234 + (_e235 * _e236));
                let _e239 = x;
                let _e241 = y;
                let _e245 = seed;
                cell = (floor(vec2<f32>((_e239 / 0.25f), (_e241 / 2.5f))) + vec2(_e245));
                let _e248 = cell;
                param_1 = _e248;
                let _e249 = hash21_u0028_vf2_u003b((&param_1));
                h_1 = _e249;
                let _e250 = h_1;
                let _e251 = rain;
                if (_e250 < _e251) {
                    let _e253 = x;
                    let _e257 = cell;
                    param_2 = (_e257 + vec2(3.1f));
                    let _e260 = hash21_u0028_vf2_u003b((&param_2));
                    cx = (((floor((_e253 / 0.25f)) + 0.2f) + (0.6f * _e260)) * 0.25f);
                    let _e264 = y;
                    let _e267 = cell;
                    param_3 = (_e267 + vec2(7.7f));
                    let _e270 = hash21_u0028_vf2_u003b((&param_3));
                    cy = ((floor((_e264 / 2.5f)) + (_e270 * 0.5f)) * 2.5f);
                    let _e274 = x;
                    let _e275 = cx;
                    let _e278 = radius;
                    across = (abs((_e274 - _e275)) / (0.004f + (0.002f * _e278)));
                    let _e282 = y;
                    let _e283 = cy;
                    along = ((_e282 - _e283) / 0.55f);
                    let _e286 = across;
                    let _e289 = along;
                    let _e292 = along;
                    a_1 = ((((1f - smoothstep(0.4f, 1f, _e286)) * step(0f, _e289)) * step(_e292, 1f)) * 0.4f);
                    let _e296 = a_1;
                    let _e297 = covered;
                    let _e300 = (*sky);
                    let _e302 = (*sunlit);
                    let _e306 = sum;
                    sum = (_e306 + (((_e300 * 0.8f) + (_e302 * 0.5f)) * (_e296 * (1f - _e297))));
                    let _e308 = a_1;
                    let _e309 = covered;
                    let _e312 = covered;
                    covered = (_e312 + (_e308 * (1f - _e309)));
                }
            }
            let _e314 = snow;
            if (_e314 > 0f) {
                fall_1 = 1.4f;
                let _e316 = u;
                let _e318 = p_2[1u];
                let _e321 = unnamed.weatherData[2i];
                let _e323 = tangent;
                let _e326 = fall_1;
                x_1 = (_e316 + ((_e318 * dot(_e321.xy, _e323)) / _e326));
                let _e330 = p_2[1u];
                let _e331 = fall_1;
                let _e332 = (*time);
                y_1 = (_e330 + (_e331 * _e332));
                let _e335 = x_1;
                let _e336 = y_1;
                let _e341 = seed;
                cell_1 = ((floor((vec2<f32>(_e335, _e336) / vec2(0.35f))) + vec2(_e341)) + vec2(41f));
                let _e346 = cell_1;
                param_4 = _e346;
                let _e347 = hash21_u0028_vf2_u003b((&param_4));
                let _e348 = snow;
                if (_e347 < _e348) {
                    let _e350 = x_1;
                    let _e351 = y_1;
                    let _e358 = cell_1;
                    param_5 = (_e358 + vec2(1.3f));
                    let _e361 = hash21_u0028_vf2_u003b((&param_5));
                    let _e362 = cell_1;
                    param_6 = (_e362 + vec2(9.1f));
                    let _e365 = hash21_u0028_vf2_u003b((&param_6));
                    center = (((floor((vec2<f32>(_e350, _e351) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e361, _e365) * 0.6f)) * 0.35f);
                    let _e370 = (*time);
                    let _e372 = cell_1;
                    param_7 = (_e372 + vec2(4.4f));
                    let _e375 = hash21_u0028_vf2_u003b((&param_7));
                    let _e381 = center[0u];
                    center[0u] = (_e381 + (0.06f * sin(((_e370 * 1.7f) + (6.28f * _e375)))));
                    let _e384 = x_1;
                    let _e385 = y_1;
                    let _e387 = center;
                    let _e390 = radius;
                    r = (length((vec2<f32>(_e384, _e385) - _e387)) / (0.012f + (0.004f * _e390)));
                    let _e394 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e394)) * 0.85f);
                    let _e398 = a_2;
                    let _e399 = covered;
                    let _e403 = (*sky);
                    let _e404 = (*sunlit);
                    let _e407 = sum;
                    sum = (_e407 + ((_e403 + _e404) * ((_e398 * (1f - _e399)) * 0.9f)));
                    let _e409 = a_2;
                    let _e410 = covered;
                    let _e413 = covered;
                    covered = (_e413 + (_e409 * (1f - _e410)));
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e415 = layer;
            layer = (_e415 + 1i);
        }
    }
    let _e417 = sum;
    let _e418 = covered;
    return vec4<f32>(_e417.x, _e417.y, _e417.z, _e418);
}

fn cloudProfile_u0028_f1_u003b(h_2: ptr<function, f32>) -> f32 {
    let _e112 = (*h_2);
    let _e114 = (*h_2);
    return (smoothstep(0f, 0.25f, _e112) * smoothstep(1f, 0.55f, _e114));
}

fn noise2_u0028_vf2_u003b(p_3: ptr<function, vec2<f32>>) -> f32 {
    var q_1: vec2<f32>;
    var f: vec2<f32>;
    var param_8: vec2<f32>;
    var param_9: vec2<f32>;
    var param_10: vec2<f32>;
    var param_11: vec2<f32>;

    let _e118 = (*p_3);
    q_1 = floor(_e118);
    let _e120 = (*p_3);
    f = fract(_e120);
    let _e122 = f;
    let _e123 = f;
    let _e125 = f;
    f = ((_e122 * _e123) * (vec2(3f) - (_e125 * 2f)));
    let _e130 = q_1;
    param_8 = _e130;
    let _e131 = hash21_u0028_vf2_u003b((&param_8));
    let _e132 = q_1;
    param_9 = (_e132 + vec2<f32>(1f, 0f));
    let _e134 = hash21_u0028_vf2_u003b((&param_9));
    let _e136 = f[0u];
    let _e138 = q_1;
    param_10 = (_e138 + vec2<f32>(0f, 1f));
    let _e140 = hash21_u0028_vf2_u003b((&param_10));
    let _e141 = q_1;
    param_11 = (_e141 + vec2<f32>(1f, 1f));
    let _e143 = hash21_u0028_vf2_u003b((&param_11));
    let _e145 = f[0u];
    let _e148 = f[1u];
    return mix(mix(_e131, _e134, _e136), mix(_e140, _e143, _e145), _e148);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_4: vec2<f32>;
    var n: f32;
    var param_12: vec2<f32>;
    var param_13: vec2<f32>;
    var param_14: vec2<f32>;

    let _e120 = (*xz);
    let _e121 = (*motion);
    let _e123 = (*time_1);
    let _e127 = (*motion)[2u];
    p_4 = ((_e120 - (_e121.xy * _e123)) / vec2(_e127));
    let _e130 = p_4;
    param_12 = _e130;
    let _e131 = noise2_u0028_vf2_u003b((&param_12));
    let _e133 = p_4;
    param_13 = ((_e133 * 2.03f) + vec2(7.1f));
    let _e137 = noise2_u0028_vf2_u003b((&param_13));
    let _e140 = p_4;
    param_14 = ((_e140 * 4.11f) + vec2(2.3f));
    let _e144 = noise2_u0028_vf2_u003b((&param_14));
    n = (((0.5f * _e131) + (0.3f * _e137)) + (0.2f * _e144));
    let _e148 = (*layer_1)[2u];
    let _e152 = (*layer_1)[2u];
    let _e155 = n;
    return smoothstep(((1f - _e148) - 0.12f), ((1f - _e152) + 0.12f), _e155);
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_1: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e114 = (*g);
    let _e115 = (*g);
    let _e118 = (*g);
    let _e120 = (*c_1);
    d = ((1f + (_e114 * _e115)) - ((2f * _e118) * _e120));
    let _e123 = (*g);
    let _e124 = (*g);
    let _e127 = d;
    let _e129 = d;
    return ((1f - (_e123 * _e124)) / ((12.566371f * _e127) * sqrt(_e129)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e112 = (*index);
    let _e114 = (*index);
    let _e118 = textureLoad(localLightDataTexture, vec2<i32>((_e112 & 255i), (_e114 >> u32(8i))), 0i);
    return _e118;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_1: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_15: i32;
    var entry: vec2<f32>;
    var local_1: vec2<f32>;
    var first: i32;
    var count_1: i32;
    var sum_1: vec3<f32>;
    var k: i32;
    var item: i32;
    var i_1: i32;
    var param_16: i32;
    var source: vec4<f32>;
    var param_17: i32;
    var intensity: vec4<f32>;
    var param_18: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_19: i32;
    var outer: f32;
    var param_20: i32;
    var angle_1: f32;
    var param_21: f32;
    var param_22: f32;

    let _e153 = unnamed.localLights[0i][0u];
    if (_e153 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e157 = unnamed.localLights[1i];
    grid = _e157;
    let _e160 = unnamed.localLights[2i];
    slices = _e160;
    let _e161 = (*range);
    let _e163 = slices[0u];
    if (_e161 <= _e163) {
        local = 0i;
    } else {
        let _e165 = (*range);
        let _e167 = slices[0u];
        let _e171 = slices[1u];
        local = i32(floor((log((_e165 / _e167)) * _e171)));
    }
    let _e175 = local;
    slice = _e175;
    let _e176 = slice;
    let _e178 = grid[2u];
    if (_e176 >= i32(_e178)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e181 = slice;
    let _e183 = grid[1u];
    let _e187 = (*tile)[1u];
    let _e190 = grid[0u];
    let _e194 = (*tile)[0u];
    cluster = ((((_e181 * i32(_e183)) + _e187) * i32(_e190)) + _e194);
    let _e197 = grid[3u];
    let _e199 = cluster;
    param_15 = (i32(_e197) + (_e199 / 2i));
    let _e202 = lightTexel_u0028_i1_u003b((&param_15));
    ranges = _e202;
    let _e203 = cluster;
    if ((_e203 & 1i) == 0i) {
        let _e206 = ranges;
        local_1 = _e206.xy;
    } else {
        let _e208 = ranges;
        local_1 = _e208.zw;
    }
    let _e210 = local_1;
    entry = _e210;
    let _e212 = entry[0u];
    first = i32(_e212);
    let _e215 = entry[1u];
    count_1 = i32(_e215);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e217 = k;
        let _e218 = count_1;
        if (_e217 < _e218) {
            let _e220 = first;
            let _e221 = k;
            item = (_e220 + _e221);
            let _e224 = slices[2u];
            let _e226 = item;
            param_16 = (i32(_e224) + (_e226 / 4i));
            let _e229 = lightTexel_u0028_i1_u003b((&param_16));
            let _e230 = item;
            let _e231 = (_e230 & 3i);
            i_1 = i32(select(select(select(_e229[0i], _e229[1i], (1i == _e231)), _e229[2i], (2i == _e231)), _e229[3i], (3i == _e231)));
            let _e247 = i_1;
            param_17 = (4i * _e247);
            let _e249 = lightTexel_u0028_i1_u003b((&param_17));
            source = _e249;
            let _e250 = i_1;
            param_18 = ((4i * _e250) + 1i);
            let _e253 = lightTexel_u0028_i1_u003b((&param_18));
            intensity = _e253;
            let _e254 = source;
            let _e256 = (*p_5);
            delta = (_e254.xyz - _e256);
            let _e258 = delta;
            let _e259 = delta;
            d2_ = dot(_e258, _e259);
            let _e262 = source[3u];
            let _e264 = source[3u];
            r2_ = (_e262 * _e264);
            let _e266 = d2_;
            let _e268 = d2_;
            let _e269 = r2_;
            if ((_e266 <= 0.00000000000000000001f) || (_e268 >= _e269)) {
                continue;
            }
            let _e272 = delta;
            let _e273 = d2_;
            toward = (_e272 * inverseSqrt(_e273));
            let _e276 = d2_;
            let _e277 = r2_;
            ratio = (_e276 / _e277);
            let _e279 = ratio;
            let _e280 = ratio;
            cutoff = max(0f, (1f - (_e279 * _e280)));
            let _e284 = cutoff;
            let _e285 = cutoff;
            let _e287 = d2_;
            attenuation = ((_e284 * _e285) / max(_e287, 0.01f));
            let _e291 = intensity[3u];
            if (_e291 > 0.5f) {
                let _e293 = i_1;
                param_19 = ((4i * _e293) + 2i);
                let _e296 = lightTexel_u0028_i1_u003b((&param_19));
                cone = _e296;
                let _e297 = i_1;
                param_20 = ((4i * _e297) + 3i);
                let _e300 = lightTexel_u0028_i1_u003b((&param_20));
                outer = _e300.x;
                let _e302 = cone;
                let _e304 = toward;
                angle_1 = dot(_e302.xyz, -(_e304));
                let _e307 = angle_1;
                let _e309 = cone[3u];
                if (_e307 <= _e309) {
                    continue;
                }
                let _e311 = outer;
                let _e313 = cone[3u];
                if (_e311 > _e313) {
                    let _e316 = cone[3u];
                    let _e317 = outer;
                    let _e318 = angle_1;
                    let _e320 = attenuation;
                    attenuation = (_e320 * smoothstep(_e316, _e317, _e318));
                }
            }
            let _e322 = intensity;
            let _e324 = attenuation;
            let _e326 = (*ray_1);
            let _e327 = toward;
            let _e329 = (*g_1);
            param_21 = _e329;
            param_22 = dot(_e326, _e327);
            let _e330 = phase_u0028_f1_u003b_f1_u003b((&param_21), (&param_22));
            let _e332 = sum_1;
            sum_1 = (_e332 + ((_e322.xyz * _e324) * _e330));
            continue;
        } else {
            break;
        }
        continuing {
            let _e334 = k;
            k = (_e334 + 1i);
        }
    }
    let _e336 = sum_1;
    return _e336;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_6: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth: f32;
    var param_23: vec2<f32>;
    var param_24: f32;
    var param_25: vec4<f32>;
    var param_26: vec4<f32>;
    var phi_237_: bool;
    var phi_245_: bool;

    let _e123 = (*layer_2)[1u];
    let _e124 = (_e123 <= 0f);
    phi_237_ = _e124;
    if !(_e124) {
        let _e127 = (*motion_1)[3u];
        phi_237_ = (_e127 <= 0f);
    }
    let _e130 = phi_237_;
    phi_245_ = _e130;
    if !(_e130) {
        let _e133 = (*l)[1u];
        phi_245_ = (_e133 <= 0.01f);
    }
    let _e136 = phi_245_;
    if _e136 {
        return 1f;
    }
    let _e138 = (*layer_2)[0u];
    let _e140 = (*layer_2)[1u];
    let _e144 = (*p_6)[1u];
    let _e147 = (*l)[1u];
    t_1 = (((_e138 + (0.5f * _e140)) - _e144) / _e147);
    let _e149 = t_1;
    if (_e149 <= 0f) {
        return 1f;
    }
    let _e151 = (*p_6);
    let _e153 = (*l);
    let _e155 = t_1;
    param_23 = (_e151.xz + (_e153.xz * _e155));
    let _e158 = (*time_2);
    param_24 = _e158;
    let _e159 = (*layer_2);
    param_25 = _e159;
    let _e160 = (*motion_1);
    param_26 = _e160;
    let _e161 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26));
    let _e163 = (*layer_2)[3u];
    let _e166 = (*layer_2)[1u];
    let _e170 = (*l)[1u];
    depth = ((((_e161 * _e163) * _e166) * 0.6f) / _e170);
    let _e172 = depth;
    let _e176 = (*motion_1)[3u];
    return mix(1f, exp(-(_e172)), _e176);
}

fn sunShadow_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var c_2: vec4<f32>;
    var q_2: vec3<f32>;
    var uv: vec2<f32>;
    var depth_1: f32;
    var i_2: i32;
    var c_3: vec4<f32>;
    var uv_1: vec2<f32>;
    var z: f32;
    var phi_861_: bool;
    var phi_868_: bool;
    var phi_952_: bool;
    var phi_959_: bool;

    let _e123 = unnamed.cascadeView[3u];
    count_2 = i32(_e123);
    let _e125 = count_2;
    if (_e125 == 0i) {
        let _e129 = unnamed_1.fogMatrices[1i];
        let _e130 = (*p_7);
        c_2 = (_e129 * vec4<f32>(_e130.x, _e130.y, _e130.z, 1f));
        let _e136 = c_2;
        let _e139 = c_2[3u];
        q_2 = (_e136.xyz / vec3(_e139));
        let _e142 = q_2;
        uv = ((_e142.xy * 0.5f) + vec2(0.5f));
        let _e148 = uv[1u];
        uv[1u] = (1f - _e148);
        let _e151 = uv;
        let _e153 = any((_e151 < vec2<f32>(0f, 0f)));
        phi_861_ = _e153;
        if !(_e153) {
            let _e155 = uv;
            phi_861_ = any((_e155 > vec2<f32>(1f, 1f)));
        }
        let _e159 = phi_861_;
        phi_868_ = _e159;
        if !(_e159) {
            let _e162 = q_2[2u];
            phi_868_ = (_e162 > 1f);
        }
        let _e165 = phi_868_;
        if _e165 {
            return 1f;
        }
        let _e167 = q_2[2u];
        let _e169 = uv;
        let _e170 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e169, 0f);
        return step((_e167 - 0.0015f), _e170.x);
    }
    let _e173 = (*p_7);
    let _e176 = unnamed_1.fogData[0i];
    let _e180 = unnamed.cascadeView;
    depth_1 = dot((_e173 - _e176.xyz), _e180.xyz);
    i_2 = 0i;
    loop {
        let _e183 = i_2;
        if (_e183 < 4i) {
            let _e185 = i_2;
            let _e186 = count_2;
            if (_e185 >= _e186) {
                break;
            }
            let _e188 = depth_1;
            let _e189 = i_2;
            let _e192 = unnamed.cascadeSplits[_e189];
            if (_e188 > _e192) {
                continue;
            }
            let _e194 = i_2;
            let _e197 = unnamed.cascadeMatrices[_e194];
            let _e198 = (*p_7);
            c_3 = (_e197 * vec4<f32>(_e198.x, _e198.y, _e198.z, 1f));
            let _e204 = c_3;
            uv_1 = ((_e204.xy * 0.5f) + vec2(0.5f));
            let _e210 = uv_1[1u];
            uv_1[1u] = (1f - _e210);
            let _e213 = uv_1;
            let _e215 = any((_e213 < vec2<f32>(0f, 0f)));
            phi_952_ = _e215;
            if !(_e215) {
                let _e217 = uv_1;
                phi_952_ = any((_e217 > vec2<f32>(1f, 1f)));
            }
            let _e221 = phi_952_;
            phi_959_ = _e221;
            if !(_e221) {
                let _e224 = c_3[2u];
                phi_959_ = (_e224 > 1f);
            }
            let _e227 = phi_959_;
            if _e227 {
                return 1f;
            }
            let _e229 = c_3[2u];
            let _e230 = i_2;
            let _e233 = unnamed.cascadeTexels[_e230];
            let _e235 = i_2;
            let _e238 = unnamed.cascadeDepths[_e235];
            z = (_e229 - ((1.5f * _e233) / _e238));
            let _e241 = z;
            let _e242 = i_2;
            let _e245 = uv_1[0u];
            let _e247 = count_2;
            let _e251 = uv_1[1u];
            let _e253 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e242) + _e245) / f32(_e247)), _e251), 0f);
            return step(_e241, _e253.x);
        } else {
            break;
        }
        continuing {
            let _e256 = i_2;
            i_2 = (_e256 + 1i);
        }
    }
    return 1f;
}

fn dither_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    let _e112 = (*p_8);
    return fract((52.982918f * fract(dot(_e112, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn main_1() {
    var size: vec2<i32>;
    var texel: vec2<i32>;
    var ndc: vec2<f32>;
    var d_1: f32;
    var sky_1: bool;
    var hit: vec4<f32>;
    var eye_1: vec3<f32>;
    var l_1: vec3<f32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var time_3: f32;
    var g_2: f32;
    var limit: f32;
    var steps: i32;
    var rows: vec2<f32>;
    var dt: f32;
    var offset: f32;
    var param_27: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_1: vec2<i32>;
    var volumes: i32;
    var clouds: bool;
    var sunPhase: f32;
    var param_28: f32;
    var param_29: f32;
    var haze: f32;
    var scattered: vec3<f32>;
    var transmittance: f32;
    var k_1: i32;
    var t_2: f32;
    var p_9: vec3<f32>;
    var fog: f32;
    var param_30: vec3<f32>;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_2: vec3<f32>;
    var r2_1: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_31: vec2<f32>;
    var param_32: vec2<f32>;
    var density: f32;
    var sun: f32;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: f32;
    var param_37: vec4<f32>;
    var param_38: vec4<f32>;
    var light: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: f32;
    var param_41: vec2<i32>;
    var param_42: vec3<f32>;
    var param_43: f32;
    var fade: f32;
    var lo_1: f32;
    var hi_1: f32;
    var start: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_44: f32;
    var param_45: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_10: vec3<f32>;
    var h_3: f32;
    var cover_1: f32;
    var param_46: vec2<f32>;
    var param_47: f32;
    var param_48: vec4<f32>;
    var param_49: vec4<f32>;
    var density_1: f32;
    var param_50: f32;
    var above: f32;
    var sunlit_1: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var reach: f32;
    var near: vec3<f32>;
    var sky_2: vec3<f32>;
    var sunlit_2: vec3<f32>;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: f32;
    var param_55: vec4<f32>;
    var param_56: vec4<f32>;
    var param_57: vec3<f32>;
    var param_58: f32;
    var param_59: vec2<i32>;
    var param_60: vec3<f32>;
    var param_61: f32;
    var drops: vec4<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: f32;
    var param_65: f32;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_3: vec3<f32>;
    var param_68: vec3<f32>;
    var phi_1357_: bool;
    var phi_1436_: bool;
    var phi_1573_: bool;
    var phi_1727_: bool;

    let _e224 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e224);
    let _e226 = gl_FragCoord_1;
    let _e229 = size;
    texel = min(vec2<i32>(_e226.xy), (_e229 - vec2(1i)));
    let _e233 = gl_FragCoord_1;
    let _e235 = size;
    ndc = (((_e233.xy / vec2<f32>(_e235)) * 2f) - vec2(1f));
    let _e242 = ndc[1u];
    ndc[1u] = -(_e242);
    let _e245 = texel;
    let _e246 = textureLoad(sceneDepthTexture, _e245, 0i);
    d_1 = _e246.x;
    let _e248 = d_1;
    sky_1 = (_e248 >= 1f);
    let _e252 = unnamed_1.fogMatrices[0i];
    let _e253 = ndc;
    let _e254 = d_1;
    hit = (_e252 * vec4<f32>(_e253.x, _e253.y, _e254, 1f));
    let _e261 = unnamed_1.fogData[0i];
    eye_1 = _e261.xyz;
    let _e265 = unnamed_1.fogData[1i];
    l_1 = normalize(_e265.xyz);
    let _e268 = hit;
    let _e271 = hit[3u];
    let _e274 = eye_1;
    path = ((_e268.xyz / vec3(_e271)) - _e274);
    let _e276 = path;
    dist_1 = length(_e276);
    let _e278 = dist_1;
    let _e280 = !((_e278 > 0.00001f));
    phi_1357_ = _e280;
    if !(_e280) {
        let _e282 = dist_1;
        phi_1357_ = !((_e282 < 1000000000000000000000000000000f));
    }
    let _e286 = phi_1357_;
    if _e286 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e287 = path;
    let _e288 = dist_1;
    ray_2 = (_e287 / vec3(_e288));
    let _e294 = unnamed_1.fogData[0i][3u];
    time_3 = _e294;
    let _e298 = unnamed_1.fogData[3i][2u];
    g_2 = _e298;
    let _e299 = dist_1;
    let _e303 = unnamed_1.fogData[3i][3u];
    limit = min(_e299, _e303);
    let _e308 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e308), 1i);
    let _e311 = gl_FragCoord_1;
    rows = _e311.xy;
    let _e314 = size[1u];
    let _e317 = rows[1u];
    rows[1u] = (f32(_e314) - _e317);
    let _e320 = limit;
    let _e321 = steps;
    dt = (_e320 / f32(_e321));
    let _e324 = rows;
    param_27 = _e324;
    let _e325 = dither_u0028_vf2_u003b((&param_27));
    offset = _e325;
    let _e328 = unnamed.localLights[1i];
    grid_1 = _e328;
    let _e329 = ndc;
    let _e333 = grid_1;
    let _e337 = grid_1;
    tile_1 = vec2<i32>(clamp(floor((((_e329 * 0.5f) + vec2(0.5f)) * _e333.xy)), vec2<f32>(0f, 0f), max((_e337.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e347 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e347);
    let _e352 = unnamed_1.fogData[6i][1u];
    let _e353 = (_e352 > 0f);
    phi_1436_ = _e353;
    if _e353 {
        let _e357 = unnamed_1.fogData[7i][3u];
        phi_1436_ = (_e357 > 0f);
    }
    let _e360 = phi_1436_;
    clouds = _e360;
    let _e364 = unnamed_1.fogData[4i][0u];
    let _e366 = ray_2;
    let _e367 = l_1;
    let _e369 = g_2;
    param_28 = _e369;
    param_29 = dot(_e366, _e367);
    let _e370 = phase_u0028_f1_u003b_f1_u003b((&param_28), (&param_29));
    sunPhase = ((3.1415927f * _e364) * _e370);
    let _e375 = unnamed.weatherData[0i][3u];
    let _e380 = unnamed.weatherData[2i][2u];
    haze = ((0.012f * _e375) + (0.03f * _e380));
    scattered = vec3<f32>(0f, 0f, 0f);
    transmittance = 1f;
    k_1 = 0i;
    loop {
        let _e383 = k_1;
        if (_e383 < 256i) {
            let _e385 = k_1;
            let _e386 = steps;
            if (_e385 >= _e386) {
                break;
            }
            let _e388 = k_1;
            let _e390 = offset;
            let _e392 = dt;
            t_2 = ((f32(_e388) + _e390) * _e392);
            let _e394 = eye_1;
            let _e395 = ray_2;
            let _e396 = t_2;
            p_9 = (_e394 + (_e395 * _e396));
            let _e402 = unnamed_1.fogData[2i][3u];
            let _e406 = unnamed_1.fogData[3i][1u];
            let _e409 = p_9[1u];
            let _e413 = unnamed_1.fogData[3i][0u];
            fog = (_e402 * exp((-(_e406) * max((_e409 - _e413), 0f))));
            let _e419 = haze;
            if (_e419 > 0f) {
                let _e421 = haze;
                let _e422 = p_9;
                param_30 = _e422;
                let _e423 = shelterCover_u0028_vf3_u003b((&param_30));
                let _e426 = fog;
                fog = (_e426 + (_e421 * (1f - _e423)));
            }
            let _e428 = fog;
            extinction = _e428;
            let _e431 = unnamed_1.fogData[2i];
            let _e433 = fog;
            albedo = (_e431.xyz * _e433);
            v = 0i;
            loop {
                let _e435 = v;
                if (_e435 < 8i) {
                    let _e437 = v;
                    let _e438 = volumes;
                    if (_e437 >= _e438) {
                        break;
                    }
                    let _e440 = v;
                    let _e445 = unnamed_1.fogData[(8i + (3i * _e440))];
                    sphere = _e445;
                    let _e446 = v;
                    let _e451 = unnamed_1.fogData[(9i + (3i * _e446))];
                    material = _e451;
                    let _e452 = p_9;
                    let _e453 = sphere;
                    local_2 = (_e452 - _e453.xyz);
                    let _e456 = local_2;
                    let _e457 = local_2;
                    let _e460 = sphere[3u];
                    let _e462 = sphere[3u];
                    r2_1 = (dot(_e456, _e457) / (_e460 * _e462));
                    let _e465 = r2_1;
                    let _e466 = (_e465 >= 1f);
                    phi_1573_ = _e466;
                    if !(_e466) {
                        let _e469 = material[3u];
                        phi_1573_ = (_e469 <= 0f);
                    }
                    let _e472 = phi_1573_;
                    if _e472 {
                        continue;
                    }
                    let _e473 = local_2;
                    let _e474 = v;
                    let _e479 = unnamed_1.fogData[(10i + (3i * _e474))];
                    let _e481 = time_3;
                    let _e485 = sphere[3u];
                    w = ((_e473 - (_e479.xyz * _e481)) * (3f / _e485));
                    let _e488 = w;
                    param_31 = (_e488.xz + vec2(1.7f));
                    let _e492 = noise2_u0028_vf2_u003b((&param_31));
                    let _e493 = w;
                    param_32 = ((_e493.xy * 1.3f) + vec2(4.1f));
                    let _e498 = noise2_u0028_vf2_u003b((&param_32));
                    billow = (0.5f * (_e492 + _e498));
                    let _e502 = material[3u];
                    let _e503 = r2_1;
                    let _e506 = r2_1;
                    let _e509 = billow;
                    density = (((_e502 * (1f - _e503)) * (1f - _e506)) * (0.3f + (1.4f * _e509)));
                    let _e513 = density;
                    let _e514 = extinction;
                    extinction = (_e514 + _e513);
                    let _e516 = material;
                    let _e518 = density;
                    let _e520 = albedo;
                    albedo = (_e520 + (_e516.xyz * _e518));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e522 = v;
                    v = (_e522 + 1i);
                }
            }
            let _e524 = extinction;
            if (_e524 <= 0.0000001f) {
                continue;
            }
            let _e526 = p_9;
            param_33 = _e526;
            let _e527 = sunShadow_u0028_vf3_u003b((&param_33));
            sun = _e527;
            let _e528 = clouds;
            let _e529 = sun;
            if (_e528 && (_e529 > 0f)) {
                let _e532 = p_9;
                param_34 = _e532;
                let _e533 = l_1;
                param_35 = _e533;
                let _e534 = time_3;
                param_36 = _e534;
                let _e537 = unnamed_1.fogData[6i];
                param_37 = _e537;
                let _e540 = unnamed_1.fogData[7i];
                param_38 = _e540;
                let _e541 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
                let _e542 = sun;
                sun = (_e542 * _e541);
            }
            let _e544 = sunPhase;
            let _e545 = sun;
            let _e550 = unnamed_1.fogData[5i];
            light = (vec3((_e544 * _e545)) + _e550.xyz);
            let _e556 = unnamed_1.fogData[4i][1u];
            if (_e556 > 0f) {
                let _e561 = unnamed_1.fogData[4i][1u];
                let _e562 = p_9;
                param_39 = _e562;
                let _e563 = t_2;
                param_40 = _e563;
                let _e564 = tile_1;
                param_41 = _e564;
                let _e565 = ray_2;
                param_42 = _e565;
                let _e566 = g_2;
                param_43 = _e566;
                let _e567 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_39), (&param_40), (&param_41), (&param_42), (&param_43));
                let _e569 = light;
                light = (_e569 + (_e567 * _e561));
            }
            let _e571 = extinction;
            let _e573 = dt;
            fade = exp((-(_e571) * _e573));
            let _e576 = transmittance;
            let _e577 = albedo;
            let _e579 = light;
            let _e581 = fade;
            let _e584 = extinction;
            let _e587 = scattered;
            scattered = (_e587 + ((((_e577 * _e576) * _e579) * (1f - _e581)) / vec3(_e584)));
            let _e589 = fade;
            let _e590 = transmittance;
            transmittance = (_e590 * _e589);
            continue;
        } else {
            break;
        }
        continuing {
            let _e592 = k_1;
            k_1 = (_e592 + 1i);
        }
    }
    let _e594 = sky_1;
    let _e595 = clouds;
    let _e596 = (_e594 && _e595);
    phi_1727_ = _e596;
    if _e596 {
        let _e598 = ray_2[1u];
        phi_1727_ = (_e598 > 0.01f);
    }
    let _e601 = phi_1727_;
    if _e601 {
        let _e605 = unnamed_1.fogData[6i][0u];
        let _e607 = eye_1[1u];
        let _e610 = ray_2[1u];
        lo_1 = ((_e605 - _e607) / _e610);
        let _e615 = unnamed_1.fogData[6i][0u];
        let _e619 = unnamed_1.fogData[6i][1u];
        let _e622 = eye_1[1u];
        let _e625 = ray_2[1u];
        hi_1 = (((_e615 + _e619) - _e622) / _e625);
        let _e627 = lo_1;
        let _e628 = hi_1;
        start = max(min(_e627, _e628), 0f);
        let _e631 = lo_1;
        let _e632 = hi_1;
        let _e634 = start;
        let _e638 = unnamed_1.fogData[6i][1u];
        let _e641 = ray_2[1u];
        end = min(max(_e631, _e632), (_e634 + ((4f * _e638) / max(_e641, 0.2f))));
        let _e647 = ray_2[1u];
        horizon = smoothstep(0.01f, 0.12f, _e647);
        let _e649 = end;
        let _e650 = start;
        let _e652 = horizon;
        if ((_e649 > _e650) && (_e652 > 0f)) {
            let _e655 = steps;
            cloudSteps = max((_e655 / 2i), 4i);
            let _e658 = end;
            let _e659 = start;
            let _e661 = cloudSteps;
            ct = ((_e658 - _e659) / f32(_e661));
            let _e667 = unnamed_1.fogData[4i][0u];
            let _e669 = ray_2;
            let _e670 = l_1;
            param_44 = 0.5f;
            param_45 = dot(_e669, _e670);
            let _e672 = phase_u0028_f1_u003b_f1_u003b((&param_44), (&param_45));
            cloudPhase = ((3.1415927f * _e667) * (0.12f + _e672));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e675 = k_2;
                if (_e675 < 128i) {
                    let _e677 = k_2;
                    let _e678 = cloudSteps;
                    if (_e677 >= _e678) {
                        break;
                    }
                    let _e680 = eye_1;
                    let _e681 = ray_2;
                    let _e682 = start;
                    let _e683 = k_2;
                    let _e685 = offset;
                    let _e687 = ct;
                    p_10 = (_e680 + (_e681 * (_e682 + ((f32(_e683) + _e685) * _e687))));
                    let _e693 = p_10[1u];
                    let _e697 = unnamed_1.fogData[6i][0u];
                    let _e702 = unnamed_1.fogData[6i][1u];
                    h_3 = ((_e693 - _e697) / _e702);
                    let _e704 = p_10;
                    param_46 = _e704.xz;
                    let _e706 = time_3;
                    param_47 = _e706;
                    let _e709 = unnamed_1.fogData[6i];
                    param_48 = _e709;
                    let _e712 = unnamed_1.fogData[7i];
                    param_49 = _e712;
                    let _e713 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_46), (&param_47), (&param_48), (&param_49));
                    cover_1 = _e713;
                    let _e714 = horizon;
                    let _e715 = cover_1;
                    let _e717 = h_3;
                    param_50 = _e717;
                    let _e718 = cloudProfile_u0028_f1_u003b((&param_50));
                    let _e723 = unnamed_1.fogData[6i][3u];
                    density_1 = (((_e714 * _e715) * _e718) * _e723);
                    let _e725 = density_1;
                    if (_e725 <= 0.0000001f) {
                        continue;
                    }
                    let _e727 = cover_1;
                    let _e731 = unnamed_1.fogData[6i][3u];
                    let _e736 = unnamed_1.fogData[6i][1u];
                    let _e738 = h_3;
                    let _e744 = l_1[1u];
                    above = (((((_e727 * _e731) * _e736) * max((1f - _e738), 0f)) * 0.6f) / max(_e744, 0.05f));
                    let _e747 = above;
                    let _e750 = above;
                    let _e756 = l_1[1u];
                    sunlit_1 = (max(exp(-(_e747)), (0.3f * exp((-0.25f * _e750)))) * step(0f, _e756));
                    let _e759 = cloudPhase;
                    let _e760 = sunlit_1;
                    let _e765 = unnamed_1.fogData[5i];
                    light_1 = (vec3((_e759 * _e760)) + (_e765.xyz * 3f));
                    let _e769 = density_1;
                    let _e771 = ct;
                    s = exp((-(_e769) * _e771));
                    let _e774 = cloudTransmittance;
                    let _e775 = light_1;
                    let _e777 = s;
                    let _e780 = cloudLight;
                    cloudLight = (_e780 + ((_e775 * _e774) * (1f - _e777)));
                    let _e782 = s;
                    let _e783 = cloudTransmittance;
                    cloudTransmittance = (_e783 * _e782);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e785 = k_2;
                    k_2 = (_e785 + 1i);
                }
            }
            let _e787 = transmittance;
            let _e788 = cloudLight;
            let _e790 = scattered;
            scattered = (_e790 + (_e788 * _e787));
            let _e792 = cloudTransmittance;
            let _e793 = transmittance;
            transmittance = (_e793 * _e792);
        }
    }
    let _e798 = unnamed.weatherData[0i][3u];
    let _e802 = unnamed.weatherData[2i][2u];
    if ((_e798 + _e802) > 0f) {
        let _e805 = dist_1;
        reach = min(_e805, 3f);
        let _e807 = eye_1;
        let _e808 = ray_2;
        let _e809 = reach;
        near = (_e807 + (_e808 * _e809));
        let _e814 = unnamed_1.fogData[5i];
        let _e820 = unnamed.weatherData[1i][2u];
        let _e823 = unnamed.weatherData[3i];
        sky_2 = ((_e814.xyz * 3.1415927f) + (_e823.xyz * _e820));
        let _e827 = near;
        param_51 = _e827;
        let _e828 = sunShadow_u0028_vf3_u003b((&param_51));
        let _e831 = l_1[1u];
        sunlit_2 = vec3(((0.5f * _e828) * max(_e831, 0f)));
        let _e835 = clouds;
        if _e835 {
            let _e836 = near;
            param_52 = _e836;
            let _e837 = l_1;
            param_53 = _e837;
            let _e838 = time_3;
            param_54 = _e838;
            let _e841 = unnamed_1.fogData[6i];
            param_55 = _e841;
            let _e844 = unnamed_1.fogData[7i];
            param_56 = _e844;
            let _e845 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
            let _e846 = sunlit_2;
            sunlit_2 = (_e846 * _e845);
        }
        let _e851 = unnamed_1.fogData[4i][1u];
        if (_e851 > 0f) {
            let _e856 = unnamed_1.fogData[4i][1u];
            let _e858 = near;
            param_57 = _e858;
            let _e859 = reach;
            param_58 = _e859;
            let _e860 = tile_1;
            param_59 = _e860;
            let _e861 = ray_2;
            param_60 = _e861;
            param_61 = 0f;
            let _e862 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
            let _e864 = sky_2;
            sky_2 = (_e864 + (_e862 * (_e856 * 4f)));
        }
        let _e866 = eye_1;
        param_62 = _e866;
        let _e867 = ray_2;
        param_63 = _e867;
        let _e868 = dist_1;
        param_64 = _e868;
        let _e869 = time_3;
        param_65 = _e869;
        let _e870 = sky_2;
        param_66 = _e870;
        let _e871 = sunlit_2;
        param_67 = _e871;
        let _e872 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_62), (&param_63), (&param_64), (&param_65), (&param_66), (&param_67));
        drops = _e872;
        let _e873 = scattered;
        let _e875 = drops[3u];
        let _e878 = drops;
        scattered = ((_e873 * (1f - _e875)) + _e878.xyz);
        let _e882 = drops[3u];
        let _e884 = transmittance;
        transmittance = (_e884 * (1f - _e882));
    }
    let _e886 = scattered;
    let _e890 = unnamed_1.fogData[1i][3u];
    radiance = (_e886 * _e890);
    let _e895 = unnamed_1.fogData[4i][3u];
    if (_e895 > 0.5f) {
        let _e897 = radiance;
        let _e900 = clamp(_e897, vec3(0f), vec3(65504f));
        let _e901 = transmittance;
        pixel = vec4<f32>(_e900.x, _e900.y, _e900.z, _e901);
        return;
    }
    let _e906 = transmittance;
    coverage = (1f - _e906);
    let _e908 = coverage;
    if (_e908 > 0.00001f) {
        let _e910 = radiance;
        let _e911 = coverage;
        param_68 = (_e910 / vec3(_e911));
        let _e914 = linearToSrgb_u0028_vf3_u003b((&param_68));
        let _e915 = coverage;
        local_3 = (_e914 * _e915);
    } else {
        local_3 = vec3<f32>(0f, 0f, 0f);
    }
    let _e917 = local_3;
    display = _e917;
    let _e918 = display;
    let _e919 = offset;
    let _e922 = coverage;
    let _e927 = max((_e918 + vec3((((_e919 - 0.5f) / 255f) * _e922))), vec3(0f));
    let _e928 = transmittance;
    pixel = vec4<f32>(_e927.x, _e927.y, _e927.z, _e928);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
