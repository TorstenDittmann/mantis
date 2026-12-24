struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 53>,
}

@group(3) @binding(0)
var<uniform> unnamed: Fog;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(2) @binding(2)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(3)
var cloudNoiseSampler: sampler;

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h: f32;
    var q: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local: f32;
    var density: f32;

    let _e144 = (*p)[1u];
    let _e148 = unnamed.fogData[6i][0u];
    let _e153 = unnamed.fogData[6i][1u];
    h = ((_e144 - _e148) / _e153);
    let _e155 = h;
    let _e157 = h;
    if ((_e155 <= 0f) || (_e157 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e161 = (*p)[0u];
    let _e165 = unnamed.fogData[7i][0u];
    let _e168 = (*p)[1u];
    let _e172 = unnamed.fogData[6i][0u];
    let _e175 = (*p)[2u];
    let _e179 = unnamed.fogData[7i][1u];
    let _e185 = unnamed.fogData[7i][2u];
    q = (vec3<f32>((_e161 - _e165), (_e168 - _e172), (_e175 - _e179)) / vec3(_e185));
    let _e188 = q;
    let _e190 = (_e188.xz * 0.23f);
    let _e194 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e190.x, _e190.y, 0.13f), 0f);
    let _e197 = q;
    let _e200 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e197.xz) * 0.57f);
    let _e204 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e200.x, _e200.y, 0.71f), 0f);
    field = ((0.62f * _e194.w) + (0.38f * _e204.w));
    let _e208 = field;
    let _e212 = unnamed.fogData[50i][0u];
    let _e217 = unnamed.fogData[50i][1u];
    place = clamp(((_e208 - _e212) * _e217), 0f, 1f);
    let _e220 = place;
    if (_e220 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e222 = place;
    let _e226 = unnamed.fogData[49i][0u];
    top = (0.25f + (_e222 * mix(0.25f, 0.75f, _e226)));
    let _e230 = h;
    let _e231 = top;
    y = (_e230 / _e231);
    let _e233 = y;
    if (_e233 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e238 = unnamed.fogData[49i][0u];
    let _e240 = h;
    spread = (smoothstep(0.55f, 1f, _e238) * smoothstep(0.6f, 0.85f, _e240));
    let _e243 = h;
    let _e247 = unnamed.fogData[49i][0u];
    let _e252 = unnamed.fogData[49i][0u];
    let _e254 = q;
    let _e256 = (_e254.xz * 0.9f);
    let _e260 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e256.x, _e256.y, 0.37f), 0f);
    fold = (_e243 - (((0.1f * _e247) * _e252) * _e260.x));
    let _e264 = place;
    let _e266 = spread;
    let _e267 = place;
    let _e270 = y;
    let _e271 = y;
    let _e278 = unnamed.fogData[49i][0u];
    let _e283 = unnamed.fogData[49i][0u];
    let _e286 = fold;
    body = ((mix(sqrt(_e264), 1f, (_e266 * _e267)) * (1f - (_e270 * _e271))) * smoothstep(0f, (0.05f + ((0.12f * _e278) * _e283)), _e286));
    let _e289 = body;
    if (_e289 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e294 = unnamed.fogData[49i][1u];
    let _e297 = q[1u];
    q[1u] = (_e297 - (0.1f * _e294));
    let _e300 = body;
    let _e301 = q;
    let _e303 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e301 * 0.62f), 0f);
    left = (_e300 - (0.7f * (1f - _e303.x)));
    let _e308 = left;
    if (_e308 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e310 = (*detail);
    if (_e310 > 0i) {
        let _e312 = (*detail);
        if (_e312 > 1i) {
            let _e314 = q;
            let _e316 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e314 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local = (1f - _e316.y);
        } else {
            local = 0.45f;
        }
        let _e319 = local;
        let _e321 = left;
        left = (_e321 - (0.3f * _e319));
    }
    let _e326 = unnamed.fogData[6i][3u];
    let _e327 = left;
    let _e334 = unnamed.fogData[49i][0u];
    let _e337 = h;
    density = ((_e326 * clamp((7f * _e327), 0f, 1f)) * mix((0.6f - (0.35f * _e334)), 1f, smoothstep(0f, 0.3f, _e337)));
    let _e341 = density;
    let _e346 = unnamed.fogData[6i][3u];
    let _e350 = unnamed.fogData[6i][1u];
    let _e352 = top;
    let _e353 = h;
    let _e356 = place;
    return vec2<f32>(max(_e341, 0f), (((_e346 * _e350) * (_e352 - _e353)) * _e356));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e132 = (*g);
    let _e133 = (*g);
    let _e136 = (*g);
    let _e138 = (*c);
    d = ((1f + (_e132 * _e133)) - ((2f * _e136) * _e138));
    let _e141 = (*g);
    let _e142 = (*g);
    let _e145 = d;
    let _e147 = d;
    return ((1f - (_e141 * _e142)) / ((12.566371f * _e145) * sqrt(_e147)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye: ptr<function, vec3<f32>>, ray: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset: ptr<function, f32>) -> vec4<f32> {
    var l: vec3<f32>;
    var local_1: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun: vec3<f32>;
    var local_2: vec3<f32>;
    var reach: f32;
    var ratio: f32;
    var behind: f32;
    var grow: f32;
    var t: f32;
    var inside: i32;
    var light: vec3<f32>;
    var clear: f32;
    var far: f32;
    var round_: vec3<f32>;
    var param: f32;
    var param_1: f32;
    var param_2: f32;
    var param_3: f32;
    var param_4: f32;
    var param_5: f32;
    var param_6: f32;
    var param_7: f32;
    var k: i32;
    var dt: f32;
    var p_1: vec3<f32>;
    var param_8: vec3<f32>;
    var param_9: i32;
    var here: vec2<f32>;
    var param_10: vec3<f32>;
    var param_11: i32;
    var density_1: f32;
    var local_3: i32;
    var depth: f32;
    var at: f32;
    var stride: f32;
    var n: i32;
    var param_12: vec3<f32>;
    var param_13: i32;
    var beam: vec3<f32>;
    var lit: vec3<f32>;
    var pass_: f32;
    var share: f32;
    var cover: f32;
    var away: f32;
    var seen: f32;

    let _e182 = unnamed.fogData[1i];
    let _e186 = unnamed.fogData[1i];
    if (dot(_e182.xyz, _e186.xyz) > 0.000000000001f) {
        let _e192 = unnamed.fogData[1i];
        local_1 = normalize(_e192.xyz);
    } else {
        local_1 = vec3<f32>(0f, 0f, 0f);
    }
    let _e195 = local_1;
    l = _e195;
    let _e199 = unnamed.fogData[4i][2u];
    steps = floor((24f + (2f * _e199)));
    let _e203 = (*ray);
    let _e204 = l;
    facing = dot(_e203, _e204);
    let _e207 = l[1u];
    if (_e207 > 0f) {
        let _e212 = unnamed.fogData[4i][0u];
        let _e216 = unnamed.fogData[48i];
        let _e220 = l[1u];
        local_2 = ((_e216.xyz * (3.1415927f * _e212)) * smoothstep(0f, 0.02f, _e220));
    } else {
        local_2 = vec3<f32>(0f, 0f, 0f);
    }
    let _e223 = local_2;
    sun = _e223;
    let _e225 = (*span)[1u];
    let _e227 = (*span)[0u];
    reach = (_e225 - _e227);
    let _e230 = (*span)[1u];
    let _e232 = (*span)[0u];
    let _e234 = (*span)[1u];
    ratio = clamp((_e230 / max(_e232, (0.02f * _e234))), 1.01f, 50f);
    let _e240 = (*span)[0u];
    let _e241 = reach;
    let _e242 = ratio;
    behind = (_e240 - (_e241 / (_e242 - 1f)));
    let _e246 = ratio;
    let _e247 = steps;
    grow = (pow(_e246, (1f / _e247)) - 1f);
    let _e252 = (*span)[0u];
    let _e253 = (*offset);
    let _e255 = (*span)[0u];
    let _e256 = behind;
    let _e259 = grow;
    t = (_e252 + ((_e253 * (_e255 - _e256)) * _e259));
    inside = 0i;
    light = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param = 0.78f;
    let _e262 = facing;
    param_1 = _e262;
    let _e263 = cloudPhase_u0028_f1_u003b_f1_u003b((&param), (&param_1));
    param_2 = -0.25f;
    let _e265 = facing;
    param_3 = _e265;
    let _e266 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_2), (&param_3));
    param_4 = 0.4f;
    let _e269 = facing;
    param_5 = _e269;
    let _e270 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_4), (&param_5));
    param_6 = -0.12f;
    let _e272 = facing;
    param_7 = _e272;
    let _e273 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_6), (&param_7));
    round_ = vec3<f32>(((0.68f * _e263) + (0.32f * _e266)), ((0.68f * _e270) + (0.32f * _e273)), 0.07957747f);
    k = 0i;
    loop {
        let _e277 = k;
        if (_e277 < 640i) {
            let _e279 = t;
            let _e281 = (*span)[1u];
            let _e283 = clear;
            if ((_e279 >= _e281) || (_e283 < 0.01f)) {
                break;
            }
            let _e286 = t;
            let _e287 = behind;
            let _e289 = grow;
            dt = ((_e286 - _e287) * _e289);
            let _e291 = (*eye);
            let _e292 = (*ray);
            let _e293 = t;
            p_1 = (_e291 + (_e292 * _e293));
            let _e296 = inside;
            if (_e296 == 0i) {
                let _e298 = p_1;
                param_8 = _e298;
                param_9 = 0i;
                let _e299 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_8), (&param_9));
                if (_e299.x <= 0f) {
                    let _e302 = dt;
                    let _e303 = t;
                    t = (_e303 + _e302);
                } else {
                    inside = 8i;
                    let _e305 = t;
                    let _e306 = dt;
                    let _e310 = (*span)[0u];
                    let _e311 = (*offset);
                    let _e313 = dt;
                    t = max((_e305 - (0.75f * _e306)), (_e310 + ((_e311 * 0.25f) * _e313)));
                }
                continue;
            }
            let _e317 = dt;
            let _e320 = (*span)[1u];
            let _e321 = t;
            dt = min((0.25f * _e317), (_e320 - _e321));
            let _e324 = t;
            let _e325 = behind;
            let _e328 = grow;
            let _e330 = t;
            t = (_e330 + ((0.25f * (_e324 - _e325)) * _e328));
            let _e332 = p_1;
            param_10 = _e332;
            param_11 = 2i;
            let _e333 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_10), (&param_11));
            here = _e333;
            let _e335 = here[0u];
            density_1 = _e335;
            let _e336 = density_1;
            if (_e336 > 0f) {
                local_3 = 8i;
            } else {
                let _e338 = inside;
                local_3 = (_e338 - 1i);
            }
            let _e340 = local_3;
            inside = _e340;
            let _e341 = density_1;
            if (_e341 <= 0f) {
                continue;
            }
            depth = 0f;
            at = 0f;
            let _e346 = unnamed.fogData[6i][1u];
            stride = (0.035f * _e346);
            let _e349 = sun[0u];
            let _e351 = sun[1u];
            let _e354 = sun[2u];
            if (((_e349 + _e351) + _e354) > 0f) {
                n = 0i;
                loop {
                    let _e357 = n;
                    if (_e357 < 6i) {
                        let _e359 = p_1;
                        let _e360 = l;
                        let _e361 = at;
                        let _e362 = stride;
                        let _e367 = n;
                        param_12 = (_e359 + (_e360 * (_e361 + (0.5f * _e362))));
                        param_13 = select(1i, 2i, (_e367 < 2i));
                        let _e370 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_12), (&param_13));
                        let _e372 = stride;
                        let _e374 = depth;
                        depth = (_e374 + (_e370.x * _e372));
                        let _e376 = stride;
                        let _e377 = at;
                        at = (_e377 + _e376);
                        let _e379 = stride;
                        stride = (_e379 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e381 = n;
                        n = (_e381 + 1i);
                    }
                }
            }
            let _e383 = depth;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e383))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e388 = sun;
            let _e389 = beam;
            let _e390 = round_;
            lit = (_e388 * dot(_e389, _e390));
            let _e395 = unnamed.fogData[5i];
            let _e399 = unnamed.fogData[52i];
            let _e403 = here[1u];
            let _e409 = lit;
            lit = (_e409 + ((_e395.xyz + _e399.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e403))))));
            let _e411 = density_1;
            let _e413 = dt;
            pass_ = exp((-(_e411) * _e413));
            let _e416 = clear;
            let _e417 = pass_;
            share = (_e416 * (1f - _e417));
            let _e420 = share;
            let _e421 = lit;
            let _e423 = light;
            light = (_e423 + (_e421 * _e420));
            let _e425 = share;
            let _e426 = p_1;
            let _e427 = (*eye);
            let _e430 = far;
            far = (_e430 + (_e425 * distance(_e426, _e427)));
            let _e432 = pass_;
            let _e433 = clear;
            clear = (_e433 * _e432);
            continue;
        } else {
            break;
        }
        continuing {
            let _e435 = k;
            k = (_e435 + 1i);
        }
    }
    let _e437 = clear;
    cover = (1f - _e437);
    let _e439 = cover;
    if (_e439 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e441 = far;
    let _e442 = cover;
    let _e447 = unnamed.fogData[49i][2u];
    away = ((_e441 / _e442) / _e447);
    let _e449 = away;
    let _e451 = away;
    let _e454 = away;
    seen = (exp(((-6f * _e449) * _e451)) * (1f - smoothstep(0.75f, 1f, _e454)));
    let _e458 = light;
    let _e459 = seen;
    let _e460 = (_e458 * _e459);
    let _e461 = cover;
    let _e462 = seen;
    return vec4<f32>(_e460.x, _e460.y, _e460.z, (1f - (_e461 * _e462)));
}

