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
    fogData: array<vec4<f32>, 33>,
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
    let _e114 = (*c);
    (*c) = clamp(_e114, vec3(0f), vec3(1f));
    let _e118 = (*c);
    let _e123 = (*c);
    let _e125 = (*c);
    return select(((pow(_e118, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e123 * 12.92f), (_e125 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e115 = (*p);
    a = fract((_e115.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e119 = a;
    let _e120 = a;
    let _e125 = a;
    a = (_e125 + vec3(dot(_e119, (_e120.yzx + vec3(33.33f)))));
    let _e129 = a[0u];
    let _e131 = a[1u];
    let _e134 = a[2u];
    return fract(((_e129 + _e131) * _e134));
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

    let _e127 = unnamed.weatherData[1i][3u];
    count = i32(_e127);
    let _e131 = unnamed.weatherData[2i];
    let _e136 = unnamed.weatherData[3i][3u];
    slant = (_e131.xy / vec2(max(_e136, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e140 = i;
        if (_e140 < 8i) {
            let _e142 = i;
            let _e143 = count;
            if (_e142 >= _e143) {
                break;
            }
            let _e145 = i;
            let _e150 = unnamed.weatherData[(4i + (2i * _e145))];
            lo = _e150.xyz;
            let _e152 = i;
            let _e157 = unnamed.weatherData[(5i + (2i * _e152))];
            hi = _e157.xyz;
            let _e160 = lo[1u];
            let _e162 = (*p_1)[1u];
            h = (_e160 - _e162);
            let _e164 = h;
            if (_e164 < 0f) {
                continue;
            }
            let _e166 = (*p_1);
            let _e168 = slant;
            let _e169 = h;
            q = (_e166.xz - (_e168 * _e169));
            let _e173 = q[0u];
            let _e175 = lo[0u];
            let _e178 = hi[0u];
            let _e180 = q[0u];
            let _e184 = q[1u];
            let _e186 = lo[2u];
            let _e189 = hi[2u];
            let _e191 = q[1u];
            inside = min(min((_e173 - _e175), (_e178 - _e180)), min((_e184 - _e186), (_e189 - _e191)));
            let _e195 = h;
            edge = (0.08f + (0.03f * _e195));
            let _e198 = cover;
            let _e199 = edge;
            let _e201 = edge;
            let _e202 = inside;
            cover = max(_e198, smoothstep(-(_e199), _e201, _e202));
            continue;
        } else {
            break;
        }
        continuing {
            let _e205 = i;
            i = (_e205 + 1i);
        }
    }
    let _e207 = cover;
    return _e207;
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

    let _e161 = unnamed.weatherData[0i][3u];
    rain = _e161;
    let _e165 = unnamed.weatherData[2i][2u];
    snow = _e165;
    let _e166 = (*ray);
    let _e168 = (*ray);
    flat2_ = dot(_e166.xz, _e168.xz);
    let _e171 = rain;
    let _e172 = snow;
    let _e175 = flat2_;
    if (((_e171 + _e172) <= 0f) || (_e175 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e178 = flat2_;
    flatLength = sqrt(_e178);
    let _e181 = (*ray)[2u];
    let _e183 = (*ray)[0u];
    angle = atan2(_e181, _e183);
    let _e186 = (*ray)[2u];
    let _e189 = (*ray)[0u];
    let _e191 = flatLength;
    tangent = (vec2<f32>(-(_e186), _e189) / vec2(_e191));
    sum = vec3<f32>(0f, 0f, 0f);
    covered = 0f;
    layer = 0i;
    loop {
        let _e194 = layer;
        if (_e194 < 4i) {
            let _e196 = layer;
            radius = (1.5f * exp2(f32(_e196)));
            let _e200 = radius;
            let _e201 = flatLength;
            t = (_e200 / _e201);
            let _e203 = t;
            let _e204 = (*dist);
            if (_e203 >= _e204) {
                break;
            }
            let _e206 = (*eye);
            let _e207 = (*ray);
            let _e208 = t;
            p_2 = (_e206 + (_e207 * _e208));
            let _e211 = p_2;
            param = _e211;
            let _e212 = shelterCover_u0028_vf3_u003b((&param));
            if (_e212 > 0.5f) {
                continue;
            }
            let _e214 = angle;
            let _e215 = radius;
            u = (_e214 * _e215);
            let _e217 = layer;
            seed = (f32(_e217) * 13.7f);
            let _e220 = rain;
            if (_e220 > 0f) {
                fall = 9f;
                let _e222 = u;
                let _e224 = p_2[1u];
                let _e227 = unnamed.weatherData[2i];
                let _e229 = tangent;
                let _e232 = fall;
                x = (_e222 + ((_e224 * dot(_e227.xy, _e229)) / _e232));
                let _e236 = p_2[1u];
                let _e237 = fall;
                let _e238 = (*time);
                y = (_e236 + (_e237 * _e238));
                let _e241 = x;
                let _e243 = y;
                let _e247 = seed;
                cell = (floor(vec2<f32>((_e241 / 0.25f), (_e243 / 2.5f))) + vec2(_e247));
                let _e250 = cell;
                param_1 = _e250;
                let _e251 = hash21_u0028_vf2_u003b((&param_1));
                h_1 = _e251;
                let _e252 = h_1;
                let _e253 = rain;
                if (_e252 < _e253) {
                    let _e255 = x;
                    let _e259 = cell;
                    param_2 = (_e259 + vec2(3.1f));
                    let _e262 = hash21_u0028_vf2_u003b((&param_2));
                    cx = (((floor((_e255 / 0.25f)) + 0.2f) + (0.6f * _e262)) * 0.25f);
                    let _e266 = y;
                    let _e269 = cell;
                    param_3 = (_e269 + vec2(7.7f));
                    let _e272 = hash21_u0028_vf2_u003b((&param_3));
                    cy = ((floor((_e266 / 2.5f)) + (_e272 * 0.5f)) * 2.5f);
                    let _e276 = x;
                    let _e277 = cx;
                    let _e280 = radius;
                    across = (abs((_e276 - _e277)) / (0.004f + (0.002f * _e280)));
                    let _e284 = y;
                    let _e285 = cy;
                    along = ((_e284 - _e285) / 0.55f);
                    let _e288 = across;
                    let _e291 = along;
                    let _e294 = along;
                    a_1 = ((((1f - smoothstep(0.4f, 1f, _e288)) * step(0f, _e291)) * step(_e294, 1f)) * 0.4f);
                    let _e298 = a_1;
                    let _e299 = covered;
                    let _e302 = (*sky);
                    let _e304 = (*sunlit);
                    let _e308 = sum;
                    sum = (_e308 + (((_e302 * 0.8f) + (_e304 * 0.5f)) * (_e298 * (1f - _e299))));
                    let _e310 = a_1;
                    let _e311 = covered;
                    let _e314 = covered;
                    covered = (_e314 + (_e310 * (1f - _e311)));
                }
            }
            let _e316 = snow;
            if (_e316 > 0f) {
                fall_1 = 1.4f;
                let _e318 = u;
                let _e320 = p_2[1u];
                let _e323 = unnamed.weatherData[2i];
                let _e325 = tangent;
                let _e328 = fall_1;
                x_1 = (_e318 + ((_e320 * dot(_e323.xy, _e325)) / _e328));
                let _e332 = p_2[1u];
                let _e333 = fall_1;
                let _e334 = (*time);
                y_1 = (_e332 + (_e333 * _e334));
                let _e337 = x_1;
                let _e338 = y_1;
                let _e343 = seed;
                cell_1 = ((floor((vec2<f32>(_e337, _e338) / vec2(0.35f))) + vec2(_e343)) + vec2(41f));
                let _e348 = cell_1;
                param_4 = _e348;
                let _e349 = hash21_u0028_vf2_u003b((&param_4));
                let _e350 = snow;
                if (_e349 < _e350) {
                    let _e352 = x_1;
                    let _e353 = y_1;
                    let _e360 = cell_1;
                    param_5 = (_e360 + vec2(1.3f));
                    let _e363 = hash21_u0028_vf2_u003b((&param_5));
                    let _e364 = cell_1;
                    param_6 = (_e364 + vec2(9.1f));
                    let _e367 = hash21_u0028_vf2_u003b((&param_6));
                    center = (((floor((vec2<f32>(_e352, _e353) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e363, _e367) * 0.6f)) * 0.35f);
                    let _e372 = (*time);
                    let _e374 = cell_1;
                    param_7 = (_e374 + vec2(4.4f));
                    let _e377 = hash21_u0028_vf2_u003b((&param_7));
                    let _e383 = center[0u];
                    center[0u] = (_e383 + (0.06f * sin(((_e372 * 1.7f) + (6.28f * _e377)))));
                    let _e386 = x_1;
                    let _e387 = y_1;
                    let _e389 = center;
                    let _e392 = radius;
                    r = (length((vec2<f32>(_e386, _e387) - _e389)) / (0.012f + (0.004f * _e392)));
                    let _e396 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e396)) * 0.85f);
                    let _e400 = a_2;
                    let _e401 = covered;
                    let _e405 = (*sky);
                    let _e406 = (*sunlit);
                    let _e409 = sum;
                    sum = (_e409 + ((_e405 + _e406) * ((_e400 * (1f - _e401)) * 0.9f)));
                    let _e411 = a_2;
                    let _e412 = covered;
                    let _e415 = covered;
                    covered = (_e415 + (_e411 * (1f - _e412)));
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e417 = layer;
            layer = (_e417 + 1i);
        }
    }
    let _e419 = sum;
    let _e420 = covered;
    return vec4<f32>(_e419.x, _e419.y, _e419.z, _e420);
}

fn cloudProfile_u0028_f1_u003b(h_2: ptr<function, f32>) -> f32 {
    let _e114 = (*h_2);
    let _e116 = (*h_2);
    return (smoothstep(0f, 0.25f, _e114) * smoothstep(1f, 0.55f, _e116));
}

fn noise2_u0028_vf2_u003b(p_3: ptr<function, vec2<f32>>) -> f32 {
    var q_1: vec2<f32>;
    var f: vec2<f32>;
    var param_8: vec2<f32>;
    var param_9: vec2<f32>;
    var param_10: vec2<f32>;
    var param_11: vec2<f32>;

    let _e120 = (*p_3);
    q_1 = floor(_e120);
    let _e122 = (*p_3);
    f = fract(_e122);
    let _e124 = f;
    let _e125 = f;
    let _e127 = f;
    f = ((_e124 * _e125) * (vec2(3f) - (_e127 * 2f)));
    let _e132 = q_1;
    param_8 = _e132;
    let _e133 = hash21_u0028_vf2_u003b((&param_8));
    let _e134 = q_1;
    param_9 = (_e134 + vec2<f32>(1f, 0f));
    let _e136 = hash21_u0028_vf2_u003b((&param_9));
    let _e138 = f[0u];
    let _e140 = q_1;
    param_10 = (_e140 + vec2<f32>(0f, 1f));
    let _e142 = hash21_u0028_vf2_u003b((&param_10));
    let _e143 = q_1;
    param_11 = (_e143 + vec2<f32>(1f, 1f));
    let _e145 = hash21_u0028_vf2_u003b((&param_11));
    let _e147 = f[0u];
    let _e150 = f[1u];
    return mix(mix(_e133, _e136, _e138), mix(_e142, _e145, _e147), _e150);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_4: vec2<f32>;
    var n: f32;
    var param_12: vec2<f32>;
    var param_13: vec2<f32>;
    var param_14: vec2<f32>;

    let _e122 = (*xz);
    let _e123 = (*motion);
    let _e125 = (*time_1);
    let _e129 = (*motion)[2u];
    p_4 = ((_e122 - (_e123.xy * _e125)) / vec2(_e129));
    let _e132 = p_4;
    param_12 = _e132;
    let _e133 = noise2_u0028_vf2_u003b((&param_12));
    let _e135 = p_4;
    param_13 = ((_e135 * 2.03f) + vec2(7.1f));
    let _e139 = noise2_u0028_vf2_u003b((&param_13));
    let _e142 = p_4;
    param_14 = ((_e142 * 4.11f) + vec2(2.3f));
    let _e146 = noise2_u0028_vf2_u003b((&param_14));
    n = (((0.5f * _e133) + (0.3f * _e139)) + (0.2f * _e146));
    let _e150 = (*layer_1)[2u];
    let _e154 = (*layer_1)[2u];
    let _e157 = n;
    return smoothstep(((1f - _e150) - 0.12f), ((1f - _e154) + 0.12f), _e157);
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_1: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e116 = (*g);
    let _e117 = (*g);
    let _e120 = (*g);
    let _e122 = (*c_1);
    d = ((1f + (_e116 * _e117)) - ((2f * _e120) * _e122));
    let _e125 = (*g);
    let _e126 = (*g);
    let _e129 = d;
    let _e131 = d;
    return ((1f - (_e125 * _e126)) / ((12.566371f * _e129) * sqrt(_e131)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e114 = (*index);
    let _e116 = (*index);
    let _e120 = textureLoad(localLightDataTexture, vec2<i32>((_e114 & 255i), (_e116 >> u32(8i))), 0i);
    return _e120;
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

    let _e155 = unnamed.localLights[0i][0u];
    if (_e155 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e159 = unnamed.localLights[1i];
    grid = _e159;
    let _e162 = unnamed.localLights[2i];
    slices = _e162;
    let _e163 = (*range);
    let _e165 = slices[0u];
    if (_e163 <= _e165) {
        local = 0i;
    } else {
        let _e167 = (*range);
        let _e169 = slices[0u];
        let _e173 = slices[1u];
        local = i32(floor((log((_e167 / _e169)) * _e173)));
    }
    let _e177 = local;
    slice = _e177;
    let _e178 = slice;
    let _e180 = grid[2u];
    if (_e178 >= i32(_e180)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e183 = slice;
    let _e185 = grid[1u];
    let _e189 = (*tile)[1u];
    let _e192 = grid[0u];
    let _e196 = (*tile)[0u];
    cluster = ((((_e183 * i32(_e185)) + _e189) * i32(_e192)) + _e196);
    let _e199 = grid[3u];
    let _e201 = cluster;
    param_15 = (i32(_e199) + (_e201 / 2i));
    let _e204 = lightTexel_u0028_i1_u003b((&param_15));
    ranges = _e204;
    let _e205 = cluster;
    if ((_e205 & 1i) == 0i) {
        let _e208 = ranges;
        local_1 = _e208.xy;
    } else {
        let _e210 = ranges;
        local_1 = _e210.zw;
    }
    let _e212 = local_1;
    entry = _e212;
    let _e214 = entry[0u];
    first = i32(_e214);
    let _e217 = entry[1u];
    count_1 = i32(_e217);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e219 = k;
        let _e220 = count_1;
        if (_e219 < _e220) {
            let _e222 = first;
            let _e223 = k;
            item = (_e222 + _e223);
            let _e226 = slices[2u];
            let _e228 = item;
            param_16 = (i32(_e226) + (_e228 / 4i));
            let _e231 = lightTexel_u0028_i1_u003b((&param_16));
            let _e232 = item;
            let _e233 = (_e232 & 3i);
            i_1 = i32(select(select(select(_e231[0i], _e231[1i], (1i == _e233)), _e231[2i], (2i == _e233)), _e231[3i], (3i == _e233)));
            let _e249 = i_1;
            param_17 = (4i * _e249);
            let _e251 = lightTexel_u0028_i1_u003b((&param_17));
            source = _e251;
            let _e252 = i_1;
            param_18 = ((4i * _e252) + 1i);
            let _e255 = lightTexel_u0028_i1_u003b((&param_18));
            intensity = _e255;
            let _e256 = source;
            let _e258 = (*p_5);
            delta = (_e256.xyz - _e258);
            let _e260 = delta;
            let _e261 = delta;
            d2_ = dot(_e260, _e261);
            let _e264 = source[3u];
            let _e266 = source[3u];
            r2_ = (_e264 * _e266);
            let _e268 = d2_;
            let _e270 = d2_;
            let _e271 = r2_;
            if ((_e268 <= 0.00000000000000000001f) || (_e270 >= _e271)) {
                continue;
            }
            let _e274 = delta;
            let _e275 = d2_;
            toward = (_e274 * inverseSqrt(_e275));
            let _e278 = d2_;
            let _e279 = r2_;
            ratio = (_e278 / _e279);
            let _e281 = ratio;
            let _e282 = ratio;
            cutoff = max(0f, (1f - (_e281 * _e282)));
            let _e286 = cutoff;
            let _e287 = cutoff;
            let _e289 = d2_;
            attenuation = ((_e286 * _e287) / max(_e289, 0.01f));
            let _e293 = intensity[3u];
            if (_e293 > 0.5f) {
                let _e295 = i_1;
                param_19 = ((4i * _e295) + 2i);
                let _e298 = lightTexel_u0028_i1_u003b((&param_19));
                cone = _e298;
                let _e299 = i_1;
                param_20 = ((4i * _e299) + 3i);
                let _e302 = lightTexel_u0028_i1_u003b((&param_20));
                outer = _e302.x;
                let _e304 = cone;
                let _e306 = toward;
                angle_1 = dot(_e304.xyz, -(_e306));
                let _e309 = angle_1;
                let _e311 = cone[3u];
                if (_e309 <= _e311) {
                    continue;
                }
                let _e313 = outer;
                let _e315 = cone[3u];
                if (_e313 > _e315) {
                    let _e318 = cone[3u];
                    let _e319 = outer;
                    let _e320 = angle_1;
                    let _e322 = attenuation;
                    attenuation = (_e322 * smoothstep(_e318, _e319, _e320));
                }
            }
            let _e324 = intensity;
            let _e326 = attenuation;
            let _e328 = (*ray_1);
            let _e329 = toward;
            let _e331 = (*g_1);
            param_21 = _e331;
            param_22 = dot(_e328, _e329);
            let _e332 = phase_u0028_f1_u003b_f1_u003b((&param_21), (&param_22));
            let _e334 = sum_1;
            sum_1 = (_e334 + ((_e324.xyz * _e326) * _e332));
            continue;
        } else {
            break;
        }
        continuing {
            let _e336 = k;
            k = (_e336 + 1i);
        }
    }
    let _e338 = sum_1;
    return _e338;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_6: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth: f32;
    var param_23: vec2<f32>;
    var param_24: f32;
    var param_25: vec4<f32>;
    var param_26: vec4<f32>;
    var phi_242_: bool;
    var phi_250_: bool;

    let _e125 = (*layer_2)[1u];
    let _e126 = (_e125 <= 0f);
    phi_242_ = _e126;
    if !(_e126) {
        let _e129 = (*motion_1)[3u];
        phi_242_ = (_e129 <= 0f);
    }
    let _e132 = phi_242_;
    phi_250_ = _e132;
    if !(_e132) {
        let _e135 = (*l)[1u];
        phi_250_ = (_e135 <= 0.01f);
    }
    let _e138 = phi_250_;
    if _e138 {
        return 1f;
    }
    let _e140 = (*layer_2)[0u];
    let _e142 = (*layer_2)[1u];
    let _e146 = (*p_6)[1u];
    let _e149 = (*l)[1u];
    t_1 = (((_e140 + (0.5f * _e142)) - _e146) / _e149);
    let _e151 = t_1;
    if (_e151 <= 0f) {
        return 1f;
    }
    let _e153 = (*p_6);
    let _e155 = (*l);
    let _e157 = t_1;
    param_23 = (_e153.xz + (_e155.xz * _e157));
    let _e160 = (*time_2);
    param_24 = _e160;
    let _e161 = (*layer_2);
    param_25 = _e161;
    let _e162 = (*motion_1);
    param_26 = _e162;
    let _e163 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26));
    let _e165 = (*layer_2)[3u];
    let _e168 = (*layer_2)[1u];
    let _e172 = (*l)[1u];
    depth = ((((_e163 * _e165) * _e168) * 0.6f) / _e172);
    let _e174 = depth;
    let _e178 = (*motion_1)[3u];
    return mix(1f, exp(-(_e174)), _e178);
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
    var phi_885_: bool;
    var phi_892_: bool;
    var phi_976_: bool;
    var phi_983_: bool;

    let _e125 = unnamed.cascadeView[3u];
    count_2 = i32(_e125);
    let _e127 = count_2;
    if (_e127 == 0i) {
        let _e131 = unnamed_1.fogMatrices[1i];
        let _e132 = (*p_7);
        c_2 = (_e131 * vec4<f32>(_e132.x, _e132.y, _e132.z, 1f));
        let _e138 = c_2;
        let _e141 = c_2[3u];
        q_2 = (_e138.xyz / vec3(_e141));
        let _e144 = q_2;
        uv = ((_e144.xy * 0.5f) + vec2(0.5f));
        let _e150 = uv[1u];
        uv[1u] = (1f - _e150);
        let _e153 = uv;
        let _e155 = any((_e153 < vec2<f32>(0f, 0f)));
        phi_885_ = _e155;
        if !(_e155) {
            let _e157 = uv;
            phi_885_ = any((_e157 > vec2<f32>(1f, 1f)));
        }
        let _e161 = phi_885_;
        phi_892_ = _e161;
        if !(_e161) {
            let _e164 = q_2[2u];
            phi_892_ = (_e164 > 1f);
        }
        let _e167 = phi_892_;
        if _e167 {
            return 1f;
        }
        let _e169 = q_2[2u];
        let _e171 = uv;
        let _e172 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e171, 0f);
        return step((_e169 - 0.0015f), _e172.x);
    }
    let _e175 = (*p_7);
    let _e178 = unnamed_1.fogData[0i];
    let _e182 = unnamed.cascadeView;
    depth_1 = dot((_e175 - _e178.xyz), _e182.xyz);
    i_2 = 0i;
    loop {
        let _e185 = i_2;
        if (_e185 < 4i) {
            let _e187 = i_2;
            let _e188 = count_2;
            if (_e187 >= _e188) {
                break;
            }
            let _e190 = depth_1;
            let _e191 = i_2;
            let _e194 = unnamed.cascadeSplits[_e191];
            if (_e190 > _e194) {
                continue;
            }
            let _e196 = i_2;
            let _e199 = unnamed.cascadeMatrices[_e196];
            let _e200 = (*p_7);
            c_3 = (_e199 * vec4<f32>(_e200.x, _e200.y, _e200.z, 1f));
            let _e206 = c_3;
            uv_1 = ((_e206.xy * 0.5f) + vec2(0.5f));
            let _e212 = uv_1[1u];
            uv_1[1u] = (1f - _e212);
            let _e215 = uv_1;
            let _e217 = any((_e215 < vec2<f32>(0f, 0f)));
            phi_976_ = _e217;
            if !(_e217) {
                let _e219 = uv_1;
                phi_976_ = any((_e219 > vec2<f32>(1f, 1f)));
            }
            let _e223 = phi_976_;
            phi_983_ = _e223;
            if !(_e223) {
                let _e226 = c_3[2u];
                phi_983_ = (_e226 > 1f);
            }
            let _e229 = phi_983_;
            if _e229 {
                return 1f;
            }
            let _e231 = c_3[2u];
            let _e232 = i_2;
            let _e235 = unnamed.cascadeTexels[_e232];
            let _e237 = i_2;
            let _e240 = unnamed.cascadeDepths[_e237];
            z = (_e231 - ((1.5f * _e235) / _e240));
            let _e243 = z;
            let _e244 = i_2;
            let _e247 = uv_1[0u];
            let _e249 = count_2;
            let _e253 = uv_1[1u];
            let _e255 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e244) + _e247) / f32(_e249)), _e253), 0f);
            return step(_e243, _e255.x);
        } else {
            break;
        }
        continuing {
            let _e258 = i_2;
            i_2 = (_e258 + 1i);
        }
    }
    return 1f;
}

fn dither_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    let _e114 = (*p_8);
    return fract((52.982918f * fract(dot(_e114, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_2: vec3<f32>;

    let _e117 = (*v);
    let _e118 = (*v);
    length2_ = dot(_e117, _e118);
    let _e120 = length2_;
    if (_e120 > 0.00000000000000000001f) {
        let _e122 = (*v);
        let _e123 = length2_;
        local_2 = (_e122 * inverseSqrt(_e123));
    } else {
        let _e126 = (*fallback);
        local_2 = _e126;
    }
    let _e127 = local_2;
    return _e127;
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
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var sunScale: f32;
    var local_3: f32;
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
    var param_29: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_1: vec2<i32>;
    var volumes: i32;
    var clouds: bool;
    var sunPhase: f32;
    var param_30: f32;
    var param_31: f32;
    var haze: f32;
    var scattered: vec3<f32>;
    var transmittance: f32;
    var k_1: i32;
    var t_2: f32;
    var p_9: vec3<f32>;
    var fog: f32;
    var param_32: vec3<f32>;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v_1: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_4: vec3<f32>;
    var r2_1: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_33: vec2<f32>;
    var param_34: vec2<f32>;
    var density: f32;
    var sun: f32;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var param_38: f32;
    var param_39: vec4<f32>;
    var param_40: vec4<f32>;
    var light: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: f32;
    var param_43: vec2<i32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var fade: f32;
    var lo_1: f32;
    var hi_1: f32;
    var start: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_46: f32;
    var param_47: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_10: vec3<f32>;
    var h_3: f32;
    var cover_1: f32;
    var param_48: vec2<f32>;
    var param_49: f32;
    var param_50: vec4<f32>;
    var param_51: vec4<f32>;
    var density_1: f32;
    var param_52: f32;
    var above: f32;
    var sunlit_1: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var reach: f32;
    var near: vec3<f32>;
    var sky_2: vec3<f32>;
    var sunlit_2: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: f32;
    var param_57: vec4<f32>;
    var param_58: vec4<f32>;
    var param_59: vec3<f32>;
    var param_60: f32;
    var param_61: vec2<i32>;
    var param_62: vec3<f32>;
    var param_63: f32;
    var drops: vec4<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: f32;
    var param_67: f32;
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_5: vec3<f32>;
    var param_70: vec3<f32>;
    var phi_1395_: bool;
    var phi_1474_: bool;
    var phi_1610_: bool;
    var phi_1768_: bool;

    let _e230 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e230);
    let _e232 = gl_FragCoord_1;
    let _e235 = size;
    texel = min(vec2<i32>(_e232.xy), (_e235 - vec2(1i)));
    let _e239 = gl_FragCoord_1;
    let _e241 = size;
    ndc = (((_e239.xy / vec2<f32>(_e241)) * 2f) - vec2(1f));
    let _e248 = ndc[1u];
    ndc[1u] = -(_e248);
    let _e251 = texel;
    let _e252 = textureLoad(sceneDepthTexture, _e251, 0i);
    d_1 = _e252.x;
    let _e254 = d_1;
    sky_1 = (_e254 >= 0.9999998f);
    let _e258 = unnamed_1.fogMatrices[0i];
    let _e259 = ndc;
    let _e260 = d_1;
    hit = (_e258 * vec4<f32>(_e259.x, _e259.y, _e260, 1f));
    let _e267 = unnamed_1.fogData[0i];
    eye_1 = _e267.xyz;
    let _e271 = unnamed_1.fogData[1i];
    param_27 = _e271.xyz;
    param_28 = vec3<f32>(0f, 0f, 0f);
    let _e273 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    l_1 = _e273;
    let _e274 = l_1;
    let _e275 = l_1;
    if (dot(_e274, _e275) > 0f) {
        let _e281 = unnamed_1.fogData[4i][0u];
        local_3 = _e281;
    } else {
        local_3 = 0f;
    }
    let _e282 = local_3;
    sunScale = _e282;
    let _e283 = hit;
    let _e286 = hit[3u];
    let _e289 = eye_1;
    path = ((_e283.xyz / vec3(_e286)) - _e289);
    let _e291 = path;
    dist_1 = length(_e291);
    let _e293 = dist_1;
    let _e295 = !((_e293 > 0.00001f));
    phi_1395_ = _e295;
    if !(_e295) {
        let _e297 = dist_1;
        phi_1395_ = !((_e297 < 1000000000000000000000000000000f));
    }
    let _e301 = phi_1395_;
    if _e301 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e302 = path;
    let _e303 = dist_1;
    ray_2 = (_e302 / vec3(_e303));
    let _e309 = unnamed_1.fogData[0i][3u];
    time_3 = _e309;
    let _e313 = unnamed_1.fogData[3i][2u];
    g_2 = _e313;
    let _e314 = dist_1;
    let _e318 = unnamed_1.fogData[3i][3u];
    limit = min(_e314, _e318);
    let _e323 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e323), 1i);
    let _e326 = gl_FragCoord_1;
    rows = _e326.xy;
    let _e329 = size[1u];
    let _e332 = rows[1u];
    rows[1u] = (f32(_e329) - _e332);
    let _e335 = limit;
    let _e336 = steps;
    dt = (_e335 / f32(_e336));
    let _e339 = rows;
    param_29 = _e339;
    let _e340 = dither_u0028_vf2_u003b((&param_29));
    offset = _e340;
    let _e343 = unnamed.localLights[1i];
    grid_1 = _e343;
    let _e344 = ndc;
    let _e348 = grid_1;
    let _e352 = grid_1;
    tile_1 = vec2<i32>(clamp(floor((((_e344 * 0.5f) + vec2(0.5f)) * _e348.xy)), vec2<f32>(0f, 0f), max((_e352.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e362 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e362);
    let _e367 = unnamed_1.fogData[6i][1u];
    let _e368 = (_e367 > 0f);
    phi_1474_ = _e368;
    if _e368 {
        let _e372 = unnamed_1.fogData[7i][3u];
        phi_1474_ = (_e372 > 0f);
    }
    let _e375 = phi_1474_;
    clouds = _e375;
    let _e376 = sunScale;
    let _e378 = ray_2;
    let _e379 = l_1;
    let _e381 = g_2;
    param_30 = _e381;
    param_31 = dot(_e378, _e379);
    let _e382 = phase_u0028_f1_u003b_f1_u003b((&param_30), (&param_31));
    sunPhase = ((3.1415927f * _e376) * _e382);
    let _e387 = unnamed.weatherData[0i][3u];
    let _e392 = unnamed.weatherData[2i][2u];
    haze = ((0.012f * _e387) + (0.03f * _e392));
    scattered = vec3<f32>(0f, 0f, 0f);
    transmittance = 1f;
    k_1 = 0i;
    loop {
        let _e395 = k_1;
        if (_e395 < 256i) {
            let _e397 = k_1;
            let _e398 = steps;
            if (_e397 >= _e398) {
                break;
            }
            let _e400 = k_1;
            let _e402 = offset;
            let _e404 = dt;
            t_2 = ((f32(_e400) + _e402) * _e404);
            let _e406 = eye_1;
            let _e407 = ray_2;
            let _e408 = t_2;
            p_9 = (_e406 + (_e407 * _e408));
            let _e414 = unnamed_1.fogData[2i][3u];
            let _e418 = unnamed_1.fogData[3i][1u];
            let _e421 = p_9[1u];
            let _e425 = unnamed_1.fogData[3i][0u];
            fog = (_e414 * exp((-(_e418) * max((_e421 - _e425), 0f))));
            let _e431 = haze;
            if (_e431 > 0f) {
                let _e433 = haze;
                let _e434 = p_9;
                param_32 = _e434;
                let _e435 = shelterCover_u0028_vf3_u003b((&param_32));
                let _e438 = fog;
                fog = (_e438 + (_e433 * (1f - _e435)));
            }
            let _e440 = fog;
            extinction = _e440;
            let _e443 = unnamed_1.fogData[2i];
            let _e445 = fog;
            albedo = (_e443.xyz * _e445);
            v_1 = 0i;
            loop {
                let _e447 = v_1;
                if (_e447 < 8i) {
                    let _e449 = v_1;
                    let _e450 = volumes;
                    if (_e449 >= _e450) {
                        break;
                    }
                    let _e452 = v_1;
                    let _e457 = unnamed_1.fogData[(8i + (3i * _e452))];
                    sphere = _e457;
                    let _e458 = v_1;
                    let _e463 = unnamed_1.fogData[(9i + (3i * _e458))];
                    material = _e463;
                    let _e464 = p_9;
                    let _e465 = sphere;
                    local_4 = (_e464 - _e465.xyz);
                    let _e468 = local_4;
                    let _e469 = local_4;
                    let _e472 = sphere[3u];
                    let _e474 = sphere[3u];
                    r2_1 = (dot(_e468, _e469) / (_e472 * _e474));
                    let _e477 = r2_1;
                    let _e478 = (_e477 >= 1f);
                    phi_1610_ = _e478;
                    if !(_e478) {
                        let _e481 = material[3u];
                        phi_1610_ = (_e481 <= 0f);
                    }
                    let _e484 = phi_1610_;
                    if _e484 {
                        continue;
                    }
                    let _e485 = local_4;
                    let _e486 = v_1;
                    let _e491 = unnamed_1.fogData[(10i + (3i * _e486))];
                    let _e493 = time_3;
                    let _e497 = sphere[3u];
                    w = ((_e485 - (_e491.xyz * _e493)) * (3f / _e497));
                    let _e500 = w;
                    param_33 = (_e500.xz + vec2(1.7f));
                    let _e504 = noise2_u0028_vf2_u003b((&param_33));
                    let _e505 = w;
                    param_34 = ((_e505.xy * 1.3f) + vec2(4.1f));
                    let _e510 = noise2_u0028_vf2_u003b((&param_34));
                    billow = (0.5f * (_e504 + _e510));
                    let _e514 = material[3u];
                    let _e515 = r2_1;
                    let _e518 = r2_1;
                    let _e521 = billow;
                    density = (((_e514 * (1f - _e515)) * (1f - _e518)) * (0.3f + (1.4f * _e521)));
                    let _e525 = density;
                    let _e526 = extinction;
                    extinction = (_e526 + _e525);
                    let _e528 = material;
                    let _e530 = density;
                    let _e532 = albedo;
                    albedo = (_e532 + (_e528.xyz * _e530));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e534 = v_1;
                    v_1 = (_e534 + 1i);
                }
            }
            let _e536 = extinction;
            if (_e536 <= 0.0000001f) {
                continue;
            }
            let _e538 = p_9;
            param_35 = _e538;
            let _e539 = sunShadow_u0028_vf3_u003b((&param_35));
            sun = _e539;
            let _e540 = clouds;
            let _e541 = sun;
            if (_e540 && (_e541 > 0f)) {
                let _e544 = p_9;
                param_36 = _e544;
                let _e545 = l_1;
                param_37 = _e545;
                let _e546 = time_3;
                param_38 = _e546;
                let _e549 = unnamed_1.fogData[6i];
                param_39 = _e549;
                let _e552 = unnamed_1.fogData[7i];
                param_40 = _e552;
                let _e553 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_36), (&param_37), (&param_38), (&param_39), (&param_40));
                let _e554 = sun;
                sun = (_e554 * _e553);
            }
            let _e556 = sunPhase;
            let _e557 = sun;
            let _e561 = unnamed_1.fogData[32i];
            let _e566 = unnamed_1.fogData[5i];
            light = ((_e561.xyz * (_e556 * _e557)) + _e566.xyz);
            let _e572 = unnamed_1.fogData[4i][1u];
            if (_e572 > 0f) {
                let _e577 = unnamed_1.fogData[4i][1u];
                let _e578 = p_9;
                param_41 = _e578;
                let _e579 = t_2;
                param_42 = _e579;
                let _e580 = tile_1;
                param_43 = _e580;
                let _e581 = ray_2;
                param_44 = _e581;
                let _e582 = g_2;
                param_45 = _e582;
                let _e583 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                let _e585 = light;
                light = (_e585 + (_e583 * _e577));
            }
            let _e587 = extinction;
            let _e589 = dt;
            fade = exp((-(_e587) * _e589));
            let _e592 = transmittance;
            let _e593 = albedo;
            let _e595 = light;
            let _e597 = fade;
            let _e600 = extinction;
            let _e603 = scattered;
            scattered = (_e603 + ((((_e593 * _e592) * _e595) * (1f - _e597)) / vec3(_e600)));
            let _e605 = fade;
            let _e606 = transmittance;
            transmittance = (_e606 * _e605);
            continue;
        } else {
            break;
        }
        continuing {
            let _e608 = k_1;
            k_1 = (_e608 + 1i);
        }
    }
    let _e610 = sky_1;
    let _e611 = clouds;
    let _e612 = (_e610 && _e611);
    phi_1768_ = _e612;
    if _e612 {
        let _e614 = ray_2[1u];
        phi_1768_ = (_e614 > 0.01f);
    }
    let _e617 = phi_1768_;
    if _e617 {
        let _e621 = unnamed_1.fogData[6i][0u];
        let _e623 = eye_1[1u];
        let _e626 = ray_2[1u];
        lo_1 = ((_e621 - _e623) / _e626);
        let _e631 = unnamed_1.fogData[6i][0u];
        let _e635 = unnamed_1.fogData[6i][1u];
        let _e638 = eye_1[1u];
        let _e641 = ray_2[1u];
        hi_1 = (((_e631 + _e635) - _e638) / _e641);
        let _e643 = lo_1;
        let _e644 = hi_1;
        start = max(min(_e643, _e644), 0f);
        let _e647 = lo_1;
        let _e648 = hi_1;
        let _e650 = start;
        let _e654 = unnamed_1.fogData[6i][1u];
        let _e657 = ray_2[1u];
        end = min(max(_e647, _e648), (_e650 + ((4f * _e654) / max(_e657, 0.2f))));
        let _e663 = ray_2[1u];
        horizon = smoothstep(0.01f, 0.12f, _e663);
        let _e665 = end;
        let _e666 = start;
        let _e668 = horizon;
        if ((_e665 > _e666) && (_e668 > 0f)) {
            let _e671 = steps;
            cloudSteps = max((_e671 / 2i), 4i);
            let _e674 = end;
            let _e675 = start;
            let _e677 = cloudSteps;
            ct = ((_e674 - _e675) / f32(_e677));
            let _e680 = sunScale;
            let _e682 = ray_2;
            let _e683 = l_1;
            param_46 = 0.5f;
            param_47 = dot(_e682, _e683);
            let _e685 = phase_u0028_f1_u003b_f1_u003b((&param_46), (&param_47));
            cloudPhase = ((3.1415927f * _e680) * (0.12f + _e685));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e688 = k_2;
                if (_e688 < 128i) {
                    let _e690 = k_2;
                    let _e691 = cloudSteps;
                    if (_e690 >= _e691) {
                        break;
                    }
                    let _e693 = eye_1;
                    let _e694 = ray_2;
                    let _e695 = start;
                    let _e696 = k_2;
                    let _e698 = offset;
                    let _e700 = ct;
                    p_10 = (_e693 + (_e694 * (_e695 + ((f32(_e696) + _e698) * _e700))));
                    let _e706 = p_10[1u];
                    let _e710 = unnamed_1.fogData[6i][0u];
                    let _e715 = unnamed_1.fogData[6i][1u];
                    h_3 = ((_e706 - _e710) / _e715);
                    let _e717 = p_10;
                    param_48 = _e717.xz;
                    let _e719 = time_3;
                    param_49 = _e719;
                    let _e722 = unnamed_1.fogData[6i];
                    param_50 = _e722;
                    let _e725 = unnamed_1.fogData[7i];
                    param_51 = _e725;
                    let _e726 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_48), (&param_49), (&param_50), (&param_51));
                    cover_1 = _e726;
                    let _e727 = horizon;
                    let _e728 = cover_1;
                    let _e730 = h_3;
                    param_52 = _e730;
                    let _e731 = cloudProfile_u0028_f1_u003b((&param_52));
                    let _e736 = unnamed_1.fogData[6i][3u];
                    density_1 = (((_e727 * _e728) * _e731) * _e736);
                    let _e738 = density_1;
                    if (_e738 <= 0.0000001f) {
                        continue;
                    }
                    let _e740 = cover_1;
                    let _e744 = unnamed_1.fogData[6i][3u];
                    let _e749 = unnamed_1.fogData[6i][1u];
                    let _e751 = h_3;
                    let _e757 = l_1[1u];
                    above = (((((_e740 * _e744) * _e749) * max((1f - _e751), 0f)) * 0.6f) / max(_e757, 0.05f));
                    let _e760 = above;
                    let _e763 = above;
                    let _e769 = l_1[1u];
                    sunlit_1 = (max(exp(-(_e760)), (0.3f * exp((-0.25f * _e763)))) * step(0f, _e769));
                    let _e772 = cloudPhase;
                    let _e773 = sunlit_1;
                    let _e777 = unnamed_1.fogData[32i];
                    let _e782 = unnamed_1.fogData[5i];
                    light_1 = ((_e777.xyz * (_e772 * _e773)) + (_e782.xyz * 3f));
                    let _e786 = density_1;
                    let _e788 = ct;
                    s = exp((-(_e786) * _e788));
                    let _e791 = cloudTransmittance;
                    let _e792 = light_1;
                    let _e794 = s;
                    let _e797 = cloudLight;
                    cloudLight = (_e797 + ((_e792 * _e791) * (1f - _e794)));
                    let _e799 = s;
                    let _e800 = cloudTransmittance;
                    cloudTransmittance = (_e800 * _e799);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e802 = k_2;
                    k_2 = (_e802 + 1i);
                }
            }
            let _e804 = transmittance;
            let _e805 = cloudLight;
            let _e807 = scattered;
            scattered = (_e807 + (_e805 * _e804));
            let _e809 = cloudTransmittance;
            let _e810 = transmittance;
            transmittance = (_e810 * _e809);
        }
    }
    let _e815 = unnamed.weatherData[0i][3u];
    let _e819 = unnamed.weatherData[2i][2u];
    if ((_e815 + _e819) > 0f) {
        let _e822 = dist_1;
        reach = min(_e822, 3f);
        let _e824 = eye_1;
        let _e825 = ray_2;
        let _e826 = reach;
        near = (_e824 + (_e825 * _e826));
        let _e831 = unnamed_1.fogData[5i];
        let _e837 = unnamed.weatherData[1i][2u];
        let _e840 = unnamed.weatherData[3i];
        sky_2 = ((_e831.xyz * 3.1415927f) + (_e840.xyz * _e837));
        let _e844 = near;
        param_53 = _e844;
        let _e845 = sunShadow_u0028_vf3_u003b((&param_53));
        let _e848 = l_1[1u];
        let _e853 = unnamed_1.fogData[32i];
        sunlit_2 = (_e853.xyz * ((0.5f * _e845) * max(_e848, 0f)));
        let _e856 = clouds;
        if _e856 {
            let _e857 = near;
            param_54 = _e857;
            let _e858 = l_1;
            param_55 = _e858;
            let _e859 = time_3;
            param_56 = _e859;
            let _e862 = unnamed_1.fogData[6i];
            param_57 = _e862;
            let _e865 = unnamed_1.fogData[7i];
            param_58 = _e865;
            let _e866 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_54), (&param_55), (&param_56), (&param_57), (&param_58));
            let _e867 = sunlit_2;
            sunlit_2 = (_e867 * _e866);
        }
        let _e872 = unnamed_1.fogData[4i][1u];
        if (_e872 > 0f) {
            let _e877 = unnamed_1.fogData[4i][1u];
            let _e879 = near;
            param_59 = _e879;
            let _e880 = reach;
            param_60 = _e880;
            let _e881 = tile_1;
            param_61 = _e881;
            let _e882 = ray_2;
            param_62 = _e882;
            param_63 = 0f;
            let _e883 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_59), (&param_60), (&param_61), (&param_62), (&param_63));
            let _e885 = sky_2;
            sky_2 = (_e885 + (_e883 * (_e877 * 4f)));
        }
        let _e887 = eye_1;
        param_64 = _e887;
        let _e888 = ray_2;
        param_65 = _e888;
        let _e889 = dist_1;
        param_66 = _e889;
        let _e890 = time_3;
        param_67 = _e890;
        let _e891 = sky_2;
        param_68 = _e891;
        let _e892 = sunlit_2;
        param_69 = _e892;
        let _e893 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69));
        drops = _e893;
        let _e894 = scattered;
        let _e896 = drops[3u];
        let _e899 = drops;
        scattered = ((_e894 * (1f - _e896)) + _e899.xyz);
        let _e903 = drops[3u];
        let _e905 = transmittance;
        transmittance = (_e905 * (1f - _e903));
    }
    let _e907 = scattered;
    let _e911 = unnamed_1.fogData[1i][3u];
    radiance = (_e907 * _e911);
    let _e916 = unnamed_1.fogData[4i][3u];
    if (_e916 > 0.5f) {
        let _e918 = radiance;
        let _e921 = clamp(_e918, vec3(0f), vec3(65504f));
        let _e922 = transmittance;
        pixel = vec4<f32>(_e921.x, _e921.y, _e921.z, _e922);
        return;
    }
    let _e927 = transmittance;
    coverage = (1f - _e927);
    let _e929 = coverage;
    if (_e929 > 0.00001f) {
        let _e931 = radiance;
        let _e932 = coverage;
        param_70 = (_e931 / vec3(_e932));
        let _e935 = linearToSrgb_u0028_vf3_u003b((&param_70));
        let _e936 = coverage;
        local_5 = (_e935 * _e936);
    } else {
        local_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e938 = local_5;
    display = _e938;
    let _e939 = display;
    let _e940 = offset;
    let _e943 = coverage;
    let _e948 = max((_e939 + vec3((((_e940 - 0.5f) / 255f) * _e943))), vec3(0f));
    let _e949 = transmittance;
    pixel = vec4<f32>(_e948.x, _e948.y, _e948.z, _e949);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