fn dither_u0028_vf2_u003b(p_2: ptr<function, vec2<f32>>) -> f32 {
    let _e130 = (*p_2);
    return fract((52.982918f * fract(dot(_e130, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_1: ptr<function, vec3<f32>>, ray_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low: f32;
    var high: f32;
    var local_4: vec2<f32>;
    var a: f32;
    var b: f32;

    let _e139 = unnamed.fogData[6i][0u];
    let _e141 = (*eye_1)[1u];
    low = (_e139 - _e141);
    let _e143 = low;
    let _e147 = unnamed.fogData[6i][1u];
    high = (_e143 + _e147);
    let _e150 = (*ray_1)[1u];
    if (abs(_e150) < 0.00001f) {
        let _e153 = low;
        let _e155 = high;
        if ((_e153 < 0f) && (_e155 > 0f)) {
            let _e161 = unnamed.fogData[49i][2u];
            local_4 = vec2<f32>(0f, _e161);
        } else {
            local_4 = vec2<f32>(0f, 0f);
        }
        let _e163 = local_4;
        return _e163;
    }
    let _e164 = low;
    let _e166 = (*ray_1)[1u];
    a = (_e164 / _e166);
    let _e168 = high;
    let _e170 = (*ray_1)[1u];
    b = (_e168 / _e170);
    let _e172 = a;
    let _e173 = b;
    let _e176 = a;
    let _e177 = b;
    let _e182 = unnamed.fogData[49i][2u];
    return vec2<f32>(max(min(_e172, _e173), 0f), min(max(_e176, _e177), _e182));
}

fn shadow_u0028_vf2_u003b(texel: ptr<function, vec2<f32>>) -> vec4<f32> {
    var l_1: vec3<f32>;
    var p_3: vec3<f32>;
    var along: vec3<f32>;
    var part: vec4<f32>;
    var k_1: i32;
    var param_14: vec3<f32>;
    var param_15: i32;

    let _e139 = unnamed.fogData[1i];
    l_1 = normalize(_e139.xyz);
    let _e145 = unnamed.fogData[51i][0u];
    let _e147 = (*texel)[0u];
    let _e151 = unnamed.fogData[51i][2u];
    let _e157 = unnamed.fogData[6i][0u];
    let _e161 = unnamed.fogData[51i][1u];
    let _e163 = (*texel)[1u];
    let _e167 = unnamed.fogData[51i][2u];
    p_3 = vec3<f32>((_e145 + (_e147 / _e151)), _e157, (_e161 + (_e163 / _e167)));
    let _e171 = l_1;
    let _e175 = unnamed.fogData[6i][1u];
    let _e177 = l_1[1u];
    along = (_e171 * (_e175 / _e177));
    part = vec4<f32>(0f, 0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e180 = k_1;
        if (_e180 < 32i) {
            let _e182 = k_1;
            let _e183 = (_e182 / 8i);
            let _e184 = p_3;
            let _e185 = along;
            let _e186 = k_1;
            param_14 = (_e184 + (_e185 * ((f32(_e186) + 0.5f) / 32f)));
            param_15 = 1i;
            let _e192 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_14), (&param_15));
            let _e195 = part[_e183];
            part[_e183] = (_e195 + _e192.x);
            continue;
        } else {
            break;
        }
        continuing {
            let _e198 = k_1;
            k_1 = (_e198 + 1i);
        }
    }
    let _e200 = along;
    let _e203 = part;
    part = (_e203 * (length(_e200) / 32f));
    let _e206 = part[0u];
    let _e208 = part[1u];
    let _e211 = part[2u];
    let _e214 = part[3u];
    let _e217 = part[1u];
    let _e219 = part[2u];
    let _e222 = part[3u];
    let _e225 = part[2u];
    let _e227 = part[3u];
    let _e230 = part[3u];
    return vec4<f32>((((_e206 + _e208) + _e211) + _e214), ((_e217 + _e219) + _e222), (_e225 + _e227), _e230);
}

fn random3_u0028_vi3_u003b_i1_u003b_u1_u003b(cell: ptr<function, vec3<i32>>, cells: ptr<function, i32>, seed: ptr<function, u32>) -> vec3<f32> {
    var v: vec3<u32>;

    let _e133 = (*cell);
    let _e134 = (*cells);
    let _e138 = (*cells);
    let _e142 = (*seed);
    let _e143 = (*seed);
    let _e145 = (*seed);
    v = ((bitcast<vec3<u32>>((_e133 + vec3(_e134))) % vec3(bitcast<u32>(_e138))) + vec3<u32>(_e142, (_e143 * 7u), (_e145 * 13u)));
    let _e149 = v;
    v = ((_e149 * vec3(1664525u)) + vec3(1013904223u));
    let _e155 = v[1u];
    let _e157 = v[2u];
    let _e160 = v[0u];
    v[0u] = (_e160 + (_e155 * _e157));
    let _e164 = v[2u];
    let _e166 = v[0u];
    let _e169 = v[1u];
    v[1u] = (_e169 + (_e164 * _e166));
    let _e173 = v[0u];
    let _e175 = v[1u];
    let _e178 = v[2u];
    v[2u] = (_e178 + (_e173 * _e175));
    let _e181 = v;
    let _e185 = v;
    v = (_e185 ^ (_e181 >> vec3<u32>(vec3(16u))));
    let _e188 = v[1u];
    let _e190 = v[2u];
    let _e193 = v[0u];
    v[0u] = (_e193 + (_e188 * _e190));
    let _e197 = v[2u];
    let _e199 = v[0u];
    let _e202 = v[1u];
    v[1u] = (_e202 + (_e197 * _e199));
    let _e206 = v[0u];
    let _e208 = v[1u];
    let _e211 = v[2u];
    v[2u] = (_e211 + (_e206 * _e208));
    let _e214 = v;
    return (vec3<f32>((_e214 >> vec3<u32>(vec3(8u)))) / vec3(16777216f));
}

fn cellular_u0028_vf3_u003b_i1_u003b_u1_u003b(p_4: ptr<function, vec3<f32>>, cells_1: ptr<function, i32>, seed_1: ptr<function, u32>) -> f32 {
    var home: vec3<i32>;
    var f: vec3<f32>;
    var least: f32;
    var z: i32;
    var y_1: i32;
    var x: i32;
    var side: vec3<i32>;
    var d_1: vec3<f32>;
    var param_16: vec3<i32>;
    var param_17: i32;
    var param_18: u32;

    let _e143 = (*cells_1);
    let _e145 = (*p_4);
    (*p_4) = (_e145 * f32(_e143));
    let _e147 = (*p_4);
    home = vec3<i32>(floor(_e147));
    let _e150 = (*p_4);
    let _e151 = home;
    f = (_e150 - vec3<f32>(_e151));
    least = 1f;
    z = -1i;
    loop {
        let _e154 = z;
        if (_e154 <= 1i) {
            y_1 = -1i;
            loop {
                let _e156 = y_1;
                if (_e156 <= 1i) {
                    x = -1i;
                    loop {
                        let _e158 = x;
                        if (_e158 <= 1i) {
                            let _e160 = x;
                            let _e161 = y_1;
                            let _e162 = z;
                            side = vec3<i32>(_e160, _e161, _e162);
                            let _e164 = side;
                            let _e166 = home;
                            let _e167 = side;
                            param_16 = (_e166 + _e167);
                            let _e169 = (*cells_1);
                            param_17 = _e169;
                            let _e170 = (*seed_1);
                            param_18 = _e170;
                            let _e171 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_16), (&param_17), (&param_18));
                            let _e173 = f;
                            d_1 = ((vec3<f32>(_e164) + _e171) - _e173);
                            let _e175 = least;
                            let _e176 = d_1;
                            let _e177 = d_1;
                            least = min(_e175, dot(_e176, _e177));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e180 = x;
                            x = (_e180 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e182 = y_1;
                    y_1 = (_e182 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e184 = z;
            z = (_e184 + 1i);
        }
    }
    let _e186 = least;
    return (1f - sqrt(_e186));
}

fn gradient_u0028_vf3_u003b_i1_u003b_u1_u003b(p_5: ptr<function, vec3<f32>>, cells_2: ptr<function, i32>, seed_2: ptr<function, u32>) -> f32 {
    var home_1: vec3<i32>;
    var f_1: vec3<f32>;
    var s: vec3<f32>;
    var i: i32;
    var side_1: vec3<i32>;
    var corner: array<f32, 8>;
    var param_19: vec3<i32>;
    var param_20: i32;
    var param_21: u32;

    let _e141 = (*cells_2);
    let _e143 = (*p_5);
    (*p_5) = (_e143 * f32(_e141));
    let _e145 = (*p_5);
    home_1 = vec3<i32>(floor(_e145));
    let _e148 = (*p_5);
    let _e149 = home_1;
    f_1 = (_e148 - vec3<f32>(_e149));
    let _e152 = f_1;
    let _e153 = f_1;
    let _e155 = f_1;
    let _e157 = f_1;
    let _e158 = f_1;
    s = (((_e152 * _e153) * _e155) * ((_e157 * ((_e158 * 6f) - vec3(15f))) + vec3(10f)));
    i = 0i;
    loop {
        let _e166 = i;
        if (_e166 < 8i) {
            let _e168 = i;
            let _e170 = i;
            let _e174 = i;
            side_1 = vec3<i32>((_e168 & 1i), ((_e170 >> u32(1i)) & 1i), (_e174 >> u32(2i)));
            let _e178 = i;
            let _e179 = home_1;
            let _e180 = side_1;
            param_19 = (_e179 + _e180);
            let _e182 = (*cells_2);
            param_20 = _e182;
            let _e183 = (*seed_2);
            param_21 = _e183;
            let _e184 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_19), (&param_20), (&param_21));
            let _e188 = f_1;
            let _e189 = side_1;
            corner[_e178] = dot(((_e184 * 2f) - vec3(1f)), (_e188 - vec3<f32>(_e189)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e194 = i;
            i = (_e194 + 1i);
        }
    }
    let _e197 = corner[0i];
    let _e199 = corner[1i];
    let _e201 = s[0u];
    let _e204 = corner[2i];
    let _e206 = corner[3i];
    let _e208 = s[0u];
    let _e211 = s[1u];
    let _e214 = corner[4i];
    let _e216 = corner[5i];
    let _e218 = s[0u];
    let _e221 = corner[6i];
    let _e223 = corner[7i];
    let _e225 = s[0u];
    let _e228 = s[1u];
    let _e231 = s[2u];
    return mix(mix(mix(_e197, _e199, _e201), mix(_e204, _e206, _e208), _e211), mix(mix(_e214, _e216, _e218), mix(_e221, _e223, _e225), _e228), _e231);
}

fn noise_u0028_vf3_u003b(p_6: ptr<function, vec3<f32>>) -> vec4<f32> {
    var smooth1_: f32;
    var param_22: vec3<f32>;
    var param_23: i32;
    var param_24: u32;
    var param_25: vec3<f32>;
    var param_26: i32;
    var param_27: u32;
    var param_28: vec3<f32>;
    var param_29: i32;
    var param_30: u32;
    var round1_: f32;
    var param_31: vec3<f32>;
    var param_32: i32;
    var param_33: u32;
    var param_34: vec3<f32>;
    var param_35: i32;
    var param_36: u32;
    var param_37: vec3<f32>;
    var param_38: i32;
    var param_39: u32;
    var wear: f32;
    var param_40: vec3<f32>;
    var param_41: i32;
    var param_42: u32;
    var param_43: vec3<f32>;
    var param_44: i32;
    var param_45: u32;
    var param_46: vec3<f32>;
    var param_47: i32;
    var param_48: u32;
    var place_1: f32;
    var param_49: vec3<f32>;
    var param_50: i32;
    var param_51: u32;
    var param_52: vec3<f32>;
    var param_53: i32;
    var param_54: u32;
    var mass: f32;
    var shape: f32;

    let _e169 = (*p_6);
    param_22 = _e169;
    param_23 = 4i;
    param_24 = 3u;
    let _e170 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_22), (&param_23), (&param_24));
    let _e171 = (*p_6);
    param_25 = _e171;
    param_26 = 8i;
    param_27 = 5u;
    let _e172 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_25), (&param_26), (&param_27));
    let _e175 = (*p_6);
    param_28 = _e175;
    param_29 = 16i;
    param_30 = 7u;
    let _e176 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_28), (&param_29), (&param_30));
    smooth1_ = ((_e170 + (0.5f * _e172)) + (0.25f * _e176));
    let _e179 = (*p_6);
    param_31 = _e179;
    param_32 = 4i;
    param_33 = 11u;
    let _e180 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_31), (&param_32), (&param_33));
    let _e182 = (*p_6);
    param_34 = _e182;
    param_35 = 8i;
    param_36 = 13u;
    let _e183 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_34), (&param_35), (&param_36));
    let _e186 = (*p_6);
    param_37 = _e186;
    param_38 = 16i;
    param_39 = 17u;
    let _e187 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_37), (&param_38), (&param_39));
    round1_ = (((0.625f * _e180) + (0.25f * _e183)) + (0.125f * _e187));
    let _e190 = (*p_6);
    param_40 = _e190;
    param_41 = 6i;
    param_42 = 19u;
    let _e191 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_40), (&param_41), (&param_42));
    let _e193 = (*p_6);
    param_43 = _e193;
    param_44 = 12i;
    param_45 = 23u;
    let _e194 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_43), (&param_44), (&param_45));
    let _e197 = (*p_6);
    param_46 = _e197;
    param_47 = 24i;
    param_48 = 29u;
    let _e198 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_46), (&param_47), (&param_48));
    wear = (((0.55f * _e191) + (0.3f * _e194)) + (0.15f * _e198));
    let _e201 = (*p_6);
    param_49 = _e201;
    param_50 = 4i;
    param_51 = 31u;
    let _e202 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_49), (&param_50), (&param_51));
    let _e203 = (*p_6);
    param_52 = _e203;
    param_53 = 8i;
    param_54 = 37u;
    let _e204 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_52), (&param_53), (&param_54));
    place_1 = (_e202 + (0.35f * _e204));
    let _e207 = smooth1_;
    mass = clamp((0.5f + (0.75f * _e207)), 0f, 1f);
    let _e211 = round1_;
    let _e212 = mass;
    shape = clamp(((mix(_e211, 1f, (_e212 * 0.55f)) - 0.35f) / 0.6f), 0f, 1f);
    let _e218 = shape;
    let _e219 = wear;
    let _e223 = place_1;
    return vec4<f32>(_e218, clamp(((_e219 - 0.15f) / 0.7f), 0f, 1f), 0f, clamp((0.5f + (0.8f * _e223)), 0f, 1f));
}

fn main_1() {
    var at_1: vec2<i32>;
    var slice: vec2<i32>;
    var param_55: vec3<f32>;
    var param_56: vec2<f32>;
    var size: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var far_1: vec4<f32>;
    var eye_2: vec3<f32>;
    var ray_2: vec3<f32>;
    var span_1: vec2<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var seen_1: bool;
    var y_2: i32;
    var x_1: i32;
    var at_2: vec2<i32>;
    var d_2: f32;
    var hit: vec4<f32>;
    var local_5: vec4<f32>;
    var param_59: vec2<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec2<f32>;
    var param_63: f32;

    let _e157 = unnamed.fogData[52i][3u];
    if (i32(_e157) == 0i) {
        let _e160 = gl_FragCoord_1;
        at_1 = vec2<i32>(_e160.xy);
        let _e163 = at_1;
        slice = (_e163 >> vec2<u32>(vec2(6i)));
        let _e167 = at_1;
        let _e170 = vec2<f32>((_e167 & vec2(63i)));
        let _e172 = slice[1u];
        let _e175 = slice[0u];
        param_55 = ((vec3<f32>(_e170.x, _e170.y, f32(((_e172 * 8i) + _e175))) + vec3(0.5f)) / vec3(64f));
        let _e185 = noise_u0028_vf3_u003b((&param_55));
        pixel = _e185;
        return;
    }
    let _e189 = unnamed.fogData[52i][3u];
    if (i32(_e189) == 1i) {
        let _e192 = gl_FragCoord_1;
        param_56 = _e192.xy;
        let _e194 = shadow_u0028_vf2_u003b((&param_56));
        pixel = _e194;
        return;
    }
    let _e195 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e195);
    let _e197 = gl_FragCoord_1;
    texel_1 = (vec2(2i) * vec2<i32>(_e197.xy));
    let _e202 = texel_1;
    let _e206 = size;
    ndc = ((((vec2<f32>(_e202) + vec2(1f)) / vec2<f32>(_e206)) * 2f) - vec2(1f));
    let _e213 = ndc[1u];
    ndc[1u] = -(_e213);
    let _e218 = unnamed.fogMatrices[0i];
    let _e219 = ndc;
    far_1 = (_e218 * vec4<f32>(_e219.x, _e219.y, 0f, 1f));
    let _e226 = unnamed.fogData[0i];
    eye_2 = _e226.xyz;
    let _e228 = far_1;
    let _e231 = far_1[3u];
    let _e234 = eye_2;
    ray_2 = normalize(((_e228.xyz / vec3(_e231)) - _e234));
    let _e237 = eye_2;
    param_57 = _e237;
    let _e238 = ray_2;
    param_58 = _e238;
    let _e239 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_57), (&param_58));
    span_1 = _e239;
    let _e241 = span_1[1u];
    let _e243 = span_1[0u];
    if (_e241 <= _e243) {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    seen_1 = false;
    y_2 = -4i;
    loop {
        let _e245 = y_2;
        let _e247 = seen_1;
        if ((_e245 <= 5i) && !(_e247)) {
            x_1 = -4i;
            loop {
                let _e250 = x_1;
                let _e252 = seen_1;
                if ((_e250 <= 5i) && !(_e252)) {
                    let _e255 = texel_1;
                    let _e256 = x_1;
                    let _e257 = y_2;
                    let _e260 = size;
                    at_2 = clamp((_e255 + vec2<i32>(_e256, _e257)), vec2<i32>(0i, 0i), (_e260 - vec2(1i)));
                    let _e264 = at_2;
                    let _e265 = textureLoad(sceneDepthTexture, _e264, 0i);
                    d_2 = _e265.x;
                    let _e267 = d_2;
                    if (_e267 > 0f) {
                        let _e271 = unnamed.fogMatrices[0i];
                        let _e272 = ndc;
                        let _e273 = d_2;
                        hit = (_e271 * vec4<f32>(_e272.x, _e272.y, _e273, 1f));
                        let _e278 = hit;
                        let _e281 = hit[3u];
                        let _e284 = eye_2;
                        let _e286 = ray_2;
                        let _e289 = span_1[1u];
                        seen_1 = (dot(((_e278.xyz / vec3(_e281)) - _e284), _e286) >= _e289);
                    } else {
                        seen_1 = true;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e291 = x_1;
                    x_1 = (_e291 + 3i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e293 = y_2;
            y_2 = (_e293 + 3i);
        }
    }
    let _e295 = seen_1;
    if _e295 {
        let _e296 = gl_FragCoord_1;
        param_59 = _e296.xy;
        let _e298 = dither_u0028_vf2_u003b((&param_59));
        let _e302 = unnamed.fogData[52i][3u];
        let _e306 = eye_2;
        param_60 = _e306;
        let _e307 = ray_2;
        param_61 = _e307;
        let _e308 = span_1;
        param_62 = _e308;
        param_63 = fract((_e298 + fract(_e302)));
        let _e309 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_60), (&param_61), (&param_62), (&param_63));
        local_5 = _e309;
    } else {
        local_5 = vec4<f32>(0f, 0f, 0f, -10000f);
    }
    let _e310 = local_5;
    pixel = _e310;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
